using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PolyAndOlly.UI;

namespace PolyAndOlly.EditorTools
{
    public static class SetupInteractableUITool
    {
        private const string GameplayScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Poly & Olly/Setup Floating Interact UI on Telekinesable Objects", priority = 30)]
        public static void SetupFloatingUI()
        {
            // Open gameplay scene if not already open
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != GameplayScenePath)
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(GameplayScenePath);
                }
            }

            // Find all Telekinesable objects
            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            int setupCount = 0;

            foreach (GameObject obj in allObjects)
            {
                if (obj.CompareTag("Telekinesable") || obj.name.Contains("Telekinesable"))
                {
                    SetupUIOnObject(obj);
                    setupCount++;
                }
            }

            if (setupCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                Debug.Log($"<color=green>[SetupInteractableUITool]</color> Successfully configured Floating Interact UI on {setupCount} object(s)!");
            }
            else
            {
                Debug.LogWarning("[SetupInteractableUITool] No GameObject tagged 'Telekinesable' found in scene.");
            }
        }

        public static void SetupUIOnObject(GameObject targetObj)
        {
            Undo.RegisterFullObjectHierarchyUndo(targetObj, "Setup Floating Interact UI");

            // 1. Ensure Tag is set to Telekinesable
            if (!targetObj.CompareTag("Telekinesable"))
            {
                targetObj.tag = "Telekinesable";
            }

            // 2. Check or remove existing floating canvas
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
            canvasRect.sizeDelta = new Vector2(160f, 50f);
            canvasRect.localScale = new Vector3(0.01f, 0.01f, 0.01f); // Scale down for world space

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = null; // Dynamically billboards and tracks Olly Camera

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
            badgeImage.color = new Color(0.10f, 0.12f, 0.18f, 0.88f); // Dark translucent navy

            // 5. Button Prompt Text (e.g. 'R-Upper')
            GameObject textObj = new GameObject("PromptText");
            textObj.transform.SetParent(badgeObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            TextMeshProUGUI tmpText = textObj.AddComponent<TextMeshProUGUI>();
            tmpText.text = "<color=#FFD54F>R-Upper</color>";
            tmpText.fontSize = 24f;
            tmpText.fontStyle = FontStyles.Bold;
            tmpText.alignment = TextAlignmentOptions.Center;
            tmpText.color = Color.white;
            tmpText.enableAutoSizing = false;

            // 6. Add or configure InteractableUI component on root object
            InteractableUI interactUI = targetObj.GetComponent<InteractableUI>();
            if (interactUI == null)
            {
                interactUI = targetObj.AddComponent<InteractableUI>();
            }

            // Expose serialized fields through SerializedObject for persistent undo
            SerializedObject so = new SerializedObject(interactUI);
            so.FindProperty("promptCanvas").objectReferenceValue = canvas;
            so.FindProperty("promptCanvasGroup").objectReferenceValue = canvasGroup;
            so.FindProperty("promptLabelText").objectReferenceValue = tmpText;
            so.FindProperty("defaultPromptText").stringValue = "R-Upper";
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
