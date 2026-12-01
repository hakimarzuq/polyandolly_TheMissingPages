using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using PolyAndOlly.Audio;
using PolyAndOlly.Cameras;
using PolyAndOlly.Player;
using PolyAndOlly.UI;
using PolyAndOlly.VFX;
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

        // Tearaway uGUI Ending & Victory Canvas
        private Canvas _victoryCanvas;
        private GameObject _cutsceneOverlay;
        private TMP_Text _cutsceneCaptionText;
        private GameObject _victoryOverlay;
        private MenuNavigator _victoryNavigator;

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
            Vector3 fwPos = giantStorybookObj != null ? giantStorybookObj.transform.position + Vector3.up * 2f : Vector3.up * 2f;
            VFXManager.Play(VFXId.VictoryFireworks, fwPos, Vector3.up, 1.5f);
            AudioManager.Library?.vfxConfettiPopper?.PlayAt(fwPos, 0.95f);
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
            Vector3 fwPos = giantStorybookObj != null ? giantStorybookObj.transform.position + Vector3.up * 2f : Vector3.up * 2f;
            VFXManager.Play(VFXId.VictoryFireworks, fwPos, Vector3.up, 1.5f);
            AudioManager.Library?.vfxConfettiPopper?.PlayAt(fwPos, 0.95f);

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
            fwPos = giantStorybookObj != null ? giantStorybookObj.transform.position + Vector3.up * 2f : Vector3.up * 2f;
            VFXManager.Play(VFXId.VictoryFireworks, fwPos, Vector3.up, 1.5f);
            AudioManager.Library?.vfxConfettiPopper?.PlayAt(fwPos, 0.95f);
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

                SyncTearawayVictoryUI();
            }
        }

        private void SyncTearawayVictoryUI()
        {
            EnsureTearawayVictoryCanvas();
            if (_victoryCanvas == null) return;

            bool showCutscene = _isCutscenePlaying && !_showVictoryPanel;
            if (_cutsceneOverlay != null)
            {
                if (_cutsceneOverlay.activeSelf != showCutscene) _cutsceneOverlay.SetActive(showCutscene);
                if (showCutscene && _cutsceneCaptionText != null) _cutsceneCaptionText.text = _cutsceneCaption;
            }

            if (_victoryOverlay != null)
            {
                if (_victoryOverlay.activeSelf != _showVictoryPanel)
                {
                    _victoryOverlay.SetActive(_showVictoryPanel);
                    if (_showVictoryPanel)
                    {
                        Cursor.lockState = CursorLockMode.None;
                        Cursor.visible = true;
                        if (_victoryNavigator != null) _victoryNavigator.SelectFirstValidButton(0);
                    }
                }
            }
        }

        public void ShowVictoryPreviewImmediate()
        {
            _isGameCompleted = true;
            _isCutscenePlaying = false;
            _showVictoryPanel = true;
            SyncTearawayVictoryUI();
        }

        private void EnsureTearawayVictoryCanvas()
        {
            if (_victoryCanvas != null) return;

            GameObject canvasGo = new GameObject("TearawayVictoryCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            _victoryCanvas = canvasGo.AddComponent<Canvas>();
            _victoryCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _victoryCanvas.sortingOrder = 150;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Sprite spHeaderRibbon = TearawayHudThemeHelper.LoadSprite("Victory/victory_header_ribbon");
            Sprite spCardBg = TearawayHudThemeHelper.LoadSprite("Victory/victory_card_bg");
            Sprite spBtnGreen = TearawayHudThemeHelper.LoadSprite("Victory/victory_btn_green");
            Sprite spBtnBlue = TearawayHudThemeHelper.LoadSprite("Victory/victory_btn_blue");
            Sprite spBtnRed = TearawayHudThemeHelper.LoadSprite("Victory/victory_btn_red");
            Sprite spSubRibbon = TearawayHudThemeHelper.LoadSprite("Victory/victory_subtitle_ribbon");

            // 1. Cutscene Subtitle Overlay (during cinematic book assembly)
            _cutsceneOverlay = new GameObject("CutsceneSubtitleOverlay", typeof(RectTransform));
            _cutsceneOverlay.transform.SetParent(canvasGo.transform, false);
            SetStretch(_cutsceneOverlay.GetComponent<RectTransform>());

            GameObject subRibbonObj = new GameObject("SubtitleRibbon", typeof(RectTransform));
            subRibbonObj.transform.SetParent(_cutsceneOverlay.transform, false);
            SetCenter(subRibbonObj.GetComponent<RectTransform>(), 0f, -430f, 1420f, 134f);
            Image subRibbonImg = subRibbonObj.AddComponent<Image>();
            if (spSubRibbon != null) { subRibbonImg.sprite = spSubRibbon; subRibbonImg.color = Color.white; subRibbonImg.preserveAspect = true; }
            else subRibbonImg.color = new Color(0.14f, 0.10f, 0.07f, 0.92f);

            _cutsceneCaptionText = CreateTmp("CutsceneCaptionText", subRibbonObj.transform, 24f, FontStyles.Bold, TearawayHudThemeHelper.PaperCream, TextAlignmentOptions.Center);
            SetStretch(_cutsceneCaptionText.GetComponent<RectTransform>(), 48f, 16f);
            _cutsceneOverlay.SetActive(false);

            // 2. Tearaway Grand Victory Celebration Screen (11_Ch5_Victory_Ending_Screen)
            _victoryOverlay = new GameObject("VictoryCelebrationOverlay", typeof(RectTransform));
            _victoryOverlay.transform.SetParent(canvasGo.transform, false);
            SetStretch(_victoryOverlay.GetComponent<RectTransform>());
            Image scrim = _victoryOverlay.AddComponent<Image>();
            scrim.color = new Color(0.08f, 0.05f, 0.03f, 0.68f);

            // Top Celebration Ribbon
            GameObject headerObj = new GameObject("VictoryHeaderRibbon", typeof(RectTransform));
            headerObj.transform.SetParent(_victoryOverlay.transform, false);
            SetCenter(headerObj.GetComponent<RectTransform>(), 0f, 434f, 1340f, 128f);
            Image headerImg = headerObj.AddComponent<Image>();
            if (spHeaderRibbon != null) { headerImg.sprite = spHeaderRibbon; headerImg.color = Color.white; headerImg.preserveAspect = true; }
            else headerImg.color = TearawayHudThemeHelper.CrimsonRibbon;

            TMP_Text headerTxt = CreateTmp("HeaderTitle", headerObj.transform, 33f, FontStyles.Bold, TearawayHudThemeHelper.PaperCream, TextAlignmentOptions.Center);
            SetStretch(headerTxt.GetComponent<RectTransform>(), 40f, 12f);
            headerTxt.text = string.IsNullOrEmpty(victoryWindowTitle) ? "POLY & OLLY — THE MISSING PAGES (TAMAT)" : victoryWindowTitle;

            // Center Storybook Card (1554x778)
            GameObject cardObj = new GameObject("VictoryCard", typeof(RectTransform));
            cardObj.transform.SetParent(_victoryOverlay.transform, false);
            SetCenter(cardObj.GetComponent<RectTransform>(), 0f, -38f, 1520f, 760f);
            Image cardImg = cardObj.AddComponent<Image>();
            if (spCardBg != null) { cardImg.sprite = spCardBg; cardImg.color = Color.white; cardImg.preserveAspect = true; }
            else cardImg.color = TearawayHudThemeHelper.PaperCream;

            // Left Blue Torn Card Header & 5 Chapter Recap Rows
            TMP_Text recapHead = CreateTmp("RecapHeader", cardObj.transform, 19f, FontStyles.Bold, TearawayHudThemeHelper.PaperCream, TextAlignmentOptions.Center);
            SetCenter(recapHead.GetComponent<RectTransform>(), -260f, 198f, 320f, 40f);
            recapHead.text = "REKAP PETUALANGAN";

            string[] chapterLines = string.IsNullOrEmpty(victoryRecapBody)
                ? new[]
                {
                    "Jembatan Kaca & Pengenalan Bangun Datar",
                    "Wahana Kapsul & Sifat-Sifat Bangun Datar",
                    "Jaring-Jaring Bangun Ruang & Pabrik Konstruksi",
                    "Keliling dan Luas Kebun, Sumur, & Kolam Desa",
                    "Luas Permukaan, Volume & Klimaks Vacuum Co-op"
                }
                : victoryRecapBody.Split('\n');

            float[] rowYs = { 130f, 65f, 0f, -65f, -130f };
            for (int i = 0; i < 5; i++)
            {
                string badgeTxt = $"Ch {i + 1}";
                TMP_Text chBadge = CreateTmp($"ChBadge_{i + 1}", cardObj.transform, 17f, FontStyles.Bold, TearawayHudThemeHelper.InkSepia, TextAlignmentOptions.Center);
                SetCenter(chBadge.GetComponent<RectTransform>(), -574f, rowYs[i], 122f, 42f);
                chBadge.text = badgeTxt;

                string desc = i < chapterLines.Length ? chapterLines[i].Replace("•", "").Trim() : "";
                if (desc.StartsWith($"Chapter {i + 1}:", StringComparison.OrdinalIgnoreCase))
                    desc = desc.Substring($"Chapter {i + 1}:".Length).Trim();

                TMP_Text chDesc = CreateTmp($"ChDesc_{i + 1}", cardObj.transform, 18.5f, FontStyles.Bold, TearawayHudThemeHelper.InkSepia, TextAlignmentOptions.Left);
                SetCenter(chDesc.GetComponent<RectTransform>(), -182f, rowYs[i], 620f, 44f);
                chDesc.text = desc;
            }

            // Right Yellow Torn Card Header & Closing Message
            TMP_Text closeHead = CreateTmp("ClosingHeader", cardObj.transform, 19f, FontStyles.Bold, TearawayHudThemeHelper.PaperCream, TextAlignmentOptions.Center);
            SetCenter(closeHead.GetComponent<RectTransform>(), 434f, 198f, 300f, 40f);
            closeHead.text = "SELAMAT! TAMAT!";

            TMP_Text closeTxt = CreateTmp("ClosingMessage", cardObj.transform, 20f, FontStyles.Bold, TearawayHudThemeHelper.InkSepia, TextAlignmentOptions.Center);
            SetCenter(closeTxt.GetComponent<RectTransform>(), 434f, -44f, 420f, 220f);
            closeTxt.text = (string.IsNullOrEmpty(victoryHeadline) ? "SELAMAT!" : victoryHeadline) + "\n\n" +
                            (string.IsNullOrEmpty(victoryClosingBox)
                                ? "Buku The Missing Pages kini telah utuh kembali berkat kerja sama Poly dan Olly!"
                                : victoryClosingBox);

            // Bottom 3 Craft Action Buttons
            Button bCh1 = CreateVictoryButton("Btn_ReplayCh1", cardObj.transform, spBtnGreen,
                string.IsNullOrEmpty(btnReplayFromChapter1) ? "Main Lagi dari Chapter 1" : btnReplayFromChapter1,
                -452f, -268f, 425f, 104f, () => SceneManager.LoadScene(SceneTransitionTrigger.ResolveNextSceneName("SC_Chapter1-Revisi")));

            Button bCh5 = CreateVictoryButton("Btn_ReplayCh5", cardObj.transform, spBtnBlue,
                string.IsNullOrEmpty(btnReplayChapter5) ? "Ulangi Chapter 5" : btnReplayChapter5,
                0f, -268f, 425f, 104f, () => SceneManager.LoadScene(SceneTransitionTrigger.ResolveNextSceneName("SC_Chapter5-Revisi")));

            Button bMenu = CreateVictoryButton("Btn_MainMenu", cardObj.transform, spBtnRed,
                string.IsNullOrEmpty(btnBackToMainMenu) ? "Kembali ke Menu Utama" : btnBackToMainMenu,
                452f, -268f, 425f, 104f, () => SceneManager.LoadScene("SC_MainMenu"));

            _victoryNavigator = _victoryOverlay.AddComponent<MenuNavigator>();
            var field = typeof(MenuNavigator).GetField("menuButtons", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null) field.SetValue(_victoryNavigator, new List<Button> { bCh1, bCh5, bMenu });
            var scaleField = typeof(MenuNavigator).GetField("useScaleHighlight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (scaleField != null) scaleField.SetValue(_victoryNavigator, true);
            var colorField = typeof(MenuNavigator).GetField("useColorHighlight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (colorField != null) colorField.SetValue(_victoryNavigator, false);

            _victoryOverlay.SetActive(false);
        }

        private Button CreateVictoryButton(string name, Transform parent, Sprite sprite, string label, float x, float y, float w, float h, Action onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SetCenter(go.GetComponent<RectTransform>(), x, y, w, h);
            Image img = go.AddComponent<Image>();
            if (sprite != null) { img.sprite = sprite; img.color = Color.white; img.preserveAspect = true; }
            else img.color = TearawayHudThemeHelper.LeafGreen;

            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());

            TMP_Text txt = CreateTmp("Label", go.transform, 21f, FontStyles.Bold, TearawayHudThemeHelper.PaperCream, TextAlignmentOptions.Center);
            SetStretch(txt.GetComponent<RectTransform>(), 16f, 8f);
            txt.text = label;
            return btn;
        }

        private static TMP_Text CreateTmp(string name, Transform parent, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.extraPadding = true;
            return tmp;
        }

        private static void SetCenter(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetStretch(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
