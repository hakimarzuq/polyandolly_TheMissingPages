using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Chapter1.Common;
using Chapter1.RiverCrossing;
using Chapter1.StudyMonument;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using PolyAndOlly.Cameras;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;
using PolyAndOlly.Puzzle;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder Otomatis untuk Chapter 2 Revisi (Fase 1) - Menggunakan Prefab Otentik Capsule_Ride_Section Chapter 3.
    /// Memenuhi spesifikasi:
    /// 1. Mengubah warnanya sesuai template (menggunakan material dan palet template asli FBX Ruang_*_mat).
    /// 2. Torus rotasi X = 90 derajat agar berdiri tegak menghadap lintasan rel.
    /// 3. Setiap satu deret gerbang memiliki tepat 3 gerbang penuh (Lajur 0 Kiri, Lajur 1 Tengah, Lajur 2 Kanan).
    /// 4. Bentuk seluruh tombol slam seragam sama, dan di ubin (lantai) bawah tombol ada tulisan nama bentuk ("BOLA", "KUBUS", dll).
    /// 5. Stasiun A: 3 Tombol Slam (Kubus, Bola, Kerucut) untuk Trip 1.
    /// 6. Stasiun B: 3 Tombol Slam (Balok, Tabung, Prisma) untuk Trip 2.
    /// 7. Torus: Rintangan tetap/statis (isStaticLockedGate = true) tanpa tombol (pemain wajib bermanuver geser lajur).
    /// 8. Tepat 1 Checkpoint di Stasiun B (Checkpoint_1_Fase1End).
    /// </summary>
    public static class Chapter2RevisiBuilder
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        public const string Chapter3ScenePath = "Assets/Scenes/SC_Chapter3.unity";
        public const string BasePrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section.prefab";
        public const string BangunRuangPrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section_BangunRuang.prefab";

        private const string PolyPrefabPath = "Assets/Assets/Prefabs/Characters/Poly_Player.prefab";
        private const string OllyPrefabPath = "Assets/Assets/Prefabs/Characters/Olly_Player.prefab";
        private const string SplitScreenPrefabPath = "Assets/Assets/Prefabs/Characters/CoopSplitScreen_System.prefab";
        private const string PauseMenuPrefabPath = "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab";

        public static readonly Color ColorLime = new Color(0.537f, 0.953f, 0.212f);    // #89F336
        public static readonly Color ColorEmerald = new Color(0.220f, 0.655f, 0.067f); // #38A711
        public static readonly Color ColorPink = new Color(0.949f, 0.208f, 0.596f);    // #F23598
        public static readonly Color ColorPurple = new Color(0.659f, 0.208f, 0.949f);  // #A835F2

        [MenuItem("Tools/Poly & Olly/Cleanup Button Particles and Fix Labels", priority = 19)]
        public static void CleanupButtonParticlesAndFixLabels()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var buttons = UnityEngine.Object.FindObjectsByType<ShapePressureButton>(FindObjectsSortMode.None);
            Debug.Log($"[CleanupButtons] Ditemukan {buttons.Length} tombol di scene.");

            foreach (var btn in buttons)
            {
                // Hapus ParticleSystems
                var pss = btn.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = pss.Length - 1; i >= 0; i--)
                {
                    Undo.DestroyObjectImmediate(pss[i].gameObject);
                }

                var so = new SerializedObject(btn);
                var psProp = so.FindProperty("slamParticles");
                if (psProp != null) psProp.objectReferenceValue = null;
                var lblProp = so.FindProperty("shapeLabelText");
                if (lblProp != null) lblProp.objectReferenceValue = null;
                var uiProp = so.FindProperty("showWorldUI");
                if (uiProp != null) uiProp.boolValue = false;
                so.ApplyModifiedProperties();

                btn.ShowWorldUI = false;

                // Perbaiki Tile_Label_TMP agar tetap besar, tebal, dan datar di ubin
                var tile = btn.transform.Find("Button_Tile_Floor");
                if (tile != null)
                {
                    var label = tile.Find("Tile_Label_TMP");
                    if (label != null)
                    {
                        label.localEulerAngles = new Vector3(90f, 0f, 0f);
                        label.localPosition = new Vector3(0f, 0.55f, -0.35f);
                        label.localScale = new Vector3(0.4f, 0.4f, 0.4f);
                        var tmp = label.GetComponent<TextMeshPro>();
                        if (tmp != null)
                        {
                            tmp.fontSize = 7f;
                            tmp.fontStyle = FontStyles.Bold;
                            tmp.color = Color.black;
                            tmp.alignment = TextAlignmentOptions.Center;
                            if (btn.UseBangunRuang)
                            {
                                tmp.text = $"<b>{BangunRuangMetadata.GetIndonesianName(btn.BangunRuangType)}</b>";
                            }
                        }
                    }
                }
            }

            // Update Prefab BangunRuang
            var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BangunRuangPrefabPath);
            if (prefabAsset != null)
            {
                var capSec = GameObject.Find("Capsule_Ride_Section");
                if (capSec != null)
                {
                    PrefabUtility.SaveAsPrefabAsset(capSec, BangunRuangPrefabPath);
                    Debug.Log("<color=lime>[CleanupButtons] Berhasil update prefab: " + BangunRuangPrefabPath + "</color>");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("<color=lime>[CleanupButtons] SUKSES! Seluruh partikel tombol dihapus dan label ubin dipulihkan ke ukuran 7.0f datar.</color>");
        }

        [MenuItem("Tools/Poly & Olly/Build Chapter 2 Revisi Bangun Ruang Ride", priority = 17)]
        public static void BuildSceneFromMenu()
        {
            BuildChapter2Revisi(false);
        }

        public static void BuildChapter2Revisi(bool showDialog = false)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            Debug.Log("<color=cyan>[Chapter2RevisiBuilder]</color> Memulai pembuatan arena Chapter 2 Revisi dengan Prefab Otentik Bangun Ruang...");

            string prefabDir = Path.GetDirectoryName(BangunRuangPrefabPath);
            if (!Directory.Exists(prefabDir)) Directory.CreateDirectory(prefabDir);

            EnsureBasePrefabExtracted();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Atmosphere & Safety Kill Zone
            SetupAtmosphere();
            SetupSafetyKillZone();

            // 2. Palet Material
            var materials = CreatePaletteMaterials();

            // 3. Bangun/Instansiasi Capsule_Ride_Section_BangunRuang
            GameObject sectionGO = BuildCapsuleRideSectionBangunRuang(materials);

            // 4. Pasang Checkpoint di Stasiun B (Grand Terminal)
            SetupEndStationCheckpoint(sectionGO);

            // 5. Spawn Karakter Poly & Olly di Stasiun A
            Transform startStation = sectionGO.transform.Find("Start_Station_Platform");
            Vector3 startPos = startStation != null ? startStation.position : Vector3.zero;
            SetupCharacters(startPos, out GameObject polyGO, out GameObject ollyGO, out PolyController polyCtrl, out OllyController ollyCtrl);

            // 6. Split-Screen Kamera & UI
            SetupSplitScreen(polyGO, ollyGO, polyCtrl, ollyCtrl);
            SetupUI();
            SetupStudyMonumentAndUI(sectionGO);

            // 7. Simpan Scene & Prefab
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("<color=lime>[Chapter2RevisiBuilder]</color> SUKSES! Scene Chapter 2 Revisi berhasil disimpan ke: " + ScenePath);

            if (showDialog)
            {
                EditorUtility.DisplayDialog("Chapter 2 Revisi Builder", "Scene Chapter 2 Revisi berhasil dibangun dengan prefab otentik Chapter 3!", "OK");
            }
        }

        public static void EnsureBasePrefabExtracted()
        {
            if (File.Exists(BasePrefabPath)) return;

            Debug.Log("<color=yellow>[Chapter2RevisiBuilder]</color> Mengekstrak Capsule_Ride_Section dari SC_Chapter3.unity...");
            var ch3Scene = EditorSceneManager.OpenScene(Chapter3ScenePath, OpenSceneMode.Additive);
            var root = GameObject.Find("Chapter3_GeometryFactory");
            var capSec = root != null ? root.transform.Find("Capsule_Ride_Section") : null;

            if (capSec != null)
            {
                PrefabUtility.SaveAsPrefabAssetAndConnect(capSec.gameObject, BasePrefabPath, InteractionMode.AutomatedAction);
                Debug.Log("<color=green>[Chapter2RevisiBuilder]</color> Berhasil mengekstrak prefab ke: " + BasePrefabPath);
            }
            else
            {
                Debug.LogError("[Chapter2RevisiBuilder] Capsule_Ride_Section tidak ditemukan di Chapter 3!");
            }

            EditorSceneManager.CloseScene(ch3Scene, true);
        }

        private static GameObject BuildCapsuleRideSectionBangunRuang(Dictionary<string, Material> mats)
        {
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
            GameObject sectionGO;

            if (basePrefab != null)
            {
                sectionGO = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                sectionGO.name = "Capsule_Ride_Section";
                PrefabUtility.UnpackPrefabInstance(sectionGO, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            else
            {
                sectionGO = new GameObject("Capsule_Ride_Section");
            }

            sectionGO.transform.position = Vector3.zero;
            sectionGO.transform.rotation = Quaternion.identity;

            var track = sectionGO.GetComponentInChildren<CurvedPathTrack>();
            var coopMgr = sectionGO.GetComponent<CapsuleRideCoopManager>();
            if (coopMgr == null) coopMgr = sectionGO.AddComponent<CapsuleRideCoopManager>();

            Transform startPlatform = sectionGO.transform.Find("Start_Station_Platform");
            Transform endPlatform = sectionGO.transform.Find("End_Station_Platform");

            if (track != null)
            {
                track.BakePath();
                track.EnsureVisualTrackLines();
            }

            // =========================================================================
            // KONFIGURASI DERETAN GERBANG (Setiap Deret Tepat 3 Gerbang: Lajur 0, 1, 2)
            // =========================================================================

            // Deret 1 (t = 0.22f):
            // - Lajur 0: Balok (Trip 2)
            // - Lajur 1: Kubus (Trip 1 - Dibuka Tombol Kubus Stasiun A)
            // - Lajur 2: Torus (Rintangan Tetap Statis X=90, Tanpa Tombol)
            var gateRow1_Balok = ConfigureGate(sectionGO, "Gate_Parallelogram", "Gate_Row1_Balok", BangunRuangType.Balok, 0, 0.22f, track, false);
            var gateRow1_Kubus = ConfigureGate(sectionGO, "Gate_Square", "Gate_Row1_Kubus", BangunRuangType.Kubus, 1, 0.22f, track, false);
            var gateRow1_Torus = ConfigureGate(sectionGO, "Gate_Row1_Right", "Gate_Row1_Torus", BangunRuangType.Torus, 2, 0.22f, track, true);

            // Deret 2 (t = 0.42f):
            // - Lajur 0: Bola (Trip 1 - Dibuka Tombol Bola Stasiun A)
            // - Lajur 1: Torus (Rintangan Tetap Statis X=90, Tanpa Tombol)
            // - Lajur 2: Tabung (Trip 2)
            var gateRow2_Bola = ConfigureGate(sectionGO, "Gate_Circle", "Gate_Row2_Bola", BangunRuangType.Bola, 0, 0.42f, track, false);
            var gateRow2_Torus = ConfigureGate(sectionGO, "Gate_Row2_Center", "Gate_Row2_Torus", BangunRuangType.Torus, 1, 0.42f, track, true);
            var gateRow2_Tabung = ConfigureGate(sectionGO, "Gate_Trapezoid", "Gate_Row2_Tabung", BangunRuangType.Tabung, 2, 0.42f, track, false);

            // Deret 3 (t = 0.62f):
            // - Lajur 0: Prisma (Trip 2)
            // - Lajur 1: Torus (Rintangan Tetap Statis X=90, Tanpa Tombol)
            // - Lajur 2: Kerucut (Trip 1 - Dibuka Tombol Kerucut Stasiun A)
            var gateRow3_Prisma = ConfigureGate(sectionGO, "Gate_Rhombus", "Gate_Row3_Prisma", BangunRuangType.Prisma, 0, 0.62f, track, false);
            var gateRow3_Torus = ConfigureGate(sectionGO, "Gate_Row3_Left", "Gate_Row3_Torus", BangunRuangType.Torus, 1, 0.62f, track, true);
            var gateRow3_Kerucut = ConfigureGate(sectionGO, "Gate_Triangle", "Gate_Row3_Kerucut", BangunRuangType.Kerucut, 2, 0.62f, track, false);

            // Deret 4 (t = 0.82f):
            // - Lajur 0: Torus (Rintangan Tetap Statis X=90, Tanpa Tombol)
            // - Lajur 1: Torus Statis
            // - Lajur 2: Lajur Bebas (Clear Way Menuju Stasiun B)
            var gateRow4_TorusL0 = ConfigureGate(sectionGO, "Gate_Kite", "Gate_Row4_Torus_Left", BangunRuangType.Torus, 0, 0.82f, track, true);
            var gateRow4_TorusL1 = ConfigureGate(sectionGO, "Gate_Pentagon", "Gate_Row4_Torus_Center", BangunRuangType.Torus, 1, 0.82f, track, true);
            var gateRow4_ClearL2 = ConfigureGate(sectionGO, "Gate_Row4_Right", "Gate_Row4_Clear_Right", BangunRuangType.Kubus, 2, 0.82f, track, false);
            // Buka gerbang clear secara default agar pemain dapat melintas
            gateRow4_ClearL2.SetOpen(true);

            // =========================================================================
            // KONFIGURASI TOMBOL STASIUN (Bentuk Seragam + Ubin Lantai Berlabel Nama)
            // =========================================================================

            // Stasiun A: 3 Tombol (Kubus, Bola, Kerucut)
            List<ShapePressureButton> btnsA = new List<ShapePressureButton>();
            if (startPlatform != null)
            {
                var btnKubus = ConfigureButton(startPlatform, "Button_Square", "Button_Kubus", BangunRuangType.Kubus, gateRow1_Kubus, new Vector3(-4.5f, 0f, 0.5f));
                var btnBola = ConfigureButton(startPlatform, "Button_Circle", "Button_Bola", BangunRuangType.Bola, gateRow2_Bola, new Vector3(0f, 0f, 0.5f));
                var btnKerucut = ConfigureButton(startPlatform, "Button_Triangle", "Button_Kerucut", BangunRuangType.Kerucut, gateRow3_Kerucut, new Vector3(4.5f, 0f, 0.5f));

                Transform btnKite = startPlatform.Find("Button_Kite");
                if (btnKite != null) UnityEngine.Object.DestroyImmediate(btnKite.gameObject);

                btnsA.Add(btnKubus);
                btnsA.Add(btnBola);
                btnsA.Add(btnKerucut);
            }

            // Stasiun B: 3 Tombol (Balok, Tabung, Prisma)
            List<ShapePressureButton> btnsB = new List<ShapePressureButton>();
            if (endPlatform != null)
            {
                var btnBalok = ConfigureButton(endPlatform, "Button_Parallelogram", "Button_Balok", BangunRuangType.Balok, gateRow1_Balok, new Vector3(-4.5f, 0f, 0.5f));
                var btnTabung = ConfigureButton(endPlatform, "Button_Trapezoid", "Button_Tabung", BangunRuangType.Tabung, gateRow2_Tabung, new Vector3(0f, 0f, 0.5f));
                var btnPrisma = ConfigureButton(endPlatform, "Button_Rhombus", "Button_Prisma", BangunRuangType.Prisma, gateRow3_Prisma, new Vector3(4.5f, 0f, 0.5f));

                Transform btnPentagon = endPlatform.Find("Button_Pentagon");
                if (btnPentagon != null) UnityEngine.Object.DestroyImmediate(btnPentagon.gameObject);

                btnsB.Add(btnBalok);
                btnsB.Add(btnTabung);
                btnsB.Add(btnPrisma);
            }

            // =========================================================================
            // HUBUNGKAN KE CO-OP MANAGER (Dynamic Mode)
            // =========================================================================
            coopMgr.UseDynamicLists = true;
            coopMgr.Trip1Gates.Clear();
            coopMgr.Trip1Gates.Add(gateRow1_Kubus);
            coopMgr.Trip1Gates.Add(gateRow2_Bola);
            coopMgr.Trip1Gates.Add(gateRow3_Kerucut);

            coopMgr.Trip1Buttons.Clear();
            coopMgr.Trip1Buttons.AddRange(btnsA);

            coopMgr.Trip2Gates.Clear();
            coopMgr.Trip2Gates.Add(gateRow1_Balok);
            coopMgr.Trip2Gates.Add(gateRow2_Tabung);
            coopMgr.Trip2Gates.Add(gateRow3_Prisma);

            coopMgr.Trip2Buttons.Clear();
            coopMgr.Trip2Buttons.AddRange(btnsB);

            coopMgr.InitializePhase1();

            // Perbaiki seluruh material hilang / magenta agar arena bersih & berpenampilan prima
            FixMissingMaterials(sectionGO);

            // Simpan prefab resmi
            PrefabUtility.SaveAsPrefabAsset(sectionGO, BangunRuangPrefabPath);
            Debug.Log("<color=green>[Chapter2RevisiBuilder]</color> Berhasil membuat dan menyimpan Prefab Bangun Ruang ke: " + BangunRuangPrefabPath);

            return sectionGO;
        }

        private static void FixMissingMaterials(GameObject sectionGO)
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var stationFloorMat = new Material(litShader);
            stationFloorMat.name = "Mat_Station_Floor_Clean";
            var floorColor = new Color(0.18f, 0.20f, 0.24f); // Sleek dark slate
            stationFloorMat.color = floorColor;
            if (stationFloorMat.HasProperty("_BaseColor")) stationFloorMat.SetColor("_BaseColor", floorColor);
            stationFloorMat.SetFloat("_Smoothness", 0.25f);

            var frameMat = new Material(litShader);
            frameMat.name = "Mat_Gate_Frame_Alloy";
            var frameColor = new Color(0.22f, 0.24f, 0.28f); // Dark industrial alloy
            frameMat.color = frameColor;
            if (frameMat.HasProperty("_BaseColor")) frameMat.SetColor("_BaseColor", frameColor);
            frameMat.SetFloat("_Smoothness", 0.35f);

            // Pasang material bersih pada lantai stasiun A dan stasiun B
            foreach (var platformName in new[] { "Start_Station_Platform", "End_Station_Platform" })
            {
                Transform p = sectionGO.transform.Find(platformName);
                if (p != null)
                {
                    Transform pf = p.Find("Platform_Floor");
                    if (pf != null)
                    {
                        var mr = pf.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = stationFloorMat;
                    }
                }
            }

            // Perbaiki material renderers yang hilang (magenta) di tiang, palang, atau arch gerbang
            var renderers = sectionGO.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var rend in renderers)
            {
                if (rend.sharedMaterial == null || rend.sharedMaterial.shader == null || rend.sharedMaterial.shader.name == "Hidden/InternalErrorShader")
                {
                    // Jangan sentuh model 3D bangun ruang
                    if (!rend.gameObject.name.Contains("Ruang") && (rend.transform.parent == null || !rend.transform.parent.name.Contains("Model_BangunRuang")))
                    {
                        rend.sharedMaterial = frameMat;
                    }
                }
            }
        }

        private static RotatingBarrierGate ConfigureGate(
            GameObject root,
            string originalName,
            string newName,
            BangunRuangType shape,
            int lane,
            float trackT,
            CurvedPathTrack track,
            bool isStatic)
        {
            Transform gateTr = root.transform.Find(originalName) ?? root.transform.Find(newName);
            GameObject gateGO;

            if (gateTr != null)
            {
                gateGO = gateTr.gameObject;
                gateGO.name = newName;
            }
            else
            {
                // Clone dari template gate yang lengkap agar semua komponen (post, arm, collider) tersedia
                Transform templateGate = root.transform.Find("Gate_Square") ?? root.transform.Find("Gate_Row1_Kubus");
                if (templateGate != null)
                {
                    gateGO = UnityEngine.Object.Instantiate(templateGate.gameObject, root.transform);
                    gateGO.name = newName;
                }
                else
                {
                    gateGO = new GameObject(newName);
                    gateGO.transform.SetParent(root.transform, false);
                }
            }

            var gate = gateGO.GetComponent<RotatingBarrierGate>();
            if (gate == null) gate = gateGO.AddComponent<RotatingBarrierGate>();

            var so = new SerializedObject(gate);
            so.FindProperty("onLane").intValue = lane;
            so.FindProperty("isStaticLockedGate").boolValue = isStatic;
            so.FindProperty("useBangunRuang").boolValue = true;
            so.FindProperty("bangunRuangType").enumValueIndex = (int)shape;

            // Set shapeColor sesuai template resmi
            Color templateCol = BangunRuangMetadata.GetTemplateColor(shape);
            so.FindProperty("shapeColor").colorValue = isStatic ? new Color(0.75f, 0.15f, 0.18f, 1.0f) : templateCol;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Posisikan gerbang mengikuti spline rel
            if (track != null)
            {
                Vector3 pos = track.GetPointOnTrack(trackT, (float)lane, out Vector3 fwd);
                gateGO.transform.position = pos;
                if (fwd != Vector3.zero)
                {
                    gateGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                }
            }

            // Pasang Model FBX 3D pada lengan gerbang
            Transform arm = gate.BarrierArm;
            if (arm == null) arm = gateGO.transform.Find("Gate_Arm") ?? gateGO.transform.Find("Arm_Pivot");
            if (arm != null)
            {
                arm.name = "Gate_Arm"; // Bersih tanpa Pivot

                Transform existingModel = arm.Find("Model_BangunRuang");
                if (existingModel != null) UnityEngine.Object.DestroyImmediate(existingModel.gameObject);

                string fbxPath = BangunRuangMetadata.GetFbxAssetPath(shape);
                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxAsset != null)
                {
                    GameObject modelGO = UnityEngine.Object.Instantiate(fbxAsset, arm);
                    modelGO.name = "Model_BangunRuang";
                    modelGO.transform.localPosition = new Vector3(1.35f, -1.05f, 0f);

                    // Terapkan rotasi dan skala standar yang mempertahankan proporsi autentik (Balok = persegi panjang)
                    modelGO.transform.localRotation = BangunRuangMetadata.GetDefaultLocalRotation(shape);
                    modelGO.transform.localScale = BangunRuangMetadata.GetDefaultLocalScale(shape);

                    // Pasang komponen efek melayang-layang gelombang tidak stabil
                    var waveAnim = modelGO.AddComponent<BangunRuangWaveFloat>();
                    waveAnim.LaneIndex = lane;
                    waveAnim.EnsureAnchor();

                    // POIN 1: Gunakan material template asli FBX (TIDAK DITIMPA DENGAN HIJAU/PINK)
                    foreach (var c in modelGO.GetComponentsInChildren<Collider>(true))
                    {
                        UnityEngine.Object.DestroyImmediate(c);
                    }

                    // Sembunyikan panel datar lama jika ada
                    Transform panel = arm.Find("Gate_Panel");
                    if (panel != null)
                    {
                        var rend = panel.GetComponent<Renderer>();
                        if (rend != null) rend.enabled = false;
                    }
                }
            }

            gate.UpdateVisualState();
            return gate;
        }

        private static ShapePressureButton ConfigureButton(
            Transform platform,
            string originalName,
            string newName,
            BangunRuangType shape,
            RotatingBarrierGate linkedGate,
            Vector3 localPos)
        {
            Transform btnTr = platform.Find(originalName) ?? platform.Find(newName);
            GameObject btnGO;

            if (btnTr != null)
            {
                btnGO = btnTr.gameObject;
                btnGO.name = newName;
            }
            else
            {
                btnGO = new GameObject(newName);
                btnGO.transform.SetParent(platform, false);
            }

            btnGO.transform.localPosition = localPos;

            var btn = btnGO.GetComponent<ShapePressureButton>();
            if (btn == null) btn = btnGO.AddComponent<ShapePressureButton>();

            Color templateCol = BangunRuangMetadata.GetTemplateColor(shape);

            // Hapus seluruh ParticleSystem di tombol
            foreach (var ps in btnGO.GetComponentsInChildren<ParticleSystem>(true))
            {
                UnityEngine.Object.DestroyImmediate(ps.gameObject);
            }

            var so = new SerializedObject(btn);
            so.FindProperty("linkedGate").objectReferenceValue = linkedGate;
            so.FindProperty("useBangunRuang").boolValue = true;
            so.FindProperty("bangunRuangType").enumValueIndex = (int)shape;
            so.FindProperty("idleShapeColor").colorValue = templateCol;
            so.FindProperty("allowStepActivation").boolValue = false; // HANYA Ground Slam!
            var slamPsProp = so.FindProperty("slamParticles");
            if (slamPsProp != null) slamPsProp.objectReferenceValue = null;
            var shapeLabelProp = so.FindProperty("shapeLabelText");
            if (shapeLabelProp != null) shapeLabelProp.objectReferenceValue = null;
            var showWorldUIProp = so.FindProperty("showWorldUI");
            if (showWorldUIProp != null) showWorldUIProp.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            btn.ShowWorldUI = false;

            // POIN 4A: Bentuk tombol slam seragam sama (Hapus model 3D di atas cap jika ada)
            Transform cap = btn.ButtonCap;
            if (cap == null) cap = btnGO.transform.Find("ButtonCap") ?? btnGO.transform.Find("Cap");
            if (cap != null)
            {
                Transform oldCapModel = cap.Find("Model_BangunRuang_Cap");
                if (oldCapModel != null) UnityEngine.Object.DestroyImmediate(oldCapModel.gameObject);

                var capRend = cap.GetComponent<MeshRenderer>();
                if (capRend != null)
                {
                    Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    var capMat = new Material(s);
                    capMat.name = $"Mat_Cap_{shape}";
                    capMat.color = templateCol;
                    if (capMat.HasProperty("_BaseColor")) capMat.SetColor("_BaseColor", templateCol);
                    capMat.SetFloat("_Smoothness", 0.5f);
                    capRend.sharedMaterial = capMat;
                }
            }

            Transform baseTr = btnGO.transform.Find("ButtonBase") ?? btnGO.transform.Find("Base");
            if (baseTr != null)
            {
                var baseRend = baseTr.GetComponent<MeshRenderer>();
                if (baseRend != null)
                {
                    Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    var baseMat = new Material(s);
                    baseMat.name = "Mat_ButtonBase_Dark";
                    var colDark = new Color(0.12f, 0.13f, 0.15f);
                    baseMat.color = colDark;
                    if (baseMat.HasProperty("_BaseColor")) baseMat.SetColor("_BaseColor", colDark);
                    baseMat.SetFloat("_Smoothness", 0.3f);
                    baseRend.sharedMaterial = baseMat;
                }
            }

            // POIN 4B: Buat Ubin (Floor Tile) di bawah tombol dengan tulisan nama bentuk ("BOLA", "KUBUS", dsb.)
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

            // Material Ubin Sesuai Warna Template
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var tileMat = new Material(litShader);
            tileMat.name = $"Mat_Tile_{shape}";
            tileMat.color = templateCol;
            if (tileMat.HasProperty("_BaseColor")) tileMat.SetColor("_BaseColor", templateCol);
            if (tileMat.HasProperty("_Smoothness")) tileMat.SetFloat("_Smoothness", 0.4f);
            tileGO.GetComponent<MeshRenderer>().sharedMaterial = tileMat;

            // Tulisan Nama Bentuk di Permukaan Ubin (Menghadap ke atas X = 90)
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

            textTr.localPosition = new Vector3(0f, 0.55f, -0.35f);
            textTr.localRotation = Quaternion.Euler(90f, 0f, 0f);
            textTr.localScale = new Vector3(0.4f, 0.4f, 0.4f);

            var tmp = textGO.GetComponent<TextMeshPro>();
            if (tmp == null) tmp = textGO.AddComponent<TextMeshPro>();
            tmp.text = $"<b>{BangunRuangMetadata.GetIndonesianName(shape)}</b>";
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 7f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.black; // Kontras tajam di atas ubin berwarna template

            btn.ShowWorldUI = false;
            return btn;
        }

        private static void SetupEndStationCheckpoint(GameObject sectionGO)
        {
            Transform endPlatform = sectionGO.transform.Find("End_Station_Platform");
            if (endPlatform == null) return;

            Transform existingCP = endPlatform.Find("Checkpoint_1_Fase1End");
            if (existingCP == null)
            {
                var cpGO = new GameObject("Checkpoint_1_Fase1End");
                cpGO.transform.SetParent(endPlatform, false);
                cpGO.transform.localPosition = new Vector3(0f, 1.0f, 4.0f);

                var cpCol = cpGO.AddComponent<BoxCollider>();
                cpCol.isTrigger = true;
                cpCol.size = new Vector3(14f, 4f, 8f);

                var cp = cpGO.AddComponent<SimpleCheckpoint>();
                var so = new SerializedObject(cp);
                so.FindProperty("checkpointIndex").intValue = 1;
                so.FindProperty("isInitialCheckpoint").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetupCharacters(
            Vector3 startStationPos,
            out GameObject polyGO,
            out GameObject ollyGO,
            out PolyController polyCtrl,
            out OllyController ollyCtrl)
        {
            var polyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PolyPrefabPath);
            var ollyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OllyPrefabPath);

            polyGO = UnityEngine.Object.Instantiate(polyPrefab, startStationPos + new Vector3(-2.5f, 0.5f, -2.5f), Quaternion.identity);
            polyGO.name = "Poly";
            polyCtrl = polyGO.GetComponent<PolyController>();

            ollyGO = UnityEngine.Object.Instantiate(ollyPrefab, startStationPos + new Vector3(2.5f, 0.5f, -2.5f), Quaternion.identity);
            ollyGO.name = "Olly";
            ollyCtrl = ollyGO.GetComponent<OllyController>();

            var cpStartGO = new GameObject("Checkpoint_0_Start");
            cpStartGO.transform.position = startStationPos + Vector3.up * 0.5f;
            var cpStartCol = cpStartGO.AddComponent<BoxCollider>();
            cpStartCol.isTrigger = true;
            cpStartCol.size = new Vector3(14f, 4f, 12f);
            var cpStart = cpStartGO.AddComponent<SimpleCheckpoint>();
            var so = new SerializedObject(cpStart);
            so.FindProperty("checkpointIndex").intValue = 0;
            so.FindProperty("isInitialCheckpoint").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            var gmGO = new GameObject("GameManager");
            var coopInput = gmGO.AddComponent<CoopInputManager>();
            var ciSO = new SerializedObject(coopInput);
            ciSO.FindProperty("polyController").objectReferenceValue = polyCtrl;
            ciSO.FindProperty("polyPlayerInput").objectReferenceValue = polyGO.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            ciSO.FindProperty("ollyController").objectReferenceValue = ollyCtrl;
            ciSO.FindProperty("ollyPlayerInput").objectReferenceValue = ollyGO.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            ciSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupSplitScreen(GameObject poly, GameObject olly, PolyController polyCtrl, OllyController ollyCtrl)
        {
            var splitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SplitScreenPrefabPath);
            if (splitPrefab != null)
            {
                var splitSystem = UnityEngine.Object.Instantiate(splitPrefab);
                splitSystem.name = "CoopSplitScreen_System";
            }
        }

        private static void SetupUI()
        {
            var pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuPrefabPath);
            if (pausePrefab != null)
            {
                var pauseGO = UnityEngine.Object.Instantiate(pausePrefab);
                pauseGO.name = "PauseMenuCanvas";
            }

            if (UnityEngine.Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var esGO = new GameObject("EventSystem");
                esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            var hudGO = new GameObject("VehicleOperatingHUD");
            hudGO.AddComponent<VehicleOperatingHUD>();
        }

        private static void SetupAtmosphere()
        {
            var lightGO = new GameObject("Directional Light");
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.98f, 0.92f);
            light.intensity = 1.25f;
            lightGO.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.50f, 0.60f);
            RenderSettings.ambientEquatorColor = new Color(0.35f, 0.40f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.15f, 0.18f, 0.22f);

            var floorGO = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floorGO.name = "Arena_Floor";
            floorGO.transform.position = new Vector3(29f, -0.5f, 130f);
            floorGO.transform.localScale = new Vector3(25f, 1f, 35f);

            var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            floorMat.name = "Mat_ArenaFloor";
            var floorCol = new Color(0.14f, 0.16f, 0.20f);
            floorMat.color = floorCol;
            if (floorMat.HasProperty("_BaseColor")) floorMat.SetColor("_BaseColor", floorCol);
            floorMat.SetFloat("_Smoothness", 0.05f);
            floorGO.GetComponent<MeshRenderer>().sharedMaterial = floorMat;
        }

        private static void SetupSafetyKillZone()
        {
            var killZoneGO = new GameObject("SafetyKillZone");
            killZoneGO.transform.position = new Vector3(29f, -12f, 130f);
            var col = killZoneGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(500f, 10f, 800f);
            killZoneGO.AddComponent<WaterHazard>();
        }

        private static void SetupStudyMonumentAndUI(GameObject sectionGO)
        {
            const string prefabDir = "Assets/Assets/Prefabs/StudyMonument";
            const string matDir = "Assets/Assets/Prefabs/StudyMonument/Materials";

            var islandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{prefabDir}/Study_Island_System.prefab");
            var canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{prefabDir}/StudyGuideCanvas.prefab");
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>($"{matDir}/Mat_StudyIsland_Floor.mat");

            if (islandPrefab == null || canvasPrefab == null)
            {
                Debug.LogWarning("[Chapter2RevisiBuilder] Prefab StudyMonument tidak ditemukan! Lewati setup monumen.");
                return;
            }

            var existingIsland = GameObject.Find("Study_Island");
            if (existingIsland != null) UnityEngine.Object.DestroyImmediate(existingIsland);
            var existingWalkway = GameObject.Find("Walkway_To_StudyIsland");
            if (existingWalkway != null) UnityEngine.Object.DestroyImmediate(existingWalkway);
            var existingCanvas = GameObject.Find("StudyGuideCanvas");
            if (existingCanvas != null) UnityEngine.Object.DestroyImmediate(existingCanvas);

            // 1. Buat Study Island di koordinat selatan Start_Station_Platform
            var islandInstance = PrefabUtility.InstantiatePrefab(islandPrefab) as GameObject;
            islandInstance.name = "Study_Island";
            islandInstance.transform.position = new Vector3(18.5f, 0f, 59.5f);
            islandInstance.transform.rotation = Quaternion.identity;

            // Sesuaikan plakat untuk Chapter 2 (Bangun Ruang)
            var plaque = islandInstance.transform.Find("Tugu_Monumen_Geometri/Monument_Plaque/Text_TMP");
            if (plaque != null)
            {
                var tmp = plaque.GetComponent<TextMeshPro>();
                if (tmp != null)
                {
                    tmp.text = "MONUMEN BANGUN RUANG\n<size=70%>Lakukan Slam pada Tombol</size>";
                }
            }

            var monument = islandInstance.GetComponentInChildren<GeometryStudyMonument>();
            var slamBtn = islandInstance.GetComponentInChildren<SlamButton>();
            if (monument != null && slamBtn != null)
            {
                monument.LinkedButton = slamBtn;
            }

            // 2. Jembatan Penghubung (Walkway) antara Stasiun A dan Pulau Belajar
            var walkwayGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walkwayGO.name = "Walkway_To_StudyIsland";
            walkwayGO.transform.position = new Vector3(18.5f, -0.2f, 67.0f);
            walkwayGO.transform.localScale = new Vector3(2.5f, 0.4f, 6.0f);
            if (floorMat != null)
            {
                walkwayGO.GetComponent<Renderer>().sharedMaterial = floorMat;
            }

            // 3. Instansiasi Canvas Materi UI Ensiklopedia 3D
            var canvasInstance = PrefabUtility.InstantiatePrefab(canvasPrefab) as GameObject;
            canvasInstance.name = "StudyGuideCanvas";
            var studyUI = canvasInstance.GetComponent<GeometryStudyGuideUI>();
            if (studyUI != null)
            {
                var so = new SerializedObject(studyUI);
                var pMode = so.FindProperty("studyMode");
                if (pMode != null)
                {
                    pMode.enumValueIndex = 2; // BangunRuang3D
                }
                so.ApplyModifiedProperties();
            }

            Debug.Log("<color=lime>[Chapter2RevisiBuilder]</color> Pulau Belajar, Tugu Bangun Ruang, Tombol Slam, dan Canvas Materi 3D berhasil dipasang!");
        }

        private static Dictionary<string, Material> CreatePaletteMaterials()
        {
            var dict = new Dictionary<string, Material>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material CreateMat(string name, Color color, float emissionMult = 0.35f)
            {
                var mat = new Material(shader) { name = name };
                mat.color = color;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * emissionMult);
                mat.SetFloat("_Smoothness", 0.35f);
                return mat;
            }

            dict["Lime"] = CreateMat("Mat_Palette_Lime", ColorLime, 0.6f);
            dict["Emerald"] = CreateMat("Mat_Palette_Emerald", ColorEmerald, 0.4f);
            dict["Pink"] = CreateMat("Mat_Palette_Pink", ColorPink, 0.5f);
            dict["Purple"] = CreateMat("Mat_Palette_Purple", ColorPurple, 0.45f);

            return dict;
        }
    }
}
