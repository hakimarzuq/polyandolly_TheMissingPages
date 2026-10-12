using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Kontroler mengendarai babi ala Subway Surfers (Co-op 2 Player).
    /// - Player 1: Mengendalikan belok / ganti 3 jalur (Kiri, Tengah, Kanan).
    /// - Player 2: Mengendalikan lompat (Jump).
    /// - Pemain di-hide / invisible saat berkendara.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PigMountController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [Tooltip("Kecepatan lari maju babi.")]
        [SerializeField] private float forwardSpeed = 12f;

        [Tooltip("Jarak antar jalur (misal 3 unit: Kiri = -3, Tengah = 0, Kanan = +3).")]
        [SerializeField] private float laneDistance = 3f;

        [Tooltip("Kecepatan geser horizontal saat berpindah jalur.")]
        [SerializeField] private float laneChangeSpeed = 12f;

        [Header("Jump & Gravity (Player 2)")]
        [Tooltip("Tinggi lompatan babi.")]
        [SerializeField] private float jumpHeight = 2.2f;

        [Tooltip("Kekuatan gravitasi saat melompat.")]
        [SerializeField] private float gravity = 25f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip mountSound;
        [SerializeField] private AudioClip jumpSound;
        [SerializeField] private AudioClip crashSound;

        [Header("Events")]
        public UnityEvent OnRideStarted;
        public UnityEvent OnCrashed;
        public UnityEvent OnFinishReached;

        public bool IsMounted { get; private set; }
        public bool IsGrounded => _controller.isGrounded;

        private CharacterController _controller;
        private int _currentLane = 1; // 0 = Kiri, 1 = Tengah, 2 = Kanan
        private float _verticalVelocity;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private readonly List<GameObject> _hiddenPlayers = new List<GameObject>();

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _startPosition = transform.position;
            _startRotation = transform.rotation;

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
        }

        private void Update()
        {
            if (!IsMounted) return;

            HandlePlayer1Input();
            HandlePlayer2Input();
            ExecuteMovement();
        }

        /// <summary>
        /// Player 1: Ganti Jalur (A / D, Panah Kiri / Kanan).
        /// </summary>
        private void HandlePlayer1Input()
        {
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                ChangeLane(-1);
            }
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                ChangeLane(1);
            }
        }

        /// <summary>
        /// Player 2: Lompat (Space, W, Panah Atas).
        /// </summary>
        private void HandlePlayer2Input()
        {
            if (_controller.isGrounded)
            {
                _verticalVelocity = -1f;

                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                {
                    _verticalVelocity = Mathf.Sqrt(2f * jumpHeight * gravity);
                    PlaySound(jumpSound);
                }
            }
            else
            {
                _verticalVelocity -= gravity * Time.deltaTime;
            }
        }

        private void ChangeLane(int direction)
        {
            int targetLane = _currentLane + direction;
            if (targetLane >= 0 && targetLane <= 2)
            {
                _currentLane = targetLane;
            }
        }

        private void ExecuteMovement()
        {
            // Target posisi horizontal (X)
            float targetX = (_currentLane - 1) * laneDistance;
            Vector3 currentPos = transform.position;
            float newX = Mathf.MoveTowards(currentPos.x, targetX, laneChangeSpeed * Time.deltaTime);

            Vector3 moveDelta = new Vector3(newX - currentPos.x, _verticalVelocity * Time.deltaTime, forwardSpeed * Time.deltaTime);
            _controller.Move(moveDelta);
        }

        /// <summary>
        /// Memulai menunggangi babi (Player di-hide / masuk ke dalam babi).
        /// </summary>
        public void Mount(List<GameObject> players)
        {
            if (IsMounted) return;

            IsMounted = true;
            _currentLane = 1;
            _verticalVelocity = 0f;
            _hiddenPlayers.Clear();

            if (players != null)
            {
                foreach (var p in players)
                {
                    if (p != null)
                    {
                        p.SetActive(false); // Hide pemain
                        _hiddenPlayers.Add(p);
                    }
                }
            }

            PlaySound(mountSound);
            OnRideStarted?.Invoke();
            Debug.Log("[PigMountController] Balapan Babi dimulai! Player 1: [A/D] Jalur, Player 2: [Space] Lompat.");
        }

        /// <summary>
        /// Dipanggil saat menabrak rintangan balok.
        /// </summary>
        public void Crash()
        {
            if (!IsMounted) return;

            IsMounted = false;
            PlaySound(crashSound);
            OnCrashed?.Invoke();

            Debug.Log("[PigMountController] Babi menabrak rintangan! Reset ke titik awal.");

            // Kembalikan posisi babi ke titik awal
            _controller.enabled = false;
            transform.position = _startPosition;
            transform.rotation = _startRotation;
            _controller.enabled = true;
            _currentLane = 1;

            // Munculkan kembali pemain dan respawn ke checkpoint aktif
            foreach (var p in _hiddenPlayers)
            {
                if (p != null)
                {
                    p.SetActive(true);
                    PlayerRespawnSystem.KillAndRespawn(p);
                }
            }
            _hiddenPlayers.Clear();
        }

        /// <summary>
        /// Dipanggil saat mencapai garis finish lintasan babi.
        /// </summary>
        public void Finish()
        {
            if (!IsMounted) return;

            IsMounted = false;
            OnFinishReached?.Invoke();
            Debug.Log("[PigMountController] Finish tercapai! Pemain turun dari babi.");

            // Munculkan kembali pemain di samping babi
            for (int i = 0; i < _hiddenPlayers.Count; i++)
            {
                var p = _hiddenPlayers[i];
                if (p != null)
                {
                    p.SetActive(true);
                    p.transform.position = transform.position + new Vector3((i == 0 ? -1.5f : 1.5f), 0.5f, 0f);
                }
            }
            _hiddenPlayers.Clear();
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
