#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using TMPro;
using Chapter1.Common;
using Chapter1.GlassBridge;
using Chapter1.StudyMonument;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;
using PolyAndOlly.Puzzle;
using PolyAndOlly.VFX;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Membangun 3 Stage Puzzle Capsule Roller-Coaster 3D secara terpisah dari Zona Adventure (Workflow Modular Ch.1):
    /// - Stage_Puzzle_01_CapsuleCoaster (Z=280..690)
    /// - Stage_Puzzle_02_CapsuleCoaster (Z=1010..1430)
    /// - Stage_Puzzle_03_DualQACoaster  (Z=1760..2330)
    /// </summary>
    public static class Chapter2SnowPuzzleStageBuilder
    {
        private const string CapsuleBangunRuangPrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section_BangunRuang.prefab";
        private const string StudyCirclePrefabPath = "Assets/Assets/Prefabs/StudyMonument/PhaseStudyCircle_System.prefab";
        private const string Materi1Path = "Assets/Assets/Prefabs/materi/materi_bangun_ruang1.png";
        private const string Materi2Path = "Assets/Assets/Prefabs/materi/materi_bangun_ruang2.png";

        public const float DZ_FASE1 = 210f; // Stage 1: Z = 490 .. 900
        public const float DZ_FASE2 = 340f; // Stage 2: Z = 1350 .. 1770
        public const float DZ_FASE3 = 480f; // Stage 3: Z = 2240 .. 2810

        public static readonly Vector3[] Fase1CoasterWaypoints =
        {
            new Vector3(18f, 0.4f, 280f + DZ_FASE1), new Vector3(18f, 0.4f, 300f + DZ_FASE1),
            new Vector3(48f, 10.5f, 355f + DZ_FASE1), new Vector3(-10f, 1.8f, 420f + DZ_FASE1), new Vector3(40f, 16.5f, 490f + DZ_FASE1),
            new Vector3(4f, 2.8f, 560f + DZ_FASE1), new Vector3(32f, 11.0f, 622f + DZ_FASE1),
            new Vector3(20f, 0.4f, 672f + DZ_FASE1), new Vector3(20f, 0.4f, 690f + DZ_FASE1),
        };

        public static readonly Vector3[] Fase2CoasterWaypoints =
        {
            new Vector3(58f, 0.4f, 1010f + DZ_FASE2), new Vector3(58f, 0.4f, 1030f + DZ_FASE2),
            new Vector3(90f, 17.5f, 1085f + DZ_FASE2), new Vector3(24f, -0.6f, 1150f + DZ_FASE2), new Vector3(84f, 14.0f, 1218f + DZ_FASE2),
            new Vector3(32f, 2.5f, 1290f + DZ_FASE2), new Vector3(76f, 12.0f, 1358f + DZ_FASE2),
            new Vector3(60f, 0.4f, 1410f + DZ_FASE2), new Vector3(60f, 0.4f, 1430f + DZ_FASE2),
        };

        public static readonly Vector3[] Fase3CenterWaypoints =
        {
            new Vector3(92f, 0.4f, 1760f + DZ_FASE3), new Vector3(92f, 0.4f, 1780f + DZ_FASE3),
            new Vector3(56f, 12.5f, 1848f + DZ_FASE3), new Vector3(124f, 2.5f, 1922f + DZ_FASE3), new Vector3(62f, 21.5f, 2000f + DZ_FASE3),
            new Vector3(118f, 4.0f, 2080f + DZ_FASE3), new Vector3(72f, 16.0f, 2162f + DZ_FASE3), new Vector3(112f, 5.5f, 2238f + DZ_FASE3),
            new Vector3(92f, 1.4f, 2308f + DZ_FASE3), new Vector3(92f, 1.4f, 2330f + DZ_FASE3),
        };

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Rebuild Puzzle Stages Only (01..03)", priority = 21)]
        public static void RebuildAllPuzzleStagesMenu()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var tpl = ExtractCapsuleRideTemplates();
            BuildAllPuzzleStages(palette, tpl.pod, tpl.gate, tpl.btn);
            if (tpl.tempHolder != null) UnityEngine.Object.DestroyImmediate(tpl.tempHolder);
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        public static (GameObject pod, GameObject gate, GameObject btn, GameObject tempHolder) ExtractCapsuleRideTemplates()
        {
            var holder = new GameObject("__Ch2TemplatesTemp__");
            holder.SetActive(false);

            GameObject podTemplate = null, gateTemplate = null, btnTemplate = null;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CapsuleBangunRuangPrefabPath);
            GameObject srcRoot = null;
            bool instantiated = false;

            if (prefab != null)
            {
                srcRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instantiated = true;
            }
            else
            {
                srcRoot = GameObject.Find("Stage_Puzzle_01_CapsuleCoaster");
                if (srcRoot == null) srcRoot = GameObject.Find("Capsule_Ride_Section");
            }

            if (srcRoot != null)
            {
                var foundPod = srcRoot.GetComponentInChildren<CapsulePodVehicle>(true);
                if (foundPod != null) { podTemplate = UnityEngine.Object.Instantiate(foundPod.gameObject, holder.transform); podTemplate.name = "Template_Capsule_Pod"; }
                var foundGate = srcRoot.GetComponentInChildren<RotatingBarrierGate>(true);
                if (foundGate != null) { gateTemplate = UnityEngine.Object.Instantiate(foundGate.gameObject, holder.transform); gateTemplate.name = "Template_Barrier_Gate"; }
                var foundBtn = srcRoot.GetComponentInChildren<ShapePressureButton>(true);
                if (foundBtn != null) { btnTemplate = UnityEngine.Object.Instantiate(foundBtn.gameObject, holder.transform); btnTemplate.name = "Template_Shape_Button"; }
                if (instantiated) UnityEngine.Object.DestroyImmediate(srcRoot);
            }
            return (podTemplate, gateTemplate, btnTemplate, holder);
        }

        public static void BuildAllPuzzleStages(
            Dictionary<string, Material> palette, GameObject templatePod, GameObject templateGate, GameObject templateBtn)
        {
            DestroyExisting("Stage_Puzzle_01_CapsuleCoaster");
            DestroyExisting("Stage_Puzzle_02_CapsuleCoaster");
            DestroyExisting("Stage_Puzzle_03_DualQACoaster");

            var (podF1, cpF1Start, _) = BuildStage1(palette, templatePod, templateGate, templateBtn);
            var (podF2, cpF2Start, _) = BuildStage2(palette, templatePod, templateGate, templateBtn);
            var (pod3A, pod3B, cpF3Start, _) = BuildStage3(palette, templatePod);

            SetupStudyCircles(cpF1Start, podF1, cpF2Start, podF2, cpF3Start, pod3A, pod3B);
        }

        private static (CapsulePodVehicle pod, SimpleCheckpoint cpStart, SimpleCheckpoint cpEnd) BuildStage1(
            Dictionary<string, Material> palette, GameObject templatePod, GameObject templateGate, GameObject templateBtn)
        {
            var root = new GameObject("Stage_Puzzle_01_CapsuleCoaster");
            var track = SetupTrack(root.transform, "Curved_Capsule_Track_F1", Fase1CoasterWaypoints, new Color(0.45f, 0.90f, 1.0f));

            // Widened Station Platforms separating Pod/Track center (X=18/20) from Right Button Console Wing (Y=0.48 top avoids SnowDeck/IcePatch/Pier Z-fighting!)
            var startPlat = CreateStationPlatform(root.transform, "Start_Station_Platform", new Vector3(22.5f, 0.48f, 279f + DZ_FASE1), new Vector3(32f, 0.50f, 22f), palette);
            var endPlat = CreateStationPlatform(root.transform, "End_Station_Platform", new Vector3(24.0f, 0.48f, 691f + DZ_FASE1), new Vector3(32f, 0.50f, 22f), palette);

            var cpStart = CreateCheckpoint(startPlat.transform, "Checkpoint_2_Fase1Start", 2,
                new Vector3(-4.5f, 0f, -2.5f), new Vector3(-2.6f, 0.4f, 0f), new Vector3(2.6f, 0.4f, 0f));
            var cpEnd = CreateCheckpoint(endPlat.transform, "Checkpoint_3_Fase1End", 3,
                new Vector3(-4.0f, 0f, 3.5f), new Vector3(-2.6f, 0.4f, 0f), new Vector3(2.6f, 0.4f, 0f));

            var shapes = new[] { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung };
            // Button spacing = 4.3m center-to-center (width 2.6m, hold radius 1.45m) -> X = 24.5, 28.8, 33.1 on Right Console Wing
            var btnsStart = SetupStationButtons(startPlat.transform, shapes,
                new[] { new Vector3(2.0f, 0f, 2.5f), new Vector3(6.3f, 0f, 2.5f), new Vector3(10.6f, 0f, 2.5f) }, templateBtn, palette);
            var btnsEnd = SetupStationButtons(endPlat.transform, shapes,
                new[] { new Vector3(2.5f, 0f, -1.5f), new Vector3(6.8f, 0f, -1.5f), new Vector3(11.1f, 0f, -1.5f) }, templateBtn, palette);

            float[] gateDists = { 65f, 130f, 195f, 260f, 325f, 390f };
            var rows = SetupCoasterGateRows(root.transform, track, gateDists, templateGate);
            var pod = SpawnPod(root.transform, "Capsule_Pod_Fase1", track, cpStart, templatePod, 1, palette);

            // Pod crystal headlight + subterranean cavern glow lights so 3D shape gates shine clearly inside Ch2_IceCavern_Coaster1
            var headLightGo = new GameObject("Pod_Headlight");
            headLightGo.transform.SetParent(pod.transform, false);
            headLightGo.transform.localPosition = new Vector3(0f, 1.35f, 1.45f);
            headLightGo.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            var spot = headLightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.55f, 0.94f, 1.0f);
            spot.range = 42f;
            spot.spotAngle = 68f;
            spot.intensity = 14f;
            spot.shadows = LightShadows.None;

            for (int i = 0; i < 10; i++)
            {
                float t = 0.08f + (i / 9f) * 0.84f;
                Vector3 lp = track.GetPointOnTrack(t, 1f, out _) + Vector3.up * 9.5f;
                var lGo = new GameObject($"Coaster1_CavernLight_{i + 1}");
                lGo.transform.SetParent(root.transform, false);
                lGo.transform.position = lp;
                var pl = lGo.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = (i % 2 == 0) ? new Color(0.32f, 0.88f, 1.0f) : new Color(1.0f, 0.72f, 0.34f);
                pl.range = 38f;
                pl.intensity = 9.5f;
                pl.shadows = LightShadows.None;
            }

            var coop = root.AddComponent<CapsuleRideCoopManager>();
            ConfigureCoopManager(coop, pod, rows, shapes.ToList(),
                new List<BangunRuangType>(),
                btnsStart, btnsEnd);
            return (pod, cpStart, cpEnd);
        }

        private static (CapsulePodVehicle pod, SimpleCheckpoint cpStart, SimpleCheckpoint cpEnd) BuildStage2(
            Dictionary<string, Material> palette, GameObject templatePod, GameObject templateGate, GameObject templateBtn)
        {
            var root = new GameObject("Stage_Puzzle_02_CapsuleCoaster");
            var track = SetupTrack(root.transform, "Curved_Capsule_Track_F2", Fase2CoasterWaypoints, new Color(1.0f, 0.72f, 0.24f));

            var startPlat = CreateStationPlatform(root.transform, "Start_Station_Platform", new Vector3(58f, 0.4f, 1010f + DZ_FASE2), new Vector3(18f, 0.4f, 18f), palette);
            var endPlat = CreateStationPlatform(root.transform, "End_Station_Platform", new Vector3(60f, 0.4f, 1430f + DZ_FASE2), new Vector3(20f, 0.4f, 18f), palette);

            var cpStart = CreateCheckpoint(startPlat.transform, "Checkpoint_5_Fase2Start", 5, Vector3.zero, new Vector3(-2.5f, 0.4f, -3.5f), new Vector3(2.5f, 0.4f, -3.5f));
            var cpEnd = CreateCheckpoint(endPlat.transform, "Checkpoint_6_Fase2End", 6, Vector3.zero, new Vector3(-2.5f, 0.4f, 0f), new Vector3(2.5f, 0.4f, 0f));

            var shapes = new[] { BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas };
            var btnsStart = SetupStationButtons(startPlat.transform, shapes, new[] { new Vector3(-3.0f, 0f, 0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(3.0f, 0f, 0.5f) }, templateBtn, palette);
            var btnsEnd = SetupStationButtons(endPlat.transform, shapes, new[] { new Vector3(-3.0f, 0f, 0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(3.0f, 0f, 0.5f) }, templateBtn, palette);

            float[] gateDists = { 68f, 136f, 204f, 272f, 340f, 408f };
            var rows = SetupCoasterGateRows(root.transform, track, gateDists, templateGate);
            var pod = SpawnPod(root.transform, "Capsule_Pod_Fase2", track, cpStart, templatePod, 1, palette);

            var coop = root.AddComponent<CapsuleRideCoopManager>();
            ConfigureCoopManager(coop, pod, rows, shapes.ToList(),
                new List<BangunRuangType>(),
                btnsStart, btnsEnd);
            return (pod, cpStart, cpEnd);
        }

        private static (CapsulePodVehicle podA, CapsulePodVehicle podB, SimpleCheckpoint cpStart, SimpleCheckpoint cpEnd) BuildStage3(
            Dictionary<string, Material> palette, GameObject templatePod)
        {
            var root = new GameObject("Stage_Puzzle_03_DualQACoaster");
            Vector3[] wpsA = Fase3CenterWaypoints.Select(p => p + new Vector3(-5.5f, 0f, 0f)).ToArray();
            Vector3[] wpsB = Fase3CenterWaypoints.Select(p => p + new Vector3(5.5f, 0f, 0f)).ToArray();

            var trackA = SetupTrack(root.transform, "Track_Fase3_PlayerA", wpsA, new Color(0.45f, 0.90f, 1.0f));
            var trackB = SetupTrack(root.transform, "Track_Fase3_PlayerB", wpsB, new Color(1.0f, 0.72f, 0.24f));

            var startPlat = CreateStationPlatform(root.transform, "Fase3_Start_Platform", new Vector3(92f, 0.4f, 1760f + DZ_FASE3), new Vector3(24f, 0.4f, 18f), palette);
            var finalPlat = CreateStationPlatform(root.transform, "Final_Station_Platform", new Vector3(92f, 1.4f, 2330f + DZ_FASE3), new Vector3(24f, 0.4f, 22f), palette);

            var cpStart = CreateCheckpoint(startPlat.transform, "Checkpoint_8_Fase3Start", 8, Vector3.zero, new Vector3(-3.0f, 0.4f, -3.5f), new Vector3(3.0f, 0.4f, -3.5f));
            var cpEnd = CreateCheckpoint(finalPlat.transform, "Checkpoint_9_Fase3End", 9, new Vector3(0f, 0.4f, 2f), new Vector3(-3.0f, 0.4f, -2f), new Vector3(3.0f, 0.4f, -2f));

            var podA = SpawnPod(root.transform, "Capsule_Pod_Fase3_A", trackA, cpStart, templatePod, 1, palette);
            var podB = SpawnPod(root.transform, "Capsule_Pod_Fase3_B", trackB, cpStart, templatePod, 1, palette);

            LinkPartnerPods(podA, podB);
            LinkPartnerPods(podB, podA);

            float[] qaDists = { 74f, 148f, 222f, 296f, 370f, 444f, 518f, 592f };
            float lenA = Mathf.Max(1f, trackA.TotalLength);
            var qaRows = new List<Fase2RowConfig>();

            for (int r = 0; r < qaDists.Length; r++)
            {
                float t = Mathf.Clamp01(qaDists[r] / lenA);
                bool aQ = (r % 2 == 0);
                var cfg = new Fase2RowConfig { rowName = $"Baris {r + 1}", isPlayerAQuestion = aQ };
                var rowBox = new GameObject($"QA_Baris{r + 1}");
                rowBox.transform.SetParent(root.transform, false);

                if (aQ)
                {
                    var (q0, q1, q2) = BuildQuestionGateRow(rowBox.transform, trackA, t, r + 1, "TrackA", podA);
                    var holo = BuildAnswerPanelGate(rowBox.transform, trackB, t, r + 1, "TrackB", podB, palette);
                    cfg.targetLane0 = q0; cfg.targetLane1 = q1; cfg.targetLane2 = q2;
                    cfg.unifiedAnswerGate = holo; cfg.answerLane0 = holo; cfg.answerLane1 = holo; cfg.answerLane2 = holo;
                }
                else
                {
                    var (q0, q1, q2) = BuildQuestionGateRow(rowBox.transform, trackB, t, r + 1, "TrackB", podB);
                    var holo = BuildAnswerPanelGate(rowBox.transform, trackA, t, r + 1, "TrackA", podA, palette);
                    cfg.targetLane0 = q0; cfg.targetLane1 = q1; cfg.targetLane2 = q2;
                    cfg.unifiedAnswerGate = holo; cfg.answerLane0 = holo; cfg.answerLane1 = holo; cfg.answerLane2 = holo;
                }
                qaRows.Add(cfg);
            }

            var mgrGO = new GameObject("Fase3_QA_Coop_Manager");
            mgrGO.transform.SetParent(root.transform, false);
            var mgr = mgrGO.AddComponent<Fase2QACoopManager>();

            var so = new SerializedObject(mgr);
            so.FindProperty("podPlayerA").objectReferenceValue = podA;
            so.FindProperty("podPlayerB").objectReferenceValue = podB;
            so.FindProperty("stationBCheckpoint").objectReferenceValue = cpStart;
            so.FindProperty("stationCCheckpoint").objectReferenceValue = cpEnd;
            so.FindProperty("autoTransitionOnArrival").boolValue = false;

            var rowsProp = so.FindProperty("rows");
            rowsProp.ClearArray();
            for (int i = 0; i < qaRows.Count; i++)
            {
                rowsProp.InsertArrayElementAtIndex(i);
                var el = rowsProp.GetArrayElementAtIndex(i);
                var c = qaRows[i];
                el.FindPropertyRelative("rowName").stringValue = c.rowName;
                el.FindPropertyRelative("isPlayerAQuestion").boolValue = c.isPlayerAQuestion;
                el.FindPropertyRelative("targetLane0").objectReferenceValue = c.targetLane0;
                el.FindPropertyRelative("targetLane1").objectReferenceValue = c.targetLane1;
                el.FindPropertyRelative("targetLane2").objectReferenceValue = c.targetLane2;
                el.FindPropertyRelative("unifiedAnswerGate").objectReferenceValue = c.unifiedAnswerGate;
                el.FindPropertyRelative("answerLane0").objectReferenceValue = c.answerLane0;
                el.FindPropertyRelative("answerLane1").objectReferenceValue = c.answerLane1;
                el.FindPropertyRelative("answerLane2").objectReferenceValue = c.answerLane2;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            mgr.RandomizeAllRows();
            mgr.WirePodsToAnswerGates();
            mgr.ApplyVanishSettingsToAllGates();
            return (podA, podB, cpStart, cpEnd);
        }

        private static void SetupStudyCircles(
            SimpleCheckpoint cpFase1Start, CapsulePodVehicle podFase1,
            SimpleCheckpoint cpFase2Start, CapsulePodVehicle podFase2,
            SimpleCheckpoint cpFase3Start, CapsulePodVehicle pod3A, CapsulePodVehicle pod3B)
        {
            Sprite s1 = AssetDatabase.LoadAssetAtPath<Sprite>(Materi1Path);
            Sprite s2 = AssetDatabase.LoadAssetAtPath<Sprite>(Materi2Path);
            var studyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StudyCirclePrefabPath);
            if (studyPrefab == null) studyPrefab = Chapter2RevisiStudyAndSinglePodSetup.CreateOrUpdateStudyCirclePrefab();

            AttachStudyCircleToPhase(cpFase1Start.transform.parent, studyPrefab, "PhaseStudyCircle_Fase1",
                new Vector3(18f, 0.52f, 272.2f + DZ_FASE1), 0, "Materi_Fase1", "MATERI BANGUN RUANG: KUBUS, BALOK, TABUNG", s1, podFase1);
            AttachStudyCircleToPhase(cpFase2Start.transform.parent, studyPrefab, "PhaseStudyCircle_Fase2",
                new Vector3(58f, 0.48f, 1346.8f), 1, "Materi_Fase2", "MATERI BANGUN RUANG: BOLA, KERUCUT, LIMAS SEGI EMPAT", s2, podFase2);
            AttachStudyCircleToPhase(cpFase3Start.transform.parent, studyPrefab, "PhaseStudyCircle_Fase3",
                new Vector3(92f, 0.45f, 1755.5f + DZ_FASE3), 2, "Materi_Fase3", "EVALUASI MATERI BANGUN RUANG", s2, pod3A, pod3B);
        }

        private static void AttachStudyCircleToPhase(
            Transform parent, GameObject studyPrefab, string name, Vector3 worldPos, int phaseIdx, string id, string title, Sprite sprite,
            params CapsulePodVehicle[] pods)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(studyPrefab, parent);
            go.name = name;
            go.transform.position = worldPos;

            Chapter2RevisiStudyAndSinglePodSetup.ApplyChapter1DesignToStudyCircle(go);

            var ctrl = go.GetComponent<PhaseCheckpointGateController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("phaseIndex").intValue = phaseIdx;
            var mp = so.FindProperty("materiFase");
            mp.FindPropertyRelative("idMateri").stringValue = id;
            mp.FindPropertyRelative("judulMateri").stringValue = title;
            mp.FindPropertyRelative("jumlahHalaman").intValue = 1;
            var pages = mp.FindPropertyRelative("gambarHalaman");
            pages.ClearArray();
            if (sprite != null)
            {
                pages.InsertArrayElementAtIndex(0);
                pages.GetArrayElementAtIndex(0).objectReferenceValue = sprite;
            }
            var lp = so.FindProperty("lockedCapsules");
            lp.ClearArray();
            foreach (var pod in pods)
            {
                if (pod == null) continue;
                lp.InsertArrayElementAtIndex(lp.arraySize);
                lp.GetArrayElementAtIndex(lp.arraySize - 1).objectReferenceValue = pod;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            int missingSpreads = 0;
            TearawayMateriUnityIntegrator.ApplyChapter2GateMaterial(ctrl, ref missingSpreads);

            foreach (var pod in pods)
            {
                if (pod == null) continue;
                var sp = new SerializedObject(pod);
                sp.FindProperty("requiredStudyGate").objectReferenceValue = ctrl;
                sp.ApplyModifiedPropertiesWithoutUndo();
                pod.SetLocked(true, "Materi Belum Dibaca");
            }
        }

        private static CurvedPathTrack SetupTrack(Transform parent, string name, Vector3[] waypoints, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var track = go.AddComponent<CurvedPathTrack>();
            var so = new SerializedObject(track);
            so.FindProperty("laneOffsetDistance").floatValue = 2.5f;
            so.FindProperty("bakeResolution").intValue = 240;
            so.FindProperty("showVisualTrackLines").boolValue = false;
            so.FindProperty("trackColor").colorValue = col;

            var wpProp = so.FindProperty("waypoints");
            wpProp.ClearArray();
            for (int i = 0; i < waypoints.Length; i++)
            {
                var wp = new GameObject($"Waypoint_{i}").transform;
                wp.SetParent(go.transform, false);
                wp.position = waypoints[i];
                wpProp.InsertArrayElementAtIndex(i);
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wp;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            track.BakePath();
            track.EnsureVisualTrackLines();
            return track;
        }

        private static GameObject CreateStationPlatform(Transform parent, string name, Vector3 pos, Vector3 scale, Dictionary<string, Material> palette)
        {
            var plat = new GameObject(name);
            plat.transform.SetParent(parent, false);
            plat.transform.position = pos;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Platform_Floor";
            floor.transform.SetParent(plat.transform, false);
            floor.transform.localPosition = new Vector3(0f, -scale.y * 0.5f, 0f);
            floor.transform.localScale = scale;
            floor.GetComponent<Renderer>().sharedMaterial = palette["Mat_Ch2_WinterWood"];
            return plat;
        }

        private static SimpleCheckpoint CreateCheckpoint(Transform parent, string name, int index, Vector3 localPos, Vector3 p1Pos, Vector3 p2Pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(12f, 4f, 6f);

            var sp1 = new GameObject("Spawn_P1").transform; sp1.SetParent(go.transform, false); sp1.localPosition = p1Pos;
            var sp2 = new GameObject("Spawn_P2").transform; sp2.SetParent(go.transform, false); sp2.localPosition = p2Pos;

            var cp = go.AddComponent<SimpleCheckpoint>();
            var so = new SerializedObject(cp);
            so.FindProperty("checkpointIndex").intValue = index;
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = sp1;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = sp2;
            so.ApplyModifiedPropertiesWithoutUndo();
            return cp;
        }

        private static CapsulePodVehicle SpawnPod(
            Transform parent, string name, CurvedPathTrack track, SimpleCheckpoint cp, GameObject templatePod, int lane, Dictionary<string, Material> palette)
        {
            if (templatePod == null) Debug.LogError($"[Chapter2SnowPuzzleStageBuilder] templatePod is NULL for {name}!");
            GameObject go = templatePod != null ? UnityEngine.Object.Instantiate(templatePod, parent) : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.name = name;
            go.SetActive(true);
            var pod = Chapter2SnowObstaclesTool.GetOrAdd<CapsulePodVehicle>(go);

            Vector3 startPos = track.GetPointOnTrack(0f, (float)lane, out Vector3 fwd);
            go.transform.position = startPos;
            if (fwd != Vector3.zero) go.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            pod.SetTrack(track);
            var so = new SerializedObject(pod);
            so.FindProperty("track").objectReferenceValue = track;
            so.FindProperty("stationCheckpoint").objectReferenceValue = cp;
            so.FindProperty("initialStartLane").intValue = lane;
            so.FindProperty("allowManualDismount").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            pod.InitialStartLane = lane;
            pod.AllowManualDismount = false;
            pod.SetStationAnchor(startPos, go.transform.rotation, 0f);

            ApplyMinecartVisualToPod(pod, palette);
            return pod;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Upgrade Capsule Pods to Minecart (In-Place)", priority = 28)]
        public static void UpgradeCapsulePodsToMinecartInPlaceMenu()
        {
            int count = UpgradeCapsulePodsToMinecartInPlace();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Chapter2SnowPuzzleStageBuilder] Upgraded {count} Capsule_Pod_Fase* objects to Minecart in-place.");
        }

        public static int UpgradeCapsulePodsToMinecartInPlace()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var pods = UnityEngine.Object.FindObjectsByType<CapsulePodVehicle>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int updated = 0;
            foreach (var pod in pods)
            {
                if (pod == null) continue;
                if (ApplyMinecartVisualToPod(pod, palette))
                    updated++;
            }
            return updated;
        }

        private static bool ApplyMinecartVisualToPod(CapsulePodVehicle pod, Dictionary<string, Material> palette)
        {
            if (pod == null) return false;

            string[] legacyVisualNames = { "Pod_Body", "Pod_Canopy", "Thruster_Left", "Thruster_Right", "Wing_Left", "Wing_Right", "MinecartVisual" };
            foreach (var ln in legacyVisualNames)
            {
                var old = pod.transform.Find(ln);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            var minecart = Chapter2SnowObstaclesTool.InstantiateSnowProp(
                "Ch2_CapsuleMinecart", pod.transform, "MinecartVisual",
                Vector3.zero, Quaternion.identity, true, palette);
            if (minecart == null) return false;

            minecart.transform.localPosition = Vector3.zero;
            minecart.transform.localRotation = Quaternion.identity;
            minecart.transform.localScale = Vector3.one;

            foreach (var col in minecart.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            var seat = pod.transform.Find("SeatPoint");
            if (seat != null)
            {
                seat.localPosition = new Vector3(0f, 0.42f, -0.05f);
                seat.localRotation = Quaternion.identity;
                var pso = new SerializedObject(pod);
                pso.FindProperty("seatPoint").objectReferenceValue = seat;
                pso.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(pod);
            return true;
        }

        private static void LinkPartnerPods(CapsulePodVehicle pod, CapsulePodVehicle partner)
        {
            pod.WaitForPartner = true;
            pod.PartnerVehicle = partner;
            var so = new SerializedObject(pod);
            so.FindProperty("waitForPartner").boolValue = true;
            so.FindProperty("partnerVehicle").objectReferenceValue = partner;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static List<ShapePressureButton> SetupStationButtons(
            Transform platform, BangunRuangType[] shapes, Vector3[] positions, GameObject templateBtn, Dictionary<string, Material> palette)
        {
            var list = new List<ShapePressureButton>();
            for (int i = 0; i < shapes.Length; i++)
            {
                var btnGO = templateBtn != null ? UnityEngine.Object.Instantiate(templateBtn, platform) : new GameObject($"Button_{shapes[i]}");
                btnGO.transform.SetParent(platform, false);
                btnGO.name = $"Button_{shapes[i]}";
                btnGO.SetActive(true);
                btnGO.transform.localPosition = positions[i];
                btnGO.transform.localRotation = Quaternion.identity;

                var btn = Chapter2SnowObstaclesTool.GetOrAdd<ShapePressureButton>(btnGO);
                var col = Chapter2SnowObstaclesTool.GetOrAdd<BoxCollider>(btnGO);
                col.isTrigger = true;
                col.size = new Vector3(2.5f, 1.8f, 2.5f);

                Color c = BangunRuangMetadata.GetTemplateColor(shapes[i]);
                var so = new SerializedObject(btn);
                so.FindProperty("useBangunRuang").boolValue = true;
                so.FindProperty("bangunRuangType").enumValueIndex = (int)shapes[i];
                so.FindProperty("idleShapeColor").colorValue = c;
                so.FindProperty("allowStepActivation").boolValue = true;
                so.FindProperty("activationMode").enumValueIndex = (int)ButtonActivationMode.StepOrWalk;
                so.ApplyModifiedPropertiesWithoutUndo();
                btn.SetBangunRuang(shapes[i]);
                btn.ShowWorldUI = false;
                btn.RefreshFloorTileLabel();

                var litSh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                foreach (var mr in btnGO.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr.gameObject.name.Contains("Cap"))
                    {
                        var capMat = new Material(litSh);
                        capMat.color = c;
                        if (capMat.HasProperty("_BaseColor")) capMat.SetColor("_BaseColor", c);
                        mr.sharedMaterial = capMat;
                    }
                    else if (mr.gameObject.name.Contains("Base") || mr.gameObject.name.Contains("Floor"))
                    {
                        mr.sharedMaterial = palette["Mat_Ch2_IndigoCliff"];
                    }
                }
                EditorUtility.SetDirty(btn);
                list.Add(btn);
            }
            return list;
        }

        private static List<GateRowData> SetupCoasterGateRows(
            Transform parent, CurvedPathTrack track, float[] distances, GameObject templateGate)
        {
            var result = new List<GateRowData>();
            float totalLen = Mathf.Max(1f, track.TotalLength);
            for (int r = 0; r < distances.Length; r++)
            {
                float t = Mathf.Clamp01(distances[r] / totalLen);
                var row = new GateRowData { rowName = $"Row {r + 1}" };
                for (int lane = 0; lane < 3; lane++)
                {
                    var gateGO = templateGate != null ? UnityEngine.Object.Instantiate(templateGate, parent) : new GameObject($"Gate_Row{r + 1}_Lane{lane}");
                    gateGO.transform.SetParent(parent, false);
                    gateGO.name = $"Gate_Row{r + 1}_Lane{lane}";
                    gateGO.SetActive(true);
                    Vector3 pos = track.GetPointOnTrack(t, lane, out Vector3 fwd);
                    gateGO.transform.position = pos;
                    if (fwd != Vector3.zero) gateGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                    var gate = Chapter2SnowObstaclesTool.GetOrAdd<RotatingBarrierGate>(gateGO);
                    var so = new SerializedObject(gate);
                    so.FindProperty("onLane").intValue = lane;
                    so.FindProperty("useBangunRuang").boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    if (lane == 0) row.lane0Gate = gate;
                    else if (lane == 1) row.lane1Gate = gate;
                    else row.lane2Gate = gate;
                }
                result.Add(row);
            }
            return result;
        }

        private static void ConfigureCoopManager(
            CapsuleRideCoopManager coop, CapsulePodVehicle pod1, List<GateRowData> rows,
            List<BangunRuangType> allowed, List<BangunRuangType> distractors,
            List<ShapePressureButton> t1Btns, List<ShapePressureButton> t2Btns)
        {
            var so = new SerializedObject(coop);
            so.FindProperty("pod1").objectReferenceValue = pod1;
            so.FindProperty("pod2").objectReferenceValue = null;
            so.FindProperty("useRandomizedGateRows").boolValue = true;
            so.FindProperty("restrictAllLanesToAllowedShapes").boolValue = true;
            so.FindProperty("useDynamicLists").boolValue = true;

            void SetEnumList(string propName, List<BangunRuangType> items)
            {
                var p = so.FindProperty(propName);
                p.ClearArray();
                for (int i = 0; i < items.Count; i++) { p.InsertArrayElementAtIndex(i); p.GetArrayElementAtIndex(i).enumValueIndex = (int)items[i]; }
            }
            SetEnumList("allowedButtonShapes", allowed);
            SetEnumList("distractorShapes", distractors);

            var rp = so.FindProperty("gateRows");
            rp.ClearArray();
            for (int i = 0; i < rows.Count; i++)
            {
                rp.InsertArrayElementAtIndex(i);
                var e = rp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("rowName").stringValue = rows[i].rowName;
                e.FindPropertyRelative("lane0Gate").objectReferenceValue = rows[i].lane0Gate;
                e.FindPropertyRelative("lane1Gate").objectReferenceValue = rows[i].lane1Gate;
                e.FindPropertyRelative("lane2Gate").objectReferenceValue = rows[i].lane2Gate;
            }

            void SetBtnList(string propName, List<ShapePressureButton> btns)
            {
                var p = so.FindProperty(propName);
                p.ClearArray();
                for (int i = 0; i < btns.Count; i++) { p.InsertArrayElementAtIndex(i); p.GetArrayElementAtIndex(i).objectReferenceValue = btns[i]; }
            }
            SetBtnList("trip1Buttons", t1Btns);
            SetBtnList("trip2Buttons", t2Btns);
            so.ApplyModifiedPropertiesWithoutUndo();
            coop.ResolveReferences();
            coop.InitializePhase1();
        }

        private static (Fase2TargetGate, Fase2TargetGate, Fase2TargetGate) BuildQuestionGateRow(
            Transform parent, CurvedPathTrack track, float t, int rowIdx, string side, CapsulePodVehicle pod)
        {
            var rowGO = new GameObject($"QuestionGate_Row{rowIdx}_{side}");
            rowGO.transform.SetParent(parent, false);
            Vector3 c = track.GetPointOnTrack(t, 1f, out Vector3 fwd);
            rowGO.transform.position = c;
            rowGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            Fase2TargetGate BuildLane(int lane, BangunRuangType defShape)
            {
                var g = new GameObject($"TargetGate_Lane{lane}");
                g.transform.SetParent(rowGO.transform, false);
                g.transform.position = track.GetPointOnTrack(t, lane, out Vector3 lf) + Vector3.up * 1.6f;
                g.transform.rotation = Quaternion.LookRotation(lf, Vector3.up);
                var box = g.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(2.4f, 2.6f, 2.0f);
                var holder = new GameObject("Model_BangunRuang").transform;
                holder.SetParent(g.transform, false);
                var tg = g.AddComponent<Fase2TargetGate>();
                var so = new SerializedObject(tg);
                so.FindProperty("onLane").intValue = lane;
                so.FindProperty("shapeType").enumValueIndex = (int)defShape;
                so.FindProperty("modelHolder").objectReferenceValue = holder;
                so.FindProperty("approachDistance").floatValue = 18f;
                so.FindProperty("hologramTransitionDuration").floatValue = 0.5f;
                so.FindProperty("targetPod").objectReferenceValue = pod;
                so.ApplyModifiedPropertiesWithoutUndo();
                tg.Configure(defShape, false, lane);
                return tg;
            }
            return (BuildLane(0, BangunRuangType.Kubus), BuildLane(1, BangunRuangType.Bola), BuildLane(2, BangunRuangType.Limas));
        }

        private static Fase2AnswerGate BuildAnswerPanelGate(
            Transform parent, CurvedPathTrack track, float t, int rowIdx, string side, CapsulePodVehicle pod, Dictionary<string, Material> palette)
        {
            var rowGO = new GameObject($"AnswerGate_Row{rowIdx}_{side}");
            rowGO.transform.SetParent(parent, false);
            Vector3 c = track.GetPointOnTrack(t, 1f, out Vector3 fwd);
            rowGO.transform.position = c;
            rowGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            var panel = new GameObject($"Hologram_AnswerPanel_Row{rowIdx}");
            panel.transform.SetParent(rowGO.transform, false);
            var ag = panel.AddComponent<Fase2AnswerGate>();

            UpgradeSingleAnswerPanel(ag, palette);

            var so = new SerializedObject(ag);
            so.FindProperty("onLane").intValue = 1;
            so.FindProperty("targetPod").objectReferenceValue = pod;
            so.ApplyModifiedPropertiesWithoutUndo();
            ag.SetAnswer(BangunRuangType.Kubus, 1);
            return ag;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Upgrade AnswerPanels to Ice Barrier Fracture (In-Place)", priority = 26)]
        public static void UpgradeAnswerPanelsInPlaceMenu()
        {
            int count = UpgradeAnswerPanelsInPlace();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Chapter2SnowPuzzleStageBuilder] Upgraded {count} Fase2AnswerGate panels in-place.");
        }

        public static int UpgradeAnswerPanelsInPlace()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var gates = UnityEngine.Object.FindObjectsByType<Fase2AnswerGate>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int updated = 0;
            foreach (var ag in gates)
            {
                if (ag == null) continue;
                if (UpgradeSingleAnswerPanel(ag, palette))
                    updated++;
            }
            return updated;
        }

        private static bool UpgradeSingleAnswerPanel(Fase2AnswerGate ag, Dictionary<string, Material> palette)
        {
            if (ag == null) return false;
            var panel = ag.gameObject;
            var oldMf = panel.GetComponent<MeshFilter>();
            var oldMr = panel.GetComponent<MeshRenderer>();
            bool wasLegacyCube = (oldMf != null || oldMr != null);
            if (wasLegacyCube)
            {
                panel.transform.localPosition = new Vector3(0f, 1.30f, 0f);
                panel.transform.localRotation = Quaternion.identity;
                panel.transform.localScale = Vector3.one;
                if (oldMf != null) UnityEngine.Object.DestroyImmediate(oldMf);
                if (oldMr != null) UnityEngine.Object.DestroyImmediate(oldMr);
            }

            var box = panel.GetComponent<BoxCollider>() ?? panel.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(7.6f, 2.6f, 1.1f);

            var oldIntact = panel.transform.Find("IceAnswerBarrierVisual");
            Vector3 visLocalPos = oldIntact != null ? oldIntact.localPosition : Vector3.zero;
            Quaternion visLocalRot = oldIntact != null ? oldIntact.localRotation : Quaternion.identity;
            Vector3 visLocalScale = oldIntact != null ? oldIntact.localScale : Vector3.one;
            if (oldIntact != null) UnityEngine.Object.DestroyImmediate(oldIntact.gameObject);

            var oldShards = panel.transform.Find("FracturedAnswerShards");
            Vector3 shLocalPos = oldShards != null ? oldShards.localPosition : Vector3.zero;
            Quaternion shLocalRot = oldShards != null ? oldShards.localRotation : Quaternion.identity;
            Vector3 shLocalScale = oldShards != null ? oldShards.localScale : Vector3.one;
            if (oldShards != null) UnityEngine.Object.DestroyImmediate(oldShards.gameObject);

            var intactVisual = Chapter2SnowObstaclesTool.InstantiateSnowProp(
                "Ch2_IceAnswerBarrier", panel.transform, "IceAnswerBarrierVisual",
                Vector3.zero, Quaternion.identity, true, palette);
            if (intactVisual == null) return false;
            intactVisual.transform.localPosition = visLocalPos;
            intactVisual.transform.localRotation = visLocalRot;
            intactVisual.transform.localScale = visLocalScale;

            var intactRenderer = intactVisual.GetComponentInChildren<Renderer>(true);

            var fracturedRoot = Chapter2SnowObstaclesTool.InstantiateSnowProp(
                "Ch2_IceAnswerBarrier_Fractured", panel.transform, "FracturedAnswerShards",
                Vector3.zero, Quaternion.identity, true, palette);
            if (fracturedRoot == null) return false;
            fracturedRoot.transform.localPosition = shLocalPos;
            fracturedRoot.transform.localRotation = shLocalRot;
            fracturedRoot.transform.localScale = shLocalScale;

            var ctrl = panel.GetComponent<IceBoulderFractureController>() ?? panel.AddComponent<IceBoulderFractureController>();
            ctrl.Configure(intactVisual, fracturedRoot);
            ctrl.SetCrackTiming(0.02f, 0.06f);

            Transform txtT = panel.transform.Find("AnswerText_TMP");
            GameObject txtGO = txtT != null ? txtT.gameObject : new GameObject("AnswerText_TMP");
            if (txtT == null) txtGO.transform.SetParent(panel.transform, false);
            txtGO.transform.localPosition = new Vector3(0f, 0f, -0.62f);
            txtGO.transform.localRotation = Quaternion.identity;
            txtGO.transform.localScale = Vector3.one;

            var tmp = txtGO.GetComponent<TextMeshPro>() ?? txtGO.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 3.5f;
            tmp.fontSizeMax = 10.5f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            var rt = tmp.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(6.8f, 1.8f);

            ag.ConfigureFracture(ctrl, intactVisual, intactRenderer, tmp, box);
            EditorUtility.SetDirty(ag);
            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(tmp);
            return true;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Fix Fase 1-3 Curriculum & StudyCircle2 (In-Place)", priority = 27)]
        public static void FixFase1To3CurriculumInPlaceMenu()
        {
            string report = FixFase1To3CurriculumInPlace();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Chapter2SnowPuzzleStageBuilder] {report}");
        }

        public static string FixFase1To3CurriculumInPlace()
        {
            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var litSh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            int btnsUpdated = 0;

            void FixStageButtonsAndGates(string stageName, BangunRuangType[] allowed)
            {
                var stage = GameObject.Find(stageName);
                if (stage == null) return;

                foreach (var btn in stage.GetComponentsInChildren<ShapePressureButton>(true))
                {
                    BangunRuangType shape = btn.BangunRuangType;
                    foreach (var s in allowed)
                    {
                        if (btn.gameObject.name.IndexOf(s.ToString(), StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            shape = s;
                            break;
                        }
                    }

                    Color c = BangunRuangMetadata.GetTemplateColor(shape);
                    var bso = new SerializedObject(btn);
                    bso.FindProperty("useBangunRuang").boolValue = true;
                    bso.FindProperty("bangunRuangType").enumValueIndex = (int)shape;
                    bso.FindProperty("idleShapeColor").colorValue = c;
                    bso.FindProperty("allowStepActivation").boolValue = true;
                    bso.FindProperty("activationMode").enumValueIndex = (int)ButtonActivationMode.StepOrWalk;
                    bso.ApplyModifiedPropertiesWithoutUndo();

                    btn.SetBangunRuang(shape);
                    btn.ShowWorldUI = false;
                    btn.RefreshFloorTileLabel();

                    foreach (var mr in btn.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.gameObject.name.Contains("Cap"))
                        {
                            var capMat = new Material(litSh);
                            capMat.color = c;
                            if (capMat.HasProperty("_BaseColor")) capMat.SetColor("_BaseColor", c);
                            mr.sharedMaterial = capMat;
                        }
                        else if (mr.gameObject.name.Contains("Base") || mr.gameObject.name.Contains("Floor"))
                        {
                            mr.sharedMaterial = palette["Mat_Ch2_IndigoCliff"];
                        }
                    }
                    EditorUtility.SetDirty(btn);
                    btnsUpdated++;
                }

                var coop = stage.GetComponent<CapsuleRideCoopManager>();
                if (coop != null)
                {
                    var cso = new SerializedObject(coop);
                    cso.FindProperty("useRandomizedGateRows").boolValue = true;
                    cso.FindProperty("restrictAllLanesToAllowedShapes").boolValue = true;
                    cso.FindProperty("useDynamicLists").boolValue = true;
                    var abProp = cso.FindProperty("allowedButtonShapes");
                    abProp.ClearArray();
                    for (int i = 0; i < allowed.Length; i++)
                    {
                        abProp.InsertArrayElementAtIndex(i);
                        abProp.GetArrayElementAtIndex(i).enumValueIndex = (int)allowed[i];
                    }
                    cso.FindProperty("distractorShapes").ClearArray();
                    cso.ApplyModifiedPropertiesWithoutUndo();
                    coop.RestrictAllLanesToAllowedShapes = true;
                    coop.ResolveReferences();
                    coop.InitializePhase1();
                    EditorUtility.SetDirty(coop);
                }
            }

            FixStageButtonsAndGates("Stage_Puzzle_01_CapsuleCoaster", new[]
            {
                BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung
            });
            FixStageButtonsAndGates("Stage_Puzzle_02_CapsuleCoaster", new[]
            {
                BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas
            });

            int missingSpreads = 0;
            // Ensure PhaseStudyCircle_Fase1 stays wired to Materi_Fase1 + Capsule_Pod_Fase1
            var sc1Go = GameObject.Find("Stage_Puzzle_01_CapsuleCoaster/Start_Station_Platform/PhaseStudyCircle_Fase1");
            if (sc1Go != null)
            {
                var sc1 = sc1Go.GetComponent<PhaseCheckpointGateController>();
                TearawayMateriUnityIntegrator.ApplyChapter2GateMaterial(sc1, ref missingSpreads);
                EditorUtility.SetDirty(sc1);
            }

            // Ensure PhaseStudyCircle_Fase2 exists on Stage_Puzzle_02 Start_Station_Platform and gates Capsule_Pod_Fase2
            bool createdStudy2 = false;
            var s2 = GameObject.Find("Stage_Puzzle_02_CapsuleCoaster");
            if (s2 != null)
            {
                var startPlat2 = s2.transform.Find("Start_Station_Platform");
                var pod2 = GameObject.Find("Stage_Puzzle_02_CapsuleCoaster/Capsule_Pod_Fase2")?.GetComponent<CapsulePodVehicle>();
                var sc2T = startPlat2 != null ? startPlat2.Find("PhaseStudyCircle_Fase2") : null;
                GameObject sc2Go = sc2T != null ? sc2T.gameObject : null;
                if (sc2Go == null && startPlat2 != null)
                {
                    var studyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StudyCirclePrefabPath);
                    if (studyPrefab == null) studyPrefab = Chapter2RevisiStudyAndSinglePodSetup.CreateOrUpdateStudyCirclePrefab();
                    sc2Go = (GameObject)PrefabUtility.InstantiatePrefab(studyPrefab, startPlat2);
                    sc2Go.name = "PhaseStudyCircle_Fase2";
                    sc2Go.transform.localPosition = new Vector3(0f, 0.08f, -3.2f);
                    sc2Go.transform.localRotation = Quaternion.identity;
                    sc2Go.transform.localScale = Vector3.one;
                    Chapter2RevisiStudyAndSinglePodSetup.ApplyChapter1DesignToStudyCircle(sc2Go);
                    createdStudy2 = true;
                }

                if (sc2Go != null)
                {
                    var sc2 = sc2Go.GetComponent<PhaseCheckpointGateController>();
                    var sso = new SerializedObject(sc2);
                    sso.FindProperty("phaseIndex").intValue = 1;
                    var mp = sso.FindProperty("materiFase");
                    mp.FindPropertyRelative("idMateri").stringValue = "Materi_Fase2";
                    mp.FindPropertyRelative("judulMateri").stringValue = "MATERI BANGUN RUANG: BOLA, KERUCUT, LIMAS SEGI EMPAT";
                    var lp = sso.FindProperty("lockedCapsules");
                    lp.ClearArray();
                    if (pod2 != null)
                    {
                        lp.InsertArrayElementAtIndex(0);
                        lp.GetArrayElementAtIndex(0).objectReferenceValue = pod2;
                    }
                    sso.ApplyModifiedPropertiesWithoutUndo();
                    TearawayMateriUnityIntegrator.ApplyChapter2GateMaterial(sc2, ref missingSpreads);
                    EditorUtility.SetDirty(sc2);

                    if (pod2 != null)
                    {
                        var pso = new SerializedObject(pod2);
                        pso.FindProperty("requiredStudyGate").objectReferenceValue = sc2;
                        pso.ApplyModifiedPropertiesWithoutUndo();
                        pod2.RequiredStudyGate = sc2;
                        pod2.SetLocked(true, "Materi Belum Dibaca");
                        EditorUtility.SetDirty(pod2);
                    }
                }
            }

            // Ensure PhaseStudyCircle_Fase3 uses Evaluasi (phaseIndex=2, Materi_Fase3, all 6 spreads) without moving transform
            var sc3Go = GameObject.Find("Stage_Puzzle_03_DualQACoaster/Fase3_Start_Platform/PhaseStudyCircle_Fase3");
            if (sc3Go != null)
            {
                var sc3 = sc3Go.GetComponent<PhaseCheckpointGateController>();
                var sso3 = new SerializedObject(sc3);
                sso3.FindProperty("phaseIndex").intValue = 2;
                var mp3 = sso3.FindProperty("materiFase");
                mp3.FindPropertyRelative("idMateri").stringValue = "Materi_Fase3";
                mp3.FindPropertyRelative("judulMateri").stringValue = "EVALUASI MATERI BANGUN RUANG";
                sso3.ApplyModifiedPropertiesWithoutUndo();
                TearawayMateriUnityIntegrator.ApplyChapter2GateMaterial(sc3, ref missingSpreads);
                EditorUtility.SetDirty(sc3);
            }

            // Refresh Stage 3 AnswerPanels text (e.g. Limas -> LIMAS SEGI EMPAT) without moving anything
            foreach (var ag in UnityEngine.Object.FindObjectsByType<Fase2AnswerGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (ag != null) { ag.UpdateVisualAppearance(); EditorUtility.SetDirty(ag); }
            }

            return $"ButtonsUpdated={btnsUpdated}, CreatedStudyCircle2={createdStudy2}, MissingSpreads={missingSpreads}";
        }

        private static void DestroyExisting(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
#endif
