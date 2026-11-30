using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Atlas.EditorTools.Mesopotamia.MesopotamiaItemIcons;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// Greece item icons, drawn by code as flat silhouettes with a dark outline, the same way as JapanItemIcons (it
    /// shares MesopotamiaItemIcons' Shape, primitives and PNG writer). Only generated when missing, so dropping a real
    /// PNG at the same path replaces the generated one.
    /// </summary>
    internal static class GreeceItemIcons
    {
        public const string Folder = "Assets/_Atlas/Environment/Greece/Textures/Items";

        // One palette for the set: olive greens, bronze, terracotta and black glaze, marble.
        private static readonly Color Leaf = new Color(0.36f, 0.50f, 0.30f);
        private static readonly Color LeafSilver = new Color(0.70f, 0.76f, 0.62f);
        private static readonly Color Twig = new Color(0.45f, 0.32f, 0.20f);
        private static readonly Color Ribbon = new Color(0.62f, 0.16f, 0.12f);
        private static readonly Color RibbonBlue = new Color(0.18f, 0.32f, 0.62f);
        private static readonly Color Gold = new Color(0.92f, 0.74f, 0.30f);
        private static readonly Color Bronze = new Color(0.72f, 0.50f, 0.24f);
        private static readonly Color BronzeLight = new Color(0.90f, 0.70f, 0.38f);
        private static readonly Color BronzeDark = new Color(0.48f, 0.32f, 0.14f);
        private static readonly Color Wood = new Color(0.52f, 0.36f, 0.22f);
        private static readonly Color Iron = new Color(0.62f, 0.64f, 0.68f);
        private static readonly Color Wicker = new Color(0.78f, 0.62f, 0.36f);
        private static readonly Color WickerDark = new Color(0.56f, 0.42f, 0.22f);
        private static readonly Color Clay = new Color(0.78f, 0.42f, 0.22f);
        private static readonly Color Glaze = new Color(0.12f, 0.10f, 0.09f);
        private static readonly Color Broth = new Color(0.20f, 0.13f, 0.10f);
        private static readonly Color Olive = new Color(0.30f, 0.36f, 0.16f);
        private static readonly Color OliveDark = new Color(0.20f, 0.14f, 0.16f);
        private static readonly Color Marble = new Color(0.94f, 0.92f, 0.86f);
        private static readonly Color MarbleShade = new Color(0.78f, 0.75f, 0.70f);

        public static readonly (string id, Func<Shape> draw)[] Icons =
        {
            ("fragment_a", () => Branch(Ribbon, 20f)),
            ("fragment_b", () => Branch(Bronze, -18f)),
            ("fragment_c", () => Branch(RibbonBlue, 0f)),
            ("item.symbols", Basket),
            ("item.spear", SpearAndShield),
            ("item.olives", Olives),
            ("item.broth", BrothBowl),
            ("item.mask", Mask)
        };

        [MenuItem("Atlas/Greece/Generate Item Icons")]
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

        // ------------------------------------------------------------ the three branches

        /// <summary>
        /// A third of a wild-olive crown: a curved twig with narrow leaves, silver underneath, tied with a ribbon. The
        /// three differ only in the ribbon and the lean, so they read as one crown in three pieces.
        /// </summary>
        private static Shape Branch(Color ribbon, float lean)
        {
            var shape = new Shape();
            // The twig: a gentle arc, drawn as a chain of short segments.
            var points = new List<Vector2>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f, a = Mathf.Lerp(200f, 340f, t) * Mathf.Deg2Rad;
                points.Add(Rot(new Vector2(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 0.72f + 0.42f), lean));
            }
            for (int i = 0; i < points.Count - 1; i++) shape.Add(Segment(points[i], points[i + 1], 0.04f), Twig);
            // Leaves in pairs along the twig, pointing outward from the arc.
            for (int i = 1; i < points.Count - 1; i++)
            {
                Vector2 along = (points[i + 1] - points[i - 1]).normalized;
                float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 c = points[i] + Rot(along, side * 70f) * 0.17f;
                    shape.Add(Box(c, new Vector2(0.16f, 0.055f), 0.055f, angle + side * 55f), i % 2 == 0 ? Leaf : LeafSilver);
                }
            }
            Vector2 knot = points[4];
            return shape
                .Add(Triangle(knot, knot + new Vector2(-0.18f, -0.42f), knot + new Vector2(-0.02f, -0.40f)), ribbon)
                .Add(Triangle(knot, knot + new Vector2(0.20f, -0.40f), knot + new Vector2(0.04f, -0.44f)), ribbon)
                .Add(Disc(knot, 0.09f), ribbon);
        }

        // ------------------------------------------------------------ mission item

        /// <summary>The basket of symbols: woven wicker, with an owl's head and a trident's tines showing above the rim.</summary>
        private static Shape Basket()
        {
            var body = Intersect(Box(new Vector2(0f, -0.30f), new Vector2(0.64f, 0.40f), 0.18f),
                HalfPlane(new Vector2(-1f, 0.06f), new Vector2(1f, 0.06f), Vector2.up));
            var shape = new Shape()
                // What sticks out: a trident (left) and an owl's head (right).
                .Add(Segment(new Vector2(-0.30f, 0.0f), new Vector2(-0.30f, 0.72f), 0.035f), BronzeDark)
                .Add(Union(Segment(new Vector2(-0.46f, 0.52f), new Vector2(-0.14f, 0.52f), 0.03f),
                    Segment(new Vector2(-0.46f, 0.52f), new Vector2(-0.46f, 0.74f), 0.03f),
                    Segment(new Vector2(-0.14f, 0.52f), new Vector2(-0.14f, 0.74f), 0.03f)), BronzeDark)
                .Add(Disc(new Vector2(0.26f, 0.22f), 0.24f), MarbleShade)
                .Add(Disc(new Vector2(0.17f, 0.26f), 0.07f), Marble, false)
                .Add(Disc(new Vector2(0.35f, 0.26f), 0.07f), Marble, false)
                .Add(Disc(new Vector2(0.17f, 0.26f), 0.03f), Glaze, false)
                .Add(Disc(new Vector2(0.35f, 0.26f), 0.03f), Glaze, false)
                .Add(body, Wicker)
                .Add(Box(new Vector2(0f, 0.08f), new Vector2(0.70f, 0.07f), 0.05f), WickerDark);
            for (int i = 0; i < 4; i++)
                shape.Add(Intersect(Box(new Vector2(0f, -0.10f - i * 0.16f), new Vector2(0.70f, 0.02f)), body), WickerDark, false);
            return shape;
        }

        // ------------------------------------------------------------ kept items

        /// <summary>Hoplite spear behind a round bronze aspis with a rim and a central boss.</summary>
        private static Shape SpearAndShield()
        {
            const float deg = 50f;
            return new Shape()
                .Add(Segment(Rot(new Vector2(-0.95f, 0f), deg), Rot(new Vector2(0.70f, 0f), deg), 0.035f), Wood)
                .Add(Triangle(Rot(new Vector2(0.66f, 0.08f), deg), Rot(new Vector2(0.66f, -0.08f), deg), Rot(new Vector2(0.98f, 0f), deg)), Iron)
                .Add(Disc(new Vector2(-0.08f, -0.10f), 0.62f), BronzeDark)
                .Add(Disc(new Vector2(-0.08f, -0.10f), 0.52f), Bronze, false)
                .Add(Disc(new Vector2(-0.08f, -0.10f), 0.12f), BronzeLight, false)
                .Add(Segment(new Vector2(-0.42f, 0.18f), new Vector2(-0.26f, 0.32f), 0.04f), BronzeLight, false);
        }

        /// <summary>A handful of olives on a leaf.</summary>
        private static Shape Olives() => new Shape()
            .Add(Box(new Vector2(0.10f, 0.30f), new Vector2(0.44f, 0.12f), 0.12f, 20f), Leaf)
            .Add(Box(new Vector2(0.0f, -0.20f), new Vector2(0.22f, 0.30f), 0.22f, 30f), Olive)
            .Add(Box(new Vector2(-0.38f, -0.06f), new Vector2(0.20f, 0.28f), 0.20f, -15f), OliveDark)
            .Add(Box(new Vector2(0.38f, -0.26f), new Vector2(0.20f, 0.27f), 0.20f, 60f), Olive)
            .Add(Disc(new Vector2(-0.08f, -0.06f), 0.05f), LeafSilver, false)
            .Add(Disc(new Vector2(-0.44f, 0.08f), 0.04f), LeafSilver, false);

        /// <summary>The black broth in a black-glazed bowl with a terracotta band.</summary>
        private static Shape BrothBowl()
        {
            var bowl = Intersect(Box(new Vector2(0f, -0.10f), new Vector2(0.70f, 0.52f), 0.50f),
                HalfPlane(new Vector2(-1f, 0.18f), new Vector2(1f, 0.18f), Vector2.up));
            return new Shape()
                .Add(Box(new Vector2(0f, -0.62f), new Vector2(0.24f, 0.07f), 0.03f), Glaze)
                .Add(bowl, Glaze)
                .Add(Intersect(Box(new Vector2(0f, -0.02f), new Vector2(0.80f, 0.06f)), bowl), Clay, false)
                .Add(Box(new Vector2(0f, 0.20f), new Vector2(0.62f, 0.07f), 0.06f), Broth)
                .Add(Segment(new Vector2(-0.18f, 0.40f), new Vector2(-0.10f, 0.62f), 0.03f), new Color(1f, 1f, 1f, 0.5f), false)
                .Add(Segment(new Vector2(0.12f, 0.36f), new Vector2(0.20f, 0.58f), 0.03f), new Color(1f, 1f, 1f, 0.5f), false);
        }

        /// <summary>A white theatre mask with dark eye holes and an open mouth, hung from a red cord.</summary>
        private static Shape Mask()
        {
            var face = Union(Box(new Vector2(0f, 0.04f), new Vector2(0.50f, 0.62f), 0.40f),
                Disc(new Vector2(0f, 0.30f), 0.52f));
            return new Shape()
                .Add(Arc(new Vector2(0f, 0.70f), 0.22f, 0.03f), Ribbon)
                .Add(face, Marble)
                .Add(Intersect(Disc(new Vector2(0.26f, -0.04f), 0.52f), face), MarbleShade, false)
                .Add(Box(new Vector2(-0.20f, 0.22f), new Vector2(0.12f, 0.07f), 0.06f, 8f), Glaze, false)
                .Add(Box(new Vector2(0.20f, 0.22f), new Vector2(0.12f, 0.07f), 0.06f, -8f), Glaze, false)
                .Add(Segment(new Vector2(-0.32f, 0.36f), new Vector2(-0.08f, 0.32f), 0.025f), Glaze, false)
                .Add(Segment(new Vector2(0.32f, 0.36f), new Vector2(0.08f, 0.32f), 0.025f), Glaze, false)
                .Add(Box(new Vector2(0f, -0.30f), new Vector2(0.16f, 0.10f), 0.09f), Glaze, false)
                .Add(Disc(new Vector2(0f, 0.08f), 0.04f), MarbleShade, false)
                .Add(Disc(new Vector2(0f, 0.68f), 0.06f), Gold);
        }
    }
}
