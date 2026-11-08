using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PolyAndOlly
{
    /// <summary>
    /// Komponen pembantu untuk menjaga proporsi tekstur kardus agar tidak meregang (anti-stretch)
    /// saat objek 3D dipanjangkan, dilebarkan, atau diskalakan secara non-uniform.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Renderer))]
    [AddComponentMenu("Poly & Olly/Cardboard Scale Keeper")]
    public class CardboardScaleKeeper : MonoBehaviour
    {
        [Header("Tiling Configuration")]
        [Tooltip("Frekuensi pengulangan tekstur per unit meter dunia.")]
        [SerializeField] private float baseTiling = 1.0f;

        [Tooltip("Jika dicentang, tiling akan otomatis dihitung berdasarkan lossyScale objek.")]
        [SerializeField] private bool autoUpdateTiling = true;

        [Header("Shader Helper")]
        [Tooltip("Gunakan Cardboard Triplanar Shader untuk anti-stretch sempurna di semua 6 sisi kubus.")]
        [SerializeField] private bool preferTriplanarShader = true;

        private Renderer cachedRenderer;
        private Vector3 lastLossyScale = Vector3.zero;

        private void Awake()
        {
            cachedRenderer = GetComponent<Renderer>();
            UpdateTilingIfNeeded(true);
        }

        private void OnEnable()
        {
            cachedRenderer = GetComponent<Renderer>();
            UpdateTilingIfNeeded(true);
        }

        private void Update()
        {
            if (autoUpdateTiling && transform.hasChanged)
            {
                if (transform.lossyScale != lastLossyScale)
                {
                    UpdateTilingIfNeeded(false);
                    lastLossyScale = transform.lossyScale;
                }
                transform.hasChanged = false;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (cachedRenderer == null) cachedRenderer = GetComponent<Renderer>();
            UpdateTilingIfNeeded(true);
        }

        [ContextMenu("Switch to Cardboard Triplanar Shader")]
        public void SwitchToTriplanarShader()
        {
            if (cachedRenderer == null) cachedRenderer = GetComponent<Renderer>();
            if (cachedRenderer == null) return;

            Shader triplanar = Shader.Find("PolyAndOlly/Cardboard_Triplanar");
            if (triplanar == null)
            {
                Debug.LogWarning("[CardboardScaleKeeper] Shader PolyAndOlly/Cardboard_Triplanar tidak ditemukan.");
                return;
            }

            Undo.RecordObject(cachedRenderer, "Switch to Triplanar Shader");
            foreach (var mat in cachedRenderer.sharedMaterials)
            {
                if (mat != null)
                {
                    Undo.RecordObject(mat, "Change Shader to Triplanar");
                    mat.shader = triplanar;
                    if (mat.HasProperty("_Tiling")) mat.SetFloat("_Tiling", baseTiling);
                    EditorUtility.SetDirty(mat);
                }
            }
            Debug.Log($"<color=green>[CardboardScaleKeeper]</color> Berhasil mengalihkan material {gameObject.name} ke Cardboard Triplanar Shader!");
        }
#endif

        public void UpdateTilingIfNeeded(bool force)
        {
            if (cachedRenderer == null) return;

            Vector3 scale = transform.lossyScale;
            if (!force && scale == lastLossyScale) return;
            lastLossyScale = scale;

            Material[] mats = Application.isPlaying ? cachedRenderer.materials : cachedRenderer.sharedMaterials;
            if (mats == null || mats.Length == 0) return;

            foreach (var mat in mats)
            {
                if (mat == null) continue;

                // Jika material menggunakan Triplanar Shader
                if (mat.shader != null && mat.shader.name.Contains("Triplanar"))
                {
                    if (mat.HasProperty("_Tiling"))
                    {
                        mat.SetFloat("_Tiling", baseTiling);
                    }
                }
                else if (mat.HasProperty("_BaseMap_ST") || mat.HasProperty("_MainTex"))
                {
                    // Untuk Standard URP/Lit, sesuaikan tiling X & Z sesuai skala terpanjang
                    Vector2 adjustedTiling = new Vector2(
                        Mathf.Max(0.1f, baseTiling * scale.x),
                        Mathf.Max(0.1f, baseTiling * (scale.z > 0.01f ? scale.z : scale.y))
                    );

                    if (mat.HasProperty("_BaseMap_ST"))
                    {
                        mat.SetVector("_BaseMap_ST", new Vector4(adjustedTiling.x, adjustedTiling.y, 0f, 0f));
                    }
                    if (mat.HasProperty("_BumpMap_ST"))
                    {
                        mat.SetVector("_BumpMap_ST", new Vector4(adjustedTiling.x, adjustedTiling.y, 0f, 0f));
                    }
                    mat.mainTextureScale = adjustedTiling;
                }
            }
        }
    }
}
