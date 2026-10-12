using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Linq;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Editor Tool to automatically configure the Double Jump animation (Front Flip),
    /// state, parameters, and transitions for Poly's Animator Controller.
    /// Accessible via Unity Editor menu: Tools -> Setup Double Jump Animator (Poly).
    /// </summary>
    public static class SetupDoubleJumpAnimatorTool
    {
        public const string PolyControllerPath = "Assets/Assets/Animator/PolyAnimator.controller";
        public const string FrontFlipFbxPath = "Assets/Assets/Characters/Poly/anim/Front Flip.fbx";

        public const string DoubleJumpTriggerParam = "DoubleJump";
        public const string JumpTriggerParam = "Jump";
        public const string IsGroundedBoolParam = "IsGrounded";
        public const string WalkBoolParam = "IsWalking";
        public const string SprintBoolParam = "IsSprinting";

        public const string DoubleJumpStateName = "DoubleJump_Action";
        public const string JumpStateName = "Jump";
        public const string IdleStateName = "Idle";
        public const string WalkStateName = "Walk";
        public const string SprintStateName = "Sprint";

        [MenuItem("Tools/Setup Double Jump Animator (Poly)")]
        public static void SetupDoubleJumpMenu()
        {
            SetupDoubleJump(true);
        }

        public static bool SetupDoubleJump(bool showDialog = false)
        {
            Debug.Log("<color=cyan>[SetupDoubleJumpAnimator] Starting Double Jump setup automation for Poly...</color>");

            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SetupDoubleJumpAnimator] Stopping Play Mode before modifying Animator Controllers...");
                EditorApplication.isPlaying = false;
            }

            // Step 1: Ensure FBX Root Rotation is baked into pose
            EnforceFbxRootRotationSettings(FrontFlipFbxPath);

            // Step 2: Load Poly's Animator Controller
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PolyControllerPath);
            if (controller == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:AnimatorController Poly");
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    if (controller != null) break;
                }
            }

            if (controller == null)
            {
                Debug.LogError($"[SetupDoubleJumpAnimator] Could not find Poly's Animator Controller at {PolyControllerPath}");
                return false;
            }

            // Step 3: Extract AnimationClip from Front Flip.fbx
            AnimationClip flipClip = ExtractAnimationClipFromFBX(FrontFlipFbxPath);
            if (flipClip == null)
            {
                Debug.LogError($"[SetupDoubleJumpAnimator] Could not load AnimationClip from {FrontFlipFbxPath}");
                return false;
            }

            Undo.RecordObject(controller, "Setup Double Jump for Poly");

            // Step 4: Ensure 'DoubleJump' (Trigger) parameter exists
            bool hasDoubleJumpParam = controller.parameters.Any(p => p.name == DoubleJumpTriggerParam && p.type == AnimatorControllerParameterType.Trigger);
            if (!hasDoubleJumpParam)
            {
                var existingWrong = controller.parameters.FirstOrDefault(p => p.name == DoubleJumpTriggerParam);
                if (existingWrong != null) controller.RemoveParameter(existingWrong);
                controller.AddParameter(DoubleJumpTriggerParam, AnimatorControllerParameterType.Trigger);
                Debug.Log($"[SetupDoubleJumpAnimator] Added '{DoubleJumpTriggerParam}' (Trigger) parameter to Poly controller.");
            }

            // Ensure IsGrounded parameter exists
            bool hasGroundedParam = controller.parameters.Any(p => p.name == IsGroundedBoolParam && p.type == AnimatorControllerParameterType.Bool);
            if (!hasGroundedParam)
            {
                controller.AddParameter(IsGroundedBoolParam, AnimatorControllerParameterType.Bool);
            }

            if (controller.layers == null || controller.layers.Length == 0)
            {
                Debug.LogError("[SetupDoubleJumpAnimator] Poly controller has no layers.");
                return false;
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // Step 5: Find or Create DoubleJump_Action State
            AnimatorState doubleJumpState = null;
            ChildAnimatorState existingChild = sm.states.FirstOrDefault(s => s.state != null && s.state.name == DoubleJumpStateName);

            if (existingChild.state != null)
            {
                doubleJumpState = existingChild.state;
                Debug.Log($"[SetupDoubleJumpAnimator] Found existing '{DoubleJumpStateName}' state. Updating motion.");
            }
            else
            {
                Vector3 statePos = new Vector3(330f, -240f, 0f);
                ChildAnimatorState jumpChild = sm.states.FirstOrDefault(s => s.state != null && s.state.name == JumpStateName);
                if (jumpChild.state != null)
                {
                    statePos = jumpChild.position + new Vector3(0f, -80f, 0f);
                }

                doubleJumpState = sm.AddState(DoubleJumpStateName, statePos);
                Debug.Log($"[SetupDoubleJumpAnimator] Created new '{DoubleJumpStateName}' state.");
            }

            doubleJumpState.motion = flipClip;

            // Step 6: Transition IN from Any State -> DoubleJump_Action
            EnsureAnyStateTransition(
                stateMachine: sm,
                toState: doubleJumpState,
                hasExitTime: false,
                duration: 0.05f,
                canTransitionToSelf: false,
                conditions: new (AnimatorConditionMode, float, string)[]
                {
                    (AnimatorConditionMode.If, 0f, DoubleJumpTriggerParam)
                }
            );

            // Also ensure direct transition from Jump -> DoubleJump_Action
            AnimatorState jumpState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name == JumpStateName);

            if (jumpState != null)
            {
                EnsureStateTransition(
                    from: jumpState,
                    to: doubleJumpState,
                    hasExitTime: false,
                    duration: 0.05f,
                    conditions: new (AnimatorConditionMode, float, string)[]
                    {
                        (AnimatorConditionMode.If, 0f, DoubleJumpTriggerParam)
                    }
                );
            }

            // Step 7: Locate destination states (Idle, Walk, Sprint, Jump)
            AnimatorState idleState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(IdleStateName, System.StringComparison.OrdinalIgnoreCase)) ?? sm.defaultState;

            AnimatorState walkState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(WalkStateName, System.StringComparison.OrdinalIgnoreCase));

            AnimatorState sprintState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(SprintStateName, System.StringComparison.OrdinalIgnoreCase));

            bool hasWalkParam = controller.parameters.Any(p => p.name == WalkBoolParam);
            bool hasSprintParam = controller.parameters.Any(p => p.name == SprintBoolParam);

            // Step 8: Transition OUT:
            // 8a. If character touches ground during or after flip -> transition immediately to Idle/Walk/Sprint (Has Exit Time: False)
            if (idleState != null)
            {
                if (hasWalkParam)
                {
                    EnsureStateTransition(
                        from: doubleJumpState,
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
                        from: doubleJumpState,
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

            if (walkState != null && hasWalkParam)
            {
                EnsureStateTransition(
                    from: doubleJumpState,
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

            if (sprintState != null && hasSprintParam)
            {
                EnsureStateTransition(
                    from: doubleJumpState,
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

            // 8b. If animation finishes in mid-air (Has Exit Time: True, exitTime: 0.95f) -> transition back to Jump (air/fall state)
            if (jumpState != null)
            {
                EnsureStateTransitionWithExitTime(
                    from: doubleJumpState,
                    to: jumpState,
                    exitTime: 0.95f,
                    duration: 0.15f
                );
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=green>[SetupDoubleJumpAnimator] Successfully configured Double Jump for Poly!</color>");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Double Jump Setup Complete! 🎉",
                    "Successfully configured Double Jump for Poly!\n\n" +
                    "• Parameter: DoubleJump (Trigger)\n" +
                    "• State: DoubleJump_Action (Front Flip.fbx)\n" +
                    "• Transitions In: Jump / Any State -> DoubleJump_Action (Condition: DoubleJump, Has Exit Time: False)\n" +
                    "• Transitions Out:\n" +
                    "   - DoubleJump_Action -> Idle/Walk/Sprint (Condition: IsGrounded == true, Has Exit Time: False)\n" +
                    "   - DoubleJump_Action -> Jump (Has Exit Time: True, exitTime: 0.95 - returns to air state if still airborne)",
                    "OK"
                );
            }

            return true;
        }

        public static void EnforceFbxRootRotationSettings(string fbxPath)
        {
            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null) return;

            var clips = mi.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = mi.defaultClipAnimations;
            }

            bool changed = false;
            foreach (var c in clips)
            {
                if (!c.lockRootRotation)
                {
                    c.lockRootRotation = true; // Bake Into Pose
                    changed = true;
                }
                if (!c.keepOriginalOrientation)
                {
                    c.keepOriginalOrientation = true; // Based Upon: Original
                    changed = true;
                }
                if (c.loopTime)
                {
                    c.loopTime = false;
                    changed = true;
                }
            }

            if (changed)
            {
                mi.clipAnimations = clips;
                EditorUtility.SetDirty(mi);
                mi.SaveAndReimport();
                Debug.Log($"[SetupDoubleJumpAnimator] Enforced Bake Into Pose & Original orientation on {fbxPath}");
            }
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
                .FirstOrDefault(t => t.destinationState == to && !t.hasExitTime);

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

        private static void EnsureStateTransitionWithExitTime(
            AnimatorState from,
            AnimatorState to,
            float exitTime,
            float duration)
        {
            if (from == null || to == null) return;

            AnimatorStateTransition transition = from.transitions
                .FirstOrDefault(t => t.destinationState == to && t.hasExitTime);

            if (transition == null)
            {
                transition = from.AddTransition(to);
            }

            transition.hasExitTime = true;
            transition.exitTime = exitTime;
            transition.duration = duration;

            while (transition.conditions.Length > 0)
            {
                transition.RemoveCondition(transition.conditions[0]);
            }
        }

        private static AnimationClip ExtractAnimationClipFromFBX(string fbxPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);

            if (subAssets == null || subAssets.Length == 0)
            {
                Debug.LogError($"[SetupDoubleJumpAnimator] FBX not found or failed to load at: {fbxPath}");
                return null;
            }

            foreach (Object subAsset in subAssets)
            {
                if (subAsset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }

            Debug.LogWarning($"[SetupDoubleJumpAnimator] No AnimationClip found inside: {fbxPath}");
            return null;
        }
    }
}
