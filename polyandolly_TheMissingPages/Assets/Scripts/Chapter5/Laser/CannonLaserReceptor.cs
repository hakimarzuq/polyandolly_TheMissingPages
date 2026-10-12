using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Chapter5.Cannon;

namespace Chapter5.Laser
{
    /// <summary>
    /// Lubang penerima laser (Receptor Core) pada Meriam Bulan.
    /// Ketika berkas laser dari Cermin 3 (Lensa Lingkaran) tepat masuk ke lubang ini,
    /// kabel-kabel neon di tanah menyala berurutan dan daya Meriam Bulan terisi penuh 100%!
    /// </summary>
    public class CannonLaserReceptor : MonoBehaviour
    {
        [Header("Target Cannon")]
        [SerializeField] private GiantMoonCannon targetCannon;

        [Header("Ground Neon Cables Visuals")]
        [SerializeField] private List<Renderer> groundCables = new List<Renderer>();
        [SerializeField] private Light receptorGlowLight;
        [SerializeField] private ParticleSystem powerSurgeParticles;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip powerGridOnlineSound;
        [SerializeField] private AudioClip cannonFullyChargedHum;

        private bool _isLaserConnected = false;

        public bool IsLaserConnected => _isLaserConnected;
        public event Action OnPowerGridCharged;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (receptorGlowLight != null) receptorGlowLight.enabled = false;
        }

        public void ReceiveLaserPower(bool active)
        {
            if (_isLaserConnected == active) return;
            _isLaserConnected = active;

            if (receptorGlowLight != null) receptorGlowLight.enabled = active;

            if (active)
            {
                StartCoroutine(PowerSurgeRoutine());
            }
            else
            {
                // Matikan lampu kabel jika laser terputus
                foreach (var c in groundCables)
                {
                    if (c != null && c.material != null)
                    {
                        c.material.color = Color.gray;
                    }
                }

                if (targetCannon != null)
                {
                    targetCannon.SetLaserPowered(false);
                }
            }
        }

        private IEnumerator PowerSurgeRoutine()
        {
            Debug.Log("[CannonReceptor] LASER MASUK KE RECEPTOR MERIAM! Mengalirkan daya...");

            if (audioSource != null && powerGridOnlineSound != null)
            {
                audioSource.PlayOneShot(powerGridOnlineSound);
            }

            if (powerSurgeParticles != null) powerSurgeParticles.Play();

            // Lampu kabel neon menyala berurutan
            for (int i = 0; i < groundCables.Count; i++)
            {
                if (groundCables[i] != null && groundCables[i].material != null)
                {
                    groundCables[i].material.color = new Color(0.1f, 0.9f, 1.0f); // Cyan neon
                }
                yield return new WaitForSeconds(0.15f);
            }

            if (audioSource != null && cannonFullyChargedHum != null)
            {
                audioSource.PlayOneShot(cannonFullyChargedHum);
            }

            if (targetCannon != null)
            {
                targetCannon.SetLaserPowered(true);
            }

            Debug.Log("[CannonReceptor] DAYA MERIAM BULAN 100% SIAP TEMBAK!");
            OnPowerGridCharged?.Invoke();
        }
    }
}
