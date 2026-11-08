using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using PolyAndOlly.Core;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Interactive Two-Tab Settings Panel UI controller (General/Audio + Advanced Graphics).
    /// Supports simultaneously:
    /// - Mouse (drag sliders, click arrows, click tabs, hover focus)
    /// - Gamepad (D-Pad, Left Stick, LB/RB to switch tabs, Button South / A, Button East / B)
    /// - Keyboard Profile 1 (WASD, Space, Q/E for tabs, Esc to back)
    /// - Keyboard Profile 2 (Arrows, Enter/Ctrl, Tab for tabs, Backspace)
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [Header("Tab Headers")]
        [SerializeField] private Button tabGeneralButton;
        [SerializeField] private Button tabAdvancedButton;
        [SerializeField] private Image tabGeneralBg;
        [SerializeField] private Image tabAdvancedBg;
        [SerializeField] private TMP_Text tabGeneralText;
        [SerializeField] private TMP_Text tabAdvancedText;

        [Header("Tab Containers")]
        [SerializeField] private GameObject generalContainer;
        [SerializeField] private GameObject advancedContainer;

        [Header("Tab 0: General Rows")]
        [SerializeField] private List<Image> generalRowBackgrounds = new List<Image>();
        [SerializeField] private Slider masterSlider;
        [SerializeField] private TMP_Text masterValueText;
        [SerializeField] private Button masterPrevButton;
        [SerializeField] private Button masterNextButton;

        [SerializeField] private Slider musicSlider;
        [SerializeField] private TMP_Text musicValueText;
        [SerializeField] private Button musicPrevButton;
        [SerializeField] private Button musicNextButton;

        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text sfxValueText;
        [SerializeField] private Button sfxPrevButton;
        [SerializeField] private Button sfxNextButton;

        [SerializeField] private Slider camSensSlider;
        [SerializeField] private TMP_Text camSensValueText;
        [SerializeField] private Button camSensPrevButton;
        [SerializeField] private Button camSensNextButton;

        [SerializeField] private TMP_Text qualityValueText;
        [SerializeField] private Button qualityPrevButton;
        [SerializeField] private Button qualityNextButton;

        [SerializeField] private Button generalBackButton;

        [Header("Tab 1: Advanced Graphics Rows")]
        [SerializeField] private List<Image> advancedRowBackgrounds = new List<Image>();

        [SerializeField] private TMP_Text resolutionValueText;
        [SerializeField] private Button resolutionPrevButton;
        [SerializeField] private Button resolutionNextButton;

        [SerializeField] private TMP_Text displayModeValueText;
        [SerializeField] private Button displayModePrevButton;
        [SerializeField] private Button displayModeNextButton;

        [SerializeField] private TMP_Text vsyncValueText;
        [SerializeField] private Button vsyncPrevButton;
        [SerializeField] private Button vsyncNextButton;

        [SerializeField] private TMP_Text antiAliasingValueText;
        [SerializeField] private Button antiAliasingPrevButton;
        [SerializeField] private Button antiAliasingNextButton;

        [SerializeField] private TMP_Text msaaValueText;
        [SerializeField] private Button msaaPrevButton;
        [SerializeField] private Button msaaNextButton;

        [SerializeField] private TMP_Text renderScaleValueText;
        [SerializeField] private Button renderScalePrevButton;
        [SerializeField] private Button renderScaleNextButton;

        [SerializeField] private TMP_Text shadowQualityValueText;
        [SerializeField] private Button shadowQualityPrevButton;
        [SerializeField] private Button shadowQualityNextButton;

        [SerializeField] private TMP_Text bloomValueText;
        [SerializeField] private Button bloomPrevButton;
        [SerializeField] private Button bloomNextButton;

        [SerializeField] private TMP_Text ssaoValueText;
        [SerializeField] private Button ssaoPrevButton;
        [SerializeField] private Button ssaoNextButton;

        [SerializeField] private TMP_Text fpsLimitValueText;
        [SerializeField] private Button fpsLimitPrevButton;
        [SerializeField] private Button fpsLimitNextButton;

        [SerializeField] private Button resetDefaultsButton;
        [SerializeField] private Button advancedBackButton;

        [Header("Colors & Styling")]
        [SerializeField] private Color normalRowColor = new Color(0.12f, 0.16f, 0.22f, 0.65f);
        [SerializeField] private Color highlightedRowColor = new Color(0.20f, 0.45f, 0.85f, 0.90f);
        [SerializeField] private Color activeTabColor = new Color(0.25f, 0.50f, 0.90f, 1.0f);
        [SerializeField] private Color inactiveTabColor = new Color(0.10f, 0.14f, 0.20f, 0.80f);

        public int ActiveTab { get; private set; } = 0; // 0: General, 1: Advanced
        public int FocusedRowIndex { get; private set; } = 0;
        public const int TotalRows = 6;

        public event Action OnBackClicked;

        private bool _suppressSliderCallbacks = false;
        private bool _stickVerticalEngaged = false;
        private float _stickVerticalRepeatTimer = 0f;
        private bool _stickHorizontalEngaged = false;
        private float _stickHorizontalRepeatTimer = 0f;
        private bool _tabSwitchEngaged = false;

        private const float StickEngageThreshold = 0.55f;
        private const float StickNeutralThreshold = 0.20f;
        private const float StickHoldInitialDelay = 0.45f;
        private const float StickRepeatInterval = 0.20f;

        private void Awake()
        {
            // Tab Header buttons
            if (tabGeneralButton != null) tabGeneralButton.onClick.AddListener(() => SetActiveTab(0));
            if (tabAdvancedButton != null) tabAdvancedButton.onClick.AddListener(() => SetActiveTab(1));

            // Tab 0: Sliders
            if (masterSlider != null)
            {
                masterSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetMasterVolume(val);
                    UpdateMasterDisplay();
                });
            }
            if (musicSlider != null)
            {
                musicSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetMusicVolume(val);
                    UpdateMusicDisplay();
                });
            }
            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetSfxVolume(val);
                    UpdateSfxDisplay();
                });
            }
            if (camSensSlider != null)
            {
                camSensSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetCameraSensitivity(val);
                    UpdateCamSensDisplay();
                });
            }

            // Tab 0: Buttons
            if (masterPrevButton != null) masterPrevButton.onClick.AddListener(() => AdjustMasterVolume(-0.05f));
            if (masterNextButton != null) masterNextButton.onClick.AddListener(() => AdjustMasterVolume(0.05f));
            if (musicPrevButton != null) musicPrevButton.onClick.AddListener(() => AdjustMusicVolume(-0.05f));
            if (musicNextButton != null) musicNextButton.onClick.AddListener(() => AdjustMusicVolume(0.05f));
            if (sfxPrevButton != null) sfxPrevButton.onClick.AddListener(() => AdjustSfxVolume(-0.05f));
            if (sfxNextButton != null) sfxNextButton.onClick.AddListener(() => AdjustSfxVolume(0.05f));
            if (camSensPrevButton != null) camSensPrevButton.onClick.AddListener(() => AdjustCamSens(-0.1f));
            if (camSensNextButton != null) camSensNextButton.onClick.AddListener(() => AdjustCamSens(0.1f));

            if (qualityPrevButton != null) qualityPrevButton.onClick.AddListener(() => AdjustQuality(-1));
            if (qualityNextButton != null) qualityNextButton.onClick.AddListener(() => AdjustQuality(1));

            if (generalBackButton != null) generalBackButton.onClick.AddListener(HandleBack);

            // Tab 1: Advanced Graphics Buttons
            if (resolutionPrevButton != null) resolutionPrevButton.onClick.AddListener(() => AdjustResolution(-1));
            if (resolutionNextButton != null) resolutionNextButton.onClick.AddListener(() => AdjustResolution(1));

            if (displayModePrevButton != null) displayModePrevButton.onClick.AddListener(() => AdjustDisplayMode(-1));
            if (displayModeNextButton != null) displayModeNextButton.onClick.AddListener(() => AdjustDisplayMode(1));

            if (vsyncPrevButton != null) vsyncPrevButton.onClick.AddListener(() => ToggleVsync());
            if (vsyncNextButton != null) vsyncNextButton.onClick.AddListener(() => ToggleVsync());

            if (antiAliasingPrevButton != null) antiAliasingPrevButton.onClick.AddListener(() => AdjustAntiAliasing(-1));
            if (antiAliasingNextButton != null) antiAliasingNextButton.onClick.AddListener(() => AdjustAntiAliasing(1));

            if (msaaPrevButton != null) msaaPrevButton.onClick.AddListener(() => AdjustMsaa(-1));
            if (msaaNextButton != null) msaaNextButton.onClick.AddListener(() => AdjustMsaa(1));

            if (renderScalePrevButton != null) renderScalePrevButton.onClick.AddListener(() => AdjustRenderScale(-1));
            if (renderScaleNextButton != null) renderScaleNextButton.onClick.AddListener(() => AdjustRenderScale(1));

            if (shadowQualityPrevButton != null) shadowQualityPrevButton.onClick.AddListener(() => AdjustShadowQuality(-1));
            if (shadowQualityNextButton != null) shadowQualityNextButton.onClick.AddListener(() => AdjustShadowQuality(1));

            if (bloomPrevButton != null) bloomPrevButton.onClick.AddListener(() => ToggleBloom());
            if (bloomNextButton != null) bloomNextButton.onClick.AddListener(() => ToggleBloom());

            if (ssaoPrevButton != null) ssaoPrevButton.onClick.AddListener(() => ToggleSSAO());
            if (ssaoNextButton != null) ssaoNextButton.onClick.AddListener(() => ToggleSSAO());

            if (fpsLimitPrevButton != null) fpsLimitPrevButton.onClick.AddListener(() => AdjustFpsLimit(-1));
            if (fpsLimitNextButton != null) fpsLimitNextButton.onClick.AddListener(() => AdjustFpsLimit(1));

            if (resetDefaultsButton != null) resetDefaultsButton.onClick.AddListener(HandleResetDefaults);
            if (advancedBackButton != null) advancedBackButton.onClick.AddListener(HandleBack);

            AttachRowHoverTriggers();
            DisableSelectableNavigations();
        }

        private void DisableSelectableNavigations()
        {
            var selectables = GetComponentsInChildren<Selectable>(true);
            for (int i = 0; i < selectables.Length; i++)
            {
                if (selectables[i] != null)
                {
                    var nav = selectables[i].navigation;
                    nav.mode = Navigation.Mode.None;
                    selectables[i].navigation = nav;
                }
            }
        }

        private void OnEnable()
        {
            RefreshAllUI();
            SetActiveTab(ActiveTab);
            SetFocusedRow(0);
        }

        private void OnDisable()
        {
            _stickVerticalEngaged = false;
            _stickHorizontalEngaged = false;
            SettingsService.Save();
        }

        private void Update()
        {
            PollInputs();
        }

        public void SetActiveTab(int tabIndex)
        {
            ActiveTab = Mathf.Clamp(tabIndex, 0, 1);
            if (generalContainer != null) generalContainer.SetActive(ActiveTab == 0);
            if (advancedContainer != null) advancedContainer.SetActive(ActiveTab == 1);

            if (tabGeneralBg != null) tabGeneralBg.color = (ActiveTab == 0) ? activeTabColor : inactiveTabColor;
            if (tabAdvancedBg != null) tabAdvancedBg.color = (ActiveTab == 1) ? activeTabColor : inactiveTabColor;

            SetFocusedRow(0);
            RefreshAllUI();
        }

        public void RefreshAllUI()
        {
            _suppressSliderCallbacks = true;

            // Tab 0
            if (masterSlider != null) { masterSlider.minValue = 0f; masterSlider.maxValue = 1f; masterSlider.value = SettingsService.MasterVolume; }
            if (musicSlider != null) { musicSlider.minValue = 0f; musicSlider.maxValue = 1f; musicSlider.value = SettingsService.MusicVolume; }
            if (sfxSlider != null) { sfxSlider.minValue = 0f; sfxSlider.maxValue = 1f; sfxSlider.value = SettingsService.SfxVolume; }
            if (camSensSlider != null) { camSensSlider.minValue = SettingsService.MinCamSens; camSensSlider.maxValue = SettingsService.MaxCamSens; camSensSlider.value = SettingsService.CameraSensitivity; }

            _suppressSliderCallbacks = false;

            UpdateMasterDisplay();
            UpdateMusicDisplay();
            UpdateSfxDisplay();
            UpdateCamSensDisplay();
            UpdateQualityDisplay();

            // Tab 1
            UpdateResolutionDisplay();
            UpdateDisplayModeDisplay();
            UpdateVsyncDisplay();
            UpdateAntiAliasingDisplay();
            UpdateMsaaDisplay();
            UpdateRenderScaleDisplay();
            UpdateShadowQualityDisplay();
            UpdateBloomDisplay();
            UpdateSSAODisplay();
            UpdateFpsLimitDisplay();

            UpdateRowVisuals();
        }

        // Display updates
        private void UpdateMasterDisplay() { if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(SettingsService.MasterVolume * 100f)}%"; }
        private void UpdateMusicDisplay() { if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(SettingsService.MusicVolume * 100f)}%"; }
        private void UpdateSfxDisplay() { if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(SettingsService.SfxVolume * 100f)}%"; }
        private void UpdateCamSensDisplay() { if (camSensValueText != null) camSensValueText.text = $"{SettingsService.CameraSensitivity:0.0}x"; }
        private void UpdateQualityDisplay()
        {
            if (qualityValueText != null)
            {
                int q = Mathf.Clamp(SettingsService.QualityLevel, 0, SettingsService.QualityPresetNames.Length - 1);
                qualityValueText.text = SettingsService.QualityPresetNames[q];
            }
        }

        private void UpdateResolutionDisplay()
        {
            if (resolutionValueText != null && SettingsService.AvailableResolutions.Count > 0)
            {
                int idx = Mathf.Clamp(SettingsService.ResolutionIndex, 0, SettingsService.AvailableResolutions.Count - 1);
                resolutionValueText.text = SettingsService.AvailableResolutions[idx].name;
            }
        }

        private void UpdateDisplayModeDisplay()
        {
            if (displayModeValueText != null)
            {
                int m = Mathf.Clamp(SettingsService.DisplayModeIndex, 0, SettingsService.DisplayModeNames.Length - 1);
                displayModeValueText.text = SettingsService.DisplayModeNames[m];
            }
        }

        private void UpdateVsyncDisplay() { if (vsyncValueText != null) vsyncValueText.text = SettingsService.Vsync ? "AKTIF" : "NONAKTIF"; }
        private void UpdateAntiAliasingDisplay()
        {
            if (antiAliasingValueText != null)
            {
                int aa = Mathf.Clamp(SettingsService.AntiAliasingIndex, 0, SettingsService.AntiAliasingNames.Length - 1);
                antiAliasingValueText.text = SettingsService.AntiAliasingNames[aa];
            }
        }

        private void UpdateMsaaDisplay()
        {
            if (msaaValueText != null)
            {
                int m = Mathf.Clamp(SettingsService.MsaaIndex, 0, SettingsService.MsaaNames.Length - 1);
                msaaValueText.text = SettingsService.MsaaNames[m];
            }
        }

        private void UpdateRenderScaleDisplay()
        {
            if (renderScaleValueText != null)
            {
                int rs = Mathf.Clamp(SettingsService.RenderScaleIndex, 0, SettingsService.RenderScaleNames.Length - 1);
                renderScaleValueText.text = SettingsService.RenderScaleNames[rs];
            }
        }

        private void UpdateShadowQualityDisplay()
        {
            if (shadowQualityValueText != null)
            {
                int sq = Mathf.Clamp(SettingsService.ShadowQualityIndex, 0, SettingsService.ShadowQualityNames.Length - 1);
                shadowQualityValueText.text = SettingsService.ShadowQualityNames[sq];
            }
        }

        private void UpdateBloomDisplay() { if (bloomValueText != null) bloomValueText.text = SettingsService.BloomEnabled ? "AKTIF" : "NONAKTIF"; }
        private void UpdateSSAODisplay() { if (ssaoValueText != null) ssaoValueText.text = SettingsService.SSAOEnabled ? "AKTIF" : "NONAKTIF"; }
        private void UpdateFpsLimitDisplay()
        {
            if (fpsLimitValueText != null)
            {
                int f = Mathf.Clamp(SettingsService.FpsLimitIndex, 0, SettingsService.FpsLimitNames.Length - 1);
                fpsLimitValueText.text = SettingsService.FpsLimitNames[f];
            }
        }

        // Adjusters
        public void AdjustMasterVolume(float delta) { SettingsService.SetMasterVolume(SettingsService.MasterVolume + delta); if (masterSlider != null) masterSlider.value = SettingsService.MasterVolume; UpdateMasterDisplay(); }
        public void AdjustMusicVolume(float delta) { SettingsService.SetMusicVolume(SettingsService.MusicVolume + delta); if (musicSlider != null) musicSlider.value = SettingsService.MusicVolume; UpdateMusicDisplay(); }
        public void AdjustSfxVolume(float delta) { SettingsService.SetSfxVolume(SettingsService.SfxVolume + delta); if (sfxSlider != null) sfxSlider.value = SettingsService.SfxVolume; UpdateSfxDisplay(); }
        public void AdjustCamSens(float delta) { SettingsService.SetCameraSensitivity(SettingsService.CameraSensitivity + delta); if (camSensSlider != null) camSensSlider.value = SettingsService.CameraSensitivity; UpdateCamSensDisplay(); }

        private void AdjustQuality(int dir)
        {
            int cur = SettingsService.QualityLevel;
            int next = cur + dir;
            if (next < 0) next = SettingsService.QualityPresetNames.Length - 1;
            else if (next >= SettingsService.QualityPresetNames.Length) next = 0;
            SettingsService.SetQualityPreset(next);
            RefreshAllUI();
        }

        private void AdjustResolution(int dir)
        {
            if (SettingsService.AvailableResolutions.Count == 0) return;
            int next = SettingsService.ResolutionIndex + dir;
            if (next < 0) next = SettingsService.AvailableResolutions.Count - 1;
            else if (next >= SettingsService.AvailableResolutions.Count) next = 0;
            SettingsService.SetResolutionIndex(next);
            UpdateResolutionDisplay();
        }

        private void AdjustDisplayMode(int dir)
        {
            int next = SettingsService.DisplayModeIndex + dir;
            if (next < 0) next = SettingsService.DisplayModeNames.Length - 1;
            else if (next >= SettingsService.DisplayModeNames.Length) next = 0;
            SettingsService.SetDisplayMode(next);
            UpdateDisplayModeDisplay();
        }

        private void ToggleVsync()
        {
            SettingsService.SetVsync(!SettingsService.Vsync);
            UpdateVsyncDisplay();
            UpdateQualityDisplay();
        }

        private void AdjustAntiAliasing(int dir)
        {
            int next = SettingsService.AntiAliasingIndex + dir;
            if (next < 0) next = SettingsService.AntiAliasingNames.Length - 1;
            else if (next >= SettingsService.AntiAliasingNames.Length) next = 0;
            SettingsService.SetAntiAliasingMode(next);
            UpdateAntiAliasingDisplay();
            UpdateQualityDisplay();
        }

        private void AdjustMsaa(int dir)
        {
            int next = SettingsService.MsaaIndex + dir;
            if (next < 0) next = SettingsService.MsaaNames.Length - 1;
            else if (next >= SettingsService.MsaaNames.Length) next = 0;
            SettingsService.SetMsaaIndex(next);
            UpdateMsaaDisplay();
            UpdateQualityDisplay();
        }

        private void AdjustRenderScale(int dir)
        {
            int next = SettingsService.RenderScaleIndex + dir;
            if (next < 0) next = SettingsService.RenderScaleNames.Length - 1;
            else if (next >= SettingsService.RenderScaleNames.Length) next = 0;
            SettingsService.SetRenderScaleIndex(next);
            UpdateRenderScaleDisplay();
            UpdateQualityDisplay();
        }

        private void AdjustShadowQuality(int dir)
        {
            int next = SettingsService.ShadowQualityIndex + dir;
            if (next < 0) next = SettingsService.ShadowQualityNames.Length - 1;
            else if (next >= SettingsService.ShadowQualityNames.Length) next = 0;
            SettingsService.SetShadowQualityIndex(next);
            UpdateShadowQualityDisplay();
            UpdateQualityDisplay();
        }

        private void ToggleBloom()
        {
            SettingsService.SetBloomEnabled(!SettingsService.BloomEnabled);
            UpdateBloomDisplay();
            UpdateQualityDisplay();
        }

        private void ToggleSSAO()
        {
            SettingsService.SetSSAOEnabled(!SettingsService.SSAOEnabled);
            UpdateSSAODisplay();
            UpdateQualityDisplay();
        }

        private void AdjustFpsLimit(int dir)
        {
            int next = SettingsService.FpsLimitIndex + dir;
            if (next < 0) next = SettingsService.FpsLimitNames.Length - 1;
            else if (next >= SettingsService.FpsLimitNames.Length) next = 0;
            SettingsService.SetFpsLimitIndex(next);
            UpdateFpsLimitDisplay();
        }

        private void HandleResetDefaults()
        {
            SettingsService.ResetToDefaults();
            RefreshAllUI();
        }

        public void HandleBack()
        {
            SettingsService.Save();
            gameObject.SetActive(false);
            OnBackClicked?.Invoke();
        }

        // Navigation
        private List<Image> CurrentRowBackgrounds => (ActiveTab == 0) ? generalRowBackgrounds : advancedRowBackgrounds;
        public int TotalRowsInCurrentTab => CurrentRowBackgrounds.Count;

        public void SetFocusedRow(int index)
        {
            FocusedRowIndex = Mathf.Clamp(index, 0, Mathf.Max(0, TotalRowsInCurrentTab - 1));
            UpdateRowVisuals();
        }

        private void UpdateRowVisuals()
        {
            var rows = CurrentRowBackgrounds;
            for (int i = 0; i < rows.Count; i++)
            {
                var img = rows[i];
                if (img != null)
                {
                    img.color = (i == FocusedRowIndex) ? highlightedRowColor : normalRowColor;
                }
            }
        }

        private void AttachRowHoverTriggers()
        {
            AttachTriggersForList(generalRowBackgrounds, 0);
            AttachTriggersForList(advancedRowBackgrounds, 1);
        }

        private void AttachTriggersForList(List<Image> list, int tabIdx)
        {
            for (int i = 0; i < list.Count; i++)
            {
                int rowIdx = i;
                var bg = list[i];
                if (bg == null) continue;

                var trigger = bg.gameObject.GetComponent<EventTrigger>();
                if (trigger == null) trigger = bg.gameObject.AddComponent<EventTrigger>();

                var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                entry.callback.AddListener(_ =>
                {
                    if (ActiveTab == tabIdx) SetFocusedRow(rowIdx);
                });
                trigger.triggers.Add(entry);
            }
        }

        private void PollInputs()
        {
            float now = Time.unscaledTime;

            // 1. Tab Switching (Q / E, LB / RB, or Tab)
            bool tabLeft = false;
            bool tabRight = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) tabLeft = true;
                if (kb.eKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) tabRight = true;
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                var pad = Gamepad.all[i];
                if (pad == null) continue;
                if (pad.leftShoulder.wasPressedThisFrame) tabLeft = true;
                if (pad.rightShoulder.wasPressedThisFrame) tabRight = true;
            }

            if (tabLeft && ActiveTab != 0) SetActiveTab(0);
            else if (tabRight && ActiveTab != 1) SetActiveTab(1);

            // 2. Vertical Navigation (Up / Down)
            int vDir = 0;
            int kb1Y = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.KeyboardProfile1);
            int kb2Y = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.KeyboardProfile2);
            if (kb1Y != 0) vDir = kb1Y;
            else if (kb2Y != 0) vDir = kb2Y;

            if (vDir == 0)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var pad = Gamepad.all[i];
                    if (pad == null) continue;
                    int dpadY = PlayerActionMapping.ReadMenuVerticalDiscrete(InputSourceType.GamepadDevice, pad);
                    if (dpadY != 0) { vDir = dpadY; break; }
                }

                if (vDir == 0)
                {
                    float maxStickY = 0f;
                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        var pad = Gamepad.all[i];
                        if (pad == null) continue;
                        float sy = pad.leftStick.y.ReadValue();
                        if (Mathf.Abs(sy) > Mathf.Abs(maxStickY)) maxStickY = sy;
                    }

                    if (Mathf.Abs(maxStickY) < StickNeutralThreshold)
                    {
                        _stickVerticalEngaged = false;
                        _stickVerticalRepeatTimer = 0f;
                    }
                    else if (Mathf.Abs(maxStickY) >= StickEngageThreshold)
                    {
                        if (!_stickVerticalEngaged)
                        {
                            vDir = (maxStickY > 0f) ? 1 : -1;
                            _stickVerticalEngaged = true;
                            _stickVerticalRepeatTimer = now + StickHoldInitialDelay;
                        }
                        else if (now >= _stickVerticalRepeatTimer)
                        {
                            vDir = (maxStickY > 0f) ? 1 : -1;
                            _stickVerticalRepeatTimer = now + StickRepeatInterval;
                        }
                    }
                }
            }

            if (vDir != 0 && TotalRowsInCurrentTab > 0)
            {
                int newRow = (vDir > 0) ? FocusedRowIndex - 1 : FocusedRowIndex + 1;
                if (newRow < 0) newRow = TotalRowsInCurrentTab - 1;
                else if (newRow >= TotalRowsInCurrentTab) newRow = 0;
                SetFocusedRow(newRow);
            }

            // 3. Horizontal Adjustment (Left / Right)
            int hDir = 0;
            int kb1X = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.KeyboardProfile1);
            int kb2X = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.KeyboardProfile2);
            if (kb1X != 0) hDir = kb1X;
            else if (kb2X != 0) hDir = kb2X;

            if (hDir == 0)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var pad = Gamepad.all[i];
                    if (pad == null) continue;
                    int dpadX = PlayerActionMapping.ReadMenuHorizontalDiscrete(InputSourceType.GamepadDevice, pad);
                    if (dpadX != 0) { hDir = dpadX; break; }
                }

                if (hDir == 0)
                {
                    float maxStickX = 0f;
                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        var pad = Gamepad.all[i];
                        if (pad == null) continue;
                        float sx = pad.leftStick.x.ReadValue();
                        if (Mathf.Abs(sx) > Mathf.Abs(maxStickX)) maxStickX = sx;
                    }

                    if (Mathf.Abs(maxStickX) < StickNeutralThreshold)
                    {
                        _stickHorizontalEngaged = false;
                        _stickHorizontalRepeatTimer = 0f;
                    }
                    else if (Mathf.Abs(maxStickX) >= StickEngageThreshold)
                    {
                        if (!_stickHorizontalEngaged)
                        {
                            hDir = (maxStickX > 0f) ? 1 : -1;
                            _stickHorizontalEngaged = true;
                            _stickHorizontalRepeatTimer = now + StickHoldInitialDelay;
                        }
                        else if (now >= _stickHorizontalRepeatTimer)
                        {
                            hDir = (maxStickX > 0f) ? 1 : -1;
                            _stickHorizontalRepeatTimer = now + StickRepeatInterval;
                        }
                    }
                }
            }

            if (hDir != 0)
            {
                HandleHorizontalStep(hDir);
            }

            // 4. Confirm (A / Enter / Space)
            bool confirm = PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.KeyboardProfile1) ||
                           PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.KeyboardProfile2);
            if (!confirm)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    if (PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.GamepadDevice, Gamepad.all[i]))
                    {
                        confirm = true;
                        break;
                    }
                }
            }

            if (confirm)
            {
                HandleConfirm();
            }

            // 5. Back (B / Esc / Backspace)
            bool back = PlayerActionMapping.IsMenuBackPressed(InputSourceType.KeyboardProfile1) ||
                        PlayerActionMapping.IsMenuBackPressed(InputSourceType.KeyboardProfile2);
            if (!back)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    if (PlayerActionMapping.IsMenuBackPressed(InputSourceType.GamepadDevice, Gamepad.all[i]))
                    {
                        back = true;
                        break;
                    }
                }
            }

            if (back)
            {
                HandleBack();
            }
        }

        private void HandleHorizontalStep(int dir)
        {
            if (ActiveTab == 0)
            {
                switch (FocusedRowIndex)
                {
                    case 0: AdjustMasterVolume(dir * 0.05f); break;
                    case 1: AdjustMusicVolume(dir * 0.05f); break;
                    case 2: AdjustSfxVolume(dir * 0.05f); break;
                    case 3: AdjustCamSens(dir * 0.10f); break;
                    case 4: AdjustQuality(dir); break;
                }
            }
            else // Tab 1: Advanced Graphics
            {
                switch (FocusedRowIndex)
                {
                    case 0: AdjustResolution(dir); break;
                    case 1: AdjustDisplayMode(dir); break;
                    case 2: ToggleVsync(); break;
                    case 3: AdjustAntiAliasing(dir); break;
                    case 4: AdjustMsaa(dir); break;
                    case 5: AdjustRenderScale(dir); break;
                    case 6: AdjustShadowQuality(dir); break;
                    case 7: ToggleBloom(); break;
                    case 8: ToggleSSAO(); break;
                    case 9: AdjustFpsLimit(dir); break;
                }
            }
        }

        private void HandleConfirm()
        {
            if (ActiveTab == 0)
            {
                if (FocusedRowIndex == 4) AdjustQuality(1);
                else if (FocusedRowIndex == 5) HandleBack(); // Kembali button
            }
            else
            {
                switch (FocusedRowIndex)
                {
                    case 2: ToggleVsync(); break;
                    case 7: ToggleBloom(); break;
                    case 8: ToggleSSAO(); break;
                    case 10: HandleResetDefaults(); break;
                    case 11: HandleBack(); break;
                }
            }
        }
    }
}
