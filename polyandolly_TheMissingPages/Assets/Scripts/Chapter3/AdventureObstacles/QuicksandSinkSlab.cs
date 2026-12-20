using System.Collections.Generic;
using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter3.AdventureObstacles
{
    /// <summary>
    /// Mekanik eksklusif Chapter 3 (Arid Canyon): Lempeng Pasir Hisap Melebur (4 Fase).
    /// Intact -> Melting (noise dissolve + menyusut + pasir rontok; skala berat Poly) -> Gone (collider=OFF, pemain jatuh!)
    /// -> Reforming (kembali utuh otomatis saat kosong).
    /// </summary>
    [DisallowMultipleComponent]
    public class QuicksandSinkSlab : MonoBehaviour
    {
        public enum SlabState { Intact, Melting, Gone, Reforming }

        [Header("Melt & Reform Timing")]
        [SerializeField] private float startMeltDelay = 0.75f;
        [SerializeField] private float meltDurationNormal = 1.20f;
        [SerializeField] private float releaseDelay = 0.45f;
        [SerializeField] private float respawnDelay = 2.60f;
        [SerializeField] private float reformDuration = 1.15f;
        [SerializeField] private float sinkDropDepth = 0.58f;

        [Header("Poly Size Multipliers")]
        [SerializeField] private float smallMultiplier = 0.35f;   // ~3.4s to melt completely (safe!)
        [SerializeField] private float normalMultiplier = 1.0f;   // ~1.2s to melt completely
        [SerializeField] private float largeMultiplier = 2.0f;    // ~0.6s to melt completely (risky!)

        [Header("Legacy / Compat")]
        [SerializeField] private float maxSinkDepth = 4.2f;
        [SerializeField] private float baseSinkSpeed = 1.35f;
        [SerializeField] private float riseSpeed = 2.1f;

        [Header("Detection & Visuals")]
        [SerializeField] private BoxCollider slabCollider;
        [SerializeField] private Renderer slabRenderer;
        [SerializeField] private ParticleSystem sandParticles;
        [SerializeField] private ParticleSystem reformHintParticles;
        [SerializeField] private Color dissolveEdgeColor = new Color(0.36f, 0.19f, 0.10f, 1f);

        [Header("Audio (3D SFX_World)")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip crumbleClip;
        [SerializeField] private AudioClip reformClip;
        [SerializeField] private float sfxVolume = 0.85f;

        private SlabState _state = SlabState.Intact;
        private Vector3 _restLocalPos;
        private Vector3 _restLocalScale = Vector3.one;
        private float _meltProgress; // 0 = solid intact, 1 = completely dissolved & gone
        private float _stateTimer;
        private float _stepHoldTimer;
        private float _lastOccupiedTime = -10f;
        private float _currentWeightFactor;
        private bool _crumbleSfxPlayed;
        private bool _reformSfxPlayed;
        private readonly List<Material> _runtimeMats = new List<Material>();
        private readonly Collider[] _overlapBuffer = new Collider[12];
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MeltAmountId = Shader.PropertyToID("_MeltAmount");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");

        public SlabState State => _state;
        public float MeltProgress => _meltProgress;
        public bool IsGone => _state == SlabState.Gone;
        public float CurrentSinkDepth => _meltProgress * sinkDropDepth;
        public float MaxSinkDepth => maxSinkDepth;
        public float CurrentWeightFactor => _currentWeightFactor;
        public bool IsOccupied => _currentWeightFactor > 0f;

        public void Configure(
            BoxCollider col,
            Renderer rend,
            ParticleSystem dust,
            float sinkDepth = 4.2f,
            float sinkSpeed = 1.35f,
            float returnSpeed = 2.1f)
        {
            slabCollider = col;
            slabRenderer = rend;
            sandParticles = dust;
            maxSinkDepth = sinkDepth;
            baseSinkSpeed = sinkSpeed;
            riseSpeed = returnSpeed;
        }

        public void ConfigureAudio(AudioSource src, AudioClip crumble, AudioClip reform, ParticleSystem hintDust = null, float volume = 0.85f)
        {
            sfxSource = src;
            crumbleClip = crumble;
            reformClip = reform;
            reformHintParticles = hintDust;
            sfxVolume = volume;
        }

        private void Awake()
        {
            _restLocalPos = transform.localPosition;
            _restLocalScale = transform.localScale;
            if (slabCollider == null) slabCollider = GetComponent<BoxCollider>();
            if (slabRenderer == null) slabRenderer = GetComponentInChildren<Renderer>();

            if (slabRenderer != null && Application.isPlaying)
            {
                SetupDissolveMaterials();
            }
            ApplyMeltVisuals();
        }

        private void SetupDissolveMaterials()
        {
            _runtimeMats.Clear();
            Shader dissolveSh = Shader.Find("PolyAndOlly/Ch3_QuicksandDissolveLit");
            var srcMats = slabRenderer.sharedMaterials;
            var newMats = new Material[srcMats.Length];
            for (int i = 0; i < srcMats.Length; i++)
            {
                Material src = srcMats[i];
                Color baseCol = new Color(0.87f, 0.61f, 0.34f, 1f);
                if (src != null)
                {
                    if (src.HasProperty(BaseColorId)) baseCol = src.GetColor(BaseColorId);
                    else if (src.HasProperty(ColorId)) baseCol = src.GetColor(ColorId);
                }

                Material inst = dissolveSh != null ? new Material(dissolveSh) : (src != null ? new Material(src) : null);
                if (inst != null)
                {
                    inst.name = $"QS_Dissolve_{name}_{i}";
                    if (inst.HasProperty(BaseColorId)) inst.SetColor(BaseColorId, baseCol);
                    else if (inst.HasProperty(ColorId)) inst.SetColor(ColorId, baseCol);
                    if (inst.HasProperty(EdgeColorId)) inst.SetColor(EdgeColorId, dissolveEdgeColor);
                    if (inst.HasProperty(MeltAmountId)) inst.SetFloat(MeltAmountId, 0f);
                    _runtimeMats.Add(inst);
                }
                newMats[i] = inst;
            }
            slabRenderer.sharedMaterials = newMats;
        }

        private void FixedUpdate()
        {
            _currentWeightFactor = (_state == SlabState.Gone) ? 0f : EvaluateOccupantWeight();

            switch (_state)
            {
                case SlabState.Intact:
                    if (_currentWeightFactor > 0f)
                    {
                        _stepHoldTimer += Time.fixedDeltaTime;
                        if (_stepHoldTimer >= Mathf.Max(0f, startMeltDelay))
                        {
                            _stepHoldTimer = 0f;
                            _state = SlabState.Melting;
                            _lastOccupiedTime = Time.time;
                            _crumbleSfxPlayed = false;
                            _reformSfxPlayed = false;
                        }
                    }
                    else
                    {
                        _stepHoldTimer = 0f;
                    }
                    break;

                case SlabState.Melting:
                    if (_currentWeightFactor > 0f)
                    {
                        _lastOccupiedTime = Time.time;
                        if (!_crumbleSfxPlayed)
                        {
                            _crumbleSfxPlayed = true;
                            PlaySfx(crumbleClip, 0.92f);
                        }
                        float meltRate = _currentWeightFactor / Mathf.Max(0.25f, meltDurationNormal);
                        _meltProgress = Mathf.MoveTowards(_meltProgress, 1f, meltRate * Time.fixedDeltaTime);
                        if (_meltProgress >= 1f)
                        {
                            EnterGoneState();
                        }
                    }
                    else if (Time.time - _lastOccupiedTime >= releaseDelay)
                    {
                        // Partially melted slab released before breaking -> smoothly reforms!
                        _state = SlabState.Reforming;
                        _stateTimer = 0f;
                    }
                    break;

                case SlabState.Gone:
                    _stateTimer += Time.fixedDeltaTime;
                    if (reformHintParticles != null)
                    {
                        bool showHint = _stateTimer >= Mathf.Max(0f, respawnDelay - 0.90f);
                        if (showHint && !reformHintParticles.isPlaying) reformHintParticles.Play();
                    }
                    if (_stateTimer >= respawnDelay)
                    {
                        _state = SlabState.Reforming;
                        _stateTimer = 0f;
                        _reformSfxPlayed = false;
                        if (slabRenderer != null) slabRenderer.enabled = true;
                        PlaySfx(reformClip, 0.85f);
                        if (reformHintParticles != null && reformHintParticles.isPlaying)
                            reformHintParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                    break;

                case SlabState.Reforming:
                    if (_currentWeightFactor > 0f && _meltProgress < 0.35f)
                    {
                        // Stepping right onto a mostly reformed slab melts it again!
                        _state = SlabState.Melting;
                        _lastOccupiedTime = Time.time;
                        _crumbleSfxPlayed = false;
                        break;
                    }
                    float reformRate = 1f / Mathf.Max(0.25f, reformDuration);
                    _meltProgress = Mathf.MoveTowards(_meltProgress, 0f, reformRate * Time.fixedDeltaTime);
                    if (_meltProgress <= 0.35f && slabCollider != null && !slabCollider.enabled)
                        slabCollider.enabled = true;
                    if (_meltProgress <= 0.001f)
                    {
                        _meltProgress = 0f;
                        _stepHoldTimer = 0f;
                        _state = SlabState.Intact;
                        _crumbleSfxPlayed = false;
                        if (slabCollider != null) slabCollider.enabled = true;
                        if (slabRenderer != null) slabRenderer.enabled = true;
                    }
                    break;
            }

            ApplyMeltVisuals();
        }

        private void EnterGoneState()
        {
            _state = SlabState.Gone;
            _meltProgress = 1f;
            _stateTimer = 0f;
            _currentWeightFactor = 0f;
            if (slabCollider != null) slabCollider.enabled = false;
            if (slabRenderer != null) slabRenderer.enabled = false;
            if (sandParticles != null)
            {
                sandParticles.Emit(24);
                sandParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private float EvaluateOccupantWeight()
        {
            if (slabCollider == null || !slabCollider.enabled) return 0f;
            Bounds b = slabCollider.bounds;
            Vector3 center = new Vector3(b.center.x, b.max.y + 0.38f, b.center.z);
            Vector3 halfExtents = new Vector3(Mathf.Max(0.2f, b.extents.x * 0.92f), 0.48f, Mathf.Max(0.2f, b.extents.z * 0.92f));
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _overlapBuffer, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

            float weight = 0f;
            PolyController seenPoly = null;
            OllyController seenOlly = null;
            for (int i = 0; i < count; i++)
            {
                Collider c = _overlapBuffer[i];
                if (c == null || c == slabCollider) continue;
                var poly = c.GetComponentInParent<PolyController>();
                if (poly != null && poly != seenPoly)
                {
                    seenPoly = poly;
                    switch (poly.CurrentSizeState)
                    {
                        case PolySizeState.Small: weight += smallMultiplier; break;
                        case PolySizeState.Large: weight += largeMultiplier; break;
                        default: weight += normalMultiplier; break;
                    }
                    continue;
                }
                var olly = c.GetComponentInParent<OllyController>();
                if (olly != null && olly != seenOlly)
                {
                    seenOlly = olly;
                    weight += normalMultiplier;
                }
            }
            return weight;
        }

        private void ApplyMeltVisuals()
        {
            float m = Mathf.Clamp01(_meltProgress);

            if (_state != SlabState.Gone)
            {
                // Sink slightly + shrink/flatten smoothly + gentle crumble shiver while melting
                float xzScale = Mathf.Lerp(1.0f, 0.48f, m * m);
                float yScale = Mathf.Lerp(1.0f, 0.22f, m);
                float drop = m * sinkDropDepth;
                Vector3 jitter = Vector3.zero;
                if (_state == SlabState.Melting)
                {
                    float amp = Mathf.Lerp(0.015f, 0.055f, m);
                    jitter = new Vector3(Mathf.Sin(Time.time * 48f) * amp, 0f, Mathf.Cos(Time.time * 53f) * amp);
                }

                // Pop slightly on final reform frame for tactile juice!
                float pop = (_state == SlabState.Reforming) ? (1.0f + 0.06f * Mathf.Sin((1f - m) * Mathf.PI)) : 1.0f;
                transform.localScale = new Vector3(_restLocalScale.x * xzScale * pop, _restLocalScale.y * yScale, _restLocalScale.z * xzScale * pop);
                transform.localPosition = _restLocalPos + Vector3.down * drop + jitter;
            }

            for (int i = 0; i < _runtimeMats.Count; i++)
            {
                Material mat = _runtimeMats[i];
                if (mat != null && mat.HasProperty(MeltAmountId))
                    mat.SetFloat(MeltAmountId, m);
            }

            if (sandParticles != null)
            {
                bool shouldEmit = _state == SlabState.Melting;
                if (shouldEmit && !sandParticles.isPlaying) sandParticles.Play();
                else if (!shouldEmit && sandParticles.isPlaying) sandParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void PlaySfx(AudioClip clip, float mul)
        {
            if (sfxSource != null && clip != null)
                sfxSource.PlayOneShot(clip, sfxVolume * mul);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _runtimeMats.Count; i++)
                if (_runtimeMats[i] != null) Destroy(_runtimeMats[i]);
        }
    }
}
