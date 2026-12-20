#if UNITY_EDITOR
using System.Collections.Generic;
using Chapter1.Common;
using Chapter3.AdventureObstacles;
using Chapter3.NetBuild;
using Chapter3.NetFolding;
using PolyAndOlly.Audio;
using PolyAndOlly.ChapterFlow;
using PolyAndOlly.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    public static class Chapter3Round1PolishTool
    {
        private const string Ch3ScenePath = "Assets/Scenes/SC_Chapter3-Revisi.unity";
        private const string EnvFbxDir = "Assets/TearawayCanyonKit/Models/Environment";
        private const string MonFbxDir = "Assets/TearawayCanyonKit/Models/Monuments";
        private const string Ch3PortalFbxPath = "Assets/Prefabs/ChapterFlow/Meshes/Ch3_Portal_AridCanyon.fbx";

        private static readonly string[] WalkableEnvChunks =
        {
            "Ch3_Terrain_Z0", "Ch3_Arena_Fase1", "Ch3_Terrain_Adv1",
            "Ch3_Arena_Fase2", "Ch3_Terrain_Adv2", "Ch3_Arena_Fase3", "Ch3_Terrain_Adv3"
        };

        private static readonly string[] NetMatPaths =
        {
            "Assets/Assets/Materials/Mat_Tile_Balok.mat",
            "Assets/Assets/Materials/Mat_Tile_Kubus.mat",
            "Assets/Assets/Materials/Mat_Tile_Tabung.mat",
            "Assets/Assets/Materials/Mat_Tile_Kerucut.mat",
            "Assets/Assets/Materials/Mat_Tile_Limas.mat",
            "Assets/Materials/Chapter3/Mat_Prism_Roof.mat"
        };

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/Polish Pass A (Non-FBX: Nets, Quicksand, NPC, Colliders, Portals)", priority = 30)]
        public static string ApplyNonBlenderPolishMenu()
        {
            var sc = EditorSceneManager.GetActiveScene();
            if (!sc.IsValid() || sc.path != Ch3ScenePath)
                sc = EditorSceneManager.OpenScene(Ch3ScenePath, OpenSceneMode.Single);

            int edgeMats = ApplyNetPaperEdgeShader();
            int qsCount = ConfigureQuicksandDelay(0.75f);
            int snappedSlots = SnapFase1And2BlocksTouching();
            int npcCount = InstallExpandedMrKalkulatorNpcs();
            int addedCols = AddMissingPropColliders();
            int cleanedPortals = CleanupStaleDuplicatePortalsAndSetSinglePlayer();

            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(sc);

            string msg = $"[Ch3PolishA] EdgeMats={edgeMats}, Quicksand={qsCount}, SnappedSlots={snappedSlots}, NPCs={npcCount}, PropCols={addedCols}, CleanedPortals={cleanedPortals}";
            Debug.Log($"<color=#34D399>{msg}</color>");
            return msg;
        }

        private static Dictionary<string, Material> _cachedPalette;
        private static Dictionary<string, Material> GetPalette()
        {
            if (_cachedPalette == null) _cachedPalette = Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette();
            return _cachedPalette;
        }

        public static string StepB1a_InitRoots()
        {
            _cachedPalette = Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette();
            foreach (var oldRoot in new[] { "Ch3_AridCanyon_World", "Ch3_Terrain", "Ch3_Environment" })
            {
                var go = GameObject.Find(oldRoot);
                if (go != null) Object.DestroyImmediate(go);
            }
            new GameObject("Ch3_Terrain");
            new GameObject("Ch3_Environment");
            return "[B1a] Roots initialized";
        }

        public static string StepB1b_MountTerrainChunk(int idx)
        {
            if (idx < 0 || idx >= WalkableEnvChunks.Length) return "Invalid idx";
            var terrainRoot = GameObject.Find("Ch3_Terrain") ?? new GameObject("Ch3_Terrain");
            string chunk = WalkableEnvChunks[idx];
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvFbxDir}/{chunk}.fbx");
            if (fbx == null) return $"Missing {chunk}";
            var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            if (PrefabUtility.IsPartOfPrefabInstance(go))
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            go.name = chunk;
            go.transform.SetParent(terrainRoot.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            for (int i = 0; i < go.transform.childCount; i++)
            {
                Transform c = go.transform.GetChild(i);
                Vector3 p = c.localPosition;
                // Undo Blender bake_space_transform empty/child swap so every piece sits at exact world (X, Y_up, Z_north) with identity rotation!
                c.localPosition = new Vector3(-p.x, p.z, p.y);
                c.localRotation = Quaternion.identity;
            }
            Chapter3CanyonAtmosphereBuilder.RemapMaterials(go, GetPalette());
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mc = mf.gameObject.GetComponent<MeshCollider>();
                if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = null;
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return $"[B1b] Mounted {chunk}";
        }

        public static string StepB1c_MountEnvAndDressing()
        {
            var envRoot = GameObject.Find("Ch3_Environment") ?? new GameObject("Ch3_Environment");
            var palette = GetPalette();
            foreach (var chunk in new[] { "Ch3_DistantMesas_Ring", "Ch3_CanyonGorge_Floor" })
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvFbxDir}/{chunk}.fbx");
                if (fbx == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                if (PrefabUtility.IsPartOfPrefabInstance(go))
                    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                go.name = chunk;
                go.transform.SetParent(envRoot.transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    Transform c = go.transform.GetChild(i);
                    if (c.localRotation != Quaternion.identity && c.localPosition.sqrMagnitude > 0.01f)
                    {
                        Vector3 p = c.localPosition;
                        c.localPosition = new Vector3(-p.x, p.z, p.y);
                        c.localRotation = Quaternion.identity;
                    }
                }
                Chapter3CanyonAtmosphereBuilder.RemapMaterials(go, palette);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }
            var dress = GameObject.Find("Ch3_AridCanyon_Dressing");
            if (dress != null) dress.transform.SetParent(envRoot.transform, true);

            var kz = GameObject.Find("KillZone_Ch3_Fase3");
            if (kz != null)
            {
                kz.transform.position = new Vector3(66f, 26f, 1005f);
                var bc = kz.GetComponent<BoxCollider>();
                if (bc != null) bc.size = new Vector3(220f, 4f, 220f);
                EditorUtility.SetDirty(kz);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return "[B1c] Environment mounted";
        }

        public static string StepB2_RebuildCastleAndPortal()
        {
            var sc = EditorSceneManager.GetActiveScene();
            var palette = GetPalette();
            RelocateFase3PlatformsAndDualChasmCastle(palette);
            InstallCh3BiomePortal(palette);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(sc);
            return "[Ch3PolishB2] Dual-Chasm Castle Drawbridge + Ch3 Biome Portal applied";
        }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/Polish Pass B (Apply Approved Blender Terrain, Castle Drawbridge & Ch3 Portal)", priority = 31)]
        public static string ApplyApprovedBlenderAssetsMenu()
        {
            StepB1a_InitRoots();
            for (int i = 0; i < WalkableEnvChunks.Length; i++) StepB1b_MountTerrainChunk(i);
            StepB1c_MountEnvAndDressing();
            StepB2_RebuildCastleAndPortal();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            return "[Ch3PolishB] Complete!";
        }

        private static int ApplyNetPaperEdgeShader()
        {
            Shader edgeShader = Shader.Find("PolyAndOlly/Ch3_NetPaperEdgeLit");
            if (edgeShader == null) return 0;

            int updated = 0;
            foreach (string path in NetMatPaths)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
                mat.shader = edgeShader;
                mat.SetColor("_BaseColor", baseCol);
                mat.SetColor("_EdgeColor", new Color(0.14f, 0.08f, 0.05f, 1f));
                mat.SetColor("_GuideColor", new Color(0.99f, 0.96f, 0.86f, 0.95f));
                mat.SetFloat("_EdgeThickness", 0.036f);
                mat.SetFloat("_GuideInset", 0.085f);
                mat.SetFloat("_DashDensity", 12f);
                mat.SetFloat("_Smoothness", 0.16f);
                EditorUtility.SetDirty(mat);
                updated++;
            }
            return updated;
        }

        private static int ConfigureQuicksandDelay(float defaultDelay)
        {
            int count = 0;
            foreach (var qs in Object.FindObjectsByType<QuicksandSinkSlab>(FindObjectsInactive.Include))
            {
                if (qs == null) continue;
                var so = new SerializedObject(qs);
                var prop = so.FindProperty("startMeltDelay");
                if (prop != null)
                {
                    prop.floatValue = defaultDelay;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(qs);
                    count++;
                }
            }
            return count;
        }

        private static int SnapFase1And2BlocksTouching()
        {
            int updated = 0;

            // Fase 1: Stairs 6 Balok steps (spacing Z = 1.80, step Y = 0.70 -> scale (4.2, 0.72, 1.88) so steps touch cleanly!)
            var f1 = GameObject.Find("Structure_Stairs_Phase1")?.GetComponent<StructureBuilder>();
            if (f1 != null)
            {
                foreach (var s in f1.Slots)
                {
                    s.targetScale = new Vector3(4.2f, 0.72f, 1.88f);
                    if (s.targetTransform != null) s.targetTransform.localScale = s.targetScale;
                    updated++;
                }
                EditorUtility.SetDirty(f1);
            }

            // Fase 2: Bridge 6 Tabung Pillars + 6 Balok Decks (spacing Z = 4.90 -> deck scale (4.8, 0.70, 5.05) touching end-to-end & pillar top!)
            var f2 = GameObject.Find("Structure_Bridge_Phase2")?.GetComponent<StructureBuilder>();
            if (f2 != null)
            {
                for (int i = 0; i < f2.Slots.Count; i++)
                {
                    var s = f2.Slots[i];
                    if (s.requiredShape == NetBuildShape.Tabung)
                    {
                        s.targetScale = new Vector3(2.2f, 6.2f, 2.2f);
                        s.localPosition = new Vector3(s.localPosition.x, 15.8f, s.localPosition.z);
                    }
                    else
                    {
                        s.targetScale = new Vector3(4.8f, 0.70f, 5.05f);
                        s.localPosition = new Vector3(s.localPosition.x, 22.0f, s.localPosition.z);
                    }
                    if (s.targetTransform != null)
                    {
                        s.targetTransform.position = s.localPosition;
                        s.targetTransform.localScale = s.targetScale;
                    }
                    updated++;
                }
                EditorUtility.SetDirty(f2);
            }

            return updated;
        }

        private static int InstallExpandedMrKalkulatorNpcs()
        {
            var npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TutorialNpcSetup.PrefabPath) ?? TutorialNpcSetup.CreateOrUpdateNpcPrefab();
            if (npcPrefab == null) return 0;

            int count = 0;
            void UpsertNpc(string goName, Vector3 pos, Quaternion rot, string title, (string h, string b)[] pagesData)
            {
                var existing = GameObject.Find(goName);
                GameObject go = existing != null ? existing : (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab);
                go.name = goName;
                go.transform.SetPositionAndRotation(pos, rot);

                var npc = go.GetComponent<TutorialNpc>();
                if (npc != null)
                {
                    var so = new SerializedObject(npc);
                    so.FindProperty("npcTitle").stringValue = title;
                    so.FindProperty("useProximityPopIn").boolValue = true;
                    so.FindProperty("appearRadius").floatValue = 6.8f;
                    so.FindProperty("disappearRadius").floatValue = 11.5f;
                    var pages = so.FindProperty("pages");
                    pages.ClearArray();
                    for (int i = 0; i < pagesData.Length; i++)
                    {
                        pages.InsertArrayElementAtIndex(i);
                        var el = pages.GetArrayElementAtIndex(i);
                        el.FindPropertyRelative("pageTitle").stringValue = pagesData[i].h;
                        el.FindPropertyRelative("pageContent").stringValue = pagesData[i].b;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                    npc.EnsureInteractUI();
                    EditorUtility.SetDirty(npc);
                    count++;
                }
            }

            UpsertNpc("NPC_Tutorial_Ch3_Start", new Vector3(-20.2f, 4.0f, -110.5f), Quaternion.Euler(0f, 200f, 0f),
                "MR. KALKULATOR — NGARAI GURUN",
                new (string, string)[]
                {
                    ("Selamat Datang di Ngarai Kering!", "Chapter 3 menguji pemahaman kalian tentang Jaring-Jaring Bangun Ruang (Kubus, Balok, Prisma, Tabung, Kerucut, Limas)."),
                    ("Rintangan Baru!", "Waspadai Jembatan Fatamorgana yang runtuh sementara, Pilar Gelombang Kejut (lompat saat cincin menyebar), dan Lempeng Pasir Hisap!"),
                });

            UpsertNpc("NPC_Tutorial_Ch3_Adv1", new Vector3(48.5f, 11.4f, 155.0f), Quaternion.Euler(0f, 95f, 0f),
                "MR. KALKULATOR — PASIR HISAP",
                new (string, string)[]
                {
                    ("Hati-Hati Lempeng Pasir Hisap!", "Setelah beberapa saat diinjak, lempeng pasir mulai melebur dan menghilang sementara sebelum terbentuk kembali."),
                    ("Trik Ukuran Poly!", "Berubah ke ukuran Kecil memperlambat peleburan pasir hisap, sedangkan ukuran Besar (1.5x) membuatnya cepat runtuh!"),
                });

            UpsertNpc("NPC_Tutorial_Ch3_Adv2", new Vector3(-52.5f, 24.4f, 616.0f), Quaternion.Euler(0f, 35f, 0f),
                "MR. KALKULATOR — BADAI ANGIN",
                new (string, string)[]
                {
                    ("Koridor Badai Pasir!", "Angin kencang dari sisi tebing mendorong pemain ke arah jurang."),
                    ("Bertahan & Melintas", "Perhatikan jeda hembusan angin atau gunakan Poly ukuran Besar untuk pijakan yang lebih kokoh."),
                });

            UpsertNpc("NPC_Tutorial_Ch3_End", new Vector3(-4.8f, 54.0f, 1358.0f), Quaternion.Euler(0f, 135f, 0f),
                "MR. KALKULATOR — BATAS DATARAN TINGGI",
                new (string, string)[]
                {
                    ("Ngarai Gurun Hampir Usai!", "Ngarai kering perlahan beralih menjadi tebing berlumut menuju Dataran Tinggi Berkabut Chapter 4."),
                    ("Masuki Portal", "Ambil potongan kertas dan cukup satu pemain masuk ke Portal Ngarai untuk melanjutkan ke Chapter 4!"),
                });

            return count;
        }

        private static int AddMissingPropColliders()
        {
            int added = 0;
            string[] skipTokens = { "Tuft", "Pebble", "Bunting", "Pennant", "ChasmHaze", "SunShaft", "Tumbleweed", "StarCoin", "Dust", "Flame", "Ember", "Vapor", "Beacon", "Ring", "Shadow" };
            string[] roots = { "Ch3_AridCanyon_Dressing", "Ch3_Environment", "Castle_ExitGate_FortressWall", "Victory_CanyonPortalWall", "Arrival_CanyonPortalWall", "Zone_Ch3_00_FrostMeltTrail", "Zone_Ch3_01_TilesAndPendulums", "Zone_Ch3_02_WindAndOrbs", "Zone_Ch3_03_GeysersAndSeesaw" };

            foreach (string rName in roots)
            {
                var rGo = GameObject.Find(rName);
                if (rGo == null) continue;

                foreach (var mf in rGo.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf == null || mf.sharedMesh == null) continue;
                    string n = mf.gameObject.name;
                    bool shouldSkip = false;
                    for (int i = 0; i < skipTokens.Length; i++)
                    {
                        if (n.IndexOf(skipTokens[i], System.StringComparison.OrdinalIgnoreCase) >= 0) { shouldSkip = true; break; }
                    }
                    if (shouldSkip) continue;

                    if (mf.GetComponent<Collider>() == null)
                    {
                        var bc = mf.gameObject.AddComponent<BoxCollider>();
                        Bounds b = mf.sharedMesh.bounds;
                        bc.center = b.center;
                        bc.size = Vector3.Max(b.size, new Vector3(0.25f, 0.25f, 0.25f));
                        EditorUtility.SetDirty(mf.gameObject);
                        added++;
                    }
                }
            }
            return added;
        }

        private static int CleanupStaleDuplicatePortalsAndSetSinglePlayer()
        {
            int removed = 0;
            ChapterPortalGate primaryGate = null;
            var allGates = Object.FindObjectsByType<ChapterPortalGate>(FindObjectsInactive.Include);
            if (allGates.Length > 0) primaryGate = allGates[0];

            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                if (go == null || go.name != "Portal_To_SC_Chapter4-Revisi") continue;
                if (primaryGate != null && go == primaryGate.gameObject) continue;
                if (go.transform.position.z < 1000f)
                {
                    Object.DestroyImmediate(go);
                    removed++;
                }
            }

            if (primaryGate != null)
            {
                ConfigureSinglePlayerUprightPortal(primaryGate);
            }
            return removed;
        }

        private static void ConfigureSinglePlayerUprightPortal(ChapterPortalGate gate)
        {
            var so = new SerializedObject(gate);
            so.FindProperty("targetSceneName").stringValue = "SC_Chapter4-Revisi";
            so.FindProperty("startDormant").boolValue = false;
            so.FindProperty("requireBothPlayers").boolValue = false;
            so.FindProperty("statusLabel").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();

            var stt = gate.GetComponent<SceneTransitionTrigger>();
            if (stt != null)
            {
                stt.TargetSceneName = "SC_Chapter4-Revisi";
                stt.RequireBothPlayers = false;
                stt.SetStatusLabel(null);
                EditorUtility.SetDirty(stt);
            }

            var lbl = gate.transform.Find("Portal_StatusLabel");
            if (lbl != null) Object.DestroyImmediate(lbl.gameObject);

            gate.ActivatePortalImmediate();
            EditorUtility.SetDirty(gate);
        }

        private static void RebuildSeparatedTerrainAndEnvironment(Dictionary<string, Material> palette)
        {
            foreach (var oldRoot in new[] { "Ch3_AridCanyon_World", "Ch3_Terrain", "Ch3_Environment" })
            {
                var go = GameObject.Find(oldRoot);
                if (go != null) Object.DestroyImmediate(go);
            }

            var terrainRoot = new GameObject("Ch3_Terrain");
            var envRoot = new GameObject("Ch3_Environment");

            // Walkable terrain chunks (each child piece now has its own centered pivot in Blender!)
            foreach (var chunk in WalkableEnvChunks)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvFbxDir}/{chunk}.fbx");
                if (fbx == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.name = chunk;
                go.transform.SetParent(terrainRoot.transform, false);
                Chapter3CanyonAtmosphereBuilder.RemapMaterials(go, palette);
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = mf.gameObject.GetComponent<MeshCollider>() ?? mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = null;
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                }
            }

            // Environment (Mesas individually movable + Gorge floor) under Ch3_Environment
            foreach (var chunk in new[] { "Ch3_DistantMesas_Ring", "Ch3_CanyonGorge_Floor" })
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvFbxDir}/{chunk}.fbx");
                if (fbx == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.name = chunk;
                go.transform.SetParent(envRoot.transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    Transform c = go.transform.GetChild(i);
                    if (c.localRotation != Quaternion.identity && c.localPosition.sqrMagnitude > 0.01f)
                    {
                        Vector3 p = c.localPosition;
                        c.localPosition = new Vector3(-p.x, p.z, p.y);
                        c.localRotation = Quaternion.identity;
                    }
                }
                Chapter3CanyonAtmosphereBuilder.RemapMaterials(go, palette);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }

            var dress = GameObject.Find("Ch3_AridCanyon_Dressing");
            if (dress != null) dress.transform.SetParent(envRoot.transform, true);

            // Resize KillZone_Ch3_Fase3 squarely over both chasms around CastleIsland (Z=998..1006.4 & 1023.6..1032)
            var kz = GameObject.Find("KillZone_Ch3_Fase3");
            if (kz != null)
            {
                kz.transform.position = new Vector3(66f, 26f, 1005f);
                var bc = kz.GetComponent<BoxCollider>();
                if (bc != null) bc.size = new Vector3(220f, 4f, 220f);
                EditorUtility.SetDirty(kz);
            }
        }

        private static void RelocateFase3PlatformsAndDualChasmCastle(Dictionary<string, Material> palette)
        {
            // Keep all 8 Fase 3 workspace platforms squarely inside Ch3_Arena_Fase3_SouthPlaza (Z=916..998.0)!
            Vector3[] f3Positions =
            {
                new Vector3(66f - 17.5f, 42.2f, 944f), new Vector3(66f - 17.5f, 42.2f, 956f),
                new Vector3(66f - 17.5f, 42.2f, 968f), new Vector3(66f - 17.5f, 42.2f, 980f),
                new Vector3(66f + 17.5f, 42.2f, 944f), new Vector3(66f + 17.5f, 42.2f, 956f),
                new Vector3(66f + 17.5f, 42.2f, 968f), new Vector3(66f + 17.5f, 42.2f, 980f),
            };
            string[] ids = { "A", "B", "C", "D", "E", "F", "G", "H" };
            for (int i = 0; i < ids.Length; i++)
            {
                var p = GameObject.Find("Platform_Phase3_" + ids[i]);
                if (p != null) { p.transform.position = f3Positions[i]; EditorUtility.SetDirty(p); }
            }

            var cp2 = GameObject.Find("Checkpoint_2_Fase3Start");
            if (cp2 != null) cp2.transform.position = new Vector3(66f, 42.5f, 926f);
            var npc3 = GameObject.Find("NPC_Tutorial_Ch3_Fase3");
            if (npc3 != null) npc3.transform.position = new Vector3(69.8f, 42.0f, 928f);
            var trig3 = GameObject.Find("PhaseTrigger_Fase3");
            if (trig3 != null) trig3.transform.position = new Vector3(66f, 44.5f, 960f);

            // Remove old floating exit wall at Z=1052 — castle itself spans between Jurang 1 and Jurang 2!
            foreach (var oldName in new[] { "Castle_ExitGate_ToAdv3", "Castle_ExitGate_FortressWall" })
            {
                var old = GameObject.Find(oldName);
                if (old != null) Object.DestroyImmediate(old);
            }

            // Update Structure_Castle_Phase3 center onto CastleIsland (66, 42, 1015) with flush touching block scales!
            var sbGo = GameObject.Find("Structure_Castle_Phase3");
            var sb = sbGo != null ? sbGo.GetComponent<StructureBuilder>() : null;
            if (sb != null && sb.Slots.Count >= 14)
            {
                Vector3 castleOrigin = new Vector3(66f, 42f, 1015f);
                var oldT = sbGo.transform.Find("SlotTargets");
                if (oldT != null) Object.DestroyImmediate(oldT.gameObject);
                var tRoot = new GameObject("SlotTargets").transform;
                tRoot.SetParent(sbGo.transform, false);

                Vector3[] pos =
                {
                    castleOrigin + new Vector3(-7.2f, 4.5f,  7.2f), // 0 Tower NW (Tabung, height 2*4.5=9.0m -> Y=42..51)
                    castleOrigin + new Vector3( 7.2f, 4.5f,  7.2f), // 1 Tower NE
                    castleOrigin + new Vector3(-7.2f, 4.5f, -7.2f), // 2 Tower SW
                    castleOrigin + new Vector3( 7.2f, 4.5f, -7.2f), // 3 Tower SE
                    castleOrigin + new Vector3(-7.2f, 12.8f,  7.2f), // 4 Roof NW (Kerucut, H=3.8 -> Y=50.9..54.7 atop tower)
                    castleOrigin + new Vector3( 7.2f, 12.8f,  7.2f), // 5 Roof NE
                    castleOrigin + new Vector3(-7.2f, 12.8f, -7.2f), // 6 Roof SW
                    castleOrigin + new Vector3( 7.2f, 12.8f, -7.2f), // 7 Roof SE
                    castleOrigin + new Vector3(-7.2f, 3.8f, 0f),     // 8 West Curtain Wall (Balok Y=42..49.6)
                    castleOrigin + new Vector3( 7.2f, 3.8f, 0f),     // 9 East Curtain Wall
                    castleOrigin + new Vector3(0f, 8.6f,  7.2f),     // 10 North Gate Lintel (Balok Y=49.0..52.2 spanning towers)
                    castleOrigin + new Vector3(0f, 8.6f, -7.2f),     // 11 South Gate Lintel
                    castleOrigin + new Vector3(0f, 8.6f, 0f),        // 12 Central Keep (Balok Y=47.0..54.2 interlocked w/ walls & towers)
                    castleOrigin + new Vector3(0f, 14.0f, 0f),       // 13 Keep Roof (Prisma Y=54.1..57.9 flush atop Keep)
                };
                Vector3[] scales =
                {
                    new Vector3(4.6f, 4.5f, 4.6f), new Vector3(4.6f, 4.5f, 4.6f), new Vector3(4.6f, 4.5f, 4.6f), new Vector3(4.6f, 4.5f, 4.6f),
                    new Vector3(5.4f, 3.8f, 5.4f), new Vector3(5.4f, 3.8f, 5.4f), new Vector3(5.4f, 3.8f, 5.4f), new Vector3(5.4f, 3.8f, 5.4f),
                    new Vector3(2.8f, 7.6f, 14.4f), new Vector3(2.8f, 7.6f, 14.4f),
                    new Vector3(14.4f, 3.2f, 3.4f), new Vector3(14.4f, 3.2f, 3.4f),
                    new Vector3(11.6f, 7.2f, 11.6f), new Vector3(12.0f, 3.8f, 12.0f),
                };

                for (int i = 0; i < sb.Slots.Count && i < pos.Length; i++)
                {
                    var t = new GameObject($"SlotTarget_{i}").transform;
                    t.SetParent(tRoot, false);
                    t.position = pos[i];
                    t.localScale = scales[i];
                    sb.Slots[i].targetTransform = t;
                    sb.Slots[i].localPosition = pos[i];
                    sb.Slots[i].targetScale = scales[i];
                }
                EditorUtility.SetDirty(sb);

                // Rebuild RealMonument_CitadelCastle_Phase3 using new articulated FBX + CitadelDrawbridgeController!
                var oldMon = sbGo.transform.Find("RealMonument_CitadelCastle_Phase3");
                if (oldMon != null) Object.DestroyImmediate(oldMon.gameObject);
                var castleFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{MonFbxDir}/Ch3_Puzzle_CitadelCastle.fbx");
                if (castleFbx != null)
                {
                    var monGo = (GameObject)PrefabUtility.InstantiatePrefab(castleFbx, sbGo.transform);
                    monGo.name = "RealMonument_CitadelCastle_Phase3";
                    monGo.transform.SetPositionAndRotation(castleOrigin, Quaternion.identity);
                    monGo.transform.localScale = Vector3.one;
                    Chapter3CanyonAtmosphereBuilder.RemapMaterials(monGo, palette);
                    foreach (var c in monGo.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                    var colRoot = new GameObject("MonumentColliders").transform;
                    colRoot.SetParent(monGo.transform, false);
                    var cols = new List<Collider>();
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        var wallColGo = new GameObject(sx < 0 ? "Col_Wall_W" : "Col_Wall_E");
                        wallColGo.transform.SetParent(colRoot, false);
                        wallColGo.transform.localPosition = new Vector3(sx * 7.2f, 4.4f, 0f);
                        var wc = wallColGo.AddComponent<BoxCollider>(); wc.size = new Vector3(3.4f, 9.2f, 17.4f);
                        cols.Add(wc);
                    }
                    var ceilColGo = new GameObject("Col_CeilingKeep");
                    ceilColGo.transform.SetParent(colRoot, false);
                    ceilColGo.transform.localPosition = new Vector3(0f, 11.4f, 0f);
                    var cc = ceilColGo.AddComponent<BoxCollider>(); cc.size = new Vector3(12.0f, 6.8f, 16.5f);
                    cols.Add(cc);

                    // Wire Drawbridge doors (Entrance South & Exit North — match prefix cleanly even if Blender appended .001/.002)
                    Transform southDoor = null;
                    Transform northDoor = null;
                    for (int i = 0; i < monGo.transform.childCount; i++)
                    {
                        Transform ch = monGo.transform.GetChild(i);
                        if (ch.name.StartsWith("Ch3_Citadel_Door_Entrance")) southDoor = ch;
                        else if (ch.name.StartsWith("Ch3_Citadel_Door_Exit")) northDoor = ch;
                    }
                    var bridgeCols = new List<Collider>();
                    var blockerCols = new List<Collider>();

                    foreach (var pair in new[] { (southDoor, "BridgeCol_S", -1f), (northDoor, "BridgeCol_N", 1f) })
                    {
                        if (pair.Item1 == null) continue;
                        // Position hinge right OUTSIDE the exterior gatehouse facade (+/-9.55m from 1015.0)
                        pair.Item1.localPosition = new Vector3(0f, 0f, pair.Item3 * 9.55f);
                        pair.Item1.localRotation = Quaternion.identity;

                        var walkGo = new GameObject(pair.Item2);
                        walkGo.transform.SetParent(pair.Item1, false);
                        walkGo.transform.localPosition = new Vector3(0f, 5.1f, pair.Item3 * 0.25f);
                        var bc = walkGo.AddComponent<BoxCollider>();
                        bc.size = new Vector3(7.2f, 10.2f, 0.55f);
                        bc.enabled = false;
                        bridgeCols.Add(bc);

                        var lipGo = new GameObject(pair.Item2 + "_Threshold");
                        lipGo.transform.SetParent(colRoot, false);
                        lipGo.transform.localPosition = new Vector3(0f, -0.15f, pair.Item3 * 9.05f);
                        var lip = lipGo.AddComponent<BoxCollider>();
                        lip.size = new Vector3(7.2f, 0.3f, 1.3f);
                        cols.Add(lip);

                        var blkGo = new GameObject(pair.Item2 + "_ClosedBlock");
                        blkGo.transform.SetParent(colRoot, false);
                        blkGo.transform.localPosition = new Vector3(0f, 4.5f, pair.Item3 * 9.55f);
                        var blk = blkGo.AddComponent<BoxCollider>();
                        blk.size = new Vector3(7.6f, 9.0f, 1.0f);
                        blockerCols.Add(blk);
                    }

                    var dbCtrl = monGo.GetComponent<CitadelDrawbridgeController>();
                    if (dbCtrl == null) dbCtrl = monGo.AddComponent<CitadelDrawbridgeController>();
                    dbCtrl.Configure(southDoor, northDoor, bridgeCols.ToArray(), blockerCols.ToArray(), null, null, sbGo.GetComponent<AudioSource>());
                    dbCtrl.SetDoorsClosedImmediate();

                    var mt = sbGo.GetComponent<NetBuildMagicTransform>();
                    if (mt != null)
                    {
                        var solidRends = new List<Renderer>();
                        var bannerRends = new List<Renderer>();
                        foreach (var r in monGo.GetComponentsInChildren<Renderer>(true))
                        {
                            if (r.name.EndsWith("_Banners")) bannerRends.Add(r);
                            else solidRends.Add(r);
                        }
                        var mso = new SerializedObject(mt);
                        mso.FindProperty("realMonumentRoot").objectReferenceValue = monGo;
                        var mcols = mso.FindProperty("monumentColliders"); mcols.ClearArray();
                        for (int i = 0; i < cols.Count; i++) { mcols.InsertArrayElementAtIndex(i); mcols.GetArrayElementAtIndex(i).objectReferenceValue = cols[i]; }
                        var sr = mso.FindProperty("mainRenderers"); sr.ClearArray();
                        for (int i = 0; i < solidRends.Count; i++) { sr.InsertArrayElementAtIndex(i); sr.GetArrayElementAtIndex(i).objectReferenceValue = solidRends[i]; }
                        var br = mso.FindProperty("windBannerRenderers"); br.ClearArray();
                        for (int i = 0; i < bannerRends.Count; i++) { br.InsertArrayElementAtIndex(i); br.GetArrayElementAtIndex(i).objectReferenceValue = bannerRends[i]; }
                        mso.ApplyModifiedPropertiesWithoutUndo();
                    }

                    // Visible in Edit Mode so exterior drawbridge doors can be inspected directly; NetBuildMagicTransform.Awake() hides it on Play start.
                    monGo.SetActive(true);
                }
            }

            // Neutralize castleExitGateToAdv3 legacy field on NetBuildPhaseController
            var mgr = Object.FindFirstObjectByType<NetBuildPhaseController>();
            if (mgr != null)
            {
                var mso = new SerializedObject(mgr);
                mso.FindProperty("castleExitGateToAdv3").objectReferenceValue = null;
                mso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mgr);
            }
        }

        private static void InstallCh3BiomePortal(Dictionary<string, Material> palette)
        {
            CleanupStaleDuplicatePortalsAndSetSinglePlayer();

            var portalFbx = AssetDatabase.LoadAssetAtPath<GameObject>(Ch3PortalFbxPath);
            var existing = Object.FindFirstObjectByType<ChapterPortalGate>();
            if (existing != null)
            {
                var doorVis = existing.transform.Find("Door_Visual");
                if (doorVis != null && portalFbx != null)
                {
                    // Remove plain procedural stone blocks & old custom model
                    foreach (string n in new[] { "Arch_Stone_Frame", "Ch3_Portal_AridCanyon_Model" })
                    {
                        var old = doorVis.Find(n);
                        if (old != null) Object.DestroyImmediate(old.gameObject);
                    }
                    var model = (GameObject)Object.Instantiate(portalFbx, doorVis, false);
                    model.name = "Ch3_Portal_AridCanyon_Model";
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = portalFbx.transform.localRotation;
                    model.transform.localScale = portalFbx.transform.localScale;
                    foreach (var t in model.GetComponentsInChildren<Transform>(true))
                    {
                        if (t != null && t.name.Contains("VortexPreview")) Object.DestroyImmediate(t.gameObject);
                        // Push baked backing planes safely behind the arch void so they never occlude Door_Arch_VortexBase / Portal_Vortex_Disc
                        if (t != null && (t.name.Contains("Door_MortarBacking") || t.name.Contains("Door_ArchBackdrop")))
                            t.localPosition += new Vector3(0f, -0.06f, 0f); // -Y_bl => +Z_unity (behind arch)
                    }
                    foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                    var vBase = doorVis.Find("Door_Arch_VortexBase");
                    if (vBase != null) vBase.localPosition = new Vector3(0f, 0f, -0.08f);
                    var vDisc = doorVis.Find("Portal_Vortex_Disc");
                    if (vDisc != null)
                    {
                        vDisc.localPosition = new Vector3(0f, 1.38f, -0.14f);
                        vDisc.localScale = new Vector3(2.26f, 2.26f, 1f);
                        InstallPortalVortexParticles(vDisc);
                    }
                }

                // Move portal slightly forward clear of wall arch so the new Ch3 desert portal stands proudly like Ch1/Ch2!
                existing.transform.position = new Vector3(0f, 54.0f, 1372.5f);
                ConfigureSinglePlayerUprightPortal(existing);
            }
        }

        private static void InstallPortalVortexParticles(Transform vortexDisc)
        {
            if (vortexDisc == null) return;
            var oldPs = vortexDisc.Find("Portal_Vortex_Particles");
            if (oldPs != null) Object.DestroyImmediate(oldPs.gameObject);

            var psGo = new GameObject("Portal_Vortex_Particles");
            psGo.transform.SetParent(vortexDisc, false);
            psGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            psGo.transform.localRotation = Quaternion.identity;

            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.78f, 0.28f, 0.95f),
                new Color(0.22f, 0.92f, 0.88f, 0.92f));
            main.maxParticles = 60;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 24f;

            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.42f;
            sh.radiusThickness = 0.45f;

            var orb = ps.velocityOverLifetime;
            orb.enabled = true;
            orb.orbitalZ = 2.6f;
            orb.radial = -0.35f;

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(0.25f, 0.95f, 0.9f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;

            var psr = psGo.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Mat_VFX_SparkleStar.mat");
                if (mat != null) psr.sharedMaterial = mat;
                psr.renderMode = ParticleSystemRenderMode.Billboard;
            }
            EditorUtility.SetDirty(psGo);
        }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/Polish Pass C (Round 2: Rotor, Labels, Wind VFX+Force, Castle Slots & Exterior Doors, Portal VFX)", priority = 32)]
        public static string ApplyRound2PolishMenu()
        {
            string a = StepR2_RotorsLabelsWinds();
            string b = StepR2_CastleAndPortal();
            return $"{a} | {b}";
        }

        public static string StepR2_RotorsLabelsWinds()
        {
            var sc = EditorSceneManager.GetActiveScene();
            if (!sc.IsValid() || sc.path != Ch3ScenePath)
                sc = EditorSceneManager.OpenScene(Ch3ScenePath, OpenSceneMode.Single);

            int rotorsRemoved = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t != null && t.name == "WindTurbine_Rotor")
                {
                    Object.DestroyImmediate(t.gameObject);
                    rotorsRemoved++;
                }
            }

            string[] removeTextNames =
            {
                "Z0_MirageIntro_Label", "Adv1_OasisFerry_Label", "Adv2_Mirage_Gorge_Label", "Adv3_Mirage_Summit_Label",
                "Z0_MirageIntro_Sign", "Z0_Shockwave_Intro_Sign", "Z0_Quicksand_Sign", "Adv1_OasisFerry_Sign", "VictorySeal_Sign"
            };
            int textsRemoved = 0;
            foreach (string tn in removeTextNames)
            {
                var go = GameObject.Find(tn);
                if (go != null) { Object.DestroyImmediate(go); textsRemoved++; }
            }
            foreach (var mr in Object.FindObjectsByType<MirageRelayBridge>(FindObjectsInactive.Include))
            {
                if (mr == null) continue;
                var so = new SerializedObject(mr);
                so.FindProperty("statusLabel").objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mr);
            }

            Material windSpellMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/VFX/Mat_VFX_WindSpell.mat");
            int windsUpgraded = 0;
            float[] speedByIndex = { 10.8f, 11.2f, 11.6f, 12.2f };
            foreach (var wz in Object.FindObjectsByType<Chapter1.AdventureObstacles.PeriodicWindZoneObstacle>(FindObjectsInactive.Include))
            {
                if (wz == null) continue;
                var so = new SerializedObject(wz);
                int idx = wz.name.EndsWith("_1") ? 0 : wz.name.EndsWith("_2") ? 1 : wz.name.EndsWith("_3") ? 2 : 3;
                so.FindProperty("windPushSpeed").floatValue = speedByIndex[idx];
                so.FindProperty("windForce").floatValue = 34.0f;
                so.FindProperty("useWindSpellSheet").boolValue = true;
                if (windSpellMat != null) so.FindProperty("customWindSpellMaterial").objectReferenceValue = windSpellMat;
                var rotorsProp = so.FindProperty("sideFanRotors");
                if (rotorsProp != null) rotorsProp.ClearArray();
                so.ApplyModifiedPropertiesWithoutUndo();

                wz.RefreshStylizedWindVisuals(windSpellMat);
                foreach (var ps in wz.GetComponentsInChildren<ParticleSystem>(true))
                {
                    EditorUtility.SetDirty(ps);
                    var pr = ps.GetComponent<ParticleSystemRenderer>();
                    if (pr != null) EditorUtility.SetDirty(pr);
                }
                EditorUtility.SetDirty(wz);
                windsUpgraded++;
            }

            EditorSceneManager.MarkSceneDirty(sc);
            return $"[R2a] RotorsRemoved={rotorsRemoved}, LabelsRemoved={textsRemoved}, WindsUpgraded={windsUpgraded}";
        }

        public static string StepR2_CastleAndPortal()
        {
            var palette = GetPalette();
            RelocateFase3PlatformsAndDualChasmCastle(palette);
            InstallCh3BiomePortal(palette);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            return "[R2b] Castle Slots+Exterior Doors + Portal VFX updated";
        }
    }
}
#endif
