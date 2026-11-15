using UnityEngine;

namespace Atlas.EditorTools.Greece
{
    /// <summary>Material slots shared by every generated building mesh (see GreeceSceneBuilder.CreatePalette).</summary>
    internal static class Slot
    {
        public const int Marble = 0, Limestone = 1, Plaster = 2, Roof = 3, Wood = 4, Bronze = 5, Blue = 6, Red = 7, Dark = 8,
            Adobe = 9, ClothWhite = 10, ClothRed = 11, ClothBlue = 12, ClothOchre = 13, Gold = 14, Paving = 15, Count = 16;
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
            public float columnHeight, columnRadius;
            public int steps;
            public float stepHeight, stepDepth;
            public bool cella, ionic;
            public int stoneSlot, roofSlot, trimSlot;
        }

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
            for (int i = 0; i < s.columnsFront; i++)
            {
                float x = s.columnsFront > 1 ? Mathf.Lerp(-hx, hx, i / (s.columnsFront - 1f)) : 0f;
                Column(b, new Vector3(x, floor, hz), s.columnRadius, s.columnHeight, s.stoneSlot, s.ionic);
                if (!s.frontOnly) Column(b, new Vector3(x, floor, -hz), s.columnRadius, s.columnHeight, s.stoneSlot, s.ionic);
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
                float cellaWidth = s.frontOnly ? s.width - 0.3f : 2f * (hx - s.columnRadius * 2.6f);
                float cellaLength = s.frontOnly ? s.length - 2f * margin - spacing : 2f * (hz - s.columnRadius * 3.5f);
                float cellaCenter = s.frontOnly ? -(margin + spacing) * 0.5f + 0.15f : 0f;
                Cella(b, new Vector3(0f, floor, cellaCenter), cellaWidth, cellaLength, s.columnHeight, s.stoneSlot, 2.4f);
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
        }

        /// <summary>Architrave, painted frieze, cornice, pitched roof and pediments. The ridge runs along Z.</summary>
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
            for (int side = -1; side <= 1; side += 2)
            {
                b.Gable(new Vector3(0f, ry, side * (gl * 0.5f + 0.04f)), gw, 0.08f, gh, stoneSlot);              // pediment
                b.Gable(new Vector3(0f, ry + gh * 0.12f, side * (gl * 0.5f + 0.1f)), gw * 0.78f, 0.04f, gh * 0.72f, Slot.Blue); // tympanum
            }
        }

        /// <summary>Monumental gateway (Propylaea-like). Front towards +Z.</summary>
        public static void Gateway(MeshBuilder b)
        {
            var spec = new TempleSpec
            {
                width = 18f, length = 11f, columnsFront = 6, columnsSide = 2, columnHeight = 5.4f, columnRadius = 0.5f,
                steps = 3, stepHeight = 0.22f, stepDepth = 0.5f, stoneSlot = Slot.Marble, roofSlot = Slot.Marble, trimSlot = Slot.Blue,
            };
            float floor = Temple(b, spec);
            // Side walls closing the passage, and the two wings.
            b.Block(new Vector3(-8.6f, floor, -1f), new Vector3(0.6f, 5.4f, 7f), Slot.Marble);
            b.Block(new Vector3(8.6f, floor, -1f), new Vector3(0.6f, 5.4f, 7f), Slot.Marble);
            b.Block(new Vector3(-13.5f, -1.5f, 2f), new Vector3(8f, 6.5f, 8f), Slot.Marble);
            b.Block(new Vector3(13.5f, -1.5f, 2f), new Vector3(8f, 6.5f, 8f), Slot.Marble);
            b.Block(new Vector3(-13.5f, 5f, 2f), new Vector3(8.6f, 0.5f, 8.6f), Slot.Marble);
            b.Block(new Vector3(13.5f, 5f, 2f), new Vector3(8.6f, 0.5f, 8.6f), Slot.Marble);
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

        /// <summary>Standing goddess with spear and shield, about 6 m tall at scale 1.</summary>
        public static void Goddess(MeshBuilder b, Vector3 basePoint, float scale, int bodySlot, int trimSlot, bool pedestal)
        {
            Vector3 p = basePoint;
            if (pedestal)
            {
                b.Block(p, new Vector3(2.6f, 2.2f, 2.6f) * scale, Slot.Limestone);
                b.Block(p + Vector3.up * (2.2f * scale), new Vector3(2.9f, 0.25f, 2.9f) * scale, Slot.Marble);
                p += Vector3.up * (2.45f * scale);
            }
            b.Cylinder(p, 0.75f * scale, 0.5f * scale, 3.4f * scale, 12, bodySlot);
            b.Cylinder(p + Vector3.up * (3.4f * scale), 0.5f * scale, 0.62f * scale, 1.3f * scale, 12, bodySlot);
            b.Blob(p + Vector3.up * (5.05f * scale), new Vector3(0.36f, 0.42f, 0.38f) * scale, 0f, 7, bodySlot, 3, 8);
            b.Box(p + Vector3.up * (5.55f * scale), new Vector3(0.12f, 0.35f, 0.8f) * scale, trimSlot); // helmet crest
            // Spear held upright on the right, shield resting on the left.
            b.Cylinder(p + new Vector3(0.95f, 0f, 0.2f) * scale, 0.07f * scale, 0.06f * scale, 7.2f * scale, 6, trimSlot);
            b.Push(p + new Vector3(-0.95f, 1.3f, 0.2f) * scale, Quaternion.Euler(0f, 0f, 90f));
            b.Cylinder(Vector3.zero, 1.1f * scale, 1.1f * scale, 0.14f * scale, 16, trimSlot);
            b.Pop();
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
            // Painted doorways on the back wall, for the shops behind it.
            for (int i = 0; i < 6; i++)
                b.Box(new Vector3(Mathf.Lerp(-length * 0.4f, length * 0.4f, i / 5f), y + 1.2f, -depth * 0.5f + 0.62f), new Vector3(1.3f, 2.4f, 0.06f), Slot.Dark);
            for (int i = 0; i < columns; i++)
                Column(b, new Vector3(Mathf.Lerp(-length * 0.5f + 1.2f, length * 0.5f - 1.2f, i / (columns - 1f)), y, depth * 0.5f - 0.7f), 0.38f, height, Slot.Marble, false);
            int inner = Mathf.Max(2, columns / 2);
            for (int i = 0; i < inner; i++)
                Column(b, new Vector3(Mathf.Lerp(-length * 0.5f + 3f, length * 0.5f - 3f, i / (inner - 1f)), y, 0f), 0.3f, height, Slot.Marble, true);
            b.Block(new Vector3(0f, y + height, 0f), new Vector3(length, 0.7f, depth), Slot.Marble);
            b.Block(new Vector3(0f, y + height + 0.55f, depth * 0.5f), new Vector3(length, 0.12f, 0.12f), Slot.Red);
            b.Push(new Vector3(0f, y + height + 0.7f, 0f), Quaternion.Euler(0f, 90f, 0f));
            b.Gable(Vector3.zero, depth + 0.8f, length + 0.8f, 1.5f, Slot.Roof);
            b.Pop();
        }

        /// <summary>Round building with a conical roof; the door faces +X.</summary>
        public static void Tholos(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -1.2f, 0f), 9.4f, 9.4f, 1.5f, 28, Slot.Limestone);
            b.RingSector(Vector3.zero, 8f, 8.7f, 0.3f, 5.3f, 14f, 346f, 28, Slot.Plaster);
            b.Block(new Vector3(8.35f, 4.1f, 0f), new Vector3(0.7f, 1.2f, 4.3f), Slot.Plaster); // lintel over the door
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
            b.RingSector(Vector3.zero, orchestraRadius, rowStart, -0.6f, 0.15f, arcStart, arcEnd, 40, Slot.Limestone);
            for (int i = 0; i < rows; i++)
            {
                float inner = rowStart + i * rowDepth;
                b.RingSector(Vector3.zero, inner, inner + rowDepth, -1.5f, (i + 1) * rowRise, arcStart, arcEnd, 48, Slot.Limestone);
            }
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
            // Stage building (skene) with three doors.
            float skeneZ = -orchestraRadius - 4.5f;
            b.Block(new Vector3(0f, -1f, skeneZ), new Vector3(26f, 6.2f, 4.5f), Slot.Plaster);
            b.Block(new Vector3(0f, 5.2f, skeneZ), new Vector3(26.6f, 0.4f, 5f), Slot.Wood);
            for (int i = -1; i <= 1; i++)
                b.Box(new Vector3(i * 7f, 1.5f, skeneZ + 2.27f), new Vector3(1.8f, 3f, 0.08f), Slot.Dark);
            b.Block(new Vector3(0f, 3.8f, skeneZ + 2.28f), new Vector3(26f, 0.25f, 0.06f), Slot.Red);
        }

        /// <summary>Simple courtyard house. Returns the footprint radius used for spacing.</summary>
        public static float House(MeshBuilder b, System.Random rng, int wallSlot, bool small)
        {
            float w = Range(rng, small ? 5.5f : 7f, small ? 8f : 11f);
            float d = Range(rng, small ? 5.5f : 7f, small ? 8f : 10f);
            float h = Range(rng, 2.8f, small ? 3.4f : 4.2f);
            b.Block(new Vector3(0f, -1.5f, 0f), new Vector3(w, h + 1.5f, d), wallSlot);
            if (rng.NextDouble() < 0.6) b.Gable(new Vector3(0f, h, 0f), w + 0.5f, d + 0.5f, Range(rng, 0.9f, 1.4f), Slot.Roof);
            else b.Shed(new Vector3(0f, h - 0.1f, 0f), w + 0.5f, d + 0.5f, 0f, 0.8f, 0.18f, Slot.Roof);
            b.Box(new Vector3(0f, 1f, d * 0.5f + 0.03f), new Vector3(1f, 2f, 0.08f), Slot.Dark);
            b.Box(new Vector3(-w * 0.3f, h * 0.72f, d * 0.5f + 0.03f), new Vector3(0.5f, 0.4f, 0.08f), Slot.Dark);
            if (rng.NextDouble() < 0.5) b.Box(new Vector3(w * 0.3f, h * 0.72f, d * 0.5f + 0.03f), new Vector3(0.5f, 0.4f, 0.08f), Slot.Dark);

            float reach = Mathf.Max(w, d) * 0.5f;
            if (!small && rng.NextDouble() < 0.55)
            {
                // Walled courtyard in front of the house.
                float yard = Range(rng, 3f, 5f);
                b.Block(new Vector3(-w * 0.5f + 0.15f, -0.5f, d * 0.5f + yard * 0.5f), new Vector3(0.3f, 2.5f, yard), wallSlot);
                b.Block(new Vector3(w * 0.5f - 0.15f, -0.5f, d * 0.5f + yard * 0.5f), new Vector3(0.3f, 2.5f, yard), wallSlot);
                float side = (w - 1.6f) * 0.5f;
                b.Block(new Vector3(-(1.6f + side) * 0.5f, -0.5f, d * 0.5f + yard - 0.15f), new Vector3(side, 2.5f, 0.3f), wallSlot);
                b.Block(new Vector3((1.6f + side) * 0.5f, -0.5f, d * 0.5f + yard - 0.15f), new Vector3(side, 2.5f, 0.3f), wallSlot);
                reach = Mathf.Max(reach, (d + yard) * 0.5f + yard * 0.5f);
            }
            return reach;
        }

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

        public static void Altar(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.5f, 0f), new Vector3(3.6f, 0.6f, 2.4f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.1f, 0f), new Vector3(3f, 1f, 1.8f), Slot.Marble);
            b.Block(new Vector3(0f, 1.1f, 0f), new Vector3(3.3f, 0.18f, 2.1f), Slot.Marble);
            b.Block(new Vector3(0f, 0.55f, 0.91f), new Vector3(2.6f, 0.2f, 0.02f), Slot.Red);
        }

        /// <summary>Boundary pillar with a carved head, common at Greek crossroads.</summary>
        public static void Herm(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.3f, 0f), new Vector3(0.55f, 0.3f, 0.5f), Slot.Limestone);
            b.Block(Vector3.zero, new Vector3(0.42f, 1.35f, 0.36f), Slot.Marble);
            b.Blob(new Vector3(0f, 1.57f, 0f), new Vector3(0.2f, 0.24f, 0.22f), 0f, 5, Slot.Marble, 3, 8);
        }

        /// <summary>Speaker's platform with steps on the +Z side.</summary>
        public static void Bema(MeshBuilder b)
        {
            b.Block(new Vector3(0f, -0.5f, 0f), new Vector3(16f, 0.55f, 13f), Slot.Paving);
            b.Block(new Vector3(0f, 0f, 0f), new Vector3(5f, 0.25f, 4f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.25f, -0.3f), new Vector3(4.2f, 0.25f, 3.4f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.5f, -0.6f), new Vector3(3.4f, 0.25f, 2.8f), Slot.Limestone);
            b.Block(new Vector3(0f, 0.75f, -0.9f), new Vector3(2.6f, 0.25f, 2.2f), Slot.Limestone);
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
            b.Block(new Vector3(0f, 3.2f, 0f), new Vector3(7f, 0.3f, 25f), Slot.Wood);
            b.Gable(new Vector3(0f, 3.5f, 0f), 7.4f, 25.4f, 1.4f, Slot.Roof);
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

        // ---------- Sparta ----------

        public static void TrainingGround(MeshBuilder b, float width, float length)
        {
            // Low stone border of the field and a starting line.
            float hw = width * 0.5f, hl = length * 0.5f;
            b.Block(new Vector3(0f, -0.3f, hl), new Vector3(width, 0.55f, 0.4f), Slot.Limestone);
            b.Block(new Vector3(0f, -0.3f, -hl), new Vector3(width, 0.55f, 0.4f), Slot.Limestone);
            b.Block(new Vector3(hw, -0.3f, 0f), new Vector3(0.4f, 0.55f, length), Slot.Limestone);
            b.Block(new Vector3(-hw, -0.3f, 0f), new Vector3(0.4f, 0.55f, length), Slot.Limestone);
            b.Block(new Vector3(-hw + 6f, -0.2f, 0f), new Vector3(0.5f, 0.28f, length - 4f), Slot.Marble);
            // Training posts.
            for (int i = 0; i < 6; i++)
                b.Block(new Vector3(Mathf.Lerp(-8f, 18f, i / 5f), -0.3f, -hl + 4f), new Vector3(0.28f, 2.1f, 0.28f), Slot.Wood);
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
            b.Block(new Vector3(0f, -1.5f, 0f), new Vector3(22f, 5.1f, 9f), Slot.Adobe);
            b.Push(new Vector3(0f, 3.6f, 0f), Quaternion.Euler(0f, 90f, 0f));
            b.Gable(Vector3.zero, 9.6f, 22.6f, 1.6f, Slot.Roof);
            b.Pop();
            for (int i = 0; i < 6; i++)
                b.Block(new Vector3(Mathf.Lerp(-9.5f, 9.5f, i / 5f), 0f, 7f), new Vector3(0.3f, 2.8f, 0.3f), Slot.Wood);
            b.Shed(new Vector3(0f, 2.6f, 5.8f), 22f, 3f, 0.6f, 0.25f, 0.15f, Slot.Wood); // high at the wall, low outside
            b.Box(new Vector3(0f, 1.1f, 4.53f), new Vector3(1.6f, 2.2f, 0.08f), Slot.Dark);
            b.Block(new Vector3(-6f, 0f, 9.5f), new Vector3(5f, 0.75f, 1.2f), Slot.Wood);
            b.Block(new Vector3(5f, 0f, 9.5f), new Vector3(5f, 0.75f, 1.2f), Slot.Wood);
        }

        /// <summary>Round arrival platform with a painted inner ring.</summary>
        public static void ArrivalPlatform(MeshBuilder b)
        {
            b.Cylinder(new Vector3(0f, -0.6f, 0f), 4.7f, 4.7f, 0.55f, 16, Slot.Limestone);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 4.1f, 4.1f, 0.52f, 16, Slot.Marble);
            b.Cylinder(new Vector3(0f, -0.5f, 0f), 1.3f, 1.3f, 0.535f, 16, Slot.Blue);
        }

        // ---------- Boss arena ----------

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

        // ---------- Vegetation and rocks (vertex colors, single slot 0; alpha = wind weight) ----------

        public static void OliveTree(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            b.color = new Color(0.36f, 0.29f, 0.22f, 0f);
            b.Push(Vector3.zero, Quaternion.Euler(Range(rng, -7f, 7f), Range(rng, 0f, 360f), Range(rng, -7f, 7f)));
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.34f, 0.22f, 1.6f, 6, 0);
            b.Push(new Vector3(0f, 1.2f, 0f), Quaternion.Euler(Range(rng, -25f, 25f), 0f, Range(rng, -25f, 25f)));
            b.color = new Color(0.36f, 0.29f, 0.22f, 0.1f);
            b.Cylinder(Vector3.zero, 0.21f, 0.12f, 1.3f, 6, 0);
            b.Pop();
            b.Pop();
            int blobs = 4 + rng.Next(3);
            for (int i = 0; i < blobs; i++)
            {
                float a = i * Mathf.PI * 2f / blobs + Range(rng, -0.4f, 0.4f);
                float r = Range(rng, 0.5f, 1.25f);
                var c = new Vector3(Mathf.Cos(a) * r, Range(rng, 2.3f, 3.0f), Mathf.Sin(a) * r);
                float g = Range(rng, -0.04f, 0.04f);
                b.color = new Color(0.45f + g, 0.52f + g, 0.37f + g, Range(rng, 0.55f, 0.85f));
                b.Blob(c, new Vector3(Range(rng, 1f, 1.4f), Range(rng, 0.65f, 0.9f), Range(rng, 1f, 1.4f)), 0.22f, seed * 31 + i, 0);
            }
            b.color = new Color(0.49f, 0.55f, 0.4f, 0.8f);
            b.Blob(new Vector3(0f, 3.3f, 0f), new Vector3(1.1f, 0.7f, 1.1f), 0.2f, seed * 17, 0);
        }

        public static void Cypress(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            b.color = new Color(0.33f, 0.26f, 0.2f, 0f);
            b.Cylinder(new Vector3(0f, -0.3f, 0f), 0.2f, 0.15f, 1.4f, 6, 0);
            float height = Range(rng, 3.6f, 4.6f);
            b.color = new Color(0.16f + Range(rng, -0.02f, 0.02f), 0.28f, 0.17f, 0.35f);
            b.Blob(new Vector3(0f, 0.9f + height, 0f), new Vector3(0.95f, height, 0.95f), 0.12f, seed, 0, 6, 8);
        }

        public static void Bush(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            int count = 2 + rng.Next(2);
            for (int i = 0; i < count; i++)
            {
                b.color = new Color(0.37f + Range(rng, -0.03f, 0.03f), 0.44f, 0.27f, 0.45f);
                var c = new Vector3(Range(rng, -0.6f, 0.6f), Range(rng, 0.3f, 0.5f), Range(rng, -0.6f, 0.6f));
                b.Blob(c, new Vector3(Range(rng, 0.7f, 1f), Range(rng, 0.45f, 0.7f), Range(rng, 0.7f, 1f)), 0.25f, seed * 7 + i, 0, 3, 7);
            }
        }

        public static void Rock(MeshBuilder b, int seed)
        {
            var rng = new System.Random(seed);
            float k = Range(rng, -0.04f, 0.04f);
            b.color = new Color(0.6f + k, 0.57f + k, 0.52f + k, 0f);
            b.Blob(new Vector3(0f, 0.25f, 0f), new Vector3(Range(rng, 1.2f, 1.9f), Range(rng, 0.8f, 1.2f), Range(rng, 1.1f, 1.6f)), 0.32f, seed, 0, 3, 6);
        }

        public static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
