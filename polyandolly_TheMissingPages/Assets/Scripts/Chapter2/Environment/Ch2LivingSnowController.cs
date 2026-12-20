using System.Collections.Generic;
using UnityEngine;

namespace Chapter2.Environment
{
    /// <summary>
    /// Global living-valley coordinator untuk Chapter 2 (Snowy Paper Valley 90° Edition):
    /// - Menggerakkan uniform global shader URP angin (PolyAndOlly/Ch2_WindSwayLit: _Ch2WindTime, _Ch2WindDir, _Ch2WindStrength).
    /// - Menghubungkan hembusan badai angin dengan suara wind-gust loop.
    /// - Mengedipkan cahaya api unggun & lentera tenun secara organik mengikuti hembusan angin.
    /// - Mengatur intensitas partikel hujan salju sesuai hembusan angin alpine.
    /// </summary>
    public class Ch2LivingSnowController : MonoBehaviour
    {
        [Header("Alpine Wind Gust Profile")]
        [SerializeField] private float baseStrength = 0.62f;
        [SerializeField] private float gustAmplitude = 0.72f;
        [SerializeField] private float baseWindAngleDeg = 24f;
        [SerializeField] private float directionSwingDeg = 20f;

        [Header("Audio Gust Coupling")]
        [SerializeField] private AudioSource windGustAudioSource;
        [SerializeField] private float minGustVol = 0.005f;
        [SerializeField] private float maxGustVol = 0.038f;

        [Header("Organic Wind-Blown Light Flicker")]
        [SerializeField] private List<Light> campfireLights = new List<Light>();
        [SerializeField] private List<Light> lanternLights = new List<Light>();

        [Header("Snowfall Particle Modulators")]
        [SerializeField] private List<ParticleSystem> snowSystems = new List<ParticleSystem>();

        private static readonly int WindTimeId = Shader.PropertyToID("_Ch2WindTime");
        private static readonly int WindDirId = Shader.PropertyToID("_Ch2WindDir");
        private static readonly int WindStrengthId = Shader.PropertyToID("_Ch2WindStrength");

        private float[] _fireBaseIntensities;
        private float[] _lanternBaseIntensities;
        private float[] _snowBaseRates;
        private float _windTime;

        public float CurrentWindStrength { get; private set; } = 0.70f;
        public Vector3 CurrentWindDir { get; private set; } = Vector3.right;

        public void Configure(
            AudioSource gustSource,
            List<Light> fireList,
            List<Light> lanternList,
            List<ParticleSystem> snowList)
        {
            windGustAudioSource = gustSource;
            campfireLights = fireList ?? new List<Light>();
            lanternLights = lanternList ?? new List<Light>();
            snowSystems = snowList ?? new List<ParticleSystem>();
            CacheDefaults();
        }

        private void Awake()
        {
            CacheDefaults();
            ApplyWindState(0f, 0.016f);
        }

        private void CacheDefaults()
        {
            _fireBaseIntensities = new float[campfireLights != null ? campfireLights.Count : 0];
            for (int i = 0; i < _fireBaseIntensities.Length; i++)
                _fireBaseIntensities[i] = campfireLights[i] != null ? campfireLights[i].intensity : 2.8f;

            _lanternBaseIntensities = new float[lanternLights != null ? lanternLights.Count : 0];
            for (int i = 0; i < _lanternBaseIntensities.Length; i++)
                _lanternBaseIntensities[i] = lanternLights[i] != null ? lanternLights[i].intensity : 1.8f;

            _snowBaseRates = new float[snowSystems != null ? snowSystems.Count : 0];
            for (int i = 0; i < _snowBaseRates.Length; i++)
                _snowBaseRates[i] = snowSystems[i] != null ? snowSystems[i].emission.rateOverTimeMultiplier : 24f;
        }

        private void Update()
        {
            ApplyWindState(Time.time, Time.deltaTime);
        }

        private void ApplyWindState(float t, float dt)
        {
            float slowWave = 0.5f + 0.5f * Mathf.Sin(t * 0.45f);
            float sharpGust = Mathf.Pow(Mathf.Clamp01(Mathf.PerlinNoise(t * 0.34f, 4.1f)), 1.75f);
            float gust01 = Mathf.Clamp01(slowWave * 0.48f + sharpGust * 0.68f);

            CurrentWindStrength = baseStrength + gust01 * gustAmplitude;
            _windTime += dt * (0.85f + gust01 * 1.20f);

            float angDeg = baseWindAngleDeg + Mathf.Sin(t * 0.21f) * directionSwingDeg;
            float rad = angDeg * Mathf.Deg2Rad;
            CurrentWindDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)).normalized;

            Shader.SetGlobalFloat(WindTimeId, _windTime);
            Shader.SetGlobalVector(WindDirId, new Vector4(CurrentWindDir.x, 0f, CurrentWindDir.z, 0f));
            Shader.SetGlobalFloat(WindStrengthId, CurrentWindStrength);

            if (windGustAudioSource != null)
            {
                windGustAudioSource.volume = Mathf.Lerp(minGustVol, maxGustVol, gust01);
                windGustAudioSource.pitch = Mathf.Lerp(0.92f, 1.12f, gust01);
            }

            float fAmp = 0.16f + gust01 * 0.22f;
            if (_fireBaseIntensities != null)
            {
                for (int i = 0; i < Mathf.Min(campfireLights.Count, _fireBaseIntensities.Length); i++)
                {
                    var l = campfireLights[i];
                    if (l == null) continue;
                    float n = Mathf.PerlinNoise(t * 8.2f + i * 11.3f, 1.4f) * 2f - 1f;
                    l.intensity = _fireBaseIntensities[i] * (1f + n * fAmp);
                }
            }
            if (_lanternBaseIntensities != null)
            {
                for (int i = 0; i < Mathf.Min(lanternLights.Count, _lanternBaseIntensities.Length); i++)
                {
                    var l = lanternLights[i];
                    if (l == null) continue;
                    float n = Mathf.PerlinNoise(t * 4.4f + i * 5.7f, 8.2f) * 2f - 1f;
                    l.intensity = _lanternBaseIntensities[i] * (1f + n * (0.08f + gust01 * 0.14f));
                }
            }

            float rateMul = 0.85f + gust01 * 0.85f;
            if (_snowBaseRates != null)
            {
                for (int i = 0; i < Mathf.Min(snowSystems.Count, _snowBaseRates.Length); i++)
                {
                    var ps = snowSystems[i];
                    if (ps == null) continue;
                    var em = ps.emission;
                    em.rateOverTimeMultiplier = _snowBaseRates[i] * rateMul;
                }
            }
        }
    }
}
