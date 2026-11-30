using System;
using System.Collections;
using UnityEngine;
using PolyAndOlly.Audio;
using PolyAndOlly.VFX;
using Chapter5.Boss;

namespace Chapter5.Cannon
{
    /// <summary>
    /// Meriam Raksasa di Bulan (Giant Lunar Anti-UFO Cannon).
    /// Membutuhkan 2 syarat sebelum dapat ditembakkan:
    /// 1. Roket 3D termuat (Bangun Ruang: Kubus + Tabung + Kerucut)
    /// 2. Daya laser 100% tersambung (Bangun Datar: Cermin 1 -> Cermin 2 -> Cermin 3)
    /// Player 1 mengarahkan bidikan meriam, Player 2 melompat (Double Jump) menginjak pelatuk atas.
    /// Menembak jatuh UFO Induk di langit bulan!
    /// </summary>
    public class GiantMoonCannon : MonoBehaviour
    {
        [Header("Turret Rotations & Aiming")]
        [SerializeField] private Transform cannonBaseYaw;
        [SerializeField] private Transform barrelPitch;
        [SerializeField] private Transform muzzleFirePoint;
        [SerializeField] private Transform ufoTargetTransform;

        [Header("Requirements Status")]
        [SerializeField] private bool isRocketLoaded = false;
        [SerializeField] private bool isLaserPowered = false;

        [Header("Projectile & VFX")]
        [SerializeField] private GameObject firedRocketPrefab;
        [SerializeField] private ParticleSystem muzzleBlastParticles;
        [SerializeField] private ParticleSystem cannonAuraParticles;
        [SerializeField] private Light readyStatusLight;
        [SerializeField] private TextMesh cannonStatusDisplay;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip cannonReadyChime;
        [SerializeField] private AudioClip cannonFireBoomSound;

        [Header("UFO Boss Reference")]
        [SerializeField] private UfoBossController ufoBoss;

        private bool _isAimingPlayerNear = false;
        private bool _isFiring = false;
        private float _currentYaw = 0f;
        private float _currentPitch = 25f;

        public bool IsRocketLoaded => isRocketLoaded;
        public bool IsLaserPowered => isLaserPowered;
        public bool IsReadyToFire => isRocketLoaded && isLaserPowered && !_isFiring;

        public event Action OnCannonFired;

        private void Awake()
        {
            useGUILayout = false;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            UpdateDisplay();
        }

        public void SetRocketLoaded(bool loaded)
        {
            isRocketLoaded = loaded;
            CheckReadyStatus();
        }

        public void SetLaserPowered(bool powered)
        {
            isLaserPowered = powered;
            CheckReadyStatus();
        }

        public void SetAimingPlayerNear(bool isNear)
        {
            _isAimingPlayerNear = isNear;
        }

        private void CheckReadyStatus()
        {
            if (IsReadyToFire)
            {
                if (readyStatusLight != null) readyStatusLight.color = Color.green;
                if (cannonAuraParticles != null) cannonAuraParticles.Play();

                if (audioSource != null && cannonReadyChime != null)
                {
                    audioSource.PlayOneShot(cannonReadyChime);
                }

                Debug.Log("[GiantMoonCannon] MERIAM SIAP DITEMBAKKAN! Arahkan ke UFO dan injak pelatuk atas!");
            }
            else
            {
                if (readyStatusLight != null) readyStatusLight.color = Color.red;
                if (cannonAuraParticles != null) cannonAuraParticles.Stop();
            }

            UpdateDisplay();
        }

        public void AdjustAim(float deltaYaw, float deltaPitch)
        {
            _currentYaw = Mathf.Clamp(_currentYaw + deltaYaw, -60f, 60f);
            _currentPitch = Mathf.Clamp(_currentPitch + deltaPitch, 10f, 65f);

            if (cannonBaseYaw != null) cannonBaseYaw.localRotation = Quaternion.Euler(0f, _currentYaw, 0f);
            if (barrelPitch != null) barrelPitch.localRotation = Quaternion.Euler(-_currentPitch, 0f, 0f);
        }

        public void TriggerFire()
        {
            if (!IsReadyToFire)
            {
                Debug.LogWarning("[GiantMoonCannon] Meriam belum siap! Pastikan Roket 3D & Daya Laser sudah 100%.");
                return;
            }

            StartCoroutine(FireCannonRoutine());
        }

        private IEnumerator FireCannonRoutine()
        {
            _isFiring = true;
            Debug.Log("[GiantMoonCannon] FIRE!! MERIAM MENEMBAKKAN ROKET GEOMETRI KE UFO!");

            if (muzzleBlastParticles != null) muzzleBlastParticles.Play();
            Vector3 muzzlePos = muzzleFirePoint != null ? muzzleFirePoint.position : transform.position + Vector3.up * 4f;
            VFXManager.Play(VFXId.BossExplosion, muzzlePos, transform.forward, 1.25f);
            GameFeelManager.TriggerHitStop(0.06f, 0.04f);
            GameFeelManager.AddCameraTrauma(0.65f, muzzlePos, 70f, null);
            GameFeelManager.AddCameraFovPunch(5.0f, null);
            GameFeelManager.TriggerRumble(null, 0.75f, 0.88f, 0.28f);
            AudioManager.Instance?.DuckMusic(-5f, 0.35f, 0.6f);
            if (audioSource != null && cannonFireBoomSound != null)
            {
                audioSource.PlayOneShot(cannonFireBoomSound);
            }

            // Spawn roket proyektil meluncur cepat ke UFO
            Vector3 startPos = muzzleFirePoint != null ? muzzleFirePoint.position : transform.position + Vector3.up * 4f;
            Vector3 targetPos = ufoBoss != null ? ufoBoss.transform.position : (startPos + transform.forward * 60f + Vector3.up * 25f);

            GameObject rocket = firedRocketPrefab != null ? Instantiate(firedRocketPrefab, startPos, Quaternion.LookRotation(targetPos - startPos)) : null;

            float flightDuration = 1.8f;
            float elapsed = 0f;

            while (elapsed < flightDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / flightDuration;
                if (rocket != null)
                {
                    rocket.transform.position = Vector3.Lerp(startPos, targetPos, t);
                }
                yield return null;
            }

            if (rocket != null) Destroy(rocket);

            // Beri tahu UFO bahwa ia terkena tembakan telak
            if (ufoBoss != null)
            {
                ufoBoss.TakeDirectHit();
            }

            OnCannonFired?.Invoke();
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (cannonStatusDisplay != null)
            {
                string rText = isRocketLoaded ? "<color=green>[OK]</color>" : "<color=red>[BELUM]</color>";
                string lText = isLaserPowered ? "<color=green>[OK]</color>" : "<color=red>[BELUM]</color>";
                string fText = IsReadyToFire ? "<color=cyan>SIAP DITEMBAK!</color>" : "<color=yellow>MENUNGGU SYARAT...</color>";
                cannonStatusDisplay.text = $"MERIAM BULAN:\n1. Roket 3D: {rText}\n2. Daya Laser: {lText}\nSTATUS: {fText}";
            }
        }

        private void OnGUI()
        {
            if (!_isAimingPlayerNear) return;

            float w = 320;
            float h = 180;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - h - 30;

            GUI.Box(new Rect(x, y, w, h), "=== KEMUDI BIDIKAN MERIAM BULAN ===");

            GUI.Label(new Rect(x + 20, y + 30, 140, 25), $"Yaw (Arah): {_currentYaw:F0}°");
            if (GUI.Button(new Rect(x + 160, y + 30, 45, 25), "<")) AdjustAim(-5f, 0f);
            if (GUI.Button(new Rect(x + 215, y + 30, 45, 25), ">")) AdjustAim(5f, 0f);

            GUI.Label(new Rect(x + 20, y + 65, 140, 25), $"Pitch (Tinggi): {_currentPitch:F0}°");
            if (GUI.Button(new Rect(x + 160, y + 65, 45, 25), "v")) AdjustAim(0f, -5f);
            if (GUI.Button(new Rect(x + 215, y + 65, 45, 25), "^")) AdjustAim(0f, 5f);

            string status = IsReadyToFire ? "MERIAM SIAP! PLAYER 2 INJAK PELATUK ATAS!" : "LENGKAPI ROKET 3D & LASER 2D TERLEBIH DAHULU";
            GUI.color = IsReadyToFire ? Color.green : Color.yellow;
            GUI.Label(new Rect(x + 20, y + 105, w - 40, 30), status);
            GUI.color = Color.white;

            if (IsReadyToFire)
            {
                GUI.color = Color.red;
                if (GUI.Button(new Rect(x + 30, y + 135, w - 60, 35), ">> TEMBAK SEKARANG! <<"))
                {
                    TriggerFire();
                }
                GUI.color = Color.white;
            }
        }
    }
}
