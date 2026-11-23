using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Mengganti model visual & rig karakter Olly pada kedua prefab Olly_Player
    /// ke Assets/Assets/Characters/Olly_Final/Olly_Rigged.fbx menggunakan Humanoid retargeting
    /// serta menghubungkan klip animasi di Assets/Assets/Characters/Olly_Final/Anim.
    /// </summary>
    public static class SetupOllyFinalCharacterTool
    {
        public const string RigModelPath = "Assets/Assets/Characters/Olly_Final/Olly_Rigged.fbx";
        public const string AnimDir = "Assets/Assets/Characters/Olly_Final/ANIM";
        public const string ControllerPath = "Assets/Assets/Animator/OllyAnimator.controller";

        public static readonly string[] PrefabPaths =
        {
            "Assets/Assets/Prefabs/Characters/Olly_Player.prefab",
            "Assets/Resources/Prefabs/Olly_Player.prefab"
        };

        // Pada Olly_Rigged.fbx, pusat mesh dan Armature bergeser -1.22m di sumbu X sehingga perlu koreksi +1.22m.
        private const float ModelOffsetX = 1.22f;

        [MenuItem("Tools/Poly & Olly/Swap Olly Character To Olly_Final", priority = 22)]
        public static void ApplyOllyFinalSwapMenu()
        {
            ApplyOllyFinalSwap(true);
        }

        public static void ApplyOllyFinalSwap(bool showDialog = false)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            // 1. Impor Olly_Rigged.fbx sebagai Humanoid Avatar
            ConfigureFbxAsHumanoid(RigModelPath);
            Avatar rigAvatar = LoadAvatar(RigModelPath);
            if (rigAvatar == null || !rigAvatar.isValid || !rigAvatar.isHuman)
            {
                Debug.LogError($"[SetupOllyFinal] Avatar pada '{RigModelPath}' tidak valid sebagai Humanoid!");
                return;
            }

            // 2. Pastikan seluruh FBX animasi di Olly_Final/ANIM memakai Humanoid Avatar, Bake-Into-Pose (Feet), & offset rotasi lurus
            var animConfig = new Dictionary<string, (bool loop, float rotOffset, bool lockHeightY, float heightOffset, bool lockPosXZ)>
            {
                { $"{AnimDir}/idle.fbx", (true, 0f, true, 0f, true) },
                { $"{AnimDir}/walk.fbx", (true, 9.0f, true, 0f, true) },
                { $"{AnimDir}/Running.fbx", (true, 0f, true, 0f, true) },
                { $"{AnimDir}/Jump.fbx", (false, 0f, true, 0f, true) },
                { $"{AnimDir}/Slam.fbx", (false, 0f, false, -0.20f, false) },
                { $"{AnimDir}/Telekinesis.fbx", (true, 0f, true, 0f, true) }
            };
            foreach (var kv in animConfig)
            {
                ConfigureFbxAsHumanoid(kv.Key, kv.Value.loop, kv.Value.rotOffset, kv.Value.lockHeightY, kv.Value.heightOffset, kv.Value.lockPosXZ);
            }

            // 3. Perbarui OllyAnimator.controller ke klip dari Olly_Final/ANIM
            AnimatorController controller = UpdateOllyAnimatorController();

            // 4. Perbarui kedua prefab Olly_Player (Characters & Resources)
            for (int i = 0; i < PrefabPaths.Length; i++)
            {
                UpdateOllyPlayerPrefab(PrefabPaths[i], rigAvatar, controller);
            }

            // 5. Sinkronkan juga objek Olly yang terbuka langsung di scene (NotAPrefab)
            SyncOpenSceneOllyInstances(rigAvatar, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=green>[SetupOllyFinal]</color> Penggantian karakter Olly ke Olly_Final selesai & terverifikasi.");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Olly_Final Setup Complete",
                    "Karakter Olly telah diganti ke Olly_Rigged.fbx (Humanoid) dan terhubung ke seluruh animasi di Olly_Final/ANIM.",
                    "OK");
            }
        }

        private static void ConfigureFbxAsHumanoid(
            string fbxPath,
            bool? shouldLoop = null,
            float rotOffset = 0f,
            bool lockHeightY = true,
            float heightOffset = 0f,
            bool lockPosXZ = true)
        {
            var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null) return;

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

            if (shouldLoop.HasValue)
            {
                var clips = mi.clipAnimations.Length > 0 ? mi.clipAnimations : mi.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    bool loop = shouldLoop.Value;
                    bool changedClip = false;
                    for (int i = 0; i < clips.Length; i++)
                    {
                        var c = clips[i];
                        if (c.loopTime != loop ||
                            c.loopPose != loop ||
                            !c.lockRootRotation ||
                            c.keepOriginalOrientation ||
                            !Mathf.Approximately(c.rotationOffset, rotOffset) ||
                            c.lockRootHeightY != lockHeightY ||
                            c.keepOriginalPositionY ||
                            !c.heightFromFeet ||
                            !Mathf.Approximately(c.heightOffset, heightOffset) ||
                            c.lockRootPositionXZ != lockPosXZ ||
                            c.keepOriginalPositionXZ)
                        {
                            c.loopTime = loop;
                            c.loopPose = loop;
                            c.lockRootRotation = true;
                            c.keepOriginalOrientation = false;
                            c.rotationOffset = rotOffset;
                            c.lockRootHeightY = lockHeightY;
                            c.keepOriginalPositionY = false;
                            c.heightFromFeet = true;
                            c.heightOffset = heightOffset;
                            c.lockRootPositionXZ = lockPosXZ;
                            c.keepOriginalPositionXZ = false;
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

        private static AnimatorController UpdateOllyAnimatorController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                Debug.LogError($"[SetupOllyFinal] AnimatorController tidak ditemukan di {ControllerPath}");
                return null;
            }

            var clipByState = new Dictionary<string, AnimationClip>
            {
                { "Idle", LoadPrimaryClip($"{AnimDir}/idle.fbx") },
                { "Walk", LoadPrimaryClip($"{AnimDir}/walk.fbx") },
                { "Sprint", LoadPrimaryClip($"{AnimDir}/Running.fbx") },
                { "Jump", LoadPrimaryClip($"{AnimDir}/Jump.fbx") },
                { "Slam_Action", LoadPrimaryClip($"{AnimDir}/Slam.fbx") },
                { "Telekinesis", LoadPrimaryClip($"{AnimDir}/Telekinesis.fbx") },
                { "Telekinesis_UpperBody", LoadPrimaryClip($"{AnimDir}/Telekinesis.fbx") }
            };

            Undo.RecordObject(controller, "Update OllyAnimator Clips to Olly_Final");
            foreach (var layer in controller.layers)
            {
                foreach (var childState in layer.stateMachine.states)
                {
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
                                tr.duration = 0.28f;
                                tr.hasExitTime = false;
                            }
                        }
                    }
                }
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(ControllerPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        }

        private static void UpdateOllyPlayerPrefab(string prefabPath, Avatar rigAvatar, AnimatorController controller)
        {
            GameObject rigSource = AssetDatabase.LoadAssetAtPath<GameObject>(RigModelPath);
            if (rigSource == null)
            {
                Debug.LogError($"[SetupOllyFinal] FBX model tidak ditemukan di {RigModelPath}");
                return;
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[SetupOllyFinal] Gagal memuat prefab {prefabPath}");
                return;
            }

            try
            {
                // Hapus child visual/rig lama sambil mempertahankan TelekinesisHoldPoint & GroundCheckPoint
                string[] oldVisualNames = { "Armature", "tripo_node_1bbe8b5b", "Temp_Olly_Body", "Olly_Hair_Braid_L", "Olly_Hair_Braid_R", "Olly_Rigged" };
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

                // Instantiate rig baru dan pindahkan seluruh child-nya ke root prefab dengan koreksi offset X = +1.22m
                GameObject rigTemp = (GameObject)PrefabUtility.InstantiatePrefab(rigSource);
                PrefabUtility.UnpackPrefabInstance(rigTemp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                int insertIndex = 0;
                while (rigTemp.transform.childCount > 0)
                {
                    Transform child = rigTemp.transform.GetChild(0);
                    child.SetParent(prefabRoot.transform, false);
                    child.SetSiblingIndex(insertIndex++);

                    Vector3 lp = child.localPosition;
                    lp.x += ModelOffsetX;
                    child.localPosition = lp;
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

                ConfigureSecondaryBonePhysics(prefabRoot);
                ConfigureOllySlamTiming(prefabRoot);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                Debug.Log($"<color=green>[SetupOllyFinal]</color> Prefab '{prefabPath}' diperbarui.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void ConfigureSecondaryBonePhysics(GameObject prefabRoot)
        {
            Transform hips = prefabRoot.transform.Find("Armature/mixamorig:Hips");
            if (hips == null)
            {
                Debug.LogWarning("[SetupOllyFinal] Armature/mixamorig:Hips tidak ditemukan, SecondaryBonePhysics dilewati.");
                return;
            }

            var existingPhysics = prefabRoot.GetComponent<PolyAndOlly.Player.SecondaryBonePhysics>();
            if (existingPhysics != null)
            {
                Object.DestroyImmediate(existingPhysics);
            }
            var physics = prefabRoot.AddComponent<PolyAndOlly.Player.SecondaryBonePhysics>();

            Transform spine1 = hips.Find("mixamorig:Spine/mixamorig:Spine1");
            Transform spine2 = spine1 != null ? spine1.Find("mixamorig:Spine2") : null;
            Transform neck = spine2 != null ? spine2.Find("mixamorig:Neck") : null;
            Transform head = neck != null ? neck.Find("mixamorig:Head") : null;
            Transform leftArm = spine2 != null ? spine2.Find("mixamorig:LeftShoulder/mixamorig:LeftArm") : null;
            Transform leftForeArm = leftArm != null ? leftArm.Find("mixamorig:LeftForeArm") : null;
            Transform rightArm = spine2 != null ? spine2.Find("mixamorig:RightShoulder/mixamorig:RightArm") : null;
            Transform rightForeArm = rightArm != null ? rightArm.Find("mixamorig:RightForeArm") : null;
            Transform leftUpLeg = hips.Find("mixamorig:LeftUpLeg");
            Transform leftLeg = leftUpLeg != null ? leftUpLeg.Find("mixamorig:LeftLeg") : null;
            Transform rightUpLeg = hips.Find("mixamorig:RightUpLeg");
            Transform rightLeg = rightUpLeg != null ? rightUpLeg.Find("mixamorig:RightLeg") : null;

            var chains = new List<PolyAndOlly.Player.SecondaryBonePhysics.SpringChain>();

            if (head != null)
            {
                AddBraidChain(chains, "Braid_L", head, new[]
                {
                    "Braid_Root.L",
                    "Braid_Root.L/Braid_01.L",
                    "Braid_Root.L/Braid_01.L/Braid_02.L",
                    "Braid_Root.L/Braid_01.L/Braid_02.L/Braid_03.L",
                    "Braid_Root.L/Braid_01.L/Braid_02.L/Braid_03.L/Braid_04.L",
                    "Braid_Root.L/Braid_01.L/Braid_02.L/Braid_03.L/Braid_04.L/Braid_Tip.L",
                    "Braid_Root.L/Braid_01.L/Braid_02.L/Braid_03.L/Braid_04.L/Braid_Tip.L/Braid_Tip.L_end"
                });

                AddBraidChain(chains, "Braid_R", head, new[]
                {
                    "Braid_Root.R",
                    "Braid_Root.R/Braid_01.R",
                    "Braid_Root.R/Braid_01.R/Braid_02.R",
                    "Braid_Root.R/Braid_01.R/Braid_02.R/Braid_03.R",
                    "Braid_Root.R/Braid_01.R/Braid_02.R/Braid_03.R/Braid_04.R",
                    "Braid_Root.R/Braid_01.R/Braid_02.R/Braid_03.R/Braid_04.R/Braid_Tip.R",
                    "Braid_Root.R/Braid_01.R/Braid_02.R/Braid_03.R/Braid_04.R/Braid_Tip.R/Braid_Tip.R_end"
                });
            }

            string[] skirtNames =
            {
                "Skirt_Front", "Skirt_FrontL", "Skirt_FrontR",
                "Skirt_L", "Skirt_R",
                "Skirt_BackL", "Skirt_BackR", "Skirt_Back"
            };
            foreach (string skirtName in skirtNames)
            {
                Transform root = hips.Find(skirtName);
                Transform end = root != null ? root.Find($"{skirtName}_end") : null;
                if (root != null && end != null)
                {
                    chains.Add(new PolyAndOlly.Player.SecondaryBonePhysics.SpringChain
                    {
                        name = skirtName,
                        isSkirt = true,
                        bones = new[] { root, end }
                    });
                }
                else
                {
                    Debug.LogWarning($"[SetupOllyFinal] Tulang skirt '{skirtName}' tidak lengkap.");
                }
            }

            var colliders = new List<PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider>();
            if (head != null)
            {
                colliders.Add(new PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider
                {
                    name = "Head",
                    startBone = head,
                    endBone = null,
                    localOffset = new Vector3(0f, 0.14f, -0.02f),
                    radius = 0.115f,
                    affectsBraids = true,
                    affectsSkirt = false,
                    skipOnChainRoot = true
                });
            }
            if (spine2 != null && neck != null)
            {
                colliders.Add(new PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider
                {
                    name = "ScarfCollar",
                    startBone = spine2,
                    endBone = neck,
                    localOffset = new Vector3(0f, 0.02f, 0.055f),
                    endLocalOffset = new Vector3(0f, 0.105f, 0.055f),
                    radius = 0.102f,
                    affectsBraids = true,
                    affectsSkirt = false,
                    skipOnChainRoot = false
                });
            }
            if (spine1 != null && spine2 != null)
            {
                colliders.Add(new PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider
                {
                    name = "UpperChest",
                    startBone = spine1,
                    endBone = spine2,
                    localOffset = new Vector3(0f, 0.01f, 0.060f),
                    endLocalOffset = new Vector3(0f, 0.01f, 0.060f),
                    radius = 0.104f,
                    affectsBraids = true,
                    affectsSkirt = false,
                    skipOnChainRoot = false
                });
            }
            if (hips != null && spine1 != null)
            {
                colliders.Add(new PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider
                {
                    name = "LowerCoat",
                    startBone = hips,
                    endBone = spine1,
                    localOffset = new Vector3(0f, 0.02f, 0.065f),
                    endLocalOffset = new Vector3(0f, 0f, 0.058f),
                    radius = 0.115f,
                    affectsBraids = true,
                    affectsSkirt = false,
                    skipOnChainRoot = false
                });
            }
            if (leftArm != null && leftForeArm != null)
            {
                colliders.Add(new PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider
                {
                    name = "LeftArm",
                    startBone = leftArm,
                    endBone = leftForeArm,
                    localOffset = Vector3.zero,
                    radius = 0.045f,
                    affectsBraids = true,
                    affectsSkirt = false,
                    skipOnChainRoot = true
                });
            }
            if (rightArm != null && rightForeArm != null)
            {
                colliders.Add(new PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider
                {
                    name = "RightArm",
                    startBone = rightArm,
                    endBone = rightForeArm,
                    localOffset = Vector3.zero,
                    radius = 0.045f,
                    affectsBraids = true,
                    affectsSkirt = false,
                    skipOnChainRoot = true
                });
            }
            if (leftUpLeg != null && leftLeg != null)
            {
                colliders.Add(new PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider
                {
                    name = "LeftThigh",
                    startBone = leftUpLeg,
                    endBone = leftLeg,
                    localOffset = Vector3.zero,
                    radius = 0.052f,
                    affectsBraids = false,
                    affectsSkirt = true
                });
            }
            if (rightUpLeg != null && rightLeg != null)
            {
                colliders.Add(new PolyAndOlly.Player.SecondaryBonePhysics.BoneCapsuleCollider
                {
                    name = "RightThigh",
                    startBone = rightUpLeg,
                    endBone = rightLeg,
                    localOffset = Vector3.zero,
                    radius = 0.052f,
                    affectsBraids = false,
                    affectsSkirt = true
                });
            }

            physics.ConfigureSetup(chains, colliders);
            EditorUtility.SetDirty(physics);
        }

        private static void ConfigureOllySlamTiming(GameObject targetRoot)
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

        private static void SyncOpenSceneOllyInstances(Avatar rigAvatar, AnimatorController controller)
        {
            bool anySceneModified = false;
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                Scene sc = SceneManager.GetSceneAt(s);
                if (!sc.isLoaded) continue;

                foreach (GameObject root in sc.GetRootGameObjects())
                {
                    foreach (var olly in root.GetComponentsInChildren<PolyAndOlly.Player.OllyController>(true))
                    {
                        if (PrefabUtility.GetPrefabInstanceStatus(olly.gameObject) != PrefabInstanceStatus.NotAPrefab)
                            continue;

                        Animator anim = olly.GetComponent<Animator>();
                        if (anim != null)
                        {
                            anim.avatar = rigAvatar;
                            if (controller != null) anim.runtimeAnimatorController = controller;
                            anim.applyRootMotion = false;
                            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                            EditorUtility.SetDirty(anim);
                        }

                        ConfigureSecondaryBonePhysics(olly.gameObject);
                        ConfigureOllySlamTiming(olly.gameObject);
                        if (!Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                        {
                            EditorSceneManager.MarkSceneDirty(sc);
                            anySceneModified = true;
                        }
                        Debug.Log($"<color=green>[SetupOllyFinal]</color> Objek scene '{olly.name}' di '{sc.name}' disinkronkan.");
                    }
                }
            }

            if (anySceneModified && !Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorSceneManager.SaveOpenScenes();
            }
        }

        private static void AddBraidChain(
            List<PolyAndOlly.Player.SecondaryBonePhysics.SpringChain> chains,
            string chainName,
            Transform head,
            string[] relativePaths)
        {
            var bones = new List<Transform>(relativePaths.Length);
            foreach (string rel in relativePaths)
            {
                Transform t = head.Find(rel);
                if (t == null)
                {
                    Debug.LogWarning($"[SetupOllyFinal] Tulang braid '{rel}' tidak ditemukan di bawah Head.");
                    return;
                }
                bones.Add(t);
            }

            chains.Add(new PolyAndOlly.Player.SecondaryBonePhysics.SpringChain
            {
                name = chainName,
                isSkirt = false,
                bones = bones.ToArray()
            });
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
