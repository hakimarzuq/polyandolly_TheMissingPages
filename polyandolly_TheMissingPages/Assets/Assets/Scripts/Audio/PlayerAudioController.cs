using UnityEngine;
using PolyAndOlly.Player;

namespace PolyAndOlly.Audio
{
    /// <summary>
    /// Non-intrusive co-op character audio feel attached to Poly and Olly:
    /// - Distance-accumulated footsteps with surface raycasting & Poly size-reactive pitch/weight
    /// - Jump, Double Jump, Landing (velocity-scaled), Ground Slam descent whoosh
    /// - Poly Size Shifting musical grow/shrink + Olly Telekinesis velocity-modulated hold loop
    /// - Biped-style non-verbal vocal chirps on jumps & special actions
    /// </summary>
    public class PlayerAudioController : MonoBehaviour
    {
        [Header("Character References (Auto-Resolved if Empty)")]
        [SerializeField] private BasePlayerController playerController;
        [SerializeField] private PolyController polyController;
        [SerializeField] private OllyController ollyController;
        [SerializeField] private OllyTelekinesis ollyTelekinesis;
        [SerializeField] private PlayerSlam playerSlam;

        [Header("Footstep Tuning")]
        [SerializeField] private float baseStrideMeters = 1.35f;
        [SerializeField] private float sprintStrideMultiplier = 0.86f;
        [SerializeField] private float surfaceRayLength = 0.85f;
        [SerializeField] private LayerMask groundRayMask = ~0;

        [Header("Biped-Style Vocal Chirps")]
        [SerializeField] private bool enableVocalChirps = true;
        [SerializeField, Range(0f, 1f)] private float jumpChirpChance = 0.55f;
        [SerializeField] private float vocalCooldownSeconds = 0.65f;

        private bool _wasGrounded = true;
        private int _prevJumpCount = 0;
        private float _peakAirDownSpeed = 0f;
        private float _distanceAccum = 0f;
        private Vector3 _lastPos;
        private float _lastVocalTime = -10f;
        private PlayerSlam.SlamState _prevSlamState = PlayerSlam.SlamState.Idle;
        private PolySizeState _lastPolySize = PolySizeState.Normal;

        // Telekinesis hold loop source
        private AudioSource _tkLoopSource;
        private bool _wasHoldingTk = false;
        private Vector3 _lastHeldObjPos;

        private void Awake()
        {
            if (playerController == null) playerController = GetComponent<BasePlayerController>();
            if (polyController == null) polyController = GetComponent<PolyController>();
            if (ollyController == null) ollyController = GetComponent<OllyController>();
            if (ollyTelekinesis == null) ollyTelekinesis = GetComponent<OllyTelekinesis>();
            if (playerSlam == null) playerSlam = GetComponent<PlayerSlam>();

            _lastPos = transform.position;
            if (polyController != null)
            {
                _lastPolySize = polyController.CurrentSizeState;
            }
        }

        private void OnEnable()
        {
            if (polyController != null)
            {
                polyController.OnSizeStateChanged += HandlePolySizeChanged;
                _lastPolySize = polyController.CurrentSizeState;
            }
        }

        private void OnDisable()
        {
            if (polyController != null)
            {
                polyController.OnSizeStateChanged -= HandlePolySizeChanged;
            }
            if (_tkLoopSource != null && _tkLoopSource.isPlaying)
            {
                _tkLoopSource.Stop();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0.001f || playerController == null) return;

            var lib = AudioManager.Library;
            if (lib == null) return;

            Vector3 vel = playerController.GetLinearVelocity();
            bool grounded = playerController.IsGrounded;
            int jumpCnt = playerController.JumpCount;
            PlayerSlam.SlamState slamState = playerSlam != null ? playerSlam.CurrentState : PlayerSlam.SlamState.Idle;

            // 1. Slam Descent Whoosh
            if (slamState == PlayerSlam.SlamState.Descending && _prevSlamState != PlayerSlam.SlamState.Descending)
            {
                lib.slamDescent?.PlayAt(transform.position, 0.9f);
            }

            // 2. Jump & Double Jump Detection
            if (jumpCnt > _prevJumpCount && vel.y > 1.5f)
            {
                float sizePitch = GetPolySizePitchMultiplier();
                if (polyController != null)
                {
                    if (jumpCnt >= 2)
                    {
                        lib.polyDoubleJump?.PlayAt(transform.position, 0.95f, sizePitch);
                        TryPlayChirp(lib.polyChirpHappy, 0.85f, sizePitch);
                    }
                    else
                    {
                        lib.polyJump?.PlayAt(transform.position, 0.90f, sizePitch);
                        if (Random.value <= jumpChirpChance)
                        {
                            TryPlayChirp(lib.polyChirpEffort, 0.72f, sizePitch);
                        }
                    }
                }
                else
                {
                    lib.ollyJump?.PlayAt(transform.position, 0.90f, 1.0f);
                    if (Random.value <= jumpChirpChance)
                    {
                        TryPlayChirp(lib.ollyChirpEffort, 0.72f, 1.0f);
                    }
                }
            }

            // 3. Airborne Fall Speed & Landing
            if (!grounded)
            {
                if (vel.y < 0f)
                {
                    _peakAirDownSpeed = Mathf.Max(_peakAirDownSpeed, -vel.y);
                }
            }
            else if (!_wasGrounded && grounded)
            {
                // Skip duplicate land sound if PlayerSlam just fired its heavy impact
                bool justSlammed = (slamState == PlayerSlam.SlamState.Stunned || _prevSlamState == PlayerSlam.SlamState.Descending);
                if (!justSlammed && _peakAirDownSpeed > 2.0f)
                {
                    float sizePitch = GetPolySizePitchMultiplier();
                    float vol = Mathf.Clamp(_peakAirDownSpeed / 14f, 0.35f, 1.0f);
                    if (_peakAirDownSpeed >= 10.5f)
                    {
                        lib.landHeavy?.PlayAt(transform.position, vol, sizePitch);
                    }
                    else
                    {
                        lib.landSoft?.PlayAt(transform.position, vol, sizePitch);
                    }
                }
                _peakAirDownSpeed = 0f;
                _distanceAccum = 0f;
            }

            // 4. Distance-Based Footsteps
            UpdateFootsteps(lib, grounded, vel);

            // 5. Olly Telekinesis Hold Loop
            UpdateTelekinesisLoop(lib);

            _wasGrounded = grounded;
            _prevJumpCount = jumpCnt;
            _prevSlamState = slamState;
        }

        private void UpdateFootsteps(AudioLibrarySO lib, bool grounded, Vector3 vel)
        {
            Vector3 curPos = transform.position;
            Vector3 horizDelta = curPos - _lastPos;
            horizDelta.y = 0f;
            _lastPos = curPos;

            if (!grounded || playerController.IsMovementLocked || playerController.IsMountedVehicle)
            {
                _distanceAccum = 0f;
                return;
            }

            Vector3 platVel = playerController.ActivePlatformVelocity;
            Vector3 relHorizVel = new Vector3(vel.x - platVel.x, 0f, vel.z - platVel.z);
            if (relHorizVel.magnitude < 0.45f)
            {
                _distanceAccum = Mathf.Min(_distanceAccum, baseStrideMeters * 0.4f);
                return;
            }

            float sizeStride = GetPolySizeStrideMultiplier();
            float stride = baseStrideMeters * sizeStride * (playerController.IsSprinting ? sprintStrideMultiplier : 1f);
            _distanceAccum += horizDelta.magnitude;

            if (_distanceAccum >= stride)
            {
                _distanceAccum -= stride;
                if (Chapter2.Obstacles.SlipperyIceZone.IsPlayerOnIce(playerController))
                {
                    return;
                }
                SoundEventSO stepEvt = DetectSurfaceFootstep(lib);
                float sizePitch = GetPolySizePitchMultiplier();
                float sizeVol = GetPolySizeVolumeMultiplier() * (playerController.IsSprinting ? 1.12f : 0.88f);
                stepEvt?.PlayAt(transform.position, sizeVol, sizePitch);
            }
        }

        private SoundEventSO DetectSurfaceFootstep(AudioLibrarySO lib)
        {
            Vector3 origin = transform.position + Vector3.up * 0.35f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, surfaceRayLength + 0.35f, groundRayMask, QueryTriggerInteraction.Ignore))
            {
                string surf = (hit.collider.gameObject.name + " " + hit.collider.tag).ToLowerInvariant();
                if (hit.collider.sharedMaterial != null)
                {
                    surf += " " + hit.collider.sharedMaterial.name.ToLowerInvariant();
                }

                if (surf.Contains("raft") || surf.Contains("dock"))
                    return lib.footstepWood;
                bool allowWaterSurface = !surf.Contains("ch2_") && !surf.Contains("rivernorth") && !surf.Contains("riversouth") && !surf.Contains("snow") && !surf.Contains("frost") && !surf.Contains("pocket") && !surf.Contains("coop") && !surf.Contains("bridge");
                if (allowWaterSurface && (surf.Contains("water") || surf.Contains("pond") || surf.Contains("river") || surf.Contains("paint")))
                    return lib.footstepWater;
                if (surf.Contains("wood") || surf.Contains("plank") || surf.Contains("log") || surf.Contains("bridge") || surf.Contains("fence"))
                    return lib.footstepWood;
                if (surf.Contains("metal") || surf.Contains("ufo") || surf.Contains("factory") || surf.Contains("conveyor") || surf.Contains("pipe") || surf.Contains("steel"))
                    return lib.footstepMetal;
                if (surf.Contains("grass") || surf.Contains("turf") || surf.Contains("leaf") || surf.Contains("meadow"))
                    return lib.footstepGrass;
                if (surf.Contains("stone") || surf.Contains("rock") || surf.Contains("tile") || surf.Contains("brick"))
                    return lib.footstepStone;
            }
            return lib.footstepCardboard;
        }

        private void HandlePolySizeChanged(PolySizeState newState)
        {
            var lib = AudioManager.Library;
            if (lib == null) return;

            bool grew = (int)newState > (int)_lastPolySize;
            _lastPolySize = newState;

            if (grew)
            {
                lib.polyGrow?.PlayAt(transform.position, 0.95f);
                TryPlayChirp(lib.polyChirpHappy, 0.8f, GetPolySizePitchMultiplier());
            }
            else
            {
                lib.polyShrink?.PlayAt(transform.position, 0.95f);
                TryPlayChirp(lib.polyChirpEffort, 0.75f, GetPolySizePitchMultiplier());
            }
        }

        private void UpdateTelekinesisLoop(AudioLibrarySO lib)
        {
            if (ollyTelekinesis == null) return;

            bool holding = ollyTelekinesis.IsHoldingObject && ollyTelekinesis.HeldRigidbody != null;
            if (holding)
            {
                EnsureTelekinesisLoopSource(lib);
                Vector3 objPos = ollyTelekinesis.HeldRigidbody.position;
                if (!_wasHoldingTk)
                {
                    _lastHeldObjPos = objPos;
                    if (_tkLoopSource != null && _tkLoopSource.clip != null && !_tkLoopSource.isPlaying)
                    {
                        _tkLoopSource.Play();
                    }
                    TryPlayChirp(lib.ollyChirpHappy, 0.7f, 1.0f);
                }

                float speed = (objPos - _lastHeldObjPos).magnitude / Mathf.Max(0.001f, Time.deltaTime);
                _lastHeldObjPos = objPos;

                if (_tkLoopSource != null)
                {
                    _tkLoopSource.volume = Mathf.Lerp(_tkLoopSource.volume, Mathf.Clamp(0.26f + speed * 0.04f, 0.26f, 0.55f), Time.deltaTime * 8f);
                    _tkLoopSource.pitch = Mathf.Lerp(_tkLoopSource.pitch, Mathf.Clamp(0.94f + speed * 0.025f, 0.94f, 1.18f), Time.deltaTime * 8f);
                }
            }
            else if (_wasHoldingTk && _tkLoopSource != null && _tkLoopSource.isPlaying)
            {
                _tkLoopSource.Stop();
            }
            _wasHoldingTk = holding;
        }

        private void EnsureTelekinesisLoopSource(AudioLibrarySO lib)
        {
            if (_tkLoopSource != null) return;
            var child = new GameObject("Olly_TK_LoopSource");
            child.transform.SetParent(transform, false);
            _tkLoopSource = child.AddComponent<AudioSource>();
            _tkLoopSource.clip = lib.ollyTkHoldLoop;
            _tkLoopSource.outputAudioMixerGroup = lib.sfxPlayerGroup;
            _tkLoopSource.loop = true;
            _tkLoopSource.playOnAwake = false;
            _tkLoopSource.spatialBlend = 0.75f;
            _tkLoopSource.minDistance = 2.5f;
            _tkLoopSource.maxDistance = 22f;
            _tkLoopSource.volume = 0.28f;
        }

        private void TryPlayChirp(SoundEventSO chirpEvt, float volumeScale, float pitchMult)
        {
            if (!enableVocalChirps || chirpEvt == null) return;
            if (Time.time - _lastVocalTime < vocalCooldownSeconds) return;
            _lastVocalTime = Time.time;
            chirpEvt.PlayAt(transform.position, volumeScale, pitchMult);
        }

        private float GetPolySizePitchMultiplier()
        {
            if (polyController == null) return 1f;
            switch (polyController.CurrentSizeState)
            {
                case PolySizeState.Small: return 1.36f;
                case PolySizeState.Large: return 0.74f;
                default: return 1.0f;
            }
        }

        private float GetPolySizeStrideMultiplier()
        {
            if (polyController == null) return 1f;
            switch (polyController.CurrentSizeState)
            {
                case PolySizeState.Small: return 0.65f;
                case PolySizeState.Large: return 1.32f;
                default: return 1.0f;
            }
        }

        private float GetPolySizeVolumeMultiplier()
        {
            if (polyController == null) return 1f;
            switch (polyController.CurrentSizeState)
            {
                case PolySizeState.Small: return 0.72f;
                case PolySizeState.Large: return 1.15f;
                default: return 1.0f;
            }
        }
    }
}
