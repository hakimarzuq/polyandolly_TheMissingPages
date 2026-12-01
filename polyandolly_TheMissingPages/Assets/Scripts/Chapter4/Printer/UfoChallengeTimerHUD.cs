using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Chapter1.Common;

namespace Chapter4.Printer
{
    /// <summary>
    /// HUD Timer tantangan perbaikan lubang UFO Chapter 4.
    /// Menampilkan hitung mundur 5 menit per lubang (05:00),
    /// indikator lubang aktif, peringatan waktu menipis, dan pesan kegagalan.
    /// Dibuat secara prosedural jika belum ada di Canvas scene.
    /// </summary>
    public class UfoChallengeTimerHUD : MonoBehaviour
    {
        public static UfoChallengeTimerHUD Instance { get; private set; }

        [Header("UI Elements (Optional, will auto-create if null)")]
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI holeStatusText;
        [SerializeField] private TextMeshProUGUI alertBannerText;
        [SerializeField] private Image timerFillBar;

        [Header("Display Colors")]
        [SerializeField] private Color normalColor = new Color(0f, 1f, 0.7f, 1f);     // Cyan-Green
        [SerializeField] private Color warningColor = new Color(1f, 0.8f, 0f, 1f);    // Yellow
        [SerializeField] private Color criticalColor = new Color(1f, 0.2f, 0.2f, 1f);  // Red

        private float _timeRemaining = 300f;
        private float _maxTime = 300f;
        private bool _isTimerRunning = false;
        private string _currentShapeName = "";
        private int _currentHoleIndex = 1;
        private int _totalHoles = 5;
        private bool _autoCreatedCanvas = false;

        public float TimeRemaining => _timeRemaining;
        public bool IsTimerRunning => _isTimerRunning;
        public string FormattedTime => FormatSeconds(_timeRemaining);
        public string HoleStatusString => holeStatusText != null ? holeStatusText.text : "";
        public string AlertBannerString => alertBannerText != null ? alertBannerText.text : "";

        private void Awake()
        {
            if (Instance == null) Instance = this;
            EnsureUIHierarchy();
        }

        private void Start()
        {
            EnsureUIHierarchy();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (hudCanvas != null && hudCanvas.gameObject != null)
            {
                if (Application.isPlaying)
                    Destroy(hudCanvas.gameObject);
                else
                    DestroyImmediate(hudCanvas.gameObject);
            }
        }

        public void EnsureUIHierarchy()
        {
            if (timerText != null && holeStatusText != null) return;

            // Cari atau buat Canvas ScreenSpace-Overlay
            if (hudCanvas == null)
            {
                Transform existingCanvas = transform.Find("UFO_Challenge_HUD_Canvas");
                if (existingCanvas == null)
                {
                    var foundGo = GameObject.Find("UFO_Challenge_HUD_Canvas");
                    if (foundGo != null) existingCanvas = foundGo.transform;
                }

                if (existingCanvas != null)
                {
                    hudCanvas = existingCanvas.GetComponent<Canvas>();
                }
                else
                {
                    var canvasGo = new GameObject("UFO_Challenge_HUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                    canvasGo.transform.SetParent(transform, false);
                    _autoCreatedCanvas = true;
                    hudCanvas = canvasGo.GetComponent<Canvas>();
                    hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    hudCanvas.sortingOrder = 50;

                    var scaler = canvasGo.GetComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                }
            }

            // Cari atau buat Container Root
            Transform rootT = hudCanvas.transform.Find("Timer_Container");
            GameObject rootGo;
            if (rootT != null)
            {
                rootGo = rootT.gameObject;
            }
            else
            {
                rootGo = new GameObject("Timer_Container", typeof(RectTransform), typeof(Image));
                rootGo.transform.SetParent(hudCanvas.transform, false);
                var rt = rootGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -20f);
                rt.sizeDelta = new Vector2(520f, 128f);
                var bgImg = rootGo.GetComponent<Image>();
                Sprite timerPaper = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("InGameHUD/hud_paper_kraft");
                if (timerPaper != null)
                {
                    bgImg.sprite = timerPaper;
                    bgImg.color = Color.white;
                }
                else
                {
                    bgImg.color = new Color(0.22f, 0.15f, 0.10f, 0.92f);
                }
                bgImg.raycastTarget = false;
            }

            // Teks Timer
            if (timerText == null)
            {
                Transform tChild = rootGo.transform.Find("Timer_Text");
                if (tChild != null)
                {
                    timerText = tChild.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    var timerGo = new GameObject("Timer_Text", typeof(TextMeshProUGUI));
                    timerGo.transform.SetParent(rootGo.transform, false);
                    timerText = timerGo.GetComponent<TextMeshProUGUI>();
                    timerText.fontSize = 54;
                    timerText.fontStyle = FontStyles.Bold;
                    timerText.alignment = TextAlignmentOptions.Center;
                    timerText.color = normalColor;
                    var rt = timerText.rectTransform;
                    rt.anchorMin = new Vector2(0f, 0.35f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }

            // Teks Status Lubang
            if (holeStatusText == null)
            {
                Transform hChild = rootGo.transform.Find("Hole_Status_Text");
                if (hChild != null)
                {
                    holeStatusText = hChild.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    var holeGo = new GameObject("Hole_Status_Text", typeof(TextMeshProUGUI));
                    holeGo.transform.SetParent(rootGo.transform, false);
                    holeStatusText = holeGo.GetComponent<TextMeshProUGUI>();
                    holeStatusText.fontSize = 24;
                    holeStatusText.fontStyle = FontStyles.Bold;
                    holeStatusText.alignment = TextAlignmentOptions.Center;
                    holeStatusText.color = Color.white;
                    var rt = holeStatusText.rectTransform;
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(1f, 0.35f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }

            // Alert Banner
            if (alertBannerText == null)
            {
                Transform aChild = hudCanvas.transform.Find("Alert_Banner");
                if (aChild != null)
                {
                    alertBannerText = aChild.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    var alertGo = new GameObject("Alert_Banner", typeof(TextMeshProUGUI));
                    alertGo.transform.SetParent(hudCanvas.transform, false);
                    alertBannerText = alertGo.GetComponent<TextMeshProUGUI>();
                    alertBannerText.fontSize = 36;
                    alertBannerText.fontStyle = FontStyles.Bold;
                    alertBannerText.alignment = TextAlignmentOptions.Center;
                    alertBannerText.color = criticalColor;
                    var rt = alertBannerText.rectTransform;
                    rt.anchorMin = new Vector2(0.5f, 0.8f);
                    rt.anchorMax = new Vector2(0.5f, 0.8f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(800f, 60f);
                    alertBannerText.gameObject.SetActive(false);
                }
            }
        }

        private void Update()
        {
            if (!_isTimerRunning) return;

            _timeRemaining -= Time.deltaTime;
            if (_timeRemaining < 0f)
            {
                _timeRemaining = 0f;
            }

            UpdateDisplay();
        }

        public void StartHoleCountdown(int currentHoleIndex, int totalHoles, GeometryShapeType shapeType, float durationSeconds = 300f)
        {
            EnsureUIHierarchy();
            _currentHoleIndex = currentHoleIndex;
            _totalHoles = totalHoles;
            _maxTime = durationSeconds;
            _timeRemaining = durationSeconds;
            _isTimerRunning = true;
            _currentShapeName = GetIndonesianShapeName(shapeType);

            if (hudCanvas != null) hudCanvas.gameObject.SetActive(true);
            if (alertBannerText != null) alertBannerText.gameObject.SetActive(false);

            UpdateDisplay();
        }

        public void StopTimer()
        {
            _isTimerRunning = false;
        }

        public void HideHUD()
        {
            _isTimerRunning = false;
            if (hudCanvas != null) hudCanvas.gameObject.SetActive(false);
        }

        public void ShowFailureBanner(string message = "WAKTU HABIS! SISTEM UFO GAGAL!")
        {
            EnsureUIHierarchy();
            _isTimerRunning = false;
            if (alertBannerText != null)
            {
                alertBannerText.text = message;
                alertBannerText.color = criticalColor;
                alertBannerText.gameObject.SetActive(true);
            }
            if (timerText != null)
            {
                timerText.color = criticalColor;
                timerText.text = "00:00";
            }
        }

        public void SetTimeRemainingDirect(float seconds)
        {
            _timeRemaining = Mathf.Max(0f, seconds);
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (timerText != null)
            {
                timerText.text = FormatSeconds(_timeRemaining);

                if (_timeRemaining <= 30f)
                {
                    // Efek berkedip saat kritis (< 30 detik)
                    float flash = Mathf.PingPong(Time.unscaledTime * 4f, 1f);
                    timerText.color = Color.Lerp(criticalColor, Color.white, flash);
                }
                else if (_timeRemaining <= 60f)
                {
                    timerText.color = warningColor;
                }
                else
                {
                    timerText.color = normalColor;
                }
            }

            if (holeStatusText != null)
            {
                holeStatusText.text = $"LUBANG {_currentHoleIndex}/{_totalHoles}: {_currentShapeName}";
            }
        }

        private string FormatSeconds(float totalSeconds)
        {
            int minutes = Mathf.FloorToInt(totalSeconds / 60f);
            int seconds = Mathf.FloorToInt(totalSeconds % 60f);
            return $"{minutes:D2}:{seconds:D2}";
        }

        public static string GetIndonesianShapeName(GeometryShapeType shape)
        {
            switch (shape)
            {
                case GeometryShapeType.Square: return "PERSEGI";
                case GeometryShapeType.Triangle: return "SEGITIGA";
                case GeometryShapeType.Circle: return "LINGKARAN";
                case GeometryShapeType.Parallelogram: return "JAJAR GENJANG";
                case GeometryShapeType.Trapezoid: return "TRAPESIUM";
                case GeometryShapeType.Rectangle: return "PERSEGI PANJANG";
                default: return shape.ToString().ToUpper();
            }
        }
    }
}
