using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.InputSystem;

using PolyAndOlly.Player;

using Chapter1.Common;

using Chapter4.Tiles;



namespace Chapter4.Printer

{

    /// <summary>

    /// Mesin Pencetak Lantai 3D (Floor Fabricator Console) di dalam UFO.

    /// Memungkinkan pemain memilih bentuk geometri dan memasukkan nilai luas.

    /// Jika luas benar, mesin mencetak ubin lantai 3D yang dapat diangkat via Telekinesis.

    /// Jika luas salah, mesin menolak dan membunyikan alarm buzzer.

    /// </summary>

    public class UfoFloorPrinterMachine : MonoBehaviour

    {

        [Header("Printer Console State")]

        [SerializeField] private bool isConsoleActive = true;

        [SerializeField] private Transform printBedSpawnPoint;

        [SerializeField] private Transform printLaserHead;



        [Header("Modern UI & Conveyor Integration")]

        [SerializeField] private UfoPrinterUI printerUI;

        [SerializeField] private PrinterConveyorBelt conveyorBelt;



        [Header("Digital Screen Displays")]

        [SerializeField] private TextMesh screenShapeText;

        [SerializeField] private TextMesh screenAreaText;

        [SerializeField] private TextMesh screenStatusText;

        [SerializeField] private Light consoleStatusLight;



        [Header("Audio & SFX")]

        [SerializeField] private AudioSource audioSource;

        [SerializeField] private AudioClip printLaserSound;

        [SerializeField] private AudioClip printSuccessSound;

        [SerializeField] private AudioClip printErrorSound;



        [Header("Materials & Colors")]

        [SerializeField] private Material tileMaterial;



        // Current UI selections

        private readonly GeometryShapeType[] _availableShapes = new GeometryShapeType[]

        {

            GeometryShapeType.Square,

            GeometryShapeType.Triangle,

            GeometryShapeType.Circle,

            GeometryShapeType.Parallelogram,

            GeometryShapeType.Trapezoid

        };



        private readonly Dictionary<GeometryShapeType, float> _correctAreas = new Dictionary<GeometryShapeType, float>()

        {

            { GeometryShapeType.Square, 16f },

            { GeometryShapeType.Triangle, 15f },

            { GeometryShapeType.Circle, 28f },

            { GeometryShapeType.Parallelogram, 20f },

            { GeometryShapeType.Trapezoid, 15f }

        };



        private int _selectedShapeIndex = 0;

        private float _currentEnteredArea = 10f;

        private bool _isPrinting = false;
        private GameObject _activePrintedTile = null;

        private bool _isPlayerNear = false;

        private readonly System.Collections.Generic.HashSet<GameObject> _playersNear = new System.Collections.Generic.HashSet<GameObject>();

        private GameObject _activePrinterUser;

        public static GameObject ActivePrinterUser { get; private set; }

        private GameObject _usingPlayer;

        private BasePlayerController _frozenController;

        private Rigidbody _frozenRb;

        private bool _frozenWasKinematic;

        private int _selectedControl = 0;

        private float _lastNavTime = 0f;



        public GeometryShapeType CurrentShape => _availableShapes[_selectedShapeIndex];

        public float CurrentEnteredArea => _currentEnteredArea;



        private void Awake()

        {

            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            if (printerUI == null) printerUI = GetComponentInChildren<UfoPrinterUI>(true) ?? FindAnyObjectByType<UfoPrinterUI>();

            if (conveyorBelt == null) conveyorBelt = GetComponentInChildren<PrinterConveyorBelt>(true) ?? FindAnyObjectByType<PrinterConveyorBelt>();

            UpdateDisplay();

        }



        private void Update()

        {

            if (_usingPlayer != null)

            {

                var userCtrl = _usingPlayer.GetComponent<BasePlayerController>() ?? _usingPlayer.GetComponentInParent<BasePlayerController>();

                var src = userCtrl != null ? userCtrl.GetEffectiveInputSource() : PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1;

                var pad = userCtrl != null ? userCtrl.GetEffectiveGamepad() : Gamepad.current;

                var kb = Keyboard.current;



                // 1. Check Exit / Toggle (Locked strictly to using player's device)

                bool exitPressed = false;

                switch (src)

                {

                    case PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1:

                        exitPressed = (kb != null && (kb.xKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame));

                        break;

                    case PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2:

                        exitPressed = (kb != null && (kb.fKey.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame));

                        break;

                    case PolyAndOlly.Lobby.InputSourceType.GamepadDevice:

                        exitPressed = (pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame));

                        break;

                }

                if (exitPressed)

                {

                    ExitPrinter();

                    return;

                }



                // 2. Check Confirm / Activate Selected Control

                bool confirmPressed = false;

                switch (src)

                {

                    case PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1:

                        confirmPressed = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame));

                        break;

                    case PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2:

                        confirmPressed = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.rightCtrlKey.wasPressedThisFrame));

                        break;

                    case PolyAndOlly.Lobby.InputSourceType.GamepadDevice:

                        confirmPressed = (pad != null && pad.buttonSouth.wasPressedThisFrame);

                        break;

                }

                if (confirmPressed)

                {

                    ActivateSelectedControl();

                }



                // 3. Check Navigation (Up, Down, Left, Right)

                bool navUp = false;

                bool navDown = false;

                bool navLeft = false;

                bool navRight = false;



                switch (src)

                {

                    case PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1:

                        if (kb != null)

                        {

                            navUp = kb.wKey.wasPressedThisFrame;

                            navDown = kb.sKey.wasPressedThisFrame;

                            navLeft = kb.aKey.wasPressedThisFrame;

                            navRight = kb.dKey.wasPressedThisFrame;

                        }

                        break;

                    case PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2:

                        if (kb != null)

                        {

                            navUp = kb.upArrowKey.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame;

                            navDown = kb.downArrowKey.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;

                            navLeft = kb.leftArrowKey.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame;

                            navRight = kb.rightArrowKey.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame;

                        }

                        break;

                    case PolyAndOlly.Lobby.InputSourceType.GamepadDevice:

                        if (pad != null && Time.time - _lastNavTime > 0.22f)

                        {

                            Vector2 stick = pad.leftStick.ReadValue();

                            if (stick.magnitude < 0.3f) stick = pad.dpad.ReadValue();

                            if (stick.magnitude > 0.5f)

                            {

                                if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y))

                                {

                                    if (stick.x > 0) navRight = true; else navLeft = true;

                                }

                                else

                                {

                                    if (stick.y > 0) navUp = true; else navDown = true;

                                }

                                _lastNavTime = Time.time;

                            }

                        }

                        break;

                }



                if (navUp) MoveCursorUp();

                else if (navDown) MoveCursorDown();

                else if (navLeft) MoveCursorLeft();

                else if (navRight) MoveCursorRight();

            }

            else if (_isPlayerNear)

            {

                // Check if any nearby player presses Interact to enter

                GameObject enteringPlayer = null;

                var kb = Keyboard.current;



                foreach (var p in _playersNear)

                {

                    if (p == null) continue;

                    var ctrl = p.GetComponent<BasePlayerController>() ?? p.GetComponentInParent<BasePlayerController>();

                    if (ctrl == null) continue;

                    var src = ctrl.GetEffectiveInputSource();

                    var pad = ctrl.GetEffectiveGamepad();



                    bool interactPressed = PolyAndOlly.Lobby.PlayerActionMapping.IsInteractPressed(src, pad);

                    if (!PolyAndOlly.Lobby.PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI() &&
                        src == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1 && kb != null && kb.xKey.wasPressedThisFrame)

                    {

                        interactPressed = true;

                    }



                    if (interactPressed)

                    {

                        enteringPlayer = p;

                        break;

                    }

                }



                if (enteringPlayer != null)

                {

                    EnterPrinter(enteringPlayer);

                    return;

                }



                if (printerUI != null)

                {

                    GameObject primaryNear = _activePrinterUser;

                    if (primaryNear == null)

                    {

                        foreach (var p in _playersNear) { primaryNear = p; break; }

                    }

                    if (primaryNear != null)

                    {

                        var pCtrl = primaryNear.GetComponent<BasePlayerController>() ?? primaryNear.GetComponentInParent<BasePlayerController>();

                        bool isGp = pCtrl != null && (pCtrl.GetEffectiveInputSource() == PolyAndOlly.Lobby.InputSourceType.GamepadDevice);

                        printerUI.SetApproachPromptVisible(true, isGp);

                    }

                }

            }

        }



        private void EnterPrinter(GameObject player = null)

        {

            if (player == null) player = _activePrinterUser;

            if (player == null) return;

            _usingPlayer = player;

            ActivePrinterUser = _usingPlayer;

            _selectedControl = 0;

            var rb = _usingPlayer.GetComponent<Rigidbody>();

            if (rb != null) { _frozenRb = rb; _frozenWasKinematic = rb.isKinematic; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }

            var ctrl = _usingPlayer.GetComponent<BasePlayerController>();

            if (ctrl != null) { _frozenController = ctrl; ctrl.enabled = false; }



            if (printerUI != null)

            {

                printerUI.OpenConsole(_usingPlayer);

                printerUI.RefreshDisplay(CurrentShape, _currentEnteredArea, _selectedControl, _isPrinting);

            }

        }



        private void ExitPrinter()

        {

            if (_frozenController != null) { _frozenController.enabled = true; _frozenController = null; }

            if (_frozenRb != null) { _frozenRb.isKinematic = _frozenWasKinematic; _frozenRb.linearVelocity = Vector3.zero; _frozenRb = null; }

            _usingPlayer = null;

            ActivePrinterUser = null;



            if (printerUI != null)

            {

                printerUI.CloseConsole();

                printerUI.SetApproachPromptVisible(_isPlayerNear);

            }

        }



        private int CursorRow(int idx) { if (idx <= 1) return 0; if (idx <= 5) return 1; return 2; }

        private int RowStart(int row) { return row == 0 ? 0 : (row == 1 ? 2 : 6); }

        private int RowLen(int row) { return row == 0 ? 2 : (row == 1 ? 4 : 1); }

        private void MoveCursorUp() { int row = CursorRow(_selectedControl); if (row > 0) { int col = _selectedControl - RowStart(row); int nr = row - 1; _selectedControl = RowStart(nr) + Mathf.Min(col, RowLen(nr) - 1); UpdateDisplay(); } }

        private void MoveCursorDown() { int row = CursorRow(_selectedControl); if (row < 2) { int col = _selectedControl - RowStart(row); int nr = row + 1; _selectedControl = RowStart(nr) + Mathf.Min(col, RowLen(nr) - 1); UpdateDisplay(); } }

        private void MoveCursorLeft() { int row = CursorRow(_selectedControl); if (_selectedControl > RowStart(row)) { _selectedControl--; UpdateDisplay(); } }

        private void MoveCursorRight() { int row = CursorRow(_selectedControl); if (_selectedControl < RowStart(row) + RowLen(row) - 1) { _selectedControl++; UpdateDisplay(); } }

        private void ActivateSelectedControl()

        {

            switch (_selectedControl)

            {

                case 0: PreviousShape(); break;

                case 1: NextShape(); break;

                case 2: AdjustArea(-5f); break;

                case 3: AdjustArea(-1f); break;

                case 4: AdjustArea(1f); break;

                case 5: AdjustArea(5f); break;

                case 6: TryPrintTile(); break;

            }

        }



        private void OnTriggerEnter(Collider other)

        {

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))

            {

                GameObject playerObj = other.transform.root.gameObject;

                _playersNear.Add(playerObj);

                if (_activePrinterUser == null) _activePrinterUser = playerObj;

                _isPlayerNear = true;

                if (printerUI != null && _usingPlayer == null)

                {

                    var pCtrl = _activePrinterUser != null ? (_activePrinterUser.GetComponent<BasePlayerController>() ?? _activePrinterUser.GetComponentInParent<BasePlayerController>()) : null;

                    bool isGp = pCtrl != null ? (pCtrl.GetEffectiveInputSource() == PolyAndOlly.Lobby.InputSourceType.GamepadDevice) : PolyAndOlly.UI.ActiveInputDeviceTracker.IsGamepadActive();

                    printerUI.SetApproachPromptVisible(true, isGp);

                }

            }

        }



        private void OnTriggerExit(Collider other)

        {

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))

            {

                GameObject playerObj = other.transform.root.gameObject;

                _playersNear.Remove(playerObj);

                if (_usingPlayer == playerObj) ExitPrinter();

                if (_activePrinterUser == playerObj)

                {

                    _activePrinterUser = null;

                    foreach (var p in _playersNear) { _activePrinterUser = p; break; }

                }

                _isPlayerNear = _playersNear.Count > 0;

                if (printerUI != null)

                {

                    if (_isPlayerNear)

                    {

                        var pCtrl = _activePrinterUser != null ? (_activePrinterUser.GetComponent<BasePlayerController>() ?? _activePrinterUser.GetComponentInParent<BasePlayerController>()) : null;

                        bool isGp = pCtrl != null ? (pCtrl.GetEffectiveInputSource() == PolyAndOlly.Lobby.InputSourceType.GamepadDevice) : PolyAndOlly.UI.ActiveInputDeviceTracker.IsGamepadActive();

                        printerUI.SetApproachPromptVisible(true, isGp);

                    }

                    else

                    {

                        printerUI.SetApproachPromptVisible(false);

                    }

                }

            }

        }



        public void NextShape()

        {

            if (_isPrinting) return;

            _selectedShapeIndex = (_selectedShapeIndex + 1) % _availableShapes.Length;

            UpdateDisplay();

        }



        public void PreviousShape()

        {

            if (_isPrinting) return;

            _selectedShapeIndex = (_selectedShapeIndex - 1 + _availableShapes.Length) % _availableShapes.Length;

            UpdateDisplay();

        }



        public void AdjustArea(float delta)

        {

            if (_isPrinting) return;

            _currentEnteredArea = Mathf.Clamp(_currentEnteredArea + delta, 1f, 99f);

            UpdateDisplay();

        }



        public void SetAreaDirect(float area)

        {

            if (_isPrinting) return;

            _currentEnteredArea = Mathf.Clamp(area, 1f, 99f);

            UpdateDisplay();

        }



        public void TryPrintTile()

        {

            if (_isPrinting) return;



            var shape = CurrentShape;

            float expected = _correctAreas.ContainsKey(shape) ? _correctAreas[shape] : -1f;



            // Validasi: toleransi +- 0.5 untuk pembulatan lingkaran

            bool isCorrect = Mathf.Abs(_currentEnteredArea - expected) <= 0.5f;



            if (isCorrect)

            {

                StartCoroutine(PrintProcessRoutine(shape, _currentEnteredArea));

            }

            else

            {

                StartCoroutine(PrintErrorRoutine());

            }

        }



        private IEnumerator PrintProcessRoutine(GeometryShapeType shape, float area)

        {

            _isPrinting = true;

            if (screenStatusText != null) screenStatusText.text = "STATUS: MENCETAK...";

            if (consoleStatusLight != null) consoleStatusLight.color = Color.cyan;

            if (printerUI != null) printerUI.RefreshDisplay(shape, area, _selectedControl, true, "<color=#FFCC00>MENCETAK POLIMER 3D...</color>");



            if (audioSource != null && printLaserSound != null)

            {

                audioSource.PlayOneShot(printLaserSound);

            }



            // Laser printing animation

            float elapsed = 0f;

            float duration = 2.0f;

            Vector3 laserStart = printLaserHead != null ? printLaserHead.localPosition : Vector3.zero;



            while (elapsed < duration)

            {

                elapsed += Time.deltaTime;

                float progress = Mathf.Clamp01(elapsed / duration);

                if (printerUI != null) printerUI.SetLaserProgress(progress);



                if (printLaserHead != null)

                {

                    float x = Mathf.Sin(elapsed * 12f) * 0.8f;

                    float z = Mathf.Cos(elapsed * 8f) * 0.8f;

                    printLaserHead.localPosition = laserStart + new Vector3(x, 0f, z);

                }

                yield return null;

            }



            if (printLaserHead != null) printLaserHead.localPosition = laserStart;

            if (printerUI != null) printerUI.SetLaserProgress(1f);



            // Spawn 3D Geometric Tile

            GameObject tileObj = SpawnTile(shape, area);



            if (audioSource != null && printSuccessSound != null)

            {

                audioSource.PlayOneShot(printSuccessSound);

            }



            if (screenStatusText != null) screenStatusText.text = "STATUS: MENGIRIM KE CONVEYOR...";

            if (consoleStatusLight != null) consoleStatusLight.color = Color.green;

            if (printerUI != null) printerUI.ShowDeliveryFeedback(true);



            // Jika conveyor belt tersedia, bawa ubin bergerak maju menyusuri conveyor

            if (conveyorBelt != null)

            {

                bool deliveryDone = false;

                conveyorBelt.DeliverPrintedShape(tileObj, () =>

                {

                    deliveryDone = true;

                    if (printerUI != null) printerUI.ShowDeliveryFeedback(false);

                    if (screenStatusText != null) screenStatusText.text = "STATUS: SIAP DIAMBIL (OLLY)";

                });



                float waitTimeout = 0f;

                while (!deliveryDone && waitTimeout < 4f)

                {

                    waitTimeout += Time.deltaTime;

                    yield return null;

                }

            }

            else

            {

                if (printerUI != null) printerUI.ShowDeliveryFeedback(false);

                yield return new WaitForSeconds(1.0f);

            }



            _isPrinting = false;

            UpdateDisplay();

        }



        private IEnumerator PrintErrorRoutine()

        {

            _isPrinting = true;

            if (screenStatusText != null) screenStatusText.text = "STATUS: ERROR! LUAS SALAH";

            if (consoleStatusLight != null) consoleStatusLight.color = Color.red;

            if (printerUI != null) printerUI.ShowErrorFeedback();



            if (audioSource != null && printErrorSound != null)

            {

                audioSource.PlayOneShot(printErrorSound);

            }



            yield return new WaitForSeconds(1.8f);

            _isPrinting = false;

            UpdateDisplay();

        }



        public GameObject SpawnTile(GeometryShapeType shape, float area)

        {
            // Bersihkan ubin cetakan sebelumnya jika masih tercecer di conveyor / belum dipasang ke soket
            if (_activePrintedTile != null)
            {
                var prevComp = _activePrintedTile.GetComponent<UfoFloorTile>();
                if (prevComp != null && !prevComp.IsSnapped && !prevComp.IsHeldByTelekinesis)
                {
                    Destroy(_activePrintedTile);
                }
            }


            Vector3 spawnPos = (printBedSpawnPoint != null) ? printBedSpawnPoint.position : transform.position + transform.forward * 2f + Vector3.up * 0.5f;

            Quaternion spawnRot = Quaternion.identity;



            var tileObj = new GameObject($"FabricatedTile_{shape}");

            tileObj.transform.position = spawnPos;

            tileObj.transform.rotation = spawnRot;

            tileObj.tag = "Telekinesable"; // WAJIB agar OllyTelekinesis dapat mendeteksi & mengangkat!



            // Buat 3D mesh sesuai bentuk

            var mf = tileObj.AddComponent<MeshFilter>();

            var mr = tileObj.AddComponent<MeshRenderer>();



            Material matToUse = tileMaterial;

            if (matToUse == null)

            {

#if UNITY_EDITOR

                matToUse = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter4/Mat_CH4_Scanner_Cyan.mat");

#endif

            }



            if (matToUse != null)

            {

                mr.sharedMaterial = matToUse;

            }

            else

            {

                var fallbackMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

                fallbackMat.color = new Color(0.1f, 0.85f, 1f, 1f);

                if (fallbackMat.HasProperty("_EmissionColor"))

                {

                    fallbackMat.EnableKeyword("_EMISSION");

                    fallbackMat.SetColor("_EmissionColor", new Color(0.1f, 0.85f, 1f) * 1.5f);

                }

                mr.material = fallbackMat;

            }



            Mesh mesh = GenerateShapeMesh(shape);

            mf.sharedMesh = mesh;



            var mc = tileObj.AddComponent<MeshCollider>();

            mc.sharedMesh = mesh;

            mc.convex = true;



            var rb = tileObj.AddComponent<Rigidbody>();

            rb.mass = 5f;

            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;



            var tileComp = tileObj.AddComponent<UfoFloorTile>();

            tileComp.Initialize(shape, area);



                        // Preferensi UI bersih: Tidak menampilkan teks mengambang [RB] di atas ubin.
            _activePrintedTile = tileObj;

            Debug.Log($"[UfoFloorPrinter] Berhasil mencetak ubin 3D '{shape}' dengan luas {area} m² (Tag: {tileObj.tag})!");
            return tileObj;

        }



        public Mesh GenerateShapeMesh(GeometryShapeType shape)

        {

            Mesh m = new Mesh();

            m.name = $"Mesh_{shape}";



            float height = 0.35f;

            List<Vector3> verts = new List<Vector3>();

            List<int> tris = new List<int>();



            switch (shape)

            {

                case GeometryShapeType.Square:

                    // 4x4 Square (Scale to 2x2 local visual for comfortable pickup)

                    float s = 1.2f;

                    BuildPrism(verts, tris, new Vector2[] {

                        new Vector2(-s, -s), new Vector2(s, -s), new Vector2(s, s), new Vector2(-s, s)

                    }, height);

                    break;



                case GeometryShapeType.Triangle:

                    // Triangle (Alas 6, Tinggi 5 scaled)

                    BuildPrism(verts, tris, new Vector2[] {

                        new Vector2(-1.5f, -1.0f), new Vector2(1.5f, -1.0f), new Vector2(0f, 1.5f)

                    }, height);

                    break;



                case GeometryShapeType.Circle:

                    // Circle Disk (Radius scaled)

                    int segments = 24;

                    Vector2[] circlePoints = new Vector2[segments];

                    for (int i = 0; i < segments; i++)

                    {

                        float angle = i * Mathf.PI * 2f / segments;

                        circlePoints[i] = new Vector2(Mathf.Cos(angle) * 1.3f, Mathf.Sin(angle) * 1.3f);

                    }

                    BuildPrism(verts, tris, circlePoints, height);

                    break;



                case GeometryShapeType.Parallelogram:

                    // Parallelogram

                    BuildPrism(verts, tris, new Vector2[] {

                        new Vector2(-1.4f, -0.9f), new Vector2(1.0f, -0.9f), new Vector2(1.4f, 0.9f), new Vector2(-1.0f, 0.9f)

                    }, height);

                    break;



                case GeometryShapeType.Trapezoid:

                    // Trapezoid (Alas bawah lebar, atas pendek)

                    BuildPrism(verts, tris, new Vector2[] {

                        new Vector2(-1.5f, -0.9f), new Vector2(1.5f, -0.9f), new Vector2(0.9f, 0.9f), new Vector2(-0.9f, 0.9f)

                    }, height);

                    break;



                default:

                    BuildPrism(verts, tris, new Vector2[] {

                        new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f)

                    }, height);

                    break;

            }



            m.SetVertices(verts);

            m.SetTriangles(tris, 0);



            // Planar UV Coordinates

            int n = verts.Count / 2;

            Vector2[] uvs = new Vector2[verts.Count];

            for (int i = 0; i < n; i++)

            {

                uvs[i] = new Vector2((verts[i].x / 3f) + 0.5f, (verts[i].z / 3f) + 0.5f);

                uvs[i + n] = new Vector2((verts[i + n].x / 3f) + 0.5f, (verts[i + n].z / 3f) + 0.5f);

            }

            m.SetUVs(0, uvs);



            m.RecalculateNormals();

            m.RecalculateBounds();

            m.RecalculateTangents();

            return m;

        }



        public void BuildPrism(List<Vector3> verts, List<int> tris, Vector2[] base2D, float thickness)

        {

            int n = base2D.Length;

            float halfH = thickness * 0.5f;



            // Bottom vertices (0..n-1)

            for (int i = 0; i < n; i++) verts.Add(new Vector3(base2D[i].x, -halfH, base2D[i].y));

            // Top vertices (n..2n-1)

            for (int i = 0; i < n; i++) verts.Add(new Vector3(base2D[i].x, halfH, base2D[i].y));



            // Top cap fan (Clockwise when looking down at +Y -> Normal points UP +Y)

            for (int i = 1; i < n - 1; i++)

            {

                tris.Add(n);

                tris.Add(n + i + 1);

                tris.Add(n + i);

            }



            // Bottom cap fan (Clockwise when looking up at -Y -> Normal points DOWN -Y)

            for (int i = 1; i < n - 1; i++)

            {

                tris.Add(0);

                tris.Add(i);

                tris.Add(i + 1);

            }



            // Side quads (Clockwise when looking from outside -> Normals point OUTWARD)

            for (int i = 0; i < n; i++)

            {

                int next = (i + 1) % n;

                int b0 = i;

                int b1 = next;

                int t0 = i + n;

                int t1 = next + n;



                tris.Add(b0);

                tris.Add(b1);

                tris.Add(t0);



                tris.Add(b1);

                tris.Add(t1);

                tris.Add(t0);

            }

        }



        private void UpdateDisplay()

        {

            if (screenShapeText != null) screenShapeText.text = $"BENTUK: {CurrentShape}";

            if (screenAreaText != null) screenAreaText.text = $"LUAS: {_currentEnteredArea:F0} m²";

            if (screenStatusText != null && !_isPrinting) screenStatusText.text = "STATUS: SIAP CETAK";

            if (consoleStatusLight != null && !_isPrinting) consoleStatusLight.color = Color.yellow;



            if (printerUI != null)

            {

                printerUI.RefreshDisplay(CurrentShape, _currentEnteredArea, _selectedControl, _isPrinting);

            }

        }

    }

}

