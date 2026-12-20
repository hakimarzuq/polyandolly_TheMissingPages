using System;

using UnityEngine;

using UnityEngine.InputSystem;

using PolyAndOlly.Player;



namespace PolyAndOlly.Lobby

{

    /// <summary>

    /// Identifies the distinct logical input sources supported in Local Co-op.

    /// Allows a single physical keyboard to be split cleanly into two independent profiles.

    /// </summary>

    public enum InputSourceType

    {

        KeyboardProfile1, // Poly-style / Left side (WASD, L-Shift, Space, E, Q, R/C, F + IJKL/OU when Olly)

        KeyboardProfile2, // Olly-style / Right side (Arrow Keys, R-Shift, Enter/R-Ctrl, Slash/Num0 Interact, Period/Num1 Slam, F TK, IJKL/Num8246 TK XY, O/U/Num97 TK Z)

        GamepadDevice     // Dedicated Gamepad identified by deviceId

    }



    /// <summary>

    /// Represents a player who has joined a lobby slot.

    /// Encapsulates the assigned logical source, physical device ID, and runtime gamepad reference.

    /// </summary>

    [Serializable]

    public class JoinedPlayerInfo

    {

        public int playerIndex; // 0 for Player 1, 1 for Player 2

        public InputSourceType sourceType;

        public int deviceId; // -1 for Keyboard, or Gamepad.deviceId

        public string deviceDisplayName;

        [NonSerialized] public Gamepad gamepad;



        public JoinedPlayerInfo(int playerIndex, InputSourceType sourceType, int deviceId, string deviceDisplayName, Gamepad gamepad = null)

        {

            this.playerIndex = playerIndex;

            this.sourceType = sourceType;

            this.deviceId = deviceId;

            this.deviceDisplayName = deviceDisplayName;

            this.gamepad = gamepad;

        }



        public bool Matches(InputSourceType type, int devId)

        {

            if (sourceType != type) return false;

            if (sourceType == InputSourceType.GamepadDevice)

            {

                return deviceId == devId;

            }

            return true;

        }



        /// <summary>

        /// Re-resolves runtime Gamepad reference across scene transitions by deviceId or playerIndex.

        /// </summary>

        public Gamepad ResolveGamepad()

        {

            if (sourceType != InputSourceType.GamepadDevice) return null;

            if (gamepad != null && gamepad.added) return gamepad;



            // Search by hardware deviceId

            if (deviceId >= 0)

            {

                for (int i = 0; i < Gamepad.all.Count; i++)

                {

                    if (Gamepad.all[i].deviceId == deviceId)

                    {

                        gamepad = Gamepad.all[i];

                        return gamepad;

                    }

                }

            }



            // Fallback by player slot index

            if (playerIndex >= 0 && playerIndex < Gamepad.all.Count)

            {

                gamepad = Gamepad.all[playerIndex];

                return gamepad;

            }



            gamepad = Gamepad.current;

            return gamepad;

        }



        public string GetProfileDisplayName()

        {

            switch (sourceType)

            {

                case InputSourceType.KeyboardProfile1:

                    return "Keyboard (Profile 1: WASD)";

                case InputSourceType.KeyboardProfile2:

                    return "Keyboard (Profile 2: Arrows)";

                case InputSourceType.GamepadDevice:

                    return !string.IsNullOrEmpty(deviceDisplayName)

                        ? $"{deviceDisplayName} (ID: {deviceId})"

                        : $"Gamepad (ID: {deviceId})";

                default:

                    return "Unknown Input Source";

            }

        }



        public string GetControlsSummary()

        {

            switch (sourceType)

            {

                case InputSourceType.KeyboardProfile1:

                    return "Move: WASD | Sprint: L-Shift | Jump: Space | Interact: E | Slam: Q | Grow/Shrink: R/C | TK Grab: F | TK XY: IJKL | TK Z: O/U";

                case InputSourceType.KeyboardProfile2:

                    return "Move: Arrows | Sprint: R-Shift | Jump: Enter/R-Ctrl | Interact: / | Slam: . atau Num1 | TK Grab: F | TK XY: IJKL/Num8246 | TK Z: O/U/Num97";

                case InputSourceType.GamepadDevice:

                    return "Move: L-Stick | Sprint: R1 | Jump: A/Cross | Slam: B/Circle | Poly Shrink/Grow: X/Y | Olly TK PickUp/Drop: X/Y | TK XY: D-Pad | TK Z: RT/LT | Journal: L1";

                default:

                    return string.Empty;

            }

        }

    }



    /// <summary>

    /// Supported action types for dynamic on-screen floating button prompts.

    /// </summary>

    public enum ActionPromptType

    {

        TelekinesisGrab,

        Interact,

        GroundSlam,

        Jump

    }



    /// <summary>

    /// Comprehensive Action Mapping and Hardware Poller for each logical input profile.

    /// Handles New Input System API and Legacy Input fallback simultaneously for 100% responsiveness.

    /// Includes mappings for Join, Leave, Move, Jump, Interact, Slam, and Telekinesis (XY & Z).

    /// </summary>

    public static class PlayerActionMapping

    {

        #region Dynamic Action Key Glyphs

        private static int _consumedUIActionFrame = -1;
        private static float _gameplayActionCooldownUntil = -1f;
        private static float _lastConsumedRecordedTime = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStaticState()
        {
            _consumedUIActionFrame = -1;
            _gameplayActionCooldownUntil = -1f;
            _lastConsumedRecordedTime = -1f;
        }

        /// <summary>
        /// Marks the current frame (plus a short unscaled grace window) as consumed by dialogue/study UI
        /// so Interact (X/E//) or Close (B/Esc) presses cannot leak into puzzles or Ground Slam.
        /// </summary>
        public static void NotifyUIInteractionConsumed(float cooldownSeconds = 0.25f)
        {
            float now = Time.unscaledTime;
            if (now < _lastConsumedRecordedTime)
            {
                ResetStaticState();
            }
            _lastConsumedRecordedTime = now;
            _consumedUIActionFrame = Time.frameCount;
            _gameplayActionCooldownUntil = Mathf.Max(_gameplayActionCooldownUntil, now + cooldownSeconds);
        }

        /// <summary>
        /// Returns true while TutorialGuideUI or GeometryStudyGuideUI is open, or during the short post-open/close grace window.
        /// </summary>
        public static bool IsGameplayBlockedByDialogueOrStudyUI()
        {
            if (PolyAndOlly.UI.TutorialGuideUI.IsOpen) return true;
            var study = Chapter1.StudyMonument.GeometryStudyGuideUI.Instance;
            if (study != null && study.IsOpen) return true;

            float now = Time.unscaledTime;
            if (now < _lastConsumedRecordedTime)
            {
                // Play Mode restarted without domain reload before ResetStaticState ran
                ResetStaticState();
                return false;
            }
            if (Time.frameCount <= _consumedUIActionFrame) return true;
            if (now < _gameplayActionCooldownUntil) return true;
            return false;
        }



        /// <summary>

        /// Returns a short player-friendly button name (e.g. "RB", "F", "E", "X")

        /// based on the active input source and controller hardware.

        /// </summary>

        public static string GetActionKeyName(ActionPromptType action, InputSourceType sourceType, Gamepad pad = null)

        {

            switch (sourceType)

            {

                case InputSourceType.GamepadDevice:

                    switch (action)

                    {

                        case ActionPromptType.TelekinesisGrab: return "X";

                        case ActionPromptType.Interact: return "X";

                        case ActionPromptType.GroundSlam: return "B";

                        case ActionPromptType.Jump: return "A";

                        default: return "";

                    }



                case InputSourceType.KeyboardProfile1:

                    switch (action)

                    {

                        case ActionPromptType.TelekinesisGrab: return "F";

                        case ActionPromptType.Interact: return "E";

                        case ActionPromptType.GroundSlam: return "Q";

                        case ActionPromptType.Jump: return "SPACE";

                        default: return "";

                    }



                case InputSourceType.KeyboardProfile2:

                    switch (action)

                    {

                        case ActionPromptType.TelekinesisGrab: return "F";

                        case ActionPromptType.Interact: return "/";

                        case ActionPromptType.GroundSlam: return ".";

                        case ActionPromptType.Jump: return "ENTER";

                        default: return "";

                    }



                default:

                    return "";

            }

        }



        /// <summary>

        /// Returns a short player-friendly button name based on the specified player controller's active input source.

        /// </summary>

        /// <summary>
        /// Mengecek apakah pemain saat ini menggunakan controller Gamepad atau Keyboard.
        /// Mendukung seamless runtime auto-detection berdasarkan input hardware terkini.
        /// </summary>
        public static bool IsPlayerUsingGamepad(BasePlayerController player)
        {
            // 1. Deteksi aktivitas hardware frame terkini (seamless runtime switching)
            if (Gamepad.current != null)
            {
                if (Gamepad.current.rightShoulder.wasPressedThisFrame ||
                    Gamepad.current.buttonSouth.wasPressedThisFrame ||
                    Gamepad.current.buttonWest.wasPressedThisFrame ||
                    Gamepad.current.buttonEast.wasPressedThisFrame ||
                    Gamepad.current.buttonNorth.wasPressedThisFrame ||
                    Gamepad.current.dpad.ReadValue().sqrMagnitude > 0.05f ||
                    Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.1f)
                {
                    return true;
                }
            }

            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                return false;
            }

            // 2. Berdasarkan input source terkonfigurasi pada controller pemain
            if (player != null)
            {
                return player.GetEffectiveInputSource() == InputSourceType.GamepadDevice;
            }

            return Gamepad.all.Count > 0;
        }

        public static string GetActionKeyName(ActionPromptType action, BasePlayerController player)

        {

            if (player == null) return GetActionKeyName(action, InputSourceType.GamepadDevice, null);

            return GetActionKeyName(action, player.GetEffectiveInputSource(), player.GetEffectiveGamepad());

        }

        /// <summary>
        /// Returns ASCII-safe button labels (guaranteed present in LiberationSans SDF)
        /// for Left/Right page navigation and closing conversations.
        /// </summary>
        public static void GetPageNavigationLabels(InputSourceType sourceType, out string prevKey, out string nextKey, out string closeKey)
        {
            switch (sourceType)
            {
                case InputSourceType.GamepadDevice:
                    prevKey = "D-Pad <";
                    nextKey = "D-Pad >";
                    closeKey = "B";
                    break;
                case InputSourceType.KeyboardProfile2:
                    prevKey = "<";
                    nextKey = ">";
                    closeKey = "Esc";
                    break;
                default:
                    prevKey = "A";
                    nextKey = "D";
                    closeKey = "Esc";
                    break;
            }
        }

        /// <summary>
        /// Checks whether the specified player just pressed Interact and reports the exact physical
        /// hardware device / input profile that fired first.
        /// </summary>
        public static bool TryDetectPlayerInteractPress(BasePlayerController player, out InputSourceType actualSource, out Gamepad actualPad)
        {
            actualSource = InputSourceType.KeyboardProfile1;
            actualPad = null;
            if (player == null || IsGameplayBlockedByDialogueOrStudyUI()) return false;

            InputSourceType configuredSrc = player.GetEffectiveInputSource();
            Gamepad configuredPad = player.GetEffectiveGamepad();

            if (IsInteractPressed(configuredSrc, configuredPad))
            {
                actualSource = configuredSrc;
                actualPad = (configuredSrc == InputSourceType.GamepadDevice) ? configuredPad : null;
                return true;
            }

            // Solo / direct-scene fallback (when player has no explicit Lobby assignment):
            // Allow either Gamepad X or Keyboard E / '/' so whichever physical device presses first wins.
            if (!player.HasExplicitInputProfile)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    Gamepad g = Gamepad.all[i];
                    if (g != null && g.buttonWest.wasPressedThisFrame)
                    {
                        actualSource = InputSourceType.GamepadDevice;
                        actualPad = g;
                        return true;
                    }
                }

                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.eKey.wasPressedThisFrame)
                    {
                        actualSource = InputSourceType.KeyboardProfile1;
                        return true;
                    }
                    if (kb.slashKey.wasPressedThisFrame)
                    {
                        actualSource = InputSourceType.KeyboardProfile2;
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Polls horizontal Left (-1) / Right (+1) page navigation across both Keyboard profiles
        /// (A/D and Left/Right Arrows) and all connected Gamepads (D-Pad + debounced Left Stick).
        /// Reports the physical source/gamepad that triggered the press for live icon switching.
        /// </summary>
        public static int PollHorizontalNavigation(ref bool stickEngaged, ref float stickRepeatTimer, out InputSourceType? detectedSource, out Gamepad detectedPad)
        {
            detectedSource = null;
            detectedPad = null;

            if (ReadMenuHorizontalDiscrete(InputSourceType.KeyboardProfile1) is int kb1 && kb1 != 0)
            {
                detectedSource = InputSourceType.KeyboardProfile1;
                return kb1;
            }

            if (ReadMenuHorizontalDiscrete(InputSourceType.KeyboardProfile2) is int kb2 && kb2 != 0)
            {
                detectedSource = InputSourceType.KeyboardProfile2;
                return kb2;
            }

            float now = Time.unscaledTime;
            bool anyStickHeld = false;

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null) continue;

                int dpadX = ReadMenuHorizontalDiscrete(InputSourceType.GamepadDevice, pad);
                if (dpadX != 0)
                {
                    stickEngaged = false;
                    stickRepeatTimer = 0f;
                    detectedSource = InputSourceType.GamepadDevice;
                    detectedPad = pad;
                    return dpadX;
                }

                float sx = pad.leftStick.ReadValue().x;
                if (Mathf.Abs(sx) >= 0.55f)
                {
                    anyStickHeld = true;
                    detectedSource = InputSourceType.GamepadDevice;
                    detectedPad = pad;

                    if (!stickEngaged)
                    {
                        stickEngaged = true;
                        stickRepeatTimer = now + 0.45f;
                        return sx < 0f ? -1 : 1;
                    }
                    if (now >= stickRepeatTimer)
                    {
                        stickRepeatTimer = now + 0.20f;
                        return sx < 0f ? -1 : 1;
                    }
                }
                else if (Mathf.Abs(sx) > 0.20f)
                {
                    anyStickHeld = true;
                }
            }

            if (!anyStickHeld)
            {
                stickEngaged = false;
                stickRepeatTimer = 0f;
            }

            return 0;
        }



        #endregion



        #region Join & Cancel Checks



        public static bool IsJoinPressed(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    // Join: Space or Enter (Main Enter)

                    bool p1Join = false;

                    if (kb != null)

                    {

                        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) p1Join = true;

                    }

                    return p1Join;



                case InputSourceType.KeyboardProfile2:

                    // Join: Right Shift or Numpad Enter

                    bool p2Join = false;

                    if (kb != null)

                    {

                        if (kb.rightShiftKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) p2Join = true;

                    }

                    return p2Join;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return false;

                    // Join: Button South (A / Cross) or Start

                    return pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;



                default:

                    return false;

            }

        }



        public static bool IsCancelPressed(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    // Cancel / Leave: Escape or Backspace

                    bool p1Cancel = false;

                    if (kb != null)

                    {

                        if (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) p1Cancel = true;

                    }

                    return p1Cancel;



                case InputSourceType.KeyboardProfile2:

                    // Cancel / Leave: Delete or Backspace

                    bool p2Cancel = false;

                    if (kb != null)

                    {

                        if (kb.deleteKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) p2Cancel = true;

                    }

                    return p2Cancel;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return false;

                    // Cancel / Leave: Button East (B / Circle) or Select / Back

                    return pad.buttonEast.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame;



                default:

                    return false;

            }

        }



        public static bool IsStartOrContinuePressed(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    bool p1Start = false;

                    if (kb != null)

                    {

                        if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) p1Start = true;

                    }

                    return p1Start;



                case InputSourceType.KeyboardProfile2:

                    bool p2Start = false;

                    if (kb != null)

                    {

                        if (kb.numpadEnterKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame) p2Start = true;

                    }

                    return p2Start;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return false;

                    return pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame;



                default:

                    return false;

            }

        }



        #endregion



        #region Movement & Jump



        public static Vector2 ReadMoveInput(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;

            Vector2 move = Vector2.zero;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    // Move: W, A, S, D

                    if (kb != null)

                    {

                        if (kb.wKey.isPressed) move.y += 1f;

                        if (kb.sKey.isPressed) move.y -= 1f;

                        if (kb.aKey.isPressed) move.x -= 1f;

                        if (kb.dKey.isPressed) move.x += 1f;

                    }

                    return Vector2.ClampMagnitude(move, 1f);



                case InputSourceType.KeyboardProfile2:

                    // Move: Arrow Keys

                    if (kb != null)

                    {

                        if (kb.upArrowKey.isPressed) move.y += 1f;

                        if (kb.downArrowKey.isPressed) move.y -= 1f;

                        if (kb.leftArrowKey.isPressed) move.x -= 1f;

                        if (kb.rightArrowKey.isPressed) move.x += 1f;

                    }

                    return Vector2.ClampMagnitude(move, 1f);



                case InputSourceType.GamepadDevice:

                    if (pad == null) return Vector2.zero;

                    Vector2 stick = pad.leftStick.ReadValue();

                    if (stick.magnitude < 0.15f) stick = Vector2.zero;

                    return Vector2.ClampMagnitude(stick, 1f);



                default:

                    return Vector2.zero;

            }

        }



        public static bool IsJumpPressed(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    // Jump: Space

                    bool space = (kb != null && kb.spaceKey.wasPressedThisFrame);

                    return space;



                case InputSourceType.KeyboardProfile2:

                    // Jump: Enter, Right Ctrl, or Numpad Enter

                    bool jump2 = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.rightCtrlKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame));

                    return jump2;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return false;

                    return pad.buttonSouth.wasPressedThisFrame;



                default:

                    return false;

            }

        }



        public static bool IsJumpReleased(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    bool space = (kb != null && kb.spaceKey.wasReleasedThisFrame);

                    return space;



                case InputSourceType.KeyboardProfile2:

                    bool jump2 = (kb != null && (kb.enterKey.wasReleasedThisFrame || kb.rightCtrlKey.wasReleasedThisFrame || kb.numpadEnterKey.wasReleasedThisFrame));

                    return jump2;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return false;

                    return pad.buttonSouth.wasReleasedThisFrame;



                default:

                    return false;

            }

        }



        public static bool IsSprintHeld(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    bool shift = (kb != null && kb.leftShiftKey.isPressed);

                    return shift;



                case InputSourceType.KeyboardProfile2:

                    bool shift2 = (kb != null && kb.rightShiftKey.isPressed);

                    return shift2;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return false;

                    // Sprint / Lari pada kedua pemain menggunakan R1 (rightShoulder)
                    return pad.rightShoulder.isPressed;



                default:

                    return false;

            }

        }



        #endregion



        #region Actions: Interact, Slam



        public static bool IsInteractPressed(InputSourceType type, Gamepad pad = null)
        {
            if (IsGameplayBlockedByDialogueOrStudyUI()) return false;
            Keyboard kb = Keyboard.current;

            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                    // Interact: E (100% terpisah dari Profile 2 & Telekinesis F)
                    return (kb != null && kb.eKey.wasPressedThisFrame);

                case InputSourceType.KeyboardProfile2:
                    // Interact: Slash (/)
                    return (kb != null && kb.slashKey.wasPressedThisFrame);

                case InputSourceType.GamepadDevice:
                    if (pad == null) return false;
                    // Interact: Strictly Button West (X / Square). Button South (A / Cross) is reserved for Jump.
                    return pad.buttonWest.wasPressedThisFrame;

                default:
                    bool kbAny = (kb != null && (kb.eKey.wasPressedThisFrame || kb.slashKey.wasPressedThisFrame));
                    bool padAny = (pad != null && pad.buttonWest.wasPressedThisFrame);
                    return kbAny || padAny;
            }
        }

        public static bool IsInteractHeld(InputSourceType type, Gamepad pad = null)
        {
            Keyboard kb = Keyboard.current;
            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                    return (kb != null && kb.eKey.isPressed);
                case InputSourceType.KeyboardProfile2:
                    return (kb != null && kb.slashKey.isPressed);
                case InputSourceType.GamepadDevice:
                    return pad != null && pad.buttonWest.isPressed;
                default:
                    bool kbAny = (kb != null && (kb.eKey.isPressed || kb.slashKey.isPressed));
                    bool padAny = (pad != null && pad.buttonWest.isPressed);
                    return kbAny || padAny;
            }
        }

        public static bool IsSlamPressed(InputSourceType type, Gamepad pad = null)
        {
            if (IsGameplayBlockedByDialogueOrStudyUI()) return false;
            Keyboard kb = Keyboard.current;

            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                    // Slam: Q
                    return (kb != null && kb.qKey.wasPressedThisFrame);

                case InputSourceType.KeyboardProfile2:
                    // Slam: Period (.) atau Numpad 1 (terpisah dari L Telekinesis Kanan & Numpad 0 Interact)
                    return (kb != null && (kb.periodKey.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame));

                case InputSourceType.GamepadDevice:
                    if (pad == null) return false;
                    // Slam: Button East (B / Circle)
                    return pad.buttonEast.wasPressedThisFrame;

                default:
                    return pad != null && pad.buttonEast.wasPressedThisFrame;
            }
        }

        #endregion

        #region Telekinesis Actions (Toggle, XY, Z)

        public static bool IsTelekinesisGrabPressed(InputSourceType type, Gamepad pad = null)
        {
            if (IsGameplayBlockedByDialogueOrStudyUI()) return false;
            Keyboard kb = Keyboard.current;

            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                case InputSourceType.KeyboardProfile2:
                    // Telekinesis Pick Up / Toggle khusus tombol [F] (tidak memakai Right Shift / Numpad 0 agar tidak bentrok Sprint / Interact)
                    return (kb != null && kb.fKey.wasPressedThisFrame);

                case InputSourceType.GamepadDevice:
                    if (pad == null) return false;
                    // Telekinesis Pick Up: Button West (X / Square) — ketat per gamepad agar tidak bocor ke Keyboard
                    return pad.buttonWest.wasPressedThisFrame;

                default:
                    return false;
            }
        }

        public static bool IsTelekinesisDropPressed(InputSourceType type, Gamepad pad = null)
        {
            Keyboard kb = Keyboard.current;

            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                case InputSourceType.KeyboardProfile2:
                    // Telekinesis Drop / Snap khusus tombol [F] (terpisah dari Right Shift / Numpad 0)
                    return (kb != null && kb.fKey.wasPressedThisFrame);

                case InputSourceType.GamepadDevice:
                    if (pad == null) return false;
                    // Telekinesis Drop: Button North (Y / Triangle) — ketat per gamepad agar tidak bocor ke Keyboard
                    return pad.buttonNorth.wasPressedThisFrame;

                default:
                    return false;
            }
        }

        public static bool IsTelekinesisTogglePressed(InputSourceType type, Gamepad pad = null)
        {
            return IsTelekinesisGrabPressed(type, pad) || IsTelekinesisDropPressed(type, pad);
        }

        public static Vector2 ReadTelekinesisXY(InputSourceType type, Gamepad pad = null)
        {
            Keyboard kb = Keyboard.current;
            Vector2 xy = Vector2.zero;

            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                    // Telekinesis XY: MURNI I, K, J, L (WASD dipreservasi 100% untuk berjalan saat memegang objek)
                    if (kb != null)
                    {
                        if (kb.iKey.isPressed) xy.y += 1f;
                        if (kb.kKey.isPressed) xy.y -= 1f;
                        if (kb.jKey.isPressed) xy.x -= 1f;
                        if (kb.lKey.isPressed) xy.x += 1f;
                    }
                    return Vector2.ClampMagnitude(xy, 1f);

                case InputSourceType.KeyboardProfile2:
                    // Telekinesis XY: Numpad 8/5/2/4/6 atau I, K, J, L (Arrow keys tetap bebas untuk berjalan)
                    if (kb != null)
                    {
                        if (kb.numpad8Key.isPressed || kb.iKey.isPressed) xy.y += 1f;
                        if (kb.numpad5Key.isPressed || kb.numpad2Key.isPressed || kb.kKey.isPressed) xy.y -= 1f;
                        if (kb.numpad4Key.isPressed || kb.jKey.isPressed) xy.x -= 1f;
                        if (kb.numpad6Key.isPressed || kb.lKey.isPressed) xy.x += 1f;
                    }
                    return Vector2.ClampMagnitude(xy, 1f);

                case InputSourceType.GamepadDevice:
                    if (pad == null) return Vector2.zero;
                    // Telekinesis XY: MURNI HANYA D-Pad pada gamepad milik karakter ini.
                    Vector2 dpad = pad.dpad.ReadValue();
                    return (dpad.sqrMagnitude > 0.01f) ? Vector2.ClampMagnitude(dpad, 1f) : Vector2.zero;

                default:
                    return Vector2.zero;
            }
        }

        public static float ReadTelekinesisZ(InputSourceType type, Gamepad pad = null)
        {
            Keyboard kb = Keyboard.current;
            float z = 0f;

            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                    // Telekinesis Z: O (Forward +) dan U (Backward -) atau Mouse Scroll (terpisah dari R/C Poly Grow/Shrink)
                    if (kb != null)
                    {
                        if (kb.oKey.isPressed) z += 1f;
                        if (kb.uKey.isPressed) z -= 1f;
                    }
                    if (Mouse.current != null)
                    {
                        float scroll = Mouse.current.scroll.ReadValue().y;
                        if (Mathf.Abs(scroll) > 0.01f) z += Mathf.Sign(scroll);
                    }
                    return Mathf.Clamp(z, -1f, 1f);

                case InputSourceType.KeyboardProfile2:
                    // Telekinesis Z: Numpad 9 / + / O (Forward +) dan Numpad 7 / 3 / - / U (Backward -)
                    if (kb != null)
                    {
                        if (kb.numpad9Key.isPressed || kb.numpadPlusKey.isPressed || kb.oKey.isPressed) z += 1f;
                        if (kb.numpad7Key.isPressed || kb.numpad3Key.isPressed || kb.numpadMinusKey.isPressed || kb.uKey.isPressed) z -= 1f;
                    }
                    return Mathf.Clamp(z, -1f, 1f);

                case InputSourceType.GamepadDevice:
                    if (pad == null) return 0f;
                    // Telekinesis Z: Right Trigger RT (+) and Left Trigger LT (-) pada gamepad milik karakter ini
                    float rtVal = pad.rightTrigger != null ? pad.rightTrigger.ReadValue() : 0f;
                    float ltVal = pad.leftTrigger != null ? pad.leftTrigger.ReadValue() : 0f;
                    float diff = rtVal - ltVal;
                    return Mathf.Abs(diff) > 0.05f ? Mathf.Clamp(diff, -1f, 1f) : 0f;

                default:
                    return 0f;
            }
        }

        #endregion

        #region Poly Size Shifting Actions (Grow / Cycle / Shrink)

        /// <summary>
        /// Checks whether the Size Grow button was pressed this frame for Poly.
        /// Uses Y (buttonNorth) on Gamepad, R on Keyboard Profile 1 (tidak memakai F agar bebas bentrok dengan Telekinesis Olly),
        /// and ] / Numpad 9 on Profile 2.
        /// </summary>
        public static bool IsSizeGrowOrCyclePressed(InputSourceType type, Gamepad pad = null)
        {
            Keyboard kb = Keyboard.current;

            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                    return kb != null && kb.rKey.wasPressedThisFrame;

                case InputSourceType.KeyboardProfile2:
                    return kb != null && (kb.rightBracketKey.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame);

                case InputSourceType.GamepadDevice:
                    return pad != null && pad.buttonNorth.wasPressedThisFrame;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Checks whether the Size Shrink button was pressed this frame for Poly.
        /// Uses X (buttonWest) on Gamepad, C on Keyboard Profile 1, and [ / Numpad 7 on Profile 2.
        /// </summary>
        public static bool IsSizeShrinkPressed(InputSourceType type, Gamepad pad = null)
        {
            Keyboard kb = Keyboard.current;

            switch (type)
            {
                case InputSourceType.KeyboardProfile1:
                    return kb != null && kb.cKey.wasPressedThisFrame;

                case InputSourceType.KeyboardProfile2:
                    return kb != null && (kb.leftBracketKey.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame);

                case InputSourceType.GamepadDevice:
                    return pad != null && pad.buttonWest.wasPressedThisFrame;

                default:
                    return false;
            }
        }

        #endregion

        #region Camera / Look Input



        /// <summary>

        /// Reads Look/Camera input (yaw/pitch) tailored for the active co-op input configuration.

        /// - GamepadDevice: returns pad.rightStick with 0.15f deadzone (scale 1.0f).

        /// - Keyboard: returns Mouse.current.delta * mouseSensitivityScale ONLY IF allowMouse == true.

        /// </summary>

        public static Vector2 ReadLookInput(InputSourceType type, Gamepad pad = null, bool allowMouse = false, float mouseSensitivityScale = 1.0f)

        {

            switch (type)

            {

                case InputSourceType.GamepadDevice:

                    if (pad == null) return Vector2.zero;

                    Vector2 stick = pad.rightStick.ReadValue();

                    return (stick.magnitude < 0.15f) ? Vector2.zero : stick;



                case InputSourceType.KeyboardProfile1:

                case InputSourceType.KeyboardProfile2:

                    if (!allowMouse || Mouse.current == null) return Vector2.zero;

                    Vector2 delta = Mouse.current.delta.ReadValue();

                    return (delta.sqrMagnitude < 0.0001f) ? Vector2.zero : delta * mouseSensitivityScale;



                default:

                    return Vector2.zero;

            }

        }



        #endregion



        #region Menu & UI Navigation Input



        /// <summary>

        /// Discrete horizontal navigation (-1 = Left, +1 = Right, 0 = None).

        /// Includes edge-triggered D-pad and keyboard keys.

        /// </summary>

        public static int ReadMenuHorizontalDiscrete(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    if (kb != null)

                    {

                        if (kb.aKey.wasPressedThisFrame) return -1;

                        if (kb.dKey.wasPressedThisFrame) return 1;

                    }

                    return 0;



                case InputSourceType.KeyboardProfile2:

                    if (kb != null)

                    {

                        if (kb.leftArrowKey.wasPressedThisFrame) return -1;

                        if (kb.rightArrowKey.wasPressedThisFrame) return 1;

                    }

                    return 0;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return 0;

                    if (pad.dpad.left.wasPressedThisFrame) return -1;

                    if (pad.dpad.right.wasPressedThisFrame) return 1;

                    return 0;



                default:

                    return 0;

            }

        }



        /// <summary>

        /// Discrete vertical navigation (-1 = Down, +1 = Up, 0 = None).

        /// </summary>

        public static int ReadMenuVerticalDiscrete(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    if (kb != null)

                    {

                        if (kb.wKey.wasPressedThisFrame) return 1;

                        if (kb.sKey.wasPressedThisFrame) return -1;

                    }

                    return 0;



                case InputSourceType.KeyboardProfile2:

                    if (kb != null)

                    {

                        if (kb.upArrowKey.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) return 1;

                        if (kb.downArrowKey.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) return -1;

                    }

                    return 0;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return 0;

                    if (pad.dpad.up.wasPressedThisFrame) return 1;

                    if (pad.dpad.down.wasPressedThisFrame) return -1;

                    return 0;



                default:

                    return 0;

            }

        }



        /// <summary>

        /// Reads raw horizontal axis for analog stick debouncing (-1f to +1f).

        /// </summary>

        public static float ReadMenuHorizontalRaw(InputSourceType type, Gamepad pad = null)

        {

            switch (type)

            {

                case InputSourceType.GamepadDevice:

                    if (pad == null) return 0f;

                    float stickX = pad.leftStick.x.ReadValue();

                    if (Mathf.Abs(stickX) > 0.15f) return stickX;

                    return pad.dpad.x.ReadValue();



                case InputSourceType.KeyboardProfile1:

                    Keyboard kb1 = Keyboard.current;

                    float x1 = 0f;

                    if (kb1 != null)

                    {

                        if (kb1.dKey.isPressed) x1 += 1f;

                        if (kb1.aKey.isPressed) x1 -= 1f;

                    }

                    return x1;



                case InputSourceType.KeyboardProfile2:

                    Keyboard kb2 = Keyboard.current;

                    float x2 = 0f;

                    if (kb2 != null)

                    {

                        if (kb2.rightArrowKey.isPressed || kb2.numpad6Key.isPressed) x2 += 1f;

                        if (kb2.leftArrowKey.isPressed || kb2.numpad4Key.isPressed) x2 -= 1f;

                    }

                    return x2;



                default:

                    return 0f;

            }

        }



        /// <summary>

        /// Menu Confirm / Ready button (A / Space / Enter).

        /// </summary>

        public static bool IsMenuConfirmPressed(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    if (kb != null)

                    {

                        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) return true;

                    }

                    return false;



                case InputSourceType.KeyboardProfile2:

                    if (kb != null)

                    {

                        if (kb.numpadEnterKey.wasPressedThisFrame || kb.rightCtrlKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) return true;

                    }

                    return false;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return false;

                    return pad.buttonSouth.wasPressedThisFrame;



                default:

                    return false;

            }

        }



        /// <summary>

        /// Menu Back / Cancel button (B / Q / Backspace / Esc).

        /// </summary>

        public static bool IsMenuBackPressed(InputSourceType type, Gamepad pad = null)

        {

            Keyboard kb = Keyboard.current;



            switch (type)

            {

                case InputSourceType.KeyboardProfile1:

                    if (kb != null)

                    {

                        if (kb.qKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) return true;

                    }

                    return false;



                case InputSourceType.KeyboardProfile2:

                    if (kb != null)

                    {

                        if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) return true;

                    }

                    return false;



                case InputSourceType.GamepadDevice:

                    if (pad == null) return false;

                    return pad.buttonEast.wasPressedThisFrame;



                default:

                    return false;

            }

        }



        /// <summary>

        /// Checks if Pause is pressed on a specific input source (Start on gamepad, Esc on keyboard).

        /// </summary>

        public static bool IsPausePressed(InputSourceType type, Gamepad pad = null)

        {

            if (type == InputSourceType.GamepadDevice)

            {

                return pad != null && pad.startButton.wasPressedThisFrame;

            }



            Keyboard kb = Keyboard.current;

            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) return true;

            return false;

        }



        /// <summary>

        /// Checks if Pause/Start (Hamburger icon ☰ on gamepad / Escape or P on keyboard) is pressed

        /// from ANY connected input device (Keyboard or any Gamepad).

        /// </summary>

        public static bool IsAnyPausePressed()

        {

            Keyboard kb = Keyboard.current;

            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) return true;



            // 1. Check all connected Gamepads (Button with hamburger icon ☰ / Start button, or Select/View as fallback)

            for (int i = 0; i < Gamepad.all.Count; i++)

            {

                var pad = Gamepad.all[i];

                if (pad != null)

                {

                    if (pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame) return true;

                }

            }



            // 2. Check Gamepad.current if not contained in Gamepad.all

            if (Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame || Gamepad.current.selectButton.wasPressedThisFrame))

            {

                return true;

            }



            // 3. Fallback for legacy Unity joystick button 7 / 6 (standard Xbox Start/Menu ☰ and Select/View)



            return false;

        }



        /// <summary>

        /// Returns friendly string representation of the pause button for UI hints.

        /// </summary>

        public static string GetPauseKeyHint(InputSourceType sourceType)

        {

            switch (sourceType)

            {

                case InputSourceType.KeyboardProfile1:

                case InputSourceType.KeyboardProfile2:

                    return "[Esc]";

                case InputSourceType.GamepadDevice:

                    return "[☰ Start]";

                default:

                    return "[Esc] / [☰]";

            }

        }



        #endregion

    }

}

