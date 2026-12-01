using System;
using System.Collections;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.VFX;
using Chapter5.Ending;

namespace Chapter5.Boss
{
    /// <summary>
    /// Boss Pesawat Induk UFO di langit bulan.
    /// Melayang di atas kawah bulan memegang The Missing Pages.
    /// Saat terkena tembakan roket dari Meriam Bulan, meledak dengan efek kembang api kosmik,
    /// dan menjatuhkan Kertas Halaman Buku yang Hilang ke tanah kawah!
    /// </summary>
    public class UfoBossController : MonoBehaviour
    {
        [Header("Hover Animation")]
        [SerializeField] private Transform saucerBody;
        [SerializeField] private Transform ringLights;
        [SerializeField] private float hoverAmplitude = 1.2f;
        [SerializeField] private float hoverFrequency = 1.0f;
        [SerializeField] private float ringRotateSpeed = 45f;

        [Header("Destruction & The Missing Pages Drop")]
        [SerializeField] private GameObject explosionVfxPrefab;
        [SerializeField] private TheMissingPagesItem missingPagesDropPrefab;
        [SerializeField] private Transform pagesDropSpawnPoint;
        [SerializeField] private Transform lunarGroundLandingPoint;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip ufoHumLoopSound;
        [SerializeField] private AudioClip bossHitExplosionSound;

        private Vector3 _initialLocalPos;
        private bool _isDestroyed = false;

        public bool IsDestroyed => _isDestroyed;
        public event Action OnUfoDestroyed;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (saucerBody != null) _initialLocalPos = saucerBody.localPosition;

            if (audioSource != null && ufoHumLoopSound != null)
            {
                audioSource.clip = ufoHumLoopSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        private void Update()
        {
            if (_isDestroyed) return;

            // Hover naik turun
            if (saucerBody != null)
            {
                float yOffset = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
                saucerBody.localPosition = _initialLocalPos + Vector3.up * yOffset;
            }

            // Putar cincin lampu
            if (ringLights != null)
            {
                ringLights.Rotate(0f, ringRotateSpeed * Time.deltaTime, 0f);
            }
        }

        public void TakeDirectHit()
        {
            if (_isDestroyed) return;
            _isDestroyed = true;

            StartCoroutine(DestructionSequenceRoutine());
        }

        private IEnumerator DestructionSequenceRoutine()
        {
            Debug.Log("[UfoBoss] UFO TERKENA TEMBAKAN TELAK! Memulai ledakan supernova...");

            if (audioSource != null)
            {
                audioSource.Stop();
                if (bossHitExplosionSound != null) audioSource.PlayOneShot(bossHitExplosionSound);
            }

            // Getaran UFO hebat
            float shakeTime = 1.0f;
            float elapsed = 0f;
            Vector3 origPos = transform.position;

            while (elapsed < shakeTime)
            {
                elapsed += Time.deltaTime;
                transform.position = origPos + UnityEngine.Random.insideUnitSphere * 0.8f;
                yield return null;
            }

            transform.position = origPos;

            // Efek Ledakan Besar
            if (explosionVfxPrefab != null)
            {
                Instantiate(explosionVfxPrefab, transform.position, Quaternion.identity);
            }
            VFXManager.Play(VFXId.BossExplosion, transform.position, Vector3.up, 1.55f);
            GameFeelManager.TriggerHitStop(0.085f, 0.04f);
            GameFeelManager.AddCameraTrauma(0.80f, transform.position, 80f, null);
            GameFeelManager.AddCameraFovPunch(5.5f, null);
            GameFeelManager.TriggerRumble(null, 0.85f, 0.95f, 0.35f);
            AudioManager.Instance?.DuckMusic(-6f, 0.45f, 0.75f);

            // Sembunyikan badan UFO (hancur berkeping-keping)
            if (saucerBody != null) saucerBody.gameObject.SetActive(false);

            // Munculkan The Missing Pages jatuh melayang perlahan
            Vector3 spawnPos = pagesDropSpawnPoint != null ? pagesDropSpawnPoint.position : transform.position;
            Vector3 targetGroundPos = lunarGroundLandingPoint != null ? lunarGroundLandingPoint.position : new Vector3(0f, 0.5f, 0f);

            if (missingPagesDropPrefab != null)
            {
                var pages = Instantiate(missingPagesDropPrefab, spawnPos, Quaternion.identity);
                pages.StartDriftToGround(targetGroundPos);
            }

            Debug.Log("[UfoBoss] THE MISSING PAGES TERLEPAS DAN JATUH KE TANAH BULAN!");
            OnUfoDestroyed?.Invoke();
        }
    }
}
