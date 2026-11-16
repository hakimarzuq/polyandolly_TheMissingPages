using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Perencana distribusi jaring bangun ruang ke atas platform.
    /// Menjamin bahwa 100% kebutuhan bentuk yang disyaratkan pasti ada di platform,
    /// ditambah decoy pengecoh opsional, disebar secara acak (Fisher-Yates).
    /// </summary>
    public static class NetSpawnPlanner
    {
        public static List<NetBuildShape>[] Plan(NetBuildPhaseConfig config, int? seed = null)
        {
            if (config == null || config.platformCount <= 0)
            {
                Debug.LogError("[NetSpawnPlanner] Config tidak valid atau jumlah platform <= 0!");
                return new List<NetBuildShape>[0];
            }

            int numPlatforms = Mathf.Max(1, config.platformCount);
            List<NetBuildShape>[] result = new List<NetBuildShape>[numPlatforms];
            for (int i = 0; i < numPlatforms; i++)
            {
                result[i] = new List<NetBuildShape>();
            }

            // 1. Kumpulkan seluruh jaring yang dibutuhkan (GARANSI PASTI ADA)
            List<NetBuildShape> pool = new List<NetBuildShape>();
            if (config.required != null)
            {
                for (int i = 0; i < config.required.Count; i++)
                {
                    ShapeRequirement req = config.required[i];
                    for (int c = 0; c < req.count; c++)
                    {
                        pool.Add(req.shape);
                    }
                }
            }

            // 2. Tambahkan jaring decoy pengecoh
            if (config.decoys != null)
            {
                for (int i = 0; i < config.decoys.Count; i++)
                {
                    ShapeRequirement dec = config.decoys[i];
                    for (int c = 0; c < dec.count; c++)
                    {
                        pool.Add(dec.shape);
                    }
                }
            }

            // 3. Acak posisi menggunakan Fisher-Yates shuffle
            System.Random rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int k = rng.Next(i + 1);
                NetBuildShape temp = pool[i];
                pool[i] = pool[k];
                pool[k] = temp;
            }

            // 4. Distribusikan ke platform secara merata (round-robin)
            for (int i = 0; i < pool.Count; i++)
            {
                int platformIdx = i % numPlatforms;
                result[platformIdx].Add(pool[i]);
            }

            // 5. Validasi integritas
            ValidatePlan(config, result);

            return result;
        }

        public static bool ValidatePlan(NetBuildPhaseConfig config, List<NetBuildShape>[] platforms)
        {
            if (config == null || platforms == null) return false;

            Dictionary<NetBuildShape, int> counts = new Dictionary<NetBuildShape, int>();
            int totalNets = 0;

            for (int p = 0; p < platforms.Length; p++)
            {
                var list = platforms[p];
                if (list == null) continue;
                for (int i = 0; i < list.Count; i++)
                {
                    NetBuildShape s = list[i];
                    if (!counts.ContainsKey(s)) counts[s] = 0;
                    counts[s]++;
                    totalNets++;
                }
            }

            bool valid = true;
            if (config.required != null)
            {
                for (int i = 0; i < config.required.Count; i++)
                {
                    var req = config.required[i];
                    int present = counts.ContainsKey(req.shape) ? counts[req.shape] : 0;
                    if (present < req.count)
                    {
                        Debug.LogError($"[NetSpawnPlanner] VALIDASI GAGAL! Bentuk {req.shape} butuh {req.count}, tapi hanya tersedia {present}!");
                        valid = false;
                    }
                }
            }

            if (valid)
            {
                Debug.Log($"<color=green>[NetSpawnPlanner]</color> Fase {config.phaseIndex + 1} '{config.phaseTitle}': {totalNets} jaring ({config.TotalRequired} wajib + {config.TotalDecoys} decoy) berhasil disebar ke {platforms.Length} platform!");
            }

            return valid;
        }
    }
}
