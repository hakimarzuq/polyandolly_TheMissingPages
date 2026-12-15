using System.Collections.Generic;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter3.AdventureObstacles
{
    /// <summary>
    /// Mekanik eksklusif Chapter 3 (Arid Canyon): Pilar Gelombang Angin Pasir.
    /// Melakukan telegraph hisapan pasir lalu memancarkan cincin angin coklat berputar ("WUSHH!").
    /// Pemain melompat (Jump / Double Jump) untuk melewatinya; bila tersenggol benar-benar terpental jauh
    /// melayang ke belakang melalui BasePlayerController.ApplyKnockback.
    /// </summary>
    [DisallowMultipleComponent]
    public class RuinShockwavePillar : MonoBehaviour
    {
        public enum PulseState { Cooldown, Telegraph, Expanding }

        [Header("Timing")]
        [SerializeField] private float cycleDuration = 3.2f;
        [SerializeField] private float telegraphDuration = 0.85f;
        [SerializeField] private float phaseOffset = 0f;

        [Header("Shockwave Wind Ring")]
        [SerializeField] private float ringExpandSpeed = 5.2f;
        [SerializeField] private float maxRadius = 8.5f;
        [SerializeField] private float ringThickness = 0.72f;
        [SerializeField] private float ringHeight = 1.15f;
        [SerializeField] private float ringSpinSpeed = 260f;
        [SerializeField] private float floorYOffset = 0.0f;

        [Header("Real Knockback")]
        [SerializeField] private float knockbackSpeed = 12.5f;
        [SerializeField] private float knockbackHop = 6.2f;
        [SerializeField] private float knockbackLockDuration = 0.42f;

        [Header("Visual References")]
        [SerializeField] private Transform orbVisual;
        [SerializeField] private Renderer orbRenderer;
        [SerializeField] private Transform ringVisual;
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private ParticleSystem ringDustParticles;
        [SerializeField] private ParticleSystem ringStreakParticles;
        [SerializeField] private ParticleSystem telegraphParticles;
        [SerializeField] private ParticleSystem hitDustParticles;

        [Header("Audio (3D SFX_World)")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip chargeClip;
        [SerializeField] private AudioClip whooshClip;
        [SerializeField] private AudioClip hitClip;
        [SerializeField] private float sfxVolume = 0.88f;

        private PulseState _state = PulseState.Cooldown;
        private float _timer;
        private float _currentRadius;
        private float _ringSpinAngle;
        private Vector3 _orbRestScale = Vector3.one;
        private Vector3 _orbRestLocalPos;
        private Material _orbMat;
        private Material _ringMat;
        private Mesh _ringMesh;
        private bool _chargePlayed;
        private readonly HashSet<BasePlayerController> _hitThisPulse = new HashSet<BasePlayerController>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public PulseState CurrentState => _state;
        public float CurrentRadius => _currentRadius;
        public float MaxRadius => maxRadius;
        public float KnockbackSpeed => knockbackSpeed;
        public int HitCount { get; private set; }

        public void Configure(
            Transform orb,
            Renderer orbRend,
            Transform ring,
            Renderer ringRend,
            float speed,
            float radius,
            float cycle,
            float phase,
            float telegraph = 0.85f)
        {
            orbVisual = orb;
            orbRenderer = orbRend;
            ringVisual = ring;
            ringRenderer = ringRend;
            ringExpandSpeed = speed;
            maxRadius = radius;
            cycleDuration = cycle;
            phaseOffset = phase;
            telegraphDuration = telegraph;
        }

        public void ConfigureVfx(ParticleSystem dustRing, ParticleSystem streakRing, ParticleSystem telegraphSwirl, ParticleSystem hitBurst, Texture2D windRingTex = null)
        {
            ringDustParticles = dustRing;
            ringStreakParticles = streakRing;
            telegraphParticles = telegraphSwirl;
            hitDustParticles = hitBurst;
            if (windRingTex != null && ringRenderer != null && ringRenderer.sharedMaterial != null)
            {
                var m = ringRenderer.sharedMaterial;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", windRingTex);
                m.mainTexture = windRingTex;
            }
        }

        public void ConfigureAudio(AudioSource src, AudioClip charge, AudioClip whoosh, AudioClip hit, float volume = 0.88f)
        {
            sfxSource = src;
            chargeClip = charge;
            whooshClip = whoosh;
            hitClip = hit;
            sfxVolume = volume;
        }

        private void Awake()
        {
            if (orbVisual != null)
            {
                _orbRestScale = orbVisual.localScale;
                _orbRestLocalPos = orbVisual.localPosition;
            }
            if (ringVisual != null && ringVisual.TryGetComponent<MeshFilter>(out var mf))
            {
                _ringMesh = BuildSwirlingWindRingMesh(48);
                mf.sharedMesh = _ringMesh;
            }
            if (Application.isPlaying)
            {
                if (orbRenderer != null && orbRenderer.sharedMaterial != null)
                {
                    _orbMat = new Material(orbRenderer.sharedMaterial);
                    orbRenderer.material = _orbMat;
                }
                if (ringRenderer != null && ringRenderer.sharedMaterial != null)
                {
                    _ringMat = new Material(ringRenderer.sharedMaterial);
                    ringRenderer.material = _ringMat;
                }
            }
            _timer = Mathf.Repeat(phaseOffset, Mathf.Max(0.5f, cycleDuration));
            if (ringVisual != null) ringVisual.gameObject.SetActive(false);
            StopIfPlaying(ringDustParticles);
            StopIfPlaying(ringStreakParticles);
            StopIfPlaying(telegraphParticles);
        }

        /// <summary>
        /// Builds a thick UV-mapped swirling wind ring combining a flat disc band AND a raised outer wall skirt
        /// so the brown wind wave reads unmistakably from both low 3rd-person and high camera angles.
        /// </summary>
        private static Mesh BuildSwirlingWindRingMesh(int segments)
        {
            var mesh = new Mesh { name = "Ch3_WindShockwaveRing_Mesh" };
            var verts = new Vector3[segments * 4];
            var uvs = new Vector2[segments * 4];
            var tris = new int[segments * 12];

            const float rInner = 0.56f;
            const float rMid = 0.90f;
            const float rOuter = 0.99f;
            const float hMid = 0.24f;
            const float hOuter = 0.52f;

            for (int i = 0; i < segments; i++)
            {
                float ang = (i / (float)segments) * Mathf.PI * 2f;
                float cx = Mathf.Cos(ang);
                float sz = Mathf.Sin(ang);

                // Inner low lip
                int v0 = i * 4;
                verts[v0] = new Vector3(cx * rInner, 0.02f, sz * rInner);
                uvs[v0] = new Vector2(0.5f + cx * rInner * 0.5f, 0.5f + sz * rInner * 0.5f);

                // Mid flared crest (gives real wind-wall thickness!)
                verts[v0 + 1] = new Vector3(cx * rMid, hMid, sz * rMid);
                uvs[v0 + 1] = new Vector2(0.5f + cx * rMid * 0.5f, 0.5f + sz * rMid * 0.5f);

                // Upper outer swirling veil lip
                verts[v0 + 2] = new Vector3(cx * rOuter, hOuter, sz * rOuter);
                uvs[v0 + 2] = new Vector2(0.5f + cx * rOuter * 0.5f, 0.5f + sz * rOuter * 0.5f);

                // Ground grazing trailing lip
                verts[v0 + 3] = new Vector3(cx * rMid, 0.0f, sz * rMid);
                uvs[v0 + 3] = new Vector2(0.5f + cx * rOuter * 0.49f, 0.5f + sz * rOuter * 0.49f);

                int next = ((i + 1) % segments) * 4;
                int t = i * 12;

                // Inner flat slope (v0 -> v1)
                tris[t + 0] = v0;     tris[t + 1] = next + 1; tris[t + 2] = v0 + 1;
                tris[t + 3] = v0;     tris[t + 4] = next;     tris[t + 5] = next + 1;
                // Raised swirling wind wall (v1 -> v2)
                tris[t + 6] = v0 + 1; tris[t + 7] = next + 2; tris[t + 8] = v0 + 2;
                tris[t + 9] = v0 + 1; tris[t + 10] = next + 1; tris[t + 11] = next + 2;
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void FixedUpdate()
        {
            switch (_state)
            {
                case PulseState.Cooldown:
                    _timer += Time.fixedDeltaTime;
                    if (_timer >= Mathf.Max(0.4f, cycleDuration - telegraphDuration))
                    {
                        _state = PulseState.Telegraph;
                        _timer = 0f;
                        _chargePlayed = false;
                        if (telegraphParticles != null && !telegraphParticles.isPlaying) telegraphParticles.Play();
                    }
                    UpdateIdleVisuals();
                    break;

                case PulseState.Telegraph:
                    _timer += Time.fixedDeltaTime;
                    if (!_chargePlayed)
                    {
                        _chargePlayed = true;
                        PlaySfx(chargeClip, 0.72f);
                    }
                    float tp = Mathf.Clamp01(_timer / Mathf.Max(0.1f, telegraphDuration));
                    UpdateTelegraphVisuals(tp);
                    if (_timer >= telegraphDuration)
                    {
                        StartPulse();
                    }
                    break;

                case PulseState.Expanding:
                    _currentRadius += ringExpandSpeed * Time.fixedDeltaTime;
                    _ringSpinAngle += ringSpinSpeed * Time.fixedDeltaTime;
                    UpdateRingVisuals();
                    CheckRingHits();
                    if (_currentRadius >= maxRadius)
                    {
                        _state = PulseState.Cooldown;
                        _timer = 0f;
                        if (ringVisual != null) ringVisual.gameObject.SetActive(false);
                        StopIfPlaying(ringDustParticles);
                        StopIfPlaying(ringStreakParticles);
                    }
                    break;
            }
        }

        public void TriggerPulseNow()
        {
            StartPulse();
        }

        private void StartPulse()
        {
            _state = PulseState.Expanding;
            _currentRadius = 1.45f;
            _hitThisPulse.Clear();
            StopIfPlaying(telegraphParticles);
            if (orbVisual != null)
            {
                orbVisual.localScale = _orbRestScale;
                orbVisual.localPosition = _orbRestLocalPos;
            }
            SetMatColor(_orbMat, new Color(0.95f, 0.68f, 0.30f, 1f));
            if (ringVisual != null) ringVisual.gameObject.SetActive(true);
            PlaySfx(whooshClip, 1.0f);
            UpdateRingVisuals();
            if (ringDustParticles != null) { ringDustParticles.Play(); EmitRingDust(24); }
            if (ringStreakParticles != null) ringStreakParticles.Play();
        }

        private void CheckRingHits()
        {
            var players = RuntimeEntityRegistry.GetPlayers();
            Vector3 origin = transform.position;
            float floorY = origin.y + floorYOffset;

            for (int i = 0; i < players.Count; i++)
            {
                BasePlayerController p = players[i];
                if (p == null || _hitThisPulse.Contains(p)) continue;

                Vector3 pPos = p.transform.position;
                Vector3 delta = new Vector3(pPos.x - origin.x, 0f, pPos.z - origin.z);
                float dist = delta.magnitude;
                float feetY = p.groundCheck != null ? p.groundCheck.position.y : pPos.y;

                if (Mathf.Abs(dist - _currentRadius) <= ringThickness && feetY < floorY + ringHeight)
                {
                    _hitThisPulse.Add(p);
                    HitCount++;
                    Vector3 pushDir = dist > 0.05f ? delta / dist : transform.forward;
                    Vector3 launch = pushDir * knockbackSpeed + Vector3.up * knockbackHop;
                    p.ApplyKnockback(launch, knockbackLockDuration);
                    PlaySfx(hitClip, 0.95f);

                    if (hitDustParticles != null)
                    {
                        hitDustParticles.transform.position = pPos + Vector3.up * 0.55f;
                        hitDustParticles.Emit(18);
                    }
                }
            }
        }

        private void EmitRingDust(int count)
        {
            if (ringDustParticles == null) return;
            var shape = ringDustParticles.shape;
            shape.radius = Mathf.Max(0.8f, _currentRadius * 0.90f);
            ringDustParticles.Emit(count);
        }

        private void UpdateIdleVisuals()
        {
            if (orbVisual != null)
            {
                orbVisual.localScale = _orbRestScale;
                orbVisual.localPosition = _orbRestLocalPos + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.08f);
            }
            SetMatColor(_orbMat, new Color(0.95f, 0.68f, 0.24f, 1f));
        }

        private void UpdateTelegraphVisuals(float t)
        {
            if (orbVisual != null)
            {
                float s = 1f + 0.44f * t;
                orbVisual.localScale = _orbRestScale * s;
                orbVisual.localPosition = _orbRestLocalPos + Vector3.up * (0.55f * Mathf.Sin(t * Mathf.PI));
            }
            SetMatColor(_orbMat, Color.Lerp(new Color(0.95f, 0.68f, 0.24f, 1f), new Color(0.86f, 0.34f, 0.14f, 1f), t));
        }

        private void UpdateRingVisuals()
        {
            if (ringVisual == null) return;
            ringVisual.localPosition = new Vector3(0f, floorYOffset + 0.22f, 0f);
            ringVisual.localRotation = Quaternion.Euler(0f, _ringSpinAngle, 0f);
            ringVisual.localScale = new Vector3(_currentRadius, 1f, _currentRadius);

            float u = Mathf.Clamp01(_currentRadius / Mathf.Max(0.1f, maxRadius));
            float alpha = Mathf.Lerp(0.96f, 0.0f, u * u);
            // Warm earthy desert brown wind tint (multiplies Tex_Ch3_WindRingStreak.png!)
            SetMatColor(_ringMat, new Color(0.94f, 0.78f, 0.62f, alpha));

            if (ringDustParticles != null)
            {
                var sh = ringDustParticles.shape;
                sh.radius = Mathf.Max(0.8f, _currentRadius * 0.90f);
            }
            if (ringStreakParticles != null)
            {
                var sh = ringStreakParticles.shape;
                sh.radius = Mathf.Max(0.8f, _currentRadius * 0.88f);
            }
        }

        private void PlaySfx(AudioClip clip, float mul)
        {
            if (sfxSource != null && clip != null)
                sfxSource.PlayOneShot(clip, sfxVolume * mul);
        }

        private static void StopIfPlaying(ParticleSystem ps)
        {
            if (ps != null && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private static void SetMatColor(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, c);
            else if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        }

        private void OnDestroy()
        {
            if (_orbMat != null) Destroy(_orbMat);
            if (_ringMat != null) Destroy(_ringMat);
            if (_ringMesh != null) Destroy(_ringMesh);
        }
    }
}
