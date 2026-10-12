using UnityEngine;

namespace Chapter4.Battery
{
    /// <summary>
    /// Trigger injak pada salah satu pelat tutup baterai (Kiri/Kanan).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UfoBatteryDualStompTrigger : MonoBehaviour
    {
        [SerializeField] private UfoBatteryCuboidStation batteryStation;
        [SerializeField] private bool isLeftSide = true;

        private void Awake()
        {
            if (batteryStation == null) batteryStation = GetComponentInParent<UfoBatteryCuboidStation>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                if (batteryStation != null)
                {
                    batteryStation.SetLidState(isLeftSide, true);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                if (batteryStation != null)
                {
                    batteryStation.SetLidState(isLeftSide, false);
                }
            }
        }
    }
}
