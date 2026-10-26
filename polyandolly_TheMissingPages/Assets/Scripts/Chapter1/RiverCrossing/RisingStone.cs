using UnityEngine;

namespace Chapter1.RiverCrossing
{
    /// <summary>
    /// Logika batu pijakan yang bergerak naik (muncul dari air) saat tombol ditekan,
    /// dan tenggelam kembali saat tombol dilepaskan.
    /// </summary>
    public class RisingStone : MonoBehaviour
    {
        [Header("Movement Configuration")]
        [Tooltip("Jarak tenggelam di bawah air relatif terhadap posisi awal batu.")]
        [SerializeField] private Vector3 submergedOffset = new Vector3(0f, -3f, 0f);

        [Tooltip("Kecepatan naik/turun batu.")]
        [SerializeField] private float moveSpeed = 3.5f;

        [Tooltip("Gunakan SmoothDamp untuk gerakan yang lebih alami.")]
        [SerializeField] private bool useSmoothDamp = true;

        [SerializeField] private float smoothTime = 0.3f;

        public bool IsRaised { get; private set; }

        private Vector3 _raisedWorldPos;
        private Vector3 _submergedWorldPos;
        private Vector3 _velocity;

        private void Awake()
        {
            _raisedWorldPos = transform.position;
            _submergedWorldPos = _raisedWorldPos + submergedOffset;

            // Mulai dalam kondisi tenggelam
            transform.position = _submergedWorldPos;
            IsRaised = false;
        }

        private void Update()
        {
            Vector3 targetPos = IsRaised ? _raisedWorldPos : _submergedWorldPos;

            if (useSmoothDamp)
            {
                transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref _velocity, smoothTime, moveSpeed);
            }
            else
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
            }
        }

        /// <summary>
        /// Mengubah status batu apakah naik ke permukaan atau tenggelam ke dalam air.
        /// </summary>
        public void SetRaised(bool raised)
        {
            IsRaised = raised;
        }

        /// <summary>
        /// Langsung menempatkan batu ke posisi naik tanpa animasi/interpolasi (untuk pemulihan checkpoint).
        /// </summary>
        public void SnapToRaisedImmediately()
        {
            IsRaised = true;
            transform.position = _raisedWorldPos;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = Application.isPlaying ? _raisedWorldPos : transform.position;
            Vector3 target = origin + submergedOffset;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(origin, target);
            Gizmos.DrawWireCube(target, transform.lossyScale);
        }
    }
}
