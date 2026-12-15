#if UNITY_EDITOR
using System.Collections.Generic;
using Chapter1.Common;
using Chapter1.RiverCrossing;
using Chapter3.NetBuild;
using PolyAndOlly.ChapterFlow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Membangun dunia tebing tinggi Arid Canyon 4.960m di SC_Chapter3-Revisi.unity:
    /// - Memasang 9 chunk Blender FBX (Assets/TearawayCanyonKit/Models/Environment/)
    /// - Memasang AbyssKillZone (jatuh ke jurang = mati & respawn!) di bawah setiap tebing
    /// - Merelokasi & mereskin 3 fase puzzle NetBuild (mengikat SlotTarget_i agar bug WorldPosition teratasi!)
    /// - Memasang Portal Kedatangan (Z=-148) & Altar Puncak Victory (Z=4.788: PaperFragment_Ch3 + Portal Ch. 4 2/2)
    /// </summary>
    public static class Chapter3CanyonWorldBuilder
    {
        private const string ScenePath = "Assets/Scenes/SC_Chapter3-Revisi.unity";
        private const string EnvFbxDir = "Assets/TearawayCanyonKit/Models/Environment";
        private const string PropFbxDir = "Assets/TearawayCanyonKit/Models/Props";
        private const string PortalVariantDir = "Assets/Prefabs/ChapterFlow/Variants";

        private static readonly string[] WalkableEnvChunks =
        {
            "Ch3_Terrain_Z0", "Ch3_Arena_Fase1", "Ch3_Terrain_Adv1",
            "Ch3_Arena_Fase2", "Ch3_Terrain_Adv2", "Ch3_Arena_Fase3", "Ch3_Terrain_Adv3"
        };

        private static readonly string[] VisualOnlyEnvChunks =
        {
            "Ch3_DistantMesas_Ring", "Ch3_CanyonGorge_Floor"
        };

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/Build Complete 4.960m Chapter 3 World (All Stages)", priority = 1)]
        public static void BuildFullChapter3World()
        {
            ChapterPortalFlowSetupTool.BuildAllPrefabsAndVariants();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var palette = Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette();
            Chapter3CanyonAtmosphereBuilder.ApplyLightingAndFog();

            BuildTerrainAndAbyssZones(palette);
            Physics.SyncTransforms();

            RelocateAndReskinNetBuildPhases(palette);
            Physics.SyncTransforms();

            InstallPuzzleMonumentTransforms(palette);
            Physics.SyncTransforms();

            InstallStartPortalAndEndAltar(palette);
            Chapter3CanyonObstaclesTool.RebuildAllZonesInternal(palette);
            Physics.SyncTransforms();

            Chapter3CanyonDressingBuilder.RebuildDressingAndCoinsInternal(palette);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=green>[Chapter3CanyonWorldBuilder]</color> SC_Chapter3-Revisi (4.960m Arid Canyon Biped-2) selesai dibangun & disimpan!");
        }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/2. Build Terrain Chunks & Abyss KillZones", priority = 11)]
        public static void BuildTerrainAndKillZonesMenu()
        {
            var palette = Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette();
            BuildTerrainAndAbyssZones(palette);
            SaveActive();
        }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/3. Relocate & Reskin NetBuild Phases (1..3)", priority = 12)]
        public static void RelocateNetBuildMenu()
        {
            var palette = Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette();
            RelocateAndReskinNetBuildPhases(palette);
            InstallPuzzleMonumentTransforms(palette);
            InstallStartPortalAndEndAltar(palette);
            SaveActive();
        }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/3b. Install Puzzle Monuments & Magic Transform", priority = 13)]
        public static void InstallPuzzleMonumentsMenu()
        {
            var palette = Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette();
            InstallPuzzleMonumentTransforms(palette);
            SaveActive();
        }

        public static void BuildTerrainAndAbyssZones(Dictionary<string, Material> palette)
        {
            // Hapus 4 kotak hijau primitif lama dari Chapter3RevisiBuilder
            var envRoot = GameObject.Find("Environment_Root");
            if (envRoot != null)
            {
                foreach (var oldName in new[] { "Island_1_Fase1", "Cliff_Wall_Fase1_to_2", "Island_2_Fase2", "Island_3_Fase3_Castle", "River_Bed" })
                {
                    var t = envRoot.transform.Find(oldName);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
            }

            var oldWorld = GameObject.Find("Ch3_AridCanyon_World");
            if (oldWorld != null) Object.DestroyImmediate(oldWorld);
            var worldRoot = new GameObject("Ch3_AridCanyon_World");

            // 1. Walkable cliff chunks (MeshCollider!)
            foreach (var chunk in WalkableEnvChunks)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvFbxDir}/{chunk}.fbx");
                if (fbx == null)
                {
                    Debug.LogWarning($"[Chapter3CanyonWorldBuilder] FBX tidak ditemukan: {chunk}.fbx");
                    continue;
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.name = chunk;
                go.transform.SetParent(worldRoot.transform, false);
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                Chapter3CanyonAtmosphereBuilder.RemapMaterials(go, palette);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = mf.gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = null;
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                }
            }

            // 2. Visual-only distant mesas & oasis water
            foreach (var chunk in VisualOnlyEnvChunks)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvFbxDir}/{chunk}.fbx");
                if (fbx == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.name = chunk;
                go.transform.SetParent(worldRoot.transform, false);
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                Chapter3CanyonAtmosphereBuilder.RemapMaterials(go, palette);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }

            // 3. Abyss KillZones bertingkat meliputi seluruh envelope extended S-Curve (X=-76..+96, Z=-136..+1384)
            var oldKz = GameObject.Find("Ch3_AbyssKillZones");
            if (oldKz != null) Object.DestroyImmediate(oldKz);
            var kzRoot = new GameObject("Ch3_AbyssKillZones");

            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch3_Z0", new Vector3(12f, -10f, -32f), new Vector3(280f, 4f, 240f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch3_Adv1", new Vector3(0f, -2f, 294f), new Vector3(300f, 4f, 400f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch3_Fase2", new Vector3(-58f, 6f, 520f), new Vector3(220f, 4f, 160f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch3_Adv2", new Vector3(4f, 12f, 745f), new Vector3(300f, 4f, 370f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch3_Fase3", new Vector3(66f, 26f, 986f), new Vector3(220f, 4f, 200f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch3_Adv3", new Vector3(0f, 32f, 1230f), new Vector3(300f, 4f, 360f));

            // 4. Air & WaterHazard dihapus penuh agar seluruh ngarai menjadi pure jurang (ditangani KillZone_Ch3_Fase2!)
            if (envRoot != null)
            {
                var water = envRoot.transform.Find("River_WaterHazard");
                if (water != null) Object.DestroyImmediate(water.gameObject);
            }
        }

        public static void RelocateAndReskinNetBuildPhases(Dictionary<string, Material> palette)
        {
            // Extended Arena NetBuild: Fase 1 (X=+54, Z=48..118), Fase 2 (X=-58, Z=470..570), Fase 3 (X=+66, Z=916..1056)
            // Delta dari layout lama: Fase 1 (+16, +30), Fase 2 (-12, +114), Fase 3 (+16, +214)
            MoveAndSkinPlatformGroup("Platform_Phase1_", new[] { "A", "B", "C", "D" }, new Vector3[]
            {
                new Vector3(54f - 9.5f, 6.25f, 64f), new Vector3(54f + 9.5f, 6.25f, 64f),
                new Vector3(54f - 9.5f, 6.25f, 78f), new Vector3(54f + 9.5f, 6.25f, 78f)
            }, palette);

            MoveAndSkinPlatformGroup("Platform_Phase2_", new[] { "A", "B", "C", "D", "E", "F" }, new Vector3[]
            {
                new Vector3(-58f - 11.5f, 22.2f, 482f), new Vector3(-58f - 11.5f, 22.2f, 493f), new Vector3(-58f - 11.5f, 22.2f, 504f),
                new Vector3(-58f + 11.5f, 22.2f, 482f), new Vector3(-58f + 11.5f, 22.2f, 493f), new Vector3(-58f + 11.5f, 22.2f, 504f)
            }, palette);

            MoveAndSkinPlatformGroup("Platform_Phase3_", new[] { "A", "B", "C", "D", "E", "F", "G", "H" }, new Vector3[]
            {
                new Vector3(66f - 17.5f, 42.2f, 958f), new Vector3(66f - 17.5f, 42.2f, 970f), new Vector3(66f - 17.5f, 42.2f, 982f), new Vector3(66f - 17.5f, 42.2f, 994f),
                new Vector3(66f + 17.5f, 42.2f, 958f), new Vector3(66f + 17.5f, 42.2f, 970f), new Vector3(66f + 17.5f, 42.2f, 982f), new Vector3(66f + 17.5f, 42.2f, 994f)
            }, palette);

            // 2. Relokasi & bind child SlotTarget_i pada StructureBuilder (6/6, 12/12, 14/14 utuh!)
            BindStructureSlotsWithOffset("Structure_Stairs_Phase1", Vector3.zero, slotZOverride: new[] { 92.0f, 93.8f, 95.6f, 97.4f, 99.2f, 101.0f }, baseY: 6.35f, stepY: 0.7f, centerX: 54f);
            BindBridgeStructureSlots("Structure_Bridge_Phase2", baseZ: 514.5f, stepZ: 4.9f, deckY: 22.0f, centerX: -58f);
            ShiftStructureSlotsToTargetCenter("Structure_Castle_Phase3", targetCenterX: 66.0f, targetCenterZ: 997.0f, targetMinY: 42.0f);

            // 3. Relokasi NPCs, Checkpoints Fase 1..3, & PhaseTriggers
            MoveObject("NPC_Tutorial_Ch3_Fase1", new Vector3(57.8f, 6.0f, 54f));
            MoveObject("NPC_Tutorial_Ch3_Fase2", new Vector3(-54.2f, 22.0f, 476f));
            MoveObject("NPC_Tutorial_Ch3_Fase3", new Vector3(69.8f, 42.0f, 936f));

            MoveCheckpoint("Checkpoint_0_Start", new Vector3(54f, 6.5f, 54f), new Vector3(52.2f, 6.5f, 53f), new Vector3(55.8f, 6.5f, 53f), isInitial: false);
            MoveCheckpoint("Checkpoint_1_Fase2Start", new Vector3(-58f, 22.5f, 476f), new Vector3(-59.8f, 22.5f, 475f), new Vector3(-56.2f, 22.5f, 475f), isInitial: false);
            MoveCheckpoint("Checkpoint_2_Fase3Start", new Vector3(66f, 42.5f, 932f), new Vector3(64.2f, 42.5f, 931f), new Vector3(67.8f, 42.5f, 931f), isInitial: false);

            MoveTrigger("PhaseTrigger_Fase1", new Vector3(54f, 8.5f, 70f), new Vector3(34f, 8f, 38f));
            MoveTrigger("PhaseTrigger_Fase2", new Vector3(-58f, 24.5f, 492f), new Vector3(38f, 8f, 38f));
            MoveTrigger("PhaseTrigger_Fase3", new Vector3(66f, 44.5f, 966f), new Vector3(54f, 8f, 52f));

            // 4. Gerbang belakang Istana Fase 3 monumental (pintu geser 26x15.2m + benteng sayap 60m menutup penuh tebing 54.5m!)
            foreach (var oldName in new[] { "Castle_ExitGate_ToAdv3", "Castle_ExitGate_FortressWall" })
            {
                var old = GameObject.Find(oldName);
                if (old != null) Object.DestroyImmediate(old);
            }
            var exitGate = Chapter3CanyonObstaclesTool.InstantiateMechanic("Ch3_CitadelExitGate_Door", null,
                "Castle_ExitGate_ToAdv3", new Vector3(66f, 42.0f, 1052f), Quaternion.identity, palette, addBoxCollider: false);
            exitGate.transform.localScale = new Vector3(1.55f, 2.02f, 1.35f);
            var exitCol = exitGate.AddComponent<BoxCollider>();
            exitCol.center = new Vector3(0f, 4.1f, 0f);
            exitCol.size = new Vector3(16.8f, 8.2f, 1.5f);

            BuildExitGateFortressWall(new Vector3(66f, 42.0f, 1052f), palette);

            var mgr = Object.FindFirstObjectByType<NetBuildPhaseController>();
            if (mgr != null)
            {
                var so = new SerializedObject(mgr);
                so.FindProperty("castleExitGateToAdv3").objectReferenceValue = exitGate;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mgr);
            }
        }

        private static GameObject AddBoxPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, bool addCol = false, Quaternion? localRot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (localRot.HasValue) go.transform.localRotation = localRot.Value;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!addCol) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void AddBrazier(Transform parent, string name, Vector3 localPos, Dictionary<string, Material> palette, float lightRange = 20f, float lightIntensity = 3.6f, float flameScale = 1.0f)
        {
            Material rockDeep = palette.TryGetValue("Mat_Ch3_TerracottaDark", out var td) ? td : null;
            Material goldMat = palette.TryGetValue("Mat_Ch3_ChevronGold", out var gm) ? gm : null;
            Material amberMat = palette.TryGetValue("Mat_Ch3_AmberGlow", out var am) ? am : goldMat;

            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);
            grp.localPosition = localPos;

            AddBoxPart(grp, "BowlBase", new Vector3(0f, 0.35f * flameScale, 0f), new Vector3(1.5f, 0.7f, 1.5f) * flameScale, rockDeep);
            AddBoxPart(grp, "BowlRim", new Vector3(0f, 0.85f * flameScale, 0f), new Vector3(2.1f, 0.38f, 2.1f) * flameScale, goldMat);
            AddBoxPart(grp, "FlameCore", new Vector3(0f, 1.55f * flameScale, 0f), new Vector3(1.1f, 1.3f, 1.1f) * flameScale, amberMat, localRot: Quaternion.Euler(14f, 45f, 12f));

            var lGo = new GameObject("FlameLight");
            lGo.transform.SetParent(grp, false);
            lGo.transform.localPosition = new Vector3(0f, 2.15f * flameScale, 0f);
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.66f, 0.22f);
            l.range = lightRange;
            l.intensity = lightIntensity;
        }

        private static void BuildExitGateFortressWall(Vector3 gateOrigin, Dictionary<string, Material> palette)
        {
            Material rockLight = palette.TryGetValue("Mat_Ch3_SandstoneLight", out var sl) ? sl : null;
            Material rockMid = palette.TryGetValue("Mat_Ch3_SandstoneMid", out var sm) ? sm : null;
            Material rockDark = palette.TryGetValue("Mat_Ch3_Terracotta", out var tr) ? tr : null;
            Material rockDeep = palette.TryGetValue("Mat_Ch3_TerracottaDark", out var td) ? td : null;
            Material goldMat = palette.TryGetValue("Mat_Ch3_ChevronGold", out var gm) ? gm : null;
            Material cyanMat = palette.TryGetValue("Mat_Ch3_OasisCyan", out var cm) ? cm : null;
            Material crimsonMat = palette.TryGetValue("Mat_Ch3_CrimsonCloth", out var cr) ? cr : rockDark;

            var root = new GameObject("Castle_ExitGate_FortressWall").transform;
            root.position = gateOrigin;

            // Left & right full-width bastion wings (X=35.5..53.5 and X=78.5..96.5 -> 61m total across 54.5m ledge, ZERO walk-around gap!)
            foreach (float side in new[] { -1f, 1f })
            {
                string tag = side < 0f ? "L" : "R";
                float wx = side * 21.5f;
                // Solid impenetrable wall collider rooted -4m into rock ledge
                AddBoxPart(root, $"WingWall_{tag}_Core", new Vector3(wx, 5.25f, 0f), new Vector3(18.0f, 18.5f, 3.6f), rockMid, addCol: true);
                AddBoxPart(root, $"WingWall_{tag}_Plinth", new Vector3(wx, -0.5f, 0f), new Vector3(18.4f, 5.0f, 4.4f), rockDeep);
                AddBoxPart(root, $"WingWall_{tag}_Frieze", new Vector3(wx, 12.6f, 0f), new Vector3(18.4f, 1.8f, 4.2f), rockDark);
                AddBoxPart(root, $"WingWall_{tag}_GoldBand", new Vector3(wx, 10.6f, 0f), new Vector3(18.2f, 0.55f, 4.0f), goldMat);
                AddBoxPart(root, $"WingWall_{tag}_Parapet", new Vector3(wx, 14.55f, 0f), new Vector3(18.2f, 1.6f, 3.9f), rockLight);
                // 5 stepped merlons crowning each bastion wing
                for (int i = 0; i < 5; i++)
                {
                    float mx = wx - 6.8f + i * 3.4f;
                    AddBoxPart(root, $"WingWall_{tag}_Merlon_{i}", new Vector3(mx, 16.10f, 0f), new Vector3(1.9f, 1.55f, 3.6f), rockLight);
                }

                // Inner towering gatehouse pylon framing the 26m monumental sliding door (20.2m tall!)
                float ix = side * 13.7f;
                AddBoxPart(root, $"InnerTower_{tag}_Shaft", new Vector3(ix, 9.6f, 0.2f), new Vector3(4.6f, 20.4f, 5.2f), rockLight, addCol: true);
                AddBoxPart(root, $"InnerTower_{tag}_Base", new Vector3(ix, 1.0f, 0.2f), new Vector3(5.6f, 5.0f, 6.2f), rockDeep);
                AddBoxPart(root, $"InnerTower_{tag}_Collar", new Vector3(ix, 18.8f, 0.2f), new Vector3(5.8f, 1.8f, 6.4f), rockDark);
                AddBoxPart(root, $"InnerTower_{tag}_GoldTrim", new Vector3(ix, 19.9f, 0.2f), new Vector3(5.0f, 0.55f, 5.6f), goldMat);
                AddBoxPart(root, $"InnerTower_{tag}_Finial", new Vector3(ix, 21.4f, 0.2f), new Vector3(2.4f, 2.4f, 2.4f), goldMat, localRot: Quaternion.Euler(0f, 45f, 0f));
                AddBrazier(root, $"InnerTower_{tag}_Brazier", new Vector3(ix, 20.15f, -2.1f), palette, lightRange: 22f, lightIntensity: 3.8f, flameScale: 1.05f);
                // Vertical crimson heraldic banner hanging on south face (toward Fase 3 players)
                AddBoxPart(root, $"InnerTower_{tag}_Banner", new Vector3(ix, 11.4f, -2.55f), new Vector3(2.1f, 6.8f, 0.18f), crimsonMat);
                AddBoxPart(root, $"InnerTower_{tag}_BannerEmblem", new Vector3(ix, 12.2f, -2.68f), new Vector3(1.1f, 1.1f, 0.12f), goldMat, localRot: Quaternion.Euler(0f, 0f, 45f));

                // Outer cliff watchtower sealing the cliff rim edge cleanly with deep rock buttress
                float ox = side * 29.2f;
                AddBoxPart(root, $"OuterTower_{tag}_Shaft", new Vector3(ox, 8.2f, 0f), new Vector3(4.8f, 18.4f, 5.2f), rockMid, addCol: true);
                AddBoxPart(root, $"OuterTower_{tag}_Buttress", new Vector3(ox, -7.0f, 0f), new Vector3(5.6f, 16.0f, 6.0f), rockDeep);
                AddBoxPart(root, $"OuterTower_{tag}_Crown", new Vector3(ox, 17.6f, 0f), new Vector3(5.8f, 1.6f, 6.0f), rockDark);
                AddBrazier(root, $"OuterTower_{tag}_Brazier", new Vector3(ox, 18.4f, 0f), palette, lightRange: 18f, lightIntensity: 2.8f, flameScale: 0.9f);
            }

            // Monumental overhead arch lintel sealing cleanly over the 26m central doorway (stays standing on inner towers when door opens!)
            AddBoxPart(root, "ArchLintel_Main", new Vector3(0f, 15.35f, 0.2f), new Vector3(30.4f, 3.2f, 4.4f), rockDark, addCol: true);
            AddBoxPart(root, "ArchLintel_Crown", new Vector3(0f, 17.60f, 0.2f), new Vector3(22.0f, 1.5f, 3.8f), rockLight);
            AddBoxPart(root, "ArchLintel_GoldBar", new Vector3(0f, 13.75f, -1.95f), new Vector3(25.8f, 0.55f, 0.55f), goldMat);
            AddBoxPart(root, "ArchLintel_Medallion", new Vector3(0f, 15.85f, -2.15f), new Vector3(3.1f, 3.1f, 0.55f), goldMat, localRot: Quaternion.Euler(0f, 0f, 45f));
            AddBoxPart(root, "ArchLintel_Gem", new Vector3(0f, 15.85f, -2.42f), new Vector3(1.6f, 1.6f, 0.35f), cyanMat, localRot: Quaternion.Euler(0f, 0f, 45f));
        }

        public static void InstallStartPortalAndEndAltar(Dictionary<string, Material> palette)
        {
            // 1. Portal Kedatangan MASSIVE (4.4x -> ~10.1x11.7m) menempel rapat & berwibawa di tebing ngarai!
            foreach (var n in new[] { "CP_Z0_Start", "ArrivalPortal_FromCh2", "Arrival_CanyonPortalWall" })
            {
                var old = GameObject.Find(n);
                if (old != null) Object.DestroyImmediate(old);
            }
            var cpStart = CreateCheckpointObject("CP_Z0_Start", new Vector3(-24f, 4.5f, -116f), 0, isInitial: true, isSub: false);

            const float arrScale = 4.4f;
            BuildCanyonPortalWall(
                wallName: "Arrival_CanyonPortalWall",
                origin: new Vector3(-24f, 4.0f, -130.0f),
                faceZOffset: 0f,
                forwardSign: 1f,
                wallWidth: 38f,
                wallHeight: 32f,
                wallDepth: 12f,
                deepRootY: -55f,
                portalScale: arrScale,
                isMossyEnd: false,
                palette: palette);

            var arrivalPref = AssetDatabase.LoadAssetAtPath<GameObject>($"{PortalVariantDir}/PF_PortalArrival_AridCanyon_Ch3.prefab");
            if (arrivalPref != null)
            {
                var arr = (GameObject)PrefabUtility.InstantiatePrefab(arrivalPref);
                arr.name = "ArrivalPortal_FromCh2";
                arr.transform.position = new Vector3(-24f, 4.0f, -129.10f);
                arr.transform.rotation = Quaternion.identity;
                arr.transform.localScale = Vector3.one * arrScale;

                // Keep landing points cleanly on plaza (NOT pushed far out by 4.4x parent scale!)
                var exitC = arr.transform.Find("Portal_ExitCenter");
                if (exitC != null) exitC.localPosition = new Vector3(0f, 0.55f, 0.25f);
                var polyLand = arr.transform.Find("Poly_LandPoint");
                if (polyLand != null) polyLand.localPosition = new Vector3(-0.409f, 0.116f, 1.84f); // (-25.8, 4.51, -121.0)
                var ollyLand = arr.transform.Find("Olly_LandPoint");
                if (ollyLand != null) ollyLand.localPosition = new Vector3( 0.409f, 0.116f, 1.84f); // (-22.2, 4.51, -121.0)
                var glow = arr.transform.Find("Portal_GlowLight")?.GetComponent<Light>();
                if (glow != null)
                {
                    glow.range = 34f;
                    glow.intensity = 8.2f;
                    glow.transform.localPosition = new Vector3(0f, 1.35f, 0.72f);
                }

                var intro = arr.GetComponent<ChapterPortalArrivalIntro>();
                if (intro != null)
                {
                    var so = new SerializedObject(intro);
                    so.FindProperty("expectedStartCheckpoint").objectReferenceValue = cpStart;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(intro);
                }
            }

            // Posisikan Poly, Olly & kamera pemain di plaza awal Z0 (kamera bersih di depan tembok ngarai!)
            MoveObject("Poly", new Vector3(-25.8f, 4.6f, -116f));
            MoveObject("Olly", new Vector3(-22.2f, 4.6f, -116f));
            MoveObject("Poly Camera", new Vector3(-25.8f, 8.2f, -124.5f));
            MoveObject("Olly Camera", new Vector3(-22.2f, 8.2f, -124.5f));

            // 2. Victory Summit: Tembok Ngarai Berlumut + Portal Akhir MASSIVE (4.6x -> ~10.6x12.2m)
            foreach (var n in new[] { "Ch3_BorderGate_ToCh4", "Portal_To_SC_Chapter4-Revisi", "PaperFragment_Ch3", "Victory_CanyonPortalWall" })
            {
                var old = GameObject.Find(n);
                if (old != null) Object.DestroyImmediate(old);
            }

            const float vicScale = 4.6f;
            BuildCanyonPortalWall(
                wallName: "Victory_CanyonPortalWall",
                origin: new Vector3(0f, 54.0f, 1378.0f),
                faceZOffset: 0f,
                forwardSign: -1f,
                wallWidth: 42f,
                wallHeight: 35f,
                wallDepth: 12f,
                deepRootY: -10f,
                portalScale: vicScale,
                isMossyEnd: true,
                palette: palette);

            var gatePref = AssetDatabase.LoadAssetAtPath<GameObject>($"{PortalVariantDir}/PF_PortalGate_AridCanyon_Ch3.prefab");
            ChapterPortalGate portalGate = null;
            if (gatePref != null)
            {
                var gGo = (GameObject)PrefabUtility.InstantiatePrefab(gatePref);
                gGo.name = "Portal_To_SC_Chapter4-Revisi";
                gGo.transform.position = new Vector3(0f, 54.0f, 1376.85f);
                gGo.transform.rotation = Quaternion.identity;
                gGo.transform.localScale = Vector3.one * vicScale;
                portalGate = gGo.GetComponent<ChapterPortalGate>();
                if (portalGate != null)
                {
                    portalGate.SetDormantImmediate();
                    EditorUtility.SetDirty(portalGate);
                }
                var glow = gGo.transform.Find("Portal_GlowLight")?.GetComponent<Light>();
                if (glow != null)
                {
                    glow.range = 38f;
                    glow.intensity = 8.8f;
                    glow.transform.localPosition = new Vector3(0f, 1.35f, -0.72f);
                }
                var statusLbl = gGo.transform.Find("Portal_StatusLabel");
                if (statusLbl != null)
                {
                    // Cleanly centered in the open dark frieze band ABOVE the 4.6x arch stones (zero overlap!)
                    statusLbl.localPosition = new Vector3(0f, 2.96f, -0.82f);
                    statusLbl.localScale = Vector3.one * 0.56f;
                }
            }

            var fragPref = AssetDatabase.LoadAssetAtPath<GameObject>($"{PortalVariantDir}/PF_PaperFragment_AridCanyon_Ch3.prefab");
            ChapterPaperFragmentPickup fragComp = null;
            if (fragPref != null)
            {
                var fGo = (GameObject)PrefabUtility.InstantiatePrefab(fragPref);
                fGo.name = "PaperFragment_Ch3";
                fGo.transform.position = new Vector3(0f, 54.0f, 1366f);
                fGo.transform.rotation = Quaternion.identity;
                fragComp = fGo.GetComponent<ChapterPaperFragmentPickup>();
                if (fragComp != null)
                {
                    fragComp.Configure("page_ch3", ChapterPortalBiome.AridCanyon_Ch3, portalGate, true, true, 4.6f, "Ambil Potongan Kertas");
                    EditorUtility.SetDirty(fragComp);
                }
            }

            var mgr = Object.FindFirstObjectByType<NetBuildPhaseController>();
            if (mgr != null)
            {
                var so = new SerializedObject(mgr);
                if (portalGate != null) so.FindProperty("portalToChapter4").objectReferenceValue = portalGate.gameObject;
                so.FindProperty("portalGateToChapter4").objectReferenceValue = portalGate;
                so.FindProperty("paperFragmentReward").objectReferenceValue = fragComp;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mgr);
            }
        }

        private static void BuildCanyonPortalWall(
            string wallName,
            Vector3 origin,
            float faceZOffset,
            float forwardSign,
            float wallWidth,
            float wallHeight,
            float wallDepth,
            float deepRootY,
            float portalScale,
            bool isMossyEnd,
            Dictionary<string, Material> palette)
        {
            Material rockLight = palette.TryGetValue("Mat_Ch3_SandstoneLight", out var sl) ? sl : null;
            Material rockMid = palette.TryGetValue("Mat_Ch3_SandstoneMid", out var sm) ? sm : null;
            Material rockDark = palette.TryGetValue("Mat_Ch3_Terracotta", out var tr) ? tr : null;
            Material rockDeep = palette.TryGetValue("Mat_Ch3_TerracottaDark", out var td) ? td : null;
            Material goldMat = palette.TryGetValue("Mat_Ch3_ChevronGold", out var gm) ? gm : null;
            Material cyanMat = palette.TryGetValue("Mat_Ch3_OasisCyan", out var cm) ? cm : null;
            Material mossMat = palette.TryGetValue("Mat_Ch3_MossStone", out var mm) ? mm : rockMid;
            Material pineMat = palette.TryGetValue("Mat_Ch3_PineGreen", out var pm) ? pm : mossMat;

            var root = new GameObject(wallName).transform;
            root.position = origin;

            float f = forwardSign >= 0f ? 1f : -1f;
            float backDir = -f;
            float coreLocalZ = faceZOffset + backDir * (wallDepth * 0.5f);
            float baseDrop = origin.y - deepRootY;
            float totalH = wallHeight + baseDrop;
            float centerY = (wallHeight - baseDrop) * 0.5f;

            // Proportional portal geometry for truly MASSIVE imposing presence
            float archW = 2.30f * portalScale;
            float archH = 2.65f * portalScale;
            float pylonX = archW * 0.5f + 2.55f;
            float pylonH = archH + 4.35f;
            float browY = archH + 4.85f;
            float browH = 3.2f;
            float browBottom = browY - browH * 0.5f;
            float browW = (pylonX + 2.0f) * 2.0f;
            float brazierX = pylonX + 1.55f;

            // 1. Massive stratified canyon cliff wall rooted deep into the gorge abyss (ZERO floating!)
            AddBoxPart(root, "CliffCore_Main", new Vector3(0f, centerY, coreLocalZ), new Vector3(wallWidth, totalH, wallDepth), rockMid, addCol: true);
            AddBoxPart(root, "CliffCore_LowerBand", new Vector3(0f, -baseDrop * 0.5f, coreLocalZ + backDir * 0.25f), new Vector3(wallWidth + 1.8f, baseDrop + 2.2f, wallDepth + 0.8f), rockDeep);
            AddBoxPart(root, "CliffCore_MidStrata", new Vector3(0f, wallHeight * 0.50f, coreLocalZ + f * 0.35f), new Vector3(wallWidth + 0.8f, wallHeight * 0.20f, wallDepth + 0.4f), rockDark);
            AddBoxPart(root, "CliffCore_TopCrown", new Vector3(0f, wallHeight * 0.96f, coreLocalZ + backDir * 0.5f), new Vector3(wallWidth + 2.0f, 3.8f, wallDepth + 1.4f), isMossyEnd ? mossMat : rockLight);
            AddBoxPart(root, "CliffCore_UpperMesa", new Vector3(0f, wallHeight + 3.0f, coreLocalZ + backDir * 1.4f), new Vector3(wallWidth * 0.72f, 4.8f, wallDepth * 0.88f), isMossyEnd ? pineMat : rockDark);

            // 2. Stepped rock shoulders jutting forward on left/right (distinct X widths so ZERO coplanar faces!)
            foreach (float side in new[] { -1f, 1f })
            {
                string tag = side < 0f ? "L" : "R";
                float shX = side * (wallWidth * 0.36f);
                float shW = wallWidth * 0.24f;
                AddBoxPart(root, $"CliffShoulder_{tag}_Lower", new Vector3(shX, wallHeight * 0.28f, faceZOffset + f * 1.15f), new Vector3(shW, wallHeight * 0.58f, 4.9f), rockDark, addCol: true);
                AddBoxPart(root, $"CliffShoulder_{tag}_Upper", new Vector3(shX + side * 0.8f, wallHeight * 0.70f, faceZOffset + f * 0.55f), new Vector3(shW * 0.82f, wallHeight * 0.42f, 4.1f), isMossyEnd ? mossMat : rockMid);
                AddBoxPart(root, $"CliffShoulder_{tag}_Ledge", new Vector3(shX + side * 0.8f, wallHeight * 0.56f, faceZOffset + f * 1.60f), new Vector3(shW * 0.96f, 1.35f, 2.9f), isMossyEnd ? pineMat : rockLight);
                AddBoxPart(root, $"CliffShoulder_{tag}_Buttress", new Vector3(shX, -baseDrop * 0.48f, faceZOffset + f * 0.85f), new Vector3(shW * 0.90f, baseDrop + 1.5f, 4.4f), rockDeep);

                // Monumental flanking obelisk pylon (ZERO coplanar floor/face seams)
                float px = side * pylonX;
                AddBoxPart(root, $"PortalPylon_{tag}_Base", new Vector3(px, 1.55f, faceZOffset + f * 1.05f), new Vector3(3.4f, 3.3f, 3.2f), rockDeep, addCol: true);
                AddBoxPart(root, $"PortalPylon_{tag}_Shaft", new Vector3(px, 3.2f + (pylonH - 3.2f) * 0.5f, faceZOffset + f * 0.95f), new Vector3(2.6f, pylonH - 3.2f, 2.5f), rockLight, addCol: true);
                AddBoxPart(root, $"PortalPylon_{tag}_RuneStrip", new Vector3(px, 3.4f + (pylonH - 5.2f) * 0.5f, faceZOffset + f * 2.26f), new Vector3(0.55f, pylonH - 5.6f, 0.24f), cyanMat);
                AddBoxPart(root, $"PortalPylon_{tag}_GoldCollar", new Vector3(px, pylonH + 0.10f, faceZOffset + f * 0.95f), new Vector3(3.15f, 0.72f, 3.05f), goldMat);
                AddBoxPart(root, $"PortalPylon_{tag}_Cap", new Vector3(px, pylonH + 1.45f, faceZOffset + f * 0.95f), new Vector3(2.2f, 2.2f, 2.2f), goldMat, localRot: Quaternion.Euler(0f, 45f, 0f));

                // Grounded giant brazier sunk -0.18m into floor (zero coplanar Y-MIN with Pylon Base!)
                float bx = side * brazierX;
                AddBoxPart(root, $"PortalBrazier_{tag}_Pedestal", new Vector3(bx, 1.25f, faceZOffset + f * 3.1f), new Vector3(2.6f, 2.86f, 2.6f), rockDeep, addCol: true);
                AddBrazier(root, $"PortalBrazier_{tag}", new Vector3(bx, 2.68f, faceZOffset + f * 3.1f), palette, lightRange: 28f, lightIntensity: 4.5f, flameScale: 1.38f);
            }

            // 3. Carved stone arch brow with ZERO coplanar faces (GoldTrim protrudes +0.42m clearly ahead of Lintel!)
            AddBoxPart(root, "PortalBrow_Lintel", new Vector3(0f, browY, faceZOffset + f * 1.15f), new Vector3(browW, browH, 3.6f), rockDark);
            AddBoxPart(root, "PortalBrow_GoldTrim", new Vector3(0f, browBottom - 0.24f, faceZOffset + f * 3.05f), new Vector3(browW - 2.6f, 0.62f, 0.72f), goldMat);
            AddBoxPart(root, "PortalBrow_Crest", new Vector3(0f, browY + browH * 0.5f + 1.45f, faceZOffset + f * 0.95f), new Vector3(browW * 0.62f, 2.9f, 3.1f), isMossyEnd ? mossMat : rockLight);
            AddBoxPart(root, "PortalBrow_Keystone", new Vector3(0f, browY + 0.55f, faceZOffset + f * 3.28f), new Vector3(3.6f, 3.6f, 0.64f), goldMat, localRot: Quaternion.Euler(0f, 0f, 45f));
            AddBoxPart(root, "PortalBrow_CoreGem", new Vector3(0f, browY + 0.55f, faceZOffset + f * 3.58f), new Vector3(1.85f, 1.85f, 0.36f), cyanMat, localRot: Quaternion.Euler(0f, 0f, 45f));

            // Dark recessed stone alcove backing sized strictly INSIDE the curved arch stones (no square corners peeking out!)
            AddBoxPart(root, "PortalRecess_DarkBack", new Vector3(0f, archH * 0.43f, faceZOffset + f * 0.22f), new Vector3(archW * 0.86f, archH * 0.86f, 0.44f), rockDeep);

            if (isMossyEnd)
            {
                AddBoxPart(root, "MossTrim_L", new Vector3(-wallWidth * 0.34f, wallHeight * 0.99f, faceZOffset + f * 0.5f), new Vector3(wallWidth * 0.28f, 1.8f, 3.8f), pineMat);
                AddBoxPart(root, "MossTrim_R", new Vector3( wallWidth * 0.34f, wallHeight * 0.99f, faceZOffset + f * 0.5f), new Vector3(wallWidth * 0.28f, 1.8f, 3.8f), pineMat);
            }
        }

        private static void MoveAndSkinPlatformGroup(string prefix, string[] ids, Vector3[] worldPositions, Dictionary<string, Material> palette)
        {
            var ringFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFbxDir}/Ch3_RuinsSunkenPlatform.fbx");
            for (int i = 0; i < ids.Length && i < worldPositions.Length; i++)
            {
                var go = GameObject.Find(prefix + ids[i]);
                if (go == null) continue;
                go.transform.position = worldPositions[i];

                // Nonaktifkan rim & foundation lama agar ZERO Z-fighting dengan Ch3_RuinsRimSkin!
                var vis = go.transform.Find("Sunken_Platform_Visual");
                if (vis != null)
                {
                    var oldRim = vis.Find("Outer_Rim_Ring");
                    if (oldRim != null) oldRim.gameObject.SetActive(false);
                    var oldBase = vis.Find("Base_Foundation");
                    if (oldBase != null) oldBase.gameObject.SetActive(false);
                    var basin = vis.Find("Basin_Floor");
                    if (basin != null && palette != null && palette.TryGetValue("Mat_Ch3_TerracottaDark", out var darkMat))
                    {
                        var br = basin.GetComponent<Renderer>();
                        if (br != null) br.sharedMaterial = darkMat;
                    }
                }

                var oldSkin = go.transform.Find("Ch3_RuinsRimSkin");
                if (oldSkin != null) Object.DestroyImmediate(oldSkin.gameObject);
                if (ringFbx != null)
                {
                    var skin = (GameObject)PrefabUtility.InstantiatePrefab(ringFbx);
                    skin.name = "Ch3_RuinsRimSkin";
                    skin.transform.SetParent(go.transform, false);
                    skin.transform.localPosition = Vector3.zero;
                    Chapter3CanyonAtmosphereBuilder.RemapMaterials(skin, palette);
                    foreach (var c in skin.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                }
            }
        }

        private static void ShiftStructureSlotsToTargetCenter(string builderName, float targetCenterX, float targetCenterZ, float targetMinY)
        {
            var go = GameObject.Find(builderName);
            var sb = go != null ? go.GetComponent<StructureBuilder>() : null;
            if (sb == null || sb.Slots.Count == 0) return;

            var slots = sb.Slots;
            float sumX = 0f;
            float sumZ = 0f;
            float minY = float.MaxValue;
            for (int i = 0; i < slots.Count; i++)
            {
                Vector3 cur = slots[i].targetTransform != null ? slots[i].targetTransform.position : slots[i].localPosition;
                sumX += cur.x;
                sumZ += cur.z;
                if (cur.y < minY) minY = cur.y;
            }
            float deltaX = targetCenterX - (sumX / slots.Count);
            float deltaZ = targetCenterZ - (sumZ / slots.Count);
            float deltaY = Mathf.Abs(minY - targetMinY) > 6.0f ? (targetMinY - minY) : 0f;

            var oldTargets = go.transform.Find("SlotTargets");
            var existingPositions = new Vector3[slots.Count];
            var existingRotations = new Quaternion[slots.Count];
            for (int i = 0; i < slots.Count; i++)
            {
                existingPositions[i] = slots[i].targetTransform != null ? slots[i].targetTransform.position : slots[i].localPosition;
                existingRotations[i] = slots[i].targetTransform != null ? slots[i].targetTransform.rotation : Quaternion.Euler(slots[i].localEulerAngles);
            }
            if (oldTargets != null) Object.DestroyImmediate(oldTargets.gameObject);
            var tRoot = new GameObject("SlotTargets").transform;
            tRoot.SetParent(go.transform, false);

            for (int i = 0; i < slots.Count; i++)
            {
                Vector3 wp = new Vector3(existingPositions[i].x + deltaX, existingPositions[i].y + deltaY, existingPositions[i].z + deltaZ);
                var t = new GameObject($"SlotTarget_{i}").transform;
                t.SetParent(tRoot, false);
                t.position = wp;
                t.rotation = existingRotations[i];
                slots[i].targetTransform = t;
                slots[i].localPosition = wp;
            }
            EditorUtility.SetDirty(sb);
        }

        private static void BindStructureSlotsWithOffset(string builderName, Vector3 offset, float[] slotZOverride = null, float baseY = 0f, float stepY = 0f, float centerX = 0f)
        {
            var go = GameObject.Find(builderName);
            var sb = go != null ? go.GetComponent<StructureBuilder>() : null;
            if (sb == null) return;

            var oldTargets = go.transform.Find("SlotTargets");
            if (oldTargets != null) Object.DestroyImmediate(oldTargets.gameObject);
            var tRoot = new GameObject("SlotTargets").transform;
            tRoot.SetParent(go.transform, false);

            var slots = sb.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                Vector3 wp = slots[i].localPosition + offset;
                if (slotZOverride != null && i < slotZOverride.Length)
                {
                    wp = new Vector3(centerX, baseY + i * stepY, slotZOverride[i]);
                }
                var t = new GameObject($"SlotTarget_{i}").transform;
                t.SetParent(tRoot, false);
                t.position = wp;
                t.rotation = Quaternion.Euler(slots[i].localEulerAngles);
                slots[i].targetTransform = t;
                slots[i].localPosition = wp;
            }
            EditorUtility.SetDirty(sb);
        }

        private static void BindBridgeStructureSlots(string builderName, float baseZ, float stepZ, float deckY, float centerX = 0f)
        {
            var go = GameObject.Find(builderName);
            var sb = go != null ? go.GetComponent<StructureBuilder>() : null;
            if (sb == null) return;

            var oldTargets = go.transform.Find("SlotTargets");
            if (oldTargets != null) Object.DestroyImmediate(oldTargets.gameObject);
            var tRoot = new GameObject("SlotTargets").transform;
            tRoot.SetParent(go.transform, false);

            var slots = sb.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                bool isPillar = i < 6;
                int k = isPillar ? i : (i - 6);
                float z = baseZ + k * stepZ;
                float y = isPillar ? (deckY - 6.0f) : (deckY + 0.1f);
                Vector3 scale = isPillar ? new Vector3(2.2f, 6.2f, 2.2f) : new Vector3(4.6f, 0.48f, 5.1f);
                Vector3 wp = new Vector3(centerX, y, z);

                var t = new GameObject($"SlotTarget_{i}").transform;
                t.SetParent(tRoot, false);
                t.position = wp;
                slots[i].targetTransform = t;
                slots[i].localPosition = wp;
                slots[i].targetScale = scale;
            }
            EditorUtility.SetDirty(sb);
        }

        public static SimpleCheckpoint CreateCheckpointObject(string name, Vector3 pos, int cpIndex, bool isInitial, bool isSub, Transform parent = null, Vector3? rightOverride = null)
        {
            Vector3 right = rightOverride.HasValue && rightOverride.Value.sqrMagnitude > 1e-4f
                ? rightOverride.Value.normalized
                : Vector3.right;
            Vector3 fwd = Vector3.Cross(right, Vector3.up).normalized;

            var cpGo = new GameObject(name);
            if (parent != null) cpGo.transform.SetParent(parent, false);
            cpGo.transform.position = pos;
            if (rightOverride.HasValue) cpGo.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            var col = cpGo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(10f, 5f, 8f);
            var cp = cpGo.AddComponent<SimpleCheckpoint>();

            var p1 = new GameObject("SpawnPoint_P1").transform; p1.SetParent(cpGo.transform, false); p1.localPosition = new Vector3(-1.8f, 0f, 0f);
            var p2 = new GameObject("SpawnPoint_P2").transform; p2.SetParent(cpGo.transform, false); p2.localPosition = new Vector3(1.8f, 0f, 0f);

            var so = new SerializedObject(cp);
            so.FindProperty("checkpointIndex").intValue = cpIndex;
            so.FindProperty("isInitialCheckpoint").boolValue = isInitial;
            so.FindProperty("isAdventureSubCheckpoint").boolValue = isSub;
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = p1;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = p2;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Penanda visual bendera checkpoint gurun di tepi kanan lokal (tidak menghalangi lane)
            AttachCheckpointBanner(cpGo.transform, right);
            return cp;
        }

        private static void AttachCheckpointBanner(Transform cpTransform, Vector3? rightOverride = null)
        {
            var old = cpTransform.Find("CheckpointBanner_Visual");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Vector3 right = rightOverride.HasValue && rightOverride.Value.sqrMagnitude > 1e-4f
                ? rightOverride.Value.normalized
                : Vector3.right;
            Quaternion yaw = Quaternion.LookRotation(Vector3.Cross(right, Vector3.up).normalized, Vector3.up);

            // Hindari bertabrakan dengan NPC_Tutorial_Ch3_* dan wajib menapak 4/4 di terrain solid!
            float[] latCandidates = { 4.1f, -4.1f, 4.8f, -4.8f, 3.4f, -3.4f };
            Vector3 chosen = cpTransform.position + right * 4.1f + Vector3.down * 0.5f;
            bool found = false;
            var npcs = GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Include);

            foreach (float lat in latCandidates)
            {
                Vector3 wp = cpTransform.position + right * lat + Vector3.down * 0.5f;
                if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(wp.x, wp.z, cpTransform.position.y + 0.5f, out float gy))
                    continue;
                wp.y = gy;
                if (!Chapter3LaneSymmetry.IsFootprintGrounded(wp, yaw, 0.5f, 0.5f, gy, 0.9f))
                    continue;

                bool hitsNpc = false;
                foreach (var tf in npcs)
                {
                    if (!tf.name.StartsWith("NPC_Tutorial_Ch3_")) continue;
                    Vector3 d = tf.position - wp; d.y = 0f;
                    if (d.sqrMagnitude < 2.2f * 2.2f) { hitsNpc = true; break; }
                }
                if (hitsNpc) continue;

                chosen = wp;
                found = true;
                break;
            }
            if (!found)
            {
                if (!Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(chosen.x, chosen.z, cpTransform.position.y + 0.5f, out float fy))
                    return;
                chosen.y = fy;
            }

            var pal = Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette();
            Chapter3CanyonObstaclesTool.InstantiateMechanic("Ch3_Checkpoint_Banner", cpTransform, "CheckpointBanner_Visual", chosen, yaw, pal, addBoxCollider: false);
        }

        private static void CreateAbyssKillZone(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = size;
            go.AddComponent<AbyssKillZone>();
        }

        private static void MoveObject(string name, Vector3 pos)
        {
            var go = GameObject.Find(name);
            if (go != null) go.transform.position = pos;
        }

        private static void MoveCheckpoint(string name, Vector3 pos, Vector3 p1, Vector3 p2, bool isInitial)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = pos;
            var sp1 = go.transform.Find("SpawnPoint_P1"); if (sp1 != null) sp1.position = p1;
            var sp2 = go.transform.Find("SpawnPoint_P2"); if (sp2 != null) sp2.position = p2;
            var cp = go.GetComponent<SimpleCheckpoint>();
            if (cp != null)
            {
                var so = new SerializedObject(cp);
                so.FindProperty("isInitialCheckpoint").boolValue = isInitial;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cp);
            }
            AttachCheckpointBanner(go.transform);
        }

        private static void MoveTrigger(string name, Vector3 pos, Vector3 size)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = pos;
            var bc = go.GetComponent<BoxCollider>();
            if (bc != null) bc.size = size;
        }

        public static void InstallPuzzleMonumentTransforms(Dictionary<string, Material> palette)
        {
            const string monDir = "Assets/TearawayCanyonKit/Models/Monuments";
            string matPath = $"{Chapter3CanyonAtmosphereBuilder.MatDir}/Mat_Ch3_MagicMaterialize_Template.mat";
            Shader magicSh = Shader.Find("PolyAndOlly/Ch3_MagicMaterializeLit");
            Material magicTemplate = null;
            if (magicSh != null)
            {
                magicTemplate = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (magicTemplate == null) { magicTemplate = new Material(magicSh); AssetDatabase.CreateAsset(magicTemplate, matPath); }
                else magicTemplate.shader = magicSh;
                magicTemplate.SetColor("_EdgeColor", new Color(1.00f, 0.85f, 0.36f, 1.0f));
                magicTemplate.SetColor("_EdgeColor2", new Color(0.18f, 0.92f, 0.86f, 1.0f));
                magicTemplate.SetFloat("_EdgeWidth", 1.35f);
                magicTemplate.SetFloat("_EdgeIntensity", 3.2f);
                EditorUtility.SetDirty(magicTemplate);
            }

            var puffMat = EnsureMagicSparkleMaterial();
            var chargeClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_MagicTransform_Charge.wav");
            var revealClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_MagicTransform_Reveal.wav");

            // Isolated opaque turquoise ceramic tile clone ONLY for the 3 monuments (NEVER touches Mat_Ch3_OasisCyan.mat!)
            string opaqueTilePath = $"{Chapter3CanyonAtmosphereBuilder.MatDir}/Mat_Ch3_OasisTile_Opaque.mat";
            var opaqueTile = AssetDatabase.LoadAssetAtPath<Material>(opaqueTilePath);
            Shader litSh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (opaqueTile == null && litSh != null)
            {
                opaqueTile = new Material(litSh);
                AssetDatabase.CreateAsset(opaqueTile, opaqueTilePath);
            }
            if (opaqueTile != null)
            {
                Color teal = new Color(0.14f, 0.68f, 0.66f, 1.0f);
                if (opaqueTile.HasProperty("_BaseColor")) opaqueTile.SetColor("_BaseColor", teal);
                opaqueTile.color = teal;
                if (opaqueTile.HasProperty("_Smoothness")) opaqueTile.SetFloat("_Smoothness", 0.42f);
                if (opaqueTile.HasProperty("_Metallic")) opaqueTile.SetFloat("_Metallic", 0.08f);
                if (opaqueTile.HasProperty("_Surface")) opaqueTile.SetFloat("_Surface", 0f);
                opaqueTile.renderQueue = -1;
                EditorUtility.SetDirty(opaqueTile);
            }
            var monPalette = new Dictionary<string, Material>(palette);
            if (opaqueTile != null) monPalette["Mat_Ch3_OasisCyan"] = opaqueTile;

            void SetupMonument(
                string builderName,
                string fbxName,
                string objName,
                Vector3 worldPos,
                float fxRadius,
                float fxHeight,
                float milestoneTime,
                System.Action<Transform, List<Collider>> buildColliders)
            {
                var builderGo = GameObject.Find(builderName);
                var sb = builderGo != null ? builderGo.GetComponent<StructureBuilder>() : null;
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{monDir}/{fbxName}.fbx");
                if (sb == null || fbx == null)
                {
                    Debug.LogWarning($"[Chapter3CanyonWorldBuilder] Skip {objName}: builder={(sb != null)} fbx={(fbx != null)}");
                    return;
                }

                var oldMon = builderGo.transform.Find(objName);
                if (oldMon != null) Object.DestroyImmediate(oldMon.gameObject);

                var monGo = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                monGo.name = objName;
                monGo.transform.SetParent(builderGo.transform, false);
                monGo.transform.position = worldPos;
                monGo.transform.rotation = Quaternion.identity;
                monGo.transform.localScale = Vector3.one;
                Chapter3CanyonAtmosphereBuilder.RemapMaterials(monGo, monPalette);
                foreach (var c in monGo.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                var solidRends = new List<Renderer>();
                var bannerRends = new List<Renderer>();
                foreach (var r in monGo.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.EndsWith("_Banners")) bannerRends.Add(r);
                    else solidRends.Add(r);
                }

                var colRoot = new GameObject("MonumentColliders").transform;
                colRoot.SetParent(monGo.transform, false);
                var cols = new List<Collider>();
                buildColliders(colRoot, cols);

                var mt = builderGo.GetComponent<NetBuildMagicTransform>();
                if (mt == null) mt = builderGo.AddComponent<NetBuildMagicTransform>();
                var aSrc = builderGo.GetComponent<AudioSource>();
                if (aSrc == null) aSrc = builderGo.AddComponent<AudioSource>();
                aSrc.spatialBlend = 0.25f;
                aSrc.playOnAwake = false;

                Vector3 centerLocal = builderGo.transform.InverseTransformPoint(worldPos + Vector3.up * (fxHeight * 0.25f));
                mt.Configure(monGo, cols, solidRends, bannerRends, magicTemplate, puffMat, chargeClip, revealClip, aSrc, centerLocal, fxRadius, fxHeight, milestoneTime);
                EditorUtility.SetDirty(mt);

                // Start hidden in scene; revealed dramatically via NetBuildMagicTransform when puzzle completes!
                monGo.SetActive(false);

                var so = new SerializedObject(sb);
                var prop = so.FindProperty("magicTransform");
                if (prop != null) prop.objectReferenceValue = mt;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sb);
            }

            BoxCollider AddBoxCol(Transform parent, string nm, Vector3 localPos, Vector3 size, Quaternion? rot = null)
            {
                var go = new GameObject(nm);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos;
                if (rot.HasValue) go.transform.localRotation = rot.Value;
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size;
                bc.isTrigger = false;
                return bc;
            }

            // 1. Fase 1: Grand Desert Ascent Ramp (Z=90.2..103.8, Y=6.00->10.20, smooth 19.29 deg slope!)
            SetupMonument(
                "Structure_Stairs_Phase1", "Ch3_Puzzle_CanyonRampStairs", "RealMonument_RampStairs_Phase1",
                new Vector3(54.0f, 6.0f, 97.0f), fxRadius: 7.5f, fxHeight: 11.5f, milestoneTime: 1.55f,
                (cRoot, cols) =>
                {
                    float run = 12.0f, rise = 4.20f;
                    float slopeLen = Mathf.Sqrt(run * run + rise * rise);
                    float pitchDeg = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg; // Unity +Z slope tilts around -X!
                    float thick = 1.0f;
                    Quaternion qSlope = Quaternion.Euler(pitchDeg, 0f, 0f);
                    // Top surface of slope box runs cleanly through (0, 0, -6.0) -> (0, 4.20, +6.0)!
                    Vector3 midSurface = new Vector3(0f, rise * 0.5f, 0f);
                    Vector3 normalDown = qSlope * Vector3.down;
                    cols.Add(AddBoxCol(cRoot, "Col_SouthApron", new Vector3(0f, -0.5f, -6.45f), new Vector3(8.8f, 1.0f, 1.1f)));
                    cols.Add(AddBoxCol(cRoot, "Col_RampSlope", midSurface + normalDown * (thick * 0.5f), new Vector3(7.4f, thick, slopeLen + 0.2f), qSlope));
                    cols.Add(AddBoxCol(cRoot, "Col_NorthApron", new Vector3(0f, rise - 0.5f, 6.45f), new Vector3(8.8f, 1.0f, 1.1f)));
                    // Side parapet rails keeping players safely on the ramp
                    foreach (float sx in new[] { -1f, 1f })
                        cols.Add(AddBoxCol(cRoot, sx < 0f ? "Col_Rail_L" : "Col_Rail_R", midSurface + new Vector3(sx * 4.12f, 0.45f, 0f), new Vector3(0.95f, 1.7f, slopeLen + 0.6f), qSlope));
                });

            // 2. Fase 2: Royal Oasis 3-Arch Stone Aqueduct Bridge (Z=511.2..542.8, flush Y=22.00m!)
            SetupMonument(
                "Structure_Bridge_Phase2", "Ch3_Puzzle_CanyonBridge", "RealMonument_AqueductBridge_Phase2",
                new Vector3(-58.0f, 22.0f, 527.0f), fxRadius: 15.0f, fxHeight: 16.0f, milestoneTime: 1.55f,
                (cRoot, cols) =>
                {
                    cols.Add(AddBoxCol(cRoot, "Col_BridgeDeck", new Vector3(0f, -0.75f, 0f), new Vector3(9.8f, 1.5f, 32.0f)));
                    foreach (float sx in new[] { -1f, 1f })
                        cols.Add(AddBoxCol(cRoot, sx < 0f ? "Col_Parapet_L" : "Col_Parapet_R", new Vector3(sx * 4.42f, 0.65f, 0f), new Vector3(1.05f, 1.35f, 31.6f)));
                });

            // 3. Fase 3: Desert Sun Citadel (center 66,42,996.71; wide OPEN 7.2m x 7.8m walk-through tunnel!)
            SetupMonument(
                "Structure_Castle_Phase3", "Ch3_Puzzle_CitadelCastle", "RealMonument_CitadelCastle_Phase3",
                new Vector3(66.0f, 42.0f, 996.71f), fxRadius: 12.0f, fxHeight: 22.5f, milestoneTime: 1.55f,
                (cRoot, cols) =>
                {
                    // Solid West & East outer bastion flanks (X <= -3.75 or X >= +3.75 -> 7.5m completely OPEN corridor!)
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        string tag = sx < 0f ? "W" : "E";
                        cols.Add(AddBoxCol(cRoot, $"Col_Wall_{tag}", new Vector3(sx * 7.2f, 4.2f, 0f), new Vector3(3.2f, 9.0f, 16.4f)));
                        foreach (float sz in new[] { -1f, 1f })
                            cols.Add(AddBoxCol(cRoot, $"Col_Pier_{tag}_{(sz < 0 ? "S" : "N")}", new Vector3(sx * 4.75f, 4.1f, sz * 7.2f), new Vector3(2.0f, 8.6f, 3.2f)));
                    }
                    // Upper tunnel ceiling & Keep volume strictly ABOVE Y=7.8m so Poly & Olly walk freely beneath!
                    cols.Add(AddBoxCol(cRoot, "Col_CeilingKeep", new Vector3(0f, 11.2f, 0f), new Vector3(11.6f, 6.8f, 13.0f)));
                });
        }

        private static Material EnsureMagicSparkleMaterial()
        {
            string texPath = "Assets/TearawayCanyonKit/Textures/Tex_Ch3_MagicSparkle.png";
            if (!System.IO.File.Exists(texPath))
            {
                int sz = 64;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float nx = (x + 0.5f) / sz * 2f - 1f;
                        float ny = (y + 0.5f) / sz * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float glow = Mathf.Pow(Mathf.Clamp01(1f - r), 2.4f);
                        float star = Mathf.Clamp01(Mathf.Exp(-Mathf.Abs(nx) * 7f - Mathf.Abs(ny) * 2.2f) + Mathf.Exp(-Mathf.Abs(ny) * 7f - Mathf.Abs(nx) * 2.2f));
                        float a = Mathf.Clamp01(glow * 0.85f + star * 0.65f);
                        tex.SetPixel(x, y, new Color(1f, 0.96f, 0.86f, a));
                    }
                }
                tex.Apply();
                System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp != null) { imp.alphaIsTransparency = true; imp.SaveAndReimport(); }
            }
            var sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            string matPath = $"{Chapter3CanyonAtmosphereBuilder.MatDir}/Mat_Ch3_MagicSparkle.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (sh == null) return mat;
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = sh;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f); // Additive glow!
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 0.94f, 0.72f, 0.95f));
            if (sparkTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", sparkTex);
                mat.mainTexture = sparkTex;
            }
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 15;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SaveActive()
        {
            var sc = SceneManager.GetActiveScene();
            if (sc.IsValid()) { EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); }
        }
    }
}
#endif
