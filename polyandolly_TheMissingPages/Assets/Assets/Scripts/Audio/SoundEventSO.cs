using UnityEngine;
using UnityEngine.Audio;

namespace PolyAndOlly.Audio
{
    /// <summary>
    /// Modular ScriptableObject representing a randomized, cooldown-guarded sound cue.
    /// Prevents "machine-gun" repetition via take pooling, pitch/volume jitter, and mixer routing.
    /// </summary>
    [CreateAssetMenu(fileName = "SE_NewSoundEvent", menuName = "Poly & Olly/Audio/Sound Event")]
    public class SoundEventSO : ScriptableObject
    {
        [Header("Clip Pool (Anti-Repetition)")]
        [SerializeField] private AudioClip[] clips;
        [SerializeField] private bool avoidRepeatLast = true;

        [Header("Mixer Routing")]
        [SerializeField] private AudioMixerGroup mixerGroup;
        [SerializeField] private bool ignoreListenerPause = false;

        [Header("Gain & Pitch Variation")]
        [SerializeField, Range(0f, 1.5f)] private float volume = 1.0f;
        [SerializeField] private Vector2 volumeJitter = new Vector2(0.93f, 1.00f);
        [SerializeField] private Vector2 pitchRange = new Vector2(0.96f, 1.04f);
        [SerializeField, Min(0f)] private float cooldownSeconds = 0.04f;

        [Header("3D Spatialization (0 = 2D, 1 = Full 3D)")]
        [SerializeField, Range(0f, 1f)] private float spatialBlend = 0f;
        [SerializeField, Min(0.1f)] private float minDistance = 16f;
        [SerializeField, Min(1f)] private float maxDistance = 65f;
        [SerializeField] private bool useLocalizedCustomRolloff = false;

        private int _lastIndex = -1;
        private float _lastPlayedUnscaledTime = -999f;

        public AudioClip[] Clips => clips;
        public AudioMixerGroup MixerGroup => mixerGroup;
        public bool IgnoreListenerPause => ignoreListenerPause;
        public float Volume => volume;
        public float SpatialBlend => spatialBlend;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public bool UseLocalizedCustomRolloff => useLocalizedCustomRolloff;

        public void Configure(
            AudioClip[] newClips,
            AudioMixerGroup group,
            float baseVolume = 1.0f,
            float pitchMin = 0.96f,
            float pitchMax = 1.04f,
            float spatial = 0f,
            float cooldown = 0.04f,
            bool ignorePause = false,
            float minDist = 16f,
            float maxDist = 65f,
            bool localizedCustomRolloff = false)
        {
            clips = newClips;
            mixerGroup = group;
            volume = baseVolume;
            pitchRange = new Vector2(pitchMin, pitchMax);
            spatialBlend = spatial;
            cooldownSeconds = cooldown;
            ignoreListenerPause = ignorePause;
            minDistance = minDist;
            maxDistance = maxDist;
            useLocalizedCustomRolloff = localizedCustomRolloff;
            _lastIndex = -1;
        }

        public bool CanPlayNow()
        {
            if (clips == null || clips.Length == 0) return false;
            if (cooldownSeconds > 0f && Time.unscaledTime - _lastPlayedUnscaledTime < cooldownSeconds)
            {
                return false;
            }
            return true;
        }

        public AudioClip PickClip()
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1)
            {
                _lastIndex = 0;
                return clips[0];
            }

            int idx = Random.Range(0, clips.Length);
            if (avoidRepeatLast && idx == _lastIndex)
            {
                idx = (idx + Random.Range(1, clips.Length)) % clips.Length;
            }
            _lastIndex = idx;
            return clips[idx];
        }

        public AudioClip GetFirstValidClip()
        {
            if (clips == null) return null;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null) return clips[i];
            }
            return null;
        }

        public float PickVolume(float scale = 1f)
        {
            float jitter = Random.Range(Mathf.Min(volumeJitter.x, volumeJitter.y), Mathf.Max(volumeJitter.x, volumeJitter.y));
            return Mathf.Clamp01(volume * jitter * scale);
        }

        public float PickPitch(float multiplier = 1f)
        {
            float basePitch = Random.Range(Mathf.Min(pitchRange.x, pitchRange.y), Mathf.Max(pitchRange.x, pitchRange.y));
            return Mathf.Clamp(basePitch * multiplier, 0.25f, 3.0f);
        }

        public void MarkPlayed()
        {
            _lastPlayedUnscaledTime = Time.unscaledTime;
        }

        public void Play(float volumeScale = 1f, float pitchMultiplier = 1f)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayEvent(this, null, volumeScale, pitchMultiplier);
            }
        }

        public void PlayAt(Vector3 worldPos, float volumeScale = 1f, float pitchMultiplier = 1f)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayEvent(this, worldPos, volumeScale, pitchMultiplier);
            }
        }
    }
}
