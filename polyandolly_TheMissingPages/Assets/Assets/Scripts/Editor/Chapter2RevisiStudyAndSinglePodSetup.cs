using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Chapter1.Common;
using Chapter1.GlassBridge;
using Chapter1.StudyMonument;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;

namespace PolyAndOlly.EditorTools
{
    public static class Chapter2RevisiStudyAndSinglePodSetup
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        public const string PrefabDir = "Assets/Assets/Prefabs/StudyMonument";
        public const string StudyCirclePrefabPath = "Assets/Assets/Prefabs/StudyMonument/PhaseStudyCircle_System.prefab";
        public const string PauseMenuPrefabPath = "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab";
        public const string Materi1Path = "Assets/Assets/Prefabs/materi/ch_2/bangunruang_1.jpg";
        public const string Materi2Path = "Assets/Assets/Prefabs/materi/ch_2/bangunruang_2.jpg";

        [MenuItem("Tools/Poly & Olly/Chapter 2: Upgrade PhaseStudyCircle to Ch1 Design (Non-Destructive)", priority = 19)]
        public static void UpgradeChapter2StudyCirclesNonDestructive()
        {
            CreateOrUpdateStudyCirclePrefab();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath && File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            int updated = 0;
            foreach (var gate in UnityEngine.Object.FindObjectsByType<PhaseCheckpointGateController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (gate == null || gate.gameObject.scene != scene) continue;
                if (PrefabUtility.IsPartOfPrefabInstance(gate.gameObject))
                {
                    foreach (Transform child in gate.GetComponentsInChildren<Transform>(true))
                    {
                        if (child.name == "DiscMesh" || child.name == "GlowRing" || child.name == "StonePedestal_Rim")
                        {
                            var mf = child.GetComponent<MeshFilter>();
                            var mr = child.GetComponent<MeshRenderer>();
                            if (mf != null) PrefabUtility.RevertPropertyOverride(new SerializedObject(mf).FindProperty("m_Mesh"), InteractionMode.AutomatedAction);
                            if (mr != null) PrefabUtility.RevertPropertyOverride(new SerializedObject(mr).FindProperty("m_Materials"), InteractionMode.AutomatedAction);
                        }
                    }
                }
                ApplyChapter1DesignToStudyCircle(gate.gameObject);
                EditorUtility.SetDirty(gate.gameObject);
                updated++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"<color=green>[Chapter2RevisiSetup]</color> Upgrade PhaseStudyCircle non-destruktif selesai: {updated} objek di {ScenePath}");
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2: Apply Study Circles & Single Pod Middle Lane", priority = 18)]
        public static void ApplyAll()
        {
            EnsureTexturesImportedAsSprites();
            CreateOrUpdateStudyCirclePrefab();
            ApplyToChapter2Scene();
        }

        public static void EnsureTexturesImportedAsSprites()
        {
            // Meta files sudah dikonfigurasi sebagai Sprite (2D and UI)
            AssetDatabase.Refresh();
        }

        public static GameObject CreateOrUpdateStudyCirclePrefab()
        {
            if (!Directory.Exists(PrefabDir))
            {
                Directory.CreateDirectory(PrefabDir);
            }

            GameObject root;
            bool loadedExisting = File.Exists(StudyCirclePrefabPath);
            if (loadedExisting)
            {
                root = PrefabUtility.LoadPrefabContents(StudyCirclePrefabPath);
                ApplyChapter1DesignToStudyCircle(root);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, StudyCirclePrefabPath);
                PrefabUtility.UnloadPrefabContents(root);
                AssetDatabase.SaveAssets();
                Debug.Log($"<color=green>[Chapter2RevisiSetup]</color> Prefab berhasil diperbarui ke gaya Chapter 1: {StudyCirclePrefabPath}");
                return saved;
            }

            root = new GameObject("PhaseStudyCircle_System");

            // Lingkaran Kiri (Poly - Cyan)
            CheckpointCircleZone padLeft = CreateCirclePad(root.transform, "CirclePad_Left", new Vector3(-2.5f, 0.02f, 0f), new Color(0.1f, 0.85f, 1.0f));

            // Lingkaran Kanan (Olly - Amber/Orange)
            CheckpointCircleZone padRight = CreateCirclePad(root.transform, "CirclePad_Right", new Vector3(2.5f, 0.02f, 0f), new Color(1.0f, 0.65f, 0.1f));

            // PhaseCheckpointGateController
            PhaseCheckpointGateController controller = root.AddComponent<PhaseCheckpointGateController>();
            controller.SetupController(0, null, null, padLeft, padRight);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, StudyCirclePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=green>[Chapter2RevisiSetup]</color> Prefab berhasil dibuat/disimpan di: {StudyCirclePrefabPath}");
            return prefab;
        }

        public static void ApplyChapter1DesignToStudyCircle(GameObject circleRoot)
        {
            if (circleRoot == null) return;
            StyleSinglePadToChapter1(circleRoot.transform.Find("CirclePad_Left"), "CirclePad_Left", new Color(0.1f, 0.85f, 1.0f));
            StyleSinglePadToChapter1(circleRoot.transform.Find("CirclePad_Right"), "CirclePad_Right", new Color(1.0f, 0.65f, 0.1f));
        }

        private static void StyleSinglePadToChapter1(Transform padTf, string padName, Color padColor)
        {
            if (padTf == null) return;

            Mesh pedestalMesh = LoadFirstMesh("Assets/TearawayJungleKit/MechanicsKit/Models/M_Ch1_CirclePad_Pedestal.fbx");
            Mesh glowRingMesh = LoadFirstMesh("Assets/TearawayJungleKit/MechanicsKit/Models/M_Ch1_CirclePad_GlowRing.fbx");
            Material sandDkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayJungleKit/Materials/Mat_J_Temple_SandDk.mat");
            Material stoneDarkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Chapter1/StoneTheme/Mat_Stone_BlockDark.mat");

            Material discMat = EnsurePersistentStudyMat($"Mat_{padName}", new Color(padColor.r * 0.35f, padColor.g * 0.35f, padColor.b * 0.35f), isGlow: false);
            Material ringMat = EnsurePersistentStudyMat($"Mat_Ring_{padName}", padColor, isGlow: true);

            Transform discTf = padTf.Find("DiscMesh");
            if (discTf != null)
            {
                discTf.localPosition = Vector3.zero;
                discTf.localRotation = Quaternion.identity;
                discTf.localScale = new Vector3(2.40f, 0.03f, 2.40f);
                if (pedestalMesh != null) GetOrAddComponent<MeshFilter>(discTf.gameObject).sharedMesh = pedestalMesh;
                var dMr = GetOrAddComponent<MeshRenderer>(discTf.gameObject);
                dMr.sharedMaterials = sandDkMat != null ? new[] { discMat, sandDkMat } : new[] { discMat };
                EditorUtility.SetDirty(discTf.gameObject);
            }

            Renderer ringRend = null;
            Transform ringTf = padTf.Find("GlowRing");
            if (ringTf != null)
            {
                ringTf.localPosition = new Vector3(0f, 0.02f, 0f);
                ringTf.localRotation = Quaternion.identity;
                ringTf.localScale = new Vector3(2.60f, 0.02f, 2.60f);
                if (glowRingMesh != null) GetOrAddComponent<MeshFilter>(ringTf.gameObject).sharedMesh = glowRingMesh;
                ringRend = GetOrAddComponent<MeshRenderer>(ringTf.gameObject);
                ringRend.sharedMaterials = new[] { ringMat };
                EditorUtility.SetDirty(ringTf.gameObject);
            }

            Transform rimTf = padTf.Find("StonePedestal_Rim");
            if (rimTf == null)
            {
                var rimGo = new GameObject("StonePedestal_Rim");
                rimGo.transform.SetParent(padTf, false);
                rimTf = rimGo.transform;
            }
            rimTf.localPosition = new Vector3(0f, -0.02f, 0f);
            rimTf.localRotation = Quaternion.identity;
            rimTf.localScale = new Vector3(2.75f, 0.04f, 2.75f);
            foreach (var col in rimTf.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(col);
            if (pedestalMesh != null) GetOrAddComponent<MeshFilter>(rimTf.gameObject).sharedMesh = pedestalMesh;
            var rimMr = GetOrAddComponent<MeshRenderer>(rimTf.gameObject);
            if (stoneDarkMat != null && sandDkMat != null)
                rimMr.sharedMaterials = new[] { stoneDarkMat, sandDkMat };
            else if (stoneDarkMat != null)
                rimMr.sharedMaterials = new[] { stoneDarkMat };
            EditorUtility.SetDirty(rimTf.gameObject);

            var zone = padTf.GetComponent<CheckpointCircleZone>();
            if (zone != null && ringRend != null)
            {
                zone.ConfigureVisual(ringRend, padColor, new Color(0.2f, 1.0f, 0.35f, 1.0f));
                EditorUtility.SetDirty(zone);
            }
        }

        private static Mesh LoadFirstMesh(string assetPath)
        {
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (m != null) return m;
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (sub is Mesh sm) return sm;
            }
            return null;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static Material EnsurePersistentStudyMat(string matName, Color color, bool isGlow)
        {
            string matDir = $"{PrefabDir}/Materials";
            if (!Directory.Exists(matDir)) Directory.CreateDirectory(matDir);
            string path = $"{matDir}/{matName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Material created = isGlow
                ? CreateUnlitGlowMaterial(matName, color)
                : CreateLitColorMaterial(matName, color, 0.25f, 0.0f);
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static CheckpointCircleZone CreateCirclePad(Transform parent, string name, Vector3 localPos, Color padColor)
        {
            GameObject padGO = new GameObject(name);
            padGO.transform.SetParent(parent, false);
            padGO.transform.localPosition = localPos;

            // Base Disc Tipis di Lantai
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "DiscMesh";
            disc.transform.SetParent(padGO.transform, false);
            UnityEngine.Object.DestroyImmediate(disc.GetComponent<Collider>());

            // Ring Neon di Pinggir Lingkaran
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "GlowRing";
            ring.transform.SetParent(padGO.transform, false);
            UnityEngine.Object.DestroyImmediate(ring.GetComponent<Collider>());

            // Trigger Collider untuk Pemain
            BoxCollider triggerCol = padGO.AddComponent<BoxCollider>();
            triggerCol.isTrigger = true;
            triggerCol.center = new Vector3(0f, 0.75f, 0f);
            triggerCol.size = new Vector3(2.4f, 1.5f, 2.4f);

            // INI REVISI DARI DOSEN, JANGAN DIUBAH! (Tanpa tulisan "BERDIRI DI SINI" pada Circle Pad)
            CheckpointCircleZone zone = padGO.AddComponent<CheckpointCircleZone>();
            StyleSinglePadToChapter1(padGO.transform, name, padColor);

            return zone;
        }

        private static Material CreateLitColorMaterial(string name, Color color, float smoothness = 0.20f, float metallic = 0.0f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.name = name;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        private static Material CreateUnlitGlowMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            Material mat = new Material(shader);
            mat.name = name;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        public static void ApplyToChapter2Scene()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Debug.Log("<color=cyan>[Chapter2RevisiSetup]</color> Memproses scene SC_Chapter2-Revisi...");

            // 1. HAPUS Study_Island & Walkway_To_StudyIsland
            var studyIsland = GameObject.Find("Study_Island");
            if (studyIsland != null)
            {
                UnityEngine.Object.DestroyImmediate(studyIsland);
                Debug.Log("<color=yellow>[Chapter2RevisiSetup]</color> Study_Island berhasil dihapus!");
            }
            var walkway = GameObject.Find("Walkway_To_StudyIsland");
            if (walkway != null)
            {
                UnityEngine.Object.DestroyImmediate(walkway);
                Debug.Log("<color=yellow>[Chapter2RevisiSetup]</color> Walkway_To_StudyIsland berhasil dihapus!");
            }

            // 2. REFRESH PauseMenuCanvas DARI PREFAB TERBARU (Fullscreen Jurnal + Shortcut Y)
            var existingPause = GameObject.Find("PauseMenuCanvas");
            if (existingPause != null)
            {
                UnityEngine.Object.DestroyImmediate(existingPause);
            }
            var pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuPrefabPath);
            if (pausePrefab != null)
            {
                var pauseGO = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab);
                pauseGO.name = "PauseMenuCanvas";
            }

            // 3. REFRESH StudyGuideCanvas (Fullscreen + (X) TUTUP + preserveAspect)
            Chapter1RevisiBuilder.CreateStudyGuideUICanvas();

            // Load Sprite Materi Bangun Ruang
            Sprite spriteMateri1 = AssetDatabase.LoadAssetAtPath<Sprite>(Materi1Path);
            Sprite spriteMateri2 = AssetDatabase.LoadAssetAtPath<Sprite>(Materi2Path);

            if (spriteMateri1 == null || spriteMateri2 == null)
            {
                EnsureTexturesImportedAsSprites();
                spriteMateri1 = AssetDatabase.LoadAssetAtPath<Sprite>(Materi1Path);
                spriteMateri2 = AssetDatabase.LoadAssetAtPath<Sprite>(Materi2Path);
            }

            GameObject studyCirclePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StudyCirclePrefabPath);
            if (studyCirclePrefab == null)
            {
                studyCirclePrefab = CreateOrUpdateStudyCirclePrefab();
            }

            // Reposisi spawn awal karakter agar tidak langsung menginjak lingkaran saat game start
            var polyGO = GameObject.Find("Poly");
            if (polyGO != null) polyGO.transform.position = new Vector3(15.5f, 0.5f, 72.0f);
            var ollyGO = GameObject.Find("Olly");
            if (ollyGO != null) ollyGO.transform.position = new Vector3(20.5f, 0.5f, 72.0f);

            var cp0 = GameObject.Find("Checkpoint_0_Start")?.GetComponent<SimpleCheckpoint>();
            if (cp0 != null)
            {
                var sp1 = cp0.transform.Find("Spawn_P1");
                if (sp1 == null)
                {
                    var sp1GO = new GameObject("Spawn_P1");
                    sp1GO.transform.SetParent(cp0.transform, false);
                    sp1 = sp1GO.transform;
                }
                sp1.position = new Vector3(15.5f, 0.5f, 72.0f);

                var sp2 = cp0.transform.Find("Spawn_P2");
                if (sp2 == null)
                {
                    var sp2GO = new GameObject("Spawn_P2");
                    sp2GO.transform.SetParent(cp0.transform, false);
                    sp2 = sp2GO.transform;
                }
                sp2.position = new Vector3(20.5f, 0.5f, 72.0f);

                var soCP = new SerializedObject(cp0);
                soCP.FindProperty("spawnPointPlayer1").objectReferenceValue = sp1;
                soCP.FindProperty("spawnPointPlayer2").objectReferenceValue = sp2;
                soCP.ApplyModifiedProperties();
            }

            // 4. KONFIGURASI FASE 1: 1 Kapsul di Jalur Tengah (Lane 1) + Lingkaran Materi Fase 1
            var fase1GO = GameObject.Find("Capsule_Ride_Section");
            if (fase1GO != null)
            {
                // Hapus Capsule_Pod_2 di Fase 1 jika ada
                var pod2Tr = fase1GO.transform.Find("Capsule_Pod_2");
                if (pod2Tr != null)
                {
                    UnityEngine.Object.DestroyImmediate(pod2Tr.gameObject);
                    Debug.Log("<color=yellow>[Chapter2RevisiSetup]</color> Fase 1: Capsule_Pod_2 berhasil dihapus!");
                }

                // Ambil atau posisikan Capsule_Pod_1 di Jalur Tengah (Lane 1)
                var pod1Tr = fase1GO.transform.Find("Capsule_Pod_1");
                CapsulePodVehicle pod1Fase1 = null;
                var trackFase1 = fase1GO.GetComponentInChildren<CurvedPathTrack>();

                if (pod1Tr != null)
                {
                    pod1Fase1 = pod1Tr.GetComponent<CapsulePodVehicle>();
                    if (pod1Fase1 != null)
                    {
                        pod1Fase1.InitialStartLane = 1;
                        Vector3 midStartPos = trackFase1 != null 
                            ? trackFase1.GetPointOnTrack(0f, 1f, out Vector3 fwd) 
                            : new Vector3(18f, 0.4f, 78f);
                        pod1Fase1.transform.position = midStartPos;
                        pod1Fase1.SetStationAnchor(midStartPos, pod1Fase1.transform.rotation, 0f);
                    }
                }

                // Pasang / Update PhaseStudyCircle_System di Fase 1 Start
                var existingGate1 = fase1GO.transform.Find("PhaseStudyCircle_System");
                if (existingGate1 != null) UnityEngine.Object.DestroyImmediate(existingGate1.gameObject);

                var gate1Instance = (GameObject)PrefabUtility.InstantiatePrefab(studyCirclePrefab, fase1GO.transform);
                gate1Instance.name = "PhaseStudyCircle_System";
                gate1Instance.transform.position = new Vector3(18.0f, 0.2f, 75.5f);
                gate1Instance.transform.rotation = Quaternion.identity;

                var gateCtrl1 = gate1Instance.GetComponent<PhaseCheckpointGateController>();
                if (gateCtrl1 != null)
                {
                    var serializedGate = new SerializedObject(gateCtrl1);
                    serializedGate.FindProperty("phaseIndex").intValue = 0;

                    var mProp = serializedGate.FindProperty("materiFase");
                    mProp.FindPropertyRelative("idMateri").stringValue = "Materi_Fase1";
                    mProp.FindPropertyRelative("judulMateri").stringValue = "MATERI BANGUN RUANG: KUBUS, BALOK, TABUNG";
                    var pagesProp = mProp.FindPropertyRelative("gambarHalaman");
                    pagesProp.ClearArray();
                    if (spriteMateri1 != null)
                    {
                        pagesProp.InsertArrayElementAtIndex(0);
                        pagesProp.GetArrayElementAtIndex(0).objectReferenceValue = spriteMateri1;
                    }
                    mProp.FindPropertyRelative("jumlahHalaman").intValue = 1;

                    // Sambungkan lockedCapsules
                    var lockedCapsProp = serializedGate.FindProperty("lockedCapsules");
                    lockedCapsProp.ClearArray();
                    if (pod1Fase1 != null)
                    {
                        lockedCapsProp.InsertArrayElementAtIndex(0);
                        lockedCapsProp.GetArrayElementAtIndex(0).objectReferenceValue = pod1Fase1;
                    }

                    serializedGate.ApplyModifiedProperties();

                    if (pod1Fase1 != null)
                    {
                        var soPod = new SerializedObject(pod1Fase1);
                        soPod.FindProperty("requiredStudyGate").objectReferenceValue = gateCtrl1;
                        soPod.FindProperty("initialStartLane").intValue = 1;
                        soPod.ApplyModifiedProperties();
                        pod1Fase1.SetLocked(true, "Materi Belum Dibaca");
                    }
                }

                // Perbarui CapsuleRideCoopManager Fase 1
                var coopFase1 = fase1GO.GetComponent<CapsuleRideCoopManager>();
                if (coopFase1 != null)
                {
                    var soCoop = new SerializedObject(coopFase1);
                    soCoop.FindProperty("pod1").objectReferenceValue = pod1Fase1;
                    soCoop.FindProperty("pod2").objectReferenceValue = null;
                    soCoop.ApplyModifiedProperties();
                    coopFase1.ResolveReferences();
                }
            }

            // 5. KONFIGURASI FASE 2: 1 Kapsul di Jalur Tengah (Lane 1) + Lingkaran Materi Fase 2
            var fase2GO = GameObject.Find("Capsule_Ride_Section_Fase2");
            if (fase2GO != null)
            {
                // Hapus Capsule_Pod_2 di Fase 2 jika ada
                var pod2Tr = fase2GO.transform.Find("Capsule_Pod_2");
                if (pod2Tr != null)
                {
                    UnityEngine.Object.DestroyImmediate(pod2Tr.gameObject);
                    Debug.Log("<color=yellow>[Chapter2RevisiSetup]</color> Fase 2: Capsule_Pod_2 berhasil dihapus!");
                }

                // Ambil atau posisikan Capsule_Pod_1 di Jalur Tengah (Lane 1)
                var pod1Tr = fase2GO.transform.Find("Capsule_Pod_1");
                CapsulePodVehicle pod1Fase2 = null;
                var trackFase2 = fase2GO.GetComponentInChildren<CurvedPathTrack>();

                if (pod1Tr != null)
                {
                    pod1Fase2 = pod1Tr.GetComponent<CapsulePodVehicle>();
                    if (pod1Fase2 != null)
                    {
                        pod1Fase2.InitialStartLane = 1;
                        Vector3 midStartPos = trackFase2 != null 
                            ? trackFase2.GetPointOnTrack(0f, 1f, out Vector3 fwd) 
                            : new Vector3(57f, 0.4f, 474f);
                        pod1Fase2.transform.position = midStartPos;
                        pod1Fase2.SetStationAnchor(midStartPos, pod1Fase2.transform.rotation, 0f);
                    }
                }

                // Pasang / Update PhaseStudyCircle_System di Fase 2 Start
                var existingGate2 = fase2GO.transform.Find("PhaseStudyCircle_System");
                if (existingGate2 != null) UnityEngine.Object.DestroyImmediate(existingGate2.gameObject);

                var gate2Instance = (GameObject)PrefabUtility.InstantiatePrefab(studyCirclePrefab, fase2GO.transform);
                gate2Instance.name = "PhaseStudyCircle_System";
                gate2Instance.transform.position = new Vector3(57.0f, 0.2f, 470.0f);
                gate2Instance.transform.rotation = Quaternion.identity;

                var gateCtrl2 = gate2Instance.GetComponent<PhaseCheckpointGateController>();
                if (gateCtrl2 != null)
                {
                    var serializedGate = new SerializedObject(gateCtrl2);
                    serializedGate.FindProperty("phaseIndex").intValue = 1;

                    var mProp = serializedGate.FindProperty("materiFase");
                    mProp.FindPropertyRelative("idMateri").stringValue = "Materi_Fase2";
                    mProp.FindPropertyRelative("judulMateri").stringValue = "MATERI BANGUN RUANG: BOLA, KERUCUT, LIMAS";
                    var pagesProp = mProp.FindPropertyRelative("gambarHalaman");
                    pagesProp.ClearArray();
                    if (spriteMateri2 != null)
                    {
                        pagesProp.InsertArrayElementAtIndex(0);
                        pagesProp.GetArrayElementAtIndex(0).objectReferenceValue = spriteMateri2;
                    }
                    mProp.FindPropertyRelative("jumlahHalaman").intValue = 1;

                    // Sambungkan lockedCapsules
                    var lockedCapsProp = serializedGate.FindProperty("lockedCapsules");
                    lockedCapsProp.ClearArray();
                    if (pod1Fase2 != null)
                    {
                        lockedCapsProp.InsertArrayElementAtIndex(0);
                        lockedCapsProp.GetArrayElementAtIndex(0).objectReferenceValue = pod1Fase2;
                    }

                    serializedGate.ApplyModifiedProperties();

                    if (pod1Fase2 != null)
                    {
                        var soPod = new SerializedObject(pod1Fase2);
                        soPod.FindProperty("requiredStudyGate").objectReferenceValue = gateCtrl2;
                        soPod.FindProperty("initialStartLane").intValue = 1;
                        soPod.ApplyModifiedProperties();
                        pod1Fase2.SetLocked(true, "Materi Belum Dibaca");
                    }
                }

                // Perbarui CapsuleRideCoopManager Fase 2
                var coopFase2 = fase2GO.GetComponent<CapsuleRideCoopManager>();
                if (coopFase2 != null)
                {
                    var soCoop = new SerializedObject(coopFase2);
                    soCoop.FindProperty("pod1").objectReferenceValue = pod1Fase2;
                    soCoop.FindProperty("pod2").objectReferenceValue = null;
                    soCoop.ApplyModifiedProperties();
                    coopFase2.ResolveReferences();
                }
            }

            // 6. KONFIGURASI FASE 3: Dual Track (Tetap 2 Kapsul A & B) + Lingkaran Materi Fase 3 (2 Halaman Review)
            var fase3GO = GameObject.Find("Capsule_Ride_Section_Fase3");
            if (fase3GO != null)
            {
                var existingGate3 = fase3GO.transform.Find("PhaseStudyCircle_System");
                if (existingGate3 != null) UnityEngine.Object.DestroyImmediate(existingGate3.gameObject);

                var gate3Instance = (GameObject)PrefabUtility.InstantiatePrefab(studyCirclePrefab, fase3GO.transform);
                gate3Instance.name = "PhaseStudyCircle_System";
                gate3Instance.transform.position = new Vector3(92.0f, 0.0f, 866.0f);
                gate3Instance.transform.rotation = Quaternion.identity;

                var podA = fase3GO.transform.Find("Capsule_Pod_Fase3_A")?.GetComponent<CapsulePodVehicle>();
                var podB = fase3GO.transform.Find("Capsule_Pod_Fase3_B")?.GetComponent<CapsulePodVehicle>();

                var gateCtrl3 = gate3Instance.GetComponent<PhaseCheckpointGateController>();
                if (gateCtrl3 != null)
                {
                    var serializedGate = new SerializedObject(gateCtrl3);
                    serializedGate.FindProperty("phaseIndex").intValue = 2;

                    var mProp = serializedGate.FindProperty("materiFase");
                    mProp.FindPropertyRelative("idMateri").stringValue = "Materi_Fase3";
                    mProp.FindPropertyRelative("judulMateri").stringValue = "EVALUASI MATERI BANGUN RUANG";
                    var pagesProp = mProp.FindPropertyRelative("gambarHalaman");
                    pagesProp.ClearArray();
                    int pageIdx = 0;
                    if (spriteMateri1 != null)
                    {
                        pagesProp.InsertArrayElementAtIndex(pageIdx);
                        pagesProp.GetArrayElementAtIndex(pageIdx).objectReferenceValue = spriteMateri1;
                        pageIdx++;
                    }
                    if (spriteMateri2 != null)
                    {
                        pagesProp.InsertArrayElementAtIndex(pageIdx);
                        pagesProp.GetArrayElementAtIndex(pageIdx).objectReferenceValue = spriteMateri2;
                        pageIdx++;
                    }
                    mProp.FindPropertyRelative("jumlahHalaman").intValue = pageIdx;

                    // Sambungkan kedua pod Fase 3
                    var lockedCapsProp = serializedGate.FindProperty("lockedCapsules");
                    lockedCapsProp.ClearArray();
                    int capIdx = 0;
                    if (podA != null)
                    {
                        lockedCapsProp.InsertArrayElementAtIndex(capIdx);
                        lockedCapsProp.GetArrayElementAtIndex(capIdx).objectReferenceValue = podA;
                        capIdx++;
                    }
                    if (podB != null)
                    {
                        lockedCapsProp.InsertArrayElementAtIndex(capIdx);
                        lockedCapsProp.GetArrayElementAtIndex(capIdx).objectReferenceValue = podB;
                        capIdx++;
                    }

                    serializedGate.ApplyModifiedProperties();

                    if (podA != null)
                    {
                        var soA = new SerializedObject(podA);
                        soA.FindProperty("requiredStudyGate").objectReferenceValue = gateCtrl3;
                        soA.ApplyModifiedProperties();
                        podA.SetLocked(true, "Materi Belum Dibaca");
                    }
                    if (podB != null)
                    {
                        var soB = new SerializedObject(podB);
                        soB.FindProperty("requiredStudyGate").objectReferenceValue = gateCtrl3;
                        soB.ApplyModifiedProperties();
                        podB.SetLocked(true, "Materi Belum Dibaca");
                    }
                }
            }

            // 7. SETUP TITIK SPAWN P1 & P2 BERSIH & TERPISAH DI SELURUH CHECKPOINT CHAPTER 2
            SetupAllCheckpointsSpawnPoints();

            // Simpan Scene dan Assets
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=lime><b>[Chapter2RevisiSetup] BERHASIL! Chapter 2 Revisi berhasil diperbarui dengan Lingkaran Co-op di 3 fase, 1 Kapsul di Jalur Tengah (Fase 1 & 2), dan penghapusan Study_Island!</b></color>");
        }

        public static void SetupAllCheckpointsSpawnPoints()
        {
            // Checkpoint 0 (Fase 1 Start)
            var cp0 = GameObject.Find("Checkpoint_0_Start")?.GetComponent<SimpleCheckpoint>();
            if (cp0 != null)
            {
                var p1 = EnsureChildTransform(cp0.transform, "Spawn_P1", new Vector3(15.5f, 0.5f, 69.0f), true);
                var p2 = EnsureChildTransform(cp0.transform, "Spawn_P2", new Vector3(20.5f, 0.5f, 69.0f), true);
                var so = new SerializedObject(cp0);
                so.FindProperty("checkpointIndex").intValue = 0;
                so.FindProperty("spawnPointPlayer1").objectReferenceValue = p1;
                so.FindProperty("spawnPointPlayer2").objectReferenceValue = p2;
                so.ApplyModifiedProperties();
            }

            // Checkpoint 1 (Fase 1 End / Fase 2 Entrance)
            var cp1 = GameObject.Find("Checkpoint_1_Fase1End")?.GetComponent<SimpleCheckpoint>();
            if (cp1 != null)
            {
                var p1 = EnsureChildTransform(cp1.transform, "Spawn_P1", new Vector3(17.5f, 0.5f, 466.0f), true);
                var p2 = EnsureChildTransform(cp1.transform, "Spawn_P2", new Vector3(22.5f, 0.5f, 466.0f), true);
                var so = new SerializedObject(cp1);
                so.FindProperty("checkpointIndex").intValue = 1;
                so.FindProperty("spawnPointPlayer1").objectReferenceValue = p1;
                so.FindProperty("spawnPointPlayer2").objectReferenceValue = p2;
                so.ApplyModifiedProperties();
            }

            // Checkpoint 2 (Fase 2 End / Fase 3 Entrance)
            var cp2 = GameObject.Find("Checkpoint_2_Fase2End")?.GetComponent<SimpleCheckpoint>();
            if (cp2 != null)
            {
                var p1 = EnsureChildTransform(cp2.transform, "Spawn_P1", new Vector3(56.5f, 0.5f, 862.0f), true);
                var p2 = EnsureChildTransform(cp2.transform, "Spawn_P2", new Vector3(61.5f, 0.5f, 862.0f), true);
                var so = new SerializedObject(cp2);
                so.FindProperty("checkpointIndex").intValue = 2;
                so.FindProperty("spawnPointPlayer1").objectReferenceValue = p1;
                so.FindProperty("spawnPointPlayer2").objectReferenceValue = p2;
                so.ApplyModifiedProperties();
            }

            // Checkpoint 3 (Final Station Platform di Z = 1405m)
            var cp3 = GameObject.Find("Checkpoint_3_Finish")?.GetComponent<SimpleCheckpoint>();
            if (cp3 != null)
            {
                var p1 = EnsureChildTransform(cp3.transform, "Spawn_P1", new Vector3(89.5f, 0.5f, 1403.0f), true);
                var p2 = EnsureChildTransform(cp3.transform, "Spawn_P2", new Vector3(94.5f, 0.5f, 1403.0f), true);
                var so = new SerializedObject(cp3);
                so.FindProperty("checkpointIndex").intValue = 3;
                so.FindProperty("spawnPointPlayer1").objectReferenceValue = p1;
                so.FindProperty("spawnPointPlayer2").objectReferenceValue = p2;
                so.ApplyModifiedProperties();
            }
        }

        private static Transform EnsureChildTransform(Transform parent, string name, Vector3 worldPos, bool useWorldPos)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                child = go.transform;
            }
            if (useWorldPos) child.position = worldPos;
            return child;
        }
    }
}
