using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Dinding kertas origami rapuh di Zona 5 yang pecah saat ditabrak Poly dalam ukuran Raksasa (1.5x).
    /// </summary>
    public class BreakableOrigamiBarrier : MonoBehaviour
    {
        private bool _broken = false;

        private void OnCollisionEnter(Collision collision)
        {
            TryBreak(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryBreak(other);
        }

        private void TryBreak(Collider col)
        {
            if (_broken || col == null) return;
            var poly = col.GetComponent<PolyController>() ?? col.GetComponentInParent<PolyController>();
            if (poly == null) return;

            if (poly.CurrentSizeState == PolySizeState.Large)
            {
                _broken = true;
                foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;

                for (int i = 0; i < 6; i++)
                {
                    GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    piece.transform.position = transform.position + Random.insideUnitSphere * 0.8f;
                    piece.transform.localScale = new Vector3(0.55f, 0.4f, 0.12f);
                    var rb = piece.AddComponent<Rigidbody>();
                    rb.AddExplosionForce(320f, poly.transform.position, 4f, 1.5f);
                    Destroy(piece, 2.5f);
                }
            }
        }

        public void ResetBarrier()
        {
            _broken = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
        }
    }
}
