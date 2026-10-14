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

        [Header("Developer Mode System")]
        [Tooltip("Status Developer Mode. Jika OFF, berjalan normal mode rilis 2 player. Tekan [F1] untuk ON/OFF.")]
        [SerializeField] private bool developerMode = false;

        [Tooltip("Tantangan Babi Solo (Hanya berlaku saat Developer Mode ON). ON: 1 player mengontrol setir dan lompat. OFF: 2 player (P1 setir, P2 lompat). Tekan [F2] untuk ON/OFF.")]
        [SerializeField] private bool pigSoloChallenge = true;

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
        public bool IsJumping => _isJumping;
        public bool IsGrounded => !_isJumping && transform.position.y <= _startPosition.y + 0.12f;

        public bool DeveloperModeActive
        {
            get => developerMode;
            set => developerMode = value;
        }

        public bool PigSoloChallengeActive
        {
            get => pigSoloChallenge;
            set => pigSoloChallenge = value;
        }

        /// <summary>
        /// Mengecek apakah mode solo aktif:
        /// Syarat: Developer Mode HARUS NYALA (developerMode == true) DAN tantangan solo ON (pigSoloChallenge == true).
        /// Jika Developer Mode OFF, maka selalu berjalan sebagai mode rilis (2 Player).
        /// </summary>
        public bool IsSoloMode
        {
            get
            {
                if (developerMode && pigSoloChallenge) return true;
                return false;
            }
        }

        private CharacterController _controller;
        private int _currentLane = 1; // 0 = Kiri, 1 = Tengah, 2 = Kanan
        private float _verticalVelocity = 0f;
        private bool _isJumping = false;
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
            // 1. Cek Shortcut Toggle Developer Mode & Solo Mode
            CheckDeveloperModeShortcuts();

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
        }

        /// <summary>
        /// Toggle Developer Mode (F1 / Gamepad Select) dan Toggle Solo Mode (F2 / Gamepad DPad Up).
        /// Developer mode dinyalakan dulu, baru kemudian ada on/off tantangan babi.
        /// </summary>
        private void CheckDeveloperModeShortcuts()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;

            // F1: Toggle Developer Mode ON/OFF
            bool toggleDev = false;
            if (kb != null && (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame)) toggleDev = true;
            if (pad != null && pad.selectButton.wasPressedThisFrame) toggleDev = true;

            if (toggleDev)
            {
                developerMode = !developerMode;
                Debug.Log($"<color={(developerMode ? "green" : "yellow")}>[PigMountController]</color> Developer Mode: {(developerMode ? "AKTIF" : "NONAKTIF")}");
            }

            // F2: Toggle Tantangan Babi Solo ON/OFF (HANYA jika Developer Mode sudah ON)
            if (developerMode)
            {
                bool toggleSolo = false;
                if (kb != null && kb.f2Key.wasPressedThisFrame) toggleSolo = true;
                if (pad != null && pad.dpad.up.wasPressedThisFrame) toggleSolo = true;

                if (toggleSolo)
                {
                    pigSoloChallenge = !pigSoloChallenge;
                    Debug.Log($"<color={(pigSoloChallenge ? "cyan" : "magenta")}>[PigMountController]</color> Tantangan Babi Solo: {(pigSoloChallenge ? "SOLO (1 Player)" : "CO-OP (2 Player)")}");
                }
            }
        }

        private GUIStyle _hudBoxStyle;
        private GUIStyle _btnActiveStyle;
        private GUIStyle _btnInactiveStyle;
        private GUIStyle _textStyle;

        private void OnGUI()
        {
            InitHUDStyles();

            // Panel Developer Mode di pojok kiri atas
            float panelWidth = 420f;
            float panelHeight = developerMode ? 90f : 55f;
            float px = 15f;
            float py = 15f;

            GUI.Box(new Rect(px, py, panelWidth, panelHeight), GUIContent.none, _hudBoxStyle);

            // Baris 1: Tombol Toggle Developer Mode
            string devLabel = developerMode ? "🛠️ DEVELOPER MODE: [AKTIF]" : "⚙️ DEVELOPER MODE: [NONAKTIF]";
            GUIStyle devBtnStyle = developerMode ? _btnActiveStyle : _btnInactiveStyle;

            if (GUI.Button(new Rect(px + 10, py + 8, panelWidth - 20, 32), $"{devLabel} (Klik / F1)", devBtnStyle))
            {
                developerMode = !developerMode;
            }

            // Baris 2: Tombol Toggle Tantangan Babi Solo (Hanya muncul jika Developer Mode ON)
            if (developerMode)
            {
                string soloLabel = pigSoloChallenge ? "🎮 TANTANGAN BABI: [SOLO (1 Player)]" : "👥 TANTANGAN BABI: [CO-OP (2 Player)]";
                GUIStyle soloBtnStyle = pigSoloChallenge ? _btnActiveStyle : _btnInactiveStyle;

                if (GUI.Button(new Rect(px + 10, py + 46, panelWidth - 20, 32), $"{soloLabel} (Klik / F2)", soloBtnStyle))
                {
                    pigSoloChallenge = !pigSoloChallenge;
                }
            }

            // Banner Petunjuk saat sedang menaiki babi
            if (IsMounted)
            {
                float bWidth = 580f;
                float bHeight = 42f;
                float bx = (Screen.width - bWidth) * 0.5f;
                float by = 20f;

                GUI.Box(new Rect(bx, by, bWidth, bHeight), GUIContent.none, _hudBoxStyle);

                if (IsSoloMode)
                {
                    GUI.Label(new Rect(bx, by + 5, bWidth, 32), "🎮 SOLO DEV: [Stick/D-Pad/AD] Setir Jalur | [A / Space / W] Lompat", _textStyle);
                }
                else
                {
                    GUI.Label(new Rect(bx, by + 5, bWidth, 32), "👥 CO-OP RILIS: P1 (Poly) [Stick/AD] Setir | P2 (Olly) [A/Space] Lompat", _textStyle);
                }
            }
        }

        private void InitHUDStyles()
        {
            if (_hudBoxStyle == null)
            {
                Texture2D darkTex = new Texture2D(1, 1);
                darkTex.SetPixel(0, 0, new Color(0.08f, 0.08f, 0.12f, 0.88f));
                darkTex.Apply();

                _hudBoxStyle = new GUIStyle(GUI.skin.box);
                _hudBoxStyle.normal.background = darkTex;

                _btnActiveStyle = new GUIStyle(GUI.skin.button);
                _btnActiveStyle.fontSize = 13;
                _btnActiveStyle.fontStyle = FontStyle.Bold;
                _btnActiveStyle.normal.textColor = new Color(0.2f, 1f, 0.4f); // Lime green

                _btnInactiveStyle = new GUIStyle(GUI.skin.button);
                _btnInactiveStyle.fontSize = 13;
                _btnInactiveStyle.fontStyle = FontStyle.Bold;
                _btnInactiveStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);

                _textStyle = new GUIStyle();
                _textStyle.alignment = TextAnchor.MiddleCenter;
                _textStyle.fontSize = 15;
                _textStyle.fontStyle = FontStyle.Bold;
                _textStyle.normal.textColor = Color.white;
            }
        }

        /// <summary>
        /// Input Mengemudi Jalur Kiri / Kanan.
        /// - Solo Mode: Gamepad 1 atau keyboard (A/D/Panah).
        /// - Co-op Mode: Khusus Player 1 (Gamepad 1 atau A/D).
        /// </summary>
        private void HandleSteeringInput()
        {
            bool left = false;
            bool right = false;

            var kb = Keyboard.current;

            if (IsSoloMode)
            {
                // Solo Mode: Semua input kemudi diterima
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
        /// Input Melompat (Jump) dengan penanganan fisika yang tidak akan terpotong di tengah lompatan.
        /// </summary>
        private void HandleJumpInput()
        {
            // Jika sedang melompat di udara, teruskan kurangi kecepatan vertikal dengan gravitasi
            if (_isJumping)
            {
                _verticalVelocity -= gravity * Time.deltaTime;
                return;
            }

            // Cek apakah babi berada di tanah dan siap melompat
            bool canJump = transform.position.y <= _startPosition.y + 0.15f;

            if (canJump)
            {
                _verticalVelocity = -1f;
                bool jumpTriggered = false;
                var kb = Keyboard.current;

                if (IsSoloMode)
                {
                    // Solo Mode: Tombol lompat diterima dari controller atau keyboard manapun
                    if (kb != null)
                    {
                        if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                        {
                            jumpTriggered = true;
                        }
                    }

                    if (Gamepad.current != null)
                    {
                        if (Gamepad.current.buttonSouth.wasPressedThisFrame || // [A] Xbox / [X] PS
                            Gamepad.current.buttonNorth.wasPressedThisFrame || // [Y] Xbox / [Triangle] PS
                            Gamepad.current.buttonEast.wasPressedThisFrame ||  // [B] Xbox / [Circle] PS
                            Gamepad.current.buttonWest.wasPressedThisFrame ||  // [X] Xbox / [Square] PS
                            Gamepad.current.rightShoulder.wasPressedThisFrame) // [RB]
                        {
                            jumpTriggered = true;
                        }
                    }

                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        var pad = Gamepad.all[i];
                        if (pad != null)
                        {
                            if (pad.buttonSouth.wasPressedThisFrame ||
                                pad.buttonNorth.wasPressedThisFrame ||
                                pad.buttonEast.wasPressedThisFrame ||
                                pad.buttonWest.wasPressedThisFrame ||
                                pad.rightShoulder.wasPressedThisFrame)
                            {
                                jumpTriggered = true;
                            }
                        }
                    }
                }
                else
                {
                    // Versi Rilis Co-op: Khusus Player 2
                    if (kb != null)
                    {
                        if (kb.spaceKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                        {
                            jumpTriggered = true;
                        }
                    }

                    if (Gamepad.all.Count > 1 && Gamepad.all[1] != null)
                    {
                        var p2Pad = Gamepad.all[1];
                        if (p2Pad.buttonSouth.wasPressedThisFrame ||
                            p2Pad.buttonNorth.wasPressedThisFrame ||
                            p2Pad.buttonEast.wasPressedThisFrame ||
                            p2Pad.buttonWest.wasPressedThisFrame ||
                            p2Pad.rightShoulder.wasPressedThisFrame)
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
            int targetLane = _currentLane + direction;
            if (targetLane >= 0 && targetLane <= 2)
            {
                _currentLane = targetLane;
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

            // 2. Posisi vertikal (Y)
            float newY = currentPos.y + _verticalVelocity * Time.deltaTime;

            // Jika mendarat kembali ke lantai awal
            if (newY <= _startPosition.y)
            {
                newY = _startPosition.y;
                if (_verticalVelocity <= 0f)
                {
                    _verticalVelocity = 0f;
                    _isJumping = false; // Reset status lompat saat menyentuh tanah
                }
            }

            // 3. Posisi maju (Z)
            float newZ = currentPos.z + forwardSpeed * Time.deltaTime;

            Vector3 targetPos = new Vector3(newX, newY, newZ);

            if (_controller != null && _controller.enabled)
            {
                Vector3 moveDelta = targetPos - currentPos;
                _controller.Move(moveDelta);

                // Fail-safe: Pastikan Z maju dan Y naik saat melompat tanpa terhambat
                if (transform.position.z < newZ - 0.01f || Mathf.Abs(transform.position.y - newY) > 0.15f)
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
            if (IsMounted) return;

            IsMounted = true;
            _currentLane = 1;
            _verticalVelocity = 0f;
            _isJumping = false;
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

                        // Tempatkan di atas babi
                        p.transform.SetParent(transform, true);
                        p.transform.localPosition = new Vector3((i == 0 ? -0.4f : 0.4f), 1.2f, -0.2f);

                        _hiddenPlayers.Add(p);
                    }
                }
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

            // Reset jalur ke tengah dan reset lompatan
            _currentLane = 1;
            _verticalVelocity = 0f;
            _isJumping = false;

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
