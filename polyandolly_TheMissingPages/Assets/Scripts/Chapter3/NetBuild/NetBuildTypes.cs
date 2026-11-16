using System;
using System.Collections.Generic;
using UnityEngine;
using Chapter3.NetFolding;

namespace Chapter3.NetBuild
{
    public enum NetBuildShape
    {
        Balok = 0,             // Cuboid
        Tabung = 1,            // Cylinder
        Kerucut = 2,           // Cone
        Prisma = 3,            // Triangular Prism
        Kubus = 4,             // Cube (Pengecoh)
        Limas = 5              // Square Pyramid (Pengecoh)
    }

    [Serializable]
    public struct ShapeRequirement
    {
        public NetBuildShape shape;
        public int count;

        public ShapeRequirement(NetBuildShape shape, int count)
        {
            this.shape = shape;
            this.count = count;
        }
    }

    [Serializable]
    public class NetBuildPhaseConfig
    {
        public int phaseIndex;
        public string phaseTitle;
        public string phaseDescription;
        public int platformCount;
        public List<ShapeRequirement> required = new List<ShapeRequirement>();
        public List<ShapeRequirement> decoys = new List<ShapeRequirement>();

        public int TotalRequired
        {
            get
            {
                int total = 0;
                if (required != null)
                {
                    for (int i = 0; i < required.Count; i++) total += required[i].count;
                }
                return total;
            }
        }

        public int TotalDecoys
        {
            get
            {
                int total = 0;
                if (decoys != null)
                {
                    for (int i = 0; i < decoys.Count; i++) total += decoys[i].count;
                }
                return total;
            }
        }

        public int TotalNets => TotalRequired + TotalDecoys;
    }

    public static class NetBuildHelper
    {
        public static NetShapeType ToNetShapeType(NetBuildShape shape)
        {
            switch (shape)
            {
                case NetBuildShape.Balok: return NetShapeType.Cuboid;
                case NetBuildShape.Tabung: return NetShapeType.Cylinder;
                case NetBuildShape.Kerucut: return NetShapeType.Cone;
                case NetBuildShape.Prisma: return NetShapeType.TriangularPrism;
                case NetBuildShape.Kubus: return NetShapeType.Cube;
                case NetBuildShape.Limas: return NetShapeType.SquarePyramid;
                default: return NetShapeType.Cuboid;
            }
        }

        public static string GetShapeDisplayName(NetBuildShape shape)
        {
            switch (shape)
            {
                case NetBuildShape.Balok: return "Balok";
                case NetBuildShape.Tabung: return "Tabung";
                case NetBuildShape.Kerucut: return "Kerucut";
                case NetBuildShape.Prisma: return "Prisma Segitiga";
                case NetBuildShape.Kubus: return "Kubus";
                case NetBuildShape.Limas: return "Limas Segiempat";
                default: return "Bangun Ruang";
            }
        }

        public static Color GetShapeColor(NetBuildShape shape)
        {
            switch (shape)
            {
                case NetBuildShape.Balok: return new Color(1.0f, 0.55f, 0.15f, 1f);     // Orange / Balok
                case NetBuildShape.Tabung: return new Color(0.15f, 0.85f, 1.0f, 1f);    // Cyan / Tabung
                case NetBuildShape.Kerucut: return new Color(1.0f, 0.85f, 0.15f, 1f);   // Yellow / Kerucut
                case NetBuildShape.Prisma: return new Color(0.95f, 0.25f, 0.45f, 1f);   // Magenta / Prisma
                case NetBuildShape.Kubus: return new Color(0.65f, 0.35f, 1.0f, 1f);     // Purple / Kubus (Pengecoh)
                case NetBuildShape.Limas: return new Color(0.25f, 0.90f, 0.45f, 1f);    // Green / Limas (Pengecoh)
                default: return Color.white;
            }
        }
    }
}
