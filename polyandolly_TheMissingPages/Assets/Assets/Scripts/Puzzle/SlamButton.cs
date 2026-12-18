using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.VFX;

namespace PolyAndOlly.Puzzle
{
    /// <summary>
    /// Interactive Floor Slam Button for puzzle mechanics (inspired by It Takes Two).
    /// Triggered when struck by a player's Ground Slam (PlayerSlam.cs).
    /// 
    /// Features:
    /// - Smooth visual pressing down along local Y axis using Vector3.Lerp.
    /// - UnityEvent onButtonPressed for hooking up doors, gates, platforms, etc. in the Inspector.
    /// - Optional auto-reset or one-time use mode.
    /// - Audio, particle, and material feedback.
    /// </summary>
    [SelectionBase]
    public class SlamButton : MonoBehaviour
    {
        [Header("Visual Movement Settings")]
        [Tooltip("Transform of the moving part of the button (the top cap). If unassigned, defaults to this GameObject's transform.")]
        [SerializeField] private Transform buttonVisual;
        [Tooltip("Distance the button visual sinks down along local Y when slammed (e.g. 0.2 units).")]
        [SerializeField] private float pressDepth = 0.2f;
        [Tooltip("Speed multiplier for smooth downward interpolation (Vector3.Lerp).")]
        [SerializeField] private float pressSpeed = 12.0f;

        [Header("Behavior Settings")]
        [Tooltip("If true, once slammed the button remains locked down permanently and cannot be triggered again.")]
        [SerializeField] private bool oneTimeUse = false;
        [Tooltip("If true, the button automatically pops back up to its initial position after a delay.")]
        [SerializeField] private bool autoReset = false;
        [Tooltip("Delay (in seconds) before the button automatically pops back up.")]
        [SerializeField] private float resetDelay = 3.0f;
        [Tooltip("Speed multiplier for smooth upward return interpolation.")]
        [SerializeField] private float resetSpeed = 6.0f;
        [Tooltip("If true, walking, jumping or landing onto the button triggers it (just like PressureButton in Chapter 1).")]
        [SerializeField] private bool allowStepActivation = false;

        [Header("Events")]
        [Tooltip("Invoked when the button is successfully slammed. Connect doors, bridges, or mechanics here!")]
        [SerializeField] private UnityEvent onButtonPressed = new UnityEvent();
        [Tooltip("Invoked when the button pops back up to its original state (if autoReset is enabled).")]
        [SerializeField] private UnityEvent onButtonReset = new UnityEvent();

        [Header("Feedback (Audio, Visual, Particles)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pressSound;
        [SerializeField] private AudioClip resetSound;
        [SerializeField] private ParticleSystem pressParticles;
        [SerializeField] private Renderer buttonRenderer;
        [SerializeField] private Material normalMaterial;
        [SerializeField] private Material pressedMaterial;
        [SerializeField] private bool useZ0PlateColorFeedback = true;
        [SerializeField] private Color idleGlowColor = new Color(0.20f, 0.88f, 1.0f, 1f);
        [SerializeField] private Color pressedGlowColor = new Color(0.25f, 0.96f, 0.45f, 1f);
        [SerializeField] private bool requireFootNearSurface = true;

        [Header("Debug")]
        [SerializeField] private bool showDebugLogs = true;

        // Runtime State
        private Vector3 initialLocalPos;
        private Vector3 pressedLocalPos;
        private Coroutine moveCoroutine;
        private bool isPressed = false;
        private Material _runtimeColorMat;

        public bool IsPressed => isPressed;
        public bool AllowStepActivation
        {
            get => allowStepActivation;
            set => allowStepActivation = value;
        }
        public UnityEvent OnButtonPressed => onButtonPressed;
        public UnityEvent OnButtonReset => onButtonReset;

        private void Awake()
        {
            if (buttonVisual == null)
            {
                // Look for a child named "PlateCap", "Visual", "Cap", "Button", or use self
                Transform childVisual = transform.Find("PlateCap") ?? transform.Find("Visual") ?? transform.Find("Cap") ?? transform.Find("Button");
                buttonVisual = childVisual != null ? childVisual : transform;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (buttonRenderer == null && buttonVisual != null)
            {
                buttonRenderer = buttonVisual.GetComponent<Renderer>();
            }

            if (buttonRenderer != null && normalMaterial == null)
            {
                normalMaterial = buttonRenderer.sharedMaterial;
            }

            initialLocalPos = buttonVisual.localPosition;
            pressedLocalPos = initialLocalPos + (Vector3.down * pressDepth);
            ApplyPlateColorFeedback(isPressed);
        }

        private void ApplyPlateColorFeedback(bool active)
        {
            if (buttonRenderer == null) return;
            if (active && pressedMaterial != null)
            {
                buttonRenderer.material = pressedMaterial;
            }
            else if (!active && normalMaterial != null && !useZ0PlateColorFeedback)
            {
                buttonRenderer.material = normalMaterial;
            }

            if (useZ0PlateColorFeedback)
            {
                if (_runtimeColorMat == null && Application.isPlaying)
                {
                    _runtimeColorMat = buttonRenderer.material;
                }
                Material m = Application.isPlaying ? _runtimeColorMat : buttonRenderer.sharedMaterial;
                if (m != null)
                {
                    Color targetCol = active ? pressedGlowColor : idleGlowColor;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", targetCol);
                    m.color = targetCol;
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", targetCol * 1.25f);
                    }
                }
            }
        }

        /// <summary>
        /// Updates oneTimeUse and autoReset settings dynamically (e.g. puzzle controller locking solved buttons).
        /// </summary>
        public void ConfigureBehavior(bool oneTime, bool enableAutoReset, float delay = 1.8f)
        {
            oneTimeUse = oneTime;
            autoReset = enableAutoReset;
            resetDelay = Mathf.Max(0.2f, delay);
        }

        /// <summary>
        /// Locks the button cleanly in its pressed position once its puzzle mechanic has succeeded.
        /// </summary>
        public void LockPressed()
        {
            oneTimeUse = true;
            autoReset = false;
            isPressed = true;
            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
                moveCoroutine = null;
            }
            if (buttonVisual != null)
            {
                buttonVisual.localPosition = pressedLocalPos;
            }
            if (buttonRenderer != null && pressedMaterial != null)
            {
                buttonRenderer.material = pressedMaterial;
            }
            ApplyPlateColorFeedback(true);
        }

        /// <summary>
        /// Public function called by PlayerSlam when a player impacts this button.
        /// </summary>
        public void OnSlammed()
        {
            if (isPressed)
            {
                if (oneTimeUse)
                {
                    if (showDebugLogs) Debug.Log($"[SlamButton] '{gameObject.name}' is already pressed and oneTimeUse is enabled.");
                    return;
                }

                // Debounce if already down
                if (showDebugLogs) Debug.Log($"[SlamButton] '{gameObject.name}' is already currently pressed.");
                return;
            }

            isPressed = true;

            if (showDebugLogs)
            {
                Debug.Log($"<color=green>[SlamButton]</color> <b>{gameObject.name}</b> SLAMMED! Triggering onButtonPressed event.");
            }

            // Audio & VFX
            PlaySound(pressSound);
            if (pressParticles != null)
            {
                pressParticles.Play();
            }
            VFXManager.Play(VFXId.ButtonPressWave, transform.position + Vector3.up * 0.08f, Vector3.up, 1.0f);
            GameFeelManager.TriggerRumble(null, 0.22f, 0.35f, 0.09f);

            if (buttonRenderer != null && pressedMaterial != null)
            {
                buttonRenderer.material = pressedMaterial;
            }
            ApplyPlateColorFeedback(true);

            // Invoke event for Inspector hookups (doors, puzzles, etc.)
            onButtonPressed?.Invoke();

            // Start smooth visual movement
            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
            }
            moveCoroutine = StartCoroutine(PressAnimationRoutine());
        }

        /// <summary>
        /// Smoothly interpolates the button downward using Vector3.Lerp, then optionally handles auto-reset.
        /// </summary>
        private IEnumerator PressAnimationRoutine()
        {
            // 1. Move Downwards towards pressedLocalPos
            float threshold = 0.001f;
            while (Vector3.Distance(buttonVisual.localPosition, pressedLocalPos) > threshold)
            {
                buttonVisual.localPosition = Vector3.Lerp(buttonVisual.localPosition, pressedLocalPos, Time.deltaTime * pressSpeed);
                yield return null;
            }
            buttonVisual.localPosition = pressedLocalPos;

            // 2. Handle Auto-Reset if configured
            if (autoReset && !oneTimeUse)
            {
                yield return new WaitForSeconds(resetDelay);
                yield return StartCoroutine(ResetAnimationRoutine());
            }

            moveCoroutine = null;
        }

        /// <summary>
        /// Smoothly returns the button visual back up to its initial unpressed position.
        /// </summary>
        private IEnumerator ResetAnimationRoutine()
        {
            if (showDebugLogs)
            {
                Debug.Log($"<color=yellow>[SlamButton]</color> '{gameObject.name}' resetting back to unpressed state.");
            }

            PlaySound(resetSound);

            float threshold = 0.001f;
            while (Vector3.Distance(buttonVisual.localPosition, initialLocalPos) > threshold)
            {
                buttonVisual.localPosition = Vector3.Lerp(buttonVisual.localPosition, initialLocalPos, Time.deltaTime * resetSpeed);
                yield return null;
            }
            buttonVisual.localPosition = initialLocalPos;

            if (buttonRenderer != null && normalMaterial != null)
            {
                buttonRenderer.material = normalMaterial;
            }
            ApplyPlateColorFeedback(false);

            isPressed = false;
            onButtonReset?.Invoke();
        }

        /// <summary>
        /// Manually resets the button from external triggers or puzzles.
        /// </summary>
        public void ResetButton()
        {
            if (!isPressed) return;

            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
            }
            moveCoroutine = StartCoroutine(ResetAnimationRoutine());
        }

        /// <summary>
        /// Instantly snaps the button back to initial unpressed state without animation.
        /// </summary>
        public void InstantReset()
        {
            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
                moveCoroutine = null;
            }

            if (buttonVisual != null)
            {
                buttonVisual.localPosition = initialLocalPos;
            }

            if (buttonRenderer != null && normalMaterial != null)
            {
                buttonRenderer.material = normalMaterial;
            }
            ApplyPlateColorFeedback(false);

            isPressed = false;
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private bool IsPlayerTouchingSurface(Collider other)
        {
            if (other == null) return false;
            var bpc = other.GetComponentInParent<PolyAndOlly.Player.BasePlayerController>();
            if (!other.CompareTag("Player") && bpc == null) return false;
            if (!requireFootNearSurface) return true;

            Transform anchor = buttonVisual != null ? buttonVisual : transform;
            Vector3 pPos = bpc != null ? bpc.transform.position : other.transform.position;
            float dy = pPos.y - anchor.position.y;
            return dy >= -0.65f && dy <= 0.45f;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (allowStepActivation && !isPressed && IsPlayerTouchingSurface(other))
            {
                OnSlammed();
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (allowStepActivation && !isPressed && IsPlayerTouchingSurface(other))
            {
                OnSlammed();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (allowStepActivation && !isPressed)
            {
                if (collision.gameObject.CompareTag("Player") || collision.gameObject.GetComponentInParent<PolyAndOlly.Player.BasePlayerController>() != null)
                {
                    OnSlammed();
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            // Draw a line visualizing the press depth
            Vector3 start = (buttonVisual != null) ? buttonVisual.position : transform.position;
            Vector3 end = start + (transform.TransformDirection(Vector3.down) * pressDepth);

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(start, end);
            Gizmos.DrawWireSphere(end, 0.05f);
        }
    }
}
