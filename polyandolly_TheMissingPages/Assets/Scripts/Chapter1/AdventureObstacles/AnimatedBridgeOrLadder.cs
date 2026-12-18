using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Jembatan turun, tangga tebing, atau gerbang yang bergerak mulus ke pose target ketika diaktifkan.
    /// </summary>
    public class AnimatedBridgeOrLadder : MonoBehaviour
    {
        [SerializeField] private Transform movingPart;
        [SerializeField] private Vector3 activeLocalPosition;
        [SerializeField] private Vector3 activeLocalEuler;
        [SerializeField] private bool useActiveScale = false;
        [SerializeField] private Vector3 activeLocalScale = Vector3.one;
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private bool disableColliderUntilActive = true;
        [SerializeField] private bool disableColliderOnActivate = false;
        [SerializeField] private Collider solidCollider;

        [Header("Slide / Movement Info (Inspector)")]
        [SerializeField] private Vector3 slideOffset;
        [SerializeField] private float slideDistanceMeters;

        private bool _isActivated = false;
        private Quaternion _targetRot;
        [SerializeField, HideInInspector] private Vector3 _initialLocalPosition;
        [SerializeField, HideInInspector] private Quaternion _initialLocalRotation = Quaternion.identity;
        [SerializeField, HideInInspector] private Vector3 _initialLocalScale = Vector3.one;

        public Vector3 ActiveLocalPosition { get => activeLocalPosition; set { activeLocalPosition = value; SyncSlideInfo(); } }
        public Vector3 ActiveLocalEuler { get => activeLocalEuler; set => activeLocalEuler = value; }
        public Vector3 SlideOffset => slideOffset;
        public float SlideDistanceMeters => slideDistanceMeters;

        public void SyncSlideInfo()
        {
            Transform part = movingPart != null ? movingPart : transform;
            Vector3 origin = Application.isPlaying ? _initialLocalPosition : part.localPosition;
            slideOffset = activeLocalPosition - origin;
            slideDistanceMeters = slideOffset.magnitude;
        }

        private void OnValidate()
        {
            SyncSlideInfo();
        }

        private void OnDrawGizmosSelected()
        {
            Transform part = movingPart != null ? movingPart : transform;
            Vector3 startW = part.parent != null
                ? part.parent.TransformPoint(Application.isPlaying ? _initialLocalPosition : part.localPosition)
                : (Application.isPlaying ? _initialLocalPosition : part.localPosition);
            Vector3 endW = part.parent != null ? part.parent.TransformPoint(activeLocalPosition) : activeLocalPosition;
            Gizmos.color = new Color(0.15f, 0.92f, 1.0f, 0.95f);
            Gizmos.DrawLine(startW, endW);
            Gizmos.DrawWireSphere(endW, 0.35f);
        }

        public void Configure(Transform part, Vector3 activePos, Vector3 activeEuler, bool delayCollider = true)
        {
            movingPart = part;
            activeLocalPosition = activePos;
            activeLocalEuler = activeEuler;
            disableColliderUntilActive = delayCollider;
            if (movingPart != null)
            {
                _initialLocalPosition = movingPart.localPosition;
                _initialLocalRotation = movingPart.localRotation;
                _initialLocalScale = movingPart.localScale;
                solidCollider = movingPart.GetComponentInChildren<Collider>();
                if (solidCollider != null && disableColliderUntilActive) solidCollider.enabled = false;
            }
        }

        public void ConfigureGateShutter(Transform shutterPart, Vector3 targetPos, Vector3 targetEuler, Vector3 targetScale)
        {
            movingPart = shutterPart;
            activeLocalPosition = targetPos;
            activeLocalEuler = targetEuler;
            useActiveScale = true;
            activeLocalScale = targetScale;
            disableColliderUntilActive = false;
            disableColliderOnActivate = true;
            if (movingPart != null)
            {
                _initialLocalPosition = movingPart.localPosition;
                _initialLocalRotation = movingPart.localRotation;
                _initialLocalScale = movingPart.localScale;
                solidCollider = movingPart.GetComponentInChildren<Collider>();
                if (solidCollider != null) solidCollider.enabled = true;
            }
            SyncSlideInfo();
        }

        private void Awake()
        {
            if (movingPart == null) movingPart = transform;
            _initialLocalPosition = movingPart.localPosition;
            _initialLocalRotation = movingPart.localRotation;
            _initialLocalScale = movingPart.localScale;
            if (solidCollider == null && movingPart != null) solidCollider = movingPart.GetComponentInChildren<Collider>();
            if (disableColliderUntilActive && solidCollider != null && !_isActivated)
            {
                solidCollider.enabled = false;
            }
            _targetRot = Quaternion.Euler(activeLocalEuler);
        }

        public void Activate()
        {
            if (_isActivated) return;
            _isActivated = true;
            _targetRot = Quaternion.Euler(activeLocalEuler);
            if (solidCollider != null) solidCollider.enabled = !disableColliderOnActivate;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch1BridgeCreak?.PlayAt(movingPart != null ? movingPart.position : transform.position, 0.86f);
            }
        }

        public void ResetToInitial()
        {
            _isActivated = false;
            if (movingPart != null)
            {
                movingPart.localPosition = _initialLocalPosition;
                movingPart.localRotation = _initialLocalRotation;
                movingPart.localScale = _initialLocalScale;
            }
            if (solidCollider != null)
            {
                solidCollider.enabled = !disableColliderUntilActive;
            }
        }

        private void Update()
        {
            if (!_isActivated || movingPart == null) return;
            movingPart.localPosition = Vector3.Lerp(movingPart.localPosition, activeLocalPosition, Time.deltaTime * moveSpeed);
            movingPart.localRotation = Quaternion.Slerp(movingPart.localRotation, _targetRot, Time.deltaTime * moveSpeed);
            if (useActiveScale)
            {
                movingPart.localScale = Vector3.Lerp(movingPart.localScale, activeLocalScale, Time.deltaTime * moveSpeed);
            }
        }
    }
}
