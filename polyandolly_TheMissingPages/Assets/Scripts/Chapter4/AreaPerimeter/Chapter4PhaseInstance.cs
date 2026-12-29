using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;
using PolyAndOlly.UI;

namespace Chapter4.AreaPerimeter
{
    public enum PhaseProgressState
    {
        LockedByNpc = 0,
        PerimeterStep = 1,
        AnimatingFence = 2,
        AreaStep = 3,
        AnimatingWater = 4,
        Completed = 5,
        PumpingWater = 6,
        BrickCountStep = 7,
        AnimatingBricks = 8,
        BlockSurfaceAreaStep = 9
    }

    public enum PhaseShapeType
    {
        Rectangle = 0,
        Square = 1,
        LShape = 2,
        Trapezoid = 3,
        DualTrapezoid = 4,
        CircleWell = 5,
        RandomSquareThenRectangle = 6,
        TrianglePond = 7
    }

    /// <summary>
    /// Mengatur alur satu fase Chapter 4 Revisi:
    /// NPC Gating -> Hitung sisi kebun luas secara co-op -> Step 1 Keliling (Penjumlahan di Kertas 1-20 + Pagar satu-per-satu) ->
    /// Step 2 Luas (Perkalian di Kertas 1-20 + Siram & Panen satu-per-satu).
    /// </summary>
    public class Chapter4PhaseInstance : MonoBehaviour
    {
        [Header("Phase Identity & Math Config")]
        [SerializeField] private int phaseIndex = 0;
        [SerializeField] private string phaseTitle = "FASE 1 : PERSEGI PANJANG";
        [SerializeField] private string npcDisplayName = "Pak Tani 1";
        [SerializeField] private PhaseShapeType shapeType = PhaseShapeType.Rectangle;

        [Header("Step 1 : Keliling (Penjumlahan)")]
        [Tooltip("Pasangan angka utama pada Step Keliling (Fase 1: 16 & 10; Fase 2 Trapesium: 12 & 10; Fase 3 2 Trapesium: 20 & 14).")]
        [SerializeField] private int perimeterNumA = 16;
        [SerializeField] private int perimeterNumB = 10;
        [SerializeField] private int expectedPerimeterMeters = 26;

        [Header("Step 2 : Luas (Otomatis dari Variabel)")]
        [Tooltip("Variabel rumus Step Luas (Fase 1: p=8, l=5; Fase 2 Trapesium: a=4, b=8, t=5; Fase 3 2 Trapesium: a=5, b=10, t=5).")]
        [SerializeField] private int areaNumA = 8;
        [SerializeField] private int areaNumB = 5;
        [SerializeField] private int trapezoidHeightT = 5;
        [SerializeField] private int expectedAreaUnits = 40;
        [SerializeField] private bool hasSecondAreaSubStep = false;
        [SerializeField] private int secondaryAreaNumA = 3;
        [SerializeField] private int secondaryAreaNumB = 3;
        [SerializeField] private string areaPromptFormula = "Luas = p x l";
        [SerializeField] private string areaSolvedPraise = "Pas! Semua tanaman disiram & tumbuh subur!";

        [Header("Scene References")]
        [SerializeField] private TutorialNpc phaseNpc;
        [SerializeField] private PaperNumberGrid paperGrid;
        [SerializeField] private ChalkboardController chalkboard;
        [SerializeField] private AnimatedGardenPlot gardenPlot;
        [SerializeField] private AnimatedWellPlot wellPlot;
        [SerializeField] private AnimatedPondPlot pondPlot;
        [SerializeField] private Material pondSikuBp1Mat;
        [SerializeField] private Material pondSikuBp2Mat;
        [SerializeField] private Material pondBrickBpMat;
        [SerializeField] private Material pondBlockLpBpMat;
        [SerializeField] private Material pondSamaKakiBp1Mat;
        [SerializeField] private Material pondSamaKakiBp2Mat;

        [Header("Balok Cor Config (Fase 3 Stage 1)")]
        [SerializeField] private int pondBlockLengthCm = 50;
        [SerializeField] private int pondBlockWidthCm = 20;
        [SerializeField] private int pondBlockHeightCm = 20;

        [Header("Seeded Random Config (Fase 1 & Fase 3)")]
        [SerializeField] private bool useFixedSeed = false;
        [SerializeField] private int randomSeed = 1041;

        [Header("CircleWell Prebuilt & Pumping Mode (Digabung Fase 1)")]
        [Tooltip("Jika true, dinding sumur sudah ada sejak awal dan pemain langsung mengerjakan tahap Luas Penutup Sumur.")]
        [SerializeField] private bool skipWellWallStage = false;
        [Tooltip("Jika true, PaperGrid & Chalkboard dipakai bersama dengan Kebun Fase 1 (Sumur tidak menimpa papan sebelum Kebun selesai).")]
        [SerializeField] private bool shareBoardAndGridWithGarden = false;
        [SerializeField] private Material wellCoverBlueprintMat;
        [SerializeField] private bool requireWellPumping = false;
        [SerializeField] private List<Chapter4.Catapult.CatapultPumpPad> wellPumpPads = new List<Chapter4.Catapult.CatapultPumpPad>();
        [SerializeField] private int wellPumpsRequired = 4;
        [SerializeField] private Transform wellWaterFlowTransform;
        [SerializeField] private ParticleSystem wellSpoutVfx;
        [SerializeField] private ParticleSystem wellSplashVfx;

        private struct PondPresetSpec
        {
            public bool isRightTriangle;
            public int a;
            public int t;
            public int cOrS;
            public int outerA;
            public int outerT;
        }

        private const string KeypadInputHintLine =
            "Masukkan angka dengan injak angka yang ada di bawah. Lalu tekan ENTER untuk mengoreksi jawaban dan HAPUS untuk menghapus";
        private const string WrongAnswerFeedbackLine = "Jawabanmu kurang tepat, coba hitung lagi!";
        private const string StackedPiFraction = "22/7";

        private static readonly PondPresetSpec[] s_PondPresets =
        {
            new PondPresetSpec { isRightTriangle = true, a = 12, t = 9, cOrS = 15, outerA = 16, outerT = 12 }, // Set A Tetap: K=36 m, Bata=(36/1)*2=72, L_luar=96, L_dalam=54 -> L_kayu=42 m²
        };

        private PhaseProgressState _state = PhaseProgressState.LockedByNpc;
        private bool _npcUnlocked;
        private int _areaSubStep;
        private int _savedBaseA;
        private int _savedBaseB;
        private string _typedInput = string.Empty;
        private System.Random _phaseRng;
        private Coroutine _subStepTransitionCoroutine;
        private int _pondPresetIndex;
        private bool _pondIsRightTriangle = true;
        private int _pondSideA = 12;
        private int _pondSideT = 9;
        private int _pondSideCOrS = 15;
        private int _pondOuterA = 16;
        private int _pondOuterT = 12;
        private int _expectedBrickCount = 72;
        private int _wellPumpCount;

        public int PhaseIndex => phaseIndex;
        public string PhaseTitle => phaseTitle;
        public PhaseShapeType ShapeType => shapeType;
        public PhaseProgressState CurrentState => _state;
        public TutorialNpc PhaseNpc => phaseNpc;
        public bool IsNpcUnlocked => _npcUnlocked;
        public int AreaSubStep => _areaSubStep;
        public string TypedKeypadInput => _typedInput;
        public int ExpectedPerimeterMeters => expectedPerimeterMeters;
        public int ExpectedAreaUnits => expectedAreaUnits;
        public int CurrentPerimeterSide => perimeterNumA;
        public int CurrentRectWidth => areaNumA;
        public int CurrentRectHeight => areaNumB;
        public PaperNumberGrid PaperGrid => paperGrid;
        public ChalkboardController Chalkboard => chalkboard;
        public AnimatedGardenPlot GardenPlot => gardenPlot;
        public AnimatedWellPlot WellPlot => wellPlot;
        public AnimatedPondPlot PondPlot => pondPlot;
        public int CurrentPondPresetIndex => _pondPresetIndex;
        public bool IsPondRightTriangle => _pondIsRightTriangle;
        public int CurrentPondSideA => _pondSideA;
        public int CurrentPondSideT => _pondSideT;
        public int CurrentPondSideHypOrLeg => _pondSideCOrS;
        public int CurrentPondOuterA => _pondOuterA;
        public int CurrentPondOuterT => _pondOuterT;
        public int ExpectedBrickCount => _expectedBrickCount;
        public int ExpectedBlockSurfaceArea => 2 * (
            pondBlockLengthCm * pondBlockWidthCm +
            pondBlockLengthCm * pondBlockHeightCm +
            pondBlockWidthCm * pondBlockHeightCm);
        public int CurrentPondInnerArea => (_pondSideA * _pondSideT) / 2;
        public int CurrentPondOuterArea => (_pondOuterA * _pondOuterT) / 2;

        public event Action<Chapter4PhaseInstance> OnPhaseStateChanged;
        public event Action<Chapter4PhaseInstance> OnPhaseCompleted;

        public void ConfigurePhase(
            int index,
            string title,
            string npcName,
            PhaseShapeType shape,
            int periA,
            int periB,
            int expPerimeter,
            int areaA,
            int areaB,
            int expArea,
            bool hasSubArea,
            int subAreaA,
            int subAreaB,
            string areaPrompt,
            string areaPraise,
            TutorialNpc npc,
            PaperNumberGrid grid,
            ChalkboardController board,
            AnimatedGardenPlot plot,
            int trapHeight = 5,
            AnimatedWellPlot well = null)
        {
            phaseIndex = index;
            phaseTitle = title;
            npcDisplayName = npcName;
            shapeType = shape;
            perimeterNumA = periA;
            perimeterNumB = periB;
            expectedPerimeterMeters = expPerimeter;
            areaNumA = areaA;
            areaNumB = areaB;
            trapezoidHeightT = trapHeight;
            expectedAreaUnits = expArea;
            hasSecondAreaSubStep = hasSubArea;
            secondaryAreaNumA = subAreaA;
            secondaryAreaNumB = subAreaB;
            areaPromptFormula = areaPrompt;
            areaSolvedPraise = areaPraise;
            phaseNpc = npc;
            paperGrid = grid;
            chalkboard = board;
            gardenPlot = plot;
            wellPlot = well;
        }

        public void ConfigurePondAssets(
            AnimatedPondPlot plot,
            Material sikuBp1,
            Material sikuBp2,
            Material samaKakiBp1,
            Material samaKakiBp2,
            Material brickBp = null,
            Material blockLpBp = null)
        {
            pondPlot = plot;
            pondSikuBp1Mat = sikuBp1;
            pondSikuBp2Mat = sikuBp2;
            if (brickBp != null) pondBrickBpMat = brickBp;
            if (blockLpBp != null) pondBlockLpBpMat = blockLpBp;
            pondSamaKakiBp1Mat = samaKakiBp1;
            pondSamaKakiBp2Mat = samaKakiBp2;
        }

        private void Awake()
        {
            BindListeners();
        }

        private void Start()
        {
            InitializeLockState();
        }

        private void OnDestroy()
        {
            StopSubStepTransition();
            UnbindListeners();
        }

        private void StopSubStepTransition()
        {
            if (_subStepTransitionCoroutine != null)
            {
                StopCoroutine(_subStepTransitionCoroutine);
                _subStepTransitionCoroutine = null;
            }
        }

        private void BindListeners()
        {
            if (phaseNpc != null)
            {
                phaseNpc.OnDialogClosed.RemoveListener(HandleNpcDialogClosed);
                phaseNpc.OnDialogClosed.AddListener(HandleNpcDialogClosed);
            }

            if (paperGrid != null)
            {
                paperGrid.OnSelectionChanged -= HandlePaperSelectionChanged;
                paperGrid.OnSelectionChanged += HandlePaperSelectionChanged;
                paperGrid.OnSelectionSettled -= HandlePaperSelectionSettled;
                paperGrid.OnSelectionSettled += HandlePaperSelectionSettled;
                paperGrid.OnKeypadKeyPressed -= HandleKeypadKeyPressed;
                paperGrid.OnKeypadKeyPressed += HandleKeypadKeyPressed;
            }

            if (pondPlot != null)
            {
                pondPlot.OnWaterProgressChanged -= HandlePondWaterProgressChanged;
                pondPlot.OnWaterProgressChanged += HandlePondWaterProgressChanged;
                pondPlot.OnWaterFilledComplete -= HandlePondWaterFullComplete;
                pondPlot.OnWaterFilledComplete += HandlePondWaterFullComplete;
                pondPlot.OnLockedPumpAttempted -= HandleLockedPondPumpAttempted;
                pondPlot.OnLockedPumpAttempted += HandleLockedPondPumpAttempted;
            }

            if (wellPumpPads != null)
            {
                for (int i = 0; i < wellPumpPads.Count; i++)
                {
                    var pad = wellPumpPads[i];
                    if (pad == null) continue;
                    pad.OnPumpStomped -= HandleWellPumpStomped;
                    pad.OnPumpStomped += HandleWellPumpStomped;
                }
            }
        }

        private void UnbindListeners()
        {
            if (phaseNpc != null) phaseNpc.OnDialogClosed.RemoveListener(HandleNpcDialogClosed);
            if (paperGrid != null)
            {
                paperGrid.OnSelectionChanged -= HandlePaperSelectionChanged;
                paperGrid.OnSelectionSettled -= HandlePaperSelectionSettled;
                paperGrid.OnKeypadKeyPressed -= HandleKeypadKeyPressed;
            }
            if (pondPlot != null)
            {
                pondPlot.OnWaterProgressChanged -= HandlePondWaterProgressChanged;
                pondPlot.OnWaterFilledComplete -= HandlePondWaterFullComplete;
                pondPlot.OnLockedPumpAttempted -= HandleLockedPondPumpAttempted;
            }
            if (wellPumpPads != null)
            {
                for (int i = 0; i < wellPumpPads.Count; i++)
                {
                    if (wellPumpPads[i] != null) wellPumpPads[i].OnPumpStomped -= HandleWellPumpStomped;
                }
            }
        }

        private bool UsesManualKeypad =>
            shapeType == PhaseShapeType.CircleWell ||
            shapeType == PhaseShapeType.RandomSquareThenRectangle ||
            shapeType == PhaseShapeType.TrianglePond;

        private System.Random EnsurePhaseRng()
        {
            if (_phaseRng == null)
            {
                int seed = useFixedSeed ? randomSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode() ^ (phaseIndex * 7919));
                _phaseRng = new System.Random(seed);
            }
            return _phaseRng;
        }

        public void SetRandomSeed(int seed, bool rerollNow = true)
        {
            useFixedSeed = true;
            randomSeed = seed;
            _phaseRng = new System.Random(seed);
            if (rerollNow && (shapeType == PhaseShapeType.RandomSquareThenRectangle || shapeType == PhaseShapeType.TrianglePond))
            {
                InitializeLockState();
            }
        }

        private void ApplyFixedPondSetA()
        {
            // Fase 3 TrianglePond selalu menggunakan Preset A tetap (tanpa pengacakan/pergantian preset saat salah).
            _pondPresetIndex = 0;
            PondPresetSpec spec = s_PondPresets[0];

            _pondIsRightTriangle = spec.isRightTriangle;
            _pondSideA = spec.a;
            _pondSideT = spec.t;
            _pondSideCOrS = spec.cOrS;
            _pondOuterA = spec.outerA;
            _pondOuterT = spec.outerT;

            perimeterNumA = _pondSideA;
            perimeterNumB = _pondIsRightTriangle ? _pondSideT : _pondSideCOrS;
            expectedPerimeterMeters = _pondIsRightTriangle
                ? (_pondSideA + _pondSideT + _pondSideCOrS)
                : (_pondSideA + 2 * _pondSideCOrS);

            areaNumA = _pondOuterA;
            areaNumB = _pondOuterT;
            _expectedBrickCount = expectedPerimeterMeters * 2; // Panjang 1 bata = 1 m, tinggi dinding = 2 lapis
            int outerArea = (_pondOuterA * _pondOuterT) / 2;
            int innerArea = (_pondSideA * _pondSideT) / 2;
            expectedAreaUnits = outerArea - innerArea;
        }

        /// <summary>
        /// Mengacak ukuran Persegi untuk Keliling (4..8) dan Persegi Panjang berbeda untuk Luas (p != l)
        /// menggunakan owned System.Random agar deterministik untuk seed tertentu.
        /// </summary>
        private void RollRandomSquareAndRectangle()
        {
            System.Random rng = EnsurePhaseRng();

            // Tahap 1: Persegi (s x s) dengan s acak di [4..8]
            int side = rng.Next(4, 9);
            perimeterNumA = side;
            perimeterNumB = side;
            expectedPerimeterMeters = 4 * side;

            // Tahap 2: Persegi Panjang (p x l) dengan p != l di [3..8] (bisa melebar p > l atau memanjang p < l)
            // dan ukuran berbeda dari persegi tahap 1.
            var candidates = new List<(int w, int h)>(30);
            for (int w = 3; w <= 8; w++)
            {
                for (int h = 3; h <= 8; h++)
                {
                    if (w == h) continue;
                    candidates.Add((w, h));
                }
            }
            var chosen = candidates[rng.Next(candidates.Count)];
            areaNumA = chosen.w;
            areaNumB = chosen.h;
            expectedAreaUnits = areaNumA * areaNumB;
        }

        public void InitializeLockState()
        {
            StopSubStepTransition();
            _npcUnlocked = false;
            _areaSubStep = 0;
            _savedBaseA = 0;
            _savedBaseB = 0;
            _typedInput = string.Empty;
            _wellPumpCount = 0;
            _state = PhaseProgressState.LockedByNpc;

            SetWellPumpPadsActive(false);
            UpdateWellWaterVisual(0f);

            if (paperGrid != null && !(shapeType == PhaseShapeType.CircleWell && shareBoardAndGridWithGarden))
                paperGrid.SetLocked(true, true);

            if (shapeType == PhaseShapeType.CircleWell)
            {
                if (chalkboard != null && !shareBoardAndGridWithGarden)
                    chalkboard.SetBlueprintLockedDisplay(phaseTitle, npcDisplayName);
                if (wellPlot != null) wellPlot.ResetToInitialState();
            }
            else if (shapeType == PhaseShapeType.TrianglePond)
            {
                ApplyFixedPondSetA();
                if (chalkboard != null)
                {
                    chalkboard.SetBlueprintMaterials(pondBlockLpBpMat != null ? pondBlockLpBpMat : pondSikuBp1Mat, pondSikuBp1Mat);
                    chalkboard.SetBlueprintStage3Material(pondSikuBp2Mat);
                    chalkboard.SetBlueprintLockedDisplay(phaseTitle, npcDisplayName);
                }
                if (pondPlot != null)
                    pondPlot.SetPresetVisual(_pondIsRightTriangle, _pondSideA, _pondSideT, _pondSideCOrS, _pondOuterA, _pondOuterT);
            }
            else if (shapeType == PhaseShapeType.RandomSquareThenRectangle)
            {
                RollRandomSquareAndRectangle();
                if (chalkboard != null)
                {
                    if (chalkboard.HasBlueprintMode)
                        chalkboard.SetBlueprintLockedDisplay(phaseTitle, npcDisplayName);
                    else
                        chalkboard.SetLockedDisplay(phaseTitle, npcDisplayName);
                }
                if (gardenPlot != null)
                {
                    gardenPlot.ResetToInitialState();
                    gardenPlot.ApplyDynamicGridSize(
                        perimeterNumA,
                        perimeterNumA,
                        false,
                        "Sisi Mendatar (s)\nHitung petak ke samping!",
                        "Sisi Tegak (s)\nHitung petak ke depan!"
                    );
                }
            }
            else
            {
                if (chalkboard != null) chalkboard.SetLockedDisplay(phaseTitle, npcDisplayName);
                if (gardenPlot != null) gardenPlot.ResetToInitialState();
            }

            OnPhaseStateChanged?.Invoke(this);
        }

        public void HandleNpcDialogClosed()
        {
            UnlockPhaseByNpc();
        }

        /// <summary>
        /// Membuka kunci fase setelah berdialog dengan NPC Petani (juga bisa dipanggil langsung oleh test/UI).
        /// </summary>
        public void UnlockPhaseByNpc()
        {
            if (_npcUnlocked && _state != PhaseProgressState.LockedByNpc) return;

            StopSubStepTransition();
            _npcUnlocked = true;
            _areaSubStep = 0;
            _savedBaseA = 0;
            _savedBaseB = 0;
            _typedInput = string.Empty;
            _state = PhaseProgressState.PerimeterStep;

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.RequireChangeFromCurrentPair();
            }

            if (shapeType == PhaseShapeType.CircleWell)
            {
                if (chalkboard != null && wellCoverBlueprintMat != null)
                {
                    chalkboard.SetBlueprintMaterials(wellCoverBlueprintMat, wellCoverBlueprintMat);
                    chalkboard.SetBlueprintStage3Material(null);
                }
                if (paperGrid != null)
                {
                    paperGrid.SetLocked(false);
                    paperGrid.ResetKeypadTrackers(true);
                }
                if (skipWellWallStage)
                {
                    _state = PhaseProgressState.AreaStep;
                }
                if (wellPlot != null) wellPlot.ApplyStageVisuals(_state);
                RefreshLiveWellChalkboard();
                OnPhaseStateChanged?.Invoke(this);
                return;
            }

            if (shapeType == PhaseShapeType.TrianglePond)
            {
                _state = PhaseProgressState.BlockSurfaceAreaStep;
                if (pondPlot != null) pondPlot.SetBrickStakeVisible(true);
                RefreshLivePondChalkboard();
                OnPhaseStateChanged?.Invoke(this);
                return;
            }

            if (gardenPlot != null)
            {
                gardenPlot.ApplyStageVisuals(_state, _areaSubStep);
            }

            if (shapeType == PhaseShapeType.RandomSquareThenRectangle)
            {
                RefreshLiveSquareRectChalkboard();
                OnPhaseStateChanged?.Invoke(this);
                return;
            }

            RefreshLiveChalkboardDisplay(
                paperGrid != null ? paperGrid.CurrentPolyNumber : 0,
                paperGrid != null ? paperGrid.CurrentOllyNumber : 0
            );

            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandlePaperSelectionChanged(int polyNum, int ollyNum)
        {
            if (UsesManualKeypad) return;
            if (_subStepTransitionCoroutine != null) return;
            if (_state != PhaseProgressState.PerimeterStep &&
                _state != PhaseProgressState.BrickCountStep &&
                _state != PhaseProgressState.BlockSurfaceAreaStep &&
                _state != PhaseProgressState.AreaStep) return;
            RefreshLiveChalkboardDisplay(polyNum, ollyNum);
        }

        private void HandlePaperSelectionSettled(int polyNum, int ollyNum)
        {
            if (UsesManualKeypad) return;
            if (_subStepTransitionCoroutine != null) return;
            if (_state == PhaseProgressState.PerimeterStep)
            {
                EvaluatePerimeterAnswer(polyNum, ollyNum);
            }
            else if (_state == PhaseProgressState.AreaStep)
            {
                EvaluateAreaAnswer(polyNum, ollyNum);
            }
        }

        private void HandleKeypadKeyPressed(int keyCode)
        {
            if (!UsesManualKeypad) return;
            if (_subStepTransitionCoroutine != null) return;
            if (_state != PhaseProgressState.PerimeterStep &&
                _state != PhaseProgressState.BrickCountStep &&
                _state != PhaseProgressState.BlockSurfaceAreaStep &&
                _state != PhaseProgressState.AreaStep) return;

            if (keyCode >= 0 && keyCode <= 9)
            {
                if (_typedInput == "0")
                {
                    _typedInput = keyCode == 0 ? "0" : keyCode.ToString();
                }
                else if (_typedInput.Length < 4)
                {
                    _typedInput += keyCode.ToString();
                }
                RefreshActiveKeypadChalkboard();
                return;
            }

            if (keyCode == PaperNumberTile.BackspaceKeyCode)
            {
                if (_typedInput.Length > 0)
                {
                    _typedInput = _typedInput.Substring(0, _typedInput.Length - 1);
                }
                RefreshActiveKeypadChalkboard();
                return;
            }

            if (keyCode == PaperNumberTile.EnterKeyCode)
            {
                if (shapeType == PhaseShapeType.CircleWell) SubmitWellKeypadAnswer();
                else if (shapeType == PhaseShapeType.TrianglePond) SubmitPondKeypadAnswer();
                else SubmitSquareRectKeypadAnswer();
            }
        }

        public void SimulateKeypadInputForTest(int keyCode) => HandleKeypadKeyPressed(keyCode);

        private void RefreshActiveKeypadChalkboard(string customHint = null)
        {
            if (shapeType == PhaseShapeType.CircleWell) RefreshLiveWellChalkboard(customHint);
            else if (shapeType == PhaseShapeType.TrianglePond) RefreshLivePondChalkboard(customHint);
            else RefreshLiveSquareRectChalkboard(customHint);
        }

        private string BuildSquareRectDiketahuiText(int stageIdx)
        {
            return stageIdx == 0
                ? $"Bentuk: Persegi\ns = {perimeterNumA} m\nDitanya: Keliling (K)"
                : $"Bentuk: Persegi Panjang\np = {areaNumA} m\nl = {areaNumB} m\nDitanya: Luas (L)";
        }

        private string BuildWellDiketahuiText(int stageIdx)
        {
            return stageIdx == 0
                ? $"Tabung:\nr = {areaNumA} cm\nπ = 22/7\nDitanya: Luas Selimut"
                : $"Lingkaran:\nr = {areaNumA} cm\nd = {areaNumA * 2} cm\nπ = 22/7\nDitanya: Luas (L)";
        }

        private void RefreshLiveSquareRectChalkboard(string customHint = null)
        {
            if (chalkboard == null) return;

            string hint = customHint ?? KeypadInputHintLine;
            if (_state == PhaseProgressState.PerimeterStep)
            {
                string header = "Keliling Kebun (Persegi)";
                string diketahui = BuildSquareRectDiketahuiText(0);
                if (chalkboard.HasBlueprintMode)
                    chalkboard.SetBlueprintPromptDisplay(0, header, _typedInput, hint, diketahui, "m");
                else
                    chalkboard.SetPromptDisplay(header, diketahui, hint);
            }
            else if (_state == PhaseProgressState.AreaStep)
            {
                string header = "Luas Kebun (Persegi Panjang)";
                string diketahui = BuildSquareRectDiketahuiText(1);
                if (chalkboard.HasBlueprintMode)
                    chalkboard.SetBlueprintPromptDisplay(1, header, _typedInput, hint, diketahui, "m²");
                else
                    chalkboard.SetPromptDisplay(header, diketahui, hint);
            }
        }

        private void SubmitSquareRectKeypadAnswer()
        {
            if (string.IsNullOrEmpty(_typedInput))
            {
                return;
            }

            if (!int.TryParse(_typedInput, out int typedVal))
            {
                _typedInput = string.Empty;
                RefreshLiveSquareRectChalkboard();
                return;
            }

            if (_state == PhaseProgressState.PerimeterStep)
            {
                string diketahui = BuildSquareRectDiketahuiText(0);
                if (typedVal == expectedPerimeterMeters)
                {
                    _state = PhaseProgressState.AnimatingFence;
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    string okStatus = $"{diketahui}\nStatus: <color=#126B2C><b>Benar!</b></color>";
                    if (chalkboard != null && chalkboard.HasBlueprintMode)
                        chalkboard.ShowBlueprintCorrect(0, _typedInput, "Benar! Pagar kebun akan segera dipasang!", okStatus, "m");
                    else
                        chalkboard?.ShowCorrect(okStatus, "Benar! Pagar kebun akan segera dipasang!");
                    OnPhaseStateChanged?.Invoke(this);

                    if (gardenPlot != null) gardenPlot.PlayFenceBuildSequence(HandleSquareFenceComplete);
                    else HandleSquareFenceComplete();
                }
                else
                {
                    string wrongStatus = $"{diketahui}\nStatus: <color=#B81D24><b>Belum tepat</b></color>";
                    if (chalkboard != null && chalkboard.HasBlueprintMode)
                        chalkboard.ShowBlueprintWrong(0, _typedInput, WrongAnswerFeedbackLine, wrongStatus, "m");
                    else
                        chalkboard?.ShowWrong(wrongStatus, WrongAnswerFeedbackLine);
                    gardenPlot?.PulsePerimeterError();
                }
            }
            else if (_state == PhaseProgressState.AreaStep)
            {
                string diketahui = BuildSquareRectDiketahuiText(1);
                if (typedVal == expectedAreaUnits)
                {
                    _state = PhaseProgressState.AnimatingWater;
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    string okStatus = $"{diketahui}\nStatus: <color=#126B2C><b>Benar!</b></color>";
                    if (chalkboard != null && chalkboard.HasBlueprintMode)
                        chalkboard.ShowBlueprintCorrect(1, _typedInput, areaSolvedPraise, okStatus, "m²");
                    else
                        chalkboard?.ShowCorrect(okStatus, areaSolvedPraise);
                    OnPhaseStateChanged?.Invoke(this);

                    if (gardenPlot != null)
                    {
                        bool waitWellPump = false;
                        if (shapeType == PhaseShapeType.RandomSquareThenRectangle || shapeType == PhaseShapeType.Square || shapeType == PhaseShapeType.Rectangle)
                        {
                            var allPhases = FindObjectsByType<Chapter4PhaseInstance>(FindObjectsInactive.Exclude);
                            for (int i = 0; i < allPhases.Length; i++)
                            {
                                if (allPhases[i] != null && allPhases[i].shapeType == PhaseShapeType.CircleWell && allPhases[i].requireWellPumping)
                                {
                                    waitWellPump = true;
                                    break;
                                }
                            }
                        }
                        if (waitWellPump) gardenPlot.PlayBudSproutSequence(HandleWaterAnimationComplete);
                        else gardenPlot.PlayWaterAndGrowSequence(HandleWaterAnimationComplete);
                    }
                    else HandleWaterAnimationComplete();
                }
                else
                {
                    string wrongStatus = $"{diketahui}\nStatus: <color=#B81D24><b>Belum tepat</b></color>";
                    if (chalkboard != null && chalkboard.HasBlueprintMode)
                        chalkboard.ShowBlueprintWrong(1, _typedInput, WrongAnswerFeedbackLine, wrongStatus, "m²");
                    else
                        chalkboard?.ShowWrong(wrongStatus, WrongAnswerFeedbackLine);
                    gardenPlot?.PulsePerimeterError();
                }
            }
        }

        private void HandleSquareFenceComplete()
        {
            _typedInput = string.Empty;
            _areaSubStep = 0;
            _state = PhaseProgressState.AreaStep;

            // Kebun berubah ukuran menjadi Persegi Panjang acak (p x l) dengan pagar yang sudah terpasang
            if (gardenPlot != null)
            {
                gardenPlot.ApplyDynamicGridSize(areaNumA, areaNumB, true);
                gardenPlot.ApplyStageVisuals(_state, _areaSubStep);
            }

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers(true);
            }

            RefreshLiveSquareRectChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private void RefreshLiveWellChalkboard(string customHint = null)
        {
            if (chalkboard == null) return;

            if (_state == PhaseProgressState.PumpingWater)
            {
                int req = Mathf.Max(1, wellPumpsRequired);
                int pct = Mathf.RoundToInt(((float)_wellPumpCount / req) * 100f);
                string pumpFormula =
                    $"Lingkaran (r = {areaNumA} cm)\n" +
                    $"Air Sumur: {_wellPumpCount} / {req}\n" +
                    $"Aliran: {pct}%";
                chalkboard.SetBlueprintPromptDisplay(
                    1,
                    "Pompa Air Sumur!",
                    expectedAreaUnits.ToString(),
                    customHint ?? "Lompat di Pompa Biru L & R sampai air mengalir!",
                    pumpFormula,
                    "cm²");
                return;
            }

            int stageIdx = _state == PhaseProgressState.AreaStep ? 1 : 0;
            string header = stageIdx == 0
                ? "Luas Selimut Tabung"
                : "Luas Lingkaran";
            string diketahui = BuildWellDiketahuiText(stageIdx);

            chalkboard.SetBlueprintPromptDisplay(stageIdx, header, _typedInput, customHint ?? KeypadInputHintLine, diketahui, "cm²");
        }

        private void SubmitWellKeypadAnswer()
        {
            if (string.IsNullOrEmpty(_typedInput))
            {
                return;
            }

            if (!int.TryParse(_typedInput, out int typedVal))
            {
                _typedInput = string.Empty;
                RefreshLiveWellChalkboard();
                return;
            }

            if (_state == PhaseProgressState.PerimeterStep)
            {
                string diketahui = BuildWellDiketahuiText(0);
                // Stage 1 CircleWell memakai slot expectedPerimeterMeters untuk target Luas Selimut Tabung (cm²).
                if (typedVal == expectedPerimeterMeters)
                {
                    _state = PhaseProgressState.AnimatingFence;
                    if (paperGrid != null) paperGrid.SetLocked(true);
                    if (wellPlot != null) wellPlot.ApplyStageVisuals(_state);

                    chalkboard?.ShowBlueprintCorrect(
                        0,
                        _typedInput,
                        "Benar! Selimut dinding sumur segera dibangun!",
                        $"{diketahui}\nStatus: <color=#126B2C><b>Benar!</b></color>",
                        "cm²");
                    OnPhaseStateChanged?.Invoke(this);

                    if (wellPlot != null) wellPlot.PlayWallBuildSequence(HandleWellWallComplete);
                    else HandleWellWallComplete();
                }
                else
                {
                    chalkboard?.ShowBlueprintWrong(0, _typedInput, WrongAnswerFeedbackLine, $"{diketahui}\nStatus: <color=#B81D24><b>Coba lagi!</b></color>", "cm²");
                    wellPlot?.PulseWellError();
                }
            }
            else if (_state == PhaseProgressState.AreaStep)
            {
                string diketahui = BuildWellDiketahuiText(1);
                if (typedVal == expectedAreaUnits)
                {
                    _state = PhaseProgressState.AnimatingWater;
                    if (paperGrid != null) paperGrid.SetLocked(true);
                    if (wellPlot != null) wellPlot.ApplyStageVisuals(_state);

                    chalkboard?.ShowBlueprintCorrect(
                        1,
                        _typedInput,
                        areaSolvedPraise,
                        $"{diketahui}\nStatus: <color=#126B2C><b>Benar!</b></color>",
                        "cm²");
                    OnPhaseStateChanged?.Invoke(this);

                    if (wellPlot != null) wellPlot.PlayRoofBuildSequence(HandleWellRoofComplete);
                    else HandleWellRoofComplete();
                }
                else
                {
                    chalkboard?.ShowBlueprintWrong(1, _typedInput, WrongAnswerFeedbackLine, $"{diketahui}\nStatus: <color=#B81D24><b>Coba lagi!</b></color>", "cm²");
                    wellPlot?.PulseWellError();
                }
            }
        }

        private void HandleWellWallComplete()
        {
            _typedInput = string.Empty;
            _areaSubStep = 0;
            _state = PhaseProgressState.AreaStep;

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers();
            }

            if (wellPlot != null) wellPlot.ApplyStageVisuals(_state);

            RefreshLiveWellChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandleWellRoofComplete()
        {
            if (requireWellPumping && wellPumpPads != null && wellPumpPads.Count > 0)
            {
                _state = PhaseProgressState.PumpingWater;
                _wellPumpCount = 0;
                SetWellPumpPadsActive(true);
                UpdateWellWaterVisual(0f);
                if (wellPlot != null) wellPlot.ApplyStageVisuals(_state);
                RefreshLiveWellChalkboard();
                OnPhaseStateChanged?.Invoke(this);
                return;
            }

            _state = PhaseProgressState.Completed;
            if (wellPlot != null) wellPlot.ApplyStageVisuals(_state);
            OnPhaseStateChanged?.Invoke(this);
            OnPhaseCompleted?.Invoke(this);
        }

        private void HandleWellPumpStomped(Chapter4.Catapult.CatapultPumpPad pad, BasePlayerController player)
        {
            if (shapeType != PhaseShapeType.CircleWell || _state != PhaseProgressState.PumpingWater)
                return;

            int req = Mathf.Max(1, wellPumpsRequired);
            _wellPumpCount = Mathf.Clamp(_wellPumpCount + 1, 0, req);

            if (wellSpoutVfx != null) wellSpoutVfx.Emit(24);
            if (wellSplashVfx != null) wellSplashVfx.Emit(18);

            float frac = (float)_wellPumpCount / req;
            UpdateWellWaterVisual(frac);

            if (_wellPumpCount >= req)
            {
                SetWellPumpPadsActive(false);
                _state = PhaseProgressState.Completed;
                if (wellPlot != null) wellPlot.ApplyStageVisuals(_state);
                var phase1Garden = GameObject.Find("GardenPlot_Phase1")?.GetComponent<AnimatedGardenPlot>();
                if (phase1Garden != null) phase1Garden.PlayWaterAndGrowSequence(null);
                chalkboard?.ShowBlueprintCorrect(
                    1,
                    expectedAreaUnits.ToString(),
                    areaSolvedPraise,
                    $"Lingkaran (r = {areaNumA} cm)\nAir Mengalir 100%",
                    "cm²");
                OnPhaseStateChanged?.Invoke(this);
                OnPhaseCompleted?.Invoke(this);
            }
            else
            {
                RefreshLiveWellChalkboard();
            }
        }

        public void SimulateWellPumpForTest(int count = 1)
        {
            for (int i = 0; i < count; i++)
                HandleWellPumpStomped(null, null);
        }

        private void SetWellPumpPadsActive(bool active)
        {
            if (wellPumpPads == null) return;
            for (int i = 0; i < wellPumpPads.Count; i++)
            {
                if (wellPumpPads[i] != null) wellPumpPads[i].SetPumpingActive(active);
            }
        }

        private void UpdateWellWaterVisual(float progress01)
        {
            float p = Mathf.Clamp01(progress01);
            if (wellWaterFlowTransform != null)
            {
                wellWaterFlowTransform.gameObject.SetActive(p > 0.01f);
                Vector3 ls = wellWaterFlowTransform.localScale;
                wellWaterFlowTransform.localScale = new Vector3(
                    Mathf.Lerp(0.25f, 1.0f, p),
                    Mathf.Lerp(0.25f, 1.0f, p),
                    Mathf.Lerp(0.05f, 1.0f, p));
            }
            if (wellSpoutVfx != null)
            {
                if (p > 0.01f && !wellSpoutVfx.isPlaying) wellSpoutVfx.Play();
                else if (p <= 0.01f) wellSpoutVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (wellSplashVfx != null)
            {
                if (p > 0.01f && !wellSplashVfx.isPlaying) wellSplashVfx.Play();
                else if (p <= 0.01f) wellSplashVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void RefreshLivePondChalkboard(string customHint = null)
        {
            if (chalkboard == null) return;

            if (_state == PhaseProgressState.PumpingWater)
            {
                chalkboard.SetBlueprintPromptDisplay(
                    2,
                    "Gunakan pompa untuk mengisi air ke kolam!!",
                    expectedAreaUnits.ToString(),
                    customHint ?? "Lompat di atas kedua Pompa Biru hingga air penuh",
                    string.Empty);
                return;
            }

            int stageIdx = (_state == PhaseProgressState.BlockSurfaceAreaStep || _state == PhaseProgressState.AnimatingFence)
                ? 0
                : ((_state == PhaseProgressState.PerimeterStep || _state == PhaseProgressState.AnimatingBricks) ? 1 : 2);

            string header = stageIdx == 0
                ? "Hitung luas permukaan balok cor!"
                : (stageIdx == 1 ? "Hitung keliling kolam ikan!" : "Hitung luas lantai kayu kolam!");
            string typedDisp = string.IsNullOrEmpty(_typedInput) ? "..." : $"<color=#0D3B7A><b>{_typedInput}</b></color>";
            // Stage 1 (Balok Cor): hanya tampilkan rumus umum, p/l/t dibaca dari patok sampel balok cor
            string blockLpVars =
                "Cek p, l, t balok cor di patok!\n" +
                "Lp = 2 × (p·l + p·t + l·t)";
            string perimVars = _pondIsRightTriangle
                ? $"a<sub>1</sub> = {_pondSideA} m\nb<sub>1</sub> = {_pondSideT} m\nc<sub>1</sub> = {_pondSideCOrS} m\nK = a<sub>1</sub> + b<sub>1</sub> + c<sub>1</sub>"
                : $"a = {_pondSideA} m\ns = {_pondSideCOrS} m\nt = {_pondSideT} m\nK = a + s + s";
            int outerHyp = Mathf.RoundToInt(Mathf.Sqrt(_pondOuterA * _pondOuterA + _pondOuterT * _pondOuterT));
            string areaGuide =
                $"Luar:\na<sub>2</sub>={_pondOuterA}, b<sub>2</sub>={_pondOuterT}, c<sub>2</sub>={outerHyp} m\n" +
                $"Dalam:\na<sub>1</sub>={_pondSideA}, b<sub>1</sub>={_pondSideT}, c<sub>1</sub>={_pondSideCOrS} m\n" +
                "L = (½×a<sub>2</sub>×b<sub>2</sub>) - (½×a<sub>1</sub>×b<sub>1</sub>)";
            string formulaLine = stageIdx == 0
                ? $"{blockLpVars}\nJawaban: {typedDisp} cm²"
                : (stageIdx == 1
                    ? $"{perimVars}\nJawaban: {typedDisp} m"
                    : $"{areaGuide}\nJawaban: {typedDisp} m²");

            chalkboard.SetBlueprintPromptDisplay(stageIdx, header, _typedInput, customHint ?? KeypadInputHintLine, formulaLine);
        }

        private void SubmitPondKeypadAnswer()
        {
            if (_state == PhaseProgressState.PumpingWater || _state == PhaseProgressState.Completed)
                return;

            if (string.IsNullOrEmpty(_typedInput))
            {
                return;
            }

            if (!int.TryParse(_typedInput, out int typedVal))
            {
                _typedInput = string.Empty;
                RefreshLivePondChalkboard();
                return;
            }

            if (_state == PhaseProgressState.BlockSurfaceAreaStep)
            {
                if (typedVal == ExpectedBlockSurfaceArea)
                {
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    chalkboard?.ShowBlueprintCorrect(
                        0,
                        _typedInput,
                        "Benar! Sekarang hitung keliling kolam untuk memasang balok cor!",
                        $"Benar!\n<b>{_typedInput} cm²</b>");
                    OnPhaseStateChanged?.Invoke(this);

                    if (Application.isPlaying)
                    {
                        _state = PhaseProgressState.AnimatingFence;
                        OnPhaseStateChanged?.Invoke(this);
                        StopSubStepTransition();
                        _subStepTransitionCoroutine = StartCoroutine(TransitionPondBlockLpToPerimeterRoutine());
                    }
                    else
                    {
                        HandlePondBlockLpToPerimeterComplete();
                    }
                }
                else
                {
                    chalkboard?.ShowBlueprintWrong(0, _typedInput, WrongAnswerFeedbackLine, $"Coba lagi!\n<b>{_typedInput} cm²</b>");
                    pondPlot?.PulsePondError();
                }
            }
            else if (_state == PhaseProgressState.PerimeterStep)
            {
                if (typedVal == expectedPerimeterMeters)
                {
                    _state = PhaseProgressState.AnimatingBricks;
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    chalkboard?.ShowBlueprintCorrect(
                        1,
                        _typedInput,
                        "Benar! Balok cor otomatis disusun menjadi dinding kolam!",
                        $"Benar!\n<b>{_typedInput} m</b>");
                    OnPhaseStateChanged?.Invoke(this);

                    if (pondPlot != null) pondPlot.PlayEmbankmentBuildAnimation(HandlePondEmbankmentComplete);
                    else HandlePondEmbankmentComplete();
                }
                else
                {
                    chalkboard?.ShowBlueprintWrong(1, _typedInput, WrongAnswerFeedbackLine, $"Coba lagi!\n<b>{_typedInput} m</b>");
                    pondPlot?.PulsePondError();
                }
            }
            else if (_state == PhaseProgressState.AreaStep)
            {
                if (typedVal == expectedAreaUnits)
                {
                    _state = PhaseProgressState.AnimatingWater;
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    chalkboard?.ShowBlueprintCorrect(
                        2,
                        _typedInput,
                        "Benar! Lantai kayu keliling kolam dibangun!",
                        $"Benar!\n<b>{_typedInput} m²</b>");
                    OnPhaseStateChanged?.Invoke(this);

                    if (pondPlot != null) pondPlot.PlayWoodenDeckBuildAnimation(HandlePondDeckComplete);
                    else HandlePondDeckComplete();
                }
                else
                {
                    chalkboard?.ShowBlueprintWrong(2, _typedInput, WrongAnswerFeedbackLine, $"Coba lagi!\n<b>{_typedInput} m²</b>");
                    pondPlot?.PulsePondError();
                }
            }
        }

        private IEnumerator TransitionPondBlockLpToPerimeterRoutine()
        {
            yield return new WaitForSeconds(0.95f);
            _subStepTransitionCoroutine = null;
            HandlePondBlockLpToPerimeterComplete();
        }

        private void HandlePondBlockLpToPerimeterComplete()
        {
            _typedInput = string.Empty;
            _areaSubStep = 0;
            _state = PhaseProgressState.PerimeterStep;

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers();
            }

            RefreshLivePondChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandleLockedPondPumpAttempted()
        {
            // Pompa tetap terkunci sebelum Luas Lantai Kayu dijawab benar
        }

        private void HandlePondEmbankmentComplete()
        {
            _typedInput = string.Empty;
            _areaSubStep = 0;
            _state = PhaseProgressState.AreaStep;

            if (pondPlot != null) pondPlot.SetOuterStakesVisible(true);

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers();
            }

            RefreshLivePondChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandlePondDeckComplete()
        {
            _state = PhaseProgressState.PumpingWater;
            if (paperGrid != null) paperGrid.SetLocked(true);
            RefreshLivePondChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandlePondWaterProgressChanged(float normalizedFraction)
        {
            if (_state != PhaseProgressState.PumpingWater) return;
            RefreshLivePondChalkboard();
        }

        private void HandlePondWaterFullComplete()
        {
            _state = PhaseProgressState.Completed;
            chalkboard?.ShowBlueprintCorrect(
                2,
                expectedAreaUnits.ToString(),
                string.Empty,
                string.Empty);
            OnPhaseStateChanged?.Invoke(this);
            OnPhaseCompleted?.Invoke(this);
        }

        private void RefreshLiveChalkboardDisplay(int polyNum, int ollyNum)
        {
            if (chalkboard == null) return;

            string pStr = polyNum > 0 ? $"<color=#FF69B4>{polyNum}</color>" : "<color=#FF69B4>?</color>";
            string oStr = ollyNum > 0 ? $"<color=#44EEFF>{ollyNum}</color>" : "<color=#44EEFF>?</color>";

            if (_state == PhaseProgressState.PerimeterStep)
            {
                string stepHeader = $"{phaseTitle} (KELILING)";
                string formula = BuildPerimeterFormulaLine(pStr, oStr, (polyNum > 0 && ollyNum > 0) ? ComputePerimeterPreview(polyNum, ollyNum) : "___ m");
                string hint = (polyNum > 0 && ollyNum > 0)
                    ? "Menghitung jawaban..."
                    : (shapeType == PhaseShapeType.DualTrapezoid
                        ? "Jumlahkan 4 sisi lurus luar & 2 sisi miring di Kertas!"
                        : (shapeType == PhaseShapeType.Trapezoid
                            ? "Jumlahkan (Atas+Bawah) & (Miring+Miring) di Kertas!"
                            : (shapeType == PhaseShapeType.LShape
                                ? "Jumlahkan 3 tepi ORANYE & 3 tepi BIRU (abaikan garis tengah)!"
                                : (shapeType == PhaseShapeType.Square
                                    ? "Poly & Olly: jumlahkan (s+s) di Kertas!"
                                    : "Panjang+Panjang & Lebar+Lebar di Kertas!"))));
                chalkboard.SetPromptDisplay(stepHeader, formula, hint);
            }
            else if (_state == PhaseProgressState.AreaStep)
            {
                RefreshAreaLiveChalkboard(polyNum, ollyNum, pStr, oStr);
            }
        }

        private static string FormatStage2ParenPart(int savedA, int savedB, bool isDual)
        {
            int savedSum = savedA + savedB;
            return isDual ? $"({savedA} + {savedB})" : $"({savedSum} : 2)";
        }

        private static string FormatStage2Expr(int savedA, int savedB, bool isDual)
        {
            return $"{FormatStage2ParenPart(savedA, savedB, isDual)} x t";
        }

        private void RefreshAreaLiveChalkboard(int polyNum, int ollyNum, string pStr, string oStr)
        {
            if (shapeType == PhaseShapeType.Trapezoid || shapeType == PhaseShapeType.DualTrapezoid)
            {
                bool isDual = shapeType == PhaseShapeType.DualTrapezoid;
                if (_areaSubStep == 0)
                {
                    string stepHeader = $"{phaseTitle} (LUAS - TAHAP 1/2)";
                    string prefix = isDual ? "L = 2 x ((a + b) : 2) x t" : "L = ((a + b) : 2) x t";
                    string formula = $"{prefix}\na = {pStr}, b = {oStr} -> (Simpan a & b)";
                    string hint = (polyNum > 0 && ollyNum > 0)
                        ? "Mengecek & menyimpan nilai a & b..."
                        : (isDual
                            ? "Isi Sisi Pendek (a) & Sisi Tengah (b) untuk disimpan!"
                            : "Isi Sisi Atas (a) & Sisi Bawah (b) untuk disimpan!");
                    chalkboard.SetPromptDisplay(stepHeader, formula, hint);
                }
                else
                {
                    int savedA = _savedBaseA > 0 ? _savedBaseA : areaNumA;
                    int savedB = _savedBaseB > 0 ? _savedBaseB : areaNumB;
                    string parenPart = FormatStage2ParenPart(savedA, savedB, isDual);
                    string stage2Expr = FormatStage2Expr(savedA, savedB, isDual);
                    string stepHeader = $"{phaseTitle} (LUAS - TAHAP 2/2)";
                    string areaText = (polyNum > 0 && ollyNum > 0) ? $"{polyNum * ollyNum} m²" : "___ m²";
                    string formula = $"L = {stage2Expr}\n{pStr} x {oStr} = {areaText}";
                    string hint = (polyNum > 0 && ollyNum > 0)
                        ? "Mesin menghitung hasil Luas..."
                        : $"Jawab dalam kurung {parenPart} & masukkan tinggi t!";
                    chalkboard.SetPromptDisplay(stepHeader, formula, hint);
                }
                return;
            }

            if (hasSecondAreaSubStep)
            {
                if (_areaSubStep == 0)
                {
                    string stepHeader = $"{phaseTitle} (LUAS ZONA A)";
                    string prodText = (polyNum > 0 && ollyNum > 0) ? $"{polyNum * ollyNum} m²" : "___ m²";
                    string formula = $"Zona A: L1 = p x l\np = {pStr}, l = {oStr} -> L1 = {prodText}";
                    string hint = "ZONA A (bawah): isi p & l agar L1 dihitung otomatis!";
                    chalkboard.SetPromptDisplay(stepHeader, formula, hint);
                }
                else
                {
                    int zonaAArea = areaNumA * areaNumB;
                    string stepHeader = $"{phaseTitle} (LUAS ZONA B)";
                    bool bothSame = polyNum > 0 && polyNum == ollyNum;
                    string sStr = bothSame
                        ? $"<color=#FFD84D>{polyNum}</color>"
                        : ((polyNum == 0 && ollyNum == 0) ? "<color=#FFD84D>?</color>" : $"{pStr}/{oStr}");
                    string l2Text = bothSame ? $"{polyNum * polyNum}" : "___";
                    string totalText = bothSame ? $"{zonaAArea + polyNum * polyNum} m²" : "___ m²";
                    string formula = $"Zona A = {zonaAArea} m²\nZona B (s × s)\ns = {sStr}\nL2 = {l2Text}\nTotal = {totalText}";
                    string hint = bothSame
                        ? "Mengecek panjang sisi s Zona B..."
                        : "ZONA B (atas): berdua berdiri di nilai sisi s!";
                    chalkboard.SetPromptDisplay(stepHeader, formula, hint);
                }
                return;
            }

            {
                string stepHeader = $"{phaseTitle} (LUAS)";
                string prodText = (polyNum > 0 && ollyNum > 0) ? $"{polyNum * ollyNum} m²" : "___ m²";
                string formula = $"{areaPromptFormula}\np = {pStr}, l = {oStr} -> Luas = {prodText}";
                string hint = "Isi Panjang (p) & Lebar (l), mesin hitung Luasnya!";
                chalkboard.SetPromptDisplay(stepHeader, formula, hint);
            }
        }

        private string BuildPerimeterFormulaLine(string aStr, string bStr, string resultStr)
        {
            switch (shapeType)
            {
                case PhaseShapeType.DualTrapezoid:
                    return $"K = Sisi Lurus + Sisi Miring\nK = {aStr} + {bStr} = {resultStr}";
                case PhaseShapeType.Trapezoid:
                    return $"K = (a+b) + (m1+m2)\nK = {aStr} + {bStr} = {resultStr}";
                case PhaseShapeType.LShape:
                    return $"K = Mendatar(Oranye) + Tegak(Biru)\nK = {aStr} + {bStr} = {resultStr}";
                case PhaseShapeType.Square:
                    return $"K = (s+s) + (s+s)\nK = {aStr} + {bStr} = {resultStr}";
                case PhaseShapeType.Rectangle:
                default:
                    return $"K = (p+p) + (l+l)\nK = {aStr} + {bStr} = {resultStr}";
            }
        }

        private static bool MatchesUnorderedPair(int p, int o, int expectedA, int expectedB)
        {
            return (p == expectedA && o == expectedB) || (p == expectedB && o == expectedA);
        }

        private string ComputePerimeterPreview(int a, int b)
        {
            return $"{a + b} m";
        }

        private void EvaluatePerimeterAnswer(int polyNum, int ollyNum)
        {
            bool isCorrect = MatchesUnorderedPair(polyNum, ollyNum, perimeterNumA, perimeterNumB);

            string pStr = $"<color=#FF69B4>{polyNum}</color>";
            string oStr = $"<color=#44EEFF>{ollyNum}</color>";
            int calcVal = polyNum + ollyNum;

            if (isCorrect)
            {
                _state = PhaseProgressState.AnimatingFence;
                if (paperGrid != null) paperGrid.SetLocked(true);
                if (gardenPlot != null)
                {
                    gardenPlot.RevealAllStakes();
                    gardenPlot.ApplyStageVisuals(_state, _areaSubStep);
                }

                string eq = BuildPerimeterFormulaLine(pStr, oStr, $"<color=#7CFF7C>{expectedPerimeterMeters} m</color>");
                chalkboard?.ShowCorrect(eq, "Benar! Pagar keliling segera dipasang!");

                OnPhaseStateChanged?.Invoke(this);

                if (gardenPlot != null)
                {
                    gardenPlot.PlayFenceBuildSequence(HandleFenceAnimationComplete);
                }
                else
                {
                    HandleFenceAnimationComplete();
                }
            }
            else
            {
                string eq = BuildPerimeterFormulaLine(pStr, oStr, $"<color=#FF7777>{calcVal} m</color>");
                string hint = shapeType == PhaseShapeType.DualTrapezoid
                    ? "Belum pas! Jumlahkan 4 sisi lurus luar & 2 sisi miring (patok kuning)!"
                    : (shapeType == PhaseShapeType.Trapezoid
                        ? "Belum pas! Trapesium: jumlahkan (Atas+Bawah) & kedua Sisi Miring!"
                        : (shapeType == PhaseShapeType.Square
                            ? "Belum pas! Persegi: jumlahkan s+s & s+s!"
                            : (shapeType == PhaseShapeType.LShape
                                ? "Belum pas! Jumlahkan 3 tepi ORANYE & 3 tepi BIRU di luar kebun!"
                                : "Belum pas! Jumlahkan (p+p) & (l+l) bersama temanmu!")));

                chalkboard?.ShowWrong(eq, hint);
                gardenPlot?.PulsePerimeterError();
                paperGrid?.RequireChangeFromCurrentPair();
            }
        }

        private void HandleFenceAnimationComplete()
        {
            _areaSubStep = 0;
            _state = PhaseProgressState.AreaStep;
            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.RequireChangeFromCurrentPair();
            }

            if (gardenPlot != null)
            {
                gardenPlot.ApplyStageVisuals(_state, _areaSubStep);
            }

            RefreshLiveChalkboardDisplay(
                paperGrid != null ? paperGrid.CurrentPolyNumber : 0,
                paperGrid != null ? paperGrid.CurrentOllyNumber : 0
            );

            OnPhaseStateChanged?.Invoke(this);
        }

        private void EvaluateAreaAnswer(int polyNum, int ollyNum)
        {
            if (shapeType == PhaseShapeType.Trapezoid || shapeType == PhaseShapeType.DualTrapezoid)
            {
                EvaluateTrapezoidAreaAnswer(polyNum, ollyNum, shapeType == PhaseShapeType.DualTrapezoid);
                return;
            }

            string pStr = $"<color=#FF69B4>{polyNum}</color>";
            string oStr = $"<color=#44EEFF>{ollyNum}</color>";

            if (hasSecondAreaSubStep)
            {
                if (_areaSubStep == 0)
                {
                    int targetProductA = areaNumA * areaNumB;
                    int productA = polyNum * ollyNum;
                    bool matchA = MatchesUnorderedPair(polyNum, ollyNum, areaNumA, areaNumB);

                    if (matchA)
                    {
                        _state = PhaseProgressState.AnimatingWater;
                        if (paperGrid != null) paperGrid.SetLocked(true);
                        if (gardenPlot != null) gardenPlot.ApplyStageVisuals(_state, _areaSubStep);

                        string eqZoneA = $"Zona A: p = {pStr}, l = {oStr}\nL1 = {polyNum} x {ollyNum} = <color=#7CFF7C>{targetProductA} m²</color>";
                        chalkboard?.ShowCorrect(eqZoneA, "Zona A pas 10 m²! Menyiram Zona A, lalu lanjut Zona B!");
                        OnPhaseStateChanged?.Invoke(this);

                        if (gardenPlot != null) gardenPlot.PlayWaterAndGrowZone(0, HandleZoneAWaterComplete);
                        else HandleZoneAWaterComplete();
                    }
                    else
                    {
                        string eqWrongA = $"Zona A: p = {pStr}, l = {oStr}\nL1 = <color=#FF7777>{productA} m²</color>";
                        string hintA = productA < targetProductA
                            ? $"Kurang besar! {productA} m² belum mencukupi Zona A!"
                            : (productA > targetProductA
                                ? $"Kebanyakan! {productA} m² melebihi Zona A!"
                                : "Hasil kali sama, cek lagi p & l Zona A (5 x 2)!");
                        chalkboard?.ShowWrong(eqWrongA, hintA);
                        gardenPlot?.PulsePerimeterError();
                        paperGrid?.RequireChangeFromCurrentPair();
                    }
                    return;
                }

                // Zona B (Persegi: s x s)
                int zonaAArea = areaNumA * areaNumB;
                int targetSide = secondaryAreaNumA;
                int targetProductB = secondaryAreaNumA * secondaryAreaNumB;

                if (polyNum != ollyNum)
                {
                    string eqDiff = $"Zona A = {zonaAArea} m²\nPoly = {pStr}, Olly = {oStr}\nAngka belum sama!";
                    chalkboard?.ShowWrong(eqDiff, "Berdua berdiri di nilai sisi (s) Zona B yang sama!");
                    paperGrid?.RequireChangeFromCurrentPair();
                    return;
                }

                int sVal = polyNum;
                int l2Val = sVal * sVal;
                if (sVal == targetSide)
                {
                    _state = PhaseProgressState.AnimatingWater;
                    if (paperGrid != null) paperGrid.SetLocked(true);
                    if (gardenPlot != null) gardenPlot.ApplyStageVisuals(_state, _areaSubStep);

                    int totalArea = zonaAArea + targetProductB;
                    string eqTotal = $"Zona B: s = <color=#7CFF7C>{sVal}</color> -> L2 = <color=#7CFF7C>{l2Val} m²</color>\nTotal = {zonaAArea} + {l2Val} = <color=#7CFF7C>{totalArea} m²</color>";
                    chalkboard?.ShowCorrect(eqTotal, areaSolvedPraise);
                    OnPhaseStateChanged?.Invoke(this);

                    if (gardenPlot != null) gardenPlot.PlayWaterAndGrowZone(1, HandleWaterAnimationComplete);
                    else HandleWaterAnimationComplete();
                }
                else
                {
                    string eqWrongB = $"Zona A = {zonaAArea} m²\ns = <color=#FF7777>{sVal}</color>\nL2 = <color=#FF7777>{l2Val} m²</color>";
                    string hintB = l2Val < targetProductB
                        ? $"Kurang besar! Hitung sisi persegi Zona B (s = {targetSide})!"
                        : $"Kebanyakan! Hitung sisi persegi Zona B (s = {targetSide})!";
                    chalkboard?.ShowWrong(eqWrongB, hintB);
                    gardenPlot?.PulsePerimeterError();
                    paperGrid?.RequireChangeFromCurrentPair();
                }
                return;
            }

            // Persegi Panjang (Fase 1: p & l)
            int targetProduct = areaNumA * areaNumB;
            int product = polyNum * ollyNum;
            bool pairMatches = MatchesUnorderedPair(polyNum, ollyNum, areaNumA, areaNumB);

            if (pairMatches && product == targetProduct)
            {
                _state = PhaseProgressState.AnimatingWater;
                if (paperGrid != null) paperGrid.SetLocked(true);
                if (gardenPlot != null) gardenPlot.ApplyStageVisuals(_state, _areaSubStep);

                string eqSingle = $"{areaPromptFormula}\np = {pStr}, l = {oStr} -> Luas = <color=#7CFF7C>{expectedAreaUnits} m²</color>";
                chalkboard?.ShowCorrect(eqSingle, areaSolvedPraise);
                OnPhaseStateChanged?.Invoke(this);

                if (gardenPlot != null) gardenPlot.PlayWaterAndGrowSequence(HandleWaterAnimationComplete);
                else HandleWaterAnimationComplete();
            }
            else
            {
                string eq = $"p = {pStr}, l = {oStr} -> Luas = <color=#FF7777>{product} m²</color>";
                string hint = product < targetProduct
                    ? $"Kurang besar! {product} m² belum mencukupi semua petak!"
                    : (product > targetProduct
                        ? $"Kebanyakan! {product} m² melebihi jumlah petak!"
                        : "Hasil kali sama, tapi cek lagi sisi Panjang & Lebarnya!");
                chalkboard?.ShowWrong(eq, hint);
                gardenPlot?.PulsePerimeterError();
                paperGrid?.RequireChangeFromCurrentPair();
            }
        }

        private void EvaluateTrapezoidAreaAnswer(int polyNum, int ollyNum, bool isDual)
        {
            string pStr = $"<color=#FF69B4>{polyNum}</color>";
            string oStr = $"<color=#44EEFF>{ollyNum}</color>";

            if (_areaSubStep == 0)
            {
                if (MatchesUnorderedPair(polyNum, ollyNum, areaNumA, areaNumB))
                {
                    _savedBaseA = areaNumA;
                    _savedBaseB = areaNumB;
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    string parenPart = FormatStage2ParenPart(_savedBaseA, _savedBaseB, isDual);
                    string stage2Expr = FormatStage2Expr(_savedBaseA, _savedBaseB, isDual);
                    int savedSum = _savedBaseA + _savedBaseB;
                    string eqAb = isDual
                        ? $"a = {_savedBaseA}, b = {_savedBaseB} tersimpan!\nLanjut: L = {stage2Expr}"
                        : $"a + b = {_savedBaseA} + {_savedBaseB} = {savedSum}\nLanjut: L = {stage2Expr}";
                    string praise = isDual
                        ? $"a & b tersimpan! Jawab {parenPart} & masukkan t!"
                        : $"a + b = {savedSum} tersimpan! Jawab {parenPart} & masukkan t!";
                    chalkboard?.ShowCorrect(eqAb, praise);
                    _subStepTransitionCoroutine = StartCoroutine(TransitionTrapezoidToHeightStepRoutine());
                }
                else
                {
                    string formulaLine = isDual ? "L = 2 x ((a + b) : 2) x t" : "L = ((a + b) : 2) x t";
                    string eqWrongAb = $"{formulaLine}\na = {pStr}, b = {oStr} -> Belum pas!";
                    string hintAb = isDual
                        ? "Tahap 1: hitung & isi Sisi Pendek (a) & Sisi Tengah (b)!"
                        : "Tahap 1: hitung & isi Sisi Atas (a) & Sisi Bawah (b)!";
                    chalkboard?.ShowWrong(eqWrongAb, hintAb);
                    gardenPlot?.PulsePerimeterError();
                    paperGrid?.RequireChangeFromCurrentPair();
                }
                return;
            }

            // Tahap 2/2: Satu pemain menjawab suku dari (a, b), pemain satunya mengisi Tinggi (t), lalu mesin hitung Luas
            int savedA = _savedBaseA > 0 ? _savedBaseA : areaNumA;
            int savedB = _savedBaseB > 0 ? _savedBaseB : areaNumB;
            int targetDerived = isDual ? (savedA + savedB) : ((savedA + savedB) / 2);

            if (MatchesUnorderedPair(polyNum, ollyNum, targetDerived, trapezoidHeightT))
            {
                _state = PhaseProgressState.AnimatingWater;
                if (paperGrid != null) paperGrid.SetLocked(true);
                if (gardenPlot != null) gardenPlot.ApplyStageVisuals(_state, _areaSubStep);

                bool polyTookDerived = polyNum == targetDerived;
                string derivedStr = polyTookDerived ? pStr : oStr;
                string heightStr = polyTookDerived ? oStr : pStr;
                int computedArea = targetDerived * trapezoidHeightT;
                string stage2Expr = FormatStage2Expr(savedA, savedB, isDual);
                string eqSolved = $"L = {stage2Expr} = {derivedStr} x {heightStr}\nLuas = <color=#7CFF7C>{computedArea} m²</color>";

                chalkboard?.ShowCorrect(eqSolved, areaSolvedPraise);
                OnPhaseStateChanged?.Invoke(this);

                if (gardenPlot != null) gardenPlot.PlayWaterAndGrowSequence(HandleWaterAnimationComplete);
                else HandleWaterAnimationComplete();
            }
            else
            {
                int attemptProd = polyNum * ollyNum;
                string parenPart = FormatStage2ParenPart(savedA, savedB, isDual);
                string stage2Expr = FormatStage2Expr(savedA, savedB, isDual);
                string eqWrongStage2 = $"L = {stage2Expr}\n{pStr} x {oStr} = <color=#FF7777>{attemptProd} m²</color>";

                bool hasDerived = polyNum == targetDerived || ollyNum == targetDerived;
                bool hasHeight = polyNum == trapezoidHeightT || ollyNum == trapezoidHeightT;

                string hintT = hasHeight && !hasDerived
                    ? $"t = {trapezoidHeightT} sudah pas! Temanmu jawab dalam kurung {parenPart}!"
                    : (hasDerived && !hasHeight
                        ? $"Hasil {parenPart} = {targetDerived} sudah pas! Temanmu masukkan t!"
                        : $"Belum pas! Satu jawab {parenPart}, temanmu masukkan t!");

                chalkboard?.ShowWrong(eqWrongStage2, hintT);
                gardenPlot?.PulsePerimeterError();
                paperGrid?.RequireChangeFromCurrentPair();
            }
        }

        private IEnumerator TransitionTrapezoidToHeightStepRoutine()
        {
            yield return new WaitForSeconds(0.9f);
            _subStepTransitionCoroutine = null;
            if (_state != PhaseProgressState.AreaStep) yield break;

            _areaSubStep = 1;
            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.RequireChangeFromCurrentPair();
            }

            if (gardenPlot != null)
            {
                gardenPlot.ApplyStageVisuals(_state, _areaSubStep);
            }

            RefreshLiveChalkboardDisplay(
                paperGrid != null ? paperGrid.CurrentPolyNumber : 0,
                paperGrid != null ? paperGrid.CurrentOllyNumber : 0
            );

            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandleZoneAWaterComplete()
        {
            _areaSubStep = 1;
            _state = PhaseProgressState.AreaStep;

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.RequireChangeFromCurrentPair();
            }

            if (gardenPlot != null)
            {
                gardenPlot.ApplyStageVisuals(_state, _areaSubStep);
            }

            RefreshLiveChalkboardDisplay(
                paperGrid != null ? paperGrid.CurrentPolyNumber : 0,
                paperGrid != null ? paperGrid.CurrentOllyNumber : 0
            );

            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandleWaterAnimationComplete()
        {
            _state = PhaseProgressState.Completed;
            if (gardenPlot != null)
            {
                gardenPlot.ApplyStageVisuals(_state, _areaSubStep);
            }
            OnPhaseStateChanged?.Invoke(this);
            OnPhaseCompleted?.Invoke(this);
        }
    }
}
