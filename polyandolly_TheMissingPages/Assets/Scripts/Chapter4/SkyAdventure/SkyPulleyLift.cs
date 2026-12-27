using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter4.SkyAdventure
{
    /// <summary>
    /// Lift katrol vertikal kinematis untuk melintasi beda elevasi pulau langit (Babak 1).
    /// Memakai Rigidbody.MovePosition + jeda santai di dasar & puncak + carry pemain anti-clipping.
    /// </summary>
    [DisallowMultipleComponent]
    public class SkyPulleyLift : MonoBehaviour
    {
        [SerializeField] private Transform platformTransform;
        [SerializeField] private float travelHeight = 3.5f;
        [SerializeField] private float moveDuration = 2.4f;
        [SerializeField] private float dwellDuration = 1.8f;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private float platformHalfExtent = 4.1f;

        private Rigidbody _rb;
        private Vector3 _bottomWorldPos;
        private Vector3 _lastPlatformPos;
        private float _timer;

        public float CurrentHeightOffset => platformTransform != null ? platformTransform.position.y - _bottomWorldPos.y : 0f;

        private void Awake()
        {
            if (platformTransform == null) platformTransform = transform;
            _rb = platformTransform.GetComponent<Rigidbody>();
            if (_rb == null) _rb = platformTransform.gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _bottomWorldPos = platformTransform.position;
            _lastPlatformPos = _bottomWorldPos;
            _timer = phaseOffset;
        }

        private void FixedUpdate()
        {
            if (platformTransform == null) return;
            float cycle = dwellDuration + moveDuration + dwellDuration + moveDuration;
            _timer = (_timer + Time.fixedDeltaTime) % Mathf.Max(0.2f, cycle);

            float u;
            if (_timer < dwellDuration)
                u = 0f;
            else if (_timer < dwellDuration + moveDuration)
                u = SmoothStep01((_timer - dwellDuration) / moveDuration);
            else if (_timer < dwellDuration * 2f + moveDuration)
                u = 1f;
            else
                u = 1f - SmoothStep01((_timer - (dwellDuration * 2f + moveDuration)) / moveDuration);

            Vector3 targetPos = _bottomWorldPos + Vector3.up * (travelHeight * u);
            Vector3 delta = targetPos - _lastPlatformPos;
            _rb.MovePosition(targetPos);

            // Carry riders smoothly without vertical clipping or drift
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                Vector3 rel = p.transform.position - _lastPlatformPos;
                if (Mathf.Abs(rel.x) > platformHalfExtent || Mathf.Abs(rel.z) > platformHalfExtent) continue;
                if (rel.y < -0.55f || rel.y > 1.85f) continue;

                var prb = p.GetComponent<Rigidbody>();
                if (prb != null && !prb.isKinematic && Mathf.Abs(delta.y) > 0.0001f)
                {
                    prb.position += new Vector3(0f, delta.y, 0f);
                }
                p.SetActivePlatformVelocity(Vector3.zero);
            }

            _lastPlatformPos = targetPos;
        }

        private static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public void Configure(Transform platform, float height, float moveSec = 2.4f, float dwellSec = 1.8f, float phase = 0f)
        {
            platformTransform = platform;
            travelHeight = height;
            moveDuration = moveSec;
            dwellDuration = dwellSec;
            phaseOffset = phase;
        }
    }
}
