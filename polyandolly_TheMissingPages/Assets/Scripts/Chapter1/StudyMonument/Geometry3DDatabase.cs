using System.Collections.Generic;
using UnityEngine;
using Chapter2.CapsuleRide;

namespace Chapter1.StudyMonument
{
    /// <summary>
    /// Model data ensiklopedia untuk bangun ruang 3 dimensi (Chapter 2).
    /// </summary>
    public struct ShapeData3D
    {
        public BangunRuangType type;
        public string displayName;
        public string categoryName;
        public string subtitle;
        public string characteristics;
        public string formulas;
        public Color themeColor;

        public ShapeData3D(
            BangunRuangType type,
            string displayName,
            string categoryName,
            string subtitle,
            string characteristics,
            string formulas,
            Color themeColor)
        {
            this.type = type;
            this.displayName = displayName;
            this.categoryName = categoryName;
            this.subtitle = subtitle;
            this.characteristics = characteristics;
            this.formulas = formulas;
            this.themeColor = themeColor;
        }
    }

    /// <summary>
    /// Database statis ensiklopedia 7 jenis bangun ruang 3D untuk Chapter 2 Revisi.
    /// Dibagi menjadi 3 kategori:
    /// Tab 0: Bangun Ruang Sisi Datar (Kubus, Balok, Prisma Segitiga)
    /// Tab 1: Bangun Ruang Sisi Lengkung (Bola, Tabung, Kerucut)
    /// Tab 2: Bangun Ruang Khusus / Donut (Torus)
    /// </summary>
    public static class Geometry3DDatabase
    {
        private static readonly Dictionary<BangunRuangType, ShapeData3D> _database = new Dictionary<BangunRuangType, ShapeData3D>();
        private static readonly List<BangunRuangType>[] _shapesByTab = new List<BangunRuangType>[3];

        static Geometry3DDatabase()
        {
            for (int i = 0; i < 3; i++)
            {
                _shapesByTab[i] = new List<BangunRuangType>();
            }

            // === TAB 0: SISI DATAR ===
            Register(0, new ShapeData3D(
                BangunRuangType.Kubus,
                "KUBUS",
                "BANGUN RUANG SISI DATAR",
                "Bangun Ruang Beraturan dengan 6 Sisi Persegi Kongruen",
                "• 6 Sisi berbentuk persegi yang kongruen (sama besar)\n• 12 Rusuk sama panjang\n• 8 Titik sudut siku-siku (90°)\n• 12 Diagonal bidang & 4 diagonal ruang sama panjang",
                "Volume = s³ (s × s × s)\nLuas Permukaan = 6 × s²\nTotal Panjang Rusuk = 12 × s",
                BangunRuangMetadata.GetTemplateColor(BangunRuangType.Kubus)
            ));

            Register(0, new ShapeData3D(
                BangunRuangType.Balok,
                "BALOK",
                "BANGUN RUANG SISI DATAR",
                "Bangun Kotak 3 Dimensi dengan Pasangan Sisi Kongruen",
                "• 6 Sisi persegi panjang dengan 3 pasang sisi berhadapan kongruen\n• 12 Rusuk terbagi menjadi 4 panjang (p), 4 lebar (l), 4 tinggi (t)\n• 8 Titik sudut siku-siku\n• 4 Diagonal ruang sama panjang",
                "Volume = p × l × t\nLuas Permukaan = 2 × (p·l + p·t + l·t)\nTotal Panjang Rusuk = 4 × (p + l + t)",
                BangunRuangMetadata.GetTemplateColor(BangunRuangType.Balok)
            ));

            Register(0, new ShapeData3D(
                BangunRuangType.Prisma,
                "PRISMA SEGITIGA",
                "BANGUN RUANG SISI DATAR",
                "Bangun Ruang dengan Alas dan Tutup Segitiga Kongruen",
                "• 2 Bidang datar sejajar berbentuk segitiga identik (alas & tutup)\n• 3 Dinding tegak berbentuk persegi panjang\n• 9 Rusuk (3 rusuk tegak, 6 rusuk alas & tutup)\n• 6 Titik sudut",
                "Volume = Luas Alas × tinggi = (½ × a × t_segitiga) × t_prisma\nLuas Permukaan = (2 × Luas Alas) + (Keliling Alas × t_prisma)",
                BangunRuangMetadata.GetTemplateColor(BangunRuangType.Prisma)
            ));

            // === TAB 1: SISI LENGKUNG ===
            Register(1, new ShapeData3D(
                BangunRuangType.Bola,
                "BOLA",
                "BANGUN RUANG SISI LENGKUNG",
                "Bangun Ruang Berjarak Konstan dari Satu Titik Pusat",
                "• 1 Sisi lengkung tertutup menyeluruh tanpa sudut maupun rusuk\n• Jarak seluruh titik pada permukaan ke titik pusat selalu sama (r)\n• Memiliki simetri lipat dan putar tak berhingga",
                "Volume = 4/3 × π × r³\nLuas Permukaan = 4 × π × r²",
                BangunRuangMetadata.GetTemplateColor(BangunRuangType.Bola)
            ));

            Register(1, new ShapeData3D(
                BangunRuangType.Tabung,
                "TABUNG (SILINDER)",
                "BANGUN RUANG SISI LENGKUNG",
                "Bangun Ruang Dua Lingkaran Sejajar dan Selimut Lengkung",
                "• 2 Bidang datar sejajar berbentuk lingkaran kongruen (alas & tutup)\n• 1 Bidang lengkung tertutup sebagai selimut tabung\n• 2 Rusuk lengkung tanpa titik sudut",
                "Volume = π × r² × t\nLuas Selimut = 2 × π × r × t\nLuas Permukaan = 2 × π × r × (r + t)",
                BangunRuangMetadata.GetTemplateColor(BangunRuangType.Tabung)
            ));

            Register(1, new ShapeData3D(
                BangunRuangType.Kerucut,
                "KERUCUT",
                "BANGUN RUANG SISI LENGKUNG",
                "Bangun Ruang Limas Berpenampang Lingkaran Menuju Titik Puncak",
                "• 1 Alas datar berbentuk lingkaran\n• 1 Selimut lengkung yang mengerucut runcing ke 1 titik puncak\n• 1 Rusuk lengkung & 1 titik puncak (bukan titik sudut)",
                "Volume = 1/3 × π × r² × t\nLuas Selimut = π × r × s (s = garis pelukis = √(r² + t²))\nLuas Permukaan = π × r × (r + s)",
                BangunRuangMetadata.GetTemplateColor(BangunRuangType.Kerucut)
            ));

            // === TAB 2: PIRAMIDA / LIMAS ===
            Register(2, new ShapeData3D(
                BangunRuangType.Limas,
                "LIMAS SEGIEMPAT",
                "BANGUN RUANG SISI DATAR",
                "Bangun Ruang Berpuncak dengan Alas Persegi Datar",
                "• 1 Bidang datar persegi sebagai alas\n• 4 Bidang tegak segitiga kongruen yang bertemu di 1 titik puncak\n• 8 Rusuk (4 rusuk alas, 4 rusuk tegak)\n• 5 Titik sudut (4 titik sudut alas, 1 titik puncak)",
                "Volume = 1/3 × Luas Alas × t\nLuas Permukaan = Luas Alas + (4 × Luas Segitiga Tegak)\nTotal Panjang Rusuk = (4 × s) + (4 × rusuk tegak)",
                BangunRuangMetadata.GetTemplateColor(BangunRuangType.Limas)
            ));
        }

        private static void Register(int tabIndex, ShapeData3D data)
        {
            _database[data.type] = data;
            _shapesByTab[tabIndex].Add(data.type);
        }

        public static ShapeData3D GetData(BangunRuangType type)
        {
            if (_database.TryGetValue(type, out var data))
            {
                return data;
            }
            return new ShapeData3D(type, type.ToString(), "BANGUN RUANG", "", "", "", Color.white);
        }

        public static List<BangunRuangType> GetShapesByTab(int tabIndex)
        {
            if (tabIndex >= 0 && tabIndex < _shapesByTab.Length)
            {
                return _shapesByTab[tabIndex];
            }
            return new List<BangunRuangType>();
        }
    }
}
