using System.Collections.Generic;
using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter3.AdventureObstacles
{
    /// <summary>
    /// Mekanik baru eksklusif Chapter 3 (Arid Canyon): Rakit Batu Pasir Meluncur (Oasis Ferry).
    /// Meluncur mulus bolak-balik di atas rel kuningan/terakota dengan jeda diam singkat di tiap ujung,
    /// membawa pemain menggunakan API bawaan BasePlayerController.SetActivePlatformVelocity.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class SandstoneFerrySlab : MonoBehaviour
    {
        [Header("Shuttle Path")]
        [SerializeField] private Vector3 pointA;
        [SerializeField] private Vector3 pointB;
        [SerializeField] private float cycleDuration = 4.6f;
        [SerializeField] private float dwellDuration = 0.75f;
        [SerializeField] private float phaseOffset = 0f;

        [Header("Carrier & VFX")]
        [SerializeField] private BoxCollider deckCollider;
        [SerializeField] private ParticleSystem slideDustParticles;

        [Header("Audio (3D SFX_World)")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip slideClip;
        [SerializeField] private float sfxVolume = 0.58f;

        private Rigidbody _rb;
        private Vector3 _lastPos;
        private bool _wasMoving;
        private float _currentT;
        private readonly Collider[] _overlapBuffer = new Collider[12];
        private readonly HashSet<BasePlayerController> _riders = new HashSet<BasePlayerController>();

        public float CurrentT => _currentT;
        public Vector3 PointA => pointA;
        public Vector3 PointB => pointB;
        public int CurrentRiderCount => _riders.Count;
        public Vector3 CurrentVelocity { get; private set; }

        public void Configure(
            Vector3 startWorld,
            Vector3 endWorld,
            float cycle = 4.6f,
            float dwell = 0.75f,
            float phase = 0f,
            BoxCollider col = null,
            ParticleSystem dust = null,
            AudioSource audioSrc = null,
            AudioClip slide = null,
            float vol = 0.58f)
        {
            pointA = startWorld;
            pointB = endWorld;
            cycleDuration = cycle;
            dwellDuration = dwell;
            phaseOffset = phase;
            deckCollider = col;
            slideDustParticles = dust;
            sfxSource = audioSrc;
            slideClip = slide;
            sfxVolume = vol;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            if (deckCollider == null) deckCollider = GetComponent<BoxCollider>();
            if (pointA == Vector3.zero && pointB == Vector3.zero)
            {
                pointA = transform.position;
                pointB = transform.position;
            }
            _currentT = EvaluateShuttleT(Time.time + phaseOffset);
            Vector3 startPos = Vector3.Lerp(pointA, pointB, _currentT);
            transform.position = startPos;
            _rb.position = startPos;
            _lastPos = startPos;
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            float nextT = EvaluateShuttleT(Time.time + phaseOffset);
            Vector3 nextPos = Vector3.Lerp(pointA, pointB, nextT);
            Vector3 vel = dt > 1e-5f ? (nextPos - _lastPos) / dt : Vector3.zero;
            bool isMoving = vel.sqrMagnitude > 0.04f;

            _rb.MovePosition(nextPos);
            CurrentVelocity = vel;
            _currentT = nextT;
            _lastPos = nextPos;

            if (isMoving && !_wasMoving)
            {
                if (sfxSource != null && slideClip != null) sfxSource.PlayOneShot(slideClip, sfxVolume);
                if (slideDustParticles != null) slideDustParticles.Emit(12);
            }
            _wasMoving = isMoving;

            if (slideDustParticles != null)
            {
                if (isMoving && !slideDustParticles.isPlaying) slideDustParticles.Play();
                else if (!isMoving && slideDustParticles.isPlaying) slideDustParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            CarryPlayers(vel);
        }

        private float EvaluateShuttleT(float timeSec)
        {
            float cycle = Mathf.Max(1.0f, cycleDuration);
            float dwell = Mathf.Clamp(dwellDuration, 0f, cycle * 0.35f);
            float moveDur = Mathf.Max(0.1f, (cycle - dwell * 2f) * 0.5f);
            float u = Mathf.Repeat(timeSec, cycle);

            if (u < dwell) return 0f;
            if (u < dwell + moveDur)
            {
                float p = (u - dwell) / moveDur;
                return 0.5f - 0.5f * Mathf.Cos(p * Mathf.PI);
            }
            if (u < dwell + moveDur + dwell) return 1f;
            float pBack = (u - (dwell + moveDur + dwell)) / moveDur;
            return 0.5f + 0.5f * Mathf.Cos(pBack * Mathf.PI);
        }

        private void CarryPlayers(Vector3 platformVel)
        {
            _riders.Clear();
            if (deckCollider == null || !deckCollider.enabled) return;

            Bounds b = deckCollider.bounds;
            Vector3 center = new Vector3(b.center.x, b.max.y + 0.45f, b.center.z);
            Vector3 halfExtents = new Vector3(Mathf.Max(0.3f, b.extents.x * 0.96f), 0.55f, Mathf.Max(0.3f, b.extents.z * 0.96f));
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _overlapBuffer, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

            Vector3 horizVel = new Vector3(platformVel.x, 0f, platformVel.z);
            for (int i = 0; i < count; i++)
            {
                Collider c = _overlapBuffer[i];
                if (c == null || c == deckCollider) continue;
                var player = c.GetComponentInParent<BasePlayerController>();
                if (player == null || !_riders.Add(player)) continue;
                player.SetActivePlatformVelocity(horizVel);
            }
        }
    }
}
