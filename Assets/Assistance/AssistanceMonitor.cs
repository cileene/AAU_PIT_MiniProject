using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;
using XRController = UnityEngine.InputSystem.XR.XRController;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace assistance
{
    // Runs after MotionReplay injects the simulated devices.
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_DeviceSimulator + 10)]
    public class AssistanceMonitor : MonoBehaviour
    {
        public const int MaxLevel = 3;

        [Header("R1 failed grabs")]
        public int failedAttemptCount = 3;
        public float failedGrabWindow = 8f;
        public float gripPressed = 0.5f;

        [Header("R2 no progress")]
        public float noProgressAfter = 25f;

        [Header("R3 searching head")]
        public bool useHeadSearch = true;
        public float headSearchYawSpeed = 70f;
        public float headSearchWindow = 5f;
        public float headSearchAfter = 15f;
        [Tooltip("Larger per-frame yaw jumps are teleports, not head turns.")]
        public float maxYawPerFrame = 20f;

        [Header("Escalation")]
        public float minStepInterval = 8f;

        public int Level { get; private set; }

        AssistanceFeedback feedback;
        XROrigin origin;
        readonly List<XRBaseInteractor> interactors = new();
        readonly List<float> failedAttempts = new();
        readonly Queue<(float t, float yaw)> yawSamples = new();
        readonly float[] gripDownSince = { -1f, -1f };
        float lastSelect = float.NegativeInfinity, sceneStart = -1f, lastStep = float.NegativeInfinity, lastYaw, yawTotal;
        bool progressed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            var go = new GameObject("[AssistanceMonitor]");
            DontDestroyOnLoad(go);
            go.AddComponent<AssistanceMonitor>().feedback = go.AddComponent<AssistanceFeedback>();
        }

        void OnEnable()
        {
            core.EventSystem.SceneStarted += OnSceneStarted;
            core.EventSystem.SceneEnding += OnSceneEnding;
            core.EventSystem.DoorOpened += OnDoorOpened;
        }

        void OnDisable()
        {
            core.EventSystem.SceneStarted -= OnSceneStarted;
            core.EventSystem.SceneEnding -= OnSceneEnding;
            core.EventSystem.DoorOpened -= OnDoorOpened;
            Unhook();
        }

        void OnSceneStarted(string sceneName)
        {
            foreach (var door in FindObjectsByType<interaction.DoorOpenTrigger>(FindObjectsSortMode.None))
                if (!door.HasOpened && !door.GetComponent<AssistTarget>()) door.gameObject.AddComponent<AssistTarget>();

            Unhook();
            foreach (var interactor in FindObjectsByType<XRBaseInteractor>(FindObjectsSortMode.None))
            {
                interactor.selectEntered.AddListener(OnSelectEntered);
                interactor.selectExited.AddListener(OnSelectExited);
                interactors.Add(interactor);
            }
            origin = FindAnyObjectByType<XROrigin>();

            ResetLevel("scene_started");
            progressed = false;
            sceneStart = Time.time;
            lastStep = float.NegativeInfinity;
        }

        void OnSceneEnding(string sceneName)
        {
            ResetLevel("scene_ending");
            sceneStart = -1f;
        }

        void OnDoorOpened(string doorId)
        {
            progressed = true;
            if (AssistTarget.Current && AssistTarget.Current.TryGetComponent(out interaction.DoorOpenTrigger door) && door.doorId == doorId)
                Destroy(AssistTarget.Current);
            ResetLevel("door_opened");
        }

        void OnSelectEntered(SelectEnterEventArgs args) => lastSelect = Time.time;

        // Letting go of the target without the door opening is a failed attempt too (e.g. pulling the wrong way).
        void OnSelectExited(SelectExitEventArgs args)
        {
            var target = AssistTarget.Current;
            if (target && args.interactableObject.transform.IsChildOf(target.transform)) FailedAttempt();
        }

        void Unhook()
        {
            foreach (var interactor in interactors)
            {
                if (!interactor) continue;
                interactor.selectEntered.RemoveListener(OnSelectEntered);
                interactor.selectExited.RemoveListener(OnSelectExited);
            }
            interactors.Clear();
        }

        void Update()
        {
            if (sceneStart < 0f || !AssistTarget.Current || progressed) return;

            if (FailedGrab(0, CommonUsages.LeftHand) | FailedGrab(1, CommonUsages.RightHand)) FailedAttempt();

            if (Time.time - sceneStart >= noProgressAfter) Step("R2");

            if (useHeadSearch && HeadYawSpeed() > headSearchYawSpeed) Step("R3");
        }

        void FailedAttempt()
        {
            if (sceneStart < 0f || !AssistTarget.Current || progressed) return;
            failedAttempts.Add(Time.time);
            failedAttempts.RemoveAll(t => Time.time - t > failedGrabWindow);
            if (failedAttempts.Count < failedAttemptCount) return;
            failedAttempts.Clear();
            Step("R1");
        }

        // A grip press counts as failed on release, if nothing was selected while it was held.
        bool FailedGrab(int hand, InternedString usage)
        {
            bool down = Grip(usage) > gripPressed;
            if (down && gripDownSince[hand] < 0f) gripDownSince[hand] = Time.time;
            if (down || gripDownSince[hand] < 0f) return false;
            bool failed = lastSelect < gripDownSince[hand];
            gripDownSince[hand] = -1f;
            return failed;
        }

        // XRController.leftHand can be Meta's proximity device, which has no grip, so check every controller for that hand.
        static float Grip(InternedString usage)
        {
            float value = 0f;
            foreach (var device in InputSystem.devices)
                if (device is XRController && device.usages.Contains(usage) && device.TryGetChildControl<AxisControl>("grip") is { } grip)
                    value = Mathf.Max(value, grip.ReadValue());
            return value;
        }

        float HeadYawSpeed()
        {
            if (!origin) return 0f;
            float yaw = origin.Camera.transform.localEulerAngles.y;
            if (yawSamples.Count == 0) lastYaw = yaw;
            float delta = Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw));
            if (delta > maxYawPerFrame) delta = 0f;
            lastYaw = yaw;
            yawSamples.Enqueue((Time.time, delta));
            yawTotal += delta;
            while (Time.time - yawSamples.Peek().t > headSearchWindow) yawTotal -= yawSamples.Dequeue().yaw;
            return Time.time - sceneStart < Mathf.Max(headSearchWindow, headSearchAfter) ? 0f : yawTotal / headSearchWindow;
        }

        void Step(string rule)
        {
            if (Level >= MaxLevel || Time.time - lastStep < minStepInterval) return;
            lastStep = Time.time;
            Level++;
            Raise("assist_level", $"level={Level};rule={rule}");
            feedback.Apply(Level);
        }

        void ResetLevel(string reason)
        {
            failedAttempts.Clear();
            yawSamples.Clear();
            yawTotal = 0f;
            lastStep = Time.time;
            if (Level == 0) return;
            Level = 0;
            Raise("assist_reset", $"reason={reason}");
            feedback.Apply(0);
        }

        static void Raise(string name, string data)
        {
            Debug.Log($"[Assistance] {name} {data}");
            motioncapture.MotionCapture.RaiseMarker(name, data);
        }
    }
}
