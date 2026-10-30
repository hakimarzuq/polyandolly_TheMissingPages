using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;
using Chapter4.Sockets;

namespace Chapter4.Scanner
{
    /// <summary>
    /// Menampilkan dimensi AR hologram di atas lubang lantai UFO.
    /// REVISI Freddie 2026-10-28:
    /// - Hanya pemain yang di-scan di dalam tabung yang bisa memicu AR (lewat ScannerMode-nya).
    ///   Pemain lain tidak bisa memicu AR, meskipun dekat lubang.
    /// - AR hanya terlihat di kamera pemain yang di-scan (per-camera layer).
    ///   Di split-screen, layar pemain lain tidak menampilkan AR ini.
    /// - AR tetap tegak lurus ke lantai (billboard sumbu Y saja) dan muter
    ///   ngikutin posisi pemain yang di-scan, bukan Camera.main (Poly saja).
    /// - AR hanya aktif jika soket merupakan lubang aktif yang sedang terbuka (IsActiveHole).
    /// </summary>
    public class UfoHoleDimensionDisplay : MonoBehaviour
    {
        [Header("Geometric Shape & Formula")]
        [SerializeField] private GeometryShapeType shapeType = GeometryShapeType.Square;
        [SerializeField] private string shapeDisplayName = "PERSEGI (SQUARE)";
        [SerializeField] private string dimensionDetails = "Sisi (s) = 4 m";
        [SerializeField] private string formulaTip = "Rumus Luas = s × s = 16 m²";
        [SerializeField] private float targetArea = 16f;

        [Header("AR Hologram Visuals")]
        [SerializeField] private GameObject hologramVisualRoot;
        [SerializeField] private TextMesh titleTextMesh;
        [SerializeField] private TextMesh detailsTextMesh;
        [SerializeField] private TextMesh formulaTextMesh;
        [SerializeField] private LineRenderer[] measurementLines;

        [Header("Detection Settings")]
        [SerializeField] private float detectionRadius = 10f;

        private const int ArLayer = 9;
        private readonly HashSet<UfoScannerPlayerState> _activeScannersInRange = new HashSet<UfoScannerPlayerState>();
        private bool _isPatched = false;
        private static readonly Dictionary<Camera, int> _origMasks = new Dictionary<Camera, int>();

        public GeometryShapeType ShapeType => shapeType;
        public float TargetArea => targetArea;

        private void Awake()
        {
            UpdateTextContents();
            if (hologramVisualRoot != null) SetLayerRecursive(hologramVisualRoot, ArLayer);
            SetHologramVisible(false);
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }

        private void Update()
        {
            if (_isPatched) return;

            var socket = GetComponent<UfoFloorSocket>();
            if (socket != null && !socket.IsActiveHole)
            {
                if (hologramVisualRoot != null && hologramVisualRoot.activeSelf)
                {
                    SetHologramVisible(false);
                }
                return;
            }

            if (hologramVisualRoot != null && hologramVisualRoot.activeSelf)
            {
                // Ikuti pemain yang di-scan, bukan Camera.main (yang selalu Poly)
                Transform target = null;
                foreach (var s in _activeScannersInRange) { if (s != null) { target = s.transform; break; } }
                Vector3 lookPos;
                if (target != null) lookPos = target.position;
                else if (Camera.main != null) lookPos = Camera.main.transform.position;
                else return;
                Vector3 dir = lookPos - hologramVisualRoot.transform.position; dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f) hologramVisualRoot.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isPatched) return;
            var socket = GetComponent<UfoFloorSocket>();
            if (socket != null && !socket.IsActiveHole) return;

            var scanner = other.GetComponent<UfoScannerPlayerState>();
            if (scanner != null && scanner.IsScannerActive)
            {
                _activeScannersInRange.Add(scanner);
                SetHologramVisible(true);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (_isPatched) return;
            var socket = GetComponent<UfoFloorSocket>();
            if (socket != null && !socket.IsActiveHole)
            {
                if (hologramVisualRoot != null && hologramVisualRoot.activeSelf)
                {
                    SetHologramVisible(false);
                }
                return;
            }

            var scanner = other.GetComponent<UfoScannerPlayerState>();
            if (scanner != null && scanner.IsScannerActive)
            {
                if (!_activeScannersInRange.Contains(scanner))
                {
                    _activeScannersInRange.Add(scanner);
                    SetHologramVisible(true);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var scanner = other.GetComponent<UfoScannerPlayerState>();
            if (scanner != null)
            {
                _activeScannersInRange.Remove(scanner);
                if (_activeScannersInRange.Count == 0) SetHologramVisible(false);
            }
        }

        public void SetHologramVisible(bool visible)
        {
            if (hologramVisualRoot == null) return;
            bool wasActive = hologramVisualRoot.activeSelf;
            if (visible == wasActive) return;
            hologramVisualRoot.SetActive(visible);
            ApplyCameraMasks();
        }

        private static void ApplyCameraMasks()
        {
            var viewers = new HashSet<string>();
            var all = Object.FindObjectsByType<UfoHoleDimensionDisplay>(FindObjectsInactive.Include);
            foreach (var d in all)
            {
                if (d.hologramVisualRoot != null && d.hologramVisualRoot.activeSelf)
                {
                    foreach (var s in d._activeScannersInRange) if (s != null) viewers.Add(s.gameObject.name);
                }
            }
            var polyCam = GameObject.Find("Poly Camera") != null ? GameObject.Find("Poly Camera").GetComponent<Camera>() : null;
            var ollyCam = GameObject.Find("Olly Camera") != null ? GameObject.Find("Olly Camera").GetComponent<Camera>() : null;
            if (polyCam != null && !_origMasks.ContainsKey(polyCam)) _origMasks[polyCam] = polyCam.cullingMask;
            if (ollyCam != null && !_origMasks.ContainsKey(ollyCam)) _origMasks[ollyCam] = ollyCam.cullingMask;
            if (viewers.Count == 0)
            {
                if (polyCam != null && _origMasks.ContainsKey(polyCam)) polyCam.cullingMask = _origMasks[polyCam];
                if (ollyCam != null && _origMasks.ContainsKey(ollyCam)) ollyCam.cullingMask = _origMasks[ollyCam];
                return;
            }
            bool polySees = false, ollySees = false;
            foreach (var n in viewers) { if (n.Contains("Poly")) polySees = true; if (n.Contains("Olly")) ollySees = true; }
            if (polyCam != null) polyCam.cullingMask = polySees ? (_origMasks[polyCam] | (1 << ArLayer)) : (_origMasks[polyCam] & ~(1 << ArLayer));
            if (ollyCam != null) ollyCam.cullingMask = ollySees ? (_origMasks[ollyCam] | (1 << ArLayer)) : (_origMasks[ollyCam] & ~(1 << ArLayer));
        }

        public void SetHolePatched()
        {
            _isPatched = true;
            SetHologramVisible(false);
        }

        public void ResetHole()
        {
            _isPatched = false;
            _activeScannersInRange.Clear();
            SetHologramVisible(false);
        }

        public void ConfigureHole(GeometryShapeType type, string name, string dims, string formula, float area)
        {
            shapeType = type; shapeDisplayName = name; dimensionDetails = dims; formulaTip = formula; targetArea = area; UpdateTextContents();
        }

        private void UpdateTextContents()
        {
            if (titleTextMesh != null) titleTextMesh.text = $"[AR SCAN] {shapeDisplayName}";
            if (detailsTextMesh != null) detailsTextMesh.text = $"Dimensi: {dimensionDetails}";
            if (formulaTextMesh != null) formulaTextMesh.text = formulaTip;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}
