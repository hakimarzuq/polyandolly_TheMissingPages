using System;
using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;
using PolyAndOlly.Player;
using PolyAndOlly.Core;

namespace Chapter1.GlassBridge
{
    /// <summary>
    /// Master Manager untuk Glass Bridge Squid Game Challenge di Chapter 1 Revisi.
    /// Mengelola 2 jembatan berdampingan (Poly & Olly) dan 4 fase tantangan (Total 32 Langkah).
    /// Mengatur giliran melompat bergantian: Poly -> Olly -> Poly -> Olly.
    /// Mendukung 17 model 3D FBX Bangun Datar dan tampilan teks petunjuk langsung di ubin pasangan.
    /// </summary>
    public class GlassBridgeManager : MonoBehaviour
    {
        public static GlassBridgeManager Instance { get; private set; }

        public const int StepsPerPhase = 8;
        public const int TotalPhases = 4;
        public const int TotalSteps = StepsPerPhase * TotalPhases; // 32

        [Serializable]
        public struct ShapePrefabEntry
        {
            public Geometry2DShapeType shapeType;
            public GameObject prefab;
        }

        [Header("Phase Configuration")]
        [SerializeField] private int currentPhaseIndex = 0; // 0..3 (Fase 1..4)
        [SerializeField] private int currentGlobalStep = 0; // 0..31
        [SerializeField] private int currentJumperBridgeId = 0; // 0 = Poly, 1 = Olly

        [Header("Bridge References")]
        [SerializeField] private List<GlassBridgeTile> bridgeATiles = new List<GlassBridgeTile>(); // Poly's bridge
        [SerializeField] private List<GlassBridgeTile> bridgeBTiles = new List<GlassBridgeTile>(); // Olly's bridge
        [SerializeField] private BridgeHintDisplay hintDisplayA; // Hint opsional di jembatan Poly
        [SerializeField] private BridgeHintDisplay hintDisplayB; // Hint opsional di jembatan Olly

        [Header("3D Shape Prefabs (17 Bangun Datar)")]
        [SerializeField] private List<ShapePrefabEntry> shapePrefabs = new List<ShapePrefabEntry>();

        [Header("Safe Island Checkpoints")]
        [SerializeField] private SimpleCheckpoint checkpointChapterIntro;
        [SerializeField] private SimpleCheckpoint checkpointStart;
        [SerializeField] private SimpleCheckpoint checkpointPhase1;
        [SerializeField] private SimpleCheckpoint checkpointPhase2;
        [SerializeField] private SimpleCheckpoint checkpointPhase3;
        [SerializeField] private SimpleCheckpoint checkpointAfterPhase4;
        [SerializeField] private SimpleCheckpoint checkpointFinish;

        [Header("Portal to Chapter 2 Revisi")]
        [SerializeField] private GameObject victoryPortal;

        [Header("Hint Platform Crumble Timer (Batas Waktu Diam di Ubin Jawaban)")]
        [Tooltip("Waktu maksimal (detik) pemain boleh diam di ubin hint Fase 1 sebelum hancur")]
        [SerializeField] private float phase1HintDuration = 2.0f;
        [Tooltip("Waktu maksimal (detik) pemain boleh diam di ubin hint Fase 2 sebelum hancur")]
        [SerializeField] private float phase2HintDuration = 2.0f;
        [Tooltip("Waktu maksimal (detik) pemain boleh diam di ubin hint Fase 3 sebelum hancur")]
        [SerializeField] private float phase3HintDuration = 3.0f;
        [Tooltip("Waktu maksimal (detik) pemain boleh diam di ubin hint Fase 4 sebelum hancur")]
        [SerializeField] private float phase4HintDuration = 4.0f;

        public float Phase1HintDuration { get => phase1HintDuration; set => phase1HintDuration = value; }
        public float Phase2HintDuration { get => phase2HintDuration; set => phase2HintDuration = value; }
        public float Phase3HintDuration { get => phase3HintDuration; set => phase3HintDuration = value; }
        public float Phase4HintDuration { get => phase4HintDuration; set => phase4HintDuration = value; }

        // INI REVISI DARI DOSEN, JANGAN DIUBAH!
        // Palet 5 Warna Pilihan Pengguna bebas ungu & pink (#8ecae6, #219ebc, #023047, #ffb703, #fb8500)
        public static readonly Color[] GlassPaletteColors = new Color[]
        {
            new Color(0.557f, 0.792f, 0.902f, 1f), // 0: Sky Blue (#8ecae6)
            new Color(0.129f, 0.620f, 0.737f, 1f), // 1: Teal Blue (#219ebc)
            new Color(0.008f, 0.188f, 0.278f, 1f), // 2: Deep Navy (#023047)
            new Color(1.000f, 0.718f, 0.012f, 1f), // 3: Amber Gold (#ffb703)
            new Color(0.984f, 0.522f, 0.000f, 1f)  // 4: Ut Orange (#fb8500)
        };

        // Runtime Puzzle State per Step (Target shape & correct lane)
        public struct StepPuzzleData
        {
            public int jumperBridgeId;
            public Geometry2DShapeType targetShape;
            public int correctLane; // 0, 1, 2
            public Geometry2DShapeType[] laneShapes;
        }

        private readonly StepPuzzleData[] _puzzleSteps = new StepPuzzleData[TotalSteps];
        private bool _isPhaseTransitioning = false;

        public int CurrentPhaseIndex => currentPhaseIndex;
        public int CurrentGlobalStep => currentGlobalStep;
        public int CurrentJumperBridgeId => currentJumperBridgeId;
        public bool IsFinished => currentGlobalStep >= TotalSteps;

        public event Action<int, int> OnStepCompleted; // (globalStep, jumperBridgeId)
        public event Action<int> OnPhaseCompleted;     // (phaseIndex)
        public event Action<int> OnPhaseReset;         // (phaseIndex)

        private void Awake()
        {
            if (Instance == null) Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            PlayerRespawnSystem.OnActiveCheckpointChanged += HandleActiveCheckpointChanged;
        }

        private void OnDisable()
        {
            PlayerRespawnSystem.OnActiveCheckpointChanged -= HandleActiveCheckpointChanged;
        }

        private void HandleActiveCheckpointChanged(SimpleCheckpoint cp)
        {
            if (cp == null || cp.IsAdventureZoneCheckpoint) return;
            int cpIndex = cp.CheckpointIndex;

            if (cp == checkpointFinish || cpIndex >= TotalPhases)
            {
                currentGlobalStep = TotalSteps;
                if (victoryPortal != null)
                {
                    victoryPortal.SetActive(true);
                }
                UpdateActiveStepState();
                Debug.Log($"<color=green>[GlassBridgeManager]</color> Checkpoint Finish '{cp.gameObject.name}' aktif! Victory Portal menuju Chapter 2 AKTIF!");
            }
            else if (cpIndex >= 0 && cpIndex < TotalPhases)
            {
                if (currentPhaseIndex != cpIndex)
                {
                    currentPhaseIndex = cpIndex;
                    currentGlobalStep = currentPhaseIndex * StepsPerPhase;
                    GeneratePhasePuzzle(currentPhaseIndex);
                    UpdateActiveStepState();
                    SaveService.SaveCheckpoint(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, currentPhaseIndex);
                    Debug.Log($"<color=cyan>[GlassBridgeManager]</color> Checkpoint {cp.gameObject.name} (Fase {cpIndex + 1}) aktif. Sinkronisasi currentPhaseIndex = {currentPhaseIndex}.");
                }
            }
        }

        private void Start()
        {
            if (victoryPortal == null)
            {
                var vp = GameObject.Find("VictoryPortal_To_Chapter2") ?? GameObject.Find("VictoryPortal");
                if (vp != null)
                {
                    victoryPortal = vp;
                }
                else
                {
                    var plat4 = GameObject.Find("Platform_4_Finish");
                    if (plat4 != null)
                    {
                        var t = plat4.transform.Find("VictoryPortal_To_Chapter2") ?? plat4.transform.Find("VictoryPortal");
                        if (t != null) victoryPortal = t.gameObject;
                    }

                    if (victoryPortal == null)
                    {
                        foreach (var stt in Resources.FindObjectsOfTypeAll<SceneTransitionTrigger>())
                        {
                            if (stt.gameObject.scene == gameObject.scene && (stt.name.Contains("Victory") || stt.name.Contains("Portal")))
                            {
                                victoryPortal = stt.gameObject;
                                break;
                            }
                        }
                    }
                }
            }

            if (checkpointFinish == null)
            {
                var cpFinObj = GameObject.Find("Checkpoint_4") ?? GameObject.Find("Checkpoint_Finish");
                if (cpFinObj != null)
                {
                    checkpointFinish = cpFinObj.GetComponent<SimpleCheckpoint>();
                }
                else
                {
                    var plat4 = GameObject.Find("Platform_4_Finish");
                    if (plat4 != null)
                    {
                        var cpFin = plat4.GetComponentInChildren<SimpleCheckpoint>(true);
                        if (cpFin != null) checkpointFinish = cpFin;
                    }
                }
            }

            if (checkpointFinish != null)
            {
                checkpointFinish.OnCheckpointActivated.AddListener(() =>
                {
                    if (victoryPortal != null)
                    {
                        victoryPortal.SetActive(true);
                        var gate = victoryPortal.GetComponent<PolyAndOlly.ChapterFlow.ChapterPortalGate>();
                        bool hasPaperFragment = FindFirstObjectByType<PolyAndOlly.ChapterFlow.ChapterPaperFragmentPickup>(FindObjectsInactive.Include) != null;
                        if (gate != null && !hasPaperFragment) gate.ActivatePortal();
                    }
                });
            }

            InitializeAllPhases();
            LoadProgressionOrStart();

            if (IsFinished || currentPhaseIndex >= TotalPhases)
            {
                if (victoryPortal != null)
                {
                    victoryPortal.SetActive(true);
                    var gate = victoryPortal.GetComponent<PolyAndOlly.ChapterFlow.ChapterPortalGate>();
                    bool hasPaperFragment = FindFirstObjectByType<PolyAndOlly.ChapterFlow.ChapterPaperFragmentPickup>(FindObjectsInactive.Include) != null;
                    if (gate != null && !hasPaperFragment) gate.ActivatePortal();
                }
            }
        }

        public void RegisterTiles(IEnumerable<GlassBridgeTile> tilesA, IEnumerable<GlassBridgeTile> tilesB)
        {
            bridgeATiles.Clear();
            bridgeBTiles.Clear();
            bridgeATiles.AddRange(tilesA);
            bridgeBTiles.AddRange(tilesB);
        }

        public void SetHintDisplays(BridgeHintDisplay displayA, BridgeHintDisplay displayB)
        {
            hintDisplayA = displayA;
            hintDisplayB = displayB;
        }

        public void SetCheckpoints(SimpleCheckpoint cpStart, SimpleCheckpoint cp1, SimpleCheckpoint cp2, SimpleCheckpoint cp3, SimpleCheckpoint cpFinish)
        {
            checkpointStart = cpStart;
            checkpointPhase1 = cp1;
            checkpointPhase2 = cp2;
            checkpointPhase3 = cp3;
            checkpointFinish = cpFinish;
        }

        public void SetAdventureCheckpoints(SimpleCheckpoint cpIntro, SimpleCheckpoint cpAfterPhase4)
        {
            checkpointChapterIntro = cpIntro;
            checkpointAfterPhase4 = cpAfterPhase4;
        }

        public void SetVictoryPortal(GameObject portal)
        {
            victoryPortal = portal;
            if (victoryPortal != null) victoryPortal.SetActive(false);
        }

        public GameObject GetShapePrefab(Geometry2DShapeType shapeType)
        {
            if (shapePrefabs != null)
            {
                for (int i = 0; i < shapePrefabs.Count; i++)
                {
                    if (shapePrefabs[i].shapeType == shapeType)
                    {
                        return shapePrefabs[i].prefab;
                    }
                }
            }

#if UNITY_EDITOR
            string fbxName = GetFbxNameForShape(shapeType);
            if (!string.IsNullOrEmpty(fbxName))
            {
                return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Assets/Prefabs/BangunDatar/{fbxName}.fbx");
            }
#endif
            return null;
        }

        public static string GetFbxNameForShape(Geometry2DShapeType shapeType)
        {
            switch (shapeType)
            {
                case Geometry2DShapeType.Circle: return "Lingkaran";
                case Geometry2DShapeType.Ellipse: return "Elips";
                case Geometry2DShapeType.Oval: return "Oval";
                case Geometry2DShapeType.Annulus: return "Cincin";
                case Geometry2DShapeType.Pentagon: return "SegiLima";
                case Geometry2DShapeType.EquilateralTriangle: return "SegitigaSamaSisi";
                case Geometry2DShapeType.IsoscelesTriangle: return "SegitigaSamaKaki";
                case Geometry2DShapeType.ScaleneTriangle: return "SegitigaSembarang";
                case Geometry2DShapeType.RightTriangle: return "SegitigaSikuSiku";
                case Geometry2DShapeType.AcuteTriangle: return "SegitigaLancip";
                case Geometry2DShapeType.ObtuseTriangle: return "SegitigaTumpul";
                case Geometry2DShapeType.Square: return "Persegi";
                case Geometry2DShapeType.Rectangle: return "PersegiPanjang";
                case Geometry2DShapeType.Rhombus: return "BelahKetupat";
                case Geometry2DShapeType.Parallelogram: return "JajarGenjang";
                case Geometry2DShapeType.Trapezoid: return "Trapesium";
                case Geometry2DShapeType.Kite: return "LayangLayang";
                default: return "Persegi";
            }
        }

        public void RegisterShapePrefabs(Dictionary<Geometry2DShapeType, GameObject> dict)
        {
            shapePrefabs.Clear();
            if (dict != null)
            {
                foreach (var kvp in dict)
                {
                    shapePrefabs.Add(new ShapePrefabEntry { shapeType = kvp.Key, prefab = kvp.Value });
                }
            }
        }

        /// <summary>
        /// Inisialisasi susunan 32 langkah untuk keempat fase.
        /// </summary>
        public void InitializeAllPhases()
        {
            for (int phase = 0; phase < TotalPhases; phase++)
            {
                GeneratePhasePuzzle(phase);
            }
        }

        public static int GetStepsPerTurnForPhase(int phase)
        {
            switch (phase)
            {
                case 0: return 1; // Fase 1: 1 bentuk, lompat 1x
                case 1: return 2; // Fase 2: 2 bentuk, lompat 2x (contoh: "Persegi, Belah Ketupat")
                case 2: return 3; // Fase 3: 3 bentuk, lompat 3x
                case 3:
                default: return 4; // Fase 4: 4 bentuk, lompat 4x
            }
        }

        public float GetHintStandDuration(int phase)
        {
            switch (phase)
            {
                case 0: return Mathf.Max(0.5f, phase1HintDuration);
                case 1: return Mathf.Max(0.5f, phase2HintDuration);
                case 2: return Mathf.Max(0.5f, phase3HintDuration);
                case 3:
                default: return Mathf.Max(0.5f, phase4HintDuration);
            }
        }

        public static float GetHintStandDurationForPhase(int phase)
        {
            switch (phase)
            {
                case 0: return 2.0f; // Fase 1: 2 detik
                case 1: return 2.0f; // Fase 2: 2 detik
                case 2: return 3.0f; // Fase 3: 3 detik
                case 3:
                default: return 4.0f; // Fase 4: 4 detik
            }
        }

        public static int GetJumperForPhaseAndStep(int phase, int localStep)
        {
            int k = GetStepsPerTurnForPhase(phase);
            int turn = localStep / k;
            return (turn % 2 == 0) ? 0 : 1; // Genap = Poly (0), Ganjil = Olly (1)
        }

        /// <summary>
        /// INI REVISI DARI DOSEN, JANGAN DIUBAH!
        /// Mengacak ulang dan menyiapkan susunan ubin & hint untuk fase tertentu.
        /// Terjamin 100% selalu ada 1 ubin benar dan 2 pengecoh berbeda,
        /// serta bangun datar antar-giliran Player A -> Player B maupun berurutan TIDAK PERNAH SAMA.
        /// </summary>
        public void GeneratePhasePuzzle(int phase)
        {
            ShapeFamily2D family;
            switch (phase)
            {
                case 0:
                    family = ShapeFamily2D.CircleAndCurves;
                    break;
                case 1:
                    family = ShapeFamily2D.Triangle;
                    break;
                case 2:
                    family = ShapeFamily2D.Quadrilateral;
                    break;
                case 3:
                default:
                    family = ShapeFamily2D.Mix;
                    break;
            }

            List<Geometry2DShapeType> pool = Geometry2DDatabase.GetShapesByFamily(family);
            if (phase == 3)
            {
                pool = BuildUniqueColorMixPool(pool);
            }
            int startStep = phase * StepsPerPhase;
            int endStep = startStep + StepsPerPhase;
            int k = GetStepsPerTurnForPhase(phase);

            // Simpan pertanyaan (target shape) dan jawaban (correct lane) semua 8 langkah sebelumnya pada fase ini
            Geometry2DShapeType[] prevTargets = new Geometry2DShapeType[StepsPerPhase];
            int[] prevLanes = new int[StepsPerPhase];
            for (int i = 0; i < StepsPerPhase; i++)
            {
                prevTargets[i] = _puzzleSteps[startStep + i].targetShape;
                prevLanes[i] = _puzzleSteps[startStep + i].correctLane;
            }

            Geometry2DShapeType lastTargetShape = (startStep > 0) ? _puzzleSteps[startStep - 1].targetShape : Geometry2DShapeType.Square;
            HashSet<Geometry2DShapeType> prevTurnShapes = new HashSet<Geometry2DShapeType>();
            HashSet<Geometry2DShapeType> currentTurnShapes = new HashSet<Geometry2DShapeType>();

            for (int s = startStep; s < endStep; s++)
            {
                int localIdx = s - startStep;
                if (localIdx > 0 && localIdx % k == 0)
                {
                    prevTurnShapes = new HashSet<Geometry2DShapeType>(currentTurnShapes);
                    currentTurnShapes.Clear();
                }

                // Giliran pelompat sesuai fase: Fase 1 = 1x, Fase 2 = 2x, Fase 3 = 3x, Fase 4 = 4x
                int jumper = GetJumperForPhaseAndStep(phase, localIdx);

                // Filter kandidat deterministik agar bentuk Player A -> Player B & dalam satu giliran tidak pernah berulang
                List<Geometry2DShapeType> candidates = FilterShapeCandidates(
                    pool, lastTargetShape, prevTurnShapes, currentTurnShapes, prevTargets[localIdx], localIdx, true);
                if (candidates.Count == 0)
                {
                    candidates = FilterShapeCandidates(
                        pool, lastTargetShape, prevTurnShapes, currentTurnShapes, prevTargets[localIdx], localIdx, false);
                }

                Geometry2DShapeType target = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                lastTargetShape = target;
                currentTurnShapes.Add(target);

                // Pilih 2 distractor berbeda dari keluarga yang sama (atau fallback mix jika keluarga < 3 bentuk)
                List<Geometry2DShapeType> distractors = new List<Geometry2DShapeType>(pool);
                distractors.Remove(target);
                if (distractors.Count < 2)
                {
                    distractors = Geometry2DDatabase.GetShapesByFamily(ShapeFamily2D.Mix);
                    distractors.Remove(target);
                }

                Geometry2DShapeType d1 = distractors[UnityEngine.Random.Range(0, distractors.Count)];
                distractors.Remove(d1);
                Geometry2DShapeType d2 = distractors[UnityEngine.Random.Range(0, distractors.Count)];

                // Pilih jalur benar (0, 1, 2)
                int correctLane = UnityEngine.Random.Range(0, 3);
                if (target == prevTargets[localIdx] && correctLane == prevLanes[localIdx])
                {
                    correctLane = (prevLanes[localIdx] + UnityEngine.Random.Range(1, 3)) % 3;
                }

                // Jaminan 100%: jalur correctLane PASTI diisi target shape
                Geometry2DShapeType[] lanes = new Geometry2DShapeType[3];

                int dIndex = 0;
                for (int l = 0; l < 3; l++)
                {
                    if (l == correctLane)
                    {
                        lanes[l] = target;
                    }
                    else
                    {
                        lanes[l] = (dIndex++ == 0) ? d1 : d2;
                    }
                }

                _puzzleSteps[s] = new StepPuzzleData
                {
                    jumperBridgeId = jumper,
                    targetShape = target,
                    correctLane = correctLane,
                    laneShapes = lanes
                };
            }

            ApplyTilesForPhase(phase);
        }

        // INI REVISI DARI DOSEN, JANGAN DIUBAH!
        // Pada Fase 4 (Mix), pilih tepat 1 bangun datar per warna (5 bentuk berbeda dari Fase 1, 2, & 3)
        // agar seluruh bentuk campuran dalam Fase 4 tidak ada yang memiliki warna sama.
        private static List<Geometry2DShapeType> BuildUniqueColorMixPool(List<Geometry2DShapeType> mixPool)
        {
            var byColor = new Dictionary<string, List<Geometry2DShapeType>>();
            for (int i = 0; i < mixPool.Count; i++)
            {
                string matKey = ShapeTileVisual.GetMaterialNameForShape(mixPool[i]);
                if (!byColor.TryGetValue(matKey, out var list))
                {
                    list = new List<Geometry2DShapeType>();
                    byColor[matKey] = list;
                }
                list.Add(mixPool[i]);
            }

            List<Geometry2DShapeType> selected = new List<Geometry2DShapeType>();
            for (int attempt = 0; attempt < 40; attempt++)
            {
                selected.Clear();
                bool hasCircle = false, hasTri = false, hasQuad = false;

                foreach (var kv in byColor)
                {
                    var group = kv.Value;
                    var pick = group[UnityEngine.Random.Range(0, group.Count)];
                    selected.Add(pick);

                    var fam = Geometry2DDatabase.GetData(pick).family;
                    if (fam == ShapeFamily2D.CircleAndCurves) hasCircle = true;
                    else if (fam == ShapeFamily2D.Triangle) hasTri = true;
                    else if (fam == ShapeFamily2D.Quadrilateral) hasQuad = true;
                }

                if (hasCircle && hasTri && hasQuad) return selected;
            }

            return selected.Count >= 3 ? selected : mixPool;
        }

        private static List<Geometry2DShapeType> FilterShapeCandidates(
            List<Geometry2DShapeType> pool,
            Geometry2DShapeType lastTargetShape,
            HashSet<Geometry2DShapeType> prevTurnShapes,
            HashSet<Geometry2DShapeType> currentTurnShapes,
            Geometry2DShapeType prevStepTarget,
            int localIdx,
            bool avoidPrevTurn)
        {
            List<Geometry2DShapeType> strict = new List<Geometry2DShapeType>();
            List<Geometry2DShapeType> relaxedPrevStep = new List<Geometry2DShapeType>();
            bool enforceNotLast = localIdx > 0 || pool.Count > 1;

            for (int i = 0; i < pool.Count; i++)
            {
                Geometry2DShapeType candidate = pool[i];
                if (enforceNotLast && candidate == lastTargetShape) continue;
                if (currentTurnShapes.Contains(candidate)) continue;
                if (avoidPrevTurn && prevTurnShapes.Contains(candidate)) continue;

                relaxedPrevStep.Add(candidate);
                if (candidate != prevStepTarget) strict.Add(candidate);
            }

            return strict.Count > 0 ? strict : relaxedPrevStep;
        }

        private void ApplyTilesForPhase(int phase)
        {
            int startStep = phase * StepsPerPhase;
            int endStep = startStep + StepsPerPhase;
            int k = GetStepsPerTurnForPhase(phase);
            float standDuration = GetHintStandDuration(phase);

            // 1. Setup ubin pada jembatan pelompat (3D shape model tiles)
            for (int s = startStep; s < endStep; s++)
            {
                var puzzle = _puzzleSteps[s];
                List<GlassBridgeTile> targetBridgeTiles = (puzzle.jumperBridgeId == 0) ? bridgeATiles : bridgeBTiles;

                for (int l = 0; l < 3; l++)
                {
                    var t = targetBridgeTiles.Find(x => x.StepIndex == s && x.LaneIndex == l);
                    if (t != null)
                    {
                        bool isCorrect = (l == puzzle.correctLane);
                        GameObject prefab = GetShapePrefab(puzzle.laneShapes[l]);
                        t.SetupAsShapeTile(puzzle.jumperBridgeId, s, l, puzzle.laneShapes[l], isCorrect, prefab, this);
                    }
                }
            }

            // 2. Setup ubin pada jembatan partner (Hint tiles & clear tiles) per kelompok giliran
            for (int turnStart = startStep; turnStart < endStep; turnStart += k)
            {
                int turnStepsCount = Mathf.Min(k, endStep - turnStart);
                int turnJumper = _puzzleSteps[turnStart].jumperBridgeId;
                int partnerBridgeId = 1 - turnJumper;
                List<GlassBridgeTile> partnerBridgeTiles = (partnerBridgeId == 0) ? bridgeATiles : bridgeBTiles;

                for (int i = 0; i < turnStepsCount; i++)
                {
                    int s = turnStart + i;
                    var shape = _puzzleSteps[s].targetShape;
                    var targetData = Geometry2DDatabase.GetData(shape);
                    string singleHintText = targetData != null ? targetData.displayName : shape.ToString();

                    // INI REVISI DARI DOSEN, JANGAN DIUBAH!
                    // Warna tulisan hint SELALU mengikuti warna palet bangun datarnya (non-ungu & non-pink).
                    Color hintColor = ShapeTileVisual.GetShapePaletteColor(shape);

                    for (int l = 0; l < 3; l++)
                    {
                        var otherT = partnerBridgeTiles.Find(x => x.StepIndex == s && x.LaneIndex == l);
                        if (otherT != null)
                        {
                            // Setiap langkah (s) pada giliran memiliki 1 nama geometri pada ubin tengah (lane 1)
                            if (l == 1)
                            {
                                otherT.SetupAsHintTile(partnerBridgeId, s, l, singleHintText, hintColor, standDuration, this);
                            }
                            else
                            {
                                // Ubin samping kiri/kanan (lane 0 & 2) adalah clear tile (aman dipijak)
                                otherT.SetupAsClearTile(partnerBridgeId, s, l, this);
                            }
                        }
                    }
                }
            }
        }

        public void LoadProgressionOrStart()
        {
            int targetCheckpoint = 0;
            if (SaveService.HasSave())
            {
                var save = SaveService.Load();
                if (save != null && save.chapterScene == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
                {
                    targetCheckpoint = save.checkpointIndex;
                }
            }

            SetCurrentPhase(targetCheckpoint);

            SimpleCheckpoint targetCp = (targetCheckpoint == 0 && checkpointChapterIntro != null)
                ? checkpointChapterIntro
                : GetCheckpointForPhase(targetCheckpoint);

            if (targetCp != null)
            {
                if (targetCp == checkpointChapterIntro)
                {
                    PlayerRespawnSystem.SetActiveCheckpoint(checkpointChapterIntro);
                }
                var poly = FindAnyObjectByType<PolyController>();
                var olly = FindAnyObjectByType<OllyController>();
                if (poly != null) PlayerRespawnSystem.TeleportCharacter(poly.gameObject, targetCp.GetSpawnPosition(1), targetCp.GetSpawnRotation(1));
                if (olly != null) PlayerRespawnSystem.TeleportCharacter(olly.gameObject, targetCp.GetSpawnPosition(2), targetCp.GetSpawnRotation(2));
            }
        }

        public void SetCurrentPhase(int phaseIndex)
        {
            currentPhaseIndex = Mathf.Clamp(phaseIndex, 0, TotalPhases - 1);
            currentGlobalStep = currentPhaseIndex * StepsPerPhase;
            _isPhaseTransitioning = false;

            GeneratePhasePuzzle(currentPhaseIndex);
            UpdateActiveStepState();

            // Set SimpleCheckpoint aktif
            SimpleCheckpoint targetCp = GetCheckpointForPhase(currentPhaseIndex);
            if (targetCp != null)
            {
                PlayerRespawnSystem.SetActiveCheckpoint(targetCp);
            }

            if (victoryPortal != null)
            {
                victoryPortal.SetActive(currentPhaseIndex >= TotalPhases - 1 && IsFinished);
            }

            Debug.Log($"<color=cyan>[GlassBridgeManager]</color> Memulai Fase {currentPhaseIndex + 1} pada Langkah {currentGlobalStep + 1} (Checkpoint: {targetCp?.gameObject.name ?? "None"}).");
        }

        private SimpleCheckpoint GetCheckpointForPhase(int phase)
        {
            switch (phase)
            {
                case 0: return checkpointStart;
                case 1: return checkpointPhase1;
                case 2: return checkpointPhase2;
                case 3: return checkpointPhase3;
                default: return checkpointFinish;
            }
        }

        private void UpdateActiveStepState()
        {
            if (IsFinished)
            {
                if (hintDisplayA != null) hintDisplayA.ClearHint();
                if (hintDisplayB != null) hintDisplayB.ClearHint();
                if (victoryPortal != null) victoryPortal.SetActive(true);
                return;
            }

            var puzzle = _puzzleSteps[currentGlobalStep];
            currentJumperBridgeId = puzzle.jumperBridgeId;

            // Jika jumper = Poly (0), maka hint ditampilkan di partner Olly
            if (currentJumperBridgeId == 0)
            {
                if (hintDisplayB != null) hintDisplayB.SetTargetHint(currentGlobalStep, puzzle.targetShape, "Poly", true);
                if (hintDisplayA != null) hintDisplayA.SetTargetHint(currentGlobalStep, puzzle.targetShape, "Poly", false);
            }
            else
            {
                if (hintDisplayA != null) hintDisplayA.SetTargetHint(currentGlobalStep, puzzle.targetShape, "Olly", true);
                if (hintDisplayB != null) hintDisplayB.SetTargetHint(currentGlobalStep, puzzle.targetShape, "Olly", false);
            }
        }

        /// <summary>
        /// Handler saat pemain menginjak ubin kaca tertentu.
        /// Ubin jawaban (IsHintTile) akan hancur jika pemain berdiri diam melebihi batas waktu fase.
        /// Ubin salah (!tile.IsCorrect) pada bagian pertanyaan/pilihan 3D selalu langsung hancur dalam kondisi apapun.
        /// </summary>
        public void OnPlayerStepTile(GlassBridgeTile tile, BasePlayerController player)
        {
            if (_isPhaseTransitioning || IsFinished) return;
            if (tile == null || tile.IsShattered) return;

            // 1. BAGIAN JAWABAN / PETUNJUK (Lane 0, 1, 2 di jembatan pasangan):
            if (tile.IsAnswerHintRow)
            {
                if (!tile.IsHintTile)
                {
                    tile.ConfirmSafe();
                }
                return;
            }

            // 2. BAGIAN PERTANYAAN / BENTUK 3D (Jembatan Pelompat):
            // Ubin salah (!tile.IsCorrect) dalam kondisi apapun SELALU LANGSUNG HANCUR!
            // Baik diinjak sebelum giliran, saat giliran, setelah ubin benar di sampingnya dilewati, dsb.
            if (!tile.IsCorrect)
            {
                TriggerWrongTileShatter(tile, player);
                return;
            }

            // Anti-skip guard: mencegah pemain melompati 2 baris sekaligus (mis. Sprint + Double Jump melewati baris aktif)
            if (tile.StepIndex > currentGlobalStep)
            {
                Debug.LogWarning($"<color=red>[GlassBridgeManager]</color> {player.name} mencoba melompati langkah {currentGlobalStep + 1} langsung ke langkah {tile.StepIndex + 1}! Anti-skip aktif.");
                TriggerWrongTileShatter(tile, player);
                return;
            }

            // 3. UBIN BENAR DI BAGIAN PERTANYAAN:
            tile.ConfirmSafe();

            // Jika ubin benar pada langkah aktif pelompat atau langkah berikutnya dalam fase:
            if (tile.StepIndex >= currentGlobalStep)
            {
                currentGlobalStep = tile.StepIndex;
                Debug.Log($"<color=green>[GlassBridgeManager]</color> Benar! {player.name} mendarat dengan aman di {tile.ShapeType} (Langkah {currentGlobalStep + 1}/{TotalSteps}).");

                OnStepCompleted?.Invoke(currentGlobalStep, currentJumperBridgeId);
                AdvanceStep();
            }
        }

        /// <summary>
        /// Dipanggil saat pemain berdiri diam di ubin petunjuk jawaban melebihi durasi batas waktu fase.
        /// Ubin jawaban hancur dan pemain jatuh ke jurang.
        /// </summary>
        public void OnHintTileTimerExpired(GlassBridgeTile tile, BasePlayerController player)
        {
            if (_isPhaseTransitioning || IsFinished) return;
            if (tile == null || tile.IsShattered) return;

            Debug.LogWarning($"<color=red>[GlassBridgeManager]</color> Waktu habis ({tile.MaxHintStandDuration}s)! {player?.name ?? "Player"} berdiri di ubin jawaban {tile.name} melebihi batas waktu! Ubin jawaban hancur!");
            tile.ShatterAndDrop(true);
            TriggerWrongTileShatter(tile, player);
        }

        private void TriggerWrongTileShatter(GlassBridgeTile tile, BasePlayerController player)
        {
            tile.ShatterAndDrop();
            Debug.LogWarning($"<color=red>[GlassBridgeManager]</color> Salah! {player.name} menginjak {tile.name} (Langkah {tile.StepIndex + 1}, Jalur {tile.LaneIndex}, Bentuk={tile.ShapeType})! Kaca pecah!");

            // Hentikan momentum gerak & lompatan pemain seketika agar langsung jatuh bebas menembus pecahan kaca
            if (player != null)
            {
                player.IsMovementLocked = true;
                if (player.RigidbodyComponent != null)
                {
                    Vector3 v = player.RigidbodyComponent.linearVelocity;
                    player.RigidbodyComponent.linearVelocity = new Vector3(0f, Mathf.Min(v.y, -2f), 0f);
                }
            }

            int deathPhase = Mathf.Clamp(tile.StepIndex / StepsPerPhase, 0, TotalPhases - 1);

            if (Application.isPlaying)
            {
                StartCoroutine(DelayedShatterAndRespawnRoutine(deathPhase, player));
            }
            else
            {
                RespawnBothPlayersAndReset(deathPhase);
            }
        }

        private System.Collections.IEnumerator DelayedShatterAndRespawnRoutine(int deathPhase, BasePlayerController player)
        {
            _isPhaseTransitioning = true;

            // Beri jeda 0.8 detik agar pemain merasakan sensasi jatuh menembus kaca yang pecah khas Squid Game
            yield return new WaitForSeconds(0.8f);

            RespawnBothPlayersAndReset(deathPhase);
            _isPhaseTransitioning = false;
        }

        /// <summary>
        /// Dipanggil saat pemain jatuh ke jurang (SafetyKillZone / WaterHazard).
        /// KEDUA pemain di-restart bersamaan ke pulau checkpoint dan soal fase tempat pemain jatuh diacak ulang.
        /// </summary>
        public void HandlePlayerAbyssFall(BasePlayerController player)
        {
            if (_isPhaseTransitioning) return;
            _isPhaseTransitioning = true;

            int deathPhase = currentPhaseIndex;
            if (PlayerRespawnSystem.ActiveCheckpoint != null)
            {
                int cpIdx = PlayerRespawnSystem.ActiveCheckpoint.CheckpointIndex;
                if (cpIdx >= 0 && cpIdx < TotalPhases)
                {
                    deathPhase = Mathf.Min(currentPhaseIndex, cpIdx);
                }
            }

            Debug.LogWarning($"<color=red>[GlassBridgeManager]</color> Pemain {player?.name ?? "Player"} jatuh ke jurang di Fase {deathPhase + 1}! KEDUA pemain restart ke checkpoint Fase {deathPhase + 1} dan soal fase {deathPhase + 1} diacak ulang.");
            RespawnBothPlayersAndReset(deathPhase);
            _isPhaseTransitioning = false;
        }

        public void RespawnBothPlayersAndReset(int targetPhase = -1)
        {
            if (targetPhase >= 0)
            {
                currentPhaseIndex = Mathf.Clamp(targetPhase, 0, TotalPhases - 1);
            }

            currentGlobalStep = currentPhaseIndex * StepsPerPhase;
            SimpleCheckpoint cp = GetCheckpointForPhase(currentPhaseIndex);
            if (cp != null)
            {
                PlayerRespawnSystem.SetActiveCheckpoint(cp);
            }

            var players = UnityEngine.Object.FindObjectsByType<BasePlayerController>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                p.IsMovementLocked = false;
                if (p.RigidbodyComponent != null)
                {
                    p.RigidbodyComponent.linearVelocity = Vector3.zero;
                }
                int pNum = (p.Type == PlayerType.Poly) ? 1 : 2;
                PlayerRespawnSystem.KillAndRespawn(p.gameObject, pNum, cp);
            }

            // Acak ulang HANYA soal dan jawaban pada fase tempat pemain mati
            ResetPhase(currentPhaseIndex);
        }

        private void AdvanceStep()
        {
            int prevJumper = currentJumperBridgeId;
            currentGlobalStep++;

            // Cek apakah menyelesaikan satu fase (8 langkah)
            if (currentGlobalStep % StepsPerPhase == 0)
            {
                int completedPhase = (currentGlobalStep / StepsPerPhase) - 1;
                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.sharedPhaseFanfare?.Play(0.92f);
                }
                OnPhaseCompleted?.Invoke(completedPhase);

                int nextPhase = completedPhase + 1;
                if (nextPhase < TotalPhases)
                {
                    Debug.Log($"<color=yellow>[GlassBridgeManager]</color> Seluruh ubin kaca Fase {completedPhase + 1} selesai dilewati! Pemain dipersilakan menuju platform checkpoint Fase {nextPhase + 1}.");
                    // JANGAN langsung memindahkan currentPhaseIndex atau mengaktifkan checkpoint fase berikutnya di sini!
                    // Pemain baru resmi masuk ke fase berikutnya saat KEDUA pemain telah mendarat di platform pulau checkpoint berikutnya.
                }
                else
                {
                    // Tamat seluruh 4 Fase Glass Bridge!
                    if (checkpointAfterPhase4 != null)
                    {
                        PlayerRespawnSystem.SetActiveCheckpoint(checkpointAfterPhase4);
                        UpdateActiveStepState();
                        Debug.Log("<color=green>[GlassBridgeManager]</color> SELURUH 4 FASE GLASS BRIDGE SELESAI! Lanjut ke Zona Adventure 5 menuju Podium Finish!");
                    }
                    else
                    {
                        if (checkpointFinish != null)
                        {
                            PlayerRespawnSystem.SetActiveCheckpoint(checkpointFinish);
                        }
                        SaveService.SaveCheckpoint(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, 4);

                        if (victoryPortal != null)
                        {
                            victoryPortal.SetActive(true);
                        }
                        UpdateActiveStepState();
                        Debug.Log("<color=green>[GlassBridgeManager]</color> SELURUH 4 FASE GLASS BRIDGE BERHASIL DISELESAIKAN! Portal ke Chapter 2 Terbuka!");
                    }
                }
            }
            else
            {
                UpdateActiveStepState();
                if (Application.isPlaying && currentJumperBridgeId != prevJumper)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.ch1GlassTurnSwitch?.Play(0.76f);
                }
            }
        }

        public void ResetPhase(int phaseIndex)
        {
            currentPhaseIndex = Mathf.Clamp(phaseIndex, 0, TotalPhases - 1);
            currentGlobalStep = currentPhaseIndex * StepsPerPhase;
            OnPhaseReset?.Invoke(currentPhaseIndex);
            GeneratePhasePuzzle(currentPhaseIndex);
            UpdateActiveStepState();

            Debug.Log($"<color=orange>[GlassBridgeManager]</color> Fase {currentPhaseIndex + 1} di-reset dan diacak ulang. Pemain kembali ke Langkah {currentGlobalStep + 1}.");
        }

        public void ResetCurrentPhase()
        {
            ResetPhase(currentPhaseIndex);
        }

        // Helper untuk automated unit testing
        public StepPuzzleData GetStepData(int stepIndex)
        {
            return _puzzleSteps[Mathf.Clamp(stepIndex, 0, TotalSteps - 1)];
        }
    }
}
