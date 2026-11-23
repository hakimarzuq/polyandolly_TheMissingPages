using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace PolyAndOlly.Player
{
    /// <summary>
    /// Olly's Special Ability: Telekinesis with Camera Space Movement and Box Clamping.
    /// 1. Movement is 100% independent of Olly's character rotation (uses Camera Space).
    /// 2. Bounded by a 3D Box (maxTelekinesisExtents) using individual Mathf.Clamp on X, Y, and Z.
    /// 3. D-Pad X moves along Camera Right, D-Pad Y moves along World Up, and Triggers Z move along Camera Forward (flattened).
    /// </summary>
    public class OllyTelekinesis : MonoBehaviour
    {
        [Header("Detection Settings")]
        [Tooltip("Radius around Olly to search for telekinetic objects.")]
        [SerializeField] private float detectionRadius = 8.0f;
        [Tooltip("Tag required for objects to be manipulated with telekinesis.")]
        [SerializeField] private string targetTag = "Telekinesable";
        [Tooltip("Layers checked during overlap detection (leave as Everything or interactive layers).")]
        [SerializeField] private LayerMask detectionLayer = ~0;

        [Header("Camera Reference")]
        [Tooltip("Camera used for Camera Space movement. If unassigned, automatically queries 'Olly Camera' or Camera.main.")]
        [SerializeField] private Camera targetCamera;

        [Header("Base Hold Position (Center Anchor)")]
        [Tooltip("Vertical height offset above Olly's pivot for the base center point.")]
        [SerializeField] private float baseVerticalOffset = 1.8f;
        [Tooltip("Base forward distance in front of Olly along the camera view direction.")]
        [SerializeField] private float baseForwardDistance = 3.5f;
        [Tooltip("Optional transform anchor for the center hold point.")]
        [SerializeField] private Transform holdPoint;

        [Header("Box Clamping Limits (Camera Space)")]
        [Tooltip("Half-extents of the box boundary (X = Left/Right, Y = Up/Down, Z = Forward/Back).")]
        [SerializeField] private Vector3 maxTelekinesisExtents = new Vector3(3.0f, 2.0f, 4.0f);

        [Tooltip("Speed at which player input shifts the object within the box.")]
        [SerializeField] private float moveOffsetSpeed = 4.0f;

        [Tooltip("Smoothing speed for the object to interpolate towards target position.")]
        [SerializeField] private float followSmoothSpeed = 12.0f;

        [Header("Visual & Feedback")]
        [Tooltip("Animator to set IsTelekinesisActive boolean parameter.")]
        [SerializeField] private Animator animator;
        [Tooltip("Optional line renderer to draw an energy tether to the held object.")]
        [SerializeField] private LineRenderer beamLineRenderer;
        [Tooltip("Audio source for sound effects.")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip grabSound;
        [SerializeField] private AudioClip releaseSound;

        [Header("Standalone Input Fallback")]
        [Tooltip("Enables direct Gamepad D-Pad/Triggers and Keyboard polling if PlayerInput events are inactive.")]
        [SerializeField] private bool enableStandaloneFallback = true;
        [SerializeField] private bool showDebugLogs = true;

        [Header("Player Controller Reference")]
        [Tooltip("Optional BasePlayerController reference. If unassigned, automatically queries from this GameObject.")]
        [SerializeField] private BasePlayerController playerController;

        [Header("PlayerInput Component Reference")]
        [Tooltip("Optional PlayerInput reference. If unassigned, automatically queries from this GameObject or parent.")]
        [SerializeField] private PlayerInput playerInput;

        // Runtime State
        private Rigidbody targetedRb;
        private bool isHolding = false;
        private Vector3 currentLocalOffset = Vector3.zero; // X: CamRight, Y: WorldUp, Z: CamForward
        private Vector2 currentInputXY = Vector2.zero;
        private float currentInputZ = 0f;

        // Cached InputActions from PlayerInput
        private InputAction moveTelekinesisXYAction;
        private InputAction moveTelekinesisZAction;
        private InputAction telekinesisToggleAction;
        private bool hasTelekinesisParam = false;
        private bool hasTelekinesisTriggerParam = false;

        public bool IsHoldingObject => isHolding && targetedRb != null;
        public Rigidbody HeldRigidbody => targetedRb;
        public Rigidbody TargetedRigidbody => targetedRb;
        public Vector3 CurrentLocalOffset => currentLocalOffset;
        public Vector3 MaxTelekinesisExtents
        {
            get => maxTelekinesisExtents;
            set => maxTelekinesisExtents = value;
        }
        public float MoveOffsetSpeed
        {
            get => moveOffsetSpeed;
            set => moveOffsetSpeed = value;
        }

        public static OllyTelekinesis Instance { get; private set; }
        public static void ResetInstance() => Instance = null;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Awake()
        {
            Instance = this;

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (animator != null)
            {
                foreach (var p in animator.parameters)
                {
                    if (p.name == "IsTelekinesisActive")
                    {
                        hasTelekinesisParam = true;
                    }
                    else if (p.name == "Telekinesis" && p.type == AnimatorControllerParameterType.Trigger)
                    {
                        hasTelekinesisTriggerParam = true;
                    }
                }
            }

            if (playerController == null)
            {
                playerController = GetComponent<BasePlayerController>() ?? GetComponentInParent<BasePlayerController>();
            }

            if (playerInput == null)
            {
                playerInput = GetComponent<PlayerInput>() ?? GetComponentInParent<PlayerInput>();
            }

            BindInputActions();
            EnsureHoldPointExists();
            ResolveCameraReference();
        }

        private void BindInputActions()
        {
            if (playerInput != null && playerInput.actions != null)
            {
                if (moveTelekinesisXYAction == null) moveTelekinesisXYAction = playerInput.actions.FindAction("MoveTelekinesisXY");
                if (moveTelekinesisZAction == null) moveTelekinesisZAction = playerInput.actions.FindAction("MoveTelekinesisZ");
                if (telekinesisToggleAction == null) telekinesisToggleAction = playerInput.actions.FindAction("Telekinesis");
            }
        }

        private void Start()
        {
            ResolveCameraReference();
            AutoBootstrapTelekinesablePrompts();
        }

        /// <summary>
        /// Automatically attaches dynamic InteractableUI prompts to all scene objects tagged Telekinesable.
        /// Ensures consistent UX across Chapter 1 to 5 without requiring manual scene modifications.
        /// </summary>
        private void AutoBootstrapTelekinesablePrompts()
        {
            try
            {
                // 1. Tag-based discovery
                GameObject[] targets = GameObject.FindGameObjectsWithTag(targetTag);
                for (int i = 0; i < targets.Length; i++)
                {
                    GameObject obj = targets[i];
                    if (obj == null) continue;
                    InteractableUI.EnsureAttached(obj, ActionPromptType.TelekinesisGrab, "", detectionRadius);
                }

                // 2. Component-based discovery across puzzle elements
                var stones = FindObjectsByType<Chapter1.BridgePatching.GeometricStone>(FindObjectsSortMode.None);
                foreach (var s in stones) if (s != null) InteractableUI.EnsureAttached(s.gameObject, ActionPromptType.TelekinesisGrab, "", detectionRadius);

                var blocks = FindObjectsByType<Chapter1.CliffClimbing.BuildableBlock>(FindObjectsSortMode.None);
                foreach (var b in blocks) if (b != null) InteractableUI.EnsureAttached(b.gameObject, ActionPromptType.TelekinesisGrab, "", detectionRadius);

                var boulders = FindObjectsByType<Chapter2.Catapult.CatapultBoulder>(FindObjectsSortMode.None);
                foreach (var b in boulders) if (b != null) InteractableUI.EnsureAttached(b.gameObject, ActionPromptType.TelekinesisGrab, "", detectionRadius);

                var houseParts = FindObjectsByType<Chapter3.HouseAssembly.HousePart>(FindObjectsSortMode.None);
                foreach (var hp in houseParts) if (hp != null) InteractableUI.EnsureAttached(hp.gameObject, ActionPromptType.TelekinesisGrab, "", detectionRadius);

                // Catatan: UfoFloorTile Chapter 4 tidak menggunakan InteractableUI agar layar bebas dari tulisan melayang.

                var rocketParts = FindObjectsByType<Chapter5.Rocket.RocketComponentPart>(FindObjectsSortMode.None);
                foreach (var rp in rocketParts) if (rp != null) InteractableUI.EnsureAttached(rp.gameObject, ActionPromptType.TelekinesisGrab, "", detectionRadius);
            }
            catch (System.Exception ex)
            {
                if (showDebugLogs)
                {
                    Debug.LogWarning($"[OllyTelekinesis] AutoBootstrapTelekinesablePrompts note: {ex.Message}");
                }
            }
        }

        private void Update()
        {
            if (targetCamera == null || !targetCamera.isActiveAndEnabled)
            {
                ResolveCameraReference();
            }
            if (playerInput == null)
            {
                playerInput = GetComponent<PlayerInput>() ?? GetComponentInParent<PlayerInput>();
                BindInputActions();
            }

            PollInput();

            if (isHolding && targetedRb != null)
            {
                UpdateHoldPointAnchor();
                UpdateAccumulatedOffset();
                SmoothMoveObject();
                UpdateVisualBeam();
            }
        }

        /// <summary>
        /// Locates Olly's camera in split-screen or falls back to Camera.main.
        /// </summary>
        private Camera ResolveCameraReference()
        {
            if (targetCamera != null && targetCamera.isActiveAndEnabled)
            {
                return targetCamera;
            }

            GameObject ollyCamObj = GameObject.Find("Olly Camera");
            if (ollyCamObj != null)
            {
                targetCamera = ollyCamObj.GetComponent<Camera>();
                if (targetCamera != null && targetCamera.isActiveAndEnabled)
                {
                    return targetCamera;
                }
            }

            targetCamera = Camera.main;
            return targetCamera;
        }

        /// <summary>
        /// Creates an empty child GameObject named 'TelekinesisHoldPoint' if holdPoint is not assigned.
        /// </summary>
        private void EnsureHoldPointExists()
        {
            if (holdPoint == null)
            {
                Transform found = transform.Find("TelekinesisHoldPoint");
                if (found != null)
                {
                    holdPoint = found;
                }
                else
                {
                    GameObject hpObj = new GameObject("TelekinesisHoldPoint");
                    hpObj.transform.SetParent(transform, false);
                    holdPoint = hpObj.transform;
                }
            }
        }

        /// <summary>
        /// Calculates the camera forward (flattened on ground plane) and camera right vectors.
        /// </summary>
        private void GetCameraSpaceVectors(out Vector3 camForward, out Vector3 camRight)
        {
            Camera cam = ResolveCameraReference();
            if (cam != null)
            {
                camForward = cam.transform.forward;
                camRight = cam.transform.right;
            }
            else
            {
                camForward = transform.forward;
                camRight = transform.right;
            }

            // Flatten forward and right on the horizontal ground plane (Y = 0)
            camForward.y = 0f;
            if (camForward.sqrMagnitude < 0.001f) camForward = Vector3.forward;
            camForward.Normalize();

            camRight.y = 0f;
            if (camRight.sqrMagnitude < 0.001f) camRight = Vector3.right;
            camRight.Normalize();
        }

        /// <summary>
        /// Calculates the base center position in front of Olly aligned with the camera view direction.
        /// </summary>
        private Vector3 CalculateBaseCenterPosition(Vector3 camForward)
        {
            return transform.position + (Vector3.up * baseVerticalOffset) + (camForward * baseForwardDistance);
        }

        /// <summary>
        /// Synchronizes the hold point transform for debug and visual tracking.
        /// </summary>
        private void UpdateHoldPointAnchor()
        {
            if (holdPoint != null)
            {
                GetCameraSpaceVectors(out Vector3 camForward, out _);
                holdPoint.position = CalculateBaseCenterPosition(camForward);
                holdPoint.rotation = Quaternion.LookRotation(camForward, Vector3.up);
            }
        }

        /// <summary>
        /// Accumulates input into currentLocalOffset and clamps individually using Mathf.Clamp
        /// on X, Y, and Z to constrain movement within the 3D Box.
        /// </summary>
        private void UpdateAccumulatedOffset()
        {
            // Accumulate input values:
            // currentInputXY.x = D-Pad Left/Right (Camera Right)
            // currentInputXY.y = D-Pad Up/Down (World Up)
            // currentInputZ = Triggers RT/LT (Camera Forward)
            currentLocalOffset.x += currentInputXY.x * moveOffsetSpeed * Time.deltaTime;
            currentLocalOffset.y += currentInputXY.y * moveOffsetSpeed * Time.deltaTime;
            currentLocalOffset.z += currentInputZ * moveOffsetSpeed * Time.deltaTime;

            // Box Clamping: clamp each axis individually using Mathf.Clamp
            currentLocalOffset.x = Mathf.Clamp(currentLocalOffset.x, -maxTelekinesisExtents.x, maxTelekinesisExtents.x);
            currentLocalOffset.y = Mathf.Clamp(currentLocalOffset.y, -maxTelekinesisExtents.y, maxTelekinesisExtents.y);
            currentLocalOffset.z = Mathf.Clamp(currentLocalOffset.z, -maxTelekinesisExtents.z, maxTelekinesisExtents.z);
        }

        /// <summary>
        /// Checks whether a collider or GameObject belongs to a Player character (Poly or Olly).
        /// </summary>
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

        /// <summary>
        /// Ignores or restores physics collision between all colliders on the held telekinetic object
        /// and all player colliders (Poly and Olly). This strictly prevents the telekinesis object
        /// from pushing, shoving, or crushing players downward through the floor.
        /// </summary>
        private void SetIgnorePlayerCollisions(Rigidbody heldRb, bool ignore)
        {
            if (heldRb == null) return;
            Collider[] heldColliders = heldRb.GetComponentsInChildren<Collider>();
            if (heldColliders == null || heldColliders.Length == 0) return;

#if UNITY_6000_0_OR_NEWER
            BasePlayerController[] players = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Include);
#else
            BasePlayerController[] players = Object.FindObjectsOfType<BasePlayerController>(true);
#endif
            foreach (var player in players)
            {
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

        /// <summary>
        /// Calculates target position purely from Olly's world position + Camera vectors,
        /// completely ignoring Olly's character rotation.
        /// Uses SweepTestAll and ComputePenetration to ensure the telekinesis object
        /// solidly collides with walls, floors, and obstacles (NEVER penetrates them),
        /// while passing freely through Poly and Olly.
        /// </summary>
        private void SmoothMoveObject()
        {
            if (targetedRb == null)
            {
                ReleaseObject();
                return;
            }

            // Strictly prevent manipulating transform of player characters
            if (IsPlayerTarget(targetedRb))
            {
                ReleaseObject();
                return;
            }

            // Check if object became snapped to a socket or kinematic container
            var hp = targetedRb.GetComponent<Chapter3.HouseAssembly.HousePart>() ?? targetedRb.GetComponentInParent<Chapter3.HouseAssembly.HousePart>();
            if (hp != null && hp.IsSnapped)
            {
                NotifyObjectSnapped(targetedRb);
                return;
            }

            var ufoTile = targetedRb.GetComponent<Chapter4.Tiles.UfoFloorTile>() ?? targetedRb.GetComponentInParent<Chapter4.Tiles.UfoFloorTile>();
            if (ufoTile != null && ufoTile.IsSnapped)
            {
                NotifyObjectSnapped(targetedRb);
                return;
            }

            if (targetedRb.isKinematic && targetedRb.transform.parent != null)
            {
                NotifyObjectSnapped(targetedRb);
                return;
            }

            GetCameraSpaceVectors(out Vector3 camForward, out Vector3 camRight);

            // Base position: Olly.position + vertical offset + base forward distance
            Vector3 baseCenter = CalculateBaseCenterPosition(camForward);

            // Target Position formula:
            // baseCenter + (currentLocalOffset.x * Camera Right) + (currentLocalOffset.y * Vector3 Up) + (currentLocalOffset.z * Camera Forward)
            Vector3 desiredTargetPosition = baseCenter
                + (camRight * currentLocalOffset.x)
                + (Vector3.up * currentLocalOffset.y)
                + (camForward * currentLocalOffset.z);

            // Floor height clamp: prevent the telekinesis object from sinking into or below the floor
            float halfExtentsY = 0.5f;
            Collider heldCol = targetedRb.GetComponentInChildren<Collider>();
            if (heldCol != null)
            {
                halfExtentsY = heldCol.bounds.extents.y;
            }

            Vector3 rayStart = new Vector3(desiredTargetPosition.x, desiredTargetPosition.y + 4.0f, desiredTargetPosition.z);
            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit groundHit, 12.0f, detectionLayer, QueryTriggerInteraction.Ignore))
            {
                if (groundHit.rigidbody != targetedRb && !IsPlayerTarget(groundHit.collider))
                {
                    float minAllowedY = groundHit.point.y + halfExtentsY + 0.05f;
                    if (desiredTargetPosition.y < minAllowedY)
                    {
                        desiredTargetPosition.y = minAllowedY;
                    }
                }
            }

            // Calculate next interpolated position
            float dt = Time.deltaTime > 0f ? Time.deltaTime : 0.02f;
            Vector3 nextPos = Vector3.Lerp(
                targetedRb.position,
                desiredTargetPosition,
                dt * followSmoothSpeed
            );

            // Sweep test collision check: prevent moving through walls, obstacles, or environment
            Vector3 currentPos = targetedRb.position;
            Vector3 moveDelta = nextPos - currentPos;
            float moveDist = moveDelta.magnitude;

            if (moveDist > 0.0005f)
            {
                Vector3 moveDir = moveDelta / moveDist;
                RaycastHit[] hits = targetedRb.SweepTestAll(moveDir, moveDist, QueryTriggerInteraction.Ignore);
                float closestDist = float.MaxValue;
                RaycastHit closestHit = default;
                bool hitObstacle = false;

                for (int i = 0; i < hits.Length; i++)
                {
                    RaycastHit h = hits[i];
                    if (h.collider == null || h.collider.isTrigger) continue;
                    if (h.transform == transform || h.transform.IsChildOf(transform)) continue;
                    if (IsPlayerTarget(h.collider)) continue; // Never blocked by players!

                    if (h.distance < closestDist)
                    {
                        closestDist = h.distance;
                        closestHit = h;
                        hitObstacle = true;
                    }
                }

                if (hitObstacle)
                {
                    // Stop right before the obstacle surface
                    float allowedDist = Mathf.Max(0f, closestDist - 0.02f);
                    currentPos += moveDir * allowedDist;

                    // Slide along the surface of the obstacle
                    Vector3 remaining = moveDir * (moveDist - closestDist);
                    Vector3 slide = Vector3.ProjectOnPlane(remaining, closestHit.normal);
                    float slideDist = slide.magnitude;

                    if (slideDist > 0.001f)
                    {
                        Vector3 slideDir = slide / slideDist;
                        RaycastHit[] slideHits = targetedRb.SweepTestAll(slideDir, slideDist, QueryTriggerInteraction.Ignore);
                        float closestSlideDist = slideDist;
                        bool slideBlocked = false;

                        for (int i = 0; i < slideHits.Length; i++)
                        {
                            RaycastHit sh = slideHits[i];
                            if (sh.collider == null || sh.collider.isTrigger) continue;
                            if (sh.transform == transform || sh.transform.IsChildOf(transform)) continue;
                            if (IsPlayerTarget(sh.collider)) continue;

                            if (sh.distance < closestSlideDist)
                            {
                                closestSlideDist = sh.distance;
                                slideBlocked = true;
                            }
                        }

                        if (slideBlocked)
                        {
                            currentPos += slideDir * Mathf.Max(0f, closestSlideDist - 0.02f);
                        }
                        else
                        {
                            currentPos += slide;
                        }
                    }
                }
                else
                {
                    currentPos += moveDelta;
                }
            }

            // Failsafe depenetration against overlapping environment colliders
            if (heldCol != null)
            {
                Collider[] overlaps = Physics.OverlapBox(heldCol.bounds.center, heldCol.bounds.extents, targetedRb.rotation, detectionLayer, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < overlaps.Length; i++)
                {
                    Collider other = overlaps[i];
                    if (other == null || other == heldCol || other.isTrigger) continue;
                    if (other.transform == transform || other.transform.IsChildOf(transform)) continue;
                    if (IsPlayerTarget(other)) continue; // ignore players

                    if (Physics.ComputePenetration(heldCol, currentPos, targetedRb.rotation,
                                                   other, other.transform.position, other.transform.rotation,
                                                   out Vector3 depenDir, out float depenDist))
                    {
                        currentPos += depenDir * depenDist;
                    }
                }
            }

            targetedRb.position = currentPos;
            targetedRb.transform.position = currentPos;
        }

        private void UpdateVisualBeam()
        {
            if (beamLineRenderer != null)
            {
                beamLineRenderer.enabled = isHolding;
                if (isHolding && targetedRb != null)
                {
                    Vector3 origin = transform.position + Vector3.up * 1.2f;
                    beamLineRenderer.SetPosition(0, origin);
                    beamLineRenderer.SetPosition(1, targetedRb.position);
                }
            }
        }

        /// <summary>
        /// Toggles between grabbing a nearby telekinesable object and releasing the currently held object.
        /// </summary>
        private float lastToggleTime = -1f;
        private float grabCooldownUntil = -1f;
        private const float TOGGLE_COOLDOWN = 0.35f;

        /// <summary>
        /// Dipanggil oleh BridgeSocket atau RampSocket saat objek berhasil di-snap,
        /// melepaskan objek dan memberikan cooldown agar tidak langsung terambil kembali oleh input yang sama.
        /// </summary>
        public void NotifyObjectSnapped(Rigidbody snappedRb)
        {
            if (targetedRb != null)
            {
                SetIgnorePlayerCollisions(targetedRb, false);
                targetedRb = null;
            }
            isHolding = false;

            // Beri cooldown agar tidak terjadi re-grab instan oleh input yang sama
            grabCooldownUntil = Time.time + 0.5f;
            lastToggleTime = Time.time;

            currentLocalOffset = Vector3.zero;
            currentInputXY = Vector2.zero;
            currentInputZ = 0f;

            if (animator != null)
            {
                if (hasTelekinesisTriggerParam)
                {
                    animator.ResetTrigger("Telekinesis");
                }
                if (hasTelekinesisParam)
                {
                    animator.SetBool("IsTelekinesisActive", false);
                }
            }

            if (beamLineRenderer != null)
            {
                beamLineRenderer.enabled = false;
            }

            PlaySound(releaseSound);
        }

        /// <summary>
        /// Explicitly attempts to pick up a nearby telekinesable object (triggered by X on Gamepad).
        /// Does nothing if already holding an object.
        /// </summary>
        public void TryPickupObject()
        {
            if (isHolding) return;
            if (Time.time - lastToggleTime < TOGGLE_COOLDOWN || Time.time < grabCooldownUntil) return;

            lastToggleTime = Time.time;
            TryGrabObject();
        }

        /// <summary>
        /// Explicitly drops/releases the currently held telekinesable object or snaps it into a nearby ready socket (triggered by Y on Gamepad).
        /// Does nothing if not currently holding an object.
        /// </summary>
        public void TryReleaseOrSnapObject()
        {
            if (!isHolding) return;
            if (Time.time - lastToggleTime < TOGGLE_COOLDOWN) return;

            lastToggleTime = Time.time;
            if (TryConfirmNearbySocketSnap())
            {
                return;
            }

            ReleaseObject();
        }

        /// <summary>
        /// Toggles between grabbing a nearby telekinesable object and releasing the currently held object.
        /// </summary>
        public void ToggleTelekinesis()
        {
            if (Time.time - lastToggleTime < TOGGLE_COOLDOWN)
            {
                return;
            }
            lastToggleTime = Time.time;

            if (isHolding)
            {
                // Jika sedang berada di dekat slot jembatan/tebing yang siap di-snap, konfirmasi snap dahulu
                if (TryConfirmNearbySocketSnap())
                {
                    return;
                }

                ReleaseObject();
            }
            else
            {
                if (Time.time < grabCooldownUntil)
                {
                    return;
                }

                TryGrabObject();
            }
        }

        private bool TryConfirmNearbySocketSnap()
        {
            if (targetedRb == null) return false;

            // 1. Cek BridgeSocket
            var bridgeSockets = Object.FindObjectsByType<Chapter1.BridgePatching.BridgeSocket>(FindObjectsInactive.Exclude);
            foreach (var bs in bridgeSockets)
            {
                if (bs != null && bs.IsReadyToSnap)
                {
                    bs.ConfirmSnap();
                    return true;
                }
            }

            // 2. Cek RampSocket
            var rampSockets = Object.FindObjectsByType<Chapter1.CliffClimbing.RampSocket>(FindObjectsInactive.Exclude);
            foreach (var rs in rampSockets)
            {
                if (rs != null && rs.IsReadyToSnap)
                {
                    rs.ConfirmSnap();
                    return true;
                }
            }

            // 3. Cek CatapultBucketSocket (Chapter 2)
            var catapultSockets = Object.FindObjectsByType<Chapter2.Catapult.CatapultBucketSocket>(FindObjectsInactive.Exclude);
            foreach (var cs in catapultSockets)
            {
                if (cs != null && cs.IsReadyToSnap)
                {
                    cs.ConfirmSnap();
                    return true;
                }
            }

            // 4. Cek FarmPlotSocketManager (Chapter 2)
            var farmPlots = Object.FindObjectsByType<Chapter2.Farmland.FarmPlotSocketManager>(FindObjectsInactive.Exclude);
            foreach (var fp in farmPlots)
            {
                if (fp != null && fp.IsReadyToSnap)
                {
                    fp.ConfirmSnap();
                    return true;
                }
            }

            // 5. Cek HouseSocket (Chapter 3 - Balok Rumah)
            var houseSockets = Object.FindObjectsByType<Chapter3.HouseAssembly.HouseSocket>(FindObjectsInactive.Exclude);
            foreach (var hs in houseSockets)
            {
                if (hs != null && hs.IsReadyToSnap)
                {
                    hs.ConfirmSnap();
                    return true;
                }
            }

            // 6. Cek UfoFloorSocket (Chapter 4 - Ubin Lubang Lantai UFO)
            var ufoSockets = Object.FindObjectsByType<Chapter4.Sockets.UfoFloorSocket>(FindObjectsInactive.Exclude);
            var heldUfoTile = targetedRb.GetComponent<Chapter4.Tiles.UfoFloorTile>() ?? targetedRb.GetComponentInParent<Chapter4.Tiles.UfoFloorTile>();
            if (heldUfoTile != null && !heldUfoTile.IsSnapped)
            {
                foreach (var us in ufoSockets)
                {
                    if (us != null && !us.IsPatched && us.RequiredShape == heldUfoTile.ShapeType)
                    {
                        float distToSocket = Vector3.Distance(targetedRb.position, us.transform.position);
                        float distToOlly = Vector3.Distance(transform.position, us.transform.position);
                        if (distToSocket < 3.5f || distToOlly < 3.5f)
                        {
                            us.PatchHole(heldUfoTile);
                            NotifyObjectSnapped(targetedRb);
                            return true;
                        }
                    }
                }
            }

            // Fallback: Cek HouseSocketManager (Chapter 3)
            var houseManagers = Object.FindObjectsByType<Chapter3.HouseAssembly.HouseSocketManager>(FindObjectsInactive.Exclude);
            foreach (var hm in houseManagers)
            {
                if (hm != null)
                {
                    var hpTarget = targetedRb.GetComponent<Chapter3.HouseAssembly.HousePart>() ?? targetedRb.GetComponentInParent<Chapter3.HouseAssembly.HousePart>();
                    if (hpTarget != null && !hpTarget.IsSnapped)
                    {
                        var triggerCol = hm.GetComponent<Collider>();
                        var heldCols = targetedRb.GetComponentsInChildren<Collider>();
                        bool intersecting = false;
                        if (triggerCol != null)
                        {
                            foreach (var hc in heldCols)
                            {
                                if (hc != null && triggerCol.bounds.Intersects(hc.bounds))
                                {
                                    intersecting = true;
                                    break;
                                }
                            }
                        }
                        if (intersecting)
                        {
                            hm.DevSnapPart(hpTarget);
                            NotifyObjectSnapped(targetedRb);
                            return true;
                        }
                    }
                }
            }

            // 7. Cek TelekinesisAnchorItem (Chapter 1 Adventure Obstacles)
            var heldAnchor = targetedRb.GetComponent<Chapter1.AdventureObstacles.TelekinesisAnchorItem>()
                ?? targetedRb.GetComponentInParent<Chapter1.AdventureObstacles.TelekinesisAnchorItem>();
            if (heldAnchor != null && heldAnchor.IsReadyToSnap)
            {
                heldAnchor.SnapIntoTarget();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Searches for the closest object with the target tag and grabs it.
        /// Strictly ignores any object tagged 'Player' or containing a BasePlayerController.
        /// </summary>
        public void TryGrabObject()
        {
            if (Time.time < grabCooldownUntil)
            {
                return;
            }

            Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius, detectionLayer);
            Rigidbody closestRb = null;
            float closestDistance = float.MaxValue;

            foreach (Collider col in colliders)
            {
                if (col == null) continue;

                // Ignore self
                if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

                // Strictly ignore Player characters (Poly and Olly)
                if (IsPlayerTarget(col)) continue;

                // Verify tag or chapter puzzle components (HousePart, UfoFloorTile, RocketComponentPart)
                bool isTelekinesable = col.CompareTag(targetTag) || col.transform.root.CompareTag(targetTag);
                if (!isTelekinesable)
                {
                    var hpCheck = col.GetComponent<Chapter3.HouseAssembly.HousePart>() ?? col.GetComponentInParent<Chapter3.HouseAssembly.HousePart>();
                    if (hpCheck != null) isTelekinesable = true;
                    else if (col.GetComponent<Chapter4.Tiles.UfoFloorTile>() != null || col.GetComponentInParent<Chapter4.Tiles.UfoFloorTile>() != null) isTelekinesable = true;
                    else if (col.GetComponent<Chapter5.Rocket.RocketComponentPart>() != null || col.GetComponentInParent<Chapter5.Rocket.RocketComponentPart>() != null) isTelekinesable = true;
                }
                if (!isTelekinesable) continue;

                Rigidbody rb = col.attachedRigidbody;
                if (rb != null)
                {
                    // Strictly ignore Player Rigidbody
                    if (IsPlayerTarget(rb)) continue;

                    // Ensure dynamic InteractableUI prompt is attached to nearby interactive object (kecuali UfoFloorTile Chapter 4 sesuai preferensi UI bersih)
                    var ufoTile = rb.GetComponent<Chapter4.Tiles.UfoFloorTile>() ?? rb.GetComponentInParent<Chapter4.Tiles.UfoFloorTile>();
                    if (ufoTile == null)
                    {
                        InteractableUI.EnsureAttached(rb.gameObject, ActionPromptType.TelekinesisGrab, "", detectionRadius);
                    }

                    // If object is currently snapped, check if grabCooldown is active
                    var gs = rb.GetComponent<Chapter1.BridgePatching.GeometricStone>() ?? rb.GetComponentInParent<Chapter1.BridgePatching.GeometricStone>();
                    if (gs != null && gs.IsSnapped)
                    {
                        if (Time.time < grabCooldownUntil) continue;
                    }

                    var bb = rb.GetComponent<Chapter1.CliffClimbing.BuildableBlock>() ?? rb.GetComponentInParent<Chapter1.CliffClimbing.BuildableBlock>();
                    if (bb != null && bb.IsSnapped)
                    {
                        if (Time.time < grabCooldownUntil) continue;
                    }

                    // Chapter 2: Crafted Fence & Grass snapped to farm plots
                    var fence = rb.GetComponent<Chapter2.Farmland.CraftedFence>() ?? rb.GetComponentInParent<Chapter2.Farmland.CraftedFence>();
                    if (fence != null && fence.IsSnapped)
                    {
                        continue;
                    }

                    var grass = rb.GetComponent<Chapter2.Farmland.CraftedGrass>() ?? rb.GetComponentInParent<Chapter2.Farmland.CraftedGrass>();
                    if (grass != null && grass.IsSnapped)
                    {
                        continue;
                    }

                    // Chapter 2: Catapult Boulder (only loose boulders can be grabbed by Olly)
                    var boulder = rb.GetComponent<Chapter2.Catapult.CatapultBoulder>() ?? rb.GetComponentInParent<Chapter2.Catapult.CatapultBoulder>();
                    if (boulder != null && boulder.State != Chapter2.Catapult.BoulderState.Loose)
                    {
                        continue;
                    }
                    if (boulder != null && Time.time < grabCooldownUntil)
                    {
                        continue;
                    }

                    // Chapter 3: House parts (Door & Windows)
                    var housePart = rb.GetComponent<Chapter3.HouseAssembly.HousePart>() ?? rb.GetComponentInParent<Chapter3.HouseAssembly.HousePart>();
                    if (housePart != null && housePart.IsSnapped)
                    {
                        continue;
                    }

                    // Chapter 4: UfoFloorTile (hanya ubin yang belum terpasang dan sudah selesai transit conveyor)
                    if (ufoTile != null)
                    {
                        if (ufoTile.IsSnapped) continue;

                        var conveyor = Object.FindAnyObjectByType<Chapter4.Printer.PrinterConveyorBelt>();
                        if (conveyor != null && conveyor.IsRunning && conveyor.CurrentCarriedObject == rb.transform)
                        {
                            continue;
                        }
                    }

                    float dist = Vector3.Distance(transform.position, rb.position);
                    if (dist < closestDistance)
                    {
                        closestDistance = dist;
                        closestRb = rb;
                    }
                }
            }

            if (closestRb != null)
            {
                GrabObject(closestRb);
            }
            else if (showDebugLogs)
            {
                Debug.Log($"<color=orange>[OllyTelekinesis]</color> No object tagged '{targetTag}' found within {detectionRadius}m radius.");
            }
        }

        private void GrabObject(Rigidbody rb)
        {
            if (rb == null) return;

            // Strict safety check: Never grab player characters (Poly or Olly)
            if (IsPlayerTarget(rb))
            {
                if (showDebugLogs)
                {
                    Debug.LogWarning("<color=red>[OllyTelekinesis]</color> Attempted to grab a Player character! Action cancelled.");
                }
                return;
            }

            targetedRb = rb;
            isHolding = true;

            // Strictly ignore collision between held object and player characters (Poly and Olly)
            // so the held object CANNOT push, nudge, or crush players through the floor!
            SetIgnorePlayerCollisions(targetedRb, true);

            // Detach from parent (e.g. rising river stone platform)
            targetedRb.transform.SetParent(null, true);
            targetedRb.SendMessage("OnTelekinesisGrab", SendMessageOptions.DontRequireReceiver);

            // Disable physics gravity and enable kinematic mode for stable airborne control
            targetedRb.isKinematic = true;
            targetedRb.useGravity = false;
            Physics.SyncTransforms();
#if UNITY_6000_0_OR_NEWER
            targetedRb.linearVelocity = Vector3.zero;
            targetedRb.angularVelocity = Vector3.zero;
#else
            targetedRb.velocity = Vector3.zero;
            targetedRb.angularVelocity = Vector3.zero;
#endif

            // Reset offset to zero on new grab so the object centers at the base hold position
            currentLocalOffset = Vector3.zero;
            currentInputXY = Vector2.zero;
            currentInputZ = 0f;

            if (animator != null)
            {
                if (hasTelekinesisParam)
                {
                    animator.SetBool("IsTelekinesisActive", true);
                }
                if (hasTelekinesisTriggerParam)
                {
                    animator.ResetTrigger("Telekinesis");
                    animator.SetTrigger("Telekinesis");
                }
            }

            PlaySound(grabSound);

            if (showDebugLogs)
            {
                Debug.Log($"<color=green>[OllyTelekinesis]</color> Grabbed: <b>{targetedRb.gameObject.name}</b> (isKinematic=true, Offset Reset)");
            }
        }

        /// <summary>
        /// Releases the currently held object and restores physics gravity.
        /// Resets currentLocalOffset to Vector3.zero.
        /// </summary>
        public void ReleaseObject()
        {
            if (targetedRb != null)
            {
                // Restore player collisions upon release
                SetIgnorePlayerCollisions(targetedRb, false);

                targetedRb.isKinematic = false;
                targetedRb.useGravity = true;
#if UNITY_6000_0_OR_NEWER
                targetedRb.linearVelocity = Vector3.zero;
                targetedRb.angularVelocity = Vector3.zero;
#else
                targetedRb.velocity = Vector3.zero;
                targetedRb.angularVelocity = Vector3.zero;
#endif

                targetedRb.SendMessage("OnTelekinesisRelease", SendMessageOptions.DontRequireReceiver);

                if (showDebugLogs)
                {
                    Debug.Log($"<color=yellow>[OllyTelekinesis]</color> Released: <b>{targetedRb.gameObject.name}</b> (isKinematic=false)");
                }

                targetedRb = null;
            }

            isHolding = false;

            // Reset accumulated offset to zero
            currentLocalOffset = Vector3.zero;
            currentInputXY = Vector2.zero;
            currentInputZ = 0f;

            if (animator != null)
            {
                if (hasTelekinesisTriggerParam)
                {
                    animator.ResetTrigger("Telekinesis");
                }
                if (hasTelekinesisParam)
                {
                    animator.SetBool("IsTelekinesisActive", false);
                }
            }

            if (beamLineRenderer != null)
            {
                beamLineRenderer.enabled = false;
            }

            PlaySound(releaseSound);
        }

        #region New Input System Callbacks

        /// <summary>
        /// Callback for Telekinesis input action (Pick Up = X / buttonWest, Drop = Y / buttonNorth, Keyboard = F).
        /// </summary>
        public void OnTelekinesis(InputValue value)
        {
            if (playerController != null && playerController.HasExplicitInputProfile) return;

            if (value.isPressed)
            {
                if (Keyboard.current != null && (Keyboard.current.eKey.isPressed || Keyboard.current.spaceKey.isPressed))
                {
                    return;
                }

                Gamepad pad = (playerController != null) ? playerController.GetEffectiveGamepad() : Gamepad.current;
                if (pad != null && pad.buttonWest.wasPressedThisFrame)
                {
                    TryPickupObject();
                    return;
                }
                if (pad != null && pad.buttonNorth.wasPressedThisFrame)
                {
                    TryReleaseOrSnapObject();
                    return;
                }

                ToggleTelekinesis();
            }
        }

        public void OnTelekinesis(InputAction.CallbackContext context)
        {
            if (playerController != null && playerController.HasExplicitInputProfile) return;

            if (context.performed)
            {
                if (context.control != null && context.control.device is Keyboard)
                {
                    if (Keyboard.current != null && (Keyboard.current.eKey.isPressed || Keyboard.current.spaceKey.isPressed))
                    {
                        return;
                    }
                    ToggleTelekinesis();
                    return;
                }

                if (context.control != null && context.control.device is Gamepad gpad)
                {
                    if (context.control == gpad.buttonWest)
                    {
                        TryPickupObject();
                    }
                    else if (context.control == gpad.buttonNorth)
                    {
                        TryReleaseOrSnapObject();
                    }
                    return;
                }

                ToggleTelekinesis();
            }
        }

        /// <summary>
        /// Callback for MoveTelekinesisXY (D-Pad: Left/Right = X, Up/Down = Y).
        /// </summary>
        public void OnMoveTelekinesisXY(InputValue value)
        {
            if (playerController != null && playerController.HasExplicitInputProfile) return;
            Vector2 val = value.Get<Vector2>();
            currentInputXY = (val.sqrMagnitude < 0.001f) ? Vector2.zero : val;
        }

        public void OnMoveTelekinesisXY(InputAction.CallbackContext context)
        {
            if (playerController != null && playerController.HasExplicitInputProfile) return;
            Vector2 val = context.ReadValue<Vector2>();
            currentInputXY = (val.sqrMagnitude < 0.001f) ? Vector2.zero : val;
        }

        /// <summary>
        /// Callback for MoveTelekinesisZ (Triggers: RT = +1 Forward, LT = -1 Backward).
        /// </summary>
        public void OnMoveTelekinesisZ(InputValue value)
        {
            if (playerController != null && playerController.HasExplicitInputProfile) return;
            float val = value.Get<float>();
            currentInputZ = (Mathf.Abs(val) < 0.001f) ? 0f : val;
        }

        public void OnMoveTelekinesisZ(InputAction.CallbackContext context)
        {
            if (playerController != null && playerController.HasExplicitInputProfile) return;
            float val = context.ReadValue<float>();
            currentInputZ = (Mathf.Abs(val) < 0.001f) ? 0f : val;
        }

        /// <summary>
        /// Legacy callback for MoveTelekinesis (backward compatibility).
        /// </summary>
        public void OnMoveTelekinesis(InputValue value)
        {
            if (playerController != null && playerController.HasExplicitInputProfile) return;
            Vector2 val = value.Get<Vector2>();
            currentInputXY = (val.sqrMagnitude < 0.001f) ? Vector2.zero : val;
        }

        public void OnMoveTelekinesis(InputAction.CallbackContext context)
        {
            if (playerController != null && playerController.HasExplicitInputProfile) return;
            Vector2 val = context.ReadValue<Vector2>();
            currentInputXY = (val.sqrMagnitude < 0.001f) ? Vector2.zero : val;
        }

        #endregion

        #region Input Polling & Standalone Fallback

        /// <summary>
        /// Continuously polls input from PlayerActionMapping (Toggle, XY, Z).
        /// When direction buttons/keys are released, immediately resets input vectors to zero so
        /// the object stops smoothly without drifting endlessly.
        /// </summary>
        private void PollInput()
        {
            if (playerController != null && (!playerController.IsInputActive || playerController.IsMovementLocked || playerController.IsMountedVehicle))
            {
                currentInputXY = Vector2.zero;
                currentInputZ = 0f;
                return;
            }
             PollInputBody();
        }
        private void PollInputBody()
        {
            var src = (playerController != null)
                ? playerController.GetEffectiveInputSource()
                : PolyAndOlly.Lobby.InputSourceType.KeyboardProfile2;
            var pad = (playerController != null)
                ? playerController.GetEffectiveGamepad()
                : Gamepad.current;

            // 1. Telekinesis Pick Up (X / buttonWest) & Drop (Y / buttonNorth)
            if (!isHolding)
            {
                if (PolyAndOlly.Lobby.PlayerActionMapping.IsTelekinesisGrabPressed(src, pad))
                {
                    TryPickupObject();
                }
            }
            else
            {
                if (PolyAndOlly.Lobby.PlayerActionMapping.IsTelekinesisDropPressed(src, pad))
                {
                    TryReleaseOrSnapObject();
                }
            }

            // 2. Read MoveTelekinesisXY
            Vector2 xy = PolyAndOlly.Lobby.PlayerActionMapping.ReadTelekinesisXY(src, pad);
            currentInputXY = (xy.sqrMagnitude < 0.001f) ? Vector2.zero : Vector2.ClampMagnitude(xy, 1f);

            // 3. Read MoveTelekinesisZ
            float z = PolyAndOlly.Lobby.PlayerActionMapping.ReadTelekinesisZ(src, pad);
            currentInputZ = (Mathf.Abs(z) < 0.001f) ? 0f : Mathf.Clamp(z, -1f, 1f);
        }

        #endregion

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private void OnDrawGizmosSelected()
        {
            // 1. Detection Radius (Olly grab reach)
            Gizmos.color = isHolding ? Color.green : Color.cyan;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);

            GetCameraSpaceVectors(out Vector3 camForward, out Vector3 camRight);
            Vector3 baseCenter = CalculateBaseCenterPosition(camForward);

            // 2. Draw 3D Box Boundary (WireCube) rotated to match the Camera's horizontal orientation
            Matrix4x4 oldMatrix = Gizmos.matrix;
            Quaternion boxRotation = Quaternion.LookRotation(camForward, Vector3.up);
            Gizmos.matrix = Matrix4x4.TRS(baseCenter, boxRotation, Vector3.one);

            Gizmos.color = new Color(0.2f, 0.8f, 1.0f, 0.75f);
            Gizmos.DrawWireCube(Vector3.zero, maxTelekinesisExtents * 2f);

            // Center anchor point indicator
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(Vector3.zero, 0.15f);

            // Restore Gizmo matrix
            Gizmos.matrix = oldMatrix;

            // Draw line from Olly to base center
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position + Vector3.up * 1.2f, baseCenter);

            // 3. Draw current target position if holding
            if (isHolding)
            {
                Vector3 worldTarget = baseCenter
                    + (camRight * currentLocalOffset.x)
                    + (Vector3.up * currentLocalOffset.y)
                    + (camForward * currentLocalOffset.z);

                Gizmos.color = Color.magenta;
                Gizmos.DrawLine(baseCenter, worldTarget);
                Gizmos.DrawWireSphere(worldTarget, 0.35f);
            }
        }
    }
}
