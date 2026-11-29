using Unity.XR.CoreUtils;
using UnityEngine;

namespace assistance
{
    public class AssistanceFeedback : MonoBehaviour
    {
        public const string PromptClipPath = "Assistance/assist_prompt";

        public float arrowDistance = 0.6f;
        public float arrowDrop = 0.15f;
        public Color arrowColor = new(1f, 0.85f, 0.2f);

        AssistTarget target;
        Transform arrow;
        AudioSource audioSource;
        AudioClip prompt;
        XROrigin origin;

        void Awake()
        {
            arrow = BuildArrow();
            arrow.gameObject.SetActive(false);
            audioSource = new GameObject("AssistAudio").AddComponent<AudioSource>();
            audioSource.transform.SetParent(transform, false);
            audioSource.spatialBlend = 1f;
            audioSource.playOnAwake = false;
            var clip = Resources.Load<AudioClip>(PromptClipPath);
            prompt = clip ? clip : Tone();
        }

        public void Apply(int level)
        {
            if (target) target.SetHighlight(false);
            target = level > 0 ? AssistTarget.Current : null;
            if (target) target.SetHighlight(true);
            arrow.gameObject.SetActive(target && level >= 2);
            if (target && level == 3)
            {
                audioSource.transform.position = target.Center;
                audioSource.PlayOneShot(prompt);
            }
        }

        void LateUpdate()
        {
            if (!arrow.gameObject.activeSelf) return;
            if (!target)
            {
                arrow.gameObject.SetActive(false);
                return;
            }
            if (!origin) origin = FindAnyObjectByType<XROrigin>();
            if (!origin) return;
            var head = origin.Camera.transform;
            var flatForward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            var position = head.position + flatForward * arrowDistance + Vector3.down * arrowDrop;
            arrow.SetPositionAndRotation(position, Quaternion.LookRotation(target.Center - position));
        }

        Transform BuildArrow()
        {
            var root = new GameObject("AssistArrow").transform;
            root.SetParent(transform, false);
            Part(root, new Vector3(0f, 0f, -0.04f), Quaternion.identity, new Vector3(0.015f, 0.015f, 0.1f));
            Part(root, new Vector3(0f, 0f, 0.02f), Quaternion.Euler(0f, 45f, 0f), new Vector3(0.05f, 0.015f, 0.05f));
            return root;
        }

        void Part(Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(position, rotation);
            part.transform.localScale = scale;
            var renderer = part.GetComponent<Renderer>();
            renderer.material.color = arrowColor;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static AudioClip Tone()
        {
            const int rate = 44100;
            var samples = new float[rate / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float frequency = t < 0.25f ? 660f : 880f;
                float envelope = Mathf.Clamp01(1f - (t % 0.25f) / 0.25f);
                samples[i] = 0.4f * envelope * Mathf.Sin(2f * Mathf.PI * frequency * t);
            }
            var clip = AudioClip.Create("assist_tone", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
