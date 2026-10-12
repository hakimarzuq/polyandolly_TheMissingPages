using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.NetFolding
{
    public enum TimingZone
    {
        Green,   // Sweet spot (+33.4% progres -> 3x sukses)
        Orange,  // Medium (+16.7% progres -> +2x tambahan)
        Red      // Bad (+10.0% progres -> +3x tambahan)
    }

    /// <summary>
    /// Mini-game slider timing untuk melipat jaring-jaring geometri.
    /// Jarum bergerak bolak-balik. Pemain menekan tombol untuk menghentikan jarum pada zona hijau.
    /// </summary>
    public class NetFoldingMinigame : MonoBehaviour
    {
        [Header("Target Geometric Nets")]
        [SerializeField] private GeometricNet cubeNet;
        [SerializeField] private GeometricNet prismNet;

        [Header("Slider Settings")]
        [SerializeField] private float needleSpeed = 2.5f;
        [SerializeField] private Transform needleTransform;
        [SerializeField] private float needleMinX = -1.2f;
        [SerializeField] private float needleMaxX = 1.2f;

        [Header("Visual & Feedback")]
        [SerializeField] private GameObject minigameUIObject;
        [SerializeField] private TextMesh feedbackText;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip perfectHitSound;
        [SerializeField] private AudioClip normalHitSound;
        [SerializeField] private AudioClip missHitSound;

        [Header("Events")]
        public UnityEvent<TimingZone> OnTimingHit;
        public UnityEvent OnAllNetsCompleted;

        public static event System.Action OnBothNetsFolded;

        private float _needleNormalized = 0.5f; // 0.0 (Kiri) sampai 1.0 (Kanan)
        private bool _movingRight = true;
        private bool _isActive = false;
        private GeometricNet _activeTargetNet;

        private void Start()
        {
            if (cubeNet != null) _activeTargetNet = cubeNet;
            else if (prismNet != null) _activeTargetNet = prismNet;
        }

        public void ActivateMinigame(bool active)
        {
            _isActive = active;
            if (minigameUIObject != null) minigameUIObject.SetActive(active);
        }

        private void Update()
        {
            if (!_isActive) return;

            UpdateNeedleMovement();
            HandleInput();
        }

        private void UpdateNeedleMovement()
        {
            float speed = needleSpeed * Time.deltaTime;
            if (_movingRight)
            {
                _needleNormalized += speed;
                if (_needleNormalized >= 1f)
                {
                    _needleNormalized = 1f;
                    _movingRight = false;
                }
            }
            else
            {
                _needleNormalized -= speed;
                if (_needleNormalized <= 0f)
                {
                    _needleNormalized = 0f;
                    _movingRight = true;
                }
            }

            if (needleTransform != null)
            {
                float posX = Mathf.Lerp(needleMinX, needleMaxX, _needleNormalized);
                Vector3 localPos = needleTransform.localPosition;
                localPos.x = posX;
                needleTransform.localPosition = localPos;
            }
        }

        private void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Return))
            {
                EvaluateHit();
            }
        }

        private void EvaluateHit()
        {
            // Tentukan zona berdasarkan posisi jarum (Tengah = 0.5f)
            float distFromCenter = Mathf.Abs(_needleNormalized - 0.5f);

            TimingZone hitZone;
            float progressAmount;

            // Sweet Spot Hijau (0.43 - 0.57) -> 3x sukses jadi 100%
            if (distFromCenter <= 0.07f)
            {
                hitZone = TimingZone.Green;
                progressAmount = 33.4f;
                ShowFeedback("SEMPURNA! (HIJAU)", Color.green, perfectHitSound);
            }
            // Zona Oranye (0.25 - 0.75) -> butuh +2x
            else if (distFromCenter <= 0.25f)
            {
                hitZone = TimingZone.Orange;
                progressAmount = 16.7f;
                ShowFeedback("BAGUS (ORANYE)", new Color(1f, 0.6f, 0f), normalHitSound);
            }
            // Zona Merah (Pinggir) -> butuh +3x
            else
            {
                hitZone = TimingZone.Red;
                progressAmount = 10.0f;
                ShowFeedback("LIPATAN MACET (MERAH)", Color.red, missHitSound);
            }

            OnTimingHit?.Invoke(hitZone);

            // Terapkan progres ke jaring yang sedang aktif
            if (_activeTargetNet != null && !_activeTargetNet.IsFolded)
            {
                _activeTargetNet.AddFoldProgress(progressAmount);

                if (_activeTargetNet.IsFolded)
                {
                    CheckNextTargetOrComplete();
                }
            }
        }

        private void CheckNextTargetOrComplete()
        {
            if (cubeNet != null && !cubeNet.IsFolded)
            {
                _activeTargetNet = cubeNet;
            }
            else if (prismNet != null && !prismNet.IsFolded)
            {
                _activeTargetNet = prismNet;
            }
            else
            {
                // Keduanya sudah 100% terlipat!
                _isActive = false;
                if (minigameUIObject != null) minigameUIObject.SetActive(false);

                Debug.Log("[NetFoldingMinigame] KEDUA JARING-JARING TELAH SELESAI DILIPAT!");
                OnAllNetsCompleted?.Invoke();
                OnBothNetsFolded?.Invoke();
            }
        }

        private void ShowFeedback(string text, Color color, AudioClip clip)
        {
            if (feedbackText != null)
            {
                feedbackText.text = text;
                feedbackText.color = color;
            }

            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
