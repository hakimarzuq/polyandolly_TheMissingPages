using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.NetFolding
{
    public enum NetShapeType
    {
        Cube,
        TriangularPrism
    }

    /// <summary>
    /// Pengendali jaring-jaring geometri terartikulasi dengan engsel (Hinged Panels).
    /// - Kubus (6 sisi): Alas, Kiri, Kanan, Depan, Belakang, dan Tutup Atas bertingkat.
    /// - Prisma Segitiga (5 sisi): Alas, Sisi Miring Kiri & Kanan, Segitiga Depan & Belakang.
    /// Masing-masing panel melipat secara fisik dan matematis dari 2D menjadi bentuk 3D.
    /// </summary>
    public class GeometricNet : MonoBehaviour
    {
        [Header("Shape Config")]
        [SerializeField] private NetShapeType shapeType = NetShapeType.Cube;
        [Range(0f, 100f)]
        [SerializeField] private float foldProgress = 0f; // 0% (Datar) sampai 100% (Terlipat penuh)

        [Header("Cube Hinges (6 Sisi)")]
        [SerializeField] private Transform hingeLeft;
        [SerializeField] private Transform hingeRight;
        [SerializeField] private Transform hingeFront;
        [SerializeField] private Transform hingeBack;
        [SerializeField] private Transform hingeTopLid; // Menempel di ujung dinding depan

        [Header("Prism Hinges (5 Sisi)")]
        [SerializeField] private Transform hingeSlopeLeft;
        [SerializeField] private Transform hingeSlopeRight;
        [SerializeField] private Transform hingeTriangleFront;
        [SerializeField] private Transform hingeTriangleBack;

        [Header("Visual Feedback & Seams")]
        [SerializeField] private GameObject foldCreasesVisual;
        [SerializeField] private GameObject solid3DVisual;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip foldingCreakSound;

        [Header("Events")]
        public UnityEvent<float> OnFoldProgressChanged;
        public UnityEvent OnNetFullyFolded;

        public NetShapeType ShapeType => shapeType;
        public float FoldProgress => foldProgress;
        public bool IsFolded => foldProgress >= 100f;

        private float _currentVisualProgress = 0f;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            ApplyFoldAngle(foldProgress);
        }

        private void Update()
        {
            // Animasi transisi lipatan halus
            if (Mathf.Abs(_currentVisualProgress - foldProgress) > 0.1f)
            {
                _currentVisualProgress = Mathf.MoveTowards(_currentVisualProgress, foldProgress, Time.deltaTime * 65f);
                ApplyFoldAngle(_currentVisualProgress);
            }
        }

        /// <summary>
        /// Tambah progres lipatan (dipanggil dari mini-game slider).
        /// </summary>
        public void AddFoldProgress(float amount)
        {
            if (IsFolded) return;

            foldProgress = Mathf.Clamp(foldProgress + amount, 0f, 100f);
            OnFoldProgressChanged?.Invoke(foldProgress);

            if (foldingCreakSound != null && audioSource != null)
            {
                audioSource.pitch = 0.9f + (foldProgress / 100f) * 0.3f;
                audioSource.PlayOneShot(foldingCreakSound);
            }

            Debug.Log($"[GeometricNet] '{gameObject.name}' progres lipatan bertambah: {foldProgress:F1}%");

            if (foldProgress >= 100f)
            {
                CompleteFolding();
            }
        }

        /// <summary>
        /// Terapkan rotasi fisik pada masing-masing engsel panel sesuai persentase progres.
        /// </summary>
        public void ApplyFoldAngle(float progressPercent)
        {
            float t = Mathf.Clamp01(progressPercent / 100f);

            if (shapeType == NetShapeType.Cube)
            {
                // Kubus: Tiap dinding melipat 90 derajat dari posisi datar (0 -> 90)
                float wallAngle = Mathf.Lerp(0f, 90f, t);

                if (hingeLeft != null)
                    hingeLeft.localRotation = Quaternion.Euler(0f, 0f, wallAngle);

                if (hingeRight != null)
                    hingeRight.localRotation = Quaternion.Euler(0f, 0f, -wallAngle);

                if (hingeFront != null)
                    hingeFront.localRotation = Quaternion.Euler(-wallAngle, 0f, 0f);

                if (hingeBack != null)
                    hingeBack.localRotation = Quaternion.Euler(wallAngle, 0f, 0f);

                // Tutup Atas melipat 90 derajat relatif terhadap dinding depan
                if (hingeTopLid != null)
                    hingeTopLid.localRotation = Quaternion.Euler(-wallAngle, 0f, 0f);
            }
            else if (shapeType == NetShapeType.TriangularPrism)
            {
                // Prisma Segitiga: Sisi miring melipat ~51.3 derajat, dinding segitiga melipat 90 derajat
                float slopeAngle = Mathf.Lerp(0f, 51.34f, t);
                float triangleWallAngle = Mathf.Lerp(0f, 90f, t);

                if (hingeSlopeLeft != null)
                    hingeSlopeLeft.localRotation = Quaternion.Euler(0f, 0f, slopeAngle);

                if (hingeSlopeRight != null)
                    hingeSlopeRight.localRotation = Quaternion.Euler(0f, 0f, -slopeAngle);

                if (hingeTriangleFront != null)
                    hingeTriangleFront.localRotation = Quaternion.Euler(-triangleWallAngle, 0f, 0f);

                if (hingeTriangleBack != null)
                    hingeTriangleBack.localRotation = Quaternion.Euler(triangleWallAngle, 0f, 0f);
            }
        }

        private void CompleteFolding()
        {
            Debug.Log($"[GeometricNet] '{gameObject.name}' TELAH 100% SELESAI DILIPAT MENJADI BENTUK 3D!");
            ApplyFoldAngle(100f);

            if (solid3DVisual != null)
            {
                solid3DVisual.SetActive(true);
            }

            OnNetFullyFolded?.Invoke();
        }
    }
}
