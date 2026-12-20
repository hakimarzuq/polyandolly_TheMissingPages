using System.Collections;
using Chapter1.Common;
using PolyAndOlly.Audio;
using PolyAndOlly.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace PolyAndOlly.ChapterFlow
{
    public enum ChapterPortalState
    {
        Dormant,
        Activating,
        Active
    }

    /// <summary>
    /// Pengendali portal akhir chapter lintas biome (Ch. 1–4).
    /// - Dormant: Bingkai terlihat (opsional), pusaran & trigger mati, label "BUTUH POTONGAN KERTAS".
    /// - Active: Setelah ChapterPaperFragmentPickup diambil, pusaran menyala & kedua pemain wajib masuk (2/2, solo-safe).
    /// </summary>
    public class ChapterPortalGate : MonoBehaviour
    {
        [Header("Biome & Target")]
        [SerializeField] private ChapterPortalBiome biome = ChapterPortalBiome.AridCanyon_Ch3;
        [SerializeField] private string targetSceneName = "SC_Chapter4-Revisi";
        [SerializeField] private bool startDormant = true;
        [SerializeField] private bool hideFrameWhileDormant = false;
        [SerializeField] private bool requireBothPlayers = true;

        [Header("Visual & Trigger References")]
        [SerializeField] private GameObject frameVisualRoot;
        [SerializeField] private GameObject vortexVisualRoot;
        [SerializeField] private Renderer vortexRenderer;
        [SerializeField] private Renderer archVortexBaseRenderer;
        [SerializeField] private Light portalLight;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private SceneTransitionTrigger transitionTrigger;
        [SerializeField] private Collider portalTriggerCollider;
        [SerializeField] private float activateAnimDuration = 0.75f;

        [Header("Events")]
        public UnityEvent OnPortalActivated;

        private ChapterPortalState _state = ChapterPortalState.Dormant;
        private Vector3 _vortexBaseScale = Vector3.one;
        private Coroutine _activateRoutine;

        public ChapterPortalState State => _state;
        public ChapterPortalBiome Biome => biome;
        public bool StartDormant => startDormant;
        public SceneTransitionTrigger TransitionTrigger => transitionTrigger;

        public void ConfigureReferences(
            ChapterPortalBiome portalBiome,
            string nextScene,
            GameObject frameRoot,
            GameObject vortexRoot,
            Renderer vortexDiscRend,
            Renderer vortexBaseRend,
            Light glowLight,
            TMP_Text label,
            SceneTransitionTrigger trigger,
            Collider trigCol,
            bool dormantAtStart = true,
            bool hideFrame = false,
            bool bothPlayers = true)
        {
            biome = portalBiome;
            targetSceneName = nextScene;
            frameVisualRoot = frameRoot;
            vortexVisualRoot = vortexRoot;
            vortexRenderer = vortexDiscRend;
            archVortexBaseRenderer = vortexBaseRend;
            portalLight = glowLight;
            statusLabel = label;
            transitionTrigger = trigger;
            portalTriggerCollider = trigCol;
            startDormant = dormantAtStart;
            hideFrameWhileDormant = hideFrame;
            requireBothPlayers = bothPlayers;

            if (transitionTrigger != null)
            {
                transitionTrigger.TargetSceneName = nextScene;
                transitionTrigger.RequireBothPlayers = bothPlayers;
                transitionTrigger.SetStatusLabel(label);
            }
        }

        private void Awake()
        {
            if (transitionTrigger == null) transitionTrigger = GetComponent<SceneTransitionTrigger>();
            if (portalTriggerCollider == null) portalTriggerCollider = GetComponent<Collider>();
            if (vortexVisualRoot != null) _vortexBaseScale = vortexVisualRoot.transform.localScale;

            var palette = ChapterPortalBiomePalette.GetDefault(biome);
            ChapterPortalVisualUtility.ApplyTint(vortexRenderer, palette.vortexTint);
            ChapterPortalVisualUtility.ApplyTint(archVortexBaseRenderer, palette.vortexTint);
            ChapterPortalVisualUtility.ApplyLight(portalLight, palette);

            if (transitionTrigger != null)
            {
                if (!string.IsNullOrWhiteSpace(targetSceneName))
                    transitionTrigger.TargetSceneName = targetSceneName;
                transitionTrigger.RequireBothPlayers = requireBothPlayers;
                transitionTrigger.SetStatusLabel(statusLabel);
            }
        }

        private void Start()
        {
            if (startDormant && _state == ChapterPortalState.Dormant)
            {
                SetDormantImmediate();
            }
            else if (!startDormant)
            {
                ActivatePortalImmediate();
            }
        }

        public void SetDormantImmediate()
        {
            if (_activateRoutine != null) { StopCoroutine(_activateRoutine); _activateRoutine = null; }
            _state = ChapterPortalState.Dormant;

            if (frameVisualRoot != null && hideFrameWhileDormant) frameVisualRoot.SetActive(false);
            else if (frameVisualRoot != null) frameVisualRoot.SetActive(true);

            if (vortexVisualRoot != null)
            {
                vortexVisualRoot.SetActive(false);
                vortexVisualRoot.transform.localScale = _vortexBaseScale;
            }
            if (archVortexBaseRenderer != null) archVortexBaseRenderer.enabled = false;
            if (portalLight != null) portalLight.enabled = false;

            if (transitionTrigger != null)
            {
                transitionTrigger.ResetTriggerState();
                transitionTrigger.enabled = false;
            }
            if (portalTriggerCollider != null) portalTriggerCollider.enabled = false;

            if (statusLabel != null)
            {
                statusLabel.text = "<color=#CFD8DC>BUTUH POTONGAN KERTAS</color>";
            }
        }

        public void ActivatePortal()
        {
            if (_state == ChapterPortalState.Active || _state == ChapterPortalState.Activating) return;
            if (!Application.isPlaying)
            {
                ActivatePortalImmediate();
                return;
            }

            if (_activateRoutine != null) StopCoroutine(_activateRoutine);
            _activateRoutine = StartCoroutine(ActivateRoutine());
        }

        public void ActivatePortalImmediate()
        {
            if (_activateRoutine != null) { StopCoroutine(_activateRoutine); _activateRoutine = null; }
            _state = ChapterPortalState.Active;

            if (frameVisualRoot != null) frameVisualRoot.SetActive(true);
            if (vortexVisualRoot != null)
            {
                vortexVisualRoot.SetActive(true);
                vortexVisualRoot.transform.localScale = _vortexBaseScale;
            }
            if (archVortexBaseRenderer != null) archVortexBaseRenderer.enabled = true;
            if (portalLight != null) portalLight.enabled = true;

            if (portalTriggerCollider != null) portalTriggerCollider.enabled = true;
            if (transitionTrigger != null)
            {
                transitionTrigger.enabled = true;
                transitionTrigger.ResetTriggerState();
            }

            OnPortalActivated?.Invoke();
        }

        private IEnumerator ActivateRoutine()
        {
            _state = ChapterPortalState.Activating;

            if (frameVisualRoot != null) frameVisualRoot.SetActive(true);
            if (vortexVisualRoot != null)
            {
                vortexVisualRoot.SetActive(true);
                vortexVisualRoot.transform.localScale = Vector3.zero;
            }
            if (archVortexBaseRenderer != null) archVortexBaseRenderer.enabled = true;
            if (portalLight != null) portalLight.enabled = true;

            var lib = AudioManager.Library;
            if (lib != null && lib.ch3PortalVortexLoop != null)
            {
                VFXManager.Play(VFXId.CheckpointConfetti, transform.position + Vector3.up * 1.5f, Vector3.up, 1.15f);
            }

            float elapsed = 0f;
            float dur = Mathf.Max(0.15f, activateAnimDuration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                // Sedikit overshoot ala pop-up karton Tearaway
                float overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.16f;
                if (vortexVisualRoot != null)
                    vortexVisualRoot.transform.localScale = _vortexBaseScale * (t * overshoot);
                yield return null;
            }

            _activateRoutine = null;
            ActivatePortalImmediate();
            Debug.Log($"<color=cyan>[ChapterPortalGate]</color> Portal '{gameObject.name}' AKTIF menuju '{targetSceneName}'!");
        }
    }
}
