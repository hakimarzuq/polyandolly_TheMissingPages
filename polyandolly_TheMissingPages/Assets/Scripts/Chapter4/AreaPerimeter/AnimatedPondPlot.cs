using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Mengelola animasi 3D Kolam Ikan Segitiga (Fase 3):
    /// 0) Kondisi Awal: Pondasi dasar beton (ConcreteFloor) sudah ada sejak awal di dalam cekungan kolam.
    /// 1) Tahap Keliling: Mengukur keliling kolam (dinding belum dibangun dulu).
    /// 2) Tahap Balok Bata: Patok & contoh balok bata tampil; setelah hitungan bata benar (72 bata),
    ///    72 balok bata batu abu-abu/krem 2 lapis disusun menjadi dinding kolam (EmbEdge_0..2).
    /// 3) Tahap Luas: Membangun lantai kayu berbentuk bingkai segitiga berlubang (WoodenDeck) di sekeliling kolam,
    ///    lalu membuka kunci 2 pompa papercraft & selang.
    /// 4) Tahap Pompa Co-op (0% -> 100%): Kedua pemain melompat-lompat di atas 2 pompa hingga air liquid penuh 100%,
    ///    barulah 5 ikan papercraft muncul berenang menghadap ke depan.
    /// </summary>
    public class AnimatedPondPlot : MonoBehaviour
    {
        [Serializable]
        public class VariantRefs
        {
            public Transform variantRoot;
            public Transform dryBasinGroup;
            public Transform heightMarkersGroup;
            public Transform[] embankmentEdges;
            public Transform brickSample;
            public Transform concreteFloor;
            public Transform woodenDeck;
            public Transform pumpGroupRoot;
            public PondJumpPumpPad[] pumpPads;
            public Transform waterVolume;
            public Transform[] fishes;
            public Vector2[] swimLoopPoints;
        }

        [Header("Variant References")]
        [SerializeField] private VariantRefs sikuRefs = new VariantRefs();
        [SerializeField] private VariantRefs samaKakiRefs = new VariantRefs();

        [Header("Dimension Stakes")]
        [SerializeField] private GameObject sikuStakesRoot;
        [SerializeField] private GameObject samaKakiStakesRoot;
        [SerializeField] private TextMeshPro[] sikuStakeATexts;
        [SerializeField] private TextMeshPro[] sikuStakeTTexts;
        [SerializeField] private TextMeshPro[] sikuStakeCTexts;
        [SerializeField] private GameObject sikuBrickStakesRoot;
        [SerializeField] private TextMeshPro[] sikuBrickStakeTexts;
        [SerializeField] private GameObject sikuOuterStakesRoot;
        [SerializeField] private TextMeshPro[] sikuOuterStakeATexts;
        [SerializeField] private TextMeshPro[] sikuOuterStakeTTexts;
        [SerializeField] private TextMeshPro[] sikuOuterStakeCTexts;
        [SerializeField] private TextMeshPro[] samaKakiStakeATexts;
        [SerializeField] private TextMeshPro[] samaKakiStakeTTexts;
        [SerializeField] private TextMeshPro[] samaKakiStakeLeftSTexts;
        [SerializeField] private TextMeshPro[] samaKakiStakeRightSTexts;

        [Header("Water Progress Sign")]
        [SerializeField] private GameObject pumpProgressSignRoot;
        [SerializeField] private TextMeshPro pumpProgressLabel;

        [Header("Timing & Pumping")]
        [SerializeField] private float embankmentEdgeDuration = 0.28f;
        [SerializeField] private float deckBuildDuration = 0.55f;
        [SerializeField] private float waterRiseDistance = 0.72f;
        [SerializeField] private float waterSmoothSpeed = 3.8f;
        [SerializeField] private float fillPerJumpFraction = 0.10f; // 10% per pump jump -> 10 jumps to reach 100%
        [SerializeField] private float fishPopDuration = 0.34f;
        [SerializeField] private AudioSource audioSource;

        private readonly Dictionary<Transform, Vector3> _restPositions = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, Vector3> _restScales = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, Quaternion> _restRotations = new Dictionary<Transform, Quaternion>();

        private VariantRefs _activeVariant;
        private bool _isRightTriangle = true;
        private bool _isPumpingActive;
        private bool _waterFullTriggered;
        private float _targetWaterFraction;
        private float _displayedWaterFraction;
        private bool _fishesActive;
        private float _fishClock;
        private Coroutine _stageRoutine;

        public event Action<float> OnWaterProgressChanged;
        public event Action OnWaterFilledComplete;
        public event Action OnLockedPumpAttempted;

        public float TargetWaterFraction => _targetWaterFraction;
        public int WaterPercentInt => Mathf.Clamp(Mathf.RoundToInt(_targetWaterFraction * 100f), 0, 100);
        public bool IsPumpingActive => _isPumpingActive;
        public PondJumpPumpPad[] ActivePumpPads => _activeVariant?.pumpPads;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            CacheVariantTransforms(sikuRefs);
            CacheVariantTransforms(samaKakiRefs);
            EnsureDefaultSwimPaths();
            BindPumpEvents(sikuRefs);
            BindPumpEvents(samaKakiRefs);
        }

        private void OnDestroy()
        {
            UnbindPumpEvents(sikuRefs);
            UnbindPumpEvents(samaKakiRefs);
        }

        private void Update()
        {
            UpdateWaterSurfaceLevel();
            UpdateSwimmingFishes();
        }

        private void UpdateWaterSurfaceLevel()
        {
            if (_activeVariant == null || _activeVariant.waterVolume == null) return;

            if (_targetWaterFraction <= 0.001f)
            {
                if (_activeVariant.waterVolume.gameObject.activeSelf && !_fishesActive)
                {
                    _activeVariant.waterVolume.gameObject.SetActive(false);
                }
                return;
            }

            if (!_activeVariant.waterVolume.gameObject.activeSelf)
            {
                _activeVariant.waterVolume.gameObject.SetActive(true);
            }

            _displayedWaterFraction = Mathf.MoveTowards(_displayedWaterFraction, _targetWaterFraction, Time.deltaTime * waterSmoothSpeed * 0.45f);
            Vector3 restPos = GetRestPos(_activeVariant.waterVolume);
            Vector3 upLocal = _activeVariant.waterVolume.parent != null
                ? _activeVariant.waterVolume.parent.InverseTransformDirection(Vector3.up)
                : Vector3.up;
            Vector3 lowPos = restPos - upLocal * waterRiseDistance;
            _activeVariant.waterVolume.localPosition = Vector3.Lerp(lowPos, restPos, Mathf.Clamp01(_displayedWaterFraction));

            if (_isPumpingActive && !_waterFullTriggered && _targetWaterFraction >= 0.999f && _displayedWaterFraction >= 0.96f)
            {
                _waterFullTriggered = true;
                _isPumpingActive = false;
                SetVariantPumpsEnabled(_activeVariant, false, false);
                RefreshPumpProgressText();
                if (_stageRoutine != null) StopCoroutine(_stageRoutine);
                _stageRoutine = StartCoroutine(FishSpawnCompleteRoutine(_activeVariant));
            }
        }

        private void UpdateSwimmingFishes()
        {
            if (!_fishesActive || _activeVariant == null || _activeVariant.fishes == null)
                return;

            _fishClock += Time.deltaTime;
            Vector2[] pts = _activeVariant.swimLoopPoints;
            if (pts == null || pts.Length < 3)
                return;

            for (int i = 0; i < _activeVariant.fishes.Length; i++)
            {
                Transform fish = _activeVariant.fishes[i];
                if (fish == null || !fish.gameObject.activeSelf)
                    continue;

                float speed = 0.085f + (i % 3) * 0.018f;
                float phase = Mathf.Repeat(_fishClock * speed + i * 0.20f, 1.0f);
                EvaluateSmoothLoop(pts, phase, out Vector2 pos2D, out Vector2 dir2D);

                float orbitOffset = ((i % 2 == 0) ? 0.22f : -0.18f) + Mathf.Sin(_fishClock * 1.1f + i) * 0.08f;
                Vector2 perp = new Vector2(-dir2D.y, dir2D.x);
                Vector2 finalXY = pos2D + perp * orbitOffset;

                Vector3 restPos = GetRestPos(fish);
                float bob = Mathf.Sin(_fishClock * 2.2f + i * 1.4f) * 0.025f;
                fish.localPosition = new Vector3(finalXY.x, finalXY.y, restPos.z + bob);

                // With Blender snout flipped to -X -> Unity FBX +X forward, headingDeg steers nose strictly along dir2D!
                float headingDeg = Mathf.Atan2(dir2D.y, dir2D.x) * Mathf.Rad2Deg;
                float tailWagDeg = Mathf.Sin(_fishClock * 7.5f + i * 1.7f) * 9.0f;
                fish.localRotation = Quaternion.Euler(0f, 0f, headingDeg + tailWagDeg);
            }
        }

        public void ConfigureReferences(
            VariantRefs rightTriangleRefs,
            VariantRefs isoscelesRefs,
            GameObject sikuStakesParent,
            GameObject samaKakiStakesParent,
            TextMeshPro[] sikuATexts,
            TextMeshPro[] sikuTTexts,
            TextMeshPro[] sikuCTexts,
            TextMeshPro[] samaATexts,
            TextMeshPro[] samaTTexts,
            TextMeshPro[] samaLeftSTexts,
            TextMeshPro[] samaRightSTexts,
            GameObject progressSignRoot,
            TextMeshPro progressSignLabel,
            GameObject outerStakesParent = null,
            TextMeshPro[] outerATexts = null,
            TextMeshPro[] outerTTexts = null,
            GameObject brickStakesParent = null,
            TextMeshPro[] brickTexts = null,
            TextMeshPro[] outerCTexts = null)
        {
            UnbindPumpEvents(sikuRefs);
            UnbindPumpEvents(samaKakiRefs);

            sikuRefs = rightTriangleRefs;
            samaKakiRefs = isoscelesRefs;
            sikuStakesRoot = sikuStakesParent;
            samaKakiStakesRoot = samaKakiStakesParent;
            sikuStakeATexts = sikuATexts;
            sikuStakeTTexts = sikuTTexts;
            sikuStakeCTexts = sikuCTexts;
            sikuBrickStakesRoot = brickStakesParent;
            sikuBrickStakeTexts = brickTexts;
            sikuOuterStakesRoot = outerStakesParent;
            sikuOuterStakeATexts = outerATexts;
            sikuOuterStakeTTexts = outerTTexts;
            sikuOuterStakeCTexts = outerCTexts;
            samaKakiStakeATexts = samaATexts;
            samaKakiStakeTTexts = samaTTexts;
            samaKakiStakeLeftSTexts = samaLeftSTexts;
            samaKakiStakeRightSTexts = samaRightSTexts;
            pumpProgressSignRoot = progressSignRoot;
            pumpProgressLabel = progressSignLabel;

            CacheVariantTransforms(sikuRefs);
            CacheVariantTransforms(samaKakiRefs);
            EnsureDefaultSwimPaths();
            BindPumpEvents(sikuRefs);
            BindPumpEvents(samaKakiRefs);
            ApplyEditModePreview(true, false);
        }

        /// <summary>
        /// Mengatur pratinjau Edit Mode agar hanya menampilkan satu varian segitiga secara rapi tanpa bertumpuk
        /// dan tanpa menggeser transform rest FBX sebelum Play Mode berjalan.
        /// </summary>
        public void ApplyEditModePreview(bool isRightTriangle, bool fullCompletePreview = false)
        {
            SetVariantEditPreview(sikuRefs, isRightTriangle, fullCompletePreview);
            SetVariantEditPreview(samaKakiRefs, !isRightTriangle, fullCompletePreview);

            if (sikuStakesRoot != null) sikuStakesRoot.SetActive(isRightTriangle);
            if (sikuBrickStakesRoot != null) sikuBrickStakesRoot.SetActive(isRightTriangle);
            if (sikuOuterStakesRoot != null) sikuOuterStakesRoot.SetActive(isRightTriangle && fullCompletePreview);
            if (samaKakiStakesRoot != null) samaKakiStakesRoot.SetActive(!isRightTriangle);

            ApplyStakeLabel(sikuStakeATexts, "a<sub>1</sub>\n<size=140%>12 m</size>");
            ApplyStakeLabel(sikuStakeTTexts, "b<sub>1</sub>\n<size=140%>9 m</size>");
            ApplyStakeLabel(sikuStakeCTexts, "c<sub>1</sub>\n<size=140%>15 m</size>");
            ApplyStakeLabel(sikuBrickStakeTexts, "p: 50 cm\nl: 20 cm\nt: 20 cm");
            ApplyStakeLabel(sikuOuterStakeATexts, "a<sub>2</sub>\n<size=140%>16 m</size>");
            ApplyStakeLabel(sikuOuterStakeTTexts, "b<sub>2</sub>\n<size=140%>12 m</size>");
            ApplyStakeLabel(sikuOuterStakeCTexts, "c<sub>2</sub>\n<size=140%>20 m</size>");

            ApplyStakeLabel(samaKakiStakeATexts, "Alas (a)\n<size=140%>12 m</size>");
            ApplyStakeLabel(samaKakiStakeTTexts, "Tinggi Tengah (t)\n<size=135%>8 m</size>");
            ApplyStakeLabel(samaKakiStakeLeftSTexts, "Sisi Miring (s)\n<size=140%>10 m</size>");
            ApplyStakeLabel(samaKakiStakeRightSTexts, "Sisi Miring (s)\n<size=140%>10 m</size>");

            SetPumpSignText(fullCompletePreview ? 100 : 0, fullCompletePreview, fullCompletePreview);
        }

        private static void SetVariantEditPreview(VariantRefs v, bool variantActive, bool fullCompletePreview)
        {
            if (v == null) return;
            if (v.variantRoot != null) v.variantRoot.gameObject.SetActive(variantActive);
            if (v.dryBasinGroup != null) v.dryBasinGroup.gameObject.SetActive(true);
            if (v.heightMarkersGroup != null) v.heightMarkersGroup.gameObject.SetActive(true);

            if (v.embankmentEdges != null)
            {
                foreach (Transform edge in v.embankmentEdges)
                    if (edge != null) edge.gameObject.SetActive(fullCompletePreview);
            }

            if (v.brickSample != null) v.brickSample.gameObject.SetActive(variantActive);
            if (v.concreteFloor != null) v.concreteFloor.gameObject.SetActive(true);
            if (v.woodenDeck != null) v.woodenDeck.gameObject.SetActive(fullCompletePreview);
            if (v.pumpGroupRoot != null) v.pumpGroupRoot.gameObject.SetActive(true);
            SetVariantPumpsEnabled(v, false, false);
            if (v.waterVolume != null) v.waterVolume.gameObject.SetActive(fullCompletePreview);

            if (v.fishes != null)
            {
                foreach (Transform fish in v.fishes)
                    if (fish != null) fish.gameObject.SetActive(fullCompletePreview);
            }
        }

        private void BindPumpEvents(VariantRefs v)
        {
            if (v?.pumpPads == null) return;
            foreach (PondJumpPumpPad pad in v.pumpPads)
            {
                if (pad == null) continue;
                pad.OnPumpStomped -= HandlePumpStomped;
                pad.OnPumpStomped += HandlePumpStomped;
                pad.OnLockedPumpTouched -= HandleLockedPumpTouched;
                pad.OnLockedPumpTouched += HandleLockedPumpTouched;
            }
        }

        private void UnbindPumpEvents(VariantRefs v)
        {
            if (v?.pumpPads == null) return;
            foreach (PondJumpPumpPad pad in v.pumpPads)
            {
                if (pad == null) continue;
                pad.OnPumpStomped -= HandlePumpStomped;
                pad.OnLockedPumpTouched -= HandleLockedPumpTouched;
            }
        }

        private void HandleLockedPumpTouched(PondJumpPumpPad pad)
        {
            if (_isPumpingActive || _waterFullTriggered) return;
            OnLockedPumpAttempted?.Invoke();
        }

        private void HandlePumpStomped(PondJumpPumpPad pad)
        {
            if (!_isPumpingActive || _waterFullTriggered) return;

            _targetWaterFraction = Mathf.Clamp01(_targetWaterFraction + fillPerJumpFraction);
            if (Application.isPlaying)
            {
                float splashPitch = Mathf.Lerp(0.92f, 1.24f, _targetWaterFraction);
                PolyAndOlly.Audio.AudioManager.Library?.ch4PondFishSplash?.PlayAt(transform.position, 0.78f, splashPitch);
            }
            RefreshPumpProgressText();
            OnWaterProgressChanged?.Invoke(_targetWaterFraction);
        }

        public void TriggerBothPumpsStepForTest(int jumpsCount = 1)
        {
            if (!_isPumpingActive || _activeVariant?.pumpPads == null || _activeVariant.pumpPads.Length == 0)
                return;

            for (int j = 0; j < jumpsCount; j++)
            {
                PondJumpPumpPad pad = _activeVariant.pumpPads[j % _activeVariant.pumpPads.Length];
                pad?.ForceTriggerStomp();
            }
        }

        private static void ApplyStakeLabel(TextMeshPro[] labels, string msg)
        {
            if (labels == null) return;
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null) labels[i].text = msg;
            }
        }

        public void SetPresetVisual(bool isRightTriangle, int sideA, int sideT, int sideHypOrLeg, int outerA = 16, int outerT = 12)
        {
            _isRightTriangle = isRightTriangle;
            EnsureDefaultSwimPaths();
            CacheVariantTransforms(sikuRefs);
            CacheVariantTransforms(samaKakiRefs);

            if (sikuRefs?.variantRoot != null)
                sikuRefs.variantRoot.gameObject.SetActive(isRightTriangle);
            if (samaKakiRefs?.variantRoot != null)
                samaKakiRefs.variantRoot.gameObject.SetActive(!isRightTriangle);

            if (sikuStakesRoot != null) sikuStakesRoot.SetActive(isRightTriangle);
            if (samaKakiStakesRoot != null) samaKakiStakesRoot.SetActive(!isRightTriangle);

            _activeVariant = isRightTriangle ? sikuRefs : samaKakiRefs;

            if (isRightTriangle)
            {
                int outerHyp = Mathf.RoundToInt(Mathf.Sqrt(outerA * outerA + outerT * outerT));
                ApplyStakeLabel(sikuStakeATexts, $"a<sub>1</sub>\n<size=140%>{sideA} m</size>");
                ApplyStakeLabel(sikuStakeTTexts, $"b<sub>1</sub>\n<size=140%>{sideT} m</size>");
                ApplyStakeLabel(sikuStakeCTexts, $"c<sub>1</sub>\n<size=140%>{sideHypOrLeg} m</size>");
                ApplyStakeLabel(sikuBrickStakeTexts, "p: 50 cm\nl: 20 cm\nt: 20 cm");
                ApplyStakeLabel(sikuOuterStakeATexts, $"a<sub>2</sub>\n<size=140%>{outerA} m</size>");
                ApplyStakeLabel(sikuOuterStakeTTexts, $"b<sub>2</sub>\n<size=140%>{outerT} m</size>");
                ApplyStakeLabel(sikuOuterStakeCTexts, $"c<sub>2</sub>\n<size=140%>{outerHyp} m</size>");
            }
            else
            {
                ApplyStakeLabel(samaKakiStakeATexts, $"Alas (a)\n<size=140%>{sideA} m</size>");
                ApplyStakeLabel(samaKakiStakeTTexts, $"Tinggi Tengah (t)\n<size=135%>{sideT} m</size>");
                ApplyStakeLabel(samaKakiStakeLeftSTexts, $"Sisi Miring (s)\n<size=140%>{sideHypOrLeg} m</size>");
                ApplyStakeLabel(samaKakiStakeRightSTexts, $"Sisi Miring (s)\n<size=140%>{sideHypOrLeg} m</size>");
            }

            ResetToDryInitialState();
            SetBrickStakeVisible(true);
            SetOuterStakesVisible(false);
        }

        public void SetBrickStakeVisible(bool visible)
        {
            if (sikuBrickStakesRoot != null)
            {
                sikuBrickStakesRoot.SetActive(visible && _isRightTriangle);
            }
            if (_activeVariant != null && _activeVariant.brickSample != null)
            {
                _activeVariant.brickSample.gameObject.SetActive(visible);
            }
        }

        public void SetOuterStakesVisible(bool visible)
        {
            if (sikuOuterStakesRoot != null)
            {
                sikuOuterStakesRoot.SetActive(visible && _isRightTriangle);
            }
        }

        public void ResetToDryInitialState()
        {
            if (_stageRoutine != null) { StopCoroutine(_stageRoutine); _stageRoutine = null; }

            _isPumpingActive = false;
            _waterFullTriggered = false;
            _targetWaterFraction = 0f;
            _displayedWaterFraction = 0f;
            _fishesActive = false;
            _fishClock = 0f;

            ResetVariantInitial(sikuRefs);
            ResetVariantInitial(samaKakiRefs);

            if (pumpProgressSignRoot != null) pumpProgressSignRoot.SetActive(true);
            RefreshPumpProgressText();
        }

        public void PlayEmbankmentBuildAnimation(Action onComplete = null)
        {
            if (_activeVariant == null) { onComplete?.Invoke(); return; }
            if (_stageRoutine != null) StopCoroutine(_stageRoutine);
            _stageRoutine = StartCoroutine(EmbankmentSequenceRoutine(_activeVariant, onComplete));
        }

        public void PlayWoodenDeckBuildAnimation(Action onComplete = null)
        {
            if (_activeVariant == null) { onComplete?.Invoke(); return; }
            if (_stageRoutine != null) StopCoroutine(_stageRoutine);
            _stageRoutine = StartCoroutine(WoodenDeckAndPumpsRoutine(_activeVariant, onComplete));
        }

        public void PlayConcreteCastAndSpawnPumpsAnimation(Action onComplete = null) => PlayWoodenDeckBuildAnimation(onComplete);

        public void PulsePondError()
        {
            if (!Application.isPlaying) return;
            PlayAudioClip(Chapter4AudioSynth.GetChalkWrongClip(), 0.7f);
        }

        private void ResetVariantInitial(VariantRefs v)
        {
            if (v == null) return;

            if (v.dryBasinGroup != null) v.dryBasinGroup.gameObject.SetActive(true);
            if (v.heightMarkersGroup != null) v.heightMarkersGroup.gameObject.SetActive(true);

            if (v.embankmentEdges != null)
            {
                foreach (Transform edge in v.embankmentEdges)
                {
                    if (edge == null) continue;
                    edge.localPosition = GetRestPos(edge);
                    edge.localScale = GetRestScale(edge);
                    for (int c = 0; c < edge.childCount; c++)
                    {
                        Transform child = edge.GetChild(c);
                        child.localPosition = GetRestPos(child);
                        child.localScale = GetRestScale(child);
                        child.gameObject.SetActive(true);
                    }
                    edge.gameObject.SetActive(false);
                }
            }

            if (v.brickSample != null)
            {
                v.brickSample.localPosition = GetRestPos(v.brickSample);
                v.brickSample.localScale = GetRestScale(v.brickSample);
                v.brickSample.gameObject.SetActive(v == sikuRefs);
            }

            if (v.concreteFloor != null)
            {
                v.concreteFloor.localPosition = GetRestPos(v.concreteFloor);
                v.concreteFloor.localScale = GetRestScale(v.concreteFloor);
                v.concreteFloor.gameObject.SetActive(true);
            }

            if (v.woodenDeck != null)
            {
                v.woodenDeck.localPosition = GetRestPos(v.woodenDeck);
                v.woodenDeck.localScale = GetRestScale(v.woodenDeck);
                v.woodenDeck.gameObject.SetActive(false);
            }

            if (v.pumpGroupRoot != null)
            {
                v.pumpGroupRoot.localScale = GetRestScale(v.pumpGroupRoot);
                v.pumpGroupRoot.gameObject.SetActive(true);
            }
            SetVariantPumpsEnabled(v, false, v == _activeVariant);
            if (v.pumpPads != null)
            {
                foreach (PondJumpPumpPad pad in v.pumpPads)
                    if (pad != null) pad.ResetPumpVisual();
            }

            if (v.waterVolume != null)
            {
                Vector3 upLocal = v.waterVolume.parent != null
                    ? v.waterVolume.parent.InverseTransformDirection(Vector3.up)
                    : Vector3.up;
                v.waterVolume.localPosition = GetRestPos(v.waterVolume) - upLocal * waterRiseDistance;
                v.waterVolume.localScale = GetRestScale(v.waterVolume);
                v.waterVolume.gameObject.SetActive(false);
            }

            if (v.fishes != null)
            {
                foreach (Transform fish in v.fishes)
                {
                    if (fish == null) continue;
                    fish.localPosition = GetRestPos(fish);
                    fish.localRotation = GetRestRot(fish);
                    fish.localScale = GetRestScale(fish);
                    fish.gameObject.SetActive(false);
                }
            }
        }

        private static void SetVariantPumpsEnabled(VariantRefs v, bool enabled, bool allowLockedFeedback = false)
        {
            if (v?.pumpPads == null) return;
            foreach (PondJumpPumpPad pad in v.pumpPads)
            {
                if (pad == null) continue;
                pad.SetPumpingEnabled(enabled);
                pad.SetLockedFeedbackEnabled(allowLockedFeedback && !enabled);
            }
        }

        private void SetPumpSignText(int pct, bool pumpingActive, bool isComplete)
        {
            if (pumpProgressSignRoot != null && !pumpProgressSignRoot.activeSelf)
                pumpProgressSignRoot.SetActive(true);
            if (pumpProgressLabel == null) return;

            if (isComplete || pct >= 100)
                pumpProgressLabel.text = "<color=#7CFF7C>AIR KOLAM: 100%!</color>\nIkan Muncul & Gerbang Terbuka!";
            else if (!pumpingActive)
                pumpProgressLabel.text = "<color=#FFBE55>POMPA TERKUNCI!</color>\nBuat Lantai Kayu (Luas) Dulu!";
            else
                pumpProgressLabel.text = $"<color=#66E8FF>POMPA AIR: {pct}% / 100%</color>\nLompat di Atas 2 Pompa Biru!";
        }

        private void RefreshPumpProgressText()
        {
            SetPumpSignText(WaterPercentInt, _isPumpingActive, _waterFullTriggered);
        }

        private IEnumerator EmbankmentSequenceRoutine(VariantRefs v, Action onComplete)
        {
            if (v.embankmentEdges != null)
            {
                for (int i = 0; i < v.embankmentEdges.Length; i++)
                {
                    Transform edge = v.embankmentEdges[i];
                    if (edge == null) continue;

                    if (edge.childCount == 0)
                    {
                        PlayAudioClip(Chapter4AudioSynth.GetStonePlaceClip(), 0.72f);
                        yield return StartCoroutine(PopTransformRoutine(edge, embankmentEdgeDuration, 0.25f));
                        continue;
                    }

                    edge.gameObject.SetActive(true);
                    edge.localPosition = GetRestPos(edge);
                    edge.localScale = GetRestScale(edge);

                    var lowRow = new List<Transform>();
                    var topRow = new List<Transform>();
                    for (int c = 0; c < edge.childCount; c++)
                    {
                        Transform brick = edge.GetChild(c);
                        brick.gameObject.SetActive(false);
                        if (brick.name.IndexOf("_Top_", StringComparison.OrdinalIgnoreCase) >= 0) topRow.Add(brick);
                        else lowRow.Add(brick);
                    }

                    if (lowRow.Count > 0)
                    {
                        PlayAudioClip(Chapter4AudioSynth.GetStonePlaceClip(), 0.72f);
                        yield return StartCoroutine(PopBatchRoutine(lowRow, embankmentEdgeDuration * 0.65f, 0.14f));
                    }
                    if (topRow.Count > 0)
                    {
                        PlayAudioClip(Chapter4AudioSynth.GetStonePlaceClip(), 0.78f);
                        yield return StartCoroutine(PopBatchRoutine(topRow, embankmentEdgeDuration * 0.72f, 0.22f));
                    }
                }
            }
            _stageRoutine = null;
            onComplete?.Invoke();
        }

        private IEnumerator PopBatchRoutine(List<Transform> targets, float duration, float dropOffsetY)
        {
            if (targets == null || targets.Count == 0) yield break;
            int n = targets.Count;
            var restPositions = new Vector3[n];
            var restScales = new Vector3[n];
            var startPositions = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Transform t = targets[i];
                t.gameObject.SetActive(true);
                restPositions[i] = GetRestPos(t);
                restScales[i] = GetRestScale(t);
                Vector3 upLocal = t.parent != null ? t.parent.InverseTransformDirection(Vector3.up) : Vector3.up;
                startPositions[i] = restPositions[i] - upLocal * dropOffsetY;
                t.localPosition = startPositions[i];
                t.localScale = restScales[i] * 0.08f;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float overshoot = 1f + c3 * Mathf.Pow(u - 1f, 3f) + c1 * Mathf.Pow(u - 1f, 2f);
                for (int i = 0; i < n; i++)
                {
                    targets[i].localPosition = Vector3.Lerp(startPositions[i], restPositions[i], ease);
                    targets[i].localScale = restScales[i] * Mathf.Max(0.01f, overshoot);
                }
                yield return null;
            }
            for (int i = 0; i < n; i++)
            {
                targets[i].localPosition = restPositions[i];
                targets[i].localScale = restScales[i];
            }
        }

        private IEnumerator WoodenDeckAndPumpsRoutine(VariantRefs v, Action onComplete)
        {
            if (v.embankmentEdges != null)
            {
                foreach (Transform edge in v.embankmentEdges)
                {
                    if (edge != null && !edge.gameObject.activeSelf)
                    {
                        edge.gameObject.SetActive(true);
                        edge.localPosition = GetRestPos(edge);
                        edge.localScale = GetRestScale(edge);
                    }
                }
            }

            if (v.concreteFloor != null && !v.concreteFloor.gameObject.activeSelf)
            {
                v.concreteFloor.gameObject.SetActive(true);
                v.concreteFloor.localPosition = GetRestPos(v.concreteFloor);
                v.concreteFloor.localScale = GetRestScale(v.concreteFloor);
            }

            // 1. Bangun lantai kayu berbentuk cincin segitiga berlubang di sekeliling kolam
            if (v.woodenDeck != null)
            {
                PlayAudioClip(Chapter4AudioSynth.GetFencePopClip(), 0.82f);
                yield return StartCoroutine(PopTransformRoutine(v.woodenDeck, deckBuildDuration, 0.16f));
            }

            // 2. Unlock the 2 already-placed cardboard jump-pumps & hoses + water gauge sign
            if (v.pumpGroupRoot != null)
            {
                v.pumpGroupRoot.gameObject.SetActive(true);
                v.pumpGroupRoot.localScale = GetRestScale(v.pumpGroupRoot);
                PlayAudioClip(Chapter4AudioSynth.GetFencePopClip(), 0.78f);
                yield return new WaitForSeconds(0.18f);
            }

            _targetWaterFraction = 0f;
            _displayedWaterFraction = 0f;
            _waterFullTriggered = false;
            _isPumpingActive = true;
            SetVariantPumpsEnabled(v, true, false);

            if (pumpProgressSignRoot != null)
            {
                pumpProgressSignRoot.SetActive(true);
                RefreshPumpProgressText();
            }

            _stageRoutine = null;
            onComplete?.Invoke();
        }

        private IEnumerator FishSpawnCompleteRoutine(VariantRefs v)
        {
            // Ensure water rests cleanly at 100%
            if (v.waterVolume != null)
            {
                v.waterVolume.gameObject.SetActive(true);
                v.waterVolume.localPosition = GetRestPos(v.waterVolume);
            }

            PlayAudioClip(Chapter4AudioSynth.GetPhaseCompleteClip(), 0.82f);
            _fishesActive = true;
            if (v.fishes != null)
            {
                for (int i = 0; i < v.fishes.Length; i++)
                {
                    Transform fish = v.fishes[i];
                    if (fish == null) continue;
                    StartCoroutine(PopScaleOnlyRoutine(fish, fishPopDuration));
                    yield return new WaitForSeconds(0.08f);
                }
            }

            _stageRoutine = null;
            OnWaterFilledComplete?.Invoke();
        }

        private void PlayAudioClip(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(clip, volume);
            }
        }

        private IEnumerator PopTransformRoutine(Transform target, float duration, float dropOffsetY)
        {
            Vector3 restPos = GetRestPos(target);
            Vector3 restScale = GetRestScale(target);
            Vector3 upLocal = target.parent != null ? target.parent.InverseTransformDirection(Vector3.up) : Vector3.up;
            Vector3 startPos = restPos - upLocal * dropOffsetY;

            target.gameObject.SetActive(true);
            target.localPosition = startPos;
            target.localScale = restScale * 0.05f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float overshoot = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                target.localPosition = Vector3.LerpUnclamped(startPos, restPos, Mathf.Clamp01(t * 1.15f));
                target.localScale = restScale * Mathf.Max(0.01f, overshoot);
                yield return null;
            }

            target.localPosition = restPos;
            target.localScale = restScale;
        }

        private IEnumerator PopScaleOnlyRoutine(Transform target, float duration)
        {
            Vector3 restScale = GetRestScale(target);
            target.gameObject.SetActive(true);
            target.localScale = restScale * 0.05f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float overshoot = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                target.localScale = restScale * Mathf.Max(0.01f, overshoot);
                yield return null;
            }
            target.localScale = restScale;
        }

        private void CacheVariantTransforms(VariantRefs v)
        {
            if (v == null) return;
            CacheTransform(v.concreteFloor);
            CacheTransform(v.woodenDeck);
            CacheTransform(v.brickSample);
            CacheTransform(v.pumpGroupRoot);
            CacheTransform(v.waterVolume);

            if (v.embankmentEdges != null)
            {
                foreach (Transform t in v.embankmentEdges)
                {
                    CacheTransform(t);
                    if (t != null)
                    {
                        for (int c = 0; c < t.childCount; c++) CacheTransform(t.GetChild(c));
                    }
                }
            }
            if (v.fishes != null)
            {
                foreach (Transform t in v.fishes) CacheTransform(t);
            }
        }

        private void CacheTransform(Transform t)
        {
            if (t == null || _restPositions.ContainsKey(t)) return;
            _restPositions[t] = t.localPosition;
            _restScales[t] = t.localScale;
            _restRotations[t] = t.localRotation;
        }

        private Vector3 GetRestPos(Transform t) => _restPositions.TryGetValue(t, out Vector3 p) ? p : t.localPosition;
        private Vector3 GetRestScale(Transform t) => _restScales.TryGetValue(t, out Vector3 s) ? s : t.localScale;
        private Quaternion GetRestRot(Transform t) => _restRotations.TryGetValue(t, out Quaternion r) ? r : t.localRotation;

        private void EnsureDefaultSwimPaths()
        {
            if (sikuRefs != null && (sikuRefs.swimLoopPoints == null || sikuRefs.swimLoopPoints.Length < 3))
            {
                // Clean safe inset triangle loop inside Pond_Siku
                sikuRefs.swimLoopPoints = new[]
                {
                    new Vector2(-2.45f,  2.10f),
                    new Vector2( 0.35f,  2.10f),
                    new Vector2( 1.25f,  1.65f),
                    new Vector2(-0.55f,  0.10f),
                    new Vector2(-2.45f, -0.75f),
                    new Vector2(-2.65f,  0.75f),
                };
            }

            if (samaKakiRefs != null && (samaKakiRefs.swimLoopPoints == null || samaKakiRefs.swimLoopPoints.Length < 3))
            {
                samaKakiRefs.swimLoopPoints = new[]
                {
                    new Vector2(-2.45f,  2.15f),
                    new Vector2( 0.00f,  2.25f),
                    new Vector2( 2.45f,  2.15f),
                    new Vector2( 1.25f,  0.15f),
                    new Vector2( 0.00f, -1.25f),
                    new Vector2(-1.25f,  0.15f),
                };
            }
        }

        private static void EvaluateSmoothLoop(Vector2[] pts, float normalizedT, out Vector2 pos, out Vector2 dir)
        {
            int count = pts.Length;
            float scaled = normalizedT * count;
            int idx = Mathf.FloorToInt(scaled) % count;
            float u = scaled - Mathf.Floor(scaled);

            Vector2 p0 = pts[(idx - 1 + count) % count];
            Vector2 p1 = pts[idx];
            Vector2 p2 = pts[(idx + 1) % count];
            Vector2 p3 = pts[(idx + 2) % count];

            float u2 = u * u;
            float u3 = u2 * u;

            pos = 0.5f * (
                (2f * p1)
                + (-p0 + p2) * u
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * u3
            );

            Vector2 tangent = 0.5f * (
                (-p0 + p2)
                + 2f * (2f * p0 - 5f * p1 + 4f * p2 - p3) * u
                + 3f * (-p0 + 3f * p1 - 3f * p2 + p3) * u2
            );
            dir = tangent.sqrMagnitude > 1e-6f ? tangent.normalized : (p2 - p1).normalized;
        }

#if UNITY_EDITOR
        [ContextMenu("Preview Edit Mode/Siku-Siku (Awal Kering + Pompa Terkunci)")]
        private void EditorPreviewSikuDry() => RunEditorPreview(true, false);

        [ContextMenu("Preview Edit Mode/Siku-Siku (Lengkap + Air + Ikan)")]
        private void EditorPreviewSikuFull() => RunEditorPreview(true, true);

        [ContextMenu("Preview Edit Mode/Sama Kaki (Awal Kering + Pompa Terkunci)")]
        private void EditorPreviewSamaKakiDry() => RunEditorPreview(false, false);

        [ContextMenu("Preview Edit Mode/Sama Kaki (Lengkap + Air + Ikan)")]
        private void EditorPreviewSamaKakiFull() => RunEditorPreview(false, true);

        private void RunEditorPreview(bool isRightTriangle, bool fullComplete)
        {
            if (Application.isPlaying) return;
            ApplyEditModePreview(isRightTriangle, fullComplete);
            UnityEditor.EditorUtility.SetDirty(this);
            if (gameObject.scene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
        }
#endif
    }
}
