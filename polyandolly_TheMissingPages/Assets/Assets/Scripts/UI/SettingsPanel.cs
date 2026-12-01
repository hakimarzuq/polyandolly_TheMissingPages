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
    public enum KontrolSubPage
    {
        Main = 0,
        GamepadGuide = 1,
        KeyboardGuide = 2
    }

    /// <summary>
    /// Interactive Three-Tab Tearaway Spiral Notebook Settings Panel:
    /// - Tab 0: Kontrol (Camera Sens, Mouse Sens, Invert Y, Vibration + Read-Only Gamepad & Keyboard Visual Guides)
    /// - Tab 1: Suara (Master, Music, SFX Volume)
    /// - Tab 2: Grafis (10 Advanced Graphics Options + Quality Preset + Reset Default)
    /// Supports Mouse, Gamepad (D-Pad/Stick/A/B/LB/RB), and Keyboard (WASD/Arrows/Q/E/Tab/Enter/Esc).
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [Header("Notebook Header & Tabs")]
        [SerializeField] private TMP_Text pageTitleText;
        [SerializeField] private Button tabKontrolButton;
        [SerializeField] private Button tabGeneralButton;  // Tab 1: Suara
        [SerializeField] private Button tabAdvancedButton; // Tab 2: Grafis
        [SerializeField] private Image tabKontrolBg;
        [SerializeField] private Image tabGeneralBg;
        [SerializeField] private Image tabAdvancedBg;
        [SerializeField] private TMP_Text tabKontrolText;
        [SerializeField] private TMP_Text tabGeneralText;
        [SerializeField] private TMP_Text tabAdvancedText;

        [Header("Tab Sprite States")]
        [SerializeField] private Sprite tabActiveSprite;
        [SerializeField] private Sprite tabInactiveSprite;

        [Header("Tab Containers")]
        [SerializeField] private GameObject kontrolContainer;
        [SerializeField] private GameObject generalContainer;   // Suara
        [SerializeField] private GameObject advancedContainer;  // Grafis

        [Header("Tab 0: Kontrol Main & Read-Only Guides")]
        [SerializeField] private GameObject kontrolMainView;
        [SerializeField] private GameObject gamepadGuideView;
        [SerializeField] private GameObject keyboardGuideView;
        [SerializeField] private List<Image> kontrolRowBackgrounds = new List<Image>();

        [SerializeField] private Slider camSensSlider;
        [SerializeField] private TMP_Text camSensValueText;
        [SerializeField] private Button camSensPrevButton;
        [SerializeField] private Button camSensNextButton;

        [SerializeField] private Slider mouseSensSlider;
        [SerializeField] private TMP_Text mouseSensValueText;
        [SerializeField] private Button mouseSensPrevButton;
        [SerializeField] private Button mouseSensNextButton;

        [SerializeField] private TMP_Text invertYValueText;
        [SerializeField] private Button invertYPrevButton;
        [SerializeField] private Button invertYNextButton;

        [SerializeField] private TMP_Text vibrationValueText;
        [SerializeField] private Button vibrationPrevButton;
        [SerializeField] private Button vibrationNextButton;

        [SerializeField] private Button openGamepadGuideButton;
        [SerializeField] private Button openKeyboardGuideButton;
        [SerializeField] private Button resetKontrolButton;
        [SerializeField] private Button kontrolBackButton;
        [SerializeField] private Button gamepadGuideBackButton;
        [SerializeField] private Button keyboardGuideBackButton;

        [Header("Tab 1: Suara Rows")]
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

        [SerializeField] private Button generalBackButton;

        [Header("Tab 2: Grafis Rows")]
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

        [SerializeField] private TMP_Text qualityValueText;
        [SerializeField] private Button qualityPrevButton;
        [SerializeField] private Button qualityNextButton;

        [SerializeField] private Button resetDefaultsButton;
        [SerializeField] private Button advancedBackButton;

        [Header("Footer Hints")]
        [SerializeField] private TMP_Text footerHintText;

        [Header("Colors & Styling (Tearaway Notebook)")]
        [SerializeField] private Color normalRowColor = new Color(1.00f, 1.00f, 1.00f, 0.96f);
        [SerializeField] private Color highlightedRowColor = new Color(1.00f, 0.92f, 0.62f, 1.00f);
        [SerializeField] private Color activeTabColor = Color.white;
        [SerializeField] private Color inactiveTabColor = new Color(0.95f, 0.90f, 0.80f, 0.92f);

        public int ActiveTab { get; private set; } = 0; // 0: Kontrol, 1: Suara, 2: Grafis
        public KontrolSubPage CurrentKontrolSubPage { get; private set; } = KontrolSubPage.Main;
        public int FocusedRowIndex { get; private set; } = 0;
        public const int TotalRows = 6;

        public event Action OnBackClicked;

        private bool _suppressSliderCallbacks = false;
        private bool _stickVerticalEngaged = false;
        private float _stickVerticalRepeatTimer = 0f;
        private bool _stickHorizontalEngaged = false;
        private float _stickHorizontalRepeatTimer = 0f;
        private InputPromptMode? _lastRenderedPromptMode = null;

        private const float StickEngageThreshold = 0.55f;
        private const float StickNeutralThreshold = 0.20f;
        private const float StickHoldInitialDelay = 0.45f;
        private const float StickRepeatInterval = 0.20f;

        private void Awake()
        {
            if (tabActiveSprite == null) tabActiveSprite = TearawayHudThemeHelper.LoadSprite("Settings/settings_tab_active");
            if (tabInactiveSprite == null) tabInactiveSprite = TearawayHudThemeHelper.LoadSprite("Settings/settings_tab_inactive");

            // Tab Header buttons
            if (tabKontrolButton != null) tabKontrolButton.onClick.AddListener(() => SetActiveTab(0));
            if (tabGeneralButton != null) tabGeneralButton.onClick.AddListener(() => SetActiveTab(1));
            if (tabAdvancedButton != null) tabAdvancedButton.onClick.AddListener(() => SetActiveTab(2));

            // Tab 0: Kontrol
            if (camSensSlider != null)
            {
                camSensSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetCameraSensitivity(val);
                    UpdateCamSensDisplay();
                });
            }
            if (mouseSensSlider != null)
            {
                mouseSensSlider.onValueChanged.AddListener(val =>
                {
                    if (_suppressSliderCallbacks) return;
                    SettingsService.SetMouseSensitivity(val);
                    UpdateMouseSensDisplay();
                });
            }
            if (camSensPrevButton != null) camSensPrevButton.onClick.AddListener(() => AdjustCamSens(-0.1f));
            if (camSensNextButton != null) camSensNextButton.onClick.AddListener(() => AdjustCamSens(0.1f));
            if (mouseSensPrevButton != null) mouseSensPrevButton.onClick.AddListener(() => AdjustMouseSens(-0.1f));
            if (mouseSensNextButton != null) mouseSensNextButton.onClick.AddListener(() => AdjustMouseSens(0.1f));
            if (invertYPrevButton != null) invertYPrevButton.onClick.AddListener(ToggleInvertY);
            if (invertYNextButton != null) invertYNextButton.onClick.AddListener(ToggleInvertY);
            if (vibrationPrevButton != null) vibrationPrevButton.onClick.AddListener(ToggleVibration);
            if (vibrationNextButton != null) vibrationNextButton.onClick.AddListener(ToggleVibration);

            if (openGamepadGuideButton != null) openGamepadGuideButton.onClick.AddListener(() => SetKontrolSubPage(KontrolSubPage.GamepadGuide));
            if (openKeyboardGuideButton != null) openKeyboardGuideButton.onClick.AddListener(() => SetKontrolSubPage(KontrolSubPage.KeyboardGuide));
            if (resetKontrolButton != null) resetKontrolButton.onClick.AddListener(HandleResetKontrol);
            if (kontrolBackButton != null) kontrolBackButton.onClick.AddListener(HandleBack);
            if (gamepadGuideBackButton != null) gamepadGuideBackButton.onClick.AddListener(() => SetKontrolSubPage(KontrolSubPage.Main));
            if (keyboardGuideBackButton != null) keyboardGuideBackButton.onClick.AddListener(() => SetKontrolSubPage(KontrolSubPage.Main));

            // Tab 1: Suara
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

            if (masterPrevButton != null) masterPrevButton.onClick.AddListener(() => AdjustMasterVolume(-0.05f));
            if (masterNextButton != null) masterNextButton.onClick.AddListener(() => AdjustMasterVolume(0.05f));
            if (musicPrevButton != null) musicPrevButton.onClick.AddListener(() => AdjustMusicVolume(-0.05f));
            if (musicNextButton != null) musicNextButton.onClick.AddListener(() => AdjustMusicVolume(0.05f));
            if (sfxPrevButton != null) sfxPrevButton.onClick.AddListener(() => AdjustSfxVolume(-0.05f));
            if (sfxNextButton != null) sfxNextButton.onClick.AddListener(() => AdjustSfxVolume(0.05f));
            if (generalBackButton != null) generalBackButton.onClick.AddListener(HandleBack);

            // Tab 2: Grafis
            if (resolutionPrevButton != null) resolutionPrevButton.onClick.AddListener(() => AdjustResolution(-1));
            if (resolutionNextButton != null) resolutionNextButton.onClick.AddListener(() => AdjustResolution(1));
            if (displayModePrevButton != null) displayModePrevButton.onClick.AddListener(() => AdjustDisplayMode(-1));
            if (displayModeNextButton != null) displayModeNextButton.onClick.AddListener(() => AdjustDisplayMode(1));
            if (vsyncPrevButton != null) vsyncPrevButton.onClick.AddListener(ToggleVsync);
            if (vsyncNextButton != null) vsyncNextButton.onClick.AddListener(ToggleVsync);
            if (antiAliasingPrevButton != null) antiAliasingPrevButton.onClick.AddListener(() => AdjustAntiAliasing(-1));
            if (antiAliasingNextButton != null) antiAliasingNextButton.onClick.AddListener(() => AdjustAntiAliasing(1));
            if (msaaPrevButton != null) msaaPrevButton.onClick.AddListener(() => AdjustMsaa(-1));
            if (msaaNextButton != null) msaaNextButton.onClick.AddListener(() => AdjustMsaa(1));
            if (renderScalePrevButton != null) renderScalePrevButton.onClick.AddListener(() => AdjustRenderScale(-1));
            if (renderScaleNextButton != null) renderScaleNextButton.onClick.AddListener(() => AdjustRenderScale(1));
            if (shadowQualityPrevButton != null) shadowQualityPrevButton.onClick.AddListener(() => AdjustShadowQuality(-1));
            if (shadowQualityNextButton != null) shadowQualityNextButton.onClick.AddListener(() => AdjustShadowQuality(1));
            if (bloomPrevButton != null) bloomPrevButton.onClick.AddListener(ToggleBloom);
            if (bloomNextButton != null) bloomNextButton.onClick.AddListener(ToggleBloom);
            if (ssaoPrevButton != null) ssaoPrevButton.onClick.AddListener(ToggleSSAO);
            if (ssaoNextButton != null) ssaoNextButton.onClick.AddListener(ToggleSSAO);
            if (fpsLimitPrevButton != null) fpsLimitPrevButton.onClick.AddListener(() => AdjustFpsLimit(-1));
            if (fpsLimitNextButton != null) fpsLimitNextButton.onClick.AddListener(() => AdjustFpsLimit(1));
            if (qualityPrevButton != null) qualityPrevButton.onClick.AddListener(() => AdjustQuality(-1));
            if (qualityNextButton != null) qualityNextButton.onClick.AddListener(() => AdjustQuality(1));

            if (resetDefaultsButton != null) resetDefaultsButton.onClick.AddListener(HandleResetDefaults);
            if (advancedBackButton != null) advancedBackButton.onClick.AddListener(HandleBack);

            AttachRowHoverTriggers();
            DisableSelectableNavigations();
            if (footerHintText == null)
            {
                footerHintText = transform.Find("HintText")?.GetComponent<TMP_Text>();
            }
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
            CurrentKontrolSubPage = KontrolSubPage.Main;
            RefreshAllUI();
            SetActiveTab(ActiveTab);
            SetFocusedRow(0);
            UpdateFooterHint(true);
        }

        private void OnDisable()
        {
            _stickVerticalEngaged = false;
            _stickHorizontalEngaged = false;
            SettingsService.Save();
        }

        private void Update()
        {
            UpdateFooterHint(false);
            PollInputs();
        }

        public void UpdateFooterHint(bool force = false)
        {
            if (footerHintText == null)
            {
                footerHintText = transform.Find("HintText")?.GetComponent<TMP_Text>();
                if (footerHintText == null) return;
            }

            InputPromptMode mode = ActiveInputDeviceTracker.GetSharedMenuMode();
            if (!force && _lastRenderedPromptMode.HasValue && _lastRenderedPromptMode.Value == mode)
            {
                return;
            }
            _lastRenderedPromptMode = mode;

            bool isGuide = ActiveTab == 0 && CurrentKontrolSubPage != KontrolSubPage.Main;
            if (isGuide)
            {
                footerHintText.text = mode == InputPromptMode.GamepadOnly
                    ? "<color=#FFE066>[A / B]</color> Kembali ke Pengaturan Kontrol"
                    : "<color=#FFE066>[Enter / Esc]</color> Kembali ke Pengaturan Kontrol";
                return;
            }

            if (mode == InputPromptMode.GamepadOnly)
            {
                footerHintText.text = "<color=#FFE066>[LB / RB]</color> Ganti Tab   |   <color=#FFE066>[D-Pad / L-Stick]</color> Navigasi   |   <color=#FFE066>[D-Pad ◄►]</color> Ubah Nilai   |   <color=#FFE066>[A]</color> Pilih   |   <color=#FFE066>[B]</color> Kembali";
            }
            else
            {
                footerHintText.text = "<color=#FFE066>[Q / E]</color> Ganti Tab   |   <color=#FFE066>[WASD / Panah]</color> Navigasi   |   <color=#FFE066>[A/D / ◄►]</color> Ubah Nilai   |   <color=#FFE066>[Enter]</color> Pilih   |   <color=#FFE066>[Esc]</color> Kembali";
            }
        }

        public void SetActiveTab(int tabIndex)
        {
            ActiveTab = Mathf.Clamp(tabIndex, 0, 2);
            if (ActiveTab != 0) CurrentKontrolSubPage = KontrolSubPage.Main;

            if (kontrolContainer != null) kontrolContainer.SetActive(ActiveTab == 0);
            if (generalContainer != null) generalContainer.SetActive(ActiveTab == 1);
            if (advancedContainer != null) advancedContainer.SetActive(ActiveTab == 2);

            ApplyTabVisual(tabKontrolBg, ActiveTab == 0);
            ApplyTabVisual(tabGeneralBg, ActiveTab == 1);
            ApplyTabVisual(tabAdvancedBg, ActiveTab == 2);

            ApplyKontrolSubPageVisuals();
            UpdateHeaderTitle();
            SetFocusedRow(0);
            RefreshAllUI();
            UpdateFooterHint(true);
        }

        public void SetKontrolSubPage(KontrolSubPage subPage)
        {
            if (ActiveTab != 0) SetActiveTab(0);
            CurrentKontrolSubPage = subPage;
            ApplyKontrolSubPageVisuals();
            UpdateHeaderTitle();
            if (subPage == KontrolSubPage.Main)
            {
                UpdateRowVisuals();
            }
            UpdateFooterHint(true);
        }

        private void ApplyKontrolSubPageVisuals()
        {
            if (kontrolMainView != null) kontrolMainView.SetActive(CurrentKontrolSubPage == KontrolSubPage.Main);
            if (gamepadGuideView != null) gamepadGuideView.SetActive(CurrentKontrolSubPage == KontrolSubPage.GamepadGuide);
            if (keyboardGuideView != null) keyboardGuideView.SetActive(CurrentKontrolSubPage == KontrolSubPage.KeyboardGuide);
        }

        private void UpdateHeaderTitle()
        {
            if (pageTitleText == null) return;
            switch (ActiveTab)
            {
                case 0:
                    if (CurrentKontrolSubPage == KontrolSubPage.GamepadGuide)
                        pageTitleText.text = "Kontrol  ›  Panduan Gamepad";
                    else if (CurrentKontrolSubPage == KontrolSubPage.KeyboardGuide)
                        pageTitleText.text = "Kontrol  ›  Panduan Keyboard";
                    else
                        pageTitleText.text = "Kontrol";
                    break;
                case 1:
                    pageTitleText.text = "Suara";
                    break;
                case 2:
                    pageTitleText.text = "Grafis";
                    break;
            }
        }

        private void ApplyTabVisual(Image tabBg, bool active)
        {
            if (tabBg == null) return;
            if (tabActiveSprite != null && tabInactiveSprite != null)
            {
                tabBg.sprite = active ? tabActiveSprite : tabInactiveSprite;
            }
            tabBg.color = active ? activeTabColor : inactiveTabColor;

            RectTransform rt = tabBg.rectTransform;
            if (rt != null)
            {
                Vector2 sz = rt.sizeDelta;
                rt.sizeDelta = new Vector2(sz.x, active ? 96f : 80f);
            }
        }

        public void RefreshAllUI()
        {
            _suppressSliderCallbacks = true;

            if (camSensSlider != null) { camSensSlider.minValue = SettingsService.MinCamSens; camSensSlider.maxValue = SettingsService.MaxCamSens; camSensSlider.value = SettingsService.CameraSensitivity; }
            if (mouseSensSlider != null) { mouseSensSlider.minValue = SettingsService.MinMouseSens; mouseSensSlider.maxValue = SettingsService.MaxMouseSens; mouseSensSlider.value = SettingsService.MouseSensitivity; }

            if (masterSlider != null) { masterSlider.minValue = 0f; masterSlider.maxValue = 1f; masterSlider.value = SettingsService.MasterVolume; }
            if (musicSlider != null) { musicSlider.minValue = 0f; musicSlider.maxValue = 1f; musicSlider.value = SettingsService.MusicVolume; }
            if (sfxSlider != null) { sfxSlider.minValue = 0f; sfxSlider.maxValue = 1f; sfxSlider.value = SettingsService.SfxVolume; }

            _suppressSliderCallbacks = false;

            UpdateCamSensDisplay();
            UpdateMouseSensDisplay();
            UpdateInvertYDisplay();
            UpdateVibrationDisplay();

            UpdateMasterDisplay();
            UpdateMusicDisplay();
            UpdateSfxDisplay();

            UpdateQualityDisplay();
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
        private void UpdateCamSensDisplay() { if (camSensValueText != null) camSensValueText.text = $"{SettingsService.CameraSensitivity:0.0}x"; }
        private void UpdateMouseSensDisplay() { if (mouseSensValueText != null) mouseSensValueText.text = $"{SettingsService.MouseSensitivity:0.0}x"; }
        private void UpdateInvertYDisplay() { if (invertYValueText != null) invertYValueText.text = SettingsService.InvertY ? "AKTIF" : "NONAKTIF"; }
        private void UpdateVibrationDisplay() { if (vibrationValueText != null) vibrationValueText.text = SettingsService.ControllerVibration ? "AKTIF" : "NONAKTIF"; }

        private void UpdateMasterDisplay() { if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(SettingsService.MasterVolume * 100f)}%"; }
        private void UpdateMusicDisplay() { if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(SettingsService.MusicVolume * 100f)}%"; }
        private void UpdateSfxDisplay() { if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(SettingsService.SfxVolume * 100f)}%"; }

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
        public void AdjustCamSens(float delta) { SettingsService.SetCameraSensitivity(SettingsService.CameraSensitivity + delta); if (camSensSlider != null) camSensSlider.value = SettingsService.CameraSensitivity; UpdateCamSensDisplay(); }
        public void AdjustMouseSens(float delta) { SettingsService.SetMouseSensitivity(SettingsService.MouseSensitivity + delta); if (mouseSensSlider != null) mouseSensSlider.value = SettingsService.MouseSensitivity; UpdateMouseSensDisplay(); }
        public void ToggleInvertY() { SettingsService.SetInvertY(!SettingsService.InvertY); UpdateInvertYDisplay(); }
        public void ToggleVibration() { SettingsService.SetControllerVibration(!SettingsService.ControllerVibration); UpdateVibrationDisplay(); }

        public void AdjustMasterVolume(float delta) { SettingsService.SetMasterVolume(SettingsService.MasterVolume + delta); if (masterSlider != null) masterSlider.value = SettingsService.MasterVolume; UpdateMasterDisplay(); }
        public void AdjustMusicVolume(float delta) { SettingsService.SetMusicVolume(SettingsService.MusicVolume + delta); if (musicSlider != null) musicSlider.value = SettingsService.MusicVolume; UpdateMusicDisplay(); }
        public void AdjustSfxVolume(float delta) { SettingsService.SetSfxVolume(SettingsService.SfxVolume + delta); if (sfxSlider != null) sfxSlider.value = SettingsService.SfxVolume; UpdateSfxDisplay(); }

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

        private void HandleResetKontrol()
        {
            SettingsService.ResetControlsToDefaults();
            RefreshAllUI();
        }

        private void HandleResetDefaults()
        {
            SettingsService.ResetToDefaults();
            RefreshAllUI();
        }

        public void HandleBack()
        {
            // If currently viewing a read-only Kontrol visual guide, return to Kontrol tab first!
            if (ActiveTab == 0 && CurrentKontrolSubPage != KontrolSubPage.Main)
            {
                SetKontrolSubPage(KontrolSubPage.Main);
                return;
            }

            SettingsService.Save();
            gameObject.SetActive(false);
            OnBackClicked?.Invoke();
        }

        // Navigation
        private List<Image> CurrentRowBackgrounds
        {
            get
            {
                if (ActiveTab == 0) return kontrolRowBackgrounds;
                if (ActiveTab == 1) return generalRowBackgrounds;
                return advancedRowBackgrounds;
            }
        }

        public int TotalRowsInCurrentTab => CurrentRowBackgrounds != null ? CurrentRowBackgrounds.Count : 0;

        public void SetFocusedRow(int index)
        {
            FocusedRowIndex = Mathf.Clamp(index, 0, Mathf.Max(0, TotalRowsInCurrentTab - 1));
            UpdateRowVisuals();
        }

        private void UpdateRowVisuals()
        {
            var rows = CurrentRowBackgrounds;
            if (rows == null) return;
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
            AttachTriggersForList(kontrolRowBackgrounds, 0);
            AttachTriggersForList(generalRowBackgrounds, 1);
            AttachTriggersForList(advancedRowBackgrounds, 2);
        }

        private void AttachTriggersForList(List<Image> list, int tabIdx)
        {
            if (list == null) return;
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
                    if (ActiveTab == tabIdx && (tabIdx != 0 || CurrentKontrolSubPage == KontrolSubPage.Main))
                        SetFocusedRow(rowIdx);
                });
                trigger.triggers.Add(entry);
            }
        }

        private void PollInputs()
        {
            float now = Time.unscaledTime;

            // Back (B / Esc / Backspace) — checked first so guide sub-pages close cleanly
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
                return;
            }

            // Tab Switching (Q / E, LB / RB, or Tab)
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

            if (tabLeft)
            {
                int nextTab = (ActiveTab + 2) % 3;
                SetActiveTab(nextTab);
                return;
            }
            if (tabRight)
            {
                int nextTab = (ActiveTab + 1) % 3;
                SetActiveTab(nextTab);
                return;
            }

            // Read-only guide sub-pages: Confirm / A also returns to Kontrol main
            if (ActiveTab == 0 && CurrentKontrolSubPage != KontrolSubPage.Main)
            {
                bool guideConfirm = PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.KeyboardProfile1) ||
                                    PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.KeyboardProfile2);
                if (!guideConfirm)
                {
                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        if (PlayerActionMapping.IsMenuConfirmPressed(InputSourceType.GamepadDevice, Gamepad.all[i]))
                        {
                            guideConfirm = true;
                            break;
                        }
                    }
                }
                if (guideConfirm)
                {
                    SetKontrolSubPage(KontrolSubPage.Main);
                }
                return;
            }

            // Vertical Navigation (Up / Down)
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

            // Horizontal Adjustment (Left / Right)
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

            // Confirm (A / Enter / Space)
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
        }

        private void HandleHorizontalStep(int dir)
        {
            if (ActiveTab == 0) // Kontrol
            {
                switch (FocusedRowIndex)
                {
                    case 0: AdjustCamSens(dir * 0.10f); break;
                    case 1: AdjustMouseSens(dir * 0.10f); break;
                    case 2: ToggleInvertY(); break;
                    case 3: ToggleVibration(); break;
                }
            }
            else if (ActiveTab == 1) // Suara
            {
                switch (FocusedRowIndex)
                {
                    case 0: AdjustMasterVolume(dir * 0.05f); break;
                    case 1: AdjustMusicVolume(dir * 0.05f); break;
                    case 2: AdjustSfxVolume(dir * 0.05f); break;
                }
            }
            else // Tab 2: Grafis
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
                    case 10: AdjustQuality(dir); break;
                }
            }
        }

        private void HandleConfirm()
        {
            if (ActiveTab == 0) // Kontrol
            {
                switch (FocusedRowIndex)
                {
                    case 2: ToggleInvertY(); break;
                    case 3: ToggleVibration(); break;
                    case 4: SetKontrolSubPage(KontrolSubPage.GamepadGuide); break;
                    case 5: SetKontrolSubPage(KontrolSubPage.KeyboardGuide); break;
                    case 6: HandleResetKontrol(); break;
                    case 7: HandleBack(); break;
                }
            }
            else if (ActiveTab == 1) // Suara
            {
                if (FocusedRowIndex == 3) HandleBack();
            }
            else // Tab 2: Grafis
            {
                switch (FocusedRowIndex)
                {
                    case 2: ToggleVsync(); break;
                    case 7: ToggleBloom(); break;
                    case 8: ToggleSSAO(); break;
                    case 10: AdjustQuality(1); break;
                    case 11: HandleResetDefaults(); break;
                    case 12: HandleBack(); break;
                }
            }
        }
    }
}
