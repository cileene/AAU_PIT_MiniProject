using System.Collections;
using UnityEngine;

namespace scenes
{
    public abstract class SceneDirector : MonoBehaviour
    {
        protected virtual void OnEnable() => core.EventSystem.SceneStarted += OnSceneStarted;
        protected virtual void OnDisable() => core.EventSystem.SceneStarted -= OnSceneStarted;

        void OnSceneStarted(string sceneName)
        {
            if (sceneName != gameObject.scene.name) return;
            Log("scene started");
            StartCoroutine(Run());
        }

        protected virtual IEnumerator Run()
        {
            yield break;
        }

        protected void Log(string message) => Debug.Log($"[{GetType().Name}] {Time.timeSinceLevelLoad:F1}s  {message}");
    }
}
