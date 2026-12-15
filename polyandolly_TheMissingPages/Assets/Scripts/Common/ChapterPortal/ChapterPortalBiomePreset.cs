using System;
using UnityEngine;

namespace PolyAndOlly.ChapterFlow
{
    public enum ChapterPortalBiome
    {
        Jungle_Ch1 = 0,
        Snow_Ch2 = 1,
        AridCanyon_Ch3 = 2,
        MistyHighland_Ch4 = 3,
        CloudCitadel_Ch5 = 4
    }

    [Serializable]
    public struct ChapterPortalBiomePalette
    {
        public ChapterPortalBiome biome;
        public Color vortexTint;
        public Color voidColor;
        public Color stoneColorA;
        public Color stoneColorB;
        public Color mortarColor;
        public Color paperColor;
        public Color paperAccentColor;
        public Color lightColor;
        public float lightIntensity;

        public static ChapterPortalBiomePalette GetDefault(ChapterPortalBiome biome)
        {
            switch (biome)
            {
                case ChapterPortalBiome.Jungle_Ch1:
                    return new ChapterPortalBiomePalette
                    {
                        biome = biome,
                        vortexTint = new Color(0.22f, 0.85f, 0.66f, 1f),      // #38D9A9
                        voidColor = new Color(0.03f, 0.11f, 0.08f, 1f),
                        stoneColorA = new Color(0.36f, 0.42f, 0.35f, 1f),     // #5B6B58
                        stoneColorB = new Color(0.27f, 0.34f, 0.27f, 1f),
                        mortarColor = new Color(0.16f, 0.20f, 0.16f, 1f),
                        paperColor = new Color(0.99f, 0.90f, 0.45f, 1f),
                        paperAccentColor = new Color(0.22f, 0.85f, 0.66f, 1f),
                        lightColor = new Color(0.35f, 0.95f, 0.78f, 1f),
                        lightIntensity = 4.0f
                    };

                case ChapterPortalBiome.Snow_Ch2:
                    return new ChapterPortalBiomePalette
                    {
                        biome = biome,
                        vortexTint = new Color(0.50f, 0.90f, 1.00f, 1f),      // #80E5FF
                        voidColor = new Color(0.05f, 0.08f, 0.18f, 1f),
                        stoneColorA = new Color(0.37f, 0.36f, 0.52f, 1f),     // #5E5B85
                        stoneColorB = new Color(0.29f, 0.28f, 0.43f, 1f),
                        mortarColor = new Color(0.18f, 0.18f, 0.29f, 1f),
                        paperColor = new Color(0.92f, 0.97f, 1.00f, 1f),
                        paperAccentColor = new Color(0.50f, 0.90f, 1.00f, 1f),
                        lightColor = new Color(0.60f, 0.90f, 1.00f, 1f),
                        lightIntensity = 4.2f
                    };

                case ChapterPortalBiome.AridCanyon_Ch3:
                    return new ChapterPortalBiomePalette
                    {
                        biome = biome,
                        vortexTint = new Color(1.00f, 0.70f, 0.28f, 1f),      // #FFB347
                        voidColor = new Color(0.18f, 0.07f, 0.03f, 1f),
                        stoneColorA = new Color(0.77f, 0.42f, 0.26f, 1f),     // #C46A42
                        stoneColorB = new Color(0.62f, 0.31f, 0.19f, 1f),
                        mortarColor = new Color(0.34f, 0.18f, 0.13f, 1f),
                        paperColor = new Color(1.00f, 0.87f, 0.42f, 1f),
                        paperAccentColor = new Color(0.95f, 0.48f, 0.18f, 1f),
                        lightColor = new Color(1.00f, 0.74f, 0.32f, 1f),
                        lightIntensity = 4.5f
                    };

                case ChapterPortalBiome.MistyHighland_Ch4:
                    return new ChapterPortalBiomePalette
                    {
                        biome = biome,
                        vortexTint = new Color(0.36f, 0.88f, 0.66f, 1f),      // #5CE0A8
                        voidColor = new Color(0.04f, 0.11f, 0.10f, 1f),
                        stoneColorA = new Color(0.30f, 0.40f, 0.35f, 1f),     // #4D6659
                        stoneColorB = new Color(0.24f, 0.32f, 0.29f, 1f),
                        mortarColor = new Color(0.15f, 0.20f, 0.18f, 1f),
                        paperColor = new Color(0.95f, 0.94f, 0.66f, 1f),
                        paperAccentColor = new Color(0.36f, 0.88f, 0.66f, 1f),
                        lightColor = new Color(0.45f, 0.95f, 0.76f, 1f),
                        lightIntensity = 3.8f
                    };

                case ChapterPortalBiome.CloudCitadel_Ch5:
                default:
                    return new ChapterPortalBiomePalette
                    {
                        biome = ChapterPortalBiome.CloudCitadel_Ch5,
                        vortexTint = new Color(1.00f, 0.88f, 0.51f, 1f),      // #FFE082
                        voidColor = new Color(0.12f, 0.18f, 0.30f, 1f),
                        stoneColorA = new Color(0.93f, 0.91f, 0.87f, 1f),     // #EDE8DE
                        stoneColorB = new Color(0.82f, 0.79f, 0.74f, 1f),
                        mortarColor = new Color(0.55f, 0.53f, 0.50f, 1f),
                        paperColor = new Color(1.00f, 0.92f, 0.55f, 1f),
                        paperAccentColor = new Color(0.45f, 0.78f, 1.00f, 1f),
                        lightColor = new Color(1.00f, 0.90f, 0.58f, 1f),
                        lightIntensity = 4.6f
                    };
            }
        }
    }

    public static class ChapterPortalVisualUtility
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public static void ApplyTint(Renderer targetRenderer, Color tint)
        {
            if (targetRenderer == null) return;
            var block = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, tint);
            block.SetColor(ColorId, tint);
            targetRenderer.SetPropertyBlock(block);
        }

        public static void ApplyLight(Light targetLight, ChapterPortalBiomePalette palette)
        {
            if (targetLight == null) return;
            targetLight.color = palette.lightColor;
            targetLight.intensity = palette.lightIntensity;
        }
    }
}
