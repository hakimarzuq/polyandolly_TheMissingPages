using System;
using System.Collections;
using UnityEngine;

namespace Chapter4.Battery
{
    /// <summary>
    /// Stasiun Pengisian Baterai Balok (Cuboid Battery Station) di UFO.
    /// Dimensi Baterai Balok: Panjang p = 4m, Lebar l = 3m, Tinggi t = 2m -> Volume = 24 m³.
    /// Pemain memasukkan volume balok 24 m³ ke konsol.
    /// Setelah baterai masuk ke selongsong, kedua pemain harus menginjak kedua pelat tutup baterai
    /// secara bersamaan (Dual Stomp) untuk mengunci baterai ke reaktor!
    /// </summary>
    public class UfoBatteryCuboidStation : MonoBehaviour
    {
        [Header("Cuboid Dimensions")]
        [SerializeField] private float lengthP = 4f;
        [SerializeField] private float widthL = 3f;
        [SerializeField] private float heightT = 2f;
        [SerializeField] private float correctVolume = 24f;

        [Header("Battery & Lid Visuals")]
        [SerializeField] private Transform batteryCuboidMesh;
        [SerializeField] private Transform leftLidPlate;
        [SerializeField] private Transform rightLidPlate;
        [SerializeField] private Light batteryCoreLight;
        [SerializeField] private GameObject exitGateToCannon;

        [Header("Console Displays")]
        [SerializeField] private TextMesh consoleInfoText;
        [SerializeField] private TextMesh consoleStatusText;

        [Header("Audio & SFX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip volumeSuccessSound;
        [SerializeField] private AudioClip volumeErrorSound;
        [SerializeField] private AudioClip dualLockClunkSound;

        private float _enteredVolume = 15f;
        private bool _isVolumeUnlocked = false;
        private bool _isDualLocked = false;
        private bool _isPlayerNearConsole = false;

        private bool _isLeftLidPressed = false;
        private bool _isRightLidPressed = false;

        public bool IsVolumeUnlocked => _isVolumeUnlocked;
        public bool IsDualLocked => _isDualLocked;

        public event Action OnBatteryFullyLocked;

        private void Awake()
        {
            useGUILayout = false;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            UpdateDisplay();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _isPlayerNearConsole = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _isPlayerNearConsole = false;
            }
        }

        public void AdjustEnteredVolume(float delta)
        {
            if (_isVolumeUnlocked) return;
            _enteredVolume = Mathf.Clamp(_enteredVolume + delta, 1f, 80f);
            UpdateDisplay();
        }

        public void SubmitBatteryVolume()
        {
            if (_isVolumeUnlocked) return;

            if (Mathf.Abs(_enteredVolume - correctVolume) <= 0.1f)
            {
                _isVolumeUnlocked = true;
                if (consoleStatusText != null) consoleStatusText.text = "STATUS: VOL TEPAT! INJAK TUTUP BATERAI BERDUA";
                if (batteryCoreLight != null) batteryCoreLight.color = Color.yellow;

                if (audioSource != null && volumeSuccessSound != null)
                {
                    audioSource.PlayOneShot(volumeSuccessSound);
                }

                // Turunkan baterai ke dalam slot
                StartCoroutine(LowerBatteryRoutine());
                Debug.Log("[UfoBattery] Volume Balok TEPAT (24 m³)! Baterai masuk, menunggu Dual Stomp...");
            }
            else
            {
                StartCoroutine(VolumeErrorRoutine());
            }
        }

        private IEnumerator LowerBatteryRoutine()
        {
            if (batteryCuboidMesh != null)
            {
                Vector3 startPos = batteryCuboidMesh.localPosition;
                Vector3 targetPos = startPos - Vector3.up * 1.5f;
                float elapsed = 0f;
                while (elapsed < 1.2f)
                {
                    elapsed += Time.deltaTime;
                    batteryCuboidMesh.localPosition = Vector3.Lerp(startPos, targetPos, elapsed / 1.2f);
                    yield return null;
                }
            }
        }

        private IEnumerator VolumeErrorRoutine()
        {
            if (consoleStatusText != null) consoleStatusText.text = "STATUS: SALAH! CEK p x l x t";
            if (batteryCoreLight != null) batteryCoreLight.color = Color.red;

            if (audioSource != null && volumeErrorSound != null)
            {
                audioSource.PlayOneShot(volumeErrorSound);
            }

            yield return new WaitForSeconds(1.5f);
            if (!_isVolumeUnlocked) UpdateDisplay();
        }

        public void SetLidState(bool isLeftSide, bool isPressed)
        {
            if (!_isVolumeUnlocked || _isDualLocked) return;

            if (isLeftSide) _isLeftLidPressed = isPressed;
            else _isRightLidPressed = isPressed;

            // Visual lid depress
            Transform lid = isLeftSide ? leftLidPlate : rightLidPlate;
            if (lid != null)
            {
                lid.localPosition = new Vector3(lid.localPosition.x, isPressed ? 0.05f : 0.2f, lid.localPosition.z);
            }

            // Periksa jika kedua tutup diinjak bersamaan
            if (_isLeftLidPressed && _isRightLidPressed)
            {
                LockBatteryPermanently();
            }
        }

        private void LockBatteryPermanently()
        {
            _isDualLocked = true;
            Debug.Log("[UfoBattery] DUAL STOMP BERHASIL! Tutup baterai terkunci rapat ke reaktor.");

            if (consoleStatusText != null) consoleStatusText.text = "STATUS: BATERAI TERKUNCI & AKTIF 100%!";
            if (batteryCoreLight != null) batteryCoreLight.color = Color.green;

            if (audioSource != null && dualLockClunkSound != null)
            {
                audioSource.PlayOneShot(dualLockClunkSound);
            }

            if (exitGateToCannon != null)
            {
                exitGateToCannon.SetActive(false); // Buka gerbang ke area meriam
            }

            OnBatteryFullyLocked?.Invoke();
        }

        private void UpdateDisplay()
        {
            if (consoleInfoText != null)
            {
                consoleInfoText.text = $"BATERAI BALOK: p={lengthP}m, l={widthL}m, t={heightT}m\nRumus: V = p × l × t";
            }
            if (consoleStatusText != null && !_isVolumeUnlocked)
            {
                consoleStatusText.text = $"INPUT: {_enteredVolume:F0} m³";
            }
            if (batteryCoreLight != null && !_isVolumeUnlocked)
            {
                batteryCoreLight.color = Color.cyan;
            }
        }

        private void OnGUI()
        {
            if (!_isPlayerNearConsole || _isVolumeUnlocked) return;

            float w = 320;
            float h = 220;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - h - 30;

            GUI.Box(new Rect(x, y, w, h), "=== KALKULATOR VOLUME BATERAI BALOK ===");
            GUI.Label(new Rect(x + 20, y + 30, w - 40, 40), $"Dimensi: Panjang = {lengthP}m, Lebar = {widthL}m, Tinggi = {heightT}m\nRumus: V = p × l × t");

            GUI.Label(new Rect(x + 20, y + 75, 100, 30), "Nilai Volume:");
            if (GUI.Button(new Rect(x + 120, y + 75, 35, 30), "-5")) AdjustEnteredVolume(-5f);
            if (GUI.Button(new Rect(x + 160, y + 75, 30, 30), "-1")) AdjustEnteredVolume(-1f);
            GUI.Label(new Rect(x + 195, y + 75, 55, 30), $"{_enteredVolume:F0} m³", GUI.skin.box);
            if (GUI.Button(new Rect(x + 255, y + 75, 30, 30), "+1")) AdjustEnteredVolume(1f);
            if (GUI.Button(new Rect(x + 290, y + 75, 35, 30), "+5")) AdjustEnteredVolume(5f);

            GUI.color = Color.yellow;
            if (GUI.Button(new Rect(x + 30, y + 125, w - 60, 40), ">> MASUKKAN BATERAI BALOK <<"))
            {
                SubmitBatteryVolume();
            }
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 20, y + 175, w - 40, 30), "Hitung volume balok dan masukkan baterai.");
        }
    }
}
