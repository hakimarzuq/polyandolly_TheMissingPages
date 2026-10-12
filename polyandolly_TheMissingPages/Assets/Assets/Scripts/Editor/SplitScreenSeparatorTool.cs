using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

namespace PolyAndOlly.EditorTools
{
    public static class SplitScreenSeparatorTool
    {
        [MenuItem("Tools/Setup Split Screen Separator")]
        public static void CreateSplitScreenSeparator()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Setup Split Screen Separator");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. Locate or Create Canvas
            GameObject canvasObj = GameObject.Find("SplitScreenUI");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("SplitScreenUI");
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create SplitScreenUI Canvas");
            }

            Canvas canvas = canvasObj.GetComponent<Canvas>();
            if (canvas == null) canvas = Undo.AddComponent<Canvas>(canvasObj);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            // 2. Add and Configure CanvasScaler
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(canvasObj);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Ensure GraphicRaycaster is present on the Canvas
            if (canvasObj.GetComponent<GraphicRaycaster>() == null)
            {
                Undo.AddComponent<GraphicRaycaster>(canvasObj);
            }

            // 3. Locate or Create Child Separator Image
            Transform existingLine = canvasObj.transform.Find("SeparatorLine");
            GameObject lineObj;

            if (existingLine != null)
            {
                lineObj = existingLine.gameObject;
            }
            else
            {
                lineObj = new GameObject("SeparatorLine");
                lineObj.transform.SetParent(canvasObj.transform, false);
                Undo.RegisterCreatedObjectUndo(lineObj, "Create SeparatorLine Image");
            }

            // 4. Configure Image Appearance
            Image img = lineObj.GetComponent<Image>();
            if (img == null) img = Undo.AddComponent<Image>(lineObj);
            img.color = Color.black;
            img.raycastTarget = false; // Do not block mouse raycasts/UI clicks

            // 5. Configure RectTransform (Center anchor & full vertical stretch)
            RectTransform rect = lineObj.GetComponent<RectTransform>();
            if (rect == null) rect = lineObj.AddComponent<RectTransform>();

            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(10f, 0f); // Width: 10px, Top & Bottom offset: 0px

            Undo.CollapseUndoOperations(undoGroup);
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();

            Debug.Log("<color=green>[SplitScreenSeparatorTool] Successfully created and configured SplitScreenUI with SeparatorLine!</color>");
            EditorUtility.DisplayDialog(
                "Separator Setup Complete! 🎬",
                "SplitScreenUI Canvas and SeparatorLine have been created successfully:\n\n" +
                "• Canvas: Screen Space - Overlay\n" +
                "• Canvas Scaler: Scale With Screen Size (1920x1080)\n" +
                "• SeparatorLine: Center-anchored, 100% vertical stretch, Width: 10px, Color: Solid Black\n\n" +
                "Your vertical split-screen divider is ready!",
                "Great!"
            );
        }
    }
}
