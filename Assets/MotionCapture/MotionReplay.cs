using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace motioncapture
{
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_DeviceSimulator)]
    public class MotionReplay : MonoBehaviour
    {
        public const string SessionKey = "MotionReplay.Session";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static bool IsRequested => !string.IsNullOrEmpty(RequestedSession);

        static string RequestedSession =>
#if UNITY_EDITOR
            UnityEditor.SessionState.GetString(SessionKey, "");
#else
            "";
#endif

        string[] header;
        readonly List<double> times = new();
        readonly List<string[]> rows = new();
        readonly List<(double t, string name, string data)> markers = new();

        XRSimulatedHMD hmd;
        XRSimulatedController leftController, rightController;
        double anchorRecorded;
        float anchorLocal;
        int nextMarker, row;
        XROrigin origin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (!IsRequested) return;
            var go = new GameObject("[MotionReplay]");
            DontDestroyOnLoad(go);
            go.AddComponent<MotionReplay>().Load(RequestedSession);
            go.AddComponent<ReplayAvatar>();
        }

        void Load(string dir)
        {
            var lines = File.ReadAllLines(Path.Combine(dir, "frames.csv"));
            header = lines[0].Split(',');
            for (int i = 1; i < lines.Length; i++)
            {
                var c = lines[i].Split(',');
                if (c.Length != header.Length || !double.TryParse(c[0], NumberStyles.Float, Inv, out var t)) continue;
                times.Add(t);
                rows.Add(c);
            }

            foreach (var line in File.ReadAllLines(Path.Combine(dir, "markers.csv"))[1..])
            {
                int a = line.IndexOf(','), b = line.IndexOf(',', a + 1);
                if (a < 0 || b < 0 || !double.TryParse(line[..a], NumberStyles.Float, Inv, out var t)) continue;
                markers.Add((t, line[(a + 1)..b], line[(b + 1)..].Trim('"')));
            }

            anchorRecorded = times.Count > 0 ? times[0] : 0;
            Debug.Log($"[MotionReplay] {times.Count} frames, {markers.Count} markers from {dir}");
        }

        void OnEnable()
        {
            projectInputSettings = InputSystem.settings;
            var replaySettings = Instantiate(projectInputSettings);
            replaySettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            replaySettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = replaySettings;

            hmd = InputSystem.AddDevice<XRSimulatedHMD>();
            leftController = InputSystem.AddDevice<XRSimulatedController>();
            rightController = InputSystem.AddDevice<XRSimulatedController>();
            InputSystem.SetDeviceUsage(leftController, UnityEngine.InputSystem.CommonUsages.LeftHand);
            InputSystem.SetDeviceUsage(rightController, UnityEngine.InputSystem.CommonUsages.RightHand);
            core.EventSystem.SceneStarted += OnSceneStarted;
        }

        void OnDisable()
        {
            core.EventSystem.SceneStarted -= OnSceneStarted;
            InputSystem.RemoveDevice(hmd);
            InputSystem.RemoveDevice(leftController);
            InputSystem.RemoveDevice(rightController);
            if (projectInputSettings) InputSystem.settings = projectInputSettings;
        }

        InputSettings projectInputSettings;

        void Start()
        {
            if (XRInteractionSimulator.instance) Destroy(XRInteractionSimulator.instance.gameObject);
        }

        void OnSceneStarted(string sceneName)
        {
            for (int i = nextMarker; i < markers.Count; i++)
            {
                if (markers[i].name != "scene_started") continue;
                if (markers[i].data != sceneName) return;
                anchorRecorded = markers[i].t;
                anchorLocal = Time.time;
                nextMarker = i + 1;
                Respawn();
                return;
            }
        }

        void Respawn()
        {
            origin = FindAnyObjectByType<XROrigin>();
            var spawn = FindAnyObjectByType<sequencing.PlayerSpawn>();
            var sequencer = sequencing.SceneSequencer.Instance;
            if (!origin || !spawn || !sequencer || times.Count == 0) return;
            int i = times.BinarySearch(anchorRecorded);
            row = Mathf.Max(0, i < 0 ? ~i - 1 : i);
            origin.Camera.transform.SetLocalPositionAndRotation(Position("head"), Rotation("head"));
            sequencer.GetComponent<sequencing.PlayerTeleporter>().Teleport(spawn.transform);
        }

        void Update()
        {
            if (row >= times.Count - 1) return;
            double t = anchorRecorded + (Time.time - anchorLocal);

            while (nextMarker < markers.Count && markers[nextMarker].t <= t)
            {
                if (markers[nextMarker].name == "paused")
                {
                    var resumed = markers.FindIndex(nextMarker, m => m.name == "resumed");
                    if (resumed >= 0) anchorRecorded += markers[resumed].t - markers[nextMarker].t;
                }
                nextMarker++;
            }

            while (row < times.Count - 1 && times[row + 1] <= t) row++;
            if (row >= times.Count - 1) Debug.Log("[MotionReplay] finished");

            if (!origin) origin = FindAnyObjectByType<XROrigin>();
            if (origin) origin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;

            var head = new XRSimulatedHMDState();
            head.Reset();
            head.isTracked = Value("head_tracked") > 0;
            head.trackingState = head.isTracked ? 3 : 0;
            head.devicePosition = head.centerEyePosition = Position("head");
            head.deviceRotation = head.centerEyeRotation = Rotation("head");
            InputState.Change(hmd, head);
            InputState.Change(leftController, Controller("left"));
            InputState.Change(rightController, Controller("right"));

        }

        XRSimulatedControllerState Controller(string node)
        {
            var state = new XRSimulatedControllerState();
            state.Reset();
            state.isTracked = Value($"{node}_tracked") > 0;
            state.trackingState = state.isTracked ? 3 : 0;
            state.devicePosition = Position(node);
            state.deviceRotation = Rotation(node);
            state.trigger = Value($"{node}_trigger");
            state.grip = Value($"{node}_grip");
            state.primary2DAxis = new Vector2(Value($"{node}_stick_x"), Value($"{node}_stick_y"));
            return state
                .WithButton(ControllerButton.TriggerButton, state.trigger > 0.5f)
                .WithButton(ControllerButton.GripButton, state.grip > 0.5f)
                .WithButton(ControllerButton.PrimaryButton, Value($"{node}_primary") > 0)
                .WithButton(ControllerButton.SecondaryButton, Value($"{node}_secondary") > 0)
                .WithButton(ControllerButton.Primary2DAxisClick, Value($"{node}_stick_click") > 0);
        }

        Vector3 Position(string node) => new(Value($"{node}_px"), Value($"{node}_py"), Value($"{node}_pz"));
        Quaternion Rotation(string node) => new(Value($"{node}_qx"), Value($"{node}_qy"), Value($"{node}_qz"), Value($"{node}_qw"));

        float Value(string column)
        {
            int i = Array.IndexOf(header, column);
            return i >= 0 && float.TryParse(rows[row][i], NumberStyles.Float, Inv, out var v) ? v : 0f;
        }
    }
}
