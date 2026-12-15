using UnityEngine;
using TMPro;
using Chapter3.CapsuleRide;
using PolyAndOlly.VFX;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// Gerbang Jawaban untuk Fase 3 Dual Coaster (Panel Es Ch2_IceAnswerBarrier Menutupi 3 Jalur).
    /// Tetap padat dan menampilkan teks jawaban hingga ditabrak kapsul pemain,
    /// lalu retak dan hancur berkeping-keping (Voronoi fracture) dengan suara es pecah Ch2_CrackedIceBoulder.
    /// </summary>
    public class Fase2AnswerGate : MonoBehaviour
    {
        [Header("Lane & Shape Info")]
        [SerializeField] private int onLane = 1;
        [SerializeField] private BangunRuangType currentAnswerShape = BangunRuangType.Kubus;

        [Header("Mechanical Arm (Legacy Support)")]
        [SerializeField] private Transform barrierArm;

        [Header("Ice Answer Barrier Visuals")]
        [SerializeField] private TMP_Text answerText;
        [SerializeField] private Renderer panelRenderer;
        [SerializeField] private IceBoulderFractureController iceFracture;
        [SerializeField] private GameObject intactBarrierVisual;
        [SerializeField] private Collider barrierTriggerCollider;

        [Header("Impact Fracture Detection")]
        [SerializeField] private GateVanishMode vanishMode = GateVanishMode.Jarak;
        [SerializeField] private float approachDistance = 18f;
        [SerializeField] private float vanishLeadTime = 2.4f;
        [SerializeField] private float transitionDuration = 0.5f;
        [Tooltip("Jarak tabrak kapsul (meter) untuk memicu retak dan hancur seketika.")]
        [SerializeField] private float impactTriggerDistance = 2.6f;
        [SerializeField] private CapsulePodVehicle targetPod;

        [Header("Audio (Legacy Fallback)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openSound;

        private bool _isOpen = false;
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

        public float GetEffectiveTriggerDistance()
        {
            return Mathf.Max(0.8f, impactTriggerDistance);
        }

        public void ApplyVanishSettings(GateVanishMode mode, float distance, float leadTime, float fadeDuration)
        {
            vanishMode = mode;
            approachDistance = Mathf.Max(0.5f, distance);
            vanishLeadTime = Mathf.Max(0.05f, leadTime);
            transitionDuration = Mathf.Max(0.05f, fadeDuration);
        }

        public void ConfigureFracture(IceBoulderFractureController fracture, GameObject intactVisual, Renderer rend, TMP_Text txt, Collider col)
        {
            iceFracture = fracture;
            intactBarrierVisual = intactVisual;
            panelRenderer = rend;
            answerText = txt;
            barrierTriggerCollider = col;
        }

        private void Awake()
        {
            if (barrierArm == null)
                barrierArm = transform.Find("Gate_Arm") ?? transform.Find("Arm_Pivot");
            if (answerText == null)
                answerText = GetComponentInChildren<TMP_Text>(true);
            if (iceFracture == null)
                iceFracture = GetComponent<IceBoulderFractureController>();
            if (intactBarrierVisual == null)
            {
                var found = transform.Find("IceAnswerBarrierVisual");
                intactBarrierVisual = found != null ? found.gameObject : gameObject;
            }
            if (panelRenderer == null && intactBarrierVisual != null)
                panelRenderer = intactBarrierVisual.GetComponentInChildren<Renderer>(true);
            if (barrierTriggerCollider == null)
                barrierTriggerCollider = GetComponent<Collider>();
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            if (iceFracture != null)
                iceFracture.SetCrackTiming(0.02f, 0.06f);

            FitAnswerTextBounds();
            UpdateVisualAppearance();
        }

        private void Start()
        {
            FitAnswerTextBounds();
            UpdateVisualAppearance();
        }

        private void FitAnswerTextBounds()
        {
            if (answerText == null) return;
            var rt = answerText.rectTransform;
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(6.8f, 1.8f);
            }
            answerText.alignment = TextAlignmentOptions.Center;
            answerText.textWrappingMode = TextWrappingModes.NoWrap;
            answerText.enableAutoSizing = true;
            answerText.fontSizeMin = 3.5f;
            answerText.fontSizeMax = 10.5f;
        }

        private void Update()
        {
            if (_isOpen || targetPod == null) return;

            Vector3 diff = targetPod.transform.position - transform.position;
            if (Mathf.Abs(diff.y) > 3.2f) return;

            Vector3 flatDiff = new Vector3(diff.x, 0f, diff.z);
            float dist = flatDiff.magnitude;
            if (dist <= Mathf.Max(0.8f, impactTriggerDistance))
            {
                TriggerImpactFracture(targetPod.transform.position);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isOpen || other == null) return;
            var pod = other.GetComponent<CapsulePodVehicle>() ?? other.GetComponentInParent<CapsulePodVehicle>();
            if (pod != null && (targetPod == null || pod == targetPod))
            {
                TriggerImpactFracture(pod.transform.position);
            }
        }

        public void SetTargetPod(CapsulePodVehicle pod)
        {
            targetPod = pod;
        }

        public void SetAnswer(BangunRuangType shape, int lane = -1)
        {
            currentAnswerShape = shape;
            if (lane >= 0) onLane = lane;
            UpdateVisualAppearance();
        }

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
                    _runtimePanelMat = Application.isPlaying ? panelRenderer.material : panelRenderer.sharedMaterial;
                    if (_runtimePanelMat != null && !Application.isPlaying)
                    {
                        _runtimePanelMat = new Material(_runtimePanelMat);
                        panelRenderer.sharedMaterial = _runtimePanelMat;
                    }
                }

                if (_runtimePanelMat != null)
                {
                    // Tetap solid/opaque bergaya es Ch2_CrackedIceBoulder dengan aksen warna bentuk tipis
                    Color icyTint = Color.Lerp(new Color(0.56f, 0.86f, 0.96f, 1f), _shapeTemplateColor, 0.32f);
                    icyTint.a = 1f;
                    _runtimePanelMat.color = icyTint;
                    if (_runtimePanelMat.HasProperty("_BaseColor"))
                        _runtimePanelMat.SetColor("_BaseColor", icyTint);
                    if (_runtimePanelMat.HasProperty("_EmissionColor"))
                        _runtimePanelMat.SetColor("_EmissionColor", _shapeTemplateColor * 0.14f);
                }
            }
        }

        public void TriggerOpenAnimation()
        {
            Vector3 impactOrigin = targetPod != null ? targetPod.transform.position : (transform.position - transform.forward * 2f);
            TriggerImpactFracture(impactOrigin);
        }

        public void TriggerImpactFracture(Vector3 impactOrigin)
        {
            if (_isOpen) return;
            _isOpen = true;

            if (barrierTriggerCollider != null)
                barrierTriggerCollider.enabled = false;

            if (answerText != null)
                answerText.gameObject.SetActive(false);

            if (iceFracture == null)
                iceFracture = GetComponent<IceBoulderFractureController>();

            if (iceFracture != null)
            {
                iceFracture.SetCrackTiming(0.02f, 0.06f);
                iceFracture.TriggerFracture(impactOrigin);
                return;
            }

            if (panelRenderer != null) panelRenderer.enabled = false;
            if (audioSource != null && openSound != null) audioSource.PlayOneShot(openSound);
        }

        public void ResetGate()
        {
            _isOpen = false;
            if (barrierTriggerCollider != null)
                barrierTriggerCollider.enabled = true;

            if (iceFracture != null)
                iceFracture.ResetFracture();

            if (panelRenderer != null)
                panelRenderer.enabled = true;

            if (answerText != null)
                answerText.gameObject.SetActive(true);

            UpdateVisualAppearance();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, GetEffectiveTriggerDistance());
        }
    }
}
