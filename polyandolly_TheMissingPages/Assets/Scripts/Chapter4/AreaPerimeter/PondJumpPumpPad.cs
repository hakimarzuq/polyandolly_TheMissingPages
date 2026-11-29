using System;
using System.Collections;
using PolyAndOlly.Player;
using UnityEngine;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Pompa injak bergaya papercraft/kardus biru untuk Tahap 3 Kolam Ikan.
    /// Mendeteksi lompatan & pendaratan Poly/Olly di atas tutup pompa (TopCap),
    /// menekan poros akordeon (Bellows), menyemprotkan air dari selang (WaterJet),
    /// dan melaporkan kenaikan persentase pengisian air kolam.
    /// </summary>
    public class PondJumpPumpPad : MonoBehaviour
    {
        [Header("Pump Hierarchy References")]
        [SerializeField] private Transform bellowsTransform;
        [SerializeField] private Transform topCapTransform;
        [SerializeField] private Transform waterJetTransform;
        [SerializeField] private Collider barrelCollider;
        [SerializeField] private Collider topCapCollider;

        [Header("Stomp Tuning")]
        [SerializeField] private float detectionRadius = 0.92f;
        [SerializeField] private float restHeightOffset = 1.05f;
        [SerializeField] private float stompCompressionMeters = 0.30f;
        [SerializeField] private float retriggerCooldown = 0.24f;
        [SerializeField] private float lockedFeedbackCooldown = 0.90f;
        [SerializeField] private float jetDisplayDuration = 0.65f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;

        private BasePlayerController[] _players;
        private bool[] _wasAirborneOrOff = new bool[4];
        private float _lastTriggerTime = -10f;
        private float _lastLockedFeedbackTime = -10f;
        private bool _pumpingEnabled;
        private bool _lockedFeedbackEnabled;

        private Vector3 _topCapRestLocalPos;
        private Vector3 _bellowsRestLocalScale = Vector3.one;
        private Vector3 _waterJetRestLocalScale = Vector3.one;
        private bool _cachedRest;
        private float _jetHideTimer;
        private Coroutine _bounceRoutine;

        public event Action<PondJumpPumpPad> OnPumpStomped;
        public event Action<PondJumpPumpPad> OnLockedPumpTouched;

        public bool IsPumpingEnabled => _pumpingEnabled;

        public void ConfigurePump(
            Transform bellows,
            Transform topCap,
            Transform waterJet,
            Collider barrelCol,
            Collider capCol)
        {
            bellowsTransform = bellows;
            topCapTransform = topCap;
            waterJetTransform = waterJet;
            barrelCollider = barrelCol;
            topCapCollider = capCol;
            CacheRestTransforms();
            ResetPumpVisual();
        }

        public void SetPumpingEnabled(bool enabled)
        {
            _pumpingEnabled = enabled;
            if (enabled)
            {
                _lockedFeedbackEnabled = false;
            }
            if (!enabled && waterJetTransform != null)
            {
                waterJetTransform.gameObject.SetActive(false);
            }
            for (int i = 0; i < _wasAirborneOrOff.Length; i++)
            {
                _wasAirborneOrOff[i] = true;
            }
        }

        public void SetLockedFeedbackEnabled(bool allowLockedFeedback)
        {
            _lockedFeedbackEnabled = allowLockedFeedback && !_pumpingEnabled;
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            CacheRestTransforms();
            ResetPumpVisual();
        }

        private void CacheRestTransforms()
        {
            if (_cachedRest) return;
            if (topCapTransform != null) _topCapRestLocalPos = topCapTransform.localPosition;
            if (bellowsTransform != null) _bellowsRestLocalScale = bellowsTransform.localScale;
            if (waterJetTransform != null) _waterJetRestLocalScale = waterJetTransform.localScale;
            _cachedRest = true;
        }

        public void ResetPumpVisual()
        {
            CacheRestTransforms();
            if (_bounceRoutine != null) { StopCoroutine(_bounceRoutine); _bounceRoutine = null; }
            if (topCapTransform != null) topCapTransform.localPosition = _topCapRestLocalPos;
            if (bellowsTransform != null) bellowsTransform.localScale = _bellowsRestLocalScale;
            if (waterJetTransform != null)
            {
                waterJetTransform.localScale = _waterJetRestLocalScale;
                waterJetTransform.gameObject.SetActive(false);
            }
            _jetHideTimer = 0f;
        }

        private void Update()
        {
            if (_jetHideTimer > 0f)
            {
                _jetHideTimer -= Time.deltaTime;
                if (waterJetTransform != null && waterJetTransform.gameObject.activeSelf)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 28f) * 0.08f;
                    waterJetTransform.localScale = _waterJetRestLocalScale * pulse;
                }
                if (_jetHideTimer <= 0f && waterJetTransform != null)
                {
                    waterJetTransform.gameObject.SetActive(false);
                }
            }

            if (!gameObject.activeInHierarchy || (!_pumpingEnabled && !_lockedFeedbackEnabled))
                return;

            if (_players == null || _players.Length == 0)
            {
                _players = UnityEngine.Object.FindObjectsByType<BasePlayerController>();
                if (_players != null && _players.Length > _wasAirborneOrOff.Length)
                    _wasAirborneOrOff = new bool[_players.Length];
                for (int k = 0; k < _wasAirborneOrOff.Length; k++) _wasAirborneOrOff[k] = true;
            }

            if (_players == null || _players.Length == 0)
                return;

            Vector3 capWorldCenter = topCapTransform != null
                ? topCapTransform.position
                : (transform.position + Vector3.up * restHeightOffset);
            float capTopY = transform.position.y + restHeightOffset;

            for (int i = 0; i < _players.Length; i++)
            {
                BasePlayerController player = _players[i];
                if (player == null || !player.gameObject.activeInHierarchy)
                    continue;

                Vector3 pPos = player.transform.position;
                float dx = pPos.x - capWorldCenter.x;
                float dz = pPos.z - capWorldCenter.z;
                bool insideHoriz = (dx * dx + dz * dz) <= (detectionRadius * detectionRadius);

                Rigidbody rb = player.GetComponent<Rigidbody>();
                float vy = rb != null ? rb.linearVelocity.y : 0f;

                if (!insideHoriz || pPos.y > capTopY + 0.36f || vy > 1.35f)
                {
                    _wasAirborneOrOff[i] = true;
                    continue;
                }

                bool onCapZone = pPos.y >= capTopY - 0.38f && pPos.y <= capTopY + 0.34f;
                if (!_wasAirborneOrOff[i] || !onCapZone || vy > 0.85f)
                    continue;

                if (_pumpingEnabled)
                {
                    if ((Time.time - _lastTriggerTime) >= retriggerCooldown)
                    {
                        _wasAirborneOrOff[i] = false;
                        TriggerStompInternal();
                    }
                }
                else if (_lockedFeedbackEnabled && (Time.time - _lastLockedFeedbackTime) >= lockedFeedbackCooldown)
                {
                    _wasAirborneOrOff[i] = false;
                    TriggerLockedFeedbackInternal();
                }
            }
        }

        public void ForceTriggerStomp()
        {
            if (!_pumpingEnabled) return;
            TriggerStompInternal();
        }

        private void TriggerLockedFeedbackInternal()
        {
            _lastLockedFeedbackTime = Time.time;
            if (audioSource != null)
            {
                AudioClip lockedClip = Chapter4AudioSynth.GetChalkWrongClip();
                if (lockedClip != null)
                {
                    audioSource.pitch = 0.95f;
                    audioSource.PlayOneShot(lockedClip, 0.45f);
                }
            }
            OnLockedPumpTouched?.Invoke(this);
        }

        private void TriggerStompInternal()
        {
            _lastTriggerTime = Time.time;
            CacheRestTransforms();

            if (_bounceRoutine != null) StopCoroutine(_bounceRoutine);
            _bounceRoutine = StartCoroutine(PumpBounceRoutine());

            if (waterJetTransform != null)
            {
                waterJetTransform.gameObject.SetActive(true);
                waterJetTransform.localScale = _waterJetRestLocalScale;
                _jetHideTimer = jetDisplayDuration;
            }

            if (Application.isPlaying && PolyAndOlly.Audio.AudioManager.Library?.ch4PumpBellows != null)
            {
                PolyAndOlly.Audio.AudioManager.Library.ch4PumpBellows.PlayAt(transform.position, 0.88f);
                PolyAndOlly.Audio.AudioManager.Library.ch4PondFishSplash?.PlayAt(transform.position, 0.62f, 1.1f);
            }
            else if (audioSource != null)
            {
                AudioClip pop = Chapter4AudioSynth.GetFencePopClip();
                if (pop != null)
                {
                    audioSource.pitch = 0.88f;
                    audioSource.PlayOneShot(pop, 0.72f);
                }
                AudioClip splash = Chapter4AudioSynth.GetWaterGrowClip();
                if (splash != null)
                {
                    audioSource.pitch = 1.15f;
                    audioSource.PlayOneShot(splash, 0.58f);
                }
            }

            OnPumpStomped?.Invoke(this);
        }

        private IEnumerator PumpBounceRoutine()
        {
            // Compress down quickly (0.11s), brief hold (0.05s), spring back up (0.24s)
            float downDur = 0.11f;
            float holdDur = 0.05f;
            float upDur = 0.24f;

            Vector3 localDownAxis = topCapTransform != null && topCapTransform.parent != null
                ? topCapTransform.parent.InverseTransformDirection(Vector3.down)
                : Vector3.down;

            void ApplyCompress(float frac)
            {
                if (topCapTransform != null)
                    topCapTransform.localPosition = _topCapRestLocalPos + localDownAxis * (stompCompressionMeters * frac);

                if (bellowsTransform != null)
                {
                    float scaleFactor = Mathf.Lerp(1.0f, 0.28f, frac);
                    Vector3 upLocal = bellowsTransform.InverseTransformDirection(Vector3.up);
                    if (Mathf.Abs(upLocal.z) >= Mathf.Abs(upLocal.y) && Mathf.Abs(upLocal.z) >= Mathf.Abs(upLocal.x))
                        bellowsTransform.localScale = new Vector3(_bellowsRestLocalScale.x * (1f + 0.08f * frac), _bellowsRestLocalScale.y * (1f + 0.08f * frac), _bellowsRestLocalScale.z * scaleFactor);
                    else
                        bellowsTransform.localScale = new Vector3(_bellowsRestLocalScale.x, _bellowsRestLocalScale.y * scaleFactor, _bellowsRestLocalScale.z);
                }
            }

            float e = 0f;
            while (e < downDur)
            {
                e += Time.deltaTime;
                ApplyCompress(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e / downDur)));
                yield return null;
            }
            ApplyCompress(1f);

            yield return new WaitForSeconds(holdDur);

            e = 0f;
            while (e < upDur)
            {
                e += Time.deltaTime;
                float t = Mathf.Clamp01(e / upDur);
                float easeOut = 1f - Mathf.Pow(1f - t, 2.5f);
                ApplyCompress(1f - easeOut);
                yield return null;
            }
            ApplyCompress(0f);
            _bounceRoutine = null;
        }
    }
}
