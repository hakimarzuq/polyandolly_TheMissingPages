using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Universal Monochrome Papercraft Async Loading Screen for Chapter 1-4 transitions.
    /// Matches the exact reference composition: black background, large paper Olly & Poly chasing
    /// flying pages, slanted faceted paper progress bar, live animated monochrome 3D Olly & Poly
    /// sprinting beside the percentage readout, and smooth async loading.
    /// </summary>
    public class LoadingScreenController : MonoBehaviour
    {
        private static LoadingScreenController _instance;

        private const float MinDisplayDuration = 1.65f;
        private const float FadeDuration = 0.22f;
        private const float BarWidth = 948f;
        private const float BarY = -452f;
        private const float RunnerY = -376f;
        private const float RunnerMinX = -380f;
        private const float RunnerMaxX = 275f;

        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private GameObject _rootPanel;
        private LoadingScreen3DStage _stage3D;

        private TMP_Text _percentText;
        private Image _fillImage;
        private RectTransform _runnerNearPercentGroup;
        private RawImage _barRunnersImage;

        private float _displayProgress;
        private bool _isLoading;
        private bool _isPreviewing;

        public static LoadingScreenController Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<LoadingScreenController>();
                }
                if (_instance == null)
                {
                    var go = new GameObject("LoadingScreenController");
                    _instance = go.AddComponent<LoadingScreenController>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public bool IsLoading => _isLoading;

        public static bool IsChapterScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            return sceneName.IndexOf("Chapter1", StringComparison.OrdinalIgnoreCase) >= 0
                || sceneName.IndexOf("Chapter2", StringComparison.OrdinalIgnoreCase) >= 0
                || sceneName.IndexOf("Chapter3", StringComparison.OrdinalIgnoreCase) >= 0
                || sceneName.IndexOf("Chapter4", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static void LoadScene(string sceneName, bool onlyChapters1To4 = true, bool startOpaque = false)
        {
            if (string.IsNullOrEmpty(sceneName)) return;

            if (onlyChapters1To4 && !IsChapterScene(sceneName))
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            Instance.StartLoad(sceneName, -1, startOpaque);
        }

        public static void LoadScene(int buildIndex, bool startOpaque = false)
        {
            string sceneName = string.Empty;
            if (buildIndex >= 0 && buildIndex < SceneManager.sceneCountInBuildSettings)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(buildIndex);
                sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
            }
            Instance.StartLoad(sceneName, buildIndex, startOpaque);
        }

        public void ShowPreviewImmediate(string chapterSceneName, float progress)
        {
            EnsureUI();
            _isPreviewing = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;

            _rootPanel.SetActive(true);
            _canvasGroup.alpha = 1f;
            _stage3D.EnsureActive();
            BindRenderTextures();

            SetProgressVisual(Mathf.Clamp01(progress));
        }

        public void HidePreviewImmediate()
        {
            _isPreviewing = false;
            if (_rootPanel != null) _rootPanel.SetActive(false);
            if (_stage3D != null) _stage3D.SetPaused(true);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void StartLoad(string sceneName, int buildIndex, bool startOpaque)
        {
            if (_isLoading) return;
            _isPreviewing = false;
            StartCoroutine(LoadSceneAsyncRoutine(sceneName, buildIndex, startOpaque));
        }

        private void Update()
        {
            if (_rootPanel == null || !_rootPanel.activeSelf) return;
            if (!_isLoading && !_isPreviewing) return;

            BindRenderTextures();
        }

        private IEnumerator LoadSceneAsyncRoutine(string sceneName, int buildIndex, bool startOpaque)
        {
            _isLoading = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;

            EnsureUI();
            SetProgressVisual(0f);

            _rootPanel.SetActive(true);
            _canvasGroup.alpha = startOpaque ? 1f : 0f;
            _stage3D.EnsureActive();
            BindRenderTextures();

            if (!startOpaque)
            {
                float t = 0f;
                while (t < FadeDuration)
                {
                    t += Time.unscaledDeltaTime;
                    _canvasGroup.alpha = Mathf.Clamp01(t / FadeDuration);
                    yield return null;
                }
                _canvasGroup.alpha = 1f;
            }

            AsyncOperation op = !string.IsNullOrEmpty(sceneName)
                ? SceneManager.LoadSceneAsync(sceneName)
                : SceneManager.LoadSceneAsync(buildIndex);

            if (op == null)
            {
                Debug.LogError($"[LoadingScreenController] Failed to start AsyncOperation for scene '{sceneName}' (index {buildIndex}).");
                _rootPanel.SetActive(false);
                _stage3D.SetPaused(true);
                _isLoading = false;
                yield break;
            }

            op.allowSceneActivation = false;

            float elapsed = 0f;
            _displayProgress = 0f;

            while (!op.isDone)
            {
                elapsed += Time.unscaledDeltaTime;

                float loadRatio = Mathf.Clamp01(op.progress / 0.9f);
                float timeRatio = Mathf.Clamp01(elapsed / MinDisplayDuration);
                float targetProgress = op.progress >= 0.9f
                    ? timeRatio
                    : Mathf.Min(loadRatio, timeRatio * 0.96f);

                _displayProgress = Mathf.MoveTowards(_displayProgress, targetProgress, Time.unscaledDeltaTime * 1.45f);
                SetProgressVisual(_displayProgress);

                if (op.progress >= 0.9f && _displayProgress >= 0.995f && elapsed >= MinDisplayDuration)
                {
                    SetProgressVisual(1f);
                    op.allowSceneActivation = true;
                }

                yield return null;
            }

            SetProgressVisual(1f);
            yield return null;
            yield return new WaitForSecondsRealtime(0.15f);

            float fadeOutT = 0f;
            while (fadeOutT < FadeDuration)
            {
                fadeOutT += Time.unscaledDeltaTime;
                _canvasGroup.alpha = 1f - Mathf.Clamp01(fadeOutT / FadeDuration);
                yield return null;
            }

            _canvasGroup.alpha = 0f;
            _rootPanel.SetActive(false);
            if (_stage3D != null) _stage3D.SetPaused(true);
            _isLoading = false;
        }

        private void EnsureUI()
        {
            if (_rootPanel != null) return;

            var canvasGo = new GameObject("TearawayLoadingCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _rootPanel = new GameObject("LoadingRootPanel", typeof(RectTransform));
            _rootPanel.transform.SetParent(canvasGo.transform, false);
            SetStretch(_rootPanel.GetComponent<RectTransform>());
            _canvasGroup = _rootPanel.AddComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = true;

            // Pure black background matching reference art
            Image bgImg = _rootPanel.AddComponent<Image>();
            bgImg.color = Color.black;

            _stage3D = gameObject.GetComponent<LoadingScreen3DStage>();
            if (_stage3D == null) _stage3D = gameObject.AddComponent<LoadingScreen3DStage>();

            Sprite spArtwork = LoadSpriteOrFallback("UI/TearawayUI/Loading/loading_artwork_bg");
            Sprite spFrame = LoadSpriteOrFallback("UI/TearawayUI/Loading/loading_bar_frame");
            Sprite spFill = LoadSpriteOrFallback("UI/TearawayUI/Loading/loading_bar_fill");
            Sprite spSpeed = LoadSpriteOrFallback("UI/TearawayUI/Loading/loading_speed_lines");

            // 1. Exact Reference Artwork Background (Olly & Poly chasing flying pages)
            if (spArtwork != null)
            {
                var artObj = new GameObject("LoadingArtworkBackdrop", typeof(RectTransform));
                artObj.transform.SetParent(_rootPanel.transform, false);
                SetStretch(artObj.GetComponent<RectTransform>());
                Image artImg = artObj.AddComponent<Image>();
                artImg.sprite = spArtwork;
                artImg.preserveAspect = true;
                artImg.color = Color.white;
                artImg.raycastTarget = false;
            }

            // 2. Slanted Faceted Paper Progress Bar at exact mockup coordinates
            var barTrack = new GameObject("ProgressBarTrack", typeof(RectTransform));
            barTrack.transform.SetParent(_rootPanel.transform, false);
            SetCenter(barTrack.GetComponent<RectTransform>(), 0f, BarY, BarWidth, 38f);
            Image trackBgImg = barTrack.AddComponent<Image>();
            trackBgImg.color = Color.black;
            trackBgImg.raycastTarget = false;

            var fillObj = new GameObject("ProgressBarFill", typeof(RectTransform));
            fillObj.transform.SetParent(barTrack.transform, false);
            SetStretch(fillObj.GetComponent<RectTransform>());
            _fillImage = fillObj.AddComponent<Image>();
            if (spFill != null)
            {
                _fillImage.sprite = spFill;
                _fillImage.color = Color.white;
            }
            else
            {
                _fillImage.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            }
            _fillImage.type = Image.Type.Filled;
            _fillImage.fillMethod = Image.FillMethod.Horizontal;
            _fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            _fillImage.fillAmount = 0f;

            var frameObj = new GameObject("ProgressBarFrame", typeof(RectTransform));
            frameObj.transform.SetParent(_rootPanel.transform, false);
            SetCenter(frameObj.GetComponent<RectTransform>(), 0f, BarY, BarWidth + 46f, 64f);
            Image frameImg = frameObj.AddComponent<Image>();
            if (spFrame != null)
            {
                frameImg.sprite = spFrame;
                frameImg.color = Color.white;
                frameImg.preserveAspect = false;
            }
            else
            {
                frameImg.color = Color.white;
            }
            frameImg.raycastTarget = false;

            // 3. Animated Monochrome 3D Running Olly & Poly + Speed Lines RIGHT BESIDE Percentage
            var runnerGroup = new GameObject("RunnerNearPercentGroup", typeof(RectTransform));
            runnerGroup.transform.SetParent(_rootPanel.transform, false);
            _runnerNearPercentGroup = runnerGroup.GetComponent<RectTransform>();
            SetCenter(_runnerNearPercentGroup, RunnerMinX, RunnerY, 440f, 118f);

            var speedObj = new GameObject("SpeedLines", typeof(RectTransform));
            speedObj.transform.SetParent(_runnerNearPercentGroup, false);
            SetCenter(speedObj.GetComponent<RectTransform>(), -118f, -10f, 155f, 42f);
            Image speedImg = speedObj.AddComponent<Image>();
            if (spSpeed != null)
            {
                speedImg.sprite = spSpeed;
                speedImg.color = new Color(1f, 1f, 1f, 0.88f);
                speedImg.preserveAspect = true;
            }
            else
            {
                speedImg.color = new Color(1f, 1f, 1f, 0.35f);
            }

            var miniRunnerObj = new GameObject("MiniRunnersNearPercent3D", typeof(RectTransform));
            miniRunnerObj.transform.SetParent(_runnerNearPercentGroup, false);
            SetCenter(miniRunnerObj.GetComponent<RectTransform>(), -6f, 2f, 186f, 105f);
            _barRunnersImage = miniRunnerObj.AddComponent<RawImage>();
            _barRunnersImage.raycastTarget = false;
            _barRunnersImage.color = Color.white;

            _percentText = CreateTmp("ProgressPercentText", _runnerNearPercentGroup, 35f, FontStyles.Bold, new Color(0.95f, 0.95f, 0.95f, 1f), TextAlignmentOptions.Left);
            SetCenter(_percentText.GetComponent<RectTransform>(), 148f, -8f, 130f, 52f);
            _percentText.textWrappingMode = TextWrappingModes.NoWrap;
            _percentText.text = "0%";

            _rootPanel.SetActive(false);
        }

        private void BindRenderTextures()
        {
            if (_stage3D == null) return;
            RenderTexture rt = _stage3D.Texture;
            if (rt == null) return;

            if (_barRunnersImage != null && _barRunnersImage.texture != rt)
            {
                _barRunnersImage.texture = rt;
                _barRunnersImage.color = Color.white;
            }
        }

        private void SetProgressVisual(float progress01)
        {
            float p = Mathf.Clamp01(progress01);
            if (_fillImage != null)
            {
                _fillImage.fillAmount = p;
            }
            if (_runnerNearPercentGroup != null)
            {
                Vector2 pos = _runnerNearPercentGroup.anchoredPosition;
                pos.x = Mathf.Lerp(RunnerMinX, RunnerMaxX, p);
                _runnerNearPercentGroup.anchoredPosition = pos;
            }
            if (_percentText != null)
            {
                _percentText.text = $"{Mathf.RoundToInt(p * 100f)}%";
            }
        }

        private static Sprite LoadSpriteOrFallback(string resourcePath)
        {
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp != null) return sp;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            return null;
        }

        private static TMP_Text CreateTmp(string name, Transform parent, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF")
                ?? TMP_Settings.defaultFontAsset;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetStretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetCenter(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
