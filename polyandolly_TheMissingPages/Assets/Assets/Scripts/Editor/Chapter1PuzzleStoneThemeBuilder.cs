#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Chapter1.GlassBridge;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Integrates the 5 Non-Overlapping Blender Floating Islands (Zone_Adventure_01..05)
    /// and unifies Stage_Puzzle_01..04 + Gates into an Ancient Carved Stone Theme
    /// with Stone-Glass tiles ("kaca berbahan batu") for high-contrast 2D shapes & text readability.
    /// </summary>
    public static class Chapter1PuzzleStoneThemeBuilder
    {
        private const string MatDir = "Assets/Materials/Chapter1/StoneTheme";

        private struct StonePalette
        {
            public Material StoneGlassCore;   // #D6DCE5 Light Quartz-Slate Stone Tablet (high contrast for all 5 shape colors & HintText)
            public Material StoneTileBorder;  // #454C59 Dark Chiseled Basalt Bevel Frame
            public Material StoneBlockLight;  // #A9A294 Warm Carved Sandstone Block
            public Material StoneBlockMid;    // #7E796E Weathered Temple Stone
            public Material StoneBlockDark;   // #4A4F5A Deep Slate Base & Underbelly
            public Material StoneMossCap;     // #5F8D4E Mossy Stone Capstone
            public Material StoneRuneGold;    // #F4B942 Warm Gold Rune Accent
            public Material StoneRuneCyan;    // #38D4E8 Soft Cyan Rune Accent
        }

        [MenuItem("Tools/Poly & Olly/Apply Chapter 1 Islands & Stone Puzzle Theme")]
        public static void ApplyAllChapter1IslandsAndStonePuzzleTheme()
        {
            EnsureFolder(MatDir);
            StonePalette pal = BuildStonePalette();

            int islandsApplied = ApplyBlenderAdventureIslands();
            int tilesUpdated = ApplyStoneGlassTiles(pal);
            int platformsUpdated = ApplyStonePuzzlePlatformsAndDividers(pal);
            int bridgesUpdated = ApplyStoneBridgeViaductDividers(pal);
            int gatesUpdated = ApplyStoneDoorsAndGates(pal);

            var gbm = Object.FindAnyObjectByType<GlassBridgeManager>();
            if (gbm != null)
            {
                EditorUtility.SetDirty(gbm);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=#4ADE80>[Chapter1PuzzleStoneThemeBuilder]</color> DONE! " +
                      $"islandsApplied={islandsApplied} | stoneTiles={tilesUpdated} | platforms={platformsUpdated} | bridgeViaducts={bridgesUpdated} | stoneGates={gatesUpdated}");
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }

        private static Material GetOrCreateMat(string name, Color col, float smoothness = 0.22f, float metallic = 0.04f, bool emissive = false, Color emissionCol = default)
        {
            string path = $"{MatDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (m == null)
            {
                m = new Material(sh);
                m.name = name;
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != sh && sh != null)
            {
                m.shader = sh;
            }

            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);

            if (emissive && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissionCol);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static StonePalette BuildStonePalette()
        {
            return new StonePalette
            {
                StoneGlassCore  = GetOrCreateMat("Mat_StoneGlass_Core",   new Color(0.84f, 0.86f, 0.90f, 1f), smoothness: 0.36f, metallic: 0.05f),
                StoneTileBorder = GetOrCreateMat("Mat_StoneTile_Border",  new Color(0.27f, 0.30f, 0.35f, 1f), smoothness: 0.18f, metallic: 0.06f),
                StoneBlockLight = GetOrCreateMat("Mat_Stone_BlockLight",  new Color(0.67f, 0.64f, 0.58f, 1f), smoothness: 0.15f, metallic: 0.02f),
                StoneBlockMid   = GetOrCreateMat("Mat_Stone_BlockMid",    new Color(0.50f, 0.48f, 0.43f, 1f), smoothness: 0.14f, metallic: 0.02f),
                StoneBlockDark  = GetOrCreateMat("Mat_Stone_BlockDark",   new Color(0.29f, 0.31f, 0.36f, 1f), smoothness: 0.14f, metallic: 0.04f),
                StoneMossCap    = GetOrCreateMat("Mat_Stone_MossCap",     new Color(0.37f, 0.55f, 0.31f, 1f), smoothness: 0.16f, metallic: 0.00f),
                StoneRuneGold   = GetOrCreateMat("Mat_Stone_RuneGold",    new Color(0.95f, 0.73f, 0.25f, 1f), smoothness: 0.40f, metallic: 0.15f, emissive: true, emissionCol: new Color(0.85f, 0.58f, 0.12f) * 1.15f),
                StoneRuneCyan   = GetOrCreateMat("Mat_Stone_RuneCyan",    new Color(0.22f, 0.83f, 0.91f, 1f), smoothness: 0.40f, metallic: 0.10f, emissive: true, emissionCol: new Color(0.15f, 0.70f, 0.82f) * 1.15f),
            };
        }

        // =====================================================================
        // 1. INTEGRATE 5 BLENDER FLOATING ISLAND ZONES (0% OVERLAP, 0% WATER)
        // =====================================================================
        private static int ApplyBlenderAdventureIslands()
        {
            AssetDatabase.Refresh();

            (string zoneGoName, string fbxPath, string instanceName)[] zoneSpecs =
            {
                ("Zone_Adventure_01_AwakeningWoods", "Assets/TearawayJungleKit/AdventureZones/Models/Tearaway_Zone_01_AwakeningWoods.fbx", "Tearaway_Zone_01_AwakeningWoods"),
                ("Zone_Adventure_02_PendulumGorge",  "Assets/TearawayJungleKit/AdventureZones/Models/Tearaway_Zone_02_PendulumGorge.fbx",  "Tearaway_Zone_02_PendulumGorge"),
                ("Zone_Adventure_03_SteppeCliffs",   "Assets/TearawayJungleKit/AdventureZones/Models/Tearaway_Zone_03_SteppeCliffs.fbx",   "Tearaway_Zone_03_SteppeCliffs"),
                ("Zone_Adventure_04_WindCanyon",     "Assets/TearawayJungleKit/AdventureZones/Models/Tearaway_Zone_04_WindCanyon.fbx",     "Tearaway_Zone_04_WindCanyon"),
                ("Zone_Adventure_05_OrigamiClimax",  "Assets/TearawayJungleKit/AdventureZones/Models/Tearaway_Zone_05_OrigamiClimax.fbx",  "Tearaway_Zone_05_OrigamiClimax"),
            };

            Dictionary<string, Material> kitMats = LoadTearawayKitMaterials();

            int count = 0;
            foreach (var (zoneGoName, fbxPath, instanceName) in zoneSpecs)
            {
                GameObject zoneGo = GameObject.Find(zoneGoName);
                if (zoneGo == null) continue;

                GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxPrefab == null)
                {
                    Debug.LogWarning($"Missing FBX at {fbxPath}");
                    continue;
                }

                List<GameObject> oldInstances = new List<GameObject>();
                foreach (Transform ch in zoneGo.transform)
                {
                    if (ch.name == instanceName || ch.name.StartsWith("Tearaway_Zone_0"))
                    {
                        oldInstances.Add(ch.gameObject);
                    }
                }
                foreach (var old in oldInstances)
                {
                    Object.DestroyImmediate(old);
                }

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, zoneGo.transform);
                inst.name = instanceName;
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        string key = mats[i].name.Replace(" (Instance)", "").Trim();
                        if (kitMats.TryGetValue(key, out Material cleanMat) && cleanMat != null)
                        {
                            mats[i] = cleanMat;
                            changed = true;
                        }
                    }
                    if (changed) mr.sharedMaterials = mats;

                    string oname = mr.gameObject.name;
                    bool isArchWall = (oname.Contains("Wall") || oname.Contains("Gate") || oname.Contains("Tower") || oname.Contains("Rim") || oname.Contains("Pillar") || oname.Contains("Abutment"))
                                      && !oname.EndsWith("_Moss") && !oname.EndsWith("_GoldCrest") && !oname.StartsWith("J_");
                    if (oname.EndsWith("_GrassDeck") || oname.EndsWith("_WalkDeck") || oname.EndsWith("_FloatingCliff") || isArchWall)
                    {
                        if (mr.gameObject.GetComponent<Collider>() == null)
                        {
                            var mf = mr.gameObject.GetComponent<MeshFilter>();
                            if (mf != null && mf.sharedMesh != null)
                            {
                                var mc = mr.gameObject.AddComponent<MeshCollider>();
                                mc.sharedMesh = mf.sharedMesh;
                            }
                        }
                    }
                }

                count++;
            }

            // Destroy any remaining legacy Biped2 flat floor/ramp cubes so 0 ghost BoxColliders overlap Blender MeshColliders
            string[] legacyFlatFloorsToRemove =
            {
                "Z1_Meadow_Floor", "Z1_Meadow_DirtTrail", "Z1_EastTurn_Plaza", "Z1_FinalApproach_Deck", "Z1_FinalApron_ToBridge1",
                "Z2_ArrivalDeck", "Z2_PatternEntryBank", "Z2_PendulumBridgeDeck", "Z2_SeesawLowerPlateau", "Z2_UpperCliff_Plateau", "Z2_Phase2ApproachDeck", "Z2_Phase2BridgeLip",
                "Z3_ArrivalDeck", "Z3_BounceLedge_1", "Z3_BounceLedge_2", "Z3_BounceLedge_3", "Z3_MidPlateau", "Z3_HighCliff_Plateau", "Z3_Phase3Approach",
                "Z5_ArrivalDeck", "Z5_RampUpToFinale", "Z5_MainBoardwalk", "Z5_UpperVictoryTerrace", "Z5_StepDownToEnd", "Z5_VictoryPlaza"
            };

            foreach (string floorName in legacyFlatFloorsToRemove)
            {
                GameObject go = GameObject.Find(floorName);
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            // Relocate stray root ComboIsland_* / J_Island_* that encroach on playable track corridor (Z > 30, |X| < 88)
            foreach (var rootGo in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (rootGo == null) continue;
                if (rootGo.name.Contains("ComboIsland") || rootGo.name.Contains("J_Island"))
                {
                    Vector3 p = rootGo.transform.position;
                    if (p.z > 30f && Mathf.Abs(p.x) < 88f)
                    {
                        float shiftX = (p.x < 0f) ? -75f : 75f;
                        rootGo.transform.position = new Vector3(p.x + shiftX, p.y, p.z);
                        EditorUtility.SetDirty(rootGo.transform);
                    }
                }
            }

            // Disable any legacy waterfall / water ribbons on background sky islands outside Intro_JungleCaves
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (mr == null) continue;
                string n = mr.gameObject.name;
                if (n.Contains("Fall_Water") || n.Contains("Fall_Foam") || n.Contains("Waterfall") || n.Contains("PondRing"))
                {
                    mr.enabled = false;
                    EditorUtility.SetDirty(mr);
                }
            }

            return count;
        }

        private static Dictionary<string, Material> LoadTearawayKitMaterials()
        {
            var dict = new Dictionary<string, Material>();
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/TearawayJungleKit/Materials" });
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m != null) dict[m.name] = m;
            }
            return dict;
        }

        // =====================================================================
        // 2. STONE-GLASS TILES ("KACA BERBAHAN BATU") FOR ALL 192 BRIDGE TILES
        // =====================================================================
        private static int ApplyStoneGlassTiles(StonePalette pal)
        {
            var tiles = Object.FindObjectsByType<GlassBridgeTile>(FindObjectsInactive.Include);
            int count = 0;

            foreach (var tile in tiles)
            {
                if (tile == null) continue;

                Transform glassPlate = tile.transform.Find("GlassPlate");
                if (glassPlate != null)
                {
                    var mr = glassPlate.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        mr.sharedMaterial = pal.StoneGlassCore;
                        EditorUtility.SetDirty(mr);
                    }
                    tile.SetInitialMaterial(pal.StoneGlassCore);
                    EditorUtility.SetDirty(tile);

                    Transform oldFrame = glassPlate.Find("StoneTile_BevelFrame");
                    if (oldFrame != null) Object.DestroyImmediate(oldFrame.gameObject);

                    GameObject frameRoot = new GameObject("StoneTile_BevelFrame");
                    frameRoot.transform.SetParent(glassPlate, false);

                    CreateUnitCube("Rim_North", frameRoot.transform, new Vector3(0f, -0.04f,  0.475f), new Vector3(1.02f, 1.05f, 0.05f), pal.StoneTileBorder);
                    CreateUnitCube("Rim_South", frameRoot.transform, new Vector3(0f, -0.04f, -0.475f), new Vector3(1.02f, 1.05f, 0.05f), pal.StoneTileBorder);
                    CreateUnitCube("Rim_East",  frameRoot.transform, new Vector3( 0.475f, -0.04f, 0f), new Vector3(0.05f, 1.05f, 0.92f), pal.StoneTileBorder);
                    CreateUnitCube("Rim_West",  frameRoot.transform, new Vector3(-0.475f, -0.04f, 0f), new Vector3(0.05f, 1.05f, 0.92f), pal.StoneTileBorder);
                    CreateUnitCube("StoneUnderPedestal", frameRoot.transform, new Vector3(0f, -0.65f, 0f), new Vector3(0.82f, 0.55f, 0.82f), pal.StoneBlockDark);
                }

                Transform hintTr = tile.transform.Find("HintText");
                if (hintTr != null)
                {
                    Transform oldPlaque = hintTr.Find("HintPlaque_Backing");
                    if (oldPlaque != null) Object.DestroyImmediate(oldPlaque.gameObject);

                    var tmp = hintTr.GetComponent<TextMeshPro>();
                    if (tmp != null)
                    {
                        tmp.fontStyle = FontStyles.Bold;
                        EditorUtility.SetDirty(tmp);
                    }
                }

                count++;
            }

            Material hintMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Cardboard/Mat_HintText_SDF.mat");
            if (hintMat != null)
            {
                if (hintMat.HasProperty("_OutlineWidth")) hintMat.SetFloat("_OutlineWidth", 0.22f);
                if (hintMat.HasProperty("_OutlineColor")) hintMat.SetColor("_OutlineColor", new Color(0.06f, 0.08f, 0.12f, 1f));
                EditorUtility.SetDirty(hintMat);
            }

            return count;
        }

        // =====================================================================
        // 3. PUZZLE PLATFORMS (CLEAN 27 DUPLICATE CLIFFSKIRTS + STONE DIVIDERS)
        // =====================================================================
        private static int ApplyStonePuzzlePlatformsAndDividers(StonePalette pal)
        {
            string[] platformNames =
            {
                "Platform_0_Start", "Platform_1_Landing",
                "Platform_1_Phase1End", "Platform_2_Landing",
                "Platform_2_Phase2End", "Platform_3_Landing",
                "Platform_3_Phase3End", "Platform_4_Landing"
            };

            GameObject stoneColumnFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawayJungleKit/Models/06_Jungle_Ruins_And_Props/J_Ruins_PillarBroken.fbx");
            GameObject stoneBlockFbx  = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawayJungleKit/Models/03_Stones/J_Stone_CliffBlock_01.fbx");

            int count = 0;
            foreach (string pName in platformNames)
            {
                GameObject plat = GameObject.Find(pName);
                if (plat == null) continue;

                List<GameObject> skirts = new List<GameObject>();
                List<GameObject> oldStoneDecors = new List<GameObject>();
                foreach (Transform ch in plat.transform)
                {
                    if (ch.name == "CliffSkirtBody") skirts.Add(ch.gameObject);
                    if (ch.name == "StonePlatform_Architecture") oldStoneDecors.Add(ch.gameObject);
                }
                for (int i = 1; i < skirts.Count; i++)
                {
                    Object.DestroyImmediate(skirts[i]);
                }
                foreach (var old in oldStoneDecors)
                {
                    Object.DestroyImmediate(old);
                }

                if (skirts.Count > 0 && skirts[0] != null)
                {
                    var mr = skirts[0].GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = pal.StoneBlockDark;
                }

                Transform floorMesh = plat.transform.Find("FloorMesh");
                if (floorMesh != null)
                {
                    var mr = floorMesh.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = pal.StoneBlockLight;
                }

                foreach (Transform ch in plat.transform)
                {
                    if (ch.name == "NeonRailing" || ch.name.StartsWith("Rail"))
                    {
                        var mr = ch.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = pal.StoneBlockMid;
                    }
                }

                GameObject archRoot = new GameObject("StonePlatform_Architecture");
                archRoot.transform.SetParent(plat.transform, false);
                CreateUnitCube("StoneRim_West", archRoot.transform, new Vector3(-9.85f, 0.35f, 0f), new Vector3(0.65f, 0.75f, 10.1f), pal.StoneBlockMid);
                CreateUnitCube("StoneRim_East", archRoot.transform, new Vector3( 9.85f, 0.35f, 0f), new Vector3(0.65f, 0.75f, 10.1f), pal.StoneBlockMid);
                CreateUnitCube("StoneCorner_SW", archRoot.transform, new Vector3(-9.75f, 0.95f, -4.75f), new Vector3(1.15f, 1.9f, 1.15f), pal.StoneBlockDark);
                CreateUnitCube("StoneCorner_SE", archRoot.transform, new Vector3( 9.75f, 0.95f, -4.75f), new Vector3(1.15f, 1.9f, 1.15f), pal.StoneBlockDark);
                CreateUnitCube("StoneCorner_NW", archRoot.transform, new Vector3(-9.75f, 0.95f,  4.75f), new Vector3(1.15f, 1.9f, 1.15f), pal.StoneBlockDark);
                CreateUnitCube("StoneCorner_NE", archRoot.transform, new Vector3( 9.75f, 0.95f,  4.75f), new Vector3(1.15f, 1.9f, 1.15f), pal.StoneBlockDark);

                if (stoneColumnFbx != null)
                {
                    SpawnDecorFbx(stoneColumnFbx, archRoot.transform, "RuinsPillar_W", new Vector3(-9.5f, 0.0f, -3.5f), Quaternion.Euler(0f, 25f, 0f), new Vector3(0.85f, 0.85f, 0.85f));
                    SpawnDecorFbx(stoneColumnFbx, archRoot.transform, "RuinsPillar_E", new Vector3( 9.5f, 0.0f, -3.5f), Quaternion.Euler(0f, -35f, 0f), new Vector3(0.85f, 0.85f, 0.85f));
                }
                if (stoneBlockFbx != null)
                {
                    SpawnDecorFbx(stoneBlockFbx, archRoot.transform, "CliffUnderRock_W", new Vector3(-7.5f, -3.2f, 0f), Quaternion.Euler(0f, 15f, 0f), new Vector3(1.8f, 1.6f, 1.8f));
                    SpawnDecorFbx(stoneBlockFbx, archRoot.transform, "CliffUnderRock_E", new Vector3( 7.5f, -3.2f, 0f), Quaternion.Euler(0f, 195f, 0f), new Vector3(1.8f, 1.6f, 1.8f));
                }

                Transform divPlat = plat.transform.Find("CenterDividerRail_Platform");
                if (divPlat != null)
                {
                    RebuildPlatformStoneDivider(divPlat, pal);
                }

                Transform stageBanner = plat.transform.Find("PuzzleStageBanner");
                if (stageBanner != null)
                {
                    stageBanner.localPosition = new Vector3(0f, 6.75f, 4.45f);
                    StyleSignTextWithStonePlaque(stageBanner, "StoneBanner_Plaque", new Vector3(0f, 0f, 0.24f), new Vector3(14.2f, 2.35f, 0.34f), pal, makeDark: true);
                }
                Transform reuniteSign = plat.transform.Find("ReuniteSign");
                if (reuniteSign != null)
                {
                    StyleSignTextWithStonePlaque(reuniteSign, "StoneReunite_Plaque", new Vector3(0f, 0f, 0.22f), new Vector3(10.5f, 1.95f, 0.30f), pal, makeDark: true);
                }

                count++;
            }

            return count;
        }

        private static void RebuildPlatformStoneDivider(Transform divPlat, StonePalette pal)
        {
            var rootMr = divPlat.GetComponent<MeshRenderer>();
            if (rootMr != null) rootMr.enabled = false;

            List<GameObject> toDestroy = new List<GameObject>();
            foreach (Transform ch in divPlat)
            {
                toDestroy.Add(ch.gameObject);
            }
            foreach (var go in toDestroy) Object.DestroyImmediate(go);

            GameObject wallRoot = new GameObject("StoneRuinDivider_Visual");
            wallRoot.transform.SetParent(divPlat, false);
            Vector3 s = divPlat.localScale;
            wallRoot.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, s.x), 1f / Mathf.Max(0.01f, s.y), 1f / Mathf.Max(0.01f, s.z));

            // Stepped Carved Stone Temple Balustrade Divider (0.0m to 2.38m visual height — keeps BoxCollider 5.0m tall to block crossing while letting partners see each other & keeping Gate_SignText 100% unobstructed!)
            CreateUnitCube("StonePlinth_Base", wallRoot.transform, new Vector3(0f, -2.18f, -0.65f), new Vector3(1.10f, 0.65f, 8.20f), pal.StoneBlockDark);
            CreateUnitCube("StoneWall_Body",   wallRoot.transform, new Vector3(0f, -1.25f, -0.65f), new Vector3(0.76f, 1.20f, 7.90f), pal.StoneBlockMid);
            CreateUnitCube("StoneWall_Crown",  wallRoot.transform, new Vector3(0f, -0.45f, -0.65f), new Vector3(0.92f, 0.40f, 8.10f), pal.StoneBlockLight);
            CreateUnitCube("StoneWall_MossCap",wallRoot.transform, new Vector3(0f, -0.18f, -0.65f), new Vector3(0.84f, 0.14f, 7.80f), pal.StoneMossCap);

            float[] pillarZs = { -4.2f, -0.6f, 3.0f };
            for (int i = 0; i < pillarZs.Length; i++)
            {
                float pz = pillarZs[i];
                CreateUnitCube($"ButtressPillar_{i}", wallRoot.transform, new Vector3(0f, -1.32f, pz), new Vector3(1.22f, 2.35f, 1.12f), pal.StoneBlockDark);
                CreateUnitCube($"ButtressCap_{i}",    wallRoot.transform, new Vector3(0f, -0.02f, pz), new Vector3(1.38f, 0.28f, 1.28f), pal.StoneBlockLight);
                CreateUnitCube($"ButtressRune_{i}",   wallRoot.transform, new Vector3(0f, -1.05f, pz), new Vector3(1.26f, 0.26f, 0.42f), (i == 1) ? pal.StoneRuneGold : pal.StoneRuneCyan);
            }
        }

        // =====================================================================
        // 4. BRIDGE STONE VIADUCT ARCH & OBELISK COLONNADE (38.45m SPAN)
        // =====================================================================
        private static int ApplyStoneBridgeViaductDividers(StonePalette pal)
        {
            string[] bridgeSegments =
            {
                "BridgeSegment_Phase1",
                "BridgeSegment_Phase2",
                "BridgeSegment_Phase3",
                "BridgeSegment_Phase4"
            };

            int count = 0;
            foreach (string segName in bridgeSegments)
            {
                GameObject seg = GameObject.Find(segName);
                if (seg == null) continue;

                foreach (Transform ch in seg.transform)
                {
                    if (ch.name == "NeonRailing")
                    {
                        var mr = ch.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = pal.StoneBlockDark;
                        ch.localScale = new Vector3(0.24f, 0.30f, 38.45f);
                    }
                }

                Transform divBridge = seg.transform.Find("CenterDividerRail_Bridge");
                if (divBridge == null) continue;

                var rootMr = divBridge.GetComponent<MeshRenderer>();
                if (rootMr != null) rootMr.enabled = false;

                List<GameObject> oldChildren = new List<GameObject>();
                foreach (Transform ch in divBridge) oldChildren.Add(ch.gameObject);
                foreach (var old in oldChildren) Object.DestroyImmediate(old);

                GameObject viaductRoot = new GameObject("StoneViaductColonnade_Visual");
                viaductRoot.transform.SetParent(divBridge, false);
                Vector3 s = divBridge.localScale;
                viaductRoot.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, s.x), 1f / Mathf.Max(0.01f, s.y), 1f / Mathf.Max(0.01f, s.z));

                CreateUnitCube("Viaduct_StoneSpineBeam",  viaductRoot.transform, new Vector3(0f, -1.55f, 0f), new Vector3(0.95f, 0.78f, 38.45f), pal.StoneBlockDark);
                CreateUnitCube("Viaduct_LowParapetWall",  viaductRoot.transform, new Vector3(0f, -0.85f, 0f), new Vector3(0.62f, 0.72f, 38.20f), pal.StoneBlockMid);
                CreateUnitCube("Viaduct_UpperArchLintel", viaductRoot.transform, new Vector3(0f,  1.38f, 0f), new Vector3(0.78f, 0.52f, 38.30f), pal.StoneBlockLight);
                CreateUnitCube("Viaduct_MossCrest",       viaductRoot.transform, new Vector3(0f,  1.68f, 0f), new Vector3(0.68f, 0.12f, 38.00f), pal.StoneMossCap);

                int numPiers = 7;
                for (int i = 0; i < numPiers; i++)
                {
                    float z = -18.0f + i * 6.0f;
                    CreateUnitCube($"ViaductPier_UnderBase_{i}",  viaductRoot.transform, new Vector3(0f, -2.55f, z), new Vector3(1.35f, 1.35f, 1.45f), pal.StoneBlockDark);
                    CreateUnitCube($"ViaductPier_UnderSpire_{i}", viaductRoot.transform, new Vector3(0f, -3.65f, z), new Vector3(0.82f, 1.15f, 0.88f), pal.StoneTileBorder);
                    CreateUnitCube($"ViaductPier_Column_{i}",     viaductRoot.transform, new Vector3(0f, -0.10f, z), new Vector3(1.08f, 3.10f, 1.15f), pal.StoneBlockLight);
                    CreateUnitCube($"ViaductPier_Capital_{i}",    viaductRoot.transform, new Vector3(0f,  1.45f, z), new Vector3(1.28f, 0.42f, 1.35f), pal.StoneBlockDark);
                    CreateUnitCube($"ViaductPier_RuneInlay_{i}",  viaductRoot.transform, new Vector3(0f,  0.15f, z), new Vector3(1.14f, 0.30f, 0.42f), (i % 2 == 0) ? pal.StoneRuneGold : pal.StoneRuneCyan);
                }

                count++;
            }

            return count;
        }

        // =====================================================================
        // 5. CARVED STONE DOORS, PHASE GATES, ORB GATES & SLIDING MONOLITHS
        // =====================================================================
        private static int ApplyStoneDoorsAndGates(StonePalette pal)
        {
            int count = 0;

            var phaseGates = Object.FindObjectsByType<PhaseCheckpointGateController>(FindObjectsInactive.Include);
            foreach (var pg in phaseGates)
            {
                if (pg == null) continue;

                Transform gateFrame = pg.transform.Find("GateFrame");
                if (gateFrame != null)
                {
                    CleanupChildByName(gateFrame, "StonePortal_Visual");

                    foreach (var mr in gateFrame.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        mr.sharedMaterial = pal.StoneBlockDark;
                    }

                    GameObject portalVis = new GameObject("StonePortal_Visual");
                    portalVis.transform.SetParent(gateFrame, false);

                    CreateUnitCube("StoneJamb_OuterL", portalVis.transform, new Vector3(-9.90f, 2.35f, 4.70f), new Vector3(1.45f, 4.90f, 1.35f), pal.StoneBlockDark);
                    CreateUnitCube("StoneJamb_OuterR", portalVis.transform, new Vector3( 9.90f, 2.35f, 4.70f), new Vector3(1.45f, 4.90f, 1.35f), pal.StoneBlockDark);
                    CreateUnitCube("StoneJamb_InnerL", portalVis.transform, new Vector3(-9.15f, 2.25f, 4.70f), new Vector3(0.85f, 4.50f, 1.10f), pal.StoneBlockMid);
                    CreateUnitCube("StoneJamb_InnerR", portalVis.transform, new Vector3( 9.15f, 2.25f, 4.70f), new Vector3(0.85f, 4.50f, 1.10f), pal.StoneBlockMid);
                    CreateUnitCube("StoneArchitrave_Lower", portalVis.transform, new Vector3(0f, 4.65f, 4.70f), new Vector3(21.20f, 0.72f, 1.35f), pal.StoneBlockLight);
                    CreateUnitCube("StoneArchitrave_Upper", portalVis.transform, new Vector3(0f, 5.18f, 4.70f), new Vector3(21.80f, 0.48f, 1.50f), pal.StoneBlockDark);
                    CreateUnitCube("StoneArchitrave_Moss",  portalVis.transform, new Vector3(0f, 5.48f, 4.70f), new Vector3(21.40f, 0.16f, 1.30f), pal.StoneMossCap);

                    CreateUnitCube("StoneFinial_L_Base", portalVis.transform, new Vector3(-9.90f, 5.75f, 4.70f), new Vector3(1.15f, 0.70f, 1.15f), pal.StoneBlockDark);
                    CreateUnitCube("StoneFinial_L_Tip",  portalVis.transform, new Vector3(-9.90f, 6.28f, 4.70f), new Vector3(0.75f, 0.42f, 0.75f), pal.StoneRuneGold);
                    CreateUnitCube("StoneFinial_R_Base", portalVis.transform, new Vector3( 9.90f, 5.75f, 4.70f), new Vector3(1.15f, 0.70f, 1.15f), pal.StoneBlockDark);
                    CreateUnitCube("StoneFinial_R_Tip",  portalVis.transform, new Vector3( 9.90f, 6.28f, 4.70f), new Vector3(0.75f, 0.42f, 0.75f), pal.StoneRuneCyan);
                }

                Transform bigDoor = pg.transform.Find("BigGate_Door");
                if (bigDoor != null)
                {
                    Transform slabMesh = bigDoor.Find("DoorSlab_Mesh");
                    if (slabMesh != null)
                    {
                        var mr = slabMesh.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = pal.StoneBlockMid;

                        foreach (Transform ch in slabMesh)
                        {
                            if (ch.name == "NeonRailing")
                            {
                                var rMr = ch.GetComponent<MeshRenderer>();
                                if (rMr != null) rMr.sharedMaterial = pal.StoneBlockDark;
                            }
                        }
                    }

                    CleanupChildByName(bigDoor, "StoneDoor_ReliefVisual");
                    GameObject relief = new GameObject("StoneDoor_ReliefVisual");
                    relief.transform.SetParent(bigDoor, false);
                    CreateUnitCube("DoorStonePlinth_Bot", relief.transform, new Vector3(0f, -1.85f, 0f), new Vector3(19.35f, 0.55f, 0.52f), pal.StoneBlockDark);
                    CreateUnitCube("DoorStoneCrown_Top",  relief.transform, new Vector3(0f,  1.88f, 0f), new Vector3(19.35f, 0.50f, 0.52f), pal.StoneBlockDark);
                    float[] pilasterXs = { -8.6f, -4.6f, 0f, 4.6f, 8.6f };
                    for (int i = 0; i < pilasterXs.Length; i++)
                    {
                        CreateUnitCube($"DoorPilaster_{i}", relief.transform, new Vector3(pilasterXs[i], 0f, 0f), new Vector3(0.85f, 4.15f, 0.56f), pal.StoneBlockLight);
                        CreateUnitCube($"DoorRune_{i}",     relief.transform, new Vector3(pilasterXs[i], 0f, -0.26f), new Vector3(0.32f, 1.45f, 0.08f), (i % 2 == 0) ? pal.StoneRuneGold : pal.StoneRuneCyan);
                    }

                    Transform gateSign = bigDoor.Find("Gate_SignText");
                    if (gateSign != null)
                    {
                        gateSign.localPosition = new Vector3(0f, 0.90f, -0.36f);
                        StyleSignTextWithStonePlaque(gateSign, "StoneGateSign_Plaque", new Vector3(0f, 0f, 0.10f), new Vector3(12.2f, 1.55f, 0.14f), pal, makeDark: true);
                    }
                }

                StyleCirclePadAsStone(pg.transform.Find("CirclePad_Left"), pal);
                StyleCirclePadAsStone(pg.transform.Find("CirclePad_Right"), pal);

                count++;
            }

            string[] stoneGateTargets =
            {
                "Z1_SlideWall_1", "Z1_SlideWall_2",
                "Z5_SlideGate_1", "Z5_SlideGate_2", "Z5_SlideGate_3",
                "Z5_FinalArchDoor"
            };

            foreach (string gName in stoneGateTargets)
            {
                GameObject go = GameObject.Find(gName);
                if (go == null) continue;
                StyleMonolithGateAsCarvedStone(go, pal);
                count++;
            }

            string[] orbRoots = { "Z1_OrbPuzzle", "Z3_OrbSocket_Final" };
            foreach (string orName in orbRoots)
            {
                GameObject orGo = GameObject.Find(orName);
                if (orGo == null) continue;
                Transform orbGate = orGo.transform.Find("OrbGate");
                if (orbGate != null)
                {
                    StyleMonolithGateAsCarvedStone(orbGate.gameObject, pal);
                    count++;
                }
                Transform socketOuter = orGo.transform.Find("OrbSocket/SocketOuter");
                if (socketOuter != null)
                {
                    var mr = socketOuter.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = pal.StoneBlockDark;
                }
            }

            // Style all 3 hinged Drawbridges with carved stone & side curbs (no extra colliders so SimpleSymbolPlatePuzzle collider toggle stays clean)
            (string goName, bool curbsAlongZ)[] drawbridges =
            {
                ("Z1_Bridge_1B", false),
                ("Z2_PolyWideRamp_Mesh", false),
                ("Z3_SequenceRamp_Deck", true),
            };
            foreach (var (dbName, curbsAlongZ) in drawbridges)
            {
                GameObject db = GameObject.Find(dbName);
                if (db == null) continue;
                var mr = db.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = pal.StoneBlockMid;

                foreach (Transform ch in db.transform)
                {
                    if (ch.name.Contains("Rail") || ch.name.Contains("Curb"))
                    {
                        var cmr = ch.GetComponent<MeshRenderer>();
                        if (cmr != null) cmr.sharedMaterial = pal.StoneBlockDark;
                    }
                }

                if (curbsAlongZ)
                {
                    CleanupChildByName(db.transform, "StoneRamp_Trim");
                    GameObject trim = new GameObject("StoneRamp_Trim");
                    trim.transform.SetParent(db.transform, false);
                    CreateUnitCube("Curb_N", trim.transform, new Vector3(0f, 0.52f,  0.46f), new Vector3(1.00f, 0.35f, 0.08f), pal.StoneBlockDark);
                    CreateUnitCube("Curb_S", trim.transform, new Vector3(0f, 0.52f, -0.46f), new Vector3(1.00f, 0.35f, 0.08f), pal.StoneBlockDark);
                }
            }

            // Replace WindFloorIndicator's Mat_Origami_RiverCyan in Zone 4 with warm golden wind gust tint
            Material windAmberMat = GetOrCreateMat("Mat_WindGust_Amber", new Color(0.98f, 0.76f, 0.28f, 0.55f), smoothness: 0.25f, metallic: 0.0f, emissive: true, emissionCol: new Color(0.95f, 0.65f, 0.12f) * 0.55f);
            string[] windZones = { "WindZone_Canyon_1", "WindZone_Canyon_2" };
            foreach (string wzName in windZones)
            {
                GameObject wz = GameObject.Find(wzName);
                if (wz == null) continue;
                Transform ind = wz.transform.Find("WindFloorIndicator");
                if (ind != null)
                {
                    var mr = ind.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = windAmberMat;
                }
            }

            return count;
        }

        private static void StyleSignTextWithStonePlaque(Transform signTransform, string plaqueName, Vector3 localOffset, Vector3 size, StonePalette pal, bool makeDark)
        {
            CleanupChildByName(signTransform, plaqueName);
            GameObject plaqueRoot = new GameObject(plaqueName);
            plaqueRoot.transform.SetParent(signTransform, false);
            plaqueRoot.transform.localPosition = localOffset;
            CreateUnitCube("Plaque_Body",  plaqueRoot.transform, Vector3.zero, size, makeDark ? pal.StoneBlockDark : pal.StoneBlockMid);
            CreateUnitCube("Plaque_Frame", plaqueRoot.transform, new Vector3(0f, 0f, 0.03f), new Vector3(size.x + 0.30f, size.y + 0.26f, size.z * 0.65f), pal.StoneBlockLight);
            CreateUnitCube("Plaque_Crest", plaqueRoot.transform, new Vector3(0f, size.y * 0.5f + 0.14f, 0f), new Vector3(size.x + 0.38f, 0.16f, size.z + 0.08f), pal.StoneRuneGold);
        }

        private static void StyleCirclePadAsStone(Transform pad, StonePalette pal)
        {
            if (pad == null) return;
            CleanupChildByName(pad, "StonePedestal_Rim");
            GameObject rim = CreateUnitCylinder("StonePedestal_Rim", pad, new Vector3(0f, -0.02f, 0f), new Vector3(2.75f, 0.035f, 2.75f), pal.StoneBlockDark);
            var col = rim.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }

        private static void StyleMonolithGateAsCarvedStone(GameObject gateGo, StonePalette pal)
        {
            var mr = gateGo.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = pal.StoneBlockMid;

            CleanupChildByName(gateGo.transform, "CarvedStone_Relief");
            GameObject relief = new GameObject("CarvedStone_Relief");
            relief.transform.SetParent(gateGo.transform, false);

            CreateUnitCube("StoneBasePlinth", relief.transform, new Vector3(0f, -0.42f, 0f), new Vector3(1.06f, 0.18f, 1.08f), pal.StoneBlockDark);
            CreateUnitCube("StoneTopCornice", relief.transform, new Vector3(0f,  0.44f, 0f), new Vector3(1.08f, 0.16f, 1.10f), pal.StoneBlockLight);
            CreateUnitCube("StoneMossCrown",  relief.transform, new Vector3(0f,  0.54f, 0f), new Vector3(1.02f, 0.06f, 1.02f), pal.StoneMossCap);
            CreateUnitCube("StonePilaster_L", relief.transform, new Vector3(-0.38f, 0f, 0f), new Vector3(0.14f, 0.96f, 1.12f), pal.StoneBlockDark);
            CreateUnitCube("StonePilaster_R", relief.transform, new Vector3( 0.38f, 0f, 0f), new Vector3(0.14f, 0.96f, 1.12f), pal.StoneBlockDark);
        }

        private static void CleanupChildByName(Transform parent, string childName)
        {
            List<GameObject> toRemove = new List<GameObject>();
            foreach (Transform ch in parent)
            {
                if (ch.name == childName) toRemove.Add(ch.gameObject);
            }
            foreach (var go in toRemove) Object.DestroyImmediate(go);
        }

        private static GameObject CreateUnitCube(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateUnitCylinder(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject SpawnDecorFbx(GameObject fbxPrefab, Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab, parent);
            inst.name = name;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = localScale;
            return inst;
        }
    }
}
#endif
