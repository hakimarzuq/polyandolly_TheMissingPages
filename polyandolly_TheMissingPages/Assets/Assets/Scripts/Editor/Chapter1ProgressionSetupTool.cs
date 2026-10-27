using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter1.Common;
using Chapter1.RiverCrossing;
using Chapter1.BridgePatching;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Configures Chapter 1 checkpoints indices (0, 1, 2, 3), sets requireBothPlayers,
    /// wires WaterHazard targetCheckpointOverrides, and attaches ProgressRestorer.
    /// Can be executed via menu: Tools -> Poly & Olly -> Setup Chapter 1 Progression & Checkpoints.
    /// </summary>
    public static class Chapter1ProgressionSetupTool
    {
        private const string Chapter1ScenePath = "Assets/Scenes/SC_Chapter1.unity";

        [MenuItem("Tools/Poly & Olly/Setup Chapter 1 Progression & Checkpoints")]
        public static void SetupChapter1Progression()
        {
            Debug.Log("<color=cyan>[Chapter1ProgressionSetupTool]</color> Configuring Chapter 1 checkpoints & ProgressRestorer...");

            Scene originalScene = SceneManager.GetActiveScene();
            bool openedTemp = false;
            Scene ch1Scene;

            if (originalScene.path == Chapter1ScenePath)
            {
                ch1Scene = originalScene;
            }
            else
            {
                ch1Scene = EditorSceneManager.OpenScene(Chapter1ScenePath, OpenSceneMode.Additive);
                SceneManager.SetActiveScene(ch1Scene);
                openedTemp = true;
            }

            try
            {
                var checkpoints = UnityEngine.Object.FindObjectsByType<SimpleCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                int configuredCount = 0;
                SimpleCheckpoint cp0 = null;
                SimpleCheckpoint cp1 = null;
                SimpleCheckpoint cp2 = null;
                SimpleCheckpoint cp3 = null;

                for (int i = 0; i < checkpoints.Length; i++)
                {
                    var cp = checkpoints[i];
                    string name = cp.gameObject.name;

                    int targetIndex = -1;
                    if (name.Contains("0") || name.ToLower().Contains("start")) targetIndex = 0;
                    else if (name.Contains("1") || name.ToLower().Contains("river")) targetIndex = 1;
                    else if (name.Contains("2") || name.ToLower().Contains("bridge")) targetIndex = 2;
                    else if (name.Contains("3") || name.ToLower().Contains("swamp")) targetIndex = 3;

                    if (targetIndex >= 0)
                    {
                        var so = new SerializedObject(cp);
                        var prop = so.FindProperty("checkpointIndex");
                        if (prop != null) prop.intValue = targetIndex;

                        var bothProp = so.FindProperty("requireBothPlayers");
                        if (bothProp != null)
                        {
                            bothProp.boolValue = (targetIndex != 0); // Checkpoint 0 is initial, 1-3 require both players
                        }

                        so.ApplyModifiedProperties();
                        configuredCount++;

                        if (targetIndex == 0) cp0 = cp;
                        else if (targetIndex == 1) cp1 = cp;
                        else if (targetIndex == 2) cp2 = cp;
                        else if (targetIndex == 3) cp3 = cp;

                        Debug.Log($"[Chapter1ProgressionSetupTool] Set checkpointIndex = {targetIndex}, requireBothPlayers = {targetIndex != 0} on '{name}'");
                    }
                }

                // Configure WaterHazard overrides
                var hazards = UnityEngine.Object.FindObjectsByType<WaterHazard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < hazards.Length; i++)
                {
                    var h = hazards[i];
                    string hName = h.gameObject.name;
                    SimpleCheckpoint targetOverride = null;

                    if (hName.Contains("(1)"))
                    {
                        // Bridge under-gap hazard -> respawns to Checkpoint 1 (After River / Before Bridge)
                        targetOverride = cp1;
                    }
                    else if (hName.ToLower().Contains("swamp"))
                    {
                        // Swamp leaf hazard -> respawns to Checkpoint 2 (After Bridge / Before Swamp)
                        targetOverride = cp2;
                    }
                    else
                    {
                        // Main River crossing hazard -> respawns to Checkpoint 0 (Start)
                        targetOverride = cp0;
                    }

                    if (targetOverride != null)
                    {
                        var so = new SerializedObject(h);
                        var prop = so.FindProperty("targetCheckpointOverride");
                        if (prop != null)
                        {
                            prop.objectReferenceValue = targetOverride;
                            so.ApplyModifiedProperties();
                            Debug.Log($"[Chapter1ProgressionSetupTool] Set targetCheckpointOverride on '{hName}' to '{targetOverride.gameObject.name}'");
                        }
                    }
                }

                // Attach or verify ProgressRestorer
                var restorer = UnityEngine.Object.FindAnyObjectByType<ProgressRestorer>();
                if (restorer == null)
                {
                    GameObject restorerObj = new GameObject("ProgressRestorer");
                    restorerObj.AddComponent<ProgressRestorer>();
                    Undo.RegisterCreatedObjectUndo(restorerObj, "Create ProgressRestorer");
                    Debug.Log("<color=green>[Chapter1ProgressionSetupTool]</color> Created 'ProgressRestorer' GameObject in scene.");
                }

                // Configure PressureButton structure & solid colliders (Chapter 3 standard)
                ConfigurePressureButtonStructure(ch1Scene);

                // Configure BridgeSockets with precise detection range
                ConfigureBridgeSockets(ch1Scene);

                // Normalize GeometricStone scales
                FixGeometricStonesScale(ch1Scene);

                EditorSceneManager.MarkSceneDirty(ch1Scene);
                EditorSceneManager.SaveScene(ch1Scene);
                Debug.Log($"<color=green>[Chapter1ProgressionSetupTool]</color> Successfully configured {configuredCount} checkpoints, hazards, PressureButton, BridgeSockets, and saved '{Chapter1ScenePath}'!");
            }
            finally
            {
                if (openedTemp && originalScene.IsValid())
                {
                    SceneManager.SetActiveScene(originalScene);
                    EditorSceneManager.CloseScene(ch1Scene, true);
                }
            }
        }

        public static void ConfigurePressureButtonStructure(Scene scene)
        {
            var btn = UnityEngine.GameObject.Find("/Chapter1_Puzzle/RiverCrossing/PressureButton");
            if (btn == null)
            {
                var pbAny = UnityEngine.Object.FindAnyObjectByType<PressureButton>();
                if (pbAny != null) btn = pbAny.gameObject;
            }

            if (btn == null) return;

            btn.transform.localScale = Vector3.one;

            // Remove root MeshFilter & MeshRenderer if present (visuals are on Base & ButtonCap)
            var rootMf = btn.GetComponent<MeshFilter>();
            var rootMr = btn.GetComponent<MeshRenderer>();
            Material capMat = rootMr != null && rootMr.sharedMaterial != null ? rootMr.sharedMaterial : null;
            if (rootMf != null) UnityEngine.Object.DestroyImmediate(rootMf);
            if (rootMr != null) UnityEngine.Object.DestroyImmediate(rootMr);

            // Remove redundant SlamButton
            var slamBtn = btn.GetComponent<PolyAndOlly.Puzzle.SlamButton>();
            if (slamBtn != null) UnityEngine.Object.DestroyImmediate(slamBtn);

            // Remove legacy prompt canvas
            var canvas = btn.GetComponentInChildren<Canvas>(true);
            if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas.gameObject);

            // Root trigger collider
            var rootBc = btn.GetComponent<BoxCollider>();
            if (rootBc == null) rootBc = btn.AddComponent<BoxCollider>();
            rootBc.isTrigger = true;
            rootBc.center = new Vector3(0f, 0.5f, 0f);
            rootBc.size = new Vector3(2.2f, 1.2f, 2.2f);

            // Child Base
            Transform baseT = btn.transform.Find("Base");
            if (baseT == null)
            {
                var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baseGo.name = "Base";
                baseT = baseGo.transform;
                baseT.SetParent(btn.transform, false);
            }
            baseT.localPosition = new Vector3(0f, 0.05f, 0f);
            baseT.localScale = new Vector3(1.8f, 0.1f, 1.8f);
            baseT.localRotation = Quaternion.identity;
            var baseCol = baseT.GetComponent<BoxCollider>();
            if (baseCol != null) baseCol.isTrigger = false;

            // Child ButtonCap
            Transform capT = btn.transform.Find("ButtonCap");
            if (capT == null)
            {
                var capGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                capGo.name = "ButtonCap";
                capT = capGo.transform;
                capT.SetParent(btn.transform, false);
            }
            capT.localPosition = new Vector3(0f, 0.15f, 0f);
            capT.localScale = new Vector3(1.4f, 0.15f, 1.4f);
            capT.localRotation = Quaternion.identity;
            var capCol = capT.GetComponent<BoxCollider>();
            if (capCol != null) capCol.isTrigger = false;
            var capRenderer = capT.GetComponent<MeshRenderer>();
            if (capRenderer != null && capMat != null)
            {
                capRenderer.sharedMaterial = capMat;
            }

            // Remove SlamParticles child if present (no particle effect on button)
            Transform partT = btn.transform.Find("SlamParticles");
            if (partT != null)
            {
                UnityEngine.Object.DestroyImmediate(partT.gameObject);
            }

            // Configure PressureButton component
            var pb = btn.GetComponent<PressureButton>();
            if (pb == null) pb = btn.AddComponent<PressureButton>();

            var so = new SerializedObject(pb);
            so.FindProperty("buttonCap").objectReferenceValue = capT;
            so.FindProperty("pressDepth").floatValue = 0.12f;
            so.FindProperty("pressSpeed").floatValue = 12f;
            so.FindProperty("boxHoldRadiusXZ").floatValue = 1.45f;
            so.FindProperty("allowStepActivation").boolValue = false;
            so.FindProperty("allowObjectHold").boolValue = true;
            so.ApplyModifiedProperties();

            Debug.Log("[Chapter1ProgressionSetupTool] Configured PressureButton structure with solid colliders & Push-and-Hold (no particles).");
        }

        public static void ConfigureBridgeSockets(Scene scene)
        {
            var sockets = UnityEngine.Object.FindObjectsByType<BridgeSocket>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < sockets.Length; i++)
            {
                var s = sockets[i];
                var so = new SerializedObject(s);
                so.FindProperty("horizontalDetectionRadius").floatValue = 0.65f;
                so.FindProperty("verticalDetectionRange").floatValue = 0.55f;
                so.ApplyModifiedProperties();
            }
            Debug.Log($"[Chapter1ProgressionSetupTool] Configured {sockets.Length} BridgeSockets with precise detection range.");
        }

        public static void FixGeometricStonesScale(Scene scene)
        {
            var stones = UnityEngine.Object.FindObjectsByType<GeometricStone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int fixedCount = 0;
            for (int i = 0; i < stones.Length; i++)
            {
                var s = stones[i];
                if (s.transform.parent != null && s.transform.localScale.y < 0.1f)
                {
                    Undo.RecordObject(s.transform, "Fix GeometricStone Scale");
                    s.transform.localScale = new Vector3(0.53125f, 0.625f, 0.53125f);
                    fixedCount++;
                }
            }
            if (fixedCount > 0)
            {
                Debug.Log($"[Chapter1ProgressionSetupTool] Normalized {fixedCount} deformed GeometricStone scale(s).");
            }
        }
    }
}
