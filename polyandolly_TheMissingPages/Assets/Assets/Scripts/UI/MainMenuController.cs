using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PolyAndOlly.Core;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Master Controller for the SC_MainMenu scene.
    /// Manages New Game (with overwrite confirmation), Continue (gated by save),
    /// Settings navigation, and Exit.
    /// Transitions smoothly into JoinManagerController (Join & Character Select).
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Main Menu View Container")]
        [SerializeField] private GameObject menuContainer;
        [SerializeField] private MenuNavigator menuNavigator;

        [Header("Main Menu Buttons")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueButtonText;
        [SerializeField] private Button settingButton;
        [SerializeField] private Button exitButton;

        [Header("Sub-Panels")]
        [SerializeField] private JoinManagerController joinManager;
        [SerializeField] private ConfirmDialog confirmDialog;
        [SerializeField] private GameObject settingsPanel;

        [Header("Chapter Scene Routing")]
        [Tooltip("Default scene loaded when starting a New Game (or fallback if Continue has no chapterScene).")]
        [SerializeField] private string chapter1SceneName = "SC_Chapter1-Revisi";

        public string Chapter1SceneName
        {
            get => string.IsNullOrEmpty(chapter1SceneName) ? "SC_Chapter1-Revisi" : chapter1SceneName;
            set => chapter1SceneName = value;
        }

        private void Awake()
        {
            if (newGameButton != null) newGameButton.onClick.AddListener(HandleNewGameClicked);
            if (continueButton != null) continueButton.onClick.AddListener(HandleContinueClicked);
            if (settingButton != null) settingButton.onClick.AddListener(HandleSettingClicked);
            if (exitButton != null) exitButton.onClick.AddListener(HandleExitClicked);

            if (joinManager != null)
            {
                joinManager.OnBackRequested += HandleJoinManagerBack;
                joinManager.gameObject.SetActive(false);
            }

            if (confirmDialog != null)
            {
                confirmDialog.gameObject.SetActive(false);
            }

            if (settingsPanel != null)
            {
                var sp = settingsPanel.GetComponent<SettingsPanel>();
                if (sp != null)
                {
                    sp.OnBackClicked += CloseSettings;
                }
                settingsPanel.SetActive(false);
            }
        }

        private void Start()
        {
            RefreshSaveState();
        }

        private void OnEnable()
        {
            RefreshSaveState();
        }

        public void RefreshSaveState()
        {
            bool hasSave = SaveService.HasSave();
            if (continueButton != null)
            {
                continueButton.interactable = hasSave;
            }

            if (continueButtonText != null)
            {
                continueButtonText.text = hasSave
                    ? "LANJUTKAN"
                    : "LANJUTKAN <size=56%><color=#CBD5E1>(KOSONG)</color></size>";
            }

            if (continueButton != null)
            {
                CanvasGroup cg = continueButton.GetComponent<CanvasGroup>();
                if (cg == null) cg = continueButton.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = hasSave ? 1f : 0.65f;
            }

            if (menuNavigator != null)
            {
                // Prefer Continue button if save exists, otherwise New Game
                menuNavigator.SelectFirstValidButton(hasSave ? 1 : 0);
            }
        }

        private void HandleNewGameClicked()
        {
            string targetScene = Chapter1SceneName;

            if (SaveService.HasSave())
            {
                if (confirmDialog != null)
                {
                    if (menuContainer != null) menuContainer.SetActive(false);
                    confirmDialog.Show(
                        "MULAI GAME BARU?",
                        "Anda setuju untuk menghapus progress sebelumnya dan mengulang dari awal?",
                        onConfirm: () =>
                        {
                            SaveService.DeleteSave();
                            OpenJoinManager(JoinManagerMode.NewGame, targetScene);
                        },
                        onCancel: () =>
                        {
                            if (menuContainer != null) menuContainer.SetActive(true);
                            if (menuNavigator != null) menuNavigator.SelectFirstValidButton(0);
                        }
                    );
                }
                else
                {
                    // Fallback if dialog wasn't assigned
                    SaveService.DeleteSave();
                    OpenJoinManager(JoinManagerMode.NewGame, targetScene);
                }
            }
            else
            {
                Chapter1.StudyMonument.StudyJournalManager.ClearJournal();
                OpenJoinManager(JoinManagerMode.NewGame, targetScene);
            }
        }

        private void HandleContinueClicked()
        {
            if (!SaveService.HasSave()) return;

            var save = SaveService.Load();
            string chapter = (save != null && !string.IsNullOrEmpty(save.chapterScene))
                ? save.chapterScene
                : Chapter1SceneName;

            OpenJoinManager(JoinManagerMode.Continue, chapter);
        }

        private void HandleSettingClicked()
        {
            if (settingsPanel != null)
            {
                menuContainer.SetActive(false);
                settingsPanel.SetActive(true);
            }
            else
            {
                Debug.Log("<color=yellow>[MainMenuController]</color> Settings panel will be fully wired in Stage 6.");
            }
        }

        public void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            menuContainer.SetActive(true);
            if (menuNavigator != null) menuNavigator.SelectFirstValidButton(2);
        }

        private void HandleExitClicked()
        {
            Debug.Log("<color=yellow>[MainMenuController]</color> Exiting game application...");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OpenJoinManager(JoinManagerMode mode, string chapterScene)
        {
            if (menuContainer != null) menuContainer.SetActive(false);
            if (confirmDialog != null) confirmDialog.gameObject.SetActive(false);

            if (joinManager != null)
            {
                joinManager.gameObject.SetActive(true);
                joinManager.SetupMode(mode, chapterScene);
            }
        }

        private void HandleJoinManagerBack()
        {
            if (joinManager != null) joinManager.gameObject.SetActive(false);
            if (menuContainer != null) menuContainer.SetActive(true);

            RefreshSaveState();
        }
    }
}
