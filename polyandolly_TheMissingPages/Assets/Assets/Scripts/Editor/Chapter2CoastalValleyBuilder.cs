#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TMPro;
using Chapter1.AdventureObstacles;
using Chapter1.Common;
using Chapter1.GlassBridge;
using Chapter1.RiverCrossing;
using Chapter1.StudyMonument;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;
using PolyAndOlly.Cameras;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using PolyAndOlly.Puzzle;
using Object = UnityEngine.Object;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder lengkap Chapter 2: Lush Valley & Coastal Plains di SC_Chapter2-Revisi.unity.
    /// - Memasang 100% aset mainland Blender (Env & Modular Props) tanpa pulau melayang.
    /// - Memasang Zona 0 + Adventure Zones 1..4 berkelok-kelok lebih panjang dengan mekanik co-op Chapter 1.
    /// - Mempertahankan 100% Capsule Ride Fase 1, 2, dan 3 Dual Q&A Bangun Ruang dengan track 3D Roller Coaster dinamis.
    /// - Menggunakan karakter Poly & Olly asli yang sama dengan Chapter 1.
    /// </summary>
    public static class Chapter2CoastalValleyBuilder
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        private const string EnvFbxDir = "Assets/TearawayCoastalKit/Models/Environment";
        private const string PropFbxDir = "Assets/TearawayCoastalKit/Models/Props";
        private const string MatDir = "Assets/Materials/Chapter2/CoastalValley";

        private const string PolyPrefabPath = "Assets/Assets/Prefabs/Characters/Poly_Player.prefab";
        private const string OllyPrefabPath = "Assets/Assets/Prefabs/Characters/Olly_Player.prefab";
        private const string SplitScreenPrefabPath = "Assets/Assets/Prefabs/Characters/CoopSplitScreen_System.prefab";
        private const string PauseMenuPrefabPath = "Assets/Assets/Prefabs/UI/PauseMenuCanvas.prefab";
        private const string CapsuleBangunRuangPrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section_BangunRuang.prefab";
        private const string StudyCirclePrefabPath = "Assets/Assets/Prefabs/StudyMonument/PhaseStudyCircle_System.prefab";
        private const string Materi1Path = "Assets/Assets/Prefabs/materi/ch_2/bangunruang_1.jpg";
        private const string Materi2Path = "Assets/Assets/Prefabs/materi/ch_2/bangunruang_2.jpg";

        // Single Source of Truth — Koordinat Unity (Blender X, Blender Z, Blender Y)
        private static readonly Vector3[] Fase1CoasterWaypoints = new[]
        {
            new Vector3(18f, 0.4f, 215f), new Vector3(18f, 0.4f, 234f),
            new Vector3(46f, 9.5f, 285f), new Vector3(-8f, 2.0f, 345f), new Vector3(38f, 14.5f, 415f),
            new Vector3(6f, 3.0f, 485f), new Vector3(30f, 10.0f, 545f),
            new Vector3(20f, 0.4f, 598f), new Vector3(20f, 0.4f, 615f),
        };

        private static readonly Vector3[] Fase2CoasterWaypoints = new[]
        {
            new Vector3(58f, 0.4f, 860f), new Vector3(58f, 0.4f, 880f),
            new Vector3(88f, 15.5f, 932f), new Vector3(26f, -0.6f, 995f), new Vector3(82f, 13.0f, 1062f),
            new Vector3(34f, 2.5f, 1130f), new Vector3(74f, 11.5f, 1195f),
            new Vector3(60f, 0.4f, 1250f), new Vector3(60f, 0.4f, 1270f),
        };

        private static readonly Vector3[] Fase3CenterWaypoints = new[]
        {
            new Vector3(92f, 0.4f, 1510f), new Vector3(92f, 0.4f, 1530f),
            new Vector3(58f, 11.5f, 1595f), new Vector3(122f, 2.5f, 1665f), new Vector3(64f, 19.5f, 1740f),
            new Vector3(116f, 4.0f, 1820f), new Vector3(74f, 15.0f, 1900f), new Vector3(110f, 5.5f, 1975f),
            new Vector3(92f, 1.4f, 2048f), new Vector3(92f, 1.4f, 2070f),
        };

        private static Dictionary<string, Material> _palette;

        [MenuItem("Tools/Poly & Olly/Chapter 2 Coastal Valley/Build Full Winding Mainland & Coaster Scene", priority = 16)]
        public static void BuildFromMenu()
        {
            BuildFullCoastalValleyScene();
        }

        public static void BuildFullCoastalValleyScene()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.Refresh();
            EnsureProjectTags(new[] { "Telekinesable", "SlamButton" });
            _palette = BuildCoastalMaterialPalette();

            // Ekstrak template kapsul, gerbang, dan tombol sebelum membersihkan objek scene lama
            var (templatePodGO, templateGateGO, templateBtnGO, extractedContainer) = ExtractCapsuleRideTemplates();

            CleanupSceneForRebuild();

            // 1. Pasang UI & Pencahayaan Coastal Morning
            SetupCoastalAtmosphereAndLighting();
            Chapter1RevisiBuilder.CreateStudyGuideUICanvas();
            EnsurePauseMenu();

            // 2. Bangun Environment Mainland FBX + Colliders + Pohon/Batu Dekoratif
            var envRoot = new GameObject("Ch2_CoastalValley_Environment");
            BuildEnvironmentMeshes(envRoot.transform);

            // 3. Zona 0: Twin Winding Coves + SkyDrop + Reunion Lighthouse
            var advRoot = new GameObject("Ch2_Adventure_Zones");
            var cp0 = BuildZona0LandingCove(advRoot.transform);

            // 4. Adventure Zone 1: Winding Emerald Peninsula & Wind Corridor
            BuildAdventure1Peninsula(advRoot.transform);

            // 5. Capsule Ride Fase 1 (Coastal Breeze 3D Roller-Coaster)
            var (podFase1, cpFase1Start, cpFase1End) = BuildCapsulePhase1(templatePodGO, templateGateGO, templateBtnGO);

            // 6. Adventure Zone 2: Winding River Rapids, Raft, Spiked Driftwood & Pearl Socket
            BuildAdventure2RiverRapids(advRoot.transform);

            // 7. Capsule Ride Fase 2 (River Skimmer 3D Roller-Coaster)
            var (podFase2, cpFase2Start, cpFase2End) = BuildCapsulePhase2(templatePodGO, templateGateGO, templateBtnGO);

            // 8. Adventure Zone 3: Coastal Limestone Cliffs, Pendulum & Dual-Slam Gorge
            BuildAdventure3LimestoneCliffs(advRoot.transform);

            // 9. Capsule Ride Fase 3 (Twin Sunset Canyon 3D Roller-Coaster Dual Q&A)
            var (pod3A, pod3B, cpFase3Start, cpFase3End) = BuildCapsulePhase3(templatePodGO);

            // 10. Adventure Zone 4: Winding Terracotta Delta -> Border Gate Ch.3
            BuildAdventure4DryingDelta(advRoot.transform);

            // 11. Study Circles (Materi 1 di Fase 1, Materi 2 di Fase 3)
            SetupStudyCircles(cpFase1Start, podFase1, cpFase3Start, pod3A, pod3B);

            // 12. Karakter Asli Chapter 1 (Poly & Olly) + CoopSplitScreen + SkyDropIntro + WaterHazard SafetyKillZone
            var (polyCtrl, ollyCtrl) = SetupCharactersAndSplitScreen(cp0);
            SetupSkyDropAndHazards(advRoot.transform, cp0);

            if (extractedContainer != null) Object.DestroyImmediate(extractedContainer);

            // Hapus sisa template lepas jika masih ada
            var looseTemp = GameObject.Find("__Ch2TemplatesTemp__");
            if (looseTemp != null) Object.DestroyImmediate(looseTemp);

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);

            ValidateBuiltScene(envRoot.transform, polyCtrl, ollyCtrl);
            Debug.Log("<color=#4ADE80><b>[Chapter2CoastalValleyBuilder]</b></color> SELESAI! Scene SC_Chapter2-Revisi siap dimainkan & direvisi!");
        }

        // =========================================================================
        // TEMPLATES & CLEANUP
        // =========================================================================

        private static (GameObject pod, GameObject gate, GameObject btn, GameObject tempHolder) ExtractCapsuleRideTemplates()
        {
            var holder = new GameObject("__Ch2TemplatesTemp__");
            holder.SetActive(false);

            GameObject podTemplate = null;
            GameObject gateTemplate = null;
            GameObject btnTemplate = null;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CapsuleBangunRuangPrefabPath);
            GameObject srcRoot = null;
            bool instantiatedFromPrefab = false;

            if (prefab != null)
            {
                srcRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instantiatedFromPrefab = true;
            }
            else
            {
                srcRoot = GameObject.Find("Capsule_Ride_Section");
            }

            if (srcRoot != null)
            {
                var foundPod = srcRoot.GetComponentInChildren<CapsulePodVehicle>(true);
                if (foundPod != null)
                {
                    podTemplate = Object.Instantiate(foundPod.gameObject, holder.transform);
                    podTemplate.name = "Template_Capsule_Pod";
                }

                var foundGate = srcRoot.GetComponentInChildren<RotatingBarrierGate>(true);
                if (foundGate != null)
                {
                    gateTemplate = Object.Instantiate(foundGate.gameObject, holder.transform);
                    gateTemplate.name = "Template_Barrier_Gate";
                }

                var foundBtn = srcRoot.GetComponentInChildren<ShapePressureButton>(true);
                if (foundBtn != null)
                {
                    btnTemplate = Object.Instantiate(foundBtn.gameObject, holder.transform);
                    btnTemplate.name = "Template_Shape_Button";
                }

                if (instantiatedFromPrefab) Object.DestroyImmediate(srcRoot);
            }

            if (podTemplate == null || gateTemplate == null || btnTemplate == null)
            {
                Debug.LogWarning($"[Chapter2CoastalValleyBuilder] Template check: pod={podTemplate != null}, gate={gateTemplate != null}, btn={btnTemplate != null}");
            }

            return (podTemplate, gateTemplate, btnTemplate, holder);
        }

        private static void CleanupSceneForRebuild()
        {
            string[] toDestroy =
            {
                "Ch2_CoastalValley_Environment",
                "Ch2_Adventure_Zones",
                "Capsule_Ride_Section",
                "Capsule_Ride_Section_Fase2",
                "Capsule_Ride_Section_Fase3",
                "SafetyKillZone",
                "WaterSplashKillTrigger",
                "Checkpoint_0_Start",
                "Study_Island",
                "Walkway_To_StudyIsland",
                "Ground",
                "Ocean_Water",
                "Directional Light",
            };

            foreach (string name in toDestroy)
            {
                var existing = GameObject.Find(name);
                if (existing != null && existing.name != "__Ch2TemplatesTemp__")
                {
                    Object.DestroyImmediate(existing);
                }
            }
        }

        // =========================================================================
        // ENVIRONMENT & MODULAR FBX INSTANTIATION + MATERIAL REMAPPING
        // =========================================================================

        private static void BuildEnvironmentMeshes(Transform parent)
        {
            string[] walkableEnvNames =
            {
                "Ch2_Mainland_ValleyTerrain",
                "Ch2_Zona0_LandingCoveSplit",
                "Ch2_Adventure1_WindingPeninsula",
                "Ch2_Adventure2_WindingRapids",
                "Ch2_Adventure3_WindingCliffs",
                "Ch2_Adventure4_WindingDelta",
            };

            foreach (string envName in walkableEnvNames)
            {
                var go = InstantiateEnvFbx(envName, parent, addMeshCollider: true);
                if (go != null)
                {
                    var b = ComputeWorldBounds(go);
                    Debug.Log($"[COASTAL_ENV] {envName} bounds center={b.center} size={b.size}");
                }
            }

            // Visual water sheet (tidak diberi collider walkable agar pemain tenggelam ke trigger air)
            InstantiateEnvFbx("Ch2_CoastalOcean_And_River", parent, addMeshCollider: false);

            // Visual roller-coaster track decks & grounded pylons
            string[] coasterVisuals =
            {
                "Ch2_Coaster_Fase1", "Ch2_Coaster_Fase1_Pylons",
                "Ch2_Coaster_Fase2", "Ch2_Coaster_Fase2_Pylons",
                "Ch2_Coaster_Fase3_A", "Ch2_Coaster_Fase3_A_Pylons",
                "Ch2_Coaster_Fase3_B", "Ch2_Coaster_Fase3_B_Pylons",
            };
            foreach (string cv in coasterVisuals)
            {
                InstantiateEnvFbx(cv, parent, addMeshCollider: false);
            }

            // Dekorasi Pohon Palm, Oak & Batu Kapur di sepanjang tikungan valley
            var decorHolder = new GameObject("Ch2_Coastal_Vegetation_And_Rocks");
            decorHolder.transform.SetParent(parent, false);

            Vector3[] palmSpots =
            {
                new Vector3(-38f, 0.2f, -96f), new Vector3(38f, 0.2f, -96f),
                new Vector3(-46f, 0.6f, 42f), new Vector3(48f, 1.4f, 108f),
                new Vector3(62f, 0.6f, 694f), new Vector3(44f, 1.4f, 826f),
            };
            for (int i = 0; i < palmSpots.Length; i++)
            {
                InstantiatePropFbx("Ch2_PalmTree", decorHolder.transform, $"Ch2_Palm_{i + 1}", palmSpots[i], Quaternion.Euler(0f, i * 57f, 0f), false);
            }

            Vector3[] oakSpots =
            {
                new Vector3(-16f, 0.4f, 18f), new Vector3(16f, 2.5f, 182f),
                new Vector3(12f, 1.2f, 748f), new Vector3(24f, 4.2f, 1330f),
                new Vector3(96f, 5.5f, 1385f),
            };
            for (int i = 0; i < oakSpots.Length; i++)
            {
                InstantiatePropFbx("Ch2_ValleyOakTree", decorHolder.transform, $"Ch2_Oak_{i + 1}", oakSpots[i], Quaternion.Euler(0f, i * 71f, 0f), false);
            }

            Vector3[] boulderSpots =
            {
                new Vector3(-24f, 0.2f, -18f), new Vector3(24f, 0.2f, -18f),
                new Vector3(72f, 1.2f, 2115f), new Vector3(142f, 1.6f, 2160f),
            };
            for (int i = 0; i < boulderSpots.Length; i++)
            {
                InstantiatePropFbx("Ch2_LimestoneBoulder", decorHolder.transform, $"Ch2_Boulder_{i + 1}", boulderSpots[i], Quaternion.Euler(0f, i * 45f, 0f), true);
            }

            // Arch stasiun visual di pintu masuk/keluar wahana kapsul
            InstantiatePropFbx("Ch2_Coastal_StationDeck", parent, "Ch2_StationA_Arch", new Vector3(18f, 0f, 215f), Quaternion.identity, false);
            InstantiatePropFbx("Ch2_Coastal_StationDeck", parent, "Ch2_StationB1_Arch", new Vector3(20f, 0f, 615f), Quaternion.identity, false);
            InstantiatePropFbx("Ch2_Coastal_StationDeck", parent, "Ch2_StationB2_Arch", new Vector3(58f, 0f, 860f), Quaternion.identity, false);
            InstantiatePropFbx("Ch2_Coastal_StationDeck", parent, "Ch2_StationC1_Arch", new Vector3(60f, 0f, 1270f), Quaternion.identity, false);
            InstantiatePropFbx("Ch2_Coastal_StationDeck", parent, "Ch2_StationC2_Arch", new Vector3(92f, 0f, 1510f), Quaternion.identity, false);
            InstantiatePropFbx("Ch2_Coastal_StationDeck", parent, "Ch2_StationD_Arch", new Vector3(92f, 1.0f, 2070f), Quaternion.identity, false);
        }

        private static GameObject InstantiateEnvFbx(string fbxName, Transform parent, bool addMeshCollider)
        {
            string path = $"{EnvFbxDir}/{fbxName}.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogError($"[Chapter2CoastalValleyBuilder] Missing Environment FBX: {path}");
                return null;
            }
            var go = Object.Instantiate(asset, parent);
            go.name = fbxName;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            RemapCoastalMaterials(go);

            if (addMeshCollider)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = GetOrAdd<MeshCollider>(mf.gameObject);
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                }
            }
            return go;
        }

        private static GameObject InstantiatePropFbx(string fbxName, Transform parent, string instanceName, Vector3 pos, Quaternion rot, bool addCollider)
        {
            string path = $"{PropFbxDir}/{fbxName}.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning($"[Chapter2CoastalValleyBuilder] Missing Prop FBX: {path}");
                return null;
            }
            var go = Object.Instantiate(asset, parent);
            go.name = instanceName;
            go.transform.position = pos;
            go.transform.rotation = rot;
            RemapCoastalMaterials(go);

            if (addCollider)
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = GetOrAdd<MeshCollider>(mf.gameObject);
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = true;
                }
            }
            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static void RemapCoastalMaterials(GameObject root)
        {
            if (root == null || _palette == null) return;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string key = mats[i].name;
                    int dotIdx = key.IndexOf('.');
                    if (dotIdx > 0) key = key.Substring(0, dotIdx);
                    int spIdx = key.IndexOf(' ');
                    if (spIdx > 0) key = key.Substring(0, spIdx);

                    if (_palette.TryGetValue(key, out Material mapped))
                    {
                        mats[i] = mapped;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
            }
        }

        private static Dictionary<string, Material> BuildCoastalMaterialPalette()
        {
            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material GetOrMake(string name, Color col, float smoothness = 0.18f, Color? emission = null, float alpha = 1.0f)
            {
                string path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool isNew = (m == null);
                if (isNew) m = new Material(litShader) { name = name };

                m.color = col;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);

                if (alpha < 0.99f)
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    m.SetInt("_ZWrite", 0);
                    m.renderQueue = (int)RenderQueue.Transparent;
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                else
                {
                    m.SetFloat("_Surface", 0f);
                    m.SetInt("_ZWrite", 1);
                    m.renderQueue = -1;
                    m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }

                if (emission.HasValue && m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                }

                if (isNew) AssetDatabase.CreateAsset(m, path);
                else EditorUtility.SetDirty(m);
                return m;
            }

            return new Dictionary<string, Material>
            {
                ["Mat_Ch2_ValleyGrass"] = GetOrMake("Mat_Ch2_ValleyGrass", new Color(0.24f, 0.72f, 0.22f), 0.14f),
                ["Mat_Ch2_MeadowMoss"] = GetOrMake("Mat_Ch2_MeadowMoss", new Color(0.15f, 0.50f, 0.18f), 0.12f),
                ["Mat_Ch2_BeachSand"] = GetOrMake("Mat_Ch2_BeachSand", new Color(0.95f, 0.82f, 0.54f), 0.10f),
                ["Mat_Ch2_WetSand"] = GetOrMake("Mat_Ch2_WetSand", new Color(0.72f, 0.56f, 0.34f), 0.26f),
                ["Mat_Ch2_Limestone"] = GetOrMake("Mat_Ch2_Limestone", new Color(0.82f, 0.79f, 0.72f), 0.18f),
                ["Mat_Ch2_CliffSlate"] = GetOrMake("Mat_Ch2_CliffSlate", new Color(0.45f, 0.49f, 0.54f), 0.16f),
                ["Mat_Ch2_CoastalWater"] = GetOrMake("Mat_Ch2_CoastalWater", new Color(0.08f, 0.65f, 0.85f, 0.82f), 0.78f, null, 0.82f),
                ["Mat_Ch2_WaterFoam"] = GetOrMake("Mat_Ch2_WaterFoam", new Color(0.95f, 0.99f, 1.0f), 0.35f),
                ["Mat_Ch2_PierWood"] = GetOrMake("Mat_Ch2_PierWood", new Color(0.58f, 0.36f, 0.18f), 0.18f),
                ["Mat_Ch2_DarkTimber"] = GetOrMake("Mat_Ch2_DarkTimber", new Color(0.32f, 0.18f, 0.10f), 0.15f),
                ["Mat_Ch2_Rope"] = GetOrMake("Mat_Ch2_Rope", new Color(0.84f, 0.70f, 0.44f), 0.10f),
                ["Mat_Ch2_BeaconRed"] = GetOrMake("Mat_Ch2_BeaconRed", new Color(0.92f, 0.20f, 0.16f), 0.28f),
                ["Mat_Ch2_BeaconWhite"] = GetOrMake("Mat_Ch2_BeaconWhite", new Color(0.96f, 0.94f, 0.88f), 0.22f),
                ["Mat_Ch2_PearlGold"] = GetOrMake("Mat_Ch2_PearlGold", new Color(1.0f, 0.78f, 0.20f), 0.55f, new Color(1.0f, 0.76f, 0.18f) * 1.4f),
                ["Mat_Ch2_CoralCyan"] = GetOrMake("Mat_Ch2_CoralCyan", new Color(0.12f, 0.88f, 0.94f), 0.55f, new Color(0.12f, 0.88f, 0.95f) * 1.2f),
                ["Mat_Ch2_CoralPink"] = GetOrMake("Mat_Ch2_CoralPink", new Color(0.95f, 0.34f, 0.50f), 0.25f),
                ["Mat_Ch2_PalmLeaf"] = GetOrMake("Mat_Ch2_PalmLeaf", new Color(0.30f, 0.74f, 0.20f), 0.18f),
                ["Mat_Ch2_DryGrass"] = GetOrMake("Mat_Ch2_DryGrass", new Color(0.72f, 0.62f, 0.26f), 0.12f),
                ["Mat_Ch2_AridEarth"] = GetOrMake("Mat_Ch2_AridEarth", new Color(0.76f, 0.48f, 0.26f), 0.12f),
                ["Mat_Ch2_CanyonRock"] = GetOrMake("Mat_Ch2_CanyonRock", new Color(0.58f, 0.28f, 0.18f), 0.16f),
                ["Mat_Ch2_TrackRef"] = GetOrMake("Mat_Ch2_TrackRef", new Color(0.14f, 0.78f, 0.96f, 0.50f), 0.42f, new Color(0.10f, 0.65f, 0.90f) * 0.4f, 0.50f),
            };
        }

        // =========================================================================
        // ZONA 0 + ADVENTURE ZONES 1..4 (WINDING MULTI-TURN GAMEPLAY)
        // =========================================================================

        private static SimpleCheckpoint BuildZona0LandingCove(Transform parent)
        {
            var z0 = new GameObject("Zona0_LandingCoveSplit");
            z0.transform.SetParent(parent, false);

            var cp0 = CreateCheckpoint(z0.transform, "Checkpoint_0_Start", 0,
                new Vector3(0f, 0.5f, -134f), new Vector3(-28f, 0.6f, -134f), new Vector3(28f, 0.6f, -134f));
            // Checkpoint trigger diperlebar agar menyentuh sisi mana pun saat respawn/mulai
            var bc0 = cp0.GetComponent<BoxCollider>();
            if (bc0 != null) bc0.size = new Vector3(72f, 5f, 10f);

            InstantiatePropFbx("Ch2_SkyDrop_ParachuteProp", z0.transform, "Ch2_SkyDrop_Prop_Poly", new Vector3(-28f, 0f, -134f), Quaternion.identity, true);
            InstantiatePropFbx("Ch2_SkyDrop_ParachuteProp", z0.transform, "Ch2_SkyDrop_Prop_Olly", new Vector3(28f, 0f, -134f), Quaternion.identity, true);

            // Mercusuar Reuni & Twin Locking Doors
            var lighthouse = InstantiatePropFbx("Ch2_Reunion_Lighthouse", z0.transform, "Ch2_Reunion_Lighthouse", new Vector3(0f, 0.2f, -10f), Quaternion.identity, false);
            var reunionCtrl = lighthouse.AddComponent<ReunionGateController>();

            var matDoor = _palette["Mat_Ch2_PierWood"];
            var matCrysWait = _palette["Mat_Ch2_BeaconRed"];

            GameObject leftDoor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftDoor.name = "ReunionDoor_Poly";
            leftDoor.transform.SetParent(lighthouse.transform, false);
            leftDoor.transform.localPosition = new Vector3(-2.4f, 2.5f, 0f);
            leftDoor.transform.localScale = new Vector3(4.6f, 4.8f, 0.7f);
            leftDoor.GetComponent<Renderer>().sharedMaterial = matDoor;

            GameObject rightDoor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightDoor.name = "ReunionDoor_Olly";
            rightDoor.transform.SetParent(lighthouse.transform, false);
            rightDoor.transform.localPosition = new Vector3(2.4f, 2.5f, 0f);
            rightDoor.transform.localScale = new Vector3(4.6f, 4.8f, 0.7f);
            rightDoor.GetComponent<Renderer>().sharedMaterial = matDoor;

            var cPoly = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cPoly.name = "Crystal_Poly";
            cPoly.transform.SetParent(lighthouse.transform, false);
            cPoly.transform.localPosition = new Vector3(-4.8f, 6.2f, -1.2f);
            cPoly.transform.localScale = Vector3.one * 0.9f;
            Object.DestroyImmediate(cPoly.GetComponent<Collider>());
            cPoly.GetComponent<Renderer>().sharedMaterial = matCrysWait;

            var cOlly = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cOlly.name = "Crystal_Olly";
            cOlly.transform.SetParent(lighthouse.transform, false);
            cOlly.transform.localPosition = new Vector3(4.8f, 6.2f, -1.2f);
            cOlly.transform.localScale = Vector3.one * 0.9f;
            Object.DestroyImmediate(cOlly.GetComponent<Collider>());
            cOlly.GetComponent<Renderer>().sharedMaterial = matCrysWait;

            var labelObj = new GameObject("Reunion_TMP");
            labelObj.transform.SetParent(lighthouse.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 7.6f, -1.4f);
            var tmp = labelObj.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 4.5f;
            tmp.color = Color.white;

            reunionCtrl.Configure(leftDoor.transform, rightDoor.transform, null, cPoly.GetComponent<Renderer>(), cOlly.GetComponent<Renderer>(), tmp);

            // Tombol Slam di masing-masing teluk agar kedua pemain berkomunikasi sebelum berkumpul
            var btnPoly = CreateSlamButtonActor(z0.transform, "CoveBtn_Poly", new Vector3(-22f, 0.3f, -62f), true);
            UnityEventTools.AddVoidPersistentListener(btnPoly.OnButtonPressed, reunionCtrl.NotifyPolyTutorialComplete);

            var btnOlly = CreateSlamButtonActor(z0.transform, "CoveBtn_Olly", new Vector3(22f, 0.3f, -62f), true);
            UnityEventTools.AddVoidPersistentListener(btnOlly.OnButtonPressed, reunionCtrl.NotifyOllyTutorialComplete);

            return cp0;
        }

        private static void BuildAdventure1Peninsula(Transform parent)
        {
            var a1 = new GameObject("Adventure1_WindingPeninsula");
            a1.transform.SetParent(parent, false);

            CreateCheckpoint(a1.transform, "Checkpoint_1_Adv1", 1, new Vector3(-20f, 0.7f, 22f), new Vector3(-22f, 0.7f, 22f), new Vector3(-18f, 0.7f, 22f));

            // Buoy Trampoline melintasi teluk laguna (-42, 0.6, 49) -> melompat ke (-22, 1.2, 74)
            CreateBouncyPadActor(a1.transform, "Ch2_Buoy_Trampoline", "Adv1_BuoyTrampoline",
                new Vector3(-42f, 0.6f, 49f), Quaternion.Euler(0f, 38f, 0f), 14.5f, 7.2f);

            // Zona Angin Pantai berperiodik (X: -8..+42, Z: 86..96) -> Poly Raksasa lindungi Olly
            var windGO = new GameObject("Adv1_CoastalWindZone");
            windGO.transform.SetParent(a1.transform, false);
            windGO.transform.position = new Vector3(16f, 2.2f, 91f);
            var wBox = windGO.AddComponent<BoxCollider>();
            wBox.isTrigger = true;
            wBox.size = new Vector3(44f, 5.5f, 11f);
            var wind = windGO.AddComponent<PeriodicWindZoneObstacle>();
            wind.LocalWindDirection = Vector3.back;
            wind.AlwaysActive = false;
            wind.WindPushSpeed = 6.8f;

            // Waterwheel Seesaw di Switchback Timur (33, 1.4, 152) melontar ke tebing atas (22, 3.2, 168)
            var seesawGO = InstantiatePropFbx("Ch2_Waterwheel_Seesaw", a1.transform, "Adv1_WaterwheelSeesaw",
                new Vector3(33f, 1.4f, 152f), Quaternion.Euler(0f, -32f, 0f), false);
            var seesaw = seesawGO.AddComponent<WeightSeesawObstacle>();
            var plank = FindChildByPrefix(seesawGO.transform, "Ch2_Waterwheel_Seesaw_Deck");
            if (plank != null)
            {
                var mc = plank.gameObject.AddComponent<BoxCollider>();
                mc.size = new Vector3(11.5f, 0.45f, 2.8f);
                mc.center = new Vector3(0f, 1.48f, 0f);
            }
            var launchPt = new GameObject("LaunchPoint").transform;
            launchPt.SetParent(seesawGO.transform, false);
            launchPt.localPosition = new Vector3(-4.2f, 1.6f, 0f);
            var slamPt = new GameObject("SlamPoint").transform;
            slamPt.SetParent(seesawGO.transform, false);
            slamPt.localPosition = new Vector3(4.2f, 1.6f, 0f);
            var targetPt = new GameObject("LandingTarget").transform;
            targetPt.SetParent(a1.transform, false);
            targetPt.position = new Vector3(22f, 3.6f, 168f);
            seesaw.Configure(plank, launchPt, slamPt, targetPt, null);

            // Coral Wind Geyser menuju Stasiun A
            CreateBouncyPadActor(a1.transform, "Ch2_Coral_WindGeyser", "Adv1_CoralGeyser",
                new Vector3(14f, 2.0f, 188f), Quaternion.Euler(0f, 18f, 0f), 12.0f, 3.5f);
        }

        private static void BuildAdventure2RiverRapids(Transform parent)
        {
            var a2 = new GameObject("Adventure2_WindingRiverRapids");
            a2.transform.SetParent(parent, false);

            // Rakit Co-op melintasi tikungan sungai dari Stasiun B1 (26, -1.7, 636) -> (64, -1.7, 680)
            var raftGO = InstantiatePropFbx("Ch2_River_Raft", a2.transform, "Adv2_CoopRiverRaft",
                new Vector3(26f, -1.7f, 636f), Quaternion.Euler(0f, 42f, 0f), false);
            var raftCol = raftGO.AddComponent<BoxCollider>();
            raftCol.size = new Vector3(4.2f, 1.0f, 5.4f);
            raftCol.center = new Vector3(0f, 0.35f, 0f);
            var raftRb = raftGO.AddComponent<Rigidbody>();
            raftRb.isKinematic = true;
            var raft = raftGO.AddComponent<CoopMovingRaft>();
            raft.Configure(new Vector3(38f, 0f, 44f), 6.5f, null);

            CreateCheckpoint(a2.transform, "Checkpoint_4_Adv2", 4, new Vector3(68f, 0.8f, 686f), new Vector3(66f, 0.8f, 686f), new Vector3(70f, 0.8f, 686f));

            // Rotating Driftwood Log berputar
            CreateRotatingLogActor(a2.transform, "Adv2_DriftwoodLog", new Vector3(61f, 0.8f, 704f), Quaternion.Euler(0f, -24f, 0f));

            // Pearl Orb + Coral Socket Co-op Bridge di celah (-6, 1.2, 762) -> (18, 1.4, 795)
            var orbGO = InstantiatePropFbx("Ch2_Pearl_Orb", a2.transform, "Adv2_PearlOrb", new Vector3(-6f, 1.2f, 760f), Quaternion.identity, false);
            orbGO.tag = "Telekinesable";
            var orbCol = orbGO.AddComponent<SphereCollider>();
            orbCol.radius = 1.05f;
            orbCol.center = new Vector3(0f, 0.95f, 0f);
            orbGO.AddComponent<Rigidbody>();
            var anchor = orbGO.AddComponent<TelekinesisAnchorItem>();

            var sockGO = InstantiatePropFbx("Ch2_Coral_Socket", a2.transform, "Adv2_CoralSocket", new Vector3(4f, 1.2f, 774f), Quaternion.identity, true);
            var snapPt = new GameObject("OrbSnapPoint").transform;
            snapPt.SetParent(sockGO.transform, false);
            snapPt.localPosition = new Vector3(0f, 0.75f, 0f);
            anchor.Configure(snapPt, 2.4f, true, true, true);

            // Jembatan batu terangkat yang menyambung dari (-6, 762) ke (18, 795) ketika Orb masuk Socket
            var gateGO = new GameObject("Adv2_PearlBridgeGate");
            gateGO.transform.SetParent(a2.transform, false);
            gateGO.transform.position = new Vector3(6f, 1.2f, 778f);
            gateGO.transform.rotation = Quaternion.Euler(0f, 36f, 0f);

            var risingBridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            risingBridge.name = "PearlBridge_Deck";
            risingBridge.transform.SetParent(gateGO.transform, false);
            risingBridge.transform.localPosition = new Vector3(0f, -6.0f, 0f); // Tersembunyi di bawah air sampai orb masuk
            risingBridge.transform.localScale = new Vector3(7.2f, 0.7f, 26f);
            risingBridge.GetComponent<Renderer>().sharedMaterial = _palette["Mat_Ch2_Limestone"];

            var cwGate = gateGO.AddComponent<TelekinesisCounterweightGate>();
            cwGate.Configure(risingBridge.transform, anchor, -6.0f, 0.0f);
            UnityEventTools.AddVoidPersistentListener(anchor.OnSnappedEvent, cwGate.LockOpenPermanently);

            // Buoy Trampoline menuju Stasiun B2
            CreateBouncyPadActor(a2.transform, "Ch2_Buoy_Trampoline", "Adv2_BuoyTrampoline",
                new Vector3(47f, 1.4f, 836f), Quaternion.Euler(0f, 25f, 0f), 14.0f, 5.0f);
        }

        private static void BuildAdventure3LimestoneCliffs(Transform parent)
        {
            var a3 = new GameObject("Adventure3_LimestoneCliffs");
            a3.transform.SetParent(parent, false);

            // Coral Wind Geyser melontar ke tebing kapur barat (18, 4.2, 1320)
            CreateBouncyPadActor(a3.transform, "Ch2_Coral_WindGeyser", "Adv3_CoralGeyser",
                new Vector3(44f, 0.6f, 1294f), Quaternion.Euler(0f, -45f, 0f), 16.5f, 7.5f);

            CreateCheckpoint(a3.transform, "Checkpoint_7_Adv3", 7, new Vector3(20f, 4.4f, 1322f), new Vector3(18f, 4.4f, 1322f), new Vector3(22f, 4.4f, 1322f));

            // Pendulum Driftwood berayun di puncak tebing kapur
            var pendGO = InstantiatePropFbx("Ch2_Pendulum_Arch", a3.transform, "Adv3_PendulumArch",
                new Vector3(60f, 5.2f, 1360f), Quaternion.Euler(0f, 48f, 0f), false);
            var swingArm = FindChildByPrefix(pendGO.transform, "Ch2_Pendulum_SwingArm");
            if (swingArm != null)
            {
                swingArm.localPosition = new Vector3(0f, 6.8f, 0f);
                var bobCol = swingArm.gameObject.AddComponent<BoxCollider>();
                bobCol.size = new Vector3(2.4f, 2.2f, 2.4f);
                bobCol.center = new Vector3(0f, -5.0f, 0f);
                var relay = swingArm.gameObject.AddComponent<PendulumBobRelay>();
                var pend = pendGO.AddComponent<SwingingPendulumObstacle>();
                pend.PivotArm = swingArm;
                pend.MaxAngle = 48f;
                pend.SwingSpeed = 2.0f;
                // Offset internal meshes di swingArm relatif ke poros atas
                var soRelay = new SerializedObject(relay);
                soRelay.FindProperty("owner").objectReferenceValue = pend;
                soRelay.ApplyModifiedProperties();
            }

            // Dual-Slam Coastal Beacon menuju teras atas (92, 7.5, 1446)
            var beaconGO = InstantiatePropFbx("Ch2_DualWind_Beacon", a3.transform, "Adv3_DualWindBeacon",
                new Vector3(104f, 5.5f, 1418f), Quaternion.identity, false);
            var btnL = CreateSlamButtonActor(a3.transform, "Adv3_DualBtn_L", new Vector3(99f, 5.5f, 1418f), true);
            var btnR = CreateSlamButtonActor(a3.transform, "Adv3_DualBtn_R", new Vector3(109f, 5.5f, 1418f), true);

            var updraftCol = new GameObject("UpdraftTrigger").AddComponent<BoxCollider>();
            updraftCol.transform.SetParent(beaconGO.transform, false);
            updraftCol.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            updraftCol.size = new Vector3(6f, 11f, 6f);
            updraftCol.isTrigger = true;

            var gen = beaconGO.AddComponent<DualSlamWindGenerator>();
            var blades = FindChildByPrefix(beaconGO.transform, "Ch2_DualWind_Beacon_Blades");
            gen.Configure(btnL, btnR, blades, updraftCol, null, null, 13.5f, new Vector3(-4f, 0f, 9f), 2.0f, 11.0f);
        }

        private static void BuildAdventure4DryingDelta(Transform parent)
        {
            var a4 = new GameObject("Adventure4_DryingDelta");
            a4.transform.SetParent(parent, false);

            CreateCheckpoint(a4.transform, "Checkpoint_10_Delta", 10, new Vector3(92f, 1.3f, 2080f), new Vector3(89f, 1.3f, 2080f), new Vector3(95f, 1.3f, 2080f));

            CreateRotatingLogActor(a4.transform, "Adv4_DriftwoodLog", new Vector3(114f, 1.3f, 2112f), Quaternion.Euler(0f, 42f, 0f));

            CreateBouncyPadActor(a4.transform, "Ch2_Buoy_Trampoline", "Adv4_BuoyTrampoline",
                new Vector3(134f, 1.6f, 2152f), Quaternion.Euler(0f, -52f, 0f), 15.0f, 7.5f);

            // Gerbang Perbatasan Menuju Chapter 3 Canyon (SC_Chapter3-Revisi)
            var borderGate = InstantiatePropFbx("Ch2_BorderGate_ToCh3", a4.transform, "Ch2_BorderGate_ToCh3",
                new Vector3(92f, 2.0f, 2292f), Quaternion.identity, false);
            var portalGO = new GameObject("Portal_To_Chapter3");
            portalGO.transform.SetParent(borderGate.transform, false);
            portalGO.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            var pCol = portalGO.AddComponent<BoxCollider>();
            pCol.isTrigger = true;
            pCol.size = new Vector3(9f, 6f, 3f);
            var trig = portalGO.AddComponent<SceneTransitionTrigger>();
            trig.TargetSceneName = "SC_Chapter3-Revisi";
        }

        // =========================================================================
        // CAPSULE RIDE FASE 1, 2, AND 3 (3D ROLLER-COASTER TRACKS)
        // =========================================================================

        private static (CapsulePodVehicle pod, SimpleCheckpoint cpStart, SimpleCheckpoint cpEnd) BuildCapsulePhase1(
            GameObject templatePod, GameObject templateGate, GameObject templateBtn)
        {
            var root = new GameObject("Capsule_Ride_Section");
            var track = SetupTrack(root.transform, "Curved_Capsule_Track", Fase1CoasterWaypoints, Color.cyan);

            var startPlat = CreateStationPlatform(root.transform, "Start_Station_Platform", new Vector3(18f, 0f, 215f), new Vector3(18f, 0.4f, 18f));
            var endPlat = CreateStationPlatform(root.transform, "End_Station_Platform", new Vector3(20f, 0f, 615f), new Vector3(20f, 0.4f, 18f));

            var cpStart = CreateCheckpoint(startPlat.transform, "Checkpoint_2_Fase1Start", 2, Vector3.zero, new Vector3(-2.5f, 0.4f, -3.5f), new Vector3(2.5f, 0.4f, -3.5f));
            var cpEnd = CreateCheckpoint(endPlat.transform, "Checkpoint_3_Fase1End", 3, Vector3.zero, new Vector3(-2.5f, 0.4f, 0f), new Vector3(2.5f, 0.4f, 0f));

            var shapes = new[] { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung };
            var btnsStart = SetupStationButtons(startPlat.transform, shapes, new[] { new Vector3(-3.2f, 0f, 0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(3.2f, 0f, 0.5f) }, templateBtn);
            var btnsEnd = SetupStationButtons(endPlat.transform, shapes, new[] { new Vector3(-3.2f, 0f, 0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(3.2f, 0f, 0.5f) }, templateBtn);

            float[] gateDists = { 62f, 126f, 190f, 254f, 318f, 382f };
            var rows = SetupCoasterGateRows(root.transform, track, gateDists, templateGate);

            var pod = SpawnPod(root.transform, "Capsule_Pod_1", track, cpStart, templatePod, 1);

            var coop = root.AddComponent<CapsuleRideCoopManager>();
            ConfigureCoopManager(coop, pod, rows, shapes.ToList(),
                new List<BangunRuangType> { BangunRuangType.Kerucut, BangunRuangType.Limas, BangunRuangType.Prisma, BangunRuangType.Bola },
                btnsStart, btnsEnd);

            return (pod, cpStart, cpEnd);
        }

        private static (CapsulePodVehicle pod, SimpleCheckpoint cpStart, SimpleCheckpoint cpEnd) BuildCapsulePhase2(
            GameObject templatePod, GameObject templateGate, GameObject templateBtn)
        {
            var root = new GameObject("Capsule_Ride_Section_Fase2");
            var track = SetupTrack(root.transform, "Curved_Capsule_Track", Fase2CoasterWaypoints, Color.yellow);

            var startPlat = CreateStationPlatform(root.transform, "Start_Station_Platform", new Vector3(58f, 0f, 860f), new Vector3(18f, 0.4f, 18f));
            var endPlat = CreateStationPlatform(root.transform, "End_Station_Platform", new Vector3(60f, 0f, 1270f), new Vector3(20f, 0.4f, 18f));

            var cpStart = CreateCheckpoint(startPlat.transform, "Checkpoint_5_Fase2Start", 5, Vector3.zero, new Vector3(-2.5f, 0.4f, -3.5f), new Vector3(2.5f, 0.4f, -3.5f));
            var cpEnd = CreateCheckpoint(endPlat.transform, "Checkpoint_6_Fase2End", 6, Vector3.zero, new Vector3(-2.5f, 0.4f, 0f), new Vector3(2.5f, 0.4f, 0f));

            var shapes = new[] { BangunRuangType.Bola, BangunRuangType.Kerucut, BangunRuangType.Limas };
            var btnsStart = SetupStationButtons(startPlat.transform, shapes, new[] { new Vector3(-3.0f, 0f, 0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(3.0f, 0f, 0.5f) }, templateBtn);
            var btnsEnd = SetupStationButtons(endPlat.transform, shapes, new[] { new Vector3(-3.0f, 0f, 0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(3.0f, 0f, 0.5f) }, templateBtn);

            float[] gateDists = { 68f, 136f, 204f, 272f, 340f, 408f };
            var rows = SetupCoasterGateRows(root.transform, track, gateDists, templateGate);

            var pod = SpawnPod(root.transform, "Capsule_Pod_1", track, cpStart, templatePod, 1);

            var coop = root.AddComponent<CapsuleRideCoopManager>();
            ConfigureCoopManager(coop, pod, rows, shapes.ToList(),
                new List<BangunRuangType> { BangunRuangType.Kubus, BangunRuangType.Balok, BangunRuangType.Tabung, BangunRuangType.Prisma },
                btnsStart, btnsEnd);

            return (pod, cpStart, cpEnd);
        }

        private static (CapsulePodVehicle podA, CapsulePodVehicle podB, SimpleCheckpoint cpStart, SimpleCheckpoint cpEnd) BuildCapsulePhase3(GameObject templatePod)
        {
            var root = new GameObject("Capsule_Ride_Section_Fase3");

            Vector3[] wpsA = Fase3CenterWaypoints.Select(p => p + new Vector3(-5.5f, 0f, 0f)).ToArray();
            Vector3[] wpsB = Fase3CenterWaypoints.Select(p => p + new Vector3(5.5f, 0f, 0f)).ToArray();

            var trackA = SetupTrack(root.transform, "Track_Fase3_PlayerA", wpsA, Color.cyan);
            var trackB = SetupTrack(root.transform, "Track_Fase3_PlayerB", wpsB, Color.yellow);

            var startPlat = CreateStationPlatform(root.transform, "Fase3_Start_Platform", new Vector3(92f, 0f, 1510f), new Vector3(24f, 0.4f, 18f));
            var finalPlat = CreateStationPlatform(root.transform, "Final_Station_Platform", new Vector3(92f, 1.0f, 2070f), new Vector3(24f, 0.4f, 22f));

            var cpStart = CreateCheckpoint(startPlat.transform, "Checkpoint_8_Fase3Start", 8, Vector3.zero, new Vector3(-3.0f, 0.4f, -3.5f), new Vector3(3.0f, 0.4f, -3.5f));
            var cpEnd = CreateCheckpoint(finalPlat.transform, "Checkpoint_9_Fase3End", 9, new Vector3(0f, 0.4f, 2f), new Vector3(-3.0f, 0.4f, -2f), new Vector3(3.0f, 0.4f, -2f));

            var podA = SpawnPod(root.transform, "Capsule_Pod_Fase3_A", trackA, cpStart, templatePod, 1);
            var podB = SpawnPod(root.transform, "Capsule_Pod_Fase3_B", trackB, cpStart, templatePod, 1);

            LinkPartnerPods(podA, podB);
            LinkPartnerPods(podB, podA);

            float[] qaDists = { 72f, 144f, 216f, 288f, 360f, 432f, 504f, 576f };
            float lenA = Mathf.Max(1f, trackA.TotalLength);
            var qaRows = new List<Fase2RowConfig>();

            for (int r = 0; r < qaDists.Length; r++)
            {
                float t = Mathf.Clamp01(qaDists[r] / lenA);
                bool aQ = (r % 2 == 0);
                var cfg = new Fase2RowConfig { rowName = $"Baris {r + 1}", isPlayerAQuestion = aQ };
                var rowBox = new GameObject($"QA_Baris{r + 1}");
                rowBox.transform.SetParent(root.transform, false);

                if (aQ)
                {
                    var (q0, q1, q2) = BuildQuestionGateRow(rowBox.transform, trackA, t, r + 1, "TrackA", podA);
                    var holo = BuildAnswerPanelGate(rowBox.transform, trackB, t, r + 1, "TrackB", podB);
                    cfg.targetLane0 = q0; cfg.targetLane1 = q1; cfg.targetLane2 = q2;
                    cfg.unifiedAnswerGate = holo; cfg.answerLane0 = holo; cfg.answerLane1 = holo; cfg.answerLane2 = holo;
                }
                else
                {
                    var (q0, q1, q2) = BuildQuestionGateRow(rowBox.transform, trackB, t, r + 1, "TrackB", podB);
                    var holo = BuildAnswerPanelGate(rowBox.transform, trackA, t, r + 1, "TrackA", podA);
                    cfg.targetLane0 = q0; cfg.targetLane1 = q1; cfg.targetLane2 = q2;
                    cfg.unifiedAnswerGate = holo; cfg.answerLane0 = holo; cfg.answerLane1 = holo; cfg.answerLane2 = holo;
                }
                qaRows.Add(cfg);
            }

            var mgrGO = new GameObject("Fase3_QA_Coop_Manager");
            mgrGO.transform.SetParent(root.transform, false);
            var mgr = mgrGO.AddComponent<Fase2QACoopManager>();

            var so = new SerializedObject(mgr);
            so.FindProperty("podPlayerA").objectReferenceValue = podA;
            so.FindProperty("podPlayerB").objectReferenceValue = podB;
            so.FindProperty("stationBCheckpoint").objectReferenceValue = cpStart;
            so.FindProperty("stationCCheckpoint").objectReferenceValue = cpEnd;
            so.FindProperty("autoTransitionOnArrival").boolValue = false; // Lanjutkan ke Adventure Zone 4!

            var rowsProp = so.FindProperty("rows");
            rowsProp.ClearArray();
            for (int i = 0; i < qaRows.Count; i++)
            {
                rowsProp.InsertArrayElementAtIndex(i);
                var el = rowsProp.GetArrayElementAtIndex(i);
                var c = qaRows[i];
                el.FindPropertyRelative("rowName").stringValue = c.rowName;
                el.FindPropertyRelative("isPlayerAQuestion").boolValue = c.isPlayerAQuestion;
                el.FindPropertyRelative("targetLane0").objectReferenceValue = c.targetLane0;
                el.FindPropertyRelative("targetLane1").objectReferenceValue = c.targetLane1;
                el.FindPropertyRelative("targetLane2").objectReferenceValue = c.targetLane2;
                el.FindPropertyRelative("unifiedAnswerGate").objectReferenceValue = c.unifiedAnswerGate;
                el.FindPropertyRelative("answerLane0").objectReferenceValue = c.answerLane0;
                el.FindPropertyRelative("answerLane1").objectReferenceValue = c.answerLane1;
                el.FindPropertyRelative("answerLane2").objectReferenceValue = c.answerLane2;
            }
            so.ApplyModifiedProperties();

            mgr.RandomizeAllRows();
            mgr.WirePodsToAnswerGates();
            mgr.ApplyVanishSettingsToAllGates();

            return (podA, podB, cpStart, cpEnd);
        }

        // =========================================================================
        // HELPERS: STUDY CIRCLES, CHARACTERS, LIGHTING, VALIDATION
        // =========================================================================

        private static void SetupStudyCircles(
            SimpleCheckpoint cpFase1Start, CapsulePodVehicle podFase1,
            SimpleCheckpoint cpFase3Start, CapsulePodVehicle pod3A, CapsulePodVehicle pod3B)
        {
            Sprite s1 = AssetDatabase.LoadAssetAtPath<Sprite>(Materi1Path);
            Sprite s2 = AssetDatabase.LoadAssetAtPath<Sprite>(Materi2Path);

            GameObject studyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StudyCirclePrefabPath);
            if (studyPrefab == null) studyPrefab = Chapter2RevisiStudyAndSinglePodSetup.CreateOrUpdateStudyCirclePrefab();

            AttachStudyCircleToPhase(cpFase1Start.transform.parent, "PhaseStudyCircle_Fase1",
                new Vector3(18f, 0.1f, 211.5f), 0, "Materi_Fase1", "MATERI BANGUN RUANG: KUBUS, BALOK, TABUNG", s1, podFase1);

            AttachStudyCircleToPhase(cpFase3Start.transform.parent, "PhaseStudyCircle_Fase3",
                new Vector3(92f, 0.1f, 1506.5f), 1, "Materi_Fase2", "MATERI BANGUN RUANG: BOLA, KERUCUT, LIMAS", s2, pod3A, pod3B);
        }

        private static void AttachStudyCircleToPhase(
            Transform parent, string name, Vector3 worldPos, int phaseIdx, string id, string title, Sprite sprite,
            params CapsulePodVehicle[] pods)
        {
            var studyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StudyCirclePrefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(studyPrefab, parent);
            go.name = name;
            go.transform.position = worldPos;

            // Perbaiki material StudyCircle pada DiscMesh & GlowRing agar tidak pernah null/pink
            var leftPad = go.transform.Find("CirclePad_Left");
            if (leftPad != null)
            {
                AssignSavedMatToChild(leftPad, "DiscMesh", GetSavedColorMat("Mat_StudyDisc_Poly", new Color(0.06f, 0.28f, 0.36f)));
                var ring = AssignSavedMatToChild(leftPad, "GlowRing", GetSavedColorMat("Mat_StudyRing_Poly", new Color(0.10f, 0.85f, 1.0f), 1.4f));
                var cz = leftPad.GetComponent<CheckpointCircleZone>();
                if (cz != null && ring != null) cz.ConfigureVisual(ring, new Color(0.10f, 0.85f, 1.0f), new Color(0.2f, 1.0f, 0.35f, 1.0f));
            }
            var rightPad = go.transform.Find("CirclePad_Right");
            if (rightPad != null)
            {
                AssignSavedMatToChild(rightPad, "DiscMesh", GetSavedColorMat("Mat_StudyDisc_Olly", new Color(0.36f, 0.22f, 0.06f)));
                var ring = AssignSavedMatToChild(rightPad, "GlowRing", GetSavedColorMat("Mat_StudyRing_Olly", new Color(1.0f, 0.65f, 0.1f), 1.4f));
                var cz = rightPad.GetComponent<CheckpointCircleZone>();
                if (cz != null && ring != null) cz.ConfigureVisual(ring, new Color(1.0f, 0.65f, 0.1f), new Color(0.2f, 1.0f, 0.35f, 1.0f));
            }

            var ctrl = go.GetComponent<PhaseCheckpointGateController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("phaseIndex").intValue = phaseIdx;
            var mp = so.FindProperty("materiFase");
            mp.FindPropertyRelative("idMateri").stringValue = id;
            mp.FindPropertyRelative("judulMateri").stringValue = title;
            mp.FindPropertyRelative("jumlahHalaman").intValue = 1;
            var pages = mp.FindPropertyRelative("gambarHalaman");
            pages.ClearArray();
            if (sprite != null)
            {
                pages.InsertArrayElementAtIndex(0);
                pages.GetArrayElementAtIndex(0).objectReferenceValue = sprite;
            }
            var lp = so.FindProperty("lockedCapsules");
            lp.ClearArray();
            for (int i = 0; i < pods.Length; i++)
            {
                if (pods[i] == null) continue;
                lp.InsertArrayElementAtIndex(i);
                lp.GetArrayElementAtIndex(i).objectReferenceValue = pods[i];
            }
            so.ApplyModifiedProperties();

            int missingSpreads = 0;
            PolyAndOlly.EditorTools.TearawayMateriUnityIntegrator.ApplyChapter2GateMaterial(ctrl, ref missingSpreads);

            foreach (var pod in pods)
            {
                if (pod == null) continue;
                var sp = new SerializedObject(pod);
                sp.FindProperty("requiredStudyGate").objectReferenceValue = ctrl;
                sp.ApplyModifiedProperties();
                pod.SetLocked(true, "Materi Belum Dibaca");
            }
        }

        private static (PolyController poly, OllyController olly) SetupCharactersAndSplitScreen(SimpleCheckpoint startCp)
        {
            GameObject EnsurePlayer(string objName, string prefabPath, Vector3 pos)
            {
                var existing = GameObject.Find(objName);
                if (existing != null) Object.DestroyImmediate(existing);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                var go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : new GameObject(objName);
                go.name = objName;
                go.tag = "Player";
                go.transform.position = pos;
                go.transform.rotation = Quaternion.identity;
                return go;
            }

            var polyGO = EnsurePlayer("Poly", PolyPrefabPath, new Vector3(-28f, 0.5f, -134f));
            var ollyGO = EnsurePlayer("Olly", OllyPrefabPath, new Vector3(28f, 0.5f, -134f));
            var polyCtrl = polyGO.GetComponent<PolyController>();
            var ollyCtrl = ollyGO.GetComponent<OllyController>();

            var splitOld = GameObject.Find("CoopSplitScreen_System");
            if (splitOld != null) Object.DestroyImmediate(splitOld);
            var splitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SplitScreenPrefabPath);
            if (splitPrefab != null)
            {
                var splitGO = (GameObject)PrefabUtility.InstantiatePrefab(splitPrefab);
                splitGO.name = "CoopSplitScreen_System";
                var dss = splitGO.GetComponent<DynamicSplitScreen>();
                if (dss != null)
                {
                    var so = new SerializedObject(dss);
                    so.FindProperty("polyTarget").objectReferenceValue = polyGO.transform;
                    so.FindProperty("ollyTarget").objectReferenceValue = ollyGO.transform;
                    if (polyCtrl != null) so.FindProperty("polyPlayer").objectReferenceValue = polyCtrl;
                    if (ollyCtrl != null) so.FindProperty("ollyPlayer").objectReferenceValue = ollyCtrl;
                    so.ApplyModifiedProperties();
                }

                // Pastikan CameraController pada Poly Camera & Olly Camera terhubung
                foreach (var camCtrl in splitGO.GetComponentsInChildren<CameraController>(true))
                {
                    var soc = new SerializedObject(camCtrl);
                    Transform tgt = camCtrl.gameObject.name.Contains("Olly") ? ollyGO.transform : polyGO.transform;
                    var tp = soc.FindProperty("target");
                    if (tp != null) tp.objectReferenceValue = tgt;
                    soc.ApplyModifiedProperties();
                }
            }

            if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var esGO = new GameObject("EventSystem");
                esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
            if (Object.FindAnyObjectByType<PolyAndOlly.UI.VehicleOperatingHUD>() == null)
            {
                var hudGO = new GameObject("VehicleOperatingHUD");
                hudGO.AddComponent<PolyAndOlly.UI.VehicleOperatingHUD>();
            }

            PlayerRespawnSystem.SetActiveCheckpoint(startCp);
            return (polyCtrl, ollyCtrl);
        }

        private static void SetupSkyDropAndHazards(Transform advRoot, SimpleCheckpoint cp0)
        {
            var skyGO = new GameObject("Ch2_SkyDropIntro_Sequence");
            skyGO.transform.SetParent(advRoot, false);
            var sky = skyGO.AddComponent<SkyDropPodIntro>();
            sky.Configure(cp0, 20.0f, 2.2f);

            var kzGO = new GameObject("SafetyKillZone");
            kzGO.transform.position = new Vector3(55f, -14.0f, 1100f);
            var col = kzGO.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(700f, 10f, 2800f);
            kzGO.AddComponent<WaterHazard>();
        }

        private static void SetupCoastalAtmosphereAndLighting()
        {
            var lightGO = new GameObject("Directional Light");
            lightGO.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.95f, 0.86f);
            light.intensity = 1.65f;
            light.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.82f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.88f, 0.82f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.44f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.75f, 0.90f, 0.98f);
            RenderSettings.fogDensity = 0.00055f;
        }

        private static void EnsurePauseMenu()
        {
            var old = GameObject.Find("PauseMenuCanvas");
            if (old != null) Object.DestroyImmediate(old);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuPrefabPath);
            if (prefab != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = "PauseMenuCanvas";
            }
        }

        // =========================================================================
        // SHARED MODULAR GAMEPLAY BUILDERS
        // =========================================================================

        private static CurvedPathTrack SetupTrack(Transform parent, string name, Vector3[] waypoints, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var track = go.AddComponent<CurvedPathTrack>();
            var so = new SerializedObject(track);
            so.FindProperty("laneOffsetDistance").floatValue = 2.5f;
            so.FindProperty("bakeResolution").intValue = 240;
            so.FindProperty("trackColor").colorValue = col;

            var wpProp = so.FindProperty("waypoints");
            wpProp.ClearArray();
            for (int i = 0; i < waypoints.Length; i++)
            {
                var wp = new GameObject($"Waypoint_{i}").transform;
                wp.SetParent(go.transform, false);
                wp.position = waypoints[i];
                wpProp.InsertArrayElementAtIndex(i);
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wp;
            }
            so.ApplyModifiedProperties();
            track.BakePath();
            track.EnsureVisualTrackLines();
            return track;
        }

        private static GameObject CreateStationPlatform(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var plat = new GameObject(name);
            plat.transform.SetParent(parent, false);
            plat.transform.position = pos;

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Platform_Floor";
            floor.transform.SetParent(plat.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            floor.transform.localScale = scale;
            floor.GetComponent<Renderer>().sharedMaterial = _palette["Mat_Ch2_PierWood"];
            return plat;
        }

        private static SimpleCheckpoint CreateCheckpoint(Transform parent, string name, int index, Vector3 localPos, Vector3 p1Pos, Vector3 p2Pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(12f, 4f, 6f);

            var sp1 = new GameObject("Spawn_P1").transform;
            sp1.SetParent(go.transform, false);
            sp1.position = p1Pos;

            var sp2 = new GameObject("Spawn_P2").transform;
            sp2.SetParent(go.transform, false);
            sp2.position = p2Pos;

            var cp = go.AddComponent<SimpleCheckpoint>();
            var so = new SerializedObject(cp);
            so.FindProperty("checkpointIndex").intValue = index;
            so.FindProperty("spawnPointPlayer1").objectReferenceValue = sp1;
            so.FindProperty("spawnPointPlayer2").objectReferenceValue = sp2;
            so.ApplyModifiedProperties();
            return cp;
        }

        private static CapsulePodVehicle SpawnPod(Transform parent, string name, CurvedPathTrack track, SimpleCheckpoint cp, GameObject templatePod, int lane)
        {
            GameObject go = templatePod != null ? Object.Instantiate(templatePod, parent) : new GameObject(name);
            go.name = name;
            go.SetActive(true);
            var pod = GetOrAdd<CapsulePodVehicle>(go);

            Vector3 startPos = track.GetPointOnTrack(0f, (float)lane, out Vector3 fwd);
            go.transform.position = startPos;
            if (fwd != Vector3.zero) go.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            pod.SetTrack(track);
            var so = new SerializedObject(pod);
            so.FindProperty("track").objectReferenceValue = track;
            so.FindProperty("stationCheckpoint").objectReferenceValue = cp;
            so.FindProperty("initialStartLane").intValue = lane;
            so.FindProperty("allowManualDismount").boolValue = false;
            so.ApplyModifiedProperties();

            pod.InitialStartLane = lane;
            pod.AllowManualDismount = false;
            pod.SetStationAnchor(startPos, go.transform.rotation, 0f);
            RepairPodMaterials(go);
            return pod;
        }

        private static void LinkPartnerPods(CapsulePodVehicle pod, CapsulePodVehicle partner)
        {
            pod.WaitForPartner = true;
            pod.PartnerVehicle = partner;
            var so = new SerializedObject(pod);
            so.FindProperty("waitForPartner").boolValue = true;
            so.FindProperty("partnerVehicle").objectReferenceValue = partner;
            so.ApplyModifiedProperties();
        }

        private static List<ShapePressureButton> SetupStationButtons(
            Transform platform, BangunRuangType[] shapes, Vector3[] positions, GameObject templateBtn)
        {
            var list = new List<ShapePressureButton>();
            for (int i = 0; i < shapes.Length; i++)
            {
                var btnGO = templateBtn != null ? Object.Instantiate(templateBtn, platform) : new GameObject($"Button_{shapes[i]}");
                btnGO.name = $"Button_{shapes[i]}";
                btnGO.SetActive(true);
                btnGO.transform.localPosition = positions[i];
                btnGO.transform.localRotation = Quaternion.identity;

                var btn = GetOrAdd<ShapePressureButton>(btnGO);
                var col = GetOrAdd<BoxCollider>(btnGO);
                col.isTrigger = true;
                col.size = new Vector3(2.5f, 1.8f, 2.5f);

                Color c = BangunRuangMetadata.GetTemplateColor(shapes[i]);
                var so = new SerializedObject(btn);
                so.FindProperty("useBangunRuang").boolValue = true;
                so.FindProperty("bangunRuangType").enumValueIndex = (int)shapes[i];
                so.FindProperty("idleShapeColor").colorValue = c;
                so.FindProperty("allowStepActivation").boolValue = true;
                so.FindProperty("activationMode").enumValueIndex = (int)ButtonActivationMode.StepOrWalk;
                so.ApplyModifiedProperties();

                btn.ShowWorldUI = false;
                btn.RefreshShapeLabel();
                RepairButtonMaterials(btnGO, shapes[i], c);
                list.Add(btn);
            }
            return list;
        }

        private static Material GetSavedColorMat(string matName, Color col, float emissionMult = 0f, float alpha = 1f)
        {
            if (_palette != null && _palette.TryGetValue(matName, out var cached) && cached != null) return cached;
            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
            string path = $"{MatDir}/{matName}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = (m == null);
            if (isNew)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(sh) { name = matName };
            }
            m.color = col;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (alpha < 0.99f)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.renderQueue = (int)RenderQueue.Transparent;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (emissionMult > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", col * emissionMult);
            }
            if (isNew) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            if (_palette != null) _palette[matName] = m;
            return m;
        }

        private static Renderer AssignSavedMatToChild(Transform parent, string childName, Material mat)
        {
            if (parent == null || mat == null) return null;
            var ch = parent.Find(childName);
            if (ch == null) return null;
            var mr = ch.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
            return mr;
        }

        private static void RepairButtonMaterials(GameObject btnGO, BangunRuangType shape, Color col)
        {
            var capMat = GetSavedColorMat($"Mat_Cap_{shape}", col);
            var tileMat = GetSavedColorMat($"Mat_Tile_{shape}", col);
            var baseMat = GetSavedColorMat("Mat_ButtonBase_Dark", new Color(0.14f, 0.16f, 0.19f));

            AssignSavedMatToChild(btnGO.transform, "ButtonCap", capMat);
            AssignSavedMatToChild(btnGO.transform, "Cap", capMat);
            AssignSavedMatToChild(btnGO.transform, "ButtonBase", baseMat);
            AssignSavedMatToChild(btnGO.transform, "Base", baseMat);
            AssignSavedMatToChild(btnGO.transform, "Button_Tile_Floor", tileMat);

            var tile = btnGO.transform.Find("Button_Tile_Floor");
            if (tile != null)
            {
                var label = tile.Find("Tile_Label_TMP");
                var tmp = label != null ? label.GetComponent<TextMeshPro>() : null;
                if (tmp != null) tmp.text = $"<b>{BangunRuangMetadata.GetIndonesianName(shape)}</b>";
            }
        }

        private static void RepairPodMaterials(GameObject podGO)
        {
            var bodyMat = GetSavedColorMat("Mat_Ch2_PodBody", new Color(0.92f, 0.96f, 1.0f));
            var canopyMat = GetSavedColorMat("Mat_Ch2_PodCanopy", new Color(0.20f, 0.85f, 1.0f, 0.45f), 0.35f, 0.45f);
            var trimMat = GetSavedColorMat("Mat_Ch2_PodTrim", new Color(0.15f, 0.25f, 0.42f));
            var thrustMat = GetSavedColorMat("Mat_Ch2_PodThruster", new Color(1.0f, 0.62f, 0.12f), 1.6f);

            foreach (var mr in podGO.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool needsFix = false;
                var mats = mr.sharedMaterials;
                if (mats == null || mats.Length == 0) needsFix = true;
                else
                {
                    foreach (var m in mats)
                    {
                        if (m == null || (m.shader != null && m.shader.name.Contains("Error"))) { needsFix = true; break; }
                    }
                }
                if (!needsFix) continue;

                string n = mr.gameObject.name;
                if (n.Contains("Canopy")) mr.sharedMaterial = canopyMat;
                else if (n.Contains("Thruster")) mr.sharedMaterial = thrustMat;
                else if (n.Contains("Wing") || n.Contains("Base")) mr.sharedMaterial = trimMat;
                else mr.sharedMaterial = bodyMat;
            }
        }

        private static List<GateRowData> SetupCoasterGateRows(
            Transform parent, CurvedPathTrack track, float[] distances, GameObject templateGate)
        {
            var result = new List<GateRowData>();
            float totalLen = Mathf.Max(1f, track.TotalLength);

            for (int r = 0; r < distances.Length; r++)
            {
                float t = Mathf.Clamp01(distances[r] / totalLen);
                var row = new GateRowData { rowName = $"Row {r + 1}" };
                for (int lane = 0; lane < 3; lane++)
                {
                    var gateGO = templateGate != null ? Object.Instantiate(templateGate, parent) : new GameObject($"Gate_Row{r + 1}_Lane{lane}");
                    gateGO.name = $"Gate_Row{r + 1}_Lane{lane}";
                    gateGO.SetActive(true);

                    Vector3 pos = track.GetPointOnTrack(t, lane, out Vector3 fwd);
                    gateGO.transform.position = pos;
                    if (fwd != Vector3.zero) gateGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

                    var gate = GetOrAdd<RotatingBarrierGate>(gateGO);
                    var so = new SerializedObject(gate);
                    so.FindProperty("onLane").intValue = lane;
                    so.FindProperty("useBangunRuang").boolValue = true;
                    so.ApplyModifiedProperties();

                    if (lane == 0) row.lane0Gate = gate;
                    else if (lane == 1) row.lane1Gate = gate;
                    else row.lane2Gate = gate;
                }
                result.Add(row);
            }
            return result;
        }

        private static void ConfigureCoopManager(
            CapsuleRideCoopManager coop, CapsulePodVehicle pod1, List<GateRowData> rows,
            List<BangunRuangType> allowed, List<BangunRuangType> distractors,
            List<ShapePressureButton> t1Btns, List<ShapePressureButton> t2Btns)
        {
            var so = new SerializedObject(coop);
            so.FindProperty("pod1").objectReferenceValue = pod1;
            so.FindProperty("pod2").objectReferenceValue = null;
            so.FindProperty("useRandomizedGateRows").boolValue = true;
            so.FindProperty("useDynamicLists").boolValue = true;

            void SetEnumList(string propName, List<BangunRuangType> items)
            {
                var p = so.FindProperty(propName);
                p.ClearArray();
                for (int i = 0; i < items.Count; i++)
                {
                    p.InsertArrayElementAtIndex(i);
                    p.GetArrayElementAtIndex(i).enumValueIndex = (int)items[i];
                }
            }
            SetEnumList("allowedButtonShapes", allowed);
            SetEnumList("distractorShapes", distractors);

            var rp = so.FindProperty("gateRows");
            rp.ClearArray();
            for (int i = 0; i < rows.Count; i++)
            {
                rp.InsertArrayElementAtIndex(i);
                var e = rp.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("rowName").stringValue = rows[i].rowName;
                e.FindPropertyRelative("lane0Gate").objectReferenceValue = rows[i].lane0Gate;
                e.FindPropertyRelative("lane1Gate").objectReferenceValue = rows[i].lane1Gate;
                e.FindPropertyRelative("lane2Gate").objectReferenceValue = rows[i].lane2Gate;
            }

            void SetBtnList(string propName, List<ShapePressureButton> btns)
            {
                var p = so.FindProperty(propName);
                p.ClearArray();
                for (int i = 0; i < btns.Count; i++)
                {
                    p.InsertArrayElementAtIndex(i);
                    p.GetArrayElementAtIndex(i).objectReferenceValue = btns[i];
                }
            }
            SetBtnList("trip1Buttons", t1Btns);
            SetBtnList("trip2Buttons", t2Btns);
            so.ApplyModifiedProperties();

            coop.ResolveReferences();
            coop.InitializePhase1();
        }

        private static (Fase2TargetGate, Fase2TargetGate, Fase2TargetGate) BuildQuestionGateRow(
            Transform parent, CurvedPathTrack track, float t, int rowIdx, string side, CapsulePodVehicle pod)
        {
            var rowGO = new GameObject($"QuestionGate_Row{rowIdx}_{side}");
            rowGO.transform.SetParent(parent, false);
            Vector3 c = track.GetPointOnTrack(t, 1f, out Vector3 fwd);
            rowGO.transform.position = c;
            rowGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            Fase2TargetGate BuildLane(int lane, BangunRuangType defShape)
            {
                var g = new GameObject($"TargetGate_Lane{lane}");
                g.transform.SetParent(rowGO.transform, false);
                g.transform.position = track.GetPointOnTrack(t, lane, out Vector3 lf) + Vector3.up * 1.6f;
                g.transform.rotation = Quaternion.LookRotation(lf, Vector3.up);
                var box = g.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(2.4f, 2.6f, 2.0f);
                var holder = new GameObject("Model_BangunRuang").transform;
                holder.SetParent(g.transform, false);
                var tg = g.AddComponent<Fase2TargetGate>();
                var so = new SerializedObject(tg);
                so.FindProperty("onLane").intValue = lane;
                so.FindProperty("shapeType").enumValueIndex = (int)defShape;
                so.FindProperty("modelHolder").objectReferenceValue = holder;
                so.FindProperty("approachDistance").floatValue = 18f;
                so.FindProperty("hologramTransitionDuration").floatValue = 0.5f;
                so.FindProperty("targetPod").objectReferenceValue = pod;
                so.ApplyModifiedProperties();
                tg.Configure(defShape, false, lane);
                return tg;
            }
            return (BuildLane(0, BangunRuangType.Kubus), BuildLane(1, BangunRuangType.Bola), BuildLane(2, BangunRuangType.Limas));
        }

        private static Fase2AnswerGate BuildAnswerPanelGate(
            Transform parent, CurvedPathTrack track, float t, int rowIdx, string side, CapsulePodVehicle pod)
        {
            var rowGO = new GameObject($"AnswerGate_Row{rowIdx}_{side}");
            rowGO.transform.SetParent(parent, false);
            Vector3 c = track.GetPointOnTrack(t, 1f, out Vector3 fwd);
            rowGO.transform.position = c;
            rowGO.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);

            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = $"Hologram_AnswerPanel_Row{rowIdx}";
            panel.transform.SetParent(rowGO.transform, false);
            panel.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            panel.transform.localScale = new Vector3(8.4f, 2.8f, 0.08f);
            panel.GetComponent<Collider>().isTrigger = true;
            panel.GetComponent<Renderer>().sharedMaterial = _palette["Mat_Ch2_TrackRef"];

            var txtGO = new GameObject("AnswerText_TMP");
            txtGO.transform.SetParent(panel.transform, false);
            txtGO.transform.localPosition = new Vector3(0f, 0f, -0.55f);
            var tmp = txtGO.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 8f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;

            var ag = panel.AddComponent<Fase2AnswerGate>();
            var so = new SerializedObject(ag);
            so.FindProperty("onLane").intValue = 1;
            so.FindProperty("answerText").objectReferenceValue = tmp;
            so.FindProperty("panelRenderer").objectReferenceValue = panel.GetComponent<Renderer>();
            so.FindProperty("approachDistance").floatValue = 18f;
            so.FindProperty("transitionDuration").floatValue = 0.5f;
            so.FindProperty("targetPod").objectReferenceValue = pod;
            so.ApplyModifiedProperties();
            ag.SetAnswer(BangunRuangType.Kubus, 1);
            return ag;
        }

        private static BouncyPadObstacle CreateBouncyPadActor(
            Transform parent, string fbxName, string objName, Vector3 pos, Quaternion rot, float bounceVel, float fwdBoost)
        {
            var go = InstantiatePropFbx(fbxName, parent, objName, pos, rot, false);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(3.4f, 1.8f, 3.4f);
            col.center = new Vector3(0f, 0.9f, 0f);

            var pad = go.AddComponent<BouncyPadObstacle>();
            pad.NormalBounceVelocity = bounceVel;
            pad.SlamSuperBounceVelocity = bounceVel + 3.5f;
            pad.ForwardBoost = fwdBoost;
            Transform vis = FindChildByPrefix(go.transform, "Ch2_Buoy_Trampoline_Drum");
            if (vis == null) vis = FindChildByPrefix(go.transform, "Ch2_Coral_WindGeyser_Well");
            Transform spr = FindChildByPrefix(go.transform, "Ch2_Buoy_Trampoline_AccordionSpring");
            pad.SetVisual(vis, spr);
            return pad;
        }

        private static Transform FindChildByPrefix(Transform root, string prefix)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                if (t.name == prefix || t.name.StartsWith(prefix + ".") || t.name.StartsWith(prefix + " "))
                    return t;
            }
            return null;
        }

        private static SlamButton CreateSlamButtonActor(Transform parent, string name, Vector3 pos, bool allowStep)
        {
            var go = InstantiatePropFbx("Ch2_SlamButton", parent, name, pos, Quaternion.identity, false);
            go.tag = "SlamButton";
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.4f, 1.4f, 2.4f);
            col.center = new Vector3(0f, 0.6f, 0f);
            var btn = go.AddComponent<SlamButton>();
            btn.AllowStepActivation = allowStep;
            btn.ConfigureBehavior(true, false);
            return btn;
        }

        private static RotatingLogObstacle CreateRotatingLogActor(Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            var go = InstantiatePropFbx("Ch2_Driftwood_Hazard", parent, name, pos, rot, false);
            var col = go.AddComponent<CapsuleCollider>();
            col.direction = 0; // Along X axis
            col.radius = 0.78f;
            col.height = 6.5f;
            col.center = new Vector3(0f, 0.65f, 0f);
            var log = go.AddComponent<RotatingLogObstacle>();
            log.SetVisual(FindChildByPrefix(go.transform, "Ch2_Driftwood_Hazard_Mesh"));
            return log;
        }

        private static Bounds ComputeWorldBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        private static void EnsureProjectTags(string[] tags)
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tp = tm.FindProperty("tags");
            foreach (string tag in tags)
            {
                bool found = false;
                for (int i = 0; i < tp.arraySize; i++)
                {
                    if (tp.GetArrayElementAtIndex(i).stringValue == tag) { found = true; break; }
                }
                if (!found)
                {
                    tp.InsertArrayElementAtIndex(tp.arraySize);
                    tp.GetArrayElementAtIndex(tp.arraySize - 1).stringValue = tag;
                }
            }
            tm.ApplyModifiedProperties();
        }

        private static void ValidateBuiltScene(Transform envRoot, PolyController poly, OllyController olly)
        {
            var tracks = Object.FindObjectsByType<CurvedPathTrack>();
            var pods = Object.FindObjectsByType<CapsulePodVehicle>();
            var checkpoints = Object.FindObjectsByType<SimpleCheckpoint>();

            int coasterMinYDiff = 0;
            foreach (var t in tracks)
            {
                t.BakePath();
                float minY = float.MaxValue, maxY = float.MinValue;
                for (int s = 0; s <= 40; s++)
                {
                    Vector3 pt = t.GetPointOnTrack(s / 40f, 1, out _);
                    if (pt.y < minY) minY = pt.y;
                    if (pt.y > maxY) maxY = pt.y;
                }
                Debug.Log($"[CH2_COASTER_CHECK] Track='{t.name}' len={t.TotalLength:F1}m minY={minY:F2}m maxY={maxY:F2}m");
                if (maxY - minY > 3.0f) coasterMinYDiff++;
            }

            Debug.Log($"[CH2_SCENE_SUMMARY] tracks={tracks.Length} (3DCoasters={coasterMinYDiff}) pods={pods.Length} checkpoints={checkpoints.Length} poly={poly != null} olly={olly != null}");
        }
    }
}
#endif
