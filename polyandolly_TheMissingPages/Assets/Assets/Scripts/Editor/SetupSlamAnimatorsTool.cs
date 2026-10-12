using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Linq;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Editor Tool to automatically wire up Slam animations, parameters,
    /// and transitions for Poly and Olly's Animator Controllers.
    /// Accessible via Unity Editor menu: Tools -> Setup Slam Animators.
    /// </summary>
    public static class SetupSlamAnimatorsTool
    {
        public const string PolySlamFbxPath = "Assets/Assets/Characters/Poly/anim/slam poly.fbx";
        public const string OllySlamFbxPath = "Assets/Assets/Characters/Olly/anim/slam olly.fbx";

        public const string PolyControllerPath = "Assets/Assets/Animator/PolyAnimator.controller";
        public const string OllyControllerPath = "Assets/Assets/Animator/OllyAnimator.controller";

        public const string SlamTriggerParam = "Slam";
        public const string EndSlamTriggerParam = "EndSlam";
        public const string IsGroundedBoolParam = "IsGrounded";
        public const string SlamStateName = "Slam_Action";
        public const string IdleStateName = "Idle";

        [MenuItem("Tools/Setup Slam Animators")]
        public static void SetupSlamAnimatorsMenu()
        {
            SetupSlamAnimators(true);
        }

        public static bool SetupSlamAnimators(bool showDialog = false)
        {
            Debug.Log("<color=cyan>[SetupSlamAnimators] Starting Slam setup automation for Poly and Olly...</color>");

            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SetupSlamAnimators] Stopping Play Mode before modifying Animator Controllers...");
                EditorApplication.isPlaying = false;
            }

            int successCount = 0;

            // 1. Configure Poly's Slam Animator
            if (SetupCharacterSlam("Poly", PolySlamFbxPath, PolyControllerPath))
            {
                successCount++;
            }

            // 2. Configure Olly's Slam Animator
            if (SetupCharacterSlam("Olly", OllySlamFbxPath, OllyControllerPath))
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
                        "Slam Setup Complete! 🎉",
                        "Successfully configured Slam states, parameters, and transitions for both Poly and Olly!\n\n" +
                        "Configured per controller:\n" +
                        "• Parameters: Slam (Trigger), EndSlam (Trigger), IsGrounded (Bool)\n" +
                        "• State: Slam_Action (Assigned FBX animation clip, Loop Time: False)\n" +
                        "• Transitions:\n" +
                        "   - Any State -> Slam_Action (Condition: Slam trigger, Has Exit Time: False)\n" +
                        "   - Slam_Action -> Idle (Condition: EndSlam trigger, Has Exit Time: False - holds pose until EndSlam fires)",
                        "OK"
                    );
                }
                else
                {
                    EditorUtility.DisplayDialog(
                        "Slam Setup Finished with Warnings",
                        $"Configured {successCount} of 2 character animators. Check the Unity Console for detailed logs.",
                        "OK"
                    );
                }
            }

            return successCount == 2;
        }

        public static bool SetupCharacterSlam(string characterName, string fbxPath, string controllerPath)
        {
            // Step 1: Find Animator Controller
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                string[] guids = AssetDatabase.FindAssets($"t:AnimatorController {characterName}");
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    if (controller != null) break;
                }
            }

            if (controller == null)
            {
                Debug.LogError($"[SetupSlamAnimators] Could not find Animator Controller for {characterName} at: {controllerPath}");
                return false;
            }

            string actualPath = AssetDatabase.GetAssetPath(controller);
            Debug.Log($"<color=yellow>[SetupSlamAnimators] Configuring {characterName} Controller at: {actualPath}</color>");

            // Step 2: Extract Slam AnimationClip from FBX
            AnimationClip slamClip = ExtractAnimationClipFromFBX(fbxPath);
            if (slamClip == null)
            {
                Debug.LogError($"[SetupSlamAnimators] Could not load Slam AnimationClip from: {fbxPath}");
                return false;
            }

            Undo.RecordObject(controller, $"Setup Slam for {characterName}");

            // Step 3: Ensure 'Slam' (Trigger) parameter exists
            bool hasSlamParam = controller.parameters.Any(p => p.name == SlamTriggerParam && p.type == AnimatorControllerParameterType.Trigger);
            if (!hasSlamParam)
            {
                var existingWrongType = controller.parameters.FirstOrDefault(p => p.name == SlamTriggerParam);
                if (existingWrongType != null)
                {
                    controller.RemoveParameter(existingWrongType);
                }
                controller.AddParameter(SlamTriggerParam, AnimatorControllerParameterType.Trigger);
                Debug.Log($"[SetupSlamAnimators] Added '{SlamTriggerParam}' (Trigger) parameter to {characterName} controller.");
            }

            // Step 3b: Ensure 'EndSlam' (Trigger) parameter exists
            bool hasEndSlamParam = controller.parameters.Any(p => p.name == EndSlamTriggerParam && p.type == AnimatorControllerParameterType.Trigger);
            if (!hasEndSlamParam)
            {
                var existingWrongType = controller.parameters.FirstOrDefault(p => p.name == EndSlamTriggerParam);
                if (existingWrongType != null)
                {
                    controller.RemoveParameter(existingWrongType);
                }
                controller.AddParameter(EndSlamTriggerParam, AnimatorControllerParameterType.Trigger);
                Debug.Log($"[SetupSlamAnimators] Added '{EndSlamTriggerParam}' (Trigger) parameter to {characterName} controller.");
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
                Debug.Log($"[SetupSlamAnimators] Added '{IsGroundedBoolParam}' (Bool) parameter to {characterName} controller.");
            }

            // Step 5: Get Base Layer StateMachine
            if (controller.layers == null || controller.layers.Length == 0)
            {
                Debug.LogError($"[SetupSlamAnimators] {characterName} controller has no layers.");
                return false;
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // Step 6: Find or Create 'Slam_Action' State
            AnimatorState slamState = null;
            ChildAnimatorState existingSlamChild = sm.states.FirstOrDefault(s => s.state != null && s.state.name == SlamStateName);

            if (existingSlamChild.state != null)
            {
                slamState = existingSlamChild.state;
                Debug.Log($"[SetupSlamAnimators] Found existing '{SlamStateName}' state for {characterName}. Updating motion.");
            }
            else
            {
                // Position near Idle and Jump
                Vector3 slamPos = new Vector3(330f, -60f, 0f);
                ChildAnimatorState idleChild = sm.states.FirstOrDefault(s => s.state != null && s.state.name.Equals(IdleStateName, System.StringComparison.OrdinalIgnoreCase));
                if (idleChild.state != null)
                {
                    slamPos = idleChild.position + new Vector3(-300f, 100f, 0f);
                }

                slamState = sm.AddState(SlamStateName, slamPos);
                Debug.Log($"[SetupSlamAnimators] Created new '{SlamStateName}' state for {characterName}.");
            }

            slamState.motion = slamClip;

            // Step 7: Transition IN: From Any State -> Slam_Action
            // Condition: Slam trigger, hasExitTime = false
            EnsureAnyStateTransition(
                stateMachine: sm,
                toState: slamState,
                hasExitTime: false,
                duration: 0.05f,
                canTransitionToSelf: false,
                conditions: new (AnimatorConditionMode, float, string)[]
                {
                    (AnimatorConditionMode.If, 0f, SlamTriggerParam)
                }
            );

            // Step 8: Locate Idle State for landing transition
            AnimatorState idleState = sm.states
                .Select(s => s.state)
                .FirstOrDefault(s => s != null && s.name.Equals(IdleStateName, System.StringComparison.OrdinalIgnoreCase));

            if (idleState == null)
            {
                idleState = sm.defaultState;
            }

            // Step 9: Transition OUT: From Slam_Action -> Idle
            // Condition: EndSlam trigger, hasExitTime = false
            // This ensures the character holds the final pose on the ground until slamRecoveryTime expires!
            if (idleState != null)
            {
                EnsureStateTransition(
                    from: slamState,
                    to: idleState,
                    hasExitTime: false,
                    duration: 0.1f,
                    conditions: new (AnimatorConditionMode, float, string)[]
                    {
                        (AnimatorConditionMode.If, 0f, EndSlamTriggerParam)
                    }
                );
            }

            EditorUtility.SetDirty(controller);
            Debug.Log($"<color=green>[SetupSlamAnimators] Successfully configured Slam for {characterName}!</color>");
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

        private static AnimationClip ExtractAnimationClipFromFBX(string fbxPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);

            if (subAssets == null || subAssets.Length == 0)
            {
                Debug.LogError($"[SetupSlamAnimators] FBX not found or failed to load at: {fbxPath}");
                return null;
            }

            foreach (Object subAsset in subAssets)
            {
                if (subAsset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }

            Debug.LogWarning($"[SetupSlamAnimators] No AnimationClip found inside: {fbxPath}");
            return null;
        }
    }
}
