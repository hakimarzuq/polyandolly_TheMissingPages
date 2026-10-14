using UnityEngine;
using UnityEngine.InputSystem;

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
                        break;
                    }
                }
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
            BasePlayerController[] players = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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
            Vector3 nextPos = Vector3.Lerp(
                targetedRb.position,
                desiredTargetPosition,
                Time.deltaTime * followSmoothSpeed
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

            if (hasTelekinesisParam && animator != null)
            {
                animator.SetBool("IsTelekinesisActive", false);
            }

            if (beamLineRenderer != null)
            {
                beamLineRenderer.enabled = false;
            }

            PlaySound(releaseSound);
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
            var bridgeSockets = Object.FindObjectsByType<Chapter1.BridgePatching.BridgeSocket>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var bs in bridgeSockets)
            {
                if (bs != null && bs.IsReadyToSnap)
                {
                    bs.ConfirmSnap();
                    return true;
                }
            }

            // 2. Cek RampSocket
            var rampSockets = Object.FindObjectsByType<Chapter1.CliffClimbing.RampSocket>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var rs in rampSockets)
            {
                if (rs != null && rs.IsReadyToSnap)
                {
                    rs.ConfirmSnap();
                    return true;
                }
            }

            // 3. Cek CatapultBucketSocket (Chapter 2)
            var catapultSockets = Object.FindObjectsByType<Chapter2.Catapult.CatapultBucketSocket>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var cs in catapultSockets)
            {
                if (cs != null && cs.IsReadyToSnap)
                {
                    cs.ConfirmSnap();
                    return true;
                }
            }

            // 4. Cek FarmPlotSocketManager (Chapter 2)
            var farmPlots = Object.FindObjectsByType<Chapter2.Farmland.FarmPlotSocketManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var fp in farmPlots)
            {
                if (fp != null && fp.IsReadyToSnap)
                {
                    fp.ConfirmSnap();
                    return true;
                }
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

                // Verify tag
                if (!col.CompareTag(targetTag) && !col.transform.root.CompareTag(targetTag)) continue;

                Rigidbody rb = col.attachedRigidbody;
                if (rb != null)
                {
                    // Strictly ignore Player Rigidbody
                    if (IsPlayerTarget(rb)) continue;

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

            if (hasTelekinesisParam && animator != null)
            {
                animator.SetBool("IsTelekinesisActive", true);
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

            if (hasTelekinesisParam && animator != null)
            {
                animator.SetBool("IsTelekinesisActive", false);
            }

            if (beamLineRenderer != null)
            {
                beamLineRenderer.enabled = false;
            }

            PlaySound(releaseSound);
        }

        #region New Input System Callbacks

        /// <summary>
        /// Callback for Telekinesis toggle (Right Shoulder / RB).
        /// </summary>
        public void OnTelekinesis(InputValue value)
        {
            if (value.isPressed)
            {
                ToggleTelekinesis();
            }
        }

        public void OnTelekinesis(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                ToggleTelekinesis();
            }
        }

        /// <summary>
        /// Callback for MoveTelekinesisXY (D-Pad: Left/Right = X, Up/Down = Y).
        /// </summary>
        public void OnMoveTelekinesisXY(InputValue value)
        {
            Vector2 val = value.Get<Vector2>();
            currentInputXY = (val.sqrMagnitude < 0.001f) ? Vector2.zero : val;
        }

        public void OnMoveTelekinesisXY(InputAction.CallbackContext context)
        {
            Vector2 val = context.ReadValue<Vector2>();
            currentInputXY = (val.sqrMagnitude < 0.001f) ? Vector2.zero : val;
        }

        /// <summary>
        /// Callback for MoveTelekinesisZ (Triggers: RT = +1 Forward, LT = -1 Backward).
        /// </summary>
        public void OnMoveTelekinesisZ(InputValue value)
        {
            float val = value.Get<float>();
            currentInputZ = (Mathf.Abs(val) < 0.001f) ? 0f : val;
        }

        public void OnMoveTelekinesisZ(InputAction.CallbackContext context)
        {
            float val = context.ReadValue<float>();
            currentInputZ = (Mathf.Abs(val) < 0.001f) ? 0f : val;
        }

        /// <summary>
        /// Legacy callback for MoveTelekinesis (backward compatibility).
        /// </summary>
        public void OnMoveTelekinesis(InputValue value)
        {
            Vector2 val = value.Get<Vector2>();
            currentInputXY = (val.sqrMagnitude < 0.001f) ? Vector2.zero : val;
        }

        public void OnMoveTelekinesis(InputAction.CallbackContext context)
        {
            Vector2 val = context.ReadValue<Vector2>();
            currentInputXY = (val.sqrMagnitude < 0.001f) ? Vector2.zero : val;
        }

        #endregion

        #region Input Polling & Standalone Fallback

        /// <summary>
        /// Continuously polls input from PlayerInput actions and standalone fallback devices.
        /// When direction buttons/keys are released, immediately resets input vectors to zero so
        /// the object stops smoothly without drifting endlessly.
        /// </summary>
        private void PollInput()
        {
            if (playerInput != null && playerInput.actions != null && (moveTelekinesisXYAction == null || moveTelekinesisZAction == null || telekinesisToggleAction == null))
            {
                BindInputActions();
            }

            // 1. Telekinesis Toggle
            bool togglePressed = false;
            if (telekinesisToggleAction != null && telekinesisToggleAction.WasPressedThisFrame())
            {
                togglePressed = true;
            }
            if (enableStandaloneFallback)
            {
                Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
                Keyboard kb = Keyboard.current;
                if (pad != null && pad.rightShoulder.wasPressedThisFrame) togglePressed = true;
                if (kb != null && kb.eKey.wasPressedThisFrame) togglePressed = true;
            }
            if (togglePressed)
            {
                ToggleTelekinesis();
            }

            // 2. Read MoveTelekinesisXY from PlayerInput Action
            Vector2 actionXY = Vector2.zero;
            if (moveTelekinesisXYAction != null && moveTelekinesisXYAction.enabled)
            {
                actionXY = moveTelekinesisXYAction.ReadValue<Vector2>();
            }

            // 3. Read MoveTelekinesisXY from Fallback (Gamepad D-pad + Keyboard Arrow Keys)
            Vector2 fallbackXY = Vector2.zero;
            if (enableStandaloneFallback)
            {
                Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
                Keyboard kb = Keyboard.current;

                if (pad != null)
                {
                    fallbackXY = pad.dpad.ReadValue();
                }

                if (kb != null && fallbackXY.sqrMagnitude < 0.001f)
                {
                    if (kb.upArrowKey.isPressed) fallbackXY.y += 1f;
                    if (kb.downArrowKey.isPressed) fallbackXY.y -= 1f;
                    if (kb.leftArrowKey.isPressed) fallbackXY.x -= 1f;
                    if (kb.rightArrowKey.isPressed) fallbackXY.x += 1f;
                }
            }

            // Combine XY: take whichever is active. If released, firmly resets to Vector2.zero!
            Vector2 combinedXY = (actionXY.sqrMagnitude >= fallbackXY.sqrMagnitude) ? actionXY : fallbackXY;
            if (combinedXY.sqrMagnitude < 0.001f)
            {
                combinedXY = Vector2.zero;
            }
            else
            {
                combinedXY = Vector2.ClampMagnitude(combinedXY, 1f);
            }
            currentInputXY = combinedXY;

            // 4. Read MoveTelekinesisZ from PlayerInput Action
            float actionZ = 0f;
            if (moveTelekinesisZAction != null && moveTelekinesisZAction.enabled)
            {
                actionZ = moveTelekinesisZAction.ReadValue<float>();
            }

            // 5. Read MoveTelekinesisZ from Fallback (Gamepad Triggers + Keyboard PageUp/PageDown / R / F)
            float fallbackZ = 0f;
            if (enableStandaloneFallback)
            {
                Gamepad pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : Gamepad.current;
                Keyboard kb = Keyboard.current;

                if (pad != null)
                {
                    float rt = pad.rightTrigger.ReadValue();
                    float lt = pad.leftTrigger.ReadValue();
                    fallbackZ = rt - lt;
                }

                if (kb != null && Mathf.Abs(fallbackZ) < 0.01f)
                {
                    if (kb.pageUpKey.isPressed || kb.rKey.isPressed) fallbackZ += 1f;
                    if (kb.pageDownKey.isPressed || kb.fKey.isPressed) fallbackZ -= 1f;
                }
            }

            // Combine Z: take whichever is active. If released, firmly resets to 0f!
            float combinedZ = (Mathf.Abs(actionZ) >= Mathf.Abs(fallbackZ)) ? actionZ : fallbackZ;
            if (Mathf.Abs(combinedZ) < 0.001f)
            {
                combinedZ = 0f;
            }
            else
            {
                combinedZ = Mathf.Clamp(combinedZ, -1f, 1f);
            }
            currentInputZ = combinedZ;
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
