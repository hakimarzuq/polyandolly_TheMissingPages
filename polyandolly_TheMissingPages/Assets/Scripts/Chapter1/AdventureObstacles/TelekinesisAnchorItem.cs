using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Komponen untuk objek "Telekinesable" di Chapter 1 agar stabil saat dilepas
    /// dan dapat otomatis masuk/snap ke soket atau titik tujuan.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TelekinesisAnchorItem : MonoBehaviour
    {
        [SerializeField] private Transform snapTarget;
        [SerializeField] private float snapRadius = 2.0f;
        [SerializeField] private bool returnHomeOnRelease = true;
        [SerializeField] private bool keepKinematicWhenReleased = true;
        [SerializeField] private bool lockYOnSnap = true;
        [SerializeField] private bool allowProximitySnap = true;
        [SerializeField] private UnityEvent onSnapped = new UnityEvent();

        private Rigidbody _rb;
        [SerializeField, HideInInspector] private Vector3 _homePosition;
        [SerializeField, HideInInspector] private Quaternion _homeRotation = Quaternion.identity;
        private bool _isHeld = false;
        private bool _isSnapped = false;

        public bool IsSnapped => _isSnapped;
        public bool IsHeld => _isHeld;
        public bool IsReadyToSnap => !_isSnapped && snapTarget != null && IsWithinSnapRange();
        public Vector3 HomePosition => _homePosition;
        public UnityEvent OnSnappedEvent => onSnapped;

        public bool IsDislodgedFromHome(float minDistance = 0.9f)
        {
            return Vector3.Distance(transform.position, _homePosition) >= minDistance;
        }

        private bool IsWithinSnapRange()
        {
            if (snapTarget == null) return false;
            Vector2 xzObj = new Vector2(transform.position.x, transform.position.z);
            Vector2 xzTgt = new Vector2(snapTarget.position.x, snapTarget.position.z);
            float xzDist = Vector2.Distance(xzObj, xzTgt);
            float yDiff = Mathf.Abs(transform.position.y - snapTarget.position.y);
            return xzDist <= snapRadius && yDiff <= 3.8f;
        }

        public void Configure(Transform target, float radius, bool returnHome = true, bool lockKinematic = true, bool proximitySnap = true)
        {
            snapTarget = target;
            snapRadius = radius;
            returnHomeOnRelease = returnHome;
            keepKinematicWhenReleased = lockKinematic;
            allowProximitySnap = proximitySnap;
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            if (keepKinematicWhenReleased && _rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
        }

        public void OnTelekinesisGrab()
        {
            if (_isSnapped) return;
            _isHeld = true;
        }

        public void OnTelekinesisRelease()
        {
            _isHeld = false;
            if (_isSnapped) return;

            if (allowProximitySnap && IsWithinSnapRange())
            {
                SnapIntoTarget();
                return;
            }

            if (_rb != null && keepKinematicWhenReleased)
            {
                if (!_rb.isKinematic)
                {
#if UNITY_6000_0_OR_NEWER
                    _rb.linearVelocity = Vector3.zero;
#else
                    _rb.velocity = Vector3.zero;
#endif
                }
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }

            if (returnHomeOnRelease)
            {
                StartCoroutine(SmoothReturnHomeRoutine());
            }
        }

        private IEnumerator SmoothReturnHomeRoutine()
        {
            while (!_isHeld && !_isSnapped && Vector3.Distance(transform.position, _homePosition) > 0.05f)
            {
                transform.position = Vector3.Lerp(transform.position, _homePosition, Time.deltaTime * 4f);
                transform.rotation = Quaternion.Slerp(transform.rotation, _homeRotation, Time.deltaTime * 4f);
                yield return null;
            }
            if (!_isHeld && !_isSnapped)
            {
                transform.position = _homePosition;
                transform.rotation = _homeRotation;
            }
        }

        private void Update()
        {
            if (_isSnapped || !allowProximitySnap || snapTarget == null) return;

            if (IsWithinSnapRange())
            {
                SnapIntoTarget();
            }
        }

        public void SnapIntoTarget()
        {
            if (_isSnapped || snapTarget == null) return;
            _isSnapped = true;
            _isHeld = false;

            if (OllyTelekinesis.Instance != null && OllyTelekinesis.Instance.HeldRigidbody == _rb)
            {
                OllyTelekinesis.Instance.NotifyObjectSnapped(_rb);
            }

            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
                if (lockYOnSnap) _rb.constraints = RigidbodyConstraints.FreezeAll;
            }

            transform.position = snapTarget.position;
            transform.rotation = snapTarget.rotation;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.sharedSocketSnap?.PlayAt(transform.position, 0.88f);
            }
            onSnapped?.Invoke();
        }

        public void ResetToHome()
        {
            StopAllCoroutines();
            _isSnapped = false;
            _isHeld = false;

            if (OllyTelekinesis.Instance != null && OllyTelekinesis.Instance.HeldRigidbody == _rb)
            {
                OllyTelekinesis.Instance.NotifyObjectSnapped(_rb);
            }

            if (_rb != null)
            {
                _rb.constraints = RigidbodyConstraints.None;
                _rb.isKinematic = keepKinematicWhenReleased;
                _rb.useGravity = false;
#if UNITY_6000_0_OR_NEWER
                if (!_rb.isKinematic) _rb.linearVelocity = Vector3.zero;
#else
                if (!_rb.isKinematic) _rb.velocity = Vector3.zero;
#endif
            }

            transform.position = _homePosition;
            transform.rotation = _homeRotation;
        }
    }
}
