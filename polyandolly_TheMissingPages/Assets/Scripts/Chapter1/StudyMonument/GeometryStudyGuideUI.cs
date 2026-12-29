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

        [Header("Page Image Display (Config Mode)")]
        [SerializeField] private Image pageImageDisplay;
        [SerializeField] private GameObject textContentContainer;

        private Image _mainPanelBg;
        private Image _cardContainerBg;
        private Vector2 _defaultPanelAnchorMin = new Vector2(0.12f, 0.08f);
        private Vector2 _defaultPanelAnchorMax = new Vector2(0.88f, 0.92f);
        private Vector2 _defaultCardAnchorMin = new Vector2(0.05f, 0.14f);
        private Vector2 _defaultCardAnchorMax = new Vector2(0.95f, 0.78f);

        private int currentTabIndex = 0; // 0, 1, 2
        private int currentShapeIndexInTab = 0;
        private List<Geometry2DShapeType> currentTabShapes2D = new List<Geometry2DShapeType>();
        private List<BangunRuangType> currentTabShapes3D = new List<BangunRuangType>();
        private StudyGuideMode activeMode = StudyGuideMode.BangunDatar2D;
        private bool isOpen = false;
        private bool isGamepadActive = false;
        private System.Action _onClosedCallback = null;
        private System.Action _onBackToDialogCallback = null;
        private int _phaseForcedTab = -1;
        private StudyMaterialConfig _activeConfig = null;
        private int _currentPageIndex = 0;
        private float _openTimestamp = -999f;
        private PolyAndOlly.Lobby.InputSourceType _activeSource = PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1;
        private bool _stickHorizEngaged = false;
        private float _stickHorizRepeatTimer = 0f;
        private readonly List<TearawayBookChromeHelper.BookFooterActionSpec> _footerActions = new List<TearawayBookChromeHelper.BookFooterActionSpec>();

        public bool IsOpen => isOpen;
        public StudyGuideMode ActiveMode => activeMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStaticState()
        {
            if (Instance != null)
            {
                Instance.isOpen = false;
                Instance._activeConfig = null;
                Instance._onClosedCallback = null;
                Instance._onBackToDialogCallback = null;
            }
            Instance = null;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;

            if (canvas == null) canvas = GetComponent<Canvas>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

            var scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
            if (mainPanel == null && transform.childCount > 0) mainPanel = transform.GetChild(0).gameObject;
            if (mainPanel != null)
            {
                _mainPanelBg = mainPanel.GetComponent<Image>();
                RectTransform mRt = mainPanel.GetComponent<RectTransform>();
                if (mRt != null)
                {
                    _defaultPanelAnchorMin = mRt.anchorMin;
                    _defaultPanelAnchorMax = mRt.anchorMax;
                }

                Transform cardT = mainPanel.transform.Find("CardContainer");
                if (cardT != null)
                {
                    _cardContainerBg = cardT.GetComponent<Image>();
                    RectTransform cRt = cardT.GetComponent<RectTransform>();
                    if (cRt != null)
                    {
                        _defaultCardAnchorMin = cRt.anchorMin;
                        _defaultCardAnchorMax = cRt.anchorMax;
                    }
                }
            }
            if (headerTitleText == null && mainPanel != null)
            {
                var t = mainPanel.transform.Find("TitleText");
                if (t != null) headerTitleText = t.GetComponent<TMP_Text>();
            }

            if (tab1Button != null) tab1Button.onClick.AddListener(() => SwitchTab(0));
            if (tab2Button != null) tab2Button.onClick.AddListener(() => SwitchTab(1));
            if (tab3Button != null) tab3Button.onClick.AddListener(() => SwitchTab(2));

            if (prevShapeButton != null) prevShapeButton.onClick.AddListener(HandlePrevClicked);
            if (nextShapeButton != null) nextShapeButton.onClick.AddListener(HandleNextClicked);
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
            Keyboard kb = Keyboard.current;

            // 1. Deteksi Pergantian Device Secara Dinamis (Keyboard Profile 1/2 vs Gamepad)
            bool liveGamepad = PolyAndOlly.UI.ActiveInputDeviceTracker.IsGamepadActive();
            PolyAndOlly.Lobby.InputSourceType trackerSource = PolyAndOlly.UI.ActiveInputDeviceTracker.LastActiveSource;
            if (liveGamepad != isGamepadActive || (!liveGamepad && trackerSource != _activeSource))
            {
                isGamepadActive = liveGamepad;
                _activeSource = liveGamepad
                    ? PolyAndOlly.Lobby.InputSourceType.GamepadDevice
                    : (trackerSource == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2
                        ? PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2
                        : PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1);
                UpdateControlHints();
            }

            // 2. Input Tutup UI (cek semua gamepad B/Circle + Q keyboard)
            if (Time.unscaledTime - _openTimestamp >= 0.35f)
            {
                bool closeFromGamepad = false;
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    Gamepad g = Gamepad.all[i];
                    if (g != null && g.buttonEast.wasPressedThisFrame)
                    {
                        PolyAndOlly.UI.ActiveInputDeviceTracker.ReportInputSource(PolyAndOlly.Lobby.InputSourceType.GamepadDevice, g);
                        closeFromGamepad = true;
                        break;
                    }
                }
                bool closeFromKeyboard = kb != null && kb.qKey.wasPressedThisFrame;
                if (closeFromKeyboard)
                {
                    PolyAndOlly.UI.ActiveInputDeviceTracker.ReportInputSource(
                        _activeSource == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2
                            ? PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2
                            : PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1,
                        null);
                }

                if (closeFromGamepad || closeFromKeyboard)
                {
                    Close();
                    return;
                }
            }

            // 3. Tab switch (hanya untuk mode ensiklopedia tab legacy saat _activeConfig == null)
            if (_activeConfig == null)
            {
                bool prevTabPad = false;
                bool nextTabPad = false;
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    Gamepad g = Gamepad.all[i];
                    if (g == null) continue;
                    if (g.leftShoulder.wasPressedThisFrame) { prevTabPad = true; PolyAndOlly.UI.ActiveInputDeviceTracker.ReportInputSource(PolyAndOlly.Lobby.InputSourceType.GamepadDevice, g); break; }
                    if (g.rightShoulder.wasPressedThisFrame) { nextTabPad = true; PolyAndOlly.UI.ActiveInputDeviceTracker.ReportInputSource(PolyAndOlly.Lobby.InputSourceType.GamepadDevice, g); break; }
                }

                if (prevTabPad || (kb != null && kb.qKey.wasPressedThisFrame))
                {
                    if (!prevTabPad) PolyAndOlly.UI.ActiveInputDeviceTracker.ReportInputSource(PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1, null);
                    SwitchTab((currentTabIndex + 2) % 3);
                }
                else if (nextTabPad || (kb != null && kb.eKey.wasPressedThisFrame))
                {
                    if (!nextTabPad) PolyAndOlly.UI.ActiveInputDeviceTracker.ReportInputSource(PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1, null);
                    SwitchTab((currentTabIndex + 1) % 3);
                }
            }

            // 4. Navigasi Halaman Kanan / Kiri dinamis (Gamepad D-Pad/Stik Kiri & Keyboard A/D atau Panah)
            int horizDir = PolyAndOlly.Lobby.PlayerActionMapping.PollHorizontalNavigation(
                ref _stickHorizEngaged,
                ref _stickHorizRepeatTimer,
                out PolyAndOlly.Lobby.InputSourceType? navSrc,
                out Gamepad navPad);

            if (horizDir != 0)
            {
                if (navSrc.HasValue)
                {
                    _activeSource = navSrc.Value;
                    isGamepadActive = (navSrc.Value == PolyAndOlly.Lobby.InputSourceType.GamepadDevice);
                    PolyAndOlly.UI.ActiveInputDeviceTracker.ReportInputSource(navSrc.Value, navPad);
                    UpdateControlHints();
                }

                if (horizDir < 0)
                {
                    if (_activeConfig != null) PrevPage();
                    else PrevShape();
                }
                else
                {
                    if (_activeConfig != null) NextPage();
                    else NextShape();
                }
            }
        }

        public void Open()
        {
            isOpen = true;
            _openTimestamp = Time.unscaledTime;
            _stickHorizEngaged = false;
            _stickHorizRepeatTimer = 0f;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.sharedStudyBookOpen?.Play();
            }
            if (mainPanel != null) mainPanel.SetActive(true);
            if (canvas != null) canvas.enabled = true;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }

            // Set deteksi awal perangkat aktif berdasarkan hardware & penekan pertama
            isGamepadActive = PolyAndOlly.UI.ActiveInputDeviceTracker.IsGamepadActive();
            _activeSource = isGamepadActive
                ? PolyAndOlly.Lobby.InputSourceType.GamepadDevice
                : (PolyAndOlly.UI.ActiveInputDeviceTracker.LastActiveSource == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2
                    ? PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2
                    : PolyAndOlly.Lobby.InputSourceType.KeyboardProfile1);

            // Kunci pergerakan pemain agar tidak bergerak saat membaca materi
            LockPlayersMovement(true);

            SetupModeAndTabs();
            SwitchTab(0);
            UpdateControlHints();
        }

        public void OpenWithConfig(
            StudyMaterialConfig config,
            int phaseIndex,
            System.Action onClosedCallback,
            PolyAndOlly.Lobby.InputSourceType? initialSource = null,
            Gamepad initialPad = null,
            System.Action onBackToDialog = null,
            int initialPageIndex = 0)
        {
            if (initialSource.HasValue)
            {
                PolyAndOlly.UI.ActiveInputDeviceTracker.ReportInputSource(initialSource.Value, initialPad);
            }
            _activeConfig = config;
            _onClosedCallback = onClosedCallback;
            _onBackToDialogCallback = onBackToDialog;
            _phaseForcedTab = Mathf.Clamp(phaseIndex, 0, 3);
            _currentPageIndex = (config != null && config.jumlahHalaman > 0)
                ? Mathf.Clamp(initialPageIndex, 0, config.jumlahHalaman - 1)
                : 0;
            _openTimestamp = Time.unscaledTime;
            PolyAndOlly.Lobby.PlayerActionMapping.NotifyUIInteractionConsumed(0.20f);

            if (config != null)
            {
                config.SyncPageCount();
                StudyJournalManager.RegisterMaterial(config);
                if (config.masukKeJurnal)
                {
                    StudyJournalManager.UnlockMaterial(config.idMateri);
                }
            }

            Open();

            if (_activeConfig != null)
            {
                if (tab1Button != null) tab1Button.gameObject.SetActive(false);
                if (tab2Button != null) tab2Button.gameObject.SetActive(false);
                if (tab3Button != null) tab3Button.gameObject.SetActive(false);

                RefreshConfigDisplay();
            }
        }

        public void OpenForPhase(int phaseIndex, System.Action onClosedCallback)
        {
            _onClosedCallback = onClosedCallback;
            _phaseForcedTab = Mathf.Clamp(phaseIndex, 0, 3);
            Open();

            if (_phaseForcedTab >= 0 && _phaseForcedTab < 3)
            {
                SwitchTab(_phaseForcedTab);
            }
            else
            {
                SwitchTab(0);
            }

            if (headerTitleText != null)
            {
                string phaseTitle = "";
                switch (_phaseForcedTab)
                {
                    case 0: phaseTitle = "MATERI FASE 1: KELUARGA LINGKARAN & KURVA LENGKUNG"; break;
                    case 1: phaseTitle = "MATERI FASE 2: KELUARGA SEGITIGA (3 SISI)"; break;
                    case 2: phaseTitle = "MATERI FASE 3: KELUARGA SEGI EMPAT (4 SISI)"; break;
                    case 3: phaseTitle = "MATERI FASE 4: CAMPURAN SELURUH BANGUN DATAR"; break;
                }
                headerTitleText.text = phaseTitle;
            }
        }

        public void Close()
        {
            if (isOpen && Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.sharedStudyBookClose?.Play();
            }
            isOpen = false;
            PolyAndOlly.Lobby.PlayerActionMapping.NotifyUIInteractionConsumed(0.25f);
            CloseImmediate();
            LockPlayersMovement(false);
            _activeConfig = null;
            _onBackToDialogCallback = null;

            if (_onClosedCallback != null)
            {
                var cb = _onClosedCallback;
                _onClosedCallback = null;
                cb.Invoke();
            }
        }

        private void TransitionBackToDialog()
        {
            if (!isOpen) return;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
            }
            isOpen = false;
            PolyAndOlly.Lobby.PlayerActionMapping.NotifyUIInteractionConsumed(0.20f);
            CloseImmediate();
            // Keep players locked seamlessly back to dialog without firing _onClosedCallback
            _activeConfig = null;
            _onClosedCallback = null;

            var backCb = _onBackToDialogCallback;
            _onBackToDialogCallback = null;
            backCb?.Invoke();
        }

        private void CloseImmediate()
        {
            TearawayBookChromeHelper.HideBookKeyCapFooter(mainPanel != null ? mainPanel.transform : transform, footerHintText);
            if (_mainPanelBg != null) _mainPanelBg.enabled = true;
            if (_cardContainerBg != null) _cardContainerBg.enabled = true;
            if (headerTitleText != null) headerTitleText.gameObject.SetActive(true);

            if (mainPanel != null)
            {
                RectTransform mRt = mainPanel.GetComponent<RectTransform>();
                if (mRt != null)
                {
                    mRt.anchorMin = _defaultPanelAnchorMin;
                    mRt.anchorMax = _defaultPanelAnchorMax;
                    mRt.offsetMin = Vector2.zero;
                    mRt.offsetMax = Vector2.zero;
                }

                Transform cardT = mainPanel.transform.Find("CardContainer");
                if (cardT != null)
                {
                    RectTransform cRt = cardT.GetComponent<RectTransform>();
                    if (cRt != null)
                    {
                        cRt.anchorMin = _defaultCardAnchorMin;
                        cRt.anchorMax = _defaultCardAnchorMax;
                        cRt.offsetMin = Vector2.zero;
                        cRt.offsetMax = Vector2.zero;
                    }
                }

                mainPanel.SetActive(false);
            }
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

            // INI REVISI DARI DOSEN, JANGAN DIUBAH!
            if (headerTitleText != null)
            {
                headerTitleText.text = (activeMode == StudyGuideMode.BangunRuang3D)
                    ? "ENSIKLOPEDIA GEOMETRI RUANG (7 BANGUN RUANG 3D)"
                    : "ENSIKLOPEDIA GEOMETRI MATEMATIKA (12 BANGUN DATAR)";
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
            if (Application.isPlaying && isOpen && Time.unscaledTime - _openTimestamp > 0.05f)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiTabFlip?.Play();
            }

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

        private void HandlePrevClicked()
        {
            if (_activeConfig != null) PrevPage();
            else PrevShape();
        }

        private void HandleNextClicked()
        {
            if (_activeConfig != null) NextPage();
            else NextShape();
        }

        private void GetConfigNavigationState(out bool hasPrevPage, out bool hasNextPage)
        {
            if (_activeConfig == null)
            {
                hasPrevPage = false;
                hasNextPage = false;
                return;
            }
            bool canSlide = _activeConfig.tombolGeserKiriKanan && _activeConfig.jumlahHalaman > 1;
            hasPrevPage = (canSlide && _currentPageIndex > 0) || (_currentPageIndex == 0 && _onBackToDialogCallback != null);
            hasNextPage = canSlide && _currentPageIndex < _activeConfig.jumlahHalaman - 1;
        }

        public void PrevPage()
        {
            if (_activeConfig == null) return;
            bool canSlide = _activeConfig.tombolGeserKiriKanan && _activeConfig.jumlahHalaman > 1;
            if (canSlide && _currentPageIndex > 0)
            {
                _currentPageIndex--;
                if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
                RefreshConfigDisplay();
                return;
            }
            if (_currentPageIndex == 0 && _onBackToDialogCallback != null)
            {
                TransitionBackToDialog();
            }
        }

        public void NextPage()
        {
            GetConfigNavigationState(out _, out bool hasNextPage);
            if (!hasNextPage) return;

            _currentPageIndex++;
            if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
            RefreshConfigDisplay();
        }

        private void RefreshConfigDisplay()
        {
            if (_activeConfig == null) return;

            if (headerTitleText != null)
            {
                headerTitleText.text = _activeConfig.judulMateri;
            }

            if (categoryHeaderText != null)
            {
                categoryHeaderText.text = _activeConfig.judulMateri;
            }

            GetConfigNavigationState(out bool hasPrevPage, out bool hasNextPage);
            if (prevShapeButton != null) prevShapeButton.gameObject.SetActive(hasPrevPage);
            if (nextShapeButton != null) nextShapeButton.gameObject.SetActive(hasNextPage);

            Sprite currentImg = null;
            if (_activeConfig.gambarHalaman != null && _currentPageIndex < _activeConfig.gambarHalaman.Count)
            {
                currentImg = _activeConfig.gambarHalaman[_currentPageIndex];
            }

            if (currentImg != null)
            {
                // Tearaway Scrapbook Book Presentation (1600x960 transparent spread + aligned interactive chrome)
                if (mainPanel != null)
                {
                    RectTransform mRt = mainPanel.GetComponent<RectTransform>();
                    if (mRt != null)
                    {
                        mRt.anchorMin = Vector2.zero;
                        mRt.anchorMax = Vector2.one;
                        mRt.offsetMin = Vector2.zero;
                        mRt.offsetMax = Vector2.zero;
                    }
                    if (_mainPanelBg == null) _mainPanelBg = mainPanel.GetComponent<Image>();
                    if (_mainPanelBg != null)
                    {
                        _mainPanelBg.enabled = true;
                        _mainPanelBg.color = TearawayBookChromeHelper.BackdropDimColor;
                    }
                }

                if (headerTitleText != null) headerTitleText.gameObject.SetActive(false);
                if (categoryHeaderText != null) categoryHeaderText.gameObject.SetActive(false);

                Transform cardT = mainPanel != null ? mainPanel.transform.Find("CardContainer") : null;
                if (cardT != null)
                {
                    RectTransform cRt = cardT.GetComponent<RectTransform>();
                    if (cRt != null)
                    {
                        cRt.anchorMin = Vector2.zero;
                        cRt.anchorMax = Vector2.one;
                        cRt.offsetMin = Vector2.zero;
                        cRt.offsetMax = Vector2.zero;
                    }
                    if (_cardContainerBg == null) _cardContainerBg = cardT.GetComponent<Image>();
                    if (_cardContainerBg != null) _cardContainerBg.enabled = false;
                    cardT.SetAsFirstSibling();
                }

                Transform stageParent = cardT != null ? cardT : (mainPanel != null ? mainPanel.transform : transform);
                RectTransform bookStage = TearawayBookChromeHelper.EnsureBookStage(
                    stageParent,
                    new Vector2(0.015f, 0.080f),
                    new Vector2(0.985f, 0.985f));

                if (pageImageDisplay == null && bookStage != null)
                {
                    var foundImg = bookStage.Find("PageImageDisplay");
                    if (foundImg == null && cardT != null) foundImg = cardT.Find("PageImageDisplay");
                    if (foundImg == null)
                    {
                        var imgGo = new GameObject("PageImageDisplay", typeof(Image));
                        imgGo.transform.SetParent(bookStage, false);
                        foundImg = imgGo.transform;
                    }
                    pageImageDisplay = foundImg.GetComponent<Image>();
                }

                if (pageImageDisplay != null)
                {
                    pageImageDisplay.gameObject.SetActive(true);
                    pageImageDisplay.sprite = currentImg;
                    TearawayBookChromeHelper.AttachSpreadImage(pageImageDisplay, bookStage);
                }

                if (paginationText == null && bookStage != null)
                {
                    var pgGo = new GameObject("PaginationText", typeof(RectTransform), typeof(TextMeshProUGUI));
                    pgGo.transform.SetParent(bookStage, false);
                    paginationText = pgGo.GetComponent<TextMeshProUGUI>();
                    if (headerTitleText != null && headerTitleText.font != null) paginationText.font = headerTitleText.font;
                }

                if (paginationText != null)
                {
                    paginationText.text = $"{_currentPageIndex + 1} / {_activeConfig.jumlahHalaman}";
                    TearawayBookChromeHelper.EnsurePageCounterPill(bookStage, paginationText);
                }

                if (prevShapeButton == null && bookStage != null)
                {
                    var prevGo = new GameObject("PrevPageButton", typeof(RectTransform), typeof(Image), typeof(Button));
                    prevGo.transform.SetParent(bookStage, false);
                    prevShapeButton = prevGo.GetComponent<Button>();
                    prevShapeButton.onClick.AddListener(HandlePrevClicked);
                }

                if (prevShapeButton != null)
                {
                    TearawayBookChromeHelper.ApplyChromeButton(
                        prevShapeButton,
                        TearawayBookChromeHelper.PrevOrangeSprite,
                        bookStage,
                        TearawayBookChromeHelper.PrevAnchorMin,
                        TearawayBookChromeHelper.PrevAnchorMax);
                    prevShapeButton.gameObject.SetActive(hasPrevPage);
                }

                if (nextShapeButton == null && bookStage != null)
                {
                    var nextGo = new GameObject("NextPageButton", typeof(RectTransform), typeof(Image), typeof(Button));
                    nextGo.transform.SetParent(bookStage, false);
                    nextShapeButton = nextGo.GetComponent<Button>();
                    nextShapeButton.onClick.AddListener(HandleNextClicked);
                }

                if (nextShapeButton != null)
                {
                    TearawayBookChromeHelper.ApplyChromeButton(
                        nextShapeButton,
                        TearawayBookChromeHelper.NextOrangeSprite,
                        bookStage,
                        TearawayBookChromeHelper.NextAnchorMin,
                        TearawayBookChromeHelper.NextAnchorMax);
                    nextShapeButton.gameObject.SetActive(hasNextPage);
                }

                if (closeButton == null && bookStage != null)
                {
                    var clGo = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
                    clGo.transform.SetParent(bookStage, false);
                    closeButton = clGo.GetComponent<Button>();
                    closeButton.onClick.AddListener(Close);
                }

                if (closeButton != null)
                {
                    TearawayBookChromeHelper.ApplyChromeButton(
                        closeButton,
                        TearawayBookChromeHelper.CloseRibbonSprite,
                        bookStage,
                        TearawayBookChromeHelper.CloseAnchorMin,
                        TearawayBookChromeHelper.CloseAnchorMax);
                    closeButton.gameObject.SetActive(true);
                }

                if (footerHintText == null && mainPanel != null)
                {
                    var fhGo = new GameObject("FooterHintText", typeof(RectTransform), typeof(TextMeshProUGUI));
                    fhGo.transform.SetParent(mainPanel.transform, false);
                    footerHintText = fhGo.GetComponent<TextMeshProUGUI>();
                    if (headerTitleText != null && headerTitleText.font != null) footerHintText.font = headerTitleText.font;
                }

                if (footerHintText != null && mainPanel != null)
                {
                    TearawayBookChromeHelper.EnsureFooterHintStrip(
                        mainPanel.transform,
                        footerHintText,
                        new Vector2(0.24f, 0.014f),
                        new Vector2(0.76f, 0.064f));
                }

                if (textContentContainer != null)
                {
                    textContentContainer.SetActive(false);
                }
                else
                {
                    if (shapeTitleText != null) shapeTitleText.gameObject.SetActive(false);
                    if (shapeSubtitleText != null) shapeSubtitleText.gameObject.SetActive(false);
                    if (shapePropertiesText != null) shapePropertiesText.gameObject.SetActive(false);
                    if (shapeFormulaText != null) shapeFormulaText.gameObject.SetActive(false);
                }
            }
            else
            {
                if (paginationText != null)
                {
                    paginationText.text = $"Halaman {_currentPageIndex + 1} / {_activeConfig.jumlahHalaman}";
                }
                if (pageImageDisplay != null) pageImageDisplay.gameObject.SetActive(false);
                if (textContentContainer != null) textContentContainer.SetActive(true);
                if (shapeTitleText != null)
                {
                    shapeTitleText.gameObject.SetActive(true);
                    shapeTitleText.text = _activeConfig.judulMateri;
                }
                if (shapePropertiesText != null)
                {
                    shapePropertiesText.gameObject.SetActive(true);

                    string phaseDetails = "";
                    switch (_phaseForcedTab)
                    {
                        case 0:
                            phaseDetails = "<b>GEOMETRI FASE 1: KELUARGA LINGKARAN & KURVA</b>\n\n" +
                                           "• <b>Lingkaran, Elips & Oval:</b> Bangun datar lengkung tertutup tanpa sudut dan tanpa rusuk lurus.\n" +
                                           "• <b>Rumus Luas Lingkaran:</b> <color=#00F5FF>L = π × r²</color>   |   <b>Keliling:</b> <color=#00F5FF>K = 2 × π × r</color>\n" +
                                           "• Memiliki simetri lipat dan simetri putar tak terhingga.\n\n" +
                                           "<color=#FFE600><i>(Opsional: Masukkan Sprite gambar pada slot Halaman " + (_currentPageIndex + 1) + " di Inspector)</i></color>";
                            break;
                        // INI REVISI DARI DOSEN, JANGAN DIUBAH! (Segitiga Sembarang & Layang-Layang dihapus sesuai revisi dosen)
                        case 1:
                            phaseDetails = "<b>GEOMETRI FASE 2: KELUARGA SEGITIGA (3 SISI)</b>\n\n" +
                                           "• <b>Sama Kaki, Sama Sisi, Siku-Siku, Tumpul:</b> Bangun datar bersisi 3.\n" +
                                           "• <b>Total Sudut:</b> Selalu berjumlah tepat <color=#00F5FF>180°</color>.\n" +
                                           "• <b>Rumus Luas:</b> <color=#00F5FF>L = ½ × alas × tinggi</color>   |   <b>Pythagoras:</b> <color=#00F5FF>a² + b² = c²</color>\n\n" +
                                           "<color=#FFE600><i>(Opsional: Masukkan Sprite gambar pada slot Halaman " + (_currentPageIndex + 1) + " di Inspector)</i></color>";
                            break;
                        case 2:
                            phaseDetails = "<b>GEOMETRI FASE 3: KELUARGA SEGI EMPAT (4 SISI)</b>\n\n" +
                                           "• <b>Persegi, Persegi Panjang, Jajar Genjang, Belah Ketupat, Trapesium.</b>\n" +
                                           "• <b>Total Sudut:</b> Selalu berjumlah tepat <color=#00F5FF>360°</color>.\n" +
                                           "• <b>Rumus Luas:</b> Persegi = <color=#00F5FF>s²</color>   |   Persegi Panjang = <color=#00F5FF>p × l</color>   |   Trapesium = <color=#00F5FF>½(a+b)t</color>\n\n" +
                                           "<color=#FFE600><i>(Opsional: Masukkan Sprite gambar pada slot Halaman " + (_currentPageIndex + 1) + " di Inspector)</i></color>";
                            break;
                        default:
                            phaseDetails = "<b>GEOMETRI FASE 4: SELURUH BANGUN DATAR</b>\n\n" +
                                           "• Hafalkan dan identifikasi seluruh kombinasi bentuk bangun datar 2D yang telah dipelajari.\n" +
                                           "• Waspadai ubin kaca yang rapuh dan gunakan petunjuk nama bentuk untuk melangkah!\n\n" +
                                           "<color=#FFE600><i>(Opsional: Masukkan Sprite gambar pada slot Halaman " + (_currentPageIndex + 1) + " di Inspector)</i></color>";
                            break;
                    }

                    shapePropertiesText.text = $"<b>[Halaman {_currentPageIndex + 1} dari {_activeConfig.jumlahHalaman}]</b>\n\n{phaseDetails}";
                }
            }

            UpdateControlHints();
        }

        public void PrevShape()
        {
            int count = (activeMode == StudyGuideMode.BangunRuang3D) ? currentTabShapes3D.Count : currentTabShapes2D.Count;
            if (count == 0) return;
            currentShapeIndexInTab = (currentShapeIndexInTab - 1 + count) % count;
            if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
            RefreshShapeDisplay();
        }

        public void NextShape()
        {
            int count = (activeMode == StudyGuideMode.BangunRuang3D) ? currentTabShapes3D.Count : currentTabShapes2D.Count;
            if (count == 0) return;
            currentShapeIndexInTab = (currentShapeIndexInTab + 1) % count;
            if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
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
            if (_activeConfig != null && mainPanel != null)
            {
                GetConfigNavigationState(out bool hasPrevPage, out bool hasNextPage);
                PolyAndOlly.Lobby.PlayerActionMapping.GetPageNavigationLabels(_activeSource, out string prevKey, out string nextKey, out _);

                _footerActions.Clear();
                if (hasPrevPage)
                {
                    string prevLabel = (_onBackToDialogCallback != null && _currentPageIndex == 0) ? "Dialog" : "Kiri";
                    _footerActions.Add(new TearawayBookChromeHelper.BookFooterActionSpec(prevKey, prevLabel, PolyAndOlly.UI.PromptColorVariant.Orange, PrevPage));
                }
                if (hasNextPage)
                {
                    _footerActions.Add(new TearawayBookChromeHelper.BookFooterActionSpec(nextKey, "Kanan", PolyAndOlly.UI.PromptColorVariant.Cobalt, NextPage));
                }
                _footerActions.Add(new TearawayBookChromeHelper.BookFooterActionSpec(isGamepadActive ? "B" : "Q", "Tutup", PolyAndOlly.UI.PromptColorVariant.Crimson, Close));

                TearawayBookChromeHelper.EnsureBookKeyCapFooter(
                    mainPanel.transform,
                    footerHintText,
                    new Vector2(0.14f, 0.012f),
                    new Vector2(0.86f, 0.072f),
                    _footerActions);
            }
            else if (mainPanel != null || footerHintText != null)
            {
                TearawayBookChromeHelper.HideBookKeyCapFooter(mainPanel != null ? mainPanel.transform : transform, footerHintText);
                if (footerHintText != null)
                {
                    if (isGamepadActive)
                    {
                        footerHintText.text = "[D-Pad]: Ganti Bentuk   |   [LB / RB]: Ganti Kategori   |   (B) Tutup";
                    }
                    else if (_activeSource == PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2)
                    {
                        footerHintText.text = "[Panah Kiri / Kanan]: Ganti Bentuk   |   [Q]: Tutup";
                    }
                    else
                    {
                        footerHintText.text = "[A / D]: Ganti Bentuk   |   [Q]: Tutup";
                    }
                }
            }

            if (closeButtonLabel != null && closeButtonLabel.gameObject.activeSelf)
            {
                closeButtonLabel.text = isGamepadActive ? "<b>[B] Tutup</b>" : "<b>[Q] Tutup</b>";
            }
        }
    }
}
