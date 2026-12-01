using UnityEngine;
using UnityEngine.InputSystem;

namespace PolyAndOlly.Player
{
    public class OllyController : BasePlayerController
    {
        [Header("Olly Ability - Double Jump")]
        [Tooltip("Force applied on the second (mid-air) jump. If <= 0, jumpForce is used.")]
        [SerializeField] private float doubleJumpForce = 3.2f;

        [Header("Olly Special Ability - Telekinesis Module")]
        [Tooltip("Dedicated telekinesis controller. If unassigned, automatically queries GetComponent<OllyTelekinesis>().")]
        [SerializeField] private OllyTelekinesis telekinesis;

        [Header("Legacy Fallback Settings")]
        [SerializeField] private float telekinesisRange = 8.0f;
        [SerializeField] private LayerMask telekinesisLayer;
        [SerializeField] private Transform telekinesisHoldPoint;
        [SerializeField] private float objectFollowSmoothSpeed = 10.0f;

        private Rigidbody targetedObject;
        private bool isHoldingObject;
        private readonly Collider[] _legacyOverlapBuffer = new Collider[32];

        [Header("Telekinesis Movement & Animation Settings")]
        [Tooltip("Multiplier kecepatan jalan saat Telekinesis aktif (0.75 = melambat sedikit sebesar 25%).")]
        [SerializeField, Range(0.4f, 1.0f)] private float telekinesisWalkSpeedMultiplier = 0.75f;
        [SerializeField] private string isTelekinesisBoolParam = "IsTelekinesisActive";
        [SerializeField] private string telekinesisTriggerParam = "Telekinesis";
        [SerializeField] private string walkSpeedMultiplierParam = "WalkSpeedMultiplier";
        private int isTelekinesisHash;
        private int walkSpeedMultiplierHash;
        private bool hasIsTelekinesisParam;
        private bool hasWalkSpeedMultiplierParam;

        public static OllyController Instance { get; private set; }
        public static void ResetInstance() => Instance = null;
        public Rigidbody TargetedObject => targetedObject;
        public bool IsHoldingObject => isHoldingObject;
        public bool IsTelekinesisActive => (telekinesis != null && telekinesis.IsHoldingObject) || isHoldingObject;
        public float TelekinesisWalkSpeedMultiplier => telekinesisWalkSpeedMultiplier;
        public float EffectiveWalkSpeed => IsTelekinesisActive ? (walkSpeed * telekinesisWalkSpeedMultiplier) : walkSpeed;

        public float DoubleJumpForce => doubleJumpForce > 0f ? doubleJumpForce : jumpForce;
        public OllyTelekinesis TelekinesisModule => telekinesis;
        public override PlayerType Type => PlayerType.Olly;

        public OllyController()
        {
            playerType = PlayerType.Olly;
            maxJumps = 2;
        }

        private void Reset()
        {
            playerType = PlayerType.Olly;
            maxJumps = 2;
            jumpForce = 4.5f;
            doubleJumpForce = 3.2f;
            groundDistance = 0.2f;
            telekinesisWalkSpeedMultiplier = 0.75f;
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
        }

        protected override void Awake()
        {
            Instance = this;
            playerType = PlayerType.Olly;
            maxJumps = 2; // Olly can perform up to 2 jumps (Ground + Double Jump)
            base.Awake();

            if (telekinesis == null)
            {
                telekinesis = GetComponent<OllyTelekinesis>();
            }

            if (!string.IsNullOrEmpty(isTelekinesisBoolParam))
            {
                isTelekinesisHash = Animator.StringToHash(isTelekinesisBoolParam);
            }

            if (!string.IsNullOrEmpty(walkSpeedMultiplierParam))
            {
                walkSpeedMultiplierHash = Animator.StringToHash(walkSpeedMultiplierParam);
            }

            if (animator != null)
            {
                foreach (var p in animator.parameters)
                {
                    if (p.nameHash == isTelekinesisHash)
                    {
                        hasIsTelekinesisParam = true;
                    }
                    else if (p.nameHash == walkSpeedMultiplierHash)
                    {
                        hasWalkSpeedMultiplierParam = true;
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public override void SetSprintInput(bool isPressed)
        {
            if (IsTelekinesisActive)
            {
                isSprintHeld = false;
                isSprinting = false;
                return;
            }

            base.SetSprintInput(isPressed);
        }

        protected override void UpdateSprintingState()
        {
            if (IsTelekinesisActive)
            {
                // Disable sprint completely while Telekinesis is active, keeping Olly in Walk mode
                isSprintHeld = false;
                isSprinting = false;
                return;
            }

            base.UpdateSprintingState();
        }

        protected override void HandleMovement()
        {
            if (isMovementLocked || isMountedVehicle)
            {
                Vector3 lockedVel = GetLinearVelocity();
                SetLinearVelocity(new Vector3(0f, lockedVel.y, 0f));
                return;
            }

            Vector3 currentVelocity = GetLinearVelocity();
            Vector3 platformHoriz = new Vector3(activePlatformVelocity.x, 0f, activePlatformVelocity.z);

            if (rawMoveInput.sqrMagnitude < 0.001f && desiredMoveDirection.sqrMagnitude < 0.001f)
            {
                Vector3 currentHoriz = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
                Vector3 stoppedHoriz = Vector3.MoveTowards(currentHoriz, platformHoriz, deceleration * Time.fixedDeltaTime);
                SetLinearVelocity(new Vector3(stoppedHoriz.x, currentVelocity.y, stoppedHoriz.z));
                return;
            }

            float targetSpeed = isSprinting
                ? sprintSpeed
                : (IsTelekinesisActive ? (walkSpeed * telekinesisWalkSpeedMultiplier) : walkSpeed);

            Vector3 targetVelocity = platformHoriz + (desiredMoveDirection * targetSpeed);
            Vector3 currentHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
            Vector3 newHorizontal = Vector3.MoveTowards(currentHorizontal, targetVelocity, acceleration * Time.fixedDeltaTime);

            SetLinearVelocity(new Vector3(newHorizontal.x, currentVelocity.y, newHorizontal.z));
        }

        protected override void UpdateAnimation()
        {
            base.UpdateAnimation();

            if (animator != null)
            {
                if (hasIsTelekinesisParam)
                {
                    animator.SetBool(isTelekinesisHash, IsTelekinesisActive);
                }

                if (hasWalkSpeedMultiplierParam)
                {
                    float walkMult = IsTelekinesisActive ? telekinesisWalkSpeedMultiplier : 1.0f;
                    animator.SetFloat(walkSpeedMultiplierHash, walkMult);
                }
            }
        }

        /// <summary>
        /// Olly override: supports Ground Jump and mid-air Double Jump when not using Telekinesis.
        /// </summary>
        public override bool CanJump()
        {
            if (isMovementLocked || isMountedVehicle || IsTelekinesisActive) return false;

            if (Time.time - lastJumpTime < minJumpInterval) return false;

            if (isGrounded)
            {
                return maxJumps > 0;
            }

            return jumpCount >= 1 && jumpCount < maxJumps;
        }

        public override void TryJump()
        {
            if (IsTelekinesisActive)
            {
                jumpBufferTimer = 0f;
                return;
            }

            base.TryJump();
        }

        protected override void ProcessJumpBuffer()
        {
            if (IsTelekinesisActive)
            {
                jumpBufferTimer = 0f;
                return;
            }

            base.ProcessJumpBuffer();
        }

        /// <summary>
        /// Executes Olly's ground jump or mid-air double jump.
        /// </summary>
        public override void ExecuteJump()
        {
            bool isDoubleJump = (!isGrounded || jumpCount > 0);
            if (IsTelekinesisActive) return;
            if (!isDoubleJump && (!isGrounded || jumpCount > 0)) return;
            if (isDoubleJump && (jumpCount < 1 || jumpCount >= maxJumps)) return;

            lastJumpTime = Time.time;

            float force = (isDoubleJump && DoubleJumpForce > 0f) ? DoubleJumpForce : jumpForce;
            Vector3 currentVel = GetLinearVelocity();
            SetLinearVelocity(new Vector3(currentVel.x, force, currentVel.z));

            jumpCount++;
            isGrounded = false;
            jumpBufferTimer = 0f;

            if (animator != null)
            {
                if (hasJumpTriggerParam) animator.ResetTrigger(jumpTriggerHash);
                if (hasDoubleJumpTriggerParam) animator.ResetTrigger(doubleJumpTriggerHash);

                if (isDoubleJump)
                {
                    if (hasDoubleJumpTriggerParam)
                    {
                        animator.SetTrigger(doubleJumpTriggerHash);
                    }
                    else if (hasJumpTriggerParam)
                    {
                        animator.SetTrigger(jumpTriggerHash);
                    }
                }
                else if (hasJumpTriggerParam)
                {
                    animator.SetTrigger(jumpTriggerHash);
                }
            }

            if (showDebugInput)
            {
                string kind = isDoubleJump ? "Double Jump" : "Ground Jump";
                Debug.Log($"<color=cyan>[Olly] {kind} executed! jumpCount: {jumpCount}, isGrounded: {isGrounded}, force: {force}</color>");
            }
        }

        public override void SetInputActive(bool active)
        {
            base.SetInputActive(active);

            if (telekinesis != null)
            {
                telekinesis.enabled = active;
                if (!active && telekinesis.IsHoldingObject)
                {
                    telekinesis.ReleaseObject();
                }
            }
        }

        private bool IsPlayerTarget(Collider col)
        {
            if (col == null) return false;
            if (col.CompareTag("Player") || col.transform.root.CompareTag("Player")) return true;
            if (col.GetComponentInParent<BasePlayerController>() != null) return true;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1 && col.gameObject.layer == playerLayer) return true;
            return false;
        }

        private bool IsPlayerTarget(Rigidbody target)
        {
            if (target == null) return false;
            if (target.CompareTag("Player") || target.transform.root.CompareTag("Player")) return true;
            if (target.GetComponent<BasePlayerController>() != null || target.GetComponentInParent<BasePlayerController>() != null) return true;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1 && target.gameObject.layer == playerLayer) return true;
            return false;
        }

        private void SetIgnorePlayerCollisions(Rigidbody heldRb, bool ignore)
        {
            if (heldRb == null) return;
            Collider[] heldColliders = heldRb.GetComponentsInChildren<Collider>();
            if (heldColliders == null || heldColliders.Length == 0) return;

            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            for (int pIdx = 0; pIdx < players.Count; pIdx++)
            {
                var player = players[pIdx];
                if (player == null) continue;
                Collider[] playerColliders = player.GetComponentsInChildren<Collider>();
                foreach (var hCol in heldColliders)
                {
                    if (hCol == null) continue;
                    foreach (var pCol in playerColliders)
                    {
                        if (pCol != null)
                        {
                            Physics.IgnoreCollision(hCol, pCol, ignore);
                        }
                    }
                }
            }
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();

            // When dedicated OllyTelekinesis is present, it handles movement via Vector3.Lerp in Update
            if (telekinesis != null) return;

            if (isHoldingObject && targetedObject != null && telekinesisHoldPoint != null)
            {
                // Safety check: Never move or apply velocity to player characters
                if (IsPlayerTarget(targetedObject))
                {
                    ReleaseObject();
                    return;
                }

                Vector3 targetPos = telekinesisHoldPoint.position;
                Vector3 forceDirection = targetPos - targetedObject.position;
                targetedObject.linearVelocity = forceDirection * objectFollowSmoothSpeed;
            }
        }

        public virtual void OnTelekinesis(InputValue value)
        {
            if (value.isPressed)
            {
                ToggleTelekinesis();
            }
        }

        public virtual void OnTelekinesis(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                ToggleTelekinesis();
            }
        }

        public virtual void OnMoveTelekinesisXY(InputValue value)
        {
            if (telekinesis != null) telekinesis.OnMoveTelekinesisXY(value);
        }

        public virtual void OnMoveTelekinesisXY(InputAction.CallbackContext context)
        {
            if (telekinesis != null) telekinesis.OnMoveTelekinesisXY(context);
        }

        public virtual void OnMoveTelekinesisZ(InputValue value)
        {
            if (telekinesis != null) telekinesis.OnMoveTelekinesisZ(value);
        }

        public virtual void OnMoveTelekinesisZ(InputAction.CallbackContext context)
        {
            if (telekinesis != null) telekinesis.OnMoveTelekinesisZ(context);
        }

        public virtual void OnMoveTelekinesis(InputValue value)
        {
            if (telekinesis != null) telekinesis.OnMoveTelekinesis(value);
        }

        public virtual void OnMoveTelekinesis(InputAction.CallbackContext context)
        {
            if (telekinesis != null) telekinesis.OnMoveTelekinesis(context);
        }

        public virtual void ToggleTelekinesis()
        {
            if (telekinesis != null)
            {
                telekinesis.ToggleTelekinesis();
                return;
            }

            if (isHoldingObject)
            {
                ReleaseObject();
            }
            else
            {
                TryGrabObject();
            }
        }

        private void TryGrabObject()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, telekinesisRange, _legacyOverlapBuffer, telekinesisLayer);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = _legacyOverlapBuffer[i];
                if (hit == null) continue;
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

                // Explicitly ignore Player targets (Poly and Olly)
                if (IsPlayerTarget(hit)) continue;

                Rigidbody targetRb = hit.attachedRigidbody;
                if (targetRb != null && (!targetRb.isKinematic || targetRb.CompareTag("Telekinesable") || targetRb.transform.root.CompareTag("Telekinesable")))
                {
                    if (IsPlayerTarget(targetRb)) continue;

                    targetedObject = targetRb;
                    targetedObject.isKinematic = true;
                    targetedObject.useGravity = false;
                    isHoldingObject = true;

                    // Prevent held object from pushing or crushing players
                    SetIgnorePlayerCollisions(targetedObject, true);

                    if (animator != null)
                    {
                        animator.SetBool(isTelekinesisBoolParam, true);
                        animator.ResetTrigger(telekinesisTriggerParam);
                        animator.SetTrigger(telekinesisTriggerParam);
                    }
                    break;
                }
            }
        }

        public void ReleaseObject()
        {
            if (targetedObject != null)
            {
                SetIgnorePlayerCollisions(targetedObject, false);
                targetedObject.useGravity = true;
                targetedObject = null;
            }

            isHoldingObject = false;

            if (animator != null)
            {
                animator.ResetTrigger(telekinesisTriggerParam);
                animator.SetBool(isTelekinesisBoolParam, false);
            }
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, telekinesisRange);
        }
    }
}
