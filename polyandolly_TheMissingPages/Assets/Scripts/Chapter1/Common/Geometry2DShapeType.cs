using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter1.Common
{
    /// <summary>
    /// Kategori keluarga geometri bangun datar pada Chapter 1 Revisi.
    /// </summary>
    public enum ShapeFamily2D
    {
        CircleAndCurves, // Keluarga Lingkaran & Kurva Lengkung (ditambah Segi Lima)
        Triangle,        // Keluarga Segitiga (3 sisi)
        Quadrilateral,   // Keluarga Segi Empat (4 sisi)
        Mix              // Campuran seluruh keluarga bangun datar
    }

    /// <summary>
    /// 17 Jenis Bangun Datar Geometri pada Glass Bridge Challenge Chapter 1 Revisi.
    /// </summary>
    public enum Geometry2DShapeType
    {
        // Keluarga Lingkaran & Kurva Lengkung (Fase 1)
        Circle,              // Lingkaran
        Ellipse,             // Elips
        Oval,                // Oval
        Annulus,             // Anulus (Cincin)
        Pentagon,            // Segi Lima (Pengganti Segitiga Reuleaux)

        // Keluarga Segitiga (Fase 2)
        EquilateralTriangle, // Segitiga Sama Sisi
        IsoscelesTriangle,   // Segitiga Sama Kaki
        ScaleneTriangle,     // Segitiga Sembarang
        RightTriangle,       // Segitiga Siku-Siku
        AcuteTriangle,       // Segitiga Lancip
        ObtuseTriangle,      // Segitiga Tumpul

        // Keluarga Segi Empat (Fase 3)
        Square,              // Persegi
        Rectangle,           // Persegi Panjang
        Rhombus,             // Belah Ketupat
        Parallelogram,       // Jajar Genjang
        Trapezoid,           // Trapesium
        Kite                 // Layang-Layang
    }

    /// <summary>
    /// Informasi edukatif dan matematis untuk tiap bangun datar.
    /// </summary>
    [Serializable]
    public class ShapeData2D
    {
        public Geometry2DShapeType shapeType;
        public ShapeFamily2D family;
        public string displayName;
        public string subtitle;
        public int sideCount;
        public string mathematicalProperties;
        public string formulaDescription;
        public Color themeColor;

        public ShapeData2D(
            Geometry2DShapeType type,
            ShapeFamily2D fam,
            string name,
            string sub,
            int sides,
            string props,
            string formula,
            Color col)
        {
            shapeType = type;
            family = fam;
            displayName = name;
            subtitle = sub;
            sideCount = sides;
            mathematicalProperties = props;
            formulaDescription = formula;
            themeColor = col;
        }
    }

    // =========================================================================
    // INI REVISI DARI DOSEN, JANGAN DIUBAH!
    // Daftar bangun datar aktif Chapter 1 Revisi (Segitiga Sembarang & Layang-Layang dihapus,
    // otomatis tidak muncul di Fase 2, Fase 3, maupun Fase 4) beserta palet warna non-ungu/non-pink.
    // =========================================================================

    /// <summary>
    /// 12 Bangun Datar Geometri aktif pada Glass Bridge Challenge Chapter 1 Revisi (revisi dosen).
    /// </summary>
    public static class Geometry2DDatabase
    {
        private static readonly Dictionary<Geometry2DShapeType, ShapeData2D> _database = new Dictionary<Geometry2DShapeType, ShapeData2D>();

        static Geometry2DDatabase()
        {
            RebuildDatabase();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void RebuildDatabase()
        {
            _database.Clear();
            // INI REVISI DARI DOSEN, JANGAN DIUBAH!
            // === KELUARGA LINGKARAN & KURVA LENGKUNG (FASE 1) ===
            // Palet 5 Warna: #8ecae6 (SkyBlue), #219ebc (TealBlue), #023047 (DeepNavy), #ffb703 (AmberGold), #fb8500 (UtOrange)
            Register(new ShapeData2D(
                Geometry2DShapeType.Circle,
                ShapeFamily2D.CircleAndCurves,
                "Lingkaran",
                "Bangun Lengkung Berjarak Konstan",
                1,
                "• 1 Sisi lengkung tertutup sempurna\n• Jarak titik pusat ke keliling selalu sama (r)\n• Simetri lipat & putar tak hingga",
                "Keliling = 2 × π × r | Luas = π × r²",
                new Color(0.557f, 0.792f, 0.902f, 1f) // #8ecae6 Sky Blue
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Ellipse,
                ShapeFamily2D.CircleAndCurves,
                "Elips",
                "Kurva Tertutup dengan Dua Titik Fokus",
                1,
                "• Memiliki sumbu mayor (panjang) dan sumbu minor (pendek)\n• Jumlah jarak dari sembarang titik pada elips ke 2 titik fokus konstan\n• 2 Sumbu simetri lipat dan 2 simetri putar",
                "Luas = π × a × b (a: jari-jari mayor, b: jari-jari minor)",
                new Color(0.129f, 0.620f, 0.737f, 1f) // #219ebc Teal Blue
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Oval,
                ShapeFamily2D.CircleAndCurves,
                "Oval",
                "Bentuk Lonjong Asimetris Menyerupai Telur",
                1,
                "• Kurva lengkung mulus dengan kelengkungan tidak seragam\n• Satu ujung kurva lebih cembung/lebar dibandingkan ujung lainnya\n• Memiliki 1 sumbu simetri utama",
                "Bangun lengkung dengan kelengkungan bertingkat",
                new Color(1.000f, 0.718f, 0.012f, 1f) // #ffb703 Amber Gold
            ));

            // Catatan: Cincin (Annulus) dan Segi Lima (Pentagon) dihapus dari Fase 1 sesuai permintaan desain.

            // === KELUARGA SEGITIGA (FASE 2) ===
            // Catatan (INI REVISI DARI DOSEN, JANGAN DIUBAH!): Segitiga Sembarang (ScaleneTriangle) & Lancip dihapus.
            Register(new ShapeData2D(
                Geometry2DShapeType.EquilateralTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Sama Sisi",
                "Segitiga dengan 3 Sisi & 3 Sudut Identik",
                3,
                "• Ketiga sisinya sama panjang (a = b = c)\n• Ketiga sudutnya sama besar yaitu 60°\n• Memiliki 3 sumbu simetri lipat & putar",
                "Keliling = 3 × s | Luas = (s² × √3) / 4",
                new Color(0.129f, 0.620f, 0.737f, 1f) // #219ebc Teal Blue
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.IsoscelesTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Sama Kaki",
                "Segitiga dengan 2 Kaki Sisi Sama Panjang",
                3,
                "• Memiliki sepasang sisi sama panjang\n• Memiliki 2 sudut alas yang sama besar\n• Memiliki 1 sumbu simetri lipat vertikal",
                "Keliling = 2 × kaki + alas | Luas = ½ × alas × tinggi",
                new Color(1.000f, 0.718f, 0.012f, 1f) // #ffb703 Amber Gold
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.RightTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Siku-Siku",
                "Segitiga Memiliki Sudut Tegak 90°",
                3,
                "• Memiliki 1 sudut siku-siku sebesar 90°\n• Sisi di hadapan sudut siku-siku disebut hipotenusa (miring)\n• Berlaku Teorema Pythagoras: a² + b² = c²",
                "Luas = ½ × alas × tinggi tegak",
                new Color(0.557f, 0.792f, 0.902f, 1f) // #8ecae6 Sky Blue
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.ObtuseTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Tumpul",
                "Segitiga Memiliki 1 Sudut Melebihi 90°",
                3,
                "• Memiliki 1 sudut tumpul (> 90° dan < 180°)\n• Dua sudut lainnya berupa sudut lancip (< 90°)\n• Tinggi segitiga ditarik tegak lurus ke perpanjangan alas",
                "Keliling = a + b + c | Luas = ½ × alas × tinggi",
                new Color(0.984f, 0.522f, 0.000f, 1f) // #fb8500 Ut Orange
            ));

            // === KELUARGA SEGI EMPAT (FASE 3) ===
            // Catatan (INI REVISI DARI DOSEN, JANGAN DIUBAH!): Layang-Layang (Kite) dihapus dari Fase 3 & Fase 4.
            Register(new ShapeData2D(
                Geometry2DShapeType.Square,
                ShapeFamily2D.Quadrilateral,
                "Persegi",
                "Bujur Sangkar (Segi Empat Beraturan 4 Sisi Sama)",
                4,
                "• 4 Sisi sama panjang dan 4 sudut siku-siku (90°)\n• 2 Diagonal sama panjang dan berpotongan tegak lurus\n• 4 Sumbu simetri lipat dan simetri putar tingkat 4",
                "Keliling = 4 × s | Luas = s²",
                new Color(0.557f, 0.792f, 0.902f, 1f) // #8ecae6 Sky Blue
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Rectangle,
                ShapeFamily2D.Quadrilateral,
                "Persegi Panjang",
                "Segi Empat dengan 2 Pasang Sisi Sejajar",
                4,
                "• Sisi yang berhadapan sejajar dan sama panjang (p & l)\n• Keempat sudutnya adalah sudut siku-siku (90°)\n• Memiliki 2 sumbu simetri lipat dan 2 simetri putar",
                "Keliling = 2 × (p + l) | Luas = p × l",
                new Color(0.129f, 0.620f, 0.737f, 1f) // #219ebc Teal Blue
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Rhombus,
                ShapeFamily2D.Quadrilateral,
                "Belah Ketupat",
                "Segi Empat 4 Sisi Sama & Diagonal Tegak Lurus",
                4,
                "• Keempat sisinya sama panjang\n• Sudut yang berhadapan sama besar\n• Diagonal membagi dua saling tegak lurus (90°)",
                "Keliling = 4 × s | Luas = ½ × d1 × d2",
                new Color(1.000f, 0.718f, 0.012f, 1f) // #ffb703 Amber Gold
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Parallelogram,
                ShapeFamily2D.Quadrilateral,
                "Jajar Genjang",
                "Segi Empat dengan Sisi Berhadapan Sejajar",
                4,
                "• Sisi berhadapan sejajar dan sama panjang\n• Sudut yang berhadapan sama besar\n• Tidak memiliki sumbu simetri lipat, memiliki simetri putar tingkat 2",
                "Keliling = 2 × (a + b) | Luas = alas × tinggi",
                new Color(0.008f, 0.188f, 0.278f, 1f) // #023047 Deep Navy
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Trapezoid,
                ShapeFamily2D.Quadrilateral,
                "Trapesium",
                "Segi Empat Memiliki Tepat 1 Pasang Sisi Sejajar",
                4,
                "• Memiliki sepasang sisi yang saling sejajar (alas atas & bawah)\n• Sisi yang tidak sejajar disebut kaki trapesium\n• Jumlah sudut yang berdekatan di antara sisi sejajar adalah 180°",
                "Keliling = a + b + c + d | Luas = ½ × (a + b) × t",
                new Color(0.984f, 0.522f, 0.000f, 1f) // #fb8500 Ut Orange
            ));
        }

        private static void Register(ShapeData2D data)
        {
            _database[data.shapeType] = data;
        }

        public static ShapeData2D GetData(Geometry2DShapeType type)
        {
            if (_database.TryGetValue(type, out var data)) return data;
            return _database[Geometry2DShapeType.Square];
        }

        public static string GetName(Geometry2DShapeType type)
        {
            return GetData(type).displayName;
        }

        public static List<Geometry2DShapeType> GetShapesByFamily(ShapeFamily2D family)
        {
            List<Geometry2DShapeType> list = new List<Geometry2DShapeType>();
            if (family == ShapeFamily2D.Mix)
            {
                foreach (var kvp in _database)
                {
                    list.Add(kvp.Key);
                }
                return list;
            }

            foreach (var kvp in _database)
            {
                if (kvp.Value.family == family)
                {
                    list.Add(kvp.Key);
                }
            }
            return list;
        }

        /// <summary>
        /// Menghasilkan titik-titik koordinat 2D (dalam jangkauan radius -0.85 s/d +0.85) untuk dirender sebagai garis neon.
        /// </summary>
        public static Vector2[] Generate2DOutlinePoints(Geometry2DShapeType type, float radius = 0.85f)
        {
            switch (type)
            {
                case Geometry2DShapeType.Circle:
                    return GenerateCirclePoints(36, radius, radius);

                case Geometry2DShapeType.Ellipse:
                    return GenerateCirclePoints(36, radius * 1.0f, radius * 0.55f);

                case Geometry2DShapeType.Oval:
                    return GenerateOvalPoints(36, radius);

                case Geometry2DShapeType.Annulus:
                    return GenerateAnnulusPoints(32, radius);

                case Geometry2DShapeType.Pentagon:
                    return GenerateRegularPolygonPoints(5, radius, -90f);

                case Geometry2DShapeType.EquilateralTriangle:
                    return GenerateRegularPolygonPoints(3, radius, -90f);

                case Geometry2DShapeType.IsoscelesTriangle:
                    return new Vector2[]
                    {
                        new Vector2(0f, radius),
                        new Vector2(radius * 0.55f, -radius * 0.85f),
                        new Vector2(-radius * 0.55f, -radius * 0.85f),
                        new Vector2(0f, radius)
                    };

                case Geometry2DShapeType.ScaleneTriangle:
                    return new Vector2[]
                    {
                        new Vector2(-radius * 0.25f, radius * 0.95f),
                        new Vector2(radius * 0.95f, -radius * 0.6f),
                        new Vector2(-radius * 0.85f, -radius * 0.85f),
                        new Vector2(-radius * 0.25f, radius * 0.95f)
                    };

                case Geometry2DShapeType.RightTriangle:
                    return new Vector2[]
                    {
                        new Vector2(-radius * 0.75f, radius * 0.85f),
                        new Vector2(radius * 0.85f, -radius * 0.75f),
                        new Vector2(-radius * 0.75f, -radius * 0.75f),
                        new Vector2(-radius * 0.75f, radius * 0.85f)
                    };

                case Geometry2DShapeType.AcuteTriangle:
                    return new Vector2[]
                    {
                        new Vector2(radius * 0.1f, radius * 0.9f),
                        new Vector2(radius * 0.8f, -radius * 0.7f),
                        new Vector2(-radius * 0.75f, -radius * 0.75f),
                        new Vector2(radius * 0.1f, radius * 0.9f)
                    };

                case Geometry2DShapeType.ObtuseTriangle:
                    return new Vector2[]
                    {
                        new Vector2(-radius * 0.65f, radius * 0.25f),
                        new Vector2(radius * 0.95f, -radius * 0.65f),
                        new Vector2(-radius * 0.95f, -radius * 0.65f),
                        new Vector2(-radius * 0.65f, radius * 0.25f)
                    };

                case Geometry2DShapeType.Square:
                    return new Vector2[]
                    {
                        new Vector2(-radius * 0.75f, radius * 0.75f),
                        new Vector2(radius * 0.75f, radius * 0.75f),
                        new Vector2(radius * 0.75f, -radius * 0.75f),
                        new Vector2(-radius * 0.75f, -radius * 0.75f),
                        new Vector2(-radius * 0.75f, radius * 0.75f)
                    };

                case Geometry2DShapeType.Rectangle:
                    return new Vector2[]
                    {
                        new Vector2(-radius * 0.9f, radius * 0.5f),
                        new Vector2(radius * 0.9f, radius * 0.5f),
                        new Vector2(radius * 0.9f, -radius * 0.5f),
                        new Vector2(-radius * 0.9f, -radius * 0.5f),
                        new Vector2(-radius * 0.9f, radius * 0.5f)
                    };

                case Geometry2DShapeType.Rhombus:
                    return new Vector2[]
                    {
                        new Vector2(0f, radius * 0.95f),
                        new Vector2(radius * 0.65f, 0f),
                        new Vector2(0f, -radius * 0.95f),
                        new Vector2(-radius * 0.65f, 0f),
                        new Vector2(0f, radius * 0.95f)
                    };

                case Geometry2DShapeType.Parallelogram:
                    return new Vector2[]
                    {
                        new Vector2(-radius * 0.45f, radius * 0.55f),
                        new Vector2(radius * 0.9f, radius * 0.55f),
                        new Vector2(radius * 0.45f, -radius * 0.55f),
                        new Vector2(-radius * 0.9f, -radius * 0.55f),
                        new Vector2(-radius * 0.45f, radius * 0.55f)
                    };

                case Geometry2DShapeType.Trapezoid:
                    return new Vector2[]
                    {
                        new Vector2(-radius * 0.45f, radius * 0.6f),
                        new Vector2(radius * 0.45f, radius * 0.6f),
                        new Vector2(radius * 0.9f, -radius * 0.6f),
                        new Vector2(-radius * 0.9f, -radius * 0.6f),
                        new Vector2(-radius * 0.45f, radius * 0.6f)
                    };

                case Geometry2DShapeType.Kite:
                    return new Vector2[]
                    {
                        new Vector2(0f, radius * 0.95f),
                        new Vector2(radius * 0.65f, radius * 0.2f),
                        new Vector2(0f, -radius * 0.95f),
                        new Vector2(-radius * 0.65f, radius * 0.2f),
                        new Vector2(0f, radius * 0.95f)
                    };

                default:
                    return GenerateCirclePoints(36, radius, radius);
            }
        }

        private static Vector2[] GenerateCirclePoints(int segments, float rx, float ry)
        {
            Vector2[] points = new Vector2[segments + 1];
            float step = (Mathf.PI * 2f) / segments;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * step;
                points[i] = new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry);
            }
            return points;
        }

        private static Vector2[] GenerateOvalPoints(int segments, float radius)
        {
            Vector2[] points = new Vector2[segments + 1];
            float step = (Mathf.PI * 2f) / segments;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * step;
                // Oval egg modulation: bagian atas sedikit lebih ramping daripada bagian bawah
                float r = radius * (1f - 0.25f * Mathf.Sin(angle));
                points[i] = new Vector2(Mathf.Cos(angle) * r * 0.75f, Mathf.Sin(angle) * r);
            }
            return points;
        }

        private static Vector2[] GenerateAnnulusPoints(int segments, float outerR)
        {
            // Menghasilkan loop luar + penghubung ke loop dalam untuk visualisasi cincin
            float innerR = outerR * 0.45f;
            List<Vector2> pts = new List<Vector2>();

            // Lingkaran luar
            for (int i = 0; i <= segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                pts.Add(new Vector2(Mathf.Cos(a) * outerR, Mathf.Sin(a) * outerR));
            }
            // Lingkaran dalam
            for (int i = 0; i <= segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                pts.Add(new Vector2(Mathf.Cos(a) * innerR, Mathf.Sin(a) * innerR));
            }

            return pts.ToArray();
        }

        private static Vector2[] GenerateRegularPolygonPoints(int sides, float radius, float startAngleDeg)
        {
            Vector2[] points = new Vector2[sides + 1];
            float step = 360f / sides;
            for (int i = 0; i <= sides; i++)
            {
                float rad = (startAngleDeg + i * step) * Mathf.Deg2Rad;
                points[i] = new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);
            }
            return points;
        }
    }
}
