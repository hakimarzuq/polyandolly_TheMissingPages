using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chapter1.Common
{
    /// <summary>
    /// Area portal / trigger di puncak tebing untuk berpindah ke Scene Chapter berikutnya (SC_Chapter2).
    /// Cukup salah satu pemain masuk ke area trigger untuk memicu perpindahan scene.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SceneTransitionTrigger : MonoBehaviour
    {
        [Header("Target Scene")]
        [Tooltip("Nama Scene tujuan yang akan dimuat.")]
        [SerializeField] private string targetSceneName = "SC_Chapter2";

        [Header("Detection")]
        [Tooltip("Tag pemain yang memicu transisi.")]
        [SerializeField] private string playerTag = "Player";

        [Header("Settings")]
        [Tooltip("Waktu jeda (detik) sebelum scene berganti (untuk memutar suara/efek transisi).")]
        [SerializeField] private float delayBeforeLoad = 0.5f;

        [Header("Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip transitionSound;
        [SerializeField] private GameObject activePortalEffect;

        private bool _isTransitioning;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isTransitioning) return;

            if (IsPlayer(other))
            {
                StartCoroutine(TransitionRoutine());
            }
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null) return false;
            if (string.IsNullOrEmpty(playerTag)) return true;
            if (other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag)) return true;
            if (other.name.Contains("Poly") || other.name.Contains("Olly")) return true;
            if (other.GetComponentInParent<PolyAndOlly.Player.BasePlayerController>() != null) return true;
            return false;
        }

        private IEnumerator TransitionRoutine()
        {
            _isTransitioning = true;
            Debug.Log($"[SceneTransitionTrigger] Salah satu pemain mencapai portal! Memulai transisi ke '{targetSceneName}'...");

            if (activePortalEffect != null)
            {
                activePortalEffect.SetActive(true);
            }

            if (audioSource != null && transitionSound != null)
            {
                audioSource.PlayOneShot(transitionSound);
            }

            if (delayBeforeLoad > 0f)
            {
                yield return new WaitForSeconds(delayBeforeLoad);
            }

            // Persist progression to the start of the next chapter
            PolyAndOlly.Core.SaveService.SaveCheckpoint(targetSceneName, 0);

            SceneManager.LoadScene(targetSceneName);
        }
    }
}
