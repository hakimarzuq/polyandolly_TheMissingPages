using System;
using System.Collections;
using UnityEngine;

namespace Chapter1.CliffClimbing
{
    /// <summary>
    /// Balok penyusun tanjakan tebing (Kotak / Segitiga).
    /// Dapat diangkat via telekinesis dan disnap ke RampSocket di depan tebing.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BuildableBlock : MonoBehaviour
    {
        [Header("Block Configuration")]
        [Tooltip("Jenis balok (Cube atau Triangle).")]
        [SerializeField] private BuildableBlockType blockType;

        [Header("Components")]
        [SerializeField] private Rigidbody rb;

        [Header("Snap Animation")]
        [SerializeField] private float snapDuration = 0.25f;

        public BuildableBlockType BlockType => blockType;
        public bool IsSnapped { get; private set; }
        public bool IsHeldByTelekinesis { get; private set; }

        public event Action<BuildableBlock> OnSnapped;

        private void Awake()
        {
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
            }
        }

        public void OnTelekinesisGrab()
        {
            if (IsSnapped) return;

            IsHeldByTelekinesis = true;
            transform.SetParent(null, true);

            if (rb != null)
            {
                rb.useGravity = false;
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

        public void SnapToSocket(Transform targetSocket, Action onComplete = null)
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
