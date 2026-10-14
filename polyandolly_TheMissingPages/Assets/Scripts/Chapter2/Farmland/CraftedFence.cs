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

        [Header("Snapping")]
        [SerializeField] private float snapDuration = 0.25f;

        /// <summary>
        /// Snap ke soket sisi pagar lahan dengan interpolasi halus SmoothStep (Chapter 1 style).
        /// </summary>
        public void SnapToSocket(Transform socketTransform, System.Action onComplete = null)
        {
            isSnapped = true;
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
#if UNITY_6000_0_OR_NEWER
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
#else
                _rb.velocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
#endif
            }

            StartCoroutine(SnapRoutine(socketTransform, onComplete));
        }

        private System.Collections.IEnumerator SnapRoutine(Transform socketTransform, System.Action onComplete)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / snapDuration);
                t = t * t * (3f - 2f * t);

                Vector3 targetPos = socketTransform != null ? socketTransform.position : startPos;
                Quaternion targetRot = socketTransform != null ? socketTransform.rotation : startRot;

                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            if (socketTransform != null)
            {
                transform.SetParent(socketTransform, true);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }

            // Visual feedback warna pagar terpasang rapi
            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = new Color(0.6f, 0.42f, 0.24f); // Kayu terawat
            }

            onComplete?.Invoke();
        }
    }
}
