#if UNITY_EDITOR
using System.Collections.Generic;
using Chapter1.Common;
using Chapter4.AreaPerimeter;
using Chapter5.Ending;
using Chapter5.SurfaceVolume;
using Chapter5.VacuumFinale;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Menggabungkan Fase 3 dari Chapter 5 (Menara Kincir Utama Tabung + Kabel Daya + Mesin Vacuum + Pohon Raksasa + Ending)
    /// ke dalam SC_Chapter4-Revisi.unity sebagai Fase 4 sehingga petualangan berakhir utuh dalam 4 Chapter.
    /// </summary>
    public static class Chapter4And5MergeTool
    {
        private const string Ch4ScenePath = "Assets/Scenes/SC_Chapter4-Revisi.unity";
        private const string Ch5ScenePath = "Assets/Scenes/SC_Chapter5-Revisi.unity";
        private const string Ch4MatDir = "Assets/Assets/Materials/Chapter4Revisi";

        // Translasi kaku agar Island_3_TabungSilo (132, top Y=2.4, Z=-14..+28) tepat menyambung utara Island_Phase3 (Z=161) lewat jembatan 14m (Z=161..175)
        private static readonly Vector3 Ch5Phase3ToCh4Delta = new Vector3(-132.0f, -2.40f, 189.0f);

        [MenuItem("Tools/Poly & Olly/Chapter 4 + 5 Merge/Gabungkan Fase 3 Ch5 ke Fase 4 Ch4 (Non-Destruktif)", priority = 40)]
        public static string MergeChapter5Phase3IntoChapter4()
        {
            string s1 = Step1_CleanupAndBuildBridge();
            Step2a_OpenCh5Additive();
            string s2 = Step2b_MoveAndCloseCh5();
            string s3 = Step3_FinishMergeAndWire();
            return $"{s1} | {s2} | {s3}";
        }

        public static string Step1_CleanupAndBuildBridge()
        {
            Scene ch4Scene = EditorSceneManager.GetActiveScene();
            if (!ch4Scene.IsValid() || ch4Scene.path != Ch4ScenePath)
            {
                ch4Scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            }

            int cleanedPortals = 0;
            foreach (var root in ch4Scene.GetRootGameObjects())
            {
                if (root != null && root.name == "Portal_To_SC_Chapter5-Revisi")
                {
                    Object.DestroyImmediate(root);
                    cleanedPortals++;
                }
            }

            int removedUi = 0;
            bool keptUi = false;
            foreach (var root in ch4Scene.GetRootGameObjects())
            {
                if (root != null && root.name == "GeometricShapeInspectorUI")
                {
                    if (!keptUi) keptUi = true;
                    else { Object.DestroyImmediate(root); removedUi++; }
                }
            }

            foreach (string oldName in new[]
            {
                "Tunnel_To_SC_Chapter5-Revisi",
                "Bridge_3to4_Gated",
                "Bridge_3to4_Barrier",
                "Island_Phase4",
                "Island_Phase4_GiantTree",
                "Chalkboard_Phase4",
                "PaperGrid_Phase4",
                "Plot_Phase4_CylinderSilo",
                "Finale_Vacuum_And_GiantTree",
                "Checkpoint_3_Phase4",
                "NPC_Surya_4",
                "Phase_4_Manager"
            })
            {
                var oldGo = GameObject.Find(oldName);
                if (oldGo != null) Object.DestroyImmediate(oldGo);
            }

            GameObject worldRoot = GameObject.Find("Chapter4_World_Root") ?? new GameObject("Chapter4_World_Root");
            if (GameObject.Find("Chapter4_Managers") == null) new GameObject("Chapter4_Managers");

            var waterLake = worldRoot.transform.Find("WaterLake_Visual");
            if (waterLake != null)
            {
                waterLake.position = new Vector3(0f, -2.2f, 130f);
                waterLake.localScale = new Vector3(160f, 1f, 160f);
                EditorUtility.SetDirty(waterLake.gameObject);
            }

            var killZone = GameObject.Find("SafetyKillZone");
            if (killZone != null)
            {
                killZone.transform.position = new Vector3(0f, -5.5f, 130f);
                var kzCol = killZone.GetComponent<BoxCollider>();
                if (kzCol != null)
                {
                    kzCol.center = Vector3.zero;
                    kzCol.size = new Vector3(240f, 4f, 340f);
                }
                EditorUtility.SetDirty(killZone);
            }

            Material warmWood = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_WarmWood.mat");
            Material darkWood = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_DarkWood.mat");
            Material orangeMat = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_GuideOrange.mat");

            BuildPermanentBridge3To4(worldRoot.transform, new Vector3(0f, -0.05f, 168.0f), 14.0f, warmWood, darkWood);
            BuildGatedBridgeBarrier(worldRoot.transform, new Vector3(0f, 0f, 161.0f), warmWood, darkWood, orangeMat);
            EditorSceneManager.MarkSceneDirty(ch4Scene);
            return $"[Step1] Portals={cleanedPortals}, DupUI={removedUi}";
        }

        public static string Step2a_OpenCh5Additive()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).path == Ch5ScenePath)
                    return "[Step2a] Ch5 already open additive";
            }
            EditorSceneManager.OpenScene(Ch5ScenePath, OpenSceneMode.Additive);
            return "[Step2a] Opened Ch5 additive";
        }

        public static string Step2b_MoveAndCloseCh5()
        {
            Scene ch4Scene = SceneManager.GetSceneByPath(Ch4ScenePath);
            Scene ch5Scene = SceneManager.GetSceneByPath(Ch5ScenePath);
            if (!ch4Scene.IsValid() || !ch5Scene.IsValid()) return "[Step2b] Missing Ch4/Ch5 scene";

            GameObject worldRoot = GameObject.Find("Chapter4_World_Root");
            GameObject managersRoot = GameObject.Find("Chapter4_Managers");

            GameObject FindInCh5(string objName)
            {
                foreach (var r in ch5Scene.GetRootGameObjects())
                {
                    if (r.name == objName) return r;
                    foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                    {
                        if (t != null && t.name == objName) return t.gameObject;
                    }
                }
                return null;
            }

            var transferMap = new List<(string srcName, string newName, Transform targetParent, bool translateByDelta)>
            {
                ("Island_3_TabungSilo", "Island_Phase4", worldRoot.transform, true),
                ("Island_4_GiantTree", "Island_Phase4_GiantTree", worldRoot.transform, true),
                ("Chalkboard_Phase3", "Chalkboard_Phase4", worldRoot.transform, true),
                ("PaperGrid_Phase3", "PaperGrid_Phase4", worldRoot.transform, true),
                ("Plot_Phase3_CylinderSilo", "Plot_Phase4_CylinderSilo", worldRoot.transform, true),
                ("Finale_Vacuum_And_GiantTree", "Finale_Vacuum_And_GiantTree", worldRoot.transform, false),
                ("Checkpoint_2_Phase3", "Checkpoint_3_Phase4", null, false),
                ("NPC_Surya_3", "NPC_Surya_4", null, true),
                ("Phase_3_Manager", "Phase_4_Manager", managersRoot.transform, false),
            };

            int count = 0;
            foreach (var spec in transferMap)
            {
                GameObject src = FindInCh5(spec.srcName);
                if (src == null) continue;
                src.transform.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(src, ch4Scene);
                src.name = spec.newName;
                if (spec.targetParent != null) src.transform.SetParent(spec.targetParent, true);
                if (spec.translateByDelta) src.transform.position += Ch5Phase3ToCh4Delta;
                EditorUtility.SetDirty(src);
                count++;
            }

            EditorSceneManager.CloseScene(ch5Scene, true);
            SceneManager.SetActiveScene(ch4Scene);
            EditorSceneManager.MarkSceneDirty(ch4Scene);
            return $"[Step2b] Moved={count}";
        }

        public static string Step3_FinishMergeAndWire()
        {
            Scene ch4Scene = EditorSceneManager.GetActiveScene();
            Material meadowGrass = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_MeadowGrass.mat");
            Material meadowRim = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_MeadowRim.mat");

            GameObject finGo = GameObject.Find("Finale_Vacuum_And_GiantTree");
            if (finGo != null)
            {
                for (int i = 0; i < finGo.transform.childCount; i++)
                {
                    Transform ch = finGo.transform.GetChild(i);
                    ch.position += Ch5Phase3ToCh4Delta;
                }

                var cable = finGo.GetComponentInChildren<Chapter5VacuumPowerCable>(true);
                if (cable != null)
                {
                    var soCable = new SerializedObject(cable);
                    var wps = soCable.FindProperty("worldWaypoints");
                    if (wps != null)
                    {
                        for (int i = 0; i < wps.arraySize; i++)
                            wps.GetArrayElementAtIndex(i).vector3Value += Ch5Phase3ToCh4Delta;
                    }
                    soCable.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(cable);
                }

                var vm = finGo.GetComponent<VictoryEndingManager>();
                if (vm != null)
                {
                    var soVm = new SerializedObject(vm);
                    var recap = soVm.FindProperty("victoryRecapBody");
                    if (recap != null)
                    {
                        recap.stringValue =
                            "• Chapter 1: Jembatan Kaca & Pengenalan Bangun Datar\n" +
                            "• Chapter 2: Wahana Kapsul & Bangun Ruang 3D\n" +
                            "• Chapter 3: Jaring-Jaring Bangun Ruang & Ngarai Gurun\n" +
                            "• Chapter 4: Keliling, Luas, Menara Kincir Tabung, & Klimaks Vacuum Pohon Raksasa";
                    }
                    var replayBtn = soVm.FindProperty("btnReplayChapter5");
                    if (replayBtn != null) replayBtn.stringValue = "Ulangi Chapter 4";
                    soVm.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(vm);
                }
            }

            foreach (string islName in new[] { "Island_Phase4", "Island_Phase4_GiantTree" })
            {
                GameObject islGo = GameObject.Find(islName);
                if (islGo == null) continue;
                Transform gTop = islGo.transform.Find("GrassTop");
                if (gTop != null && meadowGrass != null)
                {
                    var r = gTop.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial = meadowGrass;
                }
                Transform eRim = islGo.transform.Find("EarthRim");
                if (eRim != null && meadowRim != null)
                {
                    var r = eRim.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial = meadowRim;
                }
                EditorUtility.SetDirty(islGo);
            }

            SimpleCheckpoint cp4 = null;
            GameObject cp4Go = GameObject.Find("Checkpoint_3_Phase4");
            if (cp4Go != null)
            {
                cp4Go.transform.SetPositionAndRotation(new Vector3(0f, 0f, 178.5f), Quaternion.identity);
                cp4 = cp4Go.GetComponent<SimpleCheckpoint>();
                if (cp4 != null)
                {
                    var soCp = new SerializedObject(cp4);
                    soCp.FindProperty("checkpointIndex").intValue = 3;
                    soCp.FindProperty("isInitialCheckpoint").boolValue = false;
                    var sp1 = soCp.FindProperty("spawnPointPlayer1").objectReferenceValue as Transform;
                    var sp2 = soCp.FindProperty("spawnPointPlayer2").objectReferenceValue as Transform;
                    if (sp1 != null) sp1.position = new Vector3(-1.6f, 0.25f, 178.5f);
                    if (sp2 != null) sp2.position = new Vector3(1.6f, 0.25f, 178.5f);
                    soCp.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(cp4);
                }
            }

            Chapter5PhaseInstance p4Inst = null;
            GameObject p4Go = GameObject.Find("Phase_4_Manager");
            if (p4Go != null)
            {
                p4Inst = p4Go.GetComponent<Chapter5PhaseInstance>();
                if (p4Inst != null)
                {
                    var soP4 = new SerializedObject(p4Inst);
                    soP4.FindProperty("phaseIndex").intValue = 3;
                    soP4.FindProperty("islandTitle").stringValue = "Menara Kincir Utama (Fase 4)";
                    soP4.FindProperty("exitBridgeOrGate").objectReferenceValue = null;
                    soP4.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(p4Inst);
                }
            }

            GameObject npc4Go = GameObject.Find("NPC_Surya_4");
            if (npc4Go != null)
            {
                var tut4 = npc4Go.GetComponent<PolyAndOlly.UI.TutorialNpc>();
                if (tut4 != null)
                {
                    var soNpc = new SerializedObject(tut4);
                    soNpc.FindProperty("npcTitle").stringValue = "Pak Kepala Kincir Surya - Fase 4";
                    soNpc.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(tut4);
                }
            }

            GameObject bridgeBarrier = GameObject.Find("Bridge_3to4_Barrier");
            var ch4Ctrl = Object.FindFirstObjectByType<Chapter4PhaseController>(FindObjectsInactive.Include);
            if (ch4Ctrl != null)
            {
                var cable = finGo != null ? finGo.GetComponentInChildren<Chapter5VacuumPowerCable>(true) : null;
                var vac = finGo != null ? finGo.GetComponentInChildren<Chapter5VacuumController>(true) : null;
                var pages = finGo != null ? finGo.GetComponentInChildren<TheMissingPagesItem>(true) : null;
                var ending = finGo != null ? finGo.GetComponent<VictoryEndingManager>() : null;

                var soCtrl = new SerializedObject(ch4Ctrl);
                soCtrl.FindProperty("portalToChapter5").objectReferenceValue = null;
                soCtrl.FindProperty("tunnelLockBarrier").objectReferenceValue = bridgeBarrier;
                soCtrl.FindProperty("tunnelStatusText").objectReferenceValue = null;
                soCtrl.FindProperty("checkpointPhase4").objectReferenceValue = cp4;
                soCtrl.FindProperty("phase4Windmill").objectReferenceValue = p4Inst;
                soCtrl.FindProperty("vacuumPowerCable").objectReferenceValue = cable;
                soCtrl.FindProperty("vacuumController").objectReferenceValue = vac;
                soCtrl.FindProperty("missingPagesItem").objectReferenceValue = pages;
                soCtrl.FindProperty("victoryEndingManager").objectReferenceValue = ending;
                soCtrl.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ch4Ctrl);
            }

            var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool buildChanged = false;
            for (int i = buildScenes.Count - 1; i >= 0; i--)
            {
                if (buildScenes[i].path == Ch5ScenePath && buildScenes[i].enabled)
                {
                    buildScenes[i].enabled = false;
                    buildChanged = true;
                }
            }
            if (buildChanged) EditorBuildSettings.scenes = buildScenes.ToArray();

            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(ch4Scene);
            return "[Step3] Wired Phase 4 + Finale + BuildSettings cleanly!";
        }

        private static void BuildPermanentBridge3To4(Transform parent, Vector3 pos, float lengthZ, Material warmWood, Material darkWood)
        {
            GameObject bridge = new GameObject("Bridge_3to4_Gated");
            bridge.transform.SetParent(parent, false);
            bridge.transform.position = pos;

            int planks = 7;
            float spacing = lengthZ / planks;
            for (int i = 0; i < planks; i++)
            {
                float z = -lengthZ * 0.5f + (i + 0.5f) * spacing;
                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = $"Plank_{i}";
                plank.transform.SetParent(bridge.transform, false);
                plank.transform.localPosition = new Vector3(0f, 0f, z);
                plank.transform.localScale = new Vector3(5.6f, 0.24f, spacing * 0.90f);
                if (warmWood != null) plank.GetComponent<Renderer>().sharedMaterial = warmWood;
            }

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = $"Handrail_{(side < 0 ? "L" : "R")}";
                rail.transform.SetParent(bridge.transform, false);
                rail.transform.localPosition = new Vector3(side * 2.70f, 0.55f, 0f);
                rail.transform.localScale = new Vector3(0.16f, 0.14f, lengthZ);
                if (darkWood != null) rail.GetComponent<Renderer>().sharedMaterial = darkWood;

                for (int p = -1; p <= 1; p++)
                {
                    GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    post.name = $"Post_{(side < 0 ? "L" : "R")}_{p + 1}";
                    post.transform.SetParent(bridge.transform, false);
                    post.transform.localPosition = new Vector3(side * 2.70f, 0.30f, p * (lengthZ * 0.38f));
                    post.transform.localScale = new Vector3(0.20f, 0.65f, 0.20f);
                    if (darkWood != null) post.GetComponent<Renderer>().sharedMaterial = darkWood;
                }
            }
        }

        private static GameObject BuildGatedBridgeBarrier(Transform parent, Vector3 pos, Material warmWood, Material darkWood, Material orangeMat)
        {
            GameObject barrier = new GameObject("Bridge_3to4_Barrier");
            barrier.transform.SetParent(parent, false);
            barrier.transform.position = pos;

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = $"BarrierPost_{(side < 0 ? "L" : "R")}";
                post.transform.SetParent(barrier.transform, false);
                post.transform.localPosition = new Vector3(side * 2.82f, 1.25f, 0f);
                post.transform.localScale = new Vector3(0.26f, 2.50f, 0.26f);
                if (darkWood != null) post.GetComponent<Renderer>().sharedMaterial = darkWood;
            }

            foreach (var bar in new[] { ("BarrierCrossbar_Top", 1.82f), ("BarrierCrossbar_Low", 0.96f) })
            {
                GameObject cross = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cross.name = bar.Item1;
                cross.transform.SetParent(barrier.transform, false);
                cross.transform.localPosition = new Vector3(0f, bar.Item2, 0f);
                cross.transform.localScale = new Vector3(5.85f, 0.34f, 0.18f);
                if (warmWood != null) cross.GetComponent<Renderer>().sharedMaterial = warmWood;
            }

            for (int st = -2; st <= 2; st++)
            {
                GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = $"BarrierStripe_{st + 2}";
                stripe.transform.SetParent(barrier.transform, false);
                stripe.transform.localPosition = new Vector3(st * 1.08f, 1.82f, -0.10f);
                stripe.transform.localScale = new Vector3(0.32f, 0.36f, 0.04f);
                if (orangeMat != null) stripe.GetComponent<Renderer>().sharedMaterial = orangeMat;
                Object.DestroyImmediate(stripe.GetComponent<Collider>());
            }

            var barrierCollider = barrier.AddComponent<BoxCollider>();
            barrierCollider.center = new Vector3(0f, 1.35f, 0f);
            barrierCollider.size = new Vector3(5.65f, 2.70f, 0.45f);
            return barrier;
        }
    }
}
#endif
