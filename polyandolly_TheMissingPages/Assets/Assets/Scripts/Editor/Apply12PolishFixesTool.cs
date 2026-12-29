using System;
using System.Collections.Generic;
using System.IO;
using PolyAndOlly.Cameras;
using Chapter1.Common;
using Chapter4.AreaPerimeter;
using PolyAndOlly.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    public static class Apply12PolishFixesTool
    {
        private const string SoftCircleTexPath = "Assets/Assets/Textures/VFX/Tex_VFX_SoftCircleSmoke.png";
        private const string WindSpiralTexPath = "Assets/Assets/Textures/VFX/Tex_VFX_WindSpiral.png";
        private const string Ch4MatFolder = "Assets/Assets/Materials/Chapter4Revisi";
        private const string CatapultDsFolder = "Assets/Assets/Materials/Chapter4Revisi/CatapultDoubleSided";
        private const string HomepageMatFolder = "Assets/Assets/Materials/HomepageDiorama";

        private static Texture2D EnsureSoftCircleTexture()
        {
            string dir = Path.GetDirectoryName(SoftCircleTexPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            if (!File.Exists(SoftCircleTexPath))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                float half = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - half) / half;
                        float dy = (y - half) / half;
                        float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                        float a = Mathf.Pow(1f - d, 1.85f);
                        byte ab = (byte)Mathf.RoundToInt(a * 255f);
                        pixels[y * size + x] = new Color32(255, 255, 255, ab);
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(SoftCircleTexPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SoftCircleTexPath, ImportAssetOptions.ForceUpdate);
                if (AssetImporter.GetAtPath(SoftCircleTexPath) is TextureImporter ti)
                {
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(SoftCircleTexPath);
        }

        private static Texture2D EnsureWindSpiralTexture()
        {
            string dir = Path.GetDirectoryName(WindSpiralTexPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            if (!File.Exists(WindSpiralTexPath))
            {
                const int w = 128;
                const int h = 64;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    float edgeFade = Mathf.Sin(v * Mathf.PI);
                    for (int x = 0; x < w; x++)
                    {
                        float u = x / (float)w;
                        float wave = 0.5f + 0.5f * Mathf.Sin((u * 3f + v * 0.45f) * Mathf.PI * 2f);
                        float streak = Mathf.Pow(wave, 2.2f);
                        float a = Mathf.Clamp01((0.18f + 0.72f * streak) * edgeFade);
                        byte ab = (byte)Mathf.RoundToInt(a * 255f);
                        pixels[y * w + x] = new Color32(255, 255, 255, ab);
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(WindSpiralTexPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(WindSpiralTexPath, ImportAssetOptions.ForceUpdate);
                if (AssetImporter.GetAtPath(WindSpiralTexPath) is TextureImporter ti)
                {
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Repeat;
                    ti.mipmapEnabled = false;
                    ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(WindSpiralTexPath);
        }

        private static Material EnsureTransparentParticleMat(string assetPath, Texture2D tex, Color baseColor, bool softAdditive = false)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (mat == null)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != s && s != null)
            {
                mat.shader = s;
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            mat.color = baseColor;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", softAdditive ? 2f : 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(softAdditive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureDoubleSidedClone(Material src)
        {
            if (src == null) return null;
            if (!Directory.Exists(CatapultDsFolder)) Directory.CreateDirectory(CatapultDsFolder);

            bool alreadyDs = src.name.StartsWith("Mat_DS_");
            if (alreadyDs)
            {
                if (src.HasProperty("_Cull")) { src.SetFloat("_Cull", 0f); src.SetInt("_Cull", 0); }
                src.doubleSidedGI = true;
                EditorUtility.SetDirty(src);
                return src;
            }

            string targetPath = $"{CatapultDsFolder}/Mat_DS_{src.name}.mat";
            Material ds = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
            if (ds == null)
            {
                ds = new Material(src);
                AssetDatabase.CreateAsset(ds, targetPath);
            }
            else
            {
                ds.CopyPropertiesFromMaterial(src);
            }

            if (ds.HasProperty("_Cull")) { ds.SetFloat("_Cull", 0f); ds.SetInt("_Cull", 0); }
            ds.doubleSidedGI = true;
            EditorUtility.SetDirty(ds);
            return ds;
        }

        public static string ApplyCh4Polish()
        {
            Texture2D softTex = EnsureSoftCircleTexture();
            Texture2D windTex = EnsureWindSpiralTexture();

            Material matMote = EnsureTransparentParticleMat($"{Ch4MatFolder}/Mat_VFX_SoftMote.mat", softTex, new Color(1f, 0.96f, 0.85f, 0.9f), false);
            Material matAltarSmoke = EnsureTransparentParticleMat($"{Ch4MatFolder}/Mat_VFX_AltarSmoke.mat", softTex, new Color(0.98f, 0.97f, 0.94f, 0.45f), false);
            Material matTornadoWind = EnsureTransparentParticleMat($"{Ch4MatFolder}/Mat_VFX_TornadoRing.mat", windTex, new Color(0.76f, 0.96f, 1f, 0.34f), false);
            if (matTornadoWind.HasProperty("_Cull")) matTornadoWind.SetFloat("_Cull", 0f);

            int fixedPs = 0;
            foreach (var psRenderer in UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (psRenderer.gameObject.scene != SceneManager.GetActiveScene()) continue;
                string n = psRenderer.gameObject.name;

                if (n == "Altar_ReunionSparkles")
                {
                    psRenderer.sharedMaterial = matAltarSmoke;
                    psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                    var ps = psRenderer.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        var main = ps.main;
                        main.duration = 5f;
                        main.loop = true;
                        main.playOnAwake = true;
                        main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 4.4f);
                        main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
                        main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.65f);
                        main.startColor = new Color(0.97f, 0.96f, 0.92f, 0.42f);
                        main.gravityModifier = -0.04f;
                        main.simulationSpace = ParticleSystemSimulationSpace.World;
                        main.maxParticles = 90;

                        var em = ps.emission;
                        em.rateOverTime = 16f;

                        var shape = ps.shape;
                        shape.enabled = true;
                        shape.shapeType = ParticleSystemShapeType.Sphere;
                        shape.radius = 1.45f;

                        var sol = ps.sizeOverLifetime;
                        sol.enabled = true;
                        var sizeCurve = new AnimationCurve(
                            new Keyframe(0f, 0.55f),
                            new Keyframe(0.55f, 1.35f),
                            new Keyframe(1f, 1.95f));
                        sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

                        var col = ps.colorOverLifetime;
                        col.enabled = true;
                        var grad = new Gradient();
                        grad.SetKeys(
                            new[]
                            {
                                new GradientColorKey(new Color(0.98f, 0.97f, 0.93f), 0f),
                                new GradientColorKey(new Color(0.92f, 0.95f, 1f), 1f)
                            },
                            new[]
                            {
                                new GradientAlphaKey(0f, 0f),
                                new GradientAlphaKey(0.55f, 0.18f),
                                new GradientAlphaKey(0.45f, 0.58f),
                                new GradientAlphaKey(0f, 1f)
                            });
                        col.color = grad;

                        var noise = ps.noise;
                        noise.enabled = true;
                        noise.strength = 0.45f;
                        noise.frequency = 0.5f;

                        var rol = ps.rotationOverLifetime;
                        rol.enabled = true;
                        rol.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                    }
                    EditorUtility.SetDirty(psRenderer.gameObject);
                    fixedPs++;
                    continue;
                }

                Material m = psRenderer.sharedMaterial;
                bool isSquareUntextured = m == null
                    || m.name == "Mat_Ch4Sky_LanternGlow"
                    || (m.mainTexture == null && (!m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") == null));
                if (isSquareUntextured || n.StartsWith("SunMotes_") || n.StartsWith("Well_Garden"))
                {
                    psRenderer.sharedMaterial = matMote;
                    EditorUtility.SetDirty(psRenderer);
                    fixedPs++;
                }
            }

            // 12. Double-sided Catapult_ModelInstance materials
            int catapultMatsFixed = 0;
            GameObject catapult = GameObject.Find("Catapult_ModelInstance");
            if (catapult != null)
            {
                foreach (var rend in catapult.GetComponentsInChildren<Renderer>(true))
                {
                    if (rend is ParticleSystemRenderer) continue;
                    var mats = rend.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        if (mats[i].HasProperty("_Cull") && Mathf.Approximately(mats[i].GetFloat("_Cull"), 0f) && mats[i].name.StartsWith("Mat_DS_"))
                            continue;
                        mats[i] = EnsureDoubleSidedClone(mats[i]);
                        changed = true;
                        catapultMatsFixed++;
                    }
                    if (changed)
                    {
                        rend.sharedMaterials = mats;
                        EditorUtility.SetDirty(rend);
                    }
                }
            }

            // 3. Upgrade Vacuum_SuctionWindCone SuctionRing_* & add swirling Tornado Vortex ParticleSystem
            int vacuumUpgraded = 0;
            foreach (var coneGo in GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (coneGo.gameObject.scene != SceneManager.GetActiveScene()) continue;
                if (coneGo.name != "Vacuum_SuctionWindCone") continue;

                foreach (Transform ch in coneGo)
                {
                    if (!ch.name.StartsWith("SuctionRing_")) continue;
                    var r = ch.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.sharedMaterial = matTornadoWind;
                        EditorUtility.SetDirty(r);
                    }
                }

                Transform psTf = coneGo.Find("Vacuum_TornadoVortex_PS");
                if (psTf == null)
                {
                    var psGo = new GameObject("Vacuum_TornadoVortex_PS");
                    psGo.transform.SetParent(coneGo, false);
                    psGo.transform.localPosition = Vector3.zero;
                    psGo.transform.localRotation = Quaternion.identity;
                    psTf = psGo.transform;
                }
                var vps = psTf.GetComponent<ParticleSystem>();
                if (vps == null) vps = psTf.gameObject.AddComponent<ParticleSystem>();
                var vr = psTf.GetComponent<ParticleSystemRenderer>();
                if (vr == null) vr = psTf.gameObject.AddComponent<ParticleSystemRenderer>();
                vr.sharedMaterial = matMote;
                vr.renderMode = ParticleSystemRenderMode.Stretch;
                vr.velocityScale = 0.08f;
                vr.lengthScale = 2.6f;

                var vMain = vps.main;
                vMain.duration = 2f;
                vMain.loop = true;
                vMain.playOnAwake = true;
                vMain.startLifetime = 0.9f;
                vMain.startSpeed = 0f;
                vMain.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.75f);
                vMain.startColor = new Color(0.76f, 0.96f, 1f, 0.58f);
                vMain.simulationSpace = ParticleSystemSimulationSpace.Local;
                vMain.maxParticles = 140;

                var vEm = vps.emission;
                vEm.rateOverTime = 60f;

                var vShape = vps.shape;
                vShape.enabled = true;
                vShape.shapeType = ParticleSystemShapeType.Cone;
                vShape.angle = 22f;
                vShape.radius = 4.6f;
                vShape.length = 0.2f;
                vShape.position = new Vector3(0f, 0f, 12.2f);
                vShape.rotation = new Vector3(0f, 180f, 0f);

                var vVel = vps.velocityOverLifetime;
                vVel.enabled = true;
                vVel.space = ParticleSystemSimulationSpace.Local;
                vVel.x = new ParticleSystem.MinMaxCurve(0f);
                vVel.y = new ParticleSystem.MinMaxCurve(0f);
                vVel.z = new ParticleSystem.MinMaxCurve(-13.5f);
                vVel.orbitalZ = new ParticleSystem.MinMaxCurve(9.5f);
                vVel.radial = new ParticleSystem.MinMaxCurve(-2.5f);

                var vCol = vps.colorOverLifetime;
                vCol.enabled = true;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(new Color(0.8f, 0.96f, 1f), 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.25f), new GradientAlphaKey(0f, 1f) });
                vCol.color = g;

                EditorUtility.SetDirty(psTf.gameObject);
                vacuumUpgraded++;
            }

            // 7. GardenPlot_Phase1 bare soil until solved
            int gardenPlotsUpdated = 0;
            foreach (var plot in UnityEngine.Object.FindObjectsByType<AnimatedGardenPlot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (plot.gameObject.scene != SceneManager.GetActiveScene()) continue;
                var so = new SerializedObject(plot);
                var prop = so.FindProperty("hidePlantsBeforeAreaSolved");
                if (prop != null) { prop.boolValue = true; so.ApplyModifiedProperties(); }

                foreach (Transform cell in plot.transform)
                {
                    var dry = cell.Find("DrySprout");
                    var grown = cell.Find("GrownCrop");
                    if (dry != null)
                    {
                        foreach (Transform ch in dry) ch.gameObject.SetActive(true);
                        dry.gameObject.SetActive(false);
                    }
                    if (grown != null)
                    {
                        foreach (Transform ch in grown) ch.gameObject.SetActive(true);
                        grown.gameObject.SetActive(false);
                    }
                }
                EditorUtility.SetDirty(plot);
                gardenPlotsUpdated++;
            }

            int camsUpdated = ConfigureSceneCameras();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return $"Ch4 Polish Done: fixedPs={fixedPs}, catapultMats={catapultMatsFixed}, vacuum={vacuumUpgraded}, gardens={gardenPlotsUpdated}, cams={camsUpdated}";
        }

        public static string ApplyCh1Polish()
        {
            var scene = SceneManager.GetActiveScene();
            int collidersAdded = 0;

            string[] skipSubstrings =
            {
                "Grass", "Tuft", "Leaf", "Fern", "Sprout", "Confetti", "Vine", "Petal", "Flower",
                "Cloud", "Sky", "Sun", "Wisp", "Particle", "Sparkle", "VFX", "Coin", "Token",
                "Water", "River", "Stream", "Trigger", "Zone", "Portal", "Barrier", "Text", "Label",
                "Canvas", "Light", "Camera", "Player", "Poly", "Olly", "Calculator", "Arrow",
                "Indicator", "Highlight", "Rim", "Collider"
            };

            string[] solidBoxNames =
            {
                "Tree", "Stone", "Rock", "Boulder", "Crate", "Stump", "Fence", "Signpost",
                "Altar", "Totem", "Pillar", "Column", "Trunk", "Pot", "Barrel", "Box",
                "Lamp", "Lantern", "Chest", "Bench", "Tent", "Shrub"
            };

            string[] meshColliderNames =
            {
                "Arch", "Ruins", "CliffBlock", "TempleGate", "FinalCastle"
            };

            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mf.gameObject.scene != scene || mf.sharedMesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;
                if (mf.GetComponent<Collider>() != null) continue;

                string n = mf.gameObject.name;
                bool skip = false;
                for (int i = 0; i < skipSubstrings.Length; i++)
                {
                    if (n.IndexOf(skipSubstrings[i], StringComparison.OrdinalIgnoreCase) >= 0) { skip = true; break; }
                }
                if (skip) continue;

                Vector3 worldSize = mr.bounds.size;
                if (Mathf.Max(worldSize.x, Mathf.Max(worldSize.y, worldSize.z)) < 0.45f) continue;

                bool useMesh = false;
                for (int i = 0; i < meshColliderNames.Length; i++)
                {
                    if (n.IndexOf(meshColliderNames[i], StringComparison.OrdinalIgnoreCase) >= 0) { useMesh = true; break; }
                }

                bool isProp = useMesh;
                if (!isProp)
                {
                    for (int i = 0; i < solidBoxNames.Length; i++)
                    {
                        if (n.IndexOf(solidBoxNames[i], StringComparison.OrdinalIgnoreCase) >= 0) { isProp = true; break; }
                    }
                }
                if (!isProp) continue;

                if (useMesh)
                {
                    var mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                }
                else
                {
                    var bc = Undo.AddComponent<BoxCollider>(mf.gameObject);
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
                EditorUtility.SetDirty(mf.gameObject);
                collidersAdded++;
            }

            // 6. Ensure Checkpoint_4 is OUTSIDE in front of Ch1_FinalCastle_Tropics
            string cpMsg = "Checkpoint_4 not found";
            var cp4 = GameObject.Find("Checkpoint_4");
            var castle = GameObject.Find("Ch1_FinalCastle_Tropics");
            if (cp4 != null && castle != null)
            {
                float castleZ = castle.transform.position.z;
                if (cp4.transform.position.z >= castleZ - 3.5f)
                {
                    Vector3 oldPos = cp4.transform.position;
                    float targetZ = Mathf.Min(oldPos.z, 574.0f);
                    if (targetZ > castleZ - 11f) targetZ = castleZ - 11f;
                    cp4.transform.position = new Vector3(0f, oldPos.y, targetZ);
                    EditorUtility.SetDirty(cp4.transform);
                    cpMsg = $"Moved Checkpoint_4 from z={oldPos.z:F2} to z={cp4.transform.position.z:F2} (castle z={castleZ:F2})";
                }
                else
                {
                    cpMsg = $"Checkpoint_4 already outside z={cp4.transform.position.z:F2} (castle z={castleZ:F2})";
                }
            }

            int cams = ConfigureSceneCameras();
            EditorSceneManager.MarkSceneDirty(scene);
            return $"Ch1 Polish Done: collidersAdded={collidersAdded}, {cpMsg}, cams={cams}";
        }

        public static string ApplyCh2OrCh3Polish()
        {
            var scene = SceneManager.GetActiveScene();
            int cams = ConfigureSceneCameras();

            var sb = new System.Text.StringBuilder();
            sb.Append($"{scene.name}: cams={cams}");

            // Check final checkpoints vs FinalCastle bounds (use renderer bounds minZ!)
            GameObject castle = GameObject.Find("Ch2_FinalCastle_Snow") ?? GameObject.Find("Ch3_FinalCastle_Canyon");
            float castleMinZ = float.MaxValue;
            if (castle != null)
            {
                var cb = new Bounds(castle.transform.position, Vector3.zero);
                foreach (var r in castle.GetComponentsInChildren<Renderer>(true)) cb.Encapsulate(r.bounds);
                castleMinZ = cb.min.z;
                sb.Append($", castleMinZ={castleMinZ:F1} maxZ={cb.max.z:F1}");
            }

            foreach (var cp in UnityEngine.Object.FindObjectsByType<SimpleCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cp.gameObject.scene != scene) continue;
                if (castle != null && cp.transform.position.z >= castleMinZ - 1.5f)
                {
                    Vector3 oldPos = cp.transform.position;
                    cp.transform.position = new Vector3(oldPos.x, oldPos.y, castleMinZ - 6.0f);
                    EditorUtility.SetDirty(cp.transform);
                    sb.Append($", MOVED {cp.name} z {oldPos.z:F1}->{cp.transform.position.z:F1}");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            return sb.ToString();
        }

        private static int ConfigureSceneCameras()
        {
            int count = 0;
            var scene = SceneManager.GetActiveScene();
            foreach (var camCtrl in UnityEngine.Object.FindObjectsByType<CameraController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (camCtrl.gameObject.scene != scene) continue;
                var so = new SerializedObject(camCtrl);
                var avoid = so.FindProperty("enableObstacleAvoidance");
                var rad = so.FindProperty("collisionRadius");
                var layers = so.FindProperty("obstacleLayers");
                if (avoid != null) avoid.boolValue = true;
                if (rad != null && rad.floatValue < 0.28f) rad.floatValue = 0.30f;
                if (layers != null) layers.intValue = -1;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(camCtrl);
                count++;
            }
            return count;
        }

        public static string RebuildHomepageEnvironment()
        {
            var scene = SceneManager.GetActiveScene();
            if (!string.Equals(scene.path, "Assets/Scenes/SC_MainMenu_Backdrop3D.unity", StringComparison.OrdinalIgnoreCase))
                return "ERROR: Active scene is " + scene.path + " — open Assets/Scenes/SC_MainMenu_Backdrop3D.unity first!";
            if (!Directory.Exists(HomepageMatFolder)) Directory.CreateDirectory(HomepageMatFolder);
            EnsureSoftCircleTexture();

            // 1. Directional Sun (Warm Golden-Hour Key Light) + Cool Opposite Rim Fill Light
            GameObject sunGo = null;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l.gameObject.scene == scene && l.type == LightType.Directional && !l.name.Contains("Rim") && !l.name.Contains("Fill"))
                {
                    sunGo = l.gameObject;
                    break;
                }
            }
            if (sunGo == null)
            {
                sunGo = new GameObject("Directional Light (Storybook Sun)");
                sunGo.AddComponent<Light>();
            }
            sunGo.transform.rotation = Quaternion.Euler(19.0f, 162f, 0f);
            Vector3 sunDirToSun = -sunGo.transform.forward;
            var sunLight = sunGo.GetComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1.0f, 0.86f, 0.64f);
            sunLight.intensity = 2.15f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.shadowStrength = 0.78f;
            sunLight.shadowBias = 0.04f;
            sunLight.shadowNormalBias = 0.30f;
            RenderSettings.sun = sunLight;
            EditorUtility.SetDirty(sunGo);

            // 2. Real Procedural Skybox (PolyAndOlly/DreamyIslandSkybox) + Atmospheric Fog + Trilight Ambient
            Shader skyShader = Shader.Find("PolyAndOlly/DreamyIslandSkybox");
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>($"{HomepageMatFolder}/Mat_MM_DreamySkybox.mat");
            if (skyMat == null)
            {
                skyMat = new Material(skyShader != null ? skyShader : RenderSettings.skybox.shader);
                AssetDatabase.CreateAsset(skyMat, $"{HomepageMatFolder}/Mat_MM_DreamySkybox.mat");
            }
            else if (skyShader != null && skyMat.shader != skyShader) skyMat.shader = skyShader;

            skyMat.SetColor("_ZenithColor", new Color(0.16f, 0.40f, 0.82f, 1f));
            skyMat.SetColor("_MidSkyColor", new Color(0.42f, 0.64f, 0.90f, 1f));
            skyMat.SetColor("_HorizonUpperColor", new Color(0.96f, 0.78f, 0.68f, 1f));
            skyMat.SetColor("_HorizonColor", new Color(1.0f, 0.88f, 0.68f, 1f));
            skyMat.SetColor("_NadirColor", new Color(0.68f, 0.74f, 0.86f, 1f));
            skyMat.SetColor("_SunColor", new Color(1.0f, 0.95f, 0.76f, 1f));
            skyMat.SetVector("_SunDirection", new Vector4(sunDirToSun.x, sunDirToSun.y, sunDirToSun.z, 0f));
            skyMat.SetFloat("_SunSize", 0.052f);
            skyMat.SetFloat("_SunHaloIntensity", 2.45f);
            skyMat.SetFloat("_HorizonGlowWidth", 0.22f);
            skyMat.SetColor("_CloudTint", new Color(0.62f, 0.62f, 0.76f, 1f));
            skyMat.SetFloat("_CloudOpacity", 0.78f);
            skyMat.SetFloat("_StarIntensity", 0f);
            skyMat.SetFloat("_NebulaStrength", 0f);
            EditorUtility.SetDirty(skyMat);

            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.48f, 0.60f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.90f, 0.76f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.31f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.84f, 0.85f, 0.92f);
            RenderSettings.fogDensity = 0.0012f;

            // 3. Camera Framing + Skybox Clear + URP PostProcessing Enabled
            Camera cam = null;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c.gameObject.scene == scene) { cam = c; break; }
            }
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.fieldOfView = 34.5f;
                cam.nearClipPlane = 0.25f;
                cam.farClipPlane = 450f;
                // Elevated 3/4 diagonal perspective showcasing 4 biomes + clean left sky margin for UI!
                cam.transform.position = new Vector3(8.8f, 7.6f, 17.5f);
                Vector3 lookTarget = new Vector3(-3.8f, 2.8f, -4.6f);
                cam.transform.rotation = Quaternion.LookRotation((lookTarget - cam.transform.position).normalized, Vector3.up);
                var urpCam = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                urpCam.renderPostProcessing = true;
                urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                EditorUtility.SetDirty(cam.gameObject);
            }

            // 4. Clean old objects (keep Primary Directional Light, MainMenuBackdropCamera, and MainMenuBackdropController)
            var toDestroy = new List<GameObject>();
            MainMenuBackdropController backdropCtrl = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var ctrl = root.GetComponentInChildren<MainMenuBackdropController>(true);
                if (ctrl != null) backdropCtrl = ctrl;
                if (root == sunGo || (cam != null && root == cam.gameObject)) continue;
                if (ctrl != null && root == ctrl.gameObject) continue;
                toDestroy.Add(root);
            }
            foreach (var go in toDestroy)
                UnityEngine.Object.DestroyImmediate(go);

            if (backdropCtrl == null)
            {
                var ctrlGo = new GameObject("MainMenuBackdropController");
                backdropCtrl = ctrlGo.AddComponent<MainMenuBackdropController>();
            }
            for (int i = backdropCtrl.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(backdropCtrl.transform.GetChild(i).gameObject);

            // 5. Cool Opposite Rim Fill Light & URP Volume (ACES + Bloom + SplitToning + Vignette)
            var rimGo = new GameObject("FillLight_CoolSkyRim");
            rimGo.transform.rotation = Quaternion.Euler(28f, -32f, 0f);
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.56f, 0.74f, 1.0f);
            rimLight.intensity = 0.58f;
            rimLight.shadows = LightShadows.None;

            string profPath = $"{HomepageMatFolder}/MainMenu_VolumeProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profPath);
            }
            T GetOrAddVolComp<T>() where T : VolumeComponent
            {
                if (!profile.TryGet<T>(out var comp))
                {
                    comp = profile.Add<T>(true);
                    AssetDatabase.AddObjectToAsset(comp, profile);
                }
                comp.active = true;
                return comp;
            }
            GetOrAddVolComp<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = GetOrAddVolComp<Bloom>();
            bloom.threshold.Override(0.84f);
            bloom.intensity.Override(0.62f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1.0f, 0.91f, 0.74f));
            var ca = GetOrAddVolComp<ColorAdjustments>();
            ca.postExposure.Override(0.14f);
            ca.contrast.Override(12f);
            ca.saturation.Override(14f);
            var st = GetOrAddVolComp<SplitToning>();
            st.shadows.Override(new Color(0.56f, 0.65f, 0.88f));
            st.highlights.Override(new Color(1.0f, 0.88f, 0.66f));
            st.balance.Override(6f);
            var vg = GetOrAddVolComp<Vignette>();
            vg.color.Override(new Color(0.12f, 0.14f, 0.24f));
            vg.intensity.Override(0.16f);
            vg.smoothness.Override(0.45f);
            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("Volume_MainMenu_PostProcess");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;

            Material matSunShaft = AssetDatabase.LoadAssetAtPath<Material>($"{HomepageMatFolder}/Mat_MM_SunShaft.mat");
            Shader beamShader = Shader.Find("PolyAndOlly/Ch3_SunShaftBeam");
            if (matSunShaft == null)
            {
                matSunShaft = new Material(beamShader != null ? beamShader : Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(matSunShaft, $"{HomepageMatFolder}/Mat_MM_SunShaft.mat");
            }
            else if (beamShader != null && matSunShaft.shader != beamShader) matSunShaft.shader = beamShader;
            if (matSunShaft.HasProperty("_BaseColor")) matSunShaft.SetColor("_BaseColor", new Color(1.0f, 0.90f, 0.62f, 0.25f));
            if (matSunShaft.HasProperty("_Strength")) matSunShaft.SetFloat("_Strength", 1.15f);
            if (matSunShaft.HasProperty("_Softness")) matSunShaft.SetFloat("_Softness", 2.2f);
            if (matSunShaft.HasProperty("_NoiseScale")) matSunShaft.SetFloat("_NoiseScale", 2.4f);
            if (matSunShaft.HasProperty("_ScrollSpeed")) matSunShaft.SetFloat("_ScrollSpeed", 0.05f);
            EditorUtility.SetDirty(matSunShaft);

            Material matCloudMist = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawaySkyCitadelKit/Materials/Mat_Ch4Sky_CloudMistVeil.mat");
            Material matCloudWhite = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawaySkyCitadelKit/Materials/Mat_Ch4Sky_CloudWhite.mat")
                ?? GetOrCreateLitMat("Mat_HP_OrigamiCloud", new Color(0.97f, 0.96f, 0.95f), 0.05f);
            Material matSand = GetOrCreateLitMat("Mat_HP_DesertSand", new Color(0.86f, 0.73f, 0.50f), 0.08f);
            Material matSandDark = GetOrCreateLitMat("Mat_HP_SandTerrace", new Color(0.68f, 0.53f, 0.36f), 0.08f);
            Material matPineGreen = GetOrCreateLitMat("Mat_HP_PineGreen", new Color(0.28f, 0.50f, 0.25f), 0.08f);
            Material matSnowCap = GetOrCreateLitMat("Mat_HP_SnowTop", new Color(0.93f, 0.95f, 0.99f), 0.10f);
            Material matIceCliff = GetOrCreateLitMat("Mat_HP_IceCliff", new Color(0.58f, 0.69f, 0.85f), 0.10f);

            var diorama = new GameObject("Homepage_MultiBiome_Diorama");
            diorama.transform.position = Vector3.zero;

            // 7. World Backdrop Vista: Pure Floating Islands Sky + Volumetric Cloud Sea Mist Banks + Light Scattering Sun Shafts
            var vista = new GameObject("Atmosphere_Clouds_And_LightScattering");
            vista.transform.SetParent(diorama.transform, false);

            var cloudList = new List<Transform>();
            if (matCloudMist != null)
            {
                Vector3[] mistPos =
                {
                    new Vector3(-11f, -6.5f, -16f),
                    new Vector3(-1f, -7.2f, -19f),
                    new Vector3(-16f, -4.5f, -24f),
                    new Vector3(-4f, -2.5f, -26f)
                };
                for (int i = 0; i < mistPos.Length; i++)
                {
                    var mist = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    mist.name = $"HP_CloudMistBank_{i + 1:00}";
                    mist.transform.SetParent(vista.transform, false);
                    mist.transform.localPosition = mistPos[i];
                    mist.transform.localRotation = Quaternion.Euler(0f, 15f - i * 10f, 0f);
                    mist.transform.localScale = new Vector3(24f, 8.5f, 1f);
                    var mr = mist.GetComponent<Renderer>();
                    mr.sharedMaterial = matCloudMist;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    UnityEngine.Object.DestroyImmediate(mist.GetComponent<Collider>());
                    cloudList.Add(mist.transform);
                }
            }

            // Volumetric Sun Shafts (Light Scattering beams aligned with Directional Light across Ch4 Citadel, Snow Valley & Poly/Olly!)
            (Vector3 pos, Vector3 scale, Vector3 rot)[] rays =
            {
                (new Vector3(-6.2f, 9.5f, -11.5f), new Vector3(7.2f, 26f, 1f), new Vector3(14f, -16f, -32f)),
                (new Vector3(-1.5f, 7.6f, -10.5f), new Vector3(6.2f, 24f, 1f), new Vector3(14f, -16f, -32f)),
                (new Vector3(-1.8f, 4.4f, 1.6f), new Vector3(4.8f, 16f, 1f), new Vector3(14f, -14f, -28f)),
                (new Vector3(-8.4f, 5.6f, -3.5f), new Vector3(5.6f, 20f, 1f), new Vector3(14f, -18f, -34f)),
            };
            for (int i = 0; i < rays.Length; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = $"HP_SunShaft_Ray_{i + 1:00}";
                q.transform.SetParent(vista.transform, false);
                q.transform.localPosition = rays[i].pos;
                q.transform.localRotation = Quaternion.Euler(rays[i].rot);
                q.transform.localScale = rays[i].scale;
                var mr = q.GetComponent<Renderer>();
                mr.sharedMaterial = matSunShaft;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            }

            // Golden Sun Motes floating in the Light Shafts
            Material matMote = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatFolder}/Mat_VFX_SoftMote.mat");
            if (matMote != null)
            {
                var moteGo = new GameObject("HP_GoldenSunMotes_PS");
                moteGo.transform.SetParent(vista.transform, false);
                moteGo.transform.localPosition = new Vector3(-3.5f, 3.2f, -3.0f);
                var mps = moteGo.AddComponent<ParticleSystem>();
                var mpsr = moteGo.GetComponent<ParticleSystemRenderer>();
                mpsr.sharedMaterial = matMote;
                var mMain = mps.main;
                mMain.loop = true;
                mMain.playOnAwake = true;
                mMain.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6.5f);
                mMain.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                mMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
                mMain.startColor = new Color(1f, 0.92f, 0.65f, 0.72f);
                var mEm = mps.emission;
                mEm.rateOverTime = 24f;
                var mShape = mps.shape;
                mShape.shapeType = ParticleSystemShapeType.Box;
                mShape.scale = new Vector3(13f, 7f, 15f);
                var mNoise = mps.noise;
                mNoise.enabled = true;
                mNoise.strength = 0.28f;
            }

            // 8. FOREGROUND HERO TROPICAL MEADOW ISLAND (Clean J_Island_Hero_L with _Roots disabled -> zero awkward clutter or wall overlap!)
            var greenTier = new GameObject("Tier1_TropicalMeadow_RealKit");
            greenTier.transform.SetParent(diorama.transform, false);

            var meadowBase = SpawnFbx(greenTier.transform, "Assets/TearawayJungleKit/Models/01_Islands/J_Island_Hero_L.fbx", "HP_MeadowIsland_Base",
                new Vector3(-1.4f, 0.0f, 1.6f), new Vector3(0f, -28f, 0f), new Vector3(1.85f, 1.45f, 1.95f));
            HideRootsChildren(meadowBase);

            // Cleanly spaced flora on left & outer rim so path & characters stay 100% unobstructed
            SpawnFbx(greenTier.transform, "Assets/Assets/Models/Chapter4/Ch4_Sunflower_Bloom.fbx", "HP_Sunflower_1",
                new Vector3(1.1f, 0.04f, 2.4f), new Vector3(0f, 145f, 0f), Vector3.one * 0.62f);
            SpawnFbx(greenTier.transform, "Assets/Assets/Models/Chapter4/Ch4_Sunflower_Bloom.fbx", "HP_Sunflower_2",
                new Vector3(0.55f, 0.04f, 2.95f), new Vector3(0f, 160f, 0f), Vector3.one * 0.54f);

            SpawnFbx(greenTier.transform, "Assets/TearawayJungleKit/Models/02_Trees/J_Tree_Broadleaf_01.fbx", "HP_Broadleaf_1",
                new Vector3(1.8f, 0.0f, 0.9f), new Vector3(0f, 28f, 0f), Vector3.one * 0.95f);
            SpawnFbx(greenTier.transform, "Assets/TearawayJungleKit/Models/02_Trees/J_Tree_Broadleaf_02.fbx", "HP_Broadleaf_2",
                new Vector3(-0.2f, 0.0f, -1.4f), new Vector3(0f, -40f, 0f), Vector3.one * 1.05f);

            var lPost = SpawnFbx(greenTier.transform, "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_SkyLantern_Post.fbx", "HP_LanternPost_1",
                new Vector3(-3.3f, 0.0f, 2.2f), new Vector3(0f, -35f, 0f), Vector3.one * 0.42f);
            if (lPost != null)
            {
                var ptObj = new GameObject("HP_Lantern_WarmGlow");
                ptObj.transform.SetParent(lPost.transform, false);
                ptObj.transform.localPosition = new Vector3(0f, 4.1f, 0f);
                var pt = ptObj.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1f, 0.80f, 0.42f);
                pt.intensity = 4.2f;
                pt.range = 6.5f;
            }

            Vector3[] meadowPines = { new Vector3(-3.9f, 0f, 0.2f), new Vector3(1.4f, 0f, -1.1f) };
            for (int i = 0; i < meadowPines.Length; i++)
            {
                var pGo = SpawnFbx(greenTier.transform, "Assets/TearawaySnowKit/Models/Props/Ch2_SnowPine_Tree.fbx", $"HP_MeadowPine_{i}",
                    meadowPines[i], new Vector3(0f, i * 48f, 0f), Vector3.one * 0.32f);
                TintNonTrunkTo(pGo, matPineGreen);
            }

            SpawnFbx(greenTier.transform, "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_GrassTuft_Cluster.fbx", "HP_GrassTuft_1",
                new Vector3(0.2f, 0.02f, 3.8f), new Vector3(0f, 20f, 0f), Vector3.one * 0.55f);
            SpawnFbx(greenTier.transform, "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_SkyShrub_Flowers.fbx", "HP_ShrubFlowers_1",
                new Vector3(-2.6f, 0.02f, 3.4f), new Vector3(0f, -15f, 0f), Vector3.one * 0.48f);
            SpawnFbx(greenTier.transform, "Assets/TearawayJungleKit/Models/03_Stones/J_Stone_Origami_01.fbx", "HP_Rock_1",
                new Vector3(1.4f, 0.02f, 1.9f), new Vector3(0f, 35f, 0f), Vector3.one * 0.85f);

            // 9. POLY & OLLY STANDING NATURALLY ON FOREGROUND MEADOW (clearly separated side-by-side in 3/4 camera!)
            var charsRoot = new GameObject("DisplayCharacters_Idle");
            charsRoot.transform.SetParent(diorama.transform, false);
            Animator polyAnim = SpawnHomepageCharacter("Assets/Assets/Prefabs/Characters/Poly_Player.prefab", "Poly_DisplayIdle",
                new Vector3(-0.75f, 0.05f, 2.15f), 28f, 1.18f, charsRoot.transform);
            Animator ollyAnim = SpawnHomepageCharacter("Assets/Assets/Prefabs/Characters/Olly_Player.prefab", "Olly_DisplayIdle",
                new Vector3(-2.15f, 0.05f, 2.55f), 16f, 1.18f, charsRoot.transform);

            // 10. RIGHT DESERT CANYON ISLAND (Cleanly separated floating tier with J_Island_Tiered_M — ZERO overlap with meadow!)
            var desertTier = new GameObject("Tier2_DesertCanyon_RealKit");
            desertTier.transform.SetParent(diorama.transform, false);
            var desertIsland = SpawnFbx(desertTier.transform, "Assets/TearawayJungleKit/Models/01_Islands/J_Island_Tiered_M.fbx", "HP_DesertIsland_Base",
                new Vector3(-7.9f, 0.55f, 1.6f), new Vector3(0f, 42f, 0f), new Vector3(1.38f, 1.10f, 1.38f));
            HideRootsChildren(desertIsland);
            TintIslandMaterials(desertIsland, matSand, matSandDark);

            SpawnFbx(desertTier.transform, "Assets/TearawayCanyonKit/Models/LivingProps/Ch3_SandStone_StepCluster.fbx", "HP_DesertStepMesa_1",
                new Vector3(-7.5f, 1.35f, 2.0f), new Vector3(0f, -15f, 0f), Vector3.one * 0.55f);
            SpawnFbx(desertTier.transform, "Assets/TearawayCanyonKit/Models/LivingProps/Ch3_DatePalm_Paper.fbx", "HP_DesertPalm",
                new Vector3(-6.7f, 0.60f, 0.3f), new Vector3(0f, 25f, 0f), Vector3.one * 0.42f);
            SpawnFbx(desertTier.transform, "Assets/TearawayCanyonKit/Models/Props/Ch3_SaguaroCactus_Paper.fbx", "HP_Cactus_1",
                new Vector3(-9.3f, 0.60f, 2.6f), new Vector3(0f, 145f, 0f), Vector3.one * 0.42f);
            SpawnFbx(desertTier.transform, "Assets/TearawayCanyonKit/Models/Props/Ch3_SaguaroCactus_Paper.fbx", "HP_Cactus_2",
                new Vector3(-6.8f, 0.60f, 3.0f), new Vector3(0f, 185f, 0f), Vector3.one * 0.34f);
            SpawnFbx(desertTier.transform, "Assets/TearawayCanyonKit/Models/Props/Ch3_RuinedArch_Pillar.fbx", "HP_DesertArch_L",
                new Vector3(-8.8f, 1.45f, 0.8f), new Vector3(0f, 130f, 0f), Vector3.one * 0.42f);
            SpawnFbx(desertTier.transform, "Assets/TearawayCanyonKit/Models/Props/Ch3_SandstoneBoulder.fbx", "HP_DesertBoulder",
                new Vector3(-9.4f, 0.60f, 1.1f), new Vector3(0f, 45f, 0f), Vector3.one * 0.38f);

            // 11. DIAGONAL AUTHORED BRIDGE LINKING MEADOW TO SNOW VALLEY (Ch2)
            SpawnFbx(diorama.transform, "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_NaturalBridge_Segment.fbx", "HP_Bridge_MeadowToSnow",
                new Vector3(-2.9f, 1.05f, -1.7f), new Vector3(13f, -28f, 0f), new Vector3(0.24f, 0.24f, 0.25f));

            // 12. BIOME 3 (CH2): SNOW VALLEY PLATEAU (NO Snow Castle — pure snowy expedition camp, pines & ice crystals!)
            var snowTier = new GameObject("Tier3_Ch2_SnowValley_RealKit");
            snowTier.transform.SetParent(diorama.transform, false);

            var snowIsland = SpawnFbx(snowTier.transform, "Assets/TearawayJungleKit/Models/01_Islands/J_Island_Hero_L.fbx", "HP_SnowValley_Base",
                new Vector3(-4.6f, 1.85f, -4.8f), new Vector3(0f, 18f, 0f), new Vector3(1.85f, 1.30f, 1.75f));
            HideRootsChildren(snowIsland);
            TintIslandMaterials(snowIsland, matSnowCap, matIceCliff);

            // Ch2 Expedition Camp Tent + Origami Snowman + Hearth Pit + Snow Pines + Crystals
            SpawnFbx(snowTier.transform, "Assets/TearawaySnowKit/Models/LivingProps/Ch2_ExpeditionTent_Snow.fbx", "HP_SnowExpeditionTent",
                new Vector3(-5.2f, 1.90f, -5.2f), new Vector3(0f, 145f, 0f), Vector3.one * 0.36f);
            SpawnFbx(snowTier.transform, "Assets/TearawaySnowKit/Models/LivingProps/Ch2_SnowmanGuide_Origami.fbx", "HP_SnowmanGuide",
                new Vector3(-3.4f, 1.90f, -4.0f), new Vector3(0f, 35f, 0f), Vector3.one * 0.44f);
            SpawnFbx(snowTier.transform, "Assets/TearawaySnowKit/Models/Props/Ch2_CrystalStarFlower.fbx", "HP_IceCrystal_1",
                new Vector3(-2.3f, 2.05f, -5.5f), new Vector3(0f, 20f, 0f), Vector3.one * 0.42f);
            SpawnFbx(snowTier.transform, "Assets/TearawaySnowKit/Models/LivingProps/Ch2_FrostCliff_SpireCluster.fbx", "HP_SnowAlpine_Ridge",
                new Vector3(-6.4f, 1.85f, -7.2f), new Vector3(0f, 25f, 0f), Vector3.one * 0.72f);

            Vector3[] snowPines =
            {
                new Vector3(-2.0f, 1.85f, -4.2f),
                new Vector3(-3.1f, 1.85f, -6.5f),
                new Vector3(-6.8f, 1.85f, -4.4f),
                new Vector3(-7.4f, 1.85f, -6.0f),
            };
            for (int i = 0; i < snowPines.Length; i++)
            {
                SpawnFbx(snowTier.transform, "Assets/TearawaySnowKit/Models/Props/Ch2_SnowPine_Tree.fbx", $"HP_SnowPine_{i}",
                    snowPines[i], new Vector3(0f, i * 42f, 0f), Vector3.one * (0.30f + (i % 2) * 0.05f));
            }

            // 13. BIOME 4 (CH4): ROYAL SKY CITADEL KINGDOM (Floating highest island heroically above & behind!)
            var ch4Tier = new GameObject("Tier4_Ch4_RoyalSkyCitadel_RealKit");
            ch4Tier.transform.SetParent(diorama.transform, false);

            // Ascending Sky Bridge from Snow Valley toward Ch4 Royal Citadel
            SpawnFbx(ch4Tier.transform, "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_NaturalBridge_Segment.fbx", "HP_Bridge_SnowToCitadel",
                new Vector3(-5.9f, 2.75f, -8.2f), new Vector3(11f, -24f, 0f), new Vector3(0.24f, 0.24f, 0.24f));

            // Full Authored Chapter 4 Royal Castle Archipelago (scaled & facing front facade toward 3/4 camera so full twin spires fit cleanly!)
            SpawnFbx(ch4Tier.transform, "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_EnterableGrandCastle.fbx", "HP_Ch4_RoyalCitadel_Castle",
                new Vector3(-7.3f, 4.35f, -12.0f), new Vector3(0f, -22f, 0f), Vector3.one * 0.028f);

            // Animated Waving Royal Castle Pennants flanking Citadel towers cleanly inside frame
            var flagList = new List<Transform>();
            Vector3[] flagPos = { new Vector3(-8.8f, 6.7f, -10.8f), new Vector3(-5.7f, 6.7f, -12.1f) };
            for (int i = 0; i < flagPos.Length; i++)
            {
                var fl = SpawnFbx(ch4Tier.transform, "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_CastleSpire_Pennant.fbx", $"HP_CastleFlag_{i}",
                    flagPos[i], new Vector3(0f, 15f + i * 20f, 0f), Vector3.one * 0.24f);
                if (fl != null) flagList.Add(fl.transform);
            }

            // 14. Floating Low-Poly Origami Clouds in Upper Sky
            Vector3[] cloudPositions =
            {
                new Vector3(-2.6f, 10.6f, -13.5f),
                new Vector3(1.2f, 8.6f, -14.8f),
                new Vector3(-11.4f, 10.8f, -14.5f),
            };
            for (int i = 0; i < cloudPositions.Length; i++)
            {
                var cl = SpawnFbx(vista.transform, "Assets/TearawaySkyCitadelKit/Models_V2/Ch4V2_CloudCluster_LowPoly.fbx", $"HP_SkyCloud_{i}",
                    cloudPositions[i], new Vector3(0f, 15f - i * 22f, 0f), Vector3.one * (0.36f - i * 0.04f));
                if (cl != null)
                {
                    foreach (var r in cl.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterial = matCloudWhite;
                        r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    cloudList.Add(cl.transform);
                }
            }

            // 14. Wire all animated & atmosphere references into MainMenuBackdropController
            var ctrlSo = new SerializedObject(backdropCtrl);
            var skyProp = ctrlSo.FindProperty("skyboxMaterial");
            if (skyProp != null) skyProp.objectReferenceValue = skyMat;
            var sunLightProp = ctrlSo.FindProperty("directionalSunLight");
            if (sunLightProp != null) sunLightProp.objectReferenceValue = sunLight;
            var camProp = ctrlSo.FindProperty("backdropCamera");
            if (camProp != null) camProp.objectReferenceValue = cam;
            var polyProp = ctrlSo.FindProperty("polyAnimator");
            if (polyProp != null) polyProp.objectReferenceValue = polyAnim;
            var ollyProp = ctrlSo.FindProperty("ollyAnimator");
            if (ollyProp != null) ollyProp.objectReferenceValue = ollyAnim;
            var cloudsProp = ctrlSo.FindProperty("cloudTransforms");
            if (cloudsProp != null)
            {
                cloudsProp.ClearArray();
                for (int i = 0; i < cloudList.Count; i++)
                {
                    cloudsProp.InsertArrayElementAtIndex(i);
                    cloudsProp.GetArrayElementAtIndex(i).objectReferenceValue = cloudList[i];
                }
            }
            var flagsProp = ctrlSo.FindProperty("flagTransforms");
            if (flagsProp != null)
            {
                flagsProp.ClearArray();
                for (int i = 0; i < flagList.Count; i++)
                {
                    flagsProp.InsertArrayElementAtIndex(i);
                    flagsProp.GetArrayElementAtIndex(i).objectReferenceValue = flagList[i];
                }
            }
            ctrlSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(backdropCtrl);

            EditorSceneManager.MarkSceneDirty(scene);
            return $"Homepage Kit + Skybox + Lighting + Poly/Olly Rebuilt! clouds={cloudList.Count}, flags={flagList.Count}, poly={(polyAnim != null)}, olly={(ollyAnim != null)}";
        }

        private static Animator SpawnHomepageCharacter(string prefabPath, string objName, Vector3 worldPos, float yawDeg, float uniformScale, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[HomepageDiorama] Missing character prefab: {prefabPath}");
                return null;
            }
            var inst = UnityEngine.Object.Instantiate(prefab, worldPos, Quaternion.Euler(0f, yawDeg, 0f), parent);
            inst.name = objName;
            inst.transform.localScale = Vector3.one * uniformScale;

            string[][] stripPasses =
            {
                new[] { "PlayerAudioController", "SecondaryBonePhysics", "PlayerSlam", "OllyTelekinesis", "PolyController", "OllyController", "PlayerInput", "AudioSource" },
                new[] { "CapsuleCollider", "CharacterController", "Rigidbody" }
            };
            foreach (string[] pass in stripPasses)
            {
                foreach (Component comp in inst.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null || comp is Transform) continue;
                    string tn = comp.GetType().Name;
                    for (int i = 0; i < pass.Length; i++)
                    {
                        if (tn == pass[i]) { UnityEngine.Object.DestroyImmediate(comp); break; }
                    }
                }
            }
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = ShadowCastingMode.On;
                smr.receiveShadows = true;
            }
            Animator anim = inst.GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.updateMode = AnimatorUpdateMode.Normal;
            }
            return anim;
        }

        private static GameObject SpawnFbx(Transform parent, string assetPath, string name, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[HomepageDiorama] Missing asset: {assetPath}");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            return go;
        }

        private static void TintNonTrunkTo(GameObject root, Material leafMat)
        {
            if (root == null || leafMat == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("trunk") || n.Contains("bark") || n.Contains("wood")) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].name.ToLowerInvariant().Contains("trunk")) continue;
                    mats[i] = leafMat;
                }
                r.sharedMaterials = mats;
            }
        }

        private static void HideRootsChildren(GameObject root)
        {
            if (root == null) return;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("_Roots", StringComparison.OrdinalIgnoreCase))
                    t.gameObject.SetActive(false);
            }
        }

        private static void TintIslandMaterials(GameObject root, Material topMat, Material rimMat)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (mn.Contains("cardboard") || mn.Contains("cliff") || mn.Contains("dirt") || mn.Contains("rim") || mn.Contains("rock") || mn.Contains("earth"))
                        mats[i] = rimMat;
                    else
                        mats[i] = topMat;
                }
                r.sharedMaterials = mats;
            }
        }

        private static void TintMountain(GameObject root, Material rockMat, Material snowMat)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    mats[i] = (mn.Contains("snow") || mn.Contains("ice") || mn.Contains("white") || mn.Contains("cap")) ? snowMat : rockMat;
                }
                r.sharedMaterials = mats;
            }
        }

        private static Material GetOrCreateLitMat(string name, Color col, float smoothness)
        {
            string path = $"{HomepageMatFolder}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (m == null)
            {
                m = new Material(s);
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void BuildIslandSlab(Transform parent, string name, Vector3 pos, Vector3 scale, Material topMat, Material sideMat)
        {
            var slab = new GameObject(name);
            slab.transform.SetParent(parent, false);
            slab.transform.localPosition = pos;

            var side = GameObject.CreatePrimitive(PrimitiveType.Cube);
            side.name = name + "_Rim";
            side.transform.SetParent(slab.transform, false);
            side.transform.localScale = new Vector3(scale.x, scale.y * 0.85f, scale.z);
            side.transform.localPosition = new Vector3(0f, -scale.y * 0.08f, 0f);
            side.GetComponent<Renderer>().sharedMaterial = sideMat;
            UnityEngine.Object.DestroyImmediate(side.GetComponent<Collider>());

            var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = name + "_Top";
            top.transform.SetParent(slab.transform, false);
            top.transform.localScale = new Vector3(scale.x * 0.99f, scale.y * 0.22f, scale.z * 0.99f);
            top.transform.localPosition = new Vector3(0f, scale.y * 0.41f, 0f);
            top.GetComponent<Renderer>().sharedMaterial = topMat;
            UnityEngine.Object.DestroyImmediate(top.GetComponent<Collider>());
        }

        private static void BuildCobbleRoad(Transform parent, Vector3[] pts, Material stoneMat, Material borderMat)
        {
            var roadRoot = new GameObject("HP_CobbleRoad");
            roadRoot.transform.SetParent(parent, false);
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                int steps = 4;
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    Vector3 p = Vector3.Lerp(a, b, t);
                    Vector3 dir = (b - a).normalized;
                    float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

                    var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"Road_Stone_{i}_{s}";
                    tile.transform.SetParent(roadRoot.transform, false);
                    tile.transform.localPosition = p;
                    tile.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    tile.transform.localScale = new Vector3(1.15f, 0.08f, 0.46f);
                    tile.GetComponent<Renderer>().sharedMaterial = stoneMat;
                    UnityEngine.Object.DestroyImmediate(tile.GetComponent<Collider>());

                    var rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rim.name = $"Road_Trim_{i}_{s}";
                    rim.transform.SetParent(tile.transform, false);
                    rim.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                    rim.transform.localScale = new Vector3(1.06f, 0.6f, 1.06f);
                    rim.GetComponent<Renderer>().sharedMaterial = borderMat;
                    UnityEngine.Object.DestroyImmediate(rim.GetComponent<Collider>());
                }
            }
        }

        private static void BuildSteppedPyramid(Transform parent, Vector3 pos, Material sandMat, Material darkMat)
        {
            var pyr = new GameObject("HP_DesertPyramid");
            pyr.transform.SetParent(parent, false);
            pyr.transform.localPosition = pos;
            float[] widths = { 2.2f, 1.7f, 1.2f, 0.7f, 0.3f };
            float h = 0.28f;
            for (int i = 0; i < widths.Length; i++)
            {
                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = $"PyStep_{i}";
                step.transform.SetParent(pyr.transform, false);
                step.transform.localPosition = new Vector3(0f, i * h + h * 0.5f, 0f);
                step.transform.localScale = new Vector3(widths[i], h, widths[i]);
                step.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? sandMat : darkMat;
                UnityEngine.Object.DestroyImmediate(step.GetComponent<Collider>());
            }
        }

        private static void BuildMushroom(Transform parent, Vector3 pos, float scale, Material capMat, Material stemMat)
        {
            var m = new GameObject("HP_Mushroom");
            m.transform.SetParent(parent, false);
            m.transform.localPosition = pos;
            m.transform.localScale = Vector3.one * scale;

            var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.transform.SetParent(m.transform, false);
            stem.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            stem.transform.localScale = new Vector3(0.45f, 0.3f, 0.45f);
            stem.GetComponent<Renderer>().sharedMaterial = stemMat;
            UnityEngine.Object.DestroyImmediate(stem.GetComponent<Collider>());

            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.transform.SetParent(m.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            cap.transform.localScale = new Vector3(1.1f, 0.58f, 1.1f);
            cap.GetComponent<Renderer>().sharedMaterial = capMat;
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        private static void BuildSnowPeak(Transform parent, Vector3 pos, Vector3 scale, Material rockMat, Material snowMat)
        {
            var peak = new GameObject("HP_MountainPeak");
            peak.transform.SetParent(parent, false);
            peak.transform.localPosition = pos;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(peak.transform, false);
            body.transform.localRotation = Quaternion.Euler(25f, 45f, 25f);
            body.transform.localScale = scale;
            body.GetComponent<Renderer>().sharedMaterial = rockMat;
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.transform.SetParent(peak.transform, false);
            cap.transform.localPosition = new Vector3(0f, scale.y * 0.42f, 0.05f);
            cap.transform.localRotation = Quaternion.Euler(25f, 45f, 25f);
            cap.transform.localScale = scale * 0.42f;
            cap.GetComponent<Renderer>().sharedMaterial = snowMat;
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
        }

        private static GameObject BuildPuffyCloud(Transform parent, string name, Vector3 pos, float scale, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localScale = Vector3.one * scale;
            Vector3[] offsets =
            {
                new Vector3(0f, 0.1f, 0f),
                new Vector3(-0.9f, -0.15f, 0.1f),
                new Vector3(0.95f, -0.12f, 0.05f),
                new Vector3(-0.42f, 0.38f, -0.05f),
                new Vector3(0.45f, 0.34f, -0.05f)
            };
            Vector3[] sizes =
            {
                new Vector3(1.5f, 0.95f, 1.0f),
                new Vector3(1.1f, 0.72f, 0.85f),
                new Vector3(1.15f, 0.75f, 0.85f),
                new Vector3(1.0f, 0.78f, 0.8f),
                new Vector3(0.95f, 0.72f, 0.8f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.name = "Puff_" + i;
                p.transform.SetParent(root.transform, false);
                p.transform.localPosition = offsets[i];
                p.transform.localScale = sizes[i];
                p.GetComponent<Renderer>().sharedMaterial = mat;
                UnityEngine.Object.DestroyImmediate(p.GetComponent<Collider>());
            }
            return root;
        }
    }
}
