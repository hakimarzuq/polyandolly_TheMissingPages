using System;
using System.Collections;
using System.Text;
using UnityEditor;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Cameras;
using PolyAndOlly.Core;
using PolyAndOlly.VFX;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using Chapter1.GlassBridge;

namespace PolyAndOlly.EditorTools
{
    public static class GameFeelAndVFXTests
    {
        [MenuItem("Tools/Poly & Olly/VFX/Run GameFeel & VFX Verification Suite")]
        public static string RunEditModeSuite()
        {
            var sb = new StringBuilder();
            int passed = 0;
            int failed = 0;

            void Check(string name, Func<bool> testFn, string detail = "")
            {
                try
                {
                    if (testFn())
                    {
                        passed++;
                        sb.AppendLine($"  [PASS] {name}");
                    }
                    else
                    {
                        failed++;
                        sb.AppendLine($"  [FAIL] {name} {detail}");
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    sb.AppendLine($"  [FAIL] {name}: {ex.Message}");
                }
            }

            // 1. Custom URP VFX Shaders compile cleanly
            string[] shaderNames =
            {
                "PolyAndOlly/VFX/PaperConfetti",
                "PolyAndOlly/VFX/StylizedShockRing",
                "PolyAndOlly/VFX/TelekinesisBeam",
                "PolyAndOlly/VFX/DropShadowRing"
            };
            foreach (string sn in shaderNames)
            {
                Check($"Shader '{sn}' compiled", () =>
                {
                    Shader s = Shader.Find(sn);
                    return s != null && s.isSupported && !ShaderUtil.ShaderHasError(s);
                });
            }

            // 2. VFXLibrary completeness (all 31 VFXIds + materials + Blender meshes)
            VFXLibrarySO vfxLib = Resources.Load<VFXLibrarySO>(VFXManager.ResourcesLibraryPath);
            Check("VFXLibrary.asset exists in Resources/VFX", () => vfxLib != null);
            if (vfxLib != null)
            {
                int missingPrefabs = 0;
                foreach (VFXId id in Enum.GetValues(typeof(VFXId)))
                {
                    if (vfxLib.GetPrefab(id) == null)
                    {
                        missingPrefabs++;
                        sb.AppendLine($"    Missing prefab for VFXId.{id}");
                    }
                }
                Check("All 31 VFXId entries mapped to non-null prefabs", () => missingPrefabs == 0, $"missing={missingPrefabs}");
                Check("Shared VFX Materials & Blender 3D meshes assigned", () =>
                    vfxLib.dropShadowMaterial != null &&
                    vfxLib.telekinesisBeamMaterial != null &&
                    vfxLib.paperDebrisMaterial != null &&
                    vfxLib.windRibbonMaterial != null &&
                    vfxLib.sparkleStarMaterial != null &&
                    vfxLib.origamiTriangleMesh != null &&
                    vfxLib.paperStripMesh != null &&
                    vfxLib.crumpledPaperMesh != null &&
                    vfxLib.sparkleStar4Mesh != null);
            }

            // 3. New Audio Juice SoundEventSOs wired into AudioLibrary
            AudioLibrarySO audioLib = Resources.Load<AudioLibrarySO>(AudioManager.ResourcesLibraryPath);
            Check("AudioLibrary.asset has all 6 new VFX SoundEventSOs", () =>
                audioLib != null &&
                HasClips(audioLib.playerSkidPaper) &&
                HasClips(audioLib.playerAirWhooshBounce) &&
                HasClips(audioLib.vfxConfettiPopper) &&
                HasClips(audioLib.vfxSlamSubImpact) &&
                HasClips(audioLib.vfxTkTargetLock) &&
                HasClips(audioLib.vfxComboChime));

            // 4. SettingsService accessibility toggles
            Check("SettingsService ScreenShakeStrength & ReduceFlashing clamp/persist", () =>
            {
                float oldShake = PolyAndOlly.Core.SettingsService.ScreenShakeStrength;
                bool oldFlash = PolyAndOlly.Core.SettingsService.ReduceFlashing;
                PolyAndOlly.Core.SettingsService.SetScreenShakeStrength(0.35f);
                PolyAndOlly.Core.SettingsService.SetReduceFlashing(true);
                bool ok = Mathf.Approximately(PolyAndOlly.Core.SettingsService.ScreenShakeStrength, 0.35f) && PolyAndOlly.Core.SettingsService.ReduceFlashing;
                PolyAndOlly.Core.SettingsService.SetScreenShakeStrength(oldShake);
                PolyAndOlly.Core.SettingsService.SetReduceFlashing(oldFlash);
                return ok;
            });

            // 5. JuiceSquashStretch safety (never modifies Rigidbody root transform scale)
            Check("JuiceSquashStretch preserves Rigidbody root localScale", () =>
            {
                var root = new GameObject("_TestPlayerRoot");
                root.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
                root.AddComponent<Rigidbody>();
                var childVis = new GameObject("VisualModel");
                childVis.transform.SetParent(root.transform, false);
                childVis.AddComponent<MeshFilter>();
                childVis.AddComponent<MeshRenderer>();

                var squash = root.AddComponent<JuiceSquashStretch>();
                squash.PulseJump();
                bool rootUntouched = root.transform.localScale == new Vector3(1.5f, 1.5f, 1.5f);
                bool childStretched = childVis.transform.localScale.y > 1.1f;
                squash.ResetScaleImmediate();
                bool childRestored = childVis.transform.localScale == Vector3.one;

                UnityEngine.Object.DestroyImmediate(root);
                return rootUntouched && childStretched && childRestored;
            });

            // 6. Zero default/untextured square particles in repaired prefabs & materials
            Check("Obstacle_WindZone & Capsule_Ride_Section have zero null/default particle materials", () =>
            {
                string[] prefabPaths =
                {
                    "Assets/Assets/Prefabs/Obstacles/Obstacle_WindZone.prefab",
                    "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section.prefab"
                };
                foreach (string p in prefabPaths)
                {
                    GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    if (go == null) return false;
                    foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    {
                        if (StylizedWindVfxHelper.IsMissingOrDefaultParticleMaterial(r))
                        {
                            sb.AppendLine($"    Bad particle material on {p}/{r.name}");
                            return false;
                        }
                    }
                }
                string[] matPaths =
                {
                    "Assets/Materials/VFX/Mat_VFX_WindRibbon.mat",
                    "Assets/Assets/Materials/Chapter5Revisi/Mat_Ch5_SparkleParticle.mat",
                    "Assets/Materials/Chapter4/Mat_CH4_Particle_White.mat"
                };
                foreach (string mp in matPaths)
                {
                    Material m = AssetDatabase.LoadAssetAtPath<Material>(mp);
                    if (m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == null)
                    {
                        sb.AppendLine($"    Untextured _BaseMap on {mp}");
                        return false;
                    }
                }
                return true;
            });

            // 7. PeriodicWindZoneObstacle aligns particle flow to localWindDirection & builds origami leaves
            Check("PeriodicWindZoneObstacle configures stretched wind ribbons & directional alignment", () =>
            {
                var go = new GameObject("_TestWindZone");
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(5f, 4f, 22f);
                var psGO = new GameObject("WindParticles");
                psGO.transform.SetParent(go.transform, false);
                var ps = psGO.AddComponent<ParticleSystem>();
                var wz = go.AddComponent<PeriodicWindZoneObstacle>();
                wz.LocalWindDirection = Vector3.left;
                wz.ConfigureVisuals(ps, null, null);
                var r = ps.GetComponent<ParticleSystemRenderer>();
                bool alignedLeft = Vector3.Dot(ps.transform.forward, Vector3.left) > 0.99f;
                bool stretched = r != null && r.renderMode == ParticleSystemRenderMode.Stretch && !StylizedWindVfxHelper.IsMissingOrDefaultParticleMaterial(r);
                bool hasLeaves = ps.transform.Find("WindPaperLeaves") != null;
                UnityEngine.Object.DestroyImmediate(go);
                return alignedLeft && stretched && hasLeaves;
            });

            // 8. GlassBridgeTile.ConfirmSafe sets IsSafeLanded and SetupTile resets it cleanly
            Check("GlassBridgeTile ConfirmSafe idempotent guard & SetupTile reset", () =>
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "_TestGlassTile";
                var tile = go.AddComponent<GlassBridgeTile>();
                tile.SetupTile(0, 0, 0, Geometry2DShapeType.Square, true, null);
                bool initiallyFalse = !tile.IsSafeLanded;
                tile.ConfirmSafe();
                bool firstTrue = tile.IsSafeLanded;
                tile.ConfirmSafe();
                bool staysTrue = tile.IsSafeLanded;
                tile.SetupTile(0, 1, 0, Geometry2DShapeType.Circle, true, null);
                bool resetClean = !tile.IsSafeLanded;
                UnityEngine.Object.DestroyImmediate(go);
                return initiallyFalse && firstTrue && staysTrue && resetClean;
            });

            // 9. Ch2_CrackedIceBoulder_Fractured.fbx has 18 shards & IceBoulderFractureController works cleanly
            Check("Ch2_CrackedIceBoulder_Fractured FBX & IceBoulderFractureController swap/reset", () =>
            {
                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawaySnowKit/Models/Props/Ch2_CrackedIceBoulder_Fractured.fbx");
                if (fbx == null) return false;
                var host = new GameObject("_TestIceBoulder");
                var intact = new GameObject("CrackedBoulderVisual");
                intact.transform.SetParent(host.transform, false);
                var frac = UnityEngine.Object.Instantiate(fbx, host.transform);
                frac.name = "FracturedBoulderShards";
                var ctrl = host.AddComponent<IceBoulderFractureController>();
                ctrl.Configure(intact, frac);
                bool ready = ctrl.ShardCount == 18 && intact.activeSelf && !frac.activeSelf;
                ctrl.TriggerFracture(Vector3.back * 2f);
                bool broken = !intact.activeSelf && frac.activeSelf;
                ctrl.ResetFracture();
                bool resetOk = intact.activeSelf && !frac.activeSelf;
                UnityEngine.Object.DestroyImmediate(host);
                return ready && broken && resetOk;
            });

            // 10. Animated WindSpell sheet uses 4x2 grid with non-zero frameOverTime multiplier
            Check("PeriodicWindZoneObstacle AnimatedWindSpell configures 4x2 animated flipbook", () =>
            {
                Material windSpellMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Mat_VFX_WindSpell.mat");
                if (windSpellMat == null) return false;
                var go = new GameObject("_TestBlizzardWind");
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(5f, 4f, 22f);
                var psGO = new GameObject("WindParticles");
                psGO.transform.SetParent(go.transform, false);
                var ps = psGO.AddComponent<ParticleSystem>();
                var wz = go.AddComponent<PeriodicWindZoneObstacle>();
                wz.LocalWindDirection = Vector3.right;
                wz.UseWindSpellSheet = true;
                wz.CustomWindSpellMaterial = windSpellMat;
                wz.ConfigureVisuals(ps, null, null);
                var tsa = ps.textureSheetAnimation;
                bool ok = tsa.enabled &&
                          tsa.numTilesX == 4 &&
                          tsa.numTilesY == 2 &&
                          tsa.frameOverTime.curveMultiplier >= 0.99f &&
                          ps.colorOverLifetime.enabled;
                UnityEngine.Object.DestroyImmediate(go);
                return ok;
            });

            string summary = $"[GameFeelAndVFXTests] Passed={passed}, Failed={failed}\n{sb}";
            Debug.Log(summary);
            if (failed > 0) throw new Exception($"GameFeelAndVFXTests had {failed} failures!\n{summary}");
            return summary;
        }

        private static bool HasClips(SoundEventSO evt)
        {
            return evt != null && evt.Clips != null && evt.Clips.Length >= 3 && evt.GetFirstValidClip() != null;
        }

        /// <summary>
        /// Runtime PlayMode verifier invoked via Unity MCP eval during active Play Mode.
        /// Tests overlapping Hit-Stop restoration, unscaled trauma decay, and pooled VFX spawning.
        /// </summary>
        public static IEnumerator VerifyRuntimePlayModeRoutine(Action<string> onComplete)
        {
            var sb = new StringBuilder();
            bool allOk = true;

            GameFeelManager.EnsureBootstrapped();
            VFXManager.EnsureBootstrapped();

            // 1. Overlapping Hit-Stop (two hits 30ms apart)
            GameFeelManager.TriggerHitStop(0.06f, 0.05f);
            yield return new WaitForSecondsRealtime(0.03f);
            GameFeelManager.TriggerHitStop(0.07f, 0.05f);
            bool slowedMidway = Time.timeScale < 0.2f;
            yield return new WaitForSecondsRealtime(0.11f);
            bool restoredAfter = Mathf.Approximately(Time.timeScale, 1.0f);
            sb.AppendLine($"HitStop overlapping: slowedMidway={slowedMidway}, restoredAfter={restoredAfter} (timeScale={Time.timeScale})");
            if (!slowedMidway || !restoredAfter) allOk = false;

            // 2. Camera trauma unscaled decay during active Hit-Stop
            var camCtrl = UnityEngine.Object.FindAnyObjectByType<CameraController>();
            if (camCtrl != null)
            {
                camCtrl.AddShakeTrauma(0.8f);
                GameFeelManager.TriggerHitStop(0.08f, 0.05f);
                float tStart = camCtrl.CurrentTrauma;
                yield return new WaitForSecondsRealtime(0.09f);
                float tMid = camCtrl.CurrentTrauma;
                yield return new WaitForSecondsRealtime(0.65f);
                float tEnd = camCtrl.CurrentTrauma;
                bool decayedDuringHitStop = tMid < tStart;
                bool reachedZero = tEnd <= 0.001f;
                sb.AppendLine($"Camera trauma during hit-stop: start={tStart:F3}, afterHitStop={tMid:F3}, settled={tEnd:F3}");
                if (!decayedDuringHitStop || !reachedZero) allOk = false;
            }

            // 3. VFXManager pool stress spawn (25 bursts)
            for (int i = 0; i < 25; i++)
            {
                var go = VFXManager.Play(VFXId.CoinCollect, Vector3.up * 2f, Vector3.up, 1f);
                if (go == null)
                {
                    allOk = false;
                    sb.AppendLine($"VFXManager.Play returned null at iteration {i}");
                    break;
                }
            }
            sb.AppendLine("VFXManager 25-burst pooling test: OK");

            // 4. GlassBridgeTile ConfirmSafe fires CoinCollect VFX strictly once across repeated contact frames
            var tileGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tileGO.name = "_PlayTestGlassTile";
            Vector3 testPosA = new Vector3(500f, 50f, 500f);
            tileGO.transform.position = testPosA;
            var bridgeTile = tileGO.AddComponent<GlassBridgeTile>();
            bridgeTile.SetupTile(0, 0, 0, Geometry2DShapeType.Square, true, null);

            Transform vfxPoolRoot = VFXManager.Instance != null ? VFXManager.Instance.transform.Find("VFX_PoolRoot") : null;
            int beforeCount = CountActiveChildrenNear(vfxPoolRoot, testPosA + Vector3.up * 0.18f, 1.5f);
            bridgeTile.ConfirmSafe();
            int afterFirst = CountActiveChildrenNear(vfxPoolRoot, testPosA + Vector3.up * 0.18f, 1.5f);
            for (int k = 0; k < 10; k++)
            {
                bridgeTile.ConfirmSafe();
            }
            int afterRepeat = CountActiveChildrenNear(vfxPoolRoot, testPosA + Vector3.up * 0.18f, 1.5f);

            // Reset tile and verify it arms again for one burst at a new position
            Vector3 testPosB = new Vector3(520f, 50f, 520f);
            tileGO.transform.position = testPosB;
            bridgeTile.SetupTile(0, 1, 0, Geometry2DShapeType.Circle, true, null);
            bridgeTile.ConfirmSafe();
            int afterReset = CountActiveChildrenNear(vfxPoolRoot, testPosB + Vector3.up * 0.18f, 1.5f);

            bool singleBurstOk = (beforeCount == 0) && (afterFirst == 1) && (afterRepeat == 1) && (afterReset == 1);
            sb.AppendLine($"GlassBridgeTile one-shot VFX guard: before={beforeCount}, afterFirst={afterFirst}, after10Repeats={afterRepeat}, afterReset={afterReset}");
            if (!singleBurstOk) allOk = false;
            UnityEngine.Object.Destroy(tileGO);

            sb.AppendLine($"OVERALL PLAYMODE CHECK: {(allOk ? "PASS" : "FAIL")}");
            onComplete?.Invoke(sb.ToString());
        }

        private static int CountActiveChildrenNear(Transform root, Vector3 targetPos, float radius)
        {
            if (root == null) return 0;
            int count = 0;
            float sqrRad = radius * radius;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.gameObject.activeSelf && (child.position - targetPos).sqrMagnitude <= sqrRad)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
