using UnityEngine;

namespace scenes
{
    [RequireComponent(typeof(AudioSource))]
    public class VoiceLine : MonoBehaviour
    {
        public enum Trigger { SceneStarted, PassengersLookedAtPlayer, PlayerReachedCounter, PlayerMisgendered, CustomersStared, WomenStartled }

        public Trigger playOn = Trigger.SceneStarted;
        [Min(0f)] public float delay = 0f;
        public GameObject subtitle;
        [Min(0f)] public float subtitleDuration = 3f;

        AudioSource voice;

        void Awake()
        {
            voice = GetComponent<AudioSource>();
            voice.playOnAwake = false;
            if (subtitle) subtitle.SetActive(false);
        }

        void OnEnable()
        {
            core.EventSystem.SceneStarted += OnSceneStarted;
            core.EventSystem.PassengersLookedAtPlayer += OnPassengersLooked;
            core.EventSystem.PlayerReachedCounter += OnReachedCounter;
            core.EventSystem.PlayerMisgendered += OnMisgendered;
            core.EventSystem.CustomersStared += OnCustomersStared;
            core.EventSystem.WomenStartled += OnWomenStartled;
        }

        void OnDisable()
        {
            core.EventSystem.SceneStarted -= OnSceneStarted;
            core.EventSystem.PassengersLookedAtPlayer -= OnPassengersLooked;
            core.EventSystem.PlayerReachedCounter -= OnReachedCounter;
            core.EventSystem.PlayerMisgendered -= OnMisgendered;
            core.EventSystem.CustomersStared -= OnCustomersStared;
            core.EventSystem.WomenStartled -= OnWomenStartled;
        }

        void OnSceneStarted(string sceneName) { if (sceneName == gameObject.scene.name) Fire(Trigger.SceneStarted); }
        void OnPassengersLooked() => Fire(Trigger.PassengersLookedAtPlayer);
        void OnReachedCounter() => Fire(Trigger.PlayerReachedCounter);
        void OnMisgendered() => Fire(Trigger.PlayerMisgendered);
        void OnCustomersStared() => Fire(Trigger.CustomersStared);
        void OnWomenStartled() => Fire(Trigger.WomenStartled);

        void Fire(Trigger trigger)
        {
            if (trigger != playOn) return;
            CancelInvoke(nameof(Play));
            Invoke(nameof(Play), delay);
        }

        void Play()
        {
            if (voice.clip) voice.Play();
            if (!subtitle) return;
            subtitle.SetActive(true);
            CancelInvoke(nameof(HideSubtitle));
            Invoke(nameof(HideSubtitle), subtitleDuration);
        }

        void HideSubtitle() => subtitle.SetActive(false);
    }
}
