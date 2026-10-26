using System;
using System.Collections;
using UnityEngine;

namespace Chapter3.HouseAssembly
{
    public enum HousePartType
    {
        Window,
        Door
    }

    /// <summary>
    /// Bagian rumah (Jendela / Pintu) yang dapat diangkat dengan Telekinesis Olly
    /// dan di-snap ke soket rumah pada balok (Beam).
    /// Mengadopsi mekanisme snapping halus seperti GeometricStone di Chapter 1.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class HousePart : MonoBehaviour
    {
        [Header("Part Type")]
        [SerializeField] private HousePartType partType = HousePartType.Window;
        [SerializeField] private bool isSnapped;

        [Header("Snap Animation")]
        [Tooltip("Durasi animasi lerp meluncur ke soket.")]
        [SerializeField] private float snapDuration = 0.25f;

        public HousePartType PartType => partType;
        public bool IsSnapped => isSnapped;
        public void SetPartType(HousePartType type) => partType = type;

        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void SnapToSocket(Transform socketTransform, Action onComplete = null)
        {
            isSnapped = true;
            if (_rb == null) _rb = GetComponent<Rigidbody>();

            if (!_rb.isKinematic)
            {
#if UNITY_6000_0_OR_NEWER
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
#else
                _rb.velocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
#endif
            }
            _rb.isKinematic = true;
            _rb.useGravity = false;

            // Pastikan Olly melepaskan objek jika sedang dipegang
            var olly = FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
            if (olly != null && olly.HeldRigidbody == _rb)
            {
                olly.NotifyObjectSnapped(_rb);
            }

            // Jalankan animasi snapping jika objek aktif di hierarki dan game sedang berjalan
            if (gameObject.activeInHierarchy && Application.isPlaying)
            {
                StartCoroutine(SnapRoutine(socketTransform, onComplete));
            }
            else
            {
                transform.SetParent(socketTransform);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                ApplyVisualEffect();
                onComplete?.Invoke();
            }
        }

        private IEnumerator SnapRoutine(Transform socketTransform, Action onComplete)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            Vector3 targetPos = socketTransform.position;
            Quaternion targetRot = socketTransform.rotation;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / snapDuration);

                // Smooth step interpolation
                t = t * t * (3f - 2f * t);

                transform.position = Vector3.Lerp(startPos, targetPos, t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
                yield return null;
            }

            transform.position = targetPos;
            transform.rotation = targetRot;
            transform.SetParent(socketTransform, true);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            ApplyVisualEffect();
            onComplete?.Invoke();
        }

        private void ApplyVisualEffect()
        {
            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = (partType == HousePartType.Door)
                    ? new Color(0.45f, 0.25f, 0.1f)
                    : new Color(0.4f, 0.7f, 0.9f);
            }
        }
    }
}
