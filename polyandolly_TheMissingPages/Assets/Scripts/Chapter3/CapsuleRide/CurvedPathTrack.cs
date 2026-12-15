using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.CapsuleRide
{
    /// <summary>
    /// Jalur rel melengkung (Curved Spline / Catmull-Rom Path) dengan 3 jalur paralel (Kiri, Tengah, Kanan).
    /// Sumber kebenaran desain:
    /// - Jarak antar lajur (laneOffsetDistance) = 2.5 m
    /// - Panjang total rel (TotalLength) dihitung otomatis secara arc-length dan di-cache saat Awake/OnEnable.
    /// - Interpolasi posisi menggunakan tabel arc-length agar kecepatan dunia kapsul selalu konstan == speed.
    /// </summary>
    [ExecuteAlways]
    public class CurvedPathTrack : MonoBehaviour
    {
        [Header("Spline Waypoints")]
        [Tooltip("Daftar titik kontrol spline (Catmull-Rom) dari stasiun awal ke stasiun akhir.")]
        [SerializeField] private List<Transform> waypoints = new List<Transform>();

        [Tooltip("Jarak offset horizontal antar lajur Kiri (0), Tengah (1), dan Kanan (2) dalam meter.")]
        [SerializeField] private float laneOffsetDistance = 2.5f;

        [Tooltip("Jumlah segmen sampel kurva untuk kalkulasi panjang rel (arc-length) saat BakePath.")]
        [Range(20, 500)]
        [SerializeField] private int bakeResolution = 120;

        [Tooltip("Panjang rel fallback (meter) jika waypoints belum di-assign.")]
        [SerializeField] private float fallbackTrackLength = 60f;

        [Header("Gizmos")]
        [Tooltip("Tampilkan garis bantu neon LineRenderer di atas rel (Chapter 2 memakai rel 3D fisik sehingga bisa dimatikan).")]
        [SerializeField] private bool showVisualTrackLines = true;

        [Tooltip("Warna garis bantu rel di Scene View.")]
        [SerializeField] private Color trackColor = Color.cyan;

        [Tooltip("Jumlah segmen garis saat menggambar Gizmos di Editor.")]
        [Range(10, 100)]
        [SerializeField] private int gizmoSegments = 50;

        [Tooltip("Delta parameter t untuk estimasi arah hadap (tangent) di sepanjang rel.")]
        [SerializeField] private float tangentSampleDelta = 0.01f;

        private float _totalLength = 0f;
        private readonly List<Vector3> _bakedPoints = new List<Vector3>(128);
        private readonly List<float> _cumulativeLengths = new List<float>(128);

        /// <summary>
        /// Panjang total rel di dunia (meter), di-cache saat Awake/OnEnable atau saat SetWaypoints dipanggil.
        /// </summary>
        public float TotalLength
        {
            get
            {
                if (_totalLength <= 0.001f)
                {
                    BakePath();
                }
                return _totalLength;
            }
            private set => _totalLength = value;
        }

        private void Awake()
        {
            BakePath();
            EnsureVisualTrackLines();
        }

        public List<Transform> Waypoints => waypoints;

        private void OnValidate()
        {
            BakePath();
#if UNITY_EDITOR
            if (transform.Find("TrackLine_Lane0_Left") != null)
            {
                EnsureVisualTrackLines();
            }
            else
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this != null) EnsureVisualTrackLines();
                };
            }
#endif
        }

        private void Update()
        {
            if (!Application.isPlaying)
            {
                bool changed = false;
                if (waypoints != null)
                {
                    for (int i = 0; i < waypoints.Count; i++)
                    {
                        if (waypoints[i] != null && waypoints[i].hasChanged)
                        {
                            waypoints[i].hasChanged = false;
                            changed = true;
                        }
                    }
                }
                if (changed)
                {
                    BakePath();
                    EnsureVisualTrackLines();
                }
            }
        }

        public void SetShowVisualTrackLines(bool show)
        {
            showVisualTrackLines = show;
            EnsureVisualTrackLines();
        }

        /// <summary>
        /// Membangun/memperbarui 3 garis lajur visual (LineRenderer) Kiri, Tengah, dan Kanan
        /// agar jalur kapsul selalu terlihat jelas di Scene View maupun Game View.
        /// </summary>
        public void EnsureVisualTrackLines()
        {
            string[] laneNames = { "TrackLine_Lane0_Left", "TrackLine_Lane1_Center", "TrackLine_Lane2_Right" };
            if (!showVisualTrackLines)
            {
                for (int l = 0; l < laneNames.Length; l++)
                {
                    Transform lineTr = transform.Find(laneNames[l]);
                    if (lineTr != null)
                    {
                        var lr = lineTr.GetComponent<LineRenderer>();
                        if (lr != null) lr.enabled = false;
                    }
                }
                return;
            }

            if (waypoints == null || waypoints.Count < 2) return;
            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null) return;
            }

            BakePath();

            Color[] laneColors = new Color[]
            {
                new Color(0.0f, 0.88f, 1.0f, 1.0f), // Lajur 0 (Kiri) - Cyan
                new Color(0.25f, 1.0f, 0.55f, 1.0f), // Lajur 1 (Tengah) - Neon Emerald
                new Color(1.0f, 0.78f, 0.15f, 1.0f)  // Lajur 2 (Kanan) - Gold
            };

            int sampleCount = 161;

            Shader lineShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");

            for (int l = 0; l < 3; l++)
            {
                Transform lineTr = transform.Find(laneNames[l]);
                GameObject lineGo;
                if (lineTr == null)
                {
                    lineGo = new GameObject(laneNames[l]);
                    lineGo.transform.SetParent(transform, false);
                }
                else
                {
                    lineGo = lineTr.gameObject;
                }

                LineRenderer lr = lineGo.GetComponent<LineRenderer>();
                if (lr == null) lr = lineGo.AddComponent<LineRenderer>();
                lr.enabled = true;

                lr.useWorldSpace = true;
                lr.alignment = LineAlignment.View;
                lineGo.transform.rotation = Quaternion.identity;
                lr.startWidth = 0.28f;
                lr.endWidth = 0.28f;
                lr.numCornerVertices = 4;
                lr.numCapVertices = 4;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.positionCount = sampleCount;

                if (lr.sharedMaterial == null || !lr.sharedMaterial.name.StartsWith("Mat_TrackLane_"))
                {
                    Material mat = new Material(lineShader);
                    mat.name = $"Mat_TrackLane_{l}";
                    mat.color = laneColors[l];
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", laneColors[l]);
                    lr.sharedMaterial = mat;
                }
                else
                {
                    lr.sharedMaterial.color = laneColors[l];
                    if (lr.sharedMaterial.HasProperty("_BaseColor")) lr.sharedMaterial.SetColor("_BaseColor", laneColors[l]);
                }

                lr.startColor = laneColors[l];
                lr.endColor = laneColors[l];

                for (int s = 0; s < sampleCount; s++)
                {
                    float t = s / (float)(sampleCount - 1);
                    Vector3 pt = GetPointOnTrack(t, (float)l, out _);
                    pt.y += 0.06f; // Mengikuti kontur 3D roller-coaster di atas permukaan rel
                    lr.SetPosition(s, pt);
                }
            }
        }

        public void SetWaypoints(List<Transform> pts)
        {
            waypoints = pts;
            BakePath();
        }

        /// <summary>
        /// Menghitung titik-titik spline dan panjang kumulatif (arc-length) tanpa alokasi di Update.
        /// </summary>
        public void BakePath()
        {
            _bakedPoints.Clear();
            _cumulativeLengths.Clear();

            if (waypoints == null || waypoints.Count < 2)
            {
                _totalLength = Mathf.Max(0.01f, fallbackTrackLength);
                return;
            }

            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null)
                {
                    _totalLength = Mathf.Max(0.01f, fallbackTrackLength);
                    return;
                }
            }

            int resolution = Mathf.Max(20, bakeResolution);
            float accumulated = 0f;
            Vector3 prev = Vector3.zero;

            for (int i = 0; i <= resolution; i++)
            {
                float t = i / (float)resolution;
                Vector3 pt = EvaluateSpline(t);
                _bakedPoints.Add(pt);

                if (i > 0)
                {
                    accumulated += Vector3.Distance(prev, pt);
                }
                _cumulativeLengths.Add(accumulated);
                prev = pt;
            }

            _totalLength = accumulated > 0.01f ? accumulated : Mathf.Max(0.01f, fallbackTrackLength);
        }

        /// <summary>
        /// Mengevaluasi posisi pada kurva berdasarkan jarak arc-length ternormalisasi (0.0 - 1.0)
        /// sehingga kecepatan kapsul di dunia nyata konstan di seluruh bagian rel.
        /// </summary>
        private Vector3 EvaluateArcLengthPosition(float normalizedProgress)
        {
            normalizedProgress = Mathf.Clamp01(normalizedProgress);

            if (_bakedPoints.Count < 2 || _cumulativeLengths.Count != _bakedPoints.Count)
            {
                BakePath();
            }

            if (_bakedPoints.Count < 2)
            {
                return EvaluateSpline(normalizedProgress);
            }

            float targetDist = normalizedProgress * _totalLength;
            int lastIdx = _cumulativeLengths.Count - 1;

            if (targetDist <= 0f) return _bakedPoints[0];
            if (targetDist >= _cumulativeLengths[lastIdx]) return _bakedPoints[lastIdx];

            // Binary search untuk mencari segmen arc-length dengan cepat (O(log N), 0 GC)
            int low = 0;
            int high = lastIdx;
            while (low <= high)
            {
                int mid = (low + high) >> 1;
                if (_cumulativeLengths[mid] < targetDist)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }

            int segEnd = Mathf.Clamp(low, 1, lastIdx);
            int segStart = segEnd - 1;
            float distStart = _cumulativeLengths[segStart];
            float segLen = _cumulativeLengths[segEnd] - distStart;
            float segT = segLen > 0.00001f ? (targetDist - distStart) / segLen : 0f;

            return Vector3.Lerp(_bakedPoints[segStart], _bakedPoints[segEnd], segT);
        }

        private Vector3 EvaluateSpline(float t)
        {
            if (waypoints == null || waypoints.Count == 0) return transform.position;
            if (waypoints.Count == 1) return waypoints[0] != null ? waypoints[0].position : transform.position;

            float scaledT = Mathf.Clamp01(t) * (waypoints.Count - 1);
            int idx = Mathf.Min(Mathf.FloorToInt(scaledT), waypoints.Count - 2);
            float segT = scaledT - idx;

            Vector3 p0 = (idx > 0) ? waypoints[idx - 1].position : waypoints[idx].position;
            Vector3 p1 = waypoints[idx].position;
            Vector3 p2 = waypoints[idx + 1].position;
            Vector3 p3 = (idx + 2 < waypoints.Count) ? waypoints[idx + 2].position : p2;

            return GetCatmullRomPosition(segT, p0, p1, p2, p3);
        }

        private static Vector3 GetCatmullRomPosition(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) +
                (-p0 + 3f * p1 - 3f * p2 + p3) * (t * t * t)
            );
        }

        /// <summary>
        /// Dapatkan posisi 3D di rel berdasarkan progress (0.0 - 1.0) dan nomor jalur kontinu (0.0 = Kiri, 1.0 = Tengah, 2.0 = Kanan).
        /// </summary>
        public Vector3 GetPointOnTrack(float t, float lane, out Vector3 forwardDir)
        {
            t = Mathf.Clamp01(t);
            Vector3 centerPos = EvaluateArcLengthPosition(t);

            // Hitung arah maju (tangent) menggunakan sampel arc-length
            float dt = Mathf.Max(0.001f, tangentSampleDelta);
            float nextT = Mathf.Min(1f, t + dt);
            float prevT = Mathf.Max(0f, t - dt);
            Vector3 nextPos = EvaluateArcLengthPosition(nextT);
            Vector3 prevPos = EvaluateArcLengthPosition(prevT);
            forwardDir = (nextPos - prevPos).normalized;
            if (forwardDir == Vector3.zero) forwardDir = Vector3.forward;

            // Hitung vektor kanan (normal) secara stabil saat track menanjak atau menukik
            Vector3 rightDir = Vector3.Cross(Vector3.up, forwardDir);
            rightDir = rightDir.sqrMagnitude > 1e-6f ? rightDir.normalized : Vector3.right;

            // Offset jalur kontinu: 0 = Kiri (-1), 1 = Tengah (0), 2 = Kanan (+1)
            float laneFactor = lane - 1f;
            return centerPos + rightDir * (laneFactor * laneOffsetDistance);
        }

        public Vector3 GetPointOnTrack(float t, int lane, out Vector3 forwardDir)
        {
            return GetPointOnTrack(t, (float)lane, out forwardDir);
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Count < 2) return;

            for (int i = 0; i < waypoints.Count; i++)
            {
                if (waypoints[i] == null) return;
            }

            BakePath();
            Gizmos.color = trackColor;
            int segments = Mathf.Max(10, gizmoSegments);

            for (int l = 0; l < 3; l++)
            {
                Vector3 prev = GetPointOnTrack(0f, l, out _);
                for (int i = 1; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    Vector3 curr = GetPointOnTrack(t, l, out _);
                    Gizmos.DrawLine(prev, curr);
                    prev = curr;
                }
            }
        }
    }
}
