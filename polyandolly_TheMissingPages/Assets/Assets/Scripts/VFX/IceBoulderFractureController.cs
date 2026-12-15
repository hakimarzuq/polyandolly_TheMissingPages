using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;

namespace PolyAndOlly.VFX
{
    /// <summary>
    /// 2-stage Tearaway ice fracture controller for Ch2_CrackedIceBoulder_Mesh:
    /// Stage 1: Brief high-impact crack flash & micro-shake on the intact boulder.
    /// Stage 2: Swaps to 18 pre-fractured 3D Voronoi shards with Rigidbody explosion + ice shatter VFX/SFX.
    /// </summary>
    public class IceBoulderFractureController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject intactVisual;
        [SerializeField] private GameObject fracturedRoot;

        [Header("Stage 1: Crack Anticipation")]
        [SerializeField] private float crackDuration = 0.085f;
        [SerializeField] private float crackJitterAmplitude = 0.09f;

        [Header("Stage 2: 3D Fracture Physics")]
        [SerializeField] private float radialImpulse = 8.5f;
        [SerializeField] private float directionalPush = 7.5f;
        [SerializeField] private float upwardImpulse = 3.8f;
        [SerializeField] private float torqueImpulse = 9.0f;
        [SerializeField] private float shardLifetime = 2.4f;
        [SerializeField] private float shrinkDuration = 0.55f;

        private struct ShardState
        {
            public Transform transform;
            public Rigidbody rb;
            public Collider collider;
            public Vector3 localPos;
            public Quaternion localRot;
            public Vector3 localScale;
        }

        private readonly List<ShardState> _shards = new List<ShardState>(24);
        private Vector3 _intactLocalPos;
        private Renderer[] _intactRenderers;
        private MaterialPropertyBlock _flashBlock;
        private Coroutine _activeRoutine;
        private bool _initialized = false;

        public GameObject IntactVisual => intactVisual;
        public GameObject FracturedRoot => fracturedRoot;
        public int ShardCount => _shards.Count;

        public void Configure(GameObject intact, GameObject fractured)
        {
            intactVisual = intact;
            fracturedRoot = fractured;
            _initialized = false;
            EnsureInitialized();
        }

        public void SetCrackTiming(float duration, float jitterAmplitude)
        {
            crackDuration = Mathf.Max(0.01f, duration);
            crackJitterAmplitude = Mathf.Max(0f, jitterAmplitude);
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            if (intactVisual == null)
            {
                Transform t = transform.Find("CrackedBoulderVisual");
                if (t != null) intactVisual = t.gameObject;
            }
            if (fracturedRoot == null)
            {
                Transform t = transform.Find("FracturedBoulderShards");
                if (t != null) fracturedRoot = t.gameObject;
            }

            if (intactVisual != null)
            {
                _intactLocalPos = intactVisual.transform.localPosition;
                _intactRenderers = intactVisual.GetComponentsInChildren<Renderer>(true);
            }

            _flashBlock = new MaterialPropertyBlock();
            _shards.Clear();

            if (fracturedRoot != null)
            {
                foreach (var mf in fracturedRoot.GetComponentsInChildren<MeshFilter>(true))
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
                    rb.mass = 1.6f;
                    rb.linearDamping = 0.2f;
                    rb.angularDamping = 0.15f;

                    _shards.Add(new ShardState
                    {
                        transform = mf.transform,
                        rb = rb,
                        collider = col,
                        localPos = mf.transform.localPosition,
                        localRot = mf.transform.localRotation,
                        localScale = mf.transform.localScale
                    });
                }

                fracturedRoot.SetActive(false);
            }
        }

        public void TriggerFracture(Vector3 impactOrigin)
        {
            EnsureInitialized();
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);

            if (!Application.isPlaying)
            {
                if (intactVisual != null) intactVisual.SetActive(false);
                if (fracturedRoot != null) fracturedRoot.SetActive(true);
                return;
            }

            _activeRoutine = StartCoroutine(FractureSequenceRoutine(impactOrigin));
        }

        public void ResetFracture()
        {
            EnsureInitialized();
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            if (intactVisual != null)
            {
                intactVisual.transform.localPosition = _intactLocalPos;
                ClearCrackFlash();
                intactVisual.SetActive(true);
            }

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
                if (s.collider != null) s.collider.enabled = true;
                if (s.transform != null)
                {
                    s.transform.localPosition = s.localPos;
                    s.transform.localRotation = s.localRot;
                    s.transform.localScale = s.localScale;
                }
            }

            if (fracturedRoot != null) fracturedRoot.SetActive(false);
        }

        private IEnumerator FractureSequenceRoutine(Vector3 impactOrigin)
        {
            Vector3 centerPos = transform.position;
            Vector3 pushDir = centerPos - impactOrigin;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = transform.forward;
            pushDir.Normalize();

            // Stage 1: Crack anticipation (glowing fissures + rapid jitter + hit-stop + ice crack sound)
            var audioLib = AudioManager.Library;
            var crackEvt = audioLib != null ? (audioLib.ch2IceBoulderCrack ?? audioLib.ch1BreakOrigami) : null;
            crackEvt?.PlayAt(centerPos, 0.90f, 1.0f);
            VFXManager.Play(VFXId.SlamHangFlash, centerPos + Vector3.up * 0.25f, Vector3.up, 1.35f, new Color(0.55f, 0.95f, 1.0f, 1f));
            GameFeelManager.TriggerHitStop(0.055f, 0.06f);
            GameFeelManager.AddCameraTrauma(0.52f, centerPos, 28f, PlayerType.Poly);
            GameFeelManager.AddCameraFovPunch(3.2f, PlayerType.Poly);
            GameFeelManager.TriggerRumble(PlayerType.Poly, 0.72f, 0.85f, 0.22f);

            float elapsed = 0f;
            while (elapsed < crackDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, crackDuration));
                if (intactVisual != null)
                {
                    Vector3 jitter = Random.insideUnitSphere * (crackJitterAmplitude * (0.5f + t));
                    intactVisual.transform.localPosition = _intactLocalPos + jitter;
                    ApplyCrackFlash(Mathf.Lerp(1.2f, 2.2f, t));
                }
                yield return null;
            }

            // Stage 2: Shatter into 3D Voronoi shards + icy burst VFX & SFX
            if (intactVisual != null)
            {
                intactVisual.transform.localPosition = _intactLocalPos;
                ClearCrackFlash();
                intactVisual.SetActive(false);
            }

            var shatterEvt = audioLib != null ? (audioLib.ch2IceBoulderShatter ?? audioLib.ch1BreakOrigami) : null;
            shatterEvt?.PlayAt(centerPos, 1.0f, 1.0f);
            audioLib?.vfxSlamSubImpact?.PlayAt(centerPos, 0.85f, 1.05f);
            VFXManager.Play(VFXId.GlassShatter, centerPos, Vector3.up, 1.85f, new Color(0.55f, 0.94f, 1.0f, 1f));
            VFXManager.Play(VFXId.LandHeavy, centerPos - Vector3.up * 0.6f, Vector3.up, 1.25f, new Color(0.86f, 0.97f, 1.0f, 1f));

            LaunchShards(centerPos, impactOrigin, pushDir);

            float solidWait = Mathf.Max(0.1f, shardLifetime - shrinkDuration);
            yield return new WaitForSeconds(solidWait);

            float shrinkTime = 0f;
            while (shrinkTime < shrinkDuration)
            {
                shrinkTime += Time.deltaTime;
                float sFactor = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(shrinkTime / shrinkDuration));
                for (int i = 0; i < _shards.Count; i++)
                {
                    if (_shards[i].transform != null)
                    {
                        _shards[i].transform.localScale = _shards[i].localScale * sFactor;
                    }
                }
                yield return null;
            }

            for (int i = 0; i < _shards.Count; i++)
            {
                if (_shards[i].rb != null) _shards[i].rb.isKinematic = true;
            }
            if (fracturedRoot != null) fracturedRoot.SetActive(false);
            _activeRoutine = null;
        }

        private void LaunchShards(Vector3 centerPos, Vector3 impactOrigin, Vector3 pushDir)
        {
            if (fracturedRoot == null || _shards.Count == 0) return;

            fracturedRoot.SetActive(true);
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);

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
                    for (int p = 0; p < players.Length; p++)
                    {
                        var pCol = players[p].GetComponent<Collider>();
                        if (pCol != null) Physics.IgnoreCollision(s.collider, pCol, true);
                    }
                }

                Vector3 outDir = (s.transform.position - centerPos);
                if (outDir.sqrMagnitude < 0.001f) outDir = Random.onUnitSphere;
                outDir.Normalize();

                Vector3 impulse =
                    outDir * Random.Range(radialImpulse * 0.7f, radialImpulse * 1.25f) +
                    pushDir * Random.Range(directionalPush * 0.75f, directionalPush * 1.25f) +
                    Vector3.up * Random.Range(upwardImpulse * 0.6f, upwardImpulse * 1.35f);

                s.rb.AddForce(impulse, ForceMode.VelocityChange);
                s.rb.AddTorque(Random.insideUnitSphere * torqueImpulse, ForceMode.VelocityChange);
            }
        }

        private void ApplyCrackFlash(float brightness)
        {
            if (_intactRenderers == null || _flashBlock == null) return;
            Color flashCol = new Color(0.55f * brightness, 0.92f * brightness, 1.0f * brightness, 1f);
            for (int i = 0; i < _intactRenderers.Length; i++)
            {
                if (_intactRenderers[i] == null) continue;
                _intactRenderers[i].GetPropertyBlock(_flashBlock);
                _flashBlock.SetColor("_BaseColor", flashCol);
                _flashBlock.SetColor("_EmissionColor", flashCol);
                _intactRenderers[i].SetPropertyBlock(_flashBlock);
            }
        }

        private void ClearCrackFlash()
        {
            if (_intactRenderers == null) return;
            for (int i = 0; i < _intactRenderers.Length; i++)
            {
                if (_intactRenderers[i] != null)
                {
                    _intactRenderers[i].SetPropertyBlock(null);
                }
            }
        }
    }
}
