using System.Collections.Generic;
using Chapter1.Common;
using PolyAndOlly.Core;
using PolyAndOlly.Player;
using UnityEngine;
using UnityEngine.Events;

namespace PolyAndOlly.ChapterFlow
{
    /// <summary>
    /// Area kematian jurang kering (Biped 2 high-cliff abyss) tanpa efek cipratan air.
    /// Memanggil PlayerRespawnSystem.KillAndRespawn menuju checkpoint aktif / override.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class AbyssKillZone : MonoBehaviour
    {
        [SerializeField] private SimpleCheckpoint targetCheckpointOverride;
        [SerializeField] private float cooldownPerPlayer = 0.5f;
        public UnityEvent<GameObject> OnPlayerFell;

        private readonly Dictionary<GameObject, float> _lastTriggerTime = new Dictionary<GameObject, float>();

        public SimpleCheckpoint TargetCheckpointOverride
        {
            get => targetCheckpointOverride;
            set => targetCheckpointOverride = value;
        }

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other) => TryKill(other);
        private void OnTriggerStay(Collider other) => TryKill(other);

        private void TryKill(Collider other)
        {
            if (other == null || DeveloperModeManager.IsGodMode) return;

            var bpc = other.GetComponentInParent<BasePlayerController>();
            GameObject playerObj = bpc != null ? bpc.gameObject : null;
            if (playerObj == null)
            {
                if (other.CompareTag("Player") || other.name.Contains("Poly") || other.name.Contains("Olly"))
                    playerObj = other.transform.root.gameObject;
                else
                    return;
            }

            float now = Time.unscaledTime;
            if (_lastTriggerTime.TryGetValue(playerObj, out float prev) && now - prev < cooldownPerPlayer)
                return;
            _lastTriggerTime[playerObj] = now;

            int playerNum = (bpc != null && bpc.Type == PlayerType.Olly) || playerObj.name.Contains("Olly") ? 2 : 1;
            OnPlayerFell?.Invoke(playerObj);
            PlayerRespawnSystem.KillAndRespawn(playerObj, playerNum, targetCheckpointOverride);
        }
    }
}
