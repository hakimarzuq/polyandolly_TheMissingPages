using UnityEngine;

namespace Chapter2.Farmland
{
    /// <summary>
    /// Pagar hasil cetakan mesin FenceCraftingMachine.
    /// Memiliki panjang tertentu dan dapat diangkat dengan Telekinesis (Player 1)
    /// untuk dipasang pada slot pagar keliling lahan.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CraftedFence : MonoBehaviour
    {
        [Header("Fence Specifications")]
        [SerializeField] private float length = 4f;
        [SerializeField] private bool isSnapped;

        public float Length => length;
        public bool IsSnapped => isSnapped;

        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void Initialize(float fenceLength)
        {
            length = fenceLength;
            // Atur skala visual balok pagar sesuai panjangnya (sumbu X = length)
            transform.localScale = new Vector3(length, 0.8f, 0.25f);
        }

        /// <summary>
        /// Snap ke soket sisi pagar lahan.
        /// </summary>
        public void SnapToSocket(Transform socketTransform)
        {
            isSnapped = true;
            _rb.isKinematic = true;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;

            transform.SetParent(socketTransform);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            // Visual feedback warna pagar terpasang rapi
            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = new Color(0.6f, 0.42f, 0.24f); // Kayu terawat
            }
        }
    }
}
