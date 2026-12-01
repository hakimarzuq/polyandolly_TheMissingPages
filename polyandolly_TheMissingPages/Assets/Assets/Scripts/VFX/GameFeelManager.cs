using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using PolyAndOlly.Cameras;
using PolyAndOlly.Core;
using PolyAndOlly.Player;

namespace PolyAndOlly.VFX
{
    /// <summary>
    /// Orchestrates multi-channel Game Feel (Juice):
    /// - Overlapping-safe token Hit-Stop (never fights Pause menu or leaves timeScale stuck)
    /// - Dual-camera trauma shake & FOV punch (split-screen player targeted or global)
    /// - Gamepad haptics (low/high motor rumble with smooth unscaled decay, safe zero-on-quit)
    /// </summary>
    public class GameFeelManager : MonoBehaviour
    {
        private static GameFeelManager _instance;
        public static GameFeelManager Instance
        {
            get
            {
                if (_instance == null) EnsureBootstrapped();
                return _instance;
            }
        }

        private int _hitStopToken = 0;
        private bool _inHitStop = false;
        private float _savedPreHitStopTimeScale = 1f;

        private Coroutine _rumblePolyRoutine;
        private Coroutine _rumbleOllyRoutine;
        private Coroutine _rumbleAllRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterFirstSceneLoad()
        {
            EnsureBootstrapped();
        }

        public static void EnsureBootstrapped()
        {
            if (_instance != null) return;
            var existing = FindAnyObjectByType<GameFeelManager>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                return;
            }

            var go = new GameObject("PolyAndOlly_GameFeelManager");
            _instance = go.AddComponent<GameFeelManager>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            RestoreHitStopImmediate();
            StopAllGamepadRumble();
        }

        private void OnApplicationQuit()
        {
            RestoreHitStopImmediate();
            StopAllGamepadRumble();
        }

        private void OnDestroy()
        {
            RestoreHitStopImmediate();
            StopAllGamepadRumble();
            if (_instance == this) _instance = null;
        }

        private void OnSceneUnloaded(Scene scene)
        {
            RestoreHitStopImmediate();
            StopAllGamepadRumble();
        }

        // ------------------------------------------------------------------
        // Public Static Convenience API
        // ------------------------------------------------------------------

        public static void TriggerHitStop(float duration = 0.048f, float slowScale = 0.05f)
        {
            if (Instance != null) Instance.StartHitStop(duration, slowScale);
        }

        public static void AddCameraTrauma(float amount, Vector3? worldPos = null, float maxRadius = 28f, PlayerType? targetPlayer = null)
        {
            if (Instance != null) Instance.ApplyCameraTrauma(amount, worldPos, maxRadius, targetPlayer);
        }

        public static void AddCameraFovPunch(float deltaFov, PlayerType? targetPlayer = null, float returnSpeed = 9.0f)
        {
            if (Instance != null) Instance.ApplyCameraFovPunch(deltaFov, targetPlayer, returnSpeed);
        }

        public static void TriggerRumble(PlayerType? targetPlayer, float lowFreq, float highFreq, float duration)
        {
            if (Instance != null) Instance.StartGamepadRumble(targetPlayer, lowFreq, highFreq, duration);
        }

        public static void PlayTierFeedback(FeelTier tier, Vector3 pos, PlayerType? player = null, bool allowHitStop = true)
        {
            switch (tier)
            {
                case FeelTier.Small:
                    AddCameraTrauma(0.10f, pos, 18f, player);
                    TriggerRumble(player, 0.14f, 0.22f, 0.06f);
                    break;
                case FeelTier.Medium:
                    if (allowHitStop) TriggerHitStop(0.036f, 0.06f);
                    AddCameraTrauma(0.28f, pos, 24f, player);
                    AddCameraFovPunch(1.5f, player);
                    TriggerRumble(player, 0.35f, 0.48f, 0.12f);
                    break;
                case FeelTier.Large:
                    if (allowHitStop) TriggerHitStop(0.058f, 0.04f);
                    AddCameraTrauma(0.55f, pos, 32f, player);
                    AddCameraFovPunch(3.5f, player);
                    TriggerRumble(player, 0.72f, 0.85f, 0.22f);
                    break;
            }
        }

        // ------------------------------------------------------------------
        // Hit-Stop (Token-Safe)
        // ------------------------------------------------------------------

        public void StartHitStop(float duration, float slowScale = 0.05f)
        {
            duration = Mathf.Clamp(duration, 0.01f, 0.18f);
            slowScale = Mathf.Clamp(slowScale, 0.01f, 0.5f);

            // Never override genuine Pause state (timeScale == 0 outside an active hit-stop)
            if (!_inHitStop && Time.timeScale <= 0.0001f)
            {
                return;
            }

            if (!_inHitStop)
            {
                _savedPreHitStopTimeScale = Time.timeScale > 0.001f ? Time.timeScale : 1f;
            }

            _hitStopToken++;
            int myToken = _hitStopToken;
            _inHitStop = true;
            Time.timeScale = slowScale;
            StartCoroutine(HitStopRoutine(myToken, duration));
        }

        private IEnumerator HitStopRoutine(int myToken, float duration)
        {
            yield return new WaitForSecondsRealtime(duration);
            if (myToken == _hitStopToken && _inHitStop)
            {
                // Only restore if game wasn't explicitly paused mid-freeze
                if (Time.timeScale > 0.001f)
                {
                    Time.timeScale = _savedPreHitStopTimeScale > 0.001f ? _savedPreHitStopTimeScale : 1f;
                }
                _inHitStop = false;
            }
        }

        private void RestoreHitStopImmediate()
        {
            _hitStopToken++;
            if (_inHitStop)
            {
                if (Time.timeScale > 0.001f)
                {
                    Time.timeScale = _savedPreHitStopTimeScale > 0.001f ? _savedPreHitStopTimeScale : 1f;
                }
                _inHitStop = false;
            }
        }

        // ------------------------------------------------------------------
        // Dual-Camera Trauma & FOV Punch
        // ------------------------------------------------------------------

        private void ApplyCameraTrauma(float amount, Vector3? worldPos, float maxRadius, PlayerType? targetPlayer)
        {
            if (amount <= 0.001f) return;
            var cams = FindObjectsByType<CameraController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < cams.Length; i++)
            {
                var cc = cams[i];
                if (cc == null || !cc.isActiveAndEnabled) continue;
                if (targetPlayer.HasValue && !DoesCameraMatchPlayer(cc, targetPlayer.Value)) continue;

                float falloff = 1f;
                if (worldPos.HasValue)
                {
                    float dist = Vector3.Distance(cc.transform.position, worldPos.Value);
                    falloff = Mathf.Clamp01(1f - (dist / Mathf.Max(4f, maxRadius)));
                    falloff = Mathf.Max(0.2f, falloff); // keep tactile punch readable at split-screen distances
                }

                cc.AddShakeTrauma(amount * falloff);
            }
        }

        private void ApplyCameraFovPunch(float deltaFov, PlayerType? targetPlayer, float returnSpeed)
        {
            if (Mathf.Abs(deltaFov) <= 0.01f) return;
            var cams = FindObjectsByType<CameraController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < cams.Length; i++)
            {
                var cc = cams[i];
                if (cc == null || !cc.isActiveAndEnabled) continue;
                if (targetPlayer.HasValue && !DoesCameraMatchPlayer(cc, targetPlayer.Value)) continue;
                cc.AddFovPunch(deltaFov, returnSpeed);
            }
        }

        private static bool DoesCameraMatchPlayer(CameraController cc, PlayerType playerType)
        {
            if (cc.Target != null)
            {
                var bpc = cc.Target.GetComponent<BasePlayerController>() ?? cc.Target.GetComponentInParent<BasePlayerController>();
                if (bpc != null) return bpc.Type == playerType;
            }
            string n = cc.gameObject.name.ToLowerInvariant();
            if (playerType == PlayerType.Poly && n.Contains("poly")) return true;
            if (playerType == PlayerType.Olly && n.Contains("olly")) return true;
            return false;
        }

        // ------------------------------------------------------------------
        // Gamepad Haptics
        // ------------------------------------------------------------------

        private void StartGamepadRumble(PlayerType? targetPlayer, float lowFreq, float highFreq, float duration)
        {
            if (!SettingsService.ControllerVibration) return;
            if (Gamepad.all.Count == 0) return;

            lowFreq = Mathf.Clamp01(lowFreq);
            highFreq = Mathf.Clamp01(highFreq);
            duration = Mathf.Clamp(duration, 0.02f, 0.6f);

            if (!targetPlayer.HasValue)
            {
                if (_rumbleAllRoutine != null) StopCoroutine(_rumbleAllRoutine);
                _rumbleAllRoutine = StartCoroutine(RumbleRoutine(null, lowFreq, highFreq, duration));
                return;
            }

            Gamepad pad = ResolveGamepadForPlayer(targetPlayer.Value);
            if (pad == null) return;

            if (targetPlayer.Value == PlayerType.Poly)
            {
                if (_rumblePolyRoutine != null) StopCoroutine(_rumblePolyRoutine);
                _rumblePolyRoutine = StartCoroutine(RumbleRoutine(pad, lowFreq, highFreq, duration));
            }
            else
            {
                if (_rumbleOllyRoutine != null) StopCoroutine(_rumbleOllyRoutine);
                _rumbleOllyRoutine = StartCoroutine(RumbleRoutine(pad, lowFreq, highFreq, duration));
            }
        }

        private static Gamepad ResolveGamepadForPlayer(PlayerType playerType)
        {
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && players[i].Type == playerType)
                {
                    return players[i].GetEffectiveGamepad();
                }
            }
            if (playerType == PlayerType.Poly) return Gamepad.all.Count > 0 ? Gamepad.all[0] : null;
            return Gamepad.all.Count > 1 ? Gamepad.all[1] : null;
        }

        private IEnumerator RumbleRoutine(Gamepad specificPad, float low, float high, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = 1f - (elapsed / duration);
                float ease = t * t;
                if (specificPad != null)
                {
                    if (specificPad.added) specificPad.SetMotorSpeeds(low * ease, high * ease);
                }
                else
                {
                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        if (Gamepad.all[i] != null && Gamepad.all[i].added)
                            Gamepad.all[i].SetMotorSpeeds(low * ease, high * ease);
                    }
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (specificPad != null)
            {
                if (specificPad.added) specificPad.SetMotorSpeeds(0f, 0f);
            }
            else
            {
                StopAllGamepadRumble();
            }
        }

        private static void StopAllGamepadRumble()
        {
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                if (Gamepad.all[i] != null && Gamepad.all[i].added)
                {
                    Gamepad.all[i].SetMotorSpeeds(0f, 0f);
                }
            }
        }
    }
}
