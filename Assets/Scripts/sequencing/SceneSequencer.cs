using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace sequencing
{
    public class SceneSequencer : MonoBehaviour
    {
        public static SceneSequencer Instance { get; private set; }

        public string[] sceneOrder = { "BedroomScene", "MetroScene", "BakeryScene", "ToiletScene" };
        public float fadeOutDuration = 1.5f;
        public float fadeInDuration = 1.5f;
        public float holdWhite = 0.5f;
        public int spawnSettleFrames = 3;

        [Header("Ending")]
        public bool loopAfterEnding = true;
        public float endingHoldDuration = 10f;

        [Header("Debug (editor and development builds only)")]
        public bool debugKeys = true;
        public float restartHoldDuration = 1f;

        public ScreenFader Fader { get; private set; }
        public bool IsTransitioning { get; private set; }

        PlayerTeleporter teleporter;
        InputAction debugNext, debugRestart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Instance) return;
            new GameObject("[SceneSequencer]").AddComponent<SceneSequencer>();
        }

        void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Fader = gameObject.AddComponent<ScreenFader>();
            teleporter = gameObject.AddComponent<PlayerTeleporter>();

            debugNext = new InputAction("Debug Next", InputActionType.Button, "<XRController>{LeftHand}/{Primary2DAxisClick}");
            debugRestart = new InputAction("Debug Restart", InputActionType.Button, "<XRController>{RightHand}/{Primary2DAxisClick}",
                interactions: $"hold(duration={restartHoldDuration.ToString(System.Globalization.CultureInfo.InvariantCulture)})");
            debugNext.performed += _ => { if (DebugEnabled) GoToNext(); };
            debugRestart.performed += _ => { if (DebugEnabled) Restart(); };
        }

        bool DebugEnabled => debugKeys && Debug.isDebugBuild;

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            core.EventSystem.NextSceneRequested += GoToNext;
            core.EventSystem.ExperienceEndRequested += EndExperience;
            debugNext?.Enable();
            debugRestart?.Enable();
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            core.EventSystem.NextSceneRequested -= GoToNext;
            core.EventSystem.ExperienceEndRequested -= EndExperience;
            debugNext?.Disable();
            debugRestart?.Disable();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            debugNext?.Dispose();
            debugRestart?.Dispose();
        }

        bool firstSceneLoaded;

        // With scene reload disabled in Enter Play Mode Options, sceneLoaded never fires for the open scene.
        void Start()
        {
            if (firstSceneLoaded) return;
            firstSceneLoaded = true;
            Fader.SetAlpha(1f);
            StartCoroutine(StartScene());
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            firstSceneLoaded = true;
            Fader.SetAlpha(1f);
            if (!IsTransitioning) StartCoroutine(StartScene());
        }

        void Update()
        {
            if (!DebugEnabled || Keyboard.current == null) return;
            if (Keyboard.current.nKey.wasPressedThisFrame) GoToNext();
            if (Keyboard.current.rKey.wasPressedThisFrame) Restart();
        }

        int CurrentIndex => System.Array.IndexOf(sceneOrder, SceneManager.GetActiveScene().name);

        public void GoToNext()
        {
            int current = CurrentIndex;
            if (current < 0) GoTo(sceneOrder[0]);
            else if (current + 1 >= sceneOrder.Length) EndExperience();
            else GoTo(sceneOrder[current + 1]);
        }

        public void Restart() => GoTo(sceneOrder[0]);

        public void GoTo(string sceneName)
        {
            if (IsTransitioning) return;
            StartCoroutine(LoadRoutine(sceneName));
        }

        public void EndExperience()
        {
            if (IsTransitioning) return;
            StartCoroutine(EndRoutine());
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            IsTransitioning = true;
            Debug.Log($"[Sequencer] {Time.time:F1}s  -> {sceneName}");
            core.EventSystem.RaiseSceneEnding(SceneManager.GetActiveScene().name);
            yield return Fader.FadeOut(fadeOutDuration);
            yield return new WaitForSeconds(holdWhite);

            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (load == null)
            {
                Debug.LogError($"[Sequencer] Could not load '{sceneName}'. Is it in File > Build Profiles > Scene List?");
                Fader.FadeIn(fadeInDuration);
                IsTransitioning = false;
                yield break;
            }
            while (!load.isDone) yield return null;

            IsTransitioning = false;
            yield return StartScene();
        }

        IEnumerator StartScene()
        {
            for (int i = 0; i < Mathf.Max(1, spawnSettleFrames); i++) yield return null;

            var sceneName = SceneManager.GetActiveScene().name;
            try
            {
                var spawn = FindAnyObjectByType<PlayerSpawn>();
                if (spawn) teleporter.Teleport(spawn.transform);
                else Debug.LogWarning($"[Sequencer] No PlayerSpawn in '{sceneName}'; the player starts wherever they physically stand.");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }

            Fader.FadeIn(fadeInDuration);
            core.EventSystem.RaiseSceneStarted(sceneName);
        }

        IEnumerator EndRoutine()
        {
            IsTransitioning = true;
            Debug.Log($"[Sequencer] {Time.time:F1}s  -> END");
            core.EventSystem.RaiseSceneEnding(SceneManager.GetActiveScene().name);
            yield return Fader.FadeOut(fadeOutDuration);
            core.EventSystem.RaiseExperienceEnded();

            IsTransitioning = false;
            if (!loopAfterEnding) yield break;
            yield return new WaitForSeconds(endingHoldDuration);
            if (Fader.Alpha < 1f) yield break;
            Restart();
        }
    }
}
