using UnityEngine;
using UnityEngine.Events;

namespace Chapter1.Common
{
    /// <summary>
    /// Checkpoint simpel dan modular.
    /// Cukup pasang script ini ke GameObject yang memiliki BoxCollider (isTrigger = true),
    /// lalu drag Transform Spawn Point A1 (P1) dan B1 (P2) ke kolom di Inspector.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SimpleCheckpoint : MonoBehaviour
    {
        [Header("Spawn Points (Drag Transform ke sini)")]
        [Tooltip("Titik spawn untuk Player 1 (A1).")]
        [SerializeField] private Transform spawnPointPlayer1;

        [Tooltip("Titik spawn untuk Player 2 (B1).")]
        [SerializeField] private Transform spawnPointPlayer2;

        [Header("Settings")]
        [Tooltip("Nomor urut checkpoint dalam level (0 = Start, 1 = River, 2 = Bridge, 3 = Swamp).")]
        [SerializeField] private int checkpointIndex = 0;

        [Tooltip("Aktifkan checkpoint ini sebagai default saat game baru mulai.")]
        [SerializeField] private bool isInitialCheckpoint = false;

        [Header("Events")]
        public UnityEvent OnCheckpointActivated;

        public int CheckpointIndex => checkpointIndex;
        public bool IsActive => PlayerRespawnSystem.ActiveCheckpoint == this;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            if (spawnPointPlayer1 == null)
            {
                spawnPointPlayer1 = transform;
            }

            if (spawnPointPlayer2 == null)
            {
                spawnPointPlayer2 = spawnPointPlayer1;
            }

            if (isInitialCheckpoint)
            {
                PlayerRespawnSystem.SetActiveCheckpoint(this);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                Activate();
            }
        }

        public void Activate()
        {
            if (IsActive) return;

            PlayerRespawnSystem.SetActiveCheckpoint(this);

            // Automatically persist progression to disk
            string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "SC_Chapter1";
            PolyAndOlly.Core.SaveService.SaveCheckpoint(sceneName, checkpointIndex);

            OnCheckpointActivated?.Invoke();
            Debug.Log($"[SimpleCheckpoint] Checkpoint #{checkpointIndex} aktif & tersimpan: '{gameObject.name}'");
        }

        public Vector3 GetSpawnPosition(int playerNumber = 1)
        {
            if (playerNumber == 2 && spawnPointPlayer2 != null)
            {
                return spawnPointPlayer2.position;
            }
            return spawnPointPlayer1 != null ? spawnPointPlayer1.position : transform.position;
        }

        public Quaternion GetSpawnRotation(int playerNumber = 1)
        {
            if (playerNumber == 2 && spawnPointPlayer2 != null)
            {
                return spawnPointPlayer2.rotation;
            }
            return spawnPointPlayer1 != null ? spawnPointPlayer1.rotation : transform.rotation;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsActive ? Color.green : new Color(1f, 0.92f, 0.016f, 0.6f);
            Gizmos.DrawWireCube(transform.position, transform.lossyScale);

            if (spawnPointPlayer1 != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawSphere(spawnPointPlayer1.position, 0.3f);
            }

            if (spawnPointPlayer2 != null && spawnPointPlayer2 != spawnPointPlayer1)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawSphere(spawnPointPlayer2.position, 0.3f);
            }
        }
    }
}
