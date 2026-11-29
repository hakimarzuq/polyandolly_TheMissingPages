using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Gerbang batu kuno Zona 1: naik ketika batu pemberat diangkat Olly via Telekinesis,
    /// dan terkunci terbuka permanen jika Poly (0.333x) melewati celah pagar untuk menekan tombol kunci.
    /// </summary>
    public class TelekinesisCounterweightGate : MonoBehaviour
    {
        [SerializeField] private Transform gateDoor;
        [SerializeField] private TelekinesisAnchorItem counterweightStone;
        [SerializeField] private float closedLocalY = 2.0f;
        [SerializeField] private float openLocalY = 6.2f;
        [SerializeField] private float liftThreshold = 2.6f;
        [SerializeField] private float dislodgeDistance = 0.9f;

        private bool _lockedOpen = false;
        private Collider _gateCollider;
        private AudioSource _grindLoopSource;

        public void Configure(Transform door, TelekinesisAnchorItem stone, float closedY = 2.0f, float openY = 6.2f)
        {
            gateDoor = door;
            counterweightStone = stone;
            closedLocalY = closedY;
            openLocalY = openY;
            if (gateDoor != null) _gateCollider = gateDoor.GetComponent<Collider>();
        }

        public void LockOpenPermanently()
        {
            if (!_lockedOpen && Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.sharedCircleZoneLock?.PlayAt(gateDoor != null ? gateDoor.position : transform.position, 0.88f);
            }
            _lockedOpen = true;
            if (counterweightStone != null) counterweightStone.SnapIntoTarget();
        }

        private void Update()
        {
            if (gateDoor == null) return;

            float ratio = 0f;
            if (_lockedOpen)
            {
                ratio = 1f;
            }
            else if (counterweightStone != null)
            {
                if (counterweightStone.IsHeld || counterweightStone.IsDislodgedFromHome(dislodgeDistance))
                {
                    ratio = 1f;
                }
                else
                {
                    float lifted = Mathf.Max(0f, counterweightStone.transform.position.y - counterweightStone.HomePosition.y);
                    ratio = Mathf.Clamp01(lifted / liftThreshold);
                }
            }

            Vector3 lp = gateDoor.localPosition;
            float targetY = Mathf.Lerp(closedLocalY, openLocalY, ratio);
            bool moving = Mathf.Abs(targetY - lp.y) > 0.08f;
            lp.y = Mathf.Lerp(lp.y, targetY, Time.deltaTime * 6f);
            gateDoor.localPosition = lp;

            if (Application.isPlaying)
            {
                if (moving)
                {
                    if (_grindLoopSource == null)
                    {
                        var lib = PolyAndOlly.Audio.AudioManager.Library;
                        if (lib != null && lib.ch1GateStoneGrindLoop != null)
                        {
                            _grindLoopSource = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(gateDoor.gameObject, lib.ch1GateStoneGrindLoop, 0.62f, 3f, 22f, 0.88f);
                        }
                    }
                    if (_grindLoopSource != null && !_grindLoopSource.isPlaying) _grindLoopSource.Play();
                }
                else if (_grindLoopSource != null && _grindLoopSource.isPlaying)
                {
                    _grindLoopSource.Stop();
                }
            }

            if (_gateCollider == null) _gateCollider = gateDoor.GetComponent<Collider>();
            if (_gateCollider != null)
            {
                _gateCollider.enabled = ratio < 0.72f;
            }
        }
    }
}
