using System.Collections;
using UnityEngine;
using Chapter1.Common;

namespace Chapter3.CapsuleRide
{
    /// <summary>
    /// Gerbang palang berputar dengan simbol geometri.
    /// Berputar ke atas (Rotate Up) saat tombol bentuk yang cocok diinjak oleh pemain operator.
    /// </summary>
    public class RotatingBarrierGate : MonoBehaviour
    {
        [Header("Shape & Lane Config")]
        [SerializeField] private GeometryShapeType requiredShape = GeometryShapeType.Square;
        [SerializeField] private int onLane = 1; // 0 = Kiri, 1 = Tengah, 2 = Kanan

        [Header("Barrier Mechanical Arm")]
        [SerializeField] private Transform barrierArm;
        [SerializeField] private Collider barrierCollider;
        [SerializeField] private float openAngle = -90f; // Rotasi ke atas
        [SerializeField] private float rotateSpeed = 6f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip gateRotateSound;

        public GeometryShapeType RequiredShape => requiredShape;
        public int OnLane => onLane;
        public bool IsOpen => _isOpen;

        private bool _isOpen = false;
        private Quaternion _closedRot;
        private Quaternion _openRot;

        private void Awake()
        {
            if (barrierArm != null)
            {
                _closedRot = barrierArm.localRotation;
                _openRot = _closedRot * Quaternion.Euler(openAngle, 0f, 0f);
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        public void SetOpen(bool open)
        {
            if (_isOpen == open) return;
            _isOpen = open;

            if (gateRotateSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(gateRotateSound);
            }

            if (barrierCollider != null)
            {
                barrierCollider.enabled = !_isOpen;
            }

            Debug.Log($"[BarrierGate] Gerbang '{requiredShape}' di Jalur {onLane} status: {(open ? "TERBUKA (ROTATE UP)" : "TERTUTUP")}");
        }

        private void Update()
        {
            if (barrierArm != null)
            {
                Quaternion targetRot = _isOpen ? _openRot : _closedRot;
                barrierArm.localRotation = Quaternion.Slerp(barrierArm.localRotation, targetRot, Time.deltaTime * rotateSpeed);
            }
        }
    }
}
