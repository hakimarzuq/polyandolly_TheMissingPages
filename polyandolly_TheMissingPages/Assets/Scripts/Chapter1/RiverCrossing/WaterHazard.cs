using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;
using Chapter1.BridgePatching;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter1.RiverCrossing
{
    /// <summary>
    /// Area air sungai / rawa mematikan.
    /// Fungsinya mengeksekusi kematian pemain saat terjatuh ke air,
    /// lalu menyerahkan proses respawn ke PlayerRespawnSystem berdasarkan Checkpoint override
    /// atau Checkpoint aktif jika override tidak diset.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WaterHazard : MonoBehaviour
    {
        [Header("Detection Settings")]
        [Tooltip("Tag objek pemain.")]
        [SerializeField] private string playerTag = "Player";

        [Header("Respawn Target")]
        [Tooltip("Opsional: Tentukan checkpoint tujuan saat mati di hazard ini. Jika None/kosong, otomatis respawn ke Checkpoint yang sedang aktif.")]
        [SerializeField] private SimpleCheckpoint targetCheckpointOverride;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip splashSound;

        [Header("Events")]
        [Tooltip("Dipanggil saat pemain menyentuh air.")]
        public UnityEvent<GameObject> OnPlayerDrowned;

        public SimpleCheckpoint TargetCheckpointOverride
        {
            get => targetCheckpointOverride;
            set => targetCheckpointOverride = value;
        }

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (PolyAndOlly.Core.DeveloperModeManager.IsGodMode) return;

            // 1. Cek apakah objek yang masuk adalah batu geometri yang jatuh ke air
            var stone = other.GetComponent<GeometricStone>() ?? other.GetComponentInParent<GeometricStone>();
            if (stone != null)
            {
                HandleGeometricStoneEntry(stone);
                return;
            }

            // 2. Cek apakah pemain yang masuk ke air
            if (!IsValidPlayer(other, out GameObject playerObj) || playerObj == null) return;

            float now = Time.unscaledTime;
            if (_lastPlayerTriggerTime.TryGetValue(playerObj, out float prev) && now - prev < 0.45f) return;
            _lastPlayerTriggerTime[playerObj] = now;
            HandlePlayerDeath(playerObj);
        }

        private readonly System.Collections.Generic.Dictionary<GameObject, float> _lastPlayerTriggerTime =
            new System.Collections.Generic.Dictionary<GameObject, float>();

        private void OnTriggerStay(Collider other)
        {
            if (PolyAndOlly.Core.DeveloperModeManager.IsGodMode) return;

            var stone = other.GetComponent<GeometricStone>() ?? other.GetComponentInParent<GeometricStone>();
            if (stone != null)
            {
                HandleGeometricStoneEntry(stone);
                return;
            }

            if (!IsValidPlayer(other, out GameObject playerObj) || playerObj == null) return;
            float now = Time.unscaledTime;
            if (_lastPlayerTriggerTime.TryGetValue(playerObj, out float prev) && now - prev < 0.45f) return;
            _lastPlayerTriggerTime[playerObj] = now;
            HandlePlayerDeath(playerObj);
        }

        private void HandleGeometricStoneEntry(GeometricStone stone)
        {
            if (stone == null || stone.IsSnapped) return;

            // Jangan proses jika batu memang sedang berada di tempat semula (misal saat RisingStone tenggelam di air)
            if (stone.IsAtInitialPlace) return;

            Debug.Log($"<color=yellow>[WaterHazard]</color> Batu geometri '{stone.gameObject.name}' ({stone.ShapeType}) jatuh ke dalam air di '{gameObject.name}'! Respawn ke tempat semula.");

            if (audioSource != null && splashSound != null)
            {
                audioSource.PlayOneShot(splashSound);
            }
            VFXManager.Play(VFXId.WaterSplash, stone.transform.position + Vector3.up * 0.08f, Vector3.up, 0.95f);

            stone.RespawnToInitialPlace();
        }

        private bool IsValidPlayer(Collider other, out GameObject playerObj)
        {
            playerObj = null;

            if (string.IsNullOrEmpty(playerTag))
            {
                playerObj = other.gameObject;
                return true;
            }

            if (other.CompareTag(playerTag))
            {
                playerObj = other.gameObject;
                return true;
            }

            if (other.transform.root.CompareTag(playerTag))
            {
                playerObj = other.transform.root.gameObject;
                return true;
            }

            return false;
        }

        private void HandlePlayerDeath(GameObject playerObj)
        {
            Debug.Log($"[WaterHazard] Pemain '{playerObj.name}' terjatuh ke dalam air di '{gameObject.name}'!");

            if (audioSource != null && splashSound != null)
            {
                audioSource.PlayOneShot(splashSound);
            }
            VFXManager.Play(VFXId.WaterSplash, playerObj.transform.position + Vector3.up * 0.1f, Vector3.up, 1.15f);
            GameFeelManager.AddCameraTrauma(0.22f, playerObj.transform.position, 18f, null);

            OnPlayerDrowned?.Invoke(playerObj);

            // Deteksi nomor pemain (Poly = 1, Olly = 2)
            int playerNumber = 1;
            var playerCtrl = playerObj.GetComponentInParent<BasePlayerController>();
            if (playerCtrl != null && playerCtrl.Type == PlayerType.Olly)
            {
                playerNumber = 2;
            }

            // Jika berada di Zona Adventure (checkpoint aktif bertipe AdventureZoneCheckpoint),
            // respawn langsung ke checkpoint zona tersebut tanpa me-reset puzzle Glass Bridge.
            bool inAdventureZone = PlayerRespawnSystem.ActiveCheckpoint != null &&
                                   PlayerRespawnSystem.ActiveCheckpoint.IsAdventureZoneCheckpoint;

            // Jika berada di arena Chapter 1 Revisi Glass Bridge (bukan zona adventure), delegasikan ke GlassBridgeManager
            // agar KEDUA pemain di-restart bersamaan ke pulau checkpoint dan seluruh soal fase diacak ulang
            var bridgeMgr = Object.FindAnyObjectByType<Chapter1.GlassBridge.GlassBridgeManager>();
            if (bridgeMgr != null && !inAdventureZone)
            {
                bridgeMgr.HandlePlayerAbyssFall(playerCtrl);
                return;
            }

            // Murni menyuruh mati dan respawn ke checkpoint override atau checkpoint aktif
            PlayerRespawnSystem.KillAndRespawn(playerObj, playerNumber, targetCheckpointOverride);
        }
    }
}
