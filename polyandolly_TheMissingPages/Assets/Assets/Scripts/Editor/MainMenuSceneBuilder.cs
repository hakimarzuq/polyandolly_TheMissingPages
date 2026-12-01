using System;
using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Automated Scene Builder that:
    /// 1. Configures Tearaway UI sprites & 3D diorama URP papercraft materials.
    /// 2. Builds SC_MainMenu_Backdrop3D.unity (Blender diorama + animated clouds/flags/sun + idle 3D Poly & Olly).
    /// 3. Builds SC_MainMenu.unity (Press Any Key overlay + Redesigned PaperCraft Main Menu + Confirm/Join/Settings).
    /// 4. Updates EditorBuildSettings with SC_MainMenu (Index 0) & SC_MainMenu_Backdrop3D (Index 1).
    /// Non-destructive: preserves original active scene.
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/SC_MainMenu.unity";
        private const string BackdropScenePath = "Assets/Scenes/SC_MainMenu_Backdrop3D.unity";

        private const string DioramaFbxPath = "Assets/Assets/Models/MainMenu/MainMenu_Diorama.fbx";
        private const string DioramaTexDir = "Assets/Assets/Models/MainMenu/Textures";
        private const string DioramaMatDir = "Assets/Assets/Models/MainMenu/Materials";

        private const string UiSpriteDir = "Assets/Assets/UI/TearawayMainMenu";
        private const string PolyPrefabPath = "Assets/Assets/Prefabs/Characters/Poly_Player.prefab";
        private const string OllyPrefabPath = "Assets/Assets/Prefabs/Characters/Olly_Player.prefab";

        private const string JoinManagerPrefabPath = "Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab";
        private const string SettingsPanelPrefabPath = "Assets/Assets/Prefabs/UI/SettingsPanel.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string BoldFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";

        [MenuItem("Tools/Poly & Olly/Rebuild SC_MainMenu UI Only (Keep Backdrop3D)")]
        public static void BuildUiMainMenuSceneOnly()
        {
            Debug.Log("<color=cyan>[MainMenuSceneBuilder]</color> Rebuilding SC_MainMenu.unity UI only (preserving SC_MainMenu_Backdrop3D)...");
            ConfigureMainMenuSprites();

            if (!File.Exists(JoinManagerPrefabPath))
            {
                JoinManagerPrefabBuilder.BuildPrefab();
            }
            if (!File.Exists(SettingsPanelPrefabPath))
            {
                SettingsPanelPrefabBuilder.BuildPrefab();
            }

            Scene originalScene = SceneManager.GetActiveScene();
            BuildUiMainMenuScene();

            if (originalScene.IsValid() && originalScene.path != MainMenuScenePath && !string.IsNullOrEmpty(originalScene.path))
            {
                EditorSceneManager.OpenScene(originalScene.path, OpenSceneMode.Single);
            }
            UpdateBuildSettings(MainMenuScenePath, BackdropScenePath);
        }

        [MenuItem("Tools/Poly & Olly/Build Main Menu Scene (SC_MainMenu)")]
        public static void BuildMainMenuScene()
        {
            Debug.Log("<color=cyan>[MainMenuSceneBuilder]</color> Starting Press Any Key + Main Menu + 3D Diorama Backdrop generation...");

            ConfigureMainMenuSprites();
            Dictionary<string, Material> dioramaMaterials = EnsureDioramaMaterials();
            RemapFbxMaterials(dioramaMaterials);

            if (!File.Exists(JoinManagerPrefabPath))
            {
                JoinManagerPrefabBuilder.BuildPrefab();
            }
            if (!File.Exists(SettingsPanelPrefabPath))
            {
                SettingsPanelPrefabBuilder.BuildPrefab();
            }

            Scene originalScene = SceneManager.GetActiveScene();

            // 1. Build 3D Backdrop Scene (SC_MainMenu_Backdrop3D.unity)
            BuildBackdrop3DScene();

            // 2. Build UI Main Menu + Press Any Key Scene (SC_MainMenu.unity)
            BuildUiMainMenuScene();

            // 3. Restore original active scene if valid
            if (originalScene.IsValid() && originalScene.path != MainMenuScenePath && originalScene.path != BackdropScenePath)
            {
                EditorSceneManager.OpenScene(originalScene.path, OpenSceneMode.Single);
            }

            // 4. Register both scenes + chapter scenes in Build Settings
            UpdateBuildSettings(MainMenuScenePath, BackdropScenePath);
        }

        // =====================================================================
        // STEP 1: ASSET IMPORTER & URP PAPERCRAFT MATERIAL SETUP
        // =====================================================================

        private static void ConfigureMainMenuSprites()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!Directory.Exists(UiSpriteDir)) return;

            string[] pngs = Directory.GetFiles(UiSpriteDir, "*.png", SearchOption.TopDirectoryOnly);
            bool anyChanged = false;
            foreach (string rawPath in pngs)
            {
                string assetPath = rawPath.Replace("\\", "/");
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool needsReimport = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    needsReimport = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    needsReimport = true;
                }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f))
                {
                    importer.spritePixelsPerUnit = 100f;
                    needsReimport = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    needsReimport = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    needsReimport = true;
                }
                if (importer.maxTextureSize < 2048)
                {
                    importer.maxTextureSize = 2048;
                    needsReimport = true;
                }
                if (importer.textureCompression != TextureImporterCompression.CompressedHQ)
                {
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    needsReimport = true;
                }

                if (needsReimport)
                {
                    importer.SaveAndReimport();
                    anyChanged = true;
                }
            }

            if (anyChanged)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }

        private static Dictionary<string, Material> EnsureDioramaMaterials()
        {
            Directory.CreateDirectory(DioramaMatDir);

            // Configure repeat wrap mode for seamless Voronoi paper textures
            if (Directory.Exists(DioramaTexDir))
            {
                foreach (string rawTex in Directory.GetFiles(DioramaTexDir, "*.png"))
                {
                    string texAssetPath = rawTex.Replace("\\", "/");
                    TextureImporter tImp = AssetImporter.GetAtPath(texAssetPath) as TextureImporter;
                    if (tImp != null && (tImp.wrapMode != TextureWrapMode.Repeat || tImp.sRGBTexture == false))
                    {
                        tImp.wrapMode = TextureWrapMode.Repeat;
                        tImp.sRGBTexture = true;
                        tImp.SaveAndReimport();
                    }
                }
            }

            Texture2D texSky = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DioramaTexDir}/Tex_MM_CrumpledSky.png");
            Texture2D texGreen = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DioramaTexDir}/Tex_MM_CrumpledGreen.png");
            Texture2D texKraft = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DioramaTexDir}/Tex_MM_KraftCardboard.png");
            Texture2D texRoof = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DioramaTexDir}/Tex_MM_HardcoverRoof.png");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var mats = new Dictionary<string, Material>();

            Material MakeMat(string matName, string hexColor, Texture2D mainTex = null, float emission = 0f, float smoothness = 0.08f)
            {
                string matPath = $"{DioramaMatDir}/{matName}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit) { name = matName };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else if (mat.shader != urpLit)
                {
                    mat.shader = urpLit;
                }

                ColorUtility.TryParseHtmlString(hexColor, out Color col);
                mat.SetColor("_BaseColor", col);
                mat.color = col;
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", 0f);
                if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);

                if (mainTex != null)
                {
                    mat.SetTexture("_BaseMap", mainTex);
                    mat.mainTexture = mainTex;
                }
                else
                {
                    mat.SetTexture("_BaseMap", null);
                    mat.mainTexture = null;
                }

                if (emission > 0.001f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", col * emission);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }

                EditorUtility.SetDirty(mat);
                mats[matName] = mat;
                return mat;
            }

            MakeMat("Mat_MM_CrumpledSky",    "#FFFFFF", texSky,   emission: 0.22f, smoothness: 0.04f);
            MakeMat("Mat_MM_CrumpledGreen",  "#FFFFFF", texGreen, emission: 0.05f, smoothness: 0.06f);
            MakeMat("Mat_MM_HillDarkGreen",  "#3C7D42", texGreen, emission: 0.10f, smoothness: 0.04f);
            MakeMat("Mat_MM_HillMidGreen",   "#68B458", texGreen, emission: 0.08f, smoothness: 0.05f);
            MakeMat("Mat_MM_HillRightGreen", "#489652", texGreen, emission: 0.10f, smoothness: 0.04f);
            MakeMat("Mat_MM_PineGreen",      "#3A8236", null,     emission: 0.04f, smoothness: 0.08f);
            MakeMat("Mat_MM_PineGreenLit",   "#529E44", null,     emission: 0.05f, smoothness: 0.08f);
            MakeMat("Mat_MM_BushGreen",      "#235D33", null,     emission: 0.04f, smoothness: 0.06f);
            MakeMat("Mat_MM_KraftCardboard", "#FFFFFF", texKraft, emission: 0.04f, smoothness: 0.08f);
            MakeMat("Mat_MM_KraftLit",       "#F2E2CE", texKraft, emission: 0.05f, smoothness: 0.08f);
            MakeMat("Mat_MM_KraftDark",      "#BA9E86", texKraft, emission: 0.03f, smoothness: 0.06f);
            MakeMat("Mat_MM_HardcoverRoof",  "#FFFFFF", texRoof,  emission: 0.02f, smoothness: 0.10f);
            MakeMat("Mat_MM_DarkWood",       "#4B2D1A", null,     emission: 0.00f, smoothness: 0.08f);
            MakeMat("Mat_MM_ArchInk",        "#23140D", null,     emission: 0.00f, smoothness: 0.04f);
            MakeMat("Mat_MM_PaperWhite",     "#F4F0E8", null,     emission: 0.12f, smoothness: 0.05f);
            MakeMat("Mat_MM_CloudWhite",     "#FBF9F5", null,     emission: 0.42f, smoothness: 0.02f);
            MakeMat("Mat_MM_SunOuter",       "#F29E1C", null,     emission: 0.35f, smoothness: 0.05f);
            MakeMat("Mat_MM_SunMid",         "#F9C22B", null,     emission: 0.42f, smoothness: 0.05f);
            MakeMat("Mat_MM_SunInner",       "#FDE04E", null,     emission: 0.50f, smoothness: 0.05f);
            MakeMat("Mat_MM_FlagRed",        "#BE2B35", null,     emission: 0.06f, smoothness: 0.08f);
            MakeMat("Mat_MM_FlagGold",       "#EAB936", null,     emission: 0.08f, smoothness: 0.08f);
            MakeMat("Mat_MM_FlagGreen",      "#5E9E3D", null,     emission: 0.06f, smoothness: 0.08f);
            MakeMat("Mat_MM_FlagOlive",      "#A8A642", null,     emission: 0.06f, smoothness: 0.08f);

            AssetDatabase.SaveAssets();
            return mats;
        }

        private static void RemapFbxMaterials(Dictionary<string, Material> mats)
        {
            ModelImporter imp = AssetImporter.GetAtPath(DioramaFbxPath) as ModelImporter;
            if (imp == null)
            {
                Debug.LogWarning($"[MainMenuSceneBuilder] Diorama FBX not found at {DioramaFbxPath}");
                return;
            }

            bool dirty = false;
            if (imp.bakeAxisConversion)
            {
                imp.bakeAxisConversion = false;
                dirty = true;
            }
            foreach (var kv in mats)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                imp.AddRemap(id, kv.Value);
                dirty = true;
            }
            if (dirty)
            {
                imp.SaveAndReimport();
            }
        }

        // =====================================================================
        // STEP 2: BUILD SC_MainMenu_Backdrop3D.unity (3D Diorama + Idle Chars)
        // =====================================================================

        private static void BuildBackdrop3DScene()
        {
            Scene backdropScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(backdropScene);

            // Warm storybook sky ambient lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.85f, 0.96f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.75f, 0.80f, 0.72f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.42f, 0.28f, 1f);
            RenderSettings.fog = false;

            // Main 3D Backdrop Camera (matching Blender MainMenu_PreviewCam 32mm lens on 16:9!)
            GameObject camObj = new GameObject("MainMenuBackdropCamera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.49f, 0.73f, 0.89f, 1f);
            cam.fieldOfView = 35.14f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 150f;
            cam.depth = 0f;
            camObj.transform.position = new Vector3(0.0f, 4.45f, 16.8f);
            camObj.transform.LookAt(new Vector3(-0.55f, 3.15f, -3.0f), Vector3.up);
            // Enable URP AdditionalCameraData cleanly if present
            if (camObj.GetComponent<UniversalAdditionalCameraData>() == null)
            {
                camObj.AddComponent<UniversalAdditionalCameraData>();
            }

            // Key Directional Light (warm storybook sunlight)
            GameObject sunLightObj = new GameObject("Directional Light (Storybook Sun)");
            Light sunLight = sunLightObj.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1.0f, 0.96f, 0.88f, 1f);
            sunLight.intensity = 1.65f;
            sunLight.shadows = LightShadows.Soft;
            sunLightObj.transform.rotation = Quaternion.Euler(46f, 148f, 0f);
            if (sunLightObj.GetComponent<UniversalAdditionalLightData>() == null)
            {
                sunLightObj.AddComponent<UniversalAdditionalLightData>();
            }

            // Soft Fill Directional Light
            GameObject fillObj = new GameObject("Fill Light (Soft Sky)");
            Light fillLight = fillObj.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.82f, 0.91f, 1.0f, 1f);
            fillLight.intensity = 0.52f;
            fillLight.shadows = LightShadows.None;
            fillObj.transform.rotation = Quaternion.Euler(28f, -155f, 0f);
            if (fillObj.GetComponent<UniversalAdditionalLightData>() == null)
            {
                fillObj.AddComponent<UniversalAdditionalLightData>();
            }

            // Instantiate 3D Diorama FBX
            GameObject fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DioramaFbxPath);
            GameObject dioramaInstance = null;
            if (fbxPrefab != null)
            {
                dioramaInstance = PrefabUtility.InstantiatePrefab(fbxPrefab) as GameObject;
                dioramaInstance.name = "MainMenu_Diorama";
                dioramaInstance.transform.position = Vector3.zero;
                // Convert Blender Z-up/Y-depth diorama hierarchy into Unity Y-up/-Z-depth orientation
                dioramaInstance.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

                // Prevent sky/clouds/sun from casting giant dark shadows across the diorama
                foreach (MeshRenderer mr in dioramaInstance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string n = mr.gameObject.name;
                    if (n.StartsWith("Sky_") || n.StartsWith("Sun_") || n.StartsWith("Cloud"))
                    {
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    else
                    {
                        mr.shadowCastingMode = ShadowCastingMode.On;
                        mr.receiveShadows = true;
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[MainMenuSceneBuilder] Could not load diorama FBX at {DioramaFbxPath}");
            }

            // Spawn Display-Only Idle 3D Poly & Olly on the S-Curve Road Markers!
            Transform polyMarker = FindChildByName(dioramaInstance != null ? dioramaInstance.transform : null, "Poly_SpawnMarker");
            Transform ollyMarker = FindChildByName(dioramaInstance != null ? dioramaInstance.transform : null, "Olly_SpawnMarker");

            // Step slightly further up the S-curve road from spawn markers so feet clear the Press Any Key bottom banner cleanly
            Vector3 polyPos = polyMarker != null ? new Vector3(polyMarker.position.x - 0.18f, 0.14f, polyMarker.position.z - 2.15f) : new Vector3(-1.70f, 0.14f, 2.65f);
            Vector3 ollyPos = ollyMarker != null ? new Vector3(ollyMarker.position.x + 0.12f, 0.14f, ollyMarker.position.z - 2.10f) : new Vector3(-3.08f, 0.14f, 2.50f);

            GameObject charsGroup = new GameObject("DisplayCharacters_Idle");
            // Yaw near 0 deg faces +Z toward MainMenuBackdropCamera (at Z = +16.8), angled slightly toward each other
            Animator polyAnim = SpawnDisplayCharacter(PolyPrefabPath, "Poly_DisplayIdle", polyPos, -10f, 1.32f, charsGroup.transform);
            Animator ollyAnim = SpawnDisplayCharacter(OllyPrefabPath, "Olly_DisplayIdle", ollyPos, 14f, 1.32f, charsGroup.transform);

            // Wire Backdrop Controller
            GameObject ctrlObj = new GameObject("BackdropController");
            MainMenuBackdropController backdropCtrl = ctrlObj.AddComponent<MainMenuBackdropController>();

            Transform sunGroup = FindChildByName(dioramaInstance != null ? dioramaInstance.transform : null, "Sun_ConcentricGroup");
            Transform cloudsGroup = FindChildByName(dioramaInstance != null ? dioramaInstance.transform : null, "Clouds_FloatingGroup");
            Transform flagsGroup = FindChildByName(dioramaInstance != null ? dioramaInstance.transform : null, "Castle_FlagsGroup");

            var cloudList = new List<Transform>();
            if (cloudsGroup != null)
            {
                foreach (Transform c in cloudsGroup) cloudList.Add(c);
            }

            var flagList = new List<Transform>();
            if (flagsGroup != null)
            {
                foreach (Transform f in flagsGroup) flagList.Add(f);
            }

            SetField(backdropCtrl, "sunTransform", sunGroup);
            SetField(backdropCtrl, "cloudTransforms", cloudList);
            SetField(backdropCtrl, "flagTransforms", flagList);
            SetField(backdropCtrl, "polyAnimator", polyAnim);
            SetField(backdropCtrl, "ollyAnimator", ollyAnim);
            SetField(backdropCtrl, "backdropCamera", cam);

            EditorSceneManager.SaveScene(backdropScene, BackdropScenePath);
            Debug.Log($"<color=green>[MainMenuSceneBuilder]</color> 3D Backdrop scene saved to '{BackdropScenePath}'!");
        }

        private static Animator SpawnDisplayCharacter(string prefabPath, string objName, Vector3 worldPos, float yawDeg, float uniformScale, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[MainMenuSceneBuilder] Character prefab missing: {prefabPath}");
                return null;
            }

            // Instantiate as a decoupled clean copy so gameplay scripts/colliders can be stripped without affecting prefab asset
            GameObject inst = UnityEngine.Object.Instantiate(prefab, worldPos, Quaternion.Euler(0f, yawDeg, 0f), parent);
            inst.name = objName;
            inst.transform.localScale = Vector3.one * uniformScale;

            // Strip gameplay, physics, and input scripts in strict reverse dependency order
            // (MonoBehaviours requiring Rigidbody must be destroyed before Rigidbody itself!)
            string[][] orderedStripPasses =
            {
                new[] { "PlayerSlam", "OllyTelekinesis", "PolyController", "OllyController", "PlayerInput", "AudioSource" },
                new[] { "CapsuleCollider", "CharacterController", "Rigidbody" }
            };

            foreach (string[] passTypes in orderedStripPasses)
            {
                foreach (Component comp in inst.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null || comp is Transform) continue;
                    string typeName = comp.GetType().Name;
                    for (int i = 0; i < passTypes.Length; i++)
                    {
                        if (typeName == passTypes[i])
                        {
                            UnityEngine.Object.DestroyImmediate(comp);
                            break;
                        }
                    }
                }
            }

            foreach (SkinnedMeshRenderer smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = ShadowCastingMode.On;
                smr.receiveShadows = true;
            }

            Animator anim = inst.GetComponentInChildren<Animator>(true);
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.updateMode = AnimatorUpdateMode.Normal;
            }
            return anim;
        }

        // =====================================================================
        // STEP 3: BUILD SC_MainMenu.unity (Press Any Key + Redesigned Main Menu)
        // =====================================================================

        private static void BuildUiMainMenuScene()
        {
            Scene uiScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(uiScene);

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BoldFontPath)
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath)
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

            TMP_FontAsset regularFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath)
                ?? font;

            // 1. Audio & EventSystem (no duplicate Camera — SC_MainMenu_Backdrop3D provides the active 3D MainCamera!)
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
            esObj.AddComponent<AudioListener>();

            // 2. Canvas
            GameObject canvasObj = new GameObject("MainMenuCanvas", typeof(RectTransform));
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.dynamicPixelsPerUnit = 2f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Load exported Tearaway MainMenu UI sprites
            Sprite spTitleHero = LoadSprite("title_hero_logo.png");
            Sprite spTitlePrompt = LoadSprite("title_prompt_banner.png");
            Sprite spScroll = LoadSprite("mm_scroll_panel.png");
            Sprite spRibbon = LoadSprite("mm_title_ribbon.png");
            Sprite spBtnNew = LoadSprite("mm_btn_newgame.png");
            Sprite spBtnCont = LoadSprite("mm_btn_continue.png");
            Sprite spBtnSet = LoadSprite("mm_btn_settings.png");
            Sprite spBtnExit = LoadSprite("mm_btn_exit.png");
            Sprite spScraps = LoadSprite("mm_corner_scraps.png");

            // =================================================================
            // PANEL A: Press Any Key Overlay (Initial screen over live 3D diorama)
            // =================================================================
            GameObject pressAnyKeyPanel = CreateUIElement("PressAnyKeyPanel", canvasObj.transform);
            SetFullStretch(pressAnyKeyPanel.GetComponent<RectTransform>());
            CanvasGroup pakCg = pressAnyKeyPanel.AddComponent<CanvasGroup>();

            // Left-aligned hero logo from 00_Title_Screen_PressAnyKey
            Image heroLogoImg = CreateSpriteImage("HeroLogoImage", pressAnyKeyPanel.transform, spTitleHero,
                anchoredPos: new Vector2(-495f, 63f), size: new Vector2(773f, 414f), raycast: false);

            // Bottom-center stitched kraft banner "Klik di mana saja atau tekan tombol apa saja"
            Image promptBannerImg = CreateSpriteImage("PromptBannerImage", pressAnyKeyPanel.transform, spTitlePrompt,
                anchoredPos: new Vector2(0f, -430f), size: new Vector2(876f, 114f), raycast: false);

            // =================================================================
            // PANEL B: Redesigned Tearaway Main Menu Scroll (Revealed on keypress/click)
            // =================================================================
            GameObject menuContainer = CreateUIElement("MainMenuPanel", canvasObj.transform);
            SetFullStretch(menuContainer.GetComponent<RectTransform>());
            CanvasGroup menuCg = menuContainer.AddComponent<CanvasGroup>();

            // Bottom-left colorful paper scraps
            if (spScraps != null)
            {
                GameObject scrapsObj = CreateUIElement("CornerScrapsImage", menuContainer.transform);
                RectTransform scRt = scrapsObj.GetComponent<RectTransform>();
                scRt.anchorMin = new Vector2(0f, 0f);
                scRt.anchorMax = new Vector2(0f, 0f);
                scRt.pivot = new Vector2(0f, 0f);
                scRt.sizeDelta = new Vector2(166f, 295f);
                scRt.anchoredPosition = new Vector2(-12f, -10f);
                Image scImg = scrapsObj.AddComponent<Image>();
                scImg.sprite = spScraps;
                scImg.preserveAspect = true;
                scImg.raycastTarget = false;
            }

            // Torn kraft vertical scroll panel on left (~30% screen)
            CreateSpriteImage("ScrollBackdropImage", menuContainer.transform, spScroll,
                anchoredPos: new Vector2(-634f, 80f), size: new Vector2(496f, 868f), raycast: false);

            // Crimson POLY & OLLY ribbon overlapping top of scroll
            CreateSpriteImage("TitleRibbonImage", menuContainer.transform, spRibbon,
                anchoredPos: new Vector2(-634f, 347f), size: new Vector2(664f, 146f), raycast: false);

            // Buttons Container (no layout group — staggered exact coordinates & tilts matching FigCraft mockup)
            GameObject btnBox = CreateUIElement("ButtonsContainer", menuContainer.transform);
            SetFullStretch(btnBox.GetComponent<RectTransform>());

            Button btnNewGame  = CreateTearawayStripButton("Btn_NewGame",  btnBox.transform, spBtnNew,  font, "MULAI BARU", new Vector2(-638f, 175f), new Vector2(384f, 139f), -2.4f);
            Button btnContinue = CreateTearawayStripButton("Btn_Continue", btnBox.transform, spBtnCont, font, "LANJUTKAN",  new Vector2(-638f, 58f),  new Vector2(383f, 136f), -2.0f);
            Button btnSetting  = CreateTearawayStripButton("Btn_Setting",  btnBox.transform, spBtnSet,  font, "PENGATURAN", new Vector2(-638f, -57f), new Vector2(384f, 138f), -2.2f);
            Button btnExit     = CreateTearawayStripButton("Btn_Exit",     btnBox.transform, spBtnExit, font, "KELUAR",     new Vector2(-639f, -175f), new Vector2(383f, 134f), -1.6f);

            var menuNav = menuContainer.AddComponent<MenuNavigator>();
            SetField(menuNav, "menuButtons", new List<Button> { btnNewGame, btnContinue, btnSetting, btnExit });
            SetField(menuNav, "useScaleHighlight", true);
            SetField(menuNav, "useColorHighlight", false);
            SetField(menuNav, "normalScale", 1.0f);
            SetField(menuNav, "highlightScale", 1.07f);

            // =================================================================
            // MODAL & SUB-PANELS (Tearaway ConfirmDialog, JoinManagerPanel, SettingsPanel)
            // =================================================================
            Sprite spConfirmCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/TearawayUI/ConfirmDialog/confirm_card_bg.png");
            Sprite spConfirmCancel = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/TearawayUI/ConfirmDialog/btn_cancel_bg.png");
            Sprite spConfirmOk = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/TearawayUI/ConfirmDialog/btn_confirm_bg.png");

            GameObject dialogRoot = CreateUIElement("ConfirmDialog", canvasObj.transform);
            SetFullStretch(dialogRoot.GetComponent<RectTransform>());
            Image dialogBackdrop = dialogRoot.AddComponent<Image>();
            dialogBackdrop.color = new Color(0.08f, 0.05f, 0.03f, 0.72f);

            GameObject dialogBox = CreateUIElement("DialogBox", dialogRoot.transform);
            RectTransform boxRt = dialogBox.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(924f, 443f);
            Image boxImg = dialogBox.AddComponent<Image>();
            boxImg.sprite = spConfirmCard;
            boxImg.color = spConfirmCard != null ? Color.white : new Color(0.16f, 0.13f, 0.11f, 0.98f);
            boxImg.preserveAspect = true;

            TMP_Text dTitle = CreateText("DialogTitle", dialogBox.transform, font, 28f, FontStyles.Bold,
                new Color(1f, 0.88f, 0.36f, 1f), TextAlignmentOptions.Center);
            RectTransform dtRt = dTitle.GetComponent<RectTransform>();
            dtRt.anchorMin = new Vector2(0.5f, 0.5f);
            dtRt.anchorMax = new Vector2(0.5f, 0.5f);
            dtRt.pivot = new Vector2(0.5f, 0.5f);
            dtRt.anchoredPosition = new Vector2(0f, 128f);
            dtRt.sizeDelta = new Vector2(680f, 42f);
            dTitle.text = "MULAI GAME BARU?";

            TMP_Text dMsg = CreateText("DialogMessage", dialogBox.transform, regularFont, 19.5f, FontStyles.Normal,
                new Color(0.98f, 0.96f, 0.90f, 1f), TextAlignmentOptions.Center);
            RectTransform dmRt = dMsg.GetComponent<RectTransform>();
            dmRt.anchorMin = new Vector2(0.5f, 0.5f);
            dmRt.anchorMax = new Vector2(0.5f, 0.5f);
            dmRt.pivot = new Vector2(0.5f, 0.5f);
            dmRt.anchoredPosition = new Vector2(0f, 74f);
            dmRt.sizeDelta = new Vector2(680f, 66f);
            dMsg.text = "Anda setuju untuk menghapus progress sebelumnya dan mengulang dari awal?";

            TMP_Text dRibbonLabel = CreateText("DialogRibbonWarning", dialogBox.transform, font, 17f, FontStyles.Bold,
                new Color(1f, 0.98f, 0.95f, 1f), TextAlignmentOptions.Center);
            RectTransform drRt = dRibbonLabel.GetComponent<RectTransform>();
            drRt.anchorMin = new Vector2(0.5f, 0.5f);
            drRt.anchorMax = new Vector2(0.5f, 0.5f);
            drRt.pivot = new Vector2(0.5f, 0.5f);
            drRt.anchoredPosition = new Vector2(-12f, -16f);
            drRt.sizeDelta = new Vector2(720f, 44f);
            dRibbonLabel.text = "PERHATIAN — PROGRESS LAMA AKAN TERHAPUS";

            GameObject dBtnBox = CreateUIElement("DialogButtonsBox", dialogBox.transform);
            RectTransform dBtnBoxRt = dBtnBox.GetComponent<RectTransform>();
            dBtnBoxRt.anchorMin = new Vector2(0.5f, 0.5f);
            dBtnBoxRt.anchorMax = new Vector2(0.5f, 0.5f);
            dBtnBoxRt.pivot = new Vector2(0.5f, 0.5f);
            dBtnBoxRt.anchoredPosition = new Vector2(0f, -132f);
            dBtnBoxRt.sizeDelta = new Vector2(620f, 108f);

            Button btnCancel = CreateMenuButton("Btn_Cancel", dBtnBox.transform, font, "BATAL", Color.white);
            Image cancelImg = btnCancel.GetComponent<Image>();
            if (spConfirmCancel != null) { cancelImg.sprite = spConfirmCancel; cancelImg.preserveAspect = true; }
            else cancelImg.color = new Color(0.25f, 0.28f, 0.35f, 0.95f);
            TMP_Text cancelTxt = btnCancel.GetComponentInChildren<TMP_Text>();
            if (cancelTxt != null) cancelTxt.color = new Color(0.99f, 0.97f, 0.92f, 1f);
            RectTransform cRt = btnCancel.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(0.47f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            Button btnConfirm = CreateMenuButton("Btn_Confirm", dBtnBox.transform, font, "YA, MULAI BARU", Color.white);
            Image confirmImg = btnConfirm.GetComponent<Image>();
            if (spConfirmOk != null) { confirmImg.sprite = spConfirmOk; confirmImg.preserveAspect = true; }
            else confirmImg.color = new Color(0.75f, 0.22f, 0.20f, 0.95f);
            RectTransform cfRt = btnConfirm.GetComponent<RectTransform>();
            cfRt.anchorMin = new Vector2(0.53f, 0f);
            cfRt.anchorMax = new Vector2(1f, 1f);
            cfRt.offsetMin = Vector2.zero;
            cfRt.offsetMax = Vector2.zero;

            var dialogNav = dialogRoot.AddComponent<MenuNavigator>();
            SetField(dialogNav, "menuButtons", new List<Button> { btnCancel, btnConfirm });
            SetField(dialogNav, "useScaleHighlight", true);
            SetField(dialogNav, "useColorHighlight", false);
            SetField(dialogNav, "normalScale", 1.0f);
            SetField(dialogNav, "highlightScale", 1.06f);

            var confirmDialogComp = dialogRoot.AddComponent<ConfirmDialog>();
            SetField(confirmDialogComp, "titleText", dTitle);
            SetField(confirmDialogComp, "messageText", dMsg);
            SetField(confirmDialogComp, "confirmButton", btnConfirm);
            SetField(confirmDialogComp, "cancelButton", btnCancel);
            SetField(confirmDialogComp, "confirmButtonText", btnConfirm.GetComponentInChildren<TMP_Text>());
            SetField(confirmDialogComp, "cancelButtonText", btnCancel.GetComponentInChildren<TMP_Text>());
            SetField(confirmDialogComp, "navigator", dialogNav);

            dialogRoot.SetActive(false);

            // Join Manager Panel Prefab Instance
            GameObject jmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(JoinManagerPrefabPath);
            GameObject jmInstance = PrefabUtility.InstantiatePrefab(jmPrefab, canvasObj.transform) as GameObject;
            jmInstance.name = "JoinManagerPanel";
            jmInstance.SetActive(false);
            var jmController = jmInstance.GetComponent<JoinManagerController>();

            // Settings Panel Prefab Instance
            GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPanelPrefabPath) ?? SettingsPanelPrefabBuilder.BuildPrefab();
            GameObject settingsInstance = PrefabUtility.InstantiatePrefab(settingsPrefab, canvasObj.transform) as GameObject;
            settingsInstance.name = "SettingsPanel";
            settingsInstance.SetActive(false);

            // Wire MainMenuController
            var mainController = canvasObj.AddComponent<MainMenuController>();
            SetField(mainController, "menuContainer", menuContainer);
            SetField(mainController, "menuNavigator", menuNav);
            SetField(mainController, "newGameButton", btnNewGame);
            SetField(mainController, "continueButton", btnContinue);
            SetField(mainController, "continueButtonText", btnContinue.GetComponentInChildren<TMP_Text>());
            SetField(mainController, "settingButton", btnSetting);
            SetField(mainController, "exitButton", btnExit);
            SetField(mainController, "joinManager", jmController);
            SetField(mainController, "confirmDialog", confirmDialogComp);
            SetField(mainController, "settingsPanel", settingsInstance);

            // Wire TitleScreenOverlayController (opens additive 3D backdrop + handles Press Any Key -> Main Menu)
            var titleCtrl = canvasObj.AddComponent<TitleScreenOverlayController>();
            SetField(titleCtrl, "backdropSceneName", "SC_MainMenu_Backdrop3D");
            SetField(titleCtrl, "pressAnyKeyPanel", pressAnyKeyPanel);
            SetField(titleCtrl, "pressAnyKeyCanvasGroup", pakCg);
            SetField(titleCtrl, "promptBannerTransform", promptBannerImg != null ? promptBannerImg.rectTransform : null);
            SetField(titleCtrl, "mainMenuPanel", menuContainer);
            SetField(titleCtrl, "mainMenuCanvasGroup", menuCg);
            SetField(titleCtrl, "mainMenuController", mainController);

            // Keep MainMenuPanel initially hidden so PressAnyKeyPanel greets the player cleanly
            menuContainer.SetActive(false);

            EditorSceneManager.SaveScene(uiScene, MainMenuScenePath);
            Debug.Log($"<color=green>[MainMenuSceneBuilder]</color> UI MainMenu scene saved to '{MainMenuScenePath}'!");
        }

        public static void UpdateBuildSettings(string mainScenePath, string backdropScenePath)
        {
            var editorScenes = new List<EditorBuildSettingsScene>();

            editorScenes.Add(new EditorBuildSettingsScene(mainScenePath, true));
            if (!string.IsNullOrEmpty(backdropScenePath) && File.Exists(backdropScenePath))
            {
                editorScenes.Add(new EditorBuildSettingsScene(backdropScenePath, true));
            }

            string[] chapters = new string[]
            {
                "Assets/Scenes/SC_Chapter1-Revisi.unity",
                "Assets/Scenes/SC_Chapter2-Revisi.unity",
                "Assets/Scenes/SC_Chapter3-Revisi.unity",
                "Assets/Scenes/SC_Chapter4-Revisi.unity",
                "Assets/Scenes/SC_Chapter5-Revisi.unity",
                "Assets/Scenes/SC_Chapter1.unity",
                "Assets/Scenes/SC_Chapter2.unity",
                "Assets/Scenes/SC_Chapter3.unity",
                "Assets/Scenes/SC_Chapter4.unity",
                "Assets/Scenes/SC_Chapter5.unity"
            };

            for (int i = 0; i < chapters.Length; i++)
            {
                if (File.Exists(chapters[i]))
                {
                    editorScenes.Add(new EditorBuildSettingsScene(chapters[i], true));
                }
            }

            EditorBuildSettings.scenes = editorScenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=green>[MainMenuSceneBuilder]</color> EditorBuildSettings updated! Total registered scenes: {editorScenes.Count}.");
        }

        // =====================================================================
        // HELPERS
        // =====================================================================

        private static Sprite LoadSprite(string fileName)
        {
            string path = $"{UiSpriteDir}/{fileName}";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                Debug.LogWarning($"[MainMenuSceneBuilder] Sprite not found at {path}");
            }
            return sp;
        }

        private static Image CreateSpriteImage(string name, Transform parent, Sprite sprite, Vector2 anchoredPos, Vector2 size, bool raycast)
        {
            GameObject go = CreateUIElement(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = raycast;
            return img;
        }

        private static Button CreateTearawayStripButton(string name, Transform parent, Sprite bgSprite, TMP_FontAsset font, string label, Vector2 anchoredPos, Vector2 size, float figcraftRotationDeg)
        {
            GameObject btnObj = CreateUIElement(name, parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            img.sprite = bgSprite;
            img.preserveAspect = true;
            img.raycastTarget = true;

            Button btn = btnObj.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            TMP_Text txt = CreateText("Label", btnObj.transform, font, 26f, FontStyles.Bold, new Color(0.98f, 0.96f, 0.91f, 1f), TextAlignmentOptions.Center);
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.5f, 0.5f);
            txtRt.anchorMax = new Vector2(0.5f, 0.5f);
            txtRt.pivot = new Vector2(0.5f, 0.5f);
            txtRt.sizeDelta = new Vector2(310f, 52f);
            txtRt.anchoredPosition = new Vector2(0f, 3f);
            // Match FigCraft negative screen-space rotation (which tilts clockwise in Unity UI!)
            txtRt.localRotation = Quaternion.Euler(0f, 0f, figcraftRotationDeg);
            txt.text = label;
            txt.raycastTarget = false;

            return btn;
        }

        private static Transform FindChildByName(Transform root, string targetName)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName) return t;
            }
            return null;
        }

        private static GameObject CreateUIElement(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = CreateUIElement(name, parent);
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.extraPadding = true;
            return tmp;
        }

        private static Button CreateMenuButton(string name, Transform parent, TMP_FontAsset font, string label, Color bgColor)
        {
            GameObject btnObj = CreateUIElement(name, parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(380f, 65f);

            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;

            Button btn = btnObj.AddComponent<Button>();

            TMP_Text txt = CreateText("Label", btnObj.transform, font, 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetFullStretch(txt.GetComponent<RectTransform>());
            txt.text = label;

            return btn;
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
