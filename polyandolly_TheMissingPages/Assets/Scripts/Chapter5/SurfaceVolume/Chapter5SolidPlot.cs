using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Chapter4.AreaPerimeter;

namespace Chapter5.SurfaceVolume
{
    public enum Chapter5SolidType
    {
        Cube = 0,
        Cuboid = 1,
        TriangularPrism = 2,
        CylinderSilo = 3
    }

    [Serializable]
    public struct FoldingPanelSpec
    {
        public Transform pivot;
        public Vector3 unfoldedLocalEuler;
    }

    /// <summary>
    /// Mengelola visual 3D bangun ruang Chapter 5 Revisi (Kubus Rumah Merpati, Prisma Segitiga Siku-Siku, Tabung Silo):
    /// - Awal: Tapak lantai & kerangka garis putus-putus (wireframe) + patok ukuran lapangan co-op.
    /// - Tahap 1 (Luas Permukaan / Lp): Membangun kulit luar (untuk Rumah Merpati Kubus: ke-6 sisi papan kardus melipat 90° membentuk kubus berkaca depan semi-transparan).
    /// - Tahap 2 (Volume / V): Mengisi ruang dalam wadah (sarang jerami emas & merpati origami terbang, sekam padi, atau silo gandum).
    /// </summary>
    public class Chapter5SolidPlot : MonoBehaviour
    {
        [Header("Solid Config")]
        [SerializeField] private Chapter5SolidType solidType = Chapter5SolidType.Cube;

        [Header("Visual Hierarchy (General & Prism/Cylinder)")]
        [SerializeField] private GameObject wireframeRoot;
        [SerializeField] private List<Transform> shellWallPieces = new List<Transform>();
        [SerializeField] private Transform topLidTransform;
        [SerializeField] private Renderer topLidRenderer;
        [SerializeField] private Material solidLidMaterial;
        [SerializeField] private Material translucentLidMaterial;
        [SerializeField] private Transform fillContentRoot;
        [SerializeField] private Transform windmillRotor;
        [SerializeField] private Transform chuteFlowEffect;

        [Header("Pigeon House Papercraft Folding Mode (Fase 1 Kubus)")]
        [SerializeField] private bool usePigeonCubePapercraft = false;
        [SerializeField] private Transform cubeBottomPanel;
        [SerializeField] private List<FoldingPanelSpec> cubeWallPanels = new List<FoldingPanelSpec>();
        [SerializeField] private List<FoldingPanelSpec> cubeTopFlaps = new List<FoldingPanelSpec>();
        [SerializeField] private Collider cubeShellCollider;
        [SerializeField] private GameObject interiorCubbyRoot;
        [SerializeField] private List<Transform> strawNests = new List<Transform>();
        [SerializeField] private List<Transform> nestingPigeons = new List<Transform>();
        [SerializeField] private List<Transform> roofPigeons = new List<Transform>();
        [SerializeField] private List<Transform> flyingPigeons = new List<Transform>();

        [Header("Camping Tent Papercraft Mode (Fase 2 Prisma Segitiga)")]
        [SerializeField] private bool useTentPrismPapercraft = false;
        [SerializeField] private Transform tentFloorDeck;
        [SerializeField] private List<Transform> tentFramePieces = new List<Transform>();
        [SerializeField] private List<Transform> tentInteriorSupplies = new List<Transform>();
        [SerializeField] private Transform tentCanvasRoot;
        [SerializeField] private List<Transform> tentCornerPegs = new List<Transform>();
        [SerializeField] private List<Transform> tentFlags = new List<Transform>();
        [SerializeField] private Collider tentBodyCollider;

        [Header("Windmill Tower Cylinder Papercraft Mode (Fase 3 Tabung)")]
        [SerializeField] private bool useWindmillCylinderPapercraft = false;
        [SerializeField] private GameObject millRadiusFloorMarker;
        [SerializeField] private List<Transform> millStage1ShellPieces = new List<Transform>();
        [SerializeField] private GameObject millStage1Cupola;
        [SerializeField] private Collider millTowerBodyCollider;
        [SerializeField] private List<Transform> millGearFrameAndParts = new List<Transform>();
        [SerializeField] private List<Transform> millSpinningGears = new List<Transform>();
        [SerializeField] private GameObject millStage2ActivatedRoot;
        [SerializeField] private Transform millRotorHub;
        [SerializeField] private List<Transform> millRotorBlades = new List<Transform>();
        [SerializeField] private List<Transform> millSidePulleyWheels = new List<Transform>();

        [Header("Wireframe Materials")]
        [SerializeField] private List<Renderer> wireframeRenderers = new List<Renderer>();
        [SerializeField] private Material wireframeNormalMat;
        [SerializeField] private Material wireframeErrorMat;

        [Header("Co-op Field Stake Labels")]
        [SerializeField] private List<TextMeshPro> stakeSlot0Labels = new List<TextMeshPro>();
        [SerializeField] private List<TextMeshPro> stakeSlot1Labels = new List<TextMeshPro>();
        [SerializeField] private List<TextMeshPro> stakeSlot2Labels = new List<TextMeshPro>();
        [SerializeField] private List<TextMeshPro> stakeSlot3Labels = new List<TextMeshPro>();

        [Header("Animation Timing")]
        [SerializeField] private float wallPieceDuration = 0.22f;
        [SerializeField] private float fillDuration = 1.05f;
        [SerializeField] private float idleRotorSpeed = 28f;
        [SerializeField] private float activeRotorSpeed = 210f;
        [SerializeField] private float pigeonCycleDuration = 9.5f;

        private bool _shellBuilt;
        private bool _volumeFilled;
        private bool _bladesMounted;
        private bool _isLidTranslucent;
        private bool _havePigeonsFlown;
        private bool _rotorSpinBoost;
        private Vector3 _fillFullScale = Vector3.one;
        private Vector3 _lidTargetLocalPos;
        private List<Vector3> _wallTargetScales = new List<Vector3>();
        private List<Vector3> _flyingStartLocalPos = new List<Vector3>();
        private List<Quaternion> _flyingStartLocalRot = new List<Quaternion>();
        private List<Vector3> _flyingStartLocalScale = new List<Vector3>();
        private List<Quaternion> _nestStartLocalRot = new List<Quaternion>();
        private List<Quaternion> _roofStartLocalRot = new List<Quaternion>();
        private Vector3 _tentCanvasTargetPos;
        private Vector3 _tentCanvasTargetScale = Vector3.one;
        private List<Vector3> _tentFrameTargetScales = new List<Vector3>();
        private List<Vector3> _tentSupplyTargetScales = new List<Vector3>();
        private List<Quaternion> _tentFlagBaseRot = new List<Quaternion>();
        private List<Vector3> _millShellTargetScales = new List<Vector3>();
        private List<Vector3> _millGearFrameTargetScales = new List<Vector3>();
        private List<Vector3> _millGearTargetScales = new List<Vector3>();
        private List<Vector3> _millBladeTargetScales = new List<Vector3>();
        private bool _cachedTransforms;

        public bool IsBladesMounted => _bladesMounted;
        public Transform MillRotorHub => millRotorHub;
        public IReadOnlyList<Transform> MillRotorBlades => millRotorBlades;
        private Coroutine _animRoutine;
        private Coroutine _flightRoutine;
        private Coroutine _errorRoutine;

        public Chapter5SolidType SolidType => solidType;
        public bool IsShellBuilt => _shellBuilt;
        public bool IsVolumeFilled => _volumeFilled;
        public bool IsTopLidTranslucent => _isLidTranslucent;
        public bool HavePigeonsFlown => _havePigeonsFlown;

        public void ConfigurePlot(
            Chapter5SolidType type,
            GameObject wireframe,
            List<Transform> walls,
            Transform topLid,
            Renderer lidRenderer,
            Material solidLidMat,
            Material translucentLidMat,
            Transform fillRoot,
            Transform rotor = null,
            Transform chuteFx = null,
            List<Renderer> wireRenderers = null,
            Material wireNormMat = null,
            Material wireErrMat = null)
        {
            solidType = type;
            wireframeRoot = wireframe;
            shellWallPieces = walls ?? new List<Transform>();
            topLidTransform = topLid;
            topLidRenderer = lidRenderer;
            solidLidMaterial = solidLidMat;
            translucentLidMaterial = translucentLidMat;
            fillContentRoot = fillRoot;
            windmillRotor = rotor;
            chuteFlowEffect = chuteFx;
            wireframeRenderers = wireRenderers ?? new List<Renderer>();
            wireframeNormalMat = wireNormMat;
            wireframeErrorMat = wireErrMat;
            usePigeonCubePapercraft = false;
            useTentPrismPapercraft = false;
            useWindmillCylinderPapercraft = false;
            _cachedTransforms = false;
            CacheInitialTransforms();
        }

        public void ConfigurePigeonCubePapercraft(
            GameObject wireframe,
            Transform bottomPanel,
            List<FoldingPanelSpec> wallPanels,
            List<FoldingPanelSpec> topFlaps,
            Collider shellCollider,
            GameObject cubbyRoot,
            List<Transform> nests,
            List<Transform> nestPigeons,
            List<Transform> rPigeons,
            List<Transform> flyPigeons,
            List<Renderer> wireRenderers,
            Material wireNormMat,
            Material wireErrMat)
        {
            solidType = Chapter5SolidType.Cube;
            usePigeonCubePapercraft = true;
            useTentPrismPapercraft = false;
            wireframeRoot = wireframe;
            cubeBottomPanel = bottomPanel;
            cubeWallPanels = wallPanels ?? new List<FoldingPanelSpec>();
            cubeTopFlaps = topFlaps ?? new List<FoldingPanelSpec>();
            cubeShellCollider = shellCollider;
            interiorCubbyRoot = cubbyRoot;
            strawNests = nests ?? new List<Transform>();
            nestingPigeons = nestPigeons ?? new List<Transform>();
            roofPigeons = rPigeons ?? new List<Transform>();
            flyingPigeons = flyPigeons ?? new List<Transform>();
            wireframeRenderers = wireRenderers ?? new List<Renderer>();
            wireframeNormalMat = wireNormMat;
            wireframeErrorMat = wireErrMat;
            _cachedTransforms = false;
            CacheInitialTransforms();
        }

        public void ConfigureTentPrismPapercraft(
            GameObject wireframe,
            Transform floorDeck,
            List<Transform> framePieces,
            List<Transform> supplies,
            Transform canvasRoot,
            List<Transform> pegs,
            List<Transform> flags,
            Collider bodyCollider,
            List<Renderer> wireRenderers,
            Material wireNormMat,
            Material wireErrMat)
        {
            solidType = Chapter5SolidType.TriangularPrism;
            usePigeonCubePapercraft = false;
            useTentPrismPapercraft = true;
            useWindmillCylinderPapercraft = false;
            wireframeRoot = wireframe;
            tentFloorDeck = floorDeck;
            tentFramePieces = framePieces ?? new List<Transform>();
            tentInteriorSupplies = supplies ?? new List<Transform>();
            tentCanvasRoot = canvasRoot;
            tentCornerPegs = pegs ?? new List<Transform>();
            tentFlags = flags ?? new List<Transform>();
            tentBodyCollider = bodyCollider;
            wireframeRenderers = wireRenderers ?? new List<Renderer>();
            wireframeNormalMat = wireNormMat;
            wireframeErrorMat = wireErrMat;
            _cachedTransforms = false;
            CacheInitialTransforms();
        }

        public void ConfigureWindmillCylinderPapercraft(
            GameObject wireframe,
            GameObject radiusFloorMarker,
            List<Transform> shellPieces,
            GameObject cupolaStage1,
            Collider towerCollider,
            List<Transform> gearFrameAndParts,
            List<Transform> spinningGears,
            GameObject stage2ActivatedRoot,
            Transform rotorHub,
            List<Transform> sidePulleyWheels,
            List<Renderer> wireRenderers,
            Material wireNormMat,
            Material wireErrMat,
            List<Transform> rotorBlades = null)
        {
            solidType = Chapter5SolidType.CylinderSilo;
            usePigeonCubePapercraft = false;
            useTentPrismPapercraft = false;
            useWindmillCylinderPapercraft = true;
            wireframeRoot = wireframe;
            millRadiusFloorMarker = radiusFloorMarker;
            millStage1ShellPieces = shellPieces ?? new List<Transform>();
            millStage1Cupola = cupolaStage1;
            millTowerBodyCollider = towerCollider;
            millGearFrameAndParts = gearFrameAndParts ?? new List<Transform>();
            millSpinningGears = spinningGears ?? new List<Transform>();
            millStage2ActivatedRoot = stage2ActivatedRoot;
            millRotorHub = rotorHub;
            millRotorBlades = rotorBlades != null ? new List<Transform>(rotorBlades) : new List<Transform>();
            EnsureWindmillBladesResolved();
            millSidePulleyWheels = sidePulleyWheels ?? new List<Transform>();
            wireframeRenderers = wireRenderers ?? new List<Renderer>();
            wireframeNormalMat = wireNormMat;
            wireframeErrorMat = wireErrMat;
            _cachedTransforms = false;
            CacheInitialTransforms();
        }

        private void EnsureWindmillBladesResolved()
        {
            if (millRotorHub == null) return;
            bool needsResolve = millRotorBlades == null || millRotorBlades.Count == 0;
            if (!needsResolve) return;

            if (millRotorBlades == null) millRotorBlades = new List<Transform>();
            millRotorBlades.Clear();
            foreach (Transform t in millRotorHub.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.parent == millRotorHub && t.name.StartsWith("Rotor_Blade_", StringComparison.OrdinalIgnoreCase))
                {
                    millRotorBlades.Add(t);
                }
            }
            millRotorBlades.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        public void ConfigureStakeSlots(
            List<TextMeshPro> slot0,
            List<TextMeshPro> slot1 = null,
            List<TextMeshPro> slot2 = null,
            List<TextMeshPro> slot3 = null)
        {
            stakeSlot0Labels = slot0 ?? new List<TextMeshPro>();
            stakeSlot1Labels = slot1 ?? new List<TextMeshPro>();
            stakeSlot2Labels = slot2 ?? new List<TextMeshPro>();
            stakeSlot3Labels = slot3 ?? new List<TextMeshPro>();
        }

        private void Awake()
        {
            CacheInitialTransforms();
        }

        private void Update()
        {
            if (windmillRotor != null)
            {
                float speed = (_rotorSpinBoost || _volumeFilled) ? activeRotorSpeed : idleRotorSpeed;
                windmillRotor.Rotate(0f, 0f, -speed * Time.deltaTime, Space.Self);
            }

            if (useTentPrismPapercraft && _shellBuilt && tentFlags != null)
            {
                for (int i = 0; i < tentFlags.Count; i++)
                {
                    Transform f = tentFlags[i];
                    if (f == null || !f.gameObject.activeInHierarchy || i >= _tentFlagBaseRot.Count) continue;
                    float sway = Mathf.Sin(Time.time * 4.6f + i * 1.35f) * 9.5f;
                    f.localRotation = _tentFlagBaseRot[i] * Quaternion.Euler(0f, 0f, sway);
                }
            }

            if (usePigeonCubePapercraft && _volumeFilled)
            {
                if (nestingPigeons != null)
                {
                    for (int i = 0; i < nestingPigeons.Count; i++)
                    {
                        Transform np = nestingPigeons[i];
                        if (np == null || !np.gameObject.activeInHierarchy || i >= _nestStartLocalRot.Count) continue;
                        float headTurn = Mathf.Sin(Time.time * 1.9f + i * 1.4f) * 14f;
                        float nod = Mathf.Sin(Time.time * 4.1f + i * 0.9f) * 6f;
                        np.localRotation = _nestStartLocalRot[i] * Quaternion.Euler(nod, 0f, headTurn);
                    }
                }
                if (roofPigeons != null)
                {
                    for (int i = 0; i < roofPigeons.Count; i++)
                    {
                        Transform rp = roofPigeons[i];
                        if (rp == null || !rp.gameObject.activeInHierarchy || i >= _roofStartLocalRot.Count) continue;
                        float look = Mathf.Sin(Time.time * 1.5f + i * 2.1f) * 18f;
                        float peck = Mathf.Sin(Time.time * 3.4f + i * 1.1f) * 5f;
                        rp.localRotation = _roofStartLocalRot[i] * Quaternion.Euler(peck, 0f, look);
                    }
                }
            }

            if (useWindmillCylinderPapercraft && _bladesMounted)
            {
                if (millRotorHub != null && millRotorHub.gameObject.activeInHierarchy)
                {
                    millRotorHub.Rotate(0f, -activeRotorSpeed * 0.72f * Time.deltaTime, 0f, Space.Self);
                }

                if (millSpinningGears != null)
                {
                    for (int i = 0; i < millSpinningGears.Count; i++)
                    {
                        Transform g = millSpinningGears[i];
                        if (g == null || !g.gameObject.activeInHierarchy) continue;
                        float dir = (i % 2 == 0) ? 1f : -1f;
                        float speed = 62f + (i % 3) * 24f;
                        g.Rotate(0f, 0f, dir * speed * Time.deltaTime, Space.Self);
                    }
                }

                if (millSidePulleyWheels != null)
                {
                    for (int i = 0; i < millSidePulleyWheels.Count; i++)
                    {
                        Transform p = millSidePulleyWheels[i];
                        if (p == null || !p.gameObject.activeInHierarchy) continue;
                        p.Rotate(0f, 95f * Time.deltaTime, 0f, Space.Self);
                    }
                }
            }
        }

        private void CacheInitialTransforms()
        {
            if (_cachedTransforms) return;
            _cachedTransforms = true;

            _wallTargetScales.Clear();
            if (shellWallPieces != null)
            {
                for (int i = 0; i < shellWallPieces.Count; i++)
                {
                    Transform w = shellWallPieces[i];
                    _wallTargetScales.Add(w != null && w.localScale.sqrMagnitude > 0.0001f ? w.localScale : Vector3.one);
                }
            }

            if (topLidTransform != null)
            {
                _lidTargetLocalPos = topLidTransform.localPosition;
            }

            if (fillContentRoot != null)
            {
                _fillFullScale = fillContentRoot.localScale.sqrMagnitude > 0.0001f ? fillContentRoot.localScale : Vector3.one;
            }

            _flyingStartLocalPos.Clear();
            _flyingStartLocalRot.Clear();
            _flyingStartLocalScale.Clear();
            if (flyingPigeons != null)
            {
                for (int i = 0; i < flyingPigeons.Count; i++)
                {
                    Transform p = flyingPigeons[i];
                    _flyingStartLocalPos.Add(p != null ? p.localPosition : Vector3.zero);
                    _flyingStartLocalRot.Add(p != null ? p.localRotation : Quaternion.identity);
                    _flyingStartLocalScale.Add(p != null && p.localScale.sqrMagnitude > 0.0001f ? p.localScale : Vector3.one);
                }
            }

            _nestStartLocalRot.Clear();
            if (nestingPigeons != null)
            {
                for (int i = 0; i < nestingPigeons.Count; i++)
                {
                    Transform n = nestingPigeons[i];
                    _nestStartLocalRot.Add(n != null ? n.localRotation : Quaternion.identity);
                }
            }

            _roofStartLocalRot.Clear();
            if (roofPigeons != null)
            {
                for (int i = 0; i < roofPigeons.Count; i++)
                {
                    Transform r = roofPigeons[i];
                    _roofStartLocalRot.Add(r != null ? r.localRotation : Quaternion.identity);
                }
            }

            if (tentCanvasRoot != null)
            {
                _tentCanvasTargetPos = tentCanvasRoot.localPosition;
                _tentCanvasTargetScale = tentCanvasRoot.localScale.sqrMagnitude > 0.0001f ? tentCanvasRoot.localScale : Vector3.one;
            }

            _tentFrameTargetScales.Clear();
            if (tentFramePieces != null)
            {
                for (int i = 0; i < tentFramePieces.Count; i++)
                {
                    Transform f = tentFramePieces[i];
                    _tentFrameTargetScales.Add(f != null && f.localScale.sqrMagnitude > 0.0001f ? f.localScale : Vector3.one);
                }
            }

            _tentSupplyTargetScales.Clear();
            if (tentInteriorSupplies != null)
            {
                for (int i = 0; i < tentInteriorSupplies.Count; i++)
                {
                    Transform s = tentInteriorSupplies[i];
                    _tentSupplyTargetScales.Add(s != null && s.localScale.sqrMagnitude > 0.0001f ? s.localScale : Vector3.one);
                }
            }

            _tentFlagBaseRot.Clear();
            if (tentFlags != null)
            {
                for (int i = 0; i < tentFlags.Count; i++)
                {
                    Transform f = tentFlags[i];
                    _tentFlagBaseRot.Add(f != null ? f.localRotation : Quaternion.identity);
                }
            }

            EnsureWindmillBladesResolved();
            CacheTransformScales(millStage1ShellPieces, _millShellTargetScales);
            CacheTransformScales(millGearFrameAndParts, _millGearFrameTargetScales);
            CacheTransformScales(millSpinningGears, _millGearTargetScales);
            CacheTransformScales(millRotorBlades, _millBladeTargetScales);
        }

        private static void CacheTransformScales(List<Transform> src, List<Vector3> dst)
        {
            dst.Clear();
            if (src == null) return;
            for (int i = 0; i < src.Count; i++)
            {
                Transform t = src[i];
                dst.Add(t != null && t.localScale.sqrMagnitude > 0.0001f ? t.localScale : Vector3.one);
            }
        }

        public void ResetToInitialWireframeState()
        {
            CacheInitialTransforms();
            if (_animRoutine != null) { StopCoroutine(_animRoutine); _animRoutine = null; }
            if (_flightRoutine != null) { StopCoroutine(_flightRoutine); _flightRoutine = null; }

            _shellBuilt = false;
            _volumeFilled = false;
            _bladesMounted = false;
            _isLidTranslucent = false;
            _havePigeonsFlown = false;
            _rotorSpinBoost = false;

            if (wireframeRoot != null) wireframeRoot.SetActive(true);

            if (usePigeonCubePapercraft)
            {
                if (cubeBottomPanel != null) cubeBottomPanel.gameObject.SetActive(false);
                SetFoldingPanelGroupState(cubeWallPanels, active: false, unfolded: true);
                SetFoldingPanelGroupState(cubeTopFlaps, active: false, unfolded: true);
                if (cubeShellCollider != null) cubeShellCollider.enabled = false;
                if (interiorCubbyRoot != null) interiorCubbyRoot.SetActive(false);
                SetTransformListActive(strawNests, false);
                SetTransformListActive(nestingPigeons, false);
                SetTransformListActive(roofPigeons, false);
                ResetFlyingPigeons(active: false);
                return;
            }

            if (useTentPrismPapercraft)
            {
                if (tentFloorDeck != null) tentFloorDeck.gameObject.SetActive(false);
                RestoreAndSetActive(tentFramePieces, _tentFrameTargetScales, false);
                RestoreAndSetActive(tentInteriorSupplies, _tentSupplyTargetScales, false);
                if (tentCanvasRoot != null)
                {
                    tentCanvasRoot.localPosition = _tentCanvasTargetPos;
                    tentCanvasRoot.localScale = _tentCanvasTargetScale;
                    tentCanvasRoot.gameObject.SetActive(false);
                }
                SetTransformListActive(tentCornerPegs, false);
                SetTransformListActive(tentFlags, false);
                if (tentBodyCollider != null) tentBodyCollider.enabled = false;
                return;
            }

            if (useWindmillCylinderPapercraft)
            {
                if (millRadiusFloorMarker != null) millRadiusFloorMarker.SetActive(true);
                RestoreAndSetActive(millStage1ShellPieces, _millShellTargetScales, false);
                if (millStage1Cupola != null) millStage1Cupola.SetActive(false);
                if (millTowerBodyCollider != null) millTowerBodyCollider.enabled = false;
                RestoreAndSetActive(millGearFrameAndParts, _millGearFrameTargetScales, false);
                RestoreAndSetActive(millSpinningGears, _millGearTargetScales, false);
                RestoreAndSetActive(millRotorBlades, _millBladeTargetScales, false);
                if (millStage2ActivatedRoot != null)
                {
                    var wmAudio = millStage2ActivatedRoot.GetComponent<AudioSource>();
                    if (wmAudio != null) wmAudio.Stop();
                    millStage2ActivatedRoot.SetActive(false);
                }
                return;
            }

            if (shellWallPieces != null)
            {
                for (int i = 0; i < shellWallPieces.Count; i++)
                {
                    if (shellWallPieces[i] != null)
                    {
                        shellWallPieces[i].localScale = _wallTargetScales[i];
                        shellWallPieces[i].gameObject.SetActive(false);
                    }
                }
            }

            if (topLidTransform != null)
            {
                topLidTransform.localPosition = _lidTargetLocalPos;
                topLidTransform.gameObject.SetActive(false);
            }

            if (topLidRenderer != null && solidLidMaterial != null)
            {
                topLidRenderer.sharedMaterial = solidLidMaterial;
            }

            if (fillContentRoot != null)
            {
                fillContentRoot.localScale = new Vector3(_fillFullScale.x, 0.01f, _fillFullScale.z);
                fillContentRoot.gameObject.SetActive(false);
            }

            if (chuteFlowEffect != null)
            {
                chuteFlowEffect.gameObject.SetActive(false);
            }
        }

        public void ApplyCubeStakeLabels(int s)
        {
            SetLabelGroup(stakeSlot0Labels, $"<size=145%>s = {s} m</size>");
        }

        public void ApplyCuboidStakeLabels(int p, int l, int t)
        {
            SetLabelGroup(stakeSlot0Labels, $"Panjang (p)\n<size=142%>{p} m</size>");
            SetLabelGroup(stakeSlot1Labels, $"Lebar (l)\n<size=142%>{l} m</size>");
            SetLabelGroup(stakeSlot2Labels, $"Tinggi (t)\n<size=142%>{t} m</size>");
        }

        public void ApplyPrismStakeLabels(int a, int tTri, int s, int tp)
        {
            SetLabelGroup(stakeSlot0Labels, $"Alas (a)\n<size=142%>{a} m</size>");
            SetLabelGroup(stakeSlot1Labels, $"Tinggi Alas (t1)\n<size=142%>{tTri} m</size>");
            SetLabelGroup(stakeSlot2Labels, $"Sisi Miring (b)\n<size=142%>{s} m</size>");
            SetLabelGroup(stakeSlot3Labels, $"Panjang (t2)\n<size=142%>{tp} m</size>");
        }

        public void ApplyCylinderStakeLabels(int r, int t)
        {
            SetLabelGroup(stakeSlot0Labels, $"Jari-jari (r)\n<size=142%>{r} m</size>");
            SetLabelGroup(stakeSlot1Labels, $"Tinggi Menara (t)\n<size=142%>{t} m</size>");
        }

        private static void SetLabelGroup(List<TextMeshPro> group, string text)
        {
            if (group == null) return;
            for (int i = 0; i < group.Count; i++)
            {
                if (group[i] != null) group[i].text = text;
            }
        }

        public void PlayShellBuildSequence(Action onComplete = null)
        {
            CacheInitialTransforms();
            if (_animRoutine != null) StopCoroutine(_animRoutine);

            if (!gameObject.activeInHierarchy)
            {
                ApplyShellBuiltImmediate();
                onComplete?.Invoke();
                return;
            }

            _animRoutine = StartCoroutine(ShellBuildRoutine(onComplete));
        }

        public void ApplyShellBuiltImmediate()
        {
            CacheInitialTransforms();
            _shellBuilt = true;
            _volumeFilled = false;
            _isLidTranslucent = true;

            if (usePigeonCubePapercraft)
            {
                if (wireframeRoot != null) wireframeRoot.SetActive(false);
                if (cubeBottomPanel != null) cubeBottomPanel.gameObject.SetActive(true);
                SetFoldingPanelGroupState(cubeWallPanels, active: true, unfolded: false);
                SetFoldingPanelGroupState(cubeTopFlaps, active: true, unfolded: false);
                if (cubeShellCollider != null) cubeShellCollider.enabled = true;
                return;
            }

            if (useTentPrismPapercraft)
            {
                // Pastikan Tahap 1 (kerangka + perbekalan) aktif terlebih dulu
                if (wireframeRoot != null) wireframeRoot.SetActive(false);
                if (tentFloorDeck != null) tentFloorDeck.gameObject.SetActive(true);
                RestoreAndSetActive(tentFramePieces, _tentFrameTargetScales, true);
                RestoreAndSetActive(tentInteriorSupplies, _tentSupplyTargetScales, true);
                if (tentBodyCollider != null) tentBodyCollider.enabled = true;
                _volumeFilled = true;
                _isLidTranslucent = false;

                if (tentCanvasRoot != null)
                {
                    tentCanvasRoot.localPosition = _tentCanvasTargetPos;
                    tentCanvasRoot.localScale = _tentCanvasTargetScale;
                    tentCanvasRoot.gameObject.SetActive(true);
                }
                SetTransformListActive(tentCornerPegs, true);
                SetTransformListActive(tentFlags, true);
                return;
            }

            if (useWindmillCylinderPapercraft)
            {
                if (wireframeRoot != null) wireframeRoot.SetActive(false);
                if (millRadiusFloorMarker != null) millRadiusFloorMarker.SetActive(false);
                RestoreAndSetActive(millStage1ShellPieces, _millShellTargetScales, true);
                if (millStage1Cupola != null) millStage1Cupola.SetActive(true);
                if (millTowerBodyCollider != null) millTowerBodyCollider.enabled = true;
                return;
            }

            if (shellWallPieces != null)
            {
                for (int i = 0; i < shellWallPieces.Count; i++)
                {
                    if (shellWallPieces[i] == null) continue;
                    shellWallPieces[i].localScale = _wallTargetScales[i];
                    shellWallPieces[i].gameObject.SetActive(true);
                }
            }

            if (topLidTransform != null)
            {
                topLidTransform.localPosition = _lidTargetLocalPos;
                topLidTransform.gameObject.SetActive(true);
            }

            if (topLidRenderer != null && translucentLidMaterial != null)
            {
                topLidRenderer.sharedMaterial = translucentLidMaterial;
            }
        }

        private IEnumerator ShellBuildRoutine(Action onComplete)
        {
            AudioSource sfx = GetComponent<AudioSource>();
            if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;

            if (usePigeonCubePapercraft)
            {
                if (wireframeRoot != null) wireframeRoot.SetActive(false);
                if (cubeBottomPanel != null) cubeBottomPanel.gameObject.SetActive(true);

                // Lipat keempat sisi dinding kardus dari posisi rebah (±90°) menjadi tegak (0°)
                SetFoldingPanelGroupState(cubeWallPanels, active: true, unfolded: true);
                for (int i = 0; i < cubeWallPanels.Count; i++)
                {
                    FoldingPanelSpec spec = cubeWallPanels[i];
                    if (spec.pivot == null) continue;

                    AudioClip popClip = Chapter4AudioSynth.GetFencePopClip();
                    if (popClip != null)
                    {
                        sfx.pitch = 0.92f + i * 0.06f;
                        sfx.PlayOneShot(popClip, 0.7f);
                    }

                    Quaternion startRot = Quaternion.Euler(spec.unfoldedLocalEuler);
                    Quaternion endRot = Quaternion.identity;
                    float dur = Mathf.Max(0.12f, wallPieceDuration);
                    float elapsed = 0f;
                    while (elapsed < dur)
                    {
                        elapsed += Time.deltaTime;
                        float t = Mathf.Clamp01(elapsed / dur);
                        float ease = 1f - Mathf.Pow(1f - t, 3f);
                        spec.pivot.localRotation = Quaternion.SlerpUnclamped(startRot, endRot, ease);
                        yield return null;
                    }
                    spec.pivot.localRotation = endRot;
                }

                // Tutup dua daun atap kardus secara bersamaan (-118°/+118° -> 0°)
                SetFoldingPanelGroupState(cubeTopFlaps, active: true, unfolded: true);
                float flapDur = 0.30f;
                float flapElapsed = 0f;
                while (flapElapsed < flapDur)
                {
                    flapElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(flapElapsed / flapDur);
                    float ease = t * t * (3f - 2f * t);
                    for (int i = 0; i < cubeTopFlaps.Count; i++)
                    {
                        FoldingPanelSpec spec = cubeTopFlaps[i];
                        if (spec.pivot == null) continue;
                        spec.pivot.localRotation = Quaternion.SlerpUnclamped(
                            Quaternion.Euler(spec.unfoldedLocalEuler),
                            Quaternion.identity,
                            ease);
                    }
                    yield return null;
                }
                SetFoldingPanelGroupState(cubeTopFlaps, active: true, unfolded: false);

                if (cubeShellCollider != null) cubeShellCollider.enabled = true;
                _shellBuilt = true;
                _isLidTranslucent = true;
                _animRoutine = null;
                onComplete?.Invoke();
                yield break;
            }

            if (useTentPrismPapercraft)
            {
                // Tahap 2 (Luas Permukaan): Kain terpal kanvas jatuh membungkus kerangka + 4 pasak + 2 bendera berkibar
                if (tentCanvasRoot != null)
                {
                    tentCanvasRoot.gameObject.SetActive(true);
                    // Dalam koordinat fbx (-90° X), sumbu tinggi dunia berada pada local Z
                    Vector3 dropStart = _tentCanvasTargetPos + new Vector3(0f, 0f, 2.35f);
                    Vector3 startScale = new Vector3(_tentCanvasTargetScale.x * 1.06f, _tentCanvasTargetScale.y * 1.04f, _tentCanvasTargetScale.z * 0.25f);
                    float dropDur = 0.58f;
                    float elapsed = 0f;
                    while (elapsed < dropDur)
                    {
                        elapsed += Time.deltaTime;
                        float t = Mathf.Clamp01(elapsed / dropDur);
                        float ease = 1f - Mathf.Pow(1f - t, 3f);
                        tentCanvasRoot.localPosition = Vector3.LerpUnclamped(dropStart, _tentCanvasTargetPos, ease);
                        tentCanvasRoot.localScale = Vector3.LerpUnclamped(startScale, _tentCanvasTargetScale, ease);
                        yield return null;
                    }
                    tentCanvasRoot.localPosition = _tentCanvasTargetPos;
                    tentCanvasRoot.localScale = _tentCanvasTargetScale;
                }

                if (tentCornerPegs != null)
                {
                    for (int i = 0; i < tentCornerPegs.Count; i++)
                    {
                        if (tentCornerPegs[i] != null) tentCornerPegs[i].gameObject.SetActive(true);
                        AudioClip popClip = Chapter4AudioSynth.GetFencePopClip();
                        if (popClip != null)
                        {
                            sfx.pitch = 0.95f + i * 0.05f;
                            sfx.PlayOneShot(popClip, 0.55f);
                        }
                        yield return new WaitForSeconds(0.06f);
                    }
                }

                SetTransformListActive(tentFlags, true);
                _shellBuilt = true;
                _isLidTranslucent = false;
                _animRoutine = null;
                onComplete?.Invoke();
                yield break;
            }

            if (useWindmillCylinderPapercraft)
            {
                // Tahap 1 (Luas Permukaan): Hilangkan wireframe & garis fondasi, bangun drum & jendela kaca transparan menara
                if (wireframeRoot != null) wireframeRoot.SetActive(false);
                if (millRadiusFloorMarker != null) millRadiusFloorMarker.SetActive(false);

                if (millStage1ShellPieces != null)
                {
                    for (int i = 0; i < millStage1ShellPieces.Count; i++)
                    {
                        Transform piece = millStage1ShellPieces[i];
                        if (piece == null) continue;
                        Vector3 targetScale = i < _millShellTargetScales.Count ? _millShellTargetScales[i] : Vector3.one;
                        piece.gameObject.SetActive(true);
                        piece.localScale = new Vector3(targetScale.x, targetScale.y, targetScale.z * 0.12f);

                        AudioClip popClip = Chapter4AudioSynth.GetFencePopClip();
                        if (popClip != null)
                        {
                            sfx.pitch = 0.88f + (i % 7) * 0.05f;
                            sfx.PlayOneShot(popClip, 0.55f);
                        }

                        float dur = 0.075f;
                        float elapsed = 0f;
                        while (elapsed < dur)
                        {
                            elapsed += Time.deltaTime;
                            float t = Mathf.Clamp01(elapsed / dur);
                            float ease = 1f - Mathf.Pow(1f - t, 3f);
                            piece.localScale = Vector3.LerpUnclamped(
                                new Vector3(targetScale.x, targetScale.y, targetScale.z * 0.12f),
                                targetScale,
                                ease);
                            yield return null;
                        }
                        piece.localScale = targetScale;
                    }
                }

                if (millStage1Cupola != null) millStage1Cupola.SetActive(true);
                if (millTowerBodyCollider != null) millTowerBodyCollider.enabled = true;

                _shellBuilt = true;
                _isLidTranslucent = true;
                _animRoutine = null;
                onComplete?.Invoke();
                yield break;
            }

            if (shellWallPieces != null)
            {
                for (int i = 0; i < shellWallPieces.Count; i++)
                {
                    Transform piece = shellWallPieces[i];
                    if (piece == null) continue;

                    Vector3 targetScale = _wallTargetScales[i];
                    piece.gameObject.SetActive(true);
                    piece.localScale = new Vector3(targetScale.x, 0.02f, targetScale.z);

                    AudioClip popClip = Chapter4AudioSynth.GetFencePopClip();
                    if (popClip != null)
                    {
                        sfx.pitch = 0.92f + i * 0.06f;
                        sfx.PlayOneShot(popClip, 0.7f);
                    }

                    float dur = Mathf.Max(0.08f, wallPieceDuration);
                    float elapsed = 0f;
                    while (elapsed < dur)
                    {
                        elapsed += Time.deltaTime;
                        float t = Mathf.Clamp01(elapsed / dur);
                        float ease = 1f - Mathf.Pow(1f - t, 3f);
                        piece.localScale = Vector3.LerpUnclamped(
                            new Vector3(targetScale.x, 0.02f, targetScale.z),
                            targetScale,
                            ease);
                        yield return null;
                    }
                    piece.localScale = targetScale;
                }
            }

            // Pasang tutup atas solid terlebih dahulu, lalu ubah menjadi semi-transparan (kertas kalkir)
            if (topLidTransform != null)
            {
                if (topLidRenderer != null && solidLidMaterial != null)
                {
                    topLidRenderer.sharedMaterial = solidLidMaterial;
                }

                topLidTransform.gameObject.SetActive(true);
                Vector3 dropStart = _lidTargetLocalPos + Vector3.up * 1.15f;
                float lidDur = 0.24f;
                float elapsed = 0f;
                while (elapsed < lidDur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / lidDur);
                    float ease = t * t * (3f - 2f * t);
                    topLidTransform.localPosition = Vector3.LerpUnclamped(dropStart, _lidTargetLocalPos, ease);
                    yield return null;
                }
                topLidTransform.localPosition = _lidTargetLocalPos;

                yield return new WaitForSeconds(0.12f);

                // Ubah tutup atas menjadi semi-transparan (kertas kalkir) agar pemain melihat ruang kosong di dalam
                if (topLidRenderer != null && translucentLidMaterial != null)
                {
                    topLidRenderer.sharedMaterial = translucentLidMaterial;
                }
            }

            _shellBuilt = true;
            _isLidTranslucent = true;
            _animRoutine = null;
            onComplete?.Invoke();
        }

        public void PlayVolumeFillSequence(Action onComplete = null)
        {
            CacheInitialTransforms();
            if (!useTentPrismPapercraft && !_shellBuilt) ApplyShellBuiltImmediate();

            if (_animRoutine != null) StopCoroutine(_animRoutine);

            if (!gameObject.activeInHierarchy)
            {
                ApplyVolumeFilledImmediate();
                onComplete?.Invoke();
                return;
            }

            _animRoutine = StartCoroutine(VolumeFillRoutine(onComplete));
        }

        public void ApplyVolumeFilledImmediate()
        {
            CacheInitialTransforms();
            if (!useTentPrismPapercraft)
            {
                ApplyShellBuiltImmediate();
            }
            _volumeFilled = true;
            _isLidTranslucent = false;
            _rotorSpinBoost = false;

            if (usePigeonCubePapercraft)
            {
                if (interiorCubbyRoot != null) interiorCubbyRoot.SetActive(true);
                SetTransformListActive(strawNests, true);
                SetTransformListActive(nestingPigeons, true);
                SetTransformListActive(roofPigeons, true);
                ResetFlyingPigeons(active: true);
                _havePigeonsFlown = true;
                if (Application.isPlaying)
                {
                    if (_flightRoutine != null) StopCoroutine(_flightRoutine);
                    _flightRoutine = StartCoroutine(PigeonFlockLoopRoutine());
                }
                return;
            }

            if (useTentPrismPapercraft)
            {
                if (wireframeRoot != null) wireframeRoot.SetActive(false);
                if (tentFloorDeck != null) tentFloorDeck.gameObject.SetActive(true);
                RestoreAndSetActive(tentFramePieces, _tentFrameTargetScales, true);
                RestoreAndSetActive(tentInteriorSupplies, _tentSupplyTargetScales, true);
                if (tentBodyCollider != null) tentBodyCollider.enabled = true;
                return;
            }

            if (useWindmillCylinderPapercraft)
            {
                if (millStage1Cupola != null) millStage1Cupola.SetActive(false);
                RestoreAndSetActive(millGearFrameAndParts, _millGearFrameTargetScales, true);
                RestoreAndSetActive(millSpinningGears, _millGearTargetScales, true);
                if (millStage2ActivatedRoot != null) millStage2ActivatedRoot.SetActive(true);
                RestoreAndSetActive(millRotorBlades, _millBladeTargetScales, false);
                _bladesMounted = false;
                return;
            }

            if (fillContentRoot != null)
            {
                fillContentRoot.gameObject.SetActive(true);
                fillContentRoot.localScale = _fillFullScale;
            }

            if (topLidRenderer != null && solidLidMaterial != null)
            {
                topLidRenderer.sharedMaterial = solidLidMaterial;
            }

            if (chuteFlowEffect != null)
            {
                chuteFlowEffect.gameObject.SetActive(false);
            }
        }

        public void ApplyWindmillBladesMountedImmediate()
        {
            CacheInitialTransforms();
            if (!_volumeFilled) ApplyVolumeFilledImmediate();
            RestoreAndSetActive(millRotorBlades, _millBladeTargetScales, true);
            _bladesMounted = true;
            _rotorSpinBoost = true;
        }

        public void PlayWindmillBladesMountSequence(Action onComplete = null)
        {
            CacheInitialTransforms();
            if (!useWindmillCylinderPapercraft)
            {
                onComplete?.Invoke();
                return;
            }

            if (!_volumeFilled) ApplyVolumeFilledImmediate();
            if (_animRoutine != null) StopCoroutine(_animRoutine);

            if (!gameObject.activeInHierarchy)
            {
                ApplyWindmillBladesMountedImmediate();
                onComplete?.Invoke();
                return;
            }

            _animRoutine = StartCoroutine(WindmillBladesMountRoutine(onComplete));
        }

        /// <summary>
        /// Helper khusus Edit Mode Inspect & Polish: menampilkan wujud lengkap bangunan (Tahap 1 + Tahap 2 + Tahap 3 Baling-Baling)
        /// tanpa mengubah skala/transform permanen sehingga Play Mode tetap aman otomatis mereset ke wireframe.
        /// </summary>
        public void ApplyEditModeFullPreview(bool showWireframeAlso = false)
        {
            if (useTentPrismPapercraft)
            {
                // Prisma tenda memakai urutan Volume-dulu -> Luas Permukaan (ApplyShellBuiltImmediate menampilkan lengkap!)
                ApplyShellBuiltImmediate();
            }
            else if (useWindmillCylinderPapercraft)
            {
                ApplyVolumeFilledImmediate();
                ApplyWindmillBladesMountedImmediate();
            }
            else
            {
                ApplyVolumeFilledImmediate();
            }

            if (wireframeRoot != null) wireframeRoot.SetActive(showWireframeAlso);
            if (useWindmillCylinderPapercraft && millRadiusFloorMarker != null)
                millRadiusFloorMarker.SetActive(showWireframeAlso);
        }

        /// <summary>
        /// Helper khusus Edit Mode Inspect & Polish untuk meninjau Tahap 2 Menara Kincir (roda gigi & rumah rotor terpasang, hub masih kosong tanpa bilah).
        /// </summary>
        public void ApplyEditModeStage2NoBladesPreview(bool showWireframeAlso = false)
        {
            ResetToInitialWireframeState();
            ApplyVolumeFilledImmediate();

            if (wireframeRoot != null) wireframeRoot.SetActive(showWireframeAlso);
            if (useWindmillCylinderPapercraft && millRadiusFloorMarker != null)
                millRadiusFloorMarker.SetActive(showWireframeAlso);
        }

        /// <summary>
        /// Helper khusus Edit Mode Inspect & Polish: menampilkan wujud Tahap 1 saja
        /// (Kubus = dinding tanpa isi; Tenda Prisma = kerangka & isi tanpa terpal; Menara Tabung = dinding & kupola tanpa roda gigi).
        /// </summary>
        public void ApplyEditModeStage1Preview(bool showWireframeAlso = false)
        {
            ResetToInitialWireframeState();

            if (useTentPrismPapercraft)
            {
                ApplyVolumeFilledImmediate();
            }
            else
            {
                ApplyShellBuiltImmediate();
            }

            if (wireframeRoot != null) wireframeRoot.SetActive(showWireframeAlso);
            if (useWindmillCylinderPapercraft && millRadiusFloorMarker != null)
                millRadiusFloorMarker.SetActive(showWireframeAlso);
        }

        private IEnumerator VolumeFillRoutine(Action onComplete)
        {
            _rotorSpinBoost = true;
            if (chuteFlowEffect != null)
            {
                chuteFlowEffect.gameObject.SetActive(true);
            }

            AudioSource sfx = GetComponent<AudioSource>();
            if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            AudioClip waterClip = Chapter4AudioSynth.GetChalkSuccessClip();
            if (waterClip != null)
            {
                sfx.pitch = 1.0f;
                sfx.PlayOneShot(waterClip, 0.75f);
            }

            if (usePigeonCubePapercraft)
            {
                // 1. Munculkan rak sekat 3x3 & isi penuh dengan kotak-kotak sarang jerami emas
                if (interiorCubbyRoot != null) interiorCubbyRoot.SetActive(true);
                if (strawNests != null)
                {
                    for (int i = 0; i < strawNests.Count; i++)
                    {
                        if (strawNests[i] != null) strawNests[i].gameObject.SetActive(true);
                        yield return new WaitForSeconds(0.055f);
                    }
                }

                // 2. Munculkan merpati pos origami di dalam sarang & atap, lalu terbangkan berkeliling & pulang kembali ke sarang secara siklis
                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.ch5PigeonFlapCoo?.PlayAt(transform.position, 0.88f);
                }
                SetTransformListActive(nestingPigeons, true);
                SetTransformListActive(roofPigeons, true);
                ResetFlyingPigeons(active: true);
                _isLidTranslucent = false;
                _volumeFilled = true;
                _havePigeonsFlown = true;
                if (_flightRoutine != null) StopCoroutine(_flightRoutine);
                _flightRoutine = StartCoroutine(PigeonFlockLoopRoutine());
                _rotorSpinBoost = false;
                _animRoutine = null;
                onComplete?.Invoke();
                yield break;
            }

            if (useTentPrismPapercraft)
            {
                // Tahap 1 (Volume): Hilangkan wireframe, rakit alas & kerangka A-frame tenda, lalu isi perbekalan di dalamnya
                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.ch5TentUnfold?.PlayAt(transform.position, 0.88f);
                }
                if (wireframeRoot != null) wireframeRoot.SetActive(false);
                if (tentFloorDeck != null) tentFloorDeck.gameObject.SetActive(true);

                if (tentFramePieces != null)
                {
                    for (int i = 0; i < tentFramePieces.Count; i++)
                    {
                        Transform piece = tentFramePieces[i];
                        if (piece == null) continue;
                        Vector3 targetScale = i < _tentFrameTargetScales.Count ? _tentFrameTargetScales[i] : Vector3.one;
                        piece.gameObject.SetActive(true);
                        piece.localScale = targetScale * 0.25f;

                        AudioClip popClip = Chapter4AudioSynth.GetFencePopClip();
                        if (popClip != null)
                        {
                            sfx.pitch = 0.88f + (i % 6) * 0.05f;
                            sfx.PlayOneShot(popClip, 0.45f);
                        }

                        float dur = 0.06f;
                        float elapsed = 0f;
                        while (elapsed < dur)
                        {
                            elapsed += Time.deltaTime;
                            float t = Mathf.Clamp01(elapsed / dur);
                            piece.localScale = Vector3.LerpUnclamped(targetScale * 0.25f, targetScale, 1f - Mathf.Pow(1f - t, 3f));
                            yield return null;
                        }
                        piece.localScale = targetScale;
                    }
                }

                // Munculkan perbekalan di dalam tenda secara bertahap (karpet, matras hijau/oranye, lentera, peta, peti)
                if (tentInteriorSupplies != null)
                {
                    for (int i = 0; i < tentInteriorSupplies.Count; i++)
                    {
                        Transform item = tentInteriorSupplies[i];
                        if (item == null) continue;
                        Vector3 targetScale = i < _tentSupplyTargetScales.Count ? _tentSupplyTargetScales[i] : Vector3.one;
                        item.gameObject.SetActive(true);
                        item.localScale = targetScale * 0.2f;

                        float dur = 0.08f;
                        float elapsed = 0f;
                        while (elapsed < dur)
                        {
                            elapsed += Time.deltaTime;
                            float t = Mathf.Clamp01(elapsed / dur);
                            item.localScale = Vector3.LerpUnclamped(targetScale * 0.2f, targetScale, 1f - Mathf.Pow(1f - t, 2f));
                            yield return null;
                        }
                        item.localScale = targetScale;
                    }
                }

                if (tentBodyCollider != null) tentBodyCollider.enabled = true;
                _volumeFilled = true;
                _isLidTranslucent = false;
                _rotorSpinBoost = false;
                _animRoutine = null;
                onComplete?.Invoke();
                yield break;
            }

            if (useWindmillCylinderPapercraft)
            {
                // Tahap 2 (Volume): Ganti kupola menjadi rumah rotor, rakit sangkar & roda gigi dari bawah ke atas, lalu aktifkan kincir & dekorasi
                if (millStage1Cupola != null) millStage1Cupola.SetActive(false);

                RestoreAndSetActive(millGearFrameAndParts, _millGearFrameTargetScales, true);
                if (millSpinningGears != null)
                {
                    for (int i = 0; i < millSpinningGears.Count; i++)
                    {
                        Transform gear = millSpinningGears[i];
                        if (gear == null) continue;
                        Vector3 targetScale = i < _millGearTargetScales.Count ? _millGearTargetScales[i] : Vector3.one;
                        gear.gameObject.SetActive(true);
                        gear.localScale = targetScale * 0.20f;

                        AudioClip popClip = Chapter4AudioSynth.GetFencePopClip();
                        if (popClip != null)
                        {
                            sfx.pitch = 0.80f + i * 0.06f;
                            sfx.PlayOneShot(popClip, 0.58f);
                        }

                        float dur = 0.085f;
                        float elapsed = 0f;
                        while (elapsed < dur)
                        {
                            elapsed += Time.deltaTime;
                            float t = Mathf.Clamp01(elapsed / dur);
                            gear.localScale = Vector3.LerpUnclamped(targetScale * 0.20f, targetScale, 1f - Mathf.Pow(1f - t, 3f));
                            yield return null;
                        }
                        gear.localScale = targetScale;
                    }
                }

                if (millStage2ActivatedRoot != null)
                {
                    millStage2ActivatedRoot.SetActive(true);
                }
                RestoreAndSetActive(millRotorBlades, _millBladeTargetScales, false);

                _isLidTranslucent = false;
                _volumeFilled = true;
                _bladesMounted = false;
                _rotorSpinBoost = false;
                _animRoutine = null;
                onComplete?.Invoke();
                yield break;
            }

            if (fillContentRoot != null)
            {
                fillContentRoot.gameObject.SetActive(true);
                Vector3 startScale = new Vector3(_fillFullScale.x, 0.02f, _fillFullScale.z);
                fillContentRoot.localScale = startScale;

                float dur = Mathf.Max(0.25f, fillDuration);
                float elapsed = 0f;
                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / dur);
                    float ease = t * t * (3f - 2f * t);
                    fillContentRoot.localScale = Vector3.LerpUnclamped(startScale, _fillFullScale, ease);
                    yield return null;
                }
                fillContentRoot.localScale = _fillFullScale;
            }

            if (chuteFlowEffect != null)
            {
                chuteFlowEffect.gameObject.SetActive(false);
            }

            // Setelah ruang dalam terisi penuh, tutup atas kembali solid / terkunci rapat
            if (topLidRenderer != null && solidLidMaterial != null)
            {
                topLidRenderer.sharedMaterial = solidLidMaterial;
            }

            _isLidTranslucent = false;
            _volumeFilled = true;
            _rotorSpinBoost = false;
            _animRoutine = null;
            onComplete?.Invoke();
        }

        private IEnumerator WindmillBladesMountRoutine(Action onComplete)
        {
            AudioSource sfx = GetComponent<AudioSource>();
            if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;

            if (millStage2ActivatedRoot != null && !millStage2ActivatedRoot.activeSelf)
            {
                millStage2ActivatedRoot.SetActive(true);
            }

            if (millRotorBlades != null)
            {
                for (int i = 0; i < millRotorBlades.Count; i++)
                {
                    Transform blade = millRotorBlades[i];
                    if (blade == null) continue;
                    Vector3 targetScale = i < _millBladeTargetScales.Count ? _millBladeTargetScales[i] : Vector3.one;
                    blade.gameObject.SetActive(true);
                    blade.localScale = targetScale * 0.14f;

                    AudioClip popClip = Chapter4AudioSynth.GetFencePopClip();
                    if (popClip != null)
                    {
                        sfx.pitch = 0.94f + i * 0.08f;
                        sfx.PlayOneShot(popClip, 0.65f);
                    }

                    const float dur = 0.11f;
                    float elapsed = 0f;
                    while (elapsed < dur)
                    {
                        elapsed += Time.deltaTime;
                        float t = Mathf.Clamp01(elapsed / dur);
                        float ease = 1f - Mathf.Pow(1f - t, 3f);
                        blade.localScale = Vector3.LerpUnclamped(targetScale * 0.14f, targetScale, ease);
                        yield return null;
                    }
                    blade.localScale = targetScale;
                }
            }

            AudioClip successClip = Chapter4AudioSynth.GetChalkSuccessClip();
            if (successClip != null)
            {
                sfx.pitch = 1.0f;
                sfx.PlayOneShot(successClip, 0.72f);
            }

            if (Application.isPlaying && millStage2ActivatedRoot != null)
            {
                var lib = PolyAndOlly.Audio.AudioManager.Library;
                if (lib != null && lib.ch5WindmillLoop != null)
                {
                    var wmLoop = millStage2ActivatedRoot.GetComponent<AudioSource>();
                    if (wmLoop == null)
                    {
                        wmLoop = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(millStage2ActivatedRoot, lib.ch5WindmillLoop, 0.44f, 6f, 28f, 1.0f);
                    }
                    if (wmLoop != null && !wmLoop.isPlaying)
                    {
                        wmLoop.Play();
                    }
                }
            }

            _bladesMounted = true;
            _rotorSpinBoost = true;
            _animRoutine = null;
            onComplete?.Invoke();
        }

        public void PulsePlotError()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_errorRoutine != null) StopCoroutine(_errorRoutine);
            _errorRoutine = StartCoroutine(PulseErrorRoutine());
        }

        private IEnumerator PulseErrorRoutine()
        {
            if (wireframeRenderers != null && wireframeErrorMat != null)
            {
                for (int i = 0; i < wireframeRenderers.Count; i++)
                {
                    if (wireframeRenderers[i] != null)
                        wireframeRenderers[i].sharedMaterial = wireframeErrorMat;
                }
            }

            yield return new WaitForSeconds(0.55f);

            if (wireframeRenderers != null && wireframeNormalMat != null)
            {
                for (int i = 0; i < wireframeRenderers.Count; i++)
                {
                    if (wireframeRenderers[i] != null)
                        wireframeRenderers[i].sharedMaterial = wireframeNormalMat;
                }
            }
            _errorRoutine = null;
        }

        private static readonly Vector3[] s_PigeonHomePerches =
        {
            new Vector3(-0.78f,  0.52f, 3.42f),
            new Vector3( 0.82f, -0.68f, 3.42f),
            new Vector3(-0.88f, -0.78f, 2.38f),
            new Vector3( 0.88f,  0.72f, 2.38f),
        };

        /// <summary>
        /// Animasi berulang di koordinat lokal OrigamiPigeons_Flying (Z-up Blender):
        /// Lepas landas dari sarang/atap -> terbang melingkar & menanjak dengan kepakan sayap ->
        /// menukik mendarat kembali ke sarang -> beristirahat sebentar -> lepas landas lagi!
        /// </summary>
        private IEnumerator PigeonFlockLoopRoutine()
        {
            if (flyingPigeons == null || flyingPigeons.Count == 0) yield break;

            float cycleDur = Mathf.Max(6.0f, pigeonCycleDuration);
            float elapsed = 0f;

            while (_volumeFilled && usePigeonCubePapercraft)
            {
                elapsed += Time.deltaTime;

                for (int i = 0; i < flyingPigeons.Count; i++)
                {
                    Transform p = flyingPigeons[i];
                    if (p == null) continue;

                    Vector3 baseScale = i < _flyingStartLocalScale.Count ? _flyingStartLocalScale[i] : Vector3.one;
                    Vector3 homePos = s_PigeonHomePerches[i % s_PigeonHomePerches.Length];

                    // Stagger waktu berangkat tiap merpati agar kawanan terlihat alami
                    float phaseTime = (elapsed + i * 1.45f) % cycleDur;
                    float u = phaseTime / cycleDur;

                    // [0.00..0.78] = Terbang melingkar keluar lalu pulang ke sarang
                    // [0.78..1.00] = Hinggap tenang di sarang / atap Rumah Merpati
                    const float flyEndU = 0.78f;
                    if (u >= flyEndU)
                    {
                        float restT = (u - flyEndU) / (1f - flyEndU);
                        p.localPosition = homePos;
                        Vector3 outward = new Vector3(homePos.x, homePos.y, 0f);
                        if (outward.sqrMagnitude < 0.01f) outward = Vector3.down;
                        Quaternion perchLook = Quaternion.LookRotation(outward.normalized, Vector3.forward) * Quaternion.Euler(-90f, 0f, 0f);
                        float idleBob = Mathf.Sin(restT * Mathf.PI * 4f + i) * 7f;
                        p.localRotation = perchLook * Quaternion.Euler(0f, 0f, idleBob);
                        p.localScale = baseScale;
                        continue;
                    }

                    float f = u / flyEndU; // [0..1] satu putaran terbang penuh berangkat & pulang
                    float dtEps = 0.01f;
                    Vector3 posNow = EvaluatePigeonOrbitPoint(f, i, homePos);
                    Vector3 posNext = EvaluatePigeonOrbitPoint(Mathf.Min(1f, f + dtEps), i, homePos);
                    Vector3 posPrev = EvaluatePigeonOrbitPoint(Mathf.Max(0f, f - dtEps), i, homePos);

                    p.localPosition = posNow;

                    Vector3 vel = posNext - posPrev;
                    if (vel.sqrMagnitude > 0.00001f)
                    {
                        // Di mesh OrigamiPigeon, paruh menghadap -Y lokal & punggung +Z lokal -> LookRotation * Euler(-90, 0, 0)
                        Quaternion baseAim = Quaternion.LookRotation(vel.normalized, Vector3.forward) * Quaternion.Euler(-90f, 0f, 0f);
                        float wingFlapDeg = Mathf.Sin(elapsed * (16f + i * 1.5f) + i) * 16f;
                        float bankDeg = Mathf.Sin(f * Mathf.PI * 2f) * 20f * ((i % 2 == 0) ? 1f : -1f);
                        p.localRotation = baseAim * Quaternion.AngleAxis(bankDeg + wingFlapDeg * 0.45f, Vector3.down);
                    }

                    // Denyut harmonik lebar & ketebalan sayap sebagai efek kepakan sayap
                    float flapWave = Mathf.Sin(elapsed * (17f + i * 1.5f) + i * 0.9f);
                    p.localScale = new Vector3(
                        baseScale.x * (1f + 0.14f * flapWave),
                        baseScale.y,
                        baseScale.z * (1f - 0.24f * flapWave));
                }

                yield return null;
            }

            _flightRoutine = null;
        }

        private static Vector3 EvaluatePigeonOrbitPoint(float f, int birdIndex, Vector3 homePos)
        {
            // Envelope halus 0 -> 1 -> 0 saat berangkat dan mendarat kembali ke sarang
            float radEnv = Mathf.Sin(f * Mathf.PI);
            float climbEnv = Mathf.Pow(Mathf.Sin(f * Mathf.PI), 0.72f);

            float dirSign = (birdIndex % 2 == 0) ? 1f : -1f;
            float angle = dirSign * (f * Mathf.PI * 2f) + birdIndex * 1.15f;

            float radiusX = (6.2f + birdIndex * 1.25f) * radEnv;
            float radiusY = (4.8f + birdIndex * 0.95f) * radEnv;
            float peakAlt = (3.4f + birdIndex * 0.75f) * climbEnv + Mathf.Sin(f * Mathf.PI * 3f + birdIndex) * 0.55f * radEnv;

            return new Vector3(
                homePos.x + Mathf.Cos(angle) * radiusX,
                homePos.y + Mathf.Sin(angle) * radiusY,
                homePos.z + peakAlt);
        }

        private static void SetFoldingPanelGroupState(List<FoldingPanelSpec> panels, bool active, bool unfolded)
        {
            if (panels == null) return;
            for (int i = 0; i < panels.Count; i++)
            {
                Transform t = panels[i].pivot;
                if (t == null) continue;
                t.gameObject.SetActive(active);
                t.localRotation = unfolded ? Quaternion.Euler(panels[i].unfoldedLocalEuler) : Quaternion.identity;
            }
        }

        private static void SetTransformListActive(List<Transform> list, bool active)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null) list[i].gameObject.SetActive(active);
            }
        }

        private static void RestoreAndSetActive(List<Transform> list, List<Vector3> scales, bool active)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                Transform t = list[i];
                if (t == null) continue;
                if (i < scales.Count) t.localScale = scales[i];
                t.gameObject.SetActive(active);
            }
        }

        private void ResetFlyingPigeons(bool active)
        {
            if (flyingPigeons == null) return;
            for (int i = 0; i < flyingPigeons.Count; i++)
            {
                Transform p = flyingPigeons[i];
                if (p == null) continue;
                if (i < _flyingStartLocalPos.Count) p.localPosition = _flyingStartLocalPos[i];
                if (i < _flyingStartLocalRot.Count) p.localRotation = _flyingStartLocalRot[i];
                if (i < _flyingStartLocalScale.Count) p.localScale = _flyingStartLocalScale[i];
                p.gameObject.SetActive(active);
            }
            if (nestingPigeons != null)
            {
                for (int i = 0; i < nestingPigeons.Count; i++)
                {
                    if (nestingPigeons[i] != null && i < _nestStartLocalRot.Count)
                        nestingPigeons[i].localRotation = _nestStartLocalRot[i];
                }
            }
            if (roofPigeons != null)
            {
                for (int i = 0; i < roofPigeons.Count; i++)
                {
                    if (roofPigeons[i] != null && i < _roofStartLocalRot.Count)
                        roofPigeons[i].localRotation = _roofStartLocalRot[i];
                }
            }
        }
    }
}
