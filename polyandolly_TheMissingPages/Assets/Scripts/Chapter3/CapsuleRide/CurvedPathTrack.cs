using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.CapsuleRide
{
    /// <summary>
    /// Jalur rel melengkung (Curved Spline / Bezier Path) dengan 3 jalur paralel (Kiri, Tengah, Kanan).
    /// </summary>
    public class CurvedPathTrack : MonoBehaviour
    {
        [Header("Spline Waypoints")]
        [SerializeField] private List<Transform> waypoints = new List<Transform>();
        [SerializeField] private float laneOffsetDistance = 2.5f;

        [Header("Gizmos")]
        [SerializeField] private Color trackColor = Color.cyan;

        public float TotalLength { get; private set; }

        private readonly List<Vector3> _bakedPoints = new List<Vector3>();

        private void Awake()
        {
            BakePath();
        }

        public void SetWaypoints(List<Transform> pts)
        {
            waypoints = pts;
            BakePath();
        }

        public void BakePath()
        {
            _bakedPoints.Clear();
            if (waypoints == null || waypoints.Count < 2) return;

            // Generate smooth Catmull-Rom or multi-segment curve
            int resolution = 100;
            for (int i = 0; i <= resolution; i++)
            {
                float t = i / (float)resolution;
                _bakedPoints.Add(EvaluateSpline(t));
            }
        }

        private Vector3 EvaluateSpline(float t)
        {
            if (waypoints.Count == 0) return transform.position;
            if (waypoints.Count == 1) return waypoints[0].position;

            float scaledT = t * (waypoints.Count - 1);
            int idx = Mathf.Min(Mathf.FloorToInt(scaledT), waypoints.Count - 2);
            float segT = scaledT - idx;

            Vector3 p0 = (idx > 0) ? waypoints[idx - 1].position : waypoints[idx].position;
            Vector3 p1 = waypoints[idx].position;
            Vector3 p2 = waypoints[idx + 1].position;
            Vector3 p3 = (idx + 2 < waypoints.Count) ? waypoints[idx + 2].position : p2;

            return GetCatmullRomPosition(segT, p0, p1, p2, p3);
        }

        private Vector3 GetCatmullRomPosition(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) +
                (-p0 + 3f * p1 - 3f * p2 + p3) * (t * t * t)
            );
        }

        /// <summary>
        /// Dapatkan posisi 3D di rel berdasarkan progress (0.0 - 1.0) dan nomor jalur (0 = Kiri, 1 = Tengah, 2 = Kanan).
        /// </summary>
        public Vector3 GetPointOnTrack(float t, int lane, out Vector3 forwardDir)
        {
            t = Mathf.Clamp01(t);
            Vector3 centerPos = EvaluateSpline(t);

            // Hitung arah maju (tangent)
            float dt = 0.01f;
            float nextT = Mathf.Min(1f, t + dt);
            float prevT = Mathf.Max(0f, t - dt);
            Vector3 nextPos = EvaluateSpline(nextT);
            Vector3 prevPos = EvaluateSpline(prevT);
            forwardDir = (nextPos - prevPos).normalized;
            if (forwardDir == Vector3.zero) forwardDir = Vector3.forward;

            // Hitung vektor kanan (normal)
            Vector3 rightDir = Vector3.Cross(Vector3.up, forwardDir).normalized;

            // Offset jalur: 0 = Kiri (-1), 1 = Tengah (0), 2 = Kanan (+1)
            float laneFactor = lane - 1; // -1, 0, +1
            return centerPos + rightDir * (laneFactor * laneOffsetDistance);
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Count < 2) return;

            Gizmos.color = trackColor;
            for (int l = 0; l < 3; l++)
            {
                Vector3 prev = GetPointOnTrack(0f, l, out _);
                for (int i = 1; i <= 50; i++)
                {
                    float t = i / 50f;
                    Vector3 curr = GetPointOnTrack(t, l, out _);
                    Gizmos.DrawLine(prev, curr);
                    prev = curr;
                }
            }
        }
    }
}
