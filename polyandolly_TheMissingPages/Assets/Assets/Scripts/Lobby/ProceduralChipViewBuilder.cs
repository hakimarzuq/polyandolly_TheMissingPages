using UnityEngine;
using UnityEngine.UI;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PolyAndOlly.Lobby
{
    /// <summary>
    /// Programmatically constructs a stylized DeviceChipView GameObject with UGUI components,
    /// 2D device icon image (Gamepad / Keyboard), dynamic prompts, and mouse buttons.
    /// </summary>
    public static class ProceduralChipViewBuilder
    {
        public const string GamepadSpritePath = "Assets/Assets/Textures/UI/icon_gamepad.png";
        public const string KeyboardSpritePath = "Assets/Assets/Textures/UI/icon_keyboard.png";

        public static GameObject BuildChipGameObject(Transform parent)
        {
            // Root Chip Object
            GameObject root = new GameObject("DeviceChip", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(440f, 80f);

            // Background Image
            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.14f, 0.17f, 0.22f, 0.95f);

            // Outline Image
            GameObject outlineObj = new GameObject("Outline", typeof(RectTransform));
            outlineObj.transform.SetParent(root.transform, false);
            RectTransform outlineRt = outlineObj.GetComponent<RectTransform>();
            SetFullStretch(outlineRt, -2f);
            Image outlineImg = outlineObj.AddComponent<Image>();
            outlineImg.color = new Color(1f, 1f, 1f, 0.22f);
            outlineObj.transform.SetAsFirstSibling();

            // Device Icon Image (Left side)
            GameObject iconObj = new GameObject("DeviceIcon", typeof(RectTransform));
            iconObj.transform.SetParent(root.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(48f, 0f); // Space for Left Button
            iconRt.sizeDelta = new Vector2(50f, 50f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;

            // Device Name Text (Top)
            GameObject nameObj = new GameObject("NameText", typeof(RectTransform));
            nameObj.transform.SetParent(root.transform, false);
            RectTransform nameRt = nameObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0f, 1f);
            nameRt.anchoredPosition = new Vector2(110f, -8f);
            nameRt.sizeDelta = new Vector2(-160f, 26f);
            TMP_Text nameTmp = nameObj.AddComponent<TextMeshProUGUI>();
            nameTmp.fontSize = 20f;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.alignment = TextAlignmentOptions.Left;
            nameTmp.color = Color.white;
            nameTmp.extraPadding = true;

            // Controls Hint Text (Middle)
            GameObject hintObj = new GameObject("ControlsHintText", typeof(RectTransform));
            hintObj.transform.SetParent(root.transform, false);
            RectTransform hintRt = hintObj.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 0.5f);
            hintRt.anchorMax = new Vector2(1f, 0.5f);
            hintRt.pivot = new Vector2(0f, 0.5f);
            hintRt.anchoredPosition = new Vector2(110f, -3f);
            hintRt.sizeDelta = new Vector2(-160f, 22f);
            TMP_Text hintTmp = hintObj.AddComponent<TextMeshProUGUI>();
            hintTmp.fontSize = 15f;
            hintTmp.alignment = TextAlignmentOptions.Left;
            hintTmp.color = new Color(0.85f, 0.90f, 0.95f, 0.95f);
            hintTmp.extraPadding = true;

            // Status Badge Text (Bottom)
            GameObject statusObj = new GameObject("StatusBadgeText", typeof(RectTransform));
            statusObj.transform.SetParent(root.transform, false);
            RectTransform statusRt = statusObj.GetComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0f, 0f);
            statusRt.anchorMax = new Vector2(1f, 0f);
            statusRt.pivot = new Vector2(0f, 0f);
            statusRt.anchoredPosition = new Vector2(110f, 8f);
            statusRt.sizeDelta = new Vector2(-160f, 22f);
            TMP_Text statusTmp = statusObj.AddComponent<TextMeshProUGUI>();
            statusTmp.fontSize = 15f;
            statusTmp.fontStyle = FontStyles.Bold;
            statusTmp.alignment = TextAlignmentOptions.Left;
            statusTmp.color = new Color(1f, 0.85f, 0.2f, 1f);
            statusTmp.extraPadding = true;

            // Move Left Button (<)
            GameObject leftBtnObj = new GameObject("Btn_MoveLeft", typeof(RectTransform));
            leftBtnObj.transform.SetParent(root.transform, false);
            RectTransform leftRt = leftBtnObj.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0.5f);
            leftRt.anchorMax = new Vector2(0f, 0.5f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(8f, 0f);
            leftRt.sizeDelta = new Vector2(34f, 54f);
            Image leftImg = leftBtnObj.AddComponent<Image>();
            leftImg.color = new Color(0.12f, 0.45f, 0.85f, 0.85f);
            Button leftBtn = leftBtnObj.AddComponent<Button>();
            GameObject leftTxtObj = new GameObject("Text", typeof(RectTransform));
            leftTxtObj.transform.SetParent(leftBtnObj.transform, false);
            SetFullStretch(leftTxtObj.GetComponent<RectTransform>());
            TMP_Text leftTxt = leftTxtObj.AddComponent<TextMeshProUGUI>();
            leftTxt.text = "<";
            leftTxt.fontSize = 24f;
            leftTxt.fontStyle = FontStyles.Bold;
            leftTxt.alignment = TextAlignmentOptions.Center;
            leftTxt.extraPadding = true;

            // Move Right Button (>)
            GameObject rightBtnObj = new GameObject("Btn_MoveRight", typeof(RectTransform));
            rightBtnObj.transform.SetParent(root.transform, false);
            RectTransform rightRt = rightBtnObj.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(1f, 0.5f);
            rightRt.anchorMax = new Vector2(1f, 0.5f);
            rightRt.pivot = new Vector2(1f, 0.5f);
            rightRt.anchoredPosition = new Vector2(-8f, 0f);
            rightRt.sizeDelta = new Vector2(34f, 54f);
            Image rightImg = rightBtnObj.AddComponent<Image>();
            rightImg.color = new Color(0.22f, 0.65f, 0.18f, 0.85f);
            Button rightBtn = rightBtnObj.AddComponent<Button>();
            GameObject rightTxtObj = new GameObject("Text", typeof(RectTransform));
            rightTxtObj.transform.SetParent(rightBtnObj.transform, false);
            SetFullStretch(rightTxtObj.GetComponent<RectTransform>());
            TMP_Text rightTxt = rightTxtObj.AddComponent<TextMeshProUGUI>();
            rightTxt.text = ">";
            rightTxt.fontSize = 24f;
            rightTxt.fontStyle = FontStyles.Bold;
            rightTxt.alignment = TextAlignmentOptions.Center;
            rightTxt.extraPadding = true;

            // Ready Button for Mouse (shown in Poly/Olly slot)
            GameObject readyBtnObj = new GameObject("Btn_Ready", typeof(RectTransform));
            readyBtnObj.transform.SetParent(root.transform, false);
            RectTransform readyRt = readyBtnObj.GetComponent<RectTransform>();
            readyRt.anchorMin = new Vector2(1f, 0.5f);
            readyRt.anchorMax = new Vector2(1f, 0.5f);
            readyRt.pivot = new Vector2(1f, 0.5f);
            readyRt.anchoredPosition = new Vector2(-46f, 0f);
            readyRt.sizeDelta = new Vector2(85f, 40f);
            Image readyImg = readyBtnObj.AddComponent<Image>();
            readyImg.color = new Color(0.18f, 0.55f, 0.25f, 0.95f);
            Button readyBtn = readyBtnObj.AddComponent<Button>();
            GameObject readyTxtObj = new GameObject("Text", typeof(RectTransform));
            readyTxtObj.transform.SetParent(readyBtnObj.transform, false);
            SetFullStretch(readyTxtObj.GetComponent<RectTransform>());
            TMP_Text readyTxt = readyTxtObj.AddComponent<TextMeshProUGUI>();
            readyTxt.text = "READY";
            readyTxt.fontSize = 17f;
            readyTxt.fontStyle = FontStyles.Bold;
            readyTxt.alignment = TextAlignmentOptions.Center;
            readyTxt.extraPadding = true;
            readyBtnObj.SetActive(false);

            // Wire into DeviceChipView component
            var chipView = root.AddComponent<DeviceChipView>();

            SetSerializedField(chipView, "backgroundImage", bg);
            SetSerializedField(chipView, "outlineImage", outlineImg);
            SetSerializedField(chipView, "deviceIconImage", iconImg);
            SetSerializedField(chipView, "nameText", nameTmp);
            SetSerializedField(chipView, "controlsHintText", hintTmp);
            SetSerializedField(chipView, "statusBadgeText", statusTmp);
            SetSerializedField(chipView, "moveLeftButton", leftBtn);
            SetSerializedField(chipView, "moveRightButton", rightBtn);
            SetSerializedField(chipView, "readyButton", readyBtn);
            SetSerializedField(chipView, "readyButtonText", readyTxt);

            // Load Sprite assets
            Sprite gpSprite = null;
            Sprite kbSprite = null;
#if UNITY_EDITOR
            gpSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GamepadSpritePath);
            kbSprite = AssetDatabase.LoadAssetAtPath<Sprite>(KeyboardSpritePath);
#endif
            SetSerializedField(chipView, "gamepadSprite", gpSprite);
            SetSerializedField(chipView, "keyboardSprite", kbSprite);

            return root;
        }

        private static void SetFullStretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-padding, -padding);
            rt.offsetMax = new Vector2(padding, padding);
        }

        private static void SetSerializedField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }
    }
}
