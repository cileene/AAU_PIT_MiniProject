using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace sequencing
{
    public class ScreenFader : MonoBehaviour
    {
        public Color fadeColor = Color.white;
        public float sphereRadius = 0.5f;

        public float Alpha { get; private set; }
        public bool IsFading => fadeRoutine != null;

        GameObject sphere;
        Material material;
        Coroutine fadeRoutine;
        Camera cam;
        static readonly int ColorId = Shader.PropertyToID("_Color");

        void Awake()
        {
            var shader = Resources.Load<Shader>("ScreenFade");
            if (!shader)
            {
                Debug.LogError("ScreenFader: could not find Resources/ScreenFade.shader.");
                enabled = false;
                return;
            }
            material = new Material(shader);

            sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "ScreenFadeSphere";
            Destroy(sphere.GetComponent<Collider>());
            var sphereRenderer = sphere.GetComponent<MeshRenderer>();
            sphereRenderer.sharedMaterial = material;
            sphereRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sphereRenderer.receiveShadows = false;
            DontDestroyOnLoad(sphere);

            SetAlpha(0f);
            Application.onBeforeRender += FollowCamera;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            Application.onBeforeRender -= FollowCamera;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (sphere) Destroy(sphere);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            cam = null;
            if (!Camera.main) Debug.LogWarning($"ScreenFader: no camera tagged MainCamera in '{scene.name}', so the fade won't be visible.");
        }

        void FollowCamera()
        {
            if (!sphere || !sphere.activeSelf) return;
            if (!cam) cam = Camera.main;
            if (!cam) return;
            sphere.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            sphere.transform.localScale = Vector3.one * sphereRadius * 2f;
            sphere.layer = cam.gameObject.layer;
        }

        public void SetAlpha(float alpha)
        {
            Alpha = Mathf.Clamp01(alpha);
            if (!material) return;
            var c = fadeColor;
            c.a = Alpha;
            material.SetColor(ColorId, c);
            if (sphere)
            {
                sphere.SetActive(Alpha > 0.001f);
                FollowCamera();
            }
        }

        public Coroutine FadeOut(float duration) => FadeTo(1f, duration);
        public Coroutine FadeIn(float duration) => FadeTo(0f, duration);

        public Coroutine FadeTo(float target, float duration)
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeRoutine(target, duration));
            return fadeRoutine;
        }

        public Coroutine Flash(float outDuration, float hold, float inDuration, Action atPeak)
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FlashRoutine(outDuration, hold, inDuration, atPeak));
            return fadeRoutine;
        }

        IEnumerator FadeRoutine(float target, float duration)
        {
            yield return Animate(target, duration);
            fadeRoutine = null;
        }

        IEnumerator FlashRoutine(float outDuration, float hold, float inDuration, Action atPeak)
        {
            yield return Animate(1f, outDuration);
            atPeak?.Invoke();
            if (hold > 0f) yield return new WaitForSecondsRealtime(hold);
            yield return Animate(0f, inDuration);
            fadeRoutine = null;
        }

        IEnumerator Animate(float target, float duration)
        {
            float start = Alpha;
            if (duration <= 0f)
            {
                SetAlpha(target);
                yield break;
            }
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(start, target, t / duration));
                yield return null;
            }
            SetAlpha(target);
        }
    }
}
