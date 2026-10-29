using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Chapter1.Common;

namespace Chapter4.Printer
{
    /// <summary>
    /// Antarmuka Sci-Fi Terminal HUD modern (Unity uGUI) untuk Mesin Pencetak Lantai UFO 3D.
    /// Menggantikan seluruh OnGUI lawas dengan visual futuristik: kaca gelap transparan,
    /// border neon cyan, highlight kursor aktif, visual bentuk geometri, slider progress laser,
    /// dan dukungan Split-Screen adaptif (Poly di kiri, Olly di kanan).
    /// </summary>
    public class UfoPrinterUI : MonoBehaviour
    {
        [Header("Root Panels & Canvases")]
        [SerializeField] private GameObject consoleHUDPanel;
        [SerializeField] private RectTransform hudRectTransform;
        [SerializeField] private GameObject approachPromptPanel;
        [SerializeField] private CanvasGroup hudCanvasGroup;

        [Header("Approach Prompt Visuals")]
        [SerializeField] private TMP_Text promptKeyBadgeTmp;
        [SerializeField] private Text promptKeyBadgeLegacy;
        [SerializeField] private TMP_Text promptActionTextTmp;
        [SerializeField] private Text promptActionTextLegacy;
        [SerializeField] private Image promptBadgeBg;

        [Header("Shape Display & Controls")]
        [SerializeField] private TMP_Text shapeNameTmp;
        [SerializeField] private Text shapeNameLegacy;
        [SerializeField] private TMP_Text shapeFormulaTmp;
        [SerializeField] private Text shapeFormulaLegacy;
        [SerializeField] private Image shapePrevHighlight;
        [SerializeField] private Image shapeNextHighlight;

        [Header("Area Stepper & Digital Display")]
        [SerializeField] private TMP_Text areaValueTmp;
        [SerializeField] private Text areaValueLegacy;
        [SerializeField] private Image areaSub5Highlight;
        [SerializeField] private Image areaSub1Highlight;
        [SerializeField] private Image areaAdd1Highlight;
        [SerializeField] private Image areaAdd5Highlight;

        [Header("Action Print Button")]
        [SerializeField] private Image printButtonBackground;
        [SerializeField] private Image printButtonHighlight;
        [SerializeField] private TMP_Text printButtonTmp;
        [SerializeField] private Text printButtonLegacy;

        [Header("Laser Fabrication Progress")]
        [SerializeField] private GameObject progressContainer;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private RectTransform progressFillRect;
        [SerializeField] private float maxProgressWidth = 320f;

        [Header("Status & Hints")]
        [SerializeField] private TMP_Text statusMessageTmp;
        [SerializeField] private Text statusMessageLegacy;
        [SerializeField] private Image statusLedGlow;
        [SerializeField] private TMP_Text footerHintsTmp;
        [SerializeField] private Text footerHintsLegacy;

        [Header("Visual Colors")]
        [SerializeField] private Color normalBorderColor = new Color(0f, 0.85f, 1f, 0.6f);
        [SerializeField] private Color activeCursorColor = new Color(1f, 0.85f, 0.1f, 1f);
        [SerializeField] private Color idleButtonColor = new Color(0.08f, 0.2f, 0.35f, 0.85f);
        [SerializeField] private Color errorColor = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField] private Color successColor = new Color(0.2f, 1f, 0.45f, 1f);

        // Map rumus dan simbol bentuk
        private static readonly Dictionary<GeometryShapeType, (string symbol, string indoName, string formula)> ShapeInfo =
            new Dictionary<GeometryShapeType, (string, string, string)>()
            {
                { GeometryShapeType.Square, ("■", "Persegi (Square)", "Rumus: Luas = Sisi × Sisi (s²)\nTarget: 4 × 4 = 16 m²") },
                { GeometryShapeType.Triangle, ("▲", "Segitiga (Triangle)", "Rumus: Luas = ½ × Alas × Tinggi\nTarget: ½ × 6 × 5 = 15 m²") },
                { GeometryShapeType.Circle, ("●", "Lingkaran (Circle)", "Rumus: Luas = π × r² (Pendekatan π ≈ 3.14)\nTarget: Luas ≈ 28 m²") },
                { GeometryShapeType.Parallelogram, ("▰", "Jajar Genjang", "Rumus: Luas = Alas × Tinggi\nTarget: 5 × 4 = 20 m²") },
                { GeometryShapeType.Trapezoid, ("⏢", "Trapesium", "Rumus: Luas = ½ × (a + b) × Tinggi\nTarget: ½ × (4 + 6) × 3 = 15 m²") }
            };

        private void Awake()
        {
            if (hudRectTransform == null && consoleHUDPanel != null)
            {
                hudRectTransform = consoleHUDPanel.GetComponent<RectTransform>();
            }

            // Inisialisasi awal tertutup
            if (consoleHUDPanel != null) consoleHUDPanel.SetActive(false);
            if (approachPromptPanel != null) approachPromptPanel.SetActive(false);
        }

        /// <summary>
        /// Menampilkan petunjuk melayang saat pemain berada di dekat konsol printer.
        /// Menyesuaikan badge tombol secara dinamis: [X] untuk Gamepad, [E] / [X] untuk Keyboard.
        /// </summary>
        public void SetApproachPromptVisible(bool visible, bool isGamepad = false)
        {
            if (approachPromptPanel != null)
            {
                approachPromptPanel.SetActive(visible);
            }

            if (visible)
            {
                string keySymbol = isGamepad ? "X" : "E";
                string actionDesc = isGamepad ? "<b>X</b>  Gunakan Mesin Cetak" : "<b>[E]</b> / <b>[X]</b>  Gunakan Mesin Cetak";

                SetText(promptKeyBadgeTmp, promptKeyBadgeLegacy, keySymbol);
                SetText(promptActionTextTmp, promptActionTextLegacy, actionDesc);

                if (promptBadgeBg != null)
                {
                    promptBadgeBg.color = isGamepad ? new Color(0.05f, 0.45f, 0.85f, 0.95f) : new Color(0.08f, 0.16f, 0.28f, 0.92f);
                }
            }
        }

        /// <summary>
        /// Membuka konsol terminal printer dengan orientasi Split-Screen yang tepat.
        /// </summary>
        public void OpenConsole(GameObject userPlayer)
        {
            if (approachPromptPanel != null) approachPromptPanel.SetActive(false);
            if (consoleHUDPanel == null) return;

            consoleHUDPanel.SetActive(true);

            // Split-screen awareness:
            if (hudRectTransform != null)
            {
                bool isOlly = userPlayer != null && userPlayer.name.ToLower().Contains("olly");
                // Jika split screen aktif: layar dibagi 2 secara horizontal (kiri: Poly, kanan: Olly)
                if (isOlly)
                {
                    // Sisi Kanan Layar
                    hudRectTransform.anchorMin = new Vector2(0.75f, 0.5f);
                    hudRectTransform.anchorMax = new Vector2(0.75f, 0.5f);
                    hudRectTransform.pivot = new Vector2(0.5f, 0.5f);
                    hudRectTransform.anchoredPosition = new Vector2(0, 0);
                }
                else
                {
                    // Sisi Kiri Layar (Poly) atau Fullscreen (Tengah jika single)
                    hudRectTransform.anchorMin = new Vector2(0.25f, 0.5f);
                    hudRectTransform.anchorMax = new Vector2(0.25f, 0.5f);
                    hudRectTransform.pivot = new Vector2(0.5f, 0.5f);
                    hudRectTransform.anchoredPosition = new Vector2(0, 0);
                }
            }

            SetLaserProgress(0f);
        }

        /// <summary>
        /// Menutup konsol terminal printer.
        /// </summary>
        public void CloseConsole()
        {
            if (consoleHUDPanel != null) consoleHUDPanel.SetActive(false);
            SetLaserProgress(0f);
        }

        /// <summary>
        /// Meng-update tampilan teks, bentuk, luas, kursor aktif, dan status.
        /// </summary>
        public void RefreshDisplay(GeometryShapeType currentShape, float enteredArea, int selectedControl, bool isPrinting, string customStatus = null)
        {
            // 1. Update Info Bentuk Geometri
            if (ShapeInfo.TryGetValue(currentShape, out var info))
            {
                string shapeStr = $"{info.symbol}  {info.indoName}";
                SetText(shapeNameTmp, shapeNameLegacy, shapeStr);
                SetText(shapeFormulaTmp, shapeFormulaLegacy, info.formula);
            }
            else
            {
                SetText(shapeNameTmp, shapeNameLegacy, currentShape.ToString());
                SetText(shapeFormulaTmp, shapeFormulaLegacy, "Pindai lubang di lantai untuk melihat rumus & ukuran!");
            }

            // 2. Update Nilai Luas Digital
            string areaStr = $"{enteredArea:F0} m²";
            SetText(areaValueTmp, areaValueLegacy, areaStr);

            // 3. Update Highlights Kursor (selectedControl 0 s/d 6)
            // 0: PrevShape, 1: NextShape, 2: -5, 3: -1, 4: +1, 5: +5, 6: Print
            SetHighlight(shapePrevHighlight, selectedControl == 0);
            SetHighlight(shapeNextHighlight, selectedControl == 1);
            SetHighlight(areaSub5Highlight, selectedControl == 2);
            SetHighlight(areaSub1Highlight, selectedControl == 3);
            SetHighlight(areaAdd1Highlight, selectedControl == 4);
            SetHighlight(areaAdd5Highlight, selectedControl == 5);
            SetHighlight(printButtonHighlight, selectedControl == 6);

            // 4. Update Status Mesin & LED
            if (!string.IsNullOrEmpty(customStatus))
            {
                SetText(statusMessageTmp, statusMessageLegacy, customStatus);
            }
            else if (isPrinting)
            {
                SetText(statusMessageTmp, statusMessageLegacy, "<color=#FFCC00>MENCETAK POLIMER 3D...</color>");
                if (statusLedGlow != null) statusLedGlow.color = Color.yellow;
            }
            else
            {
                SetText(statusMessageTmp, statusMessageLegacy, "<color=#00E5FF>SIAP CETAK</color> • Cocokkan bentuk & luas");
                if (statusLedGlow != null) statusLedGlow.color = Color.cyan;
            }

            // 5. Update Tombol Cetak Visual
            if (printButtonBackground != null)
            {
                printButtonBackground.color = isPrinting ? new Color(0.2f, 0.2f, 0.2f, 0.8f) : (selectedControl == 6 ? new Color(0.1f, 0.6f, 0.4f, 1f) : new Color(0.08f, 0.35f, 0.5f, 0.85f));
            }
            SetText(printButtonTmp, printButtonLegacy, isPrinting ? "MENCETAK..." : "⚡ CETAK UBIN LANTAI");

            // 6. Update Petunjuk Navigasi Footer
            SetText(footerHintsTmp, footerHintsLegacy, "Navigasi: <b>[WASD / D-Pad]</b>   Ubah/Cetak: <b>[Enter / Ⓐ]</b>   Keluar: <b>[X / Ⓑ]</b>");
        }

        /// <summary>
        /// Mengatur bar progres cetak laser (0.0f s/d 1.0f).
        /// </summary>
        public void SetLaserProgress(float progress)
        {
            if (progressContainer != null)
            {
                progressContainer.SetActive(progress > 0.001f && progress < 0.999f);
            }
            if (progressSlider != null)
            {
                progressSlider.value = Mathf.Clamp01(progress);
            }
            if (progressFillRect != null)
            {
                progressFillRect.sizeDelta = new Vector2(Mathf.Clamp01(progress) * maxProgressWidth, progressFillRect.sizeDelta.y);
            }
        }

        /// <summary>
        /// Menampilkan feedback kesalahan luas (merah menyala).
        /// </summary>
        public void ShowErrorFeedback()
        {
            SetText(statusMessageTmp, statusMessageLegacy, "<color=#FF4444>ERROR: LUAS TIDAK COCOK DENGAN LUBANG!</color>");
            if (statusLedGlow != null) statusLedGlow.color = errorColor;
        }

        /// <summary>
        /// Menampilkan feedback keberhasilan cetak dan pengiriman conveyor.
        /// </summary>
        public void ShowDeliveryFeedback(bool isDelivering)
        {
            if (isDelivering)
            {
                SetText(statusMessageTmp, statusMessageLegacy, "<color=#00FF88>BERHASIL! MENYALURKAN KE CONVEYOR...</color>");
                if (statusLedGlow != null) statusLedGlow.color = successColor;
            }
            else
            {
                SetText(statusMessageTmp, statusMessageLegacy, "<color=#00FF88>SIAP DIAMBIL (OLLY)</color> • Gunakan Telekinesis");
                if (statusLedGlow != null) statusLedGlow.color = Color.green;
            }
        }

        private void SetHighlight(Image img, bool active)
        {
            if (img == null) return;
            img.gameObject.SetActive(active);
            img.color = active ? activeCursorColor : normalBorderColor;
        }

        private void SetText(TMP_Text tmp, Text legacy, string content)
        {
            if (tmp != null) tmp.text = content;
            if (legacy != null) legacy.text = content;
        }
    }
}
