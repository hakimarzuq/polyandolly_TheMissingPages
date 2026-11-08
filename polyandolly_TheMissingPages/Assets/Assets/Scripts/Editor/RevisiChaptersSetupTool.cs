using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using PolyAndOlly.Cameras;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;
using Chapter1.Common;
using Chapter1.RiverCrossing;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Editor Setup Tool for creating SC_Chapter1-Revisi through SC_Chapter5-Revisi,
    /// connecting SC_MainMenu to SC_Chapter1-Revisi, and updating Poly & Olly prefabs
    /// (Poly 3-state Size Shifting + Olly Double Jump).
    /// </summary>
    public static class RevisiChaptersSetupTool
    {
        public static readonly string[] RevisiScenePaths = new string[]
        {
            "Assets/Scenes/SC_Chapter1-Revisi.unity",
            "Assets/Scenes/SC_Chapter2-Revisi.unity",
            "Assets/Scenes/SC_Chapter3-Revisi.unity",
            "Assets/Scenes/SC_Chapter4-Revisi.unity",
            "Assets/Scenes/SC_Chapter5-Revisi.unity"
        };

        private const string MainMenuScenePath = "Assets/Scenes/SC_MainMenu.unity";
        private const string PolyPrefabPath = "Assets/Assets/Prefabs/Characters/Poly_Player.prefab";
        private const string OllyPrefabPath = "Assets/Assets/Prefabs/Characters/Olly_Player.prefab";
        private const string SplitScreenPrefabPath = "Assets/Assets/Prefabs/Characters/CoopSplitScreen_System.prefab";
        private const string PauseMenuPrefabPath = "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab";

        [MenuItem("Tools/Poly & Olly/Setup Revisi Chapters (Ch 1-5 Revisi)", priority = 15)]
        public static void RunSetupFromMenu()
        {
            ExecuteSetup(false);
        }

        public static void RunSetupBatch()
        {
            ExecuteSetup(false);
        }

        public static void ExecuteSetup(bool showDialog = false)
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }

            Debug.Log("<color=cyan>[RevisiChaptersSetupTool]</color> Starting full setup for SC_Chapter1-Revisi..SC_Chapter5-Revisi & Character Abilities...");

            // 1. Update Olly Animator & Character Prefabs (Poly Size Shifting + Olly Double Jump)
            SetupOllyDoubleJumpAnimator();
            UpdateCharacterPrefabs();

            // 2. Create/Update SC_Chapter1-Revisi through SC_Chapter5-Revisi
            for (int i = 0; i < RevisiScenePaths.Length; i++)
            {
                string scenePath = RevisiScenePaths[i];
                string nextSceneName = (i < RevisiScenePaths.Length - 1)
                    ? Path.GetFileNameWithoutExtension(RevisiScenePaths[i + 1])
                    : "SC_MainMenu";

                CreateOrUpdateRevisiScene(scenePath, i + 1, nextSceneName);
            }

            // 3. Update SC_MainMenu to route New Game / fallback to SC_Chapter1-Revisi
            UpdateMainMenuRouting();

            // 4. Register all scenes in EditorBuildSettings (preserving SC_MainMenu at 0 and keeping original SC_Chapter1..5)
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=green>[RevisiChaptersSetupTool]</color> Completed setup of SC_Chapter1-Revisi..SC_Chapter5-Revisi, MainMenu routing, and Poly/Olly abilities!");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Revisi Chapters Setup Complete!",
                    "Berhasil menyiapkan:\n" +
                    "• SC_Chapter1-Revisi s/d SC_Chapter5-Revisi\n" +
                    "• Koneksi Main Menu -> SC_Chapter1-Revisi\n" +
                    "• Poly Size Shifting (Small, Normal, Large)\n" +
                    "• Olly Double Jump (maxJumps = 2)",
                    "OK"
                );
            }
        }

        private static void SetupOllyDoubleJumpAnimator()
        {
            const string ollyControllerPath = "Assets/Assets/Animator/OllyAnimator.controller";
            const string ollyJumpFbxPath = "Assets/Assets/Characters/Olly/anim/Jump.fbx";

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ollyControllerPath);
            if (controller == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:AnimatorController Olly");
                foreach (string guid in guids)
                {
                    controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(guid));
                    if (controller != null) break;
                }
            }
            if (controller == null) return;

            bool hasDoubleJumpParam = controller.parameters.Any(p => p.name == "DoubleJump" && p.type == AnimatorControllerParameterType.Trigger);
            if (!hasDoubleJumpParam)
            {
                controller.AddParameter("DoubleJump", AnimatorControllerParameterType.Trigger);
            }

            AnimationClip jumpClip = null;
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(ollyJumpFbxPath);
            if (subAssets != null)
            {
                foreach (var obj in subAssets)
                {
                    if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    {
                        jumpClip = clip;
                        break;
                    }
                }
            }

            if (jumpClip != null && controller.layers != null && controller.layers.Length > 0)
            {
                AnimatorStateMachine sm = controller.layers[0].stateMachine;
                var existing = sm.states.FirstOrDefault(s => s.state != null && s.state.name == "DoubleJump_Action");
                AnimatorState djState = existing.state;
                if (djState == null)
                {
                    djState = sm.AddState("DoubleJump_Action", new Vector3(330f, -240f, 0f));
                }
                djState.motion = jumpClip;

                if (!sm.anyStateTransitions.Any(t => t.destinationState == djState))
                {
                    var trans = sm.AddAnyStateTransition(djState);
                    trans.hasExitTime = false;
                    trans.duration = 0.05f;
                    trans.canTransitionToSelf = true;
                    trans.AddCondition(AnimatorConditionMode.If, 0f, "DoubleJump");
                }

                var idleState = sm.states.Select(s => s.state).FirstOrDefault(s => s != null && s.name.Equals("Idle", StringComparison.OrdinalIgnoreCase)) ?? sm.defaultState;
                if (idleState != null && !djState.transitions.Any(t => t.destinationState == idleState))
                {
                    var toIdle = djState.AddTransition(idleState);
                    toIdle.hasExitTime = false;
                    toIdle.duration = 0.1f;
                    toIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
                }
            }

            EditorUtility.SetDirty(controller);
        }

        private static void UpdateCharacterPrefabs()
        {
            GameObject polyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PolyPrefabPath);
            if (polyPrefab != null)
            {
                PolyController poly = polyPrefab.GetComponent<PolyController>();
                if (poly != null)
                {
                    SerializedObject so = new SerializedObject(poly);
                    SetPropFloat(so, "doubleJumpForce", 8.5f);
                    SetPropInt(so, "maxJumps", 2);
                    SetPropBool(so, "enableSizeShifting", true);
                    SetPropFloat(so, "smallScaleMultiplier", 0.5f);
                    SetPropFloat(so, "normalScaleMultiplier", 1.0f);
                    SetPropFloat(so, "largeScaleMultiplier", 1.6f);
                    SetPropFloat(so, "sizeTransitionSpeed", 10.0f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(polyPrefab);
                }
            }

            GameObject ollyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OllyPrefabPath);
            if (ollyPrefab != null)
            {
                OllyController olly = ollyPrefab.GetComponent<OllyController>();
                if (olly != null)
                {
                    SerializedObject so = new SerializedObject(olly);
                    SetPropInt(so, "maxJumps", 2);
                    SetPropFloat(so, "jumpForce", 8.0f);
                    SetPropFloat(so, "doubleJumpForce", 8.5f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(ollyPrefab);
                }
            }
        }

        private static void CreateOrUpdateRevisiScene(string scenePath, int chapterNumber, string nextSceneName)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Directional Light
            GameObject lightGO = new GameObject("Directional Light");
            Light light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.96f, 0.88f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 2. Environment Root (Arena Floor + Safety Kill Zone)
            GameObject envRoot = new GameObject("Environment_Root");

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Arena_Floor";
            floor.transform.SetParent(envRoot.transform, false);
            floor.transform.position = new Vector3(0f, -0.5f, 10f);
            floor.transform.localScale = new Vector3(45f, 1f, 55f);

            GameObject killZone = new GameObject("SafetyKillZone");
            killZone.transform.SetParent(envRoot.transform, false);
            killZone.transform.position = new Vector3(0f, -12f, 10f);
            BoxCollider killCol = killZone.AddComponent<BoxCollider>();
            killCol.isTrigger = true;
            killCol.size = new Vector3(250f, 2f, 250f);
            killZone.AddComponent<WaterHazard>();

            // 3. Instantiate Poly & Olly Prefabs
            GameObject polyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PolyPrefabPath);
            GameObject ollyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OllyPrefabPath);

            GameObject polyGO = polyPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(polyPrefab)
                : new GameObject("Poly", typeof(Rigidbody), typeof(CapsuleCollider), typeof(PolyController));
            polyGO.name = "Poly";
            polyGO.tag = "Player";
            polyGO.transform.position = new Vector3(-2.0f, 0.2f, 0f);
            polyGO.transform.rotation = Quaternion.identity;

            GameObject ollyGO = ollyPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(ollyPrefab)
                : new GameObject("Olly", typeof(Rigidbody), typeof(CapsuleCollider), typeof(OllyController), typeof(OllyTelekinesis));
            ollyGO.name = "Olly";
            ollyGO.tag = "Player";
            ollyGO.transform.position = new Vector3(2.0f, 0.2f, 0f);
            ollyGO.transform.rotation = Quaternion.identity;

            PolyController polyCtrl = polyGO.GetComponent<PolyController>();
            OllyController ollyCtrl = ollyGO.GetComponent<OllyController>();

            // 4. Instantiate CoopSplitScreen_System
            GameObject splitScreenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SplitScreenPrefabPath);
            GameObject splitScreenGO = splitScreenPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(splitScreenPrefab)
                : new GameObject("CoopSplitScreen_System", typeof(DynamicSplitScreen));
            splitScreenGO.name = "CoopSplitScreen_System";

            WireSplitScreenCameras(splitScreenGO, polyGO, ollyGO, polyCtrl, ollyCtrl);

            // 5. GameManager (CoopInputManager + ProgressRestorer + PlayerRespawnSystem)
            GameObject gameManagerGO = new GameObject("GameManager");
            CoopInputManager coopInput = gameManagerGO.AddComponent<CoopInputManager>();
            gameManagerGO.AddComponent<ProgressRestorer>();
            gameManagerGO.AddComponent<PlayerRespawnSystem>();

            SerializedObject serializedCoop = new SerializedObject(coopInput);
            if (polyCtrl != null)
            {
                SetPropObj(serializedCoop, "polyController", polyCtrl);
                SetPropObj(serializedCoop, "polyPlayerInput", polyGO.GetComponent<PlayerInput>());
            }
            if (ollyCtrl != null)
            {
                SetPropObj(serializedCoop, "ollyController", ollyCtrl);
                SetPropObj(serializedCoop, "ollyPlayerInput", ollyGO.GetComponent<PlayerInput>());
            }
            serializedCoop.ApplyModifiedPropertiesWithoutUndo();

            // 6. PauseMenuCanvas + EventSystem
            GameObject pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuPrefabPath);
            if (pausePrefab != null)
            {
                GameObject pauseGO = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab);
                pauseGO.name = "PauseMenuCanvas";
            }

            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject esGO = new GameObject("EventSystem");
                esGO.AddComponent<EventSystem>();
                esGO.AddComponent<InputSystemUIInputModule>();
            }

            // 7. Initial Checkpoint (Checkpoint_0_Start)
            GameObject cpGO = new GameObject("Checkpoint_0_Start");
            cpGO.transform.position = new Vector3(0f, 1.0f, 0f);
            BoxCollider cpCol = cpGO.AddComponent<BoxCollider>();
            cpCol.isTrigger = true;
            cpCol.size = new Vector3(10f, 3f, 6f);

            GameObject sp1 = new GameObject("SpawnPoint_P1");
            sp1.transform.SetParent(cpGO.transform, false);
            sp1.transform.position = new Vector3(-2.0f, 0.2f, 0f);

            GameObject sp2 = new GameObject("SpawnPoint_P2");
            sp2.transform.SetParent(cpGO.transform, false);
            sp2.transform.position = new Vector3(2.0f, 0.2f, 0f);

            SimpleCheckpoint cp = cpGO.AddComponent<SimpleCheckpoint>();
            SerializedObject cpSO = new SerializedObject(cp);
            SetPropObj(cpSO, "spawnPointPlayer1", sp1.transform);
            SetPropObj(cpSO, "spawnPointPlayer2", sp2.transform);
            SetPropInt(cpSO, "checkpointIndex", 0);
            SetPropBool(cpSO, "isInitialCheckpoint", true);
            SetPropBool(cpSO, "requireBothPlayers", false);
            cpSO.ApplyModifiedPropertiesWithoutUndo();

            // 8. Next Chapter Transition Portal
            GameObject portalGO = new GameObject($"Portal_To_{nextSceneName}");
            portalGO.transform.position = new Vector3(0f, 1.5f, 32f);
            BoxCollider portalCol = portalGO.AddComponent<BoxCollider>();
            portalCol.isTrigger = true;
            portalCol.size = new Vector3(6f, 4f, 3f);

            SceneTransitionTrigger trigger = portalGO.AddComponent<SceneTransitionTrigger>();
            SerializedObject trigSO = new SerializedObject(trigger);
            SetPropString(trigSO, "targetSceneName", nextSceneName);
            trigSO.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"<color=green>[RevisiChaptersSetupTool]</color> Saved {scenePath} (Ch {chapterNumber} Revisi -> {nextSceneName})");
        }

        private static void WireSplitScreenCameras(GameObject splitScreenGO, GameObject polyGO, GameObject ollyGO, PolyController polyCtrl, OllyController ollyCtrl)
        {
            Camera polyCam = null;
            Camera ollyCam = null;
            Camera sharedCam = null;

            foreach (Camera cam in splitScreenGO.GetComponentsInChildren<Camera>(true))
            {
                if (cam.name.IndexOf("Poly", StringComparison.OrdinalIgnoreCase) >= 0) polyCam = cam;
                else if (cam.name.IndexOf("Olly", StringComparison.OrdinalIgnoreCase) >= 0) ollyCam = cam;
                else if (cam.name.IndexOf("Shared", StringComparison.OrdinalIgnoreCase) >= 0) sharedCam = cam;
            }

            DynamicSplitScreen dynSplit = splitScreenGO.GetComponentInChildren<DynamicSplitScreen>(true);
            if (dynSplit != null)
            {
                SerializedObject so = new SerializedObject(dynSplit);
                if (sharedCam != null) SetPropObj(so, "sharedCamera", sharedCam);
                if (polyCam != null) SetPropObj(so, "polyCamera", polyCam);
                if (ollyCam != null) SetPropObj(so, "ollyCamera", ollyCam);
                SetPropObj(so, "polyTarget", polyGO.transform);
                SetPropObj(so, "ollyTarget", ollyGO.transform);
                SetPropObj(so, "polyPlayer", polyCtrl);
                SetPropObj(so, "ollyPlayer", ollyCtrl);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (polyCam != null)
            {
                CameraController cc = polyCam.GetComponent<CameraController>();
                if (cc != null)
                {
                    SerializedObject ccSO = new SerializedObject(cc);
                    SetPropObj(ccSO, "target", polyGO.transform);
                    ccSO.ApplyModifiedPropertiesWithoutUndo();
                }
                if (polyCtrl != null)
                {
                    SerializedObject pSO = new SerializedObject(polyCtrl);
                    SetPropObj(pSO, "customAssignedCamera", polyCam);
                    pSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (ollyCam != null)
            {
                CameraController cc = ollyCam.GetComponent<CameraController>();
                if (cc != null)
                {
                    SerializedObject ccSO = new SerializedObject(cc);
                    SetPropObj(ccSO, "target", ollyGO.transform);
                    ccSO.ApplyModifiedPropertiesWithoutUndo();
                }
                if (ollyCtrl != null)
                {
                    SerializedObject oSO = new SerializedObject(ollyCtrl);
                    SetPropObj(oSO, "customAssignedCamera", ollyCam);
                    oSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void UpdateMainMenuRouting()
        {
            if (!File.Exists(MainMenuScenePath)) return;

            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            bool modified = false;

            MainMenuController mmc = UnityEngine.Object.FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            if (mmc != null)
            {
                SerializedObject so = new SerializedObject(mmc);
                SetPropString(so, "chapter1SceneName", "SC_Chapter1-Revisi");
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mmc);
                modified = true;
            }

            JoinManagerController[] jmcs = UnityEngine.Object.FindObjectsByType<JoinManagerController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var jmc in jmcs)
            {
                if (jmc == null) continue;
                SerializedObject so = new SerializedObject(jmc);
                SetPropString(so, "targetChapterScene", "SC_Chapter1-Revisi");
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(jmc);
                modified = true;
            }

            if (modified)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("<color=green>[RevisiChaptersSetupTool]</color> Updated SC_MainMenu routing to SC_Chapter1-Revisi.");
            }
        }

        private static void UpdateBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

            // Ensure SC_MainMenu is at index 0
            scenes.RemoveAll(s => s.path == MainMenuScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(MainMenuScenePath, true));

            // Add all Revisi scenes enabled
            foreach (string revPath in RevisiScenePaths)
            {
                int idx = scenes.FindIndex(s => s.path == revPath);
                if (idx >= 0)
                {
                    scenes[idx].enabled = true;
                }
                else
                {
                    scenes.Add(new EditorBuildSettingsScene(revPath, true));
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"<color=green>[RevisiChaptersSetupTool]</color> Registered all Revisi scenes in EditorBuildSettings (Total scenes: {scenes.Count}).");
        }

        private static void SetPropObj(SerializedObject so, string name, UnityEngine.Object val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.objectReferenceValue = val;
        }

        private static void SetPropString(SerializedObject so, string name, string val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.stringValue = val;
        }

        private static void SetPropInt(SerializedObject so, string name, int val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = val;
        }

        private static void SetPropFloat(SerializedObject so, string name, float val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = val;
        }

        private static void SetPropBool(SerializedObject so, string name, bool val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = val;
        }
    }
}
