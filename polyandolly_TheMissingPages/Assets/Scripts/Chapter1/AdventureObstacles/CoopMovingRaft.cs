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

        private Rigidbody _rb;
        private Vector3 _startPos;
        private Vector3 _endPos;
        private Vector3 _targetPos;
        private bool _isWaitingAtEnd = false;
        private float _waitTimer = 0f;
        private bool _journeyActive = false;
        private readonly HashSet<Rigidbody> _riders = new HashSet<Rigidbody>();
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
                if (raftLabel != null)
                {
                    raftLabel.text = (hasPoly && hasOlly)
                        ? "<color=#7CFF6B>BERANGKAT!</color>"
                        : $"<color=#FFF176>NAIK BERDUA ({count}/2)</color>";
                }

                if (hasPoly && hasOlly)
                {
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
                    return;
                }
            }

            if (_isWaitingAtEnd)
            {
                if (_waterLoopSource != null && _waterLoopSource.isPlaying) _waterLoopSource.Stop();
                _waitTimer += Time.fixedDeltaTime;
                if (_waitTimer >= endPauseSeconds)
                {
                    _isWaitingAtEnd = false;
                    _waitTimer = 0f;
                    _targetPos = (_targetPos == _endPos) ? _startPos : _endPos;
                    if (_targetPos == _endPos)
                    {
                        _journeyActive = false;
                    }
                    else if (_waterLoopSource != null && !_waterLoopSource.isPlaying)
                    {
                        _waterLoopSource.Play();
                    }
                }
                return;
            }

            Vector3 prev = transform.position;
            Vector3 next = Vector3.MoveTowards(prev, _targetPos, speed * Time.fixedDeltaTime);
            Vector3 delta = next - prev;

            transform.position = next;
            _rb.position = next;

            foreach (var r in _riders)
            {
                if (r != null && !r.isKinematic)
                {
                    r.position += delta;
                    r.transform.position += delta;
                }
            }

            if (Vector3.Distance(next, _targetPos) < 0.02f)
            {
                _isWaitingAtEnd = true;
                _waitTimer = 0f;
            }
        }

        private readonly Collider[] _overlapBuffer = new Collider[16];

        private void DetectRiders()
        {
            _riders.Clear();
            Vector3 half = new Vector3(3.2f, 1.2f, 3.2f);
            int hitCount = Physics.OverlapBoxNonAlloc(transform.position + Vector3.up * 0.8f, half, _overlapBuffer, transform.rotation);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = _overlapBuffer[i];
                if (hit == null) continue;
                var p = hit.GetComponent<BasePlayerController>() ?? hit.GetComponentInParent<BasePlayerController>();
                if (p != null)
                {
                    Rigidbody rb = p.RigidbodyComponent ?? p.GetComponent<Rigidbody>();
                    if (rb != null) _riders.Add(rb);
                }
            }
        }

        private int CountDistinctPlayersOnBoard(out bool hasPoly, out bool hasOlly)
        {
            hasPoly = false;
            hasOlly = false;
            foreach (var rb in _riders)
            {
                if (rb == null) continue;
                var ctrl = rb.GetComponent<BasePlayerController>();
                if (ctrl == null) continue;
                if (ctrl.Type == PlayerType.Poly) hasPoly = true;
                else if (ctrl.Type == PlayerType.Olly) hasOlly = true;
            }
            return (hasPoly ? 1 : 0) + (hasOlly ? 1 : 0);
        }
    }
}
