using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using PolyAndOlly.Lobby;
using PolyAndOlly.UI;
using Chapter1.StudyMonument;

namespace PolyAndOlly.Audio
{
    /// <summary>
    /// Attaches Tearaway-style paper, wood, and stamp feedback across all UI systems
    /// without conflicting with MenuNavigator's custom EventTrigger cleanup.
    /// </summary>
    public class UIAudioBinder : MonoBehaviour
    {
        private static UIAudioBinder _instance;
        private readonly HashSet<Object> _hookedObjects = new HashSet<Object>();
        private bool _pauseHooked = false;
        private float _scanTimer = 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureActive();
        }

        public static void EnsureActive()
        {
            if (_instance != null) return;
            var existing = FindAnyObjectByType<UIAudioBinder>();
            if (existing != null)
            {
                _instance = existing;
                DontDestroyOnLoad(existing.gameObject);
                return;
            }
            var go = new GameObject("PolyAndOlly_UIAudioBinder");
            _instance = go.AddComponent<UIAudioBinder>();
            DontDestroyOnLoad(go);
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
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_instance == this) _instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ScanAndHookAllUI();
        }

        private void Start()
        {
            ScanAndHookAllUI();
        }

        private void Update()
        {
            // Periodically catch dynamically spawned canvases (PauseMenu, StudyGuide, TutorialGuide, Victory)
            _scanTimer += Time.unscaledDeltaTime;
            if (_scanTimer >= 0.65f)
            {
                _scanTimer = 0f;
                ScanAndHookAllUI();
            }
        }

        public void ScanAndHookAllUI()
        {
            if (AudioManager.Library == null) return;

            HookNavigators();
            HookSettingsPanels();
            HookJoinManagers();
            HookPauseControllers();
            HookStudyAndJournal();
            HookAllCanvasButtonsAndSliders();
        }

        private void HookNavigators()
        {
            var navs = FindObjectsByType<MenuNavigator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var nav in navs)
            {
                if (nav == null || !_hookedObjects.Add(nav)) continue;

                nav.OnSelectionChanged += _ => AudioManager.Library?.uiHover?.Play();
                nav.OnBackTriggered += () => AudioManager.Library?.uiBack?.Play();
            }
        }

        private void HookSettingsPanels()
        {
            var panels = FindObjectsByType<SettingsPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sp in panels)
            {
                if (sp == null || !_hookedObjects.Add(sp)) continue;

                sp.OnBackClicked += () => AudioManager.Library?.uiBack?.Play();

                // Hook tab header buttons specifically for spiral tab flip sound
                foreach (var btn in sp.GetComponentsInChildren<Button>(true))
                {
                    if (btn == null || !_hookedObjects.Add(btn)) continue;

                    string bName = btn.gameObject.name.ToLowerInvariant();
                    btn.onClick.AddListener(() =>
                    {
                        if (bName.Contains("tab"))
                            AudioManager.Library?.uiTabFlip?.Play();
                        else if (bName.Contains("back") || bName.Contains("kembali"))
                            AudioManager.Library?.uiBack?.Play();
                        else
                            AudioManager.Library?.uiClick?.Play();
                    });
                }
            }
        }

        private void HookJoinManagers()
        {
            var jms = FindObjectsByType<JoinManagerController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var jm in jms)
            {
                if (jm == null || !_hookedObjects.Add(jm)) continue;

                jm.OnBackRequested += () => AudioManager.Library?.uiBack?.Play();
                jm.OnReassignFinished += () => AudioManager.Library?.uiStampConfirm?.Play();

                var tracker = jm.gameObject.AddComponent<JoinLobbyAudioTracker>();
                tracker.Bind(jm);
            }
        }

        private void HookPauseControllers()
        {
            if (!_pauseHooked)
            {
                _pauseHooked = true;
                PauseMenuController.OnPauseStateChanged += HandlePauseAudioCue;
            }
        }

        private static void HandlePauseAudioCue(bool paused)
        {
            if (paused) AudioManager.Library?.uiDialogOpen?.Play();
            else AudioManager.Library?.uiDialogClose?.Play();
        }

        private void HookStudyAndJournal()
        {
            var journals = FindObjectsByType<JournalPanelUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var j in journals)
            {
                if (j == null || !_hookedObjects.Add(j)) continue;
                j.OnBackRequested += () => AudioManager.Library?.uiBack?.Play();
            }

            var confirms = FindObjectsByType<ConfirmDialog>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in confirms)
            {
                if (c == null || !_hookedObjects.Add(c)) continue;
                c.OnConfirmed += () => AudioManager.Library?.uiStampConfirm?.Play();
                c.OnCancelled += () => AudioManager.Library?.uiBack?.Play();
            }
        }

        private void HookAllCanvasButtonsAndSliders()
        {
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var btn in buttons)
            {
                if (btn == null || !_hookedObjects.Add(btn)) continue;

                bool managedByBookUi =
                    btn.GetComponentInParent<JournalPanelUI>(true) != null ||
                    btn.GetComponentInParent<GeometryStudyGuideUI>(true) != null ||
                    btn.GetComponentInParent<TutorialGuideUI>(true) != null;

                if (!managedByBookUi)
                {
                    string n = btn.gameObject.name.ToLowerInvariant();
                    btn.onClick.AddListener(() =>
                    {
                        if (n.Contains("prev") || n.Contains("next") || n.Contains("page") || n.Contains("geser"))
                            AudioManager.Library?.uiPageTurn?.Play();
                        else if (n.Contains("tab"))
                            AudioManager.Library?.uiTabFlip?.Play();
                        else if (n.Contains("back") || n.Contains("close") || n.Contains("tutup") || n.Contains("cancel") || n.Contains("batal"))
                            AudioManager.Library?.uiBack?.Play();
                        else if (n.Contains("newgame") || n.Contains("continue") || n.Contains("start") || n.Contains("mulai") || n.Contains("confirm") || n.Contains("replay"))
                            AudioManager.Library?.uiStampConfirm?.Play();
                        else
                            AudioManager.Library?.uiClick?.Play();
                    });
                }

                // Lightweight pointer-enter without EventTrigger so MenuNavigator won't strip it
                if (btn.GetComponent<UIHoverAudioHook>() == null)
                {
                    btn.gameObject.AddComponent<UIHoverAudioHook>();
                }
            }

            var sliders = FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sl in sliders)
            {
                if (sl == null || !_hookedObjects.Add(sl)) continue;

                float lastNotifiedVal = sl.value;
                sl.onValueChanged.AddListener(v =>
                {
                    if (Mathf.Abs(v - lastNotifiedVal) >= 0.025f)
                    {
                        lastNotifiedVal = v;
                        AudioManager.Library?.uiSliderTick?.Play();
                    }
                });
            }
        }
    }

    public class UIHoverAudioHook : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            var sel = GetComponent<Selectable>();
            if (sel != null && !sel.interactable) return;
            AudioManager.Library?.uiHover?.Play();
        }
    }

    public class JoinLobbyAudioTracker : MonoBehaviour
    {
        private JoinManagerController _controller;
        private readonly Dictionary<string, (ChipLocation loc, bool ready)> _prev = new Dictionary<string, (ChipLocation, bool)>();
        private bool _wasCanStart = false;

        public void Bind(JoinManagerController controller)
        {
            _controller = controller;
            if (_controller == null || _controller.Assignment == null) return;

            Snapshot();
            _controller.Assignment.OnChanged += HandleAssignmentChanged;
            _controller.Assignment.OnMoveBlocked += _ => AudioManager.Library?.uiLobbyChipBlocked?.Play();
            _controller.Assignment.OnReadyToStart += () => AudioManager.Library?.uiLobbyAllReadyStart?.Play();
        }

        private void Snapshot()
        {
            if (_controller == null || _controller.Assignment == null) return;
            _prev.Clear();
            var chips = _controller.Assignment.Chips;
            for (int i = 0; i < chips.Count; i++)
            {
                _prev[chips[i].Id] = (chips[i].Location, chips[i].IsReady);
            }
            _wasCanStart = _controller.Assignment.CanStart;
        }

        private void HandleAssignmentChanged()
        {
            if (_controller == null || _controller.Assignment == null) return;
            var chips = _controller.Assignment.Chips;
            bool playedMove = false;

            for (int i = 0; i < chips.Count; i++)
            {
                var c = chips[i];
                if (_prev.TryGetValue(c.Id, out var old))
                {
                    if (!old.ready && c.IsReady)
                    {
                        if (c.Location == ChipLocation.Poly) AudioManager.Library?.uiLobbyReadyPoly?.Play();
                        else if (c.Location == ChipLocation.Olly) AudioManager.Library?.uiLobbyReadyOlly?.Play();
                    }
                    else if (old.ready && !c.IsReady)
                    {
                        AudioManager.Library?.uiBack?.Play();
                    }
                    else if (old.loc != c.Location && !playedMove)
                    {
                        playedMove = true;
                        AudioManager.Library?.uiLobbyChipMove?.Play();
                    }
                }
            }

            if (!_wasCanStart && _controller.Assignment.CanStart)
            {
                AudioManager.Library?.uiLobbyAllReadyStart?.Play();
            }
            Snapshot();
        }
    }
}
