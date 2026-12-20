using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using PolyAndOlly.Core;
using PolyAndOlly.UI;

namespace PolyAndOlly.Audio
{
    /// <summary>
    /// Persistent singleton managing:
    /// - AudioMixer bus gain (quadratic-to-dB curves mapped from SettingsService)
    /// - Pause low-pass snapshot transitions without muting UI SFX
    /// - Pooled 2D/3D one-shot SFX voices (zero runtime AudioSource allocation)
    /// - Sample-accurate dual-stem Adaptive BGM (PlayScheduled) + Ambience crossfading
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public const string ResourcesLibraryPath = "Audio/AudioLibrary";
        private const int VoicePoolSize = 24;

        private static AudioManager _instance;
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    EnsureBootstrapped();
                }
                return _instance;
            }
        }

        public static AudioLibrarySO Library => Instance != null ? Instance._library : null;

        [SerializeField] private AudioLibrarySO _library;

        // Mixer parameter names (must match PolyAndOllyAudioMixer exposed params)
        private const string ParamMasterVol = "MasterVolume";
        private const string ParamMusicVol = "MusicVolume";
        private const string ParamSfxVol = "SFXVolume";

        // Pooled one-shot sources
        private readonly List<AudioSource> _pool = new List<AudioSource>(VoicePoolSize);
        private int _poolCursor = 0;

        // Dual-deck adaptive music (Deck A and Deck B each have Base + Action sample-locked stems)
        private AudioSource _musBaseA, _musActA;
        private AudioSource _musBaseB, _musActB;
        private bool _deckAActive = true;
        private float _musicDeckBlend = 1f; // 1 = Deck A full, 0 = Deck B full
        private float _targetIntensity = 0f;
        private float _smoothedIntensity = 0f;
        private SceneMusicEntry _currentMusicEntry;
        private double _currentDeckStartDsp = 0.0;

        // Ambience dual-deck
        private AudioSource _ambA, _ambB;
        private bool _ambAActive = true;
        private AudioClip _currentAmbClip;
        private float _targetAmbVol = 0.45f;

        private bool _isPaused = false;
        private Coroutine _musicFadeRoutine;
        private Coroutine _ambFadeRoutine;
        private Coroutine _musicDuckRoutine;
        private float _musicDuckGain = 1.0f;
        private AudioListener _cachedListener;
        private Camera _cachedOllyCam;
        private float _nextCamSearchTime = -10f;

        private struct ComboState
        {
            public int step;
            public float lastUnscaledTime;
        }
        private readonly Dictionary<string, ComboState> _comboMap = new Dictionary<string, ComboState>();
        private static readonly int[] PentatonicSemitones = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            SettingsService.ExternalMasterMixerActive = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterFirstSceneLoad()
        {
            EnsureBootstrapped();
            if (_instance != null)
            {
                _instance.HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            }
        }

        public static void EnsureBootstrapped()
        {
            if (_instance != null) return;

            var existing = FindAnyObjectByType<AudioManager>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                existing.InitializeIfNeeded();
                return;
            }

            var go = new GameObject("PolyAndOlly_AudioManager");
            _instance = go.AddComponent<AudioManager>();
            DontDestroyOnLoad(go);
            _instance.InitializeIfNeeded();
        }

        private bool _initialized = false;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeIfNeeded();
        }

        private void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            if (_library == null)
            {
                _library = Resources.Load<AudioLibrarySO>(ResourcesLibraryPath);
            }

            SettingsService.ExternalMasterMixerActive = _library != null && _library.masterMixer != null;

            BuildVoicePool();
            BuildMusicAndAmbienceDecks();
            SubscribeEvents();
            ApplyAllVolumes();
            ApplyPauseSnapshot(false, 0.01f);
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (_instance == this)
            {
                SettingsService.ExternalMasterMixerActive = false;
                _instance = null;
            }
        }

        private void BuildVoicePool()
        {
            for (int i = 0; i < VoicePoolSize; i++)
            {
                var child = new GameObject($"Voice_{i:00}");
                child.transform.SetParent(transform, false);
                var src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.dopplerLevel = 0f;
                src.rolloffMode = AudioRolloffMode.Linear;
                _pool.Add(src);
            }
        }

        private void BuildMusicAndAmbienceDecks()
        {
            var musGroup = _library != null ? _library.musicGroup : null;
            var ambGroup = _library != null ? _library.sfxAmbienceGroup : null;

            _musBaseA = CreateLoopSource("BGM_Base_A", musGroup, ignorePause: true);
            _musActA = CreateLoopSource("BGM_Action_A", musGroup, ignorePause: true);
            _musBaseB = CreateLoopSource("BGM_Base_B", musGroup, ignorePause: true);
            _musActB = CreateLoopSource("BGM_Action_B", musGroup, ignorePause: true);

            _ambA = CreateLoopSource("AMB_Deck_A", ambGroup, ignorePause: false);
            _ambB = CreateLoopSource("AMB_Deck_B", ambGroup, ignorePause: false);
        }

        private AudioSource CreateLoopSource(string objName, AudioMixerGroup group, bool ignorePause)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.dopplerLevel = 0f;
            src.outputAudioMixerGroup = group;
            src.ignoreListenerPause = ignorePause;
            return src;
        }

        private void SubscribeEvents()
        {
            SettingsService.OnMasterVolumeChanged += HandleMasterChanged;
            SettingsService.OnMusicVolumeChanged += HandleMusicChanged;
            SettingsService.OnSfxVolumeChanged += HandleSfxChanged;
            PauseMenuController.OnPauseStateChanged += HandlePauseStateChanged;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void UnsubscribeEvents()
        {
            SettingsService.OnMasterVolumeChanged -= HandleMasterChanged;
            SettingsService.OnMusicVolumeChanged -= HandleMusicChanged;
            SettingsService.OnSfxVolumeChanged -= HandleSfxChanged;
            PauseMenuController.OnPauseStateChanged -= HandlePauseStateChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Update()
        {
            // Smooth frame-rate-independent adaptive intensity
            float k = 1f - Mathf.Exp(-3.0f * Time.unscaledDeltaTime);
            _smoothedIntensity = Mathf.Lerp(_smoothedIntensity, _targetIntensity, k);
            ApplyMusicDeckVolumes();
        }

        // -------------------------------------------------------------------
        // Volume Mapping (Quadratic Slider -> Decibels)
        // -------------------------------------------------------------------

        public static float SliderToDecibels(float slider01)
        {
            float g = Mathf.Clamp01(slider01);
            if (g <= 0.0001f) return -80f;
            return Mathf.Clamp(20f * Mathf.Log10(g * g), -80f, 0f);
        }

        public void ApplyAllVolumes()
        {
            HandleMasterChanged(SettingsService.MasterVolume);
            HandleMusicChanged(SettingsService.MusicVolume);
            HandleSfxChanged(SettingsService.SfxVolume);
        }

        private void HandleMasterChanged(float val)
        {
            if (_library != null && _library.masterMixer != null)
            {
                _library.masterMixer.SetFloat(ParamMasterVol, SliderToDecibels(val));
                AudioListener.volume = 1f;
            }
            else
            {
                AudioListener.volume = Mathf.Clamp01(val);
            }
        }

        private void HandleMusicChanged(float val)
        {
            if (_library != null && _library.masterMixer != null)
            {
                _library.masterMixer.SetFloat(ParamMusicVol, SliderToDecibels(val));
            }
        }

        private void HandleSfxChanged(float val)
        {
            if (_library != null && _library.masterMixer != null)
            {
                _library.masterMixer.SetFloat(ParamSfxVol, SliderToDecibels(val));
            }
        }

        private void HandlePauseStateChanged(bool paused)
        {
            _isPaused = paused;
            ApplyPauseSnapshot(paused, paused ? 0.16f : 0.22f);
        }

        public void ApplyPauseSnapshot(bool paused, float transitionSec = 0.20f)
        {
            if (_library == null) return;
            AudioMixerSnapshot target = paused ? _library.pausedSnapshot : _library.gameplaySnapshot;
            if (target != null)
            {
                target.TransitionTo(Mathf.Max(0.01f, transitionSec));
            }
        }

        // -------------------------------------------------------------------
        // Scene Routing & Adaptive Music
        // -------------------------------------------------------------------

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive && scene.name.IndexOf("Backdrop", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return;
            }

            if (_library == null)
            {
                _library = Resources.Load<AudioLibrarySO>(ResourcesLibraryPath);
            }
            if (_library == null) return;

            var entry = _library.FindMusicForScene(scene.name);
            if (entry != null)
            {
                PlaySceneMusic(entry);
                SetAmbience(entry.ambienceLoop, entry.ambienceVolume, 1.4f);
            }
        }

        public void PlaySceneMusic(SceneMusicEntry entry, float crossfadeSec = 1.4f)
        {
            if (entry == null || entry.baseStem == null) return;
            if (_currentMusicEntry != null && _currentMusicEntry.baseStem == entry.baseStem) return;

            _currentMusicEntry = entry;
            _deckAActive = !_deckAActive;

            AudioSource newBase = _deckAActive ? _musBaseA : _musBaseB;
            AudioSource newAct = _deckAActive ? _musActA : _musActB;

            newBase.Stop();
            newAct.Stop();
            newBase.clip = entry.baseStem;
            newAct.clip = entry.actionStem;

            if (_library != null && _library.musicGroup != null)
            {
                newBase.outputAudioMixerGroup = _library.musicGroup;
                newAct.outputAudioMixerGroup = _library.musicGroup;
            }

            double startDsp = AudioSettings.dspTime + 0.08;
            _currentDeckStartDsp = startDsp;
            newBase.PlayScheduled(startDsp);
            if (entry.actionStem != null)
            {
                newAct.PlayScheduled(startDsp);
            }

            if (_musicFadeRoutine != null) StopCoroutine(_musicFadeRoutine);
            _musicFadeRoutine = StartCoroutine(FadeMusicDeckRoutine(_deckAActive ? 1f : 0f, crossfadeSec));
        }

        private IEnumerator FadeMusicDeckRoutine(float targetBlend, float duration)
        {
            float startBlend = _musicDeckBlend;
            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                _musicDeckBlend = Mathf.Lerp(startBlend, targetBlend, Mathf.Clamp01(elapsed / dur));
                yield return null;
            }
            _musicDeckBlend = targetBlend;

            if (_deckAActive)
            {
                _musBaseB.Stop();
                _musActB.Stop();
            }
            else
            {
                _musBaseA.Stop();
                _musActA.Stop();
            }
            _musicFadeRoutine = null;
        }

        private void ApplyMusicDeckVolumes()
        {
            float actGain = Mathf.Clamp01(_smoothedIntensity);
            float baseGainA = _musicDeckBlend * _musicDuckGain;
            float baseGainB = (1f - _musicDeckBlend) * _musicDuckGain;

            if (_musBaseA != null) _musBaseA.volume = baseGainA;
            if (_musActA != null) _musActA.volume = baseGainA * actGain;
            if (_musBaseB != null) _musBaseB.volume = baseGainB;
            if (_musActB != null) _musActB.volume = baseGainB * actGain;
        }

        public void SetMusicIntensity(float intensity01)
        {
            _targetIntensity = Mathf.Clamp01(intensity01);
        }

        public void SetAmbience(AudioClip clip, float volume = 0.45f, float fadeSec = 1.5f)
        {
            if (_currentAmbClip == clip) return;
            _currentAmbClip = clip;
            _targetAmbVol = Mathf.Clamp01(volume);

            _ambAActive = !_ambAActive;
            AudioSource next = _ambAActive ? _ambA : _ambB;
            AudioSource prev = _ambAActive ? _ambB : _ambA;

            next.Stop();
            next.clip = clip;
            if (_library != null && _library.sfxAmbienceGroup != null)
            {
                next.outputAudioMixerGroup = _library.sfxAmbienceGroup;
            }
            if (clip != null) next.Play();

            if (_ambFadeRoutine != null) StopCoroutine(_ambFadeRoutine);
            _ambFadeRoutine = StartCoroutine(FadeAmbienceRoutine(next, prev, _targetAmbVol, fadeSec));
        }

        private IEnumerator FadeAmbienceRoutine(AudioSource next, AudioSource prev, float targetVol, float duration)
        {
            float prevStart = prev != null ? prev.volume : 0f;
            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                if (next != null && next.clip != null) next.volume = Mathf.Lerp(0f, targetVol, u);
                if (prev != null) prev.volume = Mathf.Lerp(prevStart, 0f, u);
                yield return null;
            }
            if (next != null && next.clip != null) next.volume = targetVol;
            if (prev != null)
            {
                prev.volume = 0f;
                prev.Stop();
            }
            _ambFadeRoutine = null;
        }

        // -------------------------------------------------------------------
        // One-Shot Playback (Pooled, Zero Allocation, Mixer-Routed)
        // -------------------------------------------------------------------

        private bool TryGetActiveListenerPosition(out Vector3 listenerPos)
        {
            if (_cachedListener == null || !_cachedListener.isActiveAndEnabled)
            {
                _cachedListener = FindAnyObjectByType<AudioListener>();
            }
            if (_cachedListener != null && _cachedListener.isActiveAndEnabled)
            {
                listenerPos = _cachedListener.transform.position;
                return true;
            }
            listenerPos = Vector3.zero;
            return false;
        }

        public void PlayEvent(SoundEventSO evt, Vector3? worldPos = null, float volumeScale = 1f, float pitchMultiplier = 1f)
        {
            if (evt == null) return;

            Vector3 effectiveWorldPos = worldPos.HasValue ? RemapToSplitScreenListener(worldPos.Value) : Vector3.zero;

            // Distance-cull localized obstacle SFX BEFORE checking/marking cooldown or allocating a VoicePool channel
            if (worldPos.HasValue && (evt.UseLocalizedCustomRolloff || evt.SpatialBlend >= 0.80f))
            {
                if (TryGetActiveListenerPosition(out Vector3 listenerPos))
                {
                    float cullDist = evt.MaxDistance + 2f;
                    if ((effectiveWorldPos - listenerPos).sqrMagnitude > cullDist * cullDist)
                    {
                        return;
                    }
                }
            }

            if (!evt.CanPlayNow()) return;
            AudioClip clip = evt.PickClip();
            if (clip == null) return;

            evt.MarkPlayed();
            AudioMixerGroup grp = evt.MixerGroup;
            if (grp == null && _library != null)
            {
                grp = worldPos.HasValue ? _library.sfxWorldGroup : _library.uiGroup;
            }

            PlayClipInternal(
                clip,
                grp,
                evt.PickVolume(volumeScale),
                evt.PickPitch(pitchMultiplier),
                worldPos.HasValue ? evt.SpatialBlend : 0f,
                effectiveWorldPos,
                evt.MinDistance,
                evt.MaxDistance,
                evt.IgnoreListenerPause,
                worldPos.HasValue && evt.UseLocalizedCustomRolloff
            );
        }

        public void PlayClip(
            AudioClip clip,
            AudioMixerGroup group = null,
            float volume = 1f,
            float pitch = 1f,
            Vector3? worldPos = null,
            float spatialBlend = 0.55f,
            bool ignoreListenerPause = false)
        {
            if (clip == null) return;
            if (group == null && _library != null)
            {
                group = worldPos.HasValue ? _library.sfxWorldGroup : _library.sfxGroup;
            }
            Vector3 effectiveWorldPos = worldPos.HasValue ? RemapToSplitScreenListener(worldPos.Value) : Vector3.zero;
            PlayClipInternal(
                clip,
                group,
                Mathf.Clamp01(volume),
                Mathf.Clamp(pitch, 0.25f, 3f),
                worldPos.HasValue ? Mathf.Clamp(spatialBlend, 0f, 0.60f) : 0f,
                effectiveWorldPos,
                16f,
                65f,
                ignoreListenerPause
            );
        }

        public Vector3 RemapToSplitScreenListener(Vector3 worldPos)
        {
            if (!TryGetActiveListenerPosition(out Vector3 listenerPos) || _cachedListener == null)
                return worldPos;

            var poly = RuntimeEntityRegistry.GetPoly();
            var olly = RuntimeEntityRegistry.GetOlly();
            if (poly == null || olly == null || !poly.gameObject.activeInHierarchy || !olly.gameObject.activeInHierarchy)
                return worldPos;

            float dPolySqr = (worldPos - poly.transform.position).sqrMagnitude;
            float dOllySqr = (worldPos - olly.transform.position).sqrMagnitude;
            if (dPolySqr <= dOllySqr)
                return worldPos;

            if (_cachedOllyCam == null && Time.unscaledTime >= _nextCamSearchTime)
            {
                _nextCamSearchTime = Time.unscaledTime + 1.0f;
                var go = GameObject.Find("Olly Camera");
                if (go != null) _cachedOllyCam = go.GetComponent<Camera>();
            }

            Transform listenerTf = _cachedListener.transform;
            if (_cachedOllyCam != null && _cachedOllyCam.isActiveAndEnabled)
            {
                Vector3 localToOllyCam = _cachedOllyCam.transform.InverseTransformPoint(worldPos);
                return listenerTf.TransformPoint(localToOllyCam);
            }

            return poly.transform.position + (worldPos - olly.transform.position);
        }

        public void PlayFanfare(SoundEventSO evt, float volumeScale = 1f, bool quantizeToNextBeat = false)
        {
            if (evt == null || !evt.CanPlayNow()) return;
            AudioClip clip = evt.PickClip();
            if (clip == null) return;
            evt.MarkPlayed();

            DuckMusic(-5.5f, 0.45f, 0.65f);

            AudioMixerGroup grp = evt.MixerGroup != null ? evt.MixerGroup : (_library != null ? _library.fanfareGroup : null);
            AudioSource src = AcquireVoice();
            if (src == null) return;

            ConfigureVoice(src, clip, grp, evt.PickVolume(volumeScale), evt.PickPitch(1f), 0f, Vector3.zero, 16f, 65f, evt.IgnoreListenerPause);

            if (quantizeToNextBeat && _currentMusicEntry != null && _currentMusicEntry.bpm > 1f)
            {
                double secPerBeat = 60.0 / _currentMusicEntry.bpm;
                double nowDsp = AudioSettings.dspTime;
                double elapsed = nowDsp - _currentDeckStartDsp;
                if (elapsed >= 0.0)
                {
                    double nextBeatIdx = System.Math.Ceiling(elapsed / secPerBeat);
                    double schedDsp = _currentDeckStartDsp + nextBeatIdx * secPerBeat;
                    if (schedDsp - nowDsp <= secPerBeat)
                    {
                        src.PlayScheduled(schedDsp);
                        return;
                    }
                }
            }
            src.Play();
        }

        private void PlayClipInternal(
            AudioClip clip,
            AudioMixerGroup group,
            float volume,
            float pitch,
            float spatialBlend,
            Vector3 worldPos,
            float minDist,
            float maxDist,
            bool ignoreListenerPause,
            bool useCustomRolloff = false)
        {
            AudioSource src = AcquireVoice();
            if (src == null) return;
            ConfigureVoice(src, clip, group, volume, pitch, spatialBlend, worldPos, minDist, maxDist, ignoreListenerPause, useCustomRolloff);
            src.Play();
        }

        /// <summary>
        /// Plays an SFX with musical pentatonic combo pitch escalation (like Mario coins / stomps).
        /// </summary>
        public void PlayCombo(
            SoundEventSO evt,
            string comboKey,
            Vector3 worldPos,
            float volumeScale = 1f,
            float resetWindow = 1.6f,
            int maxSteps = 10)
        {
            if (evt == null) return;
            string key = string.IsNullOrEmpty(comboKey) ? evt.name : comboKey;
            float now = Time.unscaledTime;

            int step = 0;
            if (_comboMap.TryGetValue(key, out ComboState st) && (now - st.lastUnscaledTime) <= resetWindow)
            {
                step = Mathf.Min(st.step + 1, Mathf.Max(1, maxSteps));
            }
            _comboMap[key] = new ComboState { step = step, lastUnscaledTime = now };

            int semitoneIdx = Mathf.Clamp(step, 0, PentatonicSemitones.Length - 1);
            float pitchMult = Mathf.Pow(2f, PentatonicSemitones[semitoneIdx] / 12f);
            PlayEvent(evt, worldPos, volumeScale, pitchMult);
        }

        /// <summary>
        /// Smoothly ducks music without overwriting the player's MusicVolume slider.
        /// </summary>
        public void DuckMusic(float targetDb = -6f, float holdSec = 0.30f, float releaseSec = 0.50f)
        {
            if (_musicDuckRoutine != null) StopCoroutine(_musicDuckRoutine);
            _musicDuckRoutine = StartCoroutine(DuckMusicRoutine(targetDb, holdSec, releaseSec));
        }

        private IEnumerator DuckMusicRoutine(float targetDb, float holdSec, float releaseSec)
        {
            float targetLin = Mathf.Clamp01(Mathf.Pow(10f, Mathf.Clamp(targetDb, -24f, 0f) / 20f));
            float attackDur = 0.06f;
            float startLin = _musicDuckGain;
            float t = 0f;
            while (t < attackDur)
            {
                t += Time.unscaledDeltaTime;
                _musicDuckGain = Mathf.Lerp(startLin, targetLin, Mathf.Clamp01(t / attackDur));
                yield return null;
            }
            _musicDuckGain = targetLin;

            if (holdSec > 0f) yield return new WaitForSecondsRealtime(holdSec);

            float rel = Mathf.Max(0.1f, releaseSec);
            t = 0f;
            while (t < rel)
            {
                t += Time.unscaledDeltaTime;
                _musicDuckGain = Mathf.Lerp(targetLin, 1.0f, Mathf.Clamp01(t / rel));
                yield return null;
            }
            _musicDuckGain = 1.0f;
            _musicDuckRoutine = null;
        }

        private AudioSource AcquireVoice()
        {
            if (_pool.Count == 0) return null;
            for (int i = 0; i < _pool.Count; i++)
            {
                int idx = (_poolCursor + i) % _pool.Count;
                if (!_pool[idx].isPlaying)
                {
                    _poolCursor = (idx + 1) % _pool.Count;
                    return _pool[idx];
                }
            }
            AudioSource fallback = _pool[_poolCursor];
            _poolCursor = (_poolCursor + 1) % _pool.Count;
            fallback.Stop();
            return fallback;
        }

        private static void ConfigureVoice(
            AudioSource src,
            AudioClip clip,
            AudioMixerGroup group,
            float volume,
            float pitch,
            float spatialBlend,
            Vector3 worldPos,
            float minDist,
            float maxDist,
            bool ignoreListenerPause,
            bool useCustomRolloff = false)
        {
            src.Stop();
            src.transform.position = worldPos;
            src.clip = clip;
            src.outputAudioMixerGroup = group;
            src.volume = volume;
            src.pitch = pitch;
            src.spatialBlend = spatialBlend;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            if (useCustomRolloff && spatialBlend > 0.01f)
            {
                src.rolloffMode = AudioRolloffMode.Custom;
                src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, BuildSmoothWorldLoopCurve(minDist, maxDist));
            }
            else
            {
                src.rolloffMode = AudioRolloffMode.Linear;
            }
            src.ignoreListenerPause = ignoreListenerPause;
            src.loop = false;
        }

        /// <summary>
        /// Smooth 3D rolloff curve for continuous world loops (hits exact 0.0 at maxDistance).
        /// </summary>
        public static AnimationCurve BuildSmoothWorldLoopCurve(float minDistance, float maxDistance)
        {
            float knee = Mathf.Clamp(minDistance / Mathf.Max(minDistance + 1f, maxDistance), 0.08f, 0.45f);
            return new AnimationCurve(
                new Keyframe(0f, 1.0f, 0f, 0f),
                new Keyframe(knee, 1.0f, 0f, -1.8f),
                new Keyframe(Mathf.Lerp(knee, 1f, 0.38f), 0.36f, -1.35f, -1.05f),
                new Keyframe(Mathf.Lerp(knee, 1f, 0.72f), 0.09f, -0.55f, -0.35f),
                new Keyframe(1f, 0.0f, -0.15f, 0f)
            );
        }

        /// <summary>
        /// Ensures a dedicated localized 3D looping AudioSource routed cleanly to SFX_World for world obstacles.
        /// Continuous 3D loops use full spatialBlend = 1.0 and CustomRolloff reaching 0.0 at maxDistance
        /// so distant fans/wind/machinery drop completely silent (unless explicitly 2D with spatialBlend <= 0.01f).
        /// </summary>
        public static AudioSource EnsureWorldLoopSource(
            GameObject host,
            AudioClip clip,
            float volume = 0.55f,
            float minDistance = 6f,
            float maxDistance = 28f,
            float spatialBlend = 1.0f)
        {
            if (host == null) return null;

            GameObject sourceHost = host;
            if (spatialBlend > 0.01f)
            {
                var proxyGo = new GameObject($"SplitScreenAudio_{(clip != null ? clip.name : "Loop")}");
                proxyGo.transform.SetParent(host.transform, false);
                var relay = proxyGo.AddComponent<SplitScreen3DAudioRelay>();
                relay.Configure(host.transform);
                sourceHost = proxyGo;
            }

            var src = sourceHost.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            src.dopplerLevel = 0f;
            src.ignoreListenerPause = false;

            if (spatialBlend <= 0.01f)
            {
                src.spatialBlend = 0f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = Mathf.Max(2.5f, minDistance);
                src.maxDistance = Mathf.Max(src.minDistance + 8f, maxDistance);
            }
            else
            {
                src.spatialBlend = 1.0f;
                src.minDistance = Mathf.Max(2.5f, minDistance);
                src.maxDistance = Mathf.Max(src.minDistance + 8f, maxDistance);
                src.rolloffMode = AudioRolloffMode.Custom;
                src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, BuildSmoothWorldLoopCurve(src.minDistance, src.maxDistance));
            }

            if (Library != null && Library.sfxWorldGroup != null)
            {
                src.outputAudioMixerGroup = Library.sfxWorldGroup;
            }
            return src;
        }

        public static void RouteSourceToWorldMixer(AudioSource src, float spatialBlend = 0.55f)
        {
            if (src == null) return;
            src.dopplerLevel = 0f;
            if (src.loop && spatialBlend > 0.01f)
            {
                src.spatialBlend = 1.0f;
                src.minDistance = Mathf.Clamp(src.minDistance, 2.5f, 10f);
                src.maxDistance = Mathf.Max(src.minDistance + 8f, src.maxDistance > 2.5f ? src.maxDistance : 28f);
                src.rolloffMode = AudioRolloffMode.Custom;
                src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, BuildSmoothWorldLoopCurve(src.minDistance, src.maxDistance));
            }
            else
            {
                src.spatialBlend = Mathf.Clamp(spatialBlend, 0f, 0.60f);
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = Mathf.Max(src.minDistance, 16f);
                src.maxDistance = Mathf.Max(src.maxDistance, 65f);
            }
            if (Library != null && Library.sfxWorldGroup != null && src.outputAudioMixerGroup == null)
            {
                src.outputAudioMixerGroup = Library.sfxWorldGroup;
            }
        }
    }

    /// <summary>
    /// Repositions a 3D looping AudioSource proxy every frame relative to whichever split-screen player (Poly or Olly)
    /// is closer to the true world sound anchor, fixing single-AudioListener attenuation in 2-player split-screen.
    /// </summary>
    public class SplitScreen3DAudioRelay : MonoBehaviour
    {
        [SerializeField] private Transform anchorTransform;
        [SerializeField] private bool useFixedWorldPosition = false;
        [SerializeField] private Vector3 fixedWorldPosition;

        public void Configure(Transform anchor)
        {
            anchorTransform = anchor;
            useFixedWorldPosition = false;
        }

        public void ConfigureFixedPosition(Vector3 worldPos)
        {
            useFixedWorldPosition = true;
            fixedWorldPosition = worldPos;
        }

        private void Awake()
        {
            if (anchorTransform == null && !useFixedWorldPosition)
            {
                useFixedWorldPosition = true;
                fixedWorldPosition = transform.position;
            }
        }

        private void LateUpdate()
        {
            if (AudioManager.Instance == null) return;
            Vector3 realPos = useFixedWorldPosition
                ? fixedWorldPosition
                : (anchorTransform != null ? anchorTransform.position : transform.position);
            transform.position = AudioManager.Instance.RemapToSplitScreenListener(realPos);
        }
    }
}
