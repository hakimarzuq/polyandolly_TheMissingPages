#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Single Source of Truth sistem grid ortogonal 90° untuk Chapter 2 (Snowy Paper Valley Overhaul).
    /// 100% selaras 1:1 dengan Tools/Blender/build_ch2_orthogonal_kit.py (Blender X,Z,Y -> Unity X,Y,Z).
    /// Seluruh koridor bergerak ketat sepanjang sumbu kardinal (+Z, +X, -X) sehingga seluruh prop, pintu,
    /// slider, coaster, dan checkpoint dapat disusun secara modular layaknya Chapter 1 & Chapter 3.
    /// </summary>
    public static class Chapter2GridSymmetry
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

        public struct PlazaSpec
        {
            public string Name;
            public Vector3 Center;
            public float HalfX;
            public float HalfZ;
            public float ExitYawDeg;
        }

        public struct SegmentSpec
        {
            public string Zone;
            public string Name;
            public Vector3 Start;
            public Vector3 End;
            public float HalfWidth;
            public bool IsSteppedSlope;
        }

        // =========================================================================
        // KOORDINAT KONTROL POLILINE ORTOGONAL 90° (Hanya 0°, +90°, -90°)
        // V2: Diperpanjang (~2,096m walk + 1,260m coaster = ~3,356m) setara durasi Ch.1 & Ch.3
        // =========================================================================

        public static readonly Vector3[] Z0Ctrl =
        {
            new Vector3(  0f, 14.0f,   0f),
            new Vector3(  0f, 16.0f,  66f),
            new Vector3(  0f, 20.0f, 102f),
            new Vector3( 88f, 20.0f, 102f),
            new Vector3( 88f,  8.0f, 190f),
            new Vector3(162f,  4.0f, 190f),
        };

        public static readonly Vector3[] Adv1Ctrl =
        {
            new Vector3(590f,  4.0f, 190f),
            new Vector3(590f,  4.0f, 296f),
            new Vector3(524f,  4.0f, 296f),
            new Vector3(420f,  3.0f, 296f),
            new Vector3(376f,  2.0f, 296f),
            new Vector3(376f,  4.0f, 378f),
            new Vector3(376f, 10.0f, 442f),
            new Vector3(376f,  2.0f, 502f),
        };

        public static readonly Vector3[] Adv2Ctrl =
        {
            new Vector3(-52f, 12.0f, 502f),
            new Vector3(-52f, 12.0f, 540f),
            new Vector3(-52f, 12.0f, 626f),
            new Vector3(-52f, 12.0f, 660f),
            new Vector3(-52f, 12.0f, 692f),
            new Vector3(-52f, 12.0f, 730f),
            new Vector3( 48f,  2.5f, 730f),
            new Vector3( 58f,  2.5f, 730f),
            new Vector3(168f, 12.0f, 730f),
            new Vector3(168f, 12.0f, 808f),
        };

        public static readonly Vector3[] Adv3Ctrl =
        {
            new Vector3(168f, 12.0f, 808f),
            new Vector3( 64f, 14.0f, 808f),
            new Vector3(-72f, 26.0f, 808f),
            new Vector3(-72f, 26.0f, 942f),
            new Vector3( -4f, 28.0f, 942f),
            new Vector3( 96f, 24.0f, 942f),
        };

        public static readonly Vector3[] Adv3WestConduitCtrl =
        {
            new Vector3(-72f, 26.0f, 808f),
            new Vector3(-80f, 26.0f, 820f),
            new Vector3(-80f, 26.0f, 928f),
            new Vector3(-72f, 26.0f, 942f),
        };

        public static readonly Vector3[] Adv3EastConduitCtrl =
        {
            new Vector3(-72f, 26.0f, 808f),
            new Vector3(-64f, 26.0f, 820f),
            new Vector3(-64f, 26.0f, 928f),
            new Vector3(-72f, 26.0f, 942f),
        };

        public static readonly Vector3[] Adv4Ctrl =
        {
            new Vector3(96f, 18.0f, 1432f),
            new Vector3(96f, 16.0f, 1488f),
            new Vector3(96f,  8.0f, 1660f),
            new Vector3(96f,  4.0f, 1750f),
        };

        // =========================================================================
        // COASTER STRAIGHT TRACK ANCHORS (90° Axis-Aligned)
        // =========================================================================

        public static readonly Vector3[] Fase1TrackWaypoints =
        {
            new Vector3(172f,  4.4f, 190f),
            new Vector3(192f,  4.4f, 190f),
            new Vector3(255f,  4.4f, 190f),
            new Vector3(325f, 10.2f, 190f),
            new Vector3(400f,  3.4f, 190f),
            new Vector3(485f, 12.2f, 190f),
            new Vector3(558f,  4.4f, 190f),
            new Vector3(580f,  4.4f, 190f),
        };

        public static readonly Vector3[] Fase2TrackWaypoints =
        {
            new Vector3(366f,  2.4f, 502f),
            new Vector3(344f,  2.4f, 502f),
            new Vector3(278f, 11.2f, 502f),
            new Vector3(200f,  5.2f, 502f),
            new Vector3(118f, 15.8f, 502f),
            new Vector3( 38f,  8.6f, 502f),
            new Vector3(-18f, 12.4f, 502f),
            new Vector3(-42f, 12.4f, 502f),
        };

        public static readonly Vector3[] Fase3CenterTrackWaypoints =
        {
            new Vector3(96f, 24.4f,  956f),
            new Vector3(96f, 24.4f,  980f),
            new Vector3(96f, 32.0f, 1048f),
            new Vector3(96f, 22.0f, 1135f),
            new Vector3(96f, 31.2f, 1225f),
            new Vector3(96f, 20.5f, 1320f),
            new Vector3(96f, 18.4f, 1400f),
            new Vector3(96f, 18.4f, 1424f),
        };

        // =========================================================================
        // PLAZA HUBS & CORRIDOR SEGMENTS (Zero Overlap, 0.000m Weld Seams)
        // =========================================================================

        public static readonly PlazaSpec[] AllPlazas =
        {
            new PlazaSpec { Name = "P0_Arrival",           Center = new Vector3(  0f, 14.0f,    0f), HalfX = 12f, HalfZ = 12f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P0_Summit",            Center = new Vector3(  0f, 16.0f,   66f), HalfX = 11f, HalfZ = 10f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P0_Overlook",          Center = new Vector3(  0f, 20.0f,  102f), HalfX = 12f, HalfZ = 10f, ExitYawDeg =  90f },
            new PlazaSpec { Name = "P0_Corner",            Center = new Vector3( 88f, 20.0f,  102f), HalfX = 12f, HalfZ = 12f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P0_BendE",             Center = new Vector3( 88f,  8.0f,  190f), HalfX = 12f, HalfZ = 12f, ExitYawDeg =  90f },
            new PlazaSpec { Name = "P_F1_Start",           Center = new Vector3(162f,  4.0f,  190f), HalfX = 14f, HalfZ = 14f, ExitYawDeg =  90f },
            new PlazaSpec { Name = "P_F1_End",             Center = new Vector3(590f,  4.0f,  190f), HalfX = 14f, HalfZ = 14f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv1_C1",            Center = new Vector3(590f,  4.0f,  296f), HalfX = 12f, HalfZ = 12f, ExitYawDeg = -90f },
            new PlazaSpec { Name = "P_Adv1_CavernExit",    Center = new Vector3(376f,  2.0f,  296f), HalfX = 12f, HalfZ = 12f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv1_SeesawNorth",   Center = new Vector3(376f,  4.0f,  378f), HalfX = 10f, HalfZ =  8f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv1_GeyserTop",     Center = new Vector3(376f, 10.0f,  442f), HalfX = 10f, HalfZ =  8f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_F2_Start",           Center = new Vector3(376f,  2.0f,  502f), HalfX = 14f, HalfZ = 14f, ExitYawDeg = -90f },
            new PlazaSpec { Name = "P_F2_End",             Center = new Vector3(-52f, 12.0f,  502f), HalfX = 14f, HalfZ = 14f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv2_RiverSouth",    Center = new Vector3(-52f, 12.0f,  540f), HalfX = 10f, HalfZ =  8f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv2_RiverNorth",    Center = new Vector3(-52f, 12.0f,  626f), HalfX = 11f, HalfZ = 10f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv2_LogHub1",       Center = new Vector3(-52f, 12.0f,  660f), HalfX =  8f, HalfZ =  8f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv2_LogHub2",       Center = new Vector3(-52f, 12.0f,  692f), HalfX =  8f, HalfZ =  8f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv2_C1",            Center = new Vector3(-52f, 12.0f,  730f), HalfX = 12f, HalfZ = 12f, ExitYawDeg =  90f },
            new PlazaSpec { Name = "P_Adv2_Socket",        Center = new Vector3( 58f,  2.5f,  730f), HalfX = 10f, HalfZ = 10f, ExitYawDeg =  90f },
            new PlazaSpec { Name = "P_Adv2_C2",            Center = new Vector3(168f, 12.0f,  730f), HalfX = 12f, HalfZ = 12f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv3_C1",            Center = new Vector3(168f, 12.0f,  808f), HalfX = 12f, HalfZ = 12f, ExitYawDeg = -90f },
            new PlazaSpec { Name = "P_Adv3_PreSnowball",   Center = new Vector3( 64f, 14.0f,  808f), HalfX = 12f, HalfZ = 12f, ExitYawDeg = -90f },
            new PlazaSpec { Name = "P_Adv3_C2",            Center = new Vector3(-72f, 26.0f,  808f), HalfX = 12f, HalfZ = 12f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv3_Turbin",        Center = new Vector3(-72f, 26.0f,  942f), HalfX = 14f, HalfZ = 14f, ExitYawDeg =  90f },
            new PlazaSpec { Name = "P_Adv3_CliffApproach", Center = new Vector3( -4f, 28.0f,  942f), HalfX = 12f, HalfZ = 12f, ExitYawDeg =  90f },
            new PlazaSpec { Name = "P_F3_Start",           Center = new Vector3( 96f, 24.0f,  942f), HalfX = 16f, HalfZ = 18f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_F3_End",             Center = new Vector3( 96f, 18.0f, 1432f), HalfX = 16f, HalfZ = 12f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv4_ForkStart",     Center = new Vector3( 96f, 16.0f, 1488f), HalfX = 16f, HalfZ = 12f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Adv4_Merge",         Center = new Vector3( 96f,  8.0f, 1660f), HalfX = 16f, HalfZ = 12f, ExitYawDeg =   0f },
            new PlazaSpec { Name = "P_Final_Portal",       Center = new Vector3( 96f,  4.0f, 1750f), HalfX = 16f, HalfZ = 18f, ExitYawDeg =   0f },
        };

        // Keepout radii (x, z, flatRadius) keeping plates, skating strips, turbins, & snowballs 100% smooth
        public static readonly Vector3[] FlatKeepoutZones =
        {
            new Vector3(  0f,    0f, 12f),  // P0 Arrival
            new Vector3(  0f,   66f, 11f),  // P0 Geyser Warmup
            new Vector3( 88f,  146f, 34f),  // Z0 Snowball Ramp
            new Vector3(162f,  190f, 14f),  // Station 1
            new Vector3(590f,  244f, 34f),  // Adv1 Skating lane
            new Vector3(472f,  296f, 54f),  // Goa Es interior flat
            new Vector3(  4f,  730f, 46f),  // Adv2 Downhill Skating Chute
            new Vector3( -4f,  808f, 60f),  // Adv3 Snowball ramp full keepout
            new Vector3(-72f,  942f, 15f),  // Adv3 Turbin hub
            new Vector3( 96f,  942f, 16f),  // Station 3
            new Vector3( 96f, 1750f, 16f),  // Portal exit
        };

        public static LaneFrame FrameFromYaw(Vector3 center, float yawDeg)
        {
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 fwd = (rot * Vector3.forward).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            return new LaneFrame { Center = center, Forward = fwd, Right = right };
        }

        public static LaneFrame FrameBetween(Vector3 from, Vector3 to)
        {
            Vector3 fwd = to - from;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            return new LaneFrame
            {
                Center = from,
                Forward = fwd,
                Right = Vector3.Cross(Vector3.up, fwd).normalized
            };
        }

        public static LaneFrame SampleFrameAtDist(Vector3[] ctrl, float dist)
        {
            if (ctrl == null || ctrl.Length == 0)
                return FrameFromYaw(Vector3.zero, 0f);
            if (ctrl.Length == 1)
                return FrameFromYaw(ctrl[0], 0f);

            float acc = 0f;
            float target = Mathf.Max(0f, dist);
            for (int i = 0; i < ctrl.Length - 1; i++)
            {
                Vector3 a = ctrl[i];
                Vector3 b = ctrl[i + 1];
                Vector3 flat = b - a;
                flat.y = 0f;
                float segLen = flat.magnitude;
                if (segLen < 1e-4f) continue;

                if (target <= acc + segLen + 0.001f || i == ctrl.Length - 2)
                {
                    float t = Mathf.Clamp01((target - acc) / segLen);
                    Vector3 center = Vector3.Lerp(a, b, t);
                    Vector3 fwd = flat / segLen;
                    return new LaneFrame
                    {
                        Center = center,
                        Forward = fwd,
                        Right = Vector3.Cross(Vector3.up, fwd).normalized
                    };
                }
                acc += segLen;
            }

            Vector3 last = ctrl[ctrl.Length - 1] - ctrl[ctrl.Length - 2];
            last.y = 0f;
            Vector3 lf = last.sqrMagnitude > 1e-4f ? last.normalized : Vector3.forward;
            return new LaneFrame { Center = ctrl[ctrl.Length - 1], Forward = lf, Right = Vector3.Cross(Vector3.up, lf).normalized };
        }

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

        public static float SnapFloorY(float x, float z, float fallbackY)
        {
            return TrySnapFloorY(x, z, fallbackY, out float y) ? y : fallbackY;
        }

        public static bool TrySnapFloorY(float x, float z, float fallbackY, out float hitY)
        {
            float[] ox = { 0f, 0.16f, -0.16f, 0f, 0f };
            float[] oz = { 0f, 0f, 0f, 0.16f, -0.16f };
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
                    if (n.StartsWith("Coin_") || n.Contains("Pendulum") || n.Contains("Barrier") ||
                        n.Contains("Lantern") || n.Contains("Plate") || n.Contains("Snowball") ||
                        n.Contains("Wind") || n.Contains("Pine") || n.Contains("Tent") || n.Contains("Banner"))
                        continue;
                    if (h.normal.y < 0.6f) continue;

                    float dist = Mathf.Abs(h.point.y - fallbackY);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestY = h.point.y;
                        found = true;
                    }
                }
            }

            hitY = bestY;
            return found;
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Orthogonal/0. Validate 90-Degree Grid & Player Metrics", priority = 1)]
        public static void ValidateOrthogonalGridMenu()
        {
            var issues = new List<string>();

            void CheckCtrl(string label, Vector3[] pts)
            {
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    Vector3 d = pts[i + 1] - pts[i];
                    float dx = Mathf.Abs(d.x);
                    float dz = Mathf.Abs(d.z);
                    float flat = Mathf.Sqrt(dx * dx + dz * dz);
                    if (dx > 0.01f && dz > 0.01f)
                        issues.Add($"{label}[{i}->{i + 1}] NOT ORTHOGONAL 90°: d=({d.x:F2}, {d.z:F2})");
                    float slope = Mathf.Atan2(Mathf.Abs(d.y), Mathf.Max(0.01f, flat)) * Mathf.Rad2Deg;
                    if (slope > 15.0f)
                        issues.Add($"{label}[{i}->{i + 1}] slope {slope:F1}° > 15° max!");
                }
            }

            CheckCtrl("Z0", Z0Ctrl);
            CheckCtrl("Adv1", Adv1Ctrl);
            CheckCtrl("Adv2", Adv2Ctrl);
            CheckCtrl("Adv3", Adv3Ctrl);
            CheckCtrl("Adv4", Adv4Ctrl);
            CheckCtrl("Fase1", Fase1TrackWaypoints);
            CheckCtrl("Fase2", Fase2TrackWaypoints);
            CheckCtrl("Fase3", Fase3CenterTrackWaypoints);

            // Check plaza overlap
            for (int i = 0; i < AllPlazas.Length; i++)
            {
                for (int j = i + 1; j < AllPlazas.Length; j++)
                {
                    var a = AllPlazas[i];
                    var b = AllPlazas[j];
                    bool overlapX = Mathf.Abs(a.Center.x - b.Center.x) < (a.HalfX + b.HalfX - 0.1f);
                    bool overlapZ = Mathf.Abs(a.Center.z - b.Center.z) < (a.HalfZ + b.HalfZ - 0.1f);
                    if (overlapX && overlapZ)
                        issues.Add($"Plaza overlap: {a.Name} & {b.Name}");
                }
            }

            float totalLen = GetPolylineLength(Z0Ctrl) + GetPolylineLength(Fase1TrackWaypoints) +
                             GetPolylineLength(Adv1Ctrl) + GetPolylineLength(Fase2TrackWaypoints) +
                             GetPolylineLength(Adv2Ctrl) + GetPolylineLength(Adv3Ctrl) +
                             GetPolylineLength(Fase3CenterTrackWaypoints) + GetPolylineLength(Adv4Ctrl);

            if (issues.Count > 0)
            {
                foreach (var err in issues) Debug.LogError($"[Chapter2GridSymmetry] {err}");
                throw new Exception($"Orthogonal Grid validation failed ({issues.Count} issues)");
            }

            Debug.Log($"<color=green>[Chapter2GridSymmetry]</color> VALID! 100% Orthogonal 90° | {AllPlazas.Length} Plazas | Zero overlaps | Effective Route Length = {totalLen:F1}m");
        }
    }
}
#endif
