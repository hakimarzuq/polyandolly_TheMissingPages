#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter1.Common;
using PolyAndOlly.Cameras;
using PolyAndOlly.ChapterFlow;
using PolyAndOlly.Core;
using PolyAndOlly.Player;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder M2 Chapter 2: Snowy Paper Valley Orthogonal (90° Grid Edition).
    /// - Merakit 18 chunk dunia ortogonal 90° + 10 Modular Prefabs LEGO di Assets/Prefabs/Chapter2/Modular/.
    /// - Menghapus Ch2_IntroGlider_Vehicle & SkyDropPodIntro; menggantinya dengan ArrivalPortal_FromCh1
    ///   (PF_PortalArrival_Snow_Ch2.prefab) sehingga portal akhir Ch.1 tembus langsung ke Ch.2.
    /// - Memasang Ch2_AbyssKillZones bertingkat + bahaya Ch2_FrostWater_RiverPocket.
    /// - Memanggil Chapter2SnowPuzzleStageBuilder untuk 3 fase Coaster 90° lurus + Wooden Trestle Bridge.
    /// </summary>
    public static class Chapter2OrthogonalWorldBuilder
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        private const string OrthoFbxDir = "Assets/TearawaySnowKit/Models/Orthogonal";
        private const string ModularPrefabDir = "Assets/Prefabs/Chapter2/Modular";
        private const string ArrivalPortalPrefabPath = "Assets/Prefabs/ChapterFlow/Variants/PF_PortalArrival_Snow_Ch2.prefab";
        private const string PolyPrefabPath = "Assets/Assets/Prefabs/Characters/Poly_Player.prefab";
        private const string OllyPrefabPath = "Assets/Assets/Prefabs/Characters/Olly_Player.prefab";
        private const string SplitScreenPrefabPath = "Assets/Assets/Prefabs/Characters/CoopSplitScreen_System.prefab";
        private const string PauseMenuPrefabPath = "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab";

        private static readonly string[] WalkableTerrainChunks =
        {
            "Ch2_Zone0_Parts",
            "Ch2_Zone1_Parts",
            "Ch2_Zone2_Parts",
            "Ch2_Zone3_Parts",
            "Ch2_Zone4_Parts",
        };

        private static readonly string[] VisualOnlyChunks =
        {
            "Ch2_GoaEs_Parts",
            "Ch2_Environment_Mountains",
        };

        private static readonly string[] ModularBlockNames =
        {
            "Mod_Ch2_StraightCorridor_12x12m",
            "Mod_Ch2_StraightCorridor_12x24m",
            "Mod_Ch2_CornerPlaza_24x24m",
            "Mod_Ch2_RampSlope_12x18m",
            "Mod_Ch2_IceSkatingFloor_10x24m",
            "Mod_Ch2_SnowballRamp_12x24m",
            "Mod_Ch2_IceCavern_Module_14m",
            "Mod_Ch2_IceGorgePocket_36x60m",
            "Mod_Ch2_CoasterStation_28x24m",
            "Mod_Ch2_FrostMeltEndDeck_32x36m",
        };

        [MenuItem("Tools/Poly & Olly/Chapter 2 Orthogonal/1. Build Modular Prefabs + Terrain + Portal + Coasters (M2)", priority = 2)]
        public static void BuildM2WorldMenu()
        {
            BuildM2World();
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Orthogonal/4. Audit Orthogonal Scene & Components", priority = 5)]
        public static void AuditOrthogonalSceneMenu()
        {
            AuditOrthogonalScene(verbose: true);
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Orthogonal/9. Full Rebuild (Validate + M2 + M3 + M4 + Audit)", priority = 99)]
        public static void FullRebuildAll()
        {
            Chapter2GridSymmetry.ValidateOrthogonalGridMenu();
            BuildM2World();
            Chapter2OrthogonalObstaclesTool.BuildAllM3Menu();
            Chapter2OrthogonalDressingBuilder.BuildDressingAndMistMenu();
            AudioSetupAndWiringTool.WireSceneByPath(ScenePath);
            AuditOrthogonalScene(verbose: true);
        }

        public static bool AuditOrthogonalScene(bool verbose = true)
        {
            Scene scene = SceneManager.GetActiveScene();
            int missingScripts = 0;
            int brokenShaders = 0;
            int unroutedAudio = 0;
            var missingItems = new List<string>();

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                    var r = tr.GetComponent<Renderer>();
                    if (r != null && !(r is ParticleSystemRenderer))
                    {
                        foreach (var mat in r.sharedMaterials)
                        {
                            if (mat == null || mat.shader == null || mat.shader.name.Contains("Error"))
                                brokenShaders++;
                        }
                    }
                    var aud = tr.GetComponent<AudioSource>();
                    if (aud != null && root.name == "Ch2_TearawaySnow_Dressing")
                    {
                        if (aud.clip == null || aud.outputAudioMixerGroup == null)
                            unroutedAudio++;
                    }
                }
            }

            string[] requiredObjects =
            {
                "Ch2_Z0_P0_Arrival", "Ch2_Z0_Seg2", "Ch2_Adv1_P_Adv1_C1", "Ch2_Adv2_Seg1", "Ch2_Adv3_Seg2", "Ch2_Adv4_P_Final_Portal",
                "Ch2_IceSkating_Z1", "Ch2_IceSkating_Z2", "Ch2_IceChute_NarrowWall_01", "Ch2_GoaEs_VaultShell", "Ch2_Mtn_WestInner_01",
                "ArrivalPortal_FromCh1", "Portal_To_SC_Chapter3-Revisi", "PaperFragment_Ch2",
                "Stage_Puzzle_01_CapsuleCoaster", "Stage_Puzzle_02_CapsuleCoaster", "Stage_Puzzle_03_DualQACoaster",
                "Coaster2_TrestleBridge", "Ch2_Coaster_Fase2", "Ch2_Coaster_Fase2_Pylons",
                "PhaseStudyCircle_Fase1", "PhaseStudyCircle_Fase2", "PhaseStudyCircle_Fase3",
                "Z0_RollingSnowball_Spawner", "Adv1_SlipperyIceZone", "Adv1_GoaEs_FallingIcicles",
                "Adv2_SlipperyIceZone", "Adv3_RollingSnowball_Spawner",
                "Adv3_BlizzardWind_1", "Adv3_BlizzardWind_2", "Adv3_BlizzardWind_3", "Adv3_BlizzardWind_4",
                "Adv4_WestFork_PatternTiles", "Ch2_LivingSnowCoordinator", "WindGustSwell_Audio",
                "NPC_Tutorial_Ch2_Start", "NPC_Tutorial_Ch2_Fase1", "NPC_Tutorial_Ch2_Fase2",
                "NPC_Tutorial_Ch2_Fase3", "NPC_Tutorial_Ch2_End",
                "Poly", "Olly", "CoopSplitScreen_System"
            };
            foreach (var nm in requiredObjects)
            {
                if (GameObject.Find(nm) == null) missingItems.Add(nm);
            }

            var ptGo = GameObject.Find("Adv4_WestFork_PatternTiles");
            if (ptGo != null && ptGo.transform.childCount < 24)
                missingItems.Add($"PatternTilesTooFew:{ptGo.transform.childCount}");

            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf.sharedMesh != null && mf.sharedMesh.name.Contains("Ch2_FrostDrawbridge_Deck"))
                    missingItems.Add($"LegacyDrawbridge:{mf.name}");
            }

            foreach (var pod in UnityEngine.Object.FindObjectsByType<Chapter3.CapsuleRide.CapsulePodVehicle>(FindObjectsSortMode.None))
            {
                var pso = new SerializedObject(pod);
                var hideProp = pso.FindProperty("hideRiderVisuals");
                if (hideProp != null && hideProp.boolValue)
                    missingItems.Add($"HideRiderTrue:{pod.name}");
            }

            string[] forbiddenObjects = { "Ch2_IntroGlider_Vehicle", "SkyDropPodIntro", "Ch2_IntroGlider", "Ch2_FrostDrawbridge_Deck", "Adv2_Climb_AccordionRamp" };
            foreach (var fb in forbiddenObjects)
            {
                if (GameObject.Find(fb) != null) missingItems.Add($"FORBIDDEN:{fb}");
            }

            var portalGo = GameObject.Find("Portal_To_SC_Chapter3-Revisi");
            bool portalOk = false;
            if (portalGo != null)
            {
                var gate = portalGo.GetComponent<ChapterPortalGate>();
                if (gate != null)
                {
                    var so = new SerializedObject(gate);
                    var target = so.FindProperty("targetSceneName")?.stringValue;
                    var reqBoth = so.FindProperty("requireBothPlayers")?.boolValue ?? true;
                    portalOk = target == "SC_Chapter3-Revisi" && !reqBoth;
                }
            }
            if (!portalOk) missingItems.Add("PortalConfigMismatch");

            bool pass = missingScripts == 0 && brokenShaders == 0 && unroutedAudio == 0 && missingItems.Count == 0
                        && Chapter2GridSymmetry.AllPlazas.Length == 30;
            if (verbose)
            {
                string msg = $"[Chapter2OrthogonalAudit] PASS={pass} | Plazas={Chapter2GridSymmetry.AllPlazas.Length} | missingScripts={missingScripts} | brokenShaders={brokenShaders} | unroutedAudio={unroutedAudio} | issues=[{string.Join(", ", missingItems)}]";
                if (pass) Debug.Log($"<color=#34D399>{msg}</color>");
                else Debug.LogError(msg);
            }
            return pass;
        }

        public static void BuildM2World()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ChapterPortalFlowSetupTool.BuildAllPrefabsAndVariants();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureProjectTags(new[] { "Telekinesable", "SlamButton" });

            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            BuildOrUpdateModularPrefabs(palette);

            CleanupLegacyChapter2Hierarchy(scene);

            var vfxRoot = new GameObject("Ch2_SnowVFX_Particles");
            Chapter2SnowAtmosphereBuilder.SetupSnowAtmosphereAndVFX(vfxRoot.transform);
            Chapter1RevisiBuilder.CreateStudyGuideUICanvas();
            EnsurePauseMenu();

            BuildOrthogonalTerrainAndKillZones(palette);
            Physics.SyncTransforms();

            var tpl = Chapter2SnowPuzzleStageBuilder.ExtractCapsuleRideTemplates();
            Chapter2SnowPuzzleStageBuilder.BuildAllPuzzleStages(palette, tpl.pod, tpl.gate, tpl.btn);
            if (tpl.tempHolder != null) UnityEngine.Object.DestroyImmediate(tpl.tempHolder);

            InstallArrivalPortalAndCharacters();
            Physics.SyncTransforms();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("<color=green>[Chapter2OrthogonalWorldBuilder]</color> M2 selesai: 10 Modular Prefabs + World 90° + ArrivalPortal_FromCh1 + 3 Coaster Trestle!");
        }

        public static void BuildOrUpdateModularPrefabs(Dictionary<string, Material> palette)
        {
            EnsureFolderHierarchy(ModularPrefabDir);
            foreach (string modName in ModularBlockNames)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{OrthoFbxDir}/{modName}.fbx");
                if (fbx == null)
                {
                    Debug.LogWarning($"[Chapter2OrthogonalWorldBuilder] Modular FBX tidak ditemukan: {OrthoFbxDir}/{modName}.fbx");
                    continue;
                }

                var temp = UnityEngine.Object.Instantiate(fbx);
                temp.name = modName;
                temp.transform.position = Vector3.zero;
                temp.transform.rotation = Quaternion.identity;
                Chapter2SnowObstaclesTool.RemapMaterials(temp, palette);

                foreach (var mf in temp.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = mf.gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                    if (mc != null)
                    {
                        mc.sharedMesh = mf.sharedMesh;
                        mc.convex = false;
                    }
                }

                string prefabPath = $"{ModularPrefabDir}/PF_{modName}.prefab";
                PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        public static void BuildOrthogonalTerrainAndKillZones(Dictionary<string, Material> palette)
        {
            var oldWorld = GameObject.Find("Ch2_OrthogonalSnow_World");
            if (oldWorld != null) UnityEngine.Object.DestroyImmediate(oldWorld);
            var worldRoot = new GameObject("Ch2_OrthogonalSnow_World");

            foreach (string chunk in WalkableTerrainChunks)
            {
                InstantiateWorldChunk(chunk, worldRoot.transform, palette, addWalkableCollider: true);
            }

            foreach (string chunk in VisualOnlyChunks)
            {
                InstantiateWorldChunk(chunk, worldRoot.transform, palette, addWalkableCollider: false);
            }

            // Station deck arches aligned 90° strictly to F1..F3 start & end stations (F2_End elevated Y=12)
            SpawnStationArch(worldRoot.transform, "Ch2_Station_F1_StartArch", new Vector3(175f, 4.0f, 190f), 90f, palette);
            SpawnStationArch(worldRoot.transform, "Ch2_Station_F1_EndArch",   new Vector3(576f, 4.0f, 190f), 90f, palette);
            SpawnStationArch(worldRoot.transform, "Ch2_Station_F2_StartArch", new Vector3(363f, 2.0f, 502f), -90f, palette);
            SpawnStationArch(worldRoot.transform, "Ch2_Station_F2_EndArch",   new Vector3(-39f, 12.0f, 502f), -90f, palette);
            SpawnStationArch(worldRoot.transform, "Ch2_Station_F3_StartArch", new Vector3(96f, 24.0f, 956f), 0f, palette);
            SpawnStationArch(worldRoot.transform, "Ch2_Station_F3_EndArch",   new Vector3(96f, 18.0f, 1420f), 0f, palette);

            // Tiered Abyss KillZones + global floor catch-all
            var oldKz = GameObject.Find("Ch2_AbyssKillZones");
            if (oldKz != null) UnityEngine.Object.DestroyImmediate(oldKz);
            var kzRoot = new GameObject("Ch2_AbyssKillZones");

            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_Z0",   new Vector3( 75f,  -8f,   95f), new Vector3(240f, 4f, 250f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_F1",   new Vector3(380f, -14f,  190f), new Vector3(480f, 4f, 110f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_Adv1", new Vector3(485f, -14f,  350f), new Vector3(300f, 4f, 340f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_F2",   new Vector3(160f, -14f,  502f), new Vector3(490f, 4f, 110f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_Adv2", new Vector3( 58f, -14f,  665f), new Vector3(320f, 4f, 340f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_Adv3", new Vector3( 15f,  -6f,  875f), new Vector3(340f, 4f, 240f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_F3",   new Vector3( 96f,  -2f, 1185f), new Vector3(160f, 4f, 540f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_Adv4", new Vector3( 96f, -12f, 1600f), new Vector3(170f, 4f, 380f));
            CreateAbyssKillZone(kzRoot.transform, "KillZone_Ch2_DeepFloor", new Vector3(260f, -46f, 880f), new Vector3(1200f, 8f, 2200f));
        }

        public static void InstallArrivalPortalAndCharacters()
        {
            foreach (var n in new[] { "CP_Z0_Start", "ArrivalPortal_FromCh1", "Checkpoint_0_Start", "Ch2_SkyDropIntro_Sequence" })
            {
                var old = GameObject.Find(n);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }

            // Initial Checkpoint at P0_Arrival (0, 14, 0)
            var cpGo = new GameObject("CP_Z0_Start");
            cpGo.transform.position = new Vector3(0f, 14.3f, 2.0f);
            var bc = cpGo.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(18f, 5f, 10f);

            var sp1 = new GameObject("Spawn_Poly").transform; sp1.SetParent(cpGo.transform, false); sp1.localPosition = new Vector3(-1.6f, 0.25f, -1.5f);
            var sp2 = new GameObject("Spawn_Olly").transform; sp2.SetParent(cpGo.transform, false); sp2.localPosition = new Vector3(1.6f, 0.25f, -1.5f);

            var cp0 = cpGo.AddComponent<SimpleCheckpoint>();
            var soCp = new SerializedObject(cp0);
            soCp.FindProperty("checkpointIndex").intValue = 0;
            soCp.FindProperty("isInitialCheckpoint").boolValue = true;
            soCp.FindProperty("spawnPointPlayer1").objectReferenceValue = sp1;
            soCp.FindProperty("spawnPointPlayer2").objectReferenceValue = sp2;
            soCp.ApplyModifiedPropertiesWithoutUndo();

            // Portal Arrival From Chapter 1 (PF_PortalArrival_Snow_Ch2.prefab) facing +Z at P0_Arrival south rim
            var arrPref = AssetDatabase.LoadAssetAtPath<GameObject>(ArrivalPortalPrefabPath);
            if (arrPref != null)
            {
                var arr = (GameObject)PrefabUtility.InstantiatePrefab(arrPref);
                arr.name = "ArrivalPortal_FromCh1";
                arr.transform.position = new Vector3(0f, 14.0f, -9.8f);
                arr.transform.rotation = Quaternion.identity;
                arr.transform.localScale = Vector3.one * 3.5f;

                var exitC = arr.transform.Find("Portal_ExitCenter");
                if (exitC != null) exitC.localPosition = new Vector3(0f, 0.52f, 0.25f);
                var polyLand = arr.transform.Find("Poly_LandPoint");
                if (polyLand != null) polyLand.localPosition = new Vector3(-0.46f, 0.14f, 2.65f);
                var ollyLand = arr.transform.Find("Olly_LandPoint");
                if (ollyLand != null) ollyLand.localPosition = new Vector3(0.46f, 0.14f, 2.65f);

                var intro = arr.GetComponent<ChapterPortalArrivalIntro>();
                if (intro != null)
                {
                    var soIntro = new SerializedObject(intro);
                    soIntro.FindProperty("expectedStartCheckpoint").objectReferenceValue = cp0;
                    soIntro.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(intro);
                }
            }
            else
            {
                Debug.LogWarning($"[Chapter2OrthogonalWorldBuilder] Arrival portal prefab tidak ditemukan: {ArrivalPortalPrefabPath}");
            }

            // Poly, Olly, Cameras & SplitScreen System
            GameObject EnsurePlayer(string objName, string prefabPath, Vector3 pos)
            {
                var existing = GameObject.Find(objName);
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                var go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : new GameObject(objName);
                go.name = objName;
                go.tag = "Player";
                go.transform.position = pos;
                go.transform.rotation = Quaternion.identity;
                return go;
            }

            var polyGO = EnsurePlayer("Poly", PolyPrefabPath, new Vector3(-1.6f, 14.5f, 0f));
            var ollyGO = EnsurePlayer("Olly", OllyPrefabPath, new Vector3(1.6f, 14.5f, 0f));
            var polyCtrl = polyGO.GetComponent<PolyController>();
            var ollyCtrl = ollyGO.GetComponent<OllyController>();

            var splitOld = GameObject.Find("CoopSplitScreen_System");
            if (splitOld != null) UnityEngine.Object.DestroyImmediate(splitOld);
            var splitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SplitScreenPrefabPath);
            if (splitPrefab != null)
            {
                var splitGO = (GameObject)PrefabUtility.InstantiatePrefab(splitPrefab);
                splitGO.name = "CoopSplitScreen_System";
                var dss = splitGO.GetComponent<DynamicSplitScreen>();
                if (dss != null)
                {
                    var soD = new SerializedObject(dss);
                    soD.FindProperty("polyTarget").objectReferenceValue = polyGO.transform;
                    soD.FindProperty("ollyTarget").objectReferenceValue = ollyGO.transform;
                    if (polyCtrl != null) soD.FindProperty("polyPlayer").objectReferenceValue = polyCtrl;
                    if (ollyCtrl != null) soD.FindProperty("ollyPlayer").objectReferenceValue = ollyCtrl;
                    soD.ApplyModifiedPropertiesWithoutUndo();
                }

                foreach (var camCtrl in splitGO.GetComponentsInChildren<CameraController>(true))
                {
                    var soc = new SerializedObject(camCtrl);
                    bool isOlly = camCtrl.gameObject.name.Contains("Olly");
                    Transform tgt = isOlly ? ollyGO.transform : polyGO.transform;
                    var tp = soc.FindProperty("target");
                    if (tp != null) tp.objectReferenceValue = tgt;
                    soc.ApplyModifiedPropertiesWithoutUndo();

                    Vector3 basePos = tgt.position;
                    camCtrl.transform.position = basePos + new Vector3(0f, 4.4f, -8.5f);
                    camCtrl.transform.LookAt(basePos + new Vector3(0f, 1.4f, 6f), Vector3.up);
                }
            }

            if (UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var esGO = new GameObject("EventSystem");
                esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
            if (UnityEngine.Object.FindAnyObjectByType<PolyAndOlly.UI.VehicleOperatingHUD>() == null)
            {
                var hudGO = new GameObject("VehicleOperatingHUD");
                hudGO.AddComponent<PolyAndOlly.UI.VehicleOperatingHUD>();
            }

            PlayerRespawnSystem.SetActiveCheckpoint(cp0);
        }

        private static GameObject InstantiateWorldChunk(
            string chunkName, Transform parent, Dictionary<string, Material> palette, bool addWalkableCollider)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{OrthoFbxDir}/{chunkName}.fbx");
            if (fbx == null)
            {
                Debug.LogWarning($"[Chapter2OrthogonalWorldBuilder] Chunk FBX tidak ditemukan: {OrthoFbxDir}/{chunkName}.fbx");
                return null;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            go.name = chunkName;
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            // Multi-object Blender collection FBXs (--bake-space) import with child transforms at (-X, Y, -Z) and localYaw=180°.
            // Rotate 180° around Y once and bake world transforms into each split child so parent & children sit at (+X, +Y, +Z), rot=0.
            bool hasMultiChildYaw180 = go.transform.childCount > 0
                && Mathf.Abs(Mathf.DeltaAngle(go.transform.GetChild(0).localEulerAngles.y, 180f)) < 5f;
            if (hasMultiChildYaw180)
            {
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                var detached = new List<Transform>(go.transform.childCount);
                for (int i = 0; i < go.transform.childCount; i++)
                    detached.Add(go.transform.GetChild(i));
                foreach (var ch in detached) ch.SetParent(null, worldPositionStays: true);
                go.transform.rotation = Quaternion.identity;
                foreach (var ch in detached) ch.SetParent(go.transform, worldPositionStays: true);
            }

            Chapter2SnowObstaclesTool.RemapMaterials(go, palette);

            if (addWalkableCollider)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    // Frozen River Pocket becomes a WaterHazard trigger instead of solid walkable ground!
                    if (mf.gameObject.name == "Ch2_FrostWater_RiverPocket")
                    {
                        foreach (var col in mf.gameObject.GetComponents<Collider>())
                            UnityEngine.Object.DestroyImmediate(col);
                        var wc = mf.gameObject.AddComponent<BoxCollider>();
                        wc.isTrigger = true;
                        wc.size = new Vector3(44f, 2.4f, 68f);
                        mf.gameObject.AddComponent<Chapter1.RiverCrossing.WaterHazard>();
                        continue;
                    }
                    var mc = mf.gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                    if (mc != null)
                    {
                        mc.sharedMesh = mf.sharedMesh;
                        mc.convex = false;
                    }
                }
            }
            else
            {
                foreach (var col in go.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
                // Give Goa Es cavern arch rib side bases BoxColliders so players stay inside tunnel walls without camera roof clip!
                if (chunkName == "Ch2_GoaEs_Parts")
                {
                    var shell = go.transform.Find("Ch2_GoaEs_VaultShell");
                    if (shell != null)
                    {
                        foreach (float sz in new[] { -6.1f, 6.1f })
                        {
                            var wallCol = shell.gameObject.AddComponent<BoxCollider>();
                            wallCol.center = new Vector3(0f, 3.8f, sz);
                            wallCol.size = new Vector3(108f, 7.6f, 1.8f);
                        }
                    }
                }
            }
            return go;
        }

        private static void SpawnStationArch(Transform parent, string name, Vector3 pos, float yawDeg, Dictionary<string, Material> palette)
        {
            Chapter2SnowObstaclesTool.InstantiateSnowProp(
                "Ch2_Frost_StationDeck", parent, name, pos, Quaternion.Euler(0f, yawDeg, 0f), false, palette);
        }

        private static void CreateAbyssKillZone(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            go.AddComponent<Chapter1.RiverCrossing.WaterHazard>();
        }

        private static void CleanupLegacyChapter2Hierarchy(Scene scene)
        {
            string[] legacyRoots =
            {
                "Ch2_Environment_Mainland",
                "Ch2_OrthogonalSnow_World",
                "Ch2_AbyssKillZones",
                "Ch2_SnowValley_Environment",
                "Ch2_CoastalValley_Environment",
                "Ch2_TearawaySnow_Dressing",
                "Ch2_SnowVFX_Particles",
                "Ch2_Snow_GlobalVolume",
                "Ch2_Snow_ReflectionProbe",
                "Ch2_Adventure_Zones",
                "Ch2_SkyDropIntro_Sequence",
                "Ch2_IntroGlider_Vehicle",
                "Ch2_FrostDrawbridge_Deck",
                "Zone_Adventure_00_LandingCove",
                "Zone_Adventure_01_IceCavern",
                "Zone_Adventure_02_GlacialGorge",
                "Zone_Adventure_03_BlizzardCliffs",
                "Zone_Adventure_04_FrostMeltFinale",
                "Stage_Puzzle_01_CapsuleCoaster",
                "Stage_Puzzle_02_CapsuleCoaster",
                "Stage_Puzzle_03_DualQACoaster",
                "Capsule_Ride_Section",
                "Capsule_Ride_Section_Fase2",
                "Capsule_Ride_Section_Fase3",
                "SafetyKillZone",
                "WaterSplashKillTrigger",
                "Checkpoint_0_Start",
                "CP_Z0_Start",
                "ArrivalPortal_FromCh1",
                "Portal_To_SC_Chapter3-Revisi",
                "Ch2_BorderGate_ToCh3",
                "Directional Light",
                "NPC_Tutorial_Ch2_Start",
                "NPC_Tutorial_Ch2_Fase1",
                "NPC_Tutorial_Ch2_Fase2",
                "NPC_Tutorial_Ch2_Fase3",
                "NPC_Tutorial_Ch2_End",
            };
            var set = new HashSet<string>(legacyRoots);
            foreach (var rGo in scene.GetRootGameObjects())
            {
                if (rGo == null) continue;
                if (set.Contains(rGo.name) || rGo.name == "__Ch2TemplatesTemp__" ||
                    rGo.name.StartsWith("Button_") || rGo.name.StartsWith("Gate_Row") ||
                    rGo.name.StartsWith("Capsule_Pod_"))
                {
                    UnityEngine.Object.DestroyImmediate(rGo);
                }
            }
        }

        private static void EnsurePauseMenu()
        {
            var old = GameObject.Find("PauseMenuCanvas");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuPrefabPath);
            if (prefab != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = "PauseMenuCanvas";
            }
        }

        private static void EnsureProjectTags(string[] tags)
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tp = tm.FindProperty("tags");
            foreach (string tag in tags)
            {
                bool found = false;
                for (int i = 0; i < tp.arraySize; i++)
                {
                    if (tp.GetArrayElementAtIndex(i).stringValue == tag) { found = true; break; }
                }
                if (!found)
                {
                    tp.InsertArrayElementAtIndex(tp.arraySize);
                    tp.GetArrayElementAtIndex(tp.arraySize - 1).stringValue = tag;
                }
            }
            tm.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolderHierarchy(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
#endif
