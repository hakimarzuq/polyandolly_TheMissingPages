using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;

namespace PolyAndOlly.Cameras
{
    public enum ScreenSide
    {
        LeftHalf,   // Rect(0, 0, 0.5, 1) - Poly
        RightHalf,  // Rect(0.5, 0, 0.5, 1) - Olly
        FullScreen, // Rect(0, 0, 1, 1)
        Custom      // Manual configuration in Inspector
    }

    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        [Header("Split-Screen Viewport Configuration")]
        [Tooltip("Automatically sets the Camera Viewport Rect for split-screen.")]
        [SerializeField] private ScreenSide screenSide = ScreenSide.LeftHalf;

        [Header("Target & Offsets")]
        [Tooltip("The player transform to follow (Poly or Olly).")]
        [SerializeField] private Transform target;

        [Tooltip("Vertical offset above player pivot to aim at (e.g. 1.2m for chest/head level).")]
        [SerializeField] private float lookAtHeightOffset = 1.2f;

        [Header("360 FreeLook Orbit Controls")]
        [Tooltip("Enables 360-degree orbital rotation around the target using Right Stick / Mouse.")]
        [SerializeField] private bool enableFreeLook = true;

        [Tooltip("Horizontal rotation speed (Yaw) in degrees per second.")]
        [SerializeField] private float yawSpeed = 160.0f;

        [Tooltip("Vertical rotation speed (Pitch) in degrees per second.")]
        [SerializeField] private float pitchSpeed = 100.0f;

        [Tooltip("Mouse look sensitivity multiplier.")]
        [SerializeField] private float mouseSensitivity = 0.12f;

        [Tooltip("Minimum vertical angle (looking up from below).")]
        [SerializeField] private float minPitch = -15.0f;

        [Tooltip("Maximum vertical angle (looking down from above).")]
        [SerializeField] private float maxPitch = 60.0f;

        [Tooltip("Invert vertical look axis.")]
        [SerializeField] private bool invertY = false;

        [Tooltip("Desired distance from the camera to the target pivot.")]
        [SerializeField] private float cameraDistance = 6.5f;

        [Tooltip("Rotation smoothing speed.")]
        [SerializeField] private float rotationSmoothSpeed = 15.0f;

        [Header("Smooth Follow Settings")]
        [Tooltip("Position interpolation speed for Vector3.Lerp.")]
        [SerializeField] private float smoothSpeed = 8.5f;

        [Header("Obstacle Avoidance / Anti-Clip")]
        [Tooltip("Pulls the camera closer to the player if an obstacle is between them.")]
        [SerializeField] private bool enableObstacleAvoidance = true;
        [SerializeField] private LayerMask obstacleLayers = ~0;
        [SerializeField] private float minCameraDistance = 1.2f;
        [SerializeField] private float collisionRadius = 0.25f;

        [Header("Static Mode Fallback (When FreeLook = False)")]
        [Tooltip("Offset relative to the player when freeLook is disabled.")]
        [SerializeField] private Vector3 staticOffset = new Vector3(0f, 4.5f, -6.5f);
        [Tooltip("If true, rotates behind the player when they turn in static mode.")]
        [SerializeField] private bool rotateWithTarget = false;

        [Header("Input Action Reference (Optional)")]
        [SerializeField] private InputActionReference lookActionReference;

        private Camera cam;
        private float currentYaw = 0f;
        private float currentPitch = 20f;
        private float currentDistance = 6.5f;

        public Camera CameraComponent => cam;
        public Transform Target
        {
            get => target;
            set => target = value;
        }

        public bool EnableFreeLook
        {
            get => enableFreeLook;
            set => enableFreeLook = value;
        }

        public float CurrentYaw => currentYaw;
        public float CurrentPitch => currentPitch;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            ApplyViewportRect();
        }

        private void Start()
        {
            currentDistance = cameraDistance;

            // Initialize yaw and pitch from current scene orientation
            float initialPitch = transform.eulerAngles.x;
            if (initialPitch > 180f) initialPitch -= 360f;
            currentPitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);
            currentYaw = transform.eulerAngles.y;
        }

        private void OnValidate()
        {
            if (cam == null) cam = GetComponent<Camera>();
            ApplyViewportRect();
        }

        public void ApplyViewportRect()
        {
            if (cam == null) return;

            switch (screenSide)
            {
                case ScreenSide.LeftHalf:
                    cam.rect = new Rect(0f, 0f, 0.5f, 1f);
                    break;
                case ScreenSide.RightHalf:
                    cam.rect = new Rect(0.5f, 0f, 0.5f, 1f);
                    break;
                case ScreenSide.FullScreen:
                    cam.rect = new Rect(0f, 0f, 1f, 1f);
                    break;
                case ScreenSide.Custom:
                    break;
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (enableFreeLook)
            {
                HandleFreeLookOrbit();
            }
            else
            {
                HandleStaticFollow();
            }
        }

        /// <summary>
        /// 360-degree orbital camera rotation around the player based on Right Stick / Mouse Look input.
        /// </summary>
        private void HandleFreeLookOrbit()
        {
            // 1. Read Look Input (Right Stick / Mouse Delta)
            Vector2 lookInput = ReadLookInput();

            // 2. Update Yaw (Horizontal 360°) and Pitch (Vertical Clamp)
            currentYaw += lookInput.x * yawSpeed * Time.deltaTime;
            currentYaw = Mathf.Repeat(currentYaw, 360f); // Wraps around 360 degrees infinitely

            float pitchDelta = (invertY ? lookInput.y : -lookInput.y) * pitchSpeed * Time.deltaTime;
            currentPitch = Mathf.Clamp(currentPitch + pitchDelta, minPitch, maxPitch);

            Quaternion orbitRotation = Quaternion.Euler(currentPitch, currentYaw, 0f);

            // 3. Target Pivot Point (head/chest level)
            Vector3 pivotPos = target.position + (Vector3.up * lookAtHeightOffset);

            // 4. Obstacle Avoidance (SphereCast anti-clip)
            float targetDist = cameraDistance;
            if (enableObstacleAvoidance)
            {
                Vector3 rayDir = orbitRotation * -Vector3.forward;
                if (Physics.SphereCast(pivotPos, collisionRadius, rayDir, out RaycastHit hit, cameraDistance, obstacleLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform != target && !hit.transform.IsChildOf(target))
                    {
                        targetDist = Mathf.Clamp(hit.distance - 0.15f, minCameraDistance, cameraDistance);
                    }
                }
            }

            currentDistance = Mathf.Lerp(currentDistance, targetDist, Time.deltaTime * 10f);

            // 5. Calculate Desired Camera Position & Smoothly Follow
            Vector3 desiredPosition = pivotPos - (orbitRotation * Vector3.forward * currentDistance);

            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * smoothSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation, orbitRotation, Time.deltaTime * rotationSmoothSpeed);
        }

        /// <summary>
        /// Reads Look input with strict co-op isolation so inactive solo characters don't rotate their cameras.
        /// </summary>
        private Vector2 ReadLookInput()
        {
            if (target == null) return Vector2.zero;

            // Check if the target character has been deactivated (e.g., solo mode unselected character)
            BasePlayerController bpc = target.GetComponent<BasePlayerController>();
            if (bpc != null && !bpc.IsInputActive)
            {
                return Vector2.zero;
            }

            PlayerInput targetPlayerInput = target.GetComponent<PlayerInput>();
            if (targetPlayerInput != null && !targetPlayerInput.enabled)
            {
                return Vector2.zero;
            }

            // A. Check InputActionReference if explicitly assigned
            if (lookActionReference != null && lookActionReference.action != null && lookActionReference.action.enabled)
            {
                Vector2 val = lookActionReference.action.ReadValue<Vector2>();
                if (val.sqrMagnitude > 0.001f) return val;
            }

            // B. Query PlayerInput from Target character (Poly or Olly)
            if (targetPlayerInput != null && targetPlayerInput.enabled && targetPlayerInput.actions != null)
            {
                InputAction lookAction = targetPlayerInput.actions.FindAction("Look");
                if (lookAction != null && lookAction.enabled)
                {
                    Vector2 val = lookAction.ReadValue<Vector2>();
                    if (val.sqrMagnitude > 0.001f)
                    {
                        // Scale pixel delta if mouse input is active
                        if (targetPlayerInput.currentControlScheme == "Keyboard&Mouse" ||
                            (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.001f))
                        {
                            return val * mouseSensitivity;
                        }
                        return val;
                    }
                    // PlayerInput is managing this character, so return zero to prevent cross-talk with unassigned gamepads
                    return Vector2.zero;
                }
            }

            // C. Standalone Fallback: Raw Gamepad Right Stick (only if target has no PlayerInput component)
            if (targetPlayerInput == null)
            {
                Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
                if (pad != null)
                {
                    Vector2 stick = pad.rightStick.ReadValue();
                    if (stick.sqrMagnitude > 0.01f) return stick;
                }

                if (Mouse.current != null)
                {
                    Vector2 mouseDelta = Mouse.current.delta.ReadValue();
                    if (mouseDelta.sqrMagnitude > 0.01f)
                    {
                        return mouseDelta * mouseSensitivity;
                    }
                }
            }

            return Vector2.zero;
        }

        /// <summary>
        /// Smoothly aligns the camera yaw behind the target character's facing direction.
        /// </summary>
        public void RecenterBehindTarget()
        {
            if (target != null)
            {
                currentYaw = target.eulerAngles.y;
            }
        }

        private void HandleStaticFollow()
        {
            Vector3 desiredPosition;
            if (rotateWithTarget)
            {
                desiredPosition = target.position + (target.rotation * staticOffset);
            }
            else
            {
                desiredPosition = target.position + staticOffset;
            }

            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * smoothSpeed);

            Vector3 lookTarget = target.position + (Vector3.up * lookAtHeightOffset);
            Vector3 steadyDirection = (Vector3.up * lookAtHeightOffset) - staticOffset;
            Vector3 dynamicDirection = lookTarget - transform.position;
            Vector3 directionToTarget = rotateWithTarget ? dynamicDirection : steadyDirection;

            if (directionToTarget.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToTarget, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * smoothSpeed);
            }
        }

        /// <summary>
        /// Instantly snaps the camera to target without smoothing.
        /// </summary>
        public void SnapToTarget()
        {
            if (target == null) return;

            Vector3 pivotPos = target.position + Vector3.up * lookAtHeightOffset;
            Quaternion orbitRotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
            transform.position = pivotPos - (orbitRotation * Vector3.forward * cameraDistance);
            transform.rotation = orbitRotation;
        }

        private void OnDrawGizmosSelected()
        {
            if (target != null)
            {
                Gizmos.color = (screenSide == ScreenSide.LeftHalf) ? Color.cyan : Color.magenta;
                Gizmos.DrawLine(transform.position, target.position + Vector3.up * lookAtHeightOffset);
                Gizmos.DrawWireSphere(target.position + Vector3.up * lookAtHeightOffset, 0.25f);
            }
        }
    }
}
