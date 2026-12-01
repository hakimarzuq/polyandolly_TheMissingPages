using System.Collections;
using Chapter1.Common;
using Chapter1.GlassBridge;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Animasi pembuka Chapter 1 ala Biped 2: Poly dan Olly turun bersama dari langit
    /// di dalam kapsul parasut origami menuju dua gua tutorial hutan yang terpisah.
    /// </summary>
    public class SkyDropPodIntro : MonoBehaviour
    {
        [Header("Drop Parameters")]
        [SerializeField] private float dropHeight = 22.0f;
        [SerializeField] private float dropDuration = 2.4f;
        [SerializeField] private float podFloatAwayDuration = 1.35f;
        [SerializeField] private float podAscendHeight = 24.0f;
        [SerializeField] private SimpleCheckpoint expectedStartCheckpoint;

        private bool _hasPlayed = false;

        public void Configure(SimpleCheckpoint startCheckpoint, float height = 22.0f, float duration = 2.4f)
        {
            expectedStartCheckpoint = startCheckpoint;
            dropHeight = height;
            dropDuration = duration;
        }

        private IEnumerator Start()
        {
            if (_hasPlayed) yield break;

            // Tunggu 1 frame agar GlassBridgeManager.LoadProgressionOrStart() selesai men-teleport pemain
            yield return null;

            if (GlassBridgeManager.Instance != null && GlassBridgeManager.Instance.CurrentPhaseIndex > 0)
            {
                yield break;
            }

            if (expectedStartCheckpoint != null &&
                PlayerRespawnSystem.ActiveCheckpoint != null &&
                (object)PlayerRespawnSystem.ActiveCheckpoint != (object)expectedStartCheckpoint)
            {
                yield break;
            }

            var poly = FindAnyObjectByType<PolyController>();
            var olly = FindAnyObjectByType<OllyController>();
            if (poly == null && olly == null) yield break;

            _hasPlayed = true;
            yield return StartCoroutine(PlayDualDropRoutine(poly, olly));
        }

        private IEnumerator PlayDualDropRoutine(PolyController poly, OllyController olly)
        {
            Vector3 polyLandPos = poly != null ? poly.transform.position : Vector3.zero;
            Vector3 ollyLandPos = olly != null ? olly.transform.position : Vector3.zero;

            // Pastikan y pendaratan menyentuh permukaan lantai gua tepat di bawah posisi spawn
            polyLandPos.y = ResolveGroundY(polyLandPos, 0.1f);
            ollyLandPos.y = ResolveGroundY(ollyLandPos, 0.1f);

            LockCharacterForDrop(poly, true);
            LockCharacterForDrop(olly, true);

            GameObject polyPod = null;
            GameObject ollyPod = null;
            AudioSource fallLoopSrc = null;

            try
            {
                var lib = PolyAndOlly.Audio.AudioManager.Library;
                if (Application.isPlaying && lib != null && lib.ch1DropPodFallLoop != null)
                {
                    fallLoopSrc = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(gameObject, lib.ch1DropPodFallLoop, 0.55f, 5f, 60f, 0f);
                    fallLoopSrc?.Play();
                }

                polyPod = poly != null
                    ? CreateBipedStyleDropPod("DropPod_Poly", new Color(0.15f, 0.88f, 1.0f))
                    : null;
                ollyPod = olly != null
                    ? CreateBipedStyleDropPod("DropPod_Olly", new Color(1.0f, 0.78f, 0.12f))
                    : null;

                float elapsed = 0f;
                float dur = Mathf.Max(0.8f, dropDuration);

                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(elapsed / dur);
                    // Ease-out lembut saat mendekati lantai gua layaknya parasut
                    float eased = 1f - Mathf.Pow(1f - u, 2.4f);
                    float curHeight = Mathf.Lerp(dropHeight, 0f, eased);
                    float swayAngle = Mathf.Sin(u * Mathf.PI * 3.0f) * (1f - u) * 5.0f;

                    if (poly != null)
                    {
                        Vector3 p = polyLandPos + Vector3.up * curHeight;
                        poly.transform.position = p;
                        if (polyPod != null)
                        {
                            polyPod.transform.position = p + Vector3.up * 2.15f;
                            polyPod.transform.rotation = Quaternion.Euler(swayAngle * 0.5f, u * 25f, swayAngle);
                        }
                    }

                    if (olly != null)
                    {
                        Vector3 p = ollyLandPos + Vector3.up * curHeight;
                        olly.transform.position = p;
                        if (ollyPod != null)
                        {
                            ollyPod.transform.position = p + Vector3.up * 2.15f;
                            ollyPod.transform.rotation = Quaternion.Euler(-swayAngle * 0.5f, -u * 25f, -swayAngle);
                        }
                    }

                    yield return null;
                }

                if (poly != null) poly.transform.position = polyLandPos;
                if (olly != null) olly.transform.position = ollyLandPos;

                // Bebaskan kontrol & fisika karakter segera tepat saat menyentuh lantai gua
                LockCharacterForDrop(poly, false);
                LockCharacterForDrop(olly, false);

                if (poly != null) SpawnLandingPuff(polyLandPos, new Color(0.45f, 0.92f, 0.55f));
                if (olly != null) SpawnLandingPuff(ollyLandPos, new Color(1.0f, 0.88f, 0.45f));
                if (fallLoopSrc != null) fallLoopSrc.Stop();
                PlayLandingChime();

                // Terbangkan kapsul drop-pod kembali ke langit agar jalur terbuka bersih
                float ascendElapsed = 0f;
                float ascendDur = Mathf.Max(0.5f, podFloatAwayDuration);
                Vector3 polyPodStart = polyPod != null ? polyPod.transform.position : Vector3.zero;
                Vector3 ollyPodStart = ollyPod != null ? ollyPod.transform.position : Vector3.zero;

                while (ascendElapsed < ascendDur)
                {
                    ascendElapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(ascendElapsed / ascendDur);
                    float easeIn = u * u;
                    float shrink = Mathf.Lerp(1f, 0.15f, easeIn);

                    if (polyPod != null)
                    {
                        polyPod.transform.position = polyPodStart + Vector3.up * (podAscendHeight * easeIn);
                        polyPod.transform.localScale = Vector3.one * shrink;
                    }
                    if (ollyPod != null)
                    {
                        ollyPod.transform.position = ollyPodStart + Vector3.up * (podAscendHeight * easeIn);
                        ollyPod.transform.localScale = Vector3.one * shrink;
                    }

                    yield return null;
                }
            }
            finally
            {
                // Jaminan keamanan agar karakter tidak pernah terkunci bila intro dihentikan paksa
                LockCharacterForDrop(poly, false);
                LockCharacterForDrop(olly, false);
                if (fallLoopSrc != null) Destroy(fallLoopSrc);
                if (polyPod != null) Destroy(polyPod);
                if (ollyPod != null) Destroy(ollyPod);
            }
        }

        private static float ResolveGroundY(Vector3 origin, float fallbackOffset)
        {
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(origin.x, origin.y + 3.0f, origin.z), Vector3.down, 10.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                if (h.collider.GetComponentInParent<BasePlayerController>() != null) continue;
                if (h.point.y > bestY) bestY = h.point.y;
            }
            if (bestY > float.MinValue)
            {
                return bestY + fallbackOffset;
            }
            return origin.y < 0.15f ? 0.25f : origin.y;
        }

        private static void LockCharacterForDrop(BasePlayerController ctrl, bool locked)
        {
            if (ctrl == null) return;
            ctrl.IsMovementLocked = locked;

            var rb = ctrl.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (locked)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.useGravity = false;
                    rb.isKinematic = true;
                }
                else
                {
                    rb.isKinematic = false;
                    rb.useGravity = true;
                    rb.linearVelocity = Vector3.zero;
                    ctrl.ResetJumps();
                }
            }
        }

        private GameObject CreateBipedStyleDropPod(string podName, Color accentColor)
        {
            GameObject root = new GameObject(podName);
            root.transform.SetParent(transform, false);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = lit;

            Material bodyMat = CreateSimpleMat(lit, new Color(0.95f, 0.96f, 0.98f));
            Material stripeMat = CreateSimpleMat(lit, accentColor);
            Material darkMat = CreateSimpleMat(lit, new Color(0.18f, 0.22f, 0.26f));
            Material glowMat = CreateSimpleMat(unlit, Color.Lerp(accentColor, Color.yellow, 0.4f));

            // Kotak kapsul utama ala Biped 2
            CreateNoColPart(root.transform, "PodBody", PrimitiveType.Cube, Vector3.zero, new Vector3(1.55f, 1.25f, 1.55f), bodyMat);
            // Sabuk aksen warna karakter
            CreateNoColPart(root.transform, "PodBand", PrimitiveType.Cube, new Vector3(0f, -0.15f, 0f), new Vector3(1.62f, 0.30f, 1.62f), stripeMat);
            // Tutup atas & antena beacon
            CreateNoColPart(root.transform, "PodCap", PrimitiveType.Cube, new Vector3(0f, 0.68f, 0f), new Vector3(1.25f, 0.16f, 1.25f), darkMat);
            CreateNoColPart(root.transform, "BeaconPole", PrimitiveType.Cylinder, new Vector3(0f, 1.05f, 0f), new Vector3(0.08f, 0.35f, 0.08f), darkMat);
            CreateNoColPart(root.transform, "BeaconOrb", PrimitiveType.Sphere, new Vector3(0f, 1.42f, 0f), new Vector3(0.24f, 0.24f, 0.24f), glowMat);

            // Tiang gantungan bawah yang tersambung di atas kepala karakter
            CreateNoColPart(root.transform, "TetherRod", PrimitiveType.Cylinder, new Vector3(0f, -0.92f, 0f), new Vector3(0.07f, 0.45f, 0.07f), darkMat);

            // 4 sirip parasut di sudut atas kapsul
            Vector3[] wingDirs =
            {
                new Vector3(-1f, 0f, 0f),
                new Vector3(1f, 0f, 0f),
                new Vector3(0f, 0f, -1f),
                new Vector3(0f, 0f, 1f)
            };
            for (int i = 0; i < wingDirs.Length; i++)
            {
                Vector3 dir = wingDirs[i];
                GameObject wing = CreateNoColPart(root.transform, $"Wing_{i}", PrimitiveType.Cube,
                    dir * 0.92f + Vector3.up * 0.55f, new Vector3(0.75f, 0.08f, 0.75f), stripeMat);
                wing.transform.localRotation = Quaternion.LookRotation(dir == Vector3.forward || dir == Vector3.back ? Vector3.right : Vector3.forward, Vector3.up) * Quaternion.Euler(0f, 0f, 22f);
            }

            return root;
        }

        private static GameObject CreateNoColPart(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Material CreateSimpleMat(Shader sh, Color col)
        {
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
            return m;
        }

        private void SpawnLandingPuff(Vector3 pos, Color puffColor)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            Material mat = CreateSimpleMat(lit, puffColor);
            for (int i = 0; i < 8; i++)
            {
                float ang = (i / 8f) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0.35f, Mathf.Sin(ang)).normalized;
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Cube);
                puff.name = "DropPuff";
                puff.transform.position = pos + dir * 0.45f + Vector3.up * 0.15f;
                puff.transform.localScale = Vector3.one * 0.22f;
                var col = puff.GetComponent<Collider>();
                if (col != null) Destroy(col);
                puff.GetComponent<Renderer>().sharedMaterial = mat;
                var rb = puff.AddComponent<Rigidbody>();
                rb.AddForce(dir * 3.8f + Vector3.up * 2.2f, ForceMode.VelocityChange);
                Destroy(puff, 1.3f);
            }
        }

        private void PlayLandingChime()
        {
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.ch1DropPodLand != null && lib.ch1DropPodLand.CanPlayNow())
            {
                lib.ch1DropPodLand.Play(0.92f);
                return;
            }
            // Jangan pakai operator ?? pada UnityEngine.Object (fake null proxy di Unity)
            AudioSource src = GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.volume = 0.28f;

            int sr = 44100;
            int samples = (int)(sr * 0.32f);
            AudioClip clip = AudioClip.Create("DropLandChime", samples, 1, sr, false);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 9f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * 523.25f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 783.99f * t)) * env * 0.35f;
            }
            clip.SetData(data, 0);
            src.PlayOneShot(clip);
        }
    }
}
