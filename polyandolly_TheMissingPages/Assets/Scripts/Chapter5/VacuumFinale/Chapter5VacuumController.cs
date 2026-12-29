using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Cameras;
using PolyAndOlly.Lobby;
using PolyAndOlly.Player;
using PolyAndOlly.UI;
using Chapter1.Common;
using Chapter4.AreaPerimeter;
using Chapter5.Ending;

namespace Chapter5.VacuumFinale
{
    public enum VacuumClimaxState
    {
        Unpowered,
        PoweredOff,
        ActiveSuction,
        PaperCapturedInside,
        PaperEjectedReady,
        Completed
    }

    /// <summary>
    /// Pengendali utama Klimaks Co-op Fase 3 Chapter 5 Revisi:
    /// - Terhubung ke Menara Kincir Utama melalui Chapter5VacuumPowerCable.
    /// - Dinyalakan/dimatikan lewat tombol Dash Kebawah (Chapter5VacuumSlamSwitch / PlayerSlam).
    /// - 2 Stasiun Co-op Simetris (Poly atau Olly boleh mengisi salah satu stasiun kosong):
    ///   * Stasiun P1 (Slider Depan): menggeser balok P1 untuk menaikkan/menurunkan selang fleksibel (Pitch).
    ///   * Stasiun P2 (Naik Selang): menunggangi ujung selang (P2_RideSeat di HoseBone_15) untuk mengarahkan
    ///     selang kiri/kanan (Yaw) dengan kamera bidik bergaya It Takes Two mengarah ke Pohon Raksasa.
    /// - Menggerakkan 16 tulang Armature (HoseBone_00..15) pada SkinnedMeshRenderer tabung korugasi utuh
    ///   tanpa rongga dari pose tidur menempel tanah hingga melengkung halus ke tajuk Pohon Raksasa.
    /// - Menyedot 12 cluster daun + partikel kelopak warna-warni -> menyedot Kertas Ajaib ->
    ///   pemain Dash Kebawah mematikan Vacuum -> Kertas Ajaib meluncur keluar dari moncong depan ->
    ///   Interact Kertas Ajaib -> Cutscene Tamat!
    /// </summary>
    public class Chapter5VacuumController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private Transform vacuumBodyVisual;
        [SerializeField] private Transform p1SliderKnob;
        [SerializeField] private Transform p1StandAnchor;
        [SerializeField] private Transform p2RideSeat;
        [SerializeField] private Transform nozzleSuctionOrigin;
        [SerializeField] private Transform frontSnoutEjectPoint;
        [SerializeField] private SkinnedMeshRenderer hoseSkinnedRenderer;
        [SerializeField] private List<Transform> hoseBones = new List<Transform>();
        [SerializeField] private List<Transform> sideGearTransforms = new List<Transform>();

        [Header("Linked Climax Components")]
        [SerializeField] private Chapter5VacuumSlamSwitch slamSwitch;
        [SerializeField] private Transform giantTreeCanopyTarget;
        [SerializeField] private List<Chapter5TreeLeafCluster> treeLeafClusters = new List<Chapter5TreeLeafCluster>();
        [SerializeField] private List<GameObject> loosePetalTemplates = new List<GameObject>();
        [SerializeField] private TheMissingPagesItem magicPaperItem;

        [Header("Visual Feedback (Suction Cone & Reticle)")]
        [SerializeField] private Transform suctionWindCone;
        [SerializeField] private Transform aimReticleRing;
        [SerializeField] private Light snoutCaptureGlowLight;

        [Header("Hose Bending & Co-op Tuning")]
        [SerializeField] private Chapter5VacuumSliderContact p1SliderContact;
        [SerializeField] private float sliderHalfTravel = 0.78f;
        [SerializeField] private float sliderContactSpeed = 0.85f;
        [SerializeField] private float yawControlSpeed = 0.95f;
        [SerializeField] private float maxTotalPitchUpDeg = 38f;
        [SerializeField] private float maxTotalYawLeftDeg = -34f;
        [SerializeField] private float maxTotalYawRightDeg = 52f;
        [SerializeField] private float hoseBlendRate = 10f;
        [SerializeField] private float stationMountRadius = 4.5f;

        [Header("Suction Tuning (~20s Co-op Effort Across Islands)")]
        [SerializeField] private float suctionRange = 48f;
        [SerializeField] private float suctionConeHalfAngleDeg = 6.5f;
        [SerializeField] private float suctionConeTubeRadius = 3.2f;
        [SerializeField] private int maxSimultaneousClusters = 2;
        [SerializeField] private int requiredShieldClustersForPaper = 3;
        [SerializeField] private int requiredTotalClustersForPaper = 8;
        [SerializeField] private float paperSuctionDuration = 5.5f;

        [Header("Editable HUD & Station Prompt Texts (Inspector)")]
        [SerializeField] private string p2StationPrompt = "Naik";

        // Runtime State
        private VacuumClimaxState _state = VacuumClimaxState.Unpowered;
        private float _targetPitchNorm = 0f;     // [0..1] (0 = flat on floor, 1 = pitched up at tree canopy)
        private float _currentPitchNorm = 0f;
        private float _targetYawNorm = 0f;       // [-1..1] (-1 = left, +1 = right toward tree center)
        private float _currentYawNorm = 0f;

        // Calibrated rest-pose transforms & axes (100% immune to Blender/Unity FBX axis swizzle!)
        private Quaternion[] _boneRestLocalRot;
        private Vector3[] _boneLocalPitchAxis;
        private Vector3[] _boneLocalYawAxis;
        private Vector3[] _gearLocalSpinAxis;
        private Vector3 _sliderRestLocalPos;
        private Vector3 _sliderLocalRightAxis = Vector3.right;
        private Vector3 _bodyRestLocalPos;
        private Vector3 _bodyRestLocalScale = Vector3.one;
        private Vector3 _nozzleAimLocalDir = Vector3.forward;
        private Vector3 _snoutEjectLocalDir = Vector3.forward;
        private Vector3 _rideSeatLocalFwd = Vector3.forward;
        private Vector3 _rideSeatLocalUp = Vector3.up;

        // Mounted Co-op Station Players & Physical Slider Contact
        private BasePlayerController _p2Player;
        private bool _p1ContactActive;
        private float _p2CooldownUntil = -1f;
        private readonly Dictionary<BasePlayerController, float> _playerCooldownUntil = new Dictionary<BasePlayerController, float>();
        private CameraController _p2OverriddenCamera;
        private Transform _p2CamAnchor;
        private Transform _p2CamLookTarget;

        // Prompt Anchors (hanya P2 Naik Selang — P1 memakai kontak collider langsung tanpa tombol!)
        private GameObject _p2PromptAnchor;
        private InteractableUI _p2InteractUI;

        // Suction & Capture Tracking
        private float _paperSuctionProgress = 0f;
        private bool _isPaperFlyingToNozzle = false;
        private bool _isEjectingPaper = false;
        private Vector3 _paperSnaggedWorldPos;
        private Vector3 _paperInitialScale = Vector3.one;
        private float _squashTimer = 0f;
        private float _squashStrength = 0f;
        private AudioSource _audioSource;
        private AudioSource _vacuumHumLoopSource;
        private float _lastSliderAudioPitchNorm = -1f;
        private float _suctionHumTimer = 0f;
        private int _suckedLeafCount = 0;
        private readonly List<BasePlayerController> _touchingBuffer = new List<BasePlayerController>(4);
        private readonly Collider[] _knobOverlapBuffer = new Collider[16];
        private bool _suctionTubeBuilt = false;
        private Mesh _suctionOuterTubeMesh;
        private Mesh _suctionInnerTubeMesh;
        private Material _suctionOuterMat;
        private Material _suctionInnerMat;

        public VacuumClimaxState State => _state;
        public float PitchNormalized => _currentPitchNorm;
        public float YawNormalized => _currentYawNorm;
        public float PaperSuctionProgress => _paperSuctionProgress;
        public bool IsP1ContactActive => _p1ContactActive;
        public BasePlayerController MountedP1Player => null;
        public BasePlayerController MountedP2Player => _p2Player;
        public int SuckedLeafCount => _suckedLeafCount;
        public int TotalLeafClusters => treeLeafClusters != null ? treeLeafClusters.Count : 0;
        public Transform NozzleSuctionOrigin => nozzleSuctionOrigin;
        public SkinnedMeshRenderer HoseSkinnedRenderer => hoseSkinnedRenderer;
        public Chapter5VacuumSlamSwitch SlamSwitch => slamSwitch;
        public TheMissingPagesItem MagicPaperItem => magicPaperItem;
        public Transform SuctionWindCone => suctionWindCone;
        public Transform AimReticleRing => aimReticleRing;
        public IReadOnlyList<Transform> HoseBones => hoseBones;
        public Transform P1SliderKnob => p1SliderKnob;
        public IReadOnlyList<Chapter5TreeLeafCluster> TreeLeafClusters => treeLeafClusters;
        public IReadOnlyList<GameObject> LoosePetalTemplates => loosePetalTemplates;

        /// <summary>
        /// Helper khusus Edit Mode Inspect & Polish untuk melihat efek visual hisap, reticle,
        /// cahaya moncong, dan template kelopak lepas. Awake() selalu menyembunyikannya saat Play Mode dimulai.
        /// </summary>
        public void ApplyEditModeEffectsPreview(bool showSuctionEffects, bool showLoosePetals)
        {
            if (nozzleSuctionOrigin != null && showSuctionEffects)
            {
                Vector3 nozzlePos = nozzleSuctionOrigin.position;
                Vector3 aimDir = transform.forward;
                if (giantTreeCanopyTarget != null)
                {
                    Vector3 toCanopy = giantTreeCanopyTarget.position - nozzlePos;
                    if (toCanopy.sqrMagnitude > 0.1f) aimDir = toCanopy.normalized;
                }

                if (suctionWindCone != null)
                {
                    suctionWindCone.gameObject.SetActive(true);
                    suctionWindCone.position = nozzlePos;
                    suctionWindCone.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
                    suctionWindCone.localScale = Vector3.one;
                }

                if (aimReticleRing != null)
                {
                    aimReticleRing.gameObject.SetActive(true);
                    float reticleDist = 14f;
                    if (giantTreeCanopyTarget != null)
                    {
                        float proj = Vector3.Dot(giantTreeCanopyTarget.position - nozzlePos, aimDir);
                        reticleDist = Mathf.Clamp(proj - 3.6f, 4.5f, suctionRange - 2f);
                    }
                    aimReticleRing.position = nozzlePos + aimDir * reticleDist;
                    aimReticleRing.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
                }
            }
            else
            {
                if (suctionWindCone != null) suctionWindCone.gameObject.SetActive(showSuctionEffects);
                if (aimReticleRing != null) aimReticleRing.gameObject.SetActive(showSuctionEffects);
            }

            if (snoutCaptureGlowLight != null) snoutCaptureGlowLight.enabled = showSuctionEffects;

            if (loosePetalTemplates != null)
            {
                for (int i = 0; i < loosePetalTemplates.Count; i++)
                {
                    if (loosePetalTemplates[i] != null) loosePetalTemplates[i].SetActive(showLoosePetals);
                }
            }

            if (treeLeafClusters != null)
            {
                for (int i = 0; i < treeLeafClusters.Count; i++)
                {
                    if (treeLeafClusters[i] != null) treeLeafClusters[i].gameObject.SetActive(true);
                }
            }
        }

        public void CaptureEditModeRestPose(out Quaternion[] boneRestRots, out Vector3 sliderRestPos)
        {
            int count = hoseBones != null ? hoseBones.Count : 0;
            boneRestRots = new Quaternion[count];
            for (int i = 0; i < count; i++)
            {
                boneRestRots[i] = hoseBones[i] != null ? hoseBones[i].localRotation : Quaternion.identity;
            }
            sliderRestPos = p1SliderKnob != null ? p1SliderKnob.localPosition : Vector3.zero;
        }

        public void RestoreEditModeHoseRestPose(Quaternion[] boneRestRots, Vector3 sliderRestPos)
        {
            if (hoseBones != null && boneRestRots != null)
            {
                int n = Mathf.Min(hoseBones.Count, boneRestRots.Length);
                for (int i = 0; i < n; i++)
                {
                    if (hoseBones[i] != null) hoseBones[i].localRotation = boneRestRots[i];
                }
            }
            if (p1SliderKnob != null)
            {
                p1SliderKnob.localPosition = sliderRestPos;
            }
        }

        public void ApplyEditModeHosePreview(float pitch01, float yawNeg1To1, Quaternion[] boneRestRots, Vector3 sliderRestPos)
        {
            if (hoseBones == null || boneRestRots == null || boneRestRots.Length != hoseBones.Count) return;

            // Pulihkan rest pose lebih dulu agar sumbu InverseTransformDirection dihitung dari rest pose sejati!
            RestoreEditModeHoseRestPose(boneRestRots, sliderRestPos);

            float pNorm = Mathf.Clamp01(pitch01);
            float yNorm = Mathf.Clamp(yawNeg1To1, -1f, 1f);

            if (p1SliderKnob != null && p1SliderKnob.parent != null)
            {
                Vector3 rightAxis = p1SliderKnob.parent.InverseTransformDirection(transform.right).normalized;
                float xOff = Mathf.Lerp(-sliderHalfTravel, sliderHalfTravel, pNorm);
                p1SliderKnob.localPosition = sliderRestPos + rightAxis * xOff;
            }

            int bCount = hoseBones.Count;
            Vector3[] pitchAxes = new Vector3[bCount];
            Vector3[] yawAxes = new Vector3[bCount];
            for (int i = 0; i < bCount; i++)
            {
                Transform b = hoseBones[i];
                if (b == null) continue;
                pitchAxes[i] = b.InverseTransformDirection(transform.right).normalized;
                yawAxes[i] = b.InverseTransformDirection(transform.up).normalized;
            }

            float totalPitchDeg = pNorm * maxTotalPitchUpDeg;
            float totalYawDeg = yNorm >= 0f ? yNorm * maxTotalYawRightDeg : (-yNorm) * maxTotalYawLeftDeg;

            const int firstFlexBone = 6;
            int flexCount = Mathf.Max(1, bCount - firstFlexBone);
            float weightSumPitch = 0f;
            float weightSumYaw = 0f;
            for (int i = firstFlexBone; i < bCount; i++)
            {
                float u = (i - firstFlexBone + 1) / (float)flexCount;
                weightSumPitch += (0.55f + 0.90f * Mathf.Sin(u * Mathf.PI));
                weightSumYaw += (0.65f + 0.70f * u);
            }

            for (int i = firstFlexBone; i < bCount; i++)
            {
                Transform b = hoseBones[i];
                if (b == null) continue;
                float u = (i - firstFlexBone + 1) / (float)flexCount;
                float wPitch = (0.55f + 0.90f * Mathf.Sin(u * Mathf.PI)) / Mathf.Max(0.001f, weightSumPitch);
                float wYaw = (0.65f + 0.70f * u) / Mathf.Max(0.001f, weightSumYaw);

                Quaternion qYaw = Quaternion.AngleAxis(totalYawDeg * wYaw, yawAxes[i]);
                Quaternion qPitch = Quaternion.AngleAxis(-(totalPitchDeg * wPitch), pitchAxes[i]);
                b.localRotation = boneRestRots[i] * qYaw * qPitch;
            }

            if (suctionWindCone != null && suctionWindCone.gameObject.activeSelf && nozzleSuctionOrigin != null)
            {
                Vector3 nozzlePos = nozzleSuctionOrigin.position;
                Vector3 aimDir = transform.forward;
                if (hoseBones.Count >= 2 && hoseBones[bCount - 1] != null && hoseBones[bCount - 2] != null)
                {
                    Vector3 tipDir = hoseBones[bCount - 1].position - hoseBones[bCount - 2].position;
                    if (tipDir.sqrMagnitude > 0.0001f) aimDir = tipDir.normalized;
                }
                suctionWindCone.position = nozzlePos;
                suctionWindCone.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
                if (aimReticleRing != null && aimReticleRing.gameObject.activeSelf)
                {
                    float reticleDist = 14f;
                    if (giantTreeCanopyTarget != null)
                    {
                        float proj = Vector3.Dot(giantTreeCanopyTarget.position - nozzlePos, aimDir);
                        reticleDist = Mathf.Clamp(proj - 3.6f, 4.5f, suctionRange - 2f);
                    }
                    aimReticleRing.position = nozzlePos + aimDir * reticleDist;
                    aimReticleRing.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
                }
            }
        }

        public void ConfigureVacuum(
            Transform bodyVisual,
            Transform sliderKnob,
            Transform standAnchor,
            Transform rideSeat,
            Transform nozzleOrigin,
            Transform snoutEject,
            SkinnedMeshRenderer hoseSmr,
            List<Transform> bones,
            List<Transform> gears,
            Chapter5VacuumSlamSwitch switchComp,
            Transform treeCanopy,
            List<Chapter5TreeLeafCluster> clusters,
            List<GameObject> petalTemplates,
            TheMissingPagesItem paperItem,
            Transform windCone,
            Transform reticleRing,
            Light snoutGlow)
        {
            vacuumBodyVisual = bodyVisual;
            p1SliderKnob = sliderKnob;
            p1StandAnchor = standAnchor;
            p2RideSeat = rideSeat;
            nozzleSuctionOrigin = nozzleOrigin;
            frontSnoutEjectPoint = snoutEject;
            hoseSkinnedRenderer = hoseSmr;
            hoseBones = bones ?? new List<Transform>();
            sideGearTransforms = gears ?? new List<Transform>();
            slamSwitch = switchComp;
            giantTreeCanopyTarget = treeCanopy;
            treeLeafClusters = clusters ?? new List<Chapter5TreeLeafCluster>();
            loosePetalTemplates = petalTemplates ?? new List<GameObject>();
            magicPaperItem = paperItem;
            suctionWindCone = windCone;
            aimReticleRing = reticleRing;
            snoutCaptureGlowLight = snoutGlow;
        }

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0.45f;
            }

            // Ensure flexible SkinnedMeshRenderer NEVER frustum-culls when hose lifts high above ground rest bounds!
            if (hoseSkinnedRenderer == null)
            {
                hoseSkinnedRenderer = GetComponentInChildren<SkinnedMeshRenderer>(true);
            }
            if (hoseSkinnedRenderer != null)
            {
                hoseSkinnedRenderer.updateWhenOffscreen = true;
            }

            // Cache rest-pose bone transforms and world-aligned local pitch/yaw axes
            CalibrateRigAxes();
            EnsureSliderContactSetup();
            EnsureSuctionTubeVisuals();
            CreateStationPromptAnchors();
            CreateP2CameraAnchors();

            if (suctionWindCone != null) suctionWindCone.gameObject.SetActive(false);
            if (aimReticleRing != null) aimReticleRing.gameObject.SetActive(false);
            if (snoutCaptureGlowLight != null) snoutCaptureGlowLight.enabled = false;

            // Hide loose petal templates in world (used purely as visual mesh templates for suction particles)
            for (int i = 0; i < loosePetalTemplates.Count; i++)
            {
                if (loosePetalTemplates[i] != null) loosePetalTemplates[i].SetActive(false);
            }
        }

        private void Start()
        {
            if (magicPaperItem != null)
            {
                _paperSnaggedWorldPos = magicPaperItem.transform.position;
                _paperInitialScale = magicPaperItem.transform.localScale;
                magicPaperItem.ConfigureExplicitInteractMode(true, 4.6f, "Ambil Kertas Ajaib");
                magicPaperItem.SetSnaggedOnTree(true);
                magicPaperItem.OnPagesCollected -= HandlePaperCollected;
                magicPaperItem.OnPagesCollected += HandlePaperCollected;
            }

            if (slamSwitch != null) slamSwitch.RefreshVisualState();
        }

        private void OnEnable()
        {
            PlayerRespawnSystem.OnPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            PlayerRespawnSystem.OnPlayerRespawned -= HandlePlayerRespawned;
            _p1ContactActive = false;
            DismountP2Hose(true);
        }

        private void OnDestroy()
        {
            PlayerRespawnSystem.OnPlayerRespawned -= HandlePlayerRespawned;
            if (magicPaperItem != null)
            {
                magicPaperItem.OnPagesCollected -= HandlePaperCollected;
            }
        }

        private void CalibrateRigAxes()
        {
            if (vacuumBodyVisual != null)
            {
                _bodyRestLocalPos = vacuumBodyVisual.localPosition;
                _bodyRestLocalScale = vacuumBodyVisual.localScale;
            }

            if (p1SliderKnob != null)
            {
                _sliderRestLocalPos = p1SliderKnob.localPosition;
                if (p1SliderKnob.parent != null)
                {
                    _sliderLocalRightAxis = p1SliderKnob.parent.InverseTransformDirection(transform.right).normalized;
                }
            }

            if (nozzleSuctionOrigin != null)
            {
                // In ground-resting pose, the straight front hose points directly along vacuum transform.forward!
                _nozzleAimLocalDir = nozzleSuctionOrigin.InverseTransformDirection(transform.forward).normalized;
            }

            if (frontSnoutEjectPoint != null)
            {
                _snoutEjectLocalDir = frontSnoutEjectPoint.InverseTransformDirection(transform.forward).normalized;
            }

            if (p2RideSeat != null)
            {
                _rideSeatLocalFwd = p2RideSeat.InverseTransformDirection(transform.forward).normalized;
                _rideSeatLocalUp = p2RideSeat.InverseTransformDirection(transform.up).normalized;
            }

            int bCount = hoseBones.Count;
            _boneRestLocalRot = new Quaternion[bCount];
            _boneLocalPitchAxis = new Vector3[bCount];
            _boneLocalYawAxis = new Vector3[bCount];
            for (int i = 0; i < bCount; i++)
            {
                Transform b = hoseBones[i];
                if (b == null) continue;
                _boneRestLocalRot[i] = b.localRotation;
                // Compute exact local axes matching vacuum world right (Pitch) & world up (Yaw) in rest pose!
                _boneLocalPitchAxis[i] = b.InverseTransformDirection(transform.right).normalized;
                _boneLocalYawAxis[i] = b.InverseTransformDirection(transform.up).normalized;
            }

            int gCount = sideGearTransforms.Count;
            _gearLocalSpinAxis = new Vector3[gCount];
            for (int i = 0; i < gCount; i++)
            {
                Transform g = sideGearTransforms[i];
                if (g == null) continue;
                _gearLocalSpinAxis[i] = g.InverseTransformDirection(transform.right).normalized;
            }
        }

        private void EnsureSliderContactSetup()
        {
            if (p1SliderKnob == null) return;
            if (p1SliderContact == null)
            {
                p1SliderContact = p1SliderKnob.GetComponent<Chapter5VacuumSliderContact>();
                if (p1SliderContact == null)
                    p1SliderContact = p1SliderKnob.gameObject.AddComponent<Chapter5VacuumSliderContact>();
            }
            BoxCollider solidCol = p1SliderKnob.GetComponent<BoxCollider>();
            if (solidCol == null)
            {
                solidCol = p1SliderKnob.gameObject.AddComponent<BoxCollider>();
            }
            // Match P1_Knob_Body visual bounds tightly so players must physically touch P1_Knob_Body to push it
            solidCol.center = new Vector3(0f, -0.06f, 0f);
            solidCol.size = new Vector3(0.48f, 0.34f, 0.46f);
            if (p1SliderKnob.GetComponent<Rigidbody>() == null)
            {
                Rigidbody rb = p1SliderKnob.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            Transform trig = p1SliderKnob.Find("P1_Slider_ContactTrigger");
            if (trig == null)
            {
                GameObject trigGo = new GameObject("P1_Slider_ContactTrigger");
                trigGo.transform.SetParent(p1SliderKnob, false);
                trigGo.transform.localPosition = Vector3.zero;
                trig = trigGo.transform;
            }
            BoxCollider tc = trig.GetComponent<BoxCollider>();
            if (tc == null) tc = trig.gameObject.AddComponent<BoxCollider>();
            tc.isTrigger = true;
            tc.center = new Vector3(0f, -0.06f, 0.02f);
            tc.size = new Vector3(0.56f, 0.42f, 0.54f);
        }

        private static Mesh BuildOpenTubeMesh(string meshName, float rNear, float rFar, float length, int radialSegs = 28, int axialSegs = 8)
        {
            Mesh m = new Mesh { name = meshName };
            int ringVerts = radialSegs + 1;
            int vertCount = (axialSegs + 1) * ringVerts;
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            Color[] colors = new Color[vertCount];
            int[] tris = new int[axialSegs * radialSegs * 6];

            int vi = 0;
            for (int iz = 0; iz <= axialSegs; iz++)
            {
                float vz = iz / (float)axialSegs;
                float z = vz * length;
                float r = Mathf.Lerp(rNear, rFar, vz);
                // Smooth soft fade at both open tube ends (z=0 and z=length) so no hard pipe seam
                float endAlpha = Mathf.Sin(vz * Mathf.PI);
                endAlpha = Mathf.Clamp01(Mathf.Pow(endAlpha, 0.65f));
                Color vc = new Color(1f, 1f, 1f, endAlpha);

                for (int ir = 0; ir <= radialSegs; ir++)
                {
                    float u = ir / (float)radialSegs;
                    float ang = u * Mathf.PI * 2f;
                    verts[vi] = new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, z);
                    uvs[vi] = new Vector2(u * 2f, vz);
                    colors[vi] = vc;
                    vi++;
                }
            }

            int ti = 0;
            for (int iz = 0; iz < axialSegs; iz++)
            {
                for (int ir = 0; ir < radialSegs; ir++)
                {
                    int a = iz * ringVerts + ir;
                    int b = a + 1;
                    int c = a + ringVerts;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            m.vertices = verts;
            m.uv = uvs;
            m.colors = colors;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private void EnsureSuctionTubeVisuals()
        {
            if (suctionWindCone == null || _suctionTubeBuilt) return;
            _suctionTubeBuilt = true;

            Material templateMat = null;
            for (int i = suctionWindCone.childCount - 1; i >= 0; i--)
            {
                Transform ch = suctionWindCone.GetChild(i);
                if (ch == null) continue;
                if (templateMat == null && (ch.name.StartsWith("SuctionRing_") || ch.name.StartsWith("SuctionTube_")))
                {
                    var mr = ch.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null) templateMat = mr.sharedMaterial;
                }
                if (ch.name.StartsWith("SuctionRing_"))
                {
                    Destroy(ch.gameObject);
                }
            }

            Shader psShader = templateMat != null && templateMat.shader != null
                ? templateMat.shader
                : (Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));

            if (_suctionOuterMat == null && psShader != null)
            {
                _suctionOuterMat = templateMat != null ? new Material(templateMat) : new Material(psShader);
                _suctionOuterMat.name = "Mat_VFX_SuctionTubeOuter_Inst";
                if (_suctionOuterMat.HasProperty("_BaseColor")) _suctionOuterMat.SetColor("_BaseColor", new Color(0.68f, 0.95f, 1.0f, 0.24f));
                if (_suctionOuterMat.HasProperty("_Cull")) _suctionOuterMat.SetFloat("_Cull", 0f);
                _suctionOuterMat.color = new Color(0.68f, 0.95f, 1.0f, 0.24f);
            }
            if (_suctionInnerMat == null && psShader != null)
            {
                _suctionInnerMat = templateMat != null ? new Material(templateMat) : new Material(psShader);
                _suctionInnerMat.name = "Mat_VFX_SuctionTubeInner_Inst";
                if (_suctionInnerMat.HasProperty("_BaseColor")) _suctionInnerMat.SetColor("_BaseColor", new Color(0.84f, 0.98f, 1.0f, 0.34f));
                if (_suctionInnerMat.HasProperty("_Cull")) _suctionInnerMat.SetFloat("_Cull", 0f);
                _suctionInnerMat.color = new Color(0.84f, 0.98f, 1.0f, 0.34f);
            }

            if (_suctionOuterTubeMesh == null)
                _suctionOuterTubeMesh = BuildOpenTubeMesh("VFX_Mesh_SuctionOuterTube", 0.36f, 2.05f, 14.5f, 28, 10);
            if (_suctionInnerTubeMesh == null)
                _suctionInnerTubeMesh = BuildOpenTubeMesh("VFX_Mesh_SuctionInnerTube", 0.72f, 1.0f, 1.0f, 24, 6);

            Transform outerTf = suctionWindCone.Find("SuctionTube_Outer");
            if (outerTf == null)
            {
                var go = new GameObject("SuctionTube_Outer");
                go.transform.SetParent(suctionWindCone, false);
                outerTf = go.transform;
                outerTf.localPosition = new Vector3(0f, 0f, 0.05f);
                outerTf.localRotation = Quaternion.identity;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _suctionOuterTubeMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _suctionOuterMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            else
            {
                var mf = outerTf.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = _suctionOuterTubeMesh;
                var mr = outerTf.GetComponent<MeshRenderer>();
                if (mr != null && _suctionOuterMat != null) mr.sharedMaterial = _suctionOuterMat;
            }

            for (int tIdx = 0; tIdx < 4; tIdx++)
            {
                string tName = $"SuctionTube_{tIdx}";
                Transform tTf = suctionWindCone.Find(tName);
                if (tTf == null)
                {
                    var go = new GameObject(tName);
                    go.transform.SetParent(suctionWindCone, false);
                    tTf = go.transform;
                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = _suctionInnerTubeMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = _suctionInnerMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
                else
                {
                    var mf = tTf.GetComponent<MeshFilter>();
                    if (mf != null) mf.sharedMesh = _suctionInnerTubeMesh;
                    var mr = tTf.GetComponent<MeshRenderer>();
                    if (mr != null && _suctionInnerMat != null) mr.sharedMaterial = _suctionInnerMat;
                }
            }
        }

        private void CreateStationPromptAnchors()
        {
            // Stasiun P1 kini murni berbasis kontak collider fisik (tidak perlu InteractUI tombol klik)
            _p2PromptAnchor = new GameObject("P2_Hose_PromptAnchor");
            _p2PromptAnchor.transform.SetParent(p2RideSeat != null ? p2RideSeat : transform, false);
            _p2PromptAnchor.transform.localPosition = Vector3.zero;
            _p2InteractUI = InteractableUI.EnsureAttached(
                _p2PromptAnchor,
                ActionPromptType.Interact,
                string.IsNullOrEmpty(p2StationPrompt) ? "Naik" : p2StationPrompt,
                stationMountRadius + 0.6f);
            if (_p2InteractUI != null)
            {
                _p2InteractUI.TargetPlayer = PromptTargetPlayer.Anyone;
                _p2InteractUI.PromptOffset = new Vector3(0f, 1.25f, 0f);
            }
        }

        private void CreateP2CameraAnchors()
        {
            GameObject camPosGo = new GameObject("P2_VacuumAimCam_Pos");
            camPosGo.transform.SetParent(transform, false);
            _p2CamAnchor = camPosGo.transform;

            GameObject camLookGo = new GameObject("P2_VacuumAimCam_Look");
            camLookGo.transform.SetParent(transform, false);
            _p2CamLookTarget = camLookGo.transform;
        }

        // =====================================================================
        // PUBLIC STATE & POWER TRANSITIONS
        // =====================================================================

        public void EnablePowerFromWindmill()
        {
            if (_state != VacuumClimaxState.Unpowered) return;
            _state = VacuumClimaxState.PoweredOff;
            TriggerBodySquash(0.14f);
            if (slamSwitch != null) slamSwitch.RefreshVisualState();
            Debug.Log("<color=cyan>[Chapter5VacuumController]</color> Mesin Vacuum Kardus mendapat aliran daya dari Menara Kincir! Siap di-Dash Kebawah (Slam) ON!");
        }

        public void TogglePowerFromSlam()
        {
            if (_state == VacuumClimaxState.Unpowered ||
                _state == VacuumClimaxState.PaperEjectedReady ||
                _state == VacuumClimaxState.Completed)
            {
                return;
            }

            if (_state == VacuumClimaxState.PoweredOff)
            {
                _state = VacuumClimaxState.ActiveSuction;
                TriggerBodySquash(0.22f);
                var lib = PolyAndOlly.Audio.AudioManager.Library;
                if (lib != null && lib.ch5VacuumStart != null)
                    lib.ch5VacuumStart.PlayAt(transform.position, 0.92f);
                else
                    PlaySynthClip(Chapter4AudioSynth.GetChalkSuccessClip(), 0.78f);
                StartVacuumHumLoop();
                if (suctionWindCone != null) suctionWindCone.gameObject.SetActive(true);
                if (aimReticleRing != null) aimReticleRing.gameObject.SetActive(true);
                Debug.Log("<color=green>[Chapter5VacuumController]</color> VACUUM MENYALA (ON)! Gunakan Slider P1 (Naik/Turun) & Selang P2 (Kiri/Kanan) untuk menyedot daun & Kertas Ajaib!");
            }
            else if (_state == VacuumClimaxState.ActiveSuction)
            {
                _state = VacuumClimaxState.PoweredOff;
                TriggerBodySquash(0.16f);
                var lib = PolyAndOlly.Audio.AudioManager.Library;
                if (lib != null && lib.ch5VacuumStop != null)
                    lib.ch5VacuumStop.PlayAt(transform.position, 0.88f);
                else
                    PlaySynthClip(Chapter4AudioSynth.GetPencilSelectClip(), 0.70f);
                StopVacuumHumLoop();
                if (suctionWindCone != null) suctionWindCone.gameObject.SetActive(false);
                if (aimReticleRing != null) aimReticleRing.gameObject.SetActive(false);
                Debug.Log("<color=yellow>[Chapter5VacuumController]</color> VACUUM DIMATIKAN (OFF).");
            }
            else if (_state == VacuumClimaxState.PaperCapturedInside)
            {
                EjectCapturedPaperFromSnout();
            }

            if (slamSwitch != null) slamSwitch.RefreshVisualState();
        }

        public void SetHoseAimNormalized(float pitch01, float yawNeg1To1, bool immediate = false)
        {
            _targetPitchNorm = Mathf.Clamp01(pitch01);
            _targetYawNorm = Mathf.Clamp(yawNeg1To1, -1f, 1f);
            if (immediate)
            {
                _currentPitchNorm = _targetPitchNorm;
                _currentYawNorm = _targetYawNorm;
                ApplySliderAndBoneDeformation();
            }
        }

        public void EjectCapturedPaperFromSnout()
        {
            if (_isEjectingPaper || _state != VacuumClimaxState.PaperCapturedInside) return;
            _state = VacuumClimaxState.PaperEjectedReady;
            if (suctionWindCone != null) suctionWindCone.gameObject.SetActive(false);
            if (aimReticleRing != null) aimReticleRing.gameObject.SetActive(false);
            if (snoutCaptureGlowLight != null) snoutCaptureGlowLight.enabled = false;
            if (slamSwitch != null) slamSwitch.RefreshVisualState();

            // Lepaskan pemain dari stasiun & kendurkan selang perlahan kembali rebah di lantai saat daya mati!
            _p1ContactActive = false;
            DismountP2Hose(false);
            _targetPitchNorm = 0f;
            _targetYawNorm = 0f;

            StartCoroutine(EjectPaperFromSnoutRoutine());
        }

        // =====================================================================
        // UPDATE & LATEUPDATE (CO-OP CONTACT + ARMATURE FLEX, SUCTION & CAMERA)
        // =====================================================================

        private void Update()
        {
            HandleStationMountAndDismount();
            HandlePhysicalSliderContact();
            HandleCoopStationInput();

            // Smooth exponential damping for hose pitch/yaw (frame-rate independent!)
            float blend = 1f - Mathf.Exp(-hoseBlendRate * Time.deltaTime);
            _currentPitchNorm = Mathf.Lerp(_currentPitchNorm, _targetPitchNorm, blend);
            _currentYawNorm = Mathf.Lerp(_currentYawNorm, _targetYawNorm, blend);

            ApplySliderAndBoneDeformation();
            UpdateMachineJuiceAndGears();
            UpdateSuctionGameplay();
            UpdateStationPromptVisibility();
        }

        private void LateUpdate()
        {
            // Keep mounted P2 riding seamlessly atop HoseBone_15's P2_RideSeat as hose flexes!
            if (_p2Player != null && p2RideSeat != null)
            {
                Vector3 seatFwd = p2RideSeat.TransformDirection(_rideSeatLocalFwd).normalized;
                Vector3 seatUp = p2RideSeat.TransformDirection(_rideSeatLocalUp).normalized;
                _p2Player.transform.position = p2RideSeat.position + seatUp * 0.08f;
                if (seatFwd.sqrMagnitude > 0.001f)
                {
                    _p2Player.transform.rotation = Quaternion.LookRotation(seatFwd, seatUp);
                }
                SilencePlayerWalkAnim(_p2Player);

                // Update dedicated It Takes Two-style over-the-hose aiming camera anchor!
                if (_p2CamAnchor != null && _p2CamLookTarget != null)
                {
                    Vector3 aimDir = GetNozzleAimForward();
                    Vector3 nozzlePos = nozzleSuctionOrigin != null ? nozzleSuctionOrigin.position : p2RideSeat.position;
                    _p2CamAnchor.position = p2RideSeat.position - aimDir * 4.35f + Vector3.up * 2.15f;
                    _p2CamLookTarget.position = nozzlePos + aimDir * 14.5f;
                }
            }
        }

        private void ApplySliderAndBoneDeformation()
        {
            // 1. Slide P1 Cardboard Knob along corrugated front rail
            if (p1SliderKnob != null)
            {
                float xOff = Mathf.Lerp(-sliderHalfTravel, sliderHalfTravel, _currentPitchNorm);
                p1SliderKnob.localPosition = _sliderRestLocalPos + _sliderLocalRightAxis * xOff;
            }

            // 2. Distribute Pitch (P1) & Yaw (P2) smoothly across HoseBone_06..15!
            //    Bones 00..05 stay cleanly resting flat along the back flange & left floor curve;
            //    Bones 06..15 flex smoothly upward & left/right with gentle progressive S-weighting!
            int bCount = hoseBones.Count;
            if (_boneRestLocalRot == null || _boneRestLocalRot.Length != bCount) return;

            float totalPitchDeg = _currentPitchNorm * maxTotalPitchUpDeg;
            float totalYawDeg = _currentYawNorm >= 0f
                ? _currentYawNorm * maxTotalYawRightDeg
                : (-_currentYawNorm) * maxTotalYawLeftDeg;

            // Weighted distribution across flexible front bones (indices 6..15 = 10 bones)
            if (Application.isPlaying)
            {
                if (_lastSliderAudioPitchNorm < 0f) _lastSliderAudioPitchNorm = _currentPitchNorm;
                else if (Mathf.Abs(_currentPitchNorm - _lastSliderAudioPitchNorm) >= 0.08f)
                {
                    _lastSliderAudioPitchNorm = _currentPitchNorm;
                    float slPitch = Mathf.Lerp(0.88f, 1.22f, _currentPitchNorm);
                    PolyAndOlly.Audio.AudioManager.Library?.ch5VacuumSliderMove?.PlayAt(transform.position, 0.72f, slPitch);
                }
            }
            const int firstFlexBone = 6;
            int flexCount = Mathf.Max(1, bCount - firstFlexBone);
            float weightSumPitch = 0f;
            float weightSumYaw = 0f;
            for (int i = firstFlexBone; i < bCount; i++)
            {
                float u = (i - firstFlexBone + 1) / (float)flexCount;
                weightSumPitch += (0.55f + 0.90f * Mathf.Sin(u * Mathf.PI));
                weightSumYaw += (0.65f + 0.70f * u);
            }

            for (int i = 0; i < bCount; i++)
            {
                Transform b = hoseBones[i];
                if (b == null) continue;

                if (i < firstFlexBone)
                {
                    b.localRotation = _boneRestLocalRot[i];
                    continue;
                }

                float u = (i - firstFlexBone + 1) / (float)flexCount;
                float wPitch = (0.55f + 0.90f * Mathf.Sin(u * Mathf.PI)) / Mathf.Max(0.001f, weightSumPitch);
                float wYaw = (0.65f + 0.70f * u) / Mathf.Max(0.001f, weightSumYaw);

                float bonePitchDeg = totalPitchDeg * wPitch;
                float boneYawDeg = totalYawDeg * wYaw;

                // Tiny lively suction tremor along the hose while vacuum is running!
                float wobbleYaw = 0f;
                float wobblePitch = 0f;
                if (_state == VacuumClimaxState.ActiveSuction)
                {
                    wobblePitch = Mathf.Sin(Time.time * 16f + i * 0.7f) * 0.45f * u;
                    wobbleYaw = Mathf.Cos(Time.time * 13f + i * 0.9f) * 0.40f * u;
                }

                // In Unity left-handed space: +Angle around world-up = Yaw RIGHT, -Angle around world-right = Pitch UP!
                Quaternion qYaw = Quaternion.AngleAxis(boneYawDeg + wobbleYaw, _boneLocalYawAxis[i]);
                Quaternion qPitch = Quaternion.AngleAxis(-(bonePitchDeg + wobblePitch), _boneLocalPitchAxis[i]);
                b.localRotation = _boneRestLocalRot[i] * qYaw * qPitch;
            }
        }

        private void UpdateMachineJuiceAndGears()
        {
            bool running = _state == VacuumClimaxState.ActiveSuction || _state == VacuumClimaxState.PaperCapturedInside;

            // Spin all 6 cardboard side gears smoothly in-plane while running!
            if (running)
            {
                float spinSpeed = _state == VacuumClimaxState.PaperCapturedInside ? 260f : 190f;
                for (int i = 0; i < sideGearTransforms.Count; i++)
                {
                    Transform g = sideGearTransforms[i];
                    if (g == null) continue;
                    float dir = (i % 2 == 0) ? 1f : -1f;
                    Vector3 axis = (_gearLocalSpinAxis != null && i < _gearLocalSpinAxis.Length && _gearLocalSpinAxis[i].sqrMagnitude > 0.1f)
                        ? _gearLocalSpinAxis[i]
                        : Vector3.right;
                    g.Rotate(axis, dir * spinSpeed * Time.deltaTime, Space.Self);
                }
            }

            // Body squash-stretch juice + gentle humming vibration
            if (vacuumBodyVisual != null)
            {
                Vector3 scaleMult = Vector3.one;
                Vector3 posOffset = Vector3.zero;

                if (_squashTimer > 0f)
                {
                    _squashTimer = Mathf.Max(0f, _squashTimer - Time.deltaTime * 3.8f);
                    float wave = Mathf.Sin(_squashTimer * Mathf.PI * 2.5f) * _squashTimer * _squashStrength;
                    scaleMult = new Vector3(1f + wave, 1f - wave * 1.15f, 1f + wave);
                }
                else if (_state == VacuumClimaxState.PaperCapturedInside)
                {
                    // Joyful bulging pulse showing Kertas Ajaib is bouncing around inside!
                    float pulse = Mathf.Sin(Time.time * 9.5f) * 0.045f;
                    scaleMult = new Vector3(1f + pulse, 1f - pulse * 0.8f, 1f + pulse);
                    posOffset = Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 9.5f)) * 0.05f;
                }
                else if (_state == VacuumClimaxState.ActiveSuction)
                {
                    posOffset = new Vector3(
                        Mathf.Sin(Time.time * 34f) * 0.015f,
                        Mathf.Cos(Time.time * 42f) * 0.012f,
                        0f);
                }

                vacuumBodyVisual.localScale = Vector3.Scale(_bodyRestLocalScale, scaleMult);
                vacuumBodyVisual.localPosition = _bodyRestLocalPos + posOffset;
            }

            if (snoutCaptureGlowLight != null && _state == VacuumClimaxState.PaperCapturedInside)
            {
                snoutCaptureGlowLight.enabled = true;
                snoutCaptureGlowLight.intensity = 2.6f + 1.6f * Mathf.Abs(Mathf.Sin(Time.time * 7f));
            }
        }

        private void UpdateSuctionGameplay()
        {
            if (_state != VacuumClimaxState.ActiveSuction || nozzleSuctionOrigin == null)
            {
                if (suctionWindCone != null && suctionWindCone.gameObject.activeSelf)
                    suctionWindCone.gameObject.SetActive(false);
                if (aimReticleRing != null && aimReticleRing.gameObject.activeSelf)
                    aimReticleRing.gameObject.SetActive(false);
                return;
            }

            Vector3 nozzlePos = nozzleSuctionOrigin.position;
            Vector3 aimDir = GetNozzleAimForward();

            // 1. Align & animate cylindrical suction wind tubes along live nozzle direction (pulling inward into nozzle)
            if (suctionWindCone != null)
            {
                EnsureSuctionTubeVisuals();
                if (!suctionWindCone.gameObject.activeSelf) suctionWindCone.gameObject.SetActive(true);
                suctionWindCone.position = nozzlePos;
                suctionWindCone.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
                float pulse = 0.96f + 0.05f * Mathf.Sin(Time.time * 14f);
                suctionWindCone.localScale = new Vector3(pulse, pulse, 1f);

                if (_suctionOuterMat != null && _suctionOuterMat.HasProperty("_BaseMap"))
                {
                    _suctionOuterMat.SetTextureOffset("_BaseMap", new Vector2(Mathf.Repeat(Time.time * 1.45f, 1f), 0f));
                }
                if (_suctionInnerMat != null && _suctionInnerMat.HasProperty("_BaseMap"))
                {
                    _suctionInnerMat.SetTextureOffset("_BaseMap", new Vector2(Mathf.Repeat(Time.time * 2.15f, 1f), 0f));
                }

                int tubeIdx = 0;
                for (int i = 0; i < suctionWindCone.childCount; i++)
                {
                    Transform ch = suctionWindCone.GetChild(i);
                    if (ch == null) continue;
                    if (ch.name == "SuctionTube_Outer")
                    {
                        ch.localPosition = new Vector3(0f, 0f, 0.05f);
                        ch.localRotation = Quaternion.Euler(0f, 0f, (Time.time * 65f) % 360f);
                        ch.localScale = Vector3.one;
                        continue;
                    }
                    if (!ch.name.StartsWith("SuctionTube_")) continue;
                    // Hollow cylindrical wind tubes flow inward from +11.8m right into the nozzle mouth (+0.1m)
                    float phase = Mathf.Repeat(Time.time * 1.05f + tubeIdx * 0.25f, 1f);
                    float distZ = Mathf.Lerp(11.8f, 0.1f, phase);
                    float radius = Mathf.Lerp(1.65f, 0.36f, phase * 0.85f);
                    float tubeLen = Mathf.Lerp(2.8f, 1.5f, phase);
                    ch.localPosition = new Vector3(0f, 0f, distZ);
                    float spin = (Time.time * (190f + tubeIdx * 45f)) % 360f;
                    ch.localRotation = Quaternion.Euler(0f, 0f, spin);
                    ch.localScale = new Vector3(radius, radius, tubeLen);
                    tubeIdx++;
                }
            }

            // 2. Position Glowing Target Reticle Ring where the suction ray hits the canopy plane
            bool hittingAnything = false;
            if (aimReticleRing != null)
            {
                if (!aimReticleRing.gameObject.activeSelf) aimReticleRing.gameObject.SetActive(true);
                float reticleDist = 14f;
                if (giantTreeCanopyTarget != null)
                {
                    float proj = Vector3.Dot(giantTreeCanopyTarget.position - nozzlePos, aimDir);
                    reticleDist = Mathf.Clamp(proj - 3.6f, 4.5f, suctionRange - 2f);
                }
                aimReticleRing.position = nozzlePos + aimDir * reticleDist;
                aimReticleRing.rotation = Quaternion.LookRotation(aimDir, Vector3.up) * Quaternion.Euler(0f, 0f, Time.time * 90f);
            }

            // 3. Kumpulkan cluster daun di dalam kerucut hisap -> tarik maksimal `maxSimultaneousClusters` (2) terkuat
            //    agar menyedot punya usaha (~20 detik total) sementara cluster lain di pinggir kerucut ikut bergetar!
            int suckedShieldCount = 0;
            var hitClusters = new List<(Chapter5TreeLeafCluster cluster, float intensity)>();
            for (int i = 0; i < treeLeafClusters.Count; i++)
            {
                Chapter5TreeLeafCluster cluster = treeLeafClusters[i];
                if (cluster == null) continue;
                if (cluster.IsSucked)
                {
                    if (cluster.IsShieldCluster) suckedShieldCount++;
                    continue;
                }
                if (cluster.IsDetaching) continue;

                float intensity = EvaluateSuctionIntensity(nozzlePos, aimDir, cluster.transform.position);
                if (intensity > 0f)
                {
                    hitClusters.Add((cluster, intensity));
                }
            }

            if (hitClusters.Count > 0)
            {
                hittingAnything = true;
                hitClusters.Sort((a, b) => b.intensity.CompareTo(a.intensity));
                int maxActive = Mathf.Max(1, maxSimultaneousClusters);
                for (int i = 0; i < hitClusters.Count; i++)
                {
                    Chapter5TreeLeafCluster cluster = hitClusters[i].cluster;
                    float intensity = hitClusters[i].intensity;
                    if (i < maxActive)
                    {
                        bool detached = cluster.ApplySuction(Time.deltaTime, nozzleSuctionOrigin, intensity, SpawnFlyingLoosePetal);
                        if (detached)
                        {
                            _suckedLeafCount++;
                            TriggerBodySquash(0.10f);
                            if (PolyAndOlly.Audio.AudioManager.Library?.ch5VacuumSuckLeaf != null)
                                PolyAndOlly.Audio.AudioManager.Library.ch5VacuumSuckLeaf.PlayAt(nozzlePos, 0.86f);
                            else
                                PlaySynthClip(Chapter4AudioSynth.GetPencilSelectClip(), 0.55f);
                            Debug.Log($"<color=lime>[Chapter5VacuumController]</color> Cluster daun '{cluster.name}' tersedot! ({_suckedLeafCount}/{treeLeafClusters.Count})");
                        }
                    }
                    else
                    {
                        cluster.ApplyGentleRustle(Time.deltaTime);
                    }
                }
            }

            // 4. Wajib bersihkan minimal `requiredTotalClustersForPaper` (8) cluster termasuk shield sebelum Kertas Ajaib bisa ditarik lepas (~5.5s)!
            bool paperUnlocked = _suckedLeafCount >= Mathf.Min(requiredTotalClustersForPaper, TotalLeafClusters) &&
                                 suckedShieldCount >= requiredShieldClustersForPaper;
            if (magicPaperItem != null && !_isPaperFlyingToNozzle && !magicPaperItem.IsCollected && paperUnlocked)
            {
                float paperIntensity = EvaluateSuctionIntensity(nozzlePos, aimDir, magicPaperItem.transform.position);
                if (paperIntensity > 0f)
                {
                    hittingAnything = true;
                    _paperSuctionProgress = Mathf.Clamp01(_paperSuctionProgress + (Time.deltaTime * paperIntensity) / Mathf.Max(0.5f, paperSuctionDuration));

                    // Getaran makin kencang saat Kertas Ajaib perlahan terlepas dari ranting!
                    Vector3 pull = (nozzlePos - _paperSnaggedWorldPos).normalized;
                    float amp = 0.08f + 0.30f * _paperSuctionProgress;
                    magicPaperItem.transform.position = _paperSnaggedWorldPos + pull * (0.85f * _paperSuctionProgress)
                        + new Vector3(Mathf.Sin(Time.time * 50f) * amp, Mathf.Cos(Time.time * 44f) * amp, 0f);

                    if (_paperSuctionProgress >= 1f)
                    {
                        _isPaperFlyingToNozzle = true;
                        StartCoroutine(SuckPaperIntoNozzleRoutine());
                    }
                }
                else
                {
                    _paperSuctionProgress = Mathf.Max(0f, _paperSuctionProgress - Time.deltaTime * 0.15f);
                }
            }

            // Dynamic pitch boost on vacuum hum loop while actively pulling foliage/paper
            if (_vacuumHumLoopSource != null && _vacuumHumLoopSource.isPlaying)
            {
                float targetPitch = hittingAnything ? 1.18f : 0.96f;
                _vacuumHumLoopSource.pitch = Mathf.Lerp(_vacuumHumLoopSource.pitch, targetPitch, Time.deltaTime * 6f);
            }
            if (hittingAnything)
            {
                _suctionHumTimer -= Time.deltaTime;
                if (_suctionHumTimer <= 0f)
                {
                    _suctionHumTimer = 0.42f;
                    PolyAndOlly.Audio.AudioManager.Library?.ch5LeafRustleSuck?.PlayAt(nozzlePos, 0.45f, 1.08f);
                }
            }
        }

        private float EvaluateSuctionIntensity(Vector3 nozzlePos, Vector3 aimDir, Vector3 targetWorldPos)
        {
            Vector3 toTarget = targetWorldPos - nozzlePos;
            float dist = toTarget.magnitude;
            if (dist < 0.4f || dist > suctionRange) return 0f;

            float forwardProj = Vector3.Dot(toTarget, aimDir);
            if (forwardProj <= 0.2f) return 0f;

            float angle = Vector3.Angle(aimDir, toTarget / dist);
            float perpDist = Vector3.Cross(aimDir, toTarget).magnitude;

            if (angle <= suctionConeHalfAngleDeg || perpDist <= suctionConeTubeRadius)
            {
                float angFactor = Mathf.Clamp01(1f - angle / Mathf.Max(2f, suctionConeHalfAngleDeg + 3f));
                return Mathf.Lerp(0.55f, 1.25f, angFactor);
            }
            return 0f;
        }

        private IEnumerator SuckPaperIntoNozzleRoutine()
        {
            Debug.Log("<color=yellow>[Chapter5VacuumController]</color> KERTAS AJAIB TERLEPAS DARI POHON & TERSEDOT MASUK KE SELANG VACUUM!");
            if (PolyAndOlly.Audio.AudioManager.Library?.ch5VacuumSuckLeaf != null)
                PolyAndOlly.Audio.AudioManager.Library.ch5VacuumSuckLeaf.PlayAt(transform.position, 0.95f, 1.15f);
            else
                PlaySynthClip(Chapter4AudioSynth.GetChalkSuccessClip(), 0.85f);

            // Burst 8 festive petals/leaves around the freed paper
            for (int i = 0; i < 8; i++)
            {
                SpawnFlyingLoosePetal(magicPaperItem.transform.position + UnityEngine.Random.insideUnitSphere * 1.1f);
            }

            Vector3 startPos = magicPaperItem.transform.position;
            Quaternion startRot = magicPaperItem.transform.rotation;
            float dur = 0.85f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = t * t * (2.2f - 1.2f * t);
                Vector3 nozzlePos = nozzleSuctionOrigin != null ? nozzleSuctionOrigin.position : transform.position;
                Vector3 swirl = Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.9f) + transform.right * (Mathf.Cos(t * Mathf.PI * 3f) * 0.65f * (1f - t));
                magicPaperItem.transform.position = Vector3.Lerp(startPos, nozzlePos, ease) + swirl;
                magicPaperItem.transform.rotation = startRot * Quaternion.Euler(t * 540f, t * 720f, 0f);
                magicPaperItem.transform.localScale = _paperInitialScale * Mathf.Lerp(1f, 0.12f, t * t);
                yield return null;
            }

            // Paper is now captured inside the Vacuum box!
            magicPaperItem.gameObject.SetActive(false);
            _state = VacuumClimaxState.PaperCapturedInside;
            StopVacuumHumLoop();
            TriggerBodySquash(0.28f);
            if (PolyAndOlly.Audio.AudioManager.Library?.sharedPhaseFanfare != null)
                PolyAndOlly.Audio.AudioManager.Library.sharedPhaseFanfare.Play(0.90f);
            else
                PlaySynthClip(Chapter4AudioSynth.GetPhaseCompleteClip(), 0.85f);
            PulseAllCameras(0.32f);

            if (suctionWindCone != null) suctionWindCone.gameObject.SetActive(false);
            if (aimReticleRing != null) aimReticleRing.gameObject.SetActive(false);
            if (snoutCaptureGlowLight != null) snoutCaptureGlowLight.enabled = true;
            if (slamSwitch != null) slamSwitch.RefreshVisualState();

            Debug.Log("<color=yellow>[Chapter5VacuumController]</color> KERTAS AJAIB TERSIMPAN DI DALAM VACUUM! Dash Kebawah pada Tombol ON/OFF untuk mematikan Vacuum & mengeluarkan Kertas Ajaib!");
        }

        private IEnumerator EjectPaperFromSnoutRoutine()
        {
            _isEjectingPaper = true;
            StopVacuumHumLoop();
            TriggerBodySquash(0.30f);
            PulseAllCameras(0.30f);
            if (PolyAndOlly.Audio.AudioManager.Library?.ch5VacuumEjectPaper != null)
                PolyAndOlly.Audio.AudioManager.Library.ch5VacuumEjectPaper.PlayAt(transform.position, 0.96f);
            else
                PlaySynthClip(Chapter4AudioSynth.GetChalkSuccessClip(), 0.90f);

            Vector3 startPos = frontSnoutEjectPoint != null
                ? frontSnoutEjectPoint.position
                : transform.position + transform.forward * 1.4f + Vector3.up * 0.9f;
            Vector3 ejectFwd = frontSnoutEjectPoint != null
                ? frontSnoutEjectPoint.TransformDirection(_snoutEjectLocalDir).normalized
                : transform.forward;
            ejectFwd.y = 0f;
            if (ejectFwd.sqrMagnitude < 0.01f) ejectFwd = transform.forward;
            ejectFwd.Normalize();

            Vector3 landingPos = startPos + ejectFwd * 3.8f;
            landingPos.y = transform.position.y + 1.15f;

            if (magicPaperItem != null)
            {
                magicPaperItem.gameObject.SetActive(true);
                magicPaperItem.transform.position = startPos;
                magicPaperItem.transform.localScale = _paperInitialScale * 0.25f;

                // Celebrate with colorful petals popping out of the snout alongside the Magic Paper!
                for (int i = 0; i < 6; i++)
                {
                    SpawnPoppedConfettiPetal(startPos, ejectFwd);
                }

                float dur = 0.95f;
                float elapsed = 0f;
                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / dur);
                    float ease = 1f - Mathf.Pow(1f - t, 2.5f);
                    Vector3 arcPos = Vector3.Lerp(startPos, landingPos, ease) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 2.1f);
                    magicPaperItem.transform.position = arcPos;
                    magicPaperItem.transform.rotation = Quaternion.Euler(0f, t * 540f, Mathf.Sin(t * Mathf.PI) * 18f);
                    magicPaperItem.transform.localScale = Vector3.Lerp(_paperInitialScale * 0.25f, _paperInitialScale * 0.82f, ease);
                    yield return null;
                }

                magicPaperItem.transform.position = landingPos;
                magicPaperItem.transform.rotation = Quaternion.identity;
                magicPaperItem.transform.localScale = _paperInitialScale * 0.82f;
                magicPaperItem.SetInteractableReady(true);
            }

            _isEjectingPaper = false;
            Debug.Log("<color=green>[Chapter5VacuumController]</color> Kertas Ajaib keluar dari moncong depan Vacuum! Tekan Interact [E/F/X] untuk mengambil & memulai Cutscene Tamat!");
        }

        private void SpawnFlyingLoosePetal(Vector3 spawnWorldPos)
        {
            if (loosePetalTemplates == null || loosePetalTemplates.Count == 0 || nozzleSuctionOrigin == null) return;
            GameObject tpl = loosePetalTemplates[UnityEngine.Random.Range(0, loosePetalTemplates.Count)];
            if (tpl == null) return;

            GameObject petal = Instantiate(tpl, spawnWorldPos, UnityEngine.Random.rotation);
            petal.name = "FlyingSuctionPetal";
            petal.SetActive(true);
            petal.transform.localScale = tpl.transform.lossyScale * UnityEngine.Random.Range(0.9f, 1.45f);
            StartCoroutine(FlyLoosePetalRoutine(petal, nozzleSuctionOrigin));
        }

        private IEnumerator FlyLoosePetalRoutine(GameObject petal, Transform target)
        {
            Vector3 startPos = petal.transform.position;
            Vector3 startScale = petal.transform.localScale;
            Vector3 swirlAxis = UnityEngine.Random.onUnitSphere;
            float dur = UnityEngine.Random.Range(0.45f, 0.72f);
            float elapsed = 0f;
            while (elapsed < dur && petal != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                Vector3 endPos = target != null ? target.position : startPos;
                Vector3 pos = Vector3.Lerp(startPos, endPos, t * t) + swirlAxis * (Mathf.Sin(t * Mathf.PI) * 0.65f);
                petal.transform.position = pos;
                petal.transform.Rotate(360f * Time.deltaTime, 480f * Time.deltaTime, 240f * Time.deltaTime);
                petal.transform.localScale = startScale * Mathf.Lerp(1f, 0.1f, t);
                yield return null;
            }
            if (petal != null) Destroy(petal);
        }

        private void SpawnPoppedConfettiPetal(Vector3 snoutPos, Vector3 forwardDir)
        {
            if (loosePetalTemplates == null || loosePetalTemplates.Count == 0) return;
            GameObject tpl = loosePetalTemplates[UnityEngine.Random.Range(0, loosePetalTemplates.Count)];
            if (tpl == null) return;

            GameObject petal = Instantiate(tpl, snoutPos, UnityEngine.Random.rotation);
            petal.SetActive(true);
            petal.transform.localScale = tpl.transform.lossyScale * 1.15f;
            Vector3 vel = forwardDir * UnityEngine.Random.Range(3.2f, 5.5f)
                        + Vector3.up * UnityEngine.Random.Range(2.5f, 4.5f)
                        + transform.right * UnityEngine.Random.Range(-2.2f, 2.2f);
            StartCoroutine(BurstPetalRoutine(petal, vel));
        }

        private IEnumerator BurstPetalRoutine(GameObject petal, Vector3 velocity)
        {
            float dur = 1.15f;
            float elapsed = 0f;
            while (elapsed < dur && petal != null)
            {
                elapsed += Time.deltaTime;
                velocity += Vector3.down * (6.5f * Time.deltaTime);
                petal.transform.position += velocity * Time.deltaTime;
                petal.transform.Rotate(240f * Time.deltaTime, 320f * Time.deltaTime, 180f * Time.deltaTime);
                yield return null;
            }
            if (petal != null) Destroy(petal);
        }

        // =====================================================================
        // P1 PHYSICAL SLIDER CONTACT & P2 HOSE MOUNT / DISMOUNT
        // =====================================================================

        private void HandlePhysicalSliderContact()
        {
            _p1ContactActive = false;
            if (p1SliderKnob == null || _state == VacuumClimaxState.PaperEjectedReady || _state == VacuumClimaxState.Completed)
                return;

            var touching = _touchingBuffer;
            touching.Clear();

            if (p1SliderContact != null)
            {
                IReadOnlyList<BasePlayerController> fromTrigger = p1SliderContact.TouchingPlayers;
                for (int i = 0; i < fromTrigger.Count; i++)
                {
                    BasePlayerController p = fromTrigger[i];
                    if (IsEligibleSliderContactPlayer(p) && !touching.Contains(p))
                        touching.Add(p);
                }
            }

            // Overlap box ketat mengikuti mesh P1_Knob_Body agar player harus menyentuh fisik knob sebelum menggeser
            Vector3 knobCenter = p1SliderKnob.TransformPoint(new Vector3(0f, -0.06f, 0f));
            Vector3 knobHalfExtents = Vector3.Scale(new Vector3(0.27f, 0.20f, 0.26f), p1SliderKnob.lossyScale);
            int hitCount = Physics.OverlapBoxNonAlloc(
                knobCenter,
                knobHalfExtents,
                _knobOverlapBuffer,
                p1SliderKnob.rotation,
                ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _knobOverlapBuffer[i];
                if (hit == null) continue;
                BasePlayerController p = hit.GetComponentInParent<BasePlayerController>();
                if (IsEligibleSliderContactPlayer(p) && !touching.Contains(p))
                    touching.Add(p);
            }

            if (touching.Count == 0) return;

            _p1ContactActive = true;

            if (_state == VacuumClimaxState.Unpowered)
                return;

            for (int i = 0; i < touching.Count; i++)
            {
                BasePlayerController p = touching[i];
                Vector3 worldPush = GetPlayerHorizontalMoveVector(p);
                float axis = 0f;
                if (worldPush.sqrMagnitude > 0.002f)
                {
                    axis = Vector3.Dot(worldPush.normalized, transform.right);
                }

                // Dukungan ekstra: jika player menggerakkan input horizontal raw saat menempel di depan rail
                if (Mathf.Abs(axis) < 0.08f)
                {
                    Vector2 raw = ReadStationMoveInput(p);
                    if (Mathf.Abs(raw.x) > 0.08f)
                        axis = raw.x;
                }

                if (Mathf.Abs(axis) > 0.08f)
                {
                    _targetPitchNorm = Mathf.Clamp01(_targetPitchNorm + axis * sliderContactSpeed * Time.deltaTime);
                }
            }
        }

        private bool IsEligibleSliderContactPlayer(BasePlayerController p)
        {
            return p != null && p.gameObject.activeInHierarchy && !p.IsMountedVehicle && p != _p2Player;
        }

        private Vector3 GetPlayerHorizontalMoveVector(BasePlayerController player)
        {
            if (player == null) return Vector3.zero;

            Vector3 desired = player.DesiredMoveDirection;
            desired.y = 0f;
            if (desired.sqrMagnitude > 0.01f) return desired;

            Vector2 raw = ReadStationMoveInput(player);
            if (raw.sqrMagnitude > 0.01f)
            {
                Camera cam = player.CurrentActiveCamera != null ? player.CurrentActiveCamera : Camera.main;
                if (cam != null)
                {
                    Vector3 f = cam.transform.forward; f.y = 0f; f.Normalize();
                    Vector3 r = cam.transform.right; r.y = 0f; r.Normalize();
                    Vector3 camDir = r * raw.x + f * raw.y;
                    if (camDir.sqrMagnitude > 0.01f) return camDir;
                }
                return new Vector3(raw.x, 0f, raw.y);
            }

            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                Vector3 v = rb.linearVelocity;
                v.y = 0f;
                if (v.sqrMagnitude > 0.02f) return v;
            }
            return Vector3.zero;
        }

        private void HandleStationMountAndDismount()
        {
            if (_state == VacuumClimaxState.PaperEjectedReady || _state == VacuumClimaxState.Completed) return;

            // 1. Jika P2 sedang naik selang, cek tombol turun terlebih dulu & SEGERA RETURN agar tidak re-mount di frame yang sama!
            if (_p2Player != null)
            {
                if (Time.time >= _p2CooldownUntil && IsPlayerPressingDismount(_p2Player))
                {
                    DismountP2Hose(false);
                    return;
                }
                // Selagi masih ada pengendara P2, jangan mount pemain lain ke kursi yang sama
                return;
            }

            if (_state == VacuumClimaxState.Unpowered) return;
            if (Time.time < _p2CooldownUntil) return;

            var allPlayers = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < allPlayers.Length; i++)
            {
                BasePlayerController p = allPlayers[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;
                if (_playerCooldownUntil.TryGetValue(p, out float until) && Time.time < until) continue;
                if (!IsPlayerPressingInteract(p)) continue;

                float distP2 = FlatDistance(p.transform.position, p2RideSeat != null ? p2RideSeat.position : transform.position);
                if (distP2 <= stationMountRadius + 0.6f)
                {
                    MountP2Hose(p);
                    return;
                }
            }
        }

        private void HandleCoopStationInput()
        {
            // Station P2 Hose -> Yaw Left / Right (P1 kini dikendalikan lewat kontak fisik Collider Knob)
            if (_p2Player != null)
            {
                Vector2 move = ReadStationMoveInput(_p2Player);
                if (Mathf.Abs(move.x) > 0.08f)
                {
                    _targetYawNorm = Mathf.Clamp(_targetYawNorm + move.x * yawControlSpeed * Time.deltaTime, -1f, 1f);
                }
            }
        }

        public void MountP2Hose(BasePlayerController player)
        {
            if (player == null || _p2Player != null) return;
            _p2Player = player;
            LockPlayerToStation(player, disableColliders: true);
            _p2CooldownUntil = Time.time + 0.45f;
            _playerCooldownUntil[player] = Time.time + 0.45f;

            // Activate over-the-hose aiming camera for the player riding the hose!
            _p2OverriddenCamera = FindCameraForPlayer(player);
            if (_p2OverriddenCamera != null && _p2CamAnchor != null && _p2CamLookTarget != null)
            {
                Vector3 aimDir = GetNozzleAimForward();
                Vector3 nozzlePos = nozzleSuctionOrigin != null ? nozzleSuctionOrigin.position : p2RideSeat.position;
                _p2CamAnchor.position = p2RideSeat.position - aimDir * 4.35f + Vector3.up * 2.15f;
                _p2CamLookTarget.position = nozzlePos + aimDir * 14.5f;
                _p2OverriddenCamera.SetExternalCameraOverride(_p2CamAnchor, _p2CamLookTarget, 7.5f);
            }

            if (PolyAndOlly.Audio.AudioManager.Library?.sharedBouncyPad != null)
                PolyAndOlly.Audio.AudioManager.Library.sharedBouncyPad.PlayAt(player.transform.position, 0.80f, 1.12f);
            else
                PlaySynthClip(Chapter4AudioSynth.GetPencilSelectClip(), 0.72f);
            Debug.Log($"<color=magenta>[Chapter5VacuumController]</color> {player.name} NAIK ke Selang Vacuum (P2 — Belok Kiri/Kanan)!");
        }

        public void DismountP2Hose(bool isDeathRespawn = false)
        {
            if (_p2Player == null) return;
            BasePlayerController player = _p2Player;
            _p2Player = null;
            _p2CooldownUntil = Time.time + 0.65f;
            _playerCooldownUntil[player] = Time.time + 0.65f;

            if (_p2OverriddenCamera != null)
            {
                _p2OverriddenCamera.ClearExternalCameraOverride();
                _p2OverriddenCamera = null;
            }

            Vector3 dropPos = FindSafeDropWorldPos(player);
            UnlockPlayerFromStation(player, isDeathRespawn, dropPos);
            Debug.Log($"<color=magenta>[Chapter5VacuumController]</color> {player.name} TURUN dari Selang Vacuum dengan selamat di {dropPos}.");
        }

        private Vector3 FindSafeDropWorldPos(BasePlayerController player)
        {
            Vector3[] candidates =
            {
                transform.position - transform.right * 3.0f + transform.forward * 1.2f,
                transform.position - transform.right * 2.8f - transform.forward * 1.5f,
                transform.position + transform.forward * 3.4f - transform.right * 1.0f,
                transform.position - transform.forward * 2.8f,
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                Vector3 origin = candidates[i] + Vector3.up * 3.0f;
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 5.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.point.y >= transform.position.y - 0.3f)
                    {
                        return hit.point + Vector3.up * 0.15f;
                    }
                }
            }

            Vector3 fallback = transform.position - transform.right * 2.6f + transform.forward * 1.4f;
            fallback.y = transform.position.y + 0.15f;
            return fallback;
        }

        private void LockPlayerToStation(BasePlayerController player, bool disableColliders)
        {
            player.IsMountedVehicle = true;
            player.IsMovementLocked = true;
            player.SetInputActive(false);
            player.SetMoveInput(Vector2.zero);
            player.SetSprintInput(false);

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            if (disableColliders)
            {
                foreach (Collider c in player.GetComponentsInChildren<Collider>(true))
                    c.enabled = false;
            }
        }

        private void UnlockPlayerFromStation(BasePlayerController player, bool isDeathRespawn, Vector3 safeDropWorldPos)
        {
            player.transform.SetParent(null, true);
            if (!isDeathRespawn)
            {
                player.transform.position = safeDropWorldPos;
                player.transform.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
            }
            foreach (Collider c in player.GetComponentsInChildren<Collider>(true))
                c.enabled = true;
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
            Rigidbody rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.linearVelocity = Vector3.zero;
            }
            player.IsMountedVehicle = false;
            player.IsMovementLocked = false;
            player.SetInputActive(true);
        }

        private void HandlePlayerRespawned(GameObject respawnedObj)
        {
            if (_p2Player != null && (respawnedObj == _p2Player.gameObject || respawnedObj.GetComponent<BasePlayerController>() == _p2Player))
                DismountP2Hose(true);
        }

        private void HandlePaperCollected()
        {
            _p1ContactActive = false;
            DismountP2Hose(false);
            _state = VacuumClimaxState.Completed;
            if (slamSwitch != null) slamSwitch.RefreshVisualState();
        }

        // =====================================================================
        // HELPERS & DIEGETIC CLIMAX HUD
        // =====================================================================

        private Vector3 GetNozzleAimForward()
        {
            if (nozzleSuctionOrigin == null) return transform.forward;
            Vector3 d = nozzleSuctionOrigin.TransformDirection(_nozzleAimLocalDir);
            return d.sqrMagnitude > 0.001f ? d.normalized : transform.forward;
        }

        private static bool IsPlayerPressingInteract(BasePlayerController player)
        {
            if (PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI()) return false;
            InputSourceType src = player.GetEffectiveInputSource();
            Gamepad pad = player.GetEffectiveGamepad();
            if (PlayerActionMapping.IsInteractPressed(src, pad)) return true;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (src == InputSourceType.KeyboardProfile1 && (kb.eKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame))
                    return true;
                if (src == InputSourceType.KeyboardProfile2 && (kb.slashKey.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame))
                    return true;
            }
            if (pad != null && pad.buttonWest.wasPressedThisFrame)
                return true;
            if (src == InputSourceType.GamepadDevice && pad == null && Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)
                return true;
            return false;
        }

        private static bool IsPlayerPressingDismount(BasePlayerController player)
        {
            if (IsPlayerPressingInteract(player)) return true;

            InputSourceType src = player.GetEffectiveInputSource();
            Gamepad pad = player.GetEffectiveGamepad();
            if (pad == null && src == InputSourceType.GamepadDevice)
                pad = Gamepad.current;

            if (PlayerActionMapping.IsJumpPressed(src, pad)) return true;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (src == InputSourceType.KeyboardProfile1 &&
                    (kb.spaceKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame))
                    return true;
                if (src == InputSourceType.KeyboardProfile2 &&
                    (kb.enterKey.wasPressedThisFrame || kb.rightCtrlKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame ||
                     kb.periodKey.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame))
                    return true;
            }
            if (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame))
                return true;

            return false;
        }

        private static Vector2 ReadStationMoveInput(BasePlayerController player)
        {
            InputSourceType src = player.GetEffectiveInputSource();
            Gamepad pad = player.GetEffectiveGamepad();
            Vector2 v = PlayerActionMapping.ReadMoveInput(src, pad);
            if (v.sqrMagnitude > 0.01f) return v;

            // Helpful gamepad stick & D-pad fallback
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f) return stick;

                Vector2 dp = pad.dpad.ReadValue();
                if (dp.sqrMagnitude > 0.01f) return dp;
            }
            return Vector2.zero;
        }

        private static CameraController FindCameraForPlayer(BasePlayerController player)
        {
            if (player == null) return null;
            var cams = FindObjectsByType<CameraController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].Target == player.transform)
                    return cams[i];
            }
            return cams.Length > 0 ? cams[0] : null;
        }

        private static void SilencePlayerWalkAnim(BasePlayerController player)
        {
            Animator anim = player.GetComponent<Animator>() ?? player.GetComponentInChildren<Animator>();
            if (anim == null || anim.runtimeAnimatorController == null) return;
            foreach (AnimatorControllerParameter param in anim.parameters)
            {
                if (param.type == AnimatorControllerParameterType.Bool && (param.name == "IsWalking" || param.name == "IsSprinting"))
                    anim.SetBool(param.name, false);
                else if (param.type == AnimatorControllerParameterType.Float && param.name == "Speed")
                    anim.SetFloat(param.name, 0f);
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            return new Vector2(a.x - b.x, a.z - b.z).magnitude;
        }

        private void TriggerBodySquash(float strength)
        {
            _squashStrength = Mathf.Max(_squashStrength, strength);
            _squashTimer = 1f;
        }

        private void PlaySynthClip(AudioClip clip, float volume)
        {
            if (_audioSource != null && clip != null)
            {
                PolyAndOlly.Audio.AudioManager.RouteSourceToWorldMixer(_audioSource, 0.6f);
                _audioSource.PlayOneShot(clip, volume);
            }
        }

        private void StartVacuumHumLoop()
        {
            if (!Application.isPlaying) return;
            if (_vacuumHumLoopSource == null)
            {
                var lib = PolyAndOlly.Audio.AudioManager.Library;
                if (lib != null && lib.ch5VacuumHumLoop != null)
                {
                    _vacuumHumLoopSource = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(gameObject, lib.ch5VacuumHumLoop, 0.48f, 7f, 32f, 1.0f);
                }
            }
            if (_vacuumHumLoopSource != null && !_vacuumHumLoopSource.isPlaying)
            {
                _vacuumHumLoopSource.pitch = 0.96f;
                _vacuumHumLoopSource.Play();
            }
        }

        private void StopVacuumHumLoop()
        {
            if (_vacuumHumLoopSource != null && _vacuumHumLoopSource.isPlaying)
            {
                _vacuumHumLoopSource.Stop();
            }
        }

        private void PulseAllCameras(float trauma)
        {
            var cams = FindObjectsByType<CameraController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null) cams[i].AddShakeTrauma(trauma);
            }
        }

        private void UpdateStationPromptVisibility()
        {
            bool stationsOpen = _state == VacuumClimaxState.PoweredOff ||
                                _state == VacuumClimaxState.ActiveSuction ||
                                _state == VacuumClimaxState.PaperCapturedInside;
            if (_p2InteractUI != null) _p2InteractUI.enabled = stationsOpen && _p2Player == null;
        }
    }
}
