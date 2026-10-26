using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter1.Common;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Configures Chapter 1 checkpoints indices (0, 1, 2, 3) and attaches ProgressRestorer.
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
                        if (prop != null)
                        {
                            prop.intValue = targetIndex;
                            so.ApplyModifiedProperties();
                            configuredCount++;
                            Debug.Log($"[Chapter1ProgressionSetupTool] Set checkpointIndex = {targetIndex} on '{name}'");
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
                Debug.Log($"<color=green>[Chapter1ProgressionSetupTool]</color> Successfully configured {configuredCount} checkpoints and saved '{Chapter1ScenePath}'!");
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
