#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Sistem koordinat LaneFrame Chapter 3 (single source of truth sinkron dengan build_ch3_desert_canyon.py)
    /// untuk memastikan seluruh jembatan, pelat simbol, bandul, lentera kembar, dan koin simetris mengikuti kurva tebing.
    /// </summary>
    public static class Chapter3LaneSymmetry
    {
        public struct LaneFrame
        {
            public Vector3 Center;
            public Vector3 Forward;
            public Vector3 Right;

            public Quaternion YawRot => Forward.sqrMagnitude > 1e-4f
                ? Quaternion.LookRotation(Forward, Vector3.up)
                : Quaternion.identity;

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
        }

        // Koordinat Unity = (Blender.x, Blender.z, Blender.y) — extended orthogonal 90-deg S-Curve (~1,946m walk, +~22%) sinkron 1:1 dengan build_ch3_desert_canyon.py
        public static readonly Vector3[] Z0Ctrl =
        {
            new Vector3(-24f, 4.0f, -120f),
            new Vector3(-24f, 4.4f,  -80f),
            new Vector3(-24f, 5.2f,  -72f),
            new Vector3(-24f, 6.0f,  -26f),
            new Vector3( 12f, 6.8f,  -26f),
            new Vector3( 24f, 7.6f,  -26f),
            new Vector3( 54f, 8.2f,  -26f),
            new Vector3( 54f, 6.0f,   48f)
        };

        public static readonly Vector3[] Adv1Ctrl =
        {
            new Vector3( 54f, 10.2f, 118f),
            new Vector3( 54f, 11.4f, 158f),
            new Vector3( 20f, 12.0f, 158f),
            new Vector3(  2f, 12.8f, 158f),
            new Vector3(-58f, 14.2f, 158f),
            new Vector3(-58f, 16.6f, 246f),
            new Vector3(-58f, 17.4f, 272f),
            new Vector3(-58f, 19.0f, 352f),
            new Vector3(-58f, 19.8f, 386f),
            new Vector3(-58f, 20.8f, 410f),
            new Vector3(-58f, 22.0f, 470f)
        };

        public static readonly Vector3[] Adv2Ctrl =
        {
            new Vector3(-58f, 22.0f, 570f),
            new Vector3(-58f, 24.4f, 620f),
            new Vector3( 66f, 30.8f, 620f),
            new Vector3( 66f, 34.4f, 720f),
            new Vector3( 66f, 35.4f, 736f),
            new Vector3( 66f, 40.6f, 878f),
            new Vector3( 66f, 42.0f, 916f)
        };

        public static readonly Vector3[] Adv3Ctrl =
        {
            new Vector3( 66f, 42.0f, 1056f),
            new Vector3( 66f, 42.5f, 1156f),
            new Vector3(-56f, 46.0f, 1156f),
            new Vector3(-56f, 48.0f, 1214f),
            new Vector3(-56f, 50.4f, 1288f),
            new Vector3( -9f, 51.8f, 1288f),
            new Vector3(  0f, 54.0f, 1338f),
            new Vector3(  0f, 54.0f, 1376f)
        };

        public static float GetPolylineLength(Vector3[] ctrl)
        {
            if (ctrl == null || ctrl.Length < 2) return 0f;
            float total = 0f;
            for (int i = 0; i < ctrl.Length - 1; i++)
            {
                Vector3 d = ctrl[i + 1] - ctrl[i];
                d.y = 0f;
                total += d.magnitude;
            }
            return total;
        }

        public static LaneFrame SampleFrameAtDist(Vector3[] ctrl, float dist)
        {
            if (ctrl == null || ctrl.Length == 0)
                return new LaneFrame { Center = Vector3.zero, Forward = Vector3.forward, Right = Vector3.right };
            if (ctrl.Length == 1)
                return new LaneFrame { Center = ctrl[0], Forward = Vector3.forward, Right = Vector3.right };

            float acc = 0f;
            float target = Mathf.Max(0f, dist);
            for (int i = 0; i < ctrl.Length - 1; i++)
            {
                Vector3 a = ctrl[i];
                Vector3 b = ctrl[i + 1];
                Vector3 flat = b - a; flat.y = 0f;
                float segLen = flat.magnitude;
                if (segLen < 1e-4f) continue;

                if (target <= acc + segLen + 0.001f || i == ctrl.Length - 2)
                {
                    float t = Mathf.Clamp01((target - acc) / segLen);
                    Vector3 center = Vector3.Lerp(a, b, t);
                    Vector3 fwd = flat / segLen;
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    return new LaneFrame { Center = center, Forward = fwd, Right = right };
                }
                acc += segLen;
            }

            Vector3 last = ctrl[ctrl.Length - 1] - ctrl[ctrl.Length - 2]; last.y = 0f;
            Vector3 lf = last.sqrMagnitude > 1e-4f ? last.normalized : Vector3.forward;
            return new LaneFrame { Center = ctrl[ctrl.Length - 1], Forward = lf, Right = Vector3.Cross(Vector3.up, lf).normalized };
        }

        public static LaneFrame SampleFrameAtZ(Vector3[] ctrl, float targetZ)
        {
            if (ctrl == null || ctrl.Length == 0)
                return new LaneFrame { Center = new Vector3(0, 0, targetZ), Forward = Vector3.forward, Right = Vector3.right };
            if (ctrl.Length == 1)
                return new LaneFrame { Center = ctrl[0], Forward = Vector3.forward, Right = Vector3.right };

            for (int i = 0; i < ctrl.Length - 1; i++)
            {
                Vector3 a = ctrl[i];
                Vector3 b = ctrl[i + 1];
                float minZ = Mathf.Min(a.z, b.z);
                float maxZ = Mathf.Max(a.z, b.z);
                if (targetZ >= minZ - 0.001f && targetZ <= maxZ + 0.001f)
                {
                    float denom = b.z - a.z;
                    float t = Mathf.Abs(denom) > 1e-4f ? Mathf.Clamp01((targetZ - a.z) / denom) : 0f;
                    Vector3 center = Vector3.Lerp(a, b, t);
                    Vector3 fwd = b - a; fwd.y = 0f;
                    if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                    fwd.Normalize();
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    return new LaneFrame { Center = center, Forward = fwd, Right = right };
                }
            }

            bool before = targetZ < ctrl[0].z;
            Vector3 pA = before ? ctrl[0] : ctrl[ctrl.Length - 2];
            Vector3 pB = before ? ctrl[1] : ctrl[ctrl.Length - 1];
            Vector3 f = pB - pA; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            f.Normalize();
            return new LaneFrame
            {
                Center = before ? ctrl[0] : ctrl[ctrl.Length - 1],
                Forward = f,
                Right = Vector3.Cross(Vector3.up, f).normalized
            };
        }

        public static float SnapFloorY(float x, float z, float fallbackY)
        {
            return TrySnapFloorY(x, z, fallbackY, out float hitY) ? hitY : fallbackY;
        }

        public static bool TrySnapFloorY(float x, float z, float fallbackY, out float hitY)
        {
            // Cek titik tepat plus offset mikro bila tepat menyentuh sambungan vertikal (ny=0) antar segment ribbon/plaza
            float[] ox = { 0f, 0.18f, -0.18f, 0f, 0f };
            float[] oz = { 0f, 0f, 0f, 0.18f, -0.18f };
            float bestY = fallbackY;
            float bestDist = float.MaxValue;
            bool found = false;

            for (int k = 0; k < ox.Length; k++)
            {
                Vector3 origin = new Vector3(x + ox[k], fallbackY + 12f, z + oz[k]);
                RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 40f);
                for (int i = 0; i < hits.Length; i++)
                {
                    var h = hits[i];
                    if (h.collider == null || h.collider.isTrigger) continue;
                    string n = h.collider.gameObject.name;
                    if (n.StartsWith("Coin_") || n.Contains("Pendulum") || n.Contains("Barrier") || n.Contains("Monolith") || n.Contains("Lantern") || n.Contains("Orb") || n.Contains("Plate") || n.Contains("Wind"))
                        continue;
                    if (h.normal.y < 0.6f) continue;

                    float dy = Mathf.Abs(h.point.y - fallbackY);
                    if (dy < 6.5f && dy < bestDist)
                    {
                        bestDist = dy;
                        bestY = h.point.y;
                        found = true;
                    }
                }
                if (found) break;
            }

            hitY = found ? bestY : fallbackY;
            return found;
        }

        public static bool IsTerrainCollider(Collider col)
        {
            if (col == null || col.isTrigger) return false;
            string n = col.gameObject.name;
            return n.StartsWith("Ch3_Terrain_") || n.StartsWith("Ch3_Arena_") || n.StartsWith("Platform_Phase");
        }

        public static bool TrySnapTerrainOnlyFloorY(float x, float z, float fallbackY, out float hitY)
        {
            float[] ox = { 0f, 0.14f, -0.14f, 0f, 0f };
            float[] oz = { 0f, 0f, 0f, 0.14f, -0.14f };
            float bestY = fallbackY;
            float bestDist = float.MaxValue;
            bool found = false;

            for (int k = 0; k < ox.Length; k++)
            {
                Vector3 origin = new Vector3(x + ox[k], fallbackY + 12f, z + oz[k]);
                RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 40f);
                for (int i = 0; i < hits.Length; i++)
                {
                    var h = hits[i];
                    if (!IsTerrainCollider(h.collider)) continue;
                    if (h.normal.y < 0.6f) continue;

                    float dy = Mathf.Abs(h.point.y - fallbackY);
                    if (dy < 6.5f && dy < bestDist)
                    {
                        bestDist = dy;
                        bestY = h.point.y;
                        found = true;
                    }
                }
                if (found) break;
            }

            hitY = found ? bestY : fallbackY;
            return found;
        }

        public static bool IsFootprintGrounded(Vector3 center, Quaternion rot, float halfX, float halfZ, float refY, float maxDy = 1.0f)
        {
            // Check center + 4 corners + 4 edge midpoints strictly against terrain colliders
            float[,] pts = {
                { 0f, 0f },
                { -halfX, -halfZ }, { halfX, -halfZ }, { -halfX, halfZ }, { halfX, halfZ },
                { 0f, -halfZ }, { 0f, halfZ }, { -halfX, 0f }, { halfX, 0f }
            };
            Quaternion yawOnly = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 wp = center + yawOnly * new Vector3(pts[i, 0], 0f, pts[i, 1]);
                if (!TrySnapTerrainOnlyFloorY(wp.x, wp.z, refY, out float gy)) return false;
                if (Mathf.Abs(gy - refY) > maxDy) return false;
            }
            return true;
        }

        public static bool TryFindSafeInsetPosition(
            Vector3 desired, Vector3 moveToward, Quaternion rot, float halfX, float halfZ,
            float refY, out Vector3 safePos, float maxShift = 4.0f, float step = 0.4f, float maxDy = 1.0f)
        {
            Vector3 dir = moveToward - desired;
            dir.y = 0f;
            float dist = dir.magnitude;
            Vector3 u = dist > 1e-4f ? dir / dist : Vector3.zero;
            float limit = Mathf.Min(maxShift, Mathf.Max(0f, dist));

            for (float s = 0f; s <= limit + 0.001f; s += step)
            {
                Vector3 cand = desired + u * s;
                if (TrySnapTerrainOnlyFloorY(cand.x, cand.z, refY, out float cy)
                    && IsFootprintGrounded(cand, rot, halfX, halfZ, cy, maxDy))
                {
                    safePos = new Vector3(cand.x, cy, cand.z);
                    return true;
                }
            }
            safePos = desired;
            return false;
        }

        public static List<Vector3> SampleStraightOrCurvedPoints(Vector3[] ctrl, float zStart, float zEnd, int count)
        {
            var pts = new List<Vector3>(Mathf.Max(2, count));
            if (count <= 1)
            {
                pts.Add(SampleFrameAtZ(ctrl, (zStart + zEnd) * 0.5f).Grounded(0.85f).Center);
                return pts;
            }
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float z = Mathf.Lerp(zStart, zEnd, t);
                pts.Add(SampleFrameAtZ(ctrl, z).Grounded(0.85f).Center);
            }
            return pts;
        }
    }
}
#endif
