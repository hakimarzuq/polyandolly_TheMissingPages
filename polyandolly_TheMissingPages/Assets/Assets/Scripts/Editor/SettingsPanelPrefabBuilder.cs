using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using PolyAndOlly.UI;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Procedurally builds the SettingsPanel.prefab with full keyboard, gamepad, and mouse support.
    /// Manages Master/Music/SFX volume, Graphic Quality, Fullscreen, and Camera Sensitivity.
    /// Saves to Assets/Assets/Prefabs/UI/SettingsPanel.prefab.
    /// </summary>
    public static class SettingsPanelPrefabBuilder
    {
        public const string PrefabPath = "Assets/Assets/Prefabs/UI/SettingsPanel.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/Poly & Olly/Build Settings Panel Prefab")]
        public static GameObject BuildPrefab()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }

            // 1. Root Modal Container
            GameObject root = new GameObject("SettingsPanel", typeof(RectTransform));
            RectTransform rootRt = root.GetComponent<RectTransform>();
            SetFullStretch(rootRt);

            // Modal dark overlay backdrop
            Image backdropImg = root.AddComponent<Image>();
            backdropImg.color = new Color(0.02f, 0.04f, 0.07f, 0.88f);

            var settingsPanelComp = root.AddComponent<SettingsPanel>();

            // 2. Settings Box Panel
            GameObject boxObj = CreateUIObj("SettingsBox", root.transform);
            RectTransform boxRt = boxObj.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(800f, 680f);

            Image boxImg = boxObj.AddComponent<Image>();
            boxImg.color = new Color(0.09f, 0.12f, 0.17f, 0.98f);

            // Title "PENGATURAN"
            TMP_Text titleTmp = CreateText("TitleText", boxObj.transform, font, 44f, FontStyles.Bold,
                new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            RectTransform tRt = titleTmp.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -20f);
            tRt.sizeDelta = new Vector2(-40f, 55f);
            titleTmp.text = "PENGATURAN";

            // Rows Container
            GameObject rowsBox = CreateUIObj("RowsContainer", boxObj.transform);
            RectTransform rowsRt = rowsBox.GetComponent<RectTransform>();
            rowsRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowsRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowsRt.pivot = new Vector2(0.5f, 0.5f);
            rowsRt.anchoredPosition = new Vector2(0f, -15f);
            rowsRt.sizeDelta = new Vector2(740f, 520f);

            var vlg = rowsBox.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var rowBgs = new List<Image>();

            // Row 0: Master Volume
            var r0 = CreateSliderRow("Row0_MasterVol", rowsBox.transform, font, "VOLUME MASTER", out Slider sMaster, out TMP_Text txtMaster, out Button bPrevMaster, out Button bNextMaster);
            rowBgs.Add(r0);

            // Row 1: Music Volume
            var r1 = CreateSliderRow("Row1_MusicVol", rowsBox.transform, font, "VOLUME MUSIK", out Slider sMusic, out TMP_Text txtMusic, out Button bPrevMusic, out Button bNextMusic);
            rowBgs.Add(r1);

            // Row 2: SFX Volume
            var r2 = CreateSliderRow("Row2_SfxVol", rowsBox.transform, font, "VOLUME SFX", out Slider sSfx, out TMP_Text txtSfx, out Button bPrevSfx, out Button bNextSfx);
            rowBgs.Add(r2);

            // Row 3: Graphic Quality
            var r3 = CreateChoiceRow("Row3_Quality", rowsBox.transform, font, "KUALITAS GRAFIS", out TMP_Text txtQuality, out Button bPrevQuality, out Button bNextQuality);
            rowBgs.Add(r3);

            // Row 4: Fullscreen
            var r4 = CreateChoiceRow("Row4_Fullscreen", rowsBox.transform, font, "LAYAR PENUH", out TMP_Text txtFullscreen, out Button bPrevFullscreen, out Button bNextFullscreen);
            rowBgs.Add(r4);

            // Row 5: Camera Sensitivity
            var r5 = CreateSliderRow("Row5_CamSens", rowsBox.transform, font, "SENSITIVITAS KAMERA", out Slider sCam, out TMP_Text txtCam, out Button bPrevCam, out Button bNextCam);
            rowBgs.Add(r5);

            // Row 6: Back Button
            GameObject r6Obj = CreateUIObj("Row6_BackButton", rowsBox.transform);
            RectTransform r6Rt = r6Obj.GetComponent<RectTransform>();
            r6Rt.sizeDelta = new Vector2(740f, 54f);
            Image r6Img = r6Obj.AddComponent<Image>();
            r6Img.color = new Color(0.12f, 0.16f, 0.22f, 0.65f);
            rowBgs.Add(r6Img);

            Button btnBack = CreateMenuButton("Btn_Back", r6Obj.transform, font, "KEMBALI", new Color(0.65f, 0.20f, 0.20f, 0.95f));
            RectTransform bRt = btnBack.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.5f);
            bRt.anchorMax = new Vector2(0.5f, 0.5f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.sizeDelta = new Vector2(280f, 44f);

            // Footer hint text
            TMP_Text hintTmp = CreateText("HintText", boxObj.transform, font, 16f, FontStyles.Italic,
                new Color(0.65f, 0.75f, 0.85f, 0.80f), TextAlignmentOptions.Center);
            RectTransform hRt = hintTmp.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0f);
            hRt.anchorMax = new Vector2(1f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 12f);
            hRt.sizeDelta = new Vector2(-40f, 30f);
            hintTmp.text = "<color=#FFE066>[WASD/D-Pad]</color> Navigasi  |  <color=#FFE066>[< >]</color> Ubah Nilai  |  <color=#FFE066>[A/Enter]</color> Pilih  |  <color=#FFE066>[B/Esc]</color> Kembali";

            // Connect SettingsPanel Serialized Fields
            SetField(settingsPanelComp, "rowBackgrounds", rowBgs);

            SetField(settingsPanelComp, "masterSlider", sMaster);
            SetField(settingsPanelComp, "masterValueText", txtMaster);
            SetField(settingsPanelComp, "masterPrevButton", bPrevMaster);
            SetField(settingsPanelComp, "masterNextButton", bNextMaster);

            SetField(settingsPanelComp, "musicSlider", sMusic);
            SetField(settingsPanelComp, "musicValueText", txtMusic);
            SetField(settingsPanelComp, "musicPrevButton", bPrevMusic);
            SetField(settingsPanelComp, "musicNextButton", bNextMusic);

            SetField(settingsPanelComp, "sfxSlider", sSfx);
            SetField(settingsPanelComp, "sfxValueText", txtSfx);
            SetField(settingsPanelComp, "sfxPrevButton", bPrevSfx);
            SetField(settingsPanelComp, "sfxNextButton", bNextSfx);

            SetField(settingsPanelComp, "qualityValueText", txtQuality);
            SetField(settingsPanelComp, "qualityPrevButton", bPrevQuality);
            SetField(settingsPanelComp, "qualityNextButton", bNextQuality);

            SetField(settingsPanelComp, "fullscreenValueText", txtFullscreen);
            SetField(settingsPanelComp, "fullscreenPrevButton", bPrevFullscreen);
            SetField(settingsPanelComp, "fullscreenNextButton", bNextFullscreen);

            SetField(settingsPanelComp, "camSensSlider", sCam);
            SetField(settingsPanelComp, "camSensValueText", txtCam);
            SetField(settingsPanelComp, "camSensPrevButton", bPrevCam);
            SetField(settingsPanelComp, "camSensNextButton", bNextCam);

            SetField(settingsPanelComp, "backButton", btnBack);

            // Save Prefab
            string folder = Path.GetDirectoryName(PrefabPath);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[SettingsPanelPrefabBuilder]</color> Successfully built SettingsPanel prefab at '{PrefabPath}'!");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return prefab;
        }

        private static Image CreateSliderRow(string name, Transform parent, TMP_FontAsset font, string title,
            out Slider slider, out TMP_Text valText, out Button prevBtn, out Button nextBtn)
        {
            GameObject rowObj = CreateUIObj(name, parent);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(740f, 54f);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.color = new Color(0.12f, 0.16f, 0.22f, 0.65f);

            // Title Label (left side)
            TMP_Text label = CreateText("Label", rowObj.transform, font, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            RectTransform lRt = label.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.40f, 1f);
            lRt.offsetMin = new Vector2(24f, 0f);
            lRt.offsetMax = Vector2.zero;
            label.text = title;

            // Prev Button "<"
            prevBtn = CreateSmallButton("Btn_Prev", rowObj.transform, font, "<");
            RectTransform pbRt = prevBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.42f, 0.5f);
            pbRt.anchorMax = new Vector2(0.42f, 0.5f);
            pbRt.pivot = new Vector2(0f, 0.5f);
            pbRt.sizeDelta = new Vector2(36f, 36f);

            // Slider
            slider = CreateSimpleSlider("Slider", rowObj.transform);
            RectTransform sRt = slider.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.48f, 0.5f);
            sRt.anchorMax = new Vector2(0.82f, 0.5f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(0f, 20f);

            // Next Button ">"
            nextBtn = CreateSmallButton("Btn_Next", rowObj.transform, font, ">");
            RectTransform nbRt = nextBtn.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.84f, 0.5f);
            nbRt.anchorMax = new Vector2(0.84f, 0.5f);
            nbRt.pivot = new Vector2(0f, 0.5f);
            nbRt.sizeDelta = new Vector2(36f, 36f);

            // Value text (right side)
            valText = CreateText("ValueText", rowObj.transform, font, 20f, FontStyles.Bold, new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Right);
            RectTransform vRt = valText.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.89f, 0f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = new Vector2(-20f, 0f);
            valText.text = "100%";

            return rowBg;
        }

        private static Image CreateChoiceRow(string name, Transform parent, TMP_FontAsset font, string title,
            out TMP_Text valText, out Button prevBtn, out Button nextBtn)
        {
            GameObject rowObj = CreateUIObj(name, parent);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(740f, 54f);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.color = new Color(0.12f, 0.16f, 0.22f, 0.65f);

            // Title Label (left side)
            TMP_Text label = CreateText("Label", rowObj.transform, font, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            RectTransform lRt = label.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.40f, 1f);
            lRt.offsetMin = new Vector2(24f, 0f);
            lRt.offsetMax = Vector2.zero;
            label.text = title;

            // Prev Button "<"
            prevBtn = CreateSmallButton("Btn_Prev", rowObj.transform, font, "<");
            RectTransform pbRt = prevBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.50f, 0.5f);
            pbRt.anchorMax = new Vector2(0.50f, 0.5f);
            pbRt.pivot = new Vector2(0f, 0.5f);
            pbRt.sizeDelta = new Vector2(40f, 38f);

            // Choice Value Text
            valText = CreateText("ChoiceText", rowObj.transform, font, 22f, FontStyles.Bold, new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            RectTransform vRt = valText.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.56f, 0f);
            vRt.anchorMax = new Vector2(0.82f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            valText.text = "HIGH";

            // Next Button ">"
            nextBtn = CreateSmallButton("Btn_Next", rowObj.transform, font, ">");
            RectTransform nbRt = nextBtn.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.83f, 0.5f);
            nbRt.anchorMax = new Vector2(0.83f, 0.5f);
            nbRt.pivot = new Vector2(0f, 0.5f);
            nbRt.sizeDelta = new Vector2(40f, 38f);

            return rowBg;
        }

        private static Slider CreateSimpleSlider(string name, Transform parent)
        {
            GameObject sliderObj = CreateUIObj(name, parent);
            Slider slider = sliderObj.AddComponent<Slider>();

            // Background
            GameObject bgObj = CreateUIObj("Background", sliderObj.transform);
            SetFullStretch(bgObj.GetComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.18f, 0.22f, 0.28f, 1f);

            // Fill Area
            GameObject fillArea = CreateUIObj("Fill Area", sliderObj.transform);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(5f, 0f);
            faRt.offsetMax = new Vector2(-5f, 0f);

            GameObject fill = CreateUIObj("Fill", fillArea.transform);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            SetFullStretch(fRt);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.20f, 0.55f, 0.95f, 1f);

            // Handle Slide Area
            GameObject handleArea = CreateUIObj("Handle Slide Area", sliderObj.transform);
            SetFullStretch(handleArea.GetComponent<RectTransform>());

            GameObject handle = CreateUIObj("Handle", handleArea.transform);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(24f, 24f);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = new Color(1f, 0.9f, 0.3f, 1f);

            slider.targetGraphic = handleImg;
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.direction = Slider.Direction.LeftToRight;

            return slider;
        }

        private static Button CreateSmallButton(string name, Transform parent, TMP_FontAsset font, string label)
        {
            GameObject btnObj = CreateUIObj(name, parent);
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.22f, 0.28f, 0.38f, 0.95f);

            Button btn = btnObj.AddComponent<Button>();

            TMP_Text txt = CreateText("Label", btnObj.transform, font, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(txt.GetComponent<RectTransform>());
            txt.text = label;

            return btn;
        }

        private static Button CreateMenuButton(string name, Transform parent, TMP_FontAsset font, string label, Color bgColor)
        {
            GameObject btnObj = CreateUIObj(name, parent);
            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();

            TMP_Text txt = CreateText("Label", btnObj.transform, font, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(txt.GetComponent<RectTransform>());
            txt.text = label;

            return btn;
        }

        private static GameObject CreateUIObj(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = CreateUIObj(name, parent);
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            return tmp;
        }

        private static void SetFullStretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-padding, -padding);
            rt.offsetMax = new Vector2(padding, padding);
        }

        private static void SetField(object target, string fieldName, object value)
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
