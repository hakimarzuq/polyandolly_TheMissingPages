using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;

namespace Chapter4.Scanner
{
    /// <summary>
    /// Menampilkan dimensi AR hologram (Panjang, Lebar, Sisi, Alas, Tinggi, Jari-jari)
    /// di atas lubang lantai UFO ketika pemain yang memiliki mode Scanner aktif mendekat.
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
        [SerializeField] private float detectionRadius = 4.5f;

        private readonly HashSet<UfoScannerPlayerState> _activeScannersInRange = new HashSet<UfoScannerPlayerState>();
        private bool _isPatched = false;

        public GeometryShapeType ShapeType => shapeType;
        public float TargetArea => targetArea;

        private void Awake()
        {
            UpdateTextContents();
            SetHologramVisible(false);
        }

        private void Update()
        {
            if (_isPatched) return;

            // Billboard hologram agar selalu menghadap ke kamera aktif
            if (hologramVisualRoot != null && hologramVisualRoot.activeSelf)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    hologramVisualRoot.transform.LookAt(hologramVisualRoot.transform.position + cam.transform.rotation * Vector3.forward, cam.transform.rotation * Vector3.up);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isPatched) return;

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
                if (_activeScannersInRange.Count == 0)
                {
                    SetHologramVisible(false);
                }
            }
        }

        public void SetHologramVisible(bool visible)
        {
            if (hologramVisualRoot != null)
            {
                hologramVisualRoot.SetActive(visible);
            }
        }

        public void SetHolePatched()
        {
            _isPatched = true;
            SetHologramVisible(false);
        }

        public void ConfigureHole(GeometryShapeType type, string name, string dims, string formula, float area)
        {
            shapeType = type;
            shapeDisplayName = name;
            dimensionDetails = dims;
            formulaTip = formula;
            targetArea = area;
            UpdateTextContents();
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
