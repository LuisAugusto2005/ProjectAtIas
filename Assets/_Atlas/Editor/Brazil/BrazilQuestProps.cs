using UnityEngine;
using A = Atlas.EditorTools.Brazil.BrazilArchitecture;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Brazil
{
    public static partial class BrazilSceneBuilder
    {
        /// <summary>A material of the level palette, for meshes built outside the scene build (the quest props).</summary>
        internal static Material PaletteMaterial(int slot) => (palette ?? (palette = CreatePalette()))[slot];
    }

    /// <summary>
    /// The quest props of the Brazil level, built like the rest of the map (flat-shaded convex pieces in the level
    /// palette) and drawn exactly as the dialogue describes them: the burnt clearing with the manioc sprouting, the bank
    /// with its pale band of clay, the cut brazilwood with its red heart, the stiff leaves in the crack of the rock, the
    /// bark canoe on the shore with its pole, the drying platforms of the plaza and the wet rocks at the foot of the
    /// falls. Every recipe builds in local space, origin on the ground (the pool ledge: on the pool's bed), front +Z.
    /// </summary>
    internal static class BrazilQuestProps
    {
        private const string MeshFolder = "Assets/_Atlas/Environment/Brazil/QuestProps";

        /// <summary>Builds <paramref name="recipe"/>, saves it as <paramref name="meshName"/> and hangs it on the prop.</summary>
        public static void Dress(GameObject prop, string meshName, System.Action<MeshBuilder> recipe)
        {
            var b = new MeshBuilder();
            recipe(b);
            var mesh = QuestPropDressing.SaveMesh(b.ToMesh(meshName, out int[] slots), MeshFolder, meshName);
            QuestPropDressing.Model(prop, mesh, QuestPropDressing.Materials(slots, BrazilSceneBuilder.PaletteMaterial));
        }

        // ------------------------------------------------------------------ line A: the coivara

        /// <summary>
        /// "Troncos queimados em pé, carvão até o tornozelo e, brotando no meio, a rama da mandioca. As raízes estão
        /// logo abaixo." Ash underfoot, a burnt stump and log, two manioc sprouts with their roots breaking the soil,
        /// and three roots already pulled lying in front.
        /// </summary>
        public static void Coivara(MeshBuilder b)
        {
            var rng = new System.Random(31);
            b.Cylinder(new Vector3(0f, -0.03f, 0f), 1.3f, 1.2f, 0.05f, 12, BSlot.Ash);
            for (int i = 0; i < 14; i++)
            {
                float a = A.Range(rng, 0f, 360f), r = A.Range(rng, 0.3f, 1.15f);
                var p = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r, 0.04f, Mathf.Sin(a * Mathf.Deg2Rad) * r);
                b.Box(p, new Vector3(A.Range(rng, 0.1f, 0.22f), A.Range(rng, 0.05f, 0.09f), A.Range(rng, 0.07f, 0.13f)),
                    Quaternion.Euler(A.Range(rng, -15f, 15f), A.Range(rng, 0f, 180f), A.Range(rng, -15f, 15f)), BSlot.Ash);
            }
            A.Stump(b, new Vector3(-0.55f, 0f, -0.4f), 0.26f, 0.8f, true);
            A.Stump(b, new Vector3(0.75f, 0f, -0.55f), 0.18f, 0.45f, true);
            A.CharredLog(b, new Vector3(0.1f, 0f, -0.85f), 2.2f, 0.17f, 12f);

            var sprouts = new[] { new Vector3(0.2f, 0f, 0.1f), new Vector3(-0.25f, 0f, 0.42f) };
            ManiocSprout(b, sprouts[0], 1.05f, rng);
            ManiocSprout(b, sprouts[1], 0.75f, rng);
            foreach (var s in sprouts)
            {
                // The swollen roots just under the soil, their backs showing.
                b.Blob(s + Vector3.up * 0.02f, new Vector3(0.16f, 0.06f, 0.16f), 0.2f, 7, BSlot.Ash, 2, 6);
                for (int i = 0; i < 4; i++)
                {
                    var dir = Quaternion.Euler(0f, i * 90f + A.Range(rng, -25f, 25f), 0f) * Vector3.forward;
                    Taper(b, s + dir * 0.06f + Vector3.down * 0.03f, s + dir * A.Range(rng, 0.45f, 0.6f) + Vector3.up * 0.02f,
                        0.065f, 0.025f, BSlot.Root, 6);
                }
            }
            // Three already pulled, lying in front: what the player takes.
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(-0.25f + i * 0.22f, 0.06f, 0.85f + (i % 2) * 0.08f);
                var dir = Quaternion.Euler(0f, 70f + i * 18f, 0f) * Vector3.forward;
                Taper(b, p - dir * 0.28f, p + dir * 0.28f, 0.07f, 0.03f, BSlot.Root, 6);
            }
        }

        /// <summary>A manioc cutting sprouting: a knotty reddish stem and a few palmate leaves of five to seven lobes.</summary>
        private static void ManiocSprout(MeshBuilder b, Vector3 p, float height, System.Random rng)
        {
            var top = p + new Vector3(A.Range(rng, -0.08f, 0.08f), height, A.Range(rng, -0.08f, 0.08f));
            Taper(b, p, top, 0.03f, 0.02f, BSlot.Root, 6);
            for (int k = 1; k <= 3; k++) b.Cylinder(Vector3.Lerp(p, top, k / 4f), 0.034f, 0.034f, 0.025f, 6, BSlot.Root);
            int leaves = 4;
            for (int l = 0; l < leaves; l++)
            {
                var dir = Quaternion.Euler(0f, l * (360f / leaves) + A.Range(rng, -20f, 20f), 0f) * Vector3.forward;
                float drop = l % 2 == 0 ? 0f : -0.18f;
                var stalkEnd = top + dir * 0.2f + Vector3.up * (0.06f + drop);
                Taper(b, top + Vector3.up * drop * 0.5f, stalkEnd, 0.009f, 0.007f, BSlot.Urucum, 4);
                for (int lobe = 0; lobe < 5; lobe++)
                {
                    float spread = (lobe - 2) * 28f;
                    var lobeDir = (Quaternion.AngleAxis(spread, Vector3.up) * dir + Vector3.down * 0.25f).normalized;
                    Leaf(b, stalkEnd, lobeDir, lobe == 2 ? 0.3f : 0.24f, 0.07f, BSlot.Leaf);
                }
            }
        }

        // ------------------------------------------------------------------ line C: the clay bank

        /// <summary>
        /// "O rio cortou o barranco e deixou o barro à vista, numa faixa clara. Dá para tirar com a mão." A bank of red
        /// earth cut on its front face, a band of pale clay across the cut, scooped lumps at its foot and a gourd bowl of
        /// clay already dug.
        /// </summary>
        public static void ClayBank(MeshBuilder b)
        {
            var rng = new System.Random(12);
            const float w = 2.1f, back = -0.8f, front = 0.4f, high = 0.85f, low = 0.08f;
            Wedge(b, w, back, front, high, low, BSlot.Clay);
            // Rounded shoulders of earth at both ends, so the bank grows out of the ground instead of being cut from it.
            foreach (int s in new[] { -1, 1 })
                b.Blob(new Vector3(s * (w * 0.5f - 0.05f), 0.1f, (back + front) * 0.5f - 0.1f), new Vector3(0.45f, 0.55f, 0.7f), 0.25f, 30 + s, BSlot.Clay, 3, 7);
            // The pale clay where the river cut it: one band across the slope, ragged at both ends.
            SlopePatch(b, back, front, high, low, -0.95f, 0.95f, 0.32f, 0.7f, BSlot.ClayLight);
            SlopePatch(b, back, front, high, low, -0.7f, -0.1f, 0.26f, 0.4f, BSlot.ClayLight);
            SlopePatch(b, back, front, high, low, 0.2f, 0.8f, 0.6f, 0.78f, BSlot.ClayLight);
            // Grass and roots along the top edge, hanging over the cut.
            for (int i = 0; i < 6; i++)
                b.Blob(new Vector3(-0.9f + i * 0.36f, high - 0.02f, back + 0.05f + A.Range(rng, -0.05f, 0.08f)),
                    new Vector3(A.Range(rng, 0.2f, 0.28f), A.Range(rng, 0.1f, 0.16f), 0.2f), 0.3f, 40 + i, i % 2 == 0 ? BSlot.Leaf : BSlot.Moss, 2, 6);
            for (int i = 0; i < 5; i++)
                Taper(b, new Vector3(-0.75f + i * 0.38f, high - 0.04f, back + 0.14f), new Vector3(-0.7f + i * 0.38f, high - 0.36f, back + 0.33f),
                    0.02f, 0.008f, BSlot.WoodDark, 4);
            // Where hands have dug: lumps at the foot and a gourd bowl full.
            for (int i = 0; i < 4; i++)
                b.Blob(new Vector3(A.Range(rng, -0.7f, 0.5f), 0.05f, front + A.Range(rng, 0.08f, 0.3f)),
                    new Vector3(0.12f, 0.07f, 0.1f), 0.3f, 50 + i, BSlot.ClayLight, 2, 6);
            A.Cuia(b, new Vector3(0.7f, 0f, front + 0.22f), 1.3f);
            b.Blob(new Vector3(0.7f, 0.13f, front + 0.22f), new Vector3(0.16f, 0.06f, 0.16f), 0.2f, 61, BSlot.ClayLight, 2, 6);
        }

        // ------------------------------------------------------------------ side quest: the brazilwood logs

        /// <summary>
        /// "Toras curtas empilhadas no chão do bosque. O corte mostra o miolo, de um vermelho escuro que mancha a mão."
        /// Six short logs stacked along X, each cut end showing the red heart inside a ring of sapwood, a split piece and
        /// red dust on the ground.
        /// </summary>
        public static void BrazilwoodLogs(MeshBuilder b)
        {
            const float r = 0.19f;
            var logs = new (float z, float y, float length, float shift)[]
            {
                (-0.4f, r, 2f, 0f), (0f, r, 2.15f, 0.08f), (0.4f, r, 1.9f, -0.06f),
                (-0.2f, r * 2.7f, 1.85f, 0.05f), (0.2f, r * 2.7f, 2.05f, -0.04f), (0f, r * 4.4f, 1.7f, 0.1f)
            };
            foreach (var (z, y, length, shift) in logs) CutLog(b, new Vector3(shift, y, z), length, r);
            // A split half lying in front, its red inside up.
            b.Push(new Vector3(0.2f, 0.07f, 0.72f), Quaternion.Euler(0f, 8f, 0f));
            b.Box(new Vector3(0f, 0f, 0f), new Vector3(1.3f, 0.12f, 0.3f), BSlot.Bark);
            b.Box(new Vector3(0f, 0.065f, 0f), new Vector3(1.28f, 0.02f, 0.24f), BSlot.Urucum);
            b.Pop();
            var rng = new System.Random(5);
            for (int i = 0; i < 9; i++)
                b.Box(new Vector3(A.Range(rng, -1.2f, 1.2f), 0.02f, A.Range(rng, 0.45f, 0.75f) * (i % 2 == 0 ? 1f : -1f)),
                    new Vector3(0.09f, 0.02f, 0.05f), Quaternion.Euler(0f, A.Range(rng, 0f, 180f), 0f), i % 3 == 0 ? BSlot.Bark : BSlot.Urucum);
        }

        private static void CutLog(MeshBuilder b, Vector3 center, float length, float radius)
        {
            b.Push(center, Quaternion.Euler(0f, 0f, 90f));
            b.Cylinder(Vector3.down * (length * 0.5f), radius, radius * 0.94f, length, 9, BSlot.Bark);
            foreach (int e in new[] { -1, 1 })
            {
                float y = e > 0 ? length * 0.5f : -length * 0.5f - 0.025f;
                b.Cylinder(new Vector3(0f, y, 0f), radius * 0.86f, radius * 0.86f, 0.015f, 9, BSlot.ClayLight);
                b.Cylinder(new Vector3(0f, y + (e > 0 ? 0.002f : -0.002f), 0f), radius * 0.6f, radius * 0.6f, 0.018f, 9, BSlot.Urucum);
            }
            b.Pop();
        }

        // ------------------------------------------------------------------ side quest: the leaves on the rock

        /// <summary>
        /// "No alto da pedra, numa fenda cheia de terra, uma touceira de folhas duras e brilhantes." A crack of dark earth
        /// in the granite and a clump of stiff, glossy lance-shaped leaves fanning out of it.
        /// </summary>
        public static void RockLeaves(MeshBuilder b)
        {
            var rng = new System.Random(77);
            // The crack: two lips of rock and the earth between them.
            b.Box(new Vector3(0f, 0.03f, 0f), new Vector3(1.1f, 0.07f, 0.34f), Quaternion.Euler(0f, 20f, 0f), BSlot.Dark);
            b.Blob(new Vector3(0.05f, 0.06f, 0.02f), new Vector3(0.36f, 0.08f, 0.22f), 0.25f, 3, BSlot.WoodDark, 2, 7);
            foreach (int s in new[] { -1, 1 })
                b.Blob(Quaternion.Euler(0f, 20f, 0f) * new Vector3(0f, 0.04f, s * 0.3f), new Vector3(0.6f, 0.1f, 0.14f), 0.3f, 8 + s, BSlot.Stone, 2, 7);
            // The clump: an outer ring that arches out and an inner ring that stands up.
            int outer = 11, inner = 7;
            for (int i = 0; i < outer + inner; i++)
            {
                bool isInner = i >= outer;
                float yaw = (isInner ? (i - outer) * 360f / inner + 25f : i * 360f / outer) + A.Range(rng, -12f, 12f);
                float tilt = isInner ? A.Range(rng, 12f, 26f) : A.Range(rng, 42f, 58f);
                var dir = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f) * Vector3.up;
                var basePoint = new Vector3(A.Range(rng, -0.06f, 0.06f), 0.08f, A.Range(rng, -0.05f, 0.05f));
                Leaf(b, basePoint, dir, isInner ? A.Range(rng, 0.5f, 0.62f) : A.Range(rng, 0.38f, 0.5f), 0.11f,
                    i % 4 == 0 ? BSlot.Moss : BSlot.Leaf);
            }
        }

        // ------------------------------------------------------------------ line B: the bark canoe

        /// <summary>
        /// "Uma canoa feita de uma grande casca de árvore, amarrada nas pontas, encostada na margem. Ao lado, uma vara
        /// comprida de empurrar." The map's canoe recipe pulled up on the shore, lashed at both ends, its mooring line to
        /// a stake, and the pole lying beside it. Bow towards +Z (the water).
        /// </summary>
        public static void BarkCanoe(MeshBuilder b)
        {
            const float length = 4.6f, hl = length * 0.5f;
            b.Push(new Vector3(0f, 0.31f, 0f), Quaternion.Euler(-2f, 0f, 5f));
            A.Canoe(b, length, false);
            foreach (int e in new[] { -1, 1 })
            for (int k = 0; k < 3; k++)
            {
                float z = e * (hl * 0.72f + k * 0.09f);
                b.Box(new Vector3(0f, 0.12f, z), new Vector3(0.96f - k * 0.12f, 0.05f, 0.05f), BSlot.Fiber);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new Vector3(s * (0.46f - k * 0.06f), -0.08f, z), new Vector3(0.05f, 0.42f, 0.05f), Quaternion.Euler(0f, 0f, s * -18f), BSlot.Fiber);
            }
            b.Box(new Vector3(0f, 0.02f, -0.6f), new Vector3(0.7f, 0.05f, 0.18f), BSlot.WoodDark); // thwart
            b.Box(new Vector3(0f, 0.02f, 0.7f), new Vector3(0.7f, 0.05f, 0.18f), BSlot.WoodDark);
            b.Pop();
            // The pole, lying along the canoe.
            b.Push(new Vector3(0.95f, 0.05f, -0.1f), Quaternion.Euler(90f, -4f, 0f));
            b.Cylinder(new Vector3(0f, -2.2f, 0f), 0.04f, 0.032f, 4.4f, 6, BSlot.Wood);
            b.Pop();
            // The mooring: a stake at the bow and the line to it.
            A.Stake(b, new Vector3(-0.75f, 0f, 2.2f), 0.75f, 0.06f);
            Taper(b, new Vector3(-0.72f, 0.5f, 2.2f), new Vector3(-0.05f, 0.62f, 2.15f), 0.015f, 0.015f, BSlot.Fiber, 4);
        }

        // ------------------------------------------------------------------ line C: the drying racks

        /// <summary>
        /// "Plataformas de varas no sol, com sementes, raízes em rodelas e peixe secando. Um cesto de sementes graúdas
        /// está no canto." A platform of sticks on forked posts with a mat of seeds and manioc slices, a pole frame with
        /// fish hanging, and the basket of big seeds on the ground in the corner (front-left).
        /// </summary>
        public static void DryingRacks(MeshBuilder b)
        {
            var rng = new System.Random(9);
            const float h = 0.95f;
            var c = new Vector3(-0.25f, 0f, -0.35f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                var post = c + new Vector3(sx * 0.95f, 0f, sz * 0.6f);
                b.Cylinder(post, 0.06f, 0.05f, h, 6, BSlot.Wood);
                Taper(b, post + Vector3.up * h, post + new Vector3(sx * 0.08f, h + 0.14f, 0f), 0.03f, 0.02f, BSlot.Wood, 4); // the fork
            }
            for (int sz = -1; sz <= 1; sz += 2)
                b.Box(c + new Vector3(0f, h + 0.02f, sz * 0.6f), new Vector3(2.1f, 0.06f, 0.06f), BSlot.WoodDark);
            for (int i = 0; i < 11; i++)
                b.Box(c + new Vector3(Mathf.Lerp(-0.95f, 0.95f, i / 10f), h + 0.07f, 0f), new Vector3(0.05f, 0.04f, 1.36f), BSlot.WoodDark);
            b.Block(c + new Vector3(0f, h + 0.09f, 0f), new Vector3(1.85f, 0.02f, 1.1f), BSlot.Fiber);
            // Seeds in heaps (corn, beans, urucum) and manioc cut in rounds.
            float mat = h + 0.11f;
            b.Blob(c + new Vector3(-0.55f, mat, -0.2f), new Vector3(0.28f, 0.06f, 0.22f), 0.2f, 1, BSlot.FeatherYellow, 2, 7);
            b.Blob(c + new Vector3(-0.1f, mat, 0.25f), new Vector3(0.22f, 0.05f, 0.2f), 0.2f, 2, BSlot.WoodDark, 2, 7);
            b.Blob(c + new Vector3(0.05f, mat, -0.28f), new Vector3(0.15f, 0.04f, 0.13f), 0.2f, 3, BSlot.Urucum, 2, 6);
            for (int i = 0; i < 12; i++)
                b.Cylinder(c + new Vector3(0.35f + (i % 4) * 0.15f, mat - 0.005f, -0.3f + (i / 4) * 0.24f + A.Range(rng, -0.03f, 0.03f)),
                    0.065f, 0.065f, 0.018f, 7, BSlot.ClayLight);
            // The fish frame, at the back: two forked posts and a pole, fish hung by the gills.
            var frame = new Vector3(0.05f, 0f, 0.75f);
            const float top = 1.75f;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Cylinder(frame + new Vector3(s * 1.15f, 0f, 0f), 0.06f, 0.05f, top, 6, BSlot.Wood);
                Taper(b, frame + new Vector3(s * 1.15f, top, 0f), frame + new Vector3(s * 1.2f, top + 0.15f, 0.05f), 0.03f, 0.02f, BSlot.Wood, 4);
            }
            b.Push(frame + new Vector3(0f, top + 0.03f, 0f), Quaternion.Euler(0f, 0f, 90f));
            b.Cylinder(new Vector3(0f, -1.25f, 0f), 0.035f, 0.035f, 2.5f, 6, BSlot.WoodDark);
            b.Pop();
            for (int i = 0; i < 5; i++)
            {
                var hook = frame + new Vector3(-0.8f + i * 0.4f, top, 0f);
                float len = A.Range(rng, 0.38f, 0.5f);
                b.Box(hook + Vector3.down * 0.06f, new Vector3(0.012f, 0.12f, 0.012f), BSlot.Fiber);
                var body = hook + Vector3.down * (0.12f + len * 0.5f);
                b.Blob(body, new Vector3(0.035f, len * 0.5f, 0.09f), 0f, 20 + i, BSlot.Stone, 3, 6);
                b.Face(BSlot.Stone, body + Vector3.down * len * 0.5f,
                    body + new Vector3(0f, -len * 0.45f, 0f), body + new Vector3(0f, -len * 0.5f - 0.12f, -0.09f), body + new Vector3(0f, -len * 0.5f - 0.12f, 0.09f));
                b.Face(BSlot.Stone, body + new Vector3(0.1f, -len * 0.5f, 0f),
                    body + new Vector3(0f, -len * 0.45f, 0f), body + new Vector3(0f, -len * 0.5f - 0.12f, -0.09f), body + new Vector3(0f, -len * 0.5f - 0.12f, 0.09f));
            }
            // The basket of big seeds, on the ground in the corner.
            var basket = new Vector3(-1.05f, 0f, 0.95f);
            A.Basket(b, basket, 1f, false);
            for (int i = 0; i < 9; i++)
                b.Blob(basket + new Vector3((i % 3 - 1) * 0.12f, 0.43f + (i % 2) * 0.03f, (i / 3 - 1) * 0.12f),
                    new Vector3(0.06f, 0.045f, 0.05f), 0.15f, 30 + i, i % 3 == 0 ? BSlot.Urucum : BSlot.WoodDark, 2, 6);
            // A cut root waiting to be sliced.
            Taper(b, c + new Vector3(0.9f, 0.04f, -0.95f), c + new Vector3(0.4f, 0.04f, -1.05f), 0.07f, 0.035f, BSlot.Root, 6);
        }

        // ------------------------------------------------------------------ line B: the falls pool

        /// <summary>
        /// "A água desce do paredão e cai num poço fundo. O borrifo molha a pedra toda em volta." A ledge of wet granite
        /// rising from the pool's bed to just above the water, mossy where the spray falls, so the place where the gourd
        /// is filled is something to walk up to. <paramref name="waterDepth"/> is the water surface above the origin.
        /// </summary>
        public static void FallsLedge(MeshBuilder b, float waterDepth)
        {
            float top = Mathf.Max(waterDepth, 0f) + 0.22f;
            var rocks = new (Vector3 at, Vector3 radii, int seed)[]
            {
                (new Vector3(-0.2f, 0f, -0.55f), new Vector3(1.25f, 1f, 0.95f), 1),
                (new Vector3(0.95f, 0f, 0.35f), new Vector3(0.75f, 0.85f, 0.7f), 2),
                (new Vector3(-1.05f, 0f, 0.55f), new Vector3(0.65f, 0.9f, 0.6f), 3),
                (new Vector3(0.3f, 0f, 1.05f), new Vector3(0.45f, 0.75f, 0.42f), 4),
            };
            foreach (var (at, radii, seed) in rocks)
            {
                float height = top - (seed == 1 ? 0f : 0.08f * seed);
                var r = new Vector3(radii.x, Mathf.Max(height * 0.6f, 0.4f), radii.z);
                b.Blob(new Vector3(at.x, height - r.y, at.z), r, 0.22f, 90 + seed, BSlot.Stone, 3, 7);
                b.Blob(new Vector3(at.x + 0.05f, height - 0.02f, at.z - 0.05f), new Vector3(radii.x * 0.6f, 0.07f, radii.z * 0.55f), 0.25f, 95 + seed, BSlot.Moss, 2, 7);
            }
        }

        // ------------------------------------------------------------------ shapes

        /// <summary>A cylinder from one point to another, tapering from <paramref name="r0"/> to <paramref name="r1"/>.</summary>
        private static void Taper(MeshBuilder b, Vector3 from, Vector3 to, float r0, float r1, int slot, int segments)
        {
            var d = to - from;
            if (d.sqrMagnitude < 1e-6f) return;
            b.Push(from, Quaternion.FromToRotation(Vector3.up, d));
            b.Cylinder(Vector3.zero, r0, r1, d.magnitude, segments, slot);
            b.Pop();
        }

        /// <summary>A flat lance-shaped leaf, drawn on both sides.</summary>
        private static void Leaf(MeshBuilder b, Vector3 at, Vector3 dir, float length, float width, int slot)
        {
            dir.Normalize();
            var side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
            side = side.normalized * (width * 0.5f);
            var normal = Vector3.Cross(side, dir).normalized;
            Vector3 mid = at + dir * (length * 0.4f) + normal * (length * 0.04f), tip = at + dir * length;
            b.Face(slot, mid - normal, at, mid + side, tip, mid - side);
            b.Face(slot, mid + normal, at, mid + side, tip, mid - side);
        }

        /// <summary>An earth bank: full width along X, sloping down from <paramref name="high"/> at z = back to low at z = front.</summary>
        private static void Wedge(MeshBuilder b, float width, float back, float front, float high, float low, int slot)
        {
            float w = width * 0.5f;
            Vector3 b0 = new Vector3(-w, 0f, back), b1 = new Vector3(w, 0f, back), f0 = new Vector3(-w, 0f, front), f1 = new Vector3(w, 0f, front);
            Vector3 t0 = new Vector3(-w, high, back), t1 = new Vector3(w, high, back), u0 = new Vector3(-w, low, front), u1 = new Vector3(w, low, front);
            var centroid = new Vector3(0f, (high + low) * 0.3f, (back + front) * 0.5f);
            b.Face(slot, centroid, t0, t1, u1, u0); // the cut
            b.Face(slot, centroid, b0, b1, t1, t0);
            b.Face(slot, centroid, f0, f1, u1, u0);
            b.Face(slot, centroid, b0, t0, u0, f0);
            b.Face(slot, centroid, b1, t1, u1, f1);
            b.Face(slot, centroid, b0, b1, f1, f0);
        }

        /// <summary>
        /// A patch laid on the wedge's sloped face: from x0 to x1 across, between fractions t0 and t1 down the slope,
        /// lifted off the face by <paramref name="lift"/>.
        /// </summary>
        private static void SlopePatch(MeshBuilder b, float back, float front, float high, float low, float x0, float x1,
            float t0, float t1, int slot, float lift = 0.012f)
        {
            Vector3 Point(float t, float x) => new Vector3(x, Mathf.Lerp(high, low, t), Mathf.Lerp(back, front, t));
            var normal = Vector3.Cross(Point(1f, 0f) - Point(0f, 0f), Vector3.right).normalized;
            if (normal.y < 0f) normal = -normal;
            var up = normal * lift;
            float xm = (x0 + x1) * 0.5f, tm = (t0 + t1) * 0.5f, inset = (x1 - x0) * 0.2f;
            var mid = Point(tm, xm) + up;
            b.Face(slot, mid - normal, Point(t0, x0 + inset) + up, Point(t0, x1 - inset) + up, Point(tm, x1) + up,
                Point(t1, x1 - inset) + up, Point(t1, x0 + inset) + up, Point(tm, x0) + up);
        }
    }
}
