using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Chapter3.NetBuild;

namespace Chapter3.Editor
{
    public static class NetSpawnPlannerTests
    {
        [MenuItem("Tools/Chapter3/Run NetSpawnPlanner 1000-Seed Validation")]
        public static string RunValidation()
        {
            int totalTests = 0;
            int passedTests = 0;

            // Phase 1
            var p1 = new NetBuildPhaseConfig
            {
                phaseIndex = 0,
                phaseTitle = "Fase 1: Tangga",
                platformCount = 3,
                required = new List<ShapeRequirement> { new ShapeRequirement(NetBuildShape.Balok, 6) },
                decoys = new List<ShapeRequirement> { new ShapeRequirement(NetBuildShape.Tabung, 2), new ShapeRequirement(NetBuildShape.Kerucut, 1) }
            };

            // Phase 2
            var p2 = new NetBuildPhaseConfig
            {
                phaseIndex = 1,
                phaseTitle = "Fase 2: Jembatan",
                platformCount = 4,
                required = new List<ShapeRequirement>
                {
                    new ShapeRequirement(NetBuildShape.Tabung, 6),
                    new ShapeRequirement(NetBuildShape.Balok, 6)
                },
                decoys = new List<ShapeRequirement>
                {
                    new ShapeRequirement(NetBuildShape.Kerucut, 2),
                    new ShapeRequirement(NetBuildShape.Prisma, 1)
                }
            };

            // Phase 3
            var p3 = new NetBuildPhaseConfig
            {
                phaseIndex = 2,
                phaseTitle = "Fase 3: Istana",
                platformCount = 5,
                required = new List<ShapeRequirement>
                {
                    new ShapeRequirement(NetBuildShape.Tabung, 4),
                    new ShapeRequirement(NetBuildShape.Kerucut, 4),
                    new ShapeRequirement(NetBuildShape.Balok, 5),
                    new ShapeRequirement(NetBuildShape.Prisma, 1)
                },
                decoys = new List<ShapeRequirement>
                {
                    new ShapeRequirement(NetBuildShape.Tabung, 1),
                    new ShapeRequirement(NetBuildShape.Kerucut, 1),
                    new ShapeRequirement(NetBuildShape.Balok, 1),
                    new ShapeRequirement(NetBuildShape.Prisma, 1)
                }
            };

            NetBuildPhaseConfig[] configs = new NetBuildPhaseConfig[] { p1, p2, p3 };

            for (int seed = 1; seed <= 1000; seed++)
            {
                for (int c = 0; c < configs.Length; c++)
                {
                    totalTests++;
                    var cfg = configs[c];
                    var distribution = NetSpawnPlanner.Plan(cfg, seed);

                    // Validasi jumlah platform
                    if (distribution.Length != cfg.platformCount)
                    {
                        return $"FAILED on seed {seed}, cfg {cfg.phaseTitle}: platform count mismatch ({distribution.Length} != {cfg.platformCount})";
                    }

                    // Validasi setiap platform memiliki jaring
                    for (int p = 0; p < distribution.Length; p++)
                    {
                        if (distribution[p] == null || distribution[p].Count == 0)
                        {
                            return $"FAILED on seed {seed}, cfg {cfg.phaseTitle}: platform {p} is empty!";
                        }
                    }

                    // Validasi bahwa seluruh bentuk yang disyaratkan ada
                    if (!NetSpawnPlanner.ValidatePlan(cfg, distribution))
                    {
                        return $"FAILED on seed {seed}, cfg {cfg.phaseTitle}: shape requirements not met!";
                    }

                    passedTests++;
                }
            }

            string resultMsg = $"SUCCESS! All {passedTests}/{totalTests} tests passed across 1000 seeds for Phase 1, Phase 2, and Phase 3!";
            Debug.Log($"<color=green>[NetSpawnPlannerTests]</color> {resultMsg}");
            return resultMsg;
        }
    }
}
