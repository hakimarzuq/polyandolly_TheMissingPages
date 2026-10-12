using System;
using System.Collections;
using UnityEngine;

namespace Chapter5.Rocket
{
    /// <summary>
    /// Tuas pemicu di atas tebing kawah bulan tinggi.
    /// Hanya dapat dicapai oleh Player 2 menggunakan Double Jump.
    /// Saat diinjak atau diaktifkan, sangkar terbuka dan bagian roket didorong jatuh ke bawah.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class HighLedgePartDropLever : MonoBehaviour
    {
        [Header("Target Part & Gate")]
        [SerializeField] private Rigidbody targetPartRb;
        [SerializeField] private Transform cageHatch;
        [SerializeField] private Transform pushDirectionPoint;
        [SerializeField] private float pushForce = 5f;

        [Header("Button / Lever Visuals")]
        [SerializeField] private Transform leverHandle;
        [SerializeField] private Renderer buttonRenderer;
        [SerializeField] private Color normalColor = Color.cyan;
        [SerializeField] private Color activatedColor = Color.green;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip leverPullSound;
        [SerializeField] private AudioClip hatchOpenSound;

        private bool _isTriggered = false;

        public bool IsTriggered => _isTriggered;
        public event Action OnPartDropped;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (buttonRenderer != null) buttonRenderer.material.color = normalColor;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isTriggered) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                TriggerDrop();
            }
        }

        public void TriggerDrop()
        {
            if (_isTriggered) return;
            _isTriggered = true;

            if (buttonRenderer != null) buttonRenderer.material.color = activatedColor;
            if (leverHandle != null) leverHandle.localRotation = Quaternion.Euler(45f, 0f, 0f);

            if (audioSource != null && leverPullSound != null)
            {
                audioSource.PlayOneShot(leverPullSound);
            }

            StartCoroutine(OpenHatchAndPushRoutine());
        }

        private IEnumerator OpenHatchAndPushRoutine()
        {
            if (audioSource != null && hatchOpenSound != null)
            {
                audioSource.PlayOneShot(hatchOpenSound);
            }

            // Animasi pintu sangkar terbuka
            if (cageHatch != null)
            {
                Quaternion startRot = cageHatch.localRotation;
                Quaternion targetRot = startRot * Quaternion.Euler(0f, 0f, 90f);
                float elapsed = 0f;
                while (elapsed < 0.5f)
                {
                    elapsed += Time.deltaTime;
                    cageHatch.localRotation = Quaternion.Slerp(startRot, targetRot, elapsed / 0.5f);
                    yield return null;
                }
            }

            // Berikan dorongan fisik ke bagian roket agar meluncur jatuh
            if (targetPartRb != null)
            {
                targetPartRb.isKinematic = false;
                targetPartRb.useGravity = true;
                Vector3 dir = pushDirectionPoint != null ? pushDirectionPoint.forward : (transform.forward + Vector3.down * 0.5f);
                targetPartRb.linearVelocity = dir.normalized * pushForce;
            }

            Debug.Log($"[HighLedgeDrop] Bagian roket '{targetPartRb?.name}' berhasil dijatuhkan ke kawah!");
            OnPartDropped?.Invoke();
        }
    }
}
