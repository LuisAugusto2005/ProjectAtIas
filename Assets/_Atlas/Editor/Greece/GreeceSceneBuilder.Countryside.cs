using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEditor;
using UnityEngine;
using A = Atlas.EditorTools.Greece.GreeceArchitecture;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// The land between the places: the crossroads, olive groves, vineyards, wheat fields and farms, things along the
    /// roads, trees, rocks and ground cover; then the POI triggers and the people.
    /// </summary>
    public static partial class GreeceSceneBuilder
    {
        private static readonly Rect[] OliveGroves =
        {
            new Rect(-56f, 14f, 48f, 62f), new Rect(12f, 14f, 44f, 62f), new Rect(-60f, -42f, 46f, 30f), new Rect(14f, -72f, 58f, 50f),
            new Rect(-140f, 214f, 30f, 48f), new Rect(40f, -98f, 40f, 26f), new Rect(-108f, -108f, 30f, 26f),
        };
        private static readonly Rect[] Vineyards = { new Rect(60f, 22f, 36f, 26f), new Rect(-140f, 160f, 26f, 30f) };
        private static readonly Rect[] WheatFields = { new Rect(-62f, -76f, 38f, 22f), new Rect(30f, -158f, 22f, 24f), new Rect(-44f, -126f, 40f, 16f) };
        // Farmhouses with their threshing floor; yaw turns the front (and the yard) of the house.
        private static readonly (Vector2 p, float yaw)[] Farmsteads =
        {
            (new Vector2(78f, 60f), 180f), (new Vector2(90f, -42f), 270f), (new Vector2(-80f, -62f), 90f), (new Vector2(-122f, 204f), 90f),
        };
        private const float VineRowSpacing = 2.4f;

        private static bool InField(Vector2 p)
        {
            foreach (var r in Vineyards) if (r.Contains(p)) return true;
            foreach (var r in WheatFields) if (r.Contains(p)) return true;
            foreach (var farm in Farmsteads) if (Vector2.Distance(p, farm.p) < 10f) return true;
            return false;
        }

        /// <summary>Flattens the fields so rows of vines and wheat follow level ground.</summary>
        private static float FieldFlatten(Vector2 p)
        {
            float k = 1f;
            foreach (var r in Vineyards) k *= RectRamp(p, r.center, r.size * 0.5f, 6f);
            foreach (var r in WheatFields) k *= RectRamp(p, r.center, r.size * 0.5f, 6f);
            foreach (var farm in Farmsteads) k *= Ramp(9f, 15f, Vector2.Distance(p, farm.p));
            return k;
        }

        /// <summary>The arena mountain and the ridge with its stair.</summary>
        private static bool ArenaReserved(Vector2 p) =>
            ArenaDistance(p) < ArenaFalloff + 0.1f ||
            (p.x > ArenaStair[0].min.x - 6f && p.x < ArenaEdgeX + 2f && Mathf.Abs(p.y - ArenaStairZ) < 9f);

        private static bool BlockedForTrees(Vector2 p)
        {
            if (CoastDistanceAt(p) < 3f || RiverDistanceAt(p) < 11f) return true;
            if (Vector2.Distance(p, V(Spawn.x, Spawn.z)) < 13f || RoadDistance(p) < 4.5f) return true;
            if (InsideAthens(p, 1.05f) || InLongWalls(p, 3f)) return true;
            if (PiraeusTown.Contains(p) || (InHarbor(p) && p.x > -135f)) return true;
            if (SpartaReserved(p, 3f) || InField(p) || ArenaReserved(p)) return true;
            foreach (var village in Villages) if (Vector2.Distance(p, village.center) < 27f) return true;
            return Vector2.Distance(p, CrossroadsFountain) < 6f;
        }

        private static bool BlockedForProps(Vector2 p)
        {
            if (CoastDistanceAt(p) < 3f || RiverDistanceAt(p) < 11f || RoadDistance(p) < 2.8f) return true;
            if (InsideAthens(p, 1.03f) || InLongWalls(p, 1f) || PiraeusTown.Contains(p)) return true;
            if (SpartaReserved(p, 1f) || InField(p) || ArenaReserved(p)) return true;
            foreach (var village in Villages) if (Vector2.Distance(p, village.center) < 24f) return true;
            return false;
        }

        // ------------------------------------------------------------------ crossroads

        private static readonly Vector2 CrossroadsFountain = new Vector2(-16f, 13f);

        private static void BuildCrossroads(Transform parent)
        {
            var group = Group("Cruzamento", parent);
            var platform = new MeshBuilder();
            A.ArrivalPlatform(platform);
            Emit(platform, "Plataforma de Chegada", "ArrivalPlatform", group, Spawn, Quaternion.identity);

            var props = new MeshBuilder();
            AddProp(props, V(5.5f, 4.5f), 200f, A.Herm);
            AddProp(props, V(-5f, -6.5f), 30f, A.Horos);
            AddProp(props, V(6.5f, -6.5f), -30f, A.Horos);
            AddProp(props, CrossroadsFountain + V(5.5f, -4f), YawTo(CrossroadsFountain + V(5.5f, -4f), CrossroadsFountain) + 90f, A.Bench);
            Emit(props, "Herma e Marcos", "CrossroadsProps", group, Vector3.zero, Quaternion.identity);

            var fountain = new MeshBuilder();
            A.FountainHouse(fountain);
            Emit(fountain, "Fonte do Cruzamento", "CrossroadsFountain", group, Ground(CrossroadsFountain), Quaternion.Euler(0f, YawTo(CrossroadsFountain, V(Spawn.x, Spawn.z)), 0f));
        }

        // ------------------------------------------------------------------ farmland

        private static void BuildFarmland(Transform parent)
        {
            var group = Group("Campos", parent);
            var rng = new System.Random(311);

            // Vineyards: rows of vines on low trellises.
            for (int v = 0; v < Vineyards.Length; v++)
            {
                var r = Vineyards[v];
                var vines = new MeshBuilder();
                for (float x = r.xMin + 1.2f; x < r.xMax - 0.5f; x += VineRowSpacing)
                {
                    float z0 = r.yMin + 1f, z1 = r.yMax - 1f;
                    while (z0 < z1 && RoadDistance(V(x, z0)) < 4f) z0 += 1f;
                    while (z1 > z0 && RoadDistance(V(x, z1)) < 4f) z1 -= 1f;
                    if (z1 - z0 > 3f) A.VineRow(vines, new Vector3(x, GroundAt(V(x, (z0 + z1) * 0.5f)) - 0.05f, z0), z1 - z0, rng);
                }
                EmitVegetation(vines, "Vinhedo", "Vineyard" + v, group);
            }

            // Wheat: the first two thirds still standing, the rest cut and stacked in stooks.
            for (int w = 0; w < WheatFields.Length; w++)
            {
                var r = WheatFields[w];
                var wheat = new MeshBuilder();
                float cut = r.xMin + r.width * 0.66f;
                for (float x = r.xMin + 0.6f; x < r.xMax - 0.5f; x += 1f)
                for (float z = r.yMin + 0.6f; z < r.yMax - 0.5f; z += 1f)
                {
                    var p = V(x, z);
                    if (RoadDistance(p) < 3.8f) continue;
                    if (x < cut) A.WheatPatch(wheat, Ground(p) - Vector3.up * 0.1f, rng);
                    else if (Mathf.RoundToInt(x - r.xMin) % 4 == 2 && Mathf.RoundToInt(z - r.yMin) % 4 == 2 && rng.NextDouble() < 0.7) A.Sheaf(wheat, Ground(p), rng);
                }
                EmitVegetation(wheat, "Trigal", "WheatField" + w, group);
            }

            // Farmhouses, threshing floors, hives, jars; dry-stone walls round the fields.
            var farms = new MeshBuilder();
            for (int i = 0; i < Farmsteads.Length; i++)
            {
                var (p, yaw) = Farmsteads[i];
                farms.Push(new Vector3(p.x, MinGround(p, 4f), p.y), Quaternion.Euler(0f, yaw, 0f));
                A.CountryHouse(farms, rng);
                farms.Pop();
                var yawRot = Quaternion.Euler(0f, yaw, 0f);
                Vector2 Local(float x, float z) { var o = yawRot * new Vector3(x, 0f, z); return p + V(o.x, o.z); }
                var floorAt = Local(-9f, 4f);
                farms.Push(Ground(floorAt), Quaternion.identity);
                A.ThreshingFloor(farms, 4.5f);
                farms.Pop();
                if (i % 2 == 0) AddProp(farms, Local(8f, -2f), yaw + 180f, A.BeeHives);
                AddProp(farms, Local(6f, 6f), yaw + 40f, b => A.Cart(b, i % 2 == 1));
            }
            var walls = new MeshBuilder();
            foreach (var r in Vineyards) FieldWalls(walls, r, rng);
            foreach (var r in WheatFields) FieldWalls(walls, r, rng);
            Emit(farms, "Sítios", "Farmsteads", group, Vector3.zero, Quaternion.identity);
            Emit(walls, "Muros de Pedra Seca", "DryStoneWalls", group, Vector3.zero, Quaternion.identity);
        }

        /// <summary>Low dry-stone walls round a field, open where a road passes and at a gate on each side.</summary>
        private static void FieldWalls(MeshBuilder b, Rect r, System.Random rng)
        {
            var corners = new[] { V(r.xMin - 1f, r.yMin - 1f), V(r.xMax + 1f, r.yMin - 1f), V(r.xMax + 1f, r.yMax + 1f), V(r.xMin - 1f, r.yMax + 1f) };
            for (int s = 0; s < 4; s++)
            {
                Vector2 a = corners[s], c = corners[(s + 1) % 4];
                float length = Vector2.Distance(a, c);
                int pieces = Mathf.CeilToInt(length / 2.5f);
                int gate = pieces / 2;
                for (int k = 0; k < pieces; k++)
                {
                    if (k == gate) continue;
                    Vector2 q0 = Vector2.Lerp(a, c, k / (float)pieces), q1 = Vector2.Lerp(a, c, (k + 1f) / pieces), mid = (q0 + q1) * 0.5f;
                    if (RoadDistance(mid) < 4.5f || CoastDistanceAt(mid) < 2f) continue;
                    float h = A.Range(rng, 0.75f, 1.05f);
                    Vector2 d = q1 - q0;
                    b.Box(new Vector3(mid.x, GroundAt(mid) + h * 0.5f - 0.3f, mid.y), new Vector3(0.6f, h + 0.6f, d.magnitude + 0.1f),
                        Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)) * Quaternion.Euler(0f, 0f, A.Range(rng, -2f, 2f)), Slot.Fieldstone);
                }
            }
        }

        // ------------------------------------------------------------------ along the roads

        /// <summary>Points beside a road, every <paramref name="step"/> m on alternate sides, up to <paramref name="maxLength"/> m from its start.</summary>
        private static IEnumerable<Vector2> AlongRoad(Vector2[] road, float step, float offset, float maxLength, bool alternate = true)
        {
            float walked = 0f;
            int k = 0;
            for (int i = 0; i < road.Length - 1 && walked < maxLength; i++)
            {
                Vector2 a = road[i], c = road[i + 1], d = (c - a).normalized, side = new Vector2(-d.y, d.x);
                for (float t = step * 0.5f; t < Vector2.Distance(a, c) && walked + t < maxLength; t += step)
                {
                    if (alternate) yield return a + d * t + side * (offset * ((k++ & 1) == 0 ? 1f : -1f));
                    else { yield return a + d * t + side * offset; yield return a + d * t - side * offset; }
                }
                walked += Vector2.Distance(a, c);
            }
        }

        /// <summary>
        /// Things along the country roads, so walking from one place to the next is never empty: boundary stones,
        /// herms at the forks, wayside shrines with benches, grave markers outside the city gate, carts and jars.
        /// </summary>
        private static void BuildRoadside(Transform parent)
        {
            var group = Group("Beira das Estradas", parent);
            var b = new MeshBuilder();
            var rng = new System.Random(606);
            foreach (int r in new[] { 5, 6, 7, 8, 9, 10, 13, 15 })
            {
                foreach (var p in AlongRoad(Roads[r], 34f, 3.6f, 1000f))
                {
                    if (BlockedForProps(p) && !InLongWalls(p, 0f)) continue;
                    AddProp(b, p, YawOf(RoadDirectionAt(p)), A.Horos);
                }
            }
            // Herms where roads fork.
            foreach (var p in new[] { V(-6f, 44f), V(-8f, -48f), V(52f, -0.5f), V(-38f, 2f), V(8f, -96f), V(-34f, -94f), V(30f, -122f), V(-88f, 30f), V(72f, -11f) })
                if (!BlockedForProps(p) || InLongWalls(p, 0f)) AddProp(b, p, YawTo(p, NearestRoadPoint(p)), A.Herm);
            // Wayside shrines with a bench.
            foreach (var p in new[] { V(58f, -11f), V(-7f, -70f), V(-26f, -10f), V(36f, -96f) })
            {
                if (BlockedForProps(p)) continue;
                float yaw = YawTo(p, NearestRoadPoint(p));
                AddProp(b, p, yaw, A.WaysideShrine);
                AddProp(b, p + RoadDirectionAt(p) * 3.5f, yaw, A.Bench);
            }
            // Grave markers lining the road outside the south gate, as along the roads out of Greek cities.
            foreach (var p in AlongRoad(Roads[0], 4.5f, 5.2f, 80f, false))
            {
                if (p.y < 46f || p.y > 70f || BlockedForProps(p) && RoadDistance(p) < 4.5f) continue;
                b.Push(Ground(p), Quaternion.Euler(0f, YawTo(p, NearestRoadPoint(p)), 0f));
                A.Stele(b, rng);
                b.Pop();
            }
            // Carts and jars by the roads.
            foreach (var (p, loaded) in new[] { (V(9f, 30f), true), (V(-8f, -26f), false), (V(40f, -14f), true), (V(-10f, -132f), true), (V(-56f, 2f), false) })
                if (!BlockedForProps(p)) AddProp(b, p, YawOf(RoadDirectionAt(p)) + 10f, x => A.Cart(x, loaded));
            foreach (var p in new[] { V(-20f, 18f), V(84f, 48f), V(-72f, -54f), V(97f, -36f) })
                if (!BlockedForProps(p)) AddProp(b, p, A.Range(rng, 0f, 360f), x => { A.Pithos(x, Vector3.zero, 0.9f); A.Pithos(x, new Vector3(0.9f, 0f, 0.3f), 0.75f); });
            Emit(b, "Marcos, Hermas e Santuários", "RoadsideProps", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ vegetation

        private static void BuildCountryside(Transform parent)
        {
            var group = Group("Vegetação", parent);
            var rng = new System.Random(77);
            var olives = new[] { VegetationMesh("Olive", 101, A.OliveTree), VegetationMesh("Olive", 102, A.OliveTree), VegetationMesh("Olive", 103, A.OliveTree), VegetationMesh("Olive", 104, A.OliveTree), VegetationMesh("Olive", 105, A.OliveTree) };
            var cypresses = new[] { VegetationMesh("Cypress", 201, A.Cypress), VegetationMesh("Cypress", 202, A.Cypress), VegetationMesh("Cypress", 203, A.Cypress) };
            var pines = new[] { VegetationMesh("Pine", 251, A.Pine), VegetationMesh("Pine", 252, A.Pine), VegetationMesh("Pine", 253, A.Pine) };
            var planes = new[] { VegetationMesh("PlaneTree", 271, A.PlaneTree), VegetationMesh("PlaneTree", 272, A.PlaneTree) };
            var bushes = new[] { VegetationMesh("Bush", 301, A.Bush), VegetationMesh("Bush", 302, A.Bush), VegetationMesh("Bush", 303, A.Bush), VegetationMesh("Bush", 304, A.Bush) };
            var oleanders = new[] { VegetationMesh("Oleander", 351, A.Oleander), VegetationMesh("Oleander", 352, A.Oleander) };
            var rocks = new[] { VegetationMesh("Rock", 401, A.Rock), VegetationMesh("Rock", 402, A.Rock), VegetationMesh("Rock", 403, A.Rock), VegetationMesh("Rock", 404, A.Rock) };

            Mesh Pick(Mesh[] set) => set[rng.Next(set.Length)];
            void Tree(Transform g, Mesh[] set, string name, Vector2 p, float scale, float trunk) =>
                Plant(Pick(set), name, g, Ground(p) - Vector3.up * 0.1f, A.Range(rng, 0f, 360f), scale * A.Range(rng, 0.88f, 1.12f), trunk, 3f);

            // Olive groves: loose rows, with gaps where old trees have gone.
            var groves = Group("Oliveirais", group);
            foreach (var rect in OliveGroves)
            {
                for (float x = rect.xMin + 2f; x <= rect.xMax - 2f; x += 7f)
                for (float z = rect.yMin + 2f; z <= rect.yMax - 2f; z += 7f)
                {
                    if (rng.NextDouble() < 0.12) continue;
                    var p = V(x + A.Range(rng, -1.4f, 1.4f), z + A.Range(rng, -1.4f, 1.4f));
                    if (BlockedForTrees(p)) continue;
                    Tree(groves, olives, "Oliveira", p, 1f, 0.38f);
                }
            }

            // Cypresses: lining the roads out of the crossroads, by the grave markers, round the sanctuaries.
            var cypressGroup = Group("Ciprestes", group);
            var cypressSpots = new List<Vector2>();
            cypressSpots.AddRange(AlongRoad(Roads[0], 6f, 5.5f, 30f, false));
            cypressSpots.AddRange(AlongRoad(Roads[8], 7f, 5.5f, 40f, false));
            cypressSpots.AddRange(AlongRoad(Roads[7], 8f, 5.5f, 30f, false));
            cypressSpots.AddRange(AlongRoad(Roads[6], 8f, 5.5f, 24f, false));
            foreach (var p in AlongRoad(Roads[0], 9f, 7.5f, 80f, false)) if (p.y > 46f && p.y < 70f) cypressSpots.Add(p);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f + 0.3f;
                cypressSpots.Add(ArtemisCenter + V(6f, 0f) + new Vector2(Mathf.Cos(a) * 22f, Mathf.Sin(a) * 15f));
                if (i % 2 == 0) cypressSpots.Add(SpartaAcroCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 19f);
            }
            cypressSpots.AddRange(new[] { CrossroadsFountain + V(-5f, 3f), CrossroadsFountain + V(4f, 5f), PnyxCenter + V(-15f, 8f), PnyxCenter + V(14f, 10f) });
            foreach (var village in Villages) { cypressSpots.Add(village.center + V(13f, 12f)); cypressSpots.Add(village.center + V(-14f, -11f)); }
            foreach (var p in cypressSpots)
            {
                if (RoadDistance(p) < 3.6f || CoastDistanceAt(p) < 3f || RiverDistanceAt(p) < 11f) continue;
                bool inPlace = Vector2.Distance(p, ArtemisCenter) < 30f || Vector2.Distance(p, SpartaAcroCenter) < 24f || Vector2.Distance(p, PnyxCenter) < 20f ||
                               Vector2.Distance(p, CrossroadsFountain) < 9f || ClosestVillage(p) < 20f;
                if (!inPlace && BlockedForTrees(p) && Vector2.Distance(p, V(Spawn.x, Spawn.z)) > 9f) continue;
                Plant(Pick(cypresses), "Cipreste", cypressGroup, Ground(p) - Vector3.up * 0.1f, A.Range(rng, 0f, 360f), A.Range(rng, 0.85f, 1.1f), 0.3f, 3f);
            }

            // Plane trees give shade in the agora, by the fountain, in the villages and along the Eurotas.
            var planeGroup = Group("Plátanos", group);
            var planeSpots = new List<Vector2> { V(-58f, 206f), V(-9f, 208f), V(-58f, 236f), V(8f, 236f), CrossroadsFountain + V(-6f, -5f), SpartaSquare + V(-9f, -8f), SpartaSquare + V(9f, 9f) };
            foreach (var village in Villages) planeSpots.Add(village.center + V(4f, 6f));
            for (int i = 0; i + 1 < riverPath.Count; i += 9)
            {
                Vector2 p = riverPath[i], t = (riverPath[i + 1] - p).normalized, west = new Vector2(-t.y, t.x);
                if (west.x > 0f) west = -west;
                var q = p + west * A.Range(rng, 14f, 17f);
                if (q.y < -100f && q.y > -250f && !SpartaReserved(q, 2f) && RoadDistance(q) > 4f && !InField(q)) planeSpots.Add(q);
            }
            foreach (var p in planeSpots) Tree(planeGroup, planes, "Plátano", p, 1f, 0.5f);

            // Mediterranean pines: along the coast, over the hills and up the mountains to the edge of the terrain.
            var pineGroup = Group("Pinheiros", group);
            for (int i = 0; i < Coast.Length - 1; i++)
            {
                Vector2 a = Coast[i], c = Coast[i + 1], d = (c - a).normalized, land = new Vector2(d.y, -d.x);
                if (!OnLand(a + d + land * 4f)) land = -land;
                for (float t = 0f; t < Vector2.Distance(a, c); t += 11f)
                {
                    var p = a + d * t + land * A.Range(rng, 9f, 20f);
                    if (Mathf.Abs(p.x) > MapHalfX - 4f || p.y > MapNorth - 4f || p.y < MapSouth + 4f || BlockedForTrees(p)) continue;
                    Tree(pineGroup, pines, "Pinheiro", p, 1f, 0.35f);
                }
            }
            float half = TerrainSize * 0.5f - 4f;
            int pineCount = 0;
            for (int i = 0; i < 40000 && pineCount < 1500; i++)
            {
                var p = V(A.Range(rng, -half, half), A.Range(rng, -half, half));
                float h = GroundAt(p) - GroundY;
                if (h < 5f || h > 110f || BlockedForTrees(p)) continue;
                if (rng.NextDouble() < Mathf.InverseLerp(40f, 110f, h)) continue; // thinner up high
                float outside = Mathf.Max(Mathf.Max(Mathf.Abs(p.x) - MapHalfX, p.y - MapNorth), Mathf.Max(MapSouth - p.y, 0f));
                Plant(Pick(pines), "Pinheiro", pineGroup, Ground(p) - Vector3.up * 0.2f, A.Range(rng, 0f, 360f), A.Range(rng, 0.85f, 1.2f) * (1f + outside / 150f), 0.35f, 4f);
                pineCount++;
            }

            // Scrub: on the hills, here and there on the plain, and oleanders on the banks of the Eurotas.
            var bushGroup = Group("Arbustos", group);
            int bushCount = 0;
            for (int i = 0; i < 30000 && bushCount < 1100; i++)
            {
                var p = V(A.Range(rng, -half, half), A.Range(rng, -half, half));
                float h = GroundAt(p) - GroundY;
                if (h < -0.5f || h > 90f || BlockedForTrees(p)) continue;
                if (h < 3f && rng.NextDouble() < 0.5) continue;
                float outside = Mathf.Max(Mathf.Max(Mathf.Abs(p.x) - MapHalfX, p.y - MapNorth), Mathf.Max(MapSouth - p.y, 0f));
                Plant(Pick(bushes), "Arbusto", bushGroup, Ground(p) - Vector3.up * 0.1f, A.Range(rng, 0f, 360f), A.Range(rng, 0.7f, 1.4f) * (1f + outside / 120f), 0f, 0f);
                bushCount++;
            }
            for (int i = 0; i < riverPath.Count; i += 3)
            {
                Vector2 p = riverPath[i];
                if (p.y > -60f || p.y < MapSouth || rng.NextDouble() < 0.4) continue;
                Vector2 t = (riverPath[Mathf.Min(i + 1, riverPath.Count - 1)] - riverPath[Mathf.Max(i - 1, 0)]).normalized, n = new Vector2(-t.y, t.x);
                var q = p + n * (rng.NextDouble() < 0.5 ? 1f : -1f) * A.Range(rng, 11.5f, 14f);
                if (RoadDistance(q) < 4f || SpartaReserved(q, 0f)) continue;
                Plant(Pick(oleanders), "Loendro", bushGroup, Ground(q) - Vector3.up * 0.1f, A.Range(rng, 0f, 360f), A.Range(rng, 0.85f, 1.2f), 0f, 0f);
            }

            // Limestone boulders on the hills, under the cliffs of the Acropolis and round the arena mesa, and on the beaches.
            var rockGroup = Group("Rochas", group);
            int rockCount = 0;
            for (int i = 0; i < 6000 && rockCount < 150; i++)
            {
                var p = V(A.Range(rng, -MapHalfX + 5f, MapHalfX - 5f), A.Range(rng, MapSouth + 5f, MapNorth - 5f));
                float h = GroundAt(p) - GroundY;
                float acro = AcroDistance(p);
                bool scree = acro > 1.12f && acro < 1.5f && !(p.x < AcroCenter.x && Mathf.Abs(p.y - AcroCenter.y) < 20f) &&
                             Vector2.Distance(p, TheaterCenter) > 30f && RoadDistance(p) > 4f;
                bool mesa = ArenaDistance(p) > 1.1f && ArenaDistance(p) < 1.6f && !(p.x < ArenaCenter.x && Mathf.Abs(p.y - ArenaStairZ) < 22f);
                bool beach = CoastDistanceAt(p) > 1f && CoastDistanceAt(p) < 6f && !InHarbor(p);
                if (!scree && !mesa && !beach && !(h > 6f && !BlockedForTrees(p))) continue;
                if (RoadDistance(p) < 4.5f) continue;
                var go = Plant(Pick(rocks), "Rocha", rockGroup, Ground(p) - Vector3.up * 0.3f, A.Range(rng, 0f, 360f), A.Range(rng, 0.7f, 2.2f), 0f, 0f);
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                collider.convex = true;
                rockCount++;
            }
        }

        private static float ClosestVillage(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (var village in Villages) best = Mathf.Min(best, Vector2.Distance(p, village.center));
            return best;
        }

        /// <summary>Tufts of dry grass and patches of wild flowers over the open land, merged into a few meshes.</summary>
        private static void BuildGroundCover(Transform parent)
        {
            var group = Group("Capim e Flores", parent);
            var rng = new System.Random(808);
            const float chunk = 90f;
            int index = 0;
            for (float cx = -MapHalfX; cx < MapHalfX; cx += chunk)
            for (float cz = MapSouth; cz < MapNorth; cz += chunk)
            {
                var b = new MeshBuilder();
                for (int i = 0; i < 260; i++)
                {
                    var p = V(cx + A.Range(rng, 0f, chunk), cz + A.Range(rng, 0f, chunk));
                    float h = GroundAt(p) - GroundY;
                    if (h < -0.4f || h > 30f || RoadDistance(p) < 3.4f) continue;
                    if (BlockedForTrees(p) && !InOliveGrove(p)) continue;
                    if (terrain.terrainData.GetSteepness((p.x - TerrainOrigin.x) / TerrainSize, (p.y - TerrainOrigin.z) / TerrainSize) > 28f) continue;
                    if (rng.NextDouble() < 0.2) A.Flowers(b, Ground(p), rng);
                    else A.GrassTuft(b, Ground(p), rng);
                }
                if (b.VertexCount > 0) EmitVegetation(b, "Capim e Flores", "GroundCover" + index++, group);
            }
        }

        private static bool InOliveGrove(Vector2 p)
        {
            foreach (var r in OliveGroves) if (r.Contains(p) && !InsideAthens(p, 1.05f) && !InLongWalls(p, 2f) && RoadDistance(p) > 4f) return true;
            return false;
        }

        // ------------------------------------------------------------------ POIs and people

        private static void BuildPoiTriggers(Transform parent, Dictionary<string, PointOfInterestData> pois)
        {
            var group = Group("Pontos de Interesse", parent);
            float acropolisTop = GroundY + AcroHeight;
            Trigger(group, "POI - Oliveirais (oeste)", pois["greece_olive_grove"], new Vector3(-30f, GroundY + 2f, 45f), new Vector3(40f, 8f, 50f));
            Trigger(group, "POI - Oliveirais (leste)", pois["greece_olive_grove"], new Vector3(34f, GroundY + 2f, 45f), new Vector3(40f, 8f, 50f));
            Trigger(group, "POI - Oliveirais (sul)", pois["greece_olive_grove"], new Vector3(43f, GroundY + 2f, -47f), new Vector3(50f, 8f, 40f));
            Trigger(group, "POI - Portão Sul de Atenas", pois["athens_walls"], new Vector3(SouthGate.x, GroundY + 2f, SouthGate.y), new Vector3(20f, 8f, 10f));
            Trigger(group, "POI - Portão das Longas Muralhas", pois["athens_walls"], new Vector3(LongWallsGate.x, GroundY + 2f, LongWallsGate.y), new Vector3(20f, 8f, 14f));
            Trigger(group, "POI - Acrópole", pois["athens_acropolis"], new Vector3(-12f, acropolisTop + 2f, AcroCenter.y), new Vector3(12f, 8f, 22f));
            Trigger(group, "POI - Teatro de Dioniso", pois["athens_theater"], new Vector3(TheaterCenter.x, GroundY + 2f, TheaterCenter.y - 2f), new Vector3(20f, 8f, 16f));
            Trigger(group, "POI - Ágora", pois["athens_agora"], new Vector3(AgoraCenter.x, GroundY + 2f, AgoraCenter.y), new Vector3(AgoraSize.x - 2f, 8f, AgoraSize.y - 2f));
            Trigger(group, "POI - Pnyx", pois["athens_pnyx"], new Vector3(PnyxCenter.x, GroundY + PnyxHeight + 2f, PnyxCenter.y), new Vector3(26f, 10f, 26f));
            Trigger(group, "POI - Porto do Pireu", pois["athens_piraeus"], new Vector3(-113f, GroundY + 2f, -14f), new Vector3(14f, 8f, 44f));
            Trigger(group, "POI - Esparta", pois["sparta_villages"], new Vector3(2f, GroundY + 2f, -92f), new Vector3(40f, 8f, 14f));
            Trigger(group, "POI - Esparta (Pitane)", pois["sparta_villages"], Ground(Villages[0].center) + Vector3.up * 2f, new Vector3(40f, 8f, 40f));
            Trigger(group, "POI - Campo de Treino", pois["sparta_agoge"], Ground(AgogeCenter) + Vector3.up * 2f, new Vector3(AgogeSize.x, 8f, AgogeSize.y));
            Trigger(group, "POI - Acrópole de Esparta", pois["sparta_acropolis"], new Vector3(SpartaAcroCenter.x, GroundY + SpartaAcroHeight + 2f, SpartaAcroCenter.y), new Vector3(28f, 10f, 28f));
            Trigger(group, "POI - Santuário de Ártemis Órtia", pois["sparta_artemis_orthia"], Ground(ArtemisCenter + V(7f, 0f)) + Vector3.up * 2f, new Vector3(32f, 8f, 24f));

            // The hub: four boxes a few steps out on the four roads, so leaving the platform any way reaches it.
            Trigger(group, "POI - Cruzamento (norte)", pois["greece_crossroads"], Ground(V(0.5f, 13f)) + Vector3.up * 2f, new Vector3(16f, 8f, 4f));
            Trigger(group, "POI - Cruzamento (sul)", pois["greece_crossroads"], Ground(V(0.5f, -15f)) + Vector3.up * 2f, new Vector3(16f, 8f, 4f));
            Trigger(group, "POI - Cruzamento (oeste)", pois["greece_crossroads"], Ground(V(-13f, -1f)) + Vector3.up * 2f, new Vector3(4f, 8f, 16f));
            Trigger(group, "POI - Cruzamento (leste)", pois["greece_crossroads"], Ground(V(14f, -2f)) + Vector3.up * 2f, new Vector3(4f, 8f, 16f));
            // The Viajante's escort: the road north where it enters the olive groves (the POI only counts during the escort).
            Trigger(group, "POI - Caminho dos Oliveirais", pois["greece_olive_path"], Ground(V(0.5f, 30f)) + Vector3.up * 2f, new Vector3(30f, 8f, 8f));
            Trigger(group, "POI - Estrada da Montanha", pois["greece_mountain_road"], Ground(V(72f, -6f)) + Vector3.up * 2f, new Vector3(10f, 8f, 16f));
            Trigger(group, "POI - Templo em Ruínas", pois["greece_temple_ruins"],
                new Vector3(ArenaEdgeX + 8f, GroundY + ArenaHeight + 2f, ArenaStairZ), new Vector3(16f, 8f, 26f));
        }

        private static void Trigger(Transform parent, string name, PointOfInterestData data, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var trigger = go.AddComponent<PointOfInterestTrigger>();
            SetReference(trigger, "data", data);
        }

        private static void BuildNpcs(Transform parent, DialogueAsset potter, DialogueAsset spartanGirl)
        {
            var group = Group("NPCs", parent);
            Character(group, "Oleiro", V(-53f, 233f), 120f, Slot.ClothOchre, potter);
            Character(group, "Jovem Espartana", V(-26f, -150f), 200f, Slot.ClothRed, spartanGirl);

            float acropolis = GroundY + AcroHeight;
            Vector2 lwOut = LongWallsGate + AthensNormal(LongWallsGate) * 5f, lwTangent = new Vector2(AthensNormal(LongWallsGate).y, -AthensNormal(LongWallsGate).x);
            float lwYaw = YawOf(AthensNormal(LongWallsGate));
            var residents = new (string name, Vector2 p, float yaw, int cloth, float y)[]
            {
                // Athens: agora, gates, theater, Acropolis, Pnyx, streets.
                ("Cidadão", V(-44f, 222f), 200f, Slot.ClothWhite, float.NaN),
                ("Cidadã", V(-40f, 228f), 30f, Slot.ClothBlue, float.NaN),
                ("Cidadão", V(-28f, 216f), 120f, Slot.ClothWhite, float.NaN),
                ("Mercador", V(-50.6f, 213f), 90f, Slot.ClothOchre, float.NaN),
                ("Mercadora", V(-50.6f, 225f), 90f, Slot.ClothRed, float.NaN),
                ("Mercador", V(-17.4f, 220f), 270f, Slot.ClothBlue, float.NaN),
                ("Filósofo", V(-34f, 212.6f), 0f, Slot.ClothWhite, float.NaN),
                ("Jovem", V(-32.8f, 215f), 200f, Slot.ClothBlue, float.NaN),
                ("Jovem", V(-35.6f, 215.2f), 160f, Slot.ClothOchre, float.NaN),
                ("Aguadeira", V(-22f, 234.5f), 180f, Slot.ClothRed, float.NaN),
                ("Aprendiz de Oleiro", V(-57f, 224f), 110f, Slot.ClothOchre, float.NaN),
                ("Guarda", SouthGate + V(-3.3f, -4f), 180f, Slot.ClothBlue, float.NaN),
                ("Guarda", SouthGate + V(3.3f, -4f), 180f, Slot.ClothBlue, float.NaN),
                ("Guarda", lwOut + lwTangent * 3.3f, lwYaw, Slot.ClothBlue, float.NaN),
                ("Guarda", lwOut - lwTangent * 3.3f, lwYaw, Slot.ClothBlue, float.NaN),
                ("Ator", TheaterCenter + V(0f, -3f), 0f, Slot.ClothWhite, float.NaN),
                ("Ator", TheaterCenter + V(3f, -4f), 330f, Slot.ClothRed, float.NaN),
                ("Cidadã", TheaterCenter + V(8f, 12.5f), 200f, Slot.ClothOchre, float.NaN),
                ("Sacerdotisa", V(48f, 181f), 90f, Slot.ClothWhite, acropolis),
                ("Visitante", V(2f, 168f), 90f, Slot.ClothBlue, acropolis),
                ("Visitante", V(22f, 176f), 180f, Slot.ClothOchre, acropolis),
                ("Orador", V(PnyxCenter.x, PnyxCenter.y - 8.4f), 0f, Slot.ClothWhite, GroundY + PnyxHeight + 1f),
                ("Cidadão", PnyxCenter + V(-4f, 5f), 180f, Slot.ClothWhite, float.NaN),
                ("Cidadão", PnyxCenter + V(4f, 6f), 190f, Slot.ClothOchre, float.NaN),
                ("Cidadão", PnyxCenter + V(0f, 9f), 175f, Slot.ClothBlue, float.NaN),
                ("Cidadão", PnyxCenter + V(-7f, 2f), 150f, Slot.ClothWhite, float.NaN),
                ("Cidadã", V(70f, 112f), 30f, Slot.ClothRed, float.NaN),
                ("Cidadão", V(84f, 150f), 0f, Slot.ClothWhite, float.NaN),
                ("Cidadão", V(40f, 221f), 270f, Slot.ClothOchre, float.NaN),
                // Piraeus.
                ("Marinheiro", V(-114f, -20f), 270f, Slot.ClothOchre, float.NaN),
                ("Marinheiro", V(-113f, -12f), 240f, Slot.ClothBlue, float.NaN),
                ("Pescador", V(PierStartX(-16f) - 12f, -16.8f), 270f, Slot.ClothBlue, GroundY - 0.1f),
                ("Mercador", V(-110f, -4f), 90f, Slot.ClothOchre, float.NaN),
                ("Estivador", V(-112f, -24.5f), 0f, Slot.ClothWhite, float.NaN),
                ("Construtor Naval", V(-104f, -44f), 270f, Slot.ClothOchre, float.NaN),
                // The countryside.
                ("Viajante", CrossroadsFountain + V(3f, -4.5f), 300f, Slot.ClothBlue, float.NaN),
                ("Colhedor de Azeitonas", V(-30f, 41f), 60f, Slot.ClothOchre, float.NaN),
                ("Colhedora de Azeitonas", V(31f, 52f), 250f, Slot.ClothRed, float.NaN),
                ("Colhedor de Azeitonas", V(45f, -38f), 120f, Slot.ClothWhite, float.NaN),
                ("Camponês", Farmsteads[0].p + V(-8f, -4f), 160f, Slot.ClothOchre, float.NaN),
                ("Camponesa", V(Vineyards[0].xMin + 1.2f + VineRowSpacing * 3.5f, 35f), 0f, Slot.ClothRed, float.NaN),
                ("Ceifeiro", V(WheatFields[0].xMin + WheatFields[0].width * 0.7f, -66f), 270f, Slot.ClothWhite, float.NaN),
                ("Camponês", Farmsteads[2].p + V(6f, 2f), 90f, Slot.ClothOchre, float.NaN),
                ("Pastor", V(98f, 10f), 230f, Slot.ClothWhite, float.NaN),
                // Sparta: training ground, mess hall, square, villages, sanctuaries.
                ("Instrutor", V(-18f, -140f), 90f, Slot.ClothRed, float.NaN),
                ("Espartano", V(-10f, -137f), 270f, Slot.ClothRed, float.NaN),
                ("Espartano", V(-10f, -140f), 270f, Slot.ClothRed, float.NaN),
                ("Espartano", V(-10f, -143f), 270f, Slot.ClothRed, float.NaN),
                ("Espartano", V(-7f, -138.5f), 270f, Slot.ClothRed, float.NaN),
                ("Espartano", V(-7f, -141.5f), 270f, Slot.ClothRed, float.NaN),
                ("Menino", V(-36f, -150f), 0f, Slot.ClothOchre, float.NaN),
                ("Menino", V(-34f, -154f), 10f, Slot.ClothOchre, float.NaN),
                ("Menino", V(5f, -151f), 90f, Slot.ClothWhite, float.NaN),
                ("Menino", V(7f, -151f), 270f, Slot.ClothWhite, float.NaN),
                ("Espartano", V(32f, -110f), 0f, Slot.ClothRed, float.NaN),
                ("Espartano", V(48f, -110f), 20f, Slot.ClothRed, float.NaN),
                ("Espartana", SpartaSquare + V(-4f, -2f), 150f, Slot.ClothWhite, float.NaN),
                ("Espartano", SpartaSquare + V(4f, 2f), 220f, Slot.ClothRed, float.NaN),
                ("Mercadora", SpartaSquare + V(-8.2f, 4f), 90f, Slot.ClothOchre, float.NaN),
                ("Espartana", Villages[0].center + V(1.4f, 0f), 270f, Slot.ClothBlue, float.NaN),
                ("Espartano", Villages[1].center + V(-3f, 3f), 45f, Slot.ClothRed, float.NaN),
                ("Espartana", Villages[2].center + V(1.4f, 0.4f), 270f, Slot.ClothWhite, float.NaN),
                ("Espartano", Villages[3].center + V(-2f, 4f), 200f, Slot.ClothRed, float.NaN),
                ("Sacerdotisa", ArtemisCenter + V(13f, 0f), 90f, Slot.ClothWhite, float.NaN),
                ("Devota", ArtemisCenter + V(14f, -6f), 0f, Slot.ClothBlue, float.NaN),
                ("Devoto", ArtemisCenter + V(15f, 7f), 180f, Slot.ClothOchre, float.NaN),
                ("Guarda", SpartaAcroCenter + V(13f, 4f), 90f, Slot.ClothRed, GroundY + SpartaAcroHeight),
                ("Sacerdotisa", SpartaAcroCenter + V(10f, -3f), 90f, Slot.ClothWhite, GroundY + SpartaAcroHeight),
            };
            foreach (var r in residents)
            {
                var position = Ground(r.p);
                if (!float.IsNaN(r.y)) position.y = r.y;
                Character(group, r.name, r.p, r.yaw, r.cloth, null, position);
            }
        }

        private static void Character(Transform parent, string name, Vector2 p, float yaw, int cloth, DialogueAsset dialogue, Vector3? exact = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(exact ?? Ground(p), Quaternion.Euler(0f, yaw, 0f));
            if (dialogue != null) root.AddComponent<NpcDialogue>().dialogue = dialogue; // RequireComponent adds the capsule
            if (!root.TryGetComponent(out CapsuleCollider capsule)) capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.12f, 0f);
            capsule.height = 2f;
            capsule.radius = 0.4f;

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterModelPath);
            if (model == null) return;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.name = "Animated Model";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            if (!visual.TryGetComponent(out Animator animator)) animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(IdleControllerPath);
            animator.applyRootMotion = false;
            visual.AddComponent<AnimatorRandomStart>();
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = palette[cloth];
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        }
    }
}
