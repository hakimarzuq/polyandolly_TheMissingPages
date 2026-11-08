using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PolyAndOlly.EditorTools
{
    /// <summary>
    /// Generator procedural untuk tekstur kardus / craft paper (Albedo & Normal Map).
    /// Menghasilkan tekstur serat kertas kardus seamless tileable 1024x1024.
    /// </summary>
    public static class CardboardTextureGenerator
    {
        private const string FolderPath = "Assets/Textures/Cardboard";
        private const string AlbedoPath = FolderPath + "/T_Cardboard_Albedo.png";
        private const string NormalPath = FolderPath + "/T_Cardboard_Normal.png";
        private const int TexSize = 1024;

        [MenuItem("Tools/Poly & Olly/Generate Cardboard Textures")]
        public static void GenerateTextures()
        {
            if (!Directory.Exists(FolderPath))
            {
                Directory.CreateDirectory(FolderPath);
            }

            Debug.Log("<color=cyan>[CardboardTextureGenerator]</color> Memulai pembuatan tekstur kardus...");

            // 1. Buat Raw Height Map untuk serat & pori kardus
            float[,] heightMap = new float[TexSize, TexSize];
            System.Random rand = new System.Random(42);

            for (int y = 0; y < TexSize; y++)
            {
                float v = (float)y / TexSize;
                for (int x = 0; x < TexSize; x++)
                {
                    float u = (float)x / TexSize;

                    // A. Low-frequency pulp variations (gumpalan bubur kertas dasar)
                    float n1 = SeamlessNoise(u, v, 8f, 11.2f) * 0.22f;

                    // B. Medium pulp texture (pori-pori kertas kraft)
                    float n2 = SeamlessNoise(u, v, 24f, 43.7f) * 0.25f;

                    // C. Fine pulp micro-noise
                    float n3 = SeamlessNoise(u, v, 64f, 89.1f) * 0.22f;

                    // D. Directional paper fiber streaks (serat panjang kertas kardus terkompresi)
                    float fiber1 = SeamlessNoise(u, v * 6f, 32f, 153.4f) * 0.18f;
                    float fiber2 = SeamlessNoise(u * 1.5f, v * 12f, 48f, 219.8f) * 0.13f;

                    float h = n1 + n2 + n3 + fiber1 + fiber2;
                    heightMap[x, y] = h;
                }
            }

            // Normalisasi height map ke 0..1
            float minH = float.MaxValue;
            float maxH = float.MinValue;
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float h = heightMap[x, y];
                    if (h < minH) minH = h;
                    if (h > maxH) maxH = h;
                }
            }

            float range = Mathf.Max(0.0001f, maxH - minH);
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    heightMap[x, y] = (heightMap[x, y] - minH) / range;
                }
            }

            // 2. Buat Albedo Texture (High-key grayscale: 0.86 s/d 1.00)
            // Warna netral terang agar perkalian dengan _BaseColor menghasilkan warna karton cerah yang identik
            Texture2D albedoTex = new Texture2D(TexSize, TexSize, TextureFormat.RGB24, true);
            Color[] albedoPixels = new Color[TexSize * TexSize];

            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float h = heightMap[x, y];
                    // Mapping ke 0.86 .. 1.00
                    float val = Mathf.Lerp(0.86f, 1.00f, h);

                    // Tambahkan speckles halus kertas daur ulang secara acak
                    if (rand.NextDouble() < 0.002)
                    {
                        val -= 0.08f; // Fleck gelap serat kayu
                    }
                    else if (rand.NextDouble() < 0.001)
                    {
                        val += 0.04f; // Bintik terang serat selulosa
                    }

                    val = Mathf.Clamp01(val);
                    albedoPixels[y * TexSize + x] = new Color(val, val, val, 1f);
                }
            }
            albedoTex.SetPixels(albedoPixels);
            albedoTex.Apply(true);

            File.WriteAllBytes(AlbedoPath, albedoTex.EncodeToPNG());
            Debug.Log($"<color=green>[CardboardTextureGenerator]</color> Berhasil membuat Albedo: {AlbedoPath}");

            // 3. Buat Tangent Space Normal Map dari Height Map
            Texture2D normalTex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, true);
            Color[] normalPixels = new Color[TexSize * TexSize];
            float bumpStrength = 4.5f;

            for (int y = 0; y < TexSize; y++)
            {
                int yPrev = (y - 1 + TexSize) % TexSize;
                int yNext = (y + 1) % TexSize;

                for (int x = 0; x < TexSize; x++)
                {
                    int xPrev = (x - 1 + TexSize) % TexSize;
                    int xNext = (x + 1) % TexSize;

                    // Central difference gradient
                    float dX = (heightMap[xNext, y] - heightMap[xPrev, y]) * bumpStrength;
                    float dY = (heightMap[x, yNext] - heightMap[x, yPrev]) * bumpStrength;

                    Vector3 normal = new Vector3(-dX, -dY, 1f).normalized;

                    // Encode to RGB (0..1)
                    normalPixels[y * TexSize + x] = new Color(
                        normal.x * 0.5f + 0.5f,
                        normal.y * 0.5f + 0.5f,
                        normal.z * 0.5f + 0.5f,
                        1f
                    );
                }
            }
            normalTex.SetPixels(normalPixels);
            normalTex.Apply(true);

            File.WriteAllBytes(NormalPath, normalTex.EncodeToPNG());
            Debug.Log($"<color=green>[CardboardTextureGenerator]</color> Berhasil membuat Normal Map: {NormalPath}");

            // 4. Konfigurasi Importer di Unity AssetDatabase
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureTextureImporter(AlbedoPath, false);
            ConfigureTextureImporter(NormalPath, true);

            Debug.Log("<color=green>[CardboardTextureGenerator]</color> Selesai mengonfigurasi Texture Importer!");
        }

        private static void ConfigureTextureImporter(string path, bool isNormalMap)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.sRGBTexture = !isNormalMap;
                importer.SaveAndReimport();
            }
        }

        [MenuItem("Tools/Poly & Olly/Apply Cardboard Triplanar (Anti-Stretch) to Scene and Shapes")]
        public static void ApplyCardboardTriplanarToSceneAndShapes()
        {
            ApplyCardboardInternal(true);
        }

        [MenuItem("Tools/Poly & Olly/Apply Cardboard Noise to Scene and Shapes (Standard Lit)")]
        public static void ApplyCardboardToSceneAndShapes()
        {
            ApplyCardboardInternal(false);
        }

        private static void ApplyCardboardInternal(bool useTriplanar)
        {
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);

            if (albedo == null || normal == null)
            {
                Debug.LogError("<color=red>[CardboardTextureGenerator]</color> Tekstur kardus belum siap! Jalankan GenerateTextures() terlebih dahulu.");
                return;
            }

            int matsUpdatedCount = 0;
            var processedMats = new System.Collections.Generic.HashSet<Material>();

            // 1. Update material di Scene aktif (SC_Chapter1-Revisi)
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var r in renderers)
            {
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null || processedMats.Contains(mat)) continue;

                    string n = mat.name;

                    // Lewati material unlit glow, karakter, dan UI text
                    if (n.Contains("NeonRailing") || n.Contains("CrystalGlow") || n.Contains("VictoryPortal") ||
                        n.Contains("tripo_mat") || n.Contains("LiberationSans") || n.Contains("Font"))
                    {
                        continue;
                    }

                    if (mat.shader.name.Contains("Lit") || mat.shader.name.Contains("Standard") || mat.shader.name.Contains("Triplanar"))
                    {
                        ApplyCardboardProperties(mat, albedo, normal, useTriplanar);
                        processedMats.Add(mat);
                        matsUpdatedCount++;
                        EditorUtility.SetDirty(mat);
                    }
                }
            }

            // 2. Update material pada 17 Model Bangun Datar FBX
            string[] shapeGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Assets/Prefabs/BangunDatar" });
            foreach (var guid in shapeGuids)
            {
                string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
                GameObject fbxObj = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxObj == null) continue;

                var fbxRenderers = fbxObj.GetComponentsInChildren<Renderer>(true);
                foreach (var r in fbxRenderers)
                {
                    foreach (var mat in r.sharedMaterials)
                    {
                        if (mat == null || processedMats.Contains(mat)) continue;

                        if (mat.shader.name.Contains("Lit") || mat.shader.name.Contains("Standard") || mat.shader.name.Contains("Triplanar"))
                        {
                            ApplyCardboardProperties(mat, albedo, normal, useTriplanar);
                            processedMats.Add(mat);
                            matsUpdatedCount++;
                            EditorUtility.SetDirty(mat);
                        }
                    }
                }
            }

            // 3. Simpan perubahan ke Scene & AssetDatabase
            var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string mode = useTriplanar ? "Triplanar Anti-Stretch" : "Standard URP Lit";
            Debug.Log($"<color=green>[CardboardTextureGenerator]</color> Berhasil menerapkan ({mode}) ke {matsUpdatedCount} material!");
        }

        public static void ApplyCardboardProperties(Material mat, Texture2D albedo, Texture2D normal, bool useTriplanar = true)
        {
            if (mat == null) return;

            string n = mat.name;
            Color curCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;

            if (useTriplanar)
            {
                Shader triplanarShader = Shader.Find("PolyAndOlly/Cardboard_Triplanar");
                if (triplanarShader != null)
                {
                    mat.shader = triplanarShader;
                }
            }

            // Pastikan BaseMap terpasang (warna _BaseColor tetap 100% utuh tanpa diubah)
            mat.SetColor("_BaseColor", curCol);
            if (mat.HasProperty("_BaseMap") && albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
            }
            else if (mat.HasProperty("_MainTex") && albedo != null)
            {
                mat.SetTexture("_MainTex", albedo);
            }

            // Pasang Normal Map serat kardus
            if (mat.HasProperty("_BumpMap") && normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                if (mat.HasProperty("_BumpScale"))
                {
                    mat.SetFloat("_BumpScale", 0.75f);
                }
                mat.EnableKeyword("_NORMALMAP");
            }

            // Tentukan roughness/smoothness & metallic khas kardus karton
            float smoothness = 0.20f;
            float metallic = 0.0f;
            Vector2 tiling = new Vector2(2f, 2f);
            float triplanarTiling = 1.5f;

            if (n.StartsWith("Mat_Island_"))
            {
                // Lantai pulau utama (20x40 meter)
                tiling = new Vector2(8f, 16f);
                triplanarTiling = 1.0f;
                smoothness = 0.20f;
                metallic = 0.0f;
            }
            else if (n.Contains("StudyIsland_Floor"))
            {
                // Pulau belajar (10x9 meter)
                tiling = new Vector2(6f, 6f);
                triplanarTiling = 1.2f;
                smoothness = 0.20f;
                metallic = 0.0f;
            }
            else if (n.Contains("Walkway_Floor"))
            {
                // Jembatan walkway penghubung
                tiling = new Vector2(3f, 3f);
                triplanarTiling = 1.2f;
                smoothness = 0.20f;
                metallic = 0.0f;
            }
            else if (n.StartsWith("Mat_Glass_"))
            {
                // Ubin kaca (kardus transparan berwarna cerah)
                tiling = new Vector2(2f, 2f);
                triplanarTiling = 1.5f;
                smoothness = 0.25f;
                metallic = 0.0f;
            }
            else if (n.Contains("Mon_DarkSlate") || n.Contains("SlamBtn_Base") || n.Contains("SlamBtn_Cap"))
            {
                tiling = new Vector2(2f, 2f);
                triplanarTiling = 1.5f;
                smoothness = 0.20f;
                metallic = 0.0f;
            }
            else if (n.Contains("Mon_GoldTrim"))
            {
                // List emas kardus kerajinan
                tiling = new Vector2(2f, 2f);
                triplanarTiling = 1.5f;
                smoothness = 0.25f;
                metallic = 0.10f;
            }
            else if (n.Contains("Mon_ObeliskPillar"))
            {
                tiling = new Vector2(2f, 3f);
                triplanarTiling = 1.5f;
                smoothness = 0.20f;
                metallic = 0.0f;
            }
            else if (n.StartsWith("Mat_") || n.StartsWith("ShapeModel_"))
            {
                // 17 Model Bangun Datar
                tiling = new Vector2(1.5f, 1.5f);
                triplanarTiling = 1.5f;
                smoothness = 0.20f;
                metallic = 0.0f;
            }

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (mat.HasProperty("_Tiling"))
            {
                mat.SetFloat("_Tiling", triplanarTiling);
                mat.SetFloat("_BlendSharpness", 4.0f);
                mat.SetFloat("_Space", 0.0f); // Local scale-compensated
            }

            if (mat.HasProperty("_BaseMap_ST"))
            {
                mat.SetVector("_BaseMap_ST", new Vector4(tiling.x, tiling.y, 0f, 0f));
            }
            if (mat.HasProperty("_BumpMap_ST"))
            {
                mat.SetVector("_BumpMap_ST", new Vector4(tiling.x, tiling.y, 0f, 0f));
            }
            mat.mainTextureScale = tiling;
        }

        private static float SeamlessNoise(float u, float v, float freq, float seed)
        {
            float x = u * freq + seed;
            float y = v * freq + seed;

            float n00 = Mathf.PerlinNoise(x, y);
            float n10 = Mathf.PerlinNoise(x - freq, y);
            float n01 = Mathf.PerlinNoise(x, y - freq);
            float n11 = Mathf.PerlinNoise(x - freq, y - freq);

            float wx = u;
            float wy = v;
            wx = wx * wx * (3f - 2f * wx);
            wy = wy * wy * (3f - 2f * wy);

            return Mathf.Lerp(Mathf.Lerp(n00, n10, wx), Mathf.Lerp(n01, n11, wx), wy);
        }
    }
}
