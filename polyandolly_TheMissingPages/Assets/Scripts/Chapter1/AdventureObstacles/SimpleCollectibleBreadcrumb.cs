using System.Collections;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Koin emas pemandu arah bergaya Biped 2 & Super Mario: tarikan magnet singkat,
    /// spin-pop, semburan bintang & konfeti origami, rumble ringan, dan combo pitch escalation.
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
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            PlayCoinChime();
            GameFeelManager.TriggerRumble(player.Type, 0.08f, 0.18f, 0.05f);
            StartCoroutine(MagnetPopRoutine(player.transform));
        }

        private IEnumerator MagnetPopRoutine(Transform target)
        {
            Vector3 startPos = transform.position;
            Vector3 startScale = transform.localScale;
            const float dur = 0.13f;
            float t = 0f;

            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = u * u;
                if (target != null)
                {
                    Vector3 goal = target.position + Vector3.up * 0.9f;
                    transform.position = Vector3.Lerp(startPos, goal, ease) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.35f);
                }
                transform.Rotate(0f, 1080f * Time.deltaTime, 0f, Space.World);
                transform.localScale = startScale * Mathf.Lerp(1.15f, 0.1f, ease);
                yield return null;
            }

            VFXManager.Play(VFXId.CoinCollect, transform.position, Vector3.up, 0.95f);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            Destroy(gameObject, 0.5f);
        }

        private void PlayCoinChime()
        {
            var lib = AudioManager.Library;
            if (lib != null && lib.sharedBreadcrumb != null)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayCombo(lib.sharedBreadcrumb, "breadcrumb", transform.position, 0.85f, 1.6f, 10);
                }
                else if (lib.sharedBreadcrumb.CanPlayNow())
                {
                    lib.sharedBreadcrumb.PlayAt(transform.position, 0.85f);
                }
                return;
            }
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
