using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chapter3.Exit
{
    /// <summary>
    /// Pengendali piring terbang (UFO) dan cahaya sorot abduksi (Tractor Beam).
    /// - Menggerakkan UFO melayang (hovering bobbing) dan memutar lampu cincin.
    /// - Saat pemain masuk ke sorotan cahaya, pemain melayang naik ke atas.
    /// - Memuat scene Chapter 4 (SC_Chapter4).
    /// </summary>
    public class UfoTractorBeamTransition : MonoBehaviour
    {
        [Header("Scene Transition")]
        [SerializeField] private string targetSceneName = "SC_Chapter4";
        [SerializeField] private float levitateSpeed = 4.5f;
        [SerializeField] private float levitateDuration = 2.5f;

        [Header("UFO Hover & Rotation")]
        [SerializeField] private Transform ufoSaucerRoot;
        [SerializeField] private Transform ringLightsPivot;
        [SerializeField] private float hoverAmplitude = 0.5f;
        [SerializeField] private float hoverFrequency = 1.5f;
        [SerializeField] private float ringRotateSpeed = 90f;

        [Header("Tractor Beam Visual & Audio")]
        [SerializeField] private GameObject tractorBeamVisual;
        [SerializeField] private Light beamSpotlight;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip ufoHumSound;
        [SerializeField] private AudioClip abductionBeamSound;

        private Vector3 _ufoInitialLocalPos;
        private bool _isAbducting = false;
        private readonly HashSet<GameObject> _playersInBeam = new HashSet<GameObject>();

        private void Awake()
        {
            if (ufoSaucerRoot != null) _ufoInitialLocalPos = ufoSaucerRoot.localPosition;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            if (audioSource != null && ufoHumSound != null)
            {
                audioSource.clip = ufoHumSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        private void Update()
        {
            // Hovering UFO naik-turun halus
            if (ufoSaucerRoot != null)
            {
                float yOffset = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
                ufoSaucerRoot.localPosition = _ufoInitialLocalPos + Vector3.up * yOffset;
            }

            // Putar cincin lampu UFO
            if (ringLightsPivot != null)
            {
                ringLightsPivot.Rotate(0f, ringRotateSpeed * Time.deltaTime, 0f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isAbducting) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _playersInBeam.Add(other.gameObject);
                Debug.Log($"[UFO] Player '{other.name}' masuk ke dalam sorotan cahaya UFO!");
                StartAbductionSequence();
            }
        }

        private void StartAbductionSequence()
        {
            if (_isAbducting) return;
            StartCoroutine(AbductionRoutine());
        }

        private IEnumerator AbductionRoutine()
        {
            _isAbducting = true;

            if (audioSource != null && abductionBeamSound != null)
            {
                audioSource.PlayOneShot(abductionBeamSound);
            }

            // Pulsasi cahaya lebih terang
            if (beamSpotlight != null)
            {
                beamSpotlight.intensity = 8.0f;
            }

            float elapsed = 0f;

            // Kumpulkan semua player di scene untuk diangkat bersama
            var allPlayers = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in allPlayers)
            {
                if (p != null && !_playersInBeam.Contains(p))
                {
                    if (Vector3.Distance(p.transform.position, transform.position) < 15f)
                    {
                        _playersInBeam.Add(p);
                    }
                }
            }

            // Matikan CharacterController sementara agar bisa melayang naik
            foreach (var p in _playersInBeam)
            {
                if (p != null)
                {
                    var cc = p.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                }
            }

            // Animasi melayang naik ke arah UFO
            while (elapsed < levitateDuration)
            {
                elapsed += Time.deltaTime;
                float upwardMove = levitateSpeed * Time.deltaTime;

                foreach (var p in _playersInBeam)
                {
                    if (p != null)
                    {
                        p.transform.position += Vector3.up * upwardMove;
                    }
                }

                yield return null;
            }

            Debug.Log($"[UFO] ABDUKSI SELESAI! Memulai transisi scene ke '{targetSceneName}'...");
            yield return new WaitForSeconds(0.5f);

            if (Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                SceneManager.LoadScene(targetSceneName);
            }
            else
            {
                Debug.LogWarning($"[UFO] Scene '{targetSceneName}' belum terdaftar di Build Settings!");
            }
        }
    }
}
