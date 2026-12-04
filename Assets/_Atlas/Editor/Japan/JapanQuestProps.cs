using UnityEngine;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Japan
{
    public static partial class JapanSceneBuilder
    {
        /// <summary>A material of the level palette, for meshes built outside the scene build (the quest props).</summary>
        internal static Material PaletteMaterial(int slot) => (palette ?? (palette = CreatePalette()))[slot];
    }

    /// <summary>
    /// The quest props of the Japan level that the map does not draw, built like the rest of it (flat-shaded convex
    /// pieces in the level palette) and drawn as the dialogue describes them: the traveller's knotted bundle under the
    /// cherry tree, the pine charcoal beside its barrel, the clay jar of rapeseed oil on the pier and the stone at the
    /// end of the cape road. Every recipe builds in local space, origin on the ground, front +Z.
    /// </summary>
    internal static class JapanQuestProps
    {
        private const string MeshFolder = "Assets/_Atlas/Environment/Japan/QuestProps";

        public static void Dress(GameObject prop, string meshName, System.Action<MeshBuilder> recipe)
        {
            var b = new MeshBuilder();
            recipe(b);
            var mesh = QuestPropDressing.SaveMesh(b.ToMesh(meshName, out int[] slots), MeshFolder, meshName);
            QuestPropDressing.Model(prop, mesh, QuestPropDressing.Materials(slots, JapanSceneBuilder.PaletteMaterial));
        }

        private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        /// <summary>
        /// "Uma trouxa de pano, com um nó firme, caída sob uma cerejeira." A furoshiki bundle in indigo with a white
        /// border, its two corners tied in a hard knot on top, the traveller's straw hat fallen beside it and his staff.
        /// </summary>
        public static void Luggage(MeshBuilder b)
        {
            var c = new Vector3(-0.08f, 0f, 0f);
            b.Blob(c + new Vector3(0f, 0.2f, 0f), new Vector3(0.3f, 0.2f, 0.24f), 0.06f, 11, JSlot.ClothIndigo, 4, 9);
            // The hem showing where the cloth folds over, and the knot with its two ears.
            b.Box(c + new Vector3(0f, 0.25f, 0.2f), new Vector3(0.36f, 0.04f, 0.03f), Quaternion.Euler(-18f, 0f, 0f), JSlot.ClothWhite);
            b.Box(c + new Vector3(0f, 0.25f, -0.2f), new Vector3(0.36f, 0.04f, 0.03f), Quaternion.Euler(18f, 0f, 0f), JSlot.ClothWhite);
            b.Blob(c + new Vector3(0f, 0.41f, 0f), new Vector3(0.07f, 0.06f, 0.07f), 0f, 3, JSlot.ClothIndigo, 3, 7);
            foreach (int s in new[] { -1, 1 })
            {
                b.Push(c + new Vector3(s * 0.08f, 0.44f, 0f), Quaternion.Euler(0f, 0f, s * -55f));
                b.Box(new Vector3(0f, 0.06f, 0f), new Vector3(0.07f, 0.14f, 0.025f), JSlot.ClothIndigo);
                b.Box(new Vector3(0f, 0.13f, 0f), new Vector3(0.075f, 0.015f, 0.027f), JSlot.ClothWhite);
                b.Pop();
            }
            // The sugegasa, upside down on the grass, and the staff.
            b.Push(new Vector3(0.36f, 0.02f, 0.18f), Quaternion.Euler(8f, 0f, -12f));
            b.Cylinder(new Vector3(0f, 0.12f, 0f), 0f, 0.25f, 0.12f, 12, JSlot.Straw, false);
            b.Cylinder(new Vector3(0f, 0.115f, 0f), 0.25f, 0.25f, 0.01f, 12, JSlot.Straw);
            b.Pop();
            b.Push(new Vector3(0.05f, 0.03f, -0.32f), Quaternion.Euler(0f, -14f, 90f));
            b.Cylinder(new Vector3(0f, -0.7f, 0f), 0.022f, 0.02f, 1.4f, 6, JSlot.Wood);
            b.Pop();
        }

        /// <summary>
        /// "Uma pilha de carvão de pinho, preto e leve, ao lado de um barril." A heap of charcoal sticks, two straw sacks
        /// (tawara) tied with rope, one of them open, and a wooden barrel bound with dark hoops.
        /// </summary>
        public static void Charcoal(MeshBuilder b)
        {
            var rng = new System.Random(4);
            // The heap: sticks laid every which way, rising to the middle.
            for (int i = 0; i < 46; i++)
            {
                float a = Range(rng, 0f, Mathf.PI * 2f), r = Mathf.Sqrt(Range(rng, 0f, 1f)) * 0.5f;
                float y = 0.04f + (0.5f - r) * 0.55f * Range(rng, 0.6f, 1f);
                b.Box(new Vector3(-0.15f + Mathf.Cos(a) * r, y, 0.05f + Mathf.Sin(a) * r),
                    new Vector3(Range(rng, 0.16f, 0.3f), Range(rng, 0.05f, 0.08f), Range(rng, 0.05f, 0.08f)),
                    Quaternion.Euler(Range(rng, -25f, 25f), Range(rng, 0f, 180f), Range(rng, -25f, 25f)), JSlot.Black);
            }
            // Two sacks of straw at the back, the near one open and spilling.
            Tawara(b, new Vector3(0.1f, 0f, -0.45f), 80f, false);
            Tawara(b, new Vector3(0.42f, 0f, 0.05f), 20f, true);
            // The barrel.
            var barrel = new Vector3(-0.62f, 0f, -0.38f);
            b.Cylinder(barrel, 0.24f, 0.28f, 0.34f, 12, JSlot.Wood);
            b.Cylinder(barrel + Vector3.up * 0.34f, 0.28f, 0.25f, 0.34f, 12, JSlot.Wood);
            foreach (float y in new[] { 0.08f, 0.6f })
                b.Cylinder(barrel + Vector3.up * y, 0.265f + (y < 0.3f ? -0.005f : -0.01f), 0.27f, 0.05f, 12, JSlot.DarkWood);
            b.Cylinder(barrel + Vector3.up * 0.67f, 0.24f, 0.24f, 0.02f, 12, JSlot.DarkWood);
            b.Box(barrel + new Vector3(0f, 0.7f, 0f), new Vector3(0.2f, 0.03f, 0.05f), JSlot.DarkWood);
        }

        /// <summary>A straw sack lying on its side (tawara), tied near both ends; an open one shows charcoal at its mouth.</summary>
        private static void Tawara(MeshBuilder b, Vector3 at, float yaw, bool open)
        {
            b.Push(at + Vector3.up * 0.2f, Quaternion.Euler(0f, yaw, 90f));
            b.Cylinder(new Vector3(0f, -0.32f, 0f), 0.17f, 0.2f, 0.32f, 10, JSlot.Straw);
            b.Cylinder(Vector3.zero, 0.2f, 0.17f, 0.32f, 10, JSlot.Straw);
            foreach (float y in new[] { -0.2f, 0.2f })
                b.Cylinder(new Vector3(0f, y - 0.02f, 0f), 0.2f, 0.2f, 0.04f, 10, JSlot.ClothBrown);
            if (open) b.Cylinder(new Vector3(0f, 0.32f, 0f), 0.13f, 0.13f, 0.015f, 10, JSlot.Black);
            else b.Cylinder(new Vector3(0f, 0.32f, 0f), 0.17f, 0f, 0.06f, 10, JSlot.Straw);
            b.Cylinder(new Vector3(0f, -0.38f, 0f), 0f, 0.17f, 0.06f, 10, JSlot.Straw);
            b.Pop();
        }

        /// <summary>
        /// "Um jarro de barro com óleo de colza, o bom óleo de lamparina." A stoneware jar (tsubo), its shoulder glazed
        /// dark brown, its mouth closed with paper tied with straw cord, and a small dipper resting against it.
        /// </summary>
        public static void OilJar(MeshBuilder b)
        {
            b.Cylinder(Vector3.zero, 0.13f, 0.2f, 0.12f, 12, JSlot.Clay);
            b.Cylinder(Vector3.up * 0.12f, 0.2f, 0.25f, 0.18f, 12, JSlot.Clay);
            b.Cylinder(Vector3.up * 0.3f, 0.25f, 0.24f, 0.08f, 12, JSlot.ClothBrown);
            b.Cylinder(Vector3.up * 0.38f, 0.24f, 0.15f, 0.14f, 12, JSlot.ClothBrown);
            b.Cylinder(Vector3.up * 0.52f, 0.15f, 0.11f, 0.05f, 12, JSlot.ClothBrown);
            // Glaze dripping down onto the bare clay.
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 15f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                b.Box(dir * 0.235f + Vector3.up * (0.26f - (i % 3) * 0.03f), new Vector3(0.05f, 0.1f + (i % 2) * 0.05f, 0.02f),
                    Quaternion.LookRotation(dir) * Quaternion.Euler(-8f, 0f, 0f), JSlot.ClothBrown);
            }
            // The paper cover tied over the mouth.
            b.Cylinder(Vector3.up * 0.57f, 0.12f, 0.13f, 0.04f, 10, JSlot.Paper);
            b.Cylinder(Vector3.up * 0.61f, 0.13f, 0.1f, 0.03f, 10, JSlot.Paper);
            b.Cylinder(Vector3.up * 0.555f, 0.135f, 0.135f, 0.025f, 10, JSlot.Straw);
            b.Box(new Vector3(0.15f, 0.52f, 0f), new Vector3(0.015f, 0.09f, 0.03f), Quaternion.Euler(0f, 0f, -15f), JSlot.Straw);
            // A bamboo dipper leaning on the jar.
            b.Push(new Vector3(0.24f, 0f, 0.14f), Quaternion.Euler(-6f, 0f, 14f));
            b.Cylinder(Vector3.zero, 0.012f, 0.012f, 0.5f, 6, JSlot.Bamboo);
            b.Cylinder(new Vector3(0f, 0.5f, 0.03f), 0.04f, 0.04f, 0.07f, 8, JSlot.Bamboo);
            b.Pop();
        }

        /// <summary>
        /// The stone at the end of the cape road where the player reads what the sea torii asks for: an upright natural
        /// slab (an inscribed stone, ishibumi) on a plinth, its face carved with columns of characters, a straw rope with
        /// paper streamers round its waist because it faces a sacred gate, and a little moss at the foot.
        /// </summary>
        public static void ToriiStone(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.2f, 0f), new Vector3(0.95f, 0.36f, 0.7f), JSlot.StoneDark);
            b.Block(new Vector3(0f, 0.16f, 0f), new Vector3(0.75f, 0.12f, 0.5f), JSlot.StoneDark);
            // The slab, wider at the shoulders, rounded off at the top.
            var c = new Vector3(0f, 0.28f, 0f);
            var front = new[]
            {
                c + new Vector3(-0.27f, 0f, 0.135f), c + new Vector3(0.27f, 0f, 0.135f), c + new Vector3(0.31f, 0.95f, 0.135f),
                c + new Vector3(0.2f, 1.2f, 0.135f), c + new Vector3(-0.05f, 1.3f, 0.135f), c + new Vector3(-0.27f, 1.12f, 0.135f)
            };
            var back = new Vector3[front.Length];
            for (int i = 0; i < front.Length; i++) back[i] = front[i] + new Vector3(0f, 0f, -0.27f);
            var centroid = c + new Vector3(0.01f, 0.6f, 0f);
            b.Face(JSlot.Stone, centroid, front);
            b.Face(JSlot.Stone, centroid, back);
            for (int i = 0; i < front.Length; i++)
            {
                int j = (i + 1) % front.Length;
                b.Face(JSlot.Stone, centroid, front[i], front[j], back[j], back[i]);
            }
            // Three columns of carved characters, read top to bottom.
            for (int col = 0; col < 3; col++)
            for (int ch = 0; ch < 5 - (col == 2 ? 2 : 0); ch++)
                b.Box(c + new Vector3(0.12f - col * 0.12f, 0.98f - ch * 0.15f, 0.142f), new Vector3(0.07f, 0.09f, 0.01f), JSlot.StoneDark);
            // A shimenawa round the slab with paper shide hanging from it.
            b.Box(c + new Vector3(0.02f, 0.62f, 0.165f), new Vector3(0.66f, 0.06f, 0.05f), JSlot.Straw);
            b.Box(c + new Vector3(0.02f, 0.62f, -0.165f), new Vector3(0.66f, 0.06f, 0.05f), JSlot.Straw);
            foreach (int s in new[] { -1, 1 })
                b.Box(c + new Vector3(s * 0.32f, 0.62f, 0f), new Vector3(0.05f, 0.06f, 0.36f), JSlot.Straw);
            foreach (float x in new[] { -0.15f, 0.17f })
            {
                b.Box(c + new Vector3(x, 0.53f, 0.19f), new Vector3(0.06f, 0.08f, 0.005f), JSlot.Paper);
                b.Box(c + new Vector3(x + 0.03f, 0.45f, 0.19f), new Vector3(0.06f, 0.08f, 0.005f), JSlot.Paper);
            }
            b.Blob(new Vector3(-0.32f, 0.02f, 0.3f), new Vector3(0.2f, 0.06f, 0.14f), 0.3f, 5, JSlot.Moss, 2, 6);
        }
    }
}
