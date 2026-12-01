using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PolyAndOlly.Core
{
    /// <summary>
    /// Centralized runtime service managing user preferences and configuration.
    /// Manages Master/Music/SFX Volume, Fullscreen & Display Modes, Camera Sensitivity,
    /// and Comprehensive Advanced Graphics Settings (Resolution, V-Sync, Anti-Aliasing FXAA/SMAA/TAA,
    /// Hardware MSAA 2x/4x/8x, Render Scale, Shadow Quality, Bloom, SSAO, FPS Limit, and Quality Presets).
    /// Persists settings reliably via PlayerPrefs and applies them across Unity runtime subsystems.
    /// </summary>
    public static class SettingsService
    {
        // ----------------------------------------------------
        // PlayerPrefs Keys
        // ----------------------------------------------------
        public const string KeyMasterVol = "SETTINGS_MASTER_VOL";
        public const string KeyMusicVol = "SETTINGS_MUSIC_VOL";
        public const string KeySfxVol = "SETTINGS_SFX_VOL";
        public const string KeyQuality = "SETTINGS_QUALITY";
        public const string KeyFullscreen = "SETTINGS_FULLSCREEN";
        public const string KeyCamSens = "SETTINGS_CAM_SENS";
        public const string KeyMouseSens = "SETTINGS_MOUSE_SENS";
        public const string KeyInvertY = "SETTINGS_INVERT_Y";
        public const string KeyVibration = "SETTINGS_VIBRATION";
        public const string KeyScreenShake = "SETTINGS_SCREEN_SHAKE";
        public const string KeyReduceFlashing = "SETTINGS_REDUCE_FLASH";
        public const float DefaultScreenShakeStrength = 1.0f;
        public const bool DefaultReduceFlashing = false;

        // Advanced Graphics Keys
        public const string KeyResolutionIndex = "SETTINGS_RES_INDEX";
        public const string KeyDisplayMode = "SETTINGS_DISPLAY_MODE";
        public const string KeyVsync = "SETTINGS_VSYNC";
        public const string KeyAntiAliasing = "SETTINGS_AA_MODE";
        public const string KeyMsaa = "SETTINGS_MSAA";
        public const string KeyRenderScale = "SETTINGS_RENDER_SCALE";
        public const string KeyShadowQuality = "SETTINGS_SHADOW_QUAL";
        public const string KeyBloom = "SETTINGS_BLOOM";
        public const string KeySSAO = "SETTINGS_SSAO";
        public const string KeyFpsLimit = "SETTINGS_FPS_LIMIT";

        // ----------------------------------------------------
        // Audio & Camera Defaults
        // ----------------------------------------------------
        public const float DefaultMasterVol = 0.80f;
        public const float DefaultMusicVol = 0.75f;
        public const float DefaultSfxVol = 0.85f;
        public const float DefaultCamSens = 1.00f;
        public const float MinCamSens = 0.50f;
        public const float MaxCamSens = 3.00f;
        public const float DefaultMouseSens = 1.00f;
        public const float MinMouseSens = 0.50f;
        public const float MaxMouseSens = 2.00f;
        public const bool DefaultInvertY = false;
        public const bool DefaultVibration = true;

        // ----------------------------------------------------
        // Presets & Options Definitions
        // ----------------------------------------------------
        public const int QualityPresetLow = 0;
        public const int QualityPresetMedium = 1;
        public const int QualityPresetHigh = 2;
        public const int QualityPresetUltra = 3;
        public const int QualityPresetCustom = 4;
        public static readonly string[] QualityPresetNames = { "RENDAH", "SEDANG", "TINGGI", "ULTRA", "KUSTOM" };

        public static readonly string[] DisplayModeNames = { "LAYAR PENUH", "BORDERLESS", "JENDELA" };
        public static readonly FullScreenMode[] DisplayModes = {
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.FullScreenWindow,
            FullScreenMode.Windowed
        };

        public static readonly string[] AntiAliasingNames = { "NONAKTIF", "FXAA (CEPAT)", "SMAA (TINGGI)", "TAA (HALUS)" };
        public static readonly AntialiasingMode[] AntiAliasingModes = {
            AntialiasingMode.None,
            AntialiasingMode.FastApproximateAntialiasing,
            AntialiasingMode.SubpixelMorphologicalAntiAliasing,
            AntialiasingMode.TemporalAntiAliasing
        };

        public static readonly string[] MsaaNames = { "NONAKTIF (1x)", "2x MSAA", "4x MSAA", "8x MSAA" };
        public static readonly int[] MsaaSampleCounts = { 1, 2, 4, 8 };

        public static readonly string[] RenderScaleNames = { "80% (PERFORMA)", "100% (STANDAR)", "120% (SUPER)", "140% (ULTRA)" };
        public static readonly float[] RenderScaleValues = { 0.80f, 1.00f, 1.20f, 1.40f };

        public static readonly string[] ShadowQualityNames = { "RENDAH (25m)", "SEDANG (50m)", "TINGGI (80m)", "ULTRA (120m)" };
        public static readonly float[] ShadowDistances = { 25f, 50f, 80f, 120f };
        public static readonly int[] ShadowCascades = { 1, 2, 4, 4 };

        public static readonly string[] FpsLimitNames = { "60 FPS", "120 FPS", "144 FPS", "UNLIMITED" };
        public static readonly int[] FpsLimitValues = { 60, 120, 144, -1 };

        public struct ResolutionItem
        {
            public int width;
            public int height;
            public string name;
            public ResolutionItem(int w, int h, string n) { width = w; height = h; name = n; }
        }

        public static readonly List<ResolutionItem> AvailableResolutions = new List<ResolutionItem>();

        // ----------------------------------------------------
        // Runtime State
        // ----------------------------------------------------
        private static bool _isInitialized = false;
        public static bool ExternalMasterMixerActive { get; set; } = false;

        private static float _masterVolume = DefaultMasterVol;
        private static float _musicVolume = DefaultMusicVol;
        private static float _sfxVolume = DefaultSfxVol;
        private static int _qualityLevel = QualityPresetHigh;
        private static bool _isFullscreen = true;
        private static float _cameraSensitivity = DefaultCamSens;
        private static float _mouseSensitivity = DefaultMouseSens;
        private static bool _invertY = DefaultInvertY;
        private static bool _controllerVibration = DefaultVibration;
        private static float _screenShakeStrength = DefaultScreenShakeStrength;
        private static bool _reduceFlashing = DefaultReduceFlashing;

        private static int _resolutionIndex = 0;
        private static int _displayModeIndex = 0;
        private static bool _vsync = true;
        private static int _aaModeIndex = 2; // Default: SMAA
        private static int _msaaIndex = 1;   // Default: 2x MSAA (optimal for split-screen SMAA)
        private static int _renderScaleIndex = 1; // Default: 100%
        private static int _shadowQualityIndex = 2; // Default: High
        private static bool _bloomEnabled = true;
        private static bool _ssaoEnabled = true;
        private static int _fpsLimitIndex = 3; // Default: Unlimited

        // ----------------------------------------------------
        // Getters
        // ----------------------------------------------------
        public static float MasterVolume => _masterVolume;
        public static float MusicVolume => _musicVolume;
        public static float SfxVolume => _sfxVolume;
        public static int QualityLevel => _qualityLevel;
        public static bool IsFullscreen => _isFullscreen;
        public static float CameraSensitivity => _cameraSensitivity;
        public static float MouseSensitivity => _mouseSensitivity;
        public static bool InvertY => _invertY;
        public static bool ControllerVibration => _controllerVibration;
        public static float ScreenShakeStrength => _screenShakeStrength;
        public static bool ReduceFlashing => _reduceFlashing;

        public static int ResolutionIndex => _resolutionIndex;
        public static int DisplayModeIndex => _displayModeIndex;
        public static bool Vsync => _vsync;
        public static int AntiAliasingIndex => _aaModeIndex;
        public static int MsaaIndex => _msaaIndex;
        public static int RenderScaleIndex => _renderScaleIndex;
        public static int ShadowQualityIndex => _shadowQualityIndex;
        public static bool BloomEnabled => _bloomEnabled;
        public static bool SSAOEnabled => _ssaoEnabled;
        public static int FpsLimitIndex => _fpsLimitIndex;

        // ----------------------------------------------------
        // Events
        // ----------------------------------------------------
        public static event Action<float> OnMasterVolumeChanged;
        public static event Action<float> OnMusicVolumeChanged;
        public static event Action<float> OnSfxVolumeChanged;
        public static event Action<int> OnQualityLevelChanged;
        public static event Action<bool> OnFullscreenChanged;
        public static event Action<float> OnCameraSensitivityChanged;
        public static event Action<float> OnMouseSensitivityChanged;
        public static event Action<bool> OnInvertYChanged;
        public static event Action<bool> OnVibrationChanged;
        public static event Action<float> OnScreenShakeStrengthChanged;
        public static event Action<bool> OnReduceFlashingChanged;

        public static event Action<int> OnResolutionChanged;
        public static event Action<int> OnDisplayModeChanged;
        public static event Action<bool> OnVsyncChanged;
        public static event Action<int> OnAntiAliasingChanged;
        public static event Action<int> OnMsaaChanged;
        public static event Action<int> OnRenderScaleChanged;
        public static event Action<int> OnShadowQualityChanged;
        public static event Action<bool> OnBloomChanged;
        public static event Action<bool> OnSSAOChanged;
        public static event Action<int> OnFpsLimitChanged;

        // ----------------------------------------------------
        // Initialization
        // ----------------------------------------------------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Initialize()
        {
            if (_isInitialized) return;

            InitResolutions();

            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMasterVol, DefaultMasterVol));
            _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVol, DefaultMusicVol));
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, DefaultSfxVol));

            _qualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, QualityPresetHigh), 0, QualityPresetNames.Length - 1);

            int defaultFsInt = Screen.fullScreen ? 1 : 0;
            _isFullscreen = PlayerPrefs.GetInt(KeyFullscreen, defaultFsInt) == 1;

            _cameraSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeyCamSens, DefaultCamSens), MinCamSens, MaxCamSens);
            _mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeyMouseSens, DefaultMouseSens), MinMouseSens, MaxMouseSens);
            _invertY = PlayerPrefs.GetInt(KeyInvertY, DefaultInvertY ? 1 : 0) == 1;
            _controllerVibration = PlayerPrefs.GetInt(KeyVibration, DefaultVibration ? 1 : 0) == 1;
            _screenShakeStrength = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyScreenShake, DefaultScreenShakeStrength));
            _reduceFlashing = PlayerPrefs.GetInt(KeyReduceFlashing, DefaultReduceFlashing ? 1 : 0) == 1;

            // Load Advanced Graphics
            _resolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyResolutionIndex, GetDefaultResolutionIndex()), 0, Mathf.Max(0, AvailableResolutions.Count - 1));
            _displayModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyDisplayMode, _isFullscreen ? 0 : 2), 0, DisplayModeNames.Length - 1);
            _vsync = PlayerPrefs.GetInt(KeyVsync, 1) == 1;
            _aaModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyAntiAliasing, 2), 0, AntiAliasingNames.Length - 1); // Default: SMAA
            _msaaIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyMsaa, 1), 0, MsaaNames.Length - 1); // Default: 2x MSAA
            _renderScaleIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyRenderScale, 1), 0, RenderScaleNames.Length - 1); // Default: 100%
            _shadowQualityIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyShadowQuality, 2), 0, ShadowQualityNames.Length - 1); // Default: High
            _bloomEnabled = PlayerPrefs.GetInt(KeyBloom, 1) == 1;
            _ssaoEnabled = PlayerPrefs.GetInt(KeySSAO, 1) == 1;
            _fpsLimitIndex = Mathf.Clamp(PlayerPrefs.GetInt(KeyFpsLimit, 3), 0, FpsLimitNames.Length - 1); // Default: Unlimited

            _isInitialized = true;

            ApplyAllSettings();
        }

        private static void InitResolutions()
        {
            AvailableResolutions.Clear();

            // Populate standard 16:9 & common resolutions
            var standard = new (int w, int h, string name)[]
            {
                (1280, 720, "1280 x 720 (HD)"),
                (1600, 900, "1600 x 900"),
                (1920, 1080, "1920 x 1080 (FHD)"),
                (2560, 1440, "2560 x 1440 (2K)"),
                (3840, 2160, "3840 x 2160 (4K)")
            };

            foreach (var s in standard)
            {
                AvailableResolutions.Add(new ResolutionItem(s.w, s.h, s.name));
            }

            // Include native monitor resolution if not present
            int curW = Screen.currentResolution.width;
            int curH = Screen.currentResolution.height;
            if (curW > 0 && curH > 0 && !AvailableResolutions.Exists(r => r.width == curW && r.height == curH))
            {
                AvailableResolutions.Add(new ResolutionItem(curW, curH, $"{curW} x {curH} (ASLI)"));
                AvailableResolutions.Sort((a, b) => (a.width * a.height).CompareTo(b.width * b.height));
            }
        }

        private static int GetDefaultResolutionIndex()
        {
            int curW = Screen.width;
            int curH = Screen.height;
            for (int i = 0; i < AvailableResolutions.Count; i++)
            {
                if (AvailableResolutions[i].width == curW && AvailableResolutions[i].height == curH)
                    return i;
            }
            // Fallback to 1920x1080 if available
            for (int i = 0; i < AvailableResolutions.Count; i++)
            {
                if (AvailableResolutions[i].width == 1920 && AvailableResolutions[i].height == 1080)
                    return i;
            }
            return Mathf.Min(2, Mathf.Max(0, AvailableResolutions.Count - 1));
        }

        // ----------------------------------------------------
        // Audio & Gameplay Setters
        // ----------------------------------------------------
        public static void SetMasterVolume(float value)
        {
            _masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyMasterVol, _masterVolume);
            AudioListener.volume = ExternalMasterMixerActive ? 1f : _masterVolume;
            OnMasterVolumeChanged?.Invoke(_masterVolume);
        }

        public static void SetMusicVolume(float value)
        {
            _musicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyMusicVol, _musicVolume);
            OnMusicVolumeChanged?.Invoke(_musicVolume);
        }

        public static void SetSfxVolume(float value)
        {
            _sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeySfxVol, _sfxVolume);
            OnSfxVolumeChanged?.Invoke(_sfxVolume);
        }

        public static void SetCameraSensitivity(float value)
        {
            _cameraSensitivity = Mathf.Clamp(value, MinCamSens, MaxCamSens);
            PlayerPrefs.SetFloat(KeyCamSens, _cameraSensitivity);
            OnCameraSensitivityChanged?.Invoke(_cameraSensitivity);
        }

        public static void SetMouseSensitivity(float value)
        {
            _mouseSensitivity = Mathf.Clamp(value, MinMouseSens, MaxMouseSens);
            PlayerPrefs.SetFloat(KeyMouseSens, _mouseSensitivity);
            OnMouseSensitivityChanged?.Invoke(_mouseSensitivity);
        }

        public static void SetInvertY(bool value)
        {
            _invertY = value;
            PlayerPrefs.SetInt(KeyInvertY, _invertY ? 1 : 0);
            OnInvertYChanged?.Invoke(_invertY);
        }

        public static void SetControllerVibration(bool value)
        {
            _controllerVibration = value;
            PlayerPrefs.SetInt(KeyVibration, _controllerVibration ? 1 : 0);
            OnVibrationChanged?.Invoke(_controllerVibration);
        }

        public static void SetScreenShakeStrength(float value)
        {
            _screenShakeStrength = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyScreenShake, _screenShakeStrength);
            OnScreenShakeStrengthChanged?.Invoke(_screenShakeStrength);
        }

        public static void SetReduceFlashing(bool value)
        {
            _reduceFlashing = value;
            PlayerPrefs.SetInt(KeyReduceFlashing, _reduceFlashing ? 1 : 0);
            OnReduceFlashingChanged?.Invoke(_reduceFlashing);
        }

        public static void ResetControlsToDefaults()
        {
            SetCameraSensitivity(DefaultCamSens);
            SetMouseSensitivity(DefaultMouseSens);
            SetInvertY(DefaultInvertY);
            SetControllerVibration(DefaultVibration);
            SetScreenShakeStrength(DefaultScreenShakeStrength);
            SetReduceFlashing(DefaultReduceFlashing);
            SetScreenShakeStrength(DefaultScreenShakeStrength);
            SetReduceFlashing(DefaultReduceFlashing);
            Save();
        }

        // ----------------------------------------------------
        // Preset Handling
        // ----------------------------------------------------
        public static void SetQualityLevel(int value) => SetQualityPreset(value);

        public static void SetQualityPreset(int presetIndex)
        {
            _qualityLevel = Mathf.Clamp(presetIndex, 0, QualityPresetNames.Length - 1);
            PlayerPrefs.SetInt(KeyQuality, _qualityLevel);

            if (_qualityLevel != QualityPresetCustom)
            {
                ApplyPresetValues(_qualityLevel);
            }

            ApplyAllSettings();
            OnQualityLevelChanged?.Invoke(_qualityLevel);
        }

        private static void ApplyPresetValues(int preset)
        {
            switch (preset)
            {
                case QualityPresetLow:
                    _aaModeIndex = 1; // FXAA
                    _msaaIndex = 0;   // Off
                    _renderScaleIndex = 0; // 80%
                    _shadowQualityIndex = 0; // Low (25m)
                    _bloomEnabled = false;
                    _ssaoEnabled = false;
                    _vsync = false;
                    break;

                case QualityPresetMedium:
                    _aaModeIndex = 2; // SMAA
                    _msaaIndex = 1;   // 2x MSAA
                    _renderScaleIndex = 1; // 100%
                    _shadowQualityIndex = 1; // Medium (50m)
                    _bloomEnabled = true;
                    _ssaoEnabled = false;
                    _vsync = true;
                    break;

                case QualityPresetHigh:
                    _aaModeIndex = 2; // SMAA High
                    _msaaIndex = 1;   // 2x MSAA
                    _renderScaleIndex = 1; // 100%
                    _shadowQualityIndex = 2; // High (80m)
                    _bloomEnabled = true;
                    _ssaoEnabled = true;
                    _vsync = true;
                    break;

                case QualityPresetUltra:
                    _aaModeIndex = 2; // SMAA High (bebas konflik jitter TAA+MSAA)
                    _msaaIndex = 3;   // 8x MSAA
                    _renderScaleIndex = 2; // 120% Supersampling
                    _shadowQualityIndex = 3; // Ultra (120m)
                    _bloomEnabled = true;
                    _ssaoEnabled = true;
                    _vsync = true;
                    break;
            }

            SaveAdvancedPrefs();
        }

        private static void MarkPresetCustom()
        {
            if (_qualityLevel != QualityPresetCustom)
            {
                _qualityLevel = QualityPresetCustom;
                PlayerPrefs.SetInt(KeyQuality, _qualityLevel);
                OnQualityLevelChanged?.Invoke(_qualityLevel);
            }
        }

        private static void SaveAdvancedPrefs()
        {
            PlayerPrefs.SetInt(KeyAntiAliasing, _aaModeIndex);
            PlayerPrefs.SetInt(KeyMsaa, _msaaIndex);
            PlayerPrefs.SetInt(KeyRenderScale, _renderScaleIndex);
            PlayerPrefs.SetInt(KeyShadowQuality, _shadowQualityIndex);
            PlayerPrefs.SetInt(KeyBloom, _bloomEnabled ? 1 : 0);
            PlayerPrefs.SetInt(KeySSAO, _ssaoEnabled ? 1 : 0);
            PlayerPrefs.SetInt(KeyVsync, _vsync ? 1 : 0);
            PlayerPrefs.SetInt(KeyResolutionIndex, _resolutionIndex);
            PlayerPrefs.SetInt(KeyDisplayMode, _displayModeIndex);
            PlayerPrefs.SetInt(KeyFpsLimit, _fpsLimitIndex);
        }

        // ----------------------------------------------------
        // Advanced Graphics Setters
        // ----------------------------------------------------
        public static void SetResolutionIndex(int index)
        {
            if (AvailableResolutions.Count == 0) InitResolutions();
            _resolutionIndex = Mathf.Clamp(index, 0, AvailableResolutions.Count - 1);
            PlayerPrefs.SetInt(KeyResolutionIndex, _resolutionIndex);
            ApplyResolution();
            OnResolutionChanged?.Invoke(_resolutionIndex);
        }

        public static void SetDisplayMode(int modeIndex)
        {
            _displayModeIndex = Mathf.Clamp(modeIndex, 0, DisplayModeNames.Length - 1);
            PlayerPrefs.SetInt(KeyDisplayMode, _displayModeIndex);
            _isFullscreen = (_displayModeIndex == 0 || _displayModeIndex == 1);
            PlayerPrefs.SetInt(KeyFullscreen, _isFullscreen ? 1 : 0);
            ApplyResolution();
            OnDisplayModeChanged?.Invoke(_displayModeIndex);
            OnFullscreenChanged?.Invoke(_isFullscreen);
        }

        public static void SetFullscreen(bool value)
        {
            SetDisplayMode(value ? 0 : 2);
        }

        public static void SetVsync(bool value)
        {
            _vsync = value;
            PlayerPrefs.SetInt(KeyVsync, _vsync ? 1 : 0);
            QualitySettings.vSyncCount = _vsync ? 1 : 0;
            MarkPresetCustom();
            OnVsyncChanged?.Invoke(_vsync);
        }

        public static void SetAntiAliasingMode(int aaIndex)
        {
            _aaModeIndex = Mathf.Clamp(aaIndex, 0, AntiAliasingNames.Length - 1);
            PlayerPrefs.SetInt(KeyAntiAliasing, _aaModeIndex);
            ApplyAllCameraSettings();
            MarkPresetCustom();
            OnAntiAliasingChanged?.Invoke(_aaModeIndex);
        }

        public static void SetMsaaIndex(int msaaIndex)
        {
            _msaaIndex = Mathf.Clamp(msaaIndex, 0, MsaaNames.Length - 1);
            PlayerPrefs.SetInt(KeyMsaa, _msaaIndex);
            ApplyMsaaSetting();
            ApplyAllCameraSettings();
            MarkPresetCustom();
            OnMsaaChanged?.Invoke(_msaaIndex);
        }

        public static void SetRenderScaleIndex(int scaleIndex)
        {
            _renderScaleIndex = Mathf.Clamp(scaleIndex, 0, RenderScaleNames.Length - 1);
            PlayerPrefs.SetInt(KeyRenderScale, _renderScaleIndex);
            ApplyRenderScaleSetting();
            MarkPresetCustom();
            OnRenderScaleChanged?.Invoke(_renderScaleIndex);
        }

        public static void SetShadowQualityIndex(int shadowIndex)
        {
            _shadowQualityIndex = Mathf.Clamp(shadowIndex, 0, ShadowQualityNames.Length - 1);
            PlayerPrefs.SetInt(KeyShadowQuality, _shadowQualityIndex);
            ApplyShadowSetting();
            MarkPresetCustom();
            OnShadowQualityChanged?.Invoke(_shadowQualityIndex);
        }

        public static void SetBloomEnabled(bool enabled)
        {
            _bloomEnabled = enabled;
            PlayerPrefs.SetInt(KeyBloom, _bloomEnabled ? 1 : 0);
            ApplyPostProcessSetting();
            MarkPresetCustom();
            OnBloomChanged?.Invoke(_bloomEnabled);
        }

        public static void SetSSAOEnabled(bool enabled)
        {
            _ssaoEnabled = enabled;
            PlayerPrefs.SetInt(KeySSAO, _ssaoEnabled ? 1 : 0);
            ApplySSAOSetting();
            MarkPresetCustom();
            OnSSAOChanged?.Invoke(_ssaoEnabled);
        }

        public static void SetFpsLimitIndex(int fpsIndex)
        {
            _fpsLimitIndex = Mathf.Clamp(fpsIndex, 0, FpsLimitNames.Length - 1);
            PlayerPrefs.SetInt(KeyFpsLimit, _fpsLimitIndex);
            Application.targetFrameRate = FpsLimitValues[_fpsLimitIndex];
            OnFpsLimitChanged?.Invoke(_fpsLimitIndex);
        }

        // ----------------------------------------------------
        // Subsystem Applications
        // ----------------------------------------------------
        public static void ApplyAllSettings()
        {
            AudioListener.volume = ExternalMasterMixerActive ? 1f : _masterVolume;
            QualitySettings.vSyncCount = _vsync ? 1 : 0;
            Application.targetFrameRate = FpsLimitValues[_fpsLimitIndex];

            ApplyResolution();
            ApplyMsaaSetting();
            ApplyRenderScaleSetting();
            ApplyShadowSetting();
            ApplyPostProcessSetting();
            ApplySSAOSetting();
            ApplyAllCameraSettings();
        }

        private static void ApplyResolution()
        {
            if (AvailableResolutions.Count == 0) InitResolutions();
            var res = AvailableResolutions[Mathf.Clamp(_resolutionIndex, 0, AvailableResolutions.Count - 1)];
            var mode = DisplayModes[Mathf.Clamp(_displayModeIndex, 0, DisplayModes.Length - 1)];
            Screen.SetResolution(res.width, res.height, mode);
        }

        private static void ApplyMsaaSetting()
        {
            int msaaCount = MsaaSampleCounts[Mathf.Clamp(_msaaIndex, 0, MsaaSampleCounts.Length - 1)];
            QualitySettings.antiAliasing = msaaCount;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.msaaSampleCount = msaaCount;
            }
        }

        private static void ApplyRenderScaleSetting()
        {
            float scale = RenderScaleValues[Mathf.Clamp(_renderScaleIndex, 0, RenderScaleValues.Length - 1)];
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = scale;
            }
        }

        private static void ApplyShadowSetting()
        {
            int idx = Mathf.Clamp(_shadowQualityIndex, 0, ShadowQualityNames.Length - 1);
            float dist = ShadowDistances[idx];
            int cascades = ShadowCascades[idx];

            QualitySettings.shadowDistance = dist;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.shadowDistance = dist;
                urp.shadowCascadeCount = cascades;
            }
        }

        private static void ApplyPostProcessSetting()
        {
            var volumes = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var vol in volumes)
            {
                if (vol != null && vol.sharedProfile != null)
                {
                    if (vol.sharedProfile.TryGet<Bloom>(out var bloom))
                    {
                        bloom.active = _bloomEnabled;
                    }
                }
            }
        }

        private static void ApplySSAOSetting()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;

            // In URP, ScriptableRenderer holds features
            var renderer = urp.scriptableRenderer;
            if (renderer == null) return;

            var fi = typeof(ScriptableRenderer).GetField("m_RendererFeatures", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fi != null)
            {
                var list = fi.GetValue(renderer) as System.Collections.IList;
                if (list != null)
                {
                    foreach (var feat in list)
                    {
                        if (feat != null && feat.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))
                        {
                            var activeProp = feat.GetType().GetProperty("isActive");
                            if (activeProp != null && activeProp.CanWrite)
                            {
                                activeProp.SetValue(feat, _ssaoEnabled);
                            }
                            else
                            {
                                var mActiveField = feat.GetType().GetField("m_Active", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                                if (mActiveField != null) mActiveField.SetValue(feat, _ssaoEnabled);
                            }
                        }
                    }
                }
            }
        }

        public static void ApplyAllCameraSettings()
        {
            var cameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var cam in cameras)
            {
                ApplyCameraSettings(cam);
            }
        }

        public static void ApplyCameraSettings(Camera cam)
        {
            if (cam == null) return;

            cam.allowMSAA = (_msaaIndex > 0);
            cam.allowHDR = true;

            var uac = cam.GetComponent<UniversalAdditionalCameraData>();
            if (uac == null)
            {
                uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }

            uac.renderPostProcessing = true;
            AntialiasingMode requestedAA = AntiAliasingModes[Mathf.Clamp(_aaModeIndex, 0, AntiAliasingModes.Length - 1)];
            var activeUrp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool msaaActive = (_msaaIndex > 0) || (activeUrp != null && activeUrp.msaaSampleCount > 1);
            // URP melarang TAA bersamaan dengan MSAA karena memicu jitter layar tanpa resolve pass; dialihkan otomatis ke SMAA.
            if (msaaActive && requestedAA == AntialiasingMode.TemporalAntiAliasing)
            {
                requestedAA = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            }
            uac.antialiasing = requestedAA;
            uac.antialiasingQuality = AntialiasingQuality.High;

            if (uac.antialiasing == AntialiasingMode.TemporalAntiAliasing)
            {
#if UNITY_EDITOR
                var so = new UnityEditor.SerializedObject(uac);
                var taaProp = so.FindProperty("m_TaaSettings");
                if (taaProp != null)
                {
                    var q = taaProp.FindPropertyRelative("m_Quality");
                    if (q != null) q.intValue = 2; // High
                    var frameInf = taaProp.FindPropertyRelative("m_FrameInfluence");
                    if (frameInf != null) frameInf.floatValue = 0.88f;
                    var cas = taaProp.FindPropertyRelative("m_ContrastAdaptiveSharpening");
                    if (cas != null) cas.floatValue = 0.05f; // Gentle sharpening to avoid jagged edges
                }
                so.ApplyModifiedProperties();
#endif
            }
        }

        public static void ResetToDefaults()
        {
            SetMasterVolume(DefaultMasterVol);
            SetMusicVolume(DefaultMusicVol);
            SetSfxVolume(DefaultSfxVol);
            SetCameraSensitivity(DefaultCamSens);
            SetMouseSensitivity(DefaultMouseSens);
            SetInvertY(DefaultInvertY);
            SetControllerVibration(DefaultVibration);
            SetScreenShakeStrength(DefaultScreenShakeStrength);
            SetReduceFlashing(DefaultReduceFlashing);

            SetQualityPreset(QualityPresetHigh);

            _displayModeIndex = 0; // Exclusive Fullscreen
            _isFullscreen = true;
            _resolutionIndex = GetDefaultResolutionIndex();
            _fpsLimitIndex = 3; // Unlimited

            Save();
            ApplyAllSettings();
        }

        public static void Save()
        {
            SaveAdvancedPrefs();
            PlayerPrefs.SetFloat(KeyMasterVol, _masterVolume);
            PlayerPrefs.SetFloat(KeyMusicVol, _musicVolume);
            PlayerPrefs.SetFloat(KeySfxVol, _sfxVolume);
            PlayerPrefs.SetFloat(KeyCamSens, _cameraSensitivity);
            PlayerPrefs.SetFloat(KeyMouseSens, _mouseSensitivity);
            PlayerPrefs.SetInt(KeyInvertY, _invertY ? 1 : 0);
            PlayerPrefs.SetInt(KeyVibration, _controllerVibration ? 1 : 0);
            PlayerPrefs.SetFloat(KeyScreenShake, _screenShakeStrength);
            PlayerPrefs.SetInt(KeyReduceFlashing, _reduceFlashing ? 1 : 0);
            PlayerPrefs.SetInt(KeyQuality, _qualityLevel);
            PlayerPrefs.SetInt(KeyFullscreen, _isFullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
