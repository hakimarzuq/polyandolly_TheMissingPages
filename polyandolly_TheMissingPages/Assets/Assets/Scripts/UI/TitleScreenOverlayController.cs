using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Orchestrates the opening Press Any Key overlay and seamless transition to MainMenuPanel
    /// inside SC_MainMenu while keeping the 3D diorama scene (SC_MainMenu_Backdrop3D) loaded additively.
    /// </summary>
    public class TitleScreenOverlayController : MonoBehaviour
    {
        [Header("Additive 3D Backdrop")]
        [SerializeField] private string backdropSceneName = "SC_MainMenu_Backdrop3D";

        [Header("UI Panels")]
        [SerializeField] private GameObject pressAnyKeyPanel;
        [SerializeField] private CanvasGroup pressAnyKeyCanvasGroup;
        [SerializeField] private RectTransform promptBannerTransform;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private CanvasGroup mainMenuCanvasGroup;
        [SerializeField] private MainMenuController mainMenuController;

        [Header("Timing")]
        [SerializeField] private float inputGraceSeconds = 0.35f;
        [SerializeField] private float fadeDuration = 0.28f;

        private MainMenuBackdropController _backdropController;
        private float _unlockTime;
        private bool _hasEnteredMenu;
        private bool _isTransitioning;
        private Vector3 _promptBaseScale = Vector3.one;

        private void Awake()
        {
            EnsureBackdropLoaded();

            if (promptBannerTransform != null)
            {
                _promptBaseScale = promptBannerTransform.localScale;
            }

            if (pressAnyKeyPanel != null)
            {
                pressAnyKeyPanel.SetActive(true);
            }
            if (pressAnyKeyCanvasGroup != null)
            {
                pressAnyKeyCanvasGroup.alpha = 1f;
                pressAnyKeyCanvasGroup.interactable = true;
                pressAnyKeyCanvasGroup.blocksRaycasts = true;
            }

            if (mainMenuPanel != null)
            {
                mainMenuPanel.SetActive(false);
            }
            if (mainMenuCanvasGroup != null)
            {
                mainMenuCanvasGroup.alpha = 0f;
            }

            _unlockTime = Time.unscaledTime + inputGraceSeconds;
        }

        private void Start()
        {
            ResolveBackdropController();
        }

        private void Update()
        {
            if (_hasEnteredMenu || _isTransitioning) return;

            // Gentle papercraft pulse on prompt banner
            if (promptBannerTransform != null)
            {
                float pulse = 1.0f + Mathf.Sin(Time.unscaledTime * 2.6f) * 0.025f;
                promptBannerTransform.localScale = _promptBaseScale * pulse;
            }

            if (Time.unscaledTime < _unlockTime) return;

            if (WasAnyContinueInputPressed())
            {
                StartCoroutine(TransitionToMainMenuRoutine());
            }
        }

        private void EnsureBackdropLoaded()
        {
            if (string.IsNullOrEmpty(backdropSceneName)) return;

            Scene existing = SceneManager.GetSceneByName(backdropSceneName);
            if (!existing.isLoaded)
            {
                SceneManager.LoadScene(backdropSceneName, LoadSceneMode.Additive);
            }
        }

        private void ResolveBackdropController()
        {
            if (_backdropController == null)
            {
                _backdropController = FindFirstObjectByType<MainMenuBackdropController>();
            }
            if (_backdropController != null)
            {
                _backdropController.SetMainMenuActive(_hasEnteredMenu);
            }
        }

        private static bool WasAnyContinueInputPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            if (Mouse.current != null &&
                (Mouse.current.leftButton.wasPressedThisFrame ||
                 Mouse.current.rightButton.wasPressedThisFrame ||
                 Mouse.current.middleButton.wasPressedThisFrame))
            {
                return true;
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null) continue;

                if (pad.buttonSouth.wasPressedThisFrame ||
                    pad.buttonEast.wasPressedThisFrame ||
                    pad.buttonWest.wasPressedThisFrame ||
                    pad.buttonNorth.wasPressedThisFrame ||
                    pad.startButton.wasPressedThisFrame ||
                    pad.selectButton.wasPressedThisFrame ||
                    pad.leftShoulder.wasPressedThisFrame ||
                    pad.rightShoulder.wasPressedThisFrame ||
                    pad.dpad.up.wasPressedThisFrame ||
                    pad.dpad.down.wasPressedThisFrame ||
                    pad.dpad.left.wasPressedThisFrame ||
                    pad.dpad.right.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        public void EnterMainMenuImmediate()
        {
            if (_hasEnteredMenu) return;
            StopAllCoroutines();
            _hasEnteredMenu = true;
            _isTransitioning = false;
            ResolveBackdropController();

            if (pressAnyKeyCanvasGroup != null)
            {
                pressAnyKeyCanvasGroup.alpha = 0f;
                pressAnyKeyCanvasGroup.interactable = false;
                pressAnyKeyCanvasGroup.blocksRaycasts = false;
            }
            if (pressAnyKeyPanel != null) pressAnyKeyPanel.SetActive(false);

            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
            if (mainMenuCanvasGroup != null) mainMenuCanvasGroup.alpha = 1f;
            if (mainMenuController != null) mainMenuController.RefreshSaveState();
        }

        private IEnumerator TransitionToMainMenuRoutine()
        {
            _isTransitioning = true;
            _hasEnteredMenu = true;

            ResolveBackdropController();

            if (pressAnyKeyCanvasGroup != null)
            {
                pressAnyKeyCanvasGroup.interactable = false;
                pressAnyKeyCanvasGroup.blocksRaycasts = false;
            }

            float half = Mathf.Max(0.05f, fadeDuration * 0.5f);
            if (pressAnyKeyCanvasGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < half)
                {
                    elapsed += Time.unscaledDeltaTime;
                    pressAnyKeyCanvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / half);
                    yield return null;
                }
                pressAnyKeyCanvasGroup.alpha = 0f;
            }

            if (pressAnyKeyPanel != null)
            {
                pressAnyKeyPanel.SetActive(false);
            }

            if (mainMenuPanel != null)
            {
                mainMenuPanel.SetActive(true);
            }
            if (mainMenuController != null)
            {
                mainMenuController.RefreshSaveState();
            }

            if (mainMenuCanvasGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < half)
                {
                    elapsed += Time.unscaledDeltaTime;
                    mainMenuCanvasGroup.alpha = Mathf.Clamp01(elapsed / half);
                    yield return null;
                }
                mainMenuCanvasGroup.alpha = 1f;
            }

            _isTransitioning = false;
        }
    }
}
