using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter1.Common
{
    /// <summary>
    /// Manajer Checkpoint dan Respawn dalam Chapter.
    /// Mendukung beberapa checkpoint per chapter dan respawn co-op.
    /// </summary>
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        [Header("Checkpoints Registry")]
        [Tooltip("Daftar seluruh checkpoint dalam chapter ini.")]
        [SerializeField] private List<Checkpoint> allCheckpoints = new List<Checkpoint>();

        [Tooltip("Checkpoint awal saat level pertama kali dimainkan.")]
        [SerializeField] private Checkpoint initialCheckpoint;

        [Header("Events")]
        public UnityEvent<Checkpoint> OnActiveCheckpointChanged;
        public UnityEvent<GameObject> OnPlayerRespawned;

        public Checkpoint CurrentCheckpoint { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (allCheckpoints.Count == 0)
            {
                allCheckpoints.AddRange(FindObjectsByType<Checkpoint>());
                allCheckpoints.Sort((a, b) => a.CheckpointIndex.CompareTo(b.CheckpointIndex));
            }

            if (initialCheckpoint == null && allCheckpoints.Count > 0)
            {
                initialCheckpoint = allCheckpoints[0];
            }

            if (initialCheckpoint != null)
            {
                SetCurrentCheckpoint(initialCheckpoint);
            }
        }

        public void SetCurrentCheckpoint(Checkpoint newCheckpoint)
        {
            if (newCheckpoint == null) return;

            // Jika checkpoint baru memiliki index lebih tinggi atau sama
            if (CurrentCheckpoint == null || newCheckpoint.CheckpointIndex >= CurrentCheckpoint.CheckpointIndex)
            {
                CurrentCheckpoint = newCheckpoint;

                foreach (var cp in allCheckpoints)
                {
                    if (cp != null && cp != newCheckpoint && cp.CheckpointIndex < newCheckpoint.CheckpointIndex)
                    {
                        cp.DeactivateVisuals();
                    }
                }

                OnActiveCheckpointChanged?.Invoke(CurrentCheckpoint);
            }
        }

        /// <summary>
        /// Me-respawn player ke checkpoint aktif saat ini.
        /// </summary>
        public void RespawnPlayer(GameObject playerObj, int playerNumber = 1)
        {
            if (playerObj == null) return;

            Vector3 spawnPos = transform.position;
            Quaternion spawnRot = transform.rotation;

            if (CurrentCheckpoint != null)
            {
                spawnPos = CurrentCheckpoint.GetSpawnPosition(playerNumber);
                spawnRot = CurrentCheckpoint.GetSpawnRotation(playerNumber);
            }

            var rb = playerObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // Jika menggunakan CharacterController, nonaktifkan sementara saat teleport
            var cc = playerObj.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
                playerObj.transform.position = spawnPos;
                playerObj.transform.rotation = spawnRot;
                cc.enabled = true;
            }
            else
            {
                playerObj.transform.position = spawnPos;
                playerObj.transform.rotation = spawnRot;
            }

            Debug.Log($"[CheckpointManager] Player '{playerObj.name}' di-respawn ke checkpoint: {(CurrentCheckpoint != null ? CurrentCheckpoint.name : "Default")}");
            OnPlayerRespawned?.Invoke(playerObj);
        }
    }
}
