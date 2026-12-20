using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using PolyAndOlly.UI;
using Chapter3.NetFolding;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Pengendali mini-game pelipatan jaring multi-stasiun untuk Chapter 3 Revisi.
    /// Mendukung pengerjaan bersamaan Poly & Olly di jaring yang berbeda,
    /// memanfaatkan HUD split-screen timing NetFolding yang sama (3x Green Hit = 100%).
    /// </summary>
    [DisallowMultipleComponent]
    public class NetBuildMinigame : MonoBehaviour
    {
        public class ActiveSession
        {
            public NetBuildItem item;
            public BasePlayerController player;
            public int currentStep = 0;
            public float needleNormalized = 0f;
            public float targetCenterNormalized = 0.5f;
            public bool movingRight = true;
            public float penaltyUntil = 0f;
            public bool isCompleted = false;
            public int startFrame = -1;
            public bool waitForInteractRelease = true;
            public bool lockedMovementByMinigame = false;
        }

        [Header("Timing Calibration")]
        [SerializeField] private float needleSpeed = 2.2f;
        [SerializeField] private float greenZoneTolerance = 0.07f;
        [SerializeField] private float orangeZoneTolerance = 0.25f;
        [SerializeField] private int greenHitsRequired = 3;
        [SerializeField] private float postHitCooldown = 0.72f;
        [SerializeField] private float missPenaltyDuration = 1.0f;
        [SerializeField] private float maxInteractionDistance = 5.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip perfectHitSound;
        [SerializeField] private AudioClip normalHitSound;
        [SerializeField] private AudioClip missHitSound;

        [Header("Structure Builder Reference")]
        [SerializeField] private StructureBuilder activeStructureBuilder;

        public static NetBuildMinigame Instance { get; private set; }

        private readonly List<NetBuildItem> _registeredItems = new List<NetBuildItem>();
        private readonly Dictionary<BasePlayerController, ActiveSession> _activeSessions = new Dictionary<BasePlayerController, ActiveSession>();
        private BasePlayerController[] _cachedPlayers;
        private bool _isActive = true;
        private bool _foldingUnlocked = false;

        public bool IsFoldingUnlocked => _foldingUnlocked;

        public event Action<NetBuildItem, GameObject> OnItemFoldedAndLaunched;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            RefreshCachedPlayers();
        }

        private void Start()
        {
            if (!NetFoldingSplitScreenHUD.HasInstance)
            {
                GameObject hudGo = new GameObject("[NetFoldingSplitScreenHUD]");
                hudGo.AddComponent<NetFoldingSplitScreenHUD>();
            }
        }

        public void SetActiveStructureBuilder(StructureBuilder builder)
        {
            this.activeStructureBuilder = builder;
        }

        public void RegisterItems(IEnumerable<NetBuildItem> items)
        {
            if (items == null) return;
            foreach (var it in items)
            {
                RegisterSingleItem(it);
            }
        }

        public void SetFoldingUnlocked(bool unlocked)
        {
            _foldingUnlocked = unlocked;
            bool allowInteract = _isActive && _foldingUnlocked;

            for (int i = 0; i < _registeredItems.Count; i++)
            {
                NetBuildItem it = _registeredItems[i];
                if (it != null)
                {
                    it.SetInteractEnabled(allowInteract && !IsItemBeingFolded(it));
                }
            }
        }

        public void RegisterSingleItem(NetBuildItem it)
        {
            if (it != null && !_registeredItems.Contains(it))
            {
                _registeredItems.Add(it);
                it.SetInteractEnabled(_isActive && _foldingUnlocked);
            }
        }

        public void UnregisterItem(NetBuildItem it)
        {
            if (it != null && _registeredItems.Contains(it))
            {
                _registeredItems.Remove(it);
            }
        }

        public void ClearRegisteredItems()
        {
            // Tutup semua sesi aktif
            var activeList = new List<BasePlayerController>(_activeSessions.Keys);
            foreach (var p in activeList)
            {
                CloseSession(p);
            }

            _registeredItems.Clear();
            _activeSessions.Clear();
        }

        public void RefreshCachedPlayers()
        {
            _cachedPlayers = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Include);
        }

        private void Update()
        {
            if (!_isActive) return;

            // 1. Cek interaksi pemain yang mendekati jaring dan menekan tombol interaksi [X] / [E] / [F]
            CheckPlayerStartInteractions();

            // 2. Perbarui pergerakan jarum dan input untuk setiap sesi aktif (Poly & Olly)
            UpdateActiveSessions();
        }

        private void CheckPlayerStartInteractions()
        {
            if (!_foldingUnlocked || PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI()) return;

            if (_cachedPlayers == null || _cachedPlayers.Length == 0)
            {
                RefreshCachedPlayers();
                if (_cachedPlayers == null || _cachedPlayers.Length == 0) return;
            }

            for (int pIdx = 0; pIdx < _cachedPlayers.Length; pIdx++)
            {
                BasePlayerController p = _cachedPlayers[pIdx];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle) continue;

                // Jika pemain sudah sedang melipat jaring, skip
                if (_activeSessions.ContainsKey(p)) continue;

                // Cari jaring terdekat yang belum selesai
                NetBuildItem nearestItem = null;
                float nearestDistSqr = maxInteractionDistance * maxInteractionDistance;

                for (int i = 0; i < _registeredItems.Count; i++)
                {
                    NetBuildItem it = _registeredItems[i];
                    if (it == null || !it.gameObject.activeInHierarchy || it.IsCompleted) continue;

                    // Cek apakah jaring ini sedang dikerjakan pemain lain
                    if (IsItemBeingFolded(it)) continue;

                    Vector3 diff = p.transform.position - it.transform.position;
                    float distSqr = diff.x * diff.x + diff.z * diff.z;
                    if (distSqr <= nearestDistSqr && Mathf.Abs(diff.y) <= 3.5f)
                    {
                        nearestDistSqr = distSqr;
                        nearestItem = it;
                    }
                }

                if (nearestItem != null)
                {
                    // Facing check: toleran saat berdiri di dalam cekungan atau bibir platform
                    if (nearestDistSqr > 4.0f)
                    {
                        Vector3 toItem = nearestItem.transform.position - p.transform.position;
                        toItem.y = 0f;
                        if (toItem.sqrMagnitude > 0.01f && Vector3.Dot(p.transform.forward, toItem.normalized) < -0.15f)
                        {
                            continue;
                        }
                    }

                    InputSourceType src = p.GetEffectiveInputSource();
                    Gamepad pad = p.GetEffectiveGamepad();

                    bool interactPressed = PlayerActionMapping.IsInteractPressed(src, pad);
                    if (interactPressed)
                    {
                        StartSession(p, nearestItem);
                    }
                }
            }
        }

        public bool IsPlayerInSession(BasePlayerController player)
        {
            return player != null && _activeSessions.ContainsKey(player);
        }

        public bool IsPlayerClaimingInteract(BasePlayerController player)
        {
            if (player == null || !player.gameObject.activeInHierarchy || player.IsMountedVehicle) return false;
            if (_activeSessions.ContainsKey(player)) return true;
            if (!_isActive || !_foldingUnlocked) return false;

            float radiusSqr = maxInteractionDistance * maxInteractionDistance;
            for (int i = 0; i < _registeredItems.Count; i++)
            {
                NetBuildItem it = _registeredItems[i];
                if (it == null || !it.gameObject.activeInHierarchy || it.IsCompleted || IsItemBeingFolded(it)) continue;
                Vector3 diff = player.transform.position - it.transform.position;
                float distSqr = diff.x * diff.x + diff.z * diff.z;
                if (distSqr <= radiusSqr && Mathf.Abs(diff.y) <= 3.5f) return true;
            }
            return false;
        }

        public bool IsItemBeingFolded(NetBuildItem item)
        {
            if (item == null) return false;
            foreach (var kvp in _activeSessions)
            {
                if (kvp.Value.item == item) return true;
            }
            return false;
        }

        public void StartSession(BasePlayerController player, NetBuildItem item)
        {
            float initialTarget = PickRandomTargetCenter(-1f);
            bool prevLocked = player.IsMovementLocked;
            player.IsMovementLocked = true;
            var rb = player.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
#else
                rb.velocity = new Vector3(0f, rb.velocity.y, 0f);
#endif
            }

            ActiveSession session = new ActiveSession
            {
                player = player,
                item = item,
                currentStep = 0,
                needleNormalized = initialTarget >= 0.5f ? 0f : 1f,
                targetCenterNormalized = initialTarget,
                movingRight = initialTarget >= 0.5f,
                penaltyUntil = 0f,
                isCompleted = false,
                startFrame = Time.frameCount,
                waitForInteractRelease = true,
                lockedMovementByMinigame = !prevLocked
            };

            _activeSessions[player] = session;
            item.SetInteractEnabled(false);

            if (!NetFoldingSplitScreenHUD.HasInstance)
            {
                GameObject hudGo = new GameObject("[NetFoldingSplitScreenHUD]");
                hudGo.AddComponent<NetFoldingSplitScreenHUD>();
            }

            InputSourceType src = player.GetEffectiveInputSource();
            string keyBadge = src == InputSourceType.GamepadDevice
                ? "[X]"
                : (src == InputSourceType.KeyboardProfile2 ? "[/]" : "[E]");

            NetFoldingSplitScreenHUD.Instance.ShowHUD(
                player.Type,
                string.Empty,
                session.currentStep,
                greenHitsRequired,
                greenZoneTolerance,
                orangeZoneTolerance,
                keyBadge
            );
            NetFoldingSplitScreenHUD.Instance.SetTargetCenter(
                player.Type,
                session.targetCenterNormalized,
                greenZoneTolerance,
                orangeZoneTolerance
            );
            NetFoldingSplitScreenHUD.Instance.SetPromptHint(
                player.Type,
                $"<color=#FFDF59><b>{keyBadge}</b></color> Lipat di Zona Hijau"
            );

            if (item.Net != null)
            {
                NetFoldingSplitScreenHUD.Instance.SetProgressPercent(player.Type, item.Net.FoldProgress);
            }

            Debug.Log($"<color=cyan>[NetBuildMinigame]</color> {player.Type} mulai merangkai jaring (target={initialTarget:F2})!");
        }

        private float PickRandomTargetCenter(float previousCenter)
        {
            // Posisi acak antara Kiri (~0.20), Tengah (~0.50), dan Kanan (~0.80)
            float[] anchors = { 0.20f, 0.50f, 0.80f };
            List<float> candidates = new List<float>(anchors.Length);
            for (int i = 0; i < anchors.Length; i++)
            {
                if (previousCenter < 0f || Mathf.Abs(anchors[i] - previousCenter) > 0.14f)
                {
                    candidates.Add(anchors[i]);
                }
            }

            float chosen = candidates.Count > 0
                ? candidates[UnityEngine.Random.Range(0, candidates.Count)]
                : anchors[UnityEngine.Random.Range(0, anchors.Length)];

            float jitter = UnityEngine.Random.Range(-0.04f, 0.04f);
            return Mathf.Clamp(chosen + jitter, 0.15f, 0.85f);
        }

        private void UpdateActiveSessions()
        {
            if (_activeSessions.Count == 0) return;

            var players = new List<BasePlayerController>(_activeSessions.Keys);
            for (int i = 0; i < players.Count; i++)
            {
                BasePlayerController p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy)
                {
                    CloseSession(p);
                    continue;
                }

                ActiveSession session = _activeSessions[p];
                if (session.isCompleted) continue;

                if (session.item == null || Vector3.Distance(p.transform.position, session.item.transform.position) > maxInteractionDistance + 2.5f)
                {
                    CloseSession(p);
                    continue;
                }

                // Cek penalti
                bool inPenalty = Time.time < session.penaltyUntil;
                if (!inPenalty)
                {
                    float speed = needleSpeed * Time.deltaTime;
                    if (session.movingRight)
                    {
                        session.needleNormalized += speed;
                        if (session.needleNormalized >= 1f)
                        {
                            session.needleNormalized = 1f;
                            session.movingRight = false;
                        }
                    }
                    else
                    {
                        session.needleNormalized -= speed;
                        if (session.needleNormalized <= 0f)
                        {
                            session.needleNormalized = 0f;
                            session.movingRight = true;
                        }
                    }
                }

                if (NetFoldingSplitScreenHUD.HasInstance)
                {
                    NetFoldingSplitScreenHUD.Instance.UpdateNeedle(p.Type, session.needleNormalized);
                }

                // Lewati input di frame yang sama saat StartSession dipanggil agar tidak terjadi instant miss
                if (Time.frameCount <= session.startFrame) continue;

                // Cek input
                InputSourceType src = p.GetEffectiveInputSource();
                Gamepad pad = p.GetEffectiveGamepad();

                if (PlayerActionMapping.IsCancelPressed(src, pad))
                {
                    CloseSession(p);
                    continue;
                }

                // Wajib lepas tombol setelah tekan (anti-spam [X])
                if (session.waitForInteractRelease)
                {
                    if (!PlayerActionMapping.IsInteractHeld(src, pad))
                    {
                        session.waitForInteractRelease = false;
                    }
                    continue;
                }

                if (inPenalty) continue;

                bool hitPressed = PlayerActionMapping.IsInteractPressed(src, pad);
                if (hitPressed)
                {
                    HandleHit(session);
                }
            }
        }

        private void HandleHit(ActiveSession session)
        {
            BasePlayerController p = session.player;
            if (p == null) return;

            if (Time.time < session.penaltyUntil) return;
            session.waitForInteractRelease = true;

            float offsetFromTarget = Mathf.Abs(session.needleNormalized - session.targetCenterNormalized);
            float gain;
            string feedbackLabel;
            Color feedbackColor;
            bool isPerfect = offsetFromTarget <= greenZoneTolerance;

            if (isPerfect)
            {
                session.currentStep++;
                gain = 100f / greenHitsRequired;
                feedbackLabel = $"SEMPURNA! (+{gain:F1}%)";
                feedbackColor = Color.green;
                session.penaltyUntil = Time.time + Mathf.Max(0.45f, postHitCooldown);
                if (audioSource != null && perfectHitSound != null) audioSource.PlayOneShot(perfectHitSound);
            }
            else if (offsetFromTarget <= orangeZoneTolerance)
            {
                gain = 100f / (greenHitsRequired * 2f);
                feedbackLabel = $"SEDANG (+{gain:F1}%)";
                feedbackColor = Color.yellow;
                session.penaltyUntil = Time.time + Mathf.Max(0.45f, postHitCooldown);
                if (audioSource != null && normalHitSound != null) audioSource.PlayOneShot(normalHitSound);
            }
            else
            {
                gain = 100f / (greenHitsRequired * 4f);
                feedbackLabel = $"DIKIT (+{gain:F1}%)";
                feedbackColor = new Color(1f, 0.45f, 0.35f);
                session.penaltyUntil = Time.time + Mathf.Max(0.6f, missPenaltyDuration);
                if (audioSource != null)
                {
                    if (normalHitSound != null) audioSource.PlayOneShot(normalHitSound);
                    else if (missHitSound != null) audioSource.PlayOneShot(missHitSound);
                }
            }

            if (session.item != null && session.item.Net != null)
            {
                session.item.Net.AddFoldProgress(gain);
                if (Application.isPlaying)
                {
                    float creasePitch = Mathf.Lerp(0.92f, 1.18f, Mathf.Clamp01(session.item.Net.FoldProgress / 100f));
                    PolyAndOlly.Audio.AudioManager.Library?.ch3NetFoldCrease?.PlayAt(session.item.transform.position, 0.80f, creasePitch);
                }
            }

            float currentProgress = session.item != null && session.item.Net != null
                ? session.item.Net.FoldProgress
                : (session.currentStep * (100f / greenHitsRequired));

            if (NetFoldingSplitScreenHUD.HasInstance)
            {
                NetFoldingSplitScreenHUD.Instance.ShowFeedback(p.Type, feedbackLabel, feedbackColor, 0.75f);
                NetFoldingSplitScreenHUD.Instance.SetProgressPercent(p.Type, currentProgress);
                if (isPerfect)
                {
                    NetFoldingSplitScreenHUD.Instance.SetStepProgress(p.Type, session.currentStep, greenHitsRequired);
                }
            }

            if (currentProgress >= 99.95f || (session.item != null && session.item.Net != null && session.item.Net.IsFolded))
            {
                StartCoroutine(CompleteSessionRoutine(session));
            }
            else
            {
                // Pindahkan posisi zona hijau secara acak & reset jarum ke ujung berlawanan agar anti-spam [X]
                session.targetCenterNormalized = PickRandomTargetCenter(session.targetCenterNormalized);
                session.needleNormalized = session.targetCenterNormalized >= 0.5f ? 0f : 1f;
                session.movingRight = session.targetCenterNormalized >= 0.5f;
                if (NetFoldingSplitScreenHUD.HasInstance)
                {
                    NetFoldingSplitScreenHUD.Instance.UpdateNeedle(p.Type, session.needleNormalized);
                    NetFoldingSplitScreenHUD.Instance.SetTargetCenter(
                        p.Type,
                        session.targetCenterNormalized,
                        greenZoneTolerance,
                        orangeZoneTolerance
                    );
                }
            }
        }

        private IEnumerator CompleteSessionRoutine(ActiveSession session)
        {
            session.isCompleted = true;
            BasePlayerController p = session.player;
            NetBuildItem item = session.item;

            if (item != null && item.Net != null && !item.Net.IsFolded)
            {
                item.Net.CompleteFolding();
            }

            if (NetFoldingSplitScreenHUD.HasInstance && p != null)
            {
                NetFoldingSplitScreenHUD.Instance.ShowFeedback(p.Type, "✓ 100% SELESAI!", Color.green, 2.0f);
                NetFoldingSplitScreenHUD.Instance.SetStepProgress(p.Type, greenHitsRequired, greenHitsRequired);
            }

            yield return new WaitForSeconds(0.6f);

            CloseSession(p);

            // Luncurkan solid 3D terbang menuju struktur bangunan
            if (item != null)
            {
                LaunchSolidToStructure(item);
            }
        }

        private void LaunchSolidToStructure(NetBuildItem item)
        {
            Vector3 startPos = item.SolidSpawnAnchor.position;
            GameObject solid = item.DetachSolidInstance();

            StructureSlot assignedSlot = null;
            if (activeStructureBuilder != null)
            {
                activeStructureBuilder.TryAssignSolid(item.Shape, out assignedSlot);
            }

            FlyingSolid.Launch(solid, item.Shape, assignedSlot, activeStructureBuilder, startPos, () =>
            {
                OnItemFoldedAndLaunched?.Invoke(item, solid);
            });
        }

        private void CloseSession(BasePlayerController player)
        {
            if (player == null) return;

            if (_activeSessions.TryGetValue(player, out ActiveSession session))
            {
                if (session.lockedMovementByMinigame)
                {
                    player.IsMovementLocked = false;
                }

                if (NetFoldingSplitScreenHUD.HasInstance)
                {
                    NetFoldingSplitScreenHUD.Instance.HideHUD(player.Type);
                }

                if (session.item != null && !session.item.IsCompleted)
                {
                    session.item.SetInteractEnabled(_isActive && _foldingUnlocked);
                }

                _activeSessions.Remove(player);
            }
        }
    }
}
