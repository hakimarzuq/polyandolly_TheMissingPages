using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using Chapter1.Common;

namespace Chapter3.Exit
{
    public enum UfoSequenceState
    {
        WaitingInSky,
        Descending,
        Hovering,
        Abducting,
        Complete
    }

    /// <summary>
    /// Pengendali kedatangan piring terbang (UFO), sorotan cahaya volumetrik (Volumetric Tractor Beam),
    /// pengangkatan pemain secara perlahan (Slow Levitation), dan transisi layar Fade Out ke Chapter 4.
    /// 
    /// - Awalnya UFO bersembunyi tinggi di langit dan berkas cahaya mati.
    /// - Saat pemain melangkah keluar pabrik ke Outside Grass Field, UFO turun secara mulus dari langit.
    /// - Cahaya kerucut volumetrik menyala dengan pendaran lembut dan spotlight menerangi rumput.
    /// - Pemain ditangkap berkas traktor, kontrol dimatikan, dan pemain diangkat perlahan ke atas.
    /// - Layar melakukan Fade Out secara perlahan, menyimpan progres, lalu memuat SC_Chapter4.
    /// </summary>
    public class UfoTractorBeamTransition : MonoBehaviour
    {
        [Header("Scene Transition Settings")]
        [SerializeField] private string targetSceneName = "SC_Chapter4";
        [SerializeField] private float levitateSpeed = 2.0f;
        [SerializeField] private float levitateDuration = 4.5f;
        [SerializeField] private float fadeDuration = 2.5f;

        [Header("UFO Arrival & Hover Settings")]
        [SerializeField] private Transform ufoSaucerRoot;
        [SerializeField] private Transform ringLightsPivot;
        [SerializeField] private float skyHeight = 65f;
        [SerializeField] private float hoverHeight = 11f;
        [SerializeField] private float arrivalDuration = 3.5f;
        [SerializeField] private float hoverAmplitude = 0.45f;
        [SerializeField] private float hoverFrequency = 1.3f;
        [SerializeField] private float ringRotateSpeed = 90f;

        [Header("Tractor Beam Visual & Audio")]
        [SerializeField] private GameObject tractorBeamVisual;
        [SerializeField] private Light beamSpotlight;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip ufoHumSound;
        [SerializeField] private AudioClip abductionBeamSound;

        [Header("Outside Field Trigger Bounds")]
        [SerializeField] private float triggerMinZ = 162.5f;
        [SerializeField] private float triggerMaxZ = 205.0f;
        [SerializeField] private float triggerMaxAbsX = 16.0f;

        private Vector3 _ufoHoverLocalPos;
        private Vector3 _ufoSkyLocalPos;
        private UfoSequenceState _state = UfoSequenceState.WaitingInSky;
        private readonly HashSet<GameObject> _playersInBeam = new HashSet<GameObject>();

        private float _fadeAlpha = 0f;
        private Texture2D _fadeTexture;
        private GUIStyle _bannerLabelStyle;

        public UfoSequenceState State => _state;
        public bool HasArrived => _state != UfoSequenceState.WaitingInSky && _state != UfoSequenceState.Descending;
        public bool IsAbducting => _state == UfoSequenceState.Abducting;
        public float FadeAlpha => _fadeAlpha;

        private void Awake()
        {
            useGUILayout = false;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            // Pastikan parameter pengangkatan perlahan aktif (jika ada nilai serialisasi lama)
            if (levitateSpeed > 3.0f) levitateSpeed = 2.2f;
            if (levitateDuration < 4.0f) levitateDuration = 4.5f;
            if (fadeDuration < 2.0f) fadeDuration = 2.5f;

            // Matikan trigger lama di pintu garasi jika ada, agar tidak menginterupsi ke Chapter 2
            var oldExit = GameObject.Find("Factory_Exit_Trigger");
            if (oldExit != null) oldExit.SetActive(false);

            // Hitung posisi melayang dan posisi langit UFO
            if (ufoSaucerRoot != null)
            {
                _ufoHoverLocalPos = new Vector3(ufoSaucerRoot.localPosition.x, hoverHeight, ufoSaucerRoot.localPosition.z);
                _ufoSkyLocalPos = new Vector3(ufoSaucerRoot.localPosition.x, skyHeight, ufoSaucerRoot.localPosition.z);

                // Awal permainan: tempatkan UFO tinggi di langit
                ufoSaucerRoot.localPosition = _ufoSkyLocalPos;
            }

            // Inisialisasi mesh kerucut volumetrik dan material URP
            SetupVolumetricTractorBeamMesh();

            // Sembunyikan visual cahaya dan spotlight sampai UFO tiba
            if (tractorBeamVisual != null) tractorBeamVisual.SetActive(false);
            if (beamSpotlight != null) beamSpotlight.enabled = false;

            // Generate procedural audio jika clip belum di-assign di Inspector
            SetupProceduralAudio();
        }

        private void SetupVolumetricTractorBeamMesh()
        {
            if (tractorBeamVisual == null) return;

            // Buat mesh kerucut terpancung (frustum cone) prosedural
            MeshFilter mf = tractorBeamVisual.GetComponent<MeshFilter>();
            if (mf == null) mf = tractorBeamVisual.AddComponent<MeshFilter>();
            mf.sharedMesh = CreateTractorBeamConeMesh(topRadius: 0.85f, bottomRadius: 5.5f, height: hoverHeight, segments: 36);

            // Atur posisi dan skala transform agar kerucut membentang sempurna dari Y=hoverHeight ke Y=0
            tractorBeamVisual.transform.localPosition = Vector3.zero;
            tractorBeamVisual.transform.localRotation = Quaternion.identity;
            tractorBeamVisual.transform.localScale = Vector3.one;

            // Muat dan pasang material Volumetric Tractor Beam
            MeshRenderer mr = tractorBeamVisual.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                var customMat = Resources.Load<Material>("Mat_Ufo_VolumetricTractorBeam");
                if (customMat == null)
                {
                    #if UNITY_EDITOR
                    customMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter3/Mat_Ufo_VolumetricTractorBeam.mat");
                    #endif
                }

                if (customMat != null)
                {
                    mr.sharedMaterial = customMat;
                }
            }
        }

        /// <summary>
        /// Membuat mesh kerucut terpancung (frustum cone) dengan UV vertikal dan radial normals
        /// untuk menghasilkan tampilan cahaya volumetrik yang memancar ke bawah.
        /// </summary>
        public static Mesh CreateTractorBeamConeMesh(float topRadius = 0.85f, float bottomRadius = 5.5f, float height = 11.0f, int segments = 36)
        {
            Mesh mesh = new Mesh { name = "ProceduralVolumetricCone" };
            int vertCount = (segments + 1) * 2;
            Vector3[] vertices = new Vector3[vertCount];
            Vector3[] normals = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] triangles = new int[segments * 6];

            float angleStep = (2f * Mathf.PI) / segments;

            for (int i = 0; i <= segments; i++)
            {
                float angle = i * angleStep;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                Vector3 sideNormal = new Vector3(cos, (topRadius - bottomRadius) / height, sin).normalized;

                // Lingkaran atas (puncak kerucut dekat emitter UFO di Y = height)
                vertices[i] = new Vector3(cos * topRadius, height, sin * topRadius);
                normals[i] = sideNormal;
                uvs[i] = new Vector2((float)i / segments, 1.0f);

                // Lingkaran bawah (dasar kerucut menyentuh rumput di Y = 0)
                int bIdx = i + segments + 1;
                vertices[bIdx] = new Vector3(cos * bottomRadius, 0f, sin * bottomRadius);
                normals[bIdx] = sideNormal;
                uvs[bIdx] = new Vector2((float)i / segments, 0.0f);
            }

            int triIdx = 0;
            for (int i = 0; i < segments; i++)
            {
                int top1 = i;
                int top2 = i + 1;
                int bot1 = i + segments + 1;
                int bot2 = i + segments + 2;

                triangles[triIdx++] = top1;
                triangles[triIdx++] = bot1;
                triangles[triIdx++] = top2;

                triangles[triIdx++] = top2;
                triangles[triIdx++] = bot1;
                triangles[triIdx++] = bot2;
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void SetupProceduralAudio()
        {
            if (audioSource == null) return;

            if (ufoHumSound == null)
            {
                // Synth UFO hum hangat frekuensi 110Hz dengan modulasi vibrato halus
                ufoHumSound = CreateProceduralAudioClip("UfoHumProcedural", 2.0f, t =>
                {
                    float vibrato = Mathf.Sin(2f * Mathf.PI * 1.5f * t) * 4f;
                    float freq = 110f + vibrato;
                    float sine1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                    float sine2 = Mathf.Sin(2f * Mathf.PI * (freq * 2f) * t) * 0.3f;
                    return (sine1 + sine2) * 0.45f;
                });
            }

            if (abductionBeamSound == null)
            {
                // Resonant tractor beam sweep
                abductionBeamSound = CreateProceduralAudioClip("TractorBeamSweep", 3.0f, t =>
                {
                    float freq = Mathf.Lerp(220f, 660f, t / 3.0f);
                    float tremolo = (Mathf.Sin(2f * Mathf.PI * 12f * t) * 0.5f + 0.5f);
                    float sine = Mathf.Sin(2f * Mathf.PI * freq * t);
                    return sine * tremolo * 0.5f;
                });
            }
        }

        private static AudioClip CreateProceduralAudioClip(string name, float durationSeconds, Func<float, float> sampleFunc)
        {
            int sampleRate = 22050;
            int totalSamples = Mathf.FloorToInt(sampleRate * durationSeconds);
            float[] samples = new float[totalSamples];
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                samples[i] = sampleFunc(t);
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Update()
        {
            // 1. Putar cincin lampu UFO
            if (ringLightsPivot != null)
            {
                ringLightsPivot.Rotate(0f, ringRotateSpeed * Time.deltaTime, 0f);
            }

            // 2. State Machine Kedatangan & Hovering
            switch (_state)
            {
                case UfoSequenceState.WaitingInSky:
                    CheckPlayerOutsideField();
                    break;

                case UfoSequenceState.Hovering:
                    ApplyHoverBobbing();
                    CheckPlayerInBeamRadius();
                    break;
            }
        }

        private void ApplyHoverBobbing()
        {
            if (ufoSaucerRoot != null)
            {
                float yOffset = Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
                ufoSaucerRoot.localPosition = _ufoHoverLocalPos + Vector3.up * yOffset;
            }
        }

        private void CheckPlayerOutsideField()
        {
            var players = RuntimeEntityRegistry.GetPlayers();
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;

                Vector3 pos = p.transform.position;
                if (pos.z >= triggerMinZ && pos.z <= triggerMaxZ && Mathf.Abs(pos.x) <= triggerMaxAbsX)
                {
                    TriggerArrival();
                    break;
                }
            }
        }

        private void CheckPlayerInBeamRadius()
        {
            var players = RuntimeEntityRegistry.GetPlayers();
            Vector3 beamCenter = transform.position;

            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;

                Vector3 diff = p.transform.position - beamCenter;
                float horizDist = Mathf.Sqrt(diff.x * diff.x + diff.z * diff.z);

                // Jika pemain mendekati lingkaran cahaya di rumput (radius < 5.8m)
                if (horizDist <= 5.8f && p.transform.position.y <= hoverHeight)
                {
                    StartAbductionSequence();
                    break;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_state != UfoSequenceState.Hovering) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                StartAbductionSequence();
            }
        }

        public void TriggerArrival()
        {
            if (_state != UfoSequenceState.WaitingInSky) return;
            StartCoroutine(ArrivalRoutine());
        }

        private IEnumerator ArrivalRoutine()
        {
            _state = UfoSequenceState.Descending;
            Debug.Log("<color=cyan>[UFO]</color> Pemain tiba di Outside Grass Field! UFO turun dari langit...");

            if (audioSource != null && ufoHumSound != null)
            {
                audioSource.clip = ufoHumSound;
                audioSource.loop = true;
                audioSource.volume = 0f;
                audioSource.Play();
            }

            float elapsed = 0f;
            while (elapsed < arrivalDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / arrivalDuration);

                // Smooth deceleration curve (Cubic Ease-Out)
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                if (ufoSaucerRoot != null)
                {
                    ufoSaucerRoot.localPosition = Vector3.Lerp(_ufoSkyLocalPos, _ufoHoverLocalPos, ease);

                    // Dynamic saucer banking/tilt saat meluncur turun
                    float tilt = Mathf.Sin(t * Mathf.PI) * 5f;
                    ufoSaucerRoot.localRotation = Quaternion.Euler(tilt, 0f, -tilt * 0.5f);
                }

                if (audioSource != null)
                {
                    audioSource.volume = Mathf.Clamp01(t * 0.9f);
                }

                yield return null;
            }

            if (ufoSaucerRoot != null)
            {
                ufoSaucerRoot.localPosition = _ufoHoverLocalPos;
                ufoSaucerRoot.localRotation = Quaternion.identity;
            }

            // Transisi ke status Hovering
            _state = UfoSequenceState.Hovering;

            // Sedikit jeda dramatis sebelum menyalakan berkas traktor
            yield return new WaitForSeconds(0.4f);

            // Nyalakan Volumetric Tractor Beam & Spotlight
            ActivateVolumetricBeam();
        }

        private void ActivateVolumetricBeam()
        {
            if (tractorBeamVisual != null)
            {
                tractorBeamVisual.SetActive(true);
            }

            if (beamSpotlight != null)
            {
                beamSpotlight.enabled = true;
                beamSpotlight.color = new Color(0.2f, 0.95f, 1.0f);
                beamSpotlight.intensity = 8.0f;
            }

            if (audioSource != null && abductionBeamSound != null)
            {
                audioSource.PlayOneShot(abductionBeamSound, 0.85f);
            }

            Debug.Log("<color=cyan>[UFO]</color> Volumetric Tractor Beam AKTIF! Menerangi area rumput.");
        }

        public void StartAbductionSequence()
        {
            if (_state == UfoSequenceState.Abducting || _state == UfoSequenceState.Complete) return;
            StartCoroutine(AbductionRoutine());
        }

        private IEnumerator AbductionRoutine()
        {
            _state = UfoSequenceState.Abducting;
            Debug.Log("<color=cyan>[UFO]</color> Memulai abduksi: Mengangkat pemain secara perlahan dan fade out...");

            // Kumpulkan semua pemain di scene
            _playersInBeam.Clear();
            var allPlayers = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in allPlayers)
            {
                if (p != null && p.activeInHierarchy)
                {
                    _playersInBeam.Add(p);
                }
            }

            // Kunci input dan atur Rigidbody pemain ke mode melayang
            foreach (var p in _playersInBeam)
            {
                if (p == null) continue;

                var bpc = p.GetComponent<BasePlayerController>();
                if (bpc != null) bpc.enabled = false;

                var rb = p.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.useGravity = false;
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }

            Vector3 beamCenter = transform.position;
            float elapsed = 0f;
            float fadeStartTime = Mathf.Max(0.5f, levitateDuration - fadeDuration);

            // Pengangkatan perlahan (Slow Levitation)
            while (elapsed < levitateDuration)
            {
                elapsed += Time.deltaTime;
                float upwardStep = levitateSpeed * Time.deltaTime;

                foreach (var p in _playersInBeam)
                {
                    if (p == null) continue;

                    Vector3 currentPos = p.transform.position;

                    // 1. Naik ke atas secara perlahan dan konsisten (Slow Levitation)
                    float newY = currentPos.y + upwardStep;

                    // 2. Tarik perlahan ke pusat sumbu berkas cahaya XZ
                    Vector2 curXZ = new Vector2(currentPos.x, currentPos.z);
                    Vector2 centerXZ = new Vector2(beamCenter.x, beamCenter.z);
                    Vector2 newXZ = Vector2.MoveTowards(curXZ, centerXZ, 2.0f * Time.deltaTime);

                    p.transform.position = new Vector3(newXZ.x, newY, newXZ.y);

                    // 3. Putaran melayang santai (Zero-G Float)
                    p.transform.Rotate(Vector3.up, 25f * Time.deltaTime, Space.World);
                }

                // 3. Fade Out perlahan di separuh akhir pengangkatan
                if (elapsed >= fadeStartTime)
                {
                    float fadeElapsed = elapsed - fadeStartTime;
                    _fadeAlpha = Mathf.Clamp01(fadeElapsed / fadeDuration);
                }

                yield return null;
            }

            _fadeAlpha = 1.0f;
            _state = UfoSequenceState.Complete;

            Debug.Log($"<color=cyan>[UFO]</color> Abduksi selesai! Menyimpan progres Chapter 4 dan memuat scene '{targetSceneName}'...");
            yield return new WaitForSeconds(0.4f);

            // Simpan checkpoint awal Chapter 4
            string resolvedScene = SceneTransitionTrigger.ResolveNextSceneName(targetSceneName);
            SaveService.SaveCheckpoint(resolvedScene, 0);

            if (Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                PolyAndOlly.UI.LoadingScreenController.LoadScene(resolvedScene, onlyChapters1To4: true, startOpaque: true);
                _fadeAlpha = 0f;
            }
            else
            {
                Debug.LogWarning($"<color=yellow>[UFO]</color> Scene '{targetSceneName}' belum dapat dimuat via nama, mencoba build index 4.");
                PolyAndOlly.UI.LoadingScreenController.LoadScene(4, startOpaque: true);
                _fadeAlpha = 0f;
            }
        }

        private void OnDestroy()
        {
            if (_fadeTexture != null)
            {
                Destroy(_fadeTexture);
                _fadeTexture = null;
            }
        }

        private void OnGUI()
        {
            if (_fadeAlpha > 0f)
            {
                if (_fadeTexture == null)
                {
                    _fadeTexture = new Texture2D(1, 1);
                    _fadeTexture.SetPixel(0, 0, Color.black);
                    _fadeTexture.Apply();
                }

                GUI.depth = -99999;
                GUI.color = new Color(0f, 0f, 0f, _fadeAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _fadeTexture);

                string banner = SceneTransitionTrigger.GetBannerTextForScene(targetSceneName);
                if (_fadeAlpha > 0.25f && !string.IsNullOrEmpty(banner))
                {
                    if (_bannerLabelStyle == null)
                    {
                        _bannerLabelStyle = new GUIStyle(GUI.skin.label)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontStyle = FontStyle.Bold
                        };
                    }
                    _bannerLabelStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.045f), 22, 42);
                    _bannerLabelStyle.normal.textColor = new Color(0.2f, 1f, 0.85f, Mathf.Clamp01((_fadeAlpha - 0.25f) / 0.75f));
                    GUI.Label(new Rect(0, 0, Screen.width, Screen.height), banner, _bannerLabelStyle);
                }
            }
        }
    }
}
