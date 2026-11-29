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
    /// Builds the authentic 3-Tab Tearaway Spiral Notebook SettingsPanel.prefab:
    /// - Tab 0: Kontrol (Sensitivitas Kamera & Mouse, Invert Y, Getaran + Read-Only Gamepad & Keyboard Visual Guides)
    /// - Tab 1: Suara (Master, Musik, SFX Volume)
    /// - Tab 2: Grafis (10 Advanced Graphics Options in 2x5 grid + Quality Preset + Reset Default)
    /// Saves to Assets/Assets/Prefabs/UI/SettingsPanel.prefab.
    /// </summary>
    public static class SettingsPanelPrefabBuilder
    {
        public const string PrefabPath = "Assets/Assets/Prefabs/UI/SettingsPanel.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private const string NotebookShellPath = "Assets/Resources/UI/TearawayUI/Settings/settings_notebook_shell.png";
        private const string TabActivePath = "Assets/Resources/UI/TearawayUI/Settings/settings_tab_active.png";
        private const string TabInactivePath = "Assets/Resources/UI/TearawayUI/Settings/settings_tab_inactive.png";
        private const string RowNavyPath = "Assets/Resources/UI/TearawayUI/Settings/settings_row_navy.png";
        private const string PillCobaltPath = "Assets/Resources/UI/TearawayUI/Settings/settings_pill_cobalt.png";
        private const string BtnRedPath = "Assets/Resources/UI/TearawayUI/Settings/settings_btn_red.png";
        private const string BtnCobaltPath = "Assets/Resources/UI/TearawayUI/Settings/settings_btn_cobalt.png";
        private const string CardGamepadMiniPath = "Assets/Resources/UI/TearawayUI/Settings/settings_card_gamepad_mini.png";
        private const string CardKeyboardMiniPath = "Assets/Resources/UI/TearawayUI/Settings/settings_card_keyboard_mini.png";
        private const string GuideGamepadBoardPath = "Assets/Resources/UI/TearawayUI/Settings/settings_guide_gamepad_board.png";
        private const string GuideKeyboardBoardPath = "Assets/Resources/UI/TearawayUI/Settings/settings_guide_keyboard_board.png";

        private static readonly Color InkSepia = new Color(0.14f, 0.10f, 0.07f, 1f);
        private static readonly Color PaperCream = new Color(0.98f, 0.96f, 0.90f, 1f);
        private static readonly Color GoldAccent = new Color(0.96f, 0.78f, 0.24f, 1f);

        [MenuItem("Tools/Poly & Olly/Build Settings Panel Prefab")]
        public static GameObject BuildPrefab()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

            Sprite shellSprite = AssetDatabase.LoadAssetAtPath<Sprite>(NotebookShellPath);
            Sprite tabActiveSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TabActivePath);
            Sprite tabInactiveSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TabInactivePath);
            Sprite rowNavySprite = AssetDatabase.LoadAssetAtPath<Sprite>(RowNavyPath);
            Sprite pillCobaltSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PillCobaltPath);
            Sprite btnRedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BtnRedPath);
            Sprite btnCobaltSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BtnCobaltPath);
            Sprite cardGamepadMini = AssetDatabase.LoadAssetAtPath<Sprite>(CardGamepadMiniPath);
            Sprite cardKeyboardMini = AssetDatabase.LoadAssetAtPath<Sprite>(CardKeyboardMiniPath);
            Sprite guideGamepadBoard = AssetDatabase.LoadAssetAtPath<Sprite>(GuideGamepadBoardPath);
            Sprite guideKeyboardBoard = AssetDatabase.LoadAssetAtPath<Sprite>(GuideKeyboardBoardPath);

            // 1. Root Modal Overlay
            GameObject root = new GameObject("SettingsPanel", typeof(RectTransform));
            SetFullStretch(root.GetComponent<RectTransform>());
            Image backdropImg = root.AddComponent<Image>();
            backdropImg.color = new Color(0.08f, 0.06f, 0.05f, 0.72f);

            var settingsPanelComp = root.AddComponent<SettingsPanel>();

            // 2. Top Bookmark Tabs (Behind top-left edge of blue spiral notebook)
            GameObject tabsHolder = CreateUIObj("BookmarkTabs", root.transform);
            SetCenterRect(tabsHolder.GetComponent<RectTransform>(), 0f, 444f, 1500f, 110f);

            Button btnTabKontrol = CreateBookmarkTab("Btn_TabKontrol", tabsHolder.transform, font, "Kontrol",
                -455f, true, tabActiveSprite, tabInactiveSprite, out Image tabKontrolBg, out TMP_Text tabKontrolTxt);
            Button btnTabSuara = CreateBookmarkTab("Btn_TabSuara", tabsHolder.transform, font, "Suara",
                -265f, false, tabActiveSprite, tabInactiveSprite, out Image tabSuaraBg, out TMP_Text tabSuaraTxt);
            Button btnTabGrafis = CreateBookmarkTab("Btn_TabGrafis", tabsHolder.transform, font, "Grafis",
                -75f, false, tabActiveSprite, tabInactiveSprite, out Image tabGrafisBg, out TMP_Text tabGrafisTxt);

            // 3. Spiral Notebook Shell (1500x925 centered slightly lower to give tabs room)
            GameObject boxObj = CreateUIObj("SettingsNotebookShell", root.transform);
            SetCenterRect(boxObj.GetComponent<RectTransform>(), 0f, -24f, 1500f, 925f);
            Image boxImg = boxObj.AddComponent<Image>();
            boxImg.sprite = shellSprite;
            boxImg.color = Color.white;
            boxImg.preserveAspect = false;

            // Dynamic Page Title in Cream Header Band
            TMP_Text pageTitleTmp = CreateText("TitleText", boxObj.transform, font, 34f, FontStyles.Bold,
                InkSepia, TextAlignmentOptions.Center);
            SetCenterRect(pageTitleTmp.GetComponent<RectTransform>(), 12f, 356f, 1120f, 56f);
            pageTitleTmp.text = "Kontrol";

            // 4. Content Area inside the brown stitched leather frame
            GameObject contentArea = CreateUIObj("ContentArea", boxObj.transform);
            SetCenterRect(contentArea.GetComponent<RectTransform>(), 12f, -8f, 1200f, 615f);

            // ==========================================================
            // TAB 0: KONTROL (MAIN + READ-ONLY GAMEPAD & KEYBOARD GUIDES)
            // ==========================================================
            GameObject kontrolBox = CreateUIObj("KontrolContainer", contentArea.transform);
            SetFullStretch(kontrolBox.GetComponent<RectTransform>());

            // 0A: Kontrol Main View (Left: 4 settings rows + buttons, Right: 2 guide cards)
            GameObject kontrolMainView = CreateUIObj("KontrolMainView", kontrolBox.transform);
            SetFullStretch(kontrolMainView.GetComponent<RectTransform>());

            var kontrolRowBgs = new List<Image>();

            // Left Column Controls (width 570)
            var kr0 = CreateCompactSliderRow("Row0_CamSens", kontrolMainView.transform, font, "1. Sensitivitas Kamera",
                -300f, 232f, 570f, 84f, rowNavySprite, pillCobaltSprite,
                out Slider sCam, out TMP_Text txtCam, out Button bPrevCam, out Button bNextCam);
            kontrolRowBgs.Add(kr0);

            var kr1 = CreateCompactSliderRow("Row1_MouseSens", kontrolMainView.transform, font, "2. Sensitivitas Mouse",
                -300f, 134f, 570f, 84f, rowNavySprite, pillCobaltSprite,
                out Slider sMouse, out TMP_Text txtMouse, out Button bPrevMouse, out Button bNextMouse);
            kontrolRowBgs.Add(kr1);

            var kr2 = CreateCompactChoiceRow("Row2_InvertY", kontrolMainView.transform, font, "3. Balik Sumbu Y",
                -300f, 36f, 570f, 84f, rowNavySprite, pillCobaltSprite,
                out TMP_Text txtInvY, out Button bPrevInvY, out Button bNextInvY);
            kontrolRowBgs.Add(kr2);

            var kr3 = CreateCompactChoiceRow("Row3_Vibration", kontrolMainView.transform, font, "4. Getaran Kontroler",
                -300f, -62f, 570f, 84f, rowNavySprite, pillCobaltSprite,
                out TMP_Text txtVib, out Button bPrevVib, out Button bNextVib);
            kontrolRowBgs.Add(kr3);

            // Right Column: 2 Visual Guide Cards (Read-Only)
            Button btnOpenGamepad = CreateGuideCardButton("Row4_CardGamepadGuide", kontrolMainView.transform, font,
                cardGamepadMini, "Lihat Panduan Gamepad  ›", 300f, 152f, 560f, 218f, out Image cardGpBg);
            kontrolRowBgs.Add(cardGpBg);

            Button btnOpenKeyboard = CreateGuideCardButton("Row5_CardKeyboardGuide", kontrolMainView.transform, font,
                cardKeyboardMini, "Lihat Panduan Keyboard  ›", 300f, -86f, 560f, 218f, out Image cardKbBg);
            kontrolRowBgs.Add(cardKbBg);

            // Read-Only Info Note
            TMP_Text readOnlyNote = CreateText("ReadOnlyNote", kontrolMainView.transform, font, 15.5f, FontStyles.Italic,
                new Color(0.98f, 0.94f, 0.84f, 0.92f), TextAlignmentOptions.Center);
            SetCenterRect(readOnlyNote.GetComponent<RectTransform>(), 300f, -222f, 560f, 32f);
            readOnlyNote.text = "Tata letak tombol bersifat tetap (hanya untuk melihat fungsi tombol).";

            // Bottom Action Buttons for Kontrol Tab (Left column bottom)
            Button btnResetKontrol = CreateCraftActionButton("Row6_ResetKontrol", kontrolMainView.transform, font,
                "RESET KONTROL", btnCobaltSprite, -445f, -236f, 272f, 76f, out Image resetKontrolBg);
            kontrolRowBgs.Add(resetKontrolBg);

            Button btnKontrolBack = CreateCraftActionButton("Row7_BackKontrol", kontrolMainView.transform, font,
                "KEMBALI", btnRedSprite, -155f, -236f, 272f, 76f, out Image backKontrolBg);
            kontrolRowBgs.Add(backKontrolBg);

            // 0B: Read-Only Gamepad Guide Sub-Page (03d)
            GameObject gamepadGuideView = CreateUIObj("GamepadGuideView", kontrolBox.transform);
            SetFullStretch(gamepadGuideView.GetComponent<RectTransform>());

            GameObject gpBoardObj = CreateUIObj("GamepadBoardImage", gamepadGuideView.transform);
            SetCenterRect(gpBoardObj.GetComponent<RectTransform>(), 0f, 42f, 1170f, 475f);
            Image gpBoardImg = gpBoardObj.AddComponent<Image>();
            gpBoardImg.sprite = guideGamepadBoard;
            gpBoardImg.color = Color.white;
            gpBoardImg.preserveAspect = true;
            gpBoardImg.raycastTarget = false;

            Button btnGamepadGuideBack = CreateCraftActionButton("Btn_BackFromGamepad", gamepadGuideView.transform, font,
                "‹  KEMBALI KE KONTROL", btnCobaltSprite, 0f, -248f, 340f, 74f, out _);
            gamepadGuideView.SetActive(false);

            // 0C: Read-Only Keyboard Guide Sub-Page (03e)
            GameObject keyboardGuideView = CreateUIObj("KeyboardGuideView", kontrolBox.transform);
            SetFullStretch(keyboardGuideView.GetComponent<RectTransform>());

            GameObject kbBoardObj = CreateUIObj("KeyboardBoardImage", keyboardGuideView.transform);
            SetCenterRect(kbBoardObj.GetComponent<RectTransform>(), 0f, 46f, 1170f, 502f);
            Image kbBoardImg = kbBoardObj.AddComponent<Image>();
            kbBoardImg.sprite = guideKeyboardBoard;
            kbBoardImg.color = Color.white;
            kbBoardImg.preserveAspect = true;
            kbBoardImg.raycastTarget = false;

            Button btnKeyboardGuideBack = CreateCraftActionButton("Btn_BackFromKeyboard", keyboardGuideView.transform, font,
                "‹  KEMBALI KE KONTROL", btnCobaltSprite, 0f, -248f, 340f, 74f, out _);
            keyboardGuideView.SetActive(false);

            // ==========================================================
            // TAB 1: SUARA (3 WIDE AUDIO SLIDER ROWS)
            // ==========================================================
            GameObject generalBox = CreateUIObj("SuaraContainer", contentArea.transform);
            SetFullStretch(generalBox.GetComponent<RectTransform>());

            var generalRowBgs = new List<Image>();

            var sr0 = CreateWideAudioSliderRow("Row0_MasterVol", generalBox.transform, font, "1. Volume Master",
                0f, 195f, 1080f, 102f, rowNavySprite,
                out Slider sMaster, out TMP_Text txtMaster, out Button bPrevMaster, out Button bNextMaster);
            generalRowBgs.Add(sr0);

            var sr1 = CreateWideAudioSliderRow("Row1_MusicVol", generalBox.transform, font, "2. Volume Musik (BGM)",
                0f, 72f, 1080f, 102f, rowNavySprite,
                out Slider sMusic, out TMP_Text txtMusic, out Button bPrevMusic, out Button bNextMusic);
            generalRowBgs.Add(sr1);

            var sr2 = CreateWideAudioSliderRow("Row2_SfxVol", generalBox.transform, font, "3. Volume Efek Suara (SFX)",
                0f, -51f, 1080f, 102f, rowNavySprite,
                out Slider sSfx, out TMP_Text txtSfx, out Button bPrevSfx, out Button bNextSfx);
            generalRowBgs.Add(sr2);

            Button btnGeneralBack = CreateCraftActionButton("Row3_BackSuara", generalBox.transform, font,
                "KEMBALI", btnRedSprite, 0f, -220f, 310f, 82f, out Image backSuaraBg);
            generalRowBgs.Add(backSuaraBg);
            generalBox.SetActive(false);

            // ==========================================================
            // TAB 2: GRAFIS (2x5 GRID MATCHING 03b_Settings_Grafis_Lanjutan)
            // ==========================================================
            GameObject advancedBox = CreateUIObj("GrafisContainer", contentArea.transform);
            SetFullStretch(advancedBox.GetComponent<RectTransform>());

            var advancedRowBgs = new List<Image>();
            float leftX = -298f;
            float rightX = 298f;
            float[] rowYs = { 238f, 144f, 50f, -44f, -138f };

            // Left Column (1..5)
            advancedRowBgs.Add(CreateCompactChoiceRow("Row0_Resolution", advancedBox.transform, font, "1. Resolusi Layar",
                leftX, rowYs[0], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtRes, out Button bPrevRes, out Button bNextRes));
            advancedRowBgs.Add(CreateCompactChoiceRow("Row1_DisplayMode", advancedBox.transform, font, "2. Mode Tampilan",
                leftX, rowYs[1], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtDisp, out Button bPrevDisp, out Button bNextDisp));
            advancedRowBgs.Add(CreateCompactChoiceRow("Row2_Vsync", advancedBox.transform, font, "3. V-Sync",
                leftX, rowYs[2], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtVsync, out Button bPrevVsync, out Button bNextVsync));
            advancedRowBgs.Add(CreateCompactChoiceRow("Row3_AntiAliasing", advancedBox.transform, font, "4. Anti-Aliasing",
                leftX, rowYs[3], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtAA, out Button bPrevAA, out Button bNextAA));
            advancedRowBgs.Add(CreateCompactChoiceRow("Row4_MSAA", advancedBox.transform, font, "5. Kualitas MSAA",
                leftX, rowYs[4], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtMsaa, out Button bPrevMsaa, out Button bNextMsaa));

            // Right Column (6..10)
            advancedRowBgs.Add(CreateCompactChoiceRow("Row5_RenderScale", advancedBox.transform, font, "6. Skala Render (URP)",
                rightX, rowYs[0], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtScale, out Button bPrevScale, out Button bNextScale));
            advancedRowBgs.Add(CreateCompactChoiceRow("Row6_ShadowQuality", advancedBox.transform, font, "7. Kualitas Bayangan",
                rightX, rowYs[1], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtShadow, out Button bPrevShadow, out Button bNextShadow));
            advancedRowBgs.Add(CreateCompactChoiceRow("Row7_Bloom", advancedBox.transform, font, "8. Efek Bloom",
                rightX, rowYs[2], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtBloom, out Button bPrevBloom, out Button bNextBloom));
            advancedRowBgs.Add(CreateCompactChoiceRow("Row8_SSAO", advancedBox.transform, font, "9. Ambient Occlusion",
                rightX, rowYs[3], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtSSAO, out Button bPrevSSAO, out Button bNextSSAO));
            advancedRowBgs.Add(CreateCompactChoiceRow("Row9_FpsLimit", advancedBox.transform, font, "10. Batas FPS",
                rightX, rowYs[4], 574f, 84f, rowNavySprite, pillCobaltSprite, out TMP_Text txtFps, out Button bPrevFps, out Button bNextFps));

            // Bottom Row of Grafis: Preset Kualitas + Reset Default + Kembali
            advancedRowBgs.Add(CreateCompactChoiceRow("Row10_QualityPreset", advancedBox.transform, font, "Preset Kualitas",
                -298f, -242f, 574f, 76f, rowNavySprite, pillCobaltSprite, out TMP_Text txtQuality, out Button bPrevQuality, out Button bNextQuality));

            Button btnResetDefaults = CreateCraftActionButton("Row11_ResetDefaults", advancedBox.transform, font,
                "RESET DEFAULT", btnRedSprite, 152f, -242f, 276f, 76f, out Image resetDefBg);
            advancedRowBgs.Add(resetDefBg);

            Button btnAdvancedBack = CreateCraftActionButton("Row12_BackGrafis", advancedBox.transform, font,
                "KEMBALI", btnCobaltSprite, 444f, -242f, 276f, 76f, out Image backAdvBg);
            advancedRowBgs.Add(backAdvBg);

            advancedBox.SetActive(false);

            // 5. Footer Navigation Hint Bar (bottom of screen)
            TMP_Text hintTmp = CreateText("HintText", root.transform, font, 17f, FontStyles.Bold,
                PaperCream, TextAlignmentOptions.Center);
            SetCenterRect(hintTmp.GetComponent<RectTransform>(), 0f, -504f, 1500f, 36f);
            hintTmp.text = "<color=#FFE066>[Q / E]</color> Ganti Tab   |   <color=#FFE066>[WASD / Panah]</color> Navigasi   |   <color=#FFE066>[A/D / ◄►]</color> Ubah Nilai   |   <color=#FFE066>[Enter]</color> Pilih   |   <color=#FFE066>[Esc]</color> Kembali";

            // 6. Wire Serialized Fields
            SetField(settingsPanelComp, "footerHintText", hintTmp);
            SetField(settingsPanelComp, "pageTitleText", pageTitleTmp);
            SetField(settingsPanelComp, "tabKontrolButton", btnTabKontrol);
            SetField(settingsPanelComp, "tabGeneralButton", btnTabSuara);
            SetField(settingsPanelComp, "tabAdvancedButton", btnTabGrafis);
            SetField(settingsPanelComp, "tabKontrolBg", tabKontrolBg);
            SetField(settingsPanelComp, "tabGeneralBg", tabSuaraBg);
            SetField(settingsPanelComp, "tabAdvancedBg", tabGrafisBg);
            SetField(settingsPanelComp, "tabKontrolText", tabKontrolTxt);
            SetField(settingsPanelComp, "tabGeneralText", tabSuaraTxt);
            SetField(settingsPanelComp, "tabAdvancedText", tabGrafisTxt);
            SetField(settingsPanelComp, "tabActiveSprite", tabActiveSprite);
            SetField(settingsPanelComp, "tabInactiveSprite", tabInactiveSprite);

            SetField(settingsPanelComp, "kontrolContainer", kontrolBox);
            SetField(settingsPanelComp, "generalContainer", generalBox);
            SetField(settingsPanelComp, "advancedContainer", advancedBox);

            // Tab 0 Kontrol
            SetField(settingsPanelComp, "kontrolMainView", kontrolMainView);
            SetField(settingsPanelComp, "gamepadGuideView", gamepadGuideView);
            SetField(settingsPanelComp, "keyboardGuideView", keyboardGuideView);
            SetField(settingsPanelComp, "kontrolRowBackgrounds", kontrolRowBgs);

            SetField(settingsPanelComp, "camSensSlider", sCam);
            SetField(settingsPanelComp, "camSensValueText", txtCam);
            SetField(settingsPanelComp, "camSensPrevButton", bPrevCam);
            SetField(settingsPanelComp, "camSensNextButton", bNextCam);

            SetField(settingsPanelComp, "mouseSensSlider", sMouse);
            SetField(settingsPanelComp, "mouseSensValueText", txtMouse);
            SetField(settingsPanelComp, "mouseSensPrevButton", bPrevMouse);
            SetField(settingsPanelComp, "mouseSensNextButton", bNextMouse);

            SetField(settingsPanelComp, "invertYValueText", txtInvY);
            SetField(settingsPanelComp, "invertYPrevButton", bPrevInvY);
            SetField(settingsPanelComp, "invertYNextButton", bNextInvY);

            SetField(settingsPanelComp, "vibrationValueText", txtVib);
            SetField(settingsPanelComp, "vibrationPrevButton", bPrevVib);
            SetField(settingsPanelComp, "vibrationNextButton", bNextVib);

            SetField(settingsPanelComp, "openGamepadGuideButton", btnOpenGamepad);
            SetField(settingsPanelComp, "openKeyboardGuideButton", btnOpenKeyboard);
            SetField(settingsPanelComp, "resetKontrolButton", btnResetKontrol);
            SetField(settingsPanelComp, "kontrolBackButton", btnKontrolBack);
            SetField(settingsPanelComp, "gamepadGuideBackButton", btnGamepadGuideBack);
            SetField(settingsPanelComp, "keyboardGuideBackButton", btnKeyboardGuideBack);

            // Tab 1 Suara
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
            SetField(settingsPanelComp, "generalBackButton", btnGeneralBack);

            // Tab 2 Grafis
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
            SetField(settingsPanelComp, "qualityValueText", txtQuality);
            SetField(settingsPanelComp, "qualityPrevButton", bPrevQuality);
            SetField(settingsPanelComp, "qualityNextButton", bNextQuality);
            SetField(settingsPanelComp, "resetDefaultsButton", btnResetDefaults);
            SetField(settingsPanelComp, "advancedBackButton", btnAdvancedBack);

            // 7. Save Prefab
            string folder = Path.GetDirectoryName(PrefabPath);
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"<color=green>[SettingsPanelPrefabBuilder]</color> Built 3-Tab Tearaway SettingsPanel prefab at '{PrefabPath}'!");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return prefab;
        }

        private static Button CreateBookmarkTab(string name, Transform parent, TMP_FontAsset font, string label,
            float xPos, bool active, Sprite activeSp, Sprite inactiveSp, out Image bgImg, out TMP_Text txt)
        {
            GameObject obj = CreateUIObj(name, parent);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(xPos, 0f);
            rt.sizeDelta = new Vector2(174f, active ? 96f : 80f);

            bgImg = obj.AddComponent<Image>();
            bgImg.sprite = active ? activeSp : inactiveSp;
            bgImg.color = Color.white;
            Button btn = obj.AddComponent<Button>();

            txt = CreateText("Label", obj.transform, font, 21f, FontStyles.Bold, InkSepia, TextAlignmentOptions.Center);
            RectTransform trt = txt.GetComponent<RectTransform>();
            SetFullStretch(trt);
            trt.offsetMin = new Vector2(6f, 12f);
            trt.offsetMax = new Vector2(-6f, -6f);
            txt.text = label;
            return btn;
        }

        private static Image CreateCompactSliderRow(string name, Transform parent, TMP_FontAsset font, string title,
            float x, float y, float w, float h, Sprite rowSprite, Sprite pillSprite,
            out Slider slider, out TMP_Text valText, out Button prevBtn, out Button nextBtn)
        {
            GameObject rowObj = CreateUIObj(name, parent);
            SetCenterRect(rowObj.GetComponent<RectTransform>(), x, y, w, h);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.sprite = rowSprite;
            rowBg.color = Color.white;

            TMP_Text label = CreateText("Label", rowObj.transform, font, 17.5f, FontStyles.Bold, PaperCream, TextAlignmentOptions.Left);
            RectTransform lRt = label.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.46f, 1f);
            lRt.offsetMin = new Vector2(22f, 0f);
            lRt.offsetMax = Vector2.zero;
            label.text = title;

            prevBtn = CreateArrowButton("Btn_Prev", rowObj.transform, font, "<", pillSprite);
            RectTransform pbRt = prevBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.47f, 0.5f);
            pbRt.anchorMax = new Vector2(0.47f, 0.5f);
            pbRt.pivot = new Vector2(0f, 0.5f);
            pbRt.sizeDelta = new Vector2(30f, 38f);

            slider = CreateTearawaySlider("Slider", rowObj.transform);
            RectTransform sRt = slider.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.54f, 0.5f);
            sRt.anchorMax = new Vector2(0.79f, 0.5f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(0f, 18f);

            nextBtn = CreateArrowButton("Btn_Next", rowObj.transform, font, ">", pillSprite);
            RectTransform nbRt = nextBtn.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.81f, 0.5f);
            nbRt.anchorMax = new Vector2(0.81f, 0.5f);
            nbRt.pivot = new Vector2(0f, 0.5f);
            nbRt.sizeDelta = new Vector2(30f, 38f);

            valText = CreateText("ValueText", rowObj.transform, font, 17.5f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Right);
            RectTransform vRt = valText.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.87f, 0f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = new Vector2(-18f, 0f);
            valText.text = "1.0x";

            return rowBg;
        }

        private static Image CreateWideAudioSliderRow(string name, Transform parent, TMP_FontAsset font, string title,
            float x, float y, float w, float h, Sprite rowSprite,
            out Slider slider, out TMP_Text valText, out Button prevBtn, out Button nextBtn)
        {
            GameObject rowObj = CreateUIObj(name, parent);
            SetCenterRect(rowObj.GetComponent<RectTransform>(), x, y, w, h);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.sprite = rowSprite;
            rowBg.color = Color.white;

            TMP_Text label = CreateText("Label", rowObj.transform, font, 22f, FontStyles.Bold, PaperCream, TextAlignmentOptions.Left);
            RectTransform lRt = label.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.38f, 1f);
            lRt.offsetMin = new Vector2(32f, 0f);
            lRt.offsetMax = Vector2.zero;
            label.text = title;

            prevBtn = CreateArrowButton("Btn_Prev", rowObj.transform, font, "<", null);
            RectTransform pbRt = prevBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.41f, 0.5f);
            pbRt.anchorMax = new Vector2(0.41f, 0.5f);
            pbRt.pivot = new Vector2(0f, 0.5f);
            pbRt.sizeDelta = new Vector2(38f, 44f);

            slider = CreateTearawaySlider("Slider", rowObj.transform);
            RectTransform sRt = slider.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.47f, 0.5f);
            sRt.anchorMax = new Vector2(0.82f, 0.5f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(0f, 22f);

            nextBtn = CreateArrowButton("Btn_Next", rowObj.transform, font, ">", null);
            RectTransform nbRt = nextBtn.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.84f, 0.5f);
            nbRt.anchorMax = new Vector2(0.84f, 0.5f);
            nbRt.pivot = new Vector2(0f, 0.5f);
            nbRt.sizeDelta = new Vector2(38f, 44f);

            valText = CreateText("ValueText", rowObj.transform, font, 23f, FontStyles.Bold, GoldAccent, TextAlignmentOptions.Right);
            RectTransform vRt = valText.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.89f, 0f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = new Vector2(-28f, 0f);
            valText.text = "80%";

            return rowBg;
        }

        private static Image CreateCompactChoiceRow(string name, Transform parent, TMP_FontAsset font, string title,
            float x, float y, float w, float h, Sprite rowSprite, Sprite pillSprite,
            out TMP_Text valText, out Button prevBtn, out Button nextBtn)
        {
            GameObject rowObj = CreateUIObj(name, parent);
            SetCenterRect(rowObj.GetComponent<RectTransform>(), x, y, w, h);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.sprite = rowSprite;
            rowBg.color = Color.white;

            TMP_Text label = CreateText("Label", rowObj.transform, font, 17f, FontStyles.Bold, PaperCream, TextAlignmentOptions.Left);
            RectTransform lRt = label.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.49f, 1f);
            lRt.offsetMin = new Vector2(22f, 0f);
            lRt.offsetMax = Vector2.zero;
            label.text = title;

            // Cobalt Value Pill Background on right half
            GameObject pillObj = CreateUIObj("ValuePill", rowObj.transform);
            RectTransform pillRt = pillObj.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.51f, 0.17f);
            pillRt.anchorMax = new Vector2(0.96f, 0.83f);
            pillRt.offsetMin = Vector2.zero;
            pillRt.offsetMax = Vector2.zero;
            Image pillImg = pillObj.AddComponent<Image>();
            pillImg.sprite = pillSprite;
            pillImg.color = Color.white;

            prevBtn = CreateArrowButton("Btn_Prev", pillObj.transform, font, "<", null);
            RectTransform pbRt = prevBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0f, 0f);
            pbRt.anchorMax = new Vector2(0.18f, 1f);
            pbRt.offsetMin = Vector2.zero;
            pbRt.offsetMax = Vector2.zero;

            valText = CreateText("ChoiceText", pillObj.transform, font, 16f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            RectTransform vRt = valText.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.18f, 0f);
            vRt.anchorMax = new Vector2(0.82f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;
            valText.text = "AKTIF";

            nextBtn = CreateArrowButton("Btn_Next", pillObj.transform, font, ">", null);
            RectTransform nbRt = nextBtn.GetComponent<RectTransform>();
            nbRt.anchorMin = new Vector2(0.82f, 0f);
            nbRt.anchorMax = new Vector2(1f, 1f);
            nbRt.offsetMin = Vector2.zero;
            nbRt.offsetMax = Vector2.zero;

            return rowBg;
        }

        private static Button CreateGuideCardButton(string name, Transform parent, TMP_FontAsset font,
            Sprite cardSprite, string fallbackLabel, float x, float y, float w, float h, out Image bgImg)
        {
            GameObject obj = CreateUIObj(name, parent);
            SetCenterRect(obj.GetComponent<RectTransform>(), x, y, w, h);
            bgImg = obj.AddComponent<Image>();
            bgImg.sprite = cardSprite;
            bgImg.color = Color.white;
            bgImg.preserveAspect = true;
            Button btn = obj.AddComponent<Button>();

            if (cardSprite == null)
            {
                TMP_Text lbl = CreateText("Label", obj.transform, font, 22f, FontStyles.Bold, PaperCream, TextAlignmentOptions.Center);
                SetFullStretch(lbl.GetComponent<RectTransform>());
                lbl.text = fallbackLabel;
            }
            return btn;
        }

        private static Button CreateCraftActionButton(string name, Transform parent, TMP_FontAsset font,
            string label, Sprite btnSprite, float x, float y, float w, float h, out Image bgImg)
        {
            GameObject obj = CreateUIObj(name, parent);
            SetCenterRect(obj.GetComponent<RectTransform>(), x, y, w, h);
            bgImg = obj.AddComponent<Image>();
            bgImg.sprite = btnSprite;
            bgImg.color = Color.white;
            Button btn = obj.AddComponent<Button>();

            TMP_Text txt = CreateText("Label", obj.transform, font, 20f, FontStyles.Bold, PaperCream, TextAlignmentOptions.Center);
            SetFullStretch(txt.GetComponent<RectTransform>());
            txt.text = label;
            return btn;
        }

        private static Slider CreateTearawaySlider(string name, Transform parent)
        {
            GameObject sliderObj = CreateUIObj(name, parent);
            Slider slider = sliderObj.AddComponent<Slider>();

            GameObject bgObj = CreateUIObj("Background", sliderObj.transform);
            SetFullStretch(bgObj.GetComponent<RectTransform>());
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.11f, 0.21f, 0.36f, 1f);

            GameObject fillArea = CreateUIObj("Fill Area", sliderObj.transform);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.15f);
            faRt.anchorMax = new Vector2(1f, 0.85f);
            faRt.offsetMin = new Vector2(3f, 0f);
            faRt.offsetMax = new Vector2(-3f, 0f);

            GameObject fill = CreateUIObj("Fill", fillArea.transform);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            SetFullStretch(fRt);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.95f, 0.68f, 0.20f, 1f);

            GameObject handleArea = CreateUIObj("Handle Slide Area", sliderObj.transform);
            SetFullStretch(handleArea.GetComponent<RectTransform>());

            GameObject handle = CreateUIObj("Handle", handleArea.transform);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(22f, 26f);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = new Color(0.99f, 0.96f, 0.88f, 1f);

            slider.targetGraphic = handleImg;
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.direction = Slider.Direction.LeftToRight;

            return slider;
        }

        private static Button CreateArrowButton(string name, Transform parent, TMP_FontAsset font, string label, Sprite bgSprite)
        {
            GameObject btnObj = CreateUIObj(name, parent);
            Image img = btnObj.AddComponent<Image>();
            if (bgSprite != null)
            {
                img.sprite = bgSprite;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.16f, 0.44f, 0.78f, 0.45f);
            }

            Button btn = btnObj.AddComponent<Button>();
            TMP_Text txt = CreateText("Label", btnObj.transform, font, 17f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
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

        private static void SetCenterRect(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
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
