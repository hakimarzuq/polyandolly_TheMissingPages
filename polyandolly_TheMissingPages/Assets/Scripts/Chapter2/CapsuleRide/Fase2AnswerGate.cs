using System.Collections;
using UnityEngine;
using TMPro;
using Chapter3.CapsuleRide;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// Gerbang Jawaban untuk Fase 2 (Panel Tunggal Hologram Menutupi 3 Jalur).
    /// Berupa satu panel digital lebar polos (tanpa tiang penopang atau lengan mekanik) yang menutupi
    /// seluruh koridor ketiga lajur (Lajur Kiri, Tengah, Kanan).
    /// 
    /// Menampilkan teks nama bangun ruang jawaban yang harus dicari oleh partner (misal: "KUBUS").
    /// Ketika kapsul pemain mendekat (approachDistance <= 18m), material panel bertransisi secara halus
    /// menjadi hologram transparan bercahaya, sehingga kapsul dapat meluncur menembusnya dengan mulus.
    /// </summary>
    public class Fase2AnswerGate : MonoBehaviour
    {
        [Header("Lane & Shape Info")]
        [SerializeField] private int onLane = 1;
        [SerializeField] private BangunRuangType currentAnswerShape = BangunRuangType.Kubus;

        [Header("Mechanical Arm (Legacy Support)")]
        [SerializeField] private Transform barrierArm; // Nullable pada desain panel tunggal hologram

        [Header("Hologram Panel Visuals")]
        [SerializeField] private TMP_Text answerText;
        [SerializeField] private Renderer panelRenderer;
        [SerializeField] private float initialSolidAlpha = 0.85f;
        [SerializeField] private float transparentHologramAlpha = 0.12f;

        [Header("Approach Detection & Hologram Transition (Vanish Configuration)")]
        [SerializeField] private GateVanishMode vanishMode = GateVanishMode.Jarak;
        [Tooltip("Jarak deteksi pendekatan (meter) saat mode Jarak aktif.")]
        [SerializeField] private float approachDistance = 18f;
        [Tooltip("Waktu sebelum kapsul tiba saat panel jawaban mulai menghilang (detik) saat mode Waktu aktif.")]
        [SerializeField] private float vanishLeadTime = 2.4f;
        [SerializeField] private float transitionDuration = 0.5f;
        [SerializeField] private CapsulePodVehicle targetPod;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openSound;

        private bool _isOpen = false;
        private Coroutine _animCoroutine;
        private Material _runtimePanelMat;
        private Color _shapeTemplateColor = Color.cyan;

        public int OnLane => onLane;
        public BangunRuangType CurrentAnswerShape => currentAnswerShape;
        public bool IsOpen => _isOpen;
        public bool IsHologram => _isOpen;
        public Transform BarrierArm => barrierArm;
        public Renderer PanelRenderer => panelRenderer;
        public TMP_Text AnswerText => answerText;
        public GateVanishMode VanishMode => vanishMode;
        public float ApproachDistance => approachDistance;
        public float VanishLeadTime => vanishLeadTime;
        public float TransitionDuration => transitionDuration;

        /// <summary>
        /// Menghitung jarak efektif pemicu transisi berdasarkan mode (Jarak atau Waktu * Speed).
        /// </summary>
        public float GetEffectiveTriggerDistance()
        {
            if (vanishMode == GateVanishMode.Waktu && targetPod != null)
            {
                return Mathf.Max(0.5f, vanishLeadTime * targetPod.Speed);
            }
            return Mathf.Max(0.5f, approachDistance);
        }

        /// <summary>
        /// Mengatur konfigurasi jarak/waktu menghilang dari manager sentral.
        /// </summary>
        public void ApplyVanishSettings(GateVanishMode mode, float distance, float leadTime, float fadeDuration)
        {
            vanishMode = mode;
            approachDistance = Mathf.Max(0.5f, distance);
            vanishLeadTime = Mathf.Max(0.05f, leadTime);
            transitionDuration = Mathf.Max(0.05f, fadeDuration);
        }

        private void Awake()
        {
            if (barrierArm == null)
            {
                barrierArm = transform.Find("Gate_Arm") ?? transform.Find("Arm_Pivot");
            }

            if (answerText == null)
            {
                answerText = GetComponentInChildren<TMP_Text>();
            }

            if (panelRenderer == null)
            {
                panelRenderer = GetComponent<Renderer>();
                if (panelRenderer == null && barrierArm != null)
                {
                    var p = barrierArm.Find("Gate_Panel") ?? barrierArm.Find("AnswerPanel");
                    if (p != null) panelRenderer = p.GetComponent<Renderer>();
                }
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            SetupHologramMaterial();
            UpdateVisualAppearance();
        }

        private void Start()
        {
            SetupHologramMaterial();
            UpdateVisualAppearance();
        }

        private void SetupHologramMaterial()
        {
            if (panelRenderer == null) return;

            if (_runtimePanelMat == null)
            {
                _runtimePanelMat = Application.isPlaying ? panelRenderer.material : panelRenderer.sharedMaterial;
                if (_runtimePanelMat != null && !Application.isPlaying)
                {
                    _runtimePanelMat = new Material(_runtimePanelMat);
                    panelRenderer.sharedMaterial = _runtimePanelMat;
                }
            }

            if (_runtimePanelMat != null)
            {
                // Konfigurasi material agar siap melakukan rendering transparan URP
                _runtimePanelMat.SetFloat("_Surface", 1); // Transparent
                _runtimePanelMat.SetFloat("_Blend", 0);   // Alpha
                _runtimePanelMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _runtimePanelMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _runtimePanelMat.SetFloat("_ZWrite", 0);
                _runtimePanelMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                _runtimePanelMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _runtimePanelMat.EnableKeyword("_EMISSION");
            }
        }

        private void Update()
        {
            if (_isOpen || targetPod == null) return;

            // Periksa jarak ke kapsul pemain yang melaju di rel ini
            Vector3 diff = targetPod.transform.position - transform.position;
            float dist = diff.magnitude;

            float triggerDist = GetEffectiveTriggerDistance();

            // Pastikan kapsul berada di sisi pendekatan (belum lewat) dan dalam radius pemicu
            float forwardDot = Vector3.Dot(diff, transform.forward);
            if (dist <= triggerDist && forwardDot <= 1.5f)
            {
                TriggerOpenAnimation();
            }
        }

        /// <summary>
        /// Mengatur target pod yang dipantau gerbang ini untuk deteksi kedekatan.
        /// </summary>
        public void SetTargetPod(CapsulePodVehicle pod)
        {
            targetPod = pod;
        }

        /// <summary>
        /// Mengatur jawaban bangun ruang yang ditampilkan di gerbang ini.
        /// </summary>
        public void SetAnswer(BangunRuangType shape, int lane = -1)
        {
            currentAnswerShape = shape;
            if (lane >= 0) onLane = lane;
            UpdateVisualAppearance();
        }

        /// <summary>
        /// Memperbarui teks dan warna visual panel gerbang sesuai template bangun ruang.
        /// </summary>
        public void UpdateVisualAppearance()
        {
            string shapeName = BangunRuangMetadata.GetIndonesianName(currentAnswerShape);
            _shapeTemplateColor = BangunRuangMetadata.GetTemplateColor(currentAnswerShape);

            if (answerText != null)
            {
                answerText.text = $"<b>{shapeName.ToUpper()}</b>";
                answerText.color = Color.white;
            }

            if (panelRenderer != null)
            {
                if (_runtimePanelMat == null)
                {
                    SetupHologramMaterial();
                }

                if (_runtimePanelMat != null)
                {
                    Color panelCol = new Color(_shapeTemplateColor.r * 0.4f, _shapeTemplateColor.g * 0.6f, _shapeTemplateColor.b * 0.8f, _isOpen ? transparentHologramAlpha : initialSolidAlpha);
                    _runtimePanelMat.color = panelCol;
                    if (_runtimePanelMat.HasProperty("_BaseColor"))
                    {
                        _runtimePanelMat.SetColor("_BaseColor", panelCol);
                    }
                    if (_runtimePanelMat.HasProperty("_EmissionColor"))
                    {
                        _runtimePanelMat.SetColor("_EmissionColor", _shapeTemplateColor * 0.35f);
                    }
                }
            }
        }

        /// <summary>
        /// Memicu transisi material ke hologram transparan saat kapsul mendekat.
        /// </summary>
        public void TriggerOpenAnimation()
        {
            if (_isOpen) return;
            _isOpen = true;

            if (audioSource != null && openSound != null)
            {
                audioSource.PlayOneShot(openSound);
            }

            if (_animCoroutine != null) StopCoroutine(_animCoroutine);
            _animCoroutine = StartCoroutine(AnimateHologramFade());
        }

        private IEnumerator AnimateHologramFade()
        {
            float elapsed = 0f;
            float dur = Mathf.Max(0.1f, transitionDuration);

            Color baseTint = new Color(_shapeTemplateColor.r * 0.4f, _shapeTemplateColor.g * 0.6f, _shapeTemplateColor.b * 0.8f, 1.0f);
            Color neonEmission = new Color(0.2f, 0.9f, 1.0f) * 1.5f;

            Color textStartCol = answerText != null ? answerText.color : Color.white;
            Color textHoloCol = new Color(textStartCol.r, textStartCol.g, textStartCol.b, 0.4f);

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);

                float currentAlpha = Mathf.Lerp(initialSolidAlpha, transparentHologramAlpha, t);
                Color currentPanelColor = new Color(baseTint.r, baseTint.g, baseTint.b, currentAlpha);
                Color currentEmission = Color.Lerp(_shapeTemplateColor * 0.35f, neonEmission, Mathf.Sin(t * Mathf.PI));

                if (_runtimePanelMat != null)
                {
                    _runtimePanelMat.color = currentPanelColor;
                    if (_runtimePanelMat.HasProperty("_BaseColor")) _runtimePanelMat.SetColor("_BaseColor", currentPanelColor);
                    if (_runtimePanelMat.HasProperty("_EmissionColor")) _runtimePanelMat.SetColor("_EmissionColor", currentEmission);
                }

                if (answerText != null)
                {
                    answerText.color = Color.Lerp(textStartCol, textHoloCol, t);
                }

                yield return null;
            }

            // Keadaan akhir hologram
            Color finalPanelColor = new Color(baseTint.r, baseTint.g, baseTint.b, transparentHologramAlpha);
            Color finalEmission = _shapeTemplateColor * 0.25f;

            if (_runtimePanelMat != null)
            {
                _runtimePanelMat.color = finalPanelColor;
                if (_runtimePanelMat.HasProperty("_BaseColor")) _runtimePanelMat.SetColor("_BaseColor", finalPanelColor);
                if (_runtimePanelMat.HasProperty("_EmissionColor")) _runtimePanelMat.SetColor("_EmissionColor", finalEmission);
            }

            if (answerText != null)
            {
                answerText.color = textHoloCol;
            }

            _animCoroutine = null;
        }

        /// <summary>
        /// Mengembalikan gerbang ke kondisi tertutup (material solid, teks penuh).
        /// </summary>
        public void ResetGate()
        {
            _isOpen = false;
            if (_animCoroutine != null)
            {
                StopCoroutine(_animCoroutine);
                _animCoroutine = null;
            }

            UpdateVisualAppearance();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, GetEffectiveTriggerDistance());
        }
    }
}
