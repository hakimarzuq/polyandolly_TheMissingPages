using System;
using System.Collections;
using PolyAndOlly.Player;
using UnityEngine;
using Chapter4.AreaPerimeter;

namespace Chapter4.Catapult
{
    /// <summary>
    /// Pompa injak biru ko-op untuk Katapel Fase 3 Chapter 4.
    /// Mendeteksi lompatan Poly atau Olly di atas tutup pompa (PumpCap),
    /// menekan pompa secara visual, menggembungkan selang biru, memicu VFX hembusan angin,
    /// dan mengirimkan laporan pompa ke CatapultPhaseController.
    /// </summary>
    public class CatapultPumpPad : MonoBehaviour
    {
        [Header("Pump Hierarchy")]
        [SerializeField] private string padId = "L";
        [SerializeField] private Transform pumpBaseTransform;
        [SerializeField] private Transform pumpCapTransform;
        [SerializeField] private Transform connectedHoseTransform;
        [SerializeField] private Transform padVisualHalo;

        [Header("Stomp Detection")]
        [SerializeField] private float detectionRadius = 1.15f;
        [SerializeField] private float capLocalHeightOffset = 0.92f;
        [SerializeField] private float compressAmount = 0.28f;
        [SerializeField] private float retriggerCooldown = 0.28f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private bool _pumpingActive;
        private readonly bool[] _wasAirborneOrOff = new bool[4];
        private float _lastTriggerTime = -10f;
        private Vector3 _capRestLocalPos;
        private Vector3 _hoseRestLocalScale = Vector3.one;
        private bool _restCached;
        private Coroutine _bounceRoutine;
        private ParticleSystem _puffParticles;

        public string PadId => padId;
        public bool IsPumpingActive => _pumpingActive;

        public event Action<CatapultPumpPad, BasePlayerController> OnPumpStomped;

        public void ConfigurePad(
            string id,
            Transform baseTf,
            Transform capTf,
            Transform hoseTf,
            Transform haloTf = null)
        {
            padId = id;
            pumpBaseTransform = baseTf;
            pumpCapTransform = capTf;
            connectedHoseTransform = hoseTf;
            padVisualHalo = haloTf;
            CacheRest();
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            CacheRest();
            EnsurePuffVfx();
            SetPumpingActive(false);
        }

        private void CacheRest()
        {
            if (_restCached) return;
            if (pumpCapTransform != null) _capRestLocalPos = pumpCapTransform.localPosition;
            if (connectedHoseTransform != null) _hoseRestLocalScale = connectedHoseTransform.localScale;
            _restCached = true;
        }

        private void EnsurePuffVfx()
        {
            if (_puffParticles != null) return;
            GameObject fxGo = new GameObject($"PumpPuffVFX_{padId}");
            fxGo.transform.SetParent(transform, false);
            fxGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            _puffParticles = fxGo.AddComponent<ParticleSystem>();
            _puffParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _puffParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.35f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.32f);
            main.startColor = new Color(0.70f, 0.94f, 1.0f, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _puffParticles.emission;
            emission.enabled = false;

            var shape = _puffParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.85f;

            var psRenderer = fxGo.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                if (s != null)
                {
                    var m = new Material(s);
                    Texture2D softTex = GetOrCreateSoftCircleTexture();
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", softTex);
                    m.mainTexture = softTex;
                    if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                    if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                    if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.72f, 0.95f, 1.0f, 0.85f));
                    m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    m.color = new Color(0.72f, 0.95f, 1.0f, 0.85f);
                    psRenderer.sharedMaterial = m;
                }
            }
        }

        public void SetPumpingActive(bool active)
        {
            _pumpingActive = active;
            if (padVisualHalo != null) padVisualHalo.gameObject.SetActive(active);
            for (int i = 0; i < _wasAirborneOrOff.Length; i++)
                _wasAirborneOrOff[i] = true;
        }

        private void Update()
        {
            if (!_pumpingActive || !gameObject.activeInHierarchy) return;

            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            if (players.Count == 0) return;

            Vector3 centerWorld = pumpCapTransform != null
                ? pumpCapTransform.position
                : transform.position + Vector3.up * capLocalHeightOffset;
            float capWorldY = transform.position.y + capLocalHeightOffset;

            for (int i = 0; i < players.Count && i < _wasAirborneOrOff.Length; i++)
            {
                BasePlayerController p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle)
                    continue;

                Vector3 pPos = p.transform.position;
                float dx = pPos.x - centerWorld.x;
                float dz = pPos.z - centerWorld.z;
                bool insideHoriz = (dx * dx + dz * dz) <= (detectionRadius * detectionRadius);

                Rigidbody rb = p.GetComponent<Rigidbody>();
                float vy = rb != null ? rb.linearVelocity.y : 0f;

                if (!insideHoriz || pPos.y > capWorldY + 0.55f || vy > 1.2f)
                {
                    _wasAirborneOrOff[i] = true;
                    continue;
                }

                bool onCapZone = pPos.y >= transform.position.y - 0.15f && pPos.y <= capWorldY + 0.50f;
                if (!_wasAirborneOrOff[i] || !onCapZone || vy > 0.9f)
                    continue;

                if ((Time.time - _lastTriggerTime) >= retriggerCooldown)
                {
                    _wasAirborneOrOff[i] = false;
                    TriggerStomp(p);
                }
            }
        }

        public void TriggerStomp(BasePlayerController player)
        {
            _lastTriggerTime = Time.time;
            if (audioSource != null)
            {
                AudioClip clip = Chapter4AudioSynth.GetAirPumpClip();
                if (clip != null)
                {
                    audioSource.pitch = padId == "L" ? 0.94f : 1.06f;
                    audioSource.PlayOneShot(clip, 0.85f);
                }
            }

            if (_puffParticles != null) _puffParticles.Emit(14);
            if (_bounceRoutine != null) StopCoroutine(_bounceRoutine);
            _bounceRoutine = StartCoroutine(StompBounceRoutine());

            OnPumpStomped?.Invoke(this, player);
        }

        private IEnumerator StompBounceRoutine()
        {
            CacheRest();
            // Notice FBX root is -90 X so visual "down" inside CatapultLauncher_Root is local -Z!
            // Determine down axis safely via inverse transform of Vector3.down!
            Vector3 localDown = pumpCapTransform != null
                ? pumpCapTransform.parent.InverseTransformDirection(Vector3.down).normalized
                : Vector3.down;

            Vector3 pressedPos = _capRestLocalPos + localDown * compressAmount;

            float t = 0f;
            float downDur = 0.08f;
            while (t < downDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / downDur);
                if (pumpCapTransform != null)
                    pumpCapTransform.localPosition = Vector3.Lerp(_capRestLocalPos, pressedPos, u);
                if (connectedHoseTransform != null)
                    connectedHoseTransform.localScale = _hoseRestLocalScale * Mathf.Lerp(1f, 1.14f, u);
                yield return null;
            }

            t = 0f;
            float upDur = 0.20f;
            while (t < upDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / upDur);
                float ease = 1f - Mathf.Pow(1f - u, 2f);
                if (pumpCapTransform != null)
                    pumpCapTransform.localPosition = Vector3.Lerp(pressedPos, _capRestLocalPos, ease);
                if (connectedHoseTransform != null)
                    connectedHoseTransform.localScale = _hoseRestLocalScale * Mathf.Lerp(1.14f, 1f, ease);
                yield return null;
            }

            if (pumpCapTransform != null) pumpCapTransform.localPosition = _capRestLocalPos;
            if (connectedHoseTransform != null) connectedHoseTransform.localScale = _hoseRestLocalScale;
            _bounceRoutine = null;
        }

        private static Texture2D _cachedSoftCircleTex;
        private static Texture2D GetOrCreateSoftCircleTexture()
        {
            if (_cachedSoftCircleTex != null) return _cachedSoftCircleTex;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "RuntimeSoftCircleParticleTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1f - d, 1.85f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            _cachedSoftCircleTex = tex;
            return _cachedSoftCircleTex;
        }
    }
}
