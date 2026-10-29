using UnityEngine;
using Chapter4.Printer;
using Chapter1.Common;

namespace Chapter4.Hazard
{
    /// <summary>
    /// Sinar laser maut horizontal yang memancar dari reaktor tengah UFO.
    /// Jika pemain menyentuh laser ini, pemain langsung tewas dan di-respawn ke checkpoint aktif.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UfoLaserBeam : MonoBehaviour
    {
        [Header("Beam References")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private Light beamGlowLight;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip laserZapSound;
        [SerializeField] private ParticleSystem zapParticles;

        [Header("Beam Dimensions")]
        [SerializeField] private float beamLength = 22f;
        [SerializeField] private float beamThickness = 0.25f;

        private BoxCollider _boxCollider;
        private bool _isActive = true;

        public bool IsActive => _isActive;

        private void Awake()
        {
            _boxCollider = GetComponent<BoxCollider>();
            if (_boxCollider != null)
            {
                _boxCollider.isTrigger = true;
                _boxCollider.center = new Vector3(0f, 0f, beamLength * 0.5f);
                _boxCollider.size = new Vector3(beamThickness * 2f, beamThickness * 2f, beamLength);
            }

            if (lineRenderer != null)
            {
                lineRenderer.positionCount = 2;
                lineRenderer.SetPosition(0, Vector3.zero);
                lineRenderer.SetPosition(1, new Vector3(0f, 0f, beamLength));
                lineRenderer.startWidth = beamThickness;
                lineRenderer.endWidth = beamThickness;
            }
        }

        public void SetBeamActive(bool active)
        {
            _isActive = active;
            gameObject.SetActive(active);

            if (_boxCollider != null) _boxCollider.enabled = active;
            if (lineRenderer != null) lineRenderer.enabled = active;
            if (beamGlowLight != null) beamGlowLight.enabled = active;
        }

        public void SetBeamAngle(float angleY)
        {
            transform.localRotation = Quaternion.Euler(0f, angleY, 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isActive) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                GameObject playerRoot = other.transform.root.gameObject;
                if (UfoFloorPrinterMachine.ActivePrinterUser != null && (other.gameObject == UfoFloorPrinterMachine.ActivePrinterUser || playerRoot == UfoFloorPrinterMachine.ActivePrinterUser)) return;
                Debug.LogWarning($"[UfoLaserBeam] Player '{other.name}' terkena sinar laser maut!");

                if (zapParticles != null)
                {
                    zapParticles.transform.position = other.transform.position + Vector3.up * 0.5f;
                    zapParticles.Play();
                }

                if (audioSource != null && laserZapSound != null)
                {
                    audioSource.PlayOneShot(laserZapSound);
                }

                // Respawn player
                int playerNumber = other.name.Contains("2") || other.name.ToLower().Contains("dolly") ? 2 : 1;
                PlayerRespawnSystem.KillAndRespawn(other.gameObject, playerNumber);
            }
        }
    }
}
