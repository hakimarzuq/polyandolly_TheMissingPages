using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Chapter1.Common;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using PolyAndOlly.UI;

namespace Chapter3.CapsuleRide
{
    /// <summary>
    /// Kapsul kendaraan meluncur di atas rel lengkung (Curved Spline 3 Lanes).
    /// Sumber kebenaran desain (Data-Driven):
    /// - Kecepatan laju kapsul (speed): 7.5 m/s (independen terhadap panjang rel via CurvedPathTrack.TotalLength)
    /// - Kecepatan pindah lajur (laneSwitchSpeed): 8.0 unit/s
    /// - Jarak interaksi naik (mountInteractionDistance): 3.5 m (HANYA via tombol interaksi, tanpa auto-mount sentuh)
    /// - Cooldown setelah naik (dismountCooldownDuration): 0.8 s
    /// - Cooldown setelah turun (mountCooldownDuration): 1.0 s
    /// - Jeda crash sebelum respawn (crashRespawnDelay): 0.6 s
    /// </summary>
    public class CapsulePodVehicle : MonoBehaviour
    {
        [Header("Track & Movement Settings")]
        [Tooltip("Referensi jalur rel lengkung 3 lajur (CurvedPathTrack).")]
        [SerializeField] private CurvedPathTrack track;

        [Tooltip("Kecepatan dunia aktual kapsul di sepanjang rel (meter/detik). Default desain: 7.5 m/s.")]
        [SerializeField] private float speed = 7.5f;

        [Tooltip("Kecepatan interpolasi perpindahan antar lajur Kiri/Tengah/Kanan.")]
        [SerializeField] private float laneSwitchSpeed = 8f;

        [Tooltip("Panjang rel fallback (meter) jika track belum memiliki waypoints.")]
        [SerializeField] private float defaultFallbackTrackLength = 60f;

        [Header("Interaction & Cooldowns")]
        [Tooltip("Jarak maksimum pemain untuk menampilkan badge dan menekan tombol Naik Kapsul (meter).")]
        [SerializeField] private float mountInteractionDistance = 3.5f;

        [Tooltip("Ambang batas input horizontal untuk berpindah lajur.")]
        [Range(0.15f, 0.8f)]
        [SerializeField] private float laneSwitchInputThreshold = 0.35f;

        [Tooltip("Ambang batas netral stick/tombol sebelum izinkan pindah lajur berikutnya.")]
        [Range(0.05f, 0.3f)]
        [SerializeField] private float laneResetInputThreshold = 0.2f;

        [Tooltip("Waktu jeda (detik) setelah naik sebelum pemain diizinkan turun manual.")]
        [SerializeField] private float dismountCooldownDuration = 0.8f;

        [Tooltip("Waktu jeda (detik) setelah turun sebelum pemain bisa naik kembali.")]
        [SerializeField] private float mountCooldownDuration = 1.0f;

        [Tooltip("Waktu tunda (detik) saat menabrak palang sebelum pemain di-respawn ke stasiun awal.")]
        [SerializeField] private float crashRespawnDelay = 0.6f;

        [Tooltip("Offset posisi turun relatif terhadap kapsul saat dismount manual.")]
        [SerializeField] private Vector3 manualDismountOffset = new Vector3(-2.2f, 0.2f, 0f);

        [Tooltip("Offset posisi turun saat kapsul tiba di stasiun akhir.")]
        [SerializeField] private Vector3 arrivalDropOffset = new Vector3(2.0f, 0.5f, 0f);

        [Header("Station & Checkpoint")]
        [Tooltip("Referensi checkpoint stasiun awal untuk respawn saat menabrak rintangan.")]
        [SerializeField] private Chapter1.Common.SimpleCheckpoint stationCheckpoint;

        [Header("Study Material Requirement (Chapter 2 Revisi)")]
        [Tooltip("Gerbang/lingkaran materi yang harus diselesaikan kedua pemain sebelum kapsul ini diizinkan untuk dinaiki.")]
        [SerializeField] private Chapter1.GlassBridge.PhaseCheckpointGateController requiredStudyGate;

        [Header("Co-op Synchronization")]
        [Tooltip("Jika true, kapsul tidak akan melaju sampai kendaraan rekan (partnerVehicle) juga dinaiki oleh pemain.")]
        [SerializeField] private bool waitForPartner = false;
        [SerializeField] private CapsulePodVehicle partnerVehicle;

        [Header("Status")]
        [Tooltip("Apakah kapsul sedang dinaiki oleh pemain.")]
        [SerializeField] private bool isMounted = false;

        [Tooltip("Apakah pemain diizinkan turun manual di tengah jalan. Jika false, pemain hanya turun otomatis saat tiba di stasiun akhir atau tabrakan.")]
        [SerializeField] private bool allowManualDismount = false;

        [Tooltip("Lajur aktif saat ini (0 = Kiri, 1 = Tengah, 2 = Kanan).")]
        [Range(0, 2)]
        [SerializeField] private int currentLane = 1;

        [Tooltip("Lajur awal saat kapsul belum dinaiki (0 = Kiri, 1 = Tengah, 2 = Kanan).")]
        [Range(0, 2)]
        [SerializeField] private int initialStartLane = 1;

        [Tooltip("Apakah kapsul sedang dikunci (misal menunggu giliran pemain lain).")]
        [SerializeField] private bool isLocked = false;
        [SerializeField] private string lockReason = "";

        [Tooltip("Progres perjalanan di sepanjang rel (0.0 = Stasiun Awal, 1.0 = Stasiun Akhir).")]
        [Range(0f, 1f)]
        [SerializeField] private float trackProgress = 0f;

        [SerializeField] private Vector3 trackFollowOffset = Vector3.zero;
        public Vector3 TrackFollowOffset { get => trackFollowOffset; set => trackFollowOffset = value; }

        [Header("Prompt & Audio")]
        [Tooltip("Objek visual prompt lawas (otomatis disembunyikan karena digantikan InteractableUI).")]
        [SerializeField] private GameObject mountPromptVisual;

        [Tooltip("Titik duduk penumpang di dalam kapsul.")]
        [SerializeField] private Transform seatPoint;

        [Tooltip("Jika true, sembunyikan mesh karakter selama naik kapsul. Untuk Minecart terbuka, biarkan false agar player terlihat.")]
        [SerializeField] private bool hideRiderVisuals = false;

        [Tooltip("Offset vertikal badge InteractableUI di atas kapsul.")]
        [SerializeField] private Vector3 promptBadgeOffset = new Vector3(0f, 0.35f, 0f);

        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip mountSound;
        [SerializeField] private AudioClip crashSound;
        [SerializeField] private AudioClip engineHumSound;

        [Header("Gate Crash VFX (Fase 1 & Fase 2)")]
        [SerializeField] private bool playGateCrashVfx = true;
        [SerializeField] private GameObject gateCrashVfxPrefab;
        [SerializeField] private float gateCrashVfxScale = 1.6f;

        [Header("Events")]
        public UnityEvent OnMounted = new UnityEvent();
        public UnityEvent OnUnmounted = new UnityEvent();
        public UnityEvent OnArrivedAtDestination = new UnityEvent();

        public static event System.Action<CapsulePodVehicle> OnAnyPodCrashed;

        public bool IsMounted => isMounted;
        public bool IsRidden => isMounted;
        public bool IsArrived => trackProgress >= 1.0f;
        public bool WaitForPartner { get => waitForPartner; set => waitForPartner = value; }
        public bool AllowManualDismount { get => allowManualDismount; set => allowManualDismount = value; }
        public CapsulePodVehicle PartnerVehicle { get => partnerVehicle; set => partnerVehicle = value; }
        public bool IsMovementHold => isMounted && waitForPartner && !_hasDeparted && partnerVehicle != null && !partnerVehicle.IsMounted;
        public int CurrentLane => currentLane;
        public float TrackProgress => trackProgress;
        public float Speed { get => speed; set => speed = Mathf.Max(0f, value); }
        public CurvedPathTrack Track => track;
        public float CachedTrackLength => _cachedTrackLength;
        public bool IsLocked => isLocked;
        public string LockReason => lockReason;
        public Chapter1.GlassBridge.PhaseCheckpointGateController RequiredStudyGate
        {
            get => requiredStudyGate;
            set => requiredStudyGate = value;
        }
        public bool IsStudyMaterialCompleted => requiredStudyGate == null || requiredStudyGate.IsGateOpened;
        public int InitialStartLane
        {
            get => initialStartLane;
            set
            {
                initialStartLane = Mathf.Clamp(value, 0, 2);
                if (!isMounted)
                {
                    currentLane = initialStartLane;
                    _currentVisualLane = (float)initialStartLane;
                }
            }
        }

        public void SetLocked(bool locked, string reason = "")
        {
            isLocked = locked;
            lockReason = reason;
            if (_interactUI != null)
            {
                _interactUI.enabled = !isLocked && !isMounted && IsStudyMaterialCompleted;
            }
        }

        private GameObject _riderPlayer;
        private BasePlayerController _riderPlayerController;
        private CharacterController _riderCc;
        private Renderer[] _riderRenderers;
        private InteractableUI _interactUI;

        private BasePlayerController[] _cachedPlayers;
        private float _cachedTrackLength = 60f;
        private float _currentVisualLane = 1f;
        private Vector3 _startStationPosition;
        private Quaternion _startStationRotation;
        private bool _isCrashing = false;
        private bool _hasDeparted = false;
        private bool _canSwitchLane = true;
        private float _mountCooldownUntil = 0f;
        private float _dismountCooldownUntil = 0f;

        /// <summary>
        /// Mengatur referensi track secara terprogram dan langsung meng-cache panjang total rel.
        /// </summary>
        public void SetTrack(CurvedPathTrack newTrack)
        {
            track = newTrack;
            RefreshTrackLength();
        }

        /// <summary>
        /// Meng-cache ulang panjang rel dari CurvedPathTrack.
        /// </summary>
        public void RefreshTrackLength()
        {
            if (track != null)
            {
                track.BakePath();
                _cachedTrackLength = track.TotalLength > 0.01f ? track.TotalLength : Mathf.Max(0.01f, defaultFallbackTrackLength);
            }
            else
            {
                _cachedTrackLength = Mathf.Max(0.01f, defaultFallbackTrackLength);
            }
        }

        /// <summary>
        /// Meng-cache daftar pemain di scene satu kali (tanpa alokasi per frame di Update).
        /// </summary>
        public void RefreshCachedPlayers()
        {
            _cachedPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Include);
        }

        /// <summary>
        /// Menggeser jalur kapsul secara terprogram (0 = Kiri, 1 = Tengah, 2 = Kanan).
        /// </summary>
        public void ShiftLane(int delta)
        {
            int nextLane = Mathf.Clamp(currentLane + delta, 0, 2);
            if (nextLane != currentLane)
            {
                currentLane = nextLane;
                if (Application.isPlaying)
                {
                    float pitch = delta > 0 ? 1.06f : 0.94f;
                    PolyAndOlly.Audio.AudioManager.Library?.ch2CapsuleLaneSwitch?.PlayAt(transform.position, 0.82f, pitch);
                }
            }
        }

        /// <summary>
        /// Menurunkan pemain ke samping kapsul secara terprogram.
        /// </summary>
        public void Dismount()
        {
            Vector3 exitPos = transform.position
                + transform.right * manualDismountOffset.x
                + Vector3.up * manualDismountOffset.y
                + transform.forward * manualDismountOffset.z;
            Unmount(exitPos);
        }

        private void Awake()
        {
            isMounted = false;
            trackProgress = 0f;
            _hasDeparted = false;
            currentLane = initialStartLane;
            _currentVisualLane = (float)initialStartLane;

            if (track != null)
            {
                Vector3 startPos = track.GetPointOnTrack(0f, (float)initialStartLane, out Vector3 startFwd) + trackFollowOffset;
                _startStationPosition = startPos;
                if (startFwd != Vector3.zero) _startStationRotation = Quaternion.LookRotation(startFwd);
                else _startStationRotation = transform.rotation;
                transform.position = _startStationPosition;
                transform.rotation = _startStationRotation;
            }
            else
            {
                _startStationPosition = transform.position;
                _startStationRotation = transform.rotation;
            }
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            RefreshTrackLength();
            RefreshCachedPlayers();

            if (stationCheckpoint == null)
            {
                var cpObj = GameObject.Find("Checkpoint_0_Start");
                if (cpObj != null)
                {
                    stationCheckpoint = cpObj.GetComponent<Chapter1.Common.SimpleCheckpoint>();
                }
            }

            // Pastikan Rigidbody kinematis & Trigger Collider untuk deteksi physics gerbang
            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var sc = GetComponent<SphereCollider>();
            if (sc == null) sc = gameObject.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 1.3f;
            sc.center = new Vector3(0f, 0.4f, 0f);

            // Pasang InteractableUI standar emas modern
            _interactUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.Interact, "Naik Kapsul", mountInteractionDistance);
            if (_interactUI != null)
            {
                _interactUI.PromptOffset = promptBadgeOffset;
                _interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                _interactUI.MaxDistance = mountInteractionDistance;
                _interactUI.enabled = true;
            }

            // Sembunyikan visual prompt lawas jika ada
            if (mountPromptVisual != null)
            {
                mountPromptVisual.SetActive(false);
            }
        }

        private void OnEnable()
        {
            RefreshTrackLength();
            RefreshCachedPlayers();
        }

        private void Update()
        {
            if (isMounted && !_isCrashing)
            {
                HandleLaneSwitchInput();
                if (allowManualDismount)
                {
                    HandleDismountInput();
                }
                ExecuteTrackMovement(Time.deltaTime);
                SnapRiderPosition();

                if (IsMovementHold)
                {
                    StopEngineAudioLoop();
                    if (VehicleOperatingHUD.HasInstance && _riderPlayerController != null)
                        VehicleOperatingHUD.Instance.ShowCapsuleHUD(_riderPlayerController, "MENUNGGU REKAN NAIK KERETA...");
                }
                else
                {
                    EnsureEngineAudioPlaying();
                    if (VehicleOperatingHUD.HasInstance && _riderPlayerController != null)
                        VehicleOperatingHUD.Instance.ShowCapsuleHUD(_riderPlayerController, null, allowManualDismount);
                }
            }
            else if (!isMounted)
            {
                if (audioSource != null && audioSource.isPlaying && audioSource.loop)
                {
                    StopEngineAudioLoop();
                }
                if (_interactUI != null)
                {
                    bool canMount = !isLocked && !IsArrived && IsStudyMaterialCompleted;
                    if (_interactUI.enabled != canMount)
                    {
                        _interactUI.enabled = canMount;
                    }
                }
                CheckNearbyPlayerMount();
            }
        }

        private void SnapRiderPosition()
        {
            if (_riderPlayer != null)
            {
                Transform anchor = seatPoint != null ? seatPoint : transform;
                _riderPlayer.transform.position = anchor.position;
                _riderPlayer.transform.rotation = anchor.rotation;
            }
        }

        private void CheckNearbyPlayerMount()
        {
            if (isLocked || IsArrived) return;
            if (!IsStudyMaterialCompleted) return;
            if (Time.time < _mountCooldownUntil) return;
            if (_cachedPlayers == null || _cachedPlayers.Length == 0) return;

            float maxDistSqr = mountInteractionDistance * mountInteractionDistance;

            for (int i = 0; i < _cachedPlayers.Length; i++)
            {
                BasePlayerController p = _cachedPlayers[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;

                float distSqr = (transform.position - p.transform.position).sqrMagnitude;
                if (distSqr <= maxDistSqr)
                {
                    InputSourceType src = p.GetEffectiveInputSource();
                    Gamepad pad = p.GetEffectiveGamepad();

                    if (PlayerActionMapping.IsInteractPressed(src, pad))
                    {
                        Mount(p.gameObject);
                        break;
                    }
                }
            }
        }

        private void HandleLaneSwitchInput()
        {
            float horizontal = 0f;

            if (_riderPlayerController == null && _riderPlayer != null)
            {
                _riderPlayerController = _riderPlayer.GetComponentInParent<BasePlayerController>();
            }

            bool isPoly = (_riderPlayerController is PolyController) 
                || (_riderPlayer != null && _riderPlayer.name.ToLowerInvariant().Contains("poly"));

            InputSourceType src = (_riderPlayerController != null)
                ? _riderPlayerController.GetEffectiveInputSource()
                : (isPoly ? InputSourceType.KeyboardProfile1 : InputSourceType.KeyboardProfile2);

            Gamepad pad = (_riderPlayerController != null)
                ? _riderPlayerController.GetEffectiveGamepad()
                : (isPoly ? (Gamepad.all.Count > 0 ? Gamepad.all[0] : null) : (Gamepad.all.Count > 1 ? Gamepad.all[1] : null));

            // 1. Baca analog horizontal move input KHUSUS sumber input pengendara kapsul
            Vector2 move = PlayerActionMapping.ReadMoveInput(src, pad);
            horizontal = move.x;

            // 2. Baca tombol tekan diskret (tap) HANYA untuk profil pengendara aktif (mencegah crosstalk Player 1 vs Player 2)
            Keyboard kb = Keyboard.current;
            if (src == InputSourceType.KeyboardProfile1)
            {
                // Pengendara = Player 1 (Poly) -> HANYA tombol A dan D (WASD). Tombol Panah Player 2 DIABAIKAN!
                if (kb != null)
                {
                    if (kb.aKey.wasPressedThisFrame) horizontal = -1f;
                    else if (kb.dKey.wasPressedThisFrame) horizontal = 1f;
                }
            }
            else if (src == InputSourceType.KeyboardProfile2)
            {
                // Pengendara = Player 2 (Olly) -> HANYA tombol Panah Kiri dan Kanan. Tombol WASD Player 1 DIABAIKAN!
                if (kb != null)
                {
                    if (kb.leftArrowKey.wasPressedThisFrame) horizontal = -1f;
                    else if (kb.rightArrowKey.wasPressedThisFrame) horizontal = 1f;
                }
            }
            else if (src == InputSourceType.GamepadDevice)
            {
                // Pengendara menggunakan Gamepad terdedikasi -> HANYA D-Pad gamepad milik pengendara ini
                if (pad != null)
                {
                    if (pad.dpad.left.wasPressedThisFrame) horizontal = -1f;
                    else if (pad.dpad.right.wasPressedThisFrame) horizontal = 1f;
                }
            }

            // Eksekusi perpindahan lajur
            if (horizontal < -laneSwitchInputThreshold && _canSwitchLane)
            {
                ShiftLane(-1);
                _canSwitchLane = false;
            }
            else if (horizontal > laneSwitchInputThreshold && _canSwitchLane)
            {
                ShiftLane(1);
                _canSwitchLane = false;
            }
            else if (Mathf.Abs(horizontal) < laneResetInputThreshold)
            {
                _canSwitchLane = true;
            }
        }

        private void HandleDismountInput()
        {
            if (Time.time < _dismountCooldownUntil) return;

            if (_riderPlayerController == null && _riderPlayer != null)
            {
                _riderPlayerController = _riderPlayer.GetComponentInParent<BasePlayerController>();
            }

            bool isPoly = (_riderPlayerController is PolyController) 
                || (_riderPlayer != null && _riderPlayer.name.ToLowerInvariant().Contains("poly"));

            InputSourceType src = (_riderPlayerController != null)
                ? _riderPlayerController.GetEffectiveInputSource()
                : (isPoly ? InputSourceType.KeyboardProfile1 : InputSourceType.KeyboardProfile2);

            Gamepad pad = (_riderPlayerController != null)
                ? _riderPlayerController.GetEffectiveGamepad()
                : (isPoly ? (Gamepad.all.Count > 0 ? Gamepad.all[0] : null) : (Gamepad.all.Count > 1 ? Gamepad.all[1] : null));

            bool dismount = false;
            Keyboard kb = Keyboard.current;

            if (src == InputSourceType.GamepadDevice && pad != null)
            {
                if (pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)
                {
                    dismount = true;
                }
            }
            else if (src == InputSourceType.KeyboardProfile1)
            {
                // Player 1 (Poly): Q atau X
                if (kb != null && (kb.xKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame))
                {
                    dismount = true;
                }
            }
            else if (src == InputSourceType.KeyboardProfile2)
            {
                // Player 2 (Olly): Backspace, Delete, atau Numpad 1
                if (kb != null && (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame))
                {
                    dismount = true;
                }
            }

            if (dismount)
            {
                Dismount();
            }
        }

        /// <summary>
        /// Mengeksekusi pergerakan kapsul di sepanjang spline menggunakan panjang rel aktual yang di-cache.
        /// Kecepatan dunia kapsul == nilai speed di Inspector untuk panjang track berapa pun.
        /// </summary>
        public void ExecuteTrackMovement(float deltaTime)
        {
            if (track == null) return;

            // Jika dalam status menunggu partner naik kapsul, tahan kapsul di stasiun awal
            if (IsMovementHold)
            {
                _currentVisualLane = Mathf.MoveTowards(_currentVisualLane, currentLane, deltaTime * laneSwitchSpeed);
                Vector3 holdPos = track.GetPointOnTrack(0f, _currentVisualLane, out Vector3 holdFwd) + trackFollowOffset;
                transform.position = holdPos;
                if (holdFwd != Vector3.zero) transform.rotation = Quaternion.LookRotation(holdFwd);
                if (_riderPlayer != null)
                {
                    Transform anchor = seatPoint != null ? seatPoint : transform;
                    _riderPlayer.transform.position = anchor.position;
                    _riderPlayer.transform.rotation = anchor.rotation;
                }
                return;
            }

            if (_cachedTrackLength <= 0.01f)
            {
                RefreshTrackLength();
            }

            _hasDeparted = true;

            // Interpolasi jalur visual halus kontinu
            _currentVisualLane = Mathf.MoveTowards(_currentVisualLane, currentLane, deltaTime * laneSwitchSpeed);

            // Maju di sepanjang track menggunakan panjang rel aktual yang di-cache (bukan magic number 60f)
            float progressDelta = (speed * deltaTime) / _cachedTrackLength;
            trackProgress = Mathf.Clamp01(trackProgress + progressDelta);

            Vector3 targetPos = track.GetPointOnTrack(trackProgress, _currentVisualLane, out Vector3 forwardDir) + trackFollowOffset;
            transform.position = targetPos;

            if (forwardDir != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(forwardDir);
            }

            // Selaraskan posisi pemain dengan kapsul agar Cinemachine Virtual Camera mengikuti wahana
            if (_riderPlayer != null)
            {
                Transform anchor = seatPoint != null ? seatPoint : transform;
                _riderPlayer.transform.position = anchor.position;
                _riderPlayer.transform.rotation = anchor.rotation;
            }

            // Cek tabrakan gerbang tertutup di lajur aktif
            CheckGateProximityCrash();

            // Cek tiba di stasiun tujuan
            if (trackProgress >= 1.0f)
            {
                ArriveAtDestination();
            }
        }

        private void ExecuteTrackMovement()
        {
            ExecuteTrackMovement(Time.deltaTime);
        }

        public void Mount(GameObject player)
        {
            if (isMounted || isLocked || player == null) return;
            if (!IsStudyMaterialCompleted)
            {
                Debug.LogWarning("[CapsulePodVehicle] Tidak dapat menaiki kapsul: Materi di lingkaran belum dibaca!");
                return;
            }

            // Validasi rider menggunakan BasePlayerController di objek atau parent (mencegah mount pada child collider)
            BasePlayerController resolvedController = player.GetComponent<BasePlayerController>()
                ?? player.GetComponentInParent<BasePlayerController>();

            GameObject resolvedPlayerObj = resolvedController != null ? resolvedController.gameObject : player;

            isMounted = true;
            _hasDeparted = !waitForPartner || (partnerVehicle != null && partnerVehicle.IsMounted);
            _riderPlayer = resolvedPlayerObj;
            _riderPlayerController = resolvedController;
            _riderCc = resolvedPlayerObj.GetComponent<CharacterController>();
            trackProgress = 0f;
            currentLane = initialStartLane;
            _currentVisualLane = (float)initialStartLane;
            _dismountCooldownUntil = Time.time + dismountCooldownDuration;

            RefreshTrackLength();

            if (_riderPlayerController != null)
            {
                _riderPlayerController.IsMountedVehicle = true;
                _riderPlayerController.IsMovementLocked = true;
                _riderPlayerController.SetInputActive(false);
            }

            // Nonaktifkan CharacterController / Rigidbody satu kali saat naik
            if (_riderCc != null)
            {
                _riderCc.enabled = false;
            }
            var riderRb = resolvedPlayerObj.GetComponent<Rigidbody>();
            if (riderRb != null)
            {
                riderRb.isKinematic = true;
                riderRb.detectCollisions = false;
            }

            // Sembunyikan visual renderer karakter hanya jika opsi hideRiderVisuals diaktifkan
            if (hideRiderVisuals)
            {
                _riderRenderers = resolvedPlayerObj.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < _riderRenderers.Length; i++)
                {
                    if (_riderRenderers[i] != null) _riderRenderers[i].enabled = false;
                }
            }
            else
            {
                _riderRenderers = null;
            }
            SnapRiderPosition();

            if (_interactUI != null) _interactUI.enabled = false;
            if (mountPromptVisual != null) mountPromptVisual.SetActive(false);

            if (audioSource != null)
            {
                if (mountSound != null) audioSource.PlayOneShot(mountSound);
                if (!IsMovementHold)
                {
                    EnsureEngineAudioPlaying();
                }
            }

            if (_riderPlayerController != null && VehicleOperatingHUD.Instance != null)
            {
                if (IsMovementHold)
                    VehicleOperatingHUD.Instance.ShowCapsuleHUD(_riderPlayerController, "MENUNGGU REKAN NAIK KERETA...");
                else
                    VehicleOperatingHUD.Instance.ShowCapsuleHUD(_riderPlayerController, null, allowManualDismount);
            }

            Debug.Log($"[CapsulePod] Player '{resolvedPlayerObj.name}' menaiki kapsul dan meluncur di rel!");
            OnMounted?.Invoke();
        }

        public void Unmount(Vector3 unmountPos)
        {
            if (!isMounted) return;

            isMounted = false;
            _mountCooldownUntil = Time.time + mountCooldownDuration;

            StopEngineAudioLoop();

            if (_riderPlayer != null)
            {
                if (_riderRenderers != null)
                {
                    for (int i = 0; i < _riderRenderers.Length; i++)
                    {
                        if (_riderRenderers[i] != null) _riderRenderers[i].enabled = true;
                    }
                    _riderRenderers = null;
                }

                // Pindahkan posisi satu kali saat CharacterController masih nonaktif dari Mount(), lalu aktifkan kembali
                _riderPlayer.transform.position = unmountPos;

                Rigidbody riderRb = _riderPlayer.GetComponent<Rigidbody>();
                if (riderRb != null)
                {
                    riderRb.isKinematic = false;
                    riderRb.detectCollisions = true;
                    riderRb.linearVelocity = Vector3.zero;
                    riderRb.angularVelocity = Vector3.zero;
                }

                if (_riderCc != null)
                {
                    _riderCc.enabled = true;
                    _riderCc = null;
                }

                if (_riderPlayerController != null)
                {
                    _riderPlayerController.IsMountedVehicle = false;
                    _riderPlayerController.IsMovementLocked = false;
                    _riderPlayerController.SetInputActive(true);
                    if (VehicleOperatingHUD.HasInstance)
                        VehicleOperatingHUD.Instance.HideCapsuleHUD(_riderPlayerController);
                    _riderPlayerController = null;
                }

                _riderPlayer = null;
            }
            else if (VehicleOperatingHUD.HasInstance)
            {
                VehicleOperatingHUD.Instance.HideCapsuleHUD(null);
            }

            if (_interactUI != null) _interactUI.enabled = !isLocked && !IsArrived && IsStudyMaterialCompleted;
            if (mountPromptVisual != null) mountPromptVisual.SetActive(false);
            OnUnmounted?.Invoke();
        }

        private void ArriveAtDestination()
        {
            Debug.Log("[CapsulePod] Kapsul TIBA DI STASIUN AKHIR DENGAN SELAMAT!");
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch2CapsuleBrake?.PlayAt(transform.position, 0.85f);
            }

            float sideOffset = (_riderPlayerController != null && _riderPlayerController.Type == PlayerType.Olly) ? 1.4f : -1.4f;
            Vector3 candidateDrop = transform.position
                + transform.forward * 2.4f
                + transform.right * sideOffset
                + Vector3.up * 0.6f;

            if (Physics.Raycast(candidateDrop + Vector3.up * 2.5f, Vector3.down, out RaycastHit floorHit, 8.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                candidateDrop.y = floorHit.point.y + 0.15f;
            }

            Unmount(candidateDrop);
            OnArrivedAtDestination?.Invoke();
        }

        private void EnsureEngineAudioPlaying()
        {
            if (audioSource == null || engineHumSound == null) return;
            if (audioSource.clip != engineHumSound || !audioSource.isPlaying || !audioSource.loop)
            {
                audioSource.clip = engineHumSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        public void Crash()
        {
            if (_isCrashing) return;
            StartCoroutine(CrashRoutine());
        }

        private void StopEngineAudioLoop()
        {
            if (audioSource == null) return;
            if (audioSource.isPlaying)
            {
                audioSource.Stop();
            }
            audioSource.loop = false;
            if (audioSource.clip == engineHumSound)
            {
                audioSource.clip = null;
            }
        }

        private IEnumerator CrashRoutine()
        {
            _isCrashing = true;

            StopEngineAudioLoop();
            if (audioSource != null && crashSound != null)
            {
                audioSource.PlayOneShot(crashSound);
            }

            if (VehicleOperatingHUD.HasInstance)
            {
                VehicleOperatingHUD.Instance.HideHUD();
            }

            yield return new WaitForSeconds(crashRespawnDelay);

            // Pulihkan renderer rider
            if (_riderRenderers != null)
            {
                for (int i = 0; i < _riderRenderers.Length; i++)
                {
                    if (_riderRenderers[i] != null) _riderRenderers[i].enabled = true;
                }
                _riderRenderers = null;
            }

            // Respawn rider ke stasiun awal dengan pemulihan CharacterController & Controller state yang bersih
            if (_riderPlayer != null)
            {
                int pNum = (_riderPlayerController != null)
                    ? (_riderPlayerController.Type == PlayerType.Olly ? 2 : 1)
                    : (_riderPlayer.name.Contains("2") ? 2 : 1);

                if (_riderPlayerController != null)
                {
                    _riderPlayerController.IsMountedVehicle = false;
                    _riderPlayerController.IsMovementLocked = false;
                    _riderPlayerController.SetInputActive(true);
                }

                if (_riderCc != null)
                {
                    _riderCc.enabled = true;
                }

                var riderRb = _riderPlayer.GetComponent<Rigidbody>();
                if (riderRb != null)
                {
                    riderRb.isKinematic = false;
                    riderRb.detectCollisions = true;
                    riderRb.linearVelocity = Vector3.zero;
                    riderRb.angularVelocity = Vector3.zero;
                }

                PlayerRespawnSystem.KillAndRespawn(_riderPlayer, pNum, stationCheckpoint);
            }

            // Reset posisi kapsul ke stasiun awal
            transform.position = _startStationPosition;
            transform.rotation = _startStationRotation;
            trackProgress = 0f;
            currentLane = initialStartLane;
            _currentVisualLane = (float)initialStartLane;
            isMounted = false;
            _riderPlayer = null;
            _riderPlayerController = null;
            _riderCc = null;
            _isCrashing = false;

            var coop = GetComponentInParent<CapsuleRideCoopManager>() ?? CapsuleRideCoopManager.Instance;
            coop?.OnPodCrash(this);
            OnAnyPodCrashed?.Invoke(this);

            if (_interactUI != null) _interactUI.enabled = !isLocked;
            if (mountPromptVisual != null) mountPromptVisual.SetActive(false);
        }

        /// <summary>
        /// Mengatur titik anchor/stasiun respawn kapsul (misal saat mencapai stasiun transit/checkpoint baru).
        /// </summary>
        public void SetStationAnchor(Vector3 pos, Quaternion rot, float progress = 0f)
        {
            _startStationPosition = pos;
            _startStationRotation = rot;
            trackProgress = Mathf.Clamp01(progress);
        }

        /// <summary>
        /// Mereset kapsul kembali ke stasiun awal (jalur tengah) dan siap dinaiki pemain berikutnya.
        /// Digunakan dalam alur 1-kapsul Chapter 2 Revisi ketika pemain 1 tiba di stasiun akhir.
        /// </summary>
        public void ResetToStartStation()
        {
            if (isMounted)
            {
                Vector3 dropPos = transform.position + arrivalDropOffset;
                Unmount(dropPos);
            }
            StopEngineAudioLoop();

            if (track != null)
            {
                Vector3 startPos = track.GetPointOnTrack(0f, (float)initialStartLane, out Vector3 startFwd) + trackFollowOffset;
                _startStationPosition = startPos;
                if (startFwd != Vector3.zero) _startStationRotation = Quaternion.LookRotation(startFwd);
            }

            transform.position = _startStationPosition;
            transform.rotation = _startStationRotation;
            trackProgress = 0f;
            currentLane = initialStartLane;
            _currentVisualLane = (float)initialStartLane;
            isMounted = false;
            _riderPlayer = null;
            _riderPlayerController = null;
            _riderCc = null;
            _isCrashing = false;
            _hasDeparted = false;

            if (_interactUI != null) _interactUI.enabled = !isLocked && IsStudyMaterialCompleted;
            if (mountPromptVisual != null) mountPromptVisual.SetActive(false);
        }

        /// <summary>
        /// Developer Cheat: Meluncurkan kapsul secara instan ke stasiun akhir.
        /// </summary>
        public void DevSkipToEndStation()
        {
            trackProgress = 1.0f;
            if (track != null)
            {
                transform.position = track.GetPointOnTrack(1f, _currentVisualLane, out Vector3 fwd);
                if (fwd != Vector3.zero) transform.rotation = Quaternion.LookRotation(fwd);
            }
            ArriveAtDestination();
        }

        private RotatingBarrierGate[] _cachedGates;

        private void CheckGateProximityCrash()
        {
            if (!isMounted || _isCrashing) return;

            if (_cachedGates == null || _cachedGates.Length == 0)
            {
                if (transform.parent != null)
                {
                    _cachedGates = transform.parent.GetComponentsInChildren<RotatingBarrierGate>(false);
                }
                if (_cachedGates == null || _cachedGates.Length == 0)
                {
                    _cachedGates = Object.FindObjectsByType<RotatingBarrierGate>(FindObjectsInactive.Exclude);
                }
            }
            if (_cachedGates == null) return;

            Vector3 podPos = transform.position;
            int lane = Mathf.RoundToInt(_currentVisualLane);

            for (int i = 0; i < _cachedGates.Length; i++)
            {
                RotatingBarrierGate gate = _cachedGates[i];
                if (gate == null || gate.IsOpen) continue;

                if (gate.OnLane == lane)
                {
                    Vector3 diff = gate.transform.position - podPos;
                    // Hindari false crash lintas ketinggian pada lintasan roller-coaster 3D
                    if (Mathf.Abs(diff.y) > 2.6f) continue;
                    diff.y = 0f;
                    if (diff.sqrMagnitude < 3.24f) // Radius 1.8m
                    {
                        Debug.LogWarning($"[CapsulePod] PROXIMITY CRASH! Menabrak gerbang '{gate.RequiredShape}' tertutup di Lajur {lane}!");
                        Vector3 impactPos = Vector3.Lerp(transform.position, gate.transform.position, 0.30f) + Vector3.up * 0.95f;
                        SpawnGateCrashVfx(impactPos);
                        Crash();
                        break;
                    }
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || !isMounted || _isCrashing) return;

            // Deteksi tabrakan dengan gerbang yang tertutup
            RotatingBarrierGate gate = other.GetComponent<RotatingBarrierGate>() ?? other.GetComponentInParent<RotatingBarrierGate>();
            if (gate != null && !gate.IsOpen)
            {
                int lane = Mathf.RoundToInt(_currentVisualLane);
                if (gate.OnLane == lane)
                {
                    Debug.LogWarning($"[CapsulePod] CRASH! Kapsul menabrak gerbang '{gate.RequiredShape}' yang tertutup!");
                    Vector3 impactPos = Vector3.Lerp(transform.position, gate.transform.position, 0.30f) + Vector3.up * 0.95f;
                    SpawnGateCrashVfx(impactPos);
                    Crash();
                }
            }
        }

        public void SpawnGateCrashVfx(Vector3 worldPos)
        {
            if (!playGateCrashVfx) return;
            GameObject prefab = gateCrashVfxPrefab != null
                ? gateCrashVfxPrefab
                : Resources.Load<GameObject>("VFX/Prefabs/VFX_Pod_GateCrashCloud");
            if (prefab == null) return;

            GameObject inst = Instantiate(prefab, worldPos, Quaternion.identity);
            inst.transform.localScale = Vector3.one * Mathf.Max(0.25f, gateCrashVfxScale);
            foreach (var ps in inst.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Clear(true);
                ps.Play(true);
            }
            if (Application.isPlaying)
            {
                Destroy(inst, 2.5f);
            }
        }

        private void OnDisable()
        {
            if (isMounted)
            {
                Unmount(transform.position + Vector3.up * 0.5f);
            }
            StopEngineAudioLoop();
            if (VehicleOperatingHUD.HasInstance)
            {
                VehicleOperatingHUD.Instance.HideHUD();
            }
        }

        private void OnDestroy()
        {
            if (isMounted)
            {
                Unmount(transform.position + Vector3.up * 0.5f);
            }
            if (VehicleOperatingHUD.HasInstance)
            {
                VehicleOperatingHUD.Instance.HideHUD();
            }
        }
    }
}
