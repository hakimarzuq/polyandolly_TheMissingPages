using UnityEngine;
using PolyAndOlly.Lobby;
using PolyAndOlly.Player;

namespace PolyAndOlly.Core
{
    /// <summary>
    /// Central routing authority determining whether each player controller is permitted to use Mouse Look.
    /// Ensures 100% strict isolation with zero cross-talk between Keyboard and Controller players.
    /// </summary>
    public static class CameraInputRouting
    {
        /// <summary>
        /// Determines whether the specified player character is allowed to rotate their camera using the physical Mouse.
        ///
        /// Rules:
        /// 1. Gamepad players NEVER use mouse look (they use their dedicated Right Stick).
        /// 2. If 1 player is Gamepad and 1 player is Keyboard, the Keyboard player ALWAYS uses mouse look.
        /// 3. If both players are Keyboard (Profile 1 WASD + Profile 2 Arrows), only Profile 1 (WASD) uses mouse look.
        ///    Profile 2 camera remains steady to prevent mouse input cross-talk on a shared physical mouse.
        /// 4. If both players are Gamepad, neither player uses mouse look.
        /// </summary>
        public static bool CanUseMouseFor(BasePlayerController player)
        {
            if (player == null) return false;

            InputSourceType playerSrc = player.GetEffectiveInputSource();
            if (playerSrc == InputSourceType.GamepadDevice)
            {
                // Rule 1: Gamepad players never use mouse look
                return false;
            }

            // Locate the companion player character in the scene
            BasePlayerController otherPlayer = null;
            if (player is PolyController)
            {
                otherPlayer = Object.FindAnyObjectByType<OllyController>();
            }
            else if (player is OllyController)
            {
                otherPlayer = Object.FindAnyObjectByType<PolyController>();
            }

            if (otherPlayer == null)
            {
#if UNITY_6000_0_OR_NEWER
                var allPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsSortMode.None);
#else
                var allPlayers = Object.FindObjectsOfType<BasePlayerController>();
#endif
                foreach (var p in allPlayers)
                {
                    if (p != player)
                    {
                        otherPlayer = p;
                        break;
                    }
                }
            }

            bool hasOtherGamepad = false;
            if (otherPlayer != null)
            {
                InputSourceType otherSrc = otherPlayer.GetEffectiveInputSource();
                hasOtherGamepad = (otherSrc == InputSourceType.GamepadDevice);
            }

            // Rule 2: 1 Gamepad + 1 Keyboard -> Keyboard player gets exclusive mouse look
            if (hasOtherGamepad)
            {
                return true;
            }

            // Rule 3: 2 Keyboards -> Only Keyboard Profile 1 (WASD) gets mouse look
            // Profile 2 is not affected by mouse movements
            return playerSrc == InputSourceType.KeyboardProfile1;
        }

        /// <summary>
        /// Returns true if at least one active player in the current scene is routed to use the mouse.
        /// </summary>
        public static bool IsAnyPlayerUsingMouse()
        {
            var poly = Object.FindAnyObjectByType<PolyController>();
            if (poly != null && poly.IsInputActive && CanUseMouseFor(poly)) return true;

            var olly = Object.FindAnyObjectByType<OllyController>();
            if (olly != null && olly.IsInputActive && CanUseMouseFor(olly)) return true;

            return false;
        }

        /// <summary>
        /// Updates the hardware cursor lock and visibility based on whether mouse look is active
        /// and whether any UI overlay or pause menu is currently open.
        /// </summary>
        public static void UpdateCursorLock(bool isOverlayOrMenuOpen)
        {
            if (isOverlayOrMenuOpen || Time.timeScale == 0f)
            {
                SetCursorLocked(false);
                return;
            }

            if (IsAnyPlayerUsingMouse())
            {
                SetCursorLocked(true);
            }
            else
            {
                SetCursorLocked(false);
            }
        }

        /// <summary>
        /// Sets the hardware cursor lock state and visibility directly.
        /// </summary>
        public static void SetCursorLocked(bool locked)
        {
            if (locked)
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                }
                if (Cursor.visible)
                {
                    Cursor.visible = false;
                }
            }
            else
            {
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                }
                if (!Cursor.visible)
                {
                    Cursor.visible = true;
                }
            }
        }
    }
}
