using UnityEngine;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter2.Catapult
{
    public enum BoulderState
    {
        Loose,      // Di tanah / bebas diangkat telekinesis
        Loaded,     // Terpasang di mangkuk / ember pelontar Catapult
        Launched    // Sedang meluncur di udara sebagai proyektil aktif
    }

    /// <summary>
    /// Peluru batu untuk Catapult.
    /// - Dapat diangkat oleh Player 2 (Olly via Telekinesis).
    /// - Menampilkan UI prompt floating saat Olly mendekat (mengikuti Chapter 1).
    /// - Masuk ke soket mangkuk Catapult (CatapultBucketSocket) dengan sinkronisasi gerak 1:1.
    /// - Kebal dan tidak terpengaruh oleh ledakan maupun benturan rudal Scarecrow.
    /// - Dilontarkan menjadi proyektil mematikan terhadap Scarecrow Boss.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CatapultBoulder : MonoBehaviour
    {
        [Header("Status")]
        [SerializeField] private BoulderState state = BoulderState.Loose;
        [SerializeField] private float launchLifetime = 6f;

        [Header("Floating Prompt UI")]
        [Tooltip("Jarak Olly mendekat agar UI prompt angkat batu muncul.")]
        [SerializeField] private float promptDetectionRadius = 5.0f;
        [Tooltip("Offset ketinggian floating badge di atas batu.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.85f, 0f);

        [Header("Effects")]
        [SerializeField] private GameObject impactEffectPrefab;
        [SerializeField] private AudioClip impactSound;

        [Header("Blast & Damage (Area of Effect)")]
        [Tooltip("Radius area ledakan (AoE) saat batu menghantam tanah/musuh (disesuaikan dengan ukuran target marker).")]
        [SerializeField] private float blastRadius = 6.5f;
        [Tooltip("Damage yang diberikan ke musuh dalam area ledakan.")]
        [SerializeField] private int blastDamage = 1;

        [Header("Snapping")]
        [SerializeField] private float snapDuration = 0.2f;

        public BoulderState State => state;
        public bool IsActiveProjectile => state == BoulderState.Launched;
        public float BlastRadius => blastRadius;
        public bool IsHeldByTelekinesis
        {
            get
            {
                var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
                return tk != null && tk.IsHoldingObject && (tk.HeldRigidbody == _rb || tk.TargetedRigidbody == _rb);
            }
        }

        private Rigidbody _rb;
        private float _launchTimer;
        private GameObject _prompt3DObj;
        private TMPro.TextMeshPro _promptTmp;
        private bool _isOllyNearby = false;
        private bool _hasExploded = false;
        private readonly Collider[] _blastOverlapBuffer = new Collider[48];
        private readonly System.Collections.Generic.HashSet<ScarecrowBoss.ScarecrowBossController> _damagedBossesScratch = new System.Collections.Generic.HashSet<ScarecrowBoss.ScarecrowBossController>();
        private Camera[] _camBuffer;

        private void Awake()
        {
            useGUILayout = false;
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                // Jaga batu tetap kinematic saat Loose di tanah agar tidak terlempar/tergeser oleh rudal
                if (state == BoulderState.Loose)
                {
                    _rb.isKinematic = true;
                    _rb.useGravity = false;
                }
            }

            var interactUI = PolyAndOlly.UI.InteractableUI.EnsureAttached(gameObject, PolyAndOlly.Lobby.ActionPromptType.TelekinesisGrab, "Angkat Batu", promptDetectionRadius);
            if (interactUI != null)
            {
                interactUI.TargetPlayer = PolyAndOlly.UI.PromptTargetPlayer.OllyOnly;
            }

            SetupWorldPromptBadge();
        }

        private void Start()
        {
            IgnoreMissileCollisions();
        }

        private void SetupWorldPromptBadge()
        {
            Transform existing = transform.Find("Prompt_Pickup_Badge");
            if (existing != null)
            {
                _prompt3DObj = existing.gameObject;
                _promptTmp = _prompt3DObj.GetComponent<TMPro.TextMeshPro>();
                _prompt3DObj.SetActive(false);
                return;
            }

            _prompt3DObj = new GameObject("Prompt_Pickup_Badge");
            _prompt3DObj.transform.SetParent(transform, false);
            _prompt3DObj.transform.localPosition = promptOffset;

            _promptTmp = _prompt3DObj.AddComponent<TMPro.TextMeshPro>();
            var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                ?? Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null) _promptTmp.font = fontAsset;

            _promptTmp.text = "OLLY: [F] / [RB]\nANGKAT BATU";
            _promptTmp.fontSize = 3.6f;
            _promptTmp.fontStyle = TMPro.FontStyles.Bold;
            _promptTmp.alignment = TMPro.TextAlignmentOptions.Center;
            _promptTmp.color = new Color(0.3f, 0.95f, 1f); // Sky Cyan
            _promptTmp.rectTransform.sizeDelta = new Vector2(4.5f, 1.6f);

            _prompt3DObj.SetActive(false);
        }

        private void Update()
        {
            if (state == BoulderState.Launched)
            {
                _launchTimer += Time.deltaTime;
                if (_launchTimer >= launchLifetime)
                {
                    ExplodeOnImpact();
                }
                return;
            }

            UpdatePromptVisibility();
        }

        private void UpdatePromptVisibility()
        {
            var interactUI = GetComponent<PolyAndOlly.UI.InteractableUI>();
            if (interactUI != null)
            {
                bool shouldEnable = (state == BoulderState.Loose && !IsHeldByTelekinesis);
                if (interactUI.enabled != shouldEnable)
                {
                    interactUI.enabled = shouldEnable;
                }
                if (_prompt3DObj != null && _prompt3DObj.activeSelf) _prompt3DObj.SetActive(false);
                return;
            }

            if (state != BoulderState.Loose || IsHeldByTelekinesis)
            {
                _isOllyNearby = false;
                if (_prompt3DObj != null && _prompt3DObj.activeSelf) _prompt3DObj.SetActive(false);
                return;
            }

            var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
            if (tk == null || tk.IsHoldingObject)
            {
                _isOllyNearby = false;
                if (_prompt3DObj != null && _prompt3DObj.activeSelf) _prompt3DObj.SetActive(false);
                return;
            }

            float dist = Vector3.Distance(tk.transform.position, transform.position);
            _isOllyNearby = (dist <= promptDetectionRadius);

            if (_prompt3DObj != null)
            {
                if (_prompt3DObj.activeSelf != _isOllyNearby)
                {
                    _prompt3DObj.SetActive(_isOllyNearby);
                }

                if (_isOllyNearby)
                {
                    if (_promptTmp != null)
                    {
                        var olly = tk.GetComponent<BasePlayerController>();
                        string key = PolyAndOlly.Lobby.PlayerActionMapping.GetActionKeyName(PolyAndOlly.Lobby.ActionPromptType.TelekinesisGrab, olly);
                        if (string.IsNullOrEmpty(key)) key = "RB";
                        _promptTmp.text = $"OLLY: [{key}]\nANGKAT BATU";
                    }

                    Camera cam = GetActiveCameraForPrompt();
                    if (cam != null)
                    {
                        _prompt3DObj.transform.rotation = cam.transform.rotation;
                    }
                }
            }
        }

        /// <summary>
        /// Masukkan batu ke mangkuk ketapel dengan animasi snap halus dan keterikatan 1:1.
        /// </summary>
        public void LoadIntoCatapult(Transform socketTransform, System.Action onComplete = null)
        {
            state = BoulderState.Loaded;
            _isOllyNearby = false;
            if (_prompt3DObj != null) _prompt3DObj.SetActive(false);

            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
#if UNITY_6000_0_OR_NEWER
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
#else
                _rb.velocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
#endif
            }

            // Langsung kaitkan parent seketika ke socketTransform agar gerak lateral ketapel diikuti 1:1!
            if (socketTransform != null)
            {
                transform.SetParent(socketTransform, true);
            }

            StartCoroutine(SnapRoutine(socketTransform, onComplete));
        }

        private System.Collections.IEnumerator SnapRoutine(Transform socketTransform, System.Action onComplete)
        {
            Vector3 startLocalPos = transform.localPosition;
            Quaternion startLocalRot = transform.localRotation;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / snapDuration);
                // SmoothStep interpolation curve
                t = t * t * (3f - 2f * t);

                transform.localPosition = Vector3.Lerp(startLocalPos, Vector3.zero, t);
                transform.localRotation = Quaternion.Slerp(startLocalRot, Quaternion.identity, t);
                yield return null;
            }

            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            onComplete?.Invoke();
        }

        /// <summary>
        /// Lontarkan batu ke arah target.
        /// </summary>
        public void Launch(Vector3 velocity)
        {
            state = BoulderState.Launched;
            transform.SetParent(null);
            transform.localScale = Vector3.one * 1.15f; // Pastikan ukuran batu besar dan jelas terlihat

            // Geser sedikit ke atas dan ke depan agar proyektil tidak bertabrakan dengan bibir mangkuk
            transform.position += Vector3.up * 0.45f + velocity.normalized * 0.40f;

            _isOllyNearby = false;
            if (_prompt3DObj != null) _prompt3DObj.SetActive(false);

            _rb.isKinematic = false;
            _rb.useGravity = true; // Gravitasi AKTIF agar batu mengikuti kurva lintasan parabola dengan akurat!
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = velocity;
#else
            _rb.velocity = velocity;
#endif
            // Putaran lurus ke depan di sumbu pitch lokal (forward spin)
            _rb.angularVelocity = transform.right * 12f;
            _launchTimer = 0f;

            IgnoreMissileCollisions();
            IgnoreCatapultAndPlayerCollisions();
            AttachFlightVisualTrail();
        }

        /// <summary>
        /// Mengabaikan benturan fisik dengan seluruh bagian ketapel dan pemain agar peluru batu tidak tertahan atau terpental saat meluncur keluar.
        /// </summary>
        public void IgnoreCatapultAndPlayerCollisions()
        {
            var ownCols = GetComponentsInChildren<Collider>();
            if (ownCols == null || ownCols.Length == 0) return;

            // 1. Abaikan seluruh collider ketapel
            var catapults = Object.FindObjectsByType<CatapultController>(FindObjectsInactive.Exclude);
            foreach (var cat in catapults)
            {
                if (cat == null) continue;
                var catCols = cat.GetComponentsInChildren<Collider>();
                foreach (var oc in ownCols)
                {
                    foreach (var cc in catCols)
                    {
                        if (oc != null && cc != null) Physics.IgnoreCollision(oc, cc, true);
                    }
                }
            }

            // 2. Abaikan seluruh collider pemain (Poly & Olly)
            var players = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            foreach (var p in players)
            {
                if (p == null) continue;
                var pCols = p.GetComponentsInChildren<Collider>();
                foreach (var oc in ownCols)
                {
                    foreach (var pc in pCols)
                    {
                        if (oc != null && pc != null) Physics.IgnoreCollision(oc, pc, true);
                    }
                }
            }
        }

        /// <summary>
        /// Menambahkan efek visual ekor api/asap (TrailRenderer) dan glow cahaya pada peluru saat terbang di udara agar terlihat sangat jelas meluncur ke arah musuh.
        /// </summary>
        private void AttachFlightVisualTrail()
        {
            // 1. Trail Renderer (Ekor Api/Neon Tebal)
            var trail = gameObject.GetComponent<TrailRenderer>();
            if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();

            trail.time = 0.85f;
            trail.startWidth = 1.0f; // Tebal dan megah
            trail.endWidth = 0.15f;
            trail.textureMode = LineTextureMode.Stretch;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (shader != null)
            {
                trail.material = new Material(shader);
            }

            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(1f, 0.9f, 0.2f), 0f),      // Emas menyala
                    new GradientColorKey(new Color(1f, 0.35f, 0.05f), 0.5f),  // Oranye api
                    new GradientColorKey(new Color(0.8f, 0.1f, 0.05f), 1f)    // Merah bara
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.8f, 0.6f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            trail.colorGradient = grad;
            trail.enabled = true;

            // 2. Point Light peluru agar menerangi lintasan saat terbang
            var lightObj = new GameObject("BoulderFlightGlow");
            lightObj.transform.SetParent(transform, false);
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.7f, 0.2f);
            light.range = 8f;
            light.intensity = 4f;
        }

        /// <summary>
        /// Mengabaikan benturan fisik dengan semua rudal Scarecrow agar peluru batu tidak tertabrak atau meledak dini.
        /// </summary>
        public void IgnoreMissileCollisions()
        {
            var ownCol = GetComponent<Collider>();
            if (ownCol == null) return;

            var missiles = Object.FindObjectsByType<ScarecrowBoss.ScarecrowMissile>(FindObjectsInactive.Exclude);
            foreach (var m in missiles)
            {
                if (m == null) continue;
                var mCols = m.GetComponentsInChildren<Collider>();
                foreach (var mc in mCols)
                {
                    if (mc != null) Physics.IgnoreCollision(ownCol, mc, true);
                }
            }
        }

        /// <summary>
        /// Efek hancur dahsyat saat menghantam bos atau permukaan tanah.
        /// Memiliki Area of Effect (AoE) blast radius yang besar agar mempermudah melukai Scarecrow Boss.
        /// </summary>
        public void ExplodeOnImpact()
        {
            if (_hasExploded) return;
            _hasExploded = true;

            Vector3 impactPos = transform.position;

            // 1. Audio Ledakan Benturan
            if (impactSound != null)
            {
                AudioSource.PlayClipAtPoint(impactSound, impactPos, 1.2f);
            }

            // 2. Efek Visual Ledakan Mega (Jauh Lebih Besar & Spektakuler)
            if (impactEffectPrefab != null)
            {
                var vfx = Instantiate(impactEffectPrefab, impactPos, Quaternion.identity);
                vfx.transform.localScale *= 2.5f;
            }
            SpawnMegaExplosionVisual(impactPos);
            VFXManager.Play(VFXId.BossExplosion, impactPos, Vector3.up, 1.15f);
            GameFeelManager.TriggerHitStop(0.048f, 0.05f);
            GameFeelManager.AddCameraTrauma(0.55f, impactPos, 55f, null);
            GameFeelManager.TriggerRumble(null, 0.6f, 0.72f, 0.2f);

            // 3. Getaran Layar Kamera (Screen Shake)
            TriggerScreenShake(0.35f, 0.40f);

            // 4. Area of Effect (AoE) Damage ke Bos & Rudal di sekitar
            int hitCount = Physics.OverlapSphereNonAlloc(impactPos, blastRadius, _blastOverlapBuffer, ~0, QueryTriggerInteraction.Collide);
            _damagedBossesScratch.Clear();

            for (int i = 0; i < hitCount; i++)
            {
                var col = _blastOverlapBuffer[i];
                if (col == null) continue;

                // Cari ScarecrowBossController di objek collider atau induknya
                var boss = col.GetComponent<ScarecrowBoss.ScarecrowBossController>() ?? col.GetComponentInParent<ScarecrowBoss.ScarecrowBossController>();
                if (boss != null && !boss.IsDead && !_damagedBossesScratch.Contains(boss))
                {
                    _damagedBossesScratch.Add(boss);
                    boss.TakeDamage(blastDamage);
                    Debug.Log($"<color=orange>[CatapultBoulder]</color> Ledakan dahsyat mengenai Boss '{boss.gameObject.name}'! Jarak: {Vector3.Distance(impactPos, boss.transform.position):F1}m (Blast Radius: {blastRadius}m)");
                }

                // Hancurkan proyektil rudal Scarecrow yang berada di dalam area ledakan
                var missile = col.GetComponent<ScarecrowBoss.ScarecrowMissile>() ?? col.GetComponentInParent<ScarecrowBoss.ScarecrowMissile>();
                if (missile != null)
                {
                    Destroy(missile.gameObject);
                }
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// Menghasilkan efek ledakan prosedural berskala besar (Shockwave Ring, Fireball Dome, Debris Pecahan Batu, dan Flash Light).
        /// </summary>
        private void SpawnMegaExplosionVisual(Vector3 pos)
        {
            GameObject fxRoot = new GameObject("MegaBoulderExplosionFX");
            fxRoot.transform.position = pos;

            // 1. Kubah Bola Api Ledakan (Fireball Core)
            GameObject fireball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fireball.name = "FireballCore";
            fireball.transform.SetParent(fxRoot.transform, false);
            fireball.transform.localPosition = Vector3.up * 0.8f;
            fireball.transform.localScale = Vector3.one * (blastRadius * 1.15f);
            var colFire = fireball.GetComponent<Collider>();
            if (colFire != null) Destroy(colFire);
            var rendFire = fireball.GetComponent<Renderer>();
            if (rendFire != null)
            {
                var s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                if (s != null)
                {
                    var mat = new Material(s);
                    mat.color = new Color(1f, 0.45f, 0.05f, 0.85f); // Oranye api membara
                    rendFire.material = mat;
                }
            }

            // 2. Shockwave Ring (Cincin Gelombang Kejut di Tanah)
            GameObject shockwave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shockwave.name = "ShockwaveRing";
            shockwave.transform.SetParent(fxRoot.transform, false);
            shockwave.transform.localPosition = Vector3.up * 0.15f;
            shockwave.transform.localScale = new Vector3(blastRadius * 1.6f, 0.08f, blastRadius * 1.6f);
            var colWave = shockwave.GetComponent<Collider>();
            if (colWave != null) Destroy(colWave);
            var rendWave = shockwave.GetComponent<Renderer>();
            if (rendWave != null)
            {
                var s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                if (s != null)
                {
                    var mat = new Material(s);
                    mat.color = new Color(1f, 0.85f, 0.2f, 0.75f); // Emas terang
                    rendWave.material = mat;
                }
            }

            // 3. Kilatan Cahaya Dinamis (Flash Light)
            GameObject lightObj = new GameObject("ExplosionLight");
            lightObj.transform.SetParent(fxRoot.transform, false);
            lightObj.transform.localPosition = Vector3.up * 2f;
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.65f, 0.2f);
            light.range = blastRadius * 3.5f;
            light.intensity = 8f;

            // 4. Pecahan Batu Debris (Flying Shards)
            for (int i = 0; i < 8; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = $"RockShard_{i}";
                shard.transform.SetParent(fxRoot.transform, false);
                shard.transform.localPosition = Vector3.up * 0.5f;
                float shardSize = Random.Range(0.35f, 0.75f);
                shard.transform.localScale = Vector3.one * shardSize;
                var colS = shard.GetComponent<Collider>();
                if (colS != null) Destroy(colS);
                var rendS = shard.GetComponent<Renderer>();
                if (rendS != null)
                {
                    var s = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
                    if (s != null)
                    {
                        var mat = new Material(s);
                        mat.color = new Color(0.35f, 0.32f, 0.3f); // Batu abu-abu
                        rendS.material = mat;
                    }
                }
                var rbShard = shard.AddComponent<Rigidbody>();
                Vector3 randDir = (Random.insideUnitSphere + Vector3.up * 1.6f).normalized;
#if UNITY_6000_0_OR_NEWER
                rbShard.linearVelocity = randDir * Random.Range(10f, 22f);
#else
                rbShard.velocity = randDir * Random.Range(10f, 22f);
#endif
            }

            // 5. Asap & Debu Kolom Ledakan (Dust & Smoke Plume)
            GameObject dustPlume = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dustPlume.name = "DustPlume";
            dustPlume.transform.SetParent(fxRoot.transform, false);
            dustPlume.transform.localPosition = Vector3.up * 1.5f;
            dustPlume.transform.localScale = new Vector3(blastRadius * 1.0f, 3.0f, blastRadius * 1.0f);
            var colDust = dustPlume.GetComponent<Collider>();
            if (colDust != null) Destroy(colDust);
            var rendDust = dustPlume.GetComponent<Renderer>();
            if (rendDust != null)
            {
                var s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                if (s != null)
                {
                    var mat = new Material(s);
                    mat.color = new Color(0.48f, 0.42f, 0.36f, 0.65f); // Asap debu cokelat kelabu
                    rendDust.material = mat;
                }
            }

            // Animasi ekspansi dinamis efek ledakan (Fireball mengembang, Shockwave meluas, Cahaya memudar)
            var expander = fxRoot.AddComponent<ExplosionVisualExpander>();
            expander.Init(fireball.transform, shockwave.transform, dustPlume.transform, light, 0.55f);

            // Hancurkan efek visual setelah membesar
            Destroy(fxRoot, 0.55f);
        }

        /// <summary>
        /// Menggetarkan seluruh kamera aktif (Poly & Olly Split-Screen) saat terjadi ledakan hebat.
        /// </summary>
        private void TriggerScreenShake(float duration, float intensity)
        {
            int camCount = PolyAndOlly.Core.RuntimeEntityRegistry.GetActiveCameras(ref _camBuffer);
            for (int i = 0; i < camCount; i++)
            {
                Camera cam = _camBuffer[i];
                if (cam == null || !cam.isActiveAndEnabled) continue;
                var shaker = cam.GetComponent<SimpleCameraShaker>();
                if (shaker == null) shaker = cam.gameObject.AddComponent<SimpleCameraShaker>();
                shaker.Shake(duration, intensity);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            // Abaikan sepenuhnya rudal dan efek ledakan rudal
            if (collision.gameObject.GetComponent<ScarecrowBoss.ScarecrowMissile>() != null ||
                collision.gameObject.name.ToLower().Contains("missile") ||
                collision.gameObject.name.ToLower().Contains("explosion"))
            {
                var ownCol = GetComponent<Collider>();
                if (ownCol != null && collision.collider != null)
                {
                    Physics.IgnoreCollision(ownCol, collision.collider, true);
                }
                return;
            }

            // Abaikan seluruh bagian ketapel dan pemain agar batu tidak meledak di ketapel sendiri
            if (collision.gameObject.GetComponentInParent<CatapultController>() != null ||
                collision.gameObject.GetComponentInParent<BasePlayerController>() != null)
            {
                return;
            }

            if (state == BoulderState.Launched)
            {
                // Begitu meluncur melewati frame awal (0.08 detik), meledak saat menghantam objek apapun
                if (_launchTimer > 0.08f)
                {
                    ExplodeOnImpact();
                }
            }
        }

        #region Split-Screen Multi-Camera Aware Prompt Badge (Chapter 1 Style)

        private static GUIStyle _sharedPromptBoxStyle;
        private static GUIStyle _sharedPromptTextStyle;

        private void OnGUI()
        {
            if (GetComponent<PolyAndOlly.UI.InteractableUI>() != null) return;
            if (!_isOllyNearby || state != BoulderState.Loose || IsHeldByTelekinesis) return;

            Vector3 worldPos = transform.position + promptOffset;

            int camCount = PolyAndOlly.Core.RuntimeEntityRegistry.GetActiveCameras(ref _camBuffer);
            for (int i = 0; i < camCount; i++)
            {
                Camera cam = _camBuffer[i];
                if (cam == null || !cam.isActiveAndEnabled) continue;

                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                if (screenPos.z <= 0.1f) continue;

                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;

                InitStylesIfNeeded();

                float guiX = screenPos.x;
                float guiY = Screen.height - screenPos.y;

                float badgeWidth = 200f;
                float badgeHeight = 36f;
                Rect badgeRect = new Rect(guiX - badgeWidth * 0.5f, guiY - badgeHeight * 0.5f, badgeWidth, badgeHeight);

                GUI.Box(badgeRect, GUIContent.none, _sharedPromptBoxStyle);
                var tk = PolyAndOlly.Core.RuntimeEntityRegistry.GetTelekinesis();
                var olly = tk != null ? tk.GetComponent<BasePlayerController>() : null;
                string key = PolyAndOlly.Lobby.PlayerActionMapping.GetActionKeyName(PolyAndOlly.Lobby.ActionPromptType.TelekinesisGrab, olly);
                if (string.IsNullOrEmpty(key)) key = "RB";
                string text = $"🎮 OLLY: <b>[{key}]</b> ANGKAT BATU";
                GUI.Label(badgeRect, text, _sharedPromptTextStyle);
            }
        }

        private Camera GetActiveCameraForPrompt()
        {
            return PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayerCamera(true);
        }

        private static void InitStylesIfNeeded()
        {
            if (_sharedPromptBoxStyle == null)
            {
                _sharedPromptBoxStyle = new GUIStyle(GUI.skin.box);
                Texture2D bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.06f, 0.10f, 0.20f, 0.92f));
                bgTex.Apply();
                _sharedPromptBoxStyle.normal.background = bgTex;
            }

            if (_sharedPromptTextStyle == null)
            {
                _sharedPromptTextStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    richText = true
                };
                _sharedPromptTextStyle.normal.textColor = new Color(0.3f, 0.95f, 1f); // Sky Cyan
            }
        }

        #endregion
    }

    /// <summary>
    /// Pengatur getaran kamera (Screen Shake) independen untuk split-screen camera tanpa merusak follow target.
    /// </summary>
    public class SimpleCameraShaker : MonoBehaviour
    {
        private Vector3 _shakeOffset = Vector3.zero;
        private Coroutine _shakeCoroutine;

        public void Shake(float duration, float intensity)
        {
            if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(ShakeRoutine(duration, intensity));
        }

        private System.Collections.IEnumerator ShakeRoutine(float duration, float intensity)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float currentStrength = Mathf.Lerp(intensity, 0f, elapsed / duration);
                _shakeOffset = Random.insideUnitSphere * currentStrength;
                yield return null;
            }
            _shakeOffset = Vector3.zero;
            _shakeCoroutine = null;
        }

        private void LateUpdate()
        {
            if (_shakeOffset != Vector3.zero)
            {
                transform.position += _shakeOffset;
            }
        }
    }

    /// <summary>
    /// Mengontrol animasi ekspansi visual ledakan mega agar terasa spektakuler dan menghentak.
    /// </summary>
    public class ExplosionVisualExpander : MonoBehaviour
    {
        private Transform _fireball;
        private Transform _shockwave;
        private Transform _dustPlume;
        private Light _flashLight;
        private float _duration = 0.55f;
        private float _elapsed = 0f;
        private Vector3 _initialFireScale;
        private Vector3 _initialWaveScale;
        private Vector3 _initialDustScale;

        public void Init(Transform fb, Transform sw, Transform dp, Light fl, float dur)
        {
            _fireball = fb;
            _shockwave = sw;
            _dustPlume = dp;
            _flashLight = fl;
            _duration = dur;
            if (_fireball != null) _initialFireScale = _fireball.localScale;
            if (_shockwave != null) _initialWaveScale = _shockwave.localScale;
            if (_dustPlume != null) _initialDustScale = _dustPlume.localScale;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            if (_fireball != null) _fireball.localScale = Vector3.Lerp(_initialFireScale * 0.4f, _initialFireScale * 1.5f, t);
            if (_shockwave != null) _shockwave.localScale = new Vector3(Mathf.Lerp(_initialWaveScale.x * 0.2f, _initialWaveScale.x * 2.2f, t), _initialWaveScale.y, Mathf.Lerp(_initialWaveScale.z * 0.2f, _initialWaveScale.z * 2.2f, t));
            if (_dustPlume != null) _dustPlume.localScale = Vector3.Lerp(_initialDustScale * 0.5f, _initialDustScale * 1.4f, t);
            if (_flashLight != null) _flashLight.intensity = Mathf.Lerp(8f, 0f, t);
        }
    }
}
