using System;
using System.Collections.Generic;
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
    /// Builder Otomatis untuk Chapter 2 Revisi - Fase 2 (Wahana Rel Ganda Q&A Bangun Ruang).
    /// Membangun:
    /// 1. Dua rel paralel 3-lajur (Track A untuk Player A & Track B untuk Player B) dari Z=274m hingga Z=455m.
    /// 2. Dua kapsul pod baru di Stasiun B (Capsule_Pod_Fase2_A & Capsule_Pod_Fase2_B).
    /// 3. 4 Deret gerbang bergantian (Q&A):
    ///    - Gerbang Pertanyaan 3 Lajur: Bangun Ruang 3D melayang polos bebas tiang (Torus rotasi X=90°, warna template).
    ///      HANYA objek benar yang bertransisi ke hologram transparan saat didekati, objek salah tetap solid.
    ///    - Gerbang Jawaban: 1 Panel Tunggal Hologram menutupi ketiga jalur dengan teks nama jawaban besar (fontSize 8.0f).
    ///      Bertransisi ke hologram transparan bercahaya saat didekati.
    /// 4. Stasiun C (Final_Station_Platform) di Z=465m lengkap dengan Checkpoint_2_Finish.
    /// 5. Fase2QACoopManager yang mengelola pengacakan bergaransi solusi, proximity trigger, dan sinkronisasi crash.
    /// </summary>
    public static class Chapter2Fase2Builder
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        public const string Fase2PrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section_Fase2.prefab";

        [MenuItem("Tools/Poly & Olly/Build Chapter 2 Revisi (3 Phases: Fase 1, Fase 2, Fase 3)", priority = 18)]
        public static void BuildFase2FromMenu()
        {
            Chapter2ThreePhasesBuilder.BuildThreePhases();
        }

        public static void BuildFase2()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            Debug.Log("<color=cyan>[Chapter2Fase2Builder]</color> Memulai pembangunan Chapter 2 Revisi Fase 2 (Bangun Ruang Melayang Polos & Panel Tunggal Hologram)...");

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // Cari atau buat root container untuk Fase 2
            var fase2Root = GameObject.Find("Capsule_Ride_Section_Fase2");
            if (fase2Root != null)
            {
                Undo.DestroyObjectImmediate(fase2Root);
            }
            fase2Root = new GameObject("Capsule_Ride_Section_Fase2");
            Undo.RegisterCreatedObjectUndo(fase2Root, "Create Fase 2 Root");

            // 1. Dapatkan referensi Checkpoint Stasiun B
            var cp1Obj = GameObject.Find("Checkpoint_1_Fase1End");
            var cp1 = cp1Obj != null ? cp1Obj.GetComponent<SimpleCheckpoint>() : null;

            // 2. Bangun Dua Rel Paralel (Track A & Track B)
            var trackA = BuildTrack(fase2Root.transform, "Track_Fase2_PlayerA", new Vector3[]
            {
                new Vector3(50f, 0.4f, 274f),
                new Vector3(44f, 0.4f, 320f),
                new Vector3(52f, 0.4f, 365f),
                new Vector3(45f, 0.4f, 410f),
                new Vector3(50f, 0.4f, 455f)
            }, Color.cyan);

            var trackB = BuildTrack(fase2Root.transform, "Track_Fase2_PlayerB", new Vector3[]
            {
                new Vector3(60f, 0.4f, 274f),
                new Vector3(66f, 0.4f, 320f),
                new Vector3(58f, 0.4f, 365f),
                new Vector3(65f, 0.4f, 410f),
                new Vector3(60f, 0.4f, 455f)
            }, Color.yellow);

            // 3. Bangun Dua Pod Kapsul untuk Fase 2
            var podA = BuildCapsulePod(fase2Root.transform, "Capsule_Pod_Fase2_A", trackA, new Vector3(50f, 0.4f, 274f), cp1);
            var podB = BuildCapsulePod(fase2Root.transform, "Capsule_Pod_Fase2_B", trackB, new Vector3(60f, 0.4f, 274f), cp1);

            // Sinkronisasi keberangkatan kedua kapsul (kedua pemain harus naik sebelum meluncur)
            podA.WaitForPartner = true;
            podA.PartnerVehicle = podB;
            var soPodA = new SerializedObject(podA);
            soPodA.FindProperty("waitForPartner").boolValue = true;
            soPodA.FindProperty("partnerVehicle").objectReferenceValue = podB;
            soPodA.ApplyModifiedProperties();

            podB.WaitForPartner = true;
            podB.PartnerVehicle = podA;
            var soPodB = new SerializedObject(podB);
            soPodB.FindProperty("waitForPartner").boolValue = true;
            soPodB.FindProperty("partnerVehicle").objectReferenceValue = podA;
            soPodB.ApplyModifiedProperties();

            // 4. Bangun Stasiun Akhir (Stasiun C - Final)
            var (finalPlat, cp2) = BuildFinalStationPlatform(fase2Root.transform, new Vector3(55f, 0f, 465f));

            // 5. Bangun 4 Deret Gerbang Q&A Bergantian
            var rowsList = new List<Fase2RowConfig>();
            float[] rowProgress = new float[] { 0.22f, 0.44f, 0.66f, 0.88f };
            string[] rowNames = new string[] { "Baris 1", "Baris 2", "Baris 3", "Baris 4" };
            bool[] isAQuestion = new bool[] { true, false, true, false };

            for (int r = 0; r < 4; r++)
            {
                float t = rowProgress[r];
                var rowConfig = new Fase2RowConfig
                {
                    rowName = rowNames[r],
                    isPlayerAQuestion = isAQuestion[r]
                };

                var rowContainer = new GameObject($"QA_{rowNames[r].Replace(" ", "")}");
                rowContainer.transform.SetParent(fase2Root.transform, false);

                if (isAQuestion[r])
                {
                    // Track A = Gerbang Pertanyaan (3 Bentuk Melayang Polos), Track B = Panel Tunggal Hologram Menutupi 3 Lajur
                    var (q0, q1, q2) = BuildQuestionGateRow(rowContainer.transform, trackA, t, r + 1, "TrackA", podA);
                    var (unifiedAns, a0, a1, a2) = BuildAnswerGateRow(rowContainer.transform, trackB, t, r + 1, "TrackB", podB);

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
                    // Track B = Gerbang Pertanyaan (3 Bentuk Melayang Polos), Track A = Panel Tunggal Hologram Menutupi 3 Lajur
                    var (q0, q1, q2) = BuildQuestionGateRow(rowContainer.transform, trackB, t, r + 1, "TrackB", podB);
                    var (unifiedAns, a0, a1, a2) = BuildAnswerGateRow(rowContainer.transform, trackA, t, r + 1, "TrackA", podA);

                    rowConfig.targetLane0 = q0;
                    rowConfig.targetLane1 = q1;
                    rowConfig.targetLane2 = q2;
                    rowConfig.unifiedAnswerGate = unifiedAns;
                    rowConfig.answerLane0 = a0;
                    rowConfig.answerLane1 = a1;
                    rowConfig.answerLane2 = a2;
                }

                rowsList.Add(rowConfig);
            }

            // 6. Buat Fase2QACoopManager
            var mgrGO = new GameObject("Fase2_QA_Coop_Manager");
            mgrGO.transform.SetParent(fase2Root.transform, false);
            var mgr = mgrGO.AddComponent<Fase2QACoopManager>();

            var soMgr = new SerializedObject(mgr);
            soMgr.FindProperty("podPlayerA").objectReferenceValue = podA;
            soMgr.FindProperty("podPlayerB").objectReferenceValue = podB;
            soMgr.FindProperty("stationBCheckpoint").objectReferenceValue = cp1;
            soMgr.FindProperty("stationCCheckpoint").objectReferenceValue = cp2;

            var rowsProp = soMgr.FindProperty("rows");
            rowsProp.ClearArray();
            for (int i = 0; i < rowsList.Count; i++)
            {
                rowsProp.InsertArrayElementAtIndex(i);
                var elem = rowsProp.GetArrayElementAtIndex(i);
                var c = rowsList[i];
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

            // Jalankan pengacakan awal agar seluruh gerbang terisi visual model & teks resmi
            mgr.RandomizeAllRows();
            mgr.WirePodsToAnswerGates();

            // 7. Simpan Prefab Fase 2
            string prefabDir = "Assets/Assets/Prefabs/CapsuleRide";
            if (!System.IO.Directory.Exists(prefabDir)) System.IO.Directory.CreateDirectory(prefabDir);
            PrefabUtility.SaveAsPrefabAssetAndConnect(fase2Root, Fase2PrefabPath, InteractionMode.AutomatedAction);

            // Simpan Scene
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=lime>[Chapter2Fase2Builder] SUKSES! Chapter 2 Revisi Fase 2 (Bangun Ruang Melayang Polos & Panel Tunggal Hologram) berhasil dibangun & disimpan ke prefab.</color>");
        }

        private static CurvedPathTrack BuildTrack(Transform parent, string trackName, Vector3[] waypoints, Color color)
        {
            var trackGO = new GameObject(trackName);
            trackGO.transform.SetParent(parent, false);
            var track = trackGO.AddComponent<CurvedPathTrack>();

            var so = new SerializedObject(track);
            so.FindProperty("laneOffsetDistance").floatValue = 2.5f;
            so.FindProperty("bakeResolution").intValue = 150;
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

        private static CapsulePodVehicle BuildCapsulePod(Transform parent, string name, CurvedPathTrack track, Vector3 spawnPos, SimpleCheckpoint checkpoint)
        {
            var pod1Source = GameObject.Find("Capsule_Pod_1");
            GameObject podGO;
            if (pod1Source != null)
            {
                podGO = UnityEngine.Object.Instantiate(pod1Source, parent);
                podGO.name = name;
            }
            else
            {
                podGO = new GameObject(name);
                podGO.transform.SetParent(parent, false);
                podGO.AddComponent<CapsulePodVehicle>();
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

        /// <summary>
        /// Membangun deret Gerbang Pertanyaan yang terdiri dari 3 model 3D Bangun Ruang melayang polos (tanpa tiang/palang).
        /// </summary>
        private static (Fase2TargetGate, Fase2TargetGate, Fase2TargetGate) BuildQuestionGateRow(Transform parent, CurvedPathTrack track, float t, int rowNumber, string trackSide, CapsulePodVehicle approachingPod)
        {
            var gateRowGO = new GameObject($"QuestionGate_Row{rowNumber}_{trackSide}");
            gateRowGO.transform.SetParent(parent, false);

            Vector3 centerPos = track.GetPointOnTrack(t, 1f, out Vector3 fwd);
            gateRowGO.transform.position = centerPos;
            gateRowGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            // TIDAK ADA ArchFrame (bebas tiang)

            // Buat 3 Gerbang Target (Bangun Ruang Melayang Polos) untuk Lajur 0 (Kiri), Lajur 1 (Tengah), Lajur 2 (Kanan)
            Fase2TargetGate gate0 = BuildSingleQuestionGate(gateRowGO.transform, track, t, 0, $"TargetGate_Lane0_Left", BangunRuangType.Kubus, approachingPod);
            Fase2TargetGate gate1 = BuildSingleQuestionGate(gateRowGO.transform, track, t, 1, $"TargetGate_Lane1_Center", BangunRuangType.Bola, approachingPod);
            Fase2TargetGate gate2 = BuildSingleQuestionGate(gateRowGO.transform, track, t, 2, $"TargetGate_Lane2_Right", BangunRuangType.Torus, approachingPod);

            return (gate0, gate1, gate2);
        }

        private static Fase2TargetGate BuildSingleQuestionGate(Transform parent, CurvedPathTrack track, float t, int lane, string name, BangunRuangType defaultShape, CapsulePodVehicle approachingPod)
        {
            var gateGO = new GameObject(name);
            gateGO.transform.SetParent(parent, false);

            Vector3 lanePos = track.GetPointOnTrack(t, lane, out Vector3 fwd);
            // Posisikan melayang tepat di tengah jalur kapsul (Y = 1.6m di atas rel)
            gateGO.transform.position = lanePos + Vector3.up * 1.6f;
            gateGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            // BoxCollider Trigger melayang
            var col = gateGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.4f, 2.6f, 2.0f);
            col.center = Vector3.zero;

            // Holder Model Bangun Ruang melayang bebas di udara (tanpa tiang, tanpa arm beam)
            var modelHolderGO = new GameObject("Model_BangunRuang");
            modelHolderGO.transform.SetParent(gateGO.transform, false);
            modelHolderGO.transform.localPosition = Vector3.zero;
            modelHolderGO.transform.localRotation = Quaternion.identity;

            // Komponen Fase2TargetGate
            var targetGate = gateGO.AddComponent<Fase2TargetGate>();
            var so = new SerializedObject(targetGate);
            so.FindProperty("onLane").intValue = lane;
            so.FindProperty("shapeType").enumValueIndex = (int)defaultShape;
            so.FindProperty("modelHolder").objectReferenceValue = modelHolderGO.transform;
            so.FindProperty("approachDistance").floatValue = 18f;
            so.FindProperty("hologramTransitionDuration").floatValue = 0.5f;
            so.FindProperty("targetPod").objectReferenceValue = approachingPod;
            so.ApplyModifiedProperties();

            // Buat model visual FBX langsung di Editor
            targetGate.Configure(defaultShape, false, lane);

            return targetGate;
        }

        /// <summary>
        /// Membangun deret Gerbang Jawaban berupa 1 Panel Tunggal Hologram yang menutupi ketiga jalur.
        /// Tidak ada tiang penopang atau lengan mekanik terpisah.
        /// Menampilkan teks nama bangun ruang jawaban yang besar dan jelas.
        /// Bertransisi ke hologram transparan saat kapsul mendekat.
        /// </summary>
        private static (Fase2AnswerGate, Fase2AnswerGate, Fase2AnswerGate, Fase2AnswerGate) BuildAnswerGateRow(Transform parent, CurvedPathTrack track, float t, int rowNumber, string trackSide, CapsulePodVehicle targetPod)
        {
            var rowGO = new GameObject($"AnswerGate_Row{rowNumber}_{trackSide}");
            rowGO.transform.SetParent(parent, false);

            Vector3 centerPos = track.GetPointOnTrack(t, 1f, out Vector3 fwd);
            rowGO.transform.position = centerPos;
            rowGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            // 1 Panel Tunggal Hologram Menutupi 3 Jalur (lebar 8.4m, tinggi 2.8m, tebal 0.08m)
            var panelGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panelGO.name = $"Hologram_AnswerPanel_Row{rowNumber}";
            panelGO.transform.SetParent(rowGO.transform, false);
            panelGO.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            panelGO.transform.localRotation = Quaternion.identity;
            panelGO.transform.localScale = new Vector3(8.4f, 2.8f, 0.08f);

            // Jadikan trigger non-blocking agar kapsul dapat melintas menembusnya dengan mulus
            var colPanel = panelGO.GetComponent<Collider>();
            if (colPanel != null) colPanel.isTrigger = true;

            // Material URP Transparent Hologram
            var holoMat = GetOrCreateHologramMaterial($"Mat_Fase2_Hologram_Panel_{rowNumber}", new Color(0.12f, 0.28f, 0.45f, 0.85f));
            panelGO.GetComponent<Renderer>().sharedMaterial = holoMat;

            // Teks Nama Jawaban Besar di Tengah Panel (menghadap ke arah datangnya kapsul pemain)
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

            // Komponen Fase2AnswerGate pada panel tunggal hologram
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

            // Kembalikan 4 referensi (unified gate, lane 0, lane 1, lane 2) semuanya merujuk ke panel tunggal
            return (answerGate, answerGate, answerGate, answerGate);
        }

        private static (GameObject, SimpleCheckpoint) BuildFinalStationPlatform(Transform parent, Vector3 position)
        {
            var platGO = new GameObject("Final_Station_Platform");
            platGO.transform.SetParent(parent, false);
            platGO.transform.position = position;

            // Lantai Peron Stasiun C
            var floorGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGO.name = "Platform_Floor";
            floorGO.transform.SetParent(platGO.transform, false);
            floorGO.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            floorGO.transform.localScale = new Vector3(18f, 0.4f, 18f);

            var floorMat = GetOrCreateMaterial("Mat_Fase2_StationFloor", new Color(0.18f, 0.22f, 0.25f));
            floorGO.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Gapura Kemenangan Final
            var arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arch.name = "Victory_Arch";
            arch.transform.SetParent(platGO.transform, false);
            arch.transform.localPosition = new Vector3(0f, 4.5f, 6.0f);
            arch.transform.localScale = new Vector3(14f, 1.2f, 0.4f);
            arch.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Mat_Fase2_VictoryArch", new Color(0.1f, 0.7f, 0.4f));
            var archCol = arch.GetComponent<Collider>();
            if (archCol != null) UnityEngine.Object.DestroyImmediate(archCol);

            // Teks Kemenangan
            var titleGO = new GameObject("Victory_TMP");
            titleGO.transform.SetParent(arch.transform, false);
            titleGO.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            var tmp = titleGO.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 6.5f;
            tmp.text = "<b>★ CHAPTER 2 COMPLETE! ★</b>";
            tmp.color = Color.yellow;

            // Checkpoint 2 (Finish)
            var cpObj = new GameObject("Checkpoint_2_Finish");
            cpObj.transform.SetParent(platGO.transform, false);
            cpObj.transform.localPosition = new Vector3(0f, 1.0f, 2.0f);

            var cpCol = cpObj.AddComponent<BoxCollider>();
            cpCol.isTrigger = true;
            cpCol.size = new Vector3(16f, 5f, 10f);

            var cp = cpObj.AddComponent<SimpleCheckpoint>();
            var soCP = new SerializedObject(cp);
            soCP.FindProperty("checkpointIndex").intValue = 2;
            var isInitProp = soCP.FindProperty("isInitialCheckpoint");
            if (isInitProp != null) isInitProp.boolValue = false;
            var reqBothProp = soCP.FindProperty("requireBothPlayers");
            if (reqBothProp != null) reqBothProp.boolValue = true;
            soCP.ApplyModifiedProperties();

            return (platGO, cp);
        }

        private static readonly Dictionary<string, Material> s_MaterialCache = new Dictionary<string, Material>();

        private static Material GetOrCreateMaterial(string matName, Color color)
        {
            if (s_MaterialCache.TryGetValue(matName, out Material existing) && existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.name = matName;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);

            s_MaterialCache[matName] = mat;
            return mat;
        }

        private static Material GetOrCreateHologramMaterial(string matName, Color color)
        {
            if (s_MaterialCache.TryGetValue(matName, out Material existing) && existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.name = matName;
            mat.SetFloat("_Surface", 1); // Transparent
            mat.SetFloat("_Blend", 0);   // Alpha blend
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_EMISSION");
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(color.r * 1.5f, color.g * 1.5f, color.b * 1.5f));

            s_MaterialCache[matName] = mat;
            return mat;
        }
    }
}
