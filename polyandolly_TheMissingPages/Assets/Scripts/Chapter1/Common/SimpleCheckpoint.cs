using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;
using PolyAndOlly.Core;

namespace Chapter1.Common
{
    /// <summary>
    /// Checkpoint simpel dan modular untuk mode Solo maupun Co-op.
    /// Berjalan 100% senyap di latar belakang (tanpa UI toast / badge) agar tidak mengganggu layar permainan.
    /// Mendukung pendaftaran asinkron: kedua pemain tidak harus berdiri di dalam kotak checkpoint
    /// pada waktu yang sama, namun checkpoint baru TIDAK AKAN tersimpan jika baru salah satu yang sampai.
    /// Jika pemain tertinggal gagal/mati di rintangan, pemain akan respawn di checkpoint sebelumnya.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SimpleCheckpoint : MonoBehaviour
    {
        [Header("Spawn Points (Drag Transform ke sini)")]
        [Tooltip("Titik spawn untuk Player 1 (A1 - Poly).")]
        [SerializeField] private Transform spawnPointPlayer1;

        [Tooltip("Titik spawn untuk Player 2 (B1 - Olly).")]
        [SerializeField] private Transform spawnPointPlayer2;

        [Header("Settings")]
        [Tooltip("Nomor urut checkpoint dalam level (0 = Start, 1 = River, 2 = Bridge, 3 = Swamp).")]
        [SerializeField] private int checkpointIndex = 0;

        [Tooltip("Aktifkan checkpoint ini sebagai default saat game baru mulai.")]
        [SerializeField] private bool isInitialCheckpoint = false;

        [Tooltip("Jika true, checkpoint ini khusus sub-checkpoint Zona Adventure (tidak mengubah fase puzzle GlassBridgeManager, tidak me-reset ubin kaca, dan tidak memicu Auto-Victory).")]
        [FormerlySerializedAs("isAdventureZoneCheckpoint")]
        [SerializeField] private bool isAdventureSubCheckpoint = false;

        [Header("Co-op Gate Settings")]
        [Tooltip("Jika true, checkpoint baru hanya resmi aktif & tersimpan jika kedua karakter sudah mencapai titik ini.")]
        [SerializeField] private bool requireBothPlayers = true;

        [Header("Events")]
        public UnityEvent OnCheckpointActivated;

        // Asynchronous arrival state (murni internal data, tanpa UI)
        private bool _hasPolyReached = false;
        private bool _hasOllyReached = false;

        public int CheckpointIndex => checkpointIndex;
        public bool IsAdventureSubCheckpoint => isAdventureSubCheckpoint;
        public bool IsAdventureZoneCheckpoint => isAdventureSubCheckpoint;
        public bool IsActive => PlayerRespawnSystem.ActiveCheckpoint == this;
        public bool HasPolyReached => _hasPolyReached;
        public bool HasOllyReached => _hasOllyReached;
        public bool RequireBothPlayers
        {
            get => requireBothPlayers;
            set => requireBothPlayers = value;
        }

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
                _hasPolyReached = true;
                _hasOllyReached = true;
                PlayerRespawnSystem.SetActiveCheckpoint(this);
            }
        }

        private void OnEnable()
        {
            PlayerRespawnSystem.OnPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            PlayerRespawnSystem.OnPlayerRespawned -= HandlePlayerRespawned;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsActive) return;

            // Identifikasi apakah collider milik karakter pemain
            BasePlayerController player = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (player == null)
            {
                player = other.transform.root.GetComponentInChildren<BasePlayerController>();
            }

            string objName = player != null ? player.gameObject.name : other.gameObject.name;
            bool isPoly = (player != null && player.Type == PlayerType.Poly) || objName.Contains("Poly");
            bool isOlly = (player != null && player.Type == PlayerType.Olly) || objName.Contains("Olly");

            if (!isPoly && !isOlly && !other.CompareTag("Player") && !other.transform.root.CompareTag("Player"))
            {
                return;
            }

            // Cek apakah mode Co-op aktif (kedua karakter ada di scene)
            bool isCoop = IsCoopGameActive();

            if (!requireBothPlayers || !isCoop)
            {
                // Solo mode / Testing / Initial Checkpoint: langsung aktifkan
                _hasPolyReached = true;
                _hasOllyReached = true;
                Activate();
                return;
            }

            // Co-op Mode: catat kedatangan pemain secara asinkron (independen) tanpa UI
            if (isPoly && !_hasPolyReached)
            {
                _hasPolyReached = true;
                Debug.Log($"[SimpleCheckpoint] Poly mencapai Checkpoint #{checkpointIndex}! Status: Poly={_hasPolyReached}, Olly={_hasOllyReached}");
            }
            else if (isOlly && !_hasOllyReached)
            {
                _hasOllyReached = true;
                Debug.Log($"[SimpleCheckpoint] Olly mencapai Checkpoint #{checkpointIndex}! Status: Poly={_hasPolyReached}, Olly={_hasOllyReached}");
            }
            else if (!isPoly && !isOlly)
            {
                if (!_hasPolyReached) _hasPolyReached = true;
                else _hasOllyReached = true;
            }

            if (_hasPolyReached && _hasOllyReached)
            {
                // KEDUA PEMAIN SUDAH BERHASIL MENYELESAIKAN RINTANGAN!
                Activate();
            }
        }

        /// <summary>
        /// Mengaktifkan checkpoint dan menyimpannya secara permanen ke disk (senyap tanpa popup).
        /// </summary>
        public void Activate()
        {
            if (IsActive) return;

            PlayerRespawnSystem.SetActiveCheckpoint(this);

            // Automatically persist progression to disk (kecuali sub-checkpoint zona adventure agar tidak merusak indeks fase puzzle)
            if (!isAdventureSubCheckpoint)
            {
                string sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : "SC_Chapter1";
                PolyAndOlly.Core.SaveService.SaveCheckpoint(sceneName, checkpointIndex);
            }

            _hasPolyReached = true;
            _hasOllyReached = true;

            if (Application.isPlaying)
            {
                AudioManager.Library?.sharedCheckpointGentle?.PlayAt(transform.position, 0.72f);
                AudioManager.Library?.vfxConfettiPopper?.PlayAt(transform.position, 0.85f);
                VFXManager.Play(VFXId.CheckpointConfetti, transform.position + Vector3.up * 0.35f, Vector3.up, 1.0f);
                GameFeelManager.TriggerRumble(null, 0.20f, 0.36f, 0.12f);
            }

            OnCheckpointActivated?.Invoke();
            Debug.Log($"[SimpleCheckpoint] Checkpoint #{checkpointIndex} resmi aktif & tersimpan: '{gameObject.name}'");
        }

        /// <summary>
        /// Jika seorang pemain mati sebelum checkpoint ini sah (masih 1/2),
        /// batalkan status kedatangan pemain tersebut karena mereka ter-respawn di checkpoint sebelumnya.
        /// </summary>
        public void HandlePlayerRespawned(GameObject playerObj)
        {
            if (IsActive || playerObj == null) return;

            var bpc = playerObj.GetComponent<BasePlayerController>() ?? playerObj.GetComponentInParent<BasePlayerController>();
            string pName = bpc != null ? bpc.gameObject.name : playerObj.name;
            bool isPoly = (bpc != null && bpc.Type == PlayerType.Poly) || pName.Contains("Poly");
            bool isOlly = (bpc != null && bpc.Type == PlayerType.Olly) || pName.Contains("Olly");

            if (isPoly && _hasPolyReached && !_hasOllyReached)
            {
                _hasPolyReached = false;
                Debug.Log($"[SimpleCheckpoint] Poly respawn di checkpoint lama sebelum Checkpoint #{checkpointIndex} sah. Status Poly di-reset (0/2).");
            }
            else if (isOlly && _hasOllyReached && !_hasPolyReached)
            {
                _hasOllyReached = false;
                Debug.Log($"[SimpleCheckpoint] Olly respawn di checkpoint lama sebelum Checkpoint #{checkpointIndex} sah. Status Olly di-reset (0/2).");
            }
        }

        /// <summary>
        /// Mengecek apakah kedua karakter (Poly & Olly) aktif berada di dalam scene.
        /// </summary>
        public bool IsCoopGameActive()
        {
            var allPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            bool hasPoly = false;
            bool hasOlly = false;

            for (int i = 0; i < allPlayers.Length; i++)
            {
                if (allPlayers[i].Type == PlayerType.Poly || allPlayers[i].gameObject.name.Contains("Poly")) hasPoly = true;
                else if (allPlayers[i].Type == PlayerType.Olly || allPlayers[i].gameObject.name.Contains("Olly")) hasOlly = true;
            }

            if (!hasPoly) hasPoly = GameObject.Find("Poly") != null;
            if (!hasOlly) hasOlly = GameObject.Find("Olly") != null;

            return hasPoly && hasOlly;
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
            if (IsActive)
            {
                Gizmos.color = Color.green;
            }
            else if (_hasPolyReached || _hasOllyReached)
            {
                Gizmos.color = new Color(1f, 0.6f, 0f, 0.75f); // Amber (1/2 arrived - Editor Scene View aid)
            }
            else
            {
                Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.6f);
            }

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
