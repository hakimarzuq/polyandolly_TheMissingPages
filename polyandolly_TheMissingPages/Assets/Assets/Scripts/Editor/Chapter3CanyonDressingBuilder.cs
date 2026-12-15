#if UNITY_EDITOR
using System.Collections.Generic;
using Chapter3.Environment;
using PolyAndOlly.Audio;
using UnityEditor;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Dressing lingkungan gurun Tearaway + 10 Living Desert Canyon Props (Camp Hubs, Corner Ruins,
    /// Palms Oasis, BoneRib Fossil, Overhead Wind Bunting, StepClusters) + pasangan lentera kuningan simetris
    /// + partikel debu gurun ambient + koin tengah lane berbasis arc-length di seluruh rute 90° S-Curve.
    /// </summary>
    public static class Chapter3CanyonDressingBuilder
    {
        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/5. Rebuild Dressing & Centered Coins", priority = 25)]
        public static void RebuildDressingMenu()
        {
            RebuildDressingAndCoinsInternal(Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette());
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (sc.IsValid()) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); }
        }

        private static Dictionary<string, Material> _activePalette;
        private static readonly List<(Vector3 pos, float radius, string tag)> _occupied = new List<(Vector3, float, string)>();

        public static void RebuildDressingAndCoinsInternal(Dictionary<string, Material> palette)
        {
            _activePalette = palette;
            var old = GameObject.Find("Ch3_AridCanyon_Dressing");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Ch3_AridCanyon_Dressing").transform;

            var lanterns = new GameObject("SymmetricLanternPairs").transform; lanterns.SetParent(root, false);
            var foliage = new GameObject("DesertFoliageAndRuins").transform; foliage.SetParent(root, false);
            var living = new GameObject("LivingDesertProps").transform; living.SetParent(root, false);
            var dust = new GameObject("AmbientDesertDust").transform; dust.SetParent(root, false);
            var coins = new GameObject("CenteredCoinTrails").transform; coins.SetParent(root, false);

            SeedOccupancyRegistry();

            var rng = new System.Random(3033);
            Material coinMat = palette.TryGetValue("Mat_Ch3_CoinGold", out var cm) ? cm : null;

            // 1. Gerbang batu RuinedArch_Gateway pada segmen datar lebar (berbasis arc-length rute diperpanjang)
            BuildWaveGateway(foliage, "Gateway_Z0_Intro", Chapter3LaneSymmetry.Z0Ctrl, 22f, 5.2f, palette);
            BuildWaveGateway(foliage, "Gateway_Z0_Overlook", Chapter3LaneSymmetry.Z0Ctrl, 212f, 5.6f, palette);
            BuildWaveGateway(foliage, "Gateway_Adv1_Mid", Chapter3LaneSymmetry.Adv1Ctrl, 312f, 5.2f, palette);
            BuildWaveGateway(foliage, "Gateway_Adv2_Mid", Chapter3LaneSymmetry.Adv2Ctrl, 180f, 5.4f, palette);
            BuildWaveGateway(foliage, "Gateway_Adv3_Start", Chapter3LaneSymmetry.Adv3Ctrl, 12f, 5.4f, palette);
            BuildWaveGateway(foliage, "Gateway_Adv3_Summit", Chapter3LaneSymmetry.Adv3Ctrl, 460f, 6.2f, palette);

            // 2. Curated Living Desert Canyon Props (semua 10 FBX baru — zero obstruction di lane tengah!)
            PlaceCuratedLivingDesertProps(living, palette);

            // 3. Lentera simetris, foliage ritmis & koin tengah lane berbasis arc-length
            DressZoneByDist(Chapter3LaneSymmetry.Z0Ctrl, 10f, 236f, 38f, 4.35f, lanterns, foliage, coins, coinMat, palette, rng, "Z0", isFoothills: false);
            DressZoneByDist(Chapter3LaneSymmetry.Adv1Ctrl, 10f, 452f, 40f, 4.25f, lanterns, foliage, coins, coinMat, palette, rng, "Adv1", isFoothills: false);
            DressZoneByDist(Chapter3LaneSymmetry.Adv2Ctrl, 10f, 458f, 40f, 4.30f, lanterns, foliage, coins, coinMat, palette, rng, "Adv2", isFoothills: false);
            DressZoneByDist(Chapter3LaneSymmetry.Adv3Ctrl, 12f, 478f, 40f, 4.30f, lanterns, foliage, coins, coinMat, palette, rng, "Adv3", isFoothills: true);

            PlaceScenicClustersByDist(Chapter3LaneSymmetry.Z0Ctrl, 16f, 234f, 24f, 4.15f, foliage, palette, rng, "Z0", isFoothills: false);
            PlaceScenicClustersByDist(Chapter3LaneSymmetry.Adv1Ctrl, 14f, 448f, 26f, 4.10f, foliage, palette, rng, "Adv1", isFoothills: false);
            PlaceScenicClustersByDist(Chapter3LaneSymmetry.Adv2Ctrl, 16f, 454f, 28f, 4.15f, foliage, palette, rng, "Adv2", isFoothills: false);
            PlaceScenicClustersByDist(Chapter3LaneSymmetry.Adv3Ctrl, 14f, 470f, 26f, 4.15f, foliage, palette, rng, "Adv3", isFoothills: true);

            // 4. Atmosfer kedalaman ngarai: kabut/asap jurang transparan, god-rays, debu emas & serpihan batu tepi!
            BuildChasmDepthAtmosphere(dust);
            PlaceDeckPebbles(foliage, palette);

            // 5. Kurva parabola koin lompatan di 8 Geyser celah hoodoo Adv 3 & celah Mirage Adv 1 / Adv 2!
            var arcsRoot = new GameObject("Arc_GeyserAndGapCoins").transform;
            arcsRoot.SetParent(coins, false);
            PlaceCoinArc(arcsRoot, "Arc_Adv1_FerryA", new Vector3(-58f, 16.6f, 246f), new Vector3(-58f, 17.0f, 259f), 2.0f, 3, coinMat);
            PlaceCoinArc(arcsRoot, "Arc_Adv1_FerryB", new Vector3(-58f, 17.0f, 259f), new Vector3(-58f, 17.4f, 272f), 2.0f, 3, coinMat);
            PlaceCoinArc(arcsRoot, "Arc_Adv2_MirageGap", new Vector3(66f, 34.4f, 720f), new Vector3(66f, 35.4f, 736f), 2.0f, 3, coinMat);
            // Adv 3 Pod 2: 3 gap Geysers W1 (-X along Z=1156)
            PlaceCoinArc(arcsRoot, "Arc_Adv3_G1_0", new Vector3(60f, 42.5f, 1156f), new Vector3(44f, 43.4f, 1156f), 3.6f, 3, coinMat);
            PlaceCoinArc(arcsRoot, "Arc_Adv3_G1_1", new Vector3(44f, 43.4f, 1156f), new Vector3(22f, 44.3f, 1156f), 3.8f, 3, coinMat);
            PlaceCoinArc(arcsRoot, "Arc_Adv3_G1_2", new Vector3(22f, 44.3f, 1156f), new Vector3(-5f, 45.2f, 1156f), 4.0f, 3, coinMat);
            // Adv 3 Pod 4: 3 zig-zag gap Geysers W2 (+Z)
            PlaceCoinArc(arcsRoot, "Arc_Adv3_G2_0", new Vector3(-56f, 48.0f, 1220f), new Vector3(-42f, 48.8f, 1244f), 4.0f, 3, coinMat);
            PlaceCoinArc(arcsRoot, "Arc_Adv3_G2_1", new Vector3(-42f, 48.8f, 1244f), new Vector3(-66f, 49.6f, 1264f), 4.2f, 3, coinMat);
            PlaceCoinArc(arcsRoot, "Arc_Adv3_G2_2", new Vector3(-66f, 49.6f, 1264f), new Vector3(-56f, 50.4f, 1284f), 3.8f, 3, coinMat);
            // Adv 3 Pod 5: 2 high gap Geysers W3
            PlaceCoinArc(arcsRoot, "Arc_Adv3_G3_0", new Vector3(-11f, 51.8f, 1288f), new Vector3(4f, 52.8f, 1312f), 4.2f, 3, coinMat);
            PlaceCoinArc(arcsRoot, "Arc_Adv3_G3_1", new Vector3(4f, 52.8f, 1312f), new Vector3(0f, 54.0f, 1334f), 4.2f, 3, coinMat);

            // 6. 4 Landmark elang origami terbang tinggi mengawal S-Curve
            var hawks = new List<Transform>();
            var h0 = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_OrigamiHawk_Landmark", foliage, "Landmark_Hawk_Z0",
                new Vector3(14f, 22f, -54f), Quaternion.Euler(6f, 52f, -14f), palette, addBoxCollider: false);
            var h1 = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_OrigamiHawk_Landmark", foliage, "Landmark_Hawk_Adv1",
                new Vector3(-22f, 32f, 258f), Quaternion.Euler(5f, 40f, -15f), palette, addBoxCollider: false);
            var h2 = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_OrigamiHawk_Landmark", foliage, "Landmark_Hawk_Adv2",
                new Vector3(20f, 48f, 718f), Quaternion.Euler(10f, -45f, 16f), palette, addBoxCollider: false);
            var h3 = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_OrigamiHawk_Landmark", foliage, "Landmark_Hawk_Adv3",
                new Vector3(-16f, 68f, 1255f), Quaternion.Euler(8f, -30f, 12f), palette, addBoxCollider: false);
            if (h0 != null) hawks.Add(h0.transform);
            if (h1 != null) hawks.Add(h1.transform);
            if (h2 != null) hawks.Add(h2.transform);
            if (h3 != null) hawks.Add(h3.transform);

            // 7. Sistem Lingkungan Angin Hidup: wind-sway shader, bara api unggun, elang terbang, tumbleweed & audio 3D spasial
            BuildLivingWindWorld(root, foliage, living, lanterns, dust, hawks, palette);
        }

        // =========================================================================
        // 7. LIVING WIND ENVIRONMENT (Shader Sway, Embers, Tumbleweeds, Spatial Audio)
        // =========================================================================
        private static void BuildLivingWindWorld(
            Transform dressRoot, Transform foliage, Transform living, Transform lanterns,
            Transform dust, List<Transform> hawks, Dictionary<string, Material> palette)
        {
            ApplyWindMaterialsToReactableProps(dressRoot, palette);

            var liveRoot = new GameObject("Ch3_CanyonLivingWorld").transform;
            liveRoot.SetParent(dressRoot, false);
            var ctrl = liveRoot.gameObject.AddComponent<Ch3CanyonWindController>();

            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>("Assets/Resources/Audio/AudioLibrary.asset");
            var ambGroup = lib != null ? lib.sfxAmbienceGroup : null;

            // A. Wind gust swell 2D audio coupled directly to shader wind gusts
            AudioSource gustSrc = null;
            var gustClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/AMB_Ch3_WindGustSwell.wav");
            if (gustClip != null)
            {
                var gGo = new GameObject("WindGustSwell_Audio");
                gGo.transform.SetParent(liveRoot, false);
                gustSrc = gGo.AddComponent<AudioSource>();
                gustSrc.clip = gustClip;
                gustSrc.loop = true;
                gustSrc.playOnAwake = true;
                gustSrc.spatialBlend = 0f;
                gustSrc.volume = 0.06f;
                gustSrc.outputAudioMixerGroup = ambGroup;
            }

            // B. Gather campfires -> flicker lights + rising embers + 3D spatial crackle audio
            var fireLights = new List<Light>();
            var fireAudioClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/AMB_Ch3_CampfireCrackle.wav");
            var puffMat = AssetDatabase.LoadAssetAtPath<Material>($"{Chapter3CanyonAtmosphereBuilder.MatDir}/Mat_Ch3_DustPuff.mat");
            var fireAudioRoot = new GameObject("CampfireAudio3D").transform;
            fireAudioRoot.SetParent(liveRoot, false);

            foreach (Transform child in living)
            {
                if (!child.name.EndsWith("_Campfire")) continue;
                var fl = child.GetComponentInChildren<Light>(true);
                if (fl != null) fireLights.Add(fl);
                AttachCampfireEmbers(child, puffMat);
                if (fireAudioClip != null)
                {
                    CreateSpatialLoopSource(fireAudioRoot, $"Campfire_Audio_{child.name}",
                        child.position + Vector3.up * 0.6f, fireAudioClip, ambGroup, 2.5f, 22f, 0.55f);
                }
            }

            // C. Gather brass lantern WarmGlow lights for subtle breeze flicker
            var lanternLights = new List<Light>();
            foreach (var l in lanterns.GetComponentsInChildren<Light>(true))
                if (l.name == "WarmGlow") lanternLights.Add(l);

            // D. Ambient Dust_* & WindStreaks_* particle systems modulated on wind gusts
            var dustSystems = new List<ParticleSystem>();
            foreach (Transform child in dust)
            {
                if (!child.name.StartsWith("Dust_") && !child.name.StartsWith("WindStreaks_")) continue;
                var ps = child.GetComponent<ParticleSystem>();
                if (ps != null) dustSystems.Add(ps);
            }

            // E. Pure dry canyon abyss (OasisWaterAudio3D removed per user request — zero phantom water sound!)

            // F. 6 Visual-only rolling origami tumbleweeds across safe grounded spans (zero colliders!)
            var twRoot = new GameObject("RollingTumbleweeds").transform;
            twRoot.SetParent(liveRoot, false);
            (string nm, Vector3 a, Vector3 b, float spd, float ph)[] spans =
            {
                ("Tumbleweed_Z0_Arrival",   new Vector3(-32f, 4.0f, -110f), new Vector3(-16f, 4.0f, -110f), 2.3f, 0.12f),
                ("Tumbleweed_Z0_East",      new Vector3(-10f, 6.2f,  -22f), new Vector3(  6f, 6.6f,  -22f), 2.6f, 0.45f),
                ("Tumbleweed_Adv1_HubA",    new Vector3(-62f, 14.2f, 166f), new Vector3(-54f, 14.2f, 166f), 2.1f, 0.72f),
                ("Tumbleweed_Adv1_Mid",     new Vector3(-62f, 19.0f, 356f), new Vector3(-54f, 19.0f, 356f), 2.2f, 0.30f),
                ("Tumbleweed_Adv2_WindRun", new Vector3(-42f, 24.8f, 616f), new Vector3( 46f, 30.2f, 616f), 4.6f, 0.18f),
                ("Tumbleweed_Adv2_HubB",    new Vector3( 60f, 40.6f, 880f), new Vector3( 72f, 40.6f, 880f), 2.5f, 0.61f),
            };
            foreach (var sp in spans)
            {
                if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(sp.a.x, sp.a.z, sp.a.y, out float ay)) continue;
                if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(sp.b.x, sp.b.z, sp.b.y, out float by)) continue;
                Vector3 sa = new Vector3(sp.a.x, ay, sp.a.z);
                Vector3 sb = new Vector3(sp.b.x, by, sp.b.z);
                var go = Chapter3CanyonObstaclesTool.InstantiateLivingProp("Ch3_Tumbleweed_Paper", twRoot, sp.nm,
                    sa, Quaternion.identity, palette, addBoxCollider: false);
                if (go == null) continue;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                var roller = go.AddComponent<Ch3TumbleweedRoller>();
                roller.Configure(sa, sb, sp.spd, sp.ph, ctrl);
            }

            ctrl.Configure(gustSrc, hawks, fireLights, lanternLights, dustSystems);
            EditorUtility.SetDirty(ctrl);

            // G. Camera-following golden sand motes & foreground wind streaks rig
            var rigGo = new GameObject("Ch3_CameraDustRig");
            rigGo.transform.SetParent(liveRoot, false);
            var rig = rigGo.AddComponent<Ch3CameraDustRig>();

            var motesGo = new GameObject("CamGoldenMotes");
            motesGo.transform.SetParent(rigGo.transform, false);
            var motesPs = motesGo.AddComponent<ParticleSystem>();
            var mm = motesPs.main;
            mm.loop = true; mm.playOnAwake = true; mm.prewarm = false; mm.maxParticles = 96;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 4.8f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            mm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.52f);
            mm.startColor = new Color(1.00f, 0.86f, 0.56f, 0.58f);
            mm.simulationSpace = ParticleSystemSimulationSpace.World;
            var me = motesPs.emission; me.rateOverTime = 28f;
            var msh = motesPs.shape; msh.shapeType = ParticleSystemShapeType.Box; msh.scale = new Vector3(36f, 14f, 38f);
            var mvel = motesPs.velocityOverLifetime; mvel.enabled = true;
            mvel.x = new ParticleSystem.MinMaxCurve(1.8f, 3.8f);
            mvel.y = new ParticleSystem.MinMaxCurve(-0.22f, 0.25f);
            mvel.z = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);
            var mr = motesPs.GetComponent<ParticleSystemRenderer>();
            if (puffMat != null) mr.sharedMaterial = puffMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var fgStrGo = new GameObject("CamWindStreaks");
            fgStrGo.transform.SetParent(rigGo.transform, false);
            var fgStrPs = fgStrGo.AddComponent<ParticleSystem>();
            var fm = fgStrPs.main;
            fm.loop = true; fm.playOnAwake = true; fm.prewarm = false; fm.maxParticles = 48;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            fm.startSpeed = 0.25f;
            fm.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            fm.startColor = new Color(1.00f, 0.88f, 0.64f, 0.32f);
            fm.simulationSpace = ParticleSystemSimulationSpace.World;
            var fe = fgStrPs.emission; fe.rateOverTime = 14f;
            var fsh = fgStrPs.shape; fsh.shapeType = ParticleSystemShapeType.Box; fsh.scale = new Vector3(40f, 12f, 36f);
            var fvel = fgStrPs.velocityOverLifetime; fvel.enabled = true;
            fvel.x = new ParticleSystem.MinMaxCurve(9.5f, 15.5f);
            fvel.y = new ParticleSystem.MinMaxCurve(-0.35f, 0.25f);
            fvel.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
            var fr = fgStrPs.GetComponent<ParticleSystemRenderer>();
            fr.renderMode = ParticleSystemRenderMode.Stretch;
            fr.velocityScale = 0.72f;
            fr.lengthScale = 9.5f;
            if (puffMat != null) fr.sharedMaterial = puffMat;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            rig.Configure(ctrl, motesPs, fgStrPs, motesRate: 28f, streaksRate: 14f);
            EditorUtility.SetDirty(rig);
        }

        private static void CreateSpatialLoopSource(Transform parent, string name, Vector3 pos, AudioClip clip, UnityEngine.Audio.AudioMixerGroup group, float minDist, float maxDist, float vol)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.volume = vol;
            src.outputAudioMixerGroup = group;
        }

        private static void AttachCampfireEmbers(Transform fireRoot, Material puffMat)
        {
            var existing = fireRoot.Find("CampfireEmbers");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var go = new GameObject("CampfireEmbers");
            go.transform.SetParent(fireRoot, false);
            go.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = 24;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.22f);
            main.startColor = new Color(1.0f, 0.54f, 0.10f, 1.0f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 10f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.28f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            vel.y = new ParticleSystem.MinMaxCurve(0.90f, 1.80f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.45f);
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1.0f, 0.78f, 0.26f), 0f), new GradientColorKey(new Color(0.98f, 0.42f, 0.10f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (puffMat != null) r.sharedMaterial = puffMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Material EnsureWindMat(
            string matName, Color baseCol, float smoothness,
            float amp, float freq, float flutter,
            int pinMode, float maskMin, float maskMax,
            Vector3 anchor = default,
            Vector2 hub0 = default, Vector2 hub1 = default, Vector2 hub2 = default,
            float verticalOnly = 0f,
            Color? emission = null)
        {
            Shader sh = Shader.Find("PolyAndOlly/Ch3_WindSwayLit");
            if (sh == null)
            {
                Debug.LogWarning($"[Chapter3CanyonDressingBuilder] Missing shader PolyAndOlly/Ch3_WindSwayLit for {matName}");
                return null;
            }
            string path = $"{Chapter3CanyonAtmosphereBuilder.MatDir}/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            Color opaqueCol = new Color(baseCol.r, baseCol.g, baseCol.b, 1f);
            mat.SetColor("_BaseColor", opaqueCol);
            mat.SetColor("_EmissionColor", emission ?? Color.black);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_WindAmp", amp);
            mat.SetFloat("_WindFreq", freq);
            mat.SetFloat("_WindFlutter", flutter);
            mat.SetFloat("_WindPinMode", pinMode);
            mat.SetFloat("_WindMaskMin", maskMin);
            mat.SetFloat("_WindMaskMax", maskMax);
            mat.SetVector("_WindAnchor", new Vector4(anchor.x, anchor.y, anchor.z, 0f));
            mat.SetVector("_WindHub0", new Vector4(hub0.x, 0f, hub0.y, 0f));
            mat.SetVector("_WindHub1", new Vector4(hub1.x, 0f, hub1.y, 0f));
            mat.SetVector("_WindHub2", new Vector4(hub2.x, 0f, hub2.y, 0f));
            mat.SetFloat("_WindVerticalOnly", verticalOnly);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color ReadPaletteColor(Dictionary<string, Material> palette, string key, Color fallback)
        {
            if (palette != null && palette.TryGetValue(key, out var m) && m != null)
                return m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            return fallback;
        }

        private static void ApplyWindMaterialsToReactableProps(Transform dressRoot, Dictionary<string, Material> palette)
        {
            if (Shader.Find("PolyAndOlly/Ch3_WindSwayLit") == null)
            {
                Debug.LogWarning("[Chapter3CanyonDressingBuilder] Ch3_WindSwayLit shader not compiled yet; skipping wind material remap.");
                return;
            }

            // Build isolated opaque wind-sway material clones with EXACT geometry-verified attachment pin anchors
            // (NEVER modifies Mat_Ch3_OasisCyan.mat or rigid bone/cactus/wood/stone/rug props!)
            var cactusGreen = ReadPaletteColor(palette, "Mat_Ch3_CactusGreen", new Color(0.26f, 0.56f, 0.33f));
            var acaciaOlive = ReadPaletteColor(palette, "Mat_Ch3_AcaciaOlive", new Color(0.44f, 0.52f, 0.24f));
            var pineGreen   = ReadPaletteColor(palette, "Mat_Ch3_PineGreen",   new Color(0.20f, 0.39f, 0.30f));
            var desertGold  = ReadPaletteColor(palette, "Mat_Ch3_DesertGoldLeaf", new Color(0.78f, 0.60f, 0.24f));
            var crimson     = ReadPaletteColor(palette, "Mat_Ch3_CrimsonCloth", new Color(0.86f, 0.22f, 0.19f));
            var oasisCyan   = ReadPaletteColor(palette, "Mat_Ch3_OasisCyan",   new Color(0.14f, 0.71f, 0.69f));
            var clothCream  = ReadPaletteColor(palette, "Mat_Ch3_ClothCream",  new Color(0.94f, 0.89f, 0.78f));
            var chevronGold = ReadPaletteColor(palette, "Mat_Ch3_ChevronGold", new Color(0.98f, 0.75f, 0.22f));
            var goldEmit    = new Color(0.35f, 0.24f, 0.04f);
            var amberGlow   = ReadPaletteColor(palette, "Mat_Ch3_AmberGlow",   new Color(1.00f, 0.68f, 0.18f));
            var amberEmit   = new Color(1.6f, 0.95f, 0.22f);
            Material rigidCream = (palette != null && palette.TryGetValue("Mat_Ch3_ClothCream", out var rc)) ? rc : null;

            // Exact measured anchors per FBX
            Vector3 palmHub = new Vector3(0.69f, 5.45f, 0.24f);
            Vector2 acHub0  = new Vector2(-1.75f, -0.17f);
            Vector2 acHub1  = new Vector2(-0.08f, -0.18f);
            Vector2 acHub2  = new Vector2( 2.05f,  0.25f);

            var wm = new Dictionary<string, Material>
            {
                // Mode 4 (RadialPoint): frond bases stay glued to curved trunk crown collar
                ["PalmGreen"]      = EnsureWindMat("Mat_Ch3_Wind_PalmGreen",      cactusGreen, 0.18f, 0.44f, 2.0f, 0.11f, 4, 0.24f, 2.65f, anchor: palmHub),
                ["PalmOlive"]      = EnsureWindMat("Mat_Ch3_Wind_PalmOlive",      acaciaOlive, 0.14f, 0.40f, 2.0f, 0.10f, 4, 0.24f, 2.40f, anchor: palmHub),
                // Mode 7 (MultiHubXZ): canopy spots directly over the 3 wood branch tips stay 0.00 rigid
                ["AcaciaOlive"]    = EnsureWindMat("Mat_Ch3_Wind_AcaciaOlive",    acaciaOlive, 0.14f, 0.34f, 2.1f, 0.09f, 7, 0.35f, 2.60f, hub0: acHub0, hub1: acHub1, hub2: acHub2),
                ["AcaciaGold"]     = EnsureWindMat("Mat_Ch3_Wind_AcaciaGold",     desertGold,  0.16f, 0.32f, 2.1f, 0.08f, 7, 0.35f, 2.60f, hub0: acHub0, hub1: acHub1, hub2: acHub2),
                // Mode 3 (RadialAxisY): inner pine collars stay glued to central vertical trunk (X=0, Z=0)
                ["PineGreen"]      = EnsureWindMat("Mat_Ch3_Wind_PineGreen",      pineGreen,   0.16f, 0.32f, 1.9f, 0.08f, 3, 0.26f, 2.60f),
                ["PineOlive"]      = EnsureWindMat("Mat_Ch3_Wind_PineOlive",      acaciaOlive, 0.14f, 0.28f, 1.9f, 0.08f, 3, 0.26f, 1.45f),
                // Mode 0 (UpFromY): roots locked at Y=0.00 in sand
                ["ShrubGold"]      = EnsureWindMat("Mat_Ch3_Wind_ShrubGold",      desertGold,  0.16f, 0.20f, 2.9f, 0.08f, 0, 0.03f, 0.86f),
                ["ShrubOlive"]     = EnsureWindMat("Mat_Ch3_Wind_ShrubOlive",     acaciaOlive, 0.14f, 0.20f, 2.9f, 0.08f, 0, 0.03f, 0.86f),
                // Mode 2 (AxisX): vertical left edge stitched to cedar pole X=0.08, tail flutters freely!
                ["PennantRed"]     = EnsureWindMat("Mat_Ch3_Wind_PennantRed",     crimson,     0.25f, 0.44f, 3.0f, 0.16f, 2, 0.10f, 1.88f, anchor: new Vector3(0.08f, 0f, 0f)),
                ["PennantGold"]    = EnsureWindMat("Mat_Ch3_Wind_PennantGold",    chevronGold, 0.35f, 0.44f, 3.0f, 0.16f, 2, 0.10f, 1.88f, anchor: new Vector3(0.08f, 0f, 0f), emission: goldEmit),
                // Mode 1 (HangDownY): top edge glued to horizontal crossbar Y=3.28 (+ gold emblem glued; ClothCream cap stays rigid!)
                ["BannerCyan"]     = EnsureWindMat("Mat_Ch3_Wind_BannerCyan",     oasisCyan,   0.25f, 0.42f, 3.0f, 0.15f, 1, 0.03f, 1.60f, anchor: new Vector3(0f, 3.28f, 0f)),
                ["BannerGold"]     = EnsureWindMat("Mat_Ch3_Wind_BannerGold",     chevronGold, 0.35f, 0.42f, 3.0f, 0.15f, 1, 0.03f, 1.60f, anchor: new Vector3(0f, 3.28f, 0f), emission: goldEmit),
                // Mode 5 (BuntingRope): exact catenary rope yRope(x) + twin poles & pole finials 100% rigid!
                ["BuntingRed"]     = EnsureWindMat("Mat_Ch3_Wind_BuntingRed",     crimson,     0.25f, 0.34f, 2.8f, 0.14f, 5, 0.08f, 0.56f),
                ["BuntingCyan"]    = EnsureWindMat("Mat_Ch3_Wind_BuntingCyan",    oasisCyan,   0.25f, 0.34f, 2.8f, 0.14f, 5, 0.08f, 0.56f),
                ["BuntingCream"]   = EnsureWindMat("Mat_Ch3_Wind_BuntingCream",   clothCream,  0.18f, 0.34f, 2.8f, 0.14f, 5, 0.08f, 0.56f),
                ["BuntingGold"]    = EnsureWindMat("Mat_Ch3_Wind_BuntingGold",    chevronGold, 0.35f, 0.34f, 2.8f, 0.14f, 5, 0.08f, 0.56f, emission: goldEmit),
                // Mode 6 (TentCanopy): 2 beams Z=±1.65, 4 poles/finials & ground rug Y<0.25 pinned; valances & gentle roof billow!
                ["TentRed"]        = EnsureWindMat("Mat_Ch3_Wind_TentRed",        crimson,     0.25f, 0.14f, 2.3f, 0.06f, 6, 0.14f, 0.95f, verticalOnly: 0.70f),
                ["TentCream"]      = EnsureWindMat("Mat_Ch3_Wind_TentCream",      clothCream,  0.18f, 0.14f, 2.3f, 0.06f, 6, 0.14f, 0.95f, verticalOnly: 0.70f),
                ["TentGold"]       = EnsureWindMat("Mat_Ch3_Wind_TentGold",       chevronGold, 0.35f, 0.14f, 2.3f, 0.06f, 6, 0.14f, 0.95f, verticalOnly: 0.70f, emission: goldEmit),
                // Mode 1 (HangDownY): underside of stone beam Y=0.00 pinned; top diamond Y>0 stays 0.00 rigid
                ["GateBannerRed"]  = EnsureWindMat("Mat_Ch3_Wind_GateBannerRed",  crimson,     0.25f, 0.38f, 2.7f, 0.14f, 1, 0.02f, 1.53f, anchor: new Vector3(0f, 0.00f, 0f)),
                ["GateBannerGold"] = EnsureWindMat("Mat_Ch3_Wind_GateBannerGold", chevronGold, 0.35f, 0.38f, 2.7f, 0.14f, 1, 0.02f, 1.53f, anchor: new Vector3(0f, 0.00f, 0f), emission: goldEmit),
                // Mode 0 (UpFromY): all 3 flame cones pinned to wood log bed Y<=0.24
                ["FireFlame"]      = EnsureWindMat("Mat_Ch3_Wind_FireFlame",      amberGlow,   0.55f, 0.11f, 5.8f, 0.06f, 0, 0.24f, 0.96f, emission: amberEmit),
                ["FireCloth"]      = EnsureWindMat("Mat_Ch3_Wind_FireCloth",      crimson,     0.25f, 0.11f, 5.4f, 0.06f, 0, 0.24f, 0.96f),
                ["FireGold"]       = EnsureWindMat("Mat_Ch3_Wind_FireGold",       chevronGold, 0.35f, 0.11f, 5.6f, 0.06f, 0, 0.24f, 0.96f, emission: goldEmit),
                // Mode 1 (HangDownY): top glass rim glued to rigid iron roof cap Y=3.21
                ["LanternGlow"]    = EnsureWindMat("Mat_Ch3_Wind_LanternGlow",    amberGlow,   0.55f, 0.06f, 3.4f, 0.03f, 1, 0.03f, 0.72f, anchor: new Vector3(0f, 3.21f, 0f), emission: amberEmit),
            };

            int remappedRenderers = 0;
            void RemapRenderer(MeshRenderer mr, string propKind)
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string mn = m.name.Replace(" (Instance)", "");
                    Material target = propKind switch
                    {
                        "DatePalm" => mn == "Mat_Ch3_CactusGreen" ? wm["PalmGreen"] : mn == "Mat_Ch3_AcaciaOlive" ? wm["PalmOlive"] : null,
                        "Acacia"   => mn == "Mat_Ch3_AcaciaOlive" ? wm["AcaciaOlive"] : mn == "Mat_Ch3_DesertGoldLeaf" ? wm["AcaciaGold"] : null,
                        "DryPine"  => mn == "Mat_Ch3_PineGreen" ? wm["PineGreen"] : mn == "Mat_Ch3_AcaciaOlive" ? wm["PineOlive"] : null,
                        "Shrub"    => mn == "Mat_Ch3_DesertGoldLeaf" ? wm["ShrubGold"] : mn == "Mat_Ch3_AcaciaOlive" ? wm["ShrubOlive"] : null,
                        "Pennant"  => mn == "Mat_Ch3_CrimsonCloth" ? wm["PennantRed"] : mn == "Mat_Ch3_ChevronGold" ? wm["PennantGold"] : null,
                        "CPBanner" => mn == "Mat_Ch3_OasisCyan" ? wm["BannerCyan"]
                                    : mn == "Mat_Ch3_ChevronGold" ? wm["BannerGold"]
                                    : (mn == "Mat_Ch3_Wind_BannerCream" && rigidCream != null) ? rigidCream : null,
                        "Bunting"  => mn == "Mat_Ch3_CrimsonCloth" ? wm["BuntingRed"]
                                    : mn == "Mat_Ch3_OasisCyan" ? wm["BuntingCyan"]
                                    : mn == "Mat_Ch3_ClothCream" ? wm["BuntingCream"]
                                    : mn == "Mat_Ch3_ChevronGold" ? wm["BuntingGold"] : null,
                        "Tent"     => mn == "Mat_Ch3_CrimsonCloth" ? wm["TentRed"]
                                    : mn == "Mat_Ch3_ClothCream" ? wm["TentCream"]
                                    : mn == "Mat_Ch3_ChevronGold" ? wm["TentGold"] : null,
                        "GateLint" => mn == "Mat_Ch3_CrimsonCloth" ? wm["GateBannerRed"]
                                    : mn == "Mat_Ch3_ChevronGold" ? wm["GateBannerGold"] : null,
                        "Campfire" => mn == "Mat_Ch3_AmberGlow" ? wm["FireFlame"]
                                    : mn == "Mat_Ch3_CrimsonCloth" ? wm["FireCloth"]
                                    : mn == "Mat_Ch3_ChevronGold" ? wm["FireGold"] : null,
                        "Lantern"  => mn == "Mat_Ch3_AmberGlow" ? wm["LanternGlow"] : null,
                        _ => null
                    };
                    if (target != null && target != m)
                    {
                        mats[i] = target;
                        changed = true;
                    }
                }
                if (changed)
                {
                    mr.sharedMaterials = mats;
                    remappedRenderers++;
                }
            }

            foreach (var mr in dressRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>();
                string meshPath = (mf != null && mf.sharedMesh != null) ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "";
                string kind = null;
                if (meshPath.EndsWith("/Ch3_DatePalm_Paper.fbx")) kind = "DatePalm";
                else if (meshPath.EndsWith("/Ch3_AcaciaTree_Paper.fbx")) kind = "Acacia";
                else if (meshPath.EndsWith("/Ch3_DryPine_Transition.fbx")) kind = "DryPine";
                else if (meshPath.EndsWith("/Ch3_DesertShrub_Tuft.fbx")) kind = "Shrub";
                else if (meshPath.EndsWith("/Ch3_PennantBanner_Red.fbx")) kind = "Pennant";
                else if (meshPath.EndsWith("/Ch3_WindBunting_Line.fbx")) kind = "Bunting";
                else if (meshPath.EndsWith("/Ch3_NomadTent_Shade.fbx")) kind = "Tent";
                else if (meshPath.EndsWith("/Ch3_Gateway_Lintel.fbx")) kind = "GateLint";
                else if (meshPath.EndsWith("/Ch3_DesertCampfire_Pit.fbx")) kind = "Campfire";
                else if (meshPath.EndsWith("/Ch3_BrassLantern_Post.fbx")) kind = "Lantern";
                if (kind != null) RemapRenderer(mr, kind);
            }

            foreach (var cp in Object.FindObjectsByType<Chapter1.Common.SimpleCheckpoint>(FindObjectsInactive.Include))
            {
                var bn = cp.transform.Find("CheckpointBanner_Visual");
                if (bn == null) continue;
                foreach (var mr in bn.GetComponentsInChildren<MeshRenderer>(true))
                    RemapRenderer(mr, "CPBanner");
            }

            Debug.Log($"[Chapter3CanyonDressingBuilder] Applied Ch3_WindSwayLit to {remappedRenderers} wind-reactable prop renderers.");
        }

        private static void PlaceCuratedLivingDesertProps(Transform living, Dictionary<string, Material> palette)
        {
            // A. 4 Rest Camp Hubs (Tent + Campfire w/ warm light + ClayPot + CrateStack — clear of portals, lane & corner rock stacks!)
            PlaceCampHub(living, "Camp_Z0_Start", new Vector3(-24f, 4.0f, -120f), new Vector3(-7.6f, 0f, 1.5f), 115f, palette);
            PlaceCampHub(living, "Camp_Adv1_HubA", new Vector3(-58f, 14.2f, 158f), new Vector3(-5.6f, 0f, -5.2f), 45f, palette);
            PlaceCampHub(living, "Camp_Adv2_HubA", new Vector3( 66f, 30.8f, 620f), new Vector3( 5.6f, 0f, -5.2f), -130f, palette);
            PlaceCampHub(living, "Camp_Adv3_HubB", new Vector3(-56f, 50.4f, 1288f), new Vector3(-5.4f, 0f, 5.2f), 140f, palette);

            // B. 7 Corner & Plaza Ruin Vignettes (tucked cleanly inside corner rock stacks!)
            PlaceCornerRuin(living, "Ruin_C0", new Vector3(-24f, 6.0f, -26f), new Vector3(-4.8f, 0f, 5.0f), -45f, palette);
            PlaceCornerRuin(living, "Ruin_C1", new Vector3( 54f, 8.2f, -26f), new Vector3( 5.6f, 0f, -5.2f), 135f, palette);
            PlaceCornerRuin(living, "Ruin_A0", new Vector3( 54f, 11.4f, 158f), new Vector3( 4.8f, 0f, 5.0f), 45f, palette);
            PlaceCornerRuin(living, "Ruin_Adv2_Court", new Vector3(-58f, 24.4f, 620f), new Vector3(-6.4f, 0f, 5.6f), -45f, palette);
            PlaceCornerRuin(living, "Ruin_Adv3_G1", new Vector3( 66f, 42.5f, 1156f), new Vector3( 4.8f, 0f, 4.8f), 45f, palette);
            PlaceCornerRuin(living, "Ruin_Adv3_QS", new Vector3(-56f, 46.0f, 1156f), new Vector3(-4.8f, 0f, -4.8f), -135f, palette);
            PlaceCornerRuin(living, "Ruin_Adv3_HubA", new Vector3(-56f, 48.0f, 1214f), new Vector3(-5.8f, 0f, 4.2f), -90f, palette);

            // C. Overhead Wind Bunting Lines (twin 5.45m poles at ±4.2m, clear >=4.6m)
            TryPlaceBunting(living, "Bunting_Z0_Start", Chapter3LaneSymmetry.Z0Ctrl, 28f, palette);
            TryPlaceBunting(living, "Bunting_Z0_East", Chapter3LaneSymmetry.Z0Ctrl, 106f, palette);
            TryPlaceBunting(living, "Bunting_Z0_Descent", Chapter3LaneSymmetry.Z0Ctrl, 184f, palette);
            TryPlaceBunting(living, "Bunting_Adv1_North", Chapter3LaneSymmetry.Adv1Ctrl, 176f, palette);
            TryPlaceBunting(living, "Bunting_Adv1_Saddle", Chapter3LaneSymmetry.Adv1Ctrl, 338f, palette);
            TryPlaceBunting(living, "Bunting_Adv2_WindEntry", Chapter3LaneSymmetry.Adv2Ctrl, 68f, palette);
            TryPlaceBunting(living, "Bunting_Adv2_Mid", Chapter3LaneSymmetry.Adv2Ctrl, 312f, palette);
            TryPlaceBunting(living, "Bunting_Adv3_Runway", Chapter3LaneSymmetry.Adv3Ctrl, 68f, palette);
            TryPlaceBunting(living, "Bunting_Adv3_Ridge", Chapter3LaneSymmetry.Adv3Ctrl, 172f, palette);

            // D. 4 Dramatic BoneRib Fossils on wide grounded canyon plazas/terraces (clear of gallery rim & massive Arrival portal cliff wall!)
            TryPlaceLivingProp(living, "Ch3_BoneRib_Fossil", "Fossil_Z0_Arrival", new Vector3(-12.2f, 4.0f, -122.5f), Quaternion.Euler(0f, -38f, 0f), 2.3f, 1.85f, 2.2f, palette);
            TryPlaceLivingProp(living, "Ch3_BoneRib_Fossil", "Fossil_Fase1_Overlook", new Vector3(62.5f, 6.0f, 54.5f), Quaternion.Euler(0f, 38f, 0f), 2.3f, 1.85f, 2.2f, palette);
            TryPlaceLivingProp(living, "Ch3_BoneRib_Fossil", "Fossil_Fase3_Flank", new Vector3(48.5f, 42.0f, 936.0f), Quaternion.Euler(0f, -18f, 0f), 2.3f, 1.85f, 2.2f, palette);
            TryPlaceLivingProp(living, "Ch3_BoneRib_Fossil", "Fossil_Victory_East", new Vector3(8.6f, 54.0f, 1348.5f), Quaternion.Euler(0f, 160f, 0f), 2.3f, 1.85f, 2.2f, palette);

            // E. Ancient Wall landmarks on wide Fase 1/2/3 & Summit perimeters (clear of gallery rim & massive Arrival portal cliff wall!)
            TryPlaceLivingProp(living, "Ch3_AncientWall_Fragment", "Wall_Z0_Arrival", new Vector3(-35.8f, 4.0f, -123.5f), Quaternion.Euler(0f, 28f, 0f), 3.1f, 0.85f, 2.2f, palette);
            TryPlaceLivingProp(living, "Ch3_AncientWall_Fragment", "Wall_Fase1_West", new Vector3(43.5f, 6.0f, 84.0f), Quaternion.Euler(0f, 90f, 0f), 3.1f, 0.85f, 2.2f, palette);
            TryPlaceLivingProp(living, "Ch3_AncientWall_Fragment", "Wall_Fase2_North", new Vector3(-66.5f, 22.0f, 554.5f), Quaternion.Euler(0f, 90f, 0f), 3.1f, 0.85f, 2.2f, palette);
            TryPlaceLivingProp(living, "Ch3_AncientWall_Fragment", "Wall_Fase3_East", new Vector3(84.5f, 42.0f, 940.0f), Quaternion.Euler(0f, 90f, 0f), 3.1f, 0.85f, 2.2f, palette);
            TryPlaceLivingProp(living, "Ch3_AncientWall_Fragment", "Wall_Victory_West", new Vector3(-8.6f, 54.0f, 1348.5f), Quaternion.Euler(0f, 90f, 0f), 3.1f, 0.85f, 2.2f, palette);

            // F. Date Palms ringing Fase 2 Oasis Chasm (X=-58, Z=474..566) & Arrival/Fase 3 framing (clear of sunken rings & gallery rim!)
            Vector3[] palmCoords =
            {
                new Vector3(-70.5f, 22.0f, 476f), new Vector3(-45.5f, 22.0f, 476f),
                new Vector3(-72.8f, 22.0f, 509.5f), new Vector3(-43.2f, 22.0f, 509.5f),
                new Vector3(-67.5f, 22.0f, 548f), new Vector3(-48.5f, 22.0f, 548f),
                new Vector3(-66.5f, 22.0f, 563f), new Vector3(-49.5f, 22.0f, 563f),
                new Vector3(-31.8f, 4.0f, -109.5f), new Vector3(-16.2f, 4.0f, -110.5f),
                new Vector3(58.5f, 42.0f, 923f), new Vector3(73.5f, 42.0f, 923f)
            };
            for (int i = 0; i < palmCoords.Length; i++)
            {
                TryPlaceLivingProp(living, "Ch3_DatePalm_Paper", $"DatePalm_{i}", palmCoords[i],
                    Quaternion.Euler(0f, (i * 67f) % 360f, 0f), 0.9f, 0.9f, 1.35f, palette);
            }

            // G. Extra StepClusters & ClayPot/Crate dressing on Fase 1/3 & Summit plazas (clear of gallery rim!)
            TryPlaceLivingProp(living, "Ch3_SandStone_StepCluster", "Step_Start_Plaza", new Vector3(-17.0f, 4.0f, -115.5f), Quaternion.Euler(0f, 30f, 0f), 1.6f, 1.3f, 1.4f, palette);
            TryPlaceLivingProp(living, "Ch3_SandStone_StepCluster", "Step_Fase1_East", new Vector3(63.5f, 6.0f, 84.0f), Quaternion.Euler(0f, -20f, 0f), 1.6f, 1.3f, 1.4f, palette);
            TryPlaceLivingProp(living, "Ch3_SandStone_StepCluster", "Step_Fase3_West", new Vector3(46.5f, 42.0f, 946.0f), Quaternion.Euler(0f, 18f, 0f), 1.6f, 1.3f, 1.4f, palette);
            TryPlaceLivingProp(living, "Ch3_BrokenClayPot_Cluster", "Pots_Fase1_Entry", new Vector3(44.5f, 6.0f, 56f), Quaternion.Euler(0f, 25f, 0f), 0.7f, 0.7f, 0.85f, palette);
            TryPlaceLivingProp(living, "Ch3_WoodenCrate_Stack", "Crates_Fase3_Entry", new Vector3(45.5f, 42.0f, 928f), Quaternion.Euler(0f, 18f, 0f), 1.0f, 0.8f, 1.05f, palette);
            TryPlaceLivingProp(living, "Ch3_BrokenClayPot_Cluster", "Pots_Victory_L", new Vector3(-8.5f, 54.0f, 1358f), Quaternion.Euler(0f, 65f, 0f), 0.7f, 0.7f, 0.85f, palette);
            TryPlaceLivingProp(living, "Ch3_WoodenCrate_Stack", "Crates_Victory_R", new Vector3(8.5f, 54.0f, 1358f), Quaternion.Euler(0f, -40f, 0f), 1.0f, 0.8f, 1.05f, palette);
        }

        private static void PlaceCampHub(Transform parent, string tag, Vector3 hubCenter, Vector3 tentOffset, float tentYaw, Dictionary<string, Material> palette)
        {
            var tentPos = hubCenter + tentOffset;
            var tentRot = Quaternion.Euler(0f, tentYaw, 0f);
            Vector3 inward = hubCenter - tentPos; inward.y = 0f;
            inward = inward.sqrMagnitude > 1e-4f ? inward.normalized : Vector3.right;
            Vector3 tangent = Vector3.Cross(Vector3.up, inward).normalized;

            if (TryPlaceLivingProp(parent, "Ch3_NomadTent_Shade", $"{tag}_Tent", tentPos, tentRot, 2.25f, 1.9f, 2.25f, palette))
            {
                // Fire sits cozily in front of tent (2.25 + 0.85 = 3.10m < 3.95m!)
                Vector3 firePos = tentPos + inward * 3.95f;
                if (TryPlaceLivingProp(parent, "Ch3_DesertCampfire_Pit", $"{tag}_Campfire", firePos, Quaternion.identity, 0.85f, 0.85f, 0.90f, palette))
                {
                    var fireGo = parent.Find($"{tag}_Campfire");
                    if (fireGo != null)
                    {
                        var lGo = new GameObject("FireLight");
                        lGo.transform.SetParent(fireGo, false);
                        lGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                        var l = lGo.AddComponent<Light>();
                        l.type = LightType.Point;
                        l.range = 13f;
                        l.intensity = 2.4f;
                        l.color = new Color(1.0f, 0.56f, 0.18f);
                    }
                }
                // Pots & Crates flank the tent outside its poles (zero overlap!)
                Vector3 potsPos = tentPos + tangent * 3.65f + inward * 1.1f;
                if (!TryPlaceLivingProp(parent, "Ch3_BrokenClayPot_Cluster", $"{tag}_Pots", potsPos, Quaternion.Euler(0f, tentYaw + 40f, 0f), 0.7f, 0.7f, 0.80f, palette))
                {
                    TryPlaceLivingProp(parent, "Ch3_BrokenClayPot_Cluster", $"{tag}_Pots", tentPos + inward * 2.2f + tangent * 2.85f, Quaternion.Euler(0f, tentYaw + 40f, 0f), 0.7f, 0.7f, 0.80f, palette);
                }
                Vector3 cratePos = tentPos - tangent * 3.85f + inward * 1.1f;
                if (!TryPlaceLivingProp(parent, "Ch3_WoodenCrate_Stack", $"{tag}_Crates", cratePos, Quaternion.Euler(0f, tentYaw - 22f, 0f), 1.0f, 0.8f, 1.00f, palette))
                {
                    TryPlaceLivingProp(parent, "Ch3_WoodenCrate_Stack", $"{tag}_Crates", tentPos + inward * 2.3f - tangent * 2.95f, Quaternion.Euler(0f, tentYaw - 22f, 0f), 1.0f, 0.8f, 1.00f, palette);
                }
            }
        }

        private static void PlaceCornerRuin(Transform parent, string tag, Vector3 cornerCenter, Vector3 offset, float yawDeg, Dictionary<string, Material> palette)
        {
            Vector3 obPos = cornerCenter + offset;
            Quaternion yaw = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 inward = -offset; inward.y = 0f;
            if (inward.sqrMagnitude > 1e-4f) inward.Normalize();
            Vector3 tangent = Vector3.Cross(Vector3.up, inward).normalized;

            TryPlaceLivingProp(parent, "Ch3_SandstoneObelisk_Small", $"{tag}_Obelisk", obPos, yaw, 0.8f, 0.8f, 0.90f, palette);
            TryPlaceLivingProp(parent, "Ch3_SandStone_StepCluster", $"{tag}_Steps", obPos + inward * 2.85f + tangent * 1.4f, Quaternion.Euler(0f, yawDeg + 18f, 0f), 1.4f, 1.1f, 1.30f, palette);
        }

        private static void TryPlaceBunting(Transform parent, string name, Vector3[] ctrl, float dist, Dictionary<string, Material> palette)
        {
            var f = Chapter3LaneSymmetry.SampleFrameAtDist(ctrl, dist);
            if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(f.Center.x, f.Center.z, f.Center.y, out float cy)) return;
            Vector3 pL = f.Offset(-4.2f, 0f, 0f);
            Vector3 pR = f.Offset( 4.2f, 0f, 0f);
            if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(pL.x, pL.z, cy, out float ly)
                || !Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(pR.x, pR.z, cy, out float ry))
                return;
            if (Mathf.Abs(ly - cy) > 1.2f || Mathf.Abs(ry - cy) > 1.2f) return;
            if (!Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(pL.x, ly, pL.z), f.YawRot, 0.5f, 0.5f, ly, 0.9f)
                || !Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(pR.x, ry, pR.z), f.YawRot, 0.5f, 0.5f, ry, 0.9f))
                return;
            if (IsOccupied(new Vector3(pL.x, ly, pL.z), 0.7f, 0.3f) || IsOccupied(new Vector3(pR.x, ry, pR.z), 0.7f, 0.3f))
                return;

            float baseY = Mathf.Min(ly, ry);
            Vector3 center = new Vector3(f.Center.x, baseY, f.Center.z);
            var go = Chapter3CanyonObstaclesTool.InstantiateLivingProp("Ch3_WindBunting_Line", parent, name, center, f.YawRot, palette, addBoxCollider: false);
            RegisterOccupied(new Vector3(pL.x, ly, pL.z), 0.65f, name + "_L");
            RegisterOccupied(new Vector3(pR.x, ry, pR.z), 0.65f, name + "_R");
            if (go != null) go.transform.position = center;
        }

        private static bool TryPlaceLivingProp(Transform parent, string fbxName, string objName, Vector3 desiredPos, Quaternion rot, float halfX, float halfZ, float occRadius, Dictionary<string, Material> palette)
        {
            if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(desiredPos.x, desiredPos.z, desiredPos.y, out float gy))
                return false;
            Vector3 pos = new Vector3(desiredPos.x, gy, desiredPos.z);
            if (Mathf.Abs(gy - desiredPos.y) > 2.2f) return false;
            // Strict maxDy=0.32f prevents any prop from straddling corner rock stacks or arena gallery steps (0.34..0.88m)!
            if (!Chapter3LaneSymmetry.IsFootprintGrounded(pos, rot, halfX * 0.85f, halfZ * 0.85f, gy, 0.32f))
                return false;
            if (IsOccupied(pos, occRadius, pad: 0.25f)) return false;

            Chapter3CanyonObstaclesTool.InstantiateLivingProp(fbxName, parent, objName, pos, rot, palette, addBoxCollider: false);
            RegisterOccupied(pos, occRadius, objName);
            return true;
        }

        private static Material EnsureParticleDustMaterial(string name, Color tint)
        {
            string path = $"{Chapter3CanyonAtmosphereBuilder.MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (sh == null) return mat;
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TearawayCanyonKit/Textures/Tex_Ch3_DustPuff.png");
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 10;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureChasmHazeMaterial(string name, Color tint)
        {
            string path = $"{Chapter3CanyonAtmosphereBuilder.MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            if (sh == null) return mat;
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            else mat.shader = sh;

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 2;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureSunShaftMaterial()
        {
            string matPath = $"{Chapter3CanyonAtmosphereBuilder.MatDir}/Mat_Ch3_SunShaftBeam.mat";
            Shader sh = Shader.Find("PolyAndOlly/Ch3_SunShaftBeam");
            if (sh == null)
            {
                Debug.LogWarning("[Chapter3CanyonDressingBuilder] Missing shader PolyAndOlly/Ch3_SunShaftBeam");
                return null;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;
            mat.SetColor("_BaseColor", new Color(1.00f, 0.88f, 0.58f, 0.28f));
            mat.SetFloat("_Softness", 1.65f);
            mat.SetFloat("_NoiseScale", 3.2f);
            mat.SetFloat("_ScrollSpeed", 0.08f);
            mat.SetFloat("_Strength", 1.32f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildSunShaftGodRays(Transform parent)
        {
            var shaftMat = EnsureSunShaftMaterial();
            if (shaftMat == null) return;
            var root = new GameObject("SunShaftGodRays").transform;
            root.SetParent(parent, false);

            // Beams fan diagonally upper-right crest -> lower-left chasm floor & face camera sightline cleanly!
            Vector3 beamAxis = new Vector3(0.76f, 0.58f, 0.28f).normalized; // Quad +Y tilts visibly across chasm!
            Vector3 lookToCam = new Vector3(-0.18f, 0.08f, -0.98f).normalized;
            Vector3 rightSide = Vector3.Cross(lookToCam, beamAxis).normalized;
            Vector3 faceNormal = Vector3.Cross(beamAxis, rightSide).normalized;
            Quaternion beamRot = Quaternion.LookRotation(faceNormal, beamAxis);

            (Vector3 pos, float w, float h, float yawSpin)[] vistas =
            {
                // Z0 Arrival & MirageIntro (matching user cinematic reference hero angle!)
                (new Vector3(-16f, 16f, -90f), 34f, 130f,   0f),
                (new Vector3(-34f, 14f, -56f), 38f, 142f,   8f),
                (new Vector3(  8f, 22f, -44f), 34f, 130f,  -6f),
                (new Vector3( 36f, 24f,  -6f), 34f, 132f,   5f),
                // Adv 1 BoneRib & pure abyss OasisFerry
                (new Vector3( 22f, 28f, 132f), 36f, 136f,  -6f),
                (new Vector3(-40f, 30f, 238f), 38f, 144f,   8f),
                (new Vector3(-72f, 32f, 288f), 36f, 138f,  -8f),
                (new Vector3(-42f, 36f, 412f), 34f, 132f,   5f),
                // Fase 2 pure abyss chasm
                (new Vector3(-46f, 40f, 532f), 40f, 150f,   4f),
                // Adv 2 Wind Corridor & Gorge
                (new Vector3(  4f, 46f, 624f), 38f, 142f,  -8f),
                (new Vector3( 52f, 52f, 734f), 40f, 148f,   8f),
                // Adv 3 Hoodoos & Victory Summit
                (new Vector3( 36f, 62f, 1140f), 38f, 144f, -6f),
                (new Vector3(-38f, 66f, 1262f), 40f, 148f,  8f),
                (new Vector3(  8f, 74f, 1362f), 42f, 152f,  0f),
            };

            for (int i = 0; i < vistas.Length; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"SunShaft_{i}";
                q.transform.SetParent(root, false);
                q.transform.position = vistas[i].pos;
                q.transform.rotation = beamRot * Quaternion.Euler(0f, vistas[i].yawSpin, 0f);
                q.transform.localScale = new Vector3(vistas[i].w, vistas[i].h, 1f);
                var c = q.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = shaftMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private static void PlaceDeckPebbles(Transform parent, Dictionary<string, Material> palette)
        {
            Material rockLight = palette.TryGetValue("Mat_Ch3_SandstoneLight", out var sl) ? sl : null;
            Material rockMid = palette.TryGetValue("Mat_Ch3_SandstoneMid", out var sm) ? sm : null;
            Material rockDark = palette.TryGetValue("Mat_Ch3_Terracotta", out var tr) ? tr : null;
            var root = new GameObject("DeckPebbleChips").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(7703);

            void Scatter(Vector3[] ctrl, float sStart, float sEnd, float step)
            {
                for (float s = sStart; s < sEnd; s += step)
                {
                    var f = Chapter3LaneSymmetry.SampleFrameAtDist(ctrl, s);
                    float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                    float lat = side * (float)(2.4 + rng.NextDouble() * 1.9);
                    Vector3 p = f.Offset(lat, 0f, 0f);
                    if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(p.x, p.z, f.Center.y, out float gy)) continue;
                    if (Mathf.Abs(gy - f.Center.y) > 0.6f) continue;
                    p.y = gy;
                    var chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    chip.name = "PebbleChip";
                    chip.transform.SetParent(root, false);
                    float w = (float)(0.26 + rng.NextDouble() * 0.42);
                    float h = (float)(0.07 + rng.NextDouble() * 0.08);
                    float d = (float)(0.24 + rng.NextDouble() * 0.36);
                    chip.transform.position = p + Vector3.up * (h * 0.32f);
                    chip.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                    chip.transform.localScale = new Vector3(w, h, d);
                    Object.DestroyImmediate(chip.GetComponent<Collider>());
                    var mr = chip.GetComponent<MeshRenderer>();
                    int pick = rng.Next(3);
                    mr.sharedMaterial = pick == 0 ? rockLight : (pick == 1 ? rockMid : rockDark);
                    mr.receiveShadows = true;
                }
            }
            Scatter(Chapter3LaneSymmetry.Z0Ctrl, 14f, 232f, 16f);
            Scatter(Chapter3LaneSymmetry.Adv1Ctrl, 14f, 452f, 20f);
            Scatter(Chapter3LaneSymmetry.Adv2Ctrl, 16f, 454f, 22f);
            Scatter(Chapter3LaneSymmetry.Adv3Ctrl, 18f, 466f, 22f);
        }

        private static void BuildChasmDepthAtmosphere(Transform parent)
        {
            var puffMat = EnsureParticleDustMaterial("Mat_Ch3_DustPuff", new Color(0.98f, 0.78f, 0.54f, 0.85f));
            var hazeRoot = new GameObject("ChasmHazeLayers").transform;
            hazeRoot.SetParent(parent, false);

            // 1. 3 Lapis kabut kedalaman jurang TRANSLUCENT (agar bukit pasir faceted di dasar jurang tetap terbaca jelas!)
            (float y, Color col, string nm)[] layers =
            {
                (-50f, new Color(0.88f, 0.68f, 0.52f, 0.16f), "Ch3_ChasmHaze_Deep"),
                (-24f, new Color(0.94f, 0.76f, 0.58f, 0.10f), "Ch3_ChasmHaze_Mid"),
                ( -7f, new Color(0.98f, 0.84f, 0.64f, 0.05f), "Ch3_ChasmHaze_Upper"),
            };
            foreach (var lyr in layers)
            {
                var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
                plane.name = lyr.nm;
                plane.transform.SetParent(hazeRoot, false);
                plane.transform.position = new Vector3(0f, lyr.y, 620f);
                plane.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                plane.transform.localScale = new Vector3(760f, 1940f, 1f);
                var col = plane.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
                var mr = plane.GetComponent<MeshRenderer>();
                mr.sharedMaterial = EnsureChasmHazeMaterial($"Mat_{lyr.nm}", lyr.col);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            // 2. 18 Kepulan kabut/debu gurun lembut di dalam jurang (tidak menutup siluet bukit pasir!)
            var smokeRoot = new GameObject("GorgeSmokePlumes").transform;
            smokeRoot.SetParent(parent, false);
            Vector3[] plumeCoords =
            {
                new Vector3(-18f, -28f, -108f), new Vector3( 12f, -26f,  -54f),
                new Vector3( 46f, -24f,   12f), new Vector3(-24f, -20f,  112f),
                new Vector3(-28f, -18f,  168f), new Vector3(-68f, -16f,  238f),
                new Vector3(-52f, -14f,  280f), new Vector3(-32f, -12f,  390f),
                new Vector3(-58f,  -6f,  527f), new Vector3(-36f,  -8f,  580f),
                new Vector3(  8f,  -8f,  624f), new Vector3( 66f,  -4f,  728f),
                new Vector3( 66f,   4f,  860f), new Vector3( 36f,   8f, 1020f),
                new Vector3( 26f,  12f, 1105f), new Vector3(-24f,  16f, 1210f),
                new Vector3(-38f,  18f, 1285f), new Vector3(  0f,  20f, 1348f),
            };
            for (int i = 0; i < plumeCoords.Length; i++)
            {
                SpawnSmokePlume(smokeRoot, $"GorgeSmoke_{i}", plumeCoords[i], new Vector3(110f, 14f, 120f), puffMat);
            }

            // 3. Debu emas lebih padat di sekitar jalur pemain + garis angin pasir cepat (Stretched Billboard!)
            SpawnAmbientDustRibbon(parent, "Dust_Z0",   new Vector3(12f, 10f,  -32f), new Vector3(108f, 12f, 168f), 52f, puffMat);
            SpawnAmbientDustRibbon(parent, "Dust_Adv1", new Vector3(-4f, 20f,  294f), new Vector3(128f, 15f, 352f), 64f, puffMat);
            SpawnAmbientDustRibbon(parent, "Dust_Adv2", new Vector3( 4f, 35f,  745f), new Vector3(140f, 16f, 346f), 90f, puffMat);
            SpawnAmbientDustRibbon(parent, "Dust_Adv3", new Vector3( 0f, 52f, 1220f), new Vector3(140f, 18f, 336f), 70f, puffMat);

            SpawnWindStreaks(parent, "WindStreaks_Z0",   new Vector3(12f,  8f,  -32f), new Vector3(104f,  9f, 160f), 26f,  9.5f, puffMat);
            SpawnWindStreaks(parent, "WindStreaks_Adv1", new Vector3(-4f, 18f,  294f), new Vector3(118f, 11f, 340f), 34f, 11.5f, puffMat);
            SpawnWindStreaks(parent, "WindStreaks_Adv2", new Vector3( 4f, 32f,  745f), new Vector3(132f, 12f, 336f), 56f, 15.5f, puffMat);
            SpawnWindStreaks(parent, "WindStreaks_Adv3", new Vector3( 0f, 48f, 1220f), new Vector3(132f, 12f, 326f), 38f, 12.5f, puffMat);

            // 4. Diagonal volumetric-look crepuscular sun-shaft god rays across key vistas!
            BuildSunShaftGodRays(parent);
        }

        private static void SpawnSmokePlume(Transform parent, string name, Vector3 center, Vector3 boxScale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = 44;
            main.startLifetime = new ParticleSystem.MinMaxCurve(11.0f, 15.0f);
            main.startSpeed = 0.7f;
            main.startSize = new ParticleSystem.MinMaxCurve(32.0f, 54.0f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.95f, 0.72f, 0.50f, 0.14f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 3.4f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = boxScale;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(1.8f, 3.4f);
            vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.75f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.88f, 0.64f, 0.44f), 0f), new GradientColorKey(new Color(0.98f, 0.76f, 0.52f), 0.5f), new GradientColorKey(new Color(0.76f, 0.52f, 0.40f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.80f, 0.28f), new GradientAlphaKey(0.70f, 0.72f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = grad;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void SpawnAmbientDustRibbon(Transform parent, string name, Vector3 center, Vector3 boxScale, float rate, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = 260;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = 1.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.35f);
            main.startColor = new Color(1.00f, 0.84f, 0.58f, 0.44f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = boxScale;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(2.2f, 4.6f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.22f, 0.34f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void SpawnWindStreaks(Transform parent, string name, Vector3 center, Vector3 boxScale, float rate, float speedX, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.maxParticles = 140;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.0f, 3.2f);
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
            main.startColor = new Color(1.00f, 0.88f, 0.64f, 0.34f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = boxScale;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(speedX * 0.8f, speedX * 1.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.20f);
            vel.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.72f;
            r.lengthScale = 9.8f;
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void DressZoneByDist(
            Vector3[] ctrl, float sStart, float sEnd, float lanternSpacing, float lateralOffset,
            Transform lanterns, Transform foliage, Transform coins, Material coinMat,
            Dictionary<string, Material> palette, System.Random rng, string tag, bool isFoothills)
        {
            int pairIdx = 0;
            for (float s = sStart; s <= sEnd; s += lanternSpacing)
            {
                var f = Chapter3LaneSymmetry.SampleFrameAtDist(ctrl, s);
                if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(f.Center.x, f.Center.z, f.Center.y, out float floorCheck)) continue;
                f.Center = new Vector3(f.Center.x, floorCheck, f.Center.z);

                Vector3[] lanPos = new Vector3[2];
                bool bothLanternsGrounded = true;
                for (int si = 0; si < 2; si++)
                {
                    int side = (si == 0) ? -1 : 1;
                    Vector3 lp = f.Offset(side * lateralOffset, 0f, 0f);
                    if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(lp.x, lp.z, f.Center.y, out float ly)
                        || Mathf.Abs(ly - f.Center.y) > 1.2f
                        || !Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(lp.x, ly, lp.z), f.YawRot, 0.55f, 0.55f, ly, 0.35f)
                        || IsOccupied(new Vector3(lp.x, ly, lp.z), 0.90f))
                    {
                        bothLanternsGrounded = false;
                        break;
                    }
                    lanPos[si] = new Vector3(lp.x, ly, lp.z);
                }
                if (bothLanternsGrounded)
                {
                    for (int si = 0; si < 2; si++)
                    {
                        int side = (si == 0) ? -1 : 1;
                        var post = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_BrassLantern_Post", lanterns,
                            $"{tag}_Lantern_{pairIdx}_{(side < 0 ? "L" : "R")}", lanPos[si],
                            Quaternion.LookRotation(f.Forward, Vector3.up) * Quaternion.Euler(0f, side < 0 ? 0f : 180f, 0f), palette, false);
                        RegisterOccupied(lanPos[si], 0.95f, post.name);
                        var lightGo = new GameObject("WarmGlow");
                        lightGo.transform.SetParent(post.transform, false);
                        lightGo.transform.localPosition = new Vector3(0.72f, 2.85f, 0f);
                        var l = lightGo.AddComponent<Light>();
                        l.type = LightType.Point;
                        l.range = 10f;
                        l.intensity = 1.6f;
                        l.color = new Color(1.0f, 0.72f, 0.28f);
                    }
                }

                if (pairIdx % 2 == 0)
                {
                    int side = (pairIdx % 4 == 0) ? -1 : 1;
                    string pick = (isFoothills && s >= 120f)
                        ? (rng.NextDouble() < 0.55 ? "Ch3_DryPine_Transition" : "Ch3_SandstoneBoulder")
                        : PickDesertProp(rng);
                    float pr = GetPropRadius(pick);
                    Vector3 dp = f.Offset(side * (lateralOffset + 1.0f), 8f, 0f);
                    if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(dp.x, dp.z, f.Center.y, out float dy)
                        && Mathf.Abs(dy - f.Center.y) <= 1.2f
                        && Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(dp.x, dy, dp.z), f.YawRot, pr * 0.85f, pr * 0.85f, dy, 0.35f)
                        && !IsOccupied(new Vector3(dp.x, dy, dp.z), pr))
                    {
                        dp.y = dy;
                        var go = Chapter3CanyonObstaclesTool.InstantiateProp(pick, foliage, $"{tag}_Prop_{pairIdx}", dp,
                            Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f), palette, false);
                        RegisterOccupied(dp, pr, go.name);
                    }
                }

                if (pairIdx % 4 == 1)
                {
                    float br = GetPropRadius("Ch3_PennantBanner_Red");
                    Vector3 bp = f.Offset(-lateralOffset - 0.5f, -6f, 0f);
                    if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(bp.x, bp.z, f.Center.y, out float by)
                        && Mathf.Abs(by - f.Center.y) <= 1.2f
                        && Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(bp.x, by, bp.z), f.YawRot, 0.65f, 0.65f, by, 0.35f)
                        && !IsOccupied(new Vector3(bp.x, by, bp.z), br))
                    {
                        bp.y = by;
                        var go = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_PennantBanner_Red", foliage, $"{tag}_Banner_{pairIdx}", bp, f.YawRot, palette, false);
                        RegisterOccupied(bp, br, go.name);
                    }
                }

                pairIdx++;
            }

            // Koin pemandu rapat tiap 30m sepanjang arc-length S-Curve
            int trailIdx = 0;
            for (float s = sStart + 6f; s < sEnd - 12f; s += 30f)
            {
                var pts = new List<Vector3>();
                for (int i = 0; i < 3; i++)
                {
                    float cs = Mathf.Lerp(s, Mathf.Min(sEnd, s + 14f), i / 2f);
                    var cf = Chapter3LaneSymmetry.SampleFrameAtDist(ctrl, cs);
                    if (IsNearObstacleCore(cf.Center, 2.8f)) continue;
                    if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(cf.Center.x, cf.Center.z, cf.Center.y, out float cy))
                        pts.Add(new Vector3(cf.Center.x, cy + 0.85f, cf.Center.z));
                }
                if (pts.Count == 0) continue;
                var tGroup = new GameObject($"{tag}_CoinTrail_{trailIdx++}").transform;
                tGroup.SetParent(coins, false);
                for (int i = 0; i < pts.Count; i++)
                {
                    SpawnCoin(tGroup, $"Coin_{i + 1}", pts[i], coinMat);
                }
            }
        }

        private static void PlaceScenicClustersByDist(
            Vector3[] ctrl, float sStart, float sEnd, float spacing, float lateralBase,
            Transform foliage, Dictionary<string, Material> palette, System.Random rng, string tag, bool isFoothills)
        {
            int idx = 0;
            for (float s = sStart; s <= sEnd; s += spacing)
            {
                var f = Chapter3LaneSymmetry.SampleFrameAtDist(ctrl, s);
                if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(f.Center.x, f.Center.z, f.Center.y, out float cy)) { idx++; continue; }
                f.Center = new Vector3(f.Center.x, cy, f.Center.z);

                int side = (idx % 2 == 0) ? -1 : 1;
                string pick = (isFoothills && s >= 120f)
                    ? (rng.NextDouble() < 0.55 ? "Ch3_DryPine_Transition" : (rng.NextDouble() < 0.8 ? "Ch3_SandstoneBoulder" : "Ch3_DesertShrub_Tuft"))
                    : PickDesertProp(rng);
                float pr = GetPropRadius(pick);
                Vector3 mainPos = f.Offset(side * lateralBase, 0f, 0f);
                if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(mainPos.x, mainPos.z, cy, out float my)
                    && Mathf.Abs(my - cy) <= 1.2f
                    && Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(mainPos.x, my, mainPos.z), f.YawRot, pr * 0.85f, pr * 0.85f, my, 0.35f)
                    && !IsOccupied(new Vector3(mainPos.x, my, mainPos.z), pr))
                {
                    mainPos.y = my;
                    var go = Chapter3CanyonObstaclesTool.InstantiateProp(pick, foliage, $"{tag}_Vignette_{idx}", mainPos,
                        Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f), palette, false);
                    RegisterOccupied(mainPos, pr, go.name);

                    float tr = GetPropRadius("Ch3_DesertShrub_Tuft");
                    float sep = pr + tr + 1.55f;
                    Vector3 subPos = mainPos + f.Forward * sep;
                    if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(subPos.x, subPos.z, cy, out float sy)
                        && Mathf.Abs(sy - cy) <= 1.4f
                        && Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(subPos.x, sy, subPos.z), f.YawRot, 0.65f, 0.65f, sy, 0.9f)
                        && !IsOccupied(new Vector3(subPos.x, sy, subPos.z), tr))
                    {
                        subPos.y = sy;
                        var tgo = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_DesertShrub_Tuft", foliage, $"{tag}_Tuft_{idx}", subPos,
                            Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f), palette, false);
                        RegisterOccupied(subPos, tr, tgo.name);
                    }
                }

                if (idx % 2 == 1)
                {
                    float br = GetPropRadius("Ch3_PennantBanner_Red");
                    Vector3 bp = f.Offset(-side * lateralBase, 0f, 0f);
                    if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(bp.x, bp.z, cy, out float by)
                        && Mathf.Abs(by - cy) <= 1.5f
                        && Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(bp.x, by, bp.z), f.YawRot, 0.65f, 0.65f, by, 0.9f)
                        && !IsOccupied(new Vector3(bp.x, by, bp.z), br))
                    {
                        bp.y = by;
                        var bgo = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_PennantBanner_Red", foliage, $"{tag}_WaveBanner_{idx}", bp, f.YawRot, palette, false);
                        RegisterOccupied(bp, br, bgo.name);
                    }
                }

                idx++;
            }
        }

        private static void BuildWaveGateway(Transform foliage, string name, Vector3[] ctrl, float dist, float halfSpan, Dictionary<string, Material> palette)
        {
            var f = Chapter3LaneSymmetry.SampleFrameAtDist(ctrl, dist);
            if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(f.Center.x, f.Center.z, f.Center.y, out float cy)) return;
            f.Center = new Vector3(f.Center.x, cy, f.Center.z);

            Vector3 pL = Vector3.zero, pR = Vector3.zero;
            bool fit = false;
            float span = halfSpan;
            while (span >= 3.8f)
            {
                Vector3 cL = f.Offset(-span, 0f, 0f);
                Vector3 cR = f.Offset( span, 0f, 0f);
                if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(cL.x, cL.z, cy, out float ly)
                    && Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(cR.x, cR.z, cy, out float ry)
                    && Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(cL.x, ly, cL.z), f.YawRot, 0.80f, 0.80f, ly, 1.0f)
                    && Chapter3LaneSymmetry.IsFootprintGrounded(new Vector3(cR.x, ry, cR.z), f.YawRot, 0.80f, 0.80f, ry, 1.0f))
                {
                    pL = new Vector3(cL.x, ly, cL.z);
                    pR = new Vector3(cR.x, ry, cR.z);
                    fit = true;
                    break;
                }
                span -= 0.25f;
            }
            if (!fit) return;
            halfSpan = span;

            var gw = new GameObject(name).transform;
            gw.SetParent(foliage, false);
            gw.position = f.Center;
            gw.rotation = f.YawRot;

            var colL = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_RuinedArch_Pillar", gw, "Pillar_L", pL, f.YawRot, palette, false);
            colL.transform.localScale = new Vector3(1.35f, 1.45f, 1.35f);
            var colR = Chapter3CanyonObstaclesTool.InstantiateProp("Ch3_RuinedArch_Pillar", gw, "Pillar_R", pR, f.YawRot, palette, false);
            colR.transform.localScale = new Vector3(1.35f, 1.45f, 1.35f);
            RegisterOccupied(pL, 1.45f, $"{name}_Pillar_L");
            RegisterOccupied(pR, 1.45f, $"{name}_Pillar_R");

            float lintelLocalY = 7.10f;
            var pRend = colL.GetComponentInChildren<Renderer>();
            if (pRend != null) lintelLocalY = (pRend.bounds.max.y - gw.position.y) - 0.08f;
            Vector3 lintelWorld = gw.TransformPoint(new Vector3(0f, lintelLocalY, 0f));
            var beam = Chapter3CanyonObstaclesTool.InstantiateMechanic("Ch3_Gateway_Lintel", gw, "Gateway_Lintel",
                lintelWorld, f.YawRot, palette, addBoxCollider: false);
            beam.transform.localScale = new Vector3((halfSpan * 2.0f + 2.4f) / 13.2f, 1.0f, 1.0f);
        }

        private static void PlaceCoinArcLane(Transform parent, string name, Vector3[] ctrl, float zA, float zB, float apexBoost, int count, Material coinMat)
        {
            var a = Chapter3LaneSymmetry.SampleFrameAtZ(ctrl, zA).Grounded().Center;
            var b = Chapter3LaneSymmetry.SampleFrameAtZ(ctrl, zB).Grounded().Center;
            PlaceCoinArc(parent, name, a, b, apexBoost, count, coinMat);
        }

        private static void PlaceCoinArc(Transform parent, string name, Vector3 fromPos, Vector3 toPos, float apexBoost, int count, Material coinMat)
        {
            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 1f) / (count + 1f);
                Vector3 p = Vector3.Lerp(fromPos, toPos, t);
                p.y += Mathf.Sin(t * Mathf.PI) * apexBoost + 0.9f;
                SpawnCoin(grp, $"Coin_{i + 1}", p, coinMat);
            }
        }

        private static void SpawnCoin(Transform parent, string name, Vector3 pos, Material coinMat)
        {
            var coin = Chapter3CanyonObstaclesTool.InstantiateMechanic("Ch3_StarCoin_Desert", parent, name,
                pos, Quaternion.identity, _activePalette, addBoxCollider: false);
            var col = coin.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.56f;
            coin.AddComponent<Chapter1.AdventureObstacles.SimpleCollectibleBreadcrumb>();
        }

        private static void SeedOccupancyRegistry()
        {
            _occupied.Clear();
            foreach (var p in Object.FindObjectsByType<Chapter3.AdventureObstacles.RuinShockwavePillar>(FindObjectsInactive.Include))
                RegisterOccupied(p.transform.position, 2.2f, p.name);
            foreach (var m in Object.FindObjectsByType<Chapter3.AdventureObstacles.MirageRelayBridge>(FindObjectsInactive.Include))
            {
                foreach (Transform ch in m.transform)
                {
                    if (ch.name.EndsWith("_Altar_S") || ch.name.EndsWith("_Altar_N"))
                        RegisterOccupied(ch.position, 2.0f, ch.name);
                }
            }
            foreach (var qs in Object.FindObjectsByType<Chapter3.AdventureObstacles.QuicksandSinkSlab>(FindObjectsInactive.Include))
                RegisterOccupied(qs.transform.position, 3.2f, qs.name);
            foreach (var fs in Object.FindObjectsByType<Chapter3.AdventureObstacles.SandstoneFerrySlab>(FindObjectsInactive.Include))
            {
                RegisterOccupied(fs.PointA, 3.5f, fs.name + "_A");
                RegisterOccupied(fs.PointB, 3.5f, fs.name + "_B");
            }
            foreach (var bp in Object.FindObjectsByType<Chapter1.AdventureObstacles.BouncyPadObstacle>(FindObjectsInactive.Include))
                RegisterOccupied(bp.transform.position, 2.3f, bp.name);
            foreach (var w in Object.FindObjectsByType<Chapter1.AdventureObstacles.PeriodicWindZoneObstacle>(FindObjectsInactive.Include))
            {
                var tw = GameObject.Find(w.name + "_Tower");
                if (tw != null) RegisterOccupied(tw.transform.position, 2.2f, tw.name);
            }
            foreach (var tmp in Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tmp.transform.parent != null && tmp.transform.parent.name.EndsWith("_Sign"))
                    RegisterOccupied(tmp.transform.parent.position, 3.2f, tmp.transform.parent.name);
            }
            foreach (var cp in Object.FindObjectsByType<Chapter1.Common.SimpleCheckpoint>(FindObjectsInactive.Include))
            {
                var bn = cp.transform.Find("CheckpointBanner_Visual");
                if (bn != null) RegisterOccupied(bn.position, 1.35f, cp.name + "_Banner");
            }
            foreach (var tf in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (tf.name.StartsWith("NPC_Tutorial_Ch3_")) RegisterOccupied(tf.position, 1.9f, tf.name);
                else if (tf.name == "VictorySeal_Poly" || tf.name == "VictorySeal_Olly") RegisterOccupied(tf.position, 2.0f, tf.name);
            }
        }

        private static void RegisterOccupied(Vector3 pos, float radius, string tag) => _occupied.Add((pos, radius, tag));

        private static bool IsOccupied(Vector3 pos, float radius, float pad = 0.45f)
        {
            for (int i = 0; i < _occupied.Count; i++)
            {
                Vector3 d = _occupied[i].pos - pos;
                d.y = 0f;
                float minD = _occupied[i].radius + radius + pad;
                if (d.sqrMagnitude < minD * minD) return true;
            }
            return false;
        }

        private static float GetPropRadius(string fbxName)
        {
            if (fbxName.Contains("Lantern")) return 0.90f;
            if (fbxName.Contains("Banner")) return 0.95f;
            if (fbxName.Contains("Tuft")) return 0.75f;
            if (fbxName.Contains("Cactus")) return 1.25f;
            if (fbxName.Contains("Acacia")) return 2.25f;
            if (fbxName.Contains("DryPine")) return 1.85f;
            if (fbxName.Contains("Boulder")) return 1.65f;
            if (fbxName.Contains("Pillar")) return 1.35f;
            return 1.25f;
        }

        private static bool IsNearAnySign(Vector3 pos, float minDist)
        {
            float sq = minDist * minDist;
            foreach (var tmp in Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tmp.transform.parent == null || !tmp.transform.parent.name.EndsWith("_Sign")) continue;
                Vector3 d = tmp.transform.parent.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude < sq) return true;
            }
            return false;
        }

        private static bool IsNearObstacleCore(Vector3 pos, float minDist)
        {
            float sq = minDist * minDist;
            foreach (var p in Object.FindObjectsByType<Chapter3.AdventureObstacles.RuinShockwavePillar>(FindObjectsInactive.Exclude))
            {
                Vector3 d = p.transform.position - pos;
                d.y = 0f;
                if (d.sqrMagnitude < sq) return true;
            }
            foreach (var m in Object.FindObjectsByType<Chapter3.AdventureObstacles.MirageRelayBridge>(FindObjectsInactive.Exclude))
            {
                foreach (Transform child in m.transform)
                {
                    if (!child.name.EndsWith("_Altar_S") && !child.name.EndsWith("_Altar_N")) continue;
                    Vector3 d = child.position - pos;
                    d.y = 0f;
                    if (d.sqrMagnitude < sq) return true;
                }
            }
            return false;
        }

        private static string PickDesertProp(System.Random rng)
        {
            double r = rng.NextDouble();
            if (r < 0.25) return "Ch3_SaguaroCactus_Paper";
            if (r < 0.45) return "Ch3_AcaciaTree_Paper";
            if (r < 0.65) return "Ch3_DesertShrub_Tuft";
            if (r < 0.85) return "Ch3_SandstoneBoulder";
            return "Ch3_RuinedArch_Pillar";
        }
    }
}
#endif
