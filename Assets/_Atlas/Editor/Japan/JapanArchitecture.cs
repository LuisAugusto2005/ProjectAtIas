using System;
using UnityEngine;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Japan
{
    /// <summary>Material slots shared by every generated mesh of the Japan level (see JapanSceneBuilder.CreatePalette).</summary>
    internal static class JSlot
    {
        public const int Plaster = 0, DarkWood = 1, Wood = 2, Vermilion = 3, Tile = 4, Thatch = 5, Stone = 6, StoneDark = 7,
            Paper = 8, Gold = 9, Bronze = 10, Black = 11, Gravel = 12, ClothRed = 13, ClothIndigo = 14, ClothWhite = 15,
            ClothBrown = 16, Bamboo = 17, Moss = 18, Clay = 19, Straw = 20, Copper = 21, Lantern = 22, Water = 23,
            // Talker robes beyond the four shared cloths, and the undyed linen of everyone who does not speak.
            ClothPlain = 24, ClothOchre = 25, ClothTeal = 26, ClothStorm = 27, Count = 28;
    }

    /// <summary>
    /// Blockout recipes for Feudal Japan (early Edo period) buildings, props and vegetation. Every recipe builds in local
    /// space: origin at ground level in the middle of the footprint, front (entrance) towards +Z.
    /// Sizes are game-scale approximations, not survey measurements.
    /// </summary>
    internal static class JapanArchitecture
    {
        // ------------------------------------------------------------------ roofs and walls

        /// <summary>
        /// Sloped roof from the eave rectangle (half sizes ex, ez at the base point) up to an inner rectangle (ix, iz)
        /// <paramref name="rise"/> higher. Hip roof: (ex - ez, 0); pyramid: (0, 0); skirt roof around an upper storey:
        /// that storey's walls. curve &gt; 1 gives the concave profile of Japanese tiled roofs (flat at the eave, steep
        /// at the top); upturn lifts the corners. gableEnds keeps only the two long slopes (the caller closes the ends).
        /// </summary>
        public static void Roof(MeshBuilder b, Vector3 c, float ex, float ez, float ix, float iz, float rise, float curve,
            float upturn, float thickness, int topSlot, int edgeSlot, int segS = 6, int segT = 4, bool gableEnds = false)
        {
            var eave = new[] { new Vector2(ex, ez), new Vector2(-ex, ez), new Vector2(-ex, -ez), new Vector2(ex, -ez) };
            var inner = new[] { new Vector2(ix, iz), new Vector2(-ix, iz), new Vector2(-ix, -iz), new Vector2(ix, -iz) };
            Vector3 below = c + Vector3.down * (rise + 30f);
            Vector3 above = c + Vector3.up * (rise + 30f);
            Vector3 middle = c + Vector3.up * (rise * 0.3f);
            Vector3 drop = Vector3.down * thickness;
            var grid = new Vector3[segS + 1, segT + 1];
            for (int side = 0; side < 4; side++)
            {
                if (gableEnds && (side & 1) == 1) continue;
                Vector2 a0 = eave[side], a1 = eave[(side + 1) % 4], i0 = inner[side], i1 = inner[(side + 1) % 4];
                for (int s = 0; s <= segS; s++)
                for (int t = 0; t <= segT; t++)
                {
                    float u = s / (float)segS, v = t / (float)segT;
                    Vector2 p = Vector2.Lerp(Vector2.Lerp(a0, a1, u), Vector2.Lerp(i0, i1, u), v);
                    float corner = gableEnds ? 0f : Mathf.Abs(2f * u - 1f);
                    float lift = upturn * corner * corner * corner * (1f - v) * (1f - v);
                    grid[s, t] = c + new Vector3(p.x, rise * Mathf.Pow(v, curve) + lift, p.y);
                }
                for (int s = 0; s < segS; s++)
                {
                    for (int t = 0; t < segT; t++)
                    {
                        Vector3 p00 = grid[s, t], p10 = grid[s + 1, t], p11 = grid[s + 1, t + 1], p01 = grid[s, t + 1];
                        b.Face(topSlot, below, p00, p10, p11);
                        b.Face(topSlot, below, p00, p11, p01);
                        b.Face(edgeSlot, above, p00 + drop, p10 + drop, p11 + drop);
                        b.Face(edgeSlot, above, p00 + drop, p11 + drop, p01 + drop);
                    }
                    b.Face(edgeSlot, middle, grid[s, 0], grid[s + 1, 0], grid[s + 1, 0] + drop, grid[s, 0] + drop);
                }
            }
        }

        /// <summary>Hip roof with a gable on top (irimoya), the classic temple / castle / farmhouse silhouette.</summary>
        public static void Irimoya(MeshBuilder b, Vector3 c, float ex, float ez, float rise, float curve, float upturn,
            float thickness, int topSlot, int edgeSlot, int gableSlot)
        {
            bool alongX = ex >= ez;
            float r = Mathf.Abs(ex - ez);
            Roof(b, c, ex, ez, alongX ? r : 0f, alongX ? 0f : r, rise, curve, upturn, thickness, topSlot, edgeSlot);
            // Gable: from 55% of the slope up to the ridge; its triangular ends stand just inside the hip slopes,
            // so their upper part shows above them.
            float yg = rise * Mathf.Pow(IrimoyaGableStart, curve);
            float half = (alongX ? ez : ex) * (1f - IrimoyaGableStart);
            float length = IrimoyaRidgeHalf(ex, ez);
            b.Push(c + Vector3.up * yg, alongX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity);
            b.Gable(Vector3.zero, half * 2f, length * 2f, rise - yg + 0.05f, topSlot);
            for (int s = -1; s <= 1; s += 2)
                b.Gable(new Vector3(0f, 0.02f, s * (length + 0.02f)), half * 1.9f, 0.06f, (rise - yg) * 0.92f, gableSlot);
            b.Pop();
            Ridge(b, c + Vector3.up * rise, alongX, 2f * length + 0.3f, topSlot);
        }

        private const float IrimoyaGableStart = 0.55f;

        /// <summary>Half length of an irimoya ridge (where its gable ends and ridge ornaments sit).</summary>
        public static float IrimoyaRidgeHalf(float ex, float ez) =>
            Mathf.Abs(ex - ez) + Mathf.Min(ex, ez) * (1f - IrimoyaGableStart) * 0.9f;

        /// <summary>Two-slope roof (kirizuma) with closed gable ends; ridge along X.</summary>
        public static void GableRoof(MeshBuilder b, Vector3 c, float ex, float ez, float rise, float curve, float thickness,
            int topSlot, int edgeSlot, int gableSlot, float gableInset = 0.4f)
        {
            Roof(b, c, ex, ez, ex, 0f, rise, curve, 0f, thickness, topSlot, edgeSlot, 3, 3, true);
            float gx = ex - gableInset;
            for (int s = -1; s <= 1; s += 2)
            {
                var p0 = c + new Vector3(s * gx, -thickness, ez - 0.2f);
                var p1 = c + new Vector3(s * gx, -thickness, -(ez - 0.2f));
                var p2 = c + new Vector3(s * gx, rise - thickness, 0f);
                b.Face(gableSlot, c + new Vector3(0f, rise * 0.3f, 0f), p0, p1, p2);
            }
            Ridge(b, c + Vector3.up * rise, true, 2f * ex + 0.1f, topSlot);
        }

        private static void Ridge(MeshBuilder b, Vector3 top, bool alongX, float length, int slot)
        {
            var size = alongX ? new Vector3(length, 0.32f, 0.42f) : new Vector3(0.42f, 0.32f, length);
            b.Box(top + Vector3.up * 0.08f, size, slot);
            // Raised end tiles (onigawara).
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 end = top + (alongX ? new Vector3(s * length * 0.5f, 0.28f, 0f) : new Vector3(0f, 0.28f, s * length * 0.5f));
                b.Box(end, new Vector3(0.45f, 0.6f, 0.45f), slot);
            }
        }

        /// <summary>Golden ornamental fish (shachihoko) on a castle ridge end, facing inward.</summary>
        public static void Shachihoko(MeshBuilder b, Vector3 p, float scale, float yaw)
        {
            b.Push(p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
            b.Blob(new Vector3(0f, 0.45f, 0f), new Vector3(0.22f, 0.45f, 0.3f), 0.1f, 11, JSlot.Gold, 3, 6);
            b.Blob(new Vector3(0f, 1.05f, -0.15f), new Vector3(0.12f, 0.32f, 0.26f), 0.1f, 12, JSlot.Gold, 3, 6); // tail up
            b.Pop();
        }

        /// <summary>Walls of a timber-framed storey: plaster panels, dark posts, beams top and bottom.</summary>
        public static void Storey(MeshBuilder b, Vector3 c, float hx, float hz, float height, int wallSlot, int frameSlot,
            float postSpacing, bool frame = true)
        {
            b.Block(c, new Vector3(hx * 2f, height, hz * 2f), wallSlot);
            if (!frame) return;
            b.Block(c + Vector3.up * (height - 0.3f), new Vector3(hx * 2f + 0.1f, 0.3f, hz * 2f + 0.1f), frameSlot);
            b.Block(c, new Vector3(hx * 2f + 0.1f, 0.35f, hz * 2f + 0.1f), frameSlot);
            int nx = Mathf.Max(1, Mathf.RoundToInt(hx * 2f / postSpacing)), nz = Mathf.Max(1, Mathf.RoundToInt(hz * 2f / postSpacing));
            for (int i = 0; i <= nx; i++)
            {
                float x = Mathf.Lerp(-hx, hx, i / (float)nx);
                b.Block(c + new Vector3(x, 0f, hz), new Vector3(0.22f, height, 0.12f), frameSlot);
                b.Block(c + new Vector3(x, 0f, -hz), new Vector3(0.22f, height, 0.12f), frameSlot);
            }
            for (int i = 1; i < nz; i++)
            {
                float z = Mathf.Lerp(-hz, hz, i / (float)nz);
                b.Block(c + new Vector3(hx, 0f, z), new Vector3(0.12f, height, 0.22f), frameSlot);
                b.Block(c + new Vector3(-hx, 0f, z), new Vector3(0.12f, height, 0.22f), frameSlot);
            }
        }

        /// <summary>Row of small dark windows on the four faces of a storey.</summary>
        public static void Windows(MeshBuilder b, Vector3 c, float hx, float hz, float y, float size, float spacing, int slot)
        {
            int nx = Mathf.Max(1, Mathf.FloorToInt(hx * 2f / spacing)), nz = Mathf.Max(1, Mathf.FloorToInt(hz * 2f / spacing));
            for (int i = 0; i < nx; i++)
            {
                float x = -hx + (i + 0.5f) * hx * 2f / nx;
                b.Box(c + new Vector3(x, y, hz + 0.04f), new Vector3(size, size * 0.8f, 0.06f), slot);
                b.Box(c + new Vector3(x, y, -hz - 0.04f), new Vector3(size, size * 0.8f, 0.06f), slot);
            }
            for (int i = 0; i < nz; i++)
            {
                float z = -hz + (i + 0.5f) * hz * 2f / nz;
                b.Box(c + new Vector3(hx + 0.04f, y, z), new Vector3(0.06f, size * 0.8f, size), slot);
                b.Box(c + new Vector3(-hx - 0.04f, y, z), new Vector3(0.06f, size * 0.8f, size), slot);
            }
        }

        /// <summary>Stone podium with a few steps on the +Z side.</summary>
        public static float Podium(MeshBuilder b, float hx, float hz, float height, int slot, int steps = 3)
        {
            b.Block(new Vector3(0f, -1.5f, 0f), new Vector3(hx * 2f, height + 1.5f, hz * 2f), slot);
            float stepHeight = height / (steps + 1);
            for (int i = 0; i < steps; i++)
                b.Block(new Vector3(0f, -0.5f, hz + 0.35f * (steps - i)), new Vector3(3.2f, 0.5f + stepHeight * (i + 1), 0.7f), slot);
            return height;
        }

        /// <summary>Raised wooden floor on short posts with a veranda (engawa) and a low railing.</summary>
        public static void Veranda(MeshBuilder b, Vector3 c, float hx, float hz, float floorY, float width, bool railing, int slot)
        {
            b.Block(c + Vector3.up * (floorY - 0.18f), new Vector3((hx + width) * 2f, 0.18f, (hz + width) * 2f), slot);
            if (!railing) return;
            float rx = hx + width - 0.1f, rz = hz + width - 0.1f;
            b.Box(c + new Vector3(0f, floorY + 0.75f, rz), new Vector3(rx * 2f, 0.08f, 0.08f), slot);
            b.Box(c + new Vector3(0f, floorY + 0.75f, -rz), new Vector3(rx * 2f, 0.08f, 0.08f), slot);
            b.Box(c + new Vector3(rx, floorY + 0.75f, 0f), new Vector3(0.08f, 0.08f, rz * 2f), slot);
            b.Box(c + new Vector3(-rx, floorY + 0.75f, 0f), new Vector3(0.08f, 0.08f, rz * 2f), slot);
            for (float x = -rx; x <= rx + 0.01f; x += 1.8f)
            {
                b.Block(c + new Vector3(x, floorY, rz), new Vector3(0.1f, 0.8f, 0.1f), slot);
                b.Block(c + new Vector3(x, floorY, -rz), new Vector3(0.1f, 0.8f, 0.1f), slot);
            }
        }

        // ------------------------------------------------------------------ Shinto

        /// <summary>Torii gate across the Z axis (you walk through it along Z). Black top lintel, painted body.</summary>
        public static void Torii(MeshBuilder b, float height, float span, int bodySlot, bool auxiliaryLegs = false, float thickness = 1f)
        {
            float r = 0.022f * height * thickness + 0.05f;
            float lean = 0.025f * span; // pillars lean slightly inwards
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span * 0.5f;
                b.Push(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, 0f, s * Mathf.Atan2(lean, height) * Mathf.Rad2Deg));
                b.Cylinder(new Vector3(0f, -0.8f, 0f), r * 1.35f, r * 1.3f, 1.25f, 10, JSlot.Black); // base wrap
                b.Cylinder(new Vector3(0f, 0.4f, 0f), r, r * 0.92f, height - 0.4f, 10, bodySlot);
                b.Pop();
                if (!auxiliaryLegs) continue;
                for (int f = -1; f <= 1; f += 2)
                {
                    b.Cylinder(new Vector3(x, -0.5f, f * span * 0.22f), r * 0.6f, r * 0.55f, height * 0.42f, 8, bodySlot);
                    b.Box(new Vector3(x, height * 0.32f, f * span * 0.11f), new Vector3(r * 1.1f, r * 0.9f, span * 0.24f), bodySlot);
                }
            }
            float top = height;
            // Tie beam (nuki) through the pillars, central strut (gakuzuka) and the double top lintel (shimaki + kasagi).
            b.Box(new Vector3(0f, top * 0.78f, 0f), new Vector3(span * 1.22f, r * 1.1f, r * 0.9f), bodySlot);
            b.Box(new Vector3(0f, top * 0.86f, 0f), new Vector3(r * 1.6f, top * 0.12f, r * 0.7f), bodySlot);
            b.Box(new Vector3(0f, top + r * 0.4f, 0f), new Vector3(span * 1.3f, r * 1.1f, r * 1.3f), bodySlot);
            float kasagiY = top + r * 1.35f;
            float half = span * 0.72f;
            // Kasagi: three pieces, the ends sweeping up.
            b.Box(new Vector3(0f, kasagiY, 0f), new Vector3(span * 0.9f, r * 1.2f, r * 1.6f), JSlot.Black);
            for (int s = -1; s <= 1; s += 2)
                b.Box(new Vector3(s * (span * 0.45f + (half - span * 0.45f) * 0.5f), kasagiY + 0.07f * height * 0.25f, 0f),
                    new Vector3(half - span * 0.45f + 0.3f, r * 1.2f, r * 1.6f), Quaternion.Euler(0f, 0f, s * 7f), JSlot.Black);
        }

        /// <summary>Stone lantern (toro): base, post, light box, curved cap and jewel.</summary>
        public static void StoneLantern(MeshBuilder b, Vector3 p, float scale, int slot = JSlot.Stone)
        {
            float s = scale;
            b.Push(p, Quaternion.identity, Vector3.one * s);
            b.Cylinder(new Vector3(0f, -0.2f, 0f), 0.42f, 0.38f, 0.42f, 6, slot);
            b.Cylinder(new Vector3(0f, 0.22f, 0f), 0.16f, 0.13f, 0.9f, 8, slot);
            b.Cylinder(new Vector3(0f, 1.1f, 0f), 0.34f, 0.3f, 0.16f, 6, slot);
            b.Block(new Vector3(0f, 1.26f, 0f), new Vector3(0.44f, 0.42f, 0.44f), slot);
            b.Box(new Vector3(0f, 1.47f, 0.225f), new Vector3(0.2f, 0.22f, 0.02f), JSlot.Black);
            b.Box(new Vector3(0f, 1.47f, -0.225f), new Vector3(0.2f, 0.22f, 0.02f), JSlot.Black);
            b.Cylinder(new Vector3(0f, 1.68f, 0f), 0.52f, 0.12f, 0.3f, 6, slot);
            b.Blob(new Vector3(0f, 2.06f, 0f), new Vector3(0.1f, 0.14f, 0.1f), 0f, 3, slot, 3, 6);
            b.Pop();
        }

        /// <summary>Sitting fox (kitsune), messenger of Inari, on a stone pedestal; faces +Z.</summary>
        public static void Kitsune(MeshBuilder b, Vector3 p, float yaw)
        {
            b.Push(p, Quaternion.Euler(0f, yaw, 0f));
            b.Block(new Vector3(0f, -0.4f, 0f), new Vector3(0.9f, 1.4f, 1.1f), JSlot.Stone);
            b.Block(new Vector3(0f, 1f, 0f), new Vector3(1f, 0.12f, 1.2f), JSlot.Stone);
            const float y = 1.12f;
            b.Blob(new Vector3(0f, y + 0.42f, -0.08f), new Vector3(0.28f, 0.45f, 0.32f), 0.05f, 5, JSlot.ClothWhite, 3, 7);
            b.Blob(new Vector3(0f, y + 0.95f, 0.06f), new Vector3(0.17f, 0.17f, 0.19f), 0.05f, 6, JSlot.ClothWhite, 3, 7);
            b.Push(new Vector3(0f, y + 0.92f, 0.2f), Quaternion.Euler(90f, 0f, 0f));
            b.Cylinder(Vector3.zero, 0.08f, 0.02f, 0.2f, 6, JSlot.ClothWhite); // snout
            b.Pop();
            for (int s = -1; s <= 1; s += 2)
                b.Cylinder(new Vector3(s * 0.09f, y + 1.06f, 0.03f), 0.06f, 0.005f, 0.2f, 4, JSlot.ClothWhite); // ears
            b.Push(new Vector3(0.18f, y + 0.25f, -0.32f), Quaternion.Euler(-35f, 0f, 20f));
            b.Blob(new Vector3(0f, 0.32f, 0f), new Vector3(0.12f, 0.38f, 0.12f), 0.05f, 7, JSlot.ClothWhite, 3, 6); // tail
            b.Pop();
            b.Cylinder(new Vector3(0f, y + 0.66f, 0.02f), 0.24f, 0.15f, 0.16f, 8, JSlot.ClothRed); // red bib
            b.Pop();
        }

        /// <summary>Purification fountain (chozuya): stone basin under a small roof, with ladles.</summary>
        public static void Chozuya(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.2f, 0f), new Vector3(3.6f, 0.25f, 2.6f), JSlot.Stone);
            b.Block(new Vector3(0f, 0f, 0f), new Vector3(1.9f, 0.8f, 0.9f), JSlot.Stone);
            b.Box(new Vector3(0f, 0.79f, 0f), new Vector3(1.6f, 0.04f, 0.6f), JSlot.Water);
            for (int i = 0; i < 4; i++)
                b.Box(new Vector3(-0.6f + i * 0.4f, 0.85f, 0.35f), new Vector3(0.05f, 0.04f, 0.5f), JSlot.Wood);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Block(new Vector3(sx * 1.5f, 0f, sz * 1f), new Vector3(0.18f, 2.4f, 0.18f), JSlot.Vermilion);
            Roof(b, new Vector3(0f, 2.4f, 0f), 2.3f, 1.8f, 0.5f, 0f, 1.1f, 1.4f, 0.25f, 0.12f, JSlot.Copper, JSlot.DarkWood, 4, 3);
        }

        /// <summary>Main hall of a shrine (nagare-zukuri): raised floor, the front roof slope sweeping long over the steps.</summary>
        public static void Honden(MeshBuilder b, float scale)
        {
            b.Push(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            const float floor = 1.1f, hx = 3.2f, hz = 2.6f;
            b.Block(new Vector3(0f, -1f, 0f), new Vector3(hx * 2f + 1.6f, 1.2f, hz * 2f + 1.6f), JSlot.Stone);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Block(new Vector3(sx * hx, 0f, sz * hz), new Vector3(0.3f, floor, 0.3f), JSlot.Vermilion);
            Veranda(b, Vector3.zero, hx, hz, floor, 0.7f, true, JSlot.Vermilion);
            Storey(b, new Vector3(0f, floor, 0f), hx, hz, 2.8f, JSlot.Plaster, JSlot.Vermilion, 2.1f);
            b.Box(new Vector3(0f, floor + 1.2f, hz + 0.08f), new Vector3(2.2f, 2.2f, 0.06f), JSlot.Gold); // doors
            for (int i = 0; i < 4; i++)
                b.Block(new Vector3(0f, i * 0.28f, hz + 1.1f + (3 - i) * 0.32f), new Vector3(2.4f, 0.28f, 0.34f), JSlot.Wood);
            // Front slope reaches over the steps: a longer eave on +Z.
            b.Push(new Vector3(0f, floor + 2.8f, 0.9f), Quaternion.identity);
            Roof(b, Vector3.zero, hx + 1f, hz + 2.1f, hx + 1f, 0f, 1.9f, 1.3f, 0f, 0.18f, JSlot.Copper, JSlot.DarkWood, 4, 4, true);
            for (int s = -1; s <= 1; s += 2)
                b.Face(JSlot.Vermilion, new Vector3(0f, 0.6f, 0f), new Vector3(s * (hx + 0.6f), -0.18f, hz + 1.9f),
                    new Vector3(s * (hx + 0.6f), -0.18f, -(hz + 1.9f)), new Vector3(s * (hx + 0.6f), 1.72f, 0f));
            b.Box(new Vector3(0f, 2.05f, 0f), new Vector3((hx + 1f) * 2f, 0.3f, 0.4f), JSlot.Copper);
            for (int i = 0; i < 4; i++) // katsuogi logs lying across the ridge
            {
                b.Push(new Vector3(-2.1f + i * 1.4f, 2.32f, 0f), Quaternion.Euler(90f, 0f, 0f));
                b.Cylinder(new Vector3(0f, -0.5f, 0f), 0.13f, 0.13f, 1f, 6, JSlot.Gold);
                b.Pop();
            }
            b.Pop();
            b.Pop();
        }

        /// <summary>Worship hall (haiden): open front with offering box, bell rope and a thick sacred rope (shimenawa).</summary>
        public static void Haiden(MeshBuilder b)
        {
            const float floor = 0.8f, hx = 5.5f, hz = 3.5f, h = 3.4f;
            b.Block(new Vector3(0f, -1f, 0f), new Vector3(hx * 2f + 2f, 1.3f, hz * 2f + 2f), JSlot.Stone);
            Veranda(b, Vector3.zero, hx, hz, floor, 0.9f, true, JSlot.Vermilion);
            for (int sx = -2; sx <= 2; sx++)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Block(new Vector3(sx * hx * 0.5f, 0f, sz * hz), new Vector3(0.36f, floor + h, 0.36f), JSlot.Vermilion);
            b.Block(new Vector3(0f, floor, -hz + 0.2f), new Vector3(hx * 2f, h, 0.3f), JSlot.Plaster);
            b.Block(new Vector3(-hx + 0.15f, floor, 0f), new Vector3(0.3f, h, hz * 2f), JSlot.Plaster);
            b.Block(new Vector3(hx - 0.15f, floor, 0f), new Vector3(0.3f, h, hz * 2f), JSlot.Plaster);
            b.Block(new Vector3(0f, floor + h - 0.45f, hz), new Vector3(hx * 2f + 0.4f, 0.45f, 0.4f), JSlot.Vermilion);
            // Shimenawa across the front with zigzag paper streamers (shide).
            b.Push(new Vector3(0f, floor + h - 0.8f, hz + 0.35f), Quaternion.Euler(0f, 0f, 90f));
            b.Cylinder(new Vector3(0f, -hx * 0.7f, 0f), 0.22f, 0.22f, hx * 1.4f, 8, JSlot.Straw);
            b.Pop();
            for (int i = -2; i <= 2; i++)
                b.Box(new Vector3(i * 1.6f, floor + h - 1.35f, hz + 0.4f), new Vector3(0.22f, 0.7f, 0.02f), Quaternion.Euler(0f, 0f, 8f), JSlot.Paper);
            b.Block(new Vector3(0f, floor, hz + 0.3f), new Vector3(1.8f, 0.8f, 0.8f), JSlot.DarkWood); // offering box
            b.Box(new Vector3(0f, floor + 0.81f, hz + 0.3f), new Vector3(1.6f, 0.02f, 0.6f), JSlot.Black);
            b.Cylinder(new Vector3(0f, floor + 1.2f, hz + 0.6f), 0.06f, 0.06f, h - 1.6f, 6, JSlot.ClothRed); // bell rope
            b.Blob(new Vector3(0f, floor + h - 0.35f, hz + 0.6f), new Vector3(0.22f, 0.22f, 0.22f), 0f, 9, JSlot.Gold, 3, 8);
            for (int i = 0; i < 4; i++)
                b.Block(new Vector3(0f, -0.3f + i * 0.28f, hz + 2.2f - i * 0.3f), new Vector3(3.4f, 0.28f, 0.32f), JSlot.Stone);
            Irimoya(b, new Vector3(0f, floor + h, 0f), hx + 1.6f, hz + 1.6f, 2.8f, 1.5f, 0.45f, 0.22f, JSlot.Copper, JSlot.DarkWood, JSlot.Vermilion);
        }

        /// <summary>Noh stage: square raised floor, four pillars, a roof, the painted pine on the back wall and the bridgeway.</summary>
        public static void NohStage(MeshBuilder b)
        {
            const float floor = 1f, half = 3f, h = 3.6f;
            b.Block(new Vector3(0f, -0.5f, 0f), new Vector3(half * 2f + 0.4f, floor + 0.5f, half * 2f + 0.4f), JSlot.Wood);
            b.Box(new Vector3(0f, floor - 0.02f, 0f), new Vector3(half * 2f, 0.06f, half * 2f), JSlot.Wood);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Block(new Vector3(sx * half, floor, sz * half), new Vector3(0.28f, h, 0.28f), JSlot.Wood);
            // Back wall (kagami-ita) with the old pine painted on it.
            b.Block(new Vector3(0f, floor, -half - 0.1f), new Vector3(half * 2f + 0.3f, h, 0.15f), JSlot.Wood);
            b.Box(new Vector3(-0.2f, floor + 0.9f, -half + 0.01f), new Vector3(0.25f, 1.8f, 0.02f), JSlot.DarkWood);
            b.color = Color.white;
            b.Blob(new Vector3(-0.3f, floor + 2.2f, -half + 0.03f), new Vector3(1.8f, 0.55f, 0.02f), 0.2f, 31, JSlot.Moss, 3, 7);
            b.Blob(new Vector3(0.6f, floor + 1.6f, -half + 0.04f), new Vector3(1.2f, 0.4f, 0.02f), 0.2f, 32, JSlot.Moss, 3, 7);
            // Bridgeway (hashigakari) to the left, with a railing.
            float length = 9f;
            b.Block(new Vector3(-half - length * 0.5f, -0.5f, -half + 1f), new Vector3(length, floor + 0.45f, 1.9f), JSlot.Wood);
            for (int i = 0; i <= 5; i++)
            {
                float x = -half - i * length / 5f;
                b.Block(new Vector3(x, floor - 0.05f, -half + 1.95f), new Vector3(0.1f, 0.8f, 0.1f), JSlot.Wood);
                b.Block(new Vector3(x, floor - 0.05f, -half + 0.05f), new Vector3(0.1f, 0.8f, 0.1f), JSlot.Wood);
            }
            b.Box(new Vector3(-half - length * 0.5f, floor + 0.7f, -half + 1.95f), new Vector3(length, 0.08f, 0.08f), JSlot.Wood);
            b.Box(new Vector3(-half - length * 0.5f, floor + 0.7f, -half + 0.05f), new Vector3(length, 0.08f, 0.08f), JSlot.Wood);
            GableRoof(b, new Vector3(-half - length * 0.5f, floor + 2.4f, -half + 1f), length * 0.5f, 1.5f, 0.8f, 1.2f, 0.12f, JSlot.Copper, JSlot.DarkWood, JSlot.Wood, 0.05f);
            for (int i = 0; i <= 2; i++)
            {
                float x = -half - 1f - i * 3.5f;
                b.Block(new Vector3(x, floor, -half + 1.95f), new Vector3(0.12f, 1.4f, 0.12f), JSlot.Wood);
                b.Block(new Vector3(x, floor, -half + 0.05f), new Vector3(0.12f, 1.4f, 0.12f), JSlot.Wood);
            }
            Irimoya(b, new Vector3(0f, floor + h, 0f), half + 1.1f, half + 1.1f, 2.4f, 1.4f, 0.4f, 0.18f, JSlot.Copper, JSlot.DarkWood, JSlot.Wood);
        }

        /// <summary>Rack of small wooden prayer plaques (ema).</summary>
        public static void EmaRack(MeshBuilder b)
        {
            b.Block(new Vector3(-1.5f, 0f, 0f), new Vector3(0.12f, 1.8f, 0.12f), JSlot.Wood);
            b.Block(new Vector3(1.5f, 0f, 0f), new Vector3(0.12f, 1.8f, 0.12f), JSlot.Wood);
            for (int row = 0; row < 2; row++)
            {
                float y = 0.9f + row * 0.55f;
                b.Box(new Vector3(0f, y + 0.18f, 0f), new Vector3(3.1f, 0.06f, 0.06f), JSlot.Wood);
                for (int i = 0; i < 10; i++)
                    b.Box(new Vector3(-1.3f + i * 0.29f, y, 0.05f), new Vector3(0.22f, 0.16f, 0.02f), Quaternion.Euler(0f, 0f, (i % 3 - 1) * 4f), JSlot.Wood);
            }
            Roof(b, new Vector3(0f, 1.85f, 0f), 1.8f, 0.45f, 1.8f, 0f, 0.35f, 1f, 0f, 0.06f, JSlot.Copper, JSlot.DarkWood, 2, 2, true);
        }

        /// <summary>Sacred tree (shinboku): old wide tree wrapped with a shimenawa and paper streamers.</summary>
        public static void SacredTree(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            b.color = new Color(0.33f, 0.25f, 0.19f, 0f);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 1.1f, 0.75f, 5f, 9, 0);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + Range(rng, -20f, 20f);
                b.Push(new Vector3(0f, 4f, 0f), Quaternion.Euler(Range(rng, 35f, 55f), a, 0f));
                b.color = new Color(0.33f, 0.25f, 0.19f, 0.1f);
                b.Cylinder(Vector3.zero, 0.45f, 0.22f, 3.5f, 6, 0);
                b.Pop();
            }
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                float g = Range(rng, -0.04f, 0.04f);
                b.color = new Color(0.24f + g, 0.38f + g, 0.2f + g, Range(rng, 0.5f, 0.8f));
                b.Blob(new Vector3(Mathf.Cos(a) * 3.2f, Range(rng, 6.5f, 8.2f), Mathf.Sin(a) * 3.2f), new Vector3(3f, 2f, 3f), 0.22f, seed * 13 + i, 0);
            }
            b.color = new Color(0.27f, 0.41f, 0.22f, 0.7f);
            b.Blob(new Vector3(0f, 9f, 0f), new Vector3(3.6f, 2.2f, 3.6f), 0.2f, seed * 7, 0);
            // Rope ring and streamers, coloured by vertex colour (this mesh uses the vegetation material).
            b.color = new Color(0.86f, 0.78f, 0.55f, 0f);
            b.Cylinder(new Vector3(0f, 1.9f, 0f), 1.02f, 1.02f, 0.28f, 12, 0);
            b.color = new Color(0.97f, 0.97f, 0.95f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                b.Box(new Vector3(Mathf.Cos(a) * 1.04f, 1.55f, Mathf.Sin(a) * 1.04f), new Vector3(0.18f, 0.6f, 0.02f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f), 0);
            }
            b.color = Color.white;
        }

        // ------------------------------------------------------------------ Buddhist temple

        /// <summary>Main hall (hondo): stone podium, raised floor with veranda, big hip-and-gable roof.</summary>
        public static void Hondo(MeshBuilder b)
        {
            const float hx = 10f, hz = 7f, floor = 1.6f, h = 5f;
            Podium(b, hx + 2.5f, hz + 2.5f, 0.6f, JSlot.Stone, 3);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Block(new Vector3(sx * hx, 0.6f, sz * hz), new Vector3(0.45f, floor, 0.45f), JSlot.DarkWood);
            Veranda(b, new Vector3(0f, 0.6f, 0f), hx, hz, floor, 1.4f, true, JSlot.DarkWood);
            float y = 0.6f + floor;
            Storey(b, new Vector3(0f, y, 0f), hx, hz, h, JSlot.Plaster, JSlot.DarkWood, 2.5f);
            for (int i = -2; i <= 2; i++)
                b.Box(new Vector3(i * 3.2f, y + 1.6f, hz + 0.08f), new Vector3(2.4f, 3.2f, 0.06f), JSlot.Wood); // latticed doors
            b.Box(new Vector3(0f, y + 1.5f, hz + 0.12f), new Vector3(1.4f, 2.6f, 0.04f), JSlot.Black);
            for (int i = 0; i < 5; i++)
                b.Block(new Vector3(0f, 0.6f + i * 0.32f - 0.3f, hz + 1.5f + 2.2f - i * 0.4f), new Vector3(4f, 0.32f, 0.42f), JSlot.Wood);
            Irimoya(b, new Vector3(0f, y + h, 0f), hx + 3.4f, hz + 3.4f, 5.6f, 1.8f, 0.8f, 0.35f, JSlot.Tile, JSlot.DarkWood, JSlot.Plaster);
        }

        /// <summary>Five-storey pagoda: square storeys shrinking upwards, deep curved eaves and the bronze spire (sorin).</summary>
        public static void Pagoda(MeshBuilder b, int tiers = 5)
        {
            Podium(b, 5f, 5f, 0.9f, JSlot.Stone, 3);
            float y = 0.9f, half = 3.2f;
            for (int i = 0; i < tiers; i++)
            {
                float h = i == 0 ? 3.4f : 2.5f;
                Storey(b, new Vector3(0f, y, 0f), half, half, h, i == 0 ? JSlot.Vermilion : JSlot.Plaster, JSlot.Vermilion, half);
                if (i == 0)
                    for (int s = 0; s < 4; s++)
                    {
                        b.Push(new Vector3(0f, y, 0f), Quaternion.Euler(0f, s * 90f, 0f));
                        b.Box(new Vector3(0f, 1.3f, half + 0.06f), new Vector3(1.3f, 2.4f, 0.05f), JSlot.Gold);
                        b.Pop();
                    }
                float next = half * 0.86f;
                float eave = half + 2.1f - i * 0.12f;
                Roof(b, new Vector3(0f, y + h, 0f), eave, eave, i == tiers - 1 ? 0f : next, i == tiers - 1 ? 0f : next,
                    i == tiers - 1 ? 2.6f : 1.4f, 1.7f, 0.55f, 0.32f, JSlot.Tile, JSlot.DarkWood, 6, 4);
                y += h + (i == tiers - 1 ? 2.6f : 1.4f) - 0.2f;
                half = next;
            }
            // Spire: base, nine rings, water flames and the jewel.
            float top = y - 0.1f;
            b.Block(new Vector3(0f, top, 0f), new Vector3(0.9f, 0.5f, 0.9f), JSlot.Bronze);
            b.Cylinder(new Vector3(0f, top + 0.5f, 0f), 0.12f, 0.1f, 6.2f, 8, JSlot.Bronze);
            for (int i = 0; i < 9; i++)
                b.Cylinder(new Vector3(0f, top + 1.2f + i * 0.45f, 0f), 0.42f - i * 0.015f, 0.42f - i * 0.015f, 0.1f, 10, JSlot.Bronze);
            b.Blob(new Vector3(0f, top + 6.9f, 0f), new Vector3(0.22f, 0.3f, 0.22f), 0f, 4, JSlot.Gold, 3, 8);
        }

        /// <summary>Bell tower (shoro): splayed legs, roof, big bronze bell and the hanging log striker.</summary>
        public static void BellTower(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.6f, 0f), new Vector3(6f, 1.1f, 6f), JSlot.Stone);
            const float h = 4.4f;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                b.Push(new Vector3(sx * 2.1f, 0.5f, sz * 2.1f), Quaternion.Euler(sz * 4f, 0f, -sx * 4f));
                b.Block(Vector3.zero, new Vector3(0.32f, h, 0.32f), JSlot.DarkWood);
                b.Pop();
            }
            b.Box(new Vector3(0f, 0.5f + h - 0.2f, 0f), new Vector3(4f, 0.35f, 4f), JSlot.DarkWood);
            b.Cylinder(new Vector3(0f, 0.5f + h - 1.6f, 0f), 0.85f, 0.7f, 1.4f, 14, JSlot.Bronze);
            b.Blob(new Vector3(0f, 0.5f + h - 0.2f, 0f), new Vector3(0.72f, 0.3f, 0.72f), 0f, 5, JSlot.Bronze, 3, 10);
            b.Box(new Vector3(0f, 0.5f + h - 0.1f, 0f), new Vector3(0.18f, 0.3f, 0.5f), JSlot.Bronze);
            // Log striker (shumoku) hanging on two ropes.
            b.Push(new Vector3(1.6f, 0.5f + h - 1.2f, 0f), Quaternion.Euler(0f, 0f, 90f));
            b.Cylinder(new Vector3(0f, -0.2f, 0f), 0.16f, 0.16f, 1.8f, 8, JSlot.Wood);
            b.Pop();
            b.Box(new Vector3(1.2f, 0.5f + h - 0.7f, 0f), new Vector3(0.03f, 1f, 0.03f), JSlot.Straw);
            b.Box(new Vector3(2.2f, 0.5f + h - 0.7f, 0f), new Vector3(0.03f, 1f, 0.03f), JSlot.Straw);
            Irimoya(b, new Vector3(0f, 0.5f + h, 0f), 3.4f, 3.4f, 2.3f, 1.6f, 0.45f, 0.22f, JSlot.Tile, JSlot.DarkWood, JSlot.Plaster);
        }

        /// <summary>Temple gate (sanmon) on two rows of pillars; passage along Z.</summary>
        public static void TempleGate(MeshBuilder b)
        {
            const float hx = 5f, hz = 2.2f, h = 4.6f;
            b.Block(new Vector3(0f, -0.6f, 0f), new Vector3(hx * 2f + 1f, 0.8f, hz * 2f + 1f), JSlot.Stone);
            for (int sx = -2; sx <= 2; sx++)
            for (int sz = -1; sz <= 1; sz += 2)
                if (sx != 0) b.Block(new Vector3(sx * hx * 0.5f, 0.2f, sz * hz), new Vector3(0.45f, h, 0.45f), JSlot.Vermilion);
            b.Block(new Vector3(-hx * 0.75f, 0.2f, 0f), new Vector3(hx * 0.5f - 0.4f, h * 0.8f, 0.3f), JSlot.Plaster);
            b.Block(new Vector3(hx * 0.75f, 0.2f, 0f), new Vector3(hx * 0.5f - 0.4f, h * 0.8f, 0.3f), JSlot.Plaster);
            b.Block(new Vector3(0f, h - 0.3f, 0f), new Vector3(hx * 2f + 0.4f, 0.6f, hz * 2f + 0.4f), JSlot.Vermilion);
            Irimoya(b, new Vector3(0f, h + 0.3f, 0f), hx + 1.8f, hz + 1.8f, 2.6f, 1.6f, 0.55f, 0.25f, JSlot.Tile, JSlot.DarkWood, JSlot.Plaster);
        }

        /// <summary>Earthen wall (tsuiji-bei) between two local points: ochre clay, white bands, small tile roof.</summary>
        public static void ClayWall(MeshBuilder b, Vector3 a, Vector3 c, float height, float groundBelow)
        {
            Vector3 d = c - a;
            d.y = 0f;
            float length = d.magnitude;
            if (length < 0.05f) return;
            var rotation = Quaternion.LookRotation(d / length);
            Vector3 mid = (a + c) * 0.5f;
            float bottom = Mathf.Min(a.y, c.y) - groundBelow;
            float top = Mathf.Max(a.y, c.y) + height;
            b.Box(new Vector3(mid.x, (bottom + top) * 0.5f, mid.z), new Vector3(1f, top - bottom, length + 0.05f), rotation, JSlot.Clay);
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(mid.x, top - 0.55f - i * 0.18f, mid.z), new Vector3(1.03f, 0.05f, length + 0.06f), rotation, JSlot.Plaster);
            b.Push(new Vector3(mid.x, top, mid.z), rotation * Quaternion.Euler(0f, 90f, 0f));
            Roof(b, Vector3.zero, length * 0.5f + 0.02f, 0.85f, length * 0.5f + 0.02f, 0f, 0.5f, 1.2f, 0f, 0.1f, JSlot.Tile, JSlot.DarkWood, 2, 2, true);
            b.Box(new Vector3(0f, 0.55f, 0f), new Vector3(length + 0.04f, 0.18f, 0.24f), JSlot.Tile);
            b.Pop();
        }

        /// <summary>Dry landscape garden (karesansui): raked gravel bed, fifteen rocks in five moss-edged groups.</summary>
        public static void ZenGarden(MeshBuilder b, float width, float depth, System.Random rng)
        {
            float hw = width * 0.5f, hd = depth * 0.5f;
            b.Block(new Vector3(0f, -0.4f, 0f), new Vector3(width + 0.6f, 0.52f, depth + 0.6f), JSlot.Stone); // kerb
            b.Block(new Vector3(0f, -0.4f, 0f), new Vector3(width, 0.5f, depth), JSlot.Gravel);
            // Raked lines along the length.
            for (float z = -hd + 0.4f; z < hd - 0.2f; z += 0.4f)
                b.Box(new Vector3(0f, 0.105f, z), new Vector3(width - 0.2f, 0.03f, 0.06f), JSlot.Stone);
            // 5 groups: 5, 2, 3, 2, 3 rocks (15 in all), as in the best known garden of this kind.
            int[] counts = { 5, 2, 3, 2, 3 };
            float[] xs = { -0.36f, -0.12f, 0.06f, 0.24f, 0.4f };
            float[] zs = { 0.1f, -0.15f, 0.2f, -0.05f, 0.12f };
            for (int g = 0; g < counts.Length; g++)
            {
                var c = new Vector3(xs[g] * width, 0.1f, zs[g] * depth);
                // Moss island and raked rings around the group.
                b.Cylinder(c + Vector3.down * 0.02f, 1.2f + counts[g] * 0.25f, 1.1f + counts[g] * 0.25f, 0.06f, 10, JSlot.Moss);
                for (int ring = 1; ring <= 2; ring++)
                    b.RingSector(c, 1.25f + counts[g] * 0.25f + ring * 0.4f, 1.31f + counts[g] * 0.25f + ring * 0.4f, -0.01f, 0.03f, 0f, 360f, 24, JSlot.Stone, false);
                for (int i = 0; i < counts[g]; i++)
                {
                    float a = i * 2.4f + g;
                    float r = i == 0 ? 0f : Range(rng, 0.5f, 0.9f);
                    var p = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r * 0.7f);
                    float size = i == 0 ? Range(rng, 0.7f, 0.95f) : Range(rng, 0.3f, 0.55f);
                    b.Blob(p + Vector3.up * size * 0.25f, new Vector3(size, size * Range(rng, 0.6f, 1.1f), size * 0.8f), 0.25f, g * 10 + i + 3, JSlot.StoneDark, 3, 6);
                }
            }
        }

        // ------------------------------------------------------------------ tea garden

        /// <summary>Tea house (chashitsu): tiny thatched hut with the low crawl-in door (nijiriguchi) on +Z.</summary>
        public static void TeaHouse(MeshBuilder b)
        {
            const float hx = 2.2f, hz = 2f, floor = 0.45f, h = 2.3f;
            b.Block(new Vector3(0f, -0.3f, 0f), new Vector3(hx * 2f + 0.6f, 0.75f, hz * 2f + 0.6f), JSlot.Stone);
            Storey(b, new Vector3(0f, floor, 0f), hx, hz, h, JSlot.Clay, JSlot.Wood, 1.5f);
            b.Box(new Vector3(0.6f, floor + 0.36f, hz + 0.07f), new Vector3(0.68f, 0.7f, 0.05f), JSlot.Wood); // nijiriguchi
            b.Box(new Vector3(-0.9f, floor + 1.4f, hz + 0.07f), new Vector3(0.9f, 0.7f, 0.04f), JSlot.Paper);  // window
            b.Box(new Vector3(hx + 0.07f, floor + 1.3f, 0f), new Vector3(0.04f, 0.8f, 1.2f), JSlot.Paper);
            b.Block(new Vector3(0.6f, -0.1f, hz + 0.6f), new Vector3(0.7f, 0.45f, 0.5f), JSlot.Stone); // stepping stone
            Roof(b, new Vector3(0f, floor + h, 0f), hx + 0.9f, hz + 0.9f, 0.6f, 0f, 2.2f, 1f, 0.05f, 0.45f, JSlot.Thatch, JSlot.Thatch, 4, 3);
            b.Box(new Vector3(0f, floor + h + 2.25f, 0f), new Vector3(1.6f, 0.25f, 0.45f), JSlot.DarkWood);
        }

        /// <summary>Low stone wash basin (tsukubai) with a bamboo spout.</summary>
        public static void Tsukubai(MeshBuilder b)
        {
            b.Blob(new Vector3(0f, 0.2f, 0f), new Vector3(0.55f, 0.35f, 0.55f), 0.1f, 21, JSlot.StoneDark, 3, 7);
            b.Cylinder(new Vector3(0f, 0.5f, 0f), 0.28f, 0.28f, 0.04f, 10, JSlot.Water);
            b.Push(new Vector3(-0.7f, 0f, 0f), Quaternion.identity);
            b.Cylinder(Vector3.zero, 0.05f, 0.05f, 0.9f, 6, JSlot.Bamboo);
            b.Pop();
            b.Push(new Vector3(-0.7f, 0.85f, 0f), Quaternion.Euler(0f, 0f, -70f));
            b.Cylinder(Vector3.zero, 0.04f, 0.04f, 0.5f, 6, JSlot.Bamboo);
            b.Pop();
            for (int i = 0; i < 3; i++)
                b.Blob(new Vector3(Mathf.Cos(i * 2.1f) * 0.9f, 0.05f, Mathf.Sin(i * 2.1f) * 0.9f), new Vector3(0.3f, 0.15f, 0.25f), 0.2f, 22 + i, JSlot.Stone, 2, 6);
        }

        /// <summary>Low bamboo fence between two local points.</summary>
        public static void BambooFence(MeshBuilder b, Vector3 a, Vector3 c, float height)
        {
            Vector3 d = c - a;
            float length = new Vector2(d.x, d.z).magnitude;
            if (length < 0.1f) return;
            int posts = Mathf.Max(1, Mathf.CeilToInt(length / 1.8f));
            for (int i = 0; i <= posts; i++)
                b.Cylinder(Vector3.Lerp(a, c, i / (float)posts) + Vector3.down * 0.3f, 0.05f, 0.05f, height + 0.3f, 6, JSlot.Bamboo);
            var rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z) / length);
            Vector3 mid = (a + c) * 0.5f;
            for (int r = 0; r < 3; r++)
                b.Box(mid + Vector3.up * (0.25f + r * height * 0.32f), new Vector3(0.05f, 0.05f, length), rotation, JSlot.Bamboo);
        }

        /// <summary>Arched bridge (sorihashi) along Z: curved deck, railings with bronze-capped posts. Returns the deck height at the middle.</summary>
        public static void ArchedBridge(MeshBuilder b, float length, float width, float rise, int slot, int deckSlot)
        {
            const int segments = 12;
            float hw = width * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float z0 = -length * 0.5f + i * length / segments, z1 = z0 + length / segments;
                float y0 = rise * (1f - Mathf.Pow(2f * z0 / length, 2f)), y1 = rise * (1f - Mathf.Pow(2f * z1 / length, 2f));
                float zm = (z0 + z1) * 0.5f, ym = (y0 + y1) * 0.5f;
                float angle = Mathf.Atan2(y1 - y0, z1 - z0) * Mathf.Rad2Deg;
                b.Box(new Vector3(0f, ym - 0.2f, zm), new Vector3(width, 0.4f, Vector2.Distance(new Vector2(z0, y0), new Vector2(z1, y1)) + 0.05f), Quaternion.Euler(-angle, 0f, 0f), deckSlot);
                b.Box(new Vector3(0f, ym - 0.75f, zm), new Vector3(width - 0.4f, 0.7f, length / segments), Quaternion.Euler(-angle, 0f, 0f), slot);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(new Vector3(s * (hw - 0.08f), ym + 0.85f, zm), new Vector3(0.12f, 0.12f, length / segments + 0.05f), Quaternion.Euler(-angle, 0f, 0f), slot);
            }
            for (int i = 0; i <= 6; i++)
            {
                float z = -length * 0.5f + i * length / 6f;
                float y = rise * (1f - Mathf.Pow(2f * z / length, 2f));
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Block(new Vector3(s * (hw - 0.08f), y - 0.1f, z), new Vector3(0.18f, 1.15f, 0.18f), slot);
                    if (i == 0 || i == 6 || i == 3)
                        b.Blob(new Vector3(s * (hw - 0.08f), y + 1.15f, z), new Vector3(0.13f, 0.18f, 0.13f), 0f, 3, JSlot.Bronze, 3, 6); // giboshi
                }
                b.Block(new Vector3(-hw + 0.6f, -3f, z), new Vector3(0.3f, y + 2.7f, 0.3f), JSlot.DarkWood); // piers
                b.Block(new Vector3(hw - 0.6f, -3f, z), new Vector3(0.3f, y + 2.7f, 0.3f), JSlot.DarkWood);
            }
        }

        /// <summary>Plain plank bridge along Z on wooden piers, with low rails.</summary>
        public static void PlankBridge(MeshBuilder b, float length, float width, float rails = 0.9f)
        {
            b.Block(new Vector3(0f, -0.3f, 0f), new Vector3(width, 0.3f, length), JSlot.Wood);
            for (float z = -length * 0.5f; z <= length * 0.5f + 0.01f; z += 3f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Block(new Vector3(s * (width * 0.5f - 0.2f), -3.5f, z), new Vector3(0.25f, 3.3f, 0.25f), JSlot.DarkWood);
                    if (rails > 0f) b.Block(new Vector3(s * (width * 0.5f - 0.06f), 0f, z), new Vector3(0.12f, rails, 0.12f), JSlot.Wood);
                }
            }
            if (rails <= 0f) return;
            for (int s = -1; s <= 1; s += 2)
                b.Box(new Vector3(s * (width * 0.5f - 0.06f), rails, 0f), new Vector3(0.1f, 0.1f, length), JSlot.Wood);
        }

        // ------------------------------------------------------------------ castle

        /// <summary>
        /// Main keep (tenshu) on its stone base: five roof tiers over white plastered storeys, triangular dormer gables,
        /// a hip-and-gable top roof with golden shachihoko. Long axis along X. Returns the total height.
        /// </summary>
        public static float Tenshu(MeshBuilder b)
        {
            // Stone base with battered (sloping) faces.
            Battered(b, Vector3.zero, 13.5f, 11.5f, 12.5f, 10.5f, 4.5f, JSlot.StoneDark, 4f);
            float y = 4.5f, hx = 11.8f, hz = 9.8f;
            float[] heights = { 4.6f, 4.2f, 3.8f, 3.6f, 3.6f };
            float[] rises = { 2.2f, 2f, 1.9f, 1.8f, 3.4f };
            for (int i = 0; i < heights.Length; i++)
            {
                bool last = i == heights.Length - 1;
                Storey(b, new Vector3(0f, y, 0f), hx, hz, heights[i], JSlot.Plaster, JSlot.Plaster, 3f, false);
                b.Block(new Vector3(0f, y, 0f), new Vector3(hx * 2f + 0.12f, 0.4f, hz * 2f + 0.12f), JSlot.Plaster);
                // Upper storeys start at the eave below, so their windows sit above that roof.
                Windows(b, new Vector3(0f, y, 0f), hx, hz, i == 0 ? heights[i] * 0.55f : heights[i] - 1.1f, 0.9f, 2.6f, JSlot.Black);
                float nx = hx * 0.8f, nz = hz * 0.78f;
                float ox = hx + 1.7f, oz = hz + 1.7f;
                if (last)
                {
                    Irimoya(b, new Vector3(0f, y + heights[i], 0f), ox, oz, rises[i], 1.6f, 0.7f, 0.3f, JSlot.Tile, JSlot.Plaster, JSlot.Plaster);
                    float ridge = IrimoyaRidgeHalf(ox, oz);
                    for (int s = -1; s <= 1; s += 2)
                        Shachihoko(b, new Vector3(s * ridge, y + heights[i] + rises[i] + 0.35f, 0f), 1.1f, s > 0 ? -90f : 90f);
                    y += heights[i] + rises[i];
                    break;
                }
                Roof(b, new Vector3(0f, y + heights[i], 0f), ox, oz, nx, nz, rises[i], 1.6f, 0.6f, 0.3f, JSlot.Tile, JSlot.Plaster);
                if (i == 0 || i == 2)
                {
                    // Triangular dormer gables (chidori-hafu) on both long sides, standing on the eave line.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Push(new Vector3(0f, y + heights[i] + 0.05f, s * (hz + 0.6f)), Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f));
                        b.Gable(Vector3.zero, 5.2f, 2.6f, 2.2f, JSlot.Tile);
                        b.Gable(new Vector3(0f, 0.1f, 1.32f), 4.5f, 0.06f, 1.9f, JSlot.Plaster);
                        b.Pop();
                    }
                }
                y += heights[i];
                hx = nx;
                hz = nz;
            }
            return y;
        }

        /// <summary>Frustum of stone (castle bases, ishigaki) with slightly concave sides; footprint bottom (bx, bz) to top (tx, tz).</summary>
        public static void Battered(MeshBuilder b, Vector3 baseCenter, float bx, float bz, float tx, float tz, float height, int slot, float buried = 2f)
        {
            const int bands = 3;
            for (int i = 0; i < bands; i++)
            {
                float v0 = i / (float)bands, v1 = (i + 1) / (float)bands;
                // Concave: the face is steeper near the top (the "fan slope" of castle walls).
                float k0 = 1f - Mathf.Pow(1f - v0, 1.8f), k1 = 1f - Mathf.Pow(1f - v1, 1.8f);
                float x0 = Mathf.Lerp(bx, tx, k0), z0 = Mathf.Lerp(bz, tz, k0), x1 = Mathf.Lerp(bx, tx, k1), z1 = Mathf.Lerp(bz, tz, k1);
                float y0 = v0 * height, y1 = v1 * height;
                Vector3 c = baseCenter + Vector3.up * ((y0 + y1) * 0.5f);
                var p = new[]
                {
                    baseCenter + new Vector3(-x0, y0, -z0), baseCenter + new Vector3(x0, y0, -z0), baseCenter + new Vector3(x0, y0, z0), baseCenter + new Vector3(-x0, y0, z0),
                    baseCenter + new Vector3(-x1, y1, -z1), baseCenter + new Vector3(x1, y1, -z1), baseCenter + new Vector3(x1, y1, z1), baseCenter + new Vector3(-x1, y1, z1),
                };
                b.Face(slot, c, p[0], p[1], p[5], p[4]);
                b.Face(slot, c, p[1], p[2], p[6], p[5]);
                b.Face(slot, c, p[2], p[3], p[7], p[6]);
                b.Face(slot, c, p[3], p[0], p[4], p[7]);
                if (i == bands - 1) b.Face(slot, c, p[4], p[5], p[6], p[7]);
            }
            b.Block(baseCenter + Vector3.down * buried, new Vector3(bx * 2f, buried, bz * 2f), slot);
        }

        /// <summary>Two-storey corner turret (yagura).</summary>
        public static void Yagura(MeshBuilder b)
        {
            Storey(b, Vector3.zero, 3.6f, 3.6f, 3.6f, JSlot.Plaster, JSlot.Plaster, 3f, false);
            Windows(b, Vector3.zero, 3.6f, 3.6f, 2.2f, 0.7f, 2.4f, JSlot.Black);
            Roof(b, new Vector3(0f, 3.6f, 0f), 4.8f, 4.8f, 2.7f, 2.7f, 1.3f, 1.6f, 0.4f, 0.25f, JSlot.Tile, JSlot.Plaster, 5, 3);
            Storey(b, new Vector3(0f, 3.6f, 0f), 2.7f, 2.7f, 3.2f, JSlot.Plaster, JSlot.Plaster, 3f, false);
            Windows(b, new Vector3(0f, 3.6f, 0f), 2.7f, 2.7f, 1.9f, 0.6f, 2.4f, JSlot.Black);
            Irimoya(b, new Vector3(0f, 6.8f, 0f), 3.9f, 3.9f, 2f, 1.5f, 0.45f, 0.25f, JSlot.Tile, JSlot.Plaster, JSlot.Plaster);
        }

        /// <summary>Gatehouse (yagura-mon) over a passage along Z: a turret bridging two stone shoulders.</summary>
        public static void CastleGate(MeshBuilder b, float passage)
        {
            float hw = passage * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Block(new Vector3(s * (hw + 2f), -0.5f, 0f), new Vector3(4f, 4.4f, 6f), JSlot.StoneDark);
                b.Block(new Vector3(s * (hw + 0.2f), 0f, 1.5f), new Vector3(0.5f, 4f, 0.5f), JSlot.DarkWood);
                b.Block(new Vector3(s * (hw + 0.2f), 0f, -1.5f), new Vector3(0.5f, 4f, 0.5f), JSlot.DarkWood);
            }
            b.Block(new Vector3(0f, 3.9f, 0f), new Vector3(passage + 8f, 0.6f, 6.4f), JSlot.DarkWood);
            Storey(b, new Vector3(0f, 4.5f, 0f), hw + 4f, 3.2f, 3f, JSlot.Plaster, JSlot.Plaster, 3f, false);
            Windows(b, new Vector3(0f, 4.5f, 0f), hw + 4f, 3.2f, 1.7f, 0.7f, 2.6f, JSlot.Black);
            Irimoya(b, new Vector3(0f, 7.5f, 0f), hw + 5.4f, 4.6f, 2.2f, 1.5f, 0.5f, 0.25f, JSlot.Tile, JSlot.Plaster, JSlot.Plaster);
        }

        /// <summary>Plastered castle wall (dobei) with a tile coping and loopholes, between two local points.</summary>
        public static void CastleWall(MeshBuilder b, Vector3 a, Vector3 c, float height)
        {
            Vector3 d = c - a;
            d.y = 0f;
            float length = d.magnitude;
            if (length < 0.05f) return;
            var rotation = Quaternion.LookRotation(d / length);
            Vector3 mid = (a + c) * 0.5f;
            float bottom = Mathf.Min(a.y, c.y) - 0.5f, top = Mathf.Max(a.y, c.y) + height;
            b.Box(new Vector3(mid.x, (bottom + top) * 0.5f, mid.z), new Vector3(0.7f, top - bottom, length + 0.05f), rotation, JSlot.Plaster);
            int holes = Mathf.FloorToInt(length / 2.2f);
            for (int i = 0; i < holes; i++)
            {
                float along = -length * 0.5f + (i + 0.5f) * length / holes;
                Vector3 p = new Vector3(mid.x, top - 0.9f, mid.z) + rotation * new Vector3(0f, 0f, along);
                b.Box(p, new Vector3(0.74f, 0.32f, 0.32f), rotation * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 45f : 0f), JSlot.Black);
            }
            b.Push(new Vector3(mid.x, top, mid.z), rotation * Quaternion.Euler(0f, 90f, 0f));
            Roof(b, Vector3.zero, length * 0.5f + 0.02f, 0.65f, length * 0.5f + 0.02f, 0f, 0.42f, 1.2f, 0f, 0.1f, JSlot.Tile, JSlot.DarkWood, 2, 2, true);
            b.Pop();
        }

        // ------------------------------------------------------------------ town and village

        /// <summary>Two-storey merchant townhouse (machiya): latticed front, indigo shop curtain (noren), tiled roof.</summary>
        public static void Machiya(MeshBuilder b, System.Random rng, float width, float depth, int clothSlot)
        {
            float hw = width * 0.5f, hd = depth * 0.5f;
            float h1 = 3f, h2 = Range(rng, 2.1f, 2.6f);
            b.Block(new Vector3(0f, -1f, 0f), new Vector3(width, 1.15f, depth), JSlot.Stone);
            Storey(b, new Vector3(0f, 0.15f, 0f), hw, hd, h1, JSlot.Plaster, JSlot.DarkWood, 1.8f);
            // Lattice (koshi) on the front and the shop opening with its curtain.
            for (float x = -hw + 0.3f; x < hw - 1.6f; x += 0.16f)
                b.Box(new Vector3(x, 1.4f, hd + 0.06f), new Vector3(0.05f, 2.2f, 0.05f), JSlot.DarkWood);
            b.Box(new Vector3(hw - 0.9f, 1.2f, hd + 0.05f), new Vector3(1.4f, 2.1f, 0.04f), JSlot.Black);
            b.Box(new Vector3(hw - 0.9f, 2.1f, hd + 0.1f), new Vector3(1.5f, 0.75f, 0.03f), clothSlot);
            // Pent roof over the ground floor (low edge over the street), then the low upper storey and the main roof.
            b.Push(new Vector3(0f, h1 - 0.1f, hd - 0.05f), Quaternion.Euler(0f, 180f, 0f));
            b.Shed(Vector3.zero, width + 0.3f, 1.7f, 0f, 0.55f, 0.12f, JSlot.Tile);
            b.Pop();
            Storey(b, new Vector3(0f, h1 + 0.15f, -0.4f), hw, hd - 0.4f, h2, JSlot.Plaster, JSlot.DarkWood, 2.4f);
            b.Box(new Vector3(0f, h1 + 1f, hd - 0.36f), new Vector3(width * 0.55f, 0.7f, 0.05f), JSlot.DarkWood);
            GableRoof(b, new Vector3(0f, h1 + 0.15f + h2, -0.4f), hw + 0.5f, hd + 0.5f, Range(rng, 1.4f, 1.9f), 1.25f, 0.14f, JSlot.Tile, JSlot.DarkWood, JSlot.Plaster, 0.45f);
            if (rng.NextDouble() < 0.6)
                PaperLantern(b, new Vector3(-hw + 0.7f, h1 - 0.5f, hd + 0.5f), rng.NextDouble() < 0.5 ? JSlot.ClothRed : JSlot.Lantern);
        }

        /// <summary>Cylindrical paper lantern (chochin) hanging from a short bracket.</summary>
        public static void PaperLantern(MeshBuilder b, Vector3 p, int slot)
        {
            b.Box(p + Vector3.up * 0.45f, new Vector3(0.04f, 0.3f, 0.04f), JSlot.DarkWood);
            b.Cylinder(p + Vector3.up * 0.28f, 0.14f, 0.14f, 0.04f, 8, JSlot.Black);
            b.Cylinder(p - Vector3.up * 0.15f, 0.2f, 0.2f, 0.43f, 8, slot);
            b.Cylinder(p - Vector3.up * 0.19f, 0.14f, 0.14f, 0.04f, 8, JSlot.Black);
        }

        /// <summary>Samurai residence: walled compound with a roofed gate on +Z and a house inside.</summary>
        public static void SamuraiHouse(MeshBuilder b, System.Random rng, float width, float depth)
        {
            float hw = width * 0.5f, hd = depth * 0.5f;
            Vector3 g = new Vector3(0f, 0f, hd);
            ClayWall(b, new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd), 2f, 0.6f);
            ClayWall(b, new Vector3(-hw, 0f, -hd), new Vector3(-hw, 0f, hd), 2f, 0.6f);
            ClayWall(b, new Vector3(hw, 0f, -hd), new Vector3(hw, 0f, hd), 2f, 0.6f);
            ClayWall(b, new Vector3(-hw, 0f, hd), new Vector3(-2f, 0f, hd), 2f, 0.6f);
            ClayWall(b, new Vector3(2f, 0f, hd), new Vector3(hw, 0f, hd), 2f, 0.6f);
            for (int s = -1; s <= 1; s += 2) b.Block(g + new Vector3(s * 1.8f, 0f, 0f), new Vector3(0.4f, 3.2f, 0.4f), JSlot.DarkWood);
            b.Box(g + new Vector3(0f, 3f, 0f), new Vector3(4.2f, 0.3f, 0.4f), JSlot.DarkWood);
            b.Push(g + new Vector3(0f, 3.15f, 0f), Quaternion.identity);
            GableRoof(b, Vector3.zero, 2.6f, 1.5f, 0.9f, 1.3f, 0.14f, JSlot.Tile, JSlot.DarkWood, JSlot.DarkWood, 0.3f);
            b.Pop();
            float houseW = width * 0.62f, houseD = depth * 0.45f;
            var hc = new Vector3(Range(rng, -1f, 1f), 0f, -hd * 0.25f);
            b.Block(hc + Vector3.down, new Vector3(houseW + 2f, 1.5f, houseD + 2f), JSlot.Stone);
            Veranda(b, hc, houseW * 0.5f, houseD * 0.5f, 0.6f, 0.8f, false, JSlot.Wood);
            Storey(b, hc + Vector3.up * 0.6f, houseW * 0.5f, houseD * 0.5f, 2.8f, JSlot.Paper, JSlot.DarkWood, 1.2f);
            Irimoya(b, hc + Vector3.up * 3.4f, houseW * 0.5f + 1.3f, houseD * 0.5f + 1.3f, 2.4f, 1.4f, 0.3f, 0.2f, JSlot.Tile, JSlot.DarkWood, JSlot.Plaster);
        }

        /// <summary>Thatched farmhouse (minka): steep, thick straw hip roof over a timber house.</summary>
        public static void Minka(MeshBuilder b, System.Random rng)
        {
            float hx = Range(rng, 4.2f, 5.6f), hz = Range(rng, 3.2f, 4f), h = 2.6f;
            b.Block(new Vector3(0f, -1f, 0f), new Vector3(hx * 2f + 0.8f, 1.2f, hz * 2f + 0.8f), JSlot.Stone);
            Storey(b, new Vector3(0f, 0.2f, 0f), hx, hz, h, JSlot.Clay, JSlot.DarkWood, 1.8f);
            b.Box(new Vector3(-hx * 0.3f, 1.2f, hz + 0.07f), new Vector3(1.6f, 2f, 0.05f), JSlot.Black);
            b.Box(new Vector3(hx * 0.35f, 1.5f, hz + 0.07f), new Vector3(2f, 1f, 0.05f), JSlot.Paper);
            Veranda(b, new Vector3(hx * 0.35f, 0.2f, hz + 0.2f), 1.4f, 0.1f, 0.5f, 0.45f, false, JSlot.Wood);
            float rise = Range(rng, 4.8f, 5.8f); // steep, so rain and snow run off the thick straw
            Roof(b, new Vector3(0f, h + 0.2f, 0f), hx + 1.1f, hz + 1.1f, Mathf.Max(0.4f, hx - hz), 0f, rise, 1.05f, 0.05f, 0.55f, JSlot.Thatch, JSlot.Thatch, 4, 3);
            b.Box(new Vector3(0f, h + 0.2f + rise + 0.1f, 0f), new Vector3(2f * Mathf.Max(0.4f, hx - hz) + 1.4f, 0.45f, 0.9f), JSlot.DarkWood);
            for (int i = -1; i <= 1; i++) // crossed ridge pieces
            {
                b.Box(new Vector3(i * 1.2f, h + 0.2f + rise + 0.35f, 0f), new Vector3(0.12f, 0.9f, 0.12f), Quaternion.Euler(30f, 0f, 0f), JSlot.DarkWood);
                b.Box(new Vector3(i * 1.2f, h + 0.2f + rise + 0.35f, 0f), new Vector3(0.12f, 0.9f, 0.12f), Quaternion.Euler(-30f, 0f, 0f), JSlot.DarkWood);
            }
        }

        /// <summary>Storehouse (kura): thick white walls, dark tiled base, tiled roof.</summary>
        public static void Kura(MeshBuilder b)
        {
            const float hx = 2.8f, hz = 2.2f, h = 4.6f;
            b.Block(new Vector3(0f, -1f, 0f), new Vector3(hx * 2f + 0.6f, 1.4f, hz * 2f + 0.6f), JSlot.Stone);
            b.Block(new Vector3(0f, 0.4f, 0f), new Vector3(hx * 2f, h, hz * 2f), JSlot.Plaster);
            b.Block(new Vector3(0f, 0.4f, 0f), new Vector3(hx * 2f + 0.06f, 1.2f, hz * 2f + 0.06f), JSlot.StoneDark);
            b.Box(new Vector3(0f, 1.7f, hz + 0.05f), new Vector3(1.4f, 2.2f, 0.08f), JSlot.Black);
            b.Box(new Vector3(0f, 3.8f, hz + 0.05f), new Vector3(0.7f, 0.6f, 0.08f), JSlot.Black);
            GableRoof(b, new Vector3(0f, h + 0.4f, 0f), hx + 0.7f, hz + 0.7f, 1.5f, 1.2f, 0.2f, JSlot.Tile, JSlot.DarkWood, JSlot.Plaster, 0.65f);
        }

        /// <summary>
        /// Wooden fire lookout tower (hinomi-yagura): four legs leaning in towards the top on stone footings, ties at
        /// four levels and cross braces on every side, a railed ladder up the -Z face, a railed platform and a small
        /// roof over the alarm bell.
        /// </summary>
        public static void FireTower(MeshBuilder b)
        {
            const float h = 9f, foot = 1.7f, top = 0.95f; // height of the platform, half widths at the foot and at the top
            float Half(float y) => Mathf.Lerp(foot, top, y / h);
            Vector3 Corner(int sx, int sz, float y) => new Vector3(sx * Half(y), y, sz * Half(y));

            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                b.Block(Corner(sx, sz, 0f) + Vector3.down * 0.3f, new Vector3(0.6f, 0.5f, 0.6f), JSlot.Stone); // footing
                Beam(b, Corner(sx, sz, -0.2f), Corner(sx, sz, h + 0.05f), 0.24f, JSlot.DarkWood);
            }
            float[] levels = { 0.9f, 3.6f, 6.3f, h - 0.12f };
            for (int i = 0; i < levels.Length; i++)
            {
                float y = levels[i];
                for (int side = 0; side < 4; side++)
                {
                    Face(side, out int ax, out int az, out int cx, out int cz);
                    Beam(b, Corner(ax, az, y), Corner(cx, cz, y), 0.15f, JSlot.DarkWood);
                    if (i == levels.Length - 1) continue;
                    float y2 = levels[i + 1];
                    Beam(b, Corner(ax, az, y), Corner(cx, cz, y2), 0.1f, JSlot.Wood); // X brace in each bay
                    Beam(b, Corner(cx, cz, y), Corner(ax, az, y2), 0.1f, JSlot.Wood);
                }
            }

            // Ladder up the -Z face, standing just off it, its rails rising above the platform as handholds.
            float LadderZ(float y) => -(Half(y) + 0.2f);
            for (int s = -1; s <= 1; s += 2)
                Beam(b, new Vector3(s * 0.32f, -0.1f, LadderZ(0f)), new Vector3(s * 0.32f, h + 1f, LadderZ(h + 1f)), 0.08f, JSlot.Wood);
            for (float y = 0.35f; y < h - 0.1f; y += 0.36f)
                Beam(b, new Vector3(-0.32f, y, LadderZ(y)), new Vector3(0.32f, y, LadderZ(y)), 0.06f, JSlot.Wood);

            // Platform (stopping short of the ladder on -Z), railing with a gap for the ladder, roof posts, roof, bell.
            float edge = top + 0.32f, back = top + 0.1f;
            b.Block(new Vector3(0f, h, (edge - back) * 0.5f), new Vector3(edge * 2f, 0.16f, edge + back), JSlot.Wood);
            float rail = h + 1f;
            var corners = new[] { new Vector3(-edge, 0f, -back), new Vector3(edge, 0f, -back), new Vector3(edge, 0f, edge), new Vector3(-edge, 0f, edge) };
            foreach (var c in corners) Beam(b, c + Vector3.up * h, c + Vector3.up * (h + 2.3f), 0.12f, JSlot.DarkWood);
            Beam(b, corners[1] + Vector3.up * rail, corners[2] + Vector3.up * rail, 0.07f, JSlot.Wood);
            Beam(b, corners[2] + Vector3.up * rail, corners[3] + Vector3.up * rail, 0.07f, JSlot.Wood);
            Beam(b, corners[3] + Vector3.up * rail, corners[0] + Vector3.up * rail, 0.07f, JSlot.Wood);
            Beam(b, corners[0] + Vector3.up * rail, new Vector3(-0.45f, rail, -back), 0.07f, JSlot.Wood);
            Beam(b, corners[1] + Vector3.up * rail, new Vector3(0.45f, rail, -back), 0.07f, JSlot.Wood);
            for (int i = 0; i < 4; i++) // the railing's middle bar
                Beam(b, corners[i] + Vector3.up * (h + 0.55f), corners[(i + 1) % 4] + Vector3.up * (h + 0.55f), 0.05f, JSlot.Wood);
            Roof(b, new Vector3(0f, h + 2.3f, (edge - back) * 0.5f), edge + 0.55f, (edge + back) * 0.5f + 0.55f, 0f, 0f, 0.95f, 1.3f, 0.15f, 0.1f, JSlot.Tile, JSlot.DarkWood, 3, 2);
            float bellZ = (edge - back) * 0.5f;
            Beam(b, new Vector3(-edge, h + 2.15f, bellZ), new Vector3(edge, h + 2.15f, bellZ), 0.1f, JSlot.DarkWood);
            b.Box(new Vector3(0f, h + 1.95f, bellZ), new Vector3(0.03f, 0.3f, 0.03f), JSlot.Black);
            b.Cylinder(new Vector3(0f, h + 1.32f, bellZ), 0.24f, 0.19f, 0.5f, 10, JSlot.Bronze);
            b.Blob(new Vector3(0f, h + 1.82f, bellZ), new Vector3(0.19f, 0.09f, 0.19f), 0f, 4, JSlot.Bronze, 3, 8);
            Beam(b, new Vector3(0.35f, h + 0.9f, bellZ + 0.3f), new Vector3(0.18f, h + 1.4f, bellZ + 0.1f), 0.05f, JSlot.Wood); // striker
        }

        /// <summary>Corners of one face of a square frame: 0 = +Z, 1 = +X, 2 = -Z, 3 = -X (signs of x and z).</summary>
        private static void Face(int side, out int ax, out int az, out int cx, out int cz)
        {
            switch (side)
            {
                case 0: ax = -1; az = 1; cx = 1; cz = 1; break;
                case 1: ax = 1; az = 1; cx = 1; cz = -1; break;
                case 2: ax = 1; az = -1; cx = -1; cz = -1; break;
                default: ax = -1; az = -1; cx = -1; cz = 1; break;
            }
        }

        /// <summary>Square timber of the given thickness from one point to another (any direction).</summary>
        public static void Beam(MeshBuilder b, Vector3 from, Vector3 to, float thickness, int slot)
        {
            Vector3 d = to - from;
            float length = d.magnitude;
            if (length < 1e-4f) return;
            b.Box((from + to) * 0.5f, new Vector3(thickness, length, thickness), Quaternion.FromToRotation(Vector3.up, d / length), slot);
        }

        /// <summary>Street stall (yatai) with a cloth awning and wares.</summary>
        public static void Stall(MeshBuilder b, System.Random rng, int clothSlot)
        {
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Block(new Vector3(sx * 1.2f, 0f, sz * 0.8f), new Vector3(0.1f, 2.2f, 0.1f), JSlot.Wood);
            Roof(b, new Vector3(0f, 2.2f, 0f), 1.5f, 1.1f, 1.5f, 0f, 0.5f, 1f, 0f, 0.05f, clothSlot, clothSlot, 2, 1, true);
            b.Block(new Vector3(0f, 0f, 0.5f), new Vector3(2.4f, 0.85f, 0.6f), JSlot.Wood);
            b.Box(new Vector3(0f, 1.9f, 0.82f), new Vector3(2.4f, 0.35f, 0.02f), clothSlot);
            for (int i = 0; i < 3; i++)
            {
                switch (rng.Next(3))
                {
                    case 0: RiceBag(b, new Vector3(-0.7f + i * 0.7f, 0.85f, 0.5f), 0.55f); break;
                    case 1: b.Cylinder(new Vector3(-0.7f + i * 0.7f, 0.85f, 0.5f), 0.22f, 0.18f, 0.25f, 8, JSlot.Bamboo); break;
                    default: b.Cylinder(new Vector3(-0.7f + i * 0.7f, 0.85f, 0.5f), 0.2f, 0.24f, 0.4f, 8, JSlot.Clay); break;
                }
            }
            RiceBag(b, new Vector3(1.6f, 0f, -0.3f), 0.9f);
        }

        /// <summary>Straw rice bale (tawara), lying along X.</summary>
        public static void RiceBag(MeshBuilder b, Vector3 p, float scale)
        {
            b.Push(p + Vector3.up * (0.22f * scale), Quaternion.Euler(0f, 0f, 90f), Vector3.one * scale);
            b.Cylinder(new Vector3(0f, -0.38f, 0f), 0.2f, 0.24f, 0.38f, 8, JSlot.Straw);
            b.Cylinder(Vector3.zero, 0.24f, 0.2f, 0.38f, 8, JSlot.Straw);
            b.Cylinder(new Vector3(0f, -0.06f, 0f), 0.25f, 0.25f, 0.12f, 8, JSlot.Thatch);
            b.Pop();
        }

        /// <summary>Wooden notice board (kosatsu) under a small roof.</summary>
        public static void NoticeBoard(MeshBuilder b)
        {
            b.Block(new Vector3(-1.6f, 0f, 0f), new Vector3(0.18f, 3f, 0.18f), JSlot.DarkWood);
            b.Block(new Vector3(1.6f, 0f, 0f), new Vector3(0.18f, 3f, 0.18f), JSlot.DarkWood);
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(-0.95f + i * 0.95f, 1.9f, 0.1f), new Vector3(0.85f, 1.1f, 0.05f), JSlot.Wood);
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(-0.95f + i * 0.95f, 1.9f, 0.13f), new Vector3(0.6f, 0.8f, 0.01f), JSlot.Paper);
            Roof(b, new Vector3(0f, 3f, 0f), 2f, 0.7f, 2f, 0f, 0.45f, 1.1f, 0f, 0.08f, JSlot.Tile, JSlot.DarkWood, 2, 2, true);
        }

        /// <summary>Well with a wooden frame, pulley and bucket.</summary>
        public static void Well(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.85f, 0.85f, 1.1f, 10, JSlot.Stone);
            b.Cylinder(new Vector3(0f, 0.79f, 0f), 0.66f, 0.66f, 0.02f, 10, JSlot.Black);
            b.Block(new Vector3(-0.95f, 0f, 0f), new Vector3(0.12f, 2.3f, 0.12f), JSlot.Wood);
            b.Block(new Vector3(0.95f, 0f, 0f), new Vector3(0.12f, 2.3f, 0.12f), JSlot.Wood);
            b.Box(new Vector3(0f, 2.2f, 0f), new Vector3(2.1f, 0.12f, 0.12f), JSlot.Wood);
            b.Cylinder(new Vector3(0.3f, 0.82f, 0f), 0.17f, 0.15f, 0.3f, 8, JSlot.Wood);
        }

        /// <summary>Blacksmith's forge: open shed, stone hearth with chimney, anvil, quench trough and a sword rack.</summary>
        public static void Forge(MeshBuilder b)
        {
            const float hx = 4f, hz = 3f, h = 3f;
            b.Block(new Vector3(0f, -0.5f, 0f), new Vector3(hx * 2f + 0.4f, 0.65f, hz * 2f + 0.4f), JSlot.Stone);
            b.Block(new Vector3(0f, 0.15f, -hz + 0.15f), new Vector3(hx * 2f, h, 0.3f), JSlot.Clay);
            b.Block(new Vector3(-hx + 0.15f, 0.15f, 0f), new Vector3(0.3f, h, hz * 2f), JSlot.Clay);
            for (int s = -1; s <= 1; s += 2) b.Block(new Vector3(hx - 0.15f, 0.15f, s * (hz - 0.15f)), new Vector3(0.25f, h, 0.25f), JSlot.DarkWood);
            b.Block(new Vector3(-hx * 0.5f, 0.15f, hz - 0.15f), new Vector3(0.25f, h, 0.25f), JSlot.DarkWood);
            b.Block(new Vector3(-2.2f, 0.15f, -1.6f), new Vector3(2f, 1.1f, 1.6f), JSlot.StoneDark); // hearth
            b.Box(new Vector3(-2.2f, 1.25f, -1.6f), new Vector3(1.4f, 0.06f, 1f), JSlot.ClothRed);  // embers
            b.Block(new Vector3(-2.2f, 1.25f, -2.3f), new Vector3(0.8f, h + 1.6f, 0.6f), JSlot.StoneDark); // chimney
            b.Block(new Vector3(0.4f, 0.15f, -0.4f), new Vector3(0.5f, 0.55f, 0.5f), JSlot.Wood);    // anvil stump
            b.Block(new Vector3(0.4f, 0.7f, -0.4f), new Vector3(0.7f, 0.22f, 0.32f), JSlot.Black);   // anvil
            b.Block(new Vector3(1.8f, 0.15f, -1.8f), new Vector3(1.4f, 0.5f, 0.6f), JSlot.Wood);     // trough
            b.Box(new Vector3(1.8f, 0.63f, -1.8f), new Vector3(1.2f, 0.02f, 0.45f), JSlot.Water);
            b.Block(new Vector3(-0.6f, 0.15f, -2.5f), new Vector3(1.2f, 0.6f, 0.6f), JSlot.DarkWood); // bellows box
            // Rack with blades on the side wall.
            b.Box(new Vector3(-hx + 0.4f, 1.4f, 0f), new Vector3(0.12f, 0.12f, 3f), JSlot.Wood);
            b.Box(new Vector3(-hx + 0.4f, 1f, 0f), new Vector3(0.12f, 0.12f, 3f), JSlot.Wood);
            for (int i = 0; i < 4; i++)
                b.Box(new Vector3(-hx + 0.48f, 1.2f, -1.1f + i * 0.7f), new Vector3(0.03f, 1.1f, 0.05f), Quaternion.Euler(0f, 0f, 8f), JSlot.Stone);
            GableRoof(b, new Vector3(0f, h + 0.15f, 0f), hx + 0.7f, hz + 0.7f, 1.5f, 1.15f, 0.15f, JSlot.Tile, JSlot.DarkWood, JSlot.Clay, 0.7f);
        }

        /// <summary>Water wheel (mizuguruma) turning in a channel along X; axle along X, wheel in the YZ plane.</summary>
        public static void WaterWheel(MeshBuilder b)
        {
            const float radius = 2.2f;
            b.Push(new Vector3(0f, radius - 0.6f, 0f), Quaternion.identity);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                b.Push(Vector3.zero, Quaternion.Euler(a, 0f, 0f));
                b.Box(new Vector3(0f, radius * 0.5f, 0f), new Vector3(0.12f, radius, 0.1f), JSlot.DarkWood);
                b.Box(new Vector3(0f, radius, 0f), new Vector3(0.9f, 0.08f, 0.5f), JSlot.Wood);
                b.Pop();
            }
            b.Push(Vector3.zero, Quaternion.Euler(0f, 0f, 90f));
            b.RingSector(new Vector3(0f, -0.35f, 0f), radius - 0.12f, radius, 0f, 0.1f, 0f, 360f, 18, JSlot.DarkWood, false);
            b.RingSector(new Vector3(0f, 0.25f, 0f), radius - 0.12f, radius, 0f, 0.1f, 0f, 360f, 18, JSlot.DarkWood, false);
            b.Cylinder(new Vector3(0f, -1.2f, 0f), 0.16f, 0.16f, 2.4f, 8, JSlot.DarkWood);
            b.Pop();
            b.Pop();
            b.Block(new Vector3(-1.1f, -0.6f, 0f), new Vector3(0.4f, radius + 0.2f, 0.4f), JSlot.Stone);
        }

        /// <summary>Scarecrow (kakashi): straw coat, round hat.</summary>
        public static void Scarecrow(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.4f, 0f), new Vector3(0.08f, 2f, 0.08f), JSlot.Wood);
            b.Box(new Vector3(0f, 1.25f, 0f), new Vector3(1.5f, 0.07f, 0.07f), JSlot.Wood);
            b.Cylinder(new Vector3(0f, 0.6f, 0f), 0.42f, 0.2f, 0.75f, 8, JSlot.Straw);
            b.Blob(new Vector3(0f, 1.52f, 0f), new Vector3(0.17f, 0.2f, 0.17f), 0f, 5, JSlot.ClothWhite, 3, 6);
            b.Cylinder(new Vector3(0f, 1.62f, 0f), 0.5f, 0.02f, 0.3f, 10, JSlot.Thatch);
        }

        /// <summary>Rice drying rack (hasa) with sheaves hanging over the rails, along X.</summary>
        public static void RiceRack(MeshBuilder b, float length)
        {
            int posts = Mathf.Max(2, Mathf.CeilToInt(length / 2.5f));
            for (int i = 0; i <= posts; i++)
            {
                float x = -length * 0.5f + i * length / posts;
                b.Block(new Vector3(x, -0.3f, 0.25f), new Vector3(0.1f, 2.3f, 0.1f), JSlot.Wood);
                b.Block(new Vector3(x, -0.3f, -0.25f), new Vector3(0.1f, 2.3f, 0.1f), JSlot.Wood);
            }
            for (int r = 0; r < 2; r++)
            {
                float y = 1f + r * 0.8f;
                b.Box(new Vector3(0f, y, 0f), new Vector3(length + 0.2f, 0.07f, 0.07f), JSlot.Wood);
                for (float x = -length * 0.5f + 0.2f; x < length * 0.5f - 0.1f; x += 0.32f)
                    b.Box(new Vector3(x, y - 0.32f, 0f), new Vector3(0.24f, 0.62f, 0.3f), JSlot.Straw);
            }
        }

        // ------------------------------------------------------------------ coast

        /// <summary>Wooden fishing boat (wasen), bow towards +Z, origin at the waterline.</summary>
        public static void FishingBoat(MeshBuilder b, bool sail, int sailSlot)
        {
            b.Block(new Vector3(0f, -0.35f, -0.4f), new Vector3(1.7f, 0.85f, 6f), JSlot.Wood);
            b.Box(new Vector3(0f, 0.52f, -0.4f), new Vector3(1.85f, 0.08f, 6.1f), JSlot.DarkWood);
            Vector3 c = new Vector3(0f, 0f, 3f);
            Vector3 a0 = new Vector3(-0.85f, -0.35f, 2.6f), a1 = new Vector3(0.85f, -0.35f, 2.6f), a2 = new Vector3(0.85f, 0.5f, 2.6f), a3 = new Vector3(-0.85f, 0.5f, 2.6f);
            Vector3 tipLow = new Vector3(0f, -0.2f, 3.9f), tipHigh = new Vector3(0f, 1.1f, 4.3f);
            b.Face(JSlot.Wood, c, a0, a3, tipHigh, tipLow);
            b.Face(JSlot.Wood, c, a1, a2, tipHigh, tipLow);
            b.Face(JSlot.Wood, c, a3, a2, tipHigh);
            b.Face(JSlot.Wood, c, a0, a1, tipLow);
            b.Block(new Vector3(0f, 0.1f, -3.4f), new Vector3(1.6f, 0.55f, 0.15f), JSlot.DarkWood); // transom
            b.Box(new Vector3(0f, 0.75f, -3.6f), new Vector3(0.12f, 0.12f, 1.2f), Quaternion.Euler(-25f, 0f, 0f), JSlot.Wood); // oar
            for (int i = 0; i < 2; i++) b.Box(new Vector3(0f, 0.35f, -1.5f + i * 2f), new Vector3(1.6f, 0.08f, 0.35f), JSlot.Wood);
            if (!sail) { b.Box(new Vector3(0.3f, 0.6f, 0.5f), new Vector3(0.7f, 0.2f, 0.9f), JSlot.Straw); return; } // nets
            b.Cylinder(new Vector3(0f, 0.4f, 0.6f), 0.07f, 0.05f, 5f, 6, JSlot.DarkWood);
            b.Box(new Vector3(0f, 5f, 0.62f), new Vector3(3f, 0.08f, 0.08f), JSlot.DarkWood);
            b.Box(new Vector3(0f, 3.3f, 0.68f), new Vector3(2.8f, 3.2f, 0.04f), sailSlot);
            for (int i = 1; i < 4; i++) b.Box(new Vector3(-1.4f + i * 0.7f, 3.3f, 0.71f), new Vector3(0.03f, 3.2f, 0.02f), JSlot.DarkWood);
        }

        /// <summary>Wooden pier on posts, running towards +Z.</summary>
        public static void Pier(MeshBuilder b, float length, float width)
        {
            b.Block(new Vector3(0f, -0.25f, length * 0.5f), new Vector3(width, 0.25f, length), JSlot.Wood);
            for (float z = 1f; z <= length; z += 3f)
                for (int s = -1; s <= 1; s += 2)
                    b.Block(new Vector3(s * (width * 0.5f - 0.15f), -5f, z), new Vector3(0.25f, 5.6f, 0.25f), JSlot.DarkWood);
            for (int s = -1; s <= 1; s += 2)
                b.Cylinder(new Vector3(s * (width * 0.5f - 0.15f), 0f, length - 0.4f), 0.14f, 0.12f, 0.8f, 6, JSlot.DarkWood);
        }

        /// <summary>Stone harbour lighthouse (tomyodai): tapered stone shaft with a lantern room and roof.</summary>
        public static void Lighthouse(MeshBuilder b)
        {
            Battered(b, Vector3.zero, 1.6f, 1.6f, 0.9f, 0.9f, 4.5f, JSlot.Stone, 3f);
            b.Block(new Vector3(0f, 4.5f, 0f), new Vector3(1.6f, 0.2f, 1.6f), JSlot.Stone);
            Storey(b, new Vector3(0f, 4.7f, 0f), 0.65f, 0.65f, 1.3f, JSlot.Paper, JSlot.DarkWood, 0.65f);
            Roof(b, new Vector3(0f, 6f, 0f), 1.1f, 1.1f, 0f, 0f, 0.9f, 1.3f, 0.2f, 0.1f, JSlot.Tile, JSlot.DarkWood, 2, 2);
        }

        /// <summary>Rack of drying fishing nets, along X.</summary>
        public static void NetRack(MeshBuilder b)
        {
            for (int i = -1; i <= 1; i++) b.Block(new Vector3(i * 2f, -0.3f, 0f), new Vector3(0.1f, 2.6f, 0.1f), JSlot.Wood);
            b.Box(new Vector3(0f, 2.2f, 0f), new Vector3(4.4f, 0.08f, 0.08f), JSlot.Wood);
            b.Box(new Vector3(0f, 1.4f, 0.02f), new Vector3(4f, 1.6f, 0.03f), Quaternion.Euler(4f, 0f, 0f), JSlot.Straw);
        }

        /// <summary>Small fisherman's house with a board roof weighted down by stones.</summary>
        public static void FishermanHouse(MeshBuilder b, System.Random rng)
        {
            float hx = Range(rng, 2.6f, 3.4f), hz = Range(rng, 2.2f, 2.8f);
            b.Block(new Vector3(0f, -1f, 0f), new Vector3(hx * 2f + 0.4f, 1.15f, hz * 2f + 0.4f), JSlot.Stone);
            Storey(b, new Vector3(0f, 0.15f, 0f), hx, hz, 2.4f, JSlot.Wood, JSlot.DarkWood, 1.6f);
            b.Box(new Vector3(0.4f, 1.2f, hz + 0.06f), new Vector3(1.2f, 1.9f, 0.04f), JSlot.Black);
            GableRoof(b, new Vector3(0f, 2.55f, 0f), hx + 0.5f, hz + 0.5f, 1.1f, 1f, 0.12f, JSlot.DarkWood, JSlot.DarkWood, JSlot.Wood, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float x = Range(rng, -hx, hx), z = Range(rng, 0.4f, hz) * (i % 2 == 0 ? 1f : -1f);
                float y = 2.55f + 1.1f * (1f - Mathf.Abs(z) / (hz + 0.5f)) + 0.05f;
                b.Blob(new Vector3(x, y, z), new Vector3(0.22f, 0.15f, 0.2f), 0.2f, 40 + i, JSlot.Stone, 2, 6);
            }
        }

        // ------------------------------------------------------------------ the storm god's island (boss arena)

        /// <summary>
        /// Octagonal stone stage with the eightfold fence (yaegaki) and a sake vat at each of its eight gates, as in
        /// the myth of Susanoo and the eight-headed serpent. Centre at the origin, floor at y = 0.6.
        /// </summary>
        public static void StormArena(MeshBuilder b, float radius, System.Random rng)
        {
            const float floor = 0.6f;
            b.Cylinder(new Vector3(0f, -2.5f, 0f), radius + 1.4f, radius + 1.2f, 2.6f, 8, JSlot.StoneDark);
            b.Cylinder(new Vector3(0f, 0f, 0f), radius + 0.6f, radius + 0.6f, 0.3f, 8, JSlot.Stone);
            b.Cylinder(new Vector3(0f, 0.3f, 0f), radius, radius, 0.3f, 8, JSlot.Stone);
            // Inlaid rings and the eight rays on the floor.
            b.RingSector(new Vector3(0f, floor - 0.01f, 0f), radius * 0.28f, radius * 0.31f, 0f, 0.03f, 0f, 360f, 32, JSlot.Gold, false);
            b.RingSector(new Vector3(0f, floor - 0.01f, 0f), radius * 0.62f, radius * 0.64f, 0f, 0.03f, 0f, 360f, 40, JSlot.StoneDark, false);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * 45f;
                b.Push(new Vector3(0f, floor + 0.005f, 0f), Quaternion.Euler(0f, -a, 0f));
                b.Box(new Vector3(radius * 0.47f, 0.01f, 0f), new Vector3(radius * 0.32f, 0.03f, 0.12f), JSlot.StoneDark);
                b.Pop();
            }
            // Fence: eight sides of posts and two rails, a gap (gate) at each corner with a vat of sake.
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * 45f * Mathf.Deg2Rad, a1 = (i + 1) * 45f * Mathf.Deg2Rad;
                Vector3 c0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (radius - 0.4f);
                Vector3 c1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * (radius - 0.4f);
                Vector3 from = Vector3.Lerp(c0, c1, 0.18f) + Vector3.up * floor, to = Vector3.Lerp(c0, c1, 0.82f) + Vector3.up * floor;
                int posts = 6;
                for (int k = 0; k <= posts; k++)
                {
                    bool broken = rng.NextDouble() < 0.18;
                    b.Block(Vector3.Lerp(from, to, k / (float)posts), new Vector3(0.18f, broken ? Range(rng, 0.5f, 1.1f) : 1.7f, 0.18f), JSlot.DarkWood);
                }
                Vector3 d = to - from;
                var rotation = Quaternion.LookRotation(d.normalized);
                for (int r = 0; r < 2; r++)
                    b.Box((from + to) * 0.5f + Vector3.up * (0.6f + r * 0.75f), new Vector3(0.1f, 0.12f, d.magnitude), rotation, JSlot.DarkWood);
                // Gate posts at the corner and the vat between them.
                Vector3 gate = c0 + Vector3.up * floor;
                Vector3 side = Vector3.Cross(Vector3.up, c0.normalized);
                for (int s = -1; s <= 1; s += 2)
                    b.Block(gate + side * (s * 1.3f), new Vector3(0.28f, 2.6f, 0.28f), JSlot.DarkWood);
                b.Box(gate + Vector3.up * 2.45f, new Vector3(0.24f, 0.24f, 3.1f), Quaternion.LookRotation(side), JSlot.DarkWood);
                SakeVat(b, gate - c0.normalized * 1.4f, Mathf.Atan2(c0.x, c0.z) * Mathf.Rad2Deg + 180f);
            }
            // Sacred rock (iwakura) at the back (+X) wrapped with a giant rope.
            Vector3 rock = new Vector3(radius * 0.72f, floor, 0f);
            b.Blob(rock + Vector3.up * 1.6f, new Vector3(1.9f, 2.1f, 1.7f), 0.2f, 77, JSlot.StoneDark, 4, 8);
            b.Cylinder(rock + Vector3.up * 1.9f, 1.95f, 1.85f, 0.45f, 12, JSlot.Straw);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.3f;
                b.Box(rock + new Vector3(Mathf.Cos(a) * 1.95f, 1.45f, Mathf.Sin(a) * 1.85f), new Vector3(0.25f, 0.7f, 0.02f),
                    Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 6f), JSlot.Paper);
            }
        }

        /// <summary>Straw-wrapped sake barrel (komodaru) on a low stand, label facing +Z after <paramref name="yaw"/>.</summary>
        public static void SakeVat(MeshBuilder b, Vector3 p, float yaw)
        {
            b.Push(p, Quaternion.Euler(0f, yaw, 0f));
            b.Block(new Vector3(0f, 0f, 0f), new Vector3(1.4f, 0.25f, 1.4f), JSlot.DarkWood);
            b.Cylinder(new Vector3(0f, 0.25f, 0f), 0.58f, 0.62f, 0.55f, 12, JSlot.Straw);
            b.Cylinder(new Vector3(0f, 0.8f, 0f), 0.62f, 0.58f, 0.55f, 12, JSlot.Straw);
            foreach (float y in new[] { 0.35f, 0.8f, 1.25f })
                b.Cylinder(new Vector3(0f, y, 0f), 0.64f, 0.64f, 0.06f, 12, JSlot.ClothBrown);
            b.Cylinder(new Vector3(0f, 1.35f, 0f), 0.56f, 0.56f, 0.04f, 12, JSlot.Wood);
            b.Box(new Vector3(0f, 0.8f, 0.6f), new Vector3(0.5f, 0.6f, 0.04f), Quaternion.Euler(-4f, 0f, 0f), JSlot.ClothRed);
            b.Pop();
        }

        // ------------------------------------------------------------------ small figures and props

        /// <summary>Round arrival platform: stone ring with a painted inner circle (same footprint as the other levels).</summary>
        public static void ArrivalPlatform(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -0.6f, 0f), 4.7f, 4.7f, 0.55f, 16, JSlot.Stone);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 4.1f, 4.1f, 0.52f, 16, JSlot.Gravel);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 1.3f, 1.3f, 0.535f, 16, JSlot.Vermilion);
        }

        /// <summary>Little stone Jizo statue (protector of travellers) with a red bib and cap.</summary>
        public static void Jizo(MeshBuilder b, Vector3 p, float yaw)
        {
            b.Push(p, Quaternion.Euler(0f, yaw, 0f));
            b.Block(new Vector3(0f, -0.2f, 0f), new Vector3(0.6f, 0.35f, 0.5f), JSlot.Stone);
            b.Cylinder(new Vector3(0f, 0.15f, 0f), 0.22f, 0.17f, 0.55f, 8, JSlot.Stone);
            b.Blob(new Vector3(0f, 0.85f, 0f), new Vector3(0.16f, 0.17f, 0.16f), 0f, 3, JSlot.Stone, 3, 7);
            b.Cylinder(new Vector3(0f, 0.55f, 0.02f), 0.25f, 0.17f, 0.2f, 8, JSlot.ClothRed);
            b.Cylinder(new Vector3(0f, 0.97f, 0f), 0.17f, 0.15f, 0.1f, 8, JSlot.ClothRed);
            b.Pop();
        }

        /// <summary>Stone road marker (michishirube) with an inscription panel.</summary>
        public static void Milestone(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.3f, 0f), new Vector3(0.7f, 0.4f, 0.7f), JSlot.Stone);
            b.Block(new Vector3(0f, 0.1f, 0f), new Vector3(0.38f, 1.6f, 0.38f), JSlot.Stone);
            b.Box(new Vector3(0f, 0.95f, 0.2f), new Vector3(0.22f, 1.1f, 0.02f), JSlot.StoneDark);
            b.Cylinder(new Vector3(0f, 1.7f, 0f), 0.27f, 0.05f, 0.25f, 4, JSlot.Stone);
        }

        // ------------------------------------------------------------------ vegetation (vertex colours, slot 0; alpha = wind weight)

        /// <summary>Cherry tree (sakura) in full bloom: dark spreading trunk, clouds of pink blossom.</summary>
        public static void Sakura(MeshBuilder b, int seed) => Sakura(b, seed, Vector3.zero, 1f);

        public static void Sakura(MeshBuilder b, int seed, Vector3 at, float scale)
        {
            var rng = new System.Random(seed);
            b.Push(at, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one * scale);
            b.color = new Color(0.27f, 0.2f, 0.18f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.3f, 0.22f, 1.9f, 7, 0);
            int branches = 3 + rng.Next(2);
            for (int i = 0; i < branches; i++)
            {
                b.Push(new Vector3(0f, 1.5f, 0f), Quaternion.Euler(Range(rng, 30f, 55f), i * 360f / branches + Range(rng, -20f, 20f), 0f));
                b.color = new Color(0.27f, 0.2f, 0.18f, 0.1f);
                b.Cylinder(Vector3.zero, 0.17f, 0.08f, Range(rng, 1.8f, 2.4f), 6, 0);
                b.Pop();
            }
            int blobs = 6 + rng.Next(3);
            for (int i = 0; i < blobs; i++)
            {
                float a = i * Mathf.PI * 2f / blobs + Range(rng, -0.3f, 0.3f);
                float r = Range(rng, 1.2f, 2.3f);
                float pink = Range(rng, -0.06f, 0.06f);
                b.color = new Color(0.96f, 0.6f + pink, 0.72f + pink * 0.6f, Range(rng, 0.55f, 0.85f));
                b.Blob(new Vector3(Mathf.Cos(a) * r, Range(rng, 2.9f, 3.9f), Mathf.Sin(a) * r),
                    new Vector3(Range(rng, 1.2f, 1.6f), Range(rng, 0.8f, 1.05f), Range(rng, 1.2f, 1.6f)), 0.24f, seed * 31 + i, 0);
            }
            b.color = new Color(0.98f, 0.7f, 0.8f, 0.8f);
            b.Blob(new Vector3(0f, 4.2f, 0f), new Vector3(1.6f, 0.95f, 1.6f), 0.2f, seed * 17, 0);
            b.color = Color.white;
            b.Pop();
        }

        /// <summary>Japanese black pine (matsu): leaning trunk with flat, layered cloud pads.</summary>
        public static void Pine(MeshBuilder b, int seed) => Pine(b, seed, Vector3.zero, 1f);

        public static void Pine(MeshBuilder b, int seed, Vector3 at, float scale, float bend = 0f)
        {
            var rng = new System.Random(seed);
            b.Push(at, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one * scale);
            float lean = Range(rng, 6f, 16f) + bend;
            b.color = new Color(0.32f, 0.24f, 0.2f, 0f);
            b.Push(Vector3.zero, Quaternion.Euler(0f, 0f, lean));
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.3f, 0.2f, 3.2f, 7, 0);
            b.Push(new Vector3(0f, 2.8f, 0f), Quaternion.Euler(0f, 0f, lean * 0.8f));
            b.color = new Color(0.32f, 0.24f, 0.2f, 0.05f);
            b.Cylinder(Vector3.zero, 0.2f, 0.12f, 2.4f, 6, 0);
            b.Pop();
            b.Pop();
            int pads = 4 + rng.Next(3);
            for (int i = 0; i < pads; i++)
            {
                float y = 2.6f + i * 0.85f;
                float off = (lean / 30f) * y * 0.9f;
                float a = Range(rng, 0f, Mathf.PI * 2f);
                float r = i == pads - 1 ? 0f : Range(rng, 0.6f, 1.6f);
                float g = Range(rng, -0.03f, 0.03f);
                b.color = new Color(0.18f + g, 0.32f + g, 0.2f + g, Range(rng, 0.35f, 0.6f));
                float w = Range(rng, 1.1f, 1.7f) * (1f - i * 0.08f);
                b.Blob(new Vector3(-off + Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(w, 0.42f, w * 0.85f), 0.18f, seed * 11 + i, 0, 3, 8);
            }
            b.color = Color.white;
            b.Pop();
        }

        /// <summary>Japanese maple (momiji) in autumn red / orange.</summary>
        public static void Maple(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            b.color = new Color(0.3f, 0.22f, 0.18f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.2f, 0.14f, 2f, 6, 0);
            bool orange = rng.NextDouble() < 0.4;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + Range(rng, -0.3f, 0.3f);
                float k = Range(rng, -0.05f, 0.05f);
                b.color = orange ? new Color(0.95f, 0.5f + k, 0.14f, Range(rng, 0.5f, 0.8f)) : new Color(0.82f + k, 0.16f + k, 0.1f, Range(rng, 0.5f, 0.8f));
                b.Blob(new Vector3(Mathf.Cos(a) * 1f, Range(rng, 2.3f, 3f), Mathf.Sin(a) * 1f), new Vector3(1.1f, 0.6f, 1.1f), 0.25f, seed * 13 + i, 0, 3, 7);
            }
            b.color = orange ? new Color(0.97f, 0.58f, 0.18f, 0.8f) : new Color(0.88f, 0.2f, 0.12f, 0.8f);
            b.Blob(new Vector3(0f, 3.2f, 0f), new Vector3(1.2f, 0.7f, 1.2f), 0.2f, seed * 7, 0, 3, 7);
            b.color = Color.white;
        }

        /// <summary>Clump of bamboo culms with joints and leaf tufts.</summary>
        public static void Bamboo(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            int culms = 5 + rng.Next(4);
            for (int i = 0; i < culms; i++)
            {
                var p = new Vector3(Range(rng, -1.1f, 1.1f), -0.3f, Range(rng, -1.1f, 1.1f));
                float h = Range(rng, 8f, 12f), r = Range(rng, 0.06f, 0.1f);
                b.Push(p, Quaternion.Euler(Range(rng, -4f, 4f), 0f, Range(rng, -4f, 4f)));
                float g = Range(rng, -0.04f, 0.04f);
                b.color = new Color(0.47f + g, 0.62f + g, 0.3f, 0.05f);
                b.Cylinder(Vector3.zero, r, r * 0.8f, h, 5, 0);
                b.color = new Color(0.36f + g, 0.5f + g, 0.24f, 0.1f);
                for (float y = 1.2f; y < h; y += Range(rng, 0.9f, 1.3f))
                    b.Cylinder(new Vector3(0f, y, 0f), r * 1.18f, r * 1.18f, 0.05f, 5, 0);
                for (int k = 0; k < 3; k++)
                {
                    b.color = new Color(0.35f + g, 0.55f + g, 0.24f, Range(rng, 0.6f, 0.9f));
                    float y = h * Range(rng, 0.62f, 0.98f);
                    b.Blob(new Vector3(Range(rng, -0.6f, 0.6f), y, Range(rng, -0.6f, 0.6f)), new Vector3(0.9f, 0.45f, 0.9f), 0.35f, seed * 23 + i * 3 + k, 0, 2, 6);
                }
                b.Pop();
            }
            b.color = Color.white;
        }

        /// <summary>Japanese cedar (sugi): tall straight trunk and a dark conical crown.</summary>
        public static void Cedar(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float h = Range(rng, 9f, 13f);
            b.color = new Color(0.36f, 0.25f, 0.19f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.32f, 0.18f, h * 0.45f, 6, 0);
            for (int i = 0; i < 4; i++)
            {
                float y = h * (0.32f + i * 0.17f);
                float w = 2.2f * (1f - i * 0.2f);
                float g = Range(rng, -0.02f, 0.02f);
                b.color = new Color(0.13f + g, 0.26f + g, 0.17f + g, 0.25f + i * 0.08f);
                b.Cylinder(new Vector3(0f, y, 0f), w, w * 0.25f, h * 0.3f, 7, 0);
            }
            b.color = Color.white;
        }

        /// <summary>Azalea bush (tsutsuji), green with pink blossom.</summary>
        public static void Azalea(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            int count = 2 + rng.Next(2);
            for (int i = 0; i < count; i++)
            {
                bool bloom = rng.NextDouble() < 0.55;
                b.color = bloom ? new Color(0.93f, 0.45f + Range(rng, -0.05f, 0.05f), 0.62f, 0.4f) : new Color(0.28f, 0.45f, 0.24f, 0.4f);
                var c = new Vector3(Range(rng, -0.5f, 0.5f), Range(rng, 0.3f, 0.45f), Range(rng, -0.5f, 0.5f));
                b.Blob(c, new Vector3(Range(rng, 0.6f, 0.9f), Range(rng, 0.4f, 0.6f), Range(rng, 0.6f, 0.9f)), 0.25f, seed * 7 + i, 0, 3, 7);
            }
            b.color = Color.white;
        }

        public static void Rock(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float k = Range(rng, -0.04f, 0.04f);
            b.color = new Color(0.5f + k, 0.5f + k, 0.48f + k, 0f);
            b.Blob(new Vector3(0f, 0.25f, 0f), new Vector3(Range(rng, 1.2f, 1.9f), Range(rng, 0.8f, 1.3f), Range(rng, 1.1f, 1.6f)), 0.32f, seed, 0, 3, 6);
            b.color = Color.white;
        }

        /// <summary>
        /// Background volcano in the style of Mount Fuji: a wide concave cone with a snow cap, vertex coloured.
        /// Base radius and height in metres; built at the origin.
        /// </summary>
        public static void SacredMountain(MeshBuilder b, float radius, float height, int seed)
        {
            var rng = new System.Random(seed);
            const int rings = 14, sides = 48;
            var points = new Vector3[rings + 1, sides];
            var snow = new float[sides];
            for (int s = 0; s < sides; s++) snow[s] = Range(rng, 0.6f, 0.72f);
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;              // 0 base .. 1 crater rim
                float rr = radius * Mathf.Lerp(1f, 0.06f, t);
                float y = height * Mathf.Pow(t, 1.9f);  // concave profile: long gentle foot, steep upper cone
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float j = r == rings ? 1f : 1f + Range(rng, -0.03f, 0.03f);
                    points[r, s] = new Vector3(Mathf.Cos(a) * rr * j, y, Mathf.Sin(a) * rr * j);
                }
            }
            var centroid = new Vector3(0f, height * 0.3f, 0f);
            for (int r = 0; r < rings; r++)
            {
                float t0 = r / (float)rings, t1 = (r + 1) / (float)rings;
                for (int s = 0; s < sides; s++)
                {
                    int sn = (s + 1) % sides;
                    float edge = (snow[s] + snow[sn]) * 0.5f;
                    float streak = (s % 3 == 0) ? -0.06f : 0f; // snow runs down the gullies
                    bool white = (t0 + t1) * 0.5f > edge + streak;
                    float k = (t0 + t1) * 0.5f;
                    // Blue-grey slopes (haze does the rest at this distance) under the white cap, as in the prints.
                    b.color = white ? new Color(0.96f, 0.97f, 1f, 0f)
                        : Color.Lerp(new Color(0.16f, 0.24f, 0.32f, 0f), new Color(0.24f, 0.28f, 0.4f, 0f), k * 1.4f);
                    b.Face(0, centroid, points[r, s], points[r, sn], points[r + 1, sn]);
                    b.Face(0, centroid, points[r, s], points[r + 1, sn], points[r + 1, s]);
                }
            }
            b.color = new Color(0.82f, 0.84f, 0.88f, 0f);
            var crater = new Vector3[sides];
            for (int s = 0; s < sides; s++) crater[s] = points[rings, s] + Vector3.down * (height * 0.02f);
            b.Face(0, new Vector3(0f, -height, 0f), crater);
            b.color = Color.white;
        }

        public static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
