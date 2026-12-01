using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Chapter1.GlassBridge;
using PolyAndOlly.VFX;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Non-destructive Dry-Run + Safe Apply optimization auditor for SC_Chapter1..SC_Chapter5 scenes.
    /// Marks strictly pure environment meshes static, disables shadow casting on tiny decor (<0.70m),
    /// attaches ParticleDistanceCuller to ambient world particles, and removes idle GlassBridgeTile AudioSources.
    /// </summary>
    public static class SceneOptimizationAuditorTool
    {
        private static readonly string[] ChapterScenes =
        {
            "Assets/Scenes/SC_Chapter1-Revisi.unity",
            "Assets/Scenes/SC_Chapter2-Revisi.unity",
            "Assets/Scenes/SC_Chapter3-Revisi.unity",
            "Assets/Scenes/SC_Chapter4-Revisi.unity",
            "Assets/Scenes/SC_Chapter5-Revisi.unity"
        };

        private static readonly StaticEditorFlags SafeEnvironmentStaticFlags =
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic;

        private const float TinyDecorMaxBoundsMagnitude = 0.70f;

        private static readonly string[] BlockedSelfNameKeywords =
        {
            "player", "poly", "olly", "npc", "door", "gate", "barrier", "unlock", "portal",
            "platform", "leaf", "leaves", "wind", "fan", "conveyor", "crane", "vacuum", "boss",
            "catapult", "pig", "capsule", "pod", "tower", "eastcube", "log", "water", "rising",
            "seesaw", "button", "socket", "stone", "boulder", "block", "mirror", "laser",
            "rocket", "truck", "ufo", "spinner", "checkpoint", "trigger", "slat", "piston",
            "rotor", "sail"
        };

        private static readonly string[] ShadowKeepKeywords =
        {
            "ground", "floor", "wall", "platform", "terrain", "island", "cliff", "road",
            "path", "roof", "pillar", "bridge", "fence", "stair", "step", "ramp", "house",
            "building", "tree", "trunk", "canopy", "arch"
        };

        [MenuItem("Tools/Performance/Dry-Run Audit Scene Optimizations (Chapters 1-5)")]
        public static void MenuDryRun()
        {
            Debug.Log(RunAcrossChapterScenes(applyChanges: false));
        }

        [MenuItem("Tools/Performance/Apply Safe Scene Optimizations (Chapters 1-5)")]
        public static void MenuApply()
        {
            Debug.Log(RunAcrossChapterScenes(applyChanges: true));
        }

        public static string AuditAllChaptersDryRun() => RunAcrossChapterScenes(applyChanges: false);
        public static string ApplySafeOptimizationsAllChapters() => RunAcrossChapterScenes(applyChanges: true);

        private static string RunAcrossChapterScenes(bool applyChanges)
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.isDirty)
            {
                return "ABORTED: Active scene has unsaved changes. Save or revert before running auditor.";
            }

            string originalPath = active.path;
            var sb = new StringBuilder();
            sb.AppendLine($"[SceneOptimizationAuditor] Mode={(applyChanges ? "APPLY" : "DRY-RUN")}");

            int totalStaticMarked = 0;
            int totalShadowsCulled = 0;
            int totalParticleCullers = 0;
            int totalAudioRemoved = 0;

            foreach (string scenePath in ChapterScenes)
            {
                if (!File.Exists(scenePath)) continue;

                Scene opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                SceneAuditResult res = ProcessScene(opened, applyChanges);

                totalStaticMarked += res.newlyMarkedStatic;
                totalShadowsCulled += res.tinyShadowsDisabled;
                totalParticleCullers += res.particleCullersAdded;
                totalAudioRemoved += res.idleAudioSourcesRemoved;

                if (applyChanges && res.AnyModified)
                {
                    EditorSceneManager.MarkSceneDirty(opened);
                    EditorSceneManager.SaveScene(opened);
                }

                sb.AppendLine(
                    $"  - {opened.name}: SafeStatic+={res.newlyMarkedStatic} (SkippedDynamic={res.skippedDynamicOrScripted}), " +
                    $"TinyShadowOff+={res.tinyShadowsDisabled}, ParticleCuller+={res.particleCullersAdded}, IdleAudioRemoved={res.idleAudioSourcesRemoved}");
                if (res.sampleStaticNames.Count > 0)
                {
                    sb.AppendLine($"      Sample Static: {string.Join(", ", res.sampleStaticNames)}");
                }
                if (res.sampleShadowNames.Count > 0)
                {
                    sb.AppendLine($"      Sample TinyShadowOff: {string.Join(", ", res.sampleShadowNames)}");
                }
                if (res.sampleParticleNames.Count > 0)
                {
                    sb.AppendLine($"      Sample ParticleCuller: {string.Join(", ", res.sampleParticleNames)}");
                }
            }

            if (!string.IsNullOrEmpty(originalPath) && File.Exists(originalPath))
            {
                EditorSceneManager.OpenScene(originalPath, OpenSceneMode.Single);
            }

            sb.AppendLine(
                $"TOTAL: Static+={totalStaticMarked}, TinyShadowOff+={totalShadowsCulled}, " +
                $"ParticleCuller+={totalParticleCullers}, IdleAudioRemoved={totalAudioRemoved}");
            return sb.ToString();
        }

        private class SceneAuditResult
        {
            public int newlyMarkedStatic;
            public int skippedDynamicOrScripted;
            public int tinyShadowsDisabled;
            public int particleCullersAdded;
            public int idleAudioSourcesRemoved;
            public readonly List<string> sampleStaticNames = new List<string>(8);
            public readonly List<string> sampleShadowNames = new List<string>(8);
            public readonly List<string> sampleParticleNames = new List<string>(8);

            public bool AnyModified => newlyMarkedStatic > 0 || tinyShadowsDisabled > 0 || particleCullersAdded > 0 || idleAudioSourcesRemoved > 0;
        }

        private static SceneAuditResult ProcessScene(Scene scene, bool apply)
        {
            var res = new SceneAuditResult();
            var roots = scene.GetRootGameObjects();
            var meshRenderers = new List<MeshRenderer>(1024);
            var particles = new List<ParticleSystem>(64);
            var glassTiles = new List<GlassBridgeTile>(256);
            HashSet<Transform> scriptReferencedTransforms = CollectScriptReferencedTransforms(scene, roots);

            foreach (var root in roots)
            {
                root.GetComponentsInChildren(true, meshRenderers);
                foreach (var mr in meshRenderers)
                {
                    if (mr == null) continue;
                    GameObject go = mr.gameObject;

                    if (!IsSafeStaticMeshObject(go, scriptReferencedTransforms))
                    {
                        res.skippedDynamicOrScripted++;
                        continue;
                    }

                    StaticEditorFlags existingFlags = GameObjectUtility.GetStaticEditorFlags(go);
                    if ((existingFlags & SafeEnvironmentStaticFlags) != SafeEnvironmentStaticFlags)
                    {
                        res.newlyMarkedStatic++;
                        if (res.sampleStaticNames.Count < 6) res.sampleStaticNames.Add(GetShortPath(go.transform));
                        if (apply)
                        {
                            GameObjectUtility.SetStaticEditorFlags(go, existingFlags | SafeEnvironmentStaticFlags);
                        }
                    }

                    // Tiny decorative static mesh shadow culling (< 0.70m bounds diagonal)
                    if (mr.shadowCastingMode != ShadowCastingMode.Off && !IsShadowEssentialNameOrTag(go))
                    {
                        float diag = mr.bounds.size.magnitude;
                        if (diag > 0.0001f && diag < TinyDecorMaxBoundsMagnitude)
                        {
                            res.tinyShadowsDisabled++;
                            if (res.sampleShadowNames.Count < 6) res.sampleShadowNames.Add($"{GetShortPath(go.transform)} ({diag:F2}m)");
                            if (apply)
                            {
                                mr.shadowCastingMode = ShadowCastingMode.Off;
                            }
                        }
                    }
                }

                root.GetComponentsInChildren(true, particles);
                foreach (var ps in particles)
                {
                    if (ps == null) continue;
                    if (!IsSafeAmbientWorldParticle(ps)) continue;
                    if (ps.GetComponent<ParticleDistanceCuller>() != null) continue;

                    res.particleCullersAdded++;
                    if (res.sampleParticleNames.Count < 6) res.sampleParticleNames.Add(ps.gameObject.name);
                    if (apply)
                    {
                        ps.gameObject.AddComponent<ParticleDistanceCuller>();
                    }
                }

                root.GetComponentsInChildren(true, glassTiles);
                foreach (var tile in glassTiles)
                {
                    if (tile == null) continue;
                    AudioSource au = tile.GetComponent<AudioSource>();
                    if (au != null && au.clip == null && !au.playOnAwake && !au.loop)
                    {
                        res.idleAudioSourcesRemoved++;
                        if (apply)
                        {
                            UnityEngine.Object.DestroyImmediate(au);
                        }
                    }
                }
            }

            return res;
        }

        private static HashSet<Transform> CollectScriptReferencedTransforms(Scene scene, GameObject[] roots)
        {
            var referenced = new HashSet<Transform>();
            var mbs = new List<MonoBehaviour>(256);
            foreach (var root in roots)
            {
                root.GetComponentsInChildren(true, mbs);
                foreach (var mb in mbs)
                {
                    if (mb == null) continue;
                    if (!string.Equals(mb.GetType().Assembly.GetName().Name, "Assembly-CSharp", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    // Skip the script's own GameObject? Already covered by HasDynamicOrGameplayComponents,
                    // but still inspect all serialized fields to catch remote targets like woodenBarrier or doors!
                    var so = new SerializedObject(mb);
                    SerializedProperty prop = so.GetIterator();
                    bool enterChildren = true;
                    while (prop.Next(enterChildren))
                    {
                        enterChildren = true;
                        if (prop.name == "m_Script" || prop.name == "m_GameObject")
                        {
                            enterChildren = false;
                            continue;
                        }

                        if (prop.propertyType == SerializedPropertyType.String)
                        {
                            enterChildren = false;
                            continue;
                        }

                        if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue != null)
                        {
                            UnityEngine.Object refObj = prop.objectReferenceValue;
                            Transform refT = null;
                            if (refObj is GameObject go && go.scene == scene)
                            {
                                refT = go.transform;
                            }
                            else if (refObj is Component comp && comp.gameObject != null && comp.gameObject.scene == scene)
                            {
                                refT = comp.transform;
                            }

                            if (refT != null && !referenced.Contains(refT))
                            {
                                // Only mark target & its descendants (not unrelated siblings in huge world containers)
                                if (refT.parent != null || mbs.Count == 0)
                                {
                                    foreach (var childT in refT.GetComponentsInChildren<Transform>(true))
                                    {
                                        referenced.Add(childT);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            return referenced;
        }

        private static string GetShortPath(Transform t)
        {
            return t.parent != null ? $"{t.parent.name}/{t.name}" : t.name;
        }

        private static bool IsSafeStaticMeshObject(GameObject go, HashSet<Transform> scriptReferencedTransforms)
        {
            if (go == null) return false;
            if (!go.CompareTag("Untagged")) return false;
            if (scriptReferencedTransforms != null && scriptReferencedTransforms.Contains(go.transform)) return false;

            Transform t = go.transform;
            Transform root = t.root;
            if (!root.CompareTag("Untagged")) return false;

            // Check self and ancestors against dynamic name keywords
            Transform walk = t;
            while (walk != null)
            {
                if (ContainsAnyKeyword(walk.name, BlockedSelfNameKeywords)) return false;
                walk = walk.parent;
            }

            // Reject if self or any ancestor has dynamic/interactive/script components
            if (HasDynamicOrGameplayComponents(t, checkAncestors: true)) return false;
            // Reject if any descendant has dynamic/interactive/script components
            if (HasDynamicOrGameplayComponents(t, checkAncestors: false)) return false;

            return true;
        }

        private static bool HasDynamicOrGameplayComponents(Transform start, bool checkAncestors)
        {
            var rbs = checkAncestors ? start.GetComponentsInParent<Rigidbody>(true) : start.GetComponentsInChildren<Rigidbody>(true);
            if (rbs.Length > 0) return true;

            var animators = checkAncestors ? start.GetComponentsInParent<Animator>(true) : start.GetComponentsInChildren<Animator>(true);
            if (animators.Length > 0) return true;

            var animations = checkAncestors ? start.GetComponentsInParent<Animation>(true) : start.GetComponentsInChildren<Animation>(true);
            if (animations.Length > 0) return true;

            var particles = checkAncestors ? start.GetComponentsInParent<ParticleSystem>(true) : start.GetComponentsInChildren<ParticleSystem>(true);
            if (particles.Length > 0) return true;

            var ccs = checkAncestors ? start.GetComponentsInParent<CharacterController>(true) : start.GetComponentsInChildren<CharacterController>(true);
            if (ccs.Length > 0) return true;

            var skinned = checkAncestors ? start.GetComponentsInParent<SkinnedMeshRenderer>(true) : start.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skinned.Length > 0) return true;

            var canvases = checkAncestors ? start.GetComponentsInParent<Canvas>(true) : start.GetComponentsInChildren<Canvas>(true);
            if (canvases.Length > 0) return true;

            var lines = checkAncestors ? start.GetComponentsInParent<LineRenderer>(true) : start.GetComponentsInChildren<LineRenderer>(true);
            if (lines.Length > 0) return true;

            var trails = checkAncestors ? start.GetComponentsInParent<TrailRenderer>(true) : start.GetComponentsInChildren<TrailRenderer>(true);
            if (trails.Length > 0) return true;

            var mbs = checkAncestors ? start.GetComponentsInParent<MonoBehaviour>(true) : start.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < mbs.Length; i++)
            {
                var mb = mbs[i];
                if (mb == null) continue;
                string asm = mb.GetType().Assembly.GetName().Name;
                if (string.Equals(asm, "Assembly-CSharp", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSafeAmbientWorldParticle(ParticleSystem ps)
        {
            if (ps == null) return false;
            var main = ps.main;
            if (!main.loop) return false;

            Transform t = ps.transform;
            Transform root = t.root;
            if (!root.CompareTag("Untagged")) return false;

            if (t.GetComponentInParent<Camera>(true) != null) return false;
            if (t.GetComponentInParent<Canvas>(true) != null) return false;
            if (t.GetComponentInParent<CharacterController>(true) != null) return false;
            if (t.GetComponentInParent<Rigidbody>(true) != null) return false;

            var mbs = t.GetComponentsInParent<MonoBehaviour>(true);
            for (int i = 0; i < mbs.Length; i++)
            {
                var mb = mbs[i];
                if (mb == null) continue;
                string asm = mb.GetType().Assembly.GetName().Name;
                if (string.Equals(asm, "Assembly-CSharp", StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsShadowEssentialNameOrTag(GameObject go)
        {
            if (go == null) return true;
            if (!go.CompareTag("Untagged")) return true;
            return ContainsAnyKeyword(go.name, ShadowKeepKeywords);
        }

        private static bool ContainsAnyKeyword(string input, string[] keywords)
        {
            if (string.IsNullOrEmpty(input)) return false;
            for (int i = 0; i < keywords.Length; i++)
            {
                if (input.IndexOf(keywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
