using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter2.Farmland
{
    /// <summary>
    /// Pagar hasil cetakan mesin FenceCraftingMachine.
    /// Tersusun dari N unit fence default (1 unit = lebar 1 meter dengan 2 tiang kayu + 2 palang horizontal + papan vertikal)
    /// yang dijajarkan rapi dan digabungkan menjadi satu kesatuan (bukan satu pagar yang di-scale X kali).
    /// Dapat diangkat dengan Telekinesis Olly (Player 1) dan dipasang pada soket keliling lahan.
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
        private static Material s_woodMaterial;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        /// <summary>
        /// Inisialisasi pagar dengan menyusun N fence default (lebar 1m) berjajar rapi dan digabungkan menjadi satu kesatuan.
        /// </summary>
        public void Initialize(float fenceLength)
        {
            gameObject.tag = "Telekinesable";
            length = fenceLength;
            int count = Mathf.Max(1, Mathf.RoundToInt(fenceLength));

            // Buat collider tunggal yang mencakup seluruh panjang rangkaian pagar
            var col = GetComponent<BoxCollider>();
            if (col == null) col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(count, 0.95f, 0.26f);
            col.center = new Vector3(0f, 0.475f, 0f);

            // Buat MeshFilter dan MeshRenderer
            var mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();

            var mr = GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();

            mr.material = GetOrCreateWoodMaterial();

            // Generate modular classic farm fence mesh
            Mesh combinedMesh = GenerateModularFenceMesh(count);
            mf.sharedMesh = combinedMesh;

            transform.localScale = Vector3.one;

            CreatePromptBadge();
        }

        /// <summary>
        /// Menghasilkan satu mesh gabungan yang terdiri dari N buah fence default berjajar rapi.
        /// 1 unit fence default:
        /// - Tiang kayu vertikal kokoh di setiap pembatas 1 meter
        /// - 2 papan palang horizontal (atas & bawah) sepanjang 1 meter
        /// - 2 papan vertikal (pickets) klasik
        /// </summary>
        private Mesh GenerateModularFenceMesh(int count)
        {
            Mesh cubeMesh = GetCubeMesh();
            if (cubeMesh == null)
            {
                // Fallback jika tidak menemukan cube mesh
                return new Mesh();
            }

            List<CombineInstance> combines = new List<CombineInstance>();
            float totalLen = count;
            float halfLen = totalLen * 0.5f;

            // 1. Tiang Kayu Vertikal (Posts) pada setiap batas 1 meter (total: count + 1 tiang)
            for (int p = 0; p <= count; p++)
            {
                float postX = -halfLen + p;
                Vector3 postPos = new Vector3(postX, 0.475f, 0f);
                Vector3 postScale = new Vector3(0.12f, 0.95f, 0.12f);
                combines.Add(new CombineInstance
                {
                    mesh = cubeMesh,
                    transform = Matrix4x4.TRS(postPos, Quaternion.identity, postScale)
                });
            }

            // 2. Untuk setiap segmen 1 meter: 2 Palang Horizontal + 2 Papan Vertikal (Pickets)
            for (int i = 0; i < count; i++)
            {
                float segCenterX = -halfLen + 0.5f + i;

                // Palang Horizontal Atas (Upper Rail)
                Vector3 upperRailPos = new Vector3(segCenterX, 0.68f, 0.025f);
                Vector3 upperRailScale = new Vector3(0.96f, 0.08f, 0.05f);
                combines.Add(new CombineInstance
                {
                    mesh = cubeMesh,
                    transform = Matrix4x4.TRS(upperRailPos, Quaternion.identity, upperRailScale)
                });

                // Palang Horizontal Bawah (Lower Rail)
                Vector3 lowerRailPos = new Vector3(segCenterX, 0.28f, 0.025f);
                Vector3 lowerRailScale = new Vector3(0.96f, 0.08f, 0.05f);
                combines.Add(new CombineInstance
                {
                    mesh = cubeMesh,
                    transform = Matrix4x4.TRS(lowerRailPos, Quaternion.identity, lowerRailScale)
                });

                // Papan Vertikal 1 (Picket 1)
                Vector3 picket1Pos = new Vector3(segCenterX - 0.25f, 0.45f, -0.025f);
                Vector3 picket1Scale = new Vector3(0.16f, 0.85f, 0.04f);
                combines.Add(new CombineInstance
                {
                    mesh = cubeMesh,
                    transform = Matrix4x4.TRS(picket1Pos, Quaternion.identity, picket1Scale)
                });

                // Papan Vertikal 2 (Picket 2)
                Vector3 picket2Pos = new Vector3(segCenterX + 0.25f, 0.45f, -0.025f);
                Vector3 picket2Scale = new Vector3(0.16f, 0.85f, 0.04f);
                combines.Add(new CombineInstance
                {
                    mesh = cubeMesh,
                    transform = Matrix4x4.TRS(picket2Pos, Quaternion.identity, picket2Scale)
                });
            }

            Mesh combinedMesh = new Mesh();
            combinedMesh.name = $"ModularFence_Combined_Len{count}";
            combinedMesh.CombineMeshes(combines.ToArray(), true, true);
            combinedMesh.RecalculateBounds();
            combinedMesh.RecalculateNormals();
            return combinedMesh;
        }

        private static Mesh s_cachedCubeMesh;
        private static Mesh GetCubeMesh()
        {
            if (s_cachedCubeMesh == null)
            {
                s_cachedCubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                if (s_cachedCubeMesh == null)
                {
                    var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    var filter = temp.GetComponent<MeshFilter>();
                    if (filter != null) s_cachedCubeMesh = filter.sharedMesh;
                    Destroy(temp);
                }
            }
            return s_cachedCubeMesh;
        }

        private static Material GetOrCreateWoodMaterial()
        {
            if (s_woodMaterial == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit");
                if (s == null) s = Shader.Find("Standard");
                if (s == null) s = Shader.Find("Diffuse");

                s_woodMaterial = new Material(s);
                s_woodMaterial.name = "M_CraftedFence_Wood";
                s_woodMaterial.color = new Color(0.68f, 0.46f, 0.26f); // Rustic farm wood brown
                if (s_woodMaterial.HasProperty("_Smoothness")) s_woodMaterial.SetFloat("_Smoothness", 0.15f);
            }
            return s_woodMaterial;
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

        private IEnumerator SnapRoutine(Transform socketTransform, System.Action onComplete)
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

            // Visual feedback kayu terpasang rapi
            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = new Color(0.58f, 0.38f, 0.20f); // Kayu terawat
            }

            onComplete?.Invoke();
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

            _prompt3DObj = new GameObject("Prompt_Pickup_Fence_Badge");
            _prompt3DObj.transform.SetParent(transform, false);
            _prompt3DObj.transform.localPosition = new Vector3(0f, 1.4f, 0f);

            _promptTmp = _prompt3DObj.AddComponent<TMPro.TextMeshPro>();
            var fontAsset = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (fontAsset != null) _promptTmp.font = fontAsset;

            _promptTmp.text = "<color=#FFEE44><b>[F] / [RB]</b></color>\n<size=80%>ANGKAT PAGAR</size>";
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
