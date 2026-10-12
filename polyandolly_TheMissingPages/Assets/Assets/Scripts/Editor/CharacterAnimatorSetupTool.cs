using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace PolyAndOlly.EditorTools
{
    public static class CharacterAnimatorSetupTool
    {
        private const string PolyIdlePath = "Assets/Assets/Characters/Poly/anim/Neutral Idle.fbx";
        private const string PolyWalkPath = "Assets/Assets/Characters/Poly/anim/Standard Walk.fbx";
        private const string OllyIdlePath = "Assets/Assets/Characters/Olly/anim/Happy Idle.fbx";
        private const string OllyWalkPath = "Assets/Assets/Characters/Olly/anim/Happy Walk.fbx";

        private const string PolyControllerPath = "Assets/PolyAnimator.controller";
        private const string OllyControllerPath = "Assets/OllyAnimator.controller";

        [MenuItem("Tools/Setup Character Animators")]
        public static void SetupAnimators()
        {
            Debug.Log("<color=cyan>[SetupCharacterAnimators] Starting Animator Controller automation...</color>");

            // 1. Build Poly Animator Controller
            AnimatorController polyController = CreateCharacterAnimatorController(
                "Poly",
                PolyControllerPath,
                PolyIdlePath,
                PolyWalkPath
            );

            // 2. Build Olly Animator Controller
            AnimatorController ollyController = CreateCharacterAnimatorController(
                "Olly",
                OllyControllerPath,
                OllyIdlePath,
                OllyWalkPath
            );

            // 3. Assign to GameObjects in the active scene
            AssignControllerToSceneObject("Poly", polyController);
            AssignControllerToSceneObject("Olly", ollyController);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Animator Setup Complete! 🎉",
                "Successfully created and configured:\n\n" +
                "• Assets/PolyAnimator.controller\n" +
                "• Assets/OllyAnimator.controller\n\n" +
                "Both controllers include:\n" +
                "- Parameter: IsWalking (Bool)\n" +
                "- States: Idle (Default) & Walk\n" +
                "- Transitions: Idle <-> Walk (hasExitTime = false, duration = 0.15s)\n" +
                "- Assigned to Poly & Olly in the active scene.",
                "Awesome!"
            );
        }

        private static AnimatorController CreateCharacterAnimatorController(string characterName, string savePath, string idleFbxPath, string walkFbxPath)
        {
            // 1. Load Animation Clips from FBX files
            AnimationClip idleClip = ExtractAnimationClipFromFBX(idleFbxPath);
            AnimationClip walkClip = ExtractAnimationClipFromFBX(walkFbxPath);

            if (idleClip == null)
            {
                Debug.LogWarning($"[SetupCharacterAnimators] Idle clip missing for {characterName} at: {idleFbxPath}");
            }

            if (walkClip == null)
            {
                Debug.LogWarning($"[SetupCharacterAnimators] Walk clip missing for {characterName} at: {walkFbxPath}");
            }

            // 2. Create Animator Controller
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(savePath);

            // 3. Add Parameters
            controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);

            // 4. Setup States inside the Base Layer StateMachine
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            // Idle State (Default)
            AnimatorState idleState = stateMachine.AddState("Idle");
            idleState.motion = idleClip;
            stateMachine.defaultState = idleState;

            // Walk State
            AnimatorState walkState = stateMachine.AddState("Walk");
            walkState.motion = walkClip;

            // 5. Setup Transitions
            // Idle -> Walk
            AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
            toWalk.hasExitTime = false;
            toWalk.duration = 0.15f;
            toWalk.AddCondition(AnimatorConditionMode.If, 0, "IsWalking");

            // Walk -> Idle
            AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.15f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWalking");

            EditorUtility.SetDirty(controller);
            Debug.Log($"<color=green>[SetupCharacterAnimators] Created {characterName} Controller at: {savePath}</color>");

            return controller;
        }

        private static AnimationClip ExtractAnimationClipFromFBX(string fbxPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);

            if (subAssets == null || subAssets.Length == 0)
            {
                Debug.LogError($"[SetupCharacterAnimators] FBX not found or cannot be loaded at: {fbxPath}");
                return null;
            }

            foreach (Object subAsset in subAssets)
            {
                // Ensure we get the actual animation clip and ignore Unity's preview asset
                if (subAsset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }

            Debug.LogWarning($"[SetupCharacterAnimators] No AnimationClip found inside FBX: {fbxPath}");
            return null;
        }

        private static void AssignControllerToSceneObject(string gameObjectName, AnimatorController controller)
        {
            if (controller == null) return;

            GameObject go = GameObject.Find(gameObjectName);

            if (go == null)
            {
                // Search among root GameObjects (case-insensitive partial match)
                foreach (GameObject rootGo in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (rootGo.name.IndexOf(gameObjectName, System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                        !rootGo.name.Contains("Camera") && !rootGo.name.Contains("UI"))
                    {
                        go = rootGo;
                        break;
                    }
                }
            }

            if (go != null)
            {
                Undo.RecordObject(go, $"Assign {gameObjectName} Animator Controller");

                Animator animator = go.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = go.GetComponentInChildren<Animator>();
                }

                if (animator == null)
                {
                    animator = Undo.AddComponent<Animator>(go);
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false; // RigidBody handles motion

                EditorUtility.SetDirty(animator);
                Debug.Log($"<color=green>[SetupCharacterAnimators] Assigned {controller.name} to '{go.name}' in scene.</color>");
            }
            else
            {
                Debug.LogWarning($"[SetupCharacterAnimators] GameObject '{gameObjectName}' was not found in the active scene to assign the Animator Controller.");
            }
        }
    }
}
