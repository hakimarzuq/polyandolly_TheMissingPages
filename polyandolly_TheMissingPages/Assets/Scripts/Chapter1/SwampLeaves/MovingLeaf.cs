using System.Collections;
using UnityEngine;

namespace Chapter1.SwampLeaves
{
    public enum MovementAxis
    {
        X,
        Y,
        Z
    }

    /// <summary>
    /// Daun rawa yang bergerak bolak-balik pada sumbu tertentu (X atau Z).
    /// Mendukung sticky platforming agar pemain yang berdiri di atas daun ikut terbawa bergerak.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class MovingLeaf : MonoBehaviour
    {
        [Header("Movement Settings")]
        [Tooltip("Sumbu pergerakan daun (X = kiri-kanan, Z = maju-mundur).")]
        [SerializeField] private MovementAxis movementAxis = MovementAxis.Z;

        [Tooltip("Jarak tempuh bolak-balik dari titik awal.")]
        [SerializeField] private float moveDistance = 4f;

        [Tooltip("Kecepatan pergerakan.")]
        [SerializeField] private float speed = 2.5f;

        [Tooltip("Waktu jeda (detik) saat mencapai ujung lintasan sebelum berbalik arah.")]
        [SerializeField] private float pauseAtEnds = 0.5f;

        [Tooltip("Arah mulai bergerak (1 = positif, -1 = negatif).")]
        [SerializeField] private float startDirection = 1f;

        private Vector3 _startPosition;
        private Vector3 _endPosition;
        private Vector3 _targetPosition;
        private bool _isPausing;

        private void Awake()
        {
            _startPosition = transform.position;

            Vector3 directionVector = Vector3.zero;
            switch (movementAxis)
            {
                case MovementAxis.X:
                    directionVector = Vector3.right * moveDistance * startDirection;
                    break;
                case MovementAxis.Y:
                    directionVector = Vector3.up * moveDistance * startDirection;
                    break;
                case MovementAxis.Z:
                    directionVector = Vector3.forward * moveDistance * startDirection;
                    break;
            }

            _endPosition = _startPosition + directionVector;
            _targetPosition = _endPosition;
        }

        private void Update()
        {
            if (_isPausing) return;

            transform.position = Vector3.MoveTowards(transform.position, _targetPosition, speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, _targetPosition) < 0.001f)
            {
                StartCoroutine(PauseAndReverseRoutine());
            }
        }

        private IEnumerator PauseAndReverseRoutine()
        {
            _isPausing = true;

            if (pauseAtEnds > 0f)
            {
                yield return new WaitForSeconds(pauseAtEnds);
            }

            // Ganti target ke ujung yang berlawanan
            _targetPosition = (_targetPosition == _endPosition) ? _startPosition : _endPosition;
            _isPausing = false;
        }

        // --- STICKY PLATFORM LOGIC ---
        private void OnCollisionEnter(Collision collision)
        {
            if (IsPlayer(collision.gameObject))
            {
                // Pastikan player mendarat di atas permukaan daun
                if (collision.contacts.Length > 0 && collision.contacts[0].normal.y < -0.5f)
                {
                    collision.transform.SetParent(transform, true);
                }
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (IsPlayer(collision.gameObject))
            {
                if (collision.transform.parent == transform)
                {
                    collision.transform.SetParent(null, true);
                }
            }
        }

        private bool IsPlayer(GameObject obj)
        {
            return obj.CompareTag("Player") || obj.transform.root.CompareTag("Player");
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 start = Application.isPlaying ? _startPosition : transform.position;
            Vector3 dir = Vector3.zero;

            switch (movementAxis)
            {
                case MovementAxis.X: dir = Vector3.right * moveDistance * startDirection; break;
                case MovementAxis.Y: dir = Vector3.up * moveDistance * startDirection; break;
                case MovementAxis.Z: dir = Vector3.forward * moveDistance * startDirection; break;
            }

            Vector3 end = start + dir;

            Gizmos.color = Color.green;
            Gizmos.DrawLine(start, end);
            Gizmos.DrawWireSphere(start, 0.3f);
            Gizmos.DrawWireSphere(end, 0.3f);
        }
    }
}
