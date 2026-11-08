using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Chapter1.Common;
using Chapter2.CapsuleRide;
using PolyAndOlly.Player;

namespace Chapter1.StudyMonument
{
    public enum StudyGuideMode
    {
        AutoDetect,
        BangunDatar2D,
        BangunRuang3D
    }

    /// <summary>
    /// Antarmuka Ensiklopedia Pembelajaran Geometri (2D Bangun Datar dan 3D Bangun Ruang).
    /// Dibuka ketika pemain melakukan Ground Slam ke tombol SlamButton di depan Tugu Monumen.
    /// Memiliki kontrol penutupan UI yang adaptif:
    /// - Keyboard: ditutup hanya dengan tombol [Esc].
    /// - Gamepad: ditutup dengan tombol [X] (buttonWest).
    /// Hint footer dan label tombol tutup mendeteksi controller secara dinamis.
    /// </summary>
    public class GeometryStudyGuideUI : MonoBehaviour
    {
        public static GeometryStudyGuideUI Instance { get; private set; }

        [Header("Mode Configuration")]
        [SerializeField] private StudyGuideMode studyMode = StudyGuideMode.AutoDetect;

        [Header("Canvas & Panel References")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private TMP_Text headerTitleText;

        [Header("Tab Buttons & Headers")]
        [SerializeField] private Button tab1Button;
        [SerializeField] private Button tab2Button;
        [SerializeField] private Button tab3Button;
        [SerializeField] private TMP_Text tab1TitleText;
        [SerializeField] private TMP_Text tab2TitleText;
        [SerializeField] private TMP_Text tab3TitleText;

        [Header("Content Displays")]
        [SerializeField] private TMP_Text categoryHeaderText;
        [SerializeField] private TMP_Text shapeTitleText;
        [SerializeField] private TMP_Text shapeSubtitleText;
        [SerializeField] private TMP_Text shapePropertiesText;
        [SerializeField] private TMP_Text shapeFormulaText;
        [SerializeField] private Button prevShapeButton;
        [SerializeField] private Button nextShapeButton;
        [SerializeField] private TMP_Text paginationText;

        [Header("Close Button & Footer")]
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text closeButtonLabel;
        [SerializeField] private TMP_Text footerHintText;

        private int currentTabIndex = 0; // 0, 1, 2
        private int currentShapeIndexInTab = 0;
        private List<Geometry2DShapeType> currentTabShapes2D = new List<Geometry2DShapeType>();
        private List<BangunRuangType> currentTabShapes3D = new List<BangunRuangType>();
        private StudyGuideMode activeMode = StudyGuideMode.BangunDatar2D;
        private bool isOpen = false;
        private bool isGamepadActive = false;

        public bool IsOpen => isOpen;
        public StudyGuideMode ActiveMode => activeMode;

        private void Awake()
        {
            if (Instance == null) Instance = this;

            if (canvas == null) canvas = GetComponent<Canvas>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (mainPanel == null && transform.childCount > 0) mainPanel = transform.GetChild(0).gameObject;
            if (headerTitleText == null && mainPanel != null)
            {
                var t = mainPanel.transform.Find("TitleText");
                if (t != null) headerTitleText = t.GetComponent<TMP_Text>();
            }

            if (tab1Button != null) tab1Button.onClick.AddListener(() => SwitchTab(0));
            if (tab2Button != null) tab2Button.onClick.AddListener(() => SwitchTab(1));
            if (tab3Button != null) tab3Button.onClick.AddListener(() => SwitchTab(2));

            if (prevShapeButton != null) prevShapeButton.onClick.AddListener(PrevShape);
            if (nextShapeButton != null) nextShapeButton.onClick.AddListener(NextShape);
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
                if (closeButtonLabel == null)
                {
                    closeButtonLabel = closeButton.GetComponentInChildren<TMP_Text>();
                }
            }

            CloseImmediate();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!isOpen) return;

            PollInput();
        }

        private void PollInput()
        {
            Gamepad pad = Gamepad.current;
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            // 1. Deteksi Pergantian Device Secara Dinamis
            if (pad != null)
            {
                if (pad.wasUpdatedThisFrame ||
                    pad.buttonWest.wasPressedThisFrame ||
                    pad.buttonEast.wasPressedThisFrame ||
                    pad.buttonSouth.wasPressedThisFrame ||
                    pad.leftShoulder.wasPressedThisFrame ||
                    pad.rightShoulder.wasPressedThisFrame ||
                    pad.dpad.left.wasPressedThisFrame ||
                    pad.dpad.right.wasPressedThisFrame ||
                    pad.leftStick.ReadValue().sqrMagnitude > 0.1f)
                {
                    if (!isGamepadActive)
                    {
                        isGamepadActive = true;
                        UpdateControlHints();
                    }
                }
            }

            if (kb != null)
            {
                if (kb.anyKey.wasPressedThisFrame)
                {
                    if (isGamepadActive)
                    {
                        isGamepadActive = false;
                        UpdateControlHints();
                    }
                }
            }
            else if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                if (isGamepadActive)
                {
                    isGamepadActive = false;
                    UpdateControlHints();
                }
            }

            // 2. Input Tutup UI:
            // - Gamepad: Tombol X (pad.buttonWest). Tombol B (buttonEast) sebagai fallback pembatalan.
            // - Keyboard: Tombol Esc SAJA (kb.escapeKey) sesuai permintaan pengguna.
            bool closeFromGamepad = pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame);
            bool closeFromKeyboard = kb != null && kb.escapeKey.wasPressedThisFrame;

            if (closeFromGamepad || closeFromKeyboard)
            {
                Close();
                return;
            }

            // 3. Tab switch: LB / RB (Gamepad) atau Q / E (Keyboard)
            if ((pad != null && pad.leftShoulder.wasPressedThisFrame) || (kb != null && kb.qKey.wasPressedThisFrame))
            {
                SwitchTab((currentTabIndex + 2) % 3);
            }
            else if ((pad != null && pad.rightShoulder.wasPressedThisFrame) || (kb != null && kb.eKey.wasPressedThisFrame))
            {
                SwitchTab((currentTabIndex + 1) % 3);
            }

            // 4. Shape paging: D-Pad Kiri/Kanan (Gamepad) atau A / D / Panah Kiri/Kanan (Keyboard)
            if ((pad != null && pad.dpad.left.wasPressedThisFrame) || (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)))
            {
                PrevShape();
            }
            else if ((pad != null && pad.dpad.right.wasPressedThisFrame) || (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)))
            {
                NextShape();
            }
        }

        public void Open()
        {
            isOpen = true;
            if (mainPanel != null) mainPanel.SetActive(true);
            if (canvas != null) canvas.enabled = true;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }

            // Set deteksi awal perangkat aktif
            if (Gamepad.current != null)
            {
                isGamepadActive = true;
            }
            else
            {
                isGamepadActive = false;
            }

            // Kunci pergerakan pemain agar tidak bergerak saat membaca materi
            LockPlayersMovement(true);

            SetupModeAndTabs();
            SwitchTab(0);
            UpdateControlHints();
        }

        public void Close()
        {
            isOpen = false;
            CloseImmediate();
            LockPlayersMovement(false);
        }

        private void CloseImmediate()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void SetupModeAndTabs()
        {
            if (studyMode == StudyGuideMode.AutoDetect)
            {
                string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                if (sceneName.Contains("Chapter2") || sceneName.Contains("Capsule"))
                {
                    activeMode = StudyGuideMode.BangunRuang3D;
                }
                else
                {
                    activeMode = StudyGuideMode.BangunDatar2D;
                }
            }
            else
            {
                activeMode = studyMode;
            }

            if (headerTitleText != null)
            {
                headerTitleText.text = (activeMode == StudyGuideMode.BangunRuang3D)
                    ? "ENSIKLOPEDIA GEOMETRI RUANG (7 BANGUN RUANG 3D)"
                    : "ENSIKLOPEDIA GEOMETRI MATEMATIKA (17 BANGUN DATAR)";
            }

            if (activeMode == StudyGuideMode.BangunRuang3D)
            {
                if (tab1TitleText != null) tab1TitleText.text = "SISI DATAR";
                if (tab2TitleText != null) tab2TitleText.text = "SISI LENGKUNG";
                if (tab3TitleText != null) tab3TitleText.text = "BENTUK KHUSUS";
            }
            else
            {
                if (tab1TitleText != null) tab1TitleText.text = "LINGKARAN & KURVA";
                if (tab2TitleText != null) tab2TitleText.text = "SEGITIGA";
                if (tab3TitleText != null) tab3TitleText.text = "SEGI EMPAT";
            }
        }

        private void LockPlayersMovement(bool locked)
        {
#if UNITY_6000_0_OR_NEWER
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            var players = FindObjectsOfType<BasePlayerController>(true);
#endif
            foreach (var p in players)
            {
                if (p != null) p.IsMovementLocked = locked;
            }
        }

        public void SwitchTab(int tabIndex)
        {
            currentTabIndex = Mathf.Clamp(tabIndex, 0, 2);
            currentShapeIndexInTab = 0;

            if (activeMode == StudyGuideMode.BangunRuang3D)
            {
                currentTabShapes3D = Geometry3DDatabase.GetShapesByTab(currentTabIndex);
            }
            else
            {
                ShapeFamily2D fam = (currentTabIndex == 0)
                    ? ShapeFamily2D.CircleAndCurves
                    : (currentTabIndex == 1 ? ShapeFamily2D.Triangle : ShapeFamily2D.Quadrilateral);

                currentTabShapes2D = Geometry2DDatabase.GetShapesByFamily(fam);
            }

            HighlightActiveTab();
            RefreshShapeDisplay();
        }

        private void HighlightActiveTab()
        {
            Color activeCol = new Color(0.1f, 0.9f, 1.0f);
            Color dimCol = new Color(0.6f, 0.6f, 0.6f);

            if (tab1TitleText != null) tab1TitleText.color = (currentTabIndex == 0) ? activeCol : dimCol;
            if (tab2TitleText != null) tab2TitleText.color = (currentTabIndex == 1) ? activeCol : dimCol;
            if (tab3TitleText != null) tab3TitleText.color = (currentTabIndex == 2) ? activeCol : dimCol;
        }

        public void PrevShape()
        {
            int count = (activeMode == StudyGuideMode.BangunRuang3D) ? currentTabShapes3D.Count : currentTabShapes2D.Count;
            if (count == 0) return;
            currentShapeIndexInTab = (currentShapeIndexInTab - 1 + count) % count;
            RefreshShapeDisplay();
        }

        public void NextShape()
        {
            int count = (activeMode == StudyGuideMode.BangunRuang3D) ? currentTabShapes3D.Count : currentTabShapes2D.Count;
            if (count == 0) return;
            currentShapeIndexInTab = (currentShapeIndexInTab + 1) % count;
            RefreshShapeDisplay();
        }

        private void RefreshShapeDisplay()
        {
            if (activeMode == StudyGuideMode.BangunRuang3D)
            {
                if (currentTabShapes3D.Count == 0) return;

                BangunRuangType shapeType = currentTabShapes3D[currentShapeIndexInTab];
                ShapeData3D data = Geometry3DDatabase.GetData(shapeType);

                if (categoryHeaderText != null)
                {
                    categoryHeaderText.text = $"ENSIKLOPEDIA 3D: {data.categoryName}";
                }

                if (shapeTitleText != null)
                {
                    shapeTitleText.text = data.displayName;
                    shapeTitleText.color = data.themeColor;
                }

                if (shapeSubtitleText != null)
                {
                    shapeSubtitleText.text = data.subtitle;
                }

                if (shapePropertiesText != null)
                {
                    shapePropertiesText.text = $"<b>KARAKTERISTIK MATEMATIS:</b>\n{data.characteristics}";
                }

                if (shapeFormulaText != null)
                {
                    shapeFormulaText.text = $"<b>RUMUS & CIRI KHAS:</b>\n{data.formulas}";
                }

                if (paginationText != null)
                {
                    paginationText.text = $"{currentShapeIndexInTab + 1} / {currentTabShapes3D.Count}";
                }
            }
            else
            {
                if (currentTabShapes2D.Count == 0) return;

                Geometry2DShapeType shape = currentTabShapes2D[currentShapeIndexInTab];
                var data = Geometry2DDatabase.GetData(shape);

                if (categoryHeaderText != null)
                {
                    categoryHeaderText.text = (currentTabIndex == 0)
                        ? "FASE 1: KELUARGA LINGKARAN & KURVA LENGKUNG"
                        : (currentTabIndex == 1 ? "FASE 2: KELUARGA SEGITIGA (3 SISI)" : "FASE 3: KELUARGA SEGI EMPAT (4 SISI)");
                }

                if (shapeTitleText != null)
                {
                    shapeTitleText.text = data.displayName.ToUpper();
                    shapeTitleText.color = data.themeColor;
                }

                if (shapeSubtitleText != null)
                {
                    shapeSubtitleText.text = data.subtitle;
                }

                if (shapePropertiesText != null)
                {
                    shapePropertiesText.text = $"<b>KARAKTERISTIK MATEMATIS:</b>\n{data.mathematicalProperties}";
                }

                if (shapeFormulaText != null)
                {
                    shapeFormulaText.text = $"<b>RUMUS & CIRI KHAS:</b>\n{data.formulaDescription}";
                }

                if (paginationText != null)
                {
                    paginationText.text = $"{currentShapeIndexInTab + 1} / {currentTabShapes2D.Count}";
                }
            }

            UpdateControlHints();
        }

        private void UpdateControlHints()
        {
            if (footerHintText != null)
            {
                if (isGamepadActive)
                {
                    footerHintText.text = "[D-Pad]: Ganti Bentuk   |   [LB / RB]: Ganti Kategori   |   [X]: Tutup";
                }
                else
                {
                    footerHintText.text = "[A / D]: Ganti Bentuk   |   [Q / E]: Ganti Kategori   |   [Esc]: Tutup";
                }
            }

            if (closeButtonLabel != null)
            {
                closeButtonLabel.text = isGamepadActive ? "<b>[X] TUTUP</b>" : "<b>[ESC] TUTUP</b>";
            }
        }
    }
}
