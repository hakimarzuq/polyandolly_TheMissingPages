using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter1.Common;
using Chapter1.RiverCrossing;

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

                EditorSceneManager.MarkSceneDirty(ch1Scene);
                EditorSceneManager.SaveScene(ch1Scene);
                Debug.Log($"<color=green>[Chapter1ProgressionSetupTool]</color> Successfully configured {configuredCount} checkpoints, hazards, and saved '{Chapter1ScenePath}'!");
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
    }
}
