using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Lobby;
using PolyAndOlly.Player;

namespace PolyAndOlly.UI
{
    public enum InputPromptMode
    {
        KeyboardOnly,
        GamepadOnly
    }

    /// <summary>
    /// Tracks physically connected input hardware and the most recently used device
    /// (Keyboard/Mouse vs Gamepad) with zero per-frame GC allocation so menus and HUDs
    /// only show prompts for the player's actual active device.
    /// </summary>
    public static class ActiveInputDeviceTracker
    {
        private static bool _lastActiveIsGamepad;
        private static bool _hasObservedInput;
        private static int _lastPolledFrame = -1;
        private static InputPromptMode? _testOverride;
        private static InputSourceType? _lastActiveSource;
        private static Gamepad _lastActiveGamepad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _lastActiveIsGamepad = false;
            _hasObservedInput = false;
            _lastPolledFrame = -1;
            _testOverride = null;
            _lastActiveSource = null;
            _lastActiveGamepad = null;
        }

        public static InputSourceType LastActiveSource
        {
            get
            {
                if (_testOverride.HasValue)
                {
                    return _testOverride.Value == InputPromptMode.GamepadOnly
                        ? InputSourceType.GamepadDevice
                        : InputSourceType.KeyboardProfile1;
                }
                if (_lastActiveSource.HasValue)
                {
                    if (_lastActiveSource.Value == InputSourceType.GamepadDevice && !HasConnectedGamepad)
                    {
                        return InputSourceType.KeyboardProfile1;
                    }
                    return _lastActiveSource.Value;
                }
                return PollActiveDevice() ? InputSourceType.GamepadDevice : InputSourceType.KeyboardProfile1;
            }
        }

        public static Gamepad LastActiveGamepad
        {
            get
            {
                if (_lastActiveGamepad != null && _lastActiveGamepad.added) return _lastActiveGamepad;
                return Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            }
        }

        /// <summary>
        /// Explicitly records the hardware device / input profile that most recently performed an action
        /// (e.g., whoever pressed Interact first on an NPC or pressed a navigation button).
        /// </summary>
        public static void ReportInputSource(InputSourceType source, Gamepad pad = null)
        {
            _lastActiveSource = source;
            if (source == InputSourceType.GamepadDevice)
            {
                if (pad != null) _lastActiveGamepad = pad;
                _lastActiveIsGamepad = HasConnectedGamepad || _testOverride == InputPromptMode.GamepadOnly;
            }
            else
            {
                _lastActiveGamepad = null;
                _lastActiveIsGamepad = false;
            }
            _hasObservedInput = true;
            if (Application.isPlaying)
            {
                _lastPolledFrame = Time.frameCount;
            }
        }

        public static bool HasConnectedGamepad
        {
            get
            {
                var all = Gamepad.all;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null) return true;
                }
                return false;
            }
        }

        public static bool HasConnectedKeyboard => Keyboard.current != null;

        public static InputPromptMode CurrentMode => GetSharedMenuMode(null);

        /// <summary>
        /// Forces a specific prompt mode for automated testing; pass null to restore live detection.
        /// </summary>
        public static void SetTestOverride(InputPromptMode? mode)
        {
            _testOverride = mode;
            if (mode.HasValue)
            {
                _lastActiveIsGamepad = (mode.Value == InputPromptMode.GamepadOnly);
                _hasObservedInput = true;
            }
        }

        /// <summary>
        /// Polls active input once per frame in Play Mode and returns true if Gamepad should be displayed.
        /// Guaranteed false when no Gamepad is physically connected.
        /// </summary>
        public static bool PollActiveDevice()
        {
            if (_testOverride.HasValue)
            {
                return _testOverride.Value == InputPromptMode.GamepadOnly;
            }

            if (Application.isPlaying && _lastPolledFrame == Time.frameCount)
            {
                return _lastActiveIsGamepad;
            }
            if (Application.isPlaying)
            {
                _lastPolledFrame = Time.frameCount;
            }

            if (!HasConnectedGamepad)
            {
                _lastActiveIsGamepad = false;
                return false;
            }

            if (!_hasObservedInput)
            {
                InitializeDefaultFromHardwareAndSession();
            }

            bool padPressed = IsAnyGamepadEngagedThisFrame();
            bool kbPressed = IsKeyboardOrMouseClickedThisFrame();

            if (padPressed && !kbPressed)
            {
                _lastActiveIsGamepad = true;
                _hasObservedInput = true;
                _lastActiveSource = InputSourceType.GamepadDevice;
            }
            else if (kbPressed)
            {
                _lastActiveIsGamepad = false;
                _hasObservedInput = true;
                if (_lastActiveSource == InputSourceType.GamepadDevice || !_lastActiveSource.HasValue)
                {
                    _lastActiveSource = InputSourceType.KeyboardProfile1;
                }
            }

            return _lastActiveIsGamepad;
        }

        /// <summary>
        /// Resolves whether shared menus/overlays (or a specific player's UI) should display Keyboard or Gamepad prompts.
        /// </summary>
        public static InputPromptMode GetSharedMenuMode(BasePlayerController explicitPlayer = null)
        {
            if (_testOverride.HasValue)
            {
                return _testOverride.Value;
            }

            if (explicitPlayer != null && explicitPlayer.HasExplicitInputProfile)
            {
                InputSourceType src = explicitPlayer.GetEffectiveInputSource();
                if (src == InputSourceType.GamepadDevice && (explicitPlayer.GetEffectiveGamepad() != null || HasConnectedGamepad))
                {
                    return InputPromptMode.GamepadOnly;
                }
                if (src == InputSourceType.KeyboardProfile1 || src == InputSourceType.KeyboardProfile2)
                {
                    return InputPromptMode.KeyboardOnly;
                }
            }

            return PollActiveDevice() ? InputPromptMode.GamepadOnly : InputPromptMode.KeyboardOnly;
        }

        public static bool IsGamepadActive(BasePlayerController explicitPlayer = null)
        {
            return GetSharedMenuMode(explicitPlayer) == InputPromptMode.GamepadOnly;
        }

        public static InputSourceType ResolveEffectiveSource(BasePlayerController explicitPlayer = null)
        {
            if (explicitPlayer != null && explicitPlayer.HasExplicitInputProfile)
            {
                return explicitPlayer.GetEffectiveInputSource();
            }

            if (IsGamepadActive(explicitPlayer))
            {
                return InputSourceType.GamepadDevice;
            }

            if (explicitPlayer != null)
            {
                return explicitPlayer.GetEffectiveInputSource();
            }

            return LastActiveSource == InputSourceType.GamepadDevice
                ? InputSourceType.KeyboardProfile1
                : LastActiveSource;
        }

        public static string ResolveActionKeyName(ActionPromptType action, BasePlayerController explicitPlayer = null)
        {
            InputSourceType src = ResolveEffectiveSource(explicitPlayer);
            Gamepad pad = explicitPlayer != null
                ? explicitPlayer.GetEffectiveGamepad()
                : (Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current);

            string resolved = PlayerActionMapping.GetActionKeyName(action, src, pad);
            if (!string.IsNullOrEmpty(resolved))
            {
                return resolved;
            }

            bool useGamepad = (src == InputSourceType.GamepadDevice);
            switch (action)
            {
                case ActionPromptType.Jump: return useGamepad ? "A" : "Space";
                case ActionPromptType.GroundSlam: return useGamepad ? "B" : (src == InputSourceType.KeyboardProfile2 ? "RCtrl" : "C");
                case ActionPromptType.TelekinesisGrab: return useGamepad ? "LB" : (src == InputSourceType.KeyboardProfile2 ? "RShift" : "Q");
                default: return useGamepad ? "X" : (src == InputSourceType.KeyboardProfile2 ? "F" : "E");
            }
        }

        public static string Pick(string keyboardText, string gamepadText, BasePlayerController explicitPlayer = null)
        {
            return IsGamepadActive(explicitPlayer) ? gamepadText : keyboardText;
        }

        private static void InitializeDefaultFromHardwareAndSession()
        {
            if (LobbySessionData.HasSession)
            {
                bool p1Pad = LobbySessionData.Player1 != null && LobbySessionData.Player1.sourceType == InputSourceType.GamepadDevice;
                bool p2Pad = LobbySessionData.Player2 != null && LobbySessionData.Player2.sourceType == InputSourceType.GamepadDevice;
                if (p1Pad && p2Pad)
                {
                    _lastActiveIsGamepad = true;
                    _hasObservedInput = true;
                    return;
                }
            }

            _lastActiveIsGamepad = !HasConnectedKeyboard && HasConnectedGamepad;
            _hasObservedInput = true;
        }

        private static bool IsKeyboardOrMouseClickedThisFrame()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                return true;
            }

            return false;
        }

        private static bool IsAnyGamepadEngagedThisFrame()
        {
            var all = Gamepad.all;
            for (int i = 0; i < all.Count; i++)
            {
                Gamepad pad = all[i];
                if (pad == null) continue;

                if (pad.buttonSouth.wasPressedThisFrame ||
                    pad.buttonEast.wasPressedThisFrame ||
                    pad.buttonWest.wasPressedThisFrame ||
                    pad.buttonNorth.wasPressedThisFrame ||
                    pad.leftShoulder.wasPressedThisFrame ||
                    pad.rightShoulder.wasPressedThisFrame ||
                    pad.startButton.wasPressedThisFrame ||
                    pad.selectButton.wasPressedThisFrame ||
                    pad.dpad.up.wasPressedThisFrame ||
                    pad.dpad.down.wasPressedThisFrame ||
                    pad.dpad.left.wasPressedThisFrame ||
                    pad.dpad.right.wasPressedThisFrame ||
                    pad.leftStickButton.wasPressedThisFrame ||
                    pad.rightStickButton.wasPressedThisFrame ||
                    (pad.leftTrigger != null && pad.leftTrigger.wasPressedThisFrame) ||
                    (pad.rightTrigger != null && pad.rightTrigger.wasPressedThisFrame))
                {
                    return true;
                }

                // Deadzone 0.40f prevents minor stick drift from overriding keyboard hints
                if (pad.leftStick.ReadValue().sqrMagnitude > 0.16f ||
                    pad.rightStick.ReadValue().sqrMagnitude > 0.16f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
