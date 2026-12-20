using System.Collections.Generic;
using TMPro;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Rakit penyeberangan Zona 2 yang bergerak ke seberang ketika Poly & Olly berada di atasnya bersamaan.
    /// Memakai Platform Carriage di FixedUpdate agar karakter menempel stabil.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(Rigidbody))]
    public class CoopMovingRaft : MonoBehaviour
    {
        [SerializeField] private Vector3 endOffset = new Vector3(0f, 0f, 18f);
        [SerializeField] private float speed = 4.0f;
        [SerializeField] private float endPauseSeconds = 2.5f;
        [SerializeField] private TextMeshPro raftLabel;

        [Header("Departure Rules (Inspector)")]
        [Tooltip("Jika aktif, cukup 1 pemain yang naik untuk memulai hitungan mundur keberangkatan.")]
        [SerializeField] private bool allowSinglePlayerDeparture = true;
        [Tooltip("Delay (detik) sebelum rakit berangkat ketika baru ada 1 pemain di atasnya.")]
        [SerializeField] private float singlePlayerDepartDelaySeconds = 5.0f;
        [Tooltip("Jika kedua pemain sudah naik bersamaan, rakit langsung berangkat tanpa menunggu sisa delay.")]
        [SerializeField] private bool departImmediatelyWhenBothBoard = true;

        private Rigidbody _rb;
        private Vector3 _startPos;
        private Vector3 _endPos;
        private Vector3 _targetPos;
        private bool _isWaitingAtEnd = false;
        private float _waitTimer = 0f;
        private float _soloWaitTimer = 0f;
        private bool _journeyActive = false;
        private readonly HashSet<BasePlayerController> _riders = new HashSet<BasePlayerController>();
        private readonly HashSet<BasePlayerController> _prevRiders = new HashSet<BasePlayerController>();
        private AudioSource _waterLoopSource;

        public void Configure(Vector3 offset, float moveSpeed, TextMeshPro label)
        {
            endOffset = offset;
            speed = moveSpeed;
            raftLabel = label;
        }

        private void Awake()
        {
            _startPos = transform.position;
            _endPos = _startPos + endOffset;
            _targetPos = _endPos;

            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void FixedUpdate()
        {
            DetectRiders();

            if (!_journeyActive)
            {
                int count = CountDistinctPlayersOnBoard(out bool hasPoly, out bool hasOlly);
                bool bothOnBoard = hasPoly && hasOlly;
                bool shouldDepart = false;

                if (bothOnBoard && departImmediatelyWhenBothBoard)
                {
                    _soloWaitTimer = 0f;
                    shouldDepart = true;
                }
                else if (allowSinglePlayerDeparture ? count >= 1 : bothOnBoard)
                {
                    _soloWaitTimer += Time.fixedDeltaTime;
                    float delay = Mathf.Max(0f, singlePlayerDepartDelaySeconds);
                    if (_soloWaitTimer >= delay)
                    {
                        _soloWaitTimer = 0f;
                        shouldDepart = true;
                    }
                    else if (raftLabel != null)
                    {
                        int secs = Mathf.Max(1, Mathf.CeilToInt(delay - _soloWaitTimer));
                        raftLabel.text = $"<color=#FFF176>BERANGKAT {secs}s ({count}/2)</color>";
                    }
                }
                else
                {
                    _soloWaitTimer = 0f;
                    if (raftLabel != null)
                    {
                        raftLabel.text = allowSinglePlayerDeparture
                            ? $"<color=#FFF176>NAIK RAKIT ({count}/2)</color>"
                            : $"<color=#FFF176>NAIK BERDUA ({count}/2)</color>";
                    }
                }

                if (shouldDepart)
                {
                    if (raftLabel != null) raftLabel.text = "<color=#7CFF6B>BERANGKAT!</color>";
                    _journeyActive = true;
                    if (Application.isPlaying)
                    {
                        var lib = PolyAndOlly.Audio.AudioManager.Library;
                        lib?.sharedCircleZoneLock?.PlayAt(transform.position, 0.78f);
                        if (_waterLoopSource == null && lib != null && lib.ch1RaftWaterLoop != null)
                        {
                            _waterLoopSource = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(gameObject, lib.ch1RaftWaterLoop, 0.55f, 3f, 20f, 0.88f);
                        }
                        if (_waterLoopSource != null && !_waterLoopSource.isPlaying) _waterLoopSource.Play();
                    }
                }
                else
                {
                    if (_waterLoopSource != null && _waterLoopSource.isPlaying) _waterLoopSource.Stop();
                    ClearAllRiderVelocities();
                    return;
                }
            }

            if (_isWaitingAtEnd)
            {
                if (_waterLoopSource != null && _waterLoopSource.isPlaying) _waterLoopSource.Stop();
                ClearAllRiderVelocities();
                _waitTimer += Time.fixedDeltaTime;
                if (_waitTimer >= endPauseSeconds)
                {
                    _isWaitingAtEnd = false;
                    _waitTimer = 0f;
                    _targetPos = (_targetPos == _endPos) ? _startPos : _endPos;
                    if (_targetPos == _endPos)
                    {
                        _journeyActive = false;
                        _soloWaitTimer = 0f;
                    }
                    else if (_waterLoopSource != null && !_waterLoopSource.isPlaying)
                    {
                        _waterLoopSource.Play();
                    }
                }
                return;
            }

            Vector3 prev = _rb.position;
            Vector3 next = Vector3.MoveTowards(prev, _targetPos, speed * Time.fixedDeltaTime);
            Vector3 delta = next - prev;

            _rb.MovePosition(next);

            Vector3 platformVel = Time.fixedDeltaTime > 0.0001f ? (delta / Time.fixedDeltaTime) : Vector3.zero;
            foreach (var p in _riders)
            {
                if (p != null)
                {
                    p.SetActivePlatformVelocity(platformVel);
                }
            }

            if (Vector3.Distance(next, _targetPos) < 0.02f)
            {
                _isWaitingAtEnd = true;
                _waitTimer = 0f;
                ClearAllRiderVelocities();
            }
        }

        private void ClearAllRiderVelocities()
        {
            foreach (var p in _riders)
            {
                if (p != null && p.ActivePlatformVelocity.sqrMagnitude > 0.001f)
                {
                    p.SetActivePlatformVelocity(Vector3.zero);
                }
            }
        }

        private readonly Collider[] _overlapBuffer = new Collider[16];

        private void DetectRiders()
        {
            _prevRiders.Clear();
            foreach (var p in _riders) _prevRiders.Add(p);

            _riders.Clear();
            Vector3 half = new Vector3(3.2f, 1.4f, 3.2f);
            int hitCount = Physics.OverlapBoxNonAlloc(transform.position + Vector3.up * 0.9f, half, _overlapBuffer, transform.rotation);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = _overlapBuffer[i];
                if (hit == null) continue;
                var p = hit.GetComponent<BasePlayerController>() ?? hit.GetComponentInParent<BasePlayerController>();
                if (p != null)
                {
                    _riders.Add(p);
                }
            }

            foreach (var oldP in _prevRiders)
            {
                if (oldP != null && !_riders.Contains(oldP))
                {
                    oldP.ClearPlatformVelocity();
                }
            }
        }

        private int CountDistinctPlayersOnBoard(out bool hasPoly, out bool hasOlly)
        {
            hasPoly = false;
            hasOlly = false;
            foreach (var ctrl in _riders)
            {
                if (ctrl == null) continue;
                if (ctrl.Type == PlayerType.Poly) hasPoly = true;
                else if (ctrl.Type == PlayerType.Olly) hasOlly = true;
            }
            return (hasPoly ? 1 : 0) + (hasOlly ? 1 : 0);
        }
    }
}
