using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using Chapter1.RiverCrossing;
using Chapter1.BridgePatching;

namespace Chapter1.Common
{
    /// <summary>
    /// Automatically restores checkpoint progression and completed puzzles
    /// when loading SC_Chapter1 via Continue or resuming from a checkpoint.
    /// Checkpoint progression matrix:
    ///  0 (Start)      : All puzzles start fresh.
    ///  1 (AfterRiver) : River stones raised & walkable.
    ///  2 (AfterBridge): River stones raised + Bridge patched and walkable.
    ///  3 (AfterSwamp) : River stones raised + Bridge patched. Cliff ramp starts fresh.
    /// </summary>
    public class ProgressRestorer : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("If true, automatically checks SaveService and restores progression on Start().")]
        [SerializeField] private bool autoRestoreOnStart = true;

        [Header("Debug / Cheats")]
        [SerializeField] private int forceCheckpointForTesting = -1;

        private void Start()
        {
            if (autoRestoreOnStart)
            {
                StartCoroutine(RestoreProgressionRoutine());
            }
        }

        public IEnumerator RestoreProgressionRoutine()
        {
            // Wait 1 frame for character spawns and controller initializations to complete
            yield return null;

            int targetIndex = -1;

            if (forceCheckpointForTesting >= 0)
            {
                targetIndex = forceCheckpointForTesting;
            }
            else if (SaveService.HasSave())
            {
                var save = SaveService.Load();
                if (save != null && string.Equals(save.chapterScene, SceneManager.GetActiveScene().name, System.StringComparison.OrdinalIgnoreCase))
                {
                    targetIndex = save.checkpointIndex;
                }
            }

            if (targetIndex <= 0)
            {
                Debug.Log("[ProgressRestorer] Starting Chapter 1 from beginning (Checkpoint #0). No puzzle restoration needed.");
                yield break;
            }

            Debug.Log($"<color=cyan>[ProgressRestorer]</color> Resuming Chapter 1 from Checkpoint #{targetIndex}...");

            // 1. Locate all SimpleCheckpoints in scene
            var allCheckpoints = Object.FindObjectsByType<SimpleCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            SimpleCheckpoint targetCheckpoint = null;

            for (int i = 0; i < allCheckpoints.Length; i++)
            {
                if (allCheckpoints[i].CheckpointIndex == targetIndex)
                {
                    targetCheckpoint = allCheckpoints[i];
                    break;
                }
            }

            // 2. Teleport Players to Checkpoint Spawn Points
            if (targetCheckpoint != null)
            {
                PlayerRespawnSystem.SetActiveCheckpoint(targetCheckpoint);

                var poly = Object.FindAnyObjectByType<PolyController>();
                var olly = Object.FindAnyObjectByType<OllyController>();

                if (poly != null)
                {
                    PlayerRespawnSystem.TeleportCharacter(poly.gameObject, targetCheckpoint.GetSpawnPosition(1), targetCheckpoint.GetSpawnRotation(1));
                }
                if (olly != null)
                {
                    PlayerRespawnSystem.TeleportCharacter(olly.gameObject, targetCheckpoint.GetSpawnPosition(2), targetCheckpoint.GetSpawnRotation(2));
                }

                // Tunggu 1 fixed update agar PhysX mengunci posisi baru
                yield return new WaitForFixedUpdate();

                // Pastikan kamera dan transform terkunci sempurna
                if (poly != null) PlayerRespawnSystem.SnapCamerasTracking(poly.transform);
                if (olly != null) PlayerRespawnSystem.SnapCamerasTracking(olly.transform);

                Debug.Log($"[ProgressRestorer] Teleported players to Checkpoint #{targetIndex} ('{targetCheckpoint.gameObject.name}')");
            }
            else
            {
                Debug.LogWarning($"[ProgressRestorer] SimpleCheckpoint with Index {targetIndex} was not found in scene!");
            }

            // 3. Restore Puzzles before this Checkpoint
            if (targetIndex >= 1)
            {
                var river = Object.FindAnyObjectByType<RiverPuzzleManager>();
                if (river != null)
                {
                    river.RestoreCompletedState();
                    Debug.Log("[ProgressRestorer] Restored River Crossing puzzle.");
                }
            }

            if (targetIndex >= 2)
            {
                var bridge = BrokenBridgeManager.Instance ?? Object.FindAnyObjectByType<BrokenBridgeManager>();
                if (bridge != null)
                {
                    bridge.RestoreCompletedState();
                    Debug.Log("[ProgressRestorer] Restored Broken Bridge puzzle.");
                }
            }

            // Checkpoint 3 (AfterSwamp) intentionally leaves Cliff puzzle (TriangleRampAssemblyManager) fresh from start.

            Debug.Log($"<color=green>[ProgressRestorer]</color> Successfully restored Chapter 1 to Checkpoint #{targetIndex}!");
        }

        private void TeleportPlayer(GameObject playerGo, Vector3 targetPos, Quaternion targetRot)
        {
            PlayerRespawnSystem.TeleportCharacter(playerGo, targetPos, targetRot);
        }
    }
}
