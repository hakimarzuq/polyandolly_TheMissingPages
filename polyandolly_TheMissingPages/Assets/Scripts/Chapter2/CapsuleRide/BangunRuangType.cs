using System;
using UnityEngine;

namespace Chapter2.CapsuleRide
{
    /// <summary>
    /// 7 Jenis Bangun Ruang 3D untuk Chapter 2.
    /// </summary>
    public enum BangunRuangType
    {
        Kubus,      // Cube (Trip 1)
        Balok,      // Cuboid / Rectangular Beam (Trip 2)
        Bola,       // Sphere (Trip 1)
        Tabung,     // Cylinder (Trip 2)
        Kerucut,    // Cone (Trip 1)
        Prisma,     // Triangular Prism (Trip 2)
        Torus,      // Torus / Donut (Legacy)
        Limas       // Square Pyramid
    }

    /// <summary>
    /// Metadata helper untuk nama bahasa Indonesia, simbol ringkas, path FBX resmi, dan skala/rotasi standar.
    /// </summary>
    public static class BangunRuangMetadata
    {
        public static string GetIndonesianName(BangunRuangType type)
        {
            switch (type)
            {
                case BangunRuangType.Kubus: return "KUBUS";
                case BangunRuangType.Balok: return "BALOK";
                case BangunRuangType.Bola: return "BOLA";
                case BangunRuangType.Tabung: return "TABUNG";
                case BangunRuangType.Kerucut: return "KERUCUT";
                case BangunRuangType.Prisma: return "PRISMA SEGITIGA";
                case BangunRuangType.Torus: return "TORUS";
                case BangunRuangType.Limas: return "LIMAS SEGI EMPAT";
                default: return type.ToString().ToUpperInvariant();
            }
        }

        public static string GetEnglishName(BangunRuangType type)
        {
            switch (type)
            {
                case BangunRuangType.Kubus: return "Cube";
                case BangunRuangType.Balok: return "Cuboid";
                case BangunRuangType.Bola: return "Sphere";
                case BangunRuangType.Tabung: return "Cylinder";
                case BangunRuangType.Kerucut: return "Cone";
                case BangunRuangType.Prisma: return "Triangular Prism";
                case BangunRuangType.Torus: return "Torus";
                case BangunRuangType.Limas: return "Square Pyramid";
                default: return type.ToString();
            }
        }

        public static string GetSymbol(BangunRuangType type)
        {
            switch (type)
            {
                case BangunRuangType.Kubus: return "[#]";
                case BangunRuangType.Balok: return "[=]";
                case BangunRuangType.Bola: return "[O]";
                case BangunRuangType.Tabung: return "[||]";
                case BangunRuangType.Kerucut: return "[^]";
                case BangunRuangType.Prisma: return "[/\\\\]";
                case BangunRuangType.Torus: return "(@)";
                case BangunRuangType.Limas: return "[/\\\\]";
                default: return "[*]";
            }
        }

        public static string GetFbxAssetPath(BangunRuangType type)
        {
            switch (type)
            {
                case BangunRuangType.Kubus: return "Assets/Assets/Prefabs/BangunRuang/Kubus.fbx";
                case BangunRuangType.Balok: return "Assets/Assets/Prefabs/BangunRuang/Balok.fbx";
                case BangunRuangType.Bola: return "Assets/Assets/Prefabs/BangunRuang/Bola.fbx";
                case BangunRuangType.Tabung: return "Assets/Assets/Prefabs/BangunRuang/Tabung.fbx";
                case BangunRuangType.Kerucut: return "Assets/Assets/Prefabs/BangunRuang/Kerucut.fbx";
                case BangunRuangType.Prisma: return "Assets/Assets/Prefabs/BangunRuang/Prisma.fbx";
                case BangunRuangType.Torus: return "Assets/Assets/Prefabs/BangunRuang/Torus.fbx";
                case BangunRuangType.Limas: return "Assets/Assets/Prefabs/BangunRuang/Limas.fbx";
                default: return "";
            }
        }

        /// <summary>
        /// Mengembalikan skala lokal standar yang mempertahankan aspek rasio asli dari FBX.
        /// Balok memiliki aspek rasio asli (2.0, 0.5, 1.0) sehingga berbentuk balok persegi panjang (bukan kubus).
        /// </summary>
        public static Vector3 GetDefaultLocalScale(BangunRuangType type)
        {
            switch (type)
            {
                case BangunRuangType.Balok:
                    // Proporsi Balok 3D yang tebal, kokoh, dan jelas terlihat sebagai balok persegi panjang (bukan lempengan tipis)
                    return new Vector3(1.05f, 0.68f, 0.68f);
                case BangunRuangType.Torus:
                    return Vector3.one * 0.65f;
                default:
                    return Vector3.one * 0.72f;
            }
        }

        /// <summary>
        /// Mengembalikan rotasi lokal standar untuk orientasi bangun ruang di lintasan.
        /// Torus berotasi X = 90 derajat agar berdiri tegak menghadap arah datangnya kapsul.
        /// </summary>
        public static Quaternion GetDefaultLocalRotation(BangunRuangType type)
        {
            switch (type)
            {
                case BangunRuangType.Torus:
                    return Quaternion.Euler(90f, 0f, 0f);
                case BangunRuangType.Limas:
                    return Quaternion.Euler(90f, 45f, 0f);
                default:
                    return Quaternion.identity;
            }
        }

        public static string GetCharacteristicClue(BangunRuangType type)
        {
            switch (type)
            {
                case BangunRuangType.Kubus: return "6 sisi persegi sama besar & 12 rusuk sama panjang";
                case BangunRuangType.Balok: return "6 sisi persegi panjang berhadapan identik & 12 rusuk";
                case BangunRuangType.Bola: return "1 sisi lengkung kontinu tanpa titik sudut";
                case BangunRuangType.Tabung: return "2 alas lingkaran identik sejajar & selimut lengkung";
                case BangunRuangType.Kerucut: return "1 alas lingkaran & selimut runcing berpuncak";
                case BangunRuangType.Prisma: return "2 alas segitiga identik sejajar & 3 dinding tegak";
                case BangunRuangType.Torus: return "Donut melingkar dengan lubang simetris di tengah";
                case BangunRuangType.Limas: return "1 alas segiempat & 4 dinding tegak segitiga berpuncak";
                default: return "";
            }
        }

        public static Color GetTemplateColor(BangunRuangType type)
        {
            switch (type)
            {
                case BangunRuangType.Kubus: return new Color(0.978f, 0.584f, 0.584f, 1.0f); // Salmon Red
                case BangunRuangType.Balok: return new Color(0.424f, 0.665f, 0.955f, 1.0f); // Soft Blue
                case BangunRuangType.Bola: return new Color(0.955f, 0.485f, 0.701f, 1.0f); // Pink
                case BangunRuangType.Tabung: return new Color(0.735f, 0.537f, 0.931f, 1.0f); // Purple
                case BangunRuangType.Kerucut: return new Color(0.955f, 0.626f, 0.424f, 1.0f); // Orange
                case BangunRuangType.Prisma: return new Color(0.349f, 0.881f, 0.665f, 1.0f); // Mint Green
                case BangunRuangType.Torus: return new Color(0.349f, 0.906f, 0.854f, 1.0f); // Cyan / Teal
                case BangunRuangType.Limas: return new Color(0.980f, 0.820f, 0.220f, 1.0f); // Amber / Golden Yellow
                default: return Color.white;
            }
        }
    }
}
