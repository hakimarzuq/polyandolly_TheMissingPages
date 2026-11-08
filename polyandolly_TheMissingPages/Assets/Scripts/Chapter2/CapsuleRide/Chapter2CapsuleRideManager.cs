using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Chapter3.CapsuleRide;
using PolyAndOlly.Player;

namespace Chapter2.CapsuleRide
{
    public enum CapsuleCoopPhase
    {
        Trip1_Player1, // P1 naik Kapsul 1 meluncur ke Stasiun B; P2 di Stasiun A melakukan Slam tombol (Kubus, Bola, Kerucut)
        Trip2_Player2, // P2 naik Kapsul 2 meluncur ke Stasiun B; P1 di Stasiun B melakukan Slam tombol (Balok, Tabung, Prisma)
        CompletedFase1 // Kedua pemain tiba di Stasiun B; Checkpoint Tunggal Fase 1 Aktif!
    }

    /// <summary>
    /// Manajer Alur Co-op Otentik Wahana Kapsul Chapter 2 Revisi (Fase 1).
    /// Mengimplementasikan 1 Lintasan Tunggal 3 Lajur (Kiri, Tengah, Kanan):
    /// - Platform A (Start): Tombol Slam Kubus, Bola, Kerucut (membantu P1 di Trip 1)
    /// - Platform B (Grand Terminal): Tombol Slam Balok, Tabung, Prisma (membantu P2 di Trip 2)
    /// - Torus: Rintangan tetap tanpa tombol di platform mana pun (Pemain wajib geser lajur!)
    /// - Tepat 1 Checkpoint di akhir Fase 1 (Platform B).
    /// </summary>
    [DisallowMultipleComponent]
    public class Chapter2CapsuleRideManager : MonoBehaviour
    {
        private static Chapter2CapsuleRideManager _instance;
        public static Chapter2CapsuleRideManager Instance => _instance;

        [Header("Capsules (Berdampingan di Stasiun Awal)")]
        [SerializeField] private CapsulePodVehicle pod1;
        [SerializeField] private CapsulePodVehicle pod2;

        [Header("Single 3-Lane Track")]
        [SerializeField] private CurvedPathTrack trackMain;

        [Header("Alur Perjalanan Co-op")]
        [SerializeField] private CapsuleCoopPhase currentPhase = CapsuleCoopPhase.Trip1_Player1;

        [Header("Stasiun & Checkpoint Tunggal Akhir")]
        [SerializeField] private Transform stationAStart;
        [SerializeField] private Transform stationBTerminal; // Checkpoint Tunggal Fase 1

        [Header("Rintangan Melayang Simpel Trip 1 (Kubus, Bola, Kerucut + Torus)")]
        [SerializeField] private List<BangunRuangObstacle> obstaclesTrip1 = new List<BangunRuangObstacle>();

        [Header("Rintangan Melayang Simpel Trip 2 (Balok, Tabung, Prisma + Torus)")]
        [SerializeField] private List<BangunRuangObstacle> obstaclesTrip2 = new List<BangunRuangObstacle>();

        [Header("Tombol Ground Slam di Platform A (Trip 1: Kubus, Bola, Kerucut)")]
        [SerializeField] private List<BangunRuangPressureButton> buttonsStationA = new List<BangunRuangPressureButton>();

        [Header("Tombol Ground Slam di Platform B (Trip 2: Balok, Tabung, Prisma)")]
        [SerializeField] private List<BangunRuangPressureButton> buttonsStationB = new List<BangunRuangPressureButton>();

        [Header("FX & Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip trip1CompleteSound;
        [SerializeField] private AudioClip celebrationFanfareSound;
        [SerializeField] private ParticleSystem terminalCelebrationFX;

        [Header("Events")]
        public UnityEvent<CapsuleCoopPhase> OnPhaseChanged = new UnityEvent<CapsuleCoopPhase>();
        public UnityEvent OnFase1Completed = new UnityEvent();

        public CapsuleCoopPhase CurrentPhase => currentPhase;
        public CapsulePodVehicle Pod1 => pod1;
        public CapsulePodVehicle Pod2 => pod2;
        public CurvedPathTrack TrackMain => trackMain;
        public List<BangunRuangObstacle> ObstaclesTrip1 => obstaclesTrip1;
        public List<BangunRuangObstacle> ObstaclesTrip2 => obstaclesTrip2;
        public List<BangunRuangPressureButton> ButtonsStationA => buttonsStationA;
        public List<BangunRuangPressureButton> ButtonsStationB => buttonsStationB;
        public bool IsFase1Completed => currentPhase == CapsuleCoopPhase.CompletedFase1;

        private void Awake()
        {
            if (_instance == null) _instance = this;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            ResolveReferences();
        }

        private void OnEnable()
        {
            CapsulePodVehicle.OnAnyPodCrashed += OnGlobalPodCrashed;
            if (pod1 != null) pod1.OnArrivedAtDestination.AddListener(OnPod1Arrived);
            if (pod2 != null) pod2.OnArrivedAtDestination.AddListener(OnPod2Arrived);
        }

        private void OnDisable()
        {
            CapsulePodVehicle.OnAnyPodCrashed -= OnGlobalPodCrashed;
            if (pod1 != null) pod1.OnArrivedAtDestination.RemoveListener(OnPod1Arrived);
            if (pod2 != null) pod2.OnArrivedAtDestination.RemoveListener(OnPod2Arrived);
        }

        private void Start()
        {
            InitializeLevel();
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
            if (trackMain == null)
            {
                var go = GameObject.Find("Track_Main_3Lanes") ?? GameObject.Find("Track_Poly_Corridor");
                if (go != null) trackMain = go.GetComponent<CurvedPathTrack>();
            }
        }

        public void InitializeLevel()
        {
            currentPhase = CapsuleCoopPhase.Trip1_Player1;

            // Kapsul 1 aktif untuk dinaiki P1 (Poly), Kapsul 2 dikunci menunggu giliran P2 (Olly)
            if (pod1 != null) pod1.SetLocked(false);
            if (pod2 != null) pod2.SetLocked(true, "Menunggu giliran Player 2 (Trip 2)");

            // Pasang respawn anchor awal di Stasiun A
            if (stationAStart != null)
            {
                if (pod1 != null) pod1.SetStationAnchor(stationAStart.position - Vector3.right * 2.0f, stationAStart.rotation, 0f);
                if (pod2 != null) pod2.SetStationAnchor(stationAStart.position + Vector3.right * 2.0f, stationAStart.rotation, 0f);
            }

            // Aktifkan set rintangan Trip 1 dan nonaktifkan Trip 2
            SetObstacleGroupActive(obstaclesTrip1, true);
            SetObstacleGroupActive(obstaclesTrip2, false);

            LinkButtonsToObstacles();
            ResetAllButtons();
        }

        public void LinkButtonsToObstacles()
        {
            // Hubungkan tombol di Platform A ke rintangan Trip 1
            LinkButtonListToObstacles(buttonsStationA, obstaclesTrip1);

            // Hubungkan tombol di Platform B ke rintangan Trip 2
            LinkButtonListToObstacles(buttonsStationB, obstaclesTrip2);
        }

        private void LinkButtonListToObstacles(List<BangunRuangPressureButton> btnList, List<BangunRuangObstacle> obsList)
        {
            if (btnList == null || obsList == null) return;

            foreach (var btn in btnList)
            {
                if (btn == null) continue;
                btn.ClearLinkedObstacles();

                foreach (var obs in obsList)
                {
                    if (obs != null && obs.ShapeType == btn.ShapeType && !obs.IsFixedObstacle)
                    {
                        btn.AddLinkedObstacle(obs);
                    }
                }
            }
        }

        private void SetObstacleGroupActive(List<BangunRuangObstacle> obsList, bool active)
        {
            if (obsList == null) return;
            foreach (var obs in obsList)
            {
                if (obs != null)
                {
                    obs.gameObject.SetActive(active);
                    obs.SetLifted(false);
                }
            }
        }

        private void OnGlobalPodCrashed(CapsulePodVehicle vehicle)
        {
            OnPodCrash(vehicle);
        }

        public void OnPodCrash(CapsulePodVehicle vehicle)
        {
            Debug.LogWarning($"<color=red>[Chapter2Manager]</color> Kapsul '{vehicle.name}' CRASH! Mengulang ke Stasiun Awal...");

            ResetAllButtons();

            // Jika crash di Trip 1: P1 kembali ke Stasiun A
            if (currentPhase == CapsuleCoopPhase.Trip1_Player1)
            {
                if (pod1 != null && stationAStart != null)
                {
                    pod1.SetStationAnchor(stationAStart.position - Vector3.right * 2.0f, stationAStart.rotation, 0f);
                }
            }
            // Jika crash di Trip 2: P2 kembali ke Stasiun A (P1 tetap aman di Stasiun B)
            else if (currentPhase == CapsuleCoopPhase.Trip2_Player2)
            {
                if (pod2 != null && stationAStart != null)
                {
                    pod2.SetStationAnchor(stationAStart.position + Vector3.right * 2.0f, stationAStart.rotation, 0f);
                }
            }
        }

        private void ResetAllButtons()
        {
            ResetButtonList(buttonsStationA);
            ResetButtonList(buttonsStationB);
        }

        private void ResetButtonList(List<BangunRuangPressureButton> btnList)
        {
            if (btnList == null) return;
            foreach (var btn in btnList)
            {
                if (btn != null && btn.IsPressed) btn.ReleaseButton();
            }
        }

        public void OnPod1Arrived()
        {
            if (currentPhase != CapsuleCoopPhase.Trip1_Player1) return;

            currentPhase = CapsuleCoopPhase.Trip2_Player2;
            Debug.Log("<color=lime>[Chapter2Manager]</color> TRIP 1 SELESAI! Player 1 (Poly) tiba di Stasiun B. Giliran Player 2 (Olly) berangkat dari Stasiun A!");

            // Kapsul 1 dikunci di Stasiun B, Kapsul 2 dibuka untuk Olly
            if (pod1 != null) pod1.SetLocked(true, "Kapsul 1 selesai di Stasiun B. Menunggu Player 2.");
            if (pod2 != null) pod2.SetLocked(false);

            // Beralih ke rintangan Trip 2
            SetObstacleGroupActive(obstaclesTrip1, false);
            SetObstacleGroupActive(obstaclesTrip2, true);

            ResetAllButtons();

            if (audioSource != null && trip1CompleteSound != null)
            {
                audioSource.PlayOneShot(trip1CompleteSound);
            }

            OnPhaseChanged?.Invoke(currentPhase);
        }

        public void OnPod2Arrived()
        {
            if (currentPhase != CapsuleCoopPhase.Trip2_Player2) return;

            currentPhase = CapsuleCoopPhase.CompletedFase1;
            Debug.Log("<color=cyan>[Chapter2Manager]</color> TRIP 2 SELESAI! Kedua pemain tiba di Stasiun B! FASE 1 SELESAI!");

            if (audioSource != null && celebrationFanfareSound != null)
            {
                audioSource.PlayOneShot(celebrationFanfareSound);
            }
            if (terminalCelebrationFX != null)
            {
                terminalCelebrationFX.Play();
            }

            // Angkat semua rintangan
            foreach (var obs in obstaclesTrip2)
            {
                if (obs != null && !obs.IsFixedObstacle) obs.SetLifted(true);
            }

            OnFase1Completed?.Invoke();
            OnPhaseChanged?.Invoke(currentPhase);
        }

        public void RegisterLevelElements(
            Transform stA,
            Transform stB,
            CurvedPathTrack track,
            List<BangunRuangObstacle> obsTrip1,
            List<BangunRuangObstacle> obsTrip2,
            List<BangunRuangPressureButton> btnsA,
            List<BangunRuangPressureButton> btnsB)
        {
            stationAStart = stA;
            stationBTerminal = stB;
            trackMain = track;
            obstaclesTrip1 = new List<BangunRuangObstacle>(obsTrip1);
            obstaclesTrip2 = new List<BangunRuangObstacle>(obsTrip2);
            buttonsStationA = new List<BangunRuangPressureButton>(btnsA);
            buttonsStationB = new List<BangunRuangPressureButton>(btnsB);

            LinkButtonsToObstacles();
        }
    }
}
