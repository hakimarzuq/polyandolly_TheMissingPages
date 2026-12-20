using System;
using UnityEngine;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// Komponen animasi mengapung dinamis dengan efek "gelombang beriak" (Wave Float)
    /// untuk model 3D Bangun Ruang di Fase 1 dan Fase 2.
    /// 
    /// Karakteristik Gerak:
    /// 1. Undulasi Vertikal Multi-Sinus: Dua gelombang sinus bertumpuk (f1 = 1.8 Hz, f2 = 2.6 Hz)
    ///    menghasilkan gerakan naik-turun alami seperti benda mengapung di atas air (bukan mekanis kaku).
    /// 2. Offset Gelombang Antar-Lajur: Indeks lajur (0, 1, 2) menghasilkan phase offset riak ombak
    ///    sehingga ketiga objek membentuk gelombang beriringan melintasi lintasan rel.
    /// 3. Rotasi Yaw Murni (Parent Up): Berputar halus pada sumbu vertikal murni (Vector3.up)
    ///    tanpa kemiringan pitch/roll (Zero Tumbling) sehingga bentuk Torus dan Balok tetap tegak,
    ///    presisi, dan jelas terlihat dari segala sisi.
    /// 4. Anchor Absolut: Mengunci titik jangkar dasar (base anchor) sehingga posisi tidak pernah bergeser (zero drift).
    /// </summary>
    [DisallowMultipleComponent]
    public class BangunRuangWaveFloat : MonoBehaviour
    {
        [Header("Lane & Phase Configuration")]
        [Tooltip("Indeks lajur rel (0 = Kiri, 1 = Tengah, 2 = Kanan) untuk phase offset riak ombak.")]
        [Range(0, 2)]
        [SerializeField] private int laneIndex = 1;
        [SerializeField] private float lanePhaseMultiplier = 1.2f;

        [Header("Vertical Wave Motion (Multi-Frequency)")]
        [SerializeField] private float primaryFrequency = 1.8f;
        [SerializeField] private float primaryAmplitude = 0.12f;
        [SerializeField] private float secondaryFrequency = 2.6f;
        [SerializeField] private float secondaryAmplitude = 0.04f;

        [Header("Yaw Spin (Horizontal Rotation)")]
        [SerializeField] private float rotationSpeedYaw = 0.0f; // Dinonaktifkan agar bangun ruang gate tidak berputar
        [SerializeField] private bool enableYawRotation = false;

        private Vector3 _baseLocalPosition;
        private Quaternion _baseLocalRotation;
        private bool _isAnchorInitialized = false;
        private float _accumulatedYaw = 0f;
        private float _randomTimeSeed = 0f;

        public int LaneIndex
        {
            get => laneIndex;
            set => laneIndex = Mathf.Clamp(value, 0, 2);
        }

        public Vector3 BaseLocalPosition => _baseLocalPosition;
        public Quaternion BaseLocalRotation => _baseLocalRotation;

        private void Awake()
        {
            EnsureAnchor();
            _randomTimeSeed = UnityEngine.Random.Range(0f, 10f);
        }

        private void Start()
        {
            EnsureAnchor();
        }

        /// <summary>
        /// Mengunci anchor awal posisi dan rotasi lokal (hanya sekali, mencegah drift kumulatif).
        /// </summary>
        public void EnsureAnchor()
        {
            if (!_isAnchorInitialized)
            {
                _baseLocalPosition = transform.localPosition;
                _baseLocalRotation = transform.localRotation;
                _isAnchorInitialized = true;
            }
        }

        /// <summary>
        /// Mengatur titik jangkar dasar secara eksplisit (misalnya saat diatur ulang oleh builder).
        /// </summary>
        public void SetBaseAnchor(Vector3 pos, Quaternion rot, int lane = -1)
        {
            _baseLocalPosition = pos;
            _baseLocalRotation = rot;
            _isAnchorInitialized = true;
            if (lane >= 0) laneIndex = Mathf.Clamp(lane, 0, 2);
            ResetToAnchor();
        }

        private void Update()
        {
            if (!_isAnchorInitialized) EnsureAnchor();

            float t = Time.time + _randomTimeSeed;
            float phase = laneIndex * lanePhaseMultiplier;

            // 1. Undulasi Vertikal Multi-Sinusoidal (Gelombang beriak alami dan tidak monoton)
            float waveY = Mathf.Sin(t * primaryFrequency + phase) * primaryAmplitude
                        + Mathf.Sin(t * secondaryFrequency + phase * 1.3f) * secondaryAmplitude;

            // Pertahankan sumbu X dan Z tetap terkunci di anchor agar tidak bergeser dari tengah rel
            transform.localPosition = new Vector3(
                _baseLocalPosition.x,
                _baseLocalPosition.y + waveY,
                _baseLocalPosition.z
            );

            // 2. Akumulasi Rotasi Yaw Horizontal Murni (Sumbu Tegak Parent Up)
            if (enableYawRotation)
            {
                _accumulatedYaw = (_accumulatedYaw + rotationSpeedYaw * Time.deltaTime) % 360f;
                // Rotasi Yaw dikalikan di sisi luar (Left-Multiply) pada sumbu Vector3.up parent
                // sehingga Torus tetap berdiri tegak X=90° dan Balok tetap horizontal (tidak tumbling/miring)
                transform.localRotation = Quaternion.AngleAxis(_accumulatedYaw, Vector3.up) * _baseLocalRotation;
            }
        }

        /// <summary>
        /// Mengembalikan objek ke titik jangkar dasarnya.
        /// </summary>
        public void ResetToAnchor()
        {
            if (_isAnchorInitialized)
            {
                transform.localPosition = _baseLocalPosition;
                transform.localRotation = _baseLocalRotation;
            }
        }
    }
}
