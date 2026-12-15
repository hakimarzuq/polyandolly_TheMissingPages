#if UNITY_EDITOR
using System.Collections.Generic;
using Chapter1.AdventureObstacles;
using Chapter3.AdventureObstacles;
using PolyAndOlly.Audio;
using PolyAndOlly.ChapterFlow;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Builder rintangan Chapter 3 (Arid Canyon & Desert Ruins — Biped 2 High Cliff Edition):
    /// 4 mekanik eksklusif Chapter 3 (bebas daur ulang Ch1/Ch2), disusun rapi & simetris di tengah lane:
    ///   * QuicksandSinkSlab (4 celah / 10 slab — melebur & reform sesuai ukuran Poly Small/Normal/Large!)
    ///   * MirageRelayBridge (3 celah — estafet jembatan runtuh hold-relay 1.0s!)
    ///   * SandstoneFerrySlab (1 celah Oasis Adv 1 — 2 rakit batu pasir meluncur berlawanan fase di atas rel!)
    ///   * RuinShockwavePillar (20 pilar — cincin angin coklat "wushh" + knockback nyata!)
    /// Dipertahankan secukupnya sesuai permintaan & celah terrain asli:
    ///   * Sandstorm Wind: 4 unit (khusus Adv 2, 0 di Zona 0)
    ///   * Bounce Sand Geyser: 8 unit (khusus celah pilar asli Adv 3)
    ///   * Twin Victory Seals (● + ■) sebelum PaperFragment_Ch3
    /// </summary>
    public static class Chapter3CanyonObstaclesTool
    {
        private const string PropFbxDir = "Assets/TearawayCanyonKit/Models/Props";
        private const string MechFbxDir = "Assets/TearawayCanyonKit/Models/Mechanics";
        private const string LivingPropsFbxDir = "Assets/TearawayCanyonKit/Models/LivingProps";

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/4. Rebuild All Adventure Zones (S-Curve Pods)", priority = 20)]
        public static void RebuildAllZonesMenu()
        {
            var palette = Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette();
            RebuildAllZonesInternal(palette);
            MarkDirty();
        }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/Zones/Rebuild Zone 0 (3 Pods, 0 Wind)", priority = 30)]
        public static void RebuildZ0Menu() { RebuildZone0(Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette()); MarkDirty(); }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/Zones/Rebuild Adv 1 (4 Pods)", priority = 31)]
        public static void RebuildAdv1Menu() { RebuildAdv1(Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette()); MarkDirty(); }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/Zones/Rebuild Adv 2 (4 Pods, 4 Wind)", priority = 32)]
        public static void RebuildAdv2Menu() { RebuildAdv2(Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette()); MarkDirty(); }

        [MenuItem("Tools/Poly & Olly/Chapter 3 Arid Canyon/Zones/Rebuild Adv 3 (5 Pods, 8 Gap Geysers)", priority = 33)]
        public static void RebuildAdv3Menu() { RebuildAdv3(Chapter3CanyonAtmosphereBuilder.BuildCanyonMaterialPalette()); MarkDirty(); }

        public static void RebuildAllZonesInternal(Dictionary<string, Material> palette)
        {
            RebuildZone0(palette);
            RebuildAdv1(palette);
            RebuildAdv2(palette);
            RebuildAdv3(palette);
        }

        // =========================================================================
        // ZONA 0 (Extended S-Curve X=-24->+54, Z=-120..+48, 246m polyline, 3 Pods, ZERO Wind!)
        // =========================================================================
        private static void RebuildZone0(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Ch3_00_FrostMeltTrail");

            // Pod 1: Mirage intro gap (+Z along X=-24, Z=-80..-72, 8m)
            Transform pod1 = CreatePod(root, "Z0_Pod1_MirageIntro");
            BuildMirageRelayBridge(pod1, "Z0_MirageIntro",
                startPos: new Vector3(-24f, 4.4f, -80f),
                endPos: new Vector3(-24f, 5.2f, -72f),
                altarStart: new Vector3(-24f, 4.4f, -83.0f),
                altarEnd: new Vector3(-24f, 5.2f, -69.0f),
                bridgeWidth: 7.4f, holdDuration: 1.0f, addSign: true, palette: palette);

            // Pod 2: Shockwave intro (dist=76) & warm-up (+X leg at (0, 6.4, -26), dist=118) + CP_Z0_Mid at Corner C1 (54, 8.7, -26)
            Transform pod2 = CreatePod(root, "Z0_Pod2_ShockwaveWarmup");
            BuildShockwavePillarAtDist(pod2, "Z0_Shockwave_Intro", Chapter3LaneSymmetry.Z0Ctrl,
                dist: 76f, speed: 4.0f, maxRadius: 7.4f, cycle: 4.0f, phase: 0.4f, addSign: true, palette: palette);
            BuildShockwavePillarAtDist(pod2, "Z0_Shockwave_Warmup", Chapter3LaneSymmetry.Z0Ctrl,
                dist: 118f, speed: 4.2f, maxRadius: 7.4f, cycle: 3.6f, phase: 0f, addSign: false, palette: palette);
            Chapter3CanyonWorldBuilder.CreateCheckpointObject("CP_Z0_Mid",
                new Vector3(54f, 8.7f, -26f), 1, false, true, pod2, rightOverride: Vector3.right);

            // Pod 3: Quicksand gap (+X along Z=-26, X=12..24, 12m) -> Corner C1 -> stepped descent Shockwaves (194m & 228m) -> Fase 1 (54, 48)
            Transform pod3 = CreatePod(root, "Z0_Pod3_QuicksandGap");
            BuildQuicksandRow(pod3, "Z0_Quicksand",
                new Vector3(12f, 6.8f, -26f), new Vector3(24f, 7.6f, -26f),
                slabCount: 2, slabSize: 4.8f, sinkDepth: 4.0f, sinkSpeed: 1.25f, riseSpeed: 2.3f, addSign: true, palette: palette);
            BuildShockwavePillarAtDist(pod3, "Z0_Shockwave_DescentA", Chapter3LaneSymmetry.Z0Ctrl,
                dist: 194f, speed: 4.4f, maxRadius: 7.6f, cycle: 3.8f, phase: 0.0f, addSign: false, palette: palette);
            BuildShockwavePillarAtDist(pod3, "Z0_Shockwave_DescentB", Chapter3LaneSymmetry.Z0Ctrl,
                dist: 228f, speed: 4.6f, maxRadius: 7.6f, cycle: 3.6f, phase: 1.2f, addSign: false, palette: palette);
        }

        // =========================================================================
        // ADV 1 (Extended S-Curve X=+54->-58, Z=118..470, 464m polyline, 4 Pods — Oasis Ferry!)
        // =========================================================================
        private static void RebuildAdv1(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Ch3_01_TilesAndPendulums");

            // Pod 1: Entry shockwave (dist=24) + Quicksand crossing (-X along Z=158, X=20..2, 18m) — 3 slab
            Transform pod1 = CreatePod(root, "Adv1_Pod1_Quicksand");
            BuildShockwavePillarAtDist(pod1, "Adv1_Shockwave_Entry", Chapter3LaneSymmetry.Adv1Ctrl,
                dist: 24f, speed: 4.8f, maxRadius: 7.8f, cycle: 3.5f, phase: 0.0f, addSign: false, palette: palette);
            BuildQuicksandRow(pod1, "Adv1_Quicksand_1",
                new Vector3(20f, 12.0f, 158f), new Vector3(2f, 12.8f, 158f),
                slabCount: 3, slabSize: 4.8f, sinkDepth: 4.2f, sinkSpeed: 1.35f, riseSpeed: 2.1f, addSign: false, palette: palette);

            // Pod 2: Shockwave ridge (dist=116) + Hub CP_Adv1_A (-58, 14.7, 158) + BoneRib pacing pillars (186m, 218m)
            Transform pod2 = CreatePod(root, "Adv1_Pod2_Shockwave");
            BuildShockwavePillarAtDist(pod2, "Adv1_Shockwave_1", Chapter3LaneSymmetry.Adv1Ctrl,
                dist: 116f, speed: 5.2f, maxRadius: 8.2f, cycle: 3.2f, phase: 0.0f, addSign: false, palette: palette);
            Chapter3CanyonWorldBuilder.CreateCheckpointObject("CP_Adv1_A",
                new Vector3(-58f, 14.7f, 158f), 11, false, true, pod2, rightOverride: Vector3.right);
            BuildShockwavePillarAtDist(pod2, "Adv1_Shockwave_BoneA", Chapter3LaneSymmetry.Adv1Ctrl,
                dist: 186f, speed: 5.2f, maxRadius: 8.0f, cycle: 3.3f, phase: 0.3f, addSign: false, palette: palette);
            BuildShockwavePillarAtDist(pod2, "Adv1_Shockwave_BoneB", Chapter3LaneSymmetry.Adv1Ctrl,
                dist: 218f, speed: 5.4f, maxRadius: 8.0f, cycle: 3.1f, phase: 1.4f, addSign: false, palette: palette);

            // Pod 3: Sandstone Ferry Oasis crossing (+Z along X=-58, Z=246..272, 26m, opposite phase) + MidIsland + Saddle pillars (298m, 326m) + CP_Adv1_B (-58, 352)
            Transform pod3 = CreatePod(root, "Adv1_Pod3_OasisFerry");
            BuildOasisFerryPair(pod3, "Adv1_OasisFerry",
                southLip: new Vector3(-58f, 16.6f, 246f),
                northLip: new Vector3(-58f, 17.4f, 272f),
                midIslandPos: new Vector3(-58f, 17.0f, 259f),
                palette: palette);
            BuildShockwavePillarAtDist(pod3, "Adv1_Shockwave_SaddleA", Chapter3LaneSymmetry.Adv1Ctrl,
                dist: 298f, speed: 5.5f, maxRadius: 8.0f, cycle: 3.1f, phase: 0.2f, addSign: false, palette: palette);
            BuildShockwavePillarAtDist(pod3, "Adv1_Shockwave_SaddleB", Chapter3LaneSymmetry.Adv1Ctrl,
                dist: 326f, speed: 5.6f, maxRadius: 8.2f, cycle: 3.0f, phase: 1.3f, addSign: false, palette: palette);
            Chapter3CanyonWorldBuilder.CreateCheckpointObject("CP_Adv1_B",
                new Vector3(-58f, 19.5f, 352f), 12, false, true, pod3, rightOverride: Vector3.right);

            // Pod 4: Quicksand long (+Z along X=-58, Z=386..410, 24m) + closing pillar (Z=444, dist=438) -> Fase 2 (-58, 470)
            Transform pod4 = CreatePod(root, "Adv1_Pod4_QuicksandExit");
            BuildQuicksandRow(pod4, "Adv1_Quicksand_Long",
                new Vector3(-58f, 19.8f, 386f), new Vector3(-58f, 20.8f, 410f),
                slabCount: 3, slabSize: 5.4f, sinkDepth: 4.5f, sinkSpeed: 1.45f, riseSpeed: 2.0f, addSign: false, palette: palette);
            BuildShockwavePillarAtDist(pod4, "Adv1_Shockwave_Exit", Chapter3LaneSymmetry.Adv1Ctrl,
                dist: 438f, speed: 5.6f, maxRadius: 8.2f, cycle: 3.0f, phase: 0.9f, addSign: false, palette: palette);
        }

        // =========================================================================
        // ADV 2 (Extended S-Curve X=-58->+66, Z=570..916, 470m polyline, 4 Pods — 4 Wind!)
        // =========================================================================
        private static void RebuildAdv2(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Ch3_02_WindAndOrbs");

            // Pod 1: Entry Shockwave (dist=22) + Shockwave court plaza (-58, 24.4, 620, dist=50)
            Transform pod1 = CreatePod(root, "Adv2_Pod1_ShockwaveCourt");
            BuildShockwavePillarAtDist(pod1, "Adv2_Shockwave_Entry", Chapter3LaneSymmetry.Adv2Ctrl,
                dist: 22f, speed: 5.6f, maxRadius: 8.0f, cycle: 3.1f, phase: 0.4f, addSign: false, palette: palette);
            BuildShockwavePillarAtDist(pod1, "Adv2_Shockwave_Court", Chapter3LaneSymmetry.Adv2Ctrl,
                dist: 50f, speed: 5.8f, maxRadius: 9.8f, cycle: 3.0f, phase: 0.0f, addSign: false, palette: palette);

            // Pod 2: First Sandstorm along 100m +X Wind Corridor (Z=620, Wind_1 (-20)=dist 88, Wind_2 (22)=dist 130) + Hub CP_Adv2_A (66, 30.8, 620)
            Transform pod2 = CreatePod(root, "Adv2_Pod2_FirstSandstorm");
            BuildWindEmitterZone(pod2, "Adv2_Wind_1", Chapter3LaneSymmetry.Adv2Ctrl, dist: 88f, sideSign: -1f, pushSpeed: 6.0f, phase: 0.0f, width: 10f, length: 22f, palette: palette);
            BuildWindEmitterZone(pod2, "Adv2_Wind_2", Chapter3LaneSymmetry.Adv2Ctrl, dist: 130f, sideSign: 1f, pushSpeed: 6.5f, phase: 1.8f, width: 10f, length: 22f, palette: palette);
            Chapter3CanyonWorldBuilder.CreateCheckpointObject("CP_Adv2_A",
                new Vector3(66f, 31.3f, 620f), 21, false, true, pod2, rightOverride: Vector3.right);

            // Pod 3: Switchback Shockwaves (194m, 226m) + Mirage gap (66, 720..736, 16m)
            Transform pod3 = CreatePod(root, "Adv2_Pod3_CurveMirage");
            BuildShockwavePillarAtDist(pod3, "Adv2_Shockwave_Mid", Chapter3LaneSymmetry.Adv2Ctrl,
                dist: 194f, speed: 5.9f, maxRadius: 8.2f, cycle: 3.0f, phase: 0.8f, addSign: false, palette: palette);
            BuildShockwavePillarAtDist(pod3, "Adv2_Shockwave_Curve", Chapter3LaneSymmetry.Adv2Ctrl,
                dist: 226f, speed: 6.0f, maxRadius: 8.2f, cycle: 2.9f, phase: 0.5f, addSign: false, palette: palette);
            BuildMirageRelayBridge(pod3, "Adv2_Mirage_Gorge",
                startPos: new Vector3(66f, 34.4f, 720f),
                endPos: new Vector3(66f, 35.4f, 736f),
                altarStart: new Vector3(66f, 34.4f, 717.2f),
                altarEnd: new Vector3(66f, 35.4f, 738.8f),
                bridgeWidth: 6.6f, holdDuration: 1.0f, addSign: false, palette: palette);

            // Pod 4: Gust Run (+Z along X=66, Wind_3 (782)=dist 336, Wind_4 (828)=dist 382) + CP_Adv2_B (66, 41.1, 878) + Exit Shockwave (dist=446) -> Fase 3 (66, 916)
            Transform pod4 = CreatePod(root, "Adv2_Pod4_GustRun");
            BuildWindEmitterZone(pod4, "Adv2_Wind_3", Chapter3LaneSymmetry.Adv2Ctrl, dist: 336f, sideSign: -1f, pushSpeed: 7.2f, phase: 0.4f, width: 10f, length: 22f, palette: palette);
            BuildWindEmitterZone(pod4, "Adv2_Wind_4", Chapter3LaneSymmetry.Adv2Ctrl, dist: 382f, sideSign: 1f, pushSpeed: 7.6f, phase: 2.1f, width: 10f, length: 22f, palette: palette);
            Chapter3CanyonWorldBuilder.CreateCheckpointObject("CP_Adv2_B",
                new Vector3(66f, 41.1f, 878f), 22, false, true, pod4, rightOverride: Vector3.right);
            BuildShockwavePillarAtDist(pod4, "Adv2_Shockwave_Exit", Chapter3LaneSymmetry.Adv2Ctrl,
                dist: 446f, speed: 6.0f, maxRadius: 8.2f, cycle: 2.9f, phase: 0.2f, addSign: false, palette: palette);
        }

        // =========================================================================
        // ADV 3 (Extended S-Curve X=+66->-56->0, Z=1056..1382, 490m polyline, 5 Pods — 8 Gap Geysers + Victory Seals!)
        // =========================================================================
        private static void RebuildAdv3(Dictionary<string, Material> palette)
        {
            Transform root = ResetZoneRoot("Zone_Ch3_03_GeysersAndSeesaw");

            // Pod 1: Twin alternating Shockwave Pillars on 90m straight runway (X=66, Z=1084/1112) + PreG1 pillar (dist=82)
            Transform pod1 = CreatePod(root, "Adv3_Pod1_TwinShockwave");
            BuildShockwavePillarAt(pod1, "Adv3_Shockwave_TwinL", new Vector3(63.6f, 42.0f, 1084f), 5.8f, 8.6f, 3.0f, 0.0f, addSign: false, palette: palette);
            BuildShockwavePillarAt(pod1, "Adv3_Shockwave_TwinR", new Vector3(68.4f, 42.0f, 1112f), 5.8f, 8.6f, 3.0f, 1.5f, addSign: false, palette: palette);
            BuildShockwavePillarAtDist(pod1, "Adv3_Shockwave_PreG1", Chapter3LaneSymmetry.Adv3Ctrl,
                dist: 82f, speed: 6.0f, maxRadius: 8.2f, cycle: 2.9f, phase: 0.5f, addSign: false, palette: palette);

            // Pod 2: Real hoodoo gap Geysers W1 (-X along Z=1156: 60->44->22->-5) + Ridge pillar (dist=186)
            Transform pod2 = CreatePod(root, "Adv3_Pod2_GeyserStep1");
            BuildGeyserPad(pod2, "Adv3_W1_Geyser_0", new Vector3(60f, 42.5f, 1156f), 13.4f, 6.8f, palette, aimTarget: new Vector3(44f, 43.4f, 1156f));
            BuildGeyserPad(pod2, "Adv3_W1_Geyser_1", new Vector3(44f, 43.4f, 1156f), 14.0f, 7.6f, palette, aimTarget: new Vector3(22f, 44.3f, 1156f));
            BuildGeyserPad(pod2, "Adv3_W1_Geyser_2", new Vector3(22f, 44.3f, 1156f), 14.6f, 8.2f, palette, aimTarget: new Vector3(-5f, 45.2f, 1156f));
            BuildShockwavePillarAtDist(pod2, "Adv3_Shockwave_Ridge", Chapter3LaneSymmetry.Adv3Ctrl,
                dist: 186f, speed: 6.2f, maxRadius: 8.2f, cycle: 2.8f, phase: 0.9f, addSign: false, palette: palette);

            // Pod 3: Climbing Quicksand gap (+Z along X=-56, Z=1166..1182) + CP_Adv3_A (-56, 48.5, 1214)
            Transform pod3 = CreatePod(root, "Adv3_Pod3_QuicksandClimb");
            BuildQuicksandRow(pod3, "Adv3_Quicksand_Climb",
                new Vector3(-56f, 46.0f, 1166f), new Vector3(-56f, 47.8f, 1182f),
                slabCount: 2, slabSize: 5.2f, sinkDepth: 4.0f, sinkSpeed: 1.05f, riseSpeed: 2.6f, addSign: false, palette: palette);
            Chapter3CanyonWorldBuilder.CreateCheckpointObject("CP_Adv3_A",
                new Vector3(-56f, 48.5f, 1214f), 31, false, true, pod3, rightOverride: Vector3.right);

            // Pod 4: Zig-zag hoodoo gap Geysers W2 (+Z) + Hub CP_Adv3_B (-56, 50.9, 1288) + Mirage Summit (+X!)
            Transform pod4 = CreatePod(root, "Adv3_Pod4_ZigZagGeysers");
            BuildGeyserPad(pod4, "Adv3_W2_Geyser_0", new Vector3(-56f, 48.0f, 1220f), 14.2f, 7.8f, palette, aimTarget: new Vector3(-42f, 48.8f, 1244f));
            BuildGeyserPad(pod4, "Adv3_W2_Geyser_1", new Vector3(-42f, 48.8f, 1244f), 14.6f, 8.2f, palette, aimTarget: new Vector3(-66f, 49.6f, 1264f));
            BuildGeyserPad(pod4, "Adv3_W2_Geyser_2", new Vector3(-66f, 49.6f, 1264f), 13.8f, 6.9f, palette, aimTarget: new Vector3(-56f, 50.4f, 1284f));
            Chapter3CanyonWorldBuilder.CreateCheckpointObject("CP_Adv3_B",
                new Vector3(-56f, 50.9f, 1288f), 32, false, true, pod4, rightOverride: Vector3.back);
            BuildMirageRelayBridge(pod4, "Adv3_Mirage_Summit",
                startPos: new Vector3(-45f, 50.4f, 1288f),
                endPos: new Vector3(-29f, 51.2f, 1288f),
                altarStart: new Vector3(-47.8f, 50.4f, 1288f),
                altarEnd: new Vector3(-26.2f, 51.2f, 1288f),
                bridgeWidth: 6.6f, holdDuration: 1.0f, addSign: false, palette: palette);

            // Pod 5: High hoodoo gap Geysers W3 -> CP_Adv3_D (0, 54.5, 1338) -> Twin Victory Seals (0, 54.0, 1354)
            Transform pod5 = CreatePod(root, "Adv3_Pod5_HighGeyserSummit");
            BuildGeyserPad(pod5, "Adv3_W3_Geyser_0", new Vector3(-11f, 51.8f, 1288f), 14.2f, 7.6f, palette, aimTarget: new Vector3(4f, 52.8f, 1312f));
            BuildGeyserPad(pod5, "Adv3_W3_Geyser_1", new Vector3(4f, 52.8f, 1312f), 14.6f, 7.4f, palette, aimTarget: new Vector3(0f, 54.0f, 1334f));
            Chapter3CanyonWorldBuilder.CreateCheckpointObject("CP_Adv3_D",
                new Vector3(0f, 54.5f, 1338f), 34, false, true, pod5, rightOverride: Vector3.right);
            BuildTwinVictorySeals(pod5, "Adv3_TwinVictorySeals", new Vector3(0f, 54.0f, 1354f), palette);
        }

        // =========================================================================
        // 3 NEW EXCLUSIVE CHAPTER 3 MECHANIC BUILDERS
        // =========================================================================

        private static void BuildQuicksandRow(
            Transform parent, string name, Vector3 startPos, Vector3 endPos,
            int slabCount, float slabSize, float sinkDepth, float sinkSpeed, float riseSpeed,
            bool addSign, Dictionary<string, Material> palette)
        {
            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);

            Vector3 dir = endPos - startPos;
            dir.y = 0f;
            Vector3 fwd = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Quaternion yaw = Quaternion.LookRotation(fwd, Vector3.up);

            for (int i = 0; i < slabCount; i++)
            {
                float t = (i + 0.5f) / slabCount;
                Vector3 pos = Vector3.Lerp(startPos, endPos, t);

                // Bespoke Ch3_Quicksand_Slab.fbx (cekungan pasir + tab merah bahaya, top-center at Z=0!)
                var slabGo = InstantiateMechanic("Ch3_Quicksand_Slab", grp, $"{name}_Slab_{i + 1}", pos, yaw, palette, addBoxCollider: false);
                var rend = slabGo.GetComponentInChildren<Renderer>();
                float sScale = slabSize / 5.0f;
                slabGo.transform.localScale = new Vector3(sScale, 1.0f, sScale);
                var col = slabGo.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, -0.29f, 0f);
                col.size = new Vector3(5.0f, 0.58f, 5.0f);

                // Subtle sandstone dust emitter while sinking
                var psGo = new GameObject("SandDust");
                psGo.transform.SetParent(slabGo.transform, false);
                psGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                var ps = psGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = 0.65f;
                main.startSpeed = 1.1f;
                main.startSize = 0.35f;
                main.startColor = new Color(0.90f, 0.66f, 0.38f, 0.75f);
                main.gravityModifier = 0.2f;
                var emit = ps.emission;
                emit.rateOverTime = 16f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(slabSize * 0.8f, 0.1f, slabSize * 0.8f);
                var psRend = ps.GetComponent<ParticleSystemRenderer>();
                Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                if (s != null) psRend.sharedMaterial = new Material(s) { color = new Color(0.90f, 0.66f, 0.38f, 0.75f) };

                var qs = slabGo.AddComponent<QuicksandSinkSlab>();
                qs.Configure(col, rend, ps, sinkDepth, sinkSpeed, riseSpeed);
                WireQuicksandVfxAndAudio(slabGo.transform, qs, slabSize);
            }

            if (addSign)
            {
                Vector3 signPos = startPos - right * 4.2f - fwd * 2.8f + Vector3.up * 2.1f;
                if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(signPos.x, signPos.z, startPos.y, out float sy))
                    signPos.y = sy + 2.1f;
                CreateSignBoard(grp, $"{name}_Sign", signPos, yaw * Quaternion.Euler(0f, 18f, 0f),
                    "<b>PASIR HISAP</b>\n<size=72%>Poly Kecil lebih aman!</size>", palette, boardWidth: 4.3f, insetTarget: startPos - fwd * 2.8f);
            }
        }

        private static void WireQuicksandVfxAndAudio(Transform slabTf, QuicksandSinkSlab qs, float slabSize)
        {
            var puffMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayCanyonKit/Materials/Mat_Ch3_DustPuff.mat");

            // Upgrade SandDust to heavy falling brown crumble cascade
            var dustTf = slabTf.Find("SandDust");
            if (dustTf != null && dustTf.TryGetComponent<ParticleSystem>(out var dustPs))
            {
                var main = dustPs.main;
                main.playOnAwake = false;
                main.loop = true;
                main.maxParticles = 96;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
                main.startColor = new Color(0.72f, 0.46f, 0.25f, 0.90f);
                main.gravityModifier = 0.85f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emit = dustPs.emission;
                emit.rateOverTime = 42f;
                var sh = dustPs.shape;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.scale = new Vector3(Mathf.Max(2.5f, slabSize * 0.85f), 0.2f, Mathf.Max(2.5f, slabSize * 0.85f));
                var pr = dustPs.GetComponent<ParticleSystemRenderer>();
                if (puffMat != null) pr.sharedMaterial = puffMat;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // ReformHint swirling upward sand cue before slab reappears
            var oldHint = slabTf.Find("ReformHintDust");
            GameObject hintGo = oldHint != null ? oldHint.gameObject : new GameObject("ReformHintDust");
            hintGo.transform.SetParent(slabTf, false);
            hintGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            var hintPs = hintGo.GetComponent<ParticleSystem>();
            if (hintPs == null) hintPs = hintGo.AddComponent<ParticleSystem>();
            var hm = hintPs.main;
            hm.playOnAwake = false;
            hm.loop = true;
            hm.maxParticles = 32;
            hm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.85f);
            hm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            hm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
            hm.startColor = new Color(0.88f, 0.64f, 0.36f, 0.65f);
            hm.gravityModifier = -0.35f;
            hm.simulationSpace = ParticleSystemSimulationSpace.World;
            var he = hintPs.emission;
            he.rateOverTime = 22f;
            var hsh = hintPs.shape;
            hsh.shapeType = ParticleSystemShapeType.Circle;
            hsh.radius = Mathf.Max(1.2f, slabSize * 0.42f);
            var hpr = hintPs.GetComponent<ParticleSystemRenderer>();
            if (puffMat != null) hpr.sharedMaterial = puffMat;
            hpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var src = EnsureObstacleSfxSource(slabTf, "QuicksandSFX", slabTf.position, minDist: 6f, maxDist: 34f);
            var crumble = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Quicksand_Crumble.wav");
            var reform = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Quicksand_Reform.wav");
            qs.ConfigureAudio(src, crumble, reform, hintPs, volume: 0.85f);
            EditorUtility.SetDirty(qs);
        }

        private static void BuildMirageRelayBridge(
            Transform parent, string name, Vector3 startPos, Vector3 endPos,
            Vector3 altarStart, Vector3 altarEnd, float bridgeWidth, float holdDuration,
            bool addSign, Dictionary<string, Material> palette)
        {
            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);

            Vector3 mid = (startPos + endPos) * 0.5f;
            Vector3 diff = endPos - startPos;
            Vector3 flatFwd = diff; flatFwd.y = 0f;
            flatFwd = flatFwd.sqrMagnitude > 1e-4f ? flatFwd.normalized : Vector3.forward;
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd).normalized;
            float len = diff.magnitude + 0.76f; // 0.38m overlap flush on each straight 0-deg abutment lip
            Quaternion rot = Quaternion.LookRotation(diff.normalized, Vector3.up);
            Quaternion yawOnly = Quaternion.LookRotation(flatFwd, Vector3.up);

            // Bespoke 6-chunk Ruined Recall Bridge (BridgeChunk_0..5, top-center at local Y=0!)
            var bridgeGo = InstantiateMechanic("Ch3_RuinedRecallBridge", grp, $"{name}_Deck", mid, rot, palette, addBoxCollider: false);
            bridgeGo.transform.localScale = new Vector3(bridgeWidth / 6.6f, 1.0f, len / 10.0f);

            var chunkList = new List<Transform>();
            var colList = new List<Collider>();
            for (int i = 0; i < 6; i++)
            {
                var ch = bridgeGo.transform.Find($"BridgeChunk_{i}");
                if (ch == null) continue;
                var mf = ch.GetComponent<MeshFilter>();
                var bc = ch.gameObject.AddComponent<BoxCollider>();
                if (mf != null && mf.sharedMesh != null)
                {
                    bc.center = new Vector3(mf.sharedMesh.bounds.center.x, -0.28f, mf.sharedMesh.bounds.center.z);
                    bc.size = new Vector3(6.6f, 0.56f, Mathf.Max(1.45f, mf.sharedMesh.bounds.size.z));
                }
                else
                {
                    bc.center = new Vector3(0f, -0.28f, 0f);
                    bc.size = new Vector3(6.6f, 0.56f, 1.65f);
                }
                chunkList.Add(ch);
                colList.Add(bc);
            }

            // Two grounded bespoke Ch3_SunAltar_Switch (south/west & north/east lips -> zero softlocks!)
            var aStart = BuildSunAltar(grp, $"{name}_Altar_S", altarStart, startPos.y, rot, palette, out var aStartRend);
            var aEnd = BuildSunAltar(grp, $"{name}_Altar_N", altarEnd, endPos.y, rot, palette, out var aEndRend);

            // Floating compact readout centered above the gap, rotated to face approaching lane
            var lblGo = new GameObject($"{name}_Label");
            lblGo.transform.SetParent(grp, false);
            lblGo.transform.position = mid + Vector3.up * 3.15f;
            lblGo.transform.rotation = yawOnly;
            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = "<b>JEMBATAN RUNTUH</b>\n<size=70%>Tahan Altar (Bergantian!)</size>";
            tmp.fontSize = 3.8f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            var rt = lblGo.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(6.8f, 2.0f);

            var bridge = grp.gameObject.AddComponent<MirageRelayBridge>();
            bridge.ConfigureChunks(
                chunkList.ToArray(),
                colList.ToArray(),
                new[] { aStart, aEnd },
                new[] { aStartRend, aEndRend },
                tmp, holdDuration, slamBonus: 0.0f, triggerRadius: 1.75f);
            WireMirageBridgeAudio(grp, bridge, mid);

            if (addSign)
            {
                Vector3 signPos = altarStart - flatRight * 4.5f - flatFwd * 1.8f;
                if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(signPos.x, signPos.z, altarStart.y, out float sy))
                    signPos.y = sy;
                CreateSignBoard(grp, $"{name}_Sign", signPos + Vector3.up * 2.1f, yawOnly * Quaternion.Euler(0f, 18f, 0f),
                    "<b>JEMBATAN RUNTUH</b>\n<size=72%>Tahan Altar bergantian!</size>", palette, boardWidth: 4.5f, insetTarget: altarStart - flatFwd * 1.8f);
            }
        }

        public static int WireAllMirageBridgesInActiveScene()
        {
            int count = 0;
            foreach (var bridge in Object.FindObjectsByType<MirageRelayBridge>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(bridge);
                so.FindProperty("holdDuration").floatValue = 1.0f;
                so.FindProperty("flickerWarningTime").floatValue = 1.0f;
                so.FindProperty("slamBonusDuration").floatValue = 0.0f;
                so.FindProperty("assembleDuration").floatValue = 1.45f;
                so.FindProperty("chunkStagger").floatValue = 0.22f;
                so.FindProperty("collapseDuration").floatValue = 1.30f;
                so.FindProperty("pauseTimerWhileAssembling").boolValue = false;
                so.FindProperty("dropDepthMin").floatValue = 18.5f;
                so.FindProperty("dropDepthMax").floatValue = 26.5f;
                so.FindProperty("altarPressDepth").floatValue = 0.085f;
                so.FindProperty("altarPressSpeed").floatValue = 12.0f;

                var altarsProp = so.FindProperty("sunAltars");
                var capsProp = so.FindProperty("altarCaps");
                if (altarsProp != null && capsProp != null)
                {
                    capsProp.arraySize = altarsProp.arraySize;
                    for (int i = 0; i < altarsProp.arraySize; i++)
                    {
                        var altarTf = altarsProp.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                        capsProp.GetArrayElementAtIndex(i).objectReferenceValue = altarTf != null ? altarTf.Find("SunAltar_Cap") : null;
                    }
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                var lbl = bridge.transform.Find($"{bridge.name}_Label")?.GetComponent<TextMeshPro>();
                if (lbl != null)
                {
                    lbl.text = "<b>JEMBATAN RUNTUH</b>\n<size=70%>Tahan Altar (Bergantian!)</size>";
                    EditorUtility.SetDirty(lbl);
                }
                var signTxt = bridge.transform.Find($"{bridge.name}_Sign/Text")?.GetComponent<TextMeshPro>();
                if (signTxt != null)
                {
                    signTxt.text = "<b>JEMBATAN RUNTUH</b>\n<size=72%>Tahan Altar bergantian!</size>";
                    EditorUtility.SetDirty(signTxt);
                }

                var deck = bridge.transform.Find($"{bridge.name}_Deck");
                Vector3 center = deck != null ? deck.position : bridge.transform.position;
                WireMirageBridgeAudio(bridge.transform, bridge, center);
                EditorUtility.SetDirty(bridge);
                count++;
            }
            return count;
        }

        private static void WireMirageBridgeAudio(Transform bridgeRoot, MirageRelayBridge bridge, Vector3 centerWorld)
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>("Assets/Resources/Audio/AudioLibrary.asset");
            var sfxGroup = lib != null ? lib.sfxWorldGroup : null;

            AudioSource EnsureSrc(string childName)
            {
                var existing = bridgeRoot.Find(childName);
                GameObject go;
                if (existing != null) go = existing.gameObject;
                else
                {
                    go = new GameObject(childName);
                    go.transform.SetParent(bridgeRoot, false);
                }
                go.transform.position = centerWorld;
                var src = go.GetComponent<AudioSource>();
                if (src == null) src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 8f;
                src.maxDistance = 42f;
                src.outputAudioMixerGroup = sfxGroup;
                return src;
            }

            var mainSrc = EnsureSrc("BridgeSFX_Main");
            var chunkSrc = EnsureSrc("BridgeSFX_Chunk");
            var asm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Bridge_Assemble.wav");
            var lck = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Bridge_ChunkLock.wav");
            var wrn = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Bridge_WarningCrack.wav");
            var dis = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Bridge_Disassemble.wav");
            bridge.ConfigureAudio(mainSrc, chunkSrc, asm, lck, wrn, dis, volume: 0.85f);
            EditorUtility.SetDirty(bridge);
        }

        private static Transform BuildSunAltar(Transform parent, string name, Vector3 pos, float fallbackY, Quaternion rot, Dictionary<string, Material> palette, out Renderer capRend)
        {
            if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(pos.x, pos.z, fallbackY, out float gy)) pos.y = gy;
            var go = InstantiateMechanic("Ch3_SunAltar_Switch", parent, name, pos, rot, palette, addBoxCollider: false);
            var cap = go.transform.Find("SunAltar_Cap");
            capRend = cap != null ? cap.GetComponentInChildren<Renderer>() : go.GetComponentInChildren<Renderer>();
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.22f, 0f);
            bc.size = new Vector3(2.8f, 0.44f, 2.8f);
            return go.transform;
        }

        private static void BuildSolidRestIsland(Transform parent, string name, Vector3 pos, Vector3 size, Dictionary<string, Material> palette)
        {
            var island = InstantiateMechanic("Ch3_Mirage_RestIsland", parent, name, pos, Quaternion.identity, palette, addBoxCollider: false);
            island.transform.localScale = new Vector3(size.x / 6.8f, 1.0f, size.z / 4.4f);
            var bc = island.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, -0.35f, 0f);
            bc.size = new Vector3(6.8f, 0.70f, 4.4f);
        }

        private static void BuildOasisFerryPair(
            Transform parent, string name, Vector3 southLip, Vector3 northLip, Vector3 midIslandPos, Dictionary<string, Material> palette)
        {
            var grp = new GameObject(name).transform;
            grp.SetParent(parent, false);
            float centerX = midIslandPos.x;

            // 1. Clean MidIsland (no SunAltars!) + grounded sandstone pedestal pillar reaching deep into oasis bed
            BuildSolidRestIsland(grp, $"{name}_MidIsland", midIslandPos, new Vector3(6.8f, 1.2f, 4.6f), palette);
            Material rockDark = palette.TryGetValue("Mat_Ch3_Terracotta", out var td) ? td : null;
            Material rockDeep = palette.TryGetValue("Mat_Ch3_TerracottaDark", out var tdd) ? tdd : rockDark;
            Material rockMid = palette.TryGetValue("Mat_Ch3_SandstoneMid", out var sm) ? sm : rockDark;
            Material rockLight = palette.TryGetValue("Mat_Ch3_SandstoneLight", out var sl) ? sl : null;
            Material railWood = palette.TryGetValue("Mat_Ch3_CedarWood", out var cw) ? cw : rockDeep;
            Material goldTrim = palette.TryGetValue("Mat_Ch3_ChevronGold", out var gt) ? gt : rockLight;
            Material puffMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayCanyonKit/Materials/Mat_Ch3_DustPuff.mat");

            // Deep support column under MidIsland extending all the way down to pure canyon abyss floor (Y=-68.0m)
            var pier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pier.name = $"{name}_MidIslandPier";
            pier.transform.SetParent(grp, false);
            pier.transform.position = new Vector3(centerX, -25.85f, midIslandPos.z);
            pier.transform.localScale = new Vector3(5.6f, 84.3f, 3.6f);
            if (rockDeep != null) pier.GetComponent<Renderer>().sharedMaterial = rockDeep;
            var pierCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pierCap.name = $"{name}_MidIslandCollar";
            pierCap.transform.SetParent(grp, false);
            pierCap.transform.position = new Vector3(centerX, midIslandPos.y - 1.10f, midIslandPos.z);
            pierCap.transform.localScale = new Vector3(6.3f, 0.9f, 4.2f);
            if (rockDark != null) pierCap.GetComponent<Renderer>().sharedMaterial = rockDark;

            // 2. Grounded twin wood/bronze guide rails anchored into south cliff lip, MidIsland, and north cliff lip
            Vector3 pSouthAnchor = new Vector3(centerX, southLip.y - 0.62f, southLip.z - 1.4f);
            Vector3 pMidAnchor = new Vector3(centerX, midIslandPos.y - 0.62f, midIslandPos.z);
            Vector3 pNorthAnchor = new Vector3(centerX, northLip.y - 0.62f, northLip.z + 1.4f);
            var railsRoot = new GameObject($"{name}_GuideRails").transform;
            railsRoot.SetParent(grp, false);

            void BuildRailSpan(string spanTag, Vector3 a, Vector3 b)
            {
                Vector3 dir = b - a;
                float len = dir.magnitude;
                Vector3 mid = (a + b) * 0.5f;
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                foreach (float side in new[] { -2.15f, 2.15f })
                {
                    var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rail.name = $"{spanTag}_{(side < 0 ? "L" : "R")}";
                    rail.transform.SetParent(railsRoot, false);
                    rail.transform.position = mid + Vector3.right * side;
                    rail.transform.rotation = rot;
                    rail.transform.localScale = new Vector3(0.26f, 0.28f, len);
                    if (railWood != null) rail.GetComponent<Renderer>().sharedMaterial = railWood;
                    Object.DestroyImmediate(rail.GetComponent<Collider>());

                    var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cap.name = $"{spanTag}_TopStrip_{(side < 0 ? "L" : "R")}";
                    cap.transform.SetParent(railsRoot, false);
                    cap.transform.position = mid + Vector3.right * side + Vector3.up * 0.16f;
                    cap.transform.rotation = rot;
                    cap.transform.localScale = new Vector3(0.14f, 0.06f, len);
                    if (goldTrim != null) cap.GetComponent<Renderer>().sharedMaterial = goldTrim;
                    Object.DestroyImmediate(cap.GetComponent<Collider>());
                }
                for (int i = 1; i <= 3; i++)
                {
                    Vector3 tp = Vector3.Lerp(a, b, i / 4f);
                    var tie = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tie.name = $"{spanTag}_Tie_{i}";
                    tie.transform.SetParent(railsRoot, false);
                    tie.transform.position = tp + Vector3.down * 0.14f;
                    tie.transform.rotation = rot;
                    tie.transform.localScale = new Vector3(4.9f, 0.18f, 0.34f);
                    if (rockDeep != null) tie.GetComponent<Renderer>().sharedMaterial = rockDeep;
                    Object.DestroyImmediate(tie.GetComponent<Collider>());
                }
            }
            BuildRailSpan("RailSouth", pSouthAnchor, pMidAnchor);
            BuildRailSpan("RailNorth", pMidAnchor, pNorthAnchor);

            // Grounded cliff bumper posts on south & north lips (visual clarity of rail start/end!)
            foreach (var (postTag, lip) in new[] { ("South", southLip), ("North", northLip) })
            {
                foreach (float side in new[] { -2.45f, 2.45f })
                {
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    post.name = $"RailPost_{postTag}_{(side < 0 ? "L" : "R")}";
                    post.transform.SetParent(railsRoot, false);
                    post.transform.position = new Vector3(centerX + side, lip.y + 0.18f, lip.z + (postTag == "South" ? -0.35f : 0.35f));
                    post.transform.localScale = new Vector3(0.46f, 0.72f, 0.46f);
                    if (railWood != null) post.GetComponent<Renderer>().sharedMaterial = railWood;
                    Object.DestroyImmediate(post.GetComponent<Collider>());
                }
            }

            // 3. Twin opposite-phase Sandstone Ferry Slabs (6.0 x 4.2m, zero clipping with cliffs or MidIsland!)
            var slideClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Ferry_Slide.wav");
            void BuildSingleFerry(string fName, Vector3 ptA, Vector3 ptB, float phase)
            {
                var fGo = new GameObject(fName);
                fGo.transform.SetParent(grp, false);
                fGo.transform.position = ptA;

                // Main walkable deck (top surface strictly at local Y = 0.00m!)
                var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
                deck.name = "DeckSlab";
                deck.transform.SetParent(fGo.transform, false);
                deck.transform.localPosition = new Vector3(0f, -0.26f, 0f);
                deck.transform.localScale = new Vector3(6.0f, 0.52f, 4.2f);
                if (rockLight != null) deck.GetComponent<Renderer>().sharedMaterial = rockLight;
                Object.DestroyImmediate(deck.GetComponent<Collider>());

                // Inner sandstone inlay panel
                var inlay = GameObject.CreatePrimitive(PrimitiveType.Cube);
                inlay.name = "DeckInlay";
                inlay.transform.SetParent(fGo.transform, false);
                inlay.transform.localPosition = new Vector3(0f, -0.02f, 0f);
                inlay.transform.localScale = new Vector3(5.0f, 0.08f, 3.2f);
                if (rockMid != null) inlay.GetComponent<Renderer>().sharedMaterial = rockMid;
                Object.DestroyImmediate(inlay.GetComponent<Collider>());

                // Subtle side rail edge bumpers + cedar/gold underside carriage runners hugging the guide rails
                foreach (float sx in new[] { -2.84f, 2.84f })
                {
                    var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    curb.name = $"Curb_{(sx < 0 ? "L" : "R")}";
                    curb.transform.SetParent(fGo.transform, false);
                    curb.transform.localPosition = new Vector3(sx, 0.07f, 0f);
                    curb.transform.localScale = new Vector3(0.32f, 0.14f, 3.9f);
                    if (goldTrim != null) curb.GetComponent<Renderer>().sharedMaterial = goldTrim;
                    Object.DestroyImmediate(curb.GetComponent<Collider>());
                }
                foreach (float sx in new[] { -2.15f, 2.15f })
                {
                    var runner = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    runner.name = $"RailRunner_{(sx < 0 ? "L" : "R")}";
                    runner.transform.SetParent(fGo.transform, false);
                    runner.transform.localPosition = new Vector3(sx, -0.56f, 0f);
                    runner.transform.localScale = new Vector3(0.56f, 0.30f, 3.4f);
                    if (railWood != null) runner.GetComponent<Renderer>().sharedMaterial = railWood;
                    Object.DestroyImmediate(runner.GetComponent<Collider>());
                }

                // Single clean deck BoxCollider matching exact top surface Y=0.00m
                var bc = fGo.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, -0.26f, 0f);
                bc.size = new Vector3(6.0f, 0.52f, 4.2f);

                var rb = fGo.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;

                // Slide dust emitter hugging guide rails
                var dustGo = new GameObject("SlideDust");
                dustGo.transform.SetParent(fGo.transform, false);
                dustGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                var dustPs = dustGo.GetComponent<ParticleSystem>();
                if (dustPs == null) dustPs = dustGo.AddComponent<ParticleSystem>();
                var dm = dustPs.main;
                dm.playOnAwake = false;
                dm.loop = true;
                dm.maxParticles = 40;
                dm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.78f);
                dm.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
                dm.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.68f);
                dm.startColor = new Color(0.84f, 0.62f, 0.38f, 0.70f);
                dm.simulationSpace = ParticleSystemSimulationSpace.World;
                var de = dustPs.emission;
                de.rateOverTime = 16f;
                var dsh = dustPs.shape;
                dsh.shapeType = ParticleSystemShapeType.Box;
                dsh.scale = new Vector3(4.8f, 0.15f, 3.0f);
                var dpr = dustPs.GetComponent<ParticleSystemRenderer>();
                if (puffMat != null) dpr.sharedMaterial = puffMat;
                dpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var src = EnsureObstacleSfxSource(fGo.transform, "FerrySFX", ptA, minDist: 6f, maxDist: 36f);
                var ferry = fGo.AddComponent<SandstoneFerrySlab>();
                ferry.Configure(ptA, ptB, cycle: 4.6f, dwell: 0.75f, phase: phase, col: bc, dust: dustPs, audioSrc: src, slide: slideClip, vol: 0.58f);
                EditorUtility.SetDirty(ferry);
            }

            BuildSingleFerry($"{name}_Ferry_A",
                new Vector3(centerX, southLip.y, southLip.z + 2.4f),       // Z=248.4 (0.3m from cliff lip 246.0)
                new Vector3(centerX, midIslandPos.y, midIslandPos.z - 4.7f), // Z=254.3 (0.3m from MidIsland edge 256.7)
                phase: 0.0f);
            BuildSingleFerry($"{name}_Ferry_B",
                new Vector3(centerX, midIslandPos.y, midIslandPos.z + 4.7f), // Z=263.7 (0.3m from MidIsland edge 261.3)
                new Vector3(centerX, northLip.y, northLip.z - 2.4f),       // Z=269.6 (0.3m from cliff lip 272.0)
                phase: 2.30f);

            // Overhead compact label matching Chapter 3 readability
            var lblGo = new GameObject($"{name}_Label");
            lblGo.transform.SetParent(grp, false);
            lblGo.transform.position = midIslandPos + Vector3.up * 3.35f;
            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = "<b>RAKIT BATU OASIS</b>\n<size=70%>Lompat ikuti gerak rel!</size>";
            tmp.fontSize = 3.7f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            var rt = lblGo.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(6.8f, 2.0f);

            // Grounded warning/intro signboard on south cliff edge
            Vector3 signPos = new Vector3(centerX - 4.4f, southLip.y, southLip.z - 2.6f);
            if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(signPos.x, signPos.z, southLip.y, out float sy))
                signPos.y = sy;
            CreateSignBoard(grp, $"{name}_Sign", signPos + Vector3.up * 2.1f, Quaternion.Euler(0f, 18f, 0f),
                "<b>RAKIT BATU OASIS</b>\n<size=72%>Tunggu & lompat berirama!</size>", palette, boardWidth: 4.5f, insetTarget: southLip - Vector3.forward * 2.6f);
        }

        private static void BuildShockwavePillarAtDist(
            Transform parent, string name, Vector3[] ctrl, float dist,
            float speed, float maxRadius, float cycle, float phase, bool addSign, Dictionary<string, Material> palette)
        {
            var f = Chapter3LaneSymmetry.SampleFrameAtDist(ctrl, dist).Grounded();
            BuildShockwavePillarAt(parent, name, f.Center, speed, maxRadius, cycle, phase, addSign, palette, f.Forward);
        }

        private static void BuildShockwavePillarAt(
            Transform parent, string name, Vector3 pos,
            float speed, float maxRadius, float cycle, float phase, bool addSign, Dictionary<string, Material> palette, Vector3? approachFwd = null)
        {
            if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(pos.x, pos.z, pos.y, out float gy)) pos.y = gy;
            Vector3 fwd = approachFwd.HasValue && approachFwd.Value.sqrMagnitude > 1e-4f
                ? new Vector3(approachFwd.Value.x, 0f, approachFwd.Value.z).normalized
                : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Quaternion yaw = Quaternion.LookRotation(fwd, Vector3.up);

            var grp = new GameObject(name);
            grp.transform.SetParent(parent, false);
            grp.transform.position = pos;

            var pillarGo = InstantiateMechanic("Ch3_ShockwavePillar_Desert", grp.transform, "PillarAssembly", pos, yaw, palette, addBoxCollider: false);
            var baseTf = pillarGo.transform.Find("ShockwavePillar_Base");
            if (baseTf != null)
            {
                var bc = baseTf.gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.9f, 0f);
                bc.size = new Vector3(2.6f, 1.8f, 2.6f);
            }
            var orb = pillarGo.transform.Find("ShockwavePillar_Orb");
            var orbRend = orb != null ? orb.GetComponentInChildren<Renderer>() : null;

            // Hollow flat shockwave ring mesh generated at Awake() in RuinShockwavePillar
            var ringGo = new GameObject("ShockwaveRing");
            ringGo.transform.SetParent(grp.transform, false);
            ringGo.AddComponent<MeshFilter>();
            var ringRend = ringGo.AddComponent<MeshRenderer>();
            if (palette.TryGetValue("Mat_Ch3_OasisCyan", out var baseTrans))
            {
                var ringMat = new Material(baseTrans) { name = $"{name}_RingMat" };
                if (ringMat.HasProperty("_BaseColor")) ringMat.SetColor("_BaseColor", new Color(0.99f, 0.72f, 0.20f, 0.90f));
                ringRend.sharedMaterial = ringMat;
            }
            ringGo.SetActive(false);

            var obs = grp.AddComponent<RuinShockwavePillar>();
            obs.Configure(orb.transform, orbRend, ringGo.transform, ringRend, speed, maxRadius, cycle, phase, telegraph: 0.85f);
            WireShockwaveVfxAndAudio(grp.transform, obs, ringRend, maxRadius);

            if (addSign)
            {
                Vector3 signPos = pos - right * 4.4f - fwd * 5.8f + Vector3.up * 2.1f;
                if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(signPos.x, signPos.z, pos.y, out float sy))
                    signPos.y = sy + 2.1f;
                CreateSignBoard(grp.transform, $"{name}_Sign", signPos, yaw * Quaternion.Euler(0f, 22f, 0f),
                    "<b>GELOMBANG PASIR</b>\n<size=72%>Lompat saat cincin lewat!</size>", palette, boardWidth: 4.2f, insetTarget: pos - fwd * 5.8f);
            }
        }

        private static Material EnsureShockWindRingMaterial()
        {
            string matPath = "Assets/TearawayCanyonKit/Materials/Mat_Ch3_ShockWindRing.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); }
            else if (sh != null) mat.shader = sh;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TearawayCanyonKit/Textures/Tex_Ch3_WindRingStreak.png");
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided swirling wind wall!
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.94f, 0.78f, 0.62f, 0.92f));
            mat.color = new Color(0.94f, 0.78f, 0.62f, 0.92f);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 12;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static AudioSource EnsureObstacleSfxSource(Transform parent, string name, Vector3 worldPos, float minDist = 8f, float maxDist = 42f)
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>("Assets/Resources/Audio/AudioLibrary.asset");
            var sfxGroup = lib != null ? lib.sfxWorldGroup : null;
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.outputAudioMixerGroup = sfxGroup;
            return src;
        }

        private static void WireShockwaveVfxAndAudio(Transform pillarRoot, RuinShockwavePillar obs, Renderer ringRend, float maxRadius)
        {
            var windMat = EnsureShockWindRingMaterial();
            var windTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TearawayCanyonKit/Textures/Tex_Ch3_WindRingStreak.png");
            var puffMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TearawayCanyonKit/Materials/Mat_Ch3_DustPuff.mat");

            if (ringRend != null)
            {
                ringRend.sharedMaterial = windMat;
                ringRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // 1. RingDustBurst: billowing brown puffs hugging the expanding circumference
            var oldDust = pillarRoot.Find("RingDustBurst");
            GameObject dGo = oldDust != null ? oldDust.gameObject : new GameObject("RingDustBurst");
            dGo.transform.SetParent(pillarRoot, false);
            dGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            var dustPs = dGo.GetComponent<ParticleSystem>();
            if (dustPs == null) dustPs = dGo.AddComponent<ParticleSystem>();
            var dm = dustPs.main;
            dm.playOnAwake = false;
            dm.loop = true;
            dm.maxParticles = 96;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.72f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.75f, 1.55f);
            dm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            dm.startColor = new Color(0.62f, 0.40f, 0.23f, 0.72f);
            dm.simulationSpace = ParticleSystemSimulationSpace.World;
            var de = dustPs.emission;
            de.rateOverTime = 56f;
            var dsh = dustPs.shape;
            dsh.shapeType = ParticleSystemShapeType.Circle;
            dsh.radius = 1.6f;
            dsh.rotation = new Vector3(90f, 0f, 0f);
            var dpr = dustPs.GetComponent<ParticleSystemRenderer>();
            if (puffMat != null) dpr.sharedMaterial = puffMat;
            dpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 2. RingWindStreaks: fast stretched dark-sand ribbons whipping outward
            var oldStr = pillarRoot.Find("RingWindStreaks");
            GameObject sGo = oldStr != null ? oldStr.gameObject : new GameObject("RingWindStreaks");
            sGo.transform.SetParent(pillarRoot, false);
            sGo.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            var strPs = sGo.GetComponent<ParticleSystem>();
            if (strPs == null) strPs = sGo.AddComponent<ParticleSystem>();
            var sm = strPs.main;
            sm.playOnAwake = false;
            sm.loop = true;
            sm.maxParticles = 48;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(4.2f, 6.8f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
            sm.startColor = new Color(0.49f, 0.30f, 0.16f, 0.62f);
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            var se = strPs.emission;
            se.rateOverTime = 38f;
            var ssh = strPs.shape;
            ssh.shapeType = ParticleSystemShapeType.Circle;
            ssh.radius = 1.5f;
            ssh.rotation = new Vector3(90f, 0f, 0f);
            var spr = strPs.GetComponent<ParticleSystemRenderer>();
            spr.renderMode = ParticleSystemRenderMode.Stretch;
            spr.velocityScale = 0.25f;
            spr.lengthScale = 4.2f;
            if (puffMat != null) spr.sharedMaterial = puffMat;
            spr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 3. TelegraphSwirl: brown sand sucked inward toward orb before blast!
            var oldTel = pillarRoot.Find("TelegraphSwirl");
            GameObject tGo = oldTel != null ? oldTel.gameObject : new GameObject("TelegraphSwirl");
            tGo.transform.SetParent(pillarRoot, false);
            tGo.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            var telPs = tGo.GetComponent<ParticleSystem>();
            if (telPs == null) telPs = tGo.AddComponent<ParticleSystem>();
            var tm = telPs.main;
            tm.playOnAwake = false;
            tm.loop = true;
            tm.maxParticles = 36;
            tm.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.60f);
            tm.startSpeed = -4.2f;
            tm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
            tm.startColor = new Color(0.68f, 0.44f, 0.24f, 0.75f);
            var te = telPs.emission;
            te.rateOverTime = 32f;
            var tsh = telPs.shape;
            tsh.shapeType = ParticleSystemShapeType.Sphere;
            tsh.radius = 2.6f;
            var tpr = telPs.GetComponent<ParticleSystemRenderer>();
            if (puffMat != null) tpr.sharedMaterial = puffMat;
            tpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 4. HitDustBurst: punchy puff when player gets flung!
            var oldHit = pillarRoot.Find("HitDustBurst");
            GameObject hGo = oldHit != null ? oldHit.gameObject : new GameObject("HitDustBurst");
            hGo.transform.SetParent(pillarRoot, false);
            var hitPs = hGo.GetComponent<ParticleSystem>();
            if (hitPs == null) hitPs = hGo.AddComponent<ParticleSystem>();
            var hm = hitPs.main;
            hm.playOnAwake = false;
            hm.loop = false;
            hm.maxParticles = 28;
            hm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            hm.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            hm.startSize = new ParticleSystem.MinMaxCurve(0.48f, 1.05f);
            hm.startColor = new Color(0.72f, 0.46f, 0.24f, 0.88f);
            hm.simulationSpace = ParticleSystemSimulationSpace.World;
            var he = hitPs.emission;
            he.enabled = false;
            var hsh = hitPs.shape;
            hsh.shapeType = ParticleSystemShapeType.Sphere;
            hsh.radius = 0.35f;
            var hpr = hitPs.GetComponent<ParticleSystemRenderer>();
            if (puffMat != null) hpr.sharedMaterial = puffMat;
            hpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            obs.ConfigureVfx(dustPs, strPs, telPs, hitPs, windTex);
            var src = EnsureObstacleSfxSource(pillarRoot, "ShockwaveSFX", pillarRoot.position + Vector3.up * 1.4f, minDist: 8f, maxDist: 44f);
            var charge = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Shockwave_Charge.wav");
            var whoosh = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Shockwave_Whoosh.wav");
            var hit = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Chapter3/SFX_Ch3_Shockwave_Hit.wav");
            obs.ConfigureAudio(src, charge, whoosh, hit, volume: 0.88f);
            EditorUtility.SetDirty(obs);
        }

        public static (int shockCount, int qsCount) WireAllShockwavesAndQuicksandsInActiveScene()
        {
            // Ensure texture & audio importers are cleanly configured
            var texImp = AssetImporter.GetAtPath("Assets/TearawayCanyonKit/Textures/Tex_Ch3_WindRingStreak.png") as TextureImporter;
            if (texImp != null)
            {
                texImp.textureType = TextureImporterType.Default;
                texImp.alphaIsTransparency = true;
                texImp.wrapMode = TextureWrapMode.Clamp;
                texImp.mipmapEnabled = true;
                texImp.SaveAndReimport();
            }

            foreach (var wavName in new[]
            {
                "SFX_Ch3_Shockwave_Charge.wav", "SFX_Ch3_Shockwave_Whoosh.wav", "SFX_Ch3_Shockwave_Hit.wav",
                "SFX_Ch3_Quicksand_Crumble.wav", "SFX_Ch3_Quicksand_Reform.wav",
                "SFX_Ch3_Ferry_Slide.wav"
            })
            {
                var ai = AssetImporter.GetAtPath($"Assets/Audio/SFX/Chapter3/{wavName}") as AudioImporter;
                if (ai != null)
                {
                    ai.forceToMono = true;
                    var s = ai.defaultSampleSettings;
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.85f;
                    ai.defaultSampleSettings = s;
                    ai.SaveAndReimport();
                }
            }

            int shockCount = 0;
            foreach (var obs in Object.FindObjectsByType<RuinShockwavePillar>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(obs);
                so.FindProperty("knockbackSpeed").floatValue = 12.5f;
                so.FindProperty("knockbackHop").floatValue = 6.2f;
                so.FindProperty("knockbackLockDuration").floatValue = 0.42f;
                so.FindProperty("ringSpinSpeed").floatValue = 260f;
                so.FindProperty("ringThickness").floatValue = 0.72f;
                so.FindProperty("ringHeight").floatValue = 1.15f;
                float maxR = so.FindProperty("maxRadius").floatValue;
                so.ApplyModifiedPropertiesWithoutUndo();

                var ringRend = obs.transform.Find("ShockwaveRing")?.GetComponent<Renderer>();
                WireShockwaveVfxAndAudio(obs.transform, obs, ringRend, maxR);
                shockCount++;
            }

            int qsCount = 0;
            foreach (var qs in Object.FindObjectsByType<QuicksandSinkSlab>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(qs);
                so.FindProperty("meltDurationNormal").floatValue = 1.20f;
                so.FindProperty("releaseDelay").floatValue = 0.45f;
                so.FindProperty("respawnDelay").floatValue = 2.60f;
                so.FindProperty("reformDuration").floatValue = 1.15f;
                so.FindProperty("sinkDropDepth").floatValue = 0.58f;
                so.FindProperty("smallMultiplier").floatValue = 0.35f;
                so.FindProperty("normalMultiplier").floatValue = 1.0f;
                so.FindProperty("largeMultiplier").floatValue = 2.0f;
                so.ApplyModifiedPropertiesWithoutUndo();

                float estSize = qs.transform.localScale.x * 5.0f;
                WireQuicksandVfxAndAudio(qs.transform, qs, estSize);
                qsCount++;
            }

            return (shockCount, qsCount);
        }

        // =========================================================================
        // KEPT CH3 HELPERS: 4 WIND (Adv 2), 8 GAP GEYSERS (Adv 3), TWIN VICTORY SEALS
        // =========================================================================

        private static void BuildWindEmitterZone(Transform parent, string name, Vector3[] ctrl, float dist, float sideSign, float pushSpeed, float phase, float width, float length, Dictionary<string, Material> palette)
        {
            var f = Chapter3LaneSymmetry.SampleFrameAtDist(ctrl, dist).Grounded();
            float targetLat = sideSign * (width * 0.62f);
            Vector3 emitterPos = f.Offset(targetLat, 0f, 0f);
            bool grounded = false;
            for (float frac = 1.0f; frac >= 0.45f; frac -= 0.11f)
            {
                Vector3 candidate = f.Offset(targetLat * frac, 0f, 0f);
                if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(candidate.x, candidate.z, f.Center.y, out float gy))
                {
                    emitterPos = new Vector3(candidate.x, gy, candidate.z);
                    grounded = true;
                    break;
                }
            }
            Vector3 blowDir = -f.Right * sideSign;
            Quaternion emitterRot = Quaternion.LookRotation(blowDir, Vector3.up);

            var tower = InstantiateProp("Ch3_SandWindEmitter", parent, $"{name}_Tower", emitterPos, emitterRot, palette, addBoxCollider: true);

            if (!grounded || !Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(emitterPos.x + sideSign * f.Right.x * 1.1f, emitterPos.z + sideSign * f.Right.z * 1.1f, emitterPos.y, out _))
            {
                InstantiateMechanic("Ch3_WindTower_SupportPillar", tower.transform, $"{name}_SupportPillar", emitterPos, emitterRot, palette, addBoxCollider: false);
            }

            var zone = new GameObject(name);
            zone.transform.SetParent(parent, false);
            zone.transform.position = f.Center + Vector3.up * 2.0f;
            zone.transform.rotation = f.YawRot;
            var bc = zone.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(width, 4.5f, length);

            var wind = zone.AddComponent<PeriodicWindZoneObstacle>();
            wind.LocalWindDirection = (sideSign < 0f) ? Vector3.right : Vector3.left;
            wind.WindPushSpeed = pushSpeed;
            wind.PhaseOffset = phase;
            wind.AlwaysActive = false;

            var psGo = new GameObject("WindParticles");
            psGo.transform.SetParent(zone.transform, false);
            psGo.transform.localPosition = Vector3.zero;
            var ps = psGo.AddComponent<ParticleSystem>();
            // WindFloorStripe removed per user request ("kotakan angin dihilangkan"); wind tower + particles show gust direction.
            wind.ConfigureVisuals(ps, null, null);

            var rotor = tower.transform.Find("WindTurbine_Rotor");
            if (rotor != null)
            {
                var so = new SerializedObject(wind);
                var arr = so.FindProperty("sideFanRotors");
                if (arr != null)
                {
                    arr.arraySize = 1;
                    arr.GetArrayElementAtIndex(0).objectReferenceValue = rotor;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void BuildGeyserPad(Transform parent, string name, Vector3 pos, float bounceVel, float forwardBoost, Dictionary<string, Material> palette, Vector3? aimTarget = null)
        {
            if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(pos.x, pos.z, pos.y, out float gy))
                pos.y = gy;
            if (!Chapter3LaneSymmetry.IsFootprintGrounded(pos, Quaternion.identity, 1.5f, 1.5f, pos.y, 1.2f))
            {
                Vector3 backDir = Vector3.back;
                if (aimTarget.HasValue)
                {
                    Vector3 d = pos - aimTarget.Value; d.y = 0f;
                    if (d.sqrMagnitude > 0.01f) backDir = d.normalized;
                }
                if (Chapter3LaneSymmetry.TryFindSafeInsetPosition(pos, pos + backDir * 2.5f, Quaternion.identity, 1.5f, 1.5f, pos.y, out Vector3 safePos, maxShift: 2.0f, step: 0.25f, maxDy: 1.2f))
                    pos = safePos;
            }
            Quaternion rot = Quaternion.identity;
            if (aimTarget.HasValue)
            {
                Vector3 d = aimTarget.Value - pos;
                d.y = 0f;
                if (d.sqrMagnitude > 0.01f) rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            }
            var go = InstantiateProp("Ch3_ThermalSandGeyser_Pad", parent, name, pos, rot, palette, addBoxCollider: false);
            var cap = go.transform.Find("GeyserPad_Cap");
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(3.4f, 1.2f, 3.4f);
            var bp = go.AddComponent<BouncyPadObstacle>();
            bp.NormalBounceVelocity = bounceVel;
            bp.SlamSuperBounceVelocity = bounceVel + 3.2f;
            bp.ForwardBoost = forwardBoost;
            if (cap != null) bp.SetVisual(cap);
        }

        private static void BuildTwinVictorySeals(Transform parent, string name, Vector3 centerPos, Dictionary<string, Material> palette)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            var p1 = CreatePlate(group.transform, "VictorySeal_Poly", centerPos + new Vector3(-3.0f, 0.02f, 0f), "●", palette["Mat_Ch3_OasisCyan"], palette);
            var p2 = CreatePlate(group.transform, "VictorySeal_Olly", centerPos + new Vector3( 3.0f, 0.02f, 0f), "■", palette["Mat_Ch3_ChevronGold"], palette);
            var sign = CreateSignBoard(group.transform, "VictorySeal_Sign", centerPos + new Vector3(-7.0f, 2.2f, 1.8f), Quaternion.Euler(0f, 22f, 0f),
                "<b>SEGEL PUNCAK (2/2)</b>\n<size=64%>Berdiri di ● & ■ untuk\nmunculkan Potongan Kertas!</size>", palette, boardWidth: 5.2f, insetTarget: centerPos + new Vector3(0f, 0f, 1.8f));

            var frag = GameObject.Find("PaperFragment_Ch3")?.GetComponent<ChapterPaperFragmentPickup>();
            var dummyTarget = new GameObject("VictorySeals_TriggerAnchor").transform;
            dummyTarget.SetParent(group.transform, false);
            dummyTarget.position = centerPos;

            var puzzle = group.AddComponent<SimpleSymbolPlatePuzzle>();
            puzzle.Configure(true, dummyTarget, centerPos + Vector3.up * 0.01f, Vector3.zero, sign,
                new List<SimpleSymbolPlatePuzzle.PlateSlot> { p1, p2 }, radius: 1.65f, enableColOnSolve: false);

            if (frag != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(puzzle.OnSolved, frag.RevealFragment);
            }
        }

        private static SimpleSymbolPlatePuzzle.PlateSlot CreatePlate(Transform parent, string name, Vector3 pos, string symbol, Material glowMat, Dictionary<string, Material> palette)
        {
            var root = InstantiateMechanic("Ch3_VictorySeal_Plate", parent, name, pos, Quaternion.identity, palette, addBoxCollider: false);
            var cap = root.transform.Find("VictorySeal_Cap");
            var rend = cap != null ? cap.GetComponentInChildren<Renderer>() : root.GetComponentInChildren<Renderer>();
            if (glowMat != null && rend != null)
            {
                var instMat = new Material(glowMat) { name = glowMat.name + "_PlateInstance" };
                rend.sharedMaterial = instMat;
            }
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.19f, 0f);
            bc.size = new Vector3(2.55f, 0.38f, 2.55f);

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(cap != null ? cap : root.transform, false);
            iconGo.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            iconGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var tmp = iconGo.AddComponent<TextMeshPro>();
            tmp.text = symbol;
            tmp.fontSize = 9f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.black;

            return new SimpleSymbolPlatePuzzle.PlateSlot
            {
                plateRoot = root.transform,
                plateGlowRenderer = rend,
                visualCap = cap != null ? cap : root.transform,
                symbolLabel = symbol,
                capRestLocalY = cap != null ? cap.localPosition.y : 0.22f
            };
        }

        private static TextMeshPro CreateSignBoard(Transform parent, string name, Vector3 pos, Quaternion rot, string text, Dictionary<string, Material> palette, float boardWidth = 5.4f, Vector3? insetTarget = null)
        {
            float fallbackY = pos.y - 2.1f;
            float groundY = fallbackY;
            if (Chapter3LaneSymmetry.TrySnapTerrainOnlyFloorY(pos.x, pos.z, fallbackY, out float hitY))
                groundY = hitY;
            Vector3 groundedPos = new Vector3(pos.x, groundY, pos.z);

            float halfW = boardWidth * 0.50f;
            if (!Chapter3LaneSymmetry.IsFootprintGrounded(groundedPos, rot, halfW, 0.65f, groundY, 1.1f))
            {
                Vector3 inward = insetTarget.HasValue
                    ? new Vector3(insetTarget.Value.x, groundY, insetTarget.Value.z)
                    : new Vector3(groundedPos.x > 0f ? groundedPos.x - 4.0f : groundedPos.x + 4.0f, groundY, groundedPos.z);
                if (Chapter3LaneSymmetry.TryFindSafeInsetPosition(groundedPos, inward, rot, halfW, 0.65f, groundY, out Vector3 safePos, maxShift: 4.5f, step: 0.35f, maxDy: 1.1f))
                    groundedPos = safePos;
            }

            var root = InstantiateMechanic("Ch3_DesertSignBoard", parent, name, groundedPos, rot, palette, addBoxCollider: false);
            root.transform.localScale = new Vector3(boardWidth / 4.6f, 1.0f, 1.0f);

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(root.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 2.10f, -0.14f);
            var tmp = txtGo.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = boardWidth < 4.5f ? 3.5f : 3.9f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            var rt = txtGo.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(4.2f, 1.5f);
            return tmp;
        }

        public static GameObject InstantiateMechanic(string fbxName, Transform parent, string objName, Vector3 pos, Quaternion rot, Dictionary<string, Material> palette, bool addBoxCollider)
        {
            return InstantiateFbxFromDir(MechFbxDir, fbxName, parent, objName, pos, rot, palette, addBoxCollider);
        }

        public static GameObject InstantiateProp(string fbxName, Transform parent, string objName, Vector3 pos, Quaternion rot, Dictionary<string, Material> palette, bool addBoxCollider)
        {
            return InstantiateFbxFromDir(PropFbxDir, fbxName, parent, objName, pos, rot, palette, addBoxCollider);
        }

        public static GameObject InstantiateLivingProp(string fbxName, Transform parent, string objName, Vector3 pos, Quaternion rot, Dictionary<string, Material> palette, bool addBoxCollider)
        {
            return InstantiateFbxFromDir(LivingPropsFbxDir, fbxName, parent, objName, pos, rot, palette, addBoxCollider);
        }

        private static GameObject InstantiateFbxFromDir(string dir, string fbxName, Transform parent, string objName, Vector3 pos, Quaternion rot, Dictionary<string, Material> palette, bool addBoxCollider)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{fbxName}.fbx");
            GameObject go;
            if (fbx != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.name = objName;
            }
            else
            {
                Debug.LogWarning($"[Chapter3CanyonObstaclesTool] Missing FBX: {dir}/{fbxName}.fbx");
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = objName;
            }
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.transform.parent != null && mf.transform.parent != go.transform && mf.transform.parent.GetComponent<MeshFilter>() == null)
                {
                    if (Mathf.Abs(Mathf.DeltaAngle(270f, mf.transform.localEulerAngles.x)) < 5f)
                    {
                        mf.transform.localPosition = Vector3.zero;
                        mf.transform.localRotation = Quaternion.identity;
                    }
                }
            }
            Chapter3CanyonAtmosphereBuilder.RemapMaterials(go, palette);
            if (addBoxCollider && go.GetComponentInChildren<Collider>() == null)
            {
                var r = go.GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = go.transform.InverseTransformPoint(r.bounds.center);
                    bc.size = r.bounds.size;
                }
            }
            return go;
        }

        private static Transform CreatePod(Transform root, string podName)
        {
            var t = new GameObject(podName).transform;
            t.SetParent(root, false);
            return t;
        }

        private static Transform ResetZoneRoot(string zoneName)
        {
            var old = GameObject.Find(zoneName);
            if (old != null) Object.DestroyImmediate(old);
            return new GameObject(zoneName).transform;
        }

        private static void MarkDirty()
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (sc.IsValid()) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc); }
        }
    }
}
#endif
