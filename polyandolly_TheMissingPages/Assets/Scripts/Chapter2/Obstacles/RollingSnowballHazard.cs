using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter2.Obstacles
{
    /// <summary>
    /// Bola Salju Raksasa Menggelinding menuruni tanjakan Adv 3 (Chapter 2):
    /// - Mengikuti kontur lantai miring via raycast ke bawah.
    /// - Berputar realistis mengelilingi sumbu tegak lurus arah gerak.
    /// - Mendorong pemain keluar jalur jika tertabrak (pemain berlindung di ceruk sisi tebing),
    ///   TETAPI hancur berkeping bila Poly berukuran 1.5x (PolySizeState.Large).
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class RollingSnowballHazard : MonoBehaviour
    {
        [SerializeField] private float radius = 1.42f;
        [SerializeField] private float knockbackSpeed = 11.5f;
        [SerializeField] private float upwardLift = 4.8f;
        [SerializeField] private float hitCooldown = 0.65f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("3D Rolling Audio")]
        [SerializeField] private float audioMinDistance = 3.5f;
        [SerializeField] private float audioMaxDistance = 26.0f;
        [SerializeField] private float audioBaseVolume = 0.76f;

        private Vector3 _rollDir = Vector3.right;
        private float _speed = 9.5f;
        private float _maxDist = 114f;
        private float _traveled = 0f;
        private Transform _visualRoot;
        private RollingSnowballSpawner _owner;
        private Rigidbody _rb;
        private AudioSource _rollAudioSource;
        private Vector3 _physicsPos;
        private Quaternion _spinRotation = Quaternion.identity;
        private float _nextHitTime = 0f;
        private float _nextRumbleTime = 0f;

        public void Launch(RollingSnowballSpawner owner, Vector3 spawnPos, Vector3 dir, float speed, float maxDist, Transform visualRoot)
        {
            _owner = owner;
            _rollDir = new Vector3(dir.x, 0f, dir.z).normalized;
            if (_rollDir.sqrMagnitude < 0.01f) _rollDir = Vector3.right;
            _speed = speed;
            _maxDist = maxDist;
            _traveled = 0f;
            _visualRoot = visualRoot;
            _nextHitTime = 0f;

            _physicsPos = spawnPos;
            SnapPosToSlope(ref _physicsPos);
            _spinRotation = Quaternion.identity;

            transform.SetPositionAndRotation(_physicsPos, _spinRotation);
            gameObject.SetActive(true);
            if (_rb != null)
            {
                _rb.position = _physicsPos;
                _rb.rotation = _spinRotation;
            }
            EnsureAndPlayRollAudio();
        }

        private void Awake()
        {
            var sc = GetComponent<SphereCollider>();
            if (sc != null)
            {
                sc.isTrigger = true;
                sc.radius = radius * 0.92f;
            }
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void FixedUpdate()
        {
            float step = _speed * Time.fixedDeltaTime;
            _physicsPos += _rollDir * step;
            _traveled += step;

            SnapPosToSlope(ref _physicsPos);

            Vector3 spinAxis = Vector3.Cross(Vector3.up, _rollDir);
            if (spinAxis.sqrMagnitude < 0.0001f) spinAxis = Vector3.forward;
            spinAxis.Normalize();
            float angleDeg = (step / Mathf.Max(0.25f, radius)) * Mathf.Rad2Deg;

            if (_visualRoot == null || _visualRoot == transform)
            {
                _spinRotation = Quaternion.AngleAxis(angleDeg, spinAxis) * _spinRotation;
                if (_rb != null)
                {
                    _rb.MovePosition(_physicsPos);
                    _rb.MoveRotation(_spinRotation);
                }
                else
                {
                    transform.SetPositionAndRotation(_physicsPos, _spinRotation);
                }
            }
            else
            {
                if (_rb != null) _rb.MovePosition(_physicsPos);
                else transform.position = _physicsPos;
                _visualRoot.Rotate(spinAxis, angleDeg, Space.World);
            }

            if (Time.time >= _nextRumbleTime)
            {
                _nextRumbleTime = Time.time + 0.35f;
                VFXManager.PlaySnowStepPuff(_physicsPos - Vector3.up * (radius * 0.78f), 1.45f);
            }

            if (_traveled >= _maxDist)
            {
                Recycle();
            }
        }

        private void SnapPosToSlope(ref Vector3 pos)
        {
            Vector3 origin = pos + Vector3.up * 4.5f;
            var hits = Physics.RaycastAll(origin, Vector3.down, 12f, groundMask, QueryTriggerInteraction.Ignore);
            float bestY = pos.y - radius * 0.9f;
            float bestDelta = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider == null || h.normal.y < 0.65f) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                float dy = Mathf.Abs((h.point.y + radius * 0.9f) - pos.y);
                if (dy < bestDelta)
                {
                    bestDelta = dy;
                    bestY = h.point.y;
                }
            }
            if (bestDelta < float.MaxValue)
                pos = new Vector3(pos.x, bestY + radius * 0.90f, pos.z);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time < _nextHitTime) return;
            var player = other.GetComponent<BasePlayerController>() ?? other.GetComponentInParent<BasePlayerController>();
            if (player == null || player.IsMountedVehicle) return;

            var poly = player as PolyController;
            if (poly != null && poly.CurrentSizeState == PolySizeState.Large)
            {
                ShatterSnowball(poly.transform.position);
                return;
            }

            _nextHitTime = Time.time + hitCooldown;
            Vector3 lateral = Vector3.Cross(Vector3.up, _rollDir).normalized;
            float sideSign = Vector3.Dot(player.transform.position - transform.position, lateral) >= 0f ? 1f : -1f;
            Vector3 knockDir = (_rollDir * 0.72f + lateral * (sideSign * 0.55f)).normalized;
            Vector3 impulse = knockDir * knockbackSpeed + Vector3.up * upwardLift;

            player.ApplyKnockback(impulse, 0.34f);

            if (AudioManager.Library != null)
            {
                var clip = AudioManager.Library.ch2SnowballShatter ?? AudioManager.Library.ch2IceBoulderCrack;
                clip?.PlayAt(transform.position, 0.85f);
            }
            VFXManager.PlaySnowImpactBurst(transform.position, 1.3f);
            GameFeelManager.AddCameraTrauma(0.36f, transform.position, 22f, player.Type);
            GameFeelManager.TriggerRumble(player.Type, 0.6f, 0.7f, 0.16f);
        }

        private void ShatterSnowball(Vector3 smashOrigin)
        {
            if (AudioManager.Library != null)
            {
                var clip = AudioManager.Library.ch2SnowballShatter ?? AudioManager.Library.ch2IceBoulderShatter;
                clip?.PlayAt(transform.position, 1.0f);
            }
            VFXManager.PlaySnowImpactBurst(transform.position, 1.75f);
            VFXManager.PlayOrigamiDebris(transform.position + Vector3.up * 0.4f, new Color(0.93f, 0.96f, 1.0f), 1.5f, smashOrigin);
            GameFeelManager.TriggerHitStop(0.045f, 0.05f);
            GameFeelManager.AddCameraTrauma(0.42f, transform.position, 26f, PlayerType.Poly);
            GameFeelManager.TriggerRumble(PlayerType.Poly, 0.75f, 0.85f, 0.18f);
            Recycle();
        }

        private void Recycle()
        {
            StopRollAudio();
            gameObject.SetActive(false);
            if (_owner != null) _owner.NotifyRecycled(this);
        }

        private void OnDisable()
        {
            StopRollAudio();
        }

        private void EnsureAndPlayRollAudio()
        {
            var lib = AudioManager.Library;
            var evt = lib != null ? lib.ch2SnowballRollLoop : null;
            AudioClip clip = evt != null ? evt.GetFirstValidClip() : null;
            if (clip == null) return;

            if (_rollAudioSource == null)
            {
                _rollAudioSource = AudioManager.EnsureWorldLoopSource(
                    gameObject, clip, audioBaseVolume, audioMinDistance, audioMaxDistance, spatialBlend: 1.0f);
            }
            if (_rollAudioSource != null)
            {
                if (_rollAudioSource.clip != clip) _rollAudioSource.clip = clip;
                if (evt.MixerGroup != null) _rollAudioSource.outputAudioMixerGroup = evt.MixerGroup;
                _rollAudioSource.volume = audioBaseVolume;
                _rollAudioSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                if (!_rollAudioSource.isPlaying) _rollAudioSource.Play();
            }
        }

        private void StopRollAudio()
        {
            if (_rollAudioSource != null && _rollAudioSource.isPlaying)
                _rollAudioSource.Stop();
        }
    }
}
