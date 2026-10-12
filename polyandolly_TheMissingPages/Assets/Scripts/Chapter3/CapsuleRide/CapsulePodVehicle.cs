using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;

namespace Chapter3.CapsuleRide
{
    /// <summary>
    /// Kapsul kendaraan meluncur di atas rel lengkung (Curved Spline 3 Lanes).
    /// - Player naik dengan menekan E.
    /// - Player di dalam kapsul dapat berganti 3 jalur (A / D atau Panah Kiri / Kanan).
    /// - Menabrak gerbang tertutup menyebabkan crash & respawn ke stasiun awal jalur.
    /// - Tiba di stasiun akhir otomatis menurunkan pemain.
    /// </summary>
    public class CapsulePodVehicle : MonoBehaviour
    {
        [Header("Track & Movement Settings")]
        [SerializeField] private CurvedPathTrack track;
        [SerializeField] private float speed = 7.5f;
        [SerializeField] private float laneSwitchSpeed = 8f;

        [Header("Status")]
        [SerializeField] private bool isMounted = false;
        [SerializeField] private int currentLane = 1; // 0 = Kiri, 1 = Tengah, 2 = Kanan
        [Range(0f, 1f)]
        [SerializeField] private float trackProgress = 0f;

        [Header("Prompt & Audio")]
        [SerializeField] private GameObject mountPromptVisual;
        [SerializeField] private Transform seatPoint;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip mountSound;
        [SerializeField] private AudioClip crashSound;
        [SerializeField] private AudioClip engineHumSound;

        [Header("Events")]
        public UnityEvent OnMounted;
        public UnityEvent OnUnmounted;
        public UnityEvent OnArrivedAtDestination;

        public bool IsMounted => isMounted;

        private GameObject _riderPlayer;
        private float _currentVisualLane = 1f;
        private Vector3 _startStationPosition;
        private Quaternion _startStationRotation;
        private bool _isCrashing = false;

        private void Awake()
        {
            _startStationPosition = transform.position;
            _startStationRotation = transform.rotation;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            if (isMounted && !_isCrashing)
            {
                HandleLaneSwitchInput();
                ExecuteTrackMovement();
            }
        }

        private void HandleLaneSwitchInput()
        {
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                currentLane = Mathf.Clamp(currentLane - 1, 0, 2);
            }
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                currentLane = Mathf.Clamp(currentLane + 1, 0, 2);
            }
        }

        private void ExecuteTrackMovement()
        {
            if (track == null) return;

            // Interpolasi jalur visual halus
            _currentVisualLane = Mathf.MoveTowards(_currentVisualLane, currentLane, Time.deltaTime * laneSwitchSpeed);

            // Maju di sepanjang track
            float progressDelta = (speed * Time.deltaTime) / 60f; // Asumsi panjang track ~60 unit
            trackProgress += progressDelta;

            Vector3 targetPos = track.GetPointOnTrack(trackProgress, Mathf.RoundToInt(_currentVisualLane), out Vector3 forwardDir);
            transform.position = targetPos;

            if (forwardDir != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(forwardDir);
            }

            // Cek tiba di stasiun tujuan
            if (trackProgress >= 1.0f)
            {
                ArriveAtDestination();
            }
        }

        public void Mount(GameObject player)
        {
            if (isMounted || player == null) return;

            isMounted = true;
            _riderPlayer = player;
            trackProgress = 0f;
            currentLane = 1;
            _currentVisualLane = 1f;

            _riderPlayer.SetActive(false); // Sembunyikan pemain saat di dalam kapsul

            if (mountPromptVisual != null) mountPromptVisual.SetActive(false);

            if (audioSource != null)
            {
                if (mountSound != null) audioSource.PlayOneShot(mountSound);
                if (engineHumSound != null)
                {
                    audioSource.clip = engineHumSound;
                    audioSource.loop = true;
                    audioSource.Play();
                }
            }

            Debug.Log($"[CapsulePod] Player '{player.name}' menaiki kapsul dan meluncur di rel!");
            OnMounted?.Invoke();
        }

        public void Unmount(Vector3 unmountPos)
        {
            if (!isMounted) return;

            isMounted = false;

            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }

            if (_riderPlayer != null)
            {
                _riderPlayer.transform.position = unmountPos;
                _riderPlayer.SetActive(true);

                var cc = _riderPlayer.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.enabled = false;
                    _riderPlayer.transform.position = unmountPos;
                    cc.enabled = true;
                }

                _riderPlayer = null;
            }

            if (mountPromptVisual != null) mountPromptVisual.SetActive(true);
            OnUnmounted?.Invoke();
        }

        private void ArriveAtDestination()
        {
            Debug.Log("[CapsulePod] Kapsul TIBA DI STASIUN AKHIR DENGAN SELAMAT!");
            Vector3 dropPos = transform.position + Vector3.right * 2f + Vector3.up * 0.5f;
            Unmount(dropPos);
            OnArrivedAtDestination?.Invoke();
        }

        public void Crash()
        {
            if (_isCrashing) return;
            StartCoroutine(CrashRoutine());
        }

        private IEnumerator CrashRoutine()
        {
            _isCrashing = true;

            if (crashSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(crashSound);
            }

            yield return new WaitForSeconds(0.6f);

            // Respawn rider ke stasiun awal
            if (_riderPlayer != null)
            {
                int pNum = _riderPlayer.name.Contains("2") ? 2 : 1;
                _riderPlayer.SetActive(true);
                PlayerRespawnSystem.KillAndRespawn(_riderPlayer, pNum);
            }

            // Reset posisi kapsul ke awal
            transform.position = _startStationPosition;
            transform.rotation = _startStationRotation;
            trackProgress = 0f;
            currentLane = 1;
            _currentVisualLane = 1f;
            isMounted = false;
            _riderPlayer = null;
            _isCrashing = false;

            if (mountPromptVisual != null) mountPromptVisual.SetActive(true);
        }

        private void OnTriggerEnter(Collider other)
        {
            // Deteksi tabrakan dengan gerbang yang tertutup
            var gate = other.GetComponent<RotatingBarrierGate>();
            if (gate == null) gate = other.GetComponentInParent<RotatingBarrierGate>();

            if (gate != null && isMounted && !gate.IsOpen)
            {
                Debug.LogWarning($"[CapsulePod] CRASH! Kapsul menabrak gerbang '{gate.RequiredShape}' yang tertutup!");
                Crash();
                return;
            }

            // Deteksi interaksi naik jika belum dinaiki
            if (!isMounted && (other.CompareTag("Player") || other.name.ToLower().Contains("player")))
            {
                Mount(other.gameObject);
            }
        }
    }
}
