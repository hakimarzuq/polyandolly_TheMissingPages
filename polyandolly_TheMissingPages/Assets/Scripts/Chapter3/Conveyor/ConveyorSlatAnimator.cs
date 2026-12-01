using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.Conveyor
{
    /// <summary>
    /// Menggerakkan lempengan/balok lantai conveyor belt secara visual di permukaan dek atas.
    /// - Seluruh balok berada di atas dek (Y = 0.05f) tanpa ada yang disembunyikan/ditaruh di kolong,
    ///   sehingga tampilan di Scene Editor dan saat PlayMode persis sama (identik).
    /// - Menggunakan 53 balok modular dengan jarak 2.0m yang menutupi tepat 104.0m (startZ = -52.5 s/d endZ = 51.5).
    ///   Saat balok mencapai ujung endZ, balok bergeser kembali ke startZ secara mulus tanpa celah.
    /// - Memutar drum drive/roller mekanis dan scrolling UV permukaan sabuk secara tersinkronisasi.
    /// </summary>
    public class ConveyorSlatAnimator : MonoBehaviour
    {
        [Header("Conveyor Integration")]
        [SerializeField] private FactoryConveyorAndPusher conveyorManager;
        [SerializeField] private bool syncWithManager = true;
        [SerializeField] private bool alwaysActive = true;

        [Header("Slat Movement Settings")]
        [SerializeField] private float speed = 4.5f;
        [SerializeField] private float startZ = -52.5f;
        [SerializeField] private float endZ = 51.5f;
        [SerializeField] private float slatSpacing = 2.0f;
        [SerializeField] private List<Transform> slats = new List<Transform>();

        [Header("Drive Rollers / Drums")]
        [SerializeField] private List<Transform> driveRollers = new List<Transform>();
        [SerializeField] private float rollerRadius = 0.45f;

        [Header("Belt Surface UV Scrolling")]
        [SerializeField] private Renderer beltSurfaceRenderer;
        [SerializeField] private Vector2 uvScrollAxis = new Vector2(0f, 1f);
        [SerializeField] private float uvScale = 0.15f;

        private Vector2 _currentUvOffset = Vector2.zero;

        public void SetSlats(List<Transform> slatList, float start, float end, float spd)
        {
            slats = slatList;
            startZ = start;
            endZ = end;
            speed = spd;
        }

        public void AddDriveRoller(Transform roller)
        {
            if (roller != null && !driveRollers.Contains(roller))
            {
                driveRollers.Add(roller);
            }
        }

        private void Awake()
        {
            if (conveyorManager == null)
            {
                conveyorManager = GetComponentInParent<FactoryConveyorAndPusher>();
            }

            // Bersihkan driveRollers agar tidak ada drum luar yang berputar salah sumbu
            if (driveRollers != null) driveRollers.Clear();

            if (beltSurfaceRenderer != null && Application.isPlaying)
            {
                _beltRuntimeMat = beltSurfaceRenderer.material;
            }

            CollectExistingSlats();
        }

        private Material _beltRuntimeMat;

        private void OnDestroy()
        {
            if (_beltRuntimeMat != null)
            {
                Destroy(_beltRuntimeMat);
                _beltRuntimeMat = null;
            }
        }

        /// <summary>
        /// Mengumpulkan semua balok yang ada di hierarchy anak.
        /// </summary>
        public void CollectExistingSlats()
        {
            if (slats == null) slats = new List<Transform>();
            slats.Clear();

            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.name.StartsWith("ConveyorSlat_") || child.name.Contains("Slat"))
                {
                    slats.Add(child);
                }
            }
        }

        private void Update()
        {
            float currentSpeed = speed;
            if (syncWithManager && conveyorManager != null)
            {
                currentSpeed = conveyorManager.ConveyorSpeed;
                if (!alwaysActive && !conveyorManager.IsConveyorActive)
                {
                    return;
                }
            }

            // 1. Pergeseran Slat di Permukaan Dek Atas (Semua balok tetap terlihat di Y = 0.05, sama seperti di Editor)
            float totalLength = endZ - startZ;
            if (totalLength > 0.1f && slats != null && slats.Count > 0)
            {
                float moveStep = currentSpeed * Time.deltaTime;

                for (int i = 0; i < slats.Count; i++)
                {
                    var slat = slats[i];
                    if (slat == null) continue;

                    Vector3 pos = slat.localPosition;
                    pos.y = 0.05f; // Pastikan selalu di permukaan dek atas (tidak disembunyikan ke kolong)
                    pos.z += moveStep;

                    // Saat melewati ujung akhir endZ, bergeser kembali ke startZ
                    if (pos.z > endZ)
                    {
                        pos.z -= totalLength;
                    }

                    slat.localPosition = pos;
                    slat.localRotation = Quaternion.identity;
                }
            }

            // 2. Rotasi Berkelanjutan Drum / Roller Penggerak Mekanis
            if (driveRollers != null && driveRollers.Count > 0)
            {
                float rollerDeg = (currentSpeed / Mathf.Max(0.05f, rollerRadius)) * Mathf.Rad2Deg * Time.deltaTime;
                for (int i = 0; i < driveRollers.Count; i++)
                {
                    var roller = driveRollers[i];
                    if (roller != null)
                    {
                        roller.Rotate(Vector3.right, rollerDeg, Space.Self);
                    }
                }
            }

            // 3. Scrolling Offset UV Tekstur Lantai Conveyor
            if (_beltRuntimeMat != null)
            {
                _currentUvOffset += uvScrollAxis * (currentSpeed * uvScale * Time.deltaTime);
                _beltRuntimeMat.mainTextureOffset = _currentUvOffset;
            }
        }
    }
}
