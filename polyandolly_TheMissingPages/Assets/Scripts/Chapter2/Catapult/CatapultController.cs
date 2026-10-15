using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter2.Catapult
{
    /// <summary>
    /// Kontroler Catapult Tempur Co-op:
    /// - Player 1 (Poly): Mengendalikan / mengemudi maju/mundur & belok kiri/kanan.
    /// - Player 2 (Olly): Mengambil amunisi batu (Telekinesis), memasang ke soket mangkuk, & menembak (Tombol F / Space / Gamepad Fire / Pedal).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CatapultController : MonoBehaviour
    {
        [Header("Player 1 - Driving Settings")]
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float turnSpeed = 75f;
        [SerializeField] private float gravity = 20f;

        [Header("Catapult Arm & Socket")]
        [SerializeField] private Transform armPivot;
        [SerializeField] private Transform bucketSocket;
        [SerializeField] private float launchForce = 26f;
        [SerializeField] private float launchAngle = 35f;

        [Header("Visual Prompt")]
        [SerializeField] private GameObject readyToFirePrompt;

        [Header("Audio & Effects")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip loadSound;
        [SerializeField] private AudioClip launchSound;

        [Header("Events")]
        public UnityEvent OnBoulderLoaded;
        public UnityEvent OnBoulderFired;

        public bool IsLoaded => _currentLoadedBoulder != null;
        public bool IsFiring => _isFiring;

        private CharacterController _controller;
        private CatapultBoulder _currentLoadedBoulder;
        private bool _isFiring;
        private float _verticalVelocity;
        private Quaternion _armInitialRot;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (armPivot != null)
            {
                _armInitialRot = armPivot.localRotation;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            // Hubungkan Catapult_LaunchPedal (SlamButton) jika ada sebagai alternatif fisik menembak
            var pedal = GetComponentInChildren<PolyAndOlly.Puzzle.SlamButton>(true);
            if (pedal != null)
            {
                pedal.OnButtonPressed.RemoveListener(Fire);
                pedal.OnButtonPressed.AddListener(Fire);
            }

            UpdatePromptUI();
        }

        private void Update()
        {
            HandlePlayer1Driving();
            HandlePlayer2Firing();
            CheckBucketProximity();
        }

        private void CheckBucketProximity()
        {
            if (!IsLoaded && !_isFiring && bucketSocket != null)
            {
                Collider[] hits = Physics.OverlapSphere(bucketSocket.position, 2.0f);
                foreach (var hit in hits)
                {
                    var boulder = hit.GetComponent<CatapultBoulder>() ?? hit.GetComponentInParent<CatapultBoulder>();
                    if (boulder != null && boulder.State == BoulderState.Loose)
                    {
                        LoadBoulder(boulder);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Player 1: Kemudi Catapult (Maju, Mundur, Belok Kiri, Belok Kanan).
        /// Mendukung input Keyboard Player 1 (WASD / Panah) serta Gamepad 1 (Left Stick & D-Pad).
        /// </summary>
        private void HandlePlayer1Driving()
        {
            if (_isFiring) return; // Kunci kemudi sejenak saat melontarkan batu

            float moveInput = 0f;
            float turnInput = 0f;

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) turnInput -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) turnInput += 1f;
            }

            // Input Gamepad 1 (Player 1)
            var pad = UnityEngine.InputSystem.Gamepad.all.Count > 0 ? UnityEngine.InputSystem.Gamepad.all[0] : UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
            {
                float stickX = pad.leftStick.x.ReadValue();
                float stickY = pad.leftStick.y.ReadValue();
                if (Mathf.Abs(stickY) > 0.15f) moveInput += stickY;
                if (Mathf.Abs(stickX) > 0.15f) turnInput += stickX;

                if (pad.dpad.up.isPressed) moveInput += 1f;
                if (pad.dpad.down.isPressed) moveInput -= 1f;
                if (pad.dpad.left.isPressed) turnInput -= 1f;
                if (pad.dpad.right.isPressed) turnInput += 1f;
            }

            try
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveInput += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveInput -= 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) turnInput -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) turnInput += 1f;
            }
            catch { }

            moveInput = Mathf.Clamp(moveInput, -1f, 1f);
            turnInput = Mathf.Clamp(turnInput, -1f, 1f);

            // Rotasi belok
            if (Mathf.Abs(turnInput) > 0.05f)
            {
                transform.Rotate(0f, turnInput * turnSpeed * Time.deltaTime, 0f);
            }

            // Gerak Maju / Mundur
            Vector3 move = transform.forward * (moveInput * moveSpeed);

            if (_controller.isGrounded)
            {
                _verticalVelocity = -1f;
            }
            else
            {
                _verticalVelocity -= gravity * Time.deltaTime;
            }

            move.y = _verticalVelocity;
            _controller.Move(move * Time.deltaTime);
        }

        /// <summary>
        /// Player 2 (Olly): Menembak Catapult saat batu sudah terpasang.
        /// Mendukung input Keyboard Player 2 ([F], [Space], [Enter], [E], [RightShift], [KeypadEnter])
        /// serta Gamepad 2 (atau Gamepad 1 jika mode solo: RT, RB, Tombol A/B/X/Y).
        /// </summary>
        private void HandlePlayer2Firing()
        {
            if (IsLoaded && !_isFiring)
            {
                bool firePressed = false;

                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null)
                {
                    if (kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                        kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame ||
                        kb.numpadEnterKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame ||
                        kb.rightCtrlKey.wasPressedThisFrame)
                    {
                        firePressed = true;
                    }
                }

                try
                {
                    if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return) ||
                        Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) ||
                        Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetButtonDown("Fire1") ||
                        Input.GetButtonDown("Fire2"))
                    {
                        firePressed = true;
                    }
                }
                catch { }

                // Gamepad Player 2 (atau Gamepad 1 jika solo)
                UnityEngine.InputSystem.Gamepad pad2 = null;
                if (UnityEngine.InputSystem.Gamepad.all.Count > 1)
                {
                    pad2 = UnityEngine.InputSystem.Gamepad.all[1];
                }
                else if (UnityEngine.InputSystem.Gamepad.all.Count == 1)
                {
                    pad2 = UnityEngine.InputSystem.Gamepad.all[0];
                }
                else
                {
                    pad2 = UnityEngine.InputSystem.Gamepad.current;
                }

                if (pad2 != null)
                {
                    if (pad2.rightTrigger.wasPressedThisFrame || pad2.rightShoulder.wasPressedThisFrame ||
                        pad2.buttonEast.wasPressedThisFrame || pad2.buttonWest.wasPressedThisFrame ||
                        pad2.buttonNorth.wasPressedThisFrame || pad2.buttonSouth.wasPressedThisFrame)
                    {
                        firePressed = true;
                    }
                }

                if (firePressed)
                {
                    Fire();
                }
            }
        }

        /// <summary>
        /// Pasang batu ke mangkuk ketapel.
        /// </summary>
        public void LoadBoulder(CatapultBoulder boulder)
        {
            if (boulder == null || IsLoaded || _isFiring) return;

            // Jika sedang dipegang telekinesis Olly, lepaskan secara rapi
            var tk = Object.FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
            var boulderRb = boulder.GetComponent<Rigidbody>();
            if (tk != null && boulderRb != null && tk.TargetedRigidbody == boulderRb)
            {
                tk.NotifyObjectSnapped(boulderRb);
            }

            _currentLoadedBoulder = boulder;
            _currentLoadedBoulder.LoadIntoCatapult(bucketSocket != null ? bucketSocket : transform);

            if (loadSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(loadSound);
            }

            UpdatePromptUI();
            OnBoulderLoaded?.Invoke();
            Debug.Log("[Catapult] Batu amunisi berhasil dipasang ke mangkuk ketapel oleh Player 2 (Olly)! Player 2 dapat menembak (Tekan F/Space/RB atau injak pedal), sementara Player 1 (Poly) mengendalikan kemudi ketapel.");
        }

        /// <summary>
        /// Luncurkan batu dengan mengayunkan lengan ketapel.
        /// </summary>
        public void Fire()
        {
            if (!IsLoaded || _isFiring) return;

            StartCoroutine(FireSequenceRoutine());
        }

        private IEnumerator FireSequenceRoutine()
        {
            _isFiring = true;
            UpdatePromptUI();

            if (launchSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(launchSound);
            }

            // 1. Ayunkan lengan ketapel ke depan (Swing forward)
            float swingTime = 0.18f;
            float elapsed = 0f;
            Quaternion swingRot = _armInitialRot * Quaternion.Euler(-60f, 0f, 0f);

            while (elapsed < swingTime)
            {
                elapsed += Time.deltaTime;
                if (armPivot != null)
                {
                    armPivot.localRotation = Quaternion.Slerp(_armInitialRot, swingRot, elapsed / swingTime);
                }
                yield return null;
            }

            // 2. Lontarkan batu di puncak ayunan
            if (_currentLoadedBoulder != null)
            {
                // Hitung arah lontaran (maju + sudut elevasi)
                Vector3 launchDirection = Quaternion.AngleAxis(-launchAngle, transform.right) * transform.forward;
                Vector3 launchVel = launchDirection.normalized * launchForce;

                _currentLoadedBoulder.Launch(launchVel);
                _currentLoadedBoulder = null;
                OnBoulderFired?.Invoke();
            }

            yield return new WaitForSeconds(0.15f);

            // 3. Kembalikan lengan ke posisi semula secara halus
            float returnTime = 0.4f;
            elapsed = 0f;
            while (elapsed < returnTime)
            {
                elapsed += Time.deltaTime;
                if (armPivot != null)
                {
                    armPivot.localRotation = Quaternion.Slerp(swingRot, _armInitialRot, elapsed / returnTime);
                }
                yield return null;
            }

            if (armPivot != null)
            {
                armPivot.localRotation = _armInitialRot;
            }

            _isFiring = false;
            UpdatePromptUI();
        }

        private void UpdatePromptUI()
        {
            if (readyToFirePrompt != null)
            {
                readyToFirePrompt.SetActive(IsLoaded && !_isFiring);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Deteksi otomatis jika batu dimasukkan ke area mangkuk ketapel
            if (!IsLoaded && !_isFiring)
            {
                var boulder = other.GetComponent<CatapultBoulder>();
                if (boulder != null && boulder.State == BoulderState.Loose)
                {
                    LoadBoulder(boulder);
                }
            }
        }
    }
}
