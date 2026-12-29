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
        public static SimpleCheckpoint HighestReachedCheckpoint { get; private set; }

        public static event System.Action<SimpleCheckpoint> OnActiveCheckpointChanged;
        public static event System.Action<GameObject> OnPlayerRespawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ActiveCheckpoint = null;
            HighestReachedCheckpoint = null;
            OnActiveCheckpointChanged = null;
            OnPlayerRespawned = null;
        }

        public static void SetActiveCheckpoint(SimpleCheckpoint cp)
        {
            if (cp == null) return;
            SetHighestReachedCheckpoint(cp);
            // Gunakan reference equality murni untuk menghindari perbandingan Unity operator== yang terjebak pada referensi destroyed
            if (ActiveCheckpoint != null && (object)ActiveCheckpoint == (object)cp) return;

            ActiveCheckpoint = cp;
            OnActiveCheckpointChanged?.Invoke(ActiveCheckpoint);
        }

        public static void SetHighestReachedCheckpoint(SimpleCheckpoint cp)
        {
            if (cp == null) return;
            if (HighestReachedCheckpoint == null)
            {
                HighestReachedCheckpoint = cp;
                return;
            }
            if (cp.CheckpointIndex >= HighestReachedCheckpoint.CheckpointIndex)
            {
                HighestReachedCheckpoint = cp;
            }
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
                    playerRb.linearVelocity = new Vector3(playerRb.linearVelocity.x, 0f, playerRb.linearVelocity.z);
#else
                    playerRb.velocity = new Vector3(playerRb.velocity.x, 0f, playerRb.velocity.z);
#endif
                }
                return;
            }

            SimpleCheckpoint targetCheckpoint = (overrideCheckpoint != null)
                ? overrideCheckpoint
                : (HighestReachedCheckpoint != null ? HighestReachedCheckpoint : ActiveCheckpoint);

            // Safe fallback: jika checkpoint aktif null atau referensi rusak, cari otomatis di scene
            if (targetCheckpoint == null)
            {
                var allCps = Object.FindObjectsByType<SimpleCheckpoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < allCps.Length; i++)
                {
                    var cp = allCps[i];
                    if (cp != null && (cp.CheckpointIndex == 0 || cp.name.Contains("Start") || cp.name.Contains("0")))
                    {
                        targetCheckpoint = cp;
                        SetActiveCheckpoint(targetCheckpoint);
                        break;
                    }
                }

                if (targetCheckpoint == null && allCps.Length > 0)
                {
                    targetCheckpoint = allCps[0];
                    SetActiveCheckpoint(targetCheckpoint);
                }
            }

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
                // Fallback darurat ke atas platform stasiun awal, JANGAN PERNAH ke (0,0,0) jurang/air
                var platform = GameObject.Find("Start_Station_Platform");
                if (platform != null)
                {
                    Vector3 platPos = platform.transform.position;
                    float xOffset = (playerNumber == 2) ? 2.5f : -2.5f;
                    spawnPos = new Vector3(platPos.x + xOffset, platPos.y + 0.5f, platPos.z - 2.5f);
                    spawnRot = platform.transform.rotation;
                }
                else
                {
                    spawnPos = playerObj.transform.position + Vector3.up * 0.2f;
                    spawnRot = playerObj.transform.rotation;
                }
                Debug.LogWarning($"[PlayerRespawnSystem] Checkpoint tidak ditemukan, fallback ke posisi aman platform: {spawnPos}");
            }

            // Eksekusi teleportasi karakter dengan sinkronisasi fisika dan kamera yang bersih
            TeleportCharacter(playerObj, spawnPos, spawnRot);

            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.sharedRespawnPop?.PlayAt(spawnPos, 0.85f);
            }

            Debug.Log($"[PlayerRespawnSystem] Player '{playerObj.name}' (P{playerNumber}) di-respawn ke checkpoint: {(targetCheckpoint != null ? targetCheckpoint.gameObject.name : "Fallback Platform")}");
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

            var cc = playerGo.GetComponent<CharacterController>() ?? playerGo.GetComponentInChildren<CharacterController>();
            bool hadCc = false;
            if (cc != null)
            {
                hadCc = cc.enabled;
                cc.enabled = false;
            }

            var rb = playerGo.GetComponent<Rigidbody>();
            RigidbodyInterpolation prevInterpolation = RigidbodyInterpolation.None;
            if (rb != null)
            {
                prevInterpolation = rb.interpolation;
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
            }

            playerGo.transform.position = targetPos;
            playerGo.transform.rotation = targetRot;

            Physics.SyncTransforms();

            if (rb != null)
            {
                rb.interpolation = prevInterpolation;
            }

            if (cc != null && hadCc)
            {
                cc.enabled = true;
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
