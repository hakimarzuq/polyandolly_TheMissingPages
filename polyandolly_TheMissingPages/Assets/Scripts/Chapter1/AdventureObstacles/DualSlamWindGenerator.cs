using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.Puzzle;
using PolyAndOlly.VFX;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Kipas Generator Raksasa Zona 4: memerlukan Ground Slam sinkron pada 2 tombol untuk menyalakan Updraft ke Tebing Fase 4.
    /// </summary>
    public class DualSlamWindGenerator : MonoBehaviour
    {
        [SerializeField] private SlamButton leftButton;
        [SerializeField] private SlamButton rightButton;
        [SerializeField] private Transform fanBlades;
        [SerializeField] private Transform innerCounterRotor;
        [SerializeField] private List<Transform> canyonSideFanRotors = new List<Transform>();
        [SerializeField] private BoxCollider updraftTrigger;
        [SerializeField] private ParticleSystem updraftParticles;
        [SerializeField] private WindFanRibbonVisual ribbonVisual;
        [SerializeField] private TextMeshPro statusText;
        [SerializeField] private bool useWindSpellSheet = false;
        [SerializeField] private Material customWindSpellMaterial;
        [SerializeField] private float syncWindowSeconds = 1.15f;
        [SerializeField] private float updraftRiseSpeed = 14.5f;
        [SerializeField] private float landingClearY = 40.6f;
        [SerializeField] private Vector3 forwardCarryOffset = new Vector3(0f, 0f, 7.5f);

        [Header("Guided SkyBoostRing Flight (Legacy Optional)")]
        [SerializeField] private List<Transform> boostRingWaypoints = new List<Transform>();
        [SerializeField] private Vector3 flightLandingPosition = new Vector3(82.0f, 4.3f, 2224.0f);
        [SerializeField] private float flightDurationSeconds = 2.65f;
        [SerializeField] private float windLaunchExtraHeight = 3.8f;

        [Header("Natural Ballistic Wind Launch (Adv3 -> SnowDeck_05)")]
        [SerializeField] private bool useNaturalBallisticThrow = false;
        [SerializeField] private Vector3 naturalThrowTarget = new Vector3(82.0f, 3.8f, 2224.0f);
        [SerializeField] private float naturalThrowUpSpeed = 16.5f;

        private float _leftSlamTime = -100f;
        private float _rightSlamTime = -100f;
        private bool _isActive = false;
        private float _currentSpinSpeed = 75f;
        private AudioSource _updraftLoopSource;
        private Vector3 _innerRotorBaseLocalPos;
        private bool _hasInnerRotorBasePos;
        private readonly Collider[] _overlapBuffer = new Collider[32];
        private readonly HashSet<BasePlayerController> _processedPlayers = new HashSet<BasePlayerController>();
        private readonly Dictionary<BasePlayerController, float> _flightCooldownUntil = new Dictionary<BasePlayerController, float>();
        private readonly HashSet<BasePlayerController> _flyingPlayers = new HashSet<BasePlayerController>();
        private string _cachedIdleText;
        private float _cachedIdleSyncWindow = -1f;
        private bool _isShowingIdleText = false;

        public bool IsActive => _isActive;
        public bool UseWindSpellSheet { get => useWindSpellSheet; set => useWindSpellSheet = value; }
        public Material CustomWindSpellMaterial { get => customWindSpellMaterial; set => customWindSpellMaterial = value; }

        public void Configure(
            SlamButton left,
            SlamButton right,
            Transform blades,
            BoxCollider updraftCol,
            ParticleSystem particles,
            TextMeshPro label,
            float riseSpeed = 14.5f,
            Vector3? carryDir = null,
            float syncWindow = 1.8f,
            float clearY = 40.6f)
        {
            leftButton = left;
            rightButton = right;
            fanBlades = blades;
            updraftTrigger = updraftCol;
            updraftParticles = particles;
            statusText = label;
            updraftRiseSpeed = riseSpeed;
            syncWindowSeconds = syncWindow;
            landingClearY = clearY;
            if (carryDir.HasValue) forwardCarryOffset = carryDir.Value;

            if (updraftTrigger != null) updraftTrigger.isTrigger = true;
            RefreshStylizedUpdraftVisuals();
        }

        public void ConfigureBoostFlight(List<Transform> rings, Vector3 landingPos, float durationSeconds = 2.65f)
        {
            boostRingWaypoints = rings ?? new List<Transform>();
            flightLandingPosition = landingPos;
            flightDurationSeconds = Mathf.Max(0.8f, durationSeconds);
        }

        public void ConfigureNaturalWindThrow(Vector3 targetPos, float upSpeed = 16.5f)
        {
            useNaturalBallisticThrow = true;
            boostRingWaypoints.Clear();
            naturalThrowTarget = targetPos;
            naturalThrowUpSpeed = Mathf.Max(6f, upSpeed);
        }

        public void RefreshStylizedUpdraftVisuals(Material windRibbonMat = null, Material paperMeshMat = null, Mesh paperMesh = null)
        {
            if (updraftParticles == null) return;
            if (useWindSpellSheet)
            {
                StylizedWindVfxHelper.ConfigureVerticalWindSpell(
                    updraftParticles,
                    updraftTrigger,
                    customWindSpellMaterial != null ? customWindSpellMaterial : windRibbonMat,
                    _isActive ? 16.0f : 8.5f,
                    _isActive ? 1.35f : 0.90f,
                    addPaperWisps: true,
                    playOnAwake: false);
                return;
            }
            StylizedWindVfxHelper.ConfigureVerticalUpdraft(
                updraftParticles,
                updraftTrigger,
                windRibbonMat,
                paperMeshMat,
                paperMesh);
        }

        private void Awake()
        {
            if (updraftTrigger != null) updraftTrigger.isTrigger = true;
            if (ribbonVisual == null) ribbonVisual = GetComponentInChildren<WindFanRibbonVisual>(true);
            if (useWindSpellSheet && updraftParticles != null)
            {
                RefreshStylizedUpdraftVisuals();
                if (_isActive && !updraftParticles.isPlaying) updraftParticles.Play(true);
                else if (!_isActive && updraftParticles.isPlaying) updraftParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            else if (ribbonVisual != null)
            {
                ribbonVisual.ApplyImmediatePose(_isActive ? 1f : 0f);
                if (updraftParticles != null)
                {
                    updraftParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    updraftParticles.gameObject.SetActive(false);
                }
            }
            else
            {
                RefreshStylizedUpdraftVisuals();
                if (!_isActive && updraftParticles != null && updraftParticles.isPlaying)
                {
                    updraftParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
            if (innerCounterRotor == null && fanBlades != null)
            {
                innerCounterRotor = fanBlades.parent != null
                    ? fanBlades.parent.Find("Fan_InnerCounterRotor")
                    : transform.Find("Fan_InnerCounterRotor");
            }
            if (innerCounterRotor != null)
            {
                _innerRotorBaseLocalPos = innerCounterRotor.localPosition;
                _hasInnerRotorBasePos = true;
            }
            if (canyonSideFanRotors == null || canyonSideFanRotors.Count == 0)
            {
                canyonSideFanRotors = new List<Transform>();
                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name.StartsWith("CanyonFan_VerticalRotor"))
                    {
                        canyonSideFanRotors.Add(t);
                    }
                }
            }

            BindButtons();
        }

        private bool _buttonsBound = false;

        private void OnEnable()
        {
            BindButtons();
        }

        private void OnDisable()
        {
            UnbindButtons();
        }

        private void BindButtons()
        {
            if (_buttonsBound) return;
            if (leftButton != null)
            {
                leftButton.OnButtonPressed.RemoveListener(NotifyLeftSlammed);
                leftButton.OnButtonPressed.AddListener(NotifyLeftSlammed);
            }
            if (rightButton != null)
            {
                rightButton.OnButtonPressed.RemoveListener(NotifyRightSlammed);
                rightButton.OnButtonPressed.AddListener(NotifyRightSlammed);
            }
            _buttonsBound = true;
        }

        private void UnbindButtons()
        {
            if (!_buttonsBound) return;
            if (leftButton != null) leftButton.OnButtonPressed.RemoveListener(NotifyLeftSlammed);
            if (rightButton != null) rightButton.OnButtonPressed.RemoveListener(NotifyRightSlammed);
            _buttonsBound = false;
        }

        public void NotifyLeftSlammed()
        {
            _leftSlamTime = Time.time;
            CheckSynchronization(leftTriggeredLast: true);
        }

        public void NotifyRightSlammed()
        {
            _rightSlamTime = Time.time;
            CheckSynchronization(leftTriggeredLast: false);
        }

        private void CheckSynchronization(bool leftTriggeredLast)
        {
            if (_isActive) return;

            bool bothSlammed = _leftSlamTime >= 0f && _rightSlamTime >= 0f;
            float delta = Mathf.Abs(_leftSlamTime - _rightSlamTime);
            if (bothSlammed && delta <= syncWindowSeconds)
            {
                ActivateGenerator();
            }
            else if (statusText != null)
            {
                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.sharedCircleZoneStep?.PlayAt(transform.position, 0.72f, leftTriggeredLast ? 1.1f : 0.92f);
                }
                string whoWait = leftTriggeredLast ? "POLY SIAP! OLLY SLAM SEKARANG!" : "OLLY SIAP! POLY SLAM SEKARANG!";
                statusText.text = $"<color=#FFD54F>{whoWait}</color>\n<size=65%>Batas sinkron: {syncWindowSeconds:0.0} detik (tombol otomatis naik jika telat)</size>";
                _isShowingIdleText = false;
            }
        }

        private void ActivateGenerator()
        {
            _isActive = true;
            _isShowingIdleText = false;
            if (leftButton != null) leftButton.LockPressed();
            if (rightButton != null) rightButton.LockPressed();
            if (ribbonVisual != null)
            {
                ribbonVisual.SetTargetWindStrength(1.0f);
            }
            if (useWindSpellSheet && updraftParticles != null)
            {
                RefreshStylizedUpdraftVisuals();
                if (!updraftParticles.isPlaying) updraftParticles.Play(true);
            }
            else if (ribbonVisual == null && updraftParticles != null && !updraftParticles.isPlaying)
            {
                updraftParticles.Play(true);
            }
            if (statusText != null) statusText.text = "<color=#7CFF6B>KIPAS AKTIF! Naik ke tengah kipas & terbang ke Stage 4!</color>";

            if (Application.isPlaying)
            {
                var lib = PolyAndOlly.Audio.AudioManager.Library;
                GameObject emitterHost = fanBlades != null ? fanBlades.gameObject : (updraftTrigger != null ? updraftTrigger.gameObject : gameObject);
                lib?.ch1WindGeneratorSpinUp?.PlayAt(emitterHost.transform.position, 0.72f);
                if (_updraftLoopSource == null && lib != null && lib.ch1WindGeneratorLoop != null)
                {
                    _updraftLoopSource = PolyAndOlly.Audio.AudioManager.EnsureWorldLoopSource(emitterHost, lib.ch1WindGeneratorLoop, 0.48f, 7f, 30f, 1.0f);
                }
                if (_updraftLoopSource != null && !_updraftLoopSource.isPlaying) _updraftLoopSource.Play();
            }
        }

        private void Update()
        {
            bool leftWaiting = !_isActive && (Time.time - _leftSlamTime) <= syncWindowSeconds;
            bool rightWaiting = !_isActive && (Time.time - _rightSlamTime) <= syncWindowSeconds;
            bool halfCharged = leftWaiting || rightWaiting;

            if (ribbonVisual != null)
            {
                ribbonVisual.SetTargetWindStrength(_isActive ? 1.0f : (halfCharged ? 0.34f : 0.0f));
            }

            if (fanBlades != null)
            {
                float targetSpeed = _isActive ? 780f : (halfCharged ? 340f : 75f);
                float accel = _isActive ? 1100f : 650f;
                _currentSpinSpeed = Mathf.MoveTowards(_currentSpinSpeed, targetSpeed, accel * Time.deltaTime);
                fanBlades.Rotate(0f, _currentSpinSpeed * Time.deltaTime, 0f, Space.Self);
            }

            if (innerCounterRotor != null)
            {
                if (!_hasInnerRotorBasePos)
                {
                    _innerRotorBaseLocalPos = innerCounterRotor.localPosition;
                    _hasInnerRotorBasePos = true;
                }
                innerCounterRotor.Rotate(0f, -_currentSpinSpeed * 0.68f * Time.deltaTime, 0f, Space.Self);
                float targetLift = _isActive ? 0.32f : (halfCharged ? 0.14f : 0.0f);
                float bob = Mathf.Sin(Time.time * (_isActive ? 5.5f : 2.4f)) * 0.06f;
                Vector3 goalPos = _innerRotorBaseLocalPos + new Vector3(0f, targetLift + bob, 0f);
                innerCounterRotor.localPosition = Vector3.Lerp(innerCounterRotor.localPosition, goalPos, Time.deltaTime * 6f);
            }

            if (canyonSideFanRotors != null)
            {
                float sideSpeed = 540f * Time.deltaTime;
                for (int i = 0; i < canyonSideFanRotors.Count; i++)
                {
                    if (canyonSideFanRotors[i] != null)
                    {
                        canyonSideFanRotors[i].Rotate(sideSpeed, 0f, 0f, Space.Self);
                    }
                }
            }

            if (!_isActive && statusText != null)
            {
                if (!leftWaiting && !rightWaiting)
                {
                    if (!Mathf.Approximately(_cachedIdleSyncWindow, syncWindowSeconds) || _cachedIdleText == null)
                    {
                        _cachedIdleSyncWindow = syncWindowSeconds;
                        _cachedIdleText = $"<b>KIPAS RAKSASA (PILAR TERPISAH)</b>\n<size=65%>Hitung 1-2-3 & <b>GROUND SLAM BERSAMAAN ({syncWindowSeconds:0.0}s)</b>!</size>";
                        _isShowingIdleText = false;
                    }
                    if (!_isShowingIdleText)
                    {
                        _isShowingIdleText = true;
                        statusText.text = _cachedIdleText;
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            if (!_isActive || updraftTrigger == null) return;

            Vector3 center = updraftTrigger.transform.TransformPoint(updraftTrigger.center);
            Vector3 half = Vector3.Scale(updraftTrigger.size * 0.5f, updraftTrigger.transform.lossyScale);

            int hitCount = Physics.OverlapBoxNonAlloc(center, half, _overlapBuffer, updraftTrigger.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            _processedPlayers.Clear();

            Vector3 worldCarryDir = updraftTrigger.transform.TransformDirection(forwardCarryOffset);
            Vector3 fullCarry = new Vector3(worldCarryDir.x, 0f, worldCarryDir.z);

            for (int i = 0; i < hitCount; i++)
            {
                var hit = _overlapBuffer[i];
                if (hit == null) continue;
                var p = hit.GetComponent<BasePlayerController>() ?? hit.GetComponentInParent<BasePlayerController>();
                if (p == null || !_processedPlayers.Add(p)) continue;

                if (useNaturalBallisticThrow)
                {
                    if (!_flyingPlayers.Contains(p) &&
                        (!_flightCooldownUntil.TryGetValue(p, out float until) || Time.time >= until))
                    {
                        StartCoroutine(NaturalBallisticThrowRoutine(p));
                    }
                    continue;
                }

                if (boostRingWaypoints != null && boostRingWaypoints.Count > 0)
                {
                    if (!_flyingPlayers.Contains(p) &&
                        (!_flightCooldownUntil.TryGetValue(p, out float until) || Time.time >= until))
                    {
                        StartCoroutine(FlyThroughRingsRoutine(p));
                    }
                    continue;
                }

                Rigidbody rb = p.RigidbodyComponent ?? p.GetComponent<Rigidbody>();
                if (rb == null) continue;

                p.isGrounded = false;
                Vector3 curVel = p.GetLinearVelocity();

                if (p.transform.position.y < landingClearY)
                {
                    // Fase 1: Terbang lurus ke atas terlebih dahulu agar TIDAK membentur bibir bawah Stage_Puzzle_04!
                    float nudgeZ = p.transform.position.z < (center.z - 0.5f) ? 1.5f : 0f;
                    Vector3 stage1Carry = new Vector3(0f, 0f, nudgeZ);
                    p.SetActivePlatformVelocity(stage1Carry);
                    float nextY = Mathf.Max(curVel.y, updraftRiseSpeed);
                    p.SetLinearVelocity(new Vector3(curVel.x, nextY, Mathf.Max(curVel.z, nudgeZ)));
                }
                else
                {
                    // Fase 2: Sudah lolos di atas bibir tebing -> pertahankan elevasi & dorong maju ke apron pendaratan!
                    float ceilingY = landingClearY + 1.8f;
                    float targetY = p.transform.position.y < ceilingY ? Mathf.Max(curVel.y, 5.5f) : Mathf.Min(curVel.y, 1.5f);
                    p.SetActivePlatformVelocity(fullCarry);
                    p.SetLinearVelocity(new Vector3(
                        Mathf.Lerp(curVel.x, fullCarry.x, 0.25f),
                        targetY,
                        Mathf.Max(curVel.z, fullCarry.z)));
                }
            }
        }

        private IEnumerator NaturalBallisticThrowRoutine(BasePlayerController player)
        {
            if (player == null) yield break;
            _flyingPlayers.Add(player);

            Rigidbody rb = player.RigidbodyComponent ?? player.GetComponent<Rigidbody>();
            if (rb == null)
            {
                _flyingPlayers.Remove(player);
                yield break;
            }

            Vector3 startPos = player.transform.position;
            float lateralOffset = player.Type == PlayerType.Poly ? -1.1f : 1.1f;
            Vector3 goalPos = naturalThrowTarget + new Vector3(lateralOffset, 0f, 0f);

            float g = Mathf.Abs(Physics.gravity.y);
            if (g < 0.1f) g = 9.81f;
            float vy0 = Mathf.Max(8f, naturalThrowUpSpeed);
            float disc = vy0 * vy0 + 2f * g * (startPos.y - goalPos.y);
            float flightT = (vy0 + Mathf.Sqrt(Mathf.Max(0.01f, disc))) / g;
            flightT = Mathf.Max(0.8f, flightT);

            float vx = (goalPos.x - startPos.x) / flightT;
            float vz = (goalPos.z - startPos.z) / flightT;

            try
            {
                player.IsMovementLocked = false;
                player.isGrounded = false;
                rb.isKinematic = false;
                rb.useGravity = true;
                player.ApplyKnockback(new Vector3(vx, vy0, vz), 0.16f);

                VFXManager.Play(VFXId.BouncySuperLaunch, startPos + Vector3.up * 0.4f, Vector3.up, 1.35f);
                AudioManager.Library?.ch1WindGeneratorSpinUp?.PlayAt(startPos, 0.72f, 1.12f);

                Vector3 horizDir = new Vector3(vx, 0f, vz);
                if (horizDir.sqrMagnitude > 0.001f)
                {
                    player.transform.rotation = Quaternion.LookRotation(horizDir.normalized);
                }

                float elapsed = 0f;
                var waitFixed = new WaitForFixedUpdate();
                while (elapsed < flightT + 0.65f && player != null)
                {
                    elapsed += Time.fixedDeltaTime;
                    if (elapsed > 0.45f && player.IsGrounded)
                    {
                        break;
                    }
                    // Gunakan ApplyKnockback window agar BasePlayerController.HandleMovement tidak men-nol-kan X/Z sebelum Physics.Simulate(),
                    // sementara gravitasi Y berjalan natural membentuk parabola mulus hingga mendarat di SnowDeck_05.
                    Vector3 cur = player.GetLinearVelocity();
                    player.ApplyKnockback(new Vector3(vx, cur.y, vz), 0.12f);
                    yield return waitFixed;
                }
            }
            finally
            {
                if (player != null)
                {
                    player.IsMovementLocked = false;
                    player.ResetJumps();
                    _flightCooldownUntil[player] = Time.time + 1.0f;
                    _flyingPlayers.Remove(player);
                }
            }
        }

        private IEnumerator FlyThroughRingsRoutine(BasePlayerController player)
        {
            if (player == null) yield break;
            _flyingPlayers.Add(player);

            Rigidbody rb = player.RigidbodyComponent ?? player.GetComponent<Rigidbody>();
            bool prevKinematic = rb != null && rb.isKinematic;
            bool prevGravity = rb == null || rb.useGravity;

            var path = new List<Vector3>();
            Vector3 startPos = player.transform.position;
            Vector3 turbineCenter = updraftTrigger != null
                ? updraftTrigger.transform.TransformPoint(updraftTrigger.center)
                : (transform.position + Vector3.up * 4.5f);
            Vector3 liftTop = new Vector3(
                Mathf.Lerp(startPos.x, turbineCenter.x, 0.45f),
                Mathf.Max(startPos.y + windLaunchExtraHeight, turbineCenter.y - 1.0f),
                Mathf.Lerp(startPos.z, turbineCenter.z, 0.45f));

            path.Add(startPos);
            path.Add(liftTop);
            for (int i = 0; i < boostRingWaypoints.Count; i++)
            {
                if (boostRingWaypoints[i] != null) path.Add(boostRingWaypoints[i].position);
            }
            float lateralOffset = player.Type == PlayerType.Poly ? -1.0f : 1.0f;
            path.Add(flightLandingPosition + new Vector3(lateralOffset, 0.45f, 0f));

            int nextRingIdx = 2; // first BoostRing index inside path
            try
            {
                player.IsMovementLocked = true;
                player.IsMountedVehicle = true;
                player.isGrounded = false;
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.useGravity = false;
                    rb.isKinematic = true;
                }

                VFXManager.Play(VFXId.BouncySuperLaunch, startPos + Vector3.up * 0.5f, Vector3.up, 1.3f);
                AudioManager.Library?.ch1WindGeneratorSpinUp?.PlayAt(startPos, 0.7f, 1.15f);

                float elapsed = 0f;
                float dur = Mathf.Max(0.8f, flightDurationSeconds);
                var waitFixed = new WaitForFixedUpdate();

                while (elapsed < dur && player != null)
                {
                    elapsed += Time.fixedDeltaTime;
                    float u = Mathf.Clamp01(elapsed / dur);
                    // Slight ease-in/out so takeoff rises gracefully and landing settles softly
                    float curvedU = Mathf.SmoothStep(0f, 1f, u);
                    Vector3 targetPos = EvaluatePolylineCatmullRom(path, curvedU);
                    Vector3 tangent = EvaluatePolylineCatmullRom(path, Mathf.Min(1f, curvedU + 0.02f)) - targetPos;

                    if (rb != null)
                    {
                        rb.MovePosition(targetPos);
                    }
                    else
                    {
                        player.transform.position = targetPos;
                    }

                    Vector3 horizDir = new Vector3(tangent.x, 0f, tangent.z);
                    if (horizDir.sqrMagnitude > 0.001f)
                    {
                        player.transform.rotation = Quaternion.Slerp(
                            player.transform.rotation,
                            Quaternion.LookRotation(horizDir.normalized),
                            Time.fixedDeltaTime * 10f);
                    }

                    if (nextRingIdx < path.Count - 1)
                    {
                        float ringU = (float)nextRingIdx / (path.Count - 1);
                        if (curvedU >= ringU - 0.03f)
                        {
                            Vector3 rp = path[nextRingIdx];
                            VFXManager.Play(VFXId.DoubleJumpRing, rp, tangent.sqrMagnitude > 0.001f ? tangent.normalized : Vector3.forward, 1.3f);
                            AudioManager.Library?.sharedCircleZoneStep?.PlayAt(rp, 0.65f, 1.0f + (nextRingIdx - 2) * 0.08f);
                            nextRingIdx++;
                        }
                    }

                    yield return waitFixed;
                }
            }
            finally
            {
                if (rb != null)
                {
                    rb.isKinematic = prevKinematic;
                    rb.useGravity = prevGravity;
                    if (!rb.isKinematic)
                    {
                        rb.linearVelocity = new Vector3(1.2f, -1.2f, 2.8f);
                    }
                }
                if (player != null)
                {
                    player.IsMountedVehicle = false;
                    player.IsMovementLocked = false;
                    player.ResetJumps();
                    _flightCooldownUntil[player] = Time.time + 1.0f;
                    _flyingPlayers.Remove(player);
                }
            }
        }

        private static Vector3 EvaluatePolylineCatmullRom(List<Vector3> pts, float t)
        {
            if (pts == null || pts.Count == 0) return Vector3.zero;
            if (pts.Count == 1) return pts[0];
            int segCount = pts.Count - 1;
            float scaled = Mathf.Clamp01(t) * segCount;
            int idx = Mathf.Min(Mathf.FloorToInt(scaled), segCount - 1);
            float u = scaled - idx;

            Vector3 p0 = pts[Mathf.Max(0, idx - 1)];
            Vector3 p1 = pts[idx];
            Vector3 p2 = pts[idx + 1];
            Vector3 p3 = pts[Mathf.Min(pts.Count - 1, idx + 2)];

            float u2 = u * u;
            float u3 = u2 * u;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * u +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }
    }
}
