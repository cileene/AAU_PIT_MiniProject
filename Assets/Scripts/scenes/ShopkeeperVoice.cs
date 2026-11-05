using UnityEngine;

namespace scenes
{
    [RequireComponent(typeof(AudioSource))]
    public class ShopkeeperVoice : MonoBehaviour
    {
        public GameObject subtitle;
        public float subtitleDuration = 3f;

        AudioSource voice;

        void Awake()
        {
            voice = GetComponent<AudioSource>();
            voice.playOnAwake = false;
            if (subtitle) subtitle.SetActive(false);
        }

        void OnEnable() => core.EventSystem.PlayerMisgendered += OnPlayerMisgendered;
        void OnDisable() => core.EventSystem.PlayerMisgendered -= OnPlayerMisgendered;

        void OnPlayerMisgendered()
        {
            if (voice.clip) voice.Play();
            if (subtitle)
            {
                subtitle.SetActive(true);
                CancelInvoke(nameof(HideSubtitle));
                Invoke(nameof(HideSubtitle), subtitleDuration);
            }
        }

        void HideSubtitle() => subtitle.SetActive(false);
    }
}
