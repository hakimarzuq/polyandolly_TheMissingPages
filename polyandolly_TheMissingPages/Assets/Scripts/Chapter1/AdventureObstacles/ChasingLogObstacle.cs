using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Chapter1.Common;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using PolyAndOlly.Puzzle;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Mekanik Kejar-Kejaran Log Pohon Raksasa di Zona Adventure 5 (Klimaks).
    /// Log menggelinding maju sepanjang lintasan datar Y=45 saat pemain melewati garis start,
    /// dan me-reset bersih pemain beserta seluruh rintangan apabila ada yang tertabrak atau terjatuh.
    /// </summary>
    public class ChasingLogObstacle : MonoBehaviour
    {
        [Header("Log References")]
        [SerializeField] private Transform logBody;
        [SerializeField] private Transform logVisualSpin;
        [SerializeField] private SimpleCheckpoint hubCheckpoint;
        [SerializeField] private TextMeshPro bannerLabel;

        [Header("Chase Parameters")]
        [SerializeField] private float startTriggerZ = 495.5f;
        [SerializeField] private float stopTargetZ = 538.9f;
        [SerializeField] private float finishSafeZ = 540.0f;
        [SerializeField] private float rollSpeed = 3.55f;
        [SerializeField] private float logRadius = 1.35f;
        [SerializeField] private float logHalfWidth = 8.4f;
        [SerializeField] private float trackSurfaceY = 45.0f;

        [Header("Resettable Chase Obstacles")]
        [SerializeField] private List<BreakableOrigamiBarrier> breakableWalls = new List<BreakableOrigamiBarrier>();
        [SerializeField] private List<AnimatedBridgeOrLadder> animatedGates = new List<AnimatedBridgeOrLadder>();
        [SerializeField] private List<SlamButton> chaseButtons = new List<SlamButton>();
        [SerializeField] private List<TelekinesisAnchorItem> telekinesisBlocks = new List<TelekinesisAnchorItem>();

        [SerializeField, HideInInspector] private Vector3 _initialLogPosition;
        private Quaternion _initialVisualRotation = Quaternion.identity;
        private bool _hasInitialized = false;
        private bool _chaseStarted = false;
        private bool _chaseCompleted = false;
        private bool _isResetting = false;
        private float _lastResetTime = -10f;
        private AudioSource _rollLoopSource;

        public void Configure(
            Transform body,
            Transform visualSpin,
            SimpleCheckpoint startCheckpoint,
            TextMeshPro label,
            float triggerZ = 495.5f,
            float stopZ = 538.9f,
            float safeZ = 540.0f,
            float speed = 3.55f)
        {
            logBody = body;
            logVisualSpin = visualSpin;
            hubCheckpoint = startCheckpoint;
            bannerLabel = label;
            startTriggerZ = triggerZ;
            stopTargetZ = stopZ;
            finishSafeZ = safeZ;
            rollSpeed = speed;
            if (logBody != null) _initialLogPosition = logBody.position;
            if (logVisualSpin != null) _initialVisualRotation = logVisualSpin.localRotation;
            _hasInitialized = true;
        }

        public void SetResettableObstacles(
            BreakableOrigamiBarrier[] walls,
            AnimatedBridgeOrLadder[] gates,
            SlamButton[] buttons,
            TelekinesisAnchorItem[] anchors)
        {
            breakableWalls = walls != null ? new List<BreakableOrigamiBarrier>(walls) : new List<BreakableOrigamiBarrier>();
            animatedGates = gates != null ? new List<AnimatedBridgeOrLadder>(gates) : new List<AnimatedBridgeOrLadder>();
            chaseButtons = buttons != null ? new List<SlamButton>(buttons) : new List<SlamButton>();
            telekinesisBlocks = anchors != null ? new List<TelekinesisAnchorItem>(anchors) : new List<TelekinesisAnchorItem>();
        }

        private void Awake()
        {
            if (logBody != null) _initialLogPosition = logBody.position;
            if (logVisualSpin != null) _initialVisualRotation = logVisualSpin.localRotation;
            _hasInitialized = true;
        }

        private void OnEnable()
        {
            PlayerRespawnSystem.OnPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            PlayerRespawnSystem.OnPlayerRespawned -= HandlePlayerRespawned;
            StopRollAudio();
        }

        private void StartRollAudio()
        {
            if (!Application.isPlaying) return;
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            lib?.ch1ChasingLogStart?.PlayAt(logBody != null ? logBody.position : transform.position, 0.95f);
            if (_rollLoopSource == null && lib != null && lib.ch1ChasingLogRollLoop != null)
            {
                GameObject host = logBody != null ? logBody.gameObject : gameObject;
                _rollLoopSource = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(host, lib.ch1ChasingLogRollLoop, 0.82f, 4f, 36f, 0.85f);
            }
            if (_rollLoopSource != null && !_rollLoopSource.isPlaying) _rollLoopSource.Play();
        }

        private void StopRollAudio()
        {
            if (_rollLoopSource != null && _rollLoopSource.isPlaying) _rollLoopSource.Stop();
        }

        private void HandlePlayerRespawned(GameObject playerObj)
        {
            if (_isResetting || !_chaseStarted || _chaseCompleted) return;
            if (hubCheckpoint != null && PlayerRespawnSystem.ActiveCheckpoint == hubCheckpoint)
            {
                TriggerFailAndResetChase(teleportPlayers: true);
            }
        }

        private void Update()
        {
            if (logBody == null || _chaseCompleted || _isResetting) return;

            var players = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            if (players.Length == 0) return;

            if (!_chaseStarted)
            {
                // Mulailah kejaran setelah pemain menapaki lintasan datar di depan hub
                if (Time.time - _lastResetTime < 0.8f) return;

                for (int i = 0; i < players.Length; i++)
                {
                    var p = players[i];
                    if (p == null) continue;
                    Vector3 pos = p.transform.position;
                    if (pos.z >= startTriggerZ && pos.z < finishSafeZ && Mathf.Abs(pos.y - trackSurfaceY) < 4.5f)
                    {
                        _chaseStarted = true;
                        StartRollAudio();
                        UpdateBanner("<color=#FF7043><b>LARI! LOG RAKSASA MENGEJAR!</b></color>\n<size=65%>Bekerja sama lewati kolong, dinding 1.5x, telekinesis & tombol gerbang!</size>");
                        break;
                    }
                }
                return;
            }

            // Gerakkan log maju di sumbu +Z
            Vector3 nextPos = logBody.position + Vector3.forward * (rollSpeed * Time.deltaTime);
            if (nextPos.z >= stopTargetZ)
            {
                nextPos.z = stopTargetZ;
                logBody.position = nextPos;
                CompleteChase();
                return;
            }
            logBody.position = nextPos;

            // Putar silinder log sesuai kecepatan maju
            if (logVisualSpin != null)
            {
                float degPerSec = (rollSpeed / Mathf.Max(0.25f, logRadius)) * Mathf.Rad2Deg;
                logVisualSpin.Rotate(degPerSec * Time.deltaTime, 0f, 0f, Space.Self);
            }

            // Cek apakah seluruh pemain sudah melewati pilar aman
            bool allSafe = true;
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null) continue;
                Vector3 pos = p.transform.position;

                if (pos.z < finishSafeZ)
                {
                    allSafe = false;
                }

                // Cek benturan dengan badan log (Z, X, dan Y sepanjang jalur Y=45)
                if (!DeveloperModeManager.IsGodMode)
                {
                    bool hitZ = Mathf.Abs(pos.z - nextPos.z) <= (logRadius * 0.92f);
                    bool hitX = Mathf.Abs(pos.x - nextPos.x) <= logHalfWidth;
                    bool hitY = pos.y >= (trackSurfaceY - 1.0f) && pos.y <= (trackSurfaceY + logRadius * 2.2f);
                    if (hitZ && hitX && hitY)
                    {
                        PolyAndOlly.Audio.AudioManager.Library?.ch1ChasingLogHit?.PlayAt(pos, 0.98f);
                        TriggerFailAndResetChase(teleportPlayers: true);
                        return;
                    }
                }
            }

            if (allSafe)
            {
                CompleteChase();
            }
        }

        private void CompleteChase()
        {
            _chaseCompleted = true;
            StopRollAudio();
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.sharedPhaseFanfare?.Play(0.9f);
            }
            UpdateBanner("<color=#7CFF6B><b>AMAN! LOG TERTAHAN PILAR BATU!</b></color>\n<size=65%>Terus maju menuju Podium Finish Chapter 1!</size>");
        }

        public void TriggerFailAndResetChase(bool teleportPlayers)
        {
            if (_isResetting) return;
            _isResetting = true;
            _lastResetTime = Time.time;

            if (OllyTelekinesis.Instance != null && OllyTelekinesis.Instance.IsHoldingObject && OllyTelekinesis.Instance.HeldRigidbody != null)
            {
                OllyTelekinesis.Instance.NotifyObjectSnapped(OllyTelekinesis.Instance.HeldRigidbody);
            }

            if (teleportPlayers && hubCheckpoint != null)
            {
                var players = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
                for (int i = 0; i < players.Length; i++)
                {
                    var p = players[i];
                    if (p == null) continue;
                    int playerNum = p.Type == PlayerType.Olly ? 2 : 1;
                    Vector3 spawnPos = hubCheckpoint.GetSpawnPosition(playerNum);
                    Quaternion spawnRot = hubCheckpoint.GetSpawnRotation(playerNum);

                    p.ClearPlatformVelocity();
                    p.SetLinearVelocity(Vector3.zero);
                    p.transform.SetPositionAndRotation(spawnPos, spawnRot);

                    var rb = p.RigidbodyComponent ?? p.GetComponent<Rigidbody>();
                    if (rb != null && !rb.isKinematic)
                    {
                        rb.position = spawnPos;
                        rb.rotation = spawnRot;
                    }
                }
            }

            ResetChaseRun();
            _isResetting = false;
        }

        public void ResetChaseRun()
        {
            _chaseStarted = false;
            _chaseCompleted = false;
            StopRollAudio();

            if (logBody != null) logBody.position = _initialLogPosition;
            if (logVisualSpin != null) logVisualSpin.localRotation = _initialVisualRotation;

            for (int i = 0; i < breakableWalls.Count; i++)
            {
                if (breakableWalls[i] != null) breakableWalls[i].ResetBarrier();
            }
            for (int i = 0; i < animatedGates.Count; i++)
            {
                if (animatedGates[i] != null) animatedGates[i].ResetToInitial();
            }
            for (int i = 0; i < chaseButtons.Count; i++)
            {
                if (chaseButtons[i] != null) chaseButtons[i].InstantReset();
            }
            for (int i = 0; i < telekinesisBlocks.Count; i++)
            {
                if (telekinesisBlocks[i] != null) telekinesisBlocks[i].ResetToHome();
            }

            UpdateBanner("<b>ZONA 5 (KLIMAKS): KEJAR-KEJARAN LOG POHON RAKSASA!</b>\n<size=65%>Siap-siap berlari ke Utara (Z+) begitu kalian maju melewati garis start!</size>");
        }

        private void UpdateBanner(string msg)
        {
            if (bannerLabel != null) bannerLabel.text = msg;
        }
    }
}
