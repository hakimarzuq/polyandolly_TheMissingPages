using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Chapter1.StudyMonument;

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
        private int _openedFrame = -1;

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
            _isOpen = true;
            _openedFrame = Time.frameCount;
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
            _onBackCallback = onBack;
            _openedFrame = Time.frameCount;
            gameObject.SetActive(true);
            EnsureFullscreenFitLayout();
            RefreshJournal();
        }

        public void CloseJournal()
        {
            gameObject.SetActive(false);
            _isOpen = false;
            _onBackCallback?.Invoke();
            OnBackRequested?.Invoke();
        }

        public void RefreshJournal()
        {
            _unlockedMaterials = StudyJournalManager.GetUnlockedMaterials();

            if (_unlockedMaterials == null || _unlockedMaterials.Count == 0)
            {
                if (contentCardRoot != null) contentCardRoot.SetActive(false);
                if (emptyMessageRoot != null)
                {
                    emptyMessageRoot.SetActive(true);
                    if (emptyMessageText != null)
                    {
                        emptyMessageText.text = "Belum ada materi yang dipelajari.\nSelesaikan checkpoint untuk mengumpulkan materi di jurnal.";
                    }
                }
                if (materialTabsContainer != null) materialTabsContainer.gameObject.SetActive(false);
                if (pageIndicatorText != null) pageIndicatorText.text = "";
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

            // Bangun tab untuk setiap materi yang terbuka
            for (int i = 0; i < _unlockedMaterials.Count; i++)
            {
                int index = i;
                var mat = _unlockedMaterials[i];

                GameObject tabGO = new GameObject($"Tab_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                tabGO.transform.SetParent(materialTabsContainer, false);

                RectTransform rt = tabGO.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(170f, 44f);

                Image img = tabGO.GetComponent<Image>();
                bool isSelected = (index == _selectedMaterialIndex);
                img.color = isSelected ? new Color(0.15f, 0.55f, 0.95f, 1.0f) : new Color(0.18f, 0.22f, 0.30f, 0.9f);

                Button btn = tabGO.GetComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    SelectMaterial(index);
                });

                GameObject labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelGO.transform.SetParent(tabGO.transform, false);
                RectTransform lRt = labelGO.GetComponent<RectTransform>();
                lRt.anchorMin = Vector2.zero;
                lRt.anchorMax = Vector2.one;
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;

                TextMeshProUGUI tmp = labelGO.GetComponent<TextMeshProUGUI>();
                tmp.text = mat.judulMateri;
                tmp.fontSize = 15f;
                tmp.fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = isSelected ? Color.white : new Color(0.75f, 0.85f, 0.95f);
            }
        }

        public void SelectMaterial(int index)
        {
            if (index < 0 || index >= _unlockedMaterials.Count) return;
            _selectedMaterialIndex = index;
            _currentPageIndex = 0;
            RebuildMaterialTabs();
            DisplayCurrentMaterialPage();
        }

        public void PrevMaterial()
        {
            if (_unlockedMaterials.Count <= 1) return;
            _selectedMaterialIndex = (_selectedMaterialIndex - 1 + _unlockedMaterials.Count) % _unlockedMaterials.Count;
            _currentPageIndex = 0;
            RebuildMaterialTabs();
            DisplayCurrentMaterialPage();
        }

        public void NextMaterial()
        {
            if (_unlockedMaterials.Count <= 1) return;
            _selectedMaterialIndex = (_selectedMaterialIndex + 1) % _unlockedMaterials.Count;
            _currentPageIndex = 0;
            RebuildMaterialTabs();
            DisplayCurrentMaterialPage();
        }

        public void PrevPage()
        {
            var mat = GetActiveMaterial();
            if (mat == null || mat.jumlahHalaman <= 1) return;
            _currentPageIndex = (_currentPageIndex - 1 + mat.jumlahHalaman) % mat.jumlahHalaman;
            DisplayCurrentMaterialPage();
        }

        public void NextPage()
        {
            var mat = GetActiveMaterial();
            if (mat == null || mat.jumlahHalaman <= 1) return;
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
                pageIndicatorText.text = $"Halaman {_currentPageIndex + 1} / {mat.jumlahHalaman}";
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
        }

        private void PollInput()
        {
            if (Time.frameCount <= _openedFrame)
            {
                return;
            }

            Gamepad pad = Gamepad.current;
            Keyboard kb = Keyboard.current;

            if (pad != null && pad.wasUpdatedThisFrame)
            {
                if (!_isGamepadActive)
                {
                    _isGamepadActive = true;
                    UpdateControlHints();
                }
            }
            else if (kb != null && kb.anyKey.wasPressedThisFrame)
            {
                if (_isGamepadActive)
                {
                    _isGamepadActive = false;
                    UpdateControlHints();
                }
            }

            // 1. Back input (Keyboard: Esc / Y / J, atau Gamepad: L1 / leftShoulder atau B / buttonEast pada kedua pemain)
            bool backPressed = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.yKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame)) ||
                               (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame));

            if (!backPressed)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var g = Gamepad.all[i];
                    if (g != null && (g.leftShoulder.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame))
                    {
                        backPressed = true;
                        break;
                    }
                }
            }

            if (backPressed)
            {
                CloseJournal();
                return;
            }

            // 2. Ganti Materi (Tab): Q / E atau Gamepad LT / RT (atau D-Pad Atas / Bawah)
            bool prevTabPad = pad != null && ((pad.leftTrigger != null && pad.leftTrigger.wasPressedThisFrame) || pad.dpad.up.wasPressedThisFrame);
            bool nextTabPad = pad != null && ((pad.rightTrigger != null && pad.rightTrigger.wasPressedThisFrame) || pad.dpad.down.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame);
            if (!prevTabPad && !nextTabPad)
            {
                for (int i = 0; i < Gamepad.all.Count; i++)
                {
                    var g = Gamepad.all[i];
                    if (g == null) continue;
                    if ((g.leftTrigger != null && g.leftTrigger.wasPressedThisFrame) || g.dpad.up.wasPressedThisFrame) { prevTabPad = true; break; }
                    if ((g.rightTrigger != null && g.rightTrigger.wasPressedThisFrame) || g.dpad.down.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame) { nextTabPad = true; break; }
                }
            }

            if ((kb != null && kb.qKey.wasPressedThisFrame) || prevTabPad)
            {
                PrevMaterial();
            }
            else if ((kb != null && kb.eKey.wasPressedThisFrame) || nextTabPad)
            {
                NextMaterial();
            }

            // 3. Geser Halaman: A / D / Panah atau Gamepad D-Pad Kiri / Kanan
            var mat = GetActiveMaterial();
            if (mat != null && mat.tombolGeserKiriKanan && mat.jumlahHalaman > 1)
            {
                bool prevPagePad = pad != null && pad.dpad.left.wasPressedThisFrame;
                bool nextPagePad = pad != null && pad.dpad.right.wasPressedThisFrame;
                if (!prevPagePad && !nextPagePad)
                {
                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        var g = Gamepad.all[i];
                        if (g == null) continue;
                        if (g.dpad.left.wasPressedThisFrame) { prevPagePad = true; break; }
                        if (g.dpad.right.wasPressedThisFrame) { nextPagePad = true; break; }
                    }
                }

                if ((kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) || prevPagePad)
                {
                    PrevPage();
                }
                else if ((kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) || nextPagePad)
                {
                    NextPage();
                }
            }
        }

        private void UpdateControlHints()
        {
            if (footerHintText != null)
            {
                if (_isGamepadActive)
                {
                    footerHintText.text = "<color=#FFE066>[D-Pad]:</color> Halaman   |   <color=#FFE066>[LT/RT]:</color> Ganti Materi   |   <color=#FFE066>[L1] / [B]:</color> Tutup";
                }
                else
                {
                    footerHintText.text = "<color=#FFE066>[A / D]:</color> Halaman   |   <color=#FFE066>[Q / E]:</color> Ganti Materi   |   <color=#FFE066>[Y / Esc]:</color> Tutup";
                }
            }

            if (backButtonLabel != null)
            {
                backButtonLabel.text = _isGamepadActive ? "<b>[L1] TUTUP</b>" : "<b>[Y] TUTUP</b>";
            }
        }

        public void EnsureFullscreenFitLayout()
        {
            // 1. JournalBox: 100% Fullscreen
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
                    boxImg.color = new Color(0.04f, 0.05f, 0.08f, 0.98f);
                }
            }

            // 2. JournalTitle: Top-Left
            if (journalTitleText != null)
            {
                RectTransform tRt = journalTitleText.rectTransform;
                tRt.anchorMin = new Vector2(0.02f, 0.93f);
                tRt.anchorMax = new Vector2(0.35f, 0.99f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                journalTitleText.fontSize = 24f;
                journalTitleText.alignment = TextAlignmentOptions.MidlineLeft;
            }

            // 3. MaterialTabsContainer: Top-Right
            if (materialTabsContainer != null)
            {
                RectTransform tabsRt = materialTabsContainer.GetComponent<RectTransform>();
                if (tabsRt != null)
                {
                    tabsRt.anchorMin = new Vector2(0.35f, 0.93f);
                    tabsRt.anchorMax = new Vector2(0.98f, 0.99f);
                    tabsRt.offsetMin = Vector2.zero;
                    tabsRt.offsetMax = Vector2.zero;
                }
                var hlg = materialTabsContainer.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.childAlignment = TextAnchor.MiddleRight;
                    hlg.spacing = 10f;
                }
            }

            // 4. ContentCardRoot: Full Screen Body
            if (contentCardRoot != null)
            {
                RectTransform cardRt = contentCardRoot.GetComponent<RectTransform>();
                if (cardRt != null)
                {
                    cardRt.anchorMin = new Vector2(0.01f, 0.075f);
                    cardRt.anchorMax = new Vector2(0.99f, 0.93f);
                    cardRt.offsetMin = Vector2.zero;
                    cardRt.offsetMax = Vector2.zero;
                }
                Image cardImg = contentCardRoot.GetComponent<Image>();
                if (cardImg != null)
                {
                    cardImg.color = new Color(0.02f, 0.03f, 0.05f, 0.95f);
                }
            }

            // 5. PageImageDisplay: Maximized Fit Screen
            if (pageImageDisplay != null)
            {
                RectTransform imgRt = pageImageDisplay.rectTransform;
                imgRt.anchorMin = new Vector2(0.005f, 0.005f);
                imgRt.anchorMax = new Vector2(0.995f, 0.995f);
                imgRt.offsetMin = Vector2.zero;
                imgRt.offsetMax = Vector2.zero;
                pageImageDisplay.preserveAspect = true;
            }

            // 6. Navigation Buttons (< and >)
            if (prevPageButton != null)
            {
                RectTransform pRt = prevPageButton.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.01f, 0.42f);
                pRt.anchorMax = new Vector2(0.05f, 0.58f);
                pRt.offsetMin = Vector2.zero;
                pRt.offsetMax = Vector2.zero;
            }
            if (nextPageButton != null)
            {
                RectTransform nRt = nextPageButton.GetComponent<RectTransform>();
                nRt.anchorMin = new Vector2(0.95f, 0.42f);
                nRt.anchorMax = new Vector2(0.99f, 0.58f);
                nRt.offsetMin = Vector2.zero;
                nRt.offsetMax = Vector2.zero;
            }

            // 7. Bottom Bar Controls
            if (pageIndicatorText != null)
            {
                if (boxT != null) pageIndicatorText.transform.SetParent(boxT, false);
                RectTransform piRt = pageIndicatorText.rectTransform;
                piRt.anchorMin = new Vector2(0.02f, 0.015f);
                piRt.anchorMax = new Vector2(0.20f, 0.065f);
                piRt.offsetMin = Vector2.zero;
                piRt.offsetMax = Vector2.zero;
                pageIndicatorText.fontSize = 17f;
                pageIndicatorText.color = new Color(0.35f, 0.90f, 1.0f, 1f);
                pageIndicatorText.alignment = TextAlignmentOptions.MidlineLeft;
            }

            if (footerHintText != null)
            {
                RectTransform fhRt = footerHintText.rectTransform;
                fhRt.anchorMin = new Vector2(0.22f, 0.015f);
                fhRt.anchorMax = new Vector2(0.78f, 0.065f);
                fhRt.offsetMin = Vector2.zero;
                fhRt.offsetMax = Vector2.zero;
                footerHintText.alignment = TextAlignmentOptions.Center;
            }

            if (backButton != null)
            {
                RectTransform bRt = backButton.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.80f, 0.015f);
                bRt.anchorMax = new Vector2(0.98f, 0.065f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;
            }
        }
    }
}
