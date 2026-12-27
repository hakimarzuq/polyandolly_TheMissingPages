using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Idempotent builder populating Chapter 4 (Act 1 -> Act 2 -> Act 3 -> Grand Sky-Castle)
    /// with lush vertex-pinned wind-animated foliage, hanging cliff vines, courtyard storytelling props,
    /// Ch3-inspired royal road pennants & vertical banners, and 38 fluttering spire flags atop every
    /// Grand Castle spire, watchtower, corner bastion, entry gate, gazebo & courtyard turret.
    /// Zero gameplay/collider obstruction!
    /// </summary>
    public static class Chapter4FoliageAndFlagsBuilder
    {
        private const string KitModelsV2 = "Assets/TearawaySkyCitadelKit/Models_V2/";
        private const string WindMatDir = "Assets/TearawaySkyCitadelKit/Materials/WindFoliage/";
        // Yaw 192° streams every pennant cleanly East-South-East (+X profile!) so full flag silhouettes read clearly from Arrival & Hero views!
        private const float DownwindYawDeg = 192f;

        public static string BuildAll(Transform genRoot, Dictionary<string, Material> kitMats)
        {
            if (genRoot == null) return "genRoot=null";
            var wm = EnsureWindMaterials();

            var root = new GameObject("Living_Foliage_And_Flags");
            root.transform.SetParent(genRoot, false);

            int spireFlags = BuildAllCastleAndTowerSpireFlags(root.transform, genRoot, kitMats, wm);
            int roadFlags  = BuildRoadsidePennantsAndHangingBanners(root.transform, kitMats, wm);
            int foliage    = BuildLushFoliageAndExtraTrees(root.transform, kitMats, wm);
            int vines      = BuildHangingCliffVines(root.transform, genRoot, kitMats, wm);
            int props      = BuildCastleStorytellingProps(root.transform, kitMats);

            // Upgrade all existing SkyPine_Tree & SkyBirch_Tree canopies inside genRoot to gentle pinned tree sway!
            int swayedTrees = ApplyWindSwayToExistingTrees(genRoot, wm);

            AssetDatabase.SaveAssets();
            return $"spireFlags={spireFlags} roadFlags={roadFlags} foliage={foliage} vines={vines} props={props} swayedTrees={swayedTrees}";
        }

        // =====================================================================
        // DEDICATED CH4 VERTEX-PINNED WIND MATERIALS (GPU INSTANCING ENABLED!)
        // =====================================================================
        private static Dictionary<string, Material> EnsureWindMaterials()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TearawaySkyCitadelKit/Materials/WindFoliage"))
                AssetDatabase.CreateFolder("Assets/TearawaySkyCitadelKit/Materials", "WindFoliage");

            Shader windSh = Shader.Find("PolyAndOlly/Ch4_WindSwayLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var dict = new Dictionary<string, Material>();

            Material MakeWind(string key, string assetName, Color col, float pinMode, float maskMin, float maskMax,
                Vector3 anchor, float amp, float freq, float flutter, float smooth = 0.20f, Color? emission = null)
            {
                string path = WindMatDir + assetName + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(windSh);
                    AssetDatabase.CreateAsset(m, path);
                }
                else
                {
                    m.shader = windSh;
                }
                m.enableInstancing = true;
                m.SetColor("_BaseColor", col);
                m.SetColor("_EmissionColor", emission ?? Color.black);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_WindPinMode", pinMode);
                m.SetFloat("_WindMaskMin", maskMin);
                m.SetFloat("_WindMaskMax", maskMax);
                m.SetVector("_WindAnchor", new Vector4(anchor.x, anchor.y, anchor.z, 0f));
                m.SetFloat("_WindAmp", amp);
                m.SetFloat("_WindFreq", freq);
                m.SetFloat("_WindFlutter", flutter);
                EditorUtility.SetDirty(m);
                dict[key] = m;
                return m;
            }

            // Mode 2: PennantAxisX (Castle Spire Pennants & Roadside Lance Pennants — stitched 100% at X=0!)
            MakeWind("spire_blue",    "Mat_Ch4Wind_SpireBlue",    new Color(0.14f, 0.34f, 0.78f), 2f, 0.06f, 4.8f, Vector3.zero, 0.62f, 3.3f, 0.16f);
            MakeWind("spire_crimson", "Mat_Ch4Wind_SpireCrimson", new Color(0.80f, 0.18f, 0.22f), 2f, 0.06f, 4.8f, Vector3.zero, 0.62f, 3.3f, 0.16f);
            MakeWind("spire_gold",    "Mat_Ch4Wind_SpireGold",    new Color(0.95f, 0.74f, 0.24f), 2f, 0.06f, 4.8f, Vector3.zero, 0.62f, 3.3f, 0.16f, 0.45f);

            MakeWind("road_blue",     "Mat_Ch4Wind_RoadBlue",     new Color(0.14f, 0.34f, 0.78f), 2f, 0.05f, 2.5f, Vector3.zero, 0.38f, 3.5f, 0.11f);
            MakeWind("road_crimson",  "Mat_Ch4Wind_RoadCrimson",  new Color(0.78f, 0.18f, 0.22f), 2f, 0.05f, 2.5f, Vector3.zero, 0.38f, 3.5f, 0.11f);
            MakeWind("road_gold",     "Mat_Ch4Wind_RoadGold",     new Color(0.94f, 0.72f, 0.24f), 2f, 0.05f, 2.5f, Vector3.zero, 0.38f, 3.5f, 0.11f, 0.45f);

            // Mode 1: HangDownY (Vertical Hanging Royal Banners pinned at crossbar Y=4.90!)
            MakeWind("banner_blue",    "Mat_Ch4Wind_BannerBlue",    new Color(0.14f, 0.34f, 0.76f), 1f, 0.08f, 2.95f, new Vector3(0, 4.90f, 0), 0.34f, 2.6f, 0.10f);
            MakeWind("banner_crimson", "Mat_Ch4Wind_BannerCrimson", new Color(0.76f, 0.17f, 0.21f), 1f, 0.08f, 2.95f, new Vector3(0, 4.90f, 0), 0.34f, 2.6f, 0.10f);
            MakeWind("banner_gold",    "Mat_Ch4Wind_BannerGold",    new Color(0.94f, 0.72f, 0.24f), 1f, 0.08f, 2.95f, new Vector3(0, 4.90f, 0), 0.34f, 2.6f, 0.10f, 0.45f);

            // Mode 1: HangDownY (Hanging Sky Vines pinned cleanly at cliff lip Y=0!)
            MakeWind("vine_emerald",  "Mat_Ch4Wind_VineEmerald",  new Color(0.28f, 0.56f, 0.22f), 1f, 0.15f, 5.4f, Vector3.zero, 0.30f, 1.9f, 0.09f, 0.14f);
            MakeWind("vine_deep",     "Mat_Ch4Wind_VineDeep",     new Color(0.15f, 0.38f, 0.18f), 1f, 0.15f, 5.4f, Vector3.zero, 0.30f, 1.9f, 0.09f, 0.12f);
            MakeWind("vine_bloom",    "Mat_Ch4Wind_VineBloom",    new Color(0.98f, 0.66f, 0.24f), 1f, 0.15f, 5.4f, Vector3.zero, 0.30f, 1.9f, 0.09f, 0.25f, new Color(0.35f, 0.20f, 0.05f));

            // Mode 0: UpFromY (Grass Tufts & Flowering Shrubs rooted 100% rigid at Y=0!)
            MakeWind("shrub_emerald", "Mat_Ch4Wind_ShrubEmerald", new Color(0.30f, 0.56f, 0.22f), 0f, 0.10f, 1.10f, Vector3.zero, 0.15f, 2.4f, 0.06f, 0.12f);
            MakeWind("shrub_deep",    "Mat_Ch4Wind_ShrubDeep",    new Color(0.16f, 0.39f, 0.18f), 0f, 0.10f, 1.10f, Vector3.zero, 0.15f, 2.4f, 0.06f, 0.10f);
            MakeWind("shrub_flower",  "Mat_Ch4Wind_ShrubFlower",  new Color(0.98f, 0.60f, 0.26f), 0f, 0.10f, 1.10f, Vector3.zero, 0.15f, 2.4f, 0.06f, 0.22f);
            MakeWind("shrub_gold",    "Mat_Ch4Wind_ShrubGold",    new Color(1.00f, 0.88f, 0.44f), 0f, 0.10f, 1.10f, Vector3.zero, 0.15f, 2.4f, 0.06f, 0.28f, new Color(0.28f, 0.20f, 0.06f));

            // Mode 3: TreeRadialY (Pine & Birch foliage — trunks Y<2.2m & core axis stay 100% rigid!)
            MakeWind("tree_emerald",  "Mat_Ch4Wind_TreeEmerald",  new Color(0.28f, 0.52f, 0.21f), 3f, 0.42f, 2.45f, new Vector3(0, 2.2f, 0), 0.20f, 1.8f, 0.06f, 0.12f);
            MakeWind("tree_deep",     "Mat_Ch4Wind_TreeDeep",     new Color(0.15f, 0.36f, 0.17f), 3f, 0.42f, 2.45f, new Vector3(0, 2.2f, 0), 0.20f, 1.8f, 0.06f, 0.10f);

            return dict;
        }

        // =====================================================================
        // 1. 38 FLUTTERING SPIRE PENNANTS ATOP EVERY CASTLE SPIRE, WATCHTOWER & BASTION!
        // =====================================================================
        private static int BuildAllCastleAndTowerSpireFlags(Transform parent, Transform genRoot, Dictionary<string, Material> kitMats, Dictionary<string, Material> wm)
        {
            var holder = new GameObject("Castle_And_Tower_Spire_Flags");
            holder.transform.SetParent(parent, false);
            int count = 0;

            void SpawnSpire(Transform targetParent, Vector3 pos, float scale, bool crimson, bool localPos = false)
            {
                var go = InstantiateFbx("Ch4V2_CastleSpire_Pennant", targetParent);
                if (go == null) return;
                count++;
                go.name = $"SpireFlag_{count:00}";
                if (localPos) go.transform.localPosition = pos;
                else go.transform.position = pos;
                // All spire flags stream downwind in the Golden-Hour breeze (with subtle organic ±5° spread)!
                go.transform.rotation = Quaternion.Euler(0f, DownwindYawDeg + ((count % 3) - 1) * 4f, 0f);
                go.transform.localScale = Vector3.one * scale;
                StyleFlagRenderers(go, kitMats, wm, isSpire: true, crimson: crimson, isHanging: false);
            }

            // A. GRAND ENTERABLE SKY-CASTLE — ALL 18 EXACT SPIRE PEAKS! (Castle origin = (0, 48, 582))
            Vector3 cBase = new Vector3(0f, 48.0f, 582.0f);
            var castleSpires = new (Vector3 off, float scale, bool crimson)[]
            {
                // 2 Colossal Imperial Twin Spires (Y_world = 257.6m — GIANT Crimson-Gold Imperial Streamers!)
                (new Vector3(-13.0f, 209.4f, 32.0f), 2.85f, true),
                (new Vector3( 13.0f, 209.4f, 32.0f), 2.85f, true),
                // 2 Upper Side Belfry Spires
                (new Vector3(-26.0f, 149.4f, 28.0f), 1.85f, false),
                (new Vector3( 26.0f, 149.4f, 28.0f), 1.85f, false),
                // 4 Mid Belfry Corner Spires
                (new Vector3(-27.5f, 133.4f, 19.5f), 1.85f, true),
                (new Vector3( 27.5f, 133.4f, 19.5f), 1.85f, true),
                (new Vector3(-27.5f, 133.4f, 44.5f), 1.85f, false),
                (new Vector3( 27.5f, 133.4f, 44.5f), 1.85f, false),
                // 2 Monumental Front Gate Keeps
                (new Vector3(-13.8f,  75.4f, -44.0f), 1.80f, false),
                (new Vector3( 13.8f,  75.4f, -44.0f), 1.80f, false),
                // 2 Front Outer Corner Keeps
                (new Vector3(-41.5f,  63.4f, -42.5f), 1.65f, true),
                (new Vector3( 41.5f,  63.4f, -42.5f), 1.65f, true),
                // 2 Back Outer Corner Keeps
                (new Vector3(-41.5f,  79.4f,  42.0f), 1.75f, false),
                (new Vector3( 41.5f,  79.4f,  42.0f), 1.75f, false),
                // 2 Inner Flying-Arch Wing Towers
                (new Vector3(-74.0f,  95.2f,  12.0f), 1.90f, true),
                (new Vector3( 74.0f,  95.2f,  12.0f), 1.90f, true),
                // 2 Outer Flying-Arch Wing Towers
                (new Vector3(-116.0f, 94.4f,   2.0f), 1.55f, false),
                (new Vector3( 116.0f, 94.4f,   2.0f), 1.55f, false),
            };
            foreach (var sp in castleSpires)
                SpawnSpire(holder.transform, cBase + sp.off, sp.scale, sp.crimson);

            // B. 6 SATELLITE WATCHTOWER ISLETS (parented directly to each Watchtower so flags bob WITH the islets!)
            var wtRoot = genRoot.Find("Satellite_Watchtowers");
            if (wtRoot != null)
            {
                bool[] tallFlags = { true, false, false, true, true, false };
                for (int i = 0; i < wtRoot.childCount && i < tallFlags.Length; i++)
                {
                    var wt = wtRoot.GetChild(i);
                    float tipY = tallFlags[i] ? 25.9f : 18.9f;
                    SpawnSpire(wt, new Vector3(0f, tipY, 0f), tallFlags[i] ? 1.35f : 1.15f, crimson: i % 2 == 0, localPos: true);
                }
            }

            // C. 6 CORNER BASTIONS (C2..C7) + 2 ENTRY GATE TURRETS + 2 ROYAL GAZEBOS + 4 PHASE 4 COURTYARD TURRETS!
            var otherSpires = new (Vector3 pos, float scale, bool crimson)[]
            {
                // Grand Castle Entry Gate Twin Towers (42, 10, 60.5)
                (new Vector3(34.2f, 32.6f, 60.5f), 1.25f, true),
                (new Vector3(49.8f, 32.6f, 60.5f), 1.25f, true),
                // 6 Corner Bastions (C2 NE, C3 SW, C4 NW, C5 SE, C6 NE, C7 SW)
                (new Vector3( 42f + 6.8f, 10.0f + 18.3f,  68f + 6.8f), 1.15f, false),
                (new Vector3(-48f - 6.8f, 15.0f + 18.3f,  68f - 6.8f), 1.15f, true),
                (new Vector3(-48f - 6.8f, 28.0f + 18.3f, 252f + 6.8f), 1.15f, false),
                (new Vector3( 46f + 6.8f, 28.0f + 18.3f, 252f - 6.8f), 1.15f, true),
                (new Vector3( 46f + 6.8f, 33.0f + 18.3f, 306f + 6.8f), 1.15f, false),
                (new Vector3(  0f - 6.8f, 36.5f + 18.3f, 306f - 6.8f), 1.15f, true),
                // 2 Royal Gazebo Roof Finials
                (new Vector3(-3f, 12.5f + 14.9f,  68f), 1.05f, false),
                (new Vector3( 0f, 28.0f + 14.9f, 252f), 1.05f, true),
                // 4 Phase 4 Outer Royal Garden Corner Turrets
                (new Vector3(-5.5f - 29.2f, 48.0f + 15.3f, 456f - 21.2f), 1.10f, false),
                (new Vector3(-5.5f + 29.2f, 48.0f + 15.3f, 456f - 21.2f), 1.10f, false),
                (new Vector3(-5.5f - 29.2f, 48.0f + 15.3f, 456f + 21.2f), 1.10f, true),
                (new Vector3(-5.5f + 29.2f, 48.0f + 15.3f, 456f + 21.2f), 1.10f, true),
            };
            foreach (var sp in otherSpires)
                SpawnSpire(holder.transform, sp.pos, sp.scale, sp.crimson);

            return count;
        }

        // =====================================================================
        // 2. CH3-INSPIRED ROADSIDE ROYAL PENNANTS & VERTICAL HANGING BANNERS!
        // =====================================================================
        private static int BuildRoadsidePennantsAndHangingBanners(Transform parent, Dictionary<string, Material> kitMats, Dictionary<string, Material> wm)
        {
            var holder = new GameObject("Royal_Road_Pennants_And_Banners");
            holder.transform.SetParent(parent, false);
            int count = 0;

            void SpawnRoadPennant(Vector3 pos, float scale, bool crimson)
            {
                var go = InstantiateFbx("Ch4V2_RoyalRoad_Pennant", holder.transform);
                if (go == null) return;
                count++;
                go.name = $"RoadPennant_{count:00}";
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, DownwindYawDeg + ((count % 3) - 1) * 6f, 0f);
                go.transform.localScale = Vector3.one * scale;
                StyleFlagRenderers(go, kitMats, wm, isSpire: false, crimson: crimson, isHanging: false);
            }

            void SpawnHangBanner(Vector3 pos, float yawDeg, float scale, bool crimson)
            {
                var go = InstantiateFbx("Ch4V2_RoyalHanging_Banner", holder.transform);
                if (go == null) return;
                count++;
                go.name = $"HangingBanner_{count:00}";
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
                go.transform.localScale = Vector3.one * scale;
                StyleFlagRenderers(go, kitMats, wm, isSpire: false, crimson: crimson, isHanging: true);
            }

            // A. Roadside Pennants along Arrival, Adv 0 corners, Phase 1, Adv 1, Phase 2, Adv 2 & Phase 3!
            var roadSpots = new (Vector3 pos, float scale, bool crimson)[]
            {
                // Act 1: Arrival Meadow & Adv 0 Corners (outside walking lanes!)
                (new Vector3(-44.0f, 0.0f, -119.5f), 0.95f, false),
                (new Vector3(-32.0f, 0.0f, -119.5f), 0.95f, true),
                (new Vector3(-44.0f, 1.0f,  -62.0f), 0.95f, false),
                (new Vector3(  2.0f, 4.5f,  -62.5f), 0.95f, true),
                (new Vector3( 48.0f, 4.5f,  -50.0f), 0.95f, false),
                (new Vector3( 36.5f, 8.0f,  -10.0f), 1.00f, false),
                (new Vector3( 47.5f, 8.0f,  -10.0f), 1.00f, true),
                // Act 2: Entry Gate approach, Adv 1 Aqueduct & Viaduct (clear of all Pistons!)
                (new Vector3( 36.8f,  8.8f,  45.0f), 1.05f, true),
                (new Vector3( 47.2f,  8.8f,  45.0f), 1.05f, false),
                (new Vector3( 31.0f, 10.2f,  63.4f), 1.00f, false),
                (new Vector3(-28.0f, 13.5f,  72.6f), 1.00f, true),
                (new Vector3(-52.8f, 19.6f, 130.0f), 1.05f, false),
                (new Vector3(-43.2f, 19.6f, 130.0f), 1.05f, true),
                (new Vector3(-52.8f, 21.0f, 146.0f), 1.05f, true),
                (new Vector3(-43.2f, 21.0f, 146.0f), 1.05f, false),
                // Act 2: Adv 2 North approach, Curtain Walls & Phase 3 approach (clear of Pistons 05 & 06!)
                (new Vector3(-52.6f, 25.0f, 228.0f), 1.05f, false),
                (new Vector3(-43.4f, 25.0f, 228.0f), 1.05f, true),
                (new Vector3( 41.4f, 29.2f, 268.0f), 1.05f, true),
                (new Vector3( 50.6f, 29.2f, 268.0f), 1.05f, false),
                (new Vector3( 41.4f, 32.0f, 290.0f), 1.05f, false),
                (new Vector3( 50.6f, 32.0f, 290.0f), 1.05f, true),
                (new Vector3( -4.6f, 37.2f, 322.0f), 1.10f, false),
                (new Vector3(  4.6f, 37.2f, 322.0f), 1.10f, true),
                // Act 3: Phase 4 Royal Garden Corners
                (new Vector3(-29.0f, 48.0f, 448.0f), 1.15f, false),
                (new Vector3( 18.0f, 48.0f, 448.0f), 1.15f, true),
                (new Vector3(-29.0f, 48.0f, 464.0f), 1.15f, true),
                (new Vector3( 18.0f, 48.0f, 464.0f), 1.15f, false),
            };
            foreach (var rs in roadSpots)
                SpawnRoadPennant(rs.pos, rs.scale, rs.crimson);

            // B. Tall Ceremonial Vertical Hanging Banners framing Portals, Plazas & Processional Bridge to Golden Doors!
            var hangSpots = new (Vector3 pos, float yaw, float scale, bool crimson)[]
            {
                // Arrival Portal framing
                (new Vector3(-45.5f, 0.0f, -137.5f),   0f, 1.05f, false),
                (new Vector3(-30.5f, 0.0f, -137.5f), 180f, 1.05f, false),
                // Phase 1 Exit framing toward Grand Castle Entry Gate
                (new Vector3( 36.0f, 8.0f,  29.0f),   0f, 1.10f, true),
                (new Vector3( 48.0f, 8.0f,  29.0f), 180f, 1.10f, true),
                // Phase 2 Courtyard framing
                (new Vector3(-62.0f, 22.0f, 160.0f),   0f, 1.15f, false),
                (new Vector3(-34.0f, 22.0f, 160.0f), 180f, 1.15f, false),
                // Phase 3 Forecourt ceremonial row
                (new Vector3(-16.0f, 38.0f, 336.0f),   0f, 1.20f, true),
                (new Vector3( 16.0f, 38.0f, 336.0f), 180f, 1.20f, true),
                (new Vector3(-18.0f, 38.0f, 372.0f),   0f, 1.20f, false),
                (new Vector3( 18.0f, 38.0f, 372.0f), 180f, 1.20f, false),
                // GRAND PROCESSIONAL BRIDGE (Z: 518..540) — 8 Royal Banners flanking the triumphal walk to the Golden Doors!
                (new Vector3( -7.8f, 48.0f, 484.0f),   0f, 1.20f, false),
                (new Vector3(  7.8f, 48.0f, 484.0f), 180f, 1.20f, false),
                (new Vector3( -7.8f, 48.0f, 521.0f),   0f, 1.25f, true),
                (new Vector3(  7.8f, 48.0f, 521.0f), 180f, 1.25f, true),
                (new Vector3( -7.8f, 48.0f, 528.0f),   0f, 1.25f, false),
                (new Vector3(  7.8f, 48.0f, 528.0f), 180f, 1.25f, false),
                (new Vector3( -7.8f, 48.0f, 535.0f),   0f, 1.30f, true),
                (new Vector3(  7.8f, 48.0f, 535.0f), 180f, 1.30f, true),
            };
            foreach (var hs in hangSpots)
                SpawnHangBanner(hs.pos, hs.yaw, hs.scale, hs.crimson);

            return count;
        }

        // =====================================================================
        // 3. LUSH WIND-SWAYING FOLIAGE: GRASS TUFTS, FLOWER SHRUBS & EXTRA TREES!
        // =====================================================================
        private static int BuildLushFoliageAndExtraTrees(Transform parent, Dictionary<string, Material> kitMats, Dictionary<string, Material> wm)
        {
            var holder = new GameObject("Lush_Meadow_Foliage");
            holder.transform.SetParent(parent, false);
            int count = 0;

            void SpawnFoliage(string fbxName, Vector3 pos, float yaw, float scale)
            {
                var go = InstantiateFbx(fbxName, holder.transform);
                if (go == null) return;
                count++;
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = Vector3.one * scale;
                StyleFoliageRenderers(go, kitMats, wm, isVine: false);
            }

            void SpawnTree(bool pine, Vector3 pos, float yaw, float scale)
            {
                var go = InstantiateFbx(pine ? "Ch4V2_SkyPine_Tree" : "Ch4V2_SkyBirch_Tree", holder.transform);
                if (go == null) return;
                count++;
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = Vector3.one * scale;
                RemapRigidKitMats(go, kitMats);
                ApplyTreeWindToGo(go, wm);
            }

            // --- ACT 1: Arrival Meadow (-38, 0, -130) + Extra Trees + Dense Perimeter Grass & Flower Shrubs ---
            SpawnTree(true,  new Vector3(-50.5f, 0f, -130f), 25f, 1.05f);
            SpawnTree(false, new Vector3(-25.5f, 0f, -131f), 75f, 1.00f);
            SpawnTree(true,  new Vector3(-47.5f, 0f, -119f), 140f, 0.90f);
            SpawnTree(false, new Vector3(-28.5f, 0f, -119f), 210f, 0.95f);

            var rng = new System.Random(4042026);
            void ScatterRing(Vector3 center, float rxMin, float rxMax, float rzMin, float rzMax, int numShrubs, int numGrass, Vector4[] keepClearBoxes = null)
            {
                int total = numShrubs + numGrass;
                for (int i = 0; i < total; i++)
                {
                    bool isShrub = i < numShrubs;
                    float ang = (float)(i * 2.39996 + rng.NextDouble() * 0.4); // Golden angle distribution -> natural & even!
                    float u = (float)rng.NextDouble();
                    float x = center.x + Mathf.Cos(ang) * Mathf.Lerp(rxMin, rxMax, u);
                    float z = center.z + Mathf.Sin(ang) * Mathf.Lerp(rzMin, rzMax, u);
                    if (IsInsideAnyBox(x, z, keepClearBoxes)) continue;
                    float yaw = (float)(rng.NextDouble() * 360.0);
                    float sc = isShrub ? Mathf.Lerp(0.75f, 1.20f, (float)rng.NextDouble()) : Mathf.Lerp(0.85f, 1.45f, (float)rng.NextDouble());
                    SpawnFoliage(isShrub ? "Ch4V2_SkyShrub_Flowers" : "Ch4V2_GrassTuft_Cluster", new Vector3(x, center.y, z), yaw, sc);
                }
            }

            // Arrival Meadow lush wildflower border (keep center spawn & bridge clear!)
            ScatterRing(new Vector3(-38f, 0f, -130f), 8.2f, 12.6f, 7.8f, 11.4f, 10, 18, new[]
            {
                new Vector4(-44f, -32f, -124f, -116f), // exit bridge mouth
                new Vector4(-45f, -31f, -142f, -132f), // arrival portal
            });

            // Adv 0 Natural Corners (C0, Mid Hub, C1)
            foreach (var c in new[] { new Vector3(-38f, 1.0f, -56f), new Vector3(2f, 4.5f, -56f), new Vector3(42f, 4.5f, -56f) })
            {
                ScatterRing(c, 5.4f, 7.2f, 5.4f, 7.2f, 4, 7, new[]
                {
                    new Vector4(c.x - 4.8f, c.x + 4.8f, c.z - 4.8f, c.z + 4.8f)
                });
            }

            // Phase 1 Natural Sky-Garden (47.5, 8.0, 12.0) — Extra groves + lush meadow perimeter!
            SpawnTree(true,  new Vector3(16.0f, 8f,   8f), 40f, 1.15f);
            SpawnTree(false, new Vector3(16.5f, 8f,  19f), 110f, 1.05f);
            SpawnTree(true,  new Vector3(56.0f, 8f,  30f), 195f, 1.10f);
            SpawnTree(false, new Vector3(77.5f, 8f,   4f), 260f, 1.15f);
            SpawnTree(true,  new Vector3(68.0f, 8f,  -7f), 320f, 1.05f);
            SpawnTree(false, new Vector3(28.0f, 8f,  -8f), 15f, 1.00f);

            ScatterRing(new Vector3(47.5f, 8.0f, 12.0f), 24.0f, 33.5f, 15.5f, 21.2f, 16, 28, new[]
            {
                new Vector4(35f, 49f, -12f, 36f), // entry/exit lane + garden plot
                new Vector4(23f, 36f,   5f, 22f), // chalkboard + keypad
                new Vector4(68f, 82f,   8f, 22f), // fountain well + pumps
            });

            // Phase 2 Outer Courtyard Green Rim Strips (-48, 22.0, 178.0, X:-75..-21, Z:155..201; stone plaza X:-65..-31)
            for (int i = 0; i < 6; i++)
            {
                float z = 160f + i * 7.2f;
                SpawnFoliage(i % 2 == 0 ? "Ch4V2_SkyShrub_Flowers" : "Ch4V2_GrassTuft_Cluster", new Vector3(-70.5f, 22.0f, z), i * 55f, 0.95f);
                SpawnFoliage(i % 2 == 1 ? "Ch4V2_SkyShrub_Flowers" : "Ch4V2_GrassTuft_Cluster", new Vector3(-25.5f, 22.0f, z), i * 70f, 0.95f);
                SpawnFoliage("Ch4V2_GrassTuft_Cluster", new Vector3(-68.5f, 22.0f, z + 3.2f), i * 90f, 1.15f);
                SpawnFoliage("Ch4V2_GrassTuft_Cluster", new Vector3(-27.5f, 22.0f, z + 3.2f), i * 40f, 1.15f);
            }

            // Phase 3 Forecourt Outer Green Rim Strips (0, 38.0, 358.0, X:-28..28, Z:330..386; stone plaza X:-21..21)
            for (int i = 0; i < 6; i++)
            {
                float z = 336f + i * 8.4f;
                SpawnFoliage(i % 2 == 0 ? "Ch4V2_SkyShrub_Flowers" : "Ch4V2_GrassTuft_Cluster", new Vector3(-24.8f, 38.0f, z), i * 48f, 1.00f);
                SpawnFoliage(i % 2 == 1 ? "Ch4V2_SkyShrub_Flowers" : "Ch4V2_GrassTuft_Cluster", new Vector3( 24.8f, 38.0f, z), i * 62f, 1.00f);
                SpawnFoliage("Ch4V2_GrassTuft_Cluster", new Vector3(-23.2f, 38.0f, z + 4.0f), i * 85f, 1.18f);
                SpawnFoliage("Ch4V2_GrassTuft_Cluster", new Vector3( 23.2f, 38.0f, z + 4.0f), i * 33f, 1.18f);
            }

            // Phase 4 Royal Garden Lawn & Giant Sacred Tree Island (Z: 435..516)
            var p4GardenSpots = new (Vector3 pos, bool shrub, float scale)[]
            {
                (new Vector3(-30.5f, 48f, 444f), true, 1.05f), (new Vector3(-30.5f, 48f, 456f), false, 1.25f),
                (new Vector3(-30.5f, 48f, 468f), true, 1.05f), (new Vector3( 19.5f, 48f, 444f), true, 1.05f),
                (new Vector3( 19.5f, 48f, 456f), false, 1.25f),(new Vector3( 19.5f, 48f, 468f), true, 1.05f),
                (new Vector3( 12.5f, 48f, 472f), true, 0.95f), (new Vector3( -9.5f, 48f, 472f), true, 0.95f),
                (new Vector3( 14.5f, 48f, 450f), false, 1.20f),(new Vector3( 15.0f, 48f, 463f), true, 0.90f),
                // Giant Sacred Tree Garden framing (0, 48, 505 — seated strictly on green grass lawn!)
                (new Vector3(-9.8f, 48f, 496f), true, 1.05f), (new Vector3( 9.8f, 48f, 496f), true, 1.05f),
                (new Vector3(-9.0f, 48f, 513f), true, 1.05f), (new Vector3( 9.0f, 48f, 513f), true, 1.05f),
            };
            for (int i = 0; i < p4GardenSpots.Length; i++)
            {
                var s = p4GardenSpots[i];
                SpawnFoliage(s.shrub ? "Ch4V2_SkyShrub_Flowers" : "Ch4V2_GrassTuft_Cluster", s.pos, i * 47f, s.scale);
            }

            return count;
        }

        // =====================================================================
        // 4. HANGING CLIFF VINES DRAPING OVER FLOATING ISLANDS, BASTIONS & WATCHTOWERS!
        // =====================================================================
        private static int BuildHangingCliffVines(Transform parent, Transform genRoot, Dictionary<string, Material> kitMats, Dictionary<string, Material> wm)
        {
            var holder = new GameObject("Hanging_Cliff_Vines");
            holder.transform.SetParent(parent, false);
            int count = 0;

            void SpawnVine(Transform p, Vector3 pos, float yaw, float scale, bool local = false)
            {
                var go = InstantiateFbx("Ch4V2_Hanging_SkyVines", p);
                if (go == null) return;
                count++;
                go.name = $"HangingVine_{count:00}";
                if (local) go.transform.localPosition = pos;
                else go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = Vector3.one * scale;
                StyleFoliageRenderers(go, kitMats, wm, isVine: true);
            }

            var vineSpecs = new (Vector3 pos, float yaw, float scale)[]
            {
                // Arrival Meadow cliff lips
                (new Vector3(-51.8f, -0.3f, -134f),  90f, 1.15f), (new Vector3(-51.8f, -0.3f, -125f),  90f, 1.05f),
                (new Vector3(-24.2f, -0.3f, -134f), -90f, 1.15f), (new Vector3(-24.2f, -0.3f, -125f), -90f, 1.05f),
                (new Vector3(-43.0f, -0.3f, -117.2f), 0f, 1.10f), (new Vector3(-33.0f, -0.3f, -117.2f), 0f, 1.10f),
                // Adv 0 Natural Corners
                (new Vector3(-45.8f,  0.7f,  -56f),  90f, 1.05f), (new Vector3(-38.0f,  0.7f,  -48.2f), 0f, 1.05f),
                (new Vector3(  2.0f,  4.2f,  -63.8f),180f, 1.10f),(new Vector3(  2.0f,  4.2f,  -48.2f), 0f, 1.10f),
                (new Vector3( 49.8f,  4.2f,  -56f), -90f, 1.10f), (new Vector3( 42.0f,  4.2f,  -63.8f),180f, 1.00f),
                // Phase 1 Sky-Garden outer cliff lips
                (new Vector3( 12.2f,  7.7f,   2f),   90f, 1.30f), (new Vector3( 12.2f,  7.7f,  22f),   90f, 1.25f),
                (new Vector3( 82.8f,  7.7f,   2f),  -90f, 1.30f), (new Vector3( 82.8f,  7.7f,  22f),  -90f, 1.25f),
                (new Vector3( 26.0f,  7.7f, -10.8f),180f, 1.20f), (new Vector3( 62.0f,  7.7f, -10.8f),180f, 1.20f),
                (new Vector3( 26.0f,  7.7f,  34.8f),  0f, 1.20f), (new Vector3( 62.0f,  7.7f,  34.8f),  0f, 1.20f),
                // Act 2 Corner Bastion & Courtyard ledges
                (new Vector3( 50.8f,  9.5f,  68f),  -90f, 1.10f), (new Vector3(-56.8f, 14.5f,  68f),   90f, 1.10f),
                (new Vector3(-74.8f, 21.5f, 168f),   90f, 1.25f), (new Vector3(-74.8f, 21.5f, 188f),   90f, 1.25f),
                (new Vector3(-21.2f, 21.5f, 168f),  -90f, 1.25f), (new Vector3(-21.2f, 21.5f, 188f),  -90f, 1.25f),
                (new Vector3(-27.8f, 37.5f, 348f),   90f, 1.25f), (new Vector3( 27.8f, 37.5f, 348f),  -90f, 1.25f),
                (new Vector3(-27.8f, 37.5f, 368f),   90f, 1.25f), (new Vector3( 27.8f, 37.5f, 368f),  -90f, 1.25f),
                // Act 3 Royal Garden & Castle Flying-Arch Wing Cliffs!
                (new Vector3(-34.8f, 47.5f, 456f),   90f, 1.35f), (new Vector3( 23.8f, 47.5f, 456f),  -90f, 1.35f),
                (new Vector3(-13.2f, 47.5f, 505f),   90f, 1.25f), (new Vector3( 13.2f, 47.5f, 505f),  -90f, 1.25f),
                (new Vector3(-74.0f, 80.5f, 580f),  180f, 1.85f), (new Vector3( 74.0f, 80.5f, 580f),  180f, 1.85f),
                (new Vector3(-116.0f,98.0f, 574f),  180f, 1.55f), (new Vector3( 116.0f,98.0f, 574f),  180f, 1.55f),
            };
            foreach (var vs in vineSpecs)
                SpawnVine(holder.transform, vs.pos, vs.yaw, vs.scale);

            // Also hang vines directly on the 6 bobbing Satellite Watchtower Islets!
            var wtRoot = genRoot.Find("Satellite_Watchtowers");
            if (wtRoot != null)
            {
                for (int i = 0; i < wtRoot.childCount; i++)
                {
                    var wt = wtRoot.GetChild(i);
                    SpawnVine(wt, new Vector3(0f, 1.2f, -6.4f), 180f, 1.15f, local: true);
                }
            }

            return count;
        }

        // =====================================================================
        // 5. STORYTELLING CASTLE PROPS (BARRELS, CRATES & STONE BENCHES!)
        // =====================================================================
        private static int BuildCastleStorytellingProps(Transform parent, Dictionary<string, Material> kitMats)
        {
            var holder = new GameObject("Castle_Storytelling_Props");
            holder.transform.SetParent(parent, false);
            int count = 0;

            var spots = new (Vector3 pos, float yaw, float scale)[]
            {
                (new Vector3( 66.5f,  8.0f,  24.5f), -35f, 1.00f), // Phase 1 near Fountain Well
                (new Vector3( 36.2f, 10.0f,  73.5f),  20f, 0.95f), // Corner C2 inside Entry Gate
                (new Vector3(-53.5f, 15.0f,  73.5f), -60f, 0.95f), // Corner C3 bastion
                (new Vector3(-31.0f, 22.0f, 169.0f),  90f, 1.05f), // Phase 2 East Courtyard edge
                (new Vector3(-31.0f, 22.0f, 187.0f),  90f, 1.05f), // Phase 2 East Courtyard edge
                (new Vector3( 19.5f, 38.0f, 348.0f), -90f, 1.05f), // Phase 3 Forecourt East edge
                (new Vector3(-19.5f, 38.0f, 372.0f),  45f, 1.05f), // Phase 3 Forecourt NW corner
                (new Vector3( 14.5f, 48.0f, 444.5f), -40f, 1.05f), // Phase 4 Royal Garden SE corner
            };
            foreach (var sp in spots)
            {
                var go = InstantiateFbx("Ch4V2_CastleProps_Cluster", holder.transform);
                if (go == null) continue;
                count++;
                go.name = $"CastleProps_{count:00}";
                go.transform.position = sp.pos;
                go.transform.rotation = Quaternion.Euler(0f, sp.yaw, 0f);
                go.transform.localScale = Vector3.one * sp.scale;
                RemapRigidKitMats(go, kitMats);
            }
            return count;
        }

        // =====================================================================
        // 6. UPGRADE EXISTING SKY PINE & BIRCH CANOPIES TO GENTLE PINNED SWAY!
        // =====================================================================
        private static int ApplyWindSwayToExistingTrees(Transform genRoot, Dictionary<string, Material> wm)
        {
            int count = 0;
            foreach (var tr in genRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.Contains("SkyPine_Tree") || tr.name.Contains("SkyBirch_Tree"))
                {
                    ApplyTreeWindToGo(tr.gameObject, wm);
                    count++;
                }
            }
            return count;
        }

        private static void ApplyTreeWindToGo(GameObject treeGo, Dictionary<string, Material> wm)
        {
            foreach (var mr in treeGo.GetComponentsInChildren<MeshRenderer>(true))
            {
                var arr = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) continue;
                    string n = arr[i].name;
                    if (n.Contains("MossGrass")) { arr[i] = wm["tree_emerald"]; changed = true; }
                    else if (n.Contains("GrassDeep")) { arr[i] = wm["tree_deep"]; changed = true; }
                }
                if (changed) mr.sharedMaterials = arr;
            }
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        private static GameObject InstantiateFbx(string fbxName, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitModelsV2 + fbxName + ".fbx");
            if (prefab == null)
            {
                Debug.LogWarning("[Ch4FoliageFlags] Missing FBX: " + fbxName);
                return null;
            }
            return PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        }

        private static void StyleFlagRenderers(GameObject root, Dictionary<string, Material> kitMats, Dictionary<string, Material> wm,
            bool isSpire, bool crimson, bool isHanging)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool isCloth = mr.name.Contains("_Cloth");
                var arr = mr.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    string n = arr[i] != null ? arr[i].name : "";
                    if (!isCloth)
                    {
                        arr[i] = MapRigidMat(n, kitMats);
                    }
                    else
                    {
                        if (n.Contains("BrassGold"))
                            arr[i] = isHanging ? wm["banner_gold"] : (isSpire ? wm["spire_gold"] : wm["road_gold"]);
                        else
                            arr[i] = isHanging
                                ? (crimson ? wm["banner_crimson"] : wm["banner_blue"])
                                : (isSpire
                                    ? (crimson ? wm["spire_crimson"] : wm["spire_blue"])
                                    : (crimson ? wm["road_crimson"] : wm["road_blue"]));
                    }
                }
                mr.sharedMaterials = arr;
                mr.shadowCastingMode = isSpire ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
        }

        private static void StyleFoliageRenderers(GameObject root, Dictionary<string, Material> kitMats, Dictionary<string, Material> wm, bool isVine)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var arr = mr.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    string n = arr[i] != null ? arr[i].name : "";
                    if (isVine)
                    {
                        if (n.Contains("GrassDeep")) arr[i] = wm["vine_deep"];
                        else if (n.Contains("Flower") || n.Contains("Lantern")) arr[i] = wm["vine_bloom"];
                        else arr[i] = wm["vine_emerald"];
                    }
                    else
                    {
                        if (n.Contains("GrassDeep")) arr[i] = wm["shrub_deep"];
                        else if (n.Contains("Flower")) arr[i] = wm["shrub_flower"];
                        else if (n.Contains("Lantern")) arr[i] = wm["shrub_gold"];
                        else arr[i] = wm["shrub_emerald"];
                    }
                }
                mr.sharedMaterials = arr;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void RemapRigidKitMats(GameObject root, Dictionary<string, Material> kitMats)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var arr = mr.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    string n = arr[i] != null ? arr[i].name : "";
                    arr[i] = MapRigidMat(n, kitMats);
                }
                mr.sharedMaterials = arr;
            }
        }

        private static Material MapRigidMat(string n, Dictionary<string, Material> kitMats)
        {
            if (n.Contains("LimestoneLight")) return kitMats["stone_light"];
            if (n.Contains("LimestoneMid"))   return kitMats["stone_mid"];
            if (n.Contains("SlateDark"))      return kitMats["stone_dark"];
            if (n.Contains("MossGrass"))      return kitMats["moss_grass"];
            if (n.Contains("GrassDeep"))      return kitMats["grass_deep"];
            if (n.Contains("BrassGold"))      return kitMats["brass_gold"];
            if (n.Contains("RoyalBlue"))      return kitMats["royal_blue"];
            if (n.Contains("WoodCedar"))      return kitMats["wood_cedar"];
            if (n.Contains("BirchBark"))      return kitMats["birch_bark"];
            if (n.Contains("FlowerWarm"))     return kitMats["flower_warm"];
            if (n.Contains("LanternGlow"))    return kitMats["lantern_glow"];
            return kitMats["stone_light"];
        }

        private static bool IsInsideAnyBox(float x, float z, Vector4[] boxes)
        {
            if (boxes == null) return false;
            for (int i = 0; i < boxes.Length; i++)
                if (x >= boxes[i].x && x <= boxes[i].y && z >= boxes[i].z && z <= boxes[i].w)
                    return true;
            return false;
        }
    }
}
