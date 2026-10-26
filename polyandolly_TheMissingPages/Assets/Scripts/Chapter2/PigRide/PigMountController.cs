using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Chapter1.Common;
using PolyAndOlly.Player;
using PolyAndOlly.Core;
using PolyAndOlly.Cameras;
using PolyAndOlly.UI;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Kontroler balapan babi ala Subway Surfers.
    /// - Saat dinaiki (lewat tombol X di gamepad / E di keyboard), babi LANGSUNG jalan melaju ke depan.
    /// - Saat tabrakan/mati: babi otomatis ulang dari awal dan LANGSUNG jalan lagi tanpa mengeluarkan pemain.
    /// - Developer Mode: Harus dinyalakan terlebih dahulu (F1 / Klik Layar / Tombol Select),
    ///   baru kemudian tantangan babi memiliki toggle ON/OFF untuk Solo (1 Player) vs Co-op (2 Player).
    /// - Versi Rilis / Dev Mode OFF: Normal 2 Player (P1 setir kiri-kanan, P2 lompat).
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
        [SerializeField] private float laneChangeSpeed = 14f;

        [Header("Jump & Gravity")]
        [Tooltip("Tinggi lompatan babi (dibuat tinggi agar jelas melompati balok).")]
        [SerializeField] private float jumpHeight = 3.2f;

        [Tooltip("Kekuatan gravitasi saat melompat.")]
        [SerializeField] private float gravity = 26f;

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
        public bool IsFinished { get; private set; }
        public bool IsJumping => _isJumping;
        public bool IsGrounded => !_isJumping && transform.position.y <= _startPosition.y + 0.12f;
        public bool IsAirborne => _isJumping || transform.position.y > _startPosition.y + 0.15f;
        public bool IsShiftingLane => _isShiftingLane;

        private CharacterController _controller;
        private int _currentLane = 1; // 0 = Kiri, 1 = Tengah, 2 = Kanan
        private float _verticalVelocity = 0f;
        private bool _isJumping = false;
        private bool _isShiftingLane = false;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private readonly List<GameObject> _hiddenPlayers = new List<GameObject>();
        private BasePlayerController _polyPlayer;
        private BasePlayerController _ollyPlayer;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _startPosition = transform.position;
            _startRotation = transform.rotation;

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            // PENTING: Nonaktifkan semua collider solid pada anak babi agar CharacterController tidak terhambat
            var childColliders = GetComponentsInChildren<Collider>(true);
            foreach (var col in childColliders)
            {
                if (col != _controller && !col.isTrigger)
                {
                    col.enabled = false;
                }
            }

            // Pastikan rel hiasan tidak memblokir pergerakan babi
            if (transform.parent != null)
            {
                var tracks = transform.parent.Find("Tracks");
                if (tracks != null)
                {
                    var railColliders = tracks.GetComponentsInChildren<Collider>();
                    foreach (var rc in railColliders)
                    {
                        if (rc.gameObject.name != "Track_Ground")
                        {
                            rc.isTrigger = true;
                        }
                    }
                }
            }
        }

        private void Update()
        {
            if (!IsMounted) return;

            // 2. Input Mengemudi (Kiri / Kanan)
            try
            {
                HandleSteeringInput();
            }
            catch { }

            // 3. Input Lompat (Jump)
            try
            {
                HandleJumpInput();
            }
            catch { }

            // 4. Eksekusi Pergerakan Maju, Geser Jalur, dan Lompatan
            ExecuteMovement();

            // 5. Update Modern HUD Banner
            UpdatePigHUD();
        }

        private void UpdatePigHUD()
        {
            if (!IsMounted)
            {
                if (VehicleOperatingHUD.HasInstance)
                {
                    VehicleOperatingHUD.Instance.HideHUD();
                }
                return;
            }

            if (_polyPlayer == null) _polyPlayer = Object.FindFirstObjectByType<PolyController>();
            if (_ollyPlayer == null) _ollyPlayer = Object.FindFirstObjectByType<OllyController>();

            VehicleOperatingHUD.Instance.ShowPigRideHUD(_polyPlayer, _ollyPlayer);
        }

        private void HidePigHUD()
        {
            if (VehicleOperatingHUD.HasInstance)
            {
                VehicleOperatingHUD.Instance.HideHUD();
            }
        }

        private void OnDisable()
        {
            HidePigHUD();
        }

        private void OnDestroy()
        {
            HidePigHUD();
        }

        /// <summary>
        /// Input Mengemudi Jalur Kiri / Kanan.
        /// Khusus Player 1 (Poly): Keyboard [A] / [D] atau Gamepad 1 (Left Stick / D-Pad).
        /// ATURAN 1 TASK: Jika babi sedang melompat / di udara atau sedang bergeser jalur, input kemudi DITOLAK!
        /// </summary>
        private void HandleSteeringInput()
        {
            // Babi cuma bisa satu task: Tidak bisa geser jalur saat melompat atau saat sedang bergeser jalur
            if (IsAirborne || _isShiftingLane) return;

            bool left = false;
            bool right = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame) left = true;
                if (kb.dKey.wasPressedThisFrame) right = true;
            }

            if (Gamepad.all.Count > 0 && Gamepad.all[0] != null)
            {
                var p1Pad = Gamepad.all[0];
                if (p1Pad.dpad.left.wasPressedThisFrame || p1Pad.leftStick.left.wasPressedThisFrame) left = true;
                if (p1Pad.dpad.right.wasPressedThisFrame || p1Pad.leftStick.right.wasPressedThisFrame) right = true;
            }

            try
            {
                if (Input.GetKeyDown(KeyCode.A)) left = true;
                if (Input.GetKeyDown(KeyCode.D)) right = true;
            }
            catch { }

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
        /// Input Melompat (Jump).
        /// Khusus Player 2 (Olly): Keyboard [ENTER] / [KeypadEnter] atau Gamepad 2 [A] (buttonSouth).
        /// PENTING: Player 1 (Poly) TIDAK BISA MELOMPAT. Tombol [Space] TIDAK ADA EFEK APA-APA dan TIDAK AKAN LOMPAT!
        /// ATURAN 1 TASK: Jika babi sedang dalam proses geser jalur, input lompat DITOLAK!
        /// </summary>
        private void HandleJumpInput()
        {
            // Jika sedang melompat di udara, teruskan kurangi kecepatan vertikal dengan gravitasi
            if (_isJumping)
            {
                _verticalVelocity -= gravity * Time.deltaTime;
                return;
            }

            // Babi cuma bisa satu task: Jika sedang bergeser jalur, pemain DILARANG melompat!
            if (_isShiftingLane) return;

            // Cek apakah babi berada di tanah dan siap melompat
            bool canJump = transform.position.y <= _startPosition.y + 0.15f;

            if (canJump)
            {
                _verticalVelocity = -1f;
                bool jumpTriggered = false;

                // Input Keyboard: Khusus Player 2 (Olly) dengan tombol [ENTER] / [KeypadEnter]
                // [Space] SENGJA TIDAK TERDAFTAR agar Poly tidak bisa melompat dengan Spasi!
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    {
                        jumpTriggered = true;
                    }
                }

                try
                {
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    {
                        jumpTriggered = true;
                    }
                }
                catch { }

                // Gamepad Player 2 (Olly): Tombol [A] (buttonSouth)
                if (Gamepad.all.Count > 1)
                {
                    for (int i = 1; i < Gamepad.all.Count; i++)
                    {
                        var p2Pad = Gamepad.all[i];
                        if (p2Pad != null && p2Pad.buttonSouth.wasPressedThisFrame)
                        {
                            jumpTriggered = true;
                        }
                    }
                }
                else if (Gamepad.all.Count == 1)
                {
                    // Jika hanya 1 gamepad dan karakter yang dipilih Olly
                    if (PolyAndOlly.Core.GameData.SelectedPlayerType == PlayerType.Olly)
                    {
                        if (Gamepad.all[0].buttonSouth.wasPressedThisFrame)
                        {
                            jumpTriggered = true;
                        }
                    }
                }

                if (jumpTriggered)
                {
                    _isJumping = true;
                    _verticalVelocity = Mathf.Sqrt(2f * jumpHeight * gravity);
                    PlaySound(jumpSound);
                    Debug.Log($"<color=cyan>[PigMountController]</color> Babi LOMPAT! Kecepatan lompat: {_verticalVelocity:F1}");
                }
            }
            else
            {
                // Jatuh bebas jika berada di atas tanah
                _verticalVelocity -= gravity * Time.deltaTime;
            }
        }

        private void ChangeLane(int direction)
        {
            // Babi cuma bisa satu task: Jangan ganti jalur jika sedang di udara atau sedang bergeser jalur
            if (IsAirborne || _isShiftingLane) return;

            int targetLane = _currentLane + direction;
            if (targetLane >= 0 && targetLane <= 2)
            {
                _currentLane = targetLane;
                _isShiftingLane = true;
            }
        }

        /// <summary>
        /// Pergerakan babi maju secara mulus dan lompatan fisik yang nyata.
        /// </summary>
        private void ExecuteMovement()
        {
            // 1. Target horizontal (X)
            float targetX = (_currentLane - 1) * laneDistance;
            Vector3 currentPos = transform.position;
            float newX = Mathf.MoveTowards(currentPos.x, targetX, laneChangeSpeed * Time.deltaTime);

            if (Mathf.Abs(newX - targetX) <= 0.03f)
            {
                newX = targetX;
                _isShiftingLane = false; // Task geser jalur selesai
            }
            else
            {
                _isShiftingLane = true; // Task geser jalur sedang aktif
            }

            // 2. Posisi vertikal (Y)
            float newY = currentPos.y + _verticalVelocity * Time.deltaTime;

            // Jika mendarat kembali ke lantai awal
            if (newY <= _startPosition.y)
            {
                newY = _startPosition.y;
                if (_verticalVelocity <= 0f)
                {
                    _verticalVelocity = 0f;
                    _isJumping = false; // Task melompat selesai saat menyentuh tanah
                }
            }

            // 3. Posisi maju (Z)
            float newZ = currentPos.z + forwardSpeed * Time.deltaTime;

            Vector3 targetPos = new Vector3(newX, newY, newZ);

            if (_controller != null && _controller.enabled)
            {
                Vector3 moveDelta = targetPos - currentPos;
                _controller.Move(moveDelta);

                // Fail-safe: Pastikan Z maju, Y naik saat melompat, dan X tepat sasaran tanpa macet
                if (transform.position.z < newZ - 0.01f || Mathf.Abs(transform.position.y - newY) > 0.15f || Mathf.Abs(transform.position.x - newX) > 0.05f)
                {
                    transform.position = targetPos;
                }
            }
            else
            {
                transform.position = targetPos;
            }

            // Deteksi rintangan dan garis finish
            CheckObstaclesAndFinish();

            // Sinkronisasi posisi pemain di punggung babi
            for (int i = 0; i < _hiddenPlayers.Count; i++)
            {
                if (_hiddenPlayers[i] != null)
                {
                    _hiddenPlayers[i].transform.position = transform.position;
                }
            }
        }

        private void CheckObstaclesAndFinish()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 0.7f, 1.2f);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i];
                if (col == null || col == _controller || col.transform.IsChildOf(transform)) continue;

                var finish = col.GetComponent<PigFinishLine>() ?? col.GetComponentInParent<PigFinishLine>();
                if (finish != null)
                {
                    Finish();
                    return;
                }

                var obs = col.GetComponent<PigObstacle>() ?? col.GetComponentInParent<PigObstacle>();
                if (obs != null && IsMounted)
                {
                    if (obs.HeightType == ObstacleHeightType.High)
                    {
                        Crash();
                        return;
                    }
                    else if (obs.HeightType == ObstacleHeightType.Low && IsGrounded)
                    {
                        Crash();
                        return;
                    }
                }
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!IsMounted || hit == null || hit.gameObject == null) return;

            var finish = hit.gameObject.GetComponent<PigFinishLine>() ?? hit.gameObject.GetComponentInParent<PigFinishLine>();
            if (finish != null)
            {
                Finish();
                return;
            }

            var obs = hit.gameObject.GetComponent<PigObstacle>() ?? hit.gameObject.GetComponentInParent<PigObstacle>();
            if (obs != null)
            {
                if (obs.HeightType == ObstacleHeightType.High)
                {
                    Crash();
                }
                else if (obs.HeightType == ObstacleHeightType.Low && IsGrounded)
                {
                    Crash();
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsMounted || other == null) return;

            var finish = other.GetComponent<PigFinishLine>() ?? other.GetComponentInParent<PigFinishLine>();
            if (finish != null)
            {
                Finish();
                return;
            }

            var obs = other.GetComponent<PigObstacle>() ?? other.GetComponentInParent<PigObstacle>();
            if (obs != null)
            {
                if (obs.HeightType == ObstacleHeightType.High)
                {
                    Crash();
                }
                else if (obs.HeightType == ObstacleHeightType.Low && IsGrounded)
                {
                    Crash();
                }
            }
        }

        /// <summary>
        /// Memulai menunggangi babi (Player di-hide / masuk ke dalam babi).
        /// Babi LANGSUNG jalan melaju saat pemain menekan tombol naik!
        /// </summary>
        public void Mount(List<GameObject> players)
        {
            if (IsMounted || IsFinished) return;

            IsMounted = true;
            _currentLane = 1;
            _verticalVelocity = 0f;
            _isJumping = false;
            _isShiftingLane = false;
            _hiddenPlayers.Clear();
            _polyPlayer = null;
            _ollyPlayer = null;

            if (players != null)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    var p = players[i];
                    if (p != null)
                    {
                        var bpc = p.GetComponent<BasePlayerController>();
                        if (bpc != null)
                        {
                            if (bpc.Type == PlayerType.Poly) _polyPlayer = bpc;
                            else if (bpc.Type == PlayerType.Olly) _ollyPlayer = bpc;
                        }
                        if (bpc != null)
                        {
                            bpc.IsMountedVehicle = true;
                            bpc.IsMovementLocked = true;
                            bpc.SetInputActive(false);
                        }

                        var cc = p.GetComponent<CharacterController>();
                        if (cc != null) cc.enabled = false;

                        var rb = p.GetComponent<Rigidbody>();
                        if (rb != null)
                        {
                            rb.isKinematic = true;
                            rb.useGravity = false;
                            rb.linearVelocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                        }

                        // Sembunyikan visual dan matikan collider pemain
                        var renderers = p.GetComponentsInChildren<Renderer>(true);
                        foreach (var rend in renderers) rend.enabled = false;

                        var colliders = p.GetComponentsInChildren<Collider>(true);
                        foreach (var col in colliders) col.enabled = false;

                        // Tempatkan di atas babi
                        p.transform.SetParent(transform, true);
                        p.transform.localPosition = new Vector3((i == 0 ? -0.4f : 0.4f), 1.2f, -0.2f);

                        _hiddenPlayers.Add(p);
                    }
                }
            }

            // Arahkan orbit shared camera ke arah lari babi
            var splitScreen = Object.FindAnyObjectByType<DynamicSplitScreen>();
            if (splitScreen != null)
            {
                splitScreen.ResetSharedOrbit(transform.eulerAngles.y, 22f);
            }

            PlaySound(mountSound);
            OnRideStarted?.Invoke();
            Debug.Log("<color=green>[PigMountController]</color> Pemain menaiki babi! Babi langsung jalan melaju.");
        }

        /// <summary>
        /// Dipanggil saat menabrak rintangan balok (Player mati / crash).
        /// Babi OTOMATIS reset ke titik awal dan LANGSUNG JALAN LAGI! Pemain tetap di atas babi.
        /// </summary>
        public void Crash()
        {
            if (!IsMounted) return;

            PlaySound(crashSound);
            OnCrashed?.Invoke();

            Debug.Log("<color=yellow>[PigMountController]</color> Babi crash! Ulang dari awal dan LANGSUNG JALAN LAGI.");

            // Kembalikan babi ke titik awal
            if (_controller != null) _controller.enabled = false;
            transform.position = _startPosition;
            transform.rotation = _startRotation;
            if (_controller != null) _controller.enabled = true;

            // Reset jalur ke tengah dan reset lompatan & pergeseran jalur
            _currentLane = 1;
            _verticalVelocity = 0f;
            _isJumping = false;
            _isShiftingLane = false;

            // Sinkronisasi posisi player tersembunyi ke titik awal
            for (int i = 0; i < _hiddenPlayers.Count; i++)
            {
                if (_hiddenPlayers[i] != null)
                {
                    _hiddenPlayers[i].transform.position = transform.position;
                }
            }

            // Kembalikan sudut orbit kamera ke arah lintasan babi
            var splitScreen = Object.FindAnyObjectByType<DynamicSplitScreen>();
            if (splitScreen != null)
            {
                splitScreen.ResetSharedOrbit(transform.eulerAngles.y, 22f);
            }

            // PENTING: Babi TETAP dalam keadaan IsMounted = true sehingga langsung melaju lagi dari titik awal!
        }

        /// <summary>
        /// Dipanggil HANYA saat mencapai garis finish lintasan babi.
        /// Menurunkan pemain dan mengembalikan kontrol asli.
        /// </summary>
        public void Finish()
        {
            if (!IsMounted) return;

            IsMounted = false;
            IsFinished = true;
            _isJumping = false;
            _isShiftingLane = false;
            HidePigHUD();
            OnFinishReached?.Invoke();
            Debug.Log("<color=green>[PigMountController]</color> Finish tercapai! Pemain turun dari babi.");

            var prompt = GetComponentInChildren<PigInteractionPrompt>(true);
            if (prompt != null)
            {
                prompt.DisablePrompt();
            }

            RestorePlayers(transform.position);
        }

        private void RestorePlayers(Vector3 spawnCenter)
        {
            HidePigHUD();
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

                    var cc = p.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = true;

                    var bpc = p.GetComponent<BasePlayerController>();
                    if (bpc != null)
                    {
                        bpc.IsMountedVehicle = false;
                        bpc.IsMovementLocked = false;
                        bpc.enabled = true;
                        bpc.SetInputActive(true);
                    }

                    var rb = p.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                        rb.useGravity = true;
                    }

                    p.transform.position = spawnCenter + new Vector3((i == 0 ? -1.5f : 1.5f), 0.2f, 0f);
                }
            }
            _hiddenPlayers.Clear();

            // Kembalikan konfigurasi kontrol karakter sesuai CoopInputManager yang sudah benar
            var cim = Object.FindAnyObjectByType<PolyAndOlly.Core.CoopInputManager>();
            if (cim != null)
            {
                cim.ApplyCharacterInputAssignment();
            }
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
