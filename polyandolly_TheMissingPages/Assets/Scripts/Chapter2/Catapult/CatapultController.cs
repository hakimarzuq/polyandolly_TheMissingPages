using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Player;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace Chapter2.Catapult
{
    /// <summary>
    /// Kontroler Catapult Tempur Co-op:
    /// - Player 1 (Poly): Harus NAIK ke kursi kemudi ketapel terlebih dahulu untuk mengendalikan.
    ///   Gerakan ketapel HANYA ke kiri dan kanan (sumbu X) menghadap ke Boss arena.
    /// - Player 2 (Olly): Mengambil amunisi batu (Telekinesis), memasang ke soket mangkuk (Snap),
    ///   dan menembak (Tombol F / Gamepad RB).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CatapultController : MonoBehaviour
    {
        [Header("Player 1 - Driver Station & Lateral Settings")]
        [Tooltip("Transform tempat Player 1 duduk / berdiri saat mengendalikan ketapel.")]
        [SerializeField] private Transform driverSeat;
        [Tooltip("Jarak deteksi pemain untuk naik ke kursi kemudi ketapel.")]
        [SerializeField] private float mountRadius = 4.5f;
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
        [SerializeField] private float launchForce = 72f;
        [SerializeField] private float launchAngle = 7f;

        [Header("Aiming Elevation & Arm Movement (W / S)")]
        [Tooltip("Sudut rotasi arm minimum (posisi arm terendah/istirahat).")]
        [SerializeField] private float minArmAngle = 0f;
        [Tooltip("Sudut rotasi arm maksimum (posisi arm terangkat tinggi ke atas).")]
        [SerializeField] private float maxArmAngle = 28f;
        [Tooltip("Kecepatan penyesuaian elevasi lengan saat menekan tombol W / S.")]
        [SerializeField] private float armElevationSpeed = 1.6f;
        [Tooltip("Gaya lontar minimum (jangkauan dekat untuk musuh depan).")]
        [SerializeField] private float minLaunchForce = 62f;
        [Tooltip("Gaya lontar maksimum (jangkauan jauh untuk musuh belakang).")]
        [SerializeField] private float maxLaunchForce = 82f;
        [Tooltip("Sudut elevasi minimum (lintasan rendah dan cepat).")]
        [SerializeField] private float minLaunchAngle = 5f;
        [Tooltip("Sudut elevasi maksimum (lintasan tinggi dan cepat).")]
        [SerializeField] private float maxLaunchAngle = 15f;

        [Header("Trajectory Prediction (Aiming Arc)")]
        [Tooltip("LineRenderer untuk menggambar garis kurva prediksi lintasan batu.")]
        [SerializeField] private LineRenderer trajectoryLine;
        [Tooltip("Marker target pendaratan di tanah.")]
        [SerializeField] private GameObject landingMarker;
        [SerializeField] private bool showTrajectoryLine = true;
        [SerializeField] private int trajectoryResolution = 36;
        [SerializeField] private float trajectoryTimeStep = 0.08f;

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
        public BasePlayerController MountedPlayer => _mountedPlayer;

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
        private InteractableUI _driverMountInteractUI;
        private float _currentArmElevation = 0f;
        private float _mountCooldownUntil = -1f;
        private float _dismountCooldownUntil = -1f;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _initialVehiclePos = transform.position;
            _initialVehicleRot = transform.rotation;

            if (mountRadius < 4.5f)
            {
                mountRadius = 4.5f;
            }

            if (launchForce < 58f)
            {
                launchForce = 72f;
                launchAngle = 7f;
            }

            _currentArmElevation = Mathf.Clamp01(Mathf.InverseLerp(minLaunchForce, maxLaunchForce, launchForce));

            if (armPivot != null)
            {
                _armInitialRot = armPivot.localRotation;
                float initAngle = Mathf.Lerp(minArmAngle, maxArmAngle, _currentArmElevation);
                armPivot.localRotation = _armInitialRot * Quaternion.Euler(initAngle, 0f, 0f);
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

            // Inisialisasi LineRenderer & Marker Trajectory Busur Pelontar (Arch & Target yang diperbesar)
            SetupTrajectoryLineIfMissing();

            // Hapus tombol launch pedal fisik (SlamButton) jika ada pada ketapel sesuai permintaan
            var existingPedals = GetComponentsInChildren<PolyAndOlly.Puzzle.SlamButton>(true);
            foreach (var p in existingPedals)
            {
                if (p != null)
                {
                    p.gameObject.SetActive(false);
                    Destroy(p.gameObject);
                }
            }
            var pedalTransform = transform.Find("Catapult_LaunchPedal");
            if (pedalTransform != null)
            {
                pedalTransform.gameObject.SetActive(false);
                Destroy(pedalTransform.gameObject);
            }

            UpdatePromptUI();
        }

        private void SetupDriverPromptBadge()
        {
            // 1. Mount prompt via modern InteractableUI (attached directly to Catapult vehicle root, gold capsule badge)
            _driverMountInteractUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, "Naik Kemudi", mountRadius);
            if (_driverMountInteractUI != null)
            {
                _driverMountInteractUI.TargetPlayer = PromptTargetPlayer.Anyone;
                _driverMountInteractUI.MaxDistance = mountRadius;
                _driverMountInteractUI.PromptOffset = new Vector3(0f, 2.4f, 0f);
            }

            // 2. Hide old 3D text badge if exists
            if (driverPromptBadge != null)
            {
                driverPromptBadge.SetActive(false);
            }
        }

        private void Update()
        {
            HandleMountingInteraction();

            if (_isDriverMounted)
            {
                HandlePlayer1LateralDriving();
                HandlePlayer1ArchElevation();
                HandlePlayer1Firing();
            }

            UpdateDriverPromptUI();
            UpdateTrajectoryArc();
        }

        private void LateUpdate()
        {
            // Snap Poly 1:1 sempurna di atas kursi kemudi setiap frame agar pergerakannya identik dengan ketapel
            if (_isDriverMounted && _mountedPlayer != null)
            {
                Transform seat = driverSeat != null ? driverSeat : transform;
                _mountedPlayer.transform.position = seat.position;
                _mountedPlayer.transform.rotation = seat.rotation;

                // Pastikan animasi berjalan / berlari Poly tetap mati selama mengemudi agar tidak jalan di tempat
                var anim = _mountedPlayer.GetComponent<Animator>() ?? _mountedPlayer.GetComponentInChildren<Animator>();
                if (anim != null && anim.runtimeAnimatorController != null)
                {
                    SetAnimatorParamSafe(anim, "IsWalking", false);
                    SetAnimatorParamSafe(anim, "IsSprinting", false);
                    SetAnimatorParamSafe(anim, "Speed", 0f);
                }
            }

            // Snap batu yang sudah dimuat 1:1 sempurna di mangkuk pelontar setiap frame agar gerakannya identik dengan ketapel
            if (_currentLoadedBoulder != null && _currentLoadedBoulder.State == BoulderState.Loaded && !_isFiring)
            {
                Transform socket = bucketSocket != null ? bucketSocket : transform;
                _currentLoadedBoulder.transform.position = socket.position;
                _currentLoadedBoulder.transform.rotation = socket.rotation;
            }
        }

        private void OnEnable()
        {
            Chapter1.Common.PlayerRespawnSystem.OnPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            Chapter1.Common.PlayerRespawnSystem.OnPlayerRespawned -= HandlePlayerRespawned;
            if (VehicleOperatingHUD.HasInstance)
            {
                VehicleOperatingHUD.Instance.HideHUD();
            }
            if (_isDriverMounted)
            {
                DismountDriver();
            }
        }

        private void HandlePlayerRespawned(GameObject respawnedObj)
        {
            // Jika Poly mati saat mengendarai ketapel, otomatis lepaskan dari kemudi
            if (_isDriverMounted && _mountedPlayer != null)
            {
                if (respawnedObj == _mountedPlayer.gameObject || respawnedObj.GetComponent<BasePlayerController>() == _mountedPlayer)
                {
                    Debug.Log("<color=orange>[CatapultController]</color> Poly mati dan respawn! Otomatis keluar dari kemudi ketapel.");
                    DismountDriver(true);
                }
            }
        }

        private void OnDestroy()
        {
            Chapter1.Common.PlayerRespawnSystem.OnPlayerRespawned -= HandlePlayerRespawned;
            if (VehicleOperatingHUD.HasInstance)
            {
                VehicleOperatingHUD.Instance.HideHUD();
            }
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
            BasePlayerController candidate = _isDriverMounted ? _mountedPlayer : FindPlayerPoly();
            // Fallback: Jika Poly tidak ada (misal Solo Mode Olly), gunakan karakter aktif yang ada di dekat ketapel
            if (candidate == null)
            {
                var allPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
                foreach (var p in allPlayers)
                {
                    if (p != null && Vector3.Distance(transform.position, p.transform.position) <= mountRadius)
                    {
                        candidate = p;
                        break;
                    }
                }
            }
            if (candidate == null) return;

            Vector3 seatPos = driverSeat != null ? driverSeat.position : transform.position;
            Vector3 vehiclePos = transform.position;

            Vector3 candFlat = new Vector3(candidate.transform.position.x, 0f, candidate.transform.position.z);
            Vector3 seatFlat = new Vector3(seatPos.x, 0f, seatPos.z);
            Vector3 vehicleFlat = new Vector3(vehiclePos.x, 0f, vehiclePos.z);

            float distToSeat = Vector3.Distance(seatFlat, candFlat);
            float distToVehicle = Vector3.Distance(vehicleFlat, candFlat);
            float horizDist = Mathf.Min(distToSeat, distToVehicle);

            float vertDist = Mathf.Abs(transform.position.y - candidate.transform.position.y);

            if (!_isDriverMounted)
            {
                // Belum naik: Deteksi apakah pemain berada di platform atau dekat sasis/kursi kemudi
                if (horizDist <= mountRadius && vertDist <= 3.5f)
                {
                    bool mountPressed = false;

                    // 1. Cek via sistem terpusat PlayerActionMapping
                    InputSourceType src = candidate.GetEffectiveInputSource();
                    UnityEngine.InputSystem.Gamepad assignedPad = candidate.GetEffectiveGamepad();
                    if (PlayerActionMapping.IsInteractPressed(src, assignedPad))
                    {
                        mountPressed = true;
                    }

                    // 2. Fallback komprehensif New Input System & Legacy Input
                    if (!mountPressed)
                    {
                        var kb = UnityEngine.InputSystem.Keyboard.current;
                        if (kb != null)
                        {
                            if (kb.eKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame)
                            {
                                mountPressed = true;
                            }
                        }

                        // Cek seluruh gamepad yang terhubung jika gamepad spesifik tidak terdaftar
                        for (int i = 0; i < UnityEngine.InputSystem.Gamepad.all.Count; i++)
                        {
                            var pad = UnityEngine.InputSystem.Gamepad.all[i];
                            if (pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
                            {
                                mountPressed = true;
                                break;
                            }
                        }

                        try
                        {
                            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.F))
                            {
                                mountPressed = true;
                            }
                        }
                        catch { }
                    }

                    if (mountPressed && Time.time >= _mountCooldownUntil)
                    {
                        MountDriver(candidate);
                    }
                }
            }
            else
            {
                // Cek tombol turun: [X], [E] pada keyboard / gamepad (hanya jika cooldown dismount selesai)
                if (Time.time < _dismountCooldownUntil) return;

                bool dismountPressed = false;
                InputSourceType src = candidate.GetEffectiveInputSource();
                UnityEngine.InputSystem.Gamepad assignedPad = candidate.GetEffectiveGamepad();
                if (PlayerActionMapping.IsInteractPressed(src, assignedPad))
                {
                    dismountPressed = true;
                }

                if (!dismountPressed)
                {
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    if (kb != null && (kb.xKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame))
                    {
                        dismountPressed = true;
                    }

                    for (int i = 0; i < UnityEngine.InputSystem.Gamepad.all.Count; i++)
                    {
                        var pad = UnityEngine.InputSystem.Gamepad.all[i];
                        if (pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame))
                        {
                            dismountPressed = true;
                            break;
                        }
                    }

                    try
                    {
                        if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F))
                        {
                            dismountPressed = true;
                        }
                    }
                    catch { }
                }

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

            // Nonaktifkan kontrol jalan kaki normal pemain tetapi biarkan script membaca input kamera
            _mountedPlayer.IsMountedVehicle = true;
            _mountedPlayer.IsMovementLocked = true;
            _mountedPlayer.SetInputActive(false);
            _mountedPlayer.SetMoveInput(Vector2.zero);
            _mountedPlayer.SetSprintInput(false);

            // Pastikan animasi berjalan / berlari Poly segera mati agar tidak jalan di tempat
            var anim = _mountedPlayer.GetComponent<Animator>() ?? _mountedPlayer.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                try { anim.SetBool("IsWalking", false); } catch {}
                try { anim.SetBool("IsSprinting", false); } catch {}
                try { anim.SetFloat("Speed", 0f); } catch {}
            }

            if (_mountedPlayerCc != null) _mountedPlayerCc.enabled = false;
            if (_mountedPlayerRb != null)
            {
                _mountedPlayerRb.linearVelocity = Vector3.zero;
                _mountedPlayerRb.angularVelocity = Vector3.zero;
                _mountedPlayerRb.isKinematic = true;
                _mountedPlayerRb.useGravity = false;
            }

            // Nonaktifkan collider pemain agar tidak bentrok dengan collider catapult
            var colliders = _mountedPlayer.GetComponentsInChildren<Collider>(true);
            foreach (var col in colliders) col.enabled = false;

            // Pasang avatar Poly tepat di atas kursi kemudi
            Transform seat = driverSeat != null ? driverSeat : transform;
            _mountedPlayer.transform.SetParent(seat, true);
            _mountedPlayer.transform.position = seat.position;
            _mountedPlayer.transform.rotation = seat.rotation;

            _isDriverMounted = true;
            _dismountCooldownUntil = Time.time + 0.6f;

            if (mountSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(mountSound);
            }

            OnDriverMounted?.Invoke();
            Debug.Log("<color=green>[CatapultController]</color> Player 1 (Poly) NAIK ke kemudi Catapult! [A]/[D] Geser Ketapel, [W]/[S] Naik-Turunkan Arm Catapult.");
        }

        /// <summary>
        /// Player 1 (Poly) turun dari kursi kemudi Catapult.
        /// </summary>
        public void DismountDriver(bool isDeathRespawn = false)
        {
            if (!_isDriverMounted || _mountedPlayer == null) return;

            BasePlayerController player = _mountedPlayer;
            CharacterController playerCc = _mountedPlayerCc;
            Rigidbody playerRb = _mountedPlayerRb;

            _mountedPlayer = null;
            _mountedPlayerCc = null;
            _mountedPlayerRb = null;
            _isDriverMounted = false;
            _mountCooldownUntil = Time.time + 1.2f;

            // Lepas keterikatan parent
            player.transform.SetParent(null, true);

            if (!isDeathRespawn)
            {
                // Turunkan pemain dengan aman di sebelah kiri ketapel jika turun manual normal
                Vector3 dropPos = transform.position - transform.right * 2.2f;
                dropPos.y = _initialVehiclePos.y;
                player.transform.position = dropPos;
                player.transform.rotation = transform.rotation;
            }

            // Aktifkan kembali collider pemain
            var colliders = player.GetComponentsInChildren<Collider>(true);
            foreach (var col in colliders) col.enabled = true;

            // Aktifkan kembali fisika dan kontrol pemain
            if (playerCc != null) playerCc.enabled = true;
            if (playerRb != null)
            {
                playerRb.isKinematic = false;
                playerRb.useGravity = true;
                playerRb.linearVelocity = Vector3.zero;
            }

            player.enabled = true;
            player.IsMountedVehicle = false;
            player.IsMovementLocked = false;
            player.SetInputActive(true);

            if (VehicleOperatingHUD.HasInstance)
            {
                VehicleOperatingHUD.Instance.HideHUD();
            }
            OnDriverDismounted?.Invoke();
            Debug.Log("<color=yellow>[CatapultController]</color> Player 1 (Poly) TURUN dari kemudi Catapult.");
        }

        /// <summary>
        /// Player 1 menggeser Catapult HANYA ke KIRI dan KANAN (Sumbu X).
        /// Gerakan maju/mundur dan rotasi sengaja dinonaktifkan sesuai desain battle arena.
        /// HANYA input Player 1 (Poly: A/D & Gamepad 1) yang menggerakkan ketapel!
        /// </summary>
        private void HandlePlayer1LateralDriving()
        {
            if (_isFiring) return; // Kunci gerakan sejenak saat melontarkan batu

            float horizontalInput = 0f;

            // Input Keyboard: A = Kiri, D = Kanan. Arrow keys untuk Keyboard Profile 2
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed) horizontalInput -= 1f;
                if (kb.dKey.isPressed) horizontalInput += 1f;
                if (_mountedPlayer != null && _mountedPlayer.GetEffectiveInputSource() == InputSourceType.KeyboardProfile2)
                {
                    if (kb.leftArrowKey.isPressed) horizontalInput -= 1f;
                    if (kb.rightArrowKey.isPressed) horizontalInput += 1f;
                }
            }

            // Input Gamepad: prioritaskan gamepad pemain yang terpasang jika ada
            var assignedPad = _mountedPlayer != null ? _mountedPlayer.GetEffectiveGamepad() : null;
            if (assignedPad != null)
            {
                float stickX = assignedPad.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.15f) horizontalInput += stickX;

                if (assignedPad.dpad.left.isPressed) horizontalInput -= 1f;
                if (assignedPad.dpad.right.isPressed) horizontalInput += 1f;
            }
            else if (UnityEngine.InputSystem.Gamepad.all.Count > 0 && UnityEngine.InputSystem.Gamepad.all[0] != null)
            {
                var pad = UnityEngine.InputSystem.Gamepad.all[0];
                float stickX = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.15f) horizontalInput += stickX;

                if (pad.dpad.left.isPressed) horizontalInput -= 1f;
                if (pad.dpad.right.isPressed) horizontalInput += 1f;
            }
            else if (UnityEngine.InputSystem.Gamepad.current != null)
            {
                var pad = UnityEngine.InputSystem.Gamepad.current;
                float stickX = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stickX) > 0.15f) horizontalInput += stickX;

                if (pad.dpad.left.isPressed) horizontalInput -= 1f;
                if (pad.dpad.right.isPressed) horizontalInput += 1f;
            }

            try
            {
                if (Input.GetKey(KeyCode.A)) horizontalInput -= 1f;
                if (Input.GetKey(KeyCode.D)) horizontalInput += 1f;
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
            if (!_isDriverMounted)
            {
                if (driverPromptBadge != null && driverPromptBadge.activeSelf)
                {
                    driverPromptBadge.SetActive(false);
                }
                if (_driverMountInteractUI != null && !_driverMountInteractUI.enabled)
                {
                    _driverMountInteractUI.enabled = true;
                }
                if (VehicleOperatingHUD.HasInstance)
                {
                    VehicleOperatingHUD.Instance.HideHUD();
                }
                return;
            }

            if (_driverMountInteractUI != null && _driverMountInteractUI.enabled)
            {
                _driverMountInteractUI.enabled = false;
            }

            if (driverPromptBadge != null && driverPromptBadge.activeSelf)
            {
                driverPromptBadge.SetActive(false);
            }

            // Standar baru: HUD Operasional Kendaraan Bawah-Tengah Layar
            VehicleOperatingHUD.Instance.ShowCatapultHUD(IsLoaded && !_isFiring, _mountedPlayer);
        }

        private BasePlayerController FindPlayerPoly()
        {
            var poly = Object.FindFirstObjectByType<PolyController>();
            if (poly != null) return poly;

            var allPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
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
        /// Player 1 (Poly): Mengatur ketinggian arch dan jangkauan jarak tembak menggunakan tombol W dan S.
        /// [W] = Menaikkan arch / menambah jarak untuk menargetkan Boss Belakang (Scarecrow_Boss_Back, Z ~218).
        /// [S] = Menurunkan arch / mengurangi jarak untuk menargetkan Boss Depan (Scarecrow_Boss_Front, Z ~195).
        /// </summary>
        private void HandlePlayer1ArchElevation()
        {
            if (_isFiring) return;

            float verticalInput = 0f;

            // Input Keyboard: W = Jauh (Belakang), S = Dekat (Depan). Up/Down Arrow untuk Keyboard Profile 2
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed) verticalInput += 1f;
                if (kb.sKey.isPressed) verticalInput -= 1f;
                if (_mountedPlayer != null && _mountedPlayer.GetEffectiveInputSource() == InputSourceType.KeyboardProfile2)
                {
                    if (kb.upArrowKey.isPressed) verticalInput += 1f;
                    if (kb.downArrowKey.isPressed) verticalInput -= 1f;
                }
            }

            // Input Gamepad: prioritaskan gamepad pemain yang terpasang jika ada
            var assignedPad = _mountedPlayer != null ? _mountedPlayer.GetEffectiveGamepad() : null;
            if (assignedPad != null)
            {
                float stickY = assignedPad.leftStick.y.ReadValue();
                if (Mathf.Abs(stickY) > 0.15f) verticalInput += stickY;

                if (assignedPad.dpad.up.isPressed) verticalInput += 1f;
                if (assignedPad.dpad.down.isPressed) verticalInput -= 1f;
            }
            else if (UnityEngine.InputSystem.Gamepad.all.Count > 0 && UnityEngine.InputSystem.Gamepad.all[0] != null)
            {
                var pad = UnityEngine.InputSystem.Gamepad.all[0];
                float stickY = pad.leftStick.y.ReadValue();
                if (Mathf.Abs(stickY) > 0.15f) verticalInput += stickY;

                if (pad.dpad.up.isPressed) verticalInput += 1f;
                if (pad.dpad.down.isPressed) verticalInput -= 1f;
            }
            else if (UnityEngine.InputSystem.Gamepad.current != null)
            {
                var pad = UnityEngine.InputSystem.Gamepad.current;
                float stickY = pad.leftStick.y.ReadValue();
                if (Mathf.Abs(stickY) > 0.15f) verticalInput += stickY;

                if (pad.dpad.up.isPressed) verticalInput += 1f;
                if (pad.dpad.down.isPressed) verticalInput -= 1f;
            }

            try
            {
                if (Input.GetKey(KeyCode.W)) verticalInput += 1f;
                if (Input.GetKey(KeyCode.S)) verticalInput -= 1f;
            }
            catch { }

            verticalInput = Mathf.Clamp(verticalInput, -1f, 1f);

            if (Mathf.Abs(verticalInput) > 0.02f)
            {
                _currentArmElevation = Mathf.Clamp01(_currentArmElevation + verticalInput * armElevationSpeed * Time.deltaTime);
            }

            float currentArmAngle = Mathf.Lerp(minArmAngle, maxArmAngle, _currentArmElevation);
            launchAngle = Mathf.Lerp(minLaunchAngle, maxLaunchAngle, _currentArmElevation);
            launchForce = Mathf.Lerp(minLaunchForce, maxLaunchForce, _currentArmElevation);

            if (armPivot != null && !_isFiring)
            {
                armPivot.localRotation = _armInitialRot * Quaternion.Euler(currentArmAngle, 0f, 0f);
            }
        }

        /// <summary>
        /// Player 1 (Poly): Menembakkan Catapult saat batu sudah dimuat oleh Olly.
        /// Tombol Space di keyboard atau Gamepad [A] (buttonSouth) / RT / RB.
        /// </summary>
        private void HandlePlayer1Firing()
        {
            if (!IsLoaded || _isFiring) return;

            bool firePressed = false;

            // Keyboard: Space (atau Numpad0 / RightCtrl jika Profile 2)
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame)
                {
                    firePressed = true;
                }
                if (_mountedPlayer != null && _mountedPlayer.GetEffectiveInputSource() == InputSourceType.KeyboardProfile2)
                {
                    if (kb.numpad0Key.wasPressedThisFrame || kb.rightCtrlKey.wasPressedThisFrame)
                    {
                        firePressed = true;
                    }
                }
            }

            // Gamepad: prioritaskan gamepad pemain yang terpasang jika ada
            var assignedPadFiring = _mountedPlayer != null ? _mountedPlayer.GetEffectiveGamepad() : null;
            if (assignedPadFiring != null)
            {
                if (assignedPadFiring.buttonSouth.wasPressedThisFrame || assignedPadFiring.rightTrigger.wasPressedThisFrame || assignedPadFiring.rightShoulder.wasPressedThisFrame)
                {
                    firePressed = true;
                }
            }
            else if (UnityEngine.InputSystem.Gamepad.all.Count > 0 && UnityEngine.InputSystem.Gamepad.all[0] != null)
            {
                var pad = UnityEngine.InputSystem.Gamepad.all[0];
                if (pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)
                {
                    firePressed = true;
                }
            }
            else if (UnityEngine.InputSystem.Gamepad.current != null)
            {
                var pad = UnityEngine.InputSystem.Gamepad.current;
                if (pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame)
                {
                    firePressed = true;
                }
            }

            try
            {
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    firePressed = true;
                }
            }
            catch { }

            if (firePressed)
            {
                Fire();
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
            Debug.Log("[Catapult] Batu amunisi berhasil dipasang ke mangkuk ketapel oleh Player 2 (Olly)! Tekan F / Gamepad RB untuk meluncurkan tembakan!");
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

            // 1. Ayunkan lengan ketapel ke depan-atas (Swing forward) cepat dan menghentak
            float currentArmAngle = Mathf.Lerp(minArmAngle, maxArmAngle, _currentArmElevation);
            Quaternion startElevatedRot = _armInitialRot * Quaternion.Euler(currentArmAngle, 0f, 0f);
            // Rotasi positif mengayunkan mangkuk di belakang terangkat ke atas dan melesat ke depan
            Quaternion swingRot = _armInitialRot * Quaternion.Euler(Mathf.Clamp(currentArmAngle + 45f, 40f, 65f), 0f, 0f);

            float swingTime = 0.035f; // Ayunan menghentak seketika
            float elapsed = 0f;

            while (elapsed < swingTime)
            {
                elapsed += Time.deltaTime;
                if (armPivot != null)
                {
                    armPivot.localRotation = Quaternion.Slerp(startElevatedRot, swingRot, elapsed / swingTime);
                }
                yield return null;
            }

            // 2. Lontarkan batu di puncak ayunan (sangat cepat dan lurus ke depan)
            if (_currentLoadedBoulder != null)
            {
                // Hitung arah lontaran identik dengan Trajectory Aiming Arc
                Vector3 forwardFlat = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
                Vector3 rightFlat = new Vector3(transform.right.x, 0f, transform.right.z).normalized;
                Vector3 launchDirection = Quaternion.AngleAxis(-launchAngle, rightFlat) * forwardFlat;
                launchDirection = launchDirection.normalized;

                Vector3 launchVel = launchDirection * launchForce;

                _currentLoadedBoulder.Launch(launchVel);
                _currentLoadedBoulder = null;
                OnBoulderFired?.Invoke();
            }

            yield return new WaitForSeconds(0.06f);

            // 3. Kembalikan lengan ke posisi elevasi sebelumnya secara halus
            float returnTime = 0.18f;
            elapsed = 0f;
            while (elapsed < returnTime)
            {
                elapsed += Time.deltaTime;
                if (armPivot != null)
                {
                    armPivot.localRotation = Quaternion.Slerp(swingRot, startElevatedRot, elapsed / returnTime);
                }
                yield return null;
            }

            if (armPivot != null)
            {
                armPivot.localRotation = startElevatedRot;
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
            // Auto-mount dinonaktifkan: Poly HARUS menekan tombol [E] untuk menaiki Catapult.
        }

        #region Trajectory Aiming Arc (Garis Busur Prediksi Peluru)

        private void SetupTrajectoryLineIfMissing()
        {
            if (trajectoryLine == null)
            {
                Transform existing = transform.Find("Trajectory_Aiming_Arc");
                if (existing != null)
                {
                    trajectoryLine = existing.GetComponent<LineRenderer>();
                }
                else
                {
                    GameObject arcObj = new GameObject("Trajectory_Aiming_Arc");
                    arcObj.transform.SetParent(transform, false);

                    trajectoryLine = arcObj.AddComponent<LineRenderer>();
                    trajectoryLine.useWorldSpace = true;
                    trajectoryLine.textureMode = LineTextureMode.Stretch;
                    trajectoryLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    trajectoryLine.receiveShadows = false;

                    var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                    if (shader != null)
                    {
                        trajectoryLine.material = new Material(shader);
                    }
                }
            }

            // Pastikan lebar busur lintasan (Arch) BESAR, TEBAL, dan SANGAT JELAS
            if (trajectoryLine != null)
            {
                trajectoryLine.startWidth = 0.75f; // Diperbesar dari 0.22f
                trajectoryLine.endWidth = 0.45f;   // Diperbesar dari 0.12f

                Gradient grad = new Gradient();
                grad.SetKeys(
                    new GradientColorKey[] {
                        new GradientColorKey(new Color(0.15f, 1f, 1f), 0f),       // Cyan neon terang di pangkal ketapel
                        new GradientColorKey(new Color(1f, 0.9f, 0.15f), 0.65f),  // Kuning emas terang di lengkung busur
                        new GradientColorKey(new Color(1f, 0.25f, 0.05f), 1f)     // Oranye-merah membara di titik target
                    },
                    new GradientAlphaKey[] {
                        new GradientAlphaKey(0.95f, 0f),
                        new GradientAlphaKey(0.95f, 0.7f),
                        new GradientAlphaKey(1.0f, 1f)
                    }
                );
                trajectoryLine.colorGradient = grad;
                trajectoryLine.enabled = false;
            }

            // Setup Target Marker (Bullseye berukuran besar 6.0m)
            if (landingMarker == null)
            {
                Transform existingM = transform.Find("Landing_Target_Marker");
                if (existingM != null)
                {
                    landingMarker = existingM.gameObject;
                }
                else
                {
                    GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    marker.name = "Landing_Target_Marker";
                    marker.transform.SetParent(transform, true);
                    marker.transform.localScale = new Vector3(6.0f, 0.04f, 6.0f);

                    var col = marker.GetComponent<Collider>();
                    if (col != null) Destroy(col);

                    var rend = marker.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        var s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                        if (s != null)
                        {
                            var mat = new Material(s);
                            mat.color = new Color(1f, 0.35f, 0.05f, 0.8f); // Oranye neon menyala
                            rend.material = mat;
                        }
                    }

                    // Tambahkan cincin dalam (Inner Bullseye) untuk target reticle yang kontras
                    GameObject inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    inner.name = "Inner_Bullseye";
                    inner.transform.SetParent(marker.transform, false);
                    inner.transform.localPosition = new Vector3(0f, 0.1f, 0f);
                    inner.transform.localScale = new Vector3(0.5f, 1.1f, 0.5f); // 3.0m diameter relatif
                    var colIn = inner.GetComponent<Collider>();
                    if (colIn != null) Destroy(colIn);
                    var rendIn = inner.GetComponent<Renderer>();
                    if (rendIn != null)
                    {
                        var s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                        if (s != null)
                        {
                            var mat = new Material(s);
                            mat.color = new Color(1f, 0.9f, 0.15f, 0.95f); // Kuning terang di tengah
                            rendIn.material = mat;
                        }
                    }

                    // Titik pusat (Center Dot)
                    GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    dot.name = "Center_Dot";
                    dot.transform.SetParent(marker.transform, false);
                    dot.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                    dot.transform.localScale = new Vector3(0.18f, 1.2f, 0.18f); // ~1.0m diameter
                    var colDot = dot.GetComponent<Collider>();
                    if (colDot != null) Destroy(colDot);
                    var rendDot = dot.GetComponent<Renderer>();
                    if (rendDot != null)
                    {
                        var s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                        if (s != null)
                        {
                            var mat = new Material(s);
                            mat.color = new Color(1f, 0.1f, 0.1f, 1f); // Merah membara di titik tengah
                            rendDot.material = mat;
                        }
                    }

                    landingMarker = marker;
                }
            }

            if (landingMarker != null)
            {
                landingMarker.SetActive(false);
            }
        }

        private void UpdateTrajectoryArc()
        {
            if (trajectoryLine == null) return;

            bool shouldShow = showTrajectoryLine && (_isDriverMounted || IsLoaded) && !_isFiring;
            if (!shouldShow)
            {
                if (trajectoryLine.enabled) trajectoryLine.enabled = false;
                if (landingMarker != null && landingMarker.activeSelf) landingMarker.SetActive(false);
                return;
            }

            if (!trajectoryLine.enabled) trajectoryLine.enabled = true;

            Vector3 startPos = bucketSocket != null ? bucketSocket.position : transform.position + Vector3.up * 2f;
            Vector3 forwardFlat = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            Vector3 rightFlat = new Vector3(transform.right.x, 0f, transform.right.z).normalized;
            Vector3 launchDirection = Quaternion.AngleAxis(-launchAngle, rightFlat) * forwardFlat;
            launchDirection.x = 0f; // Kunci lurus ke depan
            launchDirection = launchDirection.normalized;
            Vector3 velocity = launchDirection * launchForce;
            Vector3 gravity = Physics.gravity;

            System.Collections.Generic.List<Vector3> points = new System.Collections.Generic.List<Vector3>();
            points.Add(startPos);
            Vector3 currentPos = startPos;
            Vector3 currentVel = velocity;
            bool hitGround = false;

            int steps = Mathf.Max(trajectoryResolution, 55);
            for (int i = 0; i < steps; i++)
            {
                float dt = trajectoryTimeStep;
                Vector3 nextPos = currentPos + currentVel * dt + 0.5f * gravity * dt * dt;
                currentVel += gravity * dt;

                Vector3 segment = nextPos - currentPos;
                if (Physics.Raycast(currentPos, segment.normalized, out RaycastHit hit, segment.magnitude, ~0, QueryTriggerInteraction.Ignore))
                {
                    // Abaikan benturan dengan badan ketapel sendiri atau driver
                    if (hit.transform != transform && !hit.transform.IsChildOf(transform) && (MountedPlayer == null || hit.transform != MountedPlayer.transform))
                    {
                        points.Add(hit.point);
                        hitGround = true;

                        if (landingMarker != null)
                        {
                            if (!landingMarker.activeSelf) landingMarker.SetActive(true);
                            landingMarker.transform.position = hit.point + Vector3.up * 0.05f;
                            landingMarker.transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);

                            // Animasi denyut halus (pulse) pada target marker besar (diameter 6.0m - 6.8m)
                            float pulse = 6.0f + Mathf.PingPong(Time.time * 2.2f, 0.8f);
                            landingMarker.transform.localScale = new Vector3(pulse, 0.04f, pulse);
                        }
                        break;
                    }
                }

                points.Add(nextPos);
                currentPos = nextPos;
            }

            trajectoryLine.positionCount = points.Count;
            trajectoryLine.SetPositions(points.ToArray());

            if (!hitGround && landingMarker != null && landingMarker.activeSelf)
            {
                landingMarker.SetActive(false);
            }
        }

        private static void SetAnimatorParamSafe(Animator anim, string paramName, bool value)
        {
            if (anim == null) return;
            foreach (var p in anim.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Bool && p.name == paramName)
                {
                    anim.SetBool(paramName, value);
                    return;
                }
            }
        }

        private static void SetAnimatorParamSafe(Animator anim, string paramName, float value)
        {
            if (anim == null) return;
            foreach (var p in anim.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Float && p.name == paramName)
                {
                    anim.SetFloat(paramName, value);
                    return;
                }
            }
        }

        #endregion
    }
}
