using UnityEngine;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>Material slots of the Brazil level meshes (see BrazilSceneBuilder.CreatePalette).</summary>
    internal static class BSlot
    {
        public const int Thatch = 0, ThatchDark = 1, Wood = 2, WoodDark = 3, Bark = 4, Clay = 5, ClayLight = 6, Urucum = 7,
            Jenipapo = 8, FeatherRed = 9, FeatherBlue = 10, FeatherYellow = 11, Fiber = 12, Stone = 13, Ash = 14, Leaf = 15,
            Moss = 16, Amethyst = 17, Glow = 18, Ember = 19, Dark = 20, CraterRock = 21, Root = 22, Skin = 23, SkinDark = 24,
            Count = 25;
    }

    /// <summary>
    /// Blockout recipes for the Brazil level: the houses and objects of a village inspired by the 16th-century accounts
    /// of the coastal Tupi peoples, the crater of Tupã, and the plants of the Atlantic Forest. Every recipe builds in
    /// local space, origin on the ground, front towards +Z. Sizes are game-scale approximations.
    /// </summary>
    internal static class BrazilArchitecture
    {
        // ================================================================== village

        /// <summary>
        /// Maloca: a long communal house, its arched roof of palm thatch reaching down to the ground, rounded at both
        /// ends. Long axis along X, the main door in the middle of the +Z side (towards the plaza), a door at each end.
        /// </summary>
        public static void Maloca(MeshBuilder b, System.Random rng, float length, float width, float height)
        {
            const int segments = 9;
            float hw = width * 0.5f, hl = length * 0.5f;
            // Clamped: in floats Sin(PI) is a tiny negative number, and Pow of a negative number is NaN.
            float Arch(float a) => height * Mathf.Pow(Mathf.Max(Mathf.Sin(a), 0f), 0.8f);
            Vector3 Profile(float a) => new Vector3(0f, Arch(a), hw * Mathf.Cos(a));
            // Barrel vault along the length: one thatch strip per arch segment, with a darker roll where strips overlap.
            for (int i = 0; i < segments; i++)
            {
                Vector3 p0 = Profile(Mathf.PI * i / segments), p1 = Profile(Mathf.PI * (i + 1) / segments);
                Vector3 mid = (p0 + p1) * 0.5f, dir = (p1 - p0).normalized, normal = new Vector3(0f, mid.y, mid.z * 1.3f).normalized;
                b.Box(mid, new Vector3(length, 0.4f, (p1 - p0).magnitude + 0.12f), Quaternion.LookRotation(dir, normal), i % 2 == 0 ? BSlot.Thatch : BSlot.ThatchDark);
                b.Box(p1 + normal * 0.18f, new Vector3(length + 0.05f, 0.16f, 0.22f), Quaternion.LookRotation(dir, normal), BSlot.ThatchDark);
            }
            b.Push(new Vector3(0f, height + 0.1f, 0f), Quaternion.Euler(0f, 0f, 90f));
            b.Cylinder(new Vector3(0f, -hl - 0.6f, 0f), 0.18f, 0.18f, length + 1.2f, 6, BSlot.WoodDark); // ridge pole
            b.Pop();
            // Rounded ends: quarter arches turned round the end of the vault.
            for (int side = -1; side <= 1; side += 2)
            {
                var end = new Vector3(side * hl, 0f, 0f);
                const int slices = 7, rings = 5;
                for (int s = 0; s < slices; s++)
                {
                    float phi = Mathf.Lerp(-90f, 90f, (s + 0.5f) / slices) * Mathf.Deg2Rad;
                    var outward = new Vector3(side * Mathf.Cos(phi), 0f, Mathf.Sin(phi));
                    for (int r = 0; r < rings; r++)
                    {
                        float a0 = Mathf.PI * 0.5f * r / rings, a1 = Mathf.PI * 0.5f * (r + 1) / rings;
                        Vector3 q0 = end + outward * (hw * Mathf.Cos(a0)) + Vector3.up * Arch(a0);
                        Vector3 q1 = end + outward * (hw * Mathf.Cos(a1)) + Vector3.up * Arch(a1);
                        Vector3 mid = (q0 + q1) * 0.5f, dir = (q1 - q0).normalized, normal = (mid - end + Vector3.up * 0.5f).normalized;
                        float across = hw * Mathf.Cos((a0 + a1) * 0.5f) * Mathf.PI / slices * 1.25f + 0.35f;
                        b.Box(mid, new Vector3(across, 0.4f, (q1 - q0).magnitude + 0.1f), Quaternion.LookRotation(dir, normal), (r + s) % 2 == 0 ? BSlot.Thatch : BSlot.ThatchDark);
                    }
                }
                // End door: a low dark opening under a little thatch hood.
                var door = new Vector3(side * (hl + hw * 0.92f), 0f, 0f);
                b.Box(door + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 1.3f), BSlot.Dark);
                b.Box(door + new Vector3(side * 0.3f, 1.95f, 0f), new Vector3(1f, 0.25f, 1.9f), BSlot.ThatchDark);
            }
            // Main door towards the plaza: a short porch with posts and a thatch canopy.
            float doorZ = hw - 0.3f;
            b.Box(new Vector3(0f, 1.05f, doorZ), new Vector3(1.6f, 2.1f, 1.4f), BSlot.Dark);
            for (int s = -1; s <= 1; s += 2) b.Cylinder(new Vector3(s * 1.1f, 0f, doorZ + 1.3f), 0.1f, 0.09f, 2.3f, 6, BSlot.Wood);
            b.Push(new Vector3(0f, 2.3f, doorZ + 0.8f), Quaternion.Euler(0f, 0f, 0f));
            b.Shed(Vector3.zero, 2.8f, 2.2f, -0.35f, 0.25f, 0.18f, BSlot.ThatchDark);
            b.Pop();
            // Things by the door: jars, a mat, a bench.
            Igacaba(b, new Vector3(-2.4f, 0f, doorZ + 1.6f), Range(rng, 0.7f, 0.9f));
            b.Block(new Vector3(2.6f, 0f, doorZ + 1.8f), new Vector3(1.8f, 0.03f, 1.2f), BSlot.Fiber);
            if (rng.NextDouble() < 0.5) Bench(b, new Vector3(3.8f, 0f, doorZ + 3f), 90f);
        }

        /// <summary>One stake of a palisade, its top cut to a point.</summary>
        public static void Stake(MeshBuilder b, Vector3 p, float height, float radius)
        {
            b.Cylinder(p + Vector3.down * 0.5f, radius, radius * 0.92f, height + 0.5f - 0.35f, 6, BSlot.Wood);
            b.Cylinder(p + Vector3.up * (height - 0.35f), radius * 0.92f, 0f, 0.35f, 6, BSlot.Wood);
        }

        /// <summary>Fire pit: a ring of stones, crossed logs and glowing embers.</summary>
        public static void FirePit(MeshBuilder b, float radius)
        {
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                b.Blob(new Vector3(Mathf.Cos(a) * radius, 0.12f, Mathf.Sin(a) * radius), new Vector3(0.32f, 0.22f, 0.28f) * (radius / 1.1f), 0.2f, i + 3, BSlot.Stone, 3, 6);
            }
            b.Cylinder(new Vector3(0f, -0.05f, 0f), radius * 0.85f, radius * 0.85f, 0.08f, 12, BSlot.Ash);
            b.Cylinder(new Vector3(0f, 0f, 0f), radius * 0.5f, radius * 0.35f, 0.1f, 10, BSlot.Ember);
            for (int i = 0; i < 4; i++)
            {
                b.Push(new Vector3(0f, 0.2f, 0f), Quaternion.Euler(0f, i * 45f, 75f));
                b.Cylinder(new Vector3(0f, -radius * 0.7f, 0f), 0.08f, 0.07f, radius * 1.4f, 6, i % 2 == 0 ? BSlot.Ash : BSlot.WoodDark);
                b.Pop();
            }
        }

        /// <summary>Moquém: a wooden grill on forked posts over a low fire, with fish smoking on it.</summary>
        public static void Moquem(MeshBuilder b)
        {
            const float h = 0.85f;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                var foot = new Vector3(sx * 0.75f, 0f, sz * 0.55f);
                b.Cylinder(foot, 0.06f, 0.05f, h, 6, BSlot.Wood);
                b.Box(foot + new Vector3(0f, h + 0.08f, 0f), new Vector3(0.05f, 0.2f, 0.18f), Quaternion.Euler(20f * sz, 0f, 0f), BSlot.Wood);
            }
            for (int sz = -1; sz <= 1; sz += 2) b.Box(new Vector3(0f, h, sz * 0.55f), new Vector3(1.7f, 0.07f, 0.07f), BSlot.WoodDark);
            for (int i = 0; i < 8; i++) b.Box(new Vector3(Mathf.Lerp(-0.65f, 0.65f, i / 7f), h + 0.05f, 0f), new Vector3(0.04f, 0.04f, 1.3f), BSlot.WoodDark);
            for (int i = 0; i < 4; i++)
                b.Blob(new Vector3(Mathf.Lerp(-0.45f, 0.45f, i / 3f), h + 0.12f, (i % 2) * 0.2f - 0.1f), new Vector3(0.09f, 0.06f, 0.3f), 0.1f, i, BSlot.Clay, 2, 6);
            b.Cylinder(new Vector3(0f, -0.04f, 0f), 0.45f, 0.45f, 0.06f, 10, BSlot.Ash);
            b.Cylinder(new Vector3(0f, 0f, 0f), 0.25f, 0.15f, 0.08f, 8, BSlot.Ember);
        }

        /// <summary>Igaçaba: a big clay jar (for cauim or for storing food), half sunk into the ground, painted bands.</summary>
        public static void Igacaba(MeshBuilder b, Vector3 p, float scale)
        {
            float s = scale;
            b.Cylinder(p + Vector3.down * (0.15f * s), 0.32f * s, 0.6f * s, 0.6f * s, 12, BSlot.Clay);
            b.Cylinder(p + Vector3.up * (0.45f * s), 0.6f * s, 0.4f * s, 0.5f * s, 12, BSlot.Clay);
            b.Cylinder(p + Vector3.up * (0.95f * s), 0.4f * s, 0.46f * s, 0.12f * s, 12, BSlot.ClayLight);
            b.Cylinder(p + Vector3.up * (0.5f * s), 0.606f * s, 0.59f * s, 0.07f * s, 12, BSlot.Urucum);
            b.Cylinder(p + Vector3.up * (0.62f * s), 0.57f * s, 0.55f * s, 0.04f * s, 12, BSlot.Jenipapo);
        }

        /// <summary>Clay cooking pot.</summary>
        public static void Pot(MeshBuilder b, Vector3 p, float scale)
        {
            float s = scale;
            b.Cylinder(p, 0.18f * s, 0.32f * s, 0.25f * s, 10, BSlot.Clay);
            b.Cylinder(p + Vector3.up * (0.25f * s), 0.32f * s, 0.27f * s, 0.15f * s, 10, BSlot.Clay);
            b.Cylinder(p + Vector3.up * (0.395f * s), 0.272f * s, 0.272f * s, 0.01f * s, 10, BSlot.Dark);
        }

        /// <summary>Calabash bowl (cuia).</summary>
        public static void Cuia(MeshBuilder b, Vector3 p, float scale) =>
            b.Blob(p + Vector3.up * (0.06f * scale), new Vector3(0.18f, 0.08f, 0.18f) * scale, 0f, 4, BSlot.Wood, 3, 8);

        /// <summary>Hammock of cotton tied between two points, sagging in the middle, with red stripes.</summary>
        public static void Hammock(MeshBuilder b, Vector3 a, Vector3 c, float sag)
        {
            const int n = 10;
            Vector3 along = c - a;
            Vector3 Point(float t) => a + along * t + Vector3.down * (sag * 4f * t * (1f - t));
            for (int i = 0; i < n; i++)
            {
                float t0 = Mathf.Lerp(0.12f, 0.88f, i / (float)n), t1 = Mathf.Lerp(0.12f, 0.88f, (i + 1f) / n);
                Vector3 p0 = Point(t0), p1 = Point(t1), d = p1 - p0;
                float w = Mathf.Lerp(0.5f, 1.15f, Mathf.Sin(Mathf.PI * (t0 + t1) * 0.5f));
                b.Box((p0 + p1) * 0.5f, new Vector3(w, 0.04f, d.magnitude + 0.02f), Quaternion.LookRotation(d, Vector3.up), i % 3 == 1 ? BSlot.Urucum : BSlot.Fiber);
            }
            foreach (var (from, to) in new[] { (a, Point(0.12f)), (c, Point(0.88f)) })
            {
                Vector3 d = to - from;
                b.Box((from + to) * 0.5f, new Vector3(0.05f, 0.05f, d.magnitude), Quaternion.LookRotation(d, Vector3.up), BSlot.Fiber);
            }
        }

        /// <summary>Two posts with a hammock between them (+X axis).</summary>
        public static void HammockPosts(MeshBuilder b, float span)
        {
            for (int s = -1; s <= 1; s += 2) b.Cylinder(new Vector3(s * span * 0.5f, 0f, 0f), 0.11f, 0.09f, 2.1f, 6, BSlot.Wood);
            Hammock(b, new Vector3(-span * 0.5f, 1.75f, 0f), new Vector3(span * 0.5f, 1.75f, 0f), 0.55f);
        }

        /// <summary>Low wooden bench, carved from one piece.</summary>
        public static void Bench(MeshBuilder b, Vector3 p, float yaw)
        {
            b.Push(p, Quaternion.Euler(0f, yaw, 0f));
            b.Block(new Vector3(-0.35f, 0f, 0f), new Vector3(0.14f, 0.26f, 0.36f), BSlot.WoodDark);
            b.Block(new Vector3(0.35f, 0f, 0f), new Vector3(0.14f, 0.26f, 0.36f), BSlot.WoodDark);
            b.Block(new Vector3(0f, 0.26f, 0f), new Vector3(1.05f, 0.1f, 0.4f), BSlot.Wood);
            b.Pop();
        }

        /// <summary>Basket (cesto) of woven fibre, sometimes full of roots.</summary>
        public static void Basket(MeshBuilder b, Vector3 p, float scale, bool roots)
        {
            float s = scale;
            b.Cylinder(p, 0.24f * s, 0.32f * s, 0.42f * s, 10, BSlot.Fiber);
            b.Cylinder(p + Vector3.up * (0.4f * s), 0.33f * s, 0.33f * s, 0.04f * s, 10, BSlot.Thatch);
            if (!roots) return;
            for (int i = 0; i < 4; i++)
            {
                b.Push(p + new Vector3((i % 2 - 0.5f) * 0.18f * s, 0.42f * s, (i / 2 - 0.5f) * 0.18f * s), Quaternion.Euler(80f, i * 50f, 0f));
                b.Cylinder(Vector3.down * (0.15f * s), 0.05f * s, 0.03f * s, 0.32f * s, 6, BSlot.Root);
                b.Pop();
            }
        }

        /// <summary>Wooden mortar with its pestle leaning against it (for pounding manioc and corn).</summary>
        public static void Pilao(MeshBuilder b, Vector3 p)
        {
            b.Cylinder(p, 0.25f, 0.2f, 0.25f, 10, BSlot.WoodDark);
            b.Cylinder(p + Vector3.up * 0.25f, 0.18f, 0.24f, 0.45f, 10, BSlot.WoodDark);
            b.Cylinder(p + Vector3.up * 0.69f, 0.17f, 0.17f, 0.01f, 10, BSlot.Dark);
            b.Push(p + new Vector3(0.18f, 0f, 0.1f), Quaternion.Euler(0f, 0f, -12f));
            b.Cylinder(Vector3.zero, 0.05f, 0.05f, 1.5f, 6, BSlot.Wood);
            b.Pop();
        }

        /// <summary>Simple open shelter: four posts and a gabled roof of thatch (ridge along X).</summary>
        public static void Shelter(MeshBuilder b, float w, float d, float h)
        {
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Cylinder(new Vector3(sx * (w * 0.5f - 0.2f), 0f, sz * (d * 0.5f - 0.2f)), 0.1f, 0.09f, h, 6, BSlot.Wood);
            for (int sz = -1; sz <= 1; sz += 2) b.Box(new Vector3(0f, h, sz * (d * 0.5f - 0.2f)), new Vector3(w, 0.1f, 0.1f), BSlot.WoodDark);
            b.Push(new Vector3(0f, h, 0f), Quaternion.Euler(0f, 90f, 0f));
            b.Gable(Vector3.zero, d + 1.2f, w + 0.8f, 1.5f, BSlot.Thatch);
            for (int i = 1; i < 4; i++)
            {
                float t = i / 4f;
                b.Box(new Vector3((d + 1.2f) * 0.5f * (1f - t), 1.5f * t, 0f), new Vector3(0.1f, 0.12f, w + 0.85f), BSlot.ThatchDark);
                b.Box(new Vector3(-(d + 1.2f) * 0.5f * (1f - t), 1.5f * t, 0f), new Vector3(0.1f, 0.12f, w + 0.85f), BSlot.ThatchDark);
            }
            b.Pop();
        }

        /// <summary>
        /// Manioc flour making under a shelter: the tipiti (a long woven press) hanging from a lever, the grating board,
        /// a trough, baskets of roots, and the clay oven where the grated mass is toasted.
        /// </summary>
        public static void FlourHouse(MeshBuilder b)
        {
            Shelter(b, 8f, 6f, 2.6f);
            // Tipiti: hung from a beam, stretched by a lever weighted at one end; a bowl catches the juice.
            var tipiti = new Vector3(-2.6f, 0f, -1.4f);
            b.Cylinder(tipiti + new Vector3(0f, 0f, -0.3f), 0.08f, 0.07f, 2.5f, 6, BSlot.Wood);
            b.Cylinder(tipiti + new Vector3(0f, 0.75f, 0f), 0.11f, 0.11f, 1.6f, 8, BSlot.Fiber);
            b.Box(tipiti + new Vector3(0f, 0.68f, 0f), new Vector3(0.05f, 0.05f, 1.4f), Quaternion.Euler(-14f, 0f, 0f), BSlot.WoodDark);
            Cuia(b, tipiti + new Vector3(0.1f, 0f, 0.3f), 1.4f);
            // Grating board and trough.
            b.Block(new Vector3(-0.6f, 0f, -1.6f), new Vector3(0.1f, 0.6f, 0.1f), BSlot.Wood);
            b.Box(new Vector3(-0.6f, 0.55f, -1.2f), new Vector3(0.5f, 0.05f, 1f), Quaternion.Euler(25f, 0f, 0f), BSlot.WoodDark);
            b.Block(new Vector3(0.9f, 0f, -1.7f), new Vector3(2.2f, 0.45f, 0.6f), BSlot.WoodDark);
            b.Block(new Vector3(0.9f, 0.4f, -1.7f), new Vector3(2f, 0.06f, 0.45f), BSlot.ClayLight); // grated manioc
            // Clay oven with its big flat griddle and fire hole.
            var oven = new Vector3(1.6f, 0f, 1f);
            b.Cylinder(oven, 1.25f, 1.15f, 0.75f, 14, BSlot.Clay);
            b.Cylinder(oven + Vector3.up * 0.75f, 1.2f, 1.2f, 0.06f, 14, BSlot.ClayLight);
            b.Box(oven + new Vector3(0f, 0.3f, 1.15f), new Vector3(0.6f, 0.45f, 0.2f), BSlot.Ember);
            b.Block(oven + new Vector3(0.4f, 0.81f, 0.1f), new Vector3(0.9f, 0.04f, 0.5f), BSlot.Fiber); // flour drying
            Basket(b, new Vector3(-2f, 0f, 1.6f), 1.1f, true);
            Basket(b, new Vector3(-1.2f, 0f, 2.1f), 1f, true);
            Basket(b, new Vector3(3.6f, 0f, -2f), 0.9f, false);
            for (int i = 0; i < 5; i++)
            {
                b.Push(new Vector3(-3.2f + i * 0.2f, 0.06f, 2.4f), Quaternion.Euler(0f, 10f * i, 90f));
                b.Cylinder(Vector3.down * 0.25f, 0.06f, 0.04f, 0.5f, 6, BSlot.Root);
                b.Pop();
            }
        }

        /// <summary>Canoe made from bark or a hollowed trunk, bow towards +Z, origin at the waterline.</summary>
        public static void Canoe(MeshBuilder b, float length, bool paddle)
        {
            float hl = length * 0.5f;
            b.Block(new Vector3(0f, -0.25f, 0f), new Vector3(0.7f, 0.15f, length * 0.86f), BSlot.Bark);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new Vector3(s * 0.38f, 0.02f, 0f), new Vector3(0.08f, 0.5f, length * 0.86f), Quaternion.Euler(0f, 0f, s * -18f), BSlot.Bark);
            for (int e = -1; e <= 1; e += 2)
            {
                var c = new Vector3(0f, 0f, e * hl * 0.9f);
                Vector3 a0 = new Vector3(-0.42f, -0.3f, e * hl * 0.82f), a1 = new Vector3(0.42f, -0.3f, e * hl * 0.82f);
                Vector3 a2 = new Vector3(0.48f, 0.25f, e * hl * 0.82f), a3 = new Vector3(-0.48f, 0.25f, e * hl * 0.82f);
                Vector3 tipLow = new Vector3(0f, -0.15f, e * hl), tipHigh = new Vector3(0f, 0.38f, e * hl * 1.03f);
                b.Face(BSlot.Bark, c, a0, a3, tipHigh, tipLow);
                b.Face(BSlot.Bark, c, a1, a2, tipHigh, tipLow);
                b.Face(BSlot.Bark, c, a0, a1, tipLow);
            }
            b.Box(new Vector3(0f, -0.16f, 0f), new Vector3(0.6f, 0.02f, length * 0.8f), BSlot.WoodDark);
            if (!paddle) return;
            b.Box(new Vector3(0.12f, -0.08f, -0.4f), new Vector3(0.05f, 0.04f, 1.5f), Quaternion.Euler(0f, 8f, 0f), BSlot.Wood);
            b.Box(new Vector3(0.18f, -0.08f, 0.45f), new Vector3(0.2f, 0.03f, 0.5f), Quaternion.Euler(0f, 8f, 0f), BSlot.Wood);
        }

        /// <summary>Conical fish trap of woven sticks, lying on its side (mouth towards +Z).</summary>
        public static void FishTrap(MeshBuilder b)
        {
            b.Push(new Vector3(0f, 0.32f, 0f), Quaternion.Euler(90f, 0f, 0f));
            b.Cylinder(new Vector3(0f, -0.8f, 0f), 0.08f, 0.32f, 1.6f, 8, BSlot.Fiber, false);
            b.Pop();
        }

        /// <summary>Jirau: a platform of sticks on four posts, for drying and storing things off the ground.</summary>
        public static void Jirau(MeshBuilder b, System.Random rng)
        {
            const float h = 1.2f;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Cylinder(new Vector3(sx * 0.9f, 0f, sz * 0.6f), 0.07f, 0.06f, h, 6, BSlot.Wood);
            for (int i = 0; i < 9; i++) b.Box(new Vector3(Mathf.Lerp(-0.9f, 0.9f, i / 8f), h, 0f), new Vector3(0.07f, 0.06f, 1.4f), BSlot.WoodDark);
            Pot(b, new Vector3(-0.4f, h + 0.03f, 0.1f), 0.9f);
            Basket(b, new Vector3(0.45f, h + 0.03f, -0.1f), 0.8f, rng.NextDouble() < 0.5);
        }

        /// <summary>
        /// Varais: two forked posts, a pole across them, and bunches of seeds and cobs drying on cords, with a
        /// basket at the foot. This is what the "Varais da Praça" interaction box takes its seeds from — before it
        /// existed, that box stood on bare plaza ground and the player pressed E on nothing.
        /// </summary>
        public static void Varais(MeshBuilder b, System.Random rng)
        {
            const float h = 1.75f, half = 1.3f;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Cylinder(new Vector3(s * half, 0f, 0f), 0.08f, 0.065f, h, 6, BSlot.Wood);
                // The fork that holds the pole: two short prongs leaning out of the top.
                for (int k = -1; k <= 1; k += 2)
                    b.Box(new Vector3(s * half + k * 0.05f, h + 0.1f, 0f), new Vector3(0.05f, 0.26f, 0.05f),
                        Quaternion.Euler(0f, 0f, k * 14f), BSlot.Wood);
            }
            b.Cylinder(new Vector3(-half - 0.15f, h + 0.2f, 0f), 0.055f, 0.05f, half * 2f + 0.3f, 6, BSlot.WoodDark);
            // Bunches hanging off the pole: a cord, then seeds or a cob at the end of it.
            for (int i = 0; i < 7; i++)
            {
                float x = Mathf.Lerp(-half + 0.2f, half - 0.2f, i / 6f) + Range(rng, -0.05f, 0.05f);
                float drop = Range(rng, 0.3f, 0.55f);
                b.Box(new Vector3(x, h + 0.2f - drop * 0.5f, 0f), new Vector3(0.012f, drop, 0.012f), BSlot.Fiber);
                var tip = new Vector3(x, h + 0.2f - drop, 0f);
                if (i % 2 == 0)
                    b.Blob(tip + Vector3.down * 0.12f, new Vector3(0.1f, 0.14f, 0.1f), 0.3f, i, BSlot.Leaf, 3, 7);
                else
                    b.Cylinder(tip + Vector3.down * 0.26f, 0.055f, 0.045f, 0.26f, 7, BSlot.FeatherYellow);
            }
            // A mat of seeds spread on the ground under the pole, and the basket they go into.
            b.Box(new Vector3(0f, 0.03f, 0.55f), new Vector3(1.9f, 0.05f, 0.8f), BSlot.Fiber);
            for (int i = 0; i < 9; i++)
                b.Blob(new Vector3(Range(rng, -0.85f, 0.85f), 0.08f, 0.55f + Range(rng, -0.3f, 0.3f)),
                    Vector3.one * 0.05f, 0.4f, i, BSlot.Leaf, 2, 6);
            Basket(b, new Vector3(half - 0.15f, 0f, 0.75f), 0.9f, false);
        }

        /// <summary>Rack with bows and a bundle of arrows leaning on it.</summary>
        public static void BowRack(MeshBuilder b)
        {
            for (int s = -1; s <= 1; s += 2) b.Cylinder(new Vector3(s * 1f, 0f, 0f), 0.06f, 0.05f, 1.7f, 6, BSlot.Wood);
            b.Box(new Vector3(0f, 1.6f, 0f), new Vector3(2.1f, 0.06f, 0.06f), BSlot.WoodDark);
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(-0.7f, 0.7f, i / 3f);
                b.Push(new Vector3(x, 0f, -0.25f), Quaternion.Euler(-9f, 0f, 0f));
                for (int k = 0; k < 3; k++)
                {
                    float y0 = k * 0.62f, bend = k == 1 ? 0.1f : 0f;
                    b.Box(new Vector3(bend, y0 + 0.31f, 0f), new Vector3(0.05f, 0.64f, 0.05f), Quaternion.Euler(0f, 0f, (k - 1) * -8f), BSlot.WoodDark);
                }
                b.Box(new Vector3(-0.06f, 0.93f, 0f), new Vector3(0.01f, 1.8f, 0.01f), BSlot.Fiber); // string
                b.Pop();
            }
            for (int i = 0; i < 7; i++)
            {
                b.Push(new Vector3(0.9f + (i % 3) * 0.05f, 0f, 0.15f + (i / 3) * 0.05f), Quaternion.Euler(-6f, 0f, 4f));
                b.Cylinder(Vector3.zero, 0.012f, 0.012f, 1.5f, 4, BSlot.Wood);
                b.Box(Vector3.up * 0.1f, new Vector3(0.06f, 0.15f, 0.005f), i % 2 == 0 ? BSlot.FeatherRed : BSlot.FeatherBlue);
                b.Pop();
            }
        }

        /// <summary>Feather headdress shown on a carved post: a band with a fan of red, yellow and blue feathers.</summary>
        public static void FeatherStand(MeshBuilder b)
        {
            b.Cylinder(Vector3.zero, 0.07f, 0.06f, 1.4f, 6, BSlot.WoodDark);
            b.Cylinder(new Vector3(0f, 1.4f, 0f), 0.16f, 0.16f, 0.1f, 10, BSlot.Fiber);
            int[] colours = { BSlot.FeatherRed, BSlot.FeatherYellow, BSlot.FeatherBlue };
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(-80f, 80f, i / 12f);
                b.Push(new Vector3(0f, 1.48f, -0.05f), Quaternion.Euler(0f, 0f, a));
                b.Box(new Vector3(0f, 0.28f, 0f), new Vector3(0.07f, 0.5f, 0.01f), colours[i % 3]);
                b.Pop();
            }
        }

        /// <summary>Maracá: a gourd rattle on a handle, crowned with feathers, stuck upright in the ground.</summary>
        public static void Maraca(MeshBuilder b, Vector3 p)
        {
            b.Cylinder(p, 0.03f, 0.03f, 1.1f, 6, BSlot.WoodDark);
            b.Blob(p + Vector3.up * 1.22f, new Vector3(0.14f, 0.17f, 0.14f), 0f, 2, BSlot.Wood, 3, 8);
            b.Box(p + Vector3.up * 1.22f, new Vector3(0.29f, 0.03f, 0.29f), BSlot.Jenipapo);
            for (int i = 0; i < 3; i++)
            {
                b.Push(p + Vector3.up * 1.38f, Quaternion.Euler(0f, i * 60f, (i - 1) * 20f));
                b.Box(Vector3.up * 0.14f, new Vector3(0.05f, 0.26f, 0.01f), i == 1 ? BSlot.FeatherRed : BSlot.FeatherYellow);
                b.Pop();
            }
        }

        /// <summary>Stump of a felled tree, cut level, lighter wood on top.</summary>
        public static void Stump(MeshBuilder b, Vector3 p, float radius, float height, bool burnt)
        {
            b.Cylinder(p + Vector3.down * 0.3f, radius * 1.15f, radius, height + 0.3f, 8, burnt ? BSlot.Ash : BSlot.Bark);
            b.Cylinder(p + Vector3.up * height, radius * 0.95f, radius * 0.95f, 0.02f, 8, burnt ? BSlot.Ash : BSlot.Wood);
        }

        /// <summary>Charred log left by the burning of the clearing (coivara).</summary>
        public static void CharredLog(MeshBuilder b, Vector3 p, float length, float radius, float yaw) => Log(b, p, length, radius, yaw, BSlot.Ash);

        /// <summary>A log lying on the ground, along the direction <paramref name="yaw"/> (degrees, 0 = along X).</summary>
        public static void Log(MeshBuilder b, Vector3 p, float length, float radius, float yaw, int slot)
        {
            b.Push(p + Vector3.up * (radius * 0.7f), Quaternion.Euler(0f, yaw, 90f));
            b.Cylinder(Vector3.down * (length * 0.5f), radius, radius * 0.9f, length, 7, slot);
            b.Pop();
        }

        /// <summary>Round arrival platform of stone with a painted ring in red and black.</summary>
        public static void ArrivalPlatform(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -0.6f, 0f), 4.7f, 4.7f, 0.55f, 18, BSlot.Stone);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 4.1f, 4.1f, 0.52f, 18, BSlot.ClayLight);
            b.RingSector(Vector3.zero, 2.4f, 3.4f, -0.5f, 0.025f, 0f, 360f, 36, BSlot.Urucum, false);
            for (int i = 0; i < 12; i++)
                b.RingSector(Vector3.zero, 2.55f, 3.25f, -0.5f, 0.03f, i * 30f + 4f, i * 30f + 18f, 3, BSlot.Jenipapo, true);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 1.2f, 1.2f, 0.535f, 16, BSlot.Jenipapo);
        }

        /// <summary>Fallen giant tree laid across the river as a bridge (+Z), flattened on top, with vine hand ropes.</summary>
        public static void LogBridge(MeshBuilder b, float length)
        {
            b.Push(new Vector3(0f, -0.5f, 0f), Quaternion.Euler(90f, 0f, 0f));
            b.Cylinder(new Vector3(0f, -length * 0.5f - 1f, 0f), 1.15f, 0.9f, length + 2f, 10, BSlot.Bark);
            b.Pop();
            b.Block(new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.12f, length + 1.5f), BSlot.Wood);
            for (int s = -1; s <= 1; s += 2)
            {
                for (float z = -length * 0.5f; z <= length * 0.5f + 0.1f; z += length / 4f)
                    b.Cylinder(new Vector3(s * 0.85f, 0.4f, z), 0.06f, 0.05f, 1.1f, 6, BSlot.WoodDark);
                b.Box(new Vector3(s * 0.85f, 1.4f, 0f), new Vector3(0.05f, 0.05f, length), BSlot.Leaf);
            }
            // Roots at one end, a broken stump of crown at the other.
            for (int i = 0; i < 6; i++)
            {
                b.Push(new Vector3(0f, -0.2f, -length * 0.5f - 1.2f), Quaternion.Euler(-60f + (i % 3) * 25f, i * 60f, 0f));
                b.Cylinder(Vector3.zero, 0.25f, 0.06f, 2.2f, 6, BSlot.Bark);
                b.Pop();
            }
        }

        // ================================================================== crater of Tupã

        /// <summary>Cluster of purple crystals (hexagonal prisms with pointed tips) growing out of the rock along +Y.</summary>
        public static void CrystalCluster(MeshBuilder b, System.Random rng, float scale)
        {
            int count = 3 + rng.Next(5);
            for (int i = 0; i < count; i++)
            {
                float h = Range(rng, 0.8f, 2.6f) * scale, r = Range(rng, 0.14f, 0.32f) * scale;
                b.Push(new Vector3(Range(rng, -0.4f, 0.4f) * scale, -0.2f, Range(rng, -0.4f, 0.4f) * scale), Quaternion.Euler(Range(rng, -32f, 32f), Range(rng, 0f, 60f), Range(rng, -32f, 32f)));
                b.Cylinder(Vector3.zero, r, r, h, 6, i % 3 == 0 ? BSlot.Glow : BSlot.Amethyst);
                b.Cylinder(Vector3.up * h, r, 0f, r * 2.2f, 6, BSlot.Amethyst);
                b.Pop();
            }
        }

        /// <summary>Glowing pool on the crater floor: a ring of dark stones round a disc of light.</summary>
        public static void GlowPool(MeshBuilder b, float radius)
        {
            b.Cylinder(new Vector3(0f, -0.3f, 0f), radius * 1.15f, radius * 1.15f, 0.38f, 18, BSlot.CraterRock);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), radius, radius, 0.4f, 18, BSlot.Glow);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                b.Blob(new Vector3(Mathf.Cos(a) * radius * 1.2f, 0.15f, Mathf.Sin(a) * radius * 1.2f), new Vector3(0.45f, 0.3f, 0.4f), 0.25f, i + 50, BSlot.CraterRock, 3, 6);
            }
        }

        // ================================================================== plants
        // Vertex colours, single slot 0; alpha is the wind weight read by the vegetation shader.

        /// <summary>
        /// Emergent rainforest giant: a tall straight trunk on flaring buttress roots, a few thick limbs and a broad,
        /// uneven crown far overhead, with lianas hanging down and bromeliads on the limbs.
        /// </summary>
        public static void GiantTree(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float h = Range(rng, 19f, 25f);
            var bark = new Color(0.42f + Range(rng, -0.04f, 0.04f), 0.38f, 0.31f, 0f);
            b.color = bark;
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 0.85f, 0.5f, h * 0.78f + 0.5f, 9, 0);
            int fins = 4 + rng.Next(2);
            for (int i = 0; i < fins; i++)
            {
                float a = i * 360f / fins + Range(rng, -15f, 15f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Vector3 c = dir * 0.85f, o = Vector3.Cross(dir, Vector3.up);
                Vector3 top = c + Vector3.up * Range(rng, 2.2f, 3.2f), foot = c + dir * Range(rng, 1.6f, 2.4f) + Vector3.down * 0.3f, inner = c + Vector3.down * 0.3f;
                // Thin wedge: two faces, a little apart, and the top edge.
                foreach (float s in new[] { -0.12f, 0.12f })
                    b.Face(0, c - o * s * 4f + Vector3.up, inner + o * s, top + o * s, foot + o * s);
                b.Face(0, c + Vector3.up * 0.5f + dir, top - o * 0.12f, top + o * 0.12f, foot + o * 0.12f, foot - o * 0.12f);
            }
            int limbs = 4 + rng.Next(2);
            var tips = new Vector3[limbs];
            for (int i = 0; i < limbs; i++)
            {
                float a = i * 360f / limbs + Range(rng, -25f, 25f);
                var dir = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(Range(rng, 40f, 62f), 0f, 0f) * Vector3.up;
                var from = new Vector3(0f, h * 0.72f, 0f);
                tips[i] = from + dir * Range(rng, 4.5f, 6.5f);
                b.color = new Color(bark.r, bark.g, bark.b, 0.05f);
                Limb(b, from, tips[i], 0.34f, 0);
            }
            for (int i = 0; i < limbs + 4; i++)
            {
                Vector3 tip = tips[i % limbs];
                var c = tip + new Vector3(Range(rng, -1.6f, 1.6f), Range(rng, 0.3f, 1.8f), Range(rng, -1.6f, 1.6f));
                float g = Range(rng, -0.05f, 0.05f);
                b.color = rng.NextDouble() < 0.5 ? new Color(0.17f + g, 0.33f + g, 0.13f, Range(rng, 0.5f, 0.8f)) : new Color(0.24f + g, 0.42f + g, 0.16f, Range(rng, 0.5f, 0.8f));
                b.Blob(c, new Vector3(Range(rng, 3.2f, 4.6f), Range(rng, 1.6f, 2.4f), Range(rng, 3.2f, 4.6f)), 0.22f, seed * 13 + i, 0, 4, 8);
            }
            b.color = new Color(0.2f, 0.38f, 0.15f, 0.8f);
            b.Blob(new Vector3(0f, h + 0.8f, 0f), new Vector3(4f, 2f, 4f), 0.22f, seed * 7, 0, 4, 8);
            // Lianas hanging from the limbs, and bromeliads sitting on them.
            int lianas = 3 + rng.Next(3);
            for (int i = 0; i < lianas; i++)
            {
                Vector3 tip = Vector3.Lerp(new Vector3(0f, h * 0.72f, 0f), tips[i % limbs], Range(rng, 0.55f, 0.95f));
                float len = Range(rng, 6f, Mathf.Min(14f, tip.y - 0.5f));
                b.color = new Color(0.3f, 0.32f, 0.18f, 0.35f);
                b.Box(tip + Vector3.down * (len * 0.5f), new Vector3(0.07f, len, 0.07f), Quaternion.Euler(Range(rng, -4f, 4f), 0f, Range(rng, -4f, 4f)), 0);
                b.color = new Color(0.22f, 0.4f, 0.15f, 0.5f);
                b.Blob(tip + Vector3.down * (len * Range(rng, 0.3f, 0.8f)), new Vector3(0.35f, 0.5f, 0.35f), 0.3f, seed + i * 3, 0, 3, 5);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = Vector3.Lerp(new Vector3(0f, h * 0.72f, 0f), tips[i % limbs], Range(rng, 0.3f, 0.7f));
                b.color = new Color(0.4f, 0.55f, 0.2f, 0.4f);
                b.Blob(at + Vector3.up * 0.3f, new Vector3(0.45f, 0.35f, 0.45f), 0.25f, seed + 40 + i, 0, 3, 6);
                b.color = new Color(0.85f, 0.2f, 0.18f, 0.4f);
                b.Blob(at + Vector3.up * 0.55f, new Vector3(0.12f, 0.18f, 0.12f), 0f, seed + 60 + i, 0, 2, 5);
            }
        }

        /// <summary>Canopy tree of the forest's middle storey: a straight trunk and a rounded crown in mixed greens.</summary>
        public static void CanopyTree(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float h = Range(rng, 9f, 14f);
            b.color = new Color(0.45f, 0.4f, 0.33f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.36f, 0.22f, h * 0.75f + 0.3f, 7, 0);
            int clumps = 5 + rng.Next(3);
            for (int i = 0; i < clumps; i++)
            {
                float a = i * Mathf.PI * 2f / clumps + Range(rng, -0.4f, 0.4f), r = i == 0 ? 0f : Range(rng, 1.2f, 2.4f);
                var c = new Vector3(Mathf.Cos(a) * r, h * 0.78f + Range(rng, 0f, 2.2f), Mathf.Sin(a) * r);
                float g = Range(rng, -0.05f, 0.05f);
                b.color = rng.Next(3) switch
                {
                    0 => new Color(0.2f + g, 0.38f + g, 0.14f, Range(rng, 0.5f, 0.8f)),
                    1 => new Color(0.3f + g, 0.47f + g, 0.18f, Range(rng, 0.5f, 0.8f)),
                    _ => new Color(0.16f + g, 0.3f + g, 0.15f, Range(rng, 0.5f, 0.8f)),
                };
                b.Blob(c, new Vector3(Range(rng, 2.2f, 3.2f), Range(rng, 1.5f, 2.2f), Range(rng, 2.2f, 3.2f)), 0.22f, seed * 11 + i, 0, 4, 8);
            }
        }

        /// <summary>Ipê in flower: a crooked trunk and a crown covered in yellow or pink-purple blossom.</summary>
        public static void Ipe(MeshBuilder b, int seed, bool yellow)
        {
            var rng = new System.Random(seed);
            float h = Range(rng, 9f, 12f);
            b.color = new Color(0.38f, 0.33f, 0.28f, 0f);
            Limb(b, new Vector3(0f, -0.3f, 0f), new Vector3(Range(rng, -0.6f, 0.6f), h * 0.65f, Range(rng, -0.6f, 0.6f)), 0.42f, 0);
            Color bloom = yellow ? new Color(0.98f, 0.8f, 0.12f, 0.7f) : new Color(0.86f, 0.42f, 0.72f, 0.7f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f + Range(rng, -0.3f, 0.3f), r = i == 0 ? 0f : Range(rng, 1.4f, 2.8f);
                var c = new Vector3(Mathf.Cos(a) * r, h * 0.72f + Range(rng, 0f, 2f), Mathf.Sin(a) * r);
                float k = Range(rng, -0.05f, 0.05f);
                b.color = rng.NextDouble() < 0.8 ? new Color(bloom.r + k, bloom.g + k, bloom.b, bloom.a) : new Color(0.32f, 0.45f, 0.18f, 0.7f);
                b.Blob(c, new Vector3(Range(rng, 1.8f, 2.6f), Range(rng, 1.2f, 1.8f), Range(rng, 1.8f, 2.6f)), 0.25f, seed * 9 + i, 0, 4, 8);
            }
        }

        /// <summary>Embaúba (Cecropia): a slim pale trunk with rings and an umbrella of big, silvery hand-shaped leaves.</summary>
        public static void Embauba(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float h = Range(rng, 8f, 11f);
            b.color = new Color(0.78f, 0.77f, 0.72f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.2f, 0.14f, h + 0.3f, 7, 0);
            for (float y = 1.5f; y < h; y += 1.4f) { b.color = new Color(0.6f, 0.58f, 0.52f, 0f); b.Cylinder(new Vector3(0f, y, 0f), 0.2f, 0.2f, 0.06f, 7, 0); }
            int leaves = 6 + rng.Next(3);
            for (int i = 0; i < leaves; i++)
            {
                float a = i * 360f / leaves + Range(rng, -10f, 10f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var stalkEnd = new Vector3(0f, h, 0f) + dir * 1.4f + Vector3.up * Range(rng, -0.2f, 0.5f);
                b.color = new Color(0.55f, 0.6f, 0.45f, 0.3f);
                Limb(b, new Vector3(0f, h, 0f), stalkEnd, 0.05f, 0);
                // Palmate leaf: lobes radiating from the end of the stalk, drooping.
                for (int k = 0; k < 7; k++)
                {
                    var lobe = Quaternion.AngleAxis(Mathf.Lerp(-80f, 80f, k / 6f), Vector3.up) * dir;
                    b.color = k % 2 == 0 ? new Color(0.5f, 0.6f, 0.42f, 0.7f) : new Color(0.62f, 0.68f, 0.56f, 0.7f);
                    b.Box(stalkEnd + lobe * 0.55f + Vector3.down * 0.12f, new Vector3(0.28f, 0.03f, 1.1f), Quaternion.LookRotation(lobe + Vector3.down * 0.25f), 0);
                }
            }
        }

        /// <summary>Juçara palm: a tall, very slim grey stem, a green crownshaft, arching feather leaves and a bunch of dark fruit.</summary>
        public static void Palm(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float h = Range(rng, 8f, 12f);
            var lean = Quaternion.Euler(Range(rng, -6f, 6f), 0f, Range(rng, -6f, 6f));
            b.color = new Color(0.55f, 0.53f, 0.48f, 0f);
            Vector3 top = lean * (Vector3.up * h);
            Limb(b, new Vector3(0f, -0.3f, 0f), top, 0.17f, 0);
            b.color = new Color(0.4f, 0.52f, 0.25f, 0.1f);
            Limb(b, top, top + lean * (Vector3.up * 1.2f), 0.22f, 0);
            Vector3 crown = top + lean * (Vector3.up * 1.2f);
            int fronds = 9 + rng.Next(3);
            for (int i = 0; i < fronds; i++)
            {
                float a = i * 360f / fronds + Range(rng, -12f, 12f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                // Each frond rises a little out of the crown, then arches over and droops.
                Vector3 p = crown;
                for (int k = 0; k < 4; k++)
                {
                    var q = p + new Vector3(dir.x * 0.85f, -(k * 0.22f) + (k == 0 ? 0.35f : 0f), dir.z * 0.85f);
                    float g = Range(rng, -0.04f, 0.04f);
                    b.color = new Color(0.22f + g, 0.42f + g, 0.15f, 0.55f + k * 0.1f);
                    b.Box((p + q) * 0.5f, new Vector3(Mathf.Lerp(0.9f, 0.4f, k / 3f), 0.03f, (q - p).magnitude + 0.05f), Quaternion.LookRotation(q - p), 0);
                    p = q;
                }
            }
            b.color = new Color(0.22f, 0.1f, 0.2f, 0.3f);
            b.Blob(top + lean * (Vector3.up * 0.1f) + new Vector3(0.25f, -0.3f, 0.1f), new Vector3(0.22f, 0.45f, 0.22f), 0.2f, seed, 0, 3, 6);
        }

        /// <summary>Tree fern: a short fibrous trunk and a crown of long, arching fronds.</summary>
        public static void TreeFern(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float h = Range(rng, 2.6f, 4.2f);
            b.color = new Color(0.32f, 0.24f, 0.17f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.26f, 0.2f, h + 0.3f, 7, 0);
            int fronds = 10 + rng.Next(4);
            for (int i = 0; i < fronds; i++)
            {
                float a = i * 360f / fronds + Range(rng, -10f, 10f);
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Vector3 p = new Vector3(0f, h, 0f);
                for (int k = 0; k < 3; k++)
                {
                    var q = p + dir * 0.8f + Vector3.up * (0.35f - k * 0.38f);
                    b.color = new Color(0.25f, 0.46f, 0.18f, 0.5f + k * 0.15f);
                    b.Box((p + q) * 0.5f, new Vector3(Mathf.Lerp(0.6f, 0.25f, k / 2f), 0.03f, (q - p).magnitude + 0.04f), Quaternion.LookRotation(q - p), 0);
                    p = q;
                }
            }
        }

        /// <summary>Pau-brasil: a dark, rough trunk and a fine-leaved crown dotted with small yellow flowers.</summary>
        public static void PauBrasil(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float h = Range(rng, 9f, 12f);
            b.color = new Color(0.3f, 0.25f, 0.22f, 0f);
            Limb(b, new Vector3(0f, -0.3f, 0f), new Vector3(Range(rng, -0.4f, 0.4f), h * 0.6f, Range(rng, -0.4f, 0.4f)), 0.38f, 0);
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0f, i * 120f + Range(rng, -20f, 20f), 0f) * Quaternion.Euler(Range(rng, 30f, 45f), 0f, 0f) * Vector3.up;
                b.color = new Color(0.3f, 0.25f, 0.22f, 0.05f);
                Limb(b, new Vector3(0f, h * 0.55f, 0f), new Vector3(0f, h * 0.55f, 0f) + dir * 2.4f, 0.18f, 0);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = Range(rng, 0f, Mathf.PI * 2f), r = Range(rng, 0f, 2.6f);
                var c = new Vector3(Mathf.Cos(a) * r, h * 0.72f + Range(rng, 0f, 2.2f), Mathf.Sin(a) * r);
                float g = Range(rng, -0.04f, 0.04f);
                b.color = new Color(0.26f + g, 0.42f + g, 0.16f, Range(rng, 0.5f, 0.8f));
                b.Blob(c, new Vector3(Range(rng, 1.3f, 1.9f), Range(rng, 0.9f, 1.3f), Range(rng, 1.3f, 1.9f)), 0.3f, seed * 5 + i, 0, 3, 7);
            }
            for (int i = 0; i < 14; i++)
            {
                float a = Range(rng, 0f, Mathf.PI * 2f), r = Range(rng, 1f, 3.2f);
                b.color = new Color(0.98f, 0.82f, 0.15f, 0.7f);
                b.Blob(new Vector3(Mathf.Cos(a) * r, h * 0.72f + Range(rng, 0.6f, 2.8f), Mathf.Sin(a) * r), Vector3.one * 0.22f, 0f, seed + i, 0, 2, 4);
            }
        }

        /// <summary>A pau-brasil log, cut through so its red heartwood shows (+Z along the log).</summary>
        public static void PauBrasilLog(MeshBuilder b, float length)
        {
            b.Push(new Vector3(0f, 0.4f, 0f), Quaternion.Euler(90f, 0f, 0f));
            b.Cylinder(new Vector3(0f, -length * 0.5f, 0f), 0.42f, 0.38f, length, 9, BSlot.Bark);
            b.Cylinder(new Vector3(0f, length * 0.5f, 0f), 0.3f, 0.3f, 0.02f, 9, BSlot.Urucum);
            b.Cylinder(new Vector3(0f, -length * 0.5f - 0.02f, 0f), 0.3f, 0.3f, 0.02f, 9, BSlot.Urucum);
            b.Pop();
        }

        /// <summary>Broad-leaved shrub of the understorey.</summary>
        public static void Shrub(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            int count = 3 + rng.Next(3);
            for (int i = 0; i < count; i++)
            {
                float g = Range(rng, -0.04f, 0.04f);
                b.color = rng.NextDouble() < 0.5 ? new Color(0.2f + g, 0.38f + g, 0.14f, 0.5f) : new Color(0.28f + g, 0.46f + g, 0.18f, 0.5f);
                var c = new Vector3(Range(rng, -0.8f, 0.8f), Range(rng, 0.4f, 0.9f), Range(rng, -0.8f, 0.8f));
                b.Blob(c, new Vector3(Range(rng, 0.7f, 1.1f), Range(rng, 0.6f, 0.9f), Range(rng, 0.7f, 1.1f)), 0.28f, seed * 7 + i, 0, 3, 7);
            }
        }

        /// <summary>Granite boulder, grey, now and then with moss on top.</summary>
        public static void Rock(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float k = Range(rng, -0.04f, 0.04f);
            b.color = new Color(0.52f + k, 0.52f + k, 0.5f + k, 0f);
            b.Blob(new Vector3(0f, 0.3f, 0f), new Vector3(Range(rng, 1.2f, 1.9f), Range(rng, 0.8f, 1.2f), Range(rng, 1.1f, 1.6f)), 0.3f, seed, 0, 3, 6);
            if (rng.NextDouble() < 0.6)
            {
                b.color = new Color(0.25f, 0.4f, 0.16f, 0f);
                b.Blob(new Vector3(0f, 0.95f, 0f), new Vector3(1f, 0.25f, 0.9f), 0.3f, seed + 9, 0, 2, 6);
            }
        }

        // ---------- small plants for the merged ground-cover meshes ----------

        /// <summary>Fern: fronds radiating from the ground and arching out.</summary>
        public static void Fern(MeshBuilder b, Vector3 p, System.Random rng)
        {
            int fronds = 6 + rng.Next(4);
            float size = Range(rng, 0.7f, 1.3f), g = Range(rng, -0.05f, 0.05f);
            for (int i = 0; i < fronds; i++)
            {
                var dir = Quaternion.Euler(0f, i * 360f / fronds + Range(rng, -15f, 15f), 0f) * Vector3.forward;
                Vector3 a = p, c = p + dir * (0.5f * size) + Vector3.up * (0.45f * size), d = c + dir * (0.5f * size) + Vector3.down * (0.15f * size);
                b.color = new Color(0.22f + g, 0.45f + g, 0.15f, 0.6f);
                b.Box((a + c) * 0.5f, new Vector3(0.22f * size, 0.02f, (c - a).magnitude), Quaternion.LookRotation(c - a), 0);
                b.color = new Color(0.27f + g, 0.52f + g, 0.18f, 0.8f);
                b.Box((c + d) * 0.5f, new Vector3(0.16f * size, 0.02f, (d - c).magnitude), Quaternion.LookRotation(d - c), 0);
            }
        }

        /// <summary>Bromeliad: a rosette of stiff, arching leaves with a red heart.</summary>
        public static void Bromeliad(MeshBuilder b, Vector3 p, System.Random rng)
        {
            int leaves = 9 + rng.Next(4);
            float size = Range(rng, 0.5f, 0.9f);
            bool red = rng.NextDouble() < 0.5;
            for (int i = 0; i < leaves; i++)
            {
                var dir = Quaternion.Euler(0f, i * 360f / leaves, 0f) * Vector3.forward;
                var tip = p + dir * (0.45f * size) + Vector3.up * (0.5f * size);
                b.color = red && i % 3 == 0 ? new Color(0.75f, 0.22f, 0.2f, 0.4f) : new Color(0.3f, 0.5f, 0.2f, 0.4f);
                b.Box((p + tip) * 0.5f, new Vector3(0.1f * size, 0.02f, (tip - p).magnitude), Quaternion.LookRotation(tip - p), 0);
            }
            b.color = red ? new Color(0.9f, 0.18f, 0.16f, 0.3f) : new Color(0.95f, 0.75f, 0.2f, 0.3f);
            b.Blob(p + Vector3.up * (0.25f * size), new Vector3(0.08f, 0.16f, 0.08f) * size * 2f, 0f, 3, 0, 2, 5);
        }

        /// <summary>Heliconia: upright leaf blades on stalks and a hanging red-and-yellow flower spike.</summary>
        public static void Heliconia(MeshBuilder b, Vector3 p, System.Random rng)
        {
            int stalks = 3 + rng.Next(3);
            for (int i = 0; i < stalks; i++)
            {
                var dir = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f) * Vector3.forward;
                float h = Range(rng, 1.2f, 2f);
                var top = p + dir * 0.3f + Vector3.up * h;
                b.color = new Color(0.28f, 0.46f, 0.18f, 0.4f);
                b.Box((p + top) * 0.5f, new Vector3(0.04f, h, 0.04f), Quaternion.FromToRotation(Vector3.up, top - p), 0);
                b.color = new Color(0.24f, 0.5f, 0.18f, 0.7f);
                b.Box(top + dir * 0.15f + Vector3.up * 0.3f, new Vector3(0.32f, 0.02f, 0.9f), Quaternion.LookRotation(dir + Vector3.up * 1.6f), 0);
            }
            var spike = p + Vector3.up * Range(rng, 1f, 1.4f);
            for (int k = 0; k < 4; k++)
            {
                b.color = k % 2 == 0 ? new Color(0.9f, 0.18f, 0.12f, 0.5f) : new Color(0.98f, 0.82f, 0.2f, 0.5f);
                b.Box(spike + Vector3.down * (k * 0.12f) + new Vector3((k % 2 - 0.5f) * 0.12f, 0f, 0f), new Vector3(0.18f, 0.06f, 0.06f), Quaternion.Euler(0f, 0f, (k % 2 - 0.5f) * 50f), 0);
            }
        }

        /// <summary>A manioc plant: thin knotty stems with hand-shaped leaves at the top.</summary>
        public static void Manioc(MeshBuilder b, Vector3 p, System.Random rng)
        {
            int stems = 2 + rng.Next(2);
            for (int i = 0; i < stems; i++)
            {
                var top = p + new Vector3(Range(rng, -0.3f, 0.3f), Range(rng, 1.3f, 1.9f), Range(rng, -0.3f, 0.3f));
                b.color = new Color(0.45f, 0.36f, 0.3f, 0.2f);
                b.Box((p + top) * 0.5f, new Vector3(0.04f, (top - p).magnitude, 0.04f), Quaternion.FromToRotation(Vector3.up, top - p), 0);
                for (int l = 0; l < 3; l++)
                {
                    var stalk = top + new Vector3(Range(rng, -0.25f, 0.25f), Range(rng, -0.3f, 0f), Range(rng, -0.25f, 0.25f));
                    for (int k = 0; k < 5; k++)
                    {
                        var lobe = Quaternion.Euler(Range(rng, -30f, -10f), k * 72f + l * 25f, 0f) * Vector3.forward;
                        b.color = new Color(0.28f, 0.5f, 0.2f, 0.75f);
                        b.Box(stalk + lobe * 0.17f, new Vector3(0.06f, 0.015f, 0.34f), Quaternion.LookRotation(lobe), 0);
                    }
                }
            }
        }

        /// <summary>A clump of grass blades.</summary>
        public static void GrassTuft(MeshBuilder b, Vector3 p, System.Random rng)
        {
            int blades = 5 + rng.Next(4);
            float g = Range(rng, -0.05f, 0.05f);
            for (int i = 0; i < blades; i++)
            {
                b.color = new Color(0.32f + g, 0.55f + g, 0.2f, 0.8f);
                b.Push(p + new Vector3(Range(rng, -0.2f, 0.2f), -0.05f, Range(rng, -0.2f, 0.2f)), Quaternion.Euler(Range(rng, 5f, 22f), Range(rng, 0f, 360f), 0f));
                b.Cylinder(Vector3.zero, 0.05f, 0f, Range(rng, 0.4f, 0.75f), 3, 0, false);
                b.Pop();
            }
        }

        /// <summary>Water hyacinth floating on still water, with a lilac flower spike.</summary>
        public static void Aguape(MeshBuilder b, Vector3 p, System.Random rng)
        {
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0f, i * 60f + Range(rng, -10f, 10f), 0f) * Vector3.forward;
                b.color = new Color(0.25f, 0.5f, 0.2f, 0.3f);
                b.Blob(p + dir * 0.22f + Vector3.up * 0.06f, new Vector3(0.16f, 0.06f, 0.2f), 0.1f, i, 0, 2, 6);
            }
            if (rng.NextDouble() < 0.6)
            {
                b.color = new Color(0.72f, 0.6f, 0.9f, 0.5f);
                b.Blob(p + Vector3.up * 0.32f, new Vector3(0.08f, 0.16f, 0.08f), 0f, 7, 0, 2, 5);
            }
        }

        /// <summary>Reeds (taboa) at the water's edge, with brown seed heads.</summary>
        public static void Reeds(MeshBuilder b, Vector3 p, System.Random rng)
        {
            int count = 6 + rng.Next(5);
            for (int i = 0; i < count; i++)
            {
                var q = p + new Vector3(Range(rng, -0.5f, 0.5f), 0f, Range(rng, -0.5f, 0.5f));
                float h = Range(rng, 1.3f, 2f);
                b.color = new Color(0.4f, 0.55f, 0.25f, 0.6f);
                b.Box(q + Vector3.up * (h * 0.5f), new Vector3(0.04f, h, 0.04f), Quaternion.Euler(Range(rng, -6f, 6f), 0f, Range(rng, -6f, 6f)), 0);
                if (i % 2 == 0)
                {
                    b.color = new Color(0.4f, 0.27f, 0.16f, 0.6f);
                    b.Box(q + Vector3.up * (h * 0.8f), new Vector3(0.09f, 0.28f, 0.09f), 0);
                }
            }
        }

        /// <summary>Square-section limb between two points.</summary>
        public static void Limb(MeshBuilder b, Vector3 from, Vector3 to, float thickness, int slot)
        {
            Vector3 d = to - from;
            b.Box((from + to) * 0.5f, new Vector3(thickness, d.magnitude + thickness * 0.5f, thickness), Quaternion.FromToRotation(Vector3.up, d), slot);
        }

        public static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
