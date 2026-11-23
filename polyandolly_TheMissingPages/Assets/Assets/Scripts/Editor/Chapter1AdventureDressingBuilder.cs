#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Membangun jalan lengkung (spline road berbingkai batu) bebas Z-fighting serta menata rumput,
    /// bunga, semak, batu, dan pohon penyeimbang secara terstruktur dan anti-overlap
    /// di seluruh 5 Zona Adventure pada SC_Chapter1-Revisi.unity.
    /// </summary>
    public static class Chapter1AdventureDressingBuilder
    {
        public const string SceneChapter1Path = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        private const string DressingRootName = "Adventure_Dressing_Generated";
        private const string RoadMeshDir = "Assets/Models/Chapter1/AdventureRoads";

        private const string MatRoadCreamPath = "Assets/TearawayJungleKit/Materials/Mat_J_Path_Cream.mat";
        private const string MatRoadCurbPath = "Assets/TearawayJungleKit/Materials/Mat_J_Temple_SandDk.mat";

        private static readonly string[] TreePrefabs =
        {
            "Assets/TearawayJungleKit/Prefabs/02_Trees/J_Tree_Broadleaf_01.prefab",
            "Assets/TearawayJungleKit/Prefabs/02_Trees/J_Tree_Broadleaf_02.prefab",
            "Assets/TearawayJungleKit/Prefabs/02_Trees/J_Tree_CurledPalm_01.prefab",
            "Assets/TearawayJungleKit/Prefabs/02_Trees/J_Tree_CurledPalm_02.prefab",
            "Assets/TearawayJungleKit/Prefabs/02_Trees/J_Tree_Spiral_01.prefab",
            "Assets/TearawayJungleKit/Prefabs/02_Trees/J_Tree_LanternOrb_01.prefab",
        };

        private static readonly string[] RockPrefabs =
        {
            "Assets/TearawayJungleKit/Prefabs/03_Stones/J_Stone_Cluster_01.prefab",
            "Assets/TearawayJungleKit/Prefabs/03_Stones/J_Stone_Origami_01.prefab",
            "Assets/TearawayJungleKit/Prefabs/03_Stones/J_Stone_Origami_02.prefab",
        };

        private static readonly string[] SteppingStonePrefabs =
        {
            "Assets/TearawayJungleKit/Prefabs/03_Stones/J_Stone_Stepping_01.prefab",
            "Assets/TearawayJungleKit/Prefabs/03_Stones/J_Stone_Stepping_02.prefab",
        };

        private static readonly string[] ShrubPrefabs =
        {
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Flora_Shrub_JungleGreen.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Flora_Shrub_Magenta.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Flora_FernCurled_01.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Grass_TurfPatch_01.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Grass_Strips_Tall.prefab",
        };

        private static readonly string[] GrassAccentPrefabs =
        {
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Grass_Strips_S.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Grass_Strips_L.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Flora_FlowerCluster.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Flora_Flower_Coral.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Flora_Flower_Gold.prefab",
            "Assets/TearawayJungleKit/Prefabs/04_Grass_And_Flora/J_Flora_LotusBud_Violet.prefab",
        };

        private struct ExclusionCircle
        {
            public Bounds bounds;
            public Vector2 xz;
            public float y;
            public float radius;
            public string tag;
            public bool useBoxBounds;
        }

        private struct RoadSegmentDef
        {
            public string id;
            public string deckName;
            public float width;
            public Vector3[] waypoints;
        }

        private struct PlacedPropInfo
        {
            public Vector3 pos;
            public float radius;
            public Bounds worldBounds;
            public GameObject go;
            public string category;
        }

        private struct DeckInfo
        {
            public string name;
            public MeshCollider collider;
            public Bounds bounds;
            public float topY;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 1 Adventure/Populate Roads & Flora (Zones 1-5)", priority = 40)]
        public static void BuildAdventureRoadsAndFloraMenu() => BuildAdventureRoadsAndFlora();

        [MenuItem("Tools/Poly & Olly/Chapter 1 Adventure/Clear Generated Roads & Flora", priority = 41)]
        public static void ClearGeneratedDressingMenu()
        {
            GameObject old = GameObject.Find(DressingRootName);
            if (old != null)
            {
                Object.DestroyImmediate(old);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                Debug.Log("[Chapter1AdventureDressingBuilder] Generated Adventure dressing cleared.");
            }
        }

        public static void BuildAdventureRoadsAndFlora()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Chapter1AdventureDressingBuilder] Harap jalankan di Edit Mode.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != SceneChapter1Path && File.Exists(SceneChapter1Path))
            {
                scene = EditorSceneManager.OpenScene(SceneChapter1Path, OpenSceneMode.Single);
            }

            EnsureFolder(RoadMeshDir);

            GameObject oldRoot = GameObject.Find(DressingRootName);
            if (oldRoot != null) Object.DestroyImmediate(oldRoot);

            GameObject root = new GameObject(DressingRootName);
            GameObject roadsParent = new GameObject("Adventure_Roads");
            GameObject steppingParent = new GameObject("Adventure_SteppingStones");
            GameObject treesParent = new GameObject("Adventure_Trees");
            GameObject rocksParent = new GameObject("Adventure_Rocks");
            GameObject floraParent = new GameObject("Adventure_GrassAndFlowers");
            roadsParent.transform.SetParent(root.transform, false);
            steppingParent.transform.SetParent(root.transform, false);
            treesParent.transform.SetParent(root.transform, false);
            rocksParent.transform.SetParent(root.transform, false);
            floraParent.transform.SetParent(root.transform, false);

            Material roadCreamMat = AssetDatabase.LoadAssetAtPath<Material>(MatRoadCreamPath);
            Material roadCurbMat = AssetDatabase.LoadAssetAtPath<Material>(MatRoadCurbPath);

            Dictionary<string, DeckInfo> decks = CollectAdventureGrassDecks();
            List<ExclusionCircle> exclusions = CollectGameplayAndExistingExclusions(decks);

            // 1. Build continuous beveled spline roads across Zones 1..5
            List<Vector3> allRoadCenterSamples = new List<Vector3>();
            List<float> allRoadClearanceRadii = new List<float>();
            List<RoadSegmentDef> roadDefs = BuildRoadDefinitions();
            int builtRoads = 0;

            foreach (RoadSegmentDef def in roadDefs)
            {
                if (!decks.TryGetValue(def.deckName, out DeckInfo deck))
                    continue;

                List<Vector3> curve = SampleCatmullRom(def.waypoints, 0.9f, deck.topY);
                if (curve.Count < 3) continue;

                Mesh roadMesh = CreateBeveledRoadMesh(def.id, curve, def.width, 0.28f, deck.topY);
                string assetPath = $"{RoadMeshDir}/Road_{def.id}.asset";
                SaveOrReplaceMeshAsset(roadMesh, assetPath);
                Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);

                GameObject roadGo = new GameObject($"Road_{def.id}");
                roadGo.transform.SetParent(roadsParent.transform, false);

                MeshFilter mf = roadGo.AddComponent<MeshFilter>();
                mf.sharedMesh = savedMesh;

                MeshRenderer mr = roadGo.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { roadCreamMat, roadCurbMat };
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;

                MeshCollider mc = roadGo.AddComponent<MeshCollider>();
                mc.sharedMesh = savedMesh;
                builtRoads++;

                float clearHalfW = def.width * 0.5f + 0.32f;
                for (int i = 0; i < curve.Count; i++)
                {
                    allRoadCenterSamples.Add(curve[i]);
                    allRoadClearanceRadii.Add(clearHalfW);
                }
            }

            // 2. Place spaced stepping stones on obstacle gap corridors & side branches
            var placedAll = new List<PlacedPropInfo>();
            int placedSteps = PlaceSteppingStoneTrails(steppingParent.transform, decks, exclusions, allRoadCenterSamples, allRoadClearanceRadii, placedAll);

            // 3. Populate Trees, Rock Clusters, Shrubs & Roadside Grass/Flowers with strict non-overlap
            var rng = new System.Random(20261123);
            Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>();
            Dictionary<string, float> prefabMinY = new Dictionary<string, float>();
            Dictionary<string, float> prefabRadius = new Dictionary<string, float>();

            int treeCount = 0;
            int rockCount = 0;
            int shrubCount = 0;
            int grassFlowerCount = 0;

            // A) Roadside bordering grass, flowers & accent pebbles along every road curve
            foreach (RoadSegmentDef def in roadDefs)
            {
                if (!decks.TryGetValue(def.deckName, out DeckInfo deck))
                    continue;

                List<Vector3> curve = SampleCatmullRom(def.waypoints, 1.35f, deck.topY);
                float roadEdgeOffset = def.width * 0.5f + 0.34f;

                for (int i = 1; i < curve.Count - 1; i++)
                {
                    Vector3 prev = curve[i - 1];
                    Vector3 next = curve[i + 1];
                    Vector3 tangent = (next - prev).normalized;
                    Vector3 right = new Vector3(tangent.z, 0f, -tangent.x);

                    for (int sideSign = -1; sideSign <= 1; sideSign += 2)
                    {
                        // Leave natural breathing gaps (~26% open, ~74% lush grass/flower/shrub border)
                        if (rng.NextDouble() < 0.26) continue;

                        float lateral = roadEdgeOffset + 0.26f + (float)rng.NextDouble() * 0.65f;
                        Vector3 candXZ = curve[i] + right * (sideSign * lateral);
                        string chosenPath = (rng.NextDouble() < 0.30)
                            ? ShrubPrefabs[rng.Next(ShrubPrefabs.Length)]
                            : GrassAccentPrefabs[rng.Next(GrassAccentPrefabs.Length)];

                        if (TryPlacePropOnDeck(chosenPath, "RoadsideFlora", floraParent.transform, deck, candXZ,
                            (float)rng.NextDouble() * 360f, 0.92f + (float)rng.NextDouble() * 0.40f,
                            0.38f, exclusions, allRoadCenterSamples, allRoadClearanceRadii, placedAll,
                            prefabCache, prefabMinY, prefabRadius, true, out PlacedPropInfo info))
                        {
                            placedAll.Add(info);
                            if (chosenPath.Contains("Shrub") || chosenPath.Contains("Fern") || chosenPath.Contains("Turf") || chosenPath.Contains("Tall")) shrubCount++;
                            else grassFlowerCount++;
                        }
                    }
                }
            }

            // B) Deck perimeter & inner pocket balanced Trees + Rock Anchors + Ground Meadow Clusters
            foreach (DeckInfo deck in decks.Values)
            {
                float areaX = deck.bounds.size.x;
                float areaZ = deck.bounds.size.z;
                float area = areaX * areaZ;

                // Small bounce islands (< 95 m^2) stay light with edge tufts & 0 big trees blocking jumps
                bool allowBigTrees = area >= 150f && !deck.name.Contains("UpdraftApron");
                int targetTrees = allowBigTrees ? Mathf.Clamp(Mathf.RoundToInt(area / 150f), 1, 5) : 0;
                int targetRocks = area >= 110f ? Mathf.Clamp(Mathf.RoundToInt(area / 100f), 1, 7) : (area >= 60f ? 1 : 0);
                int targetMeadowTufts = Mathf.Clamp(Mathf.RoundToInt(area / 15f), 4, 28);

                // Place perimeter-biased Trees
                for (int attempt = 0; attempt < targetTrees * 18 && targetTrees > 0; attempt++)
                {
                    Vector3 cand = SampleBiasedDeckPoint(deck, rng, perimeterBias: true, margin: 1.35f);
                    string pPath = TreePrefabs[rng.Next(TreePrefabs.Length)];
                    float scale = 0.90f + (float)rng.NextDouble() * 0.28f;

                    if (TryPlacePropOnDeck(pPath, "Tree", treesParent.transform, deck, cand,
                        (float)rng.NextDouble() * 360f, scale, 1.25f, exclusions,
                        allRoadCenterSamples, allRoadClearanceRadii, placedAll,
                        prefabCache, prefabMinY, prefabRadius, false, out PlacedPropInfo treeInfo))
                    {
                        placedAll.Add(treeInfo);
                        treeCount++;
                        targetTrees--;

                        // Add 1 small rock or shrub near base of new tree with safe non-overlap offset
                        if (rng.NextDouble() < 0.72)
                        {
                            float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                            float dist = treeInfo.radius + 0.85f;
                            Vector3 subPos = treeInfo.pos + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                            string subPath = (rng.NextDouble() < 0.55)
                                ? RockPrefabs[rng.Next(RockPrefabs.Length)]
                                : ShrubPrefabs[rng.Next(ShrubPrefabs.Length)];
                            if (TryPlacePropOnDeck(subPath, "TreeAccent", subPath.Contains("Stone") ? rocksParent.transform : floraParent.transform,
                                deck, subPos, (float)rng.NextDouble() * 360f, 0.80f + (float)rng.NextDouble() * 0.25f,
                                0.70f, exclusions, allRoadCenterSamples, allRoadClearanceRadii, placedAll,
                                prefabCache, prefabMinY, prefabRadius, true, out PlacedPropInfo accentInfo))
                            {
                                placedAll.Add(accentInfo);
                                if (subPath.Contains("Stone")) rockCount++; else shrubCount++;
                            }
                        }
                    }
                }

                // Place balanced Boulders / Stone Clusters along edges & open outer corners
                for (int attempt = 0; attempt < targetRocks * 16 && targetRocks > 0; attempt++)
                {
                    Vector3 cand = SampleBiasedDeckPoint(deck, rng, perimeterBias: rng.NextDouble() < 0.75, margin: 0.95f);
                    string rPath = RockPrefabs[rng.Next(RockPrefabs.Length)];
                    float scale = 0.82f + (float)rng.NextDouble() * 0.35f;

                    if (TryPlacePropOnDeck(rPath, "Rock", rocksParent.transform, deck, cand,
                        (float)rng.NextDouble() * 360f, scale, 0.80f, exclusions,
                        allRoadCenterSamples, allRoadClearanceRadii, placedAll,
                        prefabCache, prefabMinY, prefabRadius, false, out PlacedPropInfo rockInfo))
                    {
                        placedAll.Add(rockInfo);
                        rockCount++;
                        targetRocks--;
                    }
                }

                // Place open-meadow grass tufts, ferns & flowers so vast lawns feel naturally alive
                for (int attempt = 0; attempt < targetMeadowTufts * 12 && targetMeadowTufts > 0; attempt++)
                {
                    Vector3 cand = SampleBiasedDeckPoint(deck, rng, perimeterBias: false, margin: 0.55f);
                    bool pickShrub = rng.NextDouble() < 0.25;
                    string fPath = pickShrub
                        ? ShrubPrefabs[rng.Next(ShrubPrefabs.Length)]
                        : GrassAccentPrefabs[rng.Next(GrassAccentPrefabs.Length)];
                    float scale = 0.82f + (float)rng.NextDouble() * 0.38f;

                    if (TryPlacePropOnDeck(fPath, "MeadowFlora", floraParent.transform, deck, cand,
                        (float)rng.NextDouble() * 360f, scale, 0.45f, exclusions,
                        allRoadCenterSamples, allRoadClearanceRadii, placedAll,
                        prefabCache, prefabMinY, prefabRadius, true, out PlacedPropInfo floraInfo))
                    {
                        placedAll.Add(floraInfo);
                        if (pickShrub) shrubCount++; else grassFlowerCount++;
                        targetMeadowTufts--;
                    }
                }
            }

            // Refresh Spirit Lanterns & Dreamy FX so lanterns respect new roads and trees cleanly
            if (GameObject.Find("DreamyAtmosphere_FX") != null)
            {
                Chapter1DreamyAtmosphereBuilder.ApplyDreamyAtmosphere(DreamyMoodPreset.SunsetTwilight);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"<color=#9BF6FF><b>[Chapter1AdventureDressingBuilder]</b></color> Selesai! Roads={builtRoads} | SteppingStones={placedSteps} | Trees=+{treeCount} | Rocks=+{rockCount} | Shrubs=+{shrubCount} | Grass/Flowers=+{grassFlowerCount} (0% overlap & 0 Z-fighting).");
        }

        private static List<RoadSegmentDef> BuildRoadDefinitions()
        {
            return new List<RoadSegmentDef>
            {
                // Zone 1: Awakening Woods
                new RoadSegmentDef
                {
                    id = "Z1_1A_ReunionMeadow",
                    deckName = "Z1_Isl_1A_ReunionMeadow_GrassDeck",
                    width = 3.1f,
                    waypoints = new[]
                    {
                        new Vector3(-25.0f, 0f, 3.2f),
                        new Vector3(-25.2f, 0f, 9.5f),
                        new Vector3(-22.8f, 0f, 16.5f),
                        new Vector3(-21.2f, 0f, 23.8f),
                        new Vector3(-22.5f, 0f, 29.8f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z1_1B_OrbSanctuary_West",
                    deckName = "Z1_Isl_1B_OrbSanctuary_GrassDeck",
                    width = 2.9f,
                    waypoints = new[]
                    {
                        new Vector3(-22.5f, 0f, 44.3f),
                        new Vector3(-21.2f, 0f, 48.2f),
                        new Vector3(-16.0f, 0f, 49.5f),
                        new Vector3(-9.5f,  0f, 49.5f),
                        new Vector3(-5.0f,  0f, 49.5f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z1_1C_Bridge1Approach",
                    deckName = "Z1_Isl_1C_Bridge1Approach_GrassDeck",
                    width = 3.0f,
                    waypoints = new[]
                    {
                        new Vector3(24.4f, 0f, 49.5f),
                        new Vector3(28.5f, 0f, 51.6f),
                        new Vector3(33.2f, 0f, 55.8f),
                        new Vector3(35.0f, 0f, 62.6f),
                    }
                },

                // Zone 2: Pendulum Gorge
                new RoadSegmentDef
                {
                    id = "Z2_2A_ArrivalEast",
                    deckName = "Z2_Isl_2A_ArrivalEast_GrassDeck",
                    width = 3.0f,
                    waypoints = new[]
                    {
                        new Vector3(35.0f, 0f, 125.6f),
                        new Vector3(34.2f, 0f, 130.8f),
                        new Vector3(30.0f, 0f, 135.0f),
                        new Vector3(23.6f, 0f, 136.1f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z2_2B_PendulumCauseway",
                    deckName = "Z2_Isl_2B_PendulumCauseway_GrassDeck",
                    width = 2.2f,
                    waypoints = new[]
                    {
                        new Vector3(3.0f,   0f, 138.0f),
                        new Vector3(-7.0f,  0f, 138.0f),
                        new Vector3(-18.0f, 0f, 138.0f),
                        new Vector3(-29.8f, 0f, 138.0f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z2_2C_SeesawLower",
                    deckName = "Z2_Isl_2C_SeesawLower_GrassDeck",
                    width = 2.9f,
                    waypoints = new[]
                    {
                        new Vector3(-38.6f, 0f, 138.2f),
                        new Vector3(-43.8f, 0f, 141.5f),
                        new Vector3(-45.5f, 0f, 146.5f),
                        new Vector3(-46.8f, 0f, 152.2f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z2_2E_Phase2Approach",
                    deckName = "Z2_Isl_2E_Phase2Approach_GrassDeck",
                    width = 2.8f,
                    waypoints = new[]
                    {
                        new Vector3(-45.0f, 10.0f, 187.5f),
                        new Vector3(-45.0f, 10.0f, 193.2f),
                    }
                },

                // Zone 3: Steppe Cliffs
                new RoadSegmentDef
                {
                    id = "Z3_3A_ArrivalWest",
                    deckName = "Z3_Isl_3A_ArrivalWest_GrassDeck",
                    width = 2.8f,
                    waypoints = new[]
                    {
                        new Vector3(-45.0f, 10.0f, 255.0f),
                        new Vector3(-43.8f, 10.0f, 259.5f),
                        new Vector3(-40.6f, 10.0f, 261.0f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z3_3E_SequencePlateau",
                    deckName = "Z3_Isl_3E_SequencePlateau_GrassDeck",
                    width = 2.5f,
                    waypoints = new[]
                    {
                        new Vector3(-7.2f, 20.0f, 270.2f),
                        new Vector3(-4.2f, 20.0f, 272.2f),
                        new Vector3(3.5f,  20.0f, 272.2f),
                        new Vector3(11.6f, 20.0f, 273.0f),
                        new Vector3(15.2f, 20.0f, 278.5f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z3_3F_HighCliff",
                    deckName = "Z3_Isl_3F_HighCliff_GrassDeck",
                    width = 3.0f,
                    waypoints = new[]
                    {
                        new Vector3(26.0f, 25.0f, 279.5f),
                        new Vector3(33.5f, 25.0f, 283.5f),
                        new Vector3(40.2f, 25.0f, 291.5f),
                        new Vector3(45.5f, 25.0f, 298.8f),
                        new Vector3(49.2f, 25.0f, 303.4f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z3_3G_Phase3Approach_South",
                    deckName = "Z3_Isl_3G_Phase3Approach_GrassDeck",
                    width = 2.9f,
                    waypoints = new[]
                    {
                        new Vector3(49.5f, 25.0f, 311.2f),
                        new Vector3(49.5f, 25.0f, 318.0f),
                        new Vector3(49.5f, 25.0f, 325.2f),
                    }
                },

                // Zone 4: Wind Canyon
                new RoadSegmentDef
                {
                    id = "Z4_4A_EastBarrelHub",
                    deckName = "Z4_Isl_4A_EastBarrelHub_GrassDeck",
                    width = 3.0f,
                    waypoints = new[]
                    {
                        new Vector3(48.0f, 25.0f, 395.2f),
                        new Vector3(45.5f, 25.0f, 400.5f),
                        new Vector3(39.0f, 25.0f, 405.5f),
                        new Vector3(32.2f, 25.0f, 405.95f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z4_4B_WestWindHub",
                    deckName = "Z4_Isl_4B_WestWindHub_GrassDeck",
                    width = 2.7f,
                    waypoints = new[]
                    {
                        new Vector3(-13.2f, 25.0f, 406.0f),
                        new Vector3(-17.5f, 25.0f, 409.5f),
                        new Vector3(-22.0f, 25.0f, 414.2f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z4_4D_FanGeneratorDeck",
                    deckName = "Z4_Isl_4D_FanGeneratorDeck_GrassDeck",
                    width = 2.6f,
                    waypoints = new[]
                    {
                        new Vector3(-50.0f, 28.0f, 449.2f),
                        new Vector3(-50.0f, 28.0f, 454.5f),
                    }
                },

                // Zone 5: Origami Climax
                new RoadSegmentDef
                {
                    id = "Z5_5A_ArrivalWest",
                    deckName = "Z5_Isl_5A_ArrivalWest_GrassDeck",
                    width = 2.8f,
                    waypoints = new[]
                    {
                        new Vector3(-50.0f, 40.0f, 524.5f),
                        new Vector3(-47.8f, 40.0f, 529.0f),
                        new Vector3(-44.6f, 40.0f, 529.5f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z5_5C_MainFinale_North",
                    deckName = "Z5_Isl_5C_MainFinaleDeck_GrassDeck",
                    width = 3.0f,
                    waypoints = new[]
                    {
                        new Vector3(-5.8f, 45.0f, 529.2f),
                        new Vector3(-1.5f, 45.0f, 532.0f),
                        new Vector3(0.0f,  45.0f, 537.5f),
                    }
                },
                new RoadSegmentDef
                {
                    id = "Z5_5F_VictoryPlaza",
                    deckName = "Z5_Isl_5F_VictoryPlaza_GrassDeck",
                    width = 3.2f,
                    waypoints = new[]
                    {
                        new Vector3(0.0f, 45.0f, 578.5f),
                        new Vector3(0.0f, 45.0f, 584.5f),
                    }
                }
            };
        }

        private static int PlaceSteppingStoneTrails(
            Transform parent,
            Dictionary<string, DeckInfo> decks,
            List<ExclusionCircle> exclusions,
            List<Vector3> roadCenters,
            List<float> roadRadii,
            List<PlacedPropInfo> placedAll)
        {
            int count = 0;
            // Carefully spaced non-overlapping stepping stones bridging obstacle pockets cleanly
            var trails = new (string deckName, Vector3[] pts)[]
            {
                // Z1_1B: Guide safely past SlideWall_1 (Z=52.1) & SlideWall_2 (Z=49.39) -> Bridge 1
                ("Z1_Isl_1B_OrbSanctuary_GrassDeck", new[]
                {
                    new Vector3(0.6f,  0f, 47.4f),
                    new Vector3(3.5f,  0f, 47.3f),
                    new Vector3(6.4f,  0f, 47.4f),
                    new Vector3(9.6f,  0f, 45.6f),
                    new Vector3(12.8f, 0f, 48.2f),
                }),
                // Z1_1A side spur toward Coop Symbol Plates so plates feel connected cleanly
                ("Z1_Isl_1A_ReunionMeadow_GrassDeck", new[]
                {
                    new Vector3(-24.2f, 0f, 25.0f),
                    new Vector3(-26.2f, 0f, 26.2f),
                }),
                // Z2_2D Upper Cliff landing -> BouncePillow
                ("Z2_Isl_2D_UpperCliff_GrassDeck", new[]
                {
                    new Vector3(-47.0f, 6f, 171.2f),
                    new Vector3(-46.2f, 6f, 173.6f),
                    new Vector3(-45.4f, 6f, 175.8f),
                }),
                // Z5_5C Slide Gate corridor safe weave
                ("Z5_Isl_5C_MainFinaleDeck_GrassDeck", new[]
                {
                    new Vector3(-2.4f, 45f, 544.0f),
                    new Vector3(0.4f,  45f, 550.0f),
                    new Vector3(-1.4f, 45f, 554.8f),
                })
            };

            var cache = new Dictionary<string, GameObject>();
            var minYs = new Dictionary<string, float>();
            var radii = new Dictionary<string, float>();

            for (int t = 0; t < trails.Length; t++)
            {
                if (!decks.TryGetValue(trails[t].deckName, out DeckInfo deck)) continue;
                for (int i = 0; i < trails[t].pts.Length; i++)
                {
                    string stepPath = SteppingStonePrefabs[(t + i) % SteppingStonePrefabs.Length];
                    if (TryPlacePropOnDeck(stepPath, "SteppingStone", parent, deck, trails[t].pts[i],
                        (i * 18f) - 10f, 0.92f, 0.35f, exclusions, roadCenters, roadRadii, placedAll,
                        cache, minYs, radii, true, out PlacedPropInfo info))
                    {
                        placedAll.Add(info);
                        count++;
                    }
                }
            }

            return count;
        }

        private static Dictionary<string, DeckInfo> CollectAdventureGrassDecks()
        {
            var dict = new Dictionary<string, DeckInfo>();
            foreach (MeshCollider mc in Object.FindObjectsByType<MeshCollider>())
            {
                if (mc == null || !mc.name.EndsWith("_GrassDeck")) continue;
                MeshRenderer mr = mc.GetComponent<MeshRenderer>();
                Bounds b = mr != null ? mr.bounds : mc.bounds;
                dict[mc.name] = new DeckInfo
                {
                    name = mc.name,
                    collider = mc,
                    bounds = b,
                    topY = b.max.y
                };
            }
            return dict;
        }

        private static List<ExclusionCircle> CollectGameplayAndExistingExclusions(Dictionary<string, DeckInfo> decks)
        {
            var list = new List<ExclusionCircle>();

            // 1. Protect all existing zone props/structures (trees, rocks, gates, flow obstacles)
            string[] zoneRoots =
            {
                "Zone_Adventure_01_AwakeningWoods",
                "Zone_Adventure_02_PendulumGorge",
                "Zone_Adventure_03_SteppeCliffs",
                "Zone_Adventure_04_WindCanyon",
                "Zone_Adventure_05_OrigamiClimax"
            };

            foreach (string zn in zoneRoots)
            {
                GameObject z = GameObject.Find(zn);
                if (z == null) continue;

                foreach (Renderer r in z.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    string n = r.name;
                    if (n.EndsWith("_GrassDeck") || n.Contains("Cliff") || n.Contains("Skirt") || n.Contains("Bridge")) continue;

                    Bounds b = r.bounds;
                    float rad = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 0.45f, 4.5f);
                    list.Add(new ExclusionCircle
                    {
                        bounds = b,
                        xz = new Vector2(b.center.x, b.center.z),
                        y = b.center.y,
                        radius = rad + 0.35f,
                        tag = n,
                        useBoxBounds = true
                    });
                }

                // Protect empty transforms representing checkpoints, spawns, banners & triggers
                foreach (Transform t in z.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name;
                    if (n.StartsWith("Spawn_") || n.StartsWith("Checkpoint_") || n.Contains("Trigger") || n.Contains("Socket") || n.Contains("Landing"))
                    {
                        list.Add(new ExclusionCircle
                        {
                            xz = new Vector2(t.position.x, t.position.z),
                            y = t.position.y,
                            radius = 2.4f,
                            tag = n
                        });
                    }
                }
            }

            // 2. Also ensure DreamyAtmosphere_FX lantern placements don't overlap
            GameObject fx = GameObject.Find("DreamyAtmosphere_FX");
            if (fx != null)
            {
                foreach (Transform t in fx.transform)
                {
                    if (t.name.StartsWith("DreamySpiritLantern_"))
                    {
                        list.Add(new ExclusionCircle
                        {
                            xz = new Vector2(t.position.x, t.position.z),
                            y = t.position.y,
                            radius = 1.0f,
                            tag = t.name
                        });
                    }
                }
            }

            return list;
        }

        private static bool TryPlacePropOnDeck(
            string prefabPath,
            string tagPrefix,
            Transform parent,
            DeckInfo deck,
            Vector3 desiredXZ,
            float yawDeg,
            float scale,
            float marginFromCliff,
            List<ExclusionCircle> exclusions,
            List<Vector3> roadCenters,
            List<float> roadRadii,
            List<PlacedPropInfo> placedAll,
            Dictionary<string, GameObject> prefabCache,
            Dictionary<string, float> prefabMinY,
            Dictionary<string, float> prefabRadius,
            bool isSmallFloraOrStep,
            out PlacedPropInfo resultInfo)
        {
            resultInfo = default;
            if (!prefabCache.TryGetValue(prefabPath, out GameObject prefab))
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                prefabCache[prefabPath] = prefab;
                if (prefab != null)
                {
                    Bounds b = ComputePrefabLocalBounds(prefab);
                    prefabMinY[prefabPath] = b.min.y;
                    prefabRadius[prefabPath] = Mathf.Max(0.28f, Mathf.Max(b.extents.x, b.extents.z));
                }
            }
            if (prefab == null) return false;

            float radius = prefabRadius[prefabPath] * scale;
            float safeMargin = Mathf.Max(marginFromCliff, radius * 0.65f);

            // 1. Inside deck horizontal bounds
            if (desiredXZ.x < deck.bounds.min.x + safeMargin || desiredXZ.x > deck.bounds.max.x - safeMargin ||
                desiredXZ.z < deck.bounds.min.z + safeMargin || desiredXZ.z > deck.bounds.max.z - safeMargin)
                return false;

            // 2. Vertical raycast strictly onto this exact GrassDeck collider (proves valid top surface)
            Ray ray = new Ray(new Vector3(desiredXZ.x, deck.topY + 2.5f, desiredXZ.z), Vector3.down);
            if (!deck.collider.Raycast(ray, out RaycastHit hit, 5.0f))
                return false;
            if (Mathf.Abs(hit.point.y - deck.topY) > 0.25f)
                return false;

            Vector2 pos2 = new Vector2(hit.point.x, hit.point.z);

            // 3. Road clearance check (skipped ONLY for stepping stones intentionally placed on trails)
            if (tagPrefix != "SteppingStone")
            {
                for (int i = 0; i < roadCenters.Count; i++)
                {
                    if (Mathf.Abs(roadCenters[i].y - deck.topY) > 1.5f) continue;
                    float dx = pos2.x - roadCenters[i].x;
                    float dz = pos2.y - roadCenters[i].z;
                    float minClear = roadRadii[i] + radius + (isSmallFloraOrStep ? 0.08f : 0.40f);
                    if (dx * dx + dz * dz < minClear * minClear) return false;
                }
            }

            // 4. Gameplay & Existing scene objects exclusion check
            foreach (ExclusionCircle ex in exclusions)
            {
                if (Mathf.Abs(ex.y - deck.topY) > 4.0f) continue;
                float pad = isSmallFloraOrStep ? 0.12f : 0.35f;
                if (ex.useBoxBounds)
                {
                    if (pos2.x + radius + pad > ex.bounds.min.x && pos2.x - radius - pad < ex.bounds.max.x &&
                        pos2.y + radius + pad > ex.bounds.min.z && pos2.y - radius - pad < ex.bounds.max.z)
                        return false;
                }
                else
                {
                    float minDist = ex.radius + radius + pad;
                    if ((pos2 - ex.xz).sqrMagnitude < minDist * minDist)
                        return false;
                }
            }

            // 5. Strict non-overlap against every newly placed prop
            foreach (PlacedPropInfo other in placedAll)
            {
                if (Mathf.Abs(other.pos.y - deck.topY) > 2.5f) continue;
                float dx = pos2.x - other.pos.x;
                float dz = pos2.y - other.pos.z;
                float padding = (tagPrefix == "Tree" || other.category == "Tree") ? 0.55f : 0.25f;
                float minDist = radius + other.radius + padding;
                if (dx * dx + dz * dz < minDist * minDist)
                    return false;
            }

            // Instantiate & ground flush
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance == null) return false;

            instance.name = $"{tagPrefix}_{prefab.name}_{placedAll.Count + 1}";
            instance.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            instance.transform.localScale = Vector3.one * scale;

            // Ground flush: rocks & stepping stones sit proud/seated; flora rests flush without coplanar clipping
            float sink = prefabPath.Contains("Stepping") ? -0.006f : (prefabPath.Contains("Stone") ? 0.025f : 0.010f);
            float localMinY = prefabMinY[prefabPath] * scale;
            Vector3 worldPos = new Vector3(hit.point.x, hit.point.y - localMinY - sink, hit.point.z);
            instance.transform.position = worldPos;

            // Strict world AABB non-overlap verification for solid props (Tree / Rock / SteppingStone)
            Bounds instBounds = new Bounds(worldPos, Vector3.one * (radius * 2f));
            Renderer[] rends = instance.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                instBounds = rends[0].bounds;
                for (int rIdx = 1; rIdx < rends.Length; rIdx++) instBounds.Encapsulate(rends[rIdx].bounds);
            }

            bool isSolidCheck = tagPrefix == "Tree" || tagPrefix == "Rock" || prefabPath.Contains("Stone");
            if (isSolidCheck)
            {
                foreach (PlacedPropInfo other in placedAll)
                {
                    bool otherSolid = other.category == "Tree" || other.category == "Rock" || other.go.name.Contains("Stone");
                    if (!otherSolid || Mathf.Abs(other.pos.y - deck.topY) > 3.5f) continue;
                    Bounds b = other.worldBounds;
                    if (instBounds.min.x < b.max.x + 0.05f && instBounds.max.x > b.min.x - 0.05f &&
                        instBounds.min.z < b.max.z + 0.05f && instBounds.max.z > b.min.z - 0.05f)
                    {
                        Object.DestroyImmediate(instance);
                        return false;
                    }
                }
            }

            // Ensure non-stepping decorative props never add obstacle colliders on gameplay decks
            if (tagPrefix != "SteppingStone" && tagPrefix != "Rock")
            {
                foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(col);
                }
            }

            resultInfo = new PlacedPropInfo
            {
                pos = worldPos,
                radius = radius,
                worldBounds = instBounds,
                go = instance,
                category = tagPrefix
            };
            return true;
        }

        private static Bounds ComputePrefabLocalBounds(GameObject prefab)
        {
            Bounds b = new Bounds();
            bool hasB = false;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 c = mf.transform.localPosition + Vector3.Scale(mb.center, mf.transform.localScale);
                Vector3 s = Vector3.Scale(mb.size, mf.transform.localScale);
                Bounds tb = new Bounds(c, s);
                if (!hasB) { b = tb; hasB = true; }
                else b.Encapsulate(tb);
            }
            return hasB ? b : new Bounds(Vector3.zero, Vector3.one);
        }

        private static Vector3 SampleBiasedDeckPoint(DeckInfo deck, System.Random rng, bool perimeterBias, float margin)
        {
            float minX = deck.bounds.min.x + margin;
            float maxX = deck.bounds.max.x - margin;
            float minZ = deck.bounds.min.z + margin;
            float maxZ = deck.bounds.max.z - margin;
            if (minX >= maxX) minX = maxX = deck.bounds.center.x;
            if (minZ >= maxZ) minZ = maxZ = deck.bounds.center.z;

            float x = minX + (float)rng.NextDouble() * (maxX - minX);
            float z = minZ + (float)rng.NextDouble() * (maxZ - minZ);

            if (perimeterBias)
            {
                int edge = rng.Next(4);
                float band = 1.8f + (float)rng.NextDouble() * 2.2f;
                if (edge == 0) x = Mathf.Min(maxX, minX + (float)rng.NextDouble() * band);
                else if (edge == 1) x = Mathf.Max(minX, maxX - (float)rng.NextDouble() * band);
                else if (edge == 2) z = Mathf.Min(maxZ, minZ + (float)rng.NextDouble() * band);
                else z = Mathf.Max(minZ, maxZ - (float)rng.NextDouble() * band);
            }
            return new Vector3(x, deck.topY, z);
        }

        private static List<Vector3> SampleCatmullRom(Vector3[] pts, float stepMeters, float fixedY)
        {
            var result = new List<Vector3>();
            if (pts == null || pts.Length < 2) return result;

            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 p0 = i == 0 ? pts[0] : pts[i - 1];
                Vector3 p1 = pts[i];
                Vector3 p2 = pts[i + 1];
                Vector3 p3 = (i + 2 < pts.Length) ? pts[i + 2] : pts[pts.Length - 1];

                float segLen = Vector3.Distance(p1, p2);
                int steps = Mathf.Max(2, Mathf.CeilToInt(segLen / stepMeters));

                for (int s = (i == 0 ? 0 : 1); s <= steps; s++)
                {
                    float t = s / (float)steps;
                    float t2 = t * t;
                    float t3 = t2 * t;
                    Vector3 pos = 0.5f * (
                        (2f * p1) +
                        (-p0 + p2) * t +
                        (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                        (-p0 + 3f * p1 - 3f * p2 + p3) * t3
                    );
                    pos.y = fixedY;
                    result.Add(pos);
                }
            }
            return result;
        }

        /// <summary>
        /// Membangun single-mesh beveled ribbon dengan 2 submesh (0 = Cream Road, 1 = Stone Curb Edges).
        /// Seluruh bidang atas terangkat +0.028m di atas rumput & sisi tepi turun menembus rumput (-0.006m)
        /// sehingga 0% coplanar overlap & 0% Z-fighting.
        /// </summary>
        private static Mesh CreateBeveledRoadMesh(string roadId, List<Vector3> curve, float width, float curbWidth, float topY)
        {
            int n = curve.Count;
            float[] cumDist = new float[n];
            for (int i = 1; i < n; i++)
            {
                cumDist[i] = cumDist[i - 1] + Vector3.Distance(curve[i - 1], curve[i]);
            }
            float totalLen = Mathf.Max(0.01f, cumDist[n - 1]);

            // 6 profile vertices per ring:
            // 0: Left Outer Skirt (topY - 0.006)
            // 1: Left Curb Crest  (topY + 0.042 * taper)
            // 2: Left Road Edge   (topY + 0.028 * taper)
            // 3: Right Road Edge  (topY + 0.028 * taper)
            // 4: Right Curb Crest (topY + 0.042 * taper)
            // 5: Right Outer Skirt(topY - 0.006)
            int stride = 6;
            Vector3[] verts = new Vector3[n * stride];
            Vector2[] uvs = new Vector2[n * stride];

            for (int i = 0; i < n; i++)
            {
                Vector3 fwd;
                if (i == 0) fwd = (curve[1] - curve[0]).normalized;
                else if (i == n - 1) fwd = (curve[n - 1] - curve[n - 2]).normalized;
                else fwd = (curve[i + 1] - curve[i - 1]).normalized;

                Vector3 right = new Vector3(fwd.z, 0f, -fwd.x).normalized;

                float distFromStart = cumDist[i];
                float distFromEnd = totalLen - cumDist[i];
                float taperStart = Mathf.SmoothStep(0.18f, 1.0f, Mathf.Clamp01(distFromStart / 0.70f));
                float taperEnd = Mathf.SmoothStep(0.18f, 1.0f, Mathf.Clamp01(distFromEnd / 0.70f));
                float taper = Mathf.Min(taperStart, taperEnd);

                // Subtle organic stone path width undulation
                float halfW = width * 0.5f * (1f + 0.06f * Mathf.Sin(cumDist[i] * 0.55f));
                float yRoad = topY + 0.028f * taper;
                float yCurb = topY + 0.040f * taper;
                float yBase = topY - 0.006f;

                int b = i * stride;
                verts[b + 0] = curve[i] - right * (halfW + curbWidth); verts[b + 0].y = yBase;
                verts[b + 1] = curve[i] - right * (halfW + 0.09f);     verts[b + 1].y = yCurb;
                verts[b + 2] = curve[i] - right * halfW;               verts[b + 2].y = yRoad;
                verts[b + 3] = curve[i] + right * halfW;               verts[b + 3].y = yRoad;
                verts[b + 4] = curve[i] + right * (halfW + 0.09f);     verts[b + 4].y = yCurb;
                verts[b + 5] = curve[i] + right * (halfW + curbWidth); verts[b + 5].y = yBase;

                float vCoord = cumDist[i] * 0.35f;
                uvs[b + 0] = new Vector2(0.0f, vCoord);
                uvs[b + 1] = new Vector2(0.12f, vCoord);
                uvs[b + 2] = new Vector2(0.18f, vCoord);
                uvs[b + 3] = new Vector2(0.82f, vCoord);
                uvs[b + 4] = new Vector2(0.88f, vCoord);
                uvs[b + 5] = new Vector2(1.0f, vCoord);
            }

            List<int> roadTris = new List<int>((n - 1) * 6);
            List<int> curbTris = new List<int>((n - 1) * 24 + 24);

            for (int i = 0; i < n - 1; i++)
            {
                int a = i * stride;
                int b = (i + 1) * stride;

                // Submesh 0: Road Top (2 -> 3)
                AddQuad(roadTris, a + 2, b + 2, b + 3, a + 3);

                // Submesh 1: Left Curb Slope & Top, Right Curb Top & Slope
                AddQuad(curbTris, a + 0, b + 0, b + 1, a + 1);
                AddQuad(curbTris, a + 1, b + 1, b + 2, a + 2);
                AddQuad(curbTris, a + 3, b + 3, b + 4, a + 4);
                AddQuad(curbTris, a + 4, b + 4, b + 5, a + 5);
            }

            // Cap start & end tips down gently to topY - 0.006f
            // (already smoothly tapered via taper=0.18 -> end faces sealed neatly by vertex extrusion)
            Mesh mesh = new Mesh();
            mesh.name = $"Road_{roadId}";
            mesh.subMeshCount = 2;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.SetTriangles(roadTris, 0);
            mesh.SetTriangles(curbTris, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddQuad(List<int> tris, int i0, int i1, int i2, int i3)
        {
            tris.Add(i0); tris.Add(i1); tris.Add(i2);
            tris.Add(i0); tris.Add(i2); tris.Add(i3);
        }

        private static void SaveOrReplaceMeshAsset(Mesh mesh, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
#endif
