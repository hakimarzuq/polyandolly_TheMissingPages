using System;
using System.Collections;
using UnityEngine;

namespace Chapter5.Rocket
{
    /// <summary>
    /// Bagian fisik roket peluru meriam (Kubus, Tabung, Kerucut).
    /// Dapat dijatuhkan dari tebing oleh Player 2, diangkat via Telekinesis oleh Player 1,
    /// dan disnap ke meja perakitan roket (RocketAssemblerLoader).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RocketComponentPart : MonoBehaviour
    {
        [Header("Part Properties")]
        [SerializeField] private RocketPartType partType = RocketPartType.CubeBase;
        [SerializeField] private Rigidbody rb;
        [SerializeField] private float snapDuration = 0.35f;

        public RocketPartType PartType => partType;
        public bool IsSnapped { get; private set; }
        public bool IsHeldByTelekinesis { get; private set; }

        public event Action<RocketComponentPart> OnSnapped;

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
        }

        public void Initialize(RocketPartType type)
        {
            partType = type;
        }

        public void OnTelekinesisGrab()
        {
            if (IsSnapped) return;
            IsHeldByTelekinesis = true;
            transform.SetParent(null, true);

            if (rb != null)
            {
                rb.useGravity = false;
                rb.linearVelocity = Vector3.zero;
            }
        }

        public void OnTelekinesisRelease()
        {
            if (IsSnapped) return;
            IsHeldByTelekinesis = false;

            if (rb != null)
            {
                rb.useGravity = true;
            }
        }

        public void SnapToAssembly(Transform targetSocket, Action onComplete = null)
        {
            if (IsSnapped) return;
            IsSnapped = true;
            IsHeldByTelekinesis = false;

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            StartCoroutine(SnapRoutine(targetSocket, onComplete));
        }

        private IEnumerator SnapRoutine(Transform targetSocket, Action onComplete)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            Vector3 targetPos = targetSocket.position;
            Quaternion targetRot = targetSocket.rotation;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / snapDuration);
                t = t * t * (3f - 2f * t);

                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            transform.position = targetPos;
            transform.rotation = targetRot;
            transform.SetParent(targetSocket, true);

            OnSnapped?.Invoke(this);
            onComplete?.Invoke();
        }
    }
}
