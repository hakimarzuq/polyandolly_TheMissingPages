using UnityEngine;

namespace Chapter3.Conveyor
{
    /// <summary>
    /// Trigger deteksi pemain di depan pendorong conveyor.
    /// </summary>
    public class FactoryPusherTrigger : MonoBehaviour
    {
        [SerializeField] private FactoryConveyorAndPusher pusherManager;

        private void Awake()
        {
            if (pusherManager == null) pusherManager = GetComponentInParent<FactoryConveyorAndPusher>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                if (pusherManager != null)
                {
                    pusherManager.TriggerPusher(other.gameObject);
                }
            }
        }
    }
}
