#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;
using Chapter1.AdventureObstacles;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Memasang dressing hutan salju alami gaya Tearaway Unfolded pada jalur Chapter 2 yang telah diperpanjang (+Z):
    /// - Mengunci objek yang sudah dihapus user (SnapshotExistingSceneDeletions + PreservedDeletions) agar tidak muncul ulang,
    /// - Pohon pinus bersalju di tebing & sepanjang lembah 3D coaster (raycast presisi),
    /// - Lentera ranting hangat, rusa origami, bunga kristal ungu di dalam Goa Es,
    /// - Papan instruksi co-op & trail koin lengkung pemandu lompatan di Zone 0..4 yang sudah diperpanjang.
    /// </summary>
    public static class Chapter2SnowDressingBuilder
    {
        // Objek yang terdeteksi telah dihapus user pada SC_Chapter2-Revisi (+ snapshot scene aktif sebelum rebuild)
        private static readonly HashSet<string> s_preservedDeletedNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Ch2_CoasterPine_9",
            "Z0_Snow_IceSpring",
            "Z0_CrashTrail_2_Coins",
            "Sign_Adv1_Seesaw"
        };

        // Koin individual yang sudah dihapus user dalam satu grup (mis. Z0_KeepWalkTrail hanya menyisakan Coin_5)
        private static readonly Dictionary<string, HashSet<string>> s_preservedSurvivingCoins =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>
        /// Mencatat objek Canopy atau Wayfinding Trail yang sengaja dihapus/dikosongkan oleh user pada scene aktif
        /// sebelum CleanupSceneForRebuild menghancurkan root lama.
        /// </summary>
        public static void SnapshotExistingSceneDeletions()
        {
            var canopy = GameObject.Find("Ch2_SnowForest_Canopy");
            if (canopy != null)
            {
                var present = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < canopy.transform.childCount; i++)
                    present.Add(canopy.transform.GetChild(i).name);

                // Jika user menghapus satu tree/lantern/stag/flake secara manual dari canopy yg sudah ada, kunci selamanya!
                for (int i = 1; i <= 26; i++)
                {
                    if (!present.Contains($"Ch2_SnowPine_{i}") && canopy.transform.childCount > 30)
                    {
                        // Abaikan indeks yang memang jatuh di jurang; catat bila pernah ter-spawn atau CoasterPine_9
                        if (i == 9) s_preservedDeletedNames.Add($"Ch2_SnowPine_{i}");
                    }
                }
                if (!present.Contains("Ch2_CoasterPine_9"))
                    s_preservedDeletedNames.Add("Ch2_CoasterPine_9");
            }

            var wf = GameObject.Find("Ch2_SnowWayfinding_CoinsAndSigns");
            if (wf != null)
            {
                for (int i = 0; i < wf.transform.childCount; i++)
                {
                    var child = wf.transform.GetChild(i);
                    if (child.name.StartsWith("Sign_"))
                    {
                        if (child.childCount == 0)
                            s_preservedDeletedNames.Add(child.name);
                        else if (child.childCount < 4)
                        {
                            var keepSign = new HashSet<string>(StringComparer.Ordinal);
                            for (int k = 0; k < child.childCount; k++) keepSign.Add(child.GetChild(k).name);
                            s_preservedSurvivingCoins[child.name] = keepSign;
                        }
                        continue;
                    }
                    if (child.childCount == 0)
                    {
                        s_preservedDeletedNames.Add($"{child.name}_Coins");
                    }
                    else
                    {
                        var keep = new HashSet<string>(StringComparer.Ordinal);
                        for (int k = 0; k < child.childCount; k++)
                            keep.Add(child.GetChild(k).name);
                        s_preservedSurvivingCoins[child.name] = keep;
                    }
                }
            }
        }

        public static bool IsPreservedDeletion(string objectName) => s_preservedDeletedNames.Contains(objectName);

        public static void DressSnowForestAndWayfinding(
            Transform dressRoot,
            Func<string, Transform, string, Vector3, Quaternion, bool, GameObject> instantiateProp,
            Dictionary<string, Material> palette)
        {
            if (dressRoot == null) return;

            Physics.SyncTransforms();

            float RayY(float x, float z, float fallbackY)
            {
                return Physics.Raycast(new Vector3(x, 160f, z), Vector3.down, out RaycastHit hit, 240f)
                    ? hit.point.y - 0.25f
                    : fallbackY;
            }

            var forestHolder = new GameObject("Ch2_SnowForest_Canopy");
            forestHolder.transform.SetParent(dressRoot, false);

            const float dzA1 = 80f;
            const float dzF1 = Chapter2SnowPuzzleStageBuilder.DZ_FASE1; // +210
            const float dzF2 = Chapter2SnowPuzzleStageBuilder.DZ_FASE2; // +340
            const float dzF3 = Chapter2SnowPuzzleStageBuilder.DZ_FASE3; // +480

            // 1. Snow Pines perched on cliff shoulders & distant snow mountains (raycast-anchored, never floating in chasm!)
            Vector3[] pineSpots =
            {
                // Zona 0 climbing shoulders (-128..-42), summit overlook (-18), & downhill descent (28..68)
                new Vector3(-14f, 1.3f, -128f), new Vector3(11f, 1.3f, -126f),
                new Vector3(17f, 5.2f, -72f), new Vector3(-13f, 10.6f, -18f),
                new Vector3(-11f, 1.4f, 66f), new Vector3(11f, 1.4f, 68f),
                // Distant mountains flanking Zona 0 & Adv 1 across chasm
                new Vector3(-106f, 18f, -110f), new Vector3(108f, 18f, -95f),
                new Vector3(-116f, 22f, 20f), new Vector3(122f, 22f, 220f),
                new Vector3(-112f, 20f, 340f), new Vector3(118f, 20f, 380f),
                // Adv 2 cliff-rim shoulders (Z=900..1350)
                new Vector3(62f, 1.6f, 1016f), new Vector3(24f, 2.0f, 1110f),
                new Vector3(-10f, 12.2f, 1228f), new Vector3(-92f, 24f, 1140f), new Vector3(146f, 24f, 1230f),
                // Adv 3 cliff-rim shoulders (Z=1770..2240)
                new Vector3(20f, 4.8f, 1816f), new Vector3(68f, 5.2f, 1858f),
                new Vector3(44f, 8.0f, 1965f), new Vector3(34f, 8.0f, 2048f),
                new Vector3(70f, 8.0f, 2100f), new Vector3(-68f, 26f, 1960f), new Vector3(172f, 28f, 2120f),
            };
            for (int i = 0; i < pineSpots.Length; i++)
            {
                string objName = $"Ch2_SnowPine_{i + 1}";
                if (IsPreservedDeletion(objName)) continue;
                float px = pineSpots[i].x, pz = pineSpots[i].z;
                float py = RayY(px, pz, pineSpots[i].y);
                if (py < -8f) continue;
                var p = instantiateProp("Ch2_SnowPine_Tree", forestHolder.transform, objName,
                    new Vector3(px, py, pz), Quaternion.Euler(0f, i * 47f, 0f), false);
                if (p != null) p.transform.localScale = Vector3.one * (0.94f + (i % 3) * 0.16f);
            }

            // Raycast-anchored Outer Mountain Pines flanking Coaster Chasms (shifted synced +Z; Ch2_CoasterPine_9 stayed deleted!)
            Vector2[] coasterPineXZ =
            {
                new Vector2(-98f, 340f + dzF1), new Vector2(138f, 375f + dzF1),
                new Vector2(-104f, 445f + dzF1), new Vector2(142f, 505f + dzF1),
                new Vector2(-94f, 580f + dzF1), new Vector2(132f, 640f + dzF1),
                new Vector2(-68f, 1085f + dzF2), new Vector2(184f, 1120f + dzF2),
                new Vector2(-64f, 1185f + dzF2), new Vector2(180f, 1255f + dzF2),
                new Vector2(-58f, 1330f + dzF2), new Vector2(174f, 1385f + dzF2),
                new Vector2(-34f, 1845f + dzF3), new Vector2(218f, 1900f + dzF3),
                new Vector2(-30f, 1980f + dzF3), new Vector2(214f, 2055f + dzF3),
                new Vector2(-24f, 2145f + dzF3), new Vector2(206f, 2235f + dzF3),
            };
            for (int i = 0; i < coasterPineXZ.Length; i++)
            {
                string objName = $"Ch2_CoasterPine_{i + 1}";
                if (IsPreservedDeletion(objName)) continue; // Honors user deletion of Ch2_CoasterPine_9!
                float cx = coasterPineXZ[i].x, cz = coasterPineXZ[i].y;
                float cy = RayY(cx, cz, 8.0f);
                if (cy < -8f) continue;
                var cp = instantiateProp("Ch2_SnowPine_Tree", forestHolder.transform, objName,
                    new Vector3(cx, cy, cz), Quaternion.Euler(0f, i * 51f, 0f), false);
                if (cp != null) cp.transform.localScale = Vector3.one * (1.28f + (i % 3) * 0.28f);
            }

            // 2. Towering Pale Birch Trunks & Bare Silhouettes anchored along extended ridge edges
            Vector3[] birchSpots =
            {
                new Vector3(-11.5f, 10.6f, -12f), new Vector3(9f, 1.35f, 58f),
                new Vector3(-22.5f, 1.4f, 95f), new Vector3(12f, 2.2f, 310f),
                new Vector3(58f, 1.8f, 1018f), new Vector3(32f, 4.0f, 1292f),
                new Vector3(44f, 7.6f, 1924f), new Vector3(66f, 8.0f, 2152f),
            };
            for (int i = 0; i < birchSpots.Length; i++)
            {
                string objName = $"Ch2_TallBirch_{i + 1}";
                if (IsPreservedDeletion(objName)) continue;
                float bx = birchSpots[i].x, bz = birchSpots[i].z;
                float by = RayY(bx, bz, birchSpots[i].y);
                if (by < -8f) continue;
                instantiateProp("Ch2_TallBirch_Tree", forestHolder.transform, objName,
                    new Vector3(bx, by, bz), Quaternion.Euler(0f, i * 61f, 0f), false);
            }

            Vector3[] silSpots =
            {
                new Vector3(-24.5f, 1.4f, 101f), new Vector3(-20f, 2.2f, 342f),
                new Vector3(58f, 2.0f, 1030f), new Vector3(45f, 8.0f, 2008f),
                new Vector3(64f, 8.0f, 2138f), new Vector3(84f, 2.4f, 3095f),
            };
            for (int i = 0; i < silSpots.Length; i++)
            {
                string objName = $"Ch2_BareSilhouette_{i + 1}";
                if (IsPreservedDeletion(objName)) continue;
                float sx = silSpots[i].x, sz = silSpots[i].z;
                float sy = RayY(sx, sz, silSpots[i].y);
                if (sy < -8f) continue;
                instantiateProp("Ch2_BareSilhouette_Tree", forestHolder.transform, objName,
                    new Vector3(sx, sy, sz), Quaternion.Euler(0f, i * 53f, 0f), false);
            }

            // 3. Warm Amber Woven Lanterns + Point Lights (100% berpasangan simetris L/R berpacu pada LaneFrame!)
            int lanternIdx = 0;
            void SpawnMirroredLanternPair(Chapter2LaneSymmetry.LaneFrame frame, float lateralDist, float fwdOffset = 0f, bool snapGround = true)
            {
                float dEff = lateralDist;
                if (snapGround)
                {
                    foreach (float mult in new[] { 1.0f, 0.80f, 0.62f })
                    {
                        float cand = lateralDist * mult;
                        Vector3 pl = frame.Offset(-cand, fwdOffset);
                        Vector3 pr = frame.Offset(+cand, fwdOffset);
                        float yL = Chapter2LaneSymmetry.SnapFloorY(pl.x, pl.z, frame.Center.y);
                        float yR = Chapter2LaneSymmetry.SnapFloorY(pr.x, pr.z, frame.Center.y);
                        if (Mathf.Abs(yL - frame.Center.y) <= 1.15f && Mathf.Abs(yR - frame.Center.y) <= 1.15f && Mathf.Abs(yL - yR) <= 0.80f)
                        {
                            dEff = cand;
                            break;
                        }
                        dEff = cand;
                    }
                }

                foreach (float sgn in new[] { -1f, 1f })
                {
                    lanternIdx++;
                    string objName = $"Ch2_WovenLantern_{lanternIdx}";
                    if (IsPreservedDeletion(objName)) continue;

                    Vector3 lp = frame.Offset(sgn * dEff, fwdOffset);
                    if (snapGround)
                        lp.y = Chapter2LaneSymmetry.SnapFloorY(lp.x, lp.z, frame.Center.y);
                    else
                        lp.y = frame.Center.y;

                    if (lp.y < -8f) continue;

                    // Menghadap simetris serong ke tengah jalur depan
                    Quaternion rot = Quaternion.Euler(0f, frame.YawDeg - sgn * 25f, 0f);
                    var lGo = instantiateProp("Ch2_WovenLantern", forestHolder.transform, objName, lp, rot, false);
                    if (lGo != null)
                    {
                        var plGo = new GameObject("WarmGlowPointLight");
                        plGo.transform.SetParent(lGo.transform, false);
                        plGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                        var pl = plGo.AddComponent<Light>();
                        pl.type = LightType.Point;
                        pl.color = new Color(1.0f, 0.66f, 0.24f);
                        pl.range = 18f;
                        pl.intensity = 6.5f;
                        pl.shadows = LightShadows.None;
                    }
                }
            }

            // Zona 0: Start (-128), sebelum & sesudah Jembatan Naik (-92.2 depan bollard agar tidak menutup papan, -78.5), IceGeyser (-38.5), Puncak (-16 & -6), Jembatan Turun (+38, +62)
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0ClimbCtrl, -128f).Grounded(), 7.6f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(0f, 3.84f, -92.5f), 0f), 6.2f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(0f, 5.40f, -78.5f), 0f), 4.8f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0UpperClimbCtrl, -38.5f).Grounded(), 4.4f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0DescentCtrl, -16f).Grounded(), 7.2f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0DescentCtrl, -6f).Grounded(), 6.2f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(0f, 3.60f, 38.0f), 0f), 2.8f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(0f, 1.35f, 62.0f), 0f), 6.0f);

            // Zona 1: Gerbang Goa Es (yaw 22.78° — di depan pelat agar tidak menutupi PuzzleSign!), kurva Goa Es (152, 208, 272), Seesaw (338), Exit Geyser (446)
            var adv1GateF = Chapter2LaneSymmetry.FrameFromYaw(new Vector3(-4.29f, 1.60f, 119.338f), 22.78f);
            SpawnMirroredLanternPair(adv1GateF, 6.2f, fwdOffset: -12.5f);
            SpawnMirroredLanternPair(adv1GateF, 5.6f, fwdOffset: -3.0f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 152f).Grounded(), 4.6f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 208f).Grounded(), 4.6f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv1CavernCtrl, 272f).Grounded(), 4.8f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(-16f, 2.20f, 338f), 10f), 5.2f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameBetween(new Vector3(8f, 2.08f, 444f), new Vector3(12f, 2.12f, 454f), 0.35f), 2.5f);

            // Zona 2: Landing Rakit (1014), Tangga Geyser (1118), Jembatan Lipat (1234->1266), Turun Maze (1308)
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(68f, 1.4f, 1014f), -26f), 6.0f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(14f, 2.2f, 1118f), -24f), 5.0f);
            var foldStartF = Chapter2LaneSymmetry.FrameBetween(new Vector3(-10f, 11.8f, 1234f), new Vector3(20f, 10.2f, 1266f), 0.0f);
            var foldEndF = Chapter2LaneSymmetry.FrameBetween(new Vector3(-10f, 11.8f, 1234f), new Vector3(20f, 10.2f, 1266f), 1.0f);
            SpawnMirroredLanternPair(foldStartF, 4.0f, fwdOffset: -4.2f);
            SpawnMirroredLanternPair(foldEndF, 4.0f, fwdOffset: +3.8f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv2MazeCtrl, 1308f).Grounded(), 4.2f);

            // Zona 3: Landing Geyser (1818), Pintu Sequence (depan pelat), Cabang Conduit (2014), Plaza Turbin (2146.5)
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameBetween(new Vector3(26f, 4.8f, 1818f), new Vector3(64f, 5.2f, 1854f), 0.0f), 5.0f);
            var seqLanternF = Chapter2LaneSymmetry.FrameBetween(new Vector3(48f, 7.6f, 1922f), new Vector3(52f, 8.0f, 1948f), 0.0f);
            SpawnMirroredLanternPair(seqLanternF, 5.4f, fwdOffset: +3.0f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(52f, 8.0f, 2014f), 0f), 5.6f);
            var z3TurbF = Chapter2LaneSymmetry.FrameBetween(new Vector3(56f, 8.0f, 2138f), new Vector3(60f, 8.0f, 2162f), 0.45f);
            SpawnMirroredLanternPair(z3TurbF, 6.8f);

            // Zona 4: Mulut Y-Fork (2874), Penggabungan (3088), Plaza Kemenangan (3142 depan papan agar tulisan 100% jelas!)
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(92f, 2.2f, 2874f), 0f), 6.4f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(92f, 2.4f, 3088f), 0f), 6.0f);
            SpawnMirroredLanternPair(Chapter2LaneSymmetry.FrameFromYaw(new Vector3(92f, 2.4f, 3142f), 0f), 6.6f);

            // 4. Giant Scroll Snow Waves, Origami Stags, Glowing Crystal Star Flowers & Backdrop Monoliths
            instantiateProp("Ch2_GiantScrollWave", forestHolder.transform, "Ch2_GiantScrollWave_Z0", new Vector3(19.5f, 3.2f, -104f), Quaternion.Euler(0f, -20f, 0f), true);
            instantiateProp("Ch2_GiantScrollWave", forestHolder.transform, "Ch2_GiantScrollWave_Adv1", new Vector3(-24f, 2.2f, 338f), Quaternion.Euler(0f, 38f, 0f), true);
            instantiateProp("Ch2_GiantScrollWave", forestHolder.transform, "Ch2_GiantScrollWave_Adv2", new Vector3(14f, 10.0f, 1272f), Quaternion.Euler(0f, -120f, 0f), true);
            instantiateProp("Ch2_GiantScrollWave", forestHolder.transform, "Ch2_GiantScrollWave_Adv3", new Vector3(72f, 8.0f, 2148f), Quaternion.Euler(0f, 90f, 0f), true);

            instantiateProp("Ch2_OrigamiStag", forestHolder.transform, "Ch2_OrigamiStag_Z0", new Vector3(-7.0f, 10.65f, -14f), Quaternion.Euler(0f, 65f, 0f), true);
            instantiateProp("Ch2_OrigamiStag", forestHolder.transform, "Ch2_OrigamiStag_CaveExit", new Vector3(12f, 2.0f, 304f), Quaternion.Euler(0f, 130f, 0f), true);
            instantiateProp("Ch2_OrigamiStag", forestHolder.transform, "Ch2_OrigamiStag_Adv2", new Vector3(44f, 2.4f, 1318f), Quaternion.Euler(0f, -45f, 0f), true);

            instantiateProp("Ch2_CrystalStarFlower", forestHolder.transform, "Ch2_StarFlower_Cave_1", new Vector3(46f, 5.0f, 158f), Quaternion.Euler(78f, -40f, 0f), false);
            instantiateProp("Ch2_CrystalStarFlower", forestHolder.transform, "Ch2_StarFlower_Cave_2", new Vector3(44f, 5.2f, 218f), Quaternion.Euler(78f, -120f, 0f), false);
            instantiateProp("Ch2_CrystalStarFlower", forestHolder.transform, "Ch2_StarFlower_Adv3", new Vector3(45f, 9.8f, 1950f), Quaternion.Euler(78f, 20f, 0f), false);

            instantiateProp("Ch2_StarCheckpointPad", forestHolder.transform, "Ch2_StarCheckpoint_Z0", new Vector3(0f, 0.88f, -134f), Quaternion.identity, false);
            instantiateProp("Ch2_WinterFence", forestHolder.transform, "Ch2_WinterFence_Z0Overlook", new Vector3(-11.0f, 10.6f, -16f), Quaternion.Euler(0f, 82f, 0f), true);
            instantiateProp("Ch2_WinterFence", forestHolder.transform, "Ch2_WinterFence_Adv1", new Vector3(-16f, 2.2f, 336f), Quaternion.Euler(0f, -40f, 0f), true);
            instantiateProp("Ch2_WinterFence", forestHolder.transform, "Ch2_WinterFence_Adv2Overlook", new Vector3(-20f, 12.2f, 1228f), Quaternion.Euler(0f, 82f, 0f), true);

            Vector3[] monolithCoords =
            {
                new Vector3(-112f, 0f, -90f), new Vector3(118f, 0f, -60f),
                new Vector3(-118f, 0f, 200f), new Vector3(128f, 0f, 220f),
                new Vector3(-102f, 0f, 670f), new Vector3(144f, 0f, 730f),
                new Vector3(-90f, 0f, 1120f), new Vector3(168f, 0f, 1240f),
                new Vector3(-62f, 0f, 1550f), new Vector3(186f, 0f, 1650f),
                new Vector3(-74f, 0f, 1980f), new Vector3(186f, 0f, 2110f),
                new Vector3(-34f, 0f, 2460f), new Vector3(218f, 0f, 2620f),
            };
            for (int i = 0; i < monolithCoords.Length; i++)
            {
                float mx = monolithCoords[i].x, mz = monolithCoords[i].z;
                var mGo = instantiateProp("Ch2_MountainMonolith", forestHolder.transform, $"Ch2_MountainMonolith_{i + 1}",
                    new Vector3(mx, RayY(mx, mz, 14f) - 7.5f, mz), Quaternion.Euler(0f, i * 42f, 0f), false);
                if (mGo != null) mGo.transform.localScale = Vector3.one * (1.28f + (i % 3) * 0.18f);
            }

            Vector3[] flakeSpots =
            {
                new Vector3(-12f, 16.5f, -16f), new Vector3(20f, 11.2f, 304f),
                new Vector3(35f, 11.5f, 1080f), new Vector3(52f, 16.5f, 2080f), new Vector3(92f, 11.5f, 2990f),
            };
            for (int i = 0; i < flakeSpots.Length; i++)
            {
                instantiateProp("Ch2_CutoutSnowflake", forestHolder.transform, $"Ch2_CutoutSnowflake_{i + 1}",
                    flakeSpots[i], Quaternion.Euler(0f, i * 64f, 0f), false);
            }

            Vector3[] cloudSpots =
            {
                new Vector3(-52f, 36f, 145f), new Vector3(68f, 42f, 590f),
                new Vector3(-38f, 38f, 1180f), new Vector3(112f, 44f, 1600f),
                new Vector3(48f, 48f, 2360f), new Vector3(138f, 40f, 2940f),
            };
            for (int i = 0; i < cloudSpots.Length; i++)
            {
                var cGo = instantiateProp("Ch2_ScrollCloud", forestHolder.transform, $"Ch2_ScrollCloud_{i + 1}",
                    cloudSpots[i], Quaternion.Euler(0f, i * 25f - 15f, 0f), false);
                if (cGo != null) cGo.transform.localScale = Vector3.one * 2.2f;
            }

            Vector3[] chasmMistSpots =
            {
                new Vector3(-48f, -15f, -110f), new Vector3(52f, -17f, -75f),
                new Vector3(-56f, -16f, 360f), new Vector3(76f, -18f, 690f),
                new Vector3(-42f, -17f, 1180f), new Vector3(112f, -18f, 1560f),
                new Vector3(-28f, -17f, 2060f), new Vector3(144f, -18f, 2500f),
            };
            for (int i = 0; i < chasmMistSpots.Length; i++)
            {
                var mCloud = instantiateProp("Ch2_ScrollCloud", forestHolder.transform, $"Ch2_ChasmMist_{i + 1}",
                    chasmMistSpots[i], Quaternion.Euler(0f, i * 32f, 0f), false);
                if (mCloud != null) mCloud.transform.localScale = new Vector3(3.2f, 1.4f, 3.2f);
            }

            // 5. Centerline-Locked Wayfinding Coin Trails & Co-op SignBoards
            var coinRoot = new GameObject("Ch2_SnowWayfinding_CoinsAndSigns");
            coinRoot.transform.SetParent(dressRoot, false);
            Material goldMat = palette.TryGetValue("Mat_Ch2_ChevronGold", out var g) ? g : null;
            Material woodMat = palette.TryGetValue("Mat_Ch2_WinterWood", out var w) ? w : null;
            Material snowMat = palette.TryGetValue("Mat_Ch2_SnowWhite", out var sw) ? sw : null;
            Material amberMat = palette.TryGetValue("Mat_Ch2_LanternAmber", out var am) ? am : null;

            BuildAllCenteredCoinTrails(coinRoot.transform, goldMat);

            if (!IsPreservedDeletion("Sign_Z0_SnowLanding"))
            {
                var s0F = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Z0ClimbCtrl, -124f).Grounded();
                Vector3 s0Pos = s0F.Offset(-6.4f); s0Pos.y = Chapter2LaneSymmetry.SnapFloorY(s0Pos.x, s0Pos.z, s0F.Center.y) + 1.85f;
                CreateWinterSignBoard(coinRoot.transform, "Sign_Z0_SnowLanding", s0Pos, Quaternion.Euler(0f, s0F.YawDeg + 20f, 0f),
                    "MENDAKI PUNCAK SALJU\n<size=72%>Daki bukit bersalju bersama menuju puncak lalu meluncur turun!</size>", woodMat, snowMat, amberMat);
            }

            if (!IsPreservedDeletion("Sign_Adv1_Seesaw"))
            {
                var s1F = Chapter2LaneSymmetry.FrameFromYaw(new Vector3(-16f, 2.2f, 344f), 10f);
                Vector3 s1Pos = s1F.Offset(-5.2f); s1Pos.y = Chapter2LaneSymmetry.SnapFloorY(s1Pos.x, s1Pos.z, 2.2f) + 1.85f;
                CreateWinterSignBoard(coinRoot.transform, "Sign_Adv1_Seesaw", s1Pos, Quaternion.Euler(0f, 22f, 0f),
                    "JEMBATAN UAP ES\n<size=72%>Meloncat lewat geyser es lalu injak ▲ untuk menaikkan jembatan!</size>", woodMat, snowMat, amberMat);
            }

            var s2F = Chapter2LaneSymmetry.SampleFrameAtZ(Chapter2LaneSymmetry.Adv2MazeCtrl, 1300f).Grounded();
            Vector3 s2Pos = s2F.Offset(-4.8f); s2Pos.y = Chapter2LaneSymmetry.SnapFloorY(s2Pos.x, s2Pos.z, s2F.Center.y) + 1.85f;
            CreateWinterSignBoard(coinRoot.transform, "Sign_Adv2_CryoCore", s2Pos, Quaternion.Euler(0f, s2F.YawDeg + 18f, 0f),
                "INTI CRYO BEKU\n<size=72%>Poly buka sekat es • Olly bawa Inti Cryo ke Altar!</size>", woodMat, snowMat, amberMat);

            var s3F = Chapter2LaneSymmetry.FrameBetween(new Vector3(56f, 8.0f, 2138f), new Vector3(60f, 8.0f, 2162f), 0.15f);
            Vector3 s3Pos = s3F.Offset(-5.8f); s3Pos.y = Chapter2LaneSymmetry.SnapFloorY(s3Pos.x, s3Pos.z, 8.0f) + 1.85f;
            CreateWinterSignBoard(coinRoot.transform, "Sign_Adv3_DualTurbin", s3Pos, Quaternion.Euler(0f, s3F.YawDeg + 16f, 0f),
                "TURBIN BADAI GANDA\n<size=72%>Slam dua tombol bersamaan menuju Fase 3!</size>", woodMat, snowMat, amberMat);
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Wayfinding/Rebuild Symmetric Dressing & Lamps Only", priority = 35)]
        public static void RebuildDressingOnlyMenu()
        {
            SnapshotExistingSceneDeletions();
            var old = GameObject.Find("Ch2_TearawaySnow_Dressing");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var dressRoot = new GameObject("Ch2_TearawaySnow_Dressing");
            DressSnowForestAndWayfinding(
                dressRoot.transform,
                (fbx, par, n, p, r, col) => Chapter2SnowObstaclesTool.InstantiateSnowProp(fbx, par, n, p, r, col, palette),
                palette);

            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }
        }

        /// <summary>
        /// Menambahkan busur koin Adv1_ExitGeyserArc secara aman di scene aktif tanpa menyentuh/mengembalikan objek lain yang dihapus user.
        /// </summary>
        public static void EnsureAdv1ExitGeyserCoinsOnly()
        {
            var wf = GameObject.Find("Ch2_SnowWayfinding_CoinsAndSigns");
            if (wf == null) return;
            var old = wf.transform.Find("Adv1_ExitGeyserArc");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            Material goldMat = palette.TryGetValue("Mat_Ch2_ChevronGold", out var g) ? g : null;
            SpawnSplineTrail(wf.transform, "Adv1_ExitGeyserArc",
                new[] { new Vector3(-9.0f, 4.45f, 357.0f), new Vector3(-6.0f, 6.25f, 376.0f) },
                2.8f, 4, goldMat, snapToGround: false);
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Upgrade SnowPine & WovenLantern Solid Materials (Non-Destructive)", priority = 38)]
        public static void ApplySolidColorPropsToCh2Scene()
        {
            const string ch2Path = "Assets/Scenes/SC_Chapter2-Revisi.unity";
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (scene.path != ch2Path && System.IO.File.Exists(ch2Path))
            {
                scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ch2Path, UnityEditor.SceneManagement.OpenSceneMode.Single);
            }

            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            var pineFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawaySnowKit/Models/Props/Ch2_SnowPine_Tree.fbx");
            var lanternFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TearawaySnowKit/Models/Props/Ch2_WovenLantern.fbx");

            Material[] ResolveMappedSlots(GameObject fbx)
            {
                if (fbx == null) return null;
                var mr = fbx.GetComponentInChildren<MeshRenderer>(true);
                if (mr == null) return null;
                var src = mr.sharedMaterials;
                var res = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    if (src[i] == null) continue;
                    string key = src[i].name;
                    int dot = key.IndexOf('.');
                    if (dot > 0) key = key.Substring(0, dot);
                    int sp = key.IndexOf(' ');
                    if (sp > 0) key = key.Substring(0, sp);
                    res[i] = palette.TryGetValue(key, out var mapped) ? mapped : src[i];
                }
                return res;
            }

            Material[] pineMats = ResolveMappedSlots(pineFbx);
            Material[] lanternMats = ResolveMappedSlots(lanternFbx);
            Mesh pineMesh = pineFbx != null ? pineFbx.GetComponentInChildren<MeshFilter>(true)?.sharedMesh : null;
            Mesh lanternMesh = lanternFbx != null ? lanternFbx.GetComponentInChildren<MeshFilter>(true)?.sharedMesh : null;

            int pineCount = 0, lanternCount = 0;
            foreach (var r in scene.GetRootGameObjects())
            {
                foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf == null) continue;
                    if (mf.name == "Kit_SnowPine_Tree_Mesh" && pineMats != null)
                    {
                        if (pineMesh != null) mf.sharedMesh = pineMesh;
                        var mr = mf.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterials = pineMats;
                        EditorUtility.SetDirty(mf.gameObject);
                        pineCount++;
                    }
                    else if (mf.name == "Kit_WovenLantern_Mesh" && lanternMats != null)
                    {
                        if (lanternMesh != null) mf.sharedMesh = lanternMesh;
                        var mr = mf.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterials = lanternMats;
                        EditorUtility.SetDirty(mf.gameObject);
                        lanternCount++;
                    }
                }
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Chapter2SnowDressingBuilder] Solid-color props applied: SnowPine={pineCount}, WovenLantern={lanternCount}");
        }

        [MenuItem("Tools/Poly & Olly/Chapter 2 Snow Valley/Wayfinding/Recenter All Coins Along Lane Centerlines", priority = 36)]
        public static void RebuildCoinsOnlyMenu()
        {
            SnapshotExistingSceneDeletions();
            Physics.SyncTransforms();

            var wf = GameObject.Find("Ch2_SnowWayfinding_CoinsAndSigns");
            if (wf == null)
            {
                var dress = GameObject.Find("Ch2_TearawaySnow_Dressing");
                wf = new GameObject("Ch2_SnowWayfinding_CoinsAndSigns");
                if (dress != null) wf.transform.SetParent(dress.transform, false);
            }

            // Preserve Sign_* children and remove only coin group containers before rebuilding
            var toDestroy = new List<GameObject>();
            for (int i = 0; i < wf.transform.childCount; i++)
            {
                var ch = wf.transform.GetChild(i);
                if (!ch.name.StartsWith("Sign_")) toDestroy.Add(ch.gameObject);
            }
            foreach (var go in toDestroy) UnityEngine.Object.DestroyImmediate(go);

            var palette = Chapter2SnowAtmosphereBuilder.BuildSnowMaterialPalette();
            Material goldMat = palette.TryGetValue("Mat_Ch2_ChevronGold", out var g) ? g : null;
            BuildAllCenteredCoinTrails(wf.transform, goldMat);

            // Keep Sign_* siblings at the end so scene hierarchy stays clean
            for (int i = wf.transform.childCount - 1; i >= 0; i--)
            {
                var ch = wf.transform.GetChild(i);
                if (ch.name.StartsWith("Sign_")) ch.SetAsLastSibling();
            }

            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }
        }

        private static void BuildAllCenteredCoinTrails(Transform coinRoot, Material goldMat)
        {
            // Zona 0: mengikuti kurva jalan mendaki menuju pusat plaza pelat tekan (0, -96) & jalur seluncur es
            Vector3[] z0ClimbSpline = SampleCatmullRomSegment(
                new[]
                {
                    new Vector3(0f, 0.85f, -142f),
                    new Vector3(-9.5f, 2.10f, -116f),
                    new Vector3(1.8f, 3.20f, -104f),
                    new Vector3(0.0f, 3.80f, -97.5f),
                    new Vector3(0.0f, 3.80f, -92f)
                },
                zMin: -124.0f, zMax: -100.0f);
            SpawnSplineTrail(coinRoot, "Z0_CrashTrail_1", z0ClimbSpline, 0.0f, 5, goldMat, snapToGround: true);

            // Z0_CrashTrail_2 kept intentionally empty to preserve user deletion!
            SpawnSplineTrail(coinRoot, "Z0_CrashTrail_2",
                new[] { new Vector3(-7f, 3.15f, -96f), new Vector3(11f, 4.65f, -72f) },
                2.8f, 6, goldMat, snapToGround: false);

            // Geyser -> Puncak Overlook
            SpawnSplineTrail(coinRoot, "Z0_CrashTrail_3",
                new[] { new Vector3(-4.0f, 8.30f, -38.5f), new Vector3(-3.3f, 10.1f, -29.0f), new Vector3(-2.2f, 11.45f, -20.0f) },
                3.4f, 5, goldMat, snapToGround: false);

            // Mengikuti Z0_Downhill_IceSlide_A ((0,2)->(4,20)) — mempertahankan Coin_5 yang tersisa bila Coin_1..4 dihapus user
            SpawnSplineTrail(coinRoot, "Z0_KeepWalkTrail",
                new[] { new Vector3(0.0f, 11.35f, 2.0f), new Vector3(3.83f, 8.15f, 19.22f) },
                0.0f, 5, goldMat, snapToGround: true);

            // Mengikuti Z0_Downhill_IceSlide_B ((4,20)->(0,38)) & jembatan kayu ((0,38)->(0,56))
            SpawnSplineTrail(coinRoot, "Z0_DownhillTrail",
                new[]
                {
                    new Vector3(3.36f, 6.95f, 22.87f),
                    new Vector3(2.40f, 5.95f, 27.20f),
                    new Vector3(0.90f, 4.65f, 33.96f),
                    new Vector3(0.00f, 3.60f, 40.60f),
                    new Vector3(0.00f, 2.65f, 48.71f),
                    new Vector3(0.00f, 2.05f, 56.00f)
                },
                0.0f, 6, goldMat, snapToGround: true);

            // Adv 1: Masuk Goa Es (jembatan tarik -> tengah Adv1_GoaEs_CrystalPatternTiles (Y=1.6) -> belokan goa)
            SpawnSplineTrail(coinRoot, "Adv1_IntoCave",
                new[]
                {
                    new Vector3(-1.0f, 1.60f, 121.0f),
                    new Vector3(8.5f, 1.60f, 125.8f),
                    new Vector3(20.0f, 1.60f, 129.2f),
                    new Vector3(32.0f, 1.60f, 132.0f),
                    new Vector3(42.5f, 1.80f, 143.5f)
                },
                0.35f, 5, goldMat, snapToGround: true, isCatmullRom: true, minGroundY: 1.60f);

            // Adv 1: Keluar Goa Es mengikuti kurva Catmull-Rom blender (24,256)->(15,276)->(10,294)->(-16,336)
            Vector3[] adv1ExitSpline = SampleCatmullRomSegment(
                new[]
                {
                    new Vector3(24f, 4.2f, 256f),
                    new Vector3(15f, 2.2f, 276f),
                    new Vector3(10f, 2.0f, 294f),
                    new Vector3(-16f, 2.2f, 336f),
                    new Vector3(-16f, 2.2f, 342f)
                },
                zMin: 294.0f, zMax: 332.0f);
            SpawnSplineTrail(coinRoot, "Adv1_CaveExit", adv1ExitSpline, 0.0f, 6, goldMat, snapToGround: true, minGroundY: 2.0f);

            // Adv 1: Lompatan Pulau Geyser Kolam -> Tebing Atas (4 koin pemandu lengkung aman)
            SpawnSplineTrail(coinRoot, "Adv1_ExitGeyserArc",
                new[] { new Vector3(-9.0f, 4.45f, 357.0f), new Vector3(-6.0f, 6.25f, 376.0f) },
                2.8f, 4, goldMat, snapToGround: false);

            // Adv 1: Lompatan Ice Geyser ke dermaga Station A (X=12 -> X=18)
            SpawnSplineTrail(coinRoot, "Adv1_BuoyJumpArc",
                new[] { new Vector3(12f, 3.05f, 454f), new Vector3(15f, 2.4f, 465f), new Vector3(18f, 1.45f, 476f) },
                4.8f, 5, goldMat, snapToGround: false);

            // Adv 2: Geyser 1 -> Geyser 2 -> Plaza Atas -> Jembatan Lipat Origami
            SpawnSplineTrail(coinRoot, "Adv2_GeyserArc",
                new[] { new Vector3(12f, 3.25f, 1126f), new Vector3(4f, 6.75f, 1146f) },
                2.8f, 4, goldMat, snapToGround: false);
            SpawnSplineTrail(coinRoot, "Adv2_PingPongArc",
                new[] { new Vector3(4f, 6.95f, 1149f), new Vector3(-2f, 8.55f, 1166f) },
                2.4f, 4, goldMat, snapToGround: false);
            SpawnSplineTrail(coinRoot, "Adv2_FoldGuide",
                new[] { new Vector3(-10f, 12.8f, 1234f), new Vector3(20f, 11.1f, 1266f) },
                0.35f, 6, goldMat, snapToGround: false);

            // Adv 3: Geyser ke Checkpoint 7 + Cabang Paralel Conduit Barat/Timur
            SpawnSplineTrail(coinRoot, "Adv3_GeyserJump",
                new[] { new Vector3(48f, 2.55f, 1790f), new Vector3(26f, 5.70f, 1816f) },
                5.0f, 5, goldMat, snapToGround: false);

            Vector3[] conduitWest = SampleCatmullRomSegment(
                new[]
                {
                    new Vector3(52f, 8.0f, 2014f),
                    new Vector3(41f, 8.0f, 2030f),
                    new Vector3(41f, 8.0f, 2052f),
                    new Vector3(41f, 8.0f, 2068f),
                    new Vector3(41f, 8.0f, 2124f),
                    new Vector3(56f, 8.0f, 2138f)
                },
                zMin: 2024.0f, zMax: 2116.0f);
            SpawnSplineTrail(coinRoot, "Adv3_ConduitTrailWest", conduitWest, 0.0f, 6, goldMat, snapToGround: true, minGroundY: 8.0f);

            Vector3[] conduitEast = SampleCatmullRomSegment(
                new[]
                {
                    new Vector3(52f, 8.0f, 2014f),
                    new Vector3(63f, 8.0f, 2030f),
                    new Vector3(63f, 8.0f, 2088f),
                    new Vector3(63f, 8.0f, 2106f),
                    new Vector3(63f, 8.0f, 2124f),
                    new Vector3(56f, 8.0f, 2138f)
                },
                zMin: 2024.0f, zMax: 2116.0f);
            SpawnSplineTrail(coinRoot, "Adv3_ConduitTrailEast", conduitEast, 0.0f, 6, goldMat, snapToGround: true, minGroundY: 8.0f);

            // Adv 4: Y-Fork Barat (mulai di mulut cabang barat -> Geyser 76,2904 -> tengah PatternTiles X=62)
            SpawnSplineTrail(coinRoot, "Adv4_WestFork",
                new[]
                {
                    new Vector3(84.5f, 2.30f, 2886f),
                    new Vector3(76.0f, 2.35f, 2904f),
                    new Vector3(62.0f, 2.40f, 2925.5f),
                    new Vector3(62.0f, 2.40f, 2948.5f),
                    new Vector3(62.0f, 2.40f, 2978f)
                },
                0.0f, 5, goldMat, snapToGround: true, isCatmullRom: true, minGroundY: 2.40f);

            // Adv 4: Y-Fork Timur (mulai di mulut cabang timur -> Log1 X=119 -> SlideSlab X=122)
            SpawnSplineTrail(coinRoot, "Adv4_EastFork",
                new[]
                {
                    new Vector3(99.5f, 2.30f, 2886f),
                    new Vector3(115.5f, 2.40f, 2912f),
                    new Vector3(119.0f, 2.45f, 2927f),
                    new Vector3(122.0f, 2.40f, 2950f),
                    new Vector3(122.0f, 2.40f, 2980f)
                },
                0.0f, 5, goldMat, snapToGround: true, isCatmullRom: true, minGroundY: 2.35f);
        }

        private static Vector3 EvalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static Vector3[] SampleCatmullRomSegment(Vector3[] ctrl, float zMin, float zMax, int substeps = 12)
        {
            var dense = new List<Vector3>();
            int n = ctrl.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = ctrl[Mathf.Max(0, i - 1)];
                Vector3 p1 = ctrl[i];
                Vector3 p2 = ctrl[i + 1];
                Vector3 p3 = ctrl[Mathf.Min(n - 1, i + 2)];
                for (int s = 0; s < substeps; s++)
                    dense.Add(EvalCatmullRom(p0, p1, p2, p3, s / (float)substeps));
            }
            dense.Add(ctrl[n - 1]);

            var cropped = new List<Vector3>();
            for (int i = 0; i < dense.Count - 1; i++)
            {
                Vector3 a = dense[i];
                Vector3 b = dense[i + 1];
                if (a.z >= zMin - 0.01f && a.z <= zMax + 0.01f)
                {
                    if (cropped.Count == 0 && i > 0 && dense[i - 1].z < zMin)
                    {
                        float u = Mathf.InverseLerp(dense[i - 1].z, a.z, zMin);
                        cropped.Add(Vector3.Lerp(dense[i - 1], a, u));
                    }
                    cropped.Add(a);
                }
                else if (a.z < zMin && b.z >= zMin)
                {
                    float u = Mathf.InverseLerp(a.z, b.z, zMin);
                    cropped.Add(Vector3.Lerp(a, b, u));
                }
                if (a.z <= zMax && b.z > zMax)
                {
                    float u = Mathf.InverseLerp(a.z, b.z, zMax);
                    cropped.Add(Vector3.Lerp(a, b, u));
                }
            }
            if (dense[dense.Count - 1].z >= zMin && dense[dense.Count - 1].z <= zMax)
                cropped.Add(dense[dense.Count - 1]);

            return cropped.Count >= 2 ? cropped.ToArray() : ctrl;
        }

        private static Vector3 SampleCurveByArcLength(Vector3[] pts, float tNorm)
        {
            if (pts == null || pts.Length == 0) return Vector3.zero;
            if (pts.Length == 1) return pts[0];

            var cumLen = new float[pts.Length];
            cumLen[0] = 0f;
            for (int i = 1; i < pts.Length; i++)
                cumLen[i] = cumLen[i - 1] + Vector2.Distance(new Vector2(pts[i - 1].x, pts[i - 1].z), new Vector2(pts[i].x, pts[i].z));

            float total = cumLen[pts.Length - 1];
            if (total < 1e-4f) return pts[0];
            float target = Mathf.Clamp01(tNorm) * total;

            for (int i = 0; i < pts.Length - 1; i++)
            {
                if (target <= cumLen[i + 1] + 1e-4f)
                {
                    float seg = cumLen[i + 1] - cumLen[i];
                    float u = seg > 1e-4f ? (target - cumLen[i]) / seg : 0f;
                    return Vector3.Lerp(pts[i], pts[i + 1], u);
                }
            }
            return pts[pts.Length - 1];
        }

        private static float SnapCoinFloorY(float x, float z, float refY, float minGroundY = float.MinValue)
        {
            var hits = Physics.RaycastAll(new Vector3(x, refY + 20f, z), Vector3.down, 48f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            foreach (var h in hits)
            {
                string n = h.collider.name;
                if (n.StartsWith("Coin_") || n.Contains("Water") || n.Contains("Cavern") || n.Contains("Ceiling") || n.Contains("Spire"))
                    continue;
                if (h.normal.y > 0.55f && Mathf.Abs(h.point.y - refY) < 10f && h.point.y > best)
                    best = h.point.y;
            }
            float baseFloor = best > float.MinValue ? best : refY;
            return Mathf.Max(baseFloor, minGroundY);
        }

        private static void SpawnSplineTrail(
            Transform parent,
            string groupName,
            Vector3[] waypoints,
            float arcHeight,
            int count,
            Material goldMat,
            bool snapToGround,
            bool isCatmullRom = false,
            float minGroundY = float.MinValue)
        {
            var g = new GameObject(groupName);
            g.transform.SetParent(parent, false);
            if (IsPreservedDeletion($"{groupName}_Coins"))
                return;

            Vector3[] curve = isCatmullRom && waypoints.Length >= 3
                ? SampleCatmullRomSegment(waypoints, -99999f, 99999f, 10)
                : waypoints;

            s_preservedSurvivingCoins.TryGetValue(groupName, out var survivingSet);

            for (int i = 0; i < count; i++)
            {
                string coinName = $"Coin_{i + 1}";
                if (survivingSet != null && survivingSet.Count > 0 && !survivingSet.Contains(coinName))
                    continue;

                float t = count <= 1 ? 0.5f : i / (float)(count - 1);
                Vector3 pos = SampleCurveByArcLength(curve, t);
                if (snapToGround)
                {
                    pos.y = SnapCoinFloorY(pos.x, pos.z, pos.y, minGroundY) + 0.88f;
                }
                pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

                var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                coin.name = coinName;
                coin.transform.SetParent(g.transform, false);
                coin.transform.position = pos;
                coin.transform.rotation = Quaternion.Euler(90f, t * 90f, 0f);
                Chapter2SnowObstaclesTool.ApplyChapter1CoinStyle(coin);
                coin.AddComponent<SimpleCollectibleBreadcrumb>();
            }
        }

        private static void CreateWinterSignBoard(Transform parent, string name, Vector3 pos, Quaternion rot, string text, Material woodMat, Material snowMat, Material accentMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = rot;

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.transform.SetParent(root.transform, false);
            board.transform.localScale = new Vector3(5.2f, 2.0f, 0.24f);
            UnityEngine.Object.DestroyImmediate(board.GetComponent<Collider>());
            if (woodMat != null) board.GetComponent<Renderer>().sharedMaterial = woodMat;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "SnowCap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            cap.transform.localScale = new Vector3(5.4f, 0.18f, 0.32f);
            UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());
            if (snowMat != null) cap.GetComponent<Renderer>().sharedMaterial = snowMat;

            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition = new Vector3(0f, -1.6f, 0.05f);
            post.transform.localScale = new Vector3(0.32f, 2.4f, 0.26f);
            UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
            if (woodMat != null) post.GetComponent<Renderer>().sharedMaterial = woodMat;

            var txtGo = new GameObject("Text_TMP");
            txtGo.transform.SetParent(root.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0f, -0.15f);
            var tmp = txtGo.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 3.0f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(4.8f, 1.8f);
        }
    }
}
#endif
