using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using PolyAndOlly.Core;
using PolyAndOlly.Lobby;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Master Pause Controller for all gameplay scenes.
    /// Manages Time.timeScale = 0f, AudioListener.pause, hardware cursor unconstrained state,
    /// and seamlessly hosts Resume, Reassign (JoinManager overlay), Settings, and Back to Main Menu.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        public static PauseMenuController Instance { get; private set; }

        [Header("Root Views")]
        [SerializeField] private GameObject pauseCanvasRoot;
        [SerializeField] private GameObject pauseMenuPanel;
        [SerializeField] private MenuNavigator menuNavigator;

        [Header("Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button journalButton;
        [SerializeField] private Button controlButton;
        [SerializeField] private Button settingButton;
        [SerializeField] private Button backButton;

        [Header("Journal Menu (Inspector)")]
        [Tooltip("Ya/Tidak: Tampilkan menu Jurnal di dalam Pause Menu")]
        [SerializeField] private bool tampilkanMenuJurnal = true;

        [Header("Sub-Panels")]
        [SerializeField] private JoinManagerController joinManagerOverlay;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private JournalPanelUI journalPanel;

        [Header("Hints")]
        [SerializeField] private TMP_Text footerHintText;

        public bool IsPaused => _isPaused;
        public bool TampilkanMenuJurnal
        {
            get => tampilkanMenuJurnal;
            set
            {
                tampilkanMenuJurnal = value;
                if (journalButton != null) journalButton.gameObject.SetActive(tampilkanMenuJurnal);
            }
        }
        public static event Action<bool> OnPauseStateChanged;

        private bool _isPaused = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (journalButton != null) journalButton.onClick.AddListener(OpenJournal);
            if (controlButton != null) controlButton.onClick.AddListener(OpenControls);
            if (settingButton != null) settingButton.onClick.AddListener(OpenSettings);
            if (backButton != null) backButton.onClick.AddListener(BackToMainMenu);

            if (journalPanel != null)
            {
                journalPanel.OnBackRequested += ReturnFromSubPanel;
                journalPanel.gameObject.SetActive(false);
            }

            if (joinManagerOverlay != null)
            {
                joinManagerOverlay.OnBackRequested += ReturnFromSubPanel;
                joinManagerOverlay.OnReassignFinished += ReturnFromSubPanel;
                joinManagerOverlay.gameObject.SetActive(false);
            }

            if (settingsPanel != null)
            {
                var sp = settingsPanel.GetComponent<SettingsPanel>();
                if (sp != null)
                {
                    sp.OnBackClicked += ReturnFromSubPanel;
                }
                settingsPanel.SetActive(false);
            }

            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(false);
            }

            if (menuNavigator != null)
            {
                menuNavigator.OnBackTriggered += HandleRootNavigatorBack;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            if (_isPaused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        private void Update()
        {
            // Do not run pause logic if on SC_MainMenu
            string currentScene = SceneManager.GetActiveScene().name;
            if (string.Equals(currentScene, "SC_MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                if (_isPaused) Resume();
                return;
            }

            if (!_isPaused)
            {
                // Open Pause Menu on Start / Escape
                if (PlayerActionMapping.IsAnyPausePressed())
                {
                    Pause();
                }
                else if (tampilkanMenuJurnal && TryDetectJournalShortcutPress(out InputSourceType journalSrc, out Gamepad journalPad))
                {
                    if (Chapter1.StudyMonument.GeometryStudyGuideUI.Instance == null || !Chapter1.StudyMonument.GeometryStudyGuideUI.Instance.IsOpen)
                    {
                        OpenJournalDirectly(journalSrc, journalPad);
                    }
                }
            }
            else
            {
                // If a sub-panel is open, let the sub-panel handle its own back inputs
                if (joinManagerOverlay != null && joinManagerOverlay.gameObject.activeSelf)
                {
                    return;
                }
                if (settingsPanel != null && settingsPanel.activeSelf)
                {
                    var sp = settingsPanel.GetComponent<SettingsPanel>();
                    if (sp != null && sp.ActiveTab == 0 && sp.CurrentKontrolSubPage != KontrolSubPage.Main)
                    {
                        return;
                    }
                    if (PlayerActionMapping.IsAnyPausePressed())
                    {
                        ReturnFromSubPanel();
                    }
                    return;
                }
                if (journalPanel != null && journalPanel.gameObject.activeSelf)
                {
                    return;
                }

                // If on root pause menu, pressing Y opens Journal directly
                if (tampilkanMenuJurnal && TryDetectJournalShortcutPress(out InputSourceType journalSrc, out Gamepad journalPad))
                {
                    ActiveInputDeviceTracker.ReportInputSource(journalSrc, journalPad);
                    OpenJournal();
                    return;
                }

                UpdateFooterHint(false);

                // If on root pause menu, pressing Pause / Start / Esc again resumes the game immediately
                if (PlayerActionMapping.IsAnyPausePressed())
                {
                    Resume();
                }
            }
        }

        private InputPromptMode? _lastPausePromptMode;

        private void UpdateFooterHint(bool force = false)
        {
            if (footerHintText == null) return;

            InputPromptMode mode = ActiveInputDeviceTracker.GetSharedMenuMode();
            if (!force && _lastPausePromptMode.HasValue && _lastPausePromptMode.Value == mode)
            {
                return;
            }
            _lastPausePromptMode = mode;

            footerHintText.text = mode == InputPromptMode.GamepadOnly
                ? "<color=#FFE066>[☰ Start]</color> Lanjut   |   <color=#FFE066>[D-Pad / L-Stick]</color> Navigasi   |   <color=#FFE066>[A]</color> Pilih"
                : "<color=#FFE066>[Esc]</color> Lanjut   |   <color=#FFE066>[W / S / Panah]</color> Navigasi   |   <color=#FFE066>[Enter / Space]</color> Pilih";
        }

        public void Pause()
        {
            if (_isPaused) return;

            _isPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;

            CameraInputRouting.SetCursorLocked(false);

            if (pauseCanvasRoot != null) pauseCanvasRoot.SetActive(true);
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
            if (joinManagerOverlay != null) joinManagerOverlay.gameObject.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (journalPanel != null) journalPanel.gameObject.SetActive(false);
            if (journalButton != null) journalButton.gameObject.SetActive(tampilkanMenuJurnal);

            UpdateFooterHint(true);

            if (menuNavigator != null)
            {
                menuNavigator.SelectFirstValidButton(0); // Focus Resume
            }

            Debug.Log("<color=yellow>[PauseMenuController]</color> Game Paused (timeScale = 0, Audio paused).");
            OnPauseStateChanged?.Invoke(true);
        }

        public void Resume()
        {
            if (!_isPaused) return;

            _isPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
            if (joinManagerOverlay != null) joinManagerOverlay.gameObject.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (journalPanel != null) journalPanel.gameObject.SetActive(false);

            UpdateFooterHint(true);
            if (pauseCanvasRoot != null) pauseCanvasRoot.SetActive(false);

            CameraInputRouting.UpdateCursorLock(false);

            Debug.Log("<color=green>[PauseMenuController]</color> Game Resumed (timeScale = 1).");
            OnPauseStateChanged?.Invoke(false);
        }

        public void OpenControls()
        {
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);

            if (joinManagerOverlay != null)
            {
                joinManagerOverlay.gameObject.SetActive(true);
                joinManagerOverlay.SetupMode(JoinManagerMode.Reassign);
            }
        }

        public void OpenJournal()
        {
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
            if (journalPanel != null)
            {
                journalPanel.gameObject.SetActive(true);
                journalPanel.OpenJournal(
                    ReturnFromSubPanel,
                    ActiveInputDeviceTracker.LastActiveSource,
                    ActiveInputDeviceTracker.LastActiveGamepad);
            }
        }

        public void OpenJournalDirectly()
        {
            OpenJournalDirectly(null, null);
        }

        public void OpenJournalDirectly(InputSourceType? initialSource, Gamepad initialPad = null)
        {
            if (_isPaused) return;

            if (initialSource.HasValue)
            {
                ActiveInputDeviceTracker.ReportInputSource(initialSource.Value, initialPad);
            }

            _isPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;

            CameraInputRouting.SetCursorLocked(false);

            if (pauseCanvasRoot != null) pauseCanvasRoot.SetActive(true);
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
            if (joinManagerOverlay != null) joinManagerOverlay.gameObject.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);

            if (journalPanel != null)
            {
                journalPanel.gameObject.SetActive(true);
                journalPanel.OpenJournal(
                    () =>
                    {
                        Resume();
                    },
                    initialSource,
                    initialPad);
            }

            Debug.Log("<color=yellow>[PauseMenuController]</color> Jurnal dibuka langsung via shortcut L1 / Y.");
            OnPauseStateChanged?.Invoke(true);
        }

        private static bool TryDetectJournalShortcutPress(out InputSourceType source, out Gamepad pressedPad)
        {
            var kb = Keyboard.current;
            if (kb != null && kb.yKey.wasPressedThisFrame)
            {
                source = ActiveInputDeviceTracker.LastActiveSource == InputSourceType.KeyboardProfile2
                    ? InputSourceType.KeyboardProfile2
                    : InputSourceType.KeyboardProfile1;
                pressedPad = null;
                return true;
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                var g = Gamepad.all[i];
                if (g != null && g.leftShoulder.wasPressedThisFrame)
                {
                    source = InputSourceType.GamepadDevice;
                    pressedPad = g;
                    return true;
                }
            }

            var pad = Gamepad.current;
            if (pad != null && pad.leftShoulder.wasPressedThisFrame)
            {
                source = InputSourceType.GamepadDevice;
                pressedPad = pad;
                return true;
            }

            source = InputSourceType.KeyboardProfile1;
            pressedPad = null;
            return false;
        }

        public void OpenSettings()
        {
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
            }
            else
            {
                Debug.Log("<color=yellow>[PauseMenuController]</color> Settings sub-panel will be fully wired in Stage 6.");
            }
        }

        public void ReturnFromSubPanel()
        {
            if (joinManagerOverlay != null) joinManagerOverlay.gameObject.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (journalPanel != null) journalPanel.gameObject.SetActive(false);

            UpdateFooterHint(true);

            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(true);
            }

            if (menuNavigator != null)
            {
                menuNavigator.SelectFirstValidButton(0);
            }
        }

        public void BackToMainMenu()
        {
            Debug.Log("<color=yellow>[PauseMenuController]</color> Returning to Main Menu...");

            _isPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            CameraInputRouting.SetCursorLocked(false);

            // Flush save before transitioning to SC_MainMenu
            if (pauseCanvasRoot != null) pauseCanvasRoot.SetActive(false);

            SceneManager.LoadScene("SC_MainMenu");
        }

        private void HandleRootNavigatorBack()
        {
            // Pressing Back on root Pause menu acts as Resume
            Resume();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitSceneLoadedLifecycle()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsurePauseMenuInScene(scene.name);
        }

        /// <summary>
        /// Auto-spawns the PauseMenuCanvas prefab additively in gameplay scenes if missing.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnRuntimeAfterSceneLoad()
        {
            EnsurePauseMenuInScene(null);
        }

        public static void EnsurePauseMenuInScene(string sceneName = null)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                sceneName = SceneManager.GetActiveScene().name;
            }

            if (string.Equals(sceneName, "SC_MainMenu", StringComparison.OrdinalIgnoreCase))
            {
                if (Instance != null)
                {
                    Instance.Resume();
                    if (Instance.pauseCanvasRoot != null) Instance.pauseCanvasRoot.SetActive(false);
                }
                return;
            }

            // Ensure EventSystem exists in gameplay scene so mouse pointer and UI raycasts function
            EnsureEventSystemInScene();

            if (Instance == null)
            {
#if UNITY_6000_0_OR_NEWER
                var existing = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
#else
                var existing = UnityEngine.Object.FindObjectOfType<PauseMenuController>(true);
#endif
                if (existing != null)
                {
                    Instance = existing;
                    return;
                }

                var prefab = Resources.Load<GameObject>("Prefabs/PauseMenuCanvas");
                if (prefab == null)
                {
                    // Fallback search
                    prefab = AssetDatabaseLoadPrefabFallback();
                }

                if (prefab != null)
                {
                    var go = Instantiate(prefab);
                    go.name = "PauseMenuCanvas";
                    DontDestroyOnLoad(go);
                    Debug.Log("<color=green>[PauseMenuController]</color> Auto-spawned PauseMenuCanvas for gameplay scene: " + sceneName);
                }
            }
        }

        private static void EnsureEventSystemInScene()
        {
            if (EventSystem.current == null)
            {
#if UNITY_6000_0_OR_NEWER
                var es = UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
#else
                var es = UnityEngine.Object.FindObjectOfType<EventSystem>(true);
#endif
                if (es == null)
                {
                    var esGO = new GameObject("EventSystem");
                    es = esGO.AddComponent<EventSystem>();
                    esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                    DontDestroyOnLoad(esGO);
                    Debug.Log("<color=cyan>[PauseMenuController]</color> Auto-created EventSystem for gameplay scene.");
                }
            }
        }

        private static GameObject AssetDatabaseLoadPrefabFallback()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab");
#else
            return null;
#endif
        }
    }
}
