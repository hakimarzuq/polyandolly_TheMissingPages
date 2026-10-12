using UnityEngine;
using UnityEngine.Events;

namespace Chapter1.CliffClimbing
{
    /// <summary>
    /// Slot cetakan untuk menyusun balok tanjakan segitiga di depan tebing.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RampSocket : MonoBehaviour
    {
        [Header("Socket Configuration")]
        [Tooltip("Jenis balok yang cocok untuk slot ini.")]
        [SerializeField] private BuildableBlockType expectedBlockType;

        [Tooltip("Titik penempatan tepat (defaults ke transform ini).")]
        [SerializeField] private Transform snapPoint;

        [Header("Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapSound;

        [Header("Events")]
        public UnityEvent<RampSocket> OnSocketFilled;

        public BuildableBlockType ExpectedBlockType => expectedBlockType;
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

            BuildableBlock block = other.GetComponent<BuildableBlock>();
            if (block == null)
            {
                block = other.GetComponentInParent<BuildableBlock>();
            }

            if (block != null && !block.IsSnapped && block.BlockType == expectedBlockType)
            {
                FillSocket(block);
            }
        }

        private void FillSocket(BuildableBlock block)
        {
            IsFilled = true;

            block.SnapToSocket(snapPoint, () =>
            {
                if (audioSource != null && snapSound != null)
                {
                    audioSource.PlayOneShot(snapSound);
                }
                OnSocketFilled?.Invoke(this);
            });
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsFilled ? Color.green : Color.yellow;
            Vector3 pos = snapPoint != null ? snapPoint.position : transform.position;
            Gizmos.DrawWireCube(pos, Vector3.one * 0.8f);
        }
    }
}
