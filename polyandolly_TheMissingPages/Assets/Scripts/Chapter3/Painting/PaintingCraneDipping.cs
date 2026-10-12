using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.Painting
{
    /// <summary>
    /// Pengendali derek celup cat (Immersion Dipping Crane) dan derek pemindah ke truk (Truck Loading Crane).
    /// - Menerima rumah yang nyempulung langsung dari ujung conveyor lurus ke dalam kolam cat.
    /// - Mengubah warna material rumah menjadi cat indah mengkilap.
    /// - Menggerakkan crane overhead untuk mengangkat rumah dari kolam cat dan menaruhnya ke bak truk.
    /// - Membuka pintu garasi pabrik untuk transisi ke area berikutnya.
    /// </summary>
    public class PaintingCraneDipping : MonoBehaviour
    {
        [Header("Targets & Positions")]
        [SerializeField] private Transform houseTransform;
        [SerializeField] private Transform insidePoolPosition;
        [SerializeField] private Transform truckCargoBedPosition;
        [SerializeField] private Transform truckTransform;

        [Header("Crane Mechanism")]
        [SerializeField] private Transform craneTrolley;
        [SerializeField] private Transform craneSpreader;
        [SerializeField] private LineRenderer[] hoistCables;

        [Header("Paint Colors")]
        [SerializeField] private Color paintedWallColor = new Color(0.2f, 0.55f, 0.85f); // Sky blue
        [SerializeField] private Color paintedRoofColor = new Color(0.95f, 0.65f, 0.15f); // Golden yellow
        [SerializeField] private Color paintedDoorColor = new Color(0.45f, 0.25f, 0.1f);  // Polished mahogany

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip craneMoveSound;
        [SerializeField] private AudioClip splashSound;
        [SerializeField] private AudioClip clawAttachSound;
        [SerializeField] private AudioClip completionChime;

        [Header("Events")]
        public UnityEvent OnPaintingCompleted;
        public UnityEvent OnHouseLoadedOnTruck;

        private bool _isDipped = false;

        private void OnEnable()
        {
            var pool = FindAnyObjectByType<PaintPoolWaterRise>();
            if (pool != null) pool.OnPaintPoolFilled.AddListener(StartDippingSequence);
        }

        private void OnDisable()
        {
            var pool = FindAnyObjectByType<PaintPoolWaterRise>();
            if (pool != null) pool.OnPaintPoolFilled.RemoveListener(StartDippingSequence);
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            UpdateHoistCables();
        }

        private void UpdateHoistCables()
        {
            if (hoistCables == null || craneTrolley == null || craneSpreader == null) return;
            Vector3 tPos = craneTrolley.position;
            Vector3 sPos = craneSpreader.position;

            Vector3[] offsets = new Vector3[] {
                new Vector3(-1.2f, 0f, -1.2f),
                new Vector3(1.2f, 0f, -1.2f),
                new Vector3(-1.2f, 0f, 1.2f),
                new Vector3(1.2f, 0f, 1.2f)
            };

            for (int i = 0; i < hoistCables.Length; i++)
            {
                if (hoistCables[i] == null) continue;
                Vector3 off = (i < offsets.Length) ? offsets[i] : Vector3.zero;
                hoistCables[i].positionCount = 2;
                hoistCables[i].SetPosition(0, tPos + off);
                hoistCables[i].SetPosition(1, sPos + off);
            }
        }

        public void StartDippingSequence()
        {
            if (_isDipped) return;
            if (houseTransform == null)
            {
                var hObj = GameObject.Find("House_Structure");
                if (hObj != null) houseTransform = hObj.transform;
            }
            TriggerHousePlunge(houseTransform != null ? houseTransform.gameObject : null);
        }

        /// <summary>
        /// Dipanggil otomatis saat rumah tiba di ujung conveyor lurus:
        /// Rumah langsung nyempulung ke kolam cat, dicat, lalu diangkat crane ke truk!
        /// </summary>
        public void TriggerHousePlunge(GameObject house)
        {
            if (_isDipped) return;
            if (house != null) houseTransform = house.transform;
            StartCoroutine(PlungeAndCraneToTruckRoutine());
        }

        private IEnumerator PlungeAndCraneToTruckRoutine()
        {
            _isDipped = true;

            if (houseTransform == null)
            {
                var hObj = GameObject.Find("House_Structure");
                if (hObj != null) houseTransform = hObj.transform;
            }

            if (houseTransform == null)
            {
                Debug.LogWarning("[PaintingCraneDipping] House_Structure tidak ditemukan!");
                yield break;
            }

            Debug.Log("[PaintingCraneDipping] RUMAH MENCAPAI UJUNG CONVEYOR LURUS! MEMULAI AKSI NYEMPULUNG...");

            Vector3 poolCenter = insidePoolPosition != null ? insidePoolPosition.position : new Vector3(0f, -0.1f, 142f);
            Vector3 conveyorLip = houseTransform.position;
            Vector3 splashPoint = new Vector3(poolCenter.x, -0.1f, poolCenter.z);

            // =========================================================================
            // TAHAP 1: NYEMPULUNG KE DALAM KOLAM CAT LANGSUNG DARI CONVEYOR LURUS
            // =========================================================================
            float elapsed = 0f;
            float plungeDur = 0.5f;
            Quaternion tiltForward = Quaternion.Euler(22f, 0f, 0f);

            while (elapsed < plungeDur)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / plungeDur;

                // Lintasan parabola melengkung dari ujung conveyor ke kolam
                Vector3 p = Vector3.Lerp(conveyorLip, splashPoint, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 0.75f;

                houseTransform.position = p;
                houseTransform.rotation = Quaternion.Slerp(Quaternion.identity, tiltForward, t);
                yield return null;
            }

            houseTransform.position = splashPoint;
            houseTransform.rotation = Quaternion.identity;

            // Efek Cipratan Cat ("KABYURRR!")
            PlaySplashSoundEffect();
            SpawnPaintSplashVFX(splashPoint);

            // Pastikan cairan cat kolam terisi
            var poolWater = FindAnyObjectByType<PaintPoolWaterRise>();
            if (poolWater != null && !poolWater.IsFull)
            {
                poolWater.StartFillingPool();
            }

            // Efek Apung Bobbing
            elapsed = 0f;
            float bobDur = 1.4f;
            Vector3 restPos = new Vector3(poolCenter.x, 0.2f, poolCenter.z);

            while (elapsed < bobDur)
            {
                elapsed += Time.deltaTime;
                float decay = Mathf.Exp(-elapsed * 2.5f);
                float wave = Mathf.Sin(elapsed * 10f) * 0.4f * decay;

                houseTransform.position = new Vector3(restPos.x, restPos.y + wave, restPos.z);
                yield return null;
            }
            houseTransform.position = restPos;

            // Transformasi Warna Cat (Sky blue walls, Gold roof, Mahogany door, White windows)
            ApplyPaintMaterials();
            Debug.Log("[PaintingCraneDipping] RUMAH SELESAI DICAT! CRANE BERSIAP MENGAMBIL RUMAH MENUJU TRUK...");

            yield return new WaitForSeconds(0.6f);

            // =========================================================================
            // TAHAP 2: CRANE TURUN MENGAMBIL RUMAH DARI KOLAM CAT
            // =========================================================================
            PlaySound(craneMoveSound);

            // 1. Pastikan Trolley Crane berada tepat di atas kolam (X = poolCenter.x)
            if (craneTrolley != null)
            {
                Vector3 tPos = craneTrolley.position;
                tPos.x = poolCenter.x;
                craneTrolley.position = tPos;
            }

            // 2. Turunkan Spreader Crane ke atas rumah di kolam
            if (craneSpreader != null)
            {
                Vector3 sStart = craneSpreader.position;
                Vector3 sTarget = new Vector3(poolCenter.x, 1.4f, poolCenter.z);
                elapsed = 0f;
                float lowerDur = 1.6f;

                while (elapsed < lowerDur)
                {
                    elapsed += Time.deltaTime;
                    craneSpreader.position = Vector3.Lerp(sStart, sTarget, Mathf.SmoothStep(0f, 1f, elapsed / lowerDur));
                    yield return null;
                }
                craneSpreader.position = sTarget;
            }

            PlaySound(clawAttachSound);
            yield return new WaitForSeconds(0.4f);

            // Pasang rumah sebagai anak dari craneSpreader
            houseTransform.SetParent(craneSpreader, true);

            // =========================================================================
            // TAHAP 3: CRANE MENGANGKAT RUMAH TINGGI-TINGGI KE ATAS
            // =========================================================================
            PlaySound(craneMoveSound);
            if (craneSpreader != null)
            {
                Vector3 sStart = craneSpreader.position;
                Vector3 sHigh = new Vector3(poolCenter.x, 6.2f, poolCenter.z);
                elapsed = 0f;
                float hoistDur = 1.8f;

                while (elapsed < hoistDur)
                {
                    elapsed += Time.deltaTime;
                    craneSpreader.position = Vector3.Lerp(sStart, sHigh, Mathf.SmoothStep(0f, 1f, elapsed / hoistDur));
                    yield return null;
                }
                craneSpreader.position = sHigh;
            }

            yield return new WaitForSeconds(0.3f);

            // =========================================================================
            // TAHAP 4: TROLLEY CRANE BERGESER KE SAMPING MENUJU BAK TRUK
            // =========================================================================
            Vector3 truckDockPos = truckCargoBedPosition != null ? truckCargoBedPosition.position : new Vector3(-7.5f, 1.2f, poolCenter.z);

            PlaySound(craneMoveSound);
            if (craneTrolley != null)
            {
                Vector3 tStart = craneTrolley.position;
                Vector3 tTarget = new Vector3(truckDockPos.x, tStart.y, truckDockPos.z);
                elapsed = 0f;
                float traverseDur = 2.0f;

                while (elapsed < traverseDur)
                {
                    elapsed += Time.deltaTime;
                    craneTrolley.position = Vector3.Lerp(tStart, tTarget, Mathf.SmoothStep(0f, 1f, elapsed / traverseDur));
                    if (craneSpreader != null)
                    {
                        Vector3 sCur = craneSpreader.position;
                        sCur.x = craneTrolley.position.x;
                        sCur.z = craneTrolley.position.z;
                        craneSpreader.position = sCur;
                    }
                    yield return null;
                }
                craneTrolley.position = tTarget;
            }

            yield return new WaitForSeconds(0.3f);

            // =========================================================================
            // TAHAP 5: CRANE MENURUNKAN RUMAH SECARA RAPI KE ATAS BAK TRUK
            // =========================================================================
            PlaySound(craneMoveSound);
            if (craneSpreader != null)
            {
                Vector3 sStart = craneSpreader.position;
                Vector3 sDrop = new Vector3(truckDockPos.x, truckDockPos.y + 0.9f, truckDockPos.z);
                elapsed = 0f;
                float dropDur = 1.6f;

                while (elapsed < dropDur)
                {
                    elapsed += Time.deltaTime;
                    craneSpreader.position = Vector3.Lerp(sStart, sDrop, Mathf.SmoothStep(0f, 1f, elapsed / dropDur));
                    yield return null;
                }
                craneSpreader.position = sDrop;
            }

            // Lepas kait crane: rumah sekarang ditaruh permanen di atas truk
            houseTransform.SetParent(truckTransform != null ? truckTransform : (truckCargoBedPosition != null ? truckCargoBedPosition : null), true);
            houseTransform.position = truckDockPos;

            PlaySound(clawAttachSound);
            Debug.Log("[PaintingCraneDipping] RUMAH BERHASIL DIMUAT KE ATAS BAK TRUK DENGAN SEMPURNA!");
            OnHouseLoadedOnTruck?.Invoke();

            yield return new WaitForSeconds(0.5f);

            // 6. Angkat kembali spreader crane ke atas
            if (craneSpreader != null)
            {
                Vector3 sStart = craneSpreader.position;
                Vector3 sPark = new Vector3(truckDockPos.x, 6.5f, truckDockPos.z);
                elapsed = 0f;
                float retDur = 1.2f;

                while (elapsed < retDur)
                {
                    elapsed += Time.deltaTime;
                    craneSpreader.position = Vector3.Lerp(sStart, sPark, Mathf.SmoothStep(0f, 1f, elapsed / retDur));
                    yield return null;
                }
                craneSpreader.position = sPark;
            }

            // Suara kemenangan & buka pintu garasi keluar pabrik!
            PlaySound(completionChime);
            OnPaintingCompleted?.Invoke();
        }

        private void PlaySplashSoundEffect()
        {
            if (splashSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(splashSound);
            }
            else if (audioSource != null)
            {
                var clip = AudioClip.Create("ProceduralSplash", 22050, 1, 22050, false);
                float[] data = new float[22050];
                var rand = new System.Random(42);
                for (int i = 0; i < data.Length; i++)
                {
                    float t = (float)i / data.Length;
                    float env = Mathf.Exp(-t * 6f);
                    float noise = ((float)rand.NextDouble() * 2f - 1f) * 0.7f;
                    float lowHum = Mathf.Sin(2f * Mathf.PI * (80f - t * 40f) * t) * 0.5f;
                    data[i] = (noise + lowHum) * env;
                }
                clip.SetData(data, 0);
                audioSource.PlayOneShot(clip, 0.9f);
            }
        }

        private void SpawnPaintSplashVFX(Vector3 pos)
        {
            var splashContainer = new GameObject("PaintSplash_Burst");
            splashContainer.transform.position = pos;

            var litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var splashMat = new Material(litShader);
            splashMat.color = new Color(0.15f, 0.7f, 0.95f, 0.95f);
            if (splashMat.HasProperty("_Smoothness")) splashMat.SetFloat("_Smoothness", 0.8f);

            for (int i = 0; i < 14; i++)
            {
                var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drop.name = "PaintDroplet_" + i;
                drop.transform.SetParent(splashContainer.transform);
                drop.transform.position = pos + Vector3.up * 0.3f;
                drop.transform.localScale = Vector3.one * Random.Range(0.2f, 0.45f);

                var col = drop.GetComponent<Collider>();
                if (col != null) Destroy(col);

                var mr = drop.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = splashMat;

                var rb = drop.AddComponent<Rigidbody>();
                float angle = (i / 14f) * Mathf.PI * 2f;
                Vector3 burstDir = new Vector3(Mathf.Cos(angle), Random.Range(1.2f, 2.2f), Mathf.Sin(angle)).normalized;
                rb.linearVelocity = burstDir * Random.Range(4f, 8f);
            }

            Destroy(splashContainer, 2.5f);
        }

        private void ApplyPaintMaterials()
        {
            if (houseTransform == null) return;

            var renderers = houseTransform.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                if (r == null) continue;
                string n = r.gameObject.name.ToLower();

                if (n.Contains("roof") || n.Contains("prism"))
                {
                    r.material.color = paintedRoofColor;
                }
                else if (n.Contains("door"))
                {
                    r.material.color = paintedDoorColor;
                }
                else if (n.Contains("window"))
                {
                    r.material.color = Color.white;
                }
                else
                {
                    r.material.color = paintedWallColor;
                }
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
