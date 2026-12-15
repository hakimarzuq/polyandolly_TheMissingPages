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
        private Quaternion _originLocalRot = Quaternion.identity;
        private bool _cachedOrigin = false;
        private float _prevRaw = 0f;
        private int _prevDir = 0;

        public void Configure(Vector3 slideOffset, float speed = 0.55f, float phase = 0f)
        {
            localSlideOffset = slideOffset;
            cycleSpeed = speed;
            phaseOffset = phase;
            _originLocalPos = transform.localPosition;
            _originLocalRot = transform.localRotation;
            _cachedOrigin = true;
        }

        private void Awake()
        {
            if (!_cachedOrigin)
            {
                _originLocalPos = transform.localPosition;
                _originLocalRot = transform.localRotation;
                _cachedOrigin = true;
            }
        }

        private void FixedUpdate()
        {
            float raw = Mathf.PingPong((Time.fixedTime * cycleSpeed) + phaseOffset, 1.0f);
            int dir = raw > _prevRaw ? 1 : (raw < _prevRaw ? -1 : _prevDir);
            if (Application.isPlaying && _prevDir != 0 && dir != _prevDir)
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch1SlidingBarrierMove?.PlayAt(transform.position, 0.85f);
            }
            _prevRaw = raw;
            _prevDir = dir;

            float smooth = Mathf.SmoothStep(0f, 1f, raw);
            transform.localPosition = _originLocalPos + (_originLocalRot * localSlideOffset) * (smooth - 0.5f);
        }
    }
}
