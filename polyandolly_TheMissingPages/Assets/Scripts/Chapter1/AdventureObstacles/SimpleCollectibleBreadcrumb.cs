using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Koin emas pemandu arah bergaya Biped 2 di sepanjang jalur kayu, barel berputar, dan lintasan aman.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SimpleCollectibleBreadcrumb : MonoBehaviour
    {
        [SerializeField] private float spinSpeedDeg = 120f;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobFrequency = 2.4f;

        private Vector3 _startLocalPos;
        private bool _collected = false;
        private static AudioClip _coinClip;

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            _startLocalPos = transform.localPosition;
        }

        private void Update()
        {
            if (_collected) return;
            transform.Rotate(0f, spinSpeedDeg * Time.deltaTime, 0f, Space.World);
            float yOff = Mathf.Sin((Time.time * bobFrequency) + _startLocalPos.x + _startLocalPos.z) * bobAmplitude;
            transform.localPosition = _startLocalPos + Vector3.up * yOff;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || other == null) return;
            var player = other.GetComponent<BasePlayerController>();
            if (player == null) player = other.GetComponentInParent<BasePlayerController>();
            if (player == null) return;

            _collected = true;
            PlayCoinChime();

            // Sembunyikan visual & matikan collider lalu hancurkan setelah audio selesai
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            Destroy(gameObject, 0.5f);
        }

        private void PlayCoinChime()
        {
            if (_coinClip == null)
            {
                int sr = 44100;
                int samples = (int)(sr * 0.14f);
                _coinClip = AudioClip.Create("Biped2CoinDing", samples, 1, sr, false);
                float[] data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = i / (float)sr;
                    float f = (t < 0.06f) ? 987.77f : 1318.51f;
                    data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 16f) * 0.25f;
                }
                _coinClip.SetData(data, 0);
            }
            AudioSource.PlayClipAtPoint(_coinClip, transform.position, 0.45f);
        }
    }
}
