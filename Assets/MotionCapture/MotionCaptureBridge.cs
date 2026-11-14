using UnityEngine;

namespace motioncapture
{
    public static class MotionCaptureBridge
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            core.EventSystem.SceneStarted -= OnSceneStarted;
            core.EventSystem.SceneEnding -= OnSceneEnding;
            core.EventSystem.DoorOpened -= OnDoorOpened;
            core.EventSystem.SceneStarted += OnSceneStarted;
            core.EventSystem.SceneEnding += OnSceneEnding;
            core.EventSystem.DoorOpened += OnDoorOpened;
        }

        static void OnSceneStarted(string sceneName) => MotionCapture.RaiseMarker("scene_started", sceneName);
        static void OnSceneEnding(string sceneName) => MotionCapture.RaiseMarker("scene_ending", sceneName);
        static void OnDoorOpened(string doorId) => MotionCapture.RaiseMarker("door_opened", doorId);
    }
}
