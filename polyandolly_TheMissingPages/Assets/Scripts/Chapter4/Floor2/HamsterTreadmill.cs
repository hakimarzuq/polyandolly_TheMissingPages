using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using PolyAndOlly.Player;
using PolyAndOlly.Core;
using Chapter1.Common;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Hamster Treadmill Station:
    /// 1. Berisi containment colliders (dinding pembatas) agar pemain aman di dalam roda.
    /// 2. Efek Spinner Hamster: saat pemain berjalan/berlari maju, roda berputar sebanding
    ///    dengan kecepatan lari pemain, sementara posisi pemain ditahan tetap di tempat
    ///    (di bagian bawah roda treadmill) dengan animasi lari tetap aktif.
    /// 3. Objek Mesin Konsol Slider 3D Fisik di depan roda (murni 3D GameObject, BUKAN UI Canvas)
    ///    berdiri di atas lantai dengan tiang penyangga, rel alur, bilah energi neon, skala angka 0, 10, ..., 100%,
    ///    serta kenop tuas geser 3D (sliderKnobHandle) yang meluncur secara fisik seiring bertambahnya daya.
    /// 4. Saat charge mencapai 100%, layar meredup hitam (fade to black) secara mulus
    ///    dan berpindah ke Chapter 5 (SC_Chapter5) dengan checkpoint otomatis tersimpan.
    /// </summary>
    public class HamsterTreadmill : MonoBehaviour
    {
        [Header("Wheel & Visuals")]
        public Transform wheelTransform;
        public TextMesh percentText;
        public Transform[] glassFills;

        [Header("Treadmill Tuning")]
        public float chargeRatePerPlayer = 15f;
        public float ringRadius = 2.2f;
        public float minMoveSpeed = 0.2f;
        public float maxSpinSpeed = 220f;
        public float spinAccel = 260f;

        [Header("Containment & Anchor")]
        public bool autoBuildColliders = true;
        public float anchorStiffness = 15f;

        [Header("3D Physical Slider Apparatus (No UI Canvas)")]
        public Transform sliderRoot;
        public Transform sliderFillBar;
        public Transform sliderKnobHandle;
        public TextMesh sliderPercentText;
        public float sliderMaxWidth = 5.2f;

        [Header("Chapter Transition")]
        public string nextChapterScene = "SC_Chapter5";
        public float fadeDuration = 2.0f;

        // Internal State
        private float _charge = 0f;
        private bool _isComplete = false;
        private float _currentSpin = 0f;
        private bool _isTransitioning = false;
        private readonly HashSet<GameObject> _players = new HashSet<GameObject>();

        public float ChargePercent => _charge;
        public bool IsComplete => _isComplete;
        public float CurrentSpin => _currentSpin;
        public int PlayerCount => _players.Count;

        private void Awake()
        {
            if (autoBuildColliders)
            {
                EnsureContainmentColliders();
            }
            EnsureSliderBuilt();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<BasePlayerController>() != null)
            {
                _players.Add(other.gameObject);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<BasePlayerController>() != null)
            {
                _players.Remove(other.gameObject);
            }
        }

        private void FixedUpdate()
        {
            if (_players.Count == 0) return;

            Vector3 centerAnchor = transform.position; // Titik pusat treadmill

            foreach (var p in _players)
            {
                if (p == null) continue;
                var rb = p.GetComponent<Rigidbody>();
                if (rb == null) continue;

                var ctrl = p.GetComponent<BasePlayerController>();
                bool isTryingToMove = false;
                if (ctrl != null)
                {
                    isTryingToMove = ctrl.RawMoveInput.sqrMagnitude > 0.01f || ctrl.DesiredMoveDirection.sqrMagnitude > 0.01f;
                }
#if UNITY_6000_0_OR_NEWER
                Vector3 vel = rb.linearVelocity;
#else
                Vector3 vel = rb.velocity;
#endif
                float horizSpeed = new Vector2(vel.x, vel.z).magnitude;
                if (horizSpeed > minMoveSpeed) isTryingToMove = true;

                // EFEK SPINNER HAMSTER:
                // Tahan posisi horizontal pemain agar tetap di titik tengah bawah treadmill,
                // sementara pemain tetap menggerakkan kaki/berlari (animasi jalan/lari terus bermain)
                if (isTryingToMove)
                {
                    Vector3 curPos = p.transform.position;
                    Vector3 targetPos = new Vector3(centerAnchor.x, curPos.y, centerAnchor.z);
                    Vector3 nextPos = Vector3.MoveTowards(curPos, targetPos, anchorStiffness * Time.fixedDeltaTime);
                    p.transform.position = nextPos;
                    rb.position = nextPos;

                    // Redam dorongan linier horizontal agar pemain tidak terpental keluar
#if UNITY_6000_0_OR_NEWER
                    rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
#else
                    rb.velocity = new Vector3(0f, rb.velocity.y, 0f);
#endif
                }
            }
        }

        private void Update()
        {
            int movingCount = 0;
            float totalSpeed = 0f;

            foreach (var p in _players)
            {
                if (p == null) continue;
                var rb = p.GetComponent<Rigidbody>();
                if (rb == null) continue;

                var ctrl = p.GetComponent<BasePlayerController>();
                float speed = 0f;

                if (ctrl != null && ctrl.RawMoveInput.sqrMagnitude > 0.01f)
                {
                    speed = (ctrl.IsSprinting ? ctrl.SprintSpeed : ctrl.WalkSpeed) * ctrl.RawMoveInput.magnitude;
                }
                else
                {
#if UNITY_6000_0_OR_NEWER
                    Vector3 v = rb.linearVelocity;
#else
                    Vector3 v = rb.velocity;
#endif
                    speed = new Vector3(v.x, 0f, v.z).magnitude;
                }

                if (speed > minMoveSpeed)
                {
                    movingCount++;
                    totalSpeed += speed;
                }
            }

            float avgSpeed = movingCount > 0 ? totalSpeed / movingCount : 0f;
            float targetSpin = movingCount > 0 ? Mathf.Clamp(avgSpeed / ringRadius * Mathf.Rad2Deg, 0f, maxSpinSpeed) : 0f;
            _currentSpin = Mathf.MoveTowards(_currentSpin, targetSpin, spinAccel * Time.deltaTime);

            if (wheelTransform != null && _currentSpin > 0.01f)
            {
                wheelTransform.Rotate(0f, 0f, -_currentSpin * Time.deltaTime, Space.Self);
            }

            if (_isComplete) return;

            if (movingCount > 0)
            {
                _charge = Mathf.Clamp(_charge + movingCount * chargeRatePerPlayer * Time.deltaTime, 0f, 100f);
                if (_charge >= 100f && !_isTransitioning)
                {
                    _charge = 100f;
                    _isComplete = true;
                    UpdateTextsAndSlider();
                    foreach (var f in glassFills) if (f != null) f.gameObject.SetActive(true);
                    Debug.Log("<color=green>[HamsterTreadmill]</color> 100% Tercapai! Menjalankan transisi layar hitam ke Chapter 5...");
                    StartCoroutine(TransitionToChapter5Routine());
                    return;
                }
            }

            UpdateTextsAndSlider();
        }

        private void UpdateTextsAndSlider()
        {
            string statusStr = "HAMSTER: " + _charge.ToString("F0") + "%";
            if (_isComplete) statusStr = "HAMSTER: 100% - REAKTOR AKTIF!";
            else if (_players.Count > 0 && _currentSpin < 1f) statusStr = "HAMSTER: " + _charge.ToString("F0") + "% - LARI DI TEMPAT!";

            if (percentText != null) percentText.text = statusStr;

            if (sliderPercentText != null)
            {
                sliderPercentText.text = "[ REAKTOR: " + _charge.ToString("F0") + "% ]";
            }

            float frac = Mathf.Clamp01(_charge / 100f);

            // Perbarui bilah pengisi energi neon
            if (sliderFillBar != null)
            {
                sliderFillBar.localScale = new Vector3(sliderMaxWidth * frac, 0.22f, 0.08f);
                sliderFillBar.localPosition = new Vector3(-sliderMaxWidth * 0.5f + (sliderMaxWidth * frac * 0.5f), 0f, -0.05f);
            }

            // Perbarui posisi kenop tuas geser 3D fisik secara presisi
            if (sliderKnobHandle != null)
            {
                float knobX = -sliderMaxWidth * 0.5f + (sliderMaxWidth * frac);
                Vector3 kp = sliderKnobHandle.localPosition;
                kp.x = knobX;
                sliderKnobHandle.localPosition = kp;
            }
        }

        private IEnumerator TransitionToChapter5Routine()
        {
            _isTransitioning = true;

            // 1. Buat Canvas Fade Overlay Hitam Layar Penuh
            var fadeCanvasGo = new GameObject("TransitionFadeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = fadeCanvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            var imgGo = new GameObject("FadeImage", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(fadeCanvasGo.transform, false);
            var imgRt = imgGo.GetComponent<RectTransform>();
            imgRt.anchorMin = Vector2.zero;
            imgRt.anchorMax = Vector2.one;
            imgRt.sizeDelta = Vector2.zero;
            var img = imgGo.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);

            var textGo = new GameObject("FadeText", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(imgGo.transform, false);
            var tRt = textGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.3f);
            tRt.anchorMax = new Vector2(1f, 0.7f);
            tRt.sizeDelta = Vector2.zero;
            var txt = textGo.GetComponent<Text>();
            Font defFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            txt.font = defFont;
            txt.fontSize = 28;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0f, 1f, 0.8f, 0f);
            txt.text = "DAYA TERISI 100%!\nMENUJU BABAK BERIKUTNYA...";

            // 2. Fade layar ke hitam secara bertahap selama fadeDuration
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Clamp01(elapsed / fadeDuration);
                img.color = new Color(0f, 0f, 0f, alpha);
                txt.color = new Color(0f, 1f, 0.8f, alpha);
                yield return null;
            }

            img.color = Color.black;
            txt.color = new Color(0f, 1f, 0.8f, 1f);

            yield return new WaitForSecondsRealtime(0.5f);

            // 3. Simpan Checkpoint ke Chapter 5 secara persisten
            string targetScene = SceneTransitionTrigger.ResolveNextSceneName(nextChapterScene);
            SaveService.SaveCheckpoint(targetScene, 0);

            // 4. Muat Scene Chapter 5
            PolyAndOlly.UI.LoadingScreenController.LoadScene(targetScene, onlyChapters1To4: true, startOpaque: true);
        }

        /// <summary>
        /// Membuat atau memastikan collider pembatas fisik agar pemain tidak slip atau meluncur keluar dari roda.
        /// </summary>
        public void EnsureContainmentColliders()
        {
            Transform existing = transform.Find("Hamster_Containment_Colliders");
            if (existing != null) return;

            var parentGo = new GameObject("Hamster_Containment_Colliders");
            parentGo.transform.SetParent(transform, false);
            parentGo.transform.localPosition = Vector3.zero;

            // Dinding Kiri (X = -2.4m)
            CreateBarrierBox("Barrier_Left", parentGo.transform, new Vector3(-2.4f, 2.5f, 0f), new Vector3(0.3f, 5.0f, 4.2f));

            // Dinding Kanan (X = +2.4m)
            CreateBarrierBox("Barrier_Right", parentGo.transform, new Vector3(2.4f, 2.5f, 0f), new Vector3(0.3f, 5.0f, 4.2f));

            // Dinding Belakang (Z = +2.0m)
            CreateBarrierBox("Barrier_Back", parentGo.transform, new Vector3(0f, 2.5f, 2.0f), new Vector3(4.8f, 5.0f, 0.3f));

            // Dinding / Ambang Depan (Z = -2.0m, rendah sebagai pembatas lari)
            CreateBarrierBox("Barrier_Front", parentGo.transform, new Vector3(0f, 0.5f, -2.0f), new Vector3(4.8f, 1.0f, 0.3f));

            // Platform Lantai Tapak Bawah
            CreateBarrierBox("Barrier_Floor", parentGo.transform, new Vector3(0f, 0.05f, 0f), new Vector3(4.8f, 0.15f, 4.0f));
        }

        private void CreateBarrierBox(string name, Transform parent, Vector3 localPos, Vector3 size)
        {
            var go = new GameObject(name, typeof(BoxCollider));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var box = go.GetComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = false;
        }

        /// <summary>
        /// Membangun mesin konsol pengukur daya 3D fisik nyata di depan roda treadmill
        /// (murni 3D GameObject berpenyangga lantai, BUKAN UI Canvas).
        /// </summary>
        public void EnsureSliderBuilt()
        {
            Transform existing = transform.Find("Hamster_Progress_Slider");
            if (existing != null)
            {
                // Jika objek lama belum memiliki tiang penyangga fisik Stand_Left_Pillar atau kenop slider,
                // bersihkan agar struktur mesin konsol 3D baru terpasang sempurna.
                if (existing.Find("Stand_Left_Pillar") == null || existing.Find("Console_Head/Slider_Knob_Handle") == null)
                {
                    if (Application.isPlaying) Destroy(existing.gameObject);
                    else DestroyImmediate(existing.gameObject);
                    existing = null;
                    sliderRoot = null;
                }
                else
                {
                    sliderRoot = existing;
                    sliderFillBar = existing.Find("Console_Head/Track_Assembly/FillBar");
                    sliderKnobHandle = existing.Find("Console_Head/Slider_Knob_Handle");
                    var txtComp = existing.Find("Console_Head/Header_Screen/Header_Text")?.GetComponent<TextMesh>();
                    if (txtComp != null) sliderPercentText = txtComp;
                    return;
                }
            }

            // Material Loader Pembantu
            Material darkSteelMat = LoadURPMaterial("Assets/Materials/Mat_Industrial_DarkSteel.mat", new Color(0.08f, 0.12f, 0.18f, 1f));
            Material yellowMat = LoadURPMaterial("Assets/Materials/Mat_Industrial_Yellow.mat", new Color(1f, 0.85f, 0.1f, 1f));
            Material cyanMat = LoadURPMaterial("Assets/Materials/Chapter4/Mat_CH4_Scanner_Cyan.mat", new Color(0f, 1f, 0.85f, 1f), new Color(0f, 0.9f, 0.8f, 1f) * 1.8f);
            Material rubberMat = LoadURPMaterial("Assets/Materials/Mat_Industrial_RubberGrip.mat", new Color(0.15f, 0.18f, 0.22f, 1f));
            Font defFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            // 1. Root Objek Mesin Konsol 3D (Berdiri tepat di atas lantai arena Y=0 relatif stasiun)
            var rootGo = new GameObject("Hamster_Progress_Slider");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = new Vector3(0f, 0f, -3.2f);
            rootGo.transform.localRotation = Quaternion.identity;
            sliderRoot = rootGo.transform;

            // 2. Tiang Penyangga dan Pelat Kaki Fisik (Grounded Pedestal Stands)
            CreateStandMesh("Stand_Left_Foot", rootGo.transform, new Vector3(-2.1f, 0.06f, 0f), new Vector3(0.7f, 0.12f, 0.7f), darkSteelMat);
            CreateStandMesh("Stand_Right_Foot", rootGo.transform, new Vector3(2.1f, 0.06f, 0f), new Vector3(0.7f, 0.12f, 0.7f), darkSteelMat);
            CreateStandMesh("Stand_Left_Pillar", rootGo.transform, new Vector3(-2.1f, 0.9f, 0f), new Vector3(0.26f, 1.6f, 0.26f), darkSteelMat);
            CreateStandMesh("Stand_Right_Pillar", rootGo.transform, new Vector3(2.1f, 0.9f, 0f), new Vector3(0.26f, 1.6f, 0.26f), darkSteelMat);
            CreateStandMesh("Stand_Crossbeam", rootGo.transform, new Vector3(0f, 0.7f, 0f), new Vector3(4.2f, 0.15f, 0.15f), darkSteelMat);
            CreateStandMesh("Stand_Conduit_Tube", rootGo.transform, new Vector3(0f, 0.08f, 0.8f), new Vector3(0.2f, 0.16f, 1.6f), yellowMat);

            // 3. Kepala Konsol 3D Miring (Console Head - Ergonomis menghadap pemain)
            var headGo = new GameObject("Console_Head");
            headGo.transform.SetParent(rootGo.transform, false);
            headGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            headGo.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f); // Miring 12 derajat menghadap kamera

            // Sasis Utama Konsol Logam
            var chassisGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassisGo.name = "Console_Chassis";
            chassisGo.transform.SetParent(headGo.transform, false);
            chassisGo.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            chassisGo.transform.localScale = new Vector3(6.4f, 1.25f, 0.35f);
            chassisGo.GetComponent<Renderer>().sharedMaterial = darkSteelMat;

            // Bingkai Aksen Kuning Industri Hazard Trim
            var trimTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trimTop.name = "Trim_Top";
            trimTop.transform.SetParent(headGo.transform, false);
            trimTop.transform.localPosition = new Vector3(0f, 0.58f, 0.08f);
            trimTop.transform.localScale = new Vector3(6.45f, 0.08f, 0.38f);
            trimTop.GetComponent<Renderer>().sharedMaterial = yellowMat;

            var trimBottom = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trimBottom.name = "Trim_Bottom";
            trimBottom.transform.SetParent(headGo.transform, false);
            trimBottom.transform.localPosition = new Vector3(0f, -0.58f, 0.08f);
            trimBottom.transform.localScale = new Vector3(6.45f, 0.08f, 0.38f);
            trimBottom.GetComponent<Renderer>().sharedMaterial = yellowMat;

            // 4. Layar LED Status Digital 3D di Atas Rel
            var scrGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            scrGo.name = "Header_Screen";
            scrGo.transform.SetParent(headGo.transform, false);
            scrGo.transform.localPosition = new Vector3(0f, 0.38f, -0.06f);
            scrGo.transform.localScale = new Vector3(4.0f, 0.28f, 0.05f);
            scrGo.GetComponent<Renderer>().sharedMaterial = darkSteelMat;

            var hdrTxtGo = new GameObject("Header_Text", typeof(TextMesh));
            hdrTxtGo.transform.SetParent(scrGo.transform, false);
            hdrTxtGo.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            hdrTxtGo.transform.localScale = Vector3.one * 0.18f;
            sliderPercentText = hdrTxtGo.GetComponent<TextMesh>();
            sliderPercentText.font = defFont;
            sliderPercentText.fontSize = 28;
            sliderPercentText.characterSize = 0.5f;
            sliderPercentText.anchor = TextAnchor.MiddleCenter;
            sliderPercentText.alignment = TextAlignment.Center;
            sliderPercentText.color = new Color(0f, 1f, 0.85f, 1f);
            sliderPercentText.text = "[ REAKTOR: 0% ]";

            // 5. Rakitan Rel Alur Geser (Track Assembly)
            var trackAsmGo = new GameObject("Track_Assembly");
            trackAsmGo.transform.SetParent(headGo.transform, false);
            trackAsmGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);

            // Alur Rel Cekung
            var railBezel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            railBezel.name = "Rail_Bezel";
            railBezel.transform.SetParent(trackAsmGo.transform, false);
            railBezel.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            railBezel.transform.localScale = new Vector3(sliderMaxWidth + 0.3f, 0.34f, 0.06f);
            railBezel.GetComponent<Renderer>().sharedMaterial = darkSteelMat;

            var railSlot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            railSlot.name = "Rail_Slot";
            railSlot.transform.SetParent(trackAsmGo.transform, false);
            railSlot.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            railSlot.transform.localScale = new Vector3(sliderMaxWidth, 0.22f, 0.06f);
            railSlot.GetComponent<Renderer>().sharedMaterial = rubberMat;

            // Bilah Neon Pengisi Energi
            var fillGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fillGo.name = "FillBar";
            fillGo.transform.SetParent(trackAsmGo.transform, false);
            fillGo.transform.localScale = new Vector3(0.01f, 0.20f, 0.08f);
            fillGo.transform.localPosition = new Vector3(-sliderMaxWidth * 0.5f, 0f, -0.05f);
            fillGo.GetComponent<Renderer>().sharedMaterial = cyanMat;
            sliderFillBar = fillGo.transform;

            // 6. Kenop Tuas Geser 3D Fisik Nyata (Slider_Knob_Handle)
            var knobRoot = new GameObject("Slider_Knob_Handle");
            knobRoot.transform.SetParent(headGo.transform, false);
            knobRoot.transform.localPosition = new Vector3(-sliderMaxWidth * 0.5f, -0.05f, -0.10f);
            sliderKnobHandle = knobRoot.transform;

            // Bodi Kenop 3D
            var knobBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            knobBody.name = "Knob_Body";
            knobBody.transform.SetParent(knobRoot.transform, false);
            knobBody.transform.localScale = new Vector3(0.28f, 0.42f, 0.20f);
            knobBody.GetComponent<Renderer>().sharedMaterial = yellowMat;

            // Pegangan Karet Grip di Tengah Kenop
            var knobGrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            knobGrip.name = "Knob_Grip";
            knobGrip.transform.SetParent(knobRoot.transform, false);
            knobGrip.transform.localPosition = new Vector3(0f, 0f, -0.08f);
            knobGrip.transform.localScale = new Vector3(0.24f, 0.32f, 0.08f);
            knobGrip.GetComponent<Renderer>().sharedMaterial = rubberMat;

            // Jarum Penunjuk Neon Emisi Aktif (Pointer Arrow)
            var knobPointer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            knobPointer.name = "Knob_Pointer";
            knobPointer.transform.SetParent(knobRoot.transform, false);
            knobPointer.transform.localPosition = new Vector3(0f, 0.26f, -0.02f);
            knobPointer.transform.localScale = new Vector3(0.06f, 0.14f, 0.16f);
            knobPointer.GetComponent<Renderer>().sharedMaterial = cyanMat;

            // 7. Takik Fisik 3D & Skala Angka Terukir (0, 10, 20, ..., 100%)
            string[] scaleTicks = new string[] { "0", "10", "20", "30", "40", "50", "60", "70", "80", "90", "100%" };
            float leftX = -sliderMaxWidth * 0.5f;
            float stepX = sliderMaxWidth / (scaleTicks.Length - 1);

            var ticksParent = new GameObject("Scale_Ticks");
            ticksParent.transform.SetParent(headGo.transform, false);
            ticksParent.transform.localPosition = new Vector3(0f, -0.05f, 0f);

            for (int i = 0; i < scaleTicks.Length; i++)
            {
                float tickX = leftX + (i * stepX);

                // Takik Fisik 3D Logam Menonjol
                var tickLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tickLine.name = $"Tick_{scaleTicks[i]}";
                tickLine.transform.SetParent(ticksParent.transform, false);
                tickLine.transform.localPosition = new Vector3(tickX, -0.22f, -0.05f);
                tickLine.transform.localScale = new Vector3(0.04f, 0.12f, 0.06f);
                tickLine.GetComponent<Renderer>().sharedMaterial = (i == 0 || i == scaleTicks.Length - 1) ? yellowMat : cyanMat;

                // Teks Angka 3D Dunia (Bukan UI Canvas)
                var numGo = new GameObject($"Text_{scaleTicks[i]}", typeof(TextMesh));
                numGo.transform.SetParent(ticksParent.transform, false);
                numGo.transform.localPosition = new Vector3(tickX, -0.38f, -0.06f);
                numGo.transform.localScale = Vector3.one * 0.11f;
                var tm = numGo.GetComponent<TextMesh>();
                tm.font = defFont;
                tm.fontSize = 26;
                tm.characterSize = 0.5f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = (i == 0 || i == scaleTicks.Length - 1) ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(0.85f, 0.95f, 1f, 0.95f);
                tm.text = scaleTicks[i];
            }
        }

        private void CreateStandMesh(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private Material LoadURPMaterial(string path, Color fallbackColor, Color? emissionColor = null)
        {
            Material mat = null;
#if UNITY_EDITOR
            mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
#endif
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { color = fallbackColor };
                if (emissionColor.HasValue)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emissionColor.Value);
                }
            }
            return mat;
        }
    }
}
