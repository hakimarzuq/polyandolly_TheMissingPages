using System.Collections.Generic;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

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
        private Renderer _discRenderer;
        private bool _isLockedGreen = false;
        private BasePlayerController _triggerOccupant;
        private BasePlayerController _proximityOccupant;
        private BasePlayerController _currentOccupant;
        private static BasePlayerController[] _cachedPlayers;
        private static float _lastPlayerCacheTime = -999f;

        public bool IsOccupied => _currentOccupant != null;
        public BasePlayerController Occupant => _currentOccupant;
        public bool IsLockedGreen => _isLockedGreen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _cachedPlayers = null;
            _lastPlayerCacheTime = -999f;
        }

        private void Awake()
        {
            if (ringRenderer == null)
            {
                Transform ringTr = transform.Find("GlowRing");
                ringRenderer = ringTr != null ? ringTr.GetComponent<Renderer>() : GetComponentInChildren<Renderer>();
            }
            if (ringRenderer != null)
            {
                _runtimeMat = ringRenderer.material;
            }

            Transform discTr = transform.Find("DiscMesh");
            if (discTr != null)
            {
                _discRenderer = discTr.GetComponent<Renderer>();
                if (_discRenderer != null)
                {
                    // Nonaktifkan renderer DiscMesh yang bertumpuk di dalam GlowRing untuk mencegah Z-fighting/kedip
                    _discRenderer.enabled = false;
                }
            }

            // INI REVISI DARI DOSEN, JANGAN DIUBAH! (Hapus label "BERDIRI DI SINI" jika masih ada sisa di scene/prefab)
            Transform padLabel = transform.Find("PadLabel");
            if (padLabel != null)
            {
                padLabel.gameObject.SetActive(false);
            }

            ApplyVisualState(_isLockedGreen);
        }

        private void OnEnable()
        {
            ApplyVisualState(_isLockedGreen || _currentOccupant != null);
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
                if (!_isLockedGreen)
                {
                    ApplyVisualState(_currentOccupant != null);
                    if (Application.isPlaying && _currentOccupant != null)
                    {
                        float pitch = _currentOccupant.Type == PlayerType.Poly ? 1.12f : 0.92f;
                        PolyAndOlly.Audio.AudioManager.Library?.sharedCircleZoneStep?.PlayAt(transform.position, 0.78f, pitch);
                    }
                }
            }
        }

        // INI REVISI DARI DOSEN, JANGAN DIUBAH!
        // Mengunci warna circle pad tetap hijau permanen setelah kedua player membaca materi (kebal saat mati/respawn/injak ulang).
        public void LockGreen()
        {
            if (!_isLockedGreen && Application.isPlaying)
            {
                AudioManager.Library?.sharedCircleZoneLock?.PlayAt(transform.position, 0.85f);
                AudioManager.Library?.vfxConfettiPopper?.PlayAt(transform.position, 0.80f);
                VFXManager.Play(VFXId.CheckpointConfetti, transform.position + Vector3.up * 0.3f, Vector3.up, 0.9f);
                GameFeelManager.TriggerRumble(null, 0.20f, 0.32f, 0.11f);
            }
            _isLockedGreen = true;
            ApplyVisualState(true);
        }

        public void UnlockAndReset()
        {
            _isLockedGreen = false;
            ApplyVisualState(_currentOccupant != null);
        }

        private void ApplyVisualState(bool green)
        {
            SetColor(green ? activeColor : idleColor);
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
            if (ringRenderer != null && Application.isPlaying)
            {
                _runtimeMat = ringRenderer.material;
                ApplyVisualState(_isLockedGreen);
            }
        }
    }
}
