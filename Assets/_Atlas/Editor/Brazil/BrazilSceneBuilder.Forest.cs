using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEditor;
using UnityEngine;
using A = Atlas.EditorTools.Brazil.BrazilArchitecture;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>The forest (terrain trees), the ground cover and water plants, the POI triggers and the people.</summary>
    public static partial class BrazilSceneBuilder
    {
        /// <summary>Inside the playable area, plus a margin.</summary>
        private static bool InsidePlay(Vector2 p, float margin) =>
            Mathf.Abs(p.x) < MapHalfX + margin && p.y < MapNorth + margin && p.y > MapSouth - margin;

        private static float Outside(Vector2 p) =>
            Mathf.Max(Mathf.Max(Mathf.Abs(p.x) - MapHalfX, p.y - MapNorth), Mathf.Max(MapSouth - p.y, 0f));

        private static bool BlockedForTrees(Vector2 p, float margin)
        {
            if (InWater(p, 1.5f + margin * 0.3f)) return true;
            if (ClearingWeight(p) > 0.3f) return true;
            if (RoadDistance(p) < 2.6f + margin * 0.4f) return true;
            if (Vector2.Distance(p, CraterCenter) < RimRadius + 2f + margin * 0.5f) return true;
            if (Vector2.Distance(p, PedraCenter) < PedraTopRadius + 3f) return true;
            if (p.x < PedraRampStartX + 3f && p.x > PedraCenter.x && Mathf.Abs(p.y - PedraCenter.y) < 6f) return true;
            if (p.y > FallsCliffZ0 - 5f && p.y < FallsCliffZ1 + 3f && p.x > -210f && p.x < -55f) return true;
            // On the ranges past the barriers trees climb steeper slopes, so the backdrop reads as forest.
            return Steepness(p) > (InsidePlay(p, 0f) ? 42f : 52f);
        }

        /// <summary>Where only low plants may grow: round the rock lookout and along its ramp, so the view stays open.</summary>
        private static bool BlockedForTallTrees(Vector2 p) =>
            Vector2.Distance(p, PedraCenter) < PedraFoot + 8f ||
            (p.x < PedraRampStartX + 6f && p.x > PedraCenter.x && Mathf.Abs(p.y - PedraCenter.y) < 14f);

        private static void BuildForest(Transform parent)
        {
            var rng = new System.Random(1500);
            var prototypes = new List<TreePrototype>();
            var instances = new List<TreeInstance>();
            int Proto(Mesh mesh, float trunk, float trunkHeight)
            {
                prototypes.Add(new TreePrototype { prefab = TreePrefab(mesh, mesh.name, trunk, trunkHeight) });
                return prototypes.Count - 1;
            }
            int[] Set(string kind, int seed, int count, System.Action<MeshBuilder, int> recipe, float trunk, float trunkHeight)
            {
                var result = new int[count];
                for (int i = 0; i < count; i++) result[i] = Proto(VegetationMesh(kind, seed + i, recipe), trunk, trunkHeight);
                return result;
            }
            var giants = Set("GiantTree", 11, 4, A.GiantTree, 0.85f, 6f);
            var canopy = Set("CanopyTree", 21, 4, A.CanopyTree, 0.35f, 4f);
            var palms = Set("Palm", 31, 3, A.Palm, 0.18f, 4f);
            var treeFerns = Set("TreeFern", 41, 2, A.TreeFern, 0.25f, 3f);
            var embaubas = Set("Embauba", 51, 2, A.Embauba, 0.2f, 4f);
            var ipesYellow = Set("IpeYellow", 61, 2, (b, s) => A.Ipe(b, s, true), 0.4f, 4f);
            var ipesPink = Set("IpePink", 71, 2, (b, s) => A.Ipe(b, s, false), 0.4f, 4f);
            var shrubs = Set("Shrub", 81, 3, A.Shrub, 0f, 0f);

            var trunks = new SpatialSet(8f);
            void Add(int[] set, Vector2 p, float scale)
            {
                instances.Add(new TreeInstance
                {
                    prototypeIndex = set[rng.Next(set.Length)],
                    position = new Vector3((p.x - TerrainOrigin.x) / TerrainSize, 0f, (p.y - TerrainOrigin.z) / TerrainSize),
                    widthScale = scale,
                    heightScale = scale * A.Range(rng, 0.92f, 1.08f),
                    rotation = A.Range(rng, 0f, Mathf.PI * 2f),
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }
            float half = TerrainSize * 0.5f - 3f;

            // Emergent giants everywhere (bigger past the barriers, where they are only the forest on the ranges).
            for (float x = -half; x <= half; x += 14f)
            for (float z = -half; z <= half; z += 14f)
            {
                var p = V(x + A.Range(rng, -5f, 5f), z + A.Range(rng, -5f, 5f));
                if (rng.NextDouble() < 0.22 || BlockedForTrees(p, 5f) || BlockedForTallTrees(p)) continue;
                Add(giants, p, A.Range(rng, 0.85f, 1.15f) * (1f + Outside(p) / 150f));
                trunks.Add(p, 5.5f);
            }
            // Middle storey, palms, tree ferns and shrubs: in and near the playable area.
            for (float x = -MapHalfX - 40f; x <= MapHalfX + 40f; x += 8f)
            for (float z = MapSouth - 40f; z <= MapNorth + 40f; z += 8f)
            {
                var p = V(x + A.Range(rng, -3f, 3f), z + A.Range(rng, -3f, 3f));
                if (rng.NextDouble() < 0.28 || BlockedForTrees(p, 2f) || BlockedForTallTrees(p) || trunks.Near(p, 0f)) continue;
                Add(canopy, p, A.Range(rng, 0.85f, 1.2f));
                trunks.Add(p, 3f);
            }
            for (float x = -MapHalfX - 30f; x <= MapHalfX + 30f; x += 6.5f)
            for (float z = MapSouth - 30f; z <= MapNorth + 30f; z += 6.5f)
            {
                var p = V(x + A.Range(rng, -2.5f, 2.5f), z + A.Range(rng, -2.5f, 2.5f));
                if (rng.NextDouble() < 0.6 || BlockedForTrees(p, 0f) || trunks.Near(p, 0f)) continue;
                Add(palms, p, A.Range(rng, 0.85f, 1.15f));
                trunks.Add(p, 1.6f);
            }
            for (float x = -MapHalfX; x <= MapHalfX; x += 7f)
            for (float z = MapSouth; z <= MapNorth; z += 7f)
            {
                var p = V(x + A.Range(rng, -3f, 3f), z + A.Range(rng, -3f, 3f));
                if (rng.NextDouble() < 0.78 || BlockedForTrees(p, 0f) || trunks.Near(p, 0f) || GroundAt(p) - GroundY > 40f) continue;
                Add(treeFerns, p, A.Range(rng, 0.85f, 1.2f));
                trunks.Add(p, 1.2f);
            }
            for (float x = -MapHalfX - 10f; x <= MapHalfX + 10f; x += 4.5f)
            for (float z = MapSouth - 10f; z <= MapNorth + 10f; z += 4.5f)
            {
                var p = V(x + A.Range(rng, -2f, 2f), z + A.Range(rng, -2f, 2f));
                if (rng.NextDouble() < 0.62 || BlockedForTrees(p, -1f) || trunks.Near(p, -0.5f)) continue;
                Add(shrubs, p, A.Range(rng, 0.8f, 1.4f));
            }
            // Embaúbas grow where the forest opens: round the clearings and along the trails. Ipês in flower here and there.
            var openings = new (Vector2 c, float r)[]
            {
                (V(Spawn.x, Spawn.z), 22f), (VillageCenter, PalisadeRadius + 8f), (RocaCenter, RocaRadius + 4f), (CanoeLanding, 13f),
                (FishingCamp, 13f), (GroveCenter, GroveRadius + 4f), (CraterCenter, LipRadius - 4f),
            };
            foreach (var (c, r) in openings)
            {
                int count = Mathf.CeilToInt(2f * Mathf.PI * r / 11f);
                for (int i = 0; i < count; i++)
                {
                    var p = c + Dir(i * 360f / count + A.Range(rng, -8f, 8f)) * (r + A.Range(rng, 4f, 10f));
                    if (rng.NextDouble() < 0.35 || BlockedForTrees(p, 0f) || trunks.Near(p, 0f)) continue;
                    Add(embaubas, p, A.Range(rng, 0.9f, 1.15f));
                    trunks.Add(p, 2f);
                }
            }
            int ipes = 0;
            for (int i = 0; i < 4000 && ipes < 34; i++)
            {
                var p = V(A.Range(rng, -MapHalfX, MapHalfX), A.Range(rng, MapSouth, MapNorth));
                bool edge = RoadDistance(p) < 12f || ClearingWeight(p) > 0.01f;
                if (!edge || BlockedForTrees(p, 1f) || trunks.Near(p, 0.5f)) continue;
                Add(rng.NextDouble() < 0.55 ? ipesYellow : ipesPink, p, A.Range(rng, 0.95f, 1.2f));
                trunks.Add(p, 3f);
                ipes++;
            }

            var data = terrain.terrainData;
            data.treePrototypes = prototypes.ToArray();
            data.SetTreeInstances(instances.ToArray(), true);
            data.RefreshPrototypes();
            EditorUtility.SetDirty(data);

            // A few giants placed by hand as scene objects, as landmarks: by the arrival and at the village gates.
            var landmarks = Group("Árvores Marcantes", parent);
            var giantMesh = VegetationMesh("LandmarkTree", 99, A.GiantTree);
            foreach (var p in new[] { V(-19f, -14f), V(22f, 16f), AroundPlaza(270f, PalisadeRadius + 13f) + V(-10f, 0f), AroundPlaza(180f, PalisadeRadius + 12f) + V(0f, 9f) })
                Plant(giantMesh, "Jequitibá", landmarks, Ground(p) - Vector3.up * 0.3f, A.Range(rng, 0f, 360f), 1.25f, 1.05f, 7f);

            // Granite boulders, some mossy, with colliders.
            var rockGroup = Group("Rochas", parent);
            var rocks = new[] { VegetationMesh("Rock", 101, A.Rock), VegetationMesh("Rock", 102, A.Rock), VegetationMesh("Rock", 103, A.Rock), VegetationMesh("Rock", 104, A.Rock) };
            int placed = 0;
            for (int i = 0; i < 6000 && placed < 140; i++)
            {
                var p = V(A.Range(rng, -MapHalfX + 4f, MapHalfX - 4f), A.Range(rng, MapSouth + 4f, MapNorth - 4f));
                bool bank = RiverDistanceAt(p) > 9.5f && RiverDistanceAt(p) < 13f;
                bool falls = Vector2.Distance(p, FallsPool) < FallsPoolRadius + 7f && Vector2.Distance(p, FallsPool) > FallsPoolRadius + 1f;
                bool forest = !BlockedForTrees(p, 0f) && rng.NextDouble() < 0.35;
                if (!(bank || falls || forest) || RoadDistance(p) < 4f || Vector2.Distance(p, CraterCenter) < LipRadius + 2f) continue;
                if (Vector2.Distance(p, V(BridgeEastX, BridgeZ)) < 8f || Vector2.Distance(p, V(BridgeWestX, BridgeZ)) < 8f) continue;
                if (Vector2.Distance(p, CanoeLanding) < 14f || Vector2.Distance(p, FishingCamp) < 14f) continue;
                var go = Plant(rocks[rng.Next(rocks.Length)], "Rocha", rockGroup, Ground(p) - Vector3.up * 0.3f, A.Range(rng, 0f, 360f), A.Range(rng, 0.7f, 2f), 0f, 0f);
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                collider.convex = true;
                placed++;
            }
        }

        /// <summary>Points with a keep-out radius each, on a coarse grid, for spacing trunks.</summary>
        private sealed class SpatialSet
        {
            private readonly float cell;
            private readonly Dictionary<(int, int), List<(Vector2 p, float r)>> cells = new Dictionary<(int, int), List<(Vector2, float)>>();

            public SpatialSet(float cell) => this.cell = cell;

            public void Add(Vector2 p, float radius)
            {
                var key = (Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell));
                if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<(Vector2, float)>();
                list.Add((p, radius));
            }

            /// <summary>True if <paramref name="p"/> is within any stored point's radius (plus <paramref name="extra"/>).</summary>
            public bool Near(Vector2 p, float extra)
            {
                int cx = Mathf.FloorToInt(p.x / cell), cz = Mathf.FloorToInt(p.y / cell);
                for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (!cells.TryGetValue((cx + dx, cz + dz), out var list)) continue;
                    foreach (var (q, r) in list)
                        if ((q - p).sqrMagnitude < (r + extra) * (r + extra)) return true;
                }
                return false;
            }
        }

        // ------------------------------------------------------------------ ground cover

        /// <summary>Ferns, bromeliads, heliconias and grass over the forest floor and the clearings; water plants on the lagoon.</summary>
        private static void BuildGroundCover(Transform parent)
        {
            var group = Group("Sub-bosque", parent);
            var rng = new System.Random(303);
            const float chunk = 70f;
            int index = 0;
            for (float cx = -MapHalfX - 10f; cx < MapHalfX + 10f; cx += chunk)
            for (float cz = MapSouth - 10f; cz < MapNorth + 10f; cz += chunk)
            {
                var b = new MeshBuilder();
                for (int i = 0; i < 300; i++)
                {
                    var p = V(cx + A.Range(rng, 0f, chunk), cz + A.Range(rng, 0f, chunk));
                    if (InWater(p, 0.5f) || RoadDistance(p) < 2.2f || Steepness(p) > 36f) continue;
                    if (Vector2.Distance(p, CraterCenter) < LipRadius - 2f || Vector2.Distance(p, VillageCenter) < PlazaRadius + 2f) continue;
                    if (Vector2.Distance(p, RocaCenter) < RocaRadius || Vector2.Distance(p, V(Spawn.x, Spawn.z)) < 8f) continue;
                    if (NearMaloca(p) || Vector2.Distance(p, FlourHouseSpot) < 7f) continue;
                    var g = Ground(p);
                    if (ClearingWeight(p) > 0.5f)
                    {
                        if (rng.NextDouble() < 0.5) A.GrassTuft(b, g, rng);
                        continue;
                    }
                    double roll = rng.NextDouble();
                    if (roll < 0.45) A.Fern(b, g, rng);
                    else if (roll < 0.62) A.Bromeliad(b, g, rng);
                    else if (roll < 0.74) A.Heliconia(b, g, rng);
                    else A.GrassTuft(b, g, rng);
                }
                if (b.VertexCount > 0) EmitVegetation(b, "Sub-bosque", "GroundCover" + index++, group);
            }

            var water = new MeshBuilder();
            for (int i = 0; i < 160; i++)
            {
                var p = LagoonCenter + Dir(A.Range(rng, 0f, 360f)) * A.Range(rng, 6f, LagoonRadius + 2f);
                if (LagoonDistance(p) > -1.5f) continue;
                if (Vector2.Distance(p, V(-98f, -55f)) < 8f) continue; // open water by the camp's canoes
                A.Aguape(water, new Vector3(p.x, WaterLevel, p.y), rng);
            }
            for (int i = 0; i < riverPath.Count; i += 4)
            {
                if (rng.NextDouble() < 0.5) continue;
                Vector2 p = riverPath[i], t = (riverPath[Mathf.Min(i + 1, riverPath.Count - 1)] - riverPath[Mathf.Max(i - 1, 0)]).normalized;
                var q = p + new Vector2(-t.y, t.x) * (rng.NextDouble() < 0.5 ? 1f : -1f) * A.Range(rng, 8f, 10f);
                if (!InsidePlay(q, 0f) || RoadDistance(q) < 4f || Vector2.Distance(q, CanoeLanding) < 12f || Mathf.Abs(q.y - BridgeZ) < 6f) continue;
                A.Reeds(water, Ground(q), rng);
            }
            for (int i = 0; i < 60; i++)
            {
                var p = LagoonCenter + Dir(A.Range(rng, 0f, 360f)) * (LagoonRadius + A.Range(rng, -1f, 3f));
                if (Vector2.Distance(p, FishingCamp) < 12f || RoadDistance(p) < 4f) continue;
                A.Reeds(water, Ground(p), rng);
            }
            EmitVegetation(water, "Aguapés e Taboas", "WaterPlants", group);
        }

        private static bool NearMaloca(Vector2 p)
        {
            foreach (float a in MalocaAngles)
                if (Vector2.Distance(p, AroundPlaza(a, MalocaRing)) < MalocaLength * 0.5f + MalocaWidth * 0.5f + 1f) return true;
            return false;
        }

        // ------------------------------------------------------------------ POIs and people

        private static void BuildPoiTriggers(Transform parent, Dictionary<string, PointOfInterestData> pois)
        {
            var group = Group("Pontos de Interesse", parent);
            void T(string name, string id, Vector3 center, Vector3 size) => Trigger(group, name, pois[id], center, size);
            T("POI - Mata Atlântica (trilha oeste)", "brazil_mata_atlantica", Ground(V(-36f, 11f)) + Vector3.up * 2f, new Vector3(12f, 8f, 12f));
            T("POI - Mata Atlântica (trilha sudeste)", "brazil_mata_atlantica", Ground(V(30f, -22f)) + Vector3.up * 2f, new Vector3(12f, 8f, 12f));
            T("POI - Mata Atlântica (mirante)", "brazil_mata_atlantica", new Vector3(PedraCenter.x, GroundY + PedraTop + 2f, PedraCenter.y), new Vector3(14f, 8f, 14f));
            T("POI - Entrada da Aldeia", "brazil_povos_tupi", Ground(AroundPlaza(270f, PalisadeRadius)) + Vector3.up * 2f, new Vector3(14f, 8f, 10f));
            T("POI - Portão Oeste da Aldeia", "brazil_povos_tupi", Ground(AroundPlaza(180f, PalisadeRadius)) + Vector3.up * 2f, new Vector3(10f, 8f, 14f));
            T("POI - Portão Leste da Aldeia", "brazil_povos_tupi", Ground(AroundPlaza(0f, PalisadeRadius)) + Vector3.up * 2f, new Vector3(10f, 8f, 14f));
            T("POI - Praça da Aldeia", "brazil_aldeia", Ground(VillageCenter) + Vector3.up * 2f, new Vector3(28f, 8f, 28f));
            T("POI - Pintura e Cerâmica", "brazil_pintura", Ground(ArtisanSpot) + Vector3.up * 2f, new Vector3(8f, 8f, 8f));
            T("POI - Roda do Ancião", "brazil_lingua_tupi", Ground(ElderSpot) + Vector3.up * 2f, new Vector3(8f, 8f, 8f));
            T("POI - Roça de Mandioca", "brazil_roca", Ground(RocaCenter) + Vector3.up * 2f, new Vector3(56f, 10f, 56f));
            T("POI - Porto de Canoas", "brazil_rio", Ground(CanoeLanding) + Vector3.up * 2f, new Vector3(16f, 8f, 18f));
            T("POI - Acampamento de Pesca", "brazil_rede", Ground(FishingCamp) + Vector3.up * 2f, new Vector3(18f, 8f, 18f));
            T("POI - Bosque de Pau-Brasil", "brazil_pau_brasil", Ground(GroveCenter) + Vector3.up * 2f, new Vector3(30f, 8f, 30f));
            T("POI - Cachoeira", "brazil_cachoeira", Ground(FallsPool + V(8f, -14f)) + Vector3.up * 2f, new Vector3(26f, 8f, 16f));
            T("POI - Cratera de Tupã", "brazil_tupa", new Vector3(CraterCenter.x, GroundY + RimHeight + 2f, CraterCenter.y + RimRadius + 6f), new Vector3(22f, 8f, 12f));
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

        private static void BuildNpcs(Transform parent, Dictionary<string, DialogueAsset> dialogues)
        {
            var group = Group("NPCs", parent);
            void Talker(string name, Vector2 p, Vector2 look, int cloth, string key) => Character(group, name, p, YawTo(p, look), cloth, dialogues[key]);
            Talker("Morubixaba", AroundPlaza(250f, 6.6f), VillageCenter, BSlot.Urucum, "Chief");
            Talker("Pajé", ShamanSpot, VillageCenter, BSlot.Jenipapo, "Shaman");
            Talker("Artesã", ArtisanSpot + Dir(160f) * 1.4f, VillageCenter, BSlot.Skin, "Artisan");
            Talker("Ancião", ElderSpot + Dir(60f) * 2.3f, ElderSpot, BSlot.SkinDark, "Elder");
            Talker("Agricultora", FlourHouseSpot + V(-6f, -4f), FlourHouseSpot, BSlot.Skin, "Farmer");
            Talker("Pescador", FishingCamp + V(-4f, -1.5f), LagoonCenter, BSlot.SkinDark, "Fisherman");

            var residents = new (string name, Vector2 p, Vector2 look, int cloth, float y, float scale)[]
            {
                // Village: round the fire, at the pounding and the jars, by the houses, children at play.
                ("Morador", AroundPlaza(80f, 6.8f), VillageCenter, BSlot.SkinDark, float.NaN, 1f),
                ("Moradora", AroundPlaza(140f, 7f), VillageCenter, BSlot.Skin, float.NaN, 1f),
                ("Moradora", AroundPlaza(300f, 24.4f), AroundPlaza(300f, 26f), BSlot.Skin, float.NaN, 1f),
                ("Moradora", AroundPlaza(306f, 29f), AroundPlaza(306f, 27.5f), BSlot.Urucum, float.NaN, 1f),
                ("Moradora", AroundPlaza(338f, 25f), AroundPlaza(338f, 27.5f), BSlot.SkinDark, float.NaN, 1f),
                ("Morador", AroundPlaza(112f, 28f), AroundPlaza(112f, 30f), BSlot.Urucum, float.NaN, 1f),
                ("Moradora", AroundPlaza(200f, 27f), VillageCenter, BSlot.Skin, float.NaN, 1f),
                ("Morador", AroundPlaza(35f, 31.5f), VillageCenter, BSlot.SkinDark, float.NaN, 1f),
                ("Moradora", AroundPlaza(145f, 31.5f), VillageCenter, BSlot.Skin, float.NaN, 1f),
                ("Morador", AroundPlaza(225f, 31.5f), VillageCenter, BSlot.Jenipapo, float.NaN, 1f),
                ("Moradora", AroundPlaza(315f, 31.5f), VillageCenter, BSlot.Skin, float.NaN, 1f),
                ("Criança", ElderSpot + Dir(180f) * 2.2f, ElderSpot, BSlot.Skin, float.NaN, 0.68f),
                ("Criança", ElderSpot + Dir(240f) * 2.2f, ElderSpot, BSlot.SkinDark, float.NaN, 0.62f),
                ("Criança", AroundPlaza(190f, 12f), AroundPlaza(160f, 14f), BSlot.Skin, float.NaN, 0.65f),
                ("Criança", AroundPlaza(160f, 14f), AroundPlaza(190f, 12f), BSlot.Urucum, float.NaN, 0.7f),
                ("Moradora", ArtisanSpot + Dir(250f) * 1.8f, ArtisanSpot, BSlot.Urucum, float.NaN, 1f),
                // The field and the flour house.
                ("Agricultora", RocaCenter + V(-6f, 10f), RocaCenter + V(-6f, 20f), BSlot.Skin, float.NaN, 1f),
                ("Agricultora", RocaCenter + V(12f, -8f), RocaCenter + V(12f, 2f), BSlot.SkinDark, float.NaN, 1f),
                ("Agricultor", RocaCenter + V(18f, 14f), RocaCenter, BSlot.Urucum, float.NaN, 1f),
                ("Agricultora", FlourHouseSpot + V(1.5f, 4.5f), FlourHouseSpot, BSlot.Skin, float.NaN, 1f),
                // River, lagoon, falls.
                ("Pescador", V(-82f, 103f), V(-92f, 103f), BSlot.SkinDark, WaterLevel + 0.12f, 1f),
                ("Canoeiro", V(-65.5f, 113.5f), V(-66f, 116f), BSlot.Urucum, float.NaN, 1f),
                ("Pescador", V(-95f, -60f), LagoonCenter, BSlot.Skin, WaterLevel + 0.12f, 1f),
                ("Pescador", V(-101f, -49f), LagoonCenter, BSlot.SkinDark, WaterLevel + 0.12f, 1f),
                ("Moradora", FishingCamp + V(6f, -3f), FishingCamp + V(4f, -4f), BSlot.Skin, float.NaN, 1f),
                ("Moradora", FallsPool + V(10f, -8f), FallsPool, BSlot.Skin, float.NaN, 1f),
                ("Criança", FallsPool + V(13f, -6f), FallsPool, BSlot.Urucum, float.NaN, 0.66f),
                // On the trails.
                ("Caçador", V(70f, -50f), V(96f, -60f), BSlot.Jenipapo, float.NaN, 1f),
                ("Caçador", V(-88f, 176f), V(-108f, 210f), BSlot.SkinDark, float.NaN, 1f),
                ("Coletora", V(-38f, 9f), V(-66f, 30f), BSlot.Skin, float.NaN, 1f),
            };
            foreach (var r in residents)
            {
                var position = Ground(r.p);
                if (!float.IsNaN(r.y)) position.y = r.y;
                Character(group, r.name, r.p, YawTo(r.p, r.look), r.cloth, null, position, r.scale);
            }
        }

        /// <summary>
        /// A character for code outside the build: it makes sure the palette exists first, because the build is
        /// what normally fills it. Pass <paramref name="exact"/> — the terrain reference is a build-time field too.
        /// </summary>
        internal static GameObject NewCharacter(Transform parent, string name, Vector3 at, float yaw, int cloth,
            DialogueAsset dialogue)
        {
            if (palette == null) palette = CreatePalette();
            return Character(parent, name, new Vector2(at.x, at.z), yaw, cloth, dialogue, at);
        }

        private static GameObject Character(Transform parent, string name, Vector2 p, float yaw, int cloth, DialogueAsset dialogue, Vector3? exact = null, float scale = 1f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(exact ?? Ground(p), Quaternion.Euler(0f, yaw, 0f));
            root.transform.localScale = Vector3.one * scale;
            if (dialogue != null) root.AddComponent<NpcDialogue>().dialogue = dialogue; // RequireComponent adds the capsule
            if (!root.TryGetComponent(out CapsuleCollider capsule)) capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.12f, 0f);
            capsule.height = 2f;
            capsule.radius = 0.4f;

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterModelPath);
            if (model == null) return root;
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
            return root;
        }
    }
}
