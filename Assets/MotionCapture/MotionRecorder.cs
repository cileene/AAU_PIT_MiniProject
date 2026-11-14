using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.XR;

namespace motioncapture
{
    public class MotionRecorder : MonoBehaviour
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly XRNode[] Nodes = { XRNode.Head, XRNode.LeftHand, XRNode.RightHand };

        StreamWriter frames, markers;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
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
            foreach (var node in new[] { "head", "left", "right" })
                frames.Write($",{node}_tracked,{node}_px,{node}_py,{node}_pz,{node}_qx,{node}_qy,{node}_qz,{node}_qw");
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
            foreach (var node in Nodes)
            {
                var device = InputDevices.GetDeviceAtXRNode(node);
                device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked);
                device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 p);
                if (!device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion q)) q = Quaternion.identity;
                frames.Write(string.Format(Inv, ",{0},{1:F5},{2:F5},{3:F5},{4:F6},{5:F6},{6:F6},{7:F6}",
                    tracked ? 1 : 0, p.x, p.y, p.z, q.x, q.y, q.z, q.w));
            }
            frames.WriteLine();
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
