using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Meneruskan benturan dari child collider bilah pendulum ke komponen induk SwingingPendulumObstacle.
    /// </summary>
    public class PendulumBobRelay : MonoBehaviour
    {
        [SerializeField] private SwingingPendulumObstacle owner;

        private void Awake()
        {
            if (owner == null) owner = GetComponentInParent<SwingingPendulumObstacle>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (owner != null && collision != null && collision.contactCount > 0)
            {
                owner.HandleBobImpact(collision.collider, collision.GetContact(0).point);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (owner != null)
            {
                owner.HandleBobImpact(other, transform.position);
            }
        }
    }
}
