using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Menjalankan transisi magic (~2,0 detik) saat seluruh balok NetBuild terkumpul:
    /// A. Charge (0.00 -> 0.70s): Balok primitif menyala emas-toska, bergetar/melayang singkat + partikel pusaran + SFX Charge.
    /// B. Climax Burst & Zero-Fall Swap (0.70 -> 0.95s): Collider aset real aktif LEBIH DULU -> ledakan cahaya & partikel -> balok primitif lenyap.
    /// C. Materialize Wipe (0.75 -> 1.85s): Shader vertikal _RevealProgress 0->1 + bounce settle halus + SFX Reveal.
    /// </summary>
    [DisallowMultipleComponent]
    public class NetBuildMagicTransform : MonoBehaviour
    {
        [Header("Target Real Monument")]
        [SerializeField] private GameObject realMonumentRoot;
        [SerializeField] private List<Collider> monumentColliders = new List<Collider>();
        [SerializeField] private List<Renderer> mainRenderers = new List<Renderer>();
        [SerializeField] private List<Renderer> windBannerRenderers = new List<Renderer>();

        [Header("Magic FX References")]
        [SerializeField] private Material materializeShaderTemplate;
        [SerializeField] private Material dustParticleMaterial;
        [SerializeField] private AudioClip chargeClip;
        [SerializeField] private AudioClip revealClip;
        [SerializeField] private AudioSource audioSource;

        [Header("Effect Geometry & Timing")]
        [SerializeField] private Vector3 effectCenterLocal = Vector3.zero;
        [SerializeField] private float effectRadius = 6.0f;
        [SerializeField] private float effectHeight = 8.0f;
        [SerializeField] private float chargeDuration = 0.70f;
        [SerializeField] private float revealDuration = 1.15f;
        [SerializeField] private float revealMilestoneTime = 1.55f;

        [Header("Colors (Golden Sun + Luminous Aqua Sparkle)")]
        [SerializeField] private Color goldColor = new Color(1.00f, 0.90f, 0.48f, 1.0f);
        [SerializeField] private Color cyanColor = new Color(0.55f, 0.96f, 1.00f, 1.0f);

        private bool _hasTransformed = false;
        private bool _isTransforming = false;
        private Coroutine _activeRoutine;

        private readonly Dictionary<Renderer, Material[]> _originalMaterials = new Dictionary<Renderer, Material[]>();
        private static readonly int PropRevealProgress = Shader.PropertyToID("_RevealProgress");
        private static readonly int PropRevealMinY = Shader.PropertyToID("_RevealMinY");
        private static readonly int PropRevealMaxY = Shader.PropertyToID("_RevealMaxY");
        private static readonly int PropChargeGlow = Shader.PropertyToID("_ChargeGlow");
        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        public bool HasTransformed => _hasTransformed;
        public bool IsTransforming => _isTransforming;
        public GameObject RealMonumentRoot => realMonumentRoot;

        public void Configure(
            GameObject monumentRoot,
            List<Collider> cols,
            List<Renderer> solidRends,
            List<Renderer> bannerRends,
            Material matTemplate,
            Material particleMat,
            AudioClip charge,
            AudioClip reveal,
            AudioSource src,
            Vector3 centerLocal,
            float radius,
            float height,
            float milestoneTime = 1.55f)
        {
            realMonumentRoot = monumentRoot;
            monumentColliders = cols ?? new List<Collider>();
            mainRenderers = solidRends ?? new List<Renderer>();
            windBannerRenderers = bannerRends ?? new List<Renderer>();
            materializeShaderTemplate = matTemplate;
            dustParticleMaterial = particleMat;
            chargeClip = charge;
            revealClip = reveal;
            audioSource = src;
            effectCenterLocal = centerLocal;
            effectRadius = radius;
            effectHeight = height;
            revealMilestoneTime = milestoneTime;
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            CacheOriginalMaterials();
            if (!_hasTransformed && realMonumentRoot != null)
            {
                realMonumentRoot.SetActive(false);
            }
        }

        private void CacheOriginalMaterials()
        {
            _originalMaterials.Clear();
            foreach (var r in mainRenderers)
                if (r != null) _originalMaterials[r] = r.sharedMaterials;
            foreach (var r in windBannerRenderers)
                if (r != null) _originalMaterials[r] = r.sharedMaterials;
        }

        public void TriggerTransform(StructureBuilder builder, Action onRevealMilestone = null)
        {
            if (_hasTransformed || _isTransforming) return;
            if (realMonumentRoot == null)
            {
                onRevealMilestone?.Invoke();
                return;
            }
            if (_originalMaterials.Count == 0) CacheOriginalMaterials();
            _activeRoutine = StartCoroutine(TransformRoutine(builder, onRevealMilestone));
        }

        public void ApplyCompletedImmediate(StructureBuilder builder, Action onRevealMilestone = null)
        {
            if (_activeRoutine != null) { StopCoroutine(_activeRoutine); _activeRoutine = null; }
            _isTransforming = false;
            _hasTransformed = true;

            if (realMonumentRoot != null)
            {
                realMonumentRoot.SetActive(true);
                realMonumentRoot.transform.localScale = Vector3.one;
                foreach (var c in monumentColliders)
                    if (c != null) c.enabled = true;
                RestoreOriginalMaterials();
            }

            if (builder != null)
            {
                foreach (var slot in builder.Slots)
                {
                    if (slot.placedObject != null) slot.placedObject.SetActive(false);
                    if (slot.ghostHologram != null) slot.ghostHologram.SetActive(false);
                }
            }
            onRevealMilestone?.Invoke();
        }

        private IEnumerator TransformRoutine(StructureBuilder builder, Action onRevealMilestone)
        {
            _isTransforming = true;
            bool milestoneFired = false;

            Vector3 fxCenter = transform.TransformPoint(effectCenterLocal);
            if (realMonumentRoot != null)
            {
                fxCenter = GetMonumentCenterWorld(fxCenter);
            }

            // Collect raw placed block visuals & initial states
            var rawBlocks = new List<Transform>();
            var rawStartPos = new List<Vector3>();
            var rawStartScale = new List<Vector3>();
            var rawRends = new List<Renderer>();
            var rawCols = new List<Collider>();
            if (builder != null)
            {
                foreach (var slot in builder.Slots)
                {
                    if (slot.placedObject == null) continue;
                    rawBlocks.Add(slot.placedObject.transform);
                    rawStartPos.Add(slot.placedObject.transform.position);
                    rawStartScale.Add(slot.placedObject.transform.localScale);
                    rawRends.AddRange(slot.placedObject.GetComponentsInChildren<Renderer>(true));
                    rawCols.AddRange(slot.placedObject.GetComponentsInChildren<Collider>(true));
                }
            }

            // Create temporary magic flash light & particle FX
            var fxRoot = new GameObject("Temp_MagicTransformFX");
            fxRoot.transform.position = fxCenter;
            var flashGo = new GameObject("MagicFlashLight");
            flashGo.transform.SetParent(fxRoot.transform, false);
            flashGo.transform.localPosition = Vector3.up * (effectHeight * 0.35f);
            var flashLight = flashGo.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = goldColor;
            flashLight.range = Mathf.Max(22f, effectRadius * 3.8f);
            flashLight.intensity = 0f;

            var swirlPs = SpawnMagicSwirlParticles(fxRoot.transform, effectRadius, effectHeight);

            // Play rising magic charge chime
            if (audioSource != null && chargeClip != null)
                audioSource.PlayOneShot(chargeClip, 0.92f);

            // === PHASE A: Anticipation & Charge (0 -> chargeDuration) ===
            // Temporarily apply magic materialize clones with _RevealProgress=1.0 so raw blocks genuinely blaze gold-aqua!
            var rawTempMats = new List<Material>();
            var rawOrigMats = new Dictionary<Renderer, Material[]>();
            if (materializeShaderTemplate != null && materializeShaderTemplate.shader != null)
            {
                foreach (var r in rawRends)
                {
                    if (r == null) continue;
                    var orig = r.sharedMaterials;
                    rawOrigMats[r] = orig;
                    var clones = new Material[orig.Length];
                    for (int i = 0; i < orig.Length; i++)
                    {
                        var clone = new Material(materializeShaderTemplate);
                        Color bc = orig[i] != null && orig[i].HasProperty(PropBaseColor) ? orig[i].GetColor(PropBaseColor) : goldColor;
                        clone.SetColor(PropBaseColor, new Color(bc.r, bc.g, bc.b, 1f));
                        clone.SetFloat(PropRevealProgress, 1.0f);
                        clone.SetFloat(PropChargeGlow, 0.0f);
                        clones[i] = clone;
                        rawTempMats.Add(clone);
                    }
                    r.sharedMaterials = clones;
                }
            }

            float elapsed = 0f;
            while (elapsed < chargeDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, chargeDuration));
                float ease = u * u;
                float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 26f);

                flashLight.intensity = Mathf.Lerp(0.8f, 10.5f, ease) * (0.85f + 0.15f * pulse);
                flashLight.color = Color.Lerp(cyanColor, goldColor, u);

                // Gently lift & vibrate raw NetBuild blocks while pulsing golden-aqua magic glow
                for (int i = 0; i < rawBlocks.Count; i++)
                {
                    if (rawBlocks[i] == null) continue;
                    float jitter = 0.045f * u;
                    Vector3 j = new Vector3(
                        Mathf.Sin(elapsed * 43f + i * 1.7f) * jitter,
                        u * 0.22f + Mathf.Cos(elapsed * 31f + i * 2.3f) * (jitter * 0.6f),
                        Mathf.Sin(elapsed * 37f + i * 3.1f) * jitter);
                    rawBlocks[i].position = rawStartPos[i] + j;
                }
                foreach (var tm in rawTempMats)
                {
                    if (tm != null) tm.SetFloat(PropChargeGlow, Mathf.Clamp01(ease * 1.15f));
                }
                yield return null;
            }

            // === PHASE B: Climax Burst & Zero-Fall Collider Handover ===
            realMonumentRoot.SetActive(true);
            realMonumentRoot.transform.localScale = Vector3.one;

            // Compute exact vertical reveal bounds from real monument renderers
            float minY = realMonumentRoot.transform.position.y - 1f;
            float maxY = minY + Mathf.Max(4f, effectHeight);
            bool hasBounds = false;
            foreach (var r in mainRenderers)
            {
                if (r == null) continue;
                if (!hasBounds) { minY = r.bounds.min.y; maxY = r.bounds.max.y; hasBounds = true; }
                else { minY = Mathf.Min(minY, r.bounds.min.y); maxY = Mathf.Max(maxY, r.bounds.max.y); }
            }

            // Prepare temporary materialize materials on real monument renderers
            var tempMats = ApplyMaterializeClones(minY, maxY, 0.02f);

            // Enable real monument colliders FIRST (guarantee ZERO frame without solid floor!)
            foreach (var c in monumentColliders)
                if (c != null) c.enabled = true;

            yield return null; // Physics registers new colliders cleanly

            // Play climax reveal chime & sandstone bloom burst
            if (audioSource != null && revealClip != null)
                audioSource.PlayOneShot(revealClip, 1.0f);

            SpawnMagicBurstParticles(fxRoot.transform, effectRadius, effectHeight * 0.45f);
            SpawnShockwaveRing(fxRoot.transform, effectRadius);

            // Hide raw NetBuild block colliders & shrink visuals cleanly away
            foreach (var c in rawCols)
                if (c != null) c.enabled = false;
            if (builder != null)
            {
                foreach (var slot in builder.Slots)
                    if (slot.ghostHologram != null) slot.ghostHologram.SetActive(false);
            }

            // === PHASE C: Materialize Wipe (0 -> 1) + Elastic Settle ===
            Vector3 targetScale = Vector3.one;
            float revElapsed = 0f;
            float totalFromBurst = 0f;
            while (revElapsed < revealDuration)
            {
                revElapsed += Time.deltaTime;
                totalFromBurst += Time.deltaTime;
                float u = Mathf.Clamp01(revElapsed / Mathf.Max(0.01f, revealDuration));
                float eased = 1f - Mathf.Pow(1f - u, 3f);

                // Shrink remaining raw blocks rapidly over first 0.24s
                float shrinkU = Mathf.Clamp01(revElapsed / 0.24f);
                for (int i = 0; i < rawBlocks.Count; i++)
                {
                    if (rawBlocks[i] == null) continue;
                    rawBlocks[i].localScale = Vector3.Lerp(rawStartScale[i], Vector3.zero, shrinkU * shrinkU);
                    if (shrinkU >= 1f && rawBlocks[i].gameObject.activeSelf)
                        rawBlocks[i].gameObject.SetActive(false);
                }

                // Sweep magic materialize shader upward across real monument
                foreach (var tm in tempMats)
                {
                    if (tm != null) tm.SetFloat(PropRevealProgress, eased);
                }

                // Subtle elastic settle bounce (never drops top flush seam too much — pivot sits at deck/ground!)
                float settle = 1f;
                if (u > 0.55f)
                {
                    float su = (u - 0.55f) / 0.45f;
                    settle = 1f + Mathf.Sin(su * Mathf.PI) * 0.025f;
                }
                else
                {
                    settle = Mathf.Lerp(0.97f, 1.0f, u / 0.55f);
                }
                realMonumentRoot.transform.localScale = targetScale * settle;

                // Bright burst light decays smoothly into warm ember halo
                flashLight.intensity = Mathf.Lerp(18f, 0f, Mathf.Pow(u, 0.7f));
                flashLight.color = Color.Lerp(goldColor, cyanColor, u * 0.35f);

                if (!milestoneFired && (chargeDuration + totalFromBurst) >= revealMilestoneTime)
                {
                    milestoneFired = true;
                    onRevealMilestone?.Invoke();
                }
                yield return null;
            }

            // Clean up temp materialize clones & restore raw block materials before deactivation
            foreach (var kvp in rawOrigMats)
                if (kvp.Key != null && kvp.Value != null) kvp.Key.sharedMaterials = kvp.Value;
            foreach (var tm in rawTempMats)
                if (tm != null) Destroy(tm);
            for (int i = 0; i < rawBlocks.Count; i++)
                if (rawBlocks[i] != null) rawBlocks[i].gameObject.SetActive(false);

            realMonumentRoot.transform.localScale = targetScale;
            RestoreOriginalMaterials();
            foreach (var tm in tempMats)
                if (tm != null) Destroy(tm);

            _isTransforming = false;
            _hasTransformed = true;

            if (!milestoneFired)
                onRevealMilestone?.Invoke();

            // Let particle burst tail fade gently before deleting temp FX host
            if (swirlPs != null)
            {
                var em = swirlPs.emission;
                em.enabled = false;
            }
            yield return new WaitForSeconds(1.8f);
            if (fxRoot != null) Destroy(fxRoot);
        }

        private List<Material> ApplyMaterializeClones(float minY, float maxY, float initialProgress)
        {
            var created = new List<Material>();
            if (materializeShaderTemplate == null || materializeShaderTemplate.shader == null)
                return created;

            void ProcessList(List<Renderer> rends)
            {
                foreach (var r in rends)
                {
                    if (r == null || !_originalMaterials.TryGetValue(r, out var origMats)) continue;
                    var clones = new Material[origMats.Length];
                    for (int i = 0; i < origMats.Length; i++)
                    {
                        var src = origMats[i];
                        var clone = new Material(materializeShaderTemplate);
                        Color baseCol = src != null && src.HasProperty(PropBaseColor) ? src.GetColor(PropBaseColor) : Color.white;
                        Color emitCol = src != null && src.HasProperty(PropEmissionColor) ? src.GetColor(PropEmissionColor) : Color.black;
                        clone.SetColor(PropBaseColor, new Color(baseCol.r, baseCol.g, baseCol.b, 1f));
                        clone.SetColor(PropEmissionColor, emitCol);
                        clone.SetFloat(PropRevealMinY, minY);
                        clone.SetFloat(PropRevealMaxY, maxY);
                        clone.SetFloat(PropRevealProgress, initialProgress);
                        clones[i] = clone;
                        created.Add(clone);
                    }
                    r.sharedMaterials = clones;
                }
            }

            ProcessList(mainRenderers);
            ProcessList(windBannerRenderers);
            return created;
        }

        private void RestoreOriginalMaterials()
        {
            foreach (var kvp in _originalMaterials)
            {
                if (kvp.Key != null && kvp.Value != null)
                    kvp.Key.sharedMaterials = kvp.Value;
            }
        }

        private Vector3 GetMonumentCenterWorld(Vector3 fallback)
        {
            if (mainRenderers.Count == 0) return fallback;
            bool init = false;
            Bounds b = default;
            foreach (var r in mainRenderers)
            {
                if (r == null) continue;
                if (!init) { b = r.bounds; init = true; }
                else b.Encapsulate(r.bounds);
            }
            return init ? new Vector3(b.center.x, Mathf.Max(b.min.y, realMonumentRoot.transform.position.y), b.center.z) : fallback;
        }

        private ParticleSystem SpawnMagicSwirlParticles(Transform parent, float radius, float height)
        {
            var go = new GameObject("MagicSwirl");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 140;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.85f);
            main.startColor = new ParticleSystem.MinMaxGradient(goldColor, cyanColor);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 85f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius * 0.9f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            // All axes share TwoConstants mode to prevent Unity console errors!
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(4.5f, Mathf.Max(7.0f, height * 0.9f));
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (dustParticleMaterial != null) r.sharedMaterial = dustParticleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        private void SpawnMagicBurstParticles(Transform parent, float radius, float yOffset)
        {
            var go = new GameObject("MagicBurst");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * yOffset;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.maxParticles = 180;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 15.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 1.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(goldColor, cyanColor);
            main.gravityModifier = 0.18f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 130) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius * 0.45f;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (dustParticleMaterial != null) r.sharedMaterial = dustParticleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        private void SpawnShockwaveRing(Transform parent, float radius)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "MagicShockwaveRing";
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = Vector3.up * 0.35f;
            ring.transform.localScale = new Vector3(1.5f, 0.12f, 1.5f);
            var col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = ring.GetComponent<MeshRenderer>();
            if (dustParticleMaterial != null) mr.sharedMaterial = dustParticleMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StartCoroutine(ExpandRingRoutine(ring.transform, mr, radius * 2.8f, 0.55f));
        }

        private IEnumerator ExpandRingRoutine(Transform tr, MeshRenderer mr, float endScale, float dur)
        {
            var mpb = new MaterialPropertyBlock();
            float e = 0f;
            while (e < dur && tr != null)
            {
                e += Time.deltaTime;
                float u = Mathf.Clamp01(e / dur);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                float s = Mathf.Lerp(1.5f, endScale, ease);
                tr.localScale = new Vector3(s, Mathf.Lerp(0.28f, 0.04f, ease), s);
                if (mr != null)
                {
                    Color c = Color.Lerp(goldColor, cyanColor, u);
                    c.a = (1f - u) * 0.72f;
                    mpb.SetColor(PropBaseColor, c);
                    mr.SetPropertyBlock(mpb);
                }
                yield return null;
            }
            if (tr != null) Destroy(tr.gameObject);
        }
    }
}
