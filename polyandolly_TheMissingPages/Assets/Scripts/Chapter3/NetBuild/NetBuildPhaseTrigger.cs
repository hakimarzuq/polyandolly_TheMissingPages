using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Trigger zona kedatangan pulau di Chapter 3 Revisi.
    /// Ketika pemain menaiki tangga ke Pulau Fase 2 atau menyeberangi jembatan ke Pulau Fase 3,
    /// trigger ini memberi tahu NetBuildPhaseController agar otomatis memulai fase tersebut
    /// dan memunculkan jaring-jaring di seluruh platformnya.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class NetBuildPhaseTrigger : MonoBehaviour
    {
        [SerializeField] private int targetPhaseIndex = 1;

        public int TargetPhaseIndex
        {
            get => targetPhaseIndex;
            set => targetPhaseIndex = value;
        }

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;

            BasePlayerController player = other.GetComponent<BasePlayerController>()
                ?? other.GetComponentInParent<BasePlayerController>()
                ?? other.transform.root.GetComponentInChildren<BasePlayerController>();

            bool isPlayer = player != null
                || other.CompareTag("Player")
                || other.name.Contains("Poly")
                || other.name.Contains("Olly");

            if (!isPlayer) return;

            if (NetBuildPhaseController.Instance != null)
            {
                NetBuildPhaseController.Instance.NotifyPlayerEnteredPhaseIsland(targetPhaseIndex);
            }
        }
    }
}
