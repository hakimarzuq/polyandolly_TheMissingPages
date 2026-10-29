using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.Scanner
{
    /// <summary>
    /// Tabung Pemindai (Scanner Capsule) di dalam UFO.
    /// Ketika satu pemain masuk ke dalam tabung dan pemain lain menginjak tombol pemindai di luar,
    /// tabung akan memancarkan laser pemindai vertikal dan memberikan status Scanner Mode (AR Hologram Vision)
    /// ke pemain di dalam tabung, mengubah warnanya menjadi biru menyala.
    /// </summary>
    public class UfoScannerCapsule : MonoBehaviour
    {
        [Header("Chamber References")]
        [SerializeField] private Transform scanLaserBeam;
        [SerializeField] private Light capsuleLight;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip scanHumSound;
        [SerializeField] private AudioClip scanCompleteSound;

        [Header("Visual Parameters")]
        [SerializeField] private Color idleLightColor = new Color(0.1f, 0.5f, 0.8f, 0.5f);
        [SerializeField] private Color scanningLightColor = new Color(0.1f, 1.0f, 1.0f, 1.0f);
        [SerializeField] private float scanDuration = 2.0f;

        private readonly HashSet<GameObject> _playersInChamber = new HashSet<GameObject>();
        private bool _isScanning = false;
        private float _scanProgress = 0f;

        public bool IsPlayerInside => _playersInChamber.Count > 0;
        public bool IsScanning => _isScanning;
        public float ScanProgress => _scanProgress;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (scanLaserBeam != null) scanLaserBeam.gameObject.SetActive(false);
            if (capsuleLight != null) capsuleLight.color = idleLightColor;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _playersInChamber.Add(other.gameObject);
                Debug.Log($"[UfoScannerCapsule] Player '{other.name}' masuk ke dalam Tabung Scanner.");
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _playersInChamber.Remove(other.gameObject);
                Debug.Log($"[UfoScannerCapsule] Player '{other.name}' keluar dari Tabung Scanner.");
            }
        }

        public void TriggerScan()
        {
            if (_isScanning) return;

            if (_playersInChamber.Count == 0)
            {
                Debug.LogWarning("[UfoScannerCapsule] Tombol pemindai ditekan, tetapi tidak ada pemain di dekat tabung!");
                StartCoroutine(EmptyChamberFlash());
                return;
            }

            StartCoroutine(PerformScanRoutine());
        }

        private IEnumerator EmptyChamberFlash()
        {
            if (capsuleLight != null)
            {
                Color prevColor = capsuleLight.color;
                capsuleLight.color = Color.red;
                yield return new WaitForSeconds(0.4f);
                capsuleLight.color = prevColor;
            }
        }

        private IEnumerator PerformScanRoutine()
        {
            _isScanning = true;
            Debug.Log("[UfoScannerCapsule] Memulai pemindaian laser X-Ray...");

            if (scanLaserBeam != null) scanLaserBeam.gameObject.SetActive(true);
            if (capsuleLight != null) capsuleLight.color = scanningLightColor;

            if (audioSource != null && scanHumSound != null)
            {
                audioSource.clip = scanHumSound;
                audioSource.loop = true;
                audioSource.Play();
            }

            // Laser naik turun scanning animation
            float elapsed = 0f;
            _scanProgress = 0f;
            Vector3 startLaserPos = scanLaserBeam != null ? scanLaserBeam.localPosition : Vector3.zero;
            while (elapsed < scanDuration)
            {
                elapsed += Time.deltaTime;
                _scanProgress = Mathf.Clamp01(elapsed / scanDuration);
                if (scanLaserBeam != null)
                {
                    float yOffset = Mathf.Sin(elapsed * Mathf.PI * 2f / scanDuration) * 1.5f;
                    scanLaserBeam.localPosition = startLaserPos + Vector3.up * yOffset;
                }
                yield return null;
            }

            if (scanLaserBeam != null)
            {
                scanLaserBeam.localPosition = startLaserPos;
                scanLaserBeam.gameObject.SetActive(false);
            }

            if (audioSource != null)
            {
                audioSource.Stop();
                if (scanCompleteSound != null) audioSource.PlayOneShot(scanCompleteSound);
            }

            if (capsuleLight != null) capsuleLight.color = idleLightColor;

            // Berikan efek ScannerMode ke semua pemain di dalam tabung
            foreach (var p in _playersInChamber)
            {
                if (p != null)
                {
                    var scannerState = p.GetComponent<UfoScannerPlayerState>();
                    if (scannerState == null)
                    {
                        scannerState = p.AddComponent<UfoScannerPlayerState>();
                    }
                    scannerState.ActivateScannerMode();
                }
            }

            _isScanning = false;
            Debug.Log("[UfoScannerCapsule] Pemindaian SELESAI! Player kini memiliki penglihatan AR Geometri!");
        }
    }
}
