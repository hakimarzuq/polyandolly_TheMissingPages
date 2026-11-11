using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Chapter1.Common;
using Chapter2.CapsuleRide;
using Chapter3.CapsuleRide;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Alat Pemulih Non-Destruktif Fase 1:
    /// Memulihkan 8 baris gerbang dan perpanjangan rel 200m di scene SC_Chapter2-Revisi
    /// TANPA menghapus, menimpa, atau mereset teks, ukuran, posisi, maupun objek
    /// yang telah dirapikan/dihapus pengguna pada Baris 1 s/d 4.
    /// </summary>
    public static class Chapter2Fase1Restorer
    {
        public const string ScenePath = "Assets/Scenes/SC_Chapter2-Revisi.unity";
        public const string FourRowsPrefabPath = "Assets/Assets/Prefabs/CapsuleRide/Gate_Section_4Rows_BangunRuang.prefab";

        [MenuItem("Tools/Poly & Olly/Restore Fase 1 (8 Rows & 200m Track)", priority = 16)]
        public static void RestoreFase1()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var sectionGO = GameObject.Find("Capsule_Ride_Section");
            if (sectionGO == null)
            {
                Debug.LogError("[Chapter2Fase1Restorer] Capsule_Ride_Section tidak ditemukan di scene!");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(sectionGO, "Restore Fase 1 (8 Rows)");

            // 1. Pulihkan Waypoints 5 s/d 8 pada Curved_Capsule_Track
            var trackGO = sectionGO.transform.Find("Curved_Capsule_Track")?.gameObject;
            if (trackGO != null)
            {
                var cpt = trackGO.GetComponent<CurvedPathTrack>();
                if (cpt != null)
                {
                    EnsureWaypoint(trackGO.transform, "Waypoint_5", new Vector3(43.0f, 0.40f, 198.0f), cpt);
                    EnsureWaypoint(trackGO.transform, "Waypoint_6", new Vector3(31.0f, 0.40f, 222.0f), cpt);
                    EnsureWaypoint(trackGO.transform, "Waypoint_7", new Vector3(45.0f, 0.40f, 244.0f), cpt);
                    EnsureWaypoint(trackGO.transform, "Waypoint_8", new Vector3(52.0f, 0.40f, 265.0f), cpt);

                    // Sinkronkan daftar waypoints
                    cpt.Waypoints.Clear();
                    for (int i = 0; i <= 8; i++)
                    {
                        var wp = trackGO.transform.Find($"Waypoint_{i}");
                        if (wp != null) cpt.Waypoints.Add(wp);
                    }

                    cpt.BakePath();
                    cpt.EnsureVisualTrackLines();
                    Debug.Log($"<color=lime>[Chapter2Fase1Restorer]</color> Rel CurvedPathTrack berhasil diperpanjang ke {cpt.Waypoints.Count} waypoints, panjang total: {cpt.TotalLength:F1}m.");
                }
            }

            // 2. Posisikan Stasiun B di Ujung Rel Z = 268m
            var endStation = sectionGO.transform.Find("End_Station_Platform");
            if (endStation != null)
            {
                endStation.position = new Vector3(55.00f, 0.00f, 268.00f);
                var cp1 = endStation.Find("Checkpoint_1_Fase1End");
                if (cp1 != null)
                {
                    cp1.position = new Vector3(54.5f, 0.5f, 265.5f);
                }
                Debug.Log("<color=lime>[Chapter2Fase1Restorer]</color> End_Station_Platform diposisikan ke Z = 268.00m.");
            }

            // 3. Tambahkan Baris 5 s/d 8 dari Gate_Section_4Rows_BangunRuang.prefab
            var fourRowsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FourRowsPrefabPath);
            if (fourRowsPrefab != null)
            {
                // Mapping nama sumber prefab ke nama Baris 5-8
                var mapping = new (string srcName, string destName, int lane)[]
                {
                    ("Gate_Row1_Balok", "Gate_Row5_Balok", 0),
                    ("Gate_Row1_Kubus", "Gate_Row5_Kubus", 1),
                    ("Gate_Row1_Torus", "Gate_Row5_Torus", 2),
                    ("Gate_Row2_Bola", "Gate_Row6_Bola", 0),
                    ("Gate_Row2_Torus", "Gate_Row6_Torus", 1),
                    ("Gate_Row2_Tabung", "Gate_Row6_Tabung", 2),
                    ("Gate_Row3_Prisma", "Gate_Row7_Prisma", 0),
                    ("Gate_Row3_Torus", "Gate_Row7_Torus", 1),
                    ("Gate_Row3_Kerucut", "Gate_Row7_Kerucut", 2),
                    ("Gate_Row4_Torus", "Gate_Row8_Torus", 0),
                    ("Gate_Row2_Tabung", "Gate_Row8_Tabung", 1),
                    ("Gate_Row2_Bola", "Gate_Row8_Bola", 2),
                };

                foreach (var item in mapping)
                {
                    Transform existing = sectionGO.transform.Find(item.destName);
                    if (existing == null)
                    {
                        Transform src = fourRowsPrefab.transform.Find(item.srcName) ?? sectionGO.transform.Find(item.srcName);
                        if (src != null)
                        {
                            GameObject newGate = UnityEngine.Object.Instantiate(src.gameObject, sectionGO.transform);
                            newGate.name = item.destName;
                            newGate.transform.localPosition = src.localPosition;
                            newGate.transform.localRotation = src.localRotation;
                            newGate.transform.localScale = src.localScale;

                            // Pasang atau perbarui BangunRuangWaveFloat
                            var waveAnim = newGate.GetComponentInChildren<BangunRuangWaveFloat>();
                            if (waveAnim != null)
                            {
                                waveAnim.LaneIndex = item.lane;
                                waveAnim.EnsureAnchor();
                            }
                        }
                    }
                }
                Debug.Log("<color=lime>[Chapter2Fase1Restorer]</color> Baris 5 s/d 8 berhasil dipulihkan (Total 8 Baris Gerbang).");
            }

            // 4. Pastikan konfigurasi gate dan tombol 8 baris terhubung sempurna
            Chapter2Fase1GateFixer.FixGatesAndButtons();

            // 5. Pastikan Lantai Menjangkau hingga Stasiun B
            EnsureFloorCoverage(sectionGO);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=cyan>[Chapter2Fase1Restorer]</color> Pemulihan Fase 1 selesai dengan sukses!");
        }

        private static Transform EnsureWaypoint(Transform trackParent, string name, Vector3 pos, CurvedPathTrack cpt)
        {
            var wp = trackParent.Find(name);
            if (wp == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(trackParent, false);
                go.transform.position = pos;
                wp = go.transform;
            }
            else
            {
                wp.position = pos;
            }
            return wp;
        }

        private static void WireMultiGateButtons(GameObject sectionGO)
        {
            var startPlatform = sectionGO.transform.Find("Start_Station_Platform");
            var endPlatform = sectionGO.transform.Find("End_Station_Platform");

            // Hubungkan tombol Stasiun A ke Baris 5-7
            if (startPlatform != null)
            {
                WireButton(startPlatform, "Button_Kubus", sectionGO, "Gate_Row5_Kubus");
                WireButton(startPlatform, "Button_Bola", sectionGO, "Gate_Row6_Bola");
                WireButton(startPlatform, "Button_Kerucut", sectionGO, "Gate_Row7_Kerucut");
            }

            // Hubungkan tombol Stasiun B ke Baris 5-7
            if (endPlatform != null)
            {
                WireButton(endPlatform, "Button_Balok", sectionGO, "Gate_Row5_Balok");
                WireButton(endPlatform, "Button_Tabung", sectionGO, "Gate_Row6_Tabung");
                WireButton(endPlatform, "Button_Prisma", sectionGO, "Gate_Row7_Prisma");
            }

            // Perbarui daftar di CapsuleRideCoopManager
            var coop = sectionGO.GetComponent<CapsuleRideCoopManager>();
            if (coop != null)
            {
                AddGateToCoop(coop.Trip1Gates, sectionGO, "Gate_Row5_Kubus");
                AddGateToCoop(coop.Trip1Gates, sectionGO, "Gate_Row6_Bola");
                AddGateToCoop(coop.Trip1Gates, sectionGO, "Gate_Row7_Kerucut");

                AddGateToCoop(coop.Trip2Gates, sectionGO, "Gate_Row5_Balok");
                AddGateToCoop(coop.Trip2Gates, sectionGO, "Gate_Row6_Tabung");
                AddGateToCoop(coop.Trip2Gates, sectionGO, "Gate_Row7_Prisma");
            }
        }

        private static void WireButton(Transform platform, string buttonName, GameObject sectionGO, string gateName)
        {
            var btnGO = platform.Find(buttonName);
            var gateGO = sectionGO.transform.Find(gateName);
            if (btnGO != null && gateGO != null)
            {
                var btn = btnGO.GetComponent<ShapePressureButton>();
                var gate = gateGO.GetComponent<RotatingBarrierGate>();
                if (btn != null && gate != null)
                {
                    btn.AddLinkedGate(gate);
                }
            }
        }

        private static void AddGateToCoop(List<RotatingBarrierGate> list, GameObject sectionGO, string gateName)
        {
            if (list == null) return;
            var gateGO = sectionGO.transform.Find(gateName);
            if (gateGO != null)
            {
                var gate = gateGO.GetComponent<RotatingBarrierGate>();
                if (gate != null && !list.Contains(gate))
                {
                    list.Add(gate);
                }
            }
        }

        private static void EnsureFloorCoverage(GameObject sectionGO)
        {
            var floor2 = sectionGO.transform.Find("Capsule_Ride_Floor_Extended");
            if (floor2 == null)
            {
                var floor1 = sectionGO.transform.Find("Capsule_Ride_Floor");
                if (floor1 != null)
                {
                    var f2 = UnityEngine.Object.Instantiate(floor1.gameObject, sectionGO.transform);
                    f2.name = "Capsule_Ride_Floor_Extended";
                    f2.transform.position = new Vector3(45.0f, -0.25f, 220.0f);
                    f2.transform.localScale = new Vector3(36.0f, 0.5f, 96.0f);
                }
            }
        }
    }
}
