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

            if (string.IsNullOrEmpty(playerTag) || other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag))
            {
                StartCoroutine(TransitionRoutine());
            }
        }

        private IEnumerator TransitionRoutine()
        {
            _isTransitioning = true;
            Debug.Log($"[SceneTransitionTrigger] Pemain mencapai portal! Memulai transisi ke '{targetSceneName}'...");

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

            if (Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                SceneManager.LoadScene(targetSceneName);
            }
            else
            {
                Debug.LogWarning($"[SceneTransitionTrigger] Scene '{targetSceneName}' belum terdaftar di Build Settings Unity!");
            }
        }
    }
}
