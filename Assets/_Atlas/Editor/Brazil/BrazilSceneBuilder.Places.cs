using UnityEngine;
using A = Atlas.EditorTools.Brazil.BrazilArchitecture;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>The arrival clearing, the village, the manioc field, the river landing and fishing camp, the log bridge,
    /// the pau-brasil grove and the rock lookout.</summary>
    public static partial class BrazilSceneBuilder
    {
        private static void BuildCrossroads(Transform parent)
        {
            var group = Group("Clareira de Chegada", parent);
            var platform = new MeshBuilder();
            A.ArrivalPlatform(platform);
            Emit(platform, "Plataforma de Chegada", "ArrivalPlatform", group, Spawn, Quaternion.identity);

            var stones = new MeshBuilder();
            var rng = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f + 15f;
                var p = V(Spawn.x, Spawn.z) + Dir(a) * A.Range(rng, 12f, 15f);
                if (RoadDistance(p) < 3f) continue;
                stones.Blob(Ground(p) + Vector3.up * 0.2f, new Vector3(A.Range(rng, 0.6f, 1f), A.Range(rng, 0.4f, 0.7f), A.Range(rng, 0.6f, 1f)), 0.25f, i, BSlot.Stone, 3, 6);
            }
            Emit(stones, "Pedras da Clareira", "ArrivalStones", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ village

        private static bool NearGate(float angle)
        {
            foreach (float g in GateAngles)
                if (Mathf.Abs(Mathf.DeltaAngle(angle, g)) * Mathf.Deg2Rad * PalisadeRadius < GateHalf) return true;
            return false;
        }

        private static void BuildVillage(Transform parent)
        {
            var group = Group("Aldeia", parent);
            var rng = new System.Random(1500);

            var houses = new MeshBuilder();
            foreach (float a in MalocaAngles)
            {
                var p = AroundPlaza(a, MalocaRing);
                houses.Push(new Vector3(p.x, MinGround(p, 6f), p.y), Quaternion.Euler(0f, YawTo(p, VillageCenter), 0f));
                A.Maloca(houses, rng, MalocaLength, MalocaWidth, MalocaHeight);
                houses.Pop();
            }
            Emit(houses, "Malocas", "Malocas", group, Vector3.zero, Quaternion.identity);

            // Palisade of stakes all round, open at the three gates, tied by a pole; taller posts frame each gate.
            var fence = new MeshBuilder();
            int stakes = Mathf.CeilToInt(2f * Mathf.PI * PalisadeRadius / 0.42f);
            for (int i = 0; i < stakes; i++)
            {
                float a = i * 360f / stakes;
                if (NearGate(a)) continue;
                var p = AroundPlaza(a, PalisadeRadius + A.Range(rng, -0.08f, 0.08f));
                A.Stake(fence, Ground(p), A.Range(rng, 2.6f, 3.2f), A.Range(rng, 0.13f, 0.17f));
            }
            for (int i = 0; i < 120; i++)
            {
                float a0 = i * 3f, a1 = a0 + 3f;
                if (NearGate(a0) || NearGate(a1)) continue;
                Vector2 p0 = AroundPlaza(a0, PalisadeRadius - 0.2f), p1 = AroundPlaza(a1, PalisadeRadius - 0.2f), d = p1 - p0;
                fence.Box(new Vector3((p0.x + p1.x) * 0.5f, GroundAt((p0 + p1) * 0.5f) + 1.8f, (p0.y + p1.y) * 0.5f), new Vector3(0.09f, 0.09f, d.magnitude + 0.05f),
                    Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)), BSlot.WoodDark);
            }
            foreach (float g in GateAngles)
            {
                float half = GateHalf / PalisadeRadius * Mathf.Rad2Deg;
                foreach (float s in new[] { -1f, 1f })
                    A.Stake(fence, Ground(AroundPlaza(g + s * (half + 0.3f), PalisadeRadius)), 4f, 0.22f);
            }
            Emit(fence, "Paliçada", "Palisade", group, Vector3.zero, Quaternion.identity);

            var plaza = new MeshBuilder();
            AddProp(plaza, VillageCenter, 0f, b => A.FirePit(b, 1.6f));
            for (int i = 0; i < 6; i++)
            {
                var p = VillageCenter + Dir(i * 60f + 30f) * 4.6f;
                A.Bench(plaza, Ground(p), YawTo(p, VillageCenter) + 90f);
            }
            AddProp(plaza, AroundPlaza(232f, 11f), 20f, A.Moquem);
            // Cauim jars and the pounding of food by the south-east maloca.
            for (int i = 0; i < 5; i++) A.Igacaba(plaza, Ground(AroundPlaza(334f + i * 3.2f, 27f + (i % 2) * 1.4f)), A.Range(rng, 0.8f, 1.05f));
            A.Pilao(plaza, Ground(AroundPlaza(300f, 26f)));
            A.Pilao(plaza, Ground(AroundPlaza(306f, 27.5f)));
            A.Basket(plaza, Ground(AroundPlaza(296f, 28f)), 1f, true);
            A.Basket(plaza, Ground(AroundPlaza(310f, 25f)), 0.9f, false);
            plaza.Block(Ground(AroundPlaza(303f, 24.5f)), new Vector3(2.2f, 0.03f, 1.5f), BSlot.Fiber);
            // The artisan's corner: mats, pots drying, bowls of red urucum and green jenipapo fruit, under a shelter.
            var artisan = ArtisanSpot;
            AddProp(plaza, artisan + Dir(160f) * 3.5f, YawTo(artisan + Dir(160f) * 3.5f, VillageCenter), b => A.Shelter(b, 5f, 3.6f, 2.3f));
            plaza.Block(Ground(artisan), new Vector3(2.6f, 0.03f, 1.8f), BSlot.Fiber);
            for (int i = 0; i < 4; i++) A.Pot(plaza, Ground(artisan + Dir(100f + i * 25f) * 2.4f), A.Range(rng, 0.9f, 1.3f));
            A.Igacaba(plaza, Ground(artisan + Dir(210f) * 2.8f), 0.85f);
            var bowl = Ground(artisan + V(0.6f, 0.2f));
            A.Cuia(plaza, bowl, 1.4f);
            plaza.Blob(bowl + Vector3.up * 0.1f, new Vector3(0.18f, 0.04f, 0.18f), 0f, 1, BSlot.Urucum, 2, 6);
            var fruit = Ground(artisan + V(-0.5f, -0.3f));
            A.Cuia(plaza, fruit, 1.4f);
            for (int i = 0; i < 4; i++) plaza.Blob(fruit + new Vector3((i % 2 - 0.5f) * 0.12f, 0.14f, (i / 2 - 0.5f) * 0.12f), Vector3.one * 0.07f, 0f, i, BSlot.Leaf, 2, 6);
            // The elder's circle of benches round a small fire.
            AddProp(plaza, ElderSpot, 0f, b => A.FirePit(b, 0.6f));
            for (int i = 0; i < 6; i++)
            {
                var p = ElderSpot + Dir(i * 60f) * 2.8f;
                A.Bench(plaza, Ground(p), YawTo(p, ElderSpot) + 90f);
            }
            // The shaman's place in front of the north maloca: maracás, a feather headdress on its post, a small fire.
            A.Maraca(plaza, Ground(ShamanSpot + V(1.4f, 0.8f)));
            A.Maraca(plaza, Ground(ShamanSpot + V(-1.3f, 0.9f)));
            AddProp(plaza, ShamanSpot + V(0f, 2.2f), 180f, A.FeatherStand);
            AddProp(plaza, ShamanSpot + V(0f, -1.6f), 0f, b => A.FirePit(b, 0.5f));
            // Hunting gear, hammocks under a shelter, a drying platform.
            AddProp(plaza, AroundPlaza(112f, 30f), 112f - 90f, A.BowRack);
            var hammocks = AroundPlaza(200f, 30f);
            AddProp(plaza, hammocks, YawTo(hammocks, VillageCenter), b =>
            {
                A.Shelter(b, 7f, 5f, 2.4f);
                b.Push(new Vector3(0f, 0f, -1f), Quaternion.identity); A.HammockPosts(b, 4.6f); b.Pop();
                b.Push(new Vector3(0f, 0f, 1.2f), Quaternion.identity); A.HammockPosts(b, 4.6f); b.Pop();
            });
            AddProp(plaza, AroundPlaza(250f, 31f), 250f, b => A.Jirau(b, rng));
            AddProp(plaza, AroundPlaza(60f, 30f), 150f, b => A.Jirau(b, rng));
            // The drying racks line C takes its seeds from. The box is placed on DryingRacksSpot too.
            AddProp(plaza, DryingRacksSpot, YawTo(DryingRacksSpot, VillageCenter), b => A.Varais(b, rng));
            Emit(plaza, "Praça e Objetos da Aldeia", "VillageProps", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ manioc field

        private static void BuildRoca(Transform parent)
        {
            var group = Group("Roça de Mandioca", parent);
            var rng = new System.Random(2024);
            var crops = new MeshBuilder();
            var props = new MeshBuilder();
            for (float x = RocaCenter.x - RocaRadius; x <= RocaCenter.x + RocaRadius; x += 1.8f)
            for (float z = RocaCenter.y - RocaRadius; z <= RocaCenter.y + RocaRadius; z += 1.8f)
            {
                var p = V(x + A.Range(rng, -0.4f, 0.4f), z + A.Range(rng, -0.4f, 0.4f));
                if (Vector2.Distance(p, RocaCenter) > RocaRadius - 3f || Vector2.Distance(p, FlourHouseSpot) < 8f || RoadDistance(p) < 3f) continue;
                if (Mathf.PerlinNoise(p.x * 0.08f, p.y * 0.08f) < 0.32f) continue; // bare patches where the logs lie
                A.Manioc(crops, Ground(p) - Vector3.up * 0.05f, rng);
            }
            EmitVegetation(crops, "Mandiocal", "ManiocField", group);

            // What the burning left: stumps, charred logs, a few dead trunks still standing.
            for (int i = 0; i < 60; i++)
            {
                float a = A.Range(rng, 0f, 360f), r = Mathf.Sqrt(A.Range(rng, 0f, 1f)) * (RocaRadius - 2f);
                var p = RocaCenter + Dir(a) * r;
                if (Vector2.Distance(p, FlourHouseSpot) < 8f || RoadDistance(p) < 3f) continue;
                if (i % 3 == 0) A.CharredLog(props, Ground(p), A.Range(rng, 3f, 7f), A.Range(rng, 0.25f, 0.45f), A.Range(rng, 0f, 180f));
                else A.Stump(props, Ground(p), A.Range(rng, 0.3f, 0.6f), A.Range(rng, 0.3f, 0.8f), rng.NextDouble() < 0.6);
            }
            foreach (var p in new[] { RocaCenter + V(14f, 12f), RocaCenter + V(-8f, -18f), RocaCenter + V(20f, -6f) })
            {
                props.Cylinder(Ground(p) + Vector3.down * 0.3f, 0.6f, 0.35f, A.Range(rng, 6f, 9f), 7, BSlot.Ash);
                props.Box(Ground(p) + new Vector3(0.6f, 5f, 0f), new Vector3(0.18f, 2.2f, 0.18f), Quaternion.Euler(0f, 0f, -40f), BSlot.Ash);
            }
            AddProp(props, FlourHouseSpot, YawTo(FlourHouseSpot, VillageCenter + V(PalisadeRadius, 0f)), A.FlourHouse);
            var pile = FlourHouseSpot + V(6f, -4f);
            for (int i = 0; i < 6; i++)
                A.Log(props, Ground(pile) + new Vector3((i % 3) * 0.34f + (i / 3) * 0.17f, (i / 3) * 0.3f, 0f), 2.2f, 0.16f, 90f, BSlot.Wood);
            for (int i = 0; i < 4; i++) A.Basket(props, Ground(RocaCenter + Dir(200f + i * 40f) * 12f), 1f, true);
            Emit(props, "Coivara e Casa de Farinha", "RocaProps", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ river landing, fishing camp, bridge

        private static void BuildRiverside(Transform parent)
        {
            var group = Group("Rio", parent);
            var rng = new System.Random(88);

            var landing = new MeshBuilder();
            foreach (var (p, yaw) in new[] { (V(-82f, 103f), 12f), (V(-83f, 112f), -8f) })
            {
                landing.Push(new Vector3(p.x, WaterLevel, p.y), Quaternion.Euler(0f, yaw, 0f));
                A.Canoe(landing, 6.5f, true);
                landing.Pop();
            }
            // The beached canoe: the one the player presses E on, so its spot is the shared constant.
            landing.Push(Ground(BeachedCanoe) + Vector3.up * 0.3f, Quaternion.Euler(0f, BeachedCanoeYaw, 4f));
            A.Canoe(landing, 6f, false);
            landing.Pop();
            // A canoe being made: a trunk on supports beside a strip of bark.
            var yard = V(-66f, 116f);
            A.Log(landing, Ground(yard) + Vector3.up * 0.5f, 6f, 0.45f, 15f, BSlot.Bark);
            for (int s = -1; s <= 1; s += 2) landing.Block(Ground(yard + Dir(15f) * 2f * s), new Vector3(0.4f, 0.55f, 1.2f), BSlot.WoodDark);
            landing.Box(Ground(yard + V(0f, -2.5f)) + Vector3.up * 0.1f, new Vector3(5f, 0.08f, 1.1f), Quaternion.Euler(0f, 15f, 4f), BSlot.Bark);
            AddProp(landing, V(-77f, 116f), 100f, A.FishTrap);
            AddProp(landing, V(-76.5f, 119f), 80f, A.FishTrap);
            AddProp(landing, V(-66f, 101f), 90f, b => A.Shelter(b, 4.5f, 3.4f, 2.3f));
            AddProp(landing, V(-70f, 98f), 0f, b => A.Jirau(b, rng));
            Emit(landing, "Porto de Canoas", "CanoeLanding", group, Vector3.zero, Quaternion.identity);

            var camp = new MeshBuilder();
            AddProp(camp, FishingCamp, YawTo(FishingCamp, LagoonCenter) + 90f, b => A.HammockPosts(b, 4.4f));
            AddProp(camp, FishingCamp + V(3.5f, 5f), YawTo(FishingCamp, LagoonCenter) + 80f, b => A.HammockPosts(b, 4.2f));
            AddProp(camp, FishingCamp + V(4f, -4f), 30f, A.Moquem);
            AddProp(camp, FishingCamp + V(1f, -6.5f), 0f, b => A.FirePit(b, 0.7f));
            AddProp(camp, FishingCamp + V(7f, 1f), 20f, b => A.Jirau(b, rng));
            A.Basket(camp, Ground(FishingCamp + V(-2f, -3f)), 1f, false);
            A.Pot(camp, Ground(FishingCamp + V(2f, -7.8f)), 1.2f);
            foreach (var (p, yaw) in new[] { (V(-95f, -60f), 75f), (V(-101f, -49f), 110f) })
            {
                camp.Push(new Vector3(p.x, WaterLevel, p.y), Quaternion.Euler(0f, yaw, 0f));
                A.Canoe(camp, 6f, true);
                camp.Pop();
            }
            camp.Push(Ground(FishingCamp + V(-5f, 3f)) + Vector3.up * 0.3f, Quaternion.Euler(0f, 160f, 3f));
            A.Canoe(camp, 5.5f, false);
            camp.Pop();
            foreach (var p in new[] { V(-88f, -68f), V(-90f, -45f) })
            {
                camp.Push(new Vector3(p.x, WaterLevel - 0.15f, p.y), Quaternion.Euler(0f, YawTo(p, LagoonCenter), 0f));
                A.FishTrap(camp);
                camp.Pop();
            }
            Emit(camp, "Acampamento de Pesca", "FishingCamp", group, Vector3.zero, Quaternion.identity);

            var bridge = new MeshBuilder();
            A.LogBridge(bridge, BridgeEastX - BridgeWestX);
            Emit(bridge, "Ponte de Tronco", "LogBridge", group, new Vector3((BridgeEastX + BridgeWestX) * 0.5f, GroundY + 0.08f, BridgeZ), Quaternion.Euler(0f, 90f, 0f));
        }

        // ------------------------------------------------------------------ pau-brasil grove and the lookout

        private static void BuildGrove(Transform parent)
        {
            var group = Group("Bosque de Pau-Brasil", parent);
            var rng = new System.Random(1503);
            var trees = new[] { VegetationMesh("PauBrasil", 31, A.PauBrasil), VegetationMesh("PauBrasil", 32, A.PauBrasil), VegetationMesh("PauBrasil", 33, A.PauBrasil) };
            for (int i = 0; i < 11; i++)
            {
                var p = GroveCenter + Dir(i * 137.5f) * (GroveRadius * Mathf.Sqrt((i + 0.5f) / 11f));
                if (RoadDistance(p) < 4f) continue;
                Plant(trees[i % trees.Length], "Pau-Brasil", group, Ground(p) - Vector3.up * 0.1f, A.Range(rng, 0f, 360f), A.Range(rng, 0.9f, 1.15f), 0.35f, 3f);
            }
            // Felled trunks with their red heartwood showing, stumps, logs stacked to be carried away.
            var logs = new MeshBuilder();
            var spot = GroveCenter + V(-6f, 8f);
            for (int i = 0; i < 5; i++)
            {
                logs.Push(Ground(spot) + new Vector3(0f, (i / 3) * 0.75f, (i % 3 - 1) * 0.85f + (i / 3) * 0.42f), Quaternion.Euler(0f, 90f, 0f));
                A.PauBrasilLog(logs, 4f);
                logs.Pop();
            }
            logs.Push(Ground(GroveCenter + V(7f, -6f)), Quaternion.Euler(0f, 35f, 0f));
            A.PauBrasilLog(logs, 6f);
            logs.Pop();
            foreach (var p in new[] { GroveCenter + V(3f, 4f), GroveCenter + V(-9f, -3f), GroveCenter + V(10f, 6f) })
            {
                A.Stump(logs, Ground(p), 0.4f, 0.55f, false);
                logs.Cylinder(Ground(p) + Vector3.up * 0.56f, 0.28f, 0.28f, 0.02f, 8, BSlot.Urucum);
            }
            Emit(logs, "Toras de Pau-Brasil", "PauBrasilLogs", group, Vector3.zero, Quaternion.identity);
        }

        private static void BuildLookout(Transform parent)
        {
            var group = Group("Mirante da Pedra", parent);
            var rng = new System.Random(55);
            var rocks = new[] { VegetationMesh("Rock", 91, A.Rock), VegetationMesh("Rock", 92, A.Rock), VegetationMesh("Rock", 93, A.Rock) };
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51f + 100f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 30f) continue; // keep the top of the ramp clear
                var p = PedraCenter + Dir(a) * A.Range(rng, PedraTopRadius - 1.5f, PedraTopRadius + 1f);
                var go = Plant(rocks[i % rocks.Length], "Rocha", group, Ground(p) - Vector3.up * 0.3f, A.Range(rng, 0f, 360f), A.Range(rng, 0.8f, 1.4f), 0f, 0f);
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                collider.convex = true;
            }
            var seat = new MeshBuilder();
            A.Log(seat, Ground(PedraCenter + V(-1.5f, -2f)), 3f, 0.25f, 20f, BSlot.Bark);
            Emit(seat, "Tronco do Mirante", "LookoutLog", group, Vector3.zero, Quaternion.identity);
        }
    }
}
