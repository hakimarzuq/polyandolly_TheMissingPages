using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.Player
{
    /// <summary>
    /// 3-state body size condition for Poly (Small, Normal, Large).
    /// </summary>
    public enum PolySizeState
    {
        Small = 0,
        Normal = 1,
        Large = 2
    }

    /// <summary>
    /// Player 1 Controller (Poly).
    /// Inherits from BasePlayerController and implements:
    /// 1. Poly's Double Jump ability.
    /// 2. Poly's Special Ability: 3-State Size Shifting (Small, Normal, Large)
    ///    mapped to the same buttons as Olly's Telekinesis (RB/LB on Gamepad, F/R/C on Keyboard).
    /// </summary>
    [SelectionBase]
    public class PolyController : BasePlayerController
    {
        [Header("Poly Special Ability - Double Jump")]
        [Tooltip("Force applied on the second (mid-air) jump. If <= 0, jumpForce is used.")]
        [SerializeField] private float doubleJumpForce = 8.5f;

        [Header("Poly Special Ability - Size Shifting (Small / Normal / Large)")]
        [Tooltip("If true, Poly can change body size between Small, Normal, and Large.")]
        [SerializeField] private bool enableSizeShifting = true;
        [Tooltip("Scale multiplier when in Small state (1/3x).")]
        [SerializeField] private float smallScaleMultiplier = 1f / 3f;
        [Tooltip("Scale multiplier when in Normal state.")]
        [SerializeField] private float normalScaleMultiplier = 1.0f;
        [Tooltip("Scale multiplier when in Large state.")]
        [SerializeField] private float largeScaleMultiplier = 1.5f;
        [Tooltip("Speed at which Poly interpolates toward the target size scale.")]
        [SerializeField] private float sizeTransitionSpeed = 10.0f;
        [Tooltip("Current active size state of Poly.")]
        [SerializeField] private PolySizeState currentSizeState = PolySizeState.Normal;
        [Tooltip("Max time window (seconds) between taps on R1/RB to register a Double Tap (Grow).")]
        [SerializeField] private float doubleTapThreshold = 0.28f;
        [Tooltip("Delay (seconds) after triggering SizeShift animation before applying scale change.")]
        [SerializeField] private float sizeShiftPreDelay = 0.25f;
        [Tooltip("Brief movement lock duration (seconds) after scale change starts.")]
        [SerializeField] private float sizeShiftPostLockDuration = 0.1f;

        [Header("Poly Animator Parameters")]
        [SerializeField] private string walkJumpTriggerParam = "WalkJump";
        [SerializeField] private string sprintJumpTriggerParam = "SprintJump";
        [SerializeField] private string sprintDoubleJumpTriggerParam = "SprintDoubleJump";
        [SerializeField] private string sizeShiftTriggerParam = "SizeShift";

        private Vector3 baseScale = Vector3.one;
        private float baseGroundDistance = 0.2f;
        private bool baseMetricsInitialized = false;
        private bool startedJumpFromSprint = false;
        private int r1TapCount = 0;
        private float r1TapTimer = 0f;
        private bool isSizeShiftRoutineRunning = false;
        private Coroutine sizeShiftCoroutine = null;

        public event Action<PolySizeState> OnSizeStateChanged;

        public float DoubleJumpForce => doubleJumpForce > 0f ? doubleJumpForce : jumpForce;
        public override PlayerType Type => PlayerType.Poly;

        public bool EnableSizeShifting
        {
            get => enableSizeShifting;
            set => enableSizeShifting = value;
        }

        public PolySizeState CurrentSizeState => currentSizeState;
        public float SmallScaleMultiplier => smallScaleMultiplier;
        public float NormalScaleMultiplier => normalScaleMultiplier;
        public float LargeScaleMultiplier => largeScaleMultiplier;
        public Vector3 BaseScale
        {
            get
            {
                EnsureBaseMetricsInitialized();
                return baseScale;
            }
        }
        public Vector3 TargetScale => GetScaleForState(currentSizeState);

        protected override void Awake()
        {
            playerType = PlayerType.Poly;
            maxJumps = 2; // Poly can perform up to 2 jumps

            EnsureBaseMetricsInitialized();

            base.Awake();
        }

        protected virtual void Reset()
        {
            playerType = PlayerType.Poly;
            maxJumps = 2;
            jumpForce = 8.0f;
            doubleJumpForce = 8.5f;
            groundDistance = 0.2f;
            enableSizeShifting = true;
            smallScaleMultiplier = 1f / 3f;
            normalScaleMultiplier = 1.0f;
            largeScaleMultiplier = 1.5f;
            sizeTransitionSpeed = 10.0f;
            currentSizeState = PolySizeState.Normal;
            doubleTapThreshold = 0.28f;
            sizeShiftPreDelay = 0.25f;
            sizeShiftPostLockDuration = 0.1f;
        }

        protected virtual void OnDisable()
        {
            if (sizeShiftCoroutine != null)
            {
                StopCoroutine(sizeShiftCoroutine);
                sizeShiftCoroutine = null;
            }
            if (isSizeShiftRoutineRunning)
            {
                isSizeShiftRoutineRunning = false;
                isMovementLocked = false;
            }
            r1TapCount = 0;
            r1TapTimer = 0f;
        }

        private void EnsureBaseMetricsInitialized()
        {
            if (baseMetricsInitialized) return;

            baseScale = transform.localScale.sqrMagnitude > 0.0001f ? transform.localScale : Vector3.one;
            baseGroundDistance = groundDistance > 0.01f ? groundDistance : 0.2f;
            baseMetricsInitialized = true;
        }

        protected override void Update()
        {
            base.Update();

            PollSizeShiftInput();
            UpdateSizeTransition();
        }

        #region Size Shifting Logic

        public float GetScaleMultiplierForState(PolySizeState state)
        {
            switch (state)
            {
                case PolySizeState.Small:
                    return Mathf.Max(0.1f, smallScaleMultiplier);
                case PolySizeState.Large:
                    return Mathf.Max(1.05f, largeScaleMultiplier);
                case PolySizeState.Normal:
                default:
                    return Mathf.Max(0.1f, normalScaleMultiplier);
            }
        }

        public Vector3 GetScaleForState(PolySizeState state)
        {
            EnsureBaseMetricsInitialized();
            return baseScale * GetScaleMultiplierForState(state);
        }

        /// <summary>
        /// Polls Gamepad R1/RB (Single Tap = Shrink 1 step, Double Tap = Grow 1 step) and Keyboard equivalents.
        /// </summary>
        protected virtual void PollSizeShiftInput()
        {
            if (!enableSizeShifting || !IsInputActive || isMovementLocked || isMountedVehicle || isSizeShiftRoutineRunning)
            {
                r1TapCount = 0;
                r1TapTimer = 0f;
                return;
            }

            InputSourceType src = GetEffectiveInputSource();
            Gamepad pad = GetEffectiveGamepad();

            if (r1TapCount == 1)
            {
                r1TapTimer -= Time.deltaTime;
                if (PlayerActionMapping.IsSizeGrowOrCyclePressed(src, pad))
                {
                    r1TapCount = 0;
                    r1TapTimer = 0f;
                    TriggerSizeShiftWithAnim(grow: true);
                    return;
                }
                if (r1TapTimer <= 0f)
                {
                    r1TapCount = 0;
                    r1TapTimer = 0f;
                    TriggerSizeShiftWithAnim(grow: false);
                    return;
                }
            }
            else if (PlayerActionMapping.IsSizeGrowOrCyclePressed(src, pad))
            {
                r1TapCount = 1;
                r1TapTimer = Mathf.Max(0.05f, doubleTapThreshold);
                return;
            }

            if (PlayerActionMapping.IsSizeShrinkPressed(src, pad))
            {
                r1TapCount = 0;
                r1TapTimer = 0f;
                TriggerSizeShiftWithAnim(grow: false);
            }
        }

        private bool CanTriggerSizeShift(bool grow)
        {
            if (grow)
            {
                if (currentSizeState == PolySizeState.Large) return false;
                PolySizeState targetState = currentSizeState == PolySizeState.Small
                    ? PolySizeState.Normal
                    : PolySizeState.Large;
                return HasCeilingClearanceFor(targetState);
            }
            return currentSizeState != PolySizeState.Small;
        }

        private void TriggerSizeShiftWithAnim(bool grow)
        {
            if (isSizeShiftRoutineRunning || !CanTriggerSizeShift(grow))
            {
                return;
            }
            sizeShiftCoroutine = StartCoroutine(ExecuteSizeShiftSequence(grow));
        }

        private IEnumerator ExecuteSizeShiftSequence(bool grow)
        {
            isSizeShiftRoutineRunning = true;
            isMovementLocked = true;
            r1TapCount = 0;
            r1TapTimer = 0f;

            Vector3 currentVel = GetLinearVelocity();
            SetLinearVelocity(new Vector3(0f, currentVel.y, 0f));

            if (animator != null)
            {
                if (HasAnimatorParameter(isWalkingBoolParam, AnimatorControllerParameterType.Bool))
                    animator.SetBool(isWalkingBoolParam, false);
                if (HasAnimatorParameter(isSprintingBoolParam, AnimatorControllerParameterType.Bool))
                    animator.SetBool(isSprintingBoolParam, false);
                if (HasAnimatorParameter(speedFloatParam, AnimatorControllerParameterType.Float))
                    animator.SetFloat(speedFloatParam, 0f);

                SafeResetTrigger(walkJumpTriggerParam);
                SafeResetTrigger(sprintJumpTriggerParam);
                SafeResetTrigger(sprintDoubleJumpTriggerParam);
                SafeResetTrigger(sizeShiftTriggerParam);
                SafeSetTrigger(sizeShiftTriggerParam);
            }

            if (sizeShiftPreDelay > 0f)
            {
                yield return new WaitForSeconds(sizeShiftPreDelay);
            }

            if (grow)
                GrowSize(false);
            else
                ShrinkSize(false);

            if (sizeShiftPostLockDuration > 0f)
            {
                yield return new WaitForSeconds(sizeShiftPostLockDuration);
            }

            isMovementLocked = false;
            isSizeShiftRoutineRunning = false;
            sizeShiftCoroutine = null;
        }

        protected override void UpdateAnimation()
        {
            base.UpdateAnimation();

            if (isSizeShiftRoutineRunning && animator != null)
            {
                if (HasAnimatorParameter(isWalkingBoolParam, AnimatorControllerParameterType.Bool))
                    animator.SetBool(isWalkingBoolParam, false);
                if (HasAnimatorParameter(isSprintingBoolParam, AnimatorControllerParameterType.Bool))
                    animator.SetBool(isSprintingBoolParam, false);
                if (HasAnimatorParameter(speedFloatParam, AnimatorControllerParameterType.Float))
                    animator.SetFloat(speedFloatParam, 0f);
            }
        }

        /// <summary>
        /// Smoothly interpolates Poly's transform.localScale toward TargetScale.
        /// </summary>
        protected virtual void UpdateSizeTransition()
        {
            EnsureBaseMetricsInitialized();
            Vector3 target = GetScaleForState(currentSizeState);
            if ((transform.localScale - target).sqrMagnitude > 0.00001f)
            {
                float speed = Mathf.Max(1f, sizeTransitionSpeed);
                transform.localScale = Vector3.Lerp(transform.localScale, target, Time.deltaTime * speed);
                if ((transform.localScale - target).sqrMagnitude <= 0.0001f)
                {
                    transform.localScale = target;
                }
            }
        }

        /// <summary>
        /// Sets Poly's size state directly.
        /// If immediate is true, snaps transform.localScale immediately.
        /// </summary>
        public bool SetSizeState(PolySizeState newState, bool immediate = false)
        {
            EnsureBaseMetricsInitialized();

            if (!immediate && newState > currentSizeState && !HasCeilingClearanceFor(newState))
            {
                if (showDebugInput)
                {
                    Debug.Log($"<color=orange>[Poly] Cannot grow to {newState}: ceiling clearance blocked.</color>");
                }
                return false;
            }

            bool changed = (currentSizeState != newState);
            currentSizeState = newState;

            float mult = GetScaleMultiplierForState(currentSizeState);
            groundDistance = baseGroundDistance * mult;

            if (immediate || !Application.isPlaying)
            {
                transform.localScale = GetScaleForState(currentSizeState);
                Physics.SyncTransforms();
            }

            if (changed)
            {
                OnSizeStateChanged?.Invoke(currentSizeState);
                if (showDebugInput)
                {
                    Debug.Log($"<color=cyan>[Poly] Size State changed to: {currentSizeState} (scale multiplier: {mult:F2}x)</color>");
                }
            }

            return true;
        }

        /// <summary>
        /// Grows Poly one step larger (Small -> Normal -> Large). Clamps at Large.
        /// </summary>
        public bool GrowSize(bool immediate = false)
        {
            if (currentSizeState == PolySizeState.Small)
            {
                return SetSizeState(PolySizeState.Normal, immediate);
            }
            if (currentSizeState == PolySizeState.Normal)
            {
                return SetSizeState(PolySizeState.Large, immediate);
            }
            return false;
        }

        /// <summary>
        /// Shrinks Poly one step smaller (Large -> Normal -> Small). Clamps at Small.
        /// </summary>
        public bool ShrinkSize(bool immediate = false)
        {
            if (currentSizeState == PolySizeState.Large)
            {
                return SetSizeState(PolySizeState.Normal, immediate);
            }
            if (currentSizeState == PolySizeState.Normal)
            {
                return SetSizeState(PolySizeState.Small, immediate);
            }
            return false;
        }

        /// <summary>
        /// Cycles Poly's size across all 3 states:
        /// Small -> Normal -> Large -> Small (so RB / F grows from Small -> Normal -> Large and wraps back to Small).
        /// </summary>
        public PolySizeState CycleSizeState(bool immediate = false)
        {
            switch (currentSizeState)
            {
                case PolySizeState.Small:
                    SetSizeState(PolySizeState.Normal, immediate);
                    break;

                case PolySizeState.Normal:
                    if (!SetSizeState(PolySizeState.Large, immediate))
                    {
                        // If ceiling prevents growing to Large, cycle to Small instead
                        SetSizeState(PolySizeState.Small, immediate);
                    }
                    break;

                case PolySizeState.Large:
                default:
                    SetSizeState(PolySizeState.Small, immediate);
                    break;
            }

            return currentSizeState;
        }

        /// <summary>
        /// Verifies there is sufficient vertical clearance above Poly before growing.
        /// </summary>
        public bool HasCeilingClearanceFor(PolySizeState targetState)
        {
            EnsureBaseMetricsInitialized();

            float currentMult = GetScaleMultiplierForState(currentSizeState);
            float targetMult = GetScaleMultiplierForState(targetState);
            if (targetMult <= currentMult) return true;

            CapsuleCollider cap = GetComponent<CapsuleCollider>();
            float baseHeight = cap != null ? cap.height : 1.7f;
            float baseRadius = cap != null ? cap.radius : 0.35f;

            float currentWorldHeight = baseHeight * baseScale.y * currentMult;
            float targetWorldHeight = baseHeight * baseScale.y * targetMult;
            float checkRadius = Mathf.Max(0.05f, baseRadius * baseScale.x * currentMult * 0.75f);

            Vector3 origin = transform.position + Vector3.up * (currentWorldHeight * 0.5f);
            float castDistance = Mathf.Max(0.05f, targetWorldHeight - (currentWorldHeight * 0.5f));

            LayerMask mask = (groundMask.value != 0) ? groundMask : ~0;
            RaycastHit[] hits = Physics.SphereCastAll(origin, checkRadius, Vector3.up, castDistance, mask, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return true;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
                if (col.GetComponentInParent<BasePlayerController>() != null) continue;
                return false;
            }

            return true;
        }

        #endregion

        #region Double Jump Logic

        protected override void CheckGroundStatus()
        {
            base.CheckGroundStatus();
            if (isGrounded && jumpCount == 0)
            {
                startedJumpFromSprint = false;
            }
        }

        public override void ResetJumps()
        {
            base.ResetJumps();
            startedJumpFromSprint = false;
        }

        private bool HasAnimatorParameter(string paramName, AnimatorControllerParameterType expectedType)
        {
            if (animator == null || string.IsNullOrEmpty(paramName)) return false;
            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == paramName && parameters[i].type == expectedType)
                    return true;
            }
            return false;
        }

        private void SafeResetTrigger(string paramName)
        {
            if (HasAnimatorParameter(paramName, AnimatorControllerParameterType.Trigger))
                animator.ResetTrigger(paramName);
        }

        private void SafeSetTrigger(string paramName)
        {
            if (HasAnimatorParameter(paramName, AnimatorControllerParameterType.Trigger))
                animator.SetTrigger(paramName);
        }

        /// <summary>
        /// Poly override: can jump if isGrounded (Ground Jump) OR if airborne after a Sprint jump (Double Jump).
        /// Idle/Walk jumps strictly disallow mid-air double jump.
        /// </summary>
        public override bool CanJump()
        {
            if (isMovementLocked || isSizeShiftRoutineRunning) return false;

            // Debounce to prevent a single button press from triggering multiple jumps in consecutive frames
            if (Time.time - lastJumpTime < minJumpInterval) return false;

            // Ground Jump: only allowed if grounded
            if (isGrounded)
            {
                return true;
            }

            // Double Jump: ONLY allowed if airborne AND first jump started from Sprint
            return startedJumpFromSprint && jumpCount >= 1 && jumpCount < maxJumps;
        }

        /// <summary>
        /// Executes Poly's jump. Fires WalkJump when jumping from Idle/Walk (single jump only),
        /// SprintJump when jumping from Sprint (unlocks double jump), and SprintDoubleJump on the 2nd jump.
        /// </summary>
        public override void ExecuteJump()
        {
            lastJumpTime = Time.time;

            bool isDoubleJump = (!isGrounded || jumpCount > 0);
            float force = (isDoubleJump && doubleJumpForce > 0f) ? doubleJumpForce : jumpForce;

            Vector3 currentVel = GetLinearVelocity();
            // Setting vertical velocity directly overrides any downward falling momentum
            SetLinearVelocity(new Vector3(currentVel.x, force, currentVel.z));

            jumpCount++;
            isGrounded = false;
            jumpBufferTimer = 0f;

            string triggerToFire;
            if (isDoubleJump)
            {
                startedJumpFromSprint = false;
                triggerToFire = sprintDoubleJumpTriggerParam;
            }
            else
            {
                startedJumpFromSprint = isSprinting;
                triggerToFire = startedJumpFromSprint ? sprintJumpTriggerParam : walkJumpTriggerParam;
            }

            // Trigger animation safely
            if (animator != null)
            {
                SafeResetTrigger(jumpTriggerParam);
                SafeResetTrigger(doubleJumpTriggerParam);
                SafeResetTrigger(walkJumpTriggerParam);
                SafeResetTrigger(sprintJumpTriggerParam);
                SafeResetTrigger(sprintDoubleJumpTriggerParam);
                SafeSetTrigger(triggerToFire);
            }

            if (showDebugInput)
            {
                string jumpType = isDoubleJump
                    ? "Sprint Double Jump"
                    : (startedJumpFromSprint ? "Sprint First Jump" : "Walk Jump");
                Debug.Log($"<color=cyan>[Poly] {jumpType} executed! jumpCount: {jumpCount}, isGrounded: {isGrounded}, startedFromSprint: {startedJumpFromSprint}, force: {force}</color>");
            }
        }

        #endregion
    }
}
