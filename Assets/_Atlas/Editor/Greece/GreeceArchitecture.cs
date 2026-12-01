using UnityEngine;

namespace Atlas.EditorTools.Greece
{
    /// <summary>Material slots shared by every generated building mesh (see GreeceSceneBuilder.CreatePalette).</summary>
    internal static class Slot
    {
        public const int Marble = 0, Limestone = 1, Plaster = 2, Roof = 3, Wood = 4, Bronze = 5, Blue = 6, Red = 7, Dark = 8,
            Adobe = 9, ClothWhite = 10, ClothRed = 11, ClothBlue = 12, ClothOchre = 13, Gold = 14, Paving = 15,
            Leaf = 16, Hay = 17, Fieldstone = 18, Ochre = 19, Water = 20,
            // Robes of the talkers the narrative added, and the plain linen of everyone who does not speak.
            ClothPlain = 21, ClothTeal = 22, ClothGreen = 23, ClothPurple = 24, Count = 25;
    }

    /// <summary>
    /// Blockout recipes for Greek buildings, props and vegetation. Every recipe builds in local space:
    /// origin at ground level in the middle of the footprint, front (entrance) towards +Z.
    /// Sizes are game-scale approximations, not survey measurements.
    /// </summary>
    internal static class GreeceArchitecture
    {
        internal struct TempleSpec
        {
            public float width, length;          // top step (stylobate); long axis along Z
            public int columnsFront, columnsSide;  // peristyle counts, corners included
            public bool frontOnly;               // prostyle: one row of columns at the front only
            public bool bothEnds;                // amphiprostyle: a row of columns at the front and at the back
            public float columnHeight, columnRadius;
            public int steps;
            public float stepHeight, stepDepth;
            public bool cella, ionic;
            public int stoneSlot, roofSlot, trimSlot;
        }

        // ================================================================== temples and public buildings

        /// <summary>Doric/Ionic temple. Returns the height of the stylobate (floor) above the ground.</summary>
        public static float Temple(MeshBuilder b, TempleSpec s)
        {
            float stepsWidth = s.steps * s.stepDepth;
            // Foundation buried in the ground so the temple sits well on uneven terrain.
            b.Block(new Vector3(0f, -2f, 0f), new Vector3(s.width + 2f * stepsWidth, 2f, s.length + 2f * stepsWidth), Slot.Limestone);
            for (int i = 0; i < s.steps; i++)
            {
                float inset = (s.steps - 1 - i) * s.stepDepth;
                b.Block(new Vector3(0f, i * s.stepHeight, 0f), new Vector3(s.width + 2f * inset, s.stepHeight, s.length + 2f * inset), s.stoneSlot);
            }

            float floor = s.steps * s.stepHeight;
            float margin = s.columnRadius * 1.7f;
            float hx = s.width * 0.5f - margin, hz = s.length * 0.5f - margin;
            float spacing = s.columnsFront > 1 ? 2f * hx / (s.columnsFront - 1) : 2f;
            bool back = !s.frontOnly || s.bothEnds;
            for (int i = 0; i < s.columnsFront; i++)
            {
                float x = s.columnsFront > 1 ? Mathf.Lerp(-hx, hx, i / (s.columnsFront - 1f)) : 0f;
                Column(b, new Vector3(x, floor, hz), s.columnRadius, s.columnHeight, s.stoneSlot, s.ionic);
                if (back) Column(b, new Vector3(x, floor, -hz), s.columnRadius, s.columnHeight, s.stoneSlot, s.ionic);
            }
            if (!s.frontOnly)
            {
                for (int i = 1; i < s.columnsSide - 1; i++)
                {
                    float z = Mathf.Lerp(-hz, hz, i / (s.columnsSide - 1f));
                    Column(b, new Vector3(hx, floor, z), s.columnRadius, s.columnHeight, s.stoneSlot, s.ionic);
                    Column(b, new Vector3(-hx, floor, z), s.columnRadius, s.columnHeight, s.stoneSlot, s.ionic);
                }
            }

            if (s.cella)
            {
                bool porch = s.frontOnly;
                float cellaWidth = porch ? s.width - 0.3f : 2f * (hx - s.columnRadius * 2.6f);
                float cellaLength = porch ? s.length - 2f * margin - spacing * (s.bothEnds ? 2f : 1f) : 2f * (hz - s.columnRadius * 3.5f);
                float cellaCenter = porch && !s.bothEnds ? -(margin + spacing) * 0.5f + 0.15f : 0f;
                Cella(b, new Vector3(0f, floor, cellaCenter), cellaWidth, cellaLength, s.columnHeight, s.stoneSlot, Mathf.Min(2.4f, cellaWidth * 0.35f));
            }

            float extentX = hx + s.columnRadius * 1.3f;
            float extentZ = hz + s.columnRadius * 1.3f;
            Entablature(b, extentX, extentZ, floor + s.columnHeight, s.columnHeight, s.stoneSlot, s.roofSlot, s.trimSlot,
                spacing * 0.5f, s.columnRadius * 1.1f);
            return floor;
        }

        public static void Column(MeshBuilder b, Vector3 basePoint, float radius, float height, int slot, bool ionic)
        {
            float shaft = height * 0.88f;
            b.Cylinder(basePoint, radius, radius * 0.8f, shaft, 14, slot);
            if (ionic)
            {
                b.Cylinder(basePoint, radius * 1.3f, radius * 1.2f, height * 0.03f, 14, slot);
                b.Box(basePoint + Vector3.up * (shaft + height * 0.04f), new Vector3(radius * 2.9f, height * 0.08f, radius * 1.5f), slot);
                b.Box(basePoint + Vector3.up * (shaft + height * 0.1f), new Vector3(radius * 2.2f, height * 0.04f, radius * 2.2f), slot);
            }
            else
            {
                b.Cylinder(basePoint + Vector3.up * shaft, radius * 0.82f, radius * 1.3f, height * 0.06f, 14, slot);
                b.Box(basePoint + Vector3.up * (shaft + height * 0.09f), new Vector3(radius * 2.7f, height * 0.06f, radius * 2.7f), slot);
            }
        }

        /// <summary>Walled inner room with a door in the +Z wall.</summary>
        public static void Cella(MeshBuilder b, Vector3 floorCenter, float width, float length, float height, int slot, float door)
        {
            const float t = 0.6f;
            Vector3 c = floorCenter;
            b.Block(c + new Vector3(0f, 0f, -length * 0.5f + t * 0.5f), new Vector3(width, height, t), slot);
            b.Block(c + new Vector3(-width * 0.5f + t * 0.5f, 0f, 0f), new Vector3(t, height, length), slot);
            b.Block(c + new Vector3(width * 0.5f - t * 0.5f, 0f, 0f), new Vector3(t, height, length), slot);
            float side = (width - door) * 0.5f;
            b.Block(c + new Vector3(-(door + side) * 0.5f, 0f, length * 0.5f - t * 0.5f), new Vector3(side, height, t), slot);
            b.Block(c + new Vector3((door + side) * 0.5f, 0f, length * 0.5f - t * 0.5f), new Vector3(side, height, t), slot);
            b.Block(c + new Vector3(0f, height * 0.72f, length * 0.5f - t * 0.5f), new Vector3(door, height * 0.28f, t), slot);
            // Bronze doors standing open against the inside of the walls.
            b.Box(c + new Vector3(-door * 0.5f - 0.05f, height * 0.36f, length * 0.5f - t - 0.55f), new Vector3(0.1f, height * 0.7f, door * 0.5f), Slot.Bronze);
            b.Box(c + new Vector3(door * 0.5f + 0.05f, height * 0.36f, length * 0.5f - t - 0.55f), new Vector3(0.1f, height * 0.7f, door * 0.5f), Slot.Bronze);
        }

        /// <summary>Architrave, painted frieze, cornice, pitched roof, pediments and acroteria. The ridge runs along Z.</summary>
        public static void Entablature(MeshBuilder b, float extentX, float extentZ, float y, float columnHeight,
            int stoneSlot, int roofSlot, int trimSlot, float triglyphSpacing, float triglyphWidth)
        {
            float architrave = columnHeight * 0.13f, frieze = columnHeight * 0.13f, cornice = columnHeight * 0.06f;
            float w = extentX * 2f, l = extentZ * 2f;
            b.Block(new Vector3(0f, y, 0f), new Vector3(w, architrave, l), stoneSlot);
            b.Block(new Vector3(0f, y + architrave - 0.08f, 0f), new Vector3(w + 0.06f, 0.1f, l + 0.06f), Slot.Red);
            b.Block(new Vector3(0f, y + architrave, 0f), new Vector3(w - 0.04f, frieze, l - 0.04f), stoneSlot);

            // Triglyphs: painted blocks along the frieze (Greek temples were brightly painted).
            float fy = y + architrave + frieze * 0.5f;
            int countX = Mathf.Max(1, Mathf.RoundToInt(w / triglyphSpacing));
            for (int i = 0; i <= countX; i++)
            {
                float x = Mathf.Lerp(-extentX + triglyphWidth * 0.5f, extentX - triglyphWidth * 0.5f, i / (float)countX);
                b.Box(new Vector3(x, fy, extentZ), new Vector3(triglyphWidth, frieze * 0.92f, 0.1f), trimSlot);
                b.Box(new Vector3(x, fy, -extentZ), new Vector3(triglyphWidth, frieze * 0.92f, 0.1f), trimSlot);
            }
            int countZ = Mathf.Max(1, Mathf.RoundToInt(l / triglyphSpacing));
            for (int i = 0; i <= countZ; i++)
            {
                float z = Mathf.Lerp(-extentZ + triglyphWidth * 0.5f, extentZ - triglyphWidth * 0.5f, i / (float)countZ);
                b.Box(new Vector3(extentX, fy, z), new Vector3(0.1f, frieze * 0.92f, triglyphWidth), trimSlot);
                b.Box(new Vector3(-extentX, fy, z), new Vector3(0.1f, frieze * 0.92f, triglyphWidth), trimSlot);
            }

            float cy = y + architrave + frieze;
            float gw = w + 0.7f, gl = l + 0.7f;
            b.Block(new Vector3(0f, cy, 0f), new Vector3(gw, cornice, gl), stoneSlot);
            float ry = cy + cornice;
            float gh = gw * 0.13f;
            b.Gable(new Vector3(0f, ry, 0f), gw, gl, gh, roofSlot);
            b.Box(new Vector3(0f, ry + gh, 0f), new Vector3(0.22f, 0.16f, gl + 0.05f), roofSlot); // ridge
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (gl * 0.5f + 0.04f);
                b.Gable(new Vector3(0f, ry, z), gw, 0.08f, gh, stoneSlot);                                       // pediment
                b.Gable(new Vector3(0f, ry + gh * 0.12f, side * (gl * 0.5f + 0.1f)), gw * 0.78f, 0.04f, gh * 0.72f, Slot.Blue); // tympanum
                // Acroteria: a palmette at the apex and a block at each corner.
                b.Box(new Vector3(0f, ry + gh + gw * 0.035f, z), new Vector3(gw * 0.05f, gw * 0.07f, 0.12f), Slot.Gold);
                b.Box(new Vector3(gw * 0.47f, ry + gw * 0.025f, z), new Vector3(gw * 0.04f, gw * 0.05f, 0.12f), stoneSlot);
                b.Box(new Vector3(-gw * 0.47f, ry + gw * 0.025f, z), new Vector3(gw * 0.04f, gw * 0.05f, 0.12f), stoneSlot);
            }
        }

        /// <summary>Monumental gateway (Propylaea-like) with its larger north wing on the +X side. Front towards +Z.</summary>
        public static void Gateway(MeshBuilder b)
        {
            var spec = new TempleSpec
            {
                width = 18f, length = 11f, columnsFront = 6, columnsSide = 2, columnHeight = 5.4f, columnRadius = 0.5f,
                steps = 3, stepHeight = 0.22f, stepDepth = 0.5f, stoneSlot = Slot.Marble, roofSlot = Slot.Marble, trimSlot = Slot.Blue,
            };
            float floor = Temple(b, spec);
            // Side walls closing the passage, and the wing.
            b.Block(new Vector3(-8.6f, floor, -1f), new Vector3(0.6f, 5.4f, 7f), Slot.Marble);
            b.Block(new Vector3(8.6f, floor, -1f), new Vector3(0.6f, 5.4f, 7f), Slot.Marble);
            b.Block(new Vector3(12.8f, -1.5f, 2f), new Vector3(6f, 6.5f, 7f), Slot.Marble);
            b.Block(new Vector3(12.8f, 5f, 2f), new Vector3(6.6f, 0.5f, 7.6f), Slot.Marble);
            for (int i = 0; i < 3; i++)
                Column(b, new Vector3(Mathf.Lerp(10.6f, 15f, i / 2f), floor, 5.6f), 0.32f, 4.4f, Slot.Marble, false);
            b.Block(new Vector3(12.8f, floor + 4.4f, 5.6f), new Vector3(6f, 0.5f, 0.9f), Slot.Marble);
        }

        /// <summary>Erechtheion-like temple: Ionic east porch (+Z) and a porch of maiden figures on the +X side.</summary>
        public static void Erechtheion(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -1.5f, 0f), new Vector3(11f, 1.5f, 22f), Slot.Limestone);
            b.Block(new Vector3(0f, 0f, 0f), new Vector3(11f, 0.3f, 22f), Slot.Marble);
            const float floor = 0.3f, columnHeight = 5.4f;
            b.Block(new Vector3(0f, floor, -1.8f), new Vector3(9.4f, columnHeight, 16.4f), Slot.Marble);
            b.Block(new Vector3(0f, floor + 3.2f, 6.45f), new Vector3(2.2f, 1.2f, 0.1f), Slot.Dark); // window above the door
            b.Block(new Vector3(0f, floor, 6.45f), new Vector3(1.8f, 3f, 0.1f), Slot.Dark);         // door
            for (int i = 0; i < 6; i++)
                Column(b, new Vector3(Mathf.Lerp(-4.4f, 4.4f, i / 5f), floor, 9.6f), 0.36f, columnHeight, Slot.Marble, true);
            Entablature(b, 5.1f, 10.6f, floor + columnHeight, columnHeight, Slot.Marble, Slot.Marble, Slot.Blue, 1.8f, 0.4f);

            // Porch of the maidens on a high podium.
            b.Block(new Vector3(6.9f, -1f, -4f), new Vector3(3.8f, 2.6f, 6.4f), Slot.Marble);
            const float podium = 1.6f;
            float[] zs = { -6.6f, -4.9f, -3.1f, -1.4f };
            foreach (float z in zs) Maiden(b, new Vector3(8.1f, podium, z));
            Maiden(b, new Vector3(6.1f, podium, zs[0]));
            Maiden(b, new Vector3(6.1f, podium, zs[3]));
            b.Block(new Vector3(6.9f, podium + 2.6f, -4f), new Vector3(4.2f, 0.55f, 6.8f), Slot.Marble);
        }

        private static void Maiden(MeshBuilder b, Vector3 p)
        {
            b.Cylinder(p, 0.32f, 0.25f, 1.9f, 10, Slot.Marble);
            b.Blob(p + Vector3.up * 2.08f, new Vector3(0.19f, 0.23f, 0.2f), 0f, 3, Slot.Marble, 3, 8);
            b.Cylinder(p + Vector3.up * 2.25f, 0.2f, 0.32f, 0.25f, 10, Slot.Marble);
            b.Box(p + Vector3.up * 2.55f, new Vector3(0.7f, 0.1f, 0.7f), Slot.Marble);
        }

        /// <summary>
        /// Standing goddess in a long peplos with a crested helmet, the spear upright in her raised right hand and the
        /// round shield resting at her left side. About 6 m tall at scale 1 (without the pedestal). Faces +Z.
        /// </summary>
        public static void Goddess(MeshBuilder b, Vector3 basePoint, float scale, int bodySlot, int trimSlot, bool pedestal)
        {
            float s = scale;
            Vector3 p = basePoint;
            if (pedestal)
            {
                b.Block(p, new Vector3(3f, 0.45f, 3f) * s, Slot.Limestone);
                b.Block(p + Vector3.up * (0.45f * s), new Vector3(2.4f, 1.8f, 2.4f) * s, Slot.Marble);
                b.Block(p + Vector3.up * (2.25f * s), new Vector3(2.75f, 0.25f, 2.75f) * s, Slot.Marble);
                p += Vector3.up * (2.5f * s);
            }
            Vector3 At(float x, float y, float z) => p + new Vector3(x, y, z) * s;

            b.Cylinder(p, 0.8f * s, 0.74f * s, 0.12f * s, 16, bodySlot);                  // hem
            b.Cylinder(At(0f, 0.12f, 0f), 0.74f * s, 0.5f * s, 2.4f * s, 16, bodySlot);   // skirt, tapering to the waist
            b.Cylinder(At(0f, 2.35f, 0f), 0.54f * s, 0.62f * s, 0.8f * s, 16, bodySlot);  // overfold of the peplos
            b.Cylinder(At(0f, 3.15f, 0f), 0.5f * s, 0.57f * s, 0.95f * s, 14, bodySlot);  // chest
            b.Box(At(0f, 3.7f, 0.43f), new Vector3(0.8f, 0.62f, 0.12f) * s, trimSlot);    // aegis
            b.Box(At(0f, 4.08f, 0f), new Vector3(1.45f, 0.32f, 0.62f) * s, bodySlot);     // shoulders
            b.Cylinder(At(0f, 4.22f, 0f), 0.17f * s, 0.16f * s, 0.32f * s, 8, bodySlot);  // neck
            b.Blob(At(0f, 4.76f, 0.02f), new Vector3(0.27f, 0.33f, 0.3f) * s, 0f, 7, bodySlot, 3, 8);
            // Helmet pushed back on the head, with a tall crest along the front-back axis.
            b.Blob(At(0f, 4.95f, -0.05f), new Vector3(0.31f, 0.26f, 0.34f) * s, 0f, 9, trimSlot, 3, 8);
            b.Box(At(0f, 5.36f, -0.08f), new Vector3(0.1f, 0.34f, 0.9f) * s, trimSlot);
            // Right arm raised to the spear, left arm down to the shield rim.
            Limb(b, At(0.72f, 4.02f, 0f), At(0.98f, 3.35f, 0.18f), 0.16f * s, bodySlot);
            Limb(b, At(0.98f, 3.35f, 0.18f), At(1f, 4.05f, 0.4f), 0.14f * s, bodySlot);
            Limb(b, At(-0.72f, 4.02f, 0f), At(-0.98f, 3.2f, 0.1f), 0.16f * s, bodySlot);
            Limb(b, At(-0.98f, 3.2f, 0.1f), At(-1.12f, 2.55f, 0.32f), 0.14f * s, bodySlot);
            b.Cylinder(At(1f, 0f, 0.4f), 0.06f * s, 0.055f * s, 7.2f * s, 6, trimSlot);
            b.Cylinder(At(1f, 7.2f, 0.4f), 0.11f * s, 0f, 0.55f * s, 6, trimSlot);
            b.Push(At(-1.28f, 1.4f, 0.28f), Quaternion.Euler(0f, 15f, 90f));
            b.Cylinder(Vector3.zero, 1.08f * s, 1.08f * s, 0.12f * s, 18, trimSlot);
            b.Cylinder(Vector3.up * (0.12f * s), 0.3f * s, 0.2f * s, 0.12f * s, 10, trimSlot);
            b.Pop();
        }

        /// <summary>Square-section limb (arm, leg) between two points.</summary>
        public static void Limb(MeshBuilder b, Vector3 from, Vector3 to, float thickness, int slot)
        {
            Vector3 d = to - from;
            b.Box((from + to) * 0.5f, new Vector3(thickness, d.magnitude + thickness * 0.5f, thickness), Quaternion.FromToRotation(Vector3.up, d), slot);
        }

        /// <summary>Long colonnade along X, open towards +Z, two-pitched roof.</summary>
        public static void Stoa(MeshBuilder b, float length, float depth, float height, int columns)
        {
            b.Block(new Vector3(0f, -1.5f, 0f), new Vector3(length + 1f, 1.5f, depth + 1f), Slot.Limestone);
            b.Block(new Vector3(0f, 0f, 0f), new Vector3(length + 1f, 0.22f, depth + 1f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.22f, 0f), new Vector3(length + 0.4f, 0.22f, depth + 0.4f), Slot.Marble);
            const float y = 0.44f;
            b.Block(new Vector3(0f, y, -depth * 0.5f + 0.3f), new Vector3(length, height, 0.6f), Slot.Plaster);
            b.Block(new Vector3(-length * 0.5f + 0.3f, y, 0f), new Vector3(0.6f, height, depth), Slot.Plaster);
            b.Block(new Vector3(length * 0.5f - 0.3f, y, 0f), new Vector3(0.6f, height, depth), Slot.Plaster);
            // Painted doorways on the back wall, for the shops behind it, and a red band along it.
            int doors = Mathf.Max(3, Mathf.RoundToInt(length / 6.5f));
            for (int i = 0; i < doors; i++)
                b.Box(new Vector3(Mathf.Lerp(-length * 0.4f, length * 0.4f, i / (doors - 1f)), y + 1.2f, -depth * 0.5f + 0.62f), new Vector3(1.3f, 2.4f, 0.06f), Slot.Dark);
            b.Box(new Vector3(0f, y + height * 0.62f, -depth * 0.5f + 0.62f), new Vector3(length - 1.2f, 0.25f, 0.05f), Slot.Red);
            for (int i = 0; i < columns; i++)
                Column(b, new Vector3(Mathf.Lerp(-length * 0.5f + 1.2f, length * 0.5f - 1.2f, i / (columns - 1f)), y, depth * 0.5f - 0.7f), 0.38f, height, Slot.Marble, false);
            int inner = Mathf.Max(2, columns / 2);
            for (int i = 0; i < inner; i++)
                Column(b, new Vector3(Mathf.Lerp(-length * 0.5f + 3f, length * 0.5f - 3f, i / (inner - 1f)), y, 0f), 0.3f, height, Slot.Marble, true);
            b.Block(new Vector3(0f, y + height, 0f), new Vector3(length, 0.7f, depth), Slot.Marble);
            b.Block(new Vector3(0f, y + height + 0.55f, depth * 0.5f), new Vector3(length, 0.12f, 0.12f), Slot.Red);
            b.Push(new Vector3(0f, y + height + 0.7f, 0f), Quaternion.Euler(0f, 90f, 0f));
            TiledGable(b, depth + 0.8f, length + 0.8f, 1.5f);
            b.Pop();
        }

        /// <summary>Round building with a conical roof; the door faces +X.</summary>
        public static void Tholos(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -1.2f, 0f), 9.4f, 9.4f, 1.5f, 28, Slot.Limestone);
            b.RingSector(Vector3.zero, 8f, 8.7f, 0.3f, 5.3f, 14f, 346f, 28, Slot.Plaster);
            b.Block(new Vector3(8.35f, 4.1f, 0f), new Vector3(0.7f, 1.2f, 4.3f), Slot.Plaster); // lintel over the door
            b.RingSector(Vector3.zero, 8.6f, 8.75f, 3.3f, 3.6f, 14f, 346f, 28, Slot.Red);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.5f;
                Column(b, new Vector3(Mathf.Cos(a) * 4.5f, 0.3f, Mathf.Sin(a) * 4.5f), 0.28f, 5f, Slot.Marble, true);
            }
            b.Cylinder(new Vector3(0f, 5.3f, 0f), 9.6f, 0.7f, 2.6f, 28, Slot.Roof);
            b.Cylinder(new Vector3(0f, 7.85f, 0f), 0.7f, 0.25f, 0.6f, 10, Slot.Marble);
        }

        /// <summary>Theater opening towards -Z: orchestra at the origin, rows of seats climbing towards +Z.</summary>
        public static void Theater(MeshBuilder b, float orchestraRadius, float rowStart, float rowDepth, float rowRise, int rows, float arcStart, float arcEnd)
        {
            b.Cylinder(new Vector3(0f, -0.4f, 0f), orchestraRadius, orchestraRadius, 0.48f, 36, Slot.Paving);
            b.Cylinder(new Vector3(0f, 0.08f, 0f), 0.9f, 0.8f, 0.9f, 10, Slot.Marble); // altar of Dionysus in the orchestra
            b.RingSector(Vector3.zero, orchestraRadius, rowStart, -0.6f, 0.15f, arcStart, arcEnd, 40, Slot.Limestone);
            for (int i = 0; i < rows; i++)
            {
                float inner = rowStart + i * rowDepth;
                b.RingSector(Vector3.zero, inner, inner + rowDepth, -1.5f, (i + 1) * rowRise, arcStart, arcEnd, 48, Slot.Limestone);
            }
            // Front-row seats of honour.
            b.RingSector(Vector3.zero, rowStart + 0.1f, rowStart + 0.6f, rowRise, rowRise + 0.45f, arcStart + 8f, arcEnd - 8f, 40, Slot.Marble, false);
            // Aisles as gentle ramps (the rows are too tall to climb directly).
            float run = rows * rowDepth, rise = rows * rowRise;
            float slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float rampLength = Mathf.Sqrt(run * run + rise * rise);
            foreach (float angle in new[] { 20f, 55f, 90f, 125f, 160f })
            {
                var dir = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
                var rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(-slope, 0f, 0f);
                Vector3 center = dir * (rowStart + run * 0.5f) + Vector3.up * (rise * 0.5f + 0.25f);
                b.Box(center, new Vector3(1.2f, 0.3f, rampLength + 0.6f), rotation, Slot.Marble);
            }
            // Stage building (skene) with three doors and a raised stage in front.
            float skeneZ = -orchestraRadius - 4.5f;
            b.Block(new Vector3(0f, -1.5f, skeneZ), new Vector3(26.2f, 2.1f, 4.7f), Slot.Fieldstone);
            b.Block(new Vector3(0f, 0.6f, skeneZ), new Vector3(26f, 4.6f, 4.5f), Slot.Plaster);
            b.Block(new Vector3(0f, 5.2f, skeneZ), new Vector3(26.6f, 0.3f, 5f), Slot.Wood);
            b.Push(new Vector3(0f, 5.5f, skeneZ), Quaternion.Euler(0f, 90f, 0f));
            TiledGable(b, 5.4f, 26.8f, 1.1f);
            b.Pop();
            for (int i = -1; i <= 1; i++)
            {
                b.Box(new Vector3(i * 7f, 1.5f, skeneZ + 2.27f), new Vector3(1.8f, 3f, 0.08f), Slot.Dark);
                b.Box(new Vector3(i * 8f, 1.3f, skeneZ - 2.27f), new Vector3(1.4f, 2.6f, 0.08f), Slot.Wood); // back doors
            }
            b.Box(new Vector3(0f, 3.4f, skeneZ - 2.27f), new Vector3(25f, 0.2f, 0.06f), Slot.Red);
            b.Block(new Vector3(0f, 3.8f, skeneZ + 2.28f), new Vector3(26f, 0.25f, 0.06f), Slot.Red);
            for (int i = 0; i < 8; i++)
                Column(b, new Vector3(Mathf.Lerp(-11.5f, 11.5f, i / 7f), 0f, skeneZ + 3f), 0.22f, 3.6f, Slot.Marble, true);
            b.Block(new Vector3(0f, 3.6f, skeneZ + 3f), new Vector3(24f, 0.35f, 0.8f), Slot.Marble);
        }

        // ================================================================== houses

        /// <summary>
        /// Athenian courtyard house on a street lot of <paramref name="w"/> x <paramref name="d"/> m. Front (street side)
        /// towards +Z: a two-roomed range at the back, a wing on one side, and a walled courtyard with a door to the
        /// street; the roofs slope towards the courtyard. About a third of the houses have an upper floor.
        /// </summary>
        public static void TownHouse(MeshBuilder b, System.Random rng, float w, float d, int wallSlot)
        {
            float hx = w * 0.5f, hz = d * 0.5f;
            bool upper = rng.NextDouble() < 0.33;
            bool wingLeft = rng.NextDouble() < 0.5;
            float h = Range(rng, 3f, 3.5f) * (upper ? 1.75f : 1f);
            float backDepth = d * Range(rng, 0.45f, 0.55f);
            float wingWidth = w * Range(rng, 0.32f, 0.4f);
            float wingH = Range(rng, 2.7f, 3.1f);
            float side = wingLeft ? -1f : 1f;

            // Fieldstone footing under every wall, showing as a stone base (the houses stand on a slope here and there).
            const float plinth = 0.65f;
            b.Block(new Vector3(0f, -1.5f, -hz + backDepth * 0.5f), new Vector3(w + 0.16f, 1.5f + plinth, backDepth + 0.16f), Slot.Fieldstone);
            b.Block(new Vector3(side * (hx - wingWidth * 0.5f), -1.5f, (-hz + backDepth + hz) * 0.5f), new Vector3(wingWidth + 0.16f, 1.5f + plinth, d - backDepth + 0.16f), Slot.Fieldstone);

            // Back range and side wing.
            b.Block(new Vector3(0f, plinth, -hz + backDepth * 0.5f), new Vector3(w, h - plinth, backDepth), wallSlot);
            b.Block(new Vector3(side * (hx - wingWidth * 0.5f), plinth, (-hz + backDepth + hz) * 0.5f), new Vector3(wingWidth, wingH - plinth, d - backDepth), wallSlot);

            // Courtyard walls: along the street, with the house door, and on the open side.
            float yardW = w - wingWidth, yardCenter = -side * (hx - yardW * 0.5f), yardDepth = d - backDepth;
            const float wallH = 2.4f, t = 0.35f;
            float door = 1.2f, doorX = yardCenter + Range(rng, -0.3f, 0.3f) * (yardW - door - 1f);
            float leftEnd = yardCenter - yardW * 0.5f, rightEnd = yardCenter + yardW * 0.5f;
            if (doorX - door * 0.5f - leftEnd > 0.1f)
                b.Block(new Vector3((leftEnd + doorX - door * 0.5f) * 0.5f, 0f, hz - t * 0.5f), new Vector3(doorX - door * 0.5f - leftEnd, wallH, t), wallSlot);
            if (rightEnd - doorX - door * 0.5f > 0.1f)
                b.Block(new Vector3((doorX + door * 0.5f + rightEnd) * 0.5f, 0f, hz - t * 0.5f), new Vector3(rightEnd - doorX - door * 0.5f, wallH, t), wallSlot);
            b.Block(new Vector3(doorX, 2.1f, hz - t * 0.5f), new Vector3(door + 0.2f, wallH - 2.1f + 0.1f, t + 0.06f), Slot.Wood);   // lintel
            b.Box(new Vector3(doorX, 1.05f, hz - t - 0.02f), new Vector3(door - 0.1f, 2.1f, 0.08f), Slot.Wood);                      // door
            b.Block(new Vector3(-side * (hx - t * 0.5f), 0f, -hz + backDepth + yardDepth * 0.5f), new Vector3(t, wallH, yardDepth), wallSlot);
            b.Block(new Vector3(yardCenter, wallH, hz - t * 0.5f), new Vector3(yardW, 0.12f, t + 0.12f), Slot.Roof); // tile coping

            // Pitched roof on the back range (ridge along X), lean-to roof on the wing sloping into the courtyard.
            b.Push(new Vector3(0f, h, -hz + backDepth * 0.5f), Quaternion.Euler(0f, 90f, 0f));
            TiledGable(b, backDepth + 0.7f, w + 0.6f, Range(rng, 0.9f, 1.2f));
            b.Pop();
            // Local -Z (the low edge) turned towards the courtyard.
            b.Push(new Vector3(side * (hx - wingWidth * 0.5f), wingH, (-hz + backDepth + hz) * 0.5f), Quaternion.Euler(0f, side * 90f, 0f));
            b.Shed(Vector3.zero, d - backDepth + 0.1f, wingWidth + 0.7f, -0.05f, 0.55f, 0.16f, Slot.Roof);
            b.Pop();

            // Windows: small and high on the street, larger towards the courtyard; a painted band on the upper floor.
            float wingFront = hz + 0.02f;
            b.Box(new Vector3(side * (hx - wingWidth * 0.5f), wingH * 0.72f, wingFront), new Vector3(0.5f, 0.45f, 0.06f), Slot.Dark);
            float backFront = -hz + backDepth + 0.02f;
            b.Box(new Vector3(yardCenter, 1.05f, backFront), new Vector3(1.1f, 2.1f, 0.06f), Slot.Dark);
            b.Box(new Vector3(yardCenter - yardW * 0.3f, h * (upper ? 0.72f : 0.65f), backFront), new Vector3(0.6f, 0.6f, 0.06f), Slot.Dark);
            if (upper)
            {
                b.Box(new Vector3(0f, h * 0.52f, -hz - 0.02f), new Vector3(w - 0.4f, 0.18f, 0.05f), Slot.Red);
                b.Box(new Vector3(yardCenter + yardW * 0.25f, h * 0.75f, backFront), new Vector3(0.6f, 0.7f, 0.06f), Slot.Dark);
                // Wooden gallery over the courtyard.
                float galleryY = h * 0.52f;
                b.Block(new Vector3(yardCenter, galleryY, backFront + 0.7f), new Vector3(yardW - 0.6f, 0.15f, 1.4f), Slot.Wood);
                b.Block(new Vector3(yardCenter, galleryY + 0.15f, backFront + 1.35f), new Vector3(yardW - 0.6f, 0.9f, 0.08f), Slot.Wood);
                for (int i = 0; i < 3; i++)
                    b.Block(new Vector3(yardCenter + Mathf.Lerp(-yardW * 0.4f, yardW * 0.4f, i / 2f), 0f, backFront + 1.35f), new Vector3(0.16f, galleryY, 0.16f), Slot.Wood);
            }

            // In the courtyard: a household altar or storage jars, and now and then a pergola.
            Vector3 yard = new Vector3(yardCenter, 0f, -hz + backDepth + yardDepth * 0.55f);
            double roll = rng.NextDouble();
            if (roll < 0.35) b.Block(yard, new Vector3(0.6f, 0.8f, 0.6f), Slot.Marble);
            else if (roll < 0.75) { Pithos(b, yard + new Vector3(-0.5f, 0f, 0f), 0.8f); Pithos(b, yard + new Vector3(0.45f, 0f, 0.3f), 0.65f); }
            if (rng.NextDouble() < 0.3 && yardW > 3.2f)
            {
                for (int i = -1; i <= 1; i += 2)
                    b.Block(yard + new Vector3(i * (yardW * 0.5f - 0.6f), 0f, yardDepth * 0.3f), new Vector3(0.14f, 2.3f, 0.14f), Slot.Wood);
                b.Block(yard + new Vector3(0f, 2.3f, yardDepth * 0.05f), new Vector3(yardW - 0.8f, 0.1f, yardDepth * 0.7f), Slot.Leaf);
            }
        }

        /// <summary>
        /// Country house of the Spartan villages and farms: fieldstone footing, mud-brick walls, a tiled roof, a yard
        /// walled with dry stone in front (+Z) with storage jars and a heap of hay.
        /// </summary>
        public static void CountryHouse(MeshBuilder b, System.Random rng)
        {
            float w = Range(rng, 6f, 8.5f), d = Range(rng, 4.8f, 6f), h = Range(rng, 2.6f, 3.1f);
            b.Block(new Vector3(0f, -1.5f, 0f), new Vector3(w + 0.3f, 2.2f, d + 0.3f), Slot.Fieldstone);
            b.Block(new Vector3(0f, 0.7f, 0f), new Vector3(w, h - 0.7f, d), Slot.Adobe);
            b.Box(new Vector3(0f, 0.75f, 0f), new Vector3(w + 0.04f, 0.1f, d + 0.04f), Slot.Plaster);
            b.Push(new Vector3(0f, h, 0f), Quaternion.Euler(0f, 90f, 0f));
            TiledGable(b, d + 0.7f, w + 0.6f, Range(rng, 0.9f, 1.2f));
            b.Pop();
            b.Box(new Vector3(Range(rng, -w * 0.25f, w * 0.25f), 1f, d * 0.5f + 0.02f), new Vector3(1f, 2f, 0.06f), Slot.Wood);
            b.Box(new Vector3(w * 0.32f, h * 0.68f, d * 0.5f + 0.02f), new Vector3(0.45f, 0.4f, 0.06f), Slot.Dark);
            b.Box(new Vector3(-w * 0.5f - 0.02f, h * 0.68f, 0f), new Vector3(0.06f, 0.4f, 0.45f), Slot.Dark);

            float yard = Range(rng, 4f, 6f);
            if (rng.NextDouble() < 0.75)
            {
                // Dry-stone yard wall with a gap for the gate.
                float z1 = d * 0.5f + yard;
                b.Block(new Vector3(-w * 0.5f + 0.25f, 0f, d * 0.5f + yard * 0.5f), new Vector3(0.5f, 1.1f, yard), Slot.Fieldstone);
                b.Block(new Vector3(w * 0.5f - 0.25f, 0f, d * 0.5f + yard * 0.5f), new Vector3(0.5f, 1.1f, yard), Slot.Fieldstone);
                float gap = 1.6f, part = (w - gap) * 0.5f;
                b.Block(new Vector3(-(gap + part) * 0.5f, 0f, z1 - 0.25f), new Vector3(part, 1.1f, 0.5f), Slot.Fieldstone);
                b.Block(new Vector3((gap + part) * 0.5f, 0f, z1 - 0.25f), new Vector3(part, 1.1f, 0.5f), Slot.Fieldstone);
            }
            Pithos(b, new Vector3(-w * 0.5f + 1f, 0f, d * 0.5f + 1f), 0.85f);
            if (rng.NextDouble() < 0.6) Pithos(b, new Vector3(-w * 0.5f + 1.9f, 0f, d * 0.5f + 0.9f), 0.7f);
            if (rng.NextDouble() < 0.6)
            {
                var hay = new Vector3(w * 0.5f - 1.3f, 0f, d * 0.5f + yard * 0.55f);
                b.Cylinder(hay, 0.95f, 0.75f, 0.9f, 10, Slot.Hay);
                b.Cylinder(hay + Vector3.up * 0.9f, 0.75f, 0.05f, 0.9f, 10, Slot.Hay);
            }
            if (rng.NextDouble() < 0.4)
            {
                // Lean-to shelter against a side wall.
                float sx = (rng.NextDouble() < 0.5 ? -1f : 1f) * (w * 0.5f + 1.2f);
                for (int i = -1; i <= 1; i += 2) b.Block(new Vector3(sx + Mathf.Sign(sx) * 1f, 0f, i * 1.3f), new Vector3(0.14f, 1.9f, 0.14f), Slot.Wood);
                b.Push(new Vector3(sx, 1.9f, 0f), Quaternion.Euler(0f, sx > 0f ? -90f : 90f, 0f));
                b.Shed(Vector3.zero, 3.2f, 2.6f, 0f, 0.5f, 0.12f, Slot.Wood);
                b.Pop();
            }
        }

        /// <summary>Pitched roof of terracotta tiles (ridge along Z) with a ridge cap and a row of antefixes on both eaves.</summary>
        public static void TiledGable(MeshBuilder b, float width, float length, float height)
        {
            b.Gable(Vector3.zero, width, length, height, Slot.Roof);
            b.Box(new Vector3(0f, height, 0f), new Vector3(0.24f, 0.18f, length + 0.04f), Slot.Roof);
            int count = Mathf.Max(2, Mathf.RoundToInt(length / 1.3f));
            for (int i = 0; i <= count; i++)
            {
                float z = Mathf.Lerp(-length * 0.5f + 0.15f, length * 0.5f - 0.15f, i / (float)count);
                b.Box(new Vector3(width * 0.5f - 0.02f, 0.08f, z), new Vector3(0.06f, 0.2f, 0.16f), Slot.Roof);
                b.Box(new Vector3(-width * 0.5f + 0.02f, 0.08f, z), new Vector3(0.06f, 0.2f, 0.16f), Slot.Roof);
            }
        }

        /// <summary>Long harbour warehouse (front +Z) with a wide wooden door and amphorae waiting outside.</summary>
        public static void Warehouse(MeshBuilder b, float length)
        {
            const float d = 8f, h = 4.2f;
            b.Block(new Vector3(0f, -1.5f, 0f), new Vector3(length + 0.3f, 2.2f, d + 0.3f), Slot.Fieldstone);
            b.Block(new Vector3(0f, 0.7f, 0f), new Vector3(length, h - 0.7f, d), Slot.Plaster);
            b.Push(new Vector3(0f, h, 0f), Quaternion.Euler(0f, 90f, 0f));
            TiledGable(b, d + 0.8f, length + 0.6f, 1.3f);
            b.Pop();
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -0.25f : 0.25f) * length;
                b.Box(new Vector3(x, 1.4f, d * 0.5f + 0.03f), new Vector3(2.6f, 2.8f, 0.08f), Slot.Wood);
                b.Box(new Vector3(x, 2.95f, d * 0.5f + 0.06f), new Vector3(3f, 0.25f, 0.12f), Slot.Wood);
            }
            for (int i = 0; i < 6; i++) Amphora(b, new Vector3(-length * 0.1f + (i % 3) * 0.55f, 0f, d * 0.5f + 0.9f + (i / 3) * 0.55f), 0.9f);
        }

        // ================================================================== walls and gates

        /// <summary>Square wall tower standing on the ground at the origin: crenellated top, arrow slits, a string course.</summary>
        public static void WallTower(MeshBuilder b, float size, float height, int slot)
        {
            b.Block(new Vector3(0f, -2f, 0f), new Vector3(size, height + 2f, size), slot);
            b.Block(new Vector3(0f, height * 0.62f, 0f), new Vector3(size + 0.25f, 0.25f, size + 0.25f), slot);
            b.Block(new Vector3(0f, height, 0f), new Vector3(size + 0.5f, 0.3f, size + 0.5f), slot);
            float edge = (size + 0.5f) * 0.5f - 0.25f;
            int merlons = Mathf.Max(2, Mathf.RoundToInt(size / 1.6f));
            for (int i = 0; i < merlons; i++)
            {
                float t = Mathf.Lerp(-edge + 0.3f, edge - 0.3f, i / (merlons - 1f));
                b.Block(new Vector3(t, height + 0.3f, edge), new Vector3(0.7f, 0.9f, 0.5f), slot);
                b.Block(new Vector3(t, height + 0.3f, -edge), new Vector3(0.7f, 0.9f, 0.5f), slot);
                b.Block(new Vector3(edge, height + 0.3f, t), new Vector3(0.5f, 0.9f, 0.7f), slot);
                b.Block(new Vector3(-edge, height + 0.3f, t), new Vector3(0.5f, 0.9f, 0.7f), slot);
            }
            for (int s = 0; s < 4; s++)
            {
                var rot = Quaternion.Euler(0f, s * 90f, 0f);
                b.Box(rot * new Vector3(0f, height * 0.8f, size * 0.5f + 0.02f), rot * new Vector3(0.22f, 0.8f, 0.06f), Slot.Dark);
            }
        }

        /// <summary>City gate: two towers flanking a passage <paramref name="passage"/> m wide (road along Z), a lintel
        /// carrying a walkway, and the open wooden gate leaves.</summary>
        public static void Gatehouse(MeshBuilder b, float passage, float wallHeight, int slot)
        {
            const float tower = 6f;
            float tx = passage * 0.5f + tower * 0.5f;
            b.Push(new Vector3(-tx, 0f, 0f), Quaternion.identity); WallTower(b, tower, wallHeight + 3f, slot); b.Pop();
            b.Push(new Vector3(tx, 0f, 0f), Quaternion.identity); WallTower(b, tower, wallHeight + 3f, slot); b.Pop();
            float lintelY = wallHeight + 0.2f;
            b.Block(new Vector3(0f, lintelY - 1.4f, 0f), new Vector3(passage + 0.6f, 1.4f, 3f), slot);
            b.Block(new Vector3(0f, lintelY, 0f), new Vector3(passage + 0.6f, 0.25f, 3.3f), slot);
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(-passage * 0.5f + 0.6f, passage * 0.5f - 0.6f, i / 3f);
                b.Block(new Vector3(x, lintelY + 0.25f, 1.45f), new Vector3(0.9f, 0.9f, 0.45f), slot);
                b.Block(new Vector3(x, lintelY + 0.25f, -1.45f), new Vector3(0.9f, 0.9f, 0.45f), slot);
            }
            // Gate leaves swung open against the passage sides, bronze studs.
            for (int sideSign = -1; sideSign <= 1; sideSign += 2)
            {
                var leaf = new Vector3(sideSign * (passage * 0.5f - 0.15f), (lintelY - 1.4f) * 0.5f, -1.2f + passage * 0.25f);
                b.Box(leaf, new Vector3(0.18f, lintelY - 1.5f, passage * 0.5f - 0.2f), Slot.Wood);
                b.Box(leaf + new Vector3(-sideSign * 0.1f, 0f, 0f), new Vector3(0.04f, 0.18f, passage * 0.5f - 0.4f), Slot.Bronze);
            }
        }

        // ================================================================== props

        public static void MarketStall(MeshBuilder b, int clothSlot)
        {
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Block(new Vector3(sx * 1.25f, 0f, sz * 0.85f), new Vector3(0.12f, 2.3f, 0.12f), Slot.Wood);
            b.Shed(new Vector3(0f, 2.15f, 0f), 2.9f, 2.1f, 0f, 0.35f, 0.06f, clothSlot);
            b.Block(new Vector3(0f, 0f, 0.6f), new Vector3(2.4f, 0.9f, 0.6f), Slot.Wood);
            Amphora(b, new Vector3(-0.7f, 0.9f, 0.6f), 0.5f);
            Amphora(b, new Vector3(0.1f, 0.9f, 0.6f), 0.45f);
            Amphora(b, new Vector3(1.6f, 0f, -0.2f), 0.9f);
            b.Cylinder(new Vector3(0.75f, 0.9f, 0.6f), 0.28f, 0.34f, 0.2f, 8, Slot.Hay); // basket
            b.Blob(new Vector3(0.75f, 1.1f, 0.6f), new Vector3(0.22f, 0.08f, 0.22f), 0.1f, 5, Slot.Leaf, 2, 6);
        }

        public static void Amphora(MeshBuilder b, Vector3 p, float scale)
        {
            float s = scale;
            b.Cylinder(p, 0.07f * s, 0.1f * s, 0.08f * s, 8, Slot.Roof);
            b.Cylinder(p + Vector3.up * (0.08f * s), 0.1f * s, 0.26f * s, 0.35f * s, 8, Slot.Roof);
            b.Cylinder(p + Vector3.up * (0.43f * s), 0.26f * s, 0.12f * s, 0.3f * s, 8, Slot.Dark);
            b.Cylinder(p + Vector3.up * (0.73f * s), 0.09f * s, 0.09f * s, 0.17f * s, 8, Slot.Roof);
            b.Cylinder(p + Vector3.up * (0.9f * s), 0.12f * s, 0.12f * s, 0.04f * s, 8, Slot.Roof);
        }

        /// <summary>Large storage jar, sunk a little into the ground.</summary>
        public static void Pithos(MeshBuilder b, Vector3 p, float scale)
        {
            float s = scale;
            b.Cylinder(p + Vector3.down * (0.1f * s), 0.28f * s, 0.5f * s, 0.55f * s, 10, Slot.Roof);
            b.Cylinder(p + Vector3.up * (0.45f * s), 0.5f * s, 0.32f * s, 0.55f * s, 10, Slot.Roof);
            b.Cylinder(p + Vector3.up * (1f * s), 0.32f * s, 0.36f * s, 0.12f * s, 10, Slot.Roof);
            b.Cylinder(p + Vector3.up * (0.55f * s), 0.505f * s, 0.49f * s, 0.06f * s, 10, Slot.Dark);
        }

        public static void Altar(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.5f, 0f), new Vector3(3.6f, 0.6f, 2.4f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.1f, 0f), new Vector3(3f, 1f, 1.8f), Slot.Marble);
            b.Block(new Vector3(0f, 1.1f, 0f), new Vector3(3.3f, 0.18f, 2.1f), Slot.Marble);
            b.Block(new Vector3(0f, 0.55f, 0.91f), new Vector3(2.6f, 0.2f, 0.02f), Slot.Red);
            b.Block(new Vector3(-1.45f, 1.28f, 0f), new Vector3(0.3f, 0.3f, 2.1f), Slot.Marble);
            b.Block(new Vector3(1.45f, 1.28f, 0f), new Vector3(0.3f, 0.3f, 2.1f), Slot.Marble);
        }

        /// <summary>Boundary pillar with a carved head, common at Greek crossroads.</summary>
        public static void Herm(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.3f, 0f), new Vector3(0.55f, 0.3f, 0.5f), Slot.Limestone);
            b.Block(Vector3.zero, new Vector3(0.42f, 1.35f, 0.36f), Slot.Marble);
            b.Block(new Vector3(0f, 1.1f, 0f), new Vector3(0.7f, 0.12f, 0.2f), Slot.Marble); // stub arms
            b.Blob(new Vector3(0f, 1.57f, 0f), new Vector3(0.2f, 0.24f, 0.22f), 0f, 5, Slot.Marble, 3, 8);
            b.Blob(new Vector3(0f, 1.42f, 0.12f), new Vector3(0.14f, 0.14f, 0.08f), 0.1f, 6, Slot.Marble, 2, 6); // beard
        }

        /// <summary>Speaker's platform with steps on the +Z side.</summary>
        public static void Bema(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.5f, 0f), new Vector3(16f, 0.55f, 13f), Slot.Paving);
            b.Block(new Vector3(0f, 0f, 0f), new Vector3(5f, 0.25f, 4f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.25f, -0.3f), new Vector3(4.2f, 0.25f, 3.4f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.5f, -0.6f), new Vector3(3.4f, 0.25f, 2.8f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.75f, -0.9f), new Vector3(2.6f, 0.25f, 2.2f), Slot.Limestone);
            // Rock-cut retaining wall behind the speaker.
            b.Block(new Vector3(0f, -0.5f, -5.8f), new Vector3(15f, 2.2f, 1.2f), Slot.Fieldstone);
        }

        /// <summary>Fountain house: a Doric porch over a basin fed by three bronze spouts. Front towards +Z.</summary>
        public static void FountainHouse(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.6f, 0f), new Vector3(7f, 0.8f, 5f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.2f, -2f), new Vector3(6.4f, 3.6f, 0.6f), Slot.Marble);
            b.Block(new Vector3(-3f, 0.2f, -0.5f), new Vector3(0.5f, 3.6f, 3.6f), Slot.Marble);
            b.Block(new Vector3(3f, 0.2f, -0.5f), new Vector3(0.5f, 3.6f, 3.6f), Slot.Marble);
            Column(b, new Vector3(-1.3f, 0.2f, 1.1f), 0.3f, 3.4f, Slot.Marble, false);
            Column(b, new Vector3(1.3f, 0.2f, 1.1f), 0.3f, 3.4f, Slot.Marble, false);
            b.Block(new Vector3(0f, 3.6f, -0.45f), new Vector3(6.6f, 0.55f, 3.9f), Slot.Marble);
            b.Box(new Vector3(0f, 3.9f, 1.52f), new Vector3(6.6f, 0.15f, 0.05f), Slot.Red);
            b.Gable(new Vector3(0f, 4.15f, -0.45f), 6.9f, 4.2f, 0.85f, Slot.Roof);
            b.Gable(new Vector3(0f, 4.15f, 1.67f), 6.9f, 0.08f, 0.85f, Slot.Marble);
            b.Block(new Vector3(0f, 0.2f, -0.9f), new Vector3(4.8f, 0.85f, 1.6f), Slot.Paving);
            b.Block(new Vector3(0f, 0.9f, -0.95f), new Vector3(4.4f, 0.12f, 1.25f), Slot.Water);
            for (int i = -1; i <= 1; i++)
            {
                b.Box(new Vector3(i * 1.4f, 2.1f, -1.55f), new Vector3(0.32f, 0.32f, 0.35f), Slot.Bronze);
                b.Box(new Vector3(i * 1.4f, 1.45f, -1.3f), new Vector3(0.06f, 1.1f, 0.06f), Slot.Water); // the stream
            }
        }

        /// <summary>Potter's kiln: a domed firing chamber with its stoke hole at +Z, pots drying nearby.</summary>
        public static void Kiln(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -0.4f, 0f), 1.7f, 1.55f, 1.2f, 12, Slot.Adobe);
            b.Blob(new Vector3(0f, 0.8f, 0f), new Vector3(1.55f, 1.2f, 1.55f), 0.05f, 21, Slot.Adobe, 4, 12);
            b.Cylinder(new Vector3(0f, 1.85f, 0f), 0.4f, 0.32f, 0.35f, 8, Slot.Dark);
            b.Box(new Vector3(0f, 0.35f, 1.5f), new Vector3(0.8f, 0.7f, 0.5f), Slot.Dark);
            b.Block(new Vector3(0f, -0.3f, 2.2f), new Vector3(1.2f, 0.4f, 1.2f), Slot.Fieldstone);
            for (int i = 0; i < 6; i++) Amphora(b, new Vector3(2.2f + (i % 2) * 0.55f, 0f, -1f + (i / 2) * 0.55f), 0.75f);
            b.Block(new Vector3(-2.4f, 0f, 0f), new Vector3(0.6f, 0.9f, 2.2f), Slot.Wood); // drying bench
            for (int i = 0; i < 4; i++) b.Cylinder(new Vector3(-2.4f, 0.9f, -0.8f + i * 0.55f), 0.16f, 0.2f, 0.3f, 8, Slot.Roof);
        }

        public static void Well(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.85f, 0.85f, 1.1f, 12, Slot.Fieldstone);
            b.Cylinder(new Vector3(0f, 0.79f, 0f), 0.6f, 0.6f, 0.02f, 12, Slot.Dark);
            b.Block(new Vector3(-0.95f, 0f, 0f), new Vector3(0.16f, 2.1f, 0.16f), Slot.Wood);
            b.Block(new Vector3(0.95f, 0f, 0f), new Vector3(0.16f, 2.1f, 0.16f), Slot.Wood);
            b.Box(new Vector3(0f, 2f, 0f), new Vector3(2.1f, 0.14f, 0.14f), Slot.Wood);
            b.Box(new Vector3(0f, 1.5f, 0f), new Vector3(0.03f, 1f, 0.03f), Slot.Hay);
            b.Cylinder(new Vector3(0f, 0.85f, 0f), 0.16f, 0.2f, 0.3f, 8, Slot.Wood);
        }

        /// <summary>Two-wheeled farm cart, shafts towards +Z.</summary>
        public static void Cart(MeshBuilder b, bool loaded)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push(new Vector3(s * 0.85f, 0.62f, 0f), Quaternion.Euler(0f, 0f, 90f));
                b.Cylinder(new Vector3(0f, -0.06f, 0f), 0.62f, 0.62f, 0.12f, 12, Slot.Wood);
                b.Cylinder(new Vector3(0f, -0.1f, 0f), 0.14f, 0.14f, 0.2f, 8, Slot.Dark);
                b.Pop();
            }
            b.Box(new Vector3(0f, 0.72f, 0f), new Vector3(1.9f, 0.08f, 0.1f), Slot.Wood);
            b.Box(new Vector3(0f, 0.85f, 0f), new Vector3(1.4f, 0.12f, 2.2f), Slot.Wood);
            b.Box(new Vector3(-0.66f, 1.1f, 0f), new Vector3(0.08f, 0.4f, 2.2f), Slot.Wood);
            b.Box(new Vector3(0.66f, 1.1f, 0f), new Vector3(0.08f, 0.4f, 2.2f), Slot.Wood);
            b.Box(new Vector3(-0.4f, 0.55f, 2f), new Vector3(0.08f, 0.08f, 2f), Quaternion.Euler(-14f, 0f, 0f), Slot.Wood);
            b.Box(new Vector3(0.4f, 0.55f, 2f), new Vector3(0.08f, 0.08f, 2f), Quaternion.Euler(-14f, 0f, 0f), Slot.Wood);
            if (!loaded) return;
            Amphora(b, new Vector3(-0.3f, 0.91f, -0.5f), 0.75f);
            Amphora(b, new Vector3(0.3f, 0.91f, -0.3f), 0.75f);
            b.Blob(new Vector3(0f, 1.15f, 0.55f), new Vector3(0.55f, 0.3f, 0.6f), 0.15f, 8, Slot.Hay, 3, 7);
        }

        public static void Bench(MeshBuilder b)
        {
            b.Block(new Vector3(-0.7f, 0f, 0f), new Vector3(0.3f, 0.4f, 0.45f), Slot.Limestone);
            b.Block(new Vector3(0.7f, 0f, 0f), new Vector3(0.3f, 0.4f, 0.45f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.4f, 0f), new Vector3(2f, 0.12f, 0.55f), Slot.Marble);
        }

        /// <summary>Painted grave marker: a slab with a small pediment on a base.</summary>
        public static void Stele(MeshBuilder b, System.Random rng)
        {
            float h = Range(rng, 1.2f, 1.9f);
            b.Block(new Vector3(0f, -0.2f, 0f), new Vector3(0.95f, 0.4f, 0.5f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.2f, 0f), new Vector3(0.7f, h, 0.16f), Slot.Marble);
            b.Gable(new Vector3(0f, 0.2f + h, 0f), 0.8f, 0.18f, 0.22f, Slot.Marble);
            b.Box(new Vector3(0f, 0.2f + h * 0.55f, 0.09f), new Vector3(0.5f, h * 0.55f, 0.02f), rng.NextDouble() < 0.5 ? Slot.Blue : Slot.Red);
        }

        /// <summary>Boundary or road marker stone.</summary>
        public static void Horos(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.3f, 0f), new Vector3(0.38f, 1.2f, 0.3f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.9f, 0f), new Vector3(0.42f, 0.08f, 0.34f), Slot.Limestone);
        }

        /// <summary>Wayside shrine: a little temple front with a statue inside and an altar in front of it (+Z).</summary>
        public static void WaysideShrine(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.4f, 0f), new Vector3(2.2f, 0.9f, 1.8f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.5f, -0.65f), new Vector3(1.8f, 1.7f, 0.25f), Slot.Marble);
            b.Block(new Vector3(-0.8f, 0.5f, -0.1f), new Vector3(0.2f, 1.7f, 1.2f), Slot.Marble);
            b.Block(new Vector3(0.8f, 0.5f, -0.1f), new Vector3(0.2f, 1.7f, 1.2f), Slot.Marble);
            b.Block(new Vector3(0f, 2.2f, -0.1f), new Vector3(2f, 0.22f, 1.5f), Slot.Marble);
            b.Gable(new Vector3(0f, 2.42f, -0.1f), 2.1f, 1.6f, 0.4f, Slot.Roof);
            b.Cylinder(new Vector3(0f, 0.5f, -0.3f), 0.17f, 0.12f, 0.9f, 8, Slot.Marble);
            b.Blob(new Vector3(0f, 1.55f, -0.3f), new Vector3(0.11f, 0.13f, 0.11f), 0f, 4, Slot.Marble, 3, 6);
            b.Block(new Vector3(0f, -0.2f, 1.6f), new Vector3(0.8f, 0.85f, 0.6f), Slot.Marble);
            b.Box(new Vector3(0f, 0.68f, 1.6f), new Vector3(0.6f, 0.06f, 0.4f), Slot.Dark);
        }

        /// <summary>Clay hives lying in a dry-stone frame, two rows of three, openings towards +Z.</summary>
        public static void BeeHives(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.2f, 0f), new Vector3(3f, 0.5f, 1.4f), Slot.Fieldstone);
            b.Block(new Vector3(0f, 1.25f, -0.1f), new Vector3(3f, 0.25f, 1.3f), Slot.Fieldstone);
            for (int row = 0; row < 2; row++)
            for (int i = 0; i < 3; i++)
            {
                b.Push(new Vector3((i - 1) * 0.95f, 0.55f + row * 0.4f - 0.12f, 0f), Quaternion.Euler(90f, 0f, 0f));
                b.Cylinder(new Vector3(0f, -0.6f, 0f), 0.2f, 0.18f, 1.2f, 8, Slot.Roof);
                b.Pop();
                b.Box(new Vector3((i - 1) * 0.95f, 0.55f + row * 0.4f - 0.12f, 0.61f), new Vector3(0.1f, 0.1f, 0.02f), Slot.Dark);
            }
        }

        /// <summary>Round paved threshing floor with a low stone kerb.</summary>
        public static void ThreshingFloor(MeshBuilder b, float radius)
        {
            b.Cylinder(new Vector3(0f, -0.4f, 0f), radius, radius, 0.5f, 24, Slot.Paving);
            b.RingSector(Vector3.zero, radius - 0.1f, radius + 0.35f, -0.4f, 0.35f, 0f, 360f, 24, Slot.Fieldstone, false);
            b.Blob(new Vector3(radius * 0.3f, 0.1f, -radius * 0.2f), new Vector3(1.2f, 0.35f, 1f), 0.2f, 9, Slot.Hay, 3, 7);
        }

        /// <summary>Small open fishing boat, bow towards +Z, origin at the waterline.</summary>
        public static void FishingBoat(MeshBuilder b, int stripeSlot)
        {
            b.Block(new Vector3(0f, -0.35f, -0.2f), new Vector3(1.5f, 0.75f, 4f), Slot.Wood);
            b.Box(new Vector3(0f, 0.3f, -0.2f), new Vector3(1.56f, 0.12f, 4.02f), stripeSlot);
            var c = new Vector3(0f, 0f, 2.2f);
            Vector3 a0 = new Vector3(-0.75f, -0.35f, 1.8f), a1 = new Vector3(0.75f, -0.35f, 1.8f), a2 = new Vector3(0.75f, 0.4f, 1.8f), a3 = new Vector3(-0.75f, 0.4f, 1.8f);
            Vector3 tipLow = new Vector3(0f, -0.2f, 2.8f), tipHigh = new Vector3(0f, 0.7f, 2.9f);
            b.Face(Slot.Wood, c, a0, a3, tipHigh, tipLow);
            b.Face(Slot.Wood, c, a1, a2, tipHigh, tipLow);
            b.Face(Slot.Wood, c, a3, a2, tipHigh);
            b.Face(Slot.Wood, c, a0, a1, tipLow);
            b.Box(new Vector3(0f, 0.2f, -0.2f), new Vector3(1.3f, 0.06f, 3.6f), Slot.Dark);   // inside
            b.Box(new Vector3(0f, 0.32f, 0.3f), new Vector3(1.4f, 0.08f, 0.3f), Slot.Wood);   // thwart
            b.Box(new Vector3(0.6f, 0.4f, 0.3f), new Vector3(0.05f, 0.05f, 2.4f), Quaternion.Euler(0f, 18f, 0f), Slot.Wood); // oar
            b.Blob(new Vector3(-0.3f, 0.35f, -1.2f), new Vector3(0.45f, 0.18f, 0.5f), 0.2f, 13, Slot.Hay, 2, 6);           // net
        }

        /// <summary>Wooden rack with fishing nets hung to dry.</summary>
        public static void NetRack(MeshBuilder b)
        {
            b.Block(new Vector3(-1.6f, 0f, 0f), new Vector3(0.12f, 1.9f, 0.12f), Slot.Wood);
            b.Block(new Vector3(1.6f, 0f, 0f), new Vector3(0.12f, 1.9f, 0.12f), Slot.Wood);
            b.Box(new Vector3(0f, 1.85f, 0f), new Vector3(3.4f, 0.1f, 0.1f), Slot.Wood);
            b.Box(new Vector3(0f, 1.2f, 0.02f), new Vector3(3f, 1.25f, 0.04f), Slot.Hay);
        }

        /// <summary>Stone pier with a wooden deck, running towards +Z.</summary>
        public static void Pier(MeshBuilder b, float length)
        {
            b.Block(new Vector3(0f, -5f, length * 0.5f), new Vector3(4f, 5f, length), Slot.Limestone);
            b.Block(new Vector3(0f, 0f, length * 0.5f), new Vector3(3.6f, 0.15f, length - 0.4f), Slot.Wood);
            for (float z = 2f; z < length; z += 5f)
            {
                b.Cylinder(new Vector3(1.6f, 0f, z), 0.16f, 0.14f, 0.7f, 6, Slot.Wood);
                b.Cylinder(new Vector3(-1.6f, 0f, z), 0.16f, 0.14f, 0.7f, 6, Slot.Wood);
            }
        }

        /// <summary>Shed for hauling warships out of the water; the slipway goes down towards +Z.</summary>
        public static void ShipShed(MeshBuilder b)
        {
            for (float z = -12f; z <= 12.1f; z += 4f)
            {
                b.Block(new Vector3(-3.2f, -0.5f, z), new Vector3(0.45f, 3.7f, 0.45f), Slot.Limestone);
                b.Block(new Vector3(3.2f, -0.5f, z), new Vector3(0.45f, 3.7f, 0.45f), Slot.Limestone);
            }
            b.Block(new Vector3(0f, -0.5f, -12.6f), new Vector3(7f, 3.7f, 0.5f), Slot.Limestone);
            b.Block(new Vector3(0f, 3.2f, 0f), new Vector3(7f, 0.3f, 25f), Slot.Wood);
            b.Push(new Vector3(0f, 3.5f, 0f), Quaternion.identity);
            TiledGable(b, 7.4f, 25.4f, 1.4f);
            b.Pop();
            float slope = Mathf.Atan2(2.2f, 26f) * Mathf.Rad2Deg;
            b.Box(new Vector3(0f, -1.1f, 0f), new Vector3(4.2f, 0.3f, 26f), Quaternion.Euler(slope, 0f, 0f), Slot.Limestone);
        }

        /// <summary>Oared warship, bow towards +Z. Origin at the waterline.</summary>
        public static void Trireme(MeshBuilder b, int sailSlot)
        {
            b.Block(new Vector3(0f, -0.9f, 0f), new Vector3(2.6f, 1.9f, 18f), Slot.Wood);
            b.Block(new Vector3(0f, 0.95f, 0f), new Vector3(2.9f, 0.12f, 17f), Slot.Wood);
            b.Block(new Vector3(0f, -0.1f, 0f), new Vector3(2.64f, 0.18f, 18.02f), Slot.Red);
            // Bow wedge and bronze ram.
            var c = new Vector3(0f, 0f, 9.8f);
            Vector3 a0 = new Vector3(-1.3f, -0.9f, 9f), a1 = new Vector3(1.3f, -0.9f, 9f), a2 = new Vector3(1.3f, 1f, 9f), a3 = new Vector3(-1.3f, 1f, 9f);
            Vector3 tipLow = new Vector3(0f, -0.6f, 11.6f), tipHigh = new Vector3(0f, 1.5f, 11.2f);
            b.Face(Slot.Wood, c, a0, a3, tipHigh, tipLow);
            b.Face(Slot.Wood, c, a1, a2, tipHigh, tipLow);
            b.Face(Slot.Wood, c, a3, a2, tipHigh);
            b.Face(Slot.Wood, c, a0, a1, tipLow);
            b.Box(new Vector3(0f, -0.5f, 12f), new Vector3(0.45f, 0.45f, 1.4f), Slot.Bronze);
            b.Blob(new Vector3(1.0f, 0.45f, 10.1f), new Vector3(0.05f, 0.18f, 0.28f), 0f, 11, Slot.ClothWhite, 2, 6);
            b.Blob(new Vector3(-1.0f, 0.45f, 10.1f), new Vector3(0.05f, 0.18f, 0.28f), 0f, 12, Slot.ClothWhite, 2, 6);
            // Curved stern.
            b.Box(new Vector3(0f, 0.9f, -9.4f), new Vector3(2f, 1f, 2.6f), Quaternion.Euler(-20f, 0f, 0f), Slot.Wood);
            b.Box(new Vector3(0f, 2.1f, -10.6f), new Vector3(0.9f, 0.6f, 1.8f), Quaternion.Euler(-45f, 0f, 0f), Slot.Wood);
            // Oars, both sides.
            for (int i = 0; i < 12; i++)
            {
                float z = Mathf.Lerp(-6.5f, 6.5f, i / 11f);
                b.Box(new Vector3(3.3f, -0.15f, z), new Vector3(4.5f, 0.08f, 0.12f), Quaternion.Euler(0f, 0f, -20f), Slot.Wood);
                b.Box(new Vector3(-3.3f, -0.15f, z), new Vector3(4.5f, 0.08f, 0.12f), Quaternion.Euler(0f, 0f, 20f), Slot.Wood);
            }
            // Mast, yard and sail.
            b.Cylinder(new Vector3(0f, 1f, 1f), 0.13f, 0.1f, 8.5f, 6, Slot.Wood);
            b.Box(new Vector3(0f, 8.6f, 1.05f), new Vector3(7f, 0.15f, 0.15f), Slot.Wood);
            b.Box(new Vector3(0f, 6.3f, 1.12f), new Vector3(6.4f, 4.4f, 0.05f), sailSlot);
        }

        // ================================================================== Sparta

        public static void TrainingGround(MeshBuilder b, float width, float length)
        {
            // Low stone border of the field and a starting line.
            float hw = width * 0.5f, hl = length * 0.5f;
            b.Block(new Vector3(0f, -0.3f, hl), new Vector3(width, 0.55f, 0.4f), Slot.Limestone);
            b.Block(new Vector3(0f, -0.3f, -hl), new Vector3(width, 0.55f, 0.4f), Slot.Limestone);
            b.Block(new Vector3(hw, -0.3f, 0f), new Vector3(0.4f, 0.55f, length), Slot.Limestone);
            b.Block(new Vector3(-hw, -0.3f, 0f), new Vector3(0.4f, 0.55f, length), Slot.Limestone);
            b.Block(new Vector3(-hw + 6f, -0.2f, 0f), new Vector3(0.5f, 0.28f, length - 4f), Slot.Marble);
            // Sand pit for wrestling.
            b.Block(new Vector3(hw - 8f, -0.35f, -hl + 7f), new Vector3(9f, 0.4f, 9f), Slot.Hay);
            b.Block(new Vector3(hw - 8f, -0.3f, -hl + 2.35f), new Vector3(9.4f, 0.45f, 0.3f), Slot.Limestone);
            // Training posts.
            for (int i = 0; i < 6; i++)
                b.Block(new Vector3(Mathf.Lerp(-8f, 12f, i / 5f), -0.3f, -hl + 4f), new Vector3(0.28f, 2.1f, 0.28f), Slot.Wood);
            // Rack with spears and round bronze shields.
            Vector3 rack = new Vector3(hw - 6f, 0f, hl - 3f);
            b.Block(rack + new Vector3(-2f, -0.2f, 0f), new Vector3(0.18f, 1.6f, 0.18f), Slot.Wood);
            b.Block(rack + new Vector3(2f, -0.2f, 0f), new Vector3(0.18f, 1.6f, 0.18f), Slot.Wood);
            b.Box(rack + new Vector3(0f, 1.3f, 0f), new Vector3(4.3f, 0.14f, 0.14f), Slot.Wood);
            for (int i = 0; i < 7; i++)
            {
                b.Push(rack + new Vector3(Mathf.Lerp(-1.7f, 1.7f, i / 6f), 0f, -0.35f), Quaternion.Euler(-12f, 0f, 0f));
                b.Cylinder(Vector3.zero, 0.035f, 0.03f, 2.7f, 5, Slot.Wood);
                b.Cylinder(Vector3.up * 2.7f, 0.05f, 0f, 0.3f, 5, Slot.Bronze);
                b.Pop();
            }
            for (int i = 0; i < 4; i++)
            {
                b.Push(rack + new Vector3(Mathf.Lerp(-1.6f, 1.6f, i / 3f), 0.5f, 0.3f), Quaternion.Euler(-80f, 0f, 0f));
                b.Cylinder(Vector3.zero, 0.5f, 0.48f, 0.08f, 16, Slot.Bronze);
                b.Pop();
            }
            // Benches.
            b.Block(new Vector3(-6f, 0f, hl - 2f), new Vector3(5f, 0.45f, 0.5f), Slot.Wood);
            b.Block(new Vector3(4f, 0f, hl - 2f), new Vector3(5f, 0.45f, 0.5f), Slot.Wood);
        }

        /// <summary>Common dining hall, long axis along X, porch towards +Z.</summary>
        public static void MessHall(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -1.5f, 0f), new Vector3(22.4f, 2.3f, 9.4f), Slot.Fieldstone);
            b.Block(new Vector3(0f, 0.8f, 0f), new Vector3(22f, 2.8f, 9f), Slot.Adobe);
            b.Push(new Vector3(0f, 3.6f, 0f), Quaternion.Euler(0f, 90f, 0f));
            TiledGable(b, 9.6f, 22.6f, 1.6f);
            b.Pop();
            for (int i = 0; i < 6; i++)
                b.Block(new Vector3(Mathf.Lerp(-9.5f, 9.5f, i / 5f), 0f, 7f), new Vector3(0.3f, 2.8f, 0.3f), Slot.Wood);
            b.Shed(new Vector3(0f, 2.6f, 5.8f), 22f, 3f, 0.6f, 0.25f, 0.15f, Slot.Wood); // high at the wall, low outside
            b.Box(new Vector3(0f, 1.1f, 4.53f), new Vector3(1.6f, 2.2f, 0.08f), Slot.Dark);
            b.Block(new Vector3(-6f, 0f, 9.5f), new Vector3(5f, 0.75f, 1.2f), Slot.Wood);
            b.Block(new Vector3(5f, 0f, 9.5f), new Vector3(5f, 0.75f, 1.2f), Slot.Wood);
            for (int i = 0; i < 4; i++) Pithos(b, new Vector3(-10f + i * 0.9f, 0f, -5.6f), 0.8f);
        }

        /// <summary>Round arrival platform with a painted inner ring.</summary>
        public static void ArrivalPlatform(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -0.6f, 0f), 4.7f, 4.7f, 0.55f, 16, Slot.Limestone);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 4.1f, 4.1f, 0.52f, 16, Slot.Marble);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 1.3f, 1.3f, 0.535f, 16, Slot.Blue);
        }

        // ================================================================== boss arena

        /// <summary>
        /// Ruined temple platform for the boss arena. Long axis along X, monumental doorway near the +X end (where the
        /// stair arrives), broken colonnades along both long sides, fallen drums and rubble near the edges.
        /// The middle of the floor is left clear for the fight.
        /// </summary>
        public static void ArenaRuins(MeshBuilder b, System.Random rng, float length, float width)
        {
            float hl = length * 0.5f, hw = width * 0.5f;
            b.Block(new Vector3(0f, -2.5f, 0f), new Vector3(length + 2.4f, 2.5f, width + 2.4f), Slot.Limestone);
            b.Block(new Vector3(0f, 0f, 0f), new Vector3(length + 1.2f, 0.2f, width + 1.2f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.2f, 0f), new Vector3(length + 0.4f, 0.2f, width + 0.4f), Slot.Paving);
            const float floor = 0.4f;

            // Monumental doorway: two jambs, a lintel and a threshold.
            float gx = hl - 3f;
            b.Block(new Vector3(gx, floor, -2.95f), new Vector3(1.3f, 7.6f, 1.4f), Slot.Marble);
            b.Block(new Vector3(gx, floor, 2.95f), new Vector3(1.3f, 7.6f, 1.4f), Slot.Marble);
            b.Block(new Vector3(gx, floor + 7.6f, 0f), new Vector3(1.4f, 1.3f, 7.5f), Slot.Marble);
            b.Block(new Vector3(gx, floor, 0f), new Vector3(1.4f, 0.12f, 4.5f), Slot.Marble);

            // Broken colonnades: some columns still carry a piece of architrave, most are snapped, a few are bases only.
            const float radius = 0.55f, fullHeight = 6.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (hw - 1.3f);
                bool previousFull = false;
                float previousX = 0f;
                for (float x = -hl + 2f; x <= gx - 3f; x += 4f)
                {
                    var p = new Vector3(x, floor, z);
                    double roll = rng.NextDouble();
                    bool full = roll < 0.28;
                    if (full)
                    {
                        Column(b, p, radius, fullHeight, Slot.Marble, false);
                        if (previousFull)
                            b.Block(new Vector3((x + previousX) * 0.5f, floor + fullHeight, z), new Vector3(x - previousX + radius * 2.6f, 0.8f, radius * 2.6f), Slot.Marble);
                    }
                    else if (roll < 0.78) BrokenColumn(b, p, radius, Range(rng, 1.2f, 4.6f), rng);
                    else b.Cylinder(p, radius * 1.25f, radius * 1.2f, 0.35f, 12, Slot.Marble);
                    previousFull = full;
                    previousX = x;
                }
            }

            // Fallen drums and blocks along the long edges.
            for (int i = 0; i < 18; i++)
            {
                float x = Range(rng, -hl + 1.5f, gx - 2.5f);
                float z = (rng.NextDouble() < 0.5 ? -1f : 1f) * Range(rng, hw - 4.5f, hw - 0.8f);
                if (rng.NextDouble() < 0.6) FallenDrum(b, new Vector3(x, floor, z), radius, Range(rng, 0.9f, 1.8f), Range(rng, 0f, 360f));
                else b.Box(new Vector3(x, floor + 0.25f, z), new Vector3(Range(rng, 0.6f, 1.4f), 0.5f, Range(rng, 0.5f, 1.1f)),
                    Quaternion.Euler(Range(rng, -8f, 8f), Range(rng, 0f, 360f), Range(rng, -8f, 8f)), Slot.Limestone);
            }

            // What is left of the back wall at the -X end.
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-hw + 2.5f, hw - 2.5f, i / 4f);
                b.Block(new Vector3(-hl + 0.8f, floor, z), new Vector3(1f, Range(rng, 0.8f, 3.2f), Range(rng, 2.5f, 4.2f)), Slot.Limestone);
            }
        }

        /// <summary>Snapped column: base, shaft and a tilted, tapering piece where it broke.</summary>
        public static void BrokenColumn(MeshBuilder b, Vector3 basePoint, float radius, float height, System.Random rng)
        {
            b.Cylinder(basePoint, radius * 1.25f, radius * 1.2f, 0.3f, 12, Slot.Marble);
            b.Cylinder(basePoint, radius, radius * 0.93f, height, 12, Slot.Marble);
            b.Push(basePoint + Vector3.up * height, Quaternion.Euler(Range(rng, -18f, 18f), Range(rng, 0f, 360f), Range(rng, -18f, 18f)));
            b.Cylinder(Vector3.down * 0.25f, radius * 0.92f, radius * 0.55f, 0.55f, 7, Slot.Marble);
            b.Pop();
        }

        /// <summary>Column drum lying on its side on the ground.</summary>
        public static void FallenDrum(MeshBuilder b, Vector3 groundPoint, float radius, float length, float yaw)
        {
            b.Push(groundPoint + Vector3.up * (radius * 0.92f), Quaternion.Euler(0f, yaw, 90f));
            b.Cylinder(Vector3.down * (length * 0.5f), radius, radius * 0.95f, length, 12, Slot.Marble);
            b.Pop();
        }

        // ================================================================== vegetation and rocks
        // Vertex colors, single slot 0; alpha is the wind weight read by the vegetation shader.

        /// <summary>Old olive tree: a short, twisted trunk splitting into crooked limbs, and a wide, loose crown of
        /// small silver-green clumps.</summary>
        public static void OliveTree(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            var bark = new Color(0.38f, 0.33f, 0.27f, 0f);
            b.color = bark;
            float lean = Range(rng, -10f, 10f), yaw = Range(rng, 0f, 360f);
            b.Push(Vector3.zero, Quaternion.Euler(lean, yaw, Range(rng, -8f, 8f)));
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.42f, 0.3f, 1.3f, 7, 0);
            b.Blob(new Vector3(0.12f, 0.35f, 0.05f), new Vector3(0.36f, 0.5f, 0.3f), 0.25f, seed * 3, 0, 3, 6); // gnarled burl
            int limbs = 2 + rng.Next(2);
            var tips = new Vector3[limbs];
            for (int i = 0; i < limbs; i++)
            {
                float a = i * 360f / limbs + Range(rng, -30f, 30f);
                var dir = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(Range(rng, 25f, 42f), 0f, 0f) * Vector3.up;
                float length = Range(rng, 1.1f, 1.6f);
                var from = new Vector3(0f, 0.95f, 0f);
                b.color = new Color(bark.r, bark.g, bark.b, 0.05f);
                Limb(b, from, from + dir * length, 0.22f, 0);
                tips[i] = from + dir * length;
            }
            b.Pop();
            var rot = Quaternion.Euler(lean, yaw, 0f);
            int clumps = 7 + rng.Next(4);
            for (int i = 0; i < clumps; i++)
            {
                Vector3 tip = rot * tips[i % limbs];
                float a = Range(rng, 0f, Mathf.PI * 2f), r = Range(rng, 0.2f, 1.3f);
                var c = tip + new Vector3(Mathf.Cos(a) * r, Range(rng, 0.1f, 0.9f), Mathf.Sin(a) * r);
                float g = Range(rng, -0.04f, 0.04f);
                bool silver = rng.NextDouble() < 0.45;
                b.color = silver ? new Color(0.48f + g, 0.55f + g, 0.41f + g, Range(rng, 0.6f, 0.9f)) : new Color(0.32f + g, 0.39f + g, 0.25f + g, Range(rng, 0.6f, 0.9f));
                b.Blob(c, new Vector3(Range(rng, 0.65f, 0.95f), Range(rng, 0.4f, 0.6f), Range(rng, 0.65f, 0.95f)), 0.28f, seed * 31 + i, 0, 3, 7);
            }
        }

        /// <summary>Italian cypress: a short trunk and a tall, narrow, pointed column of dark foliage.</summary>
        public static void Cypress(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            b.color = new Color(0.33f, 0.26f, 0.2f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.18f, 0.14f, 1.2f, 6, 0);
            float height = Range(rng, 6.5f, 8.5f), radius = Range(rng, 0.55f, 0.7f);
            float g = Range(rng, -0.02f, 0.02f);
            b.color = new Color(0.12f + g, 0.24f + g, 0.15f, 0.25f);
            b.Blob(new Vector3(0f, 0.7f + height * 0.42f, 0f), new Vector3(radius, height * 0.42f, radius), 0.1f, seed, 0, 6, 8);
            b.color = new Color(0.15f + g, 0.28f + g, 0.17f, 0.35f);
            b.Blob(new Vector3(0.05f, 0.7f + height * 0.66f, 0.03f), new Vector3(radius * 0.8f, height * 0.3f, radius * 0.8f), 0.12f, seed + 5, 0, 5, 8);
            b.color = new Color(0.17f + g, 0.31f + g, 0.18f, 0.45f);
            b.Cylinder(new Vector3(0f, 0.7f + height * 0.86f, 0f), radius * 0.45f, 0f, height * 0.2f, 7, 0);
        }

        /// <summary>Mediterranean pine: a tall, leaning bare trunk and a broad, flattened crown.</summary>
        public static void Pine(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            b.color = new Color(0.4f, 0.3f, 0.22f, 0f);
            float lean = Range(rng, 4f, 14f), yaw = Range(rng, 0f, 360f);
            float height = Range(rng, 5.5f, 7.5f);
            var rot = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(lean, 0f, 0f);
            Vector3 top = rot * (Vector3.up * height);
            Limb(b, new Vector3(0f, -0.3f, 0f), top, 0.36f, 0);
            b.color = new Color(0.4f, 0.3f, 0.22f, 0.1f);
            Limb(b, rot * (Vector3.up * height * 0.7f), top + rot * new Vector3(1.5f, 0.4f, 0f), 0.18f, 0);
            int clumps = 4 + rng.Next(3);
            for (int i = 0; i < clumps; i++)
            {
                float a = i * Mathf.PI * 2f / clumps + Range(rng, -0.3f, 0.3f), r = i == 0 ? 0f : Range(rng, 1.2f, 2.2f);
                var c = top + new Vector3(Mathf.Cos(a) * r, Range(rng, 0.2f, 0.8f) - r * 0.15f, Mathf.Sin(a) * r);
                float g = Range(rng, -0.03f, 0.03f);
                b.color = new Color(0.2f + g, 0.33f + g, 0.18f + g, Range(rng, 0.55f, 0.8f));
                b.Blob(c, new Vector3(Range(rng, 1.4f, 2f), Range(rng, 0.55f, 0.8f), Range(rng, 1.4f, 2f)), 0.22f, seed * 13 + i, 0, 3, 8);
            }
        }

        /// <summary>Plane tree: a thick pale trunk and a big round crown of bright leaves (shade by springs and rivers).</summary>
        public static void PlaneTree(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            b.color = new Color(0.62f, 0.58f, 0.48f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.55f, 0.42f, 3.6f, 8, 0);
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0f, i * 120f + Range(rng, -20f, 20f), 0f) * Quaternion.Euler(Range(rng, 25f, 40f), 0f, 0f) * Vector3.up;
                b.color = new Color(0.62f, 0.58f, 0.48f, 0.05f);
                Limb(b, new Vector3(0f, 3f, 0f), new Vector3(0f, 3f, 0f) + dir * 2.2f, 0.26f, 0);
            }
            int clumps = 6 + rng.Next(3);
            for (int i = 0; i < clumps; i++)
            {
                float a = i * Mathf.PI * 2f / clumps + Range(rng, -0.3f, 0.3f), r = Range(rng, 1.2f, 2.6f);
                var c = new Vector3(Mathf.Cos(a) * r, Range(rng, 4.8f, 6.4f), Mathf.Sin(a) * r);
                float g = Range(rng, -0.04f, 0.04f);
                b.color = new Color(0.36f + g, 0.52f + g, 0.24f + g, Range(rng, 0.5f, 0.8f));
                b.Blob(c, new Vector3(Range(rng, 1.7f, 2.3f), Range(rng, 1.3f, 1.7f), Range(rng, 1.7f, 2.3f)), 0.2f, seed * 7 + i, 0, 4, 8);
            }
            b.color = new Color(0.4f, 0.56f, 0.27f, 0.8f);
            b.Blob(new Vector3(0f, 7f, 0f), new Vector3(2f, 1.3f, 2f), 0.2f, seed * 11, 0, 4, 8);
        }

        /// <summary>Evergreen scrub of the hillsides (maquis): low, dense, dark clumps.</summary>
        public static void Bush(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            int count = 2 + rng.Next(3);
            for (int i = 0; i < count; i++)
            {
                float g = Range(rng, -0.03f, 0.03f);
                b.color = rng.NextDouble() < 0.5 ? new Color(0.27f + g, 0.36f + g, 0.2f, 0.45f) : new Color(0.38f + g, 0.43f + g, 0.26f, 0.45f);
                var c = new Vector3(Range(rng, -0.7f, 0.7f), Range(rng, 0.25f, 0.5f), Range(rng, -0.7f, 0.7f));
                b.Blob(c, new Vector3(Range(rng, 0.6f, 1f), Range(rng, 0.45f, 0.7f), Range(rng, 0.6f, 1f)), 0.28f, seed * 7 + i, 0, 3, 7);
            }
        }

        /// <summary>Oleander by the water: a leafy bush dotted with pink flowers.</summary>
        public static void Oleander(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < 4; i++)
            {
                b.color = new Color(0.25f, 0.42f, 0.22f, 0.5f);
                var c = new Vector3(Range(rng, -0.7f, 0.7f), Range(rng, 0.7f, 1.3f), Range(rng, -0.7f, 0.7f));
                b.Blob(c, new Vector3(Range(rng, 0.7f, 0.9f), Range(rng, 0.7f, 1f), Range(rng, 0.7f, 0.9f)), 0.25f, seed * 5 + i, 0, 3, 7);
            }
            for (int i = 0; i < 16; i++)
            {
                b.color = rng.NextDouble() < 0.75 ? new Color(0.95f, 0.5f, 0.66f, 0.6f) : new Color(0.98f, 0.92f, 0.94f, 0.6f);
                float a = Range(rng, 0f, Mathf.PI * 2f), r = Range(rng, 0.6f, 1.15f);
                b.Blob(new Vector3(Mathf.Cos(a) * r, Range(rng, 0.9f, 1.9f), Mathf.Sin(a) * r), Vector3.one * 0.13f, 0f, seed + i, 0, 2, 4);
            }
        }

        /// <summary>Pale limestone boulder with flat, broken faces.</summary>
        public static void Rock(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float k = Range(rng, -0.04f, 0.04f);
            b.color = new Color(0.74f + k, 0.72f + k, 0.67f + k, 0f);
            b.Blob(new Vector3(0f, 0.25f, 0f), new Vector3(Range(rng, 1.2f, 1.9f), Range(rng, 0.7f, 1.1f), Range(rng, 1.1f, 1.6f)), 0.38f, seed, 0, 3, 5);
            b.color = new Color(0.66f + k, 0.64f + k, 0.6f + k, 0f);
            b.Blob(new Vector3(Range(rng, 0.5f, 0.9f), 0.1f, Range(rng, -0.5f, 0.5f)), new Vector3(0.7f, 0.5f, 0.6f), 0.35f, seed + 3, 0, 3, 5);
        }

        /// <summary>A clump of dry grass blades at <paramref name="p"/>, for the merged ground-cover meshes.</summary>
        public static void GrassTuft(MeshBuilder b, Vector3 p, System.Random rng)
        {
            int blades = 5 + rng.Next(4);
            float g = Range(rng, -0.05f, 0.05f);
            bool dry = rng.NextDouble() < 0.55;
            for (int i = 0; i < blades; i++)
            {
                b.color = dry ? new Color(0.72f + g, 0.66f + g, 0.38f, 0.8f) : new Color(0.46f + g, 0.55f + g, 0.28f, 0.8f);
                float a = Range(rng, 0f, 360f), tilt = Range(rng, 5f, 22f);
                b.Push(p + new Vector3(Range(rng, -0.2f, 0.2f), -0.05f, Range(rng, -0.2f, 0.2f)), Quaternion.Euler(tilt, a, 0f));
                b.Cylinder(Vector3.zero, 0.05f, 0f, Range(rng, 0.45f, 0.8f), 3, 0, false);
                b.Pop();
            }
        }

        /// <summary>A few wild flowers (poppies, daisies or yellow blooms) on short stems.</summary>
        public static void Flowers(MeshBuilder b, Vector3 p, System.Random rng)
        {
            Color bloom = rng.Next(3) switch
            {
                0 => new Color(0.86f, 0.16f, 0.12f, 0.8f),
                1 => new Color(0.97f, 0.95f, 0.88f, 0.8f),
                _ => new Color(0.95f, 0.78f, 0.2f, 0.8f),
            };
            int count = 3 + rng.Next(4);
            for (int i = 0; i < count; i++)
            {
                var q = p + new Vector3(Range(rng, -0.45f, 0.45f), 0f, Range(rng, -0.45f, 0.45f));
                float h = Range(rng, 0.25f, 0.45f);
                b.color = new Color(0.36f, 0.48f, 0.24f, 0.7f);
                b.Box(q + Vector3.up * (h * 0.5f), new Vector3(0.03f, h, 0.03f), 0);
                b.color = bloom;
                b.Blob(q + Vector3.up * h, new Vector3(0.09f, 0.05f, 0.09f), 0f, i, 0, 2, 5);
            }
        }

        /// <summary>One row of vines on a low trellis, <paramref name="length"/> m along Z, with dark grape bunches.</summary>
        public static void VineRow(MeshBuilder b, Vector3 start, float length, System.Random rng)
        {
            for (float z = 0f; z <= length; z += 3f)
            {
                b.color = new Color(0.4f, 0.32f, 0.24f, 0f);
                b.Box(start + new Vector3(0f, 0.55f, z), new Vector3(0.08f, 1.3f, 0.08f), 0);
            }
            b.color = new Color(0.4f, 0.32f, 0.24f, 0.1f);
            b.Box(start + new Vector3(0f, 1.15f, length * 0.5f), new Vector3(0.03f, 0.03f, length), 0);
            for (float z = 0.8f; z < length; z += 1.5f)
            {
                float g = Range(rng, -0.04f, 0.04f);
                b.color = new Color(0.22f + g, 0.36f + g, 0.13f, 0.6f);
                b.Blob(start + new Vector3(Range(rng, -0.1f, 0.1f), Range(rng, 0.85f, 1.05f), z), new Vector3(0.5f, 0.42f, 0.72f), 0.3f, (int)(z * 13f) + rng.Next(1000), 0, 3, 6);
                if (rng.NextDouble() < 0.5)
                {
                    b.color = new Color(0.32f, 0.14f, 0.3f, 0.5f);
                    b.Blob(start + new Vector3(Range(rng, -0.45f, 0.45f), 0.6f, z + 0.3f), new Vector3(0.1f, 0.15f, 0.1f), 0.1f, rng.Next(1000), 0, 2, 5);
                }
            }
        }

        /// <summary>Patch of standing wheat (1 x 1 m, touching its neighbours): stalks and a ragged top of ears that sway.</summary>
        public static void WheatPatch(MeshBuilder b, Vector3 p, System.Random rng)
        {
            float g = Range(rng, -0.03f, 0.03f);
            float h = Range(rng, 0.7f, 0.85f);
            b.color = new Color(0.55f + g, 0.47f + g, 0.2f, 0.1f);
            b.Box(p + Vector3.up * (h * 0.45f), new Vector3(1.02f, h * 0.9f, 1.02f), 0);
            for (int i = 0; i < 4; i++)
            {
                float k = Range(rng, -0.04f, 0.04f);
                b.color = new Color(0.74f + g + k, 0.6f + g + k, 0.27f, 0.85f);
                var c = p + new Vector3((i % 2 - 0.5f) * 0.5f + Range(rng, -0.06f, 0.06f), h + Range(rng, -0.06f, 0.08f), (i / 2 - 0.5f) * 0.5f + Range(rng, -0.06f, 0.06f));
                b.Box(c, new Vector3(0.48f, 0.22f, 0.48f), Quaternion.Euler(Range(rng, -8f, 8f), Range(rng, 0f, 90f), Range(rng, -8f, 8f)), 0);
            }
        }

        /// <summary>A stook: four sheaves leaning together, ears up.</summary>
        public static void Sheaf(MeshBuilder b, Vector3 p, System.Random rng)
        {
            float yaw = Range(rng, 0f, 90f);
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, yaw + i * 90f, 0f) * Vector3.forward;
                var foot = p + dir * 0.32f + Vector3.down * 0.05f;
                var top = p + Vector3.up * 1f + dir * 0.06f;
                b.color = new Color(0.64f, 0.52f, 0.26f, 0.1f);
                Limb(b, foot, top, 0.24f, 0);
                b.color = new Color(0.76f, 0.62f, 0.3f, 0.3f);
                b.Box(top + Vector3.up * 0.1f, new Vector3(0.3f, 0.26f, 0.3f), Quaternion.LookRotation(dir) * Quaternion.Euler(-14f, 0f, 0f), 0);
            }
        }

        public static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
