#if UNITY_EDITOR
using System.Collections.Generic;
using Chapter1.Common;
using Chapter4.AreaPerimeter;
using Chapter4.Catapult;
using Chapter5.SurfaceVolume;
using PolyAndOlly.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Membangun & menyusun ulang SC_Chapter4-Revisi.unity secara non-destruktif terhadap Fase 4 Finale:
    /// - Fase 1 (Pulau 1): Kebun Persegi/Persegi Panjang digabung dengan Sumur Desa (dinding batu sudah jadi, hitung penutup lingkaran L = pi r^2).
    /// - Fase 2 (Pulau 2 -> Jembatan 2->3): Eks Fase 2 Ch5 Prisma Segitiga dengan model CoveredBridge_Prism.fbx (Volume membangun dek+truss -> Luas Permukaan memasang atap kardus & membuka jalan ke Pulau 3).
    /// - Fase 3 (Pulau 3): Katapel Jungkat-Jungkit Pelontar Bola Kardus (Rakitan Kubus V=s^3, Lengan Balok Lp, Kapsul Bola Lp=4pi r^2 + Pompa Biru L/R + Dongkrak Akordeon Rigged + Manometer + Tuas Merah PSSHHH! + Terbang Parabolis ke Pulau 4).
    /// </summary>
    public static class Chapter4RedesignTool
    {
        private const string Ch4ScenePath = "Assets/Scenes/SC_Chapter4-Revisi.unity";
        private const string Ch4MatDir = "Assets/Assets/Materials/Chapter4Revisi";
        private const string ChalkTexDir = "Assets/Assets/Textures/Chapter4/Chalkboard";
        private const string Ch5TexDir = "Assets/Assets/Textures/Chapter5";
        private const string CoveredBridgeFbxPath = "Assets/Assets/Models/Chapter4/CoveredBridge_Prism.fbx";
        private const string CatapultFbxPath = "Assets/Assets/Models/Chapter4/CatapultLauncher_Rigged.fbx";

        [MenuItem("Tools/Poly & Olly/Chapter 4 Redesign/Terapkan Redesign Fase 1, 2, & 3 di SC_Chapter4-Revisi", priority = 45)]
        public static string ApplyChapter4Redesign()
        {
            string res = ApplyChapter4RedesignNoSave();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return res;
        }

        public static string ApplyChapter4RedesignNoSave()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != Ch4ScenePath)
            {
                scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Material meadowGrass = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_MeadowGrass.mat");
            Material meadowRim = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_MeadowRim.mat");
            Material warmWood = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_WarmWood.mat");
            Material darkWood = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_DarkWood.mat");
            Material stakeWoodMat = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_StakeWood.mat") ?? darkWood;
            Material stakeBoardMat = AssetDatabase.LoadAssetAtPath<Material>($"{Ch4MatDir}/Mat_Ch4_StakeBoard.mat") ?? CreateSolidMat("Mat_Ch4_StakeBoard_Fallback", new Color(0.95f, 0.90f, 0.78f));
            Material guideYellowMat = EnsureUnlitSolidMat("Mat_Ch4_GuideYellow", new Color(1.0f, 0.88f, 0.18f));
            Material guideErrorMat = EnsureUnlitSolidMat("Mat_Ch4_GuideRedError", new Color(0.94f, 0.22f, 0.20f));
            Material glowCyanMat = EnsureUnlitSolidMat("Mat_Ch4_PumpHaloCyan", new Color(0.25f, 0.86f, 0.98f));

            GameObject worldRoot = GameObject.Find("Chapter4_World_Root") ?? new GameObject("Chapter4_World_Root");
            GameObject managersRoot = GameObject.Find("Chapter4_Managers") ?? new GameObject("Chapter4_Managers");

            // Load Blueprint Materials
            Material bpWellLidMat = EnsureBlueprintMat("Mat_Ch4_Blueprint_WellCover", $"{ChalkTexDir}/Tex_Ch4_Mat_Lingkaran_L.png");
            Material bpPrism1Mat = EnsureBlueprintMat("Mat_Ch4_Blueprint_BridgePrism1", $"{ChalkTexDir}/Tex_Ch4_Bp_Prism_1.png");
            Material bpPrism2Mat = EnsureBlueprintMat("Mat_Ch4_Blueprint_BridgePrism2", $"{ChalkTexDir}/Tex_Ch4_Bp_Prism_2.png");
            Material bpCatCubeMat = EnsureBlueprintMat("Mat_Ch4_Blueprint_CatapultCube", $"{ChalkTexDir}/Tex_Ch4_Catapult_Cube.png");
            Material bpCatBalokMat = EnsureBlueprintMat("Mat_Ch4_Blueprint_CatapultBalok", $"{ChalkTexDir}/Tex_Ch4_Catapult_Balok.png");
            Material bpCatBallMat = EnsureBlueprintMat("Mat_Ch4_Blueprint_CatapultBall", $"{ChalkTexDir}/Tex_Ch4_Catapult_Ball.png");

            // ---------------------------------------------------------
            // FASE 1: Kebun + Sumur Prebuilt Digabung ke Pulau 1
            // ---------------------------------------------------------
            var phase1Garden = GameObject.Find("Phase_1_Manager")?.GetComponent<Chapter4PhaseInstance>();
            var phase1Well = SetupPhase1CombinedWithWell(
                worldRoot.transform,
                managersRoot.transform,
                bpWellLidMat,
                warmWood,
                darkWood,
                glowCyanMat,
                out GameObject barrier1To2);

            // ---------------------------------------------------------
            // FASE 2: Eks Fase 2 Ch5 Prisma -> Jembatan Atap CoveredBridge_Prism
            // ---------------------------------------------------------
            var phase2Bridge = SetupPhase2CoveredBridge(
                worldRoot.transform,
                managersRoot.transform,
                meadowGrass,
                meadowRim,
                warmWood,
                darkWood,
                stakeWoodMat,
                stakeBoardMat,
                guideYellowMat,
                guideErrorMat,
                bpPrism1Mat,
                bpPrism2Mat);

            // ---------------------------------------------------------
            // FASE 3: Rombak Total -> Katapel Pelontar Bola Kardus ke Pulau 4
            // ---------------------------------------------------------
            var phase3Catapult = SetupPhase3CatapultLauncher(
                worldRoot.transform,
                managersRoot.transform,
                meadowGrass,
                meadowRim,
                stakeWoodMat,
                stakeBoardMat,
                guideYellowMat,
                guideErrorMat,
                glowCyanMat,
                bpCatCubeMat,
                bpCatBalokMat,
                bpCatBallMat);

            // ---------------------------------------------------------
            // Wire Chapter4PhaseController Sentral
            // ---------------------------------------------------------
            var ch4Ctrl = Object.FindFirstObjectByType<Chapter4PhaseController>(FindObjectsInactive.Include);
            if (ch4Ctrl != null)
            {
                var cp1 = GameObject.Find("Checkpoint_0_Start")?.GetComponent<SimpleCheckpoint>();
                var cp2 = GameObject.Find("Checkpoint_1_Phase2")?.GetComponent<SimpleCheckpoint>();
                var cp3 = GameObject.Find("Checkpoint_2_Phase3")?.GetComponent<SimpleCheckpoint>();
                ch4Ctrl.ConfigureController(
                    phase1Garden != null ? new List<Chapter4PhaseInstance> { phase1Garden } : new List<Chapter4PhaseInstance>(),
                    cp1, cp2, cp3,
                    portal: null, lockBarrier: null, statusText: null);
                ch4Ctrl.ConfigureRedesignedPhases(phase1Well, phase2Bridge, phase3Catapult, barrier1To2);
                EditorUtility.SetDirty(ch4Ctrl);
            }

            // Force left-alignment on ALL Chalkboards in Edit Mode too
            foreach (var cb in Object.FindObjectsByType<ChalkboardController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (cb == null) continue;
                foreach (var tmp in cb.GetComponentsInChildren<TextMeshPro>(true))
                {
                    if (tmp.name.Contains("Formula") || tmp.name.Contains("Feedback"))
                    {
                        tmp.alignment = TextAlignmentOptions.TopLeft;
                        EditorUtility.SetDirty(tmp);
                    }
                }
            }

            var p4Inst = GameObject.Find("Phase_4_Manager")?.GetComponent<Chapter5PhaseInstance>();
            if (p4Inst != null)
            {
                var soP4 = new SerializedObject(p4Inst);
                soP4.FindProperty("customStage1Header").stringValue = "Luas Permukaan Tabung";
                soP4.FindProperty("customStage2Header").stringValue = "Volume Tabung";
                soP4.FindProperty("customStage3Header").stringValue = "Luas Persegi Panjang";
                soP4.FindProperty("customStage1Formula").stringValue = "Tabung:\nr = {r} m\nt = {t} m\nπ = 22/7\nDitanya: Luas Permukaan";
                soP4.FindProperty("customStage2Formula").stringValue = "Tabung:\nr = {r} m\nt = {t} m\nπ = 22/7\nDitanya: Volume (V)";
                soP4.FindProperty("customStage3Formula").stringValue = "Persegi Panjang:\np = {1} m\nl = {2} m\nDitanya: Luas (L)";
                soP4.ApplyModifiedPropertiesWithoutUndo();
                p4Inst.ApplyEditModeChalkboardPreview(1, 0, false);
                EditorUtility.SetDirty(p4Inst);
            }

            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log("<color=green>[Chapter4RedesignTool]</color> Redesign Fase 1 (Kebun+Sumur), Fase 2 (CoveredBridge Prisma), dan Fase 3 (Katapel Pelontar Bola Kardus) selesai!");
            return "OK: Redesign Ch4 Fase 1, 2, 3 complete!";
        }

        // =========================================================================
        // FASE 1: KEBUN + SUMUR (PREBUILT DINDING) DIGABUNG DI PULAU 1
        // =========================================================================
        private static Chapter4PhaseInstance SetupPhase1CombinedWithWell(
            Transform worldRoot,
            Transform managersRoot,
            Material bpWellLidMat,
            Material warmWood,
            Material darkWood,
            Material glowCyanMat,
            out GameObject bridge1To2Barrier)
        {
            bridge1To2Barrier = null;

            // Widen Island_Phase1 eastwards so GardenPlot (max X=18) + Well courtyard (X=21..39) fit spaciously without crowding!
            GameObject isl1 = GameObject.Find("Island_Phase1");
            if (isl1 != null)
            {
                isl1.transform.position = new Vector3(5.5f, -0.5f, 12.0f);
                isl1.transform.localScale = new Vector3(71.0f, 1.0f, 46.0f);
                EditorUtility.SetDirty(isl1);
            }

            GameObject stage1 = GameObject.Find("Stage_Phase_1");
            if (stage1 == null)
            {
                stage1 = new GameObject("Stage_Phase_1");
                stage1.transform.SetParent(worldRoot, false);
            }

            // Locate existing WellPlot_Phase2 (in Stage_Phase_2) OR existing WellPlot_Phase1 (if already moved!)
            GameObject wellGo = GameObject.Find("WellPlot_Phase1") ?? GameObject.Find("WellPlot_Phase2");
            AnimatedWellPlot wellPlot = wellGo != null ? wellGo.GetComponent<AnimatedWellPlot>() : null;
            if (wellGo != null)
            {
                wellGo.name = "WellPlot_Phase1";
                wellGo.transform.SetParent(stage1.transform, true);
                wellGo.transform.position = new Vector3(32.5f, 0.0f, 14.5f);
                wellGo.transform.rotation = Quaternion.identity;

                if (wellPlot != null)
                {
                    var soWell = new SerializedObject(wellPlot);
                    soWell.FindProperty("startWithPrebuiltWall").boolValue = true;

                    // Update stakes: hide/clean height t label and highlight r=7 cm | d=14 cm -> Luas Penutup
                    SerializedProperty stakesProp = soWell.FindProperty("dimensionStakes");
                    if (stakesProp != null)
                    {
                        for (int i = 0; i < stakesProp.arraySize; i++)
                        {
                            var st = stakesProp.GetArrayElementAtIndex(i);
                            if (i == 0)
                            {
                                st.FindPropertyRelative("hiddenText").stringValue = "Sumur Desa\nr = 7 cm\nd = 14 cm";
                                st.FindPropertyRelative("revealedText").stringValue = "r = 7 cm\nd = 14 cm";
                            }
                            else
                            {
                                st.FindPropertyRelative("hiddenText").stringValue = "Butuh Penutup Bundar";
                                st.FindPropertyRelative("revealedText").stringValue = "Penutup Bundar\nL = π × r² (cm²)";
                            }
                        }
                    }
                    soWell.ApplyModifiedPropertiesWithoutUndo();

                    // Hide height measurement bar because user only computes circular lid now!
                    Transform guideH = wellGo.transform.Find("Well_MeasurementGuides/Guide_HeightBar");
                    if (guideH != null) guideH.gameObject.SetActive(false);
                    Transform tickB = wellGo.transform.Find("Well_MeasurementGuides/Guide_HeightTickBottom");
                    if (tickB != null) tickB.gameObject.SetActive(false);
                    Transform tickT = wellGo.transform.Find("Well_MeasurementGuides/Guide_HeightTickTop");
                    if (tickT != null) tickT.gameObject.SetActive(false);

                    wellPlot.ConfigurePrebuiltWallMode(true);
                    EditorUtility.SetDirty(wellPlot);
                }
            }

            // Hapus PaperGrid_Phase1_Well & Chalkboard_Phase1_Well -> Share PaperGrid_Phase1 & Chalkboard_Phase1!
            foreach (string oldWellUi in new[] { "PaperGrid_Phase1_Well", "Chalkboard_Phase1_Well", "Well_WaterPumpStation" })
            {
                GameObject oldObj = GameObject.Find(oldWellUi);
                if (oldObj != null) Object.DestroyImmediate(oldObj);
            }

            PaperNumberGrid sharedGrid = GameObject.Find("PaperGrid_Phase1")?.GetComponent<PaperNumberGrid>();
            ChalkboardController sharedBoard = GameObject.Find("Chalkboard_Phase1")?.GetComponent<ChalkboardController>();

            // Build Well_WaterPumpStation (Spout + Trough + 2 Blue Pump Pads beside WellPlot_Phase1)
            Material pumpBlueMat = CreateSolidMat("Mat_Ch4_WellPumpBlue", new Color(0.18f, 0.56f, 0.90f));
            Material waterCyanMat = EnsureUnlitSolidMat("Mat_Ch4_WellWaterCyan", new Color(0.24f, 0.78f, 0.96f));
            GameObject pumpStation = new GameObject("Well_WaterPumpStation");
            pumpStation.transform.SetParent(stage1.transform, false);
            pumpStation.transform.position = new Vector3(32.5f, 0f, 14.5f);

            // Spout & Stone Basin Trough on South side (-Z) of WellPlot_Phase1
            GameObject spout = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spout.name = "Well_SpoutPipe";
            spout.transform.SetParent(pumpStation.transform, false);
            spout.transform.localPosition = new Vector3(0f, 0.92f, -1.75f);
            spout.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spout.transform.localScale = new Vector3(0.26f, 0.68f, 0.26f);
            if (darkWood != null) spout.GetComponent<Renderer>().sharedMaterial = darkWood;

            GameObject basin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basin.name = "Well_WaterTrough";
            basin.transform.SetParent(pumpStation.transform, false);
            basin.transform.localPosition = new Vector3(0f, 0.26f, -3.05f);
            basin.transform.localScale = new Vector3(2.8f, 0.52f, 1.45f);
            if (warmWood != null) basin.GetComponent<Renderer>().sharedMaterial = warmWood;

            GameObject waterFill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waterFill.name = "Well_WaterFlowMesh";
            waterFill.transform.SetParent(pumpStation.transform, false);
            waterFill.transform.localPosition = new Vector3(0f, 0.48f, -3.05f);
            waterFill.transform.localScale = new Vector3(2.45f, 0.16f, 1.15f);
            Object.DestroyImmediate(waterFill.GetComponent<Collider>());
            waterFill.GetComponent<Renderer>().sharedMaterial = waterCyanMat;
            waterFill.SetActive(false);

            // Water VFX (Spout jet + Trough Splash)
            ParticleSystem spoutPs = CreateSimpleWaterPs(pumpStation.transform, "Well_SpoutVFX", new Vector3(0f, 0.90f, -2.42f), new Vector3(0f, -1.8f, -1.6f));
            ParticleSystem splashPs = CreateSimpleWaterPs(pumpStation.transform, "Well_SplashVFX", new Vector3(0f, 0.52f, -3.05f), new Vector3(0f, 2.4f, 0f));

            CatapultPumpPad wellPadL = CreateStandalonePumpPad(pumpStation.transform, "Well_Pump_L", "L", new Vector3(-2.65f, 0f, -3.05f), darkWood, pumpBlueMat, glowCyanMat);
            CatapultPumpPad wellPadR = CreateStandalonePumpPad(pumpStation.transform, "Well_Pump_R", "R", new Vector3(2.65f, 0f, -3.05f), darkWood, pumpBlueMat, glowCyanMat);

            // Configure Phase_1b_Well_Manager sharing PaperGrid_Phase1 & Chalkboard_Phase1
            GameObject wellMgrGo = GameObject.Find("Phase_1b_Well_Manager") ?? new GameObject("Phase_1b_Well_Manager");
            wellMgrGo.transform.SetParent(managersRoot, false);
            var wellPhase = GetOrAddComponent<Chapter4PhaseInstance>(wellMgrGo);
            var npc1 = GameObject.Find("NPC_Petani_1")?.GetComponent<TutorialNpc>();
            if (wellPhase != null)
            {
                var soW = new SerializedObject(wellPhase);
                soW.FindProperty("phaseIndex").intValue = 0;
                soW.FindProperty("phaseTitle").stringValue = "FASE 1B : PENUTUP SUMUR DESA";
                soW.FindProperty("npcDisplayName").stringValue = "Pak Tani Budi";
                soW.FindProperty("shapeType").enumValueIndex = (int)PhaseShapeType.CircleWell;
                soW.FindProperty("skipWellWallStage").boolValue = true;
                soW.FindProperty("shareBoardAndGridWithGarden").boolValue = true;
                soW.FindProperty("wellCoverBlueprintMat").objectReferenceValue = bpWellLidMat;
                soW.FindProperty("requireWellPumping").boolValue = true;
                soW.FindProperty("wellPumpsRequired").intValue = 4;
                soW.FindProperty("wellWaterFlowTransform").objectReferenceValue = waterFill.transform;
                soW.FindProperty("wellSpoutVfx").objectReferenceValue = spoutPs;
                soW.FindProperty("wellSplashVfx").objectReferenceValue = splashPs;

                var padsProp = soW.FindProperty("wellPumpPads");
                padsProp.ClearArray();
                padsProp.InsertArrayElementAtIndex(0);
                padsProp.GetArrayElementAtIndex(0).objectReferenceValue = wellPadL;
                padsProp.InsertArrayElementAtIndex(1);
                padsProp.GetArrayElementAtIndex(1).objectReferenceValue = wellPadR;

                soW.FindProperty("areaNumA").intValue = 7;
                soW.FindProperty("areaNumB").intValue = 7;
                soW.FindProperty("expectedPerimeterMeters").intValue = 154;
                soW.FindProperty("expectedAreaUnits").intValue = 154;
                soW.FindProperty("areaSolvedPraise").stringValue = "Mantap! Air sumur mengalir lancar — jembatan ke Pulau 2 terbuka!";
                soW.FindProperty("phaseNpc").objectReferenceValue = null; // Auto-unlocked right when Garden completes!
                soW.FindProperty("paperGrid").objectReferenceValue = sharedGrid;
                soW.FindProperty("chalkboard").objectReferenceValue = sharedBoard;
                soW.FindProperty("wellPlot").objectReferenceValue = wellPlot;
                soW.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(wellPhase);
            }

            // Update NPC_Petani_1 Dialog (Kebun -> Sumur + Pompa in Fase 1!)
            if (npc1 != null)
            {
                SetNpcDialogPages(npc1, new[]
                {
                    ("Misi Fase 1: Kebun & Sumur", "Selamat datang di Pulau 1, Poly & Olly! Pertama-tama, mari kita ukur keliling dan luas kebun agar panen kembali subur."),
                    ("Sumur & Pompa Air Desa", "Setelah kebun selesai, tantangan Sumur otomatis muncul di papan ini! Hitung Luas Penutup Sumur (L = π × r²), lalu injak Pompa Biru di dekat sumur untuk mengalirkan air!")
                });
            }

            // Build Barrier on Bridge_1to2 (lifts when Well on Island 1 finishes)
            GameObject oldB1 = GameObject.Find("Bridge_1to2_Barrier");
            if (oldB1 != null) Object.DestroyImmediate(oldB1);
            bridge1To2Barrier = BuildSimpleWoodenBarrier(worldRoot, "Bridge_1to2_Barrier", new Vector3(0f, 0f, 35.0f), warmWood, darkWood);

            return wellPhase;
        }

        // =========================================================================
        // FASE 2: COVERED PRISM BRIDGE (EKS FASE 2 CH5 -> JEMBATAN ATAP PRISMA)
        // =========================================================================
        private static Chapter5PhaseInstance SetupPhase2CoveredBridge(
            Transform worldRoot,
            Transform managersRoot,
            Material meadowGrass,
            Material meadowRim,
            Material warmWood,
            Material darkWood,
            Material stakeWoodMat,
            Material stakeBoardMat,
            Material guideYellowMat,
            Material guideErrorMat,
            Material bpPrism1Mat,
            Material bpPrism2Mat)
        {
            // 1. Rebuild Island_Phase2 as single solid grass island cleanly (Z = 46.5 .. 92.5)
            GameObject isl2 = GameObject.Find("Island_Phase2");
            if (isl2 != null) Object.DestroyImmediate(isl2);
            isl2 = CreateSolidIsland(worldRoot, "Island_Phase2", new Vector3(0f, -0.5f, 69.5f), new Vector3(54f, 1.0f, 46f), meadowGrass, meadowRim);

            // Clean old plain Bridge_2to3 plank span + CoveredBridge_Phase2 if re-running
            foreach (string oldN in new[] { "Bridge_2to3", "CoveredBridge_Phase2", "Bridge_2to3_EntranceGate" })
            {
                GameObject g = GameObject.Find(oldN);
                if (g != null) Object.DestroyImmediate(g);
            }

            GameObject stage2 = GameObject.Find("Stage_Phase_2") ?? new GameObject("Stage_Phase_2");
            stage2.transform.SetParent(worldRoot, false);

            // Reposition PaperGrid_Phase2 & Chalkboard_Phase2 cleanly on North side of Island 2 facing bridge entrance!
            PaperNumberGrid p2Grid = FindOrCloneComponent<PaperNumberGrid>(
                "PaperGrid_Phase2", "PaperGrid_Phase1", stage2.transform, new Vector3(-11.5f, 0.03f, 75.5f));
            ChalkboardController p2Board = FindOrCloneComponent<ChalkboardController>(
                "Chalkboard_Phase2", "Chalkboard_Phase1", stage2.transform, new Vector3(-11.5f, 0.0f, 82.0f));
            if (p2Board != null)
            {
                var soB = new SerializedObject(p2Board);
                soB.FindProperty("blueprintStage1Material").objectReferenceValue = bpPrism1Mat;
                soB.FindProperty("blueprintStage2Material").objectReferenceValue = bpPrism2Mat;
                soB.FindProperty("blueprintStage3Material").objectReferenceValue = null;
                soB.ApplyModifiedPropertiesWithoutUndo();
                var q = p2Board.transform.Find("BlueprintQuad")?.GetComponent<Renderer>();
                if (q != null && bpPrism1Mat != null) q.sharedMaterial = bpPrism1Mat;
                EditorUtility.SetDirty(p2Board);
            }

            // Instantiate CoveredBridge_Prism.fbx across Bridge_2to3 span (Z = 88.2 .. 109.8, centered Z = 99.0)!
            GameObject bridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoveredBridgeFbxPath);
            GameObject bridgeGo = new GameObject("CoveredBridge_Phase2");
            bridgeGo.transform.SetParent(stage2.transform, false);
            bridgeGo.transform.position = new Vector3(0f, 0.02f, 99.0f);

            GameObject bridgeModel = bridgePrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(bridgePrefab, bridgeGo.transform)
                : new GameObject("CoveredBridge_Fallback");
            bridgeModel.name = "CoveredBridge_Model";
            bridgeModel.transform.localPosition = Vector3.zero;
            bridgeModel.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            Transform wireframeTf = FindChildRecursive(bridgeModel.transform, "Bridge_Wireframe_Guide");
            Transform s1DeckTf = FindChildRecursive(bridgeModel.transform, "Stage1_BridgeDeck_And_Piers");
            Transform s1TrussTf = FindChildRecursive(bridgeModel.transform, "Stage1_Bridge_AFrameTrusses");
            Transform s1PropsTf = FindChildRecursive(bridgeModel.transform, "Stage1_Bridge_InteriorDetails");
            Transform s2RoofTf = FindChildRecursive(bridgeModel.transform, "Stage2_Bridge_PatchworkRoof");

            // Add clean walkable BoxColliders on Deck & side Curbs so players traverse CoveredBridge corridor effortlessly!
            BoxCollider mainFloorCol = null;
            if (s1DeckTf != null)
            {
                mainFloorCol = GetOrAddComponent<BoxCollider>(s1DeckTf.gameObject);
                // Remember FBX child inside -90 X has Z as Up and Y as Forward!
                mainFloorCol.center = new Vector3(0f, 0f, -0.10f);
                mainFloorCol.size = new Vector3(5.6f, 21.6f, 0.32f);

                // Side curb/railing colliders so players don't walk through sloped roof walls
                foreach (float sx in new[] { -3.15f, 3.15f })
                {
                    GameObject wallColGo = new GameObject(sx < 0 ? "WallCollider_L" : "WallCollider_R");
                    wallColGo.transform.SetParent(s1DeckTf, false);
                    wallColGo.transform.localPosition = new Vector3(sx, 0f, 1.45f);
                    var bc = wallColGo.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.55f, 16.4f, 2.8f);
                }
            }

            // Entrance mechanical wooden barrier (lifts automatically when Stage 2 Roof installs!)
            GameObject gateRoot = new GameObject("Bridge_2to3_EntranceGate");
            gateRoot.transform.SetParent(worldRoot, false);
            gateRoot.transform.position = new Vector3(0f, 0f, 89.2f);
            GameObject gateMovingBar = BuildSimpleWoodenBarrier(gateRoot.transform, "MovingGateBar", gateRoot.transform.position, warmWood, darkWood);
            gateMovingBar.transform.localPosition = Vector3.zero;
            BoxCollider gateBlocker = gateRoot.AddComponent<BoxCollider>();
            gateBlocker.center = new Vector3(0f, 1.35f, 0f);
            gateBlocker.size = new Vector3(5.6f, 2.7f, 0.55f);
            var foldingGate = gateRoot.AddComponent<Chapter5FoldingBridge>();
            foldingGate.ConfigureMechanicalGate(gateMovingBar.transform, new Transform[0], gateBlocker, 3.1f);

            // Build 4 clean 3D Dimension Stakes in front of Bridge Entrance (Z = 87.2)
            var stake0 = CreateDimensionStake(bridgeGo.transform, "BridgeStake_Alas", new Vector3(-5.2f, 0f, -11.5f), stakeWoodMat, stakeBoardMat);
            var stake1 = CreateDimensionStake(bridgeGo.transform, "BridgeStake_Tinggi", new Vector3(5.2f, 0f, -11.5f), stakeWoodMat, stakeBoardMat);
            var stake2 = CreateDimensionStake(bridgeGo.transform, "BridgeStake_Miring", new Vector3(-5.2f, 0f, -14.8f), stakeWoodMat, stakeBoardMat);
            var stake3 = CreateDimensionStake(bridgeGo.transform, "BridgeStake_Panjang", new Vector3(5.2f, 0f, -14.8f), stakeWoodMat, stakeBoardMat);

            // Configure Chapter5SolidPlot in TriangularPrism mode on CoveredBridge_Phase2!
            var solidPlot = GetOrAddComponent<Chapter5SolidPlot>(bridgeGo);
            var wireRenderers = new List<Renderer>();
            if (wireframeTf != null)
            {
                foreach (var r in wireframeTf.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = guideYellowMat;
                    wireRenderers.Add(r);
                }
            }
            solidPlot.ConfigureTentPrismPapercraft(
                wireframeTf != null ? wireframeTf.gameObject : null,
                s1DeckTf,
                s1TrussTf != null ? new List<Transform> { s1TrussTf } : new List<Transform>(),
                s1PropsTf != null ? new List<Transform> { s1PropsTf } : new List<Transform>(),
                s2RoofTf,
                new List<Transform>(),
                new List<Transform>(),
                mainFloorCol,
                wireRenderers,
                guideYellowMat,
                guideErrorMat);
            solidPlot.ConfigureStakeSlots(
                new List<TextMeshPro> { stake0 },
                new List<TextMeshPro> { stake1 },
                new List<TextMeshPro> { stake2 },
                new List<TextMeshPro> { stake3 });
            EditorUtility.SetDirty(solidPlot);

            // Convert Phase_2_Manager cleanly from Chapter4PhaseInstance -> Chapter5PhaseInstance (TriangularPrism)!
            GameObject p2MgrGo = GameObject.Find("Phase_2_Manager") ?? new GameObject("Phase_2_Manager");
            p2MgrGo.transform.SetParent(managersRoot, false);
            var oldCh4P2 = p2MgrGo.GetComponent<Chapter4PhaseInstance>();
            if (oldCh4P2 != null) Object.DestroyImmediate(oldCh4P2);
            var p2Inst = GetOrAddComponent<Chapter5PhaseInstance>(p2MgrGo);

            GameObject npc2Go = GameObject.Find("NPC_Petani_2");
            var npc2 = npc2Go != null ? npc2Go.GetComponent<TutorialNpc>() : null;
            if (npc2Go != null)
            {
                npc2Go.transform.position = new Vector3(-4.2f, 0f, 84.0f);
                npc2Go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }

            p2Inst.ConfigurePhase(
                1,
                "Jembatan Atap Prisma Segitiga (Fase 2)",
                "Pak Petugas Sari",
                Chapter5SolidType.TriangularPrism,
                npc2,
                p2Grid,
                p2Board,
                solidPlot,
                foldingGate);

            var soP2 = new SerializedObject(p2Inst);
            soP2.FindProperty("singleFixedPreset").boolValue = true;
            soP2.FindProperty("customStage1Header").stringValue = "Volume Prisma Segitiga";
            soP2.FindProperty("customStage2Header").stringValue = "Luas Permukaan Prisma Segitiga";
            soP2.FindProperty("customStage1Formula").stringValue = "Prisma Segitiga:\na = {a} m\nt1 = {t1} m\nt2 = {t2} m\nDitanya: Volume (V)";
            soP2.FindProperty("customStage2Formula").stringValue = "Prisma Segitiga:\na = {a} m,  b = {b} m\nt1 = {t1} m,  t2 = {t2} m\nDitanya: Luas Permukaan";
            soP2.FindProperty("customVolumePraise").stringValue = "Benar! Lantai cobblestone & rangka kayu jembatan dibangun!";
            soP2.FindProperty("customSurfaceAreaPraise").stringValue = "Luar biasa! Atap kardus jembatan terpasang — silakan menyeberang ke Pulau 3!";
            soP2.ApplyModifiedPropertiesWithoutUndo();
            p2Inst.ApplyPresetByIndex(0);
            p2Inst.ApplyEditModeChalkboardPreview(1, 0, false);
            EditorUtility.SetDirty(p2Inst);

            if (npc2 != null)
            {
                SetNpcDialogPages(npc2, new[]
                {
                    ("Jembatan Atap Prisma Segitiga", "Halo Poly & Olly! Jurang menuju Pulau 3 tidak memiliki jembatan. Mari kita bangun Jembatan Beratap Prisma Segitiga!"),
                    ("Tahap 1: Volume Rangka & Lantai", "Pertama, baca ukuran alas (a), tinggi segitiga (t1), dan panjang prisma (t2) pada patok. Hitung Volume prisma (V = ½ × a × t1 × t2) untuk membangun pilar, lantai, dan rangka A-frame!"),
                    ("Tahap 2: Luas Permukaan Atap", "Kedua, hitung Luas Permukaan prisma segitiga (Lp = 2×La + Ka×t2) agar atap kardus warna-warni terpasang dan gerbang terbuka ke Pulau 3!")
                });
            }

            return p2Inst;
        }

        // =========================================================================
        // FASE 3: KATAPEL JUNGKAT-JUNGKIT PELONTAR BOLA KARDUS KE PULAU 4
        // =========================================================================
        private static CatapultPhaseController SetupPhase3CatapultLauncher(
            Transform worldRoot,
            Transform managersRoot,
            Material meadowGrass,
            Material meadowRim,
            Material stakeWoodMat,
            Material stakeBoardMat,
            Material guideYellowMat,
            Material guideErrorMat,
            Material glowCyanMat,
            Material bpCatCubeMat,
            Material bpCatBalokMat,
            Material bpCatBallMat)
        {
            // Remove old PondPlot_Phase3, Bridge_3to4_Gated, Bridge_3to4_Barrier!
            foreach (string oldN in new[] { "PondPlot_Phase3", "Bridge_3to4_Gated", "Bridge_3to4_Barrier", "CatapultLauncher_Phase3" })
            {
                GameObject g = GameObject.Find(oldN);
                if (g != null) Object.DestroyImmediate(g);
            }

            // Rebuild Island_Phase3 cleanly as a single solid grass island (Z = 105.5 .. 161.5, zero hole!)
            GameObject isl3 = GameObject.Find("Island_Phase3");
            if (isl3 != null) Object.DestroyImmediate(isl3);
            isl3 = CreateSolidIsland(worldRoot, "Island_Phase3", new Vector3(0f, -0.5f, 133.5f), new Vector3(56f, 1.0f, 56f), meadowGrass, meadowRim);

            GameObject stage3 = GameObject.Find("Stage_Phase_3") ?? new GameObject("Stage_Phase_3");
            stage3.transform.SetParent(worldRoot, false);

            PaperNumberGrid p3Grid = FindOrCloneComponent<PaperNumberGrid>(
                "PaperGrid_Phase3", "PaperGrid_Phase1", stage3.transform, new Vector3(-13.5f, 0.03f, 124.5f));
            ChalkboardController p3Board = FindOrCloneComponent<ChalkboardController>(
                "Chalkboard_Phase3", "Chalkboard_Phase1", stage3.transform, new Vector3(-13.5f, 0.0f, 131.5f));

            GameObject npc3Go = GameObject.Find("NPC_Petani_3");
            var npc3 = npc3Go != null ? npc3Go.GetComponent<TutorialNpc>() : null;
            if (npc3Go != null)
            {
                npc3Go.transform.position = new Vector3(-6.2f, 0f, 120.5f);
                npc3Go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }

            // Instantiate CatapultLauncher_Rigged.fbx at (3.5, 0, 141.5) facing North (+Z toward Island 4!)
            GameObject catRoot = new GameObject("CatapultLauncher_Phase3");
            catRoot.transform.SetParent(stage3.transform, false);
            catRoot.transform.position = new Vector3(3.5f, 0f, 141.5f);

            GameObject facingPivot = new GameObject("Catapult_FacingParent");
            facingPivot.transform.SetParent(catRoot.transform, false);
            facingPivot.transform.localRotation = Quaternion.identity;

            GameObject catPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CatapultFbxPath);
            GameObject catModel = catPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(catPrefab, facingPivot.transform)
                : new GameObject("Catapult_Fallback");
            catModel.name = "Catapult_ModelInstance";
            MakeCatapultMaterialsDoubleSided(catModel);

            // Find all named Blender bones & nodes cleanly!
            Transform wireTf = FindChildRecursive(catModel.transform, "Catapult_Wireframe_Guide");
            Transform armPivot = FindChildRecursive(catModel.transform, "Catapult_SeesawArm_Pivot");
            Transform fulcrumTf = FindChildRecursive(catModel.transform, "Catapult_FulcrumStand_Base");
            Transform cubeAnchor = FindChildRecursive(catModel.transform, "Catapult_CubeWeight_Anchor");
            Transform cubeShell = FindChildRecursive(catModel.transform, "Catapult_CubeWeightBox_Shell");
            Transform cubeSacks = FindChildRecursive(catModel.transform, "Catapult_CubeWeight_Sacks");
            Transform armBalok = FindChildRecursive(catModel.transform, "Catapult_Arm_BalokShell");
            Transform ballCradle = FindChildRecursive(catModel.transform, "Catapult_BallCradle_Ring");
            Transform ballRoot = FindChildRecursive(catModel.transform, "Catapult_BallCapsule_Root");
            Transform ballDoorPiv = FindChildRecursive(catModel.transform, "BallDoor_HingePivot");

            Transform pumpL = FindChildRecursive(catModel.transform, "Catapult_Pump_L");
            Transform pumpR = FindChildRecursive(catModel.transform, "Catapult_Pump_R");
            Transform hoseL = FindChildRecursive(catModel.transform, "Catapult_BlueHose_L");
            Transform hoseR = FindChildRecursive(catModel.transform, "Catapult_BlueHose_R");
            Transform bellowsPlunger = FindChildRecursive(catModel.transform, "Bellows_TopPlungerBone");
            Transform bellowsBase = FindChildRecursive(catModel.transform, "Bellows_BasePlate");
            Transform needlePiv = FindChildRecursive(catModel.transform, "Manometer_NeedlePivot");
            Transform manometerStand = FindChildRecursive(catModel.transform, "Manometer_StandAndDial");
            Transform exhaustLeverPiv = FindChildRecursive(catModel.transform, "Exhaust_RedLeverPivot");
            Transform exhaustHousing = FindChildRecursive(catModel.transform, "ExhaustValve_Housing");
            Transform triggerRope = FindChildRecursive(catModel.transform, "Catapult_TriggerRope");
            if (triggerRope != null) Object.DestroyImmediate(triggerRope.gameObject);

            // Add solid colliders on Fulcrum stand, Bellows base, Manometer & Pumps!
            if (fulcrumTf != null)
            {
                foreach (float sx in new[] { -1.45f, 1.45f })
                {
                    var legColGo = new GameObject(sx < 0 ? "FulcrumLegCollider_L" : "FulcrumLegCollider_R");
                    legColGo.transform.SetParent(fulcrumTf, false);
                    legColGo.transform.localPosition = new Vector3(sx, 0f, 1.6f);
                    var bc = legColGo.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.55f, 4.6f, 3.3f);
                }
            }
            if (bellowsBase != null)
            {
                var bb = GetOrAddComponent<BoxCollider>(bellowsBase.gameObject);
                bb.center = new Vector3(0f, 0f, 0.2f);
                bb.size = new Vector3(2.4f, 2.4f, 0.45f);
            }
            if (manometerStand != null)
            {
                var mc = GetOrAddComponent<BoxCollider>(manometerStand.gameObject);
                mc.center = new Vector3(0f, 0f, 1.1f);
                mc.size = new Vector3(1.1f, 0.6f, 2.2f);
            }
            if (exhaustHousing != null)
            {
                var ec = GetOrAddComponent<BoxCollider>(exhaustHousing.gameObject);
                ec.center = new Vector3(0f, 0f, 0.4f);
                ec.size = new Vector3(1.0f, 0.9f, 0.9f);
            }

            // Setup Walkable Colliders + CatapultPumpPad on Pump_L & Pump_R
            CatapultPumpPad padL = SetupPumpHierarchy(pumpL, "L", hoseL, glowCyanMat);
            CatapultPumpPad padR = SetupPumpHierarchy(pumpR, "R", hoseR, glowCyanMat);

            // Style wireframe renderers cleanly
            var wireRends = new List<Renderer>();
            if (wireTf != null)
            {
                foreach (var r in wireTf.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = guideYellowMat;
                    wireRends.Add(r);
                }
            }

            // Build 3 clean 3D Dimension Stakes flanking Catapult! (Ball at South -Z, Cube & Pumps at North +Z)
            TextMeshPro sCube = CreateDimensionStake(catRoot.transform, "CatapultStake_Cube", new Vector3(-5.6f, 0f, 4.8f), stakeWoodMat, stakeBoardMat);
            TextMeshPro sBalok = CreateDimensionStake(catRoot.transform, "CatapultStake_Balok", new Vector3(3.8f, 0f, 0.2f), stakeWoodMat, stakeBoardMat);
            TextMeshPro sBall = CreateDimensionStake(catRoot.transform, "CatapultStake_Ball", new Vector3(4.2f, 0f, -4.6f), stakeWoodMat, stakeBoardMat);

            // Remove old Phase_3_Manager Chapter4PhaseInstance and attach CatapultPhaseController on Phase_3_Manager
            GameObject p3MgrGo = GameObject.Find("Phase_3_Manager") ?? new GameObject("Phase_3_Manager");
            p3MgrGo.transform.SetParent(managersRoot, false);
            var oldP3 = p3MgrGo.GetComponent<Chapter4PhaseInstance>();
            if (oldP3 != null) Object.DestroyImmediate(oldP3);

            var catCtrl = GetOrAddComponent<CatapultPhaseController>(p3MgrGo);
            var hud = GetOrAddComponent<CatapultFigcraftHUD>(p3MgrGo);
            var cp4 = GameObject.Find("Checkpoint_3_Phase4")?.GetComponent<SimpleCheckpoint>();

            var soC = new SerializedObject(catCtrl);
            if (p3Board != null && bpCatCubeMat != null)
            {
                var q3 = p3Board.transform.Find("BlueprintQuad")?.GetComponent<Renderer>();
                if (q3 != null) q3.sharedMaterial = bpCatCubeMat;
                var soB3 = new SerializedObject(p3Board);
                soB3.FindProperty("blueprintStage1Material").objectReferenceValue = bpCatCubeMat;
                soB3.FindProperty("blueprintStage2Material").objectReferenceValue = bpCatBalokMat;
                soB3.FindProperty("blueprintStage3Material").objectReferenceValue = bpCatBallMat;
                soB3.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(p3Board);
            }
            soC.FindProperty("phaseNpc").objectReferenceValue = npc3;
            soC.FindProperty("paperGrid").objectReferenceValue = p3Grid;
            soC.FindProperty("chalkboard").objectReferenceValue = p3Board;
            soC.FindProperty("targetIsland4Checkpoint").objectReferenceValue = cp4;
            soC.FindProperty("figcraftHud").objectReferenceValue = hud;

            soC.FindProperty("stage1CubeBlueprintMat").objectReferenceValue = bpCatCubeMat;
            soC.FindProperty("stage2BalokBlueprintMat").objectReferenceValue = bpCatBalokMat;
            soC.FindProperty("stage3BallBlueprintMat").objectReferenceValue = bpCatBallMat;

            soC.FindProperty("catapultModelRoot").objectReferenceValue = facingPivot.transform;
            soC.FindProperty("wireframeGuideRoot").objectReferenceValue = wireTf != null ? wireTf.gameObject : null;
            soC.FindProperty("wireframeNormalMat").objectReferenceValue = guideYellowMat;
            soC.FindProperty("wireframeErrorMat").objectReferenceValue = guideErrorMat;
            SetRendererList(soC.FindProperty("wireframeRenderers"), wireRends);

            soC.FindProperty("seesawArmPivot").objectReferenceValue = armPivot;
            soC.FindProperty("cubeWeightAnchor").objectReferenceValue = cubeAnchor;
            soC.FindProperty("cubeBoxShellGo").objectReferenceValue = cubeShell != null ? cubeShell.gameObject : null;
            soC.FindProperty("cubeWeightSacksGo").objectReferenceValue = cubeSacks != null ? cubeSacks.gameObject : null;
            soC.FindProperty("armBalokShellGo").objectReferenceValue = armBalok != null ? armBalok.gameObject : null;
            soC.FindProperty("ballCradleRingGo").objectReferenceValue = ballCradle != null ? ballCradle.gameObject : null;
            soC.FindProperty("ballCapsuleRoot").objectReferenceValue = ballRoot;
            soC.FindProperty("ballDoorHingePivot").objectReferenceValue = ballDoorPiv;

            soC.FindProperty("pumpLeft").objectReferenceValue = padL;
            soC.FindProperty("pumpRight").objectReferenceValue = padR;
            soC.FindProperty("bellowsTopPlungerBone").objectReferenceValue = bellowsPlunger;
            soC.FindProperty("manometerNeedlePivot").objectReferenceValue = needlePiv;
            soC.FindProperty("exhaustRedLeverPivot").objectReferenceValue = exhaustLeverPiv;
            soC.FindProperty("exhaustHornTransform").objectReferenceValue = exhaustHousing;

            SetTmpList(soC.FindProperty("cubeStakeLabels"), new[] { sCube });
            SetTmpList(soC.FindProperty("balokStakeLabels"), new[] { sBalok });
            SetTmpList(soC.FindProperty("ballStakeLabels"), new[] { sBall });
            SetGoList(soC.FindProperty("cubeStakeObjects"), new[] { sCube.transform.parent.gameObject });
            SetGoList(soC.FindProperty("balokStakeObjects"), new[] { sBalok.transform.parent.gameObject });
            SetGoList(soC.FindProperty("ballStakeObjects"), new[] { sBall.transform.parent.gameObject });

            soC.FindProperty("island4LandingWorldPos").vector3Value = new Vector3(0f, 1.55f, 181.0f);
            soC.ApplyModifiedPropertiesWithoutUndo();
            catCtrl.UpdateStakeLabels();
            EditorUtility.SetDirty(catCtrl);

            if (npc3 != null)
            {
                SetNpcDialogPages(npc3, new[]
                {
                    ("Misi Fase 3: Katapel Bola Kardus!", "Oh tidak, jembatan ke Pulau 4 terputus oleh danau luas! Untunglah tiang poros katapel raksasa sudah berdiri di depan kita."),
                    ("Rakit 3 Komponen Utama", "Kalian cukup merakit 3 komponen: (1) Kotak Pemberat Kubus terbuka berisi karung (V = s³), (2) Lapisan Lengan Pelontar Balok (Lp Balok), dan (3) Kapsul Bola Pelindung berpintu bundar (Lp Bola = 4πr²)!"),
                    ("Kokang Pompa & Meluncur!", "Setelah dirakit, lompat bergantian di 2 Pompa Biru agar dongkrak akordeon naik. Saat tekanan mencapai 100%, tekan X dekat Kapsul Bola untuk masuk dan meluncur ke Pulau 4!")
                });
                int dummyMissing = 0;
                PolyAndOlly.EditorTools.TearawayMateriUnityIntegrator.ApplyChapter4NpcMaterial(npc3, ref dummyMissing);
            }

            return catCtrl;
        }

        private static CatapultPumpPad SetupPumpHierarchy(Transform pumpRoot, string tag, Transform hoseTf, Material haloMat)
        {
            if (pumpRoot == null) return null;
            Transform baseTf = FindChildRecursive(pumpRoot, $"PumpBase_{tag}");
            Transform capTf = FindChildRecursive(pumpRoot, $"PumpCap_{tag}");

            if (baseTf != null)
            {
                var bc = GetOrAddComponent<BoxCollider>(baseTf.gameObject);
                bc.center = new Vector3(0f, 0f, 0.42f);
                bc.size = new Vector3(1.85f, 1.85f, 0.85f);
            }
            if (capTf != null)
            {
                var cc = GetOrAddComponent<BoxCollider>(capTf.gameObject);
                cc.center = new Vector3(0f, 0f, 0.82f);
                cc.size = new Vector3(1.75f, 1.75f, 0.32f);
            }

            GameObject halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            halo.name = $"PumpHalo_{tag}";
            halo.transform.SetParent(pumpRoot, false);
            halo.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            halo.transform.localScale = new Vector3(2.4f, 0.04f, 2.4f);
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            if (haloMat != null) halo.GetComponent<Renderer>().sharedMaterial = haloMat;

            var pad = GetOrAddComponent<CatapultPumpPad>(pumpRoot.gameObject);
            pad.ConfigurePad(tag, baseTf, capTf, hoseTf, halo.transform);
            EditorUtility.SetDirty(pad);
            return pad;
        }

        // =========================================================================
        // SHARED SCENE BUILDERS & HELPERS
        // =========================================================================
        private static GameObject CreateSolidIsland(Transform parent, string name, Vector3 pos, Vector3 scale, Material grassMat, Material rimMat)
        {
            GameObject isl = GameObject.CreatePrimitive(PrimitiveType.Cube);
            isl.name = name;
            isl.transform.SetParent(parent, false);
            isl.transform.position = pos;
            isl.transform.localScale = scale;
            if (grassMat != null) isl.GetComponent<Renderer>().sharedMaterial = grassMat;

            GameObject under = GameObject.CreatePrimitive(PrimitiveType.Cube);
            under.name = $"{name}_EarthUnder";
            under.transform.SetParent(isl.transform, false);
            under.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            under.transform.localScale = new Vector3(1.01f, 0.75f, 1.01f);
            Object.DestroyImmediate(under.GetComponent<Collider>());
            if (rimMat != null) under.GetComponent<Renderer>().sharedMaterial = rimMat;

            return isl;
        }

        private static GameObject BuildSimpleWoodenBarrier(Transform parent, string name, Vector3 worldPos, Material warmWood, Material darkWood)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = sx < 0 ? "Post_L" : "Post_R";
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = new Vector3(sx * 2.65f, 1.20f, 0f);
                post.transform.localScale = new Vector3(0.24f, 2.40f, 0.24f);
                if (darkWood != null) post.GetComponent<Renderer>().sharedMaterial = darkWood;
            }
            foreach (float yBar in new[] { 0.88f, 1.72f })
            {
                GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = $"Crossbar_{yBar:F1}";
                bar.transform.SetParent(root.transform, false);
                bar.transform.localPosition = new Vector3(0f, yBar, 0f);
                bar.transform.localScale = new Vector3(5.45f, 0.30f, 0.16f);
                if (warmWood != null) bar.GetComponent<Renderer>().sharedMaterial = warmWood;
            }

            var boxCol = root.AddComponent<BoxCollider>();
            boxCol.center = new Vector3(0f, 1.25f, 0f);
            boxCol.size = new Vector3(5.5f, 2.5f, 0.45f);
            return root;
        }

        private static TextMeshPro CreateDimensionStake(Transform parent, string name, Vector3 localPos, Material woodMat, Material boardMat)
        {
            GameObject stake = new GameObject(name);
            stake.transform.SetParent(parent, false);
            stake.transform.localPosition = localPos;

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(stake.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.96f, 0f);
            post.transform.localScale = new Vector3(0.14f, 1.92f, 0.14f);
            if (woodMat != null) post.GetComponent<Renderer>().sharedMaterial = woodMat;

            GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = "SignPlate";
            sign.transform.SetParent(stake.transform, false);
            sign.transform.localPosition = new Vector3(0f, 1.82f, 0f);
            sign.transform.localScale = new Vector3(3.6f, 1.55f, 0.14f);
            if (boardMat != null) sign.GetComponent<Renderer>().sharedMaterial = boardMat;

            GameObject txtGo = new GameObject("StakeText");
            txtGo.transform.SetParent(stake.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 1.82f, -0.09f);
            var tmp = txtGo.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 2.8f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.14f, 0.10f, 0.08f, 1f);
            tmp.rectTransform.sizeDelta = new Vector2(3.4f, 1.45f);
            tmp.text = "Patok";
            return tmp;
        }

        private static void MakeCatapultMaterialsDoubleSided(GameObject root)
        {
            if (root == null) return;
            string dsDir = $"{Ch4MatDir}/CatapultDoubleSided";
            if (!AssetDatabase.IsValidFolder(dsDir))
            {
                AssetDatabase.CreateFolder(Ch4MatDir, "CatapultDoubleSided");
            }
            var cache = new Dictionary<Material, Material>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null) continue;
                    if (!cache.TryGetValue(src, out Material dsMat))
                    {
                        string safeName = src.name.Replace("/", "_").Replace("\\", "_").Replace(" ", "_");
                        string dsPath = $"{dsDir}/Mat_DS_{safeName}.mat";
                        dsMat = AssetDatabase.LoadAssetAtPath<Material>(dsPath);
                        if (dsMat == null)
                        {
                            dsMat = new Material(src);
                            dsMat.name = $"Mat_DS_{safeName}";
                            AssetDatabase.CreateAsset(dsMat, dsPath);
                        }
                        dsMat.SetFloat("_Cull", 0f);
                        dsMat.SetInt("_Cull", 0);
                        dsMat.doubleSidedGI = true;
                        EditorUtility.SetDirty(dsMat);
                        cache[src] = dsMat;
                    }
                    mats[i] = dsMat;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static CatapultPumpPad CreateStandalonePumpPad(
            Transform parent,
            string name,
            string tag,
            Vector3 localPos,
            Material baseMat,
            Material capMat,
            Material haloMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            GameObject baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.name = $"WellPumpBase_{tag}";
            baseGo.transform.SetParent(root.transform, false);
            baseGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            baseGo.transform.localScale = new Vector3(1.55f, 0.22f, 1.55f);
            if (baseMat != null) baseGo.GetComponent<Renderer>().sharedMaterial = baseMat;

            GameObject capGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            capGo.name = $"WellPumpCap_{tag}";
            capGo.transform.SetParent(root.transform, false);
            capGo.transform.localPosition = new Vector3(0f, 0.54f, 0f);
            capGo.transform.localScale = new Vector3(1.32f, 0.14f, 1.32f);
            if (capMat != null) capGo.GetComponent<Renderer>().sharedMaterial = capMat;

            GameObject halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            halo.name = $"WellPumpHalo_{tag}";
            halo.transform.SetParent(root.transform, false);
            halo.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            halo.transform.localScale = new Vector3(2.05f, 0.03f, 2.05f);
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            if (haloMat != null) halo.GetComponent<Renderer>().sharedMaterial = haloMat;

            var pad = root.AddComponent<CatapultPumpPad>();
            pad.ConfigurePad(tag, baseGo.transform, capGo.transform, null, halo.transform);
            var so = new SerializedObject(pad);
            so.FindProperty("capLocalHeightOffset").floatValue = 0.68f;
            so.FindProperty("detectionRadius").floatValue = 1.05f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return pad;
        }

        private static ParticleSystem CreateSimpleWaterPs(Transform parent, string name, Vector3 localPos, Vector3 vel)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(vel.magnitude * 0.7f, vel.magnitude * 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = new Color(0.42f, 0.88f, 1.0f, 0.90f);
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 24f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 18f;
            sh.radius = 0.16f;
            go.transform.localRotation = vel.sqrMagnitude > 0.01f ? Quaternion.LookRotation(vel.normalized) : Quaternion.identity;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                if (s != null)
                {
                    var m = new Material(s);
                    m.color = new Color(0.42f, 0.88f, 1.0f, 0.90f);
                    r.sharedMaterial = m;
                }
            }
            return ps;
        }

        private static T FindOrCloneComponent<T>(string targetName, string cloneSourceName, Transform parent, Vector3 worldPos) where T : Component
        {
            GameObject existing = GameObject.Find(targetName);
            if (existing != null)
            {
                existing.transform.SetParent(parent, false);
                existing.transform.position = worldPos;
                return existing.GetComponent<T>();
            }
            GameObject src = GameObject.Find(cloneSourceName);
            if (src == null) return null;
            GameObject clone = Object.Instantiate(src, worldPos, Quaternion.identity, parent);
            clone.name = targetName;
            return clone.GetComponent<T>();
        }

        private static void SetNpcDialogPages(TutorialNpc npc, (string title, string content)[] pageData)
        {
            if (npc == null) return;
            var so = new SerializedObject(npc);
            var prop = so.FindProperty("pages");
            if (prop != null)
            {
                prop.ClearArray();
                for (int i = 0; i < pageData.Length; i++)
                {
                    prop.InsertArrayElementAtIndex(i);
                    var el = prop.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("pageTitle").stringValue = pageData[i].title;
                    el.FindPropertyRelative("pageContent").stringValue = pageData[i].content;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            int dummy = 0;
            TearawayMateriUnityIntegrator.ApplyChapter4NpcMaterial(npc, ref dummy);
            EditorUtility.SetDirty(npc);
            if (PrefabUtility.IsPartOfPrefabInstance(npc))
                PrefabUtility.RecordPrefabInstancePropertyModifications(npc);
        }

        private static Material EnsureBlueprintMat(string matName, string texPath)
        {
            string matPath = $"{Ch4MatDir}/{matName}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (m == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, matPath);
            }
            if (tex != null) m.mainTexture = tex;
            m.color = Color.white;
            m.renderQueue = 2950;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material EnsureUnlitSolidMat(string matName, Color col)
        {
            string matPath = $"{Ch4MatDir}/{matName}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, matPath);
            }
            m.color = col;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateSolidMat(string matName, Color col)
        {
            string matPath = $"{Ch4MatDir}/{matName}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                m = new Material(s);
                AssetDatabase.CreateAsset(m, matPath);
            }
            m.color = col;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        private static void SetRendererList(SerializedProperty prop, List<Renderer> list)
        {
            prop.ClearArray();
            for (int i = 0; i < list.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
        }

        private static void SetTmpList(SerializedProperty prop, TextMeshPro[] list)
        {
            prop.ClearArray();
            for (int i = 0; i < list.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
        }

        private static void SetGoList(SerializedProperty prop, GameObject[] list)
        {
            prop.ClearArray();
            for (int i = 0; i < list.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
        }
    }
}
#endif
