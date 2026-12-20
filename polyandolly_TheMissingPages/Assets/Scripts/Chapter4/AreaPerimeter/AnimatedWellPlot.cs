using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Plot Sumur 3D modular hasil Blender untuk Fase 2 Chapter 4 Revisi:
    /// Kondisi Awal: Lubang berisi air (Well_WaterHole) + panduan ukuran (r = 7 cm, d = 14 cm, t = 10 cm).
    /// Tahap 1 (Luas Selimut Tabung): Membangun Dinding Sumur batu bertingkat (Well_StoneWall).
    /// Tahap 2 (Luas Penutup Lingkaran): Memasang Penutup Sumur bundar, tiang kayu, atap sirap, katrol, & ember (Well_RoofCover).
    /// </summary>
    public class AnimatedWellPlot : MonoBehaviour
    {
        [Header("Modular Well Hierarchy")]
        [SerializeField] private GameObject waterHoleRoot;
        [SerializeField] private Transform waterSurfaceTransform;
        [SerializeField] private GameObject stoneWallRoot;
        [SerializeField] private List<Transform> wallBuildLayers = new List<Transform>();
        [SerializeField] private GameObject roofCoverRoot;
        [SerializeField] private List<Transform> roofBuildLayers = new List<Transform>();

        [Header("Prebuilt Mode (Digabung Fase 1 Ch4)")]
        [Tooltip("Jika true, dinding batu sumur (Well_StoneWall) sudah terbangun sejak awal sehingga pemain langsung menghitung luas penutup.")]
        [SerializeField] private bool startWithPrebuiltWall = false;

        [Header("Colliders & Guides")]
        [SerializeField] private GameObject stoneWallColliderRoot;
        [SerializeField] private GameObject roofCoverColliderRoot;
        [SerializeField] private GameObject measurementGuideRoot;
        [SerializeField] private List<Renderer> guideRenderers = new List<Renderer>();
        [SerializeField] private Material guideNormalMat;
        [SerializeField] private Material guideErrorMat;
        [SerializeField] private List<AnimatedGardenPlot.DimensionStakeRef> dimensionStakes = new List<AnimatedGardenPlot.DimensionStakeRef>();

        [Header("Animation Timing")]
        [SerializeField] private float wallLayerInterval = 0.24f;
        [SerializeField] private float wallLayerPopDuration = 0.34f;
        [SerializeField] private float roofLayerInterval = 0.28f;
        [SerializeField] private float roofLayerPopDuration = 0.42f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private readonly Dictionary<Transform, Vector3> _restPositions = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, Vector3> _restScales = new Dictionary<Transform, Vector3>();
        private Coroutine _activeRoutine;
        private Coroutine _errorPulseRoutine;
        private Vector3 _waterBaseLocalPos;
        private bool _waterBaseCaptured;
        private bool _wallBuilt;
        private bool _roofBuilt;

        public bool WallBuilt => _wallBuilt;
        public bool RoofBuilt => _roofBuilt;

        public void ConfigureReferences(
            GameObject holeRoot,
            Transform waterSurface,
            GameObject wallRoot,
            List<Transform> orderedWallLayers,
            GameObject coverRoot,
            List<Transform> orderedRoofLayers,
            GameObject wallColliderRoot,
            GameObject coverColliderRoot,
            GameObject guideRoot,
            List<Renderer> guideRends,
            Material normalGuideMat,
            Material errorGuideMat,
            List<AnimatedGardenPlot.DimensionStakeRef> stakes)
        {
            waterHoleRoot = holeRoot;
            waterSurfaceTransform = waterSurface;
            stoneWallRoot = wallRoot;
            wallBuildLayers = orderedWallLayers ?? new List<Transform>();
            roofCoverRoot = coverRoot;
            roofBuildLayers = orderedRoofLayers ?? new List<Transform>();
            stoneWallColliderRoot = wallColliderRoot;
            roofCoverColliderRoot = coverColliderRoot;
            measurementGuideRoot = guideRoot;
            guideRenderers = guideRends ?? new List<Renderer>();
            guideNormalMat = normalGuideMat;
            guideErrorMat = errorGuideMat;
            dimensionStakes = stakes ?? new List<AnimatedGardenPlot.DimensionStakeRef>();

            CacheRestTransforms();
            ResetToInitialState();
        }

        public void ConfigurePrebuiltWallMode(bool prebuilt)
        {
            startWithPrebuiltWall = prebuilt;
            ResetToInitialState();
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
            CacheRestTransforms();
            ResetToInitialState();
        }

        private void Update()
        {
            if (waterSurfaceTransform != null && waterSurfaceTransform.gameObject.activeInHierarchy)
            {
                if (!_waterBaseCaptured)
                {
                    _waterBaseLocalPos = waterSurfaceTransform.localPosition;
                    _waterBaseCaptured = true;
                }
                float ripple = Mathf.Sin(Time.time * 2.1f) * 0.015f;
                waterSurfaceTransform.localPosition = _waterBaseLocalPos + new Vector3(0f, ripple, 0f);
            }
        }

        private void CacheRestTransforms()
        {
            _restPositions.Clear();
            _restScales.Clear();

            CacheLayerList(wallBuildLayers);
            CacheLayerList(roofBuildLayers);

            if (waterSurfaceTransform != null && !_waterBaseCaptured)
            {
                _waterBaseLocalPos = waterSurfaceTransform.localPosition;
                _waterBaseCaptured = true;
            }
        }

        private void CacheLayerList(List<Transform> layers)
        {
            if (layers == null) return;
            for (int i = 0; i < layers.Count; i++)
            {
                Transform t = layers[i];
                if (t == null || _restPositions.ContainsKey(t)) continue;
                _restPositions[t] = t.localPosition;
                _restScales[t] = t.localScale;
            }
        }

        public void ResetToInitialState()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            _wallBuilt = startWithPrebuiltWall;
            _roofBuilt = false;

            if (waterHoleRoot != null) waterHoleRoot.SetActive(true);

            if (startWithPrebuiltWall)
            {
                if (stoneWallRoot != null) stoneWallRoot.SetActive(true);
                ResetLayerList(wallBuildLayers, true);
                if (stoneWallColliderRoot != null) stoneWallColliderRoot.SetActive(true);
            }
            else
            {
                ResetLayerList(wallBuildLayers, false);
                if (stoneWallRoot != null) stoneWallRoot.SetActive(false);
                if (stoneWallColliderRoot != null) stoneWallColliderRoot.SetActive(false);
            }

            ResetLayerList(roofBuildLayers, false);
            if (roofCoverRoot != null) roofCoverRoot.SetActive(false);

            if (roofCoverColliderRoot != null) roofCoverColliderRoot.SetActive(false);

            if (dimensionStakes != null)
            {
                for (int i = 0; i < dimensionStakes.Count; i++)
                {
                    var stake = dimensionStakes[i];
                    if (stake.labelText != null)
                    {
                        stake.labelText.text = stake.startsRevealed ? stake.revealedText : stake.hiddenText;
                    }
                }
            }

            ApplyStageVisuals(PhaseProgressState.LockedByNpc);
        }

        private void ResetLayerList(List<Transform> layers, bool active)
        {
            if (layers == null) return;
            for (int i = 0; i < layers.Count; i++)
            {
                Transform t = layers[i];
                if (t == null) continue;
                if (_restPositions.TryGetValue(t, out Vector3 restPos)) t.localPosition = restPos;
                if (_restScales.TryGetValue(t, out Vector3 restScale)) t.localScale = restScale;
                t.gameObject.SetActive(active);
            }
        }

        public void RevealAllStakes()
        {
            if (dimensionStakes == null) return;
            for (int i = 0; i < dimensionStakes.Count; i++)
            {
                var stake = dimensionStakes[i];
                if (stake.labelText != null && !string.IsNullOrEmpty(stake.revealedText))
                {
                    stake.labelText.text = stake.revealedText;
                }
            }
        }

        private void SetStakesActive(bool active)
        {
            if (dimensionStakes == null) return;
            for (int i = 0; i < dimensionStakes.Count; i++)
            {
                var stake = dimensionStakes[i];
                if (stake.labelText != null && stake.labelText.transform.parent != null)
                {
                    stake.labelText.transform.parent.gameObject.SetActive(active);
                }
            }
        }

        public void ApplyStageVisuals(PhaseProgressState state)
        {
            if (measurementGuideRoot != null)
            {
                bool showGuides = state != PhaseProgressState.Completed;
                measurementGuideRoot.SetActive(showGuides);
            }

            bool showStakes = state != PhaseProgressState.LockedByNpc;
            SetStakesActive(showStakes);
            if (showStakes)
            {
                RevealAllStakes();
            }
        }

        public void PlayWallBuildSequence(Action onCompleted)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(WallBuildRoutine(onCompleted));
        }

        public void PlayRoofBuildSequence(Action onCompleted)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(RoofBuildRoutine(onCompleted));
        }

        public void PulseWellError()
        {
            if (_errorPulseRoutine != null) StopCoroutine(_errorPulseRoutine);
            _errorPulseRoutine = StartCoroutine(PulseGuideErrorRoutine());
        }

        private IEnumerator WallBuildRoutine(Action onCompleted)
        {
            if (stoneWallRoot != null) stoneWallRoot.SetActive(true);
            ResetLayerList(wallBuildLayers, false);

            int count = wallBuildLayers != null ? wallBuildLayers.Count : 0;
            for (int i = 0; i < count; i++)
            {
                Transform layer = wallBuildLayers[i];
                if (layer != null)
                {
                    StartCoroutine(AnimateLayerRiseRoutine(layer, -0.45f, wallLayerPopDuration));
                }

                if (audioSource != null)
                {
                    float t = count > 1 ? (float)i / (count - 1) : 0f;
                    audioSource.pitch = Mathf.Lerp(0.85f, 1.32f, t);
                    audioSource.PlayOneShot(Chapter4AudioSynth.GetStonePlaceClip(), 0.78f);
                }

                yield return new WaitForSeconds(wallLayerInterval);
            }

            yield return new WaitForSeconds(wallLayerPopDuration + 0.15f);

            if (stoneWallColliderRoot != null) stoneWallColliderRoot.SetActive(true);
            _wallBuilt = true;
            _activeRoutine = null;
            onCompleted?.Invoke();
        }

        private IEnumerator RoofBuildRoutine(Action onCompleted)
        {
            if (roofCoverRoot != null) roofCoverRoot.SetActive(true);
            ResetLayerList(roofBuildLayers, false);

            int count = roofBuildLayers != null ? roofBuildLayers.Count : 0;
            for (int i = 0; i < count; i++)
            {
                Transform layer = roofBuildLayers[i];
                if (layer != null)
                {
                    // Tutup bundar & atap turun mulus dari atas (+Z/+Y tergantung orientasi root; gunakan skala + offset vertikal world)
                    float verticalOffset = (i == 0 || i >= 3) ? 0.85f : -0.55f;
                    StartCoroutine(AnimateLayerRiseRoutine(layer, verticalOffset, roofLayerPopDuration));
                }

                if (audioSource != null)
                {
                    float t = count > 1 ? (float)i / (count - 1) : 0f;
                    audioSource.pitch = Mathf.Lerp(0.92f, 1.26f, t);
                    audioSource.PlayOneShot(Chapter4AudioSynth.GetFencePopClip(), 0.75f);
                }

                yield return new WaitForSeconds(roofLayerInterval);
            }

            yield return new WaitForSeconds(roofLayerPopDuration + 0.25f);

            if (roofCoverColliderRoot != null) roofCoverColliderRoot.SetActive(true);
            _roofBuilt = true;
            _activeRoutine = null;

            if (audioSource != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(Chapter4AudioSynth.GetPhaseCompleteClip(), 0.85f);
            }

            onCompleted?.Invoke();
        }

        private IEnumerator AnimateLayerRiseRoutine(Transform target, float startLocalYOffset, float duration)
        {
            if (target == null) yield break;

            Vector3 restPos = _restPositions.TryGetValue(target, out Vector3 p) ? p : target.localPosition;
            Vector3 restScale = _restScales.TryGetValue(target, out Vector3 s) ? s : target.localScale;
            Vector3 startPos = restPos + target.parent.InverseTransformDirection(transform.up) * startLocalYOffset;

            target.gameObject.SetActive(true);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                float bounce = 1f + Mathf.Sin(t * Mathf.PI) * 0.10f;
                target.localPosition = Vector3.LerpUnclamped(startPos, restPos, easeOut);
                target.localScale = restScale * Mathf.Lerp(0.25f, bounce, easeOut);
                yield return null;
            }

            target.localPosition = restPos;
            target.localScale = restScale;
        }

        private IEnumerator PulseGuideErrorRoutine()
        {
            if (guideRenderers == null || guideRenderers.Count == 0 || guideErrorMat == null) yield break;

            for (int flash = 0; flash < 2; flash++)
            {
                SetGuideMaterial(guideErrorMat);
                yield return new WaitForSeconds(0.22f);
                SetGuideMaterial(guideNormalMat);
                yield return new WaitForSeconds(0.16f);
            }
            _errorPulseRoutine = null;
        }

        private void SetGuideMaterial(Material mat)
        {
            if (mat == null || guideRenderers == null) return;
            for (int i = 0; i < guideRenderers.Count; i++)
            {
                if (guideRenderers[i] != null) guideRenderers[i].sharedMaterial = mat;
            }
        }
    }
}
