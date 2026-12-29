#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using Chapter1.GlassBridge;
using Chapter2.Obstacles;
using Chapter4.AreaPerimeter;
using Chapter4.Catapult;
using Chapter5.SurfaceVolume;
using PolyAndOlly.ChapterFlow;
using PolyAndOlly.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Mengintegrasikan seluruh model Blender yang sudah disetujui user ke Chapter 1–4:
    /// - Ch4 Fase 1: Bunga Matahari Kuncup/Mekar + Pompa Sumur selang menyatu ke sumur & kebun.
    /// - Ch4 Fase 2: Miniatur Jembatan Prisma + garis kuning (a, b, t1, t2) di P2_Courtyard_Marble.
    /// - Ch1–4 Mr. Kalkulator: Alas fondasi lipat kertas + topi/aksesori ciri khas tiap chapter.
    /// - Ch1–3 Final: Istana bertema masing-masing chapter di akhir level; di dalamnya terdapat
    ///   Potongan Kertas & Portal (wajib ambil kertas sebelum portal aktif).
    /// </summary>
    public static class ApplyUserAssetsAndCastlesTool
    {
        private const string Ch1Scene = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        private const string Ch2Scene = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        private const string Ch3Scene = "Assets/Scenes/SC_Chapter3-Revisi.unity";
        private const string Ch4Scene = "Assets/Scenes/SC_Chapter4-Revisi.unity";

        private const string BudFbx = "Assets/Assets/Models/Chapter4/Ch4_Sunflower_Bud.fbx";
        private const string BloomFbx = "Assets/Assets/Models/Chapter4/Ch4_Sunflower_Bloom.fbx";
        private const string WellPumpFbx = "Assets/Assets/Models/Chapter4/Ch4_Well_PumpStation.fbx";
        private const string MiniBridgeFbx = "Assets/Assets/Models/Chapter4/Ch4_P2_MiniBridgeGuide.fbx";

        private const string GuideModelDir = "Assets/TearawayJungleKit/GuideCharacter/Models";
        private const string CastlesDir = "Assets/Prefabs/ChapterFlow/Castles";
        private const string PortalVariantDir = "Assets/Prefabs/ChapterFlow/Variants";

        [MenuItem("Tools/Poly & Olly/Apply All Approved Models (Ch1-4 Castles, NPCs, Ch4 Flowers & Pumps)", priority = 15)]
        public static string ApplyAllChapters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string r4 = ApplyChapter4Only();
            string r1 = ApplyChapter1Only();
            string r2 = ApplyChapter2Only();
            string r3 = ApplyChapter3Only();
            AssetDatabase.SaveAssets();
            string summary = $"{r4} | {r1} | {r2} | {r3}";
            Debug.Log($"<color=lime><b>[ApplyUserAssetsAndCastlesTool]</b> {summary}</color>");
            return summary;
        }

        public static string ApplyChapter4Only()
        {
            var scene = OpenIfNeeded(Ch4Scene);
            int flowers = UpgradeCh4Sunflowers();
            bool pumpOk = UpgradeCh4WellPumpStation();
            bool miniOk = PlaceCh4MiniBridgeGuide();
            int npcs = UpgradeCalculatorsInScene(
                $"{GuideModelDir}/CalcBase_Ch4_Royal.fbx",
                null, // Keep existing Ch4V2_NPC_RoyalHat on Ch4 NPCs!
                keepCh4RoyalHat: true);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Ch4(flowers={flowers}, wellPump={pumpOk}, miniBridge={miniOk}, npcs={npcs})";
        }

        public static string ApplyChapter1Only()
        {
            var scene = OpenIfNeeded(Ch1Scene);
            bool castleOk = InstallCh1FinalCastle();
            int npcs = UpgradeCalculatorsInScene(
                $"{GuideModelDir}/CalcBase_Ch1_Tropics.fbx",
                $"{GuideModelDir}/CalcAcc_Ch1_Tropics.fbx",
                keepCh4RoyalHat: false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Ch1(castle={castleOk}, npcs={npcs})";
        }

        public static string ApplyChapter2Only()
        {
            var scene = OpenIfNeeded(Ch2Scene);
            bool castleOk = InstallCh2FinalCastle();
            int npcs = UpgradeCalculatorsInScene(
                $"{GuideModelDir}/CalcBase_Ch2_Snow.fbx",
                $"{GuideModelDir}/CalcAcc_Ch2_Snow.fbx",
                keepCh4RoyalHat: false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Ch2(castle={castleOk}, npcs={npcs})";
        }

        public static string ApplyChapter3Only()
        {
            var scene = OpenIfNeeded(Ch3Scene);
            bool castleOk = InstallCh3FinalCastle();
            int npcs = UpgradeCalculatorsInScene(
                $"{GuideModelDir}/CalcBase_Ch3_Canyon.fbx",
                $"{GuideModelDir}/CalcAcc_Ch3_Canyon.fbx",
                keepCh4RoyalHat: false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Ch3(castle={castleOk}, npcs={npcs})";
        }

        private static Scene OpenIfNeeded(string scenePath)
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.IsValid() && active.path == scenePath) return active;
            return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        // =====================================================================
        // 1. CH4 FASE 1 SUNFLOWERS (BUD -> BLOOM ON WATERING)
        // =====================================================================
        private static int UpgradeCh4Sunflowers()
        {
            var plotGo = GameObject.Find("GardenPlot_Phase1");
            var plot = plotGo != null ? plotGo.GetComponent<AnimatedGardenPlot>() : null;
            var budPf = AssetDatabase.LoadAssetAtPath<GameObject>(BudFbx);
            var bloomPf = AssetDatabase.LoadAssetAtPath<GameObject>(BloomFbx);
            if (plot == null || budPf == null || bloomPf == null) return 0;

            var so = new SerializedObject(plot);
            var cellsProp = so.FindProperty("cells");
            if (cellsProp == null || cellsProp.arraySize == 0) return 0;

            int updated = 0;
            Vector2[] offsets =
            {
                new Vector2(-0.56f, -0.52f),
                new Vector2( 0.56f,  0.52f),
            };

            for (int i = 0; i < cellsProp.arraySize; i++)
            {
                var cell = cellsProp.GetArrayElementAtIndex(i);
                var soilRend = cell.FindPropertyRelative("soilRenderer").objectReferenceValue as Renderer;
                Transform cellRoot = soilRend != null ? soilRend.transform.parent : null;
                if (cellRoot == null) continue;

                Transform oldDry = cell.FindPropertyRelative("drySprout").objectReferenceValue as Transform;
                if (oldDry != null) UnityEngine.Object.DestroyImmediate(oldDry.gameObject);
                Transform oldGrown = cell.FindPropertyRelative("grownCrop").objectReferenceValue as Transform;
                if (oldGrown != null) UnityEngine.Object.DestroyImmediate(oldGrown.gameObject);

                var dryGroup = new GameObject("DrySprout").transform;
                dryGroup.SetParent(cellRoot, false);
                dryGroup.localPosition = new Vector3(0f, 0.08f, 0f);

                var bloomGroup = new GameObject("GrownCrop").transform;
                bloomGroup.SetParent(cellRoot, false);
                bloomGroup.localPosition = new Vector3(0f, 0.08f, 0f);

                for (int k = 0; k < offsets.Length; k++)
                {
                    float yaw = 180f + ((i * 37 + k * 53) % 50) - 25f;
                    var budGo = (GameObject)PrefabUtility.InstantiatePrefab(budPf, dryGroup);
                    budGo.name = $"SunflowerBud_{k}";
                    budGo.transform.localPosition = new Vector3(offsets[k].x, 0f, offsets[k].y);
                    budGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    budGo.transform.localScale = Vector3.one * 0.56f;

                    var flwGo = (GameObject)PrefabUtility.InstantiatePrefab(bloomPf, bloomGroup);
                    flwGo.name = $"SunflowerBloom_{k}";
                    flwGo.transform.localPosition = new Vector3(offsets[k].x, 0f, offsets[k].y);
                    flwGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    flwGo.transform.localScale = Vector3.one * 0.58f;
                }

                bloomGroup.gameObject.SetActive(false);
                cell.FindPropertyRelative("drySprout").objectReferenceValue = dryGroup;
                cell.FindPropertyRelative("grownCrop").objectReferenceValue = bloomGroup;
                updated++;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(plot);
            return updated;
        }

        // =====================================================================
        // 2. CH4 FASE 1 WELL WATER PUMP STATION (TWIN PUMPS + MERGED HOSE)
        // =====================================================================
        private static bool UpgradeCh4WellPumpStation()
        {
            var wellGo = GameObject.Find("WellPlot_Phase1");
            var pumpFbx = AssetDatabase.LoadAssetAtPath<GameObject>(WellPumpFbx);
            var wellMgr = GameObject.Find("Phase_1b_Well_Manager")?.GetComponent<Chapter4PhaseInstance>();
            if (wellGo == null || pumpFbx == null || wellMgr == null) return false;

            var oldStation = GameObject.Find("Well_WaterPumpStation");
            Transform parentTf = oldStation != null ? oldStation.transform.parent : GameObject.Find("Stage_Phase_1")?.transform;
            if (oldStation != null) UnityEngine.Object.DestroyImmediate(oldStation);

            GameObject station = new GameObject("Well_WaterPumpStation");
            if (parentTf != null) station.transform.SetParent(parentTf, false);
            station.transform.position = wellGo.transform.position;
            station.transform.rotation = Quaternion.identity;

            var pivot = new GameObject("Well_PumpStation_Pivot");
            pivot.transform.SetParent(station.transform, false);
            pivot.transform.localPosition = Vector3.zero;
            // Rotate Y=180 on clean Unity Y-up pivot so Pump_L/R face South (-Z) and Garden Hose points West (-X) to GardenPlot_Phase1,
            // while preserving the FBX root's own (-90, 0, 0) Blender transform!
            pivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            pivot.transform.localScale = Vector3.one;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(pumpFbx, pivot.transform);
            model.name = "Well_PumpStation_Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;

            // Add BoxColliders sized accurately via mesh bounds (skip PumpCap so PumpBase + Cap move smoothly)
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                var bc = mf.gameObject.GetComponent<BoxCollider>();
                if (bc == null) bc = mf.gameObject.AddComponent<BoxCollider>();
                bc.center = mf.sharedMesh.bounds.center;
                bc.size = Vector3.Max(mf.sharedMesh.bounds.size, new Vector3(0.25f, 0.25f, 0.25f));
            }

            Material haloMat = EnsureUnlitColorMat("Assets/Assets/Materials/Chapter4Revisi/Mat_Ch4_PumpHaloCyan.mat", new Color(0.25f, 0.86f, 0.98f));

            CatapultPumpPad SetupWellPad(string tag)
            {
                Transform baseTf = FindDeep(model.transform, $"PumpBase_{tag}");
                Transform capTf = FindDeep(model.transform, $"PumpCap_{tag}");
                Transform hoseTf = FindDeep(model.transform, $"Well_Hose_Intake_{tag}");
                if (baseTf == null || capTf == null) return null;

                var capRend = capTf.GetComponent<Renderer>();
                Vector3 capCenterWorld = capRend != null ? capRend.bounds.center : baseTf.position;
                Vector3 padGroundWorld = new Vector3(capCenterWorld.x, wellGo.transform.position.y, capCenterWorld.z);

                var padGo = new GameObject($"Well_PumpPad_{tag}");
                padGo.transform.SetParent(station.transform, false);
                padGo.transform.position = padGroundWorld;

                GameObject halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                halo.name = $"PumpHalo_{tag}";
                halo.transform.SetParent(padGo.transform, false);
                halo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                halo.transform.localScale = new Vector3(2.35f, 0.03f, 2.35f);
                UnityEngine.Object.DestroyImmediate(halo.GetComponent<Collider>());
                if (haloMat != null) halo.GetComponent<Renderer>().sharedMaterial = haloMat;

                var pad = padGo.AddComponent<CatapultPumpPad>();
                pad.ConfigurePad(tag, baseTf, capTf, hoseTf, halo.transform);
                EditorUtility.SetDirty(pad);
                return pad;
            }

            CatapultPumpPad padL = SetupWellPad("L");
            CatapultPumpPad padR = SetupWellPad("R");

            // Water Spray VFX at Garden Hose Nozzle (-11.20m West, grounded near Garden edge)
            ParticleSystem spoutPs = CreateWaterPs(station.transform, "Well_GardenNozzle_VFX", new Vector3(-11.20f, 0.60f, -1.65f), new Vector3(-1.8f, 2.2f, 0f));
            ParticleSystem splashPs = CreateWaterPs(station.transform, "Well_GardenSplash_VFX", new Vector3(-12.20f, 0.28f, -1.65f), new Vector3(0f, 2.6f, 0f));

            var soW = new SerializedObject(wellMgr);
            soW.FindProperty("wellWaterFlowTransform").objectReferenceValue = null;
            soW.FindProperty("wellSpoutVfx").objectReferenceValue = spoutPs;
            soW.FindProperty("wellSplashVfx").objectReferenceValue = splashPs;
            var padsProp = soW.FindProperty("wellPumpPads");
            padsProp.ClearArray();
            if (padL != null) { padsProp.InsertArrayElementAtIndex(0); padsProp.GetArrayElementAtIndex(0).objectReferenceValue = padL; }
            if (padR != null) { int idx = padsProp.arraySize; padsProp.InsertArrayElementAtIndex(idx); padsProp.GetArrayElementAtIndex(idx).objectReferenceValue = padR; }
            soW.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(wellMgr);
            EditorUtility.SetDirty(station);
            return padL != null && padR != null;
        }

        // =====================================================================
        // 3. CH4 FASE 2 MINI PRISM BRIDGE MODEL + YELLOW LINES ON P2_COURTYARD
        // =====================================================================
        private static bool PlaceCh4MiniBridgeGuide()
        {
            var miniFbx = AssetDatabase.LoadAssetAtPath<GameObject>(MiniBridgeFbx);
            var plaza = GameObject.Find("P2_Courtyard_Marble");
            var targetParent = GameObject.Find("Stage_Phase_2")?.transform ?? GameObject.Find("PuzzlePlazas_CastleDressing")?.transform;
            if (miniFbx == null || plaza == null || targetParent == null) return false;

            var old = GameObject.Find("P2_MiniBridge_Showcase");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            GameObject root = new GameObject("P2_MiniBridge_Showcase");
            root.transform.SetParent(targetParent, false);
            // Place clearly on P2_Courtyard_Marble right side (East of CentralCarpet, easy to see next to bridge & board!)
            root.transform.position = new Vector3(-40.2f, 22.035f, 181.5f);
            root.transform.rotation = Quaternion.Euler(0f, -25f, 0f);

            Material stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawaySkyCitadelKit/Materials/Mat_Ch4V2_PlazaStone.mat")
                             ?? EnsureSolidLitMat("Assets/Assets/Materials/Chapter4Revisi/Mat_Ch4_MiniPlinthStone.mat", new Color(0.84f, 0.82f, 0.78f));
            Material brassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawaySkyCitadelKit/Materials/Mat_Ch4V2_BrassGold.mat")
                             ?? EnsureSolidLitMat("Assets/Assets/Materials/Chapter4Revisi/Mat_Ch4_MiniPlinthGold.mat", new Color(0.84f, 0.66f, 0.24f));
            Material yellowGuide = EnsureUnlitColorMat("Assets/Assets/Materials/Chapter4Revisi/Mat_Ch4_MiniGuideYellow.mat", new Color(1.0f, 0.84f, 0.08f));

            // Marble Pedestal Base (0.82m tall so MiniBridge_PrismBody Y=0.82..2.02 rests flush atop it!)
            GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plinth.name = "MiniBridge_StonePlinth";
            plinth.transform.SetParent(root.transform, false);
            plinth.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            plinth.transform.localScale = new Vector3(2.15f, 0.76f, 3.05f);
            if (stoneMat != null) plinth.GetComponent<Renderer>().sharedMaterial = stoneMat;

            GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "MiniBridge_BrassTrim";
            trim.transform.SetParent(root.transform, false);
            trim.transform.localPosition = new Vector3(0f, 0.79f, 0f);
            trim.transform.localScale = new Vector3(2.30f, 0.07f, 3.20f);
            UnityEngine.Object.DestroyImmediate(trim.GetComponent<Collider>());
            if (brassMat != null) trim.GetComponent<Renderer>().sharedMaterial = brassMat;

            var model = (GameObject)PrefabUtility.InstantiatePrefab(miniFbx, root.transform);
            model.name = "MiniBridge_PrismGuide_Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;

            var guideLines = FindDeep(model.transform, "MiniBridge_YellowGuideLines");
            if (guideLines != null)
            {
                var r = guideLines.GetComponent<Renderer>();
                if (r != null && yellowGuide != null) r.sharedMaterial = yellowGuide;
            }

            // Crisp floating dimension hint badges on the mini model (a, b, t1, t2) facing approaching players
            void AddTag(string tagName, string text, Vector3 lPos)
            {
                var go = new GameObject(tagName);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = lPos;
                go.transform.localRotation = Quaternion.identity;
                var tmp = go.AddComponent<TextMeshPro>();
                tmp.text = text;
                tmp.fontSize = 3.2f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(1.0f, 0.88f, 0.15f);
                tmp.outlineWidth = 0.25f;
                tmp.outlineColor = new Color(0.10f, 0.08f, 0.04f, 1f);
                tmp.rectTransform.sizeDelta = new Vector2(2f, 1f);
            }
            AddTag("Label_a", "a", new Vector3(0f, 0.96f, -1.60f));
            AddTag("Label_t1", "t1", new Vector3(0.28f, 1.48f, -1.35f));
            AddTag("Label_b", "b", new Vector3(-0.62f, 1.56f, -1.25f));
            AddTag("Label_t2", "t2", new Vector3(1.18f, 0.96f, 0f));

            EditorUtility.SetDirty(root);
            return true;
        }

        // =====================================================================
        // 4. MR. KALKULATOR CH 1–4 PEDESTAL BASES & SIMPLE CHAPTER HEADPIECES
        // =====================================================================
        private static int UpgradeCalculatorsInScene(string baseFbxPath, string hatFbxPath, bool keepCh4RoyalHat)
        {
            var basePf = AssetDatabase.LoadAssetAtPath<GameObject>(baseFbxPath);
            var hatPf = !string.IsNullOrEmpty(hatFbxPath) ? AssetDatabase.LoadAssetAtPath<GameObject>(hatFbxPath) : null;
            var npcs = UnityEngine.Object.FindObjectsByType<TutorialNpc>(FindObjectsInactive.Include);
            int count = 0;

            foreach (var npc in npcs)
            {
                if (npc == null) continue;
                var vis = npc.transform.Find("CalculatorGuide_Visual");
                if (vis == null) continue;

                // Lift Calculator body cleanly onto top of 0.18m Pedestal Deck!
                vis.localPosition = new Vector3(0f, 0.18f, 0f);
                var qm = npc.transform.Find("QuestionMark_Icon");
                if (qm != null && qm.localPosition.y < 2.65f)
                    qm.localPosition = new Vector3(qm.localPosition.x, 2.72f, qm.localPosition.z);

                // Replace old pedestal base
                var oldBase = npc.transform.Find("Calc_PedestalBase");
                if (oldBase != null) UnityEngine.Object.DestroyImmediate(oldBase.gameObject);
                if (basePf != null)
                {
                    var baseGo = (GameObject)PrefabUtility.InstantiatePrefab(basePf, npc.transform);
                    baseGo.name = "Calc_PedestalBase";
                    baseGo.transform.localPosition = Vector3.zero;
                    baseGo.transform.localRotation = Quaternion.identity;
                    baseGo.transform.localScale = Vector3.one * 0.95f;
                }

                // Chapter Hat / Headpiece inside CalculatorGuide_Visual so it moves/pops with Mr. Kalkulator
                var oldHat = vis.Find("Calc_ChapterHat");
                if (oldHat != null) UnityEngine.Object.DestroyImmediate(oldHat.gameObject);
                if (!keepCh4RoyalHat)
                {
                    var ch4Hat = vis.Find("NPC_RoyalHat_Ch4");
                    if (ch4Hat != null) UnityEngine.Object.DestroyImmediate(ch4Hat.gameObject);
                    if (hatPf != null)
                    {
                        var hatGo = (GameObject)PrefabUtility.InstantiatePrefab(hatPf, vis);
                        hatGo.name = "Calc_ChapterHat";
                        hatGo.transform.localPosition = new Vector3(0f, 1.88f, 0f);
                        hatGo.transform.localScale = Vector3.one * 1.15f;
                    }
                }

                EditorUtility.SetDirty(npc);
                count++;
            }
            return count;
        }

        // =====================================================================
        // 5. CHAPTER 1 FINAL CASTLE (TROPICS + PAPER INSIDE -> PORTAL CH2)
        // =====================================================================
        private static bool InstallCh1FinalCastle()
        {
            var castlePf = AssetDatabase.LoadAssetAtPath<GameObject>($"{CastlesDir}/Ch1_FinalCastle_Tropics.fbx");
            var fragPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PortalVariantDir}/PF_PaperFragment_Jungle_Ch1.prefab");
            var gatePf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PortalVariantDir}/PF_PortalGate_Jungle_Ch1.prefab");
            var plat4 = GameObject.Find("Platform_4_Finish");
            var winPuzzleGo = GameObject.Find("Z5_TwinVictoryPlates");
            if (castlePf == null || fragPf == null || gatePf == null || plat4 == null || winPuzzleGo == null) return false;

            DestroyAllByName("Ch1_FinalCastle_Tropics");
            DestroyAllByName("Ch1_Castle_CourtyardFloor");
            DestroyAllByName("PaperFragment_Ch1");

            // Hide old flat NeonRailings on Platform_4_Finish so castle walls enclose cleanly
            for (int i = 0; i < plat4.transform.childCount; i++)
            {
                var c = plat4.transform.GetChild(i);
                if (c.name == "NeonRailing") c.gameObject.SetActive(false);
            }

            // Courtyard floor bridging Road_Z5_5F (Z=584.5) seamlessly through Z=603 at Y=45.0
            Material floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Assets/Materials/Chapter1/Mat_Ch1_StoneFloor.mat")
                             ?? EnsureSolidLitMat("Assets/Assets/Materials/Chapter1/Mat_Ch1_CastleFloor.mat", new Color(0.55f, 0.58f, 0.50f));
            var cFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cFloor.name = "Ch1_Castle_CourtyardFloor";
            cFloor.transform.SetParent(plat4.transform, false);
            cFloor.transform.position = new Vector3(0f, 44.50f, 592.5f);
            cFloor.transform.localScale = new Vector3(22.0f, 1.00f, 22.0f);
            if (floorMat != null) cFloor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Place Tropical Castle facing South (-Z) with Front Shutter Door at Z = 582.34
            var castle = new GameObject("Ch1_FinalCastle_Tropics");
            castle.transform.SetParent(plat4.transform, false);
            castle.transform.position = new Vector3(0f, 45.0f, 591.3f);
            castle.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            castle.transform.localScale = new Vector3(1.12f, 1.12f, 1.12f);

            var castleModel = (GameObject)PrefabUtility.InstantiatePrefab(castlePf, castle.transform);
            castleModel.name = "Ch1_FinalCastle_Tropics_Model";
            castleModel.transform.localPosition = Vector3.zero;
            castleModel.transform.localScale = Vector3.one;

            Transform shutter = FindDeep(castleModel.transform, "Ch1_FinalCastle_Tropics_ShutterDoor");
            AddCastleCourtyardColliders(castle.transform, shutter);

            // Disable old yellow block gate Z5_FinalArchDoor
            var oldDoor = GameObject.Find("Z5_FinalArchDoor");
            if (oldDoor != null) oldDoor.SetActive(false);

            // Portal inside castle courtyard (DORMANT until PaperFragment_Ch1 collected!)
            DestroyAllByName("VictoryPortal_To_Chapter2");
            var gateGo = (GameObject)PrefabUtility.InstantiatePrefab(gatePf, plat4.transform);
            gateGo.name = "VictoryPortal_To_Chapter2";
            gateGo.transform.position = new Vector3(0f, 45.0f, 596.5f);
            gateGo.transform.rotation = Quaternion.identity;
            gateGo.transform.localScale = Vector3.one * 1.85f;

            var portalGate = gateGo.GetComponent<ChapterPortalGate>();
            if (portalGate != null)
            {
                var soGate = new SerializedObject(portalGate);
                soGate.FindProperty("startDormant").boolValue = true;
                soGate.FindProperty("targetSceneName").stringValue = "SC_Chapter2-Revisi";
                soGate.FindProperty("requireBothPlayers").boolValue = false;
                soGate.FindProperty("statusLabel").objectReferenceValue = null;
                soGate.ApplyModifiedPropertiesWithoutUndo();
                portalGate.SetDormantImmediate();
                EditorUtility.SetDirty(portalGate);
            }
            var cp4 = plat4.transform.Find("Checkpoint_4");
            if (cp4 != null) cp4.position = new Vector3(0f, 45.0f, 585.8f);
            // Keep VictoryPortal visible in courtyard (dormant frame until paper collected!) or active once Bridge finished
            gateGo.SetActive(true);

            var gbm = UnityEngine.Object.FindFirstObjectByType<GlassBridgeManager>(FindObjectsInactive.Include);
            if (gbm != null)
            {
                var soGbm = new SerializedObject(gbm);
                soGbm.FindProperty("victoryPortal").objectReferenceValue = gateGo;
                soGbm.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gbm);
            }

            // Paper Fragment inside Castle Courtyard (must be collected before entering Portal!)
            var fragGo = (GameObject)PrefabUtility.InstantiatePrefab(fragPf, plat4.transform);
            fragGo.name = "PaperFragment_Ch1";
            fragGo.transform.position = new Vector3(0f, 45.2f, 588.8f);
            fragGo.transform.rotation = Quaternion.identity;
            var fragComp = fragGo.GetComponent<ChapterPaperFragmentPickup>();
            if (fragComp != null)
            {
                fragComp.Configure("page_ch1", ChapterPortalBiome.Jungle_Ch1, portalGate, false, true, 4.6f, "Ambil Potongan Kertas");
                EditorUtility.SetDirty(fragComp);
            }

            // Wire Z5_TwinVictoryPlates onto Ch1_FinalCastle_Tropics_ShutterDoor (rolls UP!)
            var winPuzzle = winPuzzleGo.GetComponent<SimpleSymbolPlatePuzzle>();
            if (winPuzzle != null && shutter != null)
            {
                var soP = new SerializedObject(winPuzzle);
                soP.FindProperty("targetBridge").objectReferenceValue = shutter;
                soP.FindProperty("solvedLocalPosition").vector3Value = shutter.localPosition;
                soP.FindProperty("solvedLocalEuler").vector3Value = shutter.localEulerAngles;
                soP.FindProperty("useSolvedScale").boolValue = true;
                soP.FindProperty("solvedLocalScale").vector3Value = new Vector3(1f, 1f, 0.04f);
                soP.FindProperty("enableTargetColliderOnSolve").boolValue = false;
                soP.FindProperty("disableTargetColliderOnSolve").boolValue = true;
                soP.FindProperty("playHeavyDoorDropAudio").boolValue = true;
                soP.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(winPuzzle);
            }

            return true;
        }

        // =====================================================================
        // 6. CHAPTER 2 FINAL CASTLE (SNOW — IMAGE 4 + PAPER INSIDE -> PORTAL CH3)
        // =====================================================================
        private static bool InstallCh2FinalCastle()
        {
            var castlePf = AssetDatabase.LoadAssetAtPath<GameObject>($"{CastlesDir}/Ch2_FinalCastle_Snow.fbx");
            var vp = GameObject.Find("Adv4_VictoryPlates_Gate");
            var fragGo = GameObject.Find("PaperFragment_Ch2");
            var portalGo = GameObject.Find("Portal_To_SC_Chapter3-Revisi");
            if (castlePf == null || vp == null || fragGo == null || portalGo == null) return false;

            // Remove old facade-only Ch2_CastleBarrierGate under Adv4_VictoryPlates_Gate
            var oldFacade = vp.transform.Find("Ch2_CastleBarrierGate");
            if (oldFacade != null) UnityEngine.Object.DestroyImmediate(oldFacade.gameObject);

            // Instantiate Full Courtyard Snow Castle (front Shutter Gate right at Z=1736.0!)
            var castle = new GameObject("Ch2_CastleBarrierGate");
            castle.transform.SetParent(vp.transform, false);
            castle.transform.position = new Vector3(96.0f, 4.00f, 1749.2f);
            castle.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            castle.transform.localScale = new Vector3(1.35f, 1.35f, 1.65f);

            var castleModel = (GameObject)PrefabUtility.InstantiatePrefab(castlePf, castle.transform);
            castleModel.name = "Ch2_FinalCastle_Snow_Model";
            castleModel.transform.localPosition = Vector3.zero;
            castleModel.transform.localScale = Vector3.one;

            Transform shutter = FindDeep(castleModel.transform, "Ch2_FinalCastle_Snow_ShutterDoor");
            AddCastleCourtyardColliders(castle.transform, shutter);

            // Place NPC_Tutorial_Ch2_End outside the entrance plaza so players can talk before opening castle!
            var npcEnd = GameObject.Find("NPC_Tutorial_Ch2_End");
            if (npcEnd != null)
            {
                npcEnd.transform.position = new Vector3(86.2f, 4.00f, 1729.0f);
                npcEnd.transform.rotation = Quaternion.Euler(0f, 140f, 0f);
            }

            // Place PaperFragment_Ch2 & Portal_To_SC_Chapter3-Revisi cleanly INSIDE the enclosed Castle Courtyard!
            portalGo.transform.position = new Vector3(96.0f, 4.00f, 1757.5f);
            portalGo.transform.localScale = Vector3.one * 2.35f;
            var portalGate = portalGo.GetComponent<ChapterPortalGate>();
            if (portalGate != null)
            {
                var soGate = new SerializedObject(portalGate);
                soGate.FindProperty("startDormant").boolValue = true;
                soGate.FindProperty("requireBothPlayers").boolValue = false;
                soGate.FindProperty("statusLabel").objectReferenceValue = null;
                soGate.ApplyModifiedPropertiesWithoutUndo();
                portalGate.SetDormantImmediate();
                EditorUtility.SetDirty(portalGate);
            }

            fragGo.transform.position = new Vector3(96.0f, 4.45f, 1746.5f);
            var fragComp = fragGo.GetComponent<ChapterPaperFragmentPickup>();
            if (fragComp != null)
            {
                fragComp.Configure("page_ch2", ChapterPortalBiome.Snow_Ch2, portalGate, false, true, 4.6f, "Ambil Potongan Kertas");
                EditorUtility.SetDirty(fragComp);
            }

            // Wire DualSlamCastleGate onto the new ShutterDoor
            var dualGate = vp.GetComponent<DualSlamCastleGate>();
            if (dualGate != null && shutter != null)
            {
                var soD = new SerializedObject(dualGate);
                soD.FindProperty("shutterDoor").objectReferenceValue = shutter;
                soD.FindProperty("shutterCollider").objectReferenceValue = shutter.GetComponentInChildren<Collider>();
                soD.FindProperty("openLocalScale").vector3Value = new Vector3(1f, 1f, 0.04f);
                soD.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(dualGate);
            }

            return true;
        }

        // =====================================================================
        // 7. CHAPTER 3 FINAL CASTLE (CANYON + PAPER INSIDE -> PORTAL CH4)
        // =====================================================================
        private static bool InstallCh3FinalCastle()
        {
            var castlePf = AssetDatabase.LoadAssetAtPath<GameObject>($"{CastlesDir}/Ch3_FinalCastle_Canyon.fbx");
            var sealsGo = GameObject.Find("Adv3_TwinVictorySeals");
            var fragGo = GameObject.Find("PaperFragment_Ch3");
            var portalGo = GameObject.Find("Portal_To_SC_Chapter4-Revisi");
            if (castlePf == null || fragGo == null || portalGo == null) return false;

            DestroyAllByName("Ch3_FinalCastle_Canyon");

            // Remove old PortalRecess_DarkBack & Ch3_SandDrift mounds sitting right inside the courtyard footprint
            foreach (string kill in new[] { "PortalRecess_DarkBack", "Ch3_SandDrift_BaseL1", "Ch3_SandDrift_BaseR1" })
            {
                var g = GameObject.Find(kill);
                if (g != null) g.SetActive(false);
            }

            // Place Canyon Castle cleanly on Plaza9 (Y=54.0, Z=1360.5 -> Gate at Z=1348.5, Courtyard Z=1348.5..1374)
            var castle = new GameObject("Ch3_FinalCastle_Canyon");
            castle.transform.position = new Vector3(0f, 54.0f, 1360.5f);
            castle.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            castle.transform.localScale = new Vector3(1.28f, 1.28f, 1.50f);

            var castleModel = (GameObject)PrefabUtility.InstantiatePrefab(castlePf, castle.transform);
            castleModel.name = "Ch3_FinalCastle_Canyon_Model";
            castleModel.transform.localPosition = Vector3.zero;
            castleModel.transform.localScale = Vector3.one;

            Transform shutter = FindDeep(castleModel.transform, "Ch3_FinalCastle_Canyon_ShutterDoor");
            AddCastleCourtyardColliders(castle.transform, shutter);

            // Place NPC_Tutorial_Ch3_End cleanly outside front-left entrance beside VictorySeal_Poly
            var npcEnd3 = GameObject.Find("NPC_Tutorial_Ch3_End");
            if (npcEnd3 != null)
            {
                npcEnd3.transform.position = new Vector3(-7.4f, 54.0f, 1341.5f);
                npcEnd3.transform.rotation = Quaternion.Euler(0f, 145f, 0f);
            }

            // Position Portal & PaperFragment cleanly inside the Castle courtyard
            portalGo.transform.position = new Vector3(0f, 54.0f, 1368.0f);
            portalGo.transform.localScale = Vector3.one * 2.25f;
            var portalGate = portalGo.GetComponent<ChapterPortalGate>();
            if (portalGate != null)
            {
                var soGate = new SerializedObject(portalGate);
                soGate.FindProperty("startDormant").boolValue = true;
                soGate.FindProperty("requireBothPlayers").boolValue = false;
                soGate.FindProperty("statusLabel").objectReferenceValue = null;
                soGate.ApplyModifiedPropertiesWithoutUndo();
                portalGate.SetDormantImmediate();
                EditorUtility.SetDirty(portalGate);
            }

            fragGo.transform.position = new Vector3(0f, 54.2f, 1357.5f);
            var fragComp = fragGo.GetComponent<ChapterPaperFragmentPickup>();
            if (fragComp != null)
            {
                fragComp.Configure("page_ch3", ChapterPortalBiome.AridCanyon_Ch3, portalGate, false, true, 4.6f, "Ambil Potongan Kertas");
                EditorUtility.SetDirty(fragComp);
            }

            // Move Twin Victory Seals just outside front Castle entrance (Z=1342.5) and open ShutterDoor!
            if (sealsGo != null && shutter != null)
            {
                var pPoly = sealsGo.transform.Find("VictorySeal_Poly");
                var pOlly = sealsGo.transform.Find("VictorySeal_Olly");
                if (pPoly != null) pPoly.position = new Vector3(-3.2f, 54.02f, 1342.5f);
                if (pOlly != null) pOlly.position = new Vector3( 3.2f, 54.02f, 1342.5f);

                var puzzle = sealsGo.GetComponent<SimpleSymbolPlatePuzzle>();
                if (puzzle != null)
                {
                    var soP = new SerializedObject(puzzle);
                    soP.FindProperty("targetBridge").objectReferenceValue = shutter;
                    soP.FindProperty("solvedLocalPosition").vector3Value = shutter.localPosition;
                    soP.FindProperty("solvedLocalEuler").vector3Value = shutter.localEulerAngles;
                    soP.FindProperty("useSolvedScale").boolValue = true;
                    soP.FindProperty("solvedLocalScale").vector3Value = new Vector3(1f, 1f, 0.04f);
                    soP.FindProperty("enableTargetColliderOnSolve").boolValue = false;
                    soP.FindProperty("disableTargetColliderOnSolve").boolValue = true;
                    soP.FindProperty("playHeavyDoorDropAudio").boolValue = true;
                    soP.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(puzzle);
                }
            }

            return true;
        }

        // =====================================================================
        // SHARED COLLIDER & UTILITY HELPERS
        // =====================================================================
        private static void AddCastleCourtyardColliders(Transform castleRoot, Transform shutterDoor)
        {
            if (shutterDoor != null)
            {
                var mf = shutterDoor.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var bc = shutterDoor.gameObject.GetComponent<BoxCollider>();
                    if (bc == null) bc = shutterDoor.gameObject.AddComponent<BoxCollider>();
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
            }

            // Remember FBX local axes under -90 X inside Castle Root:
            // Local Blender coords: X=[-8..+8], Y=-8 (Front Gate) .. +10 (Rear Keep), Z=up (0..16)!
            // Let's place clean BoxColliders in World/Root local space! First get the inner child or create wrapper at Root (before -90 X -> castleRoot.localScale scales them!)
            var oldCols = castleRoot.Find("Castle_CourtyardColliders");
            if (oldCols != null) UnityEngine.Object.DestroyImmediate(oldCols.gameObject);
            var colRoot = new GameObject("Castle_CourtyardColliders").transform;
            colRoot.SetParent(castleRoot, false);

            void AddWallCol(string n, Vector3 localPos, Vector3 size)
            {
                var g = new GameObject(n);
                g.transform.SetParent(colRoot, false);
                g.transform.localPosition = localPos;
                var c = g.AddComponent<BoxCollider>();
                c.size = size;
            }

            // Since Castle is rotated 180 deg on Y in Unity: Front Gate is local +Z = +8.0 (facing outside castle), Walls at X = ±7.4, Rear Wall at Z = -9.0
            AddWallCol("Col_FrontTower_L", new Vector3(-5.55f, 3.2f, 8.0f), new Vector3(3.6f, 6.4f, 2.8f));
            AddWallCol("Col_FrontTower_R", new Vector3( 5.55f, 3.2f, 8.0f), new Vector3(3.6f, 6.4f, 2.8f));
            AddWallCol("Col_FrontHeader",  new Vector3( 0.00f, 5.8f, 8.0f), new Vector3(8.2f, 1.8f, 1.6f));
            AddWallCol("Col_SideWall_L",   new Vector3(-7.40f, 3.0f, -0.5f), new Vector3(1.5f, 6.0f, 17.5f));
            AddWallCol("Col_SideWall_R",   new Vector3( 7.40f, 3.0f, -0.5f), new Vector3(1.5f, 6.0f, 17.5f));
            AddWallCol("Col_RearWall",     new Vector3( 0.00f, 3.5f, -9.2f), new Vector3(16.8f, 7.0f, 2.4f));
        }

        private static Transform FindDeep(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName || root.name.StartsWith(targetName)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void DestroyAllByName(string exactName)
        {
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                if (go != null && go.name == exactName)
                    UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static ParticleSystem CreateWaterPs(Transform parent, string name, Vector3 localPos, Vector3 velocity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = new Color(0.28f, 0.84f, 0.98f, 0.88f);
            main.gravityModifier = 0.75f;
            main.maxParticles = 80;
            var em = ps.emission;
            em.rateOverTime = 36f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = velocity.x;
            vel.y = velocity.y;
            vel.z = velocity.z;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                if (s != null)
                {
                    var m = new Material(s);
                    m.color = new Color(0.32f, 0.86f, 1.0f, 0.85f);
                    psr.sharedMaterial = m;
                }
            }
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private static void EnsureParentFolder(string assetPath)
        {
            string dir = System.IO.Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir)) return;
            string[] parts = dir.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static Material EnsureSolidLitMat(string path, Color col)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                EnsureParentFolder(path);
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material EnsureUnlitColorMat(string path, Color col)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                EnsureParentFolder(path);
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
#endif
