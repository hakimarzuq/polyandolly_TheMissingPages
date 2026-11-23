using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Mengganti model visual & rig karakter Poly pada kedua prefab Poly_Player
    /// ke Assets/Assets/Characters/Poly_Final/Poly.fbx menggunakan Humanoid retargeting
    /// serta menghubungkan seluruh klip animasi di Assets/Assets/Characters/Poly_Final/ANIM.
    /// </summary>
    public static class SetupPolyFinalCharacterTool
    {
        public const string RigModelPath = "Assets/Assets/Characters/Poly_Final/Poly.fbx";
        public const string SecondaryRefModelPath = "Assets/Assets/Characters/Poly_New/Poly.fbx";
        public const string AnimDir = "Assets/Assets/Characters/Poly_Final/ANIM";
        public const string ControllerPath = "Assets/Assets/Animator/PolyAnimator.controller";

        public static readonly string[] PrefabPaths =
        {
            "Assets/Assets/Prefabs/Characters/Poly_Player.prefab",
            "Assets/Resources/Prefabs/Poly_Player.prefab"
        };

        [MenuItem("Tools/Poly & Olly/Swap Poly Character To Poly_Final", priority = 23)]
        public static void ApplyPolyFinalSwapMenu()
        {
            ApplyPolyFinalSwap(true);
        }

        public static void ApplyPolyFinalSwap(bool showDialog = false)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            // 1. Impor Poly.fbx (dan model referensi sekunder jika ada) sebagai Humanoid Avatar
            ConfigureFbxAsHumanoid(RigModelPath);
            Avatar rigAvatar = LoadAvatar(RigModelPath);
            if (rigAvatar == null || !rigAvatar.isValid || !rigAvatar.isHuman)
            {
                Debug.LogError($"[SetupPolyFinal] Avatar pada '{RigModelPath}' tidak valid sebagai Humanoid!");
                return;
            }

            SkeletonBone[] primaryRefSkeleton = GetHumanSkeleton(RigModelPath);
            SkeletonBone[] secondaryRefSkeleton = GetHumanSkeleton(SecondaryRefModelPath) ?? primaryRefSkeleton;

            // 2. Pastikan seluruh FBX animasi di Poly_Final/ANIM memakai Humanoid Avatar, T-Pose ter-sinkron, & Bake-Into-Pose terkalibrasi
            var animConfig = new Dictionary<string, (bool loop, float rotOffset, bool lockHeightY, float heightOffset, bool lockPosXZ, bool lockRot, float firstFrame, float lastFrame)>
            {
                { $"{AnimDir}/idle.fbx", (true, 0f, true, 0f, true, true, -1f, -1f) },
                { $"{AnimDir}/walk.fbx", (true, 4.6f, true, 0f, true, true, -1f, -1f) },
                { $"{AnimDir}/Running.fbx", (true, -2.5f, true, 0f, true, true, -1f, -1f) },
                { $"{AnimDir}/First Jump.fbx", (false, 0f, false, 0f, false, false, 18f, 50f) },
                { $"{AnimDir}/Second Jump.fbx", (false, 0f, false, 0f, false, true, 4f, 35f) },
                { $"{AnimDir}/Slam.fbx", (false, 0f, false, 0f, false, true, -1f, -1f) },
                { $"{AnimDir}/Size Shifting.fbx", (false, 0f, true, 0f, false, true, 0f, 43f) }
            };

            foreach (var kv in animConfig)
            {
                SkeletonBone[] targetRefSkel = SelectMatchingReferenceSkeleton(kv.Key, primaryRefSkeleton, secondaryRefSkeleton);
                ConfigureFbxAsHumanoid(
                    kv.Key,
                    kv.Value.loop,
                    kv.Value.rotOffset,
                    kv.Value.lockHeightY,
                    kv.Value.heightOffset,
                    kv.Value.lockPosXZ,
                    targetRefSkel,
                    kv.Value.lockRot,
                    kv.Value.firstFrame,
                    kv.Value.lastFrame);
            }

            // 3. Perbarui PolyAnimator.controller ke klip dari Poly_Final/ANIM + transisi smooth
            AnimatorController controller = UpdatePolyAnimatorController();

            // 4. Perbarui kedua prefab Poly_Player (Characters & Resources)
            for (int i = 0; i < PrefabPaths.Length; i++)
            {
                UpdatePolyPlayerPrefab(PrefabPaths[i], rigAvatar, controller);
            }

            // 5. Sinkronkan juga objek Poly di scene yang sedang terbuka (Connected maupun Unpacked)
            SyncOpenScenePolyInstances(rigAvatar, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=green>[SetupPolyFinal]</color> Penggantian karakter Poly ke Poly_Final selesai & terverifikasi.");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Poly_Final Setup Complete",
                    "Karakter Poly telah diganti ke Poly.fbx (Humanoid) dan terhubung ke seluruh animasi di Poly_Final/ANIM (termasuk Walk Double Jump & sequential Size Shifting).",
                    "OK");
            }
        }

        public static void ConfigureFbxAsHumanoid(
            string fbxPath,
            bool? shouldLoop = null,
            float rotOffset = 0f,
            bool lockHeightY = true,
            float heightOffset = 0f,
            bool lockPosXZ = true,
            SkeletonBone[] refSkeleton = null,
            bool lockRot = true,
            float customFirstFrame = -1f,
            float customLastFrame = -1f)
        {
            var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null)
            {
                Debug.LogWarning($"[SetupPolyFinal] ModelImporter tidak ditemukan di '{fbxPath}'");
                return;
            }

            bool needsReimport = false;
            if (mi.animationType != ModelImporterAnimationType.Human)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                needsReimport = true;
            }
            if (mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                needsReimport = true;
            }

            // Sinkronkan T-Pose SkeletonBone dari model ber-skin referensi agar animasi "Without Skin"
            // tidak memakai pose Frame 0 sebagai T-Pose (yang menyebabkan kaki kiri memelintir/kaku).
            if (refSkeleton != null && refSkeleton.Length > 0)
            {
                if (needsReimport && (mi.humanDescription.skeleton == null || mi.humanDescription.skeleton.Length == 0))
                {
                    mi.SaveAndReimport();
                    needsReimport = false;
                }

                if (SyncAnimationSkeletonToReference(mi, refSkeleton))
                {
                    needsReimport = true;
                }
            }

            if (shouldLoop.HasValue)
            {
                var defaultClips = mi.defaultClipAnimations;
                var clips = mi.clipAnimations.Length > 0 ? mi.clipAnimations : defaultClips;
                if (clips != null && clips.Length > 0)
                {
                    bool loop = shouldLoop.Value;
                    bool changedClip = false;
                    for (int i = 0; i < clips.Length; i++)
                    {
                        var c = clips[i];
                        float targetFirst = customFirstFrame >= 0f
                            ? customFirstFrame
                            : (defaultClips != null && i < defaultClips.Length ? defaultClips[i].firstFrame : c.firstFrame);
                        float targetLast = customLastFrame > 0f
                            ? customLastFrame
                            : (defaultClips != null && i < defaultClips.Length ? defaultClips[i].lastFrame : c.lastFrame);

                        if (c.loopTime != loop ||
                            c.loopPose != loop ||
                            c.lockRootRotation != lockRot ||
                            c.keepOriginalOrientation ||
                            !Mathf.Approximately(c.rotationOffset, rotOffset) ||
                            c.lockRootHeightY != lockHeightY ||
                            c.keepOriginalPositionY ||
                            !c.heightFromFeet ||
                            !Mathf.Approximately(c.heightOffset, heightOffset) ||
                            c.lockRootPositionXZ != lockPosXZ ||
                            c.keepOriginalPositionXZ ||
                            !Mathf.Approximately(c.firstFrame, targetFirst) ||
                            !Mathf.Approximately(c.lastFrame, targetLast))
                        {
                            c.loopTime = loop;
                            c.loopPose = loop;
                            c.lockRootRotation = lockRot;
                            c.keepOriginalOrientation = false;
                            c.rotationOffset = rotOffset;
                            c.lockRootHeightY = lockHeightY;
                            c.keepOriginalPositionY = false;
                            c.heightFromFeet = true;
                            c.heightOffset = heightOffset;
                            c.lockRootPositionXZ = lockPosXZ;
                            c.keepOriginalPositionXZ = false;
                            c.firstFrame = targetFirst;
                            c.lastFrame = targetLast;
                            clips[i] = c;
                            changedClip = true;
                        }
                    }

                    if (changedClip)
                    {
                        mi.clipAnimations = clips;
                        needsReimport = true;
                    }
                }
            }

            if (needsReimport)
            {
                mi.SaveAndReimport();
            }
        }

        private static SkeletonBone[] GetHumanSkeleton(string modelPath)
        {
            var mi = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (mi == null) return null;
            return mi.humanDescription.skeleton;
        }

        private static SkeletonBone[] SelectMatchingReferenceSkeleton(
            string animFbxPath,
            SkeletonBone[] primaryRefSkeleton,
            SkeletonBone[] secondaryRefSkeleton)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(animFbxPath);
            if (go != null)
            {
                // FBX dari Poly_Final memiliki root rotation (0,0,0), sedangkan FBX dari Poly_New memiliki root rotation (270,0,0)
                float angleFromIdentity = Quaternion.Angle(go.transform.localRotation, Quaternion.identity);
                if (angleFromIdentity > 45f && secondaryRefSkeleton != null && secondaryRefSkeleton.Length > 0)
                {
                    return secondaryRefSkeleton;
                }
            }
            return primaryRefSkeleton;
        }

        private static bool SyncAnimationSkeletonToReference(ModelImporter animImporter, SkeletonBone[] refSkeleton)
        {
            HumanDescription hd = animImporter.humanDescription;
            if (hd.skeleton == null || hd.skeleton.Length == 0) return false;

            var refByName = new Dictionary<string, SkeletonBone>(refSkeleton.Length);
            for (int i = 0; i < refSkeleton.Length; i++)
            {
                string bName = refSkeleton[i].name;
                if (!string.IsNullOrEmpty(bName) && bName.StartsWith("mixamorig:"))
                {
                    refByName[bName] = refSkeleton[i];
                }
            }

            bool changed = false;
            SkeletonBone[] skel = hd.skeleton;
            for (int i = 0; i < skel.Length; i++)
            {
                SkeletonBone sb = skel[i];
                if (string.IsNullOrEmpty(sb.name) || !sb.name.StartsWith("mixamorig:"))
                    continue;

                if (refByName.TryGetValue(sb.name, out SkeletonBone refSb))
                {
                    if (Quaternion.Angle(sb.rotation, refSb.rotation) > 0.05f)
                    {
                        sb.rotation = refSb.rotation;
                        skel[i] = sb;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                hd.skeleton = skel;
                animImporter.humanDescription = hd;
            }
            return changed;
        }

        private static AnimatorController UpdatePolyAnimatorController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError($"[SetupPolyFinal] AnimatorController tidak ditemukan di {ControllerPath}");
                return null;
            }

            var clipByState = new Dictionary<string, AnimationClip>
            {
                { "Idle", LoadPrimaryClip($"{AnimDir}/idle.fbx") },
                { "Walk", LoadPrimaryClip($"{AnimDir}/walk.fbx") },
                { "Sprint", LoadPrimaryClip($"{AnimDir}/Running.fbx") },
                { "Walk Jump", LoadPrimaryClip($"{AnimDir}/First Jump.fbx") },
                { "Sprint First Jump", LoadPrimaryClip($"{AnimDir}/First Jump.fbx") },
                { "Sprint Second Jump", LoadPrimaryClip($"{AnimDir}/Second Jump.fbx") },
                { "Slam_Action", LoadPrimaryClip($"{AnimDir}/Slam.fbx") },
                { "Size Shifting", LoadPrimaryClip($"{AnimDir}/Size Shifting.fbx") }
            };

            Undo.RecordObject(controller, "Update PolyAnimator Clips & Smooth Transitions");
            foreach (var layer in controller.layers)
            {
                AnimatorStateMachine sm = layer.stateMachine;
                AnimatorState walkJumpState = null;
                AnimatorState secondJumpState = null;

                foreach (var childState in sm.states)
                {
                    if (childState.state.name == "Walk Jump") walkJumpState = childState.state;
                    if (childState.state.name == "Sprint Second Jump") secondJumpState = childState.state;

                    if (clipByState.TryGetValue(childState.state.name, out AnimationClip targetClip) && targetClip != null)
                    {
                        // Reset singkat memaksa Mecanim membangun ulang tabel runtime clip walaupun GUID/fileID sama
                        childState.state.motion = null;
                        childState.state.motion = targetClip;
                    }

                    if (childState.state.name == "Slam_Action")
                    {
                        childState.state.speed = 1.15f;
                        foreach (var tr in childState.state.transitions)
                        {
                            if (tr.destinationState != null && tr.destinationState.name == "Idle")
                            {
                                tr.hasExitTime = false;
                                tr.hasFixedDuration = true;
                                tr.duration = 0.28f;
                            }
                        }
                    }
                    else if (childState.state.name == "Size Shifting")
                    {
                        childState.state.speed = 1.0f;
                        foreach (var tr in childState.state.transitions)
                        {
                            tr.hasExitTime = true;
                            tr.exitTime = 0.98f;
                            tr.hasFixedDuration = true;
                            tr.duration = 0.22f;
                        }
                    }
                    else if (childState.state.name == "Sprint First Jump")
                    {
                        foreach (var tr in childState.state.transitions)
                        {
                            if (tr.destinationState != null && tr.destinationState.name == "Sprint Second Jump")
                            {
                                tr.hasExitTime = false;
                                tr.hasFixedDuration = true;
                                tr.duration = 0.08f;
                            }
                            else if (tr.destinationState != null)
                            {
                                tr.hasFixedDuration = true;
                                if (tr.duration < 0.10f) tr.duration = 0.12f;
                            }
                        }
                    }
                    else if (childState.state.name == "Walk Jump" || childState.state.name == "Sprint Second Jump")
                    {
                        foreach (var tr in childState.state.transitions)
                        {
                            if (tr.destinationState != null)
                            {
                                tr.hasFixedDuration = true;
                                if (tr.duration < 0.10f) tr.duration = 0.12f;
                            }
                        }
                    }
                    else if (childState.state.name == "Idle" || childState.state.name == "Walk" || childState.state.name == "Sprint")
                    {
                        foreach (var tr in childState.state.transitions)
                        {
                            if (tr.destinationState != null)
                            {
                                tr.hasFixedDuration = true;
                                if (tr.duration < 0.08f) tr.duration = 0.12f;
                            }
                        }
                    }
                }

                // Pastikan Walk Jump dapat langsung bertransisi smooth ke Sprint Second Jump (Double Jump saat Walk)
                if (walkJumpState != null && secondJumpState != null)
                {
                    AnimatorStateTransition doubleJumpTr = null;
                    foreach (var tr in walkJumpState.transitions)
                    {
                        if (tr.destinationState == secondJumpState)
                        {
                            doubleJumpTr = tr;
                            break;
                        }
                    }

                    if (doubleJumpTr == null)
                    {
                        doubleJumpTr = walkJumpState.AddTransition(secondJumpState);
                        doubleJumpTr.AddCondition(AnimatorConditionMode.If, 0f, "SprintDoubleJump");
                    }

                    doubleJumpTr.hasExitTime = false;
                    doubleJumpTr.hasFixedDuration = true;
                    doubleJumpTr.duration = 0.08f;
                }

                // Haluskan transisi AnyState
                foreach (var anyTr in sm.anyStateTransitions)
                {
                    anyTr.canTransitionToSelf = false;
                    anyTr.hasFixedDuration = true;
                    if (anyTr.destinationState != null &&
                        (anyTr.destinationState.name == "Sprint Second Jump" ||
                         anyTr.destinationState.name == "Walk Jump" ||
                         anyTr.destinationState.name == "Sprint First Jump" ||
                         anyTr.destinationState.name == "Size Shifting"))
                    {
                        if (anyTr.duration < 0.08f) anyTr.duration = 0.08f;
                    }
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(ControllerPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        }

        private static void UpdatePolyPlayerPrefab(string prefabPath, Avatar rigAvatar, AnimatorController controller)
        {
            GameObject rigSource = AssetDatabase.LoadAssetAtPath<GameObject>(RigModelPath);
            if (rigSource == null)
            {
                Debug.LogError($"[SetupPolyFinal] FBX model tidak ditemukan di {RigModelPath}");
                return;
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[SetupPolyFinal] Gagal memuat prefab {prefabPath}");
                return;
            }

            try
            {
                // Hapus child visual/rig lama sambil mempertahankan GroundCheckPoint
                string[] oldVisualNames = { "Armature", "tripo_node_fb5b52d1", "tripo_node_06a30f63", "mixamorig:Hips", "Poly" };
                for (int i = prefabRoot.transform.childCount - 1; i >= 0; i--)
                {
                    Transform ch = prefabRoot.transform.GetChild(i);
                    for (int k = 0; k < oldVisualNames.Length; k++)
                    {
                        if (ch.name == oldVisualNames[k])
                        {
                            Object.DestroyImmediate(ch.gameObject);
                            break;
                        }
                    }
                }

                // Instantiate Poly.fbx dan pindahkan child-nya ke root prefab
                GameObject rigTemp = (GameObject)PrefabUtility.InstantiatePrefab(rigSource);
                PrefabUtility.UnpackPrefabInstance(rigTemp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                int insertIndex = 0;
                while (rigTemp.transform.childCount > 0)
                {
                    Transform child = rigTemp.transform.GetChild(0);
                    child.SetParent(prefabRoot.transform, false);
                    child.SetSiblingIndex(insertIndex++);
                }
                Object.DestroyImmediate(rigTemp);

                Animator anim = prefabRoot.GetComponent<Animator>();
                if (anim != null)
                {
                    anim.avatar = rigAvatar;
                    if (controller != null) anim.runtimeAnimatorController = controller;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }

                ConfigurePolyControllerSettings(prefabRoot);
                ConfigurePolySlamTiming(prefabRoot);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                Debug.Log($"<color=green>[SetupPolyFinal]</color> Prefab '{prefabPath}' diperbarui.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void ConfigurePolyControllerSettings(GameObject targetRoot)
        {
            var poly = targetRoot.GetComponent<PolyAndOlly.Player.PolyController>();
            if (poly == null) return;

            SerializedObject so = new SerializedObject(poly);
            SerializedProperty dblJumpProp = so.FindProperty("doubleJumpForce");
            if (dblJumpProp != null) dblJumpProp.floatValue = 3.2f;
            SerializedProperty speedProp = so.FindProperty("sizeTransitionSpeed");
            if (speedProp != null) speedProp.floatValue = 4.5f;
            SerializedProperty preDelayProp = so.FindProperty("sizeShiftPreDelay");
            if (preDelayProp != null) preDelayProp.floatValue = 1.15f;
            SerializedProperty postLockProp = so.FindProperty("sizeShiftPostLockDuration");
            if (postLockProp != null) postLockProp.floatValue = 0.12f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(poly);
        }

        private static void ConfigurePolySlamTiming(GameObject targetRoot)
        {
            var slam = targetRoot.GetComponent<PolyAndOlly.Player.PlayerSlam>();
            if (slam == null) return;

            SerializedObject so = new SerializedObject(slam);
            SerializedProperty syncProp = so.FindProperty("syncAnimationToImpact");
            if (syncProp != null) syncProp.boolValue = true;
            SerializedProperty recProp = so.FindProperty("slamRecoveryTime");
            if (recProp != null) recProp.floatValue = 0.68f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(slam);
        }

        private static void SyncOpenScenePolyInstances(Avatar rigAvatar, AnimatorController controller)
        {
            bool anySceneModified = false;
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene sc = SceneManager.GetSceneAt(s);
                if (!sc.isLoaded) continue;

                foreach (GameObject root in sc.GetRootGameObjects())
                {
                    foreach (var poly in root.GetComponentsInChildren<PolyAndOlly.Player.PolyController>(true))
                    {
                        bool isNotAPrefab = PrefabUtility.GetPrefabInstanceStatus(poly.gameObject) == PrefabInstanceStatus.NotAPrefab;

                        Animator anim = poly.GetComponent<Animator>();
                        if (anim != null)
                        {
                            anim.avatar = rigAvatar;
                            if (controller != null) anim.runtimeAnimatorController = controller;
                            anim.applyRootMotion = false;
                            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                            EditorUtility.SetDirty(anim);
                        }

                        ConfigurePolyControllerSettings(poly.gameObject);
                        ConfigurePolySlamTiming(poly.gameObject);

                        if (!Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                        {
                            EditorSceneManager.MarkSceneDirty(sc);
                            anySceneModified = true;
                        }
                        Debug.Log($"<color=green>[SetupPolyFinal]</color> Objek scene '{poly.name}' di '{sc.name}' (status={(isNotAPrefab ? "Unpacked" : "PrefabInstance")}) disinkronkan.");
                    }
                }
            }

            if (anySceneModified && !Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorSceneManager.SaveOpenScenes();
            }
        }

        private static Avatar LoadAvatar(string fbxPath)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is Avatar av) return av;
            }
            return null;
        }

        private static AnimationClip LoadPrimaryClip(string fbxPath)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }
    }
}
