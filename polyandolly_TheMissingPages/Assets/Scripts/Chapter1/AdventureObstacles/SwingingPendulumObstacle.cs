using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Rintangan pendulum berayun harmonik bergaya Biped 2 (Obstacle_SwingingPendulum).
    /// Mengayunkan bilah palu/kapak di sepanjang sumbu lokal dan mendorong karakter yang tersenggol.
    /// </summary>
    public class SwingingPendulumObstacle : MonoBehaviour
    {
        [Header("Swing Motion")]
        [Tooltip("Transform lengan ayun yang berotasi dari titik poros atas.")]
        [SerializeField] private Transform pivotArm;
        [Tooltip("Sudut maksimal ayunan (derajat).")]
        [SerializeField] private float maxAngle = 30f;
        [Tooltip("Kecepatan sudut ayunan (rad/s).")]
        [SerializeField] private float swingSpeed = 2.15f;
        [Tooltip("Offset fase (radian) agar beberapa pendulum dapat berayun selang-seling.")]
        [SerializeField] private float phaseOffset = 0f;
        [Tooltip("Sumbu rotasi lokal (default: Z untuk ayunan melintang kiri-kanan).")]
        [SerializeField] private Vector3 localSwingAxis = Vector3.forward;

        [Header("Knockback Settings")]
        [Tooltip("Kekuatan dorongan samping saat bilah menyenggol pemain.")]
        [SerializeField] private float knockbackImpulse = 13.5f;
        [Tooltip("Dorongan ke atas sedikit saat terkena pukul.")]
        [SerializeField] private float upwardLift = 4.5f;
        [SerializeField] private float hitCooldown = 0.45f;

        private Quaternion _initialPivotRot = Quaternion.identity;
        private float _lastAngle = 0f;
        private float _angularVelocitySign = 1f;
        private float _lastHitTime = -10f;

        public Transform PivotArm
        {
            get => pivotArm;
            set
            {
                pivotArm = value;
                if (pivotArm != null) _initialPivotRot = pivotArm.localRotation;
            }
        }

        public float MaxAngle { get => maxAngle; set => maxAngle = value; }
        public float SwingSpeed { get => swingSpeed; set => swingSpeed = value; }
        public float PhaseOffset { get => phaseOffset; set => phaseOffset = value; }

        private void Awake()
        {
            if (pivotArm == null)
            {
                pivotArm = transform.Find("PivotArm") ?? transform;
            }
            if (pivotArm != null)
            {
                _initialPivotRot = pivotArm.localRotation;
            }
        }

        private void FixedUpdate()
        {
            if (pivotArm == null) return;

            float angle = maxAngle * Mathf.Sin((Time.fixedTime * swingSpeed) + phaseOffset);
            float delta = angle - _lastAngle;
            if (Application.isPlaying && ((_lastAngle <= 0f && angle > 0f) || (_lastAngle >= 0f && angle < 0f)))
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch1PendulumWhoosh?.PlayAt(pivotArm.position, 0.72f);
            }
            if (Mathf.Abs(delta) > 0.0001f)
            {
                _angularVelocitySign = Mathf.Sign(delta);
            }
            _lastAngle = angle;

            pivotArm.localRotation = _initialPivotRot * Quaternion.AngleAxis(angle, localSwingAxis.normalized);
        }

        public void HandleBobImpact(Collider hitCollider, Vector3 hitPoint)
        {
            if (Time.time - _lastHitTime < hitCooldown) return;
            if (hitCollider == null) return;

            var player = hitCollider.GetComponent<BasePlayerController>() ?? hitCollider.GetComponentInParent<BasePlayerController>();
            if (player == null) return;

            Rigidbody rb = player.RigidbodyComponent ?? player.GetComponent<Rigidbody>();
            if (rb == null) return;

            _lastHitTime = Time.time;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch1PendulumBonk?.PlayAt(hitPoint, 0.95f);
            }

            // Arah dorongan dominan mengikuti arah ayunan bilah di ruang dunia
            Vector3 swingDir = transform.TransformDirection(Vector3.Cross(localSwingAxis.normalized, Vector3.down)).normalized;
            swingDir *= _angularVelocitySign;

            Vector3 awayFromHit = (player.transform.position - hitPoint);
            awayFromHit.y = 0f;
            if (awayFromHit.sqrMagnitude > 0.01f)
            {
                swingDir = (swingDir * 0.7f + awayFromHit.normalized * 0.3f).normalized;
            }

            Vector3 velocity = swingDir * knockbackImpulse + Vector3.up * upwardLift;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = velocity;
#else
            rb.velocity = velocity;
#endif
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.contactCount == 0) return;
            HandleBobImpact(collision.collider, collision.GetContact(0).point);
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleBobImpact(other, transform.position);
        }
    }
}
