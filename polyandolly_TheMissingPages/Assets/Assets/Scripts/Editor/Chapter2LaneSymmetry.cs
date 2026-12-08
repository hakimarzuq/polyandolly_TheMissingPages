#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Sistem koordinat lokal berpacu pada garis tengah jalur (LaneFrame) untuk memastikan seluruh
    /// rintangan, jembatan, tombol, papan petunjuk, dan lentera di Chapter 2 terpasang simetris kiri-kanan
    /// serta sejajar kurva jalan Blender.
    /// </summary>
    public static class Chapter2LaneSymmetry
    {
        public struct LaneFrame
        {
            public Vector3 Center;
            public Vector3 Forward;
            public Vector3 Right;

            public Quaternion YawRot => Forward.sqrMagnitude > 1e-4f
                ? Quaternion.LookRotation(Forward, Vector3.up)
                : Quaternion.identity;

            public float YawDeg => Mathf.Atan2(Forward.x, Forward.z) * Mathf.Rad2Deg;

            public Vector3 Offset(float lateralRight, float alongForward = 0f, float up = 0f)
                => Center + Right * lateralRight + Forward * alongForward + Vector3.up * up;

            public LaneFrame Grounded(float offsetUp = 0f)
            {
                float y = SnapFloorY(Center.x, Center.z, Center.y) + offsetUp;
                return new LaneFrame
                {
                    Center = new Vector3(Center.x, y, Center.z),
                    Forward = Forward,
                    Right = Right
                };
            }

            public LaneFrame WithY(float y) => new LaneFrame
            {
                Center = new Vector3(Center.x, y, Center.z),
                Forward = Forward,
                Right = Right
            };
        }

        // Single source of truth kurva jalan dari Tools/Blender/build_ch2_snow_valley.py
        public static readonly Vector3[] Z0ClimbCtrl =
        {
            new Vector3(0f, 0.85f, -142f),
            new Vector3(-10f, 2.10f, -116f),
            new Vector3(4f, 3.20f, -104f),
            new Vector3(0f, 3.80f, -96f),
            new Vector3(0f, 3.80f, -92f)
        };

        public static readonly Vector3[] Z0UpperClimbCtrl =
        {
            new Vector3(0f, 5.40f, -80f),
            new Vector3(0f, 5.60f, -68f),
            new Vector3(-6f, 7.20f, -46f),
            new Vector3(-4f, 7.40f, -38f),
            new Vector3(-4f, 10.40f, -24f),
            new Vector3(-2f, 10.60f, -16f)
        };

        public static readonly Vector3[] Z0DescentCtrl =
        {
            new Vector3(-2f, 10.60f, -16f),
            new Vector3(0f, 10.40f, 2f),
            new Vector3(4f, 7.00f, 20f),
            new Vector3(0f, 3.60f, 38f),
            new Vector3(0f, 1.35f, 58f),
            new Vector3(0f, 1.15f, 70f)
        };

        public static readonly Vector3[] Adv1CavernCtrl =
        {
            new Vector3(32f, 1.60f, 132f),
            new Vector3(50f, 1.80f, 154f),
            new Vector3(52f, 1.80f, 176f),
            new Vector3(50f, 2.00f, 198f),
            new Vector3(46f, 2.00f, 218f),
            new Vector3(34f, 3.80f, 240f),
            new Vector3(24f, 4.20f, 256f),
            new Vector3(15f, 2.20f, 276f),
            new Vector3(10f, 2.00f, 294f),
            new Vector3(-16f, 2.20f, 336f),
            new Vector3(-16f, 2.20f, 342f)
        };

        public static readonly Vector3[] Adv1ExitRibbonCtrl =
        {
            new Vector3(-6f, 5.40f, 376f),
            new Vector3(0f, 3.80f, 412f),
            new Vector3(8f, 2.10f, 444f),
            new Vector3(12f, 2.12f, 454f)
        };

        public static readonly Vector3[] Adv2MazeCtrl =
        {
            new Vector3(20f, 10.0f, 1266f),
            new Vector3(32f, 4.0f, 1292f),
            new Vector3(36f, 2.4f, 1312f),
            new Vector3(46f, 2.4f, 1326f),
            new Vector3(58f, 0.45f, 1348f)
        };

        public static readonly Vector3[] Adv3ConduitWestCtrl =
        {
            new Vector3(52f, 8.0f, 2014f),
            new Vector3(41f, 8.0f, 2030f),
            new Vector3(41f, 8.0f, 2052f),
            new Vector3(41f, 8.0f, 2068f),
            new Vector3(41f, 8.0f, 2124f),
            new Vector3(56f, 8.0f, 2138f)
        };

        public static readonly Vector3[] Adv3ConduitEastCtrl =
        {
            new Vector3(52f, 8.0f, 2014f),
            new Vector3(63f, 8.0f, 2030f),
            new Vector3(63f, 8.0f, 2088f),
            new Vector3(63f, 8.0f, 2106f),
            new Vector3(63f, 8.0f, 2124f),
            new Vector3(56f, 8.0f, 2138f)
        };

        public static readonly Vector3[] Adv4WestBranchCtrl =
        {
            new Vector3(92f, 2.2f, 2874f),
            new Vector3(62f, 2.4f, 2920f),
            new Vector3(62f, 2.4f, 2954f),
            new Vector3(62f, 2.4f, 3024f),
            new Vector3(66f, 2.4f, 3046f),
            new Vector3(92f, 2.4f, 3082f)
        };

        public static readonly Vector3[] Adv4EastBranchCtrl =
        {
            new Vector3(92f, 2.2f, 2874f),
            new Vector3(116f, 2.4f, 2912f),
            new Vector3(122f, 2.4f, 2942f),
            new Vector3(122f, 2.4f, 2994f),
            new Vector3(114f, 2.4f, 3024f),
            new Vector3(92f, 2.4f, 3082f)
        };

        public static LaneFrame FrameFromYaw(Vector3 center, float yawDeg)
        {
            float rad = yawDeg * Mathf.Deg2Rad;
            Vector3 fwd = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)).normalized;
            return new LaneFrame
            {
                Center = center,
                Forward = fwd,
                Right = new Vector3(fwd.z, 0f, -fwd.x)
            };
        }

        public static LaneFrame FrameBetween(Vector3 start, Vector3 end, float t = 0.5f)
        {
            Vector3 delta = new Vector3(end.x - start.x, 0f, end.z - start.z);
            Vector3 fwd = delta.sqrMagnitude > 1e-4f ? delta.normalized : Vector3.forward;
            return new LaneFrame
            {
                Center = Vector3.Lerp(start, end, Mathf.Clamp01(t)),
                Forward = fwd,
                Right = new Vector3(fwd.z, 0f, -fwd.x)
            };
        }

        public static Vector3 EvalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public static List<Vector3> SampleCatmullRomChain(Vector3[] ctrl, int substeps = 16)
        {
            var pts = new List<Vector3>(ctrl.Length * substeps);
            if (ctrl == null || ctrl.Length == 0) return pts;
            if (ctrl.Length == 1) { pts.Add(ctrl[0]); return pts; }

            int n = ctrl.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = ctrl[Mathf.Max(0, i - 1)];
                Vector3 p1 = ctrl[i];
                Vector3 p2 = ctrl[i + 1];
                Vector3 p3 = ctrl[Mathf.Min(n - 1, i + 2)];
                for (int s = 0; s < substeps; s++)
                    pts.Add(EvalCatmullRom(p0, p1, p2, p3, s / (float)substeps));
            }
            pts.Add(ctrl[n - 1]);
            return pts;
        }

        /// <summary>
        /// Mengembalikan LaneFrame eksak pada koordinat Z tertentu di kurva Catmull-Rom monoton Z.
        /// </summary>
        public static LaneFrame SampleFrameAtZ(Vector3[] ctrl, float targetZ)
        {
            var pts = SampleCatmullRomChain(ctrl, 16);
            if (pts.Count == 0) return FrameFromYaw(Vector3.zero, 0f);
            if (pts.Count == 1) return FrameFromYaw(pts[0], 0f);

            int segIdx = pts.Count - 2;
            float u = 1f;
            if (targetZ <= pts[0].z)
            {
                segIdx = 0;
                u = 0f;
            }
            else if (targetZ < pts[pts.Count - 1].z)
            {
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    if (targetZ >= pts[i].z - 1e-4f && targetZ <= pts[i + 1].z + 1e-4f)
                    {
                        segIdx = i;
                        float dz = pts[i + 1].z - pts[i].z;
                        u = Mathf.Abs(dz) > 1e-4f ? Mathf.Clamp01((targetZ - pts[i].z) / dz) : 0f;
                        break;
                    }
                }
            }

            Vector3 pos = Vector3.Lerp(pts[segIdx], pts[segIdx + 1], u);
            Vector3 tan = pts[segIdx + 1] - pts[segIdx];
            tan.y = 0f;
            Vector3 fwd = tan.sqrMagnitude > 1e-4f ? tan.normalized : Vector3.forward;
            return new LaneFrame
            {
                Center = pos,
                Forward = fwd,
                Right = new Vector3(fwd.z, 0f, -fwd.x)
            };
        }

        /// <summary>
        /// Raycast aman terhadap langit-langit Goa Es & trigger koin (memulai probe di refY + 12f).
        /// </summary>
        public static float SnapFloorY(float x, float z, float fallbackY, float minGroundY = float.MinValue)
        {
            var hits = Physics.RaycastAll(
                new Vector3(x, fallbackY + 12f, z),
                Vector3.down,
                32f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            float best = float.MinValue;
            foreach (var h in hits)
            {
                string n = h.collider.name;
                if (n.StartsWith("Coin_") || n.Contains("Water") || n.Contains("Cavern") || n.Contains("Ceiling") || n.Contains("Spire"))
                    continue;
                if (h.normal.y > 0.50f && Mathf.Abs(h.point.y - fallbackY) < 9.5f && h.point.y > best)
                    best = h.point.y;
            }
            float y = best > float.MinValue ? best : fallbackY;
            return Mathf.Max(y, minGroundY);
        }

        public static float MaxFloorY(float x, float z, float radius, float fallbackY)
        {
            float best = SnapFloorY(x, z, fallbackY);
            best = Mathf.Max(best, SnapFloorY(x - radius, z, fallbackY));
            best = Mathf.Max(best, SnapFloorY(x + radius, z, fallbackY));
            best = Mathf.Max(best, SnapFloorY(x, z - radius, fallbackY));
            best = Mathf.Max(best, SnapFloorY(x, z + radius, fallbackY));
            return best;
        }
    }
}
#endif
