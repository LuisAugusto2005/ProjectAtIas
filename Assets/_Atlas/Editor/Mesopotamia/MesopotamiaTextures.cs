using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Texturas procedurais que repetem sem emenda (terreno e tijolos). São salvas como PNG
    /// e só geradas se ainda não existirem, então dá para trocar por texturas de verdade depois.
    /// </summary>
    internal static class MesopotamiaTextures
    {
        private const int Size = 512;

        /// <summary>
        /// Carrega o PNG do caminho, gerando-o se faltar. Com <paramref name="force"/> redesenha e
        /// sobrescreve um PNG que já existe — sobrescrever no mesmo caminho preserva o .meta, e com
        /// ele o guid que materiais e terrain layers apontam.
        /// </summary>
        public static Texture2D GetOrCreate(string path, Func<Texture2D> generate, bool normalMap = false, bool particle = false, bool force = false)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null && !force) return existing;

            var texture = generate();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = particle ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            if (normalMap) importer.textureType = TextureImporterType.NormalMap;
            if (particle) importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------------------------------------------------------------- Terreno

        public static Texture2D Sand() => Ground(new Color(0.88f, 0.79f, 0.61f), new Color(0.76f, 0.64f, 0.46f), 4, 0.10f, 11);

        public static Texture2D Earth() => Ground(new Color(0.62f, 0.51f, 0.37f), new Color(0.49f, 0.39f, 0.28f), 6, 0.16f, 23);

        public static Texture2D Mud() => Ground(new Color(0.38f, 0.32f, 0.23f), new Color(0.27f, 0.22f, 0.16f), 5, 0.06f, 37);

        public static Texture2D Grass()
        {
            var green = new Color(0.36f, 0.47f, 0.2f);
            var dry = new Color(0.56f, 0.53f, 0.31f);
            return Paint(false, (u, v) =>
            {
                float patches = Fbm(u, v, 4, 4, 51);
                float blades = ValueNoise(u * 256f, v * 64f, 64, 52) * 0.5f + ValueNoise(u * 128f, v * 128f, 128, 53) * 0.5f;
                Color c = Color.Lerp(green, dry, Smooth(0.35f, 0.75f, patches));
                return c * (0.82f + 0.3f * blades);
            });
        }

        private static Texture2D Ground(Color light, Color dark, int basePeriod, float pebbles, int seed) =>
            Paint(false, (u, v) =>
            {
                float n = Fbm(u, v, basePeriod, 5, seed);
                float fine = ValueNoise(u * 128f, v * 128f, 128, seed + 7);
                Color c = Color.Lerp(dark, light, n) * (0.94f + 0.12f * fine);
                float grain = Hash(Mathf.FloorToInt(u * Size), Mathf.FloorToInt(v * Size), seed + 13);
                if (grain > 1f - pebbles * 0.1f) c *= 0.78f;
                return c;
            });

        // ---------------------------------------------------------------- Tijolos (1 textura = 2 x 2 metros)

        private const int BrickColumns = 6;   // tijolos de ~33 cm
        private const int BrickRows = 22;     // fiadas de ~9 cm
        private const float TileMeters = 2f;

        public static Texture2D BakedBrick() => BrickAlbedo(new Color(0.71f, 0.5f, 0.33f), new Color(0.3f, 0.26f, 0.21f), 101);

        public static Texture2D MudBrick() => BrickAlbedo(new Color(0.77f, 0.65f, 0.48f), new Color(0.66f, 0.56f, 0.42f), 202);

        public static Texture2D BrickNormal()
        {
            var heights = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = (x + 0.5f) / Size, v = (y + 0.5f) / Size;
                float edge = BrickEdgeDistance(u, v, out _, out _);
                heights[y, x] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.008f, edge)) + Fbm(u, v, 16, 3, 303) * 0.15f;
            }

            const float strength = 0.35f;
            return Paint(true, (u, v) =>
            {
                int x = Mathf.FloorToInt(u * Size), y = Mathf.FloorToInt(v * Size);
                float dx = heights[y, (x + 1) % Size] - heights[y, (x + Size - 1) % Size];
                float dy = heights[(y + 1) % Size, x] - heights[(y + Size - 1) % Size, x];
                Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            });
        }

        private static Texture2D BrickAlbedo(Color brick, Color mortar, int seed) =>
            Paint(false, (u, v) =>
            {
                float edge = BrickEdgeDistance(u, v, out int column, out int row);
                float grain = Fbm(u, v, 16, 3, seed) * 0.2f + ValueNoise(u * 256f, v * 256f, 256, seed + 1) * 0.08f;
                if (edge <= 0f) return mortar * (0.9f + grain);

                float tint = 0.86f + 0.26f * Hash(column, row, seed);
                float shade = Mathf.Lerp(0.8f, 1f, Mathf.InverseLerp(0f, 0.012f, edge)); // bordas um pouco mais escuras
                return brick * tint * shade * (0.9f + grain);
            });

        // Distância (em metros) até a borda do tijolo; negativa = argamassa
        private static float BrickEdgeDistance(float u, float v, out int column, out int row)
        {
            float bv = v * BrickRows;
            row = Mathf.FloorToInt(bv);
            float fy = bv - row;
            float bu = u * BrickColumns + (row % 2) * 0.5f; // fiadas desencontradas
            column = Mathf.FloorToInt(bu);
            float fx = bu - column;
            column = ((column % BrickColumns) + BrickColumns) % BrickColumns;

            float brickW = TileMeters / BrickColumns, brickH = TileMeters / BrickRows;
            float dx = Mathf.Min(fx, 1f - fx) * brickW;
            float dy = Mathf.Min(fy, 1f - fy) * brickH;
            return Mathf.Min(dx, dy) - 0.007f;
        }

        // ---------------------------------------------------------------- Reboco de barro (paredes lisas das casas e do Eanna)

        public static Texture2D Plaster() => Paint(false, (u, v) =>
        {
            float n = Fbm(u, v, 3, 5, 71);
            float fine = ValueNoise(u * 128f, v * 128f, 128, 72);
            float streaks = ValueNoise(u * 8f, v * 64f, 8, 73); // escorridos verticais da chuva
            Color light = new Color(0.86f, 0.77f, 0.61f), dark = new Color(0.74f, 0.64f, 0.49f);
            return Color.Lerp(dark, light, n) * (0.95f + 0.07f * fine) * (0.96f + 0.06f * streaks);
        });

        // ---------------------------------------------------------------- Mosaico de cones (1 textura = 1 x 1 metro)
        // Cones de argila com a ponta pintada, encaixados lado a lado formando losangos e zigue-zagues

        private const int ConeColumns = 24, ConeRows = 28, BandRows = 7;

        public static Texture2D ConeMosaic()
        {
            Color red = new Color(0.62f, 0.2f, 0.12f), black = new Color(0.09f, 0.08f, 0.07f), white = new Color(0.9f, 0.86f, 0.76f), gap = new Color(0.27f, 0.22f, 0.17f);
            return Paint(false, (u, v) =>
            {
                float d = NearestCone(u, v, out int column, out int row, out _, out _);
                if (d > 0.9f) return gap;
                int r = row % BandRows, band = row / BandRows;
                int tri = Mathf.Abs((column + (band % 2) * 4) % 8 - 4); // 0..4, forma o losango
                Color c = r == tri || r == 6 - tri ? red : (r > tri && r < 6 - tri ? black : white);
                float shade = 1f - d * d * 0.35f; // borda do cone um pouco mais escura
                return c * shade * (0.92f + 0.16f * Hash(column, row, 91));
            });
        }

        public static Texture2D ConeMosaicNormal() => Paint(true, (u, v) =>
        {
            float d = NearestCone(u, v, out _, out _, out float dx, out float dy);
            Vector3 n = d > 0.9f ? Vector3.forward : new Vector3(dx * 0.8f, dy * 0.8f, Mathf.Sqrt(Mathf.Max(0.05f, 1f - d * d))).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
        });

        // Distância normalizada (0 = centro, 1 = borda) até o cone mais próximo, numa grade hexagonal que repete
        private static float NearestCone(float u, float v, out int column, out int row, out float dx, out float dy)
        {
            float best = float.MaxValue;
            column = row = 0;
            dx = dy = 0f;
            float radius = 0.5f / ConeColumns * 0.95f;
            int baseRow = Mathf.FloorToInt(v * ConeRows);
            for (int ro = -1; ro <= 1; ro++)
            {
                int rr = baseRow + ro;
                float cy = (rr + 0.5f) / ConeRows;
                float offset = ((rr % 2) + 2) % 2 * 0.5f;
                int baseCol = Mathf.FloorToInt(u * ConeColumns - offset);
                for (int co = -1; co <= 1; co++)
                {
                    int cc = baseCol + co;
                    float cx = (cc + offset + 0.5f) / ConeColumns;
                    float ex = (u - cx) / radius, ey = (v - cy) / radius;
                    float dist = Mathf.Sqrt(ex * ex + ey * ey);
                    if (dist < best)
                    {
                        best = dist;
                        dx = ex; dy = ey;
                        column = ((cc % ConeColumns) + ConeColumns) % ConeColumns;
                        row = ((rr % ConeRows) + ConeRows) % ConeRows;
                    }
                }
            }
            return best;
        }

        // ---------------------------------------------------------------- Partículas (branco com transparência; a cor vem da partícula)

        /// <summary>Ponto suave (brilhos, poeira, fogo)</summary>
        public static Texture2D SoftDot() => PaintAlpha(128, 128, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
        });

        /// <summary>Bolota de fumaça com borda irregular</summary>
        public static Texture2D SmokePuff() => PaintAlpha(128, 128, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float n = Fbm(u, v, 4, 4, 515);
            return Mathf.Clamp01(1f - Smooth(0.3f, 1f, d + (n - 0.5f) * 0.55f)) * (0.65f + 0.35f * n);
        });

        /// <summary>Silhueta de pássaro em 2 quadros lado a lado (asas para cima / para baixo)</summary>
        public static Texture2D BirdSheet() => PaintAlpha(128, 64, (u, v) =>
        {
            bool second = u >= 0.5f;
            float x = (second ? u - 0.5f : u) * 2f - 0.5f, y = v - 0.5f; // -0.5..0.5 dentro do quadro
            float body = Mathf.Abs(x) < 0.06f && Mathf.Abs(y) < 0.07f ? 1f : 0f;
            // asa: linha que sai do corpo, curvada para cima (quadro 1) ou para baixo (quadro 2)
            float ax = Mathf.Abs(x);
            float wingY = second ? -0.18f * ax / 0.45f + 0.04f : 0.32f * Mathf.Pow(ax / 0.45f, 0.7f) - 0.05f;
            float thickness = Mathf.Lerp(0.07f, 0.015f, ax / 0.45f);
            float wing = ax < 0.45f && Mathf.Abs(y - wingY) < thickness ? 1f : 0f;
            return Mathf.Max(body, wing);
        });

        private static Texture2D PaintAlpha(int width, int height, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha((x + 0.5f) / width, (y + 0.5f) / height));
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        // ---------------------------------------------------------------- Ruído que repete sem emenda

        private static Texture2D Paint(bool linear, Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, linear);
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Color c = pixel((x + 0.5f) / Size, (y + 0.5f) / Size);
                c.a = 1f;
                pixels[y * Size + x] = c;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// O smoothstep do GLSL: 0 antes de <paramref name="edge0"/>, 1 depois de
        /// <paramref name="edge1"/>. O <c>Mathf.SmoothStep</c> do Unity é outra função
        /// — <c>(from, to, t)</c>, que interpola ENTRE from e to e nunca sai desse
        /// intervalo, o que achata a máscara em vez de criar uma borda.
        /// </summary>
        private static float Smooth(float edge0, float edge1, float x) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x));

        private static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amplitude = 0.5f, norm = 0f;
            int period = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                sum += amplitude * ValueNoise(u * period, v * period, period, seed + o * 31);
                norm += amplitude;
                amplitude *= 0.5f;
                period *= 2;
            }
            return sum / norm;
        }

        private static float ValueNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float sx = fx * fx * (3f - 2f * fx), sy = fy * fy * (3f - 2f * fy);
            int Wrap(int a) => ((a % period) + period) % period;

            float a = Hash(Wrap(x0), Wrap(y0), seed);
            float b = Hash(Wrap(x0 + 1), Wrap(y0), seed);
            float c = Hash(Wrap(x0), Wrap(y0 + 1), seed);
            float d = Hash(Wrap(x0 + 1), Wrap(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }
    }
}
