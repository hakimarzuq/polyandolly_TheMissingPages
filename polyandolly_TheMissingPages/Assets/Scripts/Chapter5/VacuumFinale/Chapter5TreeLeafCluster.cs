using System.Collections;
using UnityEngine;

namespace Chapter5.VacuumFinale
{
    /// <summary>
    /// Cluster dedaunan sisik pada Pohon Raksasa (LeafCluster_01..12) yang dapat bergetar,
    /// menebarkan daun & kelopak warna-warni ke arah corong selang, lalu tersedot habis ke Mesin Vacuum!
    /// </summary>
    public class Chapter5TreeLeafCluster : MonoBehaviour
    {
        [Header("Suction Configuration")]
        [SerializeField] private bool isShieldCluster = false;
        [SerializeField] private float suctionDuration = 3.5f;
        [SerializeField] private float decayRate = 0.15f;
        [SerializeField] private float flyDuration = 0.85f;

        private Vector3 _initialLocalPos;
        private Quaternion _initialLocalRot;
        private Vector3 _initialLocalScale;
        private float _suctionProgress = 0f;
        private float _lastSuckedTime = -10f;
        private bool _isDetaching = false;
        private bool _isSucked = false;
        private float _loosePetalTimer = 0f;
        private float _shakeSeed = 0f;

        public bool IsShieldCluster => isShieldCluster;
        public bool IsSucked => _isSucked;
        public bool IsDetaching => _isDetaching;
        public float SuctionProgress => _suctionProgress;

        public void ConfigureCluster(bool shieldCluster, float duration = 0.72f)
        {
            isShieldCluster = shieldCluster;
            suctionDuration = Mathf.Max(0.25f, duration);
        }

        private void Awake()
        {
            _initialLocalPos = transform.localPosition;
            _initialLocalRot = transform.localRotation;
            _initialLocalScale = transform.localScale;
            _shakeSeed = _initialLocalPos.x * 11.3f + _initialLocalPos.y * 7.1f + _initialLocalPos.z * 5.7f;
        }

        private void Update()
        {
            if (_isSucked || _isDetaching) return;

            // Jika tidak sedang disedot selama >0.15s, kembali tenang perlahan ke posisi semula
            if (Time.time - _lastSuckedTime > 0.15f)
            {
                _suctionProgress = Mathf.Max(0f, _suctionProgress - Time.deltaTime * decayRate);
                float blend = 1f - Mathf.Exp(-8f * Time.deltaTime);
                transform.localPosition = Vector3.Lerp(transform.localPosition, _initialLocalPos, blend);
                transform.localRotation = Quaternion.Slerp(transform.localRotation, _initialLocalRot, blend);
                transform.localScale = Vector3.Lerp(transform.localScale, _initialLocalScale, blend);
            }
        }

        /// <summary>
        /// Getaran angin ringan untuk cluster di pinggir kerucut angin (belum ditarik lepas sepenuhnya).
        /// </summary>
        public void ApplyGentleRustle(float dt)
        {
            if (_isSucked || _isDetaching) return;
            _lastSuckedTime = Time.time;
            float amp = 0.05f;
            transform.localPosition = _initialLocalPos + new Vector3(
                Mathf.Sin(Time.time * 28f + _shakeSeed) * amp,
                Mathf.Cos(Time.time * 24f + _shakeSeed) * amp,
                0f);
        }

        /// <summary>
        /// Dipanggil setiap frame saat kerucut hisap Vacuum mengenai cluster dedaunan ini.
        /// Mengembalikan true tepat saat cluster terlepas & terbang ke corong Vacuum!
        /// </summary>
        public bool ApplySuction(
            float dt,
            Transform nozzleTarget,
            float intensity,
            System.Action<Vector3> spawnLoosePetalCallback)
        {
            if (_isSucked || _isDetaching || nozzleTarget == null) return false;

            _lastSuckedTime = Time.time;
            _suctionProgress = Mathf.Clamp01(_suctionProgress + (dt * intensity) / Mathf.Max(0.2f, suctionDuration));

            // Efek bergetar kencang & tertarik condong ke arah corong selang
            Vector3 toNozzleLocal = transform.parent != null
                ? transform.parent.InverseTransformPoint(nozzleTarget.position) - _initialLocalPos
                : (nozzleTarget.position - transform.position);
            Vector3 pullDir = toNozzleLocal.sqrMagnitude > 0.001f ? toNozzleLocal.normalized : Vector3.forward;

            float shakeAmp = 0.08f + 0.24f * _suctionProgress;
            Vector3 jitter = new Vector3(
                Mathf.Sin(Time.time * 48f + _shakeSeed) * shakeAmp,
                Mathf.Cos(Time.time * 41f + _shakeSeed) * shakeAmp,
                Mathf.Sin(Time.time * 53f + _shakeSeed * 0.5f) * shakeAmp);

            transform.localPosition = _initialLocalPos + pullDir * (0.42f * _suctionProgress) + jitter;
            transform.localRotation = _initialLocalRot * Quaternion.Euler(
                Mathf.Sin(Time.time * 32f) * 14f * _suctionProgress,
                Mathf.Cos(Time.time * 28f) * 14f * _suctionProgress,
                0f);
            transform.localScale = _initialLocalScale * (1f + 0.08f * Mathf.Sin(Time.time * 36f));

            // Lepaskan helai daun & kelopak warna-warni melayang menuju corong!
            _loosePetalTimer -= dt;
            if (_loosePetalTimer <= 0f)
            {
                _loosePetalTimer = 0.14f;
                spawnLoosePetalCallback?.Invoke(transform.position + Random.insideUnitSphere * 0.55f);
            }

            if (_suctionProgress >= 1f)
            {
                _isDetaching = true;
                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.ch5LeafRustleSuck?.PlayAt(transform.position, 0.88f);
                }
                StartCoroutine(FlyIntoNozzleRoutine(nozzleTarget, spawnLoosePetalCallback));
                return true;
            }

            return false;
        }

        private IEnumerator FlyIntoNozzleRoutine(Transform nozzleTarget, System.Action<Vector3> spawnLoosePetalCallback)
        {
            Vector3 startWorld = transform.position;
            Quaternion startRot = transform.rotation;
            Vector3 startScale = transform.localScale;
            Vector3 sideAxis = Vector3.Cross((nozzleTarget.position - startWorld).normalized, Vector3.up);
            if (sideAxis.sqrMagnitude < 0.01f) sideAxis = Vector3.right;
            sideAxis.Normalize();

            // Burst 3 kelopak & daun lepas saat cluster tercabut dari dahan
            for (int b = 0; b < 3; b++)
            {
                spawnLoosePetalCallback?.Invoke(startWorld + Random.insideUnitSphere * 0.65f);
            }

            float elapsed = 0f;
            while (elapsed < flyDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flyDuration);
                float ease = t * t * (2.2f - 1.2f * t);

                Vector3 targetPos = nozzleTarget != null ? nozzleTarget.position : startWorld;
                float swirl = Mathf.Sin(t * Mathf.PI) * 1.15f * (1f - t * 0.5f);
                Vector3 pos = Vector3.Lerp(startWorld, targetPos, ease)
                            + sideAxis * (Mathf.Cos(t * Mathf.PI * 2.5f) * swirl)
                            + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.65f);

                transform.position = pos;
                transform.rotation = startRot * Quaternion.Euler(t * 420f, t * 540f, t * 280f);
                float scaleFactor = Mathf.Lerp(1f, 0.08f, t * t);
                transform.localScale = startScale * scaleFactor;
                yield return null;
            }

            _isSucked = true;
            _isDetaching = false;
            gameObject.SetActive(false);
        }

        public void ResetCluster()
        {
            StopAllCoroutines();
            _isSucked = false;
            _isDetaching = false;
            _suctionProgress = 0f;
            transform.localPosition = _initialLocalPos;
            transform.localRotation = _initialLocalRot;
            transform.localScale = _initialLocalScale;
            gameObject.SetActive(true);
        }
    }
}
