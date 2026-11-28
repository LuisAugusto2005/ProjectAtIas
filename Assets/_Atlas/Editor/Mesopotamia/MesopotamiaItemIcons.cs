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
            // Objetivo: os três pedaços da mesma tábua de lápis-lazúli
            ("fragment_a", FragmentLeft),
            ("fragment_b", FragmentMiddle),
            ("fragment_c", FragmentRight),
            // Missão
            ("item.bitumen", BitumenPot),
            ("item.clay", ClayLump),
            ("item.bucket", ReedBucket),
            ("item.eanna_ember", EannaEmber),
            ("item.water_jar", WaterJar),
            // Guardados: a arma e os itens do duelo
            ("item.scimitar", Scimitar),
            ("item.dates", Dates),
            ("item.brick", Brick),
            ("item.cylinder_seal", CylinderSeal)
        };

        [MenuItem("Atlas/Mesopotamia/Generate Item Icons")]
        public static void GenerateMenu()
        {
            int made = GenerateAll(out var sprites);
            Debug.Log($"[Itens] {sprites.Count} ícones em {Folder} ({made} gerados agora).");
        }

        /// <summary>Gera o que falta e devolve os sprites por id. Idempotente.</summary>
        public static int GenerateAll(out Dictionary<string, Sprite> sprites)
        {
            Directory.CreateDirectory(Folder);
            sprites = new Dictionary<string, Sprite>();
            int made = 0;
            foreach (var (id, draw) in Icons)
            {
                string path = $"{Folder}/{id.Replace("item.", string.Empty)}.png";
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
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

        internal static void Write(string path, Shape shape)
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
            /// GLSL smoothstep: 0 below e0, 1 above e1. Not Mathf.SmoothStep, which interpolates
            /// between its first two arguments and painted every icon as a solid square.
            /// </summary>
            private static float Smooth(float e0, float e1, float x)
            {
                float t = Mathf.Clamp01((x - e0) / (e1 - e0));
                return t * t * (3f - 2f * t);
            }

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

        internal static Vector2 Rot(Vector2 p, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        internal static Func<Vector2, float> Disc(Vector2 center, float radius) =>
            p => (p - center).magnitude - radius;

        /// <summary>Retângulo arredondado, opcionalmente girado.</summary>
        internal static Func<Vector2, float> Box(Vector2 center, Vector2 half, float round = 0f, float angle = 0f) =>
            p =>
            {
                Vector2 q = Rot(p - center, -angle);
                q = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)) - (half - Vector2.one * round);
                return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude +
                       Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
            };

        /// <summary>Cápsula: um segmento de a até b com espessura.</summary>
        internal static Func<Vector2, float> Segment(Vector2 a, Vector2 b, float radius) =>
            p =>
            {
                Vector2 pa = p - a, ba = b - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
                return (pa - ba * h).magnitude - radius;
            };

        internal static Func<Vector2, float> Triangle(Vector2 a, Vector2 b, Vector2 c) =>
            p =>
            {
                float d = Mathf.Min(Mathf.Min(Edge(p, a, b), Edge(p, b, c)), Edge(p, c, a));
                // Either winding: inside when the point is on the same side of all three edges.
                bool s1 = Side(p, a, b), s2 = Side(p, b, c), s3 = Side(p, c, a);
                bool inside = s1 == s2 && s2 == s3;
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
        internal static Func<Vector2, float> Arc(Vector2 center, float radius, float thickness) =>
            p =>
            {
                Vector2 q = p - center;
                float ring = Mathf.Abs(q.magnitude - radius) - thickness;
                return q.y < 0f ? Mathf.Max(ring, -q.y) : ring; // só a metade de cima
            };

        /// <summary>Half-plane: inside on the side opposite to <paramref name="outward"/> of the line a-b.</summary>
        internal static Func<Vector2, float> HalfPlane(Vector2 a, Vector2 b, Vector2 outward)
        {
            Vector2 n = new Vector2(b.y - a.y, a.x - b.x).normalized;
            if (Vector2.Dot(n, outward) < 0f) n = -n;
            return p => Vector2.Dot(p - a, n);
        }

        internal static Func<Vector2, float> Intersect(params Func<Vector2, float>[] parts) =>
            p =>
            {
                float d = float.MinValue;
                foreach (var part in parts) d = Mathf.Max(d, part(p));
                return d;
            };

        internal static Func<Vector2, float> Union(params Func<Vector2, float>[] parts) =>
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

        /// <summary>Pote de betume: pote baixo de barro, cheio de piche preto que escorre pela borda.</summary>
        private static Shape BitumenPot() => new Shape()
            .Add(Box(new Vector2(0f, -0.22f), new Vector2(0.52f, 0.40f), 0.20f), Clay)
            .Add(Box(new Vector2(0f, 0.22f), new Vector2(0.60f, 0.10f), 0.07f), PaleClay)
            // Piche preto transbordando: a massa escura é o que diferencia este pote do das brasas.
            .Add(Union(Box(new Vector2(0f, 0.34f), new Vector2(0.50f, 0.16f), 0.15f),
                Segment(new Vector2(0.28f, 0.30f), new Vector2(0.30f, -0.18f), 0.09f),
                Segment(new Vector2(-0.30f, 0.30f), new Vector2(-0.32f, 0.02f), 0.07f)), Bitumen);

        // ------------------------------------------------------------ Linha A · escrita

        /// <summary>Argila fresca: um bolo de barro molhado, com a marca de um dedo.</summary>
        private static Shape ClayLump() => new Shape()
            .Add(Union(Disc(new Vector2(-0.18f, -0.12f), 0.46f), Disc(new Vector2(0.24f, -0.20f), 0.38f),
                Disc(new Vector2(0.02f, 0.22f), 0.34f)), Clay)
            .Add(Disc(new Vector2(0.06f, 0.02f), 0.12f), DarkClay, false)
            // Brilho da água.
            .Add(Segment(new Vector2(-0.38f, 0.10f), new Vector2(-0.22f, 0.26f), 0.035f), PaleClay, false);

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

        /// <summary>Balde de junco: cesto de junco vedado com betume, alça de corda.</summary>
        private static Shape ReedBucket() => new Shape()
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

        // ------------------------------------------------------------ Fragmentos

        private static readonly Color Lapis = new Color(0.14f, 0.24f, 0.62f);
        private static readonly Color LapisDark = new Color(0.06f, 0.11f, 0.32f);
        private static readonly Color Pyrite = new Color(0.98f, 0.80f, 0.32f);

        private static readonly Func<Vector2, float> Tablet = Box(Vector2.zero, new Vector2(0.62f, 0.80f), 0.14f);

        /// <summary>Pedaço esquerdo: a borda direita é a quebra.</summary>
        private static Shape FragmentLeft() => Fragment(Intersect(Tablet,
            HalfPlane(new Vector2(0.34f, 0.9f), new Vector2(0.12f, -0.9f), Vector2.right)));

        /// <summary>Pedaço do meio: quebrado dos dois lados.</summary>
        private static Shape FragmentMiddle() => Fragment(Intersect(Tablet,
            HalfPlane(new Vector2(-0.44f, 0.9f), new Vector2(-0.24f, -0.9f), Vector2.left),
            HalfPlane(new Vector2(0.30f, 0.9f), new Vector2(0.48f, -0.9f), Vector2.right)));

        /// <summary>Pedaço direito: a borda esquerda é a quebra.</summary>
        private static Shape FragmentRight() => Fragment(Intersect(Tablet,
            HalfPlane(new Vector2(-0.16f, 0.9f), new Vector2(-0.38f, -0.9f), Vector2.left)));

        /// <summary>
        /// Lápis-lazúli azul profundo com pontos dourados e linhas de marcas em cunha, tudo recortado pelo pedaço.
        /// </summary>
        private static Shape Fragment(Func<Vector2, float> piece)
        {
            var shape = new Shape().Add(piece, Lapis);
            for (int row = 0; row < 4; row++)
            {
                float y = 0.48f - row * 0.32f;
                for (int col = 0; col < 4; col++)
                {
                    float x = -0.50f + col * 0.30f + (row % 2) * 0.12f;
                    var wedge = Union(
                        Segment(new Vector2(x, y), new Vector2(x + 0.16f, y), 0.025f),
                        Triangle(new Vector2(x - 0.05f, y + 0.06f), new Vector2(x - 0.05f, y - 0.06f), new Vector2(x + 0.04f, y)));
                    shape.Add(Intersect(wedge, piece), LapisDark, false);
                }
            }
            Vector2[] flecks =
            {
                new Vector2(-0.32f, 0.62f), new Vector2(0.18f, 0.34f), new Vector2(-0.10f, 0.02f),
                new Vector2(0.40f, -0.30f), new Vector2(-0.42f, -0.36f), new Vector2(0.06f, -0.62f)
            };
            foreach (var f in flecks) shape.Add(Intersect(Disc(f, 0.045f), piece), Pyrite, false);
            return shape;
        }

        // ------------------------------------------------------------ Itens do duelo

        /// <summary>Tâmaras: um cacho de frutos ovais marrons num talo.</summary>
        private static Shape Dates()
        {
            var shape = new Shape().Add(Segment(new Vector2(0f, 0.72f), new Vector2(0f, 0.20f), 0.04f), Reed);
            var date = new Color(0.48f, 0.24f, 0.12f);
            Vector2[] at =
            {
                new Vector2(-0.34f, 0.04f), new Vector2(0f, 0.10f), new Vector2(0.34f, 0.04f),
                new Vector2(-0.18f, -0.32f), new Vector2(0.18f, -0.32f), new Vector2(0f, -0.64f)
            };
            foreach (var p in at) shape.Add(Box(p, new Vector2(0.15f, 0.22f), 0.15f), date);
            return shape;
        }

        /// <summary>Tijolo de barro seco ao sol, em perspectiva simples: frente e topo.</summary>
        private static Shape Brick() => new Shape()
            .Add(Box(new Vector2(0f, -0.14f), new Vector2(0.68f, 0.30f), 0.05f), Clay)
            .Add(Box(new Vector2(0.10f, 0.30f), new Vector2(0.62f, 0.14f), 0.05f), PaleClay)
            // Rachaduras de secagem.
            .Add(Segment(new Vector2(-0.30f, -0.04f), new Vector2(-0.18f, -0.26f), 0.02f), DarkClay, false)
            .Add(Segment(new Vector2(0.22f, -0.02f), new Vector2(0.34f, -0.22f), 0.02f), DarkClay, false);

        /// <summary>Selo cilíndrico: cilindro de pedra gravado, deitado, com o desenho em faixas.</summary>
        private static Shape CylinderSeal()
        {
            var stone = new Color(0.55f, 0.55f, 0.58f);
            return new Shape()
                .Add(Box(Vector2.zero, new Vector2(0.62f, 0.32f), 0.10f, 20f), stone)
                .Add(Box(new Vector2(0.58f, 0.21f), new Vector2(0.10f, 0.30f), 0.10f, 20f), Gypsum)
                .Add(Segment(new Vector2(-0.46f, -0.04f), new Vector2(0.30f, 0.24f), 0.025f), Ink, false)
                .Add(Segment(new Vector2(-0.40f, -0.20f), new Vector2(0.36f, 0.08f), 0.025f), Ink, false);
        }

        // ------------------------------------------------------------ Linha C · céu

        /// <summary>Brasa do Eanna: pote de boca larga com alça e brasas acesas.</summary>
        private static Shape EannaEmber() => new Shape()
            .Add(Arc(new Vector2(0.52f, 0.06f), 0.24f, 0.05f), Clay)
            .Add(Box(new Vector2(0f, -0.20f), new Vector2(0.46f, 0.42f), 0.18f), Clay)
            .Add(Box(new Vector2(0f, 0.20f), new Vector2(0.54f, 0.10f), 0.07f), PaleClay)
            // Chamas grandes saindo da boca: lidas como fogo mesmo a 48 px.
            .Add(Union(Triangle(new Vector2(-0.40f, 0.24f), new Vector2(0.04f, 0.24f), new Vector2(-0.16f, 0.86f)),
                Triangle(new Vector2(-0.08f, 0.24f), new Vector2(0.38f, 0.24f), new Vector2(0.18f, 0.72f))), Ember)
            .Add(Triangle(new Vector2(-0.24f, 0.26f), new Vector2(0.12f, 0.26f), new Vector2(-0.06f, 0.58f)),
                new Color(1f, 0.86f, 0.35f), false);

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
