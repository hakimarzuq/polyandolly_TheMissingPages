using UnityEngine;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Trigger garis finish untuk mengakhiri balapan babi dan memunculkan kembali pemain.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PigFinishLine : MonoBehaviour
    {
        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            PigMountController pig = other.GetComponent<PigMountController>() ?? other.GetComponentInParent<PigMountController>();
            if (pig != null && pig.IsMounted)
            {
                pig.Finish();
            }
        }
    }
}
