using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Cameras;
using PolyAndOlly.Player;
using Chapter1.BridgePatching;

namespace Chapter1.Common
{
    /// <summary>
    /// Sistem sentral yang mengelola respawn pemain.
    /// Kapan pun pemain mati (misal jatuh ke air), sistem ini akan memindahkan pemain
    /// ke titik spawn yang tersimpan di SimpleCheckpoint aktif atau checkpoint override.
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
        /// Me-respawn pemain ke posisi spawn checkpoint (overrideCheckpoint jika diset, atau ActiveCheckpoint).
        /// </summary>
        public static void KillAndRespawn(GameObject playerObj, int playerNumber = 1, SimpleCheckpoint overrideCheckpoint = null)
        {
            if (playerObj == null) return;

            // Developer Mode: Anti Mati (God Mode)
            if (PolyAndOlly.Core.DeveloperModeManager.IsGodMode)
            {
                Debug.Log($"<color=yellow>[DeveloperMode]</color> Anti Mati aktif! Mencegah kematian '{playerObj.name}'.");
                var playerRb = playerObj.GetComponent<Rigidbody>();
                if (playerRb != null && !playerRb.isKinematic)
                {
#if UNITY_6000_0_OR_NEWER
                    playerRb.linearVelocity = new Vector3(playerRb.linearVelocity.x, 7f, playerRb.linearVelocity.z);
#else
                    playerRb.velocity = new Vector3(playerRb.velocity.x, 7f, playerRb.velocity.z);
#endif
                }
                return;
            }

            SimpleCheckpoint targetCheckpoint = (overrideCheckpoint != null) ? overrideCheckpoint : ActiveCheckpoint;

            // Jika pemain yang mati membawa batu geometri atau objek telekinesis, kembalikan ke tempat semula dan lepaskan
            var playerCtrl = playerObj.GetComponentInParent<BasePlayerController>();
            bool isOlly = (playerCtrl != null && playerCtrl.Type == PlayerType.Olly) ||
                          playerObj.name.Contains("Olly") ||
                          playerNumber == 2;

            if (isOlly)
            {
                var ollyTele = playerObj.GetComponentInChildren<OllyTelekinesis>() ?? OllyTelekinesis.Instance;
                if (ollyTele != null && ollyTele.IsHoldingObject && ollyTele.HeldRigidbody != null)
                {
                    var stone = ollyTele.HeldRigidbody.GetComponent<GeometricStone>() ??
                                ollyTele.HeldRigidbody.GetComponentInParent<GeometricStone>();
                    if (stone != null)
                    {
                        stone.RespawnToInitialPlace();
                    }
                    ollyTele.ReleaseObject();
                }
            }

            Vector3 spawnPos = Vector3.zero;
            Quaternion spawnRot = Quaternion.identity;

            if (targetCheckpoint != null)
            {
                spawnPos = targetCheckpoint.GetSpawnPosition(playerNumber);
                spawnRot = targetCheckpoint.GetSpawnRotation(playerNumber);
            }
            else
            {
                Debug.LogWarning("[PlayerRespawnSystem] Belum ada Checkpoint yang terdaftar! Respawn ke (0,0,0).");
            }

            // Eksekusi teleportasi karakter dengan sinkronisasi fisika dan kamera yang bersih
            TeleportCharacter(playerObj, spawnPos, spawnRot);

            Debug.Log($"[PlayerRespawnSystem] Player '{playerObj.name}' (P{playerNumber}) di-respawn ke checkpoint: {(targetCheckpoint != null ? targetCheckpoint.gameObject.name : "Origin")}");
            OnPlayerRespawned?.Invoke(playerObj);
        }

        /// <summary>
        /// Memindahkan karakter secara instan dengan sinkronisasi fisika PhysX penuh
        /// serta mengunci kamera pelacak langsung ke target.
        /// </summary>
        public static void TeleportCharacter(GameObject playerGo, Vector3 targetPos, Quaternion targetRot)
        {
            if (playerGo == null) return;

            // Lepaskan parent jika player sedang menumpang platform bergerak / kendaraan
            playerGo.transform.SetParent(null, true);

            var rb = playerGo.GetComponent<Rigidbody>();
            if (rb != null)
            {
                var prevInterpolation = rb.interpolation;
                // Nonaktifkan interpolasi sementara agar buffer interpolasi tidak mengembalikan posisi
                rb.interpolation = RigidbodyInterpolation.None;

#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
#else
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
#endif
                rb.position = targetPos;
                rb.rotation = targetRot;
                playerGo.transform.position = targetPos;
                playerGo.transform.rotation = targetRot;

                Physics.SyncTransforms();

                rb.interpolation = prevInterpolation;
            }
            else
            {
                var cc = playerGo.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.enabled = false;
                    playerGo.transform.position = targetPos;
                    playerGo.transform.rotation = targetRot;
                    cc.enabled = true;
                }
                else
                {
                    playerGo.transform.position = targetPos;
                    playerGo.transform.rotation = targetRot;
                }
                Physics.SyncTransforms();
            }

            // Kunci kamera pelacak agar seketika membidik posisi baru tanpa delay/lagging
            SnapCamerasTracking(playerGo.transform);
        }

        public static void SnapCamerasTracking(Transform targetTransform)
        {
            if (targetTransform == null) return;

            var allCameras = Object.FindObjectsByType<CameraController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allCameras.Length; i++)
            {
                var camCtrl = allCameras[i];
                if (camCtrl != null)
                {
                    // Snap jika kamera secara eksplisit menarget transform ini, atau nama karakternya cocok
                    if (camCtrl.Target == targetTransform ||
                        (targetTransform.name.Contains("Poly") && camCtrl.gameObject.name.Contains("Poly")) ||
                        (targetTransform.name.Contains("Olly") && camCtrl.gameObject.name.Contains("Olly")))
                    {
                        camCtrl.Target = targetTransform;
                        camCtrl.SnapToTarget();
                    }
                }
            }
        }
    }
}
