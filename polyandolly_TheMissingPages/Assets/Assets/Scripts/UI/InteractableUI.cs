using UnityEngine;
using TMPro;
using PolyAndOlly.Player;

namespace PolyAndOlly.UI
{
    /// <summary>
    /// Floating World-Space Interact UI for Telekinesable objects in Poly & Olly.
    /// Displays a button prompt (e.g. 'R-Upper' / 'RB') above the object when:
    /// 1. Olly is within interaction/grab distance.
    /// 2. The object is within the player's camera viewport (frustum).
    /// Includes billboard effect to face the FreeLook camera 360 degrees smoothly.
    /// </summary>
    [DisallowMultipleComponent]
    public class InteractableUI : MonoBehaviour
    {
        [Header("Target & Camera References")]
        [Tooltip("Transform of Olly. If unassigned, automatically queries OllyController in scene.")]
        [SerializeField] private Transform characterTarget;

        [Tooltip("Camera used for visibility & billboarding. If unassigned, queries Olly Camera.")]
        [SerializeField] private Camera targetCamera;

        [Header("Distance & Visibility Settings")]
        [Tooltip("Maximum distance from Olly to activate the prompt (matches Olly's grab radius).")]
        [SerializeField] private float maxDistance = 8.0f;

        [Tooltip("Vertical/world offset above this object pivot to place the floating UI.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.25f, 0f);

        [Tooltip("Optional padding beyond strict 0-1 viewport bounds (e.g. 0.05 for slightly off-screen tolerance).")]
        [SerializeField] private float viewportMargin = 0.02f;

        [Header("UI Components")]
        [Tooltip("Canvas or root container GameObject of the floating prompt.")]
        [SerializeField] private Canvas promptCanvas;

        [Tooltip("CanvasGroup used for smooth alpha fade-in/out.")]
        [SerializeField] private CanvasGroup promptCanvasGroup;

        [Tooltip("Text component to customize prompt label (e.g. 'R-Upper' or 'RB').")]
        [SerializeField] private TMP_Text promptLabelText;

        [Tooltip("Default prompt text displayed.")]
        [SerializeField] private string defaultPromptText = "R-Upper";

        [Header("Animation & Billboard")]
        [Tooltip("Speed of alpha fade and scale pop.")]
        [SerializeField] private float fadeSpeed = 8.0f;

        [Tooltip("If true, scales the prompt slightly up when visible for a pleasant pop effect.")]
        [SerializeField] private bool usePopScale = true;

        [Tooltip("If true, automatically hides prompt when Olly is currently holding this object.")]
        [SerializeField] private bool hideWhileHeld = true;

        // Cached runtime references
        private Rigidbody attachedRb;
        private OllyTelekinesis cachedTelekinesis;
        private bool isVisible = false;
        private float currentAlpha = 0f;
        private Vector3 initialScale = Vector3.one;

        public bool IsPromptVisible => isVisible;

        private void Awake()
        {
            attachedRb = GetComponent<Rigidbody>();
            EnsureReferencesCached();

            if (promptCanvas != null)
            {
                initialScale = promptCanvas.transform.localScale;
            }

            if (promptCanvasGroup != null)
            {
                promptCanvasGroup.alpha = 0f;
            }

            if (promptLabelText != null && !string.IsNullOrEmpty(defaultPromptText))
            {
                promptLabelText.text = defaultPromptText;
            }
        }

        private void Start()
        {
            // Verify references in Start in case objects were spawned or initialized in Awake
            EnsureReferencesCached();
        }

        /// <summary>
        /// Caches references to Olly and Olly's Camera once to avoid expensive repeated searches in Update.
        /// </summary>
        private void EnsureReferencesCached()
        {
            // 1. Cache Olly Transform
            if (characterTarget == null)
            {
                OllyController olly = Object.FindAnyObjectByType<OllyController>();
                if (olly != null)
                {
                    characterTarget = olly.transform;
                    cachedTelekinesis = olly.GetComponent<OllyTelekinesis>();
                }
            }
            else if (cachedTelekinesis == null)
            {
                cachedTelekinesis = characterTarget.GetComponent<OllyTelekinesis>();
            }

            // 2. Cache Target Camera (Olly Camera for split-screen)
            if (targetCamera == null)
            {
                GameObject camObj = GameObject.Find("Olly Camera");
                if (camObj != null)
                {
                    targetCamera = camObj.GetComponent<Camera>();
                }

                // Fallback to Camera.main or any active camera
                if (targetCamera == null)
                {
                    targetCamera = Camera.main;
                }
            }

            // 3. Cache Child UI Components if unassigned
            if (promptCanvas == null)
            {
                promptCanvas = GetComponentInChildren<Canvas>(true);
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
        }

        private void LateUpdate()
        {
            // Billboard effect: UI faces the camera orientation perfectly
            if (promptCanvas != null && targetCamera != null && currentAlpha > 0.01f)
            {
                // Position prompt right above the object in world space
                promptCanvas.transform.position = transform.position + promptOffset;

                // Match camera rotation so prompt is planar to the screen in 360-degree free look
                promptCanvas.transform.rotation = targetCamera.transform.rotation;
            }
        }

        /// <summary>
        /// Evaluates both Distance and Viewport Frustum conditions.
        /// </summary>
        private void EvaluateVisibilityConditions()
        {
            // Missing references check
            if (characterTarget == null || targetCamera == null)
            {
                isVisible = false;
                return;
            }

            // Condition 0: Hide if Olly is already holding this object
            if (hideWhileHeld && cachedTelekinesis != null && cachedTelekinesis.IsHoldingObject)
            {
                if (cachedTelekinesis.HeldRigidbody == attachedRb)
                {
                    isVisible = false;
                    return;
                }
            }

            // Condition 1: Distance Check (Vector3.Distance between Olly and Object)
            float distance = Vector3.Distance(transform.position, characterTarget.position);
            bool isWithinDistance = distance <= maxDistance;

            if (!isWithinDistance)
            {
                isVisible = false;
                return;
            }

            // Condition 2: Camera Viewport Visibility Check (WorldToViewportPoint)
            Vector3 worldPromptPos = transform.position + promptOffset;
            Vector3 viewportPos = targetCamera.WorldToViewportPoint(worldPromptPos);

            // In front of camera (z > 0) AND within horizontal [0, 1] and vertical [0, 1] bounds
            bool isInsideFrustum = viewportPos.z > 0f
                && viewportPos.x >= (0f - viewportMargin) && viewportPos.x <= (1f + viewportMargin)
                && viewportPos.y >= (0f - viewportMargin) && viewportPos.y <= (1f + viewportMargin);

            // Prompt is visible ONLY when BOTH conditions are met simultaneously
            isVisible = isWithinDistance && isInsideFrustum;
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

            // Toggle Canvas GameObject/rendering when completely invisible to save draw calls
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
        /// Allows updating the prompt text at runtime (e.g. keyboard vs gamepad glyphs).
        /// </summary>
        public void SetPromptText(string newText)
        {
            if (promptLabelText != null)
            {
                promptLabelText.text = newText;
            }
        }

        private void OnDrawGizmosSelected()
        {
            // Draw interaction radius
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, maxDistance);

            // Draw floating prompt anchor
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(transform.position + promptOffset, 0.15f);
            Gizmos.DrawLine(transform.position, transform.position + promptOffset);
        }
    }
}
