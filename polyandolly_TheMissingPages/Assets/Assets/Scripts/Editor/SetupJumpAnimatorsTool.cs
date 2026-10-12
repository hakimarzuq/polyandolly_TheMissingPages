using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Linq;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Temporary Editor Tool to automatically wire up Jump animations, parameters,
    /// and transitions for Poly and Olly's Animator Controllers.
    /// Accessible via Unity Editor menu: Tools -> Setup Jump Animators.
    /// </summary>
    public static class SetupJumpAnimatorsTool
    {
        private const string PolyJumpFbxPath = "Assets/Assets/Characters/Poly/anim/Jumping.fbx";
        private const string OllyJumpFbxPath = "Assets/Assets/Characters/Olly/anim/Jump.fbx";

        private const string FallbackPolyControllerPath = "Assets/PolyAnimator.controller";
        private const string FallbackOllyControllerPath = "Assets/OllyAnimator.controller";

        private const string JumpTriggerParam = "Jump";
        private const string IsGroundedBoolParam = "IsGrounded";
        private const string WalkBoolParam = "IsWalking";
        private const string SprintBoolParam = "IsSprinting";

        private const string JumpStateName = "Jump";
        private const string WalkStateName = "Walk";
        private const string IdleStateName = "Idle";
        private const string SprintStateName = "Sprint";

        [MenuItem("Tools/Setup Jump Animators")]
        public static void SetupJumpAnimatorsMenu()
        {
            SetupJumpAnimators(true);
        }

        public static bool SetupJumpAnimators(bool showDialog = false)
        {
            Debug.Log("<color=cyan>[SetupJumpAnimators] Starting Jump setup automation for Poly and Olly...</color>");

            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SetupJumpAnimators] Stopping Play Mode before modifying Animator Controllers...");
                EditorApplication.isPlaying = false;
            }

            int successCount = 0;

            // 1. Configure Poly's Jump Animator
            if (SetupCharacterJump("Poly", PolyJumpFbxPath, FallbackPolyControllerPath))
            {
                successCount++;
            }

            // 2. Configure Olly's Jump Animator
            if (SetupCharacterJump("Olly", OllyJumpFbxPath, FallbackOllyControllerPath))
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
                        "Jump Setup Complete! 🎉",
                        "Successfully configured Jump states and transitions for both Poly and Olly!\n\n" +
                        "Configured per controller:\n" +
                        "• Parameters: Jump (Trigger), IsGrounded (Bool)\n" +
                        "• State: Jump (Assigned FBX animation clip)\n" +
                        "• Transitions:\n" +
                        "   - Any State -> Jump (Condition: Jump trigger, canTransitionToSelf: true for Poly's Double Jump)\n" +
                        "   - Jump -> Idle (Condition: IsGrounded == true)\n" +
                        "   - Jump -> Walk (Condition: IsGrounded == true && IsWalking == true)\n" +
                        "   - Jump -> Sprint (Condition: IsGrounded == true && IsSprinting == true)",
                        "OK"
                    );
                }
                else
                {
                    EditorUtility.DisplayDialog(
                        "Jump Setup Finished with Warnings",
                        $"Configured {successCount} of 2 character animators. Check the Unity Console for detailed logs.",
                        "OK"
                    );
                }
            }

            return successCount == 2;
        }

        private static bool SetupCharacterJump(string characterName, string fbxPath, string fallbackControllerPath)
        {
            // Step 1: Find Animator Controller
            AnimatorController controller = FindAnimatorController(characterName, fallbackControllerPath);
            if (controller == null)
            {
                Debug.LogError($"[SetupJumpAnimators] Could not find Animator Controller for {characterName}.");
                return false;
            }

            string controllerPath = AssetDatabase.GetAssetPath(controller);
            Debug.Log($"<color=yellow>[SetupJumpAnimators] Configuring {characterName} Controller at: {controllerPath}</color>");

            // Step 2: Extract Jump AnimationClip from FBX
            AnimationClip jumpClip = ExtractAnimationClipFromFBX(fbxPath);
            if (jumpClip == null)
            {
                Debug.LogError($"[SetupJumpAnimators] Could not load Jump AnimationClip from: {fbxPath}");
                return false;
            }

            Undo.RecordObject(controller, $"Setup Jump for {characterName}");

            // Step 3: Ensure 'Jump' (Trigger) parameter exists
            bool hasJumpParam = controller.parameters.Any(p => p.name == JumpTriggerParam && p.type == AnimatorControllerParameterType.Trigger);
            if (!hasJumpParam)
            {
                // Remove if wrongly typed parameter with same name exists
                var existingWrongType = controller.parameters.FirstOrDefault(p => p.name == JumpTriggerParam);
                if (existingWrongType != null)
                {
                    controller.RemoveParameter(existingWrongType);
                }
                controller.AddParameter(JumpTriggerParam, AnimatorControllerParameterType.Trigger);
                Debug.Log($"[SetupJumpAnimators] Added '{JumpTriggerParam}' (Trigger) parameter to {characterName} controller.");
            }

            // Step 4: Ensure 'IsGrounded' (Bool) parameter exists
            bool hasGroundedParam = controller.parameters.Any(p => p.name == IsGroundedBoolParam && p.type == AnimatorControllerParameterType.Bool);
            if (!hasGroundedParam)
            {
                var existingWrongType = controller.parameters.FirstOrDefault(p => p.name == IsGroundedBoolParam);
                if (existingWrongType != null)
                {
                    controller.RemoveParameter(existingWrongType);
                }
                controller.AddParameter(IsGroundedBoolParam, AnimatorControllerParameterType.Bool);
                Debug.Log($"[SetupJumpAnimators] Added '{IsGroundedBoolParam}' (Bool) parameter to {characterName} controller.");
            }

            // Step 5: Get Base Layer StateMachine
            if (controller.layers == null || controller.layers.Length == 0)
            {
                Debug.LogError($"[SetupJumpAnimators] {characterName} controller has no layers.");
                return false;
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // Step 6: Find or Create the 'Jump' State
            AnimatorState jumpState = null;
            ChildAnimatorState existingJumpChild = sm.states.FirstOrDefault(s => s.state != null && s.state.name == JumpStateName);

            if (existingJumpChild.state != null)
            {
                jumpState = existingJumpChild.state;
                Debug.Log($"[SetupJumpAnimators] Found existing '{JumpStateName}' state for {characterName}. Updating motion.");
            }
            else
            {
                // Position the new state above Walk/Idle
                Vector3 jumpPos = new Vector3(250f, 50f, 0f);
                ChildAnimatorState idleChild = sm.states.FirstOrDefault(s => s.state != null && s.state.name.Equals(IdleStateName, System.StringComparison.OrdinalIgnoreCase));
                if (idleChild.state != null)
                {
                    jumpPos = idleChild.position + new Vector3(0f, -100f, 0f);
                }

                jumpState = sm.AddState(JumpStateName, jumpPos);
                Debug.Log($"[SetupJumpAnimators] Created new '{JumpStateName}' state for {characterName}.");
            }

            jumpState.motion = jumpClip;

            // Step 7: Transition from Any State -> Jump
            // Must have canTransitionToSelf = true so Poly's double-jump re-triggers the jump animation cleanly!
            EnsureAnyStateTransition(
                stateMachine: sm,
                toState: jumpState,
                hasExitTime: false,
                duration: 0.05f,
                canTransitionToSelf: true,
                conditions: new (AnimatorConditionMode, float, string)[]
                {
                    (AnimatorConditionMode.If, 0f, JumpTriggerParam)
                }
            );

            // Step 8: Locate Walk, Idle, and Sprint states for landing transitions
            AnimatorState idleState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(IdleStateName, System.StringComparison.OrdinalIgnoreCase));

            if (idleState == null)
            {
                idleState = sm.defaultState;
            }

            AnimatorState walkState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(WalkStateName, System.StringComparison.OrdinalIgnoreCase));

            AnimatorState sprintState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(SprintStateName, System.StringComparison.OrdinalIgnoreCase));

            bool hasWalkParam = controller.parameters.Any(p => p.name == WalkBoolParam);
            bool hasSprintParam = controller.parameters.Any(p => p.name == SprintBoolParam);

            // Step 9: Configure Landing Transitions (Jump -> Idle / Walk / Sprint)
            // 9a. Jump -> Idle (IsGrounded == true [&& IsWalking == false])
            if (idleState != null)
            {
                if (hasWalkParam)
                {
                    EnsureStateTransition(
                        from: jumpState,
                        to: idleState,
                        hasExitTime: false,
                        duration: 0.1f,
                        conditions: new (AnimatorConditionMode, float, string)[]
                        {
                            (AnimatorConditionMode.If, 0f, IsGroundedBoolParam),
                            (AnimatorConditionMode.IfNot, 0f, WalkBoolParam)
                        }
                    );
                }
                else
                {
                    EnsureStateTransition(
                        from: jumpState,
                        to: idleState,
                        hasExitTime: false,
                        duration: 0.1f,
                        conditions: new (AnimatorConditionMode, float, string)[]
                        {
                            (AnimatorConditionMode.If, 0f, IsGroundedBoolParam)
                        }
                    );
                }
            }

            // 9b. Jump -> Walk (IsGrounded == true && IsWalking == true)
            if (walkState != null && hasWalkParam)
            {
                EnsureStateTransition(
                    from: jumpState,
                    to: walkState,
                    hasExitTime: false,
                    duration: 0.1f,
                    conditions: new (AnimatorConditionMode, float, string)[]
                    {
                        (AnimatorConditionMode.If, 0f, IsGroundedBoolParam),
                        (AnimatorConditionMode.If, 0f, WalkBoolParam)
                    }
                );
            }

            // 9c. Jump -> Sprint (IsGrounded == true && IsSprinting == true)
            if (sprintState != null && hasSprintParam)
            {
                EnsureStateTransition(
                    from: jumpState,
                    to: sprintState,
                    hasExitTime: false,
                    duration: 0.1f,
                    conditions: new (AnimatorConditionMode, float, string)[]
                    {
                        (AnimatorConditionMode.If, 0f, IsGroundedBoolParam),
                        (AnimatorConditionMode.If, 0f, SprintBoolParam)
                    }
                );
            }

            EditorUtility.SetDirty(controller);
            Debug.Log($"<color=green>[SetupJumpAnimators] Successfully configured Jump for {characterName}!</color>");
            return true;
        }

        private static void EnsureAnyStateTransition(
            AnimatorStateMachine stateMachine,
            AnimatorState toState,
            bool hasExitTime,
            float duration,
            bool canTransitionToSelf,
            (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
        {
            if (stateMachine == null || toState == null) return;

            AnimatorStateTransition transition = stateMachine.anyStateTransitions
                .FirstOrDefault(t => t.destinationState == toState);

            if (transition == null)
            {
                transition = stateMachine.AddAnyStateTransition(toState);
            }

            transition.hasExitTime = hasExitTime;
            transition.duration = duration;
            transition.canTransitionToSelf = canTransitionToSelf;

            while (transition.conditions.Length > 0)
            {
                transition.RemoveCondition(transition.conditions[0]);
            }

            foreach (var c in conditions)
            {
                transition.AddCondition(c.mode, c.threshold, c.parameter);
            }
        }

        private static void EnsureStateTransition(
            AnimatorState from,
            AnimatorState to,
            bool hasExitTime,
            float duration,
            (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
        {
            if (from == null || to == null) return;

            AnimatorStateTransition transition = from.transitions
                .FirstOrDefault(t => t.destinationState == to);

            if (transition == null)
            {
                transition = from.AddTransition(to);
            }

            transition.hasExitTime = hasExitTime;
            transition.duration = duration;

            while (transition.conditions.Length > 0)
            {
                transition.RemoveCondition(transition.conditions[0]);
            }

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
                Debug.LogError($"[SetupJumpAnimators] FBX not found or failed to load at: {fbxPath}");
                return null;
            }

            foreach (Object subAsset in subAssets)
            {
                if (subAsset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }

            Debug.LogWarning($"[SetupJumpAnimators] No AnimationClip found inside: {fbxPath}");
            return null;
        }
    }
}
