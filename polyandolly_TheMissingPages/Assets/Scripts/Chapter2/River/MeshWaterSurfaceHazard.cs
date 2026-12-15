using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;
using PolyAndOlly.Audio;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter2.River
{
    /// <summary>
    /// Hazard kematian pemain ketika menyentuh permukaan air/es sungai Ch2_FrostWater_River.
    /// Menggunakan MeshCollider non-blokir khusus kueri raycast agar bentuk sungai berkelok terdeteksi akurat
    /// tanpa mengganggu collider pemain atau menimbulkan false-kill di atas jembatan/rakit.
    /// </summary>
    public class MeshWaterSurfaceHazard : MonoBehaviour
    {
        [SerializeField] private MeshCollider waterMeshCollider;
        [SerializeField] private SimpleCheckpoint targetCheckpointOverride;
        [SerializeField] private float surfaceTouchTolerance = 0.28f;
        [SerializeField] private float respawnCooldownSeconds = 0.65f;

        private readonly Dictionary<GameObject, float> _lastTriggerTimes = new Dictionary<GameObject, float>();
        private BasePlayerController[] _cachedPlayers;
        private readonly HashSet<Collider> _ignoredPlayerColliders = new HashSet<Collider>();
        private AudioSource _audioSource;

        private void Awake()
        {
            EnsureQueryCollider();
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0.4f;
            }
            IgnorePlayerCollisions();
        }

        private void Start()
        {
            RefreshPlayerCache();
            IgnorePlayerCollisions();
        }

        private void EnsureQueryCollider()
        {
            if (waterMeshCollider == null)
            {
                waterMeshCollider = GetComponent<MeshCollider>();
            }
            if (waterMeshCollider == null)
            {
                MeshFilter mf = GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    waterMeshCollider = gameObject.AddComponent<MeshCollider>();
                    waterMeshCollider.sharedMesh = mf.sharedMesh;
                    waterMeshCollider.convex = false;
                }
            }
        }

        private void RefreshPlayerCache()
        {
            _cachedPlayers = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Include);
        }

        private void IgnorePlayerCollisions()
        {
            if (waterMeshCollider == null) return;
            if (_cachedPlayers == null) RefreshPlayerCache();
            if (_cachedPlayers == null) return;

            for (int i = 0; i < _cachedPlayers.Length; i++)
            {
                var p = _cachedPlayers[i];
                if (p == null) continue;
                foreach (var col in p.GetComponentsInChildren<Collider>(true))
                {
                    if (col != null && _ignoredPlayerColliders.Add(col))
                    {
                        Physics.IgnoreCollision(waterMeshCollider, col, true);
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            if (!Application.isPlaying || waterMeshCollider == null) return;
            if (DeveloperModeManager.IsGodMode) return;

            if (_cachedPlayers == null || _cachedPlayers.Length == 0)
            {
                RefreshPlayerCache();
                IgnorePlayerCollisions();
                if (_cachedPlayers == null) return;
            }

            float now = Time.unscaledTime;
            for (int i = 0; i < _cachedPlayers.Length; i++)
            {
                var player = _cachedPlayers[i];
                if (player == null || !player.gameObject.activeInHierarchy) continue;
                if (player.IsMountedVehicle) continue;

                // Pastikan collider pemain baru juga di-ignore terhadap fisik river mesh
                var playerCol = player.GetComponent<Collider>();
                if (playerCol != null && _ignoredPlayerColliders.Add(playerCol))
                {
                    Physics.IgnoreCollision(waterMeshCollider, playerCol, true);
                }

                Vector3 pos = player.transform.position;
                Ray ray = new Ray(pos + Vector3.up * 1.15f, Vector3.down);
                if (!waterMeshCollider.Raycast(ray, out RaycastHit hit, 1.55f)) continue;

                // Hanya mati jika kaki pemain benar-benar menyentuh/masuk ke permukaan air sungai
                if (pos.y > hit.point.y + surfaceTouchTolerance) continue;

                GameObject playerObj = player.gameObject;
                if (_lastTriggerTimes.TryGetValue(playerObj, out float prev) && (now - prev) < respawnCooldownSeconds)
                {
                    continue;
                }
                _lastTriggerTimes[playerObj] = now;

                HandlePlayerDrown(player, playerObj, hit.point);
            }
        }

        private void HandlePlayerDrown(BasePlayerController player, GameObject playerObj, Vector3 splashPos)
        {
            Debug.Log($"[MeshWaterSurfaceHazard] Pemain '{playerObj.name}' menyentuh sungai '{gameObject.name}'!");

            var lib = AudioManager.Library;
            if (lib != null && lib.sharedWaterSplash != null)
            {
                lib.sharedWaterSplash.PlayAt(splashPos, 0.9f);
            }
            VFXManager.Play(VFXId.WaterSplash, splashPos + Vector3.up * 0.08f, Vector3.up, 1.15f);
            GameFeelManager.AddCameraTrauma(0.22f, splashPos, 18f, null);

            int playerNumber = player.Type == PlayerType.Olly ? 2 : 1;
            PlayerRespawnSystem.KillAndRespawn(playerObj, playerNumber, targetCheckpointOverride);
        }
    }
}
