using PolyAndOlly.Player;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter4.Floor2
{
    public enum CubeRotationMode
    {
        SteppedRandom,
        Continuous
    }

    /// <summary>
    /// Pengontrol rintangan kubus penyeberangan ke Challenge C (Lantai 2 Chapter 4).
    /// Menggabungkan translasi maju-mundur pada sumbu X (seperti platform Chained Together)
    /// dan rotasi dinamis (~5 kali rotasi per perjalanan melintasi jurang 15 meter).
    /// Dilengkapi sistem Platform Carriage (injeksi delta posisi) agar pemain yang berdiri
    /// di atas kubus terbawa secara mulus tanpa slip, sementara putaran permukaan menuntut
    /// pemain untuk terus bergerak/melompat agar tidak tergelincir jatuh ke jurang.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(Rigidbody))]
    public class EastCubeController : MonoBehaviour
    {
        [Header("Translasi Sumbu X (Maju-Mundur)")]
        [Tooltip("Batas koordinat X dermaga barat (titik awal keberangkatan).")]
        [SerializeField] private float startX = 28.5f;

        [Tooltip("Batas koordinat X dermaga timur (titik tujuan).")]
        [SerializeField] private float endX = 40.5f;

        [Tooltip("Kecepatan meluncur horizontal di sumbu X (m/s).")]
        [SerializeField] private float travelSpeed = 2.0f;

        [Tooltip("Waktu jeda singgah di tiap dermaga (detik) agar pemain sempat naik/turun.")]
        [SerializeField] private float dockDuration = 2.5f;

        [Header("Rotasi Dinamis")]
        [Tooltip("Mode rotasi kubus: SteppedRandom (langkah acak berfase) atau Continuous (berputar mulus terus-menerus).")]
        [SerializeField] private CubeRotationMode rotationMode = CubeRotationMode.SteppedRandom;

        [Tooltip("Sumbu perputaran kubus (default sumbu Z / forward sehingga kubus berguling membalik muka depan-belakang).")]
        [SerializeField] private Vector3 rotationAxis = Vector3.forward;

        [Tooltip("Target perkiraan jumlah putaran selama satu perjalanan dari barat ke timur.")]
        [SerializeField] private int targetRotationsPerTrip = 5;

        [Tooltip("Sudut rotasi per langkah pada mode Stepped (derajat, default 90).")]
        [SerializeField] private float stepAngle = 90f;

        [Tooltip("Durasi transisi rotasi per langkah (detik).")]
        [SerializeField] private float stepDuration = 0.7f;

        [Tooltip("Jeda diam datar antar langkah rotasi (detik).")]
        [SerializeField] private float stepPause = 0.5f;

        [Header("Audio Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip rotateStepSound;
        [SerializeField] private AudioClip dockArrivalSound;

        // Komponen Fisika
        private Rigidbody _rb;
        private BoxCollider _boxCollider;

        // State Translasi
        private float _currentX;
        private float _baseY;
        private float _baseZ;
        private int _travelDir = 1; // 1 = bergerak ke timur (+X), -1 = bergerak ke barat (-X)
        private bool _isDocked = false;
        private float _dockTimer = 0f;

        // State Rotasi
        private float _currentAngle = 0f;
        private Collider[] _overlapBuffer;
        private bool _isRotatingStep = false;
        private float _stepTimer = 0f;
        private float _stepStartAngle = 0f;
        private float _stepDir = 1f;
        private int _rotationsCompletedTrip = 0;

        // Rider Carriage Physics
        private readonly HashSet<Rigidbody> _riders = new HashSet<Rigidbody>();
        private readonly List<Rigidbody> _ridersToRemove = new List<Rigidbody>();

        public float StartX => startX;
        public float EndX => endX;
        public float CurrentX => _currentX;
        public float TravelSpeed => travelSpeed;
        public float DockDuration => dockDuration;
        public bool IsDocked => _isDocked;
        public float DockTimer => _dockTimer;
        public int TravelDirection => _travelDir;
        public CubeRotationMode RotationMode => rotationMode;
        public int RotationsCompletedThisTrip => _rotationsCompletedTrip;
        public int TargetRotationsPerTrip => targetRotationsPerTrip;
        public int RiderCount => _riders.Count;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
#if UNITY_6000_0_OR_NEWER
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
#endif
            }

            _boxCollider = GetComponent<BoxCollider>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            _currentX = transform.position.x;
            _baseY = transform.position.y;
            _baseZ = transform.position.z;

            // Jika posisi awal di luar batas, sesuaikan ke dermaga barat
            if (_currentX < Mathf.Min(startX, endX) || _currentX > Mathf.Max(startX, endX))
            {
                _currentX = startX;
            }
        }

        private void FixedUpdate()
        {
            StepSimulation(Time.fixedDeltaTime);
        }

        /// <summary>
        /// Mengeksekusi satu langkah simulasi fisika translasi, rotasi, dan pembawaan rider.
        /// Dapat dipanggil secara langsung oleh pengujian otomatis (EditMode) dengan delta time terkontrol.
        /// </summary>
        public void StepSimulation(float dt)
        {
            if (dt <= 0f) return;

            Vector3 oldPos = transform.position;
            Quaternion oldRot = transform.rotation;

            // 1. Logika Translasi Sumbu X
            UpdateTranslation(dt);

            // 2. Logika Rotasi Dinamis
            UpdateRotation(dt);

            // 3. Terapkan Posisi dan Rotasi ke Rigidbody Kinematik
            Vector3 newPos = new Vector3(_currentX, _baseY, _baseZ);
            Quaternion newRot = Quaternion.AngleAxis(_currentAngle, rotationAxis.normalized);

            transform.position = newPos;
            transform.rotation = newRot;

            if (_rb != null)
            {
                _rb.position = newPos;
                _rb.rotation = newRot;
                _rb.MovePosition(newPos);
                _rb.MoveRotation(newRot);
            }

            // 4. Deteksi & Injeksi Delta Posisi + Rotasi ke Rider (Platform Carriage)
            UpdateRiders(dt, oldPos, oldRot, newPos, newRot);
        }

        private void UpdateTranslation(float dt)
        {
            if (_isDocked)
            {
                _dockTimer += dt;
                if (_dockTimer >= dockDuration)
                {
                    _isDocked = false;
                    _dockTimer = 0f;
                    _travelDir = -_travelDir; // Balik arah perjalanan
                    _rotationsCompletedTrip = 0;
                }
                return;
            }

            float minX = Mathf.Min(startX, endX);
            float maxX = Mathf.Max(startX, endX);

            float targetX = (_travelDir > 0) ? maxX : minX;
            _currentX = Mathf.MoveTowards(_currentX, targetX, travelSpeed * dt);

            // Cek apakah mencapai dermaga ujung
            if (Mathf.Abs(_currentX - targetX) < 0.001f)
            {
                _currentX = targetX;
                _isDocked = true;
                _dockTimer = 0f;

                if (audioSource != null && dockArrivalSound != null)
                {
                    audioSource.PlayOneShot(dockArrivalSound);
                }
            }
        }

        private void UpdateRotation(float dt)
        {
            // Saat merapat di dermaga, tahan rotasi di posisi datar kelipatan 90 derajat
            if (_isDocked)
            {
                float nearestFlat = Mathf.Round(_currentAngle / 90f) * 90f;
                _currentAngle = Mathf.MoveTowards(_currentAngle, nearestFlat, 180f * dt);
                _isRotatingStep = false;
                _stepTimer = 0f;
                return;
            }

            if (rotationMode == CubeRotationMode.Continuous)
            {
                // Kecepatan putar dihitung agar menyelesaikan targetRotationsPerTrip putaran (360 deg) selama 1 trip
                float tripDistance = Mathf.Abs(endX - startX);
                float tripTime = travelSpeed > 0.01f ? (tripDistance / travelSpeed) : 6.0f;
                float rotSpeed = (targetRotationsPerTrip * 360f) / Mathf.Max(tripTime, 1.0f);

                _currentAngle += _travelDir * rotSpeed * dt;
                if (_currentAngle >= 36000f || _currentAngle <= -36000f) _currentAngle %= 360f;
            }
            else // SteppedRandom
            {
                _stepTimer += dt;

                if (!_isRotatingStep)
                {
                    if (_stepTimer >= stepPause)
                    {
                        _isRotatingStep = true;
                        _stepTimer = 0f;
                        _stepStartAngle = _currentAngle;

                        // Arah langkah putar acak dengan bias ke arah perjalanan
                        _stepDir = Random.value < 0.65f ? _travelDir : -_travelDir;

                        if (audioSource != null && rotateStepSound != null)
                        {
                            audioSource.PlayOneShot(rotateStepSound);
                        }
                    }
                }
                else
                {
                    float t = Mathf.Clamp01(_stepTimer / Mathf.Max(stepDuration, 0.05f));
                    // Smoothstep easing (kemudahan pijakan saat mulai & berhenti)
                    float smooth = t * t * (3f - 2f * t);
                    _currentAngle = _stepStartAngle + _stepDir * stepAngle * smooth;

                    if (_stepTimer >= stepDuration)
                    {
                        _isRotatingStep = false;
                        _stepTimer = 0f;
                        _currentAngle = _stepStartAngle + _stepDir * stepAngle;
                        _rotationsCompletedTrip++;
                    }
                }
            }
        }

        private void UpdateRiders(float dt, Vector3 oldPos, Quaternion oldRot, Vector3 newPos, Quaternion newRot)
        {
            // Deteksi proaktif pemain di atas kubus
            Vector3 scale = transform.lossyScale;
            float halfX = scale.x * 0.55f;
            float halfY = scale.y * 0.55f;
            float halfZ = scale.z * 0.55f;

            Vector3 checkCenter = newPos + Vector3.up * (halfY + 0.35f);
            Vector3 checkHalfExtents = new Vector3(halfX, 0.5f, halfZ);

            if (_overlapBuffer == null) _overlapBuffer = new Collider[16];
            int hitCount = Physics.OverlapBoxNonAlloc(checkCenter, checkHalfExtents, _overlapBuffer, Quaternion.identity);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = _overlapBuffer[i];
                if (hit == null) continue;

                if (IsPlayer(hit.gameObject))
                {
                    var pRb = hit.attachedRigidbody;
                    if (pRb != null && pRb != _rb)
                    {
                        _riders.Add(pRb);
                    }
                }
            }

            if (_riders.Count == 0) return;

            _ridersToRemove.Clear();
            Quaternion deltaRot = newRot * Quaternion.Inverse(oldRot);

            foreach (var rider in _riders)
            {
                if (rider == null || rider.isKinematic)
                {
                    _ridersToRemove.Add(rider);
                    continue;
                }

                // Cek apakah rider masih berada dalam jangkauan kubus
                Vector3 diff = rider.transform.position - newPos;
                if (Mathf.Abs(diff.x) > halfX * 1.8f || Mathf.Abs(diff.z) > halfZ * 1.8f || diff.y < -0.5f || diff.y > halfY + 3.0f)
                {
                    _ridersToRemove.Add(rider);
                    continue;
                }

                // Hitung perpindahan gabungan (translasi + perputaran permukaan kubus)
                Vector3 localOffset = Quaternion.Inverse(oldRot) * (rider.transform.position - oldPos);
                Vector3 targetPos = newPos + (newRot * localOffset);
                Vector3 riderDelta = targetPos - rider.transform.position;

                if (riderDelta.sqrMagnitude > 0f)
                {
                    rider.transform.position += riderDelta;
                    rider.position += riderDelta;
                }

                // Terapkan rotasi yaw (arah hadap pemain) jika kubus berputar
                Vector3 fwd = deltaRot * rider.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.001f)
                {
                    Quaternion yawRot = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                    rider.transform.rotation = yawRot;
                    rider.rotation = yawRot;
                }

                // Hubungkan kecepatan platform ke BasePlayerController
                var bpc = rider.GetComponent<BasePlayerController>();
                if (bpc != null && dt > 0.0001f)
                {
                    bpc.SetActivePlatformVelocity(riderDelta / dt);
                }
            }

            for (int i = 0; i < _ridersToRemove.Count; i++)
            {
                _riders.Remove(_ridersToRemove[i]);
            }
        }

        private bool IsPlayer(GameObject go)
        {
            if (go == null) return false;
            if (go.CompareTag("Player")) return true;
            string n = go.name.ToLower();
            return n.Contains("poly") || n.Contains("olly");
        }

        private void OnCollisionEnter(Collision collision)
        {
            RegisterCollisionRider(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            RegisterCollisionRider(collision);
        }

        private void RegisterCollisionRider(Collision collision)
        {
            if (collision == null || collision.gameObject == null) return;
            if (IsPlayer(collision.gameObject))
            {
                var pRb = collision.rigidbody;
                if (pRb != null && pRb != _rb)
                {
                    _riders.Add(pRb);
                }
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (collision == null || collision.rigidbody == null) return;
            _riders.Remove(collision.rigidbody);
        }

        /// <summary>
        /// Mendaftarkan rider langsung untuk kebutuhan pengujian unit test.
        /// </summary>
        public void AddRiderDirect(Rigidbody rider)
        {
            if (rider != null && !_riders.Contains(rider))
            {
                _riders.Add(rider);
            }
        }

        /// <summary>
        /// Pengaturan parameter langsung untuk kebutuhan pengujian unit test.
        /// </summary>
        public void ConfigureForTesting(float testStartX, float testEndX, float testSpeed, float testDockDuration, CubeRotationMode testMode)
        {
            startX = testStartX;
            endX = testEndX;
            travelSpeed = testSpeed;
            dockDuration = testDockDuration;
            rotationMode = testMode;
            _currentX = startX;
            _baseY = transform.position.y;
            _baseZ = transform.position.z;
            _travelDir = 1;
            _isDocked = false;
            _dockTimer = 0f;
            _rotationsCompletedTrip = 0;
            _currentAngle = 0f;
            _isRotatingStep = false;
            _stepTimer = 0f;
        }
    }
}
