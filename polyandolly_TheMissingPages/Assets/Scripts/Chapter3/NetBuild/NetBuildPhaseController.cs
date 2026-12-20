using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Chapter3.NetFolding;
using Chapter1.Common;
using PolyAndOlly.UI;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Pengatur alur utama 3 fase di SC_Chapter3-Revisi:
    /// - Fase 1: 4 Platform (A..D) -> 2 Jaring Benar + 2 Jaring Pengecoh -> Tangga 6 Balok
    /// - Fase 2: 6 Platform (A..F) -> 2 Jaring Benar + 4 Jaring Pengecoh -> Jembatan 6 Tabung + 6 Balok
    /// - Fase 3: 8 Platform (A..H) -> 2 Jaring Benar + 6 Jaring Pengecoh -> Istana Disney
    /// </summary>
    [DisallowMultipleComponent]
    public class NetBuildPhaseController : MonoBehaviour
    {
        public static NetBuildPhaseController Instance { get; private set; }

        [Header("Phase Configurations")]
        [SerializeField] private List<NetBuildPhaseConfig> phaseConfigs = new List<NetBuildPhaseConfig>();
        [SerializeField] private int currentPhaseIndex = 0;

        [Header("Prefabs Jaring & Solid")]
        [SerializeField] private GameObject netBalokPrefab;
        [SerializeField] private GameObject netTabungPrefab;
        [SerializeField] private GameObject netKerucutPrefab;
        [SerializeField] private GameObject netPrismaPrefab;
        [SerializeField] private GameObject netKubusPrefab;
        [SerializeField] private GameObject netLimasPrefab;

        [Header("Structure Builders per Fase")]
        [SerializeField] private StructureBuilder stairsBuilderPhase1;
        [SerializeField] private StructureBuilder bridgeBuilderPhase2;
        [SerializeField] private StructureBuilder castleBuilderPhase3;

        [Header("Platforms per Fase")]
        [SerializeField] private List<NetBuildPlatform> platformsPhase1 = new List<NetBuildPlatform>();
        [SerializeField] private List<NetBuildPlatform> platformsPhase2 = new List<NetBuildPlatform>();
        [SerializeField] private List<NetBuildPlatform> platformsPhase3 = new List<NetBuildPlatform>();

        [Header("Checkpoints & Transition")]
        [SerializeField] private Transform checkpointPhase1Start;
        [SerializeField] private Transform checkpointPhase2Start;
        [SerializeField] private Transform checkpointPhase3Start;
        [SerializeField] private GameObject portalToChapter4;
        [SerializeField] private PolyAndOlly.ChapterFlow.ChapterPaperFragmentPickup paperFragmentReward;
        [SerializeField] private PolyAndOlly.ChapterFlow.ChapterPortalGate portalGateToChapter4;
        [SerializeField] private GameObject castleExitGateToAdv3;

        [Header("NPC Pemandu per Fase")]
        [SerializeField] private TutorialNpc npcPhase1;
        [SerializeField] private TutorialNpc npcPhase2;
        [SerializeField] private TutorialNpc npcPhase3;

        [Header("Minigame & HUD")]
        [SerializeField] private NetBuildMinigame minigameController;
        [SerializeField] private NetBuildChecklistHUD checklistHUD;

        private Dictionary<NetBuildShape, GameObject> _prefabMap;
        private readonly bool[] _phaseChecklistUnlocked = new bool[3];

        public int CurrentPhaseIndex => currentPhaseIndex;
        public NetBuildPhaseConfig CurrentConfig => (phaseConfigs != null && currentPhaseIndex < phaseConfigs.Count) ? phaseConfigs[currentPhaseIndex] : null;
        public bool IsCurrentPhaseUnlocked => IsPhaseUnlocked(currentPhaseIndex);

        public bool IsPhaseUnlocked(int phaseIndex)
        {
            return phaseIndex >= 0 && phaseIndex < _phaseChecklistUnlocked.Length && _phaseChecklistUnlocked[phaseIndex];
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            BuildPrefabMap();
            EnsureDefaultConfigs();
        }

        private void Start()
        {
            if (minigameController == null) minigameController = FindFirstObjectByType<NetBuildMinigame>();
            if (checklistHUD == null) checklistHUD = FindFirstObjectByType<NetBuildChecklistHUD>();

            if (portalGateToChapter4 != null)
            {
                bool alreadyCollected = paperFragmentReward != null &&
                                        PolyAndOlly.Core.SaveService.HasCollectedPaperFragment(paperFragmentReward.FragmentId);
                if (alreadyCollected || !portalGateToChapter4.StartDormant) portalGateToChapter4.ActivatePortalImmediate();
                else portalGateToChapter4.SetDormantImmediate();
            }
            else if (portalToChapter4 != null)
            {
                portalToChapter4.SetActive(false);
            }

            ResolveNpcAndCheckpointListeners();
            StartPhase(currentPhaseIndex);
        }

        private void OnDestroy()
        {
            UnbindNpcAndCheckpointListeners();
        }

        private void ResolveNpcAndCheckpointListeners()
        {
            if (npcPhase1 == null) npcPhase1 = GameObject.Find("NPC_Tutorial_Ch3_Fase1")?.GetComponent<TutorialNpc>();
            if (npcPhase2 == null) npcPhase2 = GameObject.Find("NPC_Tutorial_Ch3_Fase2")?.GetComponent<TutorialNpc>();
            if (npcPhase3 == null) npcPhase3 = GameObject.Find("NPC_Tutorial_Ch3_Fase3")?.GetComponent<TutorialNpc>();

            if (npcPhase1 != null)
            {
                npcPhase1.OnDialogClosed.RemoveListener(HandleNpcPhase1Closed);
                npcPhase1.OnDialogClosed.AddListener(HandleNpcPhase1Closed);
            }
            if (npcPhase2 != null)
            {
                npcPhase2.OnDialogClosed.RemoveListener(HandleNpcPhase2Closed);
                npcPhase2.OnDialogClosed.AddListener(HandleNpcPhase2Closed);
            }
            if (npcPhase3 != null)
            {
                npcPhase3.OnDialogClosed.RemoveListener(HandleNpcPhase3Closed);
                npcPhase3.OnDialogClosed.AddListener(HandleNpcPhase3Closed);
            }

            if (checkpointPhase1Start != null)
            {
                var cp1 = checkpointPhase1Start.GetComponent<SimpleCheckpoint>();
                if (cp1 != null)
                {
                    cp1.OnCheckpointActivated.RemoveListener(HandleCheckpoint1Activated);
                    cp1.OnCheckpointActivated.AddListener(HandleCheckpoint1Activated);
                }
            }
            if (checkpointPhase2Start != null)
            {
                var cp2 = checkpointPhase2Start.GetComponent<SimpleCheckpoint>();
                if (cp2 != null)
                {
                    cp2.OnCheckpointActivated.RemoveListener(HandleCheckpoint2Activated);
                    cp2.OnCheckpointActivated.AddListener(HandleCheckpoint2Activated);
                }
            }
            if (checkpointPhase3Start != null)
            {
                var cp3 = checkpointPhase3Start.GetComponent<SimpleCheckpoint>();
                if (cp3 != null)
                {
                    cp3.OnCheckpointActivated.RemoveListener(HandleCheckpoint3Activated);
                    cp3.OnCheckpointActivated.AddListener(HandleCheckpoint3Activated);
                }
            }
        }

        private void UnbindNpcAndCheckpointListeners()
        {
            if (npcPhase1 != null) npcPhase1.OnDialogClosed.RemoveListener(HandleNpcPhase1Closed);
            if (npcPhase2 != null) npcPhase2.OnDialogClosed.RemoveListener(HandleNpcPhase2Closed);
            if (npcPhase3 != null) npcPhase3.OnDialogClosed.RemoveListener(HandleNpcPhase3Closed);

            if (checkpointPhase1Start != null)
            {
                var cp1 = checkpointPhase1Start.GetComponent<SimpleCheckpoint>();
                if (cp1 != null) cp1.OnCheckpointActivated.RemoveListener(HandleCheckpoint1Activated);
            }
            if (checkpointPhase2Start != null)
            {
                var cp2 = checkpointPhase2Start.GetComponent<SimpleCheckpoint>();
                if (cp2 != null) cp2.OnCheckpointActivated.RemoveListener(HandleCheckpoint2Activated);
            }
            if (checkpointPhase3Start != null)
            {
                var cp3 = checkpointPhase3Start.GetComponent<SimpleCheckpoint>();
                if (cp3 != null) cp3.OnCheckpointActivated.RemoveListener(HandleCheckpoint3Activated);
            }
        }

        private void HandleNpcPhase1Closed() => OnNpcDialogFinished(0);
        private void HandleNpcPhase2Closed() => OnNpcDialogFinished(1);
        private void HandleNpcPhase3Closed() => OnNpcDialogFinished(2);
        private void HandleCheckpoint1Activated() => NotifyPlayerEnteredPhaseIsland(0);
        private void HandleCheckpoint2Activated() => NotifyPlayerEnteredPhaseIsland(1);
        private void HandleCheckpoint3Activated() => NotifyPlayerEnteredPhaseIsland(2);

        private void OnNpcDialogFinished(int npcPhaseIndex)
        {
            if (npcPhaseIndex < 0 || npcPhaseIndex >= _phaseChecklistUnlocked.Length) return;

            _phaseChecklistUnlocked[npcPhaseIndex] = true;

            // Bebas urutan: jika pemain berbicara ke NPC fase lain yang belum aktif, aktifkan fase tersebut
            if (currentPhaseIndex != npcPhaseIndex)
            {
                StartPhase(npcPhaseIndex);
                return;
            }

            if (minigameController != null)
            {
                minigameController.SetFoldingUnlocked(true);
            }

            if (checklistHUD != null)
            {
                checklistHUD.BindPhase(CurrentConfig, GetStructureBuilder(currentPhaseIndex));
                checklistHUD.SetVisible(true);
            }
        }

        public void NotifyPlayerEnteredPhaseIsland(int targetPhaseIndex)
        {
            if (phaseConfigs == null || targetPhaseIndex < 0 || targetPhaseIndex >= phaseConfigs.Count) return;
            if (targetPhaseIndex == currentPhaseIndex) return;

            Debug.Log($"<color=cyan>[NetBuildPhaseController]</color> Pemain memasuki Pulau Fase {targetPhaseIndex + 1} -> Memulai Fase {targetPhaseIndex + 1}!");
            StartPhase(targetPhaseIndex);
        }

        private void BuildPrefabMap()
        {
            _prefabMap = new Dictionary<NetBuildShape, GameObject>
            {
                { NetBuildShape.Balok, netBalokPrefab },
                { NetBuildShape.Tabung, netTabungPrefab },
                { NetBuildShape.Kerucut, netKerucutPrefab },
                { NetBuildShape.Prisma, netPrismaPrefab },
                { NetBuildShape.Kubus, netKubusPrefab },
                { NetBuildShape.Limas, netLimasPrefab }
            };
        }

        private void EnsureDefaultConfigs()
        {
            if (phaseConfigs == null || phaseConfigs.Count == 0)
            {
                phaseConfigs = new List<NetBuildPhaseConfig>();

                // Fase 1: Tangga 6 Balok (4 Platform: 2 Benar + 2 Pengecoh)
                var p1 = new NetBuildPhaseConfig
                {
                    phaseIndex = 0,
                    phaseTitle = "Fase 1: Tangga Balok",
                    phaseDescription = "Rangkai jaring-jaring balok untuk membuat tangga 6 undakan!",
                    platformCount = 4,
                    required = new List<ShapeRequirement> { new ShapeRequirement(NetBuildShape.Balok, 6) },
                    decoys = new List<ShapeRequirement>
                    {
                        new ShapeRequirement(NetBuildShape.Kubus, 1),
                        new ShapeRequirement(NetBuildShape.Tabung, 1)
                    }
                };
                phaseConfigs.Add(p1);

                // Fase 2: Jembatan 6 Tabung + 6 Balok (6 Platform: 2 Benar + 4 Pengecoh)
                var p2 = new NetBuildPhaseConfig
                {
                    phaseIndex = 1,
                    phaseTitle = "Fase 2: Jembatan Pilar",
                    phaseDescription = "Rangkai 6 tabung pilar dan 6 balok jalan untuk menyeberangi sungai!",
                    platformCount = 6,
                    required = new List<ShapeRequirement>
                    {
                        new ShapeRequirement(NetBuildShape.Tabung, 6),
                        new ShapeRequirement(NetBuildShape.Balok, 6)
                    },
                    decoys = new List<ShapeRequirement>
                    {
                        new ShapeRequirement(NetBuildShape.Kerucut, 1),
                        new ShapeRequirement(NetBuildShape.Prisma, 1),
                        new ShapeRequirement(NetBuildShape.Kubus, 1),
                        new ShapeRequirement(NetBuildShape.Limas, 1)
                    }
                };
                phaseConfigs.Add(p2);

                // Fase 3: Istana Disney (8 Platform: 2 Benar + 6 Pengecoh)
                var p3 = new NetBuildPhaseConfig
                {
                    phaseIndex = 2,
                    phaseTitle = "Fase 3: Istana Kerajaan",
                    phaseDescription = "Rangkai istana megah: 4 tabung, 4 kerucut, 5 balok, dan 1 prisma!",
                    platformCount = 8,
                    required = new List<ShapeRequirement>
                    {
                        new ShapeRequirement(NetBuildShape.Tabung, 4),
                        new ShapeRequirement(NetBuildShape.Kerucut, 4),
                        new ShapeRequirement(NetBuildShape.Balok, 5),
                        new ShapeRequirement(NetBuildShape.Prisma, 1)
                    },
                    decoys = new List<ShapeRequirement>
                    {
                        new ShapeRequirement(NetBuildShape.Kubus, 3),
                        new ShapeRequirement(NetBuildShape.Limas, 3)
                    }
                };
                phaseConfigs.Add(p3);
            }
        }

        private void ClearInactivePhasePlatforms(int activePhaseIndex)
        {
            for (int p = 0; p < 3; p++)
            {
                if (p == activePhaseIndex) continue;
                List<NetBuildPlatform> inactivePlatforms = GetPlatforms(p);
                if (inactivePlatforms == null) continue;

                for (int i = 0; i < inactivePlatforms.Count; i++)
                {
                    if (inactivePlatforms[i] != null)
                    {
                        inactivePlatforms[i].ClearPlatform();
                    }
                }
            }
        }

        public void StartPhase(int phaseIndex)
        {
            currentPhaseIndex = Mathf.Clamp(phaseIndex, 0, phaseConfigs.Count - 1);
            NetBuildPhaseConfig cfg = phaseConfigs[currentPhaseIndex];
            bool unlocked = IsPhaseUnlocked(currentPhaseIndex);

            Debug.Log($"<color=cyan>[NetBuildPhaseController]</color> Memulai {cfg.phaseTitle} (NPC Unlocked={unlocked})!");

            StructureBuilder activeBuilder = GetStructureBuilder(currentPhaseIndex);
            List<NetBuildPlatform> activePlatforms = GetPlatforms(currentPhaseIndex);

            if (minigameController != null)
            {
                minigameController.ClearRegisteredItems();
                minigameController.SetActiveStructureBuilder(activeBuilder);
                minigameController.SetFoldingUnlocked(unlocked);
            }

            if (activeBuilder != null)
            {
                activeBuilder.OnStructureCompleted -= HandleActiveStructureCompleted;
                activeBuilder.OnStructureCompleted += HandleActiveStructureCompleted;
            }

            // Bersihkan platform fase yang tidak aktif serta seluruh platform fase ini terlebih dahulu
            ClearInactivePhasePlatforms(currentPhaseIndex);

            List<NetBuildPlatform> validPlatforms = new List<NetBuildPlatform>();
            for (int i = 0; i < activePlatforms.Count; i++)
            {
                if (activePlatforms[i] != null)
                {
                    activePlatforms[i].ClearPlatform();
                    validPlatforms.Add(activePlatforms[i]);
                }
            }

            if (activeBuilder == null || !activeBuilder.IsCompleted)
            {
                // Acak urutan platform agar 2 jaring benar dan (N-2) pengecoh tersebar acak
                List<int> indices = new List<int>(validPlatforms.Count);
                for (int i = 0; i < validPlatforms.Count; i++) indices.Add(i);
                for (int i = indices.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    int tmp = indices[i];
                    indices[i] = indices[j];
                    indices[j] = tmp;
                }

                const int targetCorrectOnBoard = 2;
                List<NetBuildShape> decoyPool = GetDecoyPool(currentPhaseIndex);

                for (int k = 0; k < indices.Count; k++)
                {
                    NetBuildPlatform plat = validPlatforms[indices[k]];
                    bool isCorrectSlot = k < targetCorrectOnBoard;

                    NetBuildShape shape = isCorrectSlot
                        ? PickNextNeededShape(currentPhaseIndex)
                        : PickDecoyShape(decoyPool, k - targetCorrectOnBoard);

                    plat.SpawnSingleNet(shape, GetPrefabForShape(shape));
                }
            }

            if (minigameController != null)
            {
                minigameController.SetFoldingUnlocked(unlocked);
            }

            if (checklistHUD != null)
            {
                checklistHUD.BindPhase(cfg, activeBuilder);
                checklistHUD.SetVisible(unlocked);
            }
        }

        public void RequestPlatformRespawn(NetBuildPlatform platform)
        {
            if (platform == null) return;

            List<NetBuildPlatform> currentPhasePlatforms = GetPlatforms(currentPhaseIndex);
            if (currentPhasePlatforms == null || !currentPhasePlatforms.Contains(platform))
            {
                return;
            }

            StructureBuilder activeBuilder = GetStructureBuilder(currentPhaseIndex);
            if (activeBuilder == null || activeBuilder.IsCompleted)
            {
                return;
            }

            Dictionary<NetBuildShape, int> unfilledCounts = GetUnfilledShapeCounts(activeBuilder);
            if (unfilledCounts.Count == 0)
            {
                return;
            }

            List<NetBuildPlatform> platforms = GetPlatforms(currentPhaseIndex);
            List<NetBuildShape> decoyPool = GetDecoyPool(currentPhaseIndex);

            // Segarkan platform idle lain yang kebetulan masih memegang bentuk fase yang kuota slotnya sudah 0
            for (int i = 0; i < platforms.Count; i++)
            {
                NetBuildPlatform other = platforms[i];
                if (other == null || other == platform || other.CurrentItem == null || other.CurrentItem.IsCompleted) continue;

                NetBuildShape s = other.CurrentItem.Shape;
                bool isPhaseReq = IsPhaseRequiredShape(currentPhaseIndex, s);
                bool stillNeeded = unfilledCounts.ContainsKey(s);
                bool beingFolded = minigameController != null && minigameController.IsItemBeingFolded(other.CurrentItem);

                if (isPhaseReq && !stillNeeded && !beingFolded)
                {
                    NetBuildShape replacement = PickNextNeededShape(currentPhaseIndex);
                    other.SpawnSingleNet(replacement, GetPrefabForShape(replacement));
                    Debug.Log($"<color=yellow>[NetBuildPhaseController]</color> Platform {other.PlatformId} diperbarui dari {s} (kuota penuh) -> {replacement}");
                }
            }

            // Hitung berapa banyak jaring benar (yang masih dibutuhkan) aktif di platform lain
            int activeCorrectCount = 0;
            List<NetBuildPlatform> idleDecoyPlatforms = new List<NetBuildPlatform>();

            for (int i = 0; i < platforms.Count; i++)
            {
                NetBuildPlatform other = platforms[i];
                if (other == null || other == platform || other.CurrentItem == null || other.CurrentItem.IsCompleted) continue;

                NetBuildShape s = other.CurrentItem.Shape;
                if (unfilledCounts.ContainsKey(s))
                {
                    activeCorrectCount++;
                }
                else
                {
                    bool beingFolded = minigameController != null && minigameController.IsItemBeingFolded(other.CurrentItem);
                    if (!beingFolded)
                    {
                        idleDecoyPlatforms.Add(other);
                    }
                }
            }

            const int targetCorrectOnBoard = 2;

            if (activeCorrectCount < targetCorrectOnBoard)
            {
                // Harus munculkan jaring benar baru agar tepat 2 benar di papan
                // Acak antara platform ini atau bertukar tempat dengan salah satu platform pengecoh yang idle
                List<NetBuildPlatform> candidates = new List<NetBuildPlatform> { platform };
                candidates.AddRange(idleDecoyPlatforms);
                NetBuildPlatform correctTarget = candidates[UnityEngine.Random.Range(0, candidates.Count)];

                NetBuildShape neededShape = PickNextNeededShape(currentPhaseIndex);

                if (correctTarget == platform)
                {
                    platform.SpawnSingleNet(neededShape, GetPrefabForShape(neededShape));
                    Debug.Log($"<color=yellow>[NetBuildPhaseController]</color> Platform {platform.PlatformId} respawn JARING BENAR: {neededShape}");
                }
                else
                {
                    NetBuildShape decoyShape = PickDecoyShape(decoyPool, UnityEngine.Random.Range(0, decoyPool.Count));
                    platform.SpawnSingleNet(decoyShape, GetPrefabForShape(decoyShape));
                    correctTarget.SpawnSingleNet(neededShape, GetPrefabForShape(neededShape));
                    Debug.Log($"<color=yellow>[NetBuildPhaseController]</color> Platform {platform.PlatformId} respawn PENGECOH ({decoyShape}), posisi BENAR ({neededShape}) pindah acak ke Platform {correctTarget.PlatformId}");
                }
            }
            else
            {
                // Sudah ada 2 jaring benar aktif di platform lain -> platform ini respawn pengecoh
                NetBuildShape decoyShape = PickDecoyShape(decoyPool, UnityEngine.Random.Range(0, decoyPool.Count));
                platform.SpawnSingleNet(decoyShape, GetPrefabForShape(decoyShape));
                Debug.Log($"<color=yellow>[NetBuildPhaseController]</color> Platform {platform.PlatformId} respawn PENGECOH: {decoyShape}");
            }
        }

        private Dictionary<NetBuildShape, int> GetUnfilledShapeCounts(StructureBuilder builder)
        {
            var counts = new Dictionary<NetBuildShape, int>();
            if (builder == null || builder.Slots == null) return counts;

            for (int i = 0; i < builder.Slots.Count; i++)
            {
                StructureSlot slot = builder.Slots[i];
                if (!slot.isFilled)
                {
                    if (!counts.ContainsKey(slot.requiredShape))
                        counts[slot.requiredShape] = 0;
                    counts[slot.requiredShape]++;
                }
            }
            return counts;
        }

        private bool IsPhaseRequiredShape(int phaseIndex, NetBuildShape shape)
        {
            if (phaseConfigs == null || phaseIndex < 0 || phaseIndex >= phaseConfigs.Count) return false;
            var req = phaseConfigs[phaseIndex].required;
            if (req == null) return false;

            for (int i = 0; i < req.Count; i++)
            {
                if (req[i].shape == shape && req[i].count > 0) return true;
            }
            return false;
        }

        private List<NetBuildShape> GetDecoyPool(int phaseIndex)
        {
            var pool = new List<NetBuildShape>();
            NetBuildShape[] allShapes = (NetBuildShape[])Enum.GetValues(typeof(NetBuildShape));
            for (int i = 0; i < allShapes.Length; i++)
            {
                if (!IsPhaseRequiredShape(phaseIndex, allShapes[i]))
                {
                    pool.Add(allShapes[i]);
                }
            }
            if (pool.Count == 0)
            {
                pool.Add(NetBuildShape.Kubus);
                pool.Add(NetBuildShape.Limas);
            }
            return pool;
        }

        private NetBuildShape PickDecoyShape(List<NetBuildShape> decoyPool, int offsetIndex)
        {
            if (decoyPool == null || decoyPool.Count == 0) return NetBuildShape.Kubus;
            int idx = Mathf.Abs(offsetIndex) % decoyPool.Count;
            return decoyPool[idx];
        }

        public NetBuildShape GetNextShapeForPlatform(int phaseIndex)
        {
            return PickNextNeededShape(phaseIndex);
        }

        private NetBuildShape PickNextNeededShape(int phaseIndex)
        {
            StructureBuilder builder = GetStructureBuilder(phaseIndex);
            if (builder == null) return NetBuildShape.Balok;

            Dictionary<NetBuildShape, int> unfilledCounts = GetUnfilledShapeCounts(builder);
            if (unfilledCounts.Count == 0)
            {
                return NetBuildShape.Balok;
            }

            List<NetBuildPlatform> platforms = GetPlatforms(phaseIndex);
            Dictionary<NetBuildShape, int> onPlatformCounts = new Dictionary<NetBuildShape, int>();
            foreach (var plat in platforms)
            {
                if (plat != null && plat.CurrentItem != null && !plat.CurrentItem.IsCompleted)
                {
                    NetBuildShape s = plat.CurrentItem.Shape;
                    if (!onPlatformCounts.ContainsKey(s))
                        onPlatformCounts[s] = 0;
                    onPlatformCounts[s]++;
                }
            }

            List<NetBuildShape> deficitShapes = new List<NetBuildShape>();
            foreach (var kvp in unfilledCounts)
            {
                int onPlat = onPlatformCounts.ContainsKey(kvp.Key) ? onPlatformCounts[kvp.Key] : 0;
                if (kvp.Value > onPlat)
                {
                    int deficit = kvp.Value - onPlat;
                    for (int w = 0; w < deficit; w++)
                    {
                        deficitShapes.Add(kvp.Key);
                    }
                }
            }

            if (deficitShapes.Count > 0)
            {
                return deficitShapes[UnityEngine.Random.Range(0, deficitShapes.Count)];
            }

            List<NetBuildShape> anyUnfilled = new List<NetBuildShape>(unfilledCounts.Keys);
            return anyUnfilled[UnityEngine.Random.Range(0, anyUnfilled.Count)];
        }

        public GameObject GetPrefabForShape(NetBuildShape shape)
        {
            if (_prefabMap == null) BuildPrefabMap();
            if (_prefabMap != null && _prefabMap.TryGetValue(shape, out GameObject prefab))
            {
                return prefab;
            }
            return netBalokPrefab;
        }

        private StructureBuilder GetStructureBuilder(int phase)
        {
            switch (phase)
            {
                case 0: return stairsBuilderPhase1;
                case 1: return bridgeBuilderPhase2;
                case 2: return castleBuilderPhase3;
                default: return stairsBuilderPhase1;
            }
        }

        private List<NetBuildPlatform> GetPlatforms(int phase)
        {
            switch (phase)
            {
                case 0: return platformsPhase1;
                case 1: return platformsPhase2;
                case 2: return platformsPhase3;
                default: return platformsPhase1;
            }
        }

        private void HandleActiveStructureCompleted()
        {
            Debug.Log($"<color=green>[NetBuildPhaseController]</color> Struktur Fase {currentPhaseIndex + 1} SELESAI!");

            if (checklistHUD != null)
            {
                checklistHUD.RefreshHUD();
            }

            var activeBuilder = GetStructureBuilder(currentPhaseIndex);
            bool isCastlePhase = currentPhaseIndex == 2 || (castleBuilderPhase3 != null && castleBuilderPhase3.IsCompleted);

            if (activeBuilder != null && activeBuilder.MagicTransform != null)
            {
                activeBuilder.MagicTransform.TriggerTransform(activeBuilder, () =>
                {
                    if (isCastlePhase)
                        ActivateCastleDoorPortal();
                });
            }
            else if (isCastlePhase)
            {
                ActivateCastleDoorPortal();
            }

            StartCoroutine(PhaseCompletedSequenceRoutine());
        }

        private void ActivateCastleDoorPortal()
        {
            if (castleBuilderPhase3 != null)
            {
                var drawbridge = castleBuilderPhase3.GetComponentInChildren<CitadelDrawbridgeController>(true);
                if (drawbridge != null)
                {
                    drawbridge.OpenDrawbridges();
                }
            }

            // Mode ekspansi 4.960m: buka gerbang belakang istana menuju Adv 3 (potongan kertas & portal berada di Altar Puncak)
            if (castleExitGateToAdv3 != null)
            {
                castleExitGateToAdv3.SetActive(false);
                Debug.Log("<color=green>[NetBuildPhaseController]</color> Pintu Jembatan Istana & jalur menuju Adv 3 TELAH TERBUKA!");
                return;
            }

            // Mode loop Potongan Kertas -> Portal Aktif: jangan aktifkan portal sebelum potongan kertas diambil!
            if (paperFragmentReward != null)
            {
                if (PolyAndOlly.Core.SaveService.HasCollectedPaperFragment(paperFragmentReward.FragmentId))
                {
                    if (portalGateToChapter4 != null) portalGateToChapter4.ActivatePortalImmediate();
                }
                else
                {
                    if (portalGateToChapter4 != null) portalGateToChapter4.SetDormantImmediate();
                    paperFragmentReward.RevealFragment();
                    Debug.Log("<color=green>[NetBuildPhaseController]</color> Istana selesai! Potongan kertas muncul — ambil [X]/[E] untuk mengaktifkan portal Ch. 4!");
                }
                return;
            }

            if (portalGateToChapter4 != null)
            {
                portalGateToChapter4.ActivatePortal();
                return;
            }

            // Fallback perilaku lama jika referensi baru belum di-assign
            if (portalToChapter4 == null)
            {
                portalToChapter4 = GameObject.Find("Portal_To_SC_Chapter4-Revisi");
            }

            if (portalToChapter4 != null && !portalToChapter4.activeSelf)
            {
                portalToChapter4.SetActive(true);
                StartCoroutine(AnimatePortalDoorPopupRoutine(portalToChapter4.transform));
                Debug.Log("<color=green>[NetBuildPhaseController]</color> Pintu Portal ke Chapter 4 Revisi TELAH MUNCUL di depan istana!");
            }
        }

        private IEnumerator AnimatePortalDoorPopupRoutine(Transform portalTr)
        {
            if (portalTr == null) yield break;

            Vector3 targetScale = Vector3.one;
            portalTr.localScale = new Vector3(1f, 0.01f, 1f);

            float duration = 0.35f;
            float elapsed = 0f;
            while (elapsed < duration && portalTr != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                portalTr.localScale = Vector3.LerpUnclamped(new Vector3(0.2f, 0.01f, 0.2f), targetScale, eased);
                yield return null;
            }

            if (portalTr != null)
            {
                portalTr.localScale = targetScale;
            }
        }

        private IEnumerator PhaseCompletedSequenceRoutine()
        {
            yield return new WaitForSeconds(0.5f);

            if (currentPhaseIndex == 0)
            {
                // Tangga selesai -> pemain bisa menaiki tangga menuju pulau Fase 2
                Debug.Log("<color=green>[NetBuildPhaseController]</color> Tangga siap dinaiki menuju Fase 2!");
            }
            else if (currentPhaseIndex == 1)
            {
                // Jembatan selesai -> pemain bisa menyeberangi jembatan menuju Fase 3
                Debug.Log("<color=green>[NetBuildPhaseController]</color> Jembatan siap dilewati menuju Fase 3!");
            }
            else if (currentPhaseIndex == 2)
            {
                if (castleBuilderPhase3 == null || castleBuilderPhase3.MagicTransform == null)
                    ActivateCastleDoorPortal();
            }
        }

        public void AdvanceToNextPhase()
        {
            if (currentPhaseIndex < phaseConfigs.Count - 1)
            {
                StartPhase(currentPhaseIndex + 1);
            }
        }

        /// <summary>
        /// Developer Cheat: Menyelesaikan struktur fase saat ini secara instan untuk pengujian.
        /// </summary>
        public void DevCompleteCurrentPhase()
        {
            StructureBuilder b = GetStructureBuilder(currentPhaseIndex);
            if (b == null) return;

            foreach (var slot in b.Slots)
            {
                if (!slot.isFilled)
                {
                    GameObject solid = null;
                    GameObject netPrefab = GetPrefabForShape(slot.requiredShape);
                    if (netPrefab != null)
                    {
                        GeometricNet gNet = netPrefab.GetComponent<GeometricNet>();
                        if (gNet != null && gNet.Solid3DVisual != null)
                        {
                            solid = Instantiate(gNet.Solid3DVisual);
                            solid.SetActive(true);
                        }
                    }

                    if (solid == null)
                    {
                        solid = GameObject.CreatePrimitive(slot.requiredShape == NetBuildShape.Tabung ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                    }
                    b.PlaceSolidInSlot(slot, solid);
                }
            }

            if (checklistHUD != null) checklistHUD.RefreshHUD();
        }
    }
}
