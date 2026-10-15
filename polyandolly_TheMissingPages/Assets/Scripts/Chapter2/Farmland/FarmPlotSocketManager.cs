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
        public bool IsReadyToSnap { get; private set; }

        private int _grassAreaFilled = 0;
        private readonly HashSet<int> _snappedFenceIndices = new HashSet<int>();
        private bool _fencesCompleted = false;

        private CraftedFence _candidateFence;
        private CraftedGrass _candidateGrass;
        private GameObject _worldPromptObj;
        private TMPro.TextMeshPro _worldPromptText;

        public static int RepairedPlotsCount { get; private set; } = 0;
        public static event System.Action OnAllPlotsRepaired;

        private void Awake()
        {
            CreateWorldPromptBadge();
        }

        private void Start()
        {
            RepairedPlotsCount = 0;
        }

        private void CreateWorldPromptBadge()
        {
            Transform existing = transform.Find("Prompt_Snap_RB");
            if (existing != null)
            {
                _worldPromptObj = existing.gameObject;
                _worldPromptText = _worldPromptObj.GetComponent<TMPro.TextMeshPro>();
                _worldPromptObj.SetActive(false);
                return;
            }

            _worldPromptObj = new GameObject("Prompt_Snap_RB");
            _worldPromptObj.transform.SetParent(transform, false);
            _worldPromptObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            _worldPromptText = _worldPromptObj.AddComponent<TMPro.TextMeshPro>();
            var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null) _worldPromptText.font = fontAsset;

            _worldPromptText.text = "[RB] SNAP";
            _worldPromptText.fontSize = 3.6f;
            _worldPromptText.fontStyle = TMPro.FontStyles.Bold;
            _worldPromptText.alignment = TMPro.TextAlignmentOptions.Center;
            _worldPromptText.color = new Color(0.2f, 1f, 0.7f);
            _worldPromptText.rectTransform.sizeDelta = new Vector2(3.5f, 1.2f);

            _worldPromptObj.SetActive(false);
        }

        private void Update()
        {
            CheckTelekinesisProximity();
            CheckProximitySnapping();
        }

        private void CheckTelekinesisProximity()
        {
            if (IsFullyRepaired)
            {
                SetReadyState(false, null, null);
                return;
            }

            var tk = PolyAndOlly.Player.OllyTelekinesis.Instance ?? FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
            CraftedFence detectedFence = null;
            CraftedGrass detectedGrass = null;

            if (tk != null && tk.IsHoldingObject && tk.HeldRigidbody != null)
            {
                float distToPlot = Vector3.Distance(transform.position, tk.HeldRigidbody.position);
                if (distToPlot <= 9.0f)
                {
                    var fence = tk.HeldRigidbody.GetComponent<CraftedFence>() ?? tk.HeldRigidbody.GetComponentInParent<CraftedFence>();
                    if (fence != null && !fence.IsSnapped)
                    {
                        detectedFence = fence;
                    }

                    var grass = tk.HeldRigidbody.GetComponent<CraftedGrass>() ?? tk.HeldRigidbody.GetComponentInParent<CraftedGrass>();
                    if (grass != null && !grass.IsSnapped)
                    {
                        detectedGrass = grass;
                    }
                }
            }

            if (detectedFence != null)
            {
                SetReadyState(true, detectedFence, null);
                if (_worldPromptText != null) _worldPromptText.text = "[RB] SNAP PAGAR";
                if (CheckSnapInputPressed()) ConfirmSnap();
            }
            else if (detectedGrass != null)
            {
                SetReadyState(true, null, detectedGrass);
                if (_worldPromptText != null) _worldPromptText.text = "[RB] SNAP RUMPUT";
                if (CheckSnapInputPressed()) ConfirmSnap();
            }
            else
            {
                SetReadyState(false, null, null);
            }

            if (IsReadyToSnap && _worldPromptObj != null && _worldPromptObj.activeSelf)
            {
                Camera cam = GetActiveCameraForPrompt();
                if (cam != null)
                {
                    _worldPromptObj.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private void SetReadyState(bool ready, CraftedFence fence, CraftedGrass grass)
        {
            IsReadyToSnap = ready;
            _candidateFence = fence;
            _candidateGrass = grass;

            if (_worldPromptObj != null && _worldPromptObj.activeSelf != ready)
            {
                _worldPromptObj.SetActive(ready);
            }
        }

        private bool CheckSnapInputPressed()
        {
            var pad = UnityEngine.InputSystem.Gamepad.all.Count > 0 ? UnityEngine.InputSystem.Gamepad.all[0] : UnityEngine.InputSystem.Gamepad.current;
            if (pad != null && pad.rightShoulder.wasPressedThisFrame) return true;

            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame) return true;

            return false;
        }

        /// <summary>
        /// Mengeksekusi penempelan pagar atau rumput ke lahan (logic Chapter 1 snap).
        /// </summary>
        public void ConfirmSnap()
        {
            if (_candidateFence != null)
            {
                CraftedFence fence = _candidateFence;
                SetReadyState(false, null, null);
                HandleFenceSnap(fence);
            }
            else if (_candidateGrass != null)
            {
                CraftedGrass grass = _candidateGrass;
                SetReadyState(false, null, null);
                HandleGrassSnap(grass);
            }
        }

        private void CheckProximitySnapping()
        {
            Collider[] hits = Physics.OverlapBox(transform.position, new Vector3(8f, 3f, 8f), transform.rotation);
            foreach (var hit in hits)
            {
                var fence = hit.GetComponent<CraftedFence>() ?? hit.GetComponentInParent<CraftedFence>();
                if (fence != null && !fence.IsSnapped && !IsHoldingByTelekinesis(fence.gameObject))
                {
                    HandleFenceSnap(fence);
                    break;
                }

                var grass = hit.GetComponent<CraftedGrass>() ?? hit.GetComponentInParent<CraftedGrass>();
                if (grass != null && !grass.IsSnapped && !IsHoldingByTelekinesis(grass.gameObject))
                {
                    HandleGrassSnap(grass);
                    break;
                }
            }
        }

        private bool IsHoldingByTelekinesis(GameObject obj)
        {
            var tk = PolyAndOlly.Player.OllyTelekinesis.Instance ?? FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
            if (tk != null && tk.IsHoldingObject && tk.HeldRigidbody != null)
            {
                return tk.HeldRigidbody.gameObject == obj || obj.transform.IsChildOf(tk.HeldRigidbody.transform);
            }
            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            // 1. Cek jika objek adalah Pagar (CraftedFence)
            var fence = other.GetComponent<CraftedFence>() ?? other.GetComponentInParent<CraftedFence>();
            if (fence != null && !fence.IsSnapped)
            {
                HandleFenceSnap(fence);
                return;
            }

            // 2. Cek jika objek adalah Rumput (CraftedGrass)
            var grass = other.GetComponent<CraftedGrass>() ?? other.GetComponentInParent<CraftedGrass>();
            if (grass != null && !grass.IsSnapped)
            {
                HandleGrassSnap(grass);
                return;
            }
        }

        private void HandleFenceSnap(CraftedFence fence)
        {
            int matchedIndex = -1;

            // Cari soket pagar yang belum terpasang dengan panjang yang pas (toleransi 0.6 agar sisi miring trapesium 4.5 pas)
            for (int i = 0; i < fenceSockets.Count; i++)
            {
                if (_snappedFenceIndices.Contains(i)) continue;

                float targetLen = (i < requiredFenceLengths.Count) ? requiredFenceLengths[i] : 4f;
                if (Mathf.Abs(fence.Length - targetLen) <= 0.6f)
                {
                    matchedIndex = i;
                    break;
                }
            }

            if (matchedIndex != -1)
            {
                _snappedFenceIndices.Add(matchedIndex);

                // Lepas dari telekinesis Olly jika sedang dipegang
                var tk = Object.FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
                var fenceRb = fence.GetComponent<Rigidbody>();
                if (tk != null && fenceRb != null && tk.TargetedRigidbody == fenceRb)
                {
                    tk.NotifyObjectSnapped(fenceRb);
                }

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
                // Lepas dari telekinesis Olly jika sedang dipegang
                var tk = Object.FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
                var grassRb = grass.GetComponent<Rigidbody>();
                if (tk != null && grassRb != null && tk.TargetedRigidbody == grassRb)
                {
                    tk.NotifyObjectSnapped(grassRb);
                }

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

        #region Split-Screen Multi-Camera Aware Prompt Badge (Chapter 1 Style)

        private static GUIStyle _promptBoxStyle;
        private static GUIStyle _promptTextStyle;

        private void OnGUI()
        {
            if (!IsReadyToSnap) return;

            Vector3 worldPos = transform.position + new Vector3(0f, 1.5f, 0f);

            foreach (Camera cam in Camera.allCameras)
            {
                if (cam == null || !cam.isActiveAndEnabled) continue;

                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                if (screenPos.z <= 0.1f) continue;

                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;

                InitStylesIfNeeded();

                float guiX = screenPos.x;
                float guiY = Screen.height - screenPos.y;

                float badgeWidth = 160f;
                float badgeHeight = 36f;
                Rect badgeRect = new Rect(guiX - badgeWidth * 0.5f, guiY - badgeHeight * 0.5f, badgeWidth, badgeHeight);

                string promptText = _candidateFence != null ? "🎮 <b>[RB]</b> SNAP PAGAR" : "🎮 <b>[RB]</b> SNAP RUMPUT";

                GUI.Box(badgeRect, GUIContent.none, _promptBoxStyle);
                GUI.Label(badgeRect, promptText, _promptTextStyle);
            }
        }

        private Camera GetActiveCameraForPrompt()
        {
            GameObject ollyCam = GameObject.Find("Olly Camera");
            if (ollyCam != null)
            {
                var c = ollyCam.GetComponent<Camera>();
                if (c != null && c.isActiveAndEnabled) return c;
            }

            return Camera.main;
        }

        private void InitStylesIfNeeded()
        {
            if (_promptBoxStyle == null)
            {
                _promptBoxStyle = new GUIStyle(GUI.skin.box);
                Texture2D bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.06f, 0.10f, 0.20f, 0.92f));
                bgTex.Apply();
                _promptBoxStyle.normal.background = bgTex;
            }

            if (_promptTextStyle == null)
            {
                _promptTextStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    richText = true
                };
                _promptTextStyle.normal.textColor = new Color(0.2f, 1f, 0.7f);
            }
        }

        #endregion
    }
}
