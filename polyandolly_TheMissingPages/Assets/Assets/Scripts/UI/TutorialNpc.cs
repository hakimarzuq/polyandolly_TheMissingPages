using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using Chapter1.StudyMonument;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Komponen NPC interaktif penunjuk arah / pemandu tutorial.
    /// Dilengkapi dengan InteractableUI badge yang secara dinamis menampilkan tombol [X] (Gamepad) atau [E]/[F] (Keyboard)
    /// serta memutar badan menghadap pemain dan membuka UI dialog panduan saat pemain menekan tombol interaksi.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TutorialNpc : MonoBehaviour
    {
        [Header("NPC Identity & Content")]
        [Tooltip("Nama/Gelar NPC yang tampil di bagian atas UI panduan (contoh: 'PANDUAN CHAPTER 1: JEMBATAN KACA').")]
        [SerializeField] private string npcTitle = "PANDUAN CARA BERMAIN";

        [Tooltip("Daftar halaman penjelasan petunjuk cara bermain yang akan ditampilkan secara berurutan.")]
        [SerializeField] private List<TutorialPage> pages = new List<TutorialPage>();

        [Header("Interaction Settings")]
        [Tooltip("Jarak maksimal pemain dapat menekan tombol interaksi untuk berbicara dengan NPC.")]
        [SerializeField] private float interactDistance = 3.5f;

        [Tooltip("Offset vertikal badge tombol di atas kepala NPC.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 2.4f, 0f);

        [Header("Visual Elements")]
        [Tooltip("Bagian kepala NPC yang akan menoleh menghadap pemain.")]
        [SerializeField] private Transform headTransform;

        [Tooltip("Ikon tanda tanya (?) yang melayang di atas kepala NPC.")]
        [SerializeField] private Transform questionMarkIcon;

        [Tooltip("Kecepatan rotasi NPC saat menoleh ke arah pemain.")]
        [SerializeField] private float turnSpeed = 6.0f;

        [Header("Events")]
        public UnityEvent OnDialogClosed = new UnityEvent();

        [Header("Optional Study Material (Seperti Chapter 1)")]
        [SerializeField] private StudyMaterialConfig studyMaterial = new StudyMaterialConfig
        {
            idMateri = "",
            judulMateri = "MATERI GEOMETRI",
            jumlahHalaman = 0,
            tombolGeserKiriKanan = true,
            masukKeJurnal = true
        };
        [SerializeField] private int studyPhaseIndex = 0;
        [SerializeField] private bool showStudyMaterialOnly = false;

        private InteractableUI _interactUI;
        private BasePlayerController[] _cachedPlayers;
        private Vector3 _initialQuestionLocalPos;

        public string NpcTitle { get => npcTitle; set => npcTitle = value; }
        public List<TutorialPage> Pages => pages;
        public float InteractDistance { get => interactDistance; set => interactDistance = value; }
        public StudyMaterialConfig StudyMaterial => studyMaterial;

        private void OnValidate()
        {
            if (studyMaterial != null)
            {
                studyMaterial.SyncPageCount();
            }
        }

        private void Awake()
        {
            EnsureInteractUI();

            if (questionMarkIcon != null)
            {
                _initialQuestionLocalPos = questionMarkIcon.localPosition;
            }
        }

        private void Start()
        {
            EnsureInteractUI();
            _cachedPlayers = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            if (studyMaterial != null && studyMaterial.HasMaterial)
            {
                studyMaterial.SyncPageCount();
                StudyJournalManager.RegisterMaterial(studyMaterial);
            }
        }

        public void EnsureInteractUI()
        {
            if (_interactUI == null)
            {
                _interactUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, "Bicara", interactDistance);
            }

            if (_interactUI != null)
            {
                _interactUI.PromptAction = ActionPromptType.Interact;
                _interactUI.ActionLabel = "Bicara";
                _interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                _interactUI.MaxDistance = interactDistance;
                _interactUI.PromptOffset = promptOffset;
                _interactUI.enabled = true;
            }
        }

        private void Update()
        {
            // Jangan buka atau respon saat game sedang paused atau UI lain sedang terbuka
            bool isAnyUIOpen = TutorialGuideUI.IsOpen || (GeometryStudyGuideUI.Instance != null && GeometryStudyGuideUI.Instance.IsOpen);
            if (isAnyUIOpen || Time.timeScale == 0f)
            {
                if (_interactUI != null && _interactUI.enabled)
                {
                    _interactUI.enabled = false;
                }
                return;
            }

            if (_interactUI != null && !_interactUI.enabled)
            {
                _interactUI.enabled = true;
            }

            // Animasi melayang ringan tanda tanya (?)
            if (questionMarkIcon != null)
            {
                float bob = Mathf.Sin(Time.time * 2.5f) * 0.12f;
                questionMarkIcon.localPosition = _initialQuestionLocalPos + new Vector3(0f, bob, 0f);
                questionMarkIcon.Rotate(Vector3.up, 40f * Time.deltaTime, Space.World);
            }

            // Refresh cache pemain jika diperlukan
            if (_cachedPlayers == null || _cachedPlayers.Length == 0)
            {
                _cachedPlayers = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                if (_cachedPlayers == null || _cachedPlayers.Length == 0) return;
            }

            // Cari pemain terdekat
            BasePlayerController nearestPlayer = null;
            float nearestDistSqr = float.MaxValue;
            Vector3 myPos = transform.position;

            for (int i = 0; i < _cachedPlayers.Length; i++)
            {
                var p = _cachedPlayers[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;

                float dSqr = (p.transform.position - myPos).sqrMagnitude;
                if (dSqr < nearestDistSqr)
                {
                    nearestDistSqr = dSqr;
                    nearestPlayer = p;
                }
            }

            if (nearestPlayer == null) return;

            float nearestDist = Mathf.Sqrt(nearestDistSqr);

            // 1. Menoleh menghadap pemain jika berada dalam jangkauan wajar (≤ 8 meter)
            if (nearestDist <= 8.0f)
            {
                Vector3 lookDir = nearestPlayer.transform.position - transform.position;
                lookDir.y = 0f; // Rotasi horizontal saja
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(lookDir);
                    Transform rotTarget = (headTransform != null) ? headTransform : transform;
                    rotTarget.rotation = Quaternion.Slerp(rotTarget.rotation, targetRot, Time.deltaTime * turnSpeed);
                }
            }

            // 2. Deteksi input interaksi: hanya buka panduan jika pemain berada dalam jangkauan,
            // SEDANG MENGHADAP KE NPC (Vector3.Dot >= 0.25f), dan menekan tombol interaksi miliknya sendiri.
            for (int i = 0; i < _cachedPlayers.Length; i++)
            {
                var p = _cachedPlayers[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;

                Vector3 toNpc = transform.position - p.transform.position;
                toNpc.y = 0f;
                float dSqr = toNpc.sqrMagnitude;
                if (dSqr <= interactDistance * interactDistance && dSqr > 0.001f)
                {
                    // Facing check: pemain harus menghadap ke arah NPC
                    float dot = Vector3.Dot(p.transform.forward, toNpc.normalized);
                    if (dot >= 0.25f)
                    {
                        InputSourceType src = p.GetEffectiveInputSource();
                        Gamepad pad = p.GetEffectiveGamepad();

                        if (PlayerActionMapping.IsInteractPressed(src, pad))
                        {
                            OpenTutorialUI(p);
                            break;
                        }
                    }
                }
            }
        }

        public void OpenTutorialUI(BasePlayerController player)
        {
            bool hasStudy = studyMaterial != null && studyMaterial.HasMaterial;
            if ((showStudyMaterialOnly || pages == null || pages.Count == 0) && hasStudy)
            {
                OpenStudyMaterialOrFinish();
                return;
            }

            TutorialGuideUI.Instance.Open(npcTitle, pages, player, HandleTextDialogClosed);
        }

        private void HandleTextDialogClosed()
        {
            if (studyMaterial != null && studyMaterial.HasMaterial)
            {
                OpenStudyMaterialOrFinish();
                return;
            }

            HandleDialogClosed();
        }

        private void OpenStudyMaterialOrFinish()
        {
            GeometryStudyGuideUI studyUI = GeometryStudyGuideUI.Instance;
            if (studyUI == null)
            {
                studyUI = FindAnyObjectByType<GeometryStudyGuideUI>(FindObjectsInactive.Include);
            }

            if (studyUI != null && studyMaterial != null && studyMaterial.HasMaterial)
            {
                studyUI.OpenWithConfig(studyMaterial, studyPhaseIndex, HandleDialogClosed);
            }
            else
            {
                HandleDialogClosed();
            }
        }

        private void HandleDialogClosed()
        {
            OnDialogClosed?.Invoke();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactDistance);
        }
    }
}
