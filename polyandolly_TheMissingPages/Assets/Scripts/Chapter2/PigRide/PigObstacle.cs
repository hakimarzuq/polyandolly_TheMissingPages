using UnityEngine;

namespace Chapter2.PigRide
{
    public enum ObstacleHeightType
    {
        Low,   // Balok rendah (Bisa dilompati oleh Player 2)
        High   // Balok tinggi (Harus dihindari dengan ganti jalur oleh Player 1)
    }

    /// <summary>
    /// Balok rintangan di sepanjang 3 jalur rel babi.
    /// Jika babi menabrak balok tinggi, atau balok rendah saat tidak melompat, babi akan crash.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PigObstacle : MonoBehaviour
    {
        [Header("Obstacle Type")]
        [Tooltip("Jenis rintangan: Low (bisa dilompati) atau High (harus dihindari).")]
        [SerializeField] private ObstacleHeightType heightType = ObstacleHeightType.Low;

        public ObstacleHeightType HeightType => heightType;

        private void OnTriggerEnter(Collider other)
        {
            if (other != null) HandleCollision(other.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision != null && collision.gameObject != null) HandleCollision(collision.gameObject);
        }

        private void HandleCollision(GameObject otherObj)
        {
            if (otherObj == null) return;

            PigMountController pig = otherObj.GetComponent<PigMountController>() ?? otherObj.GetComponentInParent<PigMountController>();
            if (pig != null && pig.IsMounted)
            {
                // Jika balok tinggi -> langsung crash
                if (heightType == ObstacleHeightType.High)
                {
                    pig.Crash();
                }
                // Jika balok rendah -> crash jika babi sedang berada di tanah (tidak melompat)
                else if (heightType == ObstacleHeightType.Low)
                {
                    if (pig.IsGrounded)
                    {
                        pig.Crash();
                    }
                }
            }
        }
    }
}
