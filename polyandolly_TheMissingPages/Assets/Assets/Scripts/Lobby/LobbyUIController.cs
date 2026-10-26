using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// UI Controller for the Local Multiplayer Lobby.
    /// Dynamically binds LocalPlayerJoinManager and DeviceScanner data to UGUI/TextMeshPro cards,
    /// badges, and status labels in real-time.
    /// </summary>
    [DisallowMultipleComponent]
    public class LobbyUIController : MonoBehaviour
    {
        [Header("Manager References")]
        [SerializeField] private LocalPlayerJoinManager joinManager;
        [SerializeField] private DeviceScanner deviceScanner;

        [Header("Device Status Panel")]
        [SerializeField] private TMP_Text deviceListText;
        [SerializeField] private TMP_Text deviceHeaderCountText;

        [Header("Player 1 Slot UI")]
        [SerializeField] private GameObject slot1Panel;
        [SerializeField] private TMP_Text slot1PlayerTitleText;
        [SerializeField] private TMP_Text slot1StatusBadgeText;
        [SerializeField] private Image slot1BadgeBackground;
        [SerializeField] private TMP_Text slot1DeviceNameText;
        [SerializeField] private TMP_Text slot1PromptText;
        [SerializeField] private TMP_Text slot1ControlsSummaryText;

        [Header("Player 2 Slot UI")]
        [SerializeField] private GameObject slot2Panel;
        [SerializeField] private TMP_Text slot2PlayerTitleText;
        [SerializeField] private TMP_Text slot2StatusBadgeText;
        [SerializeField] private Image slot2BadgeBackground;
        [SerializeField] private TMP_Text slot2DeviceNameText;
        [SerializeField] private TMP_Text slot2PromptText;
        [SerializeField] private TMP_Text slot2ControlsSummaryText;

        [Header("Bottom Banner & Lobby Status")]
        [SerializeField] private TMP_Text lobbyStatusText;
        [SerializeField] private TMP_Text bottomInstructionText;

        [Header("Theme Colors")]
        [SerializeField] private Color waitingBadgeColor = new Color(0.95f, 0.65f, 0.15f, 1f); // Warm Amber
        [SerializeField] private Color joinedBadgeColor = new Color(0.18f, 0.80f, 0.44f, 1f);  // Emerald Green
        [SerializeField] private Color slotWaitingBorder = new Color(0.35f, 0.40f, 0.50f, 0.6f);
        [SerializeField] private Color slotJoinedBorder = new Color(0.20f, 0.75f, 0.45f, 0.9f);

        private void Awake()
        {
            if (joinManager == null)
            {
                joinManager = GetComponent<LocalPlayerJoinManager>() ?? FindAnyObjectByType<LocalPlayerJoinManager>();
            }

            if (deviceScanner == null)
            {
                deviceScanner = GetComponent<DeviceScanner>() ?? FindAnyObjectByType<DeviceScanner>();
            }
        }

        private void OnEnable()
        {
            if (joinManager != null)
            {
                joinManager.OnLobbyStateChanged += RefreshLobbyUI;
                joinManager.OnLobbyStarting += HandleLobbyStarting;
            }

            if (deviceScanner != null)
            {
                deviceScanner.OnDevicesUpdated += RefreshDeviceUI;
            }

            RefreshAllUI();
        }

        private void OnDisable()
        {
            if (joinManager != null)
            {
                joinManager.OnLobbyStateChanged -= RefreshLobbyUI;
                joinManager.OnLobbyStarting -= HandleLobbyStarting;
            }

            if (deviceScanner != null)
            {
                deviceScanner.OnDevicesUpdated -= RefreshDeviceUI;
            }
        }

        private void Start()
        {
            RefreshAllUI();
        }

        public void RefreshAllUI()
        {
            RefreshDeviceUI();
            RefreshLobbyUI();
        }

        /// <summary>
        /// Updates the connected hardware devices list in the UI panel.
        /// </summary>
        public void RefreshDeviceUI()
        {
            if (deviceScanner == null) return;

            if (deviceListText != null)
            {
                deviceListText.text = deviceScanner.GetDeviceSummaryText();
            }

            if (deviceHeaderCountText != null)
            {
                int padCount = deviceScanner.ConnectedGamepadCount;
                string kbStr = deviceScanner.HasKeyboard ? "1 Keyboard" : "No Keyboard";
                string padStr = padCount == 1 ? "1 Controller" : $"{padCount} Controllers";
                deviceHeaderCountText.text = $"{kbStr} • {padStr}";
            }
        }

        /// <summary>
        /// Updates both player slot cards, status badges, and the lobby banner.
        /// </summary>
        public void RefreshLobbyUI()
        {
            if (joinManager == null) return;

            // Update Slot 1
            UpdateSlotCard(
                slot1PlayerTitleText,
                slot1StatusBadgeText,
                slot1BadgeBackground,
                slot1DeviceNameText,
                slot1PromptText,
                slot1ControlsSummaryText,
                joinManager.Slot1,
                1,
                "Press <b>SPACE / ENTER</b> or <b>Gamepad (A)</b> to Join");

            // Update Slot 2
            UpdateSlotCard(
                slot2PlayerTitleText,
                slot2StatusBadgeText,
                slot2BadgeBackground,
                slot2DeviceNameText,
                slot2PromptText,
                slot2ControlsSummaryText,
                joinManager.Slot2,
                2,
                "Press <b>R-SHIFT / NUM-ENTER</b> or <b>Gamepad (A)</b> to Join");

            // Update Lobby Banner & Instruction
            int joined = joinManager.JoinedCount;
            if (lobbyStatusText != null)
            {
                if (joinManager.IsStarting)
                {
                    lobbyStatusText.text = "<color=#38BDF8>▶ STARTING GAME... LOADING CHARACTER SELECT ◀</color>";
                }
                else if (joinManager.IsLobbyFull)
                {
                    lobbyStatusText.text = "<color=#34D399>★ LOBBY READY! (2/2 Players Joined) ★</color>";
                }
                else if (joined == 1)
                {
                    lobbyStatusText.text = "<color=#FBBF24>Waiting for Player 2 to join... (1/2)</color>";
                }
                else
                {
                    lobbyStatusText.text = "<color=#94A3B8>Waiting for players to join... (0/2)</color>";
                }
            }

            if (bottomInstructionText != null)
            {
                if (joinManager.IsStarting)
                {
                    bottomInstructionText.text = "<b><color=#67E8F9>Entering Character Selection Menu...</color></b>";
                }
                else if (joinManager.IsLobbyFull)
                {
                    bottomInstructionText.text =
                        "<b><color=#FBBF24>★ PRESS [ENTER] OR [GAMEPAD START] TO CONTINUE TO CHARACTER SELECT ★</color></b>\n" +
                        "<color=#94A3B8>[Esc] (P1) / [Del] (P2) / [B] (Gamepad) to Leave Slot</color>";
                }
                else
                {
                    bottomInstructionText.text =
                        "<b>Profile 1 (WASD):</b> [Space / Enter] to Join | [Esc] to Leave\n" +
                        "<b>Profile 2 (Arrows):</b> [R-Shift / Num-Enter] to Join | [Del] to Leave\n" +
                        "<b>Gamepad:</b> [A / Start] to Join | [B / Back] to Leave";
                }
            }
        }

        private void HandleLobbyStarting()
        {
            if (lobbyStatusText != null)
            {
                lobbyStatusText.text = "<color=#38BDF8>▶ STARTING GAME... LOADING CHARACTER SELECT ◀</color>";
            }

            if (bottomInstructionText != null)
            {
                bottomInstructionText.text = "<b><color=#67E8F9>Entering Character Selection Menu...</color></b>";
            }
        }

        private void UpdateSlotCard(
            TMP_Text titleText,
            TMP_Text badgeText,
            Image badgeBg,
            TMP_Text deviceText,
            TMP_Text promptText,
            TMP_Text controlsText,
            JoinedPlayerInfo playerInfo,
            int playerNumber,
            string defaultJoinPrompt)
        {
            if (titleText != null)
            {
                titleText.text = $"PLAYER {playerNumber}";
            }

            if (playerInfo != null)
            {
                // [JOINED] State
                if (badgeText != null)
                {
                    badgeText.text = "[JOINED]";
                    badgeText.color = Color.white;
                }

                if (badgeBg != null)
                {
                    badgeBg.color = joinedBadgeColor;
                }

                if (deviceText != null)
                {
                    deviceText.text = $"<color=#A3E635>✔ {playerInfo.GetProfileDisplayName()}</color>";
                }

                if (promptText != null)
                {
                    string leaveKey = playerInfo.sourceType == InputSourceType.GamepadDevice ? "[B / Back]" : "[Esc / Del]";
                    promptText.text = $"Press <color=#F87171>{leaveKey}</color> to Leave Slot";
                }

                if (controlsText != null)
                {
                    controlsText.text = $"<color=#CBD5E1>{playerInfo.GetControlsSummary()}</color>";
                }
            }
            else
            {
                // [WAITING] State
                if (badgeText != null)
                {
                    badgeText.text = "[WAITING]";
                    badgeText.color = Color.white;
                }

                if (badgeBg != null)
                {
                    badgeBg.color = waitingBadgeColor;
                }

                if (deviceText != null)
                {
                    deviceText.text = "<color=#94A3B8>No device assigned</color>";
                }

                if (promptText != null)
                {
                    promptText.text = defaultJoinPrompt;
                }

                if (controlsText != null)
                {
                    controlsText.text = "<color=#64748B>Waiting for player input...</color>";
                }
            }
        }
    }
}
