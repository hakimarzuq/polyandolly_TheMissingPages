using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.Scanner
{
    /// <summary>
    /// Menyimpan status mode scanner pada pemain setelah melewati Tabung Pemindai.
    /// Mengubah warna / material pemain menjadi efek hologram/cyber-blue bercahaya
    /// dan mengaktifkan kemampuan melihat dimensi AR pada lubang-lubang UFO.
    /// </summary>
    public class UfoScannerPlayerState : MonoBehaviour
    {
        [Header("Scanner State")]
        [SerializeField] private bool isScannerActive = false;

        [Header("Visual Effects")]
        [SerializeField] private Color scannerGlowColor = new Color(0.1f, 0.9f, 1.0f, 1.0f);
        [SerializeField] private GameObject scannerAuraParticles;

        private readonly Dictionary<Renderer, Color> _originalColors = new Dictionary<Renderer, Color>();
        private Renderer[] _renderers;

        public bool IsScannerActive => isScannerActive;

        private void Awake()
        {
            CacheOriginalRenderers();
        }

        private void CacheOriginalRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in _renderers)
            {
                if (r != null && r.material != null && r.material.HasProperty("_Color"))
                {
                    if (!_originalColors.ContainsKey(r))
                    {
                        _originalColors[r] = r.material.color;
                    }
                }
            }
        }

        public void ActivateScannerMode()
        {
            isScannerActive = true;

            if (_renderers == null || _renderers.Length == 0)
            {
                CacheOriginalRenderers();
            }

            foreach (var r in _renderers)
            {
                if (r != null && r.material != null && r.material.HasProperty("_Color"))
                {
                    r.material.color = scannerGlowColor;
                }
            }

            if (scannerAuraParticles != null)
            {
                scannerAuraParticles.SetActive(true);
            }

            Debug.Log($"[UfoScanner] Player '{gameObject.name}' sekarang dalam Mode Scanner (X-Ray AR View Aktif)!");
        }

        public void DeactivateScannerMode()
        {
            isScannerActive = false;

            foreach (var kvp in _originalColors)
            {
                if (kvp.Key != null && kvp.Key.material != null && kvp.Key.material.HasProperty("_Color"))
                {
                    kvp.Key.material.color = kvp.Value;
                }
            }

            if (scannerAuraParticles != null)
            {
                scannerAuraParticles.SetActive(false);
            }

            Debug.Log($"[UfoScanner] Player '{gameObject.name}' keluar dari Mode Scanner.");
        }
    }
}
