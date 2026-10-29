using System;
using System.Collections;
using UnityEngine;
using Chapter1.Common;

namespace Chapter4.Tiles
{
    /// <summary>
    /// Ubin lantai hasil cetak mesin 3D printer di dalam UFO.
    /// Memiliki tipe bentuk geometri dan nilai luas.
    /// Dapat diangkat menggunakan Telekinesis dan dipasang ke UfoFloorSocket.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UfoFloorTile : MonoBehaviour
    {
        [Header("Tile Properties")]
        [SerializeField] private GeometryShapeType shapeType = GeometryShapeType.Square;
        [SerializeField] private float areaValue = 16f;

        [Header("Visual & Physics")]
        [SerializeField] private Rigidbody rb;
        [SerializeField] private float snapDuration = 0.35f;

        public GeometryShapeType ShapeType => shapeType;
        public float AreaValue => areaValue;
        public bool IsSnapped { get; private set; }
        public bool IsHeldByTelekinesis { get; private set; }

        public event Action<UfoFloorTile> OnSnapped;

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
        }

        public void Initialize(GeometryShapeType type, float area)
        {
            shapeType = type;
            areaValue = area;
        }

        public void OnTelekinesisGrab()
        {
            if (IsSnapped) return;
            IsHeldByTelekinesis = true;
            transform.SetParent(null, true);

            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = false;
                rb.linearVelocity = Vector3.zero;
            }
        }

        public void OnTelekinesisRelease()
        {
            if (IsSnapped) return;
            IsHeldByTelekinesis = false;

            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
        }

        public void SnapToSocket(Transform targetSocket, Action onComplete = null)
        {
            if (IsSnapped) return;
            IsSnapped = true;
            IsHeldByTelekinesis = false;

            if (rb == null) rb = GetComponent<Rigidbody>();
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
                t = t * t * (3f - 2f * t); // Smoothstep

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
