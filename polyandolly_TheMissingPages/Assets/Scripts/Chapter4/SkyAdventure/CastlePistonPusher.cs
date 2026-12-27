using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter4.SkyAdventure
{
    /// <summary>
    /// Balok piston batu-kuningan tertanam di dinding sisi jembatan kastil.
    /// Siklus: Idle (2.1s) -> Telegraph Emas (0.85s) -> Dorong Cepat Melintang (0.38s) -> Hold (0.45s) -> Tarik (1.1s).
    /// Menggunakan BasePlayerController.ApplyKnockback agar dorongan 100% nyata (tidak ditimpa HandleMovement!).
    /// </summary>
    [DisallowMultipleComponent]
    public class CastlePistonPusher : MonoBehaviour
    {
        [SerializeField] private Transform ramTransform;
        [SerializeField] private Light telegraphLight;
        [SerializeField] private float strokeDistance = 5.6f;
        [SerializeField] private float idleDuration = 2.1f;
        [SerializeField] private float telegraphDuration = 0.85f;
        [SerializeField] private float extendDuration = 0.36f;
        [SerializeField] private float holdDuration = 0.45f;
        [SerializeField] private float retractDuration = 1.1f;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private float knockbackSpeed = 10.8f;
        [SerializeField] private float knockbackHop = 4.4f;

        private Rigidbody _rb;
        private Vector3 _retractedWorldPos;
        private Vector3 _pushWorldDir;
        private float _timer;
        private float _lastHitTime = -10f;
        private bool _isStriking;
        private float _currentExtend;

        public bool IsStriking => _isStriking;
        public float CurrentExtend => _currentExtend;

        private void Awake()
        {
            if (ramTransform == null) ramTransform = transform;
            _rb = ramTransform.GetComponent<Rigidbody>();
            if (_rb == null) _rb = ramTransform.gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _retractedWorldPos = ramTransform.position;
            // Root transform.right points straight into the bridge lane (push direction!)
            _pushWorldDir = transform.right.normalized;
            _timer = phaseOffset;
        }

        private void FixedUpdate()
        {
            if (ramTransform == null) return;
            float tTele = idleDuration;
            float tExt = tTele + telegraphDuration;
            float tHold = tExt + extendDuration;
            float tRet = tHold + holdDuration;
            float cycle = tRet + retractDuration;

            _timer = (_timer + Time.fixedDeltaTime) % Mathf.Max(0.5f, cycle);

            bool telegraph = false;
            _isStriking = false;
            float jitter = 0f;

            if (_timer < tTele)
            {
                _currentExtend = 0f;
            }
            else if (_timer < tExt)
            {
                telegraph = true;
                jitter = Mathf.Sin(Time.time * 48f) * 0.14f;
                _currentExtend = 0.25f + jitter;
            }
            else if (_timer < tHold)
            {
                _isStriking = true;
                float u = (_timer - tExt) / Mathf.Max(0.05f, extendDuration);
                _currentExtend = Mathf.Lerp(0.25f, strokeDistance, 1f - (1f - u) * (1f - u));
            }
            else if (_timer < tRet)
            {
                _isStriking = true;
                _currentExtend = strokeDistance;
            }
            else
            {
                float u = (_timer - tRet) / Mathf.Max(0.1f, retractDuration);
                _currentExtend = Mathf.Lerp(strokeDistance, 0f, u * u * (3f - 2f * u));
            }

            Vector3 targetPos = _retractedWorldPos + _pushWorldDir * _currentExtend;
            _rb.MovePosition(targetPos);

            if (telegraphLight != null) telegraphLight.enabled = telegraph || _isStriking;

            if (_isStriking && Time.time - _lastHitTime > 0.55f)
            {
                CheckPlayerStrike();
            }
        }

        private void CheckPlayerStrike()
        {
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                Vector3 rel = transform.InverseTransformPoint(p.transform.position);
                // Active strike zone extends from X = 0.0 to currentExtend + 0.85m, width Z = +-2.05m, height Y = -0.3..3.1m
                if (rel.x >= -0.2f && rel.x <= _currentExtend + 0.95f &&
                    Mathf.Abs(rel.z) <= 2.05f &&
                    rel.y >= -0.4f && rel.y <= 3.1f)
                {
                    Vector3 launch = _pushWorldDir * knockbackSpeed + Vector3.up * knockbackHop;
                    p.ApplyKnockback(launch, 0.34f);
                    _lastHitTime = Time.time;
                    break;
                }
            }
        }

        public void Configure(Transform ram, Light teleLight, float stroke = 5.6f, float phase = 0f, float kbSpeed = 10.8f)
        {
            ramTransform = ram;
            telegraphLight = teleLight;
            strokeDistance = stroke;
            phaseOffset = phase;
            knockbackSpeed = kbSpeed;
        }
    }
}
