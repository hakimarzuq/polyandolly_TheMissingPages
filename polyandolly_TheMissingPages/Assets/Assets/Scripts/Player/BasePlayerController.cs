using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using PolyAndOlly.Cameras;

namespace PolyAndOlly.Player
{
    public enum PlayerType
    {
        Poly,
        Olly
    }

    [RequireComponent(typeof(Rigidbody))]
    public class BasePlayerController : MonoBehaviour
    {
        [Header("Player Identity")]
        [SerializeField] protected PlayerType playerType = PlayerType.Poly;

        [Header("Movement Settings")]
        [Tooltip("Standard walking speed in units per second.")]
        [SerializeField] protected float walkSpeed = 5.0f;
        [Tooltip("Sprinting speed when sprint input is held and moving.")]
        [SerializeField] protected float sprintSpeed = 9.0f;
        [SerializeField] protected float rotationSpeed = 720.0f; // Degrees per second
        [SerializeField] protected float acceleration = 35.0f;
        [SerializeField] protected float deceleration = 30.0f;

        [Header("Ground Check")]
        [Tooltip("Transform representing the position of the character's feet for ground detection.")]
        [FormerlySerializedAs("groundCheckPoint")]
        public Transform groundCheck;
        [Tooltip("Radius of the sphere check at character feet.")]
        [FormerlySerializedAs("groundCheckRadius")]
        public float groundDistance = 0.2f;
        [Tooltip("Layers recognized as walkable ground.")]
        [FormerlySerializedAs("groundLayer")]
        public LayerMask groundMask = ~0;
        [Tooltip("Current grounded status calculated via Physics.CheckSphere.")]
        public bool isGrounded;

        [Header("Jump Settings")]
        [Tooltip("Vertical impulse velocity applied when jumping.")]
        public float jumpForce = 8.0f;
        [Tooltip("Maximum jumps allowed before landing (Poly overrides to 2).")]
        public int maxJumps = 1;
        [Tooltip("Number of jumps currently performed since leaving the ground.")]
        [SerializeField] protected int jumpCount = 0;
        protected float lastJumpTime = -1f;
        protected float minJumpInterval = 0.15f;
        [Tooltip("Buffer window in seconds to preserve jump input pressed just before landing.")]
        [SerializeField] protected float jumpBufferTime = 0.2f;
        protected float jumpBufferTimer = 0f;

        [Header("Input System")]
        [Tooltip("Optional PlayerInput component reference. If attached on this GameObject, it will be automatically fetched.")]
        [SerializeField] protected PlayerInput playerInput;
        [Tooltip("Optional direct InputActionReference for Move (Vector2).")]
        [SerializeField] protected InputActionReference moveActionReference;
        [Tooltip("Optional direct InputActionReference for Sprint (Button).")]
        [SerializeField] protected InputActionReference sprintActionReference;
        [Tooltip("Optional direct InputActionReference for Jump (Button).")]
        [SerializeField] protected InputActionReference jumpActionReference;
        [Tooltip("Fallback to keyboard/gamepad if PlayerInput or ActionReference is not assigned.")]
        [SerializeField] protected bool enableStandaloneFallback = true;

        [Header("Co-op Input Isolation")]
        [Tooltip("If true, filters out keyboard crosstalk on a shared keyboard (Poly=WASD/LShift/Space, Olly=Arrows/RShift/RCtrl).")]
        [SerializeField] protected bool filterKeyboardCrosstalk = true;
        [Tooltip("If false, ignores PlayerInput events completely and uses dedicated keyboard fallback.")]
        [SerializeField] protected bool usePlayerInputEvents = true;

        [Header("Player Collision Isolation")]
        [Tooltip("If true, players act as solid obstacles and cannot push or displace each other.")]
        [SerializeField] protected bool preventPlayerPushing = true;
        [Tooltip("If true, completely disables collision between Poly and Olly so they can pass through each other.")]
        [SerializeField] protected bool ignorePlayerCollision = false;

        [Header("Camera-Relative Settings")]
        [Tooltip("Override camera if needed. If null, it will automatically query DynamicSplitScreen or fallback to Camera.main.")]
        [SerializeField] protected Camera customAssignedCamera;

        [Header("Animation")]
        [SerializeField] protected Animator animator;
        [SerializeField] protected string isWalkingBoolParam = "IsWalking";
        [SerializeField] protected string isSprintingBoolParam = "IsSprinting";
        [SerializeField] protected string jumpTriggerParam = "Jump";
        [SerializeField] protected string doubleJumpTriggerParam = "DoubleJump";
        [SerializeField] protected string isGroundedBoolParam = "IsGrounded";
        [SerializeField] protected string speedFloatParam = "Speed";

        [Header("Debug")]
        [Tooltip("Logs input values to Console so you can verify keyboard presses in real time.")]
        [SerializeField] protected bool showDebugInput = true;

        // Runtime Physics & Movement State
        protected Rigidbody rb;
        protected Vector2 rawMoveInput;
        protected Vector3 desiredMoveDirection;
        protected bool isSprintHeld;
        protected bool isSprinting;

        // Action handles from PlayerInput
        protected InputAction moveAction;
        protected InputAction sprintAction;
        protected InputAction jumpAction;
        protected bool jumpInputEventTriggered;

        // Cached Animator parameter hashes
        protected int isWalkingHash;
        protected int isSprintingHash;
        protected int jumpTriggerHash;
        protected int doubleJumpTriggerHash;
        protected int isGroundedHash;
        protected int speedHash;
        protected bool hasWalkingParam;
        protected bool hasSprintingParam;
        protected bool hasJumpTriggerParam;
        protected bool hasDoubleJumpTriggerParam;
        protected bool hasGroundedParam;
        protected bool hasSpeedParam;

        /// <summary>
        /// Can be set dynamically by DynamicSplitScreen to provide the exact rendering camera.
        /// </summary>
        public Camera CurrentActiveCamera { get; set; }

        public PlayerType Type => playerType;
        public Vector2 RawMoveInput => rawMoveInput;
        public Vector3 DesiredMoveDirection => desiredMoveDirection;
        public bool IsSprintHeld => isSprintHeld;
        public bool IsSprinting => isSprinting;
        public bool IsGrounded => isGrounded;
        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float CurrentSpeed => isSprinting ? sprintSpeed : walkSpeed;
        public float JumpForce => jumpForce;
        public int JumpCount => jumpCount;
        public int JumpsRemaining => Mathf.Max(0, maxJumps - jumpCount);
        public int MaxJumps => maxJumps;
        public bool EnableStandaloneFallback
        {
            get => enableStandaloneFallback;
            set => enableStandaloneFallback = value;
        }
        public PlayerInput PlayerInputComponent => playerInput;

        [Header("Movement Override")]
        [Tooltip("When true, movement inputs (X/Z) are ignored and rotation is frozen (e.g. during Ground Slam).")]
        [SerializeField] protected bool isMovementLocked = false;

        public bool IsMovementLocked
        {
            get => isMovementLocked;
            set
            {
                isMovementLocked = value;
                if (value)
                {
                    desiredMoveDirection = Vector3.zero;
                }
            }
        }

        public Rigidbody RigidbodyComponent => rb;

        public bool IsInputActive => (playerInput != null && playerInput.enabled) || enableStandaloneFallback;

        /// <summary>
        /// Enables or disables input processing for this character (both PlayerInput and standalone fallback polling).
        /// When disabled, immediately clears existing movement and sprint inputs.
        /// </summary>
        public virtual void SetInputActive(bool active)
        {
            if (playerInput != null)
            {
                playerInput.enabled = active;
            }
            enableStandaloneFallback = active;
            if (!active)
            {
                SetMoveInput(Vector2.zero);
                SetSprintInput(false);
            }
        }

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();

            // Strictly constrain Rigidbody rotation so physics doesn't cause tipping or rolling
            rb.constraints = RigidbodyConstraints.FreezeRotationX |
                             RigidbodyConstraints.FreezeRotationY |
                             RigidbodyConstraints.FreezeRotationZ;

            // Interpolate for smooth visual movement
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            // Continuous Dynamic collision detection prevents tunneling through walls/objects at high speed
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (playerInput == null)
            {
                playerInput = GetComponent<PlayerInput>();
            }

            BindInputActions();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            // Strictly disable Root Motion so Rigidbody handles movement and prevents floor clipping
            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            // Auto-locate GroundCheckPoint child if groundCheck is unassigned
            if (groundCheck == null)
            {
                Transform found = transform.Find("GroundCheckPoint") ?? transform.Find("GroundCheck");
                if (found != null)
                {
                    groundCheck = found;
                }
            }

            // Ensure groundMask is not left as 'Nothing'
            if (groundMask.value == 0)
            {
                groundMask = ~0;
            }

            // Cache animator hash parameters
            if (!string.IsNullOrEmpty(isWalkingBoolParam))
            {
                isWalkingHash = Animator.StringToHash(isWalkingBoolParam);
            }

            if (!string.IsNullOrEmpty(isSprintingBoolParam))
            {
                isSprintingHash = Animator.StringToHash(isSprintingBoolParam);
            }

            if (!string.IsNullOrEmpty(jumpTriggerParam))
            {
                jumpTriggerHash = Animator.StringToHash(jumpTriggerParam);
            }

            if (!string.IsNullOrEmpty(doubleJumpTriggerParam))
            {
                doubleJumpTriggerHash = Animator.StringToHash(doubleJumpTriggerParam);
            }

            if (!string.IsNullOrEmpty(isGroundedBoolParam))
            {
                isGroundedHash = Animator.StringToHash(isGroundedBoolParam);
            }

            if (!string.IsNullOrEmpty(speedFloatParam))
            {
                speedHash = Animator.StringToHash(speedFloatParam);
            }

            jumpCount = 0;
            CheckAnimatorParameters();
        }

        protected virtual void Start()
        {
            ApplyPlayerCollisionSettings();
        }

        public virtual void ApplyPlayerCollisionSettings()
        {
            if (ignorePlayerCollision)
            {
                Collider ownCollider = GetComponent<Collider>();
                if (ownCollider != null)
                {
#if UNITY_6000_0_OR_NEWER
                    BasePlayerController[] allPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
                    BasePlayerController[] allPlayers = Object.FindObjectsOfType<BasePlayerController>(true);
#endif
                    foreach (var otherPlayer in allPlayers)
                    {
                        if (otherPlayer != this)
                        {
                            Collider otherCollider = otherPlayer.GetComponent<Collider>();
                            if (otherCollider != null)
                            {
                                Physics.IgnoreCollision(ownCollider, otherCollider, true);
                            }
                        }
                    }
                }
            }
        }

        protected void CheckAnimatorParameters()
        {
            if (animator == null) return;
            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.nameHash == isWalkingHash) hasWalkingParam = true;
                if (param.nameHash == isSprintingHash) hasSprintingParam = true;
                if (param.nameHash == jumpTriggerHash) hasJumpTriggerParam = true;
                if (param.nameHash == doubleJumpTriggerHash) hasDoubleJumpTriggerParam = true;
                if (param.nameHash == isGroundedHash) hasGroundedParam = true;
                if (param.nameHash == speedHash) hasSpeedParam = true;
            }
        }

        protected virtual void BindInputActions()
        {
            if (playerInput != null && playerInput.actions != null)
            {
                if (moveAction == null) moveAction = playerInput.actions.FindAction("Move");
                if (sprintAction == null) sprintAction = playerInput.actions.FindAction("Sprint");
                if (jumpAction == null) jumpAction = playerInput.actions.FindAction("Jump");
            }
        }

        protected virtual void OnEnable()
        {
            BindInputActions();

            if (moveActionReference != null && moveActionReference.action != null)
            {
                moveActionReference.action.Enable();
            }

            if (sprintActionReference != null && sprintActionReference.action != null)
            {
                sprintActionReference.action.Enable();
            }

            if (jumpActionReference != null && jumpActionReference.action != null)
            {
                jumpActionReference.action.Enable();
            }
        }

        protected virtual void OnDisable()
        {
            if (moveActionReference != null && moveActionReference.action != null)
            {
                moveActionReference.action.Disable();
            }

            if (sprintActionReference != null && sprintActionReference.action != null)
            {
                sprintActionReference.action.Disable();
            }

            if (jumpActionReference != null && jumpActionReference.action != null)
            {
                jumpActionReference.action.Disable();
            }
        }

        protected virtual void Update()
        {
            // Strictly prevent animations from driving root motion, which causes diagonal drift
            if (animator != null && animator.applyRootMotion)
            {
                animator.applyRootMotion = false;
            }

            CheckGroundStatus();
            ProcessJumpBuffer();
            PollInput();
            ComputeCameraRelativeDirection();
            UpdateSprintingState();
            UpdateAnimation();
        }

        protected virtual void FixedUpdate()
        {
            HandleMovement();
            HandleRotation();
        }

        #region Ground Check Logic

        /// <summary>
        /// Robust ground check using Physics.CheckSphere at groundCheck.position,
        /// filtering out own colliders to prevent false-positive self-grounding.
        /// </summary>
        protected virtual void CheckGroundStatus()
        {
            Vector3 vel = GetLinearVelocity();

            // Ascent guard: While actively moving upward shortly after a jump, character cannot be grounded.
            // This prevents the ground check sphere from touching the floor during initial liftoff.
            if (vel.y > 0.1f && (Time.time - lastJumpTime < minJumpInterval))
            {
                isGrounded = false;
                return;
            }

            Vector3 checkPos = groundCheck != null
                ? groundCheck.position
                : transform.position + Vector3.up * 0.05f;

            LayerMask mask = (groundMask.value != 0) ? groundMask : ~0;

            // Calculate isGrounded using Physics.CheckSphere as requested
            bool hit = Physics.CheckSphere(checkPos, groundDistance, mask, QueryTriggerInteraction.Ignore);

            if (!hit)
            {
                isGrounded = false;
            }
            else
            {
                // Verify that the hit collider is not the character's own body
                Collider[] hits = Physics.OverlapSphere(checkPos, groundDistance, mask, QueryTriggerInteraction.Ignore);
                bool hitOther = false;
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i].transform != transform && !hits[i].transform.IsChildOf(transform))
                    {
                        hitOther = true;
                        break;
                    }
                }
                isGrounded = hitOther;
            }

            // Jump Reset Logic: Reset jumpCount back to 0 when isGrounded is true and character is not actively jumping upwards
            if (isGrounded && vel.y <= 0.1f && (Time.time - lastJumpTime >= minJumpInterval))
            {
                jumpCount = 0;
            }
            // If character fell into mid-air without jumping (walked off ledge), consume the first jump so only double jump is available
            else if (!isGrounded && jumpCount == 0 && vel.y < -0.5f)
            {
                jumpCount = 1;
            }
        }

        public virtual void ResetJumps()
        {
            jumpCount = 0;
        }

        #endregion

        #region Input Handling

        /// <summary>
        /// Reads input from Action Reference, PlayerInput, or Standalone Fallback.
        /// Merges sources cleanly so idle PlayerInput does not cancel out active fallback (and vice versa).
        /// </summary>
        protected virtual void PollInput()
        {
            if (playerInput != null && playerInput.actions != null && (sprintAction == null || jumpAction == null || moveAction == null))
            {
                BindInputActions();
            }

            Vector2 moveVal = Vector2.zero;

            // 1. Move Input from PlayerInput
            if (moveActionReference != null && moveActionReference.action != null)
            {
                moveVal = moveActionReference.action.ReadValue<Vector2>();
            }
            else if (moveAction != null && moveAction.enabled)
            {
                moveVal = moveAction.ReadValue<Vector2>();
            }

            // 2. Standalone Fallback Move Input
            Vector2 fallback = Vector2.zero;
            if (enableStandaloneFallback)
            {
                fallback = ReadStandaloneFallbackMoveInput();
            }

            // Choose whichever input source has active deflection
            Vector2 combinedMove = (moveVal.sqrMagnitude >= fallback.sqrMagnitude) ? moveVal : fallback;

            // Apply analog stick deadzone (0.15) to prevent stick drift from causing crawling or stuttering
            if (combinedMove.magnitude < 0.15f)
            {
                combinedMove = Vector2.zero;
            }
            else
            {
                combinedMove = Vector2.ClampMagnitude(combinedMove, 1.0f);
            }

            SetMoveInput(combinedMove);

            // 3. Sprint Input (Strict Hold to Sprint)
            bool sprintActive = false;

            if (sprintActionReference != null && sprintActionReference.action != null)
            {
                sprintActive = sprintActionReference.action.IsPressed();
            }
            else if (sprintAction != null && sprintAction.enabled)
            {
                sprintActive = sprintAction.IsPressed();
            }

            if (enableStandaloneFallback && ReadStandaloneFallbackSprintInput())
            {
                sprintActive = true;
            }

            SetSprintInput(sprintActive);

            // 4. Jump Input (Action or Standalone Fallback, strictly processed in Update once per press)
            bool jumpPressed = jumpInputEventTriggered;
            jumpInputEventTriggered = false; // Consume immediately so event cannot trigger multiple jumps

            if (jumpActionReference != null && jumpActionReference.action != null)
            {
                jumpPressed |= jumpActionReference.action.WasPressedThisFrame();
            }
            else if (jumpAction != null && jumpAction.enabled)
            {
                jumpPressed |= jumpAction.WasPressedThisFrame();
            }

            if (enableStandaloneFallback && ReadStandaloneFallbackJumpInput())
            {
                jumpPressed = true;
            }

            // Legacy Input fallback if enabled
            if (!jumpPressed)
            {
                try
                {
                    if (Input.GetButtonDown("Jump"))
                    {
                        jumpPressed = true;
                    }
                }
                catch { }
            }

            if (jumpPressed)
            {
                TryJump();
            }
        }

        /// <summary>
        /// Standalone fallback reading WASD + Gamepad 1 for Poly, Arrow Keys + Gamepad 2 for Olly.
        /// </summary>
        protected virtual Vector2 ReadStandaloneFallbackMoveInput()
        {
            Vector2 input = Vector2.zero;

            if (playerType == PlayerType.Poly)
            {
                // Player 1 (Poly): Keyboard WASD
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.wKey.isPressed) input.y += 1f;
                    if (Keyboard.current.sKey.isPressed) input.y -= 1f;
                    if (Keyboard.current.aKey.isPressed) input.x -= 1f;
                    if (Keyboard.current.dKey.isPressed) input.x += 1f;
                }

                // Gamepad 1 (First Gamepad)
                if (Gamepad.all.Count > 0 && Gamepad.all[0] != null)
                {
                    Vector2 stick = Gamepad.all[0].leftStick.ReadValue();
                    if (stick.magnitude > 0.15f && stick.sqrMagnitude > input.sqrMagnitude)
                    {
                        input = stick;
                    }
                }
            }
            else
            {
                // Player 2 (Olly): Keyboard Arrow Keys
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.upArrowKey.isPressed) input.y += 1f;
                    if (Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
                    if (Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
                    if (Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
                }

                // Gamepad 2 (Second Gamepad, or fallback to Gamepad 1 if solo testing)
                Gamepad pad = (Gamepad.all.Count > 1 && Gamepad.all[1] != null) ? Gamepad.all[1] : (Gamepad.all.Count > 0 ? Gamepad.all[0] : null);
                if (pad != null)
                {
                    Vector2 stick = pad.leftStick.ReadValue();
                    if (stick.magnitude > 0.15f && stick.sqrMagnitude > input.sqrMagnitude)
                    {
                        input = stick;
                    }
                }
            }

            return Vector2.ClampMagnitude(input, 1f);
        }

        /// <summary>
        /// Standalone fallback reading LeftShift for Poly, RightShift for Olly.
        /// </summary>
        protected virtual bool ReadStandaloneFallbackSprintInput()
        {
            if (playerType == PlayerType.Poly)
            {
                if (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed)
                {
                    return true;
                }

                if (Gamepad.all.Count > 0 && Gamepad.all[0] != null)
                {
                    if (Gamepad.all[0].leftStickButton.isPressed ||
                        Gamepad.all[0].leftShoulder.isPressed ||
                        (Gamepad.all[0].leftTrigger != null && Gamepad.all[0].leftTrigger.isPressed))
                    {
                        return true;
                    }
                }
            }
            else
            {
                if (Keyboard.current != null && Keyboard.current.rightShiftKey.isPressed)
                {
                    return true;
                }

                Gamepad pad = (Gamepad.all.Count > 1 && Gamepad.all[1] != null) ? Gamepad.all[1] : (Gamepad.all.Count > 0 ? Gamepad.all[0] : null);
                if (pad != null)
                {
                    if (pad.leftStickButton.isPressed ||
                        pad.leftShoulder.isPressed ||
                        (pad.leftTrigger != null && pad.leftTrigger.isPressed))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Standalone fallback reading Space for Poly, Right Ctrl for Olly.
        /// </summary>
        protected virtual bool ReadStandaloneFallbackJumpInput()
        {
            if (playerType == PlayerType.Poly)
            {
                if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    return true;
                }

                if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
                {
                    return true;
                }

                if (Gamepad.all.Count > 0 && Gamepad.all[0] != null && Gamepad.all[0].buttonSouth.wasPressedThisFrame)
                {
                    return true;
                }
            }
            else
            {
                if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.rightCtrlKey.wasPressedThisFrame))
                {
                    return true;
                }

                if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
                {
                    return true;
                }

                Gamepad pad = (Gamepad.all.Count > 1 && Gamepad.all[1] != null) ? Gamepad.all[1] : (Gamepad.all.Count > 0 ? Gamepad.all[0] : null);
                if (pad != null && pad.buttonSouth.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        #region Move Callbacks

        public virtual void OnMove(InputValue value)
        {
            if (!usePlayerInputEvents) return;
            Vector2 val = value.Get<Vector2>();
            if (val.magnitude < 0.15f) val = Vector2.zero;
            if (showDebugInput && val.sqrMagnitude > 0.001f)
            {
                Debug.Log($"<color=cyan>[{playerType}] OnMove (InputValue)</color> received: {val}");
            }
            SetMoveInput(val);
        }

        public virtual void OnMove(InputAction.CallbackContext context)
        {
            if (!usePlayerInputEvents) return;
            Vector2 val = context.ReadValue<Vector2>();
            if (val.magnitude < 0.15f) val = Vector2.zero;
            if (showDebugInput && val.sqrMagnitude > 0.001f)
            {
                Debug.Log($"<color=yellow>[{playerType}] OnMove (CallbackContext)</color> received: {val}");
            }
            SetMoveInput(val);
        }

        public virtual void OnMoveUnityEvent(InputAction.CallbackContext context)
        {
            OnMove(context);
        }

        public virtual void OnMove_P1(InputValue value) { if (playerType == PlayerType.Poly) OnMove(value); }
        public virtual void OnMove_P2(InputValue value) { if (playerType == PlayerType.Olly) OnMove(value); }
        public virtual void OnMove_Poly(InputValue value) { if (playerType == PlayerType.Poly) OnMove(value); }
        public virtual void OnMove_Olly(InputValue value) { if (playerType == PlayerType.Olly) OnMove(value); }

        #endregion

        #region Sprint Callbacks

        public virtual void OnSprint(InputAction.CallbackContext context)
        {
            if (!usePlayerInputEvents) return;

            if (context.performed)
            {
                if (showDebugInput) Debug.Log($"<color=yellow>[{playerType}] OnSprint (CallbackContext)</color> performed (Hold)");
                SetSprintInput(true);
            }
            else if (context.canceled)
            {
                if (showDebugInput) Debug.Log($"<color=yellow>[{playerType}] OnSprint (CallbackContext)</color> canceled (Release)");
                SetSprintInput(false);
            }
        }

        public virtual void OnSprint(InputValue value)
        {
            if (!usePlayerInputEvents) return;
            bool pressed = value.isPressed;
            if (showDebugInput) Debug.Log($"<color=cyan>[{playerType}] OnSprint (InputValue)</color> isPressed: {pressed}");
            SetSprintInput(pressed);
        }

        public virtual void OnSprintUnityEvent(InputAction.CallbackContext context)
        {
            OnSprint(context);
        }

        public virtual void OnSprint_P1(InputValue value) { if (playerType == PlayerType.Poly) OnSprint(value); }
        public virtual void OnSprint_P2(InputValue value) { if (playerType == PlayerType.Olly) OnSprint(value); }
        public virtual void OnSprint_Poly(InputValue value) { if (playerType == PlayerType.Poly) OnSprint(value); }
        public virtual void OnSprint_Olly(InputValue value) { if (playerType == PlayerType.Olly) OnSprint(value); }

        #endregion

        #region Jump Callbacks

        /// <summary>
        /// Unity New Input System callback handler for Jump action.
        /// Strictly triggers only when context.performed is true and marks flag for Update() processing.
        /// </summary>
        public virtual void OnJump(InputAction.CallbackContext context)
        {
            if (!usePlayerInputEvents) return;

            if (context.performed)
            {
                if (showDebugInput) Debug.Log($"<color=yellow>[{playerType}] OnJump (CallbackContext)</color> performed");
                jumpInputEventTriggered = true;
            }
        }

        /// <summary>
        /// Unity New Input System message handler when using PlayerInput 'Send Messages'.
        /// Sets flag to be consumed exclusively inside Update().
        /// </summary>
        public virtual void OnJump(InputValue value)
        {
            if (!usePlayerInputEvents) return;

            if (value.isPressed)
            {
                if (showDebugInput) Debug.Log($"<color=cyan>[{playerType}] OnJump (InputValue)</color> isPressed");
                jumpInputEventTriggered = true;
            }
        }

        public virtual void OnJumpUnityEvent(InputAction.CallbackContext context)
        {
            OnJump(context);
        }

        public virtual void OnJump_P1(InputValue value) { if (playerType == PlayerType.Poly) OnJump(value); }
        public virtual void OnJump_P2(InputValue value) { if (playerType == PlayerType.Olly) OnJump(value); }
        public virtual void OnJump_Poly(InputValue value) { if (playerType == PlayerType.Poly) OnJump(value); }
        public virtual void OnJump_Olly(InputValue value) { if (playerType == PlayerType.Olly) OnJump(value); }

        #endregion

        public virtual void SetMoveInput(Vector2 input)
        {
            if (filterKeyboardCrosstalk && Keyboard.current != null)
            {
                // Only filter keyboard crosstalk if this input did not originate from a deflected gamepad stick
                bool isGamepadActive = false;
                if (Gamepad.all.Count > 0)
                {
                    for (int i = 0; i < Gamepad.all.Count; i++)
                    {
                        if (Gamepad.all[i] != null && Gamepad.all[i].leftStick.ReadValue().sqrMagnitude > 0.02f)
                        {
                            isGamepadActive = true;
                            break;
                        }
                    }
                }

                if (!isGamepadActive)
                {
                    if (playerType == PlayerType.Poly)
                    {
                        bool isArrowPressed = Keyboard.current.upArrowKey.isPressed ||
                                              Keyboard.current.downArrowKey.isPressed ||
                                              Keyboard.current.leftArrowKey.isPressed ||
                                              Keyboard.current.rightArrowKey.isPressed;
                        bool isWasdPressed = Keyboard.current.wKey.isPressed ||
                                             Keyboard.current.sKey.isPressed ||
                                             Keyboard.current.aKey.isPressed ||
                                             Keyboard.current.dKey.isPressed;

                        if (isArrowPressed && !isWasdPressed)
                        {
                            rawMoveInput = Vector2.zero;
                            return;
                        }
                    }
                    else // Olly
                    {
                        bool isWasdPressed = Keyboard.current.wKey.isPressed ||
                                             Keyboard.current.sKey.isPressed ||
                                             Keyboard.current.aKey.isPressed ||
                                             Keyboard.current.dKey.isPressed;
                        bool isArrowPressed = Keyboard.current.upArrowKey.isPressed ||
                                              Keyboard.current.downArrowKey.isPressed ||
                                              Keyboard.current.leftArrowKey.isPressed ||
                                              Keyboard.current.rightArrowKey.isPressed;

                        if (isWasdPressed && !isArrowPressed)
                        {
                            rawMoveInput = Vector2.zero;
                            return;
                        }
                    }
                }
            }

            rawMoveInput = Vector2.ClampMagnitude(input, 1f);
        }

        public virtual void SetSprintInput(bool isPressed)
        {
            if (!isPressed)
            {
                isSprintHeld = false;
                return;
            }

            if (filterKeyboardCrosstalk && Keyboard.current != null)
            {
                if (playerType == PlayerType.Poly)
                {
                    bool isPolyShift = Keyboard.current.leftShiftKey.isPressed;
                    Gamepad pad = (Gamepad.all.Count > 0) ? Gamepad.all[0] : null;
                    bool isPolyGamepad = (pad != null &&
                                          (pad.leftStickButton.isPressed ||
                                           pad.leftShoulder.isPressed ||
                                           (pad.leftTrigger != null && pad.leftTrigger.isPressed)));

                    if (!isPolyShift && !isPolyGamepad && (playerInput == null || !playerInput.enabled))
                    {
                        isSprintHeld = false;
                        return;
                    }
                }
                else // Olly
                {
                    bool isOllyShift = Keyboard.current.rightShiftKey.isPressed;
                    // Support Gamepad 2 if multiple gamepads are present, or Gamepad 1 for solo testing
                    Gamepad pad = (Gamepad.all.Count > 1 && Gamepad.all[1] != null) ? Gamepad.all[1] : (Gamepad.all.Count > 0 ? Gamepad.all[0] : null);
                    bool isOllyGamepad = (pad != null &&
                                          (pad.leftStickButton.isPressed ||
                                           pad.leftShoulder.isPressed ||
                                           (pad.leftTrigger != null && pad.leftTrigger.isPressed)));

                    if (!isOllyShift && !isOllyGamepad && (playerInput == null || !playerInput.enabled))
                    {
                        isSprintHeld = false;
                        return;
                    }
                }
            }

            isSprintHeld = true;
        }

        #endregion

        #region Jump Logic

        public virtual bool CanJump()
        {
            if (isMovementLocked) return false;
            if (Time.time - lastJumpTime < minJumpInterval) return false;

            // Ground Jump: only allowed if grounded
            if (isGrounded)
            {
                return maxJumps > 0;
            }

            // Mid-air Jump (e.g. Double Jump): strictly allowed only if airborne and hasn't exhausted maxJumps
            return jumpCount >= 1 && jumpCount < maxJumps;
        }

        public virtual void TryJump()
        {
            if (filterKeyboardCrosstalk && Keyboard.current != null)
            {
                if (playerType == PlayerType.Poly)
                {
                    // Poly strictly uses Space; ignore if only RightCtrl is pressed
                    if (Keyboard.current.rightCtrlKey.isPressed && !Keyboard.current.spaceKey.isPressed)
                    {
                        return;
                    }
                }
            }

            if (CanJump())
            {
                jumpBufferTimer = 0f;
                ExecuteJump();
            }
            else
            {
                // Only buffer if airborne and falling towards the ground, to buffer landing ground jump
                Vector3 vel = GetLinearVelocity();
                if (!isGrounded && vel.y < 0.5f)
                {
                    jumpBufferTimer = jumpBufferTime;
                }
            }
        }

        protected virtual void ProcessJumpBuffer()
        {
            if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer -= Time.deltaTime;
                // Jump buffer is strictly for buffering a ground jump upon landing!
                if (isGrounded && Time.time - lastJumpTime >= minJumpInterval && CanJump())
                {
                    jumpBufferTimer = 0f;
                    ExecuteJump();
                }
            }
        }

        public virtual void ExecuteJump()
        {
            lastJumpTime = Time.time;

            Vector3 currentVel = GetLinearVelocity();
            // Apply upward force by setting velocity (completely overrides downward momentum)
            SetLinearVelocity(new Vector3(currentVel.x, jumpForce, currentVel.z));

            jumpCount++;
            isGrounded = false;
            jumpBufferTimer = 0f;

            TriggerJumpAnimation();

            if (showDebugInput)
            {
                Debug.Log($"<color=green>[{playerType}] Jump #{jumpCount} executed! isGrounded: {isGrounded}, Force: {jumpForce}</color>");
            }
        }

        protected virtual void TriggerJumpAnimation()
        {
            if (animator != null)
            {
                if (hasJumpTriggerParam)
                {
                    animator.ResetTrigger(jumpTriggerHash);
                    animator.SetTrigger(jumpTriggerHash);
                }
                else
                {
                    animator.ResetTrigger("Jump");
                    animator.SetTrigger("Jump");
                }
            }
        }

        #endregion

        #region Camera-Relative Logic

        /// <summary>
        /// Calculates Camera-Relative movement direction.
        /// Extracts Camera.main or active camera's forward and right vectors,
        /// flattens Y axis to 0f, normalizes them, and multiplies by input to produce moveDirection.
        /// </summary>
        protected virtual void ComputeCameraRelativeDirection()
        {
            // 1. Determine active camera (assigned camera, split camera, or Camera.main fallback)
            Camera cam = GetActiveCamera();
            if (cam == null)
            {
                cam = Camera.main;
            }

            // 2. Read Horizontal and Vertical inputs
            float horizontalInput = rawMoveInput.x;
            float verticalInput = rawMoveInput.y;

            // Fallback: If rawMoveInput is 0 and standalone fallback is active, read legacy Input.GetAxis
            if (Mathf.Approximately(horizontalInput, 0f) && Mathf.Approximately(verticalInput, 0f) && enableStandaloneFallback)
            {
                try
                {
                    if (playerType == PlayerType.Poly)
                    {
                        horizontalInput = Input.GetAxis("Horizontal");
                        verticalInput = Input.GetAxis("Vertical");
                    }
                }
                catch
                {
                    // Catch if Input axes are not configured in Input Manager
                }
            }

            // If input is zero, stop movement
            if (Mathf.Abs(horizontalInput) < 0.001f && Mathf.Abs(verticalInput) < 0.001f)
            {
                desiredMoveDirection = Vector3.zero;
                return;
            }

            // 3. Extract camera forward and right vectors
            Vector3 camForward = cam != null ? cam.transform.forward : Vector3.forward;
            Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;

            // 4. Flatten Y axis to 0f and Normalize so character doesn't float or sink
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            // 5. Multiply input by flattened camera vectors to produce moveDirection
            Vector3 moveDirection = (camForward * verticalInput) + (camRight * horizontalInput);

            // Normalize diagonal movement to prevent moving faster diagonally
            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }

            desiredMoveDirection = moveDirection;
        }

        public virtual Camera GetActiveCamera()
        {
            if (customAssignedCamera != null)
            {
                return customAssignedCamera;
            }

            if (CurrentActiveCamera != null)
            {
                return CurrentActiveCamera;
            }

            string expectedCamName = (playerType == PlayerType.Poly) ? "Poly Camera" : "Olly Camera";
            GameObject camObj = GameObject.Find(expectedCamName);
            if (camObj != null)
            {
                Camera foundCam = camObj.GetComponent<Camera>();
                if (foundCam != null)
                {
                    customAssignedCamera = foundCam;
                    return customAssignedCamera;
                }
            }

#if UNITY_6000_0_OR_NEWER
            CameraController[] allCamControllers = Object.FindObjectsByType<CameraController>();
#else
            CameraController[] allCamControllers = Object.FindObjectsOfType<CameraController>();
#endif
            foreach (var cc in allCamControllers)
            {
                if (cc.Target == transform)
                {
                    customAssignedCamera = cc.CameraComponent;
                    if (customAssignedCamera != null) return customAssignedCamera;
                }
            }

            return Camera.main;
        }

        #endregion

        #region Movement & Rotation

        protected virtual void UpdateSprintingState()
        {
            isSprinting = isSprintHeld && (rawMoveInput.sqrMagnitude > 0.001f);
        }

        protected virtual void HandleMovement()
        {
            if (isMovementLocked)
            {
                Vector3 lockedVel = GetLinearVelocity();
                SetLinearVelocity(new Vector3(0f, lockedVel.y, 0f));
                return;
            }

            Vector3 currentVelocity = GetLinearVelocity();

            // When player provides no movement input (idle):
            if (rawMoveInput.sqrMagnitude < 0.001f && desiredMoveDirection.sqrMagnitude < 0.001f)
            {
                // Smoothly decelerate horizontal velocity to zero without freezing Rigidbody position constraints
                Vector3 currentHoriz = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
                Vector3 stoppedHoriz = Vector3.MoveTowards(currentHoriz, Vector3.zero, deceleration * Time.fixedDeltaTime);
                SetLinearVelocity(new Vector3(stoppedHoriz.x, currentVelocity.y, stoppedHoriz.z));
                return;
            }

            float targetSpeed = isSprinting ? sprintSpeed : walkSpeed;
            Vector3 targetVelocity = desiredMoveDirection * targetSpeed;

            Vector3 currentHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
            Vector3 newHorizontal = Vector3.MoveTowards(currentHorizontal, targetVelocity, acceleration * Time.fixedDeltaTime);

            // Maintain current vertical velocity (gravity / jumping)
            SetLinearVelocity(new Vector3(newHorizontal.x, currentVelocity.y, newHorizontal.z));
        }

        protected virtual void HandleRotation()
        {
            if (isMovementLocked) return;

            if (desiredMoveDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredMoveDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
            }
        }

        /// <summary>
        /// Prevents players from pushing or shifting each other when colliding.
        /// Strips velocity components directed into the other player so neither can be shoved.
        /// </summary>
        protected virtual void OnCollisionStay(Collision collision)
        {
            if (!preventPlayerPushing || ignorePlayerCollision) return;

            // Check if colliding with another player
            if (collision.gameObject.CompareTag("Player") || collision.gameObject.GetComponent<BasePlayerController>() != null)
            {
                Vector3 currentVel = GetLinearVelocity();
                Vector3 horizontalVel = new Vector3(currentVel.x, 0f, currentVel.z);

                for (int i = 0; i < collision.contactCount; i++)
                {
                    ContactPoint contact = collision.GetContact(i);
                    Vector3 normal = contact.normal;
                    normal.y = 0f;

                    if (normal.sqrMagnitude > 0.001f)
                    {
                        normal.Normalize();
                        // If horizontal velocity points into the other player (opposing contact normal)
                        float dot = Vector3.Dot(horizontalVel, normal);
                        if (dot < 0f)
                        {
                            // Strip velocity pointing directly into the other player so they cannot be pushed
                            horizontalVel -= normal * dot;
                        }
                    }
                }

                SetLinearVelocity(new Vector3(horizontalVel.x, currentVel.y, horizontalVel.z));
            }
        }

        #endregion

        #region Animation

        protected virtual void UpdateAnimation()
        {
            if (animator == null) return;

            bool isMoving = rawMoveInput.sqrMagnitude > 0.01f;

            // Ensure animator.SetBool("IsGrounded", isGrounded) is called continuously in Update()
            if (hasGroundedParam)
            {
                animator.SetBool(isGroundedHash, isGrounded);
            }
            else
            {
                animator.SetBool("IsGrounded", isGrounded);
            }

            if (hasWalkingParam)
            {
                animator.SetBool(isWalkingHash, isMoving);
            }
            else
            {
                try { animator.SetBool("IsWalking", isMoving); } catch {}
            }

            if (hasSprintingParam)
            {
                animator.SetBool(isSprintingHash, isSprinting);
            }
            else
            {
                try { animator.SetBool("IsSprinting", isSprinting); } catch {}
            }

            if (hasSpeedParam)
            {
                float currentSpeedRatio = isSprinting ? (sprintSpeed / Mathf.Max(walkSpeed, 0.01f)) : 1.0f;
                animator.SetFloat(speedHash, rawMoveInput.magnitude * currentSpeedRatio);
            }
        }

        protected virtual void OnAnimatorMove()
        {
            // Strictly override root motion so Rigidbody handles movement and prevents diagonal drift
            if (animator != null && animator.applyRootMotion)
            {
                animator.applyRootMotion = false;
            }
        }

        #endregion

        #region Velocity Helpers (Unity 6 Compatibility)

        public Vector3 GetLinearVelocity()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb == null) return Vector3.zero;
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public void SetLinearVelocity(Vector3 velocity)
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb == null || rb.isKinematic) return;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = velocity;
#else
            rb.velocity = velocity;
#endif
        }

        #endregion

        #region Gizmos

        /// <summary>
        /// Draws a wire sphere at groundCheck.position with groundDistance radius in the Scene view,
        /// colored green when grounded and red when airborne.
        /// </summary>
        protected virtual void OnDrawGizmos()
        {
            Vector3 checkPos = groundCheck != null
                ? groundCheck.position
                : transform.position + Vector3.up * 0.05f;

            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(checkPos, groundDistance);
        }

        protected virtual void OnDrawGizmosSelected()
        {
        }

        #endregion
    }
}
