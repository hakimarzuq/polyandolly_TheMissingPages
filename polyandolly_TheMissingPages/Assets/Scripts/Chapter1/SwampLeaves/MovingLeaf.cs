using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter1.SwampLeaves
{
    public enum MovementAxis
    {
        X,
        Y,
        Z
    }

    /// <summary>
    /// Daun rawa yang bergerak bolak-balik pada sumbu tertentu (X atau Z).
    /// Menggunakan Kinematic Rigidbody dan sistem Platform Carriage (injeksi delta posisi)
    /// sehingga pemain menempel kokoh (sticky) dan melangkah dengan ringan tanpa gesekan berat.
    /// Dilengkapi dengan efek visual mantul pegas (damped spring bounce) saat mendarat.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class MovingLeaf : MonoBehaviour
    {
        [Header("Movement Settings")]
        [Tooltip("Sumbu pergerakan daun (X = kiri-kanan, Z = maju-mundur).")]
        [SerializeField] private MovementAxis movementAxis = MovementAxis.Z;

        [Tooltip("Jarak tempuh bolak-balik dari titik awal.")]
        [SerializeField] private float moveDistance = 4f;

        [Tooltip("Kecepatan pergerakan.")]
        [SerializeField] private float speed = 2.5f;

        [Tooltip("Waktu jeda (detik) saat mencapai ujung lintasan sebelum berbalik arah.")]
        [SerializeField] private float pauseAtEnds = 0.5f;

        [Tooltip("Arah mulai bergerak (1 = positif, -1 = negatif).")]
        [SerializeField] private float startDirection = 1f;

        [Header("Bounce & Spring Animation (Efek Mantul Visual Murni)")]
        [Tooltip("Aktifkan animasi mantul (hiasan visual murni) saat pemain lompat/mendarat ke daun.")]
        [SerializeField] private bool enableBounce = true;

        [Tooltip("Kekakuan pegas (semakin tinggi, getaran mantul semakin cepat).")]
        [SerializeField] private float springStiffness = 120f;

        [Tooltip("Peredaman pegas (semakin tinggi, ayunan mantul semakin cepat berhenti tenang).")]
        [SerializeField] private float springDamping = 12f;

        [Tooltip("Kekuatan hentakan visual ke bawah saat pemain mendarat ke daun.")]
        [SerializeField] private float landImpactStrength = 0.35f;

        [Tooltip("Batas maksimal penurunan daun saat tertekan ke bawah.")]
        [SerializeField] private float maxDip = 0.40f;

        [Tooltip("Batas maksimal lonjakan daun ke atas saat memantul.")]
        [SerializeField] private float maxRebound = 0.25f;

        [Header("Bridge Puzzle Reaction")]
        [Tooltip("Pengali kecepatan pergerakan daun jika pemain salah memasukkan geometri di jembatan.")]
        [SerializeField] private float wrongPlacementSpeedMultiplier = 2.5f;

        [Header("Audio Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip bounceSound;

        // Components & Physics
        private Rigidbody _rb;
        private Collider _collider;
        private static PhysicsMaterial _frictionlessMaterial;

        // Movement variables
        private Vector3 _startPosition;
        private Vector3 _endPosition;
        private Vector3 _targetPosition;
        private Vector3 _currentPatrolPos;
        private float _baseSpeed;
        private bool _isPausing;

        // Bounce spring simulation variables (Pure Visual Decoration)
        private Vector3 _initialScale;
        private float _bounceOffsetY = 0f;
        private float _bounceVelocityY = 0f;
        private float _lastBounceTime = -1f;

        // Active riders on this platform
        private readonly HashSet<Rigidbody> _riders = new HashSet<Rigidbody>();
        private readonly List<Rigidbody> _ridersToRemove = new List<Rigidbody>();
        private readonly Collider[] _overlapBuffer = new Collider[16];

        public MovementAxis Axis => movementAxis;
        public float MoveDistance => moveDistance;
        public float CurrentSpeed => speed;
        public bool HasRiders => _riders.Count > 0;
        public int RiderCount => _riders.Count;

        private void Awake()
        {
            _startPosition = transform.position;
            _currentPatrolPos = _startPosition;
            _initialScale = transform.localScale;
            _baseSpeed = speed;

            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            _collider = GetComponent<Collider>();
            if (_collider != null)
            {
                if (_frictionlessMaterial == null)
                {
                    _frictionlessMaterial = new PhysicsMaterial("FrictionlessLeafMaterial")
                    {
                        dynamicFriction = 0f,
                        staticFriction = 0f,
                        frictionCombine = PhysicsMaterialCombine.Minimum,
                        bounciness = 0f,
                        bounceCombine = PhysicsMaterialCombine.Minimum
                    };
                }
                _collider.sharedMaterial = _frictionlessMaterial;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            Vector3 directionVector = Vector3.zero;
            switch (movementAxis)
            {
                case MovementAxis.X:
                    directionVector = Vector3.right * moveDistance * startDirection;
                    break;
                case MovementAxis.Y:
                    directionVector = Vector3.up * moveDistance * startDirection;
                    break;
                case MovementAxis.Z:
                    directionVector = Vector3.forward * moveDistance * startDirection;
                    break;
            }

            _endPosition = _startPosition + directionVector;
            _targetPosition = _endPosition;
        }

        private void OnEnable()
        {
            Chapter1.BridgePatching.BrokenBridgeManager.OnWrongPlacementStateChanged += HandleBridgeWrongStateChanged;
            if (Chapter1.BridgePatching.BrokenBridgeManager.Instance != null)
            {
                HandleBridgeWrongStateChanged(Chapter1.BridgePatching.BrokenBridgeManager.Instance.HasWrongPlacement);
            }
        }

        private void OnDisable()
        {
            Chapter1.BridgePatching.BrokenBridgeManager.OnWrongPlacementStateChanged -= HandleBridgeWrongStateChanged;
            _riders.Clear();
        }

        private void HandleBridgeWrongStateChanged(bool hasWrong)
        {
            speed = hasWrong ? (_baseSpeed * wrongPlacementSpeedMultiplier) : _baseSpeed;
        }

        private void FixedUpdate()
        {
            Vector3 oldPatrolPos = _currentPatrolPos;

            // 1. Horizontal / Axis Patrol Movement
            if (!_isPausing)
            {
                _currentPatrolPos = Vector3.MoveTowards(_currentPatrolPos, _targetPosition, speed * Time.fixedDeltaTime);

                if (Vector3.Distance(_currentPatrolPos, _targetPosition) < 0.001f)
                {
                    StartCoroutine(PauseAndReverseRoutine());
                }
            }

            Vector3 patrolDelta = _currentPatrolPos - oldPatrolPos;

            // 2. Spring Physics Simulation for Bounce (Purely Cosmetic)
            if (enableBounce)
            {
                UpdateBouncePhysics(Time.fixedDeltaTime);
            }
            else
            {
                _bounceOffsetY = 0f;
            }

            // 3. Move Kinematic Platform Body & Synchronize Transform & Collider Bounds
            Vector3 newWorldPos = _currentPatrolPos + Vector3.up * _bounceOffsetY;
            transform.position = newWorldPos;
            if (_rb != null)
            {
                _rb.position = newWorldPos;
            }

            // Proactive Rider Detection above the leaf surface to ensure sticky tracking even across bounces
            float halfRadius = Mathf.Max(_initialScale.x, _initialScale.z) * 0.85f;
            Vector3 checkCenter = transform.position + Vector3.up * 0.4f;
            int hitCount = Physics.OverlapBoxNonAlloc(checkCenter, new Vector3(halfRadius, 0.45f, halfRadius), _overlapBuffer, transform.rotation);
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _overlapBuffer[i];
                if (hit != null && IsPlayer(hit.gameObject))
                {
                    var pRb = hit.attachedRigidbody;
                    if (pRb != null && pRb.position.y >= transform.position.y - 0.2f)
                    {
                        _riders.Add(pRb);
                    }
                }
            }

            // 4. Platform Carriage: Carry Riders Firmly and Smoothly
            if (patrolDelta.sqrMagnitude > 0f && _riders.Count > 0)
            {
                _ridersToRemove.Clear();
                foreach (var rider in _riders)
                {
                    if (rider == null || rider.isKinematic)
                    {
                        _ridersToRemove.Add(rider);
                        continue;
                    }

                    // Check bounds to ensure rider is still standing on the leaf
                    Vector3 diff = rider.position - transform.position;
                    float horizDistSq = (diff.x * diff.x) + (diff.z * diff.z);
                    float maxRadius = Mathf.Max(_initialScale.x, _initialScale.z) * 0.85f;

                    if (horizDistSq > maxRadius * maxRadius || diff.y < -0.3f || diff.y > 2.5f)
                    {
                        _ridersToRemove.Add(rider);
                        continue;
                    }

                    // Impart horizontal platform displacement directly to player body
                    rider.position += patrolDelta;
                    rider.transform.position += patrolDelta;
                }

                for (int i = 0; i < _ridersToRemove.Count; i++)
                {
                    _riders.Remove(_ridersToRemove[i]);
                }
            }
        }

        private void UpdateBouncePhysics(float dt)
        {
            // F = -k * x - c * v
            float springForce = -springStiffness * _bounceOffsetY - springDamping * _bounceVelocityY;
            _bounceVelocityY += springForce * dt;
            _bounceOffsetY += _bounceVelocityY * dt;

            _bounceOffsetY = Mathf.Clamp(_bounceOffsetY, -maxDip, maxRebound);

            // Settle threshold to avoid micro-jitter
            if (Mathf.Abs(_bounceOffsetY) < 0.0005f && Mathf.Abs(_bounceVelocityY) < 0.005f)
            {
                _bounceOffsetY = 0f;
                _bounceVelocityY = 0f;
            }
        }

        /// <summary>
        /// Memicu animasi mantul pada daun dengan kekuatan impuls tertentu.
        /// </summary>
        public void TriggerBounce(float impactStrength)
        {
            // Berikan impuls ke bawah untuk memulai ayunan pegas mantul
            _bounceVelocityY -= impactStrength * 8f;

            PlayBounceSound();
        }

        private void PlayBounceSound()
        {
            if (audioSource != null && bounceSound != null)
            {
                audioSource.PlayOneShot(bounceSound);
            }
        }

        private IEnumerator PauseAndReverseRoutine()
        {
            _isPausing = true;

            if (pauseAtEnds > 0f)
            {
                yield return new WaitForSeconds(pauseAtEnds);
            }

            // Ganti target ke ujung yang berlawanan
            _targetPosition = (_targetPosition == _endPosition) ? _startPosition : _endPosition;
            _isPausing = false;
        }

        // --- STICKY PLATFORM & BOUNCE TRIGGER LOGIC ---
        private void OnCollisionEnter(Collision collision)
        {
            if (IsPlayer(collision.gameObject))
            {
                RegisterRider(collision);

                // Efek mantul saat mendarat pertama kali (debounce 0.25s agar tidak berulang saat jalan)
                if (enableBounce && Time.time - _lastBounceTime > 0.25f)
                {
                    if (collision.contacts.Length > 0 && (collision.contacts[0].normal.y < -0.3f || collision.transform.position.y > transform.position.y))
                    {
                        _lastBounceTime = Time.time;
                        TriggerBounce(landImpactStrength);
                    }
                }
            }
        }

        private void OnCollisionStay(Collision collision)
        {
            if (IsPlayer(collision.gameObject))
            {
                RegisterRider(collision);
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (IsPlayer(collision.gameObject))
            {
                var rb = collision.rigidbody ?? collision.gameObject.GetComponentInParent<Rigidbody>();
                if (rb != null)
                {
                    _riders.Remove(rb);
                }
            }
        }

        private void RegisterRider(Collision collision)
        {
            var playerRb = collision.rigidbody ?? collision.gameObject.GetComponentInParent<Rigidbody>();
            if (playerRb != null)
            {
                // Pastikan kaki pemain berada di atas daun
                if (playerRb.position.y >= transform.position.y - 0.2f)
                {
                    _riders.Add(playerRb);
                }
            }
        }

        public void AddRiderDirect(Rigidbody riderRb)
        {
            if (riderRb != null) _riders.Add(riderRb);
        }

        public void RemoveRiderDirect(Rigidbody riderRb)
        {
            if (riderRb != null) _riders.Remove(riderRb);
        }

        private bool IsPlayer(GameObject obj)
        {
            return obj.CompareTag("Player") || obj.transform.root.CompareTag("Player");
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 start = Application.isPlaying ? _startPosition : transform.position;
            Vector3 dir = Vector3.zero;

            switch (movementAxis)
            {
                case MovementAxis.X: dir = Vector3.right * moveDistance * startDirection; break;
                case MovementAxis.Y: dir = Vector3.up * moveDistance * startDirection; break;
                case MovementAxis.Z: dir = Vector3.forward * moveDistance * startDirection; break;
            }

            Vector3 end = start + dir;

            Gizmos.color = Color.green;
            Gizmos.DrawLine(start, end);
            Gizmos.DrawWireSphere(start, 0.3f);
            Gizmos.DrawWireSphere(end, 0.3f);
        }
    }
}
