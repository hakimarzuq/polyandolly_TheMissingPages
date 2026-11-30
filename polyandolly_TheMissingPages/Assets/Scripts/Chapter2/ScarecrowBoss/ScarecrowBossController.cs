using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Audio;
using PolyAndOlly.VFX;

namespace Chapter2.ScarecrowBoss
{
    /// <summary>
    /// Kontroler Mini-Boss Orang-orangan Sawah (Giant Scarecrow Artillery).
    /// - Patroli kiri-kanan (Ping-pong).
    /// - Menembakkan 3 rudal beruntun ke area pemain/ketapel lalu jeda (cooldown).
    /// - Menerima damage dari batu ketapel (CatapultBoulder).
    /// </summary>
    public class ScarecrowBossController : MonoBehaviour
    {
        [Header("Boss Identity & Status")]
        [SerializeField] private string bossName = "Scarecrow_Front";
        [SerializeField] private int maxHealth = 2;
        [SerializeField] private int currentHealth = 2;

        [Header("Patrol Movement")]
        [SerializeField] private float patrolSpeed = 4f;
        [SerializeField] private float minX = -12f;
        [SerializeField] private float maxX = 12f;
        [SerializeField] private bool movingRight = true;

        [Header("Missile Attack Settings")]
        [SerializeField] private GameObject missilePrefab;
        [SerializeField] private Transform[] missileLaunchPointers;
        [SerializeField] private float attackCooldown = 5f;
        [SerializeField] private int missilesPerSalvo = 3;
        [SerializeField] private float intervalBetweenMissiles = 0.4f;
        [SerializeField] private float flightDuration = 2.5f;

        [Header("Target Search")]
        [SerializeField] private Transform defaultTargetArea;

        [Header("Visual Feedback")]
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private Color hitFlashColor = Color.red;
        [SerializeField] private Transform backpackLauncher;

        [Header("Events")]
        public UnityEvent<int> OnHealthChanged;
        public UnityEvent OnDamaged;
        public UnityEvent OnDefeated;

        public bool IsDead => currentHealth <= 0;
        public int CurrentHealth => currentHealth;

        private float _nextAttackTime;
        private bool _isFiring;
        private Dictionary<Renderer, Color> _originalColors = new Dictionary<Renderer, Color>();

        public static int ActiveBossCount { get; private set; } = 0;
        public static event System.Action OnAllBossesDefeated;

        public static bool AreAllBossesDefeated()
        {
            var allBosses = Object.FindObjectsByType<ScarecrowBossController>(FindObjectsInactive.Exclude);
            if (allBosses == null || allBosses.Length == 0) return true;
            foreach (var b in allBosses)
            {
                if (b != null && !b.IsDead) return false;
            }
            return true;
        }

        // Koordinasi serangan salvo antar-boss (desain ritme co-op ala It Takes Two)
        private static float _globalNextSalvoAllowedTime = 0f;
        private static bool _globalSalvoInProgress = false;
        private static bool _hasTriggeredEntryGrace = false;

        private void OnEnable()
        {
            ActiveBossCount++;
        }

        private void OnDisable()
        {
            ActiveBossCount = Mathf.Max(0, ActiveBossCount - 1);
            if (ActiveBossCount == 0)
            {
                _globalSalvoInProgress = false;
                _hasTriggeredEntryGrace = false;
                _globalNextSalvoAllowedTime = 0f;
            }
        }

        private MaterialPropertyBlock _flashMpb;
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            currentHealth = maxHealth;
            _nextAttackTime = Time.time + Random.Range(4f, 6f);
            _flashMpb = new MaterialPropertyBlock();

            if (bodyRenderers == null || bodyRenderers.Length == 0)
            {
                bodyRenderers = GetComponentsInChildren<Renderer>();
            }

            foreach (var r in bodyRenderers)
            {
                if (r == null || r.sharedMaterial == null) continue;
                var sm = r.sharedMaterial;
                if (sm.HasProperty(BaseColorPropId))
                {
                    _originalColors[r] = sm.GetColor(BaseColorPropId);
                }
                else if (sm.HasProperty(ColorPropId))
                {
                    _originalColors[r] = sm.GetColor(ColorPropId);
                }
            }
        }

        private void Update()
        {
            if (IsDead) return;

            PatrolMove();

            if (ArePlayersInBossArena())
            {
                // Jeda toleransi saat pemain pertama kali memasuki arena boss ground
                if (!_hasTriggeredEntryGrace)
                {
                    _hasTriggeredEntryGrace = true;
                    _globalNextSalvoAllowedTime = Mathf.Max(_globalNextSalvoAllowedTime, Time.time + 6.0f);
                }

                // Cek kriteria serangan salvo:
                // 1. Tidak ada rudal salvo lain yang sedang meluncur di udara (_globalSalvoInProgress == false)
                // 2. Cooldown global antar-boss telah terpenuhi
                // 3. Cooldown lokal boss ini telah terpenuhi
                // 4. Boss ini tidak sedang dalam rutinitas menembak
                if (Time.time >= _globalNextSalvoAllowedTime && !_globalSalvoInProgress && Time.time >= _nextAttackTime && !_isFiring)
                {
                    StartCoroutine(FireMissileSalvoRoutine());
                }
            }
            else
            {
                // Tunda tembakan sampai pemain tiba di area boss ground
                _nextAttackTime = Time.time + 2.0f;
            }
        }

        private void PatrolMove()
        {
            Vector3 pos = transform.position;
            float moveStep = patrolSpeed * Time.deltaTime;

            if (movingRight)
            {
                pos.x += moveStep;
                if (pos.x >= maxX)
                {
                    pos.x = maxX;
                    movingRight = false;
                }
            }
            else
            {
                pos.x -= moveStep;
                if (pos.x <= minX)
                {
                    pos.x = minX;
                    movingRight = true;
                }
            }

            transform.position = pos;
        }

        private IEnumerator FireMissileSalvoRoutine()
        {
            _isFiring = true;
            _globalSalvoInProgress = true;

            for (int i = 0; i < missilesPerSalvo; i++)
            {
                if (IsDead) break;

                FireSingleMissile(i);
                yield return new WaitForSeconds(intervalBetweenMissiles);
            }

            // Tunggu hingga seluruh proyektil salvo ini tuntas mendarat dan meledak di tanah
            yield return new WaitForSeconds(flightDuration + 0.3f);

            _isFiring = false;
            _globalSalvoInProgress = false;

            // Cooldown resmi dimulai SETELAH rudal meledak!
            // Memberikan jendela waktu bernapas (breathing room) yang cukup bagi pemain:
            // Olly mengangkat batu & memasang ke mangkuk ketapel, dan Poly mengarahkan kemudi
            float cooldown = Mathf.Max(attackCooldown, 7.0f);
            _globalNextSalvoAllowedTime = Time.time + cooldown;
            _nextAttackTime = Time.time + cooldown;
        }

        private void FireSingleMissile(int index)
        {
            Vector3 startPos = transform.position + Vector3.up * 3.5f;
            if (missileLaunchPointers != null && missileLaunchPointers.Length > 0)
            {
                var pt = missileLaunchPointers[index % missileLaunchPointers.Length];
                if (pt != null) startPos = pt.position;
            }

            Vector3 targetPos = GetTargetPosition();

            // Berikan sedikit random scatter di sekitar target
            Vector2 randomSpread = Random.insideUnitCircle * 2.5f;
            targetPos.x += randomSpread.x;
            targetPos.z += randomSpread.y;

            // Kunci target strictly hanya di dalam area boss ground (Arena_Ground)
            targetPos.x = Mathf.Clamp(targetPos.x, -16f, 16f);
            targetPos.z = Mathf.Clamp(targetPos.z, 140f, 185f);
            targetPos.y = 0f; // Target di atas permukaan tanah boss ground

            GameObject missileObj;
            if (missilePrefab != null)
            {
                missileObj = Instantiate(missilePrefab, startPos, Quaternion.identity);
            }
            else
            {
                // Fallback proyektil rudal jika prefab belum disetel di inspector
                missileObj = new GameObject("Missile_Salvo_" + index);
                missileObj.transform.position = startPos;
            }

            var missileComp = missileObj.GetComponent<ScarecrowMissile>();
            if (missileComp == null)
            {
                missileComp = missileObj.AddComponent<ScarecrowMissile>();
            }

            missileComp.Launch(startPos, targetPos, flightDuration);
        }

        /// <summary>
        /// Mengecek apakah ada pemain yang sudah mencapai area boss ground (Z >= 135).
        /// </summary>
        public bool ArePlayersInBossArena()
        {
            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p != null && p.gameObject.activeInHierarchy && p.transform.position.z >= 135f)
                {
                    return true;
                }
            }
            return false;
        }

        private readonly List<PolyAndOlly.Player.BasePlayerController> _arenaPlayersScratch = new List<PolyAndOlly.Player.BasePlayerController>(4);

        private Vector3 GetTargetPosition()
        {
            // Cari player yang berada di dalam arena boss ground (Z >= 135)
            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            _arenaPlayersScratch.Clear();
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p != null && p.gameObject.activeInHierarchy && p.transform.position.z >= 135f)
                {
                    _arenaPlayersScratch.Add(p);
                }
            }

            if (_arenaPlayersScratch.Count > 0)
            {
                var chosenPlayer = _arenaPlayersScratch[Random.Range(0, _arenaPlayersScratch.Count)];
                if (chosenPlayer != null)
                {
                    return chosenPlayer.transform.position;
                }
            }

            // Cek jika ada Catapult di scene (posisi Z = 145)
            var catapult = GameObject.Find("Catapult_Vehicle");
            if (catapult != null)
            {
                return catapult.transform.position;
            }

            if (defaultTargetArea != null)
            {
                return defaultTargetArea.position;
            }

            return new Vector3(0f, 0f, 155f);
        }

        /// <summary>
        /// Dipanggil saat terkena hantaman batu ketapel.
        /// </summary>
        public void TakeDamage(int damage = 1)
        {
            if (IsDead) return;

            currentHealth = Mathf.Max(0, currentHealth - damage);
            OnHealthChanged?.Invoke(currentHealth);
            OnDamaged?.Invoke();

            // Reward window / hit stun ala It Takes Two:
            // Tunda tembakan berikutnya sebesar 6 detik saat boss terkena hantaman batu
            _globalNextSalvoAllowedTime = Mathf.Max(_globalNextSalvoAllowedTime, Time.time + 6.0f);
            _nextAttackTime = Mathf.Max(_nextAttackTime, Time.time + 6.0f);

            StartCoroutine(FlashRoutine());
            VFXManager.Play(VFXId.SlamImpact, transform.position + Vector3.up * 1.6f, Vector3.up, 1.25f);
            GameFeelManager.TriggerHitStop(0.05f, 0.05f);
            GameFeelManager.AddCameraTrauma(0.45f, transform.position, 45f, null);
            GameFeelManager.TriggerRumble(null, 0.6f, 0.72f, 0.18f);

            Debug.Log($"[ScarecrowBoss] '{bossName}' terkena damage! Sisa HP: {currentHealth}/{maxHealth}");

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private IEnumerator FlashRoutine()
        {
            if (_flashMpb == null) _flashMpb = new MaterialPropertyBlock();

            foreach (var kvp in _originalColors)
            {
                if (kvp.Key != null && kvp.Key.sharedMaterial != null)
                {
                    kvp.Key.GetPropertyBlock(_flashMpb);
                    if (kvp.Key.sharedMaterial.HasProperty(BaseColorPropId)) _flashMpb.SetColor(BaseColorPropId, hitFlashColor);
                    if (kvp.Key.sharedMaterial.HasProperty(ColorPropId)) _flashMpb.SetColor(ColorPropId, hitFlashColor);
                    kvp.Key.SetPropertyBlock(_flashMpb);
                }
            }

            yield return new WaitForSeconds(0.2f);

            foreach (var kvp in _originalColors)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.SetPropertyBlock(null);
                }
            }
        }

        private void Die()
        {
            _isFiring = false;
            _globalSalvoInProgress = false;
            _globalNextSalvoAllowedTime = Mathf.Max(_globalNextSalvoAllowedTime, Time.time + 3.0f);

            Debug.Log($"[ScarecrowBoss] '{bossName}' KELAH / DEFEATED!");
            VFXManager.Play(VFXId.BossExplosion, transform.position + Vector3.up * 1.5f, Vector3.up, 1.45f);
            GameFeelManager.TriggerHitStop(0.075f, 0.04f);
            GameFeelManager.AddCameraTrauma(0.75f, transform.position, 60f, null);
            GameFeelManager.AddCameraFovPunch(4.5f, null);
            GameFeelManager.TriggerRumble(null, 0.8f, 0.9f, 0.30f);
            AudioManager.Instance?.DuckMusic(-5.5f, 0.4f, 0.65f);
            OnDefeated?.Invoke();

            // Efek tumbang ke belakang
            StartCoroutine(DeathTumbleRoutine());

            // Periksa jika seluruh boss sudah kalah
            CheckIfAllBossesDefeated();
        }

        private IEnumerator DeathTumbleRoutine()
        {
            Quaternion startRot = transform.rotation;
            Quaternion endRot = startRot * Quaternion.Euler(75f, 0f, 0f);
            float elapsed = 0f;

            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            while (elapsed < 1.2f)
            {
                elapsed += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(startRot, endRot, elapsed / 1.2f);
                yield return null;
            }
        }

        private void CheckIfAllBossesDefeated()
        {
            var allBosses = FindObjectsByType<ScarecrowBossController>();
            bool allDead = true;
            foreach (var b in allBosses)
            {
                if (!b.IsDead)
                {
                    allDead = false;
                    break;
                }
            }

            if (allDead)
            {
                Debug.Log("[ScarecrowBoss] SELURUH MINI-BOSS ORANG-ORANGAN SAWAH TELAH KALAH!");
                OnAllBossesDefeated?.Invoke();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            var boulder = collision.gameObject.GetComponent<Catapult.CatapultBoulder>();
            if (boulder != null && boulder.IsActiveProjectile)
            {
                TakeDamage(1);
                boulder.ExplodeOnImpact();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            var boulder = other.GetComponent<Catapult.CatapultBoulder>();
            if (boulder != null && boulder.IsActiveProjectile)
            {
                TakeDamage(1);
                boulder.ExplodeOnImpact();
            }
        }
    }
}
