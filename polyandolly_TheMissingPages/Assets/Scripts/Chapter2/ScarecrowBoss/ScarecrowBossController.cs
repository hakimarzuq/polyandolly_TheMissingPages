using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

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
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private int currentHealth = 3;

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

        private void OnEnable()
        {
            ActiveBossCount++;
        }

        private void OnDisable()
        {
            ActiveBossCount = Mathf.Max(0, ActiveBossCount - 1);
        }

        private void Awake()
        {
            currentHealth = maxHealth;
            _nextAttackTime = Time.time + Random.Range(2f, 4f);

            if (bodyRenderers == null || bodyRenderers.Length == 0)
            {
                bodyRenderers = GetComponentsInChildren<Renderer>();
            }

            foreach (var r in bodyRenderers)
            {
                if (r != null && r.material.HasProperty("_Color"))
                {
                    _originalColors[r] = r.material.color;
                }
            }
        }

        private void Update()
        {
            if (IsDead) return;

            PatrolMove();

            if (Time.time >= _nextAttackTime && !_isFiring)
            {
                if (ArePlayersInBossArena())
                {
                    StartCoroutine(FireMissileSalvoRoutine());
                }
                else
                {
                    // Tunda tembakan sampai pemain tiba di area boss ground
                    _nextAttackTime = Time.time + 1.5f;
                }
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

            for (int i = 0; i < missilesPerSalvo; i++)
            {
                if (IsDead) break;

                FireSingleMissile(i);
                yield return new WaitForSeconds(intervalBetweenMissiles);
            }

            _isFiring = false;
            _nextAttackTime = Time.time + attackCooldown;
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
                // Fallback proyektil silinder jika prefab belum disetel
                missileObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                missileObj.name = "Missile_Salvo_" + index;
                missileObj.transform.localScale = new Vector3(0.4f, 0.9f, 0.4f);
                var rend = missileObj.GetComponent<Renderer>();
                if (rend != null) rend.material.color = new Color(0.9f, 0.2f, 0.1f);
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
            var players = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in players)
            {
                if (p != null && p.activeInHierarchy && p.transform.position.z >= 135f)
                {
                    return true;
                }
            }
            return false;
        }

        private Vector3 GetTargetPosition()
        {
            // Cari player yang berada di dalam arena boss ground (Z >= 135)
            var players = GameObject.FindGameObjectsWithTag("Player");
            List<GameObject> arenaPlayers = new List<GameObject>();
            foreach (var p in players)
            {
                if (p != null && p.activeInHierarchy && p.transform.position.z >= 135f)
                {
                    arenaPlayers.Add(p);
                }
            }

            if (arenaPlayers.Count > 0)
            {
                var chosenPlayer = arenaPlayers[Random.Range(0, arenaPlayers.Count)];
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

            StartCoroutine(FlashRoutine());

            Debug.Log($"[ScarecrowBoss] '{bossName}' terkena damage! Sisa HP: {currentHealth}/{maxHealth}");

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private IEnumerator FlashRoutine()
        {
            foreach (var kvp in _originalColors)
            {
                if (kvp.Key != null && kvp.Key.material.HasProperty("_Color"))
                {
                    kvp.Key.material.color = hitFlashColor;
                }
            }

            yield return new WaitForSeconds(0.2f);

            foreach (var kvp in _originalColors)
            {
                if (kvp.Key != null && kvp.Key.material.HasProperty("_Color"))
                {
                    kvp.Key.material.color = kvp.Value;
                }
            }
        }

        private void Die()
        {
            Debug.Log($"[ScarecrowBoss] '{bossName}' KELAH / DEFEATED!");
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
