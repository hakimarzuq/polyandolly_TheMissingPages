using UnityEngine;
using Chapter1.Common;

namespace Chapter1.GlassBridge
{
    /// <summary>
    /// Menampilkan model 3D bangun datar dari FBX di atas ubin kaca jembatan Squid Game.
    /// Dilengkapi normalisasi ukuran otomatis agar pas dengan ukuran ubin,
    /// serta fallback prosedural jika prefab tidak tersedia (misal di unit test).
    /// </summary>
    public class ShapeTileVisual : MonoBehaviour
    {
        [Header("Shape Configuration")]
        [SerializeField] private Geometry2DShapeType shapeType = Geometry2DShapeType.Square;
        [SerializeField] private float targetScaleDim = 0.82f;

        [Header("Visual Feedback Colors")]
        [SerializeField] private Color idleColor = new Color(0.15f, 0.85f, 1.0f, 0.95f);
        [SerializeField] private Color safeGreenColor = new Color(0.1f, 1.0f, 0.35f, 1.0f);
        [SerializeField] private Color shatteredColor = new Color(1.0f, 0.2f, 0.2f, 0.4f);

        [Header("Model Container")]
        [SerializeField] private GameObject currentModelInstance;

        private LineRenderer fallbackLine;
        private MeshRenderer[] cachedRenderers;

        public Geometry2DShapeType ShapeType => shapeType;
        public GameObject CurrentModelInstance => currentModelInstance;

        public void SetShapeModel(Geometry2DShapeType newShape, GameObject prefab, Color? glowColor = null)
        {
            shapeType = newShape;

            // Bersihkan model lama jika ada
            ClearModel();

            if (prefab != null)
            {
                if (fallbackLine != null) fallbackLine.enabled = false;

                // Instantiate prefab model FBX
                currentModelInstance = Instantiate(prefab, transform);
                currentModelInstance.name = $"ShapeModel_{newShape}";

                // Hapus semua Collider pada model agar tidak menghalangi pemain
                var cols = currentModelInstance.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (Application.isPlaying) Destroy(cols[i]);
                    else DestroyImmediate(cols[i]);
                }

                // Hitung bounds mesh untuk normalisasi ukuran ke targetScaleDim
                MeshFilter mf = currentModelInstance.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Vector3 size = mf.sharedMesh.bounds.size;
                    float maxDim = Mathf.Max(size.x, size.z);
                    float scale = (maxDim > 0.001f) ? (targetScaleDim / maxDim) : 0.4f;
                    currentModelInstance.transform.localScale = new Vector3(scale, scale, scale);

                    // Bounds min Y adalah ~ -0.02f dengan pivot di top face (Y = 0)
                    // Offset agar bagian bawah model duduk tepat di atas permukaan kaca (Y = 0.060m)
                    float bottomOffset = -mf.sharedMesh.bounds.min.y * scale;
                    currentModelInstance.transform.localPosition = new Vector3(0f, 0.062f + bottomOffset, 0f);
                }
                else
                {
                    currentModelInstance.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
                    currentModelInstance.transform.localPosition = new Vector3(0f, 0.070f, 0f);
                }

                currentModelInstance.transform.localRotation = Quaternion.identity;

                cachedRenderers = currentModelInstance.GetComponentsInChildren<MeshRenderer>(true);
            }
            else
            {
                // Fallback LineRenderer jika prefab null (misal pada unit test)
                SetupFallbackLine(newShape, glowColor ?? idleColor);
            }
        }

        public void SetShape(Geometry2DShapeType newShape, Color? customColor = null)
        {
            SetShapeModel(newShape, null, customColor);
        }

        private void SetupFallbackLine(Geometry2DShapeType newShape, Color col)
        {
            if (fallbackLine == null)
            {
                fallbackLine = GetComponent<LineRenderer>();
                if (fallbackLine == null) fallbackLine = gameObject.AddComponent<LineRenderer>();
            }

            fallbackLine.enabled = true;
            fallbackLine.useWorldSpace = false;
            fallbackLine.alignment = LineAlignment.TransformZ;
            fallbackLine.startWidth = 0.06f;
            fallbackLine.endWidth = 0.06f;
            fallbackLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fallbackLine.receiveShadows = false;
            fallbackLine.startColor = col;
            fallbackLine.endColor = col;

            Vector2[] pts = Geometry2DDatabase.Generate2DOutlinePoints(newShape, 0.75f);
            if (pts != null && pts.Length > 0)
            {
                fallbackLine.positionCount = pts.Length;
                for (int i = 0; i < pts.Length; i++)
                {
                    fallbackLine.SetPosition(i, new Vector3(pts[i].x, 0.065f, pts[i].y));
                }
            }
        }

        public void ClearModel()
        {
            if (currentModelInstance != null)
            {
                if (Application.isPlaying) Destroy(currentModelInstance);
                else DestroyImmediate(currentModelInstance);
                currentModelInstance = null;
            }
            cachedRenderers = null;
        }

        public void HideVisual()
        {
            ClearModel();
            if (fallbackLine != null) fallbackLine.enabled = false;
        }

        public void ShowVisual()
        {
            if (fallbackLine != null && currentModelInstance == null) fallbackLine.enabled = true;
        }

        public void SetSafeSuccessVisual()
        {
            if (fallbackLine != null && fallbackLine.enabled)
            {
                fallbackLine.startColor = safeGreenColor;
                fallbackLine.endColor = safeGreenColor;
                fallbackLine.startWidth = 0.09f;
                fallbackLine.endWidth = 0.09f;
            }

            // Catatan: Model 3D FBX sengaja TIDAK ditimpa menjadi warna hijau tua,
            // sehingga model bangun datar tetap mempertahankan tampilan aslinya yang bersih
            // dan hanya pelat kaca ubin di bawahnya yang menyala cerah ("tile nya aja yang berwarna cerah").
        }

        public void SetShatteredVisual()
        {
            if (currentModelInstance != null) currentModelInstance.SetActive(false);
            if (fallbackLine != null) fallbackLine.enabled = false;
        }

        public void ResetVisual()
        {
            if (currentModelInstance != null) currentModelInstance.SetActive(true);
            if (fallbackLine != null && currentModelInstance == null) fallbackLine.enabled = true;
        }
    }
}
