using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Rintangan jungkat-jungkit fisika Co-op (Obstacle_WeightSeesaw).
    /// Olly (atau pasangan) berdiri di ujung pelontar; Poly harus membesar ke mode Raksasa (1.5x via R1 2x)
    /// dan melakukan Ground Slam pada ujung beban untuk melontarkan Olly ke tebing tinggi di depannya.
    /// </summary>
    public class WeightSeesawObstacle : MonoBehaviour
    {
        [Header("Seesaw Transforms")]
        [SerializeField] private Transform plankTransform;
        [SerializeField] private Transform launchZonePoint;
        [SerializeField] private Transform slamZonePoint;
        [SerializeField] private Transform landingTarget;
        [SerializeField] private TextMeshPro statusText;

        [Header("Physics & Launch Tuning")]
        [SerializeField] private float zoneRadius = 2.0f;
        [SerializeField] private float launchArcHeight = 5.5f;
        [SerializeField] private float launchFlightDuration = 0.95f;
        [SerializeField] private float plankIdleTiltDeg = 14f;
        [SerializeField] private float plankLaunchTiltDeg = -20f;
        [SerializeField] private float tiltSpeed = 14f;
        [SerializeField] private bool requireLargePoly = true;

        [Header("Audio & Events")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private UnityEvent onLaunchedSuccess;

        private float _targetTiltDeg = 14f;
        private float _currentTiltDeg = 14f;
        private float _lastSlamHandledTime = -10f;
        private float _hintClearTimer = 0f;
        private bool _hasLaunchedSuccessfully = false;
        private bool _isLaunchingPassenger = false;
        private static AudioClip _launchClip;

        public void Configure(
            Transform plank,
            Transform launchPoint,
            Transform slamPoint,
            Transform targetLanding,
            TextMeshPro feedbackText)
        {
            plankTransform = plank;
            launchZonePoint = launchPoint;
            slamZonePoint = slamPoint;
            landingTarget = targetLanding;
            statusText = feedbackText;
        }

        private void Awake()
        {
            _targetTiltDeg = plankIdleTiltDeg;
            _currentTiltDeg = plankIdleTiltDeg;
            if (plankTransform != null)
            {
                plankTransform.localRotation = Quaternion.Euler(_currentTiltDeg, 0f, 0f);
            }
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            if (plankTransform != null)
            {
                _currentTiltDeg = Mathf.Lerp(_currentTiltDeg, _targetTiltDeg, Time.deltaTime * tiltSpeed);
                plankTransform.localRotation = Quaternion.Euler(_currentTiltDeg, 0f, 0f);
            }

            if (_hintClearTimer > 0f)
            {
                _hintClearTimer -= Time.deltaTime;
                if (_hintClearTimer <= 0f && statusText != null)
                {
                    statusText.text = _hasLaunchedSuccessfully
                        ? "<color=#7CFF6B>BERHASIL! Olly aktifkan jembatan di atas</color>"
                        : "1) Olly di Bawah (Depan)  2) Poly <b>Raksasa (1.5x)</b> + <b>SLAM</b> Ujung Tinggi!";
                }
            }

            CheckPolySlamProximity();
        }

        private void CheckPolySlamProximity()
        {
            if (Time.time - _lastSlamHandledTime < 0.75f || slamZonePoint == null) return;

            var poly = Object.FindAnyObjectByType<PolyController>();
            if (poly == null) return;

            var slam = poly.GetComponent<PlayerSlam>();
            if (slam == null) return;

            if (slam.IsDescending || slam.IsStunned)
            {
                Vector3 polyPos = poly.transform.position;
                Vector3 slamPos = slamZonePoint.position;
                float horizDist = Vector2.Distance(new Vector2(polyPos.x, polyPos.z), new Vector2(slamPos.x, slamPos.z));
                float vertDist = Mathf.Abs(polyPos.y - slamPos.y);

                if (horizDist <= zoneRadius && vertDist <= 2.6f)
                {
                    TriggerPolySlam(poly, slam);
                }
            }
        }

        public void TriggerPolySlam(PolyController poly, PlayerSlam slam = null)
        {
            if (Time.time - _lastSlamHandledTime < 0.75f || _isLaunchingPassenger) return;
            _lastSlamHandledTime = Time.time;

            if (poly == null) return;

            if (requireLargePoly && poly.CurrentSizeState != PolySizeState.Large)
            {
                StartCoroutine(WeakBounceRoutine());
                SetTempFeedback("<color=#FFD54F>TERLALU RINGAN! Poly harus mode Raksasa (1.5x) lalu SLAM!</color>", 2.6f);
                return;
            }

            // Cari Olly (atau pemain di launchZonePoint)
            BasePlayerController passenger = FindPassengerInLaunchZone(poly);
            _targetTiltDeg = plankLaunchTiltDeg;

            if (passenger == null)
            {
                StartCoroutine(ResetPlankRoutine(1.4f));
                SetTempFeedback("<color=#FFCC80>Olly belum berdiri di ujung bawah papan!</color>", 2.2f);
                return;
            }

            LaunchPassenger(passenger);
            StartCoroutine(ResetPlankRoutine(1.6f));
        }

        private BasePlayerController FindPassengerInLaunchZone(PolyController poly)
        {
            if (launchZonePoint == null) return null;
            var players = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p == null || p == poly) continue;
                float horizDist = Vector2.Distance(
                    new Vector2(p.transform.position.x, p.transform.position.z),
                    new Vector2(launchZonePoint.position.x, launchZonePoint.position.z));
                float vertDist = Mathf.Abs(p.transform.position.y - launchZonePoint.position.y);
                if (horizDist <= zoneRadius * 1.25f && vertDist <= 2.5f)
                {
                    return p;
                }
            }
            return null;
        }

        private void LaunchPassenger(BasePlayerController passenger)
        {
            Rigidbody rb = passenger.RigidbodyComponent ?? passenger.GetComponent<Rigidbody>();
            if (rb == null) return;

            Vector3 startPos = passenger.transform.position;
            Vector3 targetPos = landingTarget != null
                ? landingTarget.position
                : (transform.position + transform.forward * 14f + Vector3.up * 6.5f);

            StartCoroutine(ParabolicFlightRoutine(passenger, rb, startPos, targetPos));

            _hasLaunchedSuccessfully = true;
            PlayLaunchSound();
            SetTempFeedback("<color=#7CFF6B>WUSH! Lontaran Co-op Berhasil!</color>", 3.0f);
            onLaunchedSuccess?.Invoke();
        }

        private IEnumerator ParabolicFlightRoutine(BasePlayerController passenger, Rigidbody rb, Vector3 startPos, Vector3 targetPos)
        {
            _isLaunchingPassenger = true;
            bool wasKinematic = rb.isKinematic;
            passenger.IsMountedVehicle = true;
            passenger.isGrounded = false;
            rb.isKinematic = true;

            float peakY = Mathf.Max(startPos.y, targetPos.y) + launchArcHeight;
            float ctrlY = 2f * peakY - 0.5f * (startPos.y + targetPos.y);
            float dur = Mathf.Max(0.45f, launchFlightDuration);
            float elapsed = 0f;

            while (elapsed < dur)
            {
                elapsed += Time.fixedDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                Vector3 pos = Vector3.Lerp(startPos, targetPos, u);
                float oneMinusU = 1f - u;
                pos.y = (oneMinusU * oneMinusU * startPos.y) + (2f * oneMinusU * u * ctrlY) + (u * u * targetPos.y);
                rb.MovePosition(pos);
                yield return new WaitForFixedUpdate();
            }

            rb.MovePosition(targetPos);
            rb.isKinematic = wasKinematic;
            if (!wasKinematic)
            {
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = Vector3.zero;
#else
                rb.velocity = Vector3.zero;
#endif
            }
            passenger.IsMountedVehicle = false;
            _isLaunchingPassenger = false;
        }

        private IEnumerator WeakBounceRoutine()
        {
            if (Application.isPlaying)
            {
                PolyAndOlly.Audio.AudioManager.Library?.ch1SeesawWeak?.PlayAt(transform.position, 0.80f);
            }
            _targetTiltDeg = 6f;
            yield return new WaitForSeconds(0.25f);
            _targetTiltDeg = plankIdleTiltDeg;
        }

        private IEnumerator ResetPlankRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            _targetTiltDeg = plankIdleTiltDeg;
        }

        private void SetTempFeedback(string msg, float duration)
        {
            if (statusText != null) statusText.text = msg;
            _hintClearTimer = duration;
        }

        private void PlayLaunchSound()
        {
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.ch1SeesawLaunch != null && lib.ch1SeesawLaunch.CanPlayNow())
            {
                lib.ch1SeesawLaunch.PlayAt(transform.position, 0.95f);
                return;
            }
            if (audioSource == null) return;
            if (_launchClip == null)
            {
                int sr = 22050;
                int len = (int)(sr * 0.35f);
                float[] data = new float[len];
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)sr;
                    float freq = Mathf.Lerp(180f, 520f, t / 0.35f);
                    data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * (1f - t / 0.35f) * 0.5f;
                }
                _launchClip = AudioClip.Create("SeesawLaunch", len, 1, sr, false);
                _launchClip.SetData(data, 0);
            }
            audioSource.PlayOneShot(_launchClip, 0.8f);
        }
    }
}
