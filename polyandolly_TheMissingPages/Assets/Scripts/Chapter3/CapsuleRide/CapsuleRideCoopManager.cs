using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;
using Chapter2.CapsuleRide;

namespace Chapter3.CapsuleRide
{
    public enum CapsuleTripPhase
    {
        Trip1_Player1,  // Player 1 menaiki Kapsul 1 ke Stasiun B; Player 2 di Stasiun A membuka gerbang Posisi A
        Trip2_Player2,  // Player 2 menaiki Kapsul 2 ke Stasiun B; Player 1 di Stasiun B membuka gerbang Posisi B
        Completed       // Kedua pemain telah tiba dengan selamat di Stasiun B
    }

    [System.Serializable]
    public struct ShapeVisualCatalogEntry
    {
        public BangunRuangType shapeType;
        public GameObject prefab;
    }

    [System.Serializable]
    public class GateRowData
    {
        public string rowName = "Row 1";
        public RotatingBarrierGate lane0Gate;
        public RotatingBarrierGate lane1Gate;
        public RotatingBarrierGate lane2Gate;

        public RotatingBarrierGate GetGateForLane(int lane)
        {
            if (lane == 0) return lane0Gate;
            if (lane == 1) return lane1Gate;
            return lane2Gate;
        }

        public List<RotatingBarrierGate> GetAllGates()
        {
            var list = new List<RotatingBarrierGate>(3);
            if (lane0Gate != null) list.Add(lane0Gate);
            if (lane1Gate != null) list.Add(lane1Gate);
            if (lane2Gate != null) list.Add(lane2Gate);
            return list;
        }
    }

    /// <summary>
    /// Manajer Alur Co-op Wahana Kapsul Chapter 3:
    /// - Stasiun A (Start): Tombol Persegi, Layang-layang, Segitiga, Lingkaran (Posisi A)
    /// - Stasiun B (End): Tombol Belah Ketupat, Trapesium, Jajar Genjang, Segi Lima (Posisi B)
    /// - Kapsul 1 & Kapsul 2 berada berdampingan di Stasiun A (Lajur Kiri & Lajur Kanan)
    /// - Alur: Player 1 naik Kapsul 1 -> Player 2 tekan tombol Posisi A -> Player 1 tiba di Stasiun B
    ///   -> Gantian Player 2 naik Kapsul 2 -> Player 1 di Stasiun B tekan tombol Posisi B -> Keduanya sampai!
    /// </summary>
    [DisallowMultipleComponent]
    public class CapsuleRideCoopManager : MonoBehaviour
    {
        private static CapsuleRideCoopManager _instance;
        public static CapsuleRideCoopManager Instance => _instance;

        [Header("Capsules (Berdampingan di Stasiun A)")]
        [SerializeField] private CapsulePodVehicle pod1;
        [SerializeField] private CapsulePodVehicle pod2;

        [Header("Posisi A (Start Station) - Gerbang & Tombol")]
        [SerializeField] private RotatingBarrierGate gateSquare;
        [SerializeField] private RotatingBarrierGate gateKite;
        [SerializeField] private RotatingBarrierGate gateTriangle;
        [SerializeField] private RotatingBarrierGate gateCircle;

        [SerializeField] private ShapePressureButton btnSquare;
        [SerializeField] private ShapePressureButton btnKite;
        [SerializeField] private ShapePressureButton btnTriangle;
        [SerializeField] private ShapePressureButton btnCircle;

        [Header("Posisi B (End Station) - Gerbang & Tombol")]
        [SerializeField] private RotatingBarrierGate gateRhombus;
        [SerializeField] private RotatingBarrierGate gateTrapezoid;
        [SerializeField] private RotatingBarrierGate gateParallelogram;
        [SerializeField] private RotatingBarrierGate gatePentagon;

        [SerializeField] private ShapePressureButton btnRhombus;
        [SerializeField] private ShapePressureButton btnTrapezoid;
        [SerializeField] private ShapePressureButton btnParallelogram;
        [SerializeField] private ShapePressureButton btnPentagon;

        [Header("Dynamic Co-op Lists (Chapter 2 Bangun Ruang / Custom)")]
        [SerializeField] private bool useDynamicLists = false;
        [SerializeField] private List<RotatingBarrierGate> trip1Gates = new List<RotatingBarrierGate>();
        [SerializeField] private List<ShapePressureButton> trip1Buttons = new List<ShapePressureButton>();
        [SerializeField] private List<RotatingBarrierGate> trip2Gates = new List<RotatingBarrierGate>();
        [SerializeField] private List<ShapePressureButton> trip2Buttons = new List<ShapePressureButton>();

        [Header("6-Gate Randomized Architecture (Chapter 2 Revisi)")]
        [SerializeField] private bool useRandomizedGateRows = true;
        [Tooltip("Jika true, semua 3 lajur tiap baris menampilkan allowedButtonShapes; jika false, 1 lajur sesuai tombol + 2 lajur bangun ruang pengecoh.")]
        [SerializeField] private bool restrictAllLanesToAllowedShapes = false;
        [SerializeField] private List<GateRowData> gateRows = new List<GateRowData>();
        [SerializeField] private List<BangunRuangType> allowedButtonShapes = new List<BangunRuangType>();
        [SerializeField] private List<BangunRuangType> distractorShapes = new List<BangunRuangType>();
        [SerializeField] private List<ShapeVisualCatalogEntry> shapeVisualCatalog = new List<ShapeVisualCatalogEntry>();

        [Header("Alur Perjalanan Aktif")]
        [SerializeField] private CapsuleTripPhase currentPhase = CapsuleTripPhase.Trip1_Player1;

        public CapsuleTripPhase CurrentPhase => currentPhase;
        public CapsulePodVehicle Pod1 => pod1;
        public CapsulePodVehicle Pod2 => pod2;
        public bool UseDynamicLists { get => useDynamicLists; set => useDynamicLists = value; }
        public bool UseRandomizedGateRows { get => useRandomizedGateRows; set => useRandomizedGateRows = value; }
        public bool RestrictAllLanesToAllowedShapes { get => restrictAllLanesToAllowedShapes; set => restrictAllLanesToAllowedShapes = value; }
        public List<GateRowData> GateRows => gateRows;
        public List<BangunRuangType> AllowedButtonShapes => allowedButtonShapes;
        public List<BangunRuangType> DistractorShapes => distractorShapes;
        public List<RotatingBarrierGate> Trip1Gates => trip1Gates;
        public List<ShapePressureButton> Trip1Buttons => trip1Buttons;
        public List<RotatingBarrierGate> Trip2Gates => trip2Gates;
        public List<ShapePressureButton> Trip2Buttons => trip2Buttons;

        private void Awake()
        {
            _instance = this;
            ResolveReferences();
        }

        private void Start()
        {
            InitializePhase1();
            RegisterEvents();
        }

        public void ResolveReferences()
        {
            if (pod1 == null)
            {
                var tr = transform.Find("Capsule_Pod_1");
                var go = tr != null ? tr.gameObject : GameObject.Find("Capsule_Pod_1");
                if (go != null) pod1 = go.GetComponent<CapsulePodVehicle>();
            }
            if (pod2 == null)
            {
                var tr = transform.Find("Capsule_Pod_2");
                var go = tr != null ? tr.gameObject : GameObject.Find("Capsule_Pod_2");
                if (go != null) pod2 = go.GetComponent<CapsulePodVehicle>();
            }

            // Gates Posisi A
            if (gateSquare == null) gateSquare = FindGate("Gate_Square");
            if (gateKite == null) gateKite = FindGate("Gate_Kite");
            if (gateTriangle == null) gateTriangle = FindGate("Gate_Triangle");
            if (gateCircle == null) gateCircle = FindGate("Gate_Circle");

            // Buttons Posisi A
            if (btnSquare == null) btnSquare = FindButton("Button_Square");
            if (btnKite == null) btnKite = FindButton("Button_Kite");
            if (btnTriangle == null) btnTriangle = FindButton("Button_Triangle");
            if (btnCircle == null) btnCircle = FindButton("Button_Circle");

            // Gates Posisi B
            if (gateRhombus == null) gateRhombus = FindGate("Gate_Rhombus");
            if (gateTrapezoid == null) gateTrapezoid = FindGate("Gate_Trapezoid");
            if (gateParallelogram == null) gateParallelogram = FindGate("Gate_Parallelogram");
            if (gatePentagon == null) gatePentagon = FindGate("Gate_Pentagon");

            // Buttons Posisi B
            if (btnRhombus == null) btnRhombus = FindButton("Button_Rhombus");
            if (btnTrapezoid == null) btnTrapezoid = FindButton("Button_Trapezoid");
            if (btnParallelogram == null) btnParallelogram = FindButton("Button_Parallelogram");
            if (btnPentagon == null) btnPentagon = FindButton("Button_Pentagon");
        }

        private RotatingBarrierGate FindGate(string name)
        {
            var tr = transform.Find(name);
            var go = tr != null ? tr.gameObject : GameObject.Find(name);
            return go != null ? go.GetComponent<RotatingBarrierGate>() : null;
        }

        private ShapePressureButton FindButton(string name)
        {
            var tr = transform.Find(name);
            if (tr == null)
            {
                var startP = transform.Find("Start_Station_Platform");
                if (startP != null) tr = startP.Find(name);
            }
            if (tr == null)
            {
                var endP = transform.Find("End_Station_Platform");
                if (endP != null) tr = endP.Find(name);
            }
            var go = tr != null ? tr.gameObject : GameObject.Find(name);
            return go != null ? go.GetComponent<ShapePressureButton>() : null;
        }

        private void RegisterEvents()
        {
            if (pod1 != null)
            {
                pod1.OnArrivedAtDestination.RemoveListener(OnPod1Arrived);
                pod1.OnArrivedAtDestination.AddListener(OnPod1Arrived);
            }
            if (pod2 != null)
            {
                pod2.OnArrivedAtDestination.RemoveListener(OnPod2Arrived);
                pod2.OnArrivedAtDestination.AddListener(OnPod2Arrived);
            }
        }

        /// <summary>
        /// Inisialisasi Trip 1: Player 1 berangkat dari Stasiun A ke Stasiun B.
        /// Seluruh gerbang (baik Posisi A maupun Posisi B) berstatus TERTUTUP sejak awal!
        /// </summary>
        public void InitializePhase1()
        {
            currentPhase = CapsuleTripPhase.Trip1_Player1;

            if (useRandomizedGateRows)
            {
                RandomizeAllGateRows();
            }
            else if (useDynamicLists)
            {
                if (trip1Gates != null) foreach (var g in trip1Gates) SetGateOpen(g, false);
                if (trip2Gates != null) foreach (var g in trip2Gates) SetGateOpen(g, false);
            }
            else
            {
                // Gerbang Posisi A ditutup (harus dibuka oleh Player 2 di Stasiun A)
                SetGateOpen(gateSquare, false);
                SetGateOpen(gateKite, false);
                SetGateOpen(gateTriangle, false);
                SetGateOpen(gateCircle, false);

                // Gerbang Posisi B juga TERTUTUP sejak awal sesuai instruksi!
                SetGateOpen(gateParallelogram, false);
                SetGateOpen(gateRhombus, false);
                SetGateOpen(gateTrapezoid, false);
                SetGateOpen(gatePentagon, false);
            }

            // Kapsul 1 siap dinaiki di Lajur 1 (Tengah) jika mode 1 kapsul, atau Lajur 0 (Kiri) jika mode 2 kapsul
            if (pod1 != null)
            {
                pod1.InitialStartLane = (pod2 == null) ? 1 : 0;
                if (pod1.RequiredStudyGate != null && !pod1.RequiredStudyGate.IsGateOpened)
                {
                    pod1.SetLocked(true, "Materi Belum Dibaca");
                }
                else
                {
                    pod1.SetLocked(false);
                }
            }

            // Kapsul 2 menunggu di Lajur 2 (Kanan) berdampingan dengan Kapsul 1 jika ada
            if (pod2 != null)
            {
                pod2.SetLocked(true, "Tunggu Player 1 Tiba di Stasiun B");
                pod2.InitialStartLane = 2;
            }

            RefreshAllButtonLabels();
            Debug.Log("<color=cyan>[CapsuleCoopManager]</color> Fase 1 Dimulai: Seluruh gerbang TERTUTUP. Player 1 menaiki Kapsul 1, Player 2 menekan tombol Posisi A!");
        }

        public GameObject ResolveShapeVisualPrefab(BangunRuangType type)
        {
            if (shapeVisualCatalog != null)
            {
                for (int i = 0; i < shapeVisualCatalog.Count; i++)
                {
                    if (shapeVisualCatalog[i].shapeType == type && shapeVisualCatalog[i].prefab != null)
                        return shapeVisualCatalog[i].prefab;
                }
            }
            return null;
        }

        private static List<BangunRuangType> BuildBalancedNoConsecutiveOrder(List<BangunRuangType> pool, int count)
        {
            var order = new List<BangunRuangType>(count);
            for (int i = 0; i < count; i++)
                order.Add(pool[i % pool.Count]);

            for (int attempt = 0; attempt < 48; attempt++)
            {
                for (int i = 0; i < order.Count; i++)
                {
                    int rnd = UnityEngine.Random.Range(i, order.Count);
                    (order[i], order[rnd]) = (order[rnd], order[i]);
                }

                bool hasConsecutiveRepeat = false;
                for (int i = 1; i < order.Count; i++)
                {
                    if (order[i] == order[i - 1])
                    {
                        hasConsecutiveRepeat = true;
                        break;
                    }
                }
                if (!hasConsecutiveRepeat) return order;
            }

            // Deterministic repair swap jika shuffle acak masih menyisakan duplikat bersebelahan
            for (int i = 1; i < order.Count; i++)
            {
                if (order[i] == order[i - 1])
                {
                    for (int j = 0; j < order.Count; j++)
                    {
                        if (order[j] != order[i - 1] &&
                            (i + 1 >= order.Count || order[j] != order[i + 1]) &&
                            (j == 0 || order[i] != order[j - 1]) &&
                            (j + 1 >= order.Count || order[i] != order[j + 1]))
                        {
                            (order[i], order[j]) = (order[j], order[i]);
                            break;
                        }
                    }
                }
            }
            return order;
        }

        /// <summary>
        /// Mengacak ulang seluruh 6 deret gerbang:
        /// - Tiap baris berisi TEPAAT 1 bangun ruang dari tombol stasiun + 2 bangun ruang pengecoh (non-tombol).
        /// - Bangun ruang target antar-baris berurutan DIJAMIN tidak sama berturut-turut.
        /// - Re-bind tombol stasiun sehingga tombol selalu membuka gerbang target yang sesuai.
        /// </summary>
        public void RandomizeAllGateRows()
        {
            if (!useRandomizedGateRows || gateRows == null || gateRows.Count == 0) return;
            if (allowedButtonShapes == null || allowedButtonShapes.Count < 2) return;

            List<BangunRuangType> targetPerShape = BuildBalancedNoConsecutiveOrder(allowedButtonShapes, gateRows.Count);

            // Mapping dari bentuk tombol ke daftar gerbang target yang dapat dibuka
            Dictionary<BangunRuangType, List<RotatingBarrierGate>> shapeToGates = new Dictionary<BangunRuangType, List<RotatingBarrierGate>>();
            foreach (var s in allowedButtonShapes)
            {
                shapeToGates[s] = new List<RotatingBarrierGate>();
            }

            // Pool distractor: seluruh bangun ruang di luar tombol aktif (wajib menolak Torus)
            List<BangunRuangType> validDistractors = new List<BangunRuangType>();
            if (distractorShapes != null)
            {
                foreach (var d in distractorShapes)
                {
                    if (d != BangunRuangType.Torus && !allowedButtonShapes.Contains(d) && !validDistractors.Contains(d))
                        validDistractors.Add(d);
                }
            }
            if (validDistractors.Count < 2)
            {
                foreach (BangunRuangType t in Enum.GetValues(typeof(BangunRuangType)))
                {
                    if (t != BangunRuangType.Torus && !allowedButtonShapes.Contains(t) && !validDistractors.Contains(t))
                        validDistractors.Add(t);
                }
            }

            int lastTargetLane = -1;
            int sameLaneStreak = 0;

            for (int r = 0; r < gateRows.Count; r++)
            {
                var row = gateRows[r];
                if (row == null) continue;

                BangunRuangType targetShape = targetPerShape[r];
                int targetLane = UnityEngine.Random.Range(0, 3); // 0 = Kiri, 1 = Tengah, 2 = Kanan
                if (targetLane == lastTargetLane && sameLaneStreak >= 1)
                {
                    targetLane = (targetLane + UnityEngine.Random.Range(1, 3)) % 3;
                }
                sameLaneStreak = (targetLane == lastTargetLane) ? sameLaneStreak + 1 : 0;
                lastTargetLane = targetLane;

                List<BangunRuangType> dPool = new List<BangunRuangType>(validDistractors);
                for (int i = 0; i < dPool.Count; i++)
                {
                    int rnd = UnityEngine.Random.Range(i, dPool.Count);
                    (dPool[i], dPool[rnd]) = (dPool[rnd], dPool[i]);
                }
                BangunRuangType distractor0 = dPool.Count > 0 ? dPool[0] : BangunRuangType.Prisma;
                BangunRuangType distractor1 = dPool.Count > 1 ? dPool[1] : distractor0;

                int distIdx = 0;
                for (int lane = 0; lane < 3; lane++)
                {
                    var gate = row.GetGateForLane(lane);
                    if (gate == null) continue;

                    if (lane == targetLane)
                    {
                        gate.ConfigureRuntimeShape(targetShape, lane, isStaticLocked: false, ResolveShapeVisualPrefab(targetShape));
                        gate.SetOpen(false);
                        shapeToGates[targetShape].Add(gate);
                    }
                    else
                    {
                        BangunRuangType dShape = (distIdx == 0) ? distractor0 : distractor1;
                        distIdx++;
                        gate.ConfigureRuntimeShape(dShape, lane, isStaticLocked: true, ResolveShapeVisualPrefab(dShape));
                        gate.SetOpen(false);
                    }
                }
            }

            // Pasang ulang tombol stasiun awal dan akhir ke gerbang-gerbang target
            WireButtonsToShapeGates(trip1Buttons, shapeToGates);
            WireButtonsToShapeGates(trip2Buttons, shapeToGates);

            RefreshAllButtonLabels();
            Debug.Log($"<color=cyan>[CapsuleRideCoopManager]</color> RandomizeAllGateRows: {gateRows.Count} baris gate pada {gameObject.name} diacak ulang (1 target + 2 pengecoh/baris, tanpa bentuk berurutan sama)!");
        }

        private void WireButtonsToShapeGates(List<ShapePressureButton> buttons, Dictionary<BangunRuangType, List<RotatingBarrierGate>> shapeToGates)
        {
            if (buttons == null) return;
            foreach (var btn in buttons)
            {
                if (btn == null) continue;
                BangunRuangType bShape = btn.BangunRuangType;
                if (shapeToGates.TryGetValue(bShape, out var matchingGates) && matchingGates.Count > 0)
                {
                    var primary = matchingGates[0];
                    var others = matchingGates.Count > 1 ? matchingGates.GetRange(1, matchingGates.Count - 1) : null;
                    btn.ConfigureLinkedGates(primary, others);
                }
            }
        }

        /// <summary>
        /// Dipanggil saat Player 1 tiba di Stasiun B (atau Player 2 pada Trip 2 dalam mode 1 kapsul).
        /// Mengaktifkan Trip 2: Gantian Player 2 berangkat dari Stasiun A.
        /// Seluruh gerbang tetap TERTUTUP, dan Player 1 yang sudah di Stasiun B menekan tombol Posisi B untuk membuka jalan bagi Player 2.
        /// </summary>
        public void OnPod1Arrived()
        {
            // Jika dalam mode 1 kapsul (pod2 == null) dan ini adalah kedatangan Trip 2:
            if (currentPhase == CapsuleTripPhase.Trip2_Player2 && pod2 == null)
            {
                OnPod2Arrived();
                return;
            }

            currentPhase = CapsuleTripPhase.Trip2_Player2;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch2StationBell?.Play(0.88f);
            }

            // Seluruh gerbang tertutup untuk Trip 2
            if (useRandomizedGateRows)
            {
                if (gateRows != null)
                {
                    foreach (var row in gateRows)
                    {
                        if (row == null) continue;
                        foreach (var g in row.GetAllGates()) SetGateOpen(g, false);
                    }
                }
            }
            else if (useDynamicLists)
            {
                if (trip1Gates != null) foreach (var g in trip1Gates) SetGateOpen(g, false);
                if (trip2Gates != null) foreach (var g in trip2Gates) SetGateOpen(g, false);
            }
            else
            {
                SetGateOpen(gateSquare, false);
                SetGateOpen(gateKite, false);
                SetGateOpen(gateTriangle, false);
                SetGateOpen(gateCircle, false);

                SetGateOpen(gateParallelogram, false);
                SetGateOpen(gateRhombus, false);
                SetGateOpen(gateTrapezoid, false);
                SetGateOpen(gatePentagon, false);
            }

            if (pod2 != null)
            {
                // Mode 2 Kapsul: Kapsul 1 selesai & dikunci, Kapsul 2 dibuka untuk Player 2
                if (pod1 != null) pod1.SetLocked(true, "Player 1 Telah Sampai");
                pod2.SetLocked(false);
                Debug.Log("<color=green>[CapsuleCoopManager]</color> Player 1 TIBA DI STASIUN B! Gantian Player 2 menaiki Kapsul 2. Player 1 buka tombol Posisi B!");
            }
            else
            {
                // Mode 1 Kapsul: Kapsul 1 otomatis RESPAWN kembali ke Stasiun A (jalur tengah) untuk Player 2!
                if (pod1 != null)
                {
                    pod1.ResetToStartStation();
                    pod1.SetLocked(false);
                }
                Debug.Log("<color=green>[CapsuleCoopManager]</color> Player 1 TIBA DI STASIUN B! Kapsul 1 otomatis RESPAWN ke Stasiun A (jalur tengah) untuk Player 2!");
            }

            RefreshAllButtonLabels();
        }

        /// <summary>
        /// Dipanggil saat Player 2 tiba di Stasiun B.
        /// Kedua pemain telah berhasil menyelesaikan wahana kapsul.
        /// </summary>
        public void OnPod2Arrived()
        {
            currentPhase = CapsuleTripPhase.Completed;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.sharedPhaseFanfare?.Play(0.95f);
            }

            if (pod1 != null) pod1.SetLocked(true, "Fase Selesai");
            if (pod2 != null) pod2.SetLocked(true, "Fase Selesai");

            // Buka seluruh gerbang
            if (useRandomizedGateRows)
            {
                if (gateRows != null)
                {
                    foreach (var row in gateRows)
                    {
                        if (row == null) continue;
                        foreach (var g in row.GetAllGates()) SetGateOpen(g, true);
                    }
                }
            }
            else if (useDynamicLists)
            {
                if (trip1Gates != null) foreach (var g in trip1Gates) SetGateOpen(g, true);
                if (trip2Gates != null) foreach (var g in trip2Gates) SetGateOpen(g, true);
            }
            else
            {
                SetGateOpen(gateSquare, true);
                SetGateOpen(gateKite, true);
                SetGateOpen(gateTriangle, true);
                SetGateOpen(gateCircle, true);
                SetGateOpen(gateParallelogram, true);
                SetGateOpen(gateRhombus, true);
                SetGateOpen(gateTrapezoid, true);
                SetGateOpen(gatePentagon, true);
            }

            RefreshAllButtonLabels();
            Debug.Log("<color=green><b>[CapsuleCoopManager] SUKSES CO-OP! Kedua pemain telah tiba bersama di Stasiun B!</b></color>");
        }

        /// <summary>
        /// Dipanggil jika kapsul menabrak gerbang tertutup dan respawn ke awal.
        /// Mengacak ulang konfigurasi bangun ruang gerbang sesuai permintaan pemain!
        /// </summary>
        public void OnPodCrash(CapsulePodVehicle crashedPod)
        {
            if (useRandomizedGateRows)
            {
                Debug.Log("<color=red>[CapsuleCoopManager]</color> Kapsul Crash! Mengacak ulang seluruh 6 deret gerbang bangun ruang!");
                RandomizeAllGateRows();
            }
            else if (useDynamicLists)
            {
                if (currentPhase == CapsuleTripPhase.Trip1_Player1 && trip1Gates != null)
                {
                    foreach (var g in trip1Gates) SetGateOpen(g, false);
                }
                else if (currentPhase == CapsuleTripPhase.Trip2_Player2 && trip2Gates != null)
                {
                    foreach (var g in trip2Gates) SetGateOpen(g, false);
                }
            }
            else
            {
                if (currentPhase == CapsuleTripPhase.Trip1_Player1)
                {
                    // Reset gerbang Posisi A ke tertutup
                    SetGateOpen(gateSquare, false);
                    SetGateOpen(gateKite, false);
                    SetGateOpen(gateTriangle, false);
                    SetGateOpen(gateCircle, false);
                }
                else if (currentPhase == CapsuleTripPhase.Trip2_Player2)
                {
                    // Reset gerbang Posisi B ke tertutup
                    SetGateOpen(gateParallelogram, false);
                    SetGateOpen(gateRhombus, false);
                    SetGateOpen(gateTrapezoid, false);
                    SetGateOpen(gatePentagon, false);
                }
            }

            RefreshAllButtonLabels();
        }

        private void SetGateOpen(RotatingBarrierGate gate, bool open)
        {
            if (gate != null)
            {
                gate.SetOpen(open);
            }
        }

        public void RefreshAllButtonLabels()
        {
            if (useDynamicLists || useRandomizedGateRows)
            {
                if (trip1Buttons != null)
                {
                    foreach (var b in trip1Buttons) if (b != null) b.RefreshShapeLabel();
                }
                if (trip2Buttons != null)
                {
                    foreach (var b in trip2Buttons) if (b != null) b.RefreshShapeLabel();
                }
            }
            else
            {
                if (btnSquare != null) btnSquare.RefreshShapeLabel();
                if (btnKite != null) btnKite.RefreshShapeLabel();
                if (btnTriangle != null) btnTriangle.RefreshShapeLabel();
                if (btnCircle != null) btnCircle.RefreshShapeLabel();

                if (btnRhombus != null) btnRhombus.RefreshShapeLabel();
                if (btnTrapezoid != null) btnTrapezoid.RefreshShapeLabel();
                if (btnParallelogram != null) btnParallelogram.RefreshShapeLabel();
                if (btnPentagon != null) btnPentagon.RefreshShapeLabel();
            }
        }

        #region Dev Cheats
        public void DevAdvanceToPhase2()
        {
            if (pod1 != null) pod1.DevSkipToEndStation();
            else OnPod1Arrived();
        }

        public void DevCompleteBothTrips()
        {
            if (pod1 != null) pod1.DevSkipToEndStation();
            if (pod2 != null) pod2.DevSkipToEndStation();
        }
        #endregion
    }
}
