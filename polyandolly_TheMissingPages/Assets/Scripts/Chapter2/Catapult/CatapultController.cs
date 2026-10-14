using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter2.Catapult
{
    /// <summary>
    /// Kontroler Catapult Tempur Co-op:
    /// - Player 2: Mengemudikan maju/mundur & belok kiri/kanan.
    /// - Player 1: Memasukkan amunisi batu (Telekinesis) & menekan tembak (Tombol F / Fire).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CatapultController : MonoBehaviour
    {
        [Header("Player 2 - Driving Settings")]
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

            UpdatePromptUI();
        }

        private void Update()
        {
            HandlePlayer2Driving();
            HandlePlayer1Firing();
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
        /// Player 2: Kemudi Catapult (Maju, Mundur, Belok Kiri, Belok Kanan).
        /// Mendukung input WASD dan Tombol Panah.
        /// </summary>
        private void HandlePlayer2Driving()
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

            try
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveInput += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveInput -= 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) turnInput -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) turnInput += 1f;
            }
            catch { }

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
        /// Player 1: Menembak Catapult saat batu sudah terpasang.
        /// </summary>
        private void HandlePlayer1Firing()
        {
            if (IsLoaded && !_isFiring)
            {
                bool firePressed = false;

                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null)
                {
                    if (kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) firePressed = true;
                }

                try
                {
                    if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Fire1")) firePressed = true;
                }
                catch { }

                var pad = UnityEngine.InputSystem.Gamepad.all.Count > 0 ? UnityEngine.InputSystem.Gamepad.all[0] : UnityEngine.InputSystem.Gamepad.current;
                if (pad != null && (pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame)) firePressed = true;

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
            Debug.Log("[Catapult] Batu berhasil dipasang ke mangkuk ketapel! Tekan F untuk menembak.");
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
