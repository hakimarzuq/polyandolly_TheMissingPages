#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PolyAndOlly.Cameras;
using PolyAndOlly.Player;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using Chapter1.RiverCrossing;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Koordinator utama pembangunan Scene SC_Chapter2-Revisi (Workflow Modular Chapter 1):
    /// 1. Atmosfer & VFX Hutan Salju (Chapter2SnowAtmosphereBuilder)
    /// 2. Mainland Terrain + Goa Es + Jalur Visual Coaster (Ch2_Environment_Mainland)
    /// 3. Stage Puzzle Terpisah Stage_Puzzle_01..03 (Chapter2SnowPuzzleStageBuilder)
    /// 4. Zona Adventure Terpisah Zone_Adventure_00..04 + Prefab Rintangan Ch.1 (Chapter2SnowObstaclesTool)
    /// 5. Dressing Hutan, Wayfinding Koin & Papan (Chapter2SnowDressingBuilder)
    /// 6. Poly & Olly + CoopSplitScreen + SkyDrop + SafetyKillZone + Validasi penuh
    /// </summary>
    public static class Chapter2SnowValleyBuilder
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        private const string EnvFbxDir = "Assets/TearawaySnowKit/Models/Environment";
        private const string PolyPrefabPath = "Assets/Assets/Prefabs/Characters/Poly_Player.prefab";
        private const string OllyPrefabPath = "Assets/Assets/Prefabs/Characters/Olly_Player.prefab";
        private const string SplitScreenPrefabPath = "Assets/Assets/Prefabs/Characters/CoopSplitScreen_System.prefab";
        private const string PauseMenuPrefabPath = "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab";

        private static Dictionary<string, Material> _palette;

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Build Full Tearaway Snow Forest Scene", priority = 15)]
        public static void BuildFromMenu()
        {
            BuildFullSnowForestScene();
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Apply Frost Ice & River Side Cliffs (Non-Destructive)", priority = 22)]
        public static void ApplyFrostIceAndRiverCliffsNonDestructive()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            _palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();

            var envRoot = GameObject.Find("Ch2_Environment_Mainland");
            Transform envParent = envRoot != null ? envRoot.transform : new GameObject("Ch2_Environment_Mainland").transform;

            var oldRiver = GameObject.Find("Ch2_FrostWater_River");
            if (oldRiver != null) UnityEngine.Object.DestroyImmediate(oldRiver);
            InstantiateEnvFbx("Ch2_FrostWater_River", envParent, smartWalkableColliders: false);

            var oldCliffs = GameObject.Find("Ch2_FrostRiver_SideCliffs");
            if (oldCliffs != null) UnityEngine.Object.DestroyImmediate(oldCliffs);
            InstantiateEnvFbx("Ch2_FrostRiver_SideCliffs", envParent, smartWalkableColliders: false);

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("<color=#93C5FD><b>[Chapter2SnowValleyBuilder]</b></color> Applied faceted Ch2_FrostWater_River + Ch2_FrostRiver_SideCliffs non-destructively!");
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Apply Wooden Trestle Coasters (Non-Destructive)", priority = 23)]
        public static void ApplyWoodenTrestleCoastersNonDestructive()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            _palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();

            var envRoot = GameObject.Find("Ch2_Environment_Mainland");
            Transform envParent = envRoot != null ? envRoot.transform : new GameObject("Ch2_Environment_Mainland").transform;

            string[] coasterVisuals =
            {
                "Ch2_Coaster_Fase1", "Ch2_Coaster_Fase1_Pylons",
                "Ch2_Coaster_Fase2", "Ch2_Coaster_Fase2_Pylons",
                "Ch2_Coaster_Fase3_A", "Ch2_Coaster_Fase3_A_Pylons",
                "Ch2_Coaster_Fase3_B", "Ch2_Coaster_Fase3_B_Pylons",
            };
            foreach (string cv in coasterVisuals)
            {
                var old = GameObject.Find(cv);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
                InstantiateEnvFbx(cv, envParent, smartWalkableColliders: false);
            }

            foreach (var tr in UnityEngine.Object.FindObjectsByType<CurvedPathTrack>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                tr.SetShowVisualTrackLines(false);
                EditorUtility.SetDirty(tr);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("<color=#93C5FD><b>[Chapter2SnowValleyBuilder]</b></color> Applied Wooden Trestle Coasters (solid color) non-destructively!");
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Apply Modular Unmerged Environment (Non-Destructive)", priority = 24)]
        public static void ApplyModularEnvironmentNonDestructive()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            _palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();

            var envRoot = GameObject.Find("Ch2_Environment_Mainland");
            Transform envParent = envRoot != null ? envRoot.transform : new GameObject("Ch2_Environment_Mainland").transform;

            string[] modularZones =
            {
                "Ch2_Zona0_SnowLanding",
                "Ch2_Adventure1_WindingPeninsula",
                "Ch2_IceCavern_GoaEs",
                "Ch2_IceCavern_Coaster1",
                "Ch2_Adventure2_WindingRapids",
                "Ch2_Adventure3_WindingCliffs",
                "Ch2_Adventure4_WindingDelta",
            };

            foreach (string zoneName in modularZones)
            {
                var old = GameObject.Find(zoneName);
                int siblingIdx = old != null ? old.transform.GetSiblingIndex() : -1;
                if (old != null) UnityEngine.Object.DestroyImmediate(old);

                var created = InstantiateEnvFbx(zoneName, envParent, smartWalkableColliders: true);
                if (created != null && siblingIdx >= 0)
                    created.transform.SetSiblingIndex(siblingIdx);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("<color=#93C5FD><b>[Chapter2SnowValleyBuilder]</b></color> Applied modular unmerged environment zones (v4.5 split) non-destructively!");
        }

        public static void BuildFullSnowForestScene()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.Refresh();
            EnsureProjectTags(new[] { "Telekinesable", "SlamButton" });
            _palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();

            // Snapshot any user-deleted canopy/wayfinding objects BEFORE clearing so rebuild never restores them!
            Chapter2SnowDressingBuilder.SnapshotExistingSceneDeletions();
            CleanupSceneForRebuild(scene);
            var (templatePodGO, templateGateGO, templateBtnGO, extractedContainer) = Chapter2SnowPuzzleStageBuilder.ExtractCapsuleRideTemplates();

            var vfxRoot = new GameObject("Ch2_SnowVFX_Particles");
            Chapter2SnowAtmosphereBuilder.SetupSnowAtmosphereAndVFX(vfxRoot.transform);
            Chapter1RevisiBuilder.CreateStudyGuideUICanvas();
            EnsurePauseMenu();

            // 1. Environment Mainland, Goa Es Vault, & Coaster Track Visuals
            var envRoot = new GameObject("Ch2_Environment_Mainland");
            BuildEnvironmentMeshes(envRoot.transform);

            // 2. Stage Puzzle 01..03 (terpisah penuh dari Zona Adventure!)
            Chapter2SnowPuzzleStageBuilder.BuildAllPuzzleStages(_palette, templatePodGO, templateGateGO, templateBtnGO);

            // 3. Zona Adventure 00..04 (Prefab Ch.1 + Goa Es + 3-Step Bounce + Chasing Log + Y-Fork!)
            var cp0 = Chapter2SnowObstaclesTool.RebuildZone0_LandingCove(_palette);
            Chapter2SnowObstaclesTool.RebuildZone1_IceCavern(_palette);
            Chapter2SnowObstaclesTool.RebuildZone2_GlacialGorge(_palette);
            Chapter2SnowObstaclesTool.RebuildZone3_BlizzardCliffs(_palette);
            Chapter2SnowObstaclesTool.RebuildZone4_FrostMeltFinale(_palette);

            // 4. Forest Canopy, Lanterns, Clouds & Wayfinding Coin Trails/Signs
            var dressRoot = new GameObject("Ch2_TearawaySnow_Dressing");
            Chapter2SnowDressingBuilder.DressSnowForestAndWayfinding(
                dressRoot.transform,
                (fbx, par, n, p, r, col) => Chapter2SnowObstaclesTool.InstantiateSnowProp(fbx, par, n, p, r, col, _palette),
                _palette);

            // 5. Poly & Olly + SplitScreen + SkyDrop + SafetyKillZone + Tutorial NPC Grounding
            var (polyCtrl, ollyCtrl) = SetupCharactersAndSplitScreen(cp0);
            SetupSkyDropAndHazards(cp0);
            SeatTutorialNpcsOnSnow();

            if (extractedContainer != null) UnityEngine.Object.DestroyImmediate(extractedContainer);
            foreach (var rGo in scene.GetRootGameObjects())
            {
                if (rGo != null && rGo.name == "__Ch2TemplatesTemp__")
                    UnityEngine.Object.DestroyImmediate(rGo);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);

            ValidateBuiltScene(polyCtrl, ollyCtrl);
            Debug.Log("<color=#93C5FD><b>[Chapter2SnowValleyBuilder]</b></color> SELESAI! Workflow modular ala Chapter 1 + Goa Es + Prefab Ch.1 siap dimainkan!");
        }

        private static void CleanupSceneForRebuild(UnityEngine.SceneManagement.Scene scene)
        {
            string[] toDestroy =
            {
                "Ch2_Environment_Mainland",
                "Ch2_SnowValley_Environment",
                "Ch2_CoastalValley_Environment",
                "Ch2_TearawaySnow_Dressing",
                "Ch2_SnowVFX_Particles",
                "Ch2_Snow_GlobalVolume",
                "Ch2_Snow_ReflectionProbe",
                "Ch2_Adventure_Zones",
                "Ch2_SkyDropIntro_Sequence",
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
                "Study_Island",
                "Walkway_To_StudyIsland",
                "Ground",
                "Ocean_Water",
                "Directional Light",
            };

            var nameSet = new HashSet<string>(toDestroy);
            foreach (var rGo in scene.GetRootGameObjects())
            {
                if (rGo == null) continue;
                bool isLegacyOrphan =
                    nameSet.Contains(rGo.name) ||
                    rGo.name == "__Ch2TemplatesTemp__" ||
                    rGo.name == "__TempGateTemplate__" ||
                    rGo.name == "__TempBtnTemplate__" ||
                    rGo.name.StartsWith("Button_") ||
                    rGo.name.StartsWith("Gate_Row") ||
                    rGo.name.StartsWith("Capsule_Pod_");
                if (isLegacyOrphan)
                    UnityEngine.Object.DestroyImmediate(rGo);
            }
        }

        private static void BuildEnvironmentMeshes(Transform parent)
        {
            string[] walkableEnvNames =
            {
                "Ch2_Mainland_ValleyTerrain",
                "Ch2_Zona0_SnowLanding",
                "Ch2_Adventure1_WindingPeninsula",
                "Ch2_IceCavern_GoaEs",
                "Ch2_IceCavern_Coaster1",
                "Ch2_Adventure2_WindingRapids",
                "Ch2_Adventure3_WindingCliffs",
                "Ch2_Adventure4_WindingDelta",
            };

            foreach (string envName in walkableEnvNames)
            {
                var go = InstantiateEnvFbx(envName, parent, smartWalkableColliders: true);
                if (go != null)
                {
                    var b = ComputeWorldBounds(go);
                    Debug.Log($"[SNOW_ENV] {envName} bounds center={b.center} size={b.size}");
                }
            }

            InstantiateEnvFbx("Ch2_FrostWater_River", parent, smartWalkableColliders: false);
            InstantiateEnvFbx("Ch2_FrostRiver_SideCliffs", parent, smartWalkableColliders: false);

            string[] coasterVisuals =
            {
                "Ch2_Coaster_Fase1", "Ch2_Coaster_Fase1_Pylons",
                "Ch2_Coaster_Fase2", "Ch2_Coaster_Fase2_Pylons",
                "Ch2_Coaster_Fase3_A", "Ch2_Coaster_Fase3_A_Pylons",
                "Ch2_Coaster_Fase3_B", "Ch2_Coaster_Fase3_B_Pylons",
            };
            foreach (string cv in coasterVisuals) InstantiateEnvFbx(cv, parent, smartWalkableColliders: false);

            // Station Arches aligned with extended Chapter 2 Z coordinates (Station A & B1 placed right at Coaster Goa Es mouths!)
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_Frost_StationDeck", parent, "Ch2_StationA_Arch", new Vector3(18f, 0.4f, 290f + Chapter2SnowPuzzleStageBuilder.DZ_FASE1), Quaternion.identity, false, _palette);
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_Frost_StationDeck", parent, "Ch2_StationB1_Arch", new Vector3(20f, 0.4f, 679f + Chapter2SnowPuzzleStageBuilder.DZ_FASE1), Quaternion.identity, false, _palette);
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_Frost_StationDeck", parent, "Ch2_StationB2_Arch", new Vector3(58f, 0.4f, 1010f + Chapter2SnowPuzzleStageBuilder.DZ_FASE2), Quaternion.identity, false, _palette);
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_Frost_StationDeck", parent, "Ch2_StationC1_Arch", new Vector3(60f, 0.4f, 1430f + Chapter2SnowPuzzleStageBuilder.DZ_FASE2), Quaternion.identity, false, _palette);
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_Frost_StationDeck", parent, "Ch2_StationC2_Arch", new Vector3(92f, 0.4f, 1760f + Chapter2SnowPuzzleStageBuilder.DZ_FASE3), Quaternion.identity, false, _palette);
            Chapter2SnowObstaclesTool.InstantiateSnowProp("Ch2_Frost_StationDeck", parent, "Ch2_StationD_Arch", new Vector3(92f, 1.4f, 2330f + Chapter2SnowPuzzleStageBuilder.DZ_FASE3), Quaternion.identity, false, _palette);
        }

        private static GameObject InstantiateEnvFbx(string fbxName, Transform parent, bool smartWalkableColliders)
        {
            string path = $"{EnvFbxDir}/{fbxName}.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogError($"[Chapter2SnowValleyBuilder] Missing Environment FBX: {path}");
                return null;
            }
            var go = UnityEngine.Object.Instantiate(asset, parent);
            go.name = fbxName;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            Chapter2SnowObstaclesTool.RemapMaterials(go, _palette);

            if (smartWalkableColliders)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    string sub = mf.gameObject.name;
                    // Decorative visual reliefs & Cave Ceiling skip MeshCollider so gameplay & camera never snag!
                    if (sub.Contains("MossAndReeds") || sub.Contains("MossPatch") ||
                        sub.Contains("FoldedSnowFlaps") || sub.Contains("FoldedSnowFlap") ||
                        sub.Contains("SnowBlanket") ||
                        sub.Contains("IcePatches") || sub.Contains("IcePatch") ||
                        sub.Contains("Ceiling"))
                        continue;

                    var mc = Chapter2SnowObstaclesTool.GetOrAdd<MeshCollider>(mf.gameObject);
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                }
            }
            return go;
        }

        private static (PolyController poly, OllyController olly) SetupCharactersAndSplitScreen(SimpleCheckpoint startCp)
        {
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

            var polyGO = EnsurePlayer("Poly", PolyPrefabPath, new Vector3(-2.2f, 1.2f, -134f));
            var ollyGO = EnsurePlayer("Olly", OllyPrefabPath, new Vector3(2.2f, 1.2f, -134f));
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
                    var so = new SerializedObject(dss);
                    so.FindProperty("polyTarget").objectReferenceValue = polyGO.transform;
                    so.FindProperty("ollyTarget").objectReferenceValue = ollyGO.transform;
                    if (polyCtrl != null) so.FindProperty("polyPlayer").objectReferenceValue = polyCtrl;
                    if (ollyCtrl != null) so.FindProperty("ollyPlayer").objectReferenceValue = ollyCtrl;
                    so.ApplyModifiedPropertiesWithoutUndo();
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

            PlayerRespawnSystem.SetActiveCheckpoint(startCp);
            return (polyCtrl, ollyCtrl);
        }

        private static void SetupSkyDropAndHazards(SimpleCheckpoint cp0)
        {
            var skyGO = new GameObject("Ch2_SkyDropIntro_Sequence");
            var sky = skyGO.AddComponent<SkyDropPodIntro>();
            var gliderPrefab = Chapter2SnowObstaclesTool.EnsureIntroGliderPrefab(_palette);
            var gliderAnchor = GameObject.Find("Zone_Adventure_00_LandingCove/Ch2_IntroGlider_Vehicle")?.transform;
            sky.ConfigureSharedVehicle(cp0, gliderPrefab, gliderAnchor, stayLanded: true, duration: 2.8f);

            var kzGO = new GameObject("SafetyKillZone");
            kzGO.transform.position = new Vector3(55f, -14.0f, 1520f);
            var col = kzGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(800f, 12f, 4000f);
            kzGO.AddComponent<WaterHazard>();
        }

        private static void SeatTutorialNpcsOnSnow()
        {
            var npcStart = GameObject.Find("NPC_Tutorial_Ch2_Start");
            if (npcStart != null)
            {
                npcStart.transform.position = new Vector3(0.0f, 1.45f, -126.0f);
                npcStart.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            var npcFase1 = GameObject.Find("NPC_Tutorial_Ch2_Fase1");
            if (npcFase1 != null)
            {
                npcFase1.transform.position = new Vector3(12.8f, 0.40f, 484.8f);
                npcFase1.transform.rotation = Quaternion.Euler(0f, 145f, 0f);
            }
            var npcFase2 = GameObject.Find("NPC_Tutorial_Ch2_Fase2");
            if (npcFase2 != null)
            {
                npcFase2.transform.position = new Vector3(52.2f, 0.40f, 1345.0f);
                npcFase2.transform.rotation = Quaternion.Euler(0f, 140f, 0f);
            }
            var npcFase3 = GameObject.Find("NPC_Tutorial_Ch2_Fase3");
            if (npcFase3 != null)
            {
                npcFase3.transform.position = new Vector3(82.0f, 1.34f, 2236.0f);
                npcFase3.transform.rotation = Quaternion.Euler(0f, -140f, 0f);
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

        private static Bounds ComputeWorldBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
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
                if (!found) { tp.InsertArrayElementAtIndex(tp.arraySize); tp.GetArrayElementAtIndex(tp.arraySize - 1).stringValue = tag; }
            }
            tm.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ValidateBuiltScene(PolyController poly, OllyController olly)
        {
            var tracks = UnityEngine.Object.FindObjectsByType<CurvedPathTrack>();
            var pods = UnityEngine.Object.FindObjectsByType<CapsulePodVehicle>();
            var checkpoints = UnityEngine.Object.FindObjectsByType<SimpleCheckpoint>();

            int badMats = 0, paperMats = 0, totalRenderers = 0;
            foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
            {
                totalRenderers++;
                foreach (var m in mr.sharedMaterials)
                {
                    if (m == null || (m.shader != null && m.shader.name.Contains("Error"))) badMats++;
                    else if (m.shader != null && m.shader.name.Contains("Tearaway_JunglePaper")) paperMats++;
                }
            }

            int coasterMinYDiff = 0;
            foreach (var t in tracks)
            {
                t.BakePath();
                float minY = float.MaxValue, maxY = float.MinValue;
                for (int s = 0; s <= 40; s++)
                {
                    Vector3 pt = t.GetPointOnTrack(s / 40f, 1, out _);
                    if (pt.y < minY) minY = pt.y;
                    if (pt.y > maxY) maxY = pt.y;
                }
                Debug.Log($"[CH2_SNOW_COASTER] Track='{t.name}' len={t.TotalLength:F1}m minY={minY:F2}m maxY={maxY:F2}m");
                if (maxY - minY > 3.0f) coasterMinYDiff++;
            }

            Debug.Log($"[CH2_SNOW_SCENE_SUMMARY] renderers={totalRenderers} paperMats={paperMats} badMats={badMats} tracks={tracks.Length} (3DCoasters={coasterMinYDiff}) pods={pods.Length} checkpoints={checkpoints.Length} poly={poly != null} olly={olly != null}");
        }
    }
}
#endif
