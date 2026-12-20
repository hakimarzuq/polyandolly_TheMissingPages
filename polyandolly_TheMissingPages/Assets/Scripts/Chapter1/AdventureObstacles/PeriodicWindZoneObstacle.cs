using System.Collections.Generic;
using TMPro;
using UnityEngine;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Rintangan Zona Angin Periodik Co-op (Obstacle_WindZone).
    /// Mendorong pemain ke samping secara periodik. Jika Poly berubah ke ukuran Raksasa (1.5x),
    /// Poly bertindak sebagai perisai hidup (Windbreaker) yang melindungi Olly bila berdiri di sisinya.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class PeriodicWindZoneObstacle : MonoBehaviour
    {
        [Header("Wind Timing & Force (Editable in Inspector)")]
        [SerializeField] private Vector3 localWindDirection = Vector3.right;
        [SerializeField] private bool alwaysActive = true;
        [Tooltip("Kecepatan dorong konstan angin ke pemain (m/s). Bisa diatur bebas di Inspector.")]
        [SerializeField] private float windPushSpeed = 10.5f;
        [Tooltip("Tambahan gaya akselerasi angin (ForceMode.Acceleration) yang mendorong pemain. Bisa diatur bebas di Inspector.")]
        [SerializeField] private float windForce = 34.0f;
        [SerializeField] private float activeDuration = 3.2f;
        [SerializeField] private float calmDuration = 2.4f;
        [SerializeField] private float phaseOffset = 0f;

        [Header("Windbreaker Shield Tuning")]
        [Tooltip("Jarak maksimal dari Poly Raksasa agar Olly terlindung dari tiupan angin.")]
        [SerializeField] private float shieldRange = 4.2f;
        [Tooltip("Lebar bayangan samping perisai Poly Raksasa.")]
        [SerializeField] private float shieldHalfWidth = 2.2f;

        [Header("Visual Feedback")]
        [SerializeField] private ParticleSystem windParticles;
        [SerializeField] private Renderer windStripeRenderer;
        [SerializeField] private TextMeshPro statusText;
        [SerializeField] private bool useWindSpellSheet = false;
        [SerializeField] private Material customWindSpellMaterial;
        [SerializeField] private List<Transform> sideFanRotors = new List<Transform>();
        [SerializeField] private float sideRotorActiveSpinSpeed = 540f;
        [SerializeField] private float sideRotorCalmSpinSpeed = 75f;

        private BoxCollider _triggerBox;
        private bool _isWindActive = false;
        private AudioSource _windLoopSource;
        private bool _shieldedThisStep = false;
        private Material _windStripeRuntimeMat;
        private readonly Collider[] _overlapBuffer = new Collider[32];
        private readonly RaycastHit[] _sphereCastBuffer = new RaycastHit[16];
        private readonly System.Collections.Generic.HashSet<BasePlayerController> _processedPlayers = new System.Collections.Generic.HashSet<BasePlayerController>();
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");

        public Vector3 LocalWindDirection { get => localWindDirection; set => localWindDirection = value; }
        public float PhaseOffset { get => phaseOffset; set => phaseOffset = value; }
        public bool AlwaysActive { get => alwaysActive; set => alwaysActive = value; }
        public float WindPushSpeed { get => windPushSpeed; set => windPushSpeed = value; }
        public bool UseWindSpellSheet { get => useWindSpellSheet; set => useWindSpellSheet = value; }
        public Material CustomWindSpellMaterial { get => customWindSpellMaterial; set => customWindSpellMaterial = value; }

        public void ConfigureVisuals(ParticleSystem particles, Renderer stripeRend, TextMeshPro label)
        {
            windParticles = particles;
            windStripeRenderer = stripeRend;
            statusText = label;
            RefreshStylizedWindVisuals();
        }

        public void RefreshStylizedWindVisuals(Material windRibbonMat = null, Material paperMeshMat = null, Mesh paperMesh = null)
        {
            if (windParticles == null) return;
            if (_triggerBox == null) _triggerBox = GetComponent<BoxCollider>();
            if (useWindSpellSheet)
            {
                StylizedWindVfxHelper.ConfigureAnimatedWindSpell(
                    windParticles,
                    _triggerBox,
                    localWindDirection,
                    customWindSpellMaterial != null ? customWindSpellMaterial : windRibbonMat);
                return;
            }
            StylizedWindVfxHelper.ConfigureHorizontalWind(
                windParticles,
                _triggerBox,
                localWindDirection,
                windRibbonMat,
                paperMeshMat,
                paperMesh);
        }

        private void Awake()
        {
            _triggerBox = GetComponent<BoxCollider>();
            if (_triggerBox != null) _triggerBox.isTrigger = true;
            if (windStripeRenderer != null && Application.isPlaying)
            {
                _windStripeRuntimeMat = windStripeRenderer.material;
            }

            if (sideFanRotors == null) sideFanRotors = new List<Transform>();
            if (sideFanRotors.Count == 0)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child != null && child.name.StartsWith("CanyonFan_VerticalRotor"))
                    {
                        sideFanRotors.Add(child);
                    }
                }
            }

            _isWindActive = alwaysActive;
            RefreshStylizedWindVisuals();
            UpdateVisualState();
        }

        private void OnDestroy()
        {
            if (_windStripeRuntimeMat != null)
            {
                Destroy(_windStripeRuntimeMat);
                _windStripeRuntimeMat = null;
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.ch1WindZoneLoop != null)
            {
                _windLoopSource = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(gameObject, lib.ch1WindZoneLoop, 0f, 6f, 24f, 1.0f);
                if (_isWindActive && _windLoopSource != null)
                {
                    _windLoopSource.volume = 0.20f;
                    _windLoopSource.Play();
                }
            }
        }

        private void Update()
        {
            bool activeNow;
            if (alwaysActive)
            {
                activeNow = true;
            }
            else
            {
                float cycle = Mathf.Max(0.5f, activeDuration + calmDuration);
                float t = Mathf.Repeat(Time.time + phaseOffset, cycle);
                activeNow = t < activeDuration;
            }

            if (activeNow != _isWindActive)
            {
                _isWindActive = activeNow;
                UpdateVisualState();
            }

            if (_windLoopSource != null)
            {
                float targetVol = !_isWindActive ? 0f : (_shieldedThisStep ? 0.10f : 0.20f);
                if (_isWindActive && !_windLoopSource.isPlaying) _windLoopSource.Play();
                _windLoopSource.volume = Mathf.MoveTowards(_windLoopSource.volume, targetVol, Time.deltaTime * 2.2f);
                if (!_isWindActive && _windLoopSource.volume <= 0.01f && _windLoopSource.isPlaying)
                {
                    _windLoopSource.Stop();
                }
            }

            if (sideFanRotors != null && sideFanRotors.Count > 0)
            {
                float spinSpeed = (_isWindActive ? sideRotorActiveSpinSpeed : sideRotorCalmSpinSpeed) * Time.deltaTime;
                for (int i = 0; i < sideFanRotors.Count; i++)
                {
                    if (sideFanRotors[i] != null)
                    {
                        sideFanRotors[i].Rotate(spinSpeed, 0f, 0f, Space.Self);
                    }
                }
            }
        }

        private void UpdateVisualState()
        {
            if (windParticles != null)
            {
                if (_isWindActive && !windParticles.isPlaying) windParticles.Play(true);
                else if (!_isWindActive && windParticles.isPlaying) windParticles.Stop(true);
            }

            if (windStripeRenderer != null)
            {
                Color c = _isWindActive ? new Color(0.2f, 0.92f, 1.0f, 0.48f) : new Color(0.6f, 0.85f, 0.95f, 0.12f);
                Material mat = Application.isPlaying ? (_windStripeRuntimeMat ?? (_windStripeRuntimeMat = windStripeRenderer.material)) : windStripeRenderer.sharedMaterial;
                if (mat != null)
                {
                    if (mat.HasProperty(BaseColorPropId))
                        mat.SetColor(BaseColorPropId, c);
                    else
                        mat.color = c;
                }
            }

            if (statusText != null)
            {
                statusText.text = _isWindActive
                    ? "<color=#00E5FF>ANGIN KENCANG TERUS-MENERUS!\nPoly Besar (1.5x) Jadi Perisai bagi Olly!</color>"
                    : "<color=#A5D6A7>ANGIN TENANG - Maju!</color>";
            }
        }

        private void FixedUpdate()
        {
            _shieldedThisStep = false;
            if (!_isWindActive || _triggerBox == null) return;

            Vector3 worldDir = transform.TransformDirection(localWindDirection.normalized);
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude > 0.0001f) worldDir.Normalize();

            Vector3 boxCenter = transform.TransformPoint(_triggerBox.center);
            Vector3 halfExtents = Vector3.Scale(_triggerBox.size * 0.5f, transform.lossyScale);

            int hitCount = Physics.OverlapBoxNonAlloc(boxCenter, halfExtents, _overlapBuffer, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            var poly = PolyAndOlly.Core.RuntimeEntityRegistry.GetPoly();

            _processedPlayers.Clear();
            for (int i = 0; i < hitCount; i++)
            {
                var hit = _overlapBuffer[i];
                if (hit == null) continue;
                var player = hit.GetComponent<BasePlayerController>() ?? hit.GetComponentInParent<BasePlayerController>();
                if (player == null) continue;

                if (!_processedPlayers.Add(player)) continue;

                Rigidbody rb = player.RigidbodyComponent ?? player.GetComponent<Rigidbody>();
                if (rb == null) continue;

                if (poly != null && poly.CurrentSizeState == PolySizeState.Large)
                {
                    if (player == poly)
                    {
                        // Poly mode Raksasa (1.5x) 100% kebal dan tidak terseret angin sama sekali
                        player.ClearPlatformVelocity();
                        continue;
                    }

                    if (IsShieldedByLargePoly(player, poly, worldDir))
                    {
                        // Olly terlindung sempurna di balik collider Poly Raksasa
                        _shieldedThisStep = true;
                        player.ClearPlatformVelocity();
                        continue;
                    }
                }

                // Pemain tanpa perisai terseret kuat ke arah tiupan angin
                player.SetActivePlatformVelocity(worldDir * windPushSpeed);
                rb.AddForce(worldDir * windForce, ForceMode.Acceleration);
            }
        }

        private bool IsShieldedByLargePoly(BasePlayerController protectedPlayer, PolyController poly, Vector3 windDir)
        {
            // 1. Cek bayangan posisi di sisi hilir atau menempel di samping Poly 1.5x
            Vector3 toProtected = protectedPlayer.transform.position - poly.transform.position;
            toProtected.y = 0f;

            float alongWind = Vector3.Dot(toProtected, windDir);
            if (alongWind >= -0.8f && alongWind <= shieldRange)
            {
                Vector3 perp = toProtected - (windDir * alongWind);
                if (perp.magnitude <= shieldHalfWidth)
                {
                    return true;
                }
            }

            // 2. Cek langsung apakah tubuh/collider Poly 1.5x menghalangi arah datang angin menuju Olly
            Vector3 castOrigin = protectedPlayer.transform.position + Vector3.up * 0.8f - windDir * shieldRange;
            int hitCount = Physics.SphereCastNonAlloc(castOrigin, 0.75f, windDir, _sphereCastBuffer, shieldRange, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                var col = _sphereCastBuffer[i].collider;
                if (col == null) continue;
                var hitPoly = col.GetComponent<PolyController>() ?? col.GetComponentInParent<PolyController>();
                if (hitPoly == poly)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
