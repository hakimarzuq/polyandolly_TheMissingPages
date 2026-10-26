using UnityEngine;
using UnityEngine.Events;
using TMPro;
using Chapter1.Common;
using PolyAndOlly.Player;

namespace Chapter3.Factory
{
    /// <summary>
    /// Pengelola aktivasi pabrik di awal Chapter 3.
    /// - Memerlukan kedua pemain melakukan Ground Slam (atau injakan berbobot) pada tombol masing-masing.
    /// - Mengaktifkan lampu sirine berputar dan countdown timer 5 menit (300 detik).
    /// - Memanggil derek (Crane) untuk menurunkan jaring-jaring geometri.
    /// - Menampilkan feedback status tombol ("TOMBOL 1 AKTIF! Menunggu Tombol 2...").
    /// - Kompatibel dengan TextMeshPro dan fallback ke legacy TextMesh tanpa error.
    /// - 0 GC per frame di dalam Update loop berkat integer seconds comparison caching.
    /// </summary>
    [DisallowMultipleComponent]
    public class FactoryActivationManager : MonoBehaviour
    {
        [Header("Activation Status")]
        [SerializeField] private bool player1OnButton = false;
        [SerializeField] private bool player2OnButton = false;
        [SerializeField] private bool isActivated = false;

        [Header("Hazard Siren & Audio")]
        [SerializeField] private Transform sirenLightPivot;
        [SerializeField] private Light sirenLightSource;
        [Tooltip("Kecepatan putar lampu sirine bahaya (derajat/detik).")]
        [SerializeField] private float sirenRotateSpeed = 360f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip alarmSirenSound;
        [SerializeField] private AudioClip buttonClickSound;

        [Header("5-Minute Countdown Timer")]
        [Tooltip("Durasi awal hitung mundur pabrik dalam detik (Default: 300 detik = 5 menit).")]
        [SerializeField] private float initialDuration = 300f;
        [SerializeField] private float timeRemaining = 300f;
        [Tooltip("Batas sisa waktu (detik) saat teks timer berubah merah.")]
        [SerializeField] private float warningThresholdSeconds = 60f;
        [Tooltip("Komponen TextMeshPro (World) penampil waktu hitung mundur 3D.")]
        [SerializeField] private TMP_Text timerDisplay3D;
        [Tooltip("Komponen legacy TextMesh 3D cadangan.")]
        [SerializeField] private TextMesh legacyTimerDisplay;
        [SerializeField] private float timerFontSize = 4.5f;

        [Header("Status Feedback")]
        [Tooltip("Komponen teks status pesan tombol ('TOMBOL 1 AKTIF! Menunggu Tombol 2...').")]
        [SerializeField] private TMP_Text statusFeedbackText;

        [Header("Solo Mode Fallback")]
        [Tooltip("Izinkan aktivasi solo jika hanya ada 1 pemain aktif di scene.")]
        [SerializeField] private bool allowSoloAutoAssist = false;

        [Header("Events")]
        public UnityEvent OnFactoryActivated = new UnityEvent();
        public UnityEvent OnTimerExpired = new UnityEvent();

        public bool IsActivated => isActivated;
        public float TimeRemaining => timeRemaining;
        public TMP_Text TimerDisplay3D => timerDisplay3D;
        public TextMesh LegacyTimerDisplay => legacyTimerDisplay != null ? legacyTimerDisplay : _legacyTextMesh;
        public bool Player1OnButton => player1OnButton;
        public bool Player2OnButton => player2OnButton;

        private int _lastDisplayedTotalSeconds = -1;
        private TextMesh _legacyTextMesh;

        private void Awake()
        {
            isActivated = false;
            player1OnButton = false;
            player2OnButton = false;
            timeRemaining = initialDuration;
            _lastDisplayedTotalSeconds = -1;

            if (sirenLightSource != null) sirenLightSource.enabled = false;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();

            EnsureTimerDisplayTMP();
            UpdateTimerDisplay(true);
        }

        private void EnsureTimerDisplayTMP()
        {
            GameObject timerObj = GameObject.Find("FactoryTimer_Display");
            if (timerObj != null)
            {
                if (legacyTimerDisplay == null) legacyTimerDisplay = timerObj.GetComponent<TextMesh>();
                if (_legacyTextMesh == null) _legacyTextMesh = legacyTimerDisplay;

                if (timerDisplay3D == null)
                {
                    timerDisplay3D = timerObj.GetComponent<TMP_Text>();
                }

                if (timerDisplay3D != null)
                {
                    timerDisplay3D.enabled = true;
                    if (timerDisplay3D.font == null)
                    {
                        var defaultFont = TMP_Settings.defaultFontAsset;
                        if (defaultFont != null) timerDisplay3D.font = defaultFont;
                    }
                }
                else if (_legacyTextMesh != null)
                {
                    TextMeshPro tmp = timerObj.GetComponent<TextMeshPro>();
                    if (tmp == null) tmp = timerObj.AddComponent<TextMeshPro>();
                    tmp.fontSize = timerFontSize;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.enabled = true;
                    if (tmp.font == null && TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
                    timerDisplay3D = tmp;
                }
            }

            if (timerDisplay3D == null)
            {
                timerDisplay3D = GetComponentInChildren<TMP_Text>(true);
                if (timerDisplay3D != null) timerDisplay3D.enabled = true;
            }

            if (timerDisplay3D == null)
            {
                Transform child = transform.Find("TimerText") ?? transform.Find("TimerDisplay") ?? transform.Find("Text");
                if (child != null)
                {
                    TextMeshPro tmp = child.GetComponent<TextMeshPro>();
                    if (tmp == null) tmp = child.gameObject.AddComponent<TextMeshPro>();
                    tmp.fontSize = timerFontSize;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.enabled = true;
                    if (tmp.font == null && TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
                    timerDisplay3D = tmp;
                }
            }
        }

        public void ResetFactory()
        {
            isActivated = false;
            player1OnButton = false;
            player2OnButton = false;
            timeRemaining = initialDuration;
            _lastDisplayedTotalSeconds = -1;

            if (sirenLightSource != null) sirenLightSource.enabled = false;
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();

            UpdateTimerDisplay(true);
            UpdateStatusFeedback();
        }

        private void Update()
        {
            if (isActivated)
            {
                if (sirenLightPivot != null)
                {
                    sirenLightPivot.Rotate(0f, sirenRotateSpeed * Time.deltaTime, 0f);
                }

                if (timeRemaining > 0f)
                {
                    timeRemaining -= Time.deltaTime;
                    if (timeRemaining <= 0f)
                    {
                        timeRemaining = 0f;
                        UpdateTimerDisplay(true);
                        TriggerTimerExpired();
                    }
                    else
                    {
                        UpdateTimerDisplay(false);
                    }
                }
            }
        }

        public void SetPlayer1Button(bool pressed)
        {
            player1OnButton = pressed;
            UpdateStatusFeedback();
            CheckActivation();
        }

        public void SetPlayer2Button(bool pressed)
        {
            player2OnButton = pressed;
            UpdateStatusFeedback();
            CheckActivation();
        }

        private void UpdateStatusFeedback()
        {
            if (isActivated)
            {
                if (statusFeedbackText != null) statusFeedbackText.text = "PABRIK AKTIF!";
                return;
            }

            if (player1OnButton && !player2OnButton)
            {
                string msg = "TOMBOL 1 AKTIF! Menunggu Tombol 2...";
                if (statusFeedbackText != null) statusFeedbackText.text = msg;
                Debug.Log($"<color=yellow>[FactoryActivation]</color> {msg}");
            }
            else if (!player1OnButton && player2OnButton)
            {
                string msg = "TOMBOL 2 AKTIF! Menunggu Tombol 1...";
                if (statusFeedbackText != null) statusFeedbackText.text = msg;
                Debug.Log($"<color=yellow>[FactoryActivation]</color> {msg}");
            }
            else if (player1OnButton && player2OnButton)
            {
                string msg = "KEDUA TOMBOL AKTIF! PABRIK DIMULAI!";
                if (statusFeedbackText != null) statusFeedbackText.text = msg;
                Debug.Log($"<color=green>[FactoryActivation]</color> {msg}");
            }
        }

        private void CheckActivation()
        {
            if (isActivated) return;

            if (player1OnButton && player2OnButton)
            {
                ActivateFactory();
            }
            else if (allowSoloAutoAssist && (player1OnButton || player2OnButton))
            {
                // Cek jika hanya 1 controller/pemain di scene
                BasePlayerController[] players = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
                if (players.Length <= 1)
                {
                    ActivateFactory();
                }
            }
        }

        public void ActivateFactory()
        {
            isActivated = true;
            Debug.Log("<color=green>[FactoryActivation]</color> KEDUA TOMBOL TELAH DIINJAK! PABRIK AKTIF & SIRINE MENYALA (TIMER 5 MENIT)!");

            if (sirenLightSource != null)
            {
                sirenLightSource.enabled = true;
            }

            if (audioSource != null && alarmSirenSound != null)
            {
                audioSource.clip = alarmSirenSound;
                audioSource.loop = true;
                audioSource.Play();
            }

            UpdateStatusFeedback();
            OnFactoryActivated?.Invoke();
        }

        private void TriggerTimerExpired()
        {
            Debug.LogError("[FactoryActivation] WAKTU HABIS (5 MENIT)! Game Over & Respawn ke awal pabrik.");
            OnTimerExpired?.Invoke();

            BasePlayerController[] players = Object.FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < players.Length; i++)
            {
                BasePlayerController p = players[i];
                if (p == null) continue;
                int pNum = (p.Type == PlayerType.Olly) ? 2 : 1;
                PlayerRespawnSystem.KillAndRespawn(p.gameObject, pNum);
            }
        }

        private void UpdateTimerDisplay(bool force)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(timeRemaining));
            if (!force && totalSeconds == _lastDisplayedTotalSeconds) return;

            _lastDisplayedTotalSeconds = totalSeconds;
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            string timeString = $"{minutes:00}:{seconds:00}";
            Color displayColor = (timeRemaining <= warningThresholdSeconds) ? Color.red : Color.yellow;

            if (timerDisplay3D != null)
            {
                if (!timerDisplay3D.enabled) timerDisplay3D.enabled = true;
                timerDisplay3D.text = timeString;
                timerDisplay3D.color = displayColor;
            }

            if (legacyTimerDisplay != null)
            {
                legacyTimerDisplay.text = timeString;
                legacyTimerDisplay.color = displayColor;
            }

            if (_legacyTextMesh != null && _legacyTextMesh != legacyTimerDisplay)
            {
                _legacyTextMesh.text = timeString;
                _legacyTextMesh.color = displayColor;
            }
        }
    }
}
