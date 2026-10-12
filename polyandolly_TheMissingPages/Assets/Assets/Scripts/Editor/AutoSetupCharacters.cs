using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Cameras;

namespace PolyAndOlly.EditorTools
{
    public static class AutoSetupCharacters
    {
        [MenuItem("Tools/Poly & Olly/Auto-Setup Scene & Characters")]
        public static void SetupSceneAndCharacters()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Poly & Olly Auto-Setup");
            int undoGroup = Undo.GetCurrentGroup();

            Debug.Log("[AutoSetup] Starting automated scene and character configuration...");

            // 1. Ensure Ground Plane exists
            EnsureGroundExists();

            // 2. Locate or instantiate Poly & Olly
            GameObject polyGO = FindOrInstantiateCharacter("Poly", "Assets/Assets/Characters/Poly/Poly.fbx", new Vector3(-2.5f, 0f, 0f));
            GameObject ollyGO = FindOrInstantiateCharacter("Olly", "Assets/Assets/Characters/Olly/Olly.fbx", new Vector3(2.5f, 0f, 0f));

            if (polyGO == null || ollyGO == null)
            {
                EditorUtility.DisplayDialog("Error", "Could not find or instantiate Poly and Olly characters.", "OK");
                return;
            }

            // 3. Configure Poly Components
            ConfigureCharacter(polyGO, PlayerType.Poly);

            // 4. Configure Olly Components
            ConfigureCharacter(ollyGO, PlayerType.Olly);

            // 5. Setup Animator Controllers with Idle & Walk
            SetupAnimatorController(polyGO, "Poly", "Assets/Assets/Characters/Poly/anim/Neutral Idle.fbx", "Assets/Assets/Characters/Poly/anim/Standard Walk.fbx");
            SetupAnimatorController(ollyGO, "Olly", "Assets/Assets/Characters/Olly/anim/Happy Idle.fbx", "Assets/Assets/Characters/Olly/anim/Happy Walk.fbx");

            // 6. Setup DynamicSplitScreenManager with 3 Cameras
            SetupCameraSystem(polyGO, ollyGO);

            Undo.CollapseUndoOperations(undoGroup);
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();

            EditorUtility.DisplayDialog(
                "Auto-Setup Complete! 🎉",
                "Poly & Olly have been fully configured!\n\n" +
                "✓ Rigidbody & Constraints (Freeze Rotation X/Y/Z)\n" +
                "✓ CapsuleCollider fitted to models\n" +
                "✓ PolyController & OllyController attached\n" +
                "✓ Animator Controllers with 'IsWalking' created & linked\n" +
                "✓ DynamicSplitScreenManager with 3 Cameras configured\n" +
                "✓ Ground plane created\n\n" +
                "Press PLAY to test movement with WASD (Poly) and Arrow Keys (Olly)!",
                "Awesome!"
            );
        }

        private static GameObject FindOrInstantiateCharacter(string characterName, string assetPath, Vector3 defaultSpawnPos)
        {
            // First search in scene
            GameObject found = GameObject.Find(characterName);
            if (found != null) return found;

            // Search by partial match in scene
            foreach (GameObject rootGo in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (rootGo.name.IndexOf(characterName, System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                    !rootGo.name.Contains("Camera") && !rootGo.name.Contains("Manager"))
                {
                    rootGo.name = characterName; // Clean up name
                    return rootGo;
                }
            }

            // If not found in scene, instantiate from FBX asset
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = characterName;
                instance.transform.position = defaultSpawnPos;
                Undo.RegisterCreatedObjectUndo(instance, "Instantiate " + characterName);
                return instance;
            }

            return null;
        }

        private static void ConfigureCharacter(GameObject go, PlayerType type)
        {
            Undo.RecordObject(go, "Configure Character " + go.name);

            // 1. Rigidbody
            Rigidbody rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = Undo.AddComponent<Rigidbody>(go);

            rb.mass = 1.0f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            // Critical requirement: Freeze Rotation X, Y, Z
            rb.constraints = RigidbodyConstraints.FreezeRotationX |
                             RigidbodyConstraints.FreezeRotationY |
                             RigidbodyConstraints.FreezeRotationZ;

            // 2. CapsuleCollider (Intelligently fit to model bounds)
            CapsuleCollider col = go.GetComponent<CapsuleCollider>();
            if (col == null) col = Undo.AddComponent<CapsuleCollider>(go);

            col.direction = 1; // Y-axis

            SkinnedMeshRenderer smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr != null && smr.sharedMesh != null)
            {
                Bounds meshBounds = smr.sharedMesh.bounds;
                float height = Mathf.Max(meshBounds.size.y * go.transform.localScale.y, 1.4f);
                float radius = Mathf.Max(meshBounds.extents.x * go.transform.localScale.x, 0.35f);
                col.height = height;
                col.radius = Mathf.Clamp(radius, 0.25f, 0.5f);
                col.center = new Vector3(0f, col.height * 0.5f, 0f);
            }
            else
            {
                col.height = 1.7f;
                col.radius = 0.35f;
                col.center = new Vector3(0f, 0.85f, 0f);
            }

            // 3. Attach respective Controller
            if (type == PlayerType.Poly)
            {
                // Remove OllyController if present
                OllyController oldOlly = go.GetComponent<OllyController>();
                if (oldOlly != null) Undo.DestroyObjectImmediate(oldOlly);

                PolyController polyCtrl = go.GetComponent<PolyController>();
                if (polyCtrl == null) polyCtrl = Undo.AddComponent<PolyController>(go);

                // Setup Ground Check child point
                Transform groundCheck = go.transform.Find("GroundCheckPoint");
                if (groundCheck == null)
                {
                    GameObject gcObj = new GameObject("GroundCheckPoint");
                    gcObj.transform.SetParent(go.transform, false);
                    gcObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                    groundCheck = gcObj.transform;
                    Undo.RegisterCreatedObjectUndo(gcObj, "Create GroundCheckPoint");
                }

                SerializedObject so = new SerializedObject(polyCtrl);
                SerializedProperty gcProp = so.FindProperty("groundCheck") ?? so.FindProperty("groundCheckPoint");
                if (gcProp != null) gcProp.objectReferenceValue = groundCheck;
                so.ApplyModifiedProperties();
            }
            else
            {
                // Remove PolyController if present
                PolyController oldPoly = go.GetComponent<PolyController>();
                if (oldPoly != null) Undo.DestroyObjectImmediate(oldPoly);

                OllyController ollyCtrl = go.GetComponent<OllyController>();
                if (ollyCtrl == null) ollyCtrl = Undo.AddComponent<OllyController>(go);

                // Setup Telekinesis Hold Point
                Transform holdPoint = go.transform.Find("TelekinesisHoldPoint");
                if (holdPoint == null)
                {
                    GameObject hpObj = new GameObject("TelekinesisHoldPoint");
                    hpObj.transform.SetParent(go.transform, false);
                    hpObj.transform.localPosition = new Vector3(0f, 1.2f, 1.8f);
                    holdPoint = hpObj.transform;
                    Undo.RegisterCreatedObjectUndo(hpObj, "Create TelekinesisHoldPoint");
                }

                SerializedObject so = new SerializedObject(ollyCtrl);
                so.FindProperty("telekinesisHoldPoint").objectReferenceValue = holdPoint;
                so.ApplyModifiedProperties();
            }

            // 4. Ensure Animator component exists
            Animator animator = go.GetComponent<Animator>();
            if (animator == null) animator = go.GetComponentInChildren<Animator>();
            if (animator == null) animator = Undo.AddComponent<Animator>(go);
            animator.applyRootMotion = false; // RigidBody handles motion

            // 5. PlayerInput Component
            PlayerInput pInput = go.GetComponent<PlayerInput>();
            if (pInput == null)
            {
                pInput = Undo.AddComponent<PlayerInput>(go);
            }

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if (inputAsset != null)
            {
                pInput.actions = inputAsset;
                pInput.defaultActionMap = "Player";
                pInput.notificationBehavior = PlayerNotifications.SendMessages;
            }

            // 6. PlayerSlam Component
            PlayerSlam slam = go.GetComponent<PlayerSlam>();
            if (slam == null)
            {
                slam = Undo.AddComponent<PlayerSlam>(go);
            }

            EditorUtility.SetDirty(go);
        }

        private static void SetupAnimatorController(GameObject characterGO, string name, string idleFbxPath, string walkFbxPath)
        {
            string folderPath = "Assets/Assets/Characters/" + name;
            string controllerPath = folderPath + "/" + name + "_AnimatorController.controller";

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);

            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

                // Add Parameters
                controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

                // Load Animation Clips from FBX
                AnimationClip idleClip = LoadFirstAnimationClip(idleFbxPath);
                AnimationClip walkClip = LoadFirstAnimationClip(walkFbxPath);

                var rootStateMachine = controller.layers[0].stateMachine;

                // Create States
                var idleState = rootStateMachine.AddState("Idle");
                idleState.motion = idleClip;

                var walkState = rootStateMachine.AddState("Walk");
                walkState.motion = walkClip;

                // Transitions: Idle -> Walk
                var toWalk = idleState.AddTransition(walkState);
                toWalk.AddCondition(AnimatorConditionMode.If, 0, "IsWalking");
                toWalk.hasExitTime = false;
                toWalk.duration = 0.15f;

                // Transitions: Walk -> Idle
                var toIdle = walkState.AddTransition(idleState);
                toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWalking");
                toIdle.hasExitTime = false;
                toIdle.duration = 0.15f;

                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
            }

            Animator anim = characterGO.GetComponent<Animator>();
            if (anim == null) anim = characterGO.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                anim.runtimeAnimatorController = controller;
                EditorUtility.SetDirty(anim);
            }
        }

        private static AnimationClip LoadFirstAnimationClip(string fbxPath)
        {
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (Object obj in allAssets)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }

        private static void SetupCameraSystem(GameObject polyGO, GameObject ollyGO)
        {
            GameObject managerGO = GameObject.Find("DynamicSplitScreenManager");
            if (managerGO == null)
            {
                managerGO = new GameObject("DynamicSplitScreenManager");
                Undo.RegisterCreatedObjectUndo(managerGO, "Create DynamicSplitScreenManager");
            }

            DynamicSplitScreen splitScreen = managerGO.GetComponent<DynamicSplitScreen>();
            if (splitScreen == null)
            {
                splitScreen = Undo.AddComponent<DynamicSplitScreen>(managerGO);
            }

            // 1. Shared Camera (re-use Main Camera if present)
            Camera sharedCam = Camera.main;
            if (sharedCam == null)
            {
                GameObject sharedObj = GameObject.Find("Shared Camera");
                if (sharedObj == null)
                {
                    sharedObj = new GameObject("Shared Camera");
                    Undo.RegisterCreatedObjectUndo(sharedObj, "Create Shared Camera");
                }
                sharedCam = sharedObj.GetComponent<Camera>();
                if (sharedCam == null) sharedCam = sharedObj.AddComponent<Camera>();
            }

            sharedCam.gameObject.name = "Shared Camera";
            sharedCam.tag = "MainCamera";
            sharedCam.transform.position = new Vector3(0f, 9f, -12f);
            sharedCam.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            sharedCam.enabled = true;

            // Ensure AudioListener on Shared Camera
            AudioListener sharedListener = sharedCam.GetComponent<AudioListener>();
            if (sharedListener == null) sharedCam.gameObject.AddComponent<AudioListener>();

            // 2. Poly Camera
            GameObject polyCamObj = GameObject.Find("Poly Camera");
            if (polyCamObj == null)
            {
                polyCamObj = new GameObject("Poly Camera");
                polyCamObj.transform.SetParent(managerGO.transform, false);
                Undo.RegisterCreatedObjectUndo(polyCamObj, "Create Poly Camera");
            }
            Camera polyCam = polyCamObj.GetComponent<Camera>();
            if (polyCam == null) polyCam = polyCamObj.AddComponent<Camera>();

            // Remove extra AudioListener to prevent duplicate listener warnings
            AudioListener polyListener = polyCamObj.GetComponent<AudioListener>();
            if (polyListener != null) Undo.DestroyObjectImmediate(polyListener);

            polyCam.transform.position = new Vector3(-2.5f, 6f, -7f);
            polyCam.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            polyCam.enabled = false;

            // 3. Olly Camera
            GameObject ollyCamObj = GameObject.Find("Olly Camera");
            if (ollyCamObj == null)
            {
                ollyCamObj = new GameObject("Olly Camera");
                ollyCamObj.transform.SetParent(managerGO.transform, false);
                Undo.RegisterCreatedObjectUndo(ollyCamObj, "Create Olly Camera");
            }
            Camera ollyCam = ollyCamObj.GetComponent<Camera>();
            if (ollyCam == null) ollyCam = ollyCamObj.AddComponent<Camera>();

            AudioListener ollyListener = ollyCamObj.GetComponent<AudioListener>();
            if (ollyListener != null) Undo.DestroyObjectImmediate(ollyListener);

            ollyCam.transform.position = new Vector3(2.5f, 6f, -7f);
            ollyCam.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            ollyCam.enabled = false;

            // Wire all references into DynamicSplitScreen
            SerializedObject so = new SerializedObject(splitScreen);
            so.FindProperty("sharedCamera").objectReferenceValue = sharedCam;
            so.FindProperty("polyCamera").objectReferenceValue = polyCam;
            so.FindProperty("ollyCamera").objectReferenceValue = ollyCam;
            so.FindProperty("polyTarget").objectReferenceValue = polyGO.transform;
            so.FindProperty("ollyTarget").objectReferenceValue = ollyGO.transform;
            so.FindProperty("polyPlayer").objectReferenceValue = polyGO.GetComponent<PolyController>();
            so.FindProperty("ollyPlayer").objectReferenceValue = ollyGO.GetComponent<OllyController>();
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(splitScreen);
        }

        private static void EnsureGroundExists()
        {
            // Check if any collider is under origin
            Collider[] existing = Physics.OverlapBox(new Vector3(0f, -0.5f, 0f), new Vector3(5f, 1f, 5f));
            if (existing != null && existing.Length > 0) return;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, -0.25f, 0f);
            ground.transform.localScale = new Vector3(50f, 0.5f, 50f);
            Undo.RegisterCreatedObjectUndo(ground, "Create Ground Plane");
        }

        [MenuItem("Tools/Poly & Olly/Setup Permanent Split-Screen (It Takes Two Style)")]
        public static void SetupPermanentSplitScreen()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Setup Permanent Split-Screen");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject polyGO = GameObject.Find("Poly");
            GameObject ollyGO = GameObject.Find("Olly");

            if (polyGO == null || ollyGO == null)
            {
                EditorUtility.DisplayDialog("Error", "Please ensure Poly and Olly are in the scene first.", "OK");
                return;
            }

            // 1. Remove previous DynamicSplitScreenManager and Shared Camera
            GameObject oldManager = GameObject.Find("DynamicSplitScreenManager");
            if (oldManager != null) Undo.DestroyObjectImmediate(oldManager);

            GameObject oldShared = GameObject.Find("Shared Camera");
            if (oldShared != null) Undo.DestroyObjectImmediate(oldShared);

            // 2. Setup Poly Camera (Left Half)
            GameObject polyCamObj = GameObject.Find("Poly Camera");
            if (polyCamObj == null)
            {
                polyCamObj = new GameObject("Poly Camera");
                Undo.RegisterCreatedObjectUndo(polyCamObj, "Create Poly Camera");
            }
            Camera polyCam = polyCamObj.GetComponent<Camera>();
            if (polyCam == null) polyCam = Undo.AddComponent<Camera>(polyCamObj);

            polyCam.tag = "MainCamera";
            polyCam.rect = new Rect(0f, 0f, 0.5f, 1f);
            polyCam.enabled = true;

            // AudioListener on Poly Camera
            AudioListener polyListener = polyCamObj.GetComponent<AudioListener>();
            if (polyListener == null) Undo.AddComponent<AudioListener>(polyCamObj);

            CameraController polyCC = polyCamObj.GetComponent<CameraController>();
            if (polyCC == null) polyCC = Undo.AddComponent<CameraController>(polyCamObj);

            SerializedObject polyCC_SO = new SerializedObject(polyCC);
            polyCC_SO.FindProperty("screenSide").enumValueIndex = (int)ScreenSide.LeftHalf;
            polyCC_SO.FindProperty("target").objectReferenceValue = polyGO.transform;
            polyCC_SO.FindProperty("offset").vector3Value = new Vector3(0f, 4.0f, -6.0f);
            polyCC_SO.FindProperty("smoothSpeed").floatValue = 7.5f;
            polyCC_SO.FindProperty("lookAtHeightOffset").floatValue = 1.2f;
            polyCC_SO.ApplyModifiedProperties();
            polyCC.SnapToTarget();

            // 3. Setup Olly Camera (Right Half)
            GameObject ollyCamObj = GameObject.Find("Olly Camera");
            if (ollyCamObj == null)
            {
                ollyCamObj = new GameObject("Olly Camera");
                Undo.RegisterCreatedObjectUndo(ollyCamObj, "Create Olly Camera");
            }
            Camera ollyCam = ollyCamObj.GetComponent<Camera>();
            if (ollyCam == null) ollyCam = Undo.AddComponent<Camera>(ollyCamObj);

            ollyCam.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            ollyCam.enabled = true;

            // Remove AudioListener from Olly Camera to prevent duplicate warnings
            AudioListener ollyListener = ollyCamObj.GetComponent<AudioListener>();
            if (ollyListener != null) Undo.DestroyObjectImmediate(ollyListener);

            CameraController ollyCC = ollyCamObj.GetComponent<CameraController>();
            if (ollyCC == null) ollyCC = Undo.AddComponent<CameraController>(ollyCamObj);

            SerializedObject ollyCC_SO = new SerializedObject(ollyCC);
            ollyCC_SO.FindProperty("screenSide").enumValueIndex = (int)ScreenSide.RightHalf;
            ollyCC_SO.FindProperty("target").objectReferenceValue = ollyGO.transform;
            ollyCC_SO.FindProperty("offset").vector3Value = new Vector3(0f, 4.0f, -6.0f);
            ollyCC_SO.FindProperty("smoothSpeed").floatValue = 7.5f;
            ollyCC_SO.FindProperty("lookAtHeightOffset").floatValue = 1.2f;
            ollyCC_SO.ApplyModifiedProperties();
            ollyCC.SnapToTarget();

            // 4. Assign cameras to player controllers
            BasePlayerController polyCtrl = polyGO.GetComponent<BasePlayerController>();
            if (polyCtrl != null)
            {
                SerializedObject pso = new SerializedObject(polyCtrl);
                pso.FindProperty("customAssignedCamera").objectReferenceValue = polyCam;
                pso.ApplyModifiedProperties();
            }

            BasePlayerController ollyCtrl = ollyGO.GetComponent<BasePlayerController>();
            if (ollyCtrl != null)
            {
                SerializedObject oso = new SerializedObject(ollyCtrl);
                oso.FindProperty("customAssignedCamera").objectReferenceValue = ollyCam;
                oso.ApplyModifiedProperties();
            }

            Undo.CollapseUndoOperations(undoGroup);
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();

            EditorUtility.DisplayDialog(
                "Permanent Split-Screen Ready! 🎬",
                "Configured permanent vertical split-screen:\n\n" +
                "• Poly Camera: Left Viewport (X: 0, W: 0.5), follows Poly\n" +
                "• Olly Camera: Right Viewport (X: 0.5, W: 0.5), follows Olly\n" +
                "• Single AudioListener on Poly Camera\n" +
                "• DynamicSplitScreenManager and Shared Camera removed\n\n" +
                "Press PLAY to experience It Takes Two split-screen!",
                "Awesome!"
            );
        }
    }
}
