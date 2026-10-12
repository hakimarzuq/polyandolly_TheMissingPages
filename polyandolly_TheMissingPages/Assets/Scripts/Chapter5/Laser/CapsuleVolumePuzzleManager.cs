using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter5.Laser
{
    /// <summary>
    /// Manajer Teka-Teki Menghitung Volume Kapsul (Silinder + Bola) di Chapter 5.
    /// Pemain membaca diameter dan panjang dari tekstur/spesifikasi kapsul,
    /// memasukkan volume pada konsol tombol input, lalu membuka penutup laser
    /// di menara surya untuk memancarkan sinar laser ke cermin-cermin geometri.
    /// </summary>
    public class CapsuleVolumePuzzleManager : MonoBehaviour
    {
        [Header("Capsule Dimensions (Display / Calculation)")]
        [Tooltip("Diameter kapsul (meter).")]
        [SerializeField] private float capsuleDiameter = 6f;

        [Tooltip("Panjang bagian silinder di tengah kapsul (meter).")]
        [SerializeField] private float cylinderLength = 10f;

        [Header("Target Math Answers (Acceptable values)")]
        [Tooltip("Volume tepat jika pi = 3.14 (395.64 -> dibulatkan 396 m3).")]
        [SerializeField] private int standardTargetVolume = 396;

        [Tooltip("Daftar nilai volume yang diterima (396, 395, 126 jika pi, 378 jika pi=3).")]
        [SerializeField] private List<int> acceptableVolumes = new List<int> { 396, 395, 126, 378 };

        [Header("Current Input State")]
        [SerializeField] private int currentVolumeInput = 0;
        [SerializeField] private bool isCapsuleOpened = false;

        [Header("Scene References")]
        [Tooltip("Layar teks 3D untuk menampilkan angka input.")]
        [SerializeField] private TextMesh volumeDisplayScreen;

        [Tooltip("Layar teks sub-info untuk status atau pesan error.")]
        [SerializeField] private TextMesh statusDisplayScreen;

        [Tooltip("Bagian cangkang/tutup kapsul yang bergeser terbuka.")]
        [SerializeField] private Transform capsuleOuterShell;

        [Tooltip("Kubah/penutup pelindung laser di atas Menara Surya.")]
        [SerializeField] private Transform laserCoverDome;

        [Tooltip("Menara pemancar laser surya yang akan dinyalakan.")]
        [SerializeField] private SolarLaserEmitter solarLaserEmitter;

        [Tooltip("Kabel neon aliran daya dari kapsul ke menara surya.")]
        [SerializeField] private Renderer energyCableRenderer;

        [Tooltip("Lampu cahaya inti kapsul (menyala saat terbuka).")]
        [SerializeField] private Light capsuleCoreLight;

        [Tooltip("Efek partikel energi saat kapsul terbuka.")]
        [SerializeField] private ParticleSystem capsuleEnergyParticles;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip buttonClickSound;
        [SerializeField] private AudioClip errorBuzzerSound;
        [SerializeField] private AudioClip successChimeSound;
        [SerializeField] private AudioClip hydraulicOpenSound;

        public float CapsuleDiameter => capsuleDiameter;
        public float CylinderLength => cylinderLength;
        public float CapsuleRadius => capsuleDiameter / 2f;
        public int CurrentInput => currentVolumeInput;
        public bool IsCapsuleOpened => isCapsuleOpened;

        public event Action OnCapsuleOpenedEvent;
        public event Action OnLaserCoverOpenedEvent;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            if (capsuleCoreLight != null) capsuleCoreLight.enabled = false;
            if (capsuleEnergyParticles != null) capsuleEnergyParticles.Stop();
            if (energyCableRenderer != null) energyCableRenderer.material.color = Color.gray;

            UpdateDisplay();
        }

        /// <summary>
        /// Menambahkan nilai ke kalkulasi input (misal +100, +10, +1).
        /// </summary>
        public void AddVolume(int amount)
        {
            if (isCapsuleOpened) return;

            currentVolumeInput = Mathf.Clamp(currentVolumeInput + amount, 0, 9999);
            PlaySound(buttonClickSound);
            UpdateDisplay();
        }

        /// <summary>
        /// Mengatur ulang nilai input kembali ke 0.
        /// </summary>
        public void ResetVolume()
        {
            if (isCapsuleOpened) return;

            currentVolumeInput = 0;
            PlaySound(buttonClickSound);
            UpdateDisplay();
        }

        /// <summary>
        /// Tombol konfirmasi / Submit untuk membuka kapsul dengan angka saat ini.
        /// </summary>
        public void TrySubmitOpenCapsule()
        {
            if (isCapsuleOpened) return;

            bool isCorrect = acceptableVolumes.Contains(currentVolumeInput);

            if (isCorrect)
            {
                Debug.Log($"[CapsulePuzzle] VOLUME BENAR: {currentVolumeInput} m³! Membuka kapsul dan penutup laser...");
                StartCoroutine(OpenCapsuleAndLaserRoutine());
            }
            else
            {
                Debug.LogWarning($"[CapsulePuzzle] VOLUME SALAH: {currentVolumeInput} m³. Target: {standardTargetVolume} m³.");
                PlaySound(errorBuzzerSound);
                if (statusDisplayScreen != null)
                {
                    statusDisplayScreen.color = Color.red;
                    statusDisplayScreen.text = $"SALAH ({currentVolumeInput} m³)! RUMUS: V = V_tabung + V_bola";
                }
            }
        }

        private IEnumerator OpenCapsuleAndLaserRoutine()
        {
            isCapsuleOpened = true;

            // Update layar ke status sukses
            if (statusDisplayScreen != null)
            {
                statusDisplayScreen.color = Color.green;
                statusDisplayScreen.text = $"SUKSES! VOLUME COCOK ({currentVolumeInput} m³)";
            }
            if (volumeDisplayScreen != null)
            {
                volumeDisplayScreen.color = Color.green;
            }

            PlaySound(successChimeSound);
            yield return new WaitForSeconds(0.4f);

            // 1. Membuka Cangkang Kapsul
            PlaySound(hydraulicOpenSound);
            if (capsuleCoreLight != null) capsuleCoreLight.enabled = true;
            if (capsuleEnergyParticles != null) capsuleEnergyParticles.Play();

            float elapsed = 0f;
            Vector3 startShellPos = capsuleOuterShell != null ? capsuleOuterShell.localPosition : Vector3.zero;
            Vector3 targetShellPos = startShellPos + new Vector3(0f, 2.5f, 0f);

            while (elapsed < 1.0f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / 1.0f);
                if (capsuleOuterShell != null)
                {
                    capsuleOuterShell.localPosition = Vector3.Lerp(startShellPos, targetShellPos, t);
                }
                yield return null;
            }

            OnCapsuleOpenedEvent?.Invoke();

            // 2. Aliran energi ke kabel neon menara surya
            if (energyCableRenderer != null)
            {
                energyCableRenderer.material.color = new Color(0.2f, 0.9f, 1.0f); // Cyan neon aktif
            }
            yield return new WaitForSeconds(0.5f);

            // 3. Membuka Penutup Laser di Puncak Menara Surya
            PlaySound(hydraulicOpenSound);
            elapsed = 0f;
            Vector3 startCoverPos = laserCoverDome != null ? laserCoverDome.localPosition : Vector3.zero;
            Vector3 targetCoverPos = startCoverPos + new Vector3(0f, 3.0f, 0f);

            while (elapsed < 1.0f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / 1.0f);
                if (laserCoverDome != null)
                {
                    laserCoverDome.localPosition = Vector3.Lerp(startCoverPos, targetCoverPos, t);
                }
                yield return null;
            }

            OnLaserCoverOpenedEvent?.Invoke();
            Debug.Log("[CapsulePuzzle] PENUTUP LASER TERBUKA! Mengaktifkan pancaran laser surya...");

            // 4. Nyalakan pemancar laser ke Cermin 1
            if (solarLaserEmitter != null)
            {
                solarLaserEmitter.ActivateValve();
            }
        }

        private void UpdateDisplay()
        {
            if (volumeDisplayScreen != null)
            {
                volumeDisplayScreen.text = $"VOLUME INPUT: {currentVolumeInput} m³";
            }
            if (statusDisplayScreen != null && !isCapsuleOpened)
            {
                statusDisplayScreen.color = Color.yellow;
                statusDisplayScreen.text = "STATUS: TERKUNCI | HITUNG VOLUME KAPSUL UNTUK BUKA";
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
