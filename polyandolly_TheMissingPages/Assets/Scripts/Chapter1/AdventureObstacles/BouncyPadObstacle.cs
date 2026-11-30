using System.Collections;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Rintangan bantalan pegas memantul bergaya Biped 2 (Obstacle_BouncyPad).
    /// Melontarkan pemain secara vertikal (dan opsional dorongan maju) dengan efek squash & stretch.
    /// Jika karakter mendarat dengan Ground Slam, memberikan Super Bounce ekstra tinggi.
    /// </summary>
    public class BouncyPadObstacle : MonoBehaviour
    {
        [Header("Bounce Physics")]
        [SerializeField] private float normalBounceVelocity = 13.5f;
        [SerializeField] private float slamSuperBounceVelocity = 17.5f;
        [Tooltip("Dorongan kecepatan horizontal ke arah lokal forward pad (opsional untuk jarak antar tebing).")]
        [SerializeField] private float forwardBoost = 2.5f;
        [SerializeField] private float perPlayerCooldown = 0.28f;

        [Header("Visual & Audio")]
        [SerializeField] private Transform padVisual;
        [SerializeField] private Transform springAccordionVisual;
        [SerializeField] private AudioSource audioSource;

        private Vector3 _initialVisualScale = Vector3.one;
        private Vector3 _initialVisualLocalPos = Vector3.zero;
        private Vector3 _initialSpringScale = Vector3.one;
        private Coroutine _squashRoutine;
        private readonly System.Collections.Generic.Dictionary<BasePlayerController, float> _lastBounceTimes = new System.Collections.Generic.Dictionary<BasePlayerController, float>();
        private static AudioClip _boingClip;

        public float NormalBounceVelocity { get => normalBounceVelocity; set => normalBounceVelocity = value; }
        public float SlamSuperBounceVelocity { get => slamSuperBounceVelocity; set => slamSuperBounceVelocity = value; }
        public float ForwardBoost { get => forwardBoost; set => forwardBoost = value; }

        public void SetVisual(Transform vis, Transform springVis = null)
        {
            padVisual = vis;
            if (springVis != null) springAccordionVisual = springVis;
            CacheVisualRestState();
        }

        private void Awake()
        {
            if (padVisual == null)
            {
                padVisual = transform.Find("BounceCap") ?? transform;
            }
            if (springAccordionVisual == null)
            {
                springAccordionVisual = transform.Find("AccordionSpring");
            }
            CacheVisualRestState();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void CacheVisualRestState()
        {
            if (padVisual != null)
            {
                _initialVisualScale = padVisual.localScale;
                _initialVisualLocalPos = padVisual.localPosition;
            }
            if (springAccordionVisual != null)
            {
                _initialSpringScale = springAccordionVisual.localScale;
            }
        }

        private void Update()
        {
            // Keep thin trampoline sheet gently taut on its 4 wooden legs when idle
            if (_squashRoutine == null && padVisual != null)
            {
                float breath = Mathf.Sin(Time.time * 2.2f) * 0.006f;
                padVisual.localPosition = _initialVisualLocalPos + new Vector3(0f, breath, 0f);
                if (springAccordionVisual != null)
                {
                    float sy = 1f + breath * 1.2f;
                    springAccordionVisual.localScale = new Vector3(_initialSpringScale.x, _initialSpringScale.y * sy, _initialSpringScale.z);
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            TryBounceCollider(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryBounceCollider(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryBounceCollider(other);
        }

        private void TryBounceCollider(Collider col)
        {
            if (col == null) return;
            var player = col.GetComponent<BasePlayerController>() ?? col.GetComponentInParent<BasePlayerController>();
            if (player == null) return;

            if (_lastBounceTimes.TryGetValue(player, out float lastT) && Time.time - lastT < perPlayerCooldown)
            {
                return;
            }
            _lastBounceTimes[player] = Time.time;

            Rigidbody rb = player.RigidbodyComponent ?? player.GetComponent<Rigidbody>();
            if (rb == null) return;

            bool superBounce = false;
            var slam = player.GetComponent<PlayerSlam>();
            if (slam != null && slam.IsSlamming)
            {
                superBounce = true;
                slam.CancelSlam();
            }

            float vy = superBounce ? slamSuperBounceVelocity : normalBounceVelocity;
            Vector3 horizVel = forwardBoost > 0.01f ? transform.forward * forwardBoost : Vector3.zero;
#if UNITY_6000_0_OR_NEWER
            Vector3 curVel = rb.linearVelocity;
            Vector3 newVel = new Vector3(curVel.x, vy, curVel.z) + horizVel;
            rb.linearVelocity = newVel;
#else
            Vector3 curVel = rb.velocity;
            Vector3 newVel = new Vector3(curVel.x, vy, curVel.z) + horizVel;
            rb.velocity = newVel;
#endif
            if (forwardBoost > 0.01f)
            {
                StartCoroutine(AirCarryRoutine(player, horizVel));
            }
            player.isGrounded = false;
            TriggerSquashAnimation(superBounce);
            PlayBoingSound();
        }

        private IEnumerator AirCarryRoutine(BasePlayerController player, Vector3 horizCarry)
        {
            float elapsed = 0f;
            yield return new WaitForSeconds(0.12f);
            while (elapsed < 1.15f && player != null && !player.isGrounded)
            {
                player.SetActivePlatformVelocity(horizCarry);
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            if (player != null)
            {
                player.ClearPlatformVelocity();
            }
        }

        public void TriggerSquashAnimation(bool superBounce = false)
        {
            if (padVisual == null) return;
            if (_squashRoutine != null) StopCoroutine(_squashRoutine);
            _squashRoutine = StartCoroutine(SquashAndStretchRoutine(superBounce));
        }

        private IEnumerator SquashAndStretchRoutine(bool superBounce)
        {
            float duration = 0.78f;
            float elapsed = 0f;
            float freq = 22.5f;   // ~3.5 elastic oscillations
            float damping = 4.8f; // smooth harmonic decay
            float posAmp = superBounce ? 0.34f : 0.24f;
            float scaleAmp = superBounce ? 0.44f : 0.32f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                // Starts at -1 (impact compression), rebounds to +0.75 (launch stretch), then damped boing waves
                float wave = -Mathf.Cos(elapsed * freq) * Mathf.Exp(-elapsed * damping);

                float stretchY = Mathf.Clamp(1.0f + wave * scaleAmp, 0.48f, 1.48f);
                float stretchXZ = 1.0f / Mathf.Sqrt(stretchY);

                padVisual.localScale = new Vector3(
                    _initialVisualScale.x * stretchXZ,
                    _initialVisualScale.y * stretchY,
                    _initialVisualScale.z * stretchXZ);
                padVisual.localPosition = _initialVisualLocalPos + new Vector3(0f, wave * posAmp, 0f);

                if (springAccordionVisual != null)
                {
                    float springY = Mathf.Clamp(1.0f + wave * (scaleAmp * 1.35f), 0.35f, 1.62f);
                    float springXZ = 1.0f / Mathf.Sqrt(springY);
                    springAccordionVisual.localScale = new Vector3(
                        _initialSpringScale.x * springXZ,
                        _initialSpringScale.y * springY,
                        _initialSpringScale.z * springXZ);
                }

                yield return null;
            }

            padVisual.localScale = _initialVisualScale;
            padVisual.localPosition = _initialVisualLocalPos;
            if (springAccordionVisual != null)
            {
                springAccordionVisual.localScale = _initialSpringScale;
            }
            _squashRoutine = null;
        }

        private void PlayBoingSound()
        {
            if (audioSource == null) return;
            if (_boingClip == null)
            {
                int sr = 22050;
                int len = (int)(sr * 0.28f);
                float[] data = new float[len];
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)sr;
                    float freq = Mathf.Lerp(260f, 680f, t / 0.28f);
                    data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * (1f - t / 0.28f) * 0.45f;
                }
                _boingClip = AudioClip.Create("BouncyBoing", len, 1, sr, false);
                _boingClip.SetData(data, 0);
            }
            audioSource.PlayOneShot(_boingClip, 0.75f);
        }
    }
}
