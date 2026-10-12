using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;
using UnityEngine.SceneManagement;
using PolyAndOlly.Player;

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

        [Header("Debug")]
        [SerializeField] private bool logDebugInfo = true;

        private void Awake()
        {
            FindReferencesIfMissing();
        }

        private void OnEnable()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
        }

        private void Start()
        {
            ApplyCharacterInputAssignment();
        }

        private void Update()
        {
            if (enableReturnToMenuShortcut)
            {
                CheckReturnToMenuInput();
            }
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
        /// Reads selection from GameData (or editor fallback) and assigns the single gamepad exclusively to that character.
        /// </summary>
        public void ApplyCharacterInputAssignment()
        {
            FindReferencesIfMissing();

            // 1. Determine active character (GameData vs Fallback)
            PlayerType activeCharacter = DetermineActiveCharacter();

            // 2. Fetch the first connected Gamepad (or fallback to Keyboard if no gamepad is connected)
            Gamepad primaryGamepad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            Keyboard primaryKeyboard = Keyboard.current;

            if (logDebugInfo)
            {
                string deviceName = primaryGamepad != null ? primaryGamepad.displayName : (primaryKeyboard != null ? "Keyboard Fallback" : "None");
                Debug.Log($"<color=cyan>[CoopInputManager]</color> Applying Input Setup. Active Character: <b>{activeCharacter}</b> | Primary Device: <b>{deviceName}</b>");
            }

            // 3. Configure Input based on selection
            if (activeCharacter == PlayerType.Poly)
            {
                ConfigureSoloInput(
                    activeController: polyController,
                    activePlayerInput: polyPlayerInput,
                    inactiveController: ollyController,
                    inactivePlayerInput: ollyPlayerInput,
                    gamepad: primaryGamepad,
                    keyboard: primaryKeyboard,
                    characterName: "Poly"
                );
            }
            else // Olly
            {
                ConfigureSoloInput(
                    activeController: ollyController,
                    activePlayerInput: ollyPlayerInput,
                    inactiveController: polyController,
                    inactivePlayerInput: polyPlayerInput,
                    gamepad: primaryGamepad,
                    keyboard: primaryKeyboard,
                    characterName: "Olly"
                );
            }
        }

        /// <summary>
        /// Connects devices to the active character and cleanly shuts down input on the inactive character.
        /// </summary>
        private void ConfigureSoloInput(
            BasePlayerController activeController,
            PlayerInput activePlayerInput,
            BasePlayerController inactiveController,
            PlayerInput inactivePlayerInput,
            Gamepad gamepad,
            Keyboard keyboard,
            string characterName)
        {
            // --- INACTIVE CHARACTER DEACTIVATION ---
            if (inactivePlayerInput != null)
            {
                // Unpair any lingering devices so they don't capture inputs
                if (inactivePlayerInput.user.valid)
                {
                    inactivePlayerInput.user.UnpairDevices();
                }
                inactivePlayerInput.enabled = false;
            }

            if (inactiveController != null)
            {
                // Disables PlayerInput and standalone polling fallback, resetting velocities
                inactiveController.SetInputActive(false);
            }

            // --- ACTIVE CHARACTER ACTIVATION ---
            if (activeController != null)
            {
                activeController.SetInputActive(true);
            }

            if (activePlayerInput != null)
            {
                activePlayerInput.enabled = true;

                // Bind devices to active PlayerInput
                activePlayerInput.neverAutoSwitchControlSchemes = false;

                if (gamepad != null)
                {
                    // Pair physical gamepad, and also pair keyboard & mouse so developer can test on either device seamlessly
                    if (activePlayerInput.user.valid)
                    {
                        activePlayerInput.user.UnpairDevices();
                        InputUser.PerformPairingWithDevice(gamepad, activePlayerInput.user);
                        if (keyboard != null)
                        {
                            InputUser.PerformPairingWithDevice(keyboard, activePlayerInput.user);
                        }
                        if (Mouse.current != null)
                        {
                            InputUser.PerformPairingWithDevice(Mouse.current, activePlayerInput.user);
                        }
                    }
                    activePlayerInput.SwitchCurrentControlScheme("Gamepad", gamepad);

                    if (logDebugInfo)
                    {
                        Debug.Log($"<color=green>[CoopInputManager]</color> Successfully bound Gamepad ({gamepad.displayName}) and Keyboard/Mouse to <b>{characterName}</b>.");
                    }
                }
                else if (keyboard != null)
                {
                    // Fallback to keyboard if testing without a physical gamepad plugged in
                    if (activePlayerInput.user.valid)
                    {
                        activePlayerInput.user.UnpairDevices();
                        InputUser.PerformPairingWithDevice(keyboard, activePlayerInput.user);
                        if (Mouse.current != null)
                        {
                            InputUser.PerformPairingWithDevice(Mouse.current, activePlayerInput.user);
                        }
                    }
                    activePlayerInput.SwitchCurrentControlScheme("Keyboard&Mouse", keyboard);

                    if (logDebugInfo)
                    {
                        Debug.Log($"<color=yellow>[CoopInputManager]</color> No gamepad detected. Bound Keyboard to <b>{characterName}</b>.");
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[CoopInputManager] PlayerInput component not found for active character ({characterName})!");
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
                        Debug.LogWarning($"<color=orange>[CoopInputManager]</color> Gamepad disconnected ({device.displayName}).");
                    }
                }
            }
        }
    }
}
