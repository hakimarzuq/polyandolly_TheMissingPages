using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.Hazard
{
    /// <summary>
    /// Reaktor Laser Tengah Berputar (Central Spinning Laser Core) di dalam UFO.
    /// Memutar susunan laser maut horizontal.
    /// Jumlah laser bertambah seiring lubang lantai yang berhasil ditambal:
    /// - 0 lubang: 2 Laser (180 deg) @ 20 deg/s
    /// - 1 lubang: 3 Laser (120 deg) @ 25 deg/s
    /// - 2 lubang: 4 Laser (90 deg)  @ 30 deg/s
    /// - 3 lubang: 5 Laser (72 deg)  @ 35 deg/s
    /// - 4 lubang: 6 Laser (60 deg)  @ 40 deg/s
    /// - 5 lubang: Semua lubang tertambal -> Laser mati aman (Shutdown).
    /// </summary>
    public class UfoLaserHazardCore : MonoBehaviour
    {
        [Header("Laser Hub & Emitters")]
        [SerializeField] private Transform laserHubPivot;
        [SerializeField] private List<UfoLaserBeam> laserBeams = new List<UfoLaserBeam>();

        [Header("Rotation Speeds per Tier")]
        [SerializeField] private float[] tierRotationSpeeds = new float[] { 20f, 25f, 30f, 35f, 40f, 0f };

        [Header("Geometric Siren Hazard Lights")]
        [SerializeField] private List<Light> geometricSirenLights = new List<Light>();
        [SerializeField] private float sirenFlashSpeed = 3.0f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip laserHumSound;
        [SerializeField] private AudioClip levelUpSound;
        [SerializeField] private AudioClip shutdownSound;

        private float _currentSpeed = 20f;
        private int _currentPatchedCount = 0;
        private bool _isShutdown = false;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (laserHubPivot == null) laserHubPivot = transform;

            if (audioSource != null && laserHumSound != null)
            {
                audioSource.clip = laserHumSound;
                audioSource.loop = true;
                audioSource.Play();
            }

            UpdateLaserConfiguration(0);
        }

        private void Update()
        {
            if (_isShutdown) return;

            // Putar poros laser
            if (laserHubPivot != null)
            {
                laserHubPivot.Rotate(0f, _currentSpeed * Time.deltaTime, 0f);
            }

            // Kedipkan lampu sirine darurat geometri
            float flash = Mathf.PingPong(Time.time * sirenFlashSpeed, 1.0f);
            foreach (var light in geometricSirenLights)
            {
                if (light != null)
                {
                    light.intensity = Mathf.Lerp(1.5f, 6.0f, flash);
                }
            }
        }

        public void SetPatchedHolesCount(int patchedCount)
        {
            _currentPatchedCount = Mathf.Clamp(patchedCount, 0, 5);
            UpdateLaserConfiguration(_currentPatchedCount);

            if (_currentPatchedCount < 5)
            {
                if (audioSource != null && levelUpSound != null)
                {
                    audioSource.PlayOneShot(levelUpSound);
                }
            }
            else
            {
                ShutdownLaserHazard();
            }
        }

        private void UpdateLaserConfiguration(int patchedCount)
        {
            int tierIndex = Mathf.Clamp(patchedCount, 0, tierRotationSpeeds.Length - 1);
            _currentSpeed = tierRotationSpeeds[tierIndex];

            int activeCount = 2 + patchedCount; // 2, 3, 4, 5, 6
            if (patchedCount >= 5) activeCount = 0;

            float angleStep = activeCount > 0 ? (360f / activeCount) : 0f;

            for (int i = 0; i < laserBeams.Count; i++)
            {
                if (i < activeCount)
                {
                    laserBeams[i].SetBeamActive(true);
                    laserBeams[i].SetBeamAngle(i * angleStep);
                }
                else
                {
                    laserBeams[i].SetBeamActive(false);
                }
            }

            Debug.Log($"[UfoLaserCore] Konfigurasi diupdate: {activeCount} Laser aktif, Kecepatan putar: {_currentSpeed}°/s (Lubang tertambal: {patchedCount}/5)");
        }

        private void ShutdownLaserHazard()
        {
            _isShutdown = true;
            _currentSpeed = 0f;

            foreach (var beam in laserBeams)
            {
                beam.SetBeamActive(false);
            }

            foreach (var light in geometricSirenLights)
            {
                if (light != null)
                {
                    light.color = Color.green;
                    light.intensity = 3.0f;
                }
            }

            if (audioSource != null)
            {
                audioSource.Stop();
                if (shutdownSound != null) audioSource.PlayOneShot(shutdownSound);
            }

            Debug.Log("[UfoLaserCore] SEMUA LUBANG TERTAMBAL! Reaktor laser berhasil dimatikan!");
        }
    }
}
