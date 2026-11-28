using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Atlas.EditorTools.Mesopotamia.MesopotamiaItemIcons;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// Japan item icons, drawn by code as flat silhouettes with a dark outline, the same way as
    /// MesopotamiaItemIcons (it shares that class's Shape, primitives and PNG writer). Only generated
    /// when missing, so dropping a real PNG at the same path replaces the generated one.
    /// </summary>
    internal static class JapanItemIcons
    {
        public const string Folder = "Assets/_Atlas/Environment/Japan/Textures/Items";

        // One palette for the set: bronze, jade, lacquer black, indigo, warm earth.
        private static readonly Color Bronze = new Color(0.62f, 0.42f, 0.20f);
        private static readonly Color BronzeLight = new Color(0.80f, 0.62f, 0.30f);
        private static readonly Color Mirror = new Color(0.90f, 0.88f, 0.78f);
        private static readonly Color Jade = new Color(0.30f, 0.68f, 0.50f);
        private static readonly Color JadeDark = new Color(0.12f, 0.40f, 0.30f);
        private static readonly Color JadeLight = new Color(0.68f, 0.92f, 0.80f);
        private static readonly Color Cord = new Color(0.62f, 0.16f, 0.16f);
        private static readonly Color Leaf = new Color(0.14f, 0.38f, 0.22f);
        private static readonly Color LeafLight = new Color(0.30f, 0.58f, 0.36f);
        private static readonly Color Bark = new Color(0.42f, 0.28f, 0.18f);
        private static readonly Color Paper = new Color(0.97f, 0.96f, 0.92f);
        private static readonly Color Charcoal = new Color(0.20f, 0.19f, 0.20f);
        private static readonly Color Ember = new Color(1f, 0.52f, 0.14f);
        private static readonly Color Amber = new Color(0.78f, 0.46f, 0.12f);
        private static readonly Color AmberDark = new Color(0.55f, 0.30f, 0.08f);
        private static readonly Color AmberLight = new Color(0.94f, 0.72f, 0.32f);
        private static readonly Color Cork = new Color(0.72f, 0.55f, 0.35f);
        private static readonly Color Indigo = new Color(0.16f, 0.24f, 0.48f);
        private static readonly Color IndigoDark = new Color(0.09f, 0.14f, 0.30f);
        private static readonly Color Lacquer = new Color(0.13f, 0.12f, 0.15f);
        private static readonly Color Wrap = new Color(0.86f, 0.80f, 0.68f);
        private static readonly Color Bowl = new Color(0.52f, 0.38f, 0.28f);
        private static readonly Color BowlDark = new Color(0.34f, 0.24f, 0.18f);
        private static readonly Color Foam = new Color(0.50f, 0.68f, 0.25f);
        private static readonly Color FoamLight = new Color(0.74f, 0.86f, 0.46f);
        private static readonly Color Rice = new Color(0.97f, 0.96f, 0.92f);
        private static readonly Color Nori = new Color(0.10f, 0.16f, 0.12f);

        public static readonly (string id, Func<Shape> draw)[] Icons =
        {
            ("fragment_a", MirrorIcon),
            ("fragment_b", Magatama),
            ("fragment_c", Sakaki),
            ("item.charcoal", CharcoalPile),
            ("item.lamp_oil", OilJar),
            ("item.luggage", Furoshiki),
            ("item.katana", Katana),
            ("item.matcha", Chawan),
            ("item.onigiri", Onigiri)
        };

        [MenuItem("Atlas/Japan/Generate Item Icons")]
        public static void GenerateMenu()
        {
            int made = GenerateAll(out var sprites);
            Debug.Log($"[Itens] {sprites.Count} ícones em {Folder} ({made} gerados agora).");
        }

        /// <summary>Makes what is missing and returns the sprites by item id. Idempotent.</summary>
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

        // ------------------------------------------------------------ helpers

        /// <summary>A point given in a frame rotated by <paramref name="degrees"/>.</summary>
        private static Vector2 R(float x, float y, float degrees) => Rot(new Vector2(x, y), degrees);

        /// <summary>Offsets a shape outwards, which rounds the corners of a polygon shrunk beforehand.</summary>
        private static Func<Vector2, float> Grow(Func<Vector2, float> f, float by) => p => f(p) - by;

        // ------------------------------------------------------------ fragments

        /// <summary>Bronze mirror: round disc, pale polished face, highlight, cord loop on top.</summary>
        private static Shape MirrorIcon() => new Shape()
            .Add(Arc(new Vector2(0f, 0.44f), 0.17f, 0.045f), Cord)
            .Add(Box(new Vector2(0f, 0.46f), new Vector2(0.10f, 0.08f), 0.04f), Bronze)
            .Add(Disc(new Vector2(0f, -0.12f), 0.60f), BronzeLight)
            .Add(Disc(new Vector2(0f, -0.12f), 0.46f), Mirror)
            .Add(Disc(new Vector2(0f, -0.12f), 0.10f), Bronze, false)
            .Add(Segment(new Vector2(-0.32f, 0.08f), new Vector2(-0.16f, 0.24f), 0.045f), Color.white, false)
            .Add(Disc(new Vector2(-0.38f, -0.02f), 0.03f), Color.white, false);

        /// <summary>Magatama: a comma-shaped jade bead, threaded on a cord.</summary>
        private static Shape Magatama()
        {
            var bead = Union(
                Disc(new Vector2(-0.05f, 0.18f), 0.32f), Disc(new Vector2(0.12f, -0.06f), 0.27f),
                Disc(new Vector2(0.20f, -0.28f), 0.21f), Disc(new Vector2(0.12f, -0.48f), 0.15f),
                Disc(new Vector2(-0.04f, -0.58f), 0.10f));
            var hole = new Vector2(-0.10f, 0.26f);
            return new Shape()
                .Add(Union(Segment(hole, new Vector2(-0.60f, 0.80f), 0.04f),
                    Segment(hole, new Vector2(0.50f, 0.80f), 0.04f)), Cord)
                .Add(bead, Jade)
                .Add(Intersect(Disc(new Vector2(0.16f, -0.10f), 0.36f), bead), JadeDark, false)
                .Add(Intersect(Disc(new Vector2(-0.12f, 0.20f), 0.27f), bead), Jade, false)
                .Add(Disc(hole, 0.07f), JadeDark, false)
                .Add(Segment(new Vector2(-0.30f, 0.34f), new Vector2(-0.20f, 0.44f), 0.04f), JadeLight, false);
        }

        /// <summary>Sakaki: a branch with glossy dark oval leaves and a white zigzag shide streamer.</summary>
        private static Shape Sakaki()
        {
            Vector2 a = new Vector2(-0.50f, -0.74f), b = new Vector2(0.34f, 0.62f);
            var shape = new Shape().Add(Segment(a, b, 0.05f), Bark);
            for (int i = 0; i < 3; i++)
            {
                Vector2 at = Vector2.Lerp(a, b, 0.45f + i * 0.20f);
                shape.Add(Box(at + new Vector2(-0.24f, 0.06f), new Vector2(0.12f, 0.22f), 0.12f, 55f), Leaf)
                     .Add(Box(at + new Vector2(0.24f, -0.04f), new Vector2(0.12f, 0.22f), 0.12f, -55f), Leaf)
                     .Add(Segment(at + new Vector2(-0.30f, 0.14f), at + new Vector2(-0.20f, 0.02f), 0.025f), LeafLight, false);
            }
            shape.Add(Box(b + new Vector2(0.02f, 0.14f), new Vector2(0.12f, 0.24f), 0.12f, -20f), Leaf)
                 .Add(Segment(b + new Vector2(-0.01f, 0.28f), b + new Vector2(0.02f, 0.10f), 0.025f), LeafLight, false);
            // Shide: paper streamer folded in zigzag, hung from the branch.
            Vector2[] zig =
            {
                new Vector2(-0.14f, -0.16f), new Vector2(0.14f, -0.28f), new Vector2(-0.04f, -0.44f),
                new Vector2(0.22f, -0.56f), new Vector2(0.04f, -0.72f)
            };
            for (int i = 0; i < zig.Length - 1; i++) shape.Add(Segment(zig[i], zig[i + 1], 0.055f), Paper);
            return shape;
        }

        // ------------------------------------------------------------ mission items

        /// <summary>Pine charcoal: stacked black sticks, ember-orange at the ends.</summary>
        private static Shape CharcoalPile()
        {
            (Vector2 c, float half, float angle)[] sticks =
            {
                (new Vector2(0f, -0.50f), 0.56f, 3f), (new Vector2(0.02f, -0.28f), 0.48f, -6f),
                (new Vector2(-0.04f, -0.06f), 0.40f, 8f), (new Vector2(0.06f, 0.16f), 0.30f, -10f)
            };
            var shape = new Shape();
            foreach (var (c, half, angle) in sticks)
            {
                var body = Box(c, new Vector2(half, 0.10f), 0.045f, angle);
                shape.Add(body, Charcoal)
                     .Add(Intersect(Disc(c + Rot(new Vector2(half - 0.03f, 0f), angle), 0.075f), body), Ember, false)
                     .Add(Intersect(Disc(c + Rot(new Vector2(-half + 0.03f, 0f), angle), 0.05f), body),
                         new Color(Ember.r, Ember.g, Ember.b, 0.6f), false);
            }
            return shape;
        }

        /// <summary>Oil jar: squat amber-glazed jar with a cork stopper.</summary>
        private static Shape OilJar()
        {
            var body = Box(new Vector2(0f, -0.22f), new Vector2(0.60f, 0.46f), 0.40f);
            return new Shape()
                .Add(Box(new Vector2(0f, 0.16f), new Vector2(0.24f, 0.18f), 0.05f), Amber)
                .Add(body, Amber)
                .Add(Intersect(Box(new Vector2(0f, -0.14f), new Vector2(0.62f, 0.05f)), body), AmberDark, false)
                .Add(Box(new Vector2(0f, 0.36f), new Vector2(0.28f, 0.07f), 0.04f), AmberDark)
                .Add(Box(new Vector2(0f, 0.54f), new Vector2(0.17f, 0.14f), 0.06f), Cork)
                .Add(Segment(new Vector2(-0.40f, -0.04f), new Vector2(-0.30f, 0.12f), 0.045f), AmberLight, false);
        }

        /// <summary>Furoshiki: a knotted indigo cloth bundle with a dotted pattern.</summary>
        private static Shape Furoshiki()
        {
            var body = Box(new Vector2(0f, -0.28f), new Vector2(0.66f, 0.46f), 0.40f);
            var shape = new Shape()
                // Cloth ends sticking out of the knot.
                .Add(Triangle(new Vector2(-0.06f, 0.22f), new Vector2(-0.52f, 0.62f), new Vector2(-0.20f, 0.70f)), Indigo)
                .Add(Triangle(new Vector2(0.06f, 0.22f), new Vector2(0.52f, 0.62f), new Vector2(0.20f, 0.70f)), Indigo)
                .Add(body, Indigo);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                var at = new Vector2(-0.45f + col * 0.30f + (row % 2) * 0.15f, -0.08f - row * 0.28f);
                shape.Add(Intersect(Disc(at, 0.055f), body), Paper, false);
            }
            return shape
                .Add(Disc(new Vector2(0f, 0.20f), 0.17f), IndigoDark)
                .Add(Segment(new Vector2(-0.46f, -0.02f), new Vector2(-0.12f, 0.12f), 0.03f), IndigoDark, false)
                .Add(Segment(new Vector2(0.46f, -0.02f), new Vector2(0.12f, 0.12f), 0.03f), IndigoDark, false);
        }

        // ------------------------------------------------------------ kept items

        /// <summary>Katana in its black scabbard: wrapped hilt, round guard, drawn along a diagonal.</summary>
        private static Shape Katana()
        {
            const float deg = 40f;
            var shape = new Shape()
                .Add(Union(Segment(R(-0.30f, 0f, deg), R(0.40f, 0.03f, deg), 0.085f),
                    Segment(R(0.40f, 0.03f, deg), R(0.95f, 0.14f, deg), 0.085f)), Lacquer)
                .Add(Segment(R(-0.90f, 0f, deg), R(-0.30f, 0f, deg), 0.075f), Cord)
                .Add(Segment(R(-0.10f, 0.03f, deg), R(0.80f, 0.12f, deg), 0.015f), new Color(0.45f, 0.45f, 0.55f), false);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.80f + i * 0.12f;
                shape.Add(Segment(R(x, -0.06f, deg), R(x + 0.07f, 0.06f, deg), 0.018f), Wrap, false);
            }
            return shape
                .Add(Disc(R(-0.94f, 0f, deg), 0.08f), Bronze)
                .Add(Disc(R(-0.26f, 0f, deg), 0.15f), BronzeLight)
                .Add(Disc(R(-0.26f, 0f, deg), 0.05f), Bronze, false);
        }

        /// <summary>Chawan: tea bowl seen from the side, green foam heaped on top.</summary>
        private static Shape Chawan()
        {
            var body = Intersect(Box(new Vector2(0f, -0.14f), new Vector2(0.62f, 0.54f), 0.46f),
                HalfPlane(new Vector2(-1f, 0.28f), new Vector2(1f, 0.28f), Vector2.up));
            return new Shape()
                .Add(Box(new Vector2(0f, -0.64f), new Vector2(0.26f, 0.08f), 0.03f), BowlDark)
                .Add(body, Bowl)
                .Add(Intersect(Box(new Vector2(0f, -0.38f), new Vector2(0.70f, 0.07f)), body), BowlDark, false)
                .Add(Segment(new Vector2(-0.44f, 0.08f), new Vector2(-0.36f, -0.18f), 0.04f), new Color(0.70f, 0.56f, 0.42f), false)
                .Add(Box(new Vector2(0f, 0.30f), new Vector2(0.52f, 0.10f), 0.10f), Foam)
                .Add(Disc(new Vector2(-0.22f, 0.40f), 0.10f), FoamLight, false)
                .Add(Disc(new Vector2(0.04f, 0.44f), 0.11f), FoamLight, false)
                .Add(Disc(new Vector2(0.28f, 0.39f), 0.09f), FoamLight, false);
        }

        /// <summary>Onigiri: white rounded rice triangle with a dark nori band at the base.</summary>
        private static Shape Onigiri()
        {
            var rice = Grow(Triangle(new Vector2(0f, 0.46f), new Vector2(-0.50f, -0.38f), new Vector2(0.50f, -0.38f)), 0.14f);
            return new Shape()
                .Add(rice, Rice)
                .Add(Intersect(Box(new Vector2(0f, -0.30f), new Vector2(0.70f, 0.22f)), rice), Nori, false)
                .Add(Segment(new Vector2(-0.12f, 0.44f), new Vector2(-0.30f, 0.12f), 0.035f), Color.white, false)
                .Add(Disc(new Vector2(0.14f, 0.18f), 0.025f), new Color(0.82f, 0.80f, 0.74f), false)
                .Add(Disc(new Vector2(-0.06f, 0.02f), 0.025f), new Color(0.82f, 0.80f, 0.74f), false);
        }
    }
}
