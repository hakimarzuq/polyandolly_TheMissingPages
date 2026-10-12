using System;
using System.Collections;
using UnityEngine;
using Chapter1.Common;

namespace Chapter1.BridgePatching
{
    /// <summary>
    /// Komponen batu bangun datar (Geometri) yang dapat diangkat melalui telekinesis
    /// dan ditambal/disnap ke lubang jembatan yang cocok.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class GeometricStone : MonoBehaviour
    {
        [Header("Shape Definition")]
        [Tooltip("Jenis bangun datar dari batu ini.")]
        [SerializeField] private GeometryShapeType shapeType;

        [Header("Physics & Components")]
        [SerializeField] private Rigidbody rb;
        [SerializeField] private Collider stoneCollider;

        [Header("Snap Animation")]
        [Tooltip("Durasi animasi lerp saat menempel ke lubang jembatan.")]
        [SerializeField] private float snapDuration = 0.25f;

        public GeometryShapeType ShapeType => shapeType;
        public bool IsSnapped { get; private set; }
        public bool IsHeldByTelekinesis { get; private set; }

        public event Action<GeometricStone> OnSnapped;

        private void Awake()
        {
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
            }

            if (stoneCollider == null)
            {
                stoneCollider = GetComponent<Collider>();
            }
        }

        /// <summary>
        /// Dipanggil oleh script telekinesis ketika pemain mulai mengangkat batu ini.
        /// </summary>
        public void OnTelekinesisGrab()
        {
            if (IsSnapped) return;

            IsHeldByTelekinesis = true;

            // Lepaskan dari parent (misal batu sungai yang naik turun) agar bergerak bebas
            transform.SetParent(null, true);

            if (rb != null)
            {
                rb.useGravity = false;
            }
        }

        /// <summary>
        /// Dipanggil oleh script telekinesis ketika pemain melepaskan batu ini.
        /// </summary>
        public void OnTelekinesisRelease()
        {
            if (IsSnapped) return;

            IsHeldByTelekinesis = false;

            if (rb != null)
            {
                rb.useGravity = true;
            }
        }

        /// <summary>
        /// Mengunci batu ke dalam socket/lubang jembatan secara permanen.
        /// </summary>
        public void SnapToSocket(Transform targetSocket, Action onComplete = null)
        {
            if (IsSnapped) return;

            IsSnapped = true;
            IsHeldByTelekinesis = false;

            // Nonaktifkan physics dinamis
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
                
                // Smooth step curve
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
