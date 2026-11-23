using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using PolyAndOlly.Cameras;
using PolyAndOlly.Player;
using Chapter1.Common;
using Chapter4.AreaPerimeter;

namespace Chapter5.Ending
{
    /// <summary>
    /// Pengendali Cutscene Tamat & Layar Kemenangan Grand Finale (Ending Manager) pada Pulau 3 Bukit Kincir Angin.
    /// Dipicu saat pemain menekan Interact pada Kertas Ajaib (The Missing Pages) sesudah disedot Mesin Vacuum.
    /// Memutar cutscene sinematik penyatuan halaman ke Buku Cerita Raksasa lalu menampilkan layar tamat.
    /// </summary>
    public class VictoryEndingManager : MonoBehaviour
    {
        [Header("Storybook & Victory Visuals")]
        [SerializeField] private GameObject giantStorybookObj;
        [SerializeField] private Transform mergedPageVisual;
        [SerializeField] private ParticleSystem victoryFireworksParticles;
        [SerializeField] private Light victorySpotlight;

        [Header("Cinematic Ending Cutscene")]
        [SerializeField] private bool playCinematicCutscene = true;
        [SerializeField] private Transform cutsceneCameraAnchor;
        [SerializeField] private Transform cutsceneLookTarget;
        [SerializeField] private float cutsceneDuration = 3.1f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip grandFanfareMusic;

        [Header("Editable Ending & Cutscene Texts (Inspector)")]
        [TextArea(2, 3)]
        [SerializeField] private string cutsceneCaptionBeat1 =
            "Kertas Ajaib terakhir melayang kembali menuju Buku Cerita The Missing Pages...";
        [TextArea(2, 3)]
        [SerializeField] private string cutsceneCaptionBeat2 =
            "Halaman terakhir menyatu! Seluruh kisah Poly & Olly kini utuh kembali!";
        [SerializeField] private string victoryWindowTitle =
            "POLY & OLLY — THE MISSING PAGES (TAMAT)";
        [SerializeField] private string victoryHeadline =
            "SELAMAT! KERTAS AJAIB TERAKHIR TELAH MENYATU KEMBALI!";
        [TextArea(4, 7)]
        [SerializeField] private string victoryRecapBody =
            "• Chapter 1: Jembatan Kaca & Pengenalan Bangun Datar\n" +
            "• Chapter 2: Wahana Kapsul & Sifat-Sifat Bangun Datar\n" +
            "• Chapter 3: Jaring-Jaring Bangun Ruang & Pabrik Konstruksi\n" +
            "• Chapter 4: Keliling dan Luas Kebun, Sumur, & Kolam Ikan Desa\n" +
            "• Chapter 5: Luas Permukaan & Volume + Klimaks Vacuum Co-op Pohon Raksasa";
        [TextArea(2, 4)]
        [SerializeField] private string victoryClosingBox =
            "Buku The Missing Pages kini telah utuh kembali berkat kerja sama\nPoly dan Olly menghitung bangun ruang & mengoperasikan Mesin Vacuum!";
        [SerializeField] private string btnReplayFromChapter1 = "Main Lagi dari Chapter 1";
        [SerializeField] private string btnReplayChapter5 = "Ulangi Chapter 5";
        [SerializeField] private string btnBackToMainMenu = "Kembali ke Menu Utama";

        private bool _isGameCompleted = false;
        private bool _isCutscenePlaying = false;
        private bool _showVictoryPanel = false;
        private float _endingTimer = 0f;
        private string _cutsceneCaption = "";

        public bool IsGameCompleted => _isGameCompleted;
        public bool IsCutscenePlaying => _isCutscenePlaying;
        public bool IsVictoryPanelVisible => _showVictoryPanel;
        public GameObject GiantStorybookObj => giantStorybookObj;
        public Transform MergedPageVisual => mergedPageVisual;
        public Light VictorySpotlight => victorySpotlight;
        public Transform CutsceneCameraAnchor => cutsceneCameraAnchor;
        public event Action OnEndingTriggered;

        public void ApplyEditModeStagePreview(bool visible)
        {
            if (giantStorybookObj != null) giantStorybookObj.SetActive(visible);
            if (mergedPageVisual != null) mergedPageVisual.gameObject.SetActive(visible);
            if (victorySpotlight != null) victorySpotlight.enabled = visible;
        }

        public void ConfigureReferences(
            GameObject storybookObj,
            Transform mergedPage = null,
            Light spotlight = null,
            ParticleSystem fireworks = null)
        {
            giantStorybookObj = storybookObj;
            mergedPageVisual = mergedPage;
            victorySpotlight = spotlight;
            victoryFireworksParticles = fireworks;
        }

        public void ConfigureCinematicCutscene(Transform camAnchor, Transform lookTarget, bool enableCutscene = true, float duration = 3.1f)
        {
            cutsceneCameraAnchor = camAnchor;
            cutsceneLookTarget = lookTarget;
            playCinematicCutscene = enableCutscene;
            cutsceneDuration = Mathf.Max(1.0f, duration);
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            // Safeguard Play Mode: meskipun Buku Raksasa dibiarkan tampil di Edit Mode untuk dirapikan,
            // Play Mode selalu menyembunyikannya hingga pemain mengambil Kertas Ajaib!
            if (giantStorybookObj != null) giantStorybookObj.SetActive(false);
            if (mergedPageVisual != null) mergedPageVisual.gameObject.SetActive(false);
            if (victorySpotlight != null) victorySpotlight.enabled = false;
        }

        public void TriggerVictory()
        {
            if (_isGameCompleted) return;
            _isGameCompleted = true;

            Debug.Log("[VictoryEndingManager] SELURUH PETUALANGAN SELESAI! MEMULAI CUTSCENE THE MISSING PAGES UTUH!");

            if (audioSource != null)
            {
                AudioClip clip = grandFanfareMusic != null ? grandFanfareMusic : Chapter4AudioSynth.GetPhaseCompleteClip();
                if (clip != null) audioSource.PlayOneShot(clip, 0.92f);
            }

            OnEndingTriggered?.Invoke();

            if (playCinematicCutscene && giantStorybookObj != null)
            {
                StartCoroutine(PlayEndingCutsceneRoutine());
            }
            else
            {
                if (giantStorybookObj != null) giantStorybookObj.SetActive(true);
                if (mergedPageVisual != null)
                {
                    mergedPageVisual.gameObject.SetActive(true);
                    StartCoroutine(AnimatePageMergeRoutine(1.0f));
                }
                if (victorySpotlight != null) victorySpotlight.enabled = true;
                if (victoryFireworksParticles != null) victoryFireworksParticles.Play();
                _showVictoryPanel = true;
            }
        }

        private IEnumerator PlayEndingCutsceneRoutine()
        {
            _isCutscenePlaying = true;
            _showVictoryPanel = false;
            _cutsceneCaption = string.IsNullOrEmpty(cutsceneCaptionBeat1)
                ? "Kertas Ajaib terakhir melayang kembali menuju Buku Cerita The Missing Pages..."
                : cutsceneCaptionBeat1;

            // 1. Kunci gerak pemain & arahkan seluruh kamera ke panggung Buku Cerita Raksasa
            var players = FindObjectsByType<BasePlayerController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] == null) continue;
                players[i].IsMovementLocked = true;
                players[i].SetInputActive(false);
                players[i].SetMoveInput(Vector2.zero);
                players[i].SetSprintInput(false);
                Rigidbody rb = players[i].GetComponent<Rigidbody>();
                if (rb != null && !rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }

            var cameras = FindObjectsByType<CameraController>(FindObjectsInactive.Exclude);
            Transform lookTarget = cutsceneLookTarget != null ? cutsceneLookTarget : giantStorybookObj.transform;
            Vector3 fallbackCamPos = lookTarget.position + new Vector3(-5.2f, 2.2f, -5.8f);
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] == null) continue;
                if (cutsceneCameraAnchor != null)
                    cameras[i].SetExternalCameraOverride(cutsceneCameraAnchor, lookTarget, 3.6f);
                else
                    cameras[i].SetExternalCameraOverrideWorld(fallbackCamPos, lookTarget.position, 3.6f);
                cameras[i].AddShakeTrauma(0.22f);
            }

            // 2. Beat 1: Munculkan & naikkan Buku Cerita Raksasa bersinar
            giantStorybookObj.SetActive(true);
            Vector3 bookTargetPos = giantStorybookObj.transform.localPosition;
            Vector3 bookStartPos = bookTargetPos - Vector3.up * 1.6f;
            Vector3 bookTargetScale = giantStorybookObj.transform.localScale;
            giantStorybookObj.transform.localPosition = bookStartPos;
            giantStorybookObj.transform.localScale = bookTargetScale * 0.15f;

            if (victorySpotlight != null) victorySpotlight.enabled = true;
            if (victoryFireworksParticles != null) victoryFireworksParticles.Play();

            float beat1 = 1.05f;
            float t1 = 0f;
            while (t1 < beat1)
            {
                t1 += Time.deltaTime;
                float u = Mathf.Clamp01(t1 / beat1);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                giantStorybookObj.transform.localPosition = Vector3.Lerp(bookStartPos, bookTargetPos, ease);
                giantStorybookObj.transform.localScale = Vector3.Lerp(bookTargetScale * 0.15f, bookTargetScale, ease);
                yield return null;
            }
            giantStorybookObj.transform.localPosition = bookTargetPos;
            giantStorybookObj.transform.localScale = bookTargetScale;

            // 3. Beat 2: Halaman Kertas Ajaib berputar & menyatu ke dalam Buku Cerita!
            _cutsceneCaption = string.IsNullOrEmpty(cutsceneCaptionBeat2)
                ? "Halaman terakhir menyatu! Seluruh kisah Poly & Olly kini utuh kembali!"
                : cutsceneCaptionBeat2;
            if (mergedPageVisual != null)
            {
                mergedPageVisual.gameObject.SetActive(true);
                yield return StartCoroutine(AnimatePageMergeRoutine(1.35f));
            }
            else
            {
                yield return new WaitForSeconds(1.1f);
            }

            // Kilau puncak penyatuan halaman
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null) cameras[i].AddShakeTrauma(0.32f);
            }
            if (victoryFireworksParticles != null) victoryFireworksParticles.Play();
            if (audioSource != null)
            {
                AudioClip chime = Chapter4AudioSynth.GetChalkSuccessClip();
                if (chime != null) audioSource.PlayOneShot(chime, 0.9f);
            }

            float remain = Mathf.Max(0.55f, cutsceneDuration - 2.4f);
            float t3 = 0f;
            while (t3 < remain)
            {
                t3 += Time.deltaTime;
                giantStorybookObj.transform.Rotate(0f, 18f * Time.deltaTime, 0f, Space.Self);
                yield return null;
            }

            _isCutscenePlaying = false;
            _showVictoryPanel = true;
            Debug.Log("[VictoryEndingManager] Cutscene Tamat selesai — Menampilkan Layar Kemenangan!");
        }

        private IEnumerator AnimatePageMergeRoutine(float duration)
        {
            if (mergedPageVisual == null) yield break;
            Vector3 targetLocalPos = mergedPageVisual.localPosition;
            Vector3 startLocalPos = targetLocalPos + new Vector3(0f, 2.6f, -1.2f);
            Quaternion targetRot = mergedPageVisual.localRotation;
            Quaternion startRot = targetRot * Quaternion.Euler(-42f, 220f, 20f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = t * t * (3f - 2f * t);
                Vector3 arc = Vector3.Lerp(startLocalPos, targetLocalPos, s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * 0.65f);
                mergedPageVisual.localPosition = arc;
                mergedPageVisual.localRotation = Quaternion.Slerp(startRot, targetRot, s);
                yield return null;
            }
            mergedPageVisual.localPosition = targetLocalPos;
            mergedPageVisual.localRotation = targetRot;
        }

        private void Update()
        {
            if (_isGameCompleted)
            {
                _endingTimer += Time.deltaTime;
                if (_showVictoryPanel && giantStorybookObj != null && giantStorybookObj.activeSelf)
                {
                    giantStorybookObj.transform.Rotate(0f, 12f * Time.deltaTime, 0f, Space.Self);
                }
            }
        }

        private void OnGUI()
        {
            if (!_isGameCompleted) return;

            if (_isCutscenePlaying && !_showVictoryPanel)
            {
                // Letterbox sinematik lembut & subtitle narasi ending
                float barH = 54f;
                GUI.color = new Color(0.05f, 0.06f, 0.10f, 0.88f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, barH), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, Screen.height - barH - 28f, Screen.width, barH + 28f), Texture2D.whiteTexture);

                GUI.color = new Color(1f, 0.92f, 0.48f, 1f);
                GUIStyle capStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 18,
                    fontStyle = FontStyle.Bold
                };
                GUI.Label(new Rect(24f, Screen.height - barH - 22f, Screen.width - 48f, 44f), _cutsceneCaption, capStyle);
                GUI.color = Color.white;
                return;
            }

            if (!_showVictoryPanel) return;

            float w = 590f;
            float h = 445f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), "");
            GUI.Box(new Rect(x + 6f, y + 6f, w - 12f, h - 12f), string.IsNullOrEmpty(victoryWindowTitle) ? "POLY & OLLY — THE MISSING PAGES (TAMAT)" : victoryWindowTitle);

            GUI.color = new Color(1f, 0.9f, 0.35f);
            GUI.Label(new Rect(x + 28f, y + 52f, w - 56f, 34f), string.IsNullOrEmpty(victoryHeadline) ? "SELAMAT! KERTAS AJAIB TERAKHIR TELAH MENYATU KEMBALI!" : victoryHeadline, GUI.skin.box);
            GUI.color = Color.white;

            string recap = string.IsNullOrEmpty(victoryRecapBody)
                ? "• Chapter 1: Jembatan Kaca & Pengenalan Bangun Datar\n" +
                  "• Chapter 2: Wahana Kapsul & Sifat-Sifat Bangun Datar\n" +
                  "• Chapter 3: Jaring-Jaring Bangun Ruang & Pabrik Konstruksi\n" +
                  "• Chapter 4: Keliling dan Luas Kebun, Sumur, & Kolam Ikan Desa\n" +
                  "• Chapter 5: Luas Permukaan & Volume + Klimaks Vacuum Co-op Pohon Raksasa"
                : victoryRecapBody;

            GUI.Label(new Rect(x + 28f, y + 96f, w - 56f, 114f), recap);

            GUI.color = new Color(0.55f, 0.95f, 1f);
            GUI.Label(
                new Rect(x + 28f, y + 218f, w - 56f, 52f),
                string.IsNullOrEmpty(victoryClosingBox)
                    ? "Buku The Missing Pages kini telah utuh kembali berkat kerja sama\nPoly dan Olly menghitung bangun ruang & mengoperasikan Mesin Vacuum!"
                    : victoryClosingBox,
                GUI.skin.box);
            GUI.color = Color.white;

            GUI.color = new Color(0.45f, 0.95f, 0.55f);
            if (GUI.Button(new Rect(x + 75f, y + 286f, w - 150f, 42f), string.IsNullOrEmpty(btnReplayFromChapter1) ? "Main Lagi dari Chapter 1" : btnReplayFromChapter1))
            {
                SceneManager.LoadScene(SceneTransitionTrigger.ResolveNextSceneName("SC_Chapter1-Revisi"));
            }

            GUI.color = Color.white;
            if (GUI.Button(new Rect(x + 115f, y + 338f, w - 230f, 34f), string.IsNullOrEmpty(btnReplayChapter5) ? "Ulangi Chapter 5" : btnReplayChapter5))
            {
                SceneManager.LoadScene(SceneTransitionTrigger.ResolveNextSceneName("SC_Chapter5-Revisi"));
            }

            if (GUI.Button(new Rect(x + 115f, y + 380f, w - 230f, 32f), string.IsNullOrEmpty(btnBackToMainMenu) ? "Kembali ke Menu Utama" : btnBackToMainMenu))
            {
                SceneManager.LoadScene("SC_MainMenu");
            }
        }
    }
}
