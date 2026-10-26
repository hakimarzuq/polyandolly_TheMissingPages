using System.Collections.Generic;
using UnityEngine;

namespace Chapter2.Farmland
{
    public enum GrassShape
    {
        Square,
        Triangle
    }

    /// <summary>
    /// Petak lempengan rumput hasil cetakan GrassCraftingMachine.
    /// Memiliki bentuk (Persegi / Segitiga) dan nilai luas (Area).
    /// Dapat diangkat Telekinesis (Player 1) untuk di-snap ke lahan.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CraftedGrass : MonoBehaviour
    {
        [Header("Grass Specifications")]
        [SerializeField] private GrassShape shape = GrassShape.Square;
        [SerializeField] private int areaValue = 4;
        [SerializeField] private bool isSnapped;

        public GrassShape Shape => shape;
        public int AreaValue => areaValue;
        public bool IsSnapped => isSnapped;

        private Rigidbody _rb;
        private static Material s_grassMaterial;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void Initialize(GrassShape grassShape, int area)
        {
            gameObject.tag = "Telekinesable";
            shape = grassShape;
            areaValue = area;

            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();

            var mr = GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();

            mr.material = GetOrCreateGrassMaterial();

            // Generate modular turf mesh and configure collider
            Mesh mesh = GenerateGrassMesh(shape, areaValue, out Vector3 colSize, out Vector3 colCenter);
            mf.sharedMesh = mesh;

            var col = GetComponent<BoxCollider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.size = colSize;
            col.center = colCenter;

            transform.localScale = Vector3.one;

            CreatePromptBadge();
        }

        public static Material GetOrCreateGrassMaterial()
        {
            if (s_grassMaterial == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit")
                    ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                    ?? Shader.Find("Standard");

                s_grassMaterial = new Material(s);
                s_grassMaterial.name = "M_CraftedGrass_Green";
                Color grassGreen = new Color(0.2f, 0.75f, 0.2f);
                s_grassMaterial.color = grassGreen;

                if (s_grassMaterial.HasProperty("_BaseColor")) s_grassMaterial.SetColor("_BaseColor", grassGreen);
                if (s_grassMaterial.HasProperty("_Color")) s_grassMaterial.SetColor("_Color", grassGreen);
            }
            return s_grassMaterial;
        }

        private Mesh GenerateGrassMesh(GrassShape grassShape, int area, out Vector3 colSize, out Vector3 colCenter)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 blockSize = new Vector3(0.96f, 0.2f, 0.96f);

            if (grassShape == GrassShape.Triangle)
            {
                // Tangga Segitiga (Staircase Triangle)
                // Khusus untuk Area 6 (Sayap Trapesium):
                // Row 0 (z = -1.5): 0 blok
                // Row 1 (z = -0.5): 1 blok (x = 0)
                // Row 2 (z =  0.5): 2 blok (x = -1, 0)
                // Row 3 (z =  1.5): 3 blok (x = -2, -1, 0)
                // Total = 1 + 2 + 3 = 6 blok rapi membentuk tangga miring sayap!
                var blockCoords = new List<Vector3>();

                if (area == 6)
                {
                    // Row 1
                    blockCoords.Add(new Vector3(0f, 0f, -0.5f));
                    // Row 2
                    blockCoords.Add(new Vector3(-1f, 0f, 0.5f));
                    blockCoords.Add(new Vector3(0f, 0f, 0.5f));
                    // Row 3
                    blockCoords.Add(new Vector3(-2f, 0f, 1.5f));
                    blockCoords.Add(new Vector3(-1f, 0f, 1.5f));
                    blockCoords.Add(new Vector3(0f, 0f, 1.5f));
                }
                else if (area == 3)
                {
                    // Row 2
                    blockCoords.Add(new Vector3(0f, 0f, 0f));
                    // Row 3
                    blockCoords.Add(new Vector3(-1f, 0f, 1f));
                    blockCoords.Add(new Vector3(0f, 0f, 1f));
                }
                else if (area == 10)
                {
                    // 4 rows: 1 + 2 + 3 + 4 = 10
                    blockCoords.Add(new Vector3(0f, 0f, -1.5f));
                    blockCoords.Add(new Vector3(-1f, 0f, -0.5f));
                    blockCoords.Add(new Vector3(0f, 0f, -0.5f));
                    blockCoords.Add(new Vector3(-2f, 0f, 0.5f));
                    blockCoords.Add(new Vector3(-1f, 0f, 0.5f));
                    blockCoords.Add(new Vector3(0f, 0f, 0.5f));
                    blockCoords.Add(new Vector3(-3f, 0f, 1.5f));
                    blockCoords.Add(new Vector3(-2f, 0f, 1.5f));
                    blockCoords.Add(new Vector3(-1f, 0f, 1.5f));
                    blockCoords.Add(new Vector3(0f, 0f, 1.5f));
                }
                else
                {
                    // Generic triangle: susun blok menyerupai tangga sesuai area
                    int rows = Mathf.Max(2, Mathf.RoundToInt(Mathf.Sqrt(area * 2f)));
                    int placed = 0;
                    for (int r = 0; r < rows && placed < area; r++)
                    {
                        for (int c = 0; c <= r && placed < area; c++)
                        {
                            blockCoords.Add(new Vector3(-c, 0f, r - (rows * 0.5f)));
                            placed++;
                        }
                    }
                }

                // Hitung titik pusat rata-rata agar pivot berada tepat di tengah lempengan
                Vector3 centerAvg = Vector3.zero;
                foreach (var b in blockCoords) centerAvg += b;
                if (blockCoords.Count > 0) centerAvg /= blockCoords.Count;

                float minX = float.MaxValue, maxX = float.MinValue;
                float minZ = float.MaxValue, maxZ = float.MinValue;

                foreach (var b in blockCoords)
                {
                    Vector3 centeredPos = b - centerAvg;
                    AddBoxToMesh(verts, norms, uvs, tris, centeredPos, blockSize);

                    if (centeredPos.x < minX) minX = centeredPos.x;
                    if (centeredPos.x > maxX) maxX = centeredPos.x;
                    if (centeredPos.z < minZ) minZ = centeredPos.z;
                    if (centeredPos.z > maxZ) maxZ = centeredPos.z;
                }

                float spanX = Mathf.Max(1f, (maxX - minX) + 1f);
                float spanZ = Mathf.Max(1f, (maxZ - minZ) + 1f);
                colSize = new Vector3(spanX, 0.25f, spanZ);
                colCenter = Vector3.zero;
            }
            else
            {
                // Persegi / Persegi Panjang modular (Grid W x 4 baris)
                // Depth standar lahan adalah 4 unit (z in [-1.5, 1.5])
                int depth = 4;
                int width = Mathf.Max(1, area / depth);
                if (width * depth < area) width++;

                float halfW = (width - 1) * 0.5f;
                float halfD = (depth - 1) * 0.5f;

                int placed = 0;
                for (int r = 0; r < depth; r++)
                {
                    for (int c = 0; c < width; c++)
                    {
                        if (placed >= area) break;
                        Vector3 pos = new Vector3((c - halfW), 0f, (r - halfD));
                        AddBoxToMesh(verts, norms, uvs, tris, pos, blockSize);
                        placed++;
                    }
                }

                colSize = new Vector3(width, 0.25f, depth);
                colCenter = Vector3.zero;
            }

            Mesh mesh = new Mesh();
            mesh.name = $"Mesh_Grass_{grassShape}_Area{area}";
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddBoxToMesh(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;

            // Top (+Y)
            AddQuad(verts, norms, uvs, tris,
                center + new Vector3(-h.x, h.y, h.z),
                center + new Vector3(h.x, h.y, h.z),
                center + new Vector3(h.x, h.y, -h.z),
                center + new Vector3(-h.x, h.y, -h.z),
                Vector3.up);

            // Bottom (-Y)
            AddQuad(verts, norms, uvs, tris,
                center + new Vector3(-h.x, -h.y, -h.z),
                center + new Vector3(h.x, -h.y, -h.z),
                center + new Vector3(h.x, -h.y, h.z),
                center + new Vector3(-h.x, -h.y, h.z),
                Vector3.down);

            // Front (+Z)
            AddQuad(verts, norms, uvs, tris,
                center + new Vector3(h.x, -h.y, h.z),
                center + new Vector3(-h.x, -h.y, h.z),
                center + new Vector3(-h.x, h.y, h.z),
                center + new Vector3(h.x, h.y, h.z),
                Vector3.forward);

            // Back (-Z)
            AddQuad(verts, norms, uvs, tris,
                center + new Vector3(-h.x, -h.y, -h.z),
                center + new Vector3(h.x, -h.y, -h.z),
                center + new Vector3(h.x, h.y, -h.z),
                center + new Vector3(-h.x, h.y, -h.z),
                Vector3.back);

            // Left (-X)
            AddQuad(verts, norms, uvs, tris,
                center + new Vector3(-h.x, -h.y, h.z),
                center + new Vector3(-h.x, -h.y, -h.z),
                center + new Vector3(-h.x, h.y, -h.z),
                center + new Vector3(-h.x, h.y, h.z),
                Vector3.left);

            // Right (+X)
            AddQuad(verts, norms, uvs, tris,
                center + new Vector3(h.x, -h.y, -h.z),
                center + new Vector3(h.x, -h.y, h.z),
                center + new Vector3(h.x, h.y, h.z),
                center + new Vector3(h.x, h.y, -h.z),
                Vector3.right);
        }

        private static void AddQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, Vector3 normal)
        {
            int i0 = verts.Count;
            verts.Add(v0);
            verts.Add(v1);
            verts.Add(v2);
            verts.Add(v3);

            norms.Add(normal);
            norms.Add(normal);
            norms.Add(normal);
            norms.Add(normal);

            uvs.Add(new Vector2(0, 0));
            uvs.Add(new Vector2(1, 0));
            uvs.Add(new Vector2(1, 1));
            uvs.Add(new Vector2(0, 1));

            tris.Add(i0);
            tris.Add(i0 + 1);
            tris.Add(i0 + 2);

            tris.Add(i0);
            tris.Add(i0 + 2);
            tris.Add(i0 + 3);
        }

        public void SnapToGrid()
        {
            isSnapped = true;
            _rb.isKinematic = true;
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
#else
            _rb.velocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
#endif

            // Efek visual rumput hijau subur
            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = new Color(0.2f, 0.75f, 0.2f);
            }

            if (_prompt3DObj != null) _prompt3DObj.SetActive(false);
        }

        [Header("Telekinesis UI Prompt")]
        private GameObject _prompt3DObj;
        private TMPro.TextMeshPro _promptTmp;
        private const float PROMPT_RADIUS = 5.5f;

        private void Update()
        {
            if (isSnapped)
            {
                if (_prompt3DObj != null && _prompt3DObj.activeSelf) _prompt3DObj.SetActive(false);
                return;
            }

            var tk = PolyAndOlly.Player.OllyTelekinesis.Instance ?? FindAnyObjectByType<PolyAndOlly.Player.OllyTelekinesis>();
            var oc = PolyAndOlly.Player.OllyController.Instance ?? FindAnyObjectByType<PolyAndOlly.Player.OllyController>();

            bool isHeld = (tk != null && tk.IsHoldingObject && (tk.HeldRigidbody == _rb || (tk.HeldRigidbody != null && tk.HeldRigidbody.gameObject == gameObject)))
                       || (oc != null && oc.IsHoldingObject && oc.TargetedObject == _rb);

            if (isHeld)
            {
                if (_prompt3DObj != null && _prompt3DObj.activeSelf) _prompt3DObj.SetActive(false);
                return;
            }

            bool ollyNearby = false;
            if (tk != null && !tk.IsHoldingObject)
            {
                float dist = Vector3.Distance(tk.transform.position, transform.position);
                ollyNearby = (dist <= PROMPT_RADIUS);
            }
            else if (oc != null && !oc.IsHoldingObject)
            {
                float dist = Vector3.Distance(oc.transform.position, transform.position);
                ollyNearby = (dist <= PROMPT_RADIUS);
            }

            if (_prompt3DObj == null && ollyNearby)
            {
                CreatePromptBadge();
            }

            if (_prompt3DObj != null)
            {
                if (_prompt3DObj.activeSelf != ollyNearby)
                {
                    _prompt3DObj.SetActive(ollyNearby);
                }

                if (ollyNearby)
                {
                    Camera cam = GetActiveCamera();
                    if (cam != null)
                    {
                        _prompt3DObj.transform.rotation = cam.transform.rotation;
                    }
                }
            }
        }

        private Camera GetActiveCamera()
        {
            GameObject ollyCam = GameObject.Find("Olly Camera") ?? GameObject.Find("Camera_Olly") ?? GameObject.Find("OllyCamera");
            if (ollyCam != null)
            {
                var c = ollyCam.GetComponent<Camera>();
                if (c != null && c.isActiveAndEnabled) return c;
            }
            return Camera.main;
        }

        private void CreatePromptBadge()
        {
            if (_prompt3DObj != null) return;

            _prompt3DObj = new GameObject("Prompt_Pickup_Grass_Badge");
            _prompt3DObj.transform.SetParent(transform, false);
            _prompt3DObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);

            _promptTmp = _prompt3DObj.AddComponent<TMPro.TextMeshPro>();
            var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null) _promptTmp.font = fontAsset;

            _promptTmp.text = "<color=#55FF88><b>[F] / [RB]</b></color>\n<size=80%>ANGKAT RUMPUT</size>";
            _promptTmp.fontSize = 2.8f;
            _promptTmp.fontStyle = TMPro.FontStyles.Bold;
            _promptTmp.alignment = TMPro.TextAlignmentOptions.Center;
            _promptTmp.outlineColor = Color.black;
            _promptTmp.outlineWidth = 0.25f;
            _promptTmp.rectTransform.sizeDelta = new Vector2(4.0f, 1.4f);

            _prompt3DObj.SetActive(false);
        }
    }
}
