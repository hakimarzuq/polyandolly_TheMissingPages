using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Chapter1.Common;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder Otomatis untuk Chapter 2 Revisi dengan Arsitektur 3 Fase Sempurna:
    /// - Fase 1 (Z: 78m -> 468m): Rel Tunggal 3-Lajur + 6 Deret Gate (jarak 60m ~ 8 detik) + Tombol Kubus, Balok, Tabung.
    /// - Fase 2 (Z: 474m -> 864m): Duplikat Rel Tunggal 3-Lajur + 6 Deret Gate (jarak 60m ~ 8 detik) + Tombol Balok, Kerucut, Limas.
    /// - Fase 3 (Z: 870m -> 1165m): Rel Ganda Q&A Bangun Ruang Melayang 4 Deret (jarak 60m ~ 8 detik) + Stasiun D Final.
    /// - Anti-Crash Randomize: Jika kapsul menabrak rintangan, seluruh gate diacak ulang dan tombol terhubung otomatis.
    /// - Bebas Torus: Seluruh fase sepenuhnya bebas Torus (digantikan Limas/bentuk lainnya).
    /// </summary>
    public static class Chapter2ThreePhasesBuilder
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";

        [MenuItem("Tools/Poly & Olly/Build Chapter 2 Revisi (3 Phases: 6 Gates, No Torus, 8s Spacing, Randomize on Crash)", priority = 17)]
        public static void BuildThreePhasesFromMenu()
        {
            BuildThreePhases();
        }

        public static void BuildThreePhases()
        {
            BuildPhase1();
            BuildPhase2();
            BuildPhase3();
            BuildKillZoneAndSave();
        }

        public static void EnsureSceneOpen()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        public static string BuildPhase1()
        {
            EnsureSceneOpen();
            Debug.Log("<color=cyan>[Chapter2ThreePhasesBuilder]</color> Membangun Fase 1...");

            var fase1GO = GameObject.Find("Capsule_Ride_Section");
            if (fase1GO == null)
            {
                fase1GO = new GameObject("Capsule_Ride_Section");
            }
            fase1GO.transform.position = Vector3.zero;
            fase1GO.transform.rotation = Quaternion.identity;

            var cp0Obj = GameObject.Find("Checkpoint_0_Start");
            var cp0 = cp0Obj != null ? cp0Obj.GetComponent<SimpleCheckpoint>() : null;
            var templateBtn = GetTemplateButton();
            var templateGate = GetTemplateGate();

            // 1A. Rel Kurva Fase 1 (Panjang ~390m)
            Vector3[] waypointsFase1 = new Vector3[]
            {
                new Vector3(18f, 0.4f, 78f),
                new Vector3(26f, 0.4f, 135f),
                new Vector3(12f, 0.4f, 195f),
                new Vector3(30f, 0.4f, 255f),
                new Vector3(14f, 0.4f, 315f),
                new Vector3(32f, 0.4f, 375f),
                new Vector3(20f, 0.4f, 435f),
                new Vector3(20f, 0.4f, 468f)
            };
            var trackFase1 = SetupTrack(fase1GO.transform, "Curved_Capsule_Track", waypointsFase1, Color.cyan);

            // 1B. Stasiun A (Start Platform Fase 1) di Z = 78m
            var startPlatFase1 = GetOrCreatePlatform(fase1GO.transform, "Start_Station_Platform", new Vector3(18f, 0f, 78f), new Vector3(16f, 0.4f, 16f));
            var btnsFase1Start = SetupButtons(
                startPlatFase1.transform,
                new[] { "Button_Kubus", "Button_Balok", "Button_Tabung" },
                new[] { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung },
                new[] { new Vector3(-3.2f, 0f, 0.5f), new Vector3(0.0f, 0f, 0.5f), new Vector3(3.2f, 0f, 0.5f) },
                templateBtn
            );

            // 1C. Stasiun B (End Platform Fase 1) di Z = 468m
            var endPlatFase1 = GetOrCreatePlatform(fase1GO.transform, "End_Station_Platform", new Vector3(20f, 0f, 468f), new Vector3(22f, 0.4f, 16f));
            var btnsFase1End = SetupButtons(
                endPlatFase1.transform,
                new[] { "Button_Kubus", "Button_Balok", "Button_Tabung" },
                new[] { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung },
                new[] { new Vector3(-3.2f, 0f, 0.5f), new Vector3(0.0f, 0f, 0.5f), new Vector3(3.2f, 0f, 0.5f) },
                templateBtn
            );

            // Checkpoint 1 (Stasiun B Kedatangan)
            var cp1 = SetupCheckpoint(endPlatFase1.transform, "Checkpoint_1_Fase1End", 1, new Vector3(0f, 0.5f, 0f));

            // 1D. 6 Deret Gerbang Fase 1 (Jarak 60m ~ 8 detik: 58m, 118m, 178m, 238m, 298m, 358m)
            float[] rowDistances = new float[] { 58f, 118f, 178f, 238f, 298f, 358f };
            var coopFase1 = fase1GO.GetComponent<CapsuleRideCoopManager>();
            if (coopFase1 == null) coopFase1 = fase1GO.AddComponent<CapsuleRideCoopManager>();
            var rowsFase1 = SetupGateRows(
                fase1GO.transform,
                trackFase1,
                rowDistances,
                templateGate
            );

            // Konfigurasi Coop Manager Fase 1
            ConfigureCoopManager(
                coopFase1,
                rowsFase1,
                new List<BangunRuangType> { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung },
                new List<BangunRuangType> { BangunRuangType.Kerucut, BangunRuangType.Limas, BangunRuangType.Prisma, BangunRuangType.Bola },
                btnsFase1Start,
                btnsFase1End
            );

            // Kapsul Pod Tunggal di Jalur Tengah (Lane 1) untuk Fase 1
            SetupSinglePod(fase1GO.transform, trackFase1, cp0, new Vector3(18.0f, 0.4f, 78f));

            Debug.Log("<color=lime>[Chapter2ThreePhasesBuilder]</color> Fase 1 Selesai dibangun!");
            return "Fase 1 OK";
        }

        public static string BuildPhase2()
        {
            EnsureSceneOpen();
            Debug.Log("<color=cyan>[Chapter2ThreePhasesBuilder]</color> Membangun Fase 2...");

            var existingFase2 = GameObject.Find("Capsule_Ride_Section_Fase2");
            if (existingFase2 != null) UnityEngine.Object.DestroyImmediate(existingFase2);

            var fase2GO = new GameObject("Capsule_Ride_Section_Fase2");
            fase2GO.transform.position = Vector3.zero;
            fase2GO.transform.rotation = Quaternion.identity;

            var cp1Obj = GameObject.Find("Checkpoint_1_Fase1End");
            var cp1 = cp1Obj != null ? cp1Obj.GetComponent<SimpleCheckpoint>() : null;
            var templateBtn = GetTemplateButton();
            var templateGate = GetTemplateGate();

            // 2A. Jembatan Penghubung Stasiun B (Antara Akhir Fase 1 dan Awal Fase 2)
            var stationFloorMat = GetOrCreateMaterial("Mat_Station_Floor_Clean", new Color(0.18f, 0.20f, 0.24f));
            var walkwayStasiunB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walkwayStasiunB.name = "StasiunB_Connecting_Floor";
            walkwayStasiunB.transform.SetParent(fase2GO.transform, false);
            walkwayStasiunB.transform.position = new Vector3(38.5f, -0.2f, 471.0f);
            walkwayStasiunB.transform.localScale = new Vector3(42.0f, 0.4f, 14.0f);
            walkwayStasiunB.GetComponent<Renderer>().sharedMaterial = stationFloorMat;

            // 2B. Rel Kurva Fase 2 (Panjang ~390m, Z: 474m -> 864m)
            Vector3[] waypointsFase2 = new Vector3[]
            {
                new Vector3(57f, 0.4f, 474f),
                new Vector3(65f, 0.4f, 531f),
                new Vector3(51f, 0.4f, 591f),
                new Vector3(69f, 0.4f, 651f),
                new Vector3(53f, 0.4f, 711f),
                new Vector3(71f, 0.4f, 771f),
                new Vector3(59f, 0.4f, 831f),
                new Vector3(59f, 0.4f, 864f)
            };
            var trackFase2 = SetupTrack(fase2GO.transform, "Curved_Capsule_Track", waypointsFase2, Color.yellow);

            // 2C. Stasiun B (Start Platform Fase 2) di Z = 474m
            var startPlatFase2 = GetOrCreatePlatform(fase2GO.transform, "Start_Station_Platform", new Vector3(57f, 0f, 474f), new Vector3(16f, 0.4f, 16f));
            var btnsFase2Start = SetupButtons(
                startPlatFase2.transform,
                new[] { "Button_Bola", "Button_Kerucut", "Button_Limas" },
                new[] { BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas },
                new[] { new Vector3(-2.45f, 0f, -3.0f), new Vector3(0.0f, 0f, -3.0f), new Vector3(2.45f, 0f, -3.0f) },
                templateBtn
            );

            // 2D. Stasiun C (End Platform Fase 2) di Z = 864m
            var endPlatFase2 = GetOrCreatePlatform(fase2GO.transform, "End_Station_Platform", new Vector3(59f, 0f, 864f), new Vector3(22f, 0.4f, 16f));
            var btnsFase2End = SetupButtons(
                endPlatFase2.transform,
                new[] { "Button_Bola", "Button_Kerucut", "Button_Limas" },
                new[] { BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas },
                new[] { new Vector3(-3.2f, 0f, 0.5f), new Vector3(0.0f, 0f, 0.5f), new Vector3(3.2f, 0f, 0.5f) },
                templateBtn
            );

            // Checkpoint 2 (Stasiun C Kedatangan)
            var cp2 = SetupCheckpoint(endPlatFase2.transform, "Checkpoint_2_Fase2End", 2, new Vector3(0f, 0.5f, 0f));

            // 2E. 6 Deret Gerbang Fase 2 (Jarak 60m ~ 8 detik: 58m, 118m, 178m, 238m, 298m, 358m)
            float[] rowDistances = new float[] { 58f, 118f, 178f, 238f, 298f, 358f };
            var coopFase2 = fase2GO.GetComponent<CapsuleRideCoopManager>();
            if (coopFase2 == null) coopFase2 = fase2GO.AddComponent<CapsuleRideCoopManager>();
            var rowsFase2 = SetupGateRows(
                fase2GO.transform,
                trackFase2,
                rowDistances,
                templateGate
            );

            // Konfigurasi Coop Manager Fase 2 (Tombol: Bola, Kerucut, Limas | Distractor: Kubus, Balok, Tabung, Prisma)
            ConfigureCoopManager(
                coopFase2,
                rowsFase2,
                new List<BangunRuangType> { BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas },
                new List<BangunRuangType> { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung, BangunRuangType.Prisma },
                btnsFase2Start,
                btnsFase2End
            );

            // Kapsul Pod Tunggal di Jalur Tengah (Lane 1) untuk Fase 2
            SetupSinglePod(fase2GO.transform, trackFase2, cp1, new Vector3(57.0f, 0.4f, 474f));

            Debug.Log("<color=lime>[Chapter2ThreePhasesBuilder]</color> Fase 2 Selesai dibangun!");
            return "Fase 2 OK";
        }

        public static string BuildPhase3()
        {
            EnsureSceneOpen();
            Debug.Log("<color=cyan>[Chapter2ThreePhasesBuilder]</color> Membangun Fase 3...");

            var existingFase3 = GameObject.Find("Capsule_Ride_Section_Fase3");
            if (existingFase3 != null) UnityEngine.Object.DestroyImmediate(existingFase3);

            var fase3Root = new GameObject("Capsule_Ride_Section_Fase3");
            fase3Root.transform.position = Vector3.zero;
            fase3Root.transform.rotation = Quaternion.identity;

            var cp2Obj = GameObject.Find("Checkpoint_2_Fase2End");
            var cp2 = cp2Obj != null ? cp2Obj.GetComponent<SimpleCheckpoint>() : null;
            var stationFloorMat = GetOrCreateMaterial("Mat_Station_Floor_Clean", new Color(0.18f, 0.20f, 0.24f));

            // 3A. Jembatan Penghubung Stasiun C ke Keberangkatan Fase 3
            var walkwayStasiunC = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walkwayStasiunC.name = "StasiunC_Connecting_Floor";
            walkwayStasiunC.transform.SetParent(fase3Root.transform, false);
            walkwayStasiunC.transform.position = new Vector3(75.5f, -0.2f, 867.0f);
            walkwayStasiunC.transform.localScale = new Vector3(38.0f, 0.4f, 14.0f);
            walkwayStasiunC.GetComponent<Renderer>().sharedMaterial = stationFloorMat;

            // Start Floor Fase 3
            var startPlatFase3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            startPlatFase3.name = "Fase3_Start_Platform";
            startPlatFase3.transform.SetParent(fase3Root.transform, false);
            startPlatFase3.transform.position = new Vector3(92.0f, -0.2f, 870.0f);
            startPlatFase3.transform.localScale = new Vector3(22.0f, 0.4f, 16.0f);
            startPlatFase3.GetComponent<Renderer>().sharedMaterial = stationFloorMat;

            // 3B. Rel Ganda Track A & B (Z: 870m -> 1405m, 8 Gerbang Q&A)
            var trackFase3A = SetupTrack(fase3Root.transform, "Track_Fase3_PlayerA", new Vector3[]
            {
                new Vector3(87f, 0.4f, 870f),
                new Vector3(81f, 0.4f, 930f),
                new Vector3(89f, 0.4f, 990f),
                new Vector3(81f, 0.4f, 1050f),
                new Vector3(89f, 0.4f, 1110f),
                new Vector3(81f, 0.4f, 1170f),
                new Vector3(89f, 0.4f, 1230f),
                new Vector3(81f, 0.4f, 1290f),
                new Vector3(89f, 0.4f, 1350f),
                new Vector3(87f, 0.4f, 1405f)
            }, Color.cyan);

            var trackFase3B = SetupTrack(fase3Root.transform, "Track_Fase3_PlayerB", new Vector3[]
            {
                new Vector3(97f, 0.4f, 870f),
                new Vector3(103f, 0.4f, 930f),
                new Vector3(95f, 0.4f, 990f),
                new Vector3(103f, 0.4f, 1050f),
                new Vector3(95f, 0.4f, 1110f),
                new Vector3(103f, 0.4f, 1170f),
                new Vector3(95f, 0.4f, 1230f),
                new Vector3(103f, 0.4f, 1290f),
                new Vector3(95f, 0.4f, 1350f),
                new Vector3(97f, 0.4f, 1405f)
            }, Color.yellow);

            // 3C. Kapsul Fase 3
            var podFase3A = BuildCapsulePod(fase3Root.transform, "Capsule_Pod_Fase3_A", trackFase3A, new Vector3(87f, 0.4f, 870f), cp2);
            var podFase3B = BuildCapsulePod(fase3Root.transform, "Capsule_Pod_Fase3_B", trackFase3B, new Vector3(97f, 0.4f, 870f), cp2);

            podFase3A.WaitForPartner = true;
            podFase3A.PartnerVehicle = podFase3B;
            var soPod3A = new SerializedObject(podFase3A);
            soPod3A.FindProperty("waitForPartner").boolValue = true;
            soPod3A.FindProperty("partnerVehicle").objectReferenceValue = podFase3B;
            soPod3A.ApplyModifiedProperties();

            podFase3B.WaitForPartner = true;
            podFase3B.PartnerVehicle = podFase3A;
            var soPod3B = new SerializedObject(podFase3B);
            soPod3B.FindProperty("waitForPartner").boolValue = true;
            soPod3B.FindProperty("partnerVehicle").objectReferenceValue = podFase3A;
            soPod3B.ApplyModifiedProperties();

            // 3D. Stasiun D Final di Z = 1405m
            var (finalPlat, cp3) = BuildFinalStationPlatform(fase3Root.transform, new Vector3(92f, 0f, 1405f));

            // 3E. 8 Deret Gerbang Q&A (Jarak 60m ~ 8 detik: Z = 930m, 990m, 1050m, 1110m, 1170m, 1230m, 1290m, 1350m)
            var rowsQA = new List<Fase2RowConfig>();
            float totalLenF3 = trackFase3A.TotalLength;
            float[] qaDistances = new float[] { 60f, 120f, 180f, 240f, 300f, 360f, 420f, 480f };
            string[] qaRowNames = new string[] { "Baris 1", "Baris 2", "Baris 3", "Baris 4", "Baris 5", "Baris 6", "Baris 7", "Baris 8" };
            bool[] isAQuestion = new bool[] { true, false, true, false, true, false, true, false };

            for (int r = 0; r < qaDistances.Length; r++)
            {
                float t = Mathf.Clamp01(qaDistances[r] / totalLenF3);
                var rowConfig = new Fase2RowConfig
                {
                    rowName = qaRowNames[r],
                    isPlayerAQuestion = isAQuestion[r]
                };

                var rowContainer = new GameObject($"QA_{qaRowNames[r].Replace(" ", "")}");
                rowContainer.transform.SetParent(fase3Root.transform, false);

                if (isAQuestion[r])
                {
                    var (q0, q1, q2) = BuildQuestionGateRow(rowContainer.transform, trackFase3A, t, r + 1, "TrackA", podFase3A);
                    var (unifiedAns, a0, a1, a2) = BuildAnswerGateRow(rowContainer.transform, trackFase3B, t, r + 1, "TrackB", podFase3B);

                    rowConfig.targetLane0 = q0;
                    rowConfig.targetLane1 = q1;
                    rowConfig.targetLane2 = q2;
                    rowConfig.unifiedAnswerGate = unifiedAns;
                    rowConfig.answerLane0 = a0;
                    rowConfig.answerLane1 = a1;
                    rowConfig.answerLane2 = a2;
                }
                else
                {
                    var (q0, q1, q2) = BuildQuestionGateRow(rowContainer.transform, trackFase3B, t, r + 1, "TrackB", podFase3B);
                    var (unifiedAns, a0, a1, a2) = BuildAnswerGateRow(rowContainer.transform, trackFase3A, t, r + 1, "TrackA", podFase3A);

                    rowConfig.targetLane0 = q0;
                    rowConfig.targetLane1 = q1;
                    rowConfig.targetLane2 = q2;
                    rowConfig.unifiedAnswerGate = unifiedAns;
                    rowConfig.answerLane0 = a0;
                    rowConfig.answerLane1 = a1;
                    rowConfig.answerLane2 = a2;
                }

                rowsQA.Add(rowConfig);
            }

            // Manager Q&A Fase 3
            var mgrGO = new GameObject("Fase3_QA_Coop_Manager");
            mgrGO.transform.SetParent(fase3Root.transform, false);
            var mgr = mgrGO.AddComponent<Fase2QACoopManager>();

            var soMgr = new SerializedObject(mgr);
            soMgr.FindProperty("podPlayerA").objectReferenceValue = podFase3A;
            soMgr.FindProperty("podPlayerB").objectReferenceValue = podFase3B;
            soMgr.FindProperty("stationBCheckpoint").objectReferenceValue = cp2;
            soMgr.FindProperty("stationCCheckpoint").objectReferenceValue = cp3;

            var rowsProp = soMgr.FindProperty("rows");
            rowsProp.ClearArray();
            for (int i = 0; i < rowsQA.Count; i++)
            {
                rowsProp.InsertArrayElementAtIndex(i);
                var elem = rowsProp.GetArrayElementAtIndex(i);
                var c = rowsQA[i];
                elem.FindPropertyRelative("rowName").stringValue = c.rowName;
                elem.FindPropertyRelative("isPlayerAQuestion").boolValue = c.isPlayerAQuestion;
                elem.FindPropertyRelative("targetLane0").objectReferenceValue = c.targetLane0;
                elem.FindPropertyRelative("targetLane1").objectReferenceValue = c.targetLane1;
                elem.FindPropertyRelative("targetLane2").objectReferenceValue = c.targetLane2;
                elem.FindPropertyRelative("unifiedAnswerGate").objectReferenceValue = c.unifiedAnswerGate;
                elem.FindPropertyRelative("answerLane0").objectReferenceValue = c.answerLane0;
                elem.FindPropertyRelative("answerLane1").objectReferenceValue = c.answerLane1;
                elem.FindPropertyRelative("answerLane2").objectReferenceValue = c.answerLane2;
            }
            soMgr.ApplyModifiedProperties();

            mgr.RandomizeAllRows();
            mgr.WirePodsToAnswerGates();
            mgr.ApplyVanishSettingsToAllGates();

            Debug.Log("<color=lime>[Chapter2ThreePhasesBuilder]</color> Fase 3 Selesai dibangun!");
            return "Fase 3 OK";
        }

        public static string BuildKillZoneAndSave()
        {
            EnsureSceneOpen();
            Debug.Log("<color=cyan>[Chapter2ThreePhasesBuilder]</color> Mengkonfigurasi SafetyKillZone dan Menyimpan Scene...");

            // Safety Kill Zone diperluas
            var killZone = GameObject.Find("SafetyKillZone");
            if (killZone != null)
            {
                killZone.transform.position = new Vector3(60.0f, -12.0f, 700.0f);
                var bc = killZone.GetComponent<BoxCollider>();
                if (bc != null)
                {
                    bc.center = Vector3.zero;
                    bc.size = new Vector3(500.0f, 10.0f, 1700.0f);
                }
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=lime><b>[Chapter2ThreePhasesBuilder] SUKSES BESAR! Seluruh 3 Fase Berhasil Dibangun dan Disimpan!</b></color>");
            return "KillZone and Save OK";
        }

        [MenuItem("Tools/Poly & Olly/Update Fase 2: Balok -> Bola (Preserve Transforms)", priority = 19)]
        public static string UpdateFase2BalokToBolaInPlace()
        {
            EnsureSceneOpen();
            Debug.Log("<color=cyan>[Chapter2ThreePhasesBuilder]</color> Mengganti Balok -> Bola di Fase 2 dengan preservasi penuh transform kustom...");

            var fase2GO = GameObject.Find("Capsule_Ride_Section_Fase2");
            if (fase2GO == null)
            {
                Debug.LogError("[Chapter2ThreePhasesBuilder] Capsule_Ride_Section_Fase2 tidak ditemukan!");
                return "Fase 2 not found";
            }

            var startPlat = fase2GO.transform.Find("Start_Station_Platform");
            var endPlat = fase2GO.transform.Find("End_Station_Platform");
            var coopFase2 = fase2GO.GetComponent<CapsuleRideCoopManager>();
            if (coopFase2 == null)
            {
                Debug.LogError("[Chapter2ThreePhasesBuilder] CapsuleRideCoopManager tidak ditemukan di Fase 2!");
                return "Coop manager not found";
            }

            // 1. Convert Start Platform Button
            if (startPlat != null)
            {
                ConvertButtonToShapeInPlace(startPlat, "Button_Balok", "Button_Bola", BangunRuangType.Bola);
            }

            // 2. Convert End Platform Button
            if (endPlat != null)
            {
                ConvertButtonToShapeInPlace(endPlat, "Button_Balok", "Button_Bola", BangunRuangType.Bola);
            }

            // Collect all 3 buttons on Start & End
            var btnsStart = new List<ShapePressureButton>();
            if (startPlat != null)
            {
                var bBola = startPlat.Find("Button_Bola")?.GetComponent<ShapePressureButton>();
                var bKerucut = startPlat.Find("Button_Kerucut")?.GetComponent<ShapePressureButton>();
                var bLimas = startPlat.Find("Button_Limas")?.GetComponent<ShapePressureButton>();
                if (bBola != null) btnsStart.Add(bBola);
                if (bKerucut != null) btnsStart.Add(bKerucut);
                if (bLimas != null) btnsStart.Add(bLimas);
            }

            var btnsEnd = new List<ShapePressureButton>();
            if (endPlat != null)
            {
                var bBola = endPlat.Find("Button_Bola")?.GetComponent<ShapePressureButton>();
                var bKerucut = endPlat.Find("Button_Kerucut")?.GetComponent<ShapePressureButton>();
                var bLimas = endPlat.Find("Button_Limas")?.GetComponent<ShapePressureButton>();
                if (bBola != null) btnsEnd.Add(bBola);
                if (bKerucut != null) btnsEnd.Add(bKerucut);
                if (bLimas != null) btnsEnd.Add(bLimas);
            }

            // 3. Update CoopManager Fase 2
            var so = new SerializedObject(coopFase2);
            var allowProp = so.FindProperty("allowedButtonShapes");
            allowProp.ClearArray();
            var newAllowed = new[] { BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas };
            for (int i = 0; i < newAllowed.Length; i++)
            {
                allowProp.InsertArrayElementAtIndex(i);
                allowProp.GetArrayElementAtIndex(i).enumValueIndex = (int)newAllowed[i];
            }

            var distProp = so.FindProperty("distractorShapes");
            distProp.ClearArray();
            var newDist = new[] { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung, BangunRuangType.Prisma };
            for (int i = 0; i < newDist.Length; i++)
            {
                distProp.InsertArrayElementAtIndex(i);
                distProp.GetArrayElementAtIndex(i).enumValueIndex = (int)newDist[i];
            }

            var t1BtnsProp = so.FindProperty("trip1Buttons");
            t1BtnsProp.ClearArray();
            for (int i = 0; i < btnsStart.Count; i++)
            {
                t1BtnsProp.InsertArrayElementAtIndex(i);
                t1BtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = btnsStart[i];
            }

            var t2BtnsProp = so.FindProperty("trip2Buttons");
            t2BtnsProp.ClearArray();
            for (int i = 0; i < btnsEnd.Count; i++)
            {
                t2BtnsProp.InsertArrayElementAtIndex(i);
                t2BtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = btnsEnd[i];
            }

            so.ApplyModifiedProperties();

            // Acak ulang gerbang Fase 2 dengan target baru (Bola, Kerucut, Limas)
            coopFase2.RandomizeAllGateRows();

            // 4. Bersihkan objek temporary di root jika ada
            var tempGate = GameObject.Find("__TempGateTemplate__");
            if (tempGate != null) UnityEngine.Object.DestroyImmediate(tempGate);
            var tempBtn = GameObject.Find("__TempBtnTemplate__");
            if (tempBtn != null) UnityEngine.Object.DestroyImmediate(tempBtn);

            // Simpan Scene
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=lime><b>[Chapter2ThreePhasesBuilder] SUKSES! Fase 2 berhasil diperbarui dari Balok -> Bola tanpa merusak scale atau posisi kustom pengguna!</b></color>");
            return "Update In-Place OK";
        }

        private static ShapePressureButton ConvertButtonToShapeInPlace(
            Transform platform,
            string oldName,
            string newName,
            BangunRuangType newShape)
        {
            Transform btnTr = platform.Find(newName) ?? platform.Find(oldName);
            if (btnTr == null) return null;

            btnTr.name = newName;
            var btn = btnTr.GetComponent<ShapePressureButton>();
            if (btn == null) btn = btnTr.gameObject.AddComponent<ShapePressureButton>();

            Color templateCol = BangunRuangMetadata.GetTemplateColor(newShape);

            var so = new SerializedObject(btn);
            so.FindProperty("useBangunRuang").boolValue = true;
            so.FindProperty("bangunRuangType").enumValueIndex = (int)newShape;
            so.FindProperty("idleShapeColor").colorValue = templateCol;
            so.FindProperty("allowStepActivation").boolValue = true;
            so.FindProperty("activationMode").enumValueIndex = (int)ButtonActivationMode.StepOrWalk;
            so.ApplyModifiedProperties();

            btn.ShowWorldUI = false;
            btn.AllowStepActivation = true;
            btn.ActivationMode = ButtonActivationMode.StepOrWalk;

            // Cap Material
            Transform cap = btn.ButtonCap ?? btnTr.Find("ButtonCap") ?? btnTr.Find("Cap");
            if (cap != null)
            {
                Transform oldCapModel = cap.Find("Model_BangunRuang_Cap");
                if (oldCapModel != null) UnityEngine.Object.DestroyImmediate(oldCapModel.gameObject);

                var capRend = cap.GetComponent<MeshRenderer>();
                if (capRend != null)
                {
                    var capMat = GetOrCreateMaterial($"Mat_Cap_{newShape}", templateCol, 0.5f);
                    capRend.sharedMaterial = capMat;
                }
            }

            // Floor Tile Material
            Transform tileTr = btnTr.Find("Button_Tile_Floor");
            if (tileTr != null)
            {
                var tileRend = tileTr.GetComponent<MeshRenderer>();
                if (tileRend != null)
                {
                    var tileMat = GetOrCreateMaterial($"Mat_Tile_{newShape}", templateCol, 0.4f);
                    tileRend.sharedMaterial = tileMat;
                }

                // TMP Text Label
                Transform textTr = tileTr.Find("Tile_Label_TMP");
                if (textTr != null)
                {
                    var tmp = textTr.GetComponent<TextMeshPro>();
                    if (tmp != null)
                    {
                        tmp.text = BangunRuangMetadata.GetIndonesianName(newShape);
                    }
                }
            }

            btn.RefreshShapeLabel();
            return btn;
        }

        private static GameObject GetTemplateGate()
        {
            var gate = GameObject.Find("Gate_Row1_Kubus") ?? GameObject.Find("Gate_Square") ?? GameObject.Find("Gate_Row1_Lane0");
            return gate;
        }

        private static GameObject GetTemplateButton()
        {
            var btn = GameObject.Find("Capsule_Ride_Section/Start_Station_Platform/Button_Kubus") ?? GameObject.Find("Button_Square") ?? GameObject.Find("Button_Kubus");
            return btn;
        }

        private static CurvedPathTrack SetupTrack(Transform parent, string trackName, Vector3[] waypoints, Color color)
        {
            Transform trackTr = parent.Find(trackName);
            GameObject trackGO;
            if (trackTr != null)
            {
                trackGO = trackTr.gameObject;
            }
            else
            {
                trackGO = new GameObject(trackName);
                trackGO.transform.SetParent(parent, false);
            }

            var track = trackGO.GetComponent<CurvedPathTrack>();
            if (track == null) track = trackGO.AddComponent<CurvedPathTrack>();

            // Hapus waypoints lama jika ada
            var oldWps = new List<GameObject>();
            foreach (Transform c in trackGO.transform)
            {
                if (c.name.StartsWith("Waypoint")) oldWps.Add(c.gameObject);
            }
            foreach (var o in oldWps) UnityEngine.Object.DestroyImmediate(o);

            var so = new SerializedObject(track);
            so.FindProperty("laneOffsetDistance").floatValue = 2.5f;
            so.FindProperty("bakeResolution").intValue = 180;
            so.FindProperty("trackColor").colorValue = color;

            var wpProp = so.FindProperty("waypoints");
            wpProp.ClearArray();
            for (int i = 0; i < waypoints.Length; i++)
            {
                var wpGO = new GameObject($"Waypoint_{i}");
                wpGO.transform.SetParent(trackGO.transform, false);
                wpGO.transform.position = waypoints[i];
                wpProp.InsertArrayElementAtIndex(i);
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wpGO.transform;
            }
            so.ApplyModifiedProperties();

            track.BakePath();
            track.EnsureVisualTrackLines();
            return track;
        }

        private static GameObject GetOrCreatePlatform(Transform parent, string name, Vector3 position, Vector3 floorScale)
        {
            Transform platTr = parent.Find(name);
            GameObject platGO;
            bool isExistingPlat = false;
            if (platTr != null)
            {
                platGO = platTr.gameObject;
                isExistingPlat = true;
            }
            else
            {
                platGO = new GameObject(name);
                platGO.transform.SetParent(parent, false);
            }
            if (!isExistingPlat) platGO.transform.position = position;

            Transform floorTr = platGO.transform.Find("Platform_Floor");
            GameObject floorGO;
            bool isExistingFloor = false;
            if (floorTr != null)
            {
                floorGO = floorTr.gameObject;
                isExistingFloor = true;
            }
            else
            {
                floorGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floorGO.name = "Platform_Floor";
                floorGO.transform.SetParent(platGO.transform, false);
            }

            if (!isExistingFloor)
            {
                floorGO.transform.localPosition = new Vector3(0f, -0.2f, 0f);
                floorGO.transform.localScale = floorScale;
            }

            var stationMat = GetOrCreateMaterial("Mat_Station_Floor_Clean", new Color(0.18f, 0.20f, 0.24f));
            floorGO.GetComponent<Renderer>().sharedMaterial = stationMat;

            return platGO;
        }

        private static SimpleCheckpoint SetupCheckpoint(Transform platform, string name, int index, Vector3 localPos)
        {
            Transform cpTr = platform.Find(name);
            GameObject cpGO;
            if (cpTr != null)
            {
                cpGO = cpTr.gameObject;
            }
            else
            {
                cpGO = new GameObject(name);
                cpGO.transform.SetParent(platform, false);
            }

            cpGO.transform.localPosition = localPos;
            var col = cpGO.GetComponent<BoxCollider>();
            if (col == null) col = cpGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(8f, 3f, 4f);

            // Setup titik spawn terpisah untuk Player 1 dan Player 2 di area aman platform
            Transform p1Tr = cpGO.transform.Find("Spawn_P1");
            if (p1Tr == null)
            {
                var p1GO = new GameObject("Spawn_P1");
                p1GO.transform.SetParent(cpGO.transform, false);
                p1Tr = p1GO.transform;
            }
            p1Tr.localPosition = new Vector3(-2.5f, 0f, -3.25f);

            Transform p2Tr = cpGO.transform.Find("Spawn_P2");
            if (p2Tr == null)
            {
                var p2GO = new GameObject("Spawn_P2");
                p2GO.transform.SetParent(cpGO.transform, false);
                p2Tr = p2GO.transform;
            }
            p2Tr.localPosition = new Vector3(2.5f, 0f, -3.25f);

            var cp = cpGO.GetComponent<SimpleCheckpoint>();
            if (cp == null) cp = cpGO.AddComponent<SimpleCheckpoint>();
            var so = new SerializedObject(cp);
            so.FindProperty("checkpointIndex").intValue = index;
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = p1Tr;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = p2Tr;
            so.ApplyModifiedProperties();

            return cp;
        }

        private static List<ShapePressureButton> SetupButtons(
            Transform platform,
            string[] buttonNames,
            BangunRuangType[] buttonShapes,
            Vector3[] localPositions,
            GameObject templateBtn)
        {
            var result = new List<ShapePressureButton>();

            // Jika ada Button_Balok dan yang dicari Button_Bola, rename Button_Balok agar transform kustom pemain terjaga!
            if (buttonNames.Contains("Button_Bola"))
            {
                var balokTr = platform.Find("Button_Balok");
                if (balokTr != null && platform.Find("Button_Bola") == null)
                {
                    balokTr.name = "Button_Bola";
                }
            }

            var keepNames = new HashSet<string>(buttonNames);

            // Bersihkan tombol lama yang tidak termasuk dalam daftar
            var oldBtns = new List<GameObject>();
            foreach (Transform c in platform)
            {
                if (c.name.StartsWith("Button_") && !keepNames.Contains(c.name))
                {
                    oldBtns.Add(c.gameObject);
                }
            }
            foreach (var o in oldBtns) UnityEngine.Object.DestroyImmediate(o);

            for (int i = 0; i < buttonNames.Length; i++)
            {
                string btnName = buttonNames[i];
                BangunRuangType shape = buttonShapes[i];
                Vector3 pos = localPositions[i];

                var btn = ConfigureButton(platform, btnName, shape, pos, templateBtn);
                result.Add(btn);
            }

            return result;
        }

        private static ShapePressureButton ConfigureButton(
            Transform platform,
            string buttonName,
            BangunRuangType shape,
            Vector3 localPos,
            GameObject templateBtn)
        {
            Transform btnTr = platform.Find(buttonName);
            if (btnTr == null && buttonName == "Button_Bola")
            {
                btnTr = platform.Find("Button_Balok");
                if (btnTr != null) btnTr.name = "Button_Bola";
            }

            GameObject btnGO;
            bool isExisting = false;
            if (btnTr != null)
            {
                btnGO = btnTr.gameObject;
                isExisting = true;
            }
            else
            {
                if (templateBtn != null)
                {
                    btnGO = UnityEngine.Object.Instantiate(templateBtn, platform);
                    btnGO.name = buttonName;
                    btnGO.SetActive(true);
                }
                else
                {
                    btnGO = new GameObject(buttonName);
                    btnGO.transform.SetParent(platform, false);
                }
            }

            // Hanya set posisi default jika ini adalah tombol baru (agar tidak merusak penataan posisi/skala manual pemain)
            if (!isExisting)
            {
                btnGO.transform.localPosition = localPos;
                btnGO.transform.localRotation = Quaternion.identity;
            }

            var btn = btnGO.GetComponent<ShapePressureButton>();
            if (btn == null) btn = btnGO.AddComponent<ShapePressureButton>();
            var col = btnGO.GetComponent<BoxCollider>();
            if (col == null) col = btnGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.5f, 1.8f, 2.5f);
            col.center = new Vector3(0f, 0.9f, 0f);

            Color templateCol = BangunRuangMetadata.GetTemplateColor(shape);

            // Bersihkan particle system lama jika ada
            foreach (var ps in btnGO.GetComponentsInChildren<ParticleSystem>(true))
            {
                UnityEngine.Object.DestroyImmediate(ps.gameObject);
            }

            var so = new SerializedObject(btn);
            so.FindProperty("useBangunRuang").boolValue = true;
            so.FindProperty("bangunRuangType").enumValueIndex = (int)shape;
            so.FindProperty("idleShapeColor").colorValue = templateCol;
            so.FindProperty("allowStepActivation").boolValue = true; // Diinjak biasa aktif!
            so.FindProperty("activationMode").enumValueIndex = (int)ButtonActivationMode.StepOrWalk;
            var slamPsProp = so.FindProperty("slamParticles");
            if (slamPsProp != null) slamPsProp.objectReferenceValue = null;
            var shapeLabelProp = so.FindProperty("shapeLabelText");
            if (shapeLabelProp != null) shapeLabelProp.objectReferenceValue = null;
            var showWorldUIProp = so.FindProperty("showWorldUI");
            if (showWorldUIProp != null) showWorldUIProp.boolValue = false;
            so.ApplyModifiedProperties();

            btn.ShowWorldUI = false;
            btn.AllowStepActivation = true;
            btn.ActivationMode = ButtonActivationMode.StepOrWalk;

            // Visual Tombol Cap
            Transform cap = btn.ButtonCap ?? btnGO.transform.Find("ButtonCap") ?? btnGO.transform.Find("Cap");
            if (cap != null)
            {
                Transform oldCapModel = cap.Find("Model_BangunRuang_Cap");
                if (oldCapModel != null) UnityEngine.Object.DestroyImmediate(oldCapModel.gameObject);

                var capRend = cap.GetComponent<MeshRenderer>();
                if (capRend != null)
                {
                    var capMat = GetOrCreateMaterial($"Mat_Cap_{shape}", templateCol, 0.5f);
                    capRend.sharedMaterial = capMat;
                }
            }

            // Visual Tombol Base
            Transform baseTr = btnGO.transform.Find("ButtonBase") ?? btnGO.transform.Find("Base");
            if (baseTr != null)
            {
                var baseRend = baseTr.GetComponent<MeshRenderer>();
                if (baseRend != null)
                {
                    var baseMat = GetOrCreateMaterial("Mat_ButtonBase_Dark", new Color(0.12f, 0.13f, 0.15f), 0.3f);
                    baseRend.sharedMaterial = baseMat;
                }
            }

            // Visual Ubin (Floor Tile) berlabel
            Transform tileTr = btnGO.transform.Find("Button_Tile_Floor");
            GameObject tileGO;
            if (tileTr == null)
            {
                tileGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tileGO.name = "Button_Tile_Floor";
                tileGO.transform.SetParent(btnGO.transform, false);
                tileTr = tileGO.transform;
            }
            else
            {
                tileGO = tileTr.gameObject;
            }

            tileTr.localPosition = new Vector3(0f, -0.02f, 0f);
            tileTr.localRotation = Quaternion.identity;
            tileTr.localScale = new Vector3(2.6f, 0.05f, 2.6f);

            var tileMat = GetOrCreateMaterial($"Mat_Tile_{shape}", templateCol, 0.4f);
            tileGO.GetComponent<MeshRenderer>().sharedMaterial = tileMat;

            // Label Teks di atas ubin
            Transform textTr = tileGO.transform.Find("Tile_Label_TMP");
            GameObject textGO;
            if (textTr == null)
            {
                textGO = new GameObject("Tile_Label_TMP");
                textGO.transform.SetParent(tileGO.transform, false);
                textTr = textGO.transform;
            }
            else
            {
                textGO = textTr.gameObject;
            }
            textTr.localPosition = new Vector3(0f, 0.52f, 0f);
            textTr.localRotation = Quaternion.Euler(90f, 0f, 0f);
            textTr.localScale = Vector3.one * 0.1f;

            var tmp = textGO.GetComponent<TextMeshPro>();
            if (tmp == null) tmp = textGO.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 14f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.text = BangunRuangMetadata.GetIndonesianName(shape);
            tmp.color = Color.white;

            btn.RefreshShapeLabel();
            return btn;
        }

        private static List<GateRowData> SetupGateRows(
            Transform parent,
            CurvedPathTrack track,
            float[] distances,
            GameObject templateGate)
        {
            var result = new List<GateRowData>();
            float totalLen = track.TotalLength;

            // Bersihkan gerbang-gerbang lama seperti Row 7 dan Row 8
            var oldGates = new List<GameObject>();
            foreach (Transform c in parent)
            {
                if (c.name.StartsWith("Gate_Row"))
                {
                    bool keep = false;
                    for (int r = 1; r <= distances.Length; r++)
                    {
                        for (int l = 0; l < 3; l++)
                        {
                            if (c.name == $"Gate_Row{r}_Lane{l}") { keep = true; break; }
                        }
                        if (keep) break;
                    }
                    if (!keep) oldGates.Add(c.gameObject);
                }
            }
            foreach (var o in oldGates) UnityEngine.Object.DestroyImmediate(o);

            for (int r = 0; r < distances.Length; r++)
            {
                int rowNumber = r + 1;
                float d = distances[r];
                float t = Mathf.Clamp01(d / totalLen);

                var rowData = new GateRowData { rowName = $"Row {rowNumber}" };

                for (int lane = 0; lane < 3; lane++)
                {
                    string gateName = $"Gate_Row{rowNumber}_Lane{lane}";
                    Transform gateTr = parent.Find(gateName);
                    GameObject gateGO;

                    if (gateTr != null)
                    {
                        gateGO = gateTr.gameObject;
                    }
                    else
                    {
                        if (templateGate != null)
                        {
                            gateGO = UnityEngine.Object.Instantiate(templateGate, parent);
                            gateGO.name = gateName;
                            gateGO.SetActive(true);
                        }
                        else
                        {
                            gateGO = new GameObject(gateName);
                            gateGO.transform.SetParent(parent, false);
                        }
                    }

                    var gate = gateGO.GetComponent<RotatingBarrierGate>();
                    if (gate == null) gate = gateGO.AddComponent<RotatingBarrierGate>();

                    // Posisi dan orientasi persis mengikuti kurva rel
                    Vector3 pos = track.GetPointOnTrack(t, lane, out Vector3 fwd);
                    gateGO.transform.position = pos;
                    if (fwd != Vector3.zero) gateGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

                    var so = new SerializedObject(gate);
                    so.FindProperty("onLane").intValue = lane;
                    so.FindProperty("useBangunRuang").boolValue = true;
                    so.ApplyModifiedProperties();

                    if (lane == 0) rowData.lane0Gate = gate;
                    else if (lane == 1) rowData.lane1Gate = gate;
                    else rowData.lane2Gate = gate;
                }

                result.Add(rowData);
            }

            return result;
        }

        private static void ConfigureCoopManager(
            CapsuleRideCoopManager coop,
            List<GateRowData> rows,
            List<BangunRuangType> allowedShapes,
            List<BangunRuangType> distractorShapes,
            List<ShapePressureButton> trip1Btns,
            List<ShapePressureButton> trip2Btns)
        {
            var so = new SerializedObject(coop);
            so.FindProperty("useRandomizedGateRows").boolValue = true;
            so.FindProperty("useDynamicLists").boolValue = true;

            // Allowed Shapes
            var allowProp = so.FindProperty("allowedButtonShapes");
            allowProp.ClearArray();
            for (int i = 0; i < allowedShapes.Count; i++)
            {
                allowProp.InsertArrayElementAtIndex(i);
                allowProp.GetArrayElementAtIndex(i).enumValueIndex = (int)allowedShapes[i];
            }

            // Distractor Shapes
            var distProp = so.FindProperty("distractorShapes");
            distProp.ClearArray();
            for (int i = 0; i < distractorShapes.Count; i++)
            {
                distProp.InsertArrayElementAtIndex(i);
                distProp.GetArrayElementAtIndex(i).enumValueIndex = (int)distractorShapes[i];
            }

            // Gate Rows
            var rowsProp = so.FindProperty("gateRows");
            rowsProp.ClearArray();
            for (int i = 0; i < rows.Count; i++)
            {
                rowsProp.InsertArrayElementAtIndex(i);
                var elem = rowsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("rowName").stringValue = rows[i].rowName;
                elem.FindPropertyRelative("lane0Gate").objectReferenceValue = rows[i].lane0Gate;
                elem.FindPropertyRelative("lane1Gate").objectReferenceValue = rows[i].lane1Gate;
                elem.FindPropertyRelative("lane2Gate").objectReferenceValue = rows[i].lane2Gate;
            }

            // Trip 1 Buttons
            var t1BtnsProp = so.FindProperty("trip1Buttons");
            t1BtnsProp.ClearArray();
            for (int i = 0; i < trip1Btns.Count; i++)
            {
                t1BtnsProp.InsertArrayElementAtIndex(i);
                t1BtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = trip1Btns[i];
            }

            // Trip 2 Buttons
            var t2BtnsProp = so.FindProperty("trip2Buttons");
            t2BtnsProp.ClearArray();
            for (int i = 0; i < trip2Btns.Count; i++)
            {
                t2BtnsProp.InsertArrayElementAtIndex(i);
                t2BtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = trip2Btns[i];
            }

            so.ApplyModifiedProperties();

            // Jalankan inisialisasi dan pengacakan awal
            coop.InitializePhase1();
        }

        private static void SetupSinglePod(Transform parent, CurvedPathTrack track, SimpleCheckpoint checkpoint, Vector3 midPos)
        {
            var pod2 = parent.Find("Capsule_Pod_2");
            if (pod2 != null) UnityEngine.Object.DestroyImmediate(pod2.gameObject);

            var pod1 = parent.Find("Capsule_Pod_1")?.GetComponent<CapsulePodVehicle>();
            if (pod1 == null) pod1 = BuildCapsulePod(parent, "Capsule_Pod_1", track, midPos, checkpoint);

            if (pod1 != null)
            {
                pod1.transform.position = midPos;
                pod1.SetTrack(track);
                var so = new SerializedObject(pod1);
                so.FindProperty("track").objectReferenceValue = track;
                so.FindProperty("stationCheckpoint").objectReferenceValue = checkpoint;
                so.FindProperty("initialStartLane").intValue = 1;
                so.ApplyModifiedProperties();
                pod1.InitialStartLane = 1;
                pod1.SetStationAnchor(midPos, pod1.transform.rotation, 0f);
            }
        }

        private static void SetupPods(Transform parent, CurvedPathTrack track, SimpleCheckpoint checkpoint, Vector3 p1Pos, Vector3 p2Pos)
        {
            var pod1 = parent.Find("Capsule_Pod_1")?.GetComponent<CapsulePodVehicle>();
            var pod2 = parent.Find("Capsule_Pod_2")?.GetComponent<CapsulePodVehicle>();

            if (pod1 == null) pod1 = BuildCapsulePod(parent, "Capsule_Pod_1", track, p1Pos, checkpoint);
            if (pod2 == null) pod2 = BuildCapsulePod(parent, "Capsule_Pod_2", track, p2Pos, checkpoint);

            if (pod1 != null)
            {
                pod1.transform.position = p1Pos;
                pod1.SetTrack(track);
                var so = new SerializedObject(pod1);
                so.FindProperty("track").objectReferenceValue = track;
                so.FindProperty("stationCheckpoint").objectReferenceValue = checkpoint;
                so.ApplyModifiedProperties();
                pod1.SetStationAnchor(p1Pos, pod1.transform.rotation, 0f);
            }

            if (pod2 != null)
            {
                pod2.transform.position = p2Pos;
                pod2.SetTrack(track);
                var so = new SerializedObject(pod2);
                so.FindProperty("track").objectReferenceValue = track;
                so.FindProperty("stationCheckpoint").objectReferenceValue = checkpoint;
                so.ApplyModifiedProperties();
                pod2.SetStationAnchor(p2Pos, pod2.transform.rotation, 0f);
            }
        }

        private static CapsulePodVehicle BuildCapsulePod(Transform parent, string name, CurvedPathTrack track, Vector3 spawnPos, SimpleCheckpoint checkpoint)
        {
            var pod1Source = GameObject.Find("Capsule_Pod_1");
            GameObject podGO;
            if (pod1Source != null && pod1Source.transform.parent != parent)
            {
                podGO = UnityEngine.Object.Instantiate(pod1Source, parent);
                podGO.name = name;
            }
            else
            {
                Transform existing = parent.Find(name);
                if (existing != null)
                {
                    podGO = existing.gameObject;
                }
                else
                {
                    podGO = new GameObject(name);
                    podGO.transform.SetParent(parent, false);
                    podGO.AddComponent<CapsulePodVehicle>();
                }
            }

            podGO.transform.position = spawnPos;
            podGO.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

            var pod = podGO.GetComponent<CapsulePodVehicle>();
            if (pod != null)
            {
                pod.SetTrack(track);
                var so = new SerializedObject(pod);
                var trackProp = so.FindProperty("track");
                if (trackProp != null) trackProp.objectReferenceValue = track;

                var cpProp = so.FindProperty("stationCheckpoint");
                if (cpProp != null) cpProp.objectReferenceValue = checkpoint;

                so.ApplyModifiedProperties();
                pod.SetStationAnchor(spawnPos, podGO.transform.rotation, 0f);
            }

            return pod;
        }

        private static (Fase2TargetGate, Fase2TargetGate, Fase2TargetGate) BuildQuestionGateRow(Transform parent, CurvedPathTrack track, float t, int rowNumber, string trackSide, CapsulePodVehicle approachingPod)
        {
            var gateRowGO = new GameObject($"QuestionGate_Row{rowNumber}_{trackSide}");
            gateRowGO.transform.SetParent(parent, false);

            Vector3 centerPos = track.GetPointOnTrack(t, 1f, out Vector3 fwd);
            gateRowGO.transform.position = centerPos;
            gateRowGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            Fase2TargetGate gate0 = BuildSingleQuestionGate(gateRowGO.transform, track, t, 0, "TargetGate_Lane0_Left", BangunRuangType.Kubus, approachingPod);
            Fase2TargetGate gate1 = BuildSingleQuestionGate(gateRowGO.transform, track, t, 1, "TargetGate_Lane1_Center", BangunRuangType.Bola, approachingPod);
            Fase2TargetGate gate2 = BuildSingleQuestionGate(gateRowGO.transform, track, t, 2, "TargetGate_Lane2_Right", BangunRuangType.Limas, approachingPod); // Bebas Torus!

            return (gate0, gate1, gate2);
        }

        private static Fase2TargetGate BuildSingleQuestionGate(Transform parent, CurvedPathTrack track, float t, int lane, string name, BangunRuangType defaultShape, CapsulePodVehicle approachingPod)
        {
            var gateGO = new GameObject(name);
            gateGO.transform.SetParent(parent, false);

            Vector3 lanePos = track.GetPointOnTrack(t, lane, out Vector3 fwd);
            gateGO.transform.position = lanePos + Vector3.up * 1.6f;
            gateGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            var col = gateGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.4f, 2.6f, 2.0f);
            col.center = Vector3.zero;

            var modelHolderGO = new GameObject("Model_BangunRuang");
            modelHolderGO.transform.SetParent(gateGO.transform, false);
            modelHolderGO.transform.localPosition = Vector3.zero;
            modelHolderGO.transform.localRotation = Quaternion.identity;

            var targetGate = gateGO.AddComponent<Fase2TargetGate>();
            var so = new SerializedObject(targetGate);
            so.FindProperty("onLane").intValue = lane;
            so.FindProperty("shapeType").enumValueIndex = (int)defaultShape;
            so.FindProperty("modelHolder").objectReferenceValue = modelHolderGO.transform;
            so.FindProperty("approachDistance").floatValue = 18f;
            so.FindProperty("hologramTransitionDuration").floatValue = 0.5f;
            so.FindProperty("targetPod").objectReferenceValue = approachingPod;
            so.ApplyModifiedProperties();

            targetGate.Configure(defaultShape, false, lane);
            return targetGate;
        }

        private static (Fase2AnswerGate, Fase2AnswerGate, Fase2AnswerGate, Fase2AnswerGate) BuildAnswerGateRow(Transform parent, CurvedPathTrack track, float t, int rowNumber, string trackSide, CapsulePodVehicle targetPod)
        {
            var rowGO = new GameObject($"AnswerGate_Row{rowNumber}_{trackSide}");
            rowGO.transform.SetParent(parent, false);

            Vector3 centerPos = track.GetPointOnTrack(t, 1f, out Vector3 fwd);
            rowGO.transform.position = centerPos;
            rowGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            var panelGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panelGO.name = $"Hologram_AnswerPanel_Row{rowNumber}";
            panelGO.transform.SetParent(rowGO.transform, false);
            panelGO.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            panelGO.transform.localRotation = Quaternion.identity;
            panelGO.transform.localScale = new Vector3(8.4f, 2.8f, 0.08f);

            var colPanel = panelGO.GetComponent<Collider>();
            if (colPanel != null) colPanel.isTrigger = true;

            var holoMat = GetOrCreateHologramMaterial($"Mat_Fase2_Hologram_Panel_{rowNumber}", new Color(0.12f, 0.28f, 0.45f, 0.85f));
            panelGO.GetComponent<Renderer>().sharedMaterial = holoMat;

            var textGO = new GameObject("AnswerText_TMP");
            textGO.transform.SetParent(panelGO.transform, false);
            textGO.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            textGO.transform.localRotation = Quaternion.identity;

            var tmp = textGO.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 8.0f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.text = "<b>KUBUS</b>";
            tmp.color = Color.white;

            var answerGate = panelGO.AddComponent<Fase2AnswerGate>();
            var so = new SerializedObject(answerGate);
            so.FindProperty("onLane").intValue = 1;
            so.FindProperty("currentAnswerShape").enumValueIndex = (int)BangunRuangType.Kubus;
            so.FindProperty("answerText").objectReferenceValue = tmp;
            so.FindProperty("panelRenderer").objectReferenceValue = panelGO.GetComponent<Renderer>();
            so.FindProperty("approachDistance").floatValue = 18f;
            so.FindProperty("transitionDuration").floatValue = 0.5f;
            so.FindProperty("targetPod").objectReferenceValue = targetPod;
            so.ApplyModifiedProperties();

            answerGate.SetAnswer(BangunRuangType.Kubus, 1);
            return (answerGate, answerGate, answerGate, answerGate);
        }

        private static (GameObject, SimpleCheckpoint) BuildFinalStationPlatform(Transform parent, Vector3 position)
        {
            var platGO = new GameObject("Final_Station_Platform");
            platGO.transform.SetParent(parent, false);
            platGO.transform.position = position;

            var floorGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGO.name = "Platform_Floor";
            floorGO.transform.SetParent(platGO.transform, false);
            floorGO.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            floorGO.transform.localScale = new Vector3(20f, 0.4f, 20f);

            var floorMat = GetOrCreateMaterial("Mat_Fase2_StationFloor", new Color(0.18f, 0.22f, 0.25f));
            floorGO.GetComponent<Renderer>().sharedMaterial = floorMat;

            var arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arch.name = "Victory_Arch";
            arch.transform.SetParent(platGO.transform, false);
            arch.transform.localPosition = new Vector3(0f, 4.5f, 6.0f);
            arch.transform.localScale = new Vector3(14f, 1.2f, 0.4f);
            arch.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Mat_Fase2_VictoryArch", new Color(0.1f, 0.7f, 0.4f));
            var archCol = arch.GetComponent<Collider>();
            if (archCol != null) UnityEngine.Object.DestroyImmediate(archCol);

            var titleGO = new GameObject("Victory_TMP");
            titleGO.transform.SetParent(arch.transform, false);
            titleGO.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            var tmp = titleGO.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 6.5f;
            tmp.text = "<b>★ CHAPTER 2 COMPLETE! ★</b>";
            tmp.color = Color.yellow;

            var cpObj = new GameObject("Checkpoint_3_Finish");
            cpObj.transform.SetParent(platGO.transform, false);
            cpObj.transform.localPosition = new Vector3(0f, 1.0f, 2.0f);

            var cpCol = cpObj.AddComponent<BoxCollider>();
            cpCol.isTrigger = true;
            cpCol.size = new Vector3(12f, 3f, 6f);

            Transform p1Tr = cpObj.transform.Find("Spawn_P1");
            if (p1Tr == null)
            {
                var p1GO = new GameObject("Spawn_P1");
                p1GO.transform.SetParent(cpObj.transform, false);
                p1Tr = p1GO.transform;
            }
            p1Tr.localPosition = new Vector3(-2.5f, -0.5f, -4.0f);

            Transform p2Tr = cpObj.transform.Find("Spawn_P2");
            if (p2Tr == null)
            {
                var p2GO = new GameObject("Spawn_P2");
                p2GO.transform.SetParent(cpObj.transform, false);
                p2Tr = p2GO.transform;
            }
            p2Tr.localPosition = new Vector3(2.5f, -0.5f, -4.0f);

            var cp = cpObj.AddComponent<SimpleCheckpoint>();
            var so = new SerializedObject(cp);
            so.FindProperty("checkpointIndex").intValue = 3;
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = p1Tr;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = p2Tr;
            so.ApplyModifiedProperties();

            return (platGO, cp);
        }

        private static Material GetOrCreateMaterial(string matName, Color color, float smoothness = 0.25f)
        {
            string matPath = $"Assets/Assets/Materials/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(litShader);
                mat.name = matName;
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);
                string dir = Path.GetDirectoryName(matPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }

        private static Material GetOrCreateHologramMaterial(string matName, Color baseColor)
        {
            string matPath = $"Assets/Assets/Materials/{matName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(litShader);
                mat.name = matName;

                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f); // Alpha blend
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

                mat.color = baseColor;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", baseColor * 1.5f);
                }
                mat.SetFloat("_Smoothness", 0.6f);

                string dir = Path.GetDirectoryName(matPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }
    }
}
