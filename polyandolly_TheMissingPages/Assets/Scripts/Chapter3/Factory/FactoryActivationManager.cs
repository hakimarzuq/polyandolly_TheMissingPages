using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using Chapter1.Common;

namespace Chapter3.Factory
{
    /// <summary>
    /// Pengelola aktivasi pabrik di awal Chapter 3.
    /// - Memerlukan kedua pemain menginjak tombol tekanan bersamaan.
    /// - Mengaktifkan lampu sirine berputar dan countdown timer 5 menit (300 detik).
    /// - Memanggil derek (Crane) untuk menurunkan jaring-jaring geometri.
    /// </summary>
    public class FactoryActivationManager : MonoBehaviour
    {
        [Header("Activation Status")]
        [SerializeField] private bool player1OnButton = false;
        [SerializeField] private bool player2OnButton = false;
        [SerializeField] private bool isActivated = false;

        [Header("Hazard Siren & Audio")]
        [SerializeField] private Transform sirenLightPivot;
        [SerializeField] private Light sirenLightSource;
        [SerializeField] private float sirenRotateSpeed = 360f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip alarmSirenSound;
        [SerializeField] private AudioClip buttonClickSound;

        [Header("5-Minute Countdown Timer")]
        [SerializeField] private float timeRemaining = 300f; // 5 Menit
        [SerializeField] private TextMesh timerDisplay3D;

        [Header("Events")]
        public UnityEvent OnFactoryActivated;
        public UnityEvent OnTimerExpired;

        public bool IsActivated => isActivated;
        public float TimeRemaining => timeRemaining;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            UpdateTimerDisplay();
        }

        private void Update()
        {
            if (isActivated)
            {
                // Putar lampu sirine bahaya
                if (sirenLightPivot != null)
                {
                    sirenLightPivot.Rotate(0f, sirenRotateSpeed * Time.deltaTime, 0f);
                }

                // Hitung mundur timer
                if (timeRemaining > 0f)
                {
                    timeRemaining -= Time.deltaTime;
                    UpdateTimerDisplay();

                    if (timeRemaining <= 0f)
                    {
                        timeRemaining = 0f;
                        UpdateTimerDisplay();
                        TriggerTimerExpired();
                    }
                }
            }
        }

        public void SetPlayer1Button(bool pressed)
        {
            player1OnButton = pressed;
            CheckActivation();
        }

        public void SetPlayer2Button(bool pressed)
        {
            player2OnButton = pressed;
            CheckActivation();
        }

        private void CheckActivation()
        {
            if (isActivated) return;

            if (player1OnButton && player2OnButton)
            {
                ActivateFactory();
            }
        }

        private void ActivateFactory()
        {
            isActivated = true;
            Debug.Log("[FactoryActivation] KEDUA TOMBOL TELAH DIINJAK! PABRIK AKTIF & SIRINE MENYALA (TIMER 5 MENIT)!");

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

            OnFactoryActivated?.Invoke();
        }

        private void TriggerTimerExpired()
        {
            Debug.LogError("[FactoryActivation] WAKTU HABIS (5 MENIT)! Game Over & Respawn ke awal pabrik.");
            OnTimerExpired?.Invoke();

            var players = GameObject.FindGameObjectsWithTag("Player");
            foreach (var p in players)
            {
                int pNum = p.name.Contains("2") ? 2 : 1;
                PlayerRespawnSystem.KillAndRespawn(p, pNum);
            }
        }

        private void UpdateTimerDisplay()
        {
            if (timerDisplay3D != null)
            {
                int minutes = Mathf.FloorToInt(timeRemaining / 60f);
                int seconds = Mathf.FloorToInt(timeRemaining % 60f);
                timerDisplay3D.text = string.Format("{0:00}:{1:00}", minutes, seconds);
                timerDisplay3D.color = (timeRemaining <= 60f) ? Color.red : Color.yellow;
            }
        }
    }
}
