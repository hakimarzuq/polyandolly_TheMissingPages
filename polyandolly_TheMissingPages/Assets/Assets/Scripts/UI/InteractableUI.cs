using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.UI
{
    public enum PromptTargetPlayer
    {
        OllyOnly,
        PolyOnly,
        Anyone
    }

    /// <summary>
    /// Floating World-Space Interact UI for Telekinesable objects and interactive puzzle sockets in Poly & Olly.
    /// Displays a dynamic, device-aware button prompt (e.g. 'RB' for Gamepad, 'F' for Keyboard) above the object when:
    /// 1. The target player (Olly/Poly) is within interaction distance.
    /// 2. The object is within the player's camera viewport (frustum).
    /// Includes billboard effect to face the player's camera 360 degrees smoothly.
    /// </summary>
    [DisallowMultipleComponent]
    public class InteractableUI : MonoBehaviour
    {
        [Header("Target & Camera Configuration")]
        [Tooltip("Which player can interact with this object.")]
        [SerializeField] private PromptTargetPlayer targetPlayer = PromptTargetPlayer.OllyOnly;

        [Tooltip("Transform of target character. If unassigned, automatically queries in scene.")]
        [SerializeField] private Transform characterTarget;

        [Tooltip("Camera used for visibility & billboarding. If unassigned, queries target player's camera.")]
        [SerializeField] private Camera targetCamera;

        [Header("Action Prompt Configuration")]
        [Tooltip("Action type used to dynamically resolve the button key name (e.g. RB vs F vs Num 0).")]
        [SerializeField] private ActionPromptType promptAction = ActionPromptType.TelekinesisGrab;

        [Tooltip("Optional label next to button key. If empty, displays only the button badge (e.g. 'RB' or 'F').")]
        [SerializeField] private string actionLabel = "";

        [Tooltip("Custom override text. If set, overrides dynamic key resolution.")]
        [SerializeField] private string customOverrideText = "";

        [Header("Distance & Visibility Settings")]
        [Tooltip("Maximum distance from target character to activate the prompt.")]
        [SerializeField] private float maxDistance = 8.0f;

        [Tooltip("Vertical/world offset above this object pivot to place the floating UI.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.25f, 0f);

        [Tooltip("Optional padding beyond strict 0-1 viewport bounds.")]
        [SerializeField] private float viewportMargin = 0.02f;

        [Header("UI Components")]
        [Tooltip("Canvas or root container GameObject of the floating prompt.")]
        [SerializeField] private Canvas promptCanvas;

        [Tooltip("CanvasGroup used for smooth alpha fade-in/out.")]
        [SerializeField] private CanvasGroup promptCanvasGroup;

        [Tooltip("Text component to customize prompt label.")]
        [SerializeField] private TMP_Text promptLabelText;

        [Header("Animation & Billboard")]
        [Tooltip("Speed of alpha fade and scale pop.")]
        [SerializeField] private float fadeSpeed = 8.0f;

        [Tooltip("If true, scales the prompt slightly up when visible for a pleasant pop effect.")]
        [SerializeField] private bool usePopScale = true;

        [Tooltip("If true, automatically hides prompt when Olly is currently holding this object.")]
        [SerializeField] private bool hideWhileHeld = true;

        // Cached runtime references
        private Rigidbody attachedRb;
        private BasePlayerController cachedPlayerController;
        private OllyTelekinesis cachedTelekinesis;
        private bool isVisible = false;
        private float currentAlpha = 0f;
        private Vector3 initialScale = Vector3.one;

        private InputSourceType lastInputSource = (InputSourceType)(-1);
        private Gamepad lastGamepad = null;
        private string lastRenderedText = "";

        public bool IsPromptVisible => isVisible;
        public bool IsVisible => isVisible;
        public ActionPromptType PromptAction { get => promptAction; set => promptAction = value; }
        public string ActionLabel { get => actionLabel; set => actionLabel = value; }
        public PromptTargetPlayer TargetPlayer { get => targetPlayer; set { targetPlayer = value; characterTarget = null; targetCamera = null; } }
        public float MaxDistance { get => maxDistance; set => maxDistance = value; }
        public Vector3 PromptOffset { get => promptOffset; set => promptOffset = value; }
        public TMP_Text PromptLabelText => promptLabelText;

        /// <summary>
        /// Ensures an InteractableUI component and floating canvas exist on the target GameObject.
        /// </summary>
        public static InteractableUI EnsureAttached(GameObject target, ActionPromptType action = ActionPromptType.TelekinesisGrab, string label = "", float maxDistance = 8.0f)
        {
            if (target == null) return null;

            InteractableUI ui = target.GetComponent<InteractableUI>();
            if (ui == null)
            {
                ui = target.AddComponent<InteractableUI>();
            }
            ui.promptAction = action;
            ui.actionLabel = label;
            ui.maxDistance = maxDistance;
            ui.EnsureReferencesCached();
            ui.EnsureCanvasCreated();
            ui.UpdatePromptTextImmediate();
            return ui;
        }

        private void OnDisable()
        {
            isVisible = false;
            currentAlpha = 0f;
            if (promptCanvas != null && promptCanvas.gameObject.activeSelf)
            {
                promptCanvas.gameObject.SetActive(false);
            }
        }

        private void Awake()
        {
            attachedRb = GetComponent<Rigidbody>();
            EnsureReferencesCached();
            EnsureCanvasCreated();

            if (promptCanvas != null)
            {
                initialScale = promptCanvas.transform.localScale;
            }

            if (promptCanvasGroup != null)
            {
                promptCanvasGroup.alpha = 0f;
            }

            UpdatePromptTextImmediate();
        }

        private void Start()
        {
            EnsureReferencesCached();
            EnsureCanvasCreated();
            UpdatePromptTextImmediate();
        }

        /// <summary>
        /// Ensures target player, camera, and telekinesis references are cached.
        /// </summary>
        public void EnsureReferencesCached()
        {
            // 1. Resolve Target Player
            if (characterTarget == null || cachedPlayerController == null)
            {
                switch (targetPlayer)
                {
                    case PromptTargetPlayer.OllyOnly:
                        OllyController olly = Object.FindAnyObjectByType<OllyController>();
                        if (olly != null)
                        {
                            characterTarget = olly.transform;
                            cachedPlayerController = olly;
                            cachedTelekinesis = olly.GetComponent<OllyTelekinesis>();
                        }
                        break;

                    case PromptTargetPlayer.PolyOnly:
                        PolyController poly = Object.FindAnyObjectByType<PolyController>();
                        if (poly != null)
                        {
                            characterTarget = poly.transform;
                            cachedPlayerController = poly;
                        }
                        break;

                    case PromptTargetPlayer.Anyone:
                        // Default to Olly, fallback to Poly
                        BasePlayerController anyPlayer = Object.FindAnyObjectByType<OllyController>();
                        if (anyPlayer == null) anyPlayer = Object.FindAnyObjectByType<PolyController>();
                        if (anyPlayer != null)
                        {
                            characterTarget = anyPlayer.transform;
                            cachedPlayerController = anyPlayer;
                        }
                        break;
                }
            }

            if (cachedTelekinesis == null && characterTarget != null)
            {
                cachedTelekinesis = characterTarget.GetComponent<OllyTelekinesis>();
            }

            // 2. Resolve Target Camera
            if (targetCamera == null)
            {
                string camName = (targetPlayer == PromptTargetPlayer.PolyOnly) ? "Poly Camera" : "Olly Camera";
                GameObject camObj = GameObject.Find(camName);
                if (camObj != null)
                {
                    targetCamera = camObj.GetComponent<Camera>();
                }

                if (targetCamera == null)
                {
                    targetCamera = Camera.main;
                }
            }
        }

        /// <summary>
        /// Procedurally creates a clean, minimal floating badge canvas if one does not exist.
        /// </summary>
        public void EnsureCanvasCreated()
        {
            if (promptCanvas == null)
            {
                promptCanvas = GetComponentInChildren<Canvas>(true);
            }

            if (promptCanvas == null)
            {
                // Create World-Space Canvas
                GameObject canvasObj = new GameObject("FloatingInteractCanvas");
                canvasObj.transform.SetParent(transform, false);
                canvasObj.layer = LayerMask.NameToLayer("UI") != -1 ? LayerMask.NameToLayer("UI") : 0;

                RectTransform canvasRect = canvasObj.AddComponent<RectTransform>();
                canvasRect.localPosition = promptOffset;
                canvasRect.sizeDelta = new Vector2(100f, 38f);
                canvasRect.localScale = new Vector3(0.01f, 0.01f, 0.01f);

                promptCanvas = canvasObj.AddComponent<Canvas>();
                promptCanvas.renderMode = RenderMode.WorldSpace;
                promptCanvas.worldCamera = targetCamera;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.dynamicPixelsPerUnit = 10f;
                scaler.referencePixelsPerUnit = 100f;

                promptCanvasGroup = canvasObj.AddComponent<CanvasGroup>();
                promptCanvasGroup.alpha = 0f;

                // Create Rounded Pill Badge Background
                GameObject badgeObj = new GameObject("PromptBadge");
                badgeObj.transform.SetParent(canvasObj.transform, false);
                RectTransform badgeRect = badgeObj.AddComponent<RectTransform>();
                badgeRect.anchorMin = Vector2.zero;
                badgeRect.anchorMax = Vector2.one;
                badgeRect.sizeDelta = Vector2.zero;
                badgeRect.anchoredPosition = Vector2.zero;

                Image badgeImage = badgeObj.AddComponent<Image>();
                badgeImage.color = new Color(0.08f, 0.11f, 0.16f, 0.88f); // Sleek dark slate

                // Create TMP Text Component
                GameObject textObj = new GameObject("PromptText");
                textObj.transform.SetParent(badgeObj.transform, false);
                RectTransform textRect = textObj.AddComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;
                textRect.anchoredPosition = Vector2.zero;

                promptLabelText = textObj.AddComponent<TextMeshProUGUI>();
                promptLabelText.fontSize = 20f;
                promptLabelText.fontStyle = FontStyles.Bold;
                promptLabelText.alignment = TextAlignmentOptions.Center;
                promptLabelText.color = new Color(1.0f, 0.88f, 0.35f, 1.0f); // Warm gold badge
                promptLabelText.enableAutoSizing = false;
            }

            if (promptCanvasGroup == null && promptCanvas != null)
            {
                promptCanvasGroup = promptCanvas.GetComponent<CanvasGroup>();
                if (promptCanvasGroup == null)
                {
                    promptCanvasGroup = promptCanvas.gameObject.AddComponent<CanvasGroup>();
                }
            }

            if (promptLabelText == null && promptCanvas != null)
            {
                promptLabelText = promptCanvas.GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void Update()
        {
            EvaluateVisibilityConditions();
            AnimatePromptVisibility();

            if (isVisible)
            {
                CheckAndUpdateDynamicPromptText();
            }
        }

        /// <summary>
        /// Gets the active rendering camera that the target player is actually viewing through.
        /// Handles DynamicSplitScreen (merged sharedCamera vs individual cameras) and custom camera overrides.
        /// </summary>
        public Camera GetEffectiveCamera()
        {
            if (cachedPlayerController != null)
            {
                Camera activeCam = cachedPlayerController.GetActiveCamera();
                if (activeCam != null && activeCam.isActiveAndEnabled)
                {
                    return activeCam;
                }

                string camName = (cachedPlayerController is PolyController) ? "Poly Camera" : "Olly Camera";
                var camObj = GameObject.Find(camName);
                if (camObj != null)
                {
                    var foundCam = camObj.GetComponent<Camera>();
                    if (foundCam != null && foundCam.isActiveAndEnabled) return foundCam;
                }
            }

            if (targetCamera != null && targetCamera.isActiveAndEnabled)
            {
                return targetCamera;
            }

            return Camera.main;
        }

        /// <summary>
        /// Computes the optimal floating prompt position above the object's physical bounds.
        /// </summary>
        public Vector3 GetEffectivePromptPosition()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                return new Vector3(col.bounds.center.x, col.bounds.max.y + promptOffset.y, col.bounds.center.z);
            }
            return transform.position + promptOffset;
        }

        private void LateUpdate()
        {
            // Billboard effect: UI faces camera orientation perfectly
            if (promptCanvas != null && currentAlpha > 0.01f)
            {
                Camera cam = GetEffectiveCamera();
                if (cam != null)
                {
                    promptCanvas.transform.position = GetEffectivePromptPosition();
                    promptCanvas.transform.rotation = cam.transform.rotation;
                }
            }
        }

        /// <summary>
        /// Evaluates distance, holding status, and camera viewport frustum.
        /// Dynamically resolves the closest active player in PromptTargetPlayer.Anyone mode.
        /// </summary>
        private void EvaluateVisibilityConditions()
        {
            BasePlayerController activeTarget = null;

            if (targetPlayer == PromptTargetPlayer.Anyone)
            {
                var poly = Object.FindFirstObjectByType<PolyController>();
                var olly = Object.FindFirstObjectByType<OllyController>();

                float distPoly = (poly != null && poly.gameObject.activeInHierarchy) 
                    ? Vector3.Distance(transform.position, poly.transform.position) : float.MaxValue;
                float distOlly = (olly != null && olly.gameObject.activeInHierarchy) 
                    ? Vector3.Distance(transform.position, olly.transform.position) : float.MaxValue;

                if (distPoly < float.MaxValue || distOlly < float.MaxValue)
                {
                    activeTarget = (distPoly <= distOlly) ? (BasePlayerController)poly : (BasePlayerController)olly;
                }
            }
            else if (targetPlayer == PromptTargetPlayer.PolyOnly)
            {
                activeTarget = Object.FindFirstObjectByType<PolyController>();
            }
            else
            {
                activeTarget = Object.FindFirstObjectByType<OllyController>();
            }

            if (activeTarget == null)
            {
                isVisible = false;
                return;
            }

            characterTarget = activeTarget.transform;
            cachedPlayerController = activeTarget;
            if (activeTarget is OllyController)
            {
                if (cachedTelekinesis == null) cachedTelekinesis = activeTarget.GetComponent<OllyTelekinesis>();
            }
            else
            {
                cachedTelekinesis = null;
            }

            // Condition 0: Hide if Olly is already holding an object (prevents clutter while manipulating)
            if (hideWhileHeld && activeTarget is OllyController && cachedTelekinesis != null && cachedTelekinesis.IsHoldingObject)
            {
                if (cachedTelekinesis.HeldRigidbody == attachedRb)
                {
                    isVisible = false;
                    return;
                }
            }

            // Condition 1: Distance Check to closest active player
            float distance = Vector3.Distance(transform.position, characterTarget.position);
            bool isWithinDistance = distance <= maxDistance;

            if (!isWithinDistance)
            {
                isVisible = false;
                return;
            }

            // Condition 2: Camera Viewport Visibility Check
            Camera cam = GetEffectiveCamera();
            if (cam == null)
            {
                isVisible = false;
                return;
            }

            Vector3 worldPromptPos = GetEffectivePromptPosition();
            Vector3 viewportPos = cam.WorldToViewportPoint(worldPromptPos);

            bool isInsideFrustum = viewportPos.z > 0f
                && viewportPos.x >= (0f - viewportMargin) && viewportPos.x <= (1f + viewportMargin)
                && viewportPos.y >= (0f - viewportMargin) && viewportPos.y <= (1f + viewportMargin);

            isVisible = isWithinDistance && isInsideFrustum;
        }

        /// <summary>
        /// Reads active controller input source dynamically and updates prompt text only when changed.
        /// </summary>
        private void CheckAndUpdateDynamicPromptText()
        {
            if (!string.IsNullOrEmpty(customOverrideText))
            {
                if (lastRenderedText != customOverrideText)
                {
                    lastRenderedText = customOverrideText;
                    if (promptLabelText != null) promptLabelText.text = customOverrideText;
                }
                return;
            }

            if (cachedPlayerController == null)
            {
                EnsureReferencesCached();
                if (cachedPlayerController == null) return;
            }

            InputSourceType currentSource = cachedPlayerController.GetEffectiveInputSource();
            Gamepad currentPad = cachedPlayerController.GetEffectiveGamepad();

            if (currentSource != lastInputSource || currentPad != lastGamepad || string.IsNullOrEmpty(lastRenderedText))
            {
                lastInputSource = currentSource;
                lastGamepad = currentPad;

                string keyName = PlayerActionMapping.GetActionKeyName(promptAction, currentSource, currentPad);
                if (string.IsNullOrEmpty(keyName))
                {
                    keyName = (currentSource == InputSourceType.GamepadDevice) ? "RB" : "F";
                }

                if (!string.IsNullOrEmpty(actionLabel))
                {
                    lastRenderedText = $"<b>{keyName}</b> <size=75%>{actionLabel}</size>";
                }
                else
                {
                    lastRenderedText = $"<b>{keyName}</b>";
                }

                if (promptLabelText != null)
                {
                    promptLabelText.text = lastRenderedText;

                    if (promptCanvas != null)
                    {
                        RectTransform canvasRt = promptCanvas.GetComponent<RectTransform>();
                        if (canvasRt != null)
                        {
                            float w = Mathf.Max(90f, promptLabelText.preferredWidth + 26f);
                            canvasRt.sizeDelta = new Vector2(w, 38f);
                        }
                    }
                }
            }
        }

        public void UpdatePromptTextImmediate()
        {
            lastRenderedText = "";
            CheckAndUpdateDynamicPromptText();
        }

        /// <summary>
        /// Smoothly fades alpha and scales the prompt in/out.
        /// </summary>
        private void AnimatePromptVisibility()
        {
            if (promptCanvasGroup == null) return;

            float targetAlpha = isVisible ? 1f : 0f;
            currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);
            promptCanvasGroup.alpha = currentAlpha;

            if (promptCanvas != null)
            {
                bool shouldEnable = currentAlpha > 0.001f;
                if (promptCanvas.gameObject.activeSelf != shouldEnable)
                {
                    promptCanvas.gameObject.SetActive(shouldEnable);
                }

                if (usePopScale && shouldEnable)
                {
                    float scaleFactor = Mathf.Lerp(0.7f, 1.0f, currentAlpha);
                    promptCanvas.transform.localScale = initialScale * scaleFactor;
                }
            }
        }

        /// <summary>
        /// Sets custom override text at runtime.
        /// </summary>
        public void SetPromptText(string newText)
        {
            customOverrideText = newText;
            if (promptLabelText != null)
            {
                promptLabelText.text = newText;
            }
        }

        public void ClearCustomOverride()
        {
            customOverrideText = "";
            UpdatePromptTextImmediate();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, maxDistance);

            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(transform.position + promptOffset, 0.15f);
            Gizmos.DrawLine(transform.position, transform.position + promptOffset);
        }
    }
}
