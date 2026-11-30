using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.Printer
{
    /// <summary>
    /// Conveyor belt mekanis pada meja printer UFO.
    /// Mengalirkan ubin lantai bangun ruang yang baru dicetak dari ruang laser ke baki penampung (pickup tray).
    /// Menggerakkan drum/roller penggerak dan scrolling UV permukaan sabuk secara tersinkronisasi.
    /// </summary>
    public class PrinterConveyorBelt : MonoBehaviour
    {
        [Header("Conveyor Configuration")]
        [Tooltip("Kecepatan pergerakan benda di atas conveyor (m/s).")]
        [SerializeField] private float conveyorSpeed = 2.2f;

        [Tooltip("Titik awal conveyor (pintu keluar print chamber).")]
        [SerializeField] private Transform startPoint;

        [Tooltip("Titik akhir conveyor (baki penampung untuk diambil Olly).")]
        [SerializeField] private Transform exitPickupPoint;

        [Tooltip("Arah pergerakan conveyor.")]
        [SerializeField] private Vector3 conveyorDirection = Vector3.forward;

        [Header("Visual Animation")]
        [Tooltip("Renderer permukaan sabuk untuk animasi UV scrolling.")]
        [SerializeField] private Renderer beltRenderer;

        [Tooltip("Sumbu pergeseran UV pada material sabuk.")]
        [SerializeField] private Vector2 uvScrollAxis = new Vector2(0f, 1f);

        [Tooltip("Daftar silinder roller/drum penggerak yang berputar.")]
        [SerializeField] private List<Transform> driveRollers = new List<Transform>();

        [Tooltip("Radius silinder roller untuk kalkulasi rotasi.")]
        [SerializeField] private float rollerRadius = 0.2f;

        [Header("Audio & SFX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip conveyorRunSound;
        [SerializeField] private AudioClip deliveryCompleteSound;

        [Header("Delivery State")]
        [SerializeField] private bool isConveyorRunning = false;
        [SerializeField] private Transform currentCarriedObject;

        private Vector2 _currentUvOffset = Vector2.zero;
        private Coroutine _deliveryCoroutine;
        private Material _beltRuntimeMat;

        public bool IsRunning => isConveyorRunning;
        public float ConveyorSpeed => conveyorSpeed;
        public Transform ExitPickupPoint => exitPickupPoint;
        public Transform CurrentCarriedObject => currentCarriedObject;

        public event Action<GameObject> OnShapeDelivered;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (beltRenderer != null && Application.isPlaying) _beltRuntimeMat = beltRenderer.material;
            if (startPoint == null) startPoint = transform;
            if (exitPickupPoint == null)
            {
                var exitChild = transform.Find("Pickup_Tray_Anchor");
                if (exitChild != null) exitPickupPoint = exitChild;
                else exitPickupPoint = transform;
            }
        }

        private void OnDestroy()
        {
            if (_beltRuntimeMat != null)
            {
                Destroy(_beltRuntimeMat);
                _beltRuntimeMat = null;
            }
        }

        private void Update()
        {
            if (!isConveyorRunning) return;

            // 1. Animasi UV Scrolling pada Sabuk Konveyor
            if (_beltRuntimeMat != null)
            {
                float uvDelta = conveyorSpeed * Time.deltaTime * 0.5f;
                _currentUvOffset += uvScrollAxis * uvDelta;
                _beltRuntimeMat.mainTextureOffset = _currentUvOffset;
            }

            // 2. Rotasi Silinder Drum/Roller Penggerak
            if (driveRollers != null && driveRollers.Count > 0 && rollerRadius > 0.01f)
            {
                float rotationAngle = (conveyorSpeed * Time.deltaTime / (2f * Mathf.PI * rollerRadius)) * 360f;
                foreach (var roller in driveRollers)
                {
                    if (roller != null)
                    {
                        roller.Rotate(Vector3.right, rotationAngle, Space.Self);
                    }
                }
            }
        }

        /// <summary>
        /// Mengalirkan ubin bangun ruang yang dicetak dari startPoint menuju exitPickupPoint.
        /// </summary>
        public void DeliverPrintedShape(GameObject shapeObj, Action onComplete = null)
        {
            if (shapeObj == null) return;

            if (_deliveryCoroutine != null)
            {
                StopCoroutine(_deliveryCoroutine);
            }

            _deliveryCoroutine = StartCoroutine(DeliveryRoutine(shapeObj, onComplete));
        }

        private IEnumerator DeliveryRoutine(GameObject shapeObj, Action onComplete)
        {
            isConveyorRunning = true;
            currentCarriedObject = shapeObj.transform;

            if (audioSource != null && conveyorRunSound != null)
            {
                audioSource.clip = conveyorRunSound;
                audioSource.loop = true;
                audioSource.Play();
            }

            Vector3 startPos = startPoint != null ? startPoint.position : transform.position;
            Vector3 endPos = exitPickupPoint != null ? exitPickupPoint.position : transform.position + transform.forward * 2.5f;

            // Pastikan posisi awal tepat di conveyor bed
            shapeObj.transform.position = startPos;

            var rb = shapeObj.GetComponent<Rigidbody>();
            bool prevKinematic = false;
            if (rb != null)
            {
                prevKinematic = rb.isKinematic;
                rb.isKinematic = true; // Kinematik selama transit conveyor agar tidak terlempar/berputar liar
            }

            float distance = Vector3.Distance(startPos, endPos);
            float duration = Mathf.Max(0.5f, distance / Mathf.Max(0.5f, conveyorSpeed));
            float elapsed = 0f;

            var ufoTile = shapeObj.GetComponent<Chapter4.Tiles.UfoFloorTile>();

            while (elapsed < duration)
            {
                if (shapeObj == null) break;

                // Jika ubin telah diangkat oleh Olly saat transit, hentikan kontrol posisi conveyor
                if (ufoTile != null && ufoTile.IsHeldByTelekinesis) break;

                float dt = Time.deltaTime > 0f ? Time.deltaTime : 0.05f;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);

                // Gerak lurus mantap menyusuri conveyor
                shapeObj.transform.position = Vector3.Lerp(startPos, endPos, t);
                yield return null;
            }

            if (shapeObj != null && (ufoTile == null || !ufoTile.IsHeldByTelekinesis))
            {
                shapeObj.transform.position = endPos;
                if (rb != null)
                {
                    // Tetap pertahankan isKinematic = true agar ubin diam stabil di atas baki penampung
                    // tanpa resiko letupan fisika/depenetrasi collider. Kinematic dilepas saat diangkat Olly.
                    rb.isKinematic = true;
                    rb.useGravity = false;
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }

            isConveyorRunning = false;
            currentCarriedObject = null;

            if (audioSource != null)
            {
                audioSource.Stop();
                if (deliveryCompleteSound != null)
                {
                    audioSource.PlayOneShot(deliveryCompleteSound);
                }
            }

            OnShapeDelivered?.Invoke(shapeObj);
            onComplete?.Invoke();
            _deliveryCoroutine = null;
        }

        /// <summary>
        /// Menghentikan konveyor secara paksa bila diperlukan.
        /// </summary>
        public void StopConveyor()
        {
            if (_deliveryCoroutine != null)
            {
                StopCoroutine(_deliveryCoroutine);
                _deliveryCoroutine = null;
            }
            isConveyorRunning = false;
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }
    }
}
