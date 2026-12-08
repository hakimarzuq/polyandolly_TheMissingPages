using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Chapter1.StudyMonument;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Sub-panel UI Jurnal Pembelajaran di dalam Pause Menu.
    /// Menampilkan seluruh materi bergambar yang telah dipelajari pemain.
    /// Pemain dapat memilih materi dan menggeser halaman gambar materi menggunakan:
    /// - Keyboard A / D atau Panah Kiri / Kanan
    /// - Gamepad D-Pad Kiri / Kanan
    /// - Tombol Geser < > pada layar
    /// </summary>
    public class JournalPanelUI : MonoBehaviour
    {
        [Header("Header & Containers")]
        [SerializeField] private TMP_Text journalTitleText;
        [SerializeField] private Transform materialTabsContainer;
        [SerializeField] private GameObject contentCardRoot;
        [SerializeField] private GameObject emptyMessageRoot;
        [SerializeField] private TMP_Text emptyMessageText;

        [Header("Material Content Displays")]
        [SerializeField] private TMP_Text activeMaterialTitleText;
        [SerializeField] private Image pageImageDisplay;
        [SerializeField] private TMP_Text pageFallbackText;
        [SerializeField] private TMP_Text pageIndicatorText;
        [SerializeField] private Button prevPageButton;
        [SerializeField] private Button nextPageButton;

        [Header("Back Button & Footer")]
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text backButtonLabel;
        [SerializeField] private TMP_Text footerHintText;

        private List<StudyMaterialConfig> _unlockedMaterials = new List<StudyMaterialConfig>();
        private int _selectedMaterialIndex = 0;
        private int _currentPageIndex = 0;
        private Action _onBackCallback;
        private bool _isOpen = false;
        private bool _isGamepadActive = false;
        private InputSourceType _activeSource = InputSourceType.KeyboardProfile1;
        private bool _stickHorizEngaged = false;
        private float _stickHorizRepeatTimer = 0f;
        private int _openedFrame = -1;
        private readonly List<TearawayBookChromeHelper.BookFooterActionSpec> _footerActions = new List<TearawayBookChromeHelper.BookFooterActionSpec>();

        public event Action OnBackRequested;

        private void Awake()
        {
            EnsureFullscreenFitLayout();
            if (prevPageButton != null) prevPageButton.onClick.AddListener(PrevPage);
            if (nextPageButton != null) nextPageButton.onClick.AddListener(NextPage);
            if (backButton != null)
            {
                backButton.onClick.AddListener(CloseJournal);
                if (backButtonLabel == null) backButtonLabel = backButton.GetComponentInChildren<TMP_Text>();
            }
        }

        private void OnEnable()
        {
            bool wasClosed = !_isOpen;
            _isOpen = true;
            _openedFrame = Time.frameCount;
            _stickHorizEngaged = false;
            _stickHorizRepeatTimer = 0f;
            SyncSourceFromTracker();
            if (wasClosed && Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiJournalOpen?.Play();
            }
            EnsureFullscreenFitLayout();
            RefreshJournal();
        }

        private void OnDisable()
        {
            _isOpen = false;
        }

        private void Update()
        {
            if (!_isOpen) return;

            PollInput();
        }

        public void OpenJournal(Action onBack)
        {
            OpenJournal(onBack, null, null);
        }

        public void OpenJournal(Action onBack, InputSourceType? initialSource, Gamepad initialPad = null)
        {
            if (initialSource.HasValue)
            {
                ActiveInputDeviceTracker.ReportInputSource(initialSource.Value, initialPad);
            }
            bool alreadyOpen = _isOpen;
            _onBackCallback = onBack;
            _openedFrame = Time.frameCount;
            _stickHorizEngaged = false;
            _stickHorizRepeatTimer = 0f;
            SyncSourceFromTracker();
            gameObject.SetActive(true);
            if (alreadyOpen && Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiJournalOpen?.Play();
            }
            EnsureFullscreenFitLayout();
            RefreshJournal();
        }

        private void SyncSourceFromTracker()
        {
            _isGamepadActive = ActiveInputDeviceTracker.IsGamepadActive();
            if (_isGamepadActive)
            {
                _activeSource = InputSourceType.GamepadDevice;
            }
            else
            {
                _activeSource = (ActiveInputDeviceTracker.LastActiveSource == InputSourceType.KeyboardProfile2)
                    ? InputSourceType.KeyboardProfile2
                    : InputSourceType.KeyboardProfile1;
            }
        }

        public void CloseJournal()
        {
            if (_isOpen && Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiJournalClose?.Play();
            }
            _isOpen = false;
            gameObject.SetActive(false);
            _onBackCallback?.Invoke();
            OnBackRequested?.Invoke();
        }

        public void RefreshJournal()
        {
            _unlockedMaterials = StudyJournalManager.GetUnlockedMaterials();
            if (_unlockedMaterials != null && _unlockedMaterials.Count > 1)
            {
                _unlockedMaterials.Sort((a, b) => string.Compare(a?.idMateri ?? "", b?.idMateri ?? "", StringComparison.Ordinal));
            }

            if (_unlockedMaterials == null || _unlockedMaterials.Count == 0)
            {
                if (contentCardRoot != null) contentCardRoot.SetActive(false);
                if (emptyMessageRoot != null)
                {
                    emptyMessageRoot.SetActive(true);
                    if (emptyMessageText != null)
                    {
                        emptyMessageText.text = "Belum ada materi yang dipelajari.\nSelesaikan checkpoint atau bicara dengan pemandu untuk mengumpulkan materi di jurnal.";
                        bool hasBookShell = emptyMessageRoot.transform.Find("EmptyBookShell") != null;
                        emptyMessageText.color = hasBookShell ? new Color(0.18f, 0.12f, 0.08f, 1f) : TearawayBookChromeHelper.InkCreamWhite;
                    }
                }
                if (materialTabsContainer != null) materialTabsContainer.gameObject.SetActive(false);
                if (pageIndicatorText != null)
                {
                    pageIndicatorText.text = "";
                    if (pageIndicatorText.transform.parent != null && pageIndicatorText.transform.parent.name == "TearawayPagePill")
                    {
                        pageIndicatorText.transform.parent.gameObject.SetActive(false);
                    }
                }
                // Keep close button accessible on top-right even when journal is empty
                if (backButton != null)
                {
                    Transform boxT = transform.Find("JournalBox") ?? transform;
                    backButton.transform.SetParent(boxT, false);
                    backButton.transform.SetAsLastSibling();
                    backButton.gameObject.SetActive(true);
                    RectTransform bRt = backButton.GetComponent<RectTransform>();
                    bRt.anchorMin = new Vector2(0.89f, 0.80f);
                    bRt.anchorMax = new Vector2(0.97f, 0.89f);
                    bRt.offsetMin = Vector2.zero;
                    bRt.offsetMax = Vector2.zero;
                }
                UpdateControlHints();
                return;
            }

            if (emptyMessageRoot != null) emptyMessageRoot.SetActive(false);
            if (contentCardRoot != null) contentCardRoot.SetActive(true);
            if (materialTabsContainer != null) materialTabsContainer.gameObject.SetActive(true);

            if (_selectedMaterialIndex < 0 || _selectedMaterialIndex >= _unlockedMaterials.Count)
            {
                _selectedMaterialIndex = 0;
            }
            _currentPageIndex = 0;

            EnsureFullscreenFitLayout();
            RebuildMaterialTabs();
            DisplayCurrentMaterialPage();
            UpdateControlHints();
        }

        private void RebuildMaterialTabs()
        {
            if (materialTabsContainer == null) return;

            // Bersihkan tab lama
            for (int i = materialTabsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(materialTabsContainer.GetChild(i).gameObject);
            }

            // Bangun tab kertas potong Tearaway untuk setiap materi yang terbuka
            for (int i = 0; i < _unlockedMaterials.Count; i++)
            {
                int index = i;
                var mat = _unlockedMaterials[i];

                GameObject tabGO = new GameObject($"Tab_{i}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                tabGO.transform.SetParent(materialTabsContainer, false);

                RectTransform rt = tabGO.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(210f, 44f);

                LayoutElement le = tabGO.GetComponent<LayoutElement>();
                le.preferredWidth = 210f;
                le.flexibleWidth = 1f;
                le.minWidth = 110f;
                le.preferredHeight = 44f;

                Image img = tabGO.GetComponent<Image>();
                bool isSelected = (index == _selectedMaterialIndex);
                img.color = isSelected ? TearawayBookChromeHelper.TabActiveColor : TearawayBookChromeHelper.TabInactiveColor;

                Button btn = tabGO.GetComponent<Button>();
                var cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.0f, 0.97f, 0.88f, 1.0f);
                cb.pressedColor = new Color(0.88f, 0.80f, 0.68f, 1.0f);
                btn.colors = cb;
                btn.onClick.AddListener(() =>
                {
                    SelectMaterial(index);
                });

                GameObject labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGO.transform.SetParent(tabGO.transform, false);
                RectTransform lRt = labelGO.GetComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.05f, 0.08f);
                lRt.anchorMax = new Vector2(0.95f, 0.92f);
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;

                TextMeshProUGUI tmp = labelGO.GetComponent<TextMeshProUGUI>();
                tmp.text = mat.judulMateri;
                tmp.fontSize = 14f;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 10f;
                tmp.fontSizeMax = 15f;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = isSelected ? TearawayBookChromeHelper.InkDarkBrown : TearawayBookChromeHelper.InkMediumBrown;
            }
        }

        public void SelectMaterial(int index)
        {
            if (index < 0 || index >= _unlockedMaterials.Count) return;
            if (index != _selectedMaterialIndex && Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiTabFlip?.Play();
            }
            _selectedMaterialIndex = index;
            _currentPageIndex = 0;
            RebuildMaterialTabs();
            DisplayCurrentMaterialPage();
        }

        public void PrevMaterial()
        {
            if (_unlockedMaterials.Count <= 1) return;
            if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiTabFlip?.Play();
            _selectedMaterialIndex = (_selectedMaterialIndex - 1 + _unlockedMaterials.Count) % _unlockedMaterials.Count;
            _currentPageIndex = 0;
            RebuildMaterialTabs();
            DisplayCurrentMaterialPage();
        }

        public void NextMaterial()
        {
            if (_unlockedMaterials.Count <= 1) return;
            if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiTabFlip?.Play();
            _selectedMaterialIndex = (_selectedMaterialIndex + 1) % _unlockedMaterials.Count;
            _currentPageIndex = 0;
            RebuildMaterialTabs();
            DisplayCurrentMaterialPage();
        }

        public void PrevPage()
        {
            var mat = GetActiveMaterial();
            if (mat == null || mat.jumlahHalaman <= 1) return;
            if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
            _currentPageIndex = (_currentPageIndex - 1 + mat.jumlahHalaman) % mat.jumlahHalaman;
            DisplayCurrentMaterialPage();
        }

        public void NextPage()
        {
            var mat = GetActiveMaterial();
            if (mat == null || mat.jumlahHalaman <= 1) return;
            if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
            _currentPageIndex = (_currentPageIndex + 1) % mat.jumlahHalaman;
            DisplayCurrentMaterialPage();
        }

        private StudyMaterialConfig GetActiveMaterial()
        {
            if (_unlockedMaterials == null || _selectedMaterialIndex < 0 || _selectedMaterialIndex >= _unlockedMaterials.Count)
            {
                return null;
            }
            return _unlockedMaterials[_selectedMaterialIndex];
        }

        private void DisplayCurrentMaterialPage()
        {
            var mat = GetActiveMaterial();
            if (mat == null) return;

            mat.SyncPageCount();

            if (activeMaterialTitleText != null)
            {
                activeMaterialTitleText.text = mat.judulMateri;
            }

            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = $"{_currentPageIndex + 1} / {mat.jumlahHalaman}";
            }

            bool canSlide = mat.tombolGeserKiriKanan && mat.jumlahHalaman > 1;
            if (prevPageButton != null) prevPageButton.gameObject.SetActive(canSlide);
            if (nextPageButton != null) nextPageButton.gameObject.SetActive(canSlide);

            Sprite currentImg = null;
            if (mat.gambarHalaman != null && _currentPageIndex < mat.gambarHalaman.Count)
            {
                currentImg = mat.gambarHalaman[_currentPageIndex];
            }

            if (currentImg != null)
            {
                if (pageImageDisplay != null)
                {
                    pageImageDisplay.gameObject.SetActive(true);
                    pageImageDisplay.sprite = currentImg;
                    pageImageDisplay.preserveAspect = true;
                }
                if (pageFallbackText != null)
                {
                    pageFallbackText.gameObject.SetActive(false);
                }
                if (activeMaterialTitleText != null)
                {
                    // Sembunyikan judul teks jika gambar sudah aktif (gambar materi sudah memuat header lengkap)
                    activeMaterialTitleText.gameObject.SetActive(false);
                }
            }
            else
            {
                if (pageImageDisplay != null) pageImageDisplay.gameObject.SetActive(false);
                if (activeMaterialTitleText != null)
                {
                    activeMaterialTitleText.gameObject.SetActive(true);
                    activeMaterialTitleText.text = mat.judulMateri;
                }
                if (pageFallbackText != null)
                {
                    pageFallbackText.gameObject.SetActive(true);
                    pageFallbackText.text = $"<b>{mat.judulMateri}</b>\n[Halaman {_currentPageIndex + 1} dari {mat.jumlahHalaman}]\n<i>(Belum ada gambar yang dimasukkan di Inspector)</i>";
                }
            }

            UpdateControlHints();
        }

        private void PollInput()
        {
            if (Time.frameCount <= _openedFrame)
            {
                return;
            }

            Keyboard kb = Keyboard.current;

            bool liveGamepad = ActiveInputDeviceTracker.IsGamepadActive();
            InputSourceType trackerSource = ActiveInputDeviceTracker.LastActiveSource;
            if (liveGamepad != _isGamepadActive || (!liveGamepad && trackerSource != _activeSource))
            {
                SyncSourceFromTracker();
                UpdateControlHints();
            }

            // 1. Back input (Keyboard: Esc / Y, atau Gamepad: L1 / B pada gamepad mana saja)
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.yKey.wasPressedThisFrame))
            {
                ActiveInputDeviceTracker.ReportInputSource(
                    _activeSource == InputSourceType.KeyboardProfile2 ? InputSourceType.KeyboardProfile2 : InputSourceType.KeyboardProfile1,
                    null);
                CloseJournal();
                return;
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                var g = Gamepad.all[i];
                if (g != null && (g.leftShoulder.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame))
                {
                    ActiveInputDeviceTracker.ReportInputSource(InputSourceType.GamepadDevice, g);
                    CloseJournal();
                    return;
                }
            }

            // 2. Ganti Materi (Tab): Q / E atau Gamepad LT / RT / RB / D-Pad Atas-Bawah
            bool prevTabPad = false;
            bool nextTabPad = false;
            Gamepad tabPad = null;
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                var g = Gamepad.all[i];
                if (g == null) continue;
                if ((g.leftTrigger != null && g.leftTrigger.wasPressedThisFrame) || g.dpad.up.wasPressedThisFrame)
                {
                    prevTabPad = true;
                    tabPad = g;
                    break;
                }
                if ((g.rightTrigger != null && g.rightTrigger.wasPressedThisFrame) || g.dpad.down.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame)
                {
                    nextTabPad = true;
                    tabPad = g;
                    break;
                }
            }

            if (prevTabPad)
            {
                ActiveInputDeviceTracker.ReportInputSource(InputSourceType.GamepadDevice, tabPad);
                SyncSourceFromTracker();
                PrevMaterial();
                return;
            }
            if (nextTabPad)
            {
                ActiveInputDeviceTracker.ReportInputSource(InputSourceType.GamepadDevice, tabPad);
                SyncSourceFromTracker();
                NextMaterial();
                return;
            }
            if (kb != null && kb.qKey.wasPressedThisFrame)
            {
                ActiveInputDeviceTracker.ReportInputSource(InputSourceType.KeyboardProfile1, null);
                SyncSourceFromTracker();
                PrevMaterial();
                return;
            }
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                ActiveInputDeviceTracker.ReportInputSource(InputSourceType.KeyboardProfile1, null);
                SyncSourceFromTracker();
                NextMaterial();
                return;
            }

            // 3. Geser Halaman Kiri / Kanan dinamis (A/D, Panah, D-Pad, dan Left Stick)
            var mat = GetActiveMaterial();
            if (mat != null && mat.tombolGeserKiriKanan && mat.jumlahHalaman > 1)
            {
                int horizDir = PlayerActionMapping.PollHorizontalNavigation(
                    ref _stickHorizEngaged,
                    ref _stickHorizRepeatTimer,
                    out InputSourceType? navSrc,
                    out Gamepad navPad);

                if (horizDir != 0)
                {
                    if (navSrc.HasValue)
                    {
                        _activeSource = navSrc.Value;
                        _isGamepadActive = (navSrc.Value == InputSourceType.GamepadDevice);
                        ActiveInputDeviceTracker.ReportInputSource(navSrc.Value, navPad);
                    }
                    if (horizDir < 0) PrevPage();
                    else NextPage();
                }
            }
        }

        private void UpdateControlHints()
        {
            Transform boxT = transform.Find("JournalBox") ?? (materialTabsContainer != null ? materialTabsContainer.parent : transform);
            var mat = GetActiveMaterial();
            bool canSlide = mat != null && mat.tombolGeserKiriKanan && mat.jumlahHalaman > 1;
            bool hasMultiMaterials = _unlockedMaterials != null && _unlockedMaterials.Count > 1;

            PlayerActionMapping.GetPageNavigationLabels(_activeSource, out string prevKey, out string nextKey, out _);

            _footerActions.Clear();
            if (canSlide)
            {
                _footerActions.Add(new TearawayBookChromeHelper.BookFooterActionSpec(prevKey, "Kiri", PromptColorVariant.Orange, PrevPage));
                _footerActions.Add(new TearawayBookChromeHelper.BookFooterActionSpec(nextKey, "Kanan", PromptColorVariant.Cobalt, NextPage));
            }
            if (hasMultiMaterials)
            {
                _footerActions.Add(new TearawayBookChromeHelper.BookFooterActionSpec(_isGamepadActive ? "LT / RT" : "Q / E", "Materi", PromptColorVariant.Orange, NextMaterial));
            }
            _footerActions.Add(new TearawayBookChromeHelper.BookFooterActionSpec(_isGamepadActive ? "L1 / B" : "Esc", "Tutup", PromptColorVariant.Crimson, CloseJournal));

            if (boxT != null)
            {
                TearawayBookChromeHelper.EnsureBookKeyCapFooter(
                    boxT,
                    footerHintText,
                    new Vector2(0.10f, 0.010f),
                    new Vector2(0.90f, 0.068f),
                    _footerActions);
            }

            if (backButtonLabel != null && backButtonLabel.gameObject.activeSelf)
            {
                backButtonLabel.text = _isGamepadActive ? "<b>[L1] TUTUP</b>" : "<b>[Esc] TUTUP</b>";
            }
        }

        public void EnsureFullscreenFitLayout()
        {
            // 1. JournalBox: 100% Fullscreen Tearaway Warm Backdrop
            Transform boxT = transform.Find("JournalBox");
            if (boxT == null && materialTabsContainer != null) boxT = materialTabsContainer.parent;
            if (boxT != null)
            {
                RectTransform boxRt = boxT.GetComponent<RectTransform>();
                if (boxRt != null)
                {
                    boxRt.anchorMin = Vector2.zero;
                    boxRt.anchorMax = Vector2.one;
                    boxRt.offsetMin = Vector2.zero;
                    boxRt.offsetMax = Vector2.zero;
                    boxRt.pivot = new Vector2(0.5f, 0.5f);
                }
                Image boxImg = boxT.GetComponent<Image>();
                if (boxImg != null)
                {
                    boxImg.color = TearawayBookChromeHelper.JournalBackdropColor;
                }

                // Warm stitched-leather top header bar behind Title & Tabs
                Transform headerBgT = boxT.Find("TearawayHeaderBar");
                if (headerBgT == null)
                {
                    var hdrGo = new GameObject("TearawayHeaderBar", typeof(RectTransform), typeof(Image));
                    hdrGo.transform.SetParent(boxT, false);
                    headerBgT = hdrGo.transform;
                }
                headerBgT.SetAsFirstSibling();
                var hRt = headerBgT.GetComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0f, 0.915f);
                hRt.anchorMax = new Vector2(1f, 1f);
                hRt.offsetMin = Vector2.zero;
                hRt.offsetMax = Vector2.zero;
                var hImg = headerBgT.GetComponent<Image>();
                hImg.color = TearawayBookChromeHelper.HeaderLeatherColor;
                hImg.raycastTarget = false;
            }

            // 2. JournalTitle: Top-Left on warm leather header
            if (journalTitleText != null)
            {
                RectTransform tRt = journalTitleText.rectTransform;
                tRt.anchorMin = new Vector2(0.02f, 0.922f);
                tRt.anchorMax = new Vector2(0.28f, 0.992f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                journalTitleText.fontSize = 22f;
                journalTitleText.enableAutoSizing = true;
                journalTitleText.fontSizeMin = 15f;
                journalTitleText.fontSizeMax = 24f;
                journalTitleText.color = TearawayBookChromeHelper.AccentGoldText;
                journalTitleText.alignment = TextAlignmentOptions.MidlineLeft;
            }

            // 3. MaterialTabsContainer: Top-Right cut-paper tabs
            if (materialTabsContainer != null)
            {
                RectTransform tabsRt = materialTabsContainer.GetComponent<RectTransform>();
                if (tabsRt != null)
                {
                    tabsRt.anchorMin = new Vector2(0.29f, 0.924f);
                    tabsRt.anchorMax = new Vector2(0.985f, 0.988f);
                    tabsRt.offsetMin = Vector2.zero;
                    tabsRt.offsetMax = Vector2.zero;
                }
                var hlg = materialTabsContainer.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.childAlignment = TextAnchor.MiddleRight;
                    hlg.spacing = 8f;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = false;
                    hlg.childForceExpandHeight = true;
                }
            }

            // 4. ContentCardRoot: Transparent stage host between header and footer
            if (contentCardRoot != null)
            {
                RectTransform cardRt = contentCardRoot.GetComponent<RectTransform>();
                if (cardRt != null)
                {
                    cardRt.anchorMin = new Vector2(0f, 0.070f);
                    cardRt.anchorMax = new Vector2(1f, 0.912f);
                    cardRt.offsetMin = Vector2.zero;
                    cardRt.offsetMax = Vector2.zero;
                }
                Image cardImg = contentCardRoot.GetComponent<Image>();
                if (cardImg != null)
                {
                    cardImg.color = new Color(0f, 0f, 0f, 0f);
                    cardImg.raycastTarget = false;
                }
            }

            // 5. Tearaway 5:3 BookStage + aligned spread + chrome controls
            Transform stageHost = contentCardRoot != null ? contentCardRoot.transform : (boxT != null ? boxT : transform);
            RectTransform bookStage = TearawayBookChromeHelper.EnsureBookStage(
                stageHost,
                new Vector2(0.015f, 0.005f),
                new Vector2(0.985f, 0.995f));

            if (pageImageDisplay != null)
            {
                TearawayBookChromeHelper.AttachSpreadImage(pageImageDisplay, bookStage);
            }

            if (pageIndicatorText != null)
            {
                TearawayBookChromeHelper.EnsurePageCounterPill(bookStage, pageIndicatorText);
            }

            if (prevPageButton != null)
            {
                TearawayBookChromeHelper.ApplyChromeButton(
                    prevPageButton,
                    TearawayBookChromeHelper.PrevOrangeSprite,
                    bookStage,
                    TearawayBookChromeHelper.PrevAnchorMin,
                    TearawayBookChromeHelper.PrevAnchorMax);
            }

            if (nextPageButton != null)
            {
                TearawayBookChromeHelper.ApplyChromeButton(
                    nextPageButton,
                    TearawayBookChromeHelper.NextOrangeSprite,
                    bookStage,
                    TearawayBookChromeHelper.NextAnchorMin,
                    TearawayBookChromeHelper.NextAnchorMax);
            }

            if (backButton != null)
            {
                TearawayBookChromeHelper.ApplyChromeButton(
                    backButton,
                    TearawayBookChromeHelper.CloseRibbonSprite,
                    bookStage,
                    TearawayBookChromeHelper.CloseAnchorMin,
                    TearawayBookChromeHelper.CloseAnchorMax);
            }

            // 6. Bottom Tearaway Control Hint Strip
            if (footerHintText != null && boxT != null)
            {
                TearawayBookChromeHelper.EnsureFooterHintStrip(
                    boxT,
                    footerHintText,
                    new Vector2(0.18f, 0.012f),
                    new Vector2(0.82f, 0.062f));
            }
        }
    }
}
