using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Chapter1.Common;
using Chapter4.Catapult;
using Chapter5.SurfaceVolume;
using Chapter5.VacuumFinale;
using Chapter5.Ending;

namespace Chapter4.AreaPerimeter
{
    /// <summary>
    /// Manajer sentral 4 fase Chapter 4 Revisi (Keliling & Luas + Menara Kincir & Klimaks Vacuum Finale).
    /// Mendukung teleport non-sekuensial Developer Mode antar checkpoint, menyembunyikan HUD pojok kiri atas setelah selesai menghitung Luas,
    /// membuka Jembatan ke Pulau 4 setelah Fase 3 selesai, serta mengalirkan daya kincir ke Mesin Vacuum saat Fase 4 selesai.
    /// </summary>
    [DisallowMultipleComponent]
    public class Chapter4PhaseController : MonoBehaviour
    {
        public static Chapter4PhaseController Instance { get; private set; }

        [Header("3 Phases Awal (Kebun, Sumur, Kolam Segitiga)")]
        [SerializeField] private List<Chapter4PhaseInstance> phases = new List<Chapter4PhaseInstance>();

        [Header("Checkpoints per Fase")]
        [SerializeField] private SimpleCheckpoint checkpointPhase1;
        [SerializeField] private SimpleCheckpoint checkpointPhase2;
        [SerializeField] private SimpleCheckpoint checkpointPhase3;
        [SerializeField] private SimpleCheckpoint checkpointPhase4;

        [Header("Jembatan Gerbang Fase 3 -> Pulau 4")]
        [SerializeField] private GameObject portalToChapter5;
        [SerializeField] private GameObject tunnelLockBarrier;
        [SerializeField] private TextMeshPro tunnelStatusText;

        [Header("Fase 1b (Sumur Desa di Pulau 1)")]
        [SerializeField] private Chapter4PhaseInstance phase1Well;
        [SerializeField] private GameObject bridge1To2Barrier;

        [Header("Fase 2 (Jembatan Atap Prisma Segitiga)")]
        [SerializeField] private Chapter5PhaseInstance phase2Bridge;

        [Header("Fase 3 (Katapel Pelontar Bola Kardus ke Pulau 4)")]
        [SerializeField] private CatapultPhaseController phase3Catapult;

        [Header("Fase 4 (Menara Kincir & Klimaks Vacuum Finale)")]
        [SerializeField] private Chapter5PhaseInstance phase4Windmill;
        [SerializeField] private Chapter5VacuumPowerCable vacuumPowerCable;
        [SerializeField] private Chapter5VacuumController vacuumController;
        [SerializeField] private TheMissingPagesItem missingPagesItem;
        [SerializeField] private VictoryEndingManager victoryEndingManager;

        [Header("HUD Overlay")]
        [SerializeField] private bool showHUD = false;

        private int _activePhaseIndex = 0;
        private Vector3 _barrierClosedLocalPos;
        private bool _barrierInitPosRecorded;
        private bool _bridge1BarrierOpened;
        private Vector3 _bridge1BarrierClosedPos;
        private bool _bridge1PosRecorded;
        private bool _tunnelUnlocked;
        private Coroutine _barrierRoutine;

        public void ConfigureRedesignedPhases(
            Chapter4PhaseInstance wellOnIsland1,
            Chapter5PhaseInstance coveredBridgePhase2,
            CatapultPhaseController catapultPhase3,
            GameObject barrier1To2 = null)
        {
            phase1Well = wellOnIsland1;
            phase2Bridge = coveredBridgePhase2;
            phase3Catapult = catapultPhase3;
            bridge1To2Barrier = barrier1To2;
        }

        public int ActivePhaseIndex => _activePhaseIndex;
        public Chapter4PhaseInstance ActivePhase =>
            (phases != null && _activePhaseIndex >= 0 && _activePhaseIndex < phases.Count) ? phases[_activePhaseIndex] : null;
        public bool IsHudCurrentlyShowing => false;
        public Chapter5PhaseInstance Phase4Windmill => phase4Windmill;
        public Chapter5VacuumController VacuumController => vacuumController;
        public VictoryEndingManager VictoryEndingManager => victoryEndingManager;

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

        public void ConfigurePhase4Finale(
            SimpleCheckpoint cp4,
            Chapter5PhaseInstance windmillPhase,
            Chapter5VacuumPowerCable cable,
            Chapter5VacuumController vacuum,
            TheMissingPagesItem sacredPages,
            VictoryEndingManager ending)
        {
            checkpointPhase4 = cp4;
            phase4Windmill = windmillPhase;
            vacuumPowerCable = cable;
            vacuumController = vacuum;
            missingPagesItem = sacredPages;
            victoryEndingManager = ending;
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
            if (bridge1To2Barrier != null)
            {
                _bridge1BarrierClosedPos = bridge1To2Barrier.transform.localPosition;
                _bridge1PosRecorded = true;
                bridge1To2Barrier.SetActive(true);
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
            if (checkpointPhase4 != null)
            {
                checkpointPhase4.OnCheckpointActivated.RemoveListener(HandleCp4);
                checkpointPhase4.OnCheckpointActivated.AddListener(HandleCp4);
            }
            if (phase1Well != null)
            {
                phase1Well.OnPhaseStateChanged -= HandlePhaseStateChanged;
                phase1Well.OnPhaseStateChanged += HandlePhaseStateChanged;
                phase1Well.OnPhaseCompleted -= HandleWellOnIsland1Completed;
                phase1Well.OnPhaseCompleted += HandleWellOnIsland1Completed;
            }
            if (phase2Bridge != null)
            {
                phase2Bridge.OnPhaseStateChanged -= HandlePhase2BridgeStateChanged;
                phase2Bridge.OnPhaseStateChanged += HandlePhase2BridgeStateChanged;
            }
            if (phase3Catapult != null)
            {
                phase3Catapult.OnPhaseStateChanged -= HandlePhase3CatapultStateChanged;
                phase3Catapult.OnPhaseStateChanged += HandlePhase3CatapultStateChanged;
                phase3Catapult.OnPhaseCompleted -= HandlePhase3CatapultCompleted;
                phase3Catapult.OnPhaseCompleted += HandlePhase3CatapultCompleted;
            }
            if (phase4Windmill != null)
            {
                phase4Windmill.OnPhaseStateChanged -= HandlePhase4StateChanged;
                phase4Windmill.OnPhaseStateChanged += HandlePhase4StateChanged;
                phase4Windmill.OnPhaseCompleted -= HandlePhase4Completed;
                phase4Windmill.OnPhaseCompleted += HandlePhase4Completed;
            }

            BindDynamicNpcStudyPages();
        }

        private void BindDynamicNpcStudyPages()
        {
            Chapter4PhaseInstance p1 = (phases != null && phases.Count > 0) ? phases[0] : null;
            if (p1 != null && p1.PhaseNpc != null)
            {
                p1.PhaseNpc.SetDynamicInitialPageResolver(() =>
                {
                    if (p1.CurrentState == PhaseProgressState.Completed && phase1Well != null) return 2; // Lingkaran (Sumur)
                    if (p1.CurrentState == PhaseProgressState.AreaStep ||
                        p1.CurrentState == PhaseProgressState.AnimatingWater) return 1; // Persegi Panjang
                    return 0; // Persegi
                });
            }

            if (phase2Bridge != null && phase2Bridge.PhaseNpc != null)
            {
                phase2Bridge.PhaseNpc.SetDynamicInitialPageResolver(() =>
                    (phase2Bridge.CurrentState == Chapter5PhaseState.SurfaceAreaStep ||
                     phase2Bridge.CurrentState == Chapter5PhaseState.AnimatingShell) ? 1 : 0);
            }

            if (phase3Catapult != null && phase3Catapult.PhaseNpc != null)
            {
                phase3Catapult.PhaseNpc.SetDynamicInitialPageResolver(() =>
                {
                    var st = phase3Catapult.CurrentState;
                    if (st == CatapultPhaseState.Step2_BalokArea || st == CatapultPhaseState.AnimatingBalok) return 1;
                    if (st >= CatapultPhaseState.Step3_BallArea) return 2;
                    return 0;
                });
            }

            if (phase4Windmill != null && phase4Windmill.PhaseNpc != null)
            {
                phase4Windmill.PhaseNpc.SetDynamicInitialPageResolver(() =>
                {
                    var st = phase4Windmill.CurrentState;
                    if (st == Chapter5PhaseState.VolumeStep || st == Chapter5PhaseState.AnimatingFill) return 1;
                    if (st >= Chapter5PhaseState.BladeAreaStep) return 2;
                    return 0;
                });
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
            if (checkpointPhase4 != null) checkpointPhase4.OnCheckpointActivated.RemoveListener(HandleCp4);
            if (phase1Well != null)
            {
                phase1Well.OnPhaseStateChanged -= HandlePhaseStateChanged;
                phase1Well.OnPhaseCompleted -= HandleWellOnIsland1Completed;
            }
            if (phase2Bridge != null)
            {
                phase2Bridge.OnPhaseStateChanged -= HandlePhase2BridgeStateChanged;
            }
            if (phase3Catapult != null)
            {
                phase3Catapult.OnPhaseStateChanged -= HandlePhase3CatapultStateChanged;
                phase3Catapult.OnPhaseCompleted -= HandlePhase3CatapultCompleted;
            }
            if (phase4Windmill != null)
            {
                phase4Windmill.OnPhaseStateChanged -= HandlePhase4StateChanged;
                phase4Windmill.OnPhaseCompleted -= HandlePhase4Completed;
            }
        }

        private void HandleCp1() => NotifyEnteredPhase(0);
        private void HandleCp2() => NotifyEnteredPhase(1);
        private void HandleCp3() => NotifyEnteredPhase(2);
        private void HandleCp4() => NotifyEnteredPhase(3);

        public void NotifyEnteredPhase(int phaseIdx)
        {
            int maxIdx = phase4Windmill != null ? Mathf.Max(3, phases != null ? phases.Count : 3) : (phases != null ? phases.Count - 1 : 0);
            if (phaseIdx < 0 || phaseIdx > maxIdx) return;
            _activePhaseIndex = phaseIdx;
        }

        private void HandlePhase2BridgeStateChanged(Chapter5PhaseInstance phase)
        {
            if (phase == null) return;
            if (phase.CurrentState != Chapter5PhaseState.LockedByNpc &&
                phase.CurrentState != Chapter5PhaseState.Completed)
            {
                _activePhaseIndex = 1;
            }
        }

        private void HandlePhase3CatapultStateChanged(CatapultPhaseController catapult)
        {
            if (catapult == null) return;
            if (catapult.CurrentState != CatapultPhaseState.LockedByNpc &&
                catapult.CurrentState != CatapultPhaseState.Completed)
            {
                _activePhaseIndex = 2;
            }
        }

        private void HandlePhase3CatapultCompleted(CatapultPhaseController catapult)
        {
            if (IsTunnelUnlocked())
            {
                UnlockAndLiftTunnelBarrier();
            }
            RefreshTunnelStatusLabel();
        }

        private void HandleWellOnIsland1Completed(Chapter4PhaseInstance wellPhase)
        {
            if (bridge1To2Barrier != null && !_bridge1BarrierOpened)
            {
                _bridge1BarrierOpened = true;
                StartCoroutine(LiftSimpleBarrierRoutine(bridge1To2Barrier, _bridge1BarrierClosedPos));
            }
            RefreshTunnelStatusLabel();
        }

        private System.Collections.IEnumerator LiftSimpleBarrierRoutine(GameObject barrier, Vector3 closedPos)
        {
            if (barrier == null) yield break;
            foreach (var col in barrier.GetComponentsInChildren<Collider>(true))
                if (col != null) col.enabled = false;
            Vector3 target = closedPos + Vector3.down * 3.2f;
            float dur = 0.9f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                barrier.transform.localPosition = Vector3.LerpUnclamped(closedPos, target, 1f - Mathf.Pow(1f - u, 3f));
                yield return null;
            }
            barrier.transform.localPosition = target;
            barrier.SetActive(false);
        }

        private void HandlePhase4StateChanged(Chapter5PhaseInstance phase)
        {
            if (phase == null) return;
            if (phase.CurrentState != Chapter5PhaseState.LockedByNpc &&
                phase.CurrentState != Chapter5PhaseState.Completed)
            {
                _activePhaseIndex = 3;
            }
        }

        private void HandlePhase4Completed(Chapter5PhaseInstance phase)
        {
            if (phase == null) return;
            if (vacuumPowerCable != null)
            {
                vacuumPowerCable.ActivatePowerFlow(() =>
                {
                    if (vacuumController != null)
                        vacuumController.EnablePowerFromWindmill();
                });
            }
            else if (vacuumController != null)
            {
                vacuumController.EnablePowerFromWindmill();
            }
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

            // Saat Kebun di Pulau 1 selesai, otomatis buka tantangan Penutup Sumur di Pulau 1!
            if (phase.PhaseIndex == 0 && phase1Well != null && !phase1Well.IsNpcUnlocked)
            {
                phase1Well.UnlockPhaseByNpc();
            }

            if (IsTunnelUnlocked())
            {
                if (portalToChapter5 != null) portalToChapter5.SetActive(true);
                UnlockAndLiftTunnelBarrier();
            }

            RefreshTunnelStatusLabel();
        }

        public bool IsTunnelUnlocked()
        {
            if (phase3Catapult != null) return phase3Catapult.IsCompleted;
            if (phases == null || phases.Count == 0) return true;
            if (AreAllPhasesCompleted()) return true;

            Chapter4PhaseInstance lastPhase = phases[phases.Count - 1];
            return lastPhase != null && lastPhase.CurrentState == PhaseProgressState.Completed;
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
                tunnelStatusText.text = "<color=#7CFF7C>JEMBATAN TERBUKA!\nLintasi jembatan menuju Menara Kincir Utama (Fase 4)!</color>";
            }
            else
            {
                tunnelStatusText.text = "<color=#FFD84D>GERBANG TERKUNCI</color>\nSelesaikan Kolam Ikan Segitiga dahulu!";
            }
        }
    }
}
