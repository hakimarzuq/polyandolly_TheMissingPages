using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.Painting
{
    /// <summary>
    /// Slider 3D besar yang harus didorong bersama oleh Player 1 dan Player 2
    /// untuk mengatur volume cairan cat (Target: 72 m³ untuk kolam 6x4x3).
    /// </summary>
    public class CoopVolumeSlider : MonoBehaviour
    {
        [Header("Slider Track Config")]
        [SerializeField] private Transform sliderHandle;
        [SerializeField] private float minTrackZ = -3f;
        [SerializeField] private float maxTrackZ = 3f;
        [SerializeField] private float minVolume = 0f;
        [SerializeField] private float maxVolume = 100f;
        [SerializeField] private float targetVolume = 72f;
        [SerializeField] private float pushSpeed = 1.8f;

        [Header("Display & Feedback")]
        [SerializeField] private TextMesh volumeDisplayText;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip slideMovingSound;
        [SerializeField] private AudioClip targetSuccessSound;

        [Header("Events")]
        public UnityEvent<float> OnVolumeChanged;
        public UnityEvent OnTargetVolumeReached;

        public float CurrentVolume => _currentVolume;
        public bool IsLocked => _isLocked;

        private float _currentVolume = 0f;
        private bool _p1Pushing = false;
        private bool _p2Pushing = false;
        private float _targetHoldTimer = 0f;
        private bool _isLocked = false;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            UpdateVolumeDisplay();
        }

        private void Update()
        {
            if (_isLocked) return;

            HandlePushing();
            CheckTargetAlignment();
        }

        public void SetPlayerPushing(int playerNumber, bool isPushing)
        {
            if (playerNumber == 1) _p1Pushing = isPushing;
            else if (playerNumber == 2) _p2Pushing = isPushing;
        }

        private void HandlePushing()
        {
            // Memerlukan kedua pemain mendorong bersamaan
            bool bothPushing = _p1Pushing && _p2Pushing;

            float pushDirection = 0f;
            if (bothPushing)
            {
                // Kontrol maju / mundur dorongan (W/S atau Panah Atas/Bawah)
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                {
                    pushDirection = 1f;
                }
                else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                {
                    pushDirection = -1f;
                }
            }

            if (Mathf.Abs(pushDirection) > 0.01f)
            {
                if (sliderHandle != null)
                {
                    Vector3 localPos = sliderHandle.localPosition;
                    localPos.z = Mathf.Clamp(localPos.z + pushDirection * pushSpeed * Time.deltaTime, minTrackZ, maxTrackZ);
                    sliderHandle.localPosition = localPos;

                    // Konversi posisi Z menjadi nilai volume 0 - 100
                    float t = Mathf.InverseLerp(minTrackZ, maxTrackZ, localPos.z);
                    _currentVolume = Mathf.Round(Mathf.Lerp(minVolume, maxVolume, t));

                    UpdateVolumeDisplay();
                    OnVolumeChanged?.Invoke(_currentVolume);

                    if (slideMovingSound != null && audioSource != null && !audioSource.isPlaying)
                    {
                        audioSource.PlayOneShot(slideMovingSound);
                    }
                }
            }
        }

        private void CheckTargetAlignment()
        {
            // Jika angka tepat di 72 (atau toleransi +/- 1)
            if (Mathf.Abs(_currentVolume - targetVolume) <= 1f)
            {
                _targetHoldTimer += Time.deltaTime;

                if (_targetHoldTimer >= 0.8f) // Tahan 0.8 detik untuk konfirmasi
                {
                    LockAndActivate();
                }
            }
            else
            {
                _targetHoldTimer = 0f;
            }
        }

        private void LockAndActivate()
        {
            _isLocked = true;
            _currentVolume = targetVolume;
            UpdateVolumeDisplay();

            if (volumeDisplayText != null)
            {
                volumeDisplayText.color = Color.green;
            }

            if (targetSuccessSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(targetSuccessSound);
            }

            Debug.Log($"[CoopVolumeSlider] TARGET VOLUME TEPAT: {_currentVolume} m³! GENERATOR CAT AKTIF!");
            OnTargetVolumeReached?.Invoke();
        }

        private void UpdateVolumeDisplay()
        {
            if (volumeDisplayText != null)
            {
                volumeDisplayText.text = $"VOLUME: {_currentVolume:0} m³\n(Target: {targetVolume:0} m³)";
                volumeDisplayText.color = (_currentVolume == targetVolume) ? Color.green : Color.yellow;
            }
        }
    }
}
