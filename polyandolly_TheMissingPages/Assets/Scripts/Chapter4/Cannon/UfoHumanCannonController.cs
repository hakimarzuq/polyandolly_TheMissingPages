using System;
using System.Collections;
using UnityEngine;

namespace Chapter4.Cannon
{
    /// <summary>
    /// Meriam Peluncur Co-op (Co-op Human Cannon) di UFO.
    /// Player A masuk ke dalam moncong meriam dan diam bersiap.
    /// Player B mengendalikan moncong meriam menggunakan 2 buah slider 3D:
    /// 1. Slider Kiri-Kanan (Horizontal Yaw: -45° s.d +45°)
    /// 2. Slider Atas-Bawah (Vertical Pitch: 15° s.d 60°)
    /// Saat tombol tembak ditekan, Player A ditembakkan melintasi jurang.
    /// Setelah ditembakkan, meriam dan slider otomatis kembali ke posisi default dengan animasi halus.
    /// </summary>
    public class UfoHumanCannonController : MonoBehaviour
    {
        [Header("Cannon Turret & Barrel")]
        [SerializeField] private Transform turretBaseYaw;
        [SerializeField] private Transform barrelPitch;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Transform chamberInsidePoint;
        [SerializeField] private Transform targetLandingPoint;

        [Header("Slider Settings & Angles")]
        [Range(-45f, 45f)] [SerializeField] private float currentYaw = 0f;
        [Range(15f, 60f)] [SerializeField] private float currentPitch = 35f;
        [SerializeField] private float defaultYaw = 0f;
        [SerializeField] private float defaultPitch = 35f;

        [Header("Launch Physics")]
        [SerializeField] private float launchSpeed = 22f;
        [SerializeField] private ParticleSystem muzzleFlashParticles;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip cannonLoadSound;
        [SerializeField] private AudioClip cannonFireSound;
        [SerializeField] private AudioClip turretMotorSound;

        private GameObject _loadedPlayer = null;
        private bool _isLoaded = false;
        private bool _isFiring = false;
        private bool _isControlOperatorNear = false;

        public bool IsLoaded => _isLoaded;
        public float CurrentYaw => currentYaw;
        public float CurrentPitch => currentPitch;

        public event Action<GameObject> OnPlayerFired;

        private void Awake()
        {
            useGUILayout = false;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            ApplyTurretRotations();
        }

        public void SetControlOperatorNear(bool isNear)
        {
            _isControlOperatorNear = isNear;
        }

        public void LoadPlayer(GameObject player)
        {
            if (_isLoaded || _isFiring) return;

            _loadedPlayer = player;
            _isLoaded = true;

            // Matikan pergerakan player sementara
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            var rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            if (chamberInsidePoint != null)
            {
                player.transform.position = chamberInsidePoint.position;
                player.transform.rotation = chamberInsidePoint.rotation;
                player.transform.SetParent(chamberInsidePoint, true);
            }

            if (audioSource != null && cannonLoadSound != null)
            {
                audioSource.PlayOneShot(cannonLoadSound);
            }

            Debug.Log($"[UfoCannon] Player '{player.name}' masuk ke dalam moncong meriam!");
        }

        public void SetYaw(float yaw)
        {
            if (_isFiring) return;
            currentYaw = Mathf.Clamp(yaw, -45f, 45f);
            ApplyTurretRotations();
        }

        public void SetPitch(float pitch)
        {
            if (_isFiring) return;
            currentPitch = Mathf.Clamp(pitch, 15f, 60f);
            ApplyTurretRotations();
        }

        private void ApplyTurretRotations()
        {
            if (turretBaseYaw != null)
            {
                turretBaseYaw.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
            }
            if (barrelPitch != null)
            {
                barrelPitch.localRotation = Quaternion.Euler(-currentPitch, 0f, 0f);
            }
        }

        public void FireCannon()
        {
            if (!_isLoaded || _isFiring || _loadedPlayer == null) return;
            StartCoroutine(FireSequenceRoutine());
        }

        private IEnumerator FireSequenceRoutine()
        {
            _isFiring = true;

            if (muzzleFlashParticles != null) muzzleFlashParticles.Play();
            if (audioSource != null && cannonFireSound != null)
            {
                audioSource.PlayOneShot(cannonFireSound);
            }

            var firedPlayer = _loadedPlayer;
            _loadedPlayer.transform.SetParent(null, true);

            Vector3 fireDir = muzzlePoint != null ? muzzlePoint.forward : transform.forward;
            Vector3 startPos = muzzlePoint != null ? muzzlePoint.position : transform.position + Vector3.up * 2f;
            firedPlayer.transform.position = startPos;

            _isLoaded = false;
            _loadedPlayer = null;

            // Parabolic Launch Coroutine
            StartCoroutine(ParabolicFlightRoutine(firedPlayer, fireDir));

            yield return new WaitForSeconds(0.8f);

            // Smooth Reset Meriam & Slider ke Posisi Default
            yield return StartCoroutine(SmoothResetRoutine());

            _isFiring = false;
            OnPlayerFired?.Invoke(firedPlayer);
        }

        private IEnumerator ParabolicFlightRoutine(GameObject player, Vector3 direction)
        {
            var cc = player.GetComponent<CharacterController>();
            var rb = player.GetComponent<Rigidbody>();

            Vector3 velocity = direction.normalized * launchSpeed + Vector3.up * (launchSpeed * 0.4f);
            float elapsed = 0f;
            float maxFlightTime = 3.5f;

            while (elapsed < maxFlightTime && player != null)
            {
                elapsed += Time.deltaTime;
                velocity += Vector3.down * (9.81f * 1.5f * Time.deltaTime); // Gravitasi parabolik
                Vector3 moveStep = velocity * Time.deltaTime;

                if (cc != null)
                {
                    cc.Move(moveStep);
                }
                else
                {
                    player.transform.position += moveStep;
                }

                // Cek mendarat
                if (elapsed > 0.4f && player.transform.position.y <= 0.6f)
                {
                    break;
                }

                yield return null;
            }

            if (cc != null) cc.enabled = true;
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }

            Debug.Log($"[UfoCannon] Player '{player.name}' sukses mendarat di seberang!");
        }

        private IEnumerator SmoothResetRoutine()
        {
            float startYaw = currentYaw;
            float startPitch = currentPitch;
            float elapsed = 0f;
            float duration = 1.5f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                t = t * t * (3f - 2f * t); // Smoothstep

                currentYaw = Mathf.Lerp(startYaw, defaultYaw, t);
                currentPitch = Mathf.Lerp(startPitch, defaultPitch, t);
                ApplyTurretRotations();
                yield return null;
            }

            currentYaw = defaultYaw;
            currentPitch = defaultPitch;
            ApplyTurretRotations();
        }

        private void OnGUI()
        {
            if (!_isControlOperatorNear) return;

            float w = 340;
            float h = 240;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - h - 30;

            GUI.Box(new Rect(x, y, w, h), "=== KONTROL MERIAM PELUNCUR CO-OP ===");

            // Status Meriam
            string status = _isLoaded ? "PLAYER SIAP DI DALAM MONCONG!" : "TUNGGU PLAYER MASUK KE MERIAM";
            GUI.color = _isLoaded ? Color.green : Color.yellow;
            GUI.Label(new Rect(x + 20, y + 30, w - 40, 25), status);
            GUI.color = Color.white;

            // Slider 1: Yaw (Kiri - Kanan)
            GUI.Label(new Rect(x + 20, y + 60, 140, 25), $"Yaw (Kiri/Kanan): {currentYaw:F0}°");
            float newYaw = GUI.HorizontalSlider(new Rect(x + 160, y + 65, 150, 20), currentYaw, -45f, 45f);
            if (Mathf.Abs(newYaw - currentYaw) > 0.1f) SetYaw(newYaw);

            // Slider 2: Pitch (Atas - Bawah)
            GUI.Label(new Rect(x + 20, y + 95, 140, 25), $"Pitch (Elevasi): {currentPitch:F0}°");
            float newPitch = GUI.HorizontalSlider(new Rect(x + 160, y + 100, 150, 20), currentPitch, 15f, 60f);
            if (Mathf.Abs(newPitch - currentPitch) > 0.1f) SetPitch(newPitch);

            // Tombol Tembak
            GUI.color = (_isLoaded && !_isFiring) ? Color.red : Color.gray;
            if (GUI.Button(new Rect(x + 30, y + 140, w - 60, 45), (_isLoaded && !_isFiring) ? ">> TEMBAKKAN MERIAM! <<" : "BELUM DAPAT DITEMBAK"))
            {
                FireCannon();
            }
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 20, y + 195, w - 40, 35), "Atur slider Yaw & Pitch, lalu tembakkan rekanmu!");
        }
    }
}
