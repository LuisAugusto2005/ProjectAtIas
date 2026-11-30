using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Atlas.EditorTools.Mesopotamia.MesopotamiaItemIcons;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// Brazil item icons, drawn by code as flat silhouettes with a dark outline, the same way as
    /// MesopotamiaItemIcons (it shares that class's Shape, primitives and PNG writer). Only generated when
    /// missing, so dropping a real PNG at the same path replaces the generated one.
    /// <para>
    /// The palette is the level's own: urucum red and jenipapo black over the pale ground of the tupiguarani
    /// ceramic, plus river clay, forest green and straw.
    /// </para>
    /// </summary>
    internal static class BrazilItemIcons
    {
        public const string Folder = "Assets/_Atlas/Environment/Brazil/Textures/Items";

        private static readonly Color Urucum = new Color(0.72f, 0.20f, 0.12f);
        private static readonly Color UrucumDark = new Color(0.50f, 0.13f, 0.09f);
        private static readonly Color Jenipapo = new Color(0.14f, 0.12f, 0.14f);
        private static readonly Color Ground = new Color(0.90f, 0.86f, 0.76f);
        private static readonly Color Clay = new Color(0.66f, 0.42f, 0.28f);
        private static readonly Color ClayDark = new Color(0.46f, 0.28f, 0.18f);
        private static readonly Color Gourd = new Color(0.78f, 0.68f, 0.40f);
        private static readonly Color GourdDark = new Color(0.56f, 0.46f, 0.24f);
        private static readonly Color Water = new Color(0.30f, 0.60f, 0.72f);
        private static readonly Color Leaf = new Color(0.20f, 0.46f, 0.24f);
        private static readonly Color LeafLight = new Color(0.36f, 0.64f, 0.34f);
        private static readonly Color Root = new Color(0.60f, 0.44f, 0.30f);
        private static readonly Color RootPale = new Color(0.86f, 0.83f, 0.74f);
        private static readonly Color Bark = new Color(0.44f, 0.32f, 0.22f);
        private static readonly Color Wood = new Color(0.54f, 0.40f, 0.26f);
        private static readonly Color Cord = new Color(0.74f, 0.66f, 0.48f);
        private static readonly Color Seed = new Color(0.42f, 0.30f, 0.16f);
        private static readonly Color Feather = new Color(0.82f, 0.46f, 0.16f);
        private static readonly Color Fish = new Color(0.62f, 0.62f, 0.58f);
        private static readonly Color Flour = new Color(0.94f, 0.91f, 0.82f);
        private static readonly Color Straw = new Color(0.80f, 0.70f, 0.44f);

        public static readonly (string id, Func<Shape> draw)[] Icons =
        {
            // Objetivo: o que a terra dá, o que a água traz, o que o fogo acaba.
            ("fragment_a", Igacaba),
            ("fragment_b", WaterGourd),
            ("fragment_c", Maraca),
            // Missão.
            ("item.raizes", Roots),
            ("item.cabaca", EmptyGourd),
            ("item.barro", ClayLump),
            ("item.sementes", Seeds),
            ("item.toras", Log),
            ("item.folhas", Leaves),
            // Guardados: a arma e os consumíveis do duelo.
            ("item.arco", Bow),
            ("item.peixe", SmokedFish),
            ("item.farinha", FlourBasket),
            ("item.ervas", HerbBundle)
        };

        [MenuItem("Atlas/Brazil/Generate Item Icons")]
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
            return made;
        }

        // ------------------------------------------------------------------ objetivo

        /// <summary>Igaçaba: the big bellied jar of the plaza, painted red and black over the pale ground.</summary>
        private static Shape Igacaba() => new Shape()
            .Add(Union(
                Disc(new Vector2(0f, -0.18f), 0.60f),
                Box(new Vector2(0f, 0.44f), new Vector2(0.26f, 0.22f), 0.08f)), Ground)
            .Add(Box(new Vector2(0f, 0.62f), new Vector2(0.36f, 0.08f), 0.06f), Clay)
            .Add(Intersect(Disc(new Vector2(0f, -0.18f), 0.60f),
                Box(new Vector2(0f, 0.02f), new Vector2(0.62f, 0.09f), 0f)), Urucum, false)
            .Add(Intersect(Disc(new Vector2(0f, -0.18f), 0.60f),
                Box(new Vector2(0f, -0.26f), new Vector2(0.62f, 0.05f), 0f)), Jenipapo, false)
            .Add(Intersect(Disc(new Vector2(0f, -0.18f), 0.60f),
                Box(new Vector2(0f, -0.50f), new Vector2(0.62f, 0.07f), 0f)), Urucum, false);

        /// <summary>The full gourd: the two-lobed cabaça with a cord, water showing through the neck.</summary>
        private static Shape WaterGourd() => new Shape()
            .Add(Union(
                Disc(new Vector2(0f, -0.26f), 0.50f),
                Disc(new Vector2(0f, 0.30f), 0.30f),
                Box(new Vector2(0f, 0.02f), new Vector2(0.24f, 0.26f), 0.10f)), Gourd)
            .Add(Box(new Vector2(0f, 0.56f), new Vector2(0.14f, 0.12f), 0.05f), GourdDark)
            .Add(Intersect(Disc(new Vector2(0f, -0.26f), 0.50f),
                Box(new Vector2(0f, -0.46f), new Vector2(0.52f, 0.30f), 0f)), Water, false)
            .Add(Segment(new Vector2(-0.30f, 0.16f), new Vector2(0.30f, 0.16f), 0.045f), Cord, false);

        /// <summary>Maracá: the gourd rattle on its handle, feathers at the top, painted red and black.</summary>
        private static Shape Maraca() => new Shape()
            .Add(Segment(new Vector2(0f, -0.72f), new Vector2(0f, 0.10f), 0.075f), Wood)
            .Add(Disc(new Vector2(0f, 0.22f), 0.40f), Ground)
            .Add(Intersect(Disc(new Vector2(0f, 0.22f), 0.40f),
                Box(new Vector2(0f, 0.30f), new Vector2(0.42f, 0.07f), 0f)), Urucum, false)
            .Add(Intersect(Disc(new Vector2(0f, 0.22f), 0.40f),
                Box(new Vector2(0f, 0.10f), new Vector2(0.42f, 0.05f), 0f)), Jenipapo, false)
            .Add(Segment(new Vector2(-0.06f, 0.58f), new Vector2(-0.34f, 0.92f), 0.07f), Feather)
            .Add(Segment(new Vector2(0.06f, 0.58f), new Vector2(0.30f, 0.94f), 0.07f), Urucum)
            .Add(Segment(new Vector2(-0.22f, -0.40f), new Vector2(0.22f, -0.40f), 0.05f), Cord, false);

        // ------------------------------------------------------------------ missão

        /// <summary>Three thick manioc roots, brown skin and pale flesh at the cut.</summary>
        private static Shape Roots()
        {
            var shape = new Shape();
            (Vector2 a, Vector2 b)[] at =
            {
                (new Vector2(-0.46f, 0.46f), new Vector2(-0.12f, -0.52f)),
                (new Vector2(0.02f, 0.56f), new Vector2(0.10f, -0.56f)),
                (new Vector2(0.50f, 0.42f), new Vector2(0.26f, -0.50f))
            };
            foreach (var (a, b) in at) shape.Add(Segment(a, b, 0.17f), Root);
            foreach (var (a, _) in at) shape.Add(Disc(a, 0.14f), RootPale, false);
            return shape;
        }

        /// <summary>The same cabaça, empty: no water, and the stopper out.</summary>
        private static Shape EmptyGourd() => new Shape()
            .Add(Union(
                Disc(new Vector2(0f, -0.26f), 0.50f),
                Disc(new Vector2(0f, 0.30f), 0.30f),
                Box(new Vector2(0f, 0.02f), new Vector2(0.24f, 0.26f), 0.10f)), Gourd)
            .Add(Box(new Vector2(0f, 0.58f), new Vector2(0.17f, 0.07f), 0.05f), GourdDark)
            .Add(Segment(new Vector2(-0.30f, 0.16f), new Vector2(0.30f, 0.16f), 0.045f), Cord, false);

        /// <summary>A lump of river clay, still wet, with the thumb marks of whoever dug it out.</summary>
        private static Shape ClayLump() => new Shape()
            .Add(Union(
                Disc(new Vector2(-0.18f, -0.10f), 0.44f),
                Disc(new Vector2(0.24f, 0.06f), 0.38f),
                Disc(new Vector2(0.06f, -0.30f), 0.34f)), Clay)
            .Add(Segment(new Vector2(-0.22f, 0.10f), new Vector2(-0.04f, -0.06f), 0.06f), ClayDark, false)
            .Add(Segment(new Vector2(0.14f, 0.22f), new Vector2(0.32f, 0.06f), 0.06f), ClayDark, false);

        /// <summary>A handful of hard dry seeds, the ones that go inside the maracá.</summary>
        private static Shape Seeds()
        {
            var shape = new Shape();
            Vector2[] at =
            {
                new Vector2(-0.34f, 0.26f), new Vector2(0.06f, 0.40f), new Vector2(0.40f, 0.18f),
                new Vector2(-0.44f, -0.16f), new Vector2(-0.06f, -0.02f), new Vector2(0.32f, -0.22f),
                new Vector2(-0.18f, -0.48f), new Vector2(0.14f, -0.56f)
            };
            foreach (var p in at) shape.Add(Box(p, new Vector2(0.17f, 0.12f), 0.11f, 24f), Seed);
            return shape;
        }

        /// <summary>A short brazilwood log: brown bark, and the red heartwood at the cut.</summary>
        private static Shape Log() => new Shape()
            .Add(Box(new Vector2(-0.06f, 0f), new Vector2(0.62f, 0.30f), 0.12f), Bark)
            .Add(Disc(new Vector2(0.50f, 0f), 0.30f), UrucumDark)
            .Add(Disc(new Vector2(0.50f, 0f), 0.17f), Urucum, false)
            .Add(Segment(new Vector2(-0.56f, 0.12f), new Vector2(0.16f, 0.16f), 0.035f), ClayDark, false)
            .Add(Segment(new Vector2(-0.52f, -0.14f), new Vector2(0.10f, -0.10f), 0.035f), ClayDark, false);

        /// <summary>Two hard glossy leaves from the crack of the high rock.</summary>
        private static Shape Leaves() => new Shape()
            .Add(Box(new Vector2(-0.22f, 0.10f), new Vector2(0.22f, 0.46f), 0.21f, 24f), Leaf)
            .Add(Box(new Vector2(0.26f, -0.06f), new Vector2(0.20f, 0.42f), 0.19f, -18f), LeafLight)
            .Add(Segment(new Vector2(-0.22f, 0.50f), new Vector2(-0.22f, -0.30f), 0.025f), LeafLight, false)
            .Add(Segment(new Vector2(-0.14f, -0.44f), new Vector2(0.18f, -0.52f), 0.05f), Bark, false);

        // ------------------------------------------------------------------ guardados

        /// <summary>The bow, strung, with one arrow across it.</summary>
        private static Shape Bow() => new Shape()
            .Add(Intersect(Arc(new Vector2(0.34f, 0f), 0.78f, 0.075f),
                Box(new Vector2(-0.30f, 0f), new Vector2(0.72f, 0.80f), 0f)), Wood)
            .Add(Segment(new Vector2(-0.30f, 0.72f), new Vector2(-0.30f, -0.72f), 0.03f), Cord, false)
            .Add(Segment(new Vector2(-0.52f, 0f), new Vector2(0.62f, 0f), 0.035f), Straw)
            .Add(Triangle(new Vector2(0.62f, 0f), new Vector2(0.44f, 0.13f), new Vector2(0.44f, -0.13f)), Jenipapo)
            .Add(Segment(new Vector2(-0.52f, 0f), new Vector2(-0.68f, 0.14f), 0.045f), Feather, false)
            .Add(Segment(new Vector2(-0.52f, 0f), new Vector2(-0.68f, -0.14f), 0.045f), Feather, false);

        /// <summary>A fish slow-roasted on the moquém, still on its stick.</summary>
        private static Shape SmokedFish() => new Shape()
            .Add(Segment(new Vector2(-0.76f, -0.30f), new Vector2(0.76f, -0.18f), 0.04f), Wood)
            .Add(Box(new Vector2(-0.02f, 0.10f), new Vector2(0.50f, 0.28f), 0.26f, -6f), Fish)
            .Add(Triangle(new Vector2(-0.48f, 0.10f), new Vector2(-0.78f, 0.38f), new Vector2(-0.78f, -0.16f)), Fish)
            .Add(Disc(new Vector2(0.30f, 0.18f), 0.07f), Jenipapo, false)
            .Add(Segment(new Vector2(-0.16f, 0.34f), new Vector2(0.12f, 0.32f), 0.05f), ClayDark, false)
            .Add(Segment(new Vector2(-0.18f, -0.10f), new Vector2(0.10f, -0.12f), 0.05f), ClayDark, false);

        /// <summary>A straw basket with a heap of manioc flour in it.</summary>
        private static Shape FlourBasket() => new Shape()
            .Add(Intersect(Disc(new Vector2(0f, 0.08f), 0.56f),
                Box(new Vector2(0f, 0.34f), new Vector2(0.60f, 0.30f), 0f)), Flour)
            .Add(Intersect(Disc(new Vector2(0f, 0.02f), 0.62f),
                Box(new Vector2(0f, -0.34f), new Vector2(0.64f, 0.38f), 0f)), Straw)
            .Add(Box(new Vector2(0f, 0.02f), new Vector2(0.62f, 0.07f), 0.04f), GourdDark, false)
            .Add(Segment(new Vector2(-0.34f, -0.26f), new Vector2(0.34f, -0.26f), 0.035f), GourdDark, false);

        /// <summary>A bundle of the pajé's herbs, tied with a fibre cord.</summary>
        private static Shape HerbBundle()
        {
            var shape = new Shape();
            (Vector2 a, Vector2 b, Color c)[] at =
            {
                (new Vector2(-0.10f, -0.56f), new Vector2(-0.52f, 0.52f), Leaf),
                (new Vector2(0f, -0.58f), new Vector2(-0.10f, 0.72f), LeafLight),
                (new Vector2(0.10f, -0.56f), new Vector2(0.44f, 0.56f), Leaf)
            };
            foreach (var (a, b, c) in at) shape.Add(Segment(a, b, 0.11f), c);
            shape.Add(Box(new Vector2(0f, -0.26f), new Vector2(0.26f, 0.09f), 0.05f), Cord);
            return shape;
        }
    }
}
