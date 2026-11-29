using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Audio;
using PolyAndOlly.VFX;

namespace Chapter1.Common
{
    /// <summary>
    /// Titik Checkpoint di dalam level/chapter.
    /// Mendukung posisi spawn terpisah untuk Co-op (Player 1 & Player 2).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [Header("Checkpoint Settings")]
        [Tooltip("Nomor urut checkpoint dalam chapter (misal: 0 = awal, 1 = setelah sungai, 2 = setelah jembatan).")]
        [SerializeField] private int checkpointIndex = 0;

        [Header("Spawn Transforms")]
        [Tooltip("Titik spawn untuk Player 1 (defaults ke transform ini).")]
        [SerializeField] private Transform spawnPointP1;

        [Tooltip("Titik spawn untuk Player 2 (opsional, jika tidak diset maka menggunakan spawnPointP1).")]
        [SerializeField] private Transform spawnPointP2;

        [Header("Visual & Audio Feedback")]
        [Tooltip("Objek visual/lampu/efek saat checkpoint aktif.")]
        [SerializeField] private GameObject activeIndicator;

        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip activateSound;

        [Header("Events")]
        public UnityEvent<Checkpoint> OnCheckpointActivated;

        public int CheckpointIndex => checkpointIndex;
        public bool IsActive { get; private set; }

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            if (spawnPointP1 == null)
            {
                spawnPointP1 = transform;
            }

            if (spawnPointP2 == null)
            {
                spawnPointP2 = spawnPointP1;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            UpdateVisuals();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsActive) return;

            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                ActivateCheckpoint();
            }
        }

        public void ActivateCheckpoint()
        {
            if (IsActive) return;

            IsActive = true;
            UpdateVisuals();

            if (audioSource != null && activateSound != null)
            {
                audioSource.PlayOneShot(activateSound);
            }
            if (Application.isPlaying)
            {
                VFXManager.Play(VFXId.CheckpointConfetti, transform.position + Vector3.up * 0.4f, Vector3.up, 1.0f);
                AudioManager.Library?.vfxConfettiPopper?.PlayAt(transform.position, 0.85f);
                GameFeelManager.TriggerRumble(null, 0.18f, 0.34f, 0.12f);
            }

            if (CheckpointManager.Instance != null)
            {
                CheckpointManager.Instance.SetCurrentCheckpoint(this);
            }

            OnCheckpointActivated?.Invoke(this);
            Debug.Log($"[Checkpoint] Checkpoint #{checkpointIndex} ({gameObject.name}) diaktifkan!");
        }

        public void DeactivateVisuals()
        {
            IsActive = false;
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (activeIndicator != null)
            {
                activeIndicator.SetActive(IsActive);
            }
        }

        public Vector3 GetSpawnPosition(int playerNumber = 1)
        {
            if (playerNumber == 2 && spawnPointP2 != null)
            {
                return spawnPointP2.position;
            }
            return spawnPointP1 != null ? spawnPointP1.position : transform.position;
        }

        public Quaternion GetSpawnRotation(int playerNumber = 1)
        {
            if (playerNumber == 2 && spawnPointP2 != null)
            {
                return spawnPointP2.rotation;
            }
            return spawnPointP1 != null ? spawnPointP1.rotation : transform.rotation;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsActive ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.7f);

            if (spawnPointP1 != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawSphere(spawnPointP1.position, 0.25f);
            }
            if (spawnPointP2 != null && spawnPointP2 != spawnPointP1)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawSphere(spawnPointP2.position, 0.25f);
            }
        }
    }
}
