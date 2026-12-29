using System;
using UnityEngine;
using PolyAndOlly.UI;
using Chapter4.AreaPerimeter;

namespace Chapter5.SurfaceVolume
{
    public enum Chapter5PhaseState
    {
        LockedByNpc = 0,
        SurfaceAreaStep = 1,
        AnimatingShell = 2,
        VolumeStep = 3,
        AnimatingFill = 4,
        Completed = 5,
        BladeAreaStep = 6,
        AnimatingBlades = 7
    }

    /// <summary>
    /// Mengatur satu pulau/fase di Chapter 5 Revisi (Bukit Kincir Angin Penggilingan):
    /// 1) Terkunci sampai pemain berbicara dengan NPC Penjaga Pulau (blueprint tersembunyi & keypad non-aktif).
    /// 2) Memilih 1 dari 3 preset ukuran secara acak dan memperbarui patok 3D di lapangan.
    /// 3) Tahap 1 (Luas Permukaan / Lp): membangun seluruh dinding luar beserta tutup atas semi-transparan (kertas kalkir).
    /// 4) Tahap 2 (Volume / V): mengisi ruang bagian dalam hingga penuh, mengunci tutup atas menjadi solid, dan menurunkan jembatan lipat / mengangkat gerbang mekanis.
    /// 5) Jika jawaban salah saat menekan ENTER, papan tulis memberi tanda silang merah + buzzer dan kotak jawaban otomatis ter-reset kosong.
    /// </summary>
    public class Chapter5PhaseInstance : MonoBehaviour
    {
        [Header("Phase Identity")]
        [SerializeField] private int phaseIndex = 0;
        [SerializeField] private string islandTitle = "Rumah Merpati Pos";
        [SerializeField] private string npcDisplayName = "Pak Petugas Bagas";
        [SerializeField] private Chapter5SolidType solidType = Chapter5SolidType.Cube;

        [Header("Scene References")]
        [SerializeField] private TutorialNpc phaseNpc;
        [SerializeField] private PaperNumberGrid paperGrid;
        [SerializeField] private ChalkboardController chalkboard;
        [SerializeField] private Chapter5SolidPlot solidPlot;
        [SerializeField] private Chapter5FoldingBridge exitBridgeOrGate;

        [Header("Random Seed Config")]
        [SerializeField] private bool singleFixedPreset = false;
        [SerializeField] private bool useFixedSeed = false;
        [SerializeField] private int randomSeed = 5051;

        [Header("Runtime Active Preset & Answers")]
        [SerializeField] private int activePresetIndex = 0;
        [SerializeField] private int dimA = 4;
        [SerializeField] private int dimB = 4;
        [SerializeField] private int dimC = 4;
        [SerializeField] private int dimH = 4;
        [SerializeField] private int bladeP = 6;
        [SerializeField] private int bladeL = 2;
        [SerializeField] private int expectedSurfaceArea = 96;
        [SerializeField] private int expectedVolume = 64;
        [SerializeField] private int expectedBladeArea = 12;

        [Header("Editable Chalkboard Text Overrides (Otomatis Terisi Default & Sinkron dengan TMP)")]
        [SerializeField] private string customLockedFeedback = "";
        [SerializeField] private string customStage1Header = "";
        [SerializeField] private string customStage2Header = "";
        [SerializeField] private string customStage3Header = "";
        [TextArea(2, 4)]
        [SerializeField] private string customStage1Formula = "";
        [TextArea(2, 4)]
        [SerializeField] private string customStage2Formula = "";
        [TextArea(2, 4)]
        [SerializeField] private string customStage3Formula = "";
        [TextArea(2, 3)]
        [SerializeField] private string customKeypadHint = "";
        [TextArea(2, 3)]
        [SerializeField] private string customWrongFeedback = "";
        [TextArea(2, 3)]
        [SerializeField] private string customSurfaceAreaPraise = "";
        [TextArea(2, 3)]
        [SerializeField] private string customVolumePraise = "";
        [TextArea(2, 3)]
        [SerializeField] private string customBladePraise = "";

        [HideInInspector] [SerializeField] private int lastPreviewMode = -1;
        [HideInInspector] [SerializeField] private string lastRenderedHeader = "";
        [HideInInspector] [SerializeField] private string lastRenderedFormula = "";
        [HideInInspector] [SerializeField] private string lastRenderedFeedback = "";

        private struct SolidPresetSpec
        {
            public int a;
            public int b;
            public int c;
            public int h;
            public int bladeP;
            public int bladeL;
            public int expectedLp;
            public int expectedV;
            public int expectedBladeArea;
        }

        // Fase 1 — Kubus (s)
        private static readonly SolidPresetSpec[] s_CubePresets =
        {
            new SolidPresetSpec { a = 4, b = 4, c = 4, h = 4, expectedLp = 96,  expectedV = 64  }, // Set A: s=4
            new SolidPresetSpec { a = 5, b = 5, c = 5, h = 5, expectedLp = 150, expectedV = 125 }, // Set B: s=5
            new SolidPresetSpec { a = 7, b = 7, c = 7, h = 7, expectedLp = 294, expectedV = 343 }, // Set C: s=7
        };

        // Fase 2 — Balok (p, l, t)
        private static readonly SolidPresetSpec[] s_CuboidPresets =
        {
            new SolidPresetSpec { a = 6,  b = 4, c = 0, h = 3, expectedLp = 108, expectedV = 72  }, // Set A: 6x4x3
            new SolidPresetSpec { a = 8,  b = 5, c = 0, h = 4, expectedLp = 184, expectedV = 160 }, // Set B: 8x5x4
            new SolidPresetSpec { a = 10, b = 4, c = 0, h = 5, expectedLp = 220, expectedV = 200 }, // Set C: 10x4x5
        };

        // Fase 2 — Tenda Kemah Penjelajah (Prisma Segitiga Sama Kaki: a, t_tri, s, tp)
        // Urutan terbalik: Tahap 1 = Volume (V), Tahap 2 = Luas Permukaan (Lp)
        private static readonly SolidPresetSpec[] s_PrismPresets =
        {
            new SolidPresetSpec { a = 6, b = 4, c = 5, h = 5, expectedLp = 104, expectedV = 60 }, // Set A: a=6, t△=4, s=5, tp=5
            new SolidPresetSpec { a = 6, b = 4, c = 5, h = 8, expectedLp = 152, expectedV = 96 }, // Set B: a=6, t△=4, s=5, tp=8
            new SolidPresetSpec { a = 8, b = 3, c = 5, h = 6, expectedLp = 132, expectedV = 72 }, // Set C: a=8, t△=3, s=5, tp=6
        };

        // Fase 3 — Menara Kincir Tabung (r, t) pi = 22/7 + Tahap 3 Baling-Baling Persegi Panjang (p, l)
        private static readonly SolidPresetSpec[] s_CylinderPresets =
        {
            new SolidPresetSpec { a = 7, b = 0, c = 0, h = 3,  bladeP = 6, bladeL = 2, expectedLp = 440, expectedV = 462,  expectedBladeArea = 12 }, // Set A: r=7, t=3, bilah 6x2
            new SolidPresetSpec { a = 7, b = 0, c = 0, h = 8,  bladeP = 8, bladeL = 3, expectedLp = 660, expectedV = 1232, expectedBladeArea = 24 }, // Set B: r=7, t=8, bilah 8x3
            new SolidPresetSpec { a = 7, b = 0, c = 0, h = 10, bladeP = 9, bladeL = 4, expectedLp = 748, expectedV = 1540, expectedBladeArea = 36 }, // Set C: r=7, t=10, bilah 9x4
        };

        private const string KeypadHintLine =
            "Injak angka 0-9 di kertas keypad, HAPUS untuk menghapus 1 digit, dan ENTER untuk memeriksa jawaban.";
        private const string WrongResetFeedbackLine =
            "Jawabanmu kurang tepat! Kotak jawaban di-reset kosong, ayo hitung ulang!";
        private const string StackedPiFraction = "22/7";

        private Chapter5PhaseState _state = Chapter5PhaseState.LockedByNpc;
        private bool _npcUnlocked;
        private string _typedInput = string.Empty;
        private System.Random _rng;

        public int PhaseIndex => phaseIndex;
        public string IslandTitle => islandTitle;
        public string NpcDisplayName => npcDisplayName;
        public Chapter5SolidType SolidType => solidType;
        public bool IsVolumeFirstOrder => solidType == Chapter5SolidType.TriangularPrism;
        public bool HasBladeStep => solidType == Chapter5SolidType.CylinderSilo;
        public Chapter5PhaseState CurrentState => _state;
        public bool IsNpcUnlocked => _npcUnlocked;
        public string TypedKeypadInput => _typedInput;
        public int ActivePresetIndex => activePresetIndex;
        public int DimA => dimA;
        public int DimB => dimB;
        public int DimC => dimC;
        public int DimH => dimH;
        public int BladeP => bladeP;
        public int BladeL => bladeL;
        public int ExpectedSurfaceArea => expectedSurfaceArea;
        public int ExpectedVolume => expectedVolume;
        public int ExpectedBladeArea => expectedBladeArea;
        public TutorialNpc PhaseNpc => phaseNpc;
        public PaperNumberGrid PaperGrid => paperGrid;
        public ChalkboardController Chalkboard => chalkboard;
        public Chapter5SolidPlot SolidPlot => solidPlot;
        public Chapter5FoldingBridge ExitBridgeOrGate => exitBridgeOrGate;

        public event Action<Chapter5PhaseInstance> OnPhaseStateChanged;
        public event Action<Chapter5PhaseInstance> OnPhaseCompleted;

        public void ConfigurePhase(
            int index,
            string title,
            string npcName,
            Chapter5SolidType type,
            TutorialNpc npc,
            PaperNumberGrid grid,
            ChalkboardController board,
            Chapter5SolidPlot plot,
            Chapter5FoldingBridge exitBridge)
        {
            phaseIndex = index;
            islandTitle = title;
            npcDisplayName = npcName;
            solidType = type;
            phaseNpc = npc;
            paperGrid = grid;
            chalkboard = board;
            solidPlot = plot;
            exitBridgeOrGate = exitBridge;
            ApplyPresetByIndex(0);
            PopulateDefaultEditableTextsIfEmpty();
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
            UnbindListeners();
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
                paperGrid.OnKeypadKeyPressed -= HandleKeypadKeyPressed;
                paperGrid.OnKeypadKeyPressed += HandleKeypadKeyPressed;
            }
        }

        private void UnbindListeners()
        {
            if (phaseNpc != null)
            {
                phaseNpc.OnDialogClosed.RemoveListener(HandleNpcDialogClosed);
            }

            if (paperGrid != null)
            {
                paperGrid.OnKeypadKeyPressed -= HandleKeypadKeyPressed;
            }
        }

        private System.Random GetOrCreateRng()
        {
            if (_rng == null)
            {
                int seed = useFixedSeed
                    ? (randomSeed + phaseIndex * 131)
                    : unchecked(Environment.TickCount * 397 ^ (GetHashCode() * 7919) ^ (phaseIndex * 1013));
                _rng = new System.Random(seed);
            }
            return _rng;
        }

        public void SetFixedRandomSeed(int seed)
        {
            useFixedSeed = true;
            randomSeed = seed;
            _rng = new System.Random(seed);
        }

        public void RollRandomPreset()
        {
            if (singleFixedPreset)
            {
                ApplyPresetByIndex(0);
                return;
            }
            SolidPresetSpec[] table = GetPresetTable();
            int idx = GetOrCreateRng().Next(0, table.Length);
            ApplyPresetByIndex(idx);
        }

        /// <summary>
        /// Berpindah ke preset lain yang berbeda dari <see cref="activePresetIndex"/> (dipakai saat jawaban salah).
        /// </summary>
        public void RollDifferentPreset()
        {
            if (singleFixedPreset)
            {
                return;
            }
            SolidPresetSpec[] table = GetPresetTable();
            if (table == null || table.Length <= 1)
            {
                return;
            }

            int offset = GetOrCreateRng().Next(0, table.Length - 1);
            int nextIdx = offset >= activePresetIndex ? offset + 1 : offset;
            ApplyPresetByIndex(nextIdx);
        }

        public void ApplyPresetByIndex(int presetIdx)
        {
            SolidPresetSpec[] table = GetPresetTable();
            activePresetIndex = Mathf.Clamp(presetIdx, 0, table.Length - 1);
            SolidPresetSpec spec = table[activePresetIndex];

            dimA = spec.a;
            dimB = spec.b;
            dimC = spec.c;
            dimH = spec.h;
            bladeP = spec.bladeP;
            bladeL = spec.bladeL;
            expectedSurfaceArea = spec.expectedLp;
            expectedVolume = spec.expectedV;
            expectedBladeArea = spec.expectedBladeArea;

            UpdateFieldStakeLabels();
        }

        private SolidPresetSpec[] GetPresetTable()
        {
            switch (solidType)
            {
                case Chapter5SolidType.Cube:
                    return s_CubePresets;
                case Chapter5SolidType.Cuboid:
                    return s_CuboidPresets;
                case Chapter5SolidType.TriangularPrism:
                    return s_PrismPresets;
                case Chapter5SolidType.CylinderSilo:
                default:
                    return s_CylinderPresets;
            }
        }

        private void UpdateFieldStakeLabels()
        {
            if (solidPlot == null) return;

            switch (solidType)
            {
                case Chapter5SolidType.Cube:
                    solidPlot.ApplyCubeStakeLabels(dimA);
                    break;
                case Chapter5SolidType.Cuboid:
                    solidPlot.ApplyCuboidStakeLabels(dimA, dimB, dimH);
                    break;
                case Chapter5SolidType.TriangularPrism:
                    solidPlot.ApplyPrismStakeLabels(dimA, dimB, dimC, dimH);
                    break;
                case Chapter5SolidType.CylinderSilo:
                    solidPlot.ApplyCylinderStakeLabels(dimA, dimH);
                    break;
            }
        }

        public void InitializeLockState()
        {
            _npcUnlocked = false;
            _typedInput = string.Empty;
            _state = Chapter5PhaseState.LockedByNpc;

            RollRandomPreset();

            if (paperGrid != null)
            {
                paperGrid.SetLocked(true, true);
            }

            if (solidPlot != null)
            {
                solidPlot.ResetToInitialWireframeState();
                UpdateFieldStakeLabels();
            }

            if (exitBridgeOrGate != null)
            {
                if (exitBridgeOrGate.StartAlwaysOpen)
                    exitBridgeOrGate.SetOpenImmediate();
                else
                    exitBridgeOrGate.ResetToClosedImmediate();
            }

            if (chalkboard != null)
            {
                chalkboard.SetBlueprintHiddenLockedDisplay(
                    islandTitle,
                    GetLockedFeedbackText());
            }

            OnPhaseStateChanged?.Invoke(this);
        }

        public void HandleNpcDialogClosed()
        {
            UnlockPhaseByNpc();
        }

        public void UnlockPhaseByNpc()
        {
            if (_npcUnlocked && _state != Chapter5PhaseState.LockedByNpc) return;

            _npcUnlocked = true;
            _typedInput = string.Empty;
            _state = IsVolumeFirstOrder
                ? Chapter5PhaseState.VolumeStep
                : Chapter5PhaseState.SurfaceAreaStep;

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers(true);
            }

            RefreshLiveChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        public void HandleKeypadKeyPressed(int keyCode)
        {
            if (!_npcUnlocked) return;
            if (_state != Chapter5PhaseState.SurfaceAreaStep &&
                _state != Chapter5PhaseState.VolumeStep &&
                _state != Chapter5PhaseState.BladeAreaStep)
                return;

            if (keyCode >= 0 && keyCode <= 9)
            {
                if (_typedInput.Length < 5)
                {
                    if (_typedInput == "0") _typedInput = keyCode.ToString();
                    else _typedInput += keyCode.ToString();
                    RefreshLiveChalkboard();
                }
            }
            else if (keyCode == PaperNumberTile.BackspaceKeyCode)
            {
                if (_typedInput.Length > 0)
                {
                    _typedInput = _typedInput.Substring(0, _typedInput.Length - 1);
                }
                RefreshLiveChalkboard();
            }
            else if (keyCode == PaperNumberTile.EnterKeyCode)
            {
                SubmitKeypadAnswer();
            }
        }

        private void SubmitKeypadAnswer()
        {
            if (string.IsNullOrEmpty(_typedInput))
            {
                return;
            }

            if (!int.TryParse(_typedInput, out int typedVal))
            {
                _typedInput = string.Empty;
                RefreshLiveChalkboard();
                return;
            }

            int lpStageIdx = IsVolumeFirstOrder ? 1 : 0;
            int vStageIdx = IsVolumeFirstOrder ? 0 : 1;

            if (_state == Chapter5PhaseState.SurfaceAreaStep)
            {
                if (typedVal == expectedSurfaceArea)
                {
                    string acceptedDigits = _typedInput;
                    _state = Chapter5PhaseState.AnimatingShell;
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    string unit = GetAreaUnit();
                    string okStatus = chalkboard != null && chalkboard.HasBlueprintAnswerBox
                        ? $"{BuildFormulaStatusLine(lpStageIdx, acceptedDigits)}\nStatus: <color=#126B2C><b>Benar!</b></color>"
                        : $"Benar!\n<b>{acceptedDigits} {unit}</b>";
                    chalkboard?.ShowBlueprintCorrect(
                        lpStageIdx,
                        acceptedDigits,
                        GetSurfaceAreaSolvedPraise(),
                        okStatus,
                        unit);
                    OnPhaseStateChanged?.Invoke(this);

                    if (solidPlot != null) solidPlot.PlayShellBuildSequence(HandleShellBuildComplete);
                    else HandleShellBuildComplete();
                }
                else
                {
                    HandleWrongKeypadAnswer(lpStageIdx);
                }
            }
            else if (_state == Chapter5PhaseState.VolumeStep)
            {
                if (typedVal == expectedVolume)
                {
                    string acceptedDigits = _typedInput;
                    _state = Chapter5PhaseState.AnimatingFill;
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    string unit = GetVolumeUnit();
                    string okStatus = chalkboard != null && chalkboard.HasBlueprintAnswerBox
                        ? $"{BuildFormulaStatusLine(vStageIdx, acceptedDigits)}\nStatus: <color=#126B2C><b>Benar!</b></color>"
                        : $"Benar!\n<b>{acceptedDigits} {unit}</b>";
                    chalkboard?.ShowBlueprintCorrect(
                        vStageIdx,
                        acceptedDigits,
                        GetVolumeSolvedPraise(),
                        okStatus,
                        unit);
                    OnPhaseStateChanged?.Invoke(this);

                    if (solidPlot != null) solidPlot.PlayVolumeFillSequence(HandleVolumeFillComplete);
                    else HandleVolumeFillComplete();
                }
                else
                {
                    HandleWrongKeypadAnswer(vStageIdx);
                }
            }
            else if (_state == Chapter5PhaseState.BladeAreaStep)
            {
                if (typedVal == expectedBladeArea)
                {
                    string acceptedDigits = _typedInput;
                    _state = Chapter5PhaseState.AnimatingBlades;
                    if (paperGrid != null) paperGrid.SetLocked(true);

                    string unit = GetAreaUnit();
                    string okStatus = chalkboard != null && chalkboard.HasBlueprintAnswerBox
                        ? $"{BuildFormulaStatusLine(2, acceptedDigits)}\nStatus: <color=#126B2C><b>Benar!</b></color>"
                        : $"Benar!\n<b>{acceptedDigits} {unit}</b>";
                    chalkboard?.ShowBlueprintCorrect(
                        2,
                        acceptedDigits,
                        GetBladeSolvedPraise(),
                        okStatus,
                        unit);
                    OnPhaseStateChanged?.Invoke(this);

                    if (solidPlot != null) solidPlot.PlayWindmillBladesMountSequence(HandleBladeMountComplete);
                    else HandleBladeMountComplete();
                }
                else
                {
                    HandleWrongKeypadAnswer(2);
                }
            }
        }

        private void HandleWrongKeypadAnswer(int stageIdx)
        {
            // Reset input, pindah ke preset lain, lalu perbarui patok dan papan tulis agar pemain menghitung preset baru.
            _typedInput = string.Empty;
            RollDifferentPreset();
            string wrongStatus = chalkboard != null && chalkboard.HasBlueprintAnswerBox
                ? $"{BuildFormulaStatusLine(stageIdx)}\nStatus: <color=#B81D24><b>Coba lagi!</b></color>"
                : BuildFormulaStatusLine(stageIdx);
            chalkboard?.ShowBlueprintWrong(
                stageIdx,
                "...",
                GetWrongFeedbackText(),
                wrongStatus,
                GetStageUnit(stageIdx));
            solidPlot?.PulsePlotError();
            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandleShellBuildComplete()
        {
            if (IsVolumeFirstOrder)
            {
                _state = Chapter5PhaseState.Completed;
                if (exitBridgeOrGate != null)
                {
                    exitBridgeOrGate.PlayOpenSequence();
                }
                OnPhaseStateChanged?.Invoke(this);
                OnPhaseCompleted?.Invoke(this);
                return;
            }

            _typedInput = string.Empty;
            _state = Chapter5PhaseState.VolumeStep;

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers(true);
            }

            RefreshLiveChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandleVolumeFillComplete()
        {
            if (IsVolumeFirstOrder)
            {
                _typedInput = string.Empty;
                _state = Chapter5PhaseState.SurfaceAreaStep;

                if (paperGrid != null)
                {
                    paperGrid.SetLocked(false);
                    paperGrid.ResetKeypadTrackers(true);
                }

                RefreshLiveChalkboard();
                OnPhaseStateChanged?.Invoke(this);
                return;
            }

            if (HasBladeStep)
            {
                _typedInput = string.Empty;
                _state = Chapter5PhaseState.BladeAreaStep;

                if (paperGrid != null)
                {
                    paperGrid.SetLocked(false);
                    paperGrid.ResetKeypadTrackers(true);
                }

                RefreshLiveChalkboard();
                OnPhaseStateChanged?.Invoke(this);
                return;
            }

            _state = Chapter5PhaseState.Completed;

            if (exitBridgeOrGate != null)
            {
                exitBridgeOrGate.PlayOpenSequence();
            }

            OnPhaseStateChanged?.Invoke(this);
            OnPhaseCompleted?.Invoke(this);
        }

        private void HandleBladeMountComplete()
        {
            _state = Chapter5PhaseState.Completed;

            if (exitBridgeOrGate != null)
            {
                exitBridgeOrGate.PlayOpenSequence();
            }

            OnPhaseStateChanged?.Invoke(this);
            OnPhaseCompleted?.Invoke(this);
        }

        public void RefreshLiveChalkboard(string customHint = null)
        {
            if (chalkboard == null) return;

            int stageIdx;
            if (IsVolumeFirstOrder)
            {
                stageIdx = (_state == Chapter5PhaseState.SurfaceAreaStep ||
                            _state == Chapter5PhaseState.AnimatingShell ||
                            _state == Chapter5PhaseState.Completed) ? 1 : 0;
            }
            else if (HasBladeStep &&
                     (_state == Chapter5PhaseState.BladeAreaStep ||
                      _state == Chapter5PhaseState.AnimatingBlades ||
                      _state == Chapter5PhaseState.Completed))
            {
                stageIdx = 2;
            }
            else
            {
                stageIdx = (_state == Chapter5PhaseState.VolumeStep ||
                            _state == Chapter5PhaseState.AnimatingFill ||
                            _state == Chapter5PhaseState.Completed) ? 1 : 0;
            }

            string header = BuildHeaderLine(stageIdx);
            string formulaLine = BuildFormulaStatusLine(stageIdx);
            string hint = customHint ?? GetKeypadHintText();

            chalkboard.SetBlueprintPromptDisplay(stageIdx, header, _typedInput, hint, formulaLine, GetStageUnit(stageIdx));
        }

        /// <summary>
        /// Mengisi seluruh field teks Inspector yang masih kosong dengan teks default aktif,
        /// sehingga user langsung melihat kalimat asli saat klik 'Edit Teks'.
        /// </summary>
        public bool PopulateDefaultEditableTextsIfEmpty()
        {
            bool changed = false;
            if (string.IsNullOrWhiteSpace(customLockedFeedback)) { customLockedFeedback = $"Bicara dengan {npcDisplayName} terlebih dulu!"; changed = true; }
            if (string.IsNullOrWhiteSpace(customStage1Header)) { customStage1Header = BuildDefaultHeaderLine(0); changed = true; }
            if (string.IsNullOrWhiteSpace(customStage2Header)) { customStage2Header = BuildDefaultHeaderLine(1); changed = true; }
            if (HasBladeStep && string.IsNullOrWhiteSpace(customStage3Header)) { customStage3Header = BuildDefaultHeaderLine(2); changed = true; }
            if (string.IsNullOrWhiteSpace(customStage1Formula)) { customStage1Formula = BuildDefaultFormulaTemplate(0); changed = true; }
            if (string.IsNullOrWhiteSpace(customStage2Formula)) { customStage2Formula = BuildDefaultFormulaTemplate(1); changed = true; }
            if (HasBladeStep && string.IsNullOrWhiteSpace(customStage3Formula)) { customStage3Formula = BuildDefaultFormulaTemplate(2); changed = true; }
            if (string.IsNullOrWhiteSpace(customKeypadHint)) { customKeypadHint = KeypadHintLine; changed = true; }
            if (string.IsNullOrWhiteSpace(customWrongFeedback)) { customWrongFeedback = WrongResetFeedbackLine; changed = true; }
            if (string.IsNullOrWhiteSpace(customSurfaceAreaPraise)) { customSurfaceAreaPraise = GetDefaultSurfaceAreaSolvedPraise(); changed = true; }
            if (string.IsNullOrWhiteSpace(customVolumePraise)) { customVolumePraise = GetDefaultVolumeSolvedPraise(); changed = true; }
            if (HasBladeStep && string.IsNullOrWhiteSpace(customBladePraise)) { customBladePraise = GetDefaultBladeSolvedPraise(); changed = true; }
            return changed;
        }

        [ContextMenu("Isi Ulang Semua Teks Default")]
        public void ResetAllEditableTextsToDefault()
        {
            customLockedFeedback = $"Bicara dengan {npcDisplayName} terlebih dulu!";
            customStage1Header = BuildDefaultHeaderLine(0);
            customStage2Header = BuildDefaultHeaderLine(1);
            customStage3Header = HasBladeStep ? BuildDefaultHeaderLine(2) : string.Empty;
            customStage1Formula = BuildDefaultFormulaTemplate(0);
            customStage2Formula = BuildDefaultFormulaTemplate(1);
            customStage3Formula = HasBladeStep ? BuildDefaultFormulaTemplate(2) : string.Empty;
            customKeypadHint = KeypadHintLine;
            customWrongFeedback = WrongResetFeedbackLine;
            customSurfaceAreaPraise = GetDefaultSurfaceAreaSolvedPraise();
            customVolumePraise = GetDefaultVolumeSolvedPraise();
            customBladePraise = HasBladeStep ? GetDefaultBladeSolvedPraise() : string.Empty;
            int mode = lastPreviewMode >= 0 ? lastPreviewMode : 1;
            ApplyEditModeChalkboardPreview(mode, activePresetIndex, syncTmpBeforeApply: false);
        }

        /// <summary>
        /// Menyinkronkan editan langsung pada TextMeshPro papan tulis (HeaderText/FormulaText/FeedbackText)
        /// ke field Chapter5PhaseInstance agar tidak pernah hilang saat pindah Set A/B/C, Tahap, atau Play Mode.
        /// </summary>
        public bool SyncManualTmpEditsIntoConfig()
        {
            bool changed = PopulateDefaultEditableTextsIfEmpty();
            if (chalkboard == null) return changed;

            // Jika scene belum memiliki snapshot baseline (migrasi pertama), tebak stage dari teks yang tampil
            if (lastPreviewMode < 0)
            {
                string f = chalkboard.CurrentFormulaText;
                if (f == "Terkunci" || f == "TERKUNCI")
                {
                    lastPreviewMode = 0;
                    lastRenderedHeader = islandTitle;
                    lastRenderedFormula = "Terkunci";
                    lastRenderedFeedback = GetLockedFeedbackText();
                }
                else
                {
                    int inferredStage = 0;
                    if (HasBladeStep && chalkboard.CurrentHeaderText == BuildDefaultHeaderLine(2))
                        inferredStage = 2;
                    else if (chalkboard.CurrentHeaderText == BuildDefaultHeaderLine(1))
                        inferredStage = 1;
                    lastPreviewMode = inferredStage == 2 ? 5 : (inferredStage == 1 ? 2 : 1);
                    lastRenderedHeader = BuildHeaderLine(inferredStage);
                    lastRenderedFormula = BuildFormulaStatusLine(inferredStage, string.Empty);
                    lastRenderedFeedback = GetKeypadHintText();
                }
            }

            string curHeader = chalkboard.CurrentHeaderText;
            string curFormula = chalkboard.CurrentFormulaText;
            string curFeedback = chalkboard.CurrentFeedbackText;

            switch (lastPreviewMode)
            {
                case 0: // Terkunci
                    if (!string.Equals(curHeader, lastRenderedHeader, StringComparison.Ordinal))
                    {
                        islandTitle = curHeader;
                        lastRenderedHeader = curHeader;
                        changed = true;
                    }
                    if (!string.Equals(curFeedback, lastRenderedFeedback, StringComparison.Ordinal))
                    {
                        customLockedFeedback = curFeedback;
                        lastRenderedFeedback = curFeedback;
                        changed = true;
                    }
                    break;

                case 1: // Tahap 1 Aktif
                    if (!string.Equals(curHeader, lastRenderedHeader, StringComparison.Ordinal))
                    {
                        customStage1Header = curHeader;
                        lastRenderedHeader = curHeader;
                        changed = true;
                    }
                    if (!string.Equals(curFormula, lastRenderedFormula, StringComparison.Ordinal))
                    {
                        customStage1Formula = ConvertRenderedFormulaToTemplate(curFormula);
                        lastRenderedFormula = curFormula;
                        changed = true;
                    }
                    if (!string.Equals(curFeedback, lastRenderedFeedback, StringComparison.Ordinal))
                    {
                        customKeypadHint = curFeedback;
                        lastRenderedFeedback = curFeedback;
                        changed = true;
                    }
                    break;

                case 2: // Tahap 2 Aktif
                    if (!string.Equals(curHeader, lastRenderedHeader, StringComparison.Ordinal))
                    {
                        customStage2Header = curHeader;
                        lastRenderedHeader = curHeader;
                        changed = true;
                    }
                    if (!string.Equals(curFormula, lastRenderedFormula, StringComparison.Ordinal))
                    {
                        customStage2Formula = ConvertRenderedFormulaToTemplate(curFormula);
                        lastRenderedFormula = curFormula;
                        changed = true;
                    }
                    if (!string.Equals(curFeedback, lastRenderedFeedback, StringComparison.Ordinal))
                    {
                        customKeypadHint = curFeedback;
                        lastRenderedFeedback = curFeedback;
                        changed = true;
                    }
                    break;

                case 3: // Jawaban Benar ✓
                    if (!string.Equals(curHeader, lastRenderedHeader, StringComparison.Ordinal))
                    {
                        customStage1Header = curHeader;
                        lastRenderedHeader = curHeader;
                        changed = true;
                    }
                    if (!string.Equals(curFeedback, lastRenderedFeedback, StringComparison.Ordinal))
                    {
                        if (IsVolumeFirstOrder) customVolumePraise = curFeedback;
                        else customSurfaceAreaPraise = curFeedback;
                        lastRenderedFeedback = curFeedback;
                        changed = true;
                    }
                    break;

                case 4: // Jawaban Salah ✗
                    if (!string.IsNullOrWhiteSpace(curHeader) && !string.Equals(curHeader, lastRenderedHeader, StringComparison.Ordinal))
                    {
                        customStage1Header = curHeader;
                        lastRenderedHeader = curHeader;
                        changed = true;
                    }
                    if (!string.Equals(curFormula, lastRenderedFormula, StringComparison.Ordinal))
                    {
                        customStage1Formula = ConvertRenderedFormulaToTemplate(curFormula);
                        lastRenderedFormula = curFormula;
                        changed = true;
                    }
                    if (!string.Equals(curFeedback, lastRenderedFeedback, StringComparison.Ordinal))
                    {
                        customWrongFeedback = curFeedback;
                        lastRenderedFeedback = curFeedback;
                        changed = true;
                    }
                    break;

                case 5: // Tahap 3 Aktif (Baling-Baling Kincir)
                    if (HasBladeStep)
                    {
                        if (!string.Equals(curHeader, lastRenderedHeader, StringComparison.Ordinal))
                        {
                            customStage3Header = curHeader;
                            lastRenderedHeader = curHeader;
                            changed = true;
                        }
                        if (!string.Equals(curFormula, lastRenderedFormula, StringComparison.Ordinal))
                        {
                            customStage3Formula = ConvertRenderedBladeFormulaToTemplate(curFormula, bladeP, bladeL);
                            lastRenderedFormula = curFormula;
                            changed = true;
                        }
                        if (!string.Equals(curFeedback, lastRenderedFeedback, StringComparison.Ordinal))
                        {
                            customKeypadHint = curFeedback;
                            lastRenderedFeedback = curFeedback;
                            changed = true;
                        }
                    }
                    break;
            }

            return changed;
        }

        private static string ConvertRenderedBladeFormulaToTemplate(string rendered, int pVal, int lVal)
        {
            string res = ConvertRenderedFormulaToTemplate(rendered);
            if (string.IsNullOrEmpty(res)) return res;
            if (!res.Contains("{1}") && pVal > 0)
            {
                res = System.Text.RegularExpressions.Regex.Replace(
                    res,
                    $@"(p\s*=\s*){pVal}\b",
                    "$1{1}",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }
            if (!res.Contains("{2}") && lVal > 0)
            {
                res = System.Text.RegularExpressions.Regex.Replace(
                    res,
                    $@"(l\s*=\s*){lVal}\b",
                    "$1{2}",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }
            return res;
        }

        private static string ConvertRenderedFormulaToTemplate(string rendered)
        {
            if (string.IsNullOrEmpty(rendered)) return string.Empty;
            if (rendered.Contains("{0}")) return rendered;
            if (rendered.Contains("<b>...</b>")) return rendered.Replace("<b>...</b>", "{0}");
            int dotsIdx = rendered.IndexOf("...", StringComparison.Ordinal);
            if (dotsIdx >= 0)
            {
                return rendered.Substring(0, dotsIdx) + "{0}" + rendered.Substring(dotsIdx + 3);
            }
            return rendered;
        }

        /// <summary>
        /// Helper khusus Edit Mode Inspect & Polish untuk meninjau seluruh status papan tulis
        /// (0 = Terkunci, 1 = Tahap 1 Aktif, 2 = Tahap 2 Aktif, 3 = Jawaban Benar ✓, 4 = Jawaban Salah ✗)
        /// tanpa menjalankan Coroutine atau Audio. Otomatis menyinkronkan editan TMP user lebih dulu.
        /// </summary>
        public void ApplyEditModeChalkboardPreview(int previewMode, int presetIndex = -1, bool syncTmpBeforeApply = true)
        {
            if (syncTmpBeforeApply)
            {
                SyncManualTmpEditsIntoConfig();
            }

            if (presetIndex >= 0)
            {
                ApplyPresetByIndex(presetIndex);
            }
            else
            {
                UpdateFieldStakeLabels();
            }

            if (chalkboard == null) return;

            switch (previewMode)
            {
                case 0: // Terkunci
                    chalkboard.SetBlueprintHiddenLockedDisplay(islandTitle, GetLockedFeedbackText());
                    break;

                case 1: // Tahap 1 Aktif
                    chalkboard.PreviewBlueprintMarkImmediate(
                        0,
                        BuildHeaderLine(0),
                        "...",
                        BuildFormulaStatusLine(0, string.Empty),
                        GetKeypadHintText(),
                        showCheckmark: false,
                        showCrossmark: false,
                        unitText: GetStageUnit(0));
                    break;

                case 2: // Tahap 2 Aktif
                    chalkboard.PreviewBlueprintMarkImmediate(
                        1,
                        BuildHeaderLine(1),
                        "...",
                        BuildFormulaStatusLine(1, string.Empty),
                        GetKeypadHintText(),
                        showCheckmark: false,
                        showCrossmark: false,
                        unitText: GetStageUnit(1));
                    break;

                case 3: // Jawaban Benar (✓) — tampilkan jawaban Tahap 1
                {
                    int answerVal = IsVolumeFirstOrder ? expectedVolume : expectedSurfaceArea;
                    string unit = GetStageUnit(0);
                    string praise = IsVolumeFirstOrder ? GetVolumeSolvedPraise() : GetSurfaceAreaSolvedPraise();
                    string okTxt = chalkboard.HasBlueprintAnswerBox
                        ? $"{BuildFormulaStatusLine(0, answerVal.ToString())}\nStatus: <color=#126B2C><b>Benar!</b></color>"
                        : $"Benar!\n<b>{answerVal} {unit}</b>";
                    chalkboard.PreviewBlueprintMarkImmediate(
                        0,
                        BuildHeaderLine(0),
                        answerVal.ToString(),
                        okTxt,
                        praise,
                        showCheckmark: true,
                        showCrossmark: false,
                        unitText: unit);
                    break;
                }

                case 4: // Jawaban Salah (✗)
                    chalkboard.PreviewBlueprintMarkImmediate(
                        0,
                        BuildHeaderLine(0),
                        "?",
                        BuildFormulaStatusLine(0, string.Empty),
                        GetWrongFeedbackText(),
                        showCheckmark: false,
                        showCrossmark: true,
                        unitText: GetStageUnit(0));
                    break;

                case 5: // Tahap 3 Aktif (khusus Fase 3 Kincir; Fase 1-2 fallback ke Tahap 2)
                {
                    int targetStage = HasBladeStep ? 2 : 1;
                    chalkboard.PreviewBlueprintMarkImmediate(
                        targetStage,
                        BuildHeaderLine(targetStage),
                        "...",
                        BuildFormulaStatusLine(targetStage, string.Empty),
                        GetKeypadHintText(),
                        showCheckmark: false,
                        showCrossmark: false,
                        unitText: GetStageUnit(targetStage));
                    break;
                }
            }

            lastPreviewMode = previewMode;
            lastRenderedHeader = chalkboard.CurrentHeaderText;
            lastRenderedFormula = chalkboard.CurrentFormulaText;
            lastRenderedFeedback = chalkboard.CurrentFeedbackText;
        }

        private string GetLockedFeedbackText()
        {
            return string.IsNullOrWhiteSpace(customLockedFeedback)
                ? $"Bicara dengan {npcDisplayName} terlebih dulu!"
                : customLockedFeedback;
        }

        private string GetKeypadHintText()
        {
            return string.IsNullOrWhiteSpace(customKeypadHint) ? KeypadHintLine : customKeypadHint;
        }

        private string GetWrongFeedbackText()
        {
            return string.IsNullOrWhiteSpace(customWrongFeedback) ? WrongResetFeedbackLine : customWrongFeedback;
        }

        private string BuildHeaderLine(int stageIdx)
        {
            if (stageIdx == 0 && !string.IsNullOrWhiteSpace(customStage1Header))
                return customStage1Header;
            if (stageIdx == 1 && !string.IsNullOrWhiteSpace(customStage2Header))
                return customStage2Header;
            if (stageIdx >= 2 && !string.IsNullOrWhiteSpace(customStage3Header))
                return customStage3Header;

            return BuildDefaultHeaderLine(stageIdx);
        }

        private string BuildDefaultHeaderLine(int stageIdx)
        {
            switch (solidType)
            {
                case Chapter5SolidType.Cube:
                    return stageIdx == 0
                        ? "Luas Permukaan Kubus"
                        : "Volume Kubus";
                case Chapter5SolidType.Cuboid:
                    return stageIdx == 0
                        ? "Luas Permukaan Balok"
                        : "Volume Balok";
                case Chapter5SolidType.TriangularPrism:
                    return stageIdx == 0
                        ? "Volume Prisma Segitiga"
                        : "Luas Permukaan Prisma Segitiga";
                case Chapter5SolidType.CylinderSilo:
                default:
                    if (stageIdx == 0) return "Luas Permukaan Tabung";
                    if (stageIdx == 1) return "Volume Tabung";
                    return "Luas Persegi Panjang";
            }
        }

        private string GetStageUnit(int stageIdx)
        {
            if (IsVolumeFirstOrder)
                return stageIdx == 0 ? GetVolumeUnit() : GetAreaUnit();
            if (stageIdx == 1 && !HasBladeStep)
                return GetVolumeUnit();
            if (stageIdx == 1 && HasBladeStep)
                return GetVolumeUnit();
            return GetAreaUnit();
        }

        private string BuildFormulaStatusLine(int stageIdx, string overrideInput = null)
        {
            string activeTyped = overrideInput != null ? overrideInput : _typedInput;
            string typedDisp = string.IsNullOrEmpty(activeTyped) ? "..." : $"<b>{activeTyped}</b>";

            string customTemplate = stageIdx == 0
                ? customStage1Formula
                : (stageIdx == 1 ? customStage2Formula : customStage3Formula);
            string template = !string.IsNullOrWhiteSpace(customTemplate)
                ? customTemplate
                : BuildDefaultFormulaTemplate(stageIdx);

            return template
                .Replace("{a}", dimA.ToString())
                .Replace("{t1}", dimB.ToString())
                .Replace("{b}", dimC.ToString())
                .Replace("{t2}", dimH.ToString())
                .Replace("{r}", dimA.ToString())
                .Replace("{t}", dimH.ToString())
                .Replace("{1}", bladeP.ToString())
                .Replace("{2}", bladeL.ToString())
                .Replace("{0}", typedDisp);
        }

        private string BuildDefaultFormulaTemplate(int stageIdx)
        {
            bool diketahuiOnly = chalkboard != null && chalkboard.HasBlueprintAnswerBox;
            switch (solidType)
            {
                case Chapter5SolidType.Cube:
                    if (diketahuiOnly)
                        return stageIdx == 0
                            ? $"Kubus:\ns = {dimA} m\nDitanya: Luas Permukaan"
                            : $"Kubus:\ns = {dimA} m\nDitanya: Volume (V)";
                    return stageIdx == 0
                        ? "Kubus:\nLp = 6 × s²\nJawaban: {0} m²"
                        : "Kubus:\nV = s³\nJawaban: {0} m³";

                case Chapter5SolidType.Cuboid:
                    if (diketahuiOnly)
                        return stageIdx == 0
                            ? $"Balok:\np = {dimA} m\nl = {dimB} m\nt = {dimH} m\nDitanya: Luas Permukaan"
                            : $"Balok:\np = {dimA} m\nl = {dimB} m\nt = {dimH} m\nDitanya: Volume (V)";
                    return stageIdx == 0
                        ? "Balok:\nLp = 2 × (p·l + p·t + l·t)\nJawaban: {0} m²"
                        : "Balok:\nV = p × l × t\nJawaban: {0} m³";

                case Chapter5SolidType.TriangularPrism:
                    if (diketahuiOnly)
                        return stageIdx == 0
                            ? $"Prisma Segitiga:\na = {dimA} m\nt1 = {dimB} m\nt2 = {dimH} m\nDitanya: Volume (V)"
                            : $"Prisma Segitiga:\na = {dimA} m,  b = {dimC} m\nt1 = {dimB} m,  t2 = {dimH} m\nDitanya: Luas Permukaan";
                    return stageIdx == 0
                        ? "Prisma Segitiga:\nV = (½ × a × t1) × t2\nJawaban: {0} m³"
                        : "Prisma Segitiga:\nLp = (2 × La) + (Ka × t2)\nLa = ½ × a × t1\nKa = a + b + b\nJawaban: {0} m²";

                case Chapter5SolidType.CylinderSilo:
                default:
                    if (diketahuiOnly)
                    {
                        if (stageIdx == 0)
                            return $"Tabung:\nr = {dimA} m\nt = {dimH} m\nπ = 22/7\nDitanya: Luas Permukaan";
                        if (stageIdx == 1)
                            return $"Tabung:\nr = {dimA} m\nt = {dimH} m\nπ = 22/7\nDitanya: Volume (V)";
                        return "Persegi Panjang:\np = {1} m\nl = {2} m\nDitanya: Luas (L)";
                    }
                    if (stageIdx == 0)
                        return "Tabung:\nLp = 2 × π × r × (r + t)\nπ = 22/7\nJawaban: {0} m²";
                    if (stageIdx == 1)
                        return "Tabung:\nV = π × r² × t\nπ = 22/7\nJawaban: {0} m³";
                    return "Persegi Panjang:\np = {1} m\nl = {2} m\nL = p × l\nJawaban: {0} m²";
            }
        }

        private string GetAreaUnit()
        {
            return "m²";
        }

        private string GetVolumeUnit()
        {
            return "m³";
        }

        private string GetSurfaceAreaSolvedPraise()
        {
            return string.IsNullOrWhiteSpace(customSurfaceAreaPraise)
                ? GetDefaultSurfaceAreaSolvedPraise()
                : customSurfaceAreaPraise;
        }

        private string GetDefaultSurfaceAreaSolvedPraise()
        {
            switch (solidType)
            {
                case Chapter5SolidType.Cube:
                    return "Benar! Keenam sisi kardus melipat membentuk Rumah Merpati Kubus!";
                case Chapter5SolidType.Cuboid:
                    return "Benar! Dinding bak balok dan tutup atas transparan segera dipasang!";
                case Chapter5SolidType.TriangularPrism:
                    return "Benar! Kain terpal membungkus tenda dan bendera berkibar gagah melawan angin!";
                case Chapter5SolidType.CylinderSilo:
                default:
                    return "Benar! Dinding menara kincir dan jendela mika transparan segera dibangun!";
            }
        }

        private string GetVolumeSolvedPraise()
        {
            return string.IsNullOrWhiteSpace(customVolumePraise)
                ? GetDefaultVolumeSolvedPraise()
                : customVolumePraise;
        }

        private string GetDefaultVolumeSolvedPraise()
        {
            switch (solidType)
            {
                case Chapter5SolidType.Cube:
                    return "Benar! Sarang jerami & merpati origami terisi penuh, ayo lanjut jelajahi Pulau 2!";
                case Chapter5SolidType.Cuboid:
                    return "Benar! Kincir mengisi bak dengan karung tepung!";
                case Chapter5SolidType.TriangularPrism:
                    return "Benar! Kerangka kayu tenda dan seluruh perbekalan di dalamnya segera muncul!";
                case Chapter5SolidType.CylinderSilo:
                default:
                    return "Benar! Mesin roda gigi & rumah rotor terakit! Sekarang hitung luas 1 baling-baling untuk memasang ke-4 bilahnya!";
            }
        }

        private string GetBladeSolvedPraise()
        {
            return string.IsNullOrWhiteSpace(customBladePraise)
                ? GetDefaultBladeSolvedPraise()
                : customBladePraise;
        }

        private static string GetDefaultBladeSolvedPraise()
        {
            return "Benar! 4 bilah baling-baling terpasang, kincir berputar kencang & mengalirkan daya ke Mesin Vacuum!";
        }
    }
}
