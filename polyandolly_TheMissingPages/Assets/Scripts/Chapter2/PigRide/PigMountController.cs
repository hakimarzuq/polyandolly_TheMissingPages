using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Chapter1.Common;
using PolyAndOlly.Player;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Kontroler mengendarai babi ala Subway Surfers (Co-op 2 Player / Solo).
    /// - Player 1: Mengendalikan belok / ganti 3 jalur (Kiri, Tengah, Kanan).
    /// - Player 2: Mengendalikan lompat (Jump).
    /// - Mendukung Gamepad (D-Pad, Stick, Tombol A/Y/B) dan Keyboard (A/D/Panah/Space).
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

        public bool IsSoloOrDeveloperMode
        {
            get
            {
                if (PolyAndOlly.Core.DeveloperModeManager.IsDeveloperModeActive) return true;
                return Gamepad.all.Count <= 1;
            }
        }

        private GUIStyle _hudStyle;

        private void OnGUI()
        {
            if (!IsMounted) return;

            float width = 560f;
            float height = 40f;
            float x = (Screen.width - width) * 0.5f;
            float y = 20f;

            if (_hudStyle == null)
            {
                _hudStyle = new GUIStyle(GUI.skin.box);
                _hudStyle.alignment = TextAnchor.MiddleCenter;
                _hudStyle.fontSize = 15;
                _hudStyle.fontStyle = FontStyle.Bold;
                _hudStyle.normal.textColor = Color.white;
            }

            if (IsSoloOrDeveloperMode)
            {
                GUI.Box(new Rect(x, y, width, height), "🎮 SOLO / DEV MODE: [Stick/D-Pad] Ganti Jalur | [A / Space] Lompat", _hudStyle);
            }
            else
            {
                GUI.Box(new Rect(x, y, width, height), "🎮 CO-OP MODE: P1 (Poly) [Stick] Ganti Jalur | P2 (Olly) [A] Lompat", _hudStyle);
            }
        }

        /// <summary>
        /// Player 1: Ganti Jalur (Kiri / Kanan).
        /// Pada Solo/Dev Mode: Dapat dikendalikan oleh gamepad manapun atau keyboard.
        /// Pada Co-op Mode: Khusus dikendalikan oleh Player 1 (Gamepad 1 / WASD).
        /// </summary>
        private void HandlePlayer1Input()
        {
            bool left = false;
            bool right = false;

            if (IsSoloOrDeveloperMode)
            {
                // Solo / Dev Mode: Semua input kemudi diterima
                if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) left = true;
                if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) right = true;

                if (Gamepad.current != null)
                {
                    if (Gamepad.current.dpad.left.wasPressedThisFrame || Gamepad.current.leftStick.left.wasPressedThisFrame) left = true;
                    if (Gamepad.current.dpad.right.wasPressedThisFrame || Gamepad.current.leftStick.right.wasPressedThisFrame) right = true;
                }

                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var pad = Gamepad.all[i];
                    if (pad != null)
                    {
                        if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) left = true;
                        if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) right = true;
                    }
                }
            }
            else
            {
                // Normal Co-op: Khusus Player 1
                if (Input.GetKeyDown(KeyCode.A)) left = true;
                if (Input.GetKeyDown(KeyCode.D)) right = true;

                if (Gamepad.all.Count > 0 && Gamepad.all[0] != null)
                {
                    var p1Pad = Gamepad.all[0];
                    if (p1Pad.dpad.left.wasPressedThisFrame || p1Pad.leftStick.left.wasPressedThisFrame) left = true;
                    if (p1Pad.dpad.right.wasPressedThisFrame || p1Pad.leftStick.right.wasPressedThisFrame) right = true;
                }
            }

            if (left)
            {
                ChangeLane(-1);
            }
            else if (right)
            {
                ChangeLane(1);
            }
        }

        /// <summary>
        /// Player 2: Lompat (Jump).
        /// Pada Solo/Dev Mode: Dapat dikendalikan oleh pemain yang sama (Gamepad A / Space / W).
        /// Pada Co-op Mode: Khusus dikendalikan oleh Player 2 (Gamepad 2 / Panah Atas / Space).
        /// </summary>
        private void HandlePlayer2Input()
        {
            if (_controller.isGrounded)
            {
                _verticalVelocity = -1f;
                bool jump = false;

                if (IsSoloOrDeveloperMode)
                {
                    // Solo / Dev Mode: Input lompat diterima dari controller atau keyboard manapun
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) jump = true;

                    if (Gamepad.current != null)
                    {
                        if (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.buttonNorth.wasPressedThisFrame || Gamepad.current.buttonEast.wasPressedThisFrame)
                        {
                            jump = true;
                        }
                    }

                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        var pad = Gamepad.all[i];
                        if (pad != null)
                        {
                            if (pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)
                            {
                                jump = true;
                            }
                        }
                    }
                }
                else
                {
                    // Normal Co-op: Khusus Player 2
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) jump = true;

                    if (Gamepad.all.Count > 1 && Gamepad.all[1] != null)
                    {
                        var p2Pad = Gamepad.all[1];
                        if (p2Pad.buttonSouth.wasPressedThisFrame || p2Pad.buttonNorth.wasPressedThisFrame || p2Pad.buttonEast.wasPressedThisFrame)
                        {
                            jump = true;
                        }
                    }
                }

                if (jump)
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

            // Perbarui posisi player tersembunyi agar kamera split-screen tetap mengikuti babi
            for (int i = 0; i < _hiddenPlayers.Count; i++)
            {
                if (_hiddenPlayers[i] != null)
                {
                    _hiddenPlayers[i].transform.position = transform.position;
                }
            }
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
                        // Matikan input dan pergerakan pemain
                        var bpc = p.GetComponent<BasePlayerController>();
                        if (bpc != null) bpc.SetInputActive(false);

                        var cc = p.GetComponent<CharacterController>();
                        if (cc != null) cc.enabled = false;

                        var rb = p.GetComponent<Rigidbody>();
                        if (rb != null)
                        {
                            rb.isKinematic = true;
                            rb.useGravity = false;
                        }

                        // Sembunyikan visual dan matikan collider
                        var renderers = p.GetComponentsInChildren<Renderer>(true);
                        foreach (var rend in renderers) rend.enabled = false;

                        var colliders = p.GetComponentsInChildren<Collider>(true);
                        foreach (var col in colliders) col.enabled = false;

                        // Parent ke babi agar kamera split-screen otomatis mengikuti babi dengan sempurna
                        p.transform.SetParent(transform, true);
                        p.transform.localPosition = new Vector3(0f, 1.2f, 0f);

                        _hiddenPlayers.Add(p);
                    }
                }
            }

            PlaySound(mountSound);
            OnRideStarted?.Invoke();
            Debug.Log("<color=green>[PigMountController]</color> Balapan Babi dimulai! Pemain berhasil menaiki babi.");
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

            RestorePlayers(transform.position, true);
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

            RestorePlayers(transform.position, false);
        }

        private void RestorePlayers(Vector3 spawnCenter, bool respawnViaCheckpoint)
        {
            for (int i = 0; i < _hiddenPlayers.Count; i++)
            {
                var p = _hiddenPlayers[i];
                if (p != null)
                {
                    p.transform.SetParent(null, true);
                    p.SetActive(true);

                    var renderers = p.GetComponentsInChildren<Renderer>(true);
                    foreach (var rend in renderers) rend.enabled = true;

                    var colliders = p.GetComponentsInChildren<Collider>(true);
                    foreach (var col in colliders) col.enabled = true;

                    var bpc = p.GetComponent<BasePlayerController>();
                    if (bpc != null) bpc.SetInputActive(true);

                    var cc = p.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = true;

                    var rb = p.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                        rb.useGravity = true;
                    }

                    if (respawnViaCheckpoint)
                    {
                        PlayerRespawnSystem.KillAndRespawn(p);
                    }
                    else
                    {
                        p.transform.position = spawnCenter + new Vector3((i == 0 ? -1.5f : 1.5f), 0.2f, 0f);
                    }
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
