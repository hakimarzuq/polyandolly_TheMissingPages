#if UNITY_EDITOR
using System.IO;
using Chapter1.Common;
using Chapter3.NetBuild;
using PolyAndOlly.ChapterFlow;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder prefab universal Portal & Potongan Kertas (3 base prefab + varian biome Ch. 1–5)
    /// serta installer otomatis loop masuk/keluar pada SC_Chapter3-Revisi.unity.
    /// Catatan: SC_Chapter2-Revisi.unity TIDAK disentuh — rekan tim cukup drag-and-drop varian Snow_Ch2!
    /// </summary>
    public static class ChapterPortalFlowSetupTool
    {
        private const string BasePrefabDir = "Assets/Prefabs/ChapterFlow";
        private const string VariantPrefabDir = "Assets/Prefabs/ChapterFlow/Variants";
        private const string MatDir = "Assets/Materials/ChapterFlow";
        private const string MeshArchPath = "Assets/Assets/Meshes/Chapter3Revisi/Mesh_CastleArchDoorway.asset";
        private const string MeshMortarPath = "Assets/Assets/Meshes/Chapter3Revisi/Mesh_CastleArchMortarBacking.asset";
        private const string Ch1PortalFbxPath = "Assets/Prefabs/ChapterFlow/Meshes/Ch1_Portal_JungleRoots.fbx";
        private const string Ch2PortalFbxPath = "Assets/Prefabs/ChapterFlow/Meshes/Ch2_Portal_Snow.fbx";
        private const string Ch3PortalFbxPath = "Assets/Prefabs/ChapterFlow/Meshes/Ch3_Portal_AridCanyon.fbx";
        private const string VortexTexPath = "Assets/Assets/Textures/Chapter3/Tex_CastlePortalVortex.png";
        private const string Ch1ScenePath = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        private const string Ch2ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        private const string Ch3ScenePath = "Assets/Scenes/SC_Chapter3-Revisi.unity";

        [MenuItem("Tools/Poly & Olly/Chapter Portal Flow/Build Base Prefabs & All 5 Biome Variants", priority = 10)]
        public static void BuildAllPrefabsAndVariants()
        {
            EnsureFolder(BasePrefabDir);
            EnsureFolder(VariantPrefabDir);
            EnsureFolder(MatDir);

            // 1. Base Prefabs (default AridCanyon_Ch3)
            var baseFrag = BuildPaperFragmentPrefab(
                $"{BasePrefabDir}/PF_ChapterPaperFragment.prefab",
                "PF_ChapterPaperFragment",
                ChapterPortalBiome.AridCanyon_Ch3,
                "page_template");

            var baseGate = BuildPortalGatePrefab(
                $"{BasePrefabDir}/PF_ChapterPortalGate.prefab",
                "PF_ChapterPortalGate",
                ChapterPortalBiome.AridCanyon_Ch3,
                "SC_Chapter4-Revisi");

            var baseArrival = BuildPortalArrivalPrefab(
                $"{BasePrefabDir}/PF_ChapterPortalArrival.prefab",
                "PF_ChapterPortalArrival",
                ChapterPortalBiome.AridCanyon_Ch3);

            // 2. Biome Variants sesuai alur Ch. 1–5
            // Ch. 1 (awal tetap SkyDropPodIntro -> akhir kertas + portal Jungle)
            BuildPaperFragmentPrefab($"{VariantPrefabDir}/PF_PaperFragment_Jungle_Ch1.prefab", "PF_PaperFragment_Jungle_Ch1", ChapterPortalBiome.Jungle_Ch1, "page_ch1");
            BuildPortalGatePrefab($"{VariantPrefabDir}/PF_PortalGate_Jungle_Ch1.prefab", "PF_PortalGate_Jungle_Ch1", ChapterPortalBiome.Jungle_Ch1, "SC_Chapter2-Revisi");

            // Ch. 2 (Snow — siap drag-and-drop oleh rekan tim, scene Ch. 2 TIDAK diubah!)
            BuildPortalArrivalPrefab($"{VariantPrefabDir}/PF_PortalArrival_Snow_Ch2.prefab", "PF_PortalArrival_Snow_Ch2", ChapterPortalBiome.Snow_Ch2);
            BuildPaperFragmentPrefab($"{VariantPrefabDir}/PF_PaperFragment_Snow_Ch2.prefab", "PF_PaperFragment_Snow_Ch2", ChapterPortalBiome.Snow_Ch2, "page_ch2");
            BuildPortalGatePrefab($"{VariantPrefabDir}/PF_PortalGate_Snow_Ch2.prefab", "PF_PortalGate_Snow_Ch2", ChapterPortalBiome.Snow_Ch2, "SC_Chapter3-Revisi");

            // Ch. 3 (Arid Canyon)
            BuildPortalArrivalPrefab($"{VariantPrefabDir}/PF_PortalArrival_AridCanyon_Ch3.prefab", "PF_PortalArrival_AridCanyon_Ch3", ChapterPortalBiome.AridCanyon_Ch3);
            BuildPaperFragmentPrefab($"{VariantPrefabDir}/PF_PaperFragment_AridCanyon_Ch3.prefab", "PF_PaperFragment_AridCanyon_Ch3", ChapterPortalBiome.AridCanyon_Ch3, "page_ch3");
            BuildPortalGatePrefab($"{VariantPrefabDir}/PF_PortalGate_AridCanyon_Ch3.prefab", "PF_PortalGate_AridCanyon_Ch3", ChapterPortalBiome.AridCanyon_Ch3, "SC_Chapter4-Revisi");

            // Ch. 4 (Misty Highland)
            BuildPortalArrivalPrefab($"{VariantPrefabDir}/PF_PortalArrival_MistyHighland_Ch4.prefab", "PF_PortalArrival_MistyHighland_Ch4", ChapterPortalBiome.MistyHighland_Ch4);
            BuildPaperFragmentPrefab($"{VariantPrefabDir}/PF_PaperFragment_MistyHighland_Ch4.prefab", "PF_PaperFragment_MistyHighland_Ch4", ChapterPortalBiome.MistyHighland_Ch4, "page_ch4");
            BuildPortalGatePrefab($"{VariantPrefabDir}/PF_PortalGate_MistyHighland_Ch4.prefab", "PF_PortalGate_MistyHighland_Ch4", ChapterPortalBiome.MistyHighland_Ch4, "SC_Chapter5-Revisi");

            // Ch. 5 (Cloud Citadel — awal portal, akhir sudah TheMissingPagesItem finale)
            BuildPortalArrivalPrefab($"{VariantPrefabDir}/PF_PortalArrival_CloudCitadel_Ch5.prefab", "PF_PortalArrival_CloudCitadel_Ch5", ChapterPortalBiome.CloudCitadel_Ch5);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=green>[ChapterPortalFlowSetupTool]</color> 3 base prefab ({baseFrag.name}, {baseGate.name}, {baseArrival.name}) + 12 varian biome Ch. 1–5 berhasil dibuat!");
        }

        [MenuItem("Tools/Poly & Olly/Chapter Portal Flow/Install Loop In SC_Chapter3-Revisi", priority = 20)]
        public static void InstallLoopInChapter3Scene()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{VariantPrefabDir}/PF_PortalArrival_AridCanyon_Ch3.prefab") == null)
            {
                BuildAllPrefabsAndVariants();
            }

            Scene scene = EditorSceneManager.OpenScene(Ch3ScenePath, OpenSceneMode.Single);

            // Hapus instance lama agar idempotent
            DestroyIfExists("ArrivalPortal_FromCh2");
            DestroyIfExists("PaperFragment_Ch3");
            DestroyIfExists("Portal_To_SC_Chapter4-Revisi");

            // 1. Pasang Portal Kedatangan di belakang spawn awal (Z = -4.2, menghadap +Z)
            var arrivalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VariantPrefabDir}/PF_PortalArrival_AridCanyon_Ch3.prefab");
            var arrivalGo = (GameObject)PrefabUtility.InstantiatePrefab(arrivalPrefab);
            arrivalGo.name = "ArrivalPortal_FromCh2";
            arrivalGo.transform.position = new Vector3(0f, 0f, -4.2f);
            arrivalGo.transform.rotation = Quaternion.identity;

            var cp0 = GameObject.Find("Checkpoint_0_Start")?.GetComponent<SimpleCheckpoint>();
            var arrivalIntro = arrivalGo.GetComponent<ChapterPortalArrivalIntro>();
            if (arrivalIntro != null)
            {
                var so = new SerializedObject(arrivalIntro);
                so.FindProperty("expectedStartCheckpoint").objectReferenceValue = cp0;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(arrivalIntro);
            }

            // 2. Pasang Portal Akhir (Dormant -> Active setelah ambil potongan kertas!) tepat di depan pintu istana
            var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VariantPrefabDir}/PF_PortalGate_AridCanyon_Ch3.prefab");
            var gateGo = (GameObject)PrefabUtility.InstantiatePrefab(gatePrefab);
            gateGo.name = "Portal_To_SC_Chapter4-Revisi";
            gateGo.transform.position = new Vector3(0f, 4.2f, 153.38f);
            gateGo.transform.rotation = Quaternion.identity;
            var portalGate = gateGo.GetComponent<ChapterPortalGate>();

            // 3. Pasang Potongan Kertas Ch. 3 (terkunci sampai Istana selesai)
            var fragPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VariantPrefabDir}/PF_PaperFragment_AridCanyon_Ch3.prefab");
            var fragGo = (GameObject)PrefabUtility.InstantiatePrefab(fragPrefab);
            fragGo.name = "PaperFragment_Ch3";
            fragGo.transform.position = new Vector3(0f, 4.2f, 148.5f);
            fragGo.transform.rotation = Quaternion.identity;
            var fragComp = fragGo.GetComponent<ChapterPaperFragmentPickup>();
            if (fragComp != null)
            {
                fragComp.Configure("page_ch3", ChapterPortalBiome.AridCanyon_Ch3, portalGate, true, true, 4.6f, "Ambil Potongan Kertas");
                EditorUtility.SetDirty(fragComp);
            }

            // 4. Hubungkan ke NetBuildPhaseController
            var mgr = Object.FindFirstObjectByType<NetBuildPhaseController>();
            if (mgr != null)
            {
                var soMgr = new SerializedObject(mgr);
                soMgr.FindProperty("portalToChapter4").objectReferenceValue = gateGo;
                soMgr.FindProperty("paperFragmentReward").objectReferenceValue = fragComp;
                soMgr.FindProperty("portalGateToChapter4").objectReferenceValue = portalGate;
                soMgr.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mgr);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=green>[ChapterPortalFlowSetupTool]</color> Loop Portal & Potongan Kertas berhasil dipasang di SC_Chapter3-Revisi.unity!");
        }

        [MenuItem("Tools/Poly & Olly/Chapter Portal Flow/Install Tropical Portal In SC_Chapter1-Revisi", priority = 21)]
        public static void InstallVictoryPortalInChapter1Scene()
        {
            BuildAllPrefabsAndVariants();

            Scene scene = EditorSceneManager.OpenScene(Ch1ScenePath, OpenSceneMode.Single);
            var plat4 = GameObject.Find("Platform_4_Finish");
            if (plat4 == null)
            {
                Debug.LogError("[ChapterPortalFlowSetupTool] Platform_4_Finish tidak ditemukan di SC_Chapter1-Revisi.unity!");
                return;
            }

            // Hapus silinder kuning lama
            var oldPortal = plat4.transform.Find("VictoryPortal_To_Chapter2") ?? GameObject.Find("VictoryPortal_To_Chapter2")?.transform;
            if (oldPortal != null) Object.DestroyImmediate(oldPortal.gameObject);

            var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VariantPrefabDir}/PF_PortalGate_Jungle_Ch1.prefab");
            var gateGo = (GameObject)PrefabUtility.InstantiatePrefab(gatePrefab, plat4.transform);
            gateGo.name = "VictoryPortal_To_Chapter2";
            gateGo.transform.localPosition = new Vector3(0f, 0f, 5.2f);
            gateGo.transform.localRotation = Quaternion.identity;
            gateGo.transform.localScale = Vector3.one * 1.65f;

            var portalGate = gateGo.GetComponent<ChapterPortalGate>();
            if (portalGate != null)
            {
                var soGate = new SerializedObject(portalGate);
                soGate.FindProperty("startDormant").boolValue = false;
                soGate.FindProperty("targetSceneName").stringValue = "SC_Chapter2-Revisi";
                soGate.FindProperty("requireBothPlayers").boolValue = false;
                soGate.FindProperty("statusLabel").objectReferenceValue = null;
                soGate.ApplyModifiedPropertiesWithoutUndo();
                portalGate.ActivatePortalImmediate();
                EditorUtility.SetDirty(portalGate);
            }

            // Tetap nonaktif sampai Checkpoint_4 tercapai (sesuai GlassBridgeManager)
            gateGo.SetActive(false);

            var gbm = Object.FindFirstObjectByType<Chapter1.GlassBridge.GlassBridgeManager>();
            if (gbm != null)
            {
                var soMgr = new SerializedObject(gbm);
                soMgr.FindProperty("victoryPortal").objectReferenceValue = gateGo;
                soMgr.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gbm);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=green>[ChapterPortalFlowSetupTool]</color> Portal Akar Tropis (PF_PortalGate_Jungle_Ch1) berhasil dipasang di SC_Chapter1-Revisi.unity!");
        }

        [MenuItem("Tools/Poly & Olly/Chapter Portal Flow/Install Snow Portal In SC_Chapter2-Revisi", priority = 22)]
        public static void InstallEndPortalInChapter2Scene()
        {
            BuildAllPrefabsAndVariants();

            Scene scene = EditorSceneManager.OpenScene(Ch2ScenePath, OpenSceneMode.Single);
            var zone4 = GameObject.Find("Zone_Adventure_04_FrostMeltFinale");
            Transform parentTf = zone4 != null ? zone4.transform : null;

            Vector3 portalPos = new Vector3(92.00f, 2.40f, 3158.00f);
            Quaternion portalRot = Quaternion.identity;

            var oldBorder = GameObject.Find("Ch2_BorderGate_ToCh3");
            if (oldBorder != null)
            {
                portalPos = oldBorder.transform.position;
                portalRot = oldBorder.transform.rotation;
                if (parentTf == null) parentTf = oldBorder.transform.parent;
                Object.DestroyImmediate(oldBorder);
            }
            DestroyIfExists("Portal_To_Chapter3");

            var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VariantPrefabDir}/PF_PortalGate_Snow_Ch2.prefab");
            var gateGo = (GameObject)PrefabUtility.InstantiatePrefab(gatePrefab, parentTf);
            gateGo.name = "Portal_To_Chapter3";
            gateGo.transform.position = portalPos;
            gateGo.transform.rotation = portalRot;
            gateGo.transform.localScale = Vector3.one * 2.6f;

            var glow = gateGo.transform.Find("Portal_GlowLight")?.GetComponent<Light>();
            if (glow != null)
            {
                glow.range = 24f;
                glow.intensity = 6.5f;
            }
            var statusLbl = gateGo.transform.Find("Portal_StatusLabel");
            if (statusLbl != null)
            {
                statusLbl.localPosition = new Vector3(0f, 3.55f, -0.45f);
                statusLbl.localScale = Vector3.one * 0.65f;
            }

            var portalGate = gateGo.GetComponent<ChapterPortalGate>();
            if (portalGate != null)
            {
                var soGate = new SerializedObject(portalGate);
                soGate.FindProperty("startDormant").boolValue = false;
                soGate.FindProperty("targetSceneName").stringValue = "SC_Chapter3-Revisi";
                soGate.FindProperty("requireBothPlayers").boolValue = false;
                soGate.FindProperty("statusLabel").objectReferenceValue = null;
                soGate.ApplyModifiedPropertiesWithoutUndo();
                portalGate.ActivatePortalImmediate();
                EditorUtility.SetDirty(portalGate);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=green>[ChapterPortalFlowSetupTool]</color> Portal Salju (PF_PortalGate_Snow_Ch2) berhasil dipasang di SC_Chapter2-Revisi.unity!");
        }

        private static GameObject BuildPaperFragmentPrefab(string path, string name, ChapterPortalBiome biome, string defaultFragmentId)
        {
            var palette = ChapterPortalBiomePalette.GetDefault(biome);
            Material paperMat = EnsureLitMaterial($"{MatDir}/Mat_PaperFragment_{biome}.mat", palette.paperColor, 0.1f, 0.35f, palette.paperColor * 0.65f);
            Material accentMat = EnsureLitMaterial($"{MatDir}/Mat_PaperAccent_{biome}.mat", palette.paperAccentColor, 0.1f, 0.45f, palette.paperAccentColor * 0.7f);

            GameObject root = new GameObject(name);
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.15f, 0f);
            col.size = new Vector3(2.2f, 2.3f, 2.2f);

            root.AddComponent<AudioSource>().playOnAwake = false;

            // Visual lembaran kertas sobek berlapis gaya Tearaway
            GameObject visual = new GameObject("Paper_Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 1.25f, 0f);

            GameObject mainSheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mainSheet.name = "Sheet_Main";
            mainSheet.transform.SetParent(visual.transform, false);
            mainSheet.transform.localRotation = Quaternion.Euler(10f, 0f, 8f);
            mainSheet.transform.localScale = new Vector3(0.95f, 1.25f, 0.04f);
            mainSheet.GetComponent<Renderer>().sharedMaterial = paperMat;
            Object.DestroyImmediate(mainSheet.GetComponent<Collider>());

            // Lipatan sudut kertas + garis pita geometri di tengah
            GameObject foldTab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            foldTab.name = "Sheet_CornerFold";
            foldTab.transform.SetParent(visual.transform, false);
            foldTab.transform.localPosition = new Vector3(0.32f, 0.45f, 0.05f);
            foldTab.transform.localRotation = Quaternion.Euler(28f, -35f, 38f);
            foldTab.transform.localScale = new Vector3(0.34f, 0.34f, 0.035f);
            foldTab.GetComponent<Renderer>().sharedMaterial = accentMat;
            Object.DestroyImmediate(foldTab.GetComponent<Collider>());

            GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stripe.name = "Sheet_RuneBand";
            stripe.transform.SetParent(visual.transform, false);
            stripe.transform.localPosition = new Vector3(0f, -0.10f, 0.03f);
            stripe.transform.localRotation = Quaternion.Euler(10f, 0f, 8f);
            stripe.transform.localScale = new Vector3(0.66f, 0.16f, 0.035f);
            stripe.GetComponent<Renderer>().sharedMaterial = accentMat;
            Object.DestroyImmediate(stripe.GetComponent<Collider>());

            // Cahaya hangat & partikel kilau
            GameObject lightGo = new GameObject("GlowLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 8.5f;
            light.color = palette.lightColor;
            light.intensity = palette.lightIntensity * 0.75f;

            GameObject psGo = new GameObject("SparkleParticles");
            psGo.transform.SetParent(root.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = palette.paperColor;
            main.startSize = 0.14f;
            main.startSpeed = 0.6f;
            main.startLifetime = 1.1f;
            main.maxParticles = 24;
            var em = ps.emission;
            em.rateOverTime = 8f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.75f;

            var pickup = root.AddComponent<ChapterPaperFragmentPickup>();
            pickup.Configure(defaultFragmentId, biome, null, true, true, 4.6f, "Ambil Potongan Kertas");
            pickup.BindVisualReferences(visual.transform, light, ps);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildPortalGatePrefab(string path, string name, ChapterPortalBiome biome, string nextScene)
        {
            var palette = ChapterPortalBiomePalette.GetDefault(biome);
            GameObject root = new GameObject(name);

            var trigCol = root.AddComponent<BoxCollider>();
            trigCol.isTrigger = true;
            trigCol.center = new Vector3(0f, 1.5f, -0.55f);
            trigCol.size = new Vector3(2.8f, 3.2f, 1.8f);

            var stt = root.AddComponent<SceneTransitionTrigger>();
            stt.TargetSceneName = nextScene;
            bool bothPlayers = biome != ChapterPortalBiome.Jungle_Ch1 && biome != ChapterPortalBiome.Snow_Ch2;
            stt.RequireBothPlayers = bothPlayers;

            BuildArchVisual(root, biome, palette, out GameObject frameRoot, out GameObject vortexRoot, out Renderer vortexDiscRend, out Renderer archBaseRend, out Light light);

            TextMeshPro tmp = null;
            if (bothPlayers)
            {
                // Label dunia di atas keystone gerbang (menghadap -Z ke arah pemain datang)
                GameObject lblGo = new GameObject("Portal_StatusLabel");
                lblGo.transform.SetParent(root.transform, false);
                lblGo.transform.localPosition = new Vector3(0f, 3.55f, -0.18f);
                lblGo.transform.localRotation = Quaternion.identity;
                tmp = lblGo.AddComponent<TextMeshPro>();
                tmp.text = "<color=#CFD8DC>BUTUH POTONGAN KERTAS</color>";
                tmp.fontSize = 3.2f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.color = Color.white;
                var rt = lblGo.GetComponent<RectTransform>();
                if (rt != null) rt.sizeDelta = new Vector2(8f, 1.2f);
            }

            var gate = root.AddComponent<ChapterPortalGate>();
            gate.ConfigureReferences(
                biome, nextScene, frameRoot, vortexRoot, vortexDiscRend, archBaseRend,
                light, tmp, stt, trigCol, dormantAtStart: bothPlayers, hideFrame: false, bothPlayers: bothPlayers);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildPortalArrivalPrefab(string path, string name, ChapterPortalBiome biome)
        {
            var palette = ChapterPortalBiomePalette.GetDefault(biome);
            GameObject root = new GameObject(name);

            BuildArchVisual(root, biome, palette, out _, out GameObject vortexRoot, out Renderer vortexDiscRend, out Renderer archBaseRend, out Light light);

            Transform exitCenter = new GameObject("Portal_ExitCenter").transform;
            exitCenter.SetParent(root.transform, false);
            exitCenter.localPosition = new Vector3(0f, 1.15f, 0.2f);

            Transform polyLand = new GameObject("Poly_LandPoint").transform;
            polyLand.SetParent(root.transform, false);
            polyLand.localPosition = new Vector3(-1.45f, 0.5f, 3.3f);

            Transform ollyLand = new GameObject("Olly_LandPoint").transform;
            ollyLand.SetParent(root.transform, false);
            ollyLand.localPosition = new Vector3(1.45f, 0.5f, 3.3f);

            var intro = root.AddComponent<ChapterPortalArrivalIntro>();
            intro.ConfigureReferences(
                biome, null, vortexRoot, vortexDiscRend, archBaseRend, light, exitCenter, polyLand, ollyLand);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildArchVisual(
            GameObject root,
            ChapterPortalBiome biome,
            ChapterPortalBiomePalette palette,
            out GameObject frameRoot,
            out GameObject vortexRoot,
            out Renderer vortexDiscRend,
            out Renderer archBaseRend,
            out Light glowLight)
        {
            Material stoneMatA = EnsureLitMaterial($"{MatDir}/Mat_PortalStoneA_{biome}.mat", palette.stoneColorA, 0.0f, 0.22f);
            Material stoneMatB = EnsureLitMaterial($"{MatDir}/Mat_PortalStoneB_{biome}.mat", palette.stoneColorB, 0.0f, 0.20f);
            Material mortarMat = EnsureLitMaterial($"{MatDir}/Mat_PortalMortar_{biome}.mat", palette.mortarColor, 0.0f, 0.15f);
            Material voidMat = EnsureLitMaterial($"{MatDir}/Mat_PortalVoid_{biome}.mat", palette.voidColor, 0.0f, 0.1f);
            Material vortexMat = EnsureVortexMaterial($"{MatDir}/Mat_PortalVortex_{biome}.mat", palette.vortexTint);

            Mesh archMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshArchPath);
            Mesh mortarMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshMortarPath);

            frameRoot = new GameObject("Door_Visual");
            frameRoot.transform.SetParent(root.transform, false);

            const float innerHalfW = 1.15f;
            const float springH = 1.50f;

            // Backdrop void
            if (archMesh != null)
            {
                GameObject voidGo = new GameObject("Door_Arch_Backdrop");
                voidGo.transform.SetParent(frameRoot.transform, false);
                voidGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
                voidGo.AddComponent<MeshFilter>().sharedMesh = archMesh;
                voidGo.AddComponent<MeshRenderer>().sharedMaterial = voidMat;

                GameObject vortexBaseGo = new GameObject("Door_Arch_VortexBase");
                vortexBaseGo.transform.SetParent(frameRoot.transform, false);
                vortexBaseGo.transform.localPosition = new Vector3(0f, 0f, -0.04f);
                vortexBaseGo.AddComponent<MeshFilter>().sharedMesh = archMesh;
                archBaseRend = vortexBaseGo.AddComponent<MeshRenderer>();
                archBaseRend.sharedMaterial = vortexMat;
            }
            else
            {
                archBaseRend = null;
            }

            // Vortex spinning disc
            vortexRoot = GameObject.CreatePrimitive(PrimitiveType.Quad);
            vortexRoot.name = "Portal_Vortex_Disc";
            vortexRoot.transform.SetParent(frameRoot.transform, false);
            vortexRoot.transform.localPosition = new Vector3(0f, 1.38f, -0.06f);
            vortexRoot.transform.localScale = new Vector3(2.26f, 2.26f, 1f);
            vortexDiscRend = vortexRoot.GetComponent<Renderer>();
            vortexDiscRend.sharedMaterial = vortexMat;
            Object.DestroyImmediate(vortexRoot.GetComponent<Collider>());
            vortexRoot.AddComponent<CastlePortalVortexSpinner>();

            // Stone arch frame: pakai model Blender organik untuk Ch.1 (Tropical Roots), Ch.2 (Snow), & Ch.3 (Arid Canyon)
            string customFbxPath = biome == ChapterPortalBiome.Jungle_Ch1
                ? Ch1PortalFbxPath
                : (biome == ChapterPortalBiome.Snow_Ch2
                    ? Ch2PortalFbxPath
                    : (biome == ChapterPortalBiome.AridCanyon_Ch3 ? Ch3PortalFbxPath : null));
            GameObject customFbx = !string.IsNullOrEmpty(customFbxPath)
                ? AssetDatabase.LoadAssetAtPath<GameObject>(customFbxPath)
                : null;

            if (customFbx != null)
            {
                GameObject biomeMeshGo = (GameObject)Object.Instantiate(customFbx, frameRoot.transform, false);
                biomeMeshGo.name = customFbx.name + "_Model";
                biomeMeshGo.transform.localPosition = Vector3.zero;
                // Pertahankan rotasi bawaan FBX (-90, 0, 0) agar gerbang berdiri tegak, tidak tiduran!
                biomeMeshGo.transform.localRotation = customFbx.transform.localRotation;
                biomeMeshGo.transform.localScale = customFbx.transform.localScale;

                // Hapus preview vortex statis dari Blender agar memakai Portal_Vortex_Disc berputar milik Unity
                foreach (var t in biomeMeshGo.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name.Contains("VortexPreview"))
                    {
                        Object.DestroyImmediate(t.gameObject);
                    }
                }
                foreach (var c in biomeMeshGo.GetComponentsInChildren<Collider>(true))
                {
                    if (c != null) Object.DestroyImmediate(c);
                }
            }
            else
            {
                GameObject stoneFrame = new GameObject("Arch_Stone_Frame");
                stoneFrame.transform.SetParent(frameRoot.transform, false);

                int jambRows = 4;
                float rowH = springH / jambRows;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int r = 0; r < jambRows; r++)
                    {
                        bool alt = ((r + (side > 0 ? 1 : 0)) % 2) == 0;
                        float w = alt ? 0.50f : 0.44f;
                        float d = alt ? 0.44f : 0.38f;
                        float x = side * (innerHalfW + w * 0.45f);
                        float y = (r + 0.5f) * rowH;

                        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        block.name = $"JambStone_{(side < 0 ? "L" : "R")}_{r}";
                        block.transform.SetParent(stoneFrame.transform, false);
                        block.transform.localPosition = new Vector3(x, y, -0.08f);
                        block.transform.localScale = new Vector3(w, rowH * 0.94f, d);
                        block.GetComponent<Renderer>().sharedMaterial = alt ? stoneMatA : stoneMatB;
                        Object.DestroyImmediate(block.GetComponent<Collider>());
                    }
                }

                int archCount = 9;
                float archMidR = innerHalfW + 0.24f;
                float archThick = 0.48f;
                float arcLen = (Mathf.PI * archMidR) / archCount;
                for (int i = 0; i < archCount; i++)
                {
                    float t = (i + 0.5f) / archCount;
                    float ang = t * Mathf.PI;
                    bool key = (i == archCount / 2);
                    float rC = key ? archMidR + 0.04f : archMidR;

                    GameObject blk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    blk.name = key ? "ArchStone_Keystone" : $"ArchStone_{i}";
                    blk.transform.SetParent(stoneFrame.transform, false);
                    blk.transform.localPosition = new Vector3(Mathf.Cos(ang) * rC, springH + Mathf.Sin(ang) * rC, key ? -0.11f : -0.08f);
                    blk.transform.localRotation = Quaternion.Euler(0f, 0f, (ang * Mathf.Rad2Deg) - 90f);
                    blk.transform.localScale = new Vector3(arcLen * (key ? 1.06f : 0.96f), archThick * (key ? 1.18f : 1f), key ? 0.50f : 0.42f);
                    blk.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? stoneMatA : stoneMatB;
                    Object.DestroyImmediate(blk.GetComponent<Collider>());
                }

                if (mortarMesh != null)
                {
                    GameObject mortarGo = new GameObject("Arch_Mortar_Backing");
                    mortarGo.transform.SetParent(stoneFrame.transform, false);
                    mortarGo.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                    mortarGo.AddComponent<MeshFilter>().sharedMesh = mortarMesh;
                    mortarGo.AddComponent<MeshRenderer>().sharedMaterial = mortarMat;
                }
            }

            GameObject lightGo = new GameObject("Portal_GlowLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.55f, -0.8f);
            glowLight = lightGo.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.range = 10f;
            glowLight.color = palette.lightColor;
            glowLight.intensity = palette.lightIntensity;
        }

        private static Material EnsureLitMaterial(string matPath, Color color, float metallic, float smoothness, Color? emission = null)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureVortexMaterial(string matPath, Color tint)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(VortexTexPath);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
#endif
