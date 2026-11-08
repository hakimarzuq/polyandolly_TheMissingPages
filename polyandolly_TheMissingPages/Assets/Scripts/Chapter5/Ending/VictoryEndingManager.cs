using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Chapter1.Common;

namespace Chapter5.Ending
{
    /// <summary>
    /// Pengendali Layar Kemenangan & Grand Finale Game (Ending Manager).
    /// Dipicu saat The Missing Pages diambil oleh pemain.
    /// Membuka Buku Cerita Besar, menampilkan rekapan petualangan Chapter 1 - 5,
    /// dan menampilkan layar "THE END - GAME COMPLETE".
    /// </summary>
    public class VictoryEndingManager : MonoBehaviour
    {
        [Header("Storybook & Victory Visuals")]
        [SerializeField] private GameObject giantStorybookObj;
        [SerializeField] private ParticleSystem victoryFireworksParticles;
        [SerializeField] private Light victorySpotlight;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip grandFanfareMusic;

        private bool _isGameCompleted = false;
        private float _endingTimer = 0f;

        public bool IsGameCompleted => _isGameCompleted;
        public event Action OnEndingTriggered;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (giantStorybookObj != null) giantStorybookObj.SetActive(false);
            if (victorySpotlight != null) victorySpotlight.enabled = false;
        }

        public void TriggerVictory()
        {
            if (_isGameCompleted) return;
            _isGameCompleted = true;

            Debug.Log("[VictoryEndingManager] SELURUH PETUALANGAN SELESAI! THE MISSING PAGES UTUH!");

            if (giantStorybookObj != null) giantStorybookObj.SetActive(true);
            if (victorySpotlight != null) victorySpotlight.enabled = true;
            if (victoryFireworksParticles != null) victoryFireworksParticles.Play();

            if (audioSource != null && grandFanfareMusic != null)
            {
                audioSource.clip = grandFanfareMusic;
                audioSource.loop = false;
                audioSource.Play();
            }

            OnEndingTriggered?.Invoke();
        }

        private void Update()
        {
            if (_isGameCompleted)
            {
                _endingTimer += Time.deltaTime;
            }
        }

        private void OnGUI()
        {
            if (!_isGameCompleted) return;

            // Layar Kemenangan Penuh
            float w = 550;
            float h = 420;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "");
            GUI.Box(new Rect(x + 5, y + 5, w - 10, h - 10), "★ ★ ★  P O L Y  &  D O L L Y  ★ ★ ★\n- THE MISSING PAGES -");

            GUI.color = Color.yellow;
            GUI.Label(new Rect(x + 30, y + 55, w - 60, 30), "SELAMAT! BUKU CERITA KINI TELAH LENGKAP SEMPURNA!", GUI.skin.box);
            GUI.color = Color.white;

            // Rekap Perjalanan 5 Chapter
            string recap = 
                "✓ Chapter 1: Menyeberangi Sungai & Membangun Tanjakan Tebing\n" +
                "✓ Chapter 2: Tunggang Babi, Boss Orang-orangan Sawah & Ketapel\n" +
                "✓ Chapter 3: Melipat Jaring Geometri, Kereta Kapsul & Kolam Cat\n" +
                "✓ Chapter 4: Reaktor Laser UFO, Ayunan, Baterai & Meriam 3D\n" +
                "✓ Chapter 5: Roket Bulan, Cermin Laser & UFO Kalah Telak!";

            GUI.Label(new Rect(x + 30, y + 95, w - 60, 100), recap);

            GUI.color = Color.cyan;
            GUI.Label(new Rect(x + 30, y + 210, w - 60, 45), 
                "Terima kasih telah berpetualang dan bekerja sama\n" +
                "menyelesaikan seluruh teka-teki bangun datar dan bangun ruang!", GUI.skin.box);
            GUI.color = Color.white;

            // Tombol Main Lagi
            GUI.color = Color.green;
            if (GUI.Button(new Rect(x + 80, y + 280, w - 160, 45), ">> MAIN LAGI DARI CHAPTER 1 <<"))
            {
                SceneManager.LoadScene(SceneTransitionTrigger.ResolveNextSceneName("SC_Chapter1"));
            }

            GUI.color = Color.white;
            if (GUI.Button(new Rect(x + 120, y + 335, w - 240, 35), "Ulangi Chapter 5 (Bulan)"))
            {
                SceneManager.LoadScene(SceneTransitionTrigger.ResolveNextSceneName("SC_Chapter5"));
            }
        }
    }
}
