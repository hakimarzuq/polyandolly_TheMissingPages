using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Chapter1.Common;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Manajer sentral 3 fase Chapter 4 Revisi (Keliling & Luas).
    /// Mendukung teleport non-sekuensial Developer Mode antar checkpoint, menyembunyikan HUD pojok kiri atas setelah selesai menghitung Luas,
    /// serta membuka Terowongan ke Chapter 5 Revisi setelah seluruh fase selesai.
    /// </summary>
    [DisallowMultipleComponent]
    public class Chapter4PhaseController : MonoBehaviour
    {
        public static Chapter4PhaseController Instance { get; private set; }

        [Header("3 Phases")]
        [SerializeField] private List<Chapter4PhaseInstance> phases = new List<Chapter4PhaseInstance>();

        [Header("Checkpoints per Fase")]
        [SerializeField] private SimpleCheckpoint checkpointPhase1;
        [SerializeField] private SimpleCheckpoint checkpointPhase2;
        [SerializeField] private SimpleCheckpoint checkpointPhase3;

        [Header("Terowongan Final ke Chapter 5 Revisi")]
        [SerializeField] private GameObject portalToChapter5;
        [SerializeField] private GameObject tunnelLockBarrier;
        [SerializeField] private TextMeshPro tunnelStatusText;

        [Header("HUD Overlay")]
        [SerializeField] private bool showHUD = false;

        private int _activePhaseIndex = 0;
        private Vector3 _barrierClosedLocalPos;
        private bool _barrierInitPosRecorded;
        private bool _tunnelUnlocked;
        private Coroutine _barrierRoutine;

        public int ActivePhaseIndex => _activePhaseIndex;
        public Chapter4PhaseInstance ActivePhase =>
            (phases != null && _activePhaseIndex >= 0 && _activePhaseIndex < phases.Count) ? phases[_activePhaseIndex] : null;
        public bool IsHudCurrentlyShowing => false;

        public void ConfigureController(
            List<Chapter4PhaseInstance> phaseList,
            SimpleCheckpoint cp1,
            SimpleCheckpoint cp2,
            SimpleCheckpoint cp3,
            GameObject portal,
            GameObject lockBarrier = null,
            TextMeshPro statusText = null)
        {
            phases = phaseList ?? new List<Chapter4PhaseInstance>();
            checkpointPhase1 = cp1;
            checkpointPhase2 = cp2;
            checkpointPhase3 = cp3;
            portalToChapter5 = portal;
            tunnelLockBarrier = lockBarrier;
            tunnelStatusText = statusText;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            if (portalToChapter5 == null)
            {
                portalToChapter5 = GameObject.Find("Tunnel_PortalCore") ?? GameObject.Find("Portal_To_SC_Chapter5-Revisi");
            }
            if (tunnelLockBarrier == null)
            {
                tunnelLockBarrier = GameObject.Find("Tunnel_WoodenBarrier");
            }
        }

        private void Start()
        {
            if (portalToChapter5 != null)
            {
                portalToChapter5.SetActive(true);
            }

            if (tunnelLockBarrier != null)
            {
                _barrierClosedLocalPos = tunnelLockBarrier.transform.localPosition;
                _barrierInitPosRecorded = true;
                tunnelLockBarrier.SetActive(true);
                SetBarrierCollidersEnabled(true);
            }

            BindListeners();
            _activePhaseIndex = 0;
            _tunnelUnlocked = IsTunnelUnlocked();
            if (_tunnelUnlocked && tunnelLockBarrier != null)
            {
                tunnelLockBarrier.transform.localPosition = _barrierClosedLocalPos + Vector3.up * 2.6f;
                SetBarrierCollidersEnabled(false);
            }
            RefreshTunnelStatusLabel();
        }

        private void OnDestroy()
        {
            UnbindListeners();
            if (Instance == this) Instance = null;
        }

        private void BindListeners()
        {
            if (phases != null)
            {
                for (int i = 0; i < phases.Count; i++)
                {
                    if (phases[i] == null) continue;
                    phases[i].OnPhaseStateChanged -= HandlePhaseStateChanged;
                    phases[i].OnPhaseStateChanged += HandlePhaseStateChanged;
                    phases[i].OnPhaseCompleted -= HandlePhaseCompleted;
                    phases[i].OnPhaseCompleted += HandlePhaseCompleted;
                }
            }

            if (checkpointPhase1 != null)
            {
                checkpointPhase1.OnCheckpointActivated.RemoveListener(HandleCp1);
                checkpointPhase1.OnCheckpointActivated.AddListener(HandleCp1);
            }
            if (checkpointPhase2 != null)
            {
                checkpointPhase2.OnCheckpointActivated.RemoveListener(HandleCp2);
                checkpointPhase2.OnCheckpointActivated.AddListener(HandleCp2);
            }
            if (checkpointPhase3 != null)
            {
                checkpointPhase3.OnCheckpointActivated.RemoveListener(HandleCp3);
                checkpointPhase3.OnCheckpointActivated.AddListener(HandleCp3);
            }
        }

        private void UnbindListeners()
        {
            if (phases != null)
            {
                for (int i = 0; i < phases.Count; i++)
                {
                    if (phases[i] == null) continue;
                    phases[i].OnPhaseStateChanged -= HandlePhaseStateChanged;
                    phases[i].OnPhaseCompleted -= HandlePhaseCompleted;
                }
            }
            if (checkpointPhase1 != null) checkpointPhase1.OnCheckpointActivated.RemoveListener(HandleCp1);
            if (checkpointPhase2 != null) checkpointPhase2.OnCheckpointActivated.RemoveListener(HandleCp2);
            if (checkpointPhase3 != null) checkpointPhase3.OnCheckpointActivated.RemoveListener(HandleCp3);
        }

        private void HandleCp1() => NotifyEnteredPhase(0);
        private void HandleCp2() => NotifyEnteredPhase(1);
        private void HandleCp3() => NotifyEnteredPhase(2);

        public void NotifyEnteredPhase(int phaseIdx)
        {
            if (phases == null || phaseIdx < 0 || phaseIdx >= phases.Count) return;
            _activePhaseIndex = phaseIdx;
        }

        private void HandlePhaseStateChanged(Chapter4PhaseInstance phase)
        {
            if (phase == null) return;
            if (phase.CurrentState != PhaseProgressState.LockedByNpc &&
                phase.CurrentState != PhaseProgressState.Completed)
            {
                _activePhaseIndex = phase.PhaseIndex;
            }

            if (!IsTunnelUnlocked() && _tunnelUnlocked)
            {
                _tunnelUnlocked = false;
                if (_barrierRoutine != null) { StopCoroutine(_barrierRoutine); _barrierRoutine = null; }
                if (tunnelLockBarrier != null && _barrierInitPosRecorded)
                {
                    tunnelLockBarrier.transform.localPosition = _barrierClosedLocalPos;
                    SetBarrierCollidersEnabled(true);
                }
                RefreshTunnelStatusLabel();
            }
        }

        private void HandlePhaseCompleted(Chapter4PhaseInstance phase)
        {
            if (phase == null) return;

            if (IsTunnelUnlocked())
            {
                if (portalToChapter5 != null) portalToChapter5.SetActive(true);
                UnlockAndLiftTunnelBarrier();
            }

            RefreshTunnelStatusLabel();
        }

        public bool IsTunnelUnlocked()
        {
            if (phases == null || phases.Count == 0) return true;
            if (AreAllPhasesCompleted()) return true;

            // Terowongan Chapter 5 tepat berada di belakang Fase 3 (Kolam Ikan Segitiga)
            Chapter4PhaseInstance pondPhase = phases[phases.Count - 1];
            return pondPhase != null && pondPhase.CurrentState == PhaseProgressState.Completed;
        }

        public bool AreAllPhasesCompleted()
        {
            if (phases == null || phases.Count == 0) return false;
            for (int i = 0; i < phases.Count; i++)
            {
                if (phases[i] == null || phases[i].CurrentState != PhaseProgressState.Completed)
                {
                    return false;
                }
            }
            return true;
        }

        private void UnlockAndLiftTunnelBarrier()
        {
            if (_tunnelUnlocked) return;
            _tunnelUnlocked = true;

            if (tunnelLockBarrier == null) return;
            if (!_barrierInitPosRecorded)
            {
                _barrierClosedLocalPos = tunnelLockBarrier.transform.localPosition;
                _barrierInitPosRecorded = true;
            }
            SetBarrierCollidersEnabled(false);

            if (_barrierRoutine != null) StopCoroutine(_barrierRoutine);
            _barrierRoutine = StartCoroutine(LiftTunnelBarrierRoutine());
        }

        private System.Collections.IEnumerator LiftTunnelBarrierRoutine()
        {
            if (tunnelLockBarrier == null) yield break;

            AudioSource sfx = GetComponent<AudioSource>();
            if (sfx == null)
            {
                sfx = gameObject.AddComponent<AudioSource>();
            }
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            AudioClip openClip = Chapter4AudioSynth.GetPhaseCompleteClip();
            if (openClip != null) sfx.PlayOneShot(openClip, 0.75f);
            Vector3 startPos = tunnelLockBarrier.transform.localPosition;
            Vector3 targetPos = _barrierClosedLocalPos + Vector3.up * 2.6f;
            float duration = 0.85f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                tunnelLockBarrier.transform.localPosition = Vector3.LerpUnclamped(startPos, targetPos, ease);
                yield return null;
            }

            tunnelLockBarrier.transform.localPosition = targetPos;
            _barrierRoutine = null;
        }

        private void SetBarrierCollidersEnabled(bool enabled)
        {
            if (tunnelLockBarrier == null) return;
            foreach (Collider col in tunnelLockBarrier.GetComponentsInChildren<Collider>(true))
            {
                if (col != null) col.enabled = enabled;
            }
        }

        private void RefreshTunnelStatusLabel()
        {
            if (tunnelStatusText == null) return;
            if (IsTunnelUnlocked() || tunnelLockBarrier == null)
            {
                tunnelStatusText.text = "<color=#7CFF7C>TEROWONGAN TERBUKA!\nMasuk ke dalam untuk menuju Chapter 5 Revisi!</color>";
            }
            else
            {
                tunnelStatusText.text = "<color=#FFD84D>GERBANG TERKUNCI</color>\nSelesaikan Kolam Ikan Segitiga dahulu!";
            }
        }
    }
}
