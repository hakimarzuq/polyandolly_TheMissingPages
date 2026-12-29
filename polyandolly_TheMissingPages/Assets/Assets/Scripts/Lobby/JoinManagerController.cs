using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using PolyAndOlly.Core;

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Runtime Controller for the Join Manager (3-column Character & Device Assignment).
    /// Orchestrates PlayerSlotAssignment, InputDeviceRegistry, and JoinManagerPanel UI.
    /// Supports NewGame, Continue, and Reassign modes.
    /// Handles per-chip hardware polling and mouse click interactions.
    /// </summary>
    public class JoinManagerController : MonoBehaviour
    {
        [Header("UI Panel Reference")]
        [SerializeField] private JoinManagerPanel panel;

        [Header("Mode Configuration")]
        [SerializeField] private JoinManagerMode mode = JoinManagerMode.NewGame;
        [SerializeField] private string targetChapterScene = "SC_Chapter1-Revisi";
        public string TargetChapterScene => targetChapterScene;

        [Header("Input Stick Debounce Settings")]
        [SerializeField] private float stickDebounceDelay = 0.28f;

        public PlayerSlotAssignment Assignment { get; private set; }
        public InputDeviceRegistry Registry { get; private set; }
        public JoinManagerMode Mode => mode;

        public event Action OnBackRequested;
        public event Action OnReassignFinished;

        private readonly Dictionary<string, float> _chipNextMoveTime = new Dictionary<string, float>();

        private void Awake()
        {
            if (panel == null)
            {
                panel = GetComponentInChildren<JoinManagerPanel>(true);
            }

            Assignment = new PlayerSlotAssignment();
            Registry = new InputDeviceRegistry();

            Assignment.OnChanged += HandleAssignmentChanged;
            Assignment.OnMoveBlocked += HandleMoveBlocked;
            Assignment.OnReadyToStart += HandleReadyToStart;

            if (panel != null)
            {
                panel.OnRequestMoveLeft += chip => RequestMoveLeft(chip.Id);
                panel.OnRequestMoveRight += chip => RequestMoveRight(chip.Id);
                panel.OnRequestReady += chip => RequestToggleReady(chip.Id);
                panel.OnStartClicked += HandleStartButtonClicked;
                panel.OnBackClicked += HandleBackButtonClicked;
            }
        }

        private void OnEnable()
        {
            Registry.Attach(Assignment);
            if (panel != null)
            {
                panel.SetMode(mode);
                panel.SyncChips(Assignment.Chips);
                panel.UpdateSlotVisuals(Assignment);
            }
        }

        private void OnDisable()
        {
            Registry.Detach();
        }

        private void Update()
        {
            PollHardwareInputs();
        }

        public void SetupMode(JoinManagerMode newMode, string sceneName = "SC_Chapter1-Revisi")
        {
            mode = newMode;
            targetChapterScene = sceneName;
            if (Assignment == null) Assignment = new PlayerSlotAssignment();
            if (panel != null)
            {
                panel.SetMode(mode);
                panel.UpdateSlotVisuals(Assignment);
            }
        }

        private void PollHardwareInputs()
        {
            if (Assignment == null) return;

            var chips = Assignment.Chips;
            float now = Time.unscaledTime;

            for (int i = 0; i < chips.Count; i++)
            {
                var chip = chips[i];
                Gamepad pad = ResolveGamepadForChip(chip);

                // 1. Horizontal Move Check
                int discreteDir = PlayerActionMapping.ReadMenuHorizontalDiscrete(chip.SourceType, pad);
                float rawAxis = PlayerActionMapping.ReadMenuHorizontalRaw(chip.SourceType, pad);

                int moveDir = 0;
                if (discreteDir != 0)
                {
                    moveDir = discreteDir;
                }
                else if (Mathf.Abs(rawAxis) > 0.55f)
                {
                    if (!_chipNextMoveTime.TryGetValue(chip.Id, out float nextTime) || now >= nextTime)
                    {
                        moveDir = (rawAxis > 0f) ? 1 : -1;
                        _chipNextMoveTime[chip.Id] = now + stickDebounceDelay;
                    }
                }
                else
                {
                    // Reset stick debounce once returned to neutral deadzone
                    _chipNextMoveTime[chip.Id] = 0f;
                }

                if (moveDir < 0)
                {
                    RequestMoveLeft(chip.Id);
                }
                else if (moveDir > 0)
                {
                    RequestMoveRight(chip.Id);
                }

                // 2. Confirm / Ready Check
                if (PlayerActionMapping.IsMenuConfirmPressed(chip.SourceType, pad))
                {
                    if (chip.Location != ChipLocation.Center && !chip.IsReady)
                    {
                        Assignment.PressReady(chip.Id);
                    }
                    else if (Assignment.CanStart)
                    {
                        HandleReadyToStart();
                        return;
                    }
                }

                // 3. Back / Cancel Check
                if (PlayerActionMapping.IsMenuBackPressed(chip.SourceType, pad))
                {
                    SlotBackResult res = Assignment.PressBack(chip.Id);
                    if (res == SlotBackResult.ExitRequested)
                    {
                        HandleBackButtonClicked();
                        return;
                    }
                }
            }
        }

        private Gamepad ResolveGamepadForChip(DeviceChip chip)
        {
            if (!chip.IsGamepad) return null;
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                if (Gamepad.all[i].deviceId == chip.DeviceId) return Gamepad.all[i];
            }
            return null;
        }

        private void RequestMoveLeft(string chipId)
        {
            var res = Assignment.MoveLeft(chipId);
            if (res == SlotMoveResult.Blocked)
            {
                var view = panel != null ? panel.GetChipView(chipId) : null;
                if (view != null) view.PlayBlockedFeedback();
            }
        }

        private void RequestMoveRight(string chipId)
        {
            var res = Assignment.MoveRight(chipId);
            if (res == SlotMoveResult.Blocked)
            {
                var view = panel != null ? panel.GetChipView(chipId) : null;
                if (view != null) view.PlayBlockedFeedback();
            }
        }

        private void RequestToggleReady(string chipId)
        {
            var chip = Assignment.Find(chipId);
            if (chip == null || chip.Location == ChipLocation.Center) return;

            if (chip.IsReady)
            {
                Assignment.PressBack(chipId);
            }
            else
            {
                Assignment.PressReady(chipId);
            }
        }

        private void HandleAssignmentChanged()
        {
            if (panel != null)
            {
                panel.SyncChips(Assignment.Chips);
                panel.UpdateSlotVisuals(Assignment);
            }
        }

        private void HandleMoveBlocked(DeviceChip chip)
        {
            if (panel != null && chip != null)
            {
                var view = panel.GetChipView(chip.Id);
                if (view != null) view.PlayBlockedFeedback();
            }
        }

        private void HandleReadyToStart()
        {
            if (!Assignment.CanStart) return;

            // Commit slot choices to session (Player1 = Poly, Player2 = Olly)
            Assignment.CommitToSession();

            Debug.Log($"<color=green>[JoinManagerController]</color> Both players ready in mode '{mode}'! Committing session...");

            switch (mode)
            {
                case JoinManagerMode.NewGame:
                case JoinManagerMode.Continue:
                    string sceneToLoad = targetChapterScene;
                    if (string.IsNullOrEmpty(sceneToLoad))
                    {
                        sceneToLoad = "SC_Chapter1-Revisi";
                    }

                    if (panel != null)
                    {
                        panel.SetLoadingFeedback($"MEMUAT {sceneToLoad}... MOHON TUNGGU");
                    }

                    if (Application.CanStreamedLevelBeLoaded(sceneToLoad))
                    {
                        PolyAndOlly.UI.LoadingScreenController.LoadScene(sceneToLoad);
                    }
                    else
                    {
                        Debug.LogError($"<color=red>[JoinManagerController]</color> Scene '{sceneToLoad}' is not in Build Settings! Searching fallback...");
                        string fallback = "SC_Chapter1-Revisi";
                        if (!Application.CanStreamedLevelBeLoaded(fallback))
                        {
                            fallback = "SC_Chapter2-Revisi";
                        }
                        if (!Application.CanStreamedLevelBeLoaded(fallback) && SceneManager.sceneCountInBuildSettings > 1)
                        {
                            PolyAndOlly.UI.LoadingScreenController.LoadScene(1);
                        }
                        else if (Application.CanStreamedLevelBeLoaded(fallback))
                        {
                            PolyAndOlly.UI.LoadingScreenController.LoadScene(fallback);
                        }
                        else
                        {
                            Debug.LogError($"<color=red>[JoinManagerController]</color> No valid chapter scene could be loaded from Build Settings!");
                        }
                    }
                    break;

                case JoinManagerMode.Reassign:
                    // Reapply input bindings to active gameplay characters
                    if (CoopInputManager.Instance != null)
                    {
                        CoopInputManager.Instance.ApplyCharacterInputAssignment();
                    }
                    gameObject.SetActive(false);
                    OnReassignFinished?.Invoke();
                    break;
            }
        }

        private void HandleStartButtonClicked()
        {
            if (Assignment.CanStart)
            {
                HandleReadyToStart();
            }
        }

        private void HandleBackButtonClicked()
        {
            OnBackRequested?.Invoke();
        }
    }
}
