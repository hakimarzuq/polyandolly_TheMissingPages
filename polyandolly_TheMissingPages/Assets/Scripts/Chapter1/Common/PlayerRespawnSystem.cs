using UnityEngine;
using UnityEngine.Events;

namespace Chapter1.Common
{
    /// <summary>
    /// Sistem sentral yang mengelola respawn pemain.
    /// Kapan pun pemain mati (misal jatuh ke air), sistem ini akan memindahkan pemain
    /// ke titik spawn yang tersimpan di SimpleCheckpoint aktif saat ini.
    /// </summary>
    public class PlayerRespawnSystem : MonoBehaviour
    {
        public static SimpleCheckpoint ActiveCheckpoint { get; private set; }

        public static event System.Action<SimpleCheckpoint> OnActiveCheckpointChanged;
        public static event System.Action<GameObject> OnPlayerRespawned;

        public static void SetActiveCheckpoint(SimpleCheckpoint cp)
        {
            if (cp == null || ActiveCheckpoint == cp) return;

            ActiveCheckpoint = cp;
            OnActiveCheckpointChanged?.Invoke(ActiveCheckpoint);
        }

        /// <summary>
        /// Me-respawn pemain ke posisi spawn checkpoint aktif.
        /// </summary>
        public static void KillAndRespawn(GameObject playerObj, int playerNumber = 1)
        {
            if (playerObj == null) return;

            // Developer Mode: Anti Mati (God Mode)
            if (PolyAndOlly.Core.DeveloperModeManager.IsGodMode)
            {
                Debug.Log($"<color=yellow>[DeveloperMode]</color> Anti Mati aktif! Mencegah kematian '{playerObj.name}'.");
                var playerRb = playerObj.GetComponent<Rigidbody>();
                if (playerRb != null)
                {
#if UNITY_6000_0_OR_NEWER
                    playerRb.linearVelocity = new Vector3(playerRb.linearVelocity.x, 7f, playerRb.linearVelocity.z);
#else
                    playerRb.velocity = new Vector3(playerRb.velocity.x, 7f, playerRb.velocity.z);
#endif
                }
                return;
            }

            Vector3 spawnPos = Vector3.zero;
            Quaternion spawnRot = Quaternion.identity;

            if (ActiveCheckpoint != null)
            {
                spawnPos = ActiveCheckpoint.GetSpawnPosition(playerNumber);
                spawnRot = ActiveCheckpoint.GetSpawnRotation(playerNumber);
            }
            else
            {
                Debug.LogWarning("[PlayerRespawnSystem] Belum ada ActiveCheckpoint yang terdaftar! Respawn ke (0,0,0).");
            }

            // Lepaskan parent jika player sedang menumpang platform bergerak
            playerObj.transform.SetParent(null, true);

            // Reset Rigidbody velocity
            var rb = playerObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // Reset CharacterController jika ada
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

            Debug.Log($"[PlayerRespawnSystem] Player '{playerObj.name}' di-respawn ke checkpoint: {(ActiveCheckpoint != null ? ActiveCheckpoint.gameObject.name : "Origin")}");
            OnPlayerRespawned?.Invoke(playerObj);
        }
    }
}
