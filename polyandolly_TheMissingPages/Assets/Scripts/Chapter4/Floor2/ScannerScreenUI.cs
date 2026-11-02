using UnityEngine;
using UnityEngine.UI;
using Chapter4.Scanner;
namespace Chapter4.Floor2
{
    /// <summary>
    /// UI scan di LAYAR (Canvas Screen Space), bukan di world.
    /// Panel hanya muncul saat memindai, dan 3 detik setelah selesai.
    /// Progress bar diisi dari UfoScannerCapsule.ScanProgress.
    /// </summary>
    public class ScannerScreenUI : MonoBehaviour
    {
        public UfoScannerCapsule scanner;
        public GameObject panel;
        public Text statusText;
        public RectTransform progressFill;
        public float progressFillMaxWidth = 360f;
        private bool _wasScanning = false;
        private float _completeUntil = 0f;
        private void Update()
        {
            if (scanner == null || panel == null) return;
            if (scanner.IsScanning)
            {
                panel.SetActive(true);
                if (statusText != null) statusText.text = "MEMINDAI... " + (scanner.ScanProgress * 100f).ToString("F0") + "%";
                if (progressFill != null) progressFill.sizeDelta = new Vector2(scanner.ScanProgress * progressFillMaxWidth, progressFill.sizeDelta.y);
                _wasScanning = true;
                return;
            }
            if (_wasScanning)
            {
                _wasScanning = false;
                _completeUntil = Time.time + 3f;
                panel.SetActive(true);
                if (statusText != null) statusText.text = "SCAN SELESAI! AR VISION AKTIF";
                if (progressFill != null) progressFill.sizeDelta = new Vector2(progressFillMaxWidth, progressFill.sizeDelta.y);
                return;
            }
            if (Time.time < _completeUntil) { panel.SetActive(true); return; }
            panel.SetActive(false);
        }
    }
}
