using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.GlassBridge
{
    /// <summary>
    /// Zona trigger lingkaran di lantai platform tempat pemain berdiri.
    /// Mendukung deteksi ganda (Physics Trigger + Proximity Fallback) untuk kehandalan 100%.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CheckpointCircleZone : MonoBehaviour
    {
        [Header("Visuals")]
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private Color idleColor = new Color(0.1f, 0.85f, 1.0f, 1.0f); // Cyan
        [SerializeField] private Color activeColor = new Color(0.2f, 1.0f, 0.35f, 1.0f); // Bright Green

        [Header("Detection Settings")]
        [SerializeField] private float detectionRadius = 1.6f;
        [SerializeField] private float detectionHeight = 3.0f;

        private Material _runtimeMat;
        private BasePlayerController _triggerOccupant;
        private BasePlayerController _proximityOccupant;
        private BasePlayerController _currentOccupant;
        private static BasePlayerController[] _cachedPlayers;
        private static float _lastPlayerCacheTime = -999f;

        public bool IsOccupied => _currentOccupant != null;
        public BasePlayerController Occupant => _currentOccupant;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _cachedPlayers = null;
            _lastPlayerCacheTime = -999f;
        }

        private void Awake()
        {
            if (ringRenderer == null) ringRenderer = GetComponentInChildren<Renderer>();
            if (ringRenderer != null)
            {
                _runtimeMat = ringRenderer.material;
                SetColor(idleColor);
            }
        }

        private void OnEnable()
        {
            SetColor(_currentOccupant != null ? activeColor : idleColor);
        }

        private void Update()
        {
            // Proximity check fallback setiap frame agar deteksi 100% responsif
            CheckProximity();
        }

        private void CheckProximity()
        {
            bool needsRefresh = _cachedPlayers == null || _cachedPlayers.Length == 0 ||
                                Mathf.Abs(Time.unscaledTime - _lastPlayerCacheTime) > 0.5f;

            if (!needsRefresh && _cachedPlayers != null)
            {
                for (int i = 0; i < _cachedPlayers.Length; i++)
                {
                    if (_cachedPlayers[i] == null)
                    {
                        needsRefresh = true;
                        break;
                    }
                }
            }

            if (needsRefresh)
            {
#if UNITY_6000_0_OR_NEWER
                _cachedPlayers = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#else
                _cachedPlayers = Object.FindObjectsOfType<BasePlayerController>();
#endif
                _lastPlayerCacheTime = Time.unscaledTime;
            }

            BasePlayerController closest = null;
            float minDistSqr = detectionRadius * detectionRadius;
            Vector3 myPos = transform.position;

            if (_cachedPlayers != null)
            {
                for (int i = 0; i < _cachedPlayers.Length; i++)
                {
                    var p = _cachedPlayers[i];
                    if (p == null || !p.gameObject.activeInHierarchy) continue;

                    Vector3 pPos = p.transform.position;
                    float dy = Mathf.Abs(pPos.y - myPos.y);
                    if (dy > detectionHeight) continue;

                    float dx = pPos.x - myPos.x;
                    float dz = pPos.z - myPos.z;
                    float distSqr = dx * dx + dz * dz;

                    if (distSqr <= minDistSqr)
                    {
                        closest = p;
                        minDistSqr = distSqr;
                    }
                }
            }

            _proximityOccupant = closest;
            EvaluateOccupant();
        }

        private void OnTriggerEnter(Collider other)
        {
            HandlePlayerContact(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (_triggerOccupant == null)
            {
                HandlePlayerContact(other);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var p = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (p != null && p == _triggerOccupant)
            {
                _triggerOccupant = null;
                EvaluateOccupant();
            }
        }

        private void HandlePlayerContact(Collider col)
        {
            var p = col.GetComponent<BasePlayerController>() ?? col.GetComponentInParent<BasePlayerController>();
            if (p != null)
            {
                _triggerOccupant = p;
                EvaluateOccupant();
            }
        }

        private void EvaluateOccupant()
        {
            BasePlayerController effectiveOccupant = _triggerOccupant != null ? _triggerOccupant : _proximityOccupant;

            if (effectiveOccupant != null && (!effectiveOccupant.gameObject.activeInHierarchy || effectiveOccupant.enabled == false))
            {
                if (_triggerOccupant == effectiveOccupant) _triggerOccupant = null;
                if (_proximityOccupant == effectiveOccupant) _proximityOccupant = null;
                effectiveOccupant = null;
            }

            if (_currentOccupant != effectiveOccupant)
            {
                _currentOccupant = effectiveOccupant;
                SetColor(_currentOccupant != null ? activeColor : idleColor);
            }
        }

        public void SetColor(Color c)
        {
            if (_runtimeMat != null)
            {
                _runtimeMat.color = c;
                if (_runtimeMat.HasProperty("_BaseColor")) _runtimeMat.SetColor("_BaseColor", c);
                if (_runtimeMat.HasProperty("_EmissionColor"))
                {
                    _runtimeMat.EnableKeyword("_EMISSION");
                    _runtimeMat.SetColor("_EmissionColor", c * 1.5f);
                }
            }
        }

        public void ConfigureVisual(Renderer rend, Color idleCol, Color activeCol)
        {
            ringRenderer = rend;
            idleColor = idleCol;
            activeColor = activeCol;
            if (ringRenderer != null)
            {
                _runtimeMat = ringRenderer.material;
                SetColor(idleColor);
            }
        }
    }
}
