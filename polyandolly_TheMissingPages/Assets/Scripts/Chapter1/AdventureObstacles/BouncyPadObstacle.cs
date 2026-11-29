using System.Collections;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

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
        [SerializeField] private AudioSource audioSource;

        private Vector3 _initialVisualScale = Vector3.one;
        private Coroutine _squashRoutine;
        private readonly System.Collections.Generic.Dictionary<BasePlayerController, float> _lastBounceTimes = new System.Collections.Generic.Dictionary<BasePlayerController, float>();
        private static AudioClip _boingClip;

        public float NormalBounceVelocity { get => normalBounceVelocity; set => normalBounceVelocity = value; }
        public float SlamSuperBounceVelocity { get => slamSuperBounceVelocity; set => slamSuperBounceVelocity = value; }
        public float ForwardBoost { get => forwardBoost; set => forwardBoost = value; }

        public void SetVisual(Transform vis)
        {
            padVisual = vis;
            if (padVisual != null) _initialVisualScale = padVisual.localScale;
        }

        private void Awake()
        {
            if (padVisual == null)
            {
                padVisual = transform.Find("BounceCap") ?? transform;
            }
            if (padVisual != null)
            {
                _initialVisualScale = padVisual.localScale;
            }
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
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
            TriggerSquashAnimation();
            PlayBoingSound();

            Vector3 vfxPos = transform.position + Vector3.up * 0.25f;
            player.GetComponent<JuiceSquashStretch>()?.PulseDoubleJump();
            if (superBounce)
            {
                VFXManager.Play(VFXId.BouncySuperLaunch, vfxPos, Vector3.up, 1.2f);
                GameFeelManager.TriggerHitStop(0.042f, 0.06f);
                GameFeelManager.AddCameraTrauma(0.38f, vfxPos, 24f, player.Type);
                GameFeelManager.AddCameraFovPunch(4.0f, player.Type);
                GameFeelManager.TriggerRumble(player.Type, 0.55f, 0.72f, 0.16f);
                AudioManager.Library?.playerAirWhooshBounce?.PlayAt(vfxPos, 0.92f, 1.08f);
            }
            else
            {
                VFXManager.Play(VFXId.BouncyLaunch, vfxPos, Vector3.up, 1.0f);
                GameFeelManager.AddCameraFovPunch(2.2f, player.Type);
                GameFeelManager.TriggerRumble(player.Type, 0.24f, 0.36f, 0.10f);
                AudioManager.Library?.playerAirWhooshBounce?.PlayAt(vfxPos, 0.72f, 1.0f);
            }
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

        private void TriggerSquashAnimation()
        {
            if (padVisual == null) return;
            if (_squashRoutine != null) StopCoroutine(_squashRoutine);
            _squashRoutine = StartCoroutine(SquashAndStretchRoutine());
        }

        private IEnumerator SquashAndStretchRoutine()
        {
            Vector3 squashed = new Vector3(_initialVisualScale.x * 1.18f, _initialVisualScale.y * 0.55f, _initialVisualScale.z * 1.18f);
            Vector3 stretched = new Vector3(_initialVisualScale.x * 0.90f, _initialVisualScale.y * 1.28f, _initialVisualScale.z * 0.90f);

            padVisual.localScale = squashed;
            yield return new WaitForSeconds(0.06f);

            float t = 0f;
            while (t < 0.14f)
            {
                t += Time.deltaTime;
                padVisual.localScale = Vector3.Lerp(squashed, stretched, t / 0.14f);
                yield return null;
            }

            t = 0f;
            while (t < 0.18f)
            {
                t += Time.deltaTime;
                padVisual.localScale = Vector3.Lerp(stretched, _initialVisualScale, t / 0.18f);
                yield return null;
            }

            padVisual.localScale = _initialVisualScale;
            _squashRoutine = null;
        }

        private void PlayBoingSound()
        {
            var lib = PolyAndOlly.Audio.AudioManager.Library;
            if (lib != null && lib.sharedBouncyPad != null && lib.sharedBouncyPad.CanPlayNow())
            {
                lib.sharedBouncyPad.PlayAt(transform.position, 0.90f);
                return;
            }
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
