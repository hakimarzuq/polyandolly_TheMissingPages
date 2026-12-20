using System.Collections;
using UnityEngine;
using TMPro;
using Chapter1.Common;
using Chapter2.CapsuleRide;

namespace Chapter3.CapsuleRide
{
    /// <summary>
    /// Gerbang palang berputar dengan panel penutup geometri (Full Barrier Cover Panel).
    /// Berputar ke atas (Rotate Up 90 derajat di sumbu Z) saat tombol bentuk yang cocok di-slam.
    /// Dilengkapi penutup fisik penuh (penutup jalur), collider solid, dan deadly hazard trigger
    /// yang mengeliminasi/respawn pemain jika mencoba menerobos saat gerbang tertutup.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class RotatingBarrierGate : MonoBehaviour
    {
        [Header("Shape & Lane Config")]
        [SerializeField] private GeometryShapeType requiredShape = GeometryShapeType.Square;
        [SerializeField] private int onLane = 1; // 0 = Kiri, 1 = Tengah, 2 = Kanan
        [SerializeField] private bool isStaticLockedGate = false; // Jika true, gerbang barikade statis (selalu tertutup)

        [Header("Bangun Ruang 3D (Chapter 2)")]
        [SerializeField] private bool useBangunRuang = false;
        [SerializeField] private BangunRuangType bangunRuangType = BangunRuangType.Kubus;

        [Header("Barrier Mechanical Arm & Penutup")]
        [SerializeField] private Transform barrierArm;
        [SerializeField] private Collider barrierCollider; // Solid physical blocker
        [SerializeField] private Collider hazardTrigger; // Deadly hazard trigger
        [SerializeField] private Transform gatePanel; // Visual penutup gerbang
        [SerializeField] private bool useTopHingeDoor = false; // True untuk pintu gantung Gate2 (rotasi -90° sumbu X kebelakang)
        [SerializeField] private float openAngle = 90f; // Rotasi terbuka (sumbu Z untuk palang lama, atau -X untuk pintu gantung)
        [SerializeField] private float rotateSpeed = 8f;

        [Header("Visual Indicators & Appearance")]
        [SerializeField] private Renderer barrierRenderer;
        [SerializeField] private TMP_Text gateSignText;
        [SerializeField] private Color shapeColor = new Color(0.05f, 0.55f, 1.0f, 1.0f);

        [Header("Audio & Hazard FX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip gateRotateSound;
        [SerializeField] private AudioClip electricZapSound;
        [SerializeField] private ParticleSystem hazardParticles;

        public GeometryShapeType RequiredShape => requiredShape;
        public int OnLane => onLane;
        public bool IsStaticLockedGate => isStaticLockedGate;
        public bool UseBangunRuang => useBangunRuang;
        public BangunRuangType BangunRuang => bangunRuangType;
        public BangunRuangType BangunRuangType => bangunRuangType;
        public bool IsOpen => _isOpen;
        public Collider HazardTrigger => hazardTrigger;
        public Collider BarrierCollider => barrierCollider;
        public Transform GatePanel => gatePanel;
        public Transform BarrierArm => barrierArm;

        public void SetBangunRuang(BangunRuangType type)
        {
            useBangunRuang = true;
            bangunRuangType = type;
        }

        public void ConfigureDoorHinge(bool topHinge, float swingAngle = 90f, float speed = 8.5f)
        {
            useTopHingeDoor = topHinge;
            openAngle = swingAngle;
            rotateSpeed = speed;
            _closedRot = Quaternion.identity;
            _openRot = useTopHingeDoor ? Quaternion.Euler(-Mathf.Abs(openAngle), 0f, 0f) : Quaternion.Euler(0f, 0f, openAngle);
        }

        public void ConfigureRuntimeShape(BangunRuangType newShape, int newLane, bool isStaticLocked, GameObject runtimePrefabOverride = null)
        {
            useBangunRuang = true;
            bangunRuangType = newShape;
            onLane = newLane;
            isStaticLockedGate = isStaticLocked;
            // Warna bangun ruang selalu menampilkan identitas bentuknya (di Gate2 papan kayu tetap alami, solid-color bentuk jadi pembeda)
            shapeColor = useTopHingeDoor
                ? BangunRuangMetadata.GetTemplateColor(newShape)
                : (isStaticLocked ? new Color(0.75f, 0.15f, 0.18f, 1.0f) : BangunRuangMetadata.GetTemplateColor(newShape));

            if (barrierArm == null)
            {
                barrierArm = transform.Find("Gate_Arm") ?? transform.Find("Arm_Pivot");
            }

            if (barrierArm != null)
            {
                barrierArm.localRotation = Quaternion.identity;
                _isOpen = false;

                Transform existingModel = barrierArm.Find("Model_BangunRuang");
                if (existingModel != null)
                {
                    existingModel.name = "__OldModel_Destroy";
                    existingModel.SetParent(null, false);
                    if (Application.isPlaying) Destroy(existingModel.gameObject);
                    else DestroyImmediate(existingModel.gameObject);
                }

                GameObject fbxAsset = runtimePrefabOverride;
#if UNITY_EDITOR
                if (fbxAsset == null)
                {
                    string fbxPath = BangunRuangMetadata.GetFbxAssetPath(newShape);
                    fbxAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                }
#endif
                if (fbxAsset != null)
                {
                    GameObject modelGO = Instantiate(fbxAsset, barrierArm);
                    modelGO.name = "Model_BangunRuang";
                    modelGO.transform.localPosition = useTopHingeDoor
                        ? new Vector3(0f, -1.55f, 0f)
                        : new Vector3(1.35f, -1.05f, 0f);
                    modelGO.transform.localRotation = BangunRuangMetadata.GetDefaultLocalRotation(newShape);
                    modelGO.transform.localScale = BangunRuangMetadata.GetDefaultLocalScale(newShape) * (useTopHingeDoor ? 0.92f : 1.0f);

                    var waveAnim = modelGO.AddComponent<BangunRuangWaveFloat>();
                    waveAnim.LaneIndex = newLane;
                    waveAnim.EnsureAnchor();

                    foreach (var c in modelGO.GetComponentsInChildren<Collider>(true))
                    {
                        if (Application.isPlaying) Destroy(c);
                        else DestroyImmediate(c);
                    }
                }
            }

            SetupVisualAppearance();
            UpdateVisualState();
        }

        private bool _isOpen = false;
        private Quaternion _closedRot;
        private Quaternion _openRot;
        private Material _runtimeArmMat;

        private void Awake()
        {
            if (barrierArm == null)
            {
                barrierArm = transform.Find("Gate_Arm") ?? transform.Find("Arm_Pivot");
            }

            // Pastikan rotasi tertutup dan terbuka mengikuti tipe engsel (top-hinge pintu Gate2 berayun -90° sumbu X kebelakang)
            _closedRot = Quaternion.identity;
            _openRot = useTopHingeDoor
                ? Quaternion.Euler(-Mathf.Abs(openAngle), 0f, 0f)
                : Quaternion.Euler(0f, 0f, openAngle);

            if (barrierArm != null)
            {
                barrierArm.localRotation = _isOpen ? _openRot : _closedRot;
            }

            if (barrierCollider == null && barrierArm != null)
            {
                Transform solidCol = barrierArm.Find("Gate_Solid_Collider");
                if (solidCol != null) barrierCollider = solidCol.GetComponent<Collider>();
                if (barrierCollider == null) barrierCollider = barrierArm.GetComponentInChildren<Collider>();
            }

            if (hazardTrigger == null && barrierArm != null)
            {
                Transform hazTrig = barrierArm.Find("Gate_Hazard_Trigger");
                if (hazTrig != null) hazardTrigger = hazTrig.GetComponent<Collider>();
            }

            if (gatePanel == null && barrierArm != null)
            {
                gatePanel = barrierArm.Find("Gate_Panel") ?? barrierArm.Find("Barrier_Arm_Visual");
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            SetupVisualAppearance();
            UpdateVisualState();
        }

        private void Start()
        {
            if (barrierArm != null)
            {
                barrierArm.localRotation = _isOpen ? _openRot : _closedRot;
            }
            if (barrierCollider != null)
            {
                barrierCollider.enabled = !_isOpen;
            }
            if (hazardTrigger != null)
            {
                hazardTrigger.enabled = !_isOpen;
            }
            UpdateVisualState();
        }

        public void SetupVisualAppearance()
        {
            if (shapeColor == default(Color) || shapeColor == Color.clear || shapeColor == Color.black)
            {
                shapeColor = ShapePressureButton.GetDefaultShapeColor(requiredShape);
            }

            if (barrierArm != null && barrierRenderer == null && !useTopHingeDoor)
            {
                Transform panelTr = barrierArm.Find("Gate_Panel") ?? barrierArm.Find("Barrier_Arm_Visual");
                if (panelTr != null) barrierRenderer = panelTr.GetComponent<Renderer>();
            }

            if (barrierRenderer != null && _runtimeArmMat == null && !useTopHingeDoor)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _runtimeArmMat = new Material(litShader);
                _runtimeArmMat.name = $"Mat_GateArm_{requiredShape}";
                _runtimeArmMat.color = shapeColor;
                if (_runtimeArmMat.HasProperty("_BaseColor")) _runtimeArmMat.SetColor("_BaseColor", shapeColor);
                if (_runtimeArmMat.HasProperty("_Metallic")) _runtimeArmMat.SetFloat("_Metallic", 0.4f);
                if (_runtimeArmMat.HasProperty("_Smoothness")) _runtimeArmMat.SetFloat("_Smoothness", 0.7f);
                barrierRenderer.material = _runtimeArmMat;
            }

            EnsureGateSign();
        }

        private void EnsureGateSign()
        {
            if (gateSignText == null && barrierArm != null)
            {
                Transform signChild = barrierArm.Find("GateSign_TMP");
                if (signChild != null)
                {
                    gateSignText = signChild.GetComponent<TMP_Text>();
                }
            }
        }

        public void SetOpen(bool open)
        {
            if (isStaticLockedGate) open = false;
            if (_isOpen == open) return;
            _isOpen = open;

            if (gateRotateSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(gateRotateSound);
            }

            if (barrierCollider != null)
            {
                barrierCollider.enabled = !_isOpen;
            }
            if (hazardTrigger != null)
            {
                hazardTrigger.enabled = !_isOpen;
            }

            UpdateVisualState();

            Debug.Log($"<color=cyan>[BarrierGate]</color> Gerbang '{requiredShape}' di Jalur {onLane} status: {(open ? "TERBUKA (ROTATE UP)" : "TERTUTUP")}");
        }

        public void UpdateVisualState()
        {
            if (barrierRenderer != null && _runtimeArmMat == null)
            {
                _runtimeArmMat = barrierRenderer.material;
            }

            if (_runtimeArmMat != null)
            {
                Color targetCol = _isOpen ? new Color(0.2f, 1.0f, 0.4f, 1.0f) : shapeColor;
                _runtimeArmMat.color = targetCol;
                if (_runtimeArmMat.HasProperty("_BaseColor")) _runtimeArmMat.SetColor("_BaseColor", targetCol);

                if (_runtimeArmMat.HasProperty("_EmissionColor"))
                {
                    if (_isOpen)
                    {
                        _runtimeArmMat.EnableKeyword("_EMISSION");
                        _runtimeArmMat.SetColor("_EmissionColor", new Color(0.2f, 1.0f, 0.4f, 1.0f) * 1.2f);
                    }
                    else
                    {
                        _runtimeArmMat.DisableKeyword("_EMISSION");
                        _runtimeArmMat.SetColor("_EmissionColor", Color.black);
                    }
                }
            }

            if (gateSignText != null)
            {
                if (isStaticLockedGate)
                {
                    string lockName = useBangunRuang ? BangunRuangMetadata.GetIndonesianName(bangunRuangType) : "JALUR";
                    gateSignText.text = $"<b><color=#ff4444>[ TERKUNCI ]</color></b>\n<size=70%>{lockName} TERTUTUP</size>";
                }
                else
                {
                    string shapeName = useBangunRuang ? BangunRuangMetadata.GetIndonesianName(bangunRuangType) : ShapePressureButton.GetShapeIndonesianName(requiredShape);
                    string symbol = useBangunRuang ? BangunRuangMetadata.GetSymbol(bangunRuangType) : ShapePressureButton.GetShapeSymbol(requiredShape);
                    gateSignText.text = _isOpen
                        ? $"<b><color=#22ff66>[ TERBUKA ]</color></b>\n<size=75%>{symbol} {shapeName}</size>"
                        : $"<b><color=#ff4444>[ TERTUTUP ]</color></b>\n<size=75%>{symbol} {shapeName}</size>";
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            CheckHazardKill(other.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            CheckHazardKill(collision.gameObject);
        }

        /// <summary>
        /// Mengeliminasi pemain jalan kaki yang menyentuh gerbang tertutup tanpa tombol.
        /// </summary>
        private void CheckHazardKill(GameObject obj)
        {
            if (_isOpen || obj == null) return;

            // Kapsul pod memiliki penanganan tabrakan sendiri di CapsulePodVehicle.cs
            if (obj.GetComponent<CapsulePodVehicle>() != null || obj.GetComponentInParent<CapsulePodVehicle>() != null)
            {
                return;
            }

            var playerCtrl = obj.GetComponentInParent<PolyAndOlly.Player.BasePlayerController>();
            if (playerCtrl != null || obj.CompareTag("Player") || obj.name.ToLowerInvariant().Contains("player") || obj.name.ToLowerInvariant().Contains("poly") || obj.name.ToLowerInvariant().Contains("olly"))
            {
                GameObject playerGo = playerCtrl != null ? playerCtrl.gameObject : obj;
                int pNum = (playerCtrl != null && playerCtrl is PolyAndOlly.Player.PolyController) || playerGo.name.ToLowerInvariant().Contains("poly") ? 1 : 2;

                Debug.LogWarning($"<color=red>[BarrierGate]</color> Player '{playerGo.name}' menyentuh penutup gerbang tertutup '{requiredShape}' dan mati/respawn!");

                if (audioSource != null && electricZapSound != null)
                {
                    audioSource.PlayOneShot(electricZapSound);
                }

                if (hazardParticles != null)
                {
                    hazardParticles.transform.position = playerGo.transform.position + Vector3.up * 0.8f;
                    hazardParticles.Play();
                }

                PlayerRespawnSystem.KillAndRespawn(playerGo, pNum);
            }
        }

        private void Update()
        {
            if (barrierArm != null)
            {
                Quaternion targetRot = _isOpen ? _openRot : _closedRot;
                if (Quaternion.Angle(barrierArm.localRotation, targetRot) > 0.05f)
                {
                    barrierArm.localRotation = Quaternion.Slerp(barrierArm.localRotation, targetRot, Time.deltaTime * rotateSpeed);
                }
            }
        }
    }
}
