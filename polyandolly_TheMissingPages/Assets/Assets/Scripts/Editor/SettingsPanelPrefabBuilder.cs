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
    /// Procedurally builds the modern Two-Tab SettingsPanel.prefab (General & Audio + Advanced Graphics).
    /// Supports Keyboard (WASD/Arrows/Enter/Esc/Q/E), Gamepad (D-Pad/Stick/A/B/LB/RB), and Mouse.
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

            // 2. Settings Box Panel (W: 860, H: 740)
            GameObject boxObj = CreateUIObj("SettingsBox", root.transform);
            RectTransform boxRt = boxObj.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(860f, 740f);

            Image boxImg = boxObj.AddComponent<Image>();
            boxImg.color = new Color(0.08f, 0.11f, 0.16f, 0.98f);

            // Title "PENGATURAN"
            TMP_Text titleTmp = CreateText("TitleText", boxObj.transform, font, 40f, FontStyles.Bold,
                new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            RectTransform tRt = titleTmp.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -10f);
            tRt.sizeDelta = new Vector2(-40f, 44f);
            titleTmp.text = "PENGATURAN";

            // 3. Tab Headers Container
            GameObject tabsBox = CreateUIObj("TabHeaderContainer", boxObj.transform);
            RectTransform tabsRt = tabsBox.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0.5f, 1f);
            tabsRt.anchorMax = new Vector2(0.5f, 1f);
            tabsRt.pivot = new Vector2(0.5f, 1f);
            tabsRt.anchoredPosition = new Vector2(0f, -56f);
            tabsRt.sizeDelta = new Vector2(800f, 42f);

            // Tab 0 Button: General
            GameObject tab0Obj = CreateUIObj("Btn_TabGeneral", tabsBox.transform);
            RectTransform t0Rt = tab0Obj.GetComponent<RectTransform>();
            t0Rt.anchorMin = new Vector2(0f, 0f);
            t0Rt.anchorMax = new Vector2(0.49f, 1f);
            t0Rt.offsetMin = Vector2.zero;
            t0Rt.offsetMax = Vector2.zero;
            Image tab0Bg = tab0Obj.AddComponent<Image>();
            tab0Bg.color = new Color(0.25f, 0.50f, 0.90f, 1.0f);
            Button btnTab0 = tab0Obj.AddComponent<Button>();
            TMP_Text txtTab0 = CreateText("Label", tab0Obj.transform, font, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(txtTab0.GetComponent<RectTransform>());
            txtTab0.text = "1. UMUM & AUDIO";

            // Tab 1 Button: Advanced Graphics
            GameObject tab1Obj = CreateUIObj("Btn_TabAdvanced", tabsBox.transform);
            RectTransform t1Rt = tab1Obj.GetComponent<RectTransform>();
            t1Rt.anchorMin = new Vector2(0.51f, 0f);
            t1Rt.anchorMax = new Vector2(1f, 1f);
            t1Rt.offsetMin = Vector2.zero;
            t1Rt.offsetMax = Vector2.zero;
            Image tab1Bg = tab1Obj.AddComponent<Image>();
            tab1Bg.color = new Color(0.10f, 0.14f, 0.20f, 0.80f);
            Button btnTab1 = tab1Obj.AddComponent<Button>();
            TMP_Text txtTab1 = CreateText("Label", tab1Obj.transform, font, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(txtTab1.GetComponent<RectTransform>());
            txtTab1.text = "2. GRAFIS LANJUTAN (ADVANCED)";

            // 4. Content Area Container
            GameObject contentArea = CreateUIObj("ContentArea", boxObj.transform);
            RectTransform caRt = contentArea.GetComponent<RectTransform>();
            caRt.anchorMin = new Vector2(0.5f, 0.5f);
            caRt.anchorMax = new Vector2(0.5f, 0.5f);
            caRt.pivot = new Vector2(0.5f, 0.5f);
            caRt.anchoredPosition = new Vector2(0f, -12f);
            caRt.sizeDelta = new Vector2(800f, 570f);

            // ==========================================
            // TAB 0: GENERAL & AUDIO CONTAINER
            // ==========================================
            GameObject generalBox = CreateUIObj("GeneralContainer", contentArea.transform);
            SetFullStretch(generalBox.GetComponent<RectTransform>());
            var vlg0 = generalBox.AddComponent<VerticalLayoutGroup>();
            vlg0.spacing = 10f;
            vlg0.childAlignment = TextAnchor.UpperCenter;
            vlg0.childControlWidth = true;
            vlg0.childControlHeight = false;
            vlg0.childForceExpandWidth = true;
            vlg0.childForceExpandHeight = false;

            var generalRowBgs = new List<Image>();

            // Row 0: Master Volume
            var r0 = CreateSliderRow("Row0_MasterVol", generalBox.transform, font, "VOLUME MASTER", out Slider sMaster, out TMP_Text txtMaster, out Button bPrevMaster, out Button bNextMaster);
            generalRowBgs.Add(r0);

            // Row 1: Music Volume
            var r1 = CreateSliderRow("Row1_MusicVol", generalBox.transform, font, "VOLUME MUSIK", out Slider sMusic, out TMP_Text txtMusic, out Button bPrevMusic, out Button bNextMusic);
            generalRowBgs.Add(r1);

            // Row 2: SFX Volume
            var r2 = CreateSliderRow("Row2_SfxVol", generalBox.transform, font, "VOLUME SFX", out Slider sSfx, out TMP_Text txtSfx, out Button bPrevSfx, out Button bNextSfx);
            generalRowBgs.Add(r2);

            // Row 3: Camera Sensitivity
            var r3 = CreateSliderRow("Row3_CamSens", generalBox.transform, font, "SENSITIVITAS KAMERA", out Slider sCam, out TMP_Text txtCam, out Button bPrevCam, out Button bNextCam);
            generalRowBgs.Add(r3);

            // Row 4: Graphic Quality Preset
            var r4 = CreateChoiceRow("Row4_QualityPreset", generalBox.transform, font, "PRESET KUALITAS GRAFIS", out TMP_Text txtQuality, out Button bPrevQuality, out Button bNextQuality);
            generalRowBgs.Add(r4);

            // Row 5: Back Button
            GameObject r5Obj = CreateUIObj("Row5_BackButton", generalBox.transform);
            RectTransform r5Rt = r5Obj.GetComponent<RectTransform>();
            r5Rt.sizeDelta = new Vector2(800f, 48f);
            Image r5Img = r5Obj.AddComponent<Image>();
            r5Img.color = new Color(0.12f, 0.16f, 0.22f, 0.65f);
            generalRowBgs.Add(r5Img);

            Button btnGeneralBack = CreateMenuButton("Btn_GeneralBack", r5Obj.transform, font, "KEMBALI", new Color(0.65f, 0.20f, 0.20f, 0.95f));
            RectTransform gbRt = btnGeneralBack.GetComponent<RectTransform>();
            gbRt.anchorMin = new Vector2(0.5f, 0.5f);
            gbRt.anchorMax = new Vector2(0.5f, 0.5f);
            gbRt.pivot = new Vector2(0.5f, 0.5f);
            gbRt.sizeDelta = new Vector2(280f, 40f);

            // ==========================================
            // TAB 1: ADVANCED GRAPHICS CONTAINER
            // ==========================================
            GameObject advancedBox = CreateUIObj("AdvancedContainer", contentArea.transform);
            SetFullStretch(advancedBox.GetComponent<RectTransform>());
            var vlg1 = advancedBox.AddComponent<VerticalLayoutGroup>();
            vlg1.spacing = 5f;
            vlg1.childAlignment = TextAnchor.UpperCenter;
            vlg1.childControlWidth = true;
            vlg1.childControlHeight = false;
            vlg1.childForceExpandWidth = true;
            vlg1.childForceExpandHeight = false;

            var advancedRowBgs = new List<Image>();

            // Row 0: Resolution
            var ar0 = CreateChoiceRow("Row0_Resolution", advancedBox.transform, font, "RESOLUSI LAYAR", out TMP_Text txtRes, out Button bPrevRes, out Button bNextRes, 40f);
            advancedRowBgs.Add(ar0);

            // Row 1: Display Mode
            var ar1 = CreateChoiceRow("Row1_DisplayMode", advancedBox.transform, font, "MODE TAMPILAN", out TMP_Text txtDisp, out Button bPrevDisp, out Button bNextDisp, 40f);
            advancedRowBgs.Add(ar1);

            // Row 2: V-Sync
            var ar2 = CreateChoiceRow("Row2_Vsync", advancedBox.transform, font, "SINKRONISASI VERTIKAL (V-SYNC)", out TMP_Text txtVsync, out Button bPrevVsync, out Button bNextVsync, 40f);
            advancedRowBgs.Add(ar2);

            // Row 3: Anti-Aliasing Mode
            var ar3 = CreateChoiceRow("Row3_AntiAliasing", advancedBox.transform, font, "ANTI-ALIASING (TEPI HALUS)", out TMP_Text txtAA, out Button bPrevAA, out Button bNextAA, 40f);
            advancedRowBgs.Add(ar3);

            // Row 4: MSAA Quality
            var ar4 = CreateChoiceRow("Row4_MSAA", advancedBox.transform, font, "HARDWARE MSAA (MULTI-SAMPLING)", out TMP_Text txtMsaa, out Button bPrevMsaa, out Button bNextMsaa, 40f);
            advancedRowBgs.Add(ar4);

            // Row 5: Render Scale
            var ar5 = CreateChoiceRow("Row5_RenderScale", advancedBox.transform, font, "SKALA RESOLUSI (RENDER SCALE)", out TMP_Text txtScale, out Button bPrevScale, out Button bNextScale, 40f);
            advancedRowBgs.Add(ar5);

            // Row 6: Shadow Quality
            var ar6 = CreateChoiceRow("Row6_ShadowQuality", advancedBox.transform, font, "KUALITAS BAYANGAN NYATA", out TMP_Text txtShadow, out Button bPrevShadow, out Button bNextShadow, 40f);
            advancedRowBgs.Add(ar6);

            // Row 7: Bloom
            var ar7 = CreateChoiceRow("Row7_Bloom", advancedBox.transform, font, "EFEK PENDARAN CAHAYA (BLOOM)", out TMP_Text txtBloom, out Button bPrevBloom, out Button bNextBloom, 40f);
            advancedRowBgs.Add(ar7);

            // Row 8: SSAO
            var ar8 = CreateChoiceRow("Row8_SSAO", advancedBox.transform, font, "AMBIENT OCCLUSION (SSAO)", out TMP_Text txtSSAO, out Button bPrevSSAO, out Button bNextSSAO, 40f);
            advancedRowBgs.Add(ar8);

            // Row 9: FPS Limit
            var ar9 = CreateChoiceRow("Row9_FpsLimit", advancedBox.transform, font, "BATAS FRAME RATE (FPS)", out TMP_Text txtFps, out Button bPrevFps, out Button bNextFps, 40f);
            advancedRowBgs.Add(ar9);

            // Row 10: Reset Defaults Button
            GameObject ar10Obj = CreateUIObj("Row10_ResetDefaults", advancedBox.transform);
            RectTransform ar10Rt = ar10Obj.GetComponent<RectTransform>();
            ar10Rt.sizeDelta = new Vector2(800f, 40f);
            Image ar10Img = ar10Obj.AddComponent<Image>();
            ar10Img.color = new Color(0.12f, 0.16f, 0.22f, 0.65f);
            advancedRowBgs.Add(ar10Img);

            Button btnResetDefaults = CreateMenuButton("Btn_ResetDefaults", ar10Obj.transform, font, "RESET KE DEFAULT PABRIK", new Color(0.45f, 0.35f, 0.15f, 0.95f));
            RectTransform rdRt = btnResetDefaults.GetComponent<RectTransform>();
            rdRt.anchorMin = new Vector2(0.5f, 0.5f);
            rdRt.anchorMax = new Vector2(0.5f, 0.5f);
            rdRt.pivot = new Vector2(0.5f, 0.5f);
            rdRt.sizeDelta = new Vector2(340f, 34f);

            // Row 11: Advanced Back Button
            GameObject ar11Obj = CreateUIObj("Row11_BackButton", advancedBox.transform);
            RectTransform ar11Rt = ar11Obj.GetComponent<RectTransform>();
            ar11Rt.sizeDelta = new Vector2(800f, 40f);
            Image ar11Img = ar11Obj.AddComponent<Image>();
            ar11Img.color = new Color(0.12f, 0.16f, 0.22f, 0.65f);
            advancedRowBgs.Add(ar11Img);

            Button btnAdvancedBack = CreateMenuButton("Btn_AdvancedBack", ar11Obj.transform, font, "KEMBALI", new Color(0.65f, 0.20f, 0.20f, 0.95f));
            RectTransform abRt = btnAdvancedBack.GetComponent<RectTransform>();
            abRt.anchorMin = new Vector2(0.5f, 0.5f);
            abRt.anchorMax = new Vector2(0.5f, 0.5f);
            abRt.pivot = new Vector2(0.5f, 0.5f);
            abRt.sizeDelta = new Vector2(280f, 34f);

            // Initially show General, hide Advanced
            generalBox.SetActive(true);
            advancedBox.SetActive(false);

            // 5. Footer Hint Text
            TMP_Text hintTmp = CreateText("HintText", boxObj.transform, font, 18f, FontStyles.Normal,
                Color.white, TextAlignmentOptions.Center);
            RectTransform hRt = hintTmp.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0f);
            hRt.anchorMax = new Vector2(1f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 10f);
            hRt.sizeDelta = new Vector2(-40f, 32f);
            hintTmp.text = "<color=#FFE066><b>[WASD/D-Pad]</b></color> <b>Navigasi</b>  |  <color=#FFE066><b>[< >]</b></color> <b>Ubah</b>  |  <color=#FFE066><b>[Q/E/LB/RB]</b></color> <b>Ganti Tab</b>  |  <color=#FFE066><b>[A/Enter]</b></color> <b>Pilih</b>  |  <color=#FFE066><b>[B/Esc]</b></color> <b>Kembali</b>";

            // 6. Connect SettingsPanel Serialized Fields
            SetField(settingsPanelComp, "tabGeneralButton", btnTab0);
            SetField(settingsPanelComp, "tabAdvancedButton", btnTab1);
            SetField(settingsPanelComp, "tabGeneralBg", tab0Bg);
            SetField(settingsPanelComp, "tabAdvancedBg", tab1Bg);
            SetField(settingsPanelComp, "tabGeneralText", txtTab0);
            SetField(settingsPanelComp, "tabAdvancedText", txtTab1);

            SetField(settingsPanelComp, "generalContainer", generalBox);
            SetField(settingsPanelComp, "advancedContainer", advancedBox);

            SetField(settingsPanelComp, "generalRowBackgrounds", generalRowBgs);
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

            SetField(settingsPanelComp, "camSensSlider", sCam);
            SetField(settingsPanelComp, "camSensValueText", txtCam);
            SetField(settingsPanelComp, "camSensPrevButton", bPrevCam);
            SetField(settingsPanelComp, "camSensNextButton", bNextCam);

            SetField(settingsPanelComp, "qualityValueText", txtQuality);
            SetField(settingsPanelComp, "qualityPrevButton", bPrevQuality);
            SetField(settingsPanelComp, "qualityNextButton", bNextQuality);

            SetField(settingsPanelComp, "generalBackButton", btnGeneralBack);

            // Tab 1 Fields
            SetField(settingsPanelComp, "advancedRowBackgrounds", advancedRowBgs);

            SetField(settingsPanelComp, "resolutionValueText", txtRes);
            SetField(settingsPanelComp, "resolutionPrevButton", bPrevRes);
            SetField(settingsPanelComp, "resolutionNextButton", bNextRes);

            SetField(settingsPanelComp, "displayModeValueText", txtDisp);
            SetField(settingsPanelComp, "displayModePrevButton", bPrevDisp);
            SetField(settingsPanelComp, "displayModeNextButton", bNextDisp);

            SetField(settingsPanelComp, "vsyncValueText", txtVsync);
            SetField(settingsPanelComp, "vsyncPrevButton", bPrevVsync);
            SetField(settingsPanelComp, "vsyncNextButton", bNextVsync);

            SetField(settingsPanelComp, "antiAliasingValueText", txtAA);
            SetField(settingsPanelComp, "antiAliasingPrevButton", bPrevAA);
            SetField(settingsPanelComp, "antiAliasingNextButton", bNextAA);

            SetField(settingsPanelComp, "msaaValueText", txtMsaa);
            SetField(settingsPanelComp, "msaaPrevButton", bPrevMsaa);
            SetField(settingsPanelComp, "msaaNextButton", bNextMsaa);

            SetField(settingsPanelComp, "renderScaleValueText", txtScale);
            SetField(settingsPanelComp, "renderScalePrevButton", bPrevScale);
            SetField(settingsPanelComp, "renderScaleNextButton", bNextScale);

            SetField(settingsPanelComp, "shadowQualityValueText", txtShadow);
            SetField(settingsPanelComp, "shadowQualityPrevButton", bPrevShadow);
            SetField(settingsPanelComp, "shadowQualityNextButton", bNextShadow);

            SetField(settingsPanelComp, "bloomValueText", txtBloom);
            SetField(settingsPanelComp, "bloomPrevButton", bPrevBloom);
            SetField(settingsPanelComp, "bloomNextButton", bNextBloom);

            SetField(settingsPanelComp, "ssaoValueText", txtSSAO);
            SetField(settingsPanelComp, "ssaoPrevButton", bPrevSSAO);
            SetField(settingsPanelComp, "ssaoNextButton", bNextSSAO);

            SetField(settingsPanelComp, "fpsLimitValueText", txtFps);
            SetField(settingsPanelComp, "fpsLimitPrevButton", bPrevFps);
            SetField(settingsPanelComp, "fpsLimitNextButton", bNextFps);

            SetField(settingsPanelComp, "resetDefaultsButton", btnResetDefaults);
            SetField(settingsPanelComp, "advancedBackButton", btnAdvancedBack);

            // 7. Save Prefab
            string folder = Path.GetDirectoryName(PrefabPath);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[SettingsPanelPrefabBuilder]</color> Successfully built Two-Tab SettingsPanel prefab at '{PrefabPath}'!");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return prefab;
        }

        private static Image CreateSliderRow(string name, Transform parent, TMP_FontAsset font, string title,
            out Slider slider, out TMP_Text valText, out Button prevBtn, out Button nextBtn, float rowHeight = 48f)
        {
            GameObject rowObj = CreateUIObj(name, parent);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(800f, rowHeight);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.color = new Color(0.12f, 0.16f, 0.22f, 0.65f);

            // Title Label (left side)
            TMP_Text label = CreateText("Label", rowObj.transform, font, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            RectTransform lRt = label.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.42f, 1f);
            lRt.offsetMin = new Vector2(20f, 0f);
            lRt.offsetMax = Vector2.zero;
            label.text = title;

            // Prev Button "<"
            prevBtn = CreateSmallButton("Btn_Prev", rowObj.transform, font, "<");
            RectTransform pbRt = prevBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.44f, 0.5f);
            pbRt.anchorMax = new Vector2(0.44f, 0.5f);
            pbRt.pivot = new Vector2(0f, 0.5f);
            pbRt.sizeDelta = new Vector2(34f, 32f);

            // Slider
            slider = CreateSimpleSlider("Slider", rowObj.transform);
            RectTransform sRt = slider.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.50f, 0.5f);
            sRt.anchorMax = new Vector2(0.80f, 0.5f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(0f, 18f);

            // Next Button ">"
            nextBtn = CreateSmallButton("Btn_Next", rowObj.transform, font, ">");
            RectTransform nbRt = nextBtn.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.82f, 0.5f);
            nbRt.anchorMax = new Vector2(0.82f, 0.5f);
            nbRt.pivot = new Vector2(0f, 0.5f);
            nbRt.sizeDelta = new Vector2(34f, 32f);

            // Value text (right side)
            valText = CreateText("ValueText", rowObj.transform, font, 22f, FontStyles.Bold, new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Right);
            RectTransform vRt = valText.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.87f, 0f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = new Vector2(-16f, 0f);
            valText.text = "100%";

            return rowBg;
        }

        private static Image CreateChoiceRow(string name, Transform parent, TMP_FontAsset font, string title,
            out TMP_Text valText, out Button prevBtn, out Button nextBtn, float rowHeight = 44f)
        {
            GameObject rowObj = CreateUIObj(name, parent);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(800f, rowHeight);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.color = new Color(0.12f, 0.16f, 0.22f, 0.65f);

            // Title Label (left side)
            TMP_Text label = CreateText("Label", rowObj.transform, font, 21f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            RectTransform lRt = label.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.44f, 1f);
            lRt.offsetMin = new Vector2(20f, 0f);
            lRt.offsetMax = Vector2.zero;
            label.text = title;

            // Prev Button "<"
            prevBtn = CreateSmallButton("Btn_Prev", rowObj.transform, font, "<");
            RectTransform pbRt = prevBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.46f, 0.5f);
            pbRt.anchorMax = new Vector2(0.46f, 0.5f);
            pbRt.pivot = new Vector2(0f, 0.5f);
            pbRt.sizeDelta = new Vector2(34f, 32f);

            // Choice Value Text
            valText = CreateText("ChoiceText", rowObj.transform, font, 22f, FontStyles.Bold, new Color(1f, 0.85f, 0.2f, 1f), TextAlignmentOptions.Center);
            RectTransform vRt = valText.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.52f, 0f);
            vRt.anchorMax = new Vector2(0.85f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            valText.text = "HIGH";

            // Next Button ">"
            nextBtn = CreateSmallButton("Btn_Next", rowObj.transform, font, ">");
            RectTransform nbRt = nextBtn.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.87f, 0.5f);
            nbRt.anchorMax = new Vector2(0.87f, 0.5f);
            nbRt.pivot = new Vector2(0f, 0.5f);
            nbRt.sizeDelta = new Vector2(34f, 32f);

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
            faRt.offsetMin = new Vector2(4f, 0f);
            faRt.offsetMax = new Vector2(-4f, 0f);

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
            hRt.sizeDelta = new Vector2(20f, 20f);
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

            TMP_Text txt = CreateText("Label", btnObj.transform, font, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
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
            tmp.extraPadding = true;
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
