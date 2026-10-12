using System;
using UnityEngine;

namespace Chapter5.Laser
{
    /// <summary>
    /// Menara Pemancar Laser Surya di atas tebing bulan.
    /// Memancarkan berkas laser neon pertama ke Cermin 1 (Segitiga)
    /// setelah katup surya di puncak tebing dibuka oleh Player 2 (Double Jump).
    /// </summary>
    public class SolarLaserEmitter : MonoBehaviour
    {
        [Header("Emitter Core & Laser")]
        [SerializeField] private Transform beamOriginPoint;
        [SerializeField] private LineRenderer laserLineRenderer;
        [SerializeField] private LaserMirror targetMirror1;
        [SerializeField] private Light emitterGlowLight;
        [SerializeField] private ParticleSystem solarSparksParticles;

        [Header("Valve / Button on High Pillar")]
        [SerializeField] private Transform valveHandle;
        [SerializeField] private Renderer valveRenderer;
        [SerializeField] private Color valveNormalColor = Color.cyan;
        [SerializeField] private Color valveActiveColor = Color.green;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip valveOpenSound;
        [SerializeField] private AudioClip laserHumSound;

        private bool _isLaserActive = false;

        public bool IsLaserActive => _isLaserActive;
        public event Action OnSolarLaserActivated;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (valveRenderer != null) valveRenderer.material.color = valveNormalColor;

            if (laserLineRenderer != null)
            {
                laserLineRenderer.positionCount = 2;
                laserLineRenderer.enabled = false;
            }
            if (emitterGlowLight != null) emitterGlowLight.enabled = false;
        }

        private void Update()
        {
            if (!_isLaserActive) return;

            // Perbarui posisi laser lurus ke Cermin 1
            if (laserLineRenderer != null && beamOriginPoint != null && targetMirror1 != null)
            {
                laserLineRenderer.SetPosition(0, beamOriginPoint.position);
                laserLineRenderer.SetPosition(1, targetMirror1.MirrorHitPoint.position);
            }
        }

        public void ActivateValve()
        {
            if (_isLaserActive) return;
            _isLaserActive = true;

            if (valveRenderer != null) valveRenderer.material.color = valveActiveColor;
            if (valveHandle != null) valveHandle.localRotation = Quaternion.Euler(45f, 0f, 0f);

            if (audioSource != null)
            {
                if (valveOpenSound != null) audioSource.PlayOneShot(valveOpenSound);
                if (laserHumSound != null)
                {
                    audioSource.clip = laserHumSound;
                    audioSource.loop = true;
                    audioSource.Play();
                }
            }

            if (laserLineRenderer != null) laserLineRenderer.enabled = true;
            if (emitterGlowLight != null) emitterGlowLight.enabled = true;
            if (solarSparksParticles != null) solarSparksParticles.Play();

            // Beri tahu Cermin 1 bahwa laser masuk
            if (targetMirror1 != null)
            {
                targetMirror1.ReceiveIncidentLaser(true, beamOriginPoint != null ? beamOriginPoint.forward : transform.forward);
            }

            Debug.Log("[SolarLaserEmitter] KATUP SURYA DIBUKA! Laser utama menembak ke Cermin 1.");
            OnSolarLaserActivated?.Invoke();
        }
    }
}
