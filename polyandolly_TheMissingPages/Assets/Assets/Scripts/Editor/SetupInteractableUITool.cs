using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    public static class SetupInteractableUITool
    {
        private static readonly string[] AllChapterScenes = new string[]
        {
            "Assets/Scenes/SampleScene.unity",
            "Assets/Scenes/SC_Chapter1.unity",
            "Assets/Scenes/SC_Chapter2.unity",
            "Assets/Scenes/SC_Chapter3.unity",
            "Assets/Scenes/SC_Chapter4.unity",
            "Assets/Scenes/SC_Chapter5.unity"
        };

        [MenuItem("Tools/Poly & Olly/Setup Floating Interact UI on Active Scene", priority = 30)]
        [MenuItem("Poly & Olly/Setup Floating Interact UI on Active Scene", priority = 30)]
        public static void SetupFloatingUIOnActiveScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            int count = ProcessSceneObjects();
            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
                Debug.Log($"<color=green>[SetupInteractableUITool]</color> Successfully configured Floating Interact UI on {count} object(s) in scene '{activeScene.name}'!");
            }
            else
            {
                Debug.LogWarning($"[SetupInteractableUITool] No GameObject tagged 'Telekinesable' found in scene '{activeScene.name}'.");
            }
        }

        [MenuItem("Tools/Poly & Olly/Setup Floating Interact UI on All Chapters", priority = 31)]
        [MenuItem("Poly & Olly/Setup Floating Interact UI on All Chapters (1-5)", priority = 31)]
        public static void SetupFloatingUIOnAllChapters()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            int totalUpdated = 0;
            foreach (string scenePath in AllChapterScenes)
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int count = ProcessSceneObjects();
                if (count > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    totalUpdated += count;
                    Debug.Log($"<color=green>[SetupInteractableUITool]</color> Scene '{scene.name}': Configured {count} objects.");
                }
            }

            Debug.Log($"<color=cyan>[SetupInteractableUITool]</color> Completed setup across all chapters! Total objects updated: {totalUpdated}");
        }

        private static int ProcessSceneObjects()
        {
            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude);
            int setupCount = 0;

            foreach (GameObject obj in allObjects)
            {
                if (obj == null) continue;

                bool isMatch = obj.CompareTag("Telekinesable") || obj.name.Contains("Telekinesable");
                if (!isMatch)
                {
                    if (obj.GetComponent<Chapter1.BridgePatching.GeometricStone>() != null ||
                        obj.GetComponent<Chapter1.CliffClimbing.BuildableBlock>() != null ||
                        obj.GetComponent<Chapter2.Catapult.CatapultBoulder>() != null ||
                        obj.GetComponent<Chapter3.HouseAssembly.HousePart>() != null ||
                        obj.GetComponent<Chapter4.Tiles.UfoFloorTile>() != null ||
                        obj.GetComponent<Chapter5.Rocket.RocketComponentPart>() != null)
                    {
                        isMatch = true;
                    }
                }

                if (isMatch)
                {
                    SetupUIOnObject(obj);
                    setupCount++;
                }
            }

            return setupCount;
        }

        public static void SetupUIOnObject(GameObject targetObj)
        {
            Undo.RegisterFullObjectHierarchyUndo(targetObj, "Setup Floating Interact UI");

            // 1. Ensure Tag is set to Telekinesable
            if (!targetObj.CompareTag("Telekinesable"))
            {
                targetObj.tag = "Telekinesable";
            }

            // 2. Remove old canvas if exists to rebuild cleanly
            Transform existingCanvas = targetObj.transform.Find("FloatingInteractCanvas");
            if (existingCanvas != null)
            {
                Undo.DestroyObjectImmediate(existingCanvas.gameObject);
            }

            // 3. Create World Space Canvas GameObject
            GameObject canvasObj = new GameObject("FloatingInteractCanvas");
            canvasObj.transform.SetParent(targetObj.transform, false);
            canvasObj.layer = LayerMask.NameToLayer("UI") != -1 ? LayerMask.NameToLayer("UI") : 0;

            RectTransform canvasRect = canvasObj.AddComponent<RectTransform>();
            canvasRect.localPosition = new Vector3(0f, 1.25f, 0f);
            canvasRect.sizeDelta = new Vector2(100f, 38f);
            canvasRect.localScale = new Vector3(0.01f, 0.01f, 0.01f);

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = null;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;
            scaler.referencePixelsPerUnit = 100f;

            CanvasGroup canvasGroup = canvasObj.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;

            // 4. Background Pill / Badge
            GameObject badgeObj = new GameObject("PromptBadge");
            badgeObj.transform.SetParent(canvasObj.transform, false);
            RectTransform badgeRect = badgeObj.AddComponent<RectTransform>();
            badgeRect.anchorMin = Vector2.zero;
            badgeRect.anchorMax = Vector2.one;
            badgeRect.sizeDelta = Vector2.zero;
            badgeRect.anchoredPosition = Vector2.zero;

            Image badgeImage = badgeObj.AddComponent<Image>();
            badgeImage.color = new Color(0.08f, 0.11f, 0.16f, 0.88f); // Clean dark slate

            // 5. Button Prompt Text
            GameObject textObj = new GameObject("PromptText");
            textObj.transform.SetParent(badgeObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI tmpText = textObj.AddComponent<TextMeshProUGUI>();
            tmpText.text = "<b>RB</b>";
            tmpText.fontSize = 20f;
            tmpText.fontStyle = FontStyles.Bold;
            tmpText.alignment = TextAlignmentOptions.Center;
            tmpText.color = new Color(1.0f, 0.88f, 0.35f, 1.0f);
            tmpText.enableAutoSizing = false;

            // 6. Add or configure InteractableUI component on root object
            InteractableUI interactUI = targetObj.GetComponent<InteractableUI>();
            if (interactUI == null)
            {
                interactUI = targetObj.AddComponent<InteractableUI>();
            }

            SerializedObject so = new SerializedObject(interactUI);
            so.FindProperty("promptCanvas").objectReferenceValue = canvas;
            so.FindProperty("promptCanvasGroup").objectReferenceValue = canvasGroup;
            so.FindProperty("promptLabelText").objectReferenceValue = tmpText;
            so.FindProperty("promptAction").enumValueIndex = (int)ActionPromptType.TelekinesisGrab;
            so.FindProperty("actionLabel").stringValue = "";
            so.FindProperty("maxDistance").floatValue = 8.0f;
            so.FindProperty("promptOffset").vector3Value = new Vector3(0f, 1.25f, 0f);
            so.FindProperty("fadeSpeed").floatValue = 8.0f;
            so.FindProperty("usePopScale").boolValue = true;
            so.FindProperty("hideWhileHeld").boolValue = true;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(targetObj);
        }
    }
}
