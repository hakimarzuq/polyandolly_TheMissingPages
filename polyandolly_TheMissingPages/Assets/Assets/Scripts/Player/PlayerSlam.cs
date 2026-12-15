using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using PolyAndOlly.Audio;
using PolyAndOlly.Puzzle;
using PolyAndOlly.VFX;

namespace PolyAndOlly.Player
{
    /// <summary>
    /// Modular Ground Slam mechanic for Poly and Olly (inspired by It Takes Two).
    /// Used for pressing puzzle floor buttons and combat/mechanic interactions.
    /// 
    /// Execution Phases:
    /// 1. Air Check: Only executable if the character is airborne (!isGrounded).
    /// 2. Hang Time: Zeroes out X, Y, Z velocity for ~0.15s, holding character in mid-air.
    /// 3. Descent: Rockets straight downward at high speed, completely ignoring movement inputs (X/Z).
    /// 4. Impact: Detects ground, zeroes velocity, triggers SlamButton puzzle objects via OverlapSphere,
    ///    and briefly stuns the player (~0.3s) before returning movement control.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerSlam : MonoBehaviour
    {
        public enum SlamState
        {
            Idle,
            Hanging,
            Descending,
            Stunned
        }

        [Header("Controller & Physics References")]
        [Tooltip("BasePlayerController on this character. If null, automatically queried from this GameObject.")]
        [SerializeField] private BasePlayerController playerController;
        [Tooltip("Rigidbody component on this character. If null, automatically queried from this GameObject.")]
        [SerializeField] private Rigidbody rb;
        [Tooltip("Transform representing character feet for ground and button detection. Defaults to controller groundCheck.")]
        [SerializeField] private Transform groundCheckPoint;
        [Tooltip("Animator for playing slam animations.")]
        [SerializeField] private Animator animator;
        [Tooltip("AudioSource for playing sound effects.")]
        [SerializeField] private AudioSource audioSource;

        [Header("Slam Timing & Speeds")]
        [Tooltip("Duration (in seconds) the character freezes motionless in mid-air before rocketing down.")]
        [SerializeField] private float hangDuration = 0.15f;
        [Tooltip("Downward speed applied to the character during the slam descent.")]
        [SerializeField] private float slamDescentSpeed = 25.0f;
        [Tooltip("Duration to hold the final slam pose on the ground before transitioning back to Idle.")]
        public float slamRecoveryTime = 0.4f;
        [Tooltip("Legacy fallback for recovery/stun duration.")]
        [SerializeField] private float landStunDuration = 0.4f;

        [Header("Impact Animation Sync")]
        [Tooltip("Jika aktif, animasi slam ditahan pada fase ancang-ancang saat masih meluncur di udara lalu disinkronkan ke frame hantaman tepat saat menyentuh tanah.")]
        [SerializeField] private bool syncAnimationToImpact = false;
        [SerializeField] private string slamStateName = "Slam_Action";
        [SerializeField, Range(0.05f, 0.45f)] private float airHoldNormalizedTime = 0.19f;
        [SerializeField, Range(0.10f, 0.50f)] private float impactNormalizedTime = 0.235f;

        [Header("Puzzle Button Detection")]
        [Tooltip("Radius of the sphere check at character feet to detect puzzle buttons upon impact.")]
        [SerializeField] private float impactRadius = 1.2f;
        [Tooltip("Layers recognized for puzzle button detection.")]
        [SerializeField] private LayerMask buttonLayer = ~0;
        [Tooltip("Tag used to identify slam buttons in the scene.")]
        [SerializeField] private string buttonTag = "SlamButton";

        [Header("Input Settings")]
        [Tooltip("Enables standalone keyboard ('Q') and gamepad (Button East) polling if PlayerInput events are inactive.")]
        [SerializeField] private bool enableStandaloneFallback = true;
        [Tooltip("Filters standalone keyboard polling so Poly listens to 'Q' and Olly can be mapped separately.")]
        [SerializeField] private bool filterKeyboardCrosstalk = true;

        [Header("Visual & Audio Feedback")]
        [Tooltip("Optional particle system played during the high-speed descent.")]
        [SerializeField] private ParticleSystem descentParticles;
        [Tooltip("Optional particle system spawned/played upon slamming the ground.")]
        [SerializeField] private ParticleSystem impactParticles;
        [Tooltip("Sound clip played during the mid-air hang time.")]
        [SerializeField] private AudioClip hangSound;
        [Tooltip("Sound clip played upon hitting the ground.")]
        [SerializeField] private AudioClip impactSound;

        [Header("Animation Parameter Names")]
        [SerializeField] private string slamTriggerParam = "Slam";
        [SerializeField] private string endSlamTriggerParam = "EndSlam";
        [SerializeField] private string slamImpactTriggerParam = "SlamImpact";
        [SerializeField] private string isSlammingBoolParam = "IsSlamming";
        [SerializeField] private string isGroundedBoolParam = "IsGrounded";

        [Header("Debug")]
        [SerializeField] private bool showDebugLogs = true;
        [SerializeField] private bool drawGizmos = true;

        // Runtime State
        private SlamState currentState = SlamState.Idle;
        private Coroutine slamCoroutine;
        private Coroutine recoveryCoroutine;
        private bool originalUseGravity = true;
        private GameObject _activeDescentTrail;

        // Cached Animator Parameter Hashes
        private int slamTriggerHash;
        private int endSlamTriggerHash;
        private int slamImpactTriggerHash;
        private int isSlammingBoolHash;
        private int isGroundedBoolHash;
        private bool hasSlamTrigger;
        private bool hasEndSlamTrigger;
        private bool hasSlamImpactTrigger;
        private bool hasIsSlammingBool;
        private bool hasIsGroundedBool;
        private bool hasLowercaseGroundedBool;

        // Public Properties
        public SlamState CurrentState => currentState;
        public bool IsSlamming => currentState != SlamState.Idle;
        public bool IsHanging => currentState == SlamState.Hanging;
        public bool IsDescending => currentState == SlamState.Descending;
        public bool IsStunned => currentState == SlamState.Stunned;

        private void Awake()
        {
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
            }

            if (playerController == null)
            {
                playerController = GetComponent<BasePlayerController>();
            }

            if (groundCheckPoint == null && playerController != null)
            {
                groundCheckPoint = playerController.groundCheck;
            }

            if (groundCheckPoint == null)
            {
                Transform found = transform.Find("GroundCheckPoint") ?? transform.Find("GroundCheck");
                if (found != null) groundCheckPoint = found;
            }

            if (animator == null)
            {
                animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            }

            if (animator == null && playerController != null)
            {
                animator = playerController.GetComponentInChildren<Animator>();
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            CacheAnimatorParameters();
        }

        private void CacheAnimatorParameters()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
                if (animator == null && playerController != null)
                {
                    animator = playerController.GetComponentInChildren<Animator>();
                }
            }

            if (animator == null) return;

            slamTriggerHash = Animator.StringToHash(slamTriggerParam);
            endSlamTriggerHash = Animator.StringToHash(endSlamTriggerParam);
            slamImpactTriggerHash = Animator.StringToHash(slamImpactTriggerParam);
            isSlammingBoolHash = Animator.StringToHash(isSlammingBoolParam);
            isGroundedBoolHash = Animator.StringToHash(isGroundedBoolParam);

            hasSlamTrigger = false;
            hasEndSlamTrigger = false;
            hasSlamImpactTrigger = false;
            hasIsSlammingBool = false;
            hasIsGroundedBool = false;
            hasLowercaseGroundedBool = false;

            foreach (var p in animator.parameters)
            {
                if (p.nameHash == slamTriggerHash) hasSlamTrigger = true;
                if (p.nameHash == endSlamTriggerHash) hasEndSlamTrigger = true;
                if (p.nameHash == slamImpactTriggerHash) hasSlamImpactTrigger = true;
                if (p.nameHash == isSlammingBoolHash) hasIsSlammingBool = true;
                if (p.nameHash == isGroundedBoolHash) hasIsGroundedBool = true;
                if (p.name == "isGrounded") hasLowercaseGroundedBool = true;
            }
        }

        private void OnDisable()
        {
            // Reset states cleanly if object or script is disabled during a slam
            CancelSlam();
        }

        private void Update()
        {
            if (enableStandaloneFallback && currentState == SlamState.Idle)
            {
                PollStandaloneFallbackInput();
            }

            if (syncAnimationToImpact && (currentState == SlamState.Hanging || currentState == SlamState.Descending))
            {
                HoldMidAirSlamPose();
            }
        }

        private void HoldMidAirSlamPose()
        {
            if (animator == null) return;
            AnimatorStateInfo st = animator.GetCurrentAnimatorStateInfo(0);
            if (st.IsName(slamStateName) && st.normalizedTime >= airHoldNormalizedTime)
            {
                animator.speed = 0f;
            }
        }

        private void FixedUpdate()
        {
            if (currentState == SlamState.Descending)
            {
                HandleDescentPhysics();
            }
        }

        #region Input Handling

        /// <summary>
        /// Unity New Input System message handler when PlayerInput uses 'Send Messages'.
        /// Called automatically when the "Slam" action is triggered.
        /// </summary>
        public void OnSlam(InputValue value)
        {
            if (!enabled || !gameObject.activeInHierarchy) return;
            if (playerController != null && (playerController.HasExplicitInputProfile || enableStandaloneFallback)) return;

            if (value.isPressed)
            {
                if (showDebugLogs)
                {
                    Debug.Log($"<color=cyan>[PlayerSlam]</color> OnSlam (InputValue) received on {gameObject.name}");
                }
                TrySlam();
            }
        }

        /// <summary>
        /// Unity New Input System callback for Unity Events or C# action subscriptions.
        /// </summary>
        public void OnSlam(InputAction.CallbackContext context)
        {
            if (!enabled || !gameObject.activeInHierarchy) return;
            if (playerController != null && (playerController.HasExplicitInputProfile || enableStandaloneFallback)) return;

            if (context.performed)
            {
                if (showDebugLogs)
                {
                    Debug.Log($"<color=yellow>[PlayerSlam]</color> OnSlam (CallbackContext) performed on {gameObject.name}");
                }
                TrySlam();
            }
        }

        /// <summary>
        /// Authoritative polling via PlayerActionMapping (Q untuk Poly/Profile 1, . / Numpad 1 untuk Olly/Profile 2, B di Gamepad).
        /// </summary>
        private void PollStandaloneFallbackInput()
        {
            bool slamPressed = false;

            if (playerController != null)
            {
                PolyAndOlly.Lobby.InputSourceType src = playerController.GetEffectiveInputSource();
                Gamepad pad = playerController.GetEffectiveGamepad();
                slamPressed = PolyAndOlly.Lobby.PlayerActionMapping.IsSlamPressed(src, pad);
            }
            else
            {
                if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
                {
                    slamPressed = true;
                }
                if (!slamPressed && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                {
                    slamPressed = true;
                }
            }

            if (slamPressed)
            {
                TrySlam();
            }
        }

        #endregion

        #region Slam Execution & Logic

        /// <summary>
        /// Checks prerequisites before executing the ground slam.
        /// Slam can ONLY be executed if the character is airborne (!isGrounded).
        /// </summary>
        public bool CanSlam()
        {
            if (currentState != SlamState.Idle)
            {
                return false;
            }

            if (PolyAndOlly.Lobby.PlayerActionMapping.IsGameplayBlockedByDialogueOrStudyUI())
            {
                return false;
            }

            if (playerController != null && (playerController.IsMovementLocked || playerController.IsMountedVehicle))
            {
                return false;
            }

            // Pengecekan Udara: Karakter harus sedang tidak menginjak tanah (!isGrounded)
            bool isGrounded = false;
            if (playerController != null)
            {
                isGrounded = playerController.IsGrounded;
            }
            else
            {
                Vector3 checkPos = groundCheckPoint != null ? groundCheckPoint.position : transform.position;
                isGrounded = Physics.CheckSphere(checkPos, 0.25f, ~0, QueryTriggerInteraction.Ignore);
            }

            if (isGrounded)
            {
                if (showDebugLogs)
                {
                    Debug.Log($"<color=orange>[PlayerSlam]</color> Cannot slam on {gameObject.name}: character is currently GROUNDED.");
                }
                return false;
            }

            return true;
        }

        /// <summary>
        /// Initiates the Ground Slam if conditions are met.
        /// </summary>
        public void TrySlam()
        {
            if (!CanSlam()) return;

            ExecuteSlam();
        }

        /// <summary>
        /// Executes the Ground Slam sequence.
        /// </summary>
        public void ExecuteSlam()
        {
            if (slamCoroutine != null)
            {
                StopCoroutine(slamCoroutine);
            }

            slamCoroutine = StartCoroutine(SlamRoutine());
        }

        private IEnumerator SlamRoutine()
        {
            if (showDebugLogs)
            {
                Debug.Log($"<color=green>[PlayerSlam]</color> Ground Slam initiated on <b>{gameObject.name}</b>!");
            }

            // --- 1. PREPARATION & LOCK ---
            if (playerController != null)
            {
                playerController.IsMovementLocked = true;
            }

            originalUseGravity = rb.useGravity;
            rb.useGravity = false;

            // --- 2. HANG TIME (Jeda di Udara) ---
            currentState = SlamState.Hanging;

            // Nol-kan kecepatan (X, Y, Z) agar karakter tertahan di udara sejenak
            SetLinearVelocity(Vector3.zero);

            // Trigger Slam Animation
            if (animator != null)
            {
                animator.SetTrigger(slamTriggerParam);
                if (hasIsGroundedBool) animator.SetBool(isGroundedBoolHash, false);
                if (hasLowercaseGroundedBool) animator.SetBool("isGrounded", false);
                if (hasIsSlammingBool) animator.SetBool(isSlammingBoolHash, true);
            }

            PlaySound(hangSound);
            float slamScale = GetSlamSizeScale();
            VFXManager.Play(VFXId.SlamHangFlash, transform.position + Vector3.up * 0.7f * slamScale, Vector3.up, slamScale);
            var squash = GetComponent<JuiceSquashStretch>();
            squash?.Pulse(new Vector3(0.78f, 1.32f, 0.78f), 260f, 15f);
            if (playerController != null)
            {
                GameFeelManager.TriggerRumble(playerController.Type, 0.14f, 0.24f, 0.08f);
            }

            float hangTimer = 0f;
            while (hangTimer < hangDuration)
            {
                hangTimer += Time.deltaTime;
                // Keep motionless during hang time
                SetLinearVelocity(Vector3.zero);
                yield return null;
            }

            // --- 3. DESCENT (Meluncur ke Bawah) ---
            currentState = SlamState.Descending;

            if (descentParticles != null)
            {
                descentParticles.Play();
            }
            if (_activeDescentTrail != null) VFXManager.StopAndRelease(_activeDescentTrail);
            _activeDescentTrail = VFXManager.AttachLoop(VFXId.SlamDescentTrail, transform, Vector3.up * 0.55f, slamScale);

            // Wait until impact occurs (handled in FixedUpdate / HandleDescentPhysics / OnCollisionEnter)
            while (currentState == SlamState.Descending)
            {
                yield return null;
            }

            // Descent ended. Impact handling and hold pose recovery are handled in TriggerImpact() / SlamRecoveryRoutine()
            slamCoroutine = null;
        }

        /// <summary>
        /// Applies high downward velocity and checks for ground contact during descent.
        /// </summary>
        private void HandleDescentPhysics()
        {
            // Dorong karakter lurus ke bawah dengan kecepatan tinggi, abaikan input X/Z
            SetLinearVelocity(new Vector3(0f, -slamDescentSpeed, 0f));

            // Periksa apakah menyentuh tanah
            bool touchedGround = false;

            if (playerController != null && playerController.IsGrounded)
            {
                touchedGround = true;
            }
            else
            {
                Vector3 checkPos = groundCheckPoint != null ? groundCheckPoint.position : transform.position;
                float checkRadius = (playerController != null) ? playerController.groundDistance : 0.25f;
                LayerMask mask = (playerController != null && playerController.groundMask.value != 0) 
                    ? playerController.groundMask 
                    : ~0;

                Collider[] colliders = Physics.OverlapSphere(checkPos, checkRadius + 0.1f, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < colliders.Length; i++)
                {
                    if (colliders[i].transform != transform && !colliders[i].transform.IsChildOf(transform))
                    {
                        touchedGround = true;
                        break;
                    }
                }
            }

            if (touchedGround)
            {
                TriggerImpact();
            }
        }

        /// <summary>
        /// Triggered on ground collision when descending.
        /// </summary>
        private void OnCollisionEnter(Collision collision)
        {
            if (currentState == SlamState.Descending)
            {
                // Verify contact is beneath character
                for (int i = 0; i < collision.contactCount; i++)
                {
                    if (collision.GetContact(i).normal.y > 0.4f)
                    {
                        TriggerImpact();
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Handles the impact event: stops motion, triggers VFX/SFX, detects puzzle buttons, and sets up stun.
        /// </summary>
        private void TriggerImpact()
        {
            if (currentState != SlamState.Descending) return;

            currentState = SlamState.Stunned;

            // Restore gravity and zero out velocity
            rb.useGravity = originalUseGravity;
            SetLinearVelocity(Vector3.zero);

            if (playerController != null)
            {
                playerController.isGrounded = true;
                playerController.ResetJumps();
            }

            if (descentParticles != null)
            {
                descentParticles.Stop();
            }
            if (_activeDescentTrail != null)
            {
                VFXManager.StopAndRelease(_activeDescentTrail);
                _activeDescentTrail = null;
            }

            if (impactParticles != null)
            {
                impactParticles.Play();
            }

            PlaySound(impactSound);

            Vector3 feetPos = groundCheckPoint != null ? groundCheckPoint.position : transform.position;
            float slamScale = GetSlamSizeScale();
            bool isLarge = slamScale >= 1.25f;
            PlayerType? pType = playerController != null ? playerController.Type : (PlayerType?)null;

            VFXManager.Play(VFXId.SlamImpact, feetPos + Vector3.up * 0.04f, Vector3.up, slamScale);
            GetComponent<JuiceSquashStretch>()?.PulseLand(isLarge ? 1.0f : 0.85f);
            GameFeelManager.TriggerHitStop(isLarge ? 0.056f : 0.042f, 0.05f);
            GameFeelManager.AddCameraTrauma(isLarge ? 0.54f : 0.36f, feetPos, 28f, null);
            GameFeelManager.AddCameraFovPunch(isLarge ? 3.5f : 2.0f, pType);
            GameFeelManager.TriggerRumble(pType, isLarge ? 0.72f : 0.45f, isLarge ? 0.85f : 0.58f, isLarge ? 0.20f : 0.14f);

            var lib = AudioManager.Library;
            if (lib != null && lib.vfxSlamSubImpact != null)
            {
                lib.vfxSlamSubImpact.PlayAt(feetPos, isLarge ? 1.0f : 0.82f, isLarge ? 0.88f : 1.0f);
            }
            if (isLarge && AudioManager.Instance != null)
            {
                AudioManager.Instance.DuckMusic(-4.5f, 0.18f, 0.35f);
            }

            if (animator != null)
            {
                if (syncAnimationToImpact)
                {
                    animator.speed = 1f;
                    AnimatorStateInfo st = animator.GetCurrentAnimatorStateInfo(0);
                    if (!st.IsName(slamStateName) || st.normalizedTime < impactNormalizedTime)
                    {
                        float clipLen = (st.IsName(slamStateName) && st.length > 0.05f) ? st.length : 1.68f;
                        animator.CrossFadeInFixedTime(slamStateName, 0.04f, 0, impactNormalizedTime * clipLen);
                    }
                }

                // Update grounded parameter di Animator saat membentur tanah
                if (hasIsGroundedBool) animator.SetBool(isGroundedBoolHash, true);
                if (hasLowercaseGroundedBool) animator.SetBool("isGrounded", true);
                if (hasSlamImpactTrigger) animator.SetTrigger(slamImpactTriggerHash);
            }

            // Deteksi Tombol Puzzle (SlamButton)
            DetectSlamButtons();

            // Mulai Coroutine pemulihan / hold pose tepat saat karakter menyentuh tanah
            if (recoveryCoroutine != null)
            {
                StopCoroutine(recoveryCoroutine);
            }
            recoveryCoroutine = StartCoroutine(SlamRecoveryRoutine());
        }

        /// <summary>
        /// Coroutine yang terpicu tepat saat karakter menyentuh tanah.
        /// Memberikan jeda waktu tunggu (slamRecoveryTime = 0.4f) untuk menahan karakter pada pose frame terakhir.
        /// Selama jeda ini tidak ada transisi ke Idle (Animator tertahan di state slam).
        /// Setelah jeda waktu tunggu selesai, barulah memanggil anim.SetTrigger("EndSlam") untuk kembali ke state Idle.
        /// </summary>
        private IEnumerator SlamRecoveryRoutine()
        {
            if (showDebugLogs)
            {
                Debug.Log($"<color=yellow>[PlayerSlam]</color> Holding slam impact pose for {slamRecoveryTime}s on {gameObject.name}.");
            }

            // 1. Tahan karakter pada pose frame terakhir selama slamRecoveryTime (0.4 detik)
            yield return new WaitForSeconds(slamRecoveryTime);

            // 2. Setelah jeda selesai, barulah panggil trigger EndSlam untuk melakukan transisi ke Idle
            if (animator != null)
            {
                animator.SetTrigger(endSlamTriggerParam);
                if (hasIsSlammingBool) animator.SetBool(isSlammingBoolHash, false);
            }

            // 3. Kembalikan kontrol pemain & reset state
            currentState = SlamState.Idle;

            if (playerController != null)
            {
                playerController.IsMovementLocked = false;
            }

            recoveryCoroutine = null;

            if (showDebugLogs)
            {
                Debug.Log($"<color=green>[PlayerSlam]</color> Slam hold pose complete ({slamRecoveryTime}s). Control restored to <b>{gameObject.name}</b>.");
            }
        }

        /// <summary>
        /// Performs Physics.OverlapSphere at player's feet to search for objects with tag SlamButton or SlamButton component.
        /// If found, calls OnSlammed() on each detected button.
        /// </summary>
        public void DetectSlamButtons()
        {
            Vector3 feetPos = groundCheckPoint != null ? groundCheckPoint.position : transform.position;

            Collider[] hits = Physics.OverlapSphere(feetPos, impactRadius, buttonLayer, QueryTriggerInteraction.Collide);

            if (showDebugLogs)
            {
                Debug.Log($"<color=cyan>[PlayerSlam]</color> Impact detection at {feetPos} (Radius: {impactRadius}). Colliders detected: {hits.Length}");
            }

            int buttonsTriggered = 0;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

                bool isButtonTag = !string.IsNullOrEmpty(buttonTag) && col.CompareTag(buttonTag);
                SlamButton button = col.GetComponent<SlamButton>() ?? col.GetComponentInParent<SlamButton>();
                var pressureBtn = col.GetComponent<Chapter1.RiverCrossing.PressureButton>() ?? col.GetComponentInParent<Chapter1.RiverCrossing.PressureButton>();
                var factoryBtn = col.GetComponent<Chapter3.Factory.FactoryPressureButton>() ?? col.GetComponentInParent<Chapter3.Factory.FactoryPressureButton>();
                var shapeBtn = col.GetComponent<Chapter3.CapsuleRide.ShapePressureButton>() ?? col.GetComponentInParent<Chapter3.CapsuleRide.ShapePressureButton>();

                if (isButtonTag || button != null || pressureBtn != null || factoryBtn != null || shapeBtn != null)
                {
                    if (button != null)
                    {
                        button.OnSlammed();
                        buttonsTriggered++;
                        if (showDebugLogs)
                        {
                            Debug.Log($"<color=green>[PlayerSlam]</color> <b>{button.gameObject.name}</b> successfully SLAMMED!");
                        }
                    }
                    else if (factoryBtn != null)
                    {
                        factoryBtn.OnSlammed();
                        buttonsTriggered++;
                        if (showDebugLogs)
                        {
                            Debug.Log($"<color=green>[PlayerSlam]</color> FactoryPressureButton <b>{factoryBtn.gameObject.name}</b> successfully SLAMMED!");
                        }
                    }
                    else if (pressureBtn != null)
                    {
                        pressureBtn.OnSlammed();
                        buttonsTriggered++;
                        if (showDebugLogs)
                        {
                            Debug.Log($"<color=green>[PlayerSlam]</color> PressureButton <b>{pressureBtn.gameObject.name}</b> successfully SLAMMED!");
                        }
                    }
                    else if (shapeBtn != null)
                    {
                        shapeBtn.OnSlammed();
                        buttonsTriggered++;
                        if (showDebugLogs)
                        {
                            Debug.Log($"<color=green>[PlayerSlam]</color> ShapePressureButton <b>{shapeBtn.gameObject.name}</b> successfully SLAMMED!");
                        }
                    }
                    else
                    {
                        // Object had SlamButton tag but no script, notify in console
                        Debug.LogWarning($"[PlayerSlam] Object '{col.gameObject.name}' has tag '{buttonTag}' but is missing the SlamButton script!");
                    }
                }
            }

            if (buttonsTriggered == 0 && showDebugLogs)
            {
                Debug.Log("<color=grey>[PlayerSlam]</color> No SlamButton detected within impact radius.");
            }
        }

        /// <summary>
        /// Cancels any active slam sequence and safely resets physics and movement locks.
        /// </summary>
        public void CancelSlam()
        {
            if (slamCoroutine != null)
            {
                StopCoroutine(slamCoroutine);
                slamCoroutine = null;
            }

            if (recoveryCoroutine != null)
            {
                StopCoroutine(recoveryCoroutine);
                recoveryCoroutine = null;
            }

            if (currentState != SlamState.Idle)
            {
                currentState = SlamState.Idle;
                rb.useGravity = originalUseGravity;

                if (playerController != null)
                {
                    playerController.IsMovementLocked = false;
                }

                if (animator != null)
                {
                    animator.speed = 1f;
                    animator.SetTrigger(endSlamTriggerParam);
                    if (hasIsSlammingBool) animator.SetBool(isSlammingBoolHash, false);
                    if (hasIsGroundedBool) animator.SetBool(isGroundedBoolHash, true);
                    if (hasLowercaseGroundedBool) animator.SetBool("isGrounded", true);
                }

                if (descentParticles != null)
                {
                    descentParticles.Stop();
                }
            }
            if (_activeDescentTrail != null)
            {
                VFXManager.StopAndRelease(_activeDescentTrail);
                _activeDescentTrail = null;
            }
        }

        private float GetSlamSizeScale()
        {
            var poly = playerController as PolyController;
            if (poly != null)
            {
                switch (poly.CurrentSizeState)
                {
                    case PolySizeState.Large: return 1.45f;
                    case PolySizeState.Small: return 0.70f;
                }
            }
            return 1.0f;
        }

        #endregion

        #region Velocity Helpers

        private void SetLinearVelocity(Vector3 velocity)
        {
            if (playerController != null)
            {
                playerController.SetLinearVelocity(velocity);
            }
            else
            {
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = velocity;
#else
                rb.velocity = velocity;
#endif
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            if (!drawGizmos) return;

            Vector3 feetPos = groundCheckPoint != null ? groundCheckPoint.position : transform.position;

            Gizmos.color = new Color(1f, 0.4f, 0f, 0.5f);
            Gizmos.DrawWireSphere(feetPos, impactRadius);
        }

        #endregion
    }
}
