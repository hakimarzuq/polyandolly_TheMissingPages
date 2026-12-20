using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter2.Obstacles
{
    /// <summary>
    /// Koordinator Goa Es: memicu FallingIcicleHazard satu demi satu sesuai jarak pemain yang melintas di dalam goa.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class FallingIcicleCeilingZone : MonoBehaviour
    {
        [SerializeField] private List<FallingIcicleHazard> icicles = new List<FallingIcicleHazard>();
        [SerializeField] private float triggerHorizRange = 13.5f;
        [SerializeField] private float minDropInterval = 0.55f;

        private bool _playerInside = false;
        private float _nextGlobalTrigger = 0f;

        public void Configure(List<FallingIcicleHazard> list, float range = 13.5f)
        {
            icicles = list ?? new List<FallingIcicleHazard>();
            triggerHorizRange = range;
        }

        private void Awake()
        {
            var bc = GetComponent<BoxCollider>();
            if (bc != null) bc.isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            var p = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (p != null && !p.IsMountedVehicle)
                _playerInside = true;
        }

        private void Update()
        {
            if (!_playerInside || icicles == null || icicles.Count == 0 || Time.time < _nextGlobalTrigger)
            {
                _playerInside = false;
                return;
            }

            var players = FindObjectsByType<BasePlayerController>(FindObjectsSortMode.None);
            FallingIcicleHazard chosen = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < icicles.Count; i++)
            {
                var ic = icicles[i];
                if (ic == null) continue;
                for (int j = 0; j < players.Length; j++)
                {
                    var pl = players[j];
                    if (pl == null || pl.IsMountedVehicle) continue;
                    float dx = ic.transform.position.x - pl.transform.position.x;
                    float dz = ic.transform.position.z - pl.transform.position.z;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d <= triggerHorizRange && d < bestDist)
                    {
                        bestDist = d;
                        chosen = ic;
                    }
                }
            }

            if (chosen != null)
            {
                chosen.TriggerDropSequence();
                _nextGlobalTrigger = Time.time + minDropInterval;
            }
            _playerInside = false;
        }
    }
}
