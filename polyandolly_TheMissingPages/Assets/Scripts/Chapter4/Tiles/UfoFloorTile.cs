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

        private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private Transform _ollyTransform;
        private Color _baseEmission = new Color(0.05f, 0.4f, 0.6f);
        private Color _highlightEmission = new Color(0.2f, 1.0f, 1.2f) * 2.2f;
        private bool _inRange = false;

        public GeometryShapeType ShapeType => shapeType;
        public float AreaValue => areaValue;
        public bool IsSnapped { get; private set; }
        public bool IsHeldByTelekinesis { get; private set; }
        public bool IsInTelekinesisRange => _inRange;

        public event Action<UfoFloorTile> OnSnapped;

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            _renderer = GetComponent<Renderer>();
            _propBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (IsSnapped) return;

            // Cari Olly untuk kalkulasi jarak interaksi
            if (_ollyTransform == null)
            {
                var olly = GameObject.Find("Olly");
                if (olly != null) _ollyTransform = olly.transform;
            }

            float distToOlly = (_ollyTransform != null) ? Vector3.Distance(transform.position, _ollyTransform.position) : 999f;
            _inRange = distToOlly <= 8.0f;

            if (_renderer != null)
            {
                _renderer.GetPropertyBlock(_propBlock);

                if (IsHeldByTelekinesis)
                {
                    // Saat digenggam telekinesis: cahaya pendar cyan terang stabil
                    _propBlock.SetColor("_EmissionColor", _highlightEmission);
                }
                else if (_inRange)
                {
                    // Saat Olly mendekat (< 8m): efek denyut neon halus (breathing glow)
                    // Memberikan petunjuk visual yang jelas bahwa ubin siap diangkat tanpa teks mengambang
                    float pulse = (Mathf.Sin(Time.time * 4.5f) + 1f) * 0.5f;
                    Color curColor = Color.Lerp(_baseEmission, _highlightEmission, pulse);
                    _propBlock.SetColor("_EmissionColor", curColor);
                }
                else
                {
                    _propBlock.SetColor("_EmissionColor", _baseEmission);
                }

                _renderer.SetPropertyBlock(_propBlock);
            }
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
                rb.isKinematic = true;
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
