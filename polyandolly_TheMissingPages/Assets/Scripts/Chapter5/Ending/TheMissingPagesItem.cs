using System;
using System.Collections;
using UnityEngine;

namespace Chapter5.Ending
{
    /// <summary>
    /// Item Halaman Buku yang Hilang (The Missing Pages) berwana emas berkilau.
    /// Melayang turun dari ledakan UFO ke kawah bulan.
    /// Saat disentuh oleh pemain, memicu sekuens kemenangan dan ending cerita game!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TheMissingPagesItem : MonoBehaviour
    {
        [Header("Visual & Effects")]
        [SerializeField] private Transform pagesMesh;
        [SerializeField] private ParticleSystem goldenSparkles;
        [SerializeField] private Light goldenGlowLight;
        [SerializeField] private float bobAmplitude = 0.25f;
        [SerializeField] private float bobFrequency = 2.0f;
        [SerializeField] private float rotateSpeed = 60f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pageCollectChime;

        private bool _isDrifting = false;
        private bool _isCollected = false;
        private Vector3 _groundPos;

        public bool IsCollected => _isCollected;
        public event Action OnPagesCollected;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            if (_isCollected) return;

            // Efek melayang dan berputar anggun
            if (!_isDrifting && pagesMesh != null)
            {
                pagesMesh.Rotate(0f, rotateSpeed * Time.deltaTime, 0f);
                float yOffset = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
                pagesMesh.localPosition = Vector3.up * yOffset;
            }
        }

        public void StartDriftToGround(Vector3 groundTarget)
        {
            _isDrifting = true;
            _groundPos = groundTarget + Vector3.up * 0.8f;
            StartCoroutine(DriftDownRoutine());
        }

        private IEnumerator DriftDownRoutine()
        {
            Vector3 startPos = transform.position;
            float duration = 4.0f;
            float elapsed = 0f;

            if (goldenSparkles != null) goldenSparkles.Play();

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = t * t * (3f - 2f * t); // Smoothstep

                // Meluncur turun sambil melayang ke kiri-kanan
                float sway = Mathf.Sin(elapsed * 4f) * 1.5f;
                transform.position = Vector3.Lerp(startPos, _groundPos, t) + Vector3.right * sway;
                transform.Rotate(0f, 45f * Time.deltaTime, 20f * Time.deltaTime);

                yield return null;
            }

            transform.position = _groundPos;
            transform.rotation = Quaternion.identity;
            _isDrifting = false;
            Debug.Log("[TheMissingPages] Halaman buku mendarat di tanah kawah bulan! Siap diambil.");
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isCollected || _isDrifting) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                CollectPages();
            }
        }

        public void CollectPages()
        {
            if (_isCollected) return;
            _isCollected = true;

            Debug.Log("[TheMissingPages] PLAYER MENGAMBIL THE MISSING PAGES! MEMULAI ENDING...");

            if (audioSource != null && pageCollectChime != null)
            {
                audioSource.PlayOneShot(pageCollectChime);
            }

            // Cari VictoryEndingManager di scene
            var endingMgr = FindAnyObjectByType<VictoryEndingManager>();
            if (endingMgr != null)
            {
                endingMgr.TriggerVictory();
            }

            OnPagesCollected?.Invoke();
            gameObject.SetActive(false);
        }
    }
}
