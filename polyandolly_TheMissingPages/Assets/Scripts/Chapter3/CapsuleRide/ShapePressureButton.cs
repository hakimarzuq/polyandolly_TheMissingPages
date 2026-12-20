using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using Chapter1.Common;
using Chapter2.CapsuleRide;
using PolyAndOlly.Player;

namespace Chapter3.CapsuleRide
{
    /// <summary>
    /// Tombol Ground Slam bentuk geometri 3D (8 Tombol: 4 di Start Station & 4 di End Station).
    /// Mengontrol pembukaan gerbang rintangan palang berputar yang bersesuaian.
    /// Sesuai instruksi:
    /// - Memerlukan Ground Slam (LOMPAT + SLAM), tidak aktif jika hanya diinjak biasa.
    /// - Sistem Push & Hold di dalam Box Trigger:
    ///   1. Saat player melakukan Ground Slam di atas tombol, tombol amblas ke bawah (tertekan) dan gerbang TERBUKA.
    ///   2. Selama player tetap berdiri / belum keluar dari box trigger tombol ini, tombol tetap tertekan dan gerbang TERBUKA TERUS.
    ///   3. Begitu player keluar / pergi dari box tombol ini (OnTriggerExit / keluar dari batas box), tombol langsung kembali naik ke atas dan gerbang LANGSUNG TERTUTUP (Close).
    ///   4. Tombol dapat di-slam kembali kapan saja saat player kembali ke atas tombol.
    /// - Dilengkapi UI sederhana di atas tombol yang menerangkan gerbang bentuk apa yang dibuka dan statusnya.
    /// </summary>
    public enum ButtonActivationMode
    {
        StepOrWalk,       // Aktif saat diinjak / disentuh biasa
        SlamOrDashOnly    // Memerlukan Ground Slam (Lompat + Slam) atau Dash/Sprint
    }

    [SelectionBase]
    [DisallowMultipleComponent]
    public class ShapePressureButton : MonoBehaviour
    {
        [Header("Shape Config")]
        [Tooltip("Tipe bentuk geometri yang dikontrol oleh tombol ini.")]
        [SerializeField] private GeometryShapeType shapeType = GeometryShapeType.Square;

        [Header("Bangun Ruang 3D (Chapter 2)")]
        [SerializeField] private bool useBangunRuang = false;
        [SerializeField] private BangunRuangType bangunRuangType = BangunRuangType.Kubus;

        [Header("Activation Mode")]
        [Tooltip("Mode aktivasi tombol: StepOrWalk (diinjak biasa) atau SlamOrDashOnly (harus slam/dash).")]
        [SerializeField] private ButtonActivationMode activationMode = ButtonActivationMode.StepOrWalk;

        [Tooltip("Gerbang palang berputar yang terhubung dengan tombol ini.")]
        [SerializeField] private RotatingBarrierGate linkedGate;

        [Tooltip("Gerbang tambahan yang terhubung dengan tombol ini (misal saat rel diperpanjang).")]
        [SerializeField] private List<RotatingBarrierGate> additionalLinkedGates = new List<RotatingBarrierGate>();

        [Header("Visual & Press Feedback")]
        [Tooltip("Transform bagian atas tombol yang bergerak turun saat di-slam.")]
        [SerializeField] private Transform buttonCap;

        [Tooltip("Kedalaman gerak turun tombol saat di-slam (meter). Default: 0.12 m.")]
        [SerializeField] private float pressDepth = 0.12f;

        [Tooltip("Kecepatan interpolasi gerak turun/naik tombol.")]
        [SerializeField] private float pressSpeed = 12f;

        [Tooltip("Batas jarak horizontal (XZ) dari pusat tombol sebelum dianggap keluar dari box tombol (meter).")]
        [SerializeField] private float boxHoldRadiusXZ = 1.05f;

        [Tooltip("Izinkan aktivasi dengan diinjak biasa (berjalan). Default true.")]
        [SerializeField] private bool allowStepActivation = true;

        [Header("Appearance & Colors")]
        [SerializeField] private Renderer buttonRenderer;
        [SerializeField] private Color idleShapeColor = new Color(0.05f, 0.55f, 1.0f, 1.0f);
        [SerializeField] private Color activeEmissionColor = new Color(0.15f, 1.0f, 0.4f, 1.0f);

        [Header("World Badge UI (Sederhana & Informatif)")]
        [Tooltip("Apakah menampilkan petunjuk teks sederhana di atas tombol.")]
        [SerializeField] private bool showWorldUI = true;

        [Tooltip("Offset posisi badge TextMeshPro di atas tombol.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.45f, 0f);

        [Tooltip("Komponen TextMeshPro (World).")]
        [SerializeField] private TMP_Text shapeLabelText;

        [Tooltip("Ukuran font default untuk label TextMeshPro 3D.")]
        [SerializeField] private float labelFontSize = 1.5f;

        [Tooltip("Warna teks saat gerbang sedang tertutup.")]
        [SerializeField] private Color idleLabelColor = new Color(1.0f, 0.95f, 0.8f, 1.0f);

        [Tooltip("Warna teks saat gerbang sedang terbuka.")]
        [SerializeField] private Color pressedLabelColor = new Color(0.2f, 1.0f, 0.4f, 1.0f);

        [Header("Audio & Effects")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip buttonClickSound;
        [SerializeField] private ParticleSystem slamParticles;

        [Header("Events")]
        public UnityEvent<bool> OnPressedStateChanged = new UnityEvent<bool>();

        public GeometryShapeType ShapeType => shapeType;
        public bool UseBangunRuang => useBangunRuang;
        public BangunRuangType BangunRuang => bangunRuangType;
        public BangunRuangType BangunRuangType => bangunRuangType;
        public TMP_Text ShapeLabelText => shapeLabelText;
        public bool IsPressed => _isPressed;
        public RotatingBarrierGate LinkedGate => linkedGate;
        public List<RotatingBarrierGate> AdditionalLinkedGates => additionalLinkedGates;
        public Transform ButtonCap => buttonCap;

        public void AddLinkedGate(RotatingBarrierGate gate)
        {
            if (gate != null && !additionalLinkedGates.Contains(gate) && gate != linkedGate)
            {
                additionalLinkedGates.Add(gate);
            }
        }

        public void ConfigureLinkedGates(RotatingBarrierGate primaryGate, IEnumerable<RotatingBarrierGate> otherGates = null)
        {
            linkedGate = primaryGate;
            additionalLinkedGates.Clear();
            if (otherGates != null)
            {
                foreach (var g in otherGates)
                {
                    if (g != null && g != primaryGate && !additionalLinkedGates.Contains(g))
                    {
                        additionalLinkedGates.Add(g);
                    }
                }
            }
        }

        public void SetBangunRuang(BangunRuangType type)
        {
            useBangunRuang = true;
            bangunRuangType = type;
            showWorldUI = false;
            slamParticles = null;
            if (shapeLabelText != null && (shapeLabelText.gameObject.name.Contains("Tile_Label") || shapeLabelText.gameObject.name == "Icon"))
            {
                shapeLabelText = null;
            }
            RefreshFloorTileLabel();
            if (showWorldUI) RefreshShapeLabel();
        }

        public void RefreshFloorTileLabel()
        {
            Transform tileLabelT = transform.Find("PlateCap/Icon")
                ?? transform.Find("Icon")
                ?? transform.Find("Button_Tile_Floor/Tile_Label_TMP");
            if (tileLabelT == null) return;
            TMP_Text tileTmp = tileLabelT.GetComponent<TMP_Text>();
            if (tileTmp == null) return;

            string rawName = useBangunRuang
                ? BangunRuangMetadata.GetIndonesianName(bangunRuangType)
                : GetShapeIndonesianName(shapeType);
            string formatted = FormatFloorLabel(rawName);
            bool isPlateIcon = tileLabelT.name == "Icon";
            tileTmp.enableAutoSizing = true;
            tileTmp.fontSizeMin = isPlateIcon ? 0.50f : 2.0f;
            tileTmp.fontSizeMax = isPlateIcon ? 2.45f : 5.5f;
            tileTmp.alignment = TextAlignmentOptions.Center;
            tileTmp.text = $"<b>{formatted}</b>";
        }

        private static string FormatFloorLabel(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return rawName;
            if (rawName.Length > 10 && rawName.Contains(" "))
            {
                int firstSpace = rawName.IndexOf(' ');
                return rawName.Substring(0, firstSpace) + "\n" + rawName.Substring(firstSpace + 1);
            }
            return rawName;
        }

        public bool ShowWorldUI
        {
            get => showWorldUI;
            set
            {
                showWorldUI = value;
                if (shapeLabelText != null) shapeLabelText.gameObject.SetActive(showWorldUI);
            }
        }
        public bool AllowStepActivation
        {
            get => allowStepActivation;
            set => allowStepActivation = value;
        }
        public ButtonActivationMode ActivationMode
        {
            get => activationMode;
            set => activationMode = value;
        }

        private Vector3 _unpressedLocalPos;
        private Vector3 _pressedLocalPos;
        private bool _isCapDown = false;
        private bool _isPressed = false;
        private float _lastSlamTime = -10f;
        private Material _runtimeCapMaterial;

        // Melacak player yang sedang berada di dalam box trigger tombol ini
        private readonly HashSet<GameObject> _playersInBox = new HashSet<GameObject>();
        private GameObject _activePressingPlayer = null;

        private void Awake()
        {
            CleanupLegacyTextMesh();
            EnsureTriggerBoxSize();

            if (buttonCap == null)
            {
                Transform cap = transform.Find("PlateCap") ?? transform.Find("ButtonCap") ?? transform.Find("Cap") ?? transform.Find("Visual");
                buttonCap = cap != null ? cap : transform;
            }

            if (buttonCap != null)
            {
                _unpressedLocalPos = buttonCap.localPosition;
                _pressedLocalPos = _unpressedLocalPos - Vector3.up * pressDepth;
            }

            if (buttonRenderer == null && buttonCap != null)
            {
                buttonRenderer = buttonCap.GetComponent<Renderer>();
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (useBangunRuang)
            {
                slamParticles = null;
                showWorldUI = false;
            }

            SetupVisualAppearance();

            EnsureShapeLabelTMP();
            if (shapeLabelText != null)
            {
                shapeLabelText.gameObject.SetActive(showWorldUI);
                if (showWorldUI) RefreshShapeLabel();
            }
        }

        private void EnsureTriggerBoxSize()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null && bc.isTrigger)
            {
                // Pas di atas permukaan PlateCap (tidak terlalu tinggi/lebar agar tidak menyala sebelum terinjak!)
                bc.center = new Vector3(0f, 0.22f, 0f);
                bc.size = new Vector3(1.75f, 0.36f, 1.75f);
            }
        }

        private void Start()
        {
            if (buttonCap != null)
            {
                buttonCap.localPosition = _unpressedLocalPos;
            }
            _isPressed = false;
            _isCapDown = false;
            if (showWorldUI) RefreshShapeLabel();
            UpdateVisuals();
        }

        private void Update()
        {
            // 1. Jika tombol sedang tertekan oleh player, cek apakah player sudah keluar / pergi dari box tombol
            if (_isPressed && _activePressingPlayer != null)
            {
                if (!IsPlayerStillInsideBox(_activePressingPlayer))
                {
                    _playersInBox.Remove(_activePressingPlayer);
                    if (!HasAnyValidPlayerInsideBox())
                    {
                        ReleaseButton();
                    }
                }
            }

            // 2. Smooth cap animation: turun saat di-slam & ditahan di dalam box, langsung naik kembali saat player keluar box
            if (buttonCap != null)
            {
                Vector3 targetPos = _isCapDown ? _pressedLocalPos : _unpressedLocalPos;
                if (Vector3.Distance(buttonCap.localPosition, targetPos) > 0.0005f)
                {
                    buttonCap.localPosition = Vector3.MoveTowards(buttonCap.localPosition, targetPos, pressSpeed * Time.deltaTime);
                }
            }
        }

        private bool IsPlayerStillInsideBox(GameObject playerObj)
        {
            if (playerObj == null || !playerObj.activeInHierarchy) return false;

            Transform anchor = buttonCap != null ? buttonCap : transform;
            Vector3 btnPos = anchor.position;
            Vector3 pPos = playerObj.transform.position;
            float dx = Mathf.Abs(pPos.x - btnPos.x);
            float dz = Mathf.Abs(pPos.z - btnPos.z);
            float dy = pPos.y - btnPos.y;

            return dx <= boxHoldRadiusXZ && dz <= boxHoldRadiusXZ && dy >= -0.60f && dy <= 0.45f;
        }

        private bool HasAnyValidPlayerInsideBox()
        {
            _playersInBox.RemoveWhere(p => p == null || !IsPlayerStillInsideBox(p));
            if (_playersInBox.Count > 0)
            {
                foreach (var p in _playersInBox)
                {
                    _activePressingPlayer = p;
                    return true;
                }
            }
            return false;
        }

        private void LateUpdate()
        {
            // Billboard effect: label menghadap kamera aktif pemain
            if (showWorldUI && shapeLabelText != null && shapeLabelText.gameObject.activeInHierarchy)
            {
                if (shapeLabelText.gameObject.name.Contains("Tile_Label"))
                {
                    shapeLabelText = null;
                    return;
                }
                Camera cam = GetActiveCamera();
                if (cam != null)
                {
                    shapeLabelText.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private Camera GetActiveCamera()
        {
            PolyController poly = Object.FindAnyObjectByType<PolyController>();
            if (poly != null)
            {
                Camera activeCam = poly.GetActiveCamera();
                if (activeCam != null && activeCam.isActiveAndEnabled) return activeCam;
            }

            OllyController olly = Object.FindAnyObjectByType<OllyController>();
            if (olly != null)
            {
                Camera activeCam = olly.GetActiveCamera();
                if (activeCam != null && activeCam.isActiveAndEnabled) return activeCam;
            }

            GameObject polyCamObj = GameObject.Find("Poly Camera");
            if (polyCamObj != null)
            {
                Camera c = polyCamObj.GetComponent<Camera>();
                if (c != null && c.isActiveAndEnabled) return c;
            }

            return Camera.main;
        }

        private void CleanupLegacyTextMesh()
        {
            var legacyTexts = GetComponentsInChildren<TextMesh>(true);
            for (int i = legacyTexts.Length - 1; i >= 0; i--)
            {
                if (legacyTexts[i] != null)
                {
                    DestroyImmediate(legacyTexts[i].gameObject);
                }
            }
        }

        private void EnsureShapeLabelTMP()
        {
            if (useBangunRuang)
            {
                showWorldUI = false;
                if (shapeLabelText != null && shapeLabelText.gameObject.name.Contains("Tile_Label"))
                {
                    shapeLabelText = null;
                }
                return;
            }

            if (shapeLabelText != null && shapeLabelText.gameObject.name.Contains("Tile_Label"))
            {
                shapeLabelText = null;
            }

            if (shapeLabelText == null)
            {
                Transform labelChild = transform.Find("ShapeLabel_TMP");
                if (labelChild != null && !labelChild.name.Contains("Tile_Label"))
                {
                    shapeLabelText = labelChild.GetComponent<TMP_Text>();
                }
            }

            if (shapeLabelText == null)
            {
                Transform labelChild = transform.Find("ShapeLabel_TMP");
                if (labelChild == null) labelChild = transform.Find("Label");

                GameObject labelGo;
                if (labelChild != null)
                {
                    labelGo = labelChild.gameObject;
                }
                else
                {
                    labelGo = new GameObject("ShapeLabel_TMP");
                    labelGo.transform.SetParent(transform, false);
                    labelGo.transform.localPosition = promptOffset;
                }

                TextMeshPro tmp = labelGo.GetComponent<TextMeshPro>();
                if (tmp == null)
                {
                    tmp = labelGo.AddComponent<TextMeshPro>();
                }
                tmp.fontSize = labelFontSize;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                shapeLabelText = tmp;
            }
        }

        public void SetupVisualAppearance()
        {
            if (idleShapeColor == default(Color) || idleShapeColor == Color.clear || idleShapeColor == Color.black)
            {
                idleShapeColor = useBangunRuang
                    ? BangunRuangMetadata.GetTemplateColor(bangunRuangType)
                    : GetDefaultShapeColor(shapeType);
            }

            if (buttonRenderer != null)
            {
                if (_runtimeCapMaterial == null)
                {
                    Material baseMat = buttonRenderer.sharedMaterial;
                    if (baseMat != null)
                    {
                        _runtimeCapMaterial = new Material(baseMat);
                    }
                    else
                    {
                        Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                        _runtimeCapMaterial = new Material(litShader);
                    }
                    _runtimeCapMaterial.name = useBangunRuang
                        ? $"Mat_ShapeCap_{bangunRuangType}"
                        : $"Mat_ShapeCap_{shapeType}";
                    buttonRenderer.material = _runtimeCapMaterial;
                }

                UpdateVisuals();
            }
        }

        private bool IsAnyLinkedGateOpen()
        {
            if (linkedGate != null && linkedGate.IsOpen) return true;
            if (additionalLinkedGates != null)
            {
                for (int i = 0; i < additionalLinkedGates.Count; i++)
                {
                    if (additionalLinkedGates[i] != null && additionalLinkedGates[i].IsOpen) return true;
                }
            }
            return false;
        }

        private void UpdateVisuals()
        {
            if (_runtimeCapMaterial == null && buttonRenderer != null)
            {
                _runtimeCapMaterial = buttonRenderer.material;
            }

            if (_runtimeCapMaterial != null)
            {
                bool isGateOpen = _isPressed || IsAnyLinkedGateOpen();
                Color targetColor = isGateOpen ? activeEmissionColor : idleShapeColor;
                _runtimeCapMaterial.color = targetColor;

                if (_runtimeCapMaterial.HasProperty("_BaseColor"))
                {
                    _runtimeCapMaterial.SetColor("_BaseColor", targetColor);
                }

                if (_runtimeCapMaterial.HasProperty("_EmissionColor"))
                {
                    if (isGateOpen)
                    {
                        _runtimeCapMaterial.EnableKeyword("_EMISSION");
                        _runtimeCapMaterial.SetColor("_EmissionColor", activeEmissionColor * 1.5f);
                    }
                    else
                    {
                        _runtimeCapMaterial.DisableKeyword("_EMISSION");
                        _runtimeCapMaterial.SetColor("_EmissionColor", Color.black);
                    }
                }
            }
        }

        /// <summary>
        /// Menampilkan UI sederhana dan informatif: menerangkan gerbang bentuk apa yang dibuka serta statusnya.
        /// </summary>
        public void RefreshShapeLabel()
        {
            RefreshFloorTileLabel();

            if (shapeLabelText != null && shapeLabelText.gameObject.name.Contains("Tile_Label"))
            {
                shapeLabelText = null;
                return;
            }

            if (useBangunRuang || !showWorldUI) return;

            if (shapeLabelText != null)
            {
                shapeLabelText.fontSize = labelFontSize;
                string shapeNameId = useBangunRuang ? BangunRuangMetadata.GetIndonesianName(bangunRuangType) : GetShapeIndonesianName(shapeType);
                string shapeSymbol = useBangunRuang ? BangunRuangMetadata.GetSymbol(bangunRuangType) : GetShapeSymbol(shapeType);
                bool isGateOpen = _isPressed || IsAnyLinkedGateOpen();

                if (isGateOpen)
                {
                    shapeLabelText.text = $"<b>{shapeSymbol} Buka: {shapeNameId}</b>\n<size=80%><color=#22ff66>[ GERBANG TERBUKA ]</color></size>\n<size=65%><color=#aaaaaa>(Keluar Box = Tutup)</color></size>";
                    shapeLabelText.color = pressedLabelColor;
                }
                else
                {
                    shapeLabelText.text = $"<b>{shapeSymbol} Buka: {shapeNameId}</b>\n<size=80%><color=#ffdd44>[ LOMPAT & SLAM ]</color></size>\n<size=65%><color=#ff8888>(Gerbang Tertutup)</color></size>";
                    shapeLabelText.color = idleLabelColor;
                }
            }
        }

        public void SetLinkedGate(RotatingBarrierGate gate)
        {
            linkedGate = gate;
            UpdateVisuals();
            if (showWorldUI) RefreshShapeLabel();
        }

        /// <summary>
        /// Dipanggil saat pemain melakukan Ground Slam (PlayerSlam.cs) membentur tombol bentuk ini.
        /// Sistem Push & Hold:
        /// - Tombol tertekan ke bawah (_isCapDown = true) dan gerbang TERBUKA selama player masih berada di dalam box tombol.
        /// - Saat player keluar dari box tombol (OnTriggerExit / keluar dari area box), ReleaseButton() otomatis terpanggil dan gerbang LANGSUNG TERTUTUP.
        /// </summary>
        public void OnSlammed()
        {
            // Debounce singkat mencegah pemicuan ganda dalam frame yang sama
            if (_isPressed && Time.time - _lastSlamTime < 0.2f) return;
            _lastSlamTime = Time.time;

            // Cari player terdekat yang melakukan slam di atas tombol ini
            GameObject slammingPlayer = FindNearestPlayerInBox();
            if (slammingPlayer != null)
            {
                _activePressingPlayer = slammingPlayer;
                _playersInBox.Add(slammingPlayer);
            }

            if (buttonClickSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(buttonClickSound);
            }

            if (slamParticles != null)
            {
                slamParticles.Play();
            }

            // Tekan tombol ke bawah dan buka gerbang terus selama player masih di dalam box
            _isPressed = true;
            _isCapDown = true;

            if (linkedGate != null)
            {
                linkedGate.SetOpen(true);
            }
            if (additionalLinkedGates != null)
            {
                for (int i = 0; i < additionalLinkedGates.Count; i++)
                {
                    if (additionalLinkedGates[i] != null) additionalLinkedGates[i].SetOpen(true);
                }
            }

            UpdateVisuals();
            if (showWorldUI) RefreshShapeLabel();
            OnPressedStateChanged?.Invoke(true);

            Debug.Log($"<color=green>[ShapePressureButton]</color> Tombol '{shapeType}' DI-SLAM! Gerbang TERBUKA TERUS selama player di dalam box tombol.");
        }

        /// <summary>
        /// Dipanggil otomatis begitu player keluar / pergi dari box tombol ini.
        /// Tombol langsung kembali naik ke atas dan gerbang langsung TERTUTUP (Close).
        /// </summary>
        public void ReleaseButton()
        {
            if (!_isPressed && !_isCapDown) return;

            _isPressed = false;
            _isCapDown = false;
            _activePressingPlayer = null;
            _playersInBox.Clear();

            if (buttonClickSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(buttonClickSound);
            }

            if (linkedGate != null)
            {
                linkedGate.SetOpen(false);
            }
            if (additionalLinkedGates != null)
            {
                for (int i = 0; i < additionalLinkedGates.Count; i++)
                {
                    if (additionalLinkedGates[i] != null) additionalLinkedGates[i].SetOpen(false);
                }
            }

            UpdateVisuals();
            if (showWorldUI) RefreshShapeLabel();
            OnPressedStateChanged?.Invoke(false);

            Debug.Log($"<color=yellow>[ShapePressureButton]</color> Player keluar dari box tombol '{shapeType}'! Tombol kembali naik & Gerbang LANGSUNG TERTUTUP.");
        }

        /// <summary>
        /// Kompatibilitas untuk pemanggilan eksternal / programmatic test
        /// </summary>
        public void SetPressed(bool pressed)
        {
            if (pressed)
            {
                OnSlammed();
            }
            else
            {
                ReleaseButton();
            }
        }

        private GameObject FindNearestPlayerInBox()
        {
            foreach (var p in _playersInBox)
            {
                if (p != null && IsPlayerStillInsideBox(p)) return p;
            }

            BasePlayerController[] controllers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            GameObject best = null;
            float bestDist = float.MaxValue;
            foreach (var c in controllers)
            {
                if (c == null) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d <= 2.5f && d < bestDist)
                {
                    bestDist = d;
                    best = c.gameObject;
                }
            }
            return best;
        }

        private static GameObject ResolvePlayerRoot(GameObject obj)
        {
            if (obj == null) return null;
            BasePlayerController ctrl = obj.GetComponentInParent<BasePlayerController>();
            if (ctrl != null) return ctrl.gameObject;
            PlayerSlam slam = obj.GetComponentInParent<PlayerSlam>();
            if (slam != null) return slam.gameObject;
            CharacterController cc = obj.GetComponentInParent<CharacterController>();
            if (cc != null) return cc.gameObject;
            return obj;
        }

        private static bool IsPlayerObject(GameObject obj)
        {
            if (obj == null) return false;
            if (obj.GetComponentInParent<BasePlayerController>() != null) return true;
            if (obj.GetComponentInParent<PlayerSlam>() != null) return true;
            return obj.CompareTag("Player") || obj.name.ToLowerInvariant().Contains("player") || obj.name.ToLowerInvariant().Contains("poly") || obj.name.ToLowerInvariant().Contains("olly");
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || !IsPlayerObject(other.gameObject)) return;

            GameObject playerRoot = ResolvePlayerRoot(other.gameObject);
            if (playerRoot != null)
            {
                _playersInBox.Add(playerRoot);
            }

            CheckPressInteraction(other.gameObject);
        }

        private void OnTriggerStay(Collider other)
        {
            if (other == null || !IsPlayerObject(other.gameObject)) return;

            GameObject playerRoot = ResolvePlayerRoot(other.gameObject);
            if (playerRoot != null)
            {
                _playersInBox.Add(playerRoot);
            }

            if (!_isPressed)
            {
                CheckPressInteraction(other.gameObject);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null || !IsPlayerObject(other.gameObject)) return;

            GameObject playerRoot = ResolvePlayerRoot(other.gameObject);
            if (playerRoot != null)
            {
                _playersInBox.Remove(playerRoot);
            }

            // Begitu player keluar dari box trigger tombol, langsung tutup gerbang dan kembalikan tombol ke atas!
            if (_isPressed && _playersInBox.Count == 0)
            {
                ReleaseButton();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || !IsPlayerObject(collision.gameObject)) return;

            GameObject playerRoot = ResolvePlayerRoot(collision.gameObject);
            if (playerRoot != null)
            {
                _playersInBox.Add(playerRoot);
            }

            CheckPressInteraction(collision.gameObject);
        }

        private void OnCollisionExit(Collision collision)
        {
            if (collision == null || !IsPlayerObject(collision.gameObject)) return;

            GameObject playerRoot = ResolvePlayerRoot(collision.gameObject);
            if (playerRoot != null && !IsPlayerStillInsideBox(playerRoot))
            {
                _playersInBox.Remove(playerRoot);
                if (_isPressed && _playersInBox.Count == 0)
                {
                    ReleaseButton();
                }
            }
        }

        private void CheckPressInteraction(GameObject obj)
        {
            if (obj == null || !IsPlayerObject(obj)) return;

            GameObject playerRoot = ResolvePlayerRoot(obj);
            if (playerRoot != null && !IsPlayerStillInsideBox(playerRoot))
            {
                // Player masih di udara / belum menapak tepat di atas PlateCap -> jangan nyalakan dulu!
                _playersInBox.Remove(playerRoot);
                return;
            }

            // 1. Cek apakah pemain sedang melakukan Ground Slam (PlayerSlam.cs)
            PlayerSlam slam = obj.GetComponent<PlayerSlam>() ?? obj.GetComponentInParent<PlayerSlam>();
            if (slam != null && (slam.IsDescending || slam.IsSlamming))
            {
                OnSlammed();
                return;
            }

            CharacterController cc = obj.GetComponent<CharacterController>() ?? obj.GetComponentInParent<CharacterController>();
            if (cc != null && cc.velocity.y < -3.0f)
            {
                OnSlammed();
                return;
            }

            // 2. Cek apakah pemain sedang melakukan Sprint / Dash
            BasePlayerController bpc = obj.GetComponent<BasePlayerController>() ?? obj.GetComponentInParent<BasePlayerController>();
            if (bpc != null && (bpc.IsSprinting || bpc.IsSprintHeld))
            {
                OnSlammed();
                return;
            }

            // 3. Injak biasa jika mode StepOrWalk atau allowStepActivation aktif
            if (activationMode == ButtonActivationMode.StepOrWalk || allowStepActivation)
            {
                OnSlammed();
            }
        }

        public static Color GetDefaultShapeColor(GeometryShapeType shape)
        {
            switch (shape)
            {
                case GeometryShapeType.Square: return new Color(0.05f, 0.55f, 1.0f, 1.0f); // Blue
                case GeometryShapeType.Kite: return new Color(0.1f, 0.85f, 0.45f, 1.0f); // Emerald
                case GeometryShapeType.Triangle: return new Color(0.0f, 0.85f, 0.95f, 1.0f); // Cyan
                case GeometryShapeType.Circle: return new Color(1.0f, 0.72f, 0.05f, 1.0f); // Gold
                case GeometryShapeType.Parallelogram: return new Color(0.85f, 0.25f, 0.95f, 1.0f); // Magenta
                case GeometryShapeType.Trapezoid: return new Color(0.55f, 0.35f, 0.95f, 1.0f); // Purple
                case GeometryShapeType.Rhombus: return new Color(0.65f, 0.30f, 0.95f, 1.0f); // Violet
                case GeometryShapeType.Pentagon: return new Color(0.98f, 0.45f, 0.10f, 1.0f); // Orange
                default: return new Color(0.05f, 0.55f, 1.0f, 1.0f);
            }
        }

        public static string GetShapeIndonesianName(GeometryShapeType shape)
        {
            switch (shape)
            {
                case GeometryShapeType.Square: return "PERSEGI";
                case GeometryShapeType.Kite: return "LAYANG-LAYANG";
                case GeometryShapeType.Triangle: return "SEGITIGA";
                case GeometryShapeType.Circle: return "LINGKARAN";
                case GeometryShapeType.Parallelogram: return "JAJAR GENJANG";
                case GeometryShapeType.Trapezoid: return "TRAPESIUM";
                case GeometryShapeType.Rhombus: return "BELAH KETUPAT";
                case GeometryShapeType.Pentagon: return "SEGI LIMA";
                default: return "GEOMETRI";
            }
        }

        public static string GetShapeSymbol(GeometryShapeType shape)
        {
            switch (shape)
            {
                case GeometryShapeType.Square: return "[#] ";
                case GeometryShapeType.Kite: return "[<>] ";
                case GeometryShapeType.Triangle: return "[^] ";
                case GeometryShapeType.Circle: return "[O] ";
                case GeometryShapeType.Parallelogram: return "[//] ";
                case GeometryShapeType.Trapezoid: return "[_] ";
                case GeometryShapeType.Rhombus: return "[*] ";
                case GeometryShapeType.Pentagon: return "[5] ";
                default: return "";
            }
        }
    }
}
