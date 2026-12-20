using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;

namespace PolyAndOlly.VFX
{
    /// <summary>
    /// Non-intrusive co-op character VFX & tactile juice controller attached to Poly and Olly:
    /// - Distance-accumulated surface-aware footstep puffs (Cardboard, Grass, Wood, Stone, Metal, Water)
    /// - Mario-style sprint skid puffs on sharp direction reversals
    /// - Biped/Mario-style airborne landing Drop-Shadow Ring raycast cleanly onto surfaces below feet
    /// - Jump squash-stretch + takeoff puffs, Poly Double Jump origami star ring, velocity-scaled landings
    /// - Poly Size-Shift elastic overshoot + swirl VFX + rumble
    /// </summary>
    public class PlayerVFXController : MonoBehaviour
    {
        [Header("Character References (Auto-Resolved if Empty)")]
        [SerializeField] private BasePlayerController playerController;
        [SerializeField] private PolyController polyController;
        [SerializeField] private OllyController ollyController;
        [SerializeField] private PlayerSlam playerSlam;
        [SerializeField] private JuiceSquashStretch squashStretch;

        [Header("Footsteps & Skid Tuning")]
        [SerializeField] private float baseStrideMeters = 1.35f;
        [SerializeField] private float sprintStrideMultiplier = 0.86f;
        [SerializeField] private float surfaceRayLength = 0.85f;
        [SerializeField] private LayerMask groundRayMask = ~0;
        [SerializeField] private float skidCooldown = 0.45f;

        [Header("Landing Drop-Shadow Ring")]
        [SerializeField] private bool enableDropShadowRing = true;
        [SerializeField] private float maxShadowCastDistance = 14f;
        [SerializeField] private float baseShadowRadius = 0.95f;

        private bool _wasGrounded = true;
        private int _prevJumpCount = 0;
        private float _peakAirDownSpeed = 0f;
        private float _distanceAccum = 0f;
        private Vector3 _lastPos;
        private Vector3 _prevHorizVel = Vector3.zero;
        private float _lastSkidTime = -10f;
        private PlayerSlam.SlamState _prevSlamState = PlayerSlam.SlamState.Idle;
        private PolySizeState _lastPolySize = PolySizeState.Normal;

        // Airborne Drop-Shadow Ring visual quad
        private GameObject _dropShadowQuad;
        private Renderer _dropShadowRenderer;
        private MaterialPropertyBlock _shadowMpb;
        private static readonly int RingColorProp = Shader.PropertyToID("_RingColor");
        private static readonly int GlobalAlphaProp = Shader.PropertyToID("_GlobalAlpha");

        private void Awake()
        {
            if (playerController == null) playerController = GetComponent<BasePlayerController>();
            if (polyController == null) polyController = GetComponent<PolyController>();
            if (ollyController == null) ollyController = GetComponent<OllyController>();
            if (playerSlam == null) playerSlam = GetComponent<PlayerSlam>();
            if (squashStretch == null) squashStretch = GetComponent<JuiceSquashStretch>() ?? gameObject.AddComponent<JuiceSquashStretch>();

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
            if (_dropShadowQuad != null)
            {
                _dropShadowQuad.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_dropShadowQuad != null)
            {
                Destroy(_dropShadowQuad);
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0.001f || playerController == null) return;

            Vector3 vel = playerController.GetLinearVelocity();
            bool grounded = playerController.IsGrounded;
            int jumpCnt = playerController.JumpCount;
            PlayerSlam.SlamState slamState = playerSlam != null ? playerSlam.CurrentState : PlayerSlam.SlamState.Idle;
            float sizeScale = GetCharacterScaleFactor();

            // 1. Jump & Double Jump VFX + Squash-Stretch
            if (jumpCnt > _prevJumpCount && vel.y > 1.5f)
            {
                Vector3 feet = GetFeetPosition();
                if (polyController != null && jumpCnt >= 2)
                {
                    VFXManager.Play(VFXId.DoubleJumpRing, feet + Vector3.up * 0.1f, Vector3.up, sizeScale);
                    squashStretch?.PulseDoubleJump();
                    GameFeelManager.TriggerRumble(playerController.Type, 0.14f, 0.25f, 0.06f);
                }
                else
                {
                    VFXManager.Play(VFXId.JumpPuff, feet, Vector3.up, sizeScale);
                    squashStretch?.PulseJump();
                }
            }

            // 2. Airborne Tracking & Velocity-Scaled Landing
            if (!grounded)
            {
                if (vel.y < 0f)
                {
                    _peakAirDownSpeed = Mathf.Max(_peakAirDownSpeed, -vel.y);
                }
            }
            else if (!_wasGrounded && grounded)
            {
                bool justSlammed = (slamState == PlayerSlam.SlamState.Stunned || _prevSlamState == PlayerSlam.SlamState.Descending);
                if (!justSlammed && _peakAirDownSpeed > 2.2f)
                {
                    Vector3 feet = GetFeetPosition();
                    float impact01 = Mathf.Clamp01((_peakAirDownSpeed - 2f) / 13f);
                    squashStretch?.PulseLand(impact01);

                    if (_peakAirDownSpeed >= 10.5f)
                    {
                        VFXManager.Play(VFXId.LandHeavy, feet, Vector3.up, sizeScale);
                        GameFeelManager.AddCameraTrauma(0.16f * sizeScale, feet, 18f, playerController.Type);
                        GameFeelManager.TriggerRumble(playerController.Type, 0.25f, 0.35f, 0.08f);
                    }
                    else
                    {
                        VFXManager.Play(VFXId.LandSoft, feet, Vector3.up, sizeScale);
                    }
                }
                _peakAirDownSpeed = 0f;
                _distanceAccum = 0f;
            }

            // 3. Surface-Aware Footstep Puffs + Mario Skid Puff
            UpdateFootstepsAndSkid(grounded, vel, sizeScale);

            // 4. Biped/Mario Landing Drop-Shadow Ring
            UpdateDropShadowRing(grounded, sizeScale);

            _wasGrounded = grounded;
            _prevJumpCount = jumpCnt;
            _prevSlamState = slamState;
        }

        private void UpdateFootstepsAndSkid(bool grounded, Vector3 vel, float sizeScale)
        {
            Vector3 curPos = transform.position;
            Vector3 horizDelta = curPos - _lastPos;
            horizDelta.y = 0f;
            _lastPos = curPos;

            if (!grounded || playerController.IsMovementLocked || playerController.IsMountedVehicle)
            {
                _distanceAccum = 0f;
                _prevHorizVel = Vector3.zero;
                return;
            }

            Vector3 platVel = playerController.ActivePlatformVelocity;
            Vector3 relHorizVel = new Vector3(vel.x - platVel.x, 0f, vel.z - platVel.z);
            float horizSpeed = relHorizVel.magnitude;

            // Mario-style skid puff when reversing direction sharply at run/sprint speed
            Vector3 desiredDir = playerController.DesiredMoveDirection;
            desiredDir.y = 0f;
            if (horizSpeed > 3.6f && _prevHorizVel.sqrMagnitude > 16f && desiredDir.sqrMagnitude > 0.2f)
            {
                float dot = Vector3.Dot(_prevHorizVel.normalized, desiredDir.normalized);
                if (dot < -0.45f && Time.time - _lastSkidTime >= skidCooldown)
                {
                    _lastSkidTime = Time.time;
                    Vector3 feet = GetFeetPosition();
                    VFXManager.Play(VFXId.SkidPuff, feet, Vector3.up, sizeScale);
                    AudioManager.Library?.playerSkidPaper?.PlayAt(feet, 0.52f);
                }
            }
            if (horizSpeed > 0.5f)
            {
                _prevHorizVel = Vector3.Lerp(_prevHorizVel, relHorizVel, Mathf.Clamp01(Time.deltaTime * 8f));
            }

            if (horizSpeed < 0.45f)
            {
                _distanceAccum = Mathf.Min(_distanceAccum, baseStrideMeters * 0.4f);
                return;
            }

            float stride = baseStrideMeters * sizeScale * (playerController.IsSprinting ? sprintStrideMultiplier : 1f);
            _distanceAccum += horizDelta.magnitude;

            if (_distanceAccum >= stride)
            {
                _distanceAccum -= stride;
                VFXId stepVfx = DetectSurfaceFootstepVFX(out Vector3 hitPos, out Vector3 hitNormal);
                float puffScale = sizeScale * (playerController.IsSprinting ? 1.15f : 0.85f);
                VFXManager.Play(stepVfx, hitPos, hitNormal, puffScale);
            }
        }

        private VFXId DetectSurfaceFootstepVFX(out Vector3 hitPos, out Vector3 hitNormal)
        {
            Vector3 feet = GetFeetPosition();
            hitPos = feet + Vector3.up * 0.03f;
            hitNormal = Vector3.up;

            Vector3 origin = transform.position + Vector3.up * 0.35f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, surfaceRayLength + 0.35f, groundRayMask, QueryTriggerInteraction.Ignore))
            {
                hitPos = hit.point + hit.normal * 0.03f;
                hitNormal = hit.normal;
                string surf = (hit.collider.gameObject.name + " " + hit.collider.tag).ToLowerInvariant();
                if (hit.collider.sharedMaterial != null)
                {
                    surf += " " + hit.collider.sharedMaterial.name.ToLowerInvariant();
                }

                if (surf.Contains("raft") || surf.Contains("dock"))
                    return VFXId.FootstepWood;
                bool allowWaterSurface = !surf.Contains("ch2_") && !surf.Contains("rivernorth") && !surf.Contains("riversouth") && !surf.Contains("snow") && !surf.Contains("frost") && !surf.Contains("pocket") && !surf.Contains("coop") && !surf.Contains("bridge");
                if (allowWaterSurface && (surf.Contains("water") || surf.Contains("pond") || surf.Contains("river") || surf.Contains("paint")))
                    return VFXId.FootstepWater;
                if (surf.Contains("wood") || surf.Contains("plank") || surf.Contains("log") || surf.Contains("bridge") || surf.Contains("fence"))
                    return VFXId.FootstepWood;
                if (surf.Contains("metal") || surf.Contains("ufo") || surf.Contains("factory") || surf.Contains("conveyor") || surf.Contains("pipe") || surf.Contains("steel"))
                    return VFXId.FootstepMetal;
                if (surf.Contains("grass") || surf.Contains("turf") || surf.Contains("leaf") || surf.Contains("meadow"))
                    return VFXId.FootstepGrass;
                if (surf.Contains("stone") || surf.Contains("rock") || surf.Contains("tile") || surf.Contains("brick"))
                    return VFXId.FootstepStone;
            }
            return VFXId.FootstepCardboard;
        }

        private void UpdateDropShadowRing(bool grounded, float sizeScale)
        {
            if (!enableDropShadowRing || grounded || playerController.IsMountedVehicle)
            {
                if (_dropShadowQuad != null && _dropShadowQuad.activeSelf)
                {
                    _dropShadowQuad.SetActive(false);
                }
                return;
            }

            if (!EnsureDropShadowQuad()) return;

            Vector3 rayOrigin = GetFeetPosition() + Vector3.up * 0.15f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, maxShadowCastDistance, groundRayMask, QueryTriggerInteraction.Ignore))
            {
                // Ignore self colliders
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                {
                    _dropShadowQuad.SetActive(false);
                    return;
                }

                float height = Mathf.Max(0f, hit.distance - 0.15f);
                if (height < 0.08f)
                {
                    _dropShadowQuad.SetActive(false);
                    return;
                }

                if (!_dropShadowQuad.activeSelf) _dropShadowQuad.SetActive(true);

                _dropShadowQuad.transform.position = hit.point + hit.normal * 0.03f;
                _dropShadowQuad.transform.rotation = Quaternion.LookRotation(hit.normal) * Quaternion.Euler(0f, 0f, Time.time * 45f);

                float height01 = Mathf.Clamp01(height / maxShadowCastDistance);
                float ringSize = baseShadowRadius * sizeScale * Mathf.Lerp(1.0f, 0.55f, height01);
                _dropShadowQuad.transform.localScale = new Vector3(ringSize, ringSize, ringSize);

                if (_dropShadowRenderer != null && _shadowMpb != null)
                {
                    Color ringCol = (playerController.Type == PlayerType.Poly)
                        ? new Color(0.20f, 0.92f, 1.00f, 0.90f)
                        : new Color(1.00f, 0.58f, 0.25f, 0.90f);
                    _dropShadowRenderer.GetPropertyBlock(_shadowMpb);
                    _shadowMpb.SetColor(RingColorProp, ringCol);
                    _shadowMpb.SetFloat(GlobalAlphaProp, Mathf.Lerp(0.95f, 0.35f, height01));
                    _dropShadowRenderer.SetPropertyBlock(_shadowMpb);
                }
            }
            else
            {
                _dropShadowQuad.SetActive(false);
            }
        }

        private bool EnsureDropShadowQuad()
        {
            if (_dropShadowQuad != null) return true;
            var lib = VFXManager.Library;
            if (lib == null || lib.dropShadowMaterial == null) return false;

            _dropShadowQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _dropShadowQuad.name = $"{gameObject.name}_DropShadowRing";
            var col = _dropShadowQuad.GetComponent<Collider>();
            if (col != null) Destroy(col);

            // Detach from player scale so shadow ring aligns cleanly with terrain normal in world space
            _dropShadowRenderer = _dropShadowQuad.GetComponent<Renderer>();
            _dropShadowRenderer.sharedMaterial = lib.dropShadowMaterial;
            _dropShadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _dropShadowRenderer.receiveShadows = false;
            _shadowMpb = new MaterialPropertyBlock();
            _dropShadowQuad.SetActive(false);
            return true;
        }

        private void HandlePolySizeChanged(PolySizeState newState)
        {
            bool grew = (int)newState > (int)_lastPolySize;
            _lastPolySize = newState;

            Vector3 center = transform.position + Vector3.up * 0.75f * GetCharacterScaleFactor();
            if (grew)
            {
                VFXManager.Play(VFXId.SizeGrow, center, Vector3.up, GetCharacterScaleFactor());
                squashStretch?.Pulse(new Vector3(0.76f, 1.30f, 0.76f), 260f, 13f);
                GameFeelManager.AddCameraTrauma(0.18f, center, 16f, PlayerType.Poly);
                GameFeelManager.TriggerRumble(PlayerType.Poly, 0.30f, 0.22f, 0.12f);
            }
            else
            {
                VFXManager.Play(VFXId.SizeShrink, center, Vector3.up, Mathf.Max(0.55f, GetCharacterScaleFactor()));
                squashStretch?.Pulse(new Vector3(1.26f, 0.74f, 1.26f), 300f, 14f);
                GameFeelManager.AddCameraTrauma(0.12f, center, 16f, PlayerType.Poly);
                GameFeelManager.TriggerRumble(PlayerType.Poly, 0.15f, 0.32f, 0.10f);
            }
        }

        private Vector3 GetFeetPosition()
        {
            if (playerController != null && playerController.groundCheck != null)
            {
                return playerController.groundCheck.position;
            }
            return transform.position;
        }

        private float GetCharacterScaleFactor()
        {
            if (polyController != null)
            {
                return Mathf.Clamp(polyController.GetScaleMultiplierForState(polyController.CurrentSizeState), 0.45f, 1.6f);
            }
            return 1.0f;
        }
    }
}
