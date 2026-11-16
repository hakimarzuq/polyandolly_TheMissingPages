using UnityEngine;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Memutar visual pusaran portal istana secara halus dan memberi denyut skala kecil
    /// agar gerbang menuju Chapter 4 Revisi tampak hidup.
    /// </summary>
    public class CastlePortalVortexSpinner : MonoBehaviour
    {
        [SerializeField] private float rotateSpeedDegPerSec = -65f;
        [SerializeField] private float pulseAmplitude = 0.04f;
        [SerializeField] private float pulseFrequency = 1.8f;

        private Vector3 _baseScale;
        private bool _initialized;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized)
            {
                _baseScale = transform.localScale;
                _initialized = true;
            }

            transform.Rotate(0f, 0f, rotateSpeedDegPerSec * Time.deltaTime, Space.Self);

            if (pulseAmplitude > 0f)
            {
                float s = 1f + Mathf.Sin(Time.time * pulseFrequency * Mathf.PI * 2f) * pulseAmplitude;
                transform.localScale = new Vector3(_baseScale.x * s, _baseScale.y * s, _baseScale.z);
            }
        }
    }
}
