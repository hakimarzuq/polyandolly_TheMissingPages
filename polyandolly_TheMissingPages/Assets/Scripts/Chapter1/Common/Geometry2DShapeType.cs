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

    /// <summary>
    /// Database statis untuk 17 bangun datar dan pembuat koordinat 2D untuk visualisasi mesh neon di ubin kaca.
    /// </summary>
    public static class Geometry2DDatabase
    {
        private static readonly Dictionary<Geometry2DShapeType, ShapeData2D> _database = new Dictionary<Geometry2DShapeType, ShapeData2D>();

        static Geometry2DDatabase()
        {
            // === KELUARGA LINGKARAN & KURVA LENGKUNG (FASE 1) ===
            Register(new ShapeData2D(
                Geometry2DShapeType.Circle,
                ShapeFamily2D.CircleAndCurves,
                "Lingkaran",
                "Bangun Lengkung Berjarak Konstan",
                1,
                "• 1 Sisi lengkung tertutup sempurna\n• Jarak titik pusat ke keliling selalu sama (r)\n• Simetri lipat & putar tak hingga",
                "Keliling = 2 × π × r | Luas = π × r²",
                new Color(0.2f, 0.85f, 1.0f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Ellipse,
                ShapeFamily2D.CircleAndCurves,
                "Elips",
                "Kurva Tertutup dengan Dua Titik Fokus",
                1,
                "• Memiliki sumbu mayor (panjang) dan sumbu minor (pendek)\n• Jumlah jarak dari sembarang titik pada elips ke 2 titik fokus konstan\n• 2 Sumbu simetri lipat dan 2 simetri putar",
                "Luas = π × a × b (a: jari-jari mayor, b: jari-jari minor)",
                new Color(0.3f, 0.95f, 0.8f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Oval,
                ShapeFamily2D.CircleAndCurves,
                "Oval",
                "Bentuk Lonjong Asimetris Menyerupai Telur",
                1,
                "• Kurva lengkung mulus dengan kelengkungan tidak seragam\n• Satu ujung kurva lebih cembung/lebar dibandingkan ujung lainnya\n• Memiliki 1 sumbu simetri utama",
                "Bangun lengkung dengan kelengkungan bertingkat",
                new Color(0.4f, 0.8f, 1.0f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Annulus,
                ShapeFamily2D.CircleAndCurves,
                "Anulus (Cincin)",
                "Bidang Dibatasi Dua Lingkaran Sepusat",
                2,
                "• Terdiri dari lingkaran luar (R) dan lubang lingkaran dalam (r)\n• Memiliki pusat koordinat yang sama (konsentris)\n• Simetri putar dan lipat tak hingga",
                "Luas = π × (R² - r²)",
                new Color(0.25f, 0.7f, 1.0f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Pentagon,
                ShapeFamily2D.CircleAndCurves,
                "Segi Lima (Pentagon)",
                "Poligon Beraturan 5 Sisi Sama Panjang",
                5,
                "• Memiliki 5 Sisi sama panjang dan 5 Titik sudut\n• Setiap sudut interior besarnya 108° (Total sudut = 540°)\n• Memiliki 5 Sumbu simetri lipat dan simetri putar tingkat 5",
                "Keliling = 5 × s | Luas ≈ 1.72 × s²",
                new Color(0.1f, 1.0f, 0.75f)
            ));

            // === KELUARGA SEGITIGA (FASE 2) ===
            Register(new ShapeData2D(
                Geometry2DShapeType.EquilateralTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Sama Sisi",
                "Segitiga dengan 3 Sisi & 3 Sudut Identik",
                3,
                "• Ketiga sisinya sama panjang (a = b = c)\n• Ketiga sudutnya sama besar yaitu 60°\n• Memiliki 3 sumbu simetri lipat & putar",
                "Keliling = 3 × s | Luas = (s² × √3) / 4",
                new Color(1.0f, 0.85f, 0.2f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.IsoscelesTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Sama Kaki",
                "Segitiga dengan 2 Kaki Sisi Sama Panjang",
                3,
                "• Memiliki sepasang sisi sama panjang\n• Memiliki 2 sudut alas yang sama besar\n• Memiliki 1 sumbu simetri lipat vertikal",
                "Keliling = 2 × kaki + alas | Luas = ½ × alas × tinggi",
                new Color(1.0f, 0.75f, 0.15f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.ScaleneTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Sembarang",
                "Segitiga dengan Ketiga Sisi Berbeda",
                3,
                "• Ketiga sisi memiliki panjang yang berbeda\n• Ketiga sudut memiliki ukuran derajat yang berbeda\n• Tidak memiliki sumbu simetri lipat",
                "Keliling = a + b + c | Luas = ½ × a × t",
                new Color(1.0f, 0.65f, 0.1f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.RightTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Siku-Siku",
                "Segitiga Memiliki Sudut Tegak 90°",
                3,
                "• Memiliki 1 sudut siku-siku sebesar 90°\n• Sisi di hadapan sudut siku-siku disebut hipotenusa (miring)\n• Berlaku Teorema Pythagoras: a² + b² = c²",
                "Luas = ½ × alas × tinggi tegak",
                new Color(1.0f, 0.55f, 0.15f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.AcuteTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Lancip",
                "Segitiga dengan Ketiga Sudut Kurang dari 90°",
                3,
                "• Seluruh sudut interiornya lancip (< 90°)\n• Total ketiga sudut tetap 180°\n• Pusat lingkaran luar terletak di dalam segitiga",
                "Keliling = a + b + c | Luas = ½ × alas × tinggi",
                new Color(1.0f, 0.9f, 0.3f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.ObtuseTriangle,
                ShapeFamily2D.Triangle,
                "Segitiga Tumpul",
                "Segitiga Memiliki 1 Sudut Melebihi 90°",
                3,
                "• Memiliki 1 sudut tumpul (> 90° dan < 180°)\n• Dua sudut lainnya berupa sudut lancip (< 90°)\n• Tinggi segitiga ditarik tegak lurus ke perpanjangan alas",
                "Keliling = a + b + c | Luas = ½ × alas × tinggi",
                new Color(1.0f, 0.45f, 0.1f)
            ));

            // === KELUARGA SEGI EMPAT (FASE 3) ===
            Register(new ShapeData2D(
                Geometry2DShapeType.Square,
                ShapeFamily2D.Quadrilateral,
                "Persegi (Bujur Sangkar)",
                "Segi Empat Beraturan 4 Sisi Sama",
                4,
                "• 4 Sisi sama panjang dan 4 sudut siku-siku (90°)\n• 2 Diagonal sama panjang dan berpotongan tegak lurus\n• 4 Sumbu simetri lipat dan simetri putar tingkat 4",
                "Keliling = 4 × s | Luas = s²",
                new Color(1.0f, 0.3f, 0.6f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Rectangle,
                ShapeFamily2D.Quadrilateral,
                "Persegi Panjang",
                "Segi Empat dengan 2 Pasang Sisi Sejajar",
                4,
                "• Sisi yang berhadapan sejajar dan sama panjang (p & l)\n• Keempat sudutnya adalah sudut siku-siku (90°)\n• Memiliki 2 sumbu simetri lipat dan 2 simetri putar",
                "Keliling = 2 × (p + l) | Luas = p × l",
                new Color(1.0f, 0.2f, 0.5f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Rhombus,
                ShapeFamily2D.Quadrilateral,
                "Belah Ketupat",
                "Segi Empat 4 Sisi Sama & Diagonal Tegak Lurus",
                4,
                "• Keempat sisinya sama panjang\n• Sudut yang berhadapan sama besar\n• Diagonal membagi dua saling tegak lurus (90°)",
                "Keliling = 4 × s | Luas = ½ × d1 × d2",
                new Color(0.95f, 0.25f, 0.8f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Parallelogram,
                ShapeFamily2D.Quadrilateral,
                "Jajar Genjang",
                "Segi Empat dengan Sisi Berhadapan Sejajar",
                4,
                "• Sisi berhadapan sejajar dan sama panjang\n• Sudut yang berhadapan sama besar\n• Tidak memiliki sumbu simetri lipat, memiliki simetri putar tingkat 2",
                "Keliling = 2 × (a + b) | Luas = alas × tinggi",
                new Color(0.85f, 0.2f, 0.95f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Trapezoid,
                ShapeFamily2D.Quadrilateral,
                "Trapesium",
                "Segi Empat Memiliki Tepat 1 Pasang Sisi Sejajar",
                4,
                "• Memiliki sepasang sisi yang saling sejajar (alas atas & bawah)\n• Sisi yang tidak sejajar disebut kaki trapesium\n• Jumlah sudut yang berdekatan di antara sisi sejajar adalah 180°",
                "Keliling = a + b + c + d | Luas = ½ × (a + b) × t",
                new Color(0.7f, 0.25f, 1.0f)
            ));

            Register(new ShapeData2D(
                Geometry2DShapeType.Kite,
                ShapeFamily2D.Quadrilateral,
                "Layang-Layang",
                "Segi Empat dengan 2 Pasang Sisi Bersebelahan Sama",
                4,
                "• Memiliki 2 pasang sisi berdekatan yang sama panjang\n• Sepasang sudut berhadapan sama besar\n• Salah satu diagonal membagi diagonal lain tegak lurus",
                "Keliling = 2 × (a + b) | Luas = ½ × d1 × d2",
                new Color(1.0f, 0.35f, 0.45f)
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
                foreach (Geometry2DShapeType val in Enum.GetValues(typeof(Geometry2DShapeType)))
                {
                    list.Add(val);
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
