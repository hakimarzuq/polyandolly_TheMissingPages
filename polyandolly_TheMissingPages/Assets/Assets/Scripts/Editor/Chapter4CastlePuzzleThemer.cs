using System;
using System.Collections.Generic;
using Chapter1.Common;
using Chapter4.AreaPerimeter;
using Chapter4.Catapult;
using Chapter5.SurfaceVolume;
using PolyAndOlly.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Idempotent Sky-Castle theme adapter for all 4 merged puzzle phases in SC_Chapter4-Revisi.unity.
    /// Uses dedicated Ch4-only materials (Assets/TearawaySkyCitadelKit/Materials/PuzzleTheme/) so zero
    /// shared materials or assets belonging to Ch1/Ch2/Ch3/Ch5 are ever modified.
    /// </summary>
    public static class Chapter4CastlePuzzleThemer
    {
        private const string KitModelsV2 = "Assets/TearawaySkyCitadelKit/Models_V2/";
        private const string ThemeMatDir = "Assets/TearawaySkyCitadelKit/Materials/PuzzleTheme/";

        public static void ApplyCastleTheme(Transform genRoot, Dictionary<string, Material> kitMats)
        {
            if (genRoot == null) return;
            var tm = EnsurePuzzleThemeMaterials();

            // 1. Reskin all 4 puzzle phase props & gates (preserving 100% of rigs, colliders & gameplay guides!)
            ThemePhase1_RoyalGardenAndWell(tm);
            ThemePhase2_RoyalVaultedBridge(tm);
            ThemePhase3_RoyalSkyTrebuchet(tm);
            ThemePhase4_RoyalWindmillAndBlower(tm);

            // 2. Shared upgrades: 4 Chalkboards, 4 PaperGrids, 4 NPCs + Royal Narratives & Manager Texts
            ThemeChalkboardsAndKeypads(tm, kitMats);
            ThemeNpcsAndNarratives(kitMats);

            // 3. Additive non-collider Royal Plaza Paving, Carpets, Flower Urns, Lanterns & Banners on Islands 1..4
            BuildPuzzlePlazaDressing(genRoot, tm, kitMats);

            AssetDatabase.SaveAssets();
        }

        // =====================================================================
        // DEDICATED CH4-ONLY PUZZLE THEME MATERIALS (ZERO CROSS-CHAPTER MUTATION)
        // =====================================================================
        private static Dictionary<string, Material> EnsurePuzzleThemeMaterials()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TearawaySkyCitadelKit"))
                AssetDatabase.CreateFolder("Assets", "TearawaySkyCitadelKit");
            if (!AssetDatabase.IsValidFolder("Assets/TearawaySkyCitadelKit/Materials"))
                AssetDatabase.CreateFolder("Assets/TearawaySkyCitadelKit", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/TearawaySkyCitadelKit/Materials/PuzzleTheme"))
                AssetDatabase.CreateFolder("Assets/TearawaySkyCitadelKit/Materials", "PuzzleTheme");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var dict = new Dictionary<string, Material>();

            Material GetOrCreate(string key, string assetName, Color col, float smoothness = 0.25f, float metallic = 0.0f)
            {
                string path = ThemeMatDir + assetName + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(lit);
                    AssetDatabase.CreateAsset(m, path);
                }
                else
                {
                    m.shader = lit;
                }
                m.SetColor("_BaseColor", col);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
                EditorUtility.SetDirty(m);
                dict[key] = m;
                return m;
            }

            GetOrCreate("marble_light",    "Mat_Ch4Castle_MarbleLight",    new Color(0.86f, 0.85f, 0.82f), 0.22f, 0.0f);
            GetOrCreate("plaza_stone",     "Mat_Ch4Castle_PlazaStone",     new Color(0.74f, 0.73f, 0.70f), 0.14f, 0.0f);
            GetOrCreate("marble_mid",      "Mat_Ch4Castle_MarbleMid",      new Color(0.66f, 0.67f, 0.70f), 0.18f, 0.0f);
            GetOrCreate("marble_slate",    "Mat_Ch4Castle_MarbleSlate",    new Color(0.45f, 0.48f, 0.54f), 0.24f, 0.05f);
            GetOrCreate("royal_blue",      "Mat_Ch4Castle_RoyalBlueRoof",  new Color(0.16f, 0.34f, 0.68f), 0.32f, 0.08f);
            GetOrCreate("carpet_blue",     "Mat_Ch4Castle_CarpetBlue",     new Color(0.19f, 0.40f, 0.76f), 0.14f, 0.0f);
            GetOrCreate("brass_gold",      "Mat_Ch4Castle_BrassGold",      new Color(0.86f, 0.67f, 0.22f), 0.56f, 0.45f);
            GetOrCreate("royal_oak",       "Mat_Ch4Castle_RoyalOak",       new Color(0.44f, 0.28f, 0.16f), 0.22f, 0.0f);
            GetOrCreate("aether_cyan",     "Mat_Ch4Castle_AetherCyan",     new Color(0.26f, 0.72f, 0.88f), 0.45f, 0.08f);
            GetOrCreate("copper_hose",     "Mat_Ch4Castle_CopperHose",     new Color(0.68f, 0.48f, 0.28f), 0.42f, 0.30f);
            GetOrCreate("stake_parchment", "Mat_Ch4Castle_StakeParchment", new Color(0.95f, 0.92f, 0.84f), 0.14f, 0.0f);
            GetOrCreate("stake_dark",      "Mat_Ch4Castle_StakeStoneDark", new Color(0.24f, 0.28f, 0.36f), 0.22f, 0.05f);

            return dict;
        }

        // =====================================================================
        // PHASE 1 — ROYAL SKY-GARDEN & FOUNTAIN WELL
        // =====================================================================
        private static void ThemePhase1_RoyalGardenAndWell(Dictionary<string, Material> tm)
        {
            // 1A. GardenPlot fences -> Castle Marble pickets + Brass Gold rails
            var garden = GameObject.Find("GardenPlot_Phase1");
            if (garden != null)
            {
                RemapRenderers(garden, (r, matName) =>
                {
                    if (matName.Contains("FenceWood"))
                        return r.name.StartsWith("Rail") ? tm["brass_gold"] : tm["marble_light"];
                    return null;
                });
            }

            // 1B. WellPlot -> Marble stone masonry + Royal Blue conical roof + Brass fittings
            var well = GameObject.Find("WellPlot_Phase1");
            if (well != null)
            {
                RemapRenderers(well, (r, matName) =>
                {
                    if (matName.Contains("Guide") || matName.Contains("Water") || matName.Contains("MeadowGrass") || matName.Contains("WellEarth") || matName.Contains("LiberationSans"))
                        return null;
                    if (matName.Contains("WellStoneWarm") || matName.Contains("WellStoneRim")) return tm["marble_light"];
                    if (matName.Contains("WellStoneCool") || matName.Contains("WellMortar"))   return tm["marble_slate"];
                    if (matName.Contains("WellWoodShingle") || matName.Contains("WellWoodWarm")) return tm["royal_blue"];
                    if (matName.Contains("WellWoodDark") || matName.Contains("DarkWood"))      return tm["royal_oak"];
                    if (matName.Contains("WellIron"))                                          return tm["brass_gold"];
                    return null;
                });

                // Update "Sumur Desa" stake label -> "Sumur Mata Air Kerajaan"
                foreach (var tmp in well.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (tmp.text.Contains("Sumur Desa"))
                    {
                        tmp.text = tmp.text.Replace("Sumur Desa", "Sumur Kerajaan");
                        EditorUtility.SetDirty(tmp);
                    }
                }
            }

            // 1C. Well water pump station -> Marble trough + Brass spout + Slate bases (keep blue glowing pump caps!)
            var pumpStation = GameObject.Find("Well_WaterPumpStation");
            if (pumpStation != null)
            {
                RemapRenderers(pumpStation, (r, matName) =>
                {
                    if (r.name.Contains("SpoutPipe")) return tm["brass_gold"];
                    if (r.name.Contains("WaterTrough")) return tm["marble_light"];
                    if (r.name.Contains("PumpBase")) return tm["marble_slate"];
                    return null;
                });
            }

            // 1D. Bridge_1to2_Barrier -> Marble posts + Royal Blue & Gold bars (matching Grand Castle Entry Gate ahead!)
            var barrier12 = GameObject.Find("Bridge_1to2_Barrier");
            if (barrier12 != null)
            {
                RemapRenderers(barrier12, (r, matName) =>
                {
                    if (r.name.Contains("Post")) return tm["marble_light"];
                    if (r.name.Contains("0.9"))  return tm["royal_blue"];
                    if (r.name.Contains("1.7"))  return tm["brass_gold"];
                    return null;
                });
            }
        }

        // =====================================================================
        // PHASE 2 — ROYAL VAULTED CASTLE BRIDGE (TRIANGULAR PRISM)
        // =====================================================================
        private static void ThemePhase2_RoyalVaultedBridge(Dictionary<string, Material> tm)
        {
            var bridge = GameObject.Find("CoveredBridge_Phase2");
            if (bridge != null)
            {
                RemapRenderers(bridge, (r, matName) =>
                {
                    if (matName.Contains("Guide") || matName.Contains("LanternGlow") || matName.Contains("LeafGreen") || matName.Contains("LiberationSans"))
                        return null;

                    // Stakes: keep bright marble parchment plate so dark text stays ultra-readable!
                    if (r.name == "SignPlate") return tm["stake_parchment"];
                    if (r.name == "Post")      return tm["marble_slate"];

                    // Triangular Prism Roof -> Royal Cobalt Blue with Brass Gold trim!
                    if (r.name.Contains("PatchworkRoof"))
                    {
                        if (matName.Contains("Corrugated") || matName.Contains("PatchMustard"))
                            return tm["brass_gold"];
                        return tm["royal_blue"];
                    }

                    // Deck, Piers, A-Frame & Interior Details -> Castle Marble, Royal Oak, Brass & Blue Banners
                    if (matName.Contains("CardboardKraft") || matName.Contains("CardboardLight") || matName.Contains("StonePierA") || matName.Contains("CobbleTan"))
                        return tm["marble_light"];
                    if (matName.Contains("CobbleSlate") || matName.Contains("CobbleTerra") || matName.Contains("StonePierB"))
                        return tm["marble_slate"];
                    if (matName.Contains("WoodWarm") || matName.Contains("WoodDark"))
                        return tm["royal_oak"];
                    if (matName.Contains("Corrugated") || matName.Contains("RivetStud") || matName.Contains("BannerGold") || matName.Contains("LanternFrame"))
                        return tm["brass_gold"];
                    if (matName.Contains("BannerRed"))  return tm["carpet_blue"];
                    if (matName.Contains("BannerCyan")) return tm["aether_cyan"];
                    return null;
                });
            }

            // Phase 2 exit gate -> Marble posts + Royal Blue & Gold bars
            var gate23 = GameObject.Find("Bridge_2to3_EntranceGate");
            if (gate23 != null)
            {
                RemapRenderers(gate23, (r, matName) =>
                {
                    if (r.name.Contains("Post")) return tm["marble_light"];
                    if (r.name.Contains("0.9"))  return tm["royal_blue"];
                    if (r.name.Contains("1.7"))  return tm["brass_gold"];
                    return null;
                });
            }
        }

        // =====================================================================
        // PHASE 3 — ROYAL SKY-TREBUCHET (CUBE + CUBOID + SPHERE CATAPULT)
        // =====================================================================
        private static void ThemePhase3_RoyalSkyTrebuchet(Dictionary<string, Material> tm)
        {
            var cat = GameObject.Find("CatapultLauncher_Phase3");
            if (cat == null) return;

            RemapRenderers(cat, (r, matName) =>
            {
                // Preserve interactive gameplay readability (pumps, gauge, red exhaust lever, wireframe)
                if (matName.Contains("Guide") || matName.Contains("PumpCyan") || matName.Contains("PumpBlue") ||
                    matName.Contains("PumpHalo") || matName.Contains("LeverRed") || matName.Contains("Gauge") ||
                    matName.Contains("HoseBlue") || matName.Contains("LiberationSans"))
                    return null;

                if (r.name == "SignPlate") return tm["stake_parchment"];
                if (r.name == "Post")      return tm["marble_slate"];

                // Arm Balok Shell -> Royal Blue beam with Brass Gold trim!
                if (r.name.Contains("Arm_BalokShell"))
                {
                    if (matName.Contains("CardboardKraft")) return tm["royal_blue"];
                    if (matName.Contains("Corrugated") || matName.Contains("Brass")) return tm["brass_gold"];
                }

                // Cube Weight Box -> Castle Marble & Brass Gold counterweight chest!
                if (r.name.Contains("CubeWeightBox"))
                {
                    if (matName.Contains("CardboardKraft")) return tm["marble_light"];
                    if (matName.Contains("CardboardDark"))  return tm["marble_slate"];
                    if (matName.Contains("Corrugated") || matName.Contains("Brass")) return tm["brass_gold"];
                }

                // Ball Capsule -> Royal Dome Capsule (Royal Blue, Marble White & Brass Gold bands!)
                if (r.name.Contains("BallCapsule") || r.name.Contains("BallDoor"))
                {
                    if (matName.Contains("CapsuleTeal"))    return tm["royal_blue"];
                    if (matName.Contains("CardboardKraft")) return tm["marble_light"];
                    if (matName.Contains("CardboardDark"))  return tm["marble_slate"];
                    if (matName.Contains("CapsuleGold"))    return tm["brass_gold"];
                }

                // Fulcrum Stand, Cradle, Bellows & Weight Sacks
                if (matName.Contains("BellowsTeal"))    return tm["aether_cyan"];
                if (matName.Contains("CardboardKraft")) return tm["marble_light"];
                if (matName.Contains("CardboardDark") || matName.Contains("IronDark")) return tm["marble_slate"];
                if (matName.Contains("WoodDark") || matName.Contains("WoodWarm"))      return tm["royal_oak"];
                if (matName.Contains("Brass") || matName.Contains("Corrugated") || matName.Contains("WeightSack")) return tm["brass_gold"];
                return null;
            });
        }

        // =====================================================================
        // PHASE 4 — ROYAL AETHER WINDMILL & CASTLE WIND-BLOWER
        // =====================================================================
        private static void ThemePhase4_RoyalWindmillAndBlower(Dictionary<string, Material> tm)
        {
            // 4A. Windmill Tower Cylinder Silo -> White Marble Tower + Brass Gears + Royal Blue Sails!
            var silo = GameObject.Find("Plot_Phase4_CylinderSilo");
            if (silo != null)
            {
                RemapRenderers(silo, (r, matName) =>
                {
                    if (matName.Contains("WireGuide") || matName.Contains("ChainMetal") || matName.Contains("LiberationSans"))
                        return null;

                    if (r.name == "StakePlate") return tm["stake_dark"];
                    if (r.name == "StakePost")  return tm["marble_light"];

                    string rn = r.name.ToLowerInvariant();
                    // Rotor blades / sails & cupola roof -> Royal Blue + Brass Gold!
                    if (rn.Contains("blade") || rn.Contains("sail") || rn.Contains("cupola") || rn.Contains("roof"))
                    {
                        if (matName.Contains("Corrugated") || matName.Contains("Yellow") || matName.Contains("Orange"))
                            return tm["brass_gold"];
                        return tm["royal_blue"];
                    }
                    // Gears -> gleaming Brass Gold & Marble Slate hubs!
                    if (rn.Contains("gear") || rn.Contains("pulley") || rn.Contains("hub"))
                    {
                        if (matName.Contains("CardboardDark")) return tm["marble_slate"];
                        return tm["brass_gold"];
                    }

                    if (matName.Contains("Pigeon_CardboardDark")) return tm["marble_slate"];
                    if (matName.Contains("Pigeon_Cardboard"))     return tm["marble_light"];
                    if (matName.Contains("CorrugatedEdge"))       return tm["brass_gold"];
                    if (matName.Contains("WarmWood"))             return tm["royal_oak"];
                    if (matName.Contains("PatchRed") || matName.Contains("StarBlue") || matName.Contains("SpiralGreen")) return tm["royal_blue"];
                    if (matName.Contains("StarYellow") || matName.Contains("SpiralOrange")) return tm["brass_gold"];
                    return null;
                });
            }

            // 4B. Finale Cardboard Vacuum -> Royal Castle Wind-Blower (Marble, Royal Blue, Brass Gold, Copper Hose!)
            var vac = GameObject.Find("Finale_CardboardVacuum");
            if (vac != null)
            {
                RemapRenderers(vac, (r, matName) =>
                {
                    // Preserve iconic red slam button, wind suction cone, aim reticle, cute eyes & decorative leaves!
                    if (matName.Contains("SlamCapRed") || matName.Contains("SuctionCone") || matName.Contains("AimReticle") ||
                        matName.Contains("EyePupil") || matName.Contains("PaperWhite") || matName.Contains("Leaf") ||
                        matName.Contains("InteriorDark"))
                        return null;

                    // Flexible hose -> warm Copper-Gold bellows hose!
                    if (r.name.Contains("Hose_Flexible"))
                    {
                        if (matName.Contains("Cardboard")) return tm["copper_hose"];
                        if (matName.Contains("CreaseDark")) return tm["royal_oak"];
                        return null;
                    }
                    // Side gears -> gleaming Brass Gold & Slate!
                    if (r.name.Contains("VacGear"))
                    {
                        if (matName.Contains("ButtonBlue")) return tm["royal_blue"];
                        if (matName.Contains("CardboardDark")) return tm["marble_slate"];
                        return tm["brass_gold"];
                    }

                    if (matName.Contains("Pigeon_CardboardDark") || matName.Contains("SlamHousing")) return tm["marble_slate"];
                    if (matName.Contains("Pigeon_Cardboard")) return tm["marble_light"];
                    if (matName.Contains("CorrugatedEdge") || matName.Contains("PatchYellow") || matName.Contains("Tent_Chevron") ||
                        matName.Contains("SpiralOrange") || matName.Contains("PowerPlugCopper"))
                        return tm["brass_gold"];
                    if (matName.Contains("PatchRed") || matName.Contains("PatchBlue") || matName.Contains("BlueSwirlPanel") ||
                        matName.Contains("NozzleBlueTape") || matName.Contains("SpiralGreen") || matName.Contains("ButtonBlue"))
                        return tm["royal_blue"];
                    if (matName.Contains("ButtonBrown")) return tm["royal_oak"];
                    return null;
                });
            }
        }

        // =====================================================================
        // SHARED UPGRADES: 4 CHALKBOARDS (ROYAL CREST) + 4 PAPER GRIDS (PLINTH)
        // =====================================================================
        private static void ThemeChalkboardsAndKeypads(Dictionary<string, Material> tm, Dictionary<string, Material> kitMats)
        {
            string[] boards = { "Chalkboard_Phase1", "Chalkboard_Phase2", "Chalkboard_Phase3", "Chalkboard_Phase4" };
            for (int i = 0; i < boards.Length; i++)
            {
                var board = GameObject.Find(boards[i]);
                if (board == null) continue;

                // Phase 1 stays warm oak + marble legs (natural act); Phases 2-4 use Castle Marble + Slate legs!
                Material frameMat = (i == 0) ? tm["royal_oak"] : tm["marble_light"];
                Material legMat   = tm["marble_slate"];

                foreach (var r in board.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "ChalkboardFrame") { r.sharedMaterial = frameMat; EditorUtility.SetDirty(r); }
                    else if (r.name == "Leg_L" || r.name == "Leg_R") { r.sharedMaterial = legMat; EditorUtility.SetDirty(r); }
                }

                // Mount Royal Board Crown Crest idempotently on top of the frame!
                RemoveChildByName(board.transform, "Ch4V2_RoyalBoard_CrownCrest");
                RemoveChildByName(board.transform, "RoyalBoard_CrownCrest_Ch4");
                var crest = InstantiateKitChild("Ch4V2_RoyalBoard_CrownCrest", board.transform, kitMats);
                if (crest != null)
                {
                    crest.name = "RoyalBoard_CrownCrest_Ch4";
                    // Chalkboard top frame sits cleanly at Y_local ≈ 6.38m (measured bounds max = baseY + 6.43m)
                    crest.transform.localPosition = new Vector3(0f, 6.32f, 0f);
                    crest.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    crest.transform.localScale = Vector3.one;
                }
            }

            string[] grids = { "PaperGrid_Phase1", "PaperGrid_Phase2", "PaperGrid_Phase3", "PaperGrid_Phase4" };
            foreach (var gName in grids)
            {
                var grid = GameObject.Find(gName);
                if (grid == null) continue;
                RemoveChildByName(grid.transform, "RoyalKeypad_Trim_Ch4");

                var trimRoot = new GameObject("RoyalKeypad_Trim_Ch4");
                trimRoot.transform.SetParent(grid.transform, false);
                trimRoot.transform.localPosition = Vector3.zero;

                // Outer marble plinth + inner brass gold rim sitting cleanly below the paper backing (zero z-fighting!)
                CreateDecorSlab(trimRoot.transform, "KeypadPlinth_Marble", new Vector3(0f, -0.025f, 0f), new Vector3(7.45f, 0.05f, 7.90f), tm["marble_light"]);
                CreateDecorSlab(trimRoot.transform, "KeypadPlinth_GoldRim", new Vector3(0f, -0.014f, 0f), new Vector3(7.05f, 0.04f, 7.50f), tm["brass_gold"]);
            }
        }

        // =====================================================================
        // 4 NPCS (ROYAL CROWN-CAP + COHESIVE SKY-CASTLE DIALOGUES & MANAGER TEXTS)
        // =====================================================================
        private static void ThemeNpcsAndNarratives(Dictionary<string, Material> kitMats)
        {
            // 1. Replace old buried straw/worker hats with Ch4V2_NPC_RoyalHat sitting right on top of CalculatorGuide_Visual's head!
            string[] npcs = { "NPC_Petani_1", "NPC_Petani_2", "NPC_Petani_3", "NPC_Surya_4" };
            foreach (var nm in npcs)
            {
                var npc = GameObject.Find(nm);
                if (npc == null) continue;

                var oldStraw = npc.transform.Find("Farmer_StrawHat");
                if (oldStraw != null) { oldStraw.gameObject.SetActive(false); EditorUtility.SetDirty(oldStraw.gameObject); }
                var oldMill = npc.transform.Find("Mill_WorkerHat");
                if (oldMill != null) { oldMill.gameObject.SetActive(false); EditorUtility.SetDirty(oldMill.gameObject); }

                var headRoot = npc.transform.Find("CalculatorGuide_Visual") ?? npc.transform;
                RemoveChildByName(headRoot, "NPC_RoyalHat_Ch4");
                var hat = InstantiateKitChild("Ch4V2_NPC_RoyalHat", headRoot, kitMats);
                if (hat != null)
                {
                    hat.name = "NPC_RoyalHat_Ch4";
                    // Measured CalculatorGuide_Visual top = +1.92m above NPC base -> sit cleanly at 1.88m!
                    hat.transform.localPosition = new Vector3(0f, 1.88f, 0f);
                    hat.transform.localRotation = Quaternion.identity;
                    hat.transform.localScale = Vector3.one * 1.15f;
                }
            }

            // 2. Update NPC Tutorial dialogues to match Sky-Castle story arc seamlessly!
            UpdateNpcDialogue("NPC_Petani_1", "Penjaga Taman Kerajaan Budi - Fase 1", new[]
            {
                ("Taman Herbal Kerajaan", "Selamat datang di Taman Langit Kerajaan, Poly & Olly! Sebelum memasuki Gerbang Istana di depan sana, bantu aku mengukur keliling dan luas petak taman agar bunga kerajaan kembali mekar."),
                ("Sumur Mata Air Kerajaan", "Setelah taman subur, tantangan Sumur Mata Air otomatis muncul di papan cetak biru! Hitung Luas Penutup Sumur (L = π × r²), lalu injak Pompa Biru bergantian untuk mengalirkan air dan membuka gerbang menuju Kawasan Istana!")
            });

            UpdateNpcDialogue("NPC_Petani_2", "Arsitek Istana Sari - Fase 2", new[]
            {
                ("Jembatan Galeri Kerajaan", "Halo Poly & Olly! Kalian sudah memasuki Pelataran Luar Istana. Jurang menuju Promenade Roda Gigi belum memiliki atap pelindung—mari kita bangun Jembatan Galeri Prisma Segitiga!"),
                ("Tahap 1: Volume Rangka & Lantai", "Baca ukuran alas (a), tinggi segitiga (t1), dan panjang prisma (t2) pada patok batu. Hitung Volume prisma (V = ½ × a × t1 × t2) untuk membangun lantai batu pualam & rangka galeri!"),
                ("Tahap 2: Luas Permukaan Atap", "Kedua, hitung Luas Permukaan prisma segitiga (Lp = 2×La + Ka×t2) agar atap genteng biru kerajaan terpasang dan gerbang menuju Pelataran Depan Istana terbuka!")
            });

            UpdateNpcDialogue("NPC_Petani_3", "Insinyur Kerajaan Bima - Fase 3", new[]
            {
                ("Katapel Pelontar Kerajaan", "Taman Istana Agung sudah terlihat di puncak sana, tapi jalurnya terputus lautan awan! Mari rakit Katapel Pelontar Kerajaan untuk meluncurkan kalian berdua ke atas!"),
                ("Rakit 3 Komponen Kerajaan", "Rakit 3 komponen utama di papan cetak biru: (1) Peti Pemberat Kubus (V = s³), (2) Lengan Pelontar Balok (Lp Balok), dan (3) Kapsul Kubah Bola Pelindung (Lp Bola = 4πr²)!"),
                ("Kokang Pompa & Meluncur!", "Setelah lengkap, lompat bergantian di 2 Pompa Biru agar tekanan penuh 100%. Dekati Kapsul Bola lalu tekan tombol interaksi untuk meluncur langsung ke Taman Kerajaan di depan Istana Agung!")
            });

            UpdateNpcDialogue("NPC_Surya_4", "Kepala Mekanik Istana Surya - Fase 4", new[]
            {
                ("Taman Istana Agung", "Kalian berhasil tiba di Taman Kerajaan tepat di depan Istana Agung! Lihat ke belakang sana — Kertas Ajaib terakhir tersangkut di puncak Pohon Suci Kerajaan, tepat di depan Gerbang Emas Istana!"),
                ("Tahap 1: Menara Kincir Aether", "Cek jari-jari (r) di fondasi dan tinggi menara (t) pada perancah, lalu hitung Luas Permukaan Tabung (π = 22/7): Lp = 2 × π × r × (r + t) untuk membangun Menara Marmer!"),
                ("Tahap 2: Mesin Roda Gigi Emas", "Hitung Volume Tabung (V = π × r² × t) untuk merakit roda gigi kuningan & rotor di dalam menara kincir!"),
                ("Tahap 3: Layar Kincir & Gerbang Istana", "Hitung Luas Persegi Panjang (L = p × l) untuk memasang 4 bilah layar biru kerajaan! Daya akan mengalir ke Mesin Angin Kerajaan—tiup daun Pohon Suci untuk menurunkan Kertas Ajaib terakhir, maka Gerbang Emas Istana Agung akan terbuka menuju Altar Penyatuan!")
            });

            // 3. Update Phase Managers titles, NPC names & solved praises so Chalkboard HUD matches 100%!
            UpdateSerializedStrings(GameObject.Find("Phase_1_Manager"), typeof(Chapter4PhaseInstance), new Dictionary<string, string>
            {
                ["phaseTitle"] = "FASE 1 : TAMAN HERBAL KERAJAAN",
                ["npcDisplayName"] = "Penjaga Taman Budi",
                ["areaSolvedPraise"] = "Benar! Seluruh bunga di Taman Kerajaan segera mekar!"
            });

            UpdateSerializedStrings(GameObject.Find("Phase_1b_Well_Manager"), typeof(Chapter4PhaseInstance), new Dictionary<string, string>
            {
                ["phaseTitle"] = "FASE 1B : SUMUR MATA AIR KERAJAAN",
                ["npcDisplayName"] = "Penjaga Taman Budi",
                ["areaSolvedPraise"] = "Mantap! Mata air kerajaan mengalir lancar — Gerbang Kawasan Istana terbuka!"
            });

            UpdateSerializedStrings(GameObject.Find("Phase_2_Manager"), typeof(Chapter5PhaseInstance), new Dictionary<string, string>
            {
                ["islandTitle"] = "Jembatan Galeri Kerajaan (Fase 2)",
                ["npcDisplayName"] = "Arsitek Istana Sari",
                ["customLockedFeedback"] = "Bicara dengan Arsitek Istana Sari terlebih dulu!",
                ["customVolumePraise"] = "Benar! Lantai batu pualam & rangka galeri kerajaan dibangun!",
                ["customSurfaceAreaPraise"] = "Luar biasa! Atap biru kerajaan terpasang — silakan menyeberang ke Promenade Roda Gigi!"
            });

            UpdateSerializedStrings(GameObject.Find("Phase_3_Manager"), typeof(CatapultPhaseController), new Dictionary<string, string>
            {
                ["phaseTitle"] = "FASE 3 : KATAPEL PELONTAR KERAJAAN",
                ["npcDisplayName"] = "Insinyur Kerajaan Bima"
            });

            UpdateSerializedStrings(GameObject.Find("Phase_4_Manager"), typeof(Chapter5PhaseInstance), new Dictionary<string, string>
            {
                ["islandTitle"] = "Menara Kincir Aether Kerajaan (Fase 4)",
                ["npcDisplayName"] = "Kepala Mekanik Surya",
                ["customLockedFeedback"] = "Bicara dengan Kepala Mekanik Surya terlebih dulu!",
                ["customSurfaceAreaPraise"] = "Benar! Dinding Menara Marmer Aether segera dibangun!",
                ["customVolumePraise"] = "Benar! Mesin roda gigi emas terakit! Sekarang hitung luas 1 bilah layar untuk memasang ke-4 baling-baling!",
                ["customBladePraise"] = "Benar! 4 layar kerajaan berputar kencang — daya mengalir ke Mesin Angin Kerajaan! Turunkan Kertas Ajaib untuk membuka Gerbang Emas Istana!"
            });
        }

        // =====================================================================
        // ADDITIVE ROYAL PLAZA PAVING, CARPETS, FLOWER URNS & LANTERNS (ISLANDS 1..4)
        // =====================================================================
        private static void BuildPuzzlePlazaDressing(Transform genRoot, Dictionary<string, Material> tm, Dictionary<string, Material> kitMats)
        {
            var root = new GameObject("PuzzlePlazas_CastleDressing");
            root.transform.SetParent(genRoot, false);

            // --- PHASE 1 PLAZA (Y_top = 8.0, natural royal sky-garden stone walkways & flower urns) ---
            CreateDecorSlab(root.transform, "P1_EntryPath_Stone", new Vector3(42f, 8.015f, -7.2f), new Vector3(6.8f, 0.04f, 7.6f), tm["plaza_stone"]);
            CreateDecorSlab(root.transform, "P1_ExitPath_Stone",  new Vector3(42f, 8.015f, 27.0f), new Vector3(7.6f, 0.04f, 15.0f), tm["plaza_stone"]);
            CreateDecorSlab(root.transform, "P1_ExitPath_Carpet", new Vector3(42f, 8.038f, 27.0f), new Vector3(3.2f, 0.02f, 14.4f), tm["carpet_blue"]);
            CreateDecorSlab(root.transform, "P1_WellPath_Stone",  new Vector3(57.8f, 8.015f, 10.875f), new Vector3(11.4f, 0.04f, 4.6f), tm["plaza_stone"]);
            PlaceOrnament(root.transform, "Ch4V2_RoyalStone_FlowerUrn", new Vector3(36.2f, 8.0f, -8.8f), kitMats, 0.95f);
            PlaceOrnament(root.transform, "Ch4V2_RoyalStone_FlowerUrn", new Vector3(47.8f, 8.0f, -8.8f), kitMats, 0.95f);
            PlaceOrnament(root.transform, "Ch4V2_RoyalStone_FlowerUrn", new Vector3(35.8f, 8.0f, 31.8f), kitMats, 1.05f);
            PlaceOrnament(root.transform, "Ch4V2_RoyalStone_FlowerUrn", new Vector3(48.2f, 8.0f, 31.8f), kitMats, 1.05f);
            PlaceOrnament(root.transform, "Ch4V2_SkyLantern_Post", new Vector3(35.5f, 8.0f, 24.0f), kitMats, 1.0f);
            PlaceOrnament(root.transform, "Ch4V2_SkyLantern_Post", new Vector3(48.5f, 8.0f, 24.0f), kitMats, 1.0f);

            // --- PHASE 2 PLAZA (Y_top = 22.0, Royal Outer Courtyard Paving + Carpet + Urns + Lanterns) ---
            CreateDecorSlab(root.transform, "P2_Courtyard_Marble",  new Vector3(-48f, 22.015f, 175.5f), new Vector3(34f, 0.04f, 34f), tm["plaza_stone"]);
            CreateDecorSlab(root.transform, "P2_Courtyard_Border",  new Vector3(-48f, 22.008f, 175.5f), new Vector3(35.2f, 0.03f, 35.2f), tm["brass_gold"]);
            CreateDecorSlab(root.transform, "P2_CentralCarpet",     new Vector3(-48f, 22.038f, 175.5f), new Vector3(4.2f, 0.02f, 39.0f), tm["carpet_blue"]);
            CreateDecorSlab(root.transform, "P2_BoardWing_Marble",  new Vector3(-59.5f, 22.012f, 185.0f), new Vector3(13.0f, 0.04f, 16.5f), tm["marble_mid"]);
            foreach (var pos in new[]
            {
                new Vector3(-68f, 22f, 162f), new Vector3(-28f, 22f, 162f),
                new Vector3(-68f, 22f, 193f), new Vector3(-28f, 22f, 193f)
            })
                PlaceOrnament(root.transform, "Ch4V2_RoyalStone_FlowerUrn", pos, kitMats, 1.15f);
            foreach (var pos in new[]
            {
                new Vector3(-54f, 22f, 160f), new Vector3(-42f, 22f, 160f),
                new Vector3(-34f, 22f, 178f), new Vector3(-34f, 22f, 192f)
            })
                PlaceOrnament(root.transform, "Ch4V2_SkyLantern_Post", pos, kitMats, 1.05f);

            // --- PHASE 3 PLAZA (Y_top = 38.0, Grand Castle Forecourt Paving + Catapult Dais + Banners) ---
            CreateDecorSlab(root.transform, "P3_Forecourt_Marble",  new Vector3(0f, 38.014f, 356f), new Vector3(42f, 0.04f, 44f), tm["plaza_stone"]);
            CreateDecorSlab(root.transform, "P3_Forecourt_Border",  new Vector3(0f, 38.006f, 356f), new Vector3(43.2f, 0.03f, 45.2f), tm["brass_gold"]);
            CreateDecorSlab(root.transform, "P3_EntryCarpet",       new Vector3(0f, 38.036f, 343f), new Vector3(4.6f, 0.02f, 24f), tm["carpet_blue"]);
            CreateDecorSlab(root.transform, "P3_CatapultDais_Gold", new Vector3(3.5f, 38.026f, 366f), new Vector3(16.6f, 0.03f, 16.6f), tm["brass_gold"]);
            CreateDecorSlab(root.transform, "P3_CatapultDais_Mid",  new Vector3(3.5f, 38.038f, 366f), new Vector3(15.2f, 0.03f, 15.2f), tm["marble_mid"]);
            foreach (var pos in new[]
            {
                new Vector3(-22f, 38f, 336f), new Vector3(22f, 38f, 336f),
                new Vector3(-22f, 38f, 378f), new Vector3(22f, 38f, 378f)
            })
                PlaceOrnament(root.transform, "Ch4V2_RoyalStone_FlowerUrn", pos, kitMats, 1.2f);
            PlaceOrnament(root.transform, "Ch4V2_SkyBanner_RoyalBlue", new Vector3(-11f, 38f, 334f), kitMats, 1.15f, 90f);
            PlaceOrnament(root.transform, "Ch4V2_SkyBanner_RoyalBlue", new Vector3( 11f, 38f, 334f), kitMats, 1.15f, -90f);
            PlaceOrnament(root.transform, "Ch4V2_SkyLantern_Post", new Vector3( 16f, 38f, 356f), kitMats, 1.05f);
            PlaceOrnament(root.transform, "Ch4V2_SkyLantern_Post", new Vector3(-20f, 38f, 364f), kitMats, 1.05f);

            // --- PHASE 4 PLAZA (Y_top = 48.0, Royal Garden Courtyard leaving circular Windmill Foundation 100% uncovered!) ---
            CreateDecorSlab(root.transform, "P4_WestCourt_Stone",   new Vector3(-16.5f, 48.012f, 456.0f), new Vector3(21f, 0.04f, 30f), tm["plaza_stone"]);
            CreateDecorSlab(root.transform, "P4_WestCourt_Border",  new Vector3(-16.5f, 48.005f, 456.0f), new Vector3(22.2f, 0.03f, 31.2f), tm["brass_gold"]);
            CreateDecorSlab(root.transform, "P4_SouthCourt_Stone",  new Vector3(0.0f, 48.012f, 444.5f), new Vector3(20f, 0.04f, 13f), tm["plaza_stone"]);
            CreateDecorSlab(root.transform, "P4_LandingCarpet",     new Vector3(0.0f, 48.034f, 444.5f), new Vector3(5.2f, 0.02f, 13.4f), tm["carpet_blue"]);
            CreateDecorSlab(root.transform, "P4_BoardCarpet",       new Vector3(-10.5f, 48.030f, 453.0f), new Vector3(9.5f, 0.02f, 4.4f), tm["carpet_blue"]);
            foreach (var pos in new[]
            {
                new Vector3(-27f, 48f, 442f), new Vector3(16f, 48f, 442f),
                new Vector3(-27f, 48f, 470f), new Vector3(16f, 48f, 470f)
            })
                PlaceOrnament(root.transform, "Ch4V2_RoyalStone_FlowerUrn", pos, kitMats, 1.25f);
            PlaceOrnament(root.transform, "Ch4V2_SkyLantern_Post", new Vector3(-11f, 48f, 472f), kitMats, 1.1f);
            PlaceOrnament(root.transform, "Ch4V2_SkyLantern_Post", new Vector3( 11f, 48f, 472f), kitMats, 1.1f);
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        private static void RemapRenderers(GameObject root, Func<Renderer, string, Material> mapper)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var orig = r.sharedMaterials;
                if (orig == null || orig.Length == 0) continue;
                var next = new Material[orig.Length];
                bool changed = false;
                for (int i = 0; i < orig.Length; i++)
                {
                    string mName = orig[i] != null ? orig[i].name : "";
                    Material rep = mapper(r, mName);
                    if (rep != null && rep != orig[i])
                    {
                        next[i] = rep;
                        changed = true;
                    }
                    else
                    {
                        next[i] = orig[i];
                    }
                }
                if (changed)
                {
                    r.sharedMaterials = next;
                    EditorUtility.SetDirty(r);
                }
            }
        }

        private static void UpdateNpcDialogue(string npcGoName, string newTitle, (string title, string content)[] pages)
        {
            var go = GameObject.Find(npcGoName);
            if (go == null) return;
            var npc = go.GetComponent<TutorialNpc>();
            if (npc == null) return;

            var so = new SerializedObject(npc);
            var titleProp = so.FindProperty("npcTitle");
            if (titleProp != null) titleProp.stringValue = newTitle;

            var pagesProp = so.FindProperty("pages");
            if (pagesProp != null && pagesProp.isArray)
            {
                pagesProp.arraySize = pages.Length;
                for (int i = 0; i < pages.Length; i++)
                {
                    var el = pagesProp.GetArrayElementAtIndex(i);
                    var pt = el.FindPropertyRelative("pageTitle");
                    var pc = el.FindPropertyRelative("pageContent");
                    if (pt != null) pt.stringValue = pages[i].title;
                    if (pc != null) pc.stringValue = pages[i].content;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(npc);
        }

        private static void UpdateSerializedStrings(GameObject go, Type compType, Dictionary<string, string> updates)
        {
            if (go == null) return;
            var comp = go.GetComponent(compType);
            if (comp == null) return;
            var so = new SerializedObject(comp);
            foreach (var kv in updates)
            {
                var p = so.FindProperty(kv.Key);
                if (p != null && p.propertyType == SerializedPropertyType.String)
                    p.stringValue = kv.Value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(comp);
        }

        private static void CreateDecorSlab(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = localPos;
            q.transform.localScale = size;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject InstantiateKitChild(string fbxName, Transform parent, Dictionary<string, Material> kitMats)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitModelsV2 + fbxName + ".fbx");
            if (prefab == null)
            {
                Debug.LogWarning("[Ch4PuzzleTheme] Missing FBX: " + fbxName);
                return null;
            }
            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) return null;
            RemapKitMaterials(inst, kitMats);
            return inst;
        }

        private static void PlaceOrnament(Transform parent, string fbxName, Vector3 worldPos, Dictionary<string, Material> kitMats, float scale = 1.0f, float yaw = 0f)
        {
            var go = InstantiateKitChild(fbxName, parent, kitMats);
            if (go == null) return;
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
        }

        private static void RemapKitMaterials(GameObject root, Dictionary<string, Material> kitMats)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var src = mr.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string n = src[i] != null ? src[i].name : "";
                    Material repl = null;
                    if      (n.Contains("LimestoneLight")) kitMats.TryGetValue("stone_light", out repl);
                    else if (n.Contains("LimestoneMid"))   kitMats.TryGetValue("stone_mid", out repl);
                    else if (n.Contains("SlateDark"))      kitMats.TryGetValue("stone_dark", out repl);
                    else if (n.Contains("RockUnderside"))  kitMats.TryGetValue("rock_under", out repl);
                    else if (n.Contains("MossGrass"))      kitMats.TryGetValue("moss_grass", out repl);
                    else if (n.Contains("GrassDeep"))      kitMats.TryGetValue("grass_deep", out repl);
                    else if (n.Contains("RoofSlateBlue"))  kitMats.TryGetValue("roof_slate", out repl);
                    else if (n.Contains("BrassGold"))      kitMats.TryGetValue("brass_gold", out repl);
                    else if (n.Contains("RoyalBlue"))      kitMats.TryGetValue("royal_blue", out repl);
                    else if (n.Contains("CyanGem"))        kitMats.TryGetValue("cyan_gem", out repl);
                    else if (n.Contains("LanternGlow"))    kitMats.TryGetValue("lantern_glow", out repl);
                    else if (n.Contains("WoodCedar"))      kitMats.TryGetValue("wood_cedar", out repl);
                    else if (n.Contains("EarthSoil"))      kitMats.TryGetValue("earth_soil", out repl);
                    else if (n.Contains("BirchBark"))      kitMats.TryGetValue("birch_bark", out repl);
                    else if (n.Contains("FlowerWarm"))     kitMats.TryGetValue("flower_warm", out repl);
                    else kitMats.TryGetValue("stone_light", out repl);
                    dst[i] = repl != null ? repl : src[i];
                }
                mr.sharedMaterials = dst;
            }
        }

        private static void RemoveChildByName(Transform parent, string childName)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var ch = parent.GetChild(i);
                if (ch.name == childName)
                    UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }
        }
    }
}
