using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using PolyAndOlly.Player;
using PolyAndOlly.Core;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Hamster Treadmill Station:
    /// 1. Berisi containment colliders (dinding pembatas) agar pemain aman di dalam roda.
    /// 2. Efek Spinner Hamster: saat pemain berjalan/berlari maju, roda berputar sebanding
    ///    dengan kecepatan lari pemain, sementara posisi pemain ditahan tetap di tempat
    ///    (di bagian bawah roda treadmill) dengan animasi lari tetap aktif.
    /// 3. Slider visual 3D di depan roda dengan skala angka 0, 10, 20, ..., 100% dan bilah neon aktif.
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

        [Header("3D Slider In Front")]
        public Transform sliderRoot;
        public Transform sliderFillBar;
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
                sliderPercentText.text = "DAYA BATERAI: " + _charge.ToString("F0") + "%";
            }

            if (sliderFillBar != null)
            {
                float frac = Mathf.Clamp01(_charge / 100f);
                sliderFillBar.localScale = new Vector3(sliderMaxWidth * frac, 0.28f, 0.08f);
                sliderFillBar.localPosition = new Vector3(-sliderMaxWidth * 0.5f + (sliderMaxWidth * frac * 0.5f), 0f, -0.05f);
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
            SaveService.SaveCheckpoint(nextChapterScene, 0);

            // 4. Muat Scene Chapter 5
            SceneManager.LoadScene(nextChapterScene);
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
        /// Membangun 3D World Space Slider di depan roda treadmill dengan skala angka 0, 10, 20, ..., 100%.
        /// </summary>
        public void EnsureSliderBuilt()
        {
            if (sliderRoot != null) return;

            Transform existing = transform.Find("Hamster_Progress_Slider");
            if (existing != null)
            {
                sliderRoot = existing;
                sliderFillBar = existing.Find("Track/FillBar");
                var txtComp = existing.Find("Header_Text")?.GetComponent<TextMesh>();
                if (txtComp != null) sliderPercentText = txtComp;
                return;
            }

            // Letakkan di depan treadmill menghadap kamera
            var rootGo = new GameObject("Hamster_Progress_Slider");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = new Vector3(0f, 2.8f, -3.2f);
            rootGo.transform.localRotation = Quaternion.Euler(0f, 0f, 0f); // Menghadap kamera (Z negatif)
            sliderRoot = rootGo.transform;

            Font defFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            // 1. Backplate
            var plateGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plateGo.name = "Backplate";
            plateGo.transform.SetParent(rootGo.transform, false);
            plateGo.transform.localPosition = new Vector3(0f, 0f, 0.08f);
            plateGo.transform.localScale = new Vector3(6.4f, 1.5f, 0.1f);
            var plateRend = plateGo.GetComponent<Renderer>();
            plateRend.sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0.04f, 0.08f, 0.15f, 1f) };

            // 2. Header Text
            var hdrGo = new GameObject("Header_Text", typeof(TextMesh));
            hdrGo.transform.SetParent(rootGo.transform, false);
            hdrGo.transform.localPosition = new Vector3(0f, 0.45f, -0.05f);
            hdrGo.transform.localScale = Vector3.one * 0.18f;
            sliderPercentText = hdrGo.GetComponent<TextMesh>();
            sliderPercentText.font = defFont;
            sliderPercentText.fontSize = 32;
            sliderPercentText.characterSize = 0.5f;
            sliderPercentText.anchor = TextAnchor.MiddleCenter;
            sliderPercentText.alignment = TextAlignment.Center;
            sliderPercentText.color = new Color(0f, 1f, 0.85f, 1f);
            sliderPercentText.text = "DAYA BATERAI: 0%";

            // 3. Track Slot
            var trackGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trackGo.name = "Track";
            trackGo.transform.SetParent(rootGo.transform, false);
            trackGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            trackGo.transform.localScale = new Vector3(sliderMaxWidth, 0.32f, 0.08f);
            var trackRend = trackGo.GetComponent<Renderer>();
            trackRend.sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0.02f, 0.04f, 0.08f, 1f) };

            // 4. Fill Bar (Neon Green/Cyan)
            var fillGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fillGo.name = "FillBar";
            fillGo.transform.SetParent(rootGo.transform, false);
            fillGo.transform.localScale = new Vector3(0.01f, 0.28f, 0.08f);
            fillGo.transform.localPosition = new Vector3(-sliderMaxWidth * 0.5f, 0f, -0.05f);
            var fillRend = fillGo.GetComponent<Renderer>();
            var fillMat = new Material(Shader.Find("Standard"));
            fillMat.color = new Color(0f, 1f, 0.6f, 1f);
            fillMat.EnableKeyword("_EMISSION");
            fillMat.SetColor("_EmissionColor", new Color(0f, 0.8f, 0.4f, 1f) * 1.5f);
            fillRend.sharedMaterial = fillMat;
            sliderFillBar = fillGo.transform;

            // 5. Scale Markings (0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100%)
            string[] scaleTicks = new string[] { "0", "10", "20", "30", "40", "50", "60", "70", "80", "90", "100%" };
            float leftX = -sliderMaxWidth * 0.5f;
            float stepX = sliderMaxWidth / (scaleTicks.Length - 1);

            var ticksParent = new GameObject("Scale_Ticks");
            ticksParent.transform.SetParent(rootGo.transform, false);

            for (int i = 0; i < scaleTicks.Length; i++)
            {
                float tickX = leftX + (i * stepX);

                // Small tick marker line
                var tickLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tickLine.name = $"Tick_{scaleTicks[i]}";
                tickLine.transform.SetParent(ticksParent.transform, false);
                tickLine.transform.localPosition = new Vector3(tickX, -0.22f, -0.02f);
                tickLine.transform.localScale = new Vector3(0.04f, 0.12f, 0.05f);
                tickLine.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0f, 0.9f, 1f, 0.8f) };

                // Scale number text
                var numGo = new GameObject($"Text_{scaleTicks[i]}", typeof(TextMesh));
                numGo.transform.SetParent(ticksParent.transform, false);
                numGo.transform.localPosition = new Vector3(tickX, -0.42f, -0.05f);
                numGo.transform.localScale = Vector3.one * 0.12f;
                var tm = numGo.GetComponent<TextMesh>();
                tm.font = defFont;
                tm.fontSize = 24;
                tm.characterSize = 0.5f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = (i == 0 || i == scaleTicks.Length - 1) ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(0.8f, 0.9f, 1f, 0.9f);
                tm.text = scaleTicks[i];
            }
        }
    }
}
