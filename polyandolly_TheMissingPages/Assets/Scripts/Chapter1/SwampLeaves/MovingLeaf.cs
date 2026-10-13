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
    /// Dilengkapi dengan efek/animasi pegas mantul (damped spring bounce + squash & stretch)
    /// saat pemain mendarat atau melompat di atasnya.
    /// </summary>
    [RequireComponent(typeof(Collider))]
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

        private void Awake()
        {
            _startPosition = transform.position;
            _currentPatrolPos = _startPosition;
            _initialScale = transform.localScale;
            _baseSpeed = speed;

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
        }

        private void HandleBridgeWrongStateChanged(bool hasWrong)
        {
            speed = hasWrong ? (_baseSpeed * wrongPlacementSpeedMultiplier) : _baseSpeed;
        }

        private void Update()
        {
            // 1. Horizontal / Axis Patrol Movement
            if (!_isPausing)
            {
                _currentPatrolPos = Vector3.MoveTowards(_currentPatrolPos, _targetPosition, speed * Time.deltaTime);

                if (Vector3.Distance(_currentPatrolPos, _targetPosition) < 0.001f)
                {
                    StartCoroutine(PauseAndReverseRoutine());
                }
            }

            // 2. Spring Physics Simulation for Bounce (Purely Cosmetic)
            if (enableBounce)
            {
                UpdateBouncePhysics();
            }
            else
            {
                _bounceOffsetY = 0f;
            }

            // 3. Apply Final Position & Dynamic Squash & Stretch
            transform.position = _currentPatrolPos + Vector3.up * _bounceOffsetY;

            if (enableBounce)
            {
                // Dynamic Squash & Stretch:
                // Saat daun tertekan ke bawah (Y negatif), daun memipih melebar (squash).
                // Saat daun membal ke atas (Y positif), daun merenggang meninggi (stretch).
                float squashRatio = Mathf.Clamp(_bounceOffsetY / Mathf.Max(0.01f, maxDip), -1.2f, 1.2f);
                float scaleYMod = 1f + squashRatio * 0.4f;
                float scaleXZMod = 1f - squashRatio * 0.2f;

                transform.localScale = new Vector3(
                    _initialScale.x * scaleXZMod,
                    _initialScale.y * scaleYMod,
                    _initialScale.z * scaleXZMod
                );
            }
        }

        private void UpdateBouncePhysics()
        {
            // F = -k * x - c * v
            float springForce = -springStiffness * _bounceOffsetY - springDamping * _bounceVelocityY;
            _bounceVelocityY += springForce * Time.deltaTime;
            _bounceOffsetY += _bounceVelocityY * Time.deltaTime;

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
                // Pastikan player mendarat dari atas permukaan daun
                if (collision.contacts.Length > 0 && collision.contacts[0].normal.y < -0.4f)
                {
                    collision.transform.SetParent(transform, true);

                    // Efek mantul HANYA berupa hiasan visual saat pemain lompat ke daun (mendarat dari atas).
                    // Tidak berpengaruh dengan kemampuan/velocity pemain, dan saat bergerak di daun tidak terjadi apa-apa.
                    if (enableBounce)
                    {
                        TriggerBounce(landImpactStrength);
                    }
                }
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (IsPlayer(collision.gameObject))
            {
                if (collision.transform.parent == transform)
                {
                    collision.transform.SetParent(null, true);
                }
            }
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
