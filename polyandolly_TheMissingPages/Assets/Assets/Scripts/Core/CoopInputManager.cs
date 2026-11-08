using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;
using UnityEngine.SceneManagement;
using PolyAndOlly.Player;
using PolyAndOlly.Cameras;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.Core
{
    /// <summary>
    /// Gameplay Input Manager placed on GameManager in the gameplay scene.
    /// In solo testing mode with 1 gamepad, it binds that controller exclusively to the selected character (Poly or Olly)
    /// and cleanly disables input on the unselected character so it remains idle without errors or accidental movements.
    /// </summary>
    public class CoopInputManager : MonoBehaviour
    {
        [Header("Character References")]
        [Tooltip("Poly's controller component. If unassigned, automatically finds PolyController in scene.")]
        [SerializeField] private PolyController polyController;
        [Tooltip("Poly's PlayerInput component. If unassigned, queried from polyController.")]
        [SerializeField] private PlayerInput polyPlayerInput;

        [Space(6)]
        [Tooltip("Olly's controller component. If unassigned, automatically finds OllyController in scene.")]
        [SerializeField] private OllyController ollyController;
        [Tooltip("Olly's PlayerInput component. If unassigned, queried from ollyController.")]
        [SerializeField] private PlayerInput ollyPlayerInput;

        [Header("Editor & Direct Scene Play Fallback")]
        [Tooltip("Character to assign if playing directly from this gameplay scene without going through the Character Select menu.")]
        [SerializeField] private PlayerType editorFallbackCharacter = PlayerType.Poly;
        [Tooltip("If true, overrides GameData in the Unity Editor to force testing the character specified in editorFallbackCharacter.")]
        [SerializeField] private bool forceEditorFallback = false;

        [Header("Menu Return Options")]
        [Tooltip("Name of the Character Selection Scene to return to.")]
        [SerializeField] private string characterSelectSceneName = "CharacterSelectScene";
        [Tooltip("If true, pressing Escape, 'M', or Gamepad Select/Back returns to the Character Select Menu.")]
        [SerializeField] private bool enableReturnToMenuShortcut = true;

        [Header("Overlay & Startup Flow")]
        [Tooltip("If true, initial input assignment in Start() is deferred until explicitly triggered (e.g. by ChapterDeviceSelectOverlay).")]
        [SerializeField] private bool deferInitialAssignment = false;
        public bool DeferInitialAssignment { get => deferInitialAssignment; set => deferInitialAssignment = value; }

        [Header("Debug")]
        [SerializeField] private bool logDebugInfo = true;

        public static CoopInputManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            FindReferencesIfMissing();
        }

        private void OnEnable()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            CameraInputRouting.SetCursorLocked(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            CameraInputRouting.SetCursorLocked(false);
        }

        private void Start()
        {
            if (!deferInitialAssignment)
            {
                ApplyCharacterInputAssignment();
            }
        }

        private void Update()
        {

            // Keep hardware cursor state synchronized with active co-op mouse look
            bool isOverlayActive = (PolyAndOlly.UI.PauseMenuController.Instance != null && PolyAndOlly.UI.PauseMenuController.Instance.IsPaused) || Time.timeScale == 0f;
            CameraInputRouting.UpdateCursorLock(isOverlayActive);
        }

        private void CheckReturnToMenuInput()
        {
            bool returnPressed = false;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.mKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    returnPressed = true;
                }
            }

            Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            if (pad != null && pad.selectButton.wasPressedThisFrame)
            {
                returnPressed = true;
            }

            if (returnPressed)
            {
                ReturnToCharacterSelect();
            }
        }

        /// <summary>
        /// Returns to the Character Selection Menu.
        /// </summary>
        public void ReturnToCharacterSelect()
        {
            CameraInputRouting.SetCursorLocked(false);
            if (logDebugInfo)
            {
                Debug.Log($"<color=yellow>[CoopInputManager]</color> Returning to Character Select Scene: '{characterSelectSceneName}'...");
            }
            SceneManager.LoadScene(characterSelectSceneName);
        }

        /// <summary>
        /// Automatically locates Poly and Olly in the scene if references were left unassigned in Inspector.
        /// </summary>
        private void FindReferencesIfMissing()
        {
            if (polyController == null)
            {
                polyController = Object.FindAnyObjectByType<PolyController>();
            }

            if (polyController != null && polyPlayerInput == null)
            {
                polyPlayerInput = polyController.GetComponent<PlayerInput>();
            }

            if (ollyController == null)
            {
                ollyController = Object.FindAnyObjectByType<OllyController>();
            }

            if (ollyController != null && ollyPlayerInput == null)
            {
                ollyPlayerInput = ollyController.GetComponent<PlayerInput>();
            }
        }

        /// <summary>
        /// Reads selection from GameData and configures input for co-op:
        /// - Both Poly and Olly are ALWAYS kept active.
        /// - If 2 gamepads are connected: Gamepad 1 -> Poly, Gamepad 2 -> Olly.
        /// - If 1 gamepad is connected: Gamepad 1 -> Poly, Olly uses Keyboard (Arrow Keys).
        /// - If 0 gamepads are connected (Keyboard only): Poly uses WASD, Olly uses Arrow Keys.
        /// </summary>
        public void ApplyCharacterInputAssignment()
        {
            FindReferencesIfMissing();

            if (polyController != null) polyController.SetInputActive(true);
            if (ollyController != null) ollyController.SetInputActive(true);

            Gamepad gamepad1 = Gamepad.all.Count > 0 ? Gamepad.all[0] : null;
            Gamepad gamepad2 = Gamepad.all.Count > 1 ? Gamepad.all[1] : null;
            Keyboard primaryKeyboard = Keyboard.current;

            // 1. If an active session exists from LobbyPrototype / LobbySessionData:
            if (PolyAndOlly.Lobby.LobbySessionData.HasSession)
            {
                var p1 = PolyAndOlly.Lobby.LobbySessionData.Player1;
                var p2 = PolyAndOlly.Lobby.LobbySessionData.Player2;

                if (p1 != null) p1.ResolveGamepad();
                if (p2 != null) p2.ResolveGamepad();

                bool isPolyP1 = (GameData.SelectedPlayerType == PlayerType.Poly);
                var polySlot = isPolyP1 ? p1 : p2;
                var ollySlot = isPolyP1 ? p2 : p1;

                if (logDebugInfo)
                {
                    Debug.Log($"<color=cyan>[CoopInputManager]</color> Applying Lobby Session: " +
                              $"Poly = {polySlot?.GetProfileDisplayName()} | Olly = {ollySlot?.GetProfileDisplayName()}");
                }

                if (polyController != null && polySlot != null)
                {
                    polyController.SetInputProfile(polySlot.sourceType, polySlot.gamepad);
                    bool pairKb = (polySlot.sourceType == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1);
                    ConfigureCharacterInput(polyController, polyPlayerInput, polySlot.gamepad,
                        pairKb ? primaryKeyboard : null, "Poly", pairKb);
                }

                if (ollyController != null && ollySlot != null)
                {
                    ollyController.SetInputProfile(ollySlot.sourceType, ollySlot.gamepad);
                    // Avoid pairing keyboard to both players' PlayerInput to prevent 'already paired' exception
                    bool pairKb = (ollySlot.sourceType == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1 &&
                                   (polySlot == null || polySlot.sourceType != PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1));
                    ConfigureCharacterInput(ollyController, ollyPlayerInput, ollySlot.gamepad,
                        pairKb ? primaryKeyboard : null, "Olly", pairKb);
                }
                return;
            }

            // 2. Direct Scene Play Fallback (when Lobby was bypassed in Unity Editor)
            PlayerType activeChar = DetermineActiveCharacter();
            bool isPolyPrimary = (activeChar == PlayerType.Poly);

            PolyAndOlly.Lobby.InputSourceType p1Source = (gamepad1 != null)
                ? PolyAndOlly.Lobby.InputSourceType.GamepadDevice
                : PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1;
            Gamepad p1Gamepad = gamepad1;

            PolyAndOlly.Lobby.InputSourceType p2Source = (gamepad2 != null)
                ? PolyAndOlly.Lobby.InputSourceType.GamepadDevice
                : PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2;
            Gamepad p2Gamepad = gamepad2;

            var polySource = isPolyPrimary ? p1Source : p2Source;
            var polyPad = isPolyPrimary ? p1Gamepad : p2Gamepad;

            var ollySource = isPolyPrimary ? p2Source : p1Source;
            var ollyPad = isPolyPrimary ? p2Gamepad : p1Gamepad;

            if (polyController != null)
            {
                polyController.SetInputProfile(polySource, polyPad);
            }

            if (ollyController != null)
            {
                ollyController.SetInputProfile(ollySource, ollyPad);
            }

            if (logDebugInfo)
            {
                Debug.Log($"<color=cyan>[CoopInputManager]</color> Applying Standalone Fallback: " +
                          $"Poly = {polySource} (Pad: {polyPad?.displayName ?? "None"}) | " +
                          $"Olly = {ollySource} (Pad: {ollyPad?.displayName ?? "None"})");
            }

            // Configure PlayerInput safely to prevent 'Keyboard already paired' exception
            bool polyWantsKb = (polySource == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1);
            bool ollyWantsKb = (ollySource == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1);

            ConfigureCharacterInput(polyController, polyPlayerInput, polyPad,
                polyWantsKb ? primaryKeyboard : null, "Poly", polyWantsKb);

            ConfigureCharacterInput(ollyController, ollyPlayerInput, ollyPad,
                (ollyWantsKb && !polyWantsKb) ? primaryKeyboard : null, "Olly", ollyWantsKb && !polyWantsKb);
        }

        /// <summary>
        /// Configures a character's input with its dedicated gamepad or keyboard layout.
        /// </summary>
        private void ConfigureCharacterInput(
            BasePlayerController controller,
            PlayerInput pInput,
            Gamepad dedicatedGamepad,
            Keyboard keyboard,
            string characterName,
            bool allowPairKeyboard)
        {
            if (controller == null) return;
            controller.SetInputActive(true);

            if (pInput != null)
            {
                pInput.enabled = true;
                pInput.neverAutoSwitchControlSchemes = true;

                try
                {
                    if (dedicatedGamepad != null)
                    {
                        if (pInput.user.valid)
                        {
                            pInput.user.UnpairDevices();
                            InputUser.PerformPairingWithDevice(dedicatedGamepad, pInput.user);
                            pInput.SwitchCurrentControlScheme("Gamepad", dedicatedGamepad);
                        }

                        if (logDebugInfo)
                        {
                            Debug.Log($"<color=green>[CoopInputManager]</color> Bound Dedicated Gamepad ({dedicatedGamepad.displayName}) to <b>{characterName}</b>.");
                        }
                    }
                    else if (allowPairKeyboard && keyboard != null)
                    {
                        if (pInput.user.valid)
                        {
                            pInput.user.UnpairDevices();
                            InputUser.PerformPairingWithDevice(keyboard, pInput.user);
                            if (Mouse.current != null)
                            {
                                InputUser.PerformPairingWithDevice(Mouse.current, pInput.user);
                            }
                            pInput.SwitchCurrentControlScheme("Keyboard&Mouse", keyboard);
                        }

                        if (logDebugInfo)
                        {
                            Debug.Log($"<color=yellow>[CoopInputManager]</color> Bound Keyboard to <b>{characterName}</b> (Independent Co-op layout).");
                        }
                    }
                    else
                    {
                        // Keyboard cannot be paired to multiple InputUsers simultaneously in Unity.
                        // Unpair cleanly and allow BasePlayerController's Standalone Fallback to read dedicated keys without errors.
                        if (pInput.user.valid)
                        {
                            pInput.user.UnpairDevices();
                        }

                        if (logDebugInfo)
                        {
                            Debug.Log($"<color=yellow>[CoopInputManager]</color> <b>{characterName}</b> using Standalone Hardware Fallback layout.");
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    if (logDebugInfo)
                    {
                        Debug.LogWarning($"<color=orange>[CoopInputManager]</color> PlayerInput scheme binding for {characterName} deferred to fallback: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Resolves which character should be active, handling editor fallbacks if menu was bypassed.
        /// </summary>
        private PlayerType DetermineActiveCharacter()
        {
#if UNITY_EDITOR
            if (forceEditorFallback)
            {
                Debug.Log($"[CoopInputManager] Force Editor Fallback is enabled: {editorFallbackCharacter}");
                return editorFallbackCharacter;
            }
#endif

            if (!GameData.HasSelectedFromMenu)
            {
                Debug.LogWarning($"<color=orange>[CoopInputManager]</color> Scene loaded directly without Character Select Menu. " +
                                 $"Using Editor Fallback: <b>{editorFallbackCharacter}</b>. (To select via menu, run the Menu scene first).");
                return editorFallbackCharacter;
            }

            return GameData.SelectedPlayerType;
        }

        /// <summary>
        /// Handles gamepad plug/unplug events at runtime without breaking input.
        /// </summary>
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad)
            {
                if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
                {
                    if (logDebugInfo)
                    {
                        Debug.Log($"<color=cyan>[CoopInputManager]</color> Gamepad connected ({device.displayName}). Re-assigning input...");
                    }
                    ApplyCharacterInputAssignment();
                }
                else if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
                {
                    if (logDebugInfo)
                    {
                        Debug.LogWarning($"<color=orange>[CoopInputManager]</color> Gamepad disconnected ({device.displayName}). Re-assigning input...");
                    }
                    ApplyCharacterInputAssignment();
                }
            }
        }

        /// <summary>
        /// Global runtime safeguard: Automatically ensures Poly, Olly, CoopSplitScreen_System,
        /// and GameManager with CoopInputManager exist in any gameplay scene (Chapter 1 - 5),
        /// whether launched from Character Selection or directly in Play Mode in the Editor.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitSceneLoadedLifecycle()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureManagerInScene(scene.name);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnRuntimeAfterSceneLoad()
        {
            EnsureManagerInScene(null);
        }

        private static void EnsureManagerInScene(string sceneName = null)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                var activeScene = SceneManager.GetActiveScene();
                sceneName = activeScene.name;
            }
            bool isGameplayChapter = sceneName.StartsWith("SC_Chapter") || sceneName.Contains("Chapter") || sceneName == "SampleScene";

#if UNITY_6000_0_OR_NEWER
            var poly = Object.FindAnyObjectByType<PolyController>();
            var olly = Object.FindAnyObjectByType<OllyController>();
#else
            var poly = Object.FindObjectOfType<PolyController>();
            var olly = Object.FindObjectOfType<OllyController>();
#endif

            // In gameplay chapter scenes, dynamically bootstrap missing characters if needed
            if (isGameplayChapter)
            {
                if (poly == null)
                {
                    GameObject polyPrefab = Resources.Load<GameObject>("Prefabs/Poly_Player");
                    if (polyPrefab != null)
                    {
                        GameObject polyGO = Object.Instantiate(polyPrefab, new Vector3(-2.0f, 0.5f, 0f), Quaternion.identity);
                        polyGO.name = "Poly";
                        polyGO.tag = "Player";
                        poly = polyGO.GetComponent<PolyController>();
                        Debug.Log("<color=cyan>[CoopInputManager]</color> Auto-bootstrapped Poly_Player in " + sceneName);
                    }
                }

                if (olly == null)
                {
                    GameObject ollyPrefab = Resources.Load<GameObject>("Prefabs/Olly_Player");
                    if (ollyPrefab != null)
                    {
                        GameObject ollyGO = Object.Instantiate(ollyPrefab, new Vector3(2.0f, 0.5f, 0f), Quaternion.identity);
                        ollyGO.name = "Olly";
                        ollyGO.tag = "Player";
                        olly = ollyGO.GetComponent<OllyController>();
                        Debug.Log("<color=cyan>[CoopInputManager]</color> Auto-bootstrapped Olly_Player in " + sceneName);
                    }
                }

#if UNITY_6000_0_OR_NEWER
                var splitScreen = Object.FindAnyObjectByType<DynamicSplitScreen>();
                var camControllers = Object.FindObjectsByType<CameraController>(FindObjectsSortMode.None);
#else
                var splitScreen = Object.FindObjectOfType<DynamicSplitScreen>();
                var camControllers = Object.FindObjectsOfType<CameraController>();
#endif
                if (splitScreen == null && (camControllers == null || camControllers.Length == 0))
                {
                    GameObject camPrefab = Resources.Load<GameObject>("Prefabs/CoopSplitScreen_System");
                    if (camPrefab != null)
                    {
                        GameObject camGO = Object.Instantiate(camPrefab);
                        camGO.name = "CoopSplitScreen_System";
                        SettingsService.ApplyAllCameraSettings();
                        Debug.Log("<color=cyan>[CoopInputManager]</color> Auto-bootstrapped CoopSplitScreen_System with HD camera settings in " + sceneName);
                    }
                }

                // Clean up duplicate audio listener on standalone Main Camera
                GameObject mainCam = GameObject.Find("Main Camera");
                if (mainCam != null)
                {
                    AudioListener al = mainCam.GetComponent<AudioListener>();
                    if (al != null && al.enabled)
                    {
                        al.enabled = false;
                    }
                }

            }

            // Ensure GameManager with CoopInputManager exists
            if (poly != null || olly != null || isGameplayChapter)
            {
#if UNITY_6000_0_OR_NEWER
                var coop = Object.FindAnyObjectByType<CoopInputManager>();
#else
                var coop = Object.FindObjectOfType<CoopInputManager>();
#endif
                if (coop == null)
                {
                    GameObject gm = GameObject.Find("GameManager");
                    if (gm == null)
                    {
                        gm = new GameObject("GameManager");
                    }
                    coop = gm.AddComponent<CoopInputManager>();
                    Debug.Log("<color=cyan>[CoopInputManager]</color> Auto-ensured CoopInputManager on GameManager in " + sceneName);
                }

                coop.polyController = poly;
                coop.ollyController = olly;

                coop.ApplyCharacterInputAssignment();
            }
        }
    }
}

