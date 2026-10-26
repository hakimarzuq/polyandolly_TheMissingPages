using UnityEngine;
using UnityEngine.InputSystem;

namespace PolyAndOlly.Player
{
    /// <summary>
    /// Player 1 Controller (Poly).
    /// Inherits from BasePlayerController and implements Poly's Double Jump ability.
    /// Allows jumping if isGrounded OR if jumpCount < 2, setting vertical velocity directly
    /// to completely override downward falling momentum.
    /// </summary>
    [SelectionBase]
    public class PolyController : BasePlayerController
    {
        [Header("Poly Special Ability - Double Jump")]
        [Tooltip("Force applied on the second (mid-air) jump. If <= 0, jumpForce is used.")]
        [SerializeField] private float doubleJumpForce = 8.5f;

        public float DoubleJumpForce => doubleJumpForce > 0f ? doubleJumpForce : jumpForce;
        public override PlayerType Type => PlayerType.Poly;

        protected override void Awake()
        {
            playerType = PlayerType.Poly;
            maxJumps = 2; // Poly can perform up to 2 jumps

            base.Awake();
        }

        protected virtual void Reset()
        {
            playerType = PlayerType.Poly;
            maxJumps = 2;
            jumpForce = 8.0f;
            doubleJumpForce = 8.5f;
            groundDistance = 0.2f;
        }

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
    }
}
