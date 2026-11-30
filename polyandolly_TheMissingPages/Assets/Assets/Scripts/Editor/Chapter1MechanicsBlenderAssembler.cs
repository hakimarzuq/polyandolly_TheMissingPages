#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Chapter1.AdventureObstacles;
using Object = UnityEngine.Object;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Mengintegrasikan seluruh model 3D FBX hasil Blender (Assets/TearawayJungleKit/MechanicsKit/Models)
    /// ke SC_Chapter1-Revisi.unity untuk menggantikan 100% basic shapes (Cube, Cylinder, Sphere)
    /// pada Fan, Trampolin, Jungkat-Jungkit, Tombol, Socket/Orb Telekinesis, Tembok, Gerbang,
    /// Jembatan, Pendulum, Rotating Log, Koin, dan Ubin Puzzle Batu tanpa merusak gameplay/collider.
    /// </summary>
    public static class Chapter1MechanicsBlenderAssembler
    {
        public const string SceneChapter1Path = "Assets/Scenes/SC_Chapter1-Revisi.unity";
        private const string FbxDir = "Assets/TearawayJungleKit/MechanicsKit/Models";

        private static readonly Dictionary<string, string[]> AssetMaterialSlots = new Dictionary<string, string[]>
        {
            ["M_Ch1_Fan_StoneWellHousing"]       = new[] { "Mat_J_Stone_Moss", "Mat_J_Grass_Mid", "Mat_J_Kraft_Bark", "Mat_J_Rope", "Mat_J_Leaf_Lime" },
            ["M_Ch1_Fan_MainRotor"]              = new[] { "Mat_J_Kraft_Bark", "Mat_J_Rope", "Mat_J_Leaf_Forest", "Mat_J_Leaf_Gold" },
            ["M_Ch1_Fan_InnerCounterRotor"]      = new[] { "Mat_J_Kraft_Bark", "Mat_J_Leaf_Lime", "Mat_Origami_GoldGlow" },
            ["M_Ch1_CanyonFan_TowerFrame"]       = new[] { "Mat_J_Stone_Moss", "Mat_J_Kraft_Bark", "Mat_J_Rope", "Mat_J_Leaf_Forest", "Mat_J_Leaf_Lime" },
            ["M_Ch1_CanyonFan_VerticalRotor"]    = new[] { "Mat_J_Kraft_Dark", "Mat_J_Rope", "Mat_J_Leaf_Lime", "Mat_J_Leaf_Gold" },
            ["M_Ch1_WindChevronRunner"]          = new[] { "Mat_J_Stone_Moss", "Mat_J_Kraft_Bark", "Mat_WindGust_Amber" },
            ["M_Ch1_Trampoline_BaseRim"]         = new[] { "Mat_J_Kraft_Bark", "Mat_J_Rope", "Mat_J_Kraft_Dark" },
            ["M_Ch1_Trampoline_AccordionSpring"] = new[] { "Mat_J_Rope", "Mat_J_Kraft_Light" },
            ["M_Ch1_Trampoline_BounceDrum"]      = new[] { "Mat_J_Path_Cream", "Mat_J_Rope", "Mat_J_Leaf_Lime", "Mat_J_Leaf_Gold" },
            ["M_Ch1_Seesaw_PlankDeck"]           = new[] { "Mat_J_Kraft_Light", "Mat_J_Kraft_Bark", "Mat_J_Rope", "Mat_J_Stone_Moss" },
            ["M_Ch1_Seesaw_FulcrumPillar"]       = new[] { "Mat_J_Stone_Moss", "Mat_J_Kraft_Bark", "Mat_J_Rope" },
            ["M_Ch1_Seesaw_FulcrumAxle"]         = new[] { "Mat_J_Kraft_Dark", "Mat_J_Rope" },
            ["M_Ch1_SlamButton_Base"]            = new[] { "Mat_J_Kraft_Bark" },
            ["M_Ch1_SlamButton_Cap"]             = new[] { "Mat_Origami_DangerRed" },
            ["M_Ch1_SymbolPlate_Rim"]            = new[] { "Mat_J_Stone_Moss", "Mat_J_Grass_Mid", "Mat_J_Kraft_Bark" },
            ["M_Ch1_SymbolPlate_Cap"]            = new[] { "Mat_Origami_GoldGlow" },
            ["M_Ch1_CirclePad_Pedestal"]         = new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_SandDk" },
            ["M_Ch1_CirclePad_GlowRing"]         = new[] { "Mat_Origami_CyanGlow" },
            ["M_Ch1_Telekinesis_SocketBasin"]    = new[] { "Mat_J_Stone_Moss", "Mat_J_Grass_Mid", "Mat_J_Kraft_Bark", "Mat_J_Leaf_Lime" },
            ["M_Ch1_Telekinesis_SocketGlow"]     = new[] { "Mat_Origami_GoldGlow", "Mat_J_Path_Cream" },
            ["M_Ch1_Telekinesis_EnergyOrb"]      = new[] { "Mat_Origami_GoldGlow", "Mat_J_Kraft_Bark", "Mat_J_Leaf_Lime" },
            ["M_Ch1_SlidingStoneWall"]           = new[] { "Mat_J_Stone_Moss", "Mat_J_Stone_Slate", "Mat_J_Kraft_Bark", "Mat_Stone_RuneGold", "Mat_J_Grass_Mid" },
            ["M_Ch1_AncientStoneGateDoor"]       = new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_SandDk", "Mat_J_Kraft_Bark", "Mat_Stone_RuneCyan", "Mat_Stone_RuneGold", "Mat_J_Grass_Mid" },
            ["M_Ch1_AncientStoneGateDoor_Narrow"]= new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_SandDk", "Mat_J_Kraft_Bark", "Mat_Stone_RuneCyan", "Mat_Stone_RuneGold", "Mat_J_Grass_Mid" },
            ["M_Ch1_AncientStoneGateDoor_Wide"]  = new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_SandDk", "Mat_J_Kraft_Bark", "Mat_Stone_RuneCyan", "Mat_Stone_RuneGold", "Mat_J_Grass_Mid" },
            ["M_Ch1_TempleArchPillar"]           = new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_Sand", "Mat_J_Kraft_Bark", "Mat_J_Grass_Mid" },
            ["M_Ch1_TempleArchPillar_Slim"]      = new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_Sand", "Mat_J_Kraft_Bark", "Mat_J_Grass_Mid" },
            ["M_Ch1_TempleArchLintel"]           = new[] { "Mat_J_Temple_Sand", "Mat_J_Stone_Moss", "Mat_J_Grass_Mid", "Mat_J_Kraft_Bark" },
            ["M_Ch1_TempleArchLintel_Slim"]      = new[] { "Mat_J_Temple_Sand", "Mat_J_Stone_Moss", "Mat_J_Grass_Mid", "Mat_J_Kraft_Bark" },
            ["M_Ch1_StatusCrystalPrism"]         = new[] { "Mat_Origami_DangerRed" },
            ["M_Ch1_PlatformDividerWall"]        = new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_SandDk", "Mat_J_Grass_Mid", "Mat_J_Kraft_Bark" },
            ["M_Ch1_PlatformDividerWall_Puzzle"] = new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_SandDk", "Mat_J_Grass_Mid", "Mat_J_Kraft_Bark" },
            ["M_Ch1_BridgeViaductColonnade"]     = new[] { "Mat_J_Stone_Moss", "Mat_J_Temple_SandDk", "Mat_J_Grass_Mid", "Mat_J_Temple_Sand", "Mat_J_Kraft_Bark" },
            ["M_Ch1_StoneBalustrade"]            = new[] { "Mat_J_Stone_Moss", "Mat_J_Kraft_Bark", "Mat_J_Grass_Mid" },
            ["M_Ch1_PuzzlePlatformIsland"]       = new[] { "Mat_J_Temple_Sand", "Mat_J_Stone_Moss", "Mat_J_Stone_Slate", "Mat_J_Grass_Mid", "Mat_J_Kraft_Bark" },
            ["M_Ch1_StoneClueMonument"]          = new[] { "Mat_J_Stone_Dark", "Mat_J_Kraft_Bark", "Mat_J_Grass_Mid" },
            ["M_Ch1_DrawbridgeDeck"]             = new[] { "Mat_J_Temple_Sand", "Mat_J_Kraft_Bark", "Mat_J_Rope", "Mat_J_Leaf_Lime" },
            ["M_Ch1_RisingIslandPlatform"]       = new[] { "Mat_J_Path_Cream", "Mat_J_Grass_Bright", "Mat_J_Stone_Moss", "Mat_J_Stone_Slate", "Mat_J_Kraft_Bark", "Mat_J_Leaf_Lime" },
            ["M_Ch1_PatternStepTile"]            = new[] { "Mat_J_Stone_Moss", "Mat_J_Kraft_Bark" },
            ["M_Ch1_PatternGlowBar"]             = new[] { "Mat_Origami_GoldGlow" },
            ["M_Ch1_StoneGlassTile"]             = new[] { "Mat_StoneGlass_Core", "Mat_J_Stone_Moss", "Mat_J_Stone_Dark" },
            ["M_Ch1_PendulumPost"]               = new[] { "Mat_J_Stone_Moss", "Mat_J_Kraft_Bark", "Mat_J_Rope", "Mat_J_Leaf_Forest" },
            ["M_Ch1_PendulumBeam"]               = new[] { "Mat_J_Kraft_Bark", "Mat_J_Grass_Mid", "Mat_J_Rope" },
            ["M_Ch1_PendulumRod"]                = new[] { "Mat_J_Kraft_Dark", "Mat_J_Rope" },
            ["M_Ch1_PendulumMaceBob"]            = new[] { "Mat_Origami_DangerRed", "Mat_J_Kraft_Bark", "Mat_J_Leaf_Lime" },
            ["M_Ch1_GiantSpikedLog"]             = new[] { "Mat_J_Kraft_Bark", "Mat_J_Grass_Mid", "Mat_J_Kraft_Dark" },
            ["M_Ch1_CrackedBoulder"]             = new[] { "Mat_J_Stone_Moss", "Mat_Origami_DangerRed", "Mat_J_Grass_Mid" },
            ["M_Ch1_ClayAmphora"]                = new[] { "Mat_J_Temple_Sand", "Mat_J_Kraft_Bark", "Mat_J_Leaf_Lime" },
            ["M_Ch1_StarCoin"]                   = new[] { "Mat_Origami_GoldGlow", "Mat_J_Leaf_Lime" },
            ["M_Ch1_OrigamiCloud"]               = new[] { "Mat_Origami_CloudWhite" },
        };

        private static readonly List<string> PrimitiveMeshNames = new List<string>
        {
            "Cube", "Cylinder", "Sphere", "Capsule", "Quad", "Plane"
        };

        private static Dictionary<string, Mesh> _meshCache;
        private static Dictionary<string, string[]> _fbxSlotNamesCache;
        private static Dictionary<string, Material> _matCache;

        [MenuItem("Tools/Poly & Olly/Chapter 1 Mechanics/Apply Blender Mechanics & Bridges Kit", priority = 45)]
        public static void ApplyAllChapter1BlenderMechanicsMenu() => ApplyAllChapter1BlenderMechanics();

        public static void ApplyAllChapter1BlenderMechanics()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Chapter1MechanicsBlenderAssembler] Harap jalankan di Edit Mode.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != SceneChapter1Path && File.Exists(SceneChapter1Path))
            {
                scene = EditorSceneManager.OpenScene(SceneChapter1Path, OpenSceneMode.Single);
            }

            BuildCaches();

            int fans = UpgradeFansAndWindZones();
            int trampolines = UpgradeTrampolines();
            int seesaws = UpgradeWeightSeesaws();
            int buttons = UpgradeSlamButtonsAndPressurePlates();
            int sockets = UpgradeTelekinesisSocketsAndOrbs();
            int wallsAndGates = UpgradeWallsAndGates();
            int bridgesAndTiles = UpgradeBridgesAndPuzzleStages();
            int risingIslands = ConvertButtonBridgesToRisingIslands();
            int obstaclesAndProps = UpgradePendulumsLogsCaveCoinsAndClouds();
            int fallbackCleaned = SweepRemainingPrimitives();
            int overlapsFixed = ResolveSceneOverlaps();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"<color=#4ADE80><b>[Chapter1MechanicsBlenderAssembler]</b></color> Selesai! " +
                      $"Fans={fans} | Trampolines={trampolines} | Seesaw={seesaws} | Buttons/Plates={buttons} | " +
                      $"Sockets/Orbs={sockets} | Walls/Gates={wallsAndGates} | Bridges/Tiles={bridgesAndTiles} | " +
                      $"RisingIslands={risingIslands} | Pendulums/Logs/Coins/Clouds={obstaclesAndProps} | Sweep={fallbackCleaned} | OverlapsFixed={overlapsFixed}");
        }

        private static void BuildCaches()
        {
            _meshCache = new Dictionary<string, Mesh>();
            _fbxSlotNamesCache = new Dictionary<string, string[]>();
            _matCache = new Dictionary<string, Material>();

            foreach (string assetName in AssetMaterialSlots.Keys)
            {
                string path = $"{FbxDir}/{assetName}.fbx";
                Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (m == null)
                {
                    foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(path))
                    {
                        if (sub is Mesh sm) { m = sm; break; }
                    }
                }
                if (m != null)
                {
                    _meshCache[assetName] = m;
                    GameObject fbxGo = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (fbxGo != null)
                    {
                        MeshRenderer fbxMr = fbxGo.GetComponentInChildren<MeshRenderer>();
                        if (fbxMr != null && fbxMr.sharedMaterials != null && fbxMr.sharedMaterials.Length > 0)
                        {
                            string[] exactNames = new string[fbxMr.sharedMaterials.Length];
                            for (int i = 0; i < exactNames.Length; i++)
                            {
                                exactNames[i] = fbxMr.sharedMaterials[i] != null ? fbxMr.sharedMaterials[i].name : "";
                            }
                            _fbxSlotNamesCache[assetName] = exactNames;
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"[Chapter1MechanicsBlenderAssembler] Missing FBX mesh at {path}");
                }
            }

            string[] matGuids = AssetDatabase.FindAssets("t:Material");
            foreach (string g in matGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (mat != null && !_matCache.ContainsKey(mat.name))
                {
                    _matCache[mat.name] = mat;
                }
            }
        }

        private static bool ApplyPreferredMesh(GameObject go, string preferredAsset, string fallbackAsset, bool preserveFirstMaterial = false, bool enableRenderer = false)
        {
            if (ApplyMesh(go, preferredAsset, preserveFirstMaterial, enableRenderer)) return true;
            return ApplyMesh(go, fallbackAsset, preserveFirstMaterial, enableRenderer);
        }

        private static bool ApplyMesh(GameObject go, string assetName, bool preserveFirstMaterial = false, bool enableRenderer = false)
        {
            if (go == null || !_meshCache.TryGetValue(assetName, out Mesh mesh) || mesh == null)
                return false;

            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            if (enableRenderer) mr.enabled = true;

            Material firstMat = (preserveFirstMaterial && mr.sharedMaterial != null) ? mr.sharedMaterial : null;
            mf.sharedMesh = mesh;

            string[] slotNames = null;
            if (!_fbxSlotNamesCache.TryGetValue(assetName, out slotNames) || slotNames == null || slotNames.Length == 0)
            {
                AssetMaterialSlots.TryGetValue(assetName, out slotNames);
            }

            if (slotNames != null && slotNames.Length > 0)
            {
                int count = Mathf.Max(1, mesh.subMeshCount);
                Material[] assigned = new Material[count];
                for (int i = 0; i < count; i++)
                {
                    if (i == 0 && firstMat != null)
                    {
                        assigned[i] = firstMat;
                        continue;
                    }
                    string mName = i < slotNames.Length ? slotNames[i] : slotNames[0];
                    // Strip Unity FBX suffix if any (e.g. "Mat_J_Kraft_Bark 1" or " (Instance)")
                    int spIdx = mName.IndexOf(' ');
                    if (spIdx > 0) mName = mName.Substring(0, spIdx);

                    if (!_matCache.TryGetValue(mName, out Material found) || found == null)
                    {
                        if (!AssetMaterialSlots.TryGetValue(assetName, out string[] fallbackSlots) ||
                            fallbackSlots == null || fallbackSlots.Length == 0 ||
                            !_matCache.TryGetValue(fallbackSlots[Mathf.Min(i, fallbackSlots.Length - 1)], out found))
                        {
                            _matCache.TryGetValue("Mat_Stone_BlockMid", out found);
                        }
                    }
                    assigned[i] = found;
                }
                mr.sharedMaterials = assigned;
            }
            EditorUtility.SetDirty(go);
            return true;
        }

        private static void DestroyDecorativePrimitiveChildren(Transform parent, params string[] keepNames)
        {
            if (parent == null) return;
            var keepSet = new List<string>(keepNames);
            var toDestroy = new List<GameObject>();

            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform c = parent.GetChild(i);
                if (keepSet.Contains(c.name)) continue;
                if (c.GetComponentInChildren<MonoBehaviour>(true) != null) continue;
                toDestroy.Add(c.gameObject);
            }
            foreach (GameObject d in toDestroy)
            {
                Object.DestroyImmediate(d);
            }
        }

        // =====================================================================
        // 1. GIANT UPDRAFT FAN & CANYON SIDE WIND FANS (ZONE 4)
        // =====================================================================
        private static int UpgradeFansAndWindZones()
        {
            int count = 0;
            GameObject fanBlades = GameObject.Find("GiantFanBlades");
            if (fanBlades != null)
            {
                DestroyDecorativePrimitiveChildren(fanBlades.transform);
                if (ApplyMesh(fanBlades, "M_Ch1_Fan_MainRotor")) count++;

                Transform z4 = fanBlades.transform.parent;
                if (z4 != null)
                {
                    // Static Stone Well Housing around GiantFanBlades
                    Transform oldWell = z4.Find("Fan_StoneWellHousing");
                    if (oldWell != null) Object.DestroyImmediate(oldWell.gameObject);
                    GameObject well = new GameObject("Fan_StoneWellHousing");
                    well.transform.SetParent(z4, false);
                    well.transform.position = fanBlades.transform.position;
                    well.transform.rotation = fanBlades.transform.rotation;
                    if (ApplyMesh(well, "M_Ch1_Fan_StoneWellHousing")) count++;

                    // Animated Inner Counter-Rotor & Floating Wind Crystal
                    Transform oldInner = z4.Find("Fan_InnerCounterRotor");
                    if (oldInner != null) Object.DestroyImmediate(oldInner.gameObject);
                    GameObject inner = new GameObject("Fan_InnerCounterRotor");
                    inner.transform.SetParent(z4, false);
                    inner.transform.position = fanBlades.transform.position + new Vector3(0f, 0.25f, 0f);
                    inner.transform.rotation = fanBlades.transform.rotation;
                    if (ApplyMesh(inner, "M_Ch1_Fan_InnerCounterRotor")) count++;
                }
            }

            var sideRotors = new List<Transform>();
            foreach (string wzName in new[] { "WindZone_Canyon_1", "WindZone_Canyon_2" })
            {
                GameObject wz = GameObject.Find(wzName);
                if (wz == null) continue;

                Transform floorInd = wz.transform.Find("WindFloorIndicator");
                if (floorInd != null && ApplyMesh(floorInd.gameObject, "M_Ch1_WindChevronRunner"))
                {
                    count++;
                }

                // Clean old side fan towers if re-running
                for (int i = wz.transform.childCount - 1; i >= 0; i--)
                {
                    Transform c = wz.transform.GetChild(i);
                    if (c.name.StartsWith("CanyonSideWindFan_"))
                        Object.DestroyImmediate(c.gameObject);
                }

                // Spawn 2 Windmill Blower Towers along the blowing edge (localX = -3.15m, outside walkway!)
                float[] zOffsets = { -5.2f, 5.2f };
                for (int i = 0; i < zOffsets.Length; i++)
                {
                    GameObject tower = new GameObject($"CanyonSideWindFan_{i + 1}");
                    tower.transform.SetParent(wz.transform, false);
                    tower.transform.localPosition = new Vector3(-3.15f, 0.0f, zOffsets[i]);
                    tower.transform.localRotation = Quaternion.identity;
                    ApplyMesh(tower, "M_Ch1_CanyonFan_TowerFrame");

                    GameObject rotor = new GameObject($"CanyonFan_VerticalRotor_{i + 1}");
                    rotor.transform.SetParent(tower.transform, false);
                    rotor.transform.localPosition = new Vector3(0.32f, 1.60f, 0f);
                    rotor.transform.localRotation = Quaternion.identity;
                    ApplyMesh(rotor, "M_Ch1_CanyonFan_VerticalRotor");
                    sideRotors.Add(rotor.transform);
                    count++;
                }
            }

            // Wire innerCounterRotor & canyonSideFanRotors into DualSlamWindGenerator
            var gen = Object.FindAnyObjectByType<DualSlamWindGenerator>();
            if (gen != null)
            {
                var so = new SerializedObject(gen);
                Transform innerT = gen.transform.Find("Fan_InnerCounterRotor");
                if (innerT != null && so.FindProperty("innerCounterRotor") != null)
                {
                    so.FindProperty("innerCounterRotor").objectReferenceValue = innerT;
                }
                var listProp = so.FindProperty("canyonSideFanRotors");
                if (listProp != null)
                {
                    listProp.ClearArray();
                    for (int i = 0; i < sideRotors.Count; i++)
                    {
                        listProp.InsertArrayElementAtIndex(i);
                        listProp.GetArrayElementAtIndex(i).objectReferenceValue = sideRotors[i];
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gen);
            }

            return count;
        }

        // =====================================================================
        // 2. TRAMPOLINES (3-PART ANIMATED SPRING BOUNCE PADS)
        // =====================================================================
        private static int UpgradeTrampolines()
        {
            int count = 0;
            foreach (BouncyPadObstacle pad in Object.FindObjectsByType<BouncyPadObstacle>(FindObjectsInactive.Include))
            {
                if (pad == null) continue;
                Transform bounceCap = pad.transform.Find("BounceCap");
                if (bounceCap != null)
                {
                    DestroyDecorativePrimitiveChildren(bounceCap);
                    // Lift thin bouncing sheet cleanly above grass surface on top of its 4 wooden legs
                    bounceCap.localPosition = new Vector3(0f, 0.72f, 0f);
                    ApplyMesh(bounceCap.gameObject, "M_Ch1_Trampoline_BounceDrum");

                    // Fit BounceCap solid BoxCollider cleanly to thin fabric thickness (never block root trigger above!)
                    BoxCollider capBox = bounceCap.GetComponent<BoxCollider>();
                    if (capBox != null)
                    {
                        capBox.isTrigger = false;
                        capBox.center = Vector3.zero;
                        capBox.size = new Vector3(0.82f, 0.08f, 0.82f);
                        EditorUtility.SetDirty(capBox);
                    }
                }

                // Position root Trigger BoxCollider cleanly above & surrounding the sheet (+0.54 .. +1.22 localY)
                BoxCollider rootTrig = pad.GetComponent<BoxCollider>();
                if (rootTrig != null)
                {
                    rootTrig.isTrigger = true;
                    rootTrig.center = new Vector3(0f, 0.88f, 0f);
                    rootTrig.size = new Vector3(4.05f, 0.68f, 4.05f);
                    EditorUtility.SetDirty(rootTrig);
                }

                Transform oldBase = pad.transform.Find("Trampoline_BaseRim");
                if (oldBase != null) Object.DestroyImmediate(oldBase.gameObject);
                GameObject baseRim = new GameObject("Trampoline_BaseRim");
                baseRim.transform.SetParent(pad.transform, false);
                baseRim.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                ApplyMesh(baseRim, "M_Ch1_Trampoline_BaseRim");

                Transform oldSpring = pad.transform.Find("AccordionSpring");
                if (oldSpring != null) Object.DestroyImmediate(oldSpring.gameObject);
                GameObject spring = new GameObject("AccordionSpring");
                spring.transform.SetParent(pad.transform, false);
                spring.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                ApplyMesh(spring, "M_Ch1_Trampoline_AccordionSpring");

                var so = new SerializedObject(pad);
                if (bounceCap != null && so.FindProperty("padVisual") != null)
                    so.FindProperty("padVisual").objectReferenceValue = bounceCap;
                if (so.FindProperty("springAccordionVisual") != null)
                    so.FindProperty("springAccordionVisual").objectReferenceValue = spring.transform;
                AudioSource aud = pad.GetComponent<AudioSource>();
                if (aud != null && so.FindProperty("audioSource") != null)
                    so.FindProperty("audioSource").objectReferenceValue = aud;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pad);
                count++;
            }
            return count;
        }

        // =====================================================================
        // 3. WEIGHT SEESAW (JUNGKAT-JUNGKIT CO-OP ZONA 2)
        // =====================================================================
        private static int UpgradeWeightSeesaws()
        {
            int count = 0;
            GameObject seesaw = GameObject.Find("Obstacle_WeightSeesaw");
            if (seesaw == null) return 0;

            Transform plankDeck = seesaw.transform.Find("SeesawPlank/PlankDeck");
            if (plankDeck != null && ApplyMesh(plankDeck.gameObject, "M_Ch1_Seesaw_PlankDeck")) count++;

            Transform fulL = seesaw.transform.Find("Fulcrum_L");
            if (fulL != null && ApplyMesh(fulL.gameObject, "M_Ch1_Seesaw_FulcrumPillar")) count++;

            Transform fulR = seesaw.transform.Find("Fulcrum_R");
            if (fulR != null && ApplyMesh(fulR.gameObject, "M_Ch1_Seesaw_FulcrumPillar")) count++;

            Transform axle = seesaw.transform.Find("FulcrumAxle");
            if (axle != null && ApplyMesh(axle.gameObject, "M_Ch1_Seesaw_FulcrumAxle")) count++;

            Transform slamRing = seesaw.transform.Find("SeesawPlank/SlamZone/SlamRing");
            if (slamRing != null && ApplyMesh(slamRing.gameObject, "M_Ch1_CirclePad_GlowRing", preserveFirstMaterial: true)) count++;

            Transform launchRing = seesaw.transform.Find("SeesawPlank/LaunchZone/LaunchRing");
            if (launchRing != null && ApplyMesh(launchRing.gameObject, "M_Ch1_CirclePad_GlowRing", preserveFirstMaterial: true)) count++;

            return count;
        }

        // =====================================================================
        // 4. SLAM BUTTONS, SYMBOL PRESSURE PLATES & CHECKPOINT CIRCLE PADS
        // =====================================================================
        private static int UpgradeSlamButtonsAndPressurePlates()
        {
            int count = 0;
            foreach (string sbName in new[] { "SlamButton_FanLeft", "SlamButton_FanRight", "SlamButton_PolyCave", "SlamButton_OllyCave" })
            {
                GameObject sb = GameObject.Find(sbName);
                if (sb == null) continue;
                Transform bBase = sb.transform.Find("Base") ?? sb.transform.Find("SlamPad_Base");
                Transform bCap = sb.transform.Find("Cap") ?? sb.transform.Find("SlamPad_ButtonVisual");
                if (bBase != null && ApplyMesh(bBase.gameObject, "M_Ch1_SlamButton_Base")) count++;
                if (bCap != null && ApplyMesh(bCap.gameObject, "M_Ch1_SlamButton_Cap", preserveFirstMaterial: true)) count++;
            }

            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null) continue;
                if (t.name == "PlateRim")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_SymbolPlate_Rim")) count++;
                }
                else if (t.name == "PlateCap")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_SymbolPlate_Cap", preserveFirstMaterial: true)) count++;
                }
                else if (t.name == "StonePedestal_Rim" || t.name == "DiscMesh")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_CirclePad_Pedestal", preserveFirstMaterial: true)) count++;
                }
                else if (t.name == "GlowRing")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_CirclePad_GlowRing", preserveFirstMaterial: true)) count++;
                }
            }
            return count;
        }

        // =====================================================================
        // 5. TELEKINESIS SOCKETS & ENERGY ORBS / RELICS
        // =====================================================================
        private static int UpgradeTelekinesisSocketsAndOrbs()
        {
            int count = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null) continue;
                if (t.name == "SocketOuter" || t.name == "DockBase")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_Telekinesis_SocketBasin")) count++;
                }
                else if (t.name == "SocketGlow" || t.name == "DockRingGlow")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_Telekinesis_SocketGlow")) count++;
                }
                else if (t.name == "Z1_OrbPuzzle_EnergyOrb" || t.name == "Z3_OrbSocket_Final_EnergyOrb" || t.name == "Olly_TelekinesisRelic")
                {
                    DestroyDecorativePrimitiveChildren(t);
                    if (ApplyMesh(t.gameObject, "M_Ch1_Telekinesis_EnergyOrb")) count++;
                }
            }
            return count;
        }

        // =====================================================================
        // 6. SLIDING WALLS, ORB GATES, TEMPLE ARCHES & REUNION GATES
        // =====================================================================
        private static int UpgradeWallsAndGates()
        {
            int count = 0;
            foreach (string swName in new[] { "Z1_SlideWall_1", "Z1_SlideWall_2", "Z5_SlideGate_1", "Z5_SlideGate_2", "Z5_SlideGate_3" })
            {
                GameObject sw = GameObject.Find(swName);
                if (sw == null) continue;
                DestroyDecorativePrimitiveChildren(sw.transform);
                if (ApplyMesh(sw, "M_Ch1_SlidingStoneWall")) count++;
            }

            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null) continue;
                if (t.name == "OrbGate" || t.name == "Z5_FinalArchDoor")
                {
                    DestroyDecorativePrimitiveChildren(t);
                    if (ApplyMesh(t.gameObject, "M_Ch1_AncientStoneGateDoor")) count++;
                }
                else if (t.name == "RuneGate_Door" || t.name == "ReunionDoor_Poly" || t.name == "ReunionDoor_Olly")
                {
                    DestroyDecorativePrimitiveChildren(t);
                    if (ApplyPreferredMesh(t.gameObject, "M_Ch1_AncientStoneGateDoor_Narrow", "M_Ch1_AncientStoneGateDoor")) count++;
                }
                else if (t.name == "BigGate_Door")
                {
                    Transform relief = t.Find("StoneDoor_ReliefVisual");
                    if (relief != null) Object.DestroyImmediate(relief.gameObject);
                    Transform slab = t.Find("DoorSlab_Mesh");
                    if (slab != null)
                    {
                        DestroyDecorativePrimitiveChildren(slab);
                        if (ApplyPreferredMesh(slab.gameObject, "M_Ch1_AncientStoneGateDoor_Wide", "M_Ch1_AncientStoneGateDoor")) count++;
                    }
                    else if (ApplyPreferredMesh(t.gameObject, "M_Ch1_AncientStoneGateDoor_Wide", "M_Ch1_AncientStoneGateDoor"))
                    {
                        count++;
                    }
                }
                else if (t.name == "GateFrame")
                {
                    Transform portalVis = t.Find("StonePortal_Visual");
                    if (portalVis != null) Object.DestroyImmediate(portalVis.gameObject);
                    foreach (Transform c in t)
                    {
                        DestroyDecorativePrimitiveChildren(c);
                        if (c.name.Contains("Pillar"))
                            ApplyPreferredMesh(c.gameObject, "M_Ch1_TempleArchPillar_Slim", "M_Ch1_TempleArchPillar");
                        else if (c.name.Contains("Lintel"))
                            ApplyPreferredMesh(c.gameObject, "M_Ch1_TempleArchLintel_Slim", "M_Ch1_TempleArchLintel");
                    }
                    count++;
                }
                else if (t.name == "ReunionGate_Section")
                {
                    foreach (Transform c in t)
                    {
                        if (c.name.StartsWith("ArchPillar"))
                        {
                            ApplyMesh(c.gameObject, "M_Ch1_TempleArchPillar");
                        }
                        else if (c.name == "CenterDivider_Wall")
                        {
                            c.localPosition = new Vector3(-25.00f, 2.10f, -8.30f);
                            c.localRotation = Quaternion.identity;
                            c.localScale = new Vector3(1.35f, 4.20f, 5.40f);
                            c.gameObject.isStatic = true;
                            ApplyMesh(c.gameObject, "M_Ch1_PlatformDividerWall");
                            EditorUtility.SetDirty(c);
                        }
                        else if (c.name == "ArchBeam_Top")
                        {
                            ApplyMesh(c.gameObject, "M_Ch1_TempleArchLintel");
                        }
                        else if (c.name == "Crystal_Poly" || c.name == "Crystal_Olly")
                        {
                            ApplyMesh(c.gameObject, "M_Ch1_StatusCrystalPrism", preserveFirstMaterial: true);
                        }
                    }
                    var rgc = t.GetComponent<ReunionGateController>();
                    if (rgc != null)
                    {
                        var so = new SerializedObject(rgc);
                        if (so.FindProperty("dividerOpenLocalOffset") != null)
                            so.FindProperty("dividerOpenLocalOffset").vector3Value = Vector3.zero;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(rgc);
                    }
                    count++;
                }
            }
            return count;
        }

        // =====================================================================
        // 7. ALL BRIDGES, RAMPS, PATTERN TILES & 192 STONE-GLASS PUZZLE TILES
        // =====================================================================
        private static int UpgradeBridgesAndPuzzleStages()
        {
            int count = 0;

            // 1. 3 Button-Activated Rising Floating Island Platforms in Adventure Zones 1, 2, 3
            foreach (string brName in new[] { "Z1_Bridge_1B", "Z2_PolyWideRamp_Mesh", "Z3_SequenceRamp_Deck" })
            {
                GameObject br = GameObject.Find(brName);
                if (br == null) continue;
                DestroyDecorativePrimitiveChildren(br.transform);
                if (ApplyMesh(br, "M_Ch1_RisingIslandPlatform")) count++;
            }

            // 2. Z2 Pattern Stepping Tiles
            GameObject patRoot = GameObject.Find("Z2_PatternTiles");
            if (patRoot != null)
            {
                foreach (Transform tile in patRoot.transform)
                {
                    if (ApplyMesh(tile.gameObject, "M_Ch1_PatternStepTile")) count++;
                    Transform yBar = tile.Find("YellowBar");
                    if (yBar != null) ApplyMesh(yBar.gameObject, "M_Ch1_PatternGlowBar", preserveFirstMaterial: true);
                }
            }

            // 3. All 192 Stone-Glass Tiles, Dividers, Viaducts, Balustrades & Platforms across Stage_Puzzle_01..04 & Stage_EndGoal
            var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            var toDelete = new List<GameObject>();

            foreach (Transform t in allTransforms)
            {
                if (t == null) continue;
                string n = t.name;

                if (n == "GlassPlate")
                {
                    Transform frame = t.Find("StoneTile_BevelFrame");
                    if (frame != null) toDelete.Add(frame.gameObject);
                    if (ApplyMesh(t.gameObject, "M_Ch1_StoneGlassTile", preserveFirstMaterial: true)) count++;
                }
                else if (n == "CenterDividerRail_Platform")
                {
                    Transform vis = t.Find("StoneRuinDivider_Visual");
                    if (vis != null) toDelete.Add(vis.gameObject);
                    if (ApplyPreferredMesh(t.gameObject, "M_Ch1_PlatformDividerWall_Puzzle", "M_Ch1_PlatformDividerWall", enableRenderer: true)) count++;
                }
                else if (n == "CenterDividerRail_Bridge")
                {
                    Transform vis = t.Find("StoneViaductColonnade_Visual");
                    if (vis != null) toDelete.Add(vis.gameObject);
                    if (ApplyMesh(t.gameObject, "M_Ch1_BridgeViaductColonnade", enableRenderer: true)) count++;
                }
                else if (n == "NeonRailing" || n == "RailLeft" || n == "RailRight")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_StoneBalustrade")) count++;
                }
                else if (n == "FloorMesh")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_PuzzlePlatformIsland")) count++;
                }
                else if (n == "CliffSkirtBody" || n == "StonePlatform_Architecture")
                {
                    toDelete.Add(t.gameObject);
                }
            }

            foreach (GameObject d in toDelete)
            {
                if (d != null) Object.DestroyImmediate(d);
            }

            return count;
        }

        // =====================================================================
        // 8. PENDULUMS, ROTATING LOGS, CLUE BOARDS, BOULDERS, POTS, COINS & CLOUDS
        // =====================================================================
        private static int UpgradePendulumsLogsCaveCoinsAndClouds()
        {
            int count = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (t == null) continue;
                string n = t.name;

                if (n == "FramePost_L" || n == "FramePost_R")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_PendulumPost")) count++;
                }
                else if (n == "TopBeam" && t.parent != null && t.parent.name.StartsWith("Z2_Pendulum"))
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_PendulumBeam")) count++;
                }
                else if (n == "PendulumRod")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_PendulumRod")) count++;
                }
                else if (n == "PendulumBob")
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_PendulumMaceBob")) count++;
                }
                else if (n == "LogCylinder")
                {
                    DestroyDecorativePrimitiveChildren(t);
                    if (ApplyMesh(t.gameObject, "M_Ch1_GiantSpikedLog")) count++;
                }
                else if (n == "Board" && t.parent != null && t.parent.name == "Z3_SeqClueWall")
                {
                    Transform trim = t.parent.Find("Trim");
                    if (trim != null) Object.DestroyImmediate(trim.gameObject);
                    if (ApplyMesh(t.gameObject, "M_Ch1_StoneClueMonument")) count++;
                }
                else if (n == "BoulderMesh" && t.parent != null && t.parent.name == "Poly_GrowBreakableBoulder")
                {
                    for (int i = t.parent.childCount - 1; i >= 0; i--)
                    {
                        Transform sib = t.parent.GetChild(i);
                        if (sib != t && sib.name.StartsWith("CrackGlow"))
                            Object.DestroyImmediate(sib.gameObject);
                    }
                    if (ApplyMesh(t.gameObject, "M_Ch1_CrackedBoulder")) count++;
                }
                else if (n == "Poly_Pot_L" || n == "Poly_Pot_R" || n == "Olly_Pot_L" || n == "Olly_Pot_R")
                {
                    DestroyDecorativePrimitiveChildren(t);
                    if (ApplyMesh(t.gameObject, "M_Ch1_ClayAmphora")) count++;
                }
                else if (n.StartsWith("Coin_"))
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_StarCoin")) count++;
                }
                else if ((n == "PuffA" || n == "PuffB" || n == "PuffC") && t.parent != null && t.parent.name.Contains("OrigamiCloud"))
                {
                    if (ApplyMesh(t.gameObject, "M_Ch1_OrigamiCloud")) count++;
                }
            }
            return count;
        }

        // =====================================================================
        // 9. FINAL SWEEP OF ANY REMAINING PRIMITIVE MESHES (PLAQUES, STANDS, ETC.)
        // =====================================================================
        private static int SweepRemainingPrimitives()
        {
            int count = 0;
            var allMfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include);
            var redundant = new List<GameObject>();

            foreach (MeshFilter mf in allMfs)
            {
                if (mf == null || mf.sharedMesh == null) continue;
                string mName = mf.sharedMesh.name;
                if (!PrimitiveMeshNames.Contains(mName)) continue;

                // Keep only atmospheric sunbeam rays in DreamyAtmosphere_FX
                Transform root = mf.transform.root;
                if (root != null && root.name == "DreamyAtmosphere_FX")
                {
                    // Even for DreamySpiritLantern_*, upgrade LanternCore & LanternCap to Blender meshes!
                    if (mf.name == "LanternCore")
                    {
                        ApplyMesh(mf.gameObject, "M_Ch1_StatusCrystalPrism", preserveFirstMaterial: true);
                        count++;
                    }
                    else if (mf.name == "LanternCap")
                    {
                        ApplyMesh(mf.gameObject, "M_Ch1_SymbolPlate_Rim", preserveFirstMaterial: true);
                        count++;
                    }
                    continue;
                }

                string n = mf.name;
                // Decorative trim sub-cubes on plaques/banners can be folded into the main monument mesh
                if (n.Contains("Border") || n.Contains("Trim") || n.Contains("Plinth") || n.Contains("Crown") || n.Contains("Pilaster") || n.Contains("Cornice"))
                {
                    if (mf.GetComponent<MonoBehaviour>() == null && mf.transform.childCount == 0)
                    {
                        redundant.Add(mf.gameObject);
                        continue;
                    }
                }

                if (mName == "Cylinder")
                {
                    ApplyMesh(mf.gameObject, "M_Ch1_PendulumRod", preserveFirstMaterial: true);
                }
                else if (mName == "Sphere")
                {
                    ApplyMesh(mf.gameObject, "M_Ch1_Telekinesis_EnergyOrb", preserveFirstMaterial: true);
                }
                else
                {
                    ApplyMesh(mf.gameObject, "M_Ch1_StoneClueMonument", preserveFirstMaterial: true);
                }
                count++;
            }

            foreach (GameObject r in redundant)
            {
                if (r != null) Object.DestroyImmediate(r);
            }

            return count;
        }

        // =====================================================================
        // 10. CONVERT BUTTON-LOWERED DRAWBRIDGES -> RISING ISLAND PLATFORMS FROM BELOW
        // =====================================================================
        private static int ConvertButtonBridgesToRisingIslands()
        {
            int count = 0;

            count += ConfigureRisingPuzzleTarget(
                "Z1_CoopSymbolPlates",
                new Vector3(-25.00f, -16.00f, 43.00f),
                Vector3.zero,
                new Vector3(-25.00f, 0.00f, 43.00f),
                Vector3.zero);

            count += ConfigureRisingPuzzleTarget(
                "Z2_UpperRampPlatePuzzle",
                new Vector3(-40.20f, -10.00f, 168.00f),
                new Vector3(-33.69f, 0.00f, 0.00f),
                new Vector3(-40.20f, 6.00f, 168.00f),
                new Vector3(-33.69f, 0.00f, 0.00f));

            count += ConfigureRisingPuzzleTarget(
                "Z3_SymbolSequencePuzzle",
                new Vector3(24.50f, 9.00f, 279.00f),
                new Vector3(0.00f, 0.00f, 31.40f),
                new Vector3(24.50f, 25.00f, 279.00f),
                new Vector3(0.00f, 0.00f, 31.40f));

            return count;
        }

        private static int ConfigureRisingPuzzleTarget(
            string puzzleObjName,
            Vector3 startPos,
            Vector3 startEuler,
            Vector3 solvedPos,
            Vector3 solvedEuler)
        {
            GameObject pGo = GameObject.Find(puzzleObjName);
            if (pGo == null) return 0;

            var puzzle = pGo.GetComponent<SimpleSymbolPlatePuzzle>();
            if (puzzle == null) return 0;

            var so = new SerializedObject(puzzle);
            Transform targetBridge = so.FindProperty("targetBridge")?.objectReferenceValue as Transform;
            if (targetBridge != null)
            {
                targetBridge.localPosition = startPos;
                targetBridge.localRotation = Quaternion.Euler(startEuler);
                EditorUtility.SetDirty(targetBridge);
            }

            if (so.FindProperty("solvedLocalPosition") != null)
                so.FindProperty("solvedLocalPosition").vector3Value = solvedPos;
            if (so.FindProperty("solvedLocalEuler") != null)
                so.FindProperty("solvedLocalEuler").vector3Value = solvedEuler;
            if (so.FindProperty("enableTargetColliderOnSolve") != null)
                so.FindProperty("enableTargetColliderOnSolve").boolValue = true;
            if (so.FindProperty("moveSpeed") != null)
                so.FindProperty("moveSpeed").floatValue = 3.6f;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(puzzle);
            return 1;
        }

        // =====================================================================
        // 11. RESOLVE GATE / TOWER / PILLAR & PROP OVERLAPS AROUND RISING ISLANDS
        // =====================================================================
        private static int ResolveSceneOverlaps()
        {
            int fixedCount = 0;

            // Remove redundant prim moss caps on bridge gate pillars (M_Ch1_TempleArchPillar already has Tearaway grass mat)
            string[] redundantMossCaps = {
                "Z1_DrawbridgeTower_E_Moss", "Z1_DrawbridgeTower_W_Moss",
                "Z2_RampGate_E_Moss", "Z2_RampGate_W_Moss",
                "Z3_SeqGate_N_Moss", "Z3_SeqGate_S_Moss"
            };
            foreach (string mn in redundantMossCaps)
            {
                GameObject mg = GameObject.Find(mn);
                if (mg != null)
                {
                    Object.DestroyImmediate(mg);
                    fixedCount++;
                }
            }

            // Upgrade & offset Z1/Z2/Z3 framing pillars cleanly outside rising island edges (zero overlap!)
            fixedCount += UpgradeAndShiftPillar("Z1_DrawbridgeTower_E", new Vector3(-19.85f, 2.70f, 43.20f));
            fixedCount += UpgradeAndShiftPillar("Z1_DrawbridgeTower_W", new Vector3(-30.15f, 2.70f, 43.20f));
            fixedCount += UpgradeAndShiftPillar("Z1_Abutment_E",        new Vector3(-19.85f, 0.80f, 30.35f));
            fixedCount += UpgradeAndShiftPillar("Z1_Abutment_W",        new Vector3(-30.15f, 0.80f, 30.35f));

            fixedCount += UpgradeAndShiftPillar("Z2_RampGate_E",        new Vector3(-37.05f, 8.50f, 168.10f));
            fixedCount += UpgradeAndShiftPillar("Z2_RampGate_W",        new Vector3(-43.35f, 8.50f, 168.10f));

            fixedCount += UpgradeAndShiftPillar("Z3_SeqGate_N",         new Vector3(24.60f, 27.60f, 282.85f));
            fixedCount += UpgradeAndShiftPillar("Z3_SeqGate_S",         new Vector3(24.60f, 27.60f, 275.15f));

            // Clear any decorative flora/stone props intersecting Z1/Z2/Z3 rising island pads or SlamButtons/Plates
            GameObject dressing = GameObject.Find("Adventure_Dressing_Generated");
            if (dressing != null)
            {
                var forbiddenAreas = new List<Bounds>
                {
                    new Bounds(new Vector3(-25.00f, 0.0f, 37.00f),  new Vector3(9.4f, 12.0f, 13.0f)),  // Z1_Bridge_1B rising island
                    new Bounds(new Vector3(-40.20f, 3.0f, 163.00f), new Vector3(5.6f, 14.0f, 11.8f)),  // Z2_PolyWideRamp
                    new Bounds(new Vector3(20.00f, 22.5f, 279.00f), new Vector3(10.8f, 14.0f, 6.6f)),  // Z3_SequenceRamp
                    new Bounds(new Vector3(-29.50f, 0.0f, -8.00f),  new Vector3(3.2f, 4.0f, 3.2f)),    // SlamButton_PolyCave
                    new Bounds(new Vector3(-20.50f, 0.0f, -8.00f),  new Vector3(3.2f, 4.0f, 3.2f)),    // SlamButton_OllyCave
                    new Bounds(new Vector3(-57.69f, 28.3f, 450.45f),new Vector3(3.2f, 4.0f, 3.2f)),    // SlamButton_FanLeft
                    new Bounds(new Vector3(-42.32f, 28.3f, 450.45f),new Vector3(3.2f, 4.0f, 3.2f)),    // SlamButton_FanRight
                };

                var removeList = new List<GameObject>();
                foreach (Transform c in dressing.transform)
                {
                    if (c == null || c.name.StartsWith("Road_") || c.name.StartsWith("SteppingStone_")) continue;
                    var r = c.GetComponentInChildren<Renderer>();
                    if (r == null) continue;
                    foreach (Bounds fb in forbiddenAreas)
                    {
                        if (fb.Intersects(r.bounds))
                        {
                            removeList.Add(c.gameObject);
                            break;
                        }
                    }
                }
                foreach (GameObject rg in removeList)
                {
                    Object.DestroyImmediate(rg);
                    fixedCount++;
                }
            }

            return fixedCount;
        }

        private static int UpgradeAndShiftPillar(string objName, Vector3 worldPos)
        {
            GameObject g = GameObject.Find(objName);
            if (g == null) return 0;
            g.transform.position = worldPos;
            ApplyMesh(g, "M_Ch1_TempleArchPillar");
            EditorUtility.SetDirty(g.transform);
            return 1;
        }
    }
}
#endif
