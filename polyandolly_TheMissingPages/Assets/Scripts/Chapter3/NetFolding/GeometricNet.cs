using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.NetFolding
{
    public enum NetShapeType
    {
        Cuboid,             // Balok Panjang (Pondasi Rumah, misal Z = 3.5, X = 2.0, Y = 2.0)
        Cube,               // Kubus 1:1:1 (Backward compatibility)
        TriangularPrism,    // Prisma Segitiga (Atap Rumah)
        Cylinder,           // Tabung (Pilar Jembatan & Badan Menara Istana)
        Cone,               // Kerucut (Atap Menara Istana)
        SquarePyramid       // Limas Segiempat (Pengecoh)
    }

    [System.Serializable]
    public class FoldPiece
    {
        public Transform piece;
        public Vector3 flatPos;
        public Vector3 foldedPos;
        public Quaternion flatRot = Quaternion.identity;
        public Quaternion foldedRot = Quaternion.identity;
    }

    /// <summary>
    /// Pengendali jaring-jaring geometri terartikulasi dengan engsel (Hinged Panels).
    /// - Balok / Cuboid: Alas, Kiri, Kanan, Depan, Belakang, dan Tutup Atas melipat KE ATAS (+Y) 90°.
    /// - Prisma Segitiga: Alas, Sisi Miring Kiri & Kanan (0° -> 51.34°), Segitiga Depan & Belakang (0° -> 90°).
    /// - Memastikan engsel dinding kiri dan kanan melipat ke atas membentuk dinding vertikal, BUKAN tembus ke bawah meja.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class GeometricNet : MonoBehaviour
    {
        [Header("Shape Config")]
        [Tooltip("Jenis bangun ruang 3D dari jaring-jaring ini (Cuboid, Cube, atau TriangularPrism).")]
        [SerializeField] private NetShapeType shapeType = NetShapeType.Cuboid;

        [Tooltip("Proporsi dimensi balok (Lebar X, Tinggi Y, Panjang Z). Default: (2.0, 2.0, 3.6).")]
        [SerializeField] private Vector3 shapeDimensions = new Vector3(2.0f, 2.0f, 3.6f);

        [Header("Beam / Rectangular Cuboid Proportions (Chapter 3 Standard)")]
        [Tooltip("Dimensi alas balok: Lebar X = 2.0, Tebal Y = 0.05, Panjang Z = 3.6.")]
        [SerializeField] private Vector3 basePanelDimensions = new Vector3(2.0f, 0.05f, 3.6f);

        [Tooltip("Dimensi dinding samping (Kiri/Kanan): Panjang Z = 3.6, Tinggi Y = 2.0.")]
        [SerializeField] private Vector2 sideWallDimensions = new Vector2(3.6f, 2.0f);

        [Tooltip("Dimensi dinding depan/belakang: Lebar X = 2.0, Tinggi Y = 2.0.")]
        [SerializeField] private Vector2 frontBackWallDimensions = new Vector2(2.0f, 2.0f);

        [Tooltip("Dimensi penutup atas balok: Lebar X = 2.0, Panjang Z = 3.6.")]
        [SerializeField] private Vector2 topLidDimensions = new Vector2(2.0f, 3.6f);

        [Tooltip("Persentase progres lipatan saat ini (0% = Datar 2D, 100% = Terlipat Penuh 3D).")]
        [Range(0f, 100f)]
        [SerializeField] private float foldProgress = 0f;

        [Tooltip("Kecepatan interpolasi visual lipatan engsel (% per detik).")]
        [SerializeField] private float visualFoldSpeed = 75f;

        [Tooltip("Sudut lipat penuh dinding balok/kubus dan segitiga prisma (derajat). Default: 90°.")]
        [SerializeField] private float fullWallFoldAngle = 90f;

        [Tooltip("Sudut lipat penuh atap miring prisma segitiga (derajat). Melewati 90° agar kedua sisi miring bertemu di puncak (180° - 51.34° = 128.66°). Default: 128.66°.")]
        [SerializeField] private float fullPrismSlopeFoldAngle = 128.66f;

        [Header("Hinge Inversion / Upward (+Y) Fold Tuning")]
        [Tooltip("Invers arah putar engsel kiri agar melipat ke atas (+Y).")]
        [SerializeField] private bool invertLeftHinge = false;

        [Tooltip("Invers arah putar engsel kanan agar melipat ke atas (+Y).")]
        [SerializeField] private bool invertRightHinge = false;

        [Tooltip("Invers arah putar engsel depan agar melipat ke atas (+Y).")]
        [SerializeField] private bool invertFrontHinge = false;

        [Tooltip("Invers arah putar engsel belakang agar melipat ke atas (+Y).")]
        [SerializeField] private bool invertBackHinge = false;

        [Header("Cuboid / Cube Hinges (6 Sisi)")]
        [SerializeField] private Transform hingeLeft;
        [SerializeField] private Transform hingeRight;
        [SerializeField] private Transform hingeFront;
        [SerializeField] private Transform hingeBack;
        [SerializeField] private Transform hingeTopLid;

        [Header("Prism Hinges (5 Sisi)")]
        [SerializeField] private Transform hingeSlopeLeft;
        [SerializeField] private Transform hingeSlopeRight;
        [SerializeField] private Transform hingeTriangleFront;
        [SerializeField] private Transform hingeTriangleBack;

        [Header("Chain-Roll Hinges (Cylinder & Cone)")]
        [SerializeField] private Transform chainAnchorHinge;
        [SerializeField] private float fullAnchorFoldAngle = 90f;
        [SerializeField] private float fullChainStepAngle = 24f;
        [SerializeField] private List<Transform> leftChainHinges = new List<Transform>();
        [SerializeField] private List<Transform> rightChainHinges = new List<Transform>();

        [Header("Square Pyramid Hinges (4 Sisi)")]
        [SerializeField] private Transform hingeNorth;
        [SerializeField] private Transform hingeSouth;
        [SerializeField] private Transform hingeEast;
        [SerializeField] private Transform hingeWest;
        [SerializeField] private float fullPyramidFoldAngle = 122f;

        [Header("Piece-Based Net Folding (Legacy Fallback)")]
        [SerializeField] private List<FoldPiece> foldPieces = new List<FoldPiece>();
        [SerializeField] private Transform hingeTopCircle;
        [SerializeField] private Transform hingeBottomCircle;

        [Header("Visual Feedback & Solid Object")]
        [SerializeField] private GameObject foldCreasesVisual;
        [SerializeField] private GameObject solid3DVisual;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip foldingCreakSound;

        [Header("Events")]
        public UnityEvent<float> OnFoldProgressChanged = new UnityEvent<float>();
        public UnityEvent OnNetFullyFolded = new UnityEvent();

        public NetShapeType ShapeType => shapeType;
        public Vector3 ShapeDimensions => shapeDimensions;
        public float FoldProgress => foldProgress;
        public bool IsFolded => foldProgress >= 100f;
        public GameObject Solid3DVisual => solid3DVisual;

        private const float CompletionSnapThreshold = 99.95f;
        private float _currentVisualProgress = 0f;

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            ApplyFoldAngle(foldProgress);
        }

        private void Update()
        {
            if (Mathf.Abs(_currentVisualProgress - foldProgress) > 0.1f)
            {
                _currentVisualProgress = Mathf.MoveTowards(_currentVisualProgress, foldProgress, Time.deltaTime * visualFoldSpeed);
                ApplyFoldAngle(_currentVisualProgress);
            }
        }

        /// <summary>
        /// Menambahkan progres lipatan (dipanggil dari mini-game timing).
        /// Mendukung step-based 1/3 (+33.333336%) sehingga 3x sukses hijau menghasilkan tepat 100.0%.
        /// </summary>
        public void AddFoldProgress(float amount)
        {
            if (IsFolded) return;

            float nextProgress = foldProgress + amount;
            if (nextProgress >= CompletionSnapThreshold)
            {
                foldProgress = 100f;
            }
            else
            {
                foldProgress = Mathf.Clamp(nextProgress, 0f, 100f);
            }

            OnFoldProgressChanged?.Invoke(foldProgress);

            if (foldingCreakSound != null && audioSource != null)
            {
                audioSource.pitch = 0.9f + (foldProgress / 100f) * 0.3f;
                audioSource.PlayOneShot(foldingCreakSound);
            }

            Debug.Log($"<color=cyan>[GeometricNet]</color> '{gameObject.name}' ({shapeType}) progres: {foldProgress:F1}%");

            if (foldProgress >= 100f)
            {
                CompleteFolding();
            }
        }

        /// <summary>
        /// Menerapkan rotasi engsel fisik sesuai persentase progres.
        /// Rotasi dihitung agar dinding melipat KE ATAS (+Y) menjauhi meja.
        /// </summary>
        public void ApplyFoldAngle(float progressPercent)
        {
            float t = Mathf.Clamp01(progressPercent / 100f);

            if (shapeType == NetShapeType.Cuboid || shapeType == NetShapeType.Cube)
            {
                float wallAngle = Mathf.Lerp(0f, fullWallFoldAngle, t);

                // Dinding Kiri (Z-axis rotation, negatif melipat ke atas +Y)
                if (hingeLeft != null)
                {
                    float angle = invertLeftHinge ? wallAngle : -wallAngle;
                    hingeLeft.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                // Dinding Kanan (Z-axis rotation, positif melipat ke atas +Y)
                if (hingeRight != null)
                {
                    float angle = invertRightHinge ? -wallAngle : wallAngle;
                    hingeRight.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                // Dinding Depan (X-axis rotation)
                if (hingeFront != null)
                {
                    float angle = invertFrontHinge ? wallAngle : -wallAngle;
                    hingeFront.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }

                // Dinding Belakang (X-axis rotation)
                if (hingeBack != null)
                {
                    float angle = invertBackHinge ? -wallAngle : wallAngle;
                    hingeBack.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }

                // Tutup Atas (melipat horizontal di atas dinding)
                if (hingeTopLid != null)
                {
                    hingeTopLid.localRotation = Quaternion.Euler(-wallAngle, 0f, 0f);
                }
            }
            else if (shapeType == NetShapeType.TriangularPrism)
            {
                float slopeAngle = Mathf.Lerp(0f, fullPrismSlopeFoldAngle, t);
                float triangleWallAngle = Mathf.Lerp(0f, fullWallFoldAngle, t);

                if (hingeSlopeLeft != null)
                {
                    float angle = invertLeftHinge ? slopeAngle : -slopeAngle;
                    hingeSlopeLeft.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                if (hingeSlopeRight != null)
                {
                    float angle = invertRightHinge ? -slopeAngle : slopeAngle;
                    hingeSlopeRight.localRotation = Quaternion.Euler(0f, 0f, angle);
                }

                if (hingeTriangleFront != null)
                {
                    float angle = invertFrontHinge ? triangleWallAngle : -triangleWallAngle;
                    hingeTriangleFront.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }

                if (hingeTriangleBack != null)
                {
                    float angle = invertBackHinge ? -triangleWallAngle : triangleWallAngle;
                    hingeTriangleBack.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }
            }
            else if (shapeType == NetShapeType.SquarePyramid &&
                     (hingeNorth != null || hingeSouth != null || hingeEast != null || hingeWest != null))
            {
                float pyrAngle = Mathf.Lerp(0f, fullPyramidFoldAngle, t);
                if (hingeNorth != null) hingeNorth.localRotation = Quaternion.Euler(-pyrAngle, 0f, 0f);
                if (hingeSouth != null) hingeSouth.localRotation = Quaternion.Euler(pyrAngle, 0f, 0f);
                if (hingeEast != null)  hingeEast.localRotation  = Quaternion.Euler(0f, 0f, pyrAngle);
                if (hingeWest != null)  hingeWest.localRotation  = Quaternion.Euler(0f, 0f, -pyrAngle);
            }
            else if ((shapeType == NetShapeType.Cylinder || shapeType == NetShapeType.Cone) &&
                     (chainAnchorHinge != null ||
                      (leftChainHinges != null && leftChainHinges.Count > 0) ||
                      (rightChainHinges != null && rightChainHinges.Count > 0)))
            {
                if (chainAnchorHinge != null)
                {
                    float anchorAngle = Mathf.Lerp(0f, fullAnchorFoldAngle, t);
                    chainAnchorHinge.localRotation = Quaternion.Euler(anchorAngle, 0f, 0f);
                }

                float stepAngle = Mathf.Lerp(0f, fullChainStepAngle, t);
                ApplyChainRotations(leftChainHinges, -stepAngle);
                ApplyChainRotations(rightChainHinges, stepAngle);

                if (hingeTopCircle != null)
                {
                    float angle = Mathf.Lerp(0f, 90f, t);
                    hingeTopCircle.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }
                if (hingeBottomCircle != null)
                {
                    float angle = Mathf.Lerp(0f, -90f, t);
                    hingeBottomCircle.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }
            }
            else if (shapeType == NetShapeType.Cylinder || shapeType == NetShapeType.Cone || (foldPieces != null && foldPieces.Count > 0))
            {
                if (foldPieces != null)
                {
                    for (int i = 0; i < foldPieces.Count; i++)
                    {
                        var p = foldPieces[i];
                        if (p != null && p.piece != null)
                        {
                            p.piece.localPosition = Vector3.Lerp(p.flatPos, p.foldedPos, t);
                            p.piece.localRotation = Quaternion.Slerp(p.flatRot, p.foldedRot, t);
                        }
                    }
                }

                if (hingeTopCircle != null)
                {
                    float angle = Mathf.Lerp(0f, 90f, t);
                    hingeTopCircle.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }
                if (hingeBottomCircle != null)
                {
                    float angle = Mathf.Lerp(0f, -90f, t);
                    hingeBottomCircle.localRotation = Quaternion.Euler(angle, 0f, 0f);
                }
            }
        }

        private static void ApplyChainRotations(List<Transform> hinges, float zAngle)
        {
            if (hinges == null) return;
            Quaternion rot = Quaternion.Euler(0f, 0f, zAngle);
            for (int i = 0; i < hinges.Count; i++)
            {
                if (hinges[i] != null)
                {
                    hinges[i].localRotation = rot;
                }
            }
        }

        /// <summary>
        /// Menyelesaikan pelipatan jaring secara instan (100%).
        /// </summary>
        public void CompleteFolding()
        {
            foldProgress = 100f;
            _currentVisualProgress = 100f;
            ApplyFoldAngle(100f);

            if (foldCreasesVisual != null)
            {
                foldCreasesVisual.SetActive(false);
            }

            if (solid3DVisual != null)
            {
                solid3DVisual.SetActive(true);
            }

            Debug.Log($"<color=green>[GeometricNet]</color> '{gameObject.name}' ({shapeType}) SELESAI 100% TERLIPAT!");
            OnNetFullyFolded?.Invoke();
        }

        public List<FoldPiece> FoldPieces => foldPieces;
        public void SetFoldPieces(List<FoldPiece> pieces) { foldPieces = pieces; }
        public void SetLidHinges(Transform top, Transform bottom) { hingeTopCircle = top; hingeBottomCircle = bottom; }
        public void SetChainHinges(Transform anchor, float anchorFoldAngle, float chainStepAngle, List<Transform> leftHinges, List<Transform> rightHinges)
        {
            chainAnchorHinge = anchor;
            fullAnchorFoldAngle = anchorFoldAngle;
            fullChainStepAngle = chainStepAngle;
            leftChainHinges = leftHinges ?? new List<Transform>();
            rightChainHinges = rightHinges ?? new List<Transform>();
        }
        public void SetPyramidHinges(Transform north, Transform south, Transform east, Transform west, float foldAngle)
        {
            hingeNorth = north;
            hingeSouth = south;
            hingeEast = east;
            hingeWest = west;
            fullPyramidFoldAngle = foldAngle;
        }
        public void SetSolidVisual(GameObject solid) { solid3DVisual = solid; }
        public void SetCreasesVisual(GameObject creases) { foldCreasesVisual = creases; }
        public void SetShapeType(NetShapeType type) { shapeType = type; }
        public void SetShapeDimensions(Vector3 dims) { shapeDimensions = dims; }
    }
}
