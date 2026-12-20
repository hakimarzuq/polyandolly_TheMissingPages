#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using Chapter1.AdventureObstacles;
using Chapter2.Environment;
using PolyAndOlly.Audio;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder M4 Chapter 2 Orthogonal (90° Grid Edition):
    /// - Memasang 9 Living Snow Props (Tenda, Api Unggun + Light flicker, Banner, Bunting, Snowman,
    ///   Crystal Cluster, Birch Cluster, Glacier Arch) sepanjang plaza & tepi koridor 90°.
    /// - Mengaplikasikan PolyAndOlly/Ch2_WindSwayLit pada kain bendera, bunting, tenda, & kanopi pohon.
    /// - Memasang Ch2LivingSnowController, 3-lapis ChasmMistLayers (-12m/-32m/-52m), & jejak Koin Ch1 konsisten.
    /// </summary>
    public static class Chapter2OrthogonalDressingBuilder
    {
        private const string LivingPropDir = "Assets/TearawaySnowKit/Models/LivingProps";
        private const string SnowPropDir = "Assets/TearawaySnowKit/Models/Props";
        private const string MatDir = "Assets/Materials/Chapter2/SnowValley";

        [MenuItem("Tools/Poly & Olly/Chapter 2 Orthogonal/3. Build Living Snow Dressing + Coins + Chasm Mist (M4)", priority = 4)]
        public static void BuildDressingAndMistMenu()
        {
            BuildM4Dressing();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        public static void BuildM4Dressing()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            Physics.SyncTransforms();

            foreach (var oldName in new[] { "Ch2_TearawaySnow_Dressing", "Ch2_ChasmMistLayers", "Ch2_LivingSnowCoordinator" })
            {
                var old = GameObject.Find(oldName);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }

            var dressRoot = new GameObject("Ch2_TearawaySnow_Dressing").transform;
            var propsRoot = new GameObject("Ch2_LivingSnow_Props").transform;
            propsRoot.SetParent(dressRoot, false);
            var coinsRoot = new GameObject("Ch2_Wayfinding_Coins").transform;
            coinsRoot.SetParent(dressRoot, false);

            var fireLights = new List<Light>();
            var lanternLights = new List<Light>();
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>("Assets/Resources/Audio/AudioLibrary.asset");
            AudioMixerGroup ambGroup = lib != null ? lib.sfxAmbienceGroup : null;
            var audioRoot = new GameObject("Ch2_AlpineAudio3D").transform;
            audioRoot.SetParent(dressRoot, false);
            var hearthClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/AMB_Ch2_HearthCrackle.wav");

            Shader windShader = Shader.Find("PolyAndOlly/Ch2_WindSwayLit");
            var windMats = BuildWindSwayMaterials(windShader);

            // 1. Place Living Snow Camps (Expedition Tent + Warm Hearth + Banner + Snowman) at key rest hubs
            (string tag, Vector3 pos, float yawDeg)[] camps =
            {
                ("Z0_Summit",   new Vector3(  0f, 16f,   66f),   0f),
                ("Adv1_C1",     new Vector3(590f,  4f,  296f), -90f),
                ("Adv2_C2",     new Vector3(168f, 12f,  730f),   0f),
                ("Adv3_C2",     new Vector3(-72f, 26f,  808f),   0f),
                ("Adv4_Merge",  new Vector3( 96f,  8f, 1660f),   0f),
            };

            foreach (var c in camps)
            {
                var f = Chapter2GridSymmetry.FrameFromYaw(c.pos, c.yawDeg);
                Vector3 tentPos = f.Offset(-7.2f, -4.5f); tentPos.y = Chapter2GridSymmetry.SnapFloorY(tentPos.x, tentPos.z, c.pos.y);
                var tent = SpawnLivingProp("Ch2_ExpeditionTent_Snow", propsRoot, $"CampTent_{c.tag}", tentPos, Quaternion.Euler(0f, c.yawDeg + 25f, 0f), palette);
                ApplyWindToRenderer(tent, windMats, mode: 6f, "Mat_Ch2_Solid_CrimsonCloth", "Mat_Ch2_Solid_ClothCream");

                Vector3 hearthPos = f.Offset(-5.0f, -1.5f); hearthPos.y = Chapter2GridSymmetry.SnapFloorY(hearthPos.x, hearthPos.z, c.pos.y);
                var hearth = SpawnLivingProp("Ch2_CampHearth_StonePit", propsRoot, $"CampHearth_{c.tag}", hearthPos, Quaternion.identity, palette);
                if (hearth != null)
                {
                    var hl = AddWarmLight(hearth.transform, "HearthFlameLight", new Vector3(0f, 1.35f, 0f), new Color(1.0f, 0.65f, 0.24f), 2.8f, 15f);
                    fireLights.Add(hl);
                    if (hearthClip != null)
                        CreateLoopAudioSource(audioRoot, $"Hearth_Audio_{c.tag}", hearthPos + Vector3.up * 0.6f, hearthClip, ambGroup, 1f, 2.5f, 20f, 0.55f);
                }

                Vector3 smPos = f.Offset(+7.5f, +2.0f); smPos.y = Chapter2GridSymmetry.SnapFloorY(smPos.x, smPos.z, c.pos.y);
                SpawnLivingProp("Ch2_SnowmanGuide_Origami", propsRoot, $"Snowman_{c.tag}", smPos, Quaternion.Euler(0f, c.yawDeg + 180f, 0f), palette);

                Vector3 bnPos = f.Offset(+7.8f, -5.5f); bnPos.y = Chapter2GridSymmetry.SnapFloorY(bnPos.x, bnPos.z, c.pos.y);
                var banner = SpawnLivingProp("Ch2_FrostBanner_Post", propsRoot, $"Banner_{c.tag}", bnPos, Quaternion.Euler(0f, c.yawDeg + 90f, 0f), palette);
                ApplyWindToRenderer(banner, windMats, mode: 2f, "Mat_Ch2_Solid_CrimsonCloth", "Mat_Ch2_Solid_GoldLeaf");

                Vector3 crPos = f.Offset(-7.8f, +1.5f); crPos.y = Chapter2GridSymmetry.SnapFloorY(crPos.x, crPos.z, c.pos.y);
                SpawnLivingProp("Ch2_ExpeditionCrate_Stack", propsRoot, $"Crates_{c.tag}", crPos, Quaternion.Euler(0f, c.yawDeg - 18f, 0f), palette);

                Vector3 brPos = f.Offset(+8.2f, -1.6f); brPos.y = Chapter2GridSymmetry.SnapFloorY(brPos.x, brPos.z, c.pos.y);
                var brazier = SpawnLivingProp("Ch2_FrozenBrazier_Stand", propsRoot, $"CampBrazier_{c.tag}", brPos, Quaternion.identity, palette);
                if (brazier != null)
                    fireLights.Add(AddWarmLight(brazier.transform, "BrazierGlow", new Vector3(0f, 1.85f, 0f), new Color(1.0f, 0.58f, 0.22f), 1.9f, 12f));
            }

            // 2. Overhead Bunting Lines & Glacier Gates spanning 12m cardinal corridors
            (string tag, Vector3 pos, float yawDeg)[] gates =
            {
                ("Z0_Warmup",   new Vector3(  0f, 15f,   28f),   0f),
                ("Adv1_Skate",  new Vector3(590f,  4f,  244f),   0f),
                ("Adv2_Skate",  new Vector3(-32f, 11.2f, 730f),  90f),
                ("Adv3_Ridge",  new Vector3( 44f, 26f,  942f),  90f),
                ("Adv4_Slope",  new Vector3( 96f,  6f, 1702f),   0f),
            };
            for (int i = 0; i < gates.Length; i++)
            {
                var g = gates[i];
                float gy = Chapter2GridSymmetry.SnapFloorY(g.pos.x, g.pos.z, g.pos.y);
                string assetName = (i % 2 == 0) ? "Ch2_GlacierGate_Arch" : "Ch2_SnowBunting_Line";
                var inst = SpawnLivingProp(assetName, propsRoot, $"{assetName}_{g.tag}",
                    new Vector3(g.pos.x, gy, g.pos.z), Quaternion.Euler(0f, g.yawDeg, 0f), palette);
                if (assetName == "Ch2_SnowBunting_Line")
                    ApplyWindToRenderer(inst, windMats, mode: 5f, "Mat_Ch2_Solid_CrimsonCloth", "Mat_Ch2_Solid_IceFacetMid", "Mat_Ch2_Solid_GoldLeaf");
            }

            // 3. Symmetrical Trees (Birch Cluster, SnowPine_Tree), Crystal Clusters, Braziers, Crates & Lanterns along Plazas
            int idx = 0;
            foreach (var pl in Chapter2GridSymmetry.AllPlazas)
            {
                idx++;
                float lx = pl.HalfX - 1.6f;
                float lz = pl.HalfZ - 1.6f;

                // Twin corner Woven Lanterns on alternating plazas
                if (idx % 2 == 1)
                {
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        Vector3 lPos = pl.Center + new Vector3(sx * (lx - 0.6f), 0f, lz - 0.8f);
                        lPos.y = Chapter2GridSymmetry.SnapFloorY(lPos.x, lPos.z, pl.Center.y);
                        var lan = Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_WovenLantern", propsRoot, $"Lantern_{pl.Name}_{(sx < 0 ? "L" : "R")}",
                            lPos, Quaternion.identity, true, palette);
                        if (lan != null)
                            lanternLights.Add(AddWarmLight(lan.transform, "LanternGlow", new Vector3(0f, 2.2f, 0f), new Color(1.0f, 0.72f, 0.25f), 1.9f, 14f));
                    }
                }

                // Multi-corner SnowPine, Redesigned Birch Cluster, & Crystal Cluster dressing (keep corridors, camps & chute exits clear)
                bool isStation = pl.Name.StartsWith("P_F");
                bool isCampPlaza = pl.Name == "P0_Summit" || pl.Name == "P_Adv1_C1" || pl.Name == "P_Adv2_C2" || pl.Name == "P_Adv3_C2" || pl.Name == "P_Adv4_Merge";
                bool allowTallTree = pl.HalfX >= 10f && pl.HalfZ >= 10f && !pl.Name.Contains("Adv3") && !pl.Name.Contains("Socket") && !isStation;
                Vector3[] cornerOffsets = allowTallTree
                    ? (isCampPlaza || pl.Name == "P_Adv2_C1"
                        ? new[] { new Vector3(-lx + 0.5f, 0f, lz - 0.8f), new Vector3(lx - 0.5f, 0f, lz - 0.8f) }
                        : new[]
                        {
                            new Vector3(-lx + 0.5f, 0f, -lz + 0.8f),
                            new Vector3( lx - 0.5f, 0f, -lz + 0.8f),
                            new Vector3(-lx + 0.5f, 0f,  lz - 0.8f),
                            new Vector3( lx - 0.5f, 0f,  lz - 0.8f),
                        })
                    : (isCampPlaza || pl.Name.Contains("Socket")
                        ? Array.Empty<Vector3>()
                        : new[] { new Vector3((idx % 2 == 0 ? -lx : lx), 0f, -lz + 1.2f) });

                for (int cIdx = 0; cIdx < cornerOffsets.Length; cIdx++)
                {
                    Vector3 flankPos = pl.Center + cornerOffsets[cIdx];
                    flankPos.y = Chapter2GridSymmetry.SnapFloorY(flankPos.x, flankPos.z, pl.Center.y);
                    int kind = (idx + cIdx) % 3;
                    if (allowTallTree && kind == 0)
                    {
                        var birch = SpawnLivingProp("Ch2_BirchSnow_Cluster", propsRoot, $"Birch_{pl.Name}_{cIdx + 1}",
                            flankPos, Quaternion.Euler(0f, (idx + cIdx) * 45f, 0f), palette);
                        ApplyWindToRenderer(birch, windMats, mode: 3f,
                            "Mat_Ch2_Solid_GoldLeaf", "Mat_Ch2_Solid_BirchGoldDark", "Mat_Ch2_Solid_SnowWhite", "Mat_Ch2_Solid_SnowSoft");
                    }
                    else if (allowTallTree && kind == 1)
                    {
                        var pine = SpawnLivingProp("Ch2_SnowPine_Tree", propsRoot, $"SnowPine_{pl.Name}_{cIdx + 1}",
                            flankPos, Quaternion.Euler(0f, (idx + cIdx) * 35f, 0f), palette);
                        if (pine == null)
                            pine = Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_SnowPine_Tree", propsRoot, $"SnowPine_{pl.Name}_{cIdx + 1}",
                                flankPos, Quaternion.Euler(0f, (idx + cIdx) * 35f, 0f), true, palette);
                        ApplyWindToRenderer(pine, windMats, mode: 3f, "Mat_Ch2_Solid_PineTeal", "Mat_Ch2_Solid_SnowWhite");
                    }
                    else
                    {
                        SpawnLivingProp("Ch2_CrystalCluster_Ice", propsRoot, $"Crystals_{pl.Name}_{cIdx + 1}",
                            flankPos, Quaternion.Euler(0f, (idx + cIdx) * 60f, 0f), palette);
                    }
                }

                // Coaster Stations get Expedition Crates + Warm Brazier Beacons
                if (isStation)
                {
                    Vector3 bPos = pl.Center + new Vector3(-lx + 1.2f, 0f, lz - 1.2f);
                    bPos.y = Chapter2GridSymmetry.SnapFloorY(bPos.x, bPos.z, pl.Center.y);
                    var stBrazier = SpawnLivingProp("Ch2_FrozenBrazier_Stand", propsRoot, $"StationBrazier_{pl.Name}", bPos, Quaternion.identity, palette);
                    if (stBrazier != null)
                        fireLights.Add(AddWarmLight(stBrazier.transform, "BrazierGlow", new Vector3(0f, 1.85f, 0f), new Color(1.0f, 0.58f, 0.22f), 1.9f, 14f));

                    Vector3 cPos = pl.Center + new Vector3(lx - 1.4f, 0f, -lz + 1.4f);
                    cPos.y = Chapter2GridSymmetry.SnapFloorY(cPos.x, cPos.z, pl.Center.y);
                    SpawnLivingProp("Ch2_ExpeditionCrate_Stack", propsRoot, $"StationCrates_{pl.Name}", cPos, Quaternion.Euler(0f, 22f, 0f), palette);
                }
            }

            // 3B. Rich Vista Forests & Frost Spires across the 12 Interior Mountain Mesas + Goa Es / Gorge framing
            BuildInteriorVistaGroves(propsRoot, fireLights, windMats, palette);

            // 4. Origami Scroll Clouds high overhead
            Vector3[] cloudPts =
            {
                new Vector3( 45f, 52f,  140f), new Vector3(440f, 48f,  295f),
                new Vector3(110f, 56f,  620f), new Vector3(-20f, 64f,  890f),
                new Vector3( 96f, 62f, 1280f), new Vector3( 96f, 46f, 1680f),
            };
            for (int c = 0; c < cloudPts.Length; c++)
            {
                var cl = Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_ScrollCloud", propsRoot, $"ScrollCloud_{c + 1}",
                    cloudPts[c], Quaternion.Euler(0f, (c % 2 == 0) ? 0f : 90f, 0f), false, palette);
                if (cl != null) cl.transform.localScale = Vector3.one * 1.45f;
            }

            // 5. Symmetrical Wayfinding Star Coin Arcs (using consistent Chapter 1 Coin mesh)
            SpawnCoinLine(coinsRoot, "Coins_Z0_Warmup",       new Vector3(0f, 14.8f, 14f),  new Vector3(0f, 16.8f, 42f), 5, arcLift: 0.4f);
            SpawnCoinLine(coinsRoot, "Coins_Z0_GeyserArc",    new Vector3(0f, 17.0f, 75f),  new Vector3(0f, 21.0f, 94f), 5, arcLift: 4.6f);
            SpawnCoinLine(coinsRoot, "Coins_Z0_Descent",      new Vector3(88f, 20.8f, 122f), new Vector3(88f, 9.0f, 172f), 7, arcLift: 0.5f);
            SpawnCoinLine(coinsRoot, "Coins_Adv1_Skate",      new Vector3(590f, 4.9f, 218f), new Vector3(590f, 4.9f, 272f), 8, arcLift: 0.0f);
            SpawnCoinLine(coinsRoot, "Coins_Adv1_OrigamiGap", new Vector3(416f, 4.2f, 296f), new Vector3(392f, 3.2f, 296f), 5, arcLift: 1.5f);
            SpawnCoinLine(coinsRoot, "Coins_Adv1_GeyserArc",  new Vector3(376f, 5.2f, 413f), new Vector3(376f, 11.2f, 438f), 5, arcLift: 4.8f);
            SpawnCoinLine(coinsRoot, "Coins_Adv2_River",      new Vector3(-52f, 12.9f, 556f), new Vector3(-52f, 12.9f, 608f), 7, arcLift: 0.3f);
            SpawnCoinLine(coinsRoot, "Coins_Adv2_Logs",       new Vector3(-52f, 13.0f, 640f), new Vector3(-52f, 13.2f, 712f), 8, arcLift: 1.4f);
            SpawnCoinChain(coinsRoot, "Coins_Adv2_DownhillSkate", new[]
            {
                new Vector3(-36f, 12.4f, 730f),
                new Vector3(-24f, 11.4f, 733.0f),
                new Vector3( -8f,  9.6f, 727.0f),
                new Vector3(  8f,  7.9f, 733.0f),
                new Vector3( 24f,  6.2f, 727.0f),
                new Vector3( 38f,  4.7f, 733.0f),
                new Vector3( 46f,  3.6f, 730.0f),
            });
            SpawnCoinLine(coinsRoot, "Coins_Adv3_Snowball",   new Vector3(40f, 16.0f, 808f), new Vector3(-50f, 26.8f, 808f), 10, arcLift: 0.4f);
            SpawnCoinLine(coinsRoot, "Coins_Adv3_TurbinArc",  new Vector3(-58f, 29.0f, 942f), new Vector3(-12f, 29.6f, 942f), 6, arcLift: 5.5f);
            SpawnCoinLine(coinsRoot, "Coins_Adv4_WestPattern", new Vector3(85f, 14.9f, 1538f), new Vector3(85f, 12.2f, 1582f), 7, arcLift: 0.3f);
            SpawnCoinLine(coinsRoot, "Coins_Adv4_Slope",      new Vector3(96f, 9.0f, 1676f), new Vector3(96f, 5.0f, 1720f), 6, arcLift: 0.4f);

            // 6. Three Layered Deep Chasm Mist Planes (Y = -12m, -32m, -52m)
            BuildChasmMistLayers();

            // 7. Wire Ch2LivingSnowController + Wind Gust + Glacial Stream + Ice Cave Audio
            AudioSource gustSrc = null;
            var gustClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/AMB_Ch2_BlizzardGustSwell.wav");
            if (gustClip != null)
                gustSrc = CreateLoopAudioSource(audioRoot, "WindGustSwell_Audio", Vector3.zero, gustClip, ambGroup, 0f, 1f, 100f, 0.06f);

            var streamClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/AMB_Ch2_GlacialStream.wav");
            if (streamClip != null)
                CreateLoopAudioSource(audioRoot, "GlacialStream_Audio_Mid", new Vector3(-52f, 2.2f, 582f), streamClip, ambGroup, 1f, 6f, 42f, 0.45f);

            var caveClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Ambience/AMB_Ch2_IceCaveDrone.wav");
            if (caveClip != null)
                CreateLoopAudioSource(audioRoot, "IceCave_Audio_GoaEs", new Vector3(376f, 4.0f, 355f), caveClip, ambGroup, 1f, 6f, 46f, 0.52f);

            var coordGo = new GameObject("Ch2_LivingSnowCoordinator");
            var coord = coordGo.AddComponent<Ch2LivingSnowController>();
            var snowParticles = new List<ParticleSystem>();
            var vfxObj = GameObject.Find("Ch2_SnowVFX_Particles");
            if (vfxObj != null) snowParticles.AddRange(vfxObj.GetComponentsInChildren<ParticleSystem>(true));
            coord.Configure(gustSrc, fireLights, lanternLights, snowParticles);
            EditorUtility.SetDirty(coord);
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=#93C5FD>[Chapter2OrthogonalDressingBuilder]</color> M4 selesai: Living Props + WindSwayLit + {fireLights.Count} Hearth Lights + {lanternLights.Count} Lantern Lights + 3 ChasmMistLayers!");
        }

        private static GameObject SpawnLivingProp(string fbxName, Transform parent, string instName, Vector3 pos, Quaternion rot, Dictionary<string, Material> palette)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{LivingPropDir}/{fbxName}.fbx");
            if (asset == null)
            {
                Debug.LogWarning($"[Chapter2OrthogonalDressingBuilder] Missing LivingProp FBX: {LivingPropDir}/{fbxName}.fbx");
                return null;
            }
            var go = UnityEngine.Object.Instantiate(asset, parent);
            go.name = instName;
            go.transform.SetPositionAndRotation(pos, rot);
            Chapter2SnowObstaclesTool.RemapMaterials(go, palette);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);

            // Pasang MeshCollider solid (non-convex agar gerbang/lengkung tetap berlubang) kecuali kain gantung/hiasan udara
            bool skipCollider = fbxName.IndexOf("Bunting", StringComparison.OrdinalIgnoreCase) >= 0
                || fbxName.IndexOf("Cloud", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!skipCollider)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                }
            }
            return go;
        }

        private static Dictionary<string, Material> BuildWindSwayMaterials(Shader windShader)
        {
            var dict = new Dictionary<string, Material>();
            if (windShader == null) return dict;

            void MakeWindMat(string baseMatKey, float pinMode, Color baseCol, float amp, float freq, float maskMin, float maskMax)
            {
                string matPath = $"{MatDir}/Wind_{baseMatKey}_{pinMode:0}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(windShader) { name = $"Wind_{baseMatKey}" };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else if (mat.shader != windShader)
                {
                    mat.shader = windShader;
                }
                mat.SetColor("_BaseColor", baseCol);
                mat.SetFloat("_WindPinMode", pinMode);
                mat.SetFloat("_WindAmp", amp);
                mat.SetFloat("_WindFreq", freq);
                mat.SetFloat("_WindMaskMin", maskMin);
                mat.SetFloat("_WindMaskMax", maskMax);
                EditorUtility.SetDirty(mat);
                dict[$"{baseMatKey}|{pinMode:0}"] = mat;
            }

            MakeWindMat("Mat_Ch2_Solid_CrimsonCloth", 2f, new Color(0.84f, 0.25f, 0.24f), 0.28f, 3.2f, 0.08f, 1.1f);
            MakeWindMat("Mat_Ch2_Solid_GoldLeaf",     2f, new Color(0.95f, 0.75f, 0.24f), 0.28f, 3.2f, 0.08f, 1.1f);
            MakeWindMat("Mat_Ch2_Solid_CrimsonCloth", 5f, new Color(0.84f, 0.25f, 0.24f), 0.22f, 3.4f, 0.04f, 0.55f);
            MakeWindMat("Mat_Ch2_Solid_IceFacetMid",  5f, new Color(0.35f, 0.72f, 0.85f), 0.22f, 3.4f, 0.04f, 0.55f);
            MakeWindMat("Mat_Ch2_Solid_GoldLeaf",     5f, new Color(0.95f, 0.75f, 0.24f), 0.22f, 3.4f, 0.04f, 0.55f);
            MakeWindMat("Mat_Ch2_Solid_CrimsonCloth", 6f, new Color(0.84f, 0.25f, 0.24f), 0.14f, 2.2f, 0.10f, 1.25f);
            MakeWindMat("Mat_Ch2_Solid_ClothCream",   6f, new Color(0.94f, 0.89f, 0.78f), 0.12f, 2.2f, 0.10f, 1.25f);
            MakeWindMat("Mat_Ch2_Solid_PineTeal",     3f, new Color(0.34f, 0.56f, 0.55f), 0.18f, 1.9f, 0.35f, 2.20f);
            MakeWindMat("Mat_Ch2_Solid_SnowWhite",    3f, new Color(0.93f, 0.95f, 0.97f), 0.16f, 1.9f, 0.35f, 2.20f);
            MakeWindMat("Mat_Ch2_Solid_GoldLeaf",     3f, new Color(0.95f, 0.75f, 0.24f), 0.18f, 2.1f, 0.25f, 1.80f);
            MakeWindMat("Mat_Ch2_Solid_BirchGoldDark",3f, new Color(0.78f, 0.56f, 0.16f), 0.18f, 2.1f, 0.25f, 1.80f);
            MakeWindMat("Mat_Ch2_Solid_SnowSoft",     3f, new Color(0.81f, 0.85f, 0.94f), 0.16f, 2.1f, 0.25f, 1.80f);
            return dict;
        }

        private static void ApplyWindToRenderer(GameObject go, Dictionary<string, Material> windMats, float mode, params string[] baseKeys)
        {
            if (go == null || windMats.Count == 0) return;
            var keySet = new HashSet<string>(baseKeys);
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string k = mats[i].name;
                    int sp = k.IndexOf(' ');
                    if (sp > 0) k = k.Substring(0, sp);
                    if (keySet.Contains(k) && windMats.TryGetValue($"{k}|{mode:0}", out var wMat))
                    {
                        mats[i] = wMat;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
            }
        }

        private static Light AddWarmLight(Transform parent, string name, Vector3 localPos, Color col, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        private static void SpawnCoinLine(Transform parent, string groupName, Vector3 a, Vector3 b, int count, float arcLift)
        {
            var grp = new GameObject(groupName).transform;
            grp.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 0.5f : (float)i / (count - 1);
                Vector3 pos = Vector3.Lerp(a, b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arcLift);
                CreateBreadcrumbCoin(grp, $"Coin_{i + 1}", pos);
            }
        }

        private static void SpawnCoinChain(Transform parent, string groupName, Vector3[] pts)
        {
            var grp = new GameObject(groupName).transform;
            grp.SetParent(parent, false);
            for (int i = 0; i < pts.Length; i++)
                CreateBreadcrumbCoin(grp, $"Coin_{i + 1}", pts[i]);
        }

        private static void CreateBreadcrumbCoin(Transform grp, string name, Vector3 pos)
        {
            var coin = new GameObject(name);
            coin.transform.SetParent(grp, false);
            coin.transform.position = pos;
            var sc = coin.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.72f;
            coin.AddComponent<SimpleCollectibleBreadcrumb>();
            Chapter2SnowObstaclesTool.ApplyChapter1CoinStyle(coin);
        }

        private static bool TryRaycastFloorY(float x, float z, float expectedY, out float hitY)
        {
            if (Physics.Raycast(new Vector3(x, expectedY + 4.5f, z), Vector3.down, out RaycastHit hit, 10.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                hitY = hit.point.y;
                return true;
            }
            hitY = expectedY;
            return false;
        }

        private static void BuildInteriorVistaGroves(
            Transform propsRoot, List<Light> fireLights, Dictionary<string, Material> windMats, Dictionary<string, Material> palette)
        {
            // 1. Safe non-blocking Winter Fence railings along verified grounded scenic plaza wings
            (Vector3 pos, float yawDeg)[] fences =
            {
                (new Vector3(-11.0f, 14f, -10.5f),   0f),
                (new Vector3( 11.0f, 14f, -10.5f),   0f),
                (new Vector3(178.5f, 12f, 722.5f),  90f),
                (new Vector3(178.5f, 12f, 737.5f),  90f),
                (new Vector3( 82.0f, 16f, 1477.5f),  0f),
                (new Vector3(110.0f, 16f, 1477.5f),  0f),
                (new Vector3( 82.0f,  8f, 1649.5f),  0f),
                (new Vector3(110.0f,  8f, 1649.5f),  0f),
            };
            for (int i = 0; i < fences.Length; i++)
            {
                var f = fences[i];
                if (!TryRaycastFloorY(f.pos.x, f.pos.z, f.pos.y, out float fy)) continue;
                SpawnLivingProp("Ch2_WinterFence_Railing", propsRoot, $"WinterFence_{i + 1:D2}",
                    new Vector3(f.pos.x, fy, f.pos.z), Quaternion.Euler(0f, f.yawDeg, 0f), palette);
            }

            // 2. Goa Es portal braziers & Frost Cliff Spires strictly grounded on terrain / river cliff crests
            Vector3[] brazierPts =
            {
                new Vector3(528f,  4f, 289.2f), new Vector3(528f,  4f, 302.8f),
                new Vector3(418f,  3f, 289.2f), new Vector3(418f,  3f, 302.8f),
                new Vector3(-58f, 12f, 535.0f), new Vector3(-46f, 12f, 535.0f),
            };
            for (int i = 0; i < brazierPts.Length; i++)
            {
                Vector3 bp = brazierPts[i];
                if (!TryRaycastFloorY(bp.x, bp.z, bp.y, out float by)) continue;
                bp.y = by;
                var bz = SpawnLivingProp("Ch2_FrozenBrazier_Stand", propsRoot, $"LandmarkBrazier_{i + 1:D2}", bp, Quaternion.identity, palette);
                if (bz != null)
                    fireLights.Add(AddWarmLight(bz.transform, "BrazierGlow", new Vector3(0f, 1.85f, 0f), new Color(1.0f, 0.58f, 0.22f), 2.1f, 15f));
            }

            Vector3[] spirePts =
            {
                new Vector3( 601f,  4f, 184f), new Vector3( 600f,  4f, 288f),
                new Vector3(-75.5f, 12f, 565f), new Vector3(-28.5f, 12f, 598f),
                new Vector3( 160f, 12f, 722f), new Vector3( 176f, 12f, 738f),
                new Vector3(  82f,  8f, 1652f), new Vector3( 110f,  8f, 1652f),
            };
            for (int i = 0; i < spirePts.Length; i++)
            {
                Vector3 sp = spirePts[i];
                if (!TryRaycastFloorY(sp.x, sp.z, sp.y, out float sy)) continue;
                sp.y = sy;
                var spire = SpawnLivingProp("Ch2_FrostCliff_SpireCluster", propsRoot, $"FrostSpire_{i + 1:D2}",
                    sp, Quaternion.Euler(0f, i * 47f, 0f), palette);
                if (spire != null) spire.transform.localScale = Vector3.one * 1.15f;
            }

            // 3. Vista Pine & Birch Groves atop all 12 Interior Mountain Mesas (fills alpine skyline!)
            (float x, float z, float topY, float rx, float rz)[] mesas =
            {
                ( 260f,   55f, 36f, 44f, 38f), ( 465f,   75f, 44f, 48f, 42f),
                ( 225f,  385f, 34f, 42f, 38f), ( 485f,  415f, 38f, 40f, 36f),
                ( 165f,  610f, 32f, 38f, 34f), ( 320f,  635f, 44f, 48f, 40f),
                ( -95f, 1160f, 48f, 52f, 58f), ( 245f, 1120f, 46f, 50f, 55f),
                ( 450f, 1260f, 58f, 62f, 68f), ( -75f, 1520f, 44f, 48f, 58f),
                ( 255f, 1540f, 50f, 52f, 60f), ( 460f, 1600f, 56f, 58f, 64f),
            };
            Vector2[] treeOffsets =
            {
                new Vector2(-0.36f, -0.28f), new Vector2( 0.34f, -0.26f),
                new Vector2(-0.28f,  0.32f), new Vector2( 0.32f,  0.30f),
                new Vector2( 0.02f, -0.05f), new Vector2(-0.48f,  0.04f),
            };
            for (int m = 0; m < mesas.Length; m++)
            {
                var mesa = mesas[m];
                for (int t = 0; t < treeOffsets.Length; t++)
                {
                    float tx = mesa.x + treeOffsets[t].x * mesa.rx * 0.58f;
                    float tz = mesa.z + treeOffsets[t].y * mesa.rz * 0.58f;
                    float ty = Chapter2GridSymmetry.SnapFloorY(tx, tz, mesa.topY);
                    if (ty < mesa.topY * 0.45f) ty = mesa.topY;

                    if ((m + t) % 3 == 0)
                    {
                        var birch = SpawnLivingProp("Ch2_BirchSnow_Cluster", propsRoot, $"MesaBirch_{m + 1:D2}_{t + 1}",
                            new Vector3(tx, ty, tz), Quaternion.Euler(0f, (m * 31 + t * 53) % 360, 0f), palette);
                        if (birch != null) birch.transform.localScale = Vector3.one * 1.25f;
                        ApplyWindToRenderer(birch, windMats, mode: 3f,
                            "Mat_Ch2_Solid_GoldLeaf", "Mat_Ch2_Solid_BirchGoldDark", "Mat_Ch2_Solid_SnowWhite", "Mat_Ch2_Solid_SnowSoft");
                    }
                    else
                    {
                        var pine = SpawnLivingProp("Ch2_SnowPine_Tree", propsRoot, $"MesaPine_{m + 1:D2}_{t + 1}",
                            new Vector3(tx, ty, tz), Quaternion.Euler(0f, (m * 19 + t * 67) % 360, 0f), palette);
                        if (pine != null) pine.transform.localScale = Vector3.one * (1.15f + (t % 3) * 0.22f);
                        ApplyWindToRenderer(pine, windMats, mode: 3f, "Mat_Ch2_Solid_PineTeal", "Mat_Ch2_Solid_SnowWhite");
                    }
                }

                float sx = mesa.x + ((m % 2 == 0) ? 0.42f : -0.42f) * mesa.rx * 0.52f;
                float sz = mesa.z + 0.14f * mesa.rz * 0.45f;
                float sy = Chapter2GridSymmetry.SnapFloorY(sx, sz, mesa.topY);
                if (sy < mesa.topY * 0.45f) sy = mesa.topY;
                var ms = SpawnLivingProp("Ch2_FrostCliff_SpireCluster", propsRoot, $"MesaSpire_{m + 1:D2}",
                    new Vector3(sx, sy, sz), Quaternion.Euler(0f, m * 55f, 0f), palette);
                if (ms != null) ms.transform.localScale = Vector3.one * 1.35f;
            }
        }

        private static void BuildChasmMistLayers()
        {
            var mistRoot = new GameObject("Ch2_ChasmMistLayers").transform;
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            (string name, float y, Color col, float alpha)[] layers =
            {
                ("ChasmMist_Upper", -12.0f, new Color(0.68f, 0.70f, 0.90f), 0.14f),
                ("ChasmMist_Mid",   -32.0f, new Color(0.56f, 0.58f, 0.82f), 0.24f),
                ("ChasmMist_Deep",  -52.0f, new Color(0.38f, 0.36f, 0.60f), 0.36f),
            };

            foreach (var l in layers)
            {
                string matPath = $"{MatDir}/Mat_Ch2_{l.name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(litShader) { name = $"Mat_Ch2_{l.name}" };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else if (mat.shader != litShader) mat.shader = litShader;

                Color c = new Color(l.col.r, l.col.g, l.col.b, l.alpha);
                mat.color = c;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                EditorUtility.SetDirty(mat);

                var plane = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plane.name = l.name;
                plane.transform.SetParent(mistRoot, false);
                plane.transform.position = new Vector3(250f, l.y, 890f);
                plane.transform.localScale = new Vector3(2200f, 0.2f, 3200f);
                UnityEngine.Object.DestroyImmediate(plane.GetComponent<Collider>());
                plane.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        private static AudioSource CreateLoopAudioSource(
            Transform parent, string name, Vector3 pos, AudioClip clip, AudioMixerGroup group,
            float spatialBlend, float minDist, float maxDist, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = true;
            src.spatialBlend = spatialBlend;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.volume = volume;
            src.outputAudioMixerGroup = group;
            return src;
        }
    }
}
#endif
