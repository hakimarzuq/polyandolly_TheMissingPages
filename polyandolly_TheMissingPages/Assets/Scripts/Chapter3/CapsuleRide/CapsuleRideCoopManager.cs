using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;

namespace Chapter3.CapsuleRide
{
    public enum CapsuleTripPhase
    {
        Trip1_Player1,  // Player 1 menaiki Kapsul 1 ke Stasiun B; Player 2 di Stasiun A membuka gerbang Posisi A
        Trip2_Player2,  // Player 2 menaiki Kapsul 2 ke Stasiun B; Player 1 di Stasiun B membuka gerbang Posisi B
        Completed       // Kedua pemain telah tiba dengan selamat di Stasiun B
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

        [Header("Alur Perjalanan Aktif")]
        [SerializeField] private CapsuleTripPhase currentPhase = CapsuleTripPhase.Trip1_Player1;

        public CapsuleTripPhase CurrentPhase => currentPhase;
        public CapsulePodVehicle Pod1 => pod1;
        public CapsulePodVehicle Pod2 => pod2;
        public bool UseDynamicLists { get => useDynamicLists; set => useDynamicLists = value; }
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
                var go = GameObject.Find("Capsule_Pod_1");
                if (go != null) pod1 = go.GetComponent<CapsulePodVehicle>();
            }
            if (pod2 == null)
            {
                var go = GameObject.Find("Capsule_Pod_2");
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
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<RotatingBarrierGate>() : null;
        }

        private ShapePressureButton FindButton(string name)
        {
            var go = GameObject.Find(name);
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

            if (useDynamicLists)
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

            // Kapsul 1 siap dinaiki di Lajur 0 (Kiri)
            if (pod1 != null)
            {
                pod1.SetLocked(false);
                pod1.InitialStartLane = 0;
            }

            // Kapsul 2 menunggu di Lajur 2 (Kanan) berdampingan dengan Kapsul 1
            if (pod2 != null)
            {
                pod2.SetLocked(true, "Tunggu Player 1 Tiba di Stasiun B");
                pod2.InitialStartLane = 2;
            }

            RefreshAllButtonLabels();
            Debug.Log("<color=cyan>[CapsuleCoopManager]</color> Fase 1 Dimulai: Seluruh gerbang TERTUTUP. Player 1 menaiki Kapsul 1, Player 2 menekan tombol Posisi A!");
        }

        /// <summary>
        /// Dipanggil saat Player 1 tiba di Stasiun B.
        /// Mengaktifkan Trip 2: Gantian Player 2 berangkat dari Stasiun A.
        /// Seluruh gerbang tetap TERTUTUP, dan Player 1 yang sudah di Stasiun B menekan tombol Posisi B untuk membuka jalan bagi Player 2.
        /// </summary>
        public void OnPod1Arrived()
        {
            currentPhase = CapsuleTripPhase.Trip2_Player2;

            // Kapsul 1 selesai perjalanan
            if (pod1 != null)
            {
                pod1.SetLocked(true, "Player 1 Telah Sampai");
            }

            // Seluruh gerbang Posisi A dan Posisi B tertutup
            if (useDynamicLists)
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

            // Kapsul 2 dibuka untuk dinaiki Player 2 di Stasiun A
            if (pod2 != null)
            {
                pod2.SetLocked(false);
            }

            RefreshAllButtonLabels();
            Debug.Log("<color=green>[CapsuleCoopManager]</color> Player 1 TIBA DI STASIUN B! Gantian Player 2 menaiki Kapsul 2. Player 1 buka tombol Posisi B!");
        }

        /// <summary>
        /// Dipanggil saat Player 2 tiba di Stasiun B.
        /// Kedua pemain telah berhasil menyelesaikan wahana kapsul.
        /// </summary>
        public void OnPod2Arrived()
        {
            currentPhase = CapsuleTripPhase.Completed;

            // Buka seluruh gerbang
            if (useDynamicLists)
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
        /// </summary>
        public void OnPodCrash(CapsulePodVehicle crashedPod)
        {
            if (useDynamicLists)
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
            if (useDynamicLists)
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
