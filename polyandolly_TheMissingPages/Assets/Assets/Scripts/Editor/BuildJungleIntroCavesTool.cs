using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.Events;
using TMPro;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using Chapter1.GlassBridge;
using PolyAndOlly.Puzzle;

namespace PolyAndOlly.EditorTools
{
    public static class BuildJungleIntroCavesTool
    {
        private const string MatDir = "Assets/Materials/Chapter1/Expansion";

        [MenuItem("Tools/Poly & Olly/Build Chapter 1 Jungle Intro Caves")]
        public static void BuildCavesMenu()
        {
            BuildCavesInScene(true);
        }

        public static void BuildCavesInScene(bool showDialog = false)
        {
            // Ensure Expansion material directory exists
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Chapter1"))
                AssetDatabase.CreateFolder("Assets/Materials", "Chapter1");
            if (!AssetDatabase.IsValidFolder(MatDir))
                AssetDatabase.CreateFolder("Assets/Materials/Chapter1", "Expansion");

            var mats = LoadOrCreateMaterials();

            // Locate or create Zone_Adventure_01_AwakeningWoods
            GameObject zone1 = GameObject.Find("Zone_Adventure_01_AwakeningWoods");
            if (zone1 == null)
            {
                Debug.LogError("[BuildJungleIntroCavesTool] Could not find Zone_Adventure_01_AwakeningWoods in active scene!");
                return;
            }

            // 1. Clean up legacy Crane drop-in props & any prior cave build (idempotent)
            DestroyChildIfExists(zone1.transform, "CraneTower_Mast");
            DestroyChildIfExists(zone1.transform, "CraneTower_Boom");
            DestroyChildIfExists(zone1.transform, "CraneDrop_RopeL");
            DestroyChildIfExists(zone1.transform, "CraneDrop_RopeR");
            DestroyGlobalIfExists("Intro_JungleCaves");
            DestroyGlobalIfExists("Checkpoint_Adv1_CaveStart");
            DestroyGlobalIfExists("SkyDropPod_IntroSystem");

            // Create clean root parent under Zone_Adventure_01_AwakeningWoods or as sibling?
            // Putting Intro_JungleCaves under zone1 keeps Zone 1 hierarchy organized.
            GameObject cavesRoot = new GameObject("Intro_JungleCaves");
            cavesRoot.transform.SetParent(zone1.transform, false);

            // Track waypoint sets for Poly & Olly
            // Poly (West): curved jungle canyon Z = -84 -> -4
            var polyPath = new List<Vector3>
            {
                new Vector3(-39.0f, 0f, -84.0f), // 0: Drop Basin
                new Vector3(-44.0f, 0f, -72.0f), // 1: Curve West (Move & Sprint)
                new Vector3(-44.0f, 0f, -68.5f), // 2: Pre-water bank
                new Vector3(-44.0f, 1.25f, -66.5f), // 3: Elevated mossy ledge (Double Jump! 1.8m gap + +1.25m high)
                new Vector3(-43.0f, 1.25f, -59.0f), // 4: End of elevated ledge
                new Vector3(-39.0f, 0.62f, -54.0f), // 5: Smooth ramp down mid
                new Vector3(-35.0f, 0f, -49.0f), // 6: Ground curve East
                new Vector3(-34.5f, 0f, -41.0f), // 7: Shrink Archway (0.80m clearance)
                new Vector3(-34.0f, 0f, -34.0f), // 8: Exit arch
                new Vector3(-40.0f, 0f, -25.0f), // 9: Bend Southwest
                new Vector3(-36.5f, 0f, -20.0f), // 10: Breakable Cracked Boulder (Grow 1.5x)
                new Vector3(-33.0f, 0f, -14.0f), // 11: Curve Southeast
                new Vector3(-29.5f, 0f, -8.0f),  // 12: Slam Chamber
                new Vector3(-29.5f, 0f, -3.5f)   // 13: Left Reunion Doorway
            };

            // Olly (East): curved jungle canyon Z = -84 -> -4
            var ollyPath = new List<Vector3>
            {
                new Vector3(-11.0f, 0f, -84.0f), // 0: Drop Basin
                new Vector3(-6.0f, 0f, -72.0f),  // 1: Curve East (Move & Sprint)
                new Vector3(-6.0f, 0f, -68.5f),  // 2: Pre-stream bank
                new Vector3(-6.0f, 0.30f, -64.5f), // 3: Stream Stepping Pad (2.0m gap -> Single Jump ok)
                new Vector3(-6.5f, 0.55f, -59.5f), // 4: Post-stream rock pad (2.0m gap)
                new Vector3(-12.0f, 0f, -52.0f), // 5: Curve West down
                new Vector3(-7.0f, 0f, -42.0f),  // 6: Telekinesis Relic Chamber
                new Vector3(-7.0f, 0f, -34.0f),  // 7: Rune Gate exit
                new Vector3(-14.0f, 0f, -21.0f), // 8: Curve Northwest
                new Vector3(-20.5f, 0f, -8.0f),  // 9: Slam Chamber
                new Vector3(-20.5f, 0f, -3.5f)   // 10: Right Reunion Doorway
            };

            // 2. Build Poly's Open-Top Curved Jungle Cave
            BuildCurvedCaveCorridor("PolyCave_West", cavesRoot.transform, polyPath, mats,
                skipSegmentIndices: new HashSet<int> { 2 }, // water gap between index 2 and 3
                corridorWidth: 7.4f, isWestCave: true);
            BuildPolyCavePropsAndMechanics(cavesRoot.transform, mats);

            // 3. Build Olly's Open-Top Curved Jungle Cave
            BuildCurvedCaveCorridor("OllyCave_East", cavesRoot.transform, ollyPath, mats,
                skipSegmentIndices: new HashSet<int> { 2, 3 }, // two 2.0m stream gaps between 2->3 and 3->4
                corridorWidth: 7.4f, isWestCave: false);
            BuildOllyCavePropsAndMechanics(cavesRoot.transform, mats);

            // 4. Build Shared Spine Cliff Divider + Reunion Gateway & Floor Connector
            ReunionGateController reunionGate = BuildCentralDividerAndReunionGate(cavesRoot.transform, polyPath, ollyPath, mats);

            // 5. Wire Slam Buttons -> ReunionGateController
            WireSlamButtons(cavesRoot.transform, reunionGate);

            // 6. Decorate Jungle Canyon Rim (trees, ferns, rocks, hanging rim vines, glowing lanterns)
            DecorateCaveJungleRims(cavesRoot.transform, polyPath, ollyPath, mats);

            // 7. Setup Checkpoints, SkyDropPodIntro, Players, KillZone, Banners
            SetupProgressionAndIntro(zone1.transform, cavesRoot.transform, mats);

            // Save dirty scene safely
            if (!Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                var scene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[BuildJungleIntroCavesTool] Successfully built Open-Top Curved Jungle Intro Caves + SkyDropPodIntro + ReunionGateController.");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Chapter 1 Jungle Intro Caves Built",
                    "Open-top curved tutorial caves, SkyDropPodIntro, and ReunionGateController built cleanly and saved.",
                    "OK");
            }
        }

        private class MaterialSet
        {
            public Material GrassTop;
            public Material DirtTrail;
            public Material CliffBrown;
            public Material CliffOrange;
            public Material DarkWood;
            public Material TimberWood;
            public Material FoliageGreen;
            public Material StoneGate;
            public Material CyanGlow;
            public Material GoldGlow;
            public Material DangerRed;
            public Material RiverCyan;
            public Material SteelTrim;
            public Material CaveMossStone;
            public Material CaveDarkRock;
            public Material CaveJungleVine;
            public Material CaveStreamGlow;
        }

        private static MaterialSet LoadOrCreateMaterials()
        {
            return new MaterialSet
            {
                GrassTop = LoadOrCreateMat("Mat_Origami_GrassTop", new Color(0.24f, 0.62f, 0.28f), 0.15f),
                DirtTrail = LoadOrCreateMat("Mat_Origami_DirtTrail", new Color(0.55f, 0.42f, 0.28f), 0.1f),
                CliffBrown = LoadOrCreateMat("Mat_Origami_CliffBrown", new Color(0.36f, 0.25f, 0.18f), 0.1f),
                CliffOrange = LoadOrCreateMat("Mat_Origami_CliffOrange", new Color(0.58f, 0.34f, 0.19f), 0.15f),
                DarkWood = LoadOrCreateMat("Mat_Origami_DarkWood", new Color(0.24f, 0.16f, 0.11f), 0.15f),
                TimberWood = LoadOrCreateMat("Mat_Origami_TimberWood", new Color(0.46f, 0.30f, 0.18f), 0.2f),
                FoliageGreen = LoadOrCreateMat("Mat_Origami_FoliageGreen", new Color(0.16f, 0.48f, 0.22f), 0.2f),
                StoneGate = LoadOrCreateMat("Mat_Origami_StoneGate", new Color(0.44f, 0.46f, 0.48f), 0.2f),
                CyanGlow = LoadOrCreateEmissiveMat("Mat_Origami_CyanGlow", new Color(0.12f, 0.85f, 0.95f), 1.6f),
                GoldGlow = LoadOrCreateEmissiveMat("Mat_Origami_GoldGlow", new Color(1.0f, 0.78f, 0.18f), 1.6f),
                DangerRed = LoadOrCreateEmissiveMat("Mat_Origami_DangerRed", new Color(0.95f, 0.22f, 0.18f), 1.3f),
                RiverCyan = LoadOrCreateMat("Mat_Origami_RiverCyan", new Color(0.10f, 0.56f, 0.72f), 0.65f),
                SteelTrim = LoadOrCreateMat("Mat_Origami_SteelTrim", new Color(0.38f, 0.42f, 0.46f), 0.6f),
                CaveMossStone = LoadOrCreateMat("Mat_Cave_MossStone", new Color(0.27f, 0.40f, 0.28f), 0.18f),
                CaveDarkRock = LoadOrCreateMat("Mat_Cave_DarkRock", new Color(0.22f, 0.23f, 0.26f), 0.12f),
                CaveJungleVine = LoadOrCreateMat("Mat_Cave_JungleVine", new Color(0.14f, 0.42f, 0.19f), 0.25f),
                CaveStreamGlow = LoadOrCreateEmissiveMat("Mat_Cave_StreamGlow", new Color(0.14f, 0.75f, 0.85f), 0.75f)
            };
        }

        private static Material LoadOrCreateMat(string name, Color color, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;

            Shader shader = Shader.Find("PolyAndOlly/Cardboard_Triplanar") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader);
            m.name = name;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material LoadOrCreateEmissiveMat(string name, Color color, float intensity)
        {
            string path = $"{MatDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader);
            m.name = name;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * intensity);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void BuildCurvedCaveCorridor(
            string name,
            Transform parent,
            List<Vector3> waypoints,
            MaterialSet mats,
            HashSet<int> skipSegmentIndices,
            float corridorWidth,
            bool isWestCave)
        {
            GameObject cave = new GameObject(name);
            cave.transform.SetParent(parent, false);

            // Drop basin circular plaza at waypoints[0] (11.5m diameter, open-top!)
            Vector3 basinPos = waypoints[0];
            CreateCylinderPart("DropBasin_Floor", cave.transform,
                new Vector3(basinPos.x, -0.502f, basinPos.z),
                new Vector3(11.6f, 0.502f, 11.6f), mats.CaveMossStone);

            // Semicircular back cliff arc around South of drop basin (Z < -84)
            for (int a = 0; a <= 8; a++)
            {
                float deg = Mathf.Lerp(115f, 245f, a / 8f);
                float rad = deg * Mathf.Deg2Rad;
                float radius = 6.8f;
                Vector3 wallPos = new Vector3(
                    basinPos.x + Mathf.Sin(rad) * radius,
                    2.9f,
                    basinPos.z + Mathf.Cos(rad) * radius);
                Quaternion rot = Quaternion.Euler(RandomTilt(a, -9f), deg, RandomTilt(a + 3, 4f));
                CreateBoxPart($"DropBasin_BackRock_{a}", cave.transform, wallPos,
                    new Vector3(3.4f, 6.8f, 2.6f), rot, (a % 2 == 0) ? mats.CaveDarkRock : mats.CliffBrown);

                // Outer higher rim terrace
                Vector3 rimPos = new Vector3(
                    basinPos.x + Mathf.Sin(rad) * (radius + 2.4f),
                    4.4f,
                    basinPos.z + Mathf.Cos(rad) * (radius + 2.4f));
                CreateBoxPart($"DropBasin_RimTerrace_{a}", cave.transform, rimPos,
                    new Vector3(4.2f, 9.2f, 3.2f), Quaternion.Euler(-12f, deg, 0f), mats.CliffOrange);
            }

            // Build floor slabs & cylindrical bend pads + left/right open-top canyon cliff walls
            float halfW = corridorWidth * 0.5f;
            for (int i = 0; i < waypoints.Count - 1; i++)
            {
                Vector3 a = waypoints[i];
                Vector3 b = waypoints[i + 1];
                Vector3 flatDelta = new Vector3(b.x - a.x, 0f, b.z - a.z);
                float flatDist = flatDelta.magnitude;
                if (flatDist < 0.05f) continue;

                Vector3 dirFlat = flatDelta / flatDist;
                Vector3 right = Vector3.Cross(Vector3.up, dirFlat).normalized;

                // Corner cylindrical floor pad on solid nodes (never inside water gaps except bank edges)
                if (i > 0 && !skipSegmentIndices.Contains(i - 1))
                {
                    CreateCylinderPart($"BendPad_{i}", cave.transform,
                        new Vector3(a.x, a.y - 0.503f, a.z),
                        new Vector3(corridorWidth, 0.50f, corridorWidth),
                        (i % 2 == 0) ? mats.CaveMossStone : mats.DirtTrail);
                }

                // Floor segment (unless skipped water gap)
                if (!skipSegmentIndices.Contains(i))
                {
                    Vector3 mid = (a + b) * 0.5f;
                    float segLen = Vector3.Distance(a, b) + 1.4f;
                    Quaternion segRot = Quaternion.LookRotation((b - a).normalized, Vector3.up);
                    CreateBoxPart($"FloorSlab_{i}", cave.transform,
                        mid + Vector3.down * 0.5f,
                        new Vector3(corridorWidth, 1.0f, segLen),
                        segRot, (i % 3 == 0) ? mats.DirtTrail : mats.CaveMossStone);
                }
                else
                {
                    // Ensure solid landing pad under destination waypoint if elevated pad
                    CreateCylinderPart($"PadLanding_{i + 1}", cave.transform,
                        new Vector3(b.x, b.y - 0.501f, b.z),
                        new Vector3(4.4f, 0.50f, 3.8f), mats.GrassTop);
                }

                // Build natural tiered canyon walls along left & right edges (even past water gaps so canyon stays enclosed laterally)
                int wallSlices = Mathf.Max(2, Mathf.CeilToInt(flatDist / 3.4f));
                for (int s = 0; s < wallSlices; s++)
                {
                    float t = (s + 0.5f) / wallSlices;
                    Vector3 p = Vector3.Lerp(a, b, t);
                    float yaw = Mathf.Atan2(dirFlat.x, dirFlat.z) * Mathf.Rad2Deg;

                    // Left canyon cliff wall (leaning outward slightly so sky & camera remain open, never encroaching another bend)
                    float leftWidthOffset = halfW + 1.15f + (((i + s) % 2 == 0) ? 0.15f : -0.05f);
                    Vector3 leftPos = p - right * leftWidthOffset + Vector3.up * 2.6f;
                    float leftTilt = -9f - ((i + s) % 3) * 2.5f;
                    bool leftNearPlaza = p.z > -15.5f && ((isWestCave && leftPos.x > -32.0f) || (!isWestCave && leftPos.x < -18.0f));
                    if (!leftNearPlaza && DistanceToPolylineXZ(leftPos, waypoints) >= halfW + 0.55f)
                    {
                        CreateBoxPart($"WallL_{i}_{s}", cave.transform, leftPos,
                            new Vector3(2.3f, 6.2f, (flatDist / wallSlices) + 1.3f),
                            Quaternion.Euler(0f, yaw, leftTilt),
                            ((i + s) % 2 == 0) ? mats.CaveDarkRock : mats.CliffBrown);

                        Vector3 leftRimPos = p - right * (leftWidthOffset + 1.9f) + Vector3.up * 4.5f;
                        if (DistanceToPolylineXZ(leftRimPos, waypoints) >= halfW + 1.85f)
                        {
                            CreateBoxPart($"RimL_{i}_{s}", cave.transform, leftRimPos,
                                new Vector3(3.1f, 8.8f, (flatDist / wallSlices) + 1.8f),
                                Quaternion.Euler(0f, yaw, leftTilt - 4f),
                                mats.CliffOrange);
                        }
                    }

                    // Right canyon cliff wall (never encroaching another bend or Reunion Plaza center)
                    float rightWidthOffset = halfW + 1.15f + (((i + s + 1) % 2 == 0) ? 0.15f : -0.05f);
                    Vector3 rightPos = p + right * rightWidthOffset + Vector3.up * 2.6f;
                    float rightTilt = 9f + ((i + s) % 3) * 2.5f;
                    bool rightNearPlaza = p.z > -15.5f && ((isWestCave && rightPos.x > -32.0f) || (!isWestCave && rightPos.x < -18.0f));
                    if (!rightNearPlaza && DistanceToPolylineXZ(rightPos, waypoints) >= halfW + 0.55f)
                    {
                        CreateBoxPart($"WallR_{i}_{s}", cave.transform, rightPos,
                            new Vector3(2.3f, 6.2f, (flatDist / wallSlices) + 1.3f),
                            Quaternion.Euler(0f, yaw, rightTilt),
                            ((i + s) % 2 == 1) ? mats.CaveDarkRock : mats.CliffBrown);

                        Vector3 rightRimPos = p + right * (rightWidthOffset + 1.9f) + Vector3.up * 4.5f;
                        if (DistanceToPolylineXZ(rightRimPos, waypoints) >= halfW + 1.85f)
                        {
                            CreateBoxPart($"RimR_{i}_{s}", cave.transform, rightRimPos,
                                new Vector3(3.1f, 8.8f, (flatDist / wallSlices) + 1.8f),
                                Quaternion.Euler(0f, yaw, rightTilt + 4f),
                                mats.CliffOrange);
                        }
                    }
                }
            }
        }

        private static void BuildPolyCavePropsAndMechanics(Transform parent, MaterialSet mats)
        {
            GameObject polyMech = new GameObject("PolyCave_Mechanics");
            polyMech.transform.SetParent(parent, false);

            // 1. Prompt Board 1: Move, Sprint, Double Jump (on West bank so path stays wide open)
            CreateTutorialSign("Sign_Poly_Movement", polyMech.transform,
                new Vector3(-45.8f, 1.35f, -77.5f), Quaternion.Euler(0f, 36f, 0f),
                "POLY CAVE — BASIC & DOUBLE JUMP\n[WASD] Jalan  |  [Shift / LB] Sprint\n[SPACE 2x / A 2x] Double Jump Naik Tebing!",
                mats.CyanGlow, mats);

            // Glowing jungle stream pool below the 1.8m water gap (Z = -68.5 to -66.5) + safety stairs back to -71!
            CreateBoxPart("PolyStream_Bed", polyMech.transform,
                new Vector3(-44.0f, -1.0f, -67.5f), new Vector3(8.0f, 0.4f, 6.0f), Quaternion.identity, mats.CaveDarkRock);
            CreateBoxPart("PolyStream_Water", polyMech.transform,
                new Vector3(-44.0f, -0.72f, -67.5f), new Vector3(7.6f, 0.14f, 5.2f), Quaternion.identity, mats.CaveStreamGlow);
            // Gentle recovery ramp out of stream back to -70.5
            CreateBoxPart("PolyStream_RecoveryRamp", polyMech.transform,
                new Vector3(-44.0f, -0.45f, -69.5f), new Vector3(3.2f, 0.35f, 2.8f), Quaternion.Euler(-18f, 0f, 0f), mats.TimberWood);

            // Elevated Double Jump mossy stone ledge surface boost visual
            CreateBoxPart("PolyDoubleJump_EdgeTrim", polyMech.transform,
                new Vector3(-44.0f, 1.21f, -66.5f), new Vector3(4.6f, 0.12f, 0.55f), Quaternion.identity, mats.CyanGlow);

            // 2. Shrink Archway (at (-34.5, 0, -41)): Opening width 2.6m, height 0.80m
            GameObject archRoot = new GameObject("Poly_ShrinkArch");
            archRoot.transform.SetParent(polyMech.transform, false);
            archRoot.transform.position = new Vector3(-34.5f, 0f, -41.0f);
            archRoot.transform.rotation = Quaternion.Euler(0f, 4f, 0f);

            // Left & Right thick rock pillars closing full 7.4m canyon down to center 2.6m opening
            CreateBoxPart("ArchPillar_Left", archRoot.transform,
                new Vector3(-2.65f, 2.1f, 0f), new Vector3(2.7f, 4.2f, 2.6f), Quaternion.identity, mats.CaveDarkRock);
            CreateBoxPart("ArchPillar_Right", archRoot.transform,
                new Vector3(2.65f, 2.1f, 0f), new Vector3(2.7f, 4.2f, 2.6f), Quaternion.identity, mats.CaveDarkRock);
            // Low arch lintel: bottom face MUST sit cleanly at Y = 0.80m! Center Y = 0.80 + 1.80 = 2.60 (height = 3.60m)
            CreateBoxPart("ArchLintel_LowBeam", archRoot.transform,
                new Vector3(0f, 2.60f, 0f), new Vector3(8.2f, 3.60f, 2.4f), Quaternion.identity, mats.DarkWood);
            // Root & vine accents on top of lintel
            CreateBoxPart("ArchRoot_VineAccent", archRoot.transform,
                new Vector3(-0.6f, 0.90f, -1.22f), new Vector3(2.9f, 0.22f, 0.16f), Quaternion.Euler(0f, 0f, 2f), mats.CaveJungleVine);

            CreateTutorialSign("Sign_Poly_Shrink", polyMech.transform,
                new Vector3(-37.4f, 1.35f, -45.2f), Quaternion.Euler(0f, 22f, 0f),
                "CELAH AKAR RENDAH (0.80m)\n[C] atau Tap [RB] untuk Kecilkan Poly!\nTekan lagi untuk kembali Normal.",
                mats.CyanGlow, mats);

            // 3. Grow Breakable Cracked Boulder Barrier at (-36.5, 0, -20)
            GameObject boulderGo = new GameObject("Poly_GrowBreakableBoulder");
            boulderGo.transform.SetParent(polyMech.transform, false);
            Vector3 segDir = (new Vector3(-33.0f, 0f, -14.0f) - new Vector3(-40.0f, 0f, -25.0f)).normalized;
            boulderGo.transform.position = new Vector3(-36.5f, 1.45f, -20.0f);
            boulderGo.transform.rotation = Quaternion.LookRotation(segDir, Vector3.up);

            // Visual stone slabs forming a cracked barrier
            GameObject boulderVis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boulderVis.name = "BoulderMesh";
            boulderVis.transform.SetParent(boulderGo.transform, false);
            boulderVis.transform.localScale = new Vector3(7.4f, 2.9f, 1.35f);
            Object.DestroyImmediate(boulderVis.GetComponent<Collider>());
            boulderVis.GetComponent<Renderer>().sharedMaterial = mats.CliffOrange;

            // Glowing crack lines
            CreateBoxPart("CrackGlow_1", boulderGo.transform, new Vector3(0f, 0.1f, -0.69f), new Vector3(2.2f, 0.16f, 0.08f), Quaternion.Euler(0f, 0f, 22f), mats.DangerRed);
            CreateBoxPart("CrackGlow_2", boulderGo.transform, new Vector3(-0.7f, -0.3f, -0.69f), new Vector3(1.8f, 0.16f, 0.08f), Quaternion.Euler(0f, 0f, -35f), mats.DangerRed);

            BoxCollider solidBoulderCol = boulderGo.AddComponent<BoxCollider>();
            solidBoulderCol.size = new Vector3(7.4f, 2.9f, 1.35f);
            solidBoulderCol.isTrigger = false;

            // Oversized trigger collider so Large Poly triggers reliably on gentle contact
            BoxCollider triggerBoulderCol = boulderGo.AddComponent<BoxCollider>();
            triggerBoulderCol.size = new Vector3(7.6f, 3.0f, 2.1f);
            triggerBoulderCol.isTrigger = true;

            boulderGo.AddComponent<BreakableOrigamiBarrier>();

            CreateTutorialSign("Sign_Poly_Grow", polyMech.transform,
                new Vector3(-42.9f, 1.35f, -24.8f), Quaternion.Euler(0f, 38f, 0f),
                "BATU RETAK!\n[F] / [R] atau 2x [RB] -> Grow (1.5x)\nTabrak batu saat besar untuk menghancurkannya!",
                mats.DangerRed, mats);

            // 4. Poly Ground Slam Chamber (at (-29.5, 0, -8)) + Breakable Pots
            CreateSlamPad("SlamButton_PolyCave", polyMech.transform, new Vector3(-29.5f, 0f, -8.0f), mats.CyanGlow, mats.StoneGate);
            CreateBreakablePot("Poly_Pot_L", polyMech.transform, new Vector3(-31.8f, 0.55f, -9.2f), mats);
            CreateBreakablePot("Poly_Pot_R", polyMech.transform, new Vector3(-27.2f, 0.55f, -9.2f), mats);

            CreateTutorialSign("Sign_Poly_Slam", polyMech.transform,
                new Vector3(-33.5f, 1.35f, -10.5f), Quaternion.Euler(0f, 35f, 0f),
                "POLY GROUND SLAM\nLompat & Tekan [Q] / [B] di atas Tombol\nuntuk membuka Pintu Reuni Kiri!",
                mats.CyanGlow, mats);
        }

        private static void BuildOllyCavePropsAndMechanics(Transform parent, MaterialSet mats)
        {
            GameObject ollyMech = new GameObject("OllyCave_Mechanics");
            ollyMech.transform.SetParent(parent, false);

            // 1. Prompt Board 1: Move, Sprint, Jump (on East bank so path stays wide open)
            CreateTutorialSign("Sign_Olly_Movement", ollyMech.transform,
                new Vector3(-4.2f, 1.35f, -77.5f), Quaternion.Euler(0f, -36f, 0f),
                "OLLY CAVE — BASIC & JUMP\n[Panah] Jalan  |  [R-Shift / LB] Sprint\n[ENTER / R-Ctrl / A] Lompati Sungai!",
                mats.GoldGlow, mats);

            // Glowing jungle stream bed covering the two 2.0m jump gaps (-68.5..-64.5..-59.5) + recovery stairs
            CreateBoxPart("OllyStream_Bed", ollyMech.transform,
                new Vector3(-6.2f, -1.0f, -64.0f), new Vector3(8.5f, 0.4f, 12.0f), Quaternion.identity, mats.CaveDarkRock);
            CreateBoxPart("OllyStream_Water", ollyMech.transform,
                new Vector3(-6.2f, -0.72f, -64.0f), new Vector3(8.0f, 0.14f, 11.2f), Quaternion.identity, mats.CaveStreamGlow);
            CreateBoxPart("OllyStream_RecoveryRamp", ollyMech.transform,
                new Vector3(-6.0f, -0.45f, -69.2f), new Vector3(3.2f, 0.35f, 2.8f), Quaternion.Euler(-18f, 0f, 0f), mats.TimberWood);

            // 2. Telekinesis Relic + Dock + Ancient Rune Gate at (-7, 0, -35)
            Vector3 gatePos = new Vector3(-7.0f, 0f, -35.5f);
            GameObject runeGateRoot = new GameObject("Olly_RuneGate");
            runeGateRoot.transform.SetParent(ollyMech.transform, false);
            runeGateRoot.transform.position = gatePos;

            GameObject gateDoor = CreateBoxPart("RuneGate_Door", runeGateRoot.transform,
                new Vector3(0f, 2.1f, 0f), new Vector3(7.6f, 4.2f, 0.9f), Quaternion.identity, mats.StoneGate);
            // Parented to gateDoor (scale 7.6, 4.2, 0.9) -> normalized localScale so world size is ~4.7m x 0.34m x 0.12m
            CreateBoxPart("RuneGlow_Strip", gateDoor.transform,
                new Vector3(0f, 0f, -0.55f), new Vector3(0.62f, 0.08f, 0.13f), Quaternion.identity, mats.GoldGlow);

            AnimatedBridgeOrLadder gateAnim = runeGateRoot.AddComponent<AnimatedBridgeOrLadder>();
            // Lowers cleanly into floor (-4.5m local Y) when cube is docked!
            gateAnim.Configure(gateDoor.transform, new Vector3(0f, -4.5f, 0f), Vector3.zero, true);

            // Glowing Dock Pedestal
            GameObject dockObj = new GameObject("Olly_RelicDock");
            dockObj.transform.SetParent(ollyMech.transform, false);
            dockObj.transform.position = new Vector3(-4.8f, 0.35f, -40.0f);
            CreateCylinderPart("DockBase", dockObj.transform, new Vector3(0f, -0.2f, 0f), new Vector3(2.2f, 0.3f, 2.2f), mats.StoneGate);
            CreateCylinderPart("DockRingGlow", dockObj.transform, new Vector3(0f, -0.02f, 0f), new Vector3(1.6f, 0.08f, 1.6f), mats.GoldGlow);

            // Telekinesable Cube ("Telekinesable" tag required by OllyTelekinesis!)
            GameObject relicGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            relicGo.name = "Olly_TelekinesisRelic";
            relicGo.tag = "Telekinesable";
            relicGo.transform.SetParent(ollyMech.transform, false);
            relicGo.transform.position = new Vector3(-10.2f, 0.85f, -44.5f);
            relicGo.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
            relicGo.GetComponent<Renderer>().sharedMaterial = mats.GoldGlow;

            Rigidbody rb = relicGo.AddComponent<Rigidbody>();
            rb.mass = 3.0f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;

            TelekinesisAnchorItem anchor = relicGo.AddComponent<TelekinesisAnchorItem>();
            anchor.Configure(dockObj.transform, 2.6f, true, true, true);
            UnityEventTools.AddPersistentListener(anchor.OnSnappedEvent, new UnityAction(gateAnim.Activate));

            CreateTutorialSign("Sign_Olly_Telekinesis", ollyMech.transform,
                new Vector3(-13.8f, 1.35f, -48.5f), Quaternion.Euler(0f, -32f, 0f),
                "OLLY TELEKINESIS\nDekati Kubus Emas -> [F] / [RB] Angkat!\nGeser ke Lingkaran Dock [I/J/K/L] untuk Buka Gerbang!",
                mats.GoldGlow, mats);

            // 3. Olly Ground Slam Chamber (at (-20.5, 0, -8)) + Breakable Pots
            CreateSlamPad("SlamButton_OllyCave", ollyMech.transform, new Vector3(-20.5f, 0f, -8.0f), mats.GoldGlow, mats.StoneGate);
            CreateBreakablePot("Olly_Pot_L", ollyMech.transform, new Vector3(-22.8f, 0.55f, -9.2f), mats);
            CreateBreakablePot("Olly_Pot_R", ollyMech.transform, new Vector3(-18.2f, 0.55f, -9.2f), mats);

            CreateTutorialSign("Sign_Olly_Slam", ollyMech.transform,
                new Vector3(-16.5f, 1.35f, -10.5f), Quaternion.Euler(0f, -35f, 0f),
                "OLLY GROUND SLAM\nLompat & Tekan [L] / [Num1] / [B] di atas Tombol\nuntuk membuka Pintu Reuni Kanan!",
                mats.GoldGlow, mats);
        }

        private static ReunionGateController BuildCentralDividerAndReunionGate(Transform parent, List<Vector3> polyPath, List<Vector3> ollyPath, MaterialSet mats)
        {
            GameObject gateSection = new GameObject("ReunionGate_Section");
            gateSection.transform.SetParent(parent, false);

            // Seamless Reunion Floor Connector (X = -35..-15, Z = -6..+2) bridging caves into Forest_StartMeadow_1A (Z = -1..25)
            CreateBoxPart("ReunionPlaza_ConnectorFloor", gateSection.transform,
                new Vector3(-25.0f, -0.5f, -2.0f), new Vector3(20.0f, 1.0f, 9.0f), Quaternion.identity, mats.CaveMossStone);

            // Natural central spine cliff dividing Poly & Olly caves from Z = -82 .. -19 (leaving Z > -18 clean for CenterDivider_Wall)
            for (int z = -82; z <= -19; z += 7)
            {
                float jitterX = Mathf.Sin(z * 0.25f) * 1.4f;
                Vector3 spinePos = new Vector3(-25.0f + jitterX, 3.0f, z);
                if (DistanceToPolylineXZ(spinePos, polyPath) < 6.4f || DistanceToPolylineXZ(spinePos, ollyPath) < 6.4f)
                    continue;

                float h = 5.5f + Mathf.Abs(Mathf.Cos(z * 0.17f)) * 2.5f;
                CreateBoxPart($"CenterSpineCliff_{z}", gateSection.transform,
                    new Vector3(spinePos.x, h * 0.45f, z),
                    new Vector3(6.8f, h, 7.6f),
                    Quaternion.Euler(0f, jitterX * 14f, 0f),
                    (Mathf.Abs(z) % 14 == 0) ? mats.CaveDarkRock : mats.CliffBrown);
            }

            // Twin Stone Archway Pillars & Overhead Beam (still open sky everywhere else!)
            CreateBoxPart("ArchPillar_FarWest", gateSection.transform, new Vector3(-34.2f, 2.8f, -3.5f), new Vector3(2.8f, 5.6f, 2.2f), Quaternion.identity, mats.StoneGate);
            CreateBoxPart("ArchPillar_Center", gateSection.transform, new Vector3(-25.0f, 2.8f, -3.5f), new Vector3(2.6f, 5.6f, 2.2f), Quaternion.identity, mats.StoneGate);
            CreateBoxPart("ArchPillar_FarEast", gateSection.transform, new Vector3(-15.8f, 2.8f, -3.5f), new Vector3(2.8f, 5.6f, 2.2f), Quaternion.identity, mats.StoneGate);
            CreateBoxPart("ArchBeam_Top", gateSection.transform, new Vector3(-25.0f, 5.4f, -3.5f), new Vector3(21.4f, 1.3f, 2.4f), Quaternion.identity, mats.DarkWood);

            // Moving Doors & Center Divider Wall between Slam Chambers
            GameObject leftDoor = CreateBoxPart("ReunionDoor_Poly", gateSection.transform,
                new Vector3(-29.5f, 2.2f, -3.5f), new Vector3(6.6f, 4.4f, 1.0f), Quaternion.identity, mats.StoneGate);
            GameObject rightDoor = CreateBoxPart("ReunionDoor_Olly", gateSection.transform,
                new Vector3(-20.5f, 2.2f, -3.5f), new Vector3(6.6f, 4.4f, 1.0f), Quaternion.identity, mats.StoneGate);
            GameObject dividerWall = CreateBoxPart("CenterDivider_Wall", gateSection.transform,
                new Vector3(-25.0f, 2.1f, -7.2f), new Vector3(1.6f, 4.2f, 6.2f), Quaternion.identity, mats.CliffBrown);

            // Progress Crystal Beacons
            GameObject crystalL = CreateBoxPart("Crystal_Poly", gateSection.transform,
                new Vector3(-27.2f, 5.4f, -4.75f), new Vector3(0.95f, 0.95f, 0.4f), Quaternion.Euler(0f, 0f, 45f), mats.DangerRed);
            GameObject crystalR = CreateBoxPart("Crystal_Olly", gateSection.transform,
                new Vector3(-22.8f, 5.4f, -4.75f), new Vector3(0.95f, 0.95f, 0.4f), Quaternion.Euler(0f, 0f, 45f), mats.DangerRed);

            // Reunion Gate Status TMP Text
            GameObject labelGo = new GameObject("ReunionGate_StatusLabel");
            labelGo.transform.SetParent(gateSection.transform, false);
            labelGo.transform.position = new Vector3(-25.0f, 6.45f, -4.2f);
            TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.text = "REUNION GATE: 0/2 SELESAI";
            tmp.fontSize = 6.0f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.92f, 0.55f);
            tmp.rectTransform.sizeDelta = new Vector2(18f, 3f);

            ReunionGateController controller = gateSection.AddComponent<ReunionGateController>();
            controller.Configure(
                leftDoor.transform,
                rightDoor.transform,
                dividerWall.transform,
                crystalL.GetComponent<Renderer>(),
                crystalR.GetComponent<Renderer>(),
                tmp);

            return controller;
        }

        private static void WireSlamButtons(Transform cavesRoot, ReunionGateController reunionGate)
        {
            SlamButton polySlam = cavesRoot.Find("PolyCave_Mechanics/SlamButton_PolyCave")?.GetComponent<SlamButton>();
            if (polySlam != null)
            {
                UnityEventTools.AddPersistentListener(polySlam.OnButtonPressed, new UnityAction(reunionGate.NotifyPolyTutorialComplete));
            }
            else
            {
                Debug.LogError("[BuildJungleIntroCavesTool] Missing SlamButton_PolyCave!");
            }

            SlamButton ollySlam = cavesRoot.Find("OllyCave_Mechanics/SlamButton_OllyCave")?.GetComponent<SlamButton>();
            if (ollySlam != null)
            {
                UnityEventTools.AddPersistentListener(ollySlam.OnButtonPressed, new UnityAction(reunionGate.NotifyOllyTutorialComplete));
            }
            else
            {
                Debug.LogError("[BuildJungleIntroCavesTool] Missing SlamButton_OllyCave!");
            }
        }

        private static void DecorateCaveJungleRims(Transform parent, List<Vector3> polyPath, List<Vector3> ollyPath, MaterialSet mats)
        {
            GameObject decoRoot = new GameObject("JungleRim_Decor");
            decoRoot.transform.SetParent(parent, false);

            // Place trees, glowing mushroom lanterns, and hanging rim vines strictly along outer upper canyon rims
            // (never over Y=+Y drop zone centers (-39,-84) and (-11,-84), and >= 5.2m lateral offset!)
            DecoratePathRims("PolyRim", decoRoot.transform, polyPath, mats, seedOffset: 11);
            DecoratePathRims("OllyRim", decoRoot.transform, ollyPath, mats, seedOffset: 47);
        }

        private static void DecoratePathRims(string prefix, Transform parent, List<Vector3> path, MaterialSet mats, int seedOffset)
        {
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 a = path[i];
                Vector3 b = path[i + 1];
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = (b - a); dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) continue;
                dir.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

                // Keep Drop Basin sky cone strictly clear for i == 0 and Reunion Plaza clear for last 2 segs
                if (i == 0) continue;

                // Left or right rim origami jungle tree perched on cliff rim (never near Reunion Gate banner)
                float sideSign = ((i + seedOffset) % 2 == 0) ? -1f : 1f;
                if (i < path.Count - 2)
                {
                    Vector3 treePos = mid + right * (sideSign * 5.8f) + Vector3.up * (mid.y + 6.8f);
                    if (DistanceToPolylineXZ(treePos, path) >= 5.2f)
                    {
                        SpawnOrigamiJungleTree($"{prefix}_Tree_{i}", parent, treePos, 0.85f + (i % 3) * 0.18f, mats);
                    }
                }

                // Glowing crystal mushroom lantern embedded low along cave wall edge
                Vector3 lanternPos = mid - right * (sideSign * 3.65f) + Vector3.up * (mid.y + 0.35f);
                Material glow = ((i + seedOffset) % 2 == 0) ? mats.CyanGlow : mats.GoldGlow;
                CreateCylinderPart($"{prefix}_LanternStem_{i}", parent, lanternPos, new Vector3(0.22f, 0.32f, 0.22f), mats.StoneGate);
                CreateCylinderPart($"{prefix}_LanternCap_{i}", parent, lanternPos + Vector3.up * 0.36f, new Vector3(0.62f, 0.16f, 0.62f), glow);

                // Hanging vine cluster attached to outer rim edge (Y = 6.0m high, completely out of camera/pod line)
                if (i % 2 == 1)
                {
                    Vector3 vinePos = mid + right * (sideSign * 4.4f) + Vector3.up * (mid.y + 5.6f);
                    CreateBoxPart($"{prefix}_RimVine_{i}", parent, vinePos, new Vector3(0.18f, 2.1f, 0.18f), Quaternion.Euler(0f, i * 25f, 4f), mats.CaveJungleVine);
                }
            }
        }

        private static void SetupProgressionAndIntro(Transform zone1, Transform cavesRoot, MaterialSet mats)
        {
            // A. Repurpose existing Checkpoint_Adv1_Start (-25, 0, 4.5) into Reunion Checkpoint (sub-checkpoint, non-initial)
            Transform oldStartTr = zone1.Find("Checkpoint_Adv1_Start") ?? zone1.Find("Checkpoint_Adv1_Reunion");
            if (oldStartTr != null)
            {
                oldStartTr.name = "Checkpoint_Adv1_Reunion";
                SimpleCheckpoint reunionCp = oldStartTr.GetComponent<SimpleCheckpoint>();
                if (reunionCp != null)
                {
                    var soReunion = new SerializedObject(reunionCp);
                    SetBoolProp(soReunion, "isInitialCheckpoint", false);
                    SetBoolProp(soReunion, "isAdventureSubCheckpoint", true);
                    SetBoolProp(soReunion, "requireBothPlayers", false);
                    SetIntProp(soReunion, "checkpointIndex", 0);
                    soReunion.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Update IntroBanner at Z = 8 to match Reunion Meadow
            Transform introBanner = zone1.Find("IntroBanner");
            if (introBanner != null)
            {
                TextMeshPro tmp = introBanner.GetComponentInChildren<TextMeshPro>();
                if (tmp != null)
                {
                    tmp.text = "AWAKENING WOODS — BERSATU KEMBALI!";
                }
            }

            // B. Create new Initial Cave Start Checkpoint at Z = -84 (Poly West=-39, Olly East=-11)
            GameObject cpGo = new GameObject("Checkpoint_Adv1_CaveStart");
            cpGo.transform.SetParent(cavesRoot, false);
            cpGo.transform.position = new Vector3(-25.0f, 0.25f, -84.0f);

            GameObject spawnP1 = new GameObject("Spawn_Poly_CaveStart");
            spawnP1.transform.SetParent(cpGo.transform, false);
            spawnP1.transform.position = new Vector3(-39.0f, 0.35f, -84.0f);

            GameObject spawnP2 = new GameObject("Spawn_Olly_CaveStart");
            spawnP2.transform.SetParent(cpGo.transform, false);
            spawnP2.transform.position = new Vector3(-11.0f, 0.35f, -84.0f);

            BoxCollider cpCol = cpGo.AddComponent<BoxCollider>();
            cpCol.isTrigger = true;
            cpCol.size = new Vector3(42.0f, 6.0f, 10.0f);

            SimpleCheckpoint caveStartCp = cpGo.AddComponent<SimpleCheckpoint>();
            var soCp = new SerializedObject(caveStartCp);
            SetObjProp(soCp, "spawnPointPlayer1", spawnP1.transform);
            SetObjProp(soCp, "spawnPointPlayer2", spawnP2.transform);
            SetIntProp(soCp, "checkpointIndex", 0);
            SetBoolProp(soCp, "isInitialCheckpoint", true);
            SetBoolProp(soCp, "isAdventureSubCheckpoint", true);
            SetBoolProp(soCp, "requireBothPlayers", false);
            soCp.ApplyModifiedPropertiesWithoutUndo();

            // Wire GlassBridgeManager.checkpointChapterIntro -> caveStartCp
            GlassBridgeManager gbm = Object.FindAnyObjectByType<GlassBridgeManager>(FindObjectsInactive.Include);
            if (gbm != null)
            {
                var soGbm = new SerializedObject(gbm);
                SetObjProp(soGbm, "checkpointChapterIntro", caveStartCp);
                soGbm.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("[BuildJungleIntroCavesTool] GlassBridgeManager not found in scene.");
            }

            // C. Setup SkyDropPodIntro
            GameObject dropSysGo = new GameObject("SkyDropPod_IntroSystem");
            dropSysGo.transform.SetParent(cavesRoot, false);
            SkyDropPodIntro dropIntro = dropSysGo.AddComponent<SkyDropPodIntro>();
            dropIntro.Configure(caveStartCp, 22.0f, 2.4f);

            // D. Move Poly & Olly in Edit-mode to Drop Basin floor spots
            GameObject poly = GameObject.Find("Poly");
            if (poly != null)
            {
                poly.transform.position = new Vector3(-39.0f, 0.50f, -84.0f);
                poly.transform.rotation = Quaternion.identity;
            }
            GameObject olly = GameObject.Find("Olly");
            if (olly != null)
            {
                olly.transform.position = new Vector3(-11.0f, 0.50f, -84.0f);
                olly.transform.rotation = Quaternion.identity;
            }

            // E. Expand KillZone_Z1_P1_Y0 cleanly to cover Z = -105 .. +134.7
            GameObject kz = GameObject.Find("KillZone_Z1_P1_Y0");
            if (kz != null)
            {
                float minZ = -105.0f;
                float maxZ = 134.7f;
                kz.transform.position = new Vector3(5.0f, -8.0f, (minZ + maxZ) * 0.5f);
                Vector3 ls = kz.transform.localScale;
                // Keep BoxCollider or scale consistent: scale covers Z span cleanly
                BoxCollider bc = kz.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    // Normalized collider size if scale.z == 1, else match scale
                    if (Mathf.Approximately(bc.size.z, 1.0f))
                    {
                        kz.transform.localScale = new Vector3(160.0f, 3.0f, maxZ - minZ);
                    }
                    else
                    {
                        float neededWorldZ = maxZ - minZ;
                        kz.transform.localScale = new Vector3(ls.x, ls.y, neededWorldZ / Mathf.Max(0.01f, bc.size.z));
                    }
                }
            }
        }

        private static GameObject CreateBoxPart(string name, Transform parent, Vector3 localPos, Vector3 size, Quaternion localRot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateCylinderPart(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            // Replace CapsuleCollider (whose spherical ends bulge upward on flat wide disks!) with exact convex MeshCollider
            CapsuleCollider cap = go.GetComponent<CapsuleCollider>();
            if (cap != null) Object.DestroyImmediate(cap);
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.convex = true;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void CreateSlamPad(string name, Transform parent, Vector3 worldPos, Material glowMat, Material baseMat)
        {
            GameObject root = new GameObject(name);
            root.tag = "SlamButton";
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            CreateCylinderPart("SlamPad_Base", root.transform, new Vector3(0f, 0.09f, 0f), new Vector3(2.1f, 0.09f, 2.1f), baseMat);
            // Remove primitive colliders so SlamButton owns clean solid + trigger colliders on root
            Object.DestroyImmediate(root.transform.Find("SlamPad_Base").GetComponent<Collider>());

            GameObject vis = CreateCylinderPart("SlamPad_ButtonVisual", root.transform, new Vector3(0f, 0.19f, 0f), new Vector3(1.55f, 0.09f, 1.55f), glowMat);
            Object.DestroyImmediate(vis.GetComponent<Collider>());

            BoxCollider solidCol = root.AddComponent<BoxCollider>();
            solidCol.center = new Vector3(0f, 0.09f, 0f);
            solidCol.size = new Vector3(1.6f, 0.18f, 1.6f);
            solidCol.isTrigger = false;

            BoxCollider triggerCol = root.AddComponent<BoxCollider>();
            triggerCol.center = new Vector3(0f, 0.35f, 0f);
            triggerCol.size = new Vector3(1.6f, 0.65f, 1.6f);
            triggerCol.isTrigger = true;

            SlamButton sb = root.AddComponent<SlamButton>();
            var so = new SerializedObject(sb);
            SetObjProp(so, "buttonVisual", vis.transform);
            SetFloatProp(so, "pressDepth", 0.09f);
            SetBoolProp(so, "allowStepActivation", false);
            SetBoolProp(so, "oneTimeUse", true);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateBreakablePot(string name, Transform parent, Vector3 pos, MaterialSet mats)
        {
            GameObject pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = name;
            pot.transform.SetParent(parent, false);
            pot.transform.position = pos;
            pot.transform.localScale = new Vector3(0.95f, 0.55f, 0.95f);
            pot.GetComponent<Renderer>().sharedMaterial = mats.CliffOrange;

            BreakableForestProp prop = pot.AddComponent<BreakableForestProp>();
            prop.SetShardColor(new Color(0.65f, 0.36f, 0.18f));
        }

        private static void CreateTutorialSign(string name, Transform parent, Vector3 pos, Quaternion rot, string text, Material accentMat, MaterialSet mats)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            // Wooden post + backed sign plaque (non-colliding so players/cameras never snag)
            GameObject post = CreateBoxPart("Post", root.transform, new Vector3(0f, -0.7f, 0.08f), new Vector3(0.22f, 1.4f, 0.22f), Quaternion.identity, mats.DarkWood);
            GameObject plaque = CreateBoxPart("Plaque", root.transform, new Vector3(0f, 0.3f, 0.06f), new Vector3(3.4f, 1.45f, 0.14f), Quaternion.identity, mats.CaveDarkRock);
            GameObject accent = CreateBoxPart("AccentTop", root.transform, new Vector3(0f, 1.02f, 0.04f), new Vector3(3.5f, 0.10f, 0.18f), Quaternion.identity, accentMat);
            Object.DestroyImmediate(post.GetComponent<Collider>());
            Object.DestroyImmediate(plaque.GetComponent<Collider>());
            Object.DestroyImmediate(accent.GetComponent<Collider>());

            GameObject txtGo = new GameObject("Text");
            txtGo.transform.SetParent(root.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0.3f, -0.03f);
            TextMeshPro tmp = txtGo.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 2.4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(3.2f, 1.35f);
        }

        private static void SpawnOrigamiJungleTree(string name, Transform parent, Vector3 pos, float scale, MaterialSet mats)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;
            tree.transform.localScale = Vector3.one * scale;

            CreateCylinderPart("Trunk", tree.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.55f, 1.5f, 0.55f), mats.DarkWood);
            CreateCylinderPart("CrownBottom", tree.transform, new Vector3(0f, 3.2f, 0f), new Vector3(2.8f, 0.8f, 2.8f), mats.FoliageGreen);
            CreateCylinderPart("CrownTop", tree.transform, new Vector3(0f, 4.3f, 0f), new Vector3(1.8f, 0.7f, 1.8f), mats.GrassTop);
        }

        private static float DistanceToPolylineXZ(Vector3 pt, List<Vector3> poly)
        {
            float minSq = float.MaxValue;
            Vector2 p = new Vector2(pt.x, pt.z);
            for (int i = 0; i < poly.Count - 1; i++)
            {
                Vector2 a = new Vector2(poly[i].x, poly[i].z);
                Vector2 b = new Vector2(poly[i + 1].x, poly[i + 1].z);
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float t = (lenSq > 0.0001f) ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                Vector2 proj = a + t * ab;
                float dSq = (p - proj).sqrMagnitude;
                if (dSq < minSq) minSq = dSq;
            }
            return Mathf.Sqrt(minSq);
        }

        private static float RandomTilt(int seed, float baseTilt)
        {
            return baseTilt + ((seed * 37) % 5) - 2f;
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform tr = parent.Find(childName);
            if (tr != null) Object.DestroyImmediate(tr.gameObject);
        }

        private static void DestroyGlobalIfExists(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        private static void SetObjProp(SerializedObject so, string name, Object value)
        {
            SerializedProperty prop = so.FindProperty(name);
            if (prop != null) prop.objectReferenceValue = value;
        }

        private static void SetIntProp(SerializedObject so, string name, int value)
        {
            SerializedProperty prop = so.FindProperty(name);
            if (prop != null) prop.intValue = value;
        }

        private static void SetFloatProp(SerializedObject so, string name, float value)
        {
            SerializedProperty prop = so.FindProperty(name);
            if (prop != null) prop.floatValue = value;
        }

        private static void SetBoolProp(SerializedObject so, string name, bool value)
        {
            SerializedProperty prop = so.FindProperty(name);
            if (prop != null) prop.boolValue = value;
        }
    }
}
