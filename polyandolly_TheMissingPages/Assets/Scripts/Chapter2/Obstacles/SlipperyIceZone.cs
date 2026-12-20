using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter2.Obstacles
{
    /// <summary>
    /// Lantai Es Licin (Ice Skating Floor) untuk Chapter 2 (Zona 1 & Zona 2):
    /// Memberikan momentum meluncur mulus (low friction + carving inertia) selama Poly/Olly berada
    /// di atas permukaan es lewat BasePlayerController.SetActivePlatformVelocity.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SlipperyIceZone : MonoBehaviour
    {
        [Header("Ice Skating Physics")]
        [Tooltip("Rasio kecepatan ekstra di atas es dibanding jalan normal.")]
        [SerializeField] private float skateBoostMultiplier = 0.42f;
        [Tooltip("Respons belok (semakin kecil semakin licin/lebar radius tikungan).")]
        [SerializeField] private float steerResponsiveness = 4.2f;
        [Tooltip("Gaya gesek perlambatan saat pemain melepas tombol gerak (m/s²).")]
        [SerializeField] private float glideDrag = 2.1f;
        [Tooltip("Maksimum kecepatan tambahan luncur es (m/s).")]
        [SerializeField] private float maxGlideSpeed = 3.8f;

        [Header("Downhill Slope Push (Turunan Licin Z2)")]
        [SerializeField] private bool enableSlopeBoost = false;
        [SerializeField] private Vector3 slopePushDir = Vector3.right;
        [SerializeField] private float slopePushAccel = 9.5f;
        [SerializeField] private float maxSlopeBonusSpeed = 7.4f;

        public void ConfigureSlopePush(Vector3 worldSlopeDir, float pushAccel = 9.5f, float maxBonusSpeed = 7.4f, float maxSpeedCap = 9.6f)
        {
            enableSlopeBoost = true;
            slopePushDir = new Vector3(worldSlopeDir.x, 0f, worldSlopeDir.z).normalized;
            if (slopePushDir.sqrMagnitude < 0.01f) slopePushDir = Vector3.right;
            slopePushAccel = pushAccel;
            maxSlopeBonusSpeed = maxBonusSpeed;
            maxGlideSpeed = Mathf.Max(maxGlideSpeed, maxSpeedCap);
        }

        [Header("Feedback VFX & Audio")]
        [SerializeField] private float sparkleInterval = 0.42f;
        [SerializeField] private float minSpeedForFeedback = 1.6f;

        private static readonly HashSet<BasePlayerController> ActiveIcePlayers = new HashSet<BasePlayerController>();

        public static bool IsPlayerOnIce(BasePlayerController player)
        {
            return player != null && ActiveIcePlayers.Contains(player);
        }

        private readonly Dictionary<BasePlayerController, Vector3> _playerGlide = new Dictionary<BasePlayerController, Vector3>();
        private readonly Dictionary<BasePlayerController, float> _nextSparkleTime = new Dictionary<BasePlayerController, float>();
        private readonly HashSet<BasePlayerController> _presentThisStep = new HashSet<BasePlayerController>();

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            var player = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (player == null || player.IsMountedVehicle || player.IsMovementLocked || player.IsKnockedBack)
                return;

            _presentThisStep.Add(player);
        }

        private void OnTriggerExit(Collider other)
        {
            var player = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (player == null) return;
            ClearPlayerIceState(player);
        }

        private void FixedUpdate()
        {
            if (_presentThisStep.Count == 0 && _playerGlide.Count == 0) return;

            var expired = ListPool<BasePlayerController>.Get();
            foreach (var kv in _playerGlide)
            {
                if (kv.Key == null || !_presentThisStep.Contains(kv.Key))
                    expired.Add(kv.Key);
            }
            for (int i = 0; i < expired.Count; i++)
            {
                if (expired[i] != null) ClearPlayerIceState(expired[i]);
                else _playerGlide.Remove(expired[i]);
            }
            ListPool<BasePlayerController>.Release(expired);

            foreach (var player in _presentThisStep)
            {
                if (player == null) continue;
                UpdatePlayerIceGlide(player);
            }
            _presentThisStep.Clear();
        }

        private void OnDisable()
        {
            var keys = new List<BasePlayerController>(_playerGlide.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                if (keys[i] != null)
                {
                    keys[i].SetActivePlatformVelocity(Vector3.zero);
                    ActiveIcePlayers.Remove(keys[i]);
                }
            }
            _playerGlide.Clear();
            _nextSparkleTime.Clear();
            _presentThisStep.Clear();
        }

        private void UpdatePlayerIceGlide(BasePlayerController player)
        {
            ActiveIcePlayers.Add(player);
            _playerGlide.TryGetValue(player, out Vector3 glide);

            if (!player.IsGrounded)
            {
                // Keep subtle momentum while hopping across ice obstacles
                glide = Vector3.MoveTowards(glide, Vector3.zero, glideDrag * 0.45f * Time.fixedDeltaTime);
                _playerGlide[player] = glide;
                player.SetActivePlatformVelocity(glide * 0.65f);
                return;
            }

            Vector3 vel = player.GetLinearVelocity();
            Vector3 horiz = new Vector3(vel.x, 0f, vel.z);
            float speed = horiz.magnitude;

            if (enableSlopeBoost)
            {
                Vector3 downTarget = slopePushDir.normalized * maxSlopeBonusSpeed;
                Vector3 steerPart = speed > 0.35f ? horiz.normalized * Mathf.Min(3.4f, speed * (skateBoostMultiplier * 1.15f)) : Vector3.zero;
                Vector3 target = downTarget + steerPart;
                if (target.magnitude > maxGlideSpeed) target = target.normalized * maxGlideSpeed;
                glide = Vector3.MoveTowards(glide, target, Mathf.Max(steerResponsiveness, slopePushAccel) * Time.fixedDeltaTime);
            }
            else if (speed > 0.35f)
            {
                Vector3 desiredCarry = horiz.normalized * Mathf.Min(maxGlideSpeed, speed * skateBoostMultiplier);
                glide = Vector3.MoveTowards(glide, desiredCarry, steerResponsiveness * Time.fixedDeltaTime);
            }
            else
            {
                glide = Vector3.MoveTowards(glide, Vector3.zero, glideDrag * Time.fixedDeltaTime);
            }

            if (glide.sqrMagnitude > maxGlideSpeed * maxGlideSpeed)
                glide = glide.normalized * maxGlideSpeed;

            _playerGlide[player] = glide;
            player.SetActivePlatformVelocity(glide);

            if (speed >= minSpeedForFeedback)
            {
                _nextSparkleTime.TryGetValue(player, out float nextT);
                if (Time.time >= nextT)
                {
                    _nextSparkleTime[player] = Time.time + sparkleInterval;
                    VFXManager.PlaySnowStepPuff(player.transform.position + Vector3.up * 0.08f, 0.9f);
                    if (AudioManager.Library != null && AudioManager.Library.ch2IceSkateGlide != null)
                        AudioManager.Library.ch2IceSkateGlide.PlayAt(player.transform.position, 0.36f);
                }
            }
        }

        private void ClearPlayerIceState(BasePlayerController player)
        {
            _playerGlide.Remove(player);
            _nextSparkleTime.Remove(player);
            _presentThisStep.Remove(player);
            if (player != null)
            {
                ActiveIcePlayers.Remove(player);
                player.SetActivePlatformVelocity(Vector3.zero);
            }
        }

        private static class ListPool<T>
        {
            private static readonly Stack<List<T>> Pool = new Stack<List<T>>();
            public static List<T> Get() => Pool.Count > 0 ? Pool.Pop() : new List<T>(4);
            public static void Release(List<T> list) { list.Clear(); Pool.Push(list); }
        }
    }
}
