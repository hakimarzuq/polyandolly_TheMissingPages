using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using PolyAndOlly.Puzzle;

namespace PolyAndOlly.Editor
{
    /// <summary>
    /// Editor utility to instantiate and configure SlamButton puzzle objects in the scene and create a prefab.
    /// Menu: GameObject > 3D Object > Co-op Puzzle > Floor Slam Button
    /// </summary>
    public static class CreateSlamButtonTool
    {
        [MenuItem("GameObject/3D Object/Co-op Puzzle/Floor Slam Button", false, 10)]
        [MenuItem("Tools/Poly & Olly/Create Floor Slam Button", false, 100)]
        public static GameObject CreateSlamButton()
        {
            // 1. Root GameObject
            GameObject root = new GameObject("SlamButton_Floor");
            Undo.RegisterCreatedObjectUndo(root, "Create Slam Button");

            // Place in front of scene camera view if possible
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null && view.camera != null)
            {
                Vector3 spawnPos = view.camera.transform.position + view.camera.transform.forward * 4.0f;
                // Raycast down to find floor
                if (Physics.Raycast(spawnPos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 20f))
                {
                    spawnPos = hit.point;
                }
                else
                {
                    spawnPos.y = 0f;
                }
                root.transform.position = spawnPos;
            }
            else
            {
                root.transform.position = Vector3.zero;
            }

            // 2. Base Rim (Frame)
            GameObject baseRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseRim.name = "ButtonBase_Frame";
            baseRim.transform.SetParent(root.transform, false);
            baseRim.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            baseRim.transform.localScale = new Vector3(1.6f, 0.1f, 1.6f);

            // Set darker metal-like color
            Renderer baseRenderer = baseRim.GetComponent<Renderer>();
            if (baseRenderer != null)
            {
                Material baseMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                baseMat.name = "M_SlamButton_Base";
                baseMat.color = new Color(0.2f, 0.22f, 0.25f);
                baseRenderer.sharedMaterial = baseMat;
            }

            // 3. Moving Button Cap (The part that moves down when slammed)
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "ButtonVisual_Cap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            cap.transform.localScale = new Vector3(1.3f, 0.18f, 1.3f);

            // Create colorful interactive material (Bright Golden Yellow/Orange)
            Renderer capRenderer = cap.GetComponent<Renderer>();
            Material normalMat = null;
            Material pressedMat = null;
            if (capRenderer != null)
            {
                normalMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                normalMat.name = "M_SlamButton_Normal";
                normalMat.color = new Color(1.0f, 0.65f, 0.0f); // Bright Orange/Gold

                pressedMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                pressedMat.name = "M_SlamButton_Pressed";
                pressedMat.color = new Color(0.1f, 0.85f, 0.3f); // Glowy Green when pressed

                capRenderer.sharedMaterial = normalMat;
            }

            // 4. Ensure Tag is set to SlamButton
            try
            {
                root.tag = "SlamButton";
                cap.tag = "SlamButton";
            }
            catch
            {
                // Tag will be used if defined in TagManager
            }

            // 5. Add SlamButton script to root
            SlamButton slamButton = root.AddComponent<SlamButton>();
            SerializedObject so = new SerializedObject(slamButton);
            so.FindProperty("buttonVisual").objectReferenceValue = cap.transform;
            so.FindProperty("pressDepth").floatValue = 0.2f;
            so.FindProperty("pressSpeed").floatValue = 12.0f;
            so.FindProperty("autoReset").boolValue = true;
            so.FindProperty("resetDelay").floatValue = 3.5f;
            so.FindProperty("resetSpeed").floatValue = 6.0f;
            if (normalMat != null) so.FindProperty("normalMaterial").objectReferenceValue = normalMat;
            if (pressedMat != null) so.FindProperty("pressedMaterial").objectReferenceValue = pressedMat;
            if (capRenderer != null) so.FindProperty("buttonRenderer").objectReferenceValue = capRenderer;
            so.ApplyModifiedProperties();

            // 6. Ensure Root has a trigger or standard collider for detection
            BoxCollider rootCollider = root.AddComponent<BoxCollider>();
            rootCollider.center = new Vector3(0f, 0.25f, 0f);
            rootCollider.size = new Vector3(1.6f, 0.5f, 1.6f);
            rootCollider.isTrigger = true; // Trigger for feet overlap sphere

            Selection.activeGameObject = root;

            // 7. Save as Prefab for easy reuse
            string prefabsDir = "Assets/Assets/Prefabs";
            if (!AssetDatabase.IsValidFolder(prefabsDir))
            {
                AssetDatabase.CreateFolder("Assets/Assets", "Prefabs");
            }
            string prefabPath = prefabsDir + "/SlamButton_Floor.prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, prefabPath, InteractionMode.AutomatedAction);

            Debug.Log($"<color=green>[SlamButton]</color> Created Floor Slam Button at {root.transform.position} and saved prefab to '{prefabPath}'.");

            return root;
        }
    }
}
