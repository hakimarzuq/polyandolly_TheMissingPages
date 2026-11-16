using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Pot tanah liat / kotak kayu di Zona 1 yang pecah menjadi kepingan fisika saat terkena Ground Slam.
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

            var players = Object.FindObjectsByType<PlayerSlam>(FindObjectsInactive.Exclude);
            for (int i = 0; i < players.Length; i++)
            {
                var s = players[i];
                if (s == null) continue;
                if (s.IsDescending || s.IsStunned)
                {
                    if (Vector3.Distance(s.transform.position, transform.position) <= slamTriggerRadius)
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

            foreach (var col in GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material shardMat = new Material(sh);
            if (shardMat.HasProperty("_BaseColor")) shardMat.SetColor("_BaseColor", shardColor);
            shardMat.color = shardColor;

            for (int i = 0; i < 5; i++)
            {
                GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chunk.name = "PropDebris";
                chunk.transform.position = transform.position + Random.insideUnitSphere * 0.35f + Vector3.up * 0.3f;
                chunk.transform.localScale = Vector3.one * Random.Range(0.2f, 0.35f);
                chunk.GetComponent<Renderer>().sharedMaterial = shardMat;
                var rb = chunk.AddComponent<Rigidbody>();
                rb.AddExplosionForce(260f, transform.position, 2.5f, 1.2f);
                Destroy(chunk, 3.0f);
            }

            Destroy(gameObject, 3.2f);
        }
    }
}
