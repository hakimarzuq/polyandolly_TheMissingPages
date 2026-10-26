using UnityEngine;
using UnityEngine.InputSystem;

namespace PolyAndOlly.Player
{
    public class OllyController : BasePlayerController
    {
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

        public static OllyController Instance { get; private set; }
        public static void ResetInstance() => Instance = null;
        public Rigidbody TargetedObject => targetedObject;
        public bool IsHoldingObject => isHoldingObject;

        public OllyTelekinesis TelekinesisModule => telekinesis;
        public override PlayerType Type => PlayerType.Olly;

        public OllyController()
        {
            playerType = PlayerType.Olly;
        }

        private void Reset()
        {
            playerType = PlayerType.Olly;
        }

        protected override void Awake()
        {
            Instance = this;
            playerType = PlayerType.Olly;
            base.Awake();

            if (telekinesis == null)
            {
                telekinesis = GetComponent<OllyTelekinesis>();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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
            Collider[] hits = Physics.OverlapSphere(transform.position, telekinesisRange, telekinesisLayer);
            foreach (var hit in hits)
            {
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
                        animator.SetBool("IsTelekinesisActive", true);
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
                animator.SetBool("IsTelekinesisActive", false);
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
