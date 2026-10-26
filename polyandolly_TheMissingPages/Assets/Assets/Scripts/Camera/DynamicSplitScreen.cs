using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;
using PolyAndOlly.Core;

namespace PolyAndOlly.Cameras
{
    public class DynamicSplitScreen : MonoBehaviour
    {
        public static DynamicSplitScreen Instance { get; private set; }
        public static void ResetInstance() => Instance = null;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        [Header("Cameras (3 Camera System)")]
        [Tooltip("Active when players are close. Frames both characters.")]
        [SerializeField] private Camera sharedCamera;
        [Tooltip("Active when split. Follows Poly.")]
        [SerializeField] private Camera polyCamera;
        [Tooltip("Active when split. Follows Olly.")]
        [SerializeField] private Camera ollyCamera;

        [Header("Target References")]
        [SerializeField] private Transform polyTarget;
        [SerializeField] private Transform ollyTarget;
        [SerializeField] private BasePlayerController polyPlayer;
        [SerializeField] private BasePlayerController ollyPlayer;

        [Header("Transition Settings (It Takes Two Style)")]
        [Tooltip("Duration in seconds for the viewport to smoothly split or merge.")]
        [SerializeField] private float transitionDuration = 0.55f;
        [Tooltip("Lerp and Slerp speed for cameras following player offsets after a transition.")]
        [SerializeField] private float cameraSmoothSpeed = 6.5f;

        [Header("Split / Merge Distance Thresholds")]
        [Tooltip("Distance between players at which the screen begins splitting.")]
        [SerializeField] private float splitDistance = 11.0f;
        [Tooltip("Distance between players at which the screen begins merging. Must be smaller than splitDistance to prevent jitter.")]
        [SerializeField] private float mergeDistance = 9.0f;

        [Header("Dynamic Viewport Positioning")]
        [Tooltip("Deadzone distance along camera X-axis before swapping left/right viewports to prevent jitter when players cross paths.")]
        [SerializeField] private float swapDeadzone = 0.6f;

        [Header("Shared Camera Framing Settings")]
        [SerializeField] private Vector3 sharedOffsetDirection = new Vector3(0f, 0.75f, -1.0f).normalized;
        [SerializeField] private float minSharedDistance = 8.0f;
        [SerializeField] private float maxSharedDistance = 22.0f;
        [SerializeField] private float distanceZoomMultiplier = 0.75f;
        [SerializeField] private float lookAtHeightOffset = 1.0f;

        [Header("Shared Camera Orbit Settings (Vehicle & Merged 360 Look)")]
        [Tooltip("Enables 360-degree orbital look around characters / vehicles when in Merged (Shared Camera) mode.")]
        [SerializeField] private bool enableSharedOrbit = true;
        [SerializeField] private float sharedYawSpeed = 160.0f;
        [SerializeField] private float sharedPitchSpeed = 100.0f;
        [SerializeField] private float sharedMouseSensitivity = 0.12f;
        [SerializeField] private float sharedMinPitch = -15.0f;
        [SerializeField] private float sharedMaxPitch = 60.0f;
        [SerializeField] private float sharedRecenterDelay = 2.0f;
        [SerializeField] private float sharedRecenterSpeed = 2.0f;

        private float _sharedYaw = 0f;
        private float _sharedPitch = 22f;
        private float _lastSharedLookTime = -100f;
        private bool _hasInitializedSharedAngles = false;

        [Header("Individual Camera Settings")]
        [SerializeField] private Vector3 individualOffset = new Vector3(0f, 5.0f, -7.0f);
        [SerializeField] private float individualLookAtHeight = 1.2f;

        [Header("Debug")]
        [SerializeField] private bool showDebugLogs = false;

        // Viewport Rects
        private readonly Rect fullRect = new Rect(0f, 0f, 1f, 1f);

        // Transition State
        // 0.0f = completely Merged, 1.0f = completely Split
        private float splitProgress = 0f;
        private float targetSplitProgress = 0f;
        private bool isCurrentlySplit = false;

        // AudioListeners
        private AudioListener sharedAudioListener;
        private AudioListener polyAudioListener;
        private AudioListener ollyAudioListener;

        // Cached CameraControllers for individual free-look support
        private CameraController polyCameraController;
        private CameraController ollyCameraController;

        // Public State Properties
        public bool IsMerged => splitProgress < 0.5f;
        public bool IsPolyOnLeft { get; private set; } = true;
        public float SplitProgress => splitProgress;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            AutoDiscoverReferences();
            CacheAudioListeners();
        }

        private void Start()
        {
            // Initial state: perfectly merged
            splitProgress = 0f;
            targetSplitProgress = 0f;
            isCurrentlySplit = false;

            if (sharedCamera != null)
            {
                sharedCamera.enabled = true;
                sharedCamera.rect = fullRect;
            }

            if (polyCamera != null) polyCamera.enabled = false;
            if (ollyCamera != null) ollyCamera.enabled = false;

            SetAudioListeners(true, false, false);
            SyncActiveCamerasToPlayers();
        }

        private void LateUpdate()
        {
            if (polyTarget == null || ollyTarget == null) return;

            float distance = Vector3.Distance(polyTarget.position, ollyTarget.position);

            // 1. Evaluate Merge / Split Thresholds (Hysteresis)
            if (!isCurrentlySplit && distance > splitDistance)
            {
                TriggerSplit();
            }
            else if (isCurrentlySplit && distance < mergeDistance)
            {
                TriggerMerge();
            }

            // 2. Animate Viewport Split Progress
            AnimateSplitProgress();

            // 3. Update Camera Movements (Lerp & Slerp)
            UpdateCameraTransforms(distance);

            // 4. Update Viewports (Dynamic Left/Right Positioning)
            UpdateViewports();

            // 5. Notify Player Controllers
            SyncActiveCamerasToPlayers();
        }

        #region Split & Merge Trigger Logic

        /// <summary>
        /// Triggered at the exact frame the split distance is exceeded.
        /// Matches individual camera transforms & FOV to sharedCamera to ensure zero popping.
        /// </summary>
        private void TriggerSplit()
        {
            isCurrentlySplit = true;
            targetSplitProgress = 1.0f;

            if (sharedCamera != null)
            {
                // CRITICAL REQUIREMENT: Match exact transform and FOV at split moment
                if (polyCamera != null)
                {
                    polyCamera.transform.position = sharedCamera.transform.position;
                    polyCamera.transform.rotation = sharedCamera.transform.rotation;
                    polyCamera.fieldOfView = sharedCamera.fieldOfView;
                    polyCamera.enabled = true;
                }

                if (ollyCamera != null)
                {
                    ollyCamera.transform.position = sharedCamera.transform.position;
                    ollyCamera.transform.rotation = sharedCamera.transform.rotation;
                    ollyCamera.fieldOfView = sharedCamera.fieldOfView;
                    ollyCamera.enabled = true;
                }

                // Shared camera hands over rendering seamlessly to the matched individual cameras
                sharedCamera.enabled = false;
            }

            // Determine initial visual side
            DetermineVisualSide();

            if (showDebugLogs)
            {
                Debug.Log("<color=cyan>[DynamicSplitScreen] Split Triggered! Matched transforms to Shared Camera.</color>");
            }
        }

        /// <summary>
        /// Triggered when players get close enough to merge back together.
        /// </summary>
        private void TriggerMerge()
        {
            isCurrentlySplit = false;
            targetSplitProgress = 0.0f;

            if (showDebugLogs)
            {
                Debug.Log("<color=green>[DynamicSplitScreen] Merge Triggered! Smoothly blending back to single screen.</color>");
            }
        }

        private void AnimateSplitProgress()
        {
            if (transitionDuration <= 0.001f)
            {
                splitProgress = targetSplitProgress;
            }
            else
            {
                splitProgress = Mathf.MoveTowards(splitProgress, targetSplitProgress, Time.deltaTime / transitionDuration);
            }

            // When fully merged (progress reached 0.0), hand back to Shared Camera
            if (!isCurrentlySplit && splitProgress <= 0.001f)
            {
                FinalizeMerge();
            }
        }

        private void FinalizeMerge()
        {
            if (sharedCamera != null && !sharedCamera.enabled)
            {
                Camera activeSourceCam = IsPolyOnLeft ? polyCamera : ollyCamera;
                if (activeSourceCam != null)
                {
                    sharedCamera.transform.position = activeSourceCam.transform.position;
                    sharedCamera.transform.rotation = activeSourceCam.transform.rotation;
                    sharedCamera.fieldOfView = activeSourceCam.fieldOfView;
                }

                float p = sharedCamera.transform.eulerAngles.x;
                if (p > 180f) p -= 360f;
                _sharedPitch = Mathf.Clamp(p, sharedMinPitch, sharedMaxPitch);
                _sharedYaw = sharedCamera.transform.eulerAngles.y;
                _hasInitializedSharedAngles = true;

                sharedCamera.enabled = true;
                sharedCamera.rect = fullRect;
            }

            if (polyCamera != null) polyCamera.enabled = false;
            if (ollyCamera != null) ollyCamera.enabled = false;

            SetAudioListeners(true, false, false);
        }

        /// <summary>
        /// Explicitly resets or aligns the shared camera's orbit yaw and pitch (e.g. when mounting a vehicle).
        /// </summary>
        public void ResetSharedOrbit(float targetYaw, float targetPitch = 22f)
        {
            _sharedYaw = targetYaw;
            _sharedPitch = Mathf.Clamp(targetPitch, sharedMinPitch, sharedMaxPitch);
            _lastSharedLookTime = -100f;
            _hasInitializedSharedAngles = true;
        }

        private Vector2 ReadSharedLookInput()
        {
            Vector2 combined = Vector2.zero;

            if (polyTarget != null)
            {
                var bpc = polyTarget.GetComponent<BasePlayerController>();
                if (bpc != null)
                {
                    var src = bpc.GetEffectiveInputSource();
                    var pad = bpc.GetEffectiveGamepad();
                    bool allowMouse = CameraInputRouting.CanUseMouseFor(bpc);
                    Vector2 v = PlayerActionMapping.ReadLookInput(src, pad, allowMouse, sharedMouseSensitivity);
                    if (v.sqrMagnitude > combined.sqrMagnitude) combined = v;
                }
            }

            if (ollyTarget != null)
            {
                var bpc = ollyTarget.GetComponent<BasePlayerController>();
                if (bpc != null)
                {
                    var src = bpc.GetEffectiveInputSource();
                    var pad = bpc.GetEffectiveGamepad();
                    bool allowMouse = CameraInputRouting.CanUseMouseFor(bpc);
                    Vector2 v = PlayerActionMapping.ReadLookInput(src, pad, allowMouse, sharedMouseSensitivity);
                    if (v.sqrMagnitude > combined.sqrMagnitude) combined = v;
                }
            }

            // Fallback for direct standalone testing
            if (combined.sqrMagnitude < 0.0001f)
            {
                if (Gamepad.current != null)
                {
                    Vector2 stick = Gamepad.current.rightStick.ReadValue();
                    if (stick.magnitude >= 0.15f) combined = stick;
                }
                if (combined.sqrMagnitude < 0.0001f && Mouse.current != null)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue();
                    if (delta.sqrMagnitude > 0.0001f) combined = delta * sharedMouseSensitivity;
                }
            }

            return combined;
        }

        #endregion

        #region Camera Positioning (Lerp & Slerp)

        private void UpdateCameraTransforms(float distance)
        {
            Vector3 midpoint = (polyTarget.position + ollyTarget.position) * 0.5f;
            float targetSharedDist = Mathf.Clamp(minSharedDistance + (distance * distanceZoomMultiplier), minSharedDistance, maxSharedDistance);

            if (!_hasInitializedSharedAngles)
            {
                if (sharedCamera != null)
                {
                    float initP = sharedCamera.transform.eulerAngles.x;
                    if (initP > 180f) initP -= 360f;
                    _sharedPitch = Mathf.Clamp(initP, sharedMinPitch, sharedMaxPitch);
                    _sharedYaw = sharedCamera.transform.eulerAngles.y;
                }
                else
                {
                    _sharedPitch = 22f;
                    _sharedYaw = 0f;
                }
                _hasInitializedSharedAngles = true;
            }

            // Detect if players are mounted on a vehicle (Pig or Catapult)
            Transform vehicleTransform = null;
            if (polyTarget != null && polyTarget.parent != null && polyTarget.parent != transform)
            {
                vehicleTransform = polyTarget.parent;
            }
            else if (ollyTarget != null && ollyTarget.parent != null && ollyTarget.parent != transform)
            {
                vehicleTransform = ollyTarget.parent;
            }

            if (enableSharedOrbit)
            {
                Vector2 lookInput = ReadSharedLookInput();
                if (lookInput.sqrMagnitude > 0.0001f)
                {
                    _sharedYaw += lookInput.x * sharedYawSpeed * Time.deltaTime;
                    _sharedYaw = Mathf.Repeat(_sharedYaw, 360f);

                    _sharedPitch -= lookInput.y * sharedPitchSpeed * Time.deltaTime;
                    _sharedPitch = Mathf.Clamp(_sharedPitch, sharedMinPitch, sharedMaxPitch);

                    _lastSharedLookTime = Time.time;
                }
                else if (Time.time - _lastSharedLookTime >= sharedRecenterDelay)
                {
                    // Auto-recenter smoothly towards vehicle forward heading
                    if (vehicleTransform != null)
                    {
                        float targetYaw = vehicleTransform.eulerAngles.y;
                        _sharedYaw = Mathf.LerpAngle(_sharedYaw, targetYaw, Time.deltaTime * sharedRecenterSpeed);
                        _sharedPitch = Mathf.Lerp(_sharedPitch, 22f, Time.deltaTime * sharedRecenterSpeed);
                    }
                }
            }

            Quaternion orbitRot = Quaternion.Euler(_sharedPitch, _sharedYaw, 0f);
            Vector3 offsetDir = orbitRot * -Vector3.forward;
            Vector3 focusPoint = midpoint + Vector3.up * lookAtHeightOffset;
            Vector3 idealSharedPos = focusPoint + (offsetDir * targetSharedDist);

            // Obstacle anti-clipping for shared camera
            if (Physics.SphereCast(focusPoint, 0.3f, offsetDir, out RaycastHit hit, targetSharedDist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform != polyTarget && hit.transform != ollyTarget &&
                    (vehicleTransform == null || (hit.transform != vehicleTransform && !hit.transform.IsChildOf(vehicleTransform))))
                {
                    float safeDist = Mathf.Clamp(hit.distance - 0.2f, minSharedDistance * 0.4f, targetSharedDist);
                    idealSharedPos = focusPoint + (offsetDir * safeDist);
                }
            }

            Quaternion idealSharedRot = Quaternion.LookRotation(focusPoint - idealSharedPos, Vector3.up);

            // 1. Shared Camera update (when fully merged)
            if (sharedCamera != null && sharedCamera.enabled)
            {
                sharedCamera.transform.position = Vector3.Lerp(sharedCamera.transform.position, idealSharedPos, Time.deltaTime * cameraSmoothSpeed);
                sharedCamera.transform.rotation = Quaternion.Slerp(sharedCamera.transform.rotation, idealSharedRot, Time.deltaTime * cameraSmoothSpeed);
            }

            // 2. Individual Cameras follow logic
            if (polyCamera != null && polyCamera.enabled)
            {
                if (polyCameraController == null) polyCameraController = polyCamera.GetComponent<CameraController>();
                bool polyUsesFreeLook = (polyCameraController != null && polyCameraController.EnableFreeLook && isCurrentlySplit);

                if (!polyUsesFreeLook)
                {
                    Vector3 targetPolyPos = polyTarget.position + individualOffset;
                    Quaternion targetPolyRot = Quaternion.LookRotation((polyTarget.position + Vector3.up * individualLookAtHeight) - targetPolyPos);

                    // If merging back (targetSplitProgress == 0), the primary camera smoothly blends towards the shared framing position
                    if (!isCurrentlySplit && IsPolyOnLeft)
                    {
                        targetPolyPos = idealSharedPos;
                        targetPolyRot = idealSharedRot;
                    }

                    polyCamera.transform.position = Vector3.Lerp(polyCamera.transform.position, targetPolyPos, Time.deltaTime * cameraSmoothSpeed);
                    polyCamera.transform.rotation = Quaternion.Slerp(polyCamera.transform.rotation, targetPolyRot, Time.deltaTime * cameraSmoothSpeed);
                }
            }

            if (ollyCamera != null && ollyCamera.enabled)
            {
                if (ollyCameraController == null) ollyCameraController = ollyCamera.GetComponent<CameraController>();
                bool ollyUsesFreeLook = (ollyCameraController != null && ollyCameraController.EnableFreeLook && isCurrentlySplit);

                if (!ollyUsesFreeLook)
                {
                    Vector3 targetOllyPos = ollyTarget.position + individualOffset;
                    Quaternion targetOllyRot = Quaternion.LookRotation((ollyTarget.position + Vector3.up * individualLookAtHeight) - targetOllyPos);

                    // If merging back (targetSplitProgress == 0), the primary camera smoothly blends towards the shared framing position
                    if (!isCurrentlySplit && !IsPolyOnLeft)
                    {
                        targetOllyPos = idealSharedPos;
                        targetOllyRot = idealSharedRot;
                    }

                    ollyCamera.transform.position = Vector3.Lerp(ollyCamera.transform.position, targetOllyPos, Time.deltaTime * cameraSmoothSpeed);
                    ollyCamera.transform.rotation = Quaternion.Slerp(ollyCamera.transform.rotation, targetOllyRot, Time.deltaTime * cameraSmoothSpeed);
                }
            }
        }

        #endregion

        #region Dynamic Viewport Assignment (Animated Rects)

        private void UpdateViewports()
        {
            if (polyCamera == null || ollyCamera == null) return;
            if (!polyCamera.enabled && !ollyCamera.enabled) return;

            // Only update side orientation when past threshold
            DetermineVisualSide();

            // SmoothStep curve for premium cinematic feel
            float t = Mathf.SmoothStep(0f, 1f, splitProgress);

            // Left viewport animates width from 1.0 down to 0.5
            float leftWidth = Mathf.Lerp(1.0f, 0.5f, t);
            // Right viewport animates X from 1.0 down to 0.5, and width from 0.0 up to 0.5
            float rightX = Mathf.Lerp(1.0f, 0.5f, t);
            float rightWidth = Mathf.Lerp(0.0f, 0.5f, t);

            Rect dynamicLeftRect = new Rect(0f, 0f, leftWidth, 1f);
            Rect dynamicRightRect = new Rect(rightX, 0f, rightWidth, 1f);

            if (IsPolyOnLeft)
            {
                polyCamera.rect = dynamicLeftRect;
                ollyCamera.rect = dynamicRightRect;
            }
            else
            {
                ollyCamera.rect = dynamicLeftRect;
                polyCamera.rect = dynamicRightRect;
            }

            // AudioListener management during split
            if (splitProgress >= 0.5f)
            {
                SetAudioListeners(false, true, false);
            }
            else
            {
                SetAudioListeners(false, IsPolyOnLeft, !IsPolyOnLeft);
            }
        }

        /// <summary>
        /// Calculates who is visually on the left using InverseTransformPoint,
        /// using swapDeadzone to prevent rapid flickering when crossing.
        /// </summary>
        private void DetermineVisualSide()
        {
            Transform refTransform = (sharedCamera != null && sharedCamera.enabled) ? sharedCamera.transform :
                                     (polyCamera != null && polyCamera.enabled) ? polyCamera.transform : transform;

            float polyLocalX = refTransform.InverseTransformPoint(polyTarget.position).x;
            float ollyLocalX = refTransform.InverseTransformPoint(ollyTarget.position).x;
            float diffX = polyLocalX - ollyLocalX;

            if (diffX < -swapDeadzone)
            {
                IsPolyOnLeft = true;
            }
            else if (diffX > swapDeadzone)
            {
                IsPolyOnLeft = false;
            }
        }

        #endregion

        #region Helpers & Public API

        private void SyncActiveCamerasToPlayers()
        {
            Camera activeForPoly = (splitProgress >= 0.5f) ? polyCamera : (sharedCamera != null && sharedCamera.enabled ? sharedCamera : polyCamera);
            Camera activeForOlly = (splitProgress >= 0.5f) ? ollyCamera : (sharedCamera != null && sharedCamera.enabled ? sharedCamera : ollyCamera);

            if (polyPlayer != null) polyPlayer.CurrentActiveCamera = activeForPoly;
            if (ollyPlayer != null) ollyPlayer.CurrentActiveCamera = activeForOlly;
        }

        private void CacheAudioListeners()
        {
            if (sharedCamera != null) sharedAudioListener = sharedCamera.GetComponent<AudioListener>();
            if (polyCamera != null) polyAudioListener = polyCamera.GetComponent<AudioListener>();
            if (ollyCamera != null) ollyAudioListener = ollyCamera.GetComponent<AudioListener>();
        }

        private void SetAudioListeners(bool shared, bool poly, bool olly)
        {
            if (sharedAudioListener != null) sharedAudioListener.enabled = shared;
            if (polyAudioListener != null) polyAudioListener.enabled = poly;
            if (ollyAudioListener != null) ollyAudioListener.enabled = olly;
        }

        private void AutoDiscoverReferences()
        {
            if (polyTarget == null)
            {
                var pCtrl = Object.FindAnyObjectByType<PolyController>();
                if (pCtrl != null) polyTarget = pCtrl.transform;
                else
                {
                    GameObject p = GameObject.Find("Poly");
                    if (p != null) polyTarget = p.transform;
                }
            }

            if (ollyTarget == null)
            {
                var oCtrl = Object.FindAnyObjectByType<OllyController>();
                if (oCtrl != null) ollyTarget = oCtrl.transform;
                else
                {
                    GameObject o = GameObject.Find("Olly");
                    if (o != null) ollyTarget = o.transform;
                }
            }

            if (sharedCamera == null)
            {
                sharedCamera = Camera.main;
            }

            if (polyCamera == null)
            {
                GameObject pc = GameObject.Find("Poly Camera");
                if (pc != null) polyCamera = pc.GetComponent<Camera>();
            }

            if (ollyCamera == null)
            {
                GameObject oc = GameObject.Find("Olly Camera");
                if (oc != null) ollyCamera = oc.GetComponent<Camera>();
            }

            if (polyPlayer == null && polyTarget != null)
            {
                polyPlayer = polyTarget.GetComponent<BasePlayerController>();
            }

            if (ollyPlayer == null && ollyTarget != null)
            {
                ollyPlayer = ollyTarget.GetComponent<BasePlayerController>();
            }
        }

        public Camera GetActiveCameraForPlayer(BasePlayerController player)
        {
            if (splitProgress < 0.5f && sharedCamera != null && sharedCamera.enabled)
            {
                return sharedCamera;
            }

            if (player == polyPlayer) return polyCamera;
            if (player == ollyPlayer) return ollyCamera;

            return (sharedCamera != null) ? sharedCamera : Camera.main;
        }

        public Camera GetActiveCameraForType(PlayerType type)
        {
            if (splitProgress < 0.5f && sharedCamera != null && sharedCamera.enabled)
            {
                return sharedCamera;
            }

            return (type == PlayerType.Poly) ? polyCamera : ollyCamera;
        }

        #endregion

        private void OnDrawGizmosSelected()
        {
            if (polyTarget != null && ollyTarget != null)
            {
                Gizmos.color = IsMerged ? Color.green : Color.yellow;
                Gizmos.DrawLine(polyTarget.position, ollyTarget.position);

                Vector3 mid = (polyTarget.position + ollyTarget.position) * 0.5f;
                Gizmos.color = Color.white;
                Gizmos.DrawWireSphere(mid, 0.5f);
            }
        }
    }
}
