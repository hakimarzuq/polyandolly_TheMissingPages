using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;
using PolyAndOlly.Player;
using PolyAndOlly.Lobby;

namespace Chapter1.RiverCrossing
{
    /// <summary>
    /// Tombol puzzle penyeberangan sungai Chapter 1.
    /// Didesain khusus untuk diaktifkan HANYA dengan kemampuan Ground Slam:
    /// Pemain harus LOMPAT (tombol A / Space / Enter) lalu DASH/SLAM KE BAWAH (tombol B / Q / L) membentur tombol ini.
    /// Tidak dapat diaktifkan hanya dengan berjalan atau lompatan biasa.
    /// Dilengkapi UI Badge mengambang modern dan adaptif terhadap kontroler pemain.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PressureButton : MonoBehaviour
    {
        [Header("Visual Feedback")]
        [Tooltip("Transform bagian tombol yang bergerak turun.")]
        [SerializeField] private Transform buttonCap;

        [Tooltip("Seberapa dalam tombol tertekan ke bawah.")]
        [SerializeField] private float pressDepth = 0.25f;

        [Tooltip("Kecepatan transisi turun tombol.")]
        [SerializeField] private float moveSpeed = 10f;

        [Header("Floating Prompt UI")]
        [Tooltip("World space offset di atas tombol untuk badge petunjuk.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.8f, 0f);

        [SerializeField] private Canvas promptCanvas;
        [SerializeField] private CanvasGroup promptCanvasGroup;
        [SerializeField] private TMP_Text promptLabelText;

        [Header("Audio & Effects")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pressSound;
        [SerializeField] private ParticleSystem slamImpactVFX;

        [Header("Events")]
        [Tooltip("Dipanggil saat tombol berhasil di-slam (true = aktif).")]
        public UnityEvent<bool> OnPressedStateChanged;

        public bool IsPressed { get; private set; }

        private Vector3 _unpressedLocalPos;
        private Vector3 _pressedLocalPos;
        private string _lastRenderedText = "";
        private float _fadeTimer = 0f;

        private void Awake()
        {
            if (buttonCap == null)
            {
                buttonCap = transform;
            }

            _unpressedLocalPos = buttonCap.localPosition;
            _pressedLocalPos = _unpressedLocalPos - new Vector3(0f, pressDepth, 0f);

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            // Kunci ketat komponen SlamButton agar TIDAK BISA terinjak biasa!
            var slamBtn = GetComponent<PolyAndOlly.Puzzle.SlamButton>();
            if (slamBtn != null)
            {
                slamBtn.AllowStepActivation = false;
                slamBtn.OnButtonPressed.AddListener(OnSlammed);
            }

            EnsurePromptCanvasCreated();
            UpdatePromptUIImmediate();
        }

        private void Start()
        {
            EnsurePromptCanvasCreated();
            UpdatePromptUIImmediate();
        }

        private void EnsurePromptCanvasCreated()
        {
            if (promptCanvas == null)
            {
                promptCanvas = GetComponentInChildren<Canvas>(true);
            }

            if (promptCanvas == null)
            {
                // Buat Canvas World-Space Badge Modern
                GameObject canvasObj = new GameObject("FloatingButtonPromptCanvas");
                canvasObj.transform.SetParent(transform, false);
                canvasObj.layer = LayerMask.NameToLayer("UI") != -1 ? LayerMask.NameToLayer("UI") : 0;

                RectTransform canvasRect = canvasObj.AddComponent<RectTransform>();
                canvasRect.localPosition = promptOffset;
                canvasRect.sizeDelta = new Vector2(170f, 48f);
                canvasRect.localScale = new Vector3(0.01f, 0.01f, 0.01f);

                promptCanvas = canvasObj.AddComponent<Canvas>();
                promptCanvas.renderMode = RenderMode.WorldSpace;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.dynamicPixelsPerUnit = 10f;
                scaler.referencePixelsPerUnit = 100f;

                promptCanvasGroup = canvasObj.AddComponent<CanvasGroup>();
                promptCanvasGroup.alpha = 1f;

                // Pill Badge Background
                GameObject badgeObj = new GameObject("BadgeBackground");
                badgeObj.transform.SetParent(canvasObj.transform, false);
                RectTransform badgeRect = badgeObj.AddComponent<RectTransform>();
                badgeRect.anchorMin = Vector2.zero;
                badgeRect.anchorMax = Vector2.one;
                badgeRect.sizeDelta = Vector2.zero;

                Image badgeImage = badgeObj.AddComponent<Image>();
                badgeImage.color = new Color(0.06f, 0.09f, 0.16f, 0.90f); // Sleek dark slate

                // Text Display
                GameObject textObj = new GameObject("PromptText");
                textObj.transform.SetParent(badgeObj.transform, false);
                RectTransform textRect = textObj.AddComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;

                promptLabelText = textObj.AddComponent<TextMeshProUGUI>();
                promptLabelText.fontSize = 17f;
                promptLabelText.fontStyle = FontStyles.Bold;
                promptLabelText.alignment = TextAlignmentOptions.Center;
                promptLabelText.color = new Color(1.0f, 0.88f, 0.35f, 1.0f);
            }

            if (promptCanvasGroup == null && promptCanvas != null)
            {
                promptCanvasGroup = promptCanvas.GetComponent<CanvasGroup>() ?? promptCanvas.gameObject.AddComponent<CanvasGroup>();
            }

            if (promptLabelText == null && promptCanvas != null)
            {
                promptLabelText = promptCanvas.GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void Update()
        {
            // Animasi posisi fisik tombol
            Vector3 targetPos = IsPressed ? _pressedLocalPos : _unpressedLocalPos;
            buttonCap.localPosition = Vector3.MoveTowards(buttonCap.localPosition, targetPos, moveSpeed * Time.deltaTime);

            if (!IsPressed)
            {
                CheckAndUpdatePromptText();
            }
            else
            {
                // Smooth fade-out setelah berhasil di-slam
                _fadeTimer += Time.deltaTime;
                if (_fadeTimer > 3.0f && promptCanvasGroup != null)
                {
                    promptCanvasGroup.alpha = Mathf.MoveTowards(promptCanvasGroup.alpha, 0f, Time.deltaTime * 3.0f);
                    if (promptCanvasGroup.alpha <= 0.001f && promptCanvas.gameObject.activeSelf)
                    {
                        promptCanvas.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            // Billboard effect: Badge menghadap kamera aktif dengan sempurna
            if (promptCanvas != null && promptCanvas.gameObject.activeSelf)
            {
                promptCanvas.transform.position = transform.position + promptOffset;
                Camera cam = GetActiveCamera();
                if (cam != null)
                {
                    promptCanvas.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private Camera GetActiveCamera()
        {
            PolyController poly = Object.FindAnyObjectByType<PolyController>();
            if (poly != null)
            {
                Camera activeCam = poly.GetActiveCamera();
                if (activeCam != null && activeCam.isActiveAndEnabled) return activeCam;
            }

            GameObject polyCamObj = GameObject.Find("Poly Camera");
            if (polyCamObj != null)
            {
                Camera c = polyCamObj.GetComponent<Camera>();
                if (c != null && c.isActiveAndEnabled) return c;
            }

            return Camera.main;
        }

        /// <summary>
        /// Dipanggil saat pemain sukses melakukan Ground Slam membentur tombol ini dari udara.
        /// </summary>
        public void OnSlammed()
        {
            if (IsPressed) return;

            IsPressed = true;
            _fadeTimer = 0f;
            Debug.Log("<color=green>[PressureButton]</color> Tombol berhasil terkena Ground Slam! Mengaktifkan batu penyeberangan sungai.");

            if (slamImpactVFX != null)
            {
                slamImpactVFX.Play();
            }

            if (audioSource != null && pressSound != null)
            {
                audioSource.PlayOneShot(pressSound);
            }

            if (promptLabelText != null)
            {
                promptLabelText.color = new Color(0.25f, 1.0f, 0.6f, 1.0f); // Emerald green
                promptLabelText.text = "✔ <b>SUKSES DI-SLAM!</b>\n<size=75%>Batu Sungai Terbuka</size>";
            }

            OnPressedStateChanged?.Invoke(true);
        }

        private void CheckAndUpdatePromptText()
        {
            if (promptLabelText == null) return;

            PolyController poly = Object.FindAnyObjectByType<PolyController>();
            string jumpKey = PlayerActionMapping.GetActionKeyName(ActionPromptType.Jump, poly);
            string slamKey = PlayerActionMapping.GetActionKeyName(ActionPromptType.GroundSlam, poly);

            if (string.IsNullOrEmpty(jumpKey)) jumpKey = "A";
            if (string.IsNullOrEmpty(slamKey)) slamKey = "B";

            string text = $"Lompat <b>[{jumpKey}]</b> + Slam <b>[{slamKey}]</b>\n<size=75%>Tekan Tombol Sungai</size>";
            if (text != _lastRenderedText)
            {
                _lastRenderedText = text;
                promptLabelText.text = text;

                // Adjust badge width dynamically
                if (promptCanvas != null)
                {
                    RectTransform rt = promptCanvas.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        float preferredW = promptLabelText.preferredWidth + 28f;
                        rt.sizeDelta = new Vector2(Mathf.Max(160f, preferredW), 48f);
                    }
                }
            }
        }

        public void UpdatePromptUIImmediate()
        {
            _lastRenderedText = "";
            CheckAndUpdatePromptText();
        }

        // Strictly check ground slam downward impact
        private void OnTriggerEnter(Collider other)
        {
            CheckSlamInteraction(other.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            CheckSlamInteraction(collision.gameObject);
        }

        private void CheckSlamInteraction(GameObject obj)
        {
            if (IsPressed || obj == null) return;

            var slam = obj.GetComponent<PlayerSlam>() ?? obj.GetComponentInParent<PlayerSlam>();
            // HARUS SEDANG DALAM PROSES SLAM TURUN KE BAWAH
            if (slam != null && slam.IsDescending)
            {
                OnSlammed();
            }
        }
    }
}
