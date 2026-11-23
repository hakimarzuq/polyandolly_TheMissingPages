using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Dinding penghalang geser ritmis bergaya Biped 2 (buka-tutup jalur lebar secara halus).
    /// </summary>
    public class SlidingLaneBarrier : MonoBehaviour
    {
        [SerializeField] private Vector3 localSlideOffset = new Vector3(5.0f, 0f, 0f);
        [SerializeField] private float cycleSpeed = 0.55f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 _originLocalPos;
        private bool _cachedOrigin = false;

        public void Configure(Vector3 slideOffset, float speed = 0.55f, float phase = 0f)
        {
            localSlideOffset = slideOffset;
            cycleSpeed = speed;
            phaseOffset = phase;
            _originLocalPos = transform.localPosition;
            _cachedOrigin = true;
        }

        private void Awake()
        {
            if (!_cachedOrigin)
            {
                _originLocalPos = transform.localPosition;
                _cachedOrigin = true;
            }
        }

        private void FixedUpdate()
        {
            float raw = Mathf.PingPong((Time.fixedTime * cycleSpeed) + phaseOffset, 1.0f);
            float smooth = Mathf.SmoothStep(0f, 1f, raw);
            transform.localPosition = _originLocalPos + localSlideOffset * (smooth - 0.5f);
        }
    }
}
