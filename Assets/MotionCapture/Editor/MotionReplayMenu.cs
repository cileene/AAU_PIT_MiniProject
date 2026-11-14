using System.IO;
using UnityEditor;
using UnityEngine;

namespace motioncapture
{
    [InitializeOnLoad]
    static class MotionReplayMenu
    {
        static MotionReplayMenu() => EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) SessionState.EraseString(MotionReplay.SessionKey);
        };

        [MenuItem("Tools/Motion Capture/Replay Session...")]
        static void ReplaySession()
        {
            var root = Path.Combine(Application.persistentDataPath, "MotionCapture");
            var dir = EditorUtility.OpenFolderPanel("Pick a motion capture session", Directory.Exists(root) ? root : "", "");
            if (string.IsNullOrEmpty(dir)) return;
            if (!File.Exists(Path.Combine(dir, "frames.csv")) || !File.Exists(Path.Combine(dir, "markers.csv")))
            {
                Debug.LogError($"[MotionReplay] {dir} has no frames.csv / markers.csv");
                return;
            }
            SessionState.SetString(MotionReplay.SessionKey, dir);
            EditorApplication.EnterPlaymode();
        }
    }
}
