using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;

namespace Chapter1.BridgePatching
{
    /// <summary>
    /// Slot / lubang pada jembatan yang menunggu batu geometri yang sesuai.
    /// Ketika batu yang cocok masuk ke trigger area, batu tersebut akan di-snap secara otomatis.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BridgeSocket : MonoBehaviour
    {
        [Header("Socket Configuration")]
        [Tooltip("Jenis bentuk geometri yang harus dipasang ke lubang ini.")]
        [SerializeField] private GeometryShapeType expectedShape;

        [Tooltip("Titik penempatan tepat batu saat terpasang (defaults to transform ini).")]
        [SerializeField] private Transform snapPoint;

        [Header("Visual & Audio Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapSound;
        [SerializeField] private GameObject outlineHighlight;

        [Header("Events")]
        public UnityEvent<BridgeSocket> OnSocketFilled;

        public GeometryShapeType ExpectedShape => expectedShape;
        public bool IsFilled { get; private set; }

        private void Awake()
        {
            if (snapPoint == null)
            {
                snapPoint = transform;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsFilled) return;

            GeometricStone stone = other.GetComponent<GeometricStone>();
            if (stone == null)
            {
                stone = other.GetComponentInParent<GeometricStone>();
            }

            if (stone != null && !stone.IsSnapped && stone.ShapeType == expectedShape)
            {
                FillSocket(stone);
            }
        }

        private void FillSocket(GeometricStone stone)
        {
            IsFilled = true;

            if (outlineHighlight != null)
            {
                outlineHighlight.SetActive(false);
            }

            stone.SnapToSocket(snapPoint, () =>
            {
                PlaySnapSound();
                OnSocketFilled?.Invoke(this);
            });
        }

        private void PlaySnapSound()
        {
            if (audioSource != null && snapSound != null)
            {
                audioSource.PlayOneShot(snapSound);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsFilled ? Color.green : Color.yellow;
            Vector3 pos = snapPoint != null ? snapPoint.position : transform.position;
            Gizmos.DrawWireCube(pos, Vector3.one * 0.5f);
        }
    }
}
