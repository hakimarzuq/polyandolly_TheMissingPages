using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Chapter1.Common;
using PolyAndOlly.Lobby;
using PolyAndOlly.Player;

namespace Chapter1.BridgePatching
{
    public struct ShapeEducationalData
    {
        public string Title;
        public string Subtitle;
        public int Faces;
        public int Edges;
        public int Vertices;
        public string BaseShapeName;
        public string Description;
        public string MathematicalProperties;
    }

    /// <summary>
    /// Full-Screen / HUD Holographic Educational Inspector UI for Geometric Stones in Chapter 1.
    /// Displays detailed geometric properties (Sisi, Rusuk, Titik Sudut, Bentuk Alas, Ciri-ciri)
    /// when Olly lifts a stone with Telekinesis.
    /// </summary>
    public class GeometricShapeInspectorUI : MonoBehaviour
    {
        public static GeometricShapeInspectorUI Instance { get; private set; }

        [Header("UI Canvas References")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform mainPanel;

        [Header("Text Displays")]
        [SerializeField] private TMP_Text categoryBadgeText;
        [SerializeField] private TMP_Text shapeTitleText;
        [SerializeField] private TMP_Text baseShapeText;
        [SerializeField] private TMP_Text facesCountText;
        [SerializeField] private TMP_Text edgesCountText;
        [SerializeField] private TMP_Text verticesCountText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text propertiesText;
        [SerializeField] private TMP_Text footerHintText;

        [Header("Animation Settings")]
        [SerializeField] private float fadeSpeed = 8.0f;

        private bool isVisible = false;
        private float currentAlpha = 0f;
        private GeometryShapeType currentShape;
        private static readonly Dictionary<GeometryShapeType, ShapeEducationalData> ShapeDatabase = new Dictionary<GeometryShapeType, ShapeEducationalData>();

        static GeometricShapeInspectorUI()
        {
            ShapeDatabase[GeometryShapeType.Square] = new ShapeEducationalData
            {
                Title = "KUBUS / BALOK PERSEGI",
                Subtitle = "Prisma Segi Empat Sama Sisi (Cube)",
                Faces = 6,
                Edges = 12,
                Vertices = 8,
                BaseShapeName = "Persegi (Bujur Sangkar)",
                Description = "Bangun ruang tiga dimensi yang dibatasi oleh 6 bidang sisi berbentuk persegi kongruen (sama besar).",
                MathematicalProperties = "• 12 Rusuk sama panjang\n• 8 Titik sudut siku-siku (90°)\n• 12 Diagonal bidang & 4 Diagonal ruang"
            };

            ShapeDatabase[GeometryShapeType.Rectangle] = new ShapeEducationalData
            {
                Title = "BALOK (CUBOID)",
                Subtitle = "Prisma Persegi Panjang (Rectangular Prism)",
                Faces = 6,
                Edges = 12,
                Vertices = 8,
                BaseShapeName = "Persegi Panjang",
                Description = "Bangun ruang yang memiliki 3 pasang sisi berbentuk persegi panjang yang saling sejajar dan kongruen.",
                MathematicalProperties = "• 12 Rusuk (4 panjang, 4 lebar, 4 tinggi)\n• 8 Titik sudut siku-siku\n• 6 Sisi datar saling tegak lurus"
            };

            ShapeDatabase[GeometryShapeType.Triangle] = new ShapeEducationalData
            {
                Title = "PRISMA SEGITIGA",
                Subtitle = "Triangular Prism",
                Faces = 5,
                Edges = 9,
                Vertices = 6,
                BaseShapeName = "Segitiga (Triangle)",
                Description = "Bangun ruang yang memiliki alas dan atap berbentuk segitiga identik serta 3 sisi tegak persegi panjang.",
                MathematicalProperties = "• 2 Bidang segitiga + 3 Bidang persegi\n• 9 Rusuk (3 rusuk tegak sejajar)\n• 6 Titik sudut pertemuan rusuk"
            };

            ShapeDatabase[GeometryShapeType.Circle] = new ShapeEducationalData
            {
                Title = "TABUNG (SILINDER)",
                Subtitle = "Circular Cylinder",
                Faces = 3,
                Edges = 2,
                Vertices = 0,
                BaseShapeName = "Lingkaran (Circle)",
                Description = "Bangun ruang lengkung yang dibatasi oleh 2 bidang datar lingkaran identik dan 1 selimut lengkung simetris.",
                MathematicalProperties = "• 2 Rusuk lengkung melingkar\n• 0 Titik sudut lancip\n• Jarak jari-jari lingkaran (r) konstan"
            };

            ShapeDatabase[GeometryShapeType.Trapezoid] = new ShapeEducationalData
            {
                Title = "PRISMA TRAPESIUM",
                Subtitle = "Trapezoidal Prism",
                Faces = 6,
                Edges = 12,
                Vertices = 8,
                BaseShapeName = "Trapesium (Trapezoid)",
                Description = "Bangun ruang dengan bidang alas dan atap berbentuk trapesium yang memiliki sepasang sisi berhadapan sejajar.",
                MathematicalProperties = "• 2 Sisi trapesium + 4 Sisi tegak\n• 12 Rusuk penghubung\n• 8 Titik sudut geometri"
            };

            ShapeDatabase[GeometryShapeType.Parallelogram] = new ShapeEducationalData
            {
                Title = "PRISMA JAJAR GENJANG",
                Subtitle = "Parallelepiped / Rhombohedron",
                Faces = 6,
                Edges = 12,
                Vertices = 8,
                BaseShapeName = "Jajar Genjang",
                Description = "Bangun ruang dengan alas jajar genjang yang sisi-sisi berhadapannya sama panjang dan memiliki sudut miring sejajar.",
                MathematicalProperties = "• Sisi berhadapan sejajar dan kongruen\n• 12 Rusuk & 8 Titik sudut\n• Sudut alas berpasangan (total 360°)"
            };

            ShapeDatabase[GeometryShapeType.Pentagon] = new ShapeEducationalData
            {
                Title = "PRISMA SEGI LIMA",
                Subtitle = "Pentagonal Prism",
                Faces = 7,
                Edges = 15,
                Vertices = 10,
                BaseShapeName = "Segi Lima (Pentagon)",
                Description = "Bangun ruang dengan alas dan atap berbentuk segi lima beraturan yang dikelilingi oleh 5 bidang sisi tegak.",
                MathematicalProperties = "• 7 Sisi (2 alas pentagon + 5 tegak)\n• 15 Rusuk penghubung\n• 10 Titik sudut bangun ruang"
            };

            ShapeDatabase[GeometryShapeType.Rhombus] = new ShapeEducationalData
            {
                Title = "PRISMA BELAH KETUPAT",
                Subtitle = "Rhombic Prism",
                Faces = 6,
                Edges = 12,
                Vertices = 8,
                BaseShapeName = "Belah Ketupat (Rhombus)",
                Description = "Bangun ruang dengan bidang alas belah ketupat yang keempat rusuk alasnya memiliki panjang yang persis sama.",
                MathematicalProperties = "• 4 Rusuk alas sama panjang\n• Diagonal alas berpotongan tegak lurus\n• 12 Rusuk total & 8 Titik sudut"
            };

            ShapeDatabase[GeometryShapeType.Kite] = new ShapeEducationalData
            {
                Title = "PRISMA LAYANG-LAYANG",
                Subtitle = "Kite Prism",
                Faces = 6,
                Edges = 12,
                Vertices = 8,
                BaseShapeName = "Layang-Layang (Kite)",
                Description = "Bangun ruang yang alasnya memiliki 2 pasang sisi bersebelahan yang sama panjang dan satu sumbu simetri.",
                MathematicalProperties = "• Sepasang sudut berhadapan sama besar\n• Diagonal membagi dua tegak lurus\n• 6 Sisi & 12 Rusuk total"
            };
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureUIHierarchyCreated();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Automatically bootstraps an instance into the scene if none exists.
        /// </summary>
        public static GeometricShapeInspectorUI EnsureInstanceExists()
        {
            if (Instance != null) return Instance;

            GameObject go = new GameObject("GeometricShapeInspectorUI");
            Instance = go.AddComponent<GeometricShapeInspectorUI>();
            return Instance;
        }

        private static readonly HashSet<GeometryShapeType> DiscoveredShapes = new HashSet<GeometryShapeType>();

        public static bool HasDiscovered(GeometryShapeType shape) => DiscoveredShapes.Contains(shape);
        public static void ResetDiscoveredShapes() => DiscoveredShapes.Clear();

        /// <summary>
        /// Shows the full-screen geometry education overlay for the specified shape.
        /// By default, displays only once per shape type unless force is true.
        /// </summary>
        public void Show(GeometryShapeType shape, bool force = false)
        {
            if (!force && DiscoveredShapes.Contains(shape))
            {
                // Bentuk ini sudah pernah diinspeksi pemain, jangan tampilkan lagi agar tidak mengganggu gameplay
                return;
            }

            DiscoveredShapes.Add(shape);
            EnsureUIHierarchyCreated();
            currentShape = shape;

            if (ShapeDatabase.TryGetValue(shape, out ShapeEducationalData data))
            {
                if (shapeTitleText != null) shapeTitleText.text = data.Title;
                if (baseShapeText != null) baseShapeText.text = $"Alas: <b>{data.BaseShapeName}</b>";
                if (facesCountText != null) facesCountText.text = $"<b>{data.Faces}</b><size=65%>\nSISI</size>";
                if (edgesCountText != null) edgesCountText.text = $"<b>{data.Edges}</b><size=65%>\nRUSUK</size>";
                if (verticesCountText != null) verticesCountText.text = $"<b>{data.Vertices}</b><size=65%>\nSUDUT</size>";
                if (descriptionText != null) descriptionText.text = data.Description;
                if (propertiesText != null) propertiesText.text = data.MathematicalProperties;
            }

            UpdateFooterHint();
            isVisible = true;

            if (canvas != null && !canvas.gameObject.activeSelf)
            {
                canvas.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Hides the geometry education overlay with smooth fade-out.
        /// </summary>
        public void Hide()
        {
            isVisible = false;
        }

        private void Update()
        {
            if (canvasGroup == null) return;

            // Handle dedicated close button (X on Gamepad, E on Keyboard P1, F on Keyboard P2)
            if (isVisible)
            {
                OllyController olly = Object.FindAnyObjectByType<OllyController>();
                InputSourceType src = (olly != null) ? olly.GetEffectiveInputSource() : InputSourceType.KeyboardProfile2;
                Gamepad pad = (olly != null) ? olly.GetEffectiveGamepad() : null;

                bool shouldClose = PlayerActionMapping.IsInteractPressed(src, pad);

                // Additional input fallbacks for maximum accessibility
                if (!shouldClose)
                {
                    if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
                    {
                        shouldClose = true;
                    }
                    if (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame)
                    {
                        shouldClose = true;
                    }
                }

                if (shouldClose)
                {
                    Hide();
                }
            }

            float targetAlpha = isVisible ? 1f : 0f;
            currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);
            canvasGroup.alpha = currentAlpha;

            if (mainPanel != null && isVisible)
            {
                float scale = Mathf.Lerp(0.85f, 1f, currentAlpha);
                mainPanel.localScale = new Vector3(scale, scale, 1f);
            }

            if (currentAlpha <= 0.001f && canvasGroup.gameObject.activeSelf)
            {
                canvasGroup.gameObject.SetActive(false);
            }
            else if (currentAlpha > 0.001f && !canvasGroup.gameObject.activeSelf)
            {
                canvasGroup.gameObject.SetActive(true);
            }
        }

        private void UpdateFooterHint()
        {
            if (footerHintText == null) return;

            OllyController olly = Object.FindAnyObjectByType<OllyController>();
            InputSourceType src = (olly != null) ? olly.GetEffectiveInputSource() : InputSourceType.KeyboardProfile2;
            Gamepad pad = (olly != null) ? olly.GetEffectiveGamepad() : null;

            string grabKey = PlayerActionMapping.GetActionKeyName(ActionPromptType.TelekinesisGrab, olly);
            if (string.IsNullOrEmpty(grabKey)) grabKey = (src == InputSourceType.GamepadDevice) ? "RB" : "F";

            string closeKey = PlayerActionMapping.GetActionKeyName(ActionPromptType.Interact, olly);
            if (string.IsNullOrEmpty(closeKey)) closeKey = (src == InputSourceType.GamepadDevice) ? "X" : (src == InputSourceType.KeyboardProfile1 ? "E" : "F");

            footerHintText.text = $"Tekan <b>[{closeKey}]</b> untuk Menutup  |  Pasang ke Jembatan dengan <b>[{grabKey}]</b>";
        }

        /// <summary>
        /// Procedurally constructs a clean, premium holographic glassmorphism UI canvas.
        /// </summary>
        private void EnsureUIHierarchyCreated()
        {
            if (canvas != null && canvasGroup != null && mainPanel != null) return;

            // 1. Root Canvas
            canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95; // Just below pause menu, above regular game UI

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster == null) gameObject.AddComponent<GraphicRaycaster>();

            // 2. Fullscreen Container
            GameObject rootPanel = new GameObject("HoloOverlayRoot");
            rootPanel.transform.SetParent(transform, false);
            RectTransform rootRt = rootPanel.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.sizeDelta = Vector2.zero;

            canvasGroup = rootPanel.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false; // Non-intrusive to controls

            // Dark semi-transparent blur backdrop
            Image bgDim = rootPanel.AddComponent<Image>();
            bgDim.color = new Color(0.03f, 0.06f, 0.12f, 0.72f);

            // 3. Center Educational Holo Card
            GameObject cardObj = new GameObject("CenterHoloCard");
            cardObj.transform.SetParent(rootPanel.transform, false);
            mainPanel = cardObj.AddComponent<RectTransform>();
            mainPanel.anchorMin = new Vector2(0.5f, 0.5f);
            mainPanel.anchorMax = new Vector2(0.5f, 0.5f);
            mainPanel.pivot = new Vector2(0.5f, 0.5f);
            mainPanel.sizeDelta = new Vector2(760f, 520f);
            mainPanel.anchoredPosition = Vector2.zero;

            Image cardBg = cardObj.AddComponent<Image>();
            cardBg.color = new Color(0.07f, 0.11f, 0.18f, 0.94f); // Deep frosted slate

            // Subtle cyan border outline
            Outline cardOutline = cardObj.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.2f, 0.85f, 0.95f, 0.8f);
            cardOutline.effectDistance = new Vector2(2f, -2f);

            // 4. Header: Badge & Title
            GameObject headerObj = new GameObject("HeaderSection");
            headerObj.transform.SetParent(cardObj.transform, false);
            RectTransform headerRt = headerObj.AddComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.sizeDelta = new Vector2(0f, 95f);
            headerRt.anchoredPosition = new Vector2(0f, -15f);

            GameObject badgeObj = new GameObject("Badge");
            badgeObj.transform.SetParent(headerObj.transform, false);
            RectTransform badgeRt = badgeObj.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 1f);
            badgeRt.anchorMax = new Vector2(0.5f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 1f);
            badgeRt.sizeDelta = new Vector2(300f, 26f);
            badgeRt.anchoredPosition = new Vector2(0f, -5f);

            categoryBadgeText = badgeObj.AddComponent<TextMeshProUGUI>();
            categoryBadgeText.text = "✦ DATA GEOMETRI RUANG - CHAPTER 1 ✦";
            categoryBadgeText.fontSize = 13f;
            categoryBadgeText.fontStyle = FontStyles.Bold;
            categoryBadgeText.alignment = TextAlignmentOptions.Center;
            categoryBadgeText.color = new Color(0.35f, 0.9f, 1f, 1f);

            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(headerObj.transform, false);
            RectTransform titleRt = titleObj.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 0f);
            titleRt.anchorMax = new Vector2(1f, 0.7f);
            titleRt.sizeDelta = Vector2.zero;

            shapeTitleText = titleObj.AddComponent<TextMeshProUGUI>();
            shapeTitleText.text = "NAMA BANGUN RUANG";
            shapeTitleText.fontSize = 28f;
            shapeTitleText.fontStyle = FontStyles.Bold;
            shapeTitleText.alignment = TextAlignmentOptions.Center;
            shapeTitleText.color = new Color(1.0f, 0.88f, 0.35f, 1.0f); // Warm gold

            // 5. Stat Box Grid (Faces, Edges, Vertices, Base)
            GameObject statGridObj = new GameObject("StatGrid");
            statGridObj.transform.SetParent(cardObj.transform, false);
            RectTransform statGridRt = statGridObj.AddComponent<RectTransform>();
            statGridRt.anchorMin = new Vector2(0.05f, 0.55f);
            statGridRt.anchorMax = new Vector2(0.95f, 0.78f);
            statGridRt.sizeDelta = Vector2.zero;

            HorizontalLayoutGroup hlg = statGridObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlHeight = true;
            hlg.childControlWidth = true;
            hlg.childForceExpandHeight = true;
            hlg.childForceExpandWidth = true;

            facesCountText = CreateStatBadge(statGridObj.transform, "FacesBadge", "6\nSISI", new Color(0.2f, 0.75f, 1.0f, 1f));
            edgesCountText = CreateStatBadge(statGridObj.transform, "EdgesBadge", "12\nRUSUK", new Color(0.3f, 1.0f, 0.65f, 1f));
            verticesCountText = CreateStatBadge(statGridObj.transform, "VerticesBadge", "8\nSUDUT", new Color(1.0f, 0.85f, 0.3f, 1f));

            // Base Shape Badge
            GameObject baseBadgeObj = new GameObject("BaseBadge");
            baseBadgeObj.transform.SetParent(statGridObj.transform, false);
            Image baseImg = baseBadgeObj.AddComponent<Image>();
            baseImg.color = new Color(0.12f, 0.16f, 0.25f, 0.85f);
            baseShapeText = CreateTextChild(baseBadgeObj.transform, "Alas: Persegi", 16f, Color.white);

            // 6. Content Section (Description & Mathematical Properties)
            GameObject contentObj = new GameObject("ContentSection");
            contentObj.transform.SetParent(cardObj.transform, false);
            RectTransform contentRt = contentObj.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0.06f, 0.18f);
            contentRt.anchorMax = new Vector2(0.94f, 0.52f);
            contentRt.sizeDelta = Vector2.zero;

            Image contentBg = contentObj.AddComponent<Image>();
            contentBg.color = new Color(0.04f, 0.08f, 0.14f, 0.65f);

            GameObject descObj = new GameObject("Description");
            descObj.transform.SetParent(contentObj.transform, false);
            RectTransform descRt = descObj.AddComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0.04f, 0.52f);
            descRt.anchorMax = new Vector2(0.96f, 0.94f);
            descRt.sizeDelta = Vector2.zero;

            descriptionText = descObj.AddComponent<TextMeshProUGUI>();
            descriptionText.fontSize = 16f;
            descriptionText.color = new Color(0.92f, 0.95f, 1.0f, 1f);
            descriptionText.alignment = TextAlignmentOptions.TopLeft;

            GameObject propObj = new GameObject("Properties");
            propObj.transform.SetParent(contentObj.transform, false);
            RectTransform propRt = propObj.AddComponent<RectTransform>();
            propRt.anchorMin = new Vector2(0.04f, 0.06f);
            propRt.anchorMax = new Vector2(0.96f, 0.50f);
            propRt.sizeDelta = Vector2.zero;

            propertiesText = propObj.AddComponent<TextMeshProUGUI>();
            propertiesText.fontSize = 15f;
            propertiesText.color = new Color(0.75f, 0.85f, 0.95f, 0.95f);
            propertiesText.alignment = TextAlignmentOptions.TopLeft;

            // 7. Footer Hint
            GameObject footerObj = new GameObject("FooterHint");
            footerObj.transform.SetParent(cardObj.transform, false);
            RectTransform footerRt = footerObj.AddComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0.05f, 0.03f);
            footerRt.anchorMax = new Vector2(0.95f, 0.14f);
            footerRt.sizeDelta = Vector2.zero;

            footerHintText = footerObj.AddComponent<TextMeshProUGUI>();
            footerHintText.fontSize = 15f;
            footerHintText.fontStyle = FontStyles.Bold;
            footerHintText.color = new Color(0.4f, 1.0f, 0.8f, 1f);
            footerHintText.alignment = TextAlignmentOptions.Center;
        }

        private TMP_Text CreateStatBadge(Transform parent, string name, string defaultText, Color textColor)
        {
            GameObject badge = new GameObject(name);
            badge.transform.SetParent(parent, false);
            Image img = badge.AddComponent<Image>();
            img.color = new Color(0.12f, 0.16f, 0.25f, 0.85f);

            return CreateTextChild(badge.transform, defaultText, 22f, textColor);
        }

        private TMP_Text CreateTextChild(Transform parent, string defaultText, float fontSize, Color color)
        {
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(parent, false);
            RectTransform rt = textObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = defaultText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            return tmp;
        }
    }
}
