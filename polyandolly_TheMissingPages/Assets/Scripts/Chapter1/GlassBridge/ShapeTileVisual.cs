using System.Collections.Generic;
using UnityEngine;
using Chapter1.Common;

namespace Chapter1.GlassBridge
{
    // =========================================================================
    // INI REVISI DARI DOSEN, JANGAN DIUBAH!
    // Ukuran proporsional bangun datar (targetScaleDim = 1.20f) dan palet warna
    // bangun datar kontras tinggi BEBAS dari warna ungu maupun pink (karena ungu dipakai ubin kaca).
    // =========================================================================

    /// <summary>
    /// Menampilkan model 3D bangun datar dari FBX di atas ubin kaca jembatan Squid Game.
    /// Dilengkapi normalisasi ukuran otomatis agar pas dengan ukuran ubin,
    /// rotasi yang mempertahankan orientasi model FBX (telentang di ubin),
    /// pewarnaan dinamis non-ungu & non-pink dari palet warna game,
    /// serta fallback prosedural jika prefab tidak tersedia (misal di unit test).
    /// </summary>
    public class ShapeTileVisual : MonoBehaviour
    {
        [Header("Shape Configuration")]
        [SerializeField] private Geometry2DShapeType shapeType = Geometry2DShapeType.Square;
        [SerializeField] private float targetScaleDim = 1.20f;

        [Header("Visual Feedback Colors")]
        [SerializeField] private Color idleColor = new Color(0.15f, 0.85f, 1.0f, 0.95f);
        [SerializeField] private Color safeGreenColor = new Color(0.1f, 1.0f, 0.35f, 1.0f);
        [SerializeField] private Color shatteredColor = new Color(1.0f, 0.2f, 0.2f, 0.4f);

        [Header("Model Container")]
        [SerializeField] private GameObject currentModelInstance;

        private LineRenderer fallbackLine;
        private MeshRenderer[] cachedRenderers;

        private static readonly Dictionary<Geometry2DShapeType, Material> _runtimeMatCache = new Dictionary<Geometry2DShapeType, Material>();

        public Geometry2DShapeType ShapeType => shapeType;
        public GameObject CurrentModelInstance => currentModelInstance;

        /// <summary>
        /// INI REVISI DARI DOSEN, JANGAN DIUBAH!
        /// Mengembalikan warna persis dari palet 5 warna pilihan pengguna
        /// (#8ecae6, #219ebc, #023047, #ffb703, #fb8500) bebas ungu & pink.
        /// </summary>
        public static Color GetShapePaletteColor(Geometry2DShapeType shape)
        {
            switch (shape)
            {
                case Geometry2DShapeType.Circle:
                case Geometry2DShapeType.RightTriangle:
                case Geometry2DShapeType.Square:
                    return new Color(0.557f, 0.792f, 0.902f, 1.0f); // #8ecae6 Sky Blue

                case Geometry2DShapeType.Ellipse:
                case Geometry2DShapeType.EquilateralTriangle:
                case Geometry2DShapeType.Rectangle:
                    return new Color(0.129f, 0.620f, 0.737f, 1.0f); // #219ebc Teal Blue

                case Geometry2DShapeType.Parallelogram:
                    return new Color(0.008f, 0.188f, 0.278f, 1.0f); // #023047 Deep Navy

                case Geometry2DShapeType.Oval:
                case Geometry2DShapeType.IsoscelesTriangle:
                case Geometry2DShapeType.Rhombus:
                    return new Color(1.000f, 0.718f, 0.012f, 1.0f); // #ffb703 Amber Gold

                case Geometry2DShapeType.ObtuseTriangle:
                case Geometry2DShapeType.Trapezoid:
                default:
                    return new Color(0.984f, 0.522f, 0.000f, 1.0f); // #fb8500 Ut Orange
            }
        }

        public static string GetMaterialNameForShape(Geometry2DShapeType shape)
        {
            switch (shape)
            {
                case Geometry2DShapeType.Circle:
                case Geometry2DShapeType.RightTriangle:
                case Geometry2DShapeType.Square:
                    return "Mat_Shape_SkyBlue";

                case Geometry2DShapeType.Ellipse:
                case Geometry2DShapeType.EquilateralTriangle:
                case Geometry2DShapeType.Rectangle:
                    return "Mat_Shape_TealBlue";

                case Geometry2DShapeType.Parallelogram:
                    return "Mat_Shape_DeepNavy";

                case Geometry2DShapeType.Oval:
                case Geometry2DShapeType.IsoscelesTriangle:
                case Geometry2DShapeType.Rhombus:
                    return "Mat_Shape_AmberGold";

                case Geometry2DShapeType.ObtuseTriangle:
                case Geometry2DShapeType.Trapezoid:
                default:
                    return "Mat_Shape_UtOrange";
            }
        }

        public static Material GetCachedMaterialForShape(Geometry2DShapeType shape)
        {
#if UNITY_EDITOR
            string matName = GetMaterialNameForShape(shape);
            string assetPath = $"Assets/Materials/Cardboard/{matName}.mat";
            Material assetMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (assetMat != null) return assetMat;
#endif
            if (_runtimeMatCache.TryGetValue(shape, out Material mat) && mat != null)
            {
                return mat;
            }

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");
            mat = new Material(litShader);
            mat.name = $"Mat_Shape_{shape}";
            Color col = GetShapePaletteColor(shape);
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.45f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
            _runtimeMatCache[shape] = mat;
            return mat;
        }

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

                // Pertahankan rotasi asli prefab FBX (misal SegitigaSamaKaki rotasi -90 deg X dari Blender agar telentang mendatar)
                currentModelInstance.transform.localRotation = prefab.transform.localRotation;

                // Hitung bounds mesh untuk normalisasi ukuran ke targetScaleDim
                MeshRenderer mr = currentModelInstance.GetComponentInChildren<MeshRenderer>();
                if (mr != null)
                {
                    Vector3 size = mr.bounds.size;
                    float maxDim = Mathf.Max(size.x, size.z);
                    float factor = (maxDim > 0.001f) ? (targetScaleDim / maxDim) : 0.4f;
                    currentModelInstance.transform.localScale = prefab.transform.localScale * factor;

                    // Mengatur posisi Y agar bagian bawah model tepat duduk di permukaan atas ubin kaca (Y = 0.060m)
                    float thickness = mr.bounds.size.y;
                    currentModelInstance.transform.localPosition = new Vector3(0f, 0.062f + thickness, 0f);
                }
                else
                {
                    currentModelInstance.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
                    currentModelInstance.transform.localPosition = new Vector3(0f, 0.070f, 0f);
                }

                cachedRenderers = currentModelInstance.GetComponentsInChildren<MeshRenderer>(true);

                // Terapkan material warna-warni palet (non-ungu)
                Material shapeMat = GetCachedMaterialForShape(newShape);
                if (shapeMat != null && cachedRenderers != null)
                {
                    for (int i = 0; i < cachedRenderers.Length; i++)
                    {
                        if (cachedRenderers[i] != null)
                        {
                            cachedRenderers[i].sharedMaterial = shapeMat;
                        }
                    }
                }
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
