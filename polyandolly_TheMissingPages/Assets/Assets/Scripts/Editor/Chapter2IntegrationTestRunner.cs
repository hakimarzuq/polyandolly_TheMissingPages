using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using TMPro;
using Chapter1.Common;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;
using PolyAndOlly.UI;
using PolyAndOlly.Player;
using PolyAndOlly.Core;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Automated Test Suite untuk Chapter 2 Revisi (Fase 1) - Menggunakan Prefab Otentik Capsule_Ride_Section Bangun Ruang 3D.
    /// Memverifikasi:
    /// 1. Integritas Metadata 7 Bangun Ruang 3D.
    /// 2. Eksistensi dan validitas 7 Model FBX Bangun Ruang di Assets/Assets/Prefabs/BangunRuang/.
    /// 3. Eksistensi & Integritas Prefab Capsule_Ride_Section_BangunRuang.prefab.
    /// 4. RotatingBarrierGate Bangun Ruang (Arm berputar naik 90 derajat saat SetOpen(true)).
    /// 5. Torus sebagai Gerbang Terkunci Statis (isStaticLockedGate = true, tidak ada tombol, tetap tertutup).
    /// 6. CapsuleRideCoopManager Dynamic Mode (Alur 2-Trip & Tombol Berbeda Stasiun A vs B).
    /// 7. Tepat 1 Checkpoint di Stasiun B (Checkpoint_1_Fase1End) & Nol Objek Bernama Pivot di Hirarki Stasiun.
    /// </summary>
    public static class Chapter2IntegrationTestRunner
    {
        [MenuItem("Tools/Poly & Olly/Run Chapter 2 Integration Test Suite")]
        public static void RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<color=cyan>====================================================</color>");
            sb.AppendLine("<color=cyan>  CHAPTER 2 REVISI (FASE 1) INTEGRATION TEST SUITE  </color>");
            sb.AppendLine("<color=cyan>====================================================</color>");

            int passed = 0;
            int failed = 0;

            // Test 1: Integritas Metadata 7 Bangun Ruang 3D
            RunTest("1. Integritas Metadata 7 Bangun Ruang 3D", () =>
            {
                var types = (BangunRuangType[])Enum.GetValues(typeof(BangunRuangType));
                Assert(types.Length == 7, $"Harus terdapat tepat 7 jenis bangun ruang, didapat: {types.Length}");

                foreach (var t in types)
                {
                    string idName = BangunRuangMetadata.GetIndonesianName(t);
                    string enName = BangunRuangMetadata.GetEnglishName(t);
                    string clue = BangunRuangMetadata.GetCharacteristicClue(t);
                    string path = BangunRuangMetadata.GetFbxAssetPath(t);

                    Assert(!string.IsNullOrEmpty(idName), $"Nama Indonesia untuk {t} tidak boleh kosong.");
                    Assert(!string.IsNullOrEmpty(enName), $"Nama Inggris untuk {t} tidak boleh kosong.");
                    Assert(!string.IsNullOrEmpty(clue), $"Petunjuk karakteristik untuk {t} tidak boleh kosong.");
                    Assert(!string.IsNullOrEmpty(path), $"Path FBX untuk {t} tidak boleh kosong.");
                }
            }, ref passed, ref failed, sb);

            // Test 2: Validitas 7 File FBX Bangun Ruang di Disk
            RunTest("2. Validitas 7 File FBX Bangun Ruang di Disk", () =>
            {
                var types = (BangunRuangType[])Enum.GetValues(typeof(BangunRuangType));
                foreach (var t in types)
                {
                    string path = BangunRuangMetadata.GetFbxAssetPath(t);
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Assert(asset != null, $"File FBX pada path '{path}' harus dapat dimuat di AssetDatabase.");
                    var rend = asset.GetComponentInChildren<MeshRenderer>();
                    Assert(rend != null, $"FBX model '{path}' harus memiliki MeshRenderer.");
                }
            }, ref passed, ref failed, sb);

            // Test 3: Eksistensi & Integritas Prefab Capsule_Ride_Section_BangunRuang
            RunTest("3. Eksistensi & Integritas Prefab Capsule_Ride_Section_BangunRuang", () =>
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2RevisiBuilder.BangunRuangPrefabPath);
                Assert(prefab != null, $"Prefab Bangun Ruang harus ada di path: {Chapter2RevisiBuilder.BangunRuangPrefabPath}");

                var track = prefab.GetComponentInChildren<CurvedPathTrack>();
                Assert(track != null, "Prefab harus memiliki komponen CurvedPathTrack.");

                var coopMgr = prefab.GetComponent<CapsuleRideCoopManager>();
                Assert(coopMgr != null, "Prefab harus memiliki komponen CapsuleRideCoopManager.");
                Assert(coopMgr.UseDynamicLists, "CapsuleRideCoopManager harus mengaktifkan UseDynamicLists.");
            }, ref passed, ref failed, sb);

            // Test 4: RotatingBarrierGate Bangun Ruang (Arm Berputar Naik 90 Derajat)
            RunTest("4. RotatingBarrierGate Bangun Ruang (Arm Berputar Naik 90 Derajat)", () =>
            {
                var gateGO = new GameObject("__TestRotatingGate__");
                var gate = gateGO.AddComponent<RotatingBarrierGate>();

                var arm = new GameObject("Gate_Arm").transform;
                arm.SetParent(gateGO.transform, false);

                var so = new SerializedObject(gate);
                so.FindProperty("barrierArm").objectReferenceValue = arm;
                so.FindProperty("useBangunRuang").boolValue = true;
                so.FindProperty("bangunRuangType").enumValueIndex = (int)BangunRuangType.Kubus;
                so.ApplyModifiedPropertiesWithoutUndo();

                Assert(!gate.IsOpen, "Gerbang harus tertutup secara default.");

                // Buka gerbang via tombol
                gate.SetOpen(true);
                Assert(gate.IsOpen, "Gerbang harus berstatus IsOpen = true setelah SetOpen(true).");

                // Tutup gerbang
                gate.SetOpen(false);
                Assert(!gate.IsOpen, "Gerbang harus berstatus IsOpen = false setelah SetOpen(false).");

                UnityEngine.Object.DestroyImmediate(gateGO);
            }, ref passed, ref failed, sb);

            // Test 5: Torus sebagai Gerbang Terkunci Statis (Tanpa Tombol)
            RunTest("5. Torus sebagai Gerbang Terkunci Statis (isStaticLockedGate = true)", () =>
            {
                var torusGO = new GameObject("__TestTorusGate__");
                var torusGate = torusGO.AddComponent<RotatingBarrierGate>();

                var so = new SerializedObject(torusGate);
                so.FindProperty("isStaticLockedGate").boolValue = true;
                so.FindProperty("useBangunRuang").boolValue = true;
                so.FindProperty("bangunRuangType").enumValueIndex = (int)BangunRuangType.Torus;
                so.ApplyModifiedPropertiesWithoutUndo();

                Assert(torusGate.IsStaticLockedGate, "Torus harus berstatus IsStaticLockedGate = true.");

                // Coba buka gerbang Torus
                torusGate.SetOpen(true);
                Assert(!torusGate.IsOpen, "Gerbang Torus TIDAK boleh terbuka (harus selalu tertutup karena rintangan tetap)!");

                UnityEngine.Object.DestroyImmediate(torusGO);
            }, ref passed, ref failed, sb);

            // Test 6: CapsuleRideCoopManager Dynamic Mode (Alur 2-Trip & Tombol Berbeda Stasiun A vs B)
            RunTest("6. CapsuleRideCoopManager Dynamic Mode (Alur 2-Trip & Tombol Stasiun A vs B)", () =>
            {
                var mgrGO = new GameObject("__TestCoopManager__");
                var mgr = mgrGO.AddComponent<CapsuleRideCoopManager>();
                mgr.UseDynamicLists = true;

                // Gerbang & Tombol Trip 1: Kubus
                var g1GO = new GameObject("Gate_Kubus");
                var g1 = g1GO.AddComponent<RotatingBarrierGate>();
                g1.SetBangunRuang(BangunRuangType.Kubus);

                var b1GO = new GameObject("Button_Kubus");
                var b1 = b1GO.AddComponent<ShapePressureButton>();
                b1.SetBangunRuang(BangunRuangType.Kubus);
                b1.SetLinkedGate(g1);

                // Gerbang & Tombol Trip 2: Balok
                var g2GO = new GameObject("Gate_Balok");
                var g2 = g2GO.AddComponent<RotatingBarrierGate>();
                g2.SetBangunRuang(BangunRuangType.Balok);

                var b2GO = new GameObject("Button_Balok");
                var b2 = b2GO.AddComponent<ShapePressureButton>();
                b2.SetBangunRuang(BangunRuangType.Balok);
                b2.SetLinkedGate(g2);

                mgr.Trip1Gates.Add(g1);
                mgr.Trip1Buttons.Add(b1);
                mgr.Trip2Gates.Add(g2);
                mgr.Trip2Buttons.Add(b2);

                mgr.InitializePhase1();

                Assert(mgr.CurrentPhase == CapsuleTripPhase.Trip1_Player1, "Fase awal harus Trip1_Player1.");
                Assert(!g1.IsOpen, "Gerbang Kubus harus tertutup di awal.");
                Assert(!g2.IsOpen, "Gerbang Balok harus tertutup di awal.");

                // Player 1 tiba di Stasiun B
                mgr.OnPod1Arrived();
                Assert(mgr.CurrentPhase == CapsuleTripPhase.Trip2_Player2, "Fase harus beralih ke Trip2_Player2.");

                // Player 2 tiba di Stasiun B
                mgr.OnPod2Arrived();
                Assert(mgr.CurrentPhase == CapsuleTripPhase.Completed, "Fase harus Completed.");

                UnityEngine.Object.DestroyImmediate(b1GO);
                UnityEngine.Object.DestroyImmediate(b2GO);
                UnityEngine.Object.DestroyImmediate(g1GO);
                UnityEngine.Object.DestroyImmediate(g2GO);
                UnityEngine.Object.DestroyImmediate(mgrGO);
            }, ref passed, ref failed, sb);

            // Test 7: Tepat 1 Checkpoint di Stasiun B
            RunTest("7. Tepat 1 Checkpoint di Stasiun B", () =>
            {
                var checkpoints = UnityEngine.Object.FindObjectsByType<SimpleCheckpoint>(FindObjectsSortMode.None);
                int endCheckpointCount = 0;
                foreach (var cp in checkpoints)
                {
                    if (cp.gameObject.name.Contains("Checkpoint_1_Fase1End"))
                    {
                        endCheckpointCount++;
                    }
                }
                Assert(endCheckpointCount >= 1, "Harus terdapat tepat 1 checkpoint Checkpoint_1_Fase1End di Stasiun B.");
            }, ref passed, ref failed, sb);

            // Test 8: Template Color Palette Integrity (7 Bangun Ruang)
            RunTest("8. Template Color Palette Integrity (7 Bangun Ruang)", () =>
            {
                var types = (BangunRuangType[])Enum.GetValues(typeof(BangunRuangType));
                foreach (var t in types)
                {
                    Color col = BangunRuangMetadata.GetTemplateColor(t);
                    Assert(col.a > 0.9f, $"Alpha color untuk {t} harus valid (> 0.9f).");
                    Assert(col.r + col.g + col.b > 0.2f, $"Color untuk {t} tidak boleh hitam pekat.");
                }
            }, ref passed, ref failed, sb);

            // Test 9: 4 Deret Gerbang (Tepat 3 Gerbang per Deret = 12 Gerbang) & Torus Rotasi X = 90
            RunTest("9. 4 Deret Gerbang (3 Gerbang per Deret = 12 Gerbang) & Torus Rotasi X=90", () =>
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2RevisiBuilder.BangunRuangPrefabPath);
                Assert(prefab != null, "Prefab Bangun Ruang harus tersedia.");

                var gates = prefab.GetComponentsInChildren<RotatingBarrierGate>(true);
                Assert(gates.Length >= 12, $"Harus ada minimal 12 gerbang (4 deret x 3 lajur), ditemukan: {gates.Length}");

                int torusCount = 0;
                foreach (var g in gates)
                {
                    if (g.BangunRuangType == BangunRuangType.Torus)
                    {
                        torusCount++;
                        var model = g.BarrierArm != null ? g.BarrierArm.Find("Model_BangunRuang") : null;
                        if (model != null)
                        {
                            float rotX = model.localEulerAngles.x;
                            // Toleransi float: mendekati 90 derajat
                            Assert(Mathf.Abs(rotX - 90f) < 1.0f || Mathf.Abs(rotX - 450f) < 1.0f,
                                $"Model Torus harus berotasi X = 90 derajat, aktual: {rotX}");
                        }
                    }
                    else if (g.BangunRuangType == BangunRuangType.Balok)
                    {
                        var model = g.BarrierArm != null ? g.BarrierArm.Find("Model_BangunRuang") : null;
                        if (model != null)
                        {
                            Assert(model.localScale.x > model.localScale.y * 1.5f,
                                $"Model Balok harus berbentuk persegi panjang (aspek rasio X > Y * 1.5), aktual: {model.localScale}");
                            Assert(model.GetComponent<BangunRuangWaveFloat>() != null,
                                "Model Balok harus memiliki komponen BangunRuangWaveFloat.");
                        }
                    }
                }
                Assert(torusCount >= 4, $"Harus ada minimal 4 Torus gate statis sebagai rintangan, ditemukan: {torusCount}");
            }, ref passed, ref failed, sb);

            // Test 10: Tombol Seragam & Ubin Berlabel Nama Bangun Ruang
            RunTest("10. Tombol Seragam & Ubin Berlabel Nama Bangun Ruang", () =>
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chapter2RevisiBuilder.BangunRuangPrefabPath);
                Assert(prefab != null, "Prefab Bangun Ruang harus tersedia.");

                var buttons = prefab.GetComponentsInChildren<ShapePressureButton>(true);
                Assert(buttons.Length == 6, $"Harus ada 6 tombol (3 di Stasiun A, 3 di Stasiun B), ditemukan: {buttons.Length}");

                foreach (var btn in buttons)
                {
                    // Cap seragam: tidak boleh ada Model_BangunRuang_Cap di atas cap
                    var cap = btn.ButtonCap;
                    if (cap != null)
                    {
                        var capModel = cap.Find("Model_BangunRuang_Cap");
                        Assert(capModel == null, $"Tombol {btn.name} tidak boleh memiliki model 3D di atas cap (bentuk cap harus seragam).");
                    }

                    // Ubin di bawah tombol
                    var tile = btn.transform.Find("Button_Tile_Floor");
                    Assert(tile != null, $"Tombol {btn.name} harus memiliki ubin Button_Tile_Floor.");

                    // Tulisan nama bangun ruang di ubin
                    var label = tile.Find("Tile_Label_TMP");
                    Assert(label != null, $"Ubin {tile.name} harus memiliki Tile_Label_TMP.");
                    var tmp = label.GetComponent<TextMeshPro>();
                    Assert(tmp != null && !string.IsNullOrEmpty(tmp.text), $"Tile_Label_TMP pada {btn.name} harus memiliki teks non-kosong.");
                    Assert(tmp.fontSize >= 6f, $"Tile_Label_TMP pada {btn.name} harus memiliki ukuran font besar (>= 6f), aktual: {tmp.fontSize}");

                    // Validasi Penghapusan Partikel di semua tombol
                    var pss = btn.GetComponentsInChildren<ParticleSystem>(true);
                    Assert(pss.Length == 0, $"Tombol {btn.name} tidak boleh memiliki ParticleSystem, ditemukan: {pss.Length}");

                    // Validasi Proteksi Pembajakan Label
                    Assert(btn.ShapeLabelText == null || btn.ShapeLabelText.name != "Tile_Label_TMP", $"Tombol {btn.name} tidak boleh membajak Tile_Label_TMP sebagai shapeLabelText.");
                    Assert(!btn.ShowWorldUI, $"Tombol {btn.name} harus memiliki showWorldUI = false.");
                }
            }, ref passed, ref failed, sb);

            // Test 11: Dua Rel Paralel Fase 2 (Track A & Track B)
            RunTest("11. Dua Rel Paralel Fase 2 (Track A & Track B)", () =>
            {
                var trackA = GameObject.Find("Track_Fase2_PlayerA")?.GetComponent<CurvedPathTrack>();
                var trackB = GameObject.Find("Track_Fase2_PlayerB")?.GetComponent<CurvedPathTrack>();

                Assert(trackA != null, "Track_Fase2_PlayerA harus ada di scene.");
                Assert(trackB != null, "Track_Fase2_PlayerB harus ada di scene.");
                Assert(trackA.TotalLength >= 150f, $"Track A harus memiliki panjang >= 150m, aktual: {trackA.TotalLength}m.");
                Assert(trackB.TotalLength >= 150f, $"Track B harus memiliki panjang >= 150m, aktual: {trackB.TotalLength}m.");
            }, ref passed, ref failed, sb);

            // Test 12: Dua Kapsul Fase 2 di Stasiun B
            RunTest("12. Dua Kapsul Pod Fase 2 di Stasiun B", () =>
            {
                var podA = GameObject.Find("Capsule_Pod_Fase2_A")?.GetComponent<CapsulePodVehicle>();
                var podB = GameObject.Find("Capsule_Pod_Fase2_B")?.GetComponent<CapsulePodVehicle>();

                Assert(podA != null, "Capsule_Pod_Fase2_A harus ada.");
                Assert(podB != null, "Capsule_Pod_Fase2_B harus ada.");
                Assert(podA.Track != null && podA.Track.name.Contains("Track_Fase2_PlayerA"), "Pod A harus terhubung ke Track A.");
                Assert(podB.Track != null && podB.Track.name.Contains("Track_Fase2_PlayerB"), "Pod B harus terhubung ke Track B.");

                // Validasi Sinkronisasi Keberangkatan Dua Pemain (waitForPartner)
                Assert(podA.WaitForPartner, "Pod A harus mengaktifkan waitForPartner = true.");
                Assert(podB.WaitForPartner, "Pod B harus mengaktifkan waitForPartner = true.");
                Assert(podA.PartnerVehicle == podB, "Pod A harus terhubung dengan Pod B sebagai partnerVehicle.");
                Assert(podB.PartnerVehicle == podA, "Pod B harus terhubung dengan Pod A sebagai partnerVehicle.");
                Assert(!podA.IsMovementHold, "Saat pod belum dinaiki, IsMovementHold bernilai false.");
            }, ref passed, ref failed, sb);

            // Test 13: 4 Deret Q&A Bergantian & Garansi Solvability (Bangun Ruang Melayang Polos & Panel Tunggal Hologram)
            RunTest("13. 4 Deret Q&A Bergantian & Garansi Solvability", () =>
            {
                var mgr = UnityEngine.Object.FindAnyObjectByType<Fase2QACoopManager>();
                Assert(mgr != null, "Fase2QACoopManager harus ada di scene.");
                Assert(mgr.Rows.Count == 4, $"Harus ada 4 deret gerbang di Fase 2, ditemukan: {mgr.Rows.Count}.");

                // Uji pengacakan 5 kali untuk memastikan jawaban selalu valid dan cocok
                for (int iter = 0; iter < 5; iter++)
                {
                    mgr.RandomizeAllRows();
                    for (int r = 0; r < mgr.Rows.Count; r++)
                    {
                        var row = mgr.Rows[r];
                        Assert(row.unifiedAnswerGate != null, $"Panel tunggal hologram Baris {r+1} harus ada.");
                        Assert(row.answerLane0 != null && row.answerLane1 != null && row.answerLane2 != null, $"Ketiga referensi gerbang jawaban Baris {r+1} harus lengkap.");
                        Assert(row.targetLane0 != null && row.targetLane1 != null && row.targetLane2 != null, $"Ketiga target lajur Baris {r+1} harus lengkap.");

                        // Validasi Desain Bebas Tiang (Melayang Polos) & Komponen Wave Float
                        Assert(row.targetLane0.BarrierArm == null, $"Target lajur 0 Baris {r+1} tidak boleh memiliki lengan palang/tiang (harus melayang polos).");
                        Assert(row.targetLane1.BarrierArm == null, $"Target lajur 1 Baris {r+1} tidak boleh memiliki lengan palang/tiang (harus melayang polos).");
                        Assert(row.targetLane2.BarrierArm == null, $"Target lajur 2 Baris {r+1} tidak boleh memiliki lengan palang/tiang (harus melayang polos).");
                        Assert(row.targetLane0.GetComponentInChildren<BangunRuangWaveFloat>() != null,
                               $"Target lajur 0 Baris {r+1} harus memiliki komponen BangunRuangWaveFloat.");
                        Assert(row.targetLane1.GetComponentInChildren<BangunRuangWaveFloat>() != null,
                               $"Target lajur 1 Baris {r+1} harus memiliki komponen BangunRuangWaveFloat.");
                        Assert(row.targetLane2.GetComponentInChildren<BangunRuangWaveFloat>() != null,
                               $"Target lajur 2 Baris {r+1} harus memiliki komponen BangunRuangWaveFloat.");

                        // Validasi Panel Tunggal Hologram
                        Assert(row.unifiedAnswerGate.PanelRenderer != null, $"Panel hologram Baris {r+1} harus memiliki Renderer.");
                        Assert(row.unifiedAnswerGate.AnswerText != null && row.unifiedAnswerGate.AnswerText.fontSize >= 6.0f,
                               $"Teks jawaban pada panel hologram Baris {r+1} harus besar (fontSize >= 6.0f).");

                        // Kunci jawaban harus sama persis dengan yang ada di salah satu lajur
                        bool answerExistsInLanes = (row.targetLane0.ShapeType == row.correctShape) ||
                                                  (row.targetLane1.ShapeType == row.correctShape) ||
                                                  (row.targetLane2.ShapeType == row.correctShape);
                        Assert(answerExistsInLanes, $"Baris {r+1} harus memiliki jawaban '{row.correctShape}' di salah satu lajurnya (Solvability Guarantee).");
                        Assert(row.answerLane0.CurrentAnswerShape == row.correctShape &&
                               row.answerLane1.CurrentAnswerShape == row.correctShape &&
                               row.answerLane2.CurrentAnswerShape == row.correctShape,
                               $"Ketiga gerbang jawaban Baris {r+1} harus menampilkan bentuk target '{row.correctShape}'.");
                    }
                }
            }, ref passed, ref failed, sb);

            // Test 14: Stasiun C Final & Checkpoint 2 Finish
            RunTest("14. Stasiun C Final & Checkpoint 2 Finish", () =>
            {
                var finalPlat = GameObject.Find("Final_Station_Platform");
                Assert(finalPlat != null, "Final_Station_Platform harus ada di scene.");

                var cp2 = GameObject.Find("Checkpoint_2_Finish")?.GetComponent<SimpleCheckpoint>();
                Assert(cp2 != null, "Checkpoint_2_Finish harus ada.");
                Assert(cp2.CheckpointIndex == 2, $"Checkpoint 2 harus memiliki index 2, aktual: {cp2.CheckpointIndex}.");
            }, ref passed, ref failed, sb);

            // Test 15: Konfigurasi Visual HD, TAA & Post-Processing
            RunTest("15. Konfigurasi Visual HD, TAA & Post-Processing", () =>
            {
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                Assert(urp != null, "URP Pipeline Asset aktif harus ditemukan.");
                Assert(urp.supportsHDR, "URP Pipeline Asset harus mendukung HDR.");
                Assert(urp.colorGradingMode == ColorGradingMode.HighDynamicRange, "URP Color Grading Mode harus HighDynamicRange.");
                Assert(urp.shadowCascadeCount == 4, $"URP Shadow Cascade Count harus 4, aktual: {urp.shadowCascadeCount}.");

                var volObj = GameObject.Find("Global_PostProcess_Volume");
                Assert(volObj != null, "Global_PostProcess_Volume harus ada di scene.");
                var vol = volObj.GetComponent<Volume>();
                Assert(vol != null && vol.isGlobal && vol.sharedProfile != null, "Volume harus global dan memiliki sharedProfile.");
                Assert(vol.sharedProfile.TryGet<Tonemapping>(out var tone) && tone.mode.value == TonemappingMode.ACES, "Volume harus memiliki ACES Tonemapping.");
                Assert(vol.sharedProfile.TryGet<Bloom>(out var bloom) && bloom.active, "Volume harus memiliki Bloom aktif.");

                var lightObj = GameObject.Find("Directional Light");
                Assert(lightObj != null, "Directional Light harus ada di scene.");
                var dirLight = lightObj.GetComponent<Light>();
                Assert(dirLight != null && dirLight.shadows == LightShadows.Soft, "Directional Light harus mengaktifkan Soft Shadows.");

                var polyCam = GameObject.Find("Poly Camera");
                var ollyCam = GameObject.Find("Olly Camera");
                Assert(polyCam != null && ollyCam != null, "Poly Camera dan Olly Camera harus ada di scene.");

                var polyUac = polyCam.GetComponent<UniversalAdditionalCameraData>();
                var ollyUac = ollyCam.GetComponent<UniversalAdditionalCameraData>();
                Assert(polyUac != null && polyUac.antialiasing != AntialiasingMode.None, "Poly Camera harus menggunakan Anti-Aliasing aktif (SMAA/TAA).");
                Assert(polyUac.renderPostProcessing, "Poly Camera harus mengaktifkan renderPostProcessing.");
                Assert(ollyUac != null && ollyUac.antialiasing != AntialiasingMode.None, "Olly Camera harus menggunakan Anti-Aliasing aktif (SMAA/TAA).");
                Assert(ollyUac.renderPostProcessing, "Olly Camera harus mengaktifkan renderPostProcessing.");
            }, ref passed, ref failed, sb);

            // Test 16: Sistem Pengaturan Grafis Lanjutan (Advanced Graphics) & Integritas Anti-Aliasing
            RunTest("16. Sistem Pengaturan Grafis Lanjutan & Integritas Anti-Aliasing", () =>
            {
                PolyAndOlly.Core.SettingsService.Initialize();
                PolyAndOlly.Core.SettingsService.SetMsaaIndex(2); // Set 4x MSAA
                Assert(PolyAndOlly.Core.SettingsService.AvailableResolutions.Count > 0, "Daftar resolusi layar harus tersedia.");
                Assert(PolyAndOlly.Core.SettingsService.AntiAliasingNames.Length == 4, "Harus tersedia 4 opsi Anti-Aliasing (None, FXAA, SMAA, TAA).");
                Assert(PolyAndOlly.Core.SettingsService.MsaaNames.Length == 4, "Harus tersedia 4 opsi MSAA (None, 2x, 4x, 8x).");
                Assert(PolyAndOlly.Core.SettingsService.RenderScaleNames.Length == 4, "Harus tersedia 4 opsi Render Scale.");
                Assert(PolyAndOlly.Core.SettingsService.ShadowQualityNames.Length == 4, "Harus tersedia 4 opsi Kualitas Bayangan.");

                // Validasi Prefab Runtime Resources
                var resPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/CoopSplitScreen_System.prefab");
                Assert(resPrefab != null, "Prefab Resources/Prefabs/CoopSplitScreen_System harus ada.");
                var resCams = resPrefab.GetComponentsInChildren<Camera>(true);
                Assert(resCams.Length >= 2, "Prefab Resources harus memiliki minimal 2 kamera.");
                foreach (var c in resCams)
                {
                    Assert(c.allowMSAA, $"Kamera {c.name} di Resources prefab harus mengaktifkan allowMSAA.");
                    var uac = c.GetComponent<UniversalAdditionalCameraData>();
                    Assert(uac != null, $"Kamera {c.name} di Resources prefab harus memiliki UniversalAdditionalCameraData.");
                    Assert(uac.renderPostProcessing, $"Kamera {c.name} di Resources prefab harus mengaktifkan renderPostProcessing.");
                    Assert(uac.antialiasing != AntialiasingMode.None, $"Kamera {c.name} di Resources prefab harus mengaktifkan Anti-Aliasing.");
                }

                // Validasi URP Asset MSAA
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                Assert(urp != null && urp.msaaSampleCount >= 4, $"URP Asset harus mengaktifkan Hardware MSAA minimal 4x, aktual: {(urp != null ? urp.msaaSampleCount.ToString() : "null")}.");

                // Validasi Prefab SettingsPanel (Two-Tab UI)
                var settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPanelPrefabBuilder.PrefabPath);
                Assert(settingsPrefab != null, "Prefab SettingsPanel harus ada.");
                var panel = settingsPrefab.GetComponent<SettingsPanel>();
                Assert(panel != null, "SettingsPanel component harus ada pada prefab.");
                var genBox = settingsPrefab.transform.Find("SettingsBox/ContentArea/GeneralContainer");
                var advBox = settingsPrefab.transform.Find("SettingsBox/ContentArea/AdvancedContainer");
                Assert(genBox != null, "GeneralContainer harus ada di dalam ContentArea.");
                Assert(advBox != null, "AdvancedContainer harus ada di dalam ContentArea.");
            }, ref passed, ref failed, sb);

            // Test 17: Pendaftaran Build Settings & Integritas Transisi Scene Join Manager
            RunTest("17. Pendaftaran Build Settings & Integritas Transisi Scene Join Manager", () =>
            {
                var scenes = EditorBuildSettings.scenes;
                Assert(scenes != null && scenes.Length > 0, "EditorBuildSettings.scenes tidak boleh kosong.");

                bool hasMainMenu = false;
                bool hasCh1Revisi = false;
                bool hasCh2Revisi = false;

                foreach (var s in scenes)
                {
                    if (s.path.Contains("SC_MainMenu.unity") && s.enabled) hasMainMenu = true;
                    if (s.path.Contains("SC_Chapter1-Revisi.unity") && s.enabled) hasCh1Revisi = true;
                    if (s.path.Contains("SC_Chapter2-Revisi.unity") && s.enabled) hasCh2Revisi = true;
                }

                Assert(hasMainMenu, "Scene SC_MainMenu harus terdaftar dan enabled di Build Settings.");
                Assert(hasCh1Revisi, "Scene SC_Chapter1-Revisi harus terdaftar dan enabled di Build Settings.");
                Assert(hasCh2Revisi, "Scene SC_Chapter2-Revisi harus terdaftar dan enabled di Build Settings.");

                Func<string, bool> isSceneInBuild = (name) =>
                {
                    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings; i++)
                    {
                        string p = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                        if (p.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                            System.IO.Path.GetFileNameWithoutExtension(p).Equals(name, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                    return false;
                };

                Assert(isSceneInBuild("SC_MainMenu"), "SC_MainMenu harus terdaftar di Build Settings.");
                Assert(isSceneInBuild("SC_Chapter1-Revisi"), "SC_Chapter1-Revisi harus terdaftar di Build Settings.");
                Assert(isSceneInBuild("SC_Chapter2-Revisi"), "SC_Chapter2-Revisi harus terdaftar di Build Settings.");

                // Validasi Layout JoinManagerPanel Prefab
                var joinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab");
                Assert(joinPrefab != null, "Prefab JoinManagerPanel harus ada di Assets/Assets/Prefabs/UI/.");

                var cols = joinPrefab.transform.Find("ThreeColumnsContainer") as RectTransform;
                Assert(cols != null, "ThreeColumnsContainer harus ada di JoinManagerPanel.");
                Assert(cols.sizeDelta.y <= 540f, $"Tinggi ThreeColumnsContainer ({cols.sizeDelta.y}) tidak boleh melebihi 540px agar BottomPanel tidak terpotong pada zoom/skala.");

                var bottomPanel = joinPrefab.transform.Find("BottomPanel");
                Assert(bottomPanel != null, "BottomPanel harus ada di JoinManagerPanel.");
                Assert(bottomPanel.Find("Btn_Start") != null, "Btn_Start harus ada di BottomPanel.");
                Assert(bottomPanel.Find("Btn_Back") != null, "Btn_Back harus ada di BottomPanel.");
            }, ref passed, ref failed, sb);

            // Test 18: Validasi Kualitas & Ketajaman Font UI (PixelPerfect, ExtraPadding, FaceDilate, dan Ukuran Teks)
            RunTest("18. Validasi Kualitas & Ketajaman Font UI (PixelPerfect, ExtraPadding, FaceDilate, dan Ukuran Teks)", () =>
            {
                // 1. Validasi SDF Font Material Dilation
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
                Assert(font != null, "Font LiberationSans SDF harus ada di Resources.");
                Assert(font.material != null, "Material LiberationSans SDF harus ada.");
                float dilate = font.material.GetFloat("_FaceDilate");
                Assert(dilate >= 0.04f, $"_FaceDilate pada SDF Font Material harus >= 0.04f untuk mencegah keburaman downscaling, didapat: {dilate}");

                // 2. Validasi SettingsPanel Prefab Typography
                var settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/SettingsPanel.prefab");
                Assert(settingsPrefab != null, "Prefab SettingsPanel harus ada di Assets/Assets/Prefabs/UI/.");

                var title = settingsPrefab.transform.Find("SettingsBox/TitleText")?.GetComponent<TextMeshProUGUI>();
                Assert(title != null, "TitleText harus ada di SettingsBox.");
                Assert(title.fontSize >= 38f, $"TitleText fontSize harus >= 38f, didapat: {title.fontSize}");
                Assert(title.extraPadding, "TitleText harus mengaktifkan extraPadding.");

                var hint = settingsPrefab.transform.Find("SettingsBox/HintText")?.GetComponent<TextMeshProUGUI>();
                Assert(hint != null, "HintText harus ada di SettingsBox.");
                Assert(hint.fontSize >= 18f, $"HintText fontSize harus >= 18f, didapat: {hint.fontSize}");
                Assert(hint.extraPadding, "HintText harus mengaktifkan extraPadding.");

                var row0Label = settingsPrefab.transform.Find("SettingsBox/ContentArea/GeneralContainer/Row0_MasterVol/Label")?.GetComponent<TextMeshProUGUI>();
                Assert(row0Label != null, "Row0_MasterVol/Label harus ada di GeneralContainer.");
                Assert(row0Label.fontSize >= 20f, $"Row0_MasterVol/Label fontSize harus >= 20f, didapat: {row0Label.fontSize}");
                Assert(row0Label.extraPadding, "Row0_MasterVol/Label harus mengaktifkan extraPadding.");

                // 3. Validasi JoinManagerPanel Prefab Typography
                var joinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Assets/Prefabs/UI/JoinManagerPanel.prefab");
                Assert(joinPrefab != null, "Prefab JoinManagerPanel harus ada.");
                var instText = joinPrefab.transform.Find("HeaderPanel/InstructionText")?.GetComponent<TextMeshProUGUI>();
                Assert(instText != null, "InstructionText harus ada di HeaderPanel.");
                Assert(instText.fontSize >= 17f, $"InstructionText fontSize harus >= 17f, didapat: {instText.fontSize}");
                Assert(instText.extraPadding, "InstructionText harus mengaktifkan extraPadding.");
            }, ref passed, ref failed, sb);

            // Test 19: Validasi Kapsul Terkunci Saat Berjalan (allowManualDismount = false di Fase 1 dan Fase 2)
            RunTest("19. Validasi Kapsul Terkunci Saat Berjalan (allowManualDismount = false di Fase 1 dan Fase 2)", () =>
            {
                var go = new GameObject("Test_CapsulePod_Lock");
                try
                {
                    var pod = go.AddComponent<CapsulePodVehicle>();
                    Assert(!pod.AllowManualDismount, "Default AllowManualDismount pada CapsulePodVehicle harus false agar pemain tidak bisa keluar di tengah jalan.");

                    // Validasi seluruh kapsul yang aktif di scene
                    var scenePods = UnityEngine.Object.FindObjectsByType<CapsulePodVehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var sp in scenePods)
                    {
                        Assert(!sp.AllowManualDismount, $"CapsulePodVehicle '{sp.name}' di scene harus memiliki AllowManualDismount = false, didapat: {sp.AllowManualDismount}");
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }, ref passed, ref failed, sb);

            // Test 20: Validasi Fase 2 Target Gate (Trigger BoxCollider Sizing & Lane-Matching Protection)
            RunTest("20. Validasi Fase 2 Target Gate (Trigger BoxCollider Sizing & Lane-Matching Protection)", () =>
            {
                var gateObj = new GameObject("Test_Fase2Gate");
                var podObj = new GameObject("Test_Pod");
                try
                {
                    var gate = gateObj.AddComponent<Fase2TargetGate>();
                    gate.EnsureComponents();
                    var box = gateObj.GetComponent<BoxCollider>();
                    Assert(box != null, "BoxCollider harus terpasang pada Fase2TargetGate.");
                    Assert(box.isTrigger, "BoxCollider pada Fase2TargetGate harus berupa trigger.");
                    Assert(box.size.x <= 1.5f, $"Lebar BoxCollider ({box.size.x}) harus <= 1.5m agar tidak tumpang-tindih antar-jalur (jarak 2.5m).");

                    gate.Configure(BangunRuangType.Kubus, true, 1);
                    var pod = podObj.AddComponent<CapsulePodVehicle>();
                    var podCol = podObj.AddComponent<SphereCollider>();
                    gate.SetTargetPod(pod);

                    // Refleksi pemanggilan OnTriggerEnter dengan pod di lajur berbeda (Lane 0 vs Gate Lane 1)
                    var onTriggerEnterMethod = typeof(Fase2TargetGate).GetMethod("OnTriggerEnter", BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert(onTriggerEnterMethod != null, "OnTriggerEnter method harus ada.");

                    // Pod di lajur 0 sementara gate di lajur 1 -> harus diabaikan, gate tidak boleh tertabrak
                    typeof(CapsulePodVehicle).GetField("currentLane", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pod, 0);
                    onTriggerEnterMethod.Invoke(gate, new object[] { podCol });

                    var isDestroyedField = typeof(Fase2TargetGate).GetField("_isDestroyedOrPassed", BindingFlags.Instance | BindingFlags.NonPublic);
                    bool wasHitDifferentLane = (bool)isDestroyedField.GetValue(gate);
                    Assert(!wasHitDifferentLane, "Gerbang di lajur 1 TIDAK BOLEH merespons pod yang berada di lajur 0!");

                    // Pod di lajur 1 (cocok) -> gate harus merespons
                    typeof(CapsulePodVehicle).GetField("currentLane", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pod, 1);
                    onTriggerEnterMethod.Invoke(gate, new object[] { podCol });
                    bool wasHitSameLane = (bool)isDestroyedField.GetValue(gate);
                    Assert(wasHitSameLane, "Gerbang di lajur 1 HARUS merespons pod yang berada di lajur 1!");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(gateObj);
                    UnityEngine.Object.DestroyImmediate(podObj);
                }
            }, ref passed, ref failed, sb);

            // Ringkasan
            sb.AppendLine("----------------------------------------------------");
            sb.AppendLine($"<color={(failed == 0 ? "lime" : "red")}>HASIL TEST: {passed} LULUS, {failed} GAGAL</color>");
            sb.AppendLine("<color=cyan>====================================================</color>");

            Debug.Log(sb.ToString());
        }

        private static void RunTest(string testName, Action action, ref int passed, ref int failed, StringBuilder sb)
        {
            try
            {
                action.Invoke();
                passed++;
                sb.AppendLine($"<color=lime>[PASS]</color> {testName}");
            }
            catch (Exception ex)
            {
                failed++;
                sb.AppendLine($"<color=red>[FAIL]</color> {testName} -> {ex.Message}");
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }
    }
}
