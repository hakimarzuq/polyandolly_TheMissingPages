using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Player;

namespace Chapter2.Catapult
{
    /// <summary>
    /// Kontroler Catapult Tempur Co-op:
    /// - Player 1 (Poly): Harus NAIK ke kursi kemudi ketapel terlebih dahulu untuk mengendalikan.
    ///   Gerakan ketapel HANYA ke kiri dan kanan (sumbu X) menghadap ke Boss arena.
    /// - Player 2 (Olly): Mengambil amunisi batu (Telekinesis), memasang ke soket mangkuk (Snap),
    ///   dan menembak (Tombol F / Space / Gamepad Fire / Injak Pedal).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CatapultController : MonoBehaviour
    {
        [Header("Player 1 - Driver Station & Lateral Settings")]
        [Tooltip("Transform tempat Player 1 duduk / berdiri saat mengendalikan ketapel.")]
        [SerializeField] private Transform driverSeat;
        [Tooltip("Jarak deteksi Player 1 untuk naik ke kursi kemudi ketapel.")]
        [SerializeField] private float mountRadius = 2.5f;
        [Tooltip("Kecepatan geser ketapel ke kiri / kanan.")]
        [SerializeField] private float moveSpeed = 6.5f;
        [Tooltip("Batas minimum pergeseran sumbu X di arena.")]
        [SerializeField] private float minArenaX = -15f;
        [Tooltip("Batas maksimum pergeseran sumbu X di arena.")]
        [SerializeField] private float maxArenaX = 15f;

        [Header("Driver UI Prompt")]
        [SerializeField] private GameObject driverPromptBadge;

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
        [SerializeField] private AudioClip mountSound;

        [Header("Events")]
        public UnityEvent OnDriverMounted;
        public UnityEvent OnDriverDismounted;
        public UnityEvent OnBoulderLoaded;
        public UnityEvent OnBoulderFired;

        public bool IsDriverMounted => _isDriverMounted;
        public bool IsLoaded => _currentLoadedBoulder != null;
        public bool IsFiring => _isFiring;
        public Transform DriverSeat => driverSeat;

        private CharacterController _controller;
        private CatapultBoulder _currentLoadedBoulder;
        private bool _isFiring;
        private Quaternion _armInitialRot;
        private Vector3 _initialVehiclePos;
        private Quaternion _initialVehicleRot;

        // Driver State
        private bool _isDriverMounted = false;
        private BasePlayerController _mountedPlayer;
        private CharacterController _mountedPlayerCc;
        private Rigidbody _mountedPlayerRb;
        private TMPro.TextMeshPro _driverPromptTmp;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _initialVehiclePos = transform.position;
            _initialVehicleRot = transform.rotation;

            if (armPivot != null)
            {
                _armInitialRot = armPivot.localRotation;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            // Inisialisasi atau cari Driver Seat
            if (driverSeat == null)
            {
                var seat = transform.Find("Driver_Seat");
                if (seat != null)
                {
                    driverSeat = seat;
                }
                else
                {
                    GameObject seatObj = new GameObject("Driver_Seat");
                    seatObj.transform.SetParent(transform, false);
                    seatObj.transform.localPosition = new Vector3(0f, 0.75f, 0.65f);
                    driverSeat = seatObj.transform;
                }
            }

            // Inisialisasi Driver Prompt Badge
            SetupDriverPromptBadge();

            // Hubungkan Catapult_LaunchPedal (SlamButton) jika ada sebagai alternatif fisik menembak
            var pedal = GetComponentInChildren<PolyAndOlly.Puzzle.SlamButton>(true);
            if (pedal != null)
            {
                pedal.OnButtonPressed.RemoveListener(Fire);
                pedal.OnButtonPressed.AddListener(Fire);
            }

            UpdatePromptUI();
        }

        private void SetupDriverPromptBadge()
        {
            if (driverPromptBadge == null)
            {
                var existing = transform.Find("Driver_Prompt_Badge");
                if (existing != null)
                {
                    driverPromptBadge = existing.gameObject;
                }
                else
                {
                    var badgeObj = new GameObject("Driver_Prompt_Badge");
                    badgeObj.transform.SetParent(driverSeat != null ? driverSeat : transform, false);
                    badgeObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);

                    var tmp = badgeObj.AddComponent<TMPro.TextMeshPro>();
                    var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                    if (fontAsset != null) tmp.font = fontAsset;

                    tmp.text = "[X] / [E] KEMUDIKAN KETAPEL";
                    tmp.fontSize = 3.6f;
                    tmp.fontStyle = TMPro.FontStyles.Bold;
                    tmp.alignment = TMPro.TextAlignmentOptions.Center;
                    tmp.color = new Color(1f, 0.85f, 0.2f); // Kuning emas
                    tmp.rectTransform.sizeDelta = new Vector2(5.5f, 1.2f);

                    driverPromptBadge = badgeObj;
                }
            }

            if (driverPromptBadge != null)
            {
                _driverPromptTmp = driverPromptBadge.GetComponent<TMPro.TextMeshPro>() ?? driverPromptBadge.GetComponentInChildren<TMPro.TextMeshPro>();
                driverPromptBadge.SetActive(false);
            }
        }

        private void Update()
        {
            HandleMountingInteraction();

            if (_isDriverMounted)
            {
                HandlePlayer1LateralDriving();
            }

            HandlePlayer2Firing();
            CheckBucketProximity();
            UpdateDriverPromptUI();
        }

        private void OnDisable()
        {
            if (_isDriverMounted)
            {
                DismountDriver();
            }
        }

        private void OnDestroy()
        {
            if (_isDriverMounted)
            {
                DismountDriver();
            }
        }

        /// <summary>
        /// Mengelola interaksi Player 1 untuk naik (Mount) dan turun (Dismount) dari Catapult.
        /// </summary>
        private void HandleMountingInteraction()
        {
            var poly = FindPlayerPoly();

            if (!_isDriverMounted)
            {
                // Belum naik: Deteksi apakah Poly berada di dekat kursi kemudi
                if (poly == null) return;

                Vector3 seatPos = driverSeat != null ? driverSeat.position : transform.position;
                float dist = Vector3.Distance(seatPos, poly.transform.position);

                if (dist <= mountRadius)
                {
                    // Tampilkan prompt naik
                    if (driverPromptBadge != null)
                    {
                        if (!driverPromptBadge.activeSelf) driverPromptBadge.SetActive(true);
                        if (_driverPromptTmp != null)
                        {
                            _driverPromptTmp.text = "[X] / [E] KEMUDIKAN KETAPEL";
                            _driverPromptTmp.color = new Color(1f, 0.85f, 0.2f);
                        }
                    }

                    // Cek tombol naik: [X] / [A] pada Gamepad, atau [E] / [Enter] / [X] pada keyboard
                    bool mountPressed = false;
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    if (kb != null && (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame))
                    {
                        mountPressed = true;
                    }

                    foreach (var pad in UnityEngine.InputSystem.Gamepad.all)
                    {
                        if (pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
                        {
                            mountPressed = true;
                            break;
                        }
                    }

                    if (!mountPressed && UnityEngine.InputSystem.Gamepad.current != null)
                    {
                        if (UnityEngine.InputSystem.Gamepad.current.buttonWest.wasPressedThisFrame || UnityEngine.InputSystem.Gamepad.current.buttonSouth.wasPressedThisFrame)
                        {
                            mountPressed = true;
                        }
                    }

                    try
                    {
                        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.X))
                        {
                            mountPressed = true;
                        }
                    }
                    catch { }

                    if (mountPressed)
                    {
                        MountDriver(poly);
                    }
                }
                else
                {
                    if (driverPromptBadge != null && driverPromptBadge.activeSelf)
                    {
                        driverPromptBadge.SetActive(false);
                    }
                }
            }
            else
            {
                // Sedang mengemudi: Tampilkan petunjuk kontrol & cek tombol turun
                if (driverPromptBadge != null)
                {
                    if (!driverPromptBadge.activeSelf) driverPromptBadge.SetActive(true);
                    if (_driverPromptTmp != null)
                    {
                        _driverPromptTmp.text = "[A]/[D] GESER KIRI-KANAN\n[X] / [B] / [E] TURUN";
                        _driverPromptTmp.color = new Color(0.2f, 1f, 0.8f);
                    }
                }

                // Cek tombol turun: [X], [B], [E], [Space] pada gamepad/keyboard
                bool dismountPressed = false;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame))
                {
                    dismountPressed = true;
                }

                foreach (var pad in UnityEngine.InputSystem.Gamepad.all)
                {
                    if (pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
                    {
                        dismountPressed = true;
                        break;
                    }
                }

                if (!dismountPressed && UnityEngine.InputSystem.Gamepad.current != null)
                {
                    if (UnityEngine.InputSystem.Gamepad.current.buttonWest.wasPressedThisFrame || UnityEngine.InputSystem.Gamepad.current.buttonEast.wasPressedThisFrame || UnityEngine.InputSystem.Gamepad.current.buttonSouth.wasPressedThisFrame)
                    {
                        dismountPressed = true;
                    }
                }

                try
                {
                    if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.X))
                    {
                        dismountPressed = true;
                    }
                }
                catch { }

                if (dismountPressed)
                {
                    DismountDriver();
                }
            }
        }

        /// <summary>
        /// Player 1 (Poly) menaiki kursi kemudi Catapult.
        /// </summary>
        public void MountDriver(BasePlayerController player)
        {
            if (_isDriverMounted || player == null) return;

            _mountedPlayer = player;
            _mountedPlayerCc = player.GetComponent<CharacterController>();
            _mountedPlayerRb = player.GetComponent<Rigidbody>();

            // Nonaktifkan kontrol jalan kaki normal agar Poly tidak lari sendiri
            _mountedPlayer.SetInputActive(false);
            _mountedPlayer.IsMovementLocked = true;

            if (_mountedPlayerCc != null) _mountedPlayerCc.enabled = false;
            if (_mountedPlayerRb != null)
            {
                _mountedPlayerRb.linearVelocity = Vector3.zero;
                _mountedPlayerRb.angularVelocity = Vector3.zero;
                _mountedPlayerRb.isKinematic = true;
            }

            // Pasang avatar Poly tepat di atas kursi kemudi
            _mountedPlayer.transform.SetParent(driverSeat != null ? driverSeat : transform);
            _mountedPlayer.transform.localPosition = Vector3.zero;
            _mountedPlayer.transform.localRotation = Quaternion.identity;

            _isDriverMounted = true;

            if (mountSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(mountSound);
            }

            OnDriverMounted?.Invoke();
            Debug.Log("<color=green>[CatapultController]</color> Player 1 (Poly) NAIK ke kemudi Catapult! Gunakan [A]/[D] untuk menggeser ke kiri dan kanan.");
        }

        /// <summary>
        /// Player 1 (Poly) turun dari kursi kemudi Catapult.
        /// </summary>
        public void DismountDriver()
        {
            if (!_isDriverMounted || _mountedPlayer == null) return;

            // Lepas keterikatan parent
            _mountedPlayer.transform.SetParent(null);

            // Turunkan pemain dengan aman di sebelah kiri ketapel
            Vector3 dropPos = transform.position - transform.right * 2.2f;
            dropPos.y = _initialVehiclePos.y;
            _mountedPlayer.transform.position = dropPos;
            _mountedPlayer.transform.rotation = transform.rotation;

            // Aktifkan kembali fisika dan kontrol pemain
            if (_mountedPlayerCc != null) _mountedPlayerCc.enabled = true;
            if (_mountedPlayerRb != null)
            {
                _mountedPlayerRb.isKinematic = false;
                _mountedPlayerRb.linearVelocity = Vector3.zero;
            }

            _mountedPlayer.IsMovementLocked = false;
            _mountedPlayer.SetInputActive(true);

            _mountedPlayer = null;
            _mountedPlayerCc = null;
            _mountedPlayerRb = null;
            _isDriverMounted = false;

            OnDriverDismounted?.Invoke();
            Debug.Log("<color=yellow>[CatapultController]</color> Player 1 (Poly) TURUN dari kemudi Catapult.");
        }

        /// <summary>
        /// Player 1 menggeser Catapult HANYA ke KIRI dan KANAN (Sumbu X).
        /// Gerakan maju/mundur dan rotasi sengaja dinonaktifkan sesuai desain battle arena.
        /// </summary>
        private void HandlePlayer1LateralDriving()
        {
            if (_isFiring) return; // Kunci gerakan sejenak saat melontarkan batu

            float horizontalInput = 0f;

            // Input Keyboard Player 1 (A = Kiri, D = Kanan)
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) horizontalInput -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) horizontalInput += 1f;
            }

            // Input Gamepad 1 (Left Stick X & D-Pad Left/Right)
            var pad = UnityEngine.InputSystem.Gamepad.all.Count > 0 ? UnityEngine.InputSystem.Gamepad.all[0] : UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
            {
                float stickX = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.15f) horizontalInput += stickX;

                if (pad.dpad.left.isPressed) horizontalInput -= 1f;
                if (pad.dpad.right.isPressed) horizontalInput += 1f;
            }

            try
            {
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) horizontalInput -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) horizontalInput += 1f;
            }
            catch { }

            horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);

            // Eksekusi pergerakan murni lateral (Kiri - Kanan)
            if (Mathf.Abs(horizontalInput) > 0.02f)
            {
                Vector3 currentPos = transform.position;
                float newX = currentPos.x + (horizontalInput * moveSpeed * Time.deltaTime);
                newX = Mathf.Clamp(newX, minArenaX, maxArenaX);

                Vector3 targetPos = new Vector3(newX, _initialVehiclePos.y, _initialVehiclePos.z);

                if (_controller != null && _controller.enabled)
                {
                    Vector3 delta = targetPos - currentPos;
                    _controller.Move(delta);
                    // Kunci Y dan Z agar tidak pernah melenceng dari garis tempur
                    transform.position = new Vector3(Mathf.Clamp(transform.position.x, minArenaX, maxArenaX), _initialVehiclePos.y, _initialVehiclePos.z);
                }
                else
                {
                    transform.position = targetPos;
                }
            }
            else
            {
                // Jaga posisi stabil di garis arena saat diam
                transform.position = new Vector3(transform.position.x, _initialVehiclePos.y, _initialVehiclePos.z);
            }

            // Kunci rotasi selalu menghadap lurus ke depan (Boss Scarecrow)
            transform.rotation = _initialVehicleRot;
        }

        private void UpdateDriverPromptUI()
        {
            if (driverPromptBadge != null && driverPromptBadge.activeSelf)
            {
                var cam = Camera.main ?? Camera.current;
                if (cam != null)
                {
                    driverPromptBadge.transform.rotation = Quaternion.LookRotation(driverPromptBadge.transform.position - cam.transform.position);
                }
            }
        }

        private BasePlayerController FindPlayerPoly()
        {
            var poly = Object.FindFirstObjectByType<PolyController>();
            if (poly != null) return poly;

            var allPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allPlayers.Length; i++)
            {
                if (allPlayers[i] != null && allPlayers[i].Type == PlayerType.Poly)
                {
                    return allPlayers[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Player 2 (Olly): Menembak Catapult saat amunisi batu sudah terpasang di mangkuk.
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
        /// Pasang amunisi batu ke mangkuk ketapel.
        /// </summary>
        public void LoadBoulder(CatapultBoulder boulder)
        {
            if (boulder == null || IsLoaded || _isFiring) return;

            // Jika sedang dipegang telekinesis Olly, lepaskan secara rapi
            var tk = Object.FindAnyObjectByType<OllyTelekinesis>();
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
            // 1. Deteksi otomatis jika batu dimasukkan ke area mangkuk ketapel
            if (!IsLoaded && !_isFiring)
            {
                var boulder = other.GetComponent<CatapultBoulder>();
                if (boulder != null && boulder.State == BoulderState.Loose)
                {
                    LoadBoulder(boulder);
                    return;
                }
            }

            // 2. Jika Player 1 melompat / mendarat langsung ke platform kursi kemudi
            if (!_isDriverMounted)
            {
                var bpc = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
                if (bpc != null && bpc.Type == PlayerType.Poly)
                {
                    // Pastikan pemain berada di area platform atas kursi kemudi
                    Vector3 seatPos = driverSeat != null ? driverSeat.position : transform.position;
                    if (Vector3.Distance(other.transform.position, seatPos) <= mountRadius * 0.7f)
                    {
                        MountDriver(bpc);
                    }
                }
            }
        }
    }
}
