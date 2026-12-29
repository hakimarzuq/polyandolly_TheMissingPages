using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Lahan Kebun 3D interaktif yang dapat berbentuk Persegi Panjang, Persegi, maupun Bentuk Gabungan L.
    /// Mendukung animasi pemasangan pagar satu per satu (Keliling) dan penyiraman + pertumbuhan tanaman satu per satu (Luas).
    /// </summary>
    public class AnimatedGardenPlot : MonoBehaviour
    {
        [Serializable]
        public struct GardenCellRef
        {
            public Vector2Int gridCoord;
            public int zoneIndex;
            public float areaWeight;
            public Renderer soilRenderer;
            public Renderer borderRenderer;
            public Transform drySprout;
            public Transform grownCrop;
        }

        [Serializable]
        public struct DimensionStakeRef
        {
            public TextMeshPro labelText;
            public string hiddenText;
            public string revealedText;
            public bool startsRevealed;
        }

        [Header("Materials")]
        [SerializeField] private Material drySoilMat;
        [SerializeField] private Material wetSoilMat;
        [SerializeField] private Material gridBorderNormalMat;
        [SerializeField] private Material gridBorderZoneBMat;
        [SerializeField] private Material gridBorderErrorMat;

        [Header("Stage Clue & Zone Clarity (Fase 2 & Fase 3)")]
        [SerializeField] private Material gridBorderActiveMat;
        [SerializeField] private Material gridBorderDimmedMat;
        [SerializeField] private GameObject perimeterGuidesRoot;
        [SerializeField] private GameObject zoneABanner;
        [SerializeField] private GameObject zoneBBanner;
        [SerializeField] private GameObject heightGuideRoot;

        [Header("Generated Visual References")]
        [SerializeField] private List<GardenCellRef> cells = new List<GardenCellRef>();
        [SerializeField] private List<Transform> orderedFenceSegments = new List<Transform>();
        [SerializeField] private List<Transform> cornerPosts = new List<Transform>();
        [SerializeField] private List<DimensionStakeRef> dimensionStakes = new List<DimensionStakeRef>();
        [SerializeField] private TextMeshPro progressFloatingText;

        [Header("Animation Timing")]
        [SerializeField] private float fenceInterval = 0.085f;
        [SerializeField] private float fencePopDuration = 0.24f;
        [SerializeField] private float waterInterval = 0.08f;
        [SerializeField] private float waterGrowDuration = 0.30f;

        [Header("Dynamic Rectangular Grid Pool (Fase 1 Acak)")]
        [SerializeField] private bool isDynamicRectangularPlot = false;
        [SerializeField] private bool hidePlantsBeforeAreaSolved = true;
        [SerializeField] private float dynamicCellSize = 2.55f;
        [SerializeField] private int activeWidth = 5;
        [SerializeField] private int activeHeight = 5;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private bool _fencesBuilt;
        private bool _budsRevealed;
        private bool _cropsGrown;
        private Coroutine _activeRoutine;
        private PhaseProgressState _focusState = PhaseProgressState.LockedByNpc;
        private int _focusAreaSubStep = 0;

        public int CellCount => cells != null ? cells.Count : 0;
        public int ActiveWidth => activeWidth;
        public int ActiveHeight => activeHeight;
        public bool IsDynamicRectangularPlot => isDynamicRectangularPlot;
        public int FenceSegmentCount => isDynamicRectangularPlot
            ? Mathf.Min(orderedFenceSegments != null ? orderedFenceSegments.Count : 0, 2 * (activeWidth + activeHeight))
            : (orderedFenceSegments != null ? orderedFenceSegments.Count : 0);
        public bool FencesBuilt => _fencesBuilt;
        public bool CropsGrown => _cropsGrown;

        public void ConfigureReferences(
            Material dryMat,
            Material wetMat,
            Material borderNormalMat,
            Material borderZoneBMat,
            Material borderErrorMat,
            List<GardenCellRef> cellRefs,
            List<Transform> fences,
            List<Transform> posts,
            List<DimensionStakeRef> stakes,
            TextMeshPro floatingText)
        {
            drySoilMat = dryMat;
            wetSoilMat = wetMat;
            gridBorderNormalMat = borderNormalMat;
            gridBorderZoneBMat = borderZoneBMat;
            gridBorderErrorMat = borderErrorMat;
            cells = cellRefs ?? new List<GardenCellRef>();
            orderedFenceSegments = fences ?? new List<Transform>();
            cornerPosts = posts ?? new List<Transform>();
            dimensionStakes = stakes ?? new List<DimensionStakeRef>();
            progressFloatingText = floatingText;
            ResetToInitialState();
        }

        public void ConfigureClarityGuides(
            Material activeMat,
            Material dimmedMat,
            GameObject perimGuides,
            GameObject bannerA,
            GameObject bannerB,
            GameObject heightGuide)
        {
            gridBorderActiveMat = activeMat;
            gridBorderDimmedMat = dimmedMat;
            perimeterGuidesRoot = perimGuides;
            zoneABanner = bannerA;
            zoneBBanner = bannerB;
            heightGuideRoot = heightGuide;
            ApplyStageVisuals(_focusState, _focusAreaSubStep);
        }

        public void ConfigureDynamicPool(bool enabled, float cellSize, int defaultWidth, int defaultHeight)
        {
            isDynamicRectangularPlot = enabled;
            dynamicCellSize = cellSize;
            activeWidth = Mathf.Max(1, defaultWidth);
            activeHeight = Mathf.Max(1, defaultHeight);
            if (isDynamicRectangularPlot)
            {
                ApplyDynamicGridSize(activeWidth, activeHeight, false);
            }
        }

        private bool IsCellInActiveBounds(GardenCellRef cell)
        {
            if (!isDynamicRectangularPlot) return true;
            return cell.gridCoord.x >= 0 && cell.gridCoord.x < activeWidth &&
                   cell.gridCoord.y >= 0 && cell.gridCoord.y < activeHeight;
        }

        /// <summary>
        /// Mengatur ulang ukuran kebun persegi/persegi panjang secara dinamis dari pool 8x8,
        /// menyusun ulang pagar keliling & tiang sudut, serta menentukan apakah pagar sudah terpasang sejak awal tahap.
        /// </summary>
        public void ApplyDynamicGridSize(
            int widthX,
            int heightZ,
            bool fencesAlreadyBuilt,
            string bottomStakeText = null,
            string rightStakeText = null)
        {
            if (!isDynamicRectangularPlot) return;

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            activeWidth = Mathf.Max(1, widthX);
            activeHeight = Mathf.Max(1, heightZ);
            _fencesBuilt = fencesAlreadyBuilt;
            _cropsGrown = false;

            if (cells != null)
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    GardenCellRef c = cells[i];
                    bool inside = IsCellInActiveBounds(c);
                    Transform cellRoot = c.borderRenderer != null ? c.borderRenderer.transform.parent : (c.soilRenderer != null ? c.soilRenderer.transform.parent : null);
                    if (cellRoot != null) cellRoot.gameObject.SetActive(inside);

                    if (inside)
                    {
                        if (c.soilRenderer != null && drySoilMat != null) c.soilRenderer.sharedMaterial = drySoilMat;
                        ApplyNormalBorderMaterial(c);
                        bool showDry = !hidePlantsBeforeAreaSolved || _budsRevealed;
                        if (c.drySprout != null)
                        {
                            c.drySprout.gameObject.SetActive(showDry);
                            c.drySprout.localScale = showDry ? Vector3.one : Vector3.zero;
                        }
                        if (c.grownCrop != null)
                        {
                            c.grownCrop.gameObject.SetActive(false);
                            c.grownCrop.localScale = Vector3.zero;
                        }
                    }
                }
            }

            // Susun ulang segmen pagar searah jarum jam mengelilingi widthX x heightZ
            int neededFences = 2 * (activeWidth + activeHeight);
            if (orderedFenceSegments != null)
            {
                int idx = 0;
                void PlaceFenceEdge(Vector3 localPos, float yawDeg)
                {
                    if (idx >= orderedFenceSegments.Count || orderedFenceSegments[idx] == null) { idx++; return; }
                    Transform seg = orderedFenceSegments[idx++];
                    seg.localPosition = localPos;
                    seg.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
                    seg.localScale = Vector3.one;
                    seg.gameObject.SetActive(fencesAlreadyBuilt);
                }

                // Atas (+Z): x = 0..width-1
                for (int x = 0; x < activeWidth; x++)
                    PlaceFenceEdge(new Vector3((x + 0.5f) * dynamicCellSize, 0.08f, activeHeight * dynamicCellSize), 0f);
                // Kanan (+X): y = height-1..0
                for (int y = activeHeight - 1; y >= 0; y--)
                    PlaceFenceEdge(new Vector3(activeWidth * dynamicCellSize, 0.08f, (y + 0.5f) * dynamicCellSize), 90f);
                // Bawah (-Z): x = width-1..0
                for (int x = activeWidth - 1; x >= 0; x--)
                    PlaceFenceEdge(new Vector3((x + 0.5f) * dynamicCellSize, 0.08f, 0f), 180f);
                // Kiri (-X): y = 0..height-1
                for (int y = 0; y < activeHeight; y++)
                    PlaceFenceEdge(new Vector3(0f, 0.08f, (y + 0.5f) * dynamicCellSize), -90f);

                for (int rest = neededFences; rest < orderedFenceSegments.Count; rest++)
                {
                    if (orderedFenceSegments[rest] != null) orderedFenceSegments[rest].gameObject.SetActive(false);
                }
            }

            // Posisikan 4 tiang sudut tepat pada keempat pojok persegi/persegi panjang aktif
            if (cornerPosts != null && cornerPosts.Count >= 4)
            {
                Vector3[] corners =
                {
                    new Vector3(0f, 0.08f, activeHeight * dynamicCellSize),
                    new Vector3(activeWidth * dynamicCellSize, 0.08f, activeHeight * dynamicCellSize),
                    new Vector3(activeWidth * dynamicCellSize, 0.08f, 0f),
                    new Vector3(0f, 0.08f, 0f)
                };
                for (int i = 0; i < 4; i++)
                {
                    if (cornerPosts[i] == null) continue;
                    cornerPosts[i].localPosition = corners[i];
                    cornerPosts[i].localScale = Vector3.one;
                    cornerPosts[i].gameObject.SetActive(true);
                }
            }

            // Posisikan patok sisi mengikuti ukuran aktif (tanpa angka agar pemain menghitung sendiri)
            if (dimensionStakes != null)
            {
                if (dimensionStakes.Count > 0 && dimensionStakes[0].labelText != null)
                {
                    Transform stake0 = dimensionStakes[0].labelText.transform.parent;
                    if (stake0 != null) stake0.localPosition = new Vector3(activeWidth * 0.5f * dynamicCellSize, 0f, -0.58f * dynamicCellSize);
                    if (!string.IsNullOrEmpty(bottomStakeText)) dimensionStakes[0].labelText.text = bottomStakeText;
                }
                if (dimensionStakes.Count > 1 && dimensionStakes[1].labelText != null)
                {
                    Transform stake1 = dimensionStakes[1].labelText.transform.parent;
                    if (stake1 != null) stake1.localPosition = new Vector3((activeWidth + 0.58f) * dynamicCellSize, 0f, activeHeight * 0.5f * dynamicCellSize);
                    if (!string.IsNullOrEmpty(rightStakeText)) dimensionStakes[1].labelText.text = rightStakeText;
                }
            }
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            ResetToInitialState();
        }

        public void ResetToInitialState()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            _fencesBuilt = false;
            _budsRevealed = false;
            _cropsGrown = false;

            if (orderedFenceSegments != null)
            {
                for (int i = 0; i < orderedFenceSegments.Count; i++)
                {
                    if (orderedFenceSegments[i] != null)
                    {
                        orderedFenceSegments[i].gameObject.SetActive(false);
                        orderedFenceSegments[i].localScale = Vector3.one;
                    }
                }
            }

            if (cornerPosts != null)
            {
                for (int i = 0; i < cornerPosts.Count; i++)
                {
                    if (cornerPosts[i] != null)
                    {
                        cornerPosts[i].gameObject.SetActive(true);
                        cornerPosts[i].localScale = Vector3.one;
                    }
                }
            }

            if (cells != null)
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    GardenCellRef c = cells[i];
                    bool inside = IsCellInActiveBounds(c);
                    Transform cellRoot = c.borderRenderer != null ? c.borderRenderer.transform.parent : (c.soilRenderer != null ? c.soilRenderer.transform.parent : null);
                    if (isDynamicRectangularPlot && cellRoot != null)
                    {
                        cellRoot.gameObject.SetActive(inside);
                    }
                    if (!inside) continue;

                    if (c.soilRenderer != null && drySoilMat != null) c.soilRenderer.sharedMaterial = drySoilMat;
                    ApplyNormalBorderMaterial(c);
                    bool showDryInit = !hidePlantsBeforeAreaSolved || _budsRevealed;
                    if (c.drySprout != null)
                    {
                        c.drySprout.gameObject.SetActive(showDryInit);
                        c.drySprout.localScale = showDryInit ? Vector3.one : Vector3.zero;
                    }
                    if (c.grownCrop != null)
                    {
                        c.grownCrop.gameObject.SetActive(false);
                        c.grownCrop.localScale = Vector3.zero;
                    }
                }
            }

            if (dimensionStakes != null)
            {
                for (int i = 0; i < dimensionStakes.Count; i++)
                {
                    DimensionStakeRef stake = dimensionStakes[i];
                    if (stake.labelText != null)
                    {
                        stake.labelText.text = stake.startsRevealed ? stake.revealedText : stake.hiddenText;
                    }
                }
            }

            if (progressFloatingText != null)
            {
                progressFloatingText.gameObject.SetActive(false);
            }

            ApplyStageVisuals(PhaseProgressState.LockedByNpc, 0);
        }

        public void RevealStake(int stakeIndex)
        {
            if (dimensionStakes == null || stakeIndex < 0 || stakeIndex >= dimensionStakes.Count) return;
            DimensionStakeRef stake = dimensionStakes[stakeIndex];
            if (stake.labelText != null && !string.IsNullOrEmpty(stake.revealedText))
            {
                stake.labelText.text = stake.revealedText;
            }
        }

        public void RevealAllStakes()
        {
            if (dimensionStakes == null) return;
            for (int i = 0; i < dimensionStakes.Count; i++)
            {
                RevealStake(i);
            }
        }

        public void ApplyStageVisuals(PhaseProgressState state, int areaSubStep)
        {
            _focusState = state;
            _focusAreaSubStep = areaSubStep;

            bool showPerimeterGuides = state == PhaseProgressState.LockedByNpc ||
                                       state == PhaseProgressState.PerimeterStep ||
                                       state == PhaseProgressState.AnimatingFence;

            if (perimeterGuidesRoot != null)
            {
                perimeterGuidesRoot.SetActive(showPerimeterGuides);
            }

            if (heightGuideRoot != null)
            {
                heightGuideRoot.SetActive(true);
            }

            bool isAreaFocusing = state == PhaseProgressState.AreaStep || state == PhaseProgressState.AnimatingWater;
            if (zoneABanner != null)
            {
                zoneABanner.SetActive(state == PhaseProgressState.LockedByNpc || (isAreaFocusing && areaSubStep == 0));
            }
            if (zoneBBanner != null)
            {
                zoneBBanner.SetActive(state == PhaseProgressState.LockedByNpc || (isAreaFocusing && areaSubStep == 1));
            }

            if (cells != null)
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    ApplyNormalBorderMaterial(cells[i]);
                }
            }
        }

        private void ApplyNormalBorderMaterial(GardenCellRef cell)
        {
            if (cell.borderRenderer == null) return;

            bool hasZones = zoneABanner != null || zoneBBanner != null;
            if (hasZones && (_focusState == PhaseProgressState.AreaStep || _focusState == PhaseProgressState.AnimatingWater))
            {
                bool isActiveZone = cell.zoneIndex == _focusAreaSubStep;
                Material focusMat = isActiveZone
                    ? (gridBorderActiveMat != null ? gridBorderActiveMat : (cell.zoneIndex == 1 && gridBorderZoneBMat != null ? gridBorderZoneBMat : gridBorderNormalMat))
                    : (gridBorderDimmedMat != null ? gridBorderDimmedMat : gridBorderNormalMat);
                if (focusMat != null)
                {
                    cell.borderRenderer.sharedMaterial = focusMat;
                    return;
                }
            }

            Material targetMat = (cell.zoneIndex == 1 && gridBorderZoneBMat != null) ? gridBorderZoneBMat : gridBorderNormalMat;
            if (targetMat != null) cell.borderRenderer.sharedMaterial = targetMat;
        }

        public void PlayFenceBuildSequence(Action onCompleted)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(FenceBuildRoutine(onCompleted));
        }

        public void PlayBudSproutSequence(Action onCompleted)
        {
            _budsRevealed = true;
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(BudSproutRoutine(onCompleted));
        }

        private IEnumerator BudSproutRoutine(Action onCompleted)
        {
            if (cells != null)
            {
                float step = cells.Count > 0 ? Mathf.Min(0.03f, 1.2f / cells.Count) : 0.02f;
                for (int i = 0; i < cells.Count; i++)
                {
                    var cell = cells[i];
                    if (!IsCellInActiveBounds(cell) || cell.drySprout == null) continue;
                    cell.drySprout.gameObject.SetActive(true);
                    cell.drySprout.localScale = Vector3.one;
                    if (i % 4 == 0) yield return new WaitForSeconds(step);
                }
            }
            _activeRoutine = null;
            onCompleted?.Invoke();
        }

        public void PlayWaterAndGrowSequence(Action onCompleted)
        {
            PlayWaterAndGrowZone(-1, onCompleted);
        }

        public void PlayWaterAndGrowZone(int zoneIndex, Action onCompleted)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(WaterAndGrowRoutine(zoneIndex, onCompleted));
        }

        public void PulsePerimeterError()
        {
            StartCoroutine(FlashBordersRoutine());
        }

        private IEnumerator FlashBordersRoutine()
        {
            if (cells == null || gridBorderErrorMat == null || gridBorderNormalMat == null) yield break;
            for (int flash = 0; flash < 2; flash++)
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    if (!IsCellInActiveBounds(cells[i])) continue;
                    if (cells[i].borderRenderer != null) cells[i].borderRenderer.sharedMaterial = gridBorderErrorMat;
                }
                yield return new WaitForSeconds(0.22f);
                for (int i = 0; i < cells.Count; i++)
                {
                    if (!IsCellInActiveBounds(cells[i])) continue;
                    ApplyNormalBorderMaterial(cells[i]);
                }
                yield return new WaitForSeconds(0.16f);
            }
        }

        private IEnumerator FenceBuildRoutine(Action onCompleted)
        {
            int total = FenceSegmentCount;
            if (progressFloatingText != null)
            {
                progressFloatingText.gameObject.SetActive(false);
            }

            float stepInterval = total > 0 ? Mathf.Min(fenceInterval, 2.75f / total) : fenceInterval;
            for (int i = 0; i < total; i++)
            {
                Transform seg = orderedFenceSegments[i];
                if (seg != null)
                {
                    StartCoroutine(AnimateSingleFenceSegment(seg));
                }

                if (audioSource != null)
                {
                    float pitchT = total > 1 ? (float)i / (total - 1) : 0f;
                    audioSource.pitch = Mathf.Lerp(0.86f, 1.44f, pitchT);
                    audioSource.PlayOneShot(Chapter4AudioSynth.GetFencePopClip(), 0.72f);
                }

                yield return new WaitForSeconds(stepInterval);
            }

            yield return new WaitForSeconds(fencePopDuration + 0.15f);
            _fencesBuilt = true;
            _activeRoutine = null;

            onCompleted?.Invoke();
        }

        private IEnumerator AnimateSingleFenceSegment(Transform seg)
        {
            seg.gameObject.SetActive(true);
            Vector3 targetPos = seg.localPosition;
            Vector3 startPos = targetPos + Vector3.down * 0.42f;
            float elapsed = 0f;

            while (elapsed < fencePopDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / fencePopDuration);
                float bounce = Mathf.Sin(t * Mathf.PI * 0.5f) + Mathf.Sin(t * Mathf.PI) * 0.22f;
                seg.localPosition = Vector3.LerpUnclamped(startPos, targetPos, Mathf.Clamp01(t * 1.15f));
                seg.localScale = new Vector3(1f, Mathf.Max(0.05f, bounce), Mathf.Lerp(0.5f, 1f, t));
                yield return null;
            }

            seg.localPosition = targetPos;
            seg.localScale = Vector3.one;
        }

        private IEnumerator WaterAndGrowRoutine(int targetZone, Action onCompleted)
        {
            var matching = new List<GardenCellRef>();
            if (cells != null)
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    if (!IsCellInActiveBounds(cells[i])) continue;
                    if (targetZone < 0 || cells[i].zoneIndex == targetZone)
                    {
                        matching.Add(cells[i]);
                    }
                }
            }

            int stepTotal = matching.Count;
            if (progressFloatingText != null)
            {
                progressFloatingText.gameObject.SetActive(false);
            }

            float stepWaterInterval = stepTotal > 0 ? Mathf.Min(waterInterval, 2.8f / stepTotal) : waterInterval;
            for (int i = 0; i < stepTotal; i++)
            {
                GardenCellRef cell = matching[i];
                StartCoroutine(AnimateWaterSingleCell(cell));

                if (audioSource != null)
                {
                    PolyAndOlly.Audio.AudioManager.RouteSourceToWorldMixer(audioSource, 0.7f);
                    float pitchT = stepTotal > 1 ? (float)i / (stepTotal - 1) : 0f;
                    audioSource.pitch = Mathf.Lerp(0.92f, 1.38f, pitchT);
                    var bloomClip = PolyAndOlly.Audio.AudioManager.Library?.ch4GardenBloom?.GetFirstValidClip() ?? Chapter4AudioSynth.GetWaterGrowClip();
                    audioSource.PlayOneShot(bloomClip, 0.72f);
                }

                yield return new WaitForSeconds(stepWaterInterval);
            }

            yield return new WaitForSeconds(waterGrowDuration + 0.25f);
            _activeRoutine = null;

            bool allGrown = true;
            if (cells != null)
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    if (!IsCellInActiveBounds(cells[i])) continue;
                    if (cells[i].grownCrop != null && !cells[i].grownCrop.gameObject.activeSelf)
                    {
                        allGrown = false;
                        break;
                    }
                }
            }
            _cropsGrown = allGrown;

            if (audioSource != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(allGrown ? Chapter4AudioSynth.GetPhaseCompleteClip() : Chapter4AudioSynth.GetChalkSuccessClip(), 0.85f);
            }

            onCompleted?.Invoke();
        }

        private IEnumerator AnimateWaterSingleCell(GardenCellRef cell)
        {
            // Efek tetesan air jatuh ke petak besar
            if (cell.soilRenderer != null)
            {
                GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drop.name = "WaterSplashFx";
                Destroy(drop.GetComponent<Collider>());
                drop.transform.position = cell.soilRenderer.transform.position + Vector3.up * 2.15f;
                drop.transform.localScale = Vector3.one * 0.55f;
                var dropRend = drop.GetComponent<Renderer>();
                if (dropRend != null)
                {
                    dropRend.material.color = new Color(0.22f, 0.78f, 1.0f, 1f);
                }

                Vector3 start = drop.transform.position;
                Vector3 end = cell.soilRenderer.transform.position + Vector3.up * 0.22f;
                float dropDur = 0.14f;
                float e = 0f;
                while (e < dropDur)
                {
                    e += Time.deltaTime;
                    drop.transform.position = Vector3.Lerp(start, end, e / dropDur);
                    yield return null;
                }
                Destroy(drop);
            }

            if (cell.soilRenderer != null && wetSoilMat != null)
            {
                cell.soilRenderer.sharedMaterial = wetSoilMat;
            }
            if (cell.drySprout != null)
            {
                cell.drySprout.gameObject.SetActive(false);
            }

            if (cell.grownCrop != null)
            {
                cell.grownCrop.gameObject.SetActive(true);
                float elapsed = 0f;
                while (elapsed < waterGrowDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / waterGrowDuration);
                    float s = Mathf.Sin(t * Mathf.PI * 0.5f) + Mathf.Sin(t * Mathf.PI) * 0.25f;
                    cell.grownCrop.localScale = Vector3.one * Mathf.Max(0.01f, s);
                    yield return null;
                }
                cell.grownCrop.localScale = Vector3.one;
            }
        }
    }
}
