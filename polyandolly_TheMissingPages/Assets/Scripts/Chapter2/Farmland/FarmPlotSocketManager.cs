using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter2.Farmland
{
    public enum PlotType
    {
        Rectangle, // 8x4 (Luas 32)
        Trapezoid  // Atas 6, Bawah 10, Tinggi 4 (Luas 32)
    }

    /// <summary>
    /// Pengelola soket pagar & petak grid rumput untuk Lahan Pertanian.
    /// Memverifikasi snap pagar dan pengisian grid rumput hingga 32 unit per lahan.
    /// </summary>
    public class FarmPlotSocketManager : MonoBehaviour
    {
        [Header("Plot Info")]
        [SerializeField] private PlotType plotType = PlotType.Rectangle;
        [SerializeField] private int totalRequiredArea = 32;

        [Header("Fence Sockets")]
        [SerializeField] private List<Transform> fenceSockets = new List<Transform>();
        [SerializeField] private List<float> requiredFenceLengths = new List<float>();

        [Header("Grass Grid Cells")]
        [SerializeField] private List<GameObject> gridCells = new List<GameObject>();

        [Header("Machine References")]
        [SerializeField] private FenceCraftingMachine fenceMachine;
        [SerializeField] private GrassCraftingMachine grassMachine;

        [Header("Events")]
        public UnityEvent OnPlotFullyRepaired;

        public bool IsFullyRepaired => _fencesCompleted && _grassAreaFilled >= totalRequiredArea;
        public int GrassAreaFilled => _grassAreaFilled;

        private int _grassAreaFilled = 0;
        private readonly HashSet<int> _snappedFenceIndices = new HashSet<int>();
        private bool _fencesCompleted = false;

        public static int RepairedPlotsCount { get; private set; } = 0;
        public static event System.Action OnAllPlotsRepaired;

        private void Start()
        {
            RepairedPlotsCount = 0;
        }

        private void OnTriggerEnter(Collider other)
        {
            // 1. Cek jika objek adalah Pagar (CraftedFence)
            var fence = other.GetComponent<CraftedFence>();
            if (fence != null && !fence.IsSnapped)
            {
                HandleFenceSnap(fence);
                return;
            }

            // 2. Cek jika objek adalah Rumput (CraftedGrass)
            var grass = other.GetComponent<CraftedGrass>();
            if (grass != null && !grass.IsSnapped)
            {
                HandleGrassSnap(grass);
                return;
            }
        }

        private void HandleFenceSnap(CraftedFence fence)
        {
            int matchedIndex = -1;

            // Cari soket pagar yang belum terpasang dengan panjang yang pas
            for (int i = 0; i < fenceSockets.Count; i++)
            {
                if (_snappedFenceIndices.Contains(i)) continue;

                float targetLen = (i < requiredFenceLengths.Count) ? requiredFenceLengths[i] : 4f;
                if (Mathf.Abs(fence.Length - targetLen) < 0.2f)
                {
                    matchedIndex = i;
                    break;
                }
            }

            if (matchedIndex != -1)
            {
                _snappedFenceIndices.Add(matchedIndex);
                fence.SnapToSocket(fenceSockets[matchedIndex]);
                Debug.Log($"[FarmPlot] Pagar panjang {fence.Length} berhasil di-snap ke soket {matchedIndex} di lahan {plotType}!");

                if (_snappedFenceIndices.Count >= fenceSockets.Count)
                {
                    _fencesCompleted = true;
                    CheckFullRepairStatus();
                }
            }
            else
            {
                Debug.LogWarning($"[FarmPlot] Pagar panjang {fence.Length} tidak cocok dengan slot sisi mana pun di lahan {plotType}!");
                if (fenceMachine != null)
                {
                    fenceMachine.RegisterWrongCraft();
                }
            }
        }

        private void HandleGrassSnap(CraftedGrass grass)
        {
            int remainingAreaNeeded = totalRequiredArea - _grassAreaFilled;

            if (grass.AreaValue <= remainingAreaNeeded)
            {
                // Isi grid cells sebanyak grass.AreaValue
                int toFill = grass.AreaValue;
                int filledNow = 0;

                for (int i = 0; i < gridCells.Count && filledNow < toFill; i++)
                {
                    if (gridCells[i] != null && !gridCells[i].activeSelf)
                    {
                        gridCells[i].SetActive(true); // Aktifkan visual rumput hijau
                        filledNow++;
                    }
                }

                _grassAreaFilled += grass.AreaValue;
                grass.SnapToGrid();
                Destroy(grass.gameObject, 0.2f); // Hancurkan objek lempengan yang dibawa karena sudah menyatu ke grid

                Debug.Log($"[FarmPlot] Rumput luas {grass.AreaValue} berhasil dipasang di lahan {plotType}! Total terisi: {_grassAreaFilled}/{totalRequiredArea}");
                CheckFullRepairStatus();
            }
            else
            {
                Debug.LogWarning($"[FarmPlot] Luas rumput {grass.AreaValue} melebihi sisa area yang dibutuhkan ({remainingAreaNeeded}) di lahan {plotType}!");
                if (grassMachine != null)
                {
                    grassMachine.RegisterWrongCraft();
                }
            }
        }

        private void CheckFullRepairStatus()
        {
            if (_fencesCompleted && _grassAreaFilled >= totalRequiredArea)
            {
                Debug.Log($"[FarmPlot] LAHAN {plotType} TELAH 100% DIPERBAIKI (PAGAR & RUMPUT LENGKAP)!");
                OnPlotFullyRepaired?.Invoke();

                RepairedPlotsCount++;
                if (RepairedPlotsCount >= 2)
                {
                    Debug.Log("[FarmPlot] KEDUA LAHAN TELAH SELESAI DIPERBAIKI! MEMANGGIL TRUK PENJEMPUT...");
                    OnAllPlotsRepaired?.Invoke();
                }
            }
        }
    }
}
