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
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private bool disableColliderUntilActive = true;
        [SerializeField] private Collider solidCollider;

        private bool _isActivated = false;
        private Quaternion _targetRot;
        [SerializeField, HideInInspector] private Vector3 _initialLocalPosition;
        [SerializeField, HideInInspector] private Quaternion _initialLocalRotation = Quaternion.identity;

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
                solidCollider = movingPart.GetComponentInChildren<Collider>();
                if (solidCollider != null && disableColliderUntilActive) solidCollider.enabled = false;
            }
        }

        private void Awake()
        {
            if (movingPart == null) movingPart = transform;
            _initialLocalPosition = movingPart.localPosition;
            _initialLocalRotation = movingPart.localRotation;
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
            if (solidCollider != null) solidCollider.enabled = true;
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
        }
    }
}
