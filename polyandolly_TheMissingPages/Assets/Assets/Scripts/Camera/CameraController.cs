using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Core;
using PolyAndOlly.Lobby;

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

        [Header("Vehicle Mounted Camera Zoom")]
        [Tooltip("Jarak kamera saat karakter mengendarai kendaraan (Catapult).")]
        [SerializeField] private float mountedCameraDistance = 12.0f;
        [Tooltip("Ketinggian pivot bidik saat mengendarai kendaraan.")]
        [SerializeField] private float mountedLookAtHeight = 2.5f;
        [Tooltip("Kecepatan transisi zoom in/out kamera saat naik/turun kendaraan.")]
        [SerializeField] private float vehicleZoomSpeed = 3.5f;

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

        // External cinematic / aiming camera override (Chapter 5 Vacuum Hose P2 aim & Ending Cutscene)
        private bool hasExternalOverride = false;
        private Transform overridePositionAnchor;
        private Transform overrideLookTarget;
        private Vector3 overrideWorldPosition;
        private Vector3 overrideWorldLookTarget;
        private float overrideBlendRate = 8.0f;

        // Additive trauma-based screen shake (per game-feel skill: squared trauma * smooth Perlin noise)
        private float shakeTrauma = 0f;
        private float shakeSeed = 13.7f;
        private Vector3 lastAppliedShakeOffset = Vector3.zero;
        private Quaternion lastAppliedShakeRot = Quaternion.identity;

        // Additive FOV punch (decays cleanly back to base FOV in unscaled time)
        private float _baseFov = 60f;
        private bool _baseFovCaptured = false;
        private float _fovPunchOffset = 0f;
        private float _fovPunchReturnSpeed = 9.0f;

        public float CurrentTrauma => shakeTrauma;

        public Camera CameraComponent => cam;
        public bool HasExternalOverride => hasExternalOverride;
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
            if (cam != null)
            {
                _baseFov = cam.fieldOfView;
                _baseFovCaptured = true;
            }
            if (mountedCameraDistance <= 0.1f) mountedCameraDistance = 12.0f;
            if (mountedLookAtHeight <= 0.1f) mountedLookAtHeight = 2.5f;
            if (vehicleZoomSpeed <= 0.1f) vehicleZoomSpeed = 3.5f;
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

        private void OnEnable()
        {
            // Sync current yaw and pitch to current camera orientation on activation (e.g. dynamic split transition)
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
            if (cam != null && !cam.enabled) return;

            // Remove previous frame's additive shake before updating base follow/override pose
            if (lastAppliedShakeOffset.sqrMagnitude > 0f || lastAppliedShakeRot != Quaternion.identity)
            {
                transform.position -= lastAppliedShakeOffset;
                transform.rotation = transform.rotation * Quaternion.Inverse(lastAppliedShakeRot);
                lastAppliedShakeOffset = Vector3.zero;
                lastAppliedShakeRot = Quaternion.identity;
            }

            if (hasExternalOverride)
            {
                HandleExternalCameraOverride();
                ApplyAdditiveTraumaShake();
                return;
            }

            if (target == null)
            {
                if (screenSide == ScreenSide.LeftHalf)
                {
                    var polyCtrl = PolyAndOlly.Core.RuntimeEntityRegistry.GetPoly();
                    if (polyCtrl != null) target = polyCtrl.transform;
                    else
                    {
                        var poly = GameObject.Find("Poly");
                        if (poly != null) target = poly.transform;
                    }
                }
                else if (screenSide == ScreenSide.RightHalf)
                {
                    var ollyCtrl = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
                    if (ollyCtrl != null) target = ollyCtrl.transform;
                    else
                    {
                        var olly = GameObject.Find("Olly");
                        if (olly != null) target = olly.transform;
                    }
                }
            }

            if (target == null) return;

            if (enableFreeLook)
            {
                HandleFreeLookOrbit();
            }
            else
            {
                HandleStaticFollow();
            }

            ApplyAdditiveTraumaShake();
        }

        /// <summary>
        /// Smoothly overrides this camera toward a dynamic world anchor & look target (e.g. Vacuum Hose aim or Ending Cutscene).
        /// Uses framerate-independent exponential damping: 1 - exp(-rate * dt).
        /// </summary>
        public void SetExternalCameraOverride(Transform positionAnchor, Transform lookTarget, float blendRate = 8.0f)
        {
            hasExternalOverride = true;
            overridePositionAnchor = positionAnchor;
            overrideLookTarget = lookTarget;
            overrideBlendRate = Mathf.Max(0.5f, blendRate);
        }

        /// <summary>
        /// Smoothly overrides this camera toward static/updated world coordinates.
        /// </summary>
        public void SetExternalCameraOverrideWorld(Vector3 worldPos, Vector3 worldLookAt, float blendRate = 8.0f)
        {
            hasExternalOverride = true;
            overridePositionAnchor = null;
            overrideLookTarget = null;
            overrideWorldPosition = worldPos;
            overrideWorldLookTarget = worldLookAt;
            overrideBlendRate = Mathf.Max(0.5f, blendRate);
        }

        /// <summary>
        /// Releases external override and syncs FreeLook yaw/pitch seamlessly to the current camera orientation.
        /// </summary>
        public void ClearExternalCameraOverride()
        {
            if (!hasExternalOverride) return;
            hasExternalOverride = false;
            overridePositionAnchor = null;
            overrideLookTarget = null;

            float pitch = transform.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            currentPitch = Mathf.Clamp(pitch, 12f, 36f);
            currentYaw = transform.eulerAngles.y;
        }

        /// <summary>
        /// Adds additive trauma-based camera shake [0..1] (squared falloff + Perlin noise).
        /// </summary>
        public void AddShakeTrauma(float amount)
        {
            shakeTrauma = Mathf.Clamp01(shakeTrauma + Mathf.Abs(amount));
        }

        /// <summary>
        /// Adds a temporary FOV punch (positive zooms out slightly for speed/impact feel) that smoothly returns to base FOV.
        /// </summary>
        public void AddFovPunch(float deltaFov, float returnSpeed = 9.0f)
        {
            if (cam != null && !_baseFovCaptured)
            {
                _baseFov = cam.fieldOfView;
                _baseFovCaptured = true;
            }
            float motionScale = PolyAndOlly.Core.SettingsService.ScreenShakeStrength;
            _fovPunchOffset = Mathf.Clamp(_fovPunchOffset + deltaFov * motionScale, -8f, 12f);
            _fovPunchReturnSpeed = Mathf.Max(1f, returnSpeed);
        }

        private void UpdateFovPunch()
        {
            if (cam == null) return;
            if (!_baseFovCaptured)
            {
                _baseFov = cam.fieldOfView;
                _baseFovCaptured = true;
            }

            if (Mathf.Abs(_fovPunchOffset) <= 0.01f)
            {
                if (_fovPunchOffset != 0f)
                {
                    _fovPunchOffset = 0f;
                    cam.fieldOfView = _baseFov;
                }
                return;
            }

            _fovPunchOffset = Mathf.Lerp(_fovPunchOffset, 0f, 1f - Mathf.Exp(-_fovPunchReturnSpeed * Time.unscaledDeltaTime));
            if (Mathf.Abs(_fovPunchOffset) <= 0.01f) _fovPunchOffset = 0f;
            cam.fieldOfView = _baseFov + _fovPunchOffset;
        }

        private void HandleExternalCameraOverride()
        {
            Vector3 desiredPos = overridePositionAnchor != null ? overridePositionAnchor.position : overrideWorldPosition;
            Vector3 lookPos = overrideLookTarget != null ? overrideLookTarget.position : overrideWorldLookTarget;

            float blend = 1f - Mathf.Exp(-overrideBlendRate * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPos, blend);

            Vector3 dir = lookPos - transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                Quaternion desiredRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, blend);
            }
        }

        private void ApplyAdditiveTraumaShake()
        {
            UpdateFovPunch();

            if (shakeTrauma <= 0.001f)
            {
                shakeTrauma = 0f;
                return;
            }

            float strengthSetting = PolyAndOlly.Core.SettingsService.ScreenShakeStrength;
            float shake = shakeTrauma * shakeTrauma * strengthSetting;
            float t = Time.unscaledTime * 22f;
            float nx = (Mathf.PerlinNoise(shakeSeed, t) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(shakeSeed + 31.4f, t) - 0.5f) * 2f;
            float nr = (Mathf.PerlinNoise(shakeSeed + 77.2f, t) - 0.5f) * 2f;

            Vector3 offset = (transform.right * nx + transform.up * ny) * (0.28f * shake);
            Quaternion rotOffset = Quaternion.Euler(ny * 1.4f * shake, nx * 1.4f * shake, nr * 2.2f * shake);

            transform.position += offset;
            transform.rotation = transform.rotation * rotOffset;
            lastAppliedShakeOffset = offset;
            lastAppliedShakeRot = rotOffset;

            // Unscaled decay ensures shake stays alive & returns to rest smoothly during Hit-Stop!
            shakeTrauma = Mathf.Max(0f, shakeTrauma - Time.unscaledDeltaTime * 1.65f);
        }

        /// <summary>
        /// 360-degree orbital camera rotation around the player based on Right Stick / Mouse Look input.
        /// </summary>
        private void HandleFreeLookOrbit()
        {
            // 1. Read Look Input (Right Stick / Mouse Delta)
            Vector2 lookInput = ReadLookInput();

            // 2. Update Yaw (Horizontal 360°) and Pitch (Vertical Clamp)
            float sens = PolyAndOlly.Core.SettingsService.CameraSensitivity;
            currentYaw += lookInput.x * yawSpeed * sens * Time.deltaTime;
            currentYaw = Mathf.Repeat(currentYaw, 360f); // Wraps around 360 degrees infinitely

            float pitchDelta = ((invertY ^ PolyAndOlly.Core.SettingsService.InvertY) ? lookInput.y : -lookInput.y) * pitchSpeed * sens * Time.deltaTime;
            currentPitch = Mathf.Clamp(currentPitch + pitchDelta, minPitch, maxPitch);

            Quaternion orbitRotation = Quaternion.Euler(currentPitch, currentYaw, 0f);

            // Deteksi apakah karakter yang diikuti sedang mengendarai kendaraan (Catapult / Pig)
            BasePlayerController bpc = target != null ? target.GetComponent<BasePlayerController>() : null;
            bool isMounted = bpc != null && bpc.IsMountedVehicle;

            float targetBaseDistance = isMounted ? mountedCameraDistance : cameraDistance;
            float targetLookHeight = isMounted ? mountedLookAtHeight : lookAtHeightOffset;

            // 3. Target Pivot Point (head/chest level or elevated vehicle pivot)
            Vector3 pivotPos = target.position + (Vector3.up * targetLookHeight);

            // 4. Obstacle Avoidance (SphereCastAll anti-clip + center raycast)
            float targetDist = targetBaseDistance;
            if (enableObstacleAvoidance)
            {
                Vector3 rayDir = orbitRotation * -Vector3.forward;
                targetDist = ResolveSafeCameraDistance(pivotPos, rayDir, targetBaseDistance, isMounted);
            }

            // Transisi jarak kamera mulus — pull in cepat saat terhalang dinding agar kamera tidak nembus objek
            float zoomLerpSpeed = targetDist < currentDistance
                ? 24.0f
                : (isMounted ? vehicleZoomSpeed : 8.0f);
            currentDistance = Mathf.Lerp(currentDistance, targetDist, Time.deltaTime * zoomLerpSpeed);

            // 5. Calculate Desired Camera Position & Smoothly Follow
            Vector3 desiredPosition = pivotPos - (orbitRotation * Vector3.forward * currentDistance);
            if (enableObstacleAvoidance && targetDist < targetBaseDistance)
            {
                float maxAllowedDist = targetDist + 0.05f;
                Vector3 offsetFromPivot = desiredPosition - pivotPos;
                if (offsetFromPivot.magnitude > maxAllowedDist)
                    desiredPosition = pivotPos + offsetFromPivot.normalized * maxAllowedDist;
            }

            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * (targetDist < currentDistance ? 24.0f : smoothSpeed));
            transform.rotation = Quaternion.Slerp(transform.rotation, orbitRotation, Time.deltaTime * rotationSmoothSpeed);
        }

        /// <summary>
        /// Reads Look input with strict co-op isolation so inactive solo characters don't rotate their cameras,
        /// and keyboard/mouse is routed exclusively to the designated player without gamepad crosstalk.
        /// </summary>
        private Vector2 ReadLookInput()
        {
            if (target == null) return Vector2.zero;

            // Freeze camera look/orbit if BatteryTerminalUI is open
            if (Chapter4.Floor2.BatteryTerminalUI.IsAnyTerminalOpen)
            {
                return Vector2.zero;
            }

            // 1. Check if the target character has been deactivated (e.g., solo mode unselected character).
            // If the player has their movement locked or is mounted on a vehicle (Pig / Catapult),
            // camera look input (Right Stick / Mouse) remains FULLY OPERATIONAL.
            BasePlayerController bpc = target.GetComponent<BasePlayerController>();
            if (bpc != null && !bpc.IsInputActive && !bpc.IsMovementLocked && !bpc.IsMountedVehicle)
            {
                return Vector2.zero;
            }

            // 2. Co-op Input Routing via PlayerActionMapping:
            // Right Stick is 100% dedicated to free 360 camera look/orbit (Telekinesis XY is mapped purely to D-Pad).
            if (bpc != null)
            {
                InputSourceType src = bpc.GetEffectiveInputSource();
                Gamepad pad = bpc.GetEffectiveGamepad();
                bool allowMouse = CameraInputRouting.CanUseMouseFor(bpc);

                // Note: mouseSensitivity is applied only to mouse delta inside ReadLookInput,
                // while Gamepad Right Stick is preserved at 1.0 analog scale.
                Vector2 lookVal = PlayerActionMapping.ReadLookInput(src, pad, allowMouse, mouseSensitivity * PolyAndOlly.Core.SettingsService.MouseSensitivity);
                if (lookVal.sqrMagnitude > 0.0001f)
                {
                    return lookVal;
                }

                // If this character has an assigned co-op profile (e.g. KeyboardProfile1/2 or GamepadDevice),
                // we strictly stop here so unassigned hardware devices cannot bleed into this camera.
                return Vector2.zero;
            }

            // 4. Legacy Fallback (Only reached if the target has no BasePlayerController component):
            // A. Check InputActionReference if explicitly assigned
            if (lookActionReference != null && lookActionReference.action != null && lookActionReference.action.enabled)
            {
                Vector2 val = lookActionReference.action.ReadValue<Vector2>();
                if (val.sqrMagnitude > 0.001f) return val;
            }

            // B. Query PlayerInput from Target character if present
            PlayerInput targetPlayerInput = target.GetComponent<PlayerInput>();
            if (targetPlayerInput != null && targetPlayerInput.enabled && targetPlayerInput.actions != null)
            {
                InputAction lookAction = targetPlayerInput.actions.FindAction("Look");
                if (lookAction != null && lookAction.enabled)
                {
                    Vector2 val = lookAction.ReadValue<Vector2>();
                    if (val.sqrMagnitude > 0.001f)
                    {
                        if (targetPlayerInput.currentControlScheme == "Keyboard&Mouse" ||
                            (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.001f))
                        {
                            return val * mouseSensitivity;
                        }
                        return val;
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

            if (enableObstacleAvoidance)
            {
                Vector3 pivotPos = target.position + (Vector3.up * lookAtHeightOffset);
                Vector3 toCam = desiredPosition - pivotPos;
                float fullDist = toCam.magnitude;
                if (fullDist > 0.1f)
                {
                    float safeDist = ResolveSafeCameraDistance(pivotPos, toCam / fullDist, fullDist, false);
                    desiredPosition = pivotPos + (toCam / fullDist) * safeDist;
                }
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

        private float ResolveSafeCameraDistance(Vector3 pivotPos, Vector3 rayDir, float maxDistance, bool isMounted)
        {
            float safeDist = maxDistance;
            float radius = Mathf.Max(0.28f, collisionRadius);
            int mask = obstacleLayers.value & ~(1 << 2);

            RaycastHit[] hits = Physics.SphereCastAll(pivotPos, radius, rayDir, maxDistance, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (IsIgnoredCameraCollider(hits[i].collider, isMounted)) continue;
                if (hits[i].distance < safeDist)
                    safeDist = hits[i].distance;
            }

            if (Physics.Raycast(pivotPos, rayDir, out RaycastHit centerHit, maxDistance, mask, QueryTriggerInteraction.Ignore)
                && !IsIgnoredCameraCollider(centerHit.collider, isMounted))
            {
                if (centerHit.distance < safeDist)
                    safeDist = Mathf.Min(safeDist, centerHit.distance);
            }

            if (safeDist < maxDistance)
            {
                return Mathf.Clamp(safeDist - 0.25f, Mathf.Min(minCameraDistance, safeDist * 0.85f), maxDistance);
            }
            return maxDistance;
        }

        private bool IsIgnoredCameraCollider(Collider col, bool isMounted)
        {
            if (col == null) return true;
            if (target != null && (col.transform == target || col.transform.IsChildOf(target))) return true;
            if (col.GetComponentInParent<BasePlayerController>() != null) return true;
            if (isMounted)
            {
                if (col.GetComponentInParent<Chapter2.Catapult.CatapultController>() != null) return true;
                if (col.GetComponentInParent<Chapter2.PigRide.PigMountController>() != null) return true;
                if (col.GetComponentInParent<Chapter4.Catapult.CatapultPhaseController>() != null) return true;
                if (target != null && target.parent != null && (col.transform == target.parent || col.transform.IsChildOf(target.root))) return true;
            }
            return false;
        }

        /// <summary>
        /// Instantly snaps the camera to target without smoothing.
        /// </summary>
        public void SnapToTarget()
        {
            if (target == null)
            {
                if (screenSide == ScreenSide.LeftHalf)
                {
                    var polyCtrl = PolyAndOlly.Core.RuntimeEntityRegistry.GetPoly();
                    if (polyCtrl != null) target = polyCtrl.transform;
                    else
                    {
                        var poly = GameObject.Find("Poly");
                        if (poly != null) target = poly.transform;
                    }
                }
                else if (screenSide == ScreenSide.RightHalf)
                {
                    var ollyCtrl = PolyAndOlly.Core.RuntimeEntityRegistry.GetOlly();
                    if (ollyCtrl != null) target = ollyCtrl.transform;
                    else
                    {
                        var olly = GameObject.Find("Olly");
                        if (olly != null) target = olly.transform;
                    }
                }
            }

            if (target == null) return;

            currentDistance = cameraDistance;
            currentYaw = target.eulerAngles.y;
            currentPitch = Mathf.Clamp(20f, minPitch, maxPitch);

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
