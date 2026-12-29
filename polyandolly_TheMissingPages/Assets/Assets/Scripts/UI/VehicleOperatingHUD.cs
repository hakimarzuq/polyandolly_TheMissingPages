using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using PolyAndOlly.Cameras;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// HUD Operasional Kendaraan Terstandarisasi (Screen-Space Overlay, Bawah-Tengah Layar).
    /// Digunakan bersama untuk Catapult dan Balapan Babi (Pig Ride).
    /// Menyajikan instruksi aksi sangat ringkas (1-2 kata per fungsi) dan dinamis mengikuti
    /// perangkat controller/keyboard yang aktif digunakan pemain.
    /// Mendukung dynamic viewport positioning pada mode split-screen (X: 0.25 untuk Poly / P1).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class VehicleOperatingHUD : MonoBehaviour
    {
        private static VehicleOperatingHUD _instance;

        public static bool HasInstance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindFirstObjectByType<VehicleOperatingHUD>();
                }
                return _instance != null;
            }
        }

        public static VehicleOperatingHUD Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindFirstObjectByType<VehicleOperatingHUD>();
                    if (_instance == null)
                    {
                        var go = new GameObject("VehicleOperatingHUD");
                        _instance = go.AddComponent<VehicleOperatingHUD>();
                    }
                }
                return _instance;
            }
        }

        [Header("UI References")]
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private RectTransform pillContainer;
        [SerializeField] private TextMeshProUGUI hudTmp;
        [SerializeField] private Image pillBackground;
        [SerializeField] private Outline pillOutline;

        private sealed class FigcraftCapsulePanel
        {
            public RectTransform root;
            public Image outerKraft;
            public TextMeshProUGUI actionText;
        }

        private FigcraftCapsulePanel _polyCapsulePanel;
        private FigcraftCapsulePanel _ollyCapsulePanel;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureUIHierarchy();
        }

        public static void ResetInstance() => _instance = null;

        public float DetermineTargetAnchorX(BasePlayerController driver)
        {
            float targetAnchorX = 0.5f;

            if (driver == null)
            {
                return 0.5f;
            }

            var splitScreen = DynamicSplitScreen.Instance;
            bool isSplitting = false;
            bool polyOnLeft = true;

            if (splitScreen != null)
            {
                isSplitting = !splitScreen.IsMerged;
                polyOnLeft = splitScreen.IsPolyOnLeft;
            }
            else
            {
                var polyCamObj = GameObject.Find("Poly Camera");
                if (polyCamObj != null)
                {
                    var cam = polyCamObj.GetComponent<Camera>();
                    if (cam != null && cam.isActiveAndEnabled && cam.rect.width < 0.9f)
                    {
                        isSplitting = true;
                    }
                }
            }

            if (isSplitting)
            {
                bool isOlly = (driver is OllyController) || (driver.Type == PlayerType.Olly);
                if (isOlly)
                {
                    targetAnchorX = polyOnLeft ? 0.75f : 0.25f;
                }
                else
                {
                    targetAnchorX = polyOnLeft ? 0.25f : 0.75f;
                }
            }
            else
            {
                targetAnchorX = 0.5f;
            }

            return targetAnchorX;
        }

        private void UpdatePillPosition(BasePlayerController driver)
        {
            if (pillContainer == null) return;

            float targetAnchorX = DetermineTargetAnchorX(driver);

            pillContainer.anchorMin = new Vector2(targetAnchorX, 0f);
            pillContainer.anchorMax = new Vector2(targetAnchorX, 0f);
            pillContainer.pivot = new Vector2(0.5f, 0f);
            pillContainer.anchoredPosition = new Vector2(0f, 36f);
        }

        private void EnsureUIHierarchy()
        {
            if (_instance == null)
            {
                _instance = this;
            }

            if (hudCanvas != null && pillContainer != null && hudTmp != null) return;

            // 1. Root Canvas Overlay
            hudCanvas = GetComponent<Canvas>();
            if (hudCanvas == null) hudCanvas = gameObject.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.overrideSorting = true;
            hudCanvas.sortingOrder = 140; // Di atas SplitScreenUI (0), di bawah DeviceSelectOverlay (150)

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster == null) raycaster = gameObject.AddComponent<GraphicRaycaster>();

            // 2. Pill Container (Bottom-Center / Dynamic Viewport)
            if (pillContainer == null)
            {
                var existing = transform.Find("HUD_BottomPill");
                if (existing != null)
                {
                    pillContainer = existing.GetComponent<RectTransform>();
                }
                else
                {
                    // PENTING: Sertakan typeof(RectTransform) pada konstruktor GameObject
                    var containerGo = new GameObject("HUD_BottomPill", typeof(RectTransform), typeof(Image), typeof(Outline));
                    containerGo.transform.SetParent(transform, false);
                    pillContainer = containerGo.GetComponent<RectTransform>();
                }
            }

            UpdatePillPosition(null);
            pillContainer.sizeDelta = new Vector2(560f, 44f);

            pillBackground = pillContainer.GetComponent<Image>();
            if (pillBackground != null)
            {
                Sprite paperStrip = TearawayHudThemeHelper.LoadSprite("InGameHUD/hud_strip_orange");
                if (paperStrip != null)
                {
                    pillBackground.sprite = paperStrip;
                    pillBackground.color = Color.white;
                }
                else
                {
                    pillBackground.color = new Color(0.24f, 0.16f, 0.10f, 0.94f);
                }
                pillBackground.raycastTarget = false;
            }

            pillOutline = pillContainer.GetComponent<Outline>();
            if (pillOutline != null)
            {
                pillOutline.effectColor = new Color(0.98f, 0.94f, 0.84f, 0.45f);
                pillOutline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            // 3. Text Label inside Pill
            if (hudTmp == null)
            {
                var textTransform = pillContainer.Find("HUD_Label");
                if (textTransform != null)
                {
                    hudTmp = textTransform.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    // PENTING: Sertakan typeof(RectTransform) dan typeof(TextMeshProUGUI)
                    var textGo = new GameObject("HUD_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                    textGo.transform.SetParent(pillContainer, false);
                    var textRt = textGo.GetComponent<RectTransform>();
                    textRt.anchorMin = Vector2.zero;
                    textRt.anchorMax = Vector2.one;
                    textRt.offsetMin = new Vector2(16f, 0f);
                    textRt.offsetMax = new Vector2(-16f, 0f);

                    hudTmp = textGo.GetComponent<TextMeshProUGUI>();
                }
            }

            var fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null)
            {
                hudTmp.font = fontAsset;
                hudTmp.fontSharedMaterial = fontAsset.material;
            }
            else if (TMP_Settings.defaultFontAsset != null)
            {
                hudTmp.font = TMP_Settings.defaultFontAsset;
                hudTmp.fontSharedMaterial = TMP_Settings.defaultFontAsset.material;
            }
            hudTmp.UpdateFontAsset();
            hudTmp.SetAllDirty();

            hudTmp.alignment = TextAlignmentOptions.Center;
            hudTmp.fontSize = 17.5f;
            hudTmp.fontStyle = FontStyles.Bold;
            hudTmp.textWrappingMode = TextWrappingModes.NoWrap;
            hudTmp.color = Color.white;
            hudTmp.raycastTarget = false;

            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0)
            {
                gameObject.layer = uiLayer;
                pillContainer.gameObject.layer = uiLayer;
                hudTmp.gameObject.layer = uiLayer;
            }

            pillContainer.gameObject.SetActive(false);
        }

        /// <summary>
        /// Menampilkan HUD operasional Catapult di bawah-tengah layar viewport pengemudi.
        /// Format aksi ringkas: Geser • Sudut • Tembak • Turun
        /// </summary>
        public void ShowCatapultHUD(bool isLoaded, BasePlayerController driver)
        {
            EnsureUIHierarchy();
            if (hudTmp == null || pillContainer == null) return;

            UpdatePillPosition(driver);

            bool isPad = IsGamepad(driver, 0);
            bool isP2Kb = IsKeyboardProfile2(driver);

            string steerAction;
            string angleAction;
            string fireAction;
            string dismountAction;

            if (isPad)
            {
                steerAction = "<color=#FFDF59><b>LS</b></color> Geser";
                angleAction = "<color=#FFDF59><b>LS ↕</b></color> Sudut";
                fireAction = isLoaded ? "<color=#FFDF59><b>[A] Tembak</b></color>" : "<color=#888888>(Tunggu Batu)</color>";
                dismountAction = "<color=#FFDF59><b>[X]</b></color> Turun";
            }
            else if (isP2Kb)
            {
                steerAction = "<color=#FFDF59><b>[←][→]</b></color> Geser";
                angleAction = "<color=#FFDF59><b>[↑][↓]</b></color> Sudut";
                fireAction = isLoaded ? "<color=#FFDF59><b>[Num0] Tembak</b></color>" : "<color=#888888>(Tunggu Batu)</color>";
                dismountAction = "<color=#FFDF59><b>[X]</b></color> Turun";
            }
            else
            {
                steerAction = "<color=#FFDF59><b>[A][D]</b></color> Geser";
                angleAction = "<color=#FFDF59><b>[W][S]</b></color> Sudut";
                fireAction = isLoaded ? "<color=#FFDF59><b>[Space] Tembak</b></color>" : "<color=#888888>(Tunggu Batu)</color>";
                dismountAction = "<color=#FFDF59><b>[X]</b></color> Turun";
            }

            pillContainer.sizeDelta = new Vector2(isPad ? 510f : 560f, 44f);
            hudTmp.text = $"{steerAction}  •  {angleAction}  •  {fireAction}  •  {dismountAction}";

            if (!pillContainer.gameObject.activeSelf)
            {
                pillContainer.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Menampilkan HUD operasional Balapan Babi (Pig Ride) di bawah-tengah layar viewport.
        /// Format aksi ringkas: P1 Setir • P2 Lompat
        /// </summary>
        public void ShowPigRideHUD(BasePlayerController p1, BasePlayerController p2)
        {
            EnsureUIHierarchy();
            if (hudTmp == null || pillContainer == null) return;

            UpdatePillPosition(p1);

            bool p1Pad = IsGamepad(p1, 0);
            bool p1Kb2 = IsKeyboardProfile2(p1);

            // P1 Steer
            string p1Text;
            if (p1Pad)
            {
                p1Text = "P1 <color=#FFDF59><b>LS</b></color> Setir";
            }
            else if (p1Kb2)
            {
                p1Text = "P1 <color=#FFDF59><b>[←][→]</b></color> Setir";
            }
            else
            {
                p1Text = "P1 <color=#FFDF59><b>[A][D]</b></color> Setir";
            }

            // P2 Jump
            bool p2Pad = false;
            if (p2 != null)
            {
                p2Pad = IsGamepad(p2, p1Pad ? 1 : 0);
            }
            else
            {
                // Solo / fallback check
                p2Pad = (Gamepad.all.Count > 1 || (Gamepad.all.Count == 1 && PolyAndOlly.Core.GameData.SelectedPlayerType == PlayerType.Olly));
            }

            string p2Text;
            if (p2Pad)
            {
                p2Text = "P2 <color=#38F3FF><b>[A]</b></color> Lompat";
            }
            else
            {
                p2Text = "P2 <color=#38F3FF><b>[Enter]</b></color> Lompat";
            }

            pillContainer.sizeDelta = new Vector2(440f, 44f);
            hudTmp.text = $"{p1Text}  •  {p2Text}";

            if (!pillContainer.gameObject.activeSelf)
            {
                pillContainer.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Menampilkan HUD operasional Kapsul Rel (Capsule Pod Ride) di bawah-tengah layar viewport pengemudi.
        /// Format aksi ringkas: Pindah Lajur • Turun (jika showDismount = true) atau hanya Pindah Lajur.
        /// </summary>
        public void ShowCapsuleHUD(BasePlayerController driver, string statusOverride = null, bool showDismount = false)
        {
            EnsureUIHierarchy();
            if (hudCanvas == null) return;

            bool isOlly = driver != null && ((driver is OllyController) || (driver.Type == PlayerType.Olly));
            FigcraftCapsulePanel panel = isOlly ? EnsureCapsulePanel(true) : EnsureCapsulePanel(false);
            if (panel == null || panel.root == null) return;

            // Hide legacy single pill when using Figcraft Capsule panel
            if (pillContainer != null && pillContainer.gameObject.activeSelf)
                pillContainer.gameObject.SetActive(false);

            float anchorX = DetermineTargetAnchorX(driver);
            panel.root.anchorMin = new Vector2(anchorX, 0f);
            panel.root.anchorMax = new Vector2(anchorX, 0f);
            panel.root.pivot = new Vector2(0.5f, 0f);
            panel.root.anchoredPosition = new Vector2(0f, 34f);

            bool isWaitState = !string.IsNullOrEmpty(statusOverride);
            string display;
            if (isWaitState)
            {
                display = "Menunggu Rekan";
            }
            else
            {
                bool isPad = IsGamepad(driver, isOlly ? 1 : 0);
                bool isP2Kb = IsKeyboardProfile2(driver);
                string baseHint = isPad
                    ? "D-Pad Pindah Jalur"
                    : (isP2Kb ? "[←] [→] Pindah Jalur" : "[A] [D] Pindah Jalur");
                if (showDismount)
                {
                    string dismountKey = isPad ? "X" : (isP2Kb ? "DEL" : "X");
                    display = $"{baseHint}  •  {dismountKey} Turun";
                }
                else
                {
                    display = baseHint;
                }
            }

            if (panel.actionText != null)
            {
                panel.actionText.text = display;
                panel.actionText.color = TearawayHudThemeHelper.InkSepia;
                panel.actionText.alignment = TextAlignmentOptions.Center;
                float preferredW = panel.actionText.GetPreferredValues(display).x;
                panel.root.sizeDelta = new Vector2(Mathf.Clamp(preferredW + 44f, 200f, 380f), 46f);
            }

            if (!panel.root.gameObject.activeSelf)
            {
                panel.root.gameObject.SetActive(true);
            }
        }

        public void HideCapsuleHUD(BasePlayerController driver = null)
        {
            if (driver == null)
            {
                if (_polyCapsulePanel?.root != null) _polyCapsulePanel.root.gameObject.SetActive(false);
                if (_ollyCapsulePanel?.root != null) _ollyCapsulePanel.root.gameObject.SetActive(false);
                return;
            }
            bool isOlly = (driver is OllyController) || (driver.Type == PlayerType.Olly);
            FigcraftCapsulePanel panel = isOlly ? _ollyCapsulePanel : _polyCapsulePanel;
            if (panel?.root != null && panel.root.gameObject.activeSelf)
                panel.root.gameObject.SetActive(false);
        }

        private FigcraftCapsulePanel EnsureCapsulePanel(bool isOlly)
        {
            FigcraftCapsulePanel existing = isOlly ? _ollyCapsulePanel : _polyCapsulePanel;
            if (existing != null && existing.root != null) return existing;

            string panelName = isOlly ? "HUD_FigcraftCapsule_Olly" : "HUD_FigcraftCapsule_Poly";
            Transform old = transform.Find(panelName);
            if (old != null) Destroy(old.gameObject);

            var panel = new FigcraftCapsulePanel();
            var rootGo = new GameObject(panelName, typeof(RectTransform), typeof(Image), typeof(Outline));
            rootGo.transform.SetParent(transform, false);
            panel.root = rootGo.GetComponent<RectTransform>();
            panel.root.sizeDelta = new Vector2(236f, 46f);

            panel.outerKraft = rootGo.GetComponent<Image>();
            TearawayHudThemeHelper.ApplySlicedSprite(panel.outerKraft, "InGameHUD/hud_action_tag_cream", TearawayHudThemeHelper.PaperCream);
            panel.outerKraft.raycastTarget = false;

            var outLine = rootGo.GetComponent<Outline>();
            outLine.effectColor = new Color(0.18f, 0.12f, 0.08f, 0.72f);
            outLine.effectDistance = new Vector2(2f, -2f);

            var actGo = new GameObject("ActionText", typeof(RectTransform), typeof(TextMeshProUGUI));
            actGo.transform.SetParent(panel.root, false);
            var actRt = actGo.GetComponent<RectTransform>();
            actRt.anchorMin = Vector2.zero;
            actRt.anchorMax = Vector2.one;
            actRt.offsetMin = new Vector2(14f, 4f);
            actRt.offsetMax = new Vector2(-14f, -4f);
            panel.actionText = actGo.GetComponent<TextMeshProUGUI>();
            StyleHudTmp(panel.actionText, 15.5f, TearawayHudThemeHelper.InkSepia, TextAlignmentOptions.Center);
            panel.actionText.textWrappingMode = TextWrappingModes.NoWrap;

            if (isOlly) _ollyCapsulePanel = panel;
            else _polyCapsulePanel = panel;
            return panel;
        }

        private static void ApplyKeyCapBadge(Image img, TextMeshProUGUI txt, PromptColorVariant variant, string label)
        {
            if (img != null)
            {
                TearawayHudThemeHelper.ApplySlicedSprite(
                    img,
                    TearawayHudThemeHelper.GetKeyCapResourcePath(variant),
                    TearawayHudThemeHelper.GetVariantFallbackColor(variant));
            }
            if (txt != null)
            {
                txt.text = label;
                txt.color = TearawayHudThemeHelper.PaperCream;
            }
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void StyleHudTmp(TextMeshProUGUI tmp, float size, Color col, TextAlignmentOptions align)
        {
            var fontAsset = Resources.Load<TMP_FontAsset>("Fonts & Materials/Fredoka SDF")
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null) tmp.font = fontAsset;
            else if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = col;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
        }

        /// <summary>
        /// Menyembunyikan HUD operasional saat pemain turun dari kendaraan.
        /// </summary>
        public void HideHUD()
        {
            if (pillContainer != null && pillContainer.gameObject.activeSelf)
            {
                pillContainer.gameObject.SetActive(false);
            }
            HideCapsuleHUD(null);
        }

        private bool IsGamepad(BasePlayerController player, int fallbackIndex = 0)
        {
            if (player != null)
            {
                return player.GetEffectiveInputSource() == InputSourceType.GamepadDevice
                    || player.GetEffectiveGamepad() != null;
            }
            if (ActiveInputDeviceTracker.IsGamepadActive() && Gamepad.all.Count > fallbackIndex && Gamepad.all[fallbackIndex] != null) return true;
            return false;
        }

        private bool IsKeyboardProfile2(BasePlayerController player)
        {
            if (player != null && player.GetEffectiveInputSource() == InputSourceType.KeyboardProfile2)
            {
                return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
    }
}
