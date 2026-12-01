using UnityEngine;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Pot tanah liat / kotak kayu di Zona 1 yang pecah menjadi serpihan papercraft saat terkena Ground Slam.
    /// </summary>
    public class BreakableForestProp : MonoBehaviour
    {
        [SerializeField] private float slamTriggerRadius = 2.35f;
        [SerializeField] private Color shardColor = new Color(0.76f, 0.42f, 0.18f);

        private bool _broken = false;

        public void SetShardColor(Color c) => shardColor = c;

        private void Update()
        {
            if (_broken) return;

            var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
            float radiusSqr = slamTriggerRadius * slamTriggerRadius;
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p == null) continue;
                var s = p.GetComponent<PlayerSlam>();
                if (s == null) continue;
                if (s.IsDescending || s.IsStunned)
                {
                    if ((s.transform.position - transform.position).sqrMagnitude <= radiusSqr)
                    {
                        Shatter();
                        return;
                    }
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_broken) return;
            var slam = collision.collider.GetComponent<PlayerSlam>() ?? collision.collider.GetComponentInParent<PlayerSlam>();
            if (slam != null && (slam.IsSlamming || slam.IsStunned))
            {
                Shatter();
            }
        }

        public void Shatter()
        {
            if (_broken) return;
            _broken = true;
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch1BreakPot?.PlayAt(transform.position, 0.92f);
                VFXManager.PlayOrigamiDebris(transform.position + Vector3.up * 0.35f, shardColor, 1.0f, transform.position);
                GameFeelManager.TriggerHitStop(0.042f, 0.06f);
                GameFeelManager.AddCameraTrauma(0.30f, transform.position, 22f, null);
                GameFeelManager.TriggerRumble(null, 0.40f, 0.55f, 0.12f);
            }

            foreach (var col in GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }

            Destroy(gameObject, 2.0f);
        }
    }
}
