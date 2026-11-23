using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;
using Chapter5.Ending;
using Chapter5.VacuumFinale;

namespace Chapter5.SurfaceVolume
{
    /// <summary>
    /// Manajer sentral 3 Pulau Chapter 5 Revisi (Bukit Kincir Angin Penggilingan — Luas Permukaan & Volume Bangun Ruang):
    /// - Pulau 1 (Pos Kaki Bukit Kincir Angin): Rumah Merpati Pos (Kubus) -> Jembatan Kayu Kanan ke Pulau 2
    /// - Pulau 2: Bak Penampung Sekam Angin (Prisma Segitiga Siku-Siku) -> Jembatan Tanjakan ke Pulau 3
    /// - Pulau 3 (Puncak Bukit): Silo Penyimpanan Kincir Utama (Tabung) -> Gerbang Kayu Mekanis -> Meja Kerja Sobekan Kertas Keramat (Ending)
    /// </summary>
    [DisallowMultipleComponent]
    public class Chapter5PhaseController : MonoBehaviour
    {
        public static Chapter5PhaseController Instance { get; private set; }

        [Header("3 Phases (Kubus Rumah Merpati, Prisma Segitiga, Tabung Silo)")]
        [SerializeField] private List<Chapter5PhaseInstance> phases = new List<Chapter5PhaseInstance>();

        [Header("Checkpoints per Pulau")]
        [SerializeField] private SimpleCheckpoint checkpointPhase1;
        [SerializeField] private SimpleCheckpoint checkpointPhase2;
        [SerializeField] private SimpleCheckpoint checkpointPhase3;

        [Header("Akses Keluar Pulau & Finale")]
        [SerializeField] private Chapter5FoldingBridge bridge1To2;
        [SerializeField] private Chapter5FoldingBridge bridge2To3;
        [SerializeField] private Chapter5FoldingBridge finaleMechanicalGate;
        [SerializeField] private Chapter5VacuumPowerCable vacuumPowerCable;
        [SerializeField] private Chapter5VacuumController vacuumController;
        [SerializeField] private TheMissingPagesItem missingPagesItem;
        [SerializeField] private VictoryEndingManager victoryEndingManager;

        private int _activePhaseIndex;

        public int ActivePhaseIndex => _activePhaseIndex;
        public IReadOnlyList<Chapter5PhaseInstance> Phases => phases;
        public Chapter5PhaseInstance ActivePhase =>
            (phases != null && _activePhaseIndex >= 0 && _activePhaseIndex < phases.Count)
                ? phases[_activePhaseIndex]
                : null;
        public TheMissingPagesItem MissingPagesItem => missingPagesItem;
        public VictoryEndingManager VictoryEndingManager => victoryEndingManager;
        public Chapter5VacuumPowerCable VacuumPowerCable => vacuumPowerCable;
        public Chapter5VacuumController VacuumController => vacuumController;

        public void ConfigureController(
            List<Chapter5PhaseInstance> phaseList,
            SimpleCheckpoint cp1,
            SimpleCheckpoint cp2,
            SimpleCheckpoint cp3,
            Chapter5FoldingBridge b12,
            Chapter5FoldingBridge b23,
            Chapter5FoldingBridge gate3,
            TheMissingPagesItem sacredPage,
            VictoryEndingManager endingMgr,
            Chapter5VacuumPowerCable powerCable = null,
            Chapter5VacuumController vacuumCtrl = null)
        {
            phases = phaseList ?? new List<Chapter5PhaseInstance>();
            checkpointPhase1 = cp1;
            checkpointPhase2 = cp2;
            checkpointPhase3 = cp3;
            bridge1To2 = b12;
            bridge2To3 = b23;
            finaleMechanicalGate = gate3;
            missingPagesItem = sacredPage;
            victoryEndingManager = endingMgr;
            vacuumPowerCable = powerCable;
            vacuumController = vacuumCtrl;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }
        }

        private void Start()
        {
            BindListeners();
            _activePhaseIndex = 0;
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

        private void HandlePhaseStateChanged(Chapter5PhaseInstance phase)
        {
            if (phase == null) return;
            if (phase.CurrentState != Chapter5PhaseState.LockedByNpc &&
                phase.CurrentState != Chapter5PhaseState.Completed)
            {
                _activePhaseIndex = phase.PhaseIndex;
            }
        }

        private void HandlePhaseCompleted(Chapter5PhaseInstance phase)
        {
            if (phase == null) return;
            if (phase.PhaseIndex + 1 < phases.Count)
            {
                _activePhaseIndex = phase.PhaseIndex + 1;
            }

            // Klimaks Fase 3 (Menara Kincir Utama Tabung): alirkan daya lewat kabel menuju Mesin Vacuum Kardus!
            if (phase.SolidType == Chapter5SolidType.CylinderSilo)
            {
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
        }

        public bool AreAllPhasesCompleted()
        {
            if (phases == null || phases.Count == 0) return false;
            for (int i = 0; i < phases.Count; i++)
            {
                if (phases[i] == null || phases[i].CurrentState != Chapter5PhaseState.Completed)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
