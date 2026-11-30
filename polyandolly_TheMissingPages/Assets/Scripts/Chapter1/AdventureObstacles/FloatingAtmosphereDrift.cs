using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Gerak apung lembut untuk elemen dekorasi atmosfer Chapter 1 (balon udara kertas, lentera).
    /// </summary>
    public class FloatingAtmosphereDrift : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 1.4f;
        [SerializeField] private float bobFrequency = 0.42f;
        [SerializeField] private float swayAngle = 3.5f;
        [SerializeField] private float driftSpeed = 0.35f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;

        public void Configure(float bobAmp, float bobFreq, float swayDeg, float speed, float phase)
        {
            bobAmplitude = bobAmp;
            bobFrequency = bobFreq;
            swayAngle = swayDeg;
            driftSpeed = speed;
            phaseOffset = phase;
        }

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
        }

        private void Update()
        {
            float t = Time.time + phaseOffset;
            float y = Mathf.Sin(t * bobFrequency) * bobAmplitude;
            float x = Mathf.Sin(t * bobFrequency * 0.47f) * driftSpeed * 4.0f;
            float z = Mathf.Cos(t * bobFrequency * 0.31f) * driftSpeed * 3.0f;
            transform.localPosition = _baseLocalPos + new Vector3(x, y, z);

            float tiltZ = Mathf.Sin(t * bobFrequency * 0.85f) * swayAngle;
            float tiltX = Mathf.Cos(t * bobFrequency * 0.65f) * swayAngle * 0.6f;
            transform.localRotation = _baseLocalRot * Quaternion.Euler(tiltX, 0f, tiltZ);
        }
    }
}
