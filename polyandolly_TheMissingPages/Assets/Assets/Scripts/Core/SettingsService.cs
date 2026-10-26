using System;
using UnityEngine;

namespace PolyAndOlly.Core
{
    /// <summary>
    /// Centralized runtime service managing user preferences and configuration.
    /// Manages Master Volume, Music Volume, SFX Volume, Graphic Quality, Fullscreen, and Camera Sensitivity.
    /// Persists settings reliably via PlayerPrefs and applies them across Unity runtime subsystems.
    /// </summary>
    public static class SettingsService
    {
        public const string KeyMasterVol = "SETTINGS_MASTER_VOL";
        public const string KeyMusicVol = "SETTINGS_MUSIC_VOL";
        public const string KeySfxVol = "SETTINGS_SFX_VOL";
        public const string KeyQuality = "SETTINGS_QUALITY";
        public const string KeyFullscreen = "SETTINGS_FULLSCREEN";
        public const string KeyCamSens = "SETTINGS_CAM_SENS";

        public const float DefaultMasterVol = 0.80f;
        public const float DefaultMusicVol = 0.75f;
        public const float DefaultSfxVol = 0.85f;
        public const float DefaultCamSens = 1.00f;
        public const float MinCamSens = 0.50f;
        public const float MaxCamSens = 3.00f;

        public const int QualityPresetLow = 0;
        public const int QualityPresetMedium = 1;
        public const int QualityPresetHigh = 2;
        public static readonly string[] QualityPresetNames = { "LOW", "MEDIUM", "HIGH" };

        private static bool _isInitialized = false;

        private static float _masterVolume = DefaultMasterVol;
        private static float _musicVolume = DefaultMusicVol;
        private static float _sfxVolume = DefaultSfxVol;
        private static int _qualityLevel = 0;
        private static bool _isFullscreen = true;
        private static float _cameraSensitivity = DefaultCamSens;

        public static float MasterVolume => _masterVolume;
        public static float MusicVolume => _musicVolume;
        public static float SfxVolume => _sfxVolume;
        public static int QualityLevel => _qualityLevel;
        public static bool IsFullscreen => _isFullscreen;
        public static float CameraSensitivity => _cameraSensitivity;

        public static event Action<float> OnMasterVolumeChanged;
        public static event Action<float> OnMusicVolumeChanged;
        public static event Action<float> OnSfxVolumeChanged;
        public static event Action<int> OnQualityLevelChanged;
        public static event Action<bool> OnFullscreenChanged;
        public static event Action<float> OnCameraSensitivityChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Initialize()
        {
            if (_isInitialized) return;

            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMasterVol, DefaultMasterVol));
            _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVol, DefaultMusicVol));
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, DefaultSfxVol));

            _qualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, QualityPresetHigh), 0, QualityPresetNames.Length - 1);

            int defaultFsInt = Screen.fullScreen ? 1 : 0;
            _isFullscreen = PlayerPrefs.GetInt(KeyFullscreen, defaultFsInt) == 1;

            _cameraSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeyCamSens, DefaultCamSens), MinCamSens, MaxCamSens);

            _isInitialized = true;

            ApplyAllSettings();
        }

        public static void SetMasterVolume(float value)
        {
            _masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(KeyMasterVol, _masterVolume);
            AudioListener.volume = _masterVolume;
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

        public static void SetQualityLevel(int value)
        {
            SetQualityPreset(value);
        }

        public static void SetQualityPreset(int presetIndex)
        {
            _qualityLevel = Mathf.Clamp(presetIndex, 0, QualityPresetNames.Length - 1);
            PlayerPrefs.SetInt(KeyQuality, _qualityLevel);
            ApplyQualityPreset(_qualityLevel);
            OnQualityLevelChanged?.Invoke(_qualityLevel);
        }

        private static void ApplyQualityPreset(int preset)
        {
            int targetQualityIndex = (preset == QualityPresetLow) ? 0 : Mathf.Min(1, Mathf.Max(0, QualitySettings.names.Length - 1));
            QualitySettings.SetQualityLevel(targetQualityIndex, true);

            switch (preset)
            {
                case QualityPresetLow:
                    QualitySettings.shadowDistance = 25f;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.lodBias = 0.8f;
                    QualitySettings.vSyncCount = 0;
                    break;
                case QualityPresetMedium:
                    QualitySettings.shadowDistance = 50f;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.lodBias = 1.2f;
                    QualitySettings.vSyncCount = 1;
                    break;
                case QualityPresetHigh:
                default:
                    QualitySettings.shadowDistance = 80f;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.lodBias = 2.0f;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.vSyncCount = 1;
                    break;
            }
        }

        public static void SetFullscreen(bool value)
        {
            _isFullscreen = value;
            PlayerPrefs.SetInt(KeyFullscreen, _isFullscreen ? 1 : 0);
            Screen.fullScreen = _isFullscreen;
            OnFullscreenChanged?.Invoke(_isFullscreen);
        }

        public static void SetCameraSensitivity(float value)
        {
            _cameraSensitivity = Mathf.Clamp(value, MinCamSens, MaxCamSens);
            PlayerPrefs.SetFloat(KeyCamSens, _cameraSensitivity);
            OnCameraSensitivityChanged?.Invoke(_cameraSensitivity);
        }

        public static void ResetToDefaults()
        {
            SetMasterVolume(DefaultMasterVol);
            SetMusicVolume(DefaultMusicVol);
            SetSfxVolume(DefaultSfxVol);

            SetQualityPreset(QualityPresetHigh);

            SetFullscreen(true);
            SetCameraSensitivity(DefaultCamSens);

            Save();
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }

        public static void ApplyAllSettings()
        {
            AudioListener.volume = _masterVolume;
            ApplyQualityPreset(_qualityLevel);
            Screen.fullScreen = _isFullscreen;
        }
    }
}
