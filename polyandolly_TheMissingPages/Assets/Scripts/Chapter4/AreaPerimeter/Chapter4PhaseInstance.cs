using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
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
        Completed = 5
    }

    public enum PhaseShapeType
    {
        Rectangle = 0,
        Square = 1,
        LShape = 2,
        Trapezoid = 3,
        DualTrapezoid = 4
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

        private PhaseProgressState _state = PhaseProgressState.LockedByNpc;
        private bool _npcUnlocked;
        private int _areaSubStep;
        private int _savedBaseA;
        private int _savedBaseB;
        private Coroutine _subStepTransitionCoroutine;

        public int PhaseIndex => phaseIndex;
        public string PhaseTitle => phaseTitle;
        public PhaseShapeType ShapeType => shapeType;
        public PhaseProgressState CurrentState => _state;
        public bool IsNpcUnlocked => _npcUnlocked;
        public int AreaSubStep => _areaSubStep;
        public PaperNumberGrid PaperGrid => paperGrid;
        public ChalkboardController Chalkboard => chalkboard;
        public AnimatedGardenPlot GardenPlot => gardenPlot;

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
            int trapHeight = 5)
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
            }
        }

        private void UnbindListeners()
        {
            if (phaseNpc != null) phaseNpc.OnDialogClosed.RemoveListener(HandleNpcDialogClosed);
            if (paperGrid != null)
            {
                paperGrid.OnSelectionChanged -= HandlePaperSelectionChanged;
                paperGrid.OnSelectionSettled -= HandlePaperSelectionSettled;
            }
        }

        public void InitializeLockState()
        {
            StopSubStepTransition();
            _npcUnlocked = false;
            _areaSubStep = 0;
            _savedBaseA = 0;
            _savedBaseB = 0;
            _state = PhaseProgressState.LockedByNpc;

            if (paperGrid != null) paperGrid.SetLocked(true, true);
            if (chalkboard != null) chalkboard.SetLockedDisplay(phaseTitle, npcDisplayName);
            if (gardenPlot != null) gardenPlot.ResetToInitialState();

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
            _state = PhaseProgressState.PerimeterStep;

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

        private void HandlePaperSelectionChanged(int polyNum, int ollyNum)
        {
            if (_subStepTransitionCoroutine != null) return;
            if (_state != PhaseProgressState.PerimeterStep && _state != PhaseProgressState.AreaStep) return;
            RefreshLiveChalkboardDisplay(polyNum, ollyNum);
        }

        private void HandlePaperSelectionSettled(int polyNum, int ollyNum)
        {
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
                    string formula = $"Zona A = {zonaAArea} m² | Zona B (s x s)\ns = {sStr} -> L2 = {l2Text} | Total = {totalText}";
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
                    string eqDiff = $"Zona A = {zonaAArea} m² | Zona B (s x s)\nPoly={pStr} | Olly={oStr} -> Angka belum sama!";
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
                    string eqWrongB = $"Zona A = {zonaAArea} m² | s = <color=#FF7777>{sVal}</color>\nL2 = <color=#FF7777>{l2Val} m²</color>";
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
