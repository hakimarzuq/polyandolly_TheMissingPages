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
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            bool togglePressed = (kb != null && (kb.xKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) || (gp != null && gp.buttonWest.wasPressedThisFrame);
            if (_usingPlayer != null)
            {
                if (togglePressed) { ExitPrinter(); return; }
                bool confirmPressed = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (gp != null && gp.buttonSouth.wasPressedThisFrame);
                if (confirmPressed) ActivateSelectedControl();
                if (kb != null)
                {
                    if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) MoveCursorUp();
                    else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) MoveCursorDown();
                    else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) MoveCursorLeft();
                    else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) MoveCursorRight();
                }
                if (gp != null && Time.time - _lastNavTime > 0.25f)
                {
                    Vector2 stick = gp.leftStick.ReadValue();
                    if (stick.magnitude < 0.3f) stick = gp.dpad.ReadValue();
                    if (stick.magnitude > 0.5f)
                    {
                        if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) { if (stick.x > 0) MoveCursorRight(); else MoveCursorLeft(); }
                        else { if (stick.y > 0) MoveCursorUp(); else MoveCursorDown(); }
                        _lastNavTime = Time.time;
                    }
                }
            }
            else if (_isPlayerNear && _activePrinterUser != null)
            {
                if (togglePressed)
                {
                    EnterPrinter();
                    return;
                }

                if (printerUI != null)
                {
                    var pCtrl = _activePrinterUser.GetComponent<BasePlayerController>() ?? _activePrinterUser.GetComponentInParent<BasePlayerController>();
                    bool isGp = pCtrl != null ? (pCtrl.GetEffectiveInputSource() == PolyAndOlly.Lobby.InputSourceType.GamepadDevice) : (gp != null);
                    printerUI.SetApproachPromptVisible(true, isGp);
                }
            }
        }

        private void EnterPrinter()
        {
            if (_activePrinterUser == null) return;
            _usingPlayer = _activePrinterUser;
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
                    bool isGp = pCtrl != null ? (pCtrl.GetEffectiveInputSource() == PolyAndOlly.Lobby.InputSourceType.GamepadDevice) : (Gamepad.current != null);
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
                        bool isGp = pCtrl != null ? (pCtrl.GetEffectiveInputSource() == PolyAndOlly.Lobby.InputSourceType.GamepadDevice) : (Gamepad.current != null);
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
            Vector3 spawnPos = (printBedSpawnPoint != null) ? printBedSpawnPoint.position : transform.position + transform.forward * 2f + Vector3.up * 0.5f;
            Quaternion spawnRot = Quaternion.identity;

            var tileObj = new GameObject($"FabricatedTile_{shape}");
            tileObj.transform.position = spawnPos;
            tileObj.transform.rotation = spawnRot;
            tileObj.tag = "Telekinesable"; // WAJIB agar OllyTelekinesis dapat mendeteksi & mengangkat!

            // Buat 3D mesh sesuai bentuk
            var mf = tileObj.AddComponent<MeshFilter>();
            var mr = tileObj.AddComponent<MeshRenderer>();
            if (tileMaterial != null) mr.material = tileMaterial;
            else mr.material.color = new Color(0.2f, 0.7f, 0.9f);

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

            Debug.Log($"[UfoFloorPrinter] Berhasil mencetak ubin 3D '{shape}' dengan luas {area} m² (Tag: {tileObj.tag})!");
            return tileObj;
        }

        private Mesh GenerateShapeMesh(GeometryShapeType shape)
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
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private void BuildPrism(List<Vector3> verts, List<int> tris, Vector2[] base2D, float thickness)
        {
            int n = base2D.Length;
            float halfH = thickness * 0.5f;

            // Bottom vertices (0..n-1)
            for (int i = 0; i < n; i++) verts.Add(new Vector3(base2D[i].x, -halfH, base2D[i].y));
            // Top vertices (n..2n-1)
            for (int i = 0; i < n; i++) verts.Add(new Vector3(base2D[i].x, halfH, base2D[i].y));

            // Top cap fan
            for (int i = 1; i < n - 1; i++)
            {
                tris.Add(n);
                tris.Add(n + i);
                tris.Add(n + i + 1);
            }

            // Bottom cap fan
            for (int i = 1; i < n - 1; i++)
            {
                tris.Add(0);
                tris.Add(i + 1);
                tris.Add(i);
            }

            // Side quads
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int b0 = i;
                int b1 = next;
                int t0 = i + n;
                int t1 = next + n;

                tris.Add(b0);
                tris.Add(t0);
                tris.Add(b1);

                tris.Add(b1);
                tris.Add(t0);
                tris.Add(t1);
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
