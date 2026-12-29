using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter1.Common;
using PolyAndOlly.Core;

namespace Chapter4.Treadmill
{
    /// <summary>
    /// Treadmill Pembangkit Daya Kinetik di akhir Chapter 4.
    /// Pemain berlari di atas treadmill untuk mengisi daya baterai UFO.
    /// Menampilkan persentase daya digital (0% - 100%).
    /// Jika kedua pemain berlari bersamaan, pengisian daya berlangsung 2x lebih cepat!
    /// Saat mencapai 100%, portal dimensi terbuka dan memuat Chapter 5 (SC_Chapter5).
    /// </summary>
    public class UfoKineticTreadmillCharger : MonoBehaviour
    {
        [Header("Treadmill Settings")]
        [SerializeField] private Transform beltRendererTransform;
        [SerializeField] private float pushBackForce = 2.5f;
        [SerializeField] private float chargeRatePerPlayer = 8f; // % per detik per player

        [Header("Digital 3D HUD & Visuals")]
        [SerializeField] private TextMesh screenPercentText;
        [SerializeField] private TextMesh screenStatusText;
        [SerializeField] private Transform batteryFillBar;
        [SerializeField] private Light generatorCoreLight;
        [SerializeField] private GameObject warpPortalVisual;

        [Header("Scene Transition")]
        [SerializeField] private string targetSceneName = "SC_Chapter5";
        [SerializeField] private float transitionDelay = 2.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip treadmillHumSound;
        [SerializeField] private AudioClip fullyChargedFanfare;

        private float _currentChargePercent = 0f;
        private readonly HashSet<GameObject> _runnersOnTreadmill = new HashSet<GameObject>();
        private bool _isFullyCharged = false;
        private Material _cachedBeltMat;

        public float CurrentChargePercent => _currentChargePercent;
        public bool IsFullyCharged => _isFullyCharged;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (warpPortalVisual != null) warpPortalVisual.SetActive(false);
            UpdateDisplay();
        }

        private void OnDestroy()
        {
            if (_cachedBeltMat != null)
            {
                Destroy(_cachedBeltMat);
                _cachedBeltMat = null;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _runnersOnTreadmill.Add(other.gameObject);
                if (audioSource != null && treadmillHumSound != null && !_isFullyCharged)
                {
                    if (!audioSource.isPlaying)
                    {
                        audioSource.clip = treadmillHumSound;
                        audioSource.loop = true;
                        audioSource.Play();
                    }
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _runnersOnTreadmill.Remove(other.gameObject);
                if (_runnersOnTreadmill.Count == 0 && audioSource != null && audioSource.clip == treadmillHumSound)
                {
                    audioSource.Stop();
                }
            }
        }

        private void Update()
        {
            if (_isFullyCharged) return;

            if (_runnersOnTreadmill.Count > 0)
            {
                // Isi daya bertambah berdasarkan jumlah pemain di atas treadmill
                float rate = _runnersOnTreadmill.Count * chargeRatePerPlayer;
                _currentChargePercent = Mathf.Clamp(_currentChargePercent + rate * Time.deltaTime, 0f, 100f);

                // Dorong pemain mundur sedikit agar harus terus berlari
                foreach (var runner in _runnersOnTreadmill)
                {
                    if (runner != null)
                    {
                        var cc = runner.GetComponent<CharacterController>();
                        if (cc != null && cc.enabled)
                        {
                            cc.Move(-transform.forward * pushBackForce * Time.deltaTime);
                        }
                    }
                }

                // Animasi tekstur belt treadmill berjalan
                if (_cachedBeltMat == null && beltRendererTransform != null)
                {
                    var r = beltRendererTransform.GetComponent<Renderer>();
                    if (r != null) _cachedBeltMat = r.material;
                }
                if (_cachedBeltMat != null)
                {
                    _cachedBeltMat.mainTextureOffset += new Vector2(0f, -pushBackForce * Time.deltaTime * 0.5f);
                }

                UpdateDisplay();

                if (_currentChargePercent >= 100f)
                {
                    OnFullChargeReached();
                }
            }
        }

        private void UpdateDisplay()
        {
            if (screenPercentText != null)
            {
                screenPercentText.text = $"DAYA BATERAI: {_currentChargePercent:F0}%";
            }

            if (screenStatusText != null && !_isFullyCharged)
            {
                int count = _runnersOnTreadmill.Count;
                screenStatusText.text = count > 0 ? $"PENGISIAN DAYA AKTIF ({count}x SPEED)" : "BERLARI DI ATAS TREADMILL UNTUK ISI DAYA";
            }

            if (batteryFillBar != null)
            {
                float scaleX = Mathf.Lerp(0.05f, 3.0f, _currentChargePercent / 100f);
                batteryFillBar.localScale = new Vector3(scaleX, batteryFillBar.localScale.y, batteryFillBar.localScale.z);
            }

            if (generatorCoreLight != null && !_isFullyCharged)
            {
                generatorCoreLight.intensity = Mathf.Lerp(1.5f, 6.0f, _currentChargePercent / 100f);
                generatorCoreLight.color = Color.Lerp(Color.yellow, Color.cyan, _currentChargePercent / 100f);
            }
        }

        private void OnFullChargeReached()
        {
            _isFullyCharged = true;
            Debug.Log("[UfoTreadmill] DAYA BATERAI MENCAPAI 100%! Generator UFO beroperasi penuh!");

            if (screenStatusText != null) screenStatusText.text = "STATUS: DAYA 100% PENUH! WARP PORTAL AKTIF";
            if (generatorCoreLight != null) generatorCoreLight.color = Color.green;

            if (audioSource != null)
            {
                audioSource.Stop();
                if (fullyChargedFanfare != null) audioSource.PlayOneShot(fullyChargedFanfare);
            }

            if (warpPortalVisual != null) warpPortalVisual.SetActive(true);

            StartCoroutine(TransitionToChapter5Routine());
        }

        private IEnumerator TransitionToChapter5Routine()
        {
            yield return new WaitForSeconds(transitionDelay);
            string resolvedScene = SceneTransitionTrigger.ResolveNextSceneName(targetSceneName);
            SaveService.SaveCheckpoint(resolvedScene, 0);
            Debug.Log($"[UfoTreadmill] Memulai transisi scene ke '{resolvedScene}'...");

            if (Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                PolyAndOlly.UI.LoadingScreenController.LoadScene(resolvedScene);
            }
            else
            {
                Debug.LogWarning($"[UfoTreadmill] Scene '{targetSceneName}' belum terdaftar di Build Settings!");
            }
        }
    }
}
