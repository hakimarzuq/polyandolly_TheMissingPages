using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PolyAndOlly.Lobby
{
    public enum JoinManagerMode
    {
        NewGame,
        Continue,
        Reassign
    }

    /// <summary>
    /// UI Panel managing the 3-column layout:
    /// Left = Poly Slot | Center = Device Pool (4 Fixed Rows) | Right = Olly Slot.
    /// Supports dynamic per-device prompts, 2D icons, and ghost rows in the center pool.
    /// </summary>
    public class JoinManagerPanel : MonoBehaviour
    {
        [Header("Columns Containers")]
        [SerializeField] private RectTransform polySlotAnchor;
        [SerializeField] private RectTransform centerPoolContainer;
        [SerializeField] private RectTransform ollySlotAnchor;

        [Header("4 Fixed Row Anchors in Center Column")]
        [SerializeField] private List<RectTransform> centerPoolRows = new List<RectTransform>();

        [Header("Character Cards Visuals")]
        [SerializeField] private Image polyCardBackground;
        [SerializeField] private RawImage polyPortraitImage;
        [SerializeField] private TMP_Text polyNameText;
        [SerializeField] private Image polyStatusBadgeBg;
        [SerializeField] private TMP_Text polyStatusText;
        [SerializeField] private GameObject polyEmptyPrompt;

        [Space(8)]
        [SerializeField] private Image ollyCardBackground;
        [SerializeField] private RawImage ollyPortraitImage;
        [SerializeField] private TMP_Text ollyNameText;
        [SerializeField] private Image ollyStatusBadgeBg;
        [SerializeField] private TMP_Text ollyStatusText;
        [SerializeField] private GameObject ollyEmptyPrompt;

        [Header("3D Idle Character Stage")]
        [SerializeField] private CoopCharacter3DStage character3DStage;

        [Header("Tearaway Badge Sprites")]
        [SerializeField] private Sprite badgeReadySprite;
        [SerializeField] private Sprite badgeWaitingSprite;

        [Header("Header & Instruction Texts")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private TMP_Text bottomStatusText;

        [Header("Action Buttons (Mouse/Gamepad Navigation)")]
        [SerializeField] private Button startButton;
        [SerializeField] private TMP_Text startButtonText;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text backButtonText;

        [Header("Chip View Prefab or Template")]
        [SerializeField] private GameObject chipViewTemplate;

        [Header("Icons")]
        [SerializeField] private Sprite gamepadSprite;
        [SerializeField] private Sprite keyboardSprite;

        private readonly Dictionary<string, DeviceChipView> _chipViews = new Dictionary<string, DeviceChipView>();
        private readonly List<DeviceChipView> _ghostViews = new List<DeviceChipView>();
        private JoinManagerMode _currentMode = JoinManagerMode.NewGame;
        private PolyAndOlly.UI.InputPromptMode? _lastBackPromptMode;

        public RectTransform PolySlotAnchor => polySlotAnchor;
        public RectTransform CenterPoolContainer => centerPoolContainer;
        public RectTransform OllySlotAnchor => ollySlotAnchor;
        public Button StartButton => startButton;
        public Button BackButton => backButton;

        public event Action<DeviceChip> OnRequestMoveLeft;
        public event Action<DeviceChip> OnRequestMoveRight;
        public event Action<DeviceChip> OnRequestReady;
        public event Action OnStartClicked;
        public event Action OnBackClicked;

        private void Awake()
        {
            if (startButton != null)
            {
                startButton.interactable = false;
                startButton.onClick.AddListener(() => OnStartClicked?.Invoke());
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(() => OnBackClicked?.Invoke());
            }

            if (chipViewTemplate != null)
            {
                chipViewTemplate.SetActive(false);
            }

            if (gamepadSprite == null)
                gamepadSprite = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("CoopJoin/coop_icon_gamepad");
            if (keyboardSprite == null)
                keyboardSprite = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("CoopJoin/coop_icon_keyboard");
            if (badgeReadySprite == null)
                badgeReadySprite = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("CoopJoin/coop_badge_green");
            if (badgeWaitingSprite == null)
                badgeWaitingSprite = PolyAndOlly.UI.TearawayHudThemeHelper.LoadSprite("CoopJoin/coop_badge_yellow");

            if (character3DStage == null)
                character3DStage = GetComponent<CoopCharacter3DStage>();

            EnsureCenterRows();
        }

        public void SetMode(JoinManagerMode mode)
        {
            if (titleText != null)
            {
                switch (mode)
                {
                    case JoinManagerMode.NewGame:
                        titleText.text = "NEW GAME - PILIH KARAKTER & KONTROL";
                        break;
                    case JoinManagerMode.Continue:
                        titleText.text = "CONTINUE - PILIH KARAKTER & KONTROL";
                        break;
                    case JoinManagerMode.Reassign:
                        titleText.text = "PENGATURAN KONTROL (PAUSE)";
                        break;
                }
            }

            if (startButtonText != null)
            {
                startButtonText.text = (mode == JoinManagerMode.Reassign) ? "TERAPKAN" : "MULAI PERMAINAN";
            }

            _currentMode = mode;
            UpdateDynamicBackButtonLabel(true);
        }

        private void Update()
        {
            UpdateDynamicBackButtonLabel(false);
        }

        private void UpdateDynamicBackButtonLabel(bool force = false)
        {
            if (backButtonText == null) return;
            PolyAndOlly.UI.InputPromptMode promptMode = PolyAndOlly.UI.ActiveInputDeviceTracker.GetSharedMenuMode();
            if (!force && _lastBackPromptMode.HasValue && _lastBackPromptMode.Value == promptMode)
            {
                return;
            }
            _lastBackPromptMode = promptMode;

            string keyTag = (promptMode == PolyAndOlly.UI.InputPromptMode.GamepadOnly) ? "[B]" : "[Esc]";
            backButtonText.text = (_currentMode == JoinManagerMode.Reassign)
                ? $"{keyTag} KEMBALI KE PAUSE"
                : $"{keyTag} KEMBALI";
        }

        public void SetLoadingFeedback(string message)
        {
            if (bottomStatusText != null)
            {
                bottomStatusText.text = $"<color=#39FF14><b>{message}</b></color>";
            }
            if (startButton != null)
            {
                startButton.interactable = false;
            }
        }

        private void EnsureCenterRows()
        {
            if (centerPoolRows == null) centerPoolRows = new List<RectTransform>();

            // Ensure 4 row anchors exist inside centerPoolContainer
            if (centerPoolContainer != null && centerPoolRows.Count < 4)
            {
                centerPoolRows.Clear();
                for (int i = 0; i < centerPoolContainer.childCount && centerPoolRows.Count < 4; i++)
                {
                    var childRt = centerPoolContainer.GetChild(i) as RectTransform;
                    if (childRt != null) centerPoolRows.Add(childRt);
                }
            }

            // Create ghost views for the 4 rows if missing
            while (_ghostViews.Count < 4)
            {
                int rowIdx = _ghostViews.Count;
                Transform parent = (rowIdx < centerPoolRows.Count && centerPoolRows[rowIdx] != null)
                    ? centerPoolRows[rowIdx]
                    : centerPoolContainer;

                GameObject ghostGo = (chipViewTemplate != null)
                    ? Instantiate(chipViewTemplate, parent)
                    : ProceduralChipViewBuilder.BuildChipGameObject(parent);

                ghostGo.name = $"GhostRow_{rowIdx}";
                var gView = ghostGo.GetComponent<DeviceChipView>();
                if (gView == null) gView = ghostGo.AddComponent<DeviceChipView>();
                gView.SetSprites(gamepadSprite, keyboardSprite);
                ghostGo.SetActive(false);
                _ghostViews.Add(gView);
            }
        }

        /// <summary>
        /// Synchronizes the active chip views with the registered chips list.
        /// </summary>
        public void SyncChips(IReadOnlyList<DeviceChip> chips)
        {
            EnsureCenterRows();

            var activeIds = new HashSet<string>();

            for (int i = 0; i < chips.Count; i++)
            {
                var chip = chips[i];
                activeIds.Add(chip.Id);

                if (!_chipViews.TryGetValue(chip.Id, out var view))
                {
                    view = CreateChipView(chip);
                    _chipViews[chip.Id] = view;
                }

                view.SetSprites(gamepadSprite, keyboardSprite);
                view.Initialize(chip);
            }

            // Remove destroyed chips
            var toRemove = new List<string>();
            foreach (var kvp in _chipViews)
            {
                if (!activeIds.Contains(kvp.Key))
                {
                    toRemove.Add(kvp.Key);
                    if (kvp.Value != null) Destroy(kvp.Value.gameObject);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                _chipViews.Remove(toRemove[i]);
            }
        }

        private DeviceChipView CreateChipView(DeviceChip chip)
        {
            GameObject go;
            if (chipViewTemplate != null)
            {
                go = Instantiate(chipViewTemplate, centerPoolContainer);
                go.SetActive(true);
            }
            else
            {
                go = ProceduralChipViewBuilder.BuildChipGameObject(centerPoolContainer);
            }

            go.name = $"ChipView_{chip.Id}";
            var view = go.GetComponent<DeviceChipView>();
            if (view == null) view = go.AddComponent<DeviceChipView>();

            view.SetSprites(gamepadSprite, keyboardSprite);
            view.OnClickMoveLeft += c => OnRequestMoveLeft?.Invoke(c);
            view.OnClickMoveRight += c => OnRequestMoveRight?.Invoke(c);
            view.OnClickReady += c => OnRequestReady?.Invoke(c);

            return view;
        }

        public DeviceChipView GetChipView(string chipId)
        {
            _chipViews.TryGetValue(chipId, out var view);
            return view;
        }

        /// <summary>
        /// Updates the 3 columns UI and the 4 stable center rows.
        /// </summary>
        public void UpdateSlotVisuals(PlayerSlotAssignment assignment)
        {
            if (assignment == null) return;
            EnsureCenterRows();

            // 1. UPDATE POLY CARD
            bool hasPoly = (assignment.PolyChip != null);
            bool polyReady = hasPoly && assignment.PolyChip.IsReady;
            if (polyEmptyPrompt != null) polyEmptyPrompt.SetActive(!hasPoly);
            if (polyStatusBadgeBg != null)
            {
                if (badgeReadySprite != null && badgeWaitingSprite != null)
                    polyStatusBadgeBg.sprite = polyReady ? badgeReadySprite : badgeWaitingSprite;
                polyStatusBadgeBg.color = hasPoly ? Color.white : new Color(0.92f, 0.88f, 0.80f, 0.85f);
            }
            if (polyStatusText != null)
            {
                if (!hasPoly)
                {
                    polyStatusText.text = "<color=#493627>MENUNGGU...</color>";
                }
                else if (polyReady)
                {
                    polyStatusText.text = "<color=#FFFBF0><b>SIAP!</b></color>";
                }
                else
                {
                    string prompt = DeviceChipView.GetDynamicReadyPrompt(assignment.PolyChip);
                    polyStatusText.text = $"<color=#241912><b>{prompt}</b></color>";
                }
            }

            // 2. UPDATE OLLY CARD
            bool hasOlly = (assignment.OllyChip != null);
            bool ollyReady = hasOlly && assignment.OllyChip.IsReady;
            if (ollyEmptyPrompt != null) ollyEmptyPrompt.SetActive(!hasOlly);
            if (ollyStatusBadgeBg != null)
            {
                if (badgeReadySprite != null && badgeWaitingSprite != null)
                    ollyStatusBadgeBg.sprite = ollyReady ? badgeReadySprite : badgeWaitingSprite;
                ollyStatusBadgeBg.color = hasOlly ? Color.white : new Color(0.92f, 0.88f, 0.80f, 0.85f);
            }
            if (ollyStatusText != null)
            {
                if (!hasOlly)
                {
                    ollyStatusText.text = "<color=#493627>MENUNGGU...</color>";
                }
                else if (ollyReady)
                {
                    ollyStatusText.text = "<color=#FFFBF0><b>SIAP!</b></color>";
                }
                else
                {
                    string prompt = DeviceChipView.GetDynamicReadyPrompt(assignment.OllyChip);
                    ollyStatusText.text = $"<color=#241912><b>{prompt}</b></color>";
                }
            }

            // Update 3D Idle Character Stage ready animation state
            if (character3DStage != null)
            {
                character3DStage.SetReadyStates(polyReady, ollyReady);
            }

            // 3. MAP DEVICES INTO 4 FIXED ROWS
            // Row 0: KB Profile 1 (WASD)
            // Row 1: KB Profile 2 (Panah)
            // Row 2: Gamepad 1
            // Row 3: Gamepad 2
            DeviceChip chipKb1 = null;
            DeviceChip chipKb2 = null;
            var gamepadChips = new List<DeviceChip>();

            for (int i = 0; i < assignment.Chips.Count; i++)
            {
                var c = assignment.Chips[i];
                if (c.SourceType == InputSourceType.KeyboardProfile1) chipKb1 = c;
                else if (c.SourceType == InputSourceType.KeyboardProfile2) chipKb2 = c;
                else if (c.IsGamepad) gamepadChips.Add(c);
            }

            DeviceChip[] rowChips = new DeviceChip[4];
            rowChips[0] = chipKb1;
            rowChips[1] = chipKb2;
            rowChips[2] = gamepadChips.Count > 0 ? gamepadChips[0] : null;
            rowChips[3] = gamepadChips.Count > 1 ? gamepadChips[1] : null;

            // 4. POSITION ACTIVE CHIPS AND UPDATE 4 GHOST / PLACEHOLDER ROWS
            for (int r = 0; r < 4; r++)
            {
                var chip = rowChips[r];
                var rowAnchor = (r < centerPoolRows.Count && centerPoolRows[r] != null) ? centerPoolRows[r] : centerPoolContainer;
                var ghost = (r < _ghostViews.Count) ? _ghostViews[r] : null;

                if (chip != null && _chipViews.TryGetValue(chip.Id, out var activeView) && activeView != null)
                {
                    activeView.SetSprites(gamepadSprite, keyboardSprite);

                    if (chip.Location == ChipLocation.Center)
                    {
                        // Active chip sits in center row
                        activeView.SetTargetAnchor(rowAnchor);
                        activeView.gameObject.SetActive(true);
                        activeView.UpdateDisplay();

                        if (ghost != null) ghost.gameObject.SetActive(false);
                    }
                    else
                    {
                        // Active chip sits in Poly or Olly column
                        Transform charSlot = (chip.Location == ChipLocation.Poly) ? polySlotAnchor : ollySlotAnchor;
                        activeView.SetTargetAnchor(charSlot);
                        activeView.gameObject.SetActive(true);
                        activeView.UpdateDisplay();

                        // In the center row, show ghost placeholder
                        if (ghost != null)
                        {
                            ghost.transform.SetParent(rowAnchor, false);
                            ghost.gameObject.SetActive(true);
                            string assignee = (chip.Location == ChipLocation.Poly) ? "Poly" : "Olly";
                            ghost.Initialize(chip);
                            ghost.SetGhostState(true, assignee);
                        }
                    }
                }
                else
                {
                    // No physical device connected for this row (e.g. Gamepad 1 or Gamepad 2 unplugged)
                    if (ghost != null)
                    {
                        ghost.transform.SetParent(rowAnchor, false);
                        ghost.gameObject.SetActive(true);
                        string devName = (r == 2) ? "Gamepad 1" : "Gamepad 2";
                        ghost.SetDisconnectedState(true, devName);
                    }
                }
            }

            // 5. START BUTTON & BOTTOM STATUS BAR
            bool canStart = assignment.CanStart;
            if (startButton != null)
            {
                startButton.interactable = canStart;
            }

            if (bottomStatusText != null)
            {
                if (canStart)
                {
                    bottomStatusText.text = "<color=#B8FF9E><b>KEDUA PLAYER SIAP! Klik [MULAI] atau tekan Ready lagi</b></color>";
                }
                else if (hasPoly && hasOlly)
                {
                    string p1Btn = GetButtonPromptShort(assignment.PolyChip);
                    string p2Btn = GetButtonPromptShort(assignment.OllyChip);
                    bottomStatusText.text = $"<color=#FFE680>Poly: Tekan [{p1Btn}]  |  Olly: Tekan [{p2Btn}] untuk READY!</color>";
                }
                else
                {
                    bottomStatusText.text = "<color=#FAF4E6>Geser perangkat ke kiri (Poly) atau kanan (Olly) — kedua karakter wajib terisi</color>";
                }
            }
        }

        private string GetButtonPromptShort(DeviceChip chip)
        {
            if (chip == null) return "Ready";
            switch (chip.SourceType)
            {
                case InputSourceType.KeyboardProfile1: return "Space";
                case InputSourceType.KeyboardProfile2: return "Enter";
                case InputSourceType.GamepadDevice: return "A";
                default: return "Ready";
            }
        }
    }
}
