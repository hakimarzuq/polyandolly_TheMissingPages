using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using PolyAndOlly.Player;
using PolyAndOlly.UI;
using PolyAndOlly.Lobby;

namespace Chapter3.Factory
{
    /// <summary>
    /// Tombol Ground Slam untuk aktivasi pabrik (Player 1 Poly & Player 2 Olly).
    /// - Menggunakan InteractableUI standar emas modern (PromptTargetPlayer: PolyOnly / OllyOnly).
    /// - Memerlukan hantaman Jump Slam (PlayerSlam.cs) dari pemain.
    /// - Begitu terkena slam, tombol amblas turun (latch), mengunci, dan menyembunyikan badge prompt.
    /// - Saat kedua tombol (P1 & P2) telah di-slam, FactoryActivationManager terpicu.
    /// - 0 Alokasi memori & 0 overhead kalkulasi di dalam Update loop.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class FactoryPressureButton : MonoBehaviour
    {
        [Header("Button Config")]
        [Tooltip("Nomor pemain pemilik tombol ini (1 = Poly, 2 = Olly).")]
        [SerializeField] private int playerNumber = 1;

        [Tooltip("Referensi manajer aktivasi pabrik Chapter 3.")]
        [SerializeField] private FactoryActivationManager activationManager;

        [Tooltip("Transform bagian atas tombol yang bergerak turun saat di-slam.")]
        [SerializeField] private Transform buttonCap;

        [Tooltip("Ketinggian lokal Y tombol saat belum ditekan (meter). Default: 0.22 m.")]
        [SerializeField] private float unpressedHeight = 0.22f;

        [Tooltip("Kedalaman gerak turun tombol saat terkena slam (meter). Default: 0.10 m.")]
        [SerializeField] private float pressDepth = 0.10f;

        [Tooltip("Batas minimum posisi lokal Y tombol saat tertekan.")]
        [SerializeField] private float minPressedLocalY = 0.11f;

        [Tooltip("Kecepatan interpolasi gerak turun/naik tombol.")]
        [SerializeField] private float pressSpeed = 12f;

        [Tooltip("Ambang kecepatan vertikal jatuh (m/s) untuk mendeteksi hantaman slam.")]
        [SerializeField] private float slamVelocityThreshold = -2.0f;

        [Tooltip("Apakah tombol tetap terkunci di bawah setelah di-slam.")]
        [SerializeField] private bool latchWhenPressed = true;

        [Tooltip("Izinkan aktivasi cukup dengan diinjak biasa (mode pengujian / debugging).")]
        [SerializeField] private bool allowStepActivation = false;

        [Header("Feedback (Audio & Visual)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip slamSound;
        [SerializeField] private ParticleSystem slamParticles;
        [SerializeField] private Renderer buttonRenderer;
        [SerializeField] private Material pressedMaterial;

        [Tooltip("Warna tombol untuk Player 1 (Poly - Neon Cyan).")]
        [SerializeField] private Color polyCapColor = new Color(0.0f, 0.85f, 1.0f, 1.0f);

        [Tooltip("Warna tombol untuk Player 2 (Olly - Neon Magenta).")]
        [SerializeField] private Color ollyCapColor = new Color(0.95f, 0.15f, 0.75f, 1.0f);

        [Tooltip("Warna tombol saat berhasil terkunci aktif (Hijau Terang).")]
        [SerializeField] private Color latchedCapColor = new Color(0.1f, 1.0f, 0.4f, 1.0f);

        [Header("InteractableUI Standard")]
        [Tooltip("Offset vertikal badge InteractableUI di atas tombol.")]
        [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.55f, 0f);

        [Tooltip("Jarak deteksi interaksi maksimum.")]
        [SerializeField] private float maxPromptDistance = 4.5f;

        [Header("Events")]
        public UnityEvent OnSlamTriggered = new UnityEvent();

        public bool IsLatched => _isLatched;
        public int PlayerNumber => playerNumber;
        public bool AllowStepActivation
        {
            get => allowStepActivation;
            set => allowStepActivation = value;
        }
        public TMP_Text BadgeLabelText
        {
            get
            {
                if (_interactUI != null && _interactUI.PromptLabelText != null)
                {
                    return _interactUI.PromptLabelText;
                }
                return GetComponentInChildren<TMP_Text>(true);
            }
        }

        private Vector3 _initialCapPos;
        private Vector3 _pressedCapPos;
        private bool _isLatched = false;
        private Coroutine _moveCoroutine;
        private InteractableUI _interactUI;

        private void Awake()
        {
            _isLatched = false;

            if (buttonCap == null)
            {
                Transform cap = transform.Find("ButtonCap") ?? transform.Find("Cap") ?? transform.Find("Visual") ?? transform.Find("Button_Cap");
                buttonCap = cap != null ? cap : transform;
            }

            if (buttonCap != null)
            {
                _initialCapPos = new Vector3(buttonCap.localPosition.x, unpressedHeight, buttonCap.localPosition.z);
                _pressedCapPos = new Vector3(buttonCap.localPosition.x, Mathf.Max(minPressedLocalY, unpressedHeight - pressDepth), buttonCap.localPosition.z);
                buttonCap.localPosition = _initialCapPos;
            }

            if (activationManager == null)
            {
                activationManager = Object.FindAnyObjectByType<FactoryActivationManager>();
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (buttonRenderer == null && buttonCap != null)
            {
                buttonRenderer = buttonCap.GetComponent<Renderer>();
            }

            SetupVisualAppearance();
            SetupInteractableUI();
            CleanupLegacyPromptObjects();
        }

        private void Start()
        {
            if (buttonCap != null && !_isLatched)
            {
                buttonCap.localPosition = _initialCapPos;
            }
        }

        private void SetupVisualAppearance()
        {
            if (buttonRenderer == null) return;

            Color capColor = (playerNumber == 1) ? polyCapColor : ollyCapColor;

            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = capColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", capColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.75f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.25f);
            buttonRenderer.material = mat;
        }

        private void SetupInteractableUI()
        {
            PromptTargetPlayer target = (playerNumber == 1) ? PromptTargetPlayer.PolyOnly : PromptTargetPlayer.OllyOnly;
            string label = (playerNumber == 1) ? "Slam Tombol (Poly)" : "Slam Tombol (Olly)";

            _interactUI = InteractableUI.EnsureAttached(gameObject, ActionPromptType.GroundSlam, label, maxPromptDistance);
            if (_interactUI != null)
            {
                _interactUI.TargetPlayer = target;
                _interactUI.PromptOffset = promptOffset;
                _interactUI.enabled = true;
            }
        }

        private void CleanupLegacyPromptObjects()
        {
            // Hapus atau sembunyikan objek teks 3D manual warisan jika ada di hierarki scene
            Transform legacyBadge = transform.Find("Badge_SlamPrompt");
            if (legacyBadge != null)
            {
                legacyBadge.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Dipanggil saat pemain melakukan Ground Slam (PlayerSlam.cs) di atas tombol ini.
        /// </summary>
        public void OnSlammed()
        {
            if (_isLatched) return;

            _isLatched = latchWhenPressed;

            if (slamSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(slamSound);
            }

            if (slamParticles != null)
            {
                slamParticles.Play();
            }

            if (buttonRenderer != null)
            {
                if (pressedMaterial != null)
                {
                    buttonRenderer.material = pressedMaterial;
                }
                else
                {
                    buttonRenderer.material.color = latchedCapColor;
                    if (buttonRenderer.material.HasProperty("_BaseColor"))
                        buttonRenderer.material.SetColor("_BaseColor", latchedCapColor);
                }
            }

            // Sembunyikan badge UI saat tombol sudah terkunci
            if (_interactUI != null)
            {
                _interactUI.enabled = false;
            }

            if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);
            _moveCoroutine = StartCoroutine(MoveCapRoutine(_pressedCapPos));

            if (activationManager != null)
            {
                if (playerNumber == 1) activationManager.SetPlayer1Button(true);
                else activationManager.SetPlayer2Button(true);
            }

            OnSlamTriggered?.Invoke();
            Debug.Log($"<color=green>[FactoryPressureButton]</color> Tombol P{playerNumber} '{gameObject.name}' BERHASIL DI-SLAM & TERKUNCI TURUN!");
        }

        public void ResetButton()
        {
            _isLatched = false;
            if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);
            _moveCoroutine = StartCoroutine(MoveCapRoutine(_initialCapPos));

            SetupVisualAppearance();

            if (_interactUI != null)
            {
                _interactUI.enabled = true;
            }

            if (activationManager != null)
            {
                if (playerNumber == 1) activationManager.SetPlayer1Button(false);
                else activationManager.SetPlayer2Button(false);
            }
        }

        private IEnumerator MoveCapRoutine(Vector3 targetPos)
        {
            if (buttonCap == null) yield break;

            while (Vector3.Distance(buttonCap.localPosition, targetPos) > 0.002f)
            {
                buttonCap.localPosition = Vector3.Lerp(buttonCap.localPosition, targetPos, Time.deltaTime * pressSpeed);
                yield return null;
            }
            buttonCap.localPosition = targetPos;
            _moveCoroutine = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isLatched || other == null) return;

            PlayerSlam slam = other.GetComponent<PlayerSlam>() ?? other.GetComponentInParent<PlayerSlam>();
            if (slam != null && slam.IsSlamming)
            {
                OnSlammed();
                return;
            }

            CharacterController cc = other.GetComponent<CharacterController>() ?? other.GetComponentInParent<CharacterController>();
            if (cc != null && cc.velocity.y < slamVelocityThreshold)
            {
                OnSlammed();
                return;
            }

            if (allowStepActivation)
            {
                if (other.CompareTag("Player") || other.GetComponentInParent<BasePlayerController>() != null)
                {
                    OnSlammed();
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_isLatched || collision == null) return;

            PlayerSlam slam = collision.gameObject.GetComponent<PlayerSlam>() ?? collision.gameObject.GetComponentInParent<PlayerSlam>();
            if (slam != null && slam.IsSlamming)
            {
                OnSlammed();
                return;
            }

            Rigidbody rb = collision.gameObject.GetComponent<Rigidbody>() ?? collision.gameObject.GetComponentInParent<Rigidbody>();
            if (rb != null && rb.linearVelocity.y < slamVelocityThreshold)
            {
                OnSlammed();
                return;
            }

            if (allowStepActivation)
            {
                if (collision.gameObject.CompareTag("Player") || collision.gameObject.GetComponentInParent<BasePlayerController>() != null)
                {
                    OnSlammed();
                }
            }
        }
    }
}
