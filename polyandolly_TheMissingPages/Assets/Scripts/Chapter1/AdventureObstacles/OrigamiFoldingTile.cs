using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Ubin jembatan kertas origami / salju yang terbuka melipat saat didekati pemain.
    /// Jika pemain diam/berdiri di atasnya melebihi Stand Collapse Delay (dapat diatur di Inspector),
    /// ubin akan bergetar retak lalu pecah hancur (3D Voronoi shards) dan pulih kembali setelah Reform Delay.
    /// </summary>
    public class OrigamiFoldingTile : MonoBehaviour
    {
        [Header("Tile References")]
        [SerializeField] private Transform foldPivot;
        [SerializeField] private Collider tileCollider;
        [SerializeField] private GameObject intactTileVisual;
        [SerializeField] private GameObject fracturedShardsRoot;

        [Header("Stand Timer & Fracture Settings")]
        [SerializeField] private float unfoldTriggerDistance = 12f;
        [Tooltip("Lama pemain berdiri di atas ubin sebelum retak dan hancur (detik).")]
        [SerializeField] private float standCollapseDelay = 2.5f;
        [Tooltip("Persentase waktu sebelum hancur ketika ubin mulai bergetar dan retak peringatan.")]
        [Range(0.2f, 0.9f)]
        [SerializeField] private float warningStartRatio = 0.50f;
        [Tooltip("Waktu tunggu sebelum ubin muncul kembali setelah hancur (detik; <= 0 berarti tidak muncul lagi).")]
        [SerializeField] private float reformDelay = 2.8f;
        [SerializeField] private bool enableFractureShatter = true;

        private struct ShardState
        {
            public Transform transform;
            public Rigidbody rb;
            public Collider collider;
            public Vector3 localPos;
            public Quaternion localRot;
            public Vector3 localScale;
        }

        private readonly List<ShardState> _shards = new List<ShardState>(16);
        private bool _isUnfolded = false;
        private bool _isCollapsed = false;
        private float _stepTimer = 0f;
        private bool _hasCollisionStay = false;
        private bool _playedWarningCrack = false;
        private Vector3 _intactOriginLocalPos;
        private bool _shardsInitialized = false;

        public float StandCollapseDelay
        {
            get => standCollapseDelay;
            set => standCollapseDelay = Mathf.Max(0.2f, value);
        }

        public void Configure(Transform pivot, Collider col, GameObject intactVisual = null, GameObject fracturedRoot = null)
        {
            foldPivot = pivot;
            tileCollider = col;
            if (intactVisual != null) intactTileVisual = intactVisual;
            else if (col != null) intactTileVisual = col.gameObject;
            if (fracturedRoot != null) fracturedShardsRoot = fracturedRoot;

            if (foldPivot != null) foldPivot.localRotation = Quaternion.Euler(-82f, 0f, 0f);
            if (tileCollider != null) tileCollider.enabled = false;
            _shardsInitialized = false;
            EnsureShardsInitialized();
        }

        private void Awake()
        {
            if (intactTileVisual == null && tileCollider != null)
                intactTileVisual = tileCollider.gameObject;
            if (intactTileVisual != null)
                _intactOriginLocalPos = intactTileVisual.transform.localPosition;
            EnsureShardsInitialized();
        }

        private void EnsureShardsInitialized()
        {
            if (_shardsInitialized) return;
            _shardsInitialized = true;
            _shards.Clear();

            if (intactTileVisual != null)
                _intactOriginLocalPos = intactTileVisual.transform.localPosition;

            if (fracturedShardsRoot == null && foldPivot != null)
            {
                var found = foldPivot.Find("OrigamiSnowTile_Fractured");
                if (found != null) fracturedShardsRoot = found.gameObject;
            }

            if (fracturedShardsRoot != null)
            {
                foreach (var mf in fracturedShardsRoot.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var col = mf.GetComponent<Collider>();
                    if (col == null)
                    {
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        mc.convex = true;
                        col = mc;
                    }
                    var rb = mf.GetComponent<Rigidbody>();
                    if (rb == null) rb = mf.gameObject.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    rb.useGravity = true;
                    rb.mass = 1.2f;
                    rb.linearDamping = 0.2f;
                    rb.angularDamping = 0.15f;

                    _shards.Add(new ShardState
                    {
                        transform = mf.transform,
                        rb = rb,
                        collider = col,
                        localPos = mf.transform.localPosition,
                        localRot = mf.transform.localRotation,
                        localScale = mf.transform.localScale,
                    });
                }
                fracturedShardsRoot.SetActive(false);
            }
        }

        private bool CheckPlayerStandingOnTile()
        {
            if (_hasCollisionStay) return true;
            if (tileCollider == null || !tileCollider.enabled) return false;

            Bounds b = tileCollider.bounds;
            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null) continue;
                Vector3 pos = p.transform.position;
                if (pos.x >= b.min.x - 0.25f && pos.x <= b.max.x + 0.25f &&
                    pos.z >= b.min.z - 0.25f && pos.z <= b.max.z + 0.25f &&
                    pos.y >= b.min.y - 0.25f && pos.y <= b.max.y + 0.85f)
                {
                    return true;
                }
            }
            return false;
        }

        private void Update()
        {
            if (foldPivot == null) return;

            if (!_isUnfolded && !_isCollapsed)
            {
                var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
                float distSqr = unfoldTriggerDistance * unfoldTriggerDistance;
                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i] != null && (players[i].transform.position - transform.position).sqrMagnitude <= distSqr)
                    {
                        _isUnfolded = true;
                        if (tileCollider != null) tileCollider.enabled = true;
                        break;
                    }
                }
            }

            if (_isUnfolded && !_isCollapsed)
            {
                bool stepping = CheckPlayerStandingOnTile();
                if (stepping)
                {
                    _stepTimer += Time.deltaTime;
                    float delay = Mathf.Max(0.2f, standCollapseDelay);
                    float warnStart = delay * Mathf.Clamp(warningStartRatio, 0.2f, 0.9f);

                    if (_stepTimer >= warnStart && intactTileVisual != null)
                    {
                        if (!_playedWarningCrack)
                        {
                            _playedWarningCrack = true;
                            var lib = AudioManager.Library;
                            (lib?.ch2IceBoulderCrack ?? lib?.ch1BreakOrigami)?.PlayAt(transform.position, 0.72f, 1.15f);
                        }
                        float shakeRatio = Mathf.Clamp01((_stepTimer - warnStart) / Mathf.Max(0.05f, delay - warnStart));
                        float amp = Mathf.Lerp(0.025f, 0.095f, shakeRatio);
                        intactTileVisual.transform.localPosition = _intactOriginLocalPos + new Vector3(
                            Random.Range(-amp, amp),
                            Random.Range(-amp * 0.4f, amp * 0.4f),
                            Random.Range(-amp, amp));
                    }

                    if (_stepTimer >= delay)
                    {
                        StartCoroutine(CollapseAndReformRoutine());
                    }
                }
                else
                {
                    _stepTimer = Mathf.Max(0f, _stepTimer - Time.deltaTime * 0.8f);
                    if (_stepTimer <= 0.01f) _playedWarningCrack = false;
                    if (intactTileVisual != null)
                        intactTileVisual.transform.localPosition = _intactOriginLocalPos;
                }
            }

            if (!_isCollapsed || !enableFractureShatter || _shards.Count == 0)
            {
                Quaternion target = (_isUnfolded && !_isCollapsed)
                    ? Quaternion.identity
                    : Quaternion.Euler(-82f, 0f, 0f);
                foldPivot.localRotation = Quaternion.Slerp(foldPivot.localRotation, target, Time.deltaTime * 8f);
            }

            _hasCollisionStay = false;
        }

        private IEnumerator CollapseAndReformRoutine()
        {
            EnsureShardsInitialized();
            _isCollapsed = true;
            if (tileCollider != null) tileCollider.enabled = false;

            if (enableFractureShatter && _shards.Count > 0 && fracturedShardsRoot != null)
            {
                if (intactTileVisual != null)
                {
                    intactTileVisual.transform.localPosition = _intactOriginLocalPos;
                    intactTileVisual.SetActive(false);
                }

                var lib = AudioManager.Library;
                (lib?.ch2IceBoulderShatter ?? lib?.ch1BreakOrigami)?.PlayAt(transform.position, 0.85f, 1.05f);
                VFXManager.Play(VFXId.GlassShatter, transform.position, Vector3.up, 1.25f, new Color(0.85f, 0.94f, 1.0f, 1f));

                fracturedShardsRoot.SetActive(true);
                var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
                Vector3 center = transform.position;

                for (int i = 0; i < _shards.Count; i++)
                {
                    var s = _shards[i];
                    if (s.transform == null || s.rb == null) continue;
                    s.transform.localPosition = s.localPos;
                    s.transform.localRotation = s.localRot;
                    s.transform.localScale = s.localScale;
                    s.rb.isKinematic = false;
                    s.rb.linearVelocity = Vector3.zero;
                    s.rb.angularVelocity = Vector3.zero;
                    if (s.collider != null)
                    {
                        s.collider.enabled = true;
                        for (int p = 0; p < players.Count; p++)
                        {
                            var pCol = players[p] != null ? players[p].GetComponent<Collider>() : null;
                            if (pCol != null) Physics.IgnoreCollision(s.collider, pCol, true);
                        }
                    }

                    Vector3 outDir = (s.transform.position - center);
                    outDir.y = 0f;
                    if (outDir.sqrMagnitude < 0.001f) outDir = Random.insideUnitSphere;
                    outDir.Normalize();
                    Vector3 impulse = outDir * Random.Range(2.4f, 4.8f) + Vector3.down * Random.Range(1.2f, 3.2f);
                    s.rb.AddForce(impulse, ForceMode.VelocityChange);
                    s.rb.AddTorque(Random.insideUnitSphere * 7.5f, ForceMode.VelocityChange);
                }

                if (reformDelay <= 0f)
                {
                    yield return new WaitForSeconds(1.8f);
                    fracturedShardsRoot.SetActive(false);
                    yield break;
                }

                float fallTime = Mathf.Min(1.6f, reformDelay * 0.7f);
                yield return new WaitForSeconds(fallTime);

                float shrinkTime = 0.35f;
                float elapsed = 0f;
                while (elapsed < shrinkTime)
                {
                    elapsed += Time.deltaTime;
                    float k = 1f - Mathf.Clamp01(elapsed / shrinkTime);
                    for (int i = 0; i < _shards.Count; i++)
                        if (_shards[i].transform != null)
                            _shards[i].transform.localScale = _shards[i].localScale * k;
                    yield return null;
                }

                ResetShardsHidden();
                float waitRemaining = Mathf.Max(0.1f, reformDelay - fallTime - shrinkTime);
                yield return new WaitForSeconds(waitRemaining);
            }
            else
            {
                if (reformDelay <= 0f) yield break;
                yield return new WaitForSeconds(reformDelay);
            }

            _isCollapsed = false;
            _stepTimer = 0f;
            _hasCollisionStay = false;
            _playedWarningCrack = false;
            if (intactTileVisual != null)
            {
                intactTileVisual.transform.localPosition = _intactOriginLocalPos;
                intactTileVisual.SetActive(true);
            }
            if (tileCollider != null) tileCollider.enabled = true;
        }

        private void ResetShardsHidden()
        {
            for (int i = 0; i < _shards.Count; i++)
            {
                var s = _shards[i];
                if (s.rb != null)
                {
                    if (!s.rb.isKinematic)
                    {
                        s.rb.linearVelocity = Vector3.zero;
                        s.rb.angularVelocity = Vector3.zero;
                    }
                    s.rb.isKinematic = true;
                }
                if (s.transform != null)
                {
                    s.transform.localPosition = s.localPos;
                    s.transform.localRotation = s.localRot;
                    s.transform.localScale = s.localScale;
                }
            }
            if (fracturedShardsRoot != null) fracturedShardsRoot.SetActive(false);
        }

        private void OnCollisionStay(Collision collision)
        {
            if (collision.collider.GetComponentInParent<BasePlayerController>() != null)
            {
                _hasCollisionStay = true;
            }
        }
    }
}
