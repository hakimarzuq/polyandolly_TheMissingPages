using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Core Local Multiplayer Lobby Manager.
    /// Manages exactly 2 player slots (Player 1 and Player 2), handles join validation,
    /// enforces anti-duplication rules, and gracefully frees slots on device disconnect.
    /// Avoids Unity's PlayerInputManager limitation that prevents 1 keyboard from splitting into 2 players.
    /// </summary>
    [DisallowMultipleComponent]
    public class LocalPlayerJoinManager : MonoBehaviour
    {
        [Header("Scanner Reference")]
        [SerializeField] private DeviceScanner deviceScanner;

        [Header("Lobby Settings")]
        [Tooltip("If true, players can cancel / leave their slot by pressing their cancel button.")]
        [SerializeField] private bool allowPlayerLeave = true;

        [Header("Scene Transition")]
        [Tooltip("If true, automatically loads nextSceneName after start delay. If false, scene loading is skipped and only OnLobbyStarting is triggered.")]
        [SerializeField] private bool loadSceneOnStart = true;
        [Tooltip("Name of the scene to load once both players are ready and start is triggered.")]
        [SerializeField] private string nextSceneName = "CharacterSelectScene";
        [Tooltip("Delay in seconds before loading next scene to allow visual confirmation.")]
        [SerializeField] private float transitionDelay = 0.5f;

        public bool LoadSceneOnStart { get => loadSceneOnStart; set => loadSceneOnStart = value; }

        [Header("Debug")]
        [SerializeField] private bool logJoinEvents = true;

        // Exactly two slots
        private JoinedPlayerInfo slot1Player = null;
        private JoinedPlayerInfo slot2Player = null;

        /// <summary>
        /// Triggered when a player joins a slot (slotIndex: 0 for Player 1, 1 for Player 2).
        /// </summary>
        public event Action<int, JoinedPlayerInfo> OnPlayerJoined;

        /// <summary>
        /// Triggered when a player leaves or is disconnected from a slot (slotIndex: 0 or 1).
        /// </summary>
        public event Action<int, JoinedPlayerInfo> OnPlayerLeft;

        /// <summary>
        /// Triggered whenever any lobby slot changes (join, leave, disconnect).
        /// </summary>
        public event Action OnLobbyStateChanged;

        /// <summary>
        /// Triggered when the lobby initiates the countdown/transition to the game or character select.
        /// </summary>
        public event Action OnLobbyStarting;

        private bool isStarting = false;
        public bool IsStarting => isStarting;
        public string NextSceneName => nextSceneName;

        public JoinedPlayerInfo Slot1 => slot1Player;
        public JoinedPlayerInfo Slot2 => slot2Player;
        public bool IsSlot1Occupied => slot1Player != null;
        public bool IsSlot2Occupied => slot2Player != null;
        public int JoinedCount => (IsSlot1Occupied ? 1 : 0) + (IsSlot2Occupied ? 1 : 0);
        public bool IsLobbyFull => IsSlot1Occupied && IsSlot2Occupied;
        public bool IsLobbyReady => IsLobbyFull;

        private void Awake()
        {
            if (deviceScanner == null)
            {
                deviceScanner = GetComponent<DeviceScanner>() ?? FindAnyObjectByType<DeviceScanner>();
            }
        }

        private void OnEnable()
        {
            if (deviceScanner != null)
            {
                deviceScanner.OnDeviceStatusChanged += HandleDeviceStatusChanged;
            }
        }

        private void OnDisable()
        {
            if (deviceScanner != null)
            {
                deviceScanner.OnDeviceStatusChanged -= HandleDeviceStatusChanged;
            }
        }

        private void Update()
        {
            if (isStarting) return;

            PollPlayerJoining();

            if (allowPlayerLeave)
            {
                PollPlayerLeaving();
            }

            if (IsLobbyFull)
            {
                PollStartGame();
            }
        }

        /// <summary>
        /// Checks for Join inputs from eligible sources if any slot is available.
        /// </summary>
        private void PollPlayerJoining()
        {
            if (IsLobbyFull) return;

            // 1. Check Keyboard Profile 1 (WASD / Left-side)
            if (PlayerActionMapping.IsJoinPressed(InputSourceType.KeyboardProfile1))
            {
                TryJoinPlayer(InputSourceType.KeyboardProfile1, -1, "Keyboard (Profile 1: WASD)", null);
            }

            // 2. Check Keyboard Profile 2 (Arrow Keys / Right-side)
            if (PlayerActionMapping.IsJoinPressed(InputSourceType.KeyboardProfile2))
            {
                TryJoinPlayer(InputSourceType.KeyboardProfile2, -1, "Keyboard (Profile 2: Arrows)", null);
            }

            // 3. Check Connected Gamepads
            int padCount = Gamepad.all.Count;
            for (int i = 0; i < padCount; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null) continue;

                if (PlayerActionMapping.IsJoinPressed(InputSourceType.GamepadDevice, pad))
                {
                    TryJoinPlayer(InputSourceType.GamepadDevice, pad.deviceId, pad.displayName, pad);
                }
            }
        }

        /// <summary>
        /// Attempts to register an input source to the first open player slot.
        /// Enforces anti-duplication and maximum 2 player capacity.
        /// </summary>
        public bool TryJoinPlayer(InputSourceType sourceType, int deviceId, string deviceDisplayName, Gamepad gamepad)
        {
            // Rule 1: Cannot join if both slots are filled
            if (IsLobbyFull)
            {
                return false;
            }

            // Rule 2: Anti-duplication - cannot join if this source is already registered
            if (IsSourceAlreadyJoined(sourceType, deviceId))
            {
                return false;
            }

            // Assign to first open slot (0 = Player 1, 1 = Player 2)
            int targetSlotIndex = !IsSlot1Occupied ? 0 : 1;
            var newPlayer = new JoinedPlayerInfo(targetSlotIndex, sourceType, deviceId, deviceDisplayName, gamepad);

            if (targetSlotIndex == 0)
            {
                slot1Player = newPlayer;
            }
            else
            {
                slot2Player = newPlayer;
            }

            if (logJoinEvents)
            {
                Debug.Log($"<color=green>[LocalPlayerJoinManager]</color> <b>Player {targetSlotIndex + 1} JOINED</b>: " +
                          $"{newPlayer.GetProfileDisplayName()} (Slot {targetSlotIndex + 1})");
            }

            OnPlayerJoined?.Invoke(targetSlotIndex, newPlayer);
            OnLobbyStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Checks for Leave / Cancel input from currently joined players.
        /// </summary>
        private void PollPlayerLeaving()
        {
            if (IsSlot1Occupied)
            {
                if (PlayerActionMapping.IsCancelPressed(slot1Player.sourceType, slot1Player.gamepad))
                {
                    RemovePlayer(0, "Player Cancelled");
                }
            }

            if (IsSlot2Occupied)
            {
                if (PlayerActionMapping.IsCancelPressed(slot2Player.sourceType, slot2Player.gamepad))
                {
                    RemovePlayer(1, "Player Cancelled");
                }
            }
        }

        /// <summary>
        /// Removes a player from the specified slot and frees it for new joins.
        /// </summary>
        public void RemovePlayer(int slotIndex, string reason = "")
        {
            JoinedPlayerInfo removedPlayer = null;

            if (slotIndex == 0 && slot1Player != null)
            {
                removedPlayer = slot1Player;
                slot1Player = null;
            }
            else if (slotIndex == 1 && slot2Player != null)
            {
                removedPlayer = slot2Player;
                slot2Player = null;
            }

            if (removedPlayer != null)
            {
                if (logJoinEvents)
                {
                    Debug.Log($"<color=orange>[LocalPlayerJoinManager]</color> <b>Player {slotIndex + 1} LEFT</b>: " +
                              $"{removedPlayer.GetProfileDisplayName()} (Reason: {reason})");
                }

                OnPlayerLeft?.Invoke(slotIndex, removedPlayer);
                OnLobbyStateChanged?.Invoke();
            }
        }

        /// <summary>
        /// Handles hotplugging and disconnect events. If a joined controller disconnects,
        /// automatically frees that slot back to [WAITING].
        /// </summary>
        private void HandleDeviceStatusChanged(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad disconnectedGamepad)) return;

            if (change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed)
            {
                int disconnectedId = disconnectedGamepad.deviceId;

                if (IsSlot1Occupied && slot1Player.sourceType == InputSourceType.GamepadDevice && slot1Player.deviceId == disconnectedId)
                {
                    RemovePlayer(0, "Controller Disconnected");
                }

                if (IsSlot2Occupied && slot2Player.sourceType == InputSourceType.GamepadDevice && slot2Player.deviceId == disconnectedId)
                {
                    RemovePlayer(1, "Controller Disconnected");
                }
            }
        }

        /// <summary>
        /// Checks whether a specific logical source or gamepad is already assigned to a slot.
        /// </summary>
        public bool IsSourceAlreadyJoined(InputSourceType type, int deviceId)
        {
            if (IsSlot1Occupied && slot1Player.Matches(type, deviceId))
            {
                return true;
            }

            if (IsSlot2Occupied && slot2Player.Matches(type, deviceId))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// When both player slots are filled, listens for Start / Confirm input to proceed to the next scene.
        /// </summary>
        private void PollStartGame()
        {
            bool startTriggered = false;

            if (slot1Player != null && PlayerActionMapping.IsStartOrContinuePressed(slot1Player.sourceType, slot1Player.gamepad))
            {
                startTriggered = true;
            }
            else if (slot2Player != null && PlayerActionMapping.IsStartOrContinuePressed(slot2Player.sourceType, slot2Player.gamepad))
            {
                startTriggered = true;
            }

            if (startTriggered)
            {
                StartGame();
            }
        }

        /// <summary>
        /// Saves player configurations to LobbySessionData and initiates the scene transition.
        /// </summary>
        public void StartGame()
        {
            if (isStarting || !IsLobbyFull) return;

            isStarting = true;
            LobbySessionData.SetSession(slot1Player, slot2Player);

            if (logJoinEvents)
            {
                if (loadSceneOnStart)
                {
                    Debug.Log($"<color=green>[LocalPlayerJoinManager]</color> Starting game! Transitioning to '<b>{nextSceneName}</b>'...");
                }
                else
                {
                    Debug.Log("<color=green>[LocalPlayerJoinManager]</color> Starting game in-scene! Session configured.");
                }
            }

            OnLobbyStarting?.Invoke();
            StartCoroutine(TransitionRoutine());
        }

        private IEnumerator TransitionRoutine()
        {
            yield return new WaitForSecondsRealtime(transitionDelay);

            if (loadSceneOnStart)
            {
                if (!string.IsNullOrEmpty(nextSceneName))
                {
                    PolyAndOlly.UI.LoadingScreenController.LoadScene(nextSceneName);
                }
                else
                {
                    Debug.LogError("[LocalPlayerJoinManager] nextSceneName is not configured!");
                }
            }
            else
            {
                isStarting = false;
            }
        }

        /// <summary>
        /// Resets both slots to empty.
        /// </summary>
        public void ResetLobby()
        {
            isStarting = false;
            slot1Player = null;
            slot2Player = null;
            OnLobbyStateChanged?.Invoke();
        }
    }
}
