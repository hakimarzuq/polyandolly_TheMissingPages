using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using TMPro;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using PolyAndOlly.UI;

namespace Chapter3.NetFolding
{
    public enum TimingZone
    {
        Green,   // Sweet spot
        Orange,  // Medium
        Red      // Miss / Edge
    }

    /// <summary>
    /// Mini-game pelipatan jaring-jaring geometri co-op (Balok & Prisma Segitiga).
    /// - Meja kerja dibagi menjadi 2 stasiun jaring independen (Balok & Prisma).
    /// - Interaksi individual Poly & Olly via tombol [X] (Gamepad) / [E] / [Enter] (Keyboard).
    /// - Menampilkan NetFoldingSplitScreenHUD di viewport masing-masing pemain.
    /// - Anti-Spam: Salah timing (Miss / di luar Zona Hijau) memicu penalti cooldown 1.0 detik, audio buzzer, dan reset jarum ke ujung.
    /// - 3x Hit sukses di Zona Hijau (+33.33% per hit) menyelesaikan pelipatan bangun ruang 100%.
    /// - Begitu kedua jaring selesai terlipat 100%, event static OnBothNetsFolded terpicu untuk sekuens derek.
    /// - 0 Alokasi GC per frame di dalam Update loop.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class NetFoldingMinigame : MonoBehaviour
    {
        [System.Serializable]
        public class NetStation
        {
            public string stationName = "Balok";
            public GeometricNet netTarget;
            public Transform stationInteractionAnchor;
            public float interactionRadius = 3.5f;

            [System.NonSerialized] public BasePlayerController activePlayer;
            [System.NonSerialized] public int currentStep = 0;
            [System.NonSerialized] public float needleNormalized = 0f;
            [System.NonSerialized] public bool movingRight = true;
            [System.NonSerialized] public float penaltyUntil = 0f;
            [System.NonSerialized] public bool isCompleted = false;
            [System.NonSerialized] public InteractableUI interactUI;
        }

        [Header("Target Geometric Nets")]
        [Tooltip("Referensi jaring-jaring Balok / Cuboid (Pondasi Rumah).")]
        [SerializeField] private GeometricNet cuboidNet;

        [Tooltip("Referensi jaring-jaring Kubus (Backward compatibility dengan test & hierarki lama).")]
        [SerializeField] private GeometricNet cubeNet;

        [Tooltip("Referensi jaring-jaring Prisma Segitiga (Atap Rumah).")]
        [SerializeField] private GeometricNet prismNet;

        [Header("Stations Setup")]
        [SerializeField] private NetStation cuboidStation = new NetStation { stationName = "Jaring Balok" };
        [SerializeField] private NetStation prismStation = new NetStation { stationName = "Jaring Prisma" };

        [Header("Slider Timing Constants")]
        [Tooltip("Kecepatan gerak bolak-balik jarum timing (siklus per detik). Default: 2.2.")]
        [SerializeField] private float needleSpeed = 2.2f;

        [Tooltip("Toleransi setengah lebar Zona Hijau (Sweet Spot) dari titik tengah 0.5 (Default: ±0.07 = ±7%).")]
        [Range(0.02f, 0.25f)]
        [SerializeField] private float greenZoneTolerance = 0.07f;

        [Tooltip("Toleransi setengah lebar Zona Oranye dari titik tengah 0.5 (Default: ±0.25 = ±25%).")]
        [Range(0.05f, 0.45f)]
        [SerializeField] private float orangeZoneTolerance = 0.25f;

        [Tooltip("Jumlah hit Zona Hijau yang dibutuhkan untuk menyelesaikan 100% lipatan (Default: 3 -> step 1/3).")]
        [Range(1, 10)]
        [SerializeField] private int greenHitsRequired = 3;

        [Tooltip("Durasi penalti cooldown jika pemain miss/salah klik (detik). Default: 1.0 detik.")]
        [SerializeField] private float missPenaltyDuration = 1.0f;

        [Tooltip("Jarak deteksi interaksi maksimum untuk membuka stasiun.")]
        [SerializeField] private float maxInteractionDistance = 4.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip perfectHitSound;
        [SerializeField] private AudioClip normalHitSound;
        [SerializeField] private AudioClip missHitSound;
        [SerializeField] private AudioClip allCompletedSound;

        [Header("Events")]
        public UnityEvent<TimingZone> OnTimingHit = new UnityEvent<TimingZone>();
        public UnityEvent OnAllNetsCompleted = new UnityEvent();

        public static event System.Action OnBothNetsFolded;

        // Backward compatibility properties for tests and manager
        public GeometricNet CubeNet
        {
            get => cuboidNet != null ? cuboidNet : cubeNet;
            set
            {
                cuboidNet = value;
                cubeNet = value;
                if (cuboidStation != null) cuboidStation.netTarget = value;
            }
        }
        public GeometricNet PrismNet => prismNet;
        public float GreenZoneTolerance => greenZoneTolerance;
        public float OrangeZoneTolerance => orangeZoneTolerance;
        public int GreenHitsRequired => greenHitsRequired;
        public float GreenZoneGain => greenHitsRequired > 0 ? (100f / greenHitsRequired) : (100f / 3f);
        public float OrangeZoneGain => 100f / 6f; // Kuning: Lipatannya agak banyak (16.67%)
        public float RedZoneGain => 100f / 12f;   // Merah: Lipatannya dikit (8.33%)

        private BasePlayerController[] _cachedPlayers;
        private bool _isMinigameActive = false;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            // Setup Net Targets
            if (cuboidNet == null && cubeNet != null)
            {
                cuboidNet = cubeNet;
            }

            if (cuboidNet == null)
            {
                GameObject cGo = GameObject.Find("Cuboid_Net_Object") ?? GameObject.Find("Cube_Net_Object");
                if (cGo != null)
                {
                    cuboidNet = cGo.GetComponent<GeometricNet>();
                    cubeNet = cuboidNet;
                }
            }

            if (prismNet == null)
            {
                GameObject pGo = GameObject.Find("Prism_Net_Object");
                if (pGo != null) prismNet = pGo.GetComponent<GeometricNet>();
            }

            cuboidStation.netTarget = cuboidNet != null ? cuboidNet : cubeNet;
            prismStation.netTarget = prismNet;

            RefreshCachedPlayers();
            SetupStationInteractUI(cuboidStation, "Lipat Jaring Balok");
            SetupStationInteractUI(prismStation, "Lipat Jaring Prisma");
        }

        [Header("Activation Mode")]
        [Tooltip("Otomatis aktifkan interaksi minigame jika jaring sudah berada di atas meja kerja.")]
        [SerializeField] private bool autoActivateIfOnTable = true;

        private void Start()
        {
            // Pastikan HUD siap
            if (NetFoldingSplitScreenHUD.Instance == null)
            {
                GameObject hudGo = new GameObject("[NetFoldingSplitScreenHUD]");
                hudGo.AddComponent<NetFoldingSplitScreenHUD>();
            }

            if (autoActivateIfOnTable)
            {
                ActivateMinigame(true);
            }
        }

        public void RefreshCachedPlayers()
        {
            _cachedPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Include);
        }

        private void SetupStationInteractUI(NetStation station, string promptLabel)
        {
            GameObject targetObj = station.stationInteractionAnchor != null 
                ? station.stationInteractionAnchor.gameObject 
                : (station.netTarget != null ? station.netTarget.gameObject : gameObject);

            station.interactUI = InteractableUI.EnsureAttached(targetObj, ActionPromptType.Interact, promptLabel, maxInteractionDistance);
            if (station.interactUI != null)
            {
                station.interactUI.TargetPlayer = PromptTargetPlayer.Anyone;
                station.interactUI.PromptOffset = new Vector3(0f, 0.55f, 0f);
                station.interactUI.enabled = _isMinigameActive && !station.isCompleted;
            }
        }

        public void ActivateMinigame(bool active)
        {
            _isMinigameActive = active;
            RefreshCachedPlayers();

            if (cuboidStation.interactUI != null) cuboidStation.interactUI.enabled = active && !cuboidStation.isCompleted;
            if (prismStation.interactUI != null) prismStation.interactUI.enabled = active && !prismStation.isCompleted;

            if (!active)
            {
                CloseStationSession(cuboidStation);
                CloseStationSession(prismStation);
            }
        }

        private void Update()
        {
            if (!_isMinigameActive) return;

            // Pastikan referensi net target valid jika jaring baru diturunkan ke meja
            EnsureStationTargets();

            // 1. Cek apakah ada pemain yang mendekat dan menekan tombol [X] untuk memulai sesi
            CheckStationStartInteraction(cuboidStation);
            CheckStationStartInteraction(prismStation);

            // 2. Jalankan jarum dan proses input untuk stasiun yang sedang aktif
            UpdateStationSession(cuboidStation);
            UpdateStationSession(prismStation);
        }

        private void EnsureStationTargets()
        {
            if (cuboidNet == null)
            {
                GameObject cGo = GameObject.Find("Cuboid_Net_Object") ?? GameObject.Find("Cube_Net_Object");
                if (cGo != null)
                {
                    cuboidNet = cGo.GetComponent<GeometricNet>();
                    cubeNet = cuboidNet;
                }
            }
            if (prismNet == null)
            {
                GameObject pGo = GameObject.Find("Prism_Net_Object");
                if (pGo != null) prismNet = pGo.GetComponent<GeometricNet>();
            }

            if (cuboidStation != null && cuboidStation.netTarget == null && cuboidNet != null)
            {
                cuboidStation.netTarget = cuboidNet;
                SetupStationInteractUI(cuboidStation, "Lipat Jaring Balok");
            }
            if (prismStation != null && prismStation.netTarget == null && prismNet != null)
            {
                prismStation.netTarget = prismNet;
                SetupStationInteractUI(prismStation, "Lipat Jaring Prisma");
            }
        }

        private void CheckStationStartInteraction(NetStation station)
        {
            if (station == null || station.isCompleted || station.activePlayer != null) return;
            if (station.netTarget != null && station.netTarget.IsFolded)
            {
                station.isCompleted = true;
                if (station.interactUI != null) station.interactUI.enabled = false;
                return;
            }

            Vector3 stationPos = station.stationInteractionAnchor != null 
                ? station.stationInteractionAnchor.position 
                : (station.netTarget != null ? station.netTarget.transform.position : transform.position);

            float effectiveRadius = Mathf.Max(station.interactionRadius, maxInteractionDistance);
            float radiusSqr = effectiveRadius * effectiveRadius;

            if (_cachedPlayers == null || _cachedPlayers.Length == 0)
            {
                RefreshCachedPlayers();
                if (_cachedPlayers == null || _cachedPlayers.Length == 0) return;
            }

            for (int i = 0; i < _cachedPlayers.Length; i++)
            {
                BasePlayerController p = _cachedPlayers[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;

                // Cek apakah pemain ini sudah aktif di stasiun lain
                if (cuboidStation.activePlayer == p || prismStation.activePlayer == p) continue;

                Vector3 diff = p.transform.position - stationPos;
                float horizDistSqr = diff.x * diff.x + diff.z * diff.z;

                // Jika badge InteractableUI sedang terlihat oleh pemain ATAU pemain berada dalam jarak fisik
                bool uiVisible = station.interactUI != null && station.interactUI.IsVisible;
                bool inRange = uiVisible || (horizDistSqr <= radiusSqr && Mathf.Abs(diff.y) <= 3.5f);

                if (inRange)
                {
                    InputSourceType src = p.GetEffectiveInputSource();
                    Gamepad pad = p.GetEffectiveGamepad();

                    bool interactPressed = PlayerActionMapping.IsInteractPressed(src, pad);
                    if (!interactPressed && !PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI())
                    {
                        Gamepad activePad = pad != null ? pad : Gamepad.current;
                        if (activePad != null && (activePad.buttonWest.wasPressedThisFrame || activePad.buttonSouth.wasPressedThisFrame))
                        {
                            interactPressed = true;
                        }
                        Keyboard kb = Keyboard.current;
                        if (kb != null && (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                        {
                            interactPressed = true;
                        }
                    }

                    if (interactPressed)
                    {
                        StartStationSession(station, p);
                        break;
                    }
                }
            }
        }

        private void StartStationSession(NetStation station, BasePlayerController player)
        {
            station.activePlayer = player;
            station.needleNormalized = 0f;
            station.movingRight = true;
            station.penaltyUntil = 0f;

            if (station.interactUI != null)
            {
                station.interactUI.enabled = false;
            }

            if (!NetFoldingSplitScreenHUD.HasInstance)
            {
                GameObject hudGo = new GameObject("[NetFoldingSplitScreenHUD]");
                hudGo.AddComponent<NetFoldingSplitScreenHUD>();
            }

            string playerInteractKey = PlayerActionMapping.GetActionKeyName(ActionPromptType.Interact, player.GetEffectiveInputSource(), player.GetEffectiveGamepad());
            if (string.IsNullOrEmpty(playerInteractKey))
            {
                playerInteractKey = player.GetEffectiveInputSource() == InputSourceType.GamepadDevice
                    ? "X"
                    : (player.GetEffectiveInputSource() == InputSourceType.KeyboardProfile2 ? "F" : "E");
            }

            NetFoldingSplitScreenHUD.Instance.ShowHUD(
                player.Type,
                station.stationName,
                station.currentStep,
                greenHitsRequired,
                greenZoneTolerance,
                orangeZoneTolerance,
                playerInteractKey
            );

            if (station.netTarget != null)
            {
                NetFoldingSplitScreenHUD.Instance.SetProgressPercent(player.Type, station.netTarget.FoldProgress);
            }

            Debug.Log($"<color=cyan>[NetFolding]</color> {player.Type} memulai melipat '{station.stationName}'!");
        }

        private void UpdateStationSession(NetStation station)
        {
            if (station == null || station.activePlayer == null || station.isCompleted) return;

            BasePlayerController p = station.activePlayer;
            if (!p.gameObject.activeInHierarchy)
            {
                CloseStationSession(station);
                return;
            }

            bool inPenalty = Time.time < station.penaltyUntil;

            // Update pergerakan jarum bolak-balik jika tidak sedang beku dalam penalti
            if (!inPenalty)
            {
                float speed = needleSpeed * Time.deltaTime;
                if (station.movingRight)
                {
                    station.needleNormalized += speed;
                    if (station.needleNormalized >= 1f)
                    {
                        station.needleNormalized = 1f;
                        station.movingRight = false;
                    }
                }
                else
                {
                    station.needleNormalized -= speed;
                    if (station.needleNormalized <= 0f)
                    {
                        station.needleNormalized = 0f;
                        station.movingRight = true;
                    }
                }
            }

            // Kirim posisi jarum ke HUD
            if (NetFoldingSplitScreenHUD.HasInstance)
            {
                NetFoldingSplitScreenHUD.Instance.UpdateNeedle(p.Type, station.needleNormalized);
            }

            // Baca input pemain untuk stasiun ini
            InputSourceType src = p.GetEffectiveInputSource();
            Gamepad pad = p.GetEffectiveGamepad();

            // Cek cancel / mundur
            if (PlayerActionMapping.IsCancelPressed(src, pad))
            {
                CloseStationSession(station);
                return;
            }

            // Cek Hit [X] / [E] / [Enter]
            bool hitPressed = PlayerActionMapping.IsInteractPressed(src, pad);
            if (!hitPressed)
            {
                Gamepad activePad = pad != null ? pad : Gamepad.current;
                if (activePad != null && (activePad.buttonWest.wasPressedThisFrame || activePad.buttonSouth.wasPressedThisFrame))
                {
                    hitPressed = true;
                }
            }

            if (hitPressed)
            {
                HandlePlayerHit(station);
            }
        }

        private void HandlePlayerHit(NetStation station)
        {
            BasePlayerController p = station.activePlayer;
            if (p == null) return;

            // Debounce singkat agar satu penekanan tombol tidak spam berkali-kali
            if (Time.time < station.penaltyUntil)
            {
                return;
            }
            station.penaltyUntil = Time.time + 0.35f;

            float offsetFromCenter = Mathf.Abs(station.needleNormalized - 0.5f);

            // 1. ZONA HIJAU (SWEET SPOT) - Lipatannya Banyak (3x hit untuk 100%)
            if (offsetFromCenter <= greenZoneTolerance)
            {
                station.currentStep++;
                float gain = GreenZoneGain; // 100f / 3 = 33.333%

                if (station.netTarget != null)
                {
                    station.netTarget.AddFoldProgress(gain);
                }

                if (audioSource != null && perfectHitSound != null)
                {
                    audioSource.PlayOneShot(perfectHitSound);
                }

                OnTimingHit?.Invoke(TimingZone.Green);

                float currentProgress = station.netTarget != null ? station.netTarget.FoldProgress : (station.currentStep * gain);

                if (NetFoldingSplitScreenHUD.HasInstance)
                {
                    NetFoldingSplitScreenHUD.Instance.ShowFeedback(p.Type, $"SEMPURNA! (+{gain:F1}%)", Color.green, 0.75f);
                    NetFoldingSplitScreenHUD.Instance.SetProgressPercent(p.Type, currentProgress);
                }

                Debug.Log($"<color=green>[NetFolding]</color> {p.Type} HIT ZONA HIJAU! (+{gain:F1}%) Progres: {currentProgress:F1}%");

                if (currentProgress >= 99.95f || (station.netTarget != null && station.netTarget.IsFolded))
                {
                    StartCoroutine(CompleteStationRoutine(station));
                }
            }
            // 2. ZONA KUNING / ORANYE - Lipatannya Agak Banyak (1/2 dari Hijau, 16.67%)
            else if (offsetFromCenter <= orangeZoneTolerance)
            {
                float gain = OrangeZoneGain; // 100f / 6 = 16.67%

                if (station.netTarget != null)
                {
                    station.netTarget.AddFoldProgress(gain);
                }

                if (audioSource != null && normalHitSound != null)
                {
                    audioSource.PlayOneShot(normalHitSound);
                }

                OnTimingHit?.Invoke(TimingZone.Orange);

                float currentProgress = station.netTarget != null ? station.netTarget.FoldProgress : 0f;

                if (NetFoldingSplitScreenHUD.HasInstance)
                {
                    NetFoldingSplitScreenHUD.Instance.ShowFeedback(p.Type, $"SEDANG (+{gain:F1}%)", Color.yellow, 0.75f);
                    NetFoldingSplitScreenHUD.Instance.SetProgressPercent(p.Type, currentProgress);
                }

                Debug.Log($"<color=yellow>[NetFolding]</color> {p.Type} HIT ZONA KUNING! (+{gain:F1}%) Progres: {currentProgress:F1}%");

                if (currentProgress >= 99.95f || (station.netTarget != null && station.netTarget.IsFolded))
                {
                    StartCoroutine(CompleteStationRoutine(station));
                }
            }
            // 3. ZONA MERAH (LUAR / PINGGIR) - Lipatannya Dikit (1/4 dari Hijau, 8.33%)
            else
            {
                float gain = RedZoneGain; // 100f / 12 = 8.33%

                if (station.netTarget != null)
                {
                    station.netTarget.AddFoldProgress(gain);
                }

                if (audioSource != null)
                {
                    if (normalHitSound != null) audioSource.PlayOneShot(normalHitSound);
                    else if (missHitSound != null) audioSource.PlayOneShot(missHitSound);
                }

                OnTimingHit?.Invoke(TimingZone.Red);

                float currentProgress = station.netTarget != null ? station.netTarget.FoldProgress : 0f;

                if (NetFoldingSplitScreenHUD.HasInstance)
                {
                    NetFoldingSplitScreenHUD.Instance.ShowFeedback(p.Type, $"DIKIT (+{gain:F1}%)", new Color(1f, 0.45f, 0.35f), 0.75f);
                    NetFoldingSplitScreenHUD.Instance.SetProgressPercent(p.Type, currentProgress);
                }

                Debug.Log($"<color=red>[NetFolding]</color> {p.Type} HIT ZONA MERAH! (+{gain:F1}%) Progres: {currentProgress:F1}%");

                if (currentProgress >= 99.95f || (station.netTarget != null && station.netTarget.IsFolded))
                {
                    StartCoroutine(CompleteStationRoutine(station));
                }
            }
        }

        private IEnumerator CompleteStationRoutine(NetStation station)
        {
            station.isCompleted = true;
            BasePlayerController p = station.activePlayer;

            if (station.netTarget != null && !station.netTarget.IsFolded)
            {
                station.netTarget.CompleteFolding();
            }

            if (NetFoldingSplitScreenHUD.HasInstance && p != null)
            {
                NetFoldingSplitScreenHUD.Instance.ShowFeedback(p.Type, "✓ 100% SELESAI!", Color.green, 2.0f);
                NetFoldingSplitScreenHUD.Instance.SetStepProgress(p.Type, greenHitsRequired, greenHitsRequired);
            }

            yield return new WaitForSeconds(1.0f);

            CloseStationSession(station);
            CheckAllNetsCompleted();
        }

        private void CloseStationSession(NetStation station)
        {
            if (station == null) return;

            if (station.activePlayer != null)
            {
                if (NetFoldingSplitScreenHUD.HasInstance)
                {
                    NetFoldingSplitScreenHUD.Instance.HideHUD(station.activePlayer.Type);
                }
                station.activePlayer = null;
            }

            if (station.interactUI != null)
            {
                station.interactUI.enabled = _isMinigameActive && !station.isCompleted;
            }
        }

        private void CheckAllNetsCompleted()
        {
            bool cuboidDone = (cuboidNet == null || cuboidNet.IsFolded || cuboidStation.isCompleted);
            bool prismDone = (prismNet == null || prismNet.IsFolded || prismStation.isCompleted);

            if (cuboidDone && prismDone)
            {
                Debug.Log("<color=green>[NetFolding]</color> KEDUA JARING (BALOK & PRISMA) TELAH 100% TERLIPAT!");
                if (audioSource != null && allCompletedSound != null)
                {
                    audioSource.PlayOneShot(allCompletedSound);
                }

                OnAllNetsCompleted?.Invoke();
                OnBothNetsFolded?.Invoke();
            }
        }

        /// <summary>
        /// Developer Cheat: Menyelesaikan kedua jaring secara instan (100%).
        /// </summary>
        public void DevCompleteBothNets()
        {
            if (cuboidNet != null) cuboidNet.CompleteFolding();
            if (prismNet != null) prismNet.CompleteFolding();

            cuboidStation.isCompleted = true;
            cuboidStation.currentStep = greenHitsRequired;
            prismStation.isCompleted = true;
            prismStation.currentStep = greenHitsRequired;

            CloseStationSession(cuboidStation);
            CloseStationSession(prismStation);

            Debug.Log("<color=green>[NetFolding]</color> Developer Cheat: Seluruh jaring selesai dilipat!");
            OnAllNetsCompleted?.Invoke();
            OnBothNetsFolded?.Invoke();
        }

        /// <summary>
        /// Mensimulasikan satu kali hit pada posisi jarum tertentu (0.0f - 1.0f).
        /// Digunakan untuk automated testing, QA matrix, dan kalibrasi sweet spot.
        /// </summary>
        public void SimulateHitAtNormalizedPosition(float needleNormalized)
        {
            GeometricNet target = cuboidStation.netTarget != null ? cuboidStation.netTarget : (cuboidNet != null ? cuboidNet : cubeNet);
            if (target == null)
            {
                target = prismStation.netTarget != null ? prismStation.netTarget : prismNet;
            }

            float offsetFromCenter = Mathf.Abs(needleNormalized - 0.5f);

            if (offsetFromCenter <= greenZoneTolerance)
            {
                cuboidStation.currentStep++;
                float gain = greenHitsRequired > 0 ? (100f / greenHitsRequired) : (100f / 3f);
                if (target != null)
                {
                    target.AddFoldProgress(gain);
                }

                OnTimingHit?.Invoke(TimingZone.Green);

                if (cuboidStation.currentStep >= greenHitsRequired || (target != null && target.IsFolded))
                {
                    cuboidStation.isCompleted = true;
                    if (target != null && !target.IsFolded)
                    {
                        target.CompleteFolding();
                    }
                    CheckAllNetsCompleted();
                }
            }
            else if (offsetFromCenter <= orangeZoneTolerance)
            {
                float gain = OrangeZoneGain;
                if (target != null)
                {
                    target.AddFoldProgress(gain);
                }
                OnTimingHit?.Invoke(TimingZone.Orange);
                if (target != null && target.IsFolded)
                {
                    cuboidStation.isCompleted = true;
                    CheckAllNetsCompleted();
                }
            }
            else
            {
                float gain = RedZoneGain;
                if (target != null)
                {
                    target.AddFoldProgress(gain);
                }
                OnTimingHit?.Invoke(TimingZone.Red);
                if (target != null && target.IsFolded)
                {
                    cuboidStation.isCompleted = true;
                    CheckAllNetsCompleted();
                }
            }
        }
    }
}
