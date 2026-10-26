using System.Collections;
using UnityEngine;
using Chapter1.Common;

namespace Chapter2.ScarecrowBoss
{
    /// <summary>
    /// Proyektil rudal balistik yang ditembakkan dari ransel Orang-orangan Sawah.
    /// Meluncur melesat ke atas, berbelok mulus di puncak, lalu menukik tajam (diving)
    /// dengan akselerasi penuh ke titik target tanah.
    /// Dilengkapi indikator bahaya merah berdenyut (scale besar-kecil) di tanah sebagai petanda visual murni.
    /// </summary>
    public class ScarecrowMissile : MonoBehaviour
    {
        [Header("Flight Settings")]
        [SerializeField] private float flightDuration = 2.2f;
        [SerializeField] private float arcPeakHeight = 15f;
        [SerializeField] private float explosionRadius = 3.5f;

        [Header("Visuals & Audio")]
        [SerializeField] private GameObject dangerIndicatorPrefab;
        [SerializeField] private GameObject explosionEffectPrefab;
        [SerializeField] private AudioClip launchSound;
        [SerializeField] private AudioClip explosionSound;

        [Header("Ground Telegraph Settings")]
        [SerializeField] private float indicatorPulseSpeed = 3f;
        [SerializeField] private float indicatorPulseAmount = 0.15f;

        // Titik kontrol Bézier kubik untuk trajektori roket balistik realistis
        private Vector3 _p0;
        private Vector3 _p1;
        private Vector3 _p2;
        private Vector3 _p3;

        private GameObject _activeIndicator;
        private bool _isLaunched;
        private float _elapsedTime;
        private float _indicatorPhase;

        public void Launch(Vector3 startPos, Vector3 targetGroundPos, float duration = 2.2f)
        {
            flightDuration = Mathf.Max(duration, 0.5f);
            _elapsedTime = 0f;
            _indicatorPhase = 0f;
            _isLaunched = true;
            transform.position = startPos;

            // Pastikan model visual rudal terarah sempurna (+Z ke depan) dan berekor api
            SetupMissileVisuals();

            // Hitung kurva balistik roket (P0: backpack, P1: launch booster, P2: apex over target, P3: ground)
            Vector3 toTarget = targetGroundPos - startPos;
            Vector3 horizDir = new Vector3(toTarget.x, 0f, toTarget.z);
            float horizDist = horizDir.magnitude;
            Vector3 horizNorm = horizDist > 0.001f ? (horizDir / horizDist) : Vector3.forward;

            _p0 = startPos;
            // P1: Dorongan dorong peluncuran roket ke atas (curam ~70 derajat)
            float launchBoost = Mathf.Max(arcPeakHeight * 0.75f, 10f);
            _p1 = startPos + Vector3.up * launchBoost + horizNorm * Mathf.Clamp(horizDist * 0.15f, 1f, 3.5f);

            // P2: Puncak di atas area target untuk persiapan menukik curam (diving)
            float apexBoost = Mathf.Max(arcPeakHeight, 13f);
            _p2 = targetGroundPos + Vector3.up * apexBoost + horizNorm * Mathf.Clamp(horizDist * 0.05f, 0.5f, 2f);

            // P3: Titik benturan tanah target
            _p3 = targetGroundPos;

            // Orientasikan moncong roket langsung menghadap ke atas mengikuti vektor peluncuran
            Vector3 initialTangent = (_p1 - _p0).normalized;
            if (initialTangent != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(initialTangent);
            }

            // Suara peluncuran jika ada
            if (launchSound != null)
            {
                AudioSource.PlayClipAtPoint(launchSound, startPos, 0.8f);
            }

            // Buat indikator tanda bahaya merah di tanah (murni sebagai petanda visual, berdenyut besar-kecil)
            SpawnGroundDangerIndicator(targetGroundPos);

            // Abaikan benturan dengan amunisi batu ketapel agar batu tidak terlempar/terganggu
            var boulders = Object.FindObjectsByType<Catapult.CatapultBoulder>(FindObjectsInactive.Exclude);
            var myCols = GetComponentsInChildren<Collider>();
            foreach (var b in boulders)
            {
                if (b == null) continue;
                var bCols = b.GetComponentsInChildren<Collider>();
                foreach (var mc in myCols)
                {
                    foreach (var bc in bCols)
                    {
                        if (mc != null && bc != null) Physics.IgnoreCollision(mc, bc, true);
                    }
                }
            }
        }

        private void SetupMissileVisuals()
        {
            // Bersihkan mesh filter / renderer lama pada root jika berasal dari primitive silinder
            var oldCol = GetComponent<Collider>();
            if (oldCol != null) Destroy(oldCol);

            var oldMesh = GetComponent<MeshFilter>();
            if (oldMesh != null) Destroy(oldMesh);

            var oldRend = GetComponent<MeshRenderer>();
            if (oldRend != null) Destroy(oldRend);

            if (transform.Find("MissileVisual") != null) return;

            // Buat child visual model roket terarah rapi sepanjang sumbu +Z
            GameObject visual = new GameObject("MissileVisual");
            visual.transform.SetParent(transform, false);

            // 1. Badan Roket (Fuselage): Silinder dirotasi 90 derajat pada sumbu X agar moncongnya menghadap sumbu Z
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.SetParent(visual.transform, false);
            var colB = body.GetComponent<Collider>();
            if (colB != null) Destroy(colB);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.35f, 0.65f, 0.35f); // diameter 0.35m, panjang ~1.3m
            var rendB = body.GetComponent<Renderer>();
            if (rendB != null)
            {
                rendB.material.color = new Color(0.85f, 0.18f, 0.12f); // Warna merah rudal
            }

            // 2. Moncong Roket (Nose Cone): Ujung peluru di bagian depan (+Z)
            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nose.name = "NoseCone";
            nose.transform.SetParent(visual.transform, false);
            var colN = nose.GetComponent<Collider>();
            if (colN != null) Destroy(colN);
            nose.transform.localPosition = new Vector3(0f, 0f, 0.65f);
            nose.transform.localScale = new Vector3(0.34f, 0.34f, 0.6f);
            var rendN = nose.GetComponent<Renderer>();
            if (rendN != null)
            {
                rendN.material.color = new Color(0.2f, 0.22f, 0.25f); // Ujung logam gelap
            }

            // 3. Sirip Ekor (Tail Fins): 4 sirip di bagian belakang (-Z)
            for (int i = 0; i < 4; i++)
            {
                GameObject fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fin.name = "Fin_" + i;
                fin.transform.SetParent(visual.transform, false);
                var colF = fin.GetComponent<Collider>();
                if (colF != null) Destroy(colF);
                fin.transform.localPosition = new Vector3(0f, 0f, -0.55f);
                fin.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                fin.transform.localScale = new Vector3(0.04f, 0.85f, 0.28f);
                var rendF = fin.GetComponent<Renderer>();
                if (rendF != null)
                {
                    rendF.material.color = new Color(0.25f, 0.25f, 0.28f);
                }
            }

            // 4. Nozel Mesin & Asap/Api Trail (TrailRenderer) di bagian belakang (-Z)
            GameObject nozzle = new GameObject("EngineNozzle");
            nozzle.transform.SetParent(visual.transform, false);
            nozzle.transform.localPosition = new Vector3(0f, 0f, -0.65f);

            var trail = nozzle.AddComponent<TrailRenderer>();
            trail.time = 0.5f;
            trail.startWidth = 0.4f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.08f;

            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Particles/Standard Unlit");
            if (shader != null)
            {
                trail.material = new Material(shader);
            }

            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(new Color(1f, 0.8f, 0.2f), 0f),
                    new GradientColorKey(new Color(1f, 0.3f, 0.05f), 0.3f),
                    new GradientColorKey(new Color(0.4f, 0.4f, 0.4f), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.9f, 0f),
                    new GradientAlphaKey(0.6f, 0.4f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            trail.colorGradient = grad;

            // Trigger collider pada root untuk deteksi overlap jika diperlukan
            var trigger = gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.4f;
        }

        private void SpawnGroundDangerIndicator(Vector3 targetGroundPos)
        {
            if (dangerIndicatorPrefab != null)
            {
                _activeIndicator = Instantiate(dangerIndicatorPrefab, targetGroundPos + Vector3.up * 0.03f, Quaternion.identity);
                return;
            }

            // Buat indikator tanda bahaya merah di tanah (murni sebagai petanda visual, tanpa collider)
            _activeIndicator = new GameObject("Missile_DangerMarker");
            _activeIndicator.transform.position = targetGroundPos + Vector3.up * 0.03f;

            // Lingkaran luar (transparan merah menyala)
            GameObject outerDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outerDisc.name = "WarningCircleOuter";
            outerDisc.transform.SetParent(_activeIndicator.transform, false);
            var colOuter = outerDisc.GetComponent<Collider>();
            if (colOuter != null) Destroy(colOuter);

            outerDisc.transform.localScale = new Vector3(explosionRadius * 2f, 0.005f, explosionRadius * 2f);
            var rendOuter = outerDisc.GetComponent<Renderer>();
            if (rendOuter != null)
            {
                var s = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default") ?? Shader.Find("Standard");
                var mat = new Material(s);
                mat.color = new Color(1f, 0.12f, 0.12f, 0.38f);
                rendOuter.material = mat;
                rendOuter.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendOuter.receiveShadows = false;
            }

            // Titik target inti tengah (core bullseye)
            GameObject coreDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coreDisc.name = "WarningCircleCore";
            coreDisc.transform.SetParent(_activeIndicator.transform, false);
            var colCore = coreDisc.GetComponent<Collider>();
            if (colCore != null) Destroy(colCore);

            coreDisc.transform.localPosition = new Vector3(0f, 0.003f, 0f);
            coreDisc.transform.localScale = new Vector3(explosionRadius * 0.65f, 0.005f, explosionRadius * 0.65f);
            var rendCore = coreDisc.GetComponent<Renderer>();
            if (rendCore != null)
            {
                var s = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default") ?? Shader.Find("Standard");
                var mat = new Material(s);
                mat.color = new Color(1f, 0.25f, 0.15f, 0.7f);
                rendCore.material = mat;
                rendCore.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendCore.receiveShadows = false;
            }
        }

        private void Update()
        {
            if (!_isLaunched) return;

            _elapsedTime += Time.deltaTime;
            float s = Mathf.Clamp01(_elapsedTime / flightDuration);

            // Kurva reparameterisasi waktu: meluncur mulus dari ransel, lalu berakselerasi cepat saat menukik ke tanah
            float u = s * (0.65f + 0.35f * s);

            // Hitung posisi lintasan kurva balistik Bézier kubik
            Vector3 currentPos = CalculateCubicBezierPoint(u, _p0, _p1, _p2, _p3);

            // Hitung arah tangen kurva untuk orientasi moncong roket yang selalu akurat dan mulus
            Vector3 tangent = CalculateCubicBezierTangent(u, _p0, _p1, _p2, _p3);
            if (tangent.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(tangent.normalized);
            }

            transform.position = currentPos;

            // Denyut skala besar-kecil indikator merah petanda bahaya di tanah hingga rudal jatuh
            if (_activeIndicator != null)
            {
                // Denyut ritmis yang tenang dan mulus (tidak bergetar / glitch)
                _indicatorPhase += Time.deltaTime * indicatorPulseSpeed;
                float pulse = 1f + indicatorPulseAmount * Mathf.Sin(_indicatorPhase);
                _activeIndicator.transform.localScale = new Vector3(pulse, 1f, pulse);
            }

            // Saat rudal menyentuh tanah / waktu tempuh selesai
            if (s >= 1.0f)
            {
                Explode();
            }
        }

        private Vector3 CalculateCubicBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            float u = 1f - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            Vector3 point = uuu * p0;
            point += 3f * uu * t * p1;
            point += 3f * u * tt * p2;
            point += ttt * p3;

            return point;
        }

        private Vector3 CalculateCubicBezierTangent(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            float u = 1f - t;
            Vector3 tangent = 3f * u * u * (p1 - p0)
                            + 6f * u * t * (p2 - p1)
                            + 3f * t * t * (p3 - p2);
            return tangent;
        }

        private void Explode()
        {
            _isLaunched = false;

            // Suara ledakan jika ada
            if (explosionSound != null)
            {
                AudioSource.PlayClipAtPoint(explosionSound, transform.position, 1f);
            }

            // Efek ledakan visual
            if (explosionEffectPrefab != null)
            {
                Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);
            }
            else
            {
                // Fallback ledakan visual: bola api mengembang cepat
                SpawnFallbackExplosionVisual(transform.position);
            }

            // Periksa pemain / objek di dalam radius ledakan
            Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (var hit in hits)
            {
                // Amunisi batu ketapel kebal dan tidak terpengaruh ledakan rudal
                if (hit.GetComponent<Catapult.CatapultBoulder>() != null) continue;

                // Cek jika mengenai player
                if (hit.CompareTag("Player") || hit.name.ToLower().Contains("player"))
                {
                    int playerNum = hit.name.Contains("2") ? 2 : 1;
                    PlayerRespawnSystem.KillAndRespawn(hit.gameObject, playerNum);
                }
            }

            // Periksa jika ledakan mengenai Catapult dengan pengendara aktif (Poly)
            var catapults = Object.FindObjectsByType<Catapult.CatapultController>(FindObjectsInactive.Exclude);
            foreach (var cat in catapults)
            {
                if (cat != null && cat.IsDriverMounted && cat.MountedPlayer != null)
                {
                    Vector3 seatPos = cat.DriverSeat != null ? cat.DriverSeat.position : cat.transform.position;
                    if (Vector3.Distance(transform.position, seatPos) <= (explosionRadius + 0.8f) ||
                        Vector3.Distance(transform.position, cat.transform.position) <= (explosionRadius + 1.2f))
                    {
                        PlayerRespawnSystem.KillAndRespawn(cat.MountedPlayer.gameObject, 1);
                    }
                }
            }

            // Hancurkan indikator tanah & rudal
            if (_activeIndicator != null)
            {
                Destroy(_activeIndicator);
                _activeIndicator = null;
            }

            Destroy(gameObject);
        }

        private void SpawnFallbackExplosionVisual(Vector3 pos)
        {
            GameObject blast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            blast.name = "MissileExplosionFX";
            blast.transform.position = pos + Vector3.up * 0.5f;
            blast.transform.localScale = Vector3.one * (explosionRadius * 1.2f);
            var col = blast.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }

            var rend = blast.GetComponent<Renderer>();
            if (rend != null)
            {
                var s = Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
                var mat = new Material(s);
                mat.color = new Color(1f, 0.45f, 0.1f, 0.75f);
                rend.material = mat;
            }

            Destroy(blast, 0.35f);
        }

        private void OnDestroy()
        {
            if (_activeIndicator != null)
            {
                Destroy(_activeIndicator);
                _activeIndicator = null;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}
