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
        private Action _onClosedCallback;
        private float _openTime = 0f;

        // UI Element References
        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private GameObject _panelRoot;
        private TMP_Text _npcTitleText;
        private TMP_Text _pageTitleText;
        private TMP_Text _pageContentText;
        private TMP_Text _pageIndicatorText;
        private TMP_Text _promptFooterText;
        private RectTransform _dividerRect;
        private RectTransform _contentRect;
        private Button _closeButton;
        private Button _nextButton;

        public static bool IsOpen => _instance != null && _instance.isOpen;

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

            // Update footer prompt dinamis sesuai controller terkini
            UpdatePromptFooter();

            // Hindari input instan pada frame pembukaan
            if (Time.unscaledTime - _openTime < 0.25f) return;

            // Cek input tutup darurat (Escape di keyboard atau tombol B / Circle / buttonEast di gamepad)
            Keyboard kb = Keyboard.current;
            Gamepad pad = (_triggeringPlayer != null) ? _triggeringPlayer.GetEffectiveGamepad() : Gamepad.current;

            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame))
            {
                Close();
                return;
            }

            if (pad != null && pad.buttonEast.wasPressedThisFrame)
            {
                Close();
                return;
            }

            // Input Lanjut / Interaksi (X di gamepad, E di P1, F di P2)
            InputSourceType src = (_triggeringPlayer != null) 
                ? _triggeringPlayer.GetEffectiveInputSource() 
                : (pad != null ? InputSourceType.GamepadDevice : InputSourceType.KeyboardProfile1);

            if (PlayerActionMapping.IsInteractPressed(src, pad))
            {
                NextPageOrClose();
            }
        }

        /// <summary>
        /// Membuka UI panduan dengan daftar halaman dari NPC tertentu.
        /// </summary>
        public void Open(string title, List<TutorialPage> pages, BasePlayerController triggeringPlayer = null, Action onClosed = null)
        {
            if (isOpen) return;
            EnsureUIHierarchy();

            _npcTitle = string.IsNullOrEmpty(title) ? "PANDUAN CARA BERMAIN" : title;
            _currentPages = (pages != null && pages.Count > 0) 
                ? pages 
                : new List<TutorialPage> { new TutorialPage("Info", "Tidak ada petunjuk tersedia.") };
            _currentPageIndex = 0;
            _triggeringPlayer = triggeringPlayer;
            _onClosedCallback = onClosed;
            _openTime = Time.unscaledTime;

            isOpen = true;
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
            isOpen = false;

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

        public void NextPageOrClose()
        {
            if (!isOpen) return;

            if (_currentPageIndex < _currentPages.Count - 1)
            {
                _currentPageIndex++;
                RenderCurrentPage();
            }
            else
            {
                Close();
            }
        }

        public void PrevPage()
        {
            if (!isOpen) return;

            if (_currentPageIndex > 0)
            {
                _currentPageIndex--;
                RenderCurrentPage();
            }
        }

        private void RenderCurrentPage()
        {
            if (_currentPages == null || _currentPages.Count == 0) return;

            var page = _currentPages[Mathf.Clamp(_currentPageIndex, 0, _currentPages.Count - 1)];

            if (_npcTitleText != null) _npcTitleText.text = $"<color=#00E5FF>{_npcTitle.ToUpper()}</color>";
            bool hasSubTitle = !string.IsNullOrWhiteSpace(page.pageTitle);
            if (_pageTitleText != null)
            {
                _pageTitleText.gameObject.SetActive(hasSubTitle);
                _pageTitleText.text = hasSubTitle ? $"<b>{page.pageTitle}</b>" : string.Empty;
            }
            if (_dividerRect != null)
            {
                _dividerRect.anchorMin = new Vector2(0.06f, hasSubTitle ? 0.72f : 0.835f);
                _dividerRect.anchorMax = new Vector2(0.94f, hasSubTitle ? 0.725f : 0.84f);
            }
            if (_contentRect != null)
            {
                _contentRect.anchorMin = new Vector2(0.06f, 0.22f);
                _contentRect.anchorMax = new Vector2(0.94f, hasSubTitle ? 0.70f : 0.80f);
            }

            // Format teks dengan substitusi placeholder dinamis jika ada
            string content = page.pageContent;
            string interactKey = GetCurrentInteractKeyName();
            content = content.Replace("{INTERACT}", $"<color=#FFE066><b>[{interactKey}]</b></color>");
            content = content.Replace("{JUMP}", "<color=#80FF80><b>[Lompat]</b></color>");

            if (_pageContentText != null) _pageContentText.text = content;

            if (_pageIndicatorText != null)
            {
                _pageIndicatorText.text = $"<b>{_currentPageIndex + 1} / {_currentPages.Count}</b>";
            }

            UpdatePromptFooter();
        }

        private string GetCurrentInteractKeyName()
        {
            InputSourceType src = (_triggeringPlayer != null) 
                ? _triggeringPlayer.GetEffectiveInputSource() 
                : (Gamepad.current != null ? InputSourceType.GamepadDevice : InputSourceType.KeyboardProfile1);
            Gamepad pad = (_triggeringPlayer != null) ? _triggeringPlayer.GetEffectiveGamepad() : Gamepad.current;

            string key = PlayerActionMapping.GetActionKeyName(ActionPromptType.Interact, src, pad);
            if (string.IsNullOrEmpty(key))
            {
                key = (src == InputSourceType.GamepadDevice) ? "X" : "E";
            }
            return key;
        }

        private void UpdatePromptFooter()
        {
            if (_promptFooterText == null) return;

            string key = GetCurrentInteractKeyName();
            bool isLast = (_currentPageIndex >= _currentPages.Count - 1);
            string actionWord = isLast ? "Tutup" : "Lanjut";

            _promptFooterText.text = $"Tekan <color=#FFE066><b>[{key}]</b></color> {actionWord}  •  <size=85%><color=#A0A0A0>[B / Esc]</color> Batal</size>";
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

            // 1. Overlay Latar Gelap
            if (_panelRoot == null)
            {
                _panelRoot = new GameObject("Panel_Root");
                _panelRoot.transform.SetParent(transform, false);

                var rtRoot = _panelRoot.AddComponent<RectTransform>();
                rtRoot.anchorMin = Vector2.zero;
                rtRoot.anchorMax = Vector2.one;
                rtRoot.offsetMin = Vector2.zero;
                rtRoot.offsetMax = Vector2.zero;

                var bgImg = _panelRoot.AddComponent<Image>();
                bgImg.color = new Color(0.04f, 0.06f, 0.10f, 0.85f); // Dark translucent backdrop

                // 2. Dialog Card Tengah
                var card = new GameObject("Dialog_Card");
                card.transform.SetParent(_panelRoot.transform, false);

                var rtCard = card.AddComponent<RectTransform>();
                rtCard.anchorMin = new Vector2(0.5f, 0.5f);
                rtCard.anchorMax = new Vector2(0.5f, 0.5f);
                rtCard.pivot = new Vector2(0.5f, 0.5f);
                rtCard.sizeDelta = new Vector2(1040f, 620f);

                var cardImg = card.AddComponent<Image>();
                cardImg.color = new Color(0.12f, 0.15f, 0.22f, 0.98f); // High-contrast navy card

                // Outline Card
                var outline = card.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0.85f, 1f, 0.5f); // Cyan neon glow outline
                outline.effectDistance = new Vector2(3f, -3f);

                // Top Accent Strip
                var topStrip = new GameObject("Top_Accent_Strip");
                topStrip.transform.SetParent(card.transform, false);
                var rtStrip = topStrip.AddComponent<RectTransform>();
                rtStrip.anchorMin = new Vector2(0f, 1f);
                rtStrip.anchorMax = new Vector2(1f, 1f);
                rtStrip.pivot = new Vector2(0.5f, 1f);
                rtStrip.sizeDelta = new Vector2(0f, 6f);
                var stripImg = topStrip.AddComponent<Image>();
                stripImg.color = new Color(0f, 0.9f, 1f, 1f);

                // 3. NPC Title Header
                var titleGO = new GameObject("NPC_Title_TMP");
                titleGO.transform.SetParent(card.transform, false);
                var rtTitle = titleGO.AddComponent<RectTransform>();
                rtTitle.anchorMin = new Vector2(0.06f, 0.86f);
                rtTitle.anchorMax = new Vector2(0.85f, 0.96f);
                rtTitle.offsetMin = Vector2.zero;
                rtTitle.offsetMax = Vector2.zero;
                _npcTitleText = titleGO.AddComponent<TextMeshProUGUI>();
                _npcTitleText.alignment = TextAlignmentOptions.Left;
                _npcTitleText.fontSize = 24f;
                _npcTitleText.fontStyle = FontStyles.Bold;
                _npcTitleText.text = "PANDUAN CARA BERMAIN";

                // Close (X) Button di Pojok Kanan Atas
                var closeBtnGO = new GameObject("Close_Button");
                closeBtnGO.transform.SetParent(card.transform, false);
                var rtClose = closeBtnGO.AddComponent<RectTransform>();
                rtClose.anchorMin = new Vector2(0.92f, 0.87f);
                rtClose.anchorMax = new Vector2(0.97f, 0.96f);
                rtClose.offsetMin = Vector2.zero;
                rtClose.offsetMax = Vector2.zero;
                var btnImg = closeBtnGO.AddComponent<Image>();
                btnImg.color = new Color(0.8f, 0.2f, 0.2f, 0.8f);
                _closeButton = closeBtnGO.AddComponent<Button>();
                _closeButton.onClick.AddListener(Close);

                var xTextGO = new GameObject("X_TMP");
                xTextGO.transform.SetParent(closeBtnGO.transform, false);
                var rtX = xTextGO.AddComponent<RectTransform>();
                rtX.anchorMin = Vector2.zero;
                rtX.anchorMax = Vector2.one;
                rtX.offsetMin = Vector2.zero;
                rtX.offsetMax = Vector2.zero;
                var xTmp = xTextGO.AddComponent<TextMeshProUGUI>();
                xTmp.alignment = TextAlignmentOptions.Center;
                xTmp.fontSize = 22f;
                xTmp.fontStyle = FontStyles.Bold;
                xTmp.text = "X";
                xTmp.color = Color.white;

                // 4. Page Subtitle
                var pageTitleGO = new GameObject("Page_Title_TMP");
                pageTitleGO.transform.SetParent(card.transform, false);
                var rtPTitle = pageTitleGO.AddComponent<RectTransform>();
                rtPTitle.anchorMin = new Vector2(0.06f, 0.74f);
                rtPTitle.anchorMax = new Vector2(0.94f, 0.84f);
                rtPTitle.offsetMin = Vector2.zero;
                rtPTitle.offsetMax = Vector2.zero;
                _pageTitleText = pageTitleGO.AddComponent<TextMeshProUGUI>();
                _pageTitleText.alignment = TextAlignmentOptions.Left;
                _pageTitleText.fontSize = 28f;
                _pageTitleText.fontStyle = FontStyles.Bold;
                _pageTitleText.color = new Color(1f, 0.88f, 0.4f, 1f); // Warm gold title
                _pageTitleText.text = string.Empty;

                // 5. Divider Line
                var divider = new GameObject("Divider");
                divider.transform.SetParent(card.transform, false);
                var rtDiv = divider.AddComponent<RectTransform>();
                rtDiv.anchorMin = new Vector2(0.06f, 0.72f);
                rtDiv.anchorMax = new Vector2(0.94f, 0.725f);
                rtDiv.offsetMin = Vector2.zero;
                rtDiv.offsetMax = Vector2.zero;
                var divImg = divider.AddComponent<Image>();
                divImg.color = new Color(1f, 1f, 1f, 0.15f);
                _dividerRect = rtDiv;

                // 6. Content Text Area
                var contentGO = new GameObject("Page_Content_TMP");
                contentGO.transform.SetParent(card.transform, false);
                var rtContent = contentGO.AddComponent<RectTransform>();
                rtContent.anchorMin = new Vector2(0.06f, 0.22f);
                rtContent.anchorMax = new Vector2(0.94f, 0.70f);
                rtContent.offsetMin = Vector2.zero;
                rtContent.offsetMax = Vector2.zero;
                _contentRect = rtContent;
                _pageContentText = contentGO.AddComponent<TextMeshProUGUI>();
                _pageContentText.alignment = TextAlignmentOptions.TopLeft;
                _pageContentText.fontSize = 24f;
                _pageContentText.lineSpacing = 16f;
                _pageContentText.color = new Color(0.92f, 0.94f, 0.98f, 1f);
                _pageContentText.text = "Isi penjelasan panduan cara bermain akan tampil di sini...";

                // 7. Page Indicator (e.g. "1 / 3")
                var indGO = new GameObject("Page_Indicator_TMP");
                indGO.transform.SetParent(card.transform, false);
                var rtInd = indGO.AddComponent<RectTransform>();
                rtInd.anchorMin = new Vector2(0.06f, 0.08f);
                rtInd.anchorMax = new Vector2(0.30f, 0.17f);
                rtInd.offsetMin = Vector2.zero;
                rtInd.offsetMax = Vector2.zero;
                _pageIndicatorText = indGO.AddComponent<TextMeshProUGUI>();
                _pageIndicatorText.alignment = TextAlignmentOptions.Left;
                _pageIndicatorText.fontSize = 20f;
                _pageIndicatorText.color = new Color(0.6f, 0.75f, 0.9f, 0.85f);
                _pageIndicatorText.text = "1 / 1";

                // 8. Footer Prompt Dinamis
                var promptGO = new GameObject("Prompt_Footer_TMP");
                promptGO.transform.SetParent(card.transform, false);
                var rtPrompt = promptGO.AddComponent<RectTransform>();
                rtPrompt.anchorMin = new Vector2(0.35f, 0.08f);
                rtPrompt.anchorMax = new Vector2(0.94f, 0.17f);
                rtPrompt.offsetMin = Vector2.zero;
                rtPrompt.offsetMax = Vector2.zero;
                _promptFooterText = promptGO.AddComponent<TextMeshProUGUI>();
                _promptFooterText.alignment = TextAlignmentOptions.Right;
                _promptFooterText.fontSize = 20f;
                _promptFooterText.color = Color.white;
                _promptFooterText.text = "Tekan <b>[X]</b> Lanjut";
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
