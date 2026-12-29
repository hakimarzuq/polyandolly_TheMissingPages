using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Rintangan bantalan pegas memantul bergaya Tearaway / Biped 2 (Obstacle_BouncyPad).
    /// Melontarkan pemain secara vertikal (dan opsional dorongan maju) dengan animasi kain elastis,
    /// pegas akordeon sinkron, gelombang cincin cahaya HDR, burst partikel kilau, dan audio boing.
    /// Jika karakter mendarat dengan Ground Slam, memberikan Super Bounce ekstra tinggi.
    /// </summary>
    public class BouncyPadObstacle : MonoBehaviour
    {
        [Header("Bounce Physics")]
        [SerializeField] private float normalBounceVelocity = 13.5f;
        [SerializeField] private float slamSuperBounceVelocity = 17.5f;
        [Tooltip("Dorongan kecepatan horizontal ke arah lokal forward pad (opsional untuk jarak antar tebing).")]
        [SerializeField] private float forwardBoost = 2.5f;
        [SerializeField] private float perPlayerCooldown = 0.28f;

        [Header("Visual & Audio")]
        [SerializeField] private Transform padVisual;
        [SerializeField] private Transform springAccordionVisual;
        [SerializeField] private AudioSource audioSource;

        private Vector3 _initialVisualScale = Vector3.one;
        private Vector3 _initialVisualLocalPos = Vector3.zero;
        private Vector3 _initialSpringScale = Vector3.one;
        private Vector3 _initialSpringLocalPos = Vector3.zero;
        private Coroutine _squashRoutine;
        private Coroutine _ringRoutine;
        private readonly Dictionary<BasePlayerController, float> _lastBounceTimes = new Dictionary<BasePlayerController, float>();

        private Transform _shockwaveRing;
        private Material _shockwaveMat;
        private ParticleSystem _burstParticles;
        private static Mesh _cachedRingMesh;
        private static AudioClip _boingClip;

        public float NormalBounceVelocity { get => normalBounceVelocity; set => normalBounceVelocity = value; }
        public float SlamSuperBounceVelocity { get => slamSuperBounceVelocity; set => slamSuperBounceVelocity = value; }
        public float ForwardBoost { get => forwardBoost; set => forwardBoost = value; }
        public int BounceCount { get; private set; }

        public void SetVisual(Transform vis, Transform springVis = null)
        {
            padVisual = vis;
            if (springVis != null) springAccordionVisual = springVis;
            CacheVisualRestState();
        }

        private void Awake()
        {
            if (padVisual == null)
            {
                padVisual = transform.Find("BounceCap") ?? transform;
            }
            if (springAccordionVisual == null)
            {
                springAccordionVisual = transform.Find("AccordionSpring");
            }
            CacheVisualRestState();

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.25f;
            audioSource.volume = 0.85f;

            // Pastikan solid collider di child BounceCap juga ikut meneruskan kontak bila menyentuh pemain
            if (padVisual != null && padVisual != transform && padVisual.GetComponent<Collider>() != null)
            {
                if (padVisual.GetComponent<BouncyCapCollisionRelay>() == null)
                {
                    var relay = padVisual.gameObject.AddComponent<BouncyCapCollisionRelay>();
                    relay.Owner = this;
                }
            }

            EnsureBounceEffects();
        }

        private void CacheVisualRestState()
        {
            if (padVisual != null)
            {
                _initialVisualScale = padVisual.localScale;
                _initialVisualLocalPos = padVisual.localPosition;
            }
            if (springAccordionVisual != null)
            {
                _initialSpringScale = springAccordionVisual.localScale;
                _initialSpringLocalPos = springAccordionVisual.localPosition;
            }
        }

        private void EnsureBounceEffects()
        {
            // 1. Cincin gelombang cahaya pantulan HDR
            Transform existingRing = transform.Find("BounceShockwaveRing");
            if (existingRing != null)
            {
                _shockwaveRing = existingRing;
                var mrOld = existingRing.GetComponent<MeshRenderer>();
                if (mrOld != null) _shockwaveMat = mrOld.material;
                _shockwaveRing.gameObject.SetActive(false);
            }
            else
            {
                GameObject ringGo = new GameObject("BounceShockwaveRing");
                ringGo.transform.SetParent(transform, false);
                ringGo.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                var mf = ringGo.AddComponent<MeshFilter>();
                mf.sharedMesh = GetOrCreateRingMesh();
                var mr = ringGo.AddComponent<MeshRenderer>();
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                _shockwaveMat = new Material(sh);
                _shockwaveMat.SetColor("_BaseColor", new Color(3.2f, 2.4f, 0.85f, 1f));
                if (_shockwaveMat.HasProperty("_Surface")) _shockwaveMat.SetFloat("_Surface", 1f);
                _shockwaveMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _shockwaveMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                _shockwaveMat.SetInt("_DstBlend", (int)BlendMode.One);
                _shockwaveMat.SetInt("_ZWrite", 0);
                _shockwaveMat.renderQueue = 3020;
                mr.sharedMaterial = _shockwaveMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                ringGo.SetActive(false);
                _shockwaveRing = ringGo.transform;
            }

            // 2. Semburan partikel kilau saat memantul
            Transform existingFx = transform.Find("BounceBurstFX");
            if (existingFx != null)
            {
                _burstParticles = existingFx.GetComponent<ParticleSystem>();
            }
            else
            {
                GameObject fxGo = new GameObject("BounceBurstFX");
                fxGo.transform.SetParent(transform, false);
                fxGo.transform.localPosition = new Vector3(0f, 0.80f, 0f);
                _burstParticles = fxGo.AddComponent<ParticleSystem>();
                _burstParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = _burstParticles.main;
                main.loop = false;
                main.playOnAwake = false;
                main.duration = 0.55f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 6.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
                main.gravityModifier = 0.65f;
                main.maxParticles = 40;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.0f, 0.90f, 0.42f, 1f),
                    new Color(0.55f, 0.98f, 1.0f, 1f));

                var em = _burstParticles.emission;
                em.enabled = false;

                var shape = _burstParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 1.35f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                var colLife = _burstParticles.colorOverLifetime;
                colLife.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
                colLife.color = grad;

                var sizeLife = _burstParticles.sizeOverLifetime;
                sizeLife.enabled = true;
                sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));

                var psr = fxGo.GetComponent<ParticleSystemRenderer>();
                Shader pSh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                Material pMat = new Material(pSh);
                Texture2D starTex = GetOrCreateSparkleTexture();
                if (pMat.HasProperty("_BaseMap")) pMat.SetTexture("_BaseMap", starTex);
                pMat.mainTexture = starTex;
                pMat.SetColor("_BaseColor", new Color(2.8f, 2.2f, 0.95f, 1f));
                if (pMat.HasProperty("_Surface")) pMat.SetFloat("_Surface", 1f);
                if (pMat.HasProperty("_Blend")) pMat.SetFloat("_Blend", 2f);
                pMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                pMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                pMat.SetInt("_DstBlend", (int)BlendMode.One);
                pMat.SetInt("_ZWrite", 0);
                pMat.renderQueue = 3025;
                psr.sharedMaterial = pMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private static Texture2D _cachedSparkleTex;
        private static Texture2D GetOrCreateSparkleTexture()
        {
            if (_cachedSparkleTex != null) return _cachedSparkleTex;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y - (size - 1) * 0.5f) / ((size - 1) * 0.5f);
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - (size - 1) * 0.5f) / ((size - 1) * 0.5f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glow = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.1f);
                    float cross = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(dx) * 4.2f, 1f) * Mathf.Min(Mathf.Abs(dy) * 4.2f, 1f));
                    float alpha = Mathf.Clamp01(glow * 0.85f + cross * glow * 0.7f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _cachedSparkleTex = tex;
            return _cachedSparkleTex;
        }

        private static Mesh GetOrCreateRingMesh()
        {
            if (_cachedRingMesh != null) return _cachedRingMesh;
            Mesh m = new Mesh { name = "TrampolineShockwaveRing" };
            const int segs = 32;
            const float innerR = 1.45f;
            const float outerR = 1.85f;
            Vector3[] verts = new Vector3[segs * 2];
            int[] tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                verts[i * 2] = new Vector3(cos * innerR, 0f, sin * innerR);
                verts[i * 2 + 1] = new Vector3(cos * outerR, 0f, sin * outerR);
                int next = (i + 1) % segs;
                int t = i * 6;
                tris[t] = i * 2;
                tris[t + 1] = next * 2 + 1;
                tris[t + 2] = next * 2;
                tris[t + 3] = i * 2;
                tris[t + 4] = i * 2 + 1;
                tris[t + 5] = next * 2 + 1;
            }
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            _cachedRingMesh = m;
            return m;
        }

        private void Update()
        {
            if (_squashRoutine == null && padVisual != null)
            {
                float breath = Mathf.Sin(Time.time * 2.4f) * 0.008f;
                padVisual.localPosition = _initialVisualLocalPos + new Vector3(0f, breath, 0f);
                if (springAccordionVisual != null)
                {
                    float sy = 1f + breath * 1.4f;
                    springAccordionVisual.localScale = new Vector3(_initialSpringScale.x, _initialSpringScale.y * sy, _initialSpringScale.z);
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            TryBounceCollider(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryBounceCollider(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryBounceCollider(other);
        }

        internal void NotifyChildCollision(Collider other)
        {
            TryBounceCollider(other);
        }

        private void TryBounceCollider(Collider col)
        {
            if (col == null) return;
            var player = col.GetComponent<BasePlayerController>() ?? col.GetComponentInParent<BasePlayerController>();
            if (player == null) return;

            if (_lastBounceTimes.TryGetValue(player, out float lastT) && Time.time - lastT < perPlayerCooldown)
            {
                return;
            }
            _lastBounceTimes[player] = Time.time;

            Rigidbody rb = player.RigidbodyComponent ?? player.GetComponent<Rigidbody>();
            if (rb == null) return;

            bool superBounce = false;
            var slam = player.GetComponent<PlayerSlam>();
            if (slam != null && slam.IsSlamming)
            {
                superBounce = true;
                slam.CancelSlam();
            }

            float vy = superBounce ? slamSuperBounceVelocity : normalBounceVelocity;
            Vector3 horizVel = forwardBoost > 0.01f ? transform.forward * forwardBoost : Vector3.zero;
#if UNITY_6000_0_OR_NEWER
            Vector3 curVel = rb.linearVelocity;
            Vector3 newVel = new Vector3(curVel.x, vy, curVel.z) + horizVel;
            rb.linearVelocity = newVel;
#else
            Vector3 curVel = rb.velocity;
            Vector3 newVel = new Vector3(curVel.x, vy, curVel.z) + horizVel;
            rb.velocity = newVel;
#endif
            player.isGrounded = false;
            player.ResetJumps();

            if (forwardBoost > 0.01f)
            {
                player.SetActivePlatformVelocity(horizVel);
                StartCoroutine(AirCarryRoutine(player, horizVel));
            }
            BounceCount++;
            TriggerSquashAnimation(superBounce);
            TriggerShockwaveAndParticles(superBounce);
            PlayBoingSound(superBounce);

            Vector3 vfxPos = transform.position + Vector3.up * 0.25f;
            player.GetComponent<JuiceSquashStretch>()?.PulseDoubleJump();
            if (superBounce)
            {
                VFXManager.Play(VFXId.BouncySuperLaunch, vfxPos, Vector3.up, 1.2f);
                GameFeelManager.TriggerHitStop(0.042f, 0.06f);
                GameFeelManager.AddCameraTrauma(0.38f, vfxPos, 24f, player.Type);
                GameFeelManager.AddCameraFovPunch(4.0f, player.Type);
                GameFeelManager.TriggerRumble(player.Type, 0.55f, 0.72f, 0.16f);
                AudioManager.Library?.playerAirWhooshBounce?.PlayAt(vfxPos, 0.92f, 1.08f);
            }
            else
            {
                VFXManager.Play(VFXId.BouncyLaunch, vfxPos, Vector3.up, 1.0f);
                GameFeelManager.AddCameraFovPunch(2.2f, player.Type);
                GameFeelManager.TriggerRumble(player.Type, 0.24f, 0.36f, 0.10f);
                AudioManager.Library?.playerAirWhooshBounce?.PlayAt(vfxPos, 0.72f, 1.0f);
            }
        }

        private IEnumerator AirCarryRoutine(BasePlayerController player, Vector3 horizCarry)
        {
            float elapsed = 0f;
            while (elapsed < 1.15f && player != null && !player.isGrounded)
            {
                player.SetActivePlatformVelocity(horizCarry);
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            if (player != null)
            {
                player.ClearPlatformVelocity();
            }
        }

        public void TriggerSquashAnimation(bool superBounce = false)
        {
            if (padVisual == null) return;
            if (_squashRoutine != null) StopCoroutine(_squashRoutine);
            _squashRoutine = StartCoroutine(SquashAndStretchRoutine(superBounce));
        }

        private IEnumerator SquashAndStretchRoutine(bool superBounce)
        {
            float duration = 0.88f;
            float elapsed = 0f;
            float freq = 24.0f;    // ~3.4 osilasi pantul elastis yang sangat terasa
            float damping = 4.2f;
            float posAmp = superBounce ? 0.36f : 0.28f;
            float scaleAmp = superBounce ? 0.52f : 0.40f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                // Awal tumbukan (-1) amblas ke bawah lalu memantul naik melewati titik istirahat (+0.78) secara harmonis
                float wave = -Mathf.Cos(elapsed * freq) * Mathf.Exp(-elapsed * damping);

                float stretchY = Mathf.Clamp(1.0f + wave * scaleAmp, 0.44f, 1.56f);
                float stretchXZ = 1.0f / Mathf.Sqrt(stretchY);

                padVisual.localScale = new Vector3(
                    _initialVisualScale.x * stretchXZ,
                    _initialVisualScale.y * stretchY,
                    _initialVisualScale.z * stretchXZ);
                padVisual.localPosition = _initialVisualLocalPos + new Vector3(0f, wave * posAmp, 0f);

                if (springAccordionVisual != null)
                {
                    float springY = Mathf.Clamp(1.0f + wave * (scaleAmp * 1.45f), 0.30f, 1.72f);
                    float springXZ = 1.0f / Mathf.Sqrt(springY);
                    springAccordionVisual.localScale = new Vector3(
                        _initialSpringScale.x * springXZ,
                        _initialSpringScale.y * springY,
                        _initialSpringScale.z * springXZ);
                    springAccordionVisual.localPosition = _initialSpringLocalPos + new Vector3(0f, wave * (posAmp * 0.45f), 0f);
                }

                yield return null;
            }

            padVisual.localScale = _initialVisualScale;
            padVisual.localPosition = _initialVisualLocalPos;
            if (springAccordionVisual != null)
            {
                springAccordionVisual.localScale = _initialSpringScale;
                springAccordionVisual.localPosition = _initialSpringLocalPos;
            }
            _squashRoutine = null;
        }

        private void TriggerShockwaveAndParticles(bool superBounce)
        {
            if (_burstParticles != null)
            {
                var main = _burstParticles.main;
                main.startColor = superBounce
                    ? new ParticleSystem.MinMaxGradient(new Color(0.45f, 1.0f, 1.0f, 1f), new Color(1.0f, 0.92f, 0.45f, 1f))
                    : new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.88f, 0.35f, 1f), new Color(1.0f, 0.65f, 0.25f, 1f));
                _burstParticles.Emit(superBounce ? 28 : 20);
            }

            if (_shockwaveRing != null && _shockwaveMat != null)
            {
                if (_ringRoutine != null) StopCoroutine(_ringRoutine);
                _ringRoutine = StartCoroutine(ShockwaveRingRoutine(superBounce));
            }
        }

        private IEnumerator ShockwaveRingRoutine(bool superBounce)
        {
            _shockwaveRing.gameObject.SetActive(true);
            float duration = 0.44f;
            float elapsed = 0f;
            Color baseCol = superBounce ? new Color(1.2f, 3.4f, 3.6f, 1f) : new Color(3.4f, 2.4f, 0.78f, 1f);
            float startScale = 0.68f;
            float endScale = superBounce ? 2.15f : 1.75f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - (1f - t) * (1f - t);
                float s = Mathf.Lerp(startScale, endScale, easeOut);
                _shockwaveRing.localScale = new Vector3(s, 1f, s);
                _shockwaveRing.localPosition = new Vector3(0f, Mathf.Lerp(0.76f, 1.25f, easeOut), 0f);

                Color c = baseCol * (1f - t);
                c.a = (1f - t) * 0.92f;
                if (_shockwaveMat.HasProperty("_BaseColor")) _shockwaveMat.SetColor("_BaseColor", c);
                else _shockwaveMat.color = c;
                yield return null;
            }

            _shockwaveRing.gameObject.SetActive(false);
            _ringRoutine = null;
        }

        private void PlayBoingSound(bool superBounce)
        {
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.sharedBouncyPad != null && lib.sharedBouncyPad.CanPlayNow())
            {
                lib.sharedBouncyPad.PlayAt(transform.position, 0.90f);
                return;
            }
            if (audioSource == null) return;
            if (_boingClip == null)
            {
                int sr = 22050;
                int len = (int)(sr * 0.34f);
                float[] data = new float[len];
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Exp(-t * 8.5f);
                    float freq = Mathf.Lerp(240f, 760f, Mathf.Pow(t / 0.34f, 0.65f));
                    float wobble = Mathf.Sin(t * 55f) * 35f;
                    data[i] = (Mathf.Sin(2f * Mathf.PI * (freq + wobble) * t) * 0.72f
                             + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.25f) * env * 0.55f;
                }
                _boingClip = AudioClip.Create("BouncyBoing", len, 1, sr, false);
                _boingClip.SetData(data, 0);
            }
            audioSource.pitch = superBounce ? 1.18f : 1.0f;
            audioSource.PlayOneShot(_boingClip, superBounce ? 0.92f : 0.78f);
        }

        private sealed class BouncyCapCollisionRelay : MonoBehaviour
        {
            public BouncyPadObstacle Owner;

            private void OnCollisionEnter(Collision collision)
            {
                if (Owner != null) Owner.NotifyChildCollision(collision.collider);
            }
        }
    }
}
