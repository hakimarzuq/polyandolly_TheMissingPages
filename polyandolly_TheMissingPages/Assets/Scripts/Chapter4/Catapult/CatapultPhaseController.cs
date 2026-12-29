using System;
using System.Collections;
using System.Collections.Generic;
using Chapter1.Common;
using Chapter4.AreaPerimeter;
using PolyAndOlly.Lobby;
using PolyAndOlly.Player;
using PolyAndOlly.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chapter4.Catapult
{
    public enum CatapultPhaseState
    {
        LockedByNpc = 0,
        Step1_CubeVolume = 1,
        AnimatingCube = 2,
        Step2_BalokArea = 3,
        AnimatingBalok = 4,
        Step3_BallArea = 5,
        AnimatingBall = 6,
        Step4_Pumping = 7,
        Step5_BoardingCountdown = 8,
        Step6_ExhaustAndLaunch = 9,
        Completed = 10
    }

    /// <summary>
    /// Controller lengkap Fase 3 Chapter 4 (Katapel Jungkat-Jungkit Pelontar Bola Kardus ke Pulau 4):
    /// 1) Tiang penyangga tengah (pivot murni tanpa selang) berdiri sejak awal.
    /// 2) Pemain merakit 3 komponen utama via keypad & papan blueprint:
    ///    - Kotak Pemberat Kubus (terbuka di atas + karung pemberat): V = s³ (s=5 dm -> 125 dm³)
    ///    - Tongkat/Lengan Pelontar Balok: Lp = 2(pl + pt + lt) (50x20x20 cm -> 4800 cm²)
    ///    - Kapsul Bola Kardus berpintu bundar: Lp = 4πr² (π=22/7, r=7 dm -> 616 dm²)
    /// 3) Pompa Biru L & R mengokang Dongkrak Akordeon (Bellows Armature) hingga jarum Manometer masuk zona hijau SIAP.
    /// 4) Lengan miring ke belakang sehingga Kapsul Bola turun menempel tanah & pintu bundar terbuka.
    /// 5) Poly & Olly masuk ke kapsul -> pintu menutup -> hitung mundur 3..2..1 -> tali menarik tuas merah ->
    ///    PSSHHH! uap menyembur keluar -> kotak pemberat jatuh bebas -> kapsul melambung parabolis & memantul di Pulau 4!
    /// </summary>
    public class CatapultPhaseController : MonoBehaviour
    {
        [Header("Phase Identity & Math Config")]
        [SerializeField] private int phaseIndex = 2;
        [SerializeField] private string phaseTitle = "FASE 3 : KATAPEL BOLA KARDUS";
        [SerializeField] private string npcDisplayName = "Pak Insinyur Bima";
        [SerializeField] private int cubeSideDm = 5;
        [SerializeField] private int balokLengthCm = 50;
        [SerializeField] private int balokWidthCm = 20;
        [SerializeField] private int balokHeightCm = 20;
        [SerializeField] private int ballRadiusDm = 7;

        [Header("Blueprint Materials")]
        [SerializeField] private Material stage1CubeBlueprintMat;
        [SerializeField] private Material stage2BalokBlueprintMat;
        [SerializeField] private Material stage3BallBlueprintMat;

        [Header("Scene References")]
        [SerializeField] private TutorialNpc phaseNpc;
        [SerializeField] private PaperNumberGrid paperGrid;
        [SerializeField] private ChalkboardController chalkboard;
        [SerializeField] private SimpleCheckpoint targetIsland4Checkpoint;
        [SerializeField] private CatapultFigcraftHUD figcraftHud;

        [Header("Catapult Model Hierarchy")]
        [SerializeField] private Transform catapultModelRoot;
        [SerializeField] private GameObject wireframeGuideRoot;
        [SerializeField] private List<Renderer> wireframeRenderers = new List<Renderer>();
        [SerializeField] private Material wireframeNormalMat;
        [SerializeField] private Material wireframeErrorMat;
        [SerializeField] private Transform seesawArmPivot;
        [SerializeField] private Transform cubeWeightAnchor;
        [SerializeField] private GameObject cubeBoxShellGo;
        [SerializeField] private GameObject cubeWeightSacksGo;
        [SerializeField] private GameObject armBalokShellGo;
        [SerializeField] private GameObject ballCradleRingGo;
        [SerializeField] private Transform ballCapsuleRoot;
        [SerializeField] private Transform ballDoorHingePivot;
        [SerializeField] private Collider boardingTriggerCollider;

        [Header("Pneumatics, Bellows & Valve")]
        [SerializeField] private CatapultPumpPad pumpLeft;
        [SerializeField] private CatapultPumpPad pumpRight;
        [SerializeField] private Transform bellowsTopPlungerBone;
        [SerializeField] private Transform manometerNeedlePivot;
        [SerializeField] private Transform exhaustRedLeverPivot;
        [SerializeField] private Transform exhaustHornTransform;

        [Header("3D Dimension Stakes")]
        [SerializeField] private List<TextMeshPro> cubeStakeLabels = new List<TextMeshPro>();
        [SerializeField] private List<TextMeshPro> balokStakeLabels = new List<TextMeshPro>();
        [SerializeField] private List<TextMeshPro> ballStakeLabels = new List<TextMeshPro>();
        [SerializeField] private List<GameObject> cubeStakeObjects = new List<GameObject>();
        [SerializeField] private List<GameObject> balokStakeObjects = new List<GameObject>();
        [SerializeField] private List<GameObject> ballStakeObjects = new List<GameObject>();

        [Header("Pump, Tilt & Parabolic Flight Tuning")]
        [SerializeField] private float totalPumpsRequired = 6f;
        [SerializeField] private float alternatingPumpValue = 1.0f;
        [SerializeField] private float samePumpValue = 0.45f;
        [SerializeField] private float cockedArmTiltDegrees = 20f;
        [SerializeField] private float launchSnapTiltDegrees = 34f;
        [SerializeField] private float countdownDuration = 3.0f;
        [SerializeField] private Vector3 island4LandingWorldPos = new Vector3(0f, 1.55f, 181.0f);
        [SerializeField] private float flightDuration = 2.20f;
        [SerializeField] private float flightApexHeight = 16.5f;

        [Header("Boarding Trigger Settings")]
        [SerializeField] private float boardingDetectRadius = 3.6f;
        [SerializeField] private InteractableUI boardingInteractUI;

        private const float MinBoardingDetectRadius = 3.6f;
        private float EffectiveBoardingRadius => Mathf.Max(boardingDetectRadius, MinBoardingDetectRadius);

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private const string KeypadHint =
            "Injak angka 0-9 di bawah, HAPUS untuk koreksi, dan ENTER untuk memeriksa jawaban!";
        private const string WrongHint = "Jawabanmu kurang tepat, perhatikan ukuran di patok lalu hitung lagi!";
        private const string StackedPiFraction = "22/7";

        private CatapultPhaseState _state = CatapultPhaseState.LockedByNpc;
        private bool _npcUnlocked;
        private string _typedInput = string.Empty;

        private float _pressure01;
        private float _displayedPressure01;
        private string _lastPumpPadId = "";
        private bool _polyBoarded;
        private bool _ollyBoarded;
        private BasePlayerController _polyPlayer;
        private BasePlayerController _ollyPlayer;
        private Vector3 _ballCapsuleRestLocalPos;
        private Quaternion _ballCapsuleRestLocalRot;
        private Transform _ballCapsuleOriginalParent;
        private Quaternion _armRestLocalRot;
        private Quaternion _doorRestLocalRot;
        private Quaternion _needleRestLocalRot;
        private Quaternion _leverRestLocalRot;
        private Vector3 _plungerRestLocalPos;
        private Vector3 _armPitchAxisLocal = Vector3.right;
        private Vector3 _doorOpenAxisLocal = Vector3.right;
        private Vector3 _needleSweepAxisLocal = Vector3.forward;
        private Vector3 _leverPullAxisLocal = Vector3.right;
        private Vector3 _plungerUpAxisLocal = Vector3.up;
        private float _cockedSign = 1f;
        private float _doorOpenSign = 1f;
        private float _doorOpenProgress;
        private bool _restCached;
        private ParticleSystem _steamVfx;
        private ParticleSystem _confettiVfx;
        private ParticleSystem _flightTrailVfx;
        private ParticleSystem _landingDustVfx;
        private Coroutine _activeRoutine;
        private Coroutine _errorPulseRoutine;
        private Transform _boardingPromptAnchor;
        private Vector3 _polyPreMountScale = Vector3.one;
        private Vector3 _ollyPreMountScale = Vector3.one;
        private RigidbodyInterpolation _polyPreMountInterp = RigidbodyInterpolation.Interpolate;
        private RigidbodyInterpolation _ollyPreMountInterp = RigidbodyInterpolation.Interpolate;

        public static CatapultPhaseController Instance { get; private set; }
        public CatapultPhaseState CurrentState => _state;
        public TutorialNpc PhaseNpc => phaseNpc;
        public bool IsCompleted => _state == CatapultPhaseState.Completed;
        public int ExpectedCubeVolume => cubeSideDm * cubeSideDm * cubeSideDm;
        public int ExpectedBalokSurfaceArea => 2 * (
            balokLengthCm * balokWidthCm +
            balokLengthCm * balokHeightCm +
            balokWidthCm * balokHeightCm);
        public int ExpectedBallSurfaceArea => 4 * 22 * ballRadiusDm * ballRadiusDm / 7;

        public event Action<CatapultPhaseController> OnPhaseStateChanged;
        public event Action<CatapultPhaseController> OnPhaseCompleted;

        public static bool IsPlayerClaimingInteract(BasePlayerController player)
        {
            if (Instance == null || player == null) return false;
            if (Instance._state != CatapultPhaseState.Step5_BoardingCountdown) return false;
            if (Instance._polyBoarded && Instance._ollyBoarded) return false;
            if (player.IsMountedVehicle || !player.gameObject.activeInHierarchy) return false;
            if (player.Type == PlayerType.Poly && Instance._polyBoarded) return false;
            if (player.Type == PlayerType.Olly && Instance._ollyBoarded) return false;

            return Instance.IsPlayerWithinBoardingRange(player.transform.position);
        }

        private Vector3 GetBoardingCenter()
        {
            if (ballDoorHingePivot != null && ballCapsuleRoot != null)
            {
                Vector3 ballPos = ballCapsuleRoot.position;
                Vector3 doorPos = ballDoorHingePivot.position;
                Vector3 outwardXZ = new Vector3(doorPos.x - ballPos.x, 0f, doorPos.z - ballPos.z);
                if (outwardXZ.sqrMagnitude < 0.001f)
                    outwardXZ = (catapultModelRoot != null ? -catapultModelRoot.forward : Vector3.back);
                else
                    outwardXZ.Normalize();

                Vector3 entrance = doorPos + outwardXZ * 0.75f;
                entrance.y = doorPos.y + 0.35f;
                return entrance;
            }
            if (ballDoorHingePivot != null)
                return ballDoorHingePivot.position + Vector3.up * 0.35f;
            if (ballCapsuleRoot != null)
                return ballCapsuleRoot.position;
            return transform.position;
        }

        private bool IsPlayerWithinBoardingRange(Vector3 playerPos)
        {
            Vector3 anchor = GetBoardingCenter();
            float dx = playerPos.x - anchor.x;
            float dz = playerPos.z - anchor.z;
            float maxR = EffectiveBoardingRadius;
            return (dx * dx + dz * dz) <= (maxR * maxR) && Mathf.Abs(playerPos.y - anchor.y) <= 3.5f;
        }

        private void UpdateBoardingPromptAnchorTransform()
        {
            if (_boardingPromptAnchor == null) return;
            _boardingPromptAnchor.position = GetBoardingCenter();
            _boardingPromptAnchor.rotation = Quaternion.identity;
        }

        private void Awake()
        {
            Instance = this;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            if (figcraftHud == null) figcraftHud = GetComponent<CatapultFigcraftHUD>();
            if (figcraftHud == null) figcraftHud = gameObject.AddComponent<CatapultFigcraftHUD>();

            CacheRestAndCalibrateAxes();
            EnsureAllParticles();
            EnsureBoardingInteractUI();
            BindListeners();
        }

        private void Start()
        {
            InitializeLockState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnbindListeners();
        }

        private void CacheRestAndCalibrateAxes()
        {
            if (_restCached) return;

            if (seesawArmPivot != null)
            {
                _armRestLocalRot = seesawArmPivot.localRotation;
                Transform refFrame = catapultModelRoot != null ? catapultModelRoot : transform;
                _armPitchAxisLocal = seesawArmPivot.InverseTransformDirection(refFrame.right).normalized;
                if (_armPitchAxisLocal.sqrMagnitude < 0.01f) _armPitchAxisLocal = Vector3.right;

                // Determine sign of angle around _armPitchAxisLocal that raises CubeWeightAnchor (World +Y) & lowers BallCapsule (World -Y)
                if (cubeWeightAnchor != null)
                {
                    float yBefore = cubeWeightAnchor.position.y;
                    seesawArmPivot.localRotation = _armRestLocalRot * Quaternion.AngleAxis(10f, _armPitchAxisLocal);
                    float yAfter = cubeWeightAnchor.position.y;
                    seesawArmPivot.localRotation = _armRestLocalRot;
                    _cockedSign = (yAfter >= yBefore) ? 1f : -1f;
                }
            }

            if (ballCapsuleRoot != null)
            {
                _ballCapsuleOriginalParent = ballCapsuleRoot.parent;
                _ballCapsuleRestLocalPos = ballCapsuleRoot.localPosition;
                _ballCapsuleRestLocalRot = ballCapsuleRoot.localRotation;
            }

            if (ballDoorHingePivot != null)
            {
                _doorRestLocalRot = ballDoorHingePivot.localRotation;
                _doorOpenAxisLocal = Vector3.right;
                // Choose sign so opening tilts hatch top outward toward horizontal/ground
                Vector3 testUp = ballDoorHingePivot.TransformDirection(Quaternion.AngleAxis(45f, _doorOpenAxisLocal) * Vector3.up);
                Vector3 testNeg = ballDoorHingePivot.TransformDirection(Quaternion.AngleAxis(-45f, _doorOpenAxisLocal) * Vector3.up);
                Vector3 outward = ballCapsuleRoot != null
                    ? (ballDoorHingePivot.position - ballCapsuleRoot.position).normalized
                    : Vector3.left;
                _doorOpenSign = Vector3.Dot(testUp, outward) >= Vector3.Dot(testNeg, outward) ? 1f : -1f;
            }

            if (bellowsTopPlungerBone != null)
            {
                _plungerRestLocalPos = bellowsTopPlungerBone.localPosition;
                _plungerUpAxisLocal = bellowsTopPlungerBone.parent.InverseTransformDirection(Vector3.up).normalized;
                if (_plungerUpAxisLocal.sqrMagnitude < 0.01f) _plungerUpAxisLocal = Vector3.up;
            }

            if (manometerNeedlePivot != null)
            {
                _needleRestLocalRot = manometerNeedlePivot.localRotation;
                Transform refFrame = catapultModelRoot != null ? catapultModelRoot : transform;
                _needleSweepAxisLocal = manometerNeedlePivot.InverseTransformDirection(Vector3.forward).normalized;
                if (_needleSweepAxisLocal.sqrMagnitude < 0.01f) _needleSweepAxisLocal = Vector3.forward;

                // Ensure +60 deg rotates needle tip toward World Right (+X) Green SIAP zone!
                Vector3 upPlus = manometerNeedlePivot.TransformDirection(Quaternion.AngleAxis(45f, _needleSweepAxisLocal) * Vector3.up);
                Vector3 upMinus = manometerNeedlePivot.TransformDirection(Quaternion.AngleAxis(-45f, _needleSweepAxisLocal) * Vector3.up);
                if (Vector3.Dot(upMinus, Vector3.right) > Vector3.Dot(upPlus, Vector3.right))
                {
                    _needleSweepAxisLocal = -_needleSweepAxisLocal;
                }
            }

            if (exhaustRedLeverPivot != null)
            {
                _leverRestLocalRot = exhaustRedLeverPivot.localRotation;
                Transform refFrame = catapultModelRoot != null ? catapultModelRoot : transform;
                _leverPullAxisLocal = exhaustRedLeverPivot.InverseTransformDirection(refFrame.right).normalized;
                if (_leverPullAxisLocal.sqrMagnitude < 0.01f) _leverPullAxisLocal = Vector3.right;
            }

            _restCached = true;
        }

        private void EnsureAllParticles()
        {
            Shader psShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");

            if (_steamVfx == null && exhaustHornTransform != null)
            {
                GameObject sGo = new GameObject("ExhaustSteam_VFX");
                sGo.transform.SetParent(exhaustHornTransform, false);
                sGo.transform.localPosition = new Vector3(-0.3f, 0f, 0f);
                _steamVfx = sGo.AddComponent<ParticleSystem>();
                _steamVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = _steamVfx.main;
                m.playOnAwake = false;
                m.loop = false;
                m.duration = 0.8f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 12.0f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.95f);
                m.startColor = new Color(0.95f, 0.98f, 1f, 0.88f);
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = _steamVfx.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 22f;
                sh.radius = 0.18f;
                sh.rotation = new Vector3(0f, -90f, 0f);
                var em = _steamVfx.emission;
                em.enabled = false;
                ApplyParticleMat(sGo, psShader, new Color(0.96f, 0.98f, 1f, 0.88f));
            }

            if (_confettiVfx == null)
            {
                GameObject cGo = new GameObject("AssemblyConfetti_VFX");
                cGo.transform.SetParent(transform, false);
                cGo.transform.localPosition = new Vector3(0f, 3.2f, 0f);
                _confettiVfx = cGo.AddComponent<ParticleSystem>();
                _confettiVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = _confettiVfx.main;
                m.playOnAwake = false;
                m.loop = false;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(3.8f, 7.8f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
                m.gravityModifier = 0.75f;
                m.startRotation3D = true;
                m.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                m.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                m.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                m.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.0f, 0.84f, 0.25f, 1f),
                    new Color(0.28f, 0.88f, 1.0f, 1f));
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                var rot = _confettiVfx.rotationOverLifetime;
                rot.enabled = true;
                rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
                rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
                rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
                var em = _confettiVfx.emission;
                em.enabled = false;
                ApplyOrigamiConfettiRenderer(cGo);
            }

            if (_flightTrailVfx == null && ballCapsuleRoot != null)
            {
                GameObject fGo = new GameObject("BallFlightTrail_VFX");
                fGo.transform.SetParent(ballCapsuleRoot, false);
                _flightTrailVfx = fGo.AddComponent<ParticleSystem>();
                _flightTrailVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = _flightTrailVfx.main;
                m.playOnAwake = false;
                m.loop = true;
                m.startLifetime = 0.55f;
                m.startSpeed = 1.2f;
                m.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.42f);
                m.startColor = new Color(0.75f, 0.95f, 1f, 0.82f);
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = _flightTrailVfx.emission;
                em.rateOverTime = 28f;
                ApplyParticleMat(fGo, psShader, new Color(0.78f, 0.96f, 1f, 0.82f));
                _flightTrailVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (_landingDustVfx == null)
            {
                GameObject dGo = new GameObject("LandingDust_VFX");
                dGo.transform.SetParent(transform, false);
                _landingDustVfx = dGo.AddComponent<ParticleSystem>();
                _landingDustVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = _landingDustVfx.main;
                m.playOnAwake = false;
                m.loop = false;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 6.8f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.65f);
                m.gravityModifier = 0.4f;
                m.startColor = new Color(0.92f, 0.84f, 0.68f, 0.85f);
                m.simulationSpace = ParticleSystemSimulationSpace.World;
                var sh = _landingDustVfx.shape;
                sh.shapeType = ParticleSystemShapeType.Circle;
                sh.radius = 1.2f;
                var em = _landingDustVfx.emission;
                em.enabled = false;
                ApplyParticleMat(dGo, psShader, new Color(0.92f, 0.85f, 0.72f, 0.85f));
            }
        }

        private static Texture2D _cachedSoftPuffTex;
        private static Mesh _cachedOrigamiConfettiMesh;

        private static Texture2D GetOrCreateSoftPuffTexture()
        {
            if (_cachedSoftPuffTex != null) return _cachedSoftPuffTex;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y - (size - 1) * 0.5f) / ((size - 1) * 0.5f);
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - (size - 1) * 0.5f) / ((size - 1) * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _cachedSoftPuffTex = tex;
            return _cachedSoftPuffTex;
        }

        private static Mesh GetOrCreateOrigamiConfettiMesh()
        {
            if (_cachedOrigamiConfettiMesh != null) return _cachedOrigamiConfettiMesh;
            Mesh m = new Mesh { name = "OrigamiTriangleConfetti" };
            m.vertices = new[]
            {
                new Vector3(0f, 0.5f, 0f),
                new Vector3(0.38f, -0.35f, 0.06f),
                new Vector3(-0.38f, -0.35f, -0.06f),
                new Vector3(0f, 0.5f, 0f),
                new Vector3(-0.38f, -0.35f, -0.06f),
                new Vector3(0.38f, -0.35f, 0.06f)
            };
            m.triangles = new[] { 0, 1, 2, 3, 4, 5 };
            m.RecalculateNormals();
            _cachedOrigamiConfettiMesh = m;
            return _cachedOrigamiConfettiMesh;
        }

        private static void ApplyOrigamiConfettiRenderer(GameObject go)
        {
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (r == null) return;
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = GetOrCreateOrigamiConfettiMesh();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var mat = new Material(sh);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                mat.color = Color.white;
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
                r.sharedMaterial = mat;
            }
        }

        private static void ApplyParticleMat(GameObject go, Shader s, Color c)
        {
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null && s != null)
            {
                var mat = new Material(s);
                Texture2D softTex = GetOrCreateSoftPuffTexture();
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", softTex);
                mat.mainTexture = softTex;
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.color = c;
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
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
                paperGrid.OnKeypadKeyPressed -= HandleKeypadKeyPressed;
                paperGrid.OnKeypadKeyPressed += HandleKeypadKeyPressed;
            }
            if (pumpLeft != null)
            {
                pumpLeft.OnPumpStomped -= HandlePumpStomped;
                pumpLeft.OnPumpStomped += HandlePumpStomped;
            }
            if (pumpRight != null)
            {
                pumpRight.OnPumpStomped -= HandlePumpStomped;
                pumpRight.OnPumpStomped += HandlePumpStomped;
            }
        }

        private void UnbindListeners()
        {
            if (phaseNpc != null) phaseNpc.OnDialogClosed.RemoveListener(HandleNpcDialogClosed);
            if (paperGrid != null) paperGrid.OnKeypadKeyPressed -= HandleKeypadKeyPressed;
            if (pumpLeft != null) pumpLeft.OnPumpStomped -= HandlePumpStomped;
            if (pumpRight != null) pumpRight.OnPumpStomped -= HandlePumpStomped;
        }

        public void InitializeLockState()
        {
            CacheRestAndCalibrateAxes();
            if (_activeRoutine != null) { StopCoroutine(_activeRoutine); _activeRoutine = null; }

            _npcUnlocked = false;
            _typedInput = string.Empty;
            _pressure01 = 0f;
            _displayedPressure01 = 0f;
            _lastPumpPadId = "";
            _polyBoarded = false;
            _ollyBoarded = false;
            _polyPlayer = null;
            _ollyPlayer = null;
            _doorOpenProgress = 0f;
            _state = CatapultPhaseState.LockedByNpc;

            if (wireframeGuideRoot != null) wireframeGuideRoot.SetActive(true);
            if (cubeBoxShellGo != null) cubeBoxShellGo.SetActive(false);
            if (cubeWeightSacksGo != null) cubeWeightSacksGo.SetActive(false);
            if (armBalokShellGo != null) armBalokShellGo.SetActive(false);
            if (ballCradleRingGo != null) ballCradleRingGo.SetActive(false);

            if (ballCapsuleRoot != null)
            {
                if (_ballCapsuleOriginalParent != null && ballCapsuleRoot.parent != _ballCapsuleOriginalParent)
                    ballCapsuleRoot.SetParent(_ballCapsuleOriginalParent, true);
                ballCapsuleRoot.localPosition = _ballCapsuleRestLocalPos;
                ballCapsuleRoot.localRotation = _ballCapsuleRestLocalRot;
                ballCapsuleRoot.gameObject.SetActive(false);
            }

            if (seesawArmPivot != null) seesawArmPivot.localRotation = _armRestLocalRot;
            if (ballDoorHingePivot != null) ballDoorHingePivot.localRotation = _doorRestLocalRot;
            if (manometerNeedlePivot != null) manometerNeedlePivot.localRotation = _needleRestLocalRot * Quaternion.AngleAxis(-65f, _needleSweepAxisLocal);
            if (exhaustRedLeverPivot != null) exhaustRedLeverPivot.localRotation = _leverRestLocalRot;
            if (bellowsTopPlungerBone != null) bellowsTopPlungerBone.localPosition = _plungerRestLocalPos - _plungerUpAxisLocal * 0.55f;

            if (pumpLeft != null) pumpLeft.SetPumpingActive(false);
            if (pumpRight != null) pumpRight.SetPumpingActive(false);
            if (paperGrid != null) paperGrid.SetLocked(true, true);
            if (figcraftHud != null) figcraftHud.HideAll();
            SetBoardingPromptActive(false);

            UpdateStakeLabels();
            SetGroupActive(cubeStakeObjects, false);
            SetGroupActive(balokStakeObjects, false);
            SetGroupActive(ballStakeObjects, false);

            if (chalkboard != null)
            {
                if (stage1CubeBlueprintMat != null)
                    chalkboard.SetBlueprintMaterials(stage1CubeBlueprintMat, stage2BalokBlueprintMat);
                if (stage3BallBlueprintMat != null)
                    chalkboard.SetBlueprintStage3Material(stage3BallBlueprintMat);
                chalkboard.SetBlueprintLockedDisplay(phaseTitle, npcDisplayName);
            }

            OnPhaseStateChanged?.Invoke(this);
        }

        public void UpdateStakeLabels()
        {
            foreach (var tmp in cubeStakeLabels)
                if (tmp != null) tmp.text = $"Kubus\ns = {cubeSideDm} dm";
            foreach (var tmp in balokStakeLabels)
                if (tmp != null) tmp.text = $"Balok\np = {balokLengthCm} cm\nl = {balokWidthCm} cm\nt = {balokHeightCm} cm";
            foreach (var tmp in ballStakeLabels)
                if (tmp != null) tmp.text = $"Bola\nr = {ballRadiusDm} dm\n(π = 22/7)";
        }

        private static void SetGroupActive(List<GameObject> gos, bool active)
        {
            if (gos == null) return;
            for (int i = 0; i < gos.Count; i++)
                if (gos[i] != null) gos[i].SetActive(active);
        }

        public void HandleNpcDialogClosed()
        {
            UnlockPhaseByNpc();
        }

        public void UnlockPhaseByNpc()
        {
            if (_npcUnlocked && _state != CatapultPhaseState.LockedByNpc) return;
            _npcUnlocked = true;
            _typedInput = string.Empty;
            _state = CatapultPhaseState.Step1_CubeVolume;

            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers();
            }

            SetGroupActive(cubeStakeObjects, true);
            SetGroupActive(balokStakeObjects, false);
            SetGroupActive(ballStakeObjects, false);

            RefreshChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandleKeypadKeyPressed(int keyCode)
        {
            if (_state != CatapultPhaseState.Step1_CubeVolume &&
                _state != CatapultPhaseState.Step2_BalokArea &&
                _state != CatapultPhaseState.Step3_BallArea)
            {
                return;
            }

            if (keyCode >= 0 && keyCode <= 9)
            {
                if (_typedInput == "0") _typedInput = keyCode.ToString();
                else if (_typedInput.Length < 5) _typedInput += keyCode.ToString();
                RefreshChalkboard();
                return;
            }

            if (keyCode == PaperNumberTile.BackspaceKeyCode)
            {
                if (_typedInput.Length > 0) _typedInput = _typedInput.Substring(0, _typedInput.Length - 1);
                RefreshChalkboard();
                return;
            }

            if (keyCode == PaperNumberTile.EnterKeyCode)
            {
                EvaluateAnswer();
            }
        }

        private string BuildDiketahuiText(int stageIdx)
        {
            if (stageIdx == 0)
                return $"Kubus:\ns = {cubeSideDm} dm\nDitanya: Volume (V)";
            if (stageIdx == 1)
                return $"Balok:\np = {balokLengthCm} cm\nl = {balokWidthCm} cm\nt = {balokHeightCm} cm\nDitanya: Luas Permukaan";
            return $"Bola:\nr = {ballRadiusDm} dm\nπ = 22/7\nDitanya: Luas Permukaan";
        }

        private string GetStageUnit(int stageIdx)
        {
            if (stageIdx == 0) return "dm³";
            if (stageIdx == 1) return "cm²";
            return "dm²";
        }

        private void RefreshChalkboard(string customHint = null)
        {
            if (chalkboard == null) return;

            int stageIdx = _state == CatapultPhaseState.Step1_CubeVolume ? 0 : (_state == CatapultPhaseState.Step2_BalokArea ? 1 : 2);
            string header = stageIdx == 0
                ? "1/3: Volume Kubus"
                : (stageIdx == 1 ? "2/3: Luas Permukaan Balok" : "3/3: Luas Permukaan Bola");
            string diketahui = BuildDiketahuiText(stageIdx);

            chalkboard.SetBlueprintPromptDisplay(stageIdx, header, _typedInput, customHint ?? KeypadHint, diketahui, GetStageUnit(stageIdx));
        }

        private void EvaluateAnswer()
        {
            if (string.IsNullOrEmpty(_typedInput)) return;
            if (!int.TryParse(_typedInput, out int val))
            {
                _typedInput = string.Empty;
                RefreshChalkboard();
                return;
            }

            if (_state == CatapultPhaseState.Step1_CubeVolume)
            {
                string diketahui = BuildDiketahuiText(0);
                if (val == ExpectedCubeVolume)
                {
                    _state = CatapultPhaseState.AnimatingCube;
                    if (paperGrid != null) paperGrid.SetLocked(true);
                    chalkboard?.ShowBlueprintCorrect(0, _typedInput, "Mantap! Kotak pemberat kubus + karung dipasang!", $"{diketahui}\nStatus: <color=#126B2C><b>Benar!</b></color>", "dm³");
                    OnPhaseStateChanged?.Invoke(this);
                    StartCoroutine(AssembleCubeRoutine());
                }
                else
                {
                    chalkboard?.ShowBlueprintWrong(0, _typedInput, WrongHint, $"{diketahui}\nStatus: <color=#B81D24><b>Coba lagi!</b></color>", "dm³");
                    PulseWireframeError();
                }
            }
            else if (_state == CatapultPhaseState.Step2_BalokArea)
            {
                string diketahui = BuildDiketahuiText(1);
                if (val == ExpectedBalokSurfaceArea)
                {
                    _state = CatapultPhaseState.AnimatingBalok;
                    if (paperGrid != null) paperGrid.SetLocked(true);
                    chalkboard?.ShowBlueprintCorrect(1, _typedInput, "Tepat! Lengan pelontar balok diperkuat!", $"{diketahui}\nStatus: <color=#126B2C><b>Benar!</b></color>", "cm²");
                    OnPhaseStateChanged?.Invoke(this);
                    StartCoroutine(AssembleBalokRoutine());
                }
                else
                {
                    chalkboard?.ShowBlueprintWrong(1, _typedInput, WrongHint, $"{diketahui}\nStatus: <color=#B81D24><b>Coba lagi!</b></color>", "cm²");
                    PulseWireframeError();
                }
            }
            else if (_state == CatapultPhaseState.Step3_BallArea)
            {
                string diketahui = BuildDiketahuiText(2);
                if (val == ExpectedBallSurfaceArea)
                {
                    _state = CatapultPhaseState.AnimatingBall;
                    if (paperGrid != null) paperGrid.SetLocked(true);
                    chalkboard?.ShowBlueprintCorrect(2, _typedInput, "Hebat! Kapsul Bola terpasang! Sekarang kokang pompa biru!", $"{diketahui}\nStatus: <color=#126B2C><b>Benar!</b></color>", "dm²");
                    OnPhaseStateChanged?.Invoke(this);
                    StartCoroutine(AssembleBallRoutine());
                }
                else
                {
                    chalkboard?.ShowBlueprintWrong(2, _typedInput, WrongHint, $"{diketahui}\nStatus: <color=#B81D24><b>Coba lagi!</b></color>", "dm²");
                    PulseWireframeError();
                }
            }
        }

        private IEnumerator PopTransformIn(GameObject go, Vector3 spawnCenter)
        {
            if (go == null) yield break;
            Vector3 restScale = go.transform.localScale;
            if (restScale.sqrMagnitude < 0.0001f) restScale = Vector3.one;
            go.SetActive(true);
            go.transform.localScale = restScale * 0.08f;

            AudioClip popClip = Chapter4AudioSynth.GetStonePlaceClip();
            if (popClip != null && audioSource != null) audioSource.PlayOneShot(popClip, 0.85f);
            if (_confettiVfx != null)
            {
                _confettiVfx.transform.position = spawnCenter;
                _confettiVfx.Emit(18);
            }

            float dur = 0.36f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - t, 3f) + Mathf.Sin(t * Mathf.PI) * 0.14f;
                go.transform.localScale = restScale * Mathf.Max(0.05f, ease);
                yield return null;
            }
            go.transform.localScale = restScale;
        }

        private IEnumerator AssembleCubeRoutine()
        {
            Vector3 fxPos = cubeWeightAnchor != null ? cubeWeightAnchor.position + Vector3.up * 1.2f : transform.position;
            yield return PopTransformIn(cubeBoxShellGo, fxPos);
            yield return new WaitForSeconds(0.14f);
            yield return PopTransformIn(cubeWeightSacksGo, fxPos + Vector3.up * 0.5f);
            yield return new WaitForSeconds(0.35f);

            _typedInput = string.Empty;
            _state = CatapultPhaseState.Step2_BalokArea;
            SetGroupActive(cubeStakeObjects, false);
            SetGroupActive(balokStakeObjects, true);
            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers();
            }
            RefreshChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private IEnumerator AssembleBalokRoutine()
        {
            Vector3 fxPos = seesawArmPivot != null ? seesawArmPivot.position : transform.position;
            yield return PopTransformIn(armBalokShellGo, fxPos);
            yield return new WaitForSeconds(0.35f);

            _typedInput = string.Empty;
            _state = CatapultPhaseState.Step3_BallArea;
            SetGroupActive(balokStakeObjects, false);
            SetGroupActive(ballStakeObjects, true);
            if (paperGrid != null)
            {
                paperGrid.SetLocked(false);
                paperGrid.ResetKeypadTrackers();
            }
            RefreshChalkboard();
            OnPhaseStateChanged?.Invoke(this);
        }

        private IEnumerator AssembleBallRoutine()
        {
            Vector3 fxPos = ballCapsuleRoot != null ? ballCapsuleRoot.position : transform.position;
            if (ballCradleRingGo != null) yield return PopTransformIn(ballCradleRingGo, fxPos);
            if (ballCapsuleRoot != null) yield return PopTransformIn(ballCapsuleRoot.gameObject, fxPos);
            yield return new WaitForSeconds(0.35f);

            if (wireframeGuideRoot != null) wireframeGuideRoot.SetActive(false);
            SetGroupActive(ballStakeObjects, false);

            _state = CatapultPhaseState.Step4_Pumping;
            _pressure01 = 0f;
            if (pumpLeft != null) pumpLeft.SetPumpingActive(true);
            if (pumpRight != null) pumpRight.SetPumpingActive(true);

            chalkboard?.SetBlueprintPromptDisplay(
                2,
                "Semua Komponen Terpasang!",
                ExpectedBallSurfaceArea.ToString(),
                "Pompa Dongkrak hingga penuh (100%).",
                $"Benar!\n<b>{ExpectedBallSurfaceArea} dm²</b>");
            figcraftHud?.ShowPumpAndBoardState(0f, false, false, false);
            SetBoardingPromptActive(false);
            OnPhaseStateChanged?.Invoke(this);
        }

        private void HandlePumpStomped(CatapultPumpPad pad, BasePlayerController player)
        {
            if (_state != CatapultPhaseState.Step4_Pumping) return;

            bool alternated = string.IsNullOrEmpty(_lastPumpPadId) || _lastPumpPadId != pad.PadId;
            _lastPumpPadId = pad.PadId;
            float deltaPumps = alternated ? alternatingPumpValue : samePumpValue;
            _pressure01 = Mathf.Clamp01(_pressure01 + (deltaPumps / Mathf.Max(1f, totalPumpsRequired)));

            figcraftHud?.ShowPumpAndBoardState(_pressure01, _pressure01 >= 0.995f, _polyBoarded, _ollyBoarded);

            if (_pressure01 >= 0.995f)
            {
                _pressure01 = 1.0f;
                BeginBoardingPhase();
            }
        }

        private void BeginBoardingPhase()
        {
            _state = CatapultPhaseState.Step5_BoardingCountdown;
            if (ballCapsuleRoot != null && !ballCapsuleRoot.gameObject.activeSelf)
                ballCapsuleRoot.gameObject.SetActive(true);
            if (pumpLeft != null) pumpLeft.SetPumpingActive(false);
            if (pumpRight != null) pumpRight.SetPumpingActive(false);

            AudioClip okClip = Chapter4AudioSynth.GetChalkSuccessClip();
            if (okClip != null && audioSource != null) audioSource.PlayOneShot(okClip, 0.85f);

            chalkboard?.ShowBlueprintCorrect(
                2,
                "SIAP!",
                "Tekanan 100%! Tekan tombol X dekat Kapsul Bola untuk naik!",
                "Kapsul Siap (100%)");
            figcraftHud?.ShowPumpAndBoardState(1f, true, false, false);
            SetBoardingPromptActive(true);
            OnPhaseStateChanged?.Invoke(this);
        }

        private void EnsureBoardingInteractUI()
        {
            if (ballCapsuleRoot == null) return;
            if (_boardingPromptAnchor == null)
            {
                Transform existing = transform.Find("BoardingPromptAnchor");
                if (existing == null) existing = ballCapsuleRoot.Find("BoardingPromptAnchor");
                if (existing != null)
                {
                    _boardingPromptAnchor = existing;
                    if (_boardingPromptAnchor.parent != transform)
                        _boardingPromptAnchor.SetParent(transform, true);
                    _boardingPromptAnchor.localScale = Vector3.one;
                }
                else
                {
                    var anchorGo = new GameObject("BoardingPromptAnchor");
                    anchorGo.transform.SetParent(transform, false);
                    _boardingPromptAnchor = anchorGo.transform;
                }
            }
            UpdateBoardingPromptAnchorTransform();
            if (boardingInteractUI == null)
            {
                boardingInteractUI = InteractableUI.EnsureAttached(
                    _boardingPromptAnchor.gameObject,
                    ActionPromptType.Interact,
                    "Naik",
                    Mathf.Sqrt(EffectiveBoardingRadius * EffectiveBoardingRadius + 4.5f));
            }
            if (boardingInteractUI != null)
            {
                boardingInteractUI.PromptAction = ActionPromptType.Interact;
                boardingInteractUI.ActionLabel = "Naik";
                boardingInteractUI.MaxDistance = Mathf.Sqrt(EffectiveBoardingRadius * EffectiveBoardingRadius + 4.5f);
                boardingInteractUI.TargetPlayer = PromptTargetPlayer.Anyone;
                boardingInteractUI.PromptOffset = new Vector3(0f, 0.25f, 0f);
                boardingInteractUI.UpdatePromptTextImmediate();
            }
        }

        private void SetBoardingPromptActive(bool active)
        {
            EnsureBoardingInteractUI();
            if (_boardingPromptAnchor != null)
            {
                UpdateBoardingPromptAnchorTransform();
                _boardingPromptAnchor.gameObject.SetActive(active);
            }
            if (boardingInteractUI != null)
            {
                if (_polyBoarded && _ollyBoarded) active = false;
                if (active)
                {
                    if (_polyBoarded && !_ollyBoarded) boardingInteractUI.TargetPlayer = PromptTargetPlayer.OllyOnly;
                    else if (_ollyBoarded && !_polyBoarded) boardingInteractUI.TargetPlayer = PromptTargetPlayer.PolyOnly;
                    else boardingInteractUI.TargetPlayer = PromptTargetPlayer.Anyone;
                    boardingInteractUI.UpdatePromptTextImmediate();
                }
                boardingInteractUI.enabled = active;
                if (boardingInteractUI.gameObject.activeSelf != active)
                    boardingInteractUI.gameObject.SetActive(active);
            }
        }

        private void Update()
        {
            if (_state == CatapultPhaseState.Step4_Pumping || _state == CatapultPhaseState.Step5_BoardingCountdown)
            {
                // Smoothly extend bellows, rotate manometer needle, tilt beam arm, and open door when ready
                _displayedPressure01 = Mathf.MoveTowards(_displayedPressure01, _pressure01, Time.deltaTime * 2.4f);

                if (seesawArmPivot != null)
                {
                    float tilt = _cockedSign * cockedArmTiltDegrees * _displayedPressure01;
                    seesawArmPivot.localRotation = _armRestLocalRot * Quaternion.AngleAxis(tilt, _armPitchAxisLocal);
                }

                if (bellowsTopPlungerBone != null)
                {
                    // Stretch plunger from -0.55m (compressed under cube at rest) up to +1.55m (supporting raised cube at max tilt)
                    float heightOffset = Mathf.Lerp(-0.55f, 1.48f, _displayedPressure01);
                    bellowsTopPlungerBone.localPosition = _plungerRestLocalPos + _plungerUpAxisLocal * heightOffset;
                }

                if (manometerNeedlePivot != null)
                {
                    float needleDeg = Mathf.Lerp(-65f, 62f, _displayedPressure01);
                    manometerNeedlePivot.localRotation = _needleRestLocalRot * Quaternion.AngleAxis(needleDeg, _needleSweepAxisLocal);
                }

                bool shouldOpenDoor = _state == CatapultPhaseState.Step5_BoardingCountdown && (!_polyBoarded || !_ollyBoarded);
                float targetDoor = shouldOpenDoor ? 1f : 0f;
                _doorOpenProgress = Mathf.MoveTowards(_doorOpenProgress, targetDoor, Time.deltaTime * 2.8f);
                if (ballDoorHingePivot != null)
                {
                    ballDoorHingePivot.localRotation = _doorRestLocalRot * Quaternion.AngleAxis(_doorOpenSign * 105f * _doorOpenProgress, _doorOpenAxisLocal);
                }

                if (_state == CatapultPhaseState.Step5_BoardingCountdown)
                {
                    UpdateBoardingPromptAnchorTransform();
                    CheckPlayersBoarding();
                }
            }
        }

        private void CheckPlayersBoarding()
        {
            if (_polyBoarded && _ollyBoarded) return;

            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            for (int i = 0; i < players.Count; i++)
            {
                BasePlayerController p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;
                if (p.Type == PlayerType.Poly && _polyBoarded) continue;
                if (p.Type == PlayerType.Olly && _ollyBoarded) continue;

                if (!IsPlayerWithinBoardingRange(p.transform.position)) continue;

                InputSourceType src = p.HasExplicitInputProfile
                    ? p.GetEffectiveInputSource()
                    : ActiveInputDeviceTracker.ResolveEffectiveSource(p);
                Gamepad pad = (src == InputSourceType.GamepadDevice)
                    ? (p.HasExplicitInputProfile ? p.GetEffectiveGamepad() : ActiveInputDeviceTracker.LastActiveGamepad)
                    : p.GetEffectiveGamepad();

                if (PlayerActionMapping.IsInteractPressed(src, pad))
                {
                    MountPlayerInsideCapsule(p);
                }
            }
        }

        private void MountPlayerInsideCapsule(BasePlayerController p)
        {
            if (p.Type == PlayerType.Poly)
            {
                if (_polyBoarded) return;
                _polyBoarded = true;
                _polyPlayer = p;
            }
            else
            {
                if (_ollyBoarded) return;
                _ollyBoarded = true;
                _ollyPlayer = p;
            }

            p.IsMountedVehicle = true;
            p.IsMovementLocked = true;
            p.SetInputActive(false);

            if (p.Type == PlayerType.Poly) _polyPreMountScale = p.transform.localScale;
            else _ollyPreMountScale = p.transform.localScale;

            var cc = p.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            if (p.RigidbodyComponent != null)
            {
                if (p.Type == PlayerType.Poly) _polyPreMountInterp = p.RigidbodyComponent.interpolation;
                else _ollyPreMountInterp = p.RigidbodyComponent.interpolation;

                p.RigidbodyComponent.linearVelocity = Vector3.zero;
                p.RigidbodyComponent.angularVelocity = Vector3.zero;
                p.RigidbodyComponent.useGravity = false;
                p.RigidbodyComponent.detectCollisions = false;
                p.RigidbodyComponent.interpolation = RigidbodyInterpolation.None;
                p.RigidbodyComponent.isKinematic = true;
            }
            foreach (var col in p.GetComponentsInChildren<Collider>(true))
                col.enabled = false;

            if (ballCapsuleRoot != null)
            {
                // Shrink oversized (Big Poly) scale gently while seated so limbs stay cleanly inside sphere
                if (p.transform.localScale.x > 0.72f)
                    p.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);
                p.transform.SetParent(ballCapsuleRoot, true);
                p.transform.position = ballCapsuleRoot.position + new Vector3(p.Type == PlayerType.Poly ? -0.22f : 0.22f, -0.32f, 0f);
                p.transform.rotation = Quaternion.identity;
            }

            AudioClip stepClip = Chapter4AudioSynth.GetFencePopClip();
            if (stepClip != null && audioSource != null) audioSource.PlayOneShot(stepClip, 0.85f);

            figcraftHud?.ShowPumpAndBoardState(1f, true, _polyBoarded, _ollyBoarded);
            SetBoardingPromptActive(!_polyBoarded || !_ollyBoarded);

            if (_polyBoarded && _ollyBoarded && _activeRoutine == null)
            {
                _activeRoutine = StartCoroutine(CountdownExhaustAndLaunchRoutine());
            }
        }

        private IEnumerator CountdownExhaustAndLaunchRoutine()
        {
            // Close hatch door smoothly over 0.55s then fire immediately (no 3..2..1 countdown UI)
            yield return new WaitForSeconds(0.55f);

            // Seal mounted players strictly inside the opaque sphere center for the high-speed launch & spin!
            LockMountedPlayersAtCapsuleCenter(hideRenderers: true);

            _state = CatapultPhaseState.Step6_ExhaustAndLaunch;
            OnPhaseStateChanged?.Invoke(this);

            // 1. Flip Red Exhaust Lever -> PSSHHH! steam blast & rapid bellows deflation
            if (exhaustRedLeverPivot != null)
            {
                exhaustRedLeverPivot.localRotation = _leverRestLocalRot * Quaternion.AngleAxis(55f, _leverPullAxisLocal);
            }
            if (_steamVfx != null) _steamVfx.Emit(55);
            if (audioSource != null)
            {
                audioSource.pitch = 1.0f;
                AudioClip psshhh = Chapter4AudioSynth.GetSteamExhaustClip();
                if (psshhh != null) audioSource.PlayOneShot(psshhh, 1.0f);
            }

            yield return new WaitForSeconds(0.18f);

            // 2. Gravity slams Cube Weight down & Seesaw Arm whips forward explosively!
            if (audioSource != null)
            {
                AudioClip snap = Chapter4AudioSynth.GetCatapultSnapLaunchClip();
                if (snap != null) audioSource.PlayOneShot(snap, 0.95f);
            }

            float whipDur = 0.28f;
            float elapsed = 0f;
            Quaternion startArmRot = seesawArmPivot != null ? seesawArmPivot.localRotation : _armRestLocalRot;
            Quaternion whipEndRot = _armRestLocalRot * Quaternion.AngleAxis(-_cockedSign * launchSnapTiltDegrees, _armPitchAxisLocal);
            Vector3 startPlungerPos = bellowsTopPlungerBone != null ? bellowsTopPlungerBone.localPosition : _plungerRestLocalPos;
            Vector3 deflatedPlungerPos = _plungerRestLocalPos - _plungerUpAxisLocal * 0.65f;

            while (elapsed < whipDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / whipDur);
                float accel = u * u;
                if (seesawArmPivot != null) seesawArmPivot.localRotation = Quaternion.LerpUnclamped(startArmRot, whipEndRot, accel);
                if (bellowsTopPlungerBone != null) bellowsTopPlungerBone.localPosition = Vector3.Lerp(startPlungerPos, deflatedPlungerPos, accel);
                if (manometerNeedlePivot != null)
                {
                    float nd = Mathf.Lerp(62f, -65f, u);
                    manometerNeedlePivot.localRotation = _needleRestLocalRot * Quaternion.AngleAxis(nd, _needleSweepAxisLocal);
                }
                SyncMountedPlayersToCapsuleCenter();
                yield return null;
            }

            // 3. Release Ball Capsule cleanly into parabolic flight across Lake to Island_Phase4!
            if (ballCapsuleRoot != null)
            {
                Vector3 launchStartPos = ballCapsuleRoot.position;
                ballCapsuleRoot.SetParent(null, true);
                if (_flightTrailVfx != null) _flightTrailVfx.Play();

                float fTime = 0f;
                float dur = Mathf.Max(1.2f, flightDuration);
                while (fTime < dur)
                {
                    fTime += Time.deltaTime;
                    float t = Mathf.Clamp01(fTime / dur);
                    Vector3 flatPos = Vector3.Lerp(launchStartPos, island4LandingWorldPos, t);
                    float arcY = 4f * flightApexHeight * t * (1f - t);
                    ballCapsuleRoot.position = flatPos + Vector3.up * arcY;
                    ballCapsuleRoot.Rotate(Vector3.right * (240f * Time.deltaTime), Space.Self);
                    SyncMountedPlayersToCapsuleCenter();
                    yield return null;
                }

                // 4. Touchdown & 2 joyful cardboard bounces on Island 4!
                float[] bounceHeights = { 1.85f, 0.72f };
                float[] bounceDurs = { 0.44f, 0.28f };
                Vector3 curBasePos = island4LandingWorldPos;
                for (int b = 0; b < bounceHeights.Length; b++)
                {
                    if (audioSource != null)
                    {
                        AudioClip bump = Chapter4AudioSynth.GetCardboardBounceClip();
                        if (bump != null)
                        {
                            audioSource.pitch = b == 0 ? 1.0f : 1.15f;
                            audioSource.PlayOneShot(bump, 0.9f);
                        }
                    }
                    if (_landingDustVfx != null)
                    {
                        _landingDustVfx.transform.position = curBasePos - Vector3.up * 1.1f;
                        _landingDustVfx.Emit(18);
                    }

                    Vector3 nextBasePos = curBasePos + Vector3.forward * (b == 0 ? 1.6f : 0.8f);
                    float bt = 0f;
                    while (bt < bounceDurs[b])
                    {
                        bt += Time.deltaTime;
                        float u = Mathf.Clamp01(bt / bounceDurs[b]);
                        Vector3 p = Vector3.Lerp(curBasePos, nextBasePos, u);
                        p.y += 4f * bounceHeights[b] * u * (1f - u);
                        ballCapsuleRoot.position = p;
                        ballCapsuleRoot.Rotate(Vector3.right * (90f * Time.deltaTime), Space.Self);
                        SyncMountedPlayersToCapsuleCenter();
                        yield return null;
                    }
                    curBasePos = nextBasePos;
                }

                ballCapsuleRoot.position = curBasePos;
                SyncMountedPlayersToCapsuleCenter();
                if (_flightTrailVfx != null) _flightTrailVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (audioSource != null)
                {
                    AudioClip settleClip = Chapter4AudioSynth.GetCardboardBounceClip();
                    if (settleClip != null) audioSource.PlayOneShot(settleClip, 0.75f);
                }

                // Orient upright for door open
                ballCapsuleRoot.rotation = Quaternion.Euler(-90f, 180f, 0f);
                if (ballDoorHingePivot != null)
                {
                    ballDoorHingePivot.localRotation = _doorRestLocalRot * Quaternion.AngleAxis(_doorOpenSign * 105f, _doorOpenAxisLocal);
                }
            }

            // 5. Eject & Restore Poly & Olly right onto Island 4 + Activate Checkpoint_3_Phase4!
            Vector3 exitCenter = targetIsland4Checkpoint != null
                ? targetIsland4Checkpoint.transform.position
                : new Vector3(0f, 0.35f, 179.0f);
            UnmountPlayerSafely(_polyPlayer, exitCenter + new Vector3(-1.6f, 0.35f, 0f), _polyPreMountScale, _polyPreMountInterp);
            UnmountPlayerSafely(_ollyPlayer, exitCenter + new Vector3(1.6f, 0.35f, 0f), _ollyPreMountScale, _ollyPreMountInterp);

            if (targetIsland4Checkpoint != null)
            {
                targetIsland4Checkpoint.Activate();
            }

            figcraftHud?.HideAll();
            _state = CatapultPhaseState.Completed;
            _activeRoutine = null;

            AudioClip winClip = Chapter4AudioSynth.GetPhaseCompleteClip();
            if (winClip != null && audioSource != null) audioSource.PlayOneShot(winClip, 0.9f);

            OnPhaseStateChanged?.Invoke(this);
            OnPhaseCompleted?.Invoke(this);
        }

        private void LockMountedPlayersAtCapsuleCenter(bool hideRenderers)
        {
            if (ballCapsuleRoot == null) return;
            BasePlayerController[] riders = { _polyPlayer, _ollyPlayer };
            for (int i = 0; i < riders.Length; i++)
            {
                BasePlayerController p = riders[i];
                if (p == null) continue;
                if (p.transform.parent != ballCapsuleRoot)
                    p.transform.SetParent(ballCapsuleRoot, true);
                p.transform.position = ballCapsuleRoot.position;
                if (p.RigidbodyComponent != null)
                    p.RigidbodyComponent.position = ballCapsuleRoot.position;
                if (hideRenderers)
                    SetPlayerRenderersEnabled(p, false);
            }
        }

        private void SyncMountedPlayersToCapsuleCenter()
        {
            if (ballCapsuleRoot == null) return;
            Vector3 c = ballCapsuleRoot.position;
            if (_polyPlayer != null)
            {
                _polyPlayer.transform.position = c;
                if (_polyPlayer.RigidbodyComponent != null) _polyPlayer.RigidbodyComponent.position = c;
            }
            if (_ollyPlayer != null)
            {
                _ollyPlayer.transform.position = c;
                if (_ollyPlayer.RigidbodyComponent != null) _ollyPlayer.RigidbodyComponent.position = c;
            }
        }

        private static void SetPlayerRenderersEnabled(BasePlayerController p, bool enabled)
        {
            if (p == null) return;
            foreach (var r in p.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null) r.enabled = enabled;
            }
        }

        private static void UnmountPlayerSafely(BasePlayerController p, Vector3 worldSpawnPos, Vector3 restoreScale, RigidbodyInterpolation restoreInterp)
        {
            if (p == null) return;
            p.transform.SetParent(null, true);
            p.transform.localScale = restoreScale.sqrMagnitude > 0.01f ? restoreScale : Vector3.one;
            p.transform.position = worldSpawnPos;
            p.transform.rotation = Quaternion.identity;
            SetPlayerRenderersEnabled(p, true);

            foreach (var col in p.GetComponentsInChildren<Collider>(true))
                col.enabled = true;
            var cc = p.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
            if (p.RigidbodyComponent != null)
            {
                p.RigidbodyComponent.interpolation = restoreInterp;
                p.RigidbodyComponent.detectCollisions = true;
                p.RigidbodyComponent.useGravity = true;
                p.RigidbodyComponent.isKinematic = false;
                p.RigidbodyComponent.position = worldSpawnPos;
                p.RigidbodyComponent.linearVelocity = Vector3.zero;
                p.RigidbodyComponent.angularVelocity = Vector3.zero;
            }
            p.IsMountedVehicle = false;
            p.IsMovementLocked = false;
            p.SetInputActive(true);
        }

        private void PulseWireframeError()
        {
            if (_errorPulseRoutine != null) StopCoroutine(_errorPulseRoutine);
            _errorPulseRoutine = StartCoroutine(ErrorPulseRoutine());
        }

        private IEnumerator ErrorPulseRoutine()
        {
            if (wireframeRenderers != null && wireframeErrorMat != null)
                foreach (var r in wireframeRenderers) if (r != null) r.sharedMaterial = wireframeErrorMat;
            yield return new WaitForSeconds(0.55f);
            if (wireframeRenderers != null && wireframeNormalMat != null)
                foreach (var r in wireframeRenderers) if (r != null) r.sharedMaterial = wireframeNormalMat;
            _errorPulseRoutine = null;
        }
    }
}
