using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using Chapter1.StudyMonument;

namespace PolyAndOlly.UI
{
    [Serializable]
    public class TutorialPage
    {
        public string pageTitle;
        [TextArea(3, 8)]
        public string pageContent;

        public TutorialPage(string title, string content)
        {
            pageTitle = title;
            pageContent = content;
        }
    }

    /// <summary>
    /// Master UI dialog layar penuh yang responsif untuk menampilkan panduan & tutorial cara bermain dari NPC.
    /// Dilengkapi dengan auto-glyph prompt tombol dinamis (X di Gamepad, E/F di Keyboard) yang menyesuaikan perangkat.
    /// </summary>
    public class TutorialGuideUI : MonoBehaviour
    {
        private static TutorialGuideUI _instance;
        public static TutorialGuideUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<TutorialGuideUI>();
                    if (_instance == null)
                    {
                        var go = new GameObject("TutorialGuideUI_Canvas");
                        _instance = go.AddComponent<TutorialGuideUI>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        [Header("Runtime State")]
        [SerializeField] private bool isOpen = false;
        private List<TutorialPage> _currentPages = new List<TutorialPage>();
        private int _currentPageIndex = 0;
        private string _npcTitle = "PANDUAN CARA BERMAIN";
        private BasePlayerController _triggeringPlayer;
        private InputSourceType _activeSource = InputSourceType.KeyboardProfile1;
        private Gamepad _activePad = null;
        private Action _onClosedCallback;
        private bool _hasNextMateri = false;
        private Action _onProceedToMateriCallback;
        private float _openTime = 0f;
        private bool _stickHorizEngaged = false;
        private float _stickHorizRepeatTimer = 0f;
        private InputSourceType _lastRenderedSource = (InputSourceType)(-1);
        private int _lastRenderedPage = -1;
        private int _lastRenderedTotal = -1;
        private bool _lastRenderedHasNextMateri = false;

        // UI Element References
        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private GameObject _panelRoot;
        private TMP_Text _npcTitleText;
        private TMP_Text _pageTitleText;
        private TMP_Text _pageContentText;
        private TMP_Text _pageIndicatorText;
        private TMP_Text _promptFooterText;
        private RectTransform _namePillRect;
        private RectTransform _prevPillRect;
        private RectTransform _promptPillRect;
        private RectTransform _closeHintPillRect;
        private KeyCapTagRefs _prevKeyCapRefs;
        private KeyCapTagRefs _footerKeyCapRefs;
        private KeyCapTagRefs _closeHintKeyCapRefs;
        private RectTransform _dividerRect;
        private RectTransform _contentRect;
        private Button _closeButton;
        private Button _closeHintButton;
        private Button _prevButton;
        private Button _nextButton;

        public static bool IsOpen => _instance != null && _instance.isOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStaticState()
        {
            if (_instance != null)
            {
                _instance.isOpen = false;
                _instance._hasNextMateri = false;
                _instance._onClosedCallback = null;
                _instance._onProceedToMateriCallback = null;
            }
            _instance = null;
        }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureUIHierarchy();
        }

        private void Update()
        {
            if (!isOpen) return;

            // Sinkronisasi pasif jika gamepad terputus di tengah dialog
            if (_activeSource == InputSourceType.GamepadDevice && !ActiveInputDeviceTracker.HasConnectedGamepad)
            {
                SetActiveSource(InputSourceType.KeyboardProfile1, null);
            }

            // Update footer & icon dinamis sesuai perangkat aktif terkini
            UpdatePromptFooter();

            // Hindari input instan pada frame pembukaan
            if (Time.unscaledTime - _openTime < 0.25f) return;

            // 1. Input Tutup (Esc di Keyboard atau B/Circle di Gamepad mana saja)
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                InputSourceType kbSrc = (_activeSource == InputSourceType.KeyboardProfile2)
                    ? InputSourceType.KeyboardProfile2
                    : InputSourceType.KeyboardProfile1;
                SetActiveSource(kbSrc, null);
                Close();
                return;
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad g = Gamepad.all[i];
                if (g != null && g.buttonEast.wasPressedThisFrame)
                {
                    SetActiveSource(InputSourceType.GamepadDevice, g);
                    Close();
                    return;
                }
            }

            // 2. Navigasi Kanan / Kiri dinamis & selaras (A-D / Panah Kiri-Kanan / D-Pad / L-Stick)
            int horizDir = PlayerActionMapping.PollHorizontalNavigation(
                ref _stickHorizEngaged,
                ref _stickHorizRepeatTimer,
                out InputSourceType? navSrc,
                out Gamepad navPad);

            if (horizDir != 0)
            {
                if (navSrc.HasValue)
                {
                    SetActiveSource(navSrc.Value, navPad);
                }
                if (horizDir < 0)
                {
                    PrevPage();
                }
                else
                {
                    NextPageOrClose();
                }
                return;
            }
        }

        private void SetActiveSource(InputSourceType source, Gamepad pad)
        {
            if (source == InputSourceType.GamepadDevice && pad == null)
            {
                pad = ActiveInputDeviceTracker.LastActiveGamepad;
            }
            bool changed = (_activeSource != source) || (_activePad != pad);
            _activeSource = source;
            _activePad = (source == InputSourceType.GamepadDevice) ? pad : null;
            ActiveInputDeviceTracker.ReportInputSource(_activeSource, _activePad);

            if (changed && isOpen)
            {
                RenderCurrentPage();
            }
        }

        /// <summary>
        /// Membuka UI panduan dengan daftar halaman dari NPC tertentu serta perangkat penekan pertama.
        /// </summary>
        public void Open(
            string title,
            List<TutorialPage> pages,
            BasePlayerController triggeringPlayer = null,
            Action onClosed = null,
            InputSourceType? initialSource = null,
            Gamepad initialPad = null,
            bool startAtLastPage = false,
            bool hasNextMateri = false,
            Action onProceedToMateri = null)
        {
            if (isOpen) return;
            EnsureUIHierarchy();

            string rawTitle = string.IsNullOrEmpty(title) ? "PANDUAN CARA BERMAIN" : title;
            _npcTitle = TearawayHudThemeHelper.SanitizeSupportedDisplayText(rawTitle);
            if (string.IsNullOrEmpty(_npcTitle)) _npcTitle = "PANDUAN CARA BERMAIN";
            _currentPages = (pages != null && pages.Count > 0)
                ? pages
                : new List<TutorialPage> { new TutorialPage("Info", "Tidak ada petunjuk tersedia.") };
            _currentPageIndex = startAtLastPage ? (_currentPages.Count - 1) : 0;
            _triggeringPlayer = triggeringPlayer;
            _onClosedCallback = onClosed;
            _hasNextMateri = hasNextMateri && onProceedToMateri != null;
            _onProceedToMateriCallback = onProceedToMateri;
            _openTime = Time.unscaledTime;
            _stickHorizEngaged = false;
            _stickHorizRepeatTimer = 0f;
            _lastRenderedSource = (InputSourceType)(-1);
            _lastRenderedPage = -1;
            _lastRenderedTotal = -1;

            PlayerActionMapping.NotifyUIInteractionConsumed(0.20f);

            InputSourceType resolvedSource = initialSource ?? ActiveInputDeviceTracker.ResolveEffectiveSource(triggeringPlayer);
            Gamepad resolvedPad = initialPad;
            if (resolvedSource == InputSourceType.GamepadDevice && resolvedPad == null)
            {
                resolvedPad = (triggeringPlayer != null && triggeringPlayer.HasExplicitInputProfile)
                    ? triggeringPlayer.GetEffectiveGamepad()
                    : ActiveInputDeviceTracker.LastActiveGamepad;
            }
            _activeSource = resolvedSource;
            _activePad = (resolvedSource == InputSourceType.GamepadDevice) ? resolvedPad : null;
            ActiveInputDeviceTracker.ReportInputSource(_activeSource, _activePad);

            isOpen = true;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiDialogOpen?.Play();
            }
            if (_canvas != null) _canvas.enabled = true;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }

            LockAllPlayersMovement(true);
            RenderCurrentPage();
        }

        /// <summary>
        /// Menutup dialog panduan dan mengembalikan kontrol pergerakan pemain.
        /// </summary>
        public void Close()
        {
            if (!isOpen) return;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiDialogClose?.Play();
            }
            isOpen = false;
            _hasNextMateri = false;
            _onProceedToMateriCallback = null;

            PlayerActionMapping.NotifyUIInteractionConsumed(0.25f);

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
            if (_canvas != null) _canvas.enabled = false;

            LockAllPlayersMovement(false);

            var cb = _onClosedCallback;
            _onClosedCallback = null;
            cb?.Invoke();
        }

        private void TransitionToMateri()
        {
            if (!isOpen) return;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
            }
            isOpen = false;
            PlayerActionMapping.NotifyUIInteractionConsumed(0.20f);

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
            if (_canvas != null) _canvas.enabled = false;

            // Keep players locked seamlessly across dialog -> study book transition; do NOT invoke _onClosedCallback yet
            var proceedCb = _onProceedToMateriCallback;
            _onProceedToMateriCallback = null;
            _onClosedCallback = null;
            proceedCb?.Invoke();
        }

        public void NextPageOrClose()
        {
            if (!isOpen) return;

            if (_currentPageIndex < _currentPages.Count - 1)
            {
                _currentPageIndex++;
                if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
                RenderCurrentPage();
            }
            else if (_hasNextMateri && _onProceedToMateriCallback != null)
            {
                TransitionToMateri();
            }
        }

        public void PrevPage()
        {
            if (!isOpen) return;

            if (_currentPageIndex > 0)
            {
                _currentPageIndex--;
                if (Application.isPlaying) PolyAndOlly.Audio.AudioManager.Library?.uiPageTurn?.Play();
                RenderCurrentPage();
            }
        }

        private void RenderCurrentPage()
        {
            if (_currentPages == null || _currentPages.Count == 0) return;

            var page = _currentPages[Mathf.Clamp(_currentPageIndex, 0, _currentPages.Count - 1)];

            if (_npcTitleText != null)
            {
                _npcTitleText.text = TearawayHudThemeHelper.SanitizeSupportedDisplayText(_npcTitle).ToUpper();
                if (_namePillRect != null)
                {
                    float prefW = _npcTitleText.GetPreferredValues(_npcTitleText.text, 900f, 78f).x;
                    _namePillRect.sizeDelta = new Vector2(Mathf.Clamp(prefW + 76f, 360f, 680f), 78f);
                }
            }
            bool hasSubTitle = !string.IsNullOrWhiteSpace(page.pageTitle);
            if (_pageTitleText != null)
            {
                _pageTitleText.gameObject.SetActive(hasSubTitle);
                _pageTitleText.text = hasSubTitle ? $"<b>{page.pageTitle}</b>" : string.Empty;
            }
            if (_dividerRect != null)
            {
                _dividerRect.anchorMin = new Vector2(0.055f, hasSubTitle ? 0.65f : 0.78f);
                _dividerRect.anchorMax = new Vector2(0.945f, hasSubTitle ? 0.656f : 0.786f);
            }
            if (_contentRect != null)
            {
                _contentRect.anchorMin = new Vector2(0.055f, 0.14f);
                _contentRect.anchorMax = new Vector2(0.945f, hasSubTitle ? 0.63f : 0.76f);
            }

            // Format teks dengan substitusi placeholder dinamis (sepia high-contrast di atas kertas krem)
            string content = page.pageContent;
            string interactKey = GetCurrentInteractKeyName();
            content = content.Replace("{INTERACT}", $"<color=#A33214><b>[{interactKey}]</b></color>");
            content = content.Replace("{JUMP}", "<color=#1F6B36><b>[Lompat]</b></color>");

            if (_pageContentText != null) _pageContentText.text = content;

            if (_pageIndicatorText != null)
            {
                _pageIndicatorText.text = $"<b>{_currentPageIndex + 1} / {_currentPages.Count}</b>";
            }

            UpdatePromptFooter(true);
        }

        private string GetCurrentInteractKeyName()
        {
            Gamepad pad = (_activeSource == InputSourceType.GamepadDevice)
                ? (_activePad ?? ActiveInputDeviceTracker.LastActiveGamepad)
                : null;

            string key = PlayerActionMapping.GetActionKeyName(ActionPromptType.Interact, _activeSource, pad);
            if (string.IsNullOrEmpty(key))
            {
                key = (_activeSource == InputSourceType.GamepadDevice)
                    ? "X"
                    : (_activeSource == InputSourceType.KeyboardProfile2 ? "/" : "E");
            }
            return key;
        }

        private void UpdatePromptFooter(bool force = false)
        {
            if (_promptPillRect == null) return;

            int totalPages = (_currentPages != null) ? _currentPages.Count : 1;
            if (!force
                && _lastRenderedSource == _activeSource
                && _lastRenderedPage == _currentPageIndex
                && _lastRenderedTotal == totalPages
                && _lastRenderedHasNextMateri == _hasNextMateri)
            {
                return;
            }

            _lastRenderedSource = _activeSource;
            _lastRenderedPage = _currentPageIndex;
            _lastRenderedTotal = totalPages;
            _lastRenderedHasNextMateri = _hasNextMateri;

            PlayerActionMapping.GetPageNavigationLabels(_activeSource, out string prevKey, out string nextKey, out string closeKey);

            bool isLast = (_currentPageIndex >= totalPages - 1);
            bool showRightPill = !isLast || _hasNextMateri;
            float nextWidth = 0f;
            _promptPillRect.gameObject.SetActive(showRightPill);
            if (showRightPill)
            {
                string nextLabel = isLast ? "Materi" : "Kanan";
                _footerKeyCapRefs = TearawayHudThemeHelper.EnsureKeyCapTagVisual(
                    _promptPillRect,
                    nextKey,
                    nextLabel,
                    PromptColorVariant.Cobalt,
                    56f,
                    20f,
                    20f,
                    out nextWidth,
                    "TutorialDialog/dialog_prompt_pill");

                _promptFooterText = _footerKeyCapRefs.actionText;
                _promptPillRect.sizeDelta = new Vector2(nextWidth, 56f);
                if (_nextButton != null && _footerKeyCapRefs.actionTagImage != null)
                {
                    _nextButton.targetGraphic = _footerKeyCapRefs.actionTagImage;
                }
            }

            // Tombol Kiri (Sebelumnya) berada tepat di sebelah kiri tombol Kanan saat halaman > 0
            if (_prevPillRect != null)
            {
                bool showPrev = (_currentPageIndex > 0 && totalPages > 1);
                _prevPillRect.gameObject.SetActive(showPrev);
                if (showPrev)
                {
                    _prevKeyCapRefs = TearawayHudThemeHelper.EnsureKeyCapTagVisual(
                        _prevPillRect,
                        prevKey,
                        "Kiri",
                        PromptColorVariant.Orange,
                        56f,
                        20f,
                        20f,
                        out float prevWidth,
                        "TutorialDialog/dialog_prompt_pill");
                    _prevPillRect.anchoredPosition = new Vector2(showRightPill ? -(46f + nextWidth + 14f) : -46f, 4f);
                    _prevPillRect.sizeDelta = new Vector2(prevWidth, 56f);
                    if (_prevButton != null && _prevKeyCapRefs.actionTagImage != null)
                    {
                        _prevButton.targetGraphic = _prevKeyCapRefs.actionTagImage;
                    }
                }
            }

            // Tombol Tutup dengan keycap dinamis ([B] atau [Esc])
            if (_closeHintPillRect != null)
            {
                _closeHintKeyCapRefs = TearawayHudThemeHelper.EnsureKeyCapTagVisual(
                    _closeHintPillRect,
                    closeKey,
                    "Tutup",
                    PromptColorVariant.Crimson,
                    48f,
                    18f,
                    18f,
                    out float closeW,
                    "TutorialDialog/dialog_prompt_pill");
                _closeHintPillRect.sizeDelta = new Vector2(closeW, 48f);
                if (_closeHintButton != null && _closeHintKeyCapRefs.actionTagImage != null)
                {
                    _closeHintButton.targetGraphic = _closeHintKeyCapRefs.actionTagImage;
                }
            }
        }

        private void LockAllPlayersMovement(bool locked)
        {
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null)
                {
                    players[i].IsMovementLocked = locked;
                }
            }
        }

        /// <summary>
        /// Membangun struktur Canvas, Dialog Card, dan TextMeshPro secara programmatic (Zero-Dependency Prefab).
        /// </summary>
        public void EnsureUIHierarchy()
        {
            if (_canvas != null && _panelRoot != null) return;

            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 999;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            // 1. Overlay Tearaway Dialog Bubble (Bottom-docked storybook speech card)
            if (_panelRoot == null)
            {
                Sprite spBubble = TearawayHudThemeHelper.LoadSprite("TutorialDialog/dialog_bubble_bg");
                Sprite spNamePill = TearawayHudThemeHelper.LoadSprite("TutorialDialog/dialog_name_pill");
                Sprite spPageBadge = TearawayHudThemeHelper.LoadSprite("TutorialDialog/dialog_page_badge");
                Sprite spPromptPill = TearawayHudThemeHelper.LoadSprite("TutorialDialog/dialog_prompt_pill");

                _panelRoot = new GameObject("Panel_Root");
                _panelRoot.transform.SetParent(transform, false);

                var rtRoot = _panelRoot.AddComponent<RectTransform>();
                rtRoot.anchorMin = Vector2.zero;
                rtRoot.anchorMax = Vector2.one;
                rtRoot.offsetMin = Vector2.zero;
                rtRoot.offsetMax = Vector2.zero;

                var bgImg = _panelRoot.AddComponent<Image>();
                bgImg.color = new Color(0.08f, 0.05f, 0.03f, 0.42f);

                // 2. Tearaway Cream Paper Speech Bubble (1360x380 near bottom-center)
                var card = new GameObject("Dialog_Card");
                card.transform.SetParent(_panelRoot.transform, false);

                var rtCard = card.AddComponent<RectTransform>();
                rtCard.anchorMin = new Vector2(0.5f, 0f);
                rtCard.anchorMax = new Vector2(0.5f, 0f);
                rtCard.pivot = new Vector2(0.5f, 0f);
                rtCard.anchoredPosition = new Vector2(0f, 52f);
                rtCard.sizeDelta = new Vector2(1380f, 380f);

                var cardImg = card.AddComponent<Image>();
                if (spBubble != null)
                {
                    cardImg.sprite = spBubble;
                    cardImg.color = Color.white;
                }
                else
                {
                    cardImg.color = TearawayHudThemeHelper.PaperCream;
                }

                // 3. NPC Nameplate Ribbon overlapping top-left corner of bubble
                var namePillGO = new GameObject("NPC_NamePill");
                namePillGO.transform.SetParent(card.transform, false);
                var rtNamePill = namePillGO.AddComponent<RectTransform>();
                rtNamePill.anchorMin = new Vector2(0f, 1f);
                rtNamePill.anchorMax = new Vector2(0f, 1f);
                rtNamePill.pivot = new Vector2(0f, 0.5f);
                rtNamePill.anchoredPosition = new Vector2(42f, -4f);
                rtNamePill.sizeDelta = new Vector2(440f, 78f);
                _namePillRect = rtNamePill;
                var namePillImg = namePillGO.AddComponent<Image>();
                if (spNamePill != null) { namePillImg.sprite = spNamePill; namePillImg.color = Color.white; }
                else namePillImg.color = TearawayHudThemeHelper.BlueprintNavy;

                var titleGO = new GameObject("NPC_Title_TMP");
                titleGO.transform.SetParent(namePillGO.transform, false);
                var rtTitle = titleGO.AddComponent<RectTransform>();
                rtTitle.anchorMin = Vector2.zero;
                rtTitle.anchorMax = Vector2.one;
                rtTitle.offsetMin = new Vector2(28f, 6f);
                rtTitle.offsetMax = new Vector2(-28f, -6f);
                _npcTitleText = titleGO.AddComponent<TextMeshProUGUI>();
                _npcTitleText.alignment = TextAlignmentOptions.Center;
                _npcTitleText.fontSize = 21f;
                _npcTitleText.enableAutoSizing = true;
                _npcTitleText.fontSizeMin = 14f;
                _npcTitleText.fontSizeMax = 21f;
                _npcTitleText.textWrappingMode = TextWrappingModes.NoWrap;
                _npcTitleText.fontStyle = FontStyles.Bold;
                _npcTitleText.color = TearawayHudThemeHelper.PaperCream;
                _npcTitleText.text = "PANDUAN CARA BERMAIN";

                // Close (X) Origami Stamp Button at top-right corner
                var closeBtnGO = new GameObject("Close_Button");
                closeBtnGO.transform.SetParent(card.transform, false);
                var rtClose = closeBtnGO.AddComponent<RectTransform>();
                rtClose.anchorMin = new Vector2(1f, 1f);
                rtClose.anchorMax = new Vector2(1f, 1f);
                rtClose.pivot = new Vector2(1f, 1f);
                rtClose.anchoredPosition = new Vector2(-24f, 12f);
                rtClose.sizeDelta = new Vector2(54f, 54f);
                var btnImg = closeBtnGO.AddComponent<Image>();
                TearawayHudThemeHelper.ApplySlicedSprite(btnImg, "InGameHUD/hud_keycap_crimson", TearawayHudThemeHelper.CrimsonRibbon);
                _closeButton = closeBtnGO.AddComponent<Button>();
                _closeButton.targetGraphic = btnImg;
                _closeButton.onClick.AddListener(Close);

                var xTextGO = new GameObject("X_TMP");
                xTextGO.transform.SetParent(closeBtnGO.transform, false);
                var rtX = xTextGO.AddComponent<RectTransform>();
                rtX.anchorMin = Vector2.zero;
                rtX.anchorMax = Vector2.one;
                rtX.offsetMin = Vector2.zero;
                rtX.offsetMax = new Vector2(0f, 2f);
                var xTmp = xTextGO.AddComponent<TextMeshProUGUI>();
                xTmp.alignment = TextAlignmentOptions.Center;
                xTmp.fontSize = 23f;
                xTmp.fontStyle = FontStyles.Bold;
                xTmp.text = "X";
                xTmp.color = TearawayHudThemeHelper.PaperCream;

                // 4. Page Subtitle (dark sepia warm header)
                var pageTitleGO = new GameObject("Page_Title_TMP");
                pageTitleGO.transform.SetParent(card.transform, false);
                var rtPTitle = pageTitleGO.AddComponent<RectTransform>();
                rtPTitle.anchorMin = new Vector2(0.055f, 0.68f);
                rtPTitle.anchorMax = new Vector2(0.88f, 0.84f);
                rtPTitle.offsetMin = Vector2.zero;
                rtPTitle.offsetMax = Vector2.zero;
                _pageTitleText = pageTitleGO.AddComponent<TextMeshProUGUI>();
                _pageTitleText.alignment = TextAlignmentOptions.Left;
                _pageTitleText.fontSize = 25f;
                _pageTitleText.fontStyle = FontStyles.Bold;
                _pageTitleText.color = new Color(0.55f, 0.25f, 0.08f, 1f);
                _pageTitleText.text = string.Empty;

                // 5. Divider Stitch Line
                var divider = new GameObject("Divider");
                divider.transform.SetParent(card.transform, false);
                var rtDiv = divider.AddComponent<RectTransform>();
                rtDiv.anchorMin = new Vector2(0.055f, 0.65f);
                rtDiv.anchorMax = new Vector2(0.945f, 0.656f);
                rtDiv.offsetMin = Vector2.zero;
                rtDiv.offsetMax = Vector2.zero;
                var divImg = divider.AddComponent<Image>();
                divImg.color = new Color(0.45f, 0.32f, 0.20f, 0.28f);
                _dividerRect = rtDiv;

                // 6. Content Text Area (high-contrast dark sepia ink on warm cream paper)
                var contentGO = new GameObject("Page_Content_TMP");
                contentGO.transform.SetParent(card.transform, false);
                var rtContent = contentGO.AddComponent<RectTransform>();
                rtContent.anchorMin = new Vector2(0.055f, 0.14f);
                rtContent.anchorMax = new Vector2(0.945f, 0.63f);
                rtContent.offsetMin = Vector2.zero;
                rtContent.offsetMax = Vector2.zero;
                _contentRect = rtContent;
                _pageContentText = contentGO.AddComponent<TextMeshProUGUI>();
                _pageContentText.alignment = TextAlignmentOptions.TopLeft;
                _pageContentText.fontSize = 24f;
                _pageContentText.lineSpacing = 12f;
                _pageContentText.color = TearawayHudThemeHelper.InkSepia;
                _pageContentText.text = "Isi penjelasan panduan cara bermain akan tampil di sini...";

                // 7. Page Indicator Badge (bottom-left overlapping card edge)
                var indPillGO = new GameObject("Page_Indicator_Badge");
                indPillGO.transform.SetParent(card.transform, false);
                var rtIndPill = indPillGO.AddComponent<RectTransform>();
                rtIndPill.anchorMin = new Vector2(0f, 0f);
                rtIndPill.anchorMax = new Vector2(0f, 0f);
                rtIndPill.pivot = new Vector2(0f, 0.5f);
                rtIndPill.anchoredPosition = new Vector2(54f, 6f);
                rtIndPill.sizeDelta = new Vector2(118f, 48f);
                var indPillImg = indPillGO.AddComponent<Image>();
                if (spPageBadge != null) { indPillImg.sprite = spPageBadge; indPillImg.color = Color.white; }
                else indPillImg.color = TearawayHudThemeHelper.KraftHardcover;

                var indGO = new GameObject("Page_Indicator_TMP");
                indGO.transform.SetParent(indPillGO.transform, false);
                var rtInd = indGO.AddComponent<RectTransform>();
                rtInd.anchorMin = Vector2.zero;
                rtInd.anchorMax = Vector2.one;
                rtInd.offsetMin = Vector2.zero;
                rtInd.offsetMax = Vector2.zero;
                _pageIndicatorText = indGO.AddComponent<TextMeshProUGUI>();
                _pageIndicatorText.alignment = TextAlignmentOptions.Center;
                _pageIndicatorText.fontSize = 18f;
                _pageIndicatorText.fontStyle = FontStyles.Bold;
                _pageIndicatorText.color = TearawayHudThemeHelper.PaperCream;
                _pageIndicatorText.text = "1 / 1";

                // 7b. Dynamic Close Hint Pill ([B] Tutup / [Esc] Tutup) next to page indicator (no hardware text label)
                var closeHintGO = new GameObject("Close_Footer_Pill");
                closeHintGO.transform.SetParent(card.transform, false);
                var rtCloseHint = closeHintGO.AddComponent<RectTransform>();
                rtCloseHint.anchorMin = new Vector2(0f, 0f);
                rtCloseHint.anchorMax = new Vector2(0f, 0f);
                rtCloseHint.pivot = new Vector2(0f, 0.5f);
                rtCloseHint.anchoredPosition = new Vector2(186f, 6f);
                rtCloseHint.sizeDelta = new Vector2(148f, 48f);
                _closeHintPillRect = rtCloseHint;

                _closeHintKeyCapRefs = TearawayHudThemeHelper.EnsureKeyCapTagVisual(
                    rtCloseHint,
                    "Esc",
                    "Tutup",
                    PromptColorVariant.Crimson,
                    48f,
                    18f,
                    18f,
                    out float closeHintW,
                    "TutorialDialog/dialog_prompt_pill");
                rtCloseHint.sizeDelta = new Vector2(closeHintW, 48f);
                _closeHintButton = closeHintGO.AddComponent<Button>();
                _closeHintButton.transition = Selectable.Transition.ColorTint;
                if (_closeHintKeyCapRefs.actionTagImage != null)
                {
                    _closeHintButton.targetGraphic = _closeHintKeyCapRefs.actionTagImage;
                }
                _closeHintButton.onClick.AddListener(Close);

                // 8a. Previous Page Interactive Key-Tag Button (bottom-right, to the left of Next pill)
                var prevPillGO = new GameObject("Prev_Footer_Pill");
                prevPillGO.transform.SetParent(card.transform, false);
                var rtPrevPill = prevPillGO.AddComponent<RectTransform>();
                rtPrevPill.anchorMin = new Vector2(1f, 0f);
                rtPrevPill.anchorMax = new Vector2(1f, 0f);
                rtPrevPill.pivot = new Vector2(1f, 0.5f);
                rtPrevPill.anchoredPosition = new Vector2(-260f, 4f);
                rtPrevPill.sizeDelta = new Vector2(170f, 56f);
                _prevPillRect = rtPrevPill;

                _prevKeyCapRefs = TearawayHudThemeHelper.EnsureKeyCapTagVisual(
                    rtPrevPill,
                    "A",
                    "Kiri",
                    PromptColorVariant.Orange,
                    56f,
                    20f,
                    20f,
                    out float prevW,
                    "TutorialDialog/dialog_prompt_pill");
                rtPrevPill.sizeDelta = new Vector2(prevW, 56f);
                _prevButton = prevPillGO.AddComponent<Button>();
                _prevButton.transition = Selectable.Transition.ColorTint;
                if (_prevKeyCapRefs.actionTagImage != null)
                {
                    _prevButton.targetGraphic = _prevKeyCapRefs.actionTagImage;
                }
                _prevButton.onClick.AddListener(PrevPage);

                // 8b. Next / Close Interactive Storybook Key-Tag Button (bottom-right overlapping card edge)
                var promptPillGO = new GameObject("Prompt_Footer_Pill");
                promptPillGO.transform.SetParent(card.transform, false);
                var rtPromptPill = promptPillGO.AddComponent<RectTransform>();
                rtPromptPill.anchorMin = new Vector2(1f, 0f);
                rtPromptPill.anchorMax = new Vector2(1f, 0f);
                rtPromptPill.pivot = new Vector2(1f, 0.5f);
                rtPromptPill.anchoredPosition = new Vector2(-46f, 4f);
                rtPromptPill.sizeDelta = new Vector2(200f, 56f);
                _promptPillRect = rtPromptPill;

                _footerKeyCapRefs = TearawayHudThemeHelper.EnsureKeyCapTagVisual(
                    rtPromptPill,
                    "D",
                    "Kanan",
                    PromptColorVariant.Cobalt,
                    56f,
                    20f,
                    20f,
                    out float footerW,
                    "TutorialDialog/dialog_prompt_pill");
                rtPromptPill.sizeDelta = new Vector2(footerW, 56f);
                _promptFooterText = _footerKeyCapRefs.actionText;

                _nextButton = promptPillGO.AddComponent<Button>();
                _nextButton.transition = Selectable.Transition.ColorTint;
                if (_footerKeyCapRefs.actionTagImage != null)
                {
                    _nextButton.targetGraphic = _footerKeyCapRefs.actionTagImage;
                }
                _nextButton.onClick.AddListener(NextPageOrClose);
            }

            // Awal tertutup
            if (_canvas != null) _canvas.enabled = false;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        }
    }
}
