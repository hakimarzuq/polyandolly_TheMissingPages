using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter3.CapsuleRide;
using Chapter1.Common;
using PolyAndOlly.Core;

namespace Chapter2.CapsuleRide
{
    [Serializable]
    public class Fase2RowConfig
    {
        [Tooltip("Nama/Label baris (misal 'Baris 1')")]
        public string rowName = "Baris 1";

        [Tooltip("Apakah Player A yang menghadapi gerbang pertanyaan (true = Track A Pertanyaan, false = Track B Pertanyaan).")]
        public bool isPlayerAQuestion = true;

        [Header("Gerbang Pertanyaan (3 Bangun Ruang Melayang Polos)")]
        public Fase2TargetGate targetLane0; // Lajur Kiri
        public Fase2TargetGate targetLane1; // Lajur Tengah
        public Fase2TargetGate targetLane2; // Lajur Kanan

        [Header("Gerbang Jawaban (Panel Tunggal Hologram Menutupi 3 Jalur)")]
        public Fase2AnswerGate unifiedAnswerGate;

        [Header("Gerbang Jawaban Reference (Kompatibilitas 3 Lajur)")]
        public Fase2AnswerGate answerLane0; // Lajur Kiri
        public Fase2AnswerGate answerLane1; // Lajur Tengah
        public Fase2AnswerGate answerLane2; // Lajur Kanan

        [Header("Runtime State")]
        public BangunRuangType correctShape;
        public int correctLaneIndex;

        [Header("Override Menghilang (Opsional)")]
        [Tooltip("Aktifkan jika baris ini ingin menggunakan konfigurasi jarak/waktu menghilang tersendiri.")]
        public bool overrideVanish = false;
        public GateVanishMode vanishMode = GateVanishMode.Jarak;
        [Min(0.5f)] public float vanishDistance = 18f;
        [Min(0.05f)] public float vanishLeadTime = 2.4f;
        [Min(0.05f)] public float fadeDuration = 0.5f;
    }

    /// <summary>
    /// Manajer Sentral Fase 2 untuk Wahana Rel Ganda Q&A Bangun Ruang.
    /// Mengelola pengacakan 4 deret gerbang bergantian, sinkronisasi crash/respawn kedua kapsul,
    /// dan penyelesaian chapter di Stasiun Akhir (Stasiun C).
    /// </summary>
    public class Fase2QACoopManager : MonoBehaviour
    {
        public static Fase2QACoopManager Instance { get; private set; }

        [Header("Pods (Kapsul Fase 2)")]
        [SerializeField] private CapsulePodVehicle podPlayerA;
        [SerializeField] private CapsulePodVehicle podPlayerB;

        [Header("Stasiun & Checkpoint")]
        [SerializeField] private SimpleCheckpoint stationBCheckpoint;
        [SerializeField] private SimpleCheckpoint stationCCheckpoint;

        [Header("⚙ Pengaturan Menghilang Gerbang SOAL (Bangun Ruang Benar)")]
        [SerializeField] private GateVanishMode questionVanishMode = GateVanishMode.Jarak;
        [Tooltip("Jarak kapsul saat bangun ruang benar mulai bertransisi ke hologram tembus (meter).")]
        [SerializeField, Min(0.5f)] private float questionVanishDistance = 18f;
        [Tooltip("Waktu sebelum kapsul tiba saat bangun ruang mulai bertransisi (detik, jarak = leadTime * speed).")]
        [SerializeField, Min(0.05f)] private float questionVanishLeadTime = 2.4f;
        [Tooltip("Durasi transisi fade dari solid ke hologram transparan (detik).")]
        [SerializeField, Min(0.05f)] private float questionFadeDuration = 0.5f;

        [Header("⚙ Pengaturan Menghilang Gerbang JAWABAN (Panel Hologram)")]
        [SerializeField] private GateVanishMode answerVanishMode = GateVanishMode.Jarak;
        [Tooltip("Jarak kapsul saat panel jawaban mulai bertransisi ke hologram tembus (meter).")]
        [SerializeField, Min(0.5f)] private float answerVanishDistance = 18f;
        [Tooltip("Waktu sebelum kapsul tiba saat panel jawaban mulai bertransisi (detik, jarak = leadTime * speed).")]
        [SerializeField, Min(0.05f)] private float answerVanishLeadTime = 2.4f;
        [Tooltip("Durasi transisi fade dari solid ke hologram transparan (detik).")]
        [SerializeField, Min(0.05f)] private float answerFadeDuration = 0.5f;

        [Header("Deret Gerbang Q&A Bergantian")]
        [SerializeField] private List<Fase2RowConfig> rows = new List<Fase2RowConfig>();

        [Header("Audio")]
        [SerializeField] private AudioClip chapterCompleteFanfare;

        [Header("Chapter Transition")]
        [Tooltip("Jika true, langsung transisi ke chapter berikutnya saat kedua kapsul tiba. Nonaktifkan jika masih ada Adventure Zone setelah Fase 3.")]
        [SerializeField] private bool autoTransitionOnArrival = true;
        [SerializeField] private string nextSceneName = "SC_Chapter3-Revisi";
        [SerializeField] private float transitionDelay = 2.0f;
        [SerializeField] private float fadeDuration = 1.2f;

        private bool _isCompleted = false;
        private bool _isTransitioning = false;

        public CapsulePodVehicle PodPlayerA => podPlayerA;
        public CapsulePodVehicle PodPlayerB => podPlayerB;
        public List<Fase2RowConfig> Rows => rows;
        public bool IsCompleted => _isCompleted;
        public bool IsTransitioning => _isTransitioning;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) Destroy(gameObject);
        }

        private void OnValidate()
        {
            ApplyVanishSettingsToAllGates();
        }

        private void Start()
        {
            InitializePods();
            RandomizeAllRows();
            ApplyVanishSettingsToAllGates();
        }

        private void OnEnable()
        {
            CapsulePodVehicle.OnAnyPodCrashed += HandleAnyPodCrashed;
            if (podPlayerA != null) podPlayerA.OnArrivedAtDestination.AddListener(CheckArrivalCompletion);
            if (podPlayerB != null) podPlayerB.OnArrivedAtDestination.AddListener(CheckArrivalCompletion);
        }

        private void OnDisable()
        {
            CapsulePodVehicle.OnAnyPodCrashed -= HandleAnyPodCrashed;
            if (podPlayerA != null) podPlayerA.OnArrivedAtDestination.RemoveListener(CheckArrivalCompletion);
            if (podPlayerB != null) podPlayerB.OnArrivedAtDestination.RemoveListener(CheckArrivalCompletion);
            if (stationCCheckpoint != null) stationCCheckpoint.OnCheckpointActivated.RemoveListener(OnStationCCheckpointActivated);
        }

        private void InitializePods()
        {
            if (stationBCheckpoint == null)
            {
                var cp1 = GameObject.Find("Checkpoint_2_Fase2End") ?? GameObject.Find("Checkpoint_1_Fase1End");
                if (cp1 != null) stationBCheckpoint = cp1.GetComponent<SimpleCheckpoint>();
            }

            if (stationCCheckpoint == null)
            {
                var cp2 = GameObject.Find("Checkpoint_3_Finish") ?? GameObject.Find("Checkpoint_2_Finish");
                if (cp2 != null) stationCCheckpoint = cp2.GetComponent<SimpleCheckpoint>();
            }

            if (stationCCheckpoint != null)
            {
                stationCCheckpoint.OnCheckpointActivated.AddListener(OnStationCCheckpointActivated);
            }

            // Sinkronisasi keberangkatan kapsul Fase 2 (kedua pemain harus naik sebelum meluncur)
            if (podPlayerA != null && podPlayerB != null)
            {
                podPlayerA.WaitForPartner = true;
                podPlayerA.PartnerVehicle = podPlayerB;

                podPlayerB.WaitForPartner = true;
                podPlayerB.PartnerVehicle = podPlayerA;
            }

            // Pasang pod ke gerbang jawaban & pertanyaan untuk proximity detection
            WirePodsToAnswerGates();
        }

        public void WirePodsToAnswerGates()
        {
            foreach (var row in rows)
            {
                if (row == null) continue;
                // Jika isPlayerAQuestion == true:
                // Track A adalah pertanyaan (Player A), Track B adalah jawaban (Player B).
                // Jika isPlayerAQuestion == false:
                // Track B adalah pertanyaan (Player B), Track A adalah jawaban (Player A).
                CapsulePodVehicle answerPod = row.isPlayerAQuestion ? podPlayerB : podPlayerA;
                CapsulePodVehicle questionPod = row.isPlayerAQuestion ? podPlayerA : podPlayerB;

                if (row.unifiedAnswerGate != null) row.unifiedAnswerGate.SetTargetPod(answerPod);
                if (row.answerLane0 != null) row.answerLane0.SetTargetPod(answerPod);
                if (row.answerLane1 != null && row.answerLane1 != row.unifiedAnswerGate) row.answerLane1.SetTargetPod(answerPod);
                if (row.answerLane2 != null && row.answerLane2 != row.unifiedAnswerGate) row.answerLane2.SetTargetPod(answerPod);

                if (row.targetLane0 != null) row.targetLane0.SetTargetPod(questionPod);
                if (row.targetLane1 != null) row.targetLane1.SetTargetPod(questionPod);
                if (row.targetLane2 != null) row.targetLane2.SetTargetPod(questionPod);
            }
        }

        /// <summary>
        /// Menerapkan konfigurasi jarak/waktu menghilang (transisi hologram) ke seluruh gerbang di semua baris.
        /// Dapat dipanggil di Inspector secara live maupun saat runtime.
        /// </summary>
        public void ApplyVanishSettingsToAllGates()
        {
            if (rows == null) return;

            foreach (var row in rows)
            {
                if (row == null) continue;

                GateVanishMode qMode = row.overrideVanish ? row.vanishMode : questionVanishMode;
                float qDist = row.overrideVanish ? row.vanishDistance : questionVanishDistance;
                float qLead = row.overrideVanish ? row.vanishLeadTime : questionVanishLeadTime;
                float qFade = row.overrideVanish ? row.fadeDuration : questionFadeDuration;

                GateVanishMode aMode = row.overrideVanish ? row.vanishMode : answerVanishMode;
                float aDist = row.overrideVanish ? row.vanishDistance : answerVanishDistance;
                float aLead = row.overrideVanish ? row.vanishLeadTime : answerVanishLeadTime;
                float aFade = row.overrideVanish ? row.fadeDuration : answerFadeDuration;

                // Terapkan ke gerbang pertanyaan (3 lajur)
                if (row.targetLane0 != null) row.targetLane0.ApplyVanishSettings(qMode, qDist, qLead, qFade);
                if (row.targetLane1 != null) row.targetLane1.ApplyVanishSettings(qMode, qDist, qLead, qFade);
                if (row.targetLane2 != null) row.targetLane2.ApplyVanishSettings(qMode, qDist, qLead, qFade);

                // Terapkan ke gerbang jawaban (panel tunggal / 3 lajur)
                if (row.unifiedAnswerGate != null) row.unifiedAnswerGate.ApplyVanishSettings(aMode, aDist, aLead, aFade);
                if (row.answerLane0 != null && row.answerLane0 != row.unifiedAnswerGate) row.answerLane0.ApplyVanishSettings(aMode, aDist, aLead, aFade);
                if (row.answerLane1 != null && row.answerLane1 != row.unifiedAnswerGate) row.answerLane1.ApplyVanishSettings(aMode, aDist, aLead, aFade);
                if (row.answerLane2 != null && row.answerLane2 != row.unifiedAnswerGate) row.answerLane2.ApplyVanishSettings(aMode, aDist, aLead, aFade);
            }
        }

        /// <summary>
        /// Mengacak ulang pertanyaan dan jawaban untuk seluruh baris Fase 2.
        /// Menjamin setiap baris pasti memiliki jawaban benar yang cocok dengan salah satu dari 3 lajur.
        /// </summary>
        public void RandomizeAllRows()
        {
            var allShapes = new List<BangunRuangType>
            {
                BangunRuangType.Kubus,
                BangunRuangType.Balok,
                BangunRuangType.Bola,
                BangunRuangType.Tabung,
                BangunRuangType.Kerucut,
                BangunRuangType.Prisma,
                BangunRuangType.Limas
            };

            for (int r = 0; r < rows.Count; r++)
            {
                var row = rows[r];
                if (row == null) continue;

                // Kocok daftar bangun ruang
                ShuffleList(allShapes);

                // Ambil 3 bangun ruang unik untuk 3 lajur
                BangunRuangType shape0 = allShapes[0];
                BangunRuangType shape1 = allShapes[1];
                BangunRuangType shape2 = allShapes[2];

                // Pilih salah satu lajur secara acak sebagai jawaban benar (0, 1, atau 2)
                int correctLane = UnityEngine.Random.Range(0, 3);
                BangunRuangType correctShape = (correctLane == 0) ? shape0 : (correctLane == 1 ? shape1 : shape2);

                row.correctShape = correctShape;
                row.correctLaneIndex = correctLane;

                // Konfigurasi target gerbang di 3 lajur (hanya yang benar akan bertransisi ke hologram)
                if (row.targetLane0 != null) row.targetLane0.Configure(shape0, correctLane == 0, 0);
                if (row.targetLane1 != null) row.targetLane1.Configure(shape1, correctLane == 1, 1);
                if (row.targetLane2 != null) row.targetLane2.Configure(shape2, correctLane == 2, 2);

                // Konfigurasi panel gerbang jawaban pada rel pasangan
                if (row.unifiedAnswerGate != null) row.unifiedAnswerGate.SetAnswer(correctShape, 1);
                if (row.answerLane0 != null) row.answerLane0.SetAnswer(correctShape, 0);
                if (row.answerLane1 != null && row.answerLane1 != row.unifiedAnswerGate) row.answerLane1.SetAnswer(correctShape, 1);
                if (row.answerLane2 != null && row.answerLane2 != row.unifiedAnswerGate) row.answerLane2.SetAnswer(correctShape, 2);

                Debug.Log($"<color=cyan>[Fase2QACoopManager]</color> {row.rowName}: " +
                          $"Target={(row.isPlayerAQuestion ? "Player A" : "Player B")} | " +
                          $"Lajur 0={shape0}, Lajur 1={shape1}, Lajur 2={shape2} | " +
                          $"BENAR={correctShape} (Lajur {correctLane}) - Dipasang di Panel Jawaban Hologram");
            }
        }

        private void ShuffleList<T>(List<T> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                int rnd = UnityEngine.Random.Range(i, list.Count);
                T temp = list[i];
                list[i] = list[rnd];
                list[rnd] = temp;
            }
        }

        private void HandleAnyPodCrashed(CapsulePodVehicle crashedPod)
        {
            Debug.LogWarning($"<color=orange>[Fase2QACoopManager]</color> Salah satu kapsul menabrak rintangan! Me-reset kedua kapsul ke Stasiun B dan mengacak ulang pertanyaan.");

            // Reset kedua pod ke Stasiun B
            if (podPlayerA != null && podPlayerA != crashedPod)
            {
                if (podPlayerA.IsMounted)
                {
                    podPlayerA.Crash();
                }
            }
            if (podPlayerB != null && podPlayerB != crashedPod)
            {
                if (podPlayerB.IsMounted)
                {
                    podPlayerB.Crash();
                }
            }

            // Reset seluruh gerbang (Question & Answer) ke kondisi tertutup / aktif
            ResetAllGates();

            // Acak ulang seluruh baris pertanyaan & jawaban
            RandomizeAllRows();
        }

        public void ResetAllGates()
        {
            foreach (var r in rows)
            {
                if (r == null) continue;
                if (r.targetLane0 != null) r.targetLane0.ResetGate();
                if (r.targetLane1 != null) r.targetLane1.ResetGate();
                if (r.targetLane2 != null) r.targetLane2.ResetGate();

                if (r.unifiedAnswerGate != null) r.unifiedAnswerGate.ResetGate();
                if (r.answerLane0 != null && r.answerLane0 != r.unifiedAnswerGate) r.answerLane0.ResetGate();
                if (r.answerLane1 != null && r.answerLane1 != r.unifiedAnswerGate) r.answerLane1.ResetGate();
                if (r.answerLane2 != null && r.answerLane2 != r.unifiedAnswerGate) r.answerLane2.ResetGate();
            }

            ApplyVanishSettingsToAllGates();
        }

        private void CheckArrivalCompletion()
        {
            bool podAArrived = podPlayerA == null || podPlayerA.TrackProgress >= 0.99f;
            bool podBArrived = podPlayerB == null || podPlayerB.TrackProgress >= 0.99f;

            if (podAArrived && podBArrived && !_isCompleted)
            {
                Debug.Log("<color=lime><b>[Fase2QACoopManager] KEDUA PEMAIN BERHASIL MENYELESAIKAN FASE 2! CHAPTER 2 REVISI SELESAI!</b></color>");

                if (stationCCheckpoint != null)
                {
                    PlayerRespawnSystem.SetActiveCheckpoint(stationCCheckpoint);
                }

                if (chapterCompleteFanfare != null)
                {
                    if (PolyAndOlly.Audio.AudioManager.Instance != null)
                        PolyAndOlly.Audio.AudioManager.Instance.PlayClip(chapterCompleteFanfare, PolyAndOlly.Audio.AudioManager.Library?.fanfareGroup, 0.95f, 1f, null, 0f);
                    else
                        AudioSource.PlayClipAtPoint(chapterCompleteFanfare, transform.position, 1.0f);
                }

                if (autoTransitionOnArrival)
                {
                    TriggerChapterCompletion();
                }
                else
                {
                    _isCompleted = true;
                    Debug.Log("<color=cyan>[Fase2QACoopManager]</color> Kedua pemain tiba di Stasiun D! Melanjutkan ke Adventure Zone akhir sebelum Gerbang Chapter 3.");
                }
            }
        }

        private void OnStationCCheckpointActivated()
        {
            if (autoTransitionOnArrival && !_isTransitioning)
            {
                TriggerChapterCompletion();
            }
        }

        public void TriggerChapterCompletion()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;
            _isCompleted = true;
            StartCoroutine(TransitionToNextChapterRoutine());
        }

        private IEnumerator TransitionToNextChapterRoutine()
        {
            if (transitionDelay > 0f)
            {
                yield return new WaitForSeconds(transitionDelay);
            }

            // Gunakan SceneTransitionTrigger pada stationCCheckpoint atau buat instance dinamis
            SceneTransitionTrigger stt = null;
            if (stationCCheckpoint != null)
            {
                stt = stationCCheckpoint.GetComponent<SceneTransitionTrigger>();
                if (stt == null)
                {
                    stt = stationCCheckpoint.gameObject.AddComponent<SceneTransitionTrigger>();
                }
            }
            else
            {
                stt = gameObject.AddComponent<SceneTransitionTrigger>();
            }

            stt.TargetSceneName = nextSceneName;
            stt.TriggerSceneTransition(nextSceneName);
        }
    }
}
