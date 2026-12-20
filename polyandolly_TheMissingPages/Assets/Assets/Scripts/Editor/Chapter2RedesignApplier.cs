#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Chapter1.AdventureObstacles;
using Chapter2.CapsuleRide;
using Chapter2.Environment;
using Chapter2.Obstacles;
using Chapter3.CapsuleRide;
using PolyAndOlly.Audio;
using PolyAndOlly.Lobby;
using PolyAndOlly.Puzzle;
using PolyAndOlly.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Non-destructive in-place applier for Chapter 2 Redesign Pack:
    /// Preserves all existing scene positions, user tweaks, and adventure layouts while upgrading:
    ///   1. Ch2_GoaEs_Parts -> full-length enclosed stone arch cavern + cave crystals/torches/entry arches.
    ///   2. Platform_Floor + F1/F2/F3 station edges -> cobblestone pavers + rocky cliffs + perimeter pines/birches/fences.
    ///   3. Button_* & Adv3_DualBtn_L/R -> SinglePlate_1 prefab model (via Chapter2PlatePrefabTool).
    ///   4. Stage_Puzzle_01 & 02 -> 1 active + 2 distractor shapes/row, no consecutive repeats, reshuffle on crash,
    ///      plus 3-bay Gate2 timber gantry frames & top-hinged 90° backward-swinging wooden doors.
    /// </summary>
    public static class Chapter2RedesignApplier
    {
        private const string OrthoFbxDir = "Assets/TearawaySnowKit/Models/Orthogonal";
        private const string LivingPropDir = "Assets/TearawaySnowKit/Models/LivingProps";
        private const string Ch2ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";

        [MenuItem("Tools/Poly & Olly/Chapter 2/Apply Redesign Pack (Non-Destructive In-Place)", priority = 49)]
        public static void ApplyAllInPlaceMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != Ch2ScenePath)
            {
                scene = EditorSceneManager.OpenScene(Ch2ScenePath, OpenSceneMode.Single);
            }

            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            Physics.SyncTransforms();

            int goaCount = UpgradeGoaEsInPlace(palette);
            int floorCount = UpgradeStationFloorsAndPerimeterInPlace(palette);
            Chapter2PlatePrefabTool.BuildAndApplyPlatePrefabs();
            int gateCount = UpgradeCoasterLogicAndGate2InPlace(palette);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=#34D399>[Chapter2RedesignApplier]</color> Non-destructive upgrade complete: " +
                      $"GoaEsParts={goaCount}, StationFloors={floorCount}, GateRowsUpgraded={gateCount} + SinglePlate buttons standardized!");
        }

        public static int UpgradeGoaEsInPlace(Dictionary<string, Material> palette)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{OrthoFbxDir}/Ch2_GoaEs_Parts.fbx");
            if (fbx == null)
            {
                Debug.LogError($"[Chapter2RedesignApplier] Missing FBX: {OrthoFbxDir}/Ch2_GoaEs_Parts.fbx");
                return 0;
            }

            var existingGoa = GameObject.Find("Ch2_GoaEs_Parts");
            Transform parent = existingGoa != null ? existingGoa.transform.parent : null;
            if (parent == null)
            {
                var world = GameObject.Find("Ch2_OrthogonalSnow_World");
                if (world != null) parent = world.transform;
            }
            int siblingIdx = existingGoa != null ? existingGoa.transform.GetSiblingIndex() : -1;
            if (existingGoa != null) UnityEngine.Object.DestroyImmediate(existingGoa);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            go.name = "Ch2_GoaEs_Parts";
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
                if (siblingIdx >= 0) go.transform.SetSiblingIndex(siblingIdx);
            }
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            bool hasMultiChildYaw180 = go.transform.childCount > 0
                && Mathf.Abs(Mathf.DeltaAngle(go.transform.GetChild(0).localEulerAngles.y, 180f)) < 5f;
            if (hasMultiChildYaw180)
            {
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                var detached = new List<Transform>(go.transform.childCount);
                for (int i = 0; i < go.transform.childCount; i++) detached.Add(go.transform.GetChild(i));
                foreach (var ch in detached) ch.SetParent(null, worldPositionStays: true);
                go.transform.rotation = Quaternion.identity;
                foreach (var ch in detached) ch.SetParent(go.transform, worldPositionStays: true);
            }

            Chapter2SnowObstaclesTool.RemapMaterials(go, palette);
            int partCount = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mc = mf.gameObject.GetComponent<MeshCollider>();
                if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
                partCount++;
            }

            // Add stone mouth EntryArches & interior cave crystals/torches/spires/boulders along side piers (Z=296 ± 4.15m)
            var oldProps = GameObject.Find("Ch2_GoaEs_CavernProps");
            if (oldProps != null) UnityEngine.Object.DestroyImmediate(oldProps);
            var propsRoot = new GameObject("Ch2_GoaEs_CavernProps").transform;
            if (parent != null) propsRoot.SetParent(parent, false);

            // Entrance & Exit sculpted cavern mouths (at X=524 & X=420, open axis along X matches Blender arch opening)
            SpawnProp("Ch2_GoaEs_EntryArch", propsRoot, "GoaEs_MouthArch_East", new Vector3(524.5f, 4.0f, 296f), Quaternion.identity, palette, 1.02f);
            SpawnProp("Ch2_GoaEs_EntryArch", propsRoot, "GoaEs_MouthArch_West", new Vector3(419.5f, 3.0f, 296f), Quaternion.Euler(0f, 180f, 0f), palette, 1.02f);

            // Tuck crystals, boulders, spires & wall torches cleanly along both stone pier flanks inside the dark enclosed tunnel
            (string fbxName, float x, float zOff, float yaw, float sc, Color lightCol)[] caveDress =
            {
                ("Ch2_GoaEs_WallTorch",      516f, -4.45f,   0f, 1.15f, new Color(1.00f, 0.56f, 0.16f)),
                ("Ch2_GoaEs_CrystalCyan",    510f, +3.95f,  25f, 1.05f, new Color(0.22f, 0.90f, 1.00f)),
                ("Ch2_GoaEs_BoulderCluster", 502f, -3.95f,  75f, 0.92f, Color.clear),
                ("Ch2_GoaEs_WallTorch",      496f, +4.45f, 180f, 1.15f, new Color(1.00f, 0.56f, 0.16f)),
                ("Ch2_GoaEs_CrystalPurple",  488f, -3.95f, 140f, 1.10f, new Color(0.82f, 0.42f, 1.00f)),
                ("Ch2_GoaEs_SpireCluster",   478f, +3.95f,  40f, 0.85f, Color.clear),
                ("Ch2_GoaEs_WallTorch",      472f, -4.45f,   0f, 1.15f, new Color(1.00f, 0.56f, 0.16f)),
                ("Ch2_GoaEs_IceSpike",       464f, +3.95f, 210f, 0.90f, new Color(0.32f, 0.88f, 1.00f)),
                ("Ch2_GoaEs_WallTorch",      452f, +4.45f, 180f, 1.15f, new Color(1.00f, 0.56f, 0.16f)),
                ("Ch2_GoaEs_CrystalCyan",    444f, -3.95f,  60f, 1.10f, new Color(0.22f, 0.90f, 1.00f)),
                ("Ch2_GoaEs_CrystalPurple",  432f, +3.95f, 190f, 1.08f, new Color(0.82f, 0.42f, 1.00f)),
                ("Ch2_GoaEs_WallTorch",      426f, -4.45f,   0f, 1.15f, new Color(1.00f, 0.56f, 0.16f)),
            };

            for (int i = 0; i < caveDress.Length; i++)
            {
                var d = caveDress[i];
                float floorY = 3.0f + ((d.x - 420f) / 104f) * 1.0f;
                float yPos = d.fbxName == "Ch2_GoaEs_WallTorch" ? floorY + 2.35f : floorY + 0.02f;
                var propGo = SpawnProp(d.fbxName, propsRoot, $"GoaEs_Prop_{i + 1:D2}_{d.fbxName.Replace("Ch2_GoaEs_", "")}",
                    new Vector3(d.x, yPos, 296f + d.zOff), Quaternion.Euler(0f, d.yaw, 0f), palette, d.sc);
                if (propGo != null && d.lightCol != Color.clear)
                {
                    AddPointLight(propGo.transform, "CaveGlow", new Vector3(0f, 1.25f, 0f), d.lightCol,
                        d.fbxName == "Ch2_GoaEs_WallTorch" ? 3.8f : 2.6f, 18f);
                }
            }

            Physics.SyncTransforms();
            return partCount;
        }

        public static int UpgradeStationFloorsAndPerimeterInPlace(Dictionary<string, Material> palette)
        {
            var mesh24 = LoadFirstMesh($"{LivingPropDir}/Ch2_CobblePlatform_Floor_24x24.fbx");
            var mats24 = LoadFirstMaterials($"{LivingPropDir}/Ch2_CobblePlatform_Floor_24x24.fbx", palette);
            var mesh30x32 = LoadFirstMesh($"{LivingPropDir}/Ch2_CobblePlatform_Floor_30x32.fbx");
            var mats30x32 = LoadFirstMaterials($"{LivingPropDir}/Ch2_CobblePlatform_Floor_30x32.fbx", palette);
            var mesh30x22 = LoadFirstMesh($"{LivingPropDir}/Ch2_CobblePlatform_Floor_30x22.fbx");
            var mats30x22 = LoadFirstMaterials($"{LivingPropDir}/Ch2_CobblePlatform_Floor_30x22.fbx", palette);

            int updated = 0;
            foreach (var tf in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tf == null || tf.name != "Platform_Floor") continue;
                string parentName = tf.parent != null ? tf.parent.name : "";
                Mesh targetMesh = mesh24;
                Material[] targetMats = mats24;
                Vector3 colSize = new Vector3(24f, 0.28f, 24f);

                if (parentName.Contains("Fase3_Start"))
                {
                    targetMesh = mesh30x32 != null ? mesh30x32 : mesh24;
                    targetMats = mats30x32 ?? mats24;
                    colSize = new Vector3(30f, 0.28f, 32f);
                }
                else if (parentName.Contains("Final_Station"))
                {
                    targetMesh = mesh30x22 != null ? mesh30x22 : mesh24;
                    targetMats = mats30x22 ?? mats24;
                    colSize = new Vector3(30f, 0.28f, 22f);
                }

                if (targetMesh == null) continue;
                var mf = tf.GetComponent<MeshFilter>();
                var mr = tf.GetComponent<MeshRenderer>();
                var bc = tf.GetComponent<BoxCollider>();
                if (mf != null) mf.sharedMesh = targetMesh;
                if (mr != null && targetMats != null) mr.sharedMaterials = targetMats;
                tf.localPosition = Vector3.zero;
                tf.localRotation = Quaternion.identity;
                tf.localScale = Vector3.one;
                if (bc != null)
                {
                    bc.size = colSize;
                    bc.center = new Vector3(0f, -0.14f, 0f);
                }
                EditorUtility.SetDirty(tf.gameObject);
                updated++;
            }

            // Build rocky snow-capped cliff borders + pines + birches + fences around F1, F2, F3 stations (skipping coaster/path sides!)
            var oldPerim = GameObject.Find("Ch2_Station_PerimeterEdges");
            if (oldPerim != null) UnityEngine.Object.DestroyImmediate(oldPerim);
            var perimRoot = new GameObject("Ch2_Station_PerimeterEdges").transform;
            var dress = GameObject.Find("Ch2_LivingSnow_Props");
            if (dress != null) perimRoot.SetParent(dress.transform, false);

            // Safe exposed sides mapped carefully to 90° grid stations:
            // F1_Start (162,4,190): arrives -X, coaster +X -> North(+Z) & South(-Z)
            // F1_End   (590,4,190): coaster -X, exits +Z  -> East(+X)  & South(-Z)
            // F2_Start (376,2,502): arrives -Z, coaster -X -> North(+Z) & East(+X)
            // F2_End   (-52,12,502): coaster +X, exits +Z  -> West(-X)  & South(-Z)
            // F3_Start (96,24,942): arrives -X, coaster +Z -> East(+X)  & South(-Z)
            (string stName, Vector3 pos, float yawDeg, bool hasFence, int treeSeed)[] outcrops =
            {
                ("F1Start_N1", new Vector3(156f, 4f, 206.6f),   0f, true,  1),
                ("F1Start_N2", new Vector3(168f, 4f, 206.6f), 180f, true,  2),
                ("F1Start_S1", new Vector3(156f, 4f, 173.4f), 180f, true,  3),
                ("F1Start_S2", new Vector3(168f, 4f, 173.4f),   0f, false, 4),

                ("F1End_E1",   new Vector3(606.6f, 4f, 184f),  90f, true,  5),
                ("F1End_E2",   new Vector3(606.6f, 4f, 196f), -90f, true,  6),
                ("F1End_S1",   new Vector3(584f, 4f, 173.4f), 180f, true,  7),
                ("F1End_S2",   new Vector3(596f, 4f, 173.4f),   0f, false, 8),

                ("F2Start_N1", new Vector3(370f, 2f, 518.6f),   0f, true,  9),
                ("F2Start_N2", new Vector3(382f, 2f, 518.6f), 180f, true, 10),
                ("F2Start_E1", new Vector3(392.6f, 2f, 496f),  90f, true, 11),
                ("F2Start_E2", new Vector3(392.6f, 2f, 508f), -90f, false,12),

                ("F2End_W1",   new Vector3(-68.6f, 12f, 496f), -90f, true, 13),
                ("F2End_W2",   new Vector3(-68.6f, 12f, 508f),  90f, true, 14),
                ("F2End_S1",   new Vector3(-58f, 12f, 485.4f), 180f, true, 15),
                ("F2End_S2",   new Vector3(-46f, 12f, 485.4f),   0f, false,16),

                ("F3Start_E1", new Vector3(114.6f, 24f, 935f),  90f, true, 17),
                ("F3Start_E2", new Vector3(114.6f, 24f, 949f), -90f, true, 18),
                ("F3Start_S1", new Vector3( 89f, 24f, 922.4f), 180f, true, 19),
                ("F3Start_S2", new Vector3(103f, 24f, 922.4f),   0f, true, 20),
            };

            foreach (var oc in outcrops)
            {
                Quaternion rot = Quaternion.Euler(0f, oc.yawDeg, 0f);
                var cliff = SpawnProp("Ch2_Station_CliffOutcrop_12m", perimRoot, $"CliffEdge_{oc.stName}", oc.pos, rot, palette, 1.0f);
                if (cliff != null)
                {
                    foreach (var mf in cliff.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }

                // Mount SnowPine or Birch cleanly atop the rocky cliff outcrop
                Vector3 right = rot * Vector3.right;
                Vector3 treePos = oc.pos + right * (oc.treeSeed % 2 == 0 ? 2.4f : -2.2f) + Vector3.up * 0.45f;
                string treeAsset = (oc.treeSeed % 3 == 0) ? "Ch2_BirchSnow_Cluster" : "Ch2_SnowPine_Tree";
                SpawnProp(treeAsset, perimRoot, $"EdgeTree_{oc.stName}", treePos, Quaternion.Euler(0f, oc.treeSeed * 43f, 0f), palette, 1.05f);

                if (oc.hasFence)
                {
                    Vector3 fPos = oc.pos + rot * new Vector3(0f, 0.35f, -2.0f);
                    SpawnProp("Ch2_WinterFence_Railing", perimRoot, $"EdgeFence_{oc.stName}", fPos, rot, palette, 0.92f);
                }
            }

            Physics.SyncTransforms();
            return updated;
        }

        public static int UpgradeCoasterLogicAndGate2InPlace(Dictionary<string, Material> palette)
        {
            var frameFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{LivingPropDir}/Ch2_Coaster_GateRow_Frame.fbx");
            var doorFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{LivingPropDir}/Ch2_Coaster_GateDoor_Panel.fbx");

            int upgradedRows = 0;
            (string stageName, BangunRuangType[] allowed, BangunRuangType[] distractors)[] configs =
            {
                ("Stage_Puzzle_01_CapsuleCoaster",
                    new[] { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung },
                    new[] { BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas, BangunRuangType.Prisma }),
                ("Stage_Puzzle_02_CapsuleCoaster",
                    new[] { BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas },
                    new[] { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung, BangunRuangType.Prisma }),
            };

            foreach (var cfg in configs)
            {
                var stageGo = GameObject.Find(cfg.stageName);
                if (stageGo == null) continue;
                var coop = stageGo.GetComponent<CapsuleRideCoopManager>();
                if (coop == null) continue;

                // Upgrade Gate_Row1..6 Frame + Top-Hinged Slatted Wooden Door visuals
                for (int r = 0; r < coop.GateRows.Count; r++)
                {
                    var row = coop.GateRows[r];
                    if (row == null) continue;

                    var centerGate = row.lane1Gate;
                    if (centerGate != null && frameFbx != null)
                    {
                        var oldFrame = centerGate.transform.Find("GateRow_Frame");
                        if (oldFrame != null) UnityEngine.Object.DestroyImmediate(oldFrame.gameObject);

                        var frameGo = UnityEngine.Object.Instantiate(frameFbx, centerGate.transform);
                        frameGo.name = "GateRow_Frame";
                        frameGo.transform.localPosition = Vector3.zero;
                        frameGo.transform.localRotation = Quaternion.identity;
                        frameGo.transform.localScale = Vector3.one;
                        Chapter2SnowObstaclesTool.RemapMaterials(frameGo, palette);
                        foreach (var col in frameGo.GetComponentsInChildren<Collider>(true))
                            UnityEngine.Object.DestroyImmediate(col);

                        // Warm glowing point lights inside both hanging lanterns on the center divider posts
                        foreach (float lx in new[] { -1.26f, 1.26f })
                            AddPointLight(frameGo.transform, lx < 0 ? "LanternLight_L" : "LanternLight_R",
                                new Vector3(lx, 2.32f, -0.44f), new Color(1.0f, 0.72f, 0.24f), 2.2f, 10f);
                    }

                    foreach (var gate in row.GetAllGates())
                    {
                        if (gate == null) continue;
                        UpgradeSingleGateDoor(gate, doorFbx, palette);
                    }
                    upgradedRows++;
                }

                // Configure logic: 1 active + 2 distractor shapes/row, NO consecutive repeats, runtime catalog + reshuffle on crash
                var so = new SerializedObject(coop);
                so.FindProperty("useRandomizedGateRows").boolValue = true;
                so.FindProperty("restrictAllLanesToAllowedShapes").boolValue = false;

                void SetEnumList(string propName, BangunRuangType[] items)
                {
                    var p = so.FindProperty(propName);
                    if (p == null) return;
                    p.ClearArray();
                    for (int i = 0; i < items.Length; i++)
                    {
                        p.InsertArrayElementAtIndex(i);
                        p.GetArrayElementAtIndex(i).enumValueIndex = (int)items[i];
                    }
                }
                SetEnumList("allowedButtonShapes", cfg.allowed);
                SetEnumList("distractorShapes", cfg.distractors);

                var catProp = so.FindProperty("shapeVisualCatalog");
                if (catProp != null)
                {
                    catProp.ClearArray();
                    int idxCat = 0;
                    foreach (BangunRuangType bt in new[]
                    {
                        BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung,
                        BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas, BangunRuangType.Prisma
                    })
                    {
                        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(BangunRuangMetadata.GetFbxAssetPath(bt));
                        if (pf == null) continue;
                        catProp.InsertArrayElementAtIndex(idxCat);
                        var el = catProp.GetArrayElementAtIndex(idxCat);
                        el.FindPropertyRelative("shapeType").enumValueIndex = (int)bt;
                        el.FindPropertyRelative("prefab").objectReferenceValue = pf;
                        idxCat++;
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                coop.RandomizeAllGateRows();
                EditorUtility.SetDirty(coop);
            }

            return upgradedRows;
        }

        private static void UpgradeSingleGateDoor(RotatingBarrierGate gate, GameObject doorFbx, Dictionary<string, Material> palette)
        {
            Transform arm = gate.transform.Find("Gate_Arm") ?? gate.transform.Find("Arm_Pivot");
            if (arm == null)
            {
                arm = new GameObject("Gate_Arm").transform;
                arm.SetParent(gate.transform, false);
            }
            arm.localPosition = new Vector3(0f, 3.22f, 0f);
            arm.localRotation = Quaternion.identity;
            arm.localScale = Vector3.one;

            foreach (string legacyName in new[] { "Gate_Panel", "Barrier_Arm_Visual", "Gate_Door_Visual", "GateSign_TMP" })
            {
                var old = arm.Find(legacyName);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            Transform doorPanelTf = null;
            if (doorFbx != null)
            {
                var doorGo = UnityEngine.Object.Instantiate(doorFbx, arm);
                doorGo.name = "Gate_Door_Visual";
                doorGo.transform.localPosition = Vector3.zero;
                doorGo.transform.localRotation = Quaternion.identity;
                doorGo.transform.localScale = Vector3.one;
                Chapter2SnowObstaclesTool.RemapMaterials(doorGo, palette);
                foreach (var col in doorGo.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
                doorPanelTf = doorGo.transform;
            }

            var solidCol = arm.Find("Gate_Solid_Collider");
            if (solidCol != null)
            {
                solidCol.localPosition = new Vector3(0f, -1.55f, 0f);
                var bc = solidCol.GetComponent<BoxCollider>();
                if (bc != null) bc.size = new Vector3(2.20f, 2.75f, 0.35f);
            }
            var hazCol = arm.Find("Gate_Hazard_Trigger");
            if (hazCol != null)
            {
                hazCol.localPosition = new Vector3(0f, -1.55f, 0f);
                var bc = hazCol.GetComponent<BoxCollider>();
                if (bc != null) bc.size = new Vector3(2.20f, 2.75f, 0.45f);
            }

            var soG = new SerializedObject(gate);
            soG.FindProperty("barrierArm").objectReferenceValue = arm;
            if (doorPanelTf != null) soG.FindProperty("gatePanel").objectReferenceValue = doorPanelTf;
            soG.FindProperty("barrierRenderer").objectReferenceValue = null;
            soG.FindProperty("useTopHingeDoor").boolValue = true;
            soG.FindProperty("openAngle").floatValue = 90f;
            soG.FindProperty("rotateSpeed").floatValue = 8.5f;
            soG.ApplyModifiedPropertiesWithoutUndo();

            gate.ConfigureDoorHinge(topHinge: true, swingAngle: 90f, speed: 8.5f);
            EditorUtility.SetDirty(gate);
        }

        private static GameObject SpawnProp(string fbxName, Transform parent, string instName, Vector3 pos, Quaternion rot, Dictionary<string, Material> palette, float scale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{LivingPropDir}/{fbxName}.fbx");
            if (asset == null)
            {
                Debug.LogWarning($"[Chapter2RedesignApplier] Missing FBX: {LivingPropDir}/{fbxName}.fbx");
                return null;
            }
            var go = UnityEngine.Object.Instantiate(asset, parent);
            go.name = instName;
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            Chapter2SnowObstaclesTool.RemapMaterials(go, palette);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
            }
            return go;
        }

        private static void AddPointLight(Transform parent, string name, Vector3 localPos, Color col, float intensity, float range)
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
        }

        private static Mesh LoadFirstMesh(string assetPath)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (go == null) return null;
            var mf = go.GetComponentInChildren<MeshFilter>(true);
            return mf != null ? mf.sharedMesh : null;
        }

        private static Material[] LoadFirstMaterials(string assetPath, Dictionary<string, Material> palette)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (go == null) return null;
            var mr = go.GetComponentInChildren<MeshRenderer>(true);
            if (mr == null) return null;
            var mats = mr.sharedMaterials;
            var mapped = new Material[mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                Material src = mats[i];
                if (src != null)
                {
                    string key = src.name;
                    int idx = key.IndexOf(' ');
                    if (idx > 0) key = key.Substring(0, idx);
                    if (palette != null && palette.TryGetValue(key, out var solid)) src = solid;
                }
                mapped[i] = src;
            }
            return mapped;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2/Apply 8-Point Polish Fixes (Non-Destructive)", priority = 50)]
        public static string Apply8PointPolishMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != Ch2ScenePath)
            {
                scene = EditorSceneManager.OpenScene(Ch2ScenePath, OpenSceneMode.Single);
            }

            Physics.SyncTransforms();

            // 1. Delete all WindFloorIndicator objects
            int deletedWindIndicators = 0;
            var toDestroy = new List<GameObject>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr != null && tr.gameObject.scene == scene && tr.name.IndexOf("WindFloorIndicator", StringComparison.OrdinalIgnoreCase) >= 0)
                    toDestroy.Add(tr.gameObject);
            }
            foreach (var go in toDestroy)
            {
                if (go != null) { UnityEngine.Object.DestroyImmediate(go); deletedWindIndicators++; }
            }

            // 2. Fix Adv3_BlizzardWind_1..4 sideways push across each corridor while preserving user positions
            Material windSpellMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Mat_VFX_WindSpell.mat");
            int fixedWinds = 0;
            (string name, Vector3 desiredWorldDir, float corridorCenterCoord, bool lockZCoord)[] windConfigs =
            {
                // Wind_1 at X=173.25 (East edge of N-S corridor X=168) -> push -X across road
                ("Adv3_BlizzardWind_1", Vector3.left, 168f, false),
                // Wind_2 at Z=812.80 (North edge of E-W corridor Z=808) -> push -Z across road
                ("Adv3_BlizzardWind_2", Vector3.back, 808f, true),
                // Wind_3 at Z=947.60 (North edge of E-W corridor Z=942) -> push -Z across road
                ("Adv3_BlizzardWind_3", Vector3.back, 942f, true),
                // Wind_4 at Z=936.60 (South edge of E-W corridor Z=942) -> push +Z across road
                ("Adv3_BlizzardWind_4", Vector3.forward, 942f, true),
            };
            foreach (var cfg in windConfigs)
            {
                var windGo = GameObject.Find(cfg.name);
                if (windGo == null) continue;

                Vector3 localDir = windGo.transform.InverseTransformDirection(cfg.desiredWorldDir);
                localDir.y = 0f;
                if (localDir.sqrMagnitude < 0.001f) localDir = Vector3.right;
                localDir.Normalize();

                var emA = windGo.transform.Find("Ch2_SnowWindEmitter_A");
                var emB = windGo.transform.Find("Ch2_SnowWindEmitter_B");
                Vector3 anchorWorld = windGo.transform.position;
                if (emA != null && emB != null)
                {
                    anchorWorld = (emA.position + emB.position) * 0.5f;
                }
                Vector3 boxWorldCenter = cfg.lockZCoord
                    ? new Vector3(anchorWorld.x, windGo.transform.position.y + 1.5f, cfg.corridorCenterCoord)
                    : new Vector3(cfg.corridorCenterCoord, windGo.transform.position.y + 1.5f, anchorWorld.z);

                var box = windGo.GetComponent<BoxCollider>();
                if (box != null)
                {
                    box.center = windGo.transform.InverseTransformPoint(boxWorldCenter);
                    box.size = Mathf.Abs(localDir.x) >= Mathf.Abs(localDir.z)
                        ? new Vector3(13.0f, 4.0f, 16.0f)
                        : new Vector3(16.0f, 4.0f, 13.0f);
                    EditorUtility.SetDirty(box);
                }

                Quaternion worldEmitterRot = Quaternion.LookRotation(cfg.desiredWorldDir, Vector3.up) * Quaternion.Euler(0f, 180f, 0f);
                if (emA != null) { emA.rotation = worldEmitterRot; EditorUtility.SetDirty(emA); }
                if (emB != null) { emB.rotation = worldEmitterRot; EditorUtility.SetDirty(emB); }

                var wz = windGo.GetComponent<PeriodicWindZoneObstacle>();
                if (wz != null)
                {
                    wz.LocalWindDirection = localDir;
                    if (windSpellMat != null)
                    {
                        wz.UseWindSpellSheet = true;
                        wz.CustomWindSpellMaterial = windSpellMat;
                    }
                    wz.RefreshStylizedWindVisuals(windSpellMat);
                    EditorUtility.SetDirty(wz);
                    foreach (var ps in wz.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        EditorUtility.SetDirty(ps);
                        EditorUtility.SetDirty(ps.transform);
                    }
                }
                EditorUtility.SetDirty(windGo);
                fixedWinds++;
            }

            // 3. Add BlizzardWind VFX to Ch2_BlizzardWindTurbin_Blades (Adv3_DualWindBeacon)
            bool fixedTurbinVfx = false;
            var beacon = GameObject.Find("Adv3_DualWindBeacon");
            if (beacon != null)
            {
                var gen = beacon.GetComponent<DualSlamWindGenerator>();
                if (gen != null)
                {
                    Transform wpTf = beacon.transform.Find("WindParticles");
                    if (wpTf == null)
                    {
                        var wpGo = new GameObject("WindParticles");
                        wpGo.transform.SetParent(beacon.transform, false);
                        wpGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                        wpTf = wpGo.transform;
                    }
                    var ps = wpTf.GetComponent<ParticleSystem>();
                    if (ps == null) ps = wpTf.gameObject.AddComponent<ParticleSystem>();

                    var gso = new SerializedObject(gen);
                    gso.FindProperty("updraftParticles").objectReferenceValue = ps;
                    gso.FindProperty("useWindSpellSheet").boolValue = true;
                    if (windSpellMat != null)
                        gso.FindProperty("customWindSpellMaterial").objectReferenceValue = windSpellMat;
                    gso.ApplyModifiedPropertiesWithoutUndo();

                    gen.RefreshStylizedUpdraftVisuals(windSpellMat);
                    EditorUtility.SetDirty(gen);
                    if (ps != null) EditorUtility.SetDirty(ps);
                    EditorUtility.SetDirty(ps.transform);
                    fixedTurbinVfx = true;
                }
            }

            // 4. Replace vertical barrier BridgePivot gates with PF_Ch2_CastleBarrierGate
            int upgradedCastleGates = 0;
            var castleGatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Chapter2/PF_Ch2_CastleBarrierGate.prefab");
            if (castleGatePrefab != null)
            {
                foreach (var gateInfo in new[] { ("Adv3_Conduit_WestOpensEast", 26.0f), ("Adv4_WestUnlocksEastGate", 8.40f) })
                {
                    var puzGo = GameObject.Find(gateInfo.Item1);
                    if (puzGo == null) continue;
                    var bp = puzGo.transform.Find("BridgePivot");
                    var puz = puzGo.GetComponent<SimpleSymbolPlatePuzzle>();
                    if (bp == null || puz == null) continue;

                    var killChildren = new List<GameObject>();
                    for (int c = 0; c < bp.childCount; c++) killChildren.Add(bp.GetChild(c).gameObject);
                    foreach (var ch in killChildren) UnityEngine.Object.DestroyImmediate(ch);
                    Physics.SyncTransforms();

                    Vector3 oldPos = bp.position;
                    float floorY = Chapter2LaneSymmetry.SnapFloorY(oldPos.x, oldPos.z, gateInfo.Item2);
                    bp.position = new Vector3(oldPos.x, floorY, oldPos.z);
                    bp.localRotation = Quaternion.identity;
                    bp.localScale = Vector3.one;

                    var gateInst = (GameObject)PrefabUtility.InstantiatePrefab(castleGatePrefab, bp);
                    gateInst.name = "Ch2_CastleBarrierGate";
                    gateInst.transform.localPosition = Vector3.zero;
                    gateInst.transform.localRotation = Quaternion.identity;
                    gateInst.transform.localScale = new Vector3(0.92f, 0.92f, 1.0f);

                    var shutter = gateInst.transform.Find("Ch2_CastleBarrierGate_Root/Gate_ShutterDoor");
                    if (shutter == null) shutter = gateInst.transform.Find("Gate_ShutterDoor");
                    if (shutter != null)
                    {
                        var pso = new SerializedObject(puz);
                        pso.FindProperty("targetBridge").objectReferenceValue = shutter;
                        pso.FindProperty("solvedLocalPosition").vector3Value = shutter.localPosition;
                        pso.FindProperty("solvedLocalEuler").vector3Value = Vector3.zero;
                        pso.FindProperty("useSolvedScale").boolValue = true;
                        pso.FindProperty("solvedLocalScale").vector3Value = new Vector3(1f, 1f, 0.04f);
                        pso.FindProperty("enableTargetColliderOnSolve").boolValue = false;
                        pso.FindProperty("disableTargetColliderOnSolve").boolValue = true;
                        pso.FindProperty("playHeavyDoorDropAudio").boolValue = true;
                        pso.ApplyModifiedPropertiesWithoutUndo();
                    }
                    EditorUtility.SetDirty(bp);
                    EditorUtility.SetDirty(puz);
                    upgradedCastleGates++;
                }
            }

            // 5. Fix Adv2_CryoBridgeGate_Deck & Adv4_WestGap_Dock_Deck to cliff-hinged DrawbridgeVisual rotation
            int fixedCryoBridges = 0;
            fixedCryoBridges += ConvertCryoDeckToHingedPivot(
                "Adv2_CryoBridgeGate", "Adv2_CryoBridgeGate_Deck", "Adv2_CryoBridgeGate_CryoCoreOrb",
                new Vector3(68.85f, 2.50f, 730.0f), new Vector3(84f, 90f, 0f), new Vector3(0f, 90f, 0f),
                new Vector3(0f, -0.25f, 9.60f)) ? 1 : 0;
            fixedCryoBridges += ConvertCryoDeckToHingedPivot(
                "Adv4_WestGap_Dock", "Adv4_WestGap_Dock_Deck", "Adv4_WestGap_Dock_CryoCoreOrb",
                new Vector3(85.0f, 10.0f, 1612.0f), new Vector3(86f, 0f, 0f), Vector3.zero,
                new Vector3(0f, -0.23f, 9.25f)) ? 1 : 0;

            // 6. Stop yaw spin on all Gate geometric shapes
            int fixedWaveFloats = 0;
            foreach (var wf in UnityEngine.Object.FindObjectsByType<BangunRuangWaveFloat>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (wf == null || wf.gameObject.scene != scene) continue;
                var wso = new SerializedObject(wf);
                wso.FindProperty("enableYawRotation").boolValue = false;
                wso.FindProperty("rotationSpeedYaw").floatValue = 0f;
                wso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(wf);
                fixedWaveFloats++;
            }

            // 7. Rotate all Chapter 2 coins X = -90 deg
            int fixedCoins = 0;
            var coinsRoot = GameObject.Find("Ch2_Wayfinding_Coins");
            if (coinsRoot != null)
            {
                foreach (var coin in coinsRoot.GetComponentsInChildren<SimpleCollectibleBreadcrumb>(true))
                {
                    if (coin == null) continue;
                    coin.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    EditorUtility.SetDirty(coin.transform);
                    fixedCoins++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            string msg = $"[Chapter2PolishFixer] WindIndDeleted={deletedWindIndicators}, WindsFixed={fixedWinds}, TurbinVFX={fixedTurbinVfx}, CastleGates={upgradedCastleGates}, CryoHinged={fixedCryoBridges}, WaveFloatStop={fixedWaveFloats}, CoinsRotated={fixedCoins}";
            Debug.Log($"<color=#38BDF8>{msg}</color>");
            return msg;
        }

        private static bool ConvertCryoDeckToHingedPivot(
            string rootName, string deckName, string orbName,
            Vector3 hingeWorldPos, Vector3 closedEuler, Vector3 openEuler, Vector3 deckLocalOffset)
        {
            var rootGo = GameObject.Find(rootName);
            if (rootGo == null) return false;

            Transform deckTf = rootGo.transform.Find(deckName);
            Transform oldPivot = rootGo.transform.Find($"{rootName}_Pivot");
            if (deckTf == null && oldPivot != null) deckTf = oldPivot.Find(deckName);
            if (deckTf == null) return false;

            foreach (var oldAnim in deckTf.GetComponents<AnimatedBridgeOrLadder>())
                UnityEngine.Object.DestroyImmediate(oldAnim);

            Transform pivotTf = oldPivot;
            if (pivotTf == null)
            {
                pivotTf = new GameObject($"{rootName}_Pivot").transform;
                pivotTf.SetParent(rootGo.transform, false);
            }
            pivotTf.position = hingeWorldPos;
            pivotTf.localRotation = Quaternion.Euler(closedEuler);
            pivotTf.localScale = Vector3.one;

            deckTf.SetParent(pivotTf, false);
            deckTf.localPosition = deckLocalOffset;
            deckTf.localRotation = Quaternion.identity;
            deckTf.localScale = Vector3.one;

            var anim = pivotTf.GetComponent<AnimatedBridgeOrLadder>();
            if (anim == null) anim = pivotTf.gameObject.AddComponent<AnimatedBridgeOrLadder>();
            anim.Configure(pivotTf, pivotTf.localPosition, openEuler, delayCollider: false);
            EditorUtility.SetDirty(pivotTf);

            Transform orbTf = rootGo.transform.Find(orbName);
            if (orbTf != null)
            {
                var anchor = orbTf.GetComponent<TelekinesisAnchorItem>();
                if (anchor != null)
                {
                    int pCount = anchor.OnSnappedEvent.GetPersistentEventCount();
                    for (int i = pCount - 1; i >= 0; i--)
                        UnityEventTools.RemovePersistentListener(anchor.OnSnappedEvent, i);
                    UnityEventTools.AddVoidPersistentListener(anchor.OnSnappedEvent, anim.Activate);
                    EditorUtility.SetDirty(anchor);
                }
            }
            return true;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2/Apply Round 2 Polish (Raft + Colliders + Victory Gate)", priority = 51)]
        public static string ApplyRound2FixesMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != Ch2ScenePath)
            {
                scene = EditorSceneManager.OpenScene(Ch2ScenePath, OpenSceneMode.Single);
            }

            Physics.SyncTransforms();

            // 1. Update CoopMovingRaft (Adv2_CoopRiverRaft) -> 1-player departure with 5s editable delay
            int raftsUpdated = 0;
            foreach (var raft in UnityEngine.Object.FindObjectsByType<CoopMovingRaft>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (raft == null || raft.gameObject.scene != scene) continue;
                var rso = new SerializedObject(raft);
                rso.FindProperty("allowSinglePlayerDeparture").boolValue = true;
                rso.FindProperty("singlePlayerDepartDelaySeconds").floatValue = 5.0f;
                rso.FindProperty("departImmediatelyWhenBothBoard").boolValue = true;
                rso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(raft);
                raftsUpdated++;
            }

            // 2. Add fast solid Colliders to gameplay props currently lacking colliders
            int addedColliders = 0;
            foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mr == null || mr.gameObject.scene != scene || !mr.gameObject.activeInHierarchy) continue;
                if (mr.GetComponent<Collider>() != null || mr.GetComponentInParent<Collider>() != null) continue;
                if (mr.GetComponentInParent<Rigidbody>() != null) continue;

                string n = mr.name;
                if (n.StartsWith("Ch2_Mtn_") || n.StartsWith("Ch2_Interior_Mesa") ||
                    n.StartsWith("Ch2_SnowGorge") || n.StartsWith("ChasmMist") ||
                    n.StartsWith("Kit_ScrollCloud") || n.StartsWith("ScrollCloud") ||
                    n.StartsWith("TMP") || n.StartsWith("Text") || n.StartsWith("Plate") ||
                    n.StartsWith("Icon") || n.StartsWith("Board") || n.StartsWith("Post") ||
                    n.StartsWith("SnowCap") || n.StartsWith("Seg_") ||
                    n.StartsWith("Portal_Vortex") || n.StartsWith("Door_Arch_") ||
                    n.StartsWith("Ch2_Door_") || n.StartsWith("Ch2_SnowDrift") ||
                    n.StartsWith("Ch2_SnowCap") || n.StartsWith("Ch2_SnowLedge") ||
                    n.StartsWith("Ch2_Icicle") || n.Contains("IceSlideTrack") ||
                    n.Contains("SnowBunting") || n == "Ch2_BlizzardWindTurbin_Blades")
                {
                    continue;
                }
                Transform envMtn = mr.transform;
                bool underEnvMtn = false;
                while (envMtn != null)
                {
                    if (envMtn.name == "Ch2_Environment_Mountains") { underEnvMtn = true; break; }
                    envMtn = envMtn.parent;
                }
                if (underEnvMtn) continue;
                if (n.StartsWith("Ch2_Coaster_"))
                {
                    continue;
                }

                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                bool isHollowStructure = n.Contains("Arch") || n == "Ch2_BlizzardWindTurbin_Well"
                    || n.StartsWith("Ch2_Stone_");
                if (isHollowStructure)
                {
                    var mc = mr.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                }
                else if (n.Contains("Pine") || n.Contains("Birch") || n.Contains("Tree") || n.Contains("Lantern") || n.Contains("Banner"))
                {
                    Bounds b = mf.sharedMesh.bounds;
                    var cap = mr.gameObject.AddComponent<CapsuleCollider>();
                    cap.center = b.center;
                    cap.height = Mathf.Max(0.8f, b.size.y);
                    cap.radius = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.55f, 0.35f, 1.35f);
                }
                else
                {
                    Bounds b = mf.sharedMesh.bounds;
                    var bc = mr.gameObject.AddComponent<BoxCollider>();
                    bc.center = b.center;
                    bc.size = new Vector3(
                        Mathf.Max(0.3f, b.size.x * 0.88f),
                        Mathf.Max(0.3f, b.size.y * 0.92f),
                        Mathf.Max(0.3f, b.size.z * 0.88f));
                }
                EditorUtility.SetDirty(mr.gameObject);
                addedColliders++;
            }

            // 3. Upgrade Adv4_VictoryPlates_Gate -> PF_Ch2_CastleBarrierGate + simultaneous SlamButtons
            bool updatedVictoryGate = false;
            var vp = GameObject.Find("Adv4_VictoryPlates_Gate");
            var castlePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Chapter2/PF_Ch2_CastleBarrierGate.prefab");
            var dualPfL = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Chapter2/Plates/PF_Ch2_Plate_DualBtn_L.prefab");
            var dualPfR = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Chapter2/Plates/PF_Ch2_Plate_DualBtn_R.prefab");
            if (vp != null && castlePf != null && dualPfL != null && dualPfR != null)
            {
                Vector3 btn1Pos = new Vector3(92.5f, 4.06f, 1724f);
                Vector3 btn2Pos = new Vector3(99.5f, 4.06f, 1724f);
                Vector3 gatePos = new Vector3(96.0f, 4.00f, 1736f);

                var oldP1 = vp.transform.Find("Plate_●");
                if (oldP1 != null) btn1Pos = oldP1.position;
                var oldP2 = vp.transform.Find("Plate_■");
                if (oldP2 != null) btn2Pos = oldP2.position;
                var oldPivot = vp.transform.Find("DrawbridgePivot");
                if (oldPivot != null) gatePos = new Vector3(oldPivot.position.x, gatePos.y, oldPivot.position.z);

                var oldPuz = vp.GetComponent<SimpleSymbolPlatePuzzle>();
                if (oldPuz != null) UnityEngine.Object.DestroyImmediate(oldPuz);
                foreach (var oldDual in vp.GetComponents<DualSlamCastleGate>())
                    UnityEngine.Object.DestroyImmediate(oldDual);

                foreach (string killName in new[] { "Plate_●", "Plate_■", "DrawbridgePivot", "DrawbridgeTower_L", "DrawbridgeTower_R", "Ch2_CastleBarrierGate", "Adv4_VictoryBtn_L", "Adv4_VictoryBtn_R" })
                {
                    var k = vp.transform.Find(killName);
                    if (k != null) UnityEngine.Object.DestroyImmediate(k.gameObject);
                }
                Physics.SyncTransforms();

                gatePos.y = Chapter2GridSymmetry.SnapFloorY(gatePos.x, gatePos.z, 4.0f);
                var gateGo = (GameObject)PrefabUtility.InstantiatePrefab(castlePf, vp.transform);
                gateGo.name = "Ch2_CastleBarrierGate";
                gateGo.transform.position = gatePos;
                gateGo.transform.rotation = Quaternion.identity;
                gateGo.transform.localScale = new Vector3(1.18f, 1.12f, 1.0f);

                var shutter = gateGo.transform.Find("Ch2_CastleBarrierGate_Root/Gate_ShutterDoor");
                if (shutter == null) shutter = gateGo.transform.Find("Gate_ShutterDoor");

                SlamButton ConfigureVictoryBtn(GameObject pf, string bName, Vector3 pos)
                {
                    var bGo = (GameObject)PrefabUtility.InstantiatePrefab(pf, vp.transform);
                    bGo.name = bName;
                    bGo.transform.position = pos;
                    bGo.transform.rotation = Quaternion.identity;
                    var s = bGo.GetComponent<SlamButton>();
                    if (s != null)
                    {
                        s.AllowStepActivation = false;
                        s.ConfigureBehavior(false, true, 1.15f);
                        EditorUtility.SetDirty(s);
                    }
                    return s;
                }

                var btnL = ConfigureVictoryBtn(dualPfL, "Adv4_VictoryBtn_L", btn1Pos);
                var btnR = ConfigureVictoryBtn(dualPfR, "Adv4_VictoryBtn_R", btn2Pos);

                TextMeshPro statusTmp = null;
                var signTf = vp.transform.Find("PuzzleSign");
                if (signTf != null)
                {
                    statusTmp = signTf.GetComponentInChildren<TextMeshPro>(true);
                    if (statusTmp != null)
                    {
                        statusTmp.text = "GERBANG KASTIL AKHIR\n<size=68%>Ground Slam KIRI & KANAN bersamaan untuk membuka portal!</size>";
                        EditorUtility.SetDirty(statusTmp);
                    }
                }

                var dualCtrl = vp.AddComponent<DualSlamCastleGate>();
                dualCtrl.Configure(btnL, btnR, shutter, statusTmp, 1.15f);
                EditorUtility.SetDirty(dualCtrl);
                EditorUtility.SetDirty(vp);
                updatedVictoryGate = true;
            }

            EditorSceneManager.MarkSceneDirty(scene);

            string summary = $"[Chapter2Round2] RaftsUpdated={raftsUpdated}, AddedPropColliders={addedColliders}, VictoryGateUpgraded={updatedVictoryGate}";
            Debug.Log($"<color=#38BDF8>{summary}</color>");
            return summary;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2/Apply Round 3 Fixes (Audio, CryoCore, Pendulum, IceZ2)", priority = 52)]
        public static string ApplyRound3FixesMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != Ch2ScenePath)
            {
                scene = EditorSceneManager.OpenScene(Ch2ScenePath, OpenSceneMode.Single);
            }

            // 1. Reduce noisy snowfall/blizzard ambient hiss ("shhhhhh")
            var coord = GameObject.Find("Ch2_LivingSnowCoordinator");
            if (coord != null)
            {
                var snowCtrl = coord.GetComponent<Ch2LivingSnowController>();
                if (snowCtrl != null)
                {
                    var cso = new SerializedObject(snowCtrl);
                    cso.FindProperty("minGustVol").floatValue = 0.005f;
                    cso.FindProperty("maxGustVol").floatValue = 0.038f;
                    cso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(snowCtrl);
                }
            }
            var gustGo = GameObject.Find("WindGustSwell_Audio");
            if (gustGo != null)
            {
                var gSrc = gustGo.GetComponent<AudioSource>();
                if (gSrc != null) { gSrc.volume = 0.02f; EditorUtility.SetDirty(gSrc); }
            }
            var audioLib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>("Assets/Resources/Audio/AudioLibrary.asset");
            if (audioLib != null && audioLib.sceneMusic != null)
            {
                for (int i = 0; i < audioLib.sceneMusic.Count; i++)
                {
                    var entry = audioLib.sceneMusic[i];
                    if (entry != null && entry.sceneKey == "Chapter2")
                    {
                        entry.ambienceVolume = 0.07f;
                    }
                }
                EditorUtility.SetDirty(audioLib);
            }

            // 2. Attach SplitScreen3DAudioRelay to Ch2_AlpineAudio3D spatial loops so Olly hears Hearth/Stream/Cave cleanly
            int relayAttached = 0;
            var aud3D = GameObject.Find("Ch2_AlpineAudio3D");
            if (aud3D != null)
            {
                for (int i = 0; i < aud3D.transform.childCount; i++)
                {
                    var ch = aud3D.transform.GetChild(i);
                    var src = ch.GetComponent<AudioSource>();
                    if (src != null && src.spatialBlend > 0.01f)
                    {
                        var relay = ch.GetComponent<SplitScreen3DAudioRelay>();
                        if (relay == null) relay = ch.gameObject.AddComponent<SplitScreen3DAudioRelay>();
                        relay.ConfigureFixedPosition(ch.position);
                        EditorUtility.SetDirty(ch.gameObject);
                        relayAttached++;
                    }
                }
            }

            // 3. Lower Ch2_FrostWater_RiverPocket trigger box slightly so adjacent raft/snow platforms never false-trigger water splash
            var riverPkt = GameObject.Find("Ch2_FrostWater_RiverPocket");
            if (riverPkt != null)
            {
                riverPkt.transform.position = new Vector3(-52f, 10.10f, 582f);
                var bc = riverPkt.GetComponent<BoxCollider>();
                if (bc != null) { bc.size = new Vector3(bc.size.x, 1.6f, bc.size.z); EditorUtility.SetDirty(bc); }
                EditorUtility.SetDirty(riverPkt.transform);
            }

            // 4. Delete leftover Adv1_SlipperyIceZone trigger from Ch2_Adv1_Seg0 (User removed visual ice sheet)
            int removedAdv1Ice = 0;
            var adv1Ice = GameObject.Find("Adv1_SlipperyIceZone");
            if (adv1Ice != null)
            {
                UnityEngine.Object.DestroyImmediate(adv1Ice);
                removedAdv1Ice++;
            }

            // 5. Fix CryoCore Orbs UI (InteractableUI -> OllyOnly) & generous snap radius + RelicPedestal solid collider
            int fixedCryoOrbs = 0;
            foreach (var orbName in new[] { "Adv2_CryoBridgeGate_CryoCoreOrb", "Adv4_WestGap_Dock_CryoCoreOrb" })
            {
                var orb = GameObject.Find(orbName);
                if (orb == null) continue;
                orb.tag = "Telekinesable";
                var ui = InteractableUI.EnsureAttached(orb, ActionPromptType.TelekinesisGrab, "Angkat Inti Cryo", 6.5f);
                if (ui != null)
                {
                    ui.TargetPlayer = PromptTargetPlayer.OllyOnly;
                    ui.MaxDistance = 6.5f;
                    ui.PromptOffset = new Vector3(0f, 1.85f, 0f);
                    ui.enabled = true;
                    EditorUtility.SetDirty(ui);
                }
                var anchor = orb.GetComponent<TelekinesisAnchorItem>();
                if (anchor != null)
                {
                    var aso = new SerializedObject(anchor);
                    aso.FindProperty("snapRadius").floatValue = 3.6f;
                    aso.FindProperty("allowProximitySnap").boolValue = true;
                    aso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(anchor);
                }
                EditorUtility.SetDirty(orb);
                fixedCryoOrbs++;
            }
            foreach (var pedName in new[] { "Adv2_CryoBridgeGate_RelicPedestal", "Adv4_WestGap_Dock_RelicPedestal" })
            {
                var ped = GameObject.Find(pedName);
                if (ped != null && ped.GetComponent<Collider>() == null && ped.GetComponentInChildren<Collider>(true) == null)
                {
                    var pc = ped.AddComponent<BoxCollider>();
                    pc.center = new Vector3(0f, 0.55f, 0f);
                    pc.size = new Vector3(1.6f, 1.1f, 1.6f);
                    EditorUtility.SetDirty(ped);
                }
            }

            // 6. Reduce SwingingPendulumObstacle swing angle cleanly (44 -> 30 deg)
            int fixedPendulums = 0;
            foreach (var sw in UnityEngine.Object.FindObjectsByType<SwingingPendulumObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sw == null || sw.gameObject.scene != scene) continue;
                sw.MaxAngle = 30f;
                EditorUtility.SetDirty(sw);
                fixedPendulums++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            string msg = $"[Chapter2Round3] Relays={relayAttached}, RemovedAdv1Ice={removedAdv1Ice}, FixedCryoOrbs={fixedCryoOrbs}, Pendulums={fixedPendulums}";
            Debug.Log($"<color=#34D399>{msg}</color>");
            return msg;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2/Apply Round 4 Fixes (CryoCore Alignment, Stage 3 QuestionGate Frame+Door, Raft Puddle)", priority = 53)]
        public static string ApplyRound4FixesMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != Ch2ScenePath)
            {
                scene = EditorSceneManager.OpenScene(Ch2ScenePath, OpenSceneMode.Single);
            }

            // 1. Align CryoCore Orbs root onto visual Ch2_CryoCore_Orb_Mesh world position (zero child offset, center SphereCollider & UI)
            int fixedCryo = 0;
            foreach (var orbName in new[] { "Adv2_CryoBridgeGate_CryoCoreOrb", "Adv4_WestGap_Dock_CryoCoreOrb" })
            {
                var orb = GameObject.Find(orbName);
                if (orb == null) continue;

                var meshChild = orb.transform.Find("Ch2_CryoCore_Orb_Mesh");
                if (meshChild != null)
                {
                    if (meshChild.localPosition.sqrMagnitude > 0.0001f)
                    {
                        Vector3 visualWorldPos = meshChild.position;
                        orb.transform.position = visualWorldPos;
                        meshChild.localPosition = Vector3.zero;
                        EditorUtility.SetDirty(meshChild);
                    }
                }

                // Keep slightly above floor surface so bottom tip never clips below snow deck
                if (Physics.Raycast(orb.transform.position + Vector3.up * 3f, Vector3.down, out var groundHit, 10f))
                {
                    float minY = groundHit.point.y + 0.06f;
                    if (orb.transform.position.y < minY)
                    {
                        Vector3 p = orb.transform.position;
                        p.y = minY;
                        orb.transform.position = p;
                    }
                }

                var sc = orb.GetComponent<SphereCollider>();
                if (sc != null)
                {
                    sc.center = new Vector3(0f, 0.86f, 0f);
                    sc.radius = 1.15f;
                    EditorUtility.SetDirty(sc);
                }

                var canvasTf = orb.transform.Find("FloatingInteractCanvas");
                if (canvasTf != null)
                {
                    canvasTf.localPosition = new Vector3(0f, 2.15f, 0f);
                    EditorUtility.SetDirty(canvasTf);
                }

                orb.tag = "Telekinesable";
                var ui = InteractableUI.EnsureAttached(orb, ActionPromptType.TelekinesisGrab, "Angkat Inti Cryo", 7.0f);
                if (ui != null)
                {
                    ui.TargetPlayer = PromptTargetPlayer.OllyOnly;
                    ui.MaxDistance = 7.0f;
                    ui.PromptOffset = new Vector3(0f, 2.15f, 0f);
                    ui.enabled = true;
                    EditorUtility.SetDirty(ui);
                }

                var anchor = orb.GetComponent<TelekinesisAnchorItem>();
                if (anchor != null)
                {
                    var aso = new SerializedObject(anchor);
                    aso.FindProperty("snapRadius").floatValue = 4.2f;
                    aso.FindProperty("allowProximitySnap").boolValue = true;
                    aso.FindProperty("_homePosition").vector3Value = orb.transform.position;
                    aso.FindProperty("_homeRotation").quaternionValue = orb.transform.rotation;
                    aso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(anchor);
                }

                EditorUtility.SetDirty(orb);
                fixedCryo++;
            }

            // 2. Upgrade Stage_Puzzle_03_DualQACoaster QuestionGate_Row1..8 with Gate_Row5_Lane1 frame + top-hinged swinging doors
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var frameFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{LivingPropDir}/Ch2_Coaster_GateRow_Frame.fbx");
            var doorFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{LivingPropDir}/Ch2_Coaster_GateDoor_Panel.fbx");
            int upgradedQGRows = 0;
            int upgradedQGDoors = 0;

            var stg3 = GameObject.Find("Stage_Puzzle_03_DualQACoaster");
            if (stg3 != null)
            {
                var rowTransforms = new List<Transform>();
                foreach (Transform t in stg3.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name.StartsWith("QuestionGate_Row"))
                        rowTransforms.Add(t);
                }

                foreach (var rowTf in rowTransforms)
                {
                    var oldFrame = rowTf.Find("GateRow_Frame");
                    if (oldFrame != null) UnityEngine.Object.DestroyImmediate(oldFrame.gameObject);

                    if (frameFbx != null)
                    {
                        var frameGo = UnityEngine.Object.Instantiate(frameFbx, rowTf);
                        frameGo.name = "GateRow_Frame";
                        frameGo.transform.localPosition = new Vector3(0f, 0f, 0.24f);
                        frameGo.transform.localRotation = Quaternion.identity;
                        frameGo.transform.localScale = Vector3.one;
                        Chapter2SnowObstaclesTool.RemapMaterials(frameGo, palette);
                        foreach (var col in frameGo.GetComponentsInChildren<Collider>(true))
                            UnityEngine.Object.DestroyImmediate(col);
                        foreach (float lx in new[] { -1.26f, 1.26f })
                            AddPointLight(frameGo.transform, lx < 0 ? "LanternLight_L" : "LanternLight_R",
                                new Vector3(lx, 2.32f, -0.44f), new Color(1.0f, 0.72f, 0.24f), 2.2f, 10f);
                    }

                    var targetGates = rowTf.GetComponentsInChildren<Fase2TargetGate>(true);
                    foreach (var gate in targetGates)
                    {
                        if (gate == null) continue;

                        Transform arm = gate.transform.Find("Gate_Arm") ?? gate.transform.Find("Arm_Pivot");
                        if (arm == null)
                        {
                            arm = new GameObject("Gate_Arm").transform;
                            arm.SetParent(gate.transform, false);
                        }
                        arm.localPosition = new Vector3(0f, 1.64f, 0f);
                        arm.localRotation = Quaternion.identity;
                        arm.localScale = Vector3.one;

                        foreach (string legacyName in new[] { "Gate_Panel", "Barrier_Arm_Visual", "Gate_Door_Visual", "GateSign_TMP" })
                        {
                            var old = arm.Find(legacyName);
                            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                        }

                        if (doorFbx != null)
                        {
                            var doorGo = UnityEngine.Object.Instantiate(doorFbx, arm);
                            doorGo.name = "Gate_Door_Visual";
                            doorGo.transform.localPosition = Vector3.zero;
                            doorGo.transform.localRotation = Quaternion.identity;
                            doorGo.transform.localScale = Vector3.one;
                            Chapter2SnowObstaclesTool.RemapMaterials(doorGo, palette);
                            foreach (var col in doorGo.GetComponentsInChildren<Collider>(true))
                                UnityEngine.Object.DestroyImmediate(col);
                        }

                        Transform mh = gate.transform.Find("Model_BangunRuang") ?? gate.transform.Find("ModelHolder")
                            ?? arm.Find("Model_BangunRuang") ?? arm.Find("ModelHolder");
                        if (mh == null)
                        {
                            mh = new GameObject("Model_BangunRuang").transform;
                        }
                        mh.SetParent(arm, false);
                        mh.name = "Model_BangunRuang";
                        mh.localPosition = new Vector3(0f, -1.55f, 0f);
                        mh.localRotation = Quaternion.identity;
                        mh.localScale = new Vector3(0.66f, 0.66f, 0.66f);

                        var wf = mh.GetComponent<BangunRuangWaveFloat>();
                        if (wf != null)
                        {
                            var wso = new SerializedObject(wf);
                            wso.FindProperty("enableYawRotation").boolValue = false;
                            wso.FindProperty("rotationSpeedYaw").floatValue = 0f;
                            wso.ApplyModifiedPropertiesWithoutUndo();
                            wf.SetBaseAnchor(new Vector3(0f, -1.55f, 0f), Quaternion.identity, gate.OnLane);
                            EditorUtility.SetDirty(wf);
                        }

                        var gso = new SerializedObject(gate);
                        gso.FindProperty("barrierArm").objectReferenceValue = arm;
                        gso.FindProperty("modelHolder").objectReferenceValue = mh;
                        gso.FindProperty("useTopHingeDoor").boolValue = true;
                        gso.FindProperty("doorOpenAngle").floatValue = 90f;
                        gso.FindProperty("doorRotateSpeed").floatValue = 8.5f;
                        gso.ApplyModifiedPropertiesWithoutUndo();

                        gate.EnsureComponents();
                        gate.CreateVisualModel();
                        EditorUtility.SetDirty(gate);
                        upgradedQGDoors++;
                    }

                    upgradedQGRows++;
                }
            }

            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            string msg = $"[Chapter2Round4] AlignedCryoOrbs={fixedCryo}, UpgradedQGRows={upgradedQGRows}, UpgradedQGDoors={upgradedQGDoors}";
            Debug.Log($"<color=#34D399>{msg}</color>");
            return msg;
        }
    }
}
#endif
