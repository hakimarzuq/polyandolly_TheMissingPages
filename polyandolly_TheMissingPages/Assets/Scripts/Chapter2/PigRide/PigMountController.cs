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
    /// Kontroler mengendarai babi ala Subway Surfers.
    /// - Saat dinaiki, babi LANGSUNG jalan melaju ke depan.
    /// - Saat tabrakan/mati: babi otomatis ulang dari awal dan LANGSUNG jalan lagi tanpa mengeluarkan pemain.
    /// - Mode Solo / Developer (Default): 1 gamepad / keyboard mengontrol setir kiri-kanan & lompat sekaligus.
    /// - Mode Release (Co-op 2 Player): Player 1 setir kiri-kanan, Player 2 lompat.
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

        [Header("Jump & Gravity")]
        [Tooltip("Tinggi lompatan babi.")]
        [SerializeField] private float jumpHeight = 2.2f;

        [Tooltip("Kekuatan gravitasi saat melompat.")]
        [SerializeField] private float gravity = 25f;

        [Header("Developer / Mode Settings")]
        [Tooltip("Jika true, 1 controller/keyboard mengendalikan babi sendiri (setir + lompat). Cocok saat developer mengerjakan solo. Jika false (versi rilis), dibagi untuk 2 orang (P1 setir, P2 lompat).")]
        [SerializeField] private bool developerSoloMode = true;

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
        public bool IsGrounded => (_controller != null && _controller.isGrounded) || (transform.position.y <= _startPosition.y + 0.15f);

        public bool IsSoloOrDeveloperMode
        {
            get
            {
                if (developerSoloMode) return true;
                return Gamepad.all.Count <= 1;
            }
            set => developerSoloMode = value;
        }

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

            try
            {
                HandleSteeringInput();
            }
            catch { }

            try
            {
                HandleJumpInput();
            }
            catch { }

            ExecuteMovement();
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
                GUI.Box(new Rect(x, y, width, height), "🎮 CO-OP MODE (RILIS): P1 [Stick/D-Pad] Ganti Jalur | P2 [A/Space] Lompat", _hudStyle);
            }
        }

        /// <summary>
        /// Input Mengemudi Jalur Kiri / Kanan.
        /// - Solo/Dev Mode: Gamepad 1 atau keyboard (A/D/Panah).
        /// - Co-op Mode (Rilis): Khusus Player 1 (Gamepad 1 atau A/D).
        /// </summary>
        private void HandleSteeringInput()
        {
            bool left = false;
            bool right = false;

            var kb = Keyboard.current;

            if (IsSoloOrDeveloperMode)
            {
                // Solo / Dev Mode: Input kemudi dari device mana pun
                if (kb != null)
                {
                    if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) left = true;
                    if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) right = true;
                }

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
                // Versi Rilis Co-op: Khusus Player 1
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
        /// Input Melompat (Jump).
        /// - Solo/Dev Mode: Gamepad 1 atau keyboard (Space / A / W).
        /// - Co-op Mode (Rilis): Khusus Player 2 (Gamepad 2 atau Panah Atas / Space).
        /// </summary>
        private void HandleJumpInput()
        {
            bool grounded = IsGrounded;

            if (grounded)
            {
                _verticalVelocity = -1f;
                bool jump = false;
                var kb = Keyboard.current;

                if (IsSoloOrDeveloperMode)
                {
                    // Solo / Dev Mode: Input lompat dari gamepad/keyboard yang sama
                    if (kb != null)
                    {
                        if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) jump = true;
                    }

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
                    // Versi Rilis Co-op: Khusus Player 2
                    if (kb != null)
                    {
                        if (kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) jump = true;
                    }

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

        /// <summary>
        /// Pergerakan babi maju secara mulus dan bebas halangan.
        /// Babi dipastikan SELALU melaju ke depan (forwardSpeed) segera setelah dinaiki.
        /// </summary>
        private void ExecuteMovement()
        {
            // Target posisi horizontal (X)
            float targetX = (_currentLane - 1) * laneDistance;
            Vector3 currentPos = transform.position;
            float newX = Mathf.MoveTowards(currentPos.x, targetX, laneChangeSpeed * Time.deltaTime);

            // Posisi vertikal (Y)
            float newY = currentPos.y + _verticalVelocity * Time.deltaTime;
            if (newY <= _startPosition.y)
            {
                newY = _startPosition.y;
                _verticalVelocity = 0f;
            }

            // Posisi maju (Z) - Maju terus secara konsisten
            float newZ = currentPos.z + forwardSpeed * Time.deltaTime;

            Vector3 targetPos = new Vector3(newX, newY, newZ);

            if (_controller != null && _controller.enabled)
            {
                Vector3 moveDelta = targetPos - currentPos;
                _controller.Move(moveDelta);

                // Fail-safe: Jika CharacterController macet karena collider/step apa pun, paksa koordinat maju!
                if (transform.position.z < newZ - 0.01f)
                {
                    transform.position = targetPos;
                }
            }
            else
            {
                transform.position = targetPos;
            }

            // Deteksi rintangan dan garis finish secara real-time
            CheckObstaclesAndFinish();

            // Perbarui posisi player tersembunyi agar kamera split-screen tetap mengikuti babi dengan presisi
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
        /// Babi LANGSUNG jalan melaju saat ini juga!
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
                for (int i = 0; i < players.Count; i++)
                {
                    var p = players[i];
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

                        // Sembunyikan visual dan matikan collider pemain
                        var renderers = p.GetComponentsInChildren<Renderer>(true);
                        foreach (var rend in renderers) rend.enabled = false;

                        var colliders = p.GetComponentsInChildren<Collider>(true);
                        foreach (var col in colliders) col.enabled = false;

                        // Beri sedikit offset posisi untuk masing-masing player (P1 kiri, P2 kanan)
                        p.transform.SetParent(transform, true);
                        p.transform.localPosition = new Vector3((i == 0 ? -0.4f : 0.4f), 1.2f, -0.2f);

                        _hiddenPlayers.Add(p);
                    }
                }
            }

            PlaySound(mountSound);
            OnRideStarted?.Invoke();
            Debug.Log("<color=green>[PigMountController]</color> Balapan Babi dimulai! Babi langsung jalan maju.");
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

            // Reset jalur ke tengah dan kecepatan vertikal ke 0
            _currentLane = 1;
            _verticalVelocity = 0f;

            // Sinkronisasi posisi player tersembunyi ke titik awal
            for (int i = 0; i < _hiddenPlayers.Count; i++)
            {
                if (_hiddenPlayers[i] != null)
                {
                    _hiddenPlayers[i].transform.position = transform.position;
                }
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
            OnFinishReached?.Invoke();
            Debug.Log("<color=green>[PigMountController]</color> Finish tercapai! Pemain turun dari babi.");

            RestorePlayers(transform.position);
        }

        private void RestorePlayers(Vector3 spawnCenter)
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

                    var cc = p.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = true;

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
