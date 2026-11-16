using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using PolyAndOlly.Player;
using Chapter1.Common;
using Chapter2.ScarecrowBoss;
using Chapter2.Farmland;
using Chapter4.Core;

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
        private static DeveloperModeManager _instance;
        public static DeveloperModeManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = UnityEngine.Object.FindAnyObjectByType<DeveloperModeManager>();
                }
                return _instance;
            }
            set => _instance = value;
        }

        public static bool IsDeveloperModeActive { get; private set; } = false;
        public static bool IsGodMode { get; set; } = false;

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

        [Header("UI Preferences")]
        [SerializeField] private bool showIdleActivationHint = false;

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

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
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

            // 3. TOGGLE ANTI MATI (GOD MODE): [D-Pad Up] atau [F4] / [G]
            bool godPressed = false;
            if (pad != null && pad.dpad.up.wasPressedThisFrame && !pad.buttonNorth.isPressed) godPressed = true;
            if (kb != null && (kb.f4Key.wasPressedThisFrame || kb.gKey.wasPressedThisFrame)) godPressed = true;

            if (godPressed)
            {
                ToggleGodMode();
            }

            // 4. NEXT CHAPTER: [PageDown] atau [F7]
            bool nextChapterPressed = false;
            if (kb != null && (kb.pageDownKey.wasPressedThisFrame || kb.f7Key.wasPressedThisFrame)) nextChapterPressed = true;

            if (nextChapterPressed)
            {
                LoadNextChapter();
            }

            // 5. PREVIOUS CHAPTER: [PageUp] atau [F6]
            bool prevChapterPressed = false;
            if (kb != null && (kb.pageUpKey.wasPressedThisFrame || kb.f6Key.wasPressedThisFrame)) prevChapterPressed = true;

            if (prevChapterPressed)
            {
                LoadPreviousChapter();
            }

            // 6. ACTION SHORTCUTS: [K], [F9], [F10] (Context-aware per Chapter)
            bool kPressed = false;
            if (kb != null && kb.kKey.wasPressedThisFrame) kPressed = true;

            bool f9Pressed = false;
            if (kb != null && kb.f9Key.wasPressedThisFrame) f9Pressed = true;

            bool f10Pressed = false;
            if (kb != null && kb.f10Key.wasPressedThisFrame) f10Pressed = true;

            bool f11Pressed = false;
            if (kb != null && kb.f11Key.wasPressedThisFrame) f11Pressed = true;

            bool f12Pressed = false;
            if (kb != null && kb.f12Key.wasPressedThisFrame) f12Pressed = true;

            string currentActiveScene = SceneManager.GetActiveScene().name;
            if (kPressed)
            {
                if (currentActiveScene == "SC_Chapter3") ActivateChapter3Factory();
                else if (currentActiveScene == "SC_Chapter4") CompleteChapter4PrinterChallenge();
                else KillScarecrowBosses();
            }

            if (f9Pressed)
            {
                if (currentActiveScene == "SC_Chapter3") CompleteChapter3Nets();
                else if (currentActiveScene == "SC_Chapter4") TeleportToChapter4ExitCorridor();
                else CompleteAllFences();
            }

            if (f10Pressed)
            {
                if (currentActiveScene == "SC_Chapter3") CompleteChapter3House();
                else if (currentActiveScene == "SC_Chapter4") TeleportToChapter4Challenge("A");
                else CompleteAllGrass();
            }

            if (f11Pressed)
            {
                if (currentActiveScene == "SC_Chapter3") CompleteChapter3CapsuleRide();
                else if (currentActiveScene == "SC_Chapter4") TeleportToChapter4Challenge("B");
            }

            if (f12Pressed)
            {
                if (currentActiveScene == "SC_Chapter3") CompleteChapter3VolumeSlider();
                else if (currentActiveScene == "SC_Chapter4") TeleportToChapter4Challenge("C");
            }


            // 7. TELEPORT CHECKPOINT: [D-Pad Right / Left] atau [F8 / F5]
            bool nextCpPressed = false;
            if (pad != null && pad.dpad.right.wasPressedThisFrame) nextCpPressed = true;
            if (kb != null && kb.f8Key.wasPressedThisFrame) nextCpPressed = true;
            if (nextCpPressed)
            {
                TeleportToCheckpoint(1);
            }

            bool prevCpPressed = false;
            if (pad != null && pad.dpad.left.wasPressedThisFrame) prevCpPressed = true;
            if (kb != null && kb.f5Key.wasPressedThisFrame) prevCpPressed = true;
            if (prevCpPressed)
            {
                TeleportToCheckpoint(-1);
            }

            // 8. BAWA PARTNER KE SINI: [D-Pad Down] atau [T]
            bool bringPartnerPressed = false;
            if (pad != null && pad.dpad.down.wasPressedThisFrame) bringPartnerPressed = true;
            if (kb != null && kb.tKey.wasPressedThisFrame) bringPartnerPressed = true;

            if (bringPartnerPressed)
            {
                BringPartnerToActivePlayer();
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

            // Urutkan berdasarkan CheckpointIndex, lalu koordinat Z, lalu X
            cachedCheckpoints.Sort((a, b) =>
            {
                int cmp = a.CheckpointIndex.CompareTo(b.CheckpointIndex);
                if (cmp != 0) return cmp;
                cmp = a.transform.position.z.CompareTo(b.transform.position.z);
                if (cmp != 0) return cmp;
                return a.transform.position.x.CompareTo(b.transform.position.x);
            });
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

            // Lepaskan pemain dari kapsul jika sedang dinaiki
#if UNITY_6000_0_OR_NEWER
            var pods = FindObjectsByType<Chapter3.CapsuleRide.CapsulePodVehicle>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
            var pods = FindObjectsOfType<Chapter3.CapsuleRide.CapsulePodVehicle>();
#endif
            if (pods != null)
            {
                for (int i = 0; i < pods.Length; i++)
                {
                    if (pods[i] != null && pods[i].IsMounted)
                    {
                        pods[i].ResetToStartStation();
                    }
                }
            }

            // Tentukan checkpoint saat ini secara akurat
            int activeIndex = -1;
            if (PlayerRespawnSystem.ActiveCheckpoint != null)
            {
                activeIndex = cachedCheckpoints.IndexOf(PlayerRespawnSystem.ActiveCheckpoint);
            }

            if (activeIndex != -1)
            {
                currentCpIndex = activeIndex;
            }
            else
            {
                // Fallback: cari checkpoint terdekat dengan pemain aktif
                var activePlayer = GameObject.Find("Poly") ?? GameObject.Find("Olly");
                if (activePlayer != null)
                {
                    float minDist = float.MaxValue;
                    int nearestIdx = 0;
                    for (int i = 0; i < cachedCheckpoints.Count; i++)
                    {
                        float d = Vector3.Distance(activePlayer.transform.position, cachedCheckpoints[i].transform.position);
                        if (d < minDist)
                        {
                            minDist = d;
                            nearestIdx = i;
                        }
                    }
                    currentCpIndex = nearestIdx;
                }
            }

            currentCpIndex = Mathf.Clamp(currentCpIndex + step, 0, cachedCheckpoints.Count - 1);
            SimpleCheckpoint targetCp = cachedCheckpoints[currentCpIndex];

            var poly = GameObject.Find("Poly");
            var olly = GameObject.Find("Olly");

            Vector3 spawnP1 = targetCp.GetSpawnPosition(1) + Vector3.up * 0.2f;
            Vector3 spawnP2 = targetCp.GetSpawnPosition(2) + Vector3.up * 0.2f;
            Quaternion targetRot = targetCp.transform.rotation;

            // Teleportasi bersih menggunakan PlayerRespawnSystem.TeleportCharacter
            // (menangani RigidbodyInterpolation, CharacterController, PhysX sync, dan kamera snap)
            if (poly != null)
            {
                PlayerRespawnSystem.TeleportCharacter(poly, spawnP1, targetRot);
            }

            if (olly != null)
            {
                PlayerRespawnSystem.TeleportCharacter(olly, spawnP2, targetRot);
            }

            targetCp.Activate();

            // Khusus Glass Bridge (Chapter 1) sinkronkan fase aktif jika ada
            if (Chapter1.GlassBridge.GlassBridgeManager.Instance != null)
            {
                int targetPhase = Mathf.Clamp(targetCp.CheckpointIndex, 0, Chapter1.GlassBridge.GlassBridgeManager.TotalPhases - 1);
                Chapter1.GlassBridge.GlassBridgeManager.Instance.SetCurrentPhase(targetPhase);
            }

            // Khusus Chapter 3 Revisi (NetBuild) sinkronkan fase aktif sesuai checkpoint agar bebas urutan
            if (Chapter3.NetBuild.NetBuildPhaseController.Instance != null)
            {
                int targetPhase = Mathf.Clamp(targetCp.CheckpointIndex, 0, 2);
                Chapter3.NetBuild.NetBuildPhaseController.Instance.NotifyPlayerEnteredPhaseIsland(targetPhase);
            }

            // Khusus Chapter 4 Revisi (Keliling & Luas) sinkronkan fase aktif sesuai checkpoint agar bebas urutan
            if (Chapter4.AreaPerimeter.Chapter4PhaseController.Instance != null)
            {
                int targetPhase = Mathf.Clamp(targetCp.CheckpointIndex, 0, 2);
                Chapter4.AreaPerimeter.Chapter4PhaseController.Instance.NotifyEnteredPhase(targetPhase);
            }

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

        #region Chapter & Boss Developer Cheats

        private static readonly string[] RevisiChapters = new string[]
        {
            "SC_Chapter1-Revisi",
            "SC_Chapter2-Revisi",
            "SC_Chapter3-Revisi",
            "SC_Chapter4-Revisi",
            "SC_Chapter5-Revisi"
        };

        private static readonly string[] Chapters = new string[]
        {
            "SC_Chapter1",
            "SC_Chapter2",
            "SC_Chapter3",
            "SC_Chapter4",
            "SC_Chapter5"
        };

        /// <summary>
        /// Berpindah ke Chapter berikutnya secara instan (mendukung SC_Chapter1-Revisi..5-Revisi maupun SC_Chapter1..5).
        /// </summary>
        public void LoadNextChapter()
        {
            string currentScene = SceneManager.GetActiveScene().name;

            int revisiIndex = Array.IndexOf(RevisiChapters, currentScene);
            if (revisiIndex != -1)
            {
                if (revisiIndex < RevisiChapters.Length - 1)
                {
                    LoadChapterByName(RevisiChapters[revisiIndex + 1]);
                }
                else
                {
                    ShowToast($"ℹ️ Sudah berada di Chapter Terakhir ({RevisiChapters[RevisiChapters.Length - 1]})!", 2.5f);
                }
                return;
            }

            int currentIndex = Array.IndexOf(Chapters, currentScene);
            if (currentIndex == -1)
            {
                LoadChapterByName(RevisiChapters[0]);
                return;
            }

            if (currentIndex < Chapters.Length - 1)
            {
                string nextScene = Chapters[currentIndex + 1];
                LoadChapterByName(nextScene);
            }
            else
            {
                ShowToast("ℹ️ Sudah berada di Chapter Terakhir (SC_Chapter5)!", 2.5f);
            }
        }

        /// <summary>
        /// Berpindah ke Chapter sebelumnya secara instan.
        /// </summary>
        public void LoadPreviousChapter()
        {
            string currentScene = SceneManager.GetActiveScene().name;

            int revisiIndex = Array.IndexOf(RevisiChapters, currentScene);
            if (revisiIndex != -1)
            {
                if (revisiIndex > 0)
                {
                    LoadChapterByName(RevisiChapters[revisiIndex - 1]);
                }
                else
                {
                    ShowToast($"ℹ️ Sudah berada di Chapter Pertama ({RevisiChapters[0]})!", 2.5f);
                }
                return;
            }

            int currentIndex = Array.IndexOf(Chapters, currentScene);
            if (currentIndex == -1)
            {
                LoadChapterByName(RevisiChapters[0]);
                return;
            }

            if (currentIndex > 0)
            {
                string prevScene = Chapters[currentIndex - 1];
                LoadChapterByName(prevScene);
            }
            else
            {
                ShowToast("ℹ️ Sudah berada di Chapter Pertama (SC_Chapter1)!", 2.5f);
            }
        }

        private void LoadChapterByName(string sceneName)
        {
            ShowToast($"⏭️ Berpindah ke {sceneName}...", 3.0f);
            Debug.Log($"<color=cyan>[DeveloperMode]</color> Loading Chapter: {sceneName}");
            SceneManager.LoadScene(sceneName);
        }

        /// <summary>
        /// Menghabisi HP seluruh Scarecrow Boss di scene Chapter 2 menjadi 0 dan memicu animasi tumbang/kalah normalnya.
        /// </summary>
        public void KillScarecrowBosses()
        {
            var bosses = UnityEngine.Object.FindObjectsByType<ScarecrowBossController>(FindObjectsInactive.Exclude);
            if (bosses == null || bosses.Length == 0)
            {
                ShowToast("⚠️ Tidak ada Scarecrow Boss ditemukan di scene saat ini!", 2.5f);
                return;
            }

            int killedCount = 0;
            foreach (var boss in bosses)
            {
                if (boss != null && !boss.IsDead)
                {
                    boss.TakeDamage(999);
                    killedCount++;
                }
            }

            if (killedCount > 0)
            {
                ShowToast($"💀 {killedCount} SCARECROW BOSS TELAH DIKALAHKAN!", 3.5f);
                Debug.Log($"<color=red>[DeveloperMode]</color> {killedCount} Scarecrow Boss berhasil dikalahkan via Developer Mode!");
            }
            else
            {
                ShowToast("Scarecrow Boss sudah dalam kondisi mati.", 2.5f);
            }
        }

        /// <summary>
        /// Selesaikan seluruh pagar pada semua lahan pertanian secara instan.
        /// </summary>
        public void CompleteAllFences()
        {
            FarmPlotSocketManager.DevCompleteAllFences();
            ShowToast("🌾 SELURUH PAGAR LAHAN SELESAI!", 3.0f);
            Debug.Log("<color=green>[DeveloperMode]</color> Seluruh pagar pada semua lahan berhasil diselesaikan!");
        }

        /// <summary>
        /// Selesaikan seluruh petak rumput pada semua lahan pertanian secara instan.
        /// </summary>
        public void CompleteAllGrass()
        {
            FarmPlotSocketManager.DevCompleteAllGrass();
            ShowToast("🌱 SELURUH RUMPUT LAHAN SELESAI!", 3.0f);
            Debug.Log("<color=green>[DeveloperMode]</color> Seluruh rumput pada semua lahan berhasil diselesaikan!");
        }

        /// <summary>
        /// Aktifkan pabrik, tombol sirene, dan turunkan kontainer jaring geometri via derek di Chapter 3.
        /// </summary>
        public void ActivateChapter3Factory()
        {
            var buttons = UnityEngine.Object.FindObjectsByType<Chapter3.Factory.FactoryPressureButton>(UnityEngine.FindObjectsInactive.Include);
            foreach (var btn in buttons)
            {
                if (btn != null && !btn.IsLatched)
                {
                    btn.OnSlammed();
                }
            }

            var fact = UnityEngine.Object.FindAnyObjectByType<Chapter3.Factory.FactoryActivationManager>();
            if (fact != null)
            {
                if (!fact.IsActivated)
                {
                    fact.ActivateFactory();
                }
                ShowToast("🏭 PABRIK & DEREK AKTIF! Jaring-jaring diturunkan ke meja.", 3.5f);
                Debug.Log("<color=green>[DeveloperMode]</color> Pabrik Chapter 3 diaktifkan via cheat [K]!");
            }
            else
            {
                ShowToast("⚠️ FactoryActivationManager tidak ditemukan di scene!", 2.5f);
            }
        }

        /// <summary>
        /// Selesaikan pelipatan jaring kubus dan prisma atap secara instan di Chapter 3.
        /// </summary>
        public void CompleteChapter3Nets()
        {
            var netMinigame = UnityEngine.Object.FindAnyObjectByType<Chapter3.NetFolding.NetFoldingMinigame>();
            if (netMinigame != null)
            {
                netMinigame.DevCompleteBothNets();
                ShowToast("📐 JARING KUBUS & PRISMA BERHASIL DILIPAT!", 3.5f);
                Debug.Log("<color=green>[DeveloperMode]</color> Pelipatan jaring geometri selesai via cheat [F9]!");
            }
            else
            {
                ShowToast("⚠️ NetFoldingMinigame tidak ditemukan di scene!", 2.5f);
            }
        }

        /// <summary>
        /// Selesaikan pemasangan pintu dan jendela pada struktur rumah secara instan di Chapter 3.
        /// </summary>
        public void CompleteChapter3House()
        {
            var houseMgr = UnityEngine.Object.FindAnyObjectByType<Chapter3.HouseAssembly.HouseSocketManager>();
            if (houseMgr != null)
            {
                houseMgr.DevCompleteHouse();
                ShowToast("🏠 RAKIT RUMAH SELESAI! (Pintu & Jendela Terpasang)", 3.5f);
                Debug.Log("<color=green>[DeveloperMode]</color> Perakitan rumah selesai via cheat [F10]!");
            }
            else
            {
                ShowToast("⚠️ HouseSocketManager tidak ditemukan di scene!", 2.5f);
            }
        }

        /// <summary>
        /// Selesaikan perjalanan Capsule Pod ke stasiun akhir secara instan di Chapter 3.
        /// </summary>
        public void CompleteChapter3CapsuleRide()
        {
            var capsules = UnityEngine.Object.FindObjectsByType<Chapter3.CapsuleRide.CapsulePodVehicle>(FindObjectsInactive.Exclude);
            if (capsules != null && capsules.Length > 0)
            {
                foreach (var capsule in capsules)
                {
                    if (capsule != null)
                    {
                        capsule.DevSkipToEndStation();
                    }
                }
                ShowToast("🚀 CAPSULE RIDE SELESAI! (Tiba di Stasiun Akhir)", 3.5f);
                Debug.Log("<color=green>[DeveloperMode]</color> Perjalanan Capsule Pod selesai via cheat [F11]!");
            }
            else
            {
                ShowToast("⚠️ CapsulePodVehicle tidak ditemukan di scene!", 2.5f);
            }
        }

        /// <summary>
        /// Selesaikan pengaturan volume kolam cat menjadi 70 m³ secara instan di Chapter 3.
        /// </summary>
        public void CompleteChapter3VolumeSlider()
        {
            var sliders = UnityEngine.Object.FindObjectsByType<Chapter3.Painting.CoopVolumeSlider>(FindObjectsInactive.Exclude);
            if (sliders != null && sliders.Length > 0)
            {
                foreach (var slider in sliders)
                {
                    if (slider != null)
                    {
                        slider.DevCompleteVolumeSlider();
                    }
                }
                ShowToast("🎨 CO-OP VOLUME SLIDER SELESAI! (70 m³ Tercapai)", 3.5f);
                Debug.Log("<color=green>[DeveloperMode]</color> Volume kolam cat diselesaikan via cheat [F12]!");
            }
            else
            {
                ShowToast("⚠️ CoopVolumeSlider tidak ditemukan di scene!", 2.5f);
            }
        }

        /// <summary>
        /// Selesaikan seluruh tantangan cetak ubin & penambalan lubang UFO secara instan di Chapter 4.
        /// </summary>
        public void CompleteChapter4PrinterChallenge()
        {
            var roomMgr = UnityEngine.Object.FindAnyObjectByType<Chapter4.Core.UfoMothershipRoomManager>();
            if (roomMgr != null)
            {
                roomMgr.DevCompletePrinterChallenge();
                ShowToast("🛸 PRINT UFO SELESAI! (5 Lubang Tertambal & Blast Door Terbuka)", 3.5f);
                Debug.Log("<color=green>[DeveloperMode]</color> Tantangan Print UFO selesai via cheat [K]!");
            }
            else
            {
                ShowToast("⚠️ UfoMothershipRoomManager tidak ditemukan di scene!", 2.5f);
            }
        }

        /// <summary>
        /// Memindahkan kedua pemain langsung ke depan lorong setelah pintu keluar (Checkpoint 1) di Chapter 4.
        /// </summary>
        public void TeleportToChapter4ExitCorridor()
        {
            var checkpoints = UnityEngine.Object.FindObjectsByType<SimpleCheckpoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            SimpleCheckpoint targetCp = null;
            foreach (var cp in checkpoints)
            {
                if (cp != null && cp.gameObject.name.Contains("UfoCoreCleared"))
                {
                    targetCp = cp;
                    break;
                }
            }
            if (targetCp == null)
            {
                foreach (var cp in checkpoints)
                {
                    if (cp != null && cp.CheckpointIndex == 1)
                    {
                        targetCp = cp;
                        break;
                    }
                }
            }

            if (targetCp == null && checkpoints.Length > 1)
            {
                targetCp = checkpoints[1];
            }

            if (targetCp != null)
            {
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
                ShowToast("🚪 Diteleport ke Lorong Keluar (Checkpoint 1)!", 3.0f);
                Debug.Log("<color=green>[DeveloperMode]</color> Poly & Olly diteleport ke Checkpoint 1 via cheat [F9]!");
            }
            else
            {
                ShowToast("⚠️ Checkpoint 1 (Lorong Keluar) tidak ditemukan!", 2.5f);
            }
        }

        /// <summary>
        /// Teleport Poly & Olly langsung ke lokasi Challenge A, B, atau C di Lantai 2 Chapter 4
        /// TANPA mengubah atau mengaktifkan Checkpoint (murni developer navigation cheat).
        /// </summary>
        public void TeleportToChapter4Challenge(string challengeLetter, GameObject polyOverride = null, GameObject ollyOverride = null)
        {
            var poly = polyOverride != null ? polyOverride : GameObject.Find("Poly");
            var olly = ollyOverride != null ? ollyOverride : GameObject.Find("Olly");

            if (poly == null && olly == null)
            {
                ShowToast("⚠️ Karakter Poly dan Olly tidak ditemukan di scene!", 2.5f);
                return;
            }

            Vector3 basePos;
            Quaternion targetRot = Quaternion.identity;
            string challengeName = "";

            string letter = string.IsNullOrEmpty(challengeLetter) ? "A" : challengeLetter.Trim().ToUpper();
            switch (letter)
            {
                case "A":
                    challengeName = "Challenge A (West)";
                    var platA = GameObject.Find("Platform_Challenge_A_West");
                    basePos = platA != null ? platA.transform.position + Vector3.up * 0.8f : new Vector3(-48.5f, 16.8f, 0.0f);
                    targetRot = Quaternion.Euler(0f, -90f, 0f);
                    break;
                case "B":
                    challengeName = "Challenge B (North)";
                    var platB = GameObject.Find("Platform_Challenge_B_North");
                    basePos = platB != null ? platB.transform.position + Vector3.up * 0.8f : new Vector3(0.0f, 16.8f, 46.0f);
                    targetRot = Quaternion.Euler(0f, 0f, 0f);
                    break;
                case "C":
                    challengeName = "Challenge C (East)";
                    var platC = GameObject.Find("Platform_Challenge_C_East");
                    basePos = platC != null ? platC.transform.position + Vector3.up * 0.8f : new Vector3(48.5f, 16.8f, 0.0f);
                    targetRot = Quaternion.Euler(0f, 90f, 0f);
                    break;
                default:
                    ShowToast($"⚠️ Challenge '{challengeLetter}' tidak dikenal!", 2.5f);
                    return;
            }

            Vector3 posPoly = basePos + (targetRot * Vector3.left) * 0.75f;
            Vector3 posOlly = basePos + (targetRot * Vector3.right) * 0.75f;

            TeleportEntity(poly, posPoly, targetRot);
            TeleportEntity(olly, posOlly, targetRot);

            // PENTING: Sesuai permintaan pengguna, fitur ini BUKAN CHECKPOINT!
            // Jangan memanggil SimpleCheckpoint.Activate() atau SaveService.SaveCheckpoint().
            ShowToast($"🚩 Diteleport ke {challengeName}!\n(Non-Checkpoint: Progress & Save tidak diubah)", 3.0f);
            Debug.Log($"<color=cyan>[DeveloperMode]</color> Poly & Olly diteleport ke {challengeName} tanpa mengubah Checkpoint.");
        }

        private void TeleportEntity(GameObject go, Vector3 pos, Quaternion rot)
        {
            if (go == null) return;
            go.transform.position = pos;
            go.transform.rotation = rot;
            var rb = go.GetComponent<Rigidbody>();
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

        #endregion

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
                if (showIdleActivationHint)
                {
                    GUIStyle hintStyle = new GUIStyle(GUI.skin.label);
                    hintStyle.fontSize = 11;
                    hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.4f);
                    GUI.Label(new Rect(15, Screen.height - 25, 300, 20), "Tekan [F1] untuk Developer Mode", hintStyle);
                }
                return;
            }

            // 2. Developer HUD Box (Pojok Kiri Atas - Tampilan Komprehensif)
            GUI.backgroundColor = new Color(0.08f, 0.1f, 0.15f, 0.94f);
            Rect hudRect = new Rect(20, 20, 440, 620);
            GUILayout.BeginArea(hudRect, GUI.skin.box);

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 15;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(0.2f, 1f, 0.4f);
            GUILayout.Label("🛠️ DEVELOPER MODE: AKTIF", titleStyle);

            GUILayout.Space(3);

            string currentSceneName = SceneManager.GetActiveScene().name;
            string activeChar = GameData.SelectedPlayerType.ToString().ToUpper();
            Color activeColor = (GameData.SelectedPlayerType == PlayerType.Poly) ? new Color(0.4f, 1f, 0.4f) : new Color(0.4f, 0.8f, 1f);

            GUIStyle infoStyle = new GUIStyle(GUI.skin.label);
            infoStyle.fontSize = 12;
            infoStyle.fontStyle = FontStyle.Bold;
            infoStyle.normal.textColor = Color.white;

            // Scene / Chapter Saat Ini
            GUILayout.BeginHorizontal();
            GUILayout.Label("Chapter / Scene: ", infoStyle, GUILayout.Width(130));
            GUI.contentColor = Color.yellow;
            GUILayout.Label(currentSceneName, infoStyle);
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();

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

            // Checkpoint Aktif
            string cpName = PlayerRespawnSystem.ActiveCheckpoint != null ? PlayerRespawnSystem.ActiveCheckpoint.gameObject.name : "Start";
            GUILayout.Label($"Checkpoint Aktif: {cpName}", infoStyle);

            GUILayout.Space(5);
            GUILayout.Box("", GUILayout.Height(2), GUILayout.ExpandWidth(true)); // Divider
            GUILayout.Space(3);

            GUIStyle sectionStyle = new GUIStyle(GUI.skin.label);
            sectionStyle.fontSize = 11;
            sectionStyle.fontStyle = FontStyle.Bold;
            sectionStyle.normal.textColor = new Color(0.3f, 0.9f, 1f);
            GUILayout.Label("AKSI CEPAT (KLIK LANGSUNG):", sectionStyle);

            // Tombol Navigasi Chapter
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("⏮️ Prev Chapter [F6]", GUILayout.Height(26)))
            {
                LoadPreviousChapter();
            }
            if (GUILayout.Button("⏭️ Next Chapter [F7]", GUILayout.Height(26)))
            {
                LoadNextChapter();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(2);

            // Tombol Khusus Chapter 4 vs Chapter 3 vs Chapter 2
            if (currentSceneName == "SC_Chapter4")
            {
                GUI.backgroundColor = new Color(0.1f, 0.8f, 0.95f, 0.95f);
                if (GUILayout.Button("🛸 [K] Auto Selesaikan Print UFO", GUILayout.Height(28)))
                {
                    CompleteChapter4PrinterChallenge();
                }

                GUI.backgroundColor = new Color(0.2f, 0.75f, 0.4f, 0.95f);
                if (GUILayout.Button("🚪 [F9] Teleport ke Lorong Keluar (CP 1)", GUILayout.Height(26)))
                {
                    TeleportToChapter4ExitCorridor();
                }

                GUILayout.Space(2);
                GUIStyle subHeaderStyle = new GUIStyle(GUI.skin.label);
                subHeaderStyle.fontSize = 10;
                subHeaderStyle.fontStyle = FontStyle.Bold;
                subHeaderStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
                GUILayout.Label("TELEPORT CHALLENGE (NON-CHECKPOINT):", subHeaderStyle);

                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.95f, 0.55f, 0.2f, 0.95f);
                if (GUILayout.Button("🅰️ Ch A [F10]", GUILayout.Height(26)))
                {
                    TeleportToChapter4Challenge("A");
                }
                GUI.backgroundColor = new Color(0.3f, 0.85f, 0.4f, 0.95f);
                if (GUILayout.Button("🅱️ Ch B [F11]", GUILayout.Height(26)))
                {
                    TeleportToChapter4Challenge("B");
                }
                GUI.backgroundColor = new Color(0.4f, 0.65f, 0.95f, 0.95f);
                if (GUILayout.Button("🅲 Ch C [F12]", GUILayout.Height(26)))
                {
                    TeleportToChapter4Challenge("C");
                }
                GUILayout.EndHorizontal();
                GUI.backgroundColor = new Color(0.08f, 0.1f, 0.15f, 0.94f);
            }
            else if (currentSceneName == "SC_Chapter3")
            {
                GUI.backgroundColor = new Color(0.9f, 0.45f, 0.1f, 0.95f);
                if (GUILayout.Button("🏭 [K] Aktifkan Pabrik & Derek", GUILayout.Height(26)))
                {
                    ActivateChapter3Factory();
                }

                GUI.backgroundColor = new Color(0.2f, 0.75f, 0.3f, 0.95f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("📐 [F9] Lipat Jaring", GUILayout.Height(26)))
                {
                    CompleteChapter3Nets();
                }
                if (GUILayout.Button("🏠 [F10] Rakit Rumah", GUILayout.Height(26)))
                {
                    CompleteChapter3House();
                }
                GUILayout.EndHorizontal();

                GUI.backgroundColor = new Color(0.2f, 0.6f, 0.9f, 0.95f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("🚀 [F11] Skip Capsule Ride", GUILayout.Height(26)))
                {
                    CompleteChapter3CapsuleRide();
                }
                if (GUILayout.Button("🎨 [F12] Set Volume 70 m³", GUILayout.Height(26)))
                {
                    CompleteChapter3VolumeSlider();
                }
                GUILayout.EndHorizontal();
                GUI.backgroundColor = new Color(0.08f, 0.1f, 0.15f, 0.94f);
            }
            else
            {
                // Tombol Chapter 2: Musuh & Ladang
                GUI.backgroundColor = new Color(0.85f, 0.2f, 0.2f, 0.95f);
                if (GUILayout.Button("💀 [K] Bunuh Scarecrow Boss", GUILayout.Height(28)))
                {
                    KillScarecrowBosses();
                }

                GUI.backgroundColor = new Color(0.2f, 0.75f, 0.3f, 0.95f);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("🌾 [F9] Pagar Selesai", GUILayout.Height(28)))
                {
                    CompleteAllFences();
                }
                if (GUILayout.Button("🌱 [F10] Rumput Selesai", GUILayout.Height(28)))
                {
                    CompleteAllGrass();
                }
                GUILayout.EndHorizontal();
                GUI.backgroundColor = new Color(0.08f, 0.1f, 0.15f, 0.94f);
            }

            GUILayout.Space(2);

            // Tombol Player Swap & God Mode
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("🔄 Ganti Player [Tab]", GUILayout.Height(24)))
            {
                SwapPlayer();
            }
            if (GUILayout.Button(IsGodMode ? "🛡️ God: ON [F4]" : "🛡️ God: OFF [F4]", GUILayout.Height(24)))
            {
                ToggleGodMode();
            }
            GUILayout.EndHorizontal();

            // Tombol Checkpoint & Partner
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("⏪ Prev CP [F5]", GUILayout.Height(24)))
            {
                TeleportToCheckpoint(-1);
            }
            if (GUILayout.Button("⏩ Next CP [F8]", GUILayout.Height(24)))
            {
                TeleportToCheckpoint(1);
            }
            if (GUILayout.Button("👥 Bawa Partner [T]", GUILayout.Height(24)))
            {
                BringPartnerToActivePlayer();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);
            GUILayout.Box("", GUILayout.Height(2), GUILayout.ExpandWidth(true)); // Divider
            GUILayout.Space(3);

            GUIStyle guideStyle = new GUIStyle(GUI.skin.label);
            guideStyle.fontSize = 10;
            guideStyle.normal.textColor = new Color(0.82f, 0.82f, 0.82f);

            GUILayout.Label("<b>SHORTCUT KEYBOARD & CONTROLLER:</b>", guideStyle);
            if (currentSceneName == "SC_Chapter4")
            {
                GUILayout.Label("• <b>[K]</b>          : Auto Selesaikan Print UFO (Tambal 5 Lubang & Buka Pintu)", guideStyle);
                GUILayout.Label("• <b>[F9]</b>         : Teleport ke Lorong Keluar (Checkpoint 1)", guideStyle);
                GUILayout.Label("• <b>[F10]</b>        : Teleport ke Challenge A (West - Non-CP)", guideStyle);
                GUILayout.Label("• <b>[F11]</b>        : Teleport ke Challenge B (North - Non-CP)", guideStyle);
                GUILayout.Label("• <b>[F12]</b>        : Teleport ke Challenge C (East - Non-CP)", guideStyle);
            }
            else if (currentSceneName == "SC_Chapter3")
            {
                GUILayout.Label("• <b>[K]</b>          : Aktifkan Pabrik & Derek Raksasa", guideStyle);
                GUILayout.Label("• <b>[F9]</b>         : Selesaikan Pelipatan Jaring (Kubus + Prisma)", guideStyle);
                GUILayout.Label("• <b>[F10]</b>        : Selesaikan Rakit Rumah (Pasang Pintu/Jendela)", guideStyle);
                GUILayout.Label("• <b>[F11]</b>        : Selesaikan Perjalanan Capsule Pod (Stage 3)", guideStyle);
                GUILayout.Label("• <b>[F12]</b>        : Kunci Volume Slider 70 m³ (Stage 4)", guideStyle);
            }
            else
            {
                GUILayout.Label("• <b>[K]</b>          : Bunuh Seluruh Scarecrow Boss", guideStyle);
                GUILayout.Label("• <b>[F9]</b>         : Selesaikan Seluruh Pagar Lahan", guideStyle);
                GUILayout.Label("• <b>[F10]</b>        : Selesaikan Seluruh Rumput Lahan", guideStyle);
            }
            GUILayout.Label("• <b>[F7] / [PgDn]</b> : Next Chapter (Pindah Scene)", guideStyle);
            GUILayout.Label("• <b>[F6] / [PgUp]</b> : Prev Chapter (Pindah Scene)", guideStyle);
            GUILayout.Label("• <b>[Tab] / [L3]</b>   : Ganti Karakter (In-Place)", guideStyle);
            GUILayout.Label("• <b>[F4] / [D-Pad ▲]</b> : Toggle Anti Mati (God Mode)", guideStyle);
            GUILayout.Label("• <b>[T]  / [D-Pad ▼]</b> : Bawa Partner ke Sini", guideStyle);

            GUILayout.EndArea();
        }

        #endregion
    }
}
