using System.Collections;
using System.Collections.Generic;
using UnityEngine;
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

        public GeometryShapeType CurrentShape => _availableShapes[_selectedShapeIndex];
        public float CurrentEnteredArea => _currentEnteredArea;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            UpdateDisplay();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _isPlayerNear = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _isPlayerNear = false;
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
                if (printLaserHead != null)
                {
                    float x = Mathf.Sin(elapsed * 12f) * 0.8f;
                    float z = Mathf.Cos(elapsed * 8f) * 0.8f;
                    printLaserHead.localPosition = laserStart + new Vector3(x, 0f, z);
                }
                yield return null;
            }

            if (printLaserHead != null) printLaserHead.localPosition = laserStart;

            // Spawn 3D Geometric Tile
            SpawnTile(shape, area);

            if (audioSource != null && printSuccessSound != null)
            {
                audioSource.PlayOneShot(printSuccessSound);
            }

            if (screenStatusText != null) screenStatusText.text = "STATUS: BERHASIL DICETAK!";
            if (consoleStatusLight != null) consoleStatusLight.color = Color.green;

            yield return new WaitForSeconds(1.5f);
            _isPrinting = false;
            UpdateDisplay();
        }

        private IEnumerator PrintErrorRoutine()
        {
            _isPrinting = true;
            if (screenStatusText != null) screenStatusText.text = "STATUS: ERROR! LUAS SALAH";
            if (consoleStatusLight != null) consoleStatusLight.color = Color.red;

            if (audioSource != null && printErrorSound != null)
            {
                audioSource.PlayOneShot(printErrorSound);
            }

            yield return new WaitForSeconds(1.8f);
            _isPrinting = false;
            UpdateDisplay();
        }

        private void SpawnTile(GeometryShapeType shape, float area)
        {
            Vector3 spawnPos = (printBedSpawnPoint != null) ? printBedSpawnPoint.position : transform.position + transform.forward * 2f + Vector3.up * 0.5f;
            Quaternion spawnRot = Quaternion.identity;

            var tileObj = new GameObject($"FabricatedTile_{shape}");
            tileObj.transform.position = spawnPos;
            tileObj.transform.rotation = spawnRot;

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

            Debug.Log($"[UfoFloorPrinter] Berhasil mencetak ubin 3D '{shape}' dengan luas {area} m²!");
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
        }

        private void OnGUI()
        {
            if (!_isPlayerNear || !isConsoleActive) return;

            // GUI panel interaktif di layar saat player berada di dekat mesin printer
            float w = 340;
            float h = 260;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - h - 30;

            GUI.Box(new Rect(x, y, w, h), "=== MESIN PENCETAK LANTAI UFO 3D ===");

            // Baris Bentuk
            GUI.Label(new Rect(x + 20, y + 35, 120, 30), "Pilih Bentuk:");
            if (GUI.Button(new Rect(x + 140, y + 35, 35, 30), "<")) PreviousShape();
            GUI.Label(new Rect(x + 180, y + 35, 110, 30), CurrentShape.ToString(), GUI.skin.box);
            if (GUI.Button(new Rect(x + 295, y + 35, 35, 30), ">")) NextShape();

            // Baris Luas
            GUI.Label(new Rect(x + 20, y + 75, 120, 30), "Masukkan Luas:");
            if (GUI.Button(new Rect(x + 140, y + 75, 35, 30), "-5")) AdjustArea(-5f);
            if (GUI.Button(new Rect(x + 180, y + 75, 30, 30), "-1")) AdjustArea(-1f);
            GUI.Label(new Rect(x + 215, y + 75, 45, 30), $"{_currentEnteredArea:F0} m²", GUI.skin.box);
            if (GUI.Button(new Rect(x + 265, y + 75, 30, 30), "+1")) AdjustArea(1f);
            if (GUI.Button(new Rect(x + 300, y + 75, 35, 30), "+5")) AdjustArea(5f);

            // Tombol Cetak
            GUI.color = _isPrinting ? Color.gray : Color.green;
            if (GUI.Button(new Rect(x + 30, y + 125, w - 60, 45), _isPrinting ? "MENCETAK..." : ">> CETAK LANTAI 3D <<"))
            {
                TryPrintTile();
            }
            GUI.color = Color.white;

            // Status message
            string status = _isPrinting ? "Mesin sedang memproses polimer lantai..." : "Dekati lubang lantai dengan Mode Scanner untuk cek luas!";
            GUI.Label(new Rect(x + 20, y + 185, w - 40, 60), status);
        }
    }
}
