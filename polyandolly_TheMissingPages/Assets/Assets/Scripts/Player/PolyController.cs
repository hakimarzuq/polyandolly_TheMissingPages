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
        [SerializeField] private float doubleJumpForce = 3.2f;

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
        [SerializeField] private float sizeTransitionSpeed = 4.5f;
        [Tooltip("Current active size state of Poly.")]
        [SerializeField] private PolySizeState currentSizeState = PolySizeState.Normal;
        [Tooltip("Max time window (seconds) between taps on R1/RB to register a Double Tap (Grow).")]
        [SerializeField] private float doubleTapThreshold = 0.28f;
        [Tooltip("Delay (seconds) fallback after triggering SizeShift animation before applying scale change.")]
        [SerializeField] private float sizeShiftPreDelay = 1.15f;
        [Tooltip("Brief movement lock duration (seconds) after scale change completes.")]
        [SerializeField] private float sizeShiftPostLockDuration = 0.12f;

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
            doubleJumpForce = 3.2f;
            groundDistance = 0.2f;
            enableSizeShifting = true;
            smallScaleMultiplier = 1f / 3f;
            normalScaleMultiplier = 1.0f;
            largeScaleMultiplier = 1.5f;
            sizeTransitionSpeed = 4.5f;
            currentSizeState = PolySizeState.Normal;
            doubleTapThreshold = 0.28f;
            sizeShiftPreDelay = 1.15f;
            sizeShiftPostLockDuration = 0.12f;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            PolyAndOlly.Core.RuntimeEntityRegistry.Register(this);
        }

        protected override void OnDisable()
        {
            PolyAndOlly.Core.RuntimeEntityRegistry.Unregister(this);
            base.OnDisable();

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
            if (animator != null)
            {
                animator.speed = 1f;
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
        /// Polls Gamepad X (Shrink 1 step: Large -> Normal -> Small) & Y (Grow 1 step: Small -> Normal -> Large) and Keyboard equivalents.
        /// </summary>
        protected virtual void PollSizeShiftInput()
        {
            if (!enableSizeShifting || !IsInputActive || isMovementLocked || isMountedVehicle || isSizeShiftRoutineRunning || Time.timeScale == 0f)
            {
                r1TapCount = 0;
                r1TapTimer = 0f;
                return;
            }

            if (PolyAndOlly.UI.TutorialGuideUI.IsOpen ||
                (Chapter1.StudyMonument.GeometryStudyGuideUI.Instance != null && Chapter1.StudyMonument.GeometryStudyGuideUI.Instance.IsOpen))
            {
                return;
            }

            InputSourceType src = GetEffectiveInputSource();
            Gamepad pad = GetEffectiveGamepad();

            // Mengecil dengan tombol X (Gamepad) / C (Keyboard Profile 1)
            if (PlayerActionMapping.IsSizeShrinkPressed(src, pad))
            {
                // Jangan mengecil jika pemain menekan X tepat di depan NPC Tutorial untuk berbicara
                if (IsFacingInteractiveTutorialNpc())
                {
                    return;
                }
                r1TapCount = 0;
                r1TapTimer = 0f;
                TriggerSizeShiftWithAnim(grow: false);
                return;
            }

            // Membesar dengan tombol Y (Gamepad) / F atau R (Keyboard Profile 1)
            if (PlayerActionMapping.IsSizeGrowOrCyclePressed(src, pad))
            {
                r1TapCount = 0;
                r1TapTimer = 0f;
                TriggerSizeShiftWithAnim(grow: true);
            }
        }

        private bool IsFacingInteractiveTutorialNpc()
        {
            var npcs = PolyAndOlly.Core.RuntimeEntityRegistry.GetTutorialNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                if (npc == null || !npc.gameObject.activeInHierarchy) continue;
                if (npc.UseProximityPopIn && !npc.IsManifested) continue;

                Vector3 toNpc = npc.transform.position - transform.position;
                toNpc.y = 0f;
                float dSqr = toNpc.sqrMagnitude;
                float maxDist = npc.InteractDistance;
                if (dSqr <= maxDist * maxDist && dSqr > 0.001f)
                {
                    if (Vector3.Dot(transform.forward, toNpc.normalized) >= 0.20f)
                    {
                        return true;
                    }
                }
            }
            return false;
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

            // Play Size Shifting up to the final arms-outstretched pose, then hold that pose while scaling
            float minPreDelay = Mathf.Max(0f, sizeShiftPreDelay);
            bool holdingPose = false;
            if (animator != null && animator.runtimeAnimatorController != null && animator.gameObject.activeInHierarchy)
            {
                bool enteredSizeShiftState = false;
                float elapsed = 0f;
                float maxWait = Mathf.Max(minPreDelay + 0.65f, 2.0f);

                while (elapsed < maxWait)
                {
                    yield return null;
                    elapsed += Time.deltaTime;

                    AnimatorStateInfo currentInfo = animator.GetCurrentAnimatorStateInfo(0);
                    AnimatorStateInfo nextInfo = animator.GetNextAnimatorStateInfo(0);
                    bool inSizeShift = currentInfo.IsName("Size Shifting") || nextInfo.IsName("Size Shifting");

                    if (inSizeShift)
                    {
                        enteredSizeShiftState = true;
                        if (currentInfo.IsName("Size Shifting") && !animator.IsInTransition(0) && currentInfo.normalizedTime >= 0.88f)
                        {
                            animator.speed = 0f;
                            holdingPose = true;
                            break;
                        }
                    }
                    else if (enteredSizeShiftState && !animator.IsInTransition(0))
                    {
                        break;
                    }
                    else if (!enteredSizeShiftState && elapsed >= minPreDelay)
                    {
                        break;
                    }
                }
            }
            else if (minPreDelay > 0f)
            {
                yield return new WaitForSeconds(minPreDelay);
            }

            if (grow)
                GrowSize(false);
            else
                ShrinkSize(false);

            // Hold the arms-outstretched pose until Poly finishes changing size
            float scaleWaitElapsed = 0f;
            const float maxScaleWait = 1.25f;
            while (scaleWaitElapsed < maxScaleWait)
            {
                Vector3 target = GetScaleForState(currentSizeState);
                if ((transform.localScale - target).sqrMagnitude <= 0.0001f)
                {
                    transform.localScale = target;
                    break;
                }
                yield return null;
                scaleWaitElapsed += Time.deltaTime;
            }

            if (sizeShiftPostLockDuration > 0f)
            {
                yield return new WaitForSeconds(sizeShiftPostLockDuration);
            }

            if (holdingPose && animator != null)
            {
                animator.speed = 1f;
            }

            isMovementLocked = false;
            isSizeShiftRoutineRunning = false;
            sizeShiftCoroutine = null;
        }

        protected override void HandleRotation()
        {
            if (isMovementLocked || isMountedVehicle || isSizeShiftRoutineRunning) return;

            if (desiredMoveDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredMoveDirection, Vector3.up);
                float effectiveRotSpeed = (!isGrounded && jumpCount >= 2)
                    ? rotationSpeed * 0.35f
                    : rotationSpeed;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, effectiveRotSpeed * Time.fixedDeltaTime);
            }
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
                if ((transform.localScale - target).sqrMagnitude <= 0.00001f)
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
        /// Poly override: can jump if isGrounded (Ground Jump) OR if airborne after any Walk/Sprint jump (Double Jump).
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

            // Double Jump: allowed whenever airborne (both Walk and Sprint jumps) up to maxJumps
            return jumpCount >= 1 && jumpCount < maxJumps;
        }

        /// <summary>
        /// Executes Poly's jump. Fires WalkJump when jumping from Idle/Walk,
        /// SprintJump when jumping from Sprint, and SprintDoubleJump on the 2nd mid-air jump from either state.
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
                    ? (startedJumpFromSprint ? "Sprint Double Jump" : "Walk Double Jump")
                    : (startedJumpFromSprint ? "Sprint First Jump" : "Walk Jump");
                Debug.Log($"<color=cyan>[Poly] {jumpType} executed! jumpCount: {jumpCount}, isGrounded: {isGrounded}, startedFromSprint: {startedJumpFromSprint}, force: {force}</color>");
            }

            if (isDoubleJump)
            {
                startedJumpFromSprint = false;
            }
        }

        #endregion
    }
}
