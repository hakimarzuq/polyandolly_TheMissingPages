using UnityEngine;
using PolyAndOlly.Core;

namespace PolyAndOlly.VFX
{
    /// <summary>
    /// Time-sliced distance culler for looping decorative world ParticleSystems.
    /// Pauses simulation beyond cullDistance and resumes within resumeDistance (hysteresis)
    /// without allocating memory on Update.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ParticleSystem))]
    public class ParticleDistanceCuller : MonoBehaviour
    {
        [Tooltip("Players farther than this distance cause the particle system to pause.")]
        [SerializeField] private float cullDistance = 65f;
        [Tooltip("Players closer than this distance cause the paused particle system to resume.")]
        [SerializeField] private float resumeDistance = 58f;
        [Tooltip("Interval in seconds between distance checks (staggered per instance).")]
        [SerializeField] private float checkInterval = 0.25f;

        private ParticleSystem _ps;
        private Transform _cachedTransform;
        private float _nextCheckTime;
        private bool _isCulled;

        public float CullDistance { get => cullDistance; set => cullDistance = Mathf.Max(1f, value); }
        public float ResumeDistance { get => resumeDistance; set => resumeDistance = Mathf.Clamp(value, 0.5f, cullDistance); }
        public bool IsCulled => _isCulled;

        private void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
            _cachedTransform = transform;
            _nextCheckTime = Time.unscaledTime + Random.Range(0f, Mathf.Max(0.05f, checkInterval));
        }

        private void OnEnable()
        {
            if (_ps == null) _ps = GetComponent<ParticleSystem>();
            if (_cachedTransform == null) _cachedTransform = transform;
            _nextCheckTime = Time.unscaledTime + Random.Range(0f, Mathf.Max(0.05f, checkInterval));
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (Time.unscaledTime < _nextCheckTime) return;

            _nextCheckTime = Time.unscaledTime + Mathf.Max(0.05f, checkInterval);
            ForceEvaluateNow();
        }

        public static bool EvaluateHysteresis(float minDistSqr, bool currentlyCulled, float cullDist, float resumeDist)
        {
            if (!currentlyCulled)
            {
                return minDistSqr > (cullDist * cullDist);
            }
            return minDistSqr > (resumeDist * resumeDist);
        }

        public void ForceEvaluateNow()
        {
            if (_ps == null) _ps = GetComponent<ParticleSystem>();
            if (_ps == null) return;
            if (_cachedTransform == null) _cachedTransform = transform;

            Vector3 myPos = _cachedTransform.position;
            float minDistSqr = float.MaxValue;

            var players = RuntimeEntityRegistry.GetPlayers();
            if (players != null && players.Count > 0)
            {
                for (int i = 0; i < players.Count; i++)
                {
                    var p = players[i];
                    if (p == null || !p.gameObject.activeInHierarchy) continue;
                    float dSqr = (p.transform.position - myPos).sqrMagnitude;
                    if (dSqr < minDistSqr) minDistSqr = dSqr;
                }
            }

            if (minDistSqr == float.MaxValue)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    minDistSqr = (mainCam.transform.position - myPos).sqrMagnitude;
                }
                else
                {
                    return;
                }
            }

            bool shouldCull = EvaluateHysteresis(minDistSqr, _isCulled, cullDistance, resumeDistance);
            if (shouldCull == _isCulled) return;

            _isCulled = shouldCull;
            if (_isCulled)
            {
                _ps.Pause(true);
            }
            else
            {
                _ps.Play(true);
            }
        }
    }
}
