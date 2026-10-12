using UnityEngine;

namespace Chapter3.HouseAssembly
{
    public enum HousePartType
    {
        Window,
        Door
    }

    /// <summary>
    /// Bagian rumah (Jendela / Pintu) yang dapat diangkat dengan Telekinesis (Player 1)
    /// dan di-snap ke soket rumah.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HousePart : MonoBehaviour
    {
        [Header("Part Type")]
        [SerializeField] private HousePartType partType = HousePartType.Window;
        [SerializeField] private bool isSnapped;

        public HousePartType PartType => partType;
        public bool IsSnapped => isSnapped;

        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void SnapToSocket(Transform socketTransform)
        {
            isSnapped = true;
            _rb.isKinematic = true;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;

            transform.SetParent(socketTransform);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            // Efek visual bagian rumah terpasang
            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = (partType == HousePartType.Door) ? new Color(0.45f, 0.25f, 0.1f) : new Color(0.4f, 0.7f, 0.9f);
            }
        }
    }
}
