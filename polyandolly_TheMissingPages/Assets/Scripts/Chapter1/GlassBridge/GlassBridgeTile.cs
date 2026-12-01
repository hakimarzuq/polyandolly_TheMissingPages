using System.Collections;
using UnityEngine;
using Chapter1.Common;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter1.GlassBridge
{
    /// <summary>
    /// Ubin Kaca Jembatan Squid Game.
    /// Memiliki status Benar (Tempered Glass / Aman) atau Salah (Fragile Glass / Pecah saat diinjak).
    /// Mendukung mode tampilan model 3D FBX (untuk jumper) dan mode tulisan petunjuk langsung di ubin (untuk partner).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class GlassBridgeTile : MonoBehaviour
    {
        [Header("Tile Identification")]
        [SerializeField] private int bridgeId = 0; // 0 = Bridge A (Poly), 1 = Bridge B (Olly)
        [SerializeField] private int stepIndex = 0; // 0..31
        [SerializeField] private int laneIndex = 0; // 0 = Kiri, 1 = Tengah, 2 = Kanan
        [SerializeField] private Geometry2DShapeType shapeType = Geometry2DShapeType.Square;
        [SerializeField] private bool isCorrect = false;
        [SerializeField] private bool isAnswerHintRow = false; // True jika ubin berada di baris jawaban/petunjuk partner

        [Header("Hint Tile Stand Limit")]
        [SerializeField] private bool isHintTile = false; // True khusus ubin jawaban tengah yang memuat teks
        [SerializeField] private float maxHintStandDuration = 2.0f; // Waktu maksimal berdiri sebelum hancur (Fase 1: 2s, Fase 2: 2s, Fase 3: 3s, Fase 4: 4s)
        private float _currentStandTimer = 0f;
        private bool _isPlayerStanding = false;
        private float _lastContactTime = 0f;
        private BasePlayerController _lastContactPlayer = null;
        private Color _cachedHintColor = Color.white;

        [Header("Components")]
        [SerializeField] private ShapeTileVisual shapeVisual;
        [SerializeField] private TMPro.TMP_Text hintTileText;
        [SerializeField] private Renderer glassRenderer;
        [SerializeField] private BoxCollider tileCollider;
        [SerializeField] private GlassBridgeManager bridgeManager;

        [Header("Shatter Animation")]
        [SerializeField] private GameObject shatterPiecesRoot;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Material initialMaterial;

        private bool isShattered = false;
        private bool isSafeLanded = false;
        private Vector3 initialLocalPos;
        private Quaternion initialLocalRot;

        public int BridgeId => bridgeId;
        public int StepIndex => stepIndex;
        public int LaneIndex => laneIndex;
        public Geometry2DShapeType ShapeType => shapeType;
        public bool IsCorrect => isCorrect;
        public bool IsAnswerHintRow => isAnswerHintRow;
        public bool IsHintTile => isHintTile;
        public float MaxHintStandDuration => maxHintStandDuration;
        public float CurrentStandTimer => _currentStandTimer;
        public bool IsShattered => isShattered;
        public bool IsSafeLanded => isSafeLanded;
        public TMPro.TMP_Text HintTileText => hintTileText;

        public void SetIdentity(int bridge, int step, int lane)
        {
            bridgeId = bridge;
            stepIndex = step;
            laneIndex = lane;
        }

        private void Awake()
        {
            if (tileCollider == null) tileCollider = GetComponent<BoxCollider>();
            if (shapeVisual == null) shapeVisual = GetComponentInChildren<ShapeTileVisual>();
            if (hintTileText == null) hintTileText = GetComponentInChildren<TMPro.TMP_Text>(true);
            if (glassRenderer == null) glassRenderer = GetComponentInChildren<Renderer>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (initialMaterial == null && glassRenderer != null) initialMaterial = glassRenderer.sharedMaterial;
            if (bridgeManager == null) bridgeManager = Object.FindAnyObjectByType<GlassBridgeManager>();

            initialLocalPos = transform.localPosition;
            initialLocalRot = transform.localRotation;
            if (!isHintTile || !_isPlayerStanding) enabled = false;
        }

        public void SetInitialMaterial(Material mat)
        {
            initialMaterial = mat;
            if (glassRenderer != null) glassRenderer.sharedMaterial = mat;
        }

        public void SetupTile(int bridge, int step, int lane, Geometry2DShapeType shape, bool correct, GlassBridgeManager manager)
        {
            bridgeId = bridge;
            stepIndex = step;
            laneIndex = lane;
            shapeType = shape;
            isCorrect = correct;
            isAnswerHintRow = false;
            isHintTile = false;
            _currentStandTimer = 0f;
            _isPlayerStanding = false;
            _lastContactPlayer = null;
            bridgeManager = manager;
            isShattered = false;
            isSafeLanded = false;

            if (tileCollider == null) tileCollider = GetComponent<BoxCollider>();
            if (glassRenderer == null) glassRenderer = GetComponentInChildren<Renderer>();
            if (hintTileText == null) hintTileText = GetComponentInChildren<TMPro.TMP_Text>(true);

            // Aktifkan kembali semua collider pada ubin
            foreach (var col in GetComponents<Collider>())
            {
                col.enabled = true;
            }

            if (glassRenderer != null)
            {
                if (initialMaterial == null) initialMaterial = glassRenderer.sharedMaterial;
                glassRenderer.enabled = true;
                if (initialMaterial != null) glassRenderer.sharedMaterial = initialMaterial;
                foreach (var r in glassRenderer.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = true;
                }
            }

            if (shapeVisual == null) shapeVisual = GetComponentInChildren<ShapeTileVisual>();
            if (shapeVisual != null)
            {
                shapeVisual.enabled = true;
                shapeVisual.ResetVisual();
                Color sideColor = (bridgeId == 0) ? new Color(0.2f, 0.85f, 1.0f) : new Color(1.0f, 0.45f, 0.2f);
                GameObject prefab = manager != null ? manager.GetShapePrefab(shape) : null;
                shapeVisual.SetShapeModel(shapeType, prefab, sideColor);
            }

            if (shatterPiecesRoot != null) shatterPiecesRoot.SetActive(false);
            enabled = false;
        }

        /// <summary>
        /// Konfigurasi ubin sebagai jalur pelompat (menampilkan model 3D bangun datar dari FBX).
        /// </summary>
        public void SetupAsShapeTile(int bridge, int step, int lane, Geometry2DShapeType shape, bool correct, GameObject shapePrefab, GlassBridgeManager manager)
        {
            SetupTile(bridge, step, lane, shape, correct, manager);
            isAnswerHintRow = false;

            if (shapeVisual == null) shapeVisual = GetComponentInChildren<ShapeTileVisual>();
            if (shapeVisual != null)
            {
                shapeVisual.enabled = true;
                Color sideColor = (bridgeId == 0) ? new Color(0.2f, 0.85f, 1.0f) : new Color(1.0f, 0.45f, 0.2f);
                shapeVisual.SetShapeModel(shapeType, shapePrefab, sideColor);
            }

            if (hintTileText == null) hintTileText = GetComponentInChildren<TMPro.TMP_Text>(true);
            if (hintTileText != null)
            {
                hintTileText.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Konfigurasi ubin sebagai lantai petunjuk bagi pasangan (menampilkan teks nama bentuk di atas ubin).
        /// Hancur jika pemain berdiri diam di atasnya melebihi batas waktu (Fase 1: 2s, Fase 2: 2s, Fase 3: 3s, Fase 4: 4s).
        /// </summary>
        // INI REVISI DARI DOSEN, JANGAN DIUBAH!
        // Ukuran RectTransform (1.50 x 2.20) dan batas auto-sizing font HintText (1.40 - 4.30) menjaga tulisan besar namun tetap di dalam ubin 2.50x2.50m,
        // dan warna dikonversi ke Linear agar cocok persis dengan warna 3D Shape (karena TMP 3D MeshRenderer tidak memakai Canvas gamma decode).
        public void SetupAsHintTile(int bridge, int step, int lane, string hintText, Color hintColor, float maxStandDuration, GlassBridgeManager manager)
        {
            SetupTile(bridge, step, lane, Geometry2DShapeType.Square, true, manager);
            isAnswerHintRow = true;
            isHintTile = true;
            maxHintStandDuration = maxStandDuration;
            _currentStandTimer = 0f;
            _isPlayerStanding = false;
            _lastContactPlayer = null;
            Color resolvedColor = (QualitySettings.activeColorSpace == ColorSpace.Linear) ? hintColor.linear : hintColor;
            _cachedHintColor = resolvedColor;

            if (shapeVisual == null) shapeVisual = GetComponentInChildren<ShapeTileVisual>();
            if (shapeVisual != null)
            {
                shapeVisual.HideVisual();
                shapeVisual.enabled = false;
            }

            if (hintTileText == null) hintTileText = GetComponentInChildren<TMPro.TMP_Text>(true);
            if (hintTileText != null)
            {
                hintTileText.gameObject.SetActive(true);
                hintTileText.text = hintText.ToUpper();
                hintTileText.color = resolvedColor;
                hintTileText.transform.localScale = Vector3.one;

                RectTransform rt = hintTileText.rectTransform;
                if (rt != null) rt.sizeDelta = new Vector2(1.50f, 2.20f);

                if (hintTileText is TMPro.TextMeshPro tmp3d)
                {
                    tmp3d.enableAutoSizing = true;
                    tmp3d.fontSizeMin = 1.40f;
                    tmp3d.fontSizeMax = 4.30f;
                    tmp3d.alignment = TMPro.TextAlignmentOptions.Center;
                    tmp3d.textWrappingMode = TMPro.TextWrappingModes.Normal;
                    tmp3d.overflowMode = TMPro.TextOverflowModes.Truncate;
                    tmp3d.margin = new Vector4(0.06f, 0.06f, 0.06f, 0.06f);
                }
            }
        }

        public void SetupAsHintTile(int bridge, int step, int lane, string hintText, Color hintColor, GlassBridgeManager manager)
        {
            SetupAsHintTile(bridge, step, lane, hintText, hintColor, 2.0f, manager);
        }

        /// <summary>
        /// Konfigurasi ubin sebagai ubin kaca pendamping di sebelah ubin petunjuk tengah (bagian jawaban partner).
        /// Tidak menampilkan model 3D maupun teks petunjuk, dan aman dipijak (tidak bisa hancur, isCorrect = true).
        /// </summary>
        public void SetupAsClearTile(int bridge, int step, int lane, GlassBridgeManager manager)
        {
            SetupTile(bridge, step, lane, Geometry2DShapeType.Square, true, manager);
            isAnswerHintRow = true;

            if (shapeVisual == null) shapeVisual = GetComponentInChildren<ShapeTileVisual>();
            if (shapeVisual != null)
            {
                shapeVisual.HideVisual();
                shapeVisual.enabled = false;
            }

            if (hintTileText == null) hintTileText = GetComponentInChildren<TMPro.TMP_Text>(true);
            if (hintTileText != null)
            {
                hintTileText.gameObject.SetActive(false);
                hintTileText.text = "";
            }
        }

        private void Update()
        {
            if (isShattered || !isHintTile || !_isPlayerStanding)
            {
                enabled = false;
                return;
            }

            // Safety timeout: jika tidak ada kontak fisika lebih dari 0.3s, pemain sudah melompat pergi
            if (Time.time - _lastContactTime > 0.3f)
            {
                _isPlayerStanding = false;
                _currentStandTimer = 0f;
                _lastContactPlayer = null;
                if (hintTileText != null)
                {
                    hintTileText.color = _cachedHintColor;
                    hintTileText.transform.localScale = Vector3.one;
                }
                enabled = false;
                return;
            }

            _currentStandTimer += Time.deltaTime;

            // INI REVISI DARI DOSEN, JANGAN DIUBAH!
            // Pertahankan warna asli bentuk & skala stabil (tanpa denyut skala / kedip merah agar hint tidak bergetar).
            if (hintTileText != null)
            {
                hintTileText.transform.localScale = Vector3.one;
            }

            // Jika pemain berdiri diam di ubin jawaban melebihi batas waktu fase
            if (_currentStandTimer >= maxHintStandDuration)
            {
                if (bridgeManager == null) bridgeManager = Object.FindAnyObjectByType<GlassBridgeManager>();
                if (bridgeManager != null)
                {
                    bridgeManager.OnHintTileTimerExpired(this, _lastContactPlayer);
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
#if UNITY_EDITOR
            Debug.Log($"<color=cyan>[TileContact]</color> OnCollisionEnter on {name} from {collision.gameObject.name}");
#endif
            HandlePlayerContact(collision.collider);
        }

        private void OnCollisionStay(Collision collision)
        {
            HandlePlayerContact(collision.collider);
        }

        private void OnCollisionExit(Collision collision)
        {
            CheckPlayerExit(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
#if UNITY_EDITOR
            Debug.Log($"<color=cyan>[TileContact]</color> OnTriggerEnter on {name} from {other.gameObject.name}");
#endif
            HandlePlayerContact(other);
        }

        private void OnTriggerStay(Collider other)
        {
            HandlePlayerContact(other);
        }

        private void OnTriggerExit(Collider other)
        {
            CheckPlayerExit(other);
        }

        private void CheckPlayerExit(Collider col)
        {
            BasePlayerController player = col.GetComponent<BasePlayerController>() ?? col.GetComponentInParent<BasePlayerController>();
            if (player != null && player == _lastContactPlayer)
            {
                _isPlayerStanding = false;
                _currentStandTimer = 0f;
                _lastContactPlayer = null;
                if (hintTileText != null)
                {
                    hintTileText.color = _cachedHintColor;
                    hintTileText.transform.localScale = Vector3.one;
                }
                enabled = false;
            }
        }

        private void HandlePlayerContact(Collider col)
        {
            if (isShattered) return;

            BasePlayerController player = col.GetComponent<BasePlayerController>() ?? col.GetComponentInParent<BasePlayerController>();
            if (player == null)
            {
                return;
            }

            // Abaikan jika pemain berada jauh di bawah ubin (misal jatuh di jurang)
            if (player.transform.position.y < transform.position.y - 0.20f)
            {
                return;
            }

            _lastContactTime = Time.time;
            _isPlayerStanding = true;
            _lastContactPlayer = player;
            if (isHintTile && !enabled) enabled = true;

            if (bridgeManager == null) bridgeManager = Object.FindAnyObjectByType<GlassBridgeManager>();

            if (bridgeManager != null)
            {
                bridgeManager.OnPlayerStepTile(this, player);
            }
        }

        /// <summary>
        /// Dipanggil saat pemain melompat ke ubin yang benar.
        /// </summary>
        public void ConfirmSafe()
        {
            if (isSafeLanded) return;
            isSafeLanded = true;
            if (shapeVisual != null)
            {
                shapeVisual.SetSafeSuccessVisual();
            }

            // Pelat kaca ubin menyala cerah ber-emisi (tile nya aja yang berwarna cerah)
            if (glassRenderer == null) glassRenderer = GetComponentInChildren<Renderer>();
            if (glassRenderer != null)
            {
                Color glowColor = initialMaterial != null ? initialMaterial.color : new Color(0.1f, 1.0f, 0.35f, 0.95f);
                glowColor.a = 0.92f;
                glassRenderer.material.color = glowColor;
                if (glassRenderer.material.HasProperty("_BaseColor"))
                    glassRenderer.material.SetColor("_BaseColor", glowColor);
                if (glassRenderer.material.HasProperty("_EmissionColor"))
                {
                    glassRenderer.material.EnableKeyword("_EMISSION");
                    glassRenderer.material.SetColor("_EmissionColor", glowColor * 1.5f);
                }
            }

            // Putar nada sukses dan VFX sekali saat ubin benar diinjak pertama kali
            if (Application.isPlaying)
            {
                PlayChimeSound();
                VFXManager.Play(VFXId.CoinCollect, transform.position + Vector3.up * 0.18f, Vector3.up, 0.85f, new Color(0.35f, 1.0f, 0.65f, 1f));
            }
        }

        /// <summary>
        /// Dipanggil saat pemain melompat ke ubin yang salah atau timer ubin jawaban habis.
        /// </summary>
        public void ShatterAndDrop(bool forceAllowHintShatter = false)
        {
            if (isShattered) return;
            if (isAnswerHintRow && !forceAllowHintShatter) return; // Ubin di bagian jawaban tidak bisa hancur KECUALI dipaksa oleh timer
            isShattered = true;
            _isPlayerStanding = false;
            _currentStandTimer = 0f;
            enabled = false;

            // Matikan semua collider pada ubin seketika agar pemain jatuh bebas
            foreach (var col in GetComponents<Collider>())
            {
                col.enabled = false;
            }

            if (glassRenderer == null) glassRenderer = GetComponentInChildren<Renderer>();
            if (glassRenderer != null)
            {
                glassRenderer.enabled = false;
                foreach (var r in glassRenderer.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = false;
                }
            }
            if (shapeVisual != null) shapeVisual.SetShatteredVisual();
            if (hintTileText != null) hintTileText.gameObject.SetActive(false);

            PlayShatterSound();
            if (Application.isPlaying)
            {
                VFXManager.Play(VFXId.GlassShatter, transform.position + Vector3.up * 0.1f, Vector3.up, 1.15f);
                GameFeelManager.AddCameraTrauma(0.32f, transform.position, 24f, null);
                GameFeelManager.TriggerRumble(null, 0.42f, 0.60f, 0.14f);
                StartCoroutine(ShatterRoutine());
            }
        }

        private IEnumerator ShatterRoutine()
        {
            if (shatterPiecesRoot == null)
            {
                shatterPiecesRoot = CreateProceduralShatterPieces();
            }

            if (shatterPiecesRoot != null)
            {
                shatterPiecesRoot.SetActive(true);
                var rbs = shatterPiecesRoot.GetComponentsInChildren<Rigidbody>();
                foreach (var rb in rbs)
                {
                    rb.isKinematic = false;
                    rb.useGravity = true;
                    rb.linearVelocity = new Vector3(Random.Range(-2f, 2f), Random.Range(-1f, -4f), Random.Range(-2f, 2f));
                    rb.angularVelocity = Random.insideUnitSphere * 15f;
                }
            }

            yield return new WaitForSeconds(2.5f);
            if (shatterPiecesRoot != null)
            {
                shatterPiecesRoot.SetActive(false);
            }
        }

        private GameObject CreateProceduralShatterPieces()
        {
            GameObject root = new GameObject("ShatterPieces");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.zero;

            Material glassMat = glassRenderer != null ? glassRenderer.sharedMaterial : null;

            // Buat 6 keping kaca kecil yang bisa jatuh dengan fisika
            for (int i = 0; i < 6; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = $"GlassShard_{i}";
                shard.transform.SetParent(root.transform, false);
                shard.transform.localPosition = new Vector3((i % 3 - 1) * 0.5f, 0f, (i / 3 - 0.5f) * 0.6f);
                shard.transform.localScale = new Vector3(0.45f, 0.05f, 0.5f);

                if (glassMat != null) shard.GetComponent<Renderer>().sharedMaterial = glassMat;

                Rigidbody rb = shard.AddComponent<Rigidbody>();
                rb.mass = 0.5f;
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            return root;
        }

        private void PlayChimeSound()
        {
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.ch1GlassChime != null && lib.ch1GlassChime.CanPlayNow())
            {
                lib.ch1GlassChime.PlayAt(transform.position, 0.85f);
                return;
            }
            AudioClip clip = GenerateChimeClip();
            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip, 0.85f);
            }
            else if (Application.isPlaying)
            {
                AudioSource.PlayClipAtPoint(clip, transform.position, 0.85f);
            }
        }

        private void PlayShatterSound()
        {
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.ch1GlassShatter != null && lib.ch1GlassShatter.CanPlayNow())
            {
                lib.ch1GlassShatter.PlayAt(transform.position, 1.0f);
                return;
            }
            AudioClip clip = GenerateShatterClip();
            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip, 1.0f);
            }
            else if (Application.isPlaying)
            {
                AudioSource.PlayClipAtPoint(clip, transform.position, 1.0f);
            }
        }

        private static AudioClip _cachedChimeClip;
        private static AudioClip _cachedShatterClip;

        private static AudioClip GenerateChimeClip()
        {
            if (_cachedChimeClip != null) return _cachedChimeClip;
            int sampleRate = 44100;
            float duration = 0.45f;
            int numSamples = (int)(sampleRate * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-7f * t);
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.4f) * env;
            }

            _cachedChimeClip = AudioClip.Create("GlassChime", numSamples, 1, sampleRate, false);
            _cachedChimeClip.SetData(samples, 0);
            return _cachedChimeClip;
        }

        private static AudioClip GenerateShatterClip()
        {
            if (_cachedShatterClip != null) return _cachedShatterClip;
            int sampleRate = 44100;
            float duration = 0.6f;
            int numSamples = (int)(sampleRate * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-8f * t);
                float noise = (Random.value * 2f - 1f) * 0.7f;
                float highRing = Mathf.Sin(2f * Mathf.PI * 2600f * t) * 0.3f;
                samples[i] = (noise + highRing) * env;
            }

            _cachedShatterClip = AudioClip.Create("GlassShatter", numSamples, 1, sampleRate, false);
            _cachedShatterClip.SetData(samples, 0);
            return _cachedShatterClip;
        }
    }
}
