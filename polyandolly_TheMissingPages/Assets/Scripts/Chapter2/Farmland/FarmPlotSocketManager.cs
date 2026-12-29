using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;

namespace Chapter2.Farmland
{
    public enum PlotType
    {
        Rectangle, // 8x4 (Luas 32)
        Trapezoid  // Atas 11, Bawah 5, Sisi Miring 5, Tinggi 4 (Luas 32)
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
        private readonly Collider[] _overlapBuffer = new Collider[64];
        private Camera[] _camBuffer;

        public static int RepairedPlotsCount { get; private set; } = 0;
        public static event System.Action OnAllPlotsRepaired;

        public static bool AreAllPlotsRepaired()
        {
            var plots = PolyAndOlly.Core.RuntimeEntityRegistry.GetFarmPlots();
            if (plots == null || plots.Count == 0) return true;
            for (int i = 0; i < plots.Count; i++)
            {
                var p = plots[i];
                if (p != null && !p.IsFullyRepaired) return false;
            }
            return true;
        }

        private void Awake()
        {
            useGUILayout = false;
            CreateWorldPromptBadge();

            // Pastikan spesifikasi panjang pagar sesuai rumus geometri lahan (Triple Pythagoras 3-4-5)
            if (plotType == PlotType.Trapezoid)
            {
                SetupTrapezoidGridPositions();
                InitializeTrapezoidZones();

                if (requiredFenceLengths == null || requiredFenceLengths.Count < 4)
                {
                    requiredFenceLengths = new List<float> { 11f, 5f, 5f, 5f };
                }
                else if (requiredFenceLengths[0] != 11f || requiredFenceLengths[1] != 5f || requiredFenceLengths[2] != 5f || requiredFenceLengths[3] != 5f)
                {
                    requiredFenceLengths[0] = 11f;
                    requiredFenceLengths[1] = 5f;
                    requiredFenceLengths[2] = 5f;
                    requiredFenceLengths[3] = 5f;
                }
            }
            else if (plotType == PlotType.Rectangle)
            {
                SetupRectangleGridPositions();
                if (requiredFenceLengths == null || requiredFenceLengths.Count < 4)
                {
                    requiredFenceLengths = new List<float> { 8f, 8f, 4f, 4f };
                }
            }
        }

        private void OnEnable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Register(this);
        }

        private void OnDisable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Unregister(this);
        }

        private void Start()
        {
            RepairedPlotsCount = 0;
            if (plotType == PlotType.Trapezoid)
            {
                SetupTrapezoidGridPositions();
                InitializeTrapezoidZones();
            }
            else if (plotType == PlotType.Rectangle)
            {
                SetupRectangleGridPositions();
            }
        }

        private readonly List<GameObject> _fenceGhostObjs = new List<GameObject>();
        private readonly List<int> _currentMatchingSocketIndices = new List<int>();
        private int _targetFenceSocketIdx = -1;
        private readonly List<GameObject> _grassGhostObjs = new List<GameObject>();
        private List<GameObject> _candidateTargetGrassCells = null;
        private readonly List<GameObject> _leftWingCells = new List<GameObject>();
        private readonly List<GameObject> _rightWingCells = new List<GameObject>();
        private readonly List<GameObject> _centerCells = new List<GameObject>();
        private Material _redGhostMaterial;

        private void SetupTrapezoidGridPositions()
        {
            if (plotType != PlotType.Trapezoid) return;

            if (gridCells == null || gridCells.Count < 32)
            {
                gridCells = new List<GameObject>();
                foreach (Transform child in transform)
                {
                    if (child.name.StartsWith("GridCell"))
                    {
                        gridCells.Add(child.gameObject);
                    }
                }
            }

            if (gridCells.Count < 32) return;

            // 32 petak tersusun rapi dalam bentuk trapesium sama kaki:
            // Row 0 (z = -1.5, lebar 5): x in [-2, 2] (5 cells)
            // Row 1 (z = -0.5, lebar 7): x in [-3, 3] (7 cells)
            // Row 2 (z =  0.5, lebar 9): x in [-4, 4] (9 cells)
            // Row 3 (z =  1.5, lebar 11): x in [-5, 5] (11 cells)
            // Total = 5 + 7 + 9 + 11 = 32 cells!
            var targetCoords = new List<Vector3>(32);
            for (int x = -2; x <= 2; x++) targetCoords.Add(new Vector3(x, 0.12f, -1.5f));
            for (int x = -3; x <= 3; x++) targetCoords.Add(new Vector3(x, 0.12f, -0.5f));
            for (int x = -4; x <= 4; x++) targetCoords.Add(new Vector3(x, 0.12f, 0.5f));
            for (int x = -5; x <= 5; x++) targetCoords.Add(new Vector3(x, 0.12f, 1.5f));

            for (int i = 0; i < 32 && i < gridCells.Count; i++)
            {
                if (gridCells[i] != null)
                {
                    gridCells[i].transform.localPosition = targetCoords[i];
                    gridCells[i].transform.localRotation = Quaternion.identity;
                    gridCells[i].transform.localScale = new Vector3(0.96f, 0.1f, 0.96f);
                }
            }
        }

        private void SetupRectangleGridPositions()
        {
            if (plotType != PlotType.Rectangle) return;

            if (gridCells == null || gridCells.Count < 32)
            {
                gridCells = new List<GameObject>();
                foreach (Transform child in transform)
                {
                    if (child.name.StartsWith("GridCell"))
                    {
                        gridCells.Add(child.gameObject);
                    }
                }
            }

            if (gridCells.Count < 32) return;

            // 8 kolom x 4 baris = 32 petak
            int idx = 0;
            float[] zRows = { -1.5f, -0.5f, 0.5f, 1.5f };
            foreach (float z in zRows)
            {
                for (int col = 0; col < 8 && idx < gridCells.Count; col++)
                {
                    float x = -3.5f + col;
                    if (gridCells[idx] != null)
                    {
                        gridCells[idx].transform.localPosition = new Vector3(x, 0.12f, z);
                        gridCells[idx].transform.localRotation = Quaternion.identity;
                        gridCells[idx].transform.localScale = new Vector3(0.96f, 0.1f, 0.96f);
                    }
                    idx++;
                }
            }
        }

        private void InitializeTrapezoidZones()
        {
            if (plotType != PlotType.Trapezoid || gridCells == null) return;
            _leftWingCells.Clear();
            _rightWingCells.Clear();
            _centerCells.Clear();

            foreach (var cell in gridCells)
            {
                if (cell == null) continue;
                Vector3 localPos = transform.InverseTransformPoint(cell.transform.position);
                float x = localPos.x;

                if (x < -2.2f)
                {
                    _leftWingCells.Add(cell);
                }
                else if (x > 2.2f)
                {
                    _rightWingCells.Add(cell);
                }
                else
                {
                    _centerCells.Add(cell);
                }
            }
        }

        private List<GameObject> GetTargetGrassCells(CraftedGrass grass, Vector3 candidateWorldPos, out string promptLabel)
        {
            promptLabel = "PASANG RUMPUT";
            if (grass == null) return null;

            if (plotType == PlotType.Rectangle)
            {
                if (grass.Shape != GrassShape.Square)
                {
                    return null;
                }

                int remaining = totalRequiredArea - _grassAreaFilled;
                if (grass.AreaValue > remaining)
                {
                    return null;
                }

                promptLabel = $"PASANG RUMPUT ({grass.AreaValue})";
                var result = new List<GameObject>();
                for (int i = 0; i < gridCells.Count && result.Count < grass.AreaValue; i++)
                {
                    if (gridCells[i] != null && !gridCells[i].activeSelf)
                    {
                        result.Add(gridCells[i]);
                    }
                }
                return result;
            }
            else if (plotType == PlotType.Trapezoid)
            {
                SetupTrapezoidGridPositions();
                InitializeTrapezoidZones();

                if (grass.Shape == GrassShape.Triangle)
                {
                    // Sayap miring trapesium hanya menerima lempengan segitiga luas 6 per sisi
                    if (grass.AreaValue != 6) return null;

                    var leftEmpty = _leftWingCells.FindAll(c => c != null && !c.activeSelf);
                    var rightEmpty = _rightWingCells.FindAll(c => c != null && !c.activeSelf);

                    if (leftEmpty.Count == 0 && rightEmpty.Count == 0) return null;

                    if (leftEmpty.Count > 0 && rightEmpty.Count > 0)
                    {
                        // Pilih sayap yang terdekat dengan posisi pemain / lempengan
                        Vector3 localPos = transform.InverseTransformPoint(candidateWorldPos);
                        if (localPos.x < 0f)
                        {
                            promptLabel = "PASANG SAYAP KIRI (6)";
                            return leftEmpty.Count > 6 ? leftEmpty.GetRange(0, 6) : leftEmpty;
                        }
                        else
                        {
                            promptLabel = "PASANG SAYAP KANAN (6)";
                            return rightEmpty.Count > 6 ? rightEmpty.GetRange(0, 6) : rightEmpty;
                        }
                    }
                    else if (leftEmpty.Count > 0)
                    {
                        promptLabel = "PASANG SAYAP KIRI (6)";
                        return leftEmpty.Count > 6 ? leftEmpty.GetRange(0, 6) : leftEmpty;
                    }
                    else
                    {
                        promptLabel = "PASANG SAYAP KANAN (6)";
                        return rightEmpty.Count > 6 ? rightEmpty.GetRange(0, 6) : rightEmpty;
                    }
                }
                else if (grass.Shape == GrassShape.Square)
                {
                    var emptyCenter = _centerCells.FindAll(c => c != null && !c.activeSelf);
                    if (grass.AreaValue > emptyCenter.Count) return null;

                    promptLabel = $"PASANG BADAN TENGAH ({grass.AreaValue})";
                    var result = new List<GameObject>();
                    for (int i = 0; i < emptyCenter.Count && result.Count < grass.AreaValue; i++)
                    {
                        result.Add(emptyCenter[i]);
                    }
                    return result;
                }
            }

            return null;
        }

        private void CreateWorldPromptBadge()
        {
            Transform existing = transform.Find("Prompt_Snap_Badge");
            if (existing != null)
            {
                _worldPromptObj = existing.gameObject;
                _worldPromptText = _worldPromptObj.GetComponent<TMPro.TextMeshPro>();
                _worldPromptObj.SetActive(false);
                return;
            }

            _worldPromptObj = new GameObject("Prompt_Snap_Badge");
            _worldPromptObj.transform.SetParent(transform, false);
            _worldPromptObj.transform.localPosition = new Vector3(0f, 1.8f, 0f);

            _worldPromptText = _worldPromptObj.AddComponent<TMPro.TextMeshPro>();
            var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                ?? Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null) _worldPromptText.font = fontAsset;

            _worldPromptText.text = "<b>[F]</b> PASANG\n<size=65%><color=#FFAA44>[RB] Gamepad</color></size>";
            _worldPromptText.fontSize = 3.6f;
            _worldPromptText.fontStyle = TMPro.FontStyles.Bold;
            _worldPromptText.alignment = TMPro.TextAlignmentOptions.Center;
            _worldPromptText.color = new Color(1f, 0.95f, 0.3f);
            _worldPromptText.outlineColor = Color.black;
            _worldPromptText.outlineWidth = 0.25f;
            _worldPromptText.rectTransform.sizeDelta = new Vector2(4.5f, 1.5f);

            _worldPromptObj.SetActive(false);
        }

        private Material GetOrCreateRedGhostMaterial()
        {
            if (_redGhostMaterial == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") 
                    ?? Shader.Find("Sprites/Default") 
                    ?? Shader.Find("Standard");

                _redGhostMaterial = new Material(s);
                _redGhostMaterial.name = "M_SnapGhost_Red50";
                Color red50 = new Color(1.0f, 0.05f, 0.05f, 0.5f);
                _redGhostMaterial.color = red50;

                if (_redGhostMaterial.HasProperty("_BaseColor")) _redGhostMaterial.SetColor("_BaseColor", red50);
                if (_redGhostMaterial.HasProperty("_Color")) _redGhostMaterial.SetColor("_Color", red50);
                if (_redGhostMaterial.HasProperty("_Surface")) _redGhostMaterial.SetFloat("_Surface", 1);
                if (_redGhostMaterial.HasProperty("_Blend")) _redGhostMaterial.SetFloat("_Blend", 0);
                if (_redGhostMaterial.HasProperty("_ZWrite")) _redGhostMaterial.SetFloat("_ZWrite", 0);
                _redGhostMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _redGhostMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _redGhostMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return _redGhostMaterial;
        }

        private void Update()
        {
            CheckCandidateProximity();
        }

        /// <summary>
        /// Mendeteksi jika ada pagar atau rumput yang dibawa mendekati lahan.
        /// Menampilkan bayangan merah 50% opacity dan badge UI [F].
        /// TIDAK otomatis snap sampai pemain menekan [F] atau [RB].
        /// </summary>
        private void CheckCandidateProximity()
        {
            if (IsFullyRepaired)
            {
                SetReadyState(false, null, null);
                return;
            }

            var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            CraftedFence detectedFence = null;
            CraftedGrass detectedGrass = null;

            // 1. Cek objek yang sedang diangkat Telekinesis Olly
            if (tk != null && tk.IsHoldingObject && tk.HeldRigidbody != null)
            {
                float distToPlot = Vector3.Distance(transform.position, tk.HeldRigidbody.position);
                float distToPlayer = Vector3.Distance(transform.position, tk.transform.position);
                if (distToPlot <= 16.0f || distToPlayer <= 16.0f)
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

            // 1b. Cek juga jika dipegang oleh OllyController langsung
            if (detectedFence == null && detectedGrass == null)
            {
                var oc = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
                if (oc != null && oc.IsHoldingObject && oc.TargetedObject != null)
                {
                    float distToPlot = Vector3.Distance(transform.position, oc.TargetedObject.position);
                    float distToPlayer = Vector3.Distance(transform.position, oc.transform.position);
                    if (distToPlot <= 16.0f || distToPlayer <= 16.0f)
                    {
                        var fence = oc.TargetedObject.GetComponent<CraftedFence>() ?? oc.TargetedObject.GetComponentInParent<CraftedFence>();
                        if (fence != null && !fence.IsSnapped) detectedFence = fence;

                        var grass = oc.TargetedObject.GetComponent<CraftedGrass>() ?? oc.TargetedObject.GetComponentInParent<CraftedGrass>();
                        if (grass != null && !grass.IsSnapped) detectedGrass = grass;
                    }
                }
            }

            // 2. Cek juga jika ada pagar atau rumput yang dibawa / didorong dekat lahan
            if (detectedFence == null && detectedGrass == null)
            {
                int hitCount = Physics.OverlapSphereNonAlloc(transform.position, 16.0f, _overlapBuffer);
                for (int i = 0; i < hitCount; i++)
                {
                    var col = _overlapBuffer[i];
                    if (col == null) continue;
                    var fence = col.GetComponent<CraftedFence>() ?? col.GetComponentInParent<CraftedFence>();
                    if (fence != null && !fence.IsSnapped)
                    {
                        if (IsAnyPlayerNear(fence.transform.position, 3.5f))
                        {
                            detectedFence = fence;
                            break;
                        }
                    }

                    var grass = col.GetComponent<CraftedGrass>() ?? col.GetComponentInParent<CraftedGrass>();
                    if (grass != null && !grass.IsSnapped)
                    {
                        if (IsAnyPlayerNear(grass.transform.position, 3.5f))
                        {
                            detectedGrass = grass;
                            break;
                        }
                    }
                }
            }

            if (detectedFence != null)
            {
                int closestIdx;
                FindMatchingFenceSockets(detectedFence, out closestIdx);

                if (_currentMatchingSocketIndices.Count > 0 && closestIdx != -1)
                {
                    _targetFenceSocketIdx = closestIdx;
                    SetReadyState(true, detectedFence, null);
                    UpdateSnapPreviewGhost(closestIdx, 0);

                    if (_worldPromptText != null)
                    {
                        string key = GetPromptKeyName();
                        _worldPromptText.text = $"<b>[{key}]</b> PASANG PAGAR";
                    }

                    if (CheckSnapInputPressed())
                    {
                        ConfirmSnap();
                    }
                }
                else
                {
                    _targetFenceSocketIdx = -1;
                    _currentMatchingSocketIndices.Clear();
                    SetReadyState(false, null, null);
                }
            }
            else if (detectedGrass != null)
            {
                _targetFenceSocketIdx = -1;
                _currentMatchingSocketIndices.Clear();

                Vector3 candidatePos = detectedGrass.transform.position;
                if (tk != null && tk.IsHoldingObject) candidatePos = tk.transform.position;

                string promptLabel;
                List<GameObject> targetCells = GetTargetGrassCells(detectedGrass, candidatePos, out promptLabel);

                if (targetCells != null && targetCells.Count > 0)
                {
                    _candidateTargetGrassCells = targetCells;
                    SetReadyState(true, null, detectedGrass);
                    UpdateSnapPreviewGhostForCells(targetCells);

                    if (_worldPromptText != null)
                    {
                        string key = GetPromptKeyName();
                        _worldPromptText.text = $"<b>[{key}]</b> {promptLabel}";
                    }

                    if (CheckSnapInputPressed())
                    {
                        ConfirmSnap();
                    }
                }
                else
                {
                    _candidateTargetGrassCells = null;
                    SetReadyState(false, null, null);
                }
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

        private bool IsAnyPlayerNear(Vector3 position, float radius)
        {
            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            float radiusSqr = radius * radius;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p != null && p.gameObject.activeInHierarchy && (position - p.transform.position).sqrMagnitude <= radiusSqr)
                {
                    return true;
                }
            }
            return false;
        }

        private void FindMatchingFenceSockets(CraftedFence fence, out int closestIdx)
        {
            _currentMatchingSocketIndices.Clear();
            closestIdx = -1;
            if (fence == null) return;

            float bestDist = float.MaxValue;
            Vector3 refPos = fence.transform.position;

            var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            if (tk != null && tk.IsHoldingObject)
            {
                refPos = tk.transform.position;
            }

            for (int i = 0; i < fenceSockets.Count; i++)
            {
                if (_snappedFenceIndices.Contains(i)) continue;
                if (fenceSockets[i] == null) continue;

                float targetLen = (i < requiredFenceLengths.Count) ? requiredFenceLengths[i] : 4f;
                if (Mathf.Abs(fence.Length - targetLen) < 0.5f)
                {
                    _currentMatchingSocketIndices.Add(i);
                    float dist = Vector3.Distance(refPos, fenceSockets[i].position);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        closestIdx = i;
                    }
                }
            }
        }

        private void UpdateSnapPreviewGhost(int closestSocketIdx, int grassCellsCount)
        {
            // 1. Fence Ghost Preview (Red 50% opacity pada semua soket kosong yang cocok)
            if (_currentMatchingSocketIndices.Count > 0 && _candidateFence != null)
            {
                EnsureFenceGhostObjects(_currentMatchingSocketIndices.Count);

                var candFilter = _candidateFence.GetComponentInChildren<MeshFilter>();
                Mesh shared = (candFilter != null) ? candFilter.sharedMesh : null;

                for (int k = 0; k < _currentMatchingSocketIndices.Count; k++)
                {
                    int sockIdx = _currentMatchingSocketIndices[k];
                    Transform targetSock = fenceSockets[sockIdx];
                    GameObject g = _fenceGhostObjs[k];

                    if (shared != null)
                    {
                        var mf = g.GetComponent<MeshFilter>();
                        if (mf != null) mf.sharedMesh = shared;
                    }

                    g.transform.position = targetSock.position;
                    g.transform.rotation = targetSock.rotation;
                    g.transform.localScale = Vector3.one;
                    g.SetActive(true);
                }

                for (int k = _currentMatchingSocketIndices.Count; k < _fenceGhostObjs.Count; k++)
                {
                    if (_fenceGhostObjs[k] != null) _fenceGhostObjs[k].SetActive(false);
                }

                if (closestSocketIdx >= 0 && closestSocketIdx < fenceSockets.Count && _worldPromptObj != null)
                {
                    _worldPromptObj.transform.position = fenceSockets[closestSocketIdx].position + Vector3.up * 1.3f;
                }
            }
            else
            {
                foreach (var g in _fenceGhostObjs)
                {
                    if (g != null) g.SetActive(false);
                }
            }

            // 2. Grass Ghost Preview (Red 50% opacity)
            if (grassCellsCount > 0 && _candidateGrass != null)
            {
                EnsureGrassGhostObjects(grassCellsCount);

                int ghostIdx = 0;
                Vector3 avgCenter = Vector3.zero;
                int activeGhosts = 0;

                for (int i = 0; i < gridCells.Count && ghostIdx < grassCellsCount; i++)
                {
                    if (gridCells[i] != null && !gridCells[i].activeSelf)
                    {
                        var g = _grassGhostObjs[ghostIdx];
                        g.transform.position = gridCells[i].transform.position + Vector3.up * 0.05f;
                        g.transform.rotation = gridCells[i].transform.rotation;
                        g.transform.localScale = gridCells[i].transform.lossyScale;
                        g.SetActive(true);

                        avgCenter += g.transform.position;
                        activeGhosts++;
                        ghostIdx++;
                    }
                }

                for (int i = ghostIdx; i < _grassGhostObjs.Count; i++)
                {
                    if (_grassGhostObjs[i] != null) _grassGhostObjs[i].SetActive(false);
                }

                if (activeGhosts > 0 && _worldPromptObj != null)
                {
                    avgCenter /= activeGhosts;
                    _worldPromptObj.transform.position = avgCenter + Vector3.up * 1.3f;
                }
            }
            else
            {
                foreach (var g in _grassGhostObjs)
                {
                    if (g != null) g.SetActive(false);
                }
            }
        }

        private void UpdateSnapPreviewGhostForCells(List<GameObject> targetCells)
        {
            // Nonaktifkan preview pagar
            foreach (var g in _fenceGhostObjs)
            {
                if (g != null) g.SetActive(false);
            }

            if (targetCells == null || targetCells.Count == 0)
            {
                foreach (var g in _grassGhostObjs)
                {
                    if (g != null) g.SetActive(false);
                }
                return;
            }

            EnsureGrassGhostObjects(targetCells.Count);

            Vector3 avgCenter = Vector3.zero;
            int activeCount = 0;

            for (int i = 0; i < targetCells.Count; i++)
            {
                if (targetCells[i] != null)
                {
                    var g = _grassGhostObjs[i];
                    g.transform.position = targetCells[i].transform.position + Vector3.up * 0.05f;
                    g.transform.rotation = targetCells[i].transform.rotation;
                    g.transform.localScale = targetCells[i].transform.lossyScale;
                    g.SetActive(true);

                    avgCenter += g.transform.position;
                    activeCount++;
                }
            }

            for (int i = activeCount; i < _grassGhostObjs.Count; i++)
            {
                if (_grassGhostObjs[i] != null) _grassGhostObjs[i].SetActive(false);
            }

            if (activeCount > 0 && _worldPromptObj != null)
            {
                avgCenter /= activeCount;
                _worldPromptObj.transform.position = avgCenter + Vector3.up * 1.3f;
            }
        }

        private void EnsureGrassGhostObjects(int count)
        {
            while (_grassGhostObjs.Count < count)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = $"Ghost_Grass_RedPreview_{_grassGhostObjs.Count}";
                var c = g.GetComponent<Collider>();
                if (c != null) Destroy(c);
                var r = g.GetComponent<Renderer>();
                if (r != null) r.material = GetOrCreateRedGhostMaterial();
                g.SetActive(false);
                _grassGhostObjs.Add(g);
            }
        }

        private void EnsureFenceGhostObjects(int count)
        {
            while (_fenceGhostObjs.Count < count)
            {
                GameObject g = new GameObject($"Ghost_Fence_RedPreview_{_fenceGhostObjs.Count}");
                g.AddComponent<MeshFilter>();
                var r = g.AddComponent<MeshRenderer>();
                r.material = GetOrCreateRedGhostMaterial();
                g.SetActive(false);
                _fenceGhostObjs.Add(g);
            }
        }

        private void SetReadyState(bool ready, CraftedFence fence, CraftedGrass grass)
        {
            IsReadyToSnap = ready;
            _candidateFence = fence;
            _candidateGrass = grass;

            if (!ready)
            {
                _targetFenceSocketIdx = -1;
                _currentMatchingSocketIndices.Clear();
                _candidateTargetGrassCells = null;
                UpdateSnapPreviewGhost(-1, 0);
            }

            if (_worldPromptObj != null && _worldPromptObj.activeSelf != ready)
            {
                _worldPromptObj.SetActive(ready);
            }
        }

        private bool CheckSnapInputPressed()
        {
            // 1. Keyboard [F]
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.fKey.wasPressedThisFrame)
            {
                return true;
            }


            // 2. Gamepad [Y / X] (Telekinesis Drop / Pick Up)
            var pad = UnityEngine.InputSystem.Gamepad.all.Count > 0 ? UnityEngine.InputSystem.Gamepad.all[0] : UnityEngine.InputSystem.Gamepad.current;
            if (pad != null && (pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame)) return true;
            if (UnityEngine.InputSystem.Gamepad.all.Count > 1 && (UnityEngine.InputSystem.Gamepad.all[1].buttonNorth.wasPressedThisFrame || UnityEngine.InputSystem.Gamepad.all[1].buttonWest.wasPressedThisFrame)) return true;


            return false;
        }

        /// <summary>
        /// Mengeksekusi penempelan pagar atau rumput ke lahan hanya ketika pemain menekan tombol [F] / [RB].
        /// </summary>
        public void ConfirmSnap()
        {
            if (_candidateFence != null)
            {
                CraftedFence fence = _candidateFence;
                int targetIdx = _targetFenceSocketIdx;
                SetReadyState(false, null, null);
                HandleFenceSnap(fence, targetIdx);
            }
            else if (_candidateGrass != null)
            {
                CraftedGrass grass = _candidateGrass;
                var targetCells = _candidateTargetGrassCells;
                SetReadyState(false, null, null);
                HandleGrassSnap(grass, targetCells);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Jangan otomatis langsung menempel saat menyentuh trigger.
            // CheckCandidateProximity akan mendeteksi dan menunggu input [F] / [RB] dari pemain.
        }

        private void HandleFenceSnap(CraftedFence fence, int targetIdx = -1)
        {
            int matchedIndex = targetIdx;

            if (matchedIndex < 0 || matchedIndex >= fenceSockets.Count || _snappedFenceIndices.Contains(matchedIndex))
            {
                int closestIdx;
                FindMatchingFenceSockets(fence, out closestIdx);
                matchedIndex = closestIdx;
            }

            if (matchedIndex != -1)
            {
                _snappedFenceIndices.Add(matchedIndex);

                // Lepas dari telekinesis Olly jika sedang dipegang
                var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
                var fenceRb = fence.GetComponent<Rigidbody>();
                if (tk != null && fenceRb != null && tk.TargetedRigidbody == fenceRb)
                {
                    tk.NotifyObjectSnapped(fenceRb);
                }

                var oc = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
                if (oc != null && fenceRb != null && oc.TargetedObject == fenceRb)
                {
                    oc.ReleaseObject();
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

        private void HandleGrassSnap(CraftedGrass grass, List<GameObject> targetCells = null)
        {
            if (targetCells == null || targetCells.Count == 0)
            {
                targetCells = GetTargetGrassCells(grass, grass.transform.position, out _);
            }

            if (targetCells != null && targetCells.Count > 0)
            {
                // Lepas dari telekinesis Olly jika sedang dipegang
                var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
                var grassRb = grass.GetComponent<Rigidbody>();
                if (tk != null && grassRb != null && tk.TargetedRigidbody == grassRb)
                {
                    tk.NotifyObjectSnapped(grassRb);
                }

                var oc = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
                if (oc != null && grassRb != null && oc.TargetedObject == grassRb)
                {
                    oc.ReleaseObject();
                }

                // Aktifkan visual petak rumput hijau pada targetCells
                foreach (var cell in targetCells)
                {
                    if (cell != null && !cell.activeSelf)
                    {
                        cell.SetActive(true);
                    }
                }

                _grassAreaFilled += grass.AreaValue;
                grass.SnapToGrid();
                Destroy(grass.gameObject, 0.2f); // Hancurkan objek lempengan yang dibawa karena sudah menyatu ke grid

                Debug.Log($"[FarmPlot] Rumput {grass.Shape} luas {grass.AreaValue} berhasil dipasang di lahan {plotType}! Total terisi: {_grassAreaFilled}/{totalRequiredArea}");
                CheckFullRepairStatus();
            }
            else
            {
                Debug.LogWarning($"[FarmPlot] Lempengan rumput {grass.Shape} luas {grass.AreaValue} tidak cocok dengan slot lahan {plotType}!");
                if (grassMachine != null)
                {
                    grassMachine.RegisterWrongCraft();
                }
            }
        }

        private bool _isReportedRepaired = false;

        private void CheckFullRepairStatus()
        {
            if (_isReportedRepaired) return;

            if (_fencesCompleted && _grassAreaFilled >= totalRequiredArea)
            {
                _isReportedRepaired = true;
                Debug.Log($"[FarmPlot] LAHAN {plotType} TELAH 100% DIPERBAIKI (PAGAR & RUMPUT LENGKAP)!");
                OnPlotFullyRepaired?.Invoke();

                RepairedPlotsCount++;
                if (AreAllPlotsRepaired() || RepairedPlotsCount >= 2)
                {
                    Debug.Log("[FarmPlot] KEDUA LAHAN TELAH SELESAI DIPERBAIKI! MEMANGGIL TRUK PENJEMPUT...");
                    OnAllPlotsRepaired?.Invoke();
                }
            }
        }

        /// <summary>
        /// Selesaikan seluruh pagar pada lahan ini secara instan (Developer Mode / Cheat).
        /// </summary>
        public void InstantCompleteFences()
        {
            if (_fencesCompleted) return;

            for (int i = 0; i < fenceSockets.Count; i++)
            {
                if (_snappedFenceIndices.Contains(i)) continue;
                if (fenceSockets[i] == null) continue;

                float targetLen = (i < requiredFenceLengths.Count) ? requiredFenceLengths[i] : 4f;

                GameObject fenceObj = new GameObject($"Fence_Snapped_{i}_{plotType}");
                fenceObj.transform.position = fenceSockets[i].position;
                fenceObj.transform.rotation = fenceSockets[i].rotation;
                var fenceComp = fenceObj.AddComponent<CraftedFence>();
                fenceComp.Initialize(targetLen);
                fenceComp.SnapToSocket(fenceSockets[i]);

                _snappedFenceIndices.Add(i);
            }

            _fencesCompleted = true;
            Debug.Log($"[DeveloperMode] Seluruh pagar lahan {plotType} berhasil diselesaikan!");
            CheckFullRepairStatus();
        }

        /// <summary>
        /// Selesaikan seluruh petak rumput pada lahan ini secara instan (Developer Mode / Cheat).
        /// </summary>
        public void InstantCompleteGrass()
        {
            if (_grassAreaFilled >= totalRequiredArea) return;

            if (gridCells != null)
            {
                foreach (var cell in gridCells)
                {
                    if (cell != null && !cell.activeSelf)
                    {
                        cell.SetActive(true);
                    }
                }
            }

            _grassAreaFilled = totalRequiredArea;
            Debug.Log($"[DeveloperMode] Seluruh rumput lahan {plotType} berhasil dipenuhi ({_grassAreaFilled}/{totalRequiredArea})!");
            CheckFullRepairStatus();
        }

        public static void DevCompleteAllFences()
        {
            var plots = Object.FindObjectsByType<FarmPlotSocketManager>(FindObjectsInactive.Exclude);
            foreach (var p in plots)
            {
                if (p != null) p.InstantCompleteFences();
            }
        }

        public static void DevCompleteAllGrass()
        {
            var plots = Object.FindObjectsByType<FarmPlotSocketManager>(FindObjectsInactive.Exclude);
            foreach (var p in plots)
            {
                if (p != null) p.InstantCompleteGrass();
            }
        }

        #region Split-Screen Multi-Camera Aware Prompt Badge (Chapter 1 Style)

        private static GUIStyle _promptBoxStyle;
        private static GUIStyle _promptTextStyle;

        private void OnGUI()
        {
            if (!IsReadyToSnap) return;

            Vector3 worldPos = transform.position + new Vector3(0f, 1.5f, 0f);

            int camCount = PolyAndOlly.Core.RuntimeEntityRegistry.GetActiveCameras(ref _camBuffer);
            for (int i = 0; i < camCount; i++)
            {
                Camera cam = _camBuffer[i];
                if (cam == null || !cam.isActiveAndEnabled) continue;

                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                if (screenPos.z <= 0.1f) continue;

                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;

                InitStylesIfNeeded();

                float guiX = screenPos.x;
                float guiY = Screen.height - screenPos.y;

                float badgeWidth = 230f;
                float badgeHeight = 38f;
                Rect badgeRect = new Rect(guiX - badgeWidth * 0.5f, guiY - badgeHeight * 0.5f, badgeWidth, badgeHeight);

                string key = GetPromptKeyName();
                string promptText = _candidateFence != null 
                    ? $"🎮 <b>[{key}]</b> PASANG PAGAR" 
                    : $"🎮 <b>[{key}]</b> PASANG RUMPUT";

                GUI.Box(badgeRect, GUIContent.none, _promptBoxStyle);
                GUI.Label(badgeRect, promptText, _promptTextStyle);
            }
        }

        private string GetPromptKeyName()
        {
            var olly = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
            string key = PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, olly);
            return string.IsNullOrEmpty(key) ? "RB" : key;
        }

        private Camera GetActiveCameraForPrompt()
        {
            return PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayerCamera(true);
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
