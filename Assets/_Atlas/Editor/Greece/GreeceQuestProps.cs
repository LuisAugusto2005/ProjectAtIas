using UnityEngine;

namespace Atlas.EditorTools.Greece
{
    public static partial class GreeceSceneBuilder
    {
        /// <summary>A material of the level palette, for meshes built outside the scene build (the quest props).</summary>
        internal static Material PaletteMaterial(int slot) => (palette ?? (palette = CreatePalette()))[slot];
    }

    /// <summary>
    /// The quest props of the Greece level that the map does not draw, built like the rest of it (flat-shaded convex
    /// pieces in the level palette) and drawn as the dialogue describes them: the clay urn the lightning knocked over,
    /// its ostraka scattered (and the same urn standing again once the count is closed), the basket that rolled from the
    /// altar with its five little figures, the truce stone with its engraved olive crown, and the Doric column, fallen in
    /// drums and then standing with its capital and a length of architrave. Origin on the ground, front +Z.
    /// </summary>
    internal static class GreeceQuestProps
    {
        private const string MeshFolder = "Assets/_Atlas/Environment/Greece/QuestProps";

        /// <summary>Builds <paramref name="recipe"/>, saves it as <paramref name="meshName"/> and hangs it on the prop.</summary>
        public static GameObject Dress(GameObject prop, string meshName, System.Action<MeshBuilder> recipe,
            string child = QuestPropDressing.ModelChild)
        {
            var b = new MeshBuilder();
            recipe(b);
            var mesh = QuestPropDressing.SaveMesh(b.ToMesh(meshName, out int[] slots), MeshFolder, meshName);
            return QuestPropDressing.Model(prop, mesh, QuestPropDressing.Materials(slots, GreeceSceneBuilder.PaletteMaterial), child);
        }

        private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        // ------------------------------------------------------------------ line A: the ostraka urn

        /// <summary>A big two-handled clay urn standing on its foot, with black-figure bands; its mouth at y = 0.86.</summary>
        private static void Urn(MeshBuilder b)
        {
            const int n = 14;
            b.Cylinder(Vector3.zero, 0.16f, 0.14f, 0.05f, n, Slot.Roof);
            b.Cylinder(Vector3.up * 0.05f, 0.1f, 0.2f, 0.12f, n, Slot.Roof);
            b.Cylinder(Vector3.up * 0.17f, 0.2f, 0.3f, 0.2f, n, Slot.Roof);
            b.Cylinder(Vector3.up * 0.37f, 0.3f, 0.31f, 0.06f, n, Slot.Dark);   // black band with the figures
            b.Cylinder(Vector3.up * 0.43f, 0.31f, 0.28f, 0.1f, n, Slot.Dark);
            b.Cylinder(Vector3.up * 0.53f, 0.28f, 0.18f, 0.14f, n, Slot.Roof);
            b.Cylinder(Vector3.up * 0.67f, 0.18f, 0.12f, 0.06f, n, Slot.Dark);
            b.Cylinder(Vector3.up * 0.73f, 0.12f, 0.12f, 0.08f, n, Slot.Roof);
            b.Cylinder(Vector3.up * 0.81f, 0.12f, 0.17f, 0.05f, n, Slot.Roof);
            b.Cylinder(Vector3.up * 0.855f, 0.13f, 0.13f, 0.01f, n, Slot.Dark);
            // Terracotta figures left in the black band (a meander of reserved squares).
            for (int i = 0; i < 10; i++)
            {
                var dir = Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward;
                b.Box(dir * 0.305f + Vector3.up * (i % 2 == 0 ? 0.42f : 0.47f), new Vector3(0.07f, 0.05f, 0.012f), Quaternion.LookRotation(dir), Slot.Roof);
            }
            // Two handles at the shoulder.
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(new Vector3(s * 0.32f, 0.6f, 0f), new Vector3(0.04f, 0.14f, 0.04f), Slot.Roof);
                b.Box(new Vector3(s * 0.27f, 0.67f, 0f), new Vector3(0.12f, 0.035f, 0.04f), Slot.Roof);
                b.Box(new Vector3(s * 0.29f, 0.53f, 0f), new Vector3(0.08f, 0.035f, 0.04f), Slot.Roof);
            }
        }

        private static void Sherds(MeshBuilder b, int seed, int count, float radius, Vector3 center, float spread)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float a = Range(rng, -spread, spread) * Mathf.Deg2Rad + Mathf.PI * 0.5f, r = Range(rng, 0.15f, radius);
                var p = center + new Vector3(Mathf.Cos(a) * r, 0.012f, Mathf.Sin(a) * r);
                float w = Range(rng, 0.07f, 0.13f), d = Range(rng, 0.05f, 0.1f);
                var rot = Quaternion.Euler(Range(rng, -8f, 8f), Range(rng, 0f, 180f), Range(rng, -8f, 8f));
                b.Push(p, rot);
                b.Face(i % 3 == 0 ? Slot.Dark : Slot.Roof, Vector3.down * 0.1f,
                    new Vector3(-w * 0.5f, 0f, -d * 0.3f), new Vector3(w * 0.1f, 0f, -d * 0.5f), new Vector3(w * 0.5f, 0f, 0f),
                    new Vector3(w * 0.2f, 0f, d * 0.5f), new Vector3(-w * 0.4f, 0f, d * 0.3f));
                b.Box(new Vector3(0f, -0.006f, 0f), new Vector3(w * 0.7f, 0.012f, d * 0.6f), Slot.Roof);
                b.Pop();
            }
        }

        /// <summary>"Uma urna de barro tombada, com cacos de cerâmica espalhados em volta." On its side, mouth to +Z, the ostraka spilled out in front.</summary>
        public static void UrnFallen(MeshBuilder b)
        {
            b.Push(new Vector3(0f, 0.3f, -0.42f), Quaternion.Euler(84f, 14f, 0f));
            Urn(b);
            b.Pop();
            Sherds(b, 3, 22, 0.62f, new Vector3(0.1f, 0f, 0.42f), 80f);
        }

        /// <summary>"A urna está de pé de novo, com um caco a mais dentro." Standing, a few sherds stacked by name beside it.</summary>
        public static void UrnStanding(MeshBuilder b)
        {
            Urn(b);
            var rng = new System.Random(8);
            float[] stacks = { 4, 4, 2 };
            for (int s = 0; s < stacks.Length; s++)
            for (int i = 0; i < stacks[s]; i++)
                b.Box(new Vector3(-0.3f + s * 0.2f, 0.01f + i * 0.022f, 0.48f), new Vector3(0.11f, 0.02f, 0.08f),
                    Quaternion.Euler(0f, Range(rng, -25f, 25f), 0f), (i + s) % 3 == 0 ? Slot.Dark : Slot.Roof);
        }

        // ------------------------------------------------------------------ line C: the basket of symbols

        /// <summary>
        /// "Uma cesta tombada na pedra, com pequenas figuras dentro: um ramo, uma coruja, um tridente, um raio, um arco."
        /// A wicker basket on its side, mouth to +Z, the five figures spilling out of it.
        /// </summary>
        public static void SymbolsBasket(MeshBuilder b)
        {
            // The basket, lying on its side.
            b.Push(new Vector3(0f, 0.2f, -0.18f), Quaternion.Euler(90f, 0f, 0f));
            b.Cylinder(new Vector3(0f, -0.2f, 0f), 0.15f, 0.21f, 0.36f, 12, Slot.Hay, false);
            b.Cylinder(new Vector3(0f, -0.21f, 0f), 0.15f, 0.15f, 0.01f, 12, Slot.Wood);
            for (int k = 0; k < 3; k++)
                b.Cylinder(new Vector3(0f, -0.15f + k * 0.12f, 0f), 0.165f + k * 0.018f, 0.17f + k * 0.018f, 0.025f, 12, Slot.Wood);
            b.Cylinder(new Vector3(0f, 0.15f, 0f), 0.215f, 0.215f, 0.035f, 12, Slot.Wood);
            b.Pop();
            b.Box(new Vector3(-0.25f, 0.012f, -0.14f), new Vector3(0.02f, 0.02f, 0.32f), Quaternion.Euler(0f, 8f, 0f), Slot.Wood); // the handle, fallen flat
            // The olive branch (Athena).
            b.Push(new Vector3(-0.2f, 0.02f, 0.2f), Quaternion.Euler(0f, 30f, 0f));
            b.Box(new Vector3(0f, 0f, 0f), new Vector3(0.015f, 0.015f, 0.3f), Slot.Wood);
            for (int i = 0; i < 6; i++)
                b.Box(new Vector3((i % 2 == 0 ? 1 : -1) * 0.03f, 0.005f, -0.11f + i * 0.045f), new Vector3(0.05f, 0.008f, 0.018f),
                    Quaternion.Euler(0f, (i % 2 == 0 ? 30f : -30f), 0f), Slot.Leaf);
            b.Pop();
            // The owl (Athena), sitting up.
            var owl = new Vector3(0.05f, 0f, 0.26f);
            b.Blob(owl + Vector3.up * 0.07f, new Vector3(0.05f, 0.07f, 0.045f), 0f, 1, Slot.Bronze, 3, 7);
            b.Blob(owl + Vector3.up * 0.155f, new Vector3(0.045f, 0.04f, 0.04f), 0f, 2, Slot.Bronze, 3, 7);
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(owl + new Vector3(s * 0.018f, 0.16f, 0.036f), new Vector3(0.016f, 0.016f, 0.01f), Slot.Gold);
                b.Box(owl + new Vector3(s * 0.028f, 0.195f, 0f), new Vector3(0.012f, 0.025f, 0.012f), Slot.Bronze);
            }
            // The trident (Poseidon).
            b.Push(new Vector3(0.18f, 0.015f, 0.12f), Quaternion.Euler(90f, -50f, 0f));
            b.Box(new Vector3(0f, 0f, 0f), new Vector3(0.014f, 0.34f, 0.014f), Slot.Bronze);
            b.Box(new Vector3(0f, 0.17f, 0f), new Vector3(0.09f, 0.014f, 0.014f), Slot.Bronze);
            foreach (float x in new[] { -0.045f, 0f, 0.045f })
                b.Box(new Vector3(x, 0.21f, 0f), new Vector3(0.012f, 0.08f, 0.012f), Slot.Bronze);
            b.Pop();
            // The thunderbolt (Zeus): a zigzag in gold.
            var bolt = new Vector3(-0.05f, 0.012f, 0.42f);
            Vector3[] zig = { new Vector3(-0.1f, 0f, -0.05f), new Vector3(0f, 0f, -0.01f), new Vector3(-0.03f, 0f, 0.02f), new Vector3(0.1f, 0f, 0.06f) };
            for (int i = 0; i < zig.Length - 1; i++)
            {
                var d = zig[i + 1] - zig[i];
                b.Box(bolt + (zig[i] + zig[i + 1]) * 0.5f, new Vector3(0.022f, 0.022f, d.magnitude + 0.02f), Quaternion.LookRotation(d), Slot.Gold);
            }
            // The bow (Artemis): a curved stave and its string.
            var bow = new Vector3(0.26f, 0.012f, 0.36f);
            for (int i = 0; i < 6; i++)
            {
                float a0 = Mathf.Lerp(-70f, 70f, i / 6f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-70f, 70f, (i + 1) / 6f) * Mathf.Deg2Rad;
                Vector3 p0 = bow + new Vector3(Mathf.Cos(a0) * 0.06f, 0f, Mathf.Sin(a0) * 0.16f);
                Vector3 p1 = bow + new Vector3(Mathf.Cos(a1) * 0.06f, 0f, Mathf.Sin(a1) * 0.16f);
                b.Box((p0 + p1) * 0.5f, new Vector3(0.016f, 0.016f, (p1 - p0).magnitude + 0.01f), Quaternion.LookRotation(p1 - p0), Slot.Wood);
            }
            b.Box(bow + new Vector3(Mathf.Cos(70f * Mathf.Deg2Rad) * 0.06f, 0f, 0f), new Vector3(0.004f, 0.004f, 0.3f), Slot.ClothWhite);
        }

        // ------------------------------------------------------------------ the truce stone

        /// <summary>
        /// "Um marco de pedra no pé da escadaria, com uma coroa de oliveira gravada." A marble stele on a stepped base,
        /// crowned with a small pediment, the olive crown carved (and painted, as Greek reliefs were) on its face above a
        /// few lines of inscription.
        /// </summary>
        public static void TruceStone(MeshBuilder b)
        {
            b.Block(Vector3.zero, new Vector3(0.95f, 0.18f, 0.75f), Slot.Limestone);
            b.Block(Vector3.up * 0.18f, new Vector3(0.75f, 0.14f, 0.58f), Slot.Limestone);
            b.Block(Vector3.up * 0.32f, new Vector3(0.56f, 1.2f, 0.24f), Slot.Marble);
            b.Block(Vector3.up * 1.52f, new Vector3(0.66f, 0.07f, 0.3f), Slot.Marble);
            b.Push(Vector3.up * 1.59f, Quaternion.Euler(0f, 90f, 0f));
            b.Gable(Vector3.zero, 0.3f, 0.66f, 0.2f, Slot.Marble);
            b.Pop();
            b.Box(new Vector3(0f, 1.65f, 0.152f), new Vector3(0.08f, 0.08f, 0.01f), Slot.Red); // painted akroterion disc
            // The crown: two arcs of leaves meeting at the top, tied with a ribbon at the bottom.
            var center = new Vector3(0f, 1.12f, 0.125f);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(-80f, 75f, i / 7f) * Mathf.Deg2Rad;
                var p = center + new Vector3(side * Mathf.Cos(a) * 0.17f, Mathf.Sin(a) * 0.17f, 0f);
                var tangent = new Vector3(-side * Mathf.Sin(a), Mathf.Cos(a), 0f);
                float tilt = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg + side * 35f;
                b.Box(p, new Vector3(0.075f, 0.026f, 0.012f), Quaternion.Euler(0f, 0f, tilt), Slot.Leaf);
            }
            b.Box(center + new Vector3(0f, -0.18f, 0f), new Vector3(0.06f, 0.03f, 0.014f), Slot.Red);
            // The inscription.
            for (int line = 0; line < 4; line++)
                b.Box(new Vector3(0f, 0.82f - line * 0.09f, 0.122f), new Vector3(0.38f - (line % 2) * 0.08f, 0.025f, 0.008f), Slot.Dark);
        }

        // ------------------------------------------------------------------ the column

        private const int Flutes = 20;
        private const float DrumRadius = 0.52f, DrumHeight = 1.25f;

        /// <summary>A fluted drum standing on <paramref name="baseCenter"/>: twenty facets read as twenty flutes under flat light.</summary>
        private static void Drum(MeshBuilder b, Vector3 baseCenter, float rBottom, float rTop, float height)
        {
            b.Cylinder(baseCenter, rBottom, rTop, height, Flutes, Slot.Marble);
            b.Cylinder(baseCenter + Vector3.up * (height - 0.004f), rTop * 0.35f, rTop * 0.35f, 0.006f, 8, Slot.Limestone); // the empolion socket
        }

        /// <summary>Doric capital: the thin necking, the echinus swelling out and the square abacus.</summary>
        private static void Capital(MeshBuilder b, Vector3 baseCenter)
        {
            b.Cylinder(baseCenter, 0.46f, 0.47f, 0.08f, Flutes, Slot.Marble);
            b.Cylinder(baseCenter + Vector3.up * 0.08f, 0.47f, 0.7f, 0.22f, Flutes, Slot.Marble);
            b.Block(baseCenter + Vector3.up * 0.3f, new Vector3(1.5f, 0.24f, 1.5f), Slot.Marble);
        }

        /// <summary>The fallen column: three drums lying where they rolled and the capital tipped on its side.</summary>
        public static void FallenDrums(MeshBuilder b)
        {
            var drums = new (Vector3 at, float yaw)[] { (new Vector3(-1.8f, 0f, 0f), 0f), (new Vector3(-0.55f, 0f, 0.12f), 6f), (new Vector3(0.75f, 0f, -0.05f), -9f) };
            for (int i = 0; i < drums.Length; i++)
            {
                b.Push(drums[i].at + Vector3.up * DrumRadius, Quaternion.Euler(0f, drums[i].yaw, 90f));
                Drum(b, new Vector3(0f, -DrumHeight * 0.5f, 0f), DrumRadius, DrumRadius * 0.97f, DrumHeight - 0.06f);
                b.Pop();
            }
            // A chip broken off the last drum, and the capital tipped over, abacus down at an angle.
            b.Box(new Vector3(1.55f, 0.08f, 0.6f), new Vector3(0.28f, 0.16f, 0.2f), Quaternion.Euler(10f, 35f, 12f), Slot.Marble);
            b.Push(new Vector3(2.25f, 0.5f, 0.15f), Quaternion.Euler(0f, 12f, -78f));
            Capital(b, new Vector3(0f, -0.25f, 0f));
            b.Pop();
            b.Box(new Vector3(-0.2f, 0.05f, -0.75f), new Vector3(0.22f, 0.1f, 0.18f), Quaternion.Euler(0f, -20f, 8f), Slot.Marble);
        }

        /// <summary>The column standing again: four drums, the capital and a length of architrave with its frieze.</summary>
        public static void StandingColumn(MeshBuilder b)
        {
            b.Block(Vector3.zero, new Vector3(1.4f, 0.08f, 1.4f), Slot.Limestone); // stylobate block
            for (int i = 0; i < 4; i++)
            {
                float r0 = DrumRadius * (1f - i * 0.04f), r1 = DrumRadius * (1f - (i + 1) * 0.04f);
                Drum(b, Vector3.up * (0.08f + i * DrumHeight), r0, r1, DrumHeight);
            }
            float top = 0.08f + 4f * DrumHeight;
            Capital(b, Vector3.up * top);
            top += 0.54f;
            b.Block(Vector3.up * top, new Vector3(1.6f, 0.62f, 3.4f), Slot.Marble);       // architrave
            b.Block(Vector3.up * (top + 0.62f), new Vector3(1.66f, 0.08f, 3.46f), Slot.Marble); // taenia
            float frieze = top + 0.7f;
            b.Block(Vector3.up * frieze, new Vector3(1.56f, 0.6f, 3.36f), Slot.Marble);
            for (int i = 0; i < 4; i++) // triglyphs, painted blue, on both long faces
            {
                float z = -1.35f + i * 0.9f;
                foreach (int s in new[] { -1, 1 })
                    b.Box(new Vector3(s * 0.79f, frieze + 0.3f, z), new Vector3(0.03f, 0.56f, 0.38f), Slot.Blue);
            }
            b.Block(Vector3.up * (frieze + 0.6f), new Vector3(1.8f, 0.14f, 3.6f), Slot.Marble); // cornice
        }
    }
}
