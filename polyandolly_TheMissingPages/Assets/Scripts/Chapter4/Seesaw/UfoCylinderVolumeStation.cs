using System;
using System.Collections;
using UnityEngine;

namespace Chapter4.Seesaw
{
    /// <summary>
    /// Stasiun Volume Tabung di platform observasi atas.
    /// Player 1 yang terlempar ke platform atas dapat mengamati tabung plasma energi alien,
    /// menghitung volumenya (V = π × r² × t = 3.14 × 4 × 5 = 62.8 m³ / 63 m³),
    /// dan memasukkannya ke konsol untuk membuka gerbang rintangan palu berputar.
    /// </summary>
    public class UfoCylinderVolumeStation : MonoBehaviour
    {
        [Header("Cylinder Parameters")]
        [SerializeField] private float radius = 2f;
        [SerializeField] private float height = 5f;
        [SerializeField] private float correctVolume = 62.8f;

        [Header("Visual & Feedback")]
        [SerializeField] private TextMesh screenInfoText;
        [SerializeField] private TextMesh screenStatusText;
        [SerializeField] private Light stationLight;
        [SerializeField] private GameObject exitGateToOpen;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip successChime;
        [SerializeField] private AudioClip errorBuzzer;

        private float _enteredVolume = 50f;
        private bool _isSolved = false;
        private bool _isPlayerNear = false;

        public bool IsSolved => _isSolved;
        public event Action OnCylinderSolved;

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
                _isPlayerNear = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                _isPlayerNear = false;
            }
        }

        public void AdjustEnteredVolume(float delta)
        {
            if (_isSolved) return;
            _enteredVolume = Mathf.Clamp(_enteredVolume + delta, 10f, 150f);
            UpdateDisplay();
        }

        public void SubmitVolume()
        {
            if (_isSolved) return;

            // Toleransi +- 1.0 m3
            if (Mathf.Abs(_enteredVolume - correctVolume) <= 1.0f || Mathf.Abs(_enteredVolume - 63f) <= 0.5f)
            {
                _isSolved = true;
                if (screenStatusText != null) screenStatusText.text = "STATUS: VOL TEPAT! GERBANG DIBUKA";
                if (stationLight != null) stationLight.color = Color.green;

                if (audioSource != null && successChime != null)
                {
                    audioSource.PlayOneShot(successChime);
                }

                if (exitGateToOpen != null)
                {
                    exitGateToOpen.SetActive(false); // Buka gerbang rintangan palu
                }

                Debug.Log("[UfoCylinderVolume] Volume Tabung BENAR (62.8 m³)! Gerbang dibuka.");
                OnCylinderSolved?.Invoke();
            }
            else
            {
                StartCoroutine(ErrorFlashRoutine());
            }
        }

        private IEnumerator ErrorFlashRoutine()
        {
            if (screenStatusText != null) screenStatusText.text = "STATUS: SALAH! CEK RUMUS TABUNG";
            if (stationLight != null) stationLight.color = Color.red;

            if (audioSource != null && errorBuzzer != null)
            {
                audioSource.PlayOneShot(errorBuzzer);
            }

            yield return new WaitForSeconds(1.5f);
            if (!_isSolved)
            {
                UpdateDisplay();
            }
        }

        private void UpdateDisplay()
        {
            if (screenInfoText != null)
            {
                screenInfoText.text = $"TABUNG: r = {radius}m, t = {height}m\nRumus: V = π × r² × t";
            }
            if (screenStatusText != null && !_isSolved)
            {
                screenStatusText.text = $"INPUT: {_enteredVolume:F1} m³";
            }
            if (stationLight != null && !_isSolved)
            {
                stationLight.color = Color.cyan;
            }
        }

        private void OnGUI()
        {
            if (!_isPlayerNear || _isSolved) return;

            float w = 320;
            float h = 220;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height - h - 30;

            GUI.Box(new Rect(x, y, w, h), "=== KALKULATOR VOLUME TABUNG PLASMA ===");
            GUI.Label(new Rect(x + 20, y + 30, w - 40, 40), $"Dimensi: Jari-jari r = {radius} m, Tinggi t = {height} m\nRumus: V = π × r² × t (π ≈ 3.14)");

            GUI.Label(new Rect(x + 20, y + 75, 100, 30), "Nilai Volume:");
            if (GUI.Button(new Rect(x + 120, y + 75, 35, 30), "-5")) AdjustEnteredVolume(-5f);
            if (GUI.Button(new Rect(x + 160, y + 75, 30, 30), "-1")) AdjustEnteredVolume(-1f);
            GUI.Label(new Rect(x + 195, y + 75, 55, 30), $"{_enteredVolume:F1} m³", GUI.skin.box);
            if (GUI.Button(new Rect(x + 255, y + 75, 30, 30), "+1")) AdjustEnteredVolume(1f);
            if (GUI.Button(new Rect(x + 290, y + 75, 35, 30), "+5")) AdjustEnteredVolume(5f);

            GUI.color = Color.green;
            if (GUI.Button(new Rect(x + 30, y + 125, w - 60, 40), ">> BUKA GERBANG PENELITIAN <<"))
            {
                SubmitVolume();
            }
            GUI.color = Color.white;

            GUI.Label(new Rect(x + 20, y + 175, w - 40, 30), "Hitung volume dan tekan Buka Gerbang.");
        }
    }
}
