using System.Collections;
using UnityEngine;
using Chapter1.StudyMonument;
using PolyAndOlly.Player;

namespace Chapter1.GlassBridge
{
    /// <summary>
    /// Mengelola interaksi Dua Lingkaran Co-op di platform checkpoint dan Pintu Besar Penghalang.
    /// Ketika kedua pemain berdiri bersamaan di masing-masing lingkaran, UI materi geometri sesuai fase akan terbuka.
    /// Setelah materi selesai dibaca dan ditutup, pintu besar akan terbuka dengan animasi turun ke bawah.
    /// </summary>
    public class PhaseCheckpointGateController : MonoBehaviour
    {
        [Header("Phase Identification")]
        [Tooltip("Indeks fase yang akan dimasuki (0 = Fase 1, 1 = Fase 2, 2 = Fase 3, 3 = Fase 4)")]
        [Range(0, 3)]
        [SerializeField] private int phaseIndex = 0;

        [Header("Pengaturan Materi & Jurnal (Inspector)")]
        [SerializeField] private StudyMaterialConfig materiFase = new StudyMaterialConfig();

        [Header("Gate Door References")]
        [SerializeField] private Transform gateDoorTransform;
        [SerializeField] private Collider gateCollider;
        [SerializeField] private float loweredYOffset = -4.8f; // Jarak pintu turun ke bawah lantai
        [SerializeField] private float lowerDuration = 1.25f;

        [Header("Capsule Vehicles to Unlock (Chapter 2)")]
        [SerializeField] private System.Collections.Generic.List<Chapter3.CapsuleRide.CapsulePodVehicle> lockedCapsules = new System.Collections.Generic.List<Chapter3.CapsuleRide.CapsulePodVehicle>();

        [Header("Circle Pads (Tempat Berdiri Pemain)")]
        [SerializeField] private CheckpointCircleZone circlePadLeft;
        [SerializeField] private CheckpointCircleZone circlePadRight;

        [Header("Audio & FX (Optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip doorLowerSound;
        [SerializeField] private AudioClip activationSound;

        private Vector3 _initialLocalPos;
        private bool _isGateOpened = false;
        private bool _isMaterialShowing = false;
        private float _coopStandTimer = 0f;
        private float _initGraceTimer = 0.5f;

        public int PhaseIndex => phaseIndex;
        public bool IsGateOpened => _isGateOpened;
        public Transform GateDoorTransform => gateDoorTransform;
        public StudyMaterialConfig MateriFase => materiFase;

        private void OnValidate()
        {
            if (materiFase != null)
            {
                if (string.IsNullOrEmpty(materiFase.idMateri) || materiFase.idMateri == "Materi_Fase1")
                {
                    materiFase.idMateri = $"Materi_Fase{phaseIndex + 1}";
                }
                if (string.IsNullOrEmpty(materiFase.judulMateri) || materiFase.judulMateri == "MATERI GEOMETRI")
                {
                    materiFase.judulMateri = $"MATERI FASE {phaseIndex + 1}";
                }
                materiFase.SyncPageCount();
            }
        }

        private void Start()
        {
            if (materiFase != null)
            {
                materiFase.SyncPageCount();
                StudyJournalManager.RegisterMaterial(materiFase);
            }
        }

        private void Awake()
        {
            if (gateDoorTransform != null)
            {
                _initialLocalPos = gateDoorTransform.localPosition;
            }
            if (gateCollider == null && gateDoorTransform != null)
            {
                gateCollider = gateDoorTransform.GetComponent<Collider>();
            }
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            // Auto-fallback pencarian circle pads jika referensi di Inspector belum terhubung
            if (circlePadLeft == null)
            {
                var t = transform.Find("CirclePad_Left");
                if (t != null) circlePadLeft = t.GetComponent<CheckpointCircleZone>();
            }
            if (circlePadRight == null)
            {
                var t = transform.Find("CirclePad_Right");
                if (t != null) circlePadRight = t.GetComponent<CheckpointCircleZone>();
            }
        }

        private void Update()
        {
            if (_initGraceTimer > 0f)
            {
                _initGraceTimer -= Time.deltaTime;
                _coopStandTimer = 0f;
                return;
            }

            if (_isGateOpened || _isMaterialShowing) return;
            if (circlePadLeft == null || circlePadRight == null) return;

            // Cek apakah kedua lingkaran terisi oleh pemain yang berbeda
            if (circlePadLeft.IsOccupied && circlePadRight.IsOccupied &&
                circlePadLeft.Occupant != circlePadRight.Occupant)
            {
                _coopStandTimer += Time.deltaTime;

                // Tahan berdiri selama 0.35 detik untuk konfirmasi stabil
                if (_coopStandTimer >= 0.35f)
                {
                    TriggerPhaseMaterial();
                }
            }
            else
            {
                _coopStandTimer = 0f;
            }
        }

        public void TriggerPhaseMaterial()
        {
            if (_isGateOpened || _isMaterialShowing) return;
            _isMaterialShowing = true;

            // Hanya mainkan activationSound jika gate tidak langsung membuka Pop-Up StudyBook (hindari tabrakan chime!)
            if (activationSound != null && audioSource != null && (materiFase == null || !materiFase.HasMaterial))
            {
                audioSource.PlayOneShot(activationSound);
            }

            // Cek apakah materi fase memiliki konten (jumlahHalaman > 0). Jika 0, gerbang langsung terbuka!
            if (materiFase != null && materiFase.HasMaterial)
            {
                Debug.Log($"<color=cyan>[PhaseCheckpointGateController]</color> Kedua pemain berdiri di lingkaran Fase {phaseIndex + 1}! Membuka materi geometri...");

                var ui = GeometryStudyGuideUI.Instance;
                if (ui == null)
                {
#if UNITY_6000_0_OR_NEWER
                    ui = Object.FindFirstObjectByType<GeometryStudyGuideUI>(FindObjectsInactive.Include);
#else
                    ui = Object.FindObjectOfType<GeometryStudyGuideUI>(true);
#endif
                }

                if (ui != null)
                {
                    ui.OpenWithConfig(materiFase, phaseIndex, OnStudyMaterialFinished);
                }
                else
                {
                    // Fallback jika UI tidak ditemukan
                    Debug.LogWarning("[PhaseCheckpointGateController] GeometryStudyGuideUI tidak ditemukan di scene!");
                    OnStudyMaterialFinished();
                }
            }
            else
            {
                Debug.Log($"<color=green>[PhaseCheckpointGateController]</color> Fase {phaseIndex + 1} tidak memiliki materi (opsional/0 halaman). Membuka pintu besar langsung!");
                OnStudyMaterialFinished();
            }
        }

        public System.Collections.Generic.List<Chapter3.CapsuleRide.CapsulePodVehicle> LockedCapsules => lockedCapsules;

        public void AddLockedCapsule(Chapter3.CapsuleRide.CapsulePodVehicle pod)
        {
            if (pod != null && !lockedCapsules.Contains(pod))
            {
                lockedCapsules.Add(pod);
                pod.RequiredStudyGate = this;
            }
        }

        private void OnStudyMaterialFinished()
        {
            _isMaterialShowing = false;
            _isGateOpened = true;
            LockPadsGreen();

            Debug.Log($"<color=green>[PhaseCheckpointGateController]</color> Materi Fase {phaseIndex + 1} selesai dibaca. Membuka akses kapsul & pintu!");

            if (lockedCapsules != null && lockedCapsules.Count > 0)
            {
                foreach (var pod in lockedCapsules)
                {
                    if (pod != null)
                    {
                        pod.SetLocked(false);
                    }
                }
            }

            if (gateDoorTransform != null)
            {
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine(LowerDoorRoutine());
                }
                else
                {
                    OpenDoorImmediate();
                }
            }
        }

        private IEnumerator LowerDoorRoutine()
        {
            if (gateDoorTransform == null) yield break;

            if (doorLowerSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(doorLowerSound);
            }

            Vector3 startPos = gateDoorTransform.localPosition;
            Vector3 targetPos = _initialLocalPos + new Vector3(0f, loweredYOffset, 0f);
            float elapsed = 0f;

            while (elapsed < lowerDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / lowerDuration);
                // Easing SmoothStep untuk gerakan mekanik yang mulus
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                gateDoorTransform.localPosition = Vector3.Lerp(startPos, targetPos, smoothT);
                yield return null;
            }

            gateDoorTransform.localPosition = targetPos;

            // Matikan collider penghalang agar pemain bebas melintas ke jembatan
            if (gateCollider != null)
            {
                gateCollider.enabled = false;
            }
        }

        public void OpenDoorImmediate()
        {
            _isGateOpened = true;
            _isMaterialShowing = false;
            LockPadsGreen();
            if (gateDoorTransform != null)
            {
                gateDoorTransform.localPosition = _initialLocalPos + new Vector3(0f, loweredYOffset, 0f);
            }
            if (gateCollider != null)
            {
                gateCollider.enabled = false;
            }
        }

        // INI REVISI DARI DOSEN, JANGAN DIUBAH! (Kunci warna kedua circle pad hijau permanen setelah materi selesai dibaca)
        private void LockPadsGreen()
        {
            if (circlePadLeft == null)
            {
                var t = transform.Find("CirclePad_Left");
                if (t != null) circlePadLeft = t.GetComponent<CheckpointCircleZone>();
            }
            if (circlePadRight == null)
            {
                var t = transform.Find("CirclePad_Right");
                if (t != null) circlePadRight = t.GetComponent<CheckpointCircleZone>();
            }
            if (circlePadLeft != null) circlePadLeft.LockGreen();
            if (circlePadRight != null) circlePadRight.LockGreen();
        }

        public void ResetGate()
        {
            StopAllCoroutines();
            _isGateOpened = false;
            _isMaterialShowing = false;
            _coopStandTimer = 0f;
            _initGraceTimer = 0.5f;
            if (circlePadLeft != null) circlePadLeft.UnlockAndReset();
            if (circlePadRight != null) circlePadRight.UnlockAndReset();
            if (gateDoorTransform != null)
            {
                gateDoorTransform.localPosition = _initialLocalPos;
            }
            if (gateCollider != null)
            {
                gateCollider.enabled = true;
            }
        }

        public void SetupController(int phase, Transform door, Collider doorCol, CheckpointCircleZone leftPad, CheckpointCircleZone rightPad)
        {
            phaseIndex = phase;
            gateDoorTransform = door;
            gateCollider = doorCol;
            circlePadLeft = leftPad;
            circlePadRight = rightPad;
            if (materiFase != null)
            {
                materiFase.idMateri = $"Materi_Fase{phase + 1}";
                materiFase.judulMateri = $"MATERI FASE {phase + 1}";
                materiFase.SyncPageCount();
            }
            if (gateDoorTransform != null)
            {
                _initialLocalPos = gateDoorTransform.localPosition;
            }
        }
    }
}
