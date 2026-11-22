using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using A = Atlas.EditorTools.Greece.GreeceArchitecture;

namespace Atlas.EditorTools.Greece
{
    /// <summary>Athens (walls and gates, Acropolis, theater, agora, Pnyx, streets of houses), the Long Walls and Piraeus.</summary>
    public static partial class GreeceSceneBuilder
    {
        /// <summary>Oriented rectangular footprint of a house, for overlap tests. Front (local +Z) along <see cref="forward"/>.</summary>
        private struct Lot
        {
            public Vector2 center, right, forward;
            public float halfW, halfD, yaw;

            public Lot(Vector2 center, float width, float depth, float yaw)
            {
                this.center = center;
                this.yaw = yaw;
                halfW = width * 0.5f;
                halfD = depth * 0.5f;
                float r = yaw * Mathf.Deg2Rad;
                forward = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
                right = new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
            }

            public IEnumerable<Vector2> Corners()
            {
                yield return center + right * halfW + forward * halfD;
                yield return center - right * halfW + forward * halfD;
                yield return center + right * halfW - forward * halfD;
                yield return center - right * halfW - forward * halfD;
            }

            private float Radius(Vector2 axis) => Mathf.Abs(Vector2.Dot(right, axis)) * halfW + Mathf.Abs(Vector2.Dot(forward, axis)) * halfD;

            /// <summary>Separating-axis test with a clearance of <paramref name="margin"/> m.</summary>
            public bool Overlaps(Lot other, float margin)
            {
                Vector2 delta = other.center - center;
                foreach (var axis in new[] { right, forward, other.right, other.forward })
                    if (Mathf.Abs(Vector2.Dot(delta, axis)) > Radius(axis) + other.Radius(axis) + margin) return false;
                return true;
            }
        }

        private const float StreetHalf = 4.2f;

        private static void BuildAthens(Transform parent)
        {
            var athens = Group("Atenas", parent);
            BuildAthensWalls(athens);
            BuildLongWalls(athens);
            BuildAcropolis(athens);

            var theater = new MeshBuilder();
            A.Theater(theater, OrchestraRadius, RowStart, RowDepth, RowRise, Rows, ArcStart, ArcEnd);
            Emit(theater, "Teatro de Dioniso", "TheaterOfDionysus", athens, new Vector3(TheaterCenter.x, GroundY, TheaterCenter.y), Quaternion.identity);

            BuildAgora(athens);

            var pnyx = new MeshBuilder();
            A.Bema(pnyx);
            Emit(pnyx, "Pnyx (Bema)", "PnyxBema", athens, new Vector3(PnyxCenter.x, GroundY + PnyxHeight, PnyxCenter.y - 7f), Quaternion.identity);

            BuildAthensHouses(athens);
        }

        // ------------------------------------------------------------------ walls

        /// <summary>Outward normal of the city walls at <paramref name="p"/>.</summary>
        private static Vector2 AthensNormal(Vector2 p)
        {
            float dx = (p.x - AthensCenter.x) / AthensRadii.x, dz = (p.y - AthensCenter.y) / AthensRadii.y;
            var n = new Vector2(Mathf.Sign(dx) * Mathf.Pow(Mathf.Abs(dx), AthensPower - 1f) / AthensRadii.x,
                Mathf.Sign(dz) * Mathf.Pow(Mathf.Abs(dz), AthensPower - 1f) / AthensRadii.y);
            return n.normalized;
        }

        private static void BuildAthensWalls(Transform parent)
        {
            var gates = new[] { SouthGate, LongWallsGate };
            // Wall segments stop at the centre of the gate towers, so they always meet them.
            float clip = GateHalfWidth + 3f;
            var points = SuperOutline(AthensCenter, AthensRadii, AthensPower, 6f);
            var walls = new MeshBuilder();
            int sinceTower = 0;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 p0 = points[i], p1 = points[(i + 1) % points.Count];
                bool skip = false;
                foreach (var g in gates)
                {
                    bool in0 = Vector2.Distance(p0, g) < clip, in1 = Vector2.Distance(p1, g) < clip;
                    if (in0 && in1) skip = true;
                    else if (in0) p0 = ClipToCircle(p1, p0, g, clip);
                    else if (in1) p1 = ClipToCircle(p0, p1, g, clip);
                }
                if (skip) { sinceTower = 0; continue; }
                WallSegment(walls, p0, p1);
                bool nearGate = false;
                foreach (var g in gates) nearGate |= Vector2.Distance(p0, g) < GateClear + 8f;
                if (++sinceTower % 8 == 0 && !nearGate) Tower(walls, p0, p1 - p0, 5f, WallHeight + 2f);
            }
            foreach (var g in gates)
            {
                Vector2 n = AthensNormal(g);
                walls.Push(new Vector3(g.x, GroundAt(g), g.y), Quaternion.LookRotation(new Vector3(n.x, 0f, n.y)));
                A.Gatehouse(walls, GateHalfWidth * 2f, WallHeight, Slot.Limestone);
                walls.Pop();
            }
            Emit(walls, "Muralhas de Atenas", "AthensWalls", parent, Vector3.zero, Quaternion.identity);
        }

        /// <summary>Point on segment inside->outside at distance <paramref name="radius"/> from <paramref name="c"/>.</summary>
        private static Vector2 ClipToCircle(Vector2 outside, Vector2 inside, Vector2 c, float radius)
        {
            float lo = 0f, hi = 1f;
            for (int k = 0; k < 24; k++)
            {
                float mid = (lo + hi) * 0.5f;
                if (Vector2.Distance(Vector2.Lerp(outside, inside, mid), c) > radius) lo = mid; else hi = mid;
            }
            return Vector2.Lerp(outside, inside, lo);
        }

        private static void BuildLongWalls(Transform parent)
        {
            Vector2 dir = (LongWallsEnd - LongWallsGate).normalized, side = new Vector2(-dir.y, dir.x);
            var b = new MeshBuilder();
            foreach (float s in new[] { -LongWallsHalf, LongWallsHalf })
            {
                Vector2 start = LongWallsGate + side * s, end = LongWallsEnd + side * s;
                int guard = 0;
                if (InsideAthens(start, 0.995f))
                    while (InsideAthens(start + dir * 0.5f, 0.995f) && guard++ < 400) start += dir * 0.5f;
                else
                    while (!InsideAthens(start, 0.995f) && guard++ < 400) start -= dir * 0.5f;
                start -= dir * 1.2f; // into the city wall
                int count = Mathf.CeilToInt(Vector2.Distance(start, end) / 6f);
                for (int i = 0; i < count; i++)
                    WallSegment(b, Vector2.Lerp(start, end, i / (float)count), Vector2.Lerp(start, end, (i + 1f) / count));
                for (int i = 4; i < count - 2; i += 5) Tower(b, Vector2.Lerp(start, end, i / (float)count), dir, 4.5f, WallHeight + 1.5f);
                Tower(b, end, dir, 5.5f, WallHeight + 2.5f);
            }
            Emit(b, "Longas Muralhas", "LongWalls", parent, Vector3.zero, Quaternion.identity);
        }

        /// <summary>True between the two Long Walls (and a few meters to either side).</summary>
        private static bool InLongWalls(Vector2 p, float margin)
        {
            Vector2 dir = (LongWallsEnd - LongWallsGate).normalized;
            float along = Vector2.Dot(p - LongWallsGate, dir), across = Mathf.Abs(Vector2.Dot(p - LongWallsGate, new Vector2(-dir.y, dir.x)));
            return along > -margin && along < Vector2.Distance(LongWallsGate, LongWallsEnd) + margin && across < LongWallsHalf + margin;
        }

        private static void WallSegment(MeshBuilder b, Vector2 p0, Vector2 p1)
        {
            const float thickness = 2.4f;
            Vector2 d = p1 - p0;
            float length = d.magnitude;
            if (length < 0.05f) return;
            Vector2 mid = (p0 + p1) * 0.5f;
            float ground = GroundAt(mid);
            float bottom = Mathf.Min(ground, Mathf.Min(GroundAt(p0), GroundAt(p1))) - 2f;
            float top = ground + WallHeight;
            var rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
            var center = new Vector3(mid.x, (bottom + top) * 0.5f, mid.y);
            b.Box(center, new Vector3(thickness, top - bottom, length + 0.4f), rotation, Slot.Limestone);
            b.Box(new Vector3(mid.x, top - WallHeight * 0.38f, mid.y), new Vector3(thickness + 0.2f, 0.2f, length + 0.4f), rotation, Slot.Limestone);
            int merlons = Mathf.Max(1, Mathf.FloorToInt(length / 2f));
            for (int k = 0; k < merlons; k++)
            {
                float along = -length * 0.5f + (k + 0.5f) * length / merlons;
                for (int sideSign = -1; sideSign <= 1; sideSign += 2)
                {
                    Vector3 offset = rotation * new Vector3(sideSign * (thickness * 0.5f - 0.25f), 0f, along);
                    b.Box(new Vector3(mid.x, top + 0.45f, mid.y) + offset, new Vector3(0.5f, 0.9f, 1.1f), rotation, Slot.Limestone);
                }
            }
        }

        private static void Tower(MeshBuilder b, Vector2 p, Vector2 along, float size, float height)
        {
            b.Push(new Vector3(p.x, GroundAt(p), p.y), Quaternion.LookRotation(new Vector3(along.x, 0f, along.y)));
            A.WallTower(b, size, height, Slot.Limestone);
            b.Pop();
        }

        // ------------------------------------------------------------------ Acropolis

        private static void BuildAcropolis(Transform parent)
        {
            var group = Group("Acrópole", parent);
            float top = GroundY + AcroHeight;

            var parthenon = new MeshBuilder();
            float floor = A.Temple(parthenon, new A.TempleSpec
            {
                width = 16f, length = 34f, columnsFront = 8, columnsSide = 17, columnHeight = 5.6f, columnRadius = 0.5f,
                steps = 3, stepHeight = 0.22f, stepDepth = 0.5f, cella = true, ionic = false, // Doric order
                stoneSlot = Slot.Marble, roofSlot = Slot.Marble, trimSlot = Slot.Blue,
            });
            A.Goddess(parthenon, new Vector3(0f, floor, -6f), 0.55f, Slot.Gold, Slot.Marble, true); // Athena Parthenos placeholder
            Emit(parthenon, "Partenon", "Parthenon", group, new Vector3(36f, top, 162f), Quaternion.Euler(0f, 90f, 0f));

            var gateway = new MeshBuilder();
            A.Gateway(gateway);
            Emit(gateway, "Propileu", "Propylaea", group, new Vector3(-8f, top, AcroCenter.y), Quaternion.Euler(0f, -90f, 0f));

            var nike = new MeshBuilder();
            A.Temple(nike, new A.TempleSpec
            {
                width = 5.6f, length = 8.3f, columnsFront = 4, frontOnly = true, bothEnds = true, columnHeight = 4f, columnRadius = 0.26f,
                steps = 3, stepHeight = 0.2f, stepDepth = 0.4f, cella = true, ionic = true,
                stoneSlot = Slot.Marble, roofSlot = Slot.Marble, trimSlot = Slot.Blue,
            });
            Emit(nike, "Templo de Atena Nike", "TempleOfAthenaNike", group, new Vector3(-9f, top, 155f), Quaternion.Euler(0f, -90f, 0f));

            var erechtheion = new MeshBuilder();
            A.Erechtheion(erechtheion);
            Emit(erechtheion, "Erecteion", "Erechtheion", group, new Vector3(26f, top, 184.5f), Quaternion.Euler(0f, 90f, 0f));

            var statue = new MeshBuilder();
            A.Goddess(statue, Vector3.zero, 1.15f, Slot.Bronze, Slot.Bronze, true);
            Emit(statue, "Atena Prómacos", "AthenaPromachos", group, new Vector3(6f, top, 174f), Quaternion.Euler(0f, -90f, 0f));

            var altar = new MeshBuilder();
            A.Altar(altar);
            Emit(altar, "Altar de Atena", "AthenaAltar", group, new Vector3(52f, top, 181f), Quaternion.Euler(0f, 90f, 0f));

            Plant(VegetationMesh("Olive", 900, A.OliveTree), "Oliveira Sagrada", group, new Vector3(12f, top, 187f), 30f, 1.15f, 0.35f, 3f);

            // A wall on the rim of the cliffs all round, open only where the stair arrives.
            var rim = new MeshBuilder();
            var outline = SuperOutline(AcroCenter, AcroRadii * 1.005f, AcroPower, 3f);
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 p0 = outline[i], p1 = outline[(i + 1) % outline.Count], mid = (p0 + p1) * 0.5f, d = p1 - p0;
                if (mid.x < AcroCenter.x && Mathf.Abs(mid.y - AcroCenter.y) < AcroStairHalfWidth + 2.5f) continue;
                var rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
                rim.Box(new Vector3(mid.x, top - 1.35f, mid.y), new Vector3(1.2f, 5.3f, d.magnitude + 0.3f), rotation, Slot.Limestone);
                rim.Box(new Vector3(mid.x, top + 1.36f, mid.y), new Vector3(1.4f, 0.14f, d.magnitude + 0.3f), rotation, Slot.Limestone);
                if (i % 9 == 0) rim.Box(new Vector3(mid.x, top - 1.1f, mid.y), new Vector3(2.4f, 5.8f, 2.4f), rotation, Slot.Limestone);
            }
            Emit(rim, "Muralha da Acrópole", "AcropolisRimWall", group, Vector3.zero, Quaternion.identity);

            var stair = new MeshBuilder();
            foreach (var piece in AcropolisStair)
            {
                StairSteps(stair, piece, Slot.Marble);
                StairWalls(stair, piece, Slot.Limestone);
            }
            Emit(stair, "Escadaria da Acrópole", "AcropolisStair", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ stairs (shared with the arena)

        /// <summary>One solid block per step (or per landing), reaching down below the ground under it.</summary>
        private static void StairSteps(MeshBuilder b, StairPiece piece, int slot)
        {
            int count = Mathf.Max(1, piece.steps);
            float segment = piece.Run / count;
            for (int i = 0; i < count; i++)
            {
                StepSpan(piece, i, segment, out Vector2 lo, out Vector2 hi);
                float top = GroundY + piece.StepTop(i);
                float bottom = Mathf.Min(MinGroundRect(lo, hi), top) - 1.5f;
                b.Box(new Vector3((lo.x + hi.x) * 0.5f, (top + bottom) * 0.5f, (lo.y + hi.y) * 0.5f),
                    new Vector3(hi.x - lo.x, top - bottom, hi.y - lo.y), slot);
            }
        }

        /// <summary>Parapets that follow every step; where the ground beside is higher they become retaining walls.</summary>
        private static void StairWalls(MeshBuilder b, StairPiece piece, int slot)
        {
            const float t = 0.4f;
            int count = Mathf.Max(1, piece.steps);
            float segment = piece.Run / count;
            for (int i = 0; i < count; i++)
            {
                StepSpan(piece, i, segment, out Vector2 lo, out Vector2 hi);
                float top = piece.StepTop(i) + 0.9f;
                if ((piece.wallMask & 1) != 0) Wall(b, V(piece.min.x - t * 0.5f, lo.y), V(piece.min.x - t * 0.5f, hi.y), top, slot);
                if ((piece.wallMask & 2) != 0) Wall(b, V(piece.max.x + t * 0.5f, lo.y), V(piece.max.x + t * 0.5f, hi.y), top, slot);
                if ((piece.wallMask & 4) != 0) Wall(b, V(lo.x, piece.min.y - t * 0.5f), V(hi.x, piece.min.y - t * 0.5f), top, slot);
                if ((piece.wallMask & 8) != 0) Wall(b, V(lo.x, piece.max.y + t * 0.5f), V(hi.x, piece.max.y + t * 0.5f), top, slot);
            }
            if (piece.gapTo > piece.gapFrom) Wall(b, V(piece.gapFrom, piece.gapZ), V(piece.gapTo, piece.gapZ), piece.y0 + 0.9f, slot);
        }

        /// <summary>Footprint of step <paramref name="i"/> (the whole piece for landings).</summary>
        private static void StepSpan(StairPiece piece, int i, float segment, out Vector2 lo, out Vector2 hi)
        {
            float a = i * segment, c = (i + 1) * segment;
            if (piece.reverse) (a, c) = (piece.Run - c, piece.Run - a);
            lo = piece.alongX ? V(piece.min.x + a, piece.min.y) : V(piece.min.x, piece.min.y + a);
            hi = piece.alongX ? V(piece.min.x + c, piece.max.y) : V(piece.max.x, piece.min.y + c);
        }

        /// <summary>Stone wall between two ground points, at least <paramref name="minTop"/> m above GroundY and 0.3 m above the ground beside it.</summary>
        private static void Wall(MeshBuilder b, Vector2 a, Vector2 c, float minTop, int slot)
        {
            Vector2 d = c - a;
            float length = d.magnitude;
            if (length < 0.01f) return;
            Vector2 n = new Vector2(-d.y, d.x) / length;
            float highest = float.MinValue, lowest = float.MaxValue;
            for (int s = 0; s <= 2; s++)
            {
                Vector2 q = Vector2.Lerp(a, c, s * 0.5f);
                float g0 = GroundAt(q), g1 = GroundAt(q + n), g2 = GroundAt(q - n);
                highest = Mathf.Max(highest, Mathf.Max(g1, g2));
                lowest = Mathf.Min(lowest, Mathf.Min(g0, Mathf.Min(g1, g2)));
            }
            float top = Mathf.Max(GroundY + minTop, highest + 0.3f);
            float bottom = Mathf.Min(lowest, GroundY + minTop - 1.2f) - 1f;
            Vector2 mid = (a + c) * 0.5f;
            b.Box(new Vector3(mid.x, (top + bottom) * 0.5f, mid.y), new Vector3(0.4f, top - bottom, length + 0.4f),
                Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)), slot);
        }

        private static float MinGroundRect(Vector2 lo, Vector2 hi) =>
            Mathf.Min(Mathf.Min(GroundAt(lo), GroundAt(hi)), Mathf.Min(GroundAt(V(lo.x, hi.y)), Mathf.Min(GroundAt(V(hi.x, lo.y)), GroundAt((lo + hi) * 0.5f))));

        // ------------------------------------------------------------------ agora

        private static void BuildAgora(Transform parent)
        {
            var group = Group("Ágora", parent);
            var stoa = new MeshBuilder();
            A.Stoa(stoa, 38f, 9f, 5f, 15);
            Emit(stoa, "Stoa", "MiddleStoa", group, Ground(StoaCenter), Quaternion.identity);

            var tholos = new MeshBuilder();
            A.Tholos(tholos);
            Emit(tholos, "Tholos", "Tholos", group, Ground(TholosCenter), Quaternion.Euler(0f, YawTo(TholosCenter, AgoraCenter) - 90f, 0f));

            var fountain = new MeshBuilder();
            A.FountainHouse(fountain);
            Emit(fountain, "Fonte (Krene)", "AgoraFountainHouse", group, Ground(V(-24f, 238.5f)), Quaternion.Euler(0f, 180f, 0f));

            var props = new MeshBuilder();
            AddProp(props, V(-34f, 224f), 0f, A.Altar);
            int[] cloths = { Slot.ClothRed, Slot.ClothBlue, Slot.ClothOchre, Slot.ClothWhite, Slot.ClothRed, Slot.ClothBlue, Slot.ClothOchre, Slot.ClothWhite };
            var stalls = new (Vector2 p, float yaw)[]
            {
                (V(-52f, 213f), 90f), (V(-52f, 219f), 90f), (V(-52f, 225f), 90f), (V(-52f, 231f), 90f),
                (V(-44f, 232f), 180f), (V(-16f, 214f), -90f), (V(-16f, 220f), -90f), (V(-16f, 226f), -90f),
            };
            for (int i = 0; i < stalls.Length; i++)
            {
                int cloth = cloths[i];
                AddProp(props, stalls[i].p, stalls[i].yaw, b => A.MarketStall(b, cloth));
            }
            foreach (var p in new[] { V(-55.5f, 209.5f), V(-12.5f, 209.5f), V(-55.5f, 234.5f) }) AddProp(props, p, YawTo(p, AgoraCenter), A.Herm);
            AddProp(props, V(-47f, 216f), 0f, b =>
            {
                for (int i = 0; i < 6; i++) A.Amphora(b, new Vector3((i % 3) * 0.55f, 0f, (i / 3) * 0.5f), 0.9f);
            });
            AddProp(props, V(-21f, 230f), 60f, b => A.Cart(b, true));
            foreach (float x in new[] { -46f, -34f, -22f }) AddProp(props, V(x, 210.5f), 0f, A.Bench);
            Emit(props, "Altar, Barracas e Ânforas", "AgoraProps", group, Vector3.zero, Quaternion.identity);

            // Potters' kilns at the north-west corner, by the potter.
            var kilns = new MeshBuilder();
            AddProp(kilns, V(-50f, 239f), 160f, A.Kiln);
            AddProp(kilns, V(-60f, 228f), 110f, A.Kiln);
            Emit(kilns, "Fornos dos Oleiros", "PottersKilns", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ houses

        private static bool AthensReserved(Vector2 p)
        {
            if (AcroDistance(p) < 1.38f) return true;
            if (Vector2.Distance(p, TheaterCenter) < 26.5f + (p.y > TheaterCenter.y ? 6f : 0f)) return true;
            if (RectRamp(p, V(-32f, 220f), V(34f, 24f), 0.01f) < 1f) return true;           // agora, stoa, tholos, kilns, fountain
            if (Vector2.Distance(p, PnyxCenter) < PnyxFalloff + 2f) return true;
            if (p.x > AcroStairStartX - 9f && p.x < AcroStairEndX && Mathf.Abs(p.y - AcroCenter.y) < 19f) return true; // stair and its spur
            if (Vector2.Distance(p, SouthGate + V(0f, 11f)) < 12f) return true;                // squares inside the gates
            if (Vector2.Distance(p, LongWallsGate - AthensNormal(LongWallsGate) * 11f) < 12f) return true;
            return false;
        }

        private static void BuildAthensHouses(Transform parent)
        {
            var group = Group("Bairros de Atenas", parent);
            var rng = new System.Random(1234);
            var lots = new List<Lot>();
            bool Allowed(Vector2 p) => InsideAthens(p, 0.958f) && !AthensReserved(p);
            LineStreets(new[] { 0, 1, 2, 3, 4, 19, 20 }, Allowed, lots, rng, true);
            FillBlocks(new Rect(AthensCenter.x - AthensRadii.x, AthensCenter.y - AthensRadii.y, AthensRadii.x * 2f, AthensRadii.y * 2f), 11f, Allowed, lots, rng);
            EmitHouses(lots, group, "Casas", "AthensHouses", rng, AthensCenter);
        }

        /// <summary>Houses on both sides of the given roads, fronts on the street; a second row back to back behind them.</summary>
        private static void LineStreets(IEnumerable<int> roads, Func<Vector2, bool> allowed, List<Lot> lots, System.Random rng, bool secondRow)
        {
            foreach (int r in roads)
            {
                var road = Roads[r];
                for (int i = 0; i < road.Length - 1; i++)
                {
                    Vector2 a = road[i], c = road[i + 1], d = (c - a).normalized;
                    float length = Vector2.Distance(a, c);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 side = new Vector2(-d.y, d.x) * s;
                        for (float t = 1.5f; t < length - 3f;)
                        {
                            float w = A.Range(rng, 7.5f, 10f), depth = A.Range(rng, 8.5f, 11f);
                            var lot = new Lot(a + d * (t + w * 0.5f) + side * (StreetHalf + depth * 0.5f), w, depth, YawOf(-side));
                            if (TryLot(lot, allowed, lots) && secondRow)
                            {
                                float depth2 = A.Range(rng, 8.5f, 10.5f);
                                TryLot(new Lot(lot.center + side * (depth * 0.5f + 2.4f + depth2 * 0.5f), w, depth2, YawOf(side)), allowed, lots);
                            }
                            t += w + A.Range(rng, 0.4f, 1.4f);
                        }
                    }
                }
            }
        }

        /// <summary>Fills the room left between the streets with houses facing the nearest road.</summary>
        private static void FillBlocks(Rect area, float spacing, Func<Vector2, bool> allowed, List<Lot> lots, System.Random rng)
        {
            for (float x = area.xMin; x <= area.xMax; x += spacing)
            for (float z = area.yMin; z <= area.yMax; z += spacing)
            {
                var c = V(x + A.Range(rng, -2f, 2f), z + A.Range(rng, -2f, 2f));
                if (!allowed(c)) continue;
                float yaw = YawOf(NearestRoadPoint(c) - c);
                TryLot(new Lot(c, A.Range(rng, 7f, 9.5f), A.Range(rng, 8f, 10f), Mathf.Round(yaw / 90f) * 90f + A.Range(rng, -3f, 3f)), allowed, lots);
            }
        }

        private static bool TryLot(Lot lot, Func<Vector2, bool> allowed, List<Lot> lots)
        {
            if (!allowed(lot.center) || RoadDistance(lot.center) < StreetHalf) return false;
            foreach (var corner in lot.Corners())
                if (!allowed(corner) || RoadDistance(corner) < StreetHalf - 0.5f) return false;
            foreach (var other in lots)
                if (lot.Overlaps(other, 0.5f)) return false;
            lots.Add(lot);
            return true;
        }

        private static Vector2 NearestRoadPoint(Vector2 p)
        {
            float best = float.MaxValue;
            Vector2 result = p;
            foreach (var road in Roads)
                for (int i = 0; i < road.Length - 1; i++)
                {
                    Vector2 a = road[i], ab = road[i + 1] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                    Vector2 q = a + ab * t;
                    float d = (q - p).sqrMagnitude;
                    if (d < best) { best = d; result = q; }
                }
            return result;
        }

        /// <summary>Builds the houses on the lots, split into four meshes by quarter around <paramref name="center"/>.</summary>
        private static void EmitHouses(List<Lot> lots, Transform group, string label, string meshName, System.Random rng, Vector2 center)
        {
            var builders = new[] { new MeshBuilder(), new MeshBuilder(), new MeshBuilder(), new MeshBuilder() };
            foreach (var lot in lots)
            {
                var b = builders[(lot.center.x < center.x ? 0 : 1) + (lot.center.y < center.y ? 0 : 2)];
                double roll = rng.NextDouble();
                int wall = roll < 0.6 ? Slot.Plaster : roll < 0.85 ? Slot.Ochre : Slot.Adobe;
                b.Push(new Vector3(lot.center.x, MinGround(lot.center, Mathf.Max(lot.halfW, lot.halfD)), lot.center.y), Quaternion.Euler(0f, lot.yaw, 0f));
                A.TownHouse(b, rng, lot.halfW * 2f, lot.halfD * 2f, wall);
                b.Pop();
            }
            string[] names = { "Sudoeste", "Sudeste", "Noroeste", "Nordeste" };
            for (int i = 0; i < builders.Length; i++)
                if (builders[i].VertexCount > 0)
                    Emit(builders[i], $"{label} {names[i]}", meshName + i, group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ Piraeus

        private static void BuildPiraeus(Transform parent)
        {
            var group = Group("Porto do Pireu", parent);
            var harbor = new MeshBuilder();
            // Quay wall along the harbour shore.
            for (float z = -52f; z < 22f; z += 3f)
            {
                Vector2 a = V(CoastXAt(z), z), c = V(CoastXAt(z + 3f), z + 3f), d = (c - a).normalized, sea = new Vector2(-d.y, d.x);
                if (sea.x > 0f) sea = -sea;
                Vector2 mid = (a + c) * 0.5f + sea * 0.2f;
                var rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
                harbor.Box(new Vector3(mid.x, GroundY - 3.1f, mid.y), new Vector3(1.2f, 6.4f, Vector2.Distance(a, c) + 0.1f), rotation, Slot.Limestone);
                harbor.Box(new Vector3(mid.x, GroundY + 0.12f, mid.y), new Vector3(1.5f, 0.24f, Vector2.Distance(a, c) + 0.1f), rotation, Slot.Limestone);
            }
            foreach (float z in PierZ)
            {
                harbor.Push(new Vector3(PierStartX(z), GroundY - 0.25f, z), Quaternion.Euler(0f, -90f, 0f));
                A.Pier(harbor, PierLength);
                harbor.Pop();
            }
            var shipRng = new System.Random(77);
            foreach (float z in ShedZ)
            {
                harbor.Push(new Vector3(CoastXAt(z) + 9f, GroundY, z), Quaternion.Euler(0f, -90f, 0f));
                A.ShipShed(harbor);
                harbor.Pop();
                // A warship hauled up on the slipway.
                harbor.Push(new Vector3(CoastXAt(z) + 8f, GroundY + 0.4f, z), Quaternion.Euler(-4f, -90f, 0f));
                harbor.Push(Vector3.zero, Quaternion.identity, Vector3.one * 0.95f);
                A.Trireme(harbor, Slot.ClothWhite);
                harbor.Pop();
                harbor.Pop();
            }
            // Amphorae, nets and crates on the quay.
            foreach (var (p, yaw) in new[] { (V(-114f, -22f), 0f), (V(-115f, -10f), 30f), (V(-113f, 0f), 80f) })
                AddProp(harbor, p, yaw, b =>
                {
                    for (int i = 0; i < 8; i++) A.Amphora(b, new Vector3((i % 4) * 0.6f, 0f, (i / 4) * 0.6f), 0.9f);
                });
            AddProp(harbor, V(-113.5f, -31f), 90f, A.NetRack);
            AddProp(harbor, V(-112f, 8f), 0f, A.NetRack);
            AddProp(harbor, V(-109f, -34f), 20f, b => A.Cart(b, true));
            Emit(harbor, "Cais e Estaleiros", "PiraeusHarbor", group, Vector3.zero, Quaternion.identity);

            var stoa = new MeshBuilder();
            A.Stoa(stoa, HarborStoaLength, 9f, 4.6f, 11);
            Emit(stoa, "Stoa do Mercado", "HarborStoa", group, Ground(HarborStoa), Quaternion.Euler(0f, -90f, 0f));
            var warehouses = new MeshBuilder();
            warehouses.Push(Ground(V(-106f, 14f)), Quaternion.Euler(0f, -90f, 0f));
            A.Warehouse(warehouses, 14f);
            warehouses.Pop();
            warehouses.Push(Ground(V(-70f, -44f)), Quaternion.identity);
            A.Warehouse(warehouses, 12f);
            warehouses.Pop();
            Emit(warehouses, "Armazéns", "HarborWarehouses", group, Vector3.zero, Quaternion.identity);

            // The harbour town: a regular grid of streets.
            var lots = new List<Lot>();
            bool Allowed(Vector2 p) =>
                PiraeusTown.Contains(p) && CoastDistance(p) > 6f && RectRamp(p, V(-70f, -44f), V(7f, 5f), 0.01f) >= 1f &&
                p.x > HarborStoa.x + 6f && !InLongWalls(p, 3f);
            LineStreets(new[] { 5, 6, 17, 18 }, Allowed, lots, new System.Random(4321), false);
            EmitHouses(lots, group, "Casas do Pireu", "PiraeusHouses", new System.Random(8765), PiraeusTown.center);

            // Warships at anchor in the gulf and small fishing boats at the piers (scenery outside the barriers).
            var ship = new MeshBuilder();
            A.Trireme(ship, Slot.ClothWhite);
            var shipMesh = SaveMesh(ship.ToMesh("Trireme", out int[] shipSlots), "Trireme");
            foreach (var (p, yaw) in new[] { (V(-162f, -14f), 8f), (V(-170f, -34f), -12f), (V(-158f, 22f), 25f), (V(-178f, 6f), 170f) })
            {
                var go = MeshObject("Trirreme", group, shipMesh, shipSlots, new Vector3(p.x, SeaLevel, p.y), Quaternion.Euler(0f, yaw, 0f));
                GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)0);
            }
            var boats = new MeshBuilder();
            int k = 0;
            foreach (float z in PierZ)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    if ((k++ & 1) == 1) continue;
                    boats.Push(new Vector3(PierStartX(z) - 10f - shipRng.Next(8), SeaLevel, z + s * 3.6f), Quaternion.Euler(0f, -90f + A.Range(shipRng, -8f, 8f), 0f));
                    A.FishingBoat(boats, k % 3 == 0 ? Slot.Red : Slot.Blue);
                    boats.Pop();
                }
            }
            var boatsObject = Emit(boats, "Barcos de Pesca", "FishingBoats", group, Vector3.zero, Quaternion.identity, false);
            GameObjectUtility.SetStaticEditorFlags(boatsObject, (StaticEditorFlags)0);
        }
    }
}
