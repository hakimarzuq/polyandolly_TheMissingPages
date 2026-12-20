using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PolyAndOlly.Core;
using PolyAndOlly.Player;

namespace PolyAndOlly.VFX
{
    internal sealed class PooledVFXInstance : MonoBehaviour
    {
        public VFXId id;
        public bool isLoopAttachment;
        public float recycleAtUnscaledTime;
        public ParticleSystem[] particleSystems;
        public Vector3 baseScale = Vector3.one;
    }

    /// <summary>
    /// Zero-GC pooled papercraft VFX manager loaded from Resources/VFX/VFXLibrary.
    /// Automatically bootstraps PlayerVFXController + JuiceSquashStretch onto Poly & Olly in any scene.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        public const string ResourcesLibraryPath = "VFX/VFXLibrary";
        private const int MaxPoolPerId = 24;

        private static VFXManager _instance;
        public static VFXManager Instance
        {
            get
            {
                if (_instance == null) EnsureBootstrapped();
                return _instance;
            }
        }

        public static VFXLibrarySO Library => Application.isPlaying
            ? (Instance != null ? Instance._library : null)
            : Resources.Load<VFXLibrarySO>(ResourcesLibraryPath);

        [SerializeField] private VFXLibrarySO _library;

        private readonly Dictionary<VFXId, Queue<PooledVFXInstance>> _pools = new Dictionary<VFXId, Queue<PooledVFXInstance>>();
        private readonly List<PooledVFXInstance> _activeTimed = new List<PooledVFXInstance>(64);
        private Transform _poolRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterFirstSceneLoad()
        {
            EnsureBootstrapped();
            if (_instance != null)
            {
                _instance.OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            }
        }

        public static void EnsureBootstrapped()
        {
            if (!Application.isPlaying || _instance != null) return;
            var existing = FindAnyObjectByType<VFXManager>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                existing.InitializeIfNeeded();
                return;
            }

            var go = new GameObject("PolyAndOlly_VFXManager");
            _instance = go.AddComponent<VFXManager>();
            DontDestroyOnLoad(go);
            _instance.InitializeIfNeeded();
        }

        private bool _initialized = false;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            if (_library == null)
            {
                _library = Resources.Load<VFXLibrarySO>(ResourcesLibraryPath);
            }

            var rootGo = new GameObject("VFX_PoolRoot");
            rootGo.transform.SetParent(transform, false);
            _poolRoot = rootGo.transform;

            GameFeelManager.EnsureBootstrapped();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Release lingering loop/timed items that belonged to a destroyed scene parent
            for (int i = _activeTimed.Count - 1; i >= 0; i--)
            {
                var inst = _activeTimed[i];
                if (inst == null)
                {
                    _activeTimed.RemoveAt(i);
                }
            }
            EnsurePlayerVFXAttached();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = _activeTimed.Count - 1; i >= 0; i--)
            {
                PooledVFXInstance inst = _activeTimed[i];
                if (inst == null)
                {
                    _activeTimed.RemoveAt(i);
                    continue;
                }

                if (inst.isLoopAttachment) continue;

                if (now >= inst.recycleAtUnscaledTime)
                {
                    _activeTimed.RemoveAt(i);
                    ReturnToPool(inst);
                }
            }
        }

        // ------------------------------------------------------------------
        // Static Gameplay API
        // ------------------------------------------------------------------

        public static GameObject Play(VFXId id, Vector3 position, Vector3? normal = null, float scale = 1f, Color? tint = null)
        {
            if (Instance == null) return null;
            return Instance.PlayInternal(id, position, normal, scale, tint);
        }

        public static GameObject AttachLoop(VFXId id, Transform parent, Vector3 localOffset = default, float scale = 1f, Color? tint = null)
        {
            if (Instance == null || parent == null) return null;
            return Instance.AttachLoopInternal(id, parent, localOffset, scale, tint);
        }

        public static void StopAndRelease(GameObject instanceGo)
        {
            if (_instance == null || instanceGo == null) return;
            var pooled = instanceGo.GetComponent<PooledVFXInstance>();
            if (pooled != null)
            {
                _instance.ReleasePooledInstance(pooled);
            }
            else
            {
                instanceGo.SetActive(false);
            }
        }

        /// <summary>
        /// Replaces plain primitive debris with vibrant Tearaway origami shards + crumpled paper chunks.
        /// </summary>
        public static void PlayOrigamiDebris(Vector3 pos, Color baseColor, float scale = 1f, Vector3? blastOrigin = null)
        {
            Vector3 normal = blastOrigin.HasValue
                ? (pos - blastOrigin.Value).sqrMagnitude > 0.001f ? (pos - blastOrigin.Value).normalized : Vector3.up
                : Vector3.up;
            Play(VFXId.OrigamiShatter, pos, normal, scale, baseColor);
        }

        public static void PlaySnowStepPuff(Vector3 pos, float scale = 1f)
            => Play(VFXId.SkidPuff, pos, Vector3.up, scale, new Color(0.76f, 0.94f, 1.0f));

        public static void PlaySnowImpactBurst(Vector3 pos, float scale = 1f)
            => Play(VFXId.SlamImpact, pos, Vector3.up, scale, new Color(0.93f, 0.96f, 1.0f));

        // ------------------------------------------------------------------
        // Internal Pooling
        // ------------------------------------------------------------------

        private GameObject PlayInternal(VFXId id, Vector3 position, Vector3? normal, float scale, Color? tint)
        {
            PooledVFXInstance inst = AcquireInstance(id);
            if (inst == null) return null;

            inst.isLoopAttachment = false;
            inst.transform.SetParent(_poolRoot, false);
            inst.transform.position = position;
            inst.transform.rotation = ResolveRotation(normal);
            inst.transform.localScale = inst.baseScale * Mathf.Max(0.15f, scale);

            ApplyTintAndFlashPolicy(inst, tint);
            inst.gameObject.SetActive(true);

            float maxLife = 1.6f;
            if (inst.particleSystems != null)
            {
                for (int i = 0; i < inst.particleSystems.Length; i++)
                {
                    var ps = inst.particleSystems[i];
                    if (ps == null) continue;
                    ps.Clear(true);
                    ps.Play(true);
                    var main = ps.main;
                    float est = main.duration + main.startLifetime.constantMax + 0.25f;
                    if (est > maxLife) maxLife = est;
                }
            }

            inst.recycleAtUnscaledTime = Time.unscaledTime + Mathf.Min(maxLife, 6.0f);
            if (!_activeTimed.Contains(inst)) _activeTimed.Add(inst);
            return inst.gameObject;
        }

        private GameObject AttachLoopInternal(VFXId id, Transform parent, Vector3 localOffset, float scale, Color? tint)
        {
            PooledVFXInstance inst = AcquireInstance(id);
            if (inst == null) return null;

            inst.isLoopAttachment = true;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localOffset;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = inst.baseScale * Mathf.Max(0.15f, scale);

            ApplyTintAndFlashPolicy(inst, tint);
            inst.gameObject.SetActive(true);

            if (inst.particleSystems != null)
            {
                for (int i = 0; i < inst.particleSystems.Length; i++)
                {
                    var ps = inst.particleSystems[i];
                    if (ps == null) continue;
                    ps.Clear(true);
                    ps.Play(true);
                }
            }

            return inst.gameObject;
        }

        private void ReleasePooledInstance(PooledVFXInstance inst)
        {
            if (inst == null) return;
            _activeTimed.Remove(inst);
            ReturnToPool(inst);
        }

        private PooledVFXInstance AcquireInstance(VFXId id)
        {
            if (_library == null)
            {
                _library = Resources.Load<VFXLibrarySO>(ResourcesLibraryPath);
                if (_library == null) return null;
            }

            if (!_pools.TryGetValue(id, out Queue<PooledVFXInstance> q))
            {
                q = new Queue<PooledVFXInstance>(8);
                _pools[id] = q;
            }

            while (q.Count > 0)
            {
                var candidate = q.Dequeue();
                if (candidate != null) return candidate;
            }

            GameObject prefab = _library.GetPrefab(id);
            if (prefab == null) return null;

            // Enforce safe per-id cap by recycling oldest timed active instance of same id
            int activeCount = 0;
            PooledVFXInstance oldest = null;
            for (int i = 0; i < _activeTimed.Count; i++)
            {
                var act = _activeTimed[i];
                if (act != null && act.id == id && !act.isLoopAttachment)
                {
                    activeCount++;
                    if (oldest == null || act.recycleAtUnscaledTime < oldest.recycleAtUnscaledTime)
                    {
                        oldest = act;
                    }
                }
            }
            if (activeCount >= MaxPoolPerId && oldest != null)
            {
                _activeTimed.Remove(oldest);
                return oldest;
            }

            GameObject created = Instantiate(prefab, _poolRoot);
            created.name = $"{prefab.name}_Pooled";
            var comp = created.GetComponent<PooledVFXInstance>();
            if (comp == null) comp = created.AddComponent<PooledVFXInstance>();
            comp.id = id;
            comp.baseScale = prefab.transform.localScale.sqrMagnitude > 0.0001f ? prefab.transform.localScale : Vector3.one;
            comp.particleSystems = created.GetComponentsInChildren<ParticleSystem>(true);
            created.SetActive(false);
            return comp;
        }

        private void ReturnToPool(PooledVFXInstance inst)
        {
            if (inst == null) return;
            inst.isLoopAttachment = false;
            if (inst.particleSystems != null)
            {
                for (int i = 0; i < inst.particleSystems.Length; i++)
                {
                    if (inst.particleSystems[i] != null)
                        inst.particleSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
            inst.transform.SetParent(_poolRoot, false);
            inst.transform.localScale = inst.baseScale;
            inst.gameObject.SetActive(false);

            if (!_pools.TryGetValue(inst.id, out Queue<PooledVFXInstance> q))
            {
                q = new Queue<PooledVFXInstance>(8);
                _pools[inst.id] = q;
            }
            q.Enqueue(inst);
        }

        private static Quaternion ResolveRotation(Vector3? normal)
        {
            if (!normal.HasValue || normal.Value.sqrMagnitude < 0.0001f)
            {
                return Quaternion.identity;
            }
            Vector3 up = normal.Value.normalized;
            Vector3 fwd = Mathf.Abs(Vector3.Dot(up, Vector3.forward)) > 0.95f ? Vector3.right : Vector3.forward;
            return Quaternion.LookRotation(Vector3.Cross(fwd, up).normalized, up);
        }

        private static void ApplyTintAndFlashPolicy(PooledVFXInstance inst, Color? tint)
        {
            if (inst.particleSystems == null) return;
            bool reduceFlash = SettingsService.ReduceFlashing;
            for (int i = 0; i < inst.particleSystems.Length; i++)
            {
                var ps = inst.particleSystems[i];
                if (ps == null) continue;
                var main = ps.main;
                if (tint.HasValue)
                {
                    Color c = tint.Value;
                    if (reduceFlash) c.a *= 0.6f;
                    main.startColor = new ParticleSystem.MinMaxGradient(c);
                }
                else if (reduceFlash && main.startColor.mode == ParticleSystemGradientMode.Color)
                {
                    Color c = main.startColor.color;
                    c.a = Mathf.Min(c.a, 0.72f);
                    main.startColor = c;
                }
            }
        }

        public static void EnsurePlayerVFXAttached()
        {
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null) continue;
                if (p.GetComponent<JuiceSquashStretch>() == null)
                {
                    p.gameObject.AddComponent<JuiceSquashStretch>();
                }
                if (p.GetComponent<PlayerVFXController>() == null)
                {
                    p.gameObject.AddComponent<PlayerVFXController>();
                }
            }
        }
    }
}
