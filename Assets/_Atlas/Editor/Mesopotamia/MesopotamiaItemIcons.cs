using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Ícones dos itens, desenhados por código como silhuetas chapadas com contorno escuro, no mesmo
    /// espírito de <see cref="MesopotamiaTextures"/>. Só são gerados se ainda não existirem, então
    /// soltar um PNG de verdade no mesmo caminho substitui o gerado.
    /// <para>
    /// Os itens são só visuais: o ícone é a única representação de que o jogador tem o item, então o
    /// conjunto precisa ler como um conjunto — uma paleta, um contorno, uma silhueta por item.
    /// </para>
    /// </summary>
    internal static class MesopotamiaItemIcons
    {
        public const string Folder = "Assets/_Atlas/Environment/Mesopotamia/Textures/Items";
        private const int Size = 128;
        private const float Outline = 0.055f; // em unidades do espaço [-1, 1]

        // Paleta compartilhada com os props da cena (cores de vértice em MesopotamiaMeshes).
        private static readonly Color Clay = new Color(0.70f, 0.42f, 0.26f);
        private static readonly Color PaleClay = new Color(0.76f, 0.60f, 0.42f);
        private static readonly Color DarkClay = new Color(0.50f, 0.41f, 0.30f);
        private static readonly Color Reed = new Color(0.78f, 0.68f, 0.44f);
        private static readonly Color ReedDark = new Color(0.58f, 0.48f, 0.30f);
        private static readonly Color Bitumen = new Color(0.17f, 0.14f, 0.11f);
        private static readonly Color Bronze = new Color(0.55f, 0.38f, 0.18f);
        private static readonly Color BronzeLight = new Color(0.72f, 0.56f, 0.28f);
        private static readonly Color Gypsum = new Color(0.93f, 0.92f, 0.87f);
        private static readonly Color Ember = new Color(1f, 0.52f, 0.14f);
        private static readonly Color Ink = new Color(0.16f, 0.11f, 0.08f);
        private static readonly Color Wrong = new Color(0.62f, 0.20f, 0.16f);

        /// <summary>
        /// Id do item -> desenho: um por missão, na ordem em que o jogador as encontra.
        /// Os desenhos das recompensas e variantes do checkpoint anterior seguem abaixo, sem uso,
        /// caso o modelo de itens volte a precisar deles.
        /// </summary>
        public static readonly (string id, Func<Shape> draw)[] Icons =
        {
            // Memórias: o que cada linha deixa, e o que o duelo gasta.
            ("fragment_a", MemoryWriting),
            ("fragment_b", MemoryBarley),
            ("fragment_c", MemorySky),
            // Material de missão.
            ("item.water_jar", WaterJar),
            ("item.stylus", Stylus),
            ("item.shaduf_bucket", ShadufBucket),
            ("item.eanna_ember", EannaEmber),
            // Guardados para o duelo.
            ("item.dates", Dates),
            ("item.brick", MudBrick),
            ("item.cylinder_seal", CylinderSeal)
        };

        // ------------------------------------------------------------ Memórias

        /// <summary>Memória da escrita: três cunhas na argila, que é o que cuneiforme quer dizer.</summary>
        private static Shape MemoryWriting() => new Shape()
            .Add(Box(Vector2.zero, new Vector2(0.62f, 0.62f), 0.14f), PaleClay)
            .Add(Triangle(new Vector2(-0.34f, 0.30f), new Vector2(-0.34f, 0.04f), new Vector2(0.10f, 0.17f)), Ink, false)
            .Add(Triangle(new Vector2(-0.34f, -0.10f), new Vector2(-0.34f, -0.36f), new Vector2(0.10f, -0.23f)), Ink, false)
            .Add(Triangle(new Vector2(0.18f, 0.16f), new Vector2(0.40f, 0.16f), new Vector2(0.29f, -0.24f)), Ink, false);

        /// <summary>Memória da cevada: uma espiga.</summary>
        private static Shape MemoryBarley()
        {
            var shape = new Shape()
                .Add(Segment(new Vector2(0f, -0.72f), new Vector2(0f, 0.18f), 0.045f), ReedDark);
            // Grãos em pares, subindo.
            for (int i = 0; i < 4; i++)
            {
                float y = -0.1f + i * 0.21f;
                float w = 0.26f - i * 0.04f;
                shape.Add(Disc(new Vector2(-w, y), 0.115f), Reed)
                     .Add(Disc(new Vector2(w, y), 0.115f), Reed);
            }
            return shape.Add(Segment(new Vector2(0f, 0.6f), new Vector2(0f, 0.82f), 0.03f), ReedDark, false);
        }

        /// <summary>Memória do céu: a estrela de oito pontas, o sinal que marca o nome de um deus.</summary>
        private static Shape MemorySky()
        {
            var star = Union(
                Box(Vector2.zero, new Vector2(0.52f, 0.085f), 0.03f),
                Box(Vector2.zero, new Vector2(0.085f, 0.52f), 0.03f),
                Box(Vector2.zero, new Vector2(0.46f, 0.07f), 0.03f, 45f),
                Box(Vector2.zero, new Vector2(0.07f, 0.46f), 0.03f, 45f));
            return new Shape().Add(star, Gypsum);
        }

        // ------------------------------------------------------------ Guardados para o duelo

        /// <summary>Tâmaras: um punhado delas, ainda no cacho.</summary>
        private static Shape Dates() => new Shape()
            .Add(Segment(new Vector2(-0.1f, 0.72f), new Vector2(0.06f, 0.28f), 0.04f), ReedDark)
            .Add(Disc(new Vector2(-0.30f, 0.06f), 0.23f), new Color(0.46f, 0.26f, 0.14f))
            .Add(Disc(new Vector2(0.22f, 0.14f), 0.21f), new Color(0.54f, 0.31f, 0.16f))
            .Add(Disc(new Vector2(-0.04f, -0.34f), 0.25f), new Color(0.46f, 0.26f, 0.14f))
            .Add(Disc(new Vector2(0.38f, -0.40f), 0.19f), new Color(0.54f, 0.31f, 0.16f));

        /// <summary>Tijolo de barro seco ao sol, visto de canto.</summary>
        private static Shape MudBrick() => new Shape()
            .Add(Box(new Vector2(0f, -0.12f), new Vector2(0.64f, 0.30f), 0.05f), new Color(0.74f, 0.62f, 0.45f))
            .Add(Box(new Vector2(0.06f, 0.22f), new Vector2(0.58f, 0.14f), 0.04f, 6f), new Color(0.82f, 0.71f, 0.53f))
            .Add(Segment(new Vector2(-0.4f, -0.2f), new Vector2(0.1f, -0.2f), 0.022f), ReedDark, false);

        /// <summary>Selo cilíndrico: o cilindro gravado e a marca que ele deixa.</summary>
        private static Shape CylinderSeal() => new Shape()
            .Add(Box(new Vector2(-0.18f, 0f), new Vector2(0.24f, 0.56f), 0.1f), new Color(0.45f, 0.42f, 0.5f))
            .Add(Segment(new Vector2(-0.3f, 0.3f), new Vector2(-0.3f, -0.3f), 0.025f), Ink, false)
            .Add(Segment(new Vector2(-0.06f, 0.26f), new Vector2(-0.06f, -0.26f), 0.025f), Ink, false)
            // A impressão na argila, ao lado.
            .Add(Box(new Vector2(0.44f, 0f), new Vector2(0.16f, 0.5f), 0.06f), PaleClay)
            .Add(Segment(new Vector2(0.44f, 0.24f), new Vector2(0.44f, -0.24f), 0.03f), Ink, false);

        [MenuItem("Atlas/Mesopotamia/Generate Item Icons")]
        public static void GenerateMenu()
        {
            int made = GenerateAll(out var sprites);
            Debug.Log($"[Itens] {sprites.Count} ícones em {Folder} ({made} gerados agora).");
        }

        /// <summary>
        /// Redesenha todos, por cima dos que existem. Escrever no mesmo caminho preserva o .meta, e
        /// com ele o guid que o <c>Mesopotamia.asset</c> usa para apontar para cada ícone.
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Redraw Item Icons")]
        public static void RedrawMenu()
        {
            int made = GenerateAll(out var sprites, true);
            Debug.Log($"[Itens] {sprites.Count} ícones em {Folder} ({made} redesenhados).");
        }

        /// <summary>Gera o que falta e devolve os sprites por id. Idempotente.</summary>
        public static int GenerateAll(out Dictionary<string, Sprite> sprites, bool force = false)
        {
            Directory.CreateDirectory(Folder);
            sprites = new Dictionary<string, Sprite>();
            int made = 0;
            foreach (var (id, draw) in Icons)
            {
                string path = $"{Folder}/{id.Replace("item.", string.Empty)}.png";
                if (force || AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                {
                    Write(path, draw());
                    made++;
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null) sprites[id] = sprite;
            }
            AssetDatabase.SaveAssets();
            return made;
        }

        private static void Write(string path, Shape shape)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // Espaço [-1, 1], y para cima.
                var p = new Vector2((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f);
                pixels[y * Size + x] = shape.Sample(p);
            }
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------ composição

        /// <summary>
        /// Uma pilha de partes desenhadas de trás para frente. Cada parte é uma distância com sinal:
        /// negativa dentro, positiva fora. Dentro recebe a cor, a borda de fora recebe o contorno.
        /// </summary>
        internal sealed class Shape
        {
            private readonly List<(Func<Vector2, float> sdf, Color fill, bool outline)> parts =
                new List<(Func<Vector2, float>, Color, bool)>();

            public Shape Add(Func<Vector2, float> sdf, Color fill, bool outline = true)
            {
                parts.Add((sdf, fill, outline));
                return this;
            }

            public Color Sample(Vector2 p)
            {
                Color c = new Color(0f, 0f, 0f, 0f);
                foreach (var (sdf, fill, outline) in parts)
                {
                    float d = sdf(p);
                    // Antialias de meio pixel: 1/Size * 2 é o lado do pixel neste espaço.
                    const float aa = 2f / Size;
                    if (outline)
                    {
                        float edge = 1f - Smooth(Outline - aa, Outline + aa, d);
                        c = Over(new Color(Ink.r, Ink.g, Ink.b, edge), c);
                    }
                    float inside = 1f - Smooth(-aa, aa, d);
                    c = Over(new Color(fill.r, fill.g, fill.b, fill.a * inside), c);
                }
                return c;
            }

            /// <summary>
            /// O smoothstep do GLSL: 0 antes de <paramref name="edge0"/>, 1 depois de
            /// <paramref name="edge1"/>. O <c>Mathf.SmoothStep</c> do Unity é outra função
            /// — <c>(from, to, t)</c>, que interpola ENTRE from e to. Trocar um pelo outro aqui
            /// fazia cada pixel de fora receber alfa ~0.93 e saiu um quadrado chapado por ícone.
            /// </summary>
            private static float Smooth(float edge0, float edge1, float x) =>
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x));

            private static Color Over(Color top, Color under)
            {
                float a = top.a + under.a * (1f - top.a);
                if (a <= 0.0001f) return new Color(0f, 0f, 0f, 0f);
                Vector3 rgb = (new Vector3(top.r, top.g, top.b) * top.a +
                               new Vector3(under.r, under.g, under.b) * under.a * (1f - top.a)) / a;
                return new Color(rgb.x, rgb.y, rgb.z, a);
            }
        }

        // ------------------------------------------------------------ primitivas

        private static Vector2 Rot(Vector2 p, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        private static Func<Vector2, float> Disc(Vector2 center, float radius) =>
            p => (p - center).magnitude - radius;

        /// <summary>Retângulo arredondado, opcionalmente girado.</summary>
        private static Func<Vector2, float> Box(Vector2 center, Vector2 half, float round = 0f, float angle = 0f) =>
            p =>
            {
                Vector2 q = Rot(p - center, -angle);
                q = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)) - (half - Vector2.one * round);
                return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude +
                       Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
            };

        /// <summary>Cápsula: um segmento de a até b com espessura.</summary>
        private static Func<Vector2, float> Segment(Vector2 a, Vector2 b, float radius) =>
            p =>
            {
                Vector2 pa = p - a, ba = b - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
                return (pa - ba * h).magnitude - radius;
            };

        private static Func<Vector2, float> Triangle(Vector2 a, Vector2 b, Vector2 c) =>
            p =>
            {
                float d = Mathf.Min(Mathf.Min(Edge(p, a, b), Edge(p, b, c)), Edge(p, c, a));
                bool inside = Side(p, a, b) && Side(p, b, c) && Side(p, c, a);
                return inside ? -d : d;
            };

        private static float Edge(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        private static bool Side(Vector2 p, Vector2 a, Vector2 b) =>
            (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x) >= 0f;

        /// <summary>Anel aberto: um arco de alça.</summary>
        private static Func<Vector2, float> Arc(Vector2 center, float radius, float thickness) =>
            p =>
            {
                Vector2 q = p - center;
                float ring = Mathf.Abs(q.magnitude - radius) - thickness;
                return q.y < 0f ? Mathf.Max(ring, -q.y) : ring; // só a metade de cima
            };

        private static Func<Vector2, float> Union(params Func<Vector2, float>[] parts) =>
            p =>
            {
                float d = float.MaxValue;
                foreach (var part in parts) d = Mathf.Min(d, part(p));
                return d;
            };

        // ------------------------------------------------------------ Abertura

        /// <summary>Jarro d'água: pote bojudo de barro com gargalo estreito e duas asas.</summary>
        private static Shape WaterJar() => new Shape()
            .Add(Disc(new Vector2(0f, -0.18f), 0.52f), Clay)
            .Add(Box(new Vector2(0f, 0.36f), new Vector2(0.17f, 0.30f), 0.05f), Clay)
            .Add(Box(new Vector2(0f, 0.62f), new Vector2(0.27f, 0.09f), 0.05f), PaleClay)
            .Add(Arc(new Vector2(-0.34f, 0.26f), 0.17f, 0.045f), ReedDark, false)
            .Add(Arc(new Vector2(0.34f, 0.26f), 0.17f, 0.045f), ReedDark, false)
            // A água na boca.
            .Add(Box(new Vector2(0f, 0.64f), new Vector2(0.17f, 0.04f), 0.02f), new Color(0.35f, 0.62f, 0.72f), false);

        // ------------------------------------------------------------ Linha A · escrita

        /// <summary>Estilete de junco: vara fina na diagonal, com a ponta cortada em bico.</summary>
        private static Shape Stylus() => new Shape()
            .Add(Segment(new Vector2(-0.52f, -0.58f), new Vector2(0.40f, 0.46f), 0.085f), Reed)
            .Add(Triangle(new Vector2(0.34f, 0.40f), new Vector2(0.66f, 0.70f), new Vector2(0.28f, 0.62f)), ReedDark)
            // Gomos do junco.
            .Add(Segment(new Vector2(-0.28f, -0.30f), new Vector2(-0.18f, -0.19f), 0.02f), ReedDark, false)
            .Add(Segment(new Vector2(-0.02f, 0.00f), new Vector2(0.08f, 0.11f), 0.02f), ReedDark, false);

        /// <summary>Fichas de argila: cone, esfera, disco e cilindro, as formas de contagem de Uruk.</summary>
        private static Shape ClayTokens() => new Shape()
            .Add(Triangle(new Vector2(-0.62f, -0.34f), new Vector2(-0.18f, -0.34f), new Vector2(-0.40f, 0.26f)), Clay)
            .Add(Disc(new Vector2(0.18f, 0.22f), 0.26f), PaleClay)
            .Add(Box(new Vector2(0.52f, -0.30f), new Vector2(0.18f, 0.30f), 0.08f), Clay)
            .Add(Box(new Vector2(-0.10f, -0.56f), new Vector2(0.34f, 0.12f), 0.11f), PaleClay);

        /// <summary>Tábua falsificada: argila escura, sinais tortos e uma rachadura no meio.</summary>
        private static Shape FalseTablet() => new Shape()
            .Add(Box(Vector2.zero, new Vector2(0.56f, 0.70f), 0.20f), DarkClay)
            // Rachadura.
            .Add(Union(
                Segment(new Vector2(-0.12f, 0.70f), new Vector2(0.06f, 0.05f), 0.035f),
                Segment(new Vector2(0.06f, 0.05f), new Vector2(-0.08f, -0.70f), 0.035f)), Wrong, false)
            // Sinais riscados por cima.
            .Add(Segment(new Vector2(-0.36f, 0.40f), new Vector2(-0.18f, 0.40f), 0.028f), Ink, false)
            .Add(Segment(new Vector2(0.20f, 0.40f), new Vector2(0.38f, 0.40f), 0.028f), Ink, false)
            .Add(Segment(new Vector2(-0.36f, -0.30f), new Vector2(0.38f, -0.16f), 0.028f), Wrong, false);

        // ------------------------------------------------------------ Linha B · cevada

        /// <summary>Balde do shaduf: cesto de junco vedado com betume, alça de corda.</summary>
        private static Shape ShadufBucket() => new Shape()
            .Add(Arc(new Vector2(0f, 0.08f), 0.42f, 0.045f), ReedDark)
            .Add(Triangle(new Vector2(-0.50f, 0.14f), new Vector2(0.50f, 0.14f), new Vector2(0.30f, -0.72f)), Reed)
            .Add(Triangle(new Vector2(-0.50f, 0.14f), new Vector2(0.30f, -0.72f), new Vector2(-0.30f, -0.72f)), Reed)
            // Betume por dentro, na boca.
            .Add(Box(new Vector2(0f, 0.10f), new Vector2(0.46f, 0.08f), 0.06f), Bitumen);

        /// <summary>Cimitarra: lâmina curva e cabo de bronze. Licença do jogo, não é histórica.</summary>
        private static Shape Scimitar() => new Shape()
            .Add(Union(
                Segment(new Vector2(-0.30f, -0.30f), new Vector2(0.18f, 0.22f), 0.13f),
                Segment(new Vector2(0.18f, 0.22f), new Vector2(0.62f, 0.52f), 0.085f)), BronzeLight)
            .Add(Segment(new Vector2(-0.44f, -0.46f), new Vector2(-0.68f, -0.70f), 0.10f), Bronze)
            .Add(Segment(new Vector2(-0.54f, -0.30f), new Vector2(-0.26f, -0.58f), 0.055f), Bronze);

        /// <summary>Esteira de junco enrolada, amarrada com duas cordas.</summary>
        private static Shape ReedMat() => new Shape()
            .Add(Box(Vector2.zero, new Vector2(0.72f, 0.30f), 0.28f), Reed)
            .Add(Disc(new Vector2(-0.44f, 0f), 0.28f), ReedDark)
            .Add(Disc(new Vector2(-0.44f, 0f), 0.11f), Reed, false)
            .Add(Box(new Vector2(0.06f, 0f), new Vector2(0.05f, 0.31f), 0.02f), ReedDark, false)
            .Add(Box(new Vector2(0.46f, 0f), new Vector2(0.05f, 0.31f), 0.02f), ReedDark, false);

        // ------------------------------------------------------------ Linha C · céu

        /// <summary>Brasa do Eanna: pote de boca larga com alça e brasas acesas.</summary>
        private static Shape EannaEmber() => new Shape()
            .Add(Arc(new Vector2(0.52f, 0.06f), 0.24f, 0.05f), Clay)
            .Add(Box(new Vector2(0f, -0.20f), new Vector2(0.46f, 0.42f), 0.18f), Clay)
            .Add(Box(new Vector2(0f, 0.20f), new Vector2(0.54f, 0.10f), 0.07f), PaleClay)
            .Add(Disc(new Vector2(-0.14f, 0.24f), 0.11f), Ember, false)
            .Add(Disc(new Vector2(0.12f, 0.26f), 0.08f), Ember, false)
            .Add(Disc(new Vector2(0f, 0.40f), 0.05f), new Color(1f, 0.78f, 0.35f), false);

        /// <summary>
        /// Sinal da estrela: placa de argila com a estrela de oito pontas em relevo, pintada de
        /// branco-gesso. Na cuneiforme a estrela marca o nome de um deus.
        /// </summary>
        private static Shape StarSign()
        {
            var star = Union(
                Box(Vector2.zero, new Vector2(0.44f, 0.075f), 0.03f),
                Box(Vector2.zero, new Vector2(0.075f, 0.44f), 0.03f),
                Box(Vector2.zero, new Vector2(0.40f, 0.065f), 0.03f, 45f),
                Box(Vector2.zero, new Vector2(0.065f, 0.40f), 0.03f, 45f));
            return new Shape()
                .Add(Box(Vector2.zero, new Vector2(0.64f, 0.64f), 0.10f), PaleClay)
                .Add(star, Gypsum);
        }

        /// <summary>Feixe de junco de Inanna: o feixe amarrado com a ponta curvada em laço.</summary>
        private static Shape InannaBundle() => new Shape()
            .Add(Segment(new Vector2(-0.06f, -0.78f), new Vector2(-0.02f, 0.30f), 0.17f), Reed)
            .Add(Arc(new Vector2(0.10f, 0.42f), 0.26f, 0.075f), Reed)
            .Add(Box(new Vector2(-0.04f, -0.10f), new Vector2(0.24f, 0.07f), 0.03f), ReedDark)
            .Add(Segment(new Vector2(0.16f, -0.14f), new Vector2(0.42f, -0.52f), 0.045f), ReedDark, false)
            .Add(Segment(new Vector2(-0.24f, -0.14f), new Vector2(-0.46f, -0.48f), 0.045f), ReedDark, false);
    }
}
