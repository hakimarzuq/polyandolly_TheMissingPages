using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;
using PolyAndOlly.Player;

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
            if (!IsValidPlayer(other, out GameObject playerObj)) return;

            HandlePlayerDeath(playerObj);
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

            OnPlayerDrowned?.Invoke(playerObj);

            // Deteksi nomor pemain (Poly = 1, Olly = 2)
            int playerNumber = 1;
            var playerCtrl = playerObj.GetComponentInParent<BasePlayerController>();
            if (playerCtrl != null && playerCtrl.Type == PlayerType.Olly)
            {
                playerNumber = 2;
            }

            // Murni menyuruh mati dan respawn ke checkpoint override atau checkpoint aktif
            PlayerRespawnSystem.KillAndRespawn(playerObj, playerNumber, targetCheckpointOverride);
        }
    }
}
