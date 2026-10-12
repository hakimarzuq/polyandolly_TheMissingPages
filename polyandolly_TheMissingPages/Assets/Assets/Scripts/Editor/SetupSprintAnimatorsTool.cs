using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Linq;

namespace PolyAndOlly.EditorTools
{
    public static class SetupSprintAnimatorsTool
    {
        private const string PolySprintFbxPath = "Assets/Assets/Characters/Poly/anim/Standard Run poly.fbx";
        private const string OllySprintFbxPath = "Assets/Assets/Characters/Olly/anim/Standard Run.fbx";

        private const string FallbackPolyControllerPath = "Assets/PolyAnimator.controller";
        private const string FallbackOllyControllerPath = "Assets/OllyAnimator.controller";

        private const string SprintParamName = "IsSprinting";
        private const string WalkParamName = "IsWalking";
        private const string SprintStateName = "Sprint";
        private const string WalkStateName = "Walk";
        private const string IdleStateName = "Idle";

        [MenuItem("Tools/Setup Sprint Animators")]
        public static void SetupSprintAnimatorsMenu()
        {
            SetupSprintAnimators(true);
        }

        public static bool SetupSprintAnimators(bool showDialog = false)
        {
            Debug.Log("<color=cyan>[SetupSprintAnimators] Starting Sprint setup automation for Poly and Olly...</color>");

            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SetupSprintAnimators] Stopping Play Mode before modifying Animator Controllers...");
                EditorApplication.isPlaying = false;
            }

            int successCount = 0;

            // 1. Process Poly
            if (SetupCharacterSprint("Poly", PolySprintFbxPath, FallbackPolyControllerPath))
            {
                successCount++;
            }

            // 2. Process Olly
            if (SetupCharacterSprint("Olly", OllySprintFbxPath, FallbackOllyControllerPath))
            {
                successCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (showDialog)
            {
                if (successCount == 2)
                {
                    EditorUtility.DisplayDialog(
                        "Sprint Setup Complete! 🎉",
                        "Successfully configured Sprint state and transitions for both Poly and Olly!\n\n" +
                        "Configured per controller:\n" +
                        "• Parameter: IsSprinting (Bool)\n" +
                        "• State: Sprint (Assigned respective Standard Run FBX clip)\n" +
                        "• Transitions:\n" +
                        "   - Walk -> Sprint (IsSprinting == true)\n" +
                        "   - Sprint -> Walk (IsSprinting == false)\n" +
                        "   - Idle -> Sprint (IsSprinting == true)\n" +
                        "   - Sprint -> Idle (IsSprinting == false && IsWalking == false)",
                        "OK"
                    );
                }
                else
                {
                    EditorUtility.DisplayDialog(
                        "Sprint Setup Finished with Warnings",
                        $"Configured {successCount} of 2 character animators. Check the Unity Console for detailed logs.",
                        "OK"
                    );
                }
            }

            return successCount == 2;
        }

        private static bool SetupCharacterSprint(string characterName, string fbxPath, string fallbackControllerPath)
        {
            // Step 1: Find Animator Controller
            AnimatorController controller = FindAnimatorController(characterName, fallbackControllerPath);
            if (controller == null)
            {
                Debug.LogError($"[SetupSprintAnimators] Could not find Animator Controller for {characterName}.");
                return false;
            }

            string controllerPath = AssetDatabase.GetAssetPath(controller);
            Debug.Log($"<color=yellow>[SetupSprintAnimators] Configuring {characterName} Controller at: {controllerPath}</color>");

            // Step 2: Extract Sprint AnimationClip from FBX
            AnimationClip sprintClip = ExtractAnimationClipFromFBX(fbxPath);
            if (sprintClip == null)
            {
                Debug.LogError($"[SetupSprintAnimators] Could not load Sprint AnimationClip from: {fbxPath}");
                return false;
            }

            Undo.RecordObject(controller, $"Setup Sprint for {characterName}");

            // Step 3: Ensure 'IsSprinting' boolean parameter exists
            bool hasSprintParam = controller.parameters.Any(p => p.name == SprintParamName);
            if (!hasSprintParam)
            {
                controller.AddParameter(SprintParamName, AnimatorControllerParameterType.Bool);
                Debug.Log($"[SetupSprintAnimators] Added '{SprintParamName}' (Bool) parameter to {characterName} controller.");
            }

            // Step 4: Get Base Layer StateMachine
            if (controller.layers == null || controller.layers.Length == 0)
            {
                Debug.LogError($"[SetupSprintAnimators] {characterName} controller has no layers.");
                return false;
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // Step 5: Find or Create the 'Sprint' State
            AnimatorState sprintState = null;
            ChildAnimatorState existingSprintChild = sm.states.FirstOrDefault(s => s.state != null && s.state.name == SprintStateName);

            if (existingSprintChild.state != null)
            {
                sprintState = existingSprintChild.state;
                Debug.Log($"[SetupSprintAnimators] Found existing '{SprintStateName}' state for {characterName}. Updating motion.");
            }
            else
            {
                // Position the new state near Walk state
                Vector3 sprintPos = new Vector3(250f, 150f, 0f);
                ChildAnimatorState walkChild = sm.states.FirstOrDefault(s => s.state != null && s.state.name.Equals(WalkStateName, System.StringComparison.OrdinalIgnoreCase));
                if (walkChild.state != null)
                {
                    sprintPos = walkChild.position + new Vector3(250f, 0f, 0f);
                }

                sprintState = sm.AddState(SprintStateName, sprintPos);
                Debug.Log($"[SetupSprintAnimators] Created new '{SprintStateName}' state for {characterName}.");
            }

            sprintState.motion = sprintClip;

            // Step 6: Locate existing 'Walk' and 'Idle' states
            AnimatorState walkState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(WalkStateName, System.StringComparison.OrdinalIgnoreCase));

            AnimatorState idleState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(IdleStateName, System.StringComparison.OrdinalIgnoreCase));

            if (idleState == null)
            {
                idleState = sm.defaultState;
            }

            // Step 7: Configure Transitions
            // 7a. Walk -> Sprint (IsSprinting == true)
            if (walkState != null)
            {
                EnsureTransition(
                    from: walkState,
                    to: sprintState,
                    hasExitTime: false,
                    duration: 0.1f,
                    conditions: new (AnimatorConditionMode, float, string)[]
                    {
                        (AnimatorConditionMode.If, 0f, SprintParamName)
                    }
                );

                // 7b. Sprint -> Walk (IsSprinting == false)
                EnsureTransition(
                    from: sprintState,
                    to: walkState,
                    hasExitTime: false,
                    duration: 0.15f,
                    conditions: new (AnimatorConditionMode, float, string)[]
                    {
                        (AnimatorConditionMode.IfNot, 0f, SprintParamName)
                    }
                );
            }
            else
            {
                Debug.LogWarning($"[SetupSprintAnimators] '{WalkStateName}' state not found in {characterName} controller.");
            }

            // 7c. Idle -> Sprint (IsSprinting == true)
            if (idleState != null)
            {
                EnsureTransition(
                    from: idleState,
                    to: sprintState,
                    hasExitTime: false,
                    duration: 0.1f,
                    conditions: new (AnimatorConditionMode, float, string)[]
                    {
                        (AnimatorConditionMode.If, 0f, SprintParamName)
                    }
                );

                // 7d. Sprint -> Idle (IsSprinting == false && IsWalking == false)
                bool hasWalkParam = controller.parameters.Any(p => p.name == WalkParamName);
                if (hasWalkParam)
                {
                    EnsureTransition(
                        from: sprintState,
                        to: idleState,
                        hasExitTime: false,
                        duration: 0.15f,
                        conditions: new (AnimatorConditionMode, float, string)[]
                        {
                            (AnimatorConditionMode.IfNot, 0f, SprintParamName),
                            (AnimatorConditionMode.IfNot, 0f, WalkParamName)
                        }
                    );
                }
                else
                {
                    EnsureTransition(
                        from: sprintState,
                        to: idleState,
                        hasExitTime: false,
                        duration: 0.15f,
                        conditions: new (AnimatorConditionMode, float, string)[]
                        {
                            (AnimatorConditionMode.IfNot, 0f, SprintParamName)
                        }
                    );
                }
            }

            EditorUtility.SetDirty(controller);
            Debug.Log($"<color=green>[SetupSprintAnimators] Successfully configured Sprint for {characterName}!</color>");
            return true;
        }

        private static void EnsureTransition(
            AnimatorState from,
            AnimatorState to,
            bool hasExitTime,
            float duration,
            (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
        {
            if (from == null || to == null) return;

            // Check if matching transition already exists
            foreach (AnimatorStateTransition existing in from.transitions)
            {
                if (existing.destinationState == to)
                {
                    // Update transition settings
                    existing.hasExitTime = hasExitTime;
                    existing.duration = duration;

                    // Clear and re-apply conditions to guarantee correctness
                    while (existing.conditions.Length > 0)
                    {
                        existing.RemoveCondition(existing.conditions[0]);
                    }

                    foreach (var c in conditions)
                    {
                        existing.AddCondition(c.mode, c.threshold, c.parameter);
                    }

                    return;
                }
            }

            // Create new transition if none found
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = hasExitTime;
            transition.duration = duration;

            foreach (var c in conditions)
            {
                transition.AddCondition(c.mode, c.threshold, c.parameter);
            }
        }

        private static AnimatorController FindAnimatorController(string characterName, string fallbackPath)
        {
            // 1. Try finding from GameObject in the active scene
            GameObject go = GameObject.Find(characterName);
            if (go != null)
            {
                Animator anim = go.GetComponent<Animator>() ?? go.GetComponentInChildren<Animator>();
                if (anim != null && anim.runtimeAnimatorController is AnimatorController sceneController)
                {
                    return sceneController;
                }
            }

            // 2. Try the fallback direct path
            if (File.Exists(fallbackPath))
            {
                AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(fallbackPath);
                if (controller != null) return controller;
            }

            // 3. Search project assets by name
            string[] guids = AssetDatabase.FindAssets($"t:AnimatorController {characterName}");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                if (controller != null) return controller;
            }

            return null;
        }

        private static AnimationClip ExtractAnimationClipFromFBX(string fbxPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);

            if (subAssets == null || subAssets.Length == 0)
            {
                Debug.LogError($"[SetupSprintAnimators] FBX not found or failed to load at: {fbxPath}");
                return null;
            }

            foreach (Object subAsset in subAssets)
            {
                if (subAsset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }

            Debug.LogWarning($"[SetupSprintAnimators] No AnimationClip found inside: {fbxPath}");
            return null;
        }
    }
}
