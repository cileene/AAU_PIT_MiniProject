using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace motioncapture
{
    public class MotionRecorder : MonoBehaviour
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly XRNode[] Nodes = { XRNode.Head, XRNode.LeftHand, XRNode.RightHand };
        static readonly string[] NodeNames = { "head", "left", "right" };

        StreamWriter frames, markers;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (MotionReplay.IsRequested) return;
            var go = new GameObject("[MotionRecorder]");
            DontDestroyOnLoad(go);
            go.AddComponent<MotionRecorder>();
        }

        void Awake()
        {
            var dir = Path.Combine(Application.persistentDataPath, "MotionCapture", DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", Inv));
            Directory.CreateDirectory(dir);
            frames = new StreamWriter(Path.Combine(dir, "frames.csv"));
            markers = new StreamWriter(Path.Combine(dir, "markers.csv"));

            frames.Write("t");
            for (int i = 0; i < Nodes.Length; i++)
            {
                var n = NodeNames[i];
                frames.Write($",{n}_tracked,{n}_px,{n}_py,{n}_pz,{n}_qx,{n}_qy,{n}_qz,{n}_qw");
                if (i > 0) frames.Write($",{n}_trigger,{n}_grip,{n}_primary,{n}_secondary,{n}_stick_x,{n}_stick_y,{n}_stick_click");
            }
            frames.WriteLine();
            markers.WriteLine("t,name,data");

            Debug.Log($"[MotionRecorder] recording to {dir}");
            OnMarker("recording_started", DateTime.UtcNow.ToString("o", Inv));
        }

        void OnEnable() => MotionCapture.MarkerRaised += OnMarker;
        void OnDisable() => MotionCapture.MarkerRaised -= OnMarker;

        void Update()
        {
            frames.Write(Time.realtimeSinceStartupAsDouble.ToString("F5", Inv));
            for (int i = 0; i < Nodes.Length; i++)
            {
                var device = InputDevices.GetDeviceAtXRNode(Nodes[i]);
                device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked);
                device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 p);
                if (!device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion q)) q = Quaternion.identity;
                if (i > 0) ReadAimPose(i == 1 ? XRController.leftHand : XRController.rightHand, ref p, ref q);
                frames.Write(string.Format(Inv, ",{0},{1:F5},{2:F5},{3:F5},{4:F6},{5:F6},{6:F6},{7:F6}",
                    tracked ? 1 : 0, p.x, p.y, p.z, q.x, q.y, q.z, q.w));
                if (i == 0) continue;

                device.TryGetFeatureValue(CommonUsages.trigger, out float trigger);
                device.TryGetFeatureValue(CommonUsages.grip, out float grip);
                device.TryGetFeatureValue(CommonUsages.primaryButton, out bool primary);
                device.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondary);
                device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick);
                device.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool stickClick);
                frames.Write(string.Format(Inv, ",{0:F3},{1:F3},{2},{3},{4:F3},{5:F3},{6}",
                    trigger, grip, primary ? 1 : 0, secondary ? 1 : 0, stick.x, stick.y, stickClick ? 1 : 0));
            }
            frames.WriteLine();
        }

        static void ReadAimPose(XRController controller, ref Vector3 p, ref Quaternion q)
        {
            if (controller == null) return;
            var position = controller.TryGetChildControl<Vector3Control>("pointerPosition");
            var rotation = controller.TryGetChildControl<QuaternionControl>("pointerRotation");
            if (position != null) p = position.ReadValue();
            if (rotation != null) q = rotation.ReadValue();
        }

        void OnMarker(string name, string data) =>
            markers.WriteLine($"{Time.realtimeSinceStartupAsDouble.ToString("F5", Inv)},{name},\"{data.Replace("\"", "\"\"")}\"");

        void OnApplicationPause(bool paused)
        {
            OnMarker(paused ? "paused" : "resumed", "");
            frames.Flush();
            markers.Flush();
        }

        void OnDestroy()
        {
            frames.Dispose();
            markers.Dispose();
        }
    }
}
