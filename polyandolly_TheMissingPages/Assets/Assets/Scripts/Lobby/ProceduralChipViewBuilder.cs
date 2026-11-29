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
        public const string GamepadSpritePath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_icon_gamepad.png";
        public const string KeyboardSpritePath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_icon_keyboard.png";
        public const string CenterChipBgPath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_device_chip_bg.png";
        public const string AttachedReadyBgPath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_attached_green.png";
        public const string AttachedWaitingBgPath = "Assets/Resources/UI/TearawayUI/CoopJoin/coop_attached_yellow.png";

        public static GameObject BuildChipGameObject(Transform parent)
        {
            // Root Chip Object (fits both 550x92 center rows and 496x120 character slot)
            GameObject root = new GameObject("DeviceChip", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(490f, 92f);

            // Background Image (Tearaway stitched paper card)
            Image bg = root.AddComponent<Image>();
            bg.color = Color.white;
            bg.preserveAspect = false;

            // Outline Image (subtle flash / ready feedback border)
            GameObject outlineObj = new GameObject("Outline", typeof(RectTransform));
            outlineObj.transform.SetParent(root.transform, false);
            RectTransform outlineRt = outlineObj.GetComponent<RectTransform>();
            SetFullStretch(outlineRt, -2f);
            Image outlineImg = outlineObj.AddComponent<Image>();
            outlineImg.color = new Color(0.55f, 0.42f, 0.30f, 0.0f);
            outlineImg.raycastTarget = false;
            outlineObj.transform.SetAsFirstSibling();

            // Device Icon Image (Left side)
            GameObject iconObj = new GameObject("DeviceIcon", typeof(RectTransform));
            iconObj.transform.SetParent(root.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(48f, 0f);
            iconRt.sizeDelta = new Vector2(46f, 46f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Device Name Text (Top)
            GameObject nameObj = new GameObject("NameText", typeof(RectTransform));
            nameObj.transform.SetParent(root.transform, false);
            RectTransform nameRt = nameObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0f, 1f);
            nameRt.anchoredPosition = new Vector2(104f, -10f);
            nameRt.sizeDelta = new Vector2(-156f, 26f);
            TMP_Text nameTmp = nameObj.AddComponent<TextMeshProUGUI>();
            nameTmp.fontSize = 19f;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.alignment = TextAlignmentOptions.Left;
            nameTmp.color = new Color(0.14f, 0.10f, 0.07f, 1f);
            nameTmp.extraPadding = true;

            // Controls Hint Text (Middle)
            GameObject hintObj = new GameObject("ControlsHintText", typeof(RectTransform));
            hintObj.transform.SetParent(root.transform, false);
            RectTransform hintRt = hintObj.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0f, 0.5f);
            hintRt.anchorMax = new Vector2(1f, 0.5f);
            hintRt.pivot = new Vector2(0f, 0.5f);
            hintRt.anchoredPosition = new Vector2(104f, -2f);
            hintRt.sizeDelta = new Vector2(-156f, 22f);
            TMP_Text hintTmp = hintObj.AddComponent<TextMeshProUGUI>();
            hintTmp.fontSize = 14f;
            hintTmp.alignment = TextAlignmentOptions.Left;
            hintTmp.color = new Color(0.29f, 0.21f, 0.15f, 1f);
            hintTmp.extraPadding = true;

            // Status Badge Text (Bottom)
            GameObject statusObj = new GameObject("StatusBadgeText", typeof(RectTransform));
            statusObj.transform.SetParent(root.transform, false);
            RectTransform statusRt = statusObj.GetComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0f, 0f);
            statusRt.anchorMax = new Vector2(1f, 0f);
            statusRt.pivot = new Vector2(0f, 0f);
            statusRt.anchoredPosition = new Vector2(104f, 10f);
            statusRt.sizeDelta = new Vector2(-156f, 22f);
            TMP_Text statusTmp = statusObj.AddComponent<TextMeshProUGUI>();
            statusTmp.fontSize = 13.5f;
            statusTmp.fontStyle = FontStyles.Bold;
            statusTmp.alignment = TextAlignmentOptions.Left;
            statusTmp.color = new Color(0.42f, 0.28f, 0.14f, 1f);
            statusTmp.extraPadding = true;

            // Move Left Button (<) - Cobalt Paper Tab
            GameObject leftBtnObj = new GameObject("Btn_MoveLeft", typeof(RectTransform));
            leftBtnObj.transform.SetParent(root.transform, false);
            RectTransform leftRt = leftBtnObj.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0.5f);
            leftRt.anchorMax = new Vector2(0f, 0.5f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(10f, 0f);
            leftRt.sizeDelta = new Vector2(32f, 52f);
            Image leftImg = leftBtnObj.AddComponent<Image>();
            leftImg.color = new Color(0.18f, 0.48f, 0.82f, 0.95f);
            Button leftBtn = leftBtnObj.AddComponent<Button>();
            GameObject leftTxtObj = new GameObject("Text", typeof(RectTransform));
            leftTxtObj.transform.SetParent(leftBtnObj.transform, false);
            SetFullStretch(leftTxtObj.GetComponent<RectTransform>());
            TMP_Text leftTxt = leftTxtObj.AddComponent<TextMeshProUGUI>();
            leftTxt.text = "<";
            leftTxt.fontSize = 22f;
            leftTxt.fontStyle = FontStyles.Bold;
            leftTxt.color = Color.white;
            leftTxt.alignment = TextAlignmentOptions.Center;
            leftTxt.extraPadding = true;

            // Move Right Button (>) - Coral/Pink Paper Tab
            GameObject rightBtnObj = new GameObject("Btn_MoveRight", typeof(RectTransform));
            rightBtnObj.transform.SetParent(root.transform, false);
            RectTransform rightRt = rightBtnObj.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(1f, 0.5f);
            rightRt.anchorMax = new Vector2(1f, 0.5f);
            rightRt.pivot = new Vector2(1f, 0.5f);
            rightRt.anchoredPosition = new Vector2(-10f, 0f);
            rightRt.sizeDelta = new Vector2(32f, 52f);
            Image rightImg = rightBtnObj.AddComponent<Image>();
            rightImg.color = new Color(0.84f, 0.34f, 0.44f, 0.95f);
            Button rightBtn = rightBtnObj.AddComponent<Button>();
            GameObject rightTxtObj = new GameObject("Text", typeof(RectTransform));
            rightTxtObj.transform.SetParent(rightBtnObj.transform, false);
            SetFullStretch(rightTxtObj.GetComponent<RectTransform>());
            TMP_Text rightTxt = rightTxtObj.AddComponent<TextMeshProUGUI>();
            rightTxt.text = ">";
            rightTxt.fontSize = 22f;
            rightTxt.fontStyle = FontStyles.Bold;
            rightTxt.color = Color.white;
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
            readyRt.sizeDelta = new Vector2(78f, 38f);
            Image readyImg = readyBtnObj.AddComponent<Image>();
            readyImg.color = new Color(0.24f, 0.58f, 0.28f, 0.98f);
            Button readyBtn = readyBtnObj.AddComponent<Button>();
            GameObject readyTxtObj = new GameObject("Text", typeof(RectTransform));
            readyTxtObj.transform.SetParent(readyBtnObj.transform, false);
            SetFullStretch(readyTxtObj.GetComponent<RectTransform>());
            TMP_Text readyTxt = readyTxtObj.AddComponent<TextMeshProUGUI>();
            readyTxt.text = "SIAP";
            readyTxt.fontSize = 15f;
            readyTxt.fontStyle = FontStyles.Bold;
            readyTxt.color = Color.white;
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
            Sprite chipBg = null;
            Sprite readyBg = null;
            Sprite waitBg = null;
#if UNITY_EDITOR
            gpSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GamepadSpritePath);
            kbSprite = AssetDatabase.LoadAssetAtPath<Sprite>(KeyboardSpritePath);
            chipBg = AssetDatabase.LoadAssetAtPath<Sprite>(CenterChipBgPath);
            readyBg = AssetDatabase.LoadAssetAtPath<Sprite>(AttachedReadyBgPath);
            waitBg = AssetDatabase.LoadAssetAtPath<Sprite>(AttachedWaitingBgPath);
#endif
            if (chipBg != null) bg.sprite = chipBg;
            SetSerializedField(chipView, "gamepadSprite", gpSprite);
            SetSerializedField(chipView, "keyboardSprite", kbSprite);
            SetSerializedField(chipView, "centerChipBgSprite", chipBg);
            SetSerializedField(chipView, "attachedReadyBgSprite", readyBg);
            SetSerializedField(chipView, "attachedWaitingBgSprite", waitBg);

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
