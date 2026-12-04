using UnityEngine;
using Random = System.Random;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// The quest props of Uruk that the map did not draw, built like the rest of its generated models (flat faces,
    /// colours in the vertices, drawn with <c>Props.mat</c>) and shaped as the dialogue describes them: the pot of
    /// bitumen at the end of the quay, the soft dark clay of the canal bank, the woven reed bucket against the road post,
    /// the brick mould beside its heap of wet clay, Anu's altar with its cold ash, the clay the Scribe was brought, the
    /// furrow at the shaduf (dry, then running) and the gap in the cone mosaic that the last puzzle fills.
    /// Every recipe builds in local space, origin on the ground, front +Z.
    /// </summary>
    internal static class MesopotamiaQuestProps
    {
        public const string MeshFolder = "Assets/_Atlas/Environment/Mesopotamia/QuestProps";

        private static Color C(float r, float g, float b) => MeshBuilder.Col(r, g, b);

        private static readonly Color Clay = C(0.7f, 0.46f, 0.3f), ClayPale = C(0.76f, 0.6f, 0.42f), Bitumen = C(0.13f, 0.1f, 0.08f),
            BitumenShine = C(0.22f, 0.19f, 0.16f), Reed = C(0.66f, 0.56f, 0.36f), ReedDark = C(0.52f, 0.43f, 0.27f),
            Wood = C(0.5f, 0.38f, 0.25f), WoodDark = C(0.36f, 0.27f, 0.18f), WetClay = C(0.38f, 0.29f, 0.2f),
            WetClayDark = C(0.28f, 0.21f, 0.15f), Mud = C(0.45f, 0.37f, 0.27f), Brick = C(0.74f, 0.62f, 0.45f),
            WetBrick = C(0.55f, 0.46f, 0.34f), Straw = C(0.86f, 0.76f, 0.5f), Gypsum = C(0.92f, 0.9f, 0.84f),
            GypsumShade = C(0.78f, 0.75f, 0.68f), Bronze = C(0.42f, 0.27f, 0.13f), Ash = C(0.5f, 0.48f, 0.45f),
            Cinder = C(0.18f, 0.16f, 0.15f), Rope = C(0.62f, 0.54f, 0.38f), Water = C(0.27f, 0.45f, 0.52f),
            WaterLight = C(0.5f, 0.68f, 0.72f), DryEarth = C(0.6f, 0.49f, 0.34f), Crack = C(0.4f, 0.32f, 0.22f),
            ReedGreen = C(0.42f, 0.5f, 0.25f), ConeRed = C(0.62f, 0.2f, 0.12f), ConeBlack = C(0.09f, 0.08f, 0.07f),
            ConeWhite = C(0.9f, 0.86f, 0.76f), MosaicGap = C(0.27f, 0.22f, 0.17f);

        private static float Range(Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        private static Color Vary(Random rng, Color c, float amount)
        {
            float k = 1f + Range(rng, -amount, amount);
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        // ---------------------------------------------------------------- the bitumen pot (the port)

        /// <summary>
        /// "Um pote de betume grosso e escuro, esquecido na ponta do cais." A clay jar slick with bitumen to the
        /// shoulder and dripping over the clay, the pitch inside it shining, a stirring stick left standing in it and a
        /// cold lump of it on the planks.
        /// </summary>
        public static Mesh BitumenPot()
        {
            var mb = new MeshBuilder();
            Vector2[] profile =
            {
                new Vector2(0f, 0f), new Vector2(0.16f, 0f), new Vector2(0.25f, 0.1f), new Vector2(0.28f, 0.27f), new Vector2(0.25f, 0.4f),
                new Vector2(0.18f, 0.48f), new Vector2(0.19f, 0.54f), new Vector2(0.16f, 0.55f), new Vector2(0.14f, 0.5f), new Vector2(0f, 0.49f)
            };
            Color[] cols = { Clay, Clay, Clay, Clay, Bitumen, Bitumen, Bitumen, Bitumen, BitumenShine, BitumenShine };
            Lathe(mb, Vector3.zero, profile, cols, 14);
            for (int i = 0; i < 7; i++)
            {
                var dir = Quaternion.Euler(0f, i * 51f + 10f, 0f) * Vector3.forward;
                float len = 0.08f + (i % 3) * 0.05f;
                mb.Box(dir * 0.276f + Vector3.up * (0.37f - len * 0.5f), new Vector3(0.045f, len, 0.02f), Quaternion.LookRotation(dir), Bitumen);
            }
            mb.Box(new Vector3(0.04f, 0.68f, -0.02f), new Vector3(0.03f, 0.42f, 0.03f), Quaternion.Euler(14f, 0f, -12f), Wood);
            mb.Box(new Vector3(0.09f, 0.82f, -0.05f), new Vector3(0.02f, 0.08f, 0.04f), Quaternion.Euler(14f, 0f, -12f), Bitumen);
            Lump(mb, new Vector3(0.32f, 0.03f, 0.18f), new Vector3(0.09f, 0.04f, 0.07f), 3, Bitumen);
            return mb.ToMesh("Bitumen Pot");
        }

        // ---------------------------------------------------------------- the clay of the canal bank (line A)

        /// <summary>
        /// "Na margem do canal, o barro está mole e escuro, bom de moldar." A heap of dark wet clay where the bank was
        /// dug, the hole with water standing in it, clay cut out in lumps and a few reeds at the back.
        /// </summary>
        public static Mesh ClayBank()
        {
            var mb = new MeshBuilder();
            var rng = new Random(21);
            Lump(mb, new Vector3(-0.15f, 0f, -0.25f), new Vector3(0.75f, 0.32f, 0.5f), 1, WetClay);
            Lump(mb, new Vector3(0.45f, 0f, -0.35f), new Vector3(0.4f, 0.22f, 0.35f), 2, WetClayDark);
            // The pit, with standing water.
            Lathe(mb, new Vector3(0.1f, 0f, 0.3f), new[] { new Vector2(0.48f, 0.04f), new Vector2(0.38f, 0.07f), new Vector2(0.3f, 0.02f), new Vector2(0f, 0.02f) },
                new[] { WetClay, WetClay, WetClayDark, Water }, 12);
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(Range(rng, -0.7f, 0.7f), 0f, Range(rng, 0.45f, 0.65f) * (i % 2 == 0 ? 1f : 0.2f) - 0.05f);
                if (Mathf.Abs(p.x - 0.1f) < 0.35f && p.z > 0.1f) p.x += 0.5f;
                mb.Box(p + Vector3.up * 0.06f, new Vector3(0.18f, 0.12f, 0.14f), Quaternion.Euler(Range(rng, -10f, 10f), Range(rng, 0f, 90f), Range(rng, -8f, 8f)),
                    Vary(rng, WetClay, 0.12f));
            }
            for (int i = 0; i < 9; i++)
            {
                var root = new Vector3(Range(rng, -0.75f, 0.75f), 0f, Range(rng, -0.62f, -0.48f));
                float h = Range(rng, 0.45f, 0.9f);
                mb.Box(root + Vector3.up * (h * 0.5f), new Vector3(0.025f, h, 0.025f), Quaternion.Euler(Range(rng, -12f, 12f), 0f, Range(rng, -12f, 12f)),
                    Vary(rng, ReedGreen, 0.15f));
            }
            return mb.ToMesh("Clay Bank");
        }

        // ---------------------------------------------------------------- the reed bucket (line B)

        /// <summary>
        /// "Um balde de junco trançado, vedado com betume, encostado no posto da estrada." A bucket of woven reed rows,
        /// its foot and lip sealed with bitumen, a rope handle, leaning on a short wooden road post with a rope round it.
        /// </summary>
        public static Mesh ReedBucket()
        {
            var mb = new MeshBuilder();
            // The road post at the back.
            mb.Box(new Vector3(0f, 0.62f, -0.3f), new Vector3(0.16f, 1.24f, 0.16f), Quaternion.Euler(-3f, 0f, 2f), Wood);
            mb.Box(new Vector3(0f, 1.27f, -0.32f), new Vector3(0.2f, 0.06f, 0.2f), Quaternion.Euler(-3f, 0f, 2f), WoodDark);
            mb.Box(new Vector3(0f, 0.95f, -0.3f), new Vector3(0.19f, 0.05f, 0.19f), Rope);
            // The bucket, leaning back against it.
            var bucket = new MeshBuilder();
            const int rows = 7;
            const float height = 0.42f;
            for (int i = 0; i < rows; i++)
            {
                float y0 = i * height / rows, y1 = (i + 1) * height / rows;
                float r0 = Mathf.Lerp(0.17f, 0.23f, y0 / height), r1 = Mathf.Lerp(0.17f, 0.23f, y1 / height);
                Color c = i == 0 ? Bitumen : (i % 2 == 0 ? Reed : ReedDark);
                Lathe(bucket, Vector3.zero, new[] { new Vector2(r0, y0), new Vector2(r1, y1) }, new[] { c, c }, 12);
            }
            Lathe(bucket, Vector3.zero, new[] { new Vector2(0.235f, height), new Vector2(0.24f, height + 0.03f), new Vector2(0.21f, height + 0.03f),
                new Vector2(0.2f, 0.04f), new Vector2(0f, 0.04f) }, new[] { Bitumen, Bitumen, Bitumen, Bitumen, Bitumen }, 12);
            Lathe(bucket, Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.17f, 0f) }, new[] { Bitumen, Bitumen }, 12);
            var arc = new Vector3[7];
            var radii = new float[arc.Length];
            var colors = new Color[arc.Length];
            for (int i = 0; i < arc.Length; i++)
            {
                float a = Mathf.PI * i / (arc.Length - 1);
                arc[i] = new Vector3(Mathf.Cos(a) * 0.23f, height + 0.02f + Mathf.Sin(a) * 0.2f, 0f);
                radii[i] = 0.014f;
                colors[i] = Rope;
            }
            bucket.Tube(arc, radii, colors, 5);
            mb.Append(bucket, Matrix4x4.TRS(new Vector3(0.02f, 0f, -0.02f), Quaternion.Euler(-14f, 25f, 0f), Vector3.one));
            return mb.ToMesh("Reed Bucket");
        }

        // ---------------------------------------------------------------- the brick mould (the brickyard)

        /// <summary>
        /// "Uma forma de tijolo ao lado de um monte de barro molhado." A wooden mould with a handle, packed with clay; the
        /// heap of wet clay mixed with straw beside it; three bricks just turned out of the mould.
        /// </summary>
        public static Mesh BrickMould()
        {
            var mb = new MeshBuilder();
            var rng = new Random(7);
            // The mould: a frame for one brick, its handle and the clay in it, struck level.
            var m = new Vector3(-0.15f, 0f, 0.05f);
            const float iw = 0.34f, id = 0.34f, t = 0.04f, h = 0.09f;
            mb.Box(m + new Vector3(0f, h * 0.5f, id * 0.5f + t * 0.5f), new Vector3(iw + 2f * t, h, t), Wood);
            mb.Box(m + new Vector3(0f, h * 0.5f, -id * 0.5f - t * 0.5f), new Vector3(iw + 2f * t, h, t), Wood);
            mb.Box(m + new Vector3(iw * 0.5f + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, id), Wood);
            mb.Box(m + new Vector3(-iw * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, id), Wood);
            mb.Box(m + new Vector3(iw * 0.5f + t + 0.12f, h * 0.6f, 0f), new Vector3(0.24f, 0.04f, 0.05f), WoodDark);
            mb.Box(m + new Vector3(0f, h * 0.45f, 0f), new Vector3(iw, h * 0.9f, id), WetBrick);
            // The heap of wet clay, with straw through it.
            var heap = new Vector3(-0.35f, 0f, -0.3f);
            Lump(mb, heap, new Vector3(0.38f, 0.26f, 0.3f), 5, WetClay);
            for (int i = 0; i < 12; i++)
            {
                float a = Range(rng, 0f, Mathf.PI * 2f);
                var p = heap + new Vector3(Mathf.Cos(a) * 0.3f, Range(rng, 0.05f, 0.2f), Mathf.Sin(a) * 0.22f);
                mb.Box(p, new Vector3(0.14f, 0.008f, 0.008f), Quaternion.Euler(Range(rng, -30f, 30f), Range(rng, 0f, 180f), Range(rng, -30f, 30f)), Straw);
            }
            // Three bricks just turned out, drying in a row.
            for (int i = 0; i < 3; i++)
                mb.Box(new Vector3(0.3f + (i % 2) * 0.02f, 0.04f, -0.32f + i * 0.38f), new Vector3(0.32f, 0.08f, 0.32f),
                    Quaternion.Euler(0f, Range(rng, -4f, 4f), 0f), Vary(rng, i == 2 ? WetBrick : Brick, 0.06f));
            return mb.ToMesh("Brick Mould");
        }

        // ---------------------------------------------------------------- Anu's altar (line C)

        /// <summary>Height of the ash in the altar bowl: where the flame of <c>line_c.lit</c> stands.</summary>
        public const float AltarFireHeight = 1.2f;

        /// <summary>
        /// "O altar de Anu está frio. Resta cinza velha." An altar of mud brick, whitewashed with gypsum like the White
        /// Temple, its sides stepped in the niches of Uruk's temple walls, and on top a bronze bowl of grey ash.
        /// </summary>
        public static Mesh AnuAltar()
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0f, 0.1f, 0f), new Vector3(1.3f, 0.2f, 1.3f), GypsumShade);
            mb.Box(new Vector3(0f, 0.55f, 0f), new Vector3(0.95f, 0.7f, 0.95f), Gypsum);
            mb.Box(new Vector3(0f, 0.96f, 0f), new Vector3(1.12f, 0.12f, 1.12f), Gypsum);
            // Niches: vertical recesses and buttresses down each face.
            for (int side = 0; side < 4; side++)
            {
                var rot = Quaternion.Euler(0f, side * 90f, 0f);
                for (int k = -1; k <= 1; k++)
                    mb.Box(rot * new Vector3(k * 0.3f, 0.55f, 0.485f), new Vector3(0.12f, 0.64f, 0.03f), rot, k == 0 ? GypsumShade : Gypsum);
            }
            // The bowl and its cold ash.
            Vector2[] bowl = { new Vector2(0f, 1.02f), new Vector2(0.25f, 1.03f), new Vector2(0.42f, 1.12f), new Vector2(0.46f, 1.24f), new Vector2(0.41f, 1.24f),
                new Vector2(0.37f, 1.15f), new Vector2(0f, AltarFireHeight - 0.02f) };
            Lathe(mb, Vector3.zero, bowl, new[] { Bronze, Bronze, Bronze, Bronze, Bronze, Ash, Ash }, 14);
            var rng = new Random(4);
            for (int i = 0; i < 6; i++)
                mb.Octahedron(new Vector3(Range(rng, -0.2f, 0.2f), AltarFireHeight, Range(rng, -0.2f, 0.2f)), 0.06f, i % 2 == 0 ? Cinder : Ash);
            return mb.ToMesh("Anu Altar");
        }

        /// <summary>
        /// The fire back on Anu's altar (from <c>line_c.lit</c>): tongues of flame leaning together out of the bowl, for
        /// the map's glowing fire material. White in the vertices; the material gives the colour.
        /// </summary>
        public static Mesh AltarFlame()
        {
            var mb = new MeshBuilder();
            var tongues = new (Vector3 at, float height, float width, float lean)[]
            {
                (new Vector3(0f, 0f, 0f), 0.95f, 0.2f, 0f), (new Vector3(0.12f, 0f, 0.05f), 0.65f, 0.15f, 14f),
                (new Vector3(-0.11f, 0f, 0.07f), 0.7f, 0.15f, -12f), (new Vector3(0.03f, 0f, -0.13f), 0.6f, 0.14f, 10f),
                (new Vector3(-0.06f, 0f, -0.08f), 0.5f, 0.12f, -16f), (new Vector3(0.16f, 0f, -0.09f), 0.42f, 0.1f, 20f),
            };
            for (int i = 0; i < tongues.Length; i++)
            {
                var (at, height, width, lean) = tongues[i];
                var rot = Quaternion.Euler(lean * 0.6f, i * 47f, lean);
                var bottom = at;
                var top = at + rot * (Vector3.up * height);
                var waist = Vector3.Lerp(bottom, top, 0.32f);
                var ring = new Vector3[5];
                for (int k = 0; k < ring.Length; k++)
                    ring[k] = waist + rot * (Quaternion.Euler(0f, k * 72f + i * 13f, 0f) * Vector3.forward * width);
                for (int k = 0; k < ring.Length; k++)
                {
                    int j = (k + 1) % ring.Length;
                    var outward = (ring[k] + ring[j]) * 0.5f - waist;
                    TriFacing(mb, top, ring[k], ring[j], outward + (top - waist) * 0.1f, Color.white);
                    TriFacing(mb, bottom, ring[k], ring[j], outward - (top - waist) * 0.1f, Color.white);
                }
            }
            return mb.ToMesh("Altar Flame");
        }

        // ---------------------------------------------------------------- the clay on the Scribe's desk

        /// <summary>The clay the player brought: a wet lump and a fresh tablet already pressed flat from it.</summary>
        public static Mesh DeskClay()
        {
            var mb = new MeshBuilder();
            Lump(mb, new Vector3(-0.12f, 0f, 0f), new Vector3(0.14f, 0.09f, 0.12f), 9, WetClay);
            mb.Box(new Vector3(0.14f, 0.018f, 0.02f), new Vector3(0.13f, 0.035f, 0.17f), Quaternion.Euler(0f, 12f, 0f), C(0.5f, 0.41f, 0.3f));
            return mb.ToMesh("Desk Clay");
        }

        // ---------------------------------------------------------------- the furrow at the shaduf (line B)

        /// <summary>
        /// The irrigation furrow behind the shaduf, along Z (6 m): two low banks of earth and between them either the
        /// cracked dry bed or the water running in it.
        /// </summary>
        public static Mesh Furrow(bool water)
        {
            var mb = new MeshBuilder();
            var rng = new Random(water ? 2 : 1);
            const float length = 6f;
            foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 6; i++)
            {
                float z = -length * 0.5f + (i + 0.5f) * length / 6f;
                mb.Frustum(new Vector3(s * 0.62f, 0f, z), 0.42f, length / 6f + 0.02f, 0.16f + Range(rng, -0.02f, 0.02f), 0.12f, 0f, Vary(rng, Mud, 0.06f));
            }
            mb.Box(new Vector3(0f, 0.01f, 0f), new Vector3(0.84f, 0.02f, length), water ? WetClay : DryEarth);
            if (water)
            {
                mb.Box(new Vector3(0f, 0.06f, 0f), new Vector3(0.8f, 0.02f, length - 0.05f), Water);
                for (int i = 0; i < 9; i++)
                    mb.Box(new Vector3(Range(rng, -0.25f, 0.25f), 0.072f, Range(rng, -2.7f, 2.7f)), new Vector3(Range(rng, 0.08f, 0.2f), 0.004f, Range(rng, 0.3f, 0.7f)), WaterLight);
            }
            else
            {
                for (int i = 0; i < 16; i++)
                    mb.Box(new Vector3(Range(rng, -0.3f, 0.3f), 0.023f, Range(rng, -2.8f, 2.8f)), new Vector3(0.015f, 0.004f, Range(rng, 0.2f, 0.5f)),
                        Quaternion.Euler(0f, Range(rng, -50f, 50f), 0f), Crack);
            }
            return mb.ToMesh(water ? "Furrow Water" : "Furrow Dry");
        }

        // ---------------------------------------------------------------- the cone mosaic (final puzzle)

        private const int MosaicColumns = 15, MosaicRows = 11;
        private const float ConeStep = 0.085f, ConeRadius = 0.038f;

        /// <summary>
        /// "Uma parede de cones de argila com as pontas em vermelho, preto e branco. No meio do desenho, faltam cones."
        /// A panel of real cone heads at hand height on the gate tower's mosaic (facing +Z, its back on z = 0), in the
        /// same red, black and white diamonds as the wall's texture. <paramref name="complete"/> false leaves a diamond of
        /// empty sockets in the middle: bare mortar with the holes where the cones were pushed in.
        /// </summary>
        public static Mesh MosaicPanel(bool complete)
        {
            var mb = new MeshBuilder();
            float w = MosaicColumns * ConeStep + 0.08f, h = MosaicRows * ConeStep + 0.08f;
            mb.Box(new Vector3(0f, 0f, 0.01f), new Vector3(w, h, 0.02f), MosaicGap);
            for (int row = 0; row < MosaicRows; row++)
            for (int col = 0; col < MosaicColumns; col++)
            {
                float x = (col - (MosaicColumns - 1) * 0.5f + (row % 2) * 0.5f) * ConeStep;
                if (Mathf.Abs(x) > w * 0.5f - ConeRadius) continue;
                float y = (row - (MosaicRows - 1) * 0.5f) * ConeStep * 0.9f;
                bool missing = !complete && Mathf.Abs(col - 7) + Mathf.Abs(row - 5) <= 3;
                var at = new Vector3(x, y, 0.02f);
                if (missing) ConeHead(mb, at, ConeRadius * 0.6f, 0.002f, MosaicGap * 0.55f);
                else ConeHead(mb, at, ConeRadius, 0.035f, ConeColor(col, row));
            }
            return mb.ToMesh(complete ? "Mosaic Panel Complete" : "Mosaic Panel Gap");
        }

        /// <summary>The wall texture's diamonds: rows in bands of seven, a zigzag of red around black on white.</summary>
        private static Color ConeColor(int col, int row)
        {
            int r = row % 7, band = row / 7;
            int tri = Mathf.Abs((col + (band % 2) * 4) % 8 - 4);
            return r == tri || r == 6 - tri ? ConeRed : (r > tri && r < 6 - tri ? ConeBlack : ConeWhite);
        }

        /// <summary>The basket of loose cones on the floor below the gap: a reed basket and cones lying in and around it.</summary>
        public static Mesh ConeBasket()
        {
            var mb = new MeshBuilder();
            var rng = new Random(3);
            Lathe(mb, Vector3.zero, new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.26f, 0.22f), new Vector2(0.28f, 0.24f),
                new Vector2(0.25f, 0.24f), new Vector2(0.23f, 0.2f), new Vector2(0f, 0.17f) }, new[] { ReedDark, Reed, Reed, ReedDark, ReedDark, Reed, Reed }, 12);
            for (int i = 0; i < 9; i++)
            {
                var p = new Vector3(Range(rng, -0.15f, 0.15f), 0.2f, Range(rng, -0.15f, 0.15f));
                LooseCone(mb, p, Quaternion.Euler(Range(rng, -60f, 60f), Range(rng, 0f, 360f), 0f) * Vector3.up, ConeColor(i * 3, i));
            }
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(0.35f + Range(rng, 0f, 0.2f), 0.025f, Range(rng, -0.25f, 0.25f));
                LooseCone(mb, p, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f) * Vector3.forward, i % 3 == 0 ? ConeRed : (i % 3 == 1 ? ConeBlack : ConeWhite));
            }
            return mb.ToMesh("Cone Basket");
        }

        /// <summary>A clay cone lying loose: the pale clay body narrowing to a point, its broad head dipped in colour.</summary>
        private static void LooseCone(MeshBuilder mb, Vector3 head, Vector3 axis, Color tip)
        {
            axis.Normalize();
            var points = new[] { head, head - axis * 0.012f, head - axis * 0.12f };
            mb.Tube(points, new[] { 0.026f, 0.026f, 0.006f }, new[] { tip, ClayPale, ClayPale }, 6);
            ConeHead(mb, head, 0.026f, 0f, tip, axis);
        }

        /// <summary>An octagonal cone head on a wall facing <paramref name="normal"/> (default +Z), standing out by <paramref name="depth"/>.</summary>
        private static void ConeHead(MeshBuilder mb, Vector3 at, float radius, float depth, Color color, Vector3? normal = null)
        {
            var n = normal ?? Vector3.forward;
            var u = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var v = Vector3.Cross(n, u);
            const int sides = 8;
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                ring[i] = at + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius;
            }
            var face = at + n * depth;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Vector3 a = ring[i] + n * depth, b = ring[j] + n * depth;
                TriFacing(mb, face, a, b, n, color);
                if (Mathf.Abs(depth) > 0.001f)
                    mb.QuadFacing(ring[i], a, b, ring[j], (ring[i] + ring[j]) * 0.5f - at, color, color, color, color);
            }
        }

        // ---------------------------------------------------------------- shapes

        /// <summary>
        /// A surface of revolution whose faces point to the right of the profile as it is walked (from the axis at the
        /// bottom, out, up, over the rim and down inside), so tops, rims and insides all face the right way.
        /// </summary>
        private static void Lathe(MeshBuilder mb, Vector3 center, System.Collections.Generic.IList<Vector2> profile,
            System.Collections.Generic.IList<Color> colors, int segments)
        {
            for (int k = 0; k < profile.Count - 1; k++)
            {
                Vector2 d = profile[k + 1] - profile[k];
                for (int j = 0; j < segments; j++)
                {
                    float a0 = j * Mathf.PI * 2f / segments, a1 = (j + 1) * Mathf.PI * 2f / segments, am = (a0 + a1) * 0.5f;
                    Vector3 P(Vector2 p, float a) => center + new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x);
                    var outward = new Vector3(Mathf.Cos(am), 0f, Mathf.Sin(am)) * d.y + Vector3.up * -d.x;
                    mb.QuadFacing(P(profile[k], a0), P(profile[k + 1], a0), P(profile[k + 1], a1), P(profile[k], a1), outward,
                        colors[k], colors[k + 1], colors[k + 1], colors[k]);
                }
            }
        }

        private static void TriFacing(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color color)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f) mb.Tri(a, b, c, color);
            else mb.Tri(a, c, b, color);
        }

        /// <summary>A rounded, slightly irregular heap sitting on y = <paramref name="center"/>.y (its lower half is cut away).</summary>
        private static void Lump(MeshBuilder mb, Vector3 center, Vector3 radii, int seed, Color color)
        {
            var rng = new Random(seed);
            const int rings = 4, sides = 9;
            var points = new Vector3[rings + 1, sides];
            for (int r = 0; r <= rings; r++)
            for (int s = 0; s < sides; s++)
            {
                float v = Mathf.PI * 0.5f * r / rings, a = Mathf.PI * 2f * (s + (r % 2) * 0.5f) / sides;
                float k = r == rings ? 1f : 1f + Range(rng, -0.12f, 0.12f);
                points[r, s] = center + new Vector3(Mathf.Cos(v) * Mathf.Cos(a) * radii.x * k, Mathf.Sin(v) * radii.y * (r == 0 ? 0f : 1f) * k,
                    Mathf.Cos(v) * Mathf.Sin(a) * radii.z * k);
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < sides; s++)
            {
                int sn = (s + 1) % sides;
                Vector3 p0 = points[r, s], p1 = points[r, sn], p2 = points[r + 1, sn], p3 = points[r + 1, s];
                var outward = (p0 + p1 + p2 + p3) * 0.25f - center;
                var shade = Vary(rng, color, 0.05f);
                TriFacing(mb, p0, p1, p2, outward, shade);
                TriFacing(mb, p0, p2, p3, outward, shade);
            }
        }
    }
}
