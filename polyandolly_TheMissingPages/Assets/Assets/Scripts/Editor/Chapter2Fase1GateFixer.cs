using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Editor tool to configure and fix all 8 gate rows in Chapter 2 Revisi Fase 1.
    /// Ensures every row has:
    /// - 1 Gate for Start Station button (Kubus, Bola, or Kerucut) for Player 1 ride
    /// - 1 Gate for End Station button (Balok, Tabung, or Prisma) for Player 2 ride
    /// - 1 Static Torus gate obstacle
    /// </summary>
    public static class Chapter2Fase1GateFixer
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        public const string FourRowsPrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Gate_Section_4Rows_BangunRuang.prefab";
        public const string BangunRuangPrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Capsule_Ride_Section_BangunRuang.prefab";

        [MenuItem("Tools/Poly & Olly/Fix Chapter 2 Revisi Fase 1 Gates and Buttons", priority = 18)]
        public static void FixGatesAndButtons()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var sectionGO = GameObject.Find("Capsule_Ride_Section");
            if (sectionGO == null)
            {
                Debug.LogError("[Chapter2Fase1GateFixer] Capsule_Ride_Section tidak ditemukan di scene!");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(sectionGO, "Fix Chapter 2 Revisi Fase 1 Gates & Buttons");

            // 1. Reconfigure Row 4
            ReconfigureGateObject(sectionGO, "Gate_Row4_Torus_Left", "Gate_Row4_Torus", BangunRuangType.Torus, 0, true);
            ReconfigureGateObject(sectionGO, "Gate_Row4_Torus_Center", "Gate_Row4_Balok", BangunRuangType.Balok, 1, false);
            ReconfigureGateObject(sectionGO, "Gate_Row4_Clear_Right", "Gate_Row4_Kubus", BangunRuangType.Kubus, 2, false);

            // 2. Reconfigure Row 8
            ReconfigureGateObject(sectionGO, "Gate_Row8_Torus_Left", "Gate_Row8_Torus", BangunRuangType.Torus, 0, true);
            ReconfigureGateObject(sectionGO, "Gate_Row8_Torus_Center", "Gate_Row8_Tabung", BangunRuangType.Tabung, 1, false);
            ReconfigureGateObject(sectionGO, "Gate_Row8_Clear_Right", "Gate_Row8_Bola", BangunRuangType.Bola, 2, false);

            // Also check if alternate names exist in Row 4 or 8
            ReconfigureGateObject(sectionGO, "Gate_Row4_Torus", "Gate_Row4_Torus", BangunRuangType.Torus, 0, true);
            ReconfigureGateObject(sectionGO, "Gate_Row4_Balok", "Gate_Row4_Balok", BangunRuangType.Balok, 1, false);
            ReconfigureGateObject(sectionGO, "Gate_Row4_Kubus", "Gate_Row4_Kubus", BangunRuangType.Kubus, 2, false);

            ReconfigureGateObject(sectionGO, "Gate_Row8_Torus", "Gate_Row8_Torus", BangunRuangType.Torus, 0, true);
            ReconfigureGateObject(sectionGO, "Gate_Row8_Tabung", "Gate_Row8_Tabung", BangunRuangType.Tabung, 1, false);
            ReconfigureGateObject(sectionGO, "Gate_Row8_Bola", "Gate_Row8_Bola", BangunRuangType.Bola, 2, false);

            // 3. Connect Buttons
            WireStationButtons(sectionGO);

            // 4. Update Coop Manager
            UpdateCoopManager(sectionGO);

            // 5. Update Prefab: Gate_Section_4Rows_BangunRuang
            Update4RowsPrefab(sectionGO);

            // 6. Update Prefab: Capsule_Ride_Section_BangunRuang
            UpdateCapsuleSectionPrefab(sectionGO);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=lime>[Chapter2Fase1GateFixer]</color> SUKSES! Seluruh 8 deret gate dan 6 tombol stasiun berhasil diperbaiki dan disimpan.");
        }

        private static void ReconfigureGateObject(
            GameObject sectionGO,
            string searchName,
            string targetName,
            BangunRuangType shape,
            int lane,
            bool isStatic)
        {
            Transform gateTr = sectionGO.transform.Find(searchName);
            if (gateTr == null) return;

            gateTr.name = targetName;
            var gate = gateTr.GetComponent<RotatingBarrierGate>();
            if (gate == null) gate = gateTr.gameObject.AddComponent<RotatingBarrierGate>();

            var so = new SerializedObject(gate);
            so.FindProperty("onLane").intValue = lane;
            so.FindProperty("isStaticLockedGate").boolValue = isStatic;
            so.FindProperty("useBangunRuang").boolValue = true;
            so.FindProperty("bangunRuangType").enumValueIndex = (int)shape;

            Color templateCol = BangunRuangMetadata.GetTemplateColor(shape);
            so.FindProperty("shapeColor").colorValue = isStatic ? new Color(0.75f, 0.15f, 0.18f, 1.0f) : templateCol;
            so.ApplyModifiedProperties();

            Transform arm = gate.BarrierArm;
            if (arm == null) arm = gateTr.Find("Gate_Arm") ?? gateTr.Find("Arm_Pivot");
            if (arm != null)
            {
                arm.localRotation = Quaternion.identity;

                Transform existingModel = arm.Find("Model_BangunRuang");
                if (existingModel != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingModel.gameObject);
                }

                string fbxPath = BangunRuangMetadata.GetFbxAssetPath(shape);
                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxAsset != null)
                {
                    GameObject modelGO = UnityEngine.Object.Instantiate(fbxAsset, arm);
                    modelGO.name = "Model_BangunRuang";
                    modelGO.transform.localPosition = new Vector3(1.35f, -1.05f, 0f);
                    modelGO.transform.localRotation = BangunRuangMetadata.GetDefaultLocalRotation(shape);
                    modelGO.transform.localScale = BangunRuangMetadata.GetDefaultLocalScale(shape);

                    var waveAnim = modelGO.AddComponent<BangunRuangWaveFloat>();
                    waveAnim.LaneIndex = lane;
                    waveAnim.EnsureAnchor();

                    foreach (var c in modelGO.GetComponentsInChildren<Collider>(true))
                    {
                        UnityEngine.Object.DestroyImmediate(c);
                    }
                }
            }

            gate.UpdateVisualState();
        }

        private static void WireStationButtons(GameObject sectionGO)
        {
            var startPlatform = sectionGO.transform.Find("Start_Station_Platform");
            var endPlatform = sectionGO.transform.Find("End_Station_Platform");

            if (startPlatform != null)
            {
                SetupButtonGates(startPlatform, "Button_Kubus", sectionGO, "Gate_Row1_Kubus", new[] { "Gate_Row4_Kubus", "Gate_Row5_Kubus" });
                SetupButtonGates(startPlatform, "Button_Bola", sectionGO, "Gate_Row2_Bola", new[] { "Gate_Row6_Bola", "Gate_Row8_Bola" });
                SetupButtonGates(startPlatform, "Button_Kerucut", sectionGO, "Gate_Row3_Kerucut", new[] { "Gate_Row7_Kerucut" });
            }

            if (endPlatform != null)
            {
                SetupButtonGates(endPlatform, "Button_Balok", sectionGO, "Gate_Row1_Balok", new[] { "Gate_Row4_Balok", "Gate_Row5_Balok" });
                SetupButtonGates(endPlatform, "Button_Tabung", sectionGO, "Gate_Row2_Tabung", new[] { "Gate_Row6_Tabung", "Gate_Row8_Tabung" });
                SetupButtonGates(endPlatform, "Button_Prisma", sectionGO, "Gate_Row3_Prisma", new[] { "Gate_Row7_Prisma" });
            }
        }

        private static void SetupButtonGates(
            Transform platform,
            string buttonName,
            GameObject sectionGO,
            string primaryGateName,
            string[] additionalGateNames)
        {
            Transform btnTr = platform.Find(buttonName);
            if (btnTr == null) return;

            var btn = btnTr.GetComponent<ShapePressureButton>();
            if (btn == null) return;

            var so = new SerializedObject(btn);

            Transform primGateTr = sectionGO.transform.Find(primaryGateName);
            RotatingBarrierGate primGate = primGateTr != null ? primGateTr.GetComponent<RotatingBarrierGate>() : null;
            so.FindProperty("linkedGate").objectReferenceValue = primGate;

            var addProp = so.FindProperty("additionalLinkedGates");
            addProp.ClearArray();
            int idx = 0;
            foreach (var addName in additionalGateNames)
            {
                Transform addGateTr = sectionGO.transform.Find(addName);
                if (addGateTr != null)
                {
                    var addGate = addGateTr.GetComponent<RotatingBarrierGate>();
                    if (addGate != null)
                    {
                        addProp.InsertArrayElementAtIndex(idx);
                        addProp.GetArrayElementAtIndex(idx).objectReferenceValue = addGate;
                        idx++;
                    }
                }
            }

            so.ApplyModifiedProperties();
            btn.RefreshShapeLabel();
        }

        private static void UpdateCoopManager(GameObject sectionGO)
        {
            var coop = sectionGO.GetComponent<CapsuleRideCoopManager>();
            if (coop == null) return;

            var so = new SerializedObject(coop);
            so.FindProperty("useDynamicLists").boolValue = true;

            string[] trip1GateNames = new[]
            {
                "Gate_Row1_Kubus",
                "Gate_Row2_Bola",
                "Gate_Row3_Kerucut",
                "Gate_Row4_Kubus",
                "Gate_Row5_Kubus",
                "Gate_Row6_Bola",
                "Gate_Row7_Kerucut",
                "Gate_Row8_Bola"
            };

            string[] trip2GateNames = new[]
            {
                "Gate_Row1_Balok",
                "Gate_Row2_Tabung",
                "Gate_Row3_Prisma",
                "Gate_Row4_Balok",
                "Gate_Row5_Balok",
                "Gate_Row6_Tabung",
                "Gate_Row7_Prisma",
                "Gate_Row8_Tabung"
            };

            var t1GatesProp = so.FindProperty("trip1Gates");
            t1GatesProp.ClearArray();
            for (int i = 0; i < trip1GateNames.Length; i++)
            {
                Transform gTr = sectionGO.transform.Find(trip1GateNames[i]);
                if (gTr != null)
                {
                    t1GatesProp.InsertArrayElementAtIndex(i);
                    t1GatesProp.GetArrayElementAtIndex(i).objectReferenceValue = gTr.GetComponent<RotatingBarrierGate>();
                }
            }

            var t2GatesProp = so.FindProperty("trip2Gates");
            t2GatesProp.ClearArray();
            for (int i = 0; i < trip2GateNames.Length; i++)
            {
                Transform gTr = sectionGO.transform.Find(trip2GateNames[i]);
                if (gTr != null)
                {
                    t2GatesProp.InsertArrayElementAtIndex(i);
                    t2GatesProp.GetArrayElementAtIndex(i).objectReferenceValue = gTr.GetComponent<RotatingBarrierGate>();
                }
            }

            var startPlatform = sectionGO.transform.Find("Start_Station_Platform");
            if (startPlatform != null)
            {
                var t1BtnsProp = so.FindProperty("trip1Buttons");
                t1BtnsProp.ClearArray();
                string[] b1Names = { "Button_Kubus", "Button_Bola", "Button_Kerucut" };
                for (int i = 0; i < b1Names.Length; i++)
                {
                    Transform bTr = startPlatform.Find(b1Names[i]);
                    if (bTr != null)
                    {
                        t1BtnsProp.InsertArrayElementAtIndex(i);
                        t1BtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = bTr.GetComponent<ShapePressureButton>();
                    }
                }
            }

            var endPlatform = sectionGO.transform.Find("End_Station_Platform");
            if (endPlatform != null)
            {
                var t2BtnsProp = so.FindProperty("trip2Buttons");
                t2BtnsProp.ClearArray();
                string[] b2Names = { "Button_Balok", "Button_Tabung", "Button_Prisma" };
                for (int i = 0; i < b2Names.Length; i++)
                {
                    Transform bTr = endPlatform.Find(b2Names[i]);
                    if (bTr != null)
                    {
                        t2BtnsProp.InsertArrayElementAtIndex(i);
                        t2BtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = bTr.GetComponent<ShapePressureButton>();
                    }
                }
            }

            so.ApplyModifiedProperties();
        }

        private static void Update4RowsPrefab(GameObject sectionGO)
        {
            var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FourRowsPrefabPath);
            if (prefabAsset == null) return;

            string prefabPath = AssetDatabase.GetAssetPath(prefabAsset);
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                // Reconfigure Row 4 in prefab
                ReconfigureGateObject(root, "Gate_Row4_Torus_Left", "Gate_Row4_Torus", BangunRuangType.Torus, 0, true);
                ReconfigureGateObject(root, "Gate_Row4_Torus_Center", "Gate_Row4_Balok", BangunRuangType.Balok, 1, false);
                ReconfigureGateObject(root, "Gate_Row4_Clear_Right", "Gate_Row4_Kubus", BangunRuangType.Kubus, 2, false);

                ReconfigureGateObject(root, "Gate_Row4_Torus", "Gate_Row4_Torus", BangunRuangType.Torus, 0, true);
                ReconfigureGateObject(root, "Gate_Row4_Balok", "Gate_Row4_Balok", BangunRuangType.Balok, 1, false);
                ReconfigureGateObject(root, "Gate_Row4_Kubus", "Gate_Row4_Kubus", BangunRuangType.Kubus, 2, false);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log("<color=lime>[Chapter2Fase1GateFixer]</color> Prefab 4 Baris diperbarui: " + prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateCapsuleSectionPrefab(GameObject sectionGO)
        {
            var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BangunRuangPrefabPath);
            if (prefabAsset != null)
            {
                PrefabUtility.SaveAsPrefabAsset(sectionGO, BangunRuangPrefabPath);
                Debug.Log("<color=lime>[Chapter2Fase1GateFixer]</color> Prefab Capsule Ride Section diperbarui: " + BangunRuangPrefabPath);
            }
        }
    }
}
