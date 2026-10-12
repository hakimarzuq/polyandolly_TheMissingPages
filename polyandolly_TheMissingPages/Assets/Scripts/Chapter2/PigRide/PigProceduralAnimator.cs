using UnityEngine;

namespace Chapter2.PigRide
{
    /// <summary>
    /// Animator prosedural untuk Babi (Kepala mengangguk & 4 Kaki mengayun lari).
    /// Berjalan otomatis saat babi bergerak / dinaiki pemain, dan memiliki animasi idle halus saat diam.
    /// </summary>
    public class PigProceduralAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PigMountController pigController;
        [SerializeField] private Transform pigHead;
        [SerializeField] private Transform frontLeftLeg;
        [SerializeField] private Transform frontRightLeg;
        [SerializeField] private Transform backLeftLeg;
        [SerializeField] private Transform backRightLeg;

        [Header("Running Leg Animation")]
        [Tooltip("Kecepatan ayunan kaki saat lari.")]
        [SerializeField] private float runLegSpeed = 16f;

        [Tooltip("Sudut maksimal ayunan kaki (derajat).")]
        [SerializeField] private float maxLegAngle = 35f;

        [Header("Head Bobbing Animation")]
        [Tooltip("Kecepatan anggukan kepala.")]
        [SerializeField] private float headBobSpeed = 12f;

        [Tooltip("Sudut maksimal anggukan kepala.")]
        [SerializeField] private float maxHeadAngle = 12f;

        [Header("Idle Animation (Saat Diam Menunggu)")]
        [SerializeField] private float idleBreatheSpeed = 2f;
        [SerializeField] private float idleHeadAngle = 4f;

        private Quaternion _headInitialRot;
        private Quaternion _flLegInitialRot;
        private Quaternion _frLegInitialRot;
        private Quaternion _blLegInitialRot;
        private Quaternion _brLegInitialRot;

        private void Awake()
        {
            if (pigController == null)
            {
                pigController = GetComponentInParent<PigMountController>();
            }

            if (pigHead != null) _headInitialRot = pigHead.localRotation;
            if (frontLeftLeg != null) _flLegInitialRot = frontLeftLeg.localRotation;
            if (frontRightLeg != null) _frLegInitialRot = frontRightLeg.localRotation;
            if (backLeftLeg != null) _blLegInitialRot = backLeftLeg.localRotation;
            if (backRightLeg != null) _brLegInitialRot = backRightLeg.localRotation;
        }

        private void Update()
        {
            bool isRunning = pigController != null && pigController.IsMounted;

            if (isRunning)
            {
                AnimateRunning();
            }
            else
            {
                AnimateIdle();
            }
        }

        private void AnimateRunning()
        {
            float time = Time.time;

            // 1. Ayunan Kaki (Diagonal Trot Pattern)
            float swing1 = Mathf.Sin(time * runLegSpeed) * maxLegAngle;
            float swing2 = Mathf.Sin(time * runLegSpeed + Mathf.PI) * maxLegAngle;

            if (frontLeftLeg != null)
                frontLeftLeg.localRotation = _flLegInitialRot * Quaternion.Euler(swing1, 0f, 0f);

            if (frontRightLeg != null)
                frontRightLeg.localRotation = _frLegInitialRot * Quaternion.Euler(swing2, 0f, 0f);

            if (backLeftLeg != null)
                backLeftLeg.localRotation = _blLegInitialRot * Quaternion.Euler(swing2, 0f, 0f);

            if (backRightLeg != null)
                backRightLeg.localRotation = _brLegInitialRot * Quaternion.Euler(swing1, 0f, 0f);

            // 2. Anggukan Kepala (Head Bobbing saat lari)
            if (pigHead != null)
            {
                float headBob = Mathf.Sin(time * headBobSpeed) * maxHeadAngle;
                float headTilt = Mathf.Cos(time * (headBobSpeed * 0.5f)) * 4f;
                pigHead.localRotation = _headInitialRot * Quaternion.Euler(headBob, headTilt, 0f);
            }
        }

        private void AnimateIdle()
        {
            float time = Time.time;

            // Kembalikan kaki ke posisi diam secara halus
            if (frontLeftLeg != null) frontLeftLeg.localRotation = Quaternion.Lerp(frontLeftLeg.localRotation, _flLegInitialRot, Time.deltaTime * 6f);
            if (frontRightLeg != null) frontRightLeg.localRotation = Quaternion.Lerp(frontRightLeg.localRotation, _frLegInitialRot, Time.deltaTime * 6f);
            if (backLeftLeg != null) backLeftLeg.localRotation = Quaternion.Lerp(backLeftLeg.localRotation, _blLegInitialRot, Time.deltaTime * 6f);
            if (backRightLeg != null) backRightLeg.localRotation = Quaternion.Lerp(backRightLeg.localRotation, _brLegInitialRot, Time.deltaTime * 6f);

            // Nafas idle kepala
            if (pigHead != null)
            {
                float idleAngle = Mathf.Sin(time * idleBreatheSpeed) * idleHeadAngle;
                pigHead.localRotation = _headInitialRot * Quaternion.Euler(idleAngle, 0f, 0f);
            }
        }
    }
}
