using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using Chapter1.Common;

namespace PolyAndOlly.Core
{
    /// <summary>
    /// Developer Tool untuk pengujian gameplay dengan 1 controller ala Chapter 1.
    /// Diaktifkan dengan tombol Keyboard [F1] atau kombinasi Xbox controller: [X, X, Y, Y, B, B, A, A].
    /// 
    /// Fitur:
    /// 1. Pindah Karakter (Swap Player) tanpa mereset posisi pemain.
    /// 2. Anti Mati (God Mode / Invincible).
    /// 3. Toggle Challenge Pig Solo (1 Player) vs Co-op (2 Player) menggunakan [F2].
    /// 4. Teleportasi ke Checkpoint berikutnya / sebelumnya.
    /// 5. Bawa partner ke samping pemain aktif (Teleport Partner to Me).
    /// </summary>
    [DisallowMultipleComponent]
    public class DeveloperModeManager : MonoBehaviour
    {
        public static DeveloperModeManager Instance { get; private set; }

        public static bool IsDeveloperModeActive { get; private set; } = false;
        public static bool IsGodMode { get; set; } = false;
        public static bool IsPigSoloChallenge { get; set; } = true;

        // Sequence: X, X, Y, Y, B, B, A, A
        private enum CheatButton
        {
            X, // buttonWest
            Y, // buttonNorth
            B, // buttonEast
            A  // buttonSouth
        }

        private static readonly CheatButton[] UnlockSequence = new CheatButton[]
        {
            CheatButton.X, CheatButton.X,
            CheatButton.Y, CheatButton.Y,
            CheatButton.B, CheatButton.B,
            CheatButton.A, CheatButton.A
        };

        private int sequenceIndex = 0;
        private float lastSequenceInputTime = 0f;
        private const float SequenceTimeout = 4.0f;

        // Checkpoint navigation
        private List<SimpleCheckpoint> cachedCheckpoints = new List<SimpleCheckpoint>();
        private int currentCpIndex = 0;

        // Toast feedback
        private static string toastMessage = "";
        private static float toastTimer = 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance == null)
            {
                GameObject devGO = new GameObject("[DEVELOPER_MODE_MANAGER]");
                DontDestroyOnLoad(devGO);
                devGO.AddComponent<DeveloperModeManager>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            PollCheatCode();

            if (IsDeveloperModeActive)
            {
                PollDeveloperControls();
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
            }
        }

        #region Cheat Code Detection (X, X, Y, Y, B, B, A, A / F1)

        private void PollCheatCode()
        {
            // Keyboard quick toggle: F1 or Backquote
            if (Keyboard.current != null)
            {
                if (Keyboard.current.f1Key.wasPressedThisFrame || Keyboard.current.backquoteKey.wasPressedThisFrame)
                {
                    ToggleDeveloperMode();
                    return;
                }

                // Jika tombol F2 ditekan saat Developer Mode masih mati, ingatkan pemain
                if (!IsDeveloperModeActive && Keyboard.current.f2Key.wasPressedThisFrame)
                {
                    ShowToast("ℹ️ Aktifkan Developer Mode dahulu dengan [F1], lalu tekan [F2] untuk Challenge Pig.", 3.5f);
                }
            }

            Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            if (pad == null) return;

            CheatButton? pressed = null;
            if (pad.buttonWest.wasPressedThisFrame) pressed = CheatButton.X;
            else if (pad.buttonNorth.wasPressedThisFrame) pressed = CheatButton.Y;
            else if (pad.buttonEast.wasPressedThisFrame) pressed = CheatButton.B;
            else if (pad.buttonSouth.wasPressedThisFrame) pressed = CheatButton.A;

            if (pressed.HasValue)
            {
                if (Time.unscaledTime - lastSequenceInputTime > SequenceTimeout)
                {
                    sequenceIndex = 0;
                }
                lastSequenceInputTime = Time.unscaledTime;

                if (pressed.Value == UnlockSequence[sequenceIndex])
                {
                    sequenceIndex++;
                    if (sequenceIndex >= UnlockSequence.Length)
                    {
                        sequenceIndex = 0;
                        ToggleDeveloperMode();
                    }
                }
                else
                {
                    sequenceIndex = (pressed.Value == UnlockSequence[0]) ? 1 : 0;
                }
            }
        }

        public void ToggleDeveloperMode()
        {
            IsDeveloperModeActive = !IsDeveloperModeActive;
            if (IsDeveloperModeActive)
            {
                RefreshCheckpoints();
                ShowToast("🛠️ DEVELOPER MODE: DIAKTIFKAN!\n(Tekan [F2] untuk Ganti Mode Challenge Pig)", 4.0f);
                Debug.Log("<color=green>[DeveloperMode]</color> DEVELOPER MODE DIAKTIFKAN!");
            }
            else
            {
                ShowToast("DEVELOPER MODE: DIMATIKAN", 2.5f);
                Debug.Log("<color=yellow>[DeveloperMode]</color> DEVELOPER MODE DIMATIKAN.");
            }
        }

        #endregion

        #region Developer Actions

        private void PollDeveloperControls()
        {
            Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
            Keyboard kb = Keyboard.current;

            // 1. PINDAH CHARACTER: [L3 / Stick Click] atau [Select / View] atau [Tab]
            bool swapPressed = false;
            if (pad != null && (pad.leftStickButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame))
            {
                swapPressed = true;
            }
            if (kb != null && kb.tabKey.wasPressedThisFrame)
            {
                swapPressed = true;
            }

            if (swapPressed)
            {
                SwapPlayer();
            }

            // 2. TOGGLE CHALLENGE PIG (SOLO / CO-OP): [F2]
            bool pigChallengePressed = false;
            if (kb != null && kb.f2Key.wasPressedThisFrame) pigChallengePressed = true;
            if (pad != null && pad.dpad.up.wasPressedThisFrame && pad.buttonNorth.wasPressedThisFrame) pigChallengePressed = true;

            if (pigChallengePressed)
            {
                TogglePigChallenge();
            }

            // 3. TOGGLE ANTI MATI (GOD MODE): [D-Pad Up] atau [F4] / [G]
            bool godPressed = false;
            if (pad != null && pad.dpad.up.wasPressedThisFrame && !pad.buttonNorth.isPressed) godPressed = true;
            if (kb != null && (kb.f4Key.wasPressedThisFrame || kb.gKey.wasPressedThisFrame)) godPressed = true;

            if (godPressed)
            {
                ToggleGodMode();
            }

            // 4. TELEPORT KE CHECKPOINT BERIKUTNYA: [D-Pad Right] atau [F6] / [PageDown]
            bool nextCpPressed = false;
            if (pad != null && pad.dpad.right.wasPressedThisFrame) nextCpPressed = true;
            if (kb != null && (kb.f6Key.wasPressedThisFrame || kb.pageDownKey.wasPressedThisFrame)) nextCpPressed = true;

            if (nextCpPressed)
            {
                TeleportToCheckpoint(1);
            }

            // 5. TELEPORT KE CHECKPOINT SEBELUMNYA: [D-Pad Left] atau [F5] / [PageUp]
            bool prevCpPressed = false;
            if (pad != null && pad.dpad.left.wasPressedThisFrame) prevCpPressed = true;
            if (kb != null && (kb.f5Key.wasPressedThisFrame || kb.pageUpKey.wasPressedThisFrame)) prevCpPressed = true;

            if (prevCpPressed)
            {
                TeleportToCheckpoint(-1);
            }

            // 6. BAWA PARTNER KE SINI: [D-Pad Down] atau [T]
            bool bringPartnerPressed = false;
            if (pad != null && pad.dpad.down.wasPressedThisFrame) bringPartnerPressed = true;
            if (kb != null && kb.tKey.wasPressedThisFrame) bringPartnerPressed = true;

            if (bringPartnerPressed)
            {
                BringPartnerToActivePlayer();
            }
        }

        public static void TogglePigChallenge()
        {
            IsPigSoloChallenge = !IsPigSoloChallenge;
            if (IsPigSoloChallenge)
            {
                ShowToast("🐷 CHALLENGE PIG: [SOLO (1 Player)]\n1 Controller mengendalikan Setir & Lompat", 3.0f);
                Debug.Log("<color=cyan>[DeveloperMode]</color> Challenge Pig: SOLO (1 Player)");
            }
            else
            {
                ShowToast("👥 CHALLENGE PIG: [CO-OP (2 Player)]\nP1 Setir | P2 Lompat (Versi Rilis)", 3.0f);
                Debug.Log("<color=yellow>[DeveloperMode]</color> Challenge Pig: CO-OP (2 Player)");
            }
        }

        /// <summary>
        /// Mengganti kontrol antara Poly dan Olly tanpa mereset posisi pemain sama sekali!
        /// </summary>
        public void SwapPlayer()
        {
            var cim = FindAnyObjectByType<CoopInputManager>();
            if (cim != null)
            {
                PlayerType current = GameData.SelectedPlayerType;
                PlayerType newType = (current == PlayerType.Poly) ? PlayerType.Olly : PlayerType.Poly;
                GameData.SelectedPlayerType = newType;
                cim.ApplyCharacterInputAssignment();
                ShowToast($"🔄 KARAKTER AKTIF: [{newType.ToString().ToUpper()}]\n(Posisi pemain tetap aman tanpa reset)", 2.5f);
            }
            else
            {
                ShowToast("Gagal: CoopInputManager tidak ditemukan di scene!", 2.0f);
            }
        }

        /// <summary>
        /// Mengaktifkan atau mematikan Anti Mati (God Mode).
        /// </summary>
        public void ToggleGodMode()
        {
            IsGodMode = !IsGodMode;
            if (IsGodMode)
            {
                ShowToast("🛡️ ANTI MATI: AKTIF! (Immortal / Bebas Bahaya Air & Jurang)", 3.0f);
            }
            else
            {
                ShowToast("🛡️ ANTI MATI: NONAKTIF", 2.0f);
            }
        }

        /// <summary>
        /// Menemukan semua checkpoint di scene dan mengurutkannya dari awal sampai akhir.
        /// </summary>
        private void RefreshCheckpoints()
        {
            cachedCheckpoints.Clear();
#if UNITY_6000_0_OR_NEWER
            var found = FindObjectsByType<SimpleCheckpoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
            var found = FindObjectsOfType<SimpleCheckpoint>();
#endif
            cachedCheckpoints.AddRange(found);

            cachedCheckpoints.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

            if (PlayerRespawnSystem.ActiveCheckpoint != null)
            {
                int idx = cachedCheckpoints.IndexOf(PlayerRespawnSystem.ActiveCheckpoint);
                if (idx != -1) currentCpIndex = idx;
            }
        }

        /// <summary>
        /// Memindahkan kedua pemain ke checkpoint tujuan.
        /// </summary>
        public void TeleportToCheckpoint(int step)
        {
            RefreshCheckpoints();
            if (cachedCheckpoints.Count == 0)
            {
                ShowToast("Tidak ada Checkpoint ditemukan di scene!", 2.0f);
                return;
            }

            currentCpIndex = Mathf.Clamp(currentCpIndex + step, 0, cachedCheckpoints.Count - 1);
            SimpleCheckpoint targetCp = cachedCheckpoints[currentCpIndex];

            var poly = GameObject.Find("Poly");
            var olly = GameObject.Find("Olly");

            Vector3 spawnP1 = targetCp.GetSpawnPosition(1) + Vector3.up * 0.2f;
            Vector3 spawnP2 = targetCp.GetSpawnPosition(2) + Vector3.up * 0.2f;

            if (poly != null)
            {
                poly.transform.position = spawnP1;
                var rb = poly.GetComponent<Rigidbody>();
                if (rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    rb.linearVelocity = Vector3.zero;
#else
                    rb.velocity = Vector3.zero;
#endif
                    rb.angularVelocity = Vector3.zero;
                }
            }

            if (olly != null)
            {
                olly.transform.position = spawnP2;
                var rb = olly.GetComponent<Rigidbody>();
                if (rb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    rb.linearVelocity = Vector3.zero;
#else
                    rb.velocity = Vector3.zero;
#endif
                    rb.angularVelocity = Vector3.zero;
                }
            }

            targetCp.Activate();
            ShowToast($"📍 TELEPORT KE: {targetCp.gameObject.name} ({currentCpIndex + 1}/{cachedCheckpoints.Count})", 3.0f);
        }

        /// <summary>
        /// Membawa partner ke samping pemain yang sedang aktif.
        /// </summary>
        public void BringPartnerToActivePlayer()
        {
            var poly = GameObject.Find("Poly");
            var olly = GameObject.Find("Olly");

            if (poly == null || olly == null) return;

            bool isPolyActive = GameData.IsPoly;
            GameObject activeObj = isPolyActive ? poly : olly;
            GameObject inactiveObj = isPolyActive ? olly : poly;

            Vector3 offset = activeObj.transform.right * 1.5f;
            inactiveObj.transform.position = activeObj.transform.position + offset;

            var rb = inactiveObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = Vector3.zero;
#else
                rb.velocity = Vector3.zero;
#endif
            }

            ShowToast($"👥 Partner ({inactiveObj.name}) diteleport ke samping {activeObj.name}!", 2.5f);
        }

        public static void ShowToast(string message, float duration = 3.0f)
        {
            toastMessage = message;
            toastTimer = duration;
        }

        #endregion

        #region OnGUI Display (HUD)

        private void OnGUI()
        {
            // 1. Toast Notification Banner (Muncul di tengah atas layar)
            if (toastTimer > 0f && !string.IsNullOrEmpty(toastMessage))
            {
                GUIStyle toastStyle = new GUIStyle(GUI.skin.box);
                toastStyle.fontSize = 17;
                toastStyle.fontStyle = FontStyle.Bold;
                toastStyle.alignment = TextAnchor.MiddleCenter;
                toastStyle.normal.textColor = Color.yellow;

                float toastW = 550f;
                float toastH = 70f;
                Rect toastRect = new Rect((Screen.width - toastW) * 0.5f, 25f, toastW, toastH);

                GUI.backgroundColor = new Color(0.05f, 0.05f, 0.1f, 0.9f);
                GUI.Box(toastRect, toastMessage, toastStyle);
            }

            if (!IsDeveloperModeActive)
            {
                GUIStyle hintStyle = new GUIStyle(GUI.skin.label);
                hintStyle.fontSize = 11;
                hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.4f);
                GUI.Label(new Rect(15, Screen.height - 25, 300, 20), "Tekan [F1] untuk Developer Mode", hintStyle);
                return;
            }

            // 2. Developer HUD Box (Pojok Kiri Atas - Tampilan ala Chapter 1 + Opsi Challenge Pig)
            GUI.backgroundColor = new Color(0.08f, 0.1f, 0.15f, 0.94f);
            Rect hudRect = new Rect(20, 20, 410, 320);
            GUILayout.BeginArea(hudRect, GUI.skin.box);

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 15;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(0.2f, 1f, 0.4f);
            GUILayout.Label("🛠️ DEVELOPER MODE: AKTIF", titleStyle);

            GUILayout.Space(4);

            string activeChar = GameData.SelectedPlayerType.ToString().ToUpper();
            Color activeColor = (GameData.SelectedPlayerType == PlayerType.Poly) ? new Color(0.4f, 1f, 0.4f) : new Color(0.4f, 0.8f, 1f);

            GUIStyle infoStyle = new GUIStyle(GUI.skin.label);
            infoStyle.fontSize = 13;
            infoStyle.fontStyle = FontStyle.Bold;
            infoStyle.normal.textColor = Color.white;

            // Karakter Aktif
            GUILayout.BeginHorizontal();
            GUILayout.Label("Karakter Aktif: ", infoStyle, GUILayout.Width(130));
            GUI.contentColor = activeColor;
            GUILayout.Label($"[{activeChar}]", infoStyle);
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();

            // Anti Mati (God)
            GUILayout.BeginHorizontal();
            GUILayout.Label("Anti Mati (God): ", infoStyle, GUILayout.Width(130));
            GUI.contentColor = IsGodMode ? Color.green : Color.red;
            GUILayout.Label(IsGodMode ? "[AKTIF (IMMORTAL)]" : "[NONAKTIF]", infoStyle);
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();

            // OPSI BARU: Challenge Pig (Solo / Co-op)
            GUILayout.BeginHorizontal();
            GUILayout.Label("Challenge Pig: ", infoStyle, GUILayout.Width(130));
            GUI.contentColor = IsPigSoloChallenge ? new Color(0.2f, 1f, 0.4f) : new Color(1f, 0.85f, 0.2f);
            string pigModeBtnText = IsPigSoloChallenge ? "[SOLO (1 Player)]" : "[CO-OP (2 Player)]";
            if (GUILayout.Button($"{pigModeBtnText} (Tombol [F2])", GUI.skin.button, GUILayout.Height(24)))
            {
                TogglePigChallenge();
            }
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();

            // Checkpoint Aktif
            string cpName = PlayerRespawnSystem.ActiveCheckpoint != null ? PlayerRespawnSystem.ActiveCheckpoint.gameObject.name : "Start";
            GUILayout.Label($"Checkpoint Aktif: {cpName}", infoStyle);

            GUILayout.Space(6);
            GUILayout.Box("", GUILayout.Height(2), GUILayout.ExpandWidth(true)); // Divider
            GUILayout.Space(4);

            GUIStyle guideStyle = new GUIStyle(GUI.skin.label);
            guideStyle.fontSize = 11;
            guideStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);

            GUILayout.Label("<b>KONTROL CEPAT (Keyboard / Controller):</b>", guideStyle);
            GUILayout.Label("• <b>[F2]</b>                     : <b>Aktifkan / Ganti Challenge Pig (Solo / Co-op)</b>", guideStyle);
            GUILayout.Label("• <b>[L3 Stick Click] / [Tab]</b> : Ganti Player (In-Place)", guideStyle);
            GUILayout.Label("• <b>[D-Pad Atas]  / [F4]</b>   : Toggle Anti Mati (God Mode)", guideStyle);
            GUILayout.Label("• <b>[D-Pad Kanan] / [PgDn]</b> : Teleport Next Checkpoint", guideStyle);
            GUILayout.Label("• <b>[D-Pad Kiri]  / [PgUp]</b> : Teleport Prev Checkpoint", guideStyle);
            GUILayout.Label("• <b>[D-Pad Bawah] / [T]</b>    : Bawa Partner ke Sini", guideStyle);

            GUILayout.EndArea();
        }

        #endregion
    }
}
