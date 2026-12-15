using UnityEngine;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Dinding kertas origami rapuh di Zona 5 yang pecah menjadi konfeti/serpihan Tearaway saat ditabrak Poly Raksasa (1.5x).
    /// </summary>
    public class BreakableOrigamiBarrier : MonoBehaviour
    {
        [SerializeField] private IceBoulderFractureController iceFracture;
        private bool _broken = false;

        private void Awake()
        {
            if (iceFracture == null) iceFracture = GetComponent<IceBoulderFractureController>();
        }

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
                if (iceFracture == null) iceFracture = GetComponent<IceBoulderFractureController>();

                if (iceFracture != null)
                {
                    foreach (var c in GetComponents<Collider>()) c.enabled = false;
                    iceFracture.TriggerFracture(poly.transform.position);
                    return;
                }

                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.ch1BreakOrigami?.PlayAt(transform.position, 0.94f);
                    VFXManager.PlayOrigamiDebris(transform.position + Vector3.up * 0.5f, new Color(1.0f, 0.44f, 0.38f), 1.3f, poly.transform.position);
                    GameFeelManager.TriggerHitStop(0.054f, 0.05f);
                    GameFeelManager.AddCameraTrauma(0.45f, transform.position, 24f, PlayerType.Poly);
                    GameFeelManager.AddCameraFovPunch(2.8f, PlayerType.Poly);
                    GameFeelManager.TriggerRumble(PlayerType.Poly, 0.65f, 0.78f, 0.18f);
                }
                foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
        }

        public void ResetBarrier()
        {
            _broken = false;
            if (iceFracture == null) iceFracture = GetComponent<IceBoulderFractureController>();
            if (iceFracture != null)
            {
                iceFracture.ResetFracture();
                foreach (var c in GetComponents<Collider>()) c.enabled = true;
                return;
            }
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
        }
    }
}
