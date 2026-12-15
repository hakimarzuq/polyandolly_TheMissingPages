using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.Environment
{
    /// <summary>
    /// Global living-canyon coordinator for Chapter 3:
    /// - Drives global URP wind shader uniforms (_Ch3WindTime, _Ch3WindDir, _Ch3WindStrength)
    /// - Synchronizes howling wind gust audio swell directly to visual gusts
    /// - Animates soaring origami hawks along smooth elliptical banking orbits
    /// - Flickers campfire & brass lantern lights organically with wind strength
    /// - Modulates ambient desert dust & wind-streak particle emission rates during gusts
    /// </summary>
    public class Ch3CanyonWindController : MonoBehaviour
    {
        [Header("Wind Gust Profile")]
        [SerializeField] private float baseStrength = 0.56f;
        [SerializeField] private float gustAmplitude = 0.68f;
        [SerializeField] private float baseWindAngleDeg = 18f;
        [SerializeField] private float directionSwingDeg = 22f;

        [Header("Audio Gust Coupling")]
        [SerializeField] private AudioSource windGustAudioSource;
        [SerializeField] private float minGustVol = 0.015f;
        [SerializeField] private float maxGustVol = 0.11f;

        [Header("Soaring Origami Hawks")]
        [SerializeField] private List<Transform> hawks = new List<Transform>();

        [Header("Organic Wind-Blown Light Flicker")]
        [SerializeField] private List<Light> campfireLights = new List<Light>();
        [SerializeField] private List<Light> lanternLights = new List<Light>();

        [Header("Ambient Dust & Wind Streaks")]
        [SerializeField] private List<ParticleSystem> dustSystems = new List<ParticleSystem>();

        private static readonly int WindTimeId = Shader.PropertyToID("_Ch3WindTime");
        private static readonly int WindDirId = Shader.PropertyToID("_Ch3WindDir");
        private static readonly int WindStrengthId = Shader.PropertyToID("_Ch3WindStrength");

        private Vector3[] _hawkOrigins;
        private float[] _hawkPhases;
        private float[] _hawkRadiiX;
        private float[] _hawkRadiiZ;
        private float[] _hawkSpeeds;
        private float[] _fireBaseIntensities;
        private float[] _lanternBaseIntensities;
        private float[] _dustBaseRates;

        private float _windTime;
        public float CurrentWindStrength { get; private set; } = 0.65f;
        public Vector3 CurrentWindDir { get; private set; } = Vector3.right;

        public void Configure(
            AudioSource gustSource,
            List<Transform> hawkList,
            List<Light> fireList,
            List<Light> lanternList,
            List<ParticleSystem> dustList)
        {
            windGustAudioSource = gustSource;
            hawks = hawkList ?? new List<Transform>();
            campfireLights = fireList ?? new List<Light>();
            lanternLights = lanternList ?? new List<Light>();
            dustSystems = dustList ?? new List<ParticleSystem>();
        }

        private void Awake()
        {
            CacheDefaults();
            ApplyWindState(0f, 0.016f);
        }

        private void CacheDefaults()
        {
            int hc = hawks != null ? hawks.Count : 0;
            _hawkOrigins = new Vector3[hc];
            _hawkPhases = new float[hc];
            _hawkRadiiX = new float[hc];
            _hawkRadiiZ = new float[hc];
            _hawkSpeeds = new float[hc];
            for (int i = 0; i < hc; i++)
            {
                if (hawks[i] == null) continue;
                _hawkOrigins[i] = hawks[i].position;
                _hawkPhases[i] = i * 1.65f;
                _hawkRadiiX[i] = 19f + (i % 2) * 7f;
                _hawkRadiiZ[i] = 14f + ((i + 1) % 2) * 6f;
                _hawkSpeeds[i] = (i % 2 == 0 ? 1f : -1f) * (0.24f + i * 0.025f);
            }

            _fireBaseIntensities = new float[campfireLights != null ? campfireLights.Count : 0];
            for (int i = 0; i < _fireBaseIntensities.Length; i++)
                _fireBaseIntensities[i] = campfireLights[i] != null ? campfireLights[i].intensity : 2.4f;

            _lanternBaseIntensities = new float[lanternLights != null ? lanternLights.Count : 0];
            for (int i = 0; i < _lanternBaseIntensities.Length; i++)
                _lanternBaseIntensities[i] = lanternLights[i] != null ? lanternLights[i].intensity : 1.6f;

            _dustBaseRates = new float[dustSystems != null ? dustSystems.Count : 0];
            for (int i = 0; i < _dustBaseRates.Length; i++)
                _dustBaseRates[i] = dustSystems[i] != null ? dustSystems[i].emission.rateOverTimeMultiplier : 1f;
        }

        private void Update()
        {
            ApplyWindState(Time.time, Time.deltaTime);
        }

        private void ApplyWindState(float t, float dt)
        {
            // Layered rolling desert breeze + sharper periodic gusts (clamp PerlinNoise >= 0 so Pow never yields NaN)
            float slowWave = 0.5f + 0.5f * Mathf.Sin(t * 0.42f);
            float sharpGust = Mathf.Pow(Mathf.Clamp01(Mathf.PerlinNoise(t * 0.31f, 3.7f)), 1.8f);
            float gust01 = Mathf.Clamp01(slowWave * 0.48f + sharpGust * 0.68f);

            CurrentWindStrength = baseStrength + gust01 * gustAmplitude;
            _windTime += dt * (0.85f + gust01 * 1.15f);

            float angDeg = baseWindAngleDeg + Mathf.Sin(t * 0.19f) * directionSwingDeg;
            float rad = angDeg * Mathf.Deg2Rad;
            CurrentWindDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)).normalized;

            Shader.SetGlobalFloat(WindTimeId, _windTime);
            Shader.SetGlobalVector(WindDirId, new Vector4(CurrentWindDir.x, 0f, CurrentWindDir.z, 0f));
            Shader.SetGlobalFloat(WindStrengthId, CurrentWindStrength);

            // Sync howling wind gust audio directly to visual wind strength
            if (windGustAudioSource != null)
            {
                windGustAudioSource.volume = Mathf.Lerp(minGustVol, maxGustVol, gust01);
                windGustAudioSource.pitch = Mathf.Lerp(0.92f, 1.09f, gust01);
            }

            // Soaring elliptical flight for Origami Hawks
            for (int i = 0; i < hawks.Count; i++)
            {
                var h = hawks[i];
                if (h == null) continue;
                float ang = _hawkPhases[i] + t * _hawkSpeeds[i];
                float nx = _hawkOrigins[i].x + Mathf.Cos(ang) * _hawkRadiiX[i];
                float nz = _hawkOrigins[i].z + Mathf.Sin(ang) * _hawkRadiiZ[i];
                float ny = _hawkOrigins[i].y + Mathf.Sin(ang * 2.0f + i) * 2.2f;

                float vx = -Mathf.Sin(ang) * _hawkRadiiX[i] * _hawkSpeeds[i];
                float vz =  Mathf.Cos(ang) * _hawkRadiiZ[i] * _hawkSpeeds[i];
                Vector3 nextPos = new Vector3(nx, ny, nz);
                h.position = nextPos;
                if (vx * vx + vz * vz > 0.001f)
                {
                    float bank = _hawkSpeeds[i] > 0f ? -16f : 16f;
                    float pitch = -Mathf.Cos(ang * 2.0f + i) * 5f;
                    h.rotation = Quaternion.LookRotation(new Vector3(vx, 0f, vz).normalized, Vector3.up) * Quaternion.Euler(pitch, 0f, bank);
                }
            }

            // Organic wind-blown flickering on campfires & brass lanterns
            float fAmp = 0.16f + gust01 * 0.24f;
            for (int i = 0; i < campfireLights.Count; i++)
            {
                var l = campfireLights[i];
                if (l == null) continue;
                float n = Mathf.PerlinNoise(t * 7.8f + i * 11.3f, 1.4f) * 2f - 1f;
                l.intensity = _fireBaseIntensities[i] * (1f + n * fAmp);
            }
            for (int i = 0; i < lanternLights.Count; i++)
            {
                var l = lanternLights[i];
                if (l == null) continue;
                float n = Mathf.PerlinNoise(t * 4.2f + i * 5.7f, 8.2f) * 2f - 1f;
                l.intensity = _lanternBaseIntensities[i] * (1f + n * (0.08f + gust01 * 0.14f));
            }

            // Boost dust & wind streaks subtly during peak gusts
            float rateMul = 0.80f + gust01 * 0.90f;
            for (int i = 0; i < dustSystems.Count; i++)
            {
                var ps = dustSystems[i];
                if (ps == null) continue;
                var em = ps.emission;
                em.rateOverTimeMultiplier = _dustBaseRates[i] * rateMul;
            }
        }
    }
}
