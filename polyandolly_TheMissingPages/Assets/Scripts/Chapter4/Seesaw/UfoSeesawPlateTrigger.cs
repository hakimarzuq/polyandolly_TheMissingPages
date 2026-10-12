using UnityEngine;

namespace Chapter4.Seesaw
{
    /// <summary>
    /// Trigger injak pada salah satu sisi pelat jungkat-jungkit (Kiri/Kanan).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UfoSeesawPlateTrigger : MonoBehaviour
    {
        [SerializeField] private UfoSeesawLever seesawMaster;
        [SerializeField] private bool isLeftSide = true;

        private void Awake()
        {
            if (seesawMaster == null) seesawMaster = GetComponentInParent<UfoSeesawLever>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (seesawMaster != null)
            {
                seesawMaster.RegisterOccupant(other, isLeftSide, true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (seesawMaster != null)
            {
                seesawMaster.RegisterOccupant(other, isLeftSide, false);
            }
        }
    }
}
