using UnityEngine;

namespace Chapter4.Cannon
{
    /// <summary>
    /// Trigger masuk ke dalam moncong meriam atau stasiun kendali meriam.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class UfoCannonLaunchTrigger : MonoBehaviour
    {
        [SerializeField] private UfoHumanCannonController cannonController;
        [SerializeField] private bool isOperatorConsole = false;

        private void Awake()
        {
            if (cannonController == null) cannonController = GetComponentInParent<UfoHumanCannonController>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (cannonController == null) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                if (isOperatorConsole)
                {
                    cannonController.SetControlOperatorNear(true);
                }
                else
                {
                    cannonController.LoadPlayer(other.gameObject);
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (cannonController == null) return;

            if (other.CompareTag("Player") || other.name.ToLower().Contains("player"))
            {
                if (isOperatorConsole)
                {
                    cannonController.SetControlOperatorNear(false);
                }
            }
        }
    }
}
