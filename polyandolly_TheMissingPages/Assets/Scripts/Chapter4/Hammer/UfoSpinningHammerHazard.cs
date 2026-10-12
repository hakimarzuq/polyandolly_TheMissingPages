using UnityEngine;
using Chapter1.Common;

namespace Chapter4.Hammer
{
    /// <summary>
    /// Rintangan Palu Berputar (Spinning Hammer Hazard) di atas jurang gravitasi UFO.
    /// Berputar terus-menerus pada porosnya.
    /// Jika terkena pemain, pemain langsung tewas dan di-respawn ke checkpoint aktif.
    /// </summary>
    public class UfoSpinningHammerHazard : MonoBehaviour
    {
        [Header("Rotation Settings")]
        [SerializeField] private Vector3 rotationAxis = new Vector3(0f, 0f, 1f);
        [SerializeField] private float rotationSpeed = 120f;

        [Header("Audio & SFX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip hammerHitSound;
        [SerializeField] private ParticleSystem sparkParticles;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            transform.Rotate(rotationAxis * rotationSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                Debug.LogWarning($"[UfoHammer] Player '{other.name}' terkena benturan palu maut!");

                if (sparkParticles != null)
                {
                    sparkParticles.transform.position = other.transform.position;
                    sparkParticles.Play();
                }

                if (audioSource != null && hammerHitSound != null)
                {
                    audioSource.PlayOneShot(hammerHitSound);
                }

                int pNum = other.name.Contains("2") || other.name.ToLower().Contains("dolly") ? 2 : 1;
                PlayerRespawnSystem.KillAndRespawn(other.gameObject, pNum);
            }
        }
    }
}
