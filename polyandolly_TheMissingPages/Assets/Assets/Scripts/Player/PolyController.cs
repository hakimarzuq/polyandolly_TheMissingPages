using System;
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
        [Tooltip("Scale multiplier when in Small state.")]
        [SerializeField] private float smallScaleMultiplier = 0.5f;
        [Tooltip("Scale multiplier when in Normal state.")]
        [SerializeField] private float normalScaleMultiplier = 1.0f;
        [Tooltip("Scale multiplier when in Large state.")]
        [SerializeField] private float largeScaleMultiplier = 1.6f;
        [Tooltip("Speed at which Poly interpolates toward the target size scale.")]
        [SerializeField] private float sizeTransitionSpeed = 10.0f;
        [Tooltip("Current active size state of Poly.")]
        [SerializeField] private PolySizeState currentSizeState = PolySizeState.Normal;

        private Vector3 baseScale = Vector3.one;
        private float baseGroundDistance = 0.2f;
        private bool baseMetricsInitialized = false;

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
            smallScaleMultiplier = 0.5f;
            normalScaleMultiplier = 1.0f;
            largeScaleMultiplier = 1.6f;
            sizeTransitionSpeed = 10.0f;
            currentSizeState = PolySizeState.Normal;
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
        /// Polls Gamepad (RB / LB) and Keyboard (F / R / C or Numpad 0 / O / U) for size shifting.
        /// </summary>
        protected virtual void PollSizeShiftInput()
        {
            if (!enableSizeShifting || !IsInputActive || isMovementLocked || isMountedVehicle)
            {
                return;
            }

            InputSourceType src = GetEffectiveInputSource();
            Gamepad pad = GetEffectiveGamepad();

            if (PlayerActionMapping.IsSizeGrowOrCyclePressed(src, pad))
            {
                CycleSizeState(false);
            }
            else if (PlayerActionMapping.IsSizeShrinkPressed(src, pad))
            {
                ShrinkSize(false);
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

        /// <summary>
        /// Poly override: can jump if isGrounded (Ground Jump) OR if airborne with jumpCount < maxJumps (Double Jump).
        /// </summary>
        public override bool CanJump()
        {
            if (isMovementLocked) return false;

            // Debounce to prevent a single button press from triggering multiple jumps in consecutive frames
            if (Time.time - lastJumpTime < minJumpInterval) return false;

            // Ground Jump: only allowed if grounded
            if (isGrounded)
            {
                return true;
            }

            // Double Jump: only allowed if airborne AND first jump was executed AND maxJumps not reached
            return jumpCount >= 1 && jumpCount < maxJumps;
        }

        /// <summary>
        /// Executes Poly's jump. Sets upward velocity directly to completely override any downward falling momentum,
        /// increments jumpCount, triggers the appropriate animation (Jump vs DoubleJump),
        /// and strictly aligns character facing direction with joystick movement.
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

            // Trigger animation
            if (animator != null)
            {
                if (isDoubleJump)
                {
                    animator.ResetTrigger(jumpTriggerParam);
                    animator.ResetTrigger(doubleJumpTriggerParam);
                    animator.SetTrigger(doubleJumpTriggerParam);
                }
                else
                {
                    animator.ResetTrigger(doubleJumpTriggerParam);
                    animator.ResetTrigger(jumpTriggerParam);
                    animator.SetTrigger(jumpTriggerParam);
                }
            }

            if (showDebugInput)
            {
                string jumpType = isDoubleJump ? "Double Jump" : "Ground Jump";
                Debug.Log($"<color=cyan>[Poly] {jumpType} executed! jumpCount: {jumpCount}, isGrounded: {isGrounded}, force: {force}</color>");
            }
        }

        #endregion
    }
}
