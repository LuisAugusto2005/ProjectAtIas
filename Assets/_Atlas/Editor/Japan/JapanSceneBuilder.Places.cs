using System.Collections.Generic;
using System.Linq;
using Atlas.Dialogue;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using A = Atlas.EditorTools.Japan.JapanArchitecture;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Japan
{
    public static partial class JapanSceneBuilder
    {
        private static Vector2 ArenaCenter => new Vector2(IslandCenter.x, BridgeZ);
        private const float ForgeZ = 78f;
        private static Vector2 PagodaOffset => V(17f, -20f);
        private static Vector2 BellOffset => V(17f, 20f);
        private static Vector2 ZenOffset => V(-17f, 20f);
        private static Vector2 TeaGate => V(TeaGarden.xMin, TeaGarden.center.y + 13f);
        private static Vector2 TeaHouseOffset => V(11f, 11f);
        private static float PondBridgeX => PondCenter.x - 2f;

        // ------------------------------------------------------------------ crossroads

        private static void BuildCrossroads(Transform parent)
        {
            var group = Group("Cruzamento", parent);
            Place(A.ArrivalPlatform, "Plataforma de Chegada", "ArrivalPlatform", group, Spawn, 0f);
            var props = new MeshBuilder();
            AddProp(props, V(6f, 5.5f), 225f, A.Milestone);
            props.Push(Ground(V(-6.5f, 6f)), Quaternion.Euler(0f, 140f, 0f));
            A.Jizo(props, Vector3.zero, 0f);
            A.Jizo(props, new Vector3(0.75f, 0f, 0.1f), 0f);
            // A little roof sheltering the two statues.
            for (int s = -1; s <= 1; s += 2) props.Block(new Vector3(0.35f + s * 0.9f, 0f, -0.5f), new Vector3(0.1f, 1.7f, 0.1f), JSlot.Wood);
            A.GableRoof(props, new Vector3(0.35f, 1.7f, 0f), 1.3f, 0.9f, 0.4f, 1.1f, 0.06f, JSlot.Thatch, JSlot.Wood, JSlot.Wood, 0.2f);
            props.Pop();
            A.StoneLantern(props, Ground(V(-6f, -6.5f)), 0.9f);
            A.StoneLantern(props, Ground(V(7f, -6.5f)), 0.9f);
            Emit(props, "Jizō, Marco e Lanternas", "CrossroadsProps", group, Vector3.zero, Quaternion.identity);
            // Roadside tea stall (chamise) with a red parasol bench.
            var stall = new MeshBuilder();
            AddProp(stall, V(11f, -12f), 200f, b => A.Stall(b, new System.Random(3), JSlot.ClothRed));
            AddProp(stall, V(14f, -8f), 20f, b =>
            {
                b.Block(Vector3.zero, new Vector3(1.8f, 0.45f, 0.8f), JSlot.Wood);
                b.Box(new Vector3(0f, 0.46f, 0f), new Vector3(1.8f, 0.04f, 0.8f), JSlot.ClothRed);
                b.Cylinder(new Vector3(0.6f, 0f, 0.2f), 0.04f, 0.04f, 2.4f, 6, JSlot.Wood);
                b.Cylinder(new Vector3(0.6f, 2.2f, 0.2f), 1.3f, 0.05f, 0.45f, 12, JSlot.ClothRed);
            });
            Emit(stall, "Barraca de Chá da Estrada", "RoadsideTeaStall", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ castle

        private static void BuildCastle(Transform parent)
        {
            var group = Group("Castelo", parent);
            float top = GroundY + CastleTop;

            // Stone walls (ishigaki): a concave sloping face all around the plateau, open where the stair climbs through.
            var walls = new MeshBuilder();
            const int segments = 220;
            float[] distances = { 0f, 0.5f, 1.4f, WallRun + 0.3f };
            float[] heights = { CastleTop + 0.35f, CastleTop - 2.2f, CastleTop - 4.6f, TerraceHeight - 1.2f };
            var inside = new Vector3(CastleCenter.x, top - 3f, CastleCenter.y);
            for (int i = 0; i < segments; i++)
            {
                Vector2 m0 = MoatPoint(i, segments, 0f), m1 = MoatPoint(i + 1, segments, 0f);
                Vector2 mid = (m0 + m1) * 0.5f;
                if (mid.x > CastleCenter.x && Mathf.Abs(mid.y - CastleStairZ) < CastleStairHalfWidth + 0.5f) continue;
                for (int band = 0; band < distances.Length - 1; band++)
                {
                    Vector2 a0 = MoatPoint(i, segments, distances[band]), a1 = MoatPoint(i + 1, segments, distances[band]);
                    Vector2 b0 = MoatPoint(i, segments, distances[band + 1]), b1 = MoatPoint(i + 1, segments, distances[band + 1]);
                    float y0 = GroundY + heights[band], y1 = GroundY + heights[band + 1];
                    walls.Face(JSlot.StoneDark, inside, new Vector3(a0.x, y0, a0.y), new Vector3(a1.x, y0, a1.y), new Vector3(b1.x, y1, b1.y), new Vector3(b0.x, y1, b0.y));
                }
                // Capstones along the top edge.
                Vector2 c0 = MoatPoint(i, segments, -0.9f), c1 = MoatPoint(i + 1, segments, -0.9f);
                float y = GroundY + CastleTop + 0.35f;
                walls.Face(JSlot.Stone, new Vector3(mid.x, y - 5f, mid.y), new Vector3(c0.x, y, c0.y), new Vector3(c1.x, y, c1.y), new Vector3(m1.x, y, m1.y), new Vector3(m0.x, y, m0.y));
            }
            Emit(walls, "Muralhas de Pedra (Ishigaki)", "CastleStoneWalls", group, Vector3.zero, Quaternion.identity);

            // Plastered walls (dobei) on top of the stone, with gaps for the gate and the turrets.
            var dobei = new MeshBuilder();
            const int wallSegments = 56;
            for (int i = 0; i < wallSegments; i++)
            {
                Vector2 p0 = MoatPoint(i, wallSegments, -1.2f), p1 = MoatPoint(i + 1, wallSegments, -1.2f);
                Vector2 mid = (p0 + p1) * 0.5f;
                if (mid.x > CastleCenter.x && Mathf.Abs(mid.y - CastleStairZ) < 6f) continue;
                if (NearTurret(mid, 6f)) continue;
                A.CastleWall(dobei, new Vector3(p0.x, top, p0.y), new Vector3(p1.x, top, p1.y), 2.3f);
            }
            Emit(dobei, "Muros Brancos (Dobei)", "CastlePlasterWalls", group, Vector3.zero, Quaternion.identity);

            var keep = new MeshBuilder();
            A.Tenshu(keep);
            Emit(keep, "Torre Principal (Tenshu)", "CastleKeep", group, new Vector3(CastleCenter.x - 5f, top, CastleCenter.y + 5f), Quaternion.identity);
            var turret = new MeshBuilder();
            A.Yagura(turret);
            var turretMesh = SaveMesh(turret.ToMesh("CastleTurret", out int[] turretSlots), "CastleTurret");
            foreach (var t in Turrets)
            {
                var go = MeshObject("Torre de Canto (Yagura)", group, turretMesh, turretSlots, new Vector3(t.x, top, t.y), Quaternion.identity);
                go.AddComponent<MeshCollider>().sharedMesh = turretMesh;
            }

            var gate = new MeshBuilder();
            A.CastleGate(gate, 5f);
            Emit(gate, "Portão do Castelo", "CastleGate", group, new Vector3(CastleCenter.x + CastlePlateau.x - 1.5f, top, CastleStairZ), Quaternion.Euler(0f, 90f, 0f));
            var outer = new MeshBuilder();
            A.CastleGate(outer, 4.5f);
            Emit(outer, "Portão Externo", "CastleOuterGate", group, Ground(V(CastleCenter.x, CastleCenter.y - CastlePlateau.y - SlopeEnd + 0.5f)), Quaternion.identity);

            var stair = new MeshBuilder();
            foreach (var piece in CastleStair)
            {
                StairSteps(stair, piece, JSlot.Stone);
                StairWalls(stair, piece, JSlot.StoneDark);
            }
            Emit(stair, "Escadaria do Castelo", "CastleStair", group, Vector3.zero, Quaternion.identity);

            var props = new MeshBuilder();
            foreach (var p in new[] { V(CastleCenter.x + CastlePlateau.x - 5f, CastleStairZ - 5f), V(CastleCenter.x + CastlePlateau.x - 5f, CastleStairZ + 5f) })
                A.StoneLantern(props, Ground(p), 1.1f);
            Emit(props, "Lanternas do Pátio", "CastleLanterns", group, Vector3.zero, Quaternion.identity);
        }

        // Lazy: static fields of partial classes in different files initialise in no guaranteed order.
        private static Vector2[] turrets;
        private static Vector2[] Turrets => turrets ??= new[]
        {
            CastleCenter + new Vector2(-21f, -15f), CastleCenter + new Vector2(21f, -15f), CastleCenter + new Vector2(21f, 15f),
        };

        private static bool NearTurret(Vector2 p, float radius)
        {
            foreach (var t in Turrets)
                if (Vector2.Distance(p, t) < radius) return true;
            return false;
        }

        // ------------------------------------------------------------------ castle town

        /// <summary>X of the main street's centre line at a given Z.</summary>
        private static float StreetX(float z)
        {
            var road = Roads[0];
            for (int i = 0; i < road.Length - 1; i++)
                if (z >= road[i].y && z <= road[i + 1].y)
                    return Mathf.Lerp(road[i].x, road[i + 1].x, (z - road[i].y) / (road[i + 1].y - road[i].y));
            return road[road.Length - 1].x;
        }

        private static void BuildCastleTown(Transform parent)
        {
            var group = Group("Cidade-Castelo", parent);
            var rng = new System.Random(808);
            int[] curtains = { JSlot.ClothIndigo, JSlot.ClothIndigo, JSlot.ClothBrown, JSlot.ClothWhite, JSlot.ClothRed };
            var west = new MeshBuilder();
            var east = new MeshBuilder();
            void Shop(MeshBuilder row, float x, float z, float yaw)
            {
                row.Push(new Vector3(x, MinGround(V(x, z), 4f), z), Quaternion.Euler(0f, yaw, 0f));
                A.Machiya(row, rng, 6.2f, 11f, curtains[rng.Next(curtains.Length)]);
                row.Pop();
            }
            for (float z = 27f; z <= 87f; z += 6.6f)
            {
                if (z > 66f && z < 78f) continue; // road west to the temple
                Shop(west, StreetX(z) - 10.6f, z, 90f);
            }
            for (float z = 27f; z <= 87f; z += 6.6f)
            {
                if (z > MarketCenter.y - 13f && z < MarketCenter.y + 13f) continue; // market square
                if (z > 54f && z < 66f) continue;                                 // road to the shrine
                if (z > 72f && z < 84f) continue;                                 // forge
                Shop(east, StreetX(z) + 11.4f, z, -90f);
            }
            // Shops closing the east side of the market square.
            foreach (float dz in new[] { -6.6f, 0f, 6.6f })
                Shop(east, MarketCenter.x + 21f, MarketCenter.y + dz, -90f);
            Emit(west, "Casas de Mercadores (Oeste)", "MachiyaWest", group, Vector3.zero, Quaternion.identity);
            Emit(east, "Casas de Mercadores (Leste)", "MachiyaEast", group, Vector3.zero, Quaternion.identity);

            var market = new MeshBuilder();
            int[] awnings = { JSlot.ClothIndigo, JSlot.ClothRed, JSlot.ClothWhite, JSlot.ClothBrown, JSlot.ClothIndigo, JSlot.ClothRed };
            Vector2[] stalls = { V(-7f, -5f), V(-7f, 2f), V(0f, 7f), V(7f, 7f), V(8f, -5f), V(1f, -7f) };
            for (int i = 0; i < stalls.Length; i++)
            {
                int cloth = awnings[i];
                var p = MarketCenter + stalls[i];
                AddProp(market, p, YawTo(p, MarketCenter), b => A.Stall(b, rng, cloth));
            }
            AddProp(market, MarketCenter + V(12f, 10f), 0f, A.FireTower);
            AddProp(market, MarketCenter + V(-10.5f, -11f), -90f, A.NoticeBoard);
            AddProp(market, MarketCenter + V(0.5f, 0.5f), 0f, A.Well);
            for (int i = 0; i < 4; i++) A.RiceBag(market, Ground(MarketCenter + V(4f + i * 0.8f, 12f)), 1f);
            Emit(market, "Mercado", "TownMarket", group, Vector3.zero, Quaternion.identity);

            Place(A.Forge, "Forja de Espadas", "SwordForge", group, Ground(V(StreetX(ForgeZ) + 12.5f, ForgeZ)), -90f);

            var samurai = new MeshBuilder();
            foreach (var (p, seed) in new[] { (V(-36f, 56f), 21), (V(-36f, 34f), 22) })
            {
                samurai.Push(new Vector3(p.x, MinGround(p, 9f), p.y), Quaternion.Euler(0f, 90f, 0f));
                A.SamuraiHouse(samurai, new System.Random(seed), 22f, 18f);
                samurai.Pop();
            }
            Emit(samurai, "Residências de Samurai", "SamuraiHouses", group, Vector3.zero, Quaternion.identity);

            var lanterns = new MeshBuilder();
            for (float z = 31f; z <= 87f; z += 14f)
            {
                float x = StreetX(z);
                A.StoneLantern(lanterns, Ground(V(x - 4.6f, z + 3f)), 0.8f);
                A.StoneLantern(lanterns, Ground(V(x + 5.4f, z - 3f)), 0.8f);
            }
            Emit(lanterns, "Lanternas da Rua", "StreetLanterns", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ Inari shrine

        private static float ShrinePathLength()
        {
            float total = 0f;
            for (int i = 0; i < ShrinePath.Length - 1; i++) total += Vector2.Distance(ShrinePath[i], ShrinePath[i + 1]);
            return total;
        }

        /// <summary>Point and direction at a distance along the torii path.</summary>
        private static Vector2 ShrinePathPoint(float s, out Vector2 dir)
        {
            for (int i = 0; i < ShrinePath.Length - 1; i++)
            {
                Vector2 a = ShrinePath[i], b = ShrinePath[i + 1];
                float length = Vector2.Distance(a, b);
                if (s <= length || i == ShrinePath.Length - 2)
                {
                    dir = (b - a).normalized;
                    return Vector2.Lerp(a, b, Mathf.Clamp01(s / length));
                }
                s -= length;
            }
            dir = Vector2.right;
            return ShrinePath[ShrinePath.Length - 1];
        }

        private static void BuildShrine(Transform parent)
        {
            var group = Group("Santuário Inari", parent);
            float plateau = GroundY + ShrineHeight;

            // Tunnel of vermilion torii up the path (thousands at Fushimi Inari; a few dozen here).
            var tunnel = new MeshBuilder();
            float total = ShrinePathLength();
            for (float s = 3f; s < total - 2.5f; s += 1.6f)
            {
                Vector2 p = ShrinePathPoint(s, out Vector2 dir);
                tunnel.Push(Ground(p), Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0f));
                A.Torii(tunnel, 3.9f, 4.4f, JSlot.Vermilion, false, 0.7f);
                tunnel.Pop();
            }
            Emit(tunnel, "Túnel de Torii", "ToriiTunnel", group, Vector3.zero, Quaternion.identity);
            Vector2 foot = ShrinePath[0], footDir = (ShrinePath[1] - ShrinePath[0]).normalized;
            Place(b => A.Torii(b, 7f, 6.2f, JSlot.Vermilion), "Grande Torii", "ShrineGreatTorii", group, Ground(foot - footDir * 2f), Mathf.Atan2(footDir.x, footDir.y) * Mathf.Rad2Deg);

            Vector3 At(float dx, float dz) => new Vector3(ShrineCenter.x + dx, plateau, ShrineCenter.y + dz);
            Place(A.Haiden, "Salão de Oração (Haiden)", "ShrineHaiden", group, At(5f, -2f), -90f);
            Place(b => A.Honden(b, 1.25f), "Salão Principal (Honden)", "ShrineHonden", group, At(19f, -2f), -90f);
            Place(A.Chozuya, "Fonte de Purificação (Chōzuya)", "ShrineChozuya", group, At(-11f, -11f), 0f);
            Place(A.NohStage, "Palco de Nô", "NohStage", group, At(-2f, 12f), 180f);
            Place(A.EmaRack, "Placas de Oração (Ema)", "EmaRack", group, At(-5f, -13.5f), 0f);
            var props = new MeshBuilder();
            // The pair of foxes greets visitors where the torii path reaches the top.
            Vector2 end = ShrinePath[ShrinePath.Length - 1], inDir = (end - ShrinePath[ShrinePath.Length - 2]).normalized;
            Vector2 side = new Vector2(-inDir.y, inDir.x);
            float faceYaw = Mathf.Atan2(-inDir.x, -inDir.y) * Mathf.Rad2Deg;
            foreach (int s in new[] { -1, 1 })
            {
                Vector2 f = end + inDir * 2.5f + side * (3.2f * s);
                A.Kitsune(props, new Vector3(f.x, plateau, f.y), faceYaw);
            }
            foreach (var (dx, dz) in new[] { (-8f, -7.5f), (-8f, 3.5f), (-1f, -7.5f), (-1f, 3.5f) })
                A.StoneLantern(props, At(dx, dz), 1f);
            // Lookout deck at the north-west edge, facing Mount Fuji.
            props.Push(new Vector3(LookoutPoint.x, plateau, LookoutPoint.y), Quaternion.Euler(0f, -22f, 0f));
            A.Veranda(props, Vector3.zero, 3f, 1.5f, 0.35f, 0.4f, true, JSlot.Wood);
            props.Pop();
            Emit(props, "Raposas, Lanternas e Mirante", "ShrineProps", group, Vector3.zero, Quaternion.identity);
            Plant(VegetationMesh("SacredTree", 1, A.SacredTree), "Árvore Sagrada (Shinboku)", group, At(15f, -18f), 20f, 1f, 1.1f, 5f);
        }

        // ------------------------------------------------------------------ Buddhist temple

        private static void BuildTemple(Transform parent)
        {
            var group = Group("Templo Budista", parent);
            var walls = new MeshBuilder();
            float x0 = TempleCenter.x - TempleHalf.x, x1 = TempleCenter.x + TempleHalf.x;
            float z0 = TempleCenter.y - TempleHalf.y, z1 = TempleCenter.y + TempleHalf.y;
            void Side(Vector2 a, Vector2 c)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(a, c) / 8f);
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = Vector2.Lerp(a, c, i / (float)n), q = Vector2.Lerp(a, c, (i + 1f) / n);
                    A.ClayWall(walls, Ground(p), Ground(q), 2.4f, 1f);
                }
            }
            Side(V(x0, z0), V(x1, z0));
            Side(V(x0, z1), V(x1, z1));
            Side(V(x0, z0), V(x0, z1));
            Side(V(x1, z0), V(x1, TempleCenter.y - 5.5f));
            Side(V(x1, TempleCenter.y + 5.5f), V(x1, z1));
            Emit(walls, "Muro de Barro (Tsuiji-bei)", "TempleWalls", group, Vector3.zero, Quaternion.identity);

            Place(A.TempleGate, "Portão do Templo (Sanmon)", "TempleGate", group, Ground(V(x1, TempleCenter.y)), 90f);
            Place(A.Hondo, "Salão Principal (Hondō)", "TempleHondo", group, Ground(TempleCenter + V(-18f, 0f)), 90f);
            Place(b => A.Pagoda(b), "Pagode de Cinco Andares", "FiveStoryPagoda", group, Ground(TempleCenter + PagodaOffset), 90f);
            Place(A.BellTower, "Torre do Sino (Shōrō)", "BellTower", group, Ground(TempleCenter + BellOffset), 90f);
            var garden = new MeshBuilder();
            A.ZenGarden(garden, 24f, 9f, new System.Random(15));
            Emit(garden, "Jardim Zen (Karesansui)", "ZenGarden", group, Ground(TempleCenter + ZenOffset) + Vector3.up * 0.1f, Quaternion.identity);
            var deck = new MeshBuilder();
            A.Veranda(deck, Vector3.zero, 12f, 0.6f, 0.45f, 0.4f, false, JSlot.Wood);
            Emit(deck, "Varanda do Jardim", "ZenGardenDeck", group, Ground(TempleCenter + ZenOffset + V(0f, -5.9f)), Quaternion.identity);

            var props = new MeshBuilder();
            // Incense burner (jokoro) in front of the main hall.
            props.Push(Ground(TempleCenter + V(1f, 0f)), Quaternion.identity);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                props.Block(new Vector3(Mathf.Cos(a) * 0.55f, 0f, Mathf.Sin(a) * 0.55f), new Vector3(0.14f, 0.5f, 0.14f), JSlot.Bronze);
            }
            props.Cylinder(new Vector3(0f, 0.45f, 0f), 0.55f, 0.75f, 0.7f, 12, JSlot.Bronze);
            props.Cylinder(new Vector3(0f, 1.15f, 0f), 0.75f, 0.7f, 0.08f, 12, JSlot.Bronze);
            for (int s = -1; s <= 1; s += 2) props.Block(new Vector3(0f, 1.2f, s * 0.35f), new Vector3(0.06f, 1.3f, 0.06f), JSlot.Bronze);
            A.Roof(props, new Vector3(0f, 2.5f, 0f), 0.85f, 0.85f, 0f, 0f, 0.6f, 1.4f, 0.15f, 0.06f, JSlot.Bronze, JSlot.Bronze, 3, 2);
            props.Pop();
            foreach (float dx in new[] { 32f, 23f, 10f, -4f })
            {
                A.StoneLantern(props, Ground(TempleCenter + V(dx, -5f)), 1f);
                A.StoneLantern(props, Ground(TempleCenter + V(dx, 5f)), 1f);
            }
            Emit(props, "Incensário e Lanternas", "TempleProps", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ tea garden

        private static void BuildTeaGarden(Transform parent)
        {
            var group = Group("Casa de Chá e Jardim", parent);
            var fence = new MeshBuilder();
            Vector2 a = V(TeaGarden.xMin, TeaGarden.yMin), b = V(TeaGarden.xMax, TeaGarden.yMin), c = V(TeaGarden.xMax, TeaGarden.yMax), d = V(TeaGarden.xMin, TeaGarden.yMax);
            void Run(Vector2 p, Vector2 q)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(p, q) / 6f);
                for (int i = 0; i < n; i++) A.BambooFence(fence, Ground(Vector2.Lerp(p, q, i / (float)n)), Ground(Vector2.Lerp(p, q, (i + 1f) / n)), 1.1f);
            }
            Run(a, b);
            Run(d, c);
            Run(b, c);
            Run(a, V(TeaGarden.xMin, TeaGate.y - 4.5f));
            Run(V(TeaGarden.xMin, TeaGate.y + 4.5f), d);
            Emit(fence, "Cerca de Bambu", "TeaGardenFence", group, Vector3.zero, Quaternion.identity);

            Vector2 tc = TeaGarden.center;
            Place(A.TeaHouse, "Casa de Chá (Chashitsu)", "TeaHouse", group, Ground(tc + TeaHouseOffset), -90f);
            var props = new MeshBuilder();
            AddProp(props, tc + V(5.5f, 7.5f), 0f, A.Tsukubai);
            A.StoneLantern(props, Ground(tc + V(-17f, -8f)), 0.9f);
            A.StoneLantern(props, Ground(tc + V(6f, -11f)), 0.9f);
            A.StoneLantern(props, Ground(tc + V(4.5f, 5.5f)), 0.75f);
            // Stepping stones from the gate to the tea house.
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f;
                var p = Vector2.Lerp(TeaGate + V(2f, 0f), tc + TeaHouseOffset + V(-4f, 0f), t) + V(0f, Mathf.Sin(t * Mathf.PI * 2f) * 1.6f);
                props.Blob(Ground(p) + Vector3.down * 0.05f, new Vector3(0.45f, 0.1f, 0.38f), 0.15f, 60 + i, JSlot.Stone, 2, 7);
            }
            Emit(props, "Bacia, Lanternas e Pedras", "TeaGardenProps", group, Vector3.zero, Quaternion.identity);
            var bridge = new MeshBuilder();
            A.ArchedBridge(bridge, 19f, 2.4f, 1.4f, JSlot.Vermilion, JSlot.Wood);
            Emit(bridge, "Ponte Arqueada do Lago", "PondBridge", group, new Vector3(PondBridgeX, GroundY + 0.05f, PondCenter.y), Quaternion.identity);
        }

        // ------------------------------------------------------------------ village and rice fields

        private static void BuildVillage(Transform parent)
        {
            var group = Group("Vila dos Agricultores", parent);
            var houses = new MeshBuilder();
            var rng = new System.Random(4040);
            Vector2[] spots = { V(-17f, 15f), V(-3f, 16f), V(15f, 13f), V(20f, -1f), V(15f, -15f), V(0f, -16f), V(-17f, -15f), V(-21f, -1f) };
            foreach (var offset in spots)
            {
                var p = VillageCenter + offset;
                houses.Push(new Vector3(p.x, MinGround(p, 5f), p.y), Quaternion.Euler(0f, YawTo(p, VillageCenter), 0f));
                A.Minka(houses, rng);
                houses.Pop();
            }
            Emit(houses, "Casas de Fazenda (Minka)", "FarmHouses", group, Vector3.zero, Quaternion.identity);

            var props = new MeshBuilder();
            AddProp(props, VillageCenter + V(24f, 16f), -90f, A.Kura);
            AddProp(props, VillageCenter + V(-8f, -21f), 60f, A.Kura);
            AddProp(props, VillageCenter + V(4f, -3f), 0f, A.Well);
            AddProp(props, VillageCenter + V(10f, 24f), 0f, b => A.RiceRack(b, 7f));
            AddProp(props, VillageCenter + V(-10f, 24f), 0f, b => A.RiceRack(b, 6f));
            // Little Inari shrine of the village: a small hall, a red torii and two foxes.
            var shrine = VillageCenter + V(-24f, 8f);
            float yaw = YawTo(shrine, VillageCenter);
            props.Push(Ground(shrine), Quaternion.Euler(0f, yaw, 0f));
            A.Honden(props, 0.32f);
            props.Push(new Vector3(0f, 0f, 3.6f), Quaternion.identity);
            A.Torii(props, 2.6f, 1.8f, JSlot.Vermilion, false, 0.8f);
            props.Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                props.Push(new Vector3(s * 1.6f, 0f, 2.4f), Quaternion.identity, Vector3.one * 0.45f);
                A.Kitsune(props, Vector3.zero, 0f);
                props.Pop();
            }
            props.Pop();
            for (int i = 0; i < 6; i++) A.RiceBag(props, Ground(VillageCenter + V(8f, 4f + i * 0.7f)), 1f);
            Emit(props, "Armazéns, Poço e Santuário da Vila", "VillageProps", group, Vector3.zero, Quaternion.identity);

            var wheel = new MeshBuilder();
            A.WaterWheel(wheel);
            Emit(wheel, "Roda d'Água (Mizuguruma)", "WaterWheel", group, Ground(V(VillageCenter.x + 12f, CanalZ + 2.4f)) + Vector3.down * 0.4f, Quaternion.Euler(0f, 90f, 0f));

            // Rice seedlings in rows in most paddies (vegetation material: they sway a little), and scarecrows.
            var rows = new MeshBuilder();
            var scarecrows = new MeshBuilder();
            int index = 0, part = 0;
            foreach (var r in paddies)
            {
                index++;
                if (index % 3 == 0) continue; // some paddies only flooded, mirroring the sky
                float y = GroundY + PaddyFloor(r) + 0.1f;
                for (float x = r.xMin + 0.5f; x < r.xMax - 0.3f; x += 0.7f)
                for (float z = r.yMin + 0.5f; z < r.yMax - 0.3f; z += 0.7f)
                {
                    float g = Mathf.PerlinNoise(x * 0.3f, z * 0.3f) * 0.08f;
                    rows.color = new Color(0.42f + g, 0.68f + g, 0.26f, 0.6f);
                    rows.Face(0, new Vector3(x, y, z) + Vector3.forward * 5f, new Vector3(x - 0.07f, y, z), new Vector3(x + 0.07f, y, z), new Vector3(x + 0.03f, y + 0.3f, z));
                    rows.Face(0, new Vector3(x, y, z) + Vector3.right * 5f, new Vector3(x, y, z - 0.07f), new Vector3(x, y, z + 0.07f), new Vector3(x, y + 0.28f, z + 0.03f));
                }
                if (index % 5 == 1) AddProp(scarecrows, V(r.center.x + 3f, r.yMax + 0.6f), index * 37f, A.Scarecrow);
                if (rows.VertexCount > 40000)
                {
                    EmitVegetation(rows, "Mudas de Arroz", "RiceSeedlings" + part++, group);
                    rows = new MeshBuilder();
                }
            }
            if (rows.VertexCount > 0) EmitVegetation(rows, "Mudas de Arroz", "RiceSeedlings" + part, group);
            Emit(scarecrows, "Espantalhos (Kakashi)", "Scarecrows", group, Vector3.zero, Quaternion.identity);
        }

        private static void EmitVegetation(MeshBuilder b, string name, string meshName, Transform parent)
        {
            var mesh = SaveMesh(b.ToMesh(meshName, out _), meshName);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = vegetationMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ harbour

        private static void BuildHarbor(Transform parent)
        {
            var group = Group("Vila de Pescadores", parent);
            var piers = new MeshBuilder();
            foreach (float x in PierX)
            {
                piers.Push(new Vector3(x, GroundY + 0.25f, PierStartZ), Quaternion.Euler(0f, 180f, 0f));
                A.Pier(piers, PierLength, 3f);
                piers.Pop();
            }
            Emit(piers, "Cais", "HarborPiers", group, Vector3.zero, Quaternion.identity);
            Place(A.Lighthouse, "Lanterna do Porto (Tōmyōdai)", "HarborLighthouse", group, new Vector3(PierX[2], GroundY + 0.25f, PierStartZ - PierLength + 1.6f), 0f);

            var boat = new MeshBuilder();
            A.FishingBoat(boat, false, JSlot.ClothWhite);
            var boatMesh = SaveMesh(boat.ToMesh("FishingBoat", out int[] boatSlots), "FishingBoat");
            var sail = new MeshBuilder();
            A.FishingBoat(sail, true, JSlot.ClothWhite);
            var sailMesh = SaveMesh(sail.ToMesh("SailBoat", out int[] sailSlots), "SailBoat");
            var moored = new[] { V(117f, -57f), V(117f, -69f), V(131f, -61f), V(131f, -72f), V(107f, -64f), V(142f, -66f) };
            for (int i = 0; i < moored.Length; i++)
            {
                var go = MeshObject("Barco de Pesca", group, boatMesh, boatSlots, new Vector3(moored[i].x, SeaLevel + 0.05f, moored[i].y), Quaternion.Euler(0f, 180f + (i % 2) * 8f, 0f));
                GameObjectUtility.SetStaticEditorFlags(go, 0);
                go.AddComponent<FloatingBob>();
            }
            foreach (var (p, yaw) in new[] { (V(125f, -112f), 160f), (V(158f, -98f), 200f), (V(15f, -165f), 250f) })
            {
                var go = MeshObject("Barco a Vela", group, sailMesh, sailSlots, new Vector3(p.x, SeaLevel + 0.05f, p.y), Quaternion.Euler(0f, yaw, 0f));
                GameObjectUtility.SetStaticEditorFlags(go, 0);
                go.AddComponent<FloatingBob>();
            }

            var houses = new MeshBuilder();
            var rng = new System.Random(77);
            Vector2[] spots = { V(-20f, 8f), V(-6f, 14f), V(16f, 10f), V(28f, 4f), V(40f, 12f) };
            foreach (var offset in spots)
            {
                var p = HarborCenter + offset;
                houses.Push(new Vector3(p.x, MinGround(p, 3.5f), p.y), Quaternion.Euler(0f, YawTo(p, HarborCenter + V(0f, -20f)), 0f));
                A.FishermanHouse(houses, rng);
                houses.Pop();
            }
            AddProp(houses, HarborCenter + V(-24f, -8f), 0f, A.NetRack);
            AddProp(houses, HarborCenter + V(26f, -9f), 0f, A.NetRack);
            AddProp(houses, HarborCenter + V(12f, 4f), 180f, b => A.Stall(b, rng, JSlot.ClothIndigo));
            for (int i = 0; i < 5; i++)
                houses.Cylinder(Ground(HarborCenter + V(4f + (i % 3) * 0.8f, -6f + (i / 3) * 0.8f)), 0.32f, 0.35f, 0.75f, 8, JSlot.Wood);
            // Boats pulled up on the beach of the cape.
            foreach (var (p, yaw) in new[] { (V(48f, -150f), 75f), (V(53f, -181f), 95f) })
                AddProp(houses, p, yaw, b => A.FishingBoat(b, false, JSlot.ClothWhite));
            Emit(houses, "Casas e Redes", "FishingVillage", group, Vector3.zero, Quaternion.identity);
        }

        // ------------------------------------------------------------------ river bridges

        private static void BuildBridges(Transform parent)
        {
            var group = Group("Pontes", parent);
            var red = new MeshBuilder();
            A.ArchedBridge(red, 24f, 4.2f, 1.7f, JSlot.Vermilion, JSlot.Wood);
            Emit(red, "Ponte Vermelha (Sorihashi)", "RedArchedBridge", group, new Vector3(RedBridge.x, GroundY + 0.05f, RedBridge.y), Quaternion.Euler(0f, RoadYawAt(RedBridge), 0f));
            var plank = new MeshBuilder();
            A.PlankBridge(plank, 24f, 3.6f);
            Emit(plank, "Ponte de Madeira", "NorthRoadBridge", group, new Vector3(NorthBridge.x, GroundY + 0.15f, NorthBridge.y), Quaternion.Euler(0f, RoadYawAt(NorthBridge), 0f));
        }

        /// <summary>Direction of the road through a point that is one of its vertices.</summary>
        private static float RoadYawAt(Vector2 point)
        {
            foreach (var road in Roads)
                for (int i = 0; i < road.Length; i++)
                    if (Vector2.Distance(road[i], point) < 0.01f)
                        return YawTo(road[Mathf.Max(i - 1, 0)], road[Mathf.Min(i + 1, road.Length - 1)]);
            return 0f;
        }

        // ------------------------------------------------------------------ Susanoo's storm island (boss arena)

        private static void BuildIsland(Transform parent)
        {
            var group = Group("Ilha de Susanoo", parent);
            float top = GroundY + IslandTop;

            // Long bridge from the beach, through the great sea torii, to the island landing.
            var bridge = new MeshBuilder();
            float length = BridgeEndX - BridgeStartX + 2f, mid = (BridgeStartX + BridgeEndX) * 0.5f;
            bridge.Block(new Vector3(mid, GroundY + BridgeDeck - 0.35f, BridgeZ), new Vector3(length, 0.35f, 4f), JSlot.Wood);
            for (float x = BridgeStartX; x <= BridgeEndX + 0.01f; x += 3f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    bridge.Block(new Vector3(x, GroundY + BridgeDeck, BridgeZ + s * 1.92f), new Vector3(0.16f, 1f, 0.16f), JSlot.Vermilion);
                    bridge.Block(new Vector3(x, GroundY + SeaFloor, BridgeZ + s * 1.6f), new Vector3(0.3f, BridgeDeck - SeaFloor - 0.3f, 0.3f), JSlot.DarkWood);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                bridge.Box(new Vector3(mid, GroundY + BridgeDeck + 0.95f, BridgeZ + s * 1.92f), new Vector3(length, 0.12f, 0.14f), JSlot.Vermilion);
                bridge.Box(new Vector3(mid, GroundY + BridgeDeck + 0.5f, BridgeZ + s * 1.92f), new Vector3(length, 0.08f, 0.1f), JSlot.Vermilion);
            }
            Emit(bridge, "Ponte para a Ilha", "IslandBridge", group, Vector3.zero, Quaternion.identity);

            var seaTorii = new MeshBuilder();
            A.Torii(seaTorii, 15f, 10.5f, JSlot.Vermilion, true, 1.3f);
            for (int s = -1; s <= 1; s += 2)
                seaTorii.Cylinder(new Vector3(s * 5.25f, SeaFloor - 2f, 0f), 0.62f, 0.6f, -SeaFloor + 1.3f, 10, JSlot.Black);
            Emit(seaTorii, "Grande Torii do Mar", "SeaTorii", group, new Vector3(SeaToriiX, SeaLevel - 0.1f, BridgeZ), Quaternion.Euler(0f, 90f, 0f));

            // Dark stone, so the tall sides of the flights read with the rock of the cliff rather than as a pale block.
            var stair = new MeshBuilder();
            foreach (var piece in IslandStair)
            {
                StairSteps(stair, piece, JSlot.StoneDark);
                StairWalls(stair, piece, JSlot.StoneDark);
            }
            Emit(stair, "Escadaria em Zigue-zague", "IslandStair", group, Vector3.zero, Quaternion.identity);
            var boulders = new MeshBuilder();
            var boulderRng = new System.Random(3131);
            foreach (var p in new[] { V(-6f, 9f), V(-4f, 14f), V(-7f, -14f), V(-2f, -17f), V(2f, 17f), V(5f, -20f) }.Select(o => V(IslandStairFootX, IslandStairZ) + o))
                boulders.Blob(Ground(p) + Vector3.up * 0.8f, new Vector3(A.Range(boulderRng, 2f, 3.4f), A.Range(boulderRng, 1.6f, 3f), A.Range(boulderRng, 2f, 3.2f)), 0.3f, boulderRng.Next(1000), JSlot.StoneDark, 3, 7);
            Emit(boulders, "Rochedos ao Pé da Escada", "IslandBoulders", group, Vector3.zero, Quaternion.identity);

            var arena = new MeshBuilder();
            A.StormArena(arena, ArenaRadius, new System.Random(808));
            Emit(arena, "Palco de Pedra, Cerca de Oito Portões e Tinas de Saquê", "StormArena", group, new Vector3(ArenaCenter.x, top, ArenaCenter.y), Quaternion.identity);
            Place(b => A.Torii(b, 6.5f, 5f, JSlot.Vermilion, false, 1.1f), "Torii da Ilha", "IslandTorii", group, new Vector3(IslandEdgeX + 5.5f, top, ArenaCenter.y), 90f);

            // Weathered props around the stage: broken lanterns, rocks, wind-bent pines.
            var props = new MeshBuilder();
            var rng = new System.Random(5150);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / 8f;
                var p = ArenaCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ArenaRadius + 3.2f);
                if (Vector2.Distance(p, IslandCenter) > IslandRadius - 1.5f) continue;
                if (p.x < ArenaCenter.x - ArenaRadius) continue; // keep the entrance clear
                bool broken = rng.NextDouble() < 0.5;
                props.Push(new Vector3(p.x, top, p.y), Quaternion.Euler(broken ? A.Range(rng, -18f, 18f) : 0f, A.Range(rng, 0f, 90f), broken ? A.Range(rng, -18f, 18f) : 0f));
                A.StoneLantern(props, Vector3.zero, 1.1f, JSlot.StoneDark);
                props.Pop();
            }
            Emit(props, "Lanternas Quebradas", "IslandLanterns", group, Vector3.zero, Quaternion.identity);
            var pines = new[] { VegetationMesh("WindPine", 71, (b, s) => A.Pine(b, s, Vector3.zero, 1f, 22f)), VegetationMesh("WindPine", 72, (b, s) => A.Pine(b, s, Vector3.zero, 1f, 26f)) };
            foreach (var (p, k) in new[] { (IslandCenter + V(-10f, 20f), 0), (IslandCenter + V(16f, 10f), 1), (IslandCenter + V(8f, -20f), 0), (IslandCenter + V(-16f, -18f), 1), (IslandCenter + V(20f, -8f), 0) })
            {
                var go = Plant(pines[k], "Pinheiro Torto", group, Ground(p), A.Range(rng, 0f, 360f), A.Range(rng, 0.9f, 1.2f), 0.3f, 3f);
                go.transform.rotation = Quaternion.Euler(0f, YawTo(p, IslandCenter) + 90f, 0f);
            }

            BuildArenaFight(group, top);
        }

        /// <summary>BossArena wiring like Greece's and Mesopotamia's: trigger, rising gate on the stair, fight blockers, spawn points. Disarmed.</summary>
        private static void BuildArenaFight(Transform group, float top)
        {
            float floor = top + 0.6f;
            var landing = IslandStair[IslandStair.Length - 1];
            float landingZ = (landing.min.y + landing.max.y) * 0.5f, width = landing.max.y - landing.min.y + 0.8f;
            const float travel = 4.2f;

            // Stone slab buried in the top landing; BossArena raises it to close the stair during the fight.
            var slab = new MeshBuilder();
            slab.Block(Vector3.zero, new Vector3(0.8f, travel, width), JSlot.StoneDark);
            slab.Box(new Vector3(0.41f, travel * 0.6f, 0f), new Vector3(0.02f, 0.5f, width * 0.7f), JSlot.Straw); // a rope across it
            var gate = Emit(slab, "Portão da Arena", "ArenaGate", group, new Vector3(IslandEdgeX + 1f, GroundY + landing.y0 - travel - 0.05f, landingZ), Quaternion.identity, false);
            GameObjectUtility.SetStaticEditorFlags(gate, 0); // it moves
            var gateCollider = gate.AddComponent<BoxCollider>();
            gateCollider.center = new Vector3(0f, travel * 0.5f, 0f);
            gateCollider.size = new Vector3(0.8f, travel, width);

            // Invisible walls around the octagonal stage, switched on only during the fight.
            var blockers = new GameObject("Barreiras da Luta");
            blockers.transform.SetParent(group, false);
            float r = ArenaRadius + 1.6f, side = 2f * r * Mathf.Tan(Mathf.PI / 8f) + 1f;
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                var p = ArenaCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                Barrier(blockers.transform, new Vector3(p.x, floor + 3f, p.y), new Vector3(1f, 8f, side), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }

            var bossPoint = new GameObject("Ponto do Chefe").transform;
            bossPoint.SetParent(group, false);
            bossPoint.SetPositionAndRotation(new Vector3(ArenaCenter.x + 6f, floor, ArenaCenter.y), Quaternion.LookRotation(Vector3.left));
            var playerPoint = new GameObject("Ponto do Jogador").transform;
            playerPoint.SetParent(group, false);
            playerPoint.SetPositionAndRotation(new Vector3(ArenaCenter.x - 11f, floor, ArenaCenter.y), Quaternion.LookRotation(Vector3.right));

            var trigger = new GameObject("Gatilho da Luta");
            trigger.transform.SetParent(group, false);
            trigger.transform.position = new Vector3(ArenaCenter.x + 1f, floor + 2.5f, ArenaCenter.y);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(ArenaRadius * 1.3f, 5f, ArenaRadius * 1.3f);
            var arena = trigger.AddComponent<BossArena>();
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("armed").boolValue = false; // like the other levels: arm it once Susanoo's battle exists
            var gates = serialized.FindProperty("gates");
            gates.arraySize = 1;
            gates.GetArrayElementAtIndex(0).objectReferenceValue = gate.transform;
            serialized.FindProperty("gateTravel").floatValue = travel;
            serialized.FindProperty("fightBlockers").objectReferenceValue = blockers;
            serialized.FindProperty("bossSpawnPoint").objectReferenceValue = bossPoint;
            serialized.FindProperty("playerStartPoint").objectReferenceValue = playerPoint;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ Mount Fuji

        private static void BuildFuji(Transform parent)
        {
            var b = new MeshBuilder();
            A.SacredMountain(b, FujiRadius, FujiHeight, 3776);
            var mesh = SaveMesh(b.ToMesh("MountFuji", out _), "MountFuji");
            var go = new GameObject("Monte Fuji (ao longe)");
            go.transform.SetParent(parent, false);
            go.transform.position = FujiPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = vegetationMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ------------------------------------------------------------------ vegetation

        private static void BuildCountryside(Transform parent)
        {
            var group = Group("Vegetação", parent);
            var rng = new System.Random(2024);
            var sakura = new[] { VegetationMesh("Sakura", 11, A.Sakura), VegetationMesh("Sakura", 12, A.Sakura), VegetationMesh("Sakura", 13, A.Sakura), VegetationMesh("Sakura", 14, A.Sakura) };
            var pines = new[] { VegetationMesh("Pine", 21, A.Pine), VegetationMesh("Pine", 22, A.Pine), VegetationMesh("Pine", 23, A.Pine) };
            var maples = new[] { VegetationMesh("Maple", 31, A.Maple), VegetationMesh("Maple", 32, A.Maple), VegetationMesh("Maple", 33, A.Maple) };
            var cedars = new[] { VegetationMesh("Cedar", 41, A.Cedar), VegetationMesh("Cedar", 42, A.Cedar), VegetationMesh("Cedar", 43, A.Cedar) };
            var bamboo = new[] { VegetationMesh("Bamboo", 51, A.Bamboo), VegetationMesh("Bamboo", 52, A.Bamboo), VegetationMesh("Bamboo", 53, A.Bamboo) };
            var azaleas = new[] { VegetationMesh("Azalea", 61, A.Azalea), VegetationMesh("Azalea", 62, A.Azalea) };
            var rocks = new[] { VegetationMesh("Rock", 81, A.Rock), VegetationMesh("Rock", 82, A.Rock), VegetationMesh("Rock", 83, A.Rock) };

            Mesh Pick(Mesh[] set) => set[rng.Next(set.Length)];
            void Tree(Transform g, Mesh[] set, string name, Vector2 p, float scale, float trunk) =>
                Plant(Pick(set), name, g, Ground(p), A.Range(rng, 0f, 360f), scale * A.Range(rng, 0.88f, 1.12f), trunk, 3f);

            // Cherry trees: around the crossroads and along every road out of it (every 9 m, both sides, until the
            // road reaches a built-up place), on the castle slopes, in the shrine, temple and tea garden.
            var cherries = Group("Cerejeiras", group);
            var cherrySpots = new List<Vector2>();
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f + 0.2f;
                cherrySpots.Add(V(Spawn.x, Spawn.z) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * A.Range(rng, 15f, 21f));
            }
            foreach (int r in new[] { 0, 2, 4, 6, 7, 8, 10 })
                cherrySpots.AddRange(AlongRoad(Roads[r], 9f, 6f, 70f));
            for (int i = 0; i < 18; i++)
            {
                var p = MoatPoint(i * 11 + 3, 200, (TerraceEnd + SlopeEnd) * 0.5f + A.Range(rng, -3f, 3f));
                if (RoadDistance(p) > 5f) cherrySpots.Add(p);
            }
            foreach (var o in new[] { V(-15f, 15f), V(-20f, -12f), V(-4f, 22f), V(10f, 19f), V(-26f, 2f) }) cherrySpots.Add(ShrineCenter + o);
            foreach (var o in new[] { V(30f, -24f), V(-30f, -24f), V(30f, 25f), V(-34f, 10f) }) cherrySpots.Add(TempleCenter + o);
            foreach (var o in new[] { V(-18f, -12f), V(18f, -14f), V(-16f, 6f) }) cherrySpots.Add(TeaGarden.center + o);
            foreach (var p in cherrySpots)
                if (!BlockedForTrees(p)) Tree(cherries, sakura, "Cerejeira", p, 1f, 0.3f);

            var pineGroup = Group("Pinheiros", group);
            var pineSpots = new List<Vector2>
            {
                CastleCenter + V(14f, -12f), CastleCenter + V(16f, 10f), CastleCenter + V(-22f, 2f),
                TempleCenter + V(30f, -15f), TempleCenter + V(-34f, -24f), TempleCenter + V(4f, 26f), TempleCenter + V(-34f, 0f),
                ShrineCenter + V(-14f, 18f), ShrineCenter + V(16f, 14f),
                V(-36f, 44f), V(-36f, 66f),
            };
            // Wind-swept black pines all along the shore, a few metres inland.
            for (int i = 0; i < Coast.Length - 1; i++)
            {
                Vector2 a = Coast[i], c = Coast[i + 1], d = (c - a).normalized, land = new Vector2(-d.y, d.x);
                for (float t = 0f; t < Vector2.Distance(a, c); t += 9f)
                {
                    var p = a + d * t + land * A.Range(rng, 8f, 15f);
                    if (Mathf.Abs(p.x) < MapHalf - 6f && Mathf.Abs(p.y) < MapHalf - 6f && RoadDistance(p) > 4f && !BlockedForTrees(p)) pineSpots.Add(p);
                }
            }
            // Black pines also line the road along the cape and the south road down to it.
            foreach (var p in AlongRoad(Roads[3], 12f, 5.5f, 1000f).Concat(AlongRoad(Roads[7], 12f, 5.5f, 1000f)))
                if (Vector2.Distance(p, V(Spawn.x, Spawn.z)) > 60f && !BlockedForTrees(p)) pineSpots.Add(p);
            foreach (var p in pineSpots) Tree(pineGroup, pines, "Pinheiro", p, 1.05f, 0.3f);

            var mapleGroup = Group("Bordos (Momiji)", group);
            var mapleSpots = new List<Vector2>();
            foreach (var o in new[] { V(17f, -5f), V(2f, 17f), V(15f, -15f), V(-3f, -15f), V(-19f, 1f), V(19f, 3f) }) mapleSpots.Add(TeaGarden.center + o);
            foreach (var o in new[] { V(-30f, -15f), V(8f, 24f), V(-6f, -24f) }) mapleSpots.Add(TempleCenter + o);
            foreach (var o in new[] { V(-17f, 12f), V(8f, -18f) }) mapleSpots.Add(ShrineCenter + o);
            mapleSpots.AddRange(new[] { V(-48f, 46f), V(-24f, 46f) });
            foreach (var p in mapleSpots)
                if (!BlockedForTrees(p)) Tree(mapleGroup, maples, "Bordo", p, 1f, 0.25f);

            var bambooGroup = Group("Bambuzal", group);
            for (float x = BambooGrove.xMin + 2f; x < BambooGrove.xMax - 2f; x += 4f)
            for (float z = BambooGrove.yMin + 2f; z < BambooGrove.yMax - 2f; z += 4f)
            {
                var p = V(x + A.Range(rng, -1.2f, 1.2f), z + A.Range(rng, -1.2f, 1.2f));
                if (RoadDistance(p) < 3.6f) continue;
                Plant(Pick(bamboo), "Bambu", bambooGroup, Ground(p), A.Range(rng, 0f, 360f), A.Range(rng, 0.9f, 1.15f), 0.9f, 4f);
            }

            var cedarGroup = Group("Cedros (Sugi)", group);
            int cedars0 = 0;
            float terrainHalf = TerrainSize * 0.5f;
            for (int i = 0; i < 24000 && cedars0 < 950; i++)
            {
                var p = V(A.Range(rng, -terrainHalf + 4f, terrainHalf - 4f), A.Range(rng, -150f, terrainHalf - 4f));
                float h = GroundAt(p) - GroundY;
                bool hillside = Vector2.Distance(p, ShrineCenter) > ShrineRadius + 6f && Vector2.Distance(p, ShrineCenter) < ShrineFalloff;
                if (hillside) { ShrinePathInfo(p, out float d, out _); if (d < ShrinePathHalf + 4f) continue; }
                if (!(h > 4f && h < 95f) && !hillside) continue;
                if (BlockedForTrees(p)) continue;
                // Past the barriers the trees are only scenery: bigger, so the far slopes read as forest.
                float outside = Mathf.Max(Mathf.Abs(p.x) - MapHalf, p.y - MapHalf, 0f);
                Plant(Pick(cedars), "Cedro", cedarGroup, Ground(p) - Vector3.up * 0.2f, A.Range(rng, 0f, 360f), A.Range(rng, 0.8f, 1.25f) * (1f + outside / 160f), 0.35f, 4f);
                cedars0++;
            }

            // Small woods on the flat land north of the castle and by the shrine hill, so those meadows are not bare.
            var groveGroup = Group("Bosques", group);
            foreach (var (c, r) in new[] { (V(-60f, 228f), 18f), (V(58f, 216f), 16f), (V(170f, 214f), 18f), (V(178f, 110f), 14f) })
            {
                int count = Mathf.RoundToInt(r * r / 26f);
                for (int i = 0; i < count; i++)
                {
                    float a = A.Range(rng, 0f, Mathf.PI * 2f), d = r * Mathf.Sqrt(A.Range(rng, 0f, 1f));
                    var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (BlockedForTrees(p)) continue;
                    int kind = rng.Next(10);
                    if (kind < 6) Plant(Pick(cedars), "Cedro", groveGroup, Ground(p) - Vector3.up * 0.2f, A.Range(rng, 0f, 360f), A.Range(rng, 0.85f, 1.2f), 0.35f, 4f);
                    else if (kind < 8) Tree(groveGroup, maples, "Bordo", p, 1f, 0.25f);
                    else Tree(groveGroup, sakura, "Cerejeira", p, 1f, 0.3f);
                }
            }

            var bushGroup = Group("Azaleias", group);
            int bushes = 0;
            for (int i = 0; i < 5000 && bushes < 170; i++)
            {
                var p = V(A.Range(rng, -190f, 205f), A.Range(rng, -125f, 215f));
                float h = GroundAt(p) - GroundY;
                if (h < -0.4f || h > 6f || BlockedForTrees(p) || RoadDistance(p) < 4.5f) continue;
                Plant(Pick(azaleas), "Azaleia", bushGroup, Ground(p), A.Range(rng, 0f, 360f), A.Range(rng, 0.8f, 1.3f), 0f, 0f);
                bushes++;
            }
            foreach (var p in new[] { TeaGarden.center + V(19f, 5f), TeaGarden.center + V(-2f, 9f), TeaGarden.center + V(-10f, -13f), TeaGarden.center + V(9f, -5f), CastleCenter + V(22f, 8f) })
                Plant(Pick(azaleas), "Azaleia", bushGroup, Ground(p), A.Range(rng, 0f, 360f), 1.1f, 0f, 0f);

            var rockGroup = Group("Rochas", group);
            int rockCount = 0;
            for (int i = 0; i < 3000 && rockCount < 90; i++)
            {
                var p = V(A.Range(rng, -MapHalf + 5f, MapHalf - 5f), A.Range(rng, -MapHalf + 5f, MapHalf - 5f));
                float h = GroundAt(p) - GroundY;
                bool island = Vector2.Distance(p, IslandCenter) < IslandFoot && Vector2.Distance(p, IslandCenter) > IslandRadius + 1f && Mathf.Abs(p.y - IslandStairZ) > 16f;
                bool beach = CoastDistanceAt(p) > 1f && CoastDistanceAt(p) < 7f && RectRamp(p, HarborCenter, V(44f, 20f), 0.01f) >= 1f;
                if (RoadDistance(p) < 5.5f || Vector2.Distance(p, IslandCenter) < IslandFoot + 2f && Mathf.Abs(p.y - BridgeZ) < 6f) continue;
                if (!island && !beach && !(h > 8f && !BlockedForTrees(p))) continue;
                var go = Plant(Pick(rocks), "Rocha", rockGroup, Ground(p) - Vector3.up * 0.3f, A.Range(rng, 0f, 360f), A.Range(rng, 0.8f, 2.4f), 0f, 0f);
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                collider.convex = true;
                rockCount++;
            }
        }

        /// <summary>Points beside a road, every <paramref name="step"/> m on alternate sides, up to <paramref name="maxLength"/> m from its start.</summary>
        private static IEnumerable<Vector2> AlongRoad(Vector2[] road, float step, float offset, float maxLength)
        {
            float walked = 0f;
            int k = 0;
            for (int i = 0; i < road.Length - 1 && walked < maxLength; i++)
            {
                Vector2 a = road[i], c = road[i + 1], d = (c - a).normalized, side = new Vector2(-d.y, d.x);
                for (float t = step * 0.5f; t < Vector2.Distance(a, c) && walked + t < maxLength; t += step)
                    yield return a + d * t + side * (offset * ((k++ & 1) == 0 ? 1f : -1f));
                walked += Vector2.Distance(a, c);
            }
        }

        /// <summary>
        /// Things along the roads between the places, so walking from one to the next is never empty: stone lanterns,
        /// pairs of Jizo, little wayside shrines (hokora) with a red torii, benches.
        /// </summary>
        private static void BuildRoadside(Transform parent)
        {
            var group = Group("Beira das Estradas", parent);
            var b = new MeshBuilder();
            var rng = new System.Random(606);
            foreach (int r in new[] { 2, 3, 4, 5, 6, 7, 8, 9, 10 })
            {
                foreach (var p in AlongRoad(Roads[r], 26f, 3.8f, 1000f))
                {
                    if (BlockedForProps(p)) continue;
                    A.StoneLantern(b, Ground(p), 0.85f);
                }
            }
            foreach (var (p, yaw) in new[] { (V(-70f, 0f), 200f), (V(6f, 64f), 270f), (V(96f, -36f), 60f), (V(55f, -128f), 150f), (V(-104f, -18f), 120f) })
            {
                if (BlockedForProps(p)) continue;
                b.Push(Ground(p), Quaternion.Euler(0f, yaw, 0f));
                A.Jizo(b, Vector3.zero, 0f);
                A.Jizo(b, new Vector3(0.75f, 0f, 0.1f), 0f);
                b.Pop();
            }
            foreach (var (p, yaw) in new[] { (V(-52f, 26f), 250f), (V(58f, -150f), 270f), (V(40f, 94f), 220f), (V(-110f, 60f), 90f) })
            {
                if (BlockedForProps(p)) continue;
                b.Push(Ground(p), Quaternion.Euler(0f, yaw, 0f));
                A.Honden(b, 0.28f);
                b.Push(new Vector3(0f, 0f, 3.2f), Quaternion.identity);
                A.Torii(b, 2.3f, 1.6f, JSlot.Vermilion, false, 0.8f);
                b.Pop();
                b.Pop();
            }
            foreach (var (p, yaw) in new[] { (V(30f, 10f), 160f), (V(-20f, -2f), 5f), (V(82f, -40f), 30f) })
            {
                if (BlockedForProps(p)) continue;
                AddProp(b, p, yaw, x => { x.Block(Vector3.zero, new Vector3(1.8f, 0.45f, 0.5f), JSlot.Wood); });
            }
            Emit(b, "Lanternas, Jizō e Pequenos Santuários", "RoadsideProps", group, Vector3.zero, Quaternion.identity);
        }

        private static readonly Rect TeaField = new Rect(-50f, -104f, 36f, 42f);
        private static readonly Rect VegetablePlots = new Rect(32f, -58f, 32f, 22f);
        private const float TeaRowSpacing = 2.8f;
        private static float TeaPathX(int k) => TeaField.xMin + 1f + TeaRowSpacing * (k + 0.5f); // between rows k and k + 1

        /// <summary>
        /// Fields that fill the open land between the places: a tea field (chabatake) south of the crossroads, and a
        /// farmhouse with its vegetable plots beside the road to the harbour.
        /// </summary>
        private static void BuildFarmland(Transform parent)
        {
            var group = Group("Campos (Chá e Hortas)", parent);
            var rng = new System.Random(311);

            // Rounded hedges in long rows, trimmed level on top (where the young, lighter leaves grow), with narrow
            // paths between them.
            var tea = new MeshBuilder();
            for (float x = TeaField.xMin + 1f; x < TeaField.xMax; x += TeaRowSpacing)
            for (float z = TeaField.yMin + 1f; z < TeaField.yMax - 1f; z += 3f)
            {
                var p = V(x, z + 1.5f);
                if (RoadDistance(p) < 3.5f || RiverDistanceAt(p) < 12f || CoastDistanceAt(p) < 8f) continue;
                var g = Ground(p) - Vector3.up * 0.15f;
                tea.Block(g, new Vector3(1.45f, 0.75f, 3.05f), JSlot.Moss);
                tea.Block(g + Vector3.up * 0.75f, new Vector3(1.15f, 0.25f, 3.05f), JSlot.Bamboo);
            }
            Emit(tea, "Plantação de Chá (Chabatake)", "TeaField", group, Vector3.zero, Quaternion.identity, false);

            // Ridged soil with young plants, a farmhouse, its well and a scarecrow.
            var plots = new MeshBuilder();
            for (float x = VegetablePlots.xMin + 1f; x < VegetablePlots.xMax - 1f; x += 1.6f)
            for (float z = VegetablePlots.yMin + 1f; z < VegetablePlots.yMax - 1f; z += 2f)
            {
                var p = V(x, z + 1f);
                if (RoadDistance(p) < 3.5f) continue;
                var g = Ground(p) - Vector3.up * 0.1f;
                plots.Block(g, new Vector3(0.9f, 0.3f, 2.02f), JSlot.Clay);
                if (rng.Next(4) > 0) plots.Block(g + Vector3.up * 0.3f, new Vector3(0.45f, 0.35f, 0.45f), JSlot.Bamboo);
            }
            Emit(plots, "Hortas", "VegetablePlots", group, Vector3.zero, Quaternion.identity, false);

            var farm = new MeshBuilder();
            var house = V(VegetablePlots.xMax + 7f, VegetablePlots.center.y);
            farm.Push(new Vector3(house.x, MinGround(house, 5f), house.y), Quaternion.Euler(0f, YawTo(house, V(60f, -22f)), 0f));
            A.Minka(farm, rng);
            farm.Pop();
            AddProp(farm, V(VegetablePlots.xMax + 4f, VegetablePlots.yMin - 2f), 0f, A.Well);
            AddProp(farm, V(VegetablePlots.center.x, VegetablePlots.yMax + 1.2f), 30f, A.Scarecrow);
            Emit(farm, "Casa de Camponês", "Farmstead", group, Vector3.zero, Quaternion.identity);
        }

        private static bool BlockedForProps(Vector2 p) =>
            RoadDistance(p) < 2.8f || RiverDistanceAt(p) < 10.5f || CoastDistanceAt(p) < 3f || CastleDistance(p) < MoatOuter + 3f ||
            RectRamp(p, V(8f, 55f), V(34f, 32f), 0.01f) < 1f || RectRamp(p, TempleCenter, TempleHalf + V(1f, 1f), 0.01f) < 1f ||
            TeaGarden.Contains(p) || BambooGrove.Contains(p) || VillageRect.Contains(p) || PaddyArea.Contains(p) ||
            TeaField.Contains(p) || VegetablePlots.Contains(p) || Vector2.Distance(p, V(VegetablePlots.xMax + 7f, VegetablePlots.center.y)) < 9f ||
            Vector2.Distance(p, ShrineCenter) < ShrineRadius + 2f || Vector2.Distance(p, V(Spawn.x, Spawn.z)) < 10f ||
            RectRamp(p, HarborCenter, V(40f, 16f), 0.01f) < 1f;

        /// <summary>Places where trees must not grow: buildings, plazas, roads, water, the island top.</summary>
        private static bool BlockedForTrees(Vector2 p)
        {
            if (InFujiSight(p)) return true;
            if (Vector2.Distance(p, V(Spawn.x, Spawn.z)) < 11f) return true;
            if (RoadDistance(p) < 4f || RiverDistanceAt(p) < 12f) return true;
            if (CoastDistanceAt(p) < 6f) return true;
            float castle = CastleDistance(p);
            if (castle < -2f && Vector2.Distance(p, CastleCenter + V(-5f, 5f)) < 20f) return true; // keep
            if (castle > MoatInner - 3f && castle < MoatOuter + 3f) return true;
            if (castle > -1.5f && castle < WallRun + 2f) return true;
            if (NearTurret(p, 7f)) return true;
            if (Mathf.Abs(p.y - CastleStairZ) < 8f && p.x > CastleCenter.x + CastlePlateau.x - 8f && p.x < CastleCenter.x + CastlePlateau.x + 22f) return true;
            if (RectRamp(p, V(8f, 55f), V(37f, 32f), 0.01f) < 1f) return true;     // town
            if (RectRamp(p, V(-36f, 45f), V(13f, 22f), 0.01f) < 1f) return true;   // samurai houses
            if (RectRamp(p, TempleCenter, TempleHalf + V(2f, 2f), 0.01f) < 1f)
            {
                // Inside the precinct only in the open corners, not on buildings or the garden.
                Vector2 t = p - TempleCenter;
                if (Mathf.Abs(t.y) < 14f) return true;
                if (Vector2.Distance(t, PagodaOffset) < 9f || Vector2.Distance(t, BellOffset) < 6f) return true;
                if (t.x > ZenOffset.x - 14f && t.x < ZenOffset.x + 14f && t.y > ZenOffset.y - 8f && t.y < ZenOffset.y + 7f) return true;
                if (Mathf.Abs(Mathf.Abs(t.x) - TempleHalf.x) < 2f || Mathf.Abs(Mathf.Abs(t.y) - TempleHalf.y) < 2f) return true;
            }
            if (Vector2.Distance(p, ShrineCenter) < ShrineRadius - 2f)
            {
                Vector2 t = p - ShrineCenter;
                if (t.x > -20f && t.x < 27f && Mathf.Abs(t.y + 2f) < 12f) return true;
                if (Vector2.Distance(t, V(-2f, 12f)) < 9f || Vector2.Distance(t, V(-11f, -11f)) < 4f || Vector2.Distance(t, V(-9f, 20f)) < 4f) return true;
            }
            if (TeaGarden.Contains(p))
            {
                Vector2 tc = TeaGarden.center;
                if (PondDistance(p) < 1.15f || Vector2.Distance(p, tc + TeaHouseOffset) < 5f || Mathf.Abs(p.x - PondBridgeX) < 2.5f) return true;
                if (DistanceToSegment(p, TeaGate, tc + TeaHouseOffset) < 2.5f) return true;
            }
            if (Mathf.Abs(Mathf.Abs(p.x - TeaGarden.center.x) - TeaGarden.width * 0.5f) < 1.5f && Mathf.Abs(p.y - TeaGarden.center.y) < TeaGarden.height * 0.5f + 1.5f) return true;
            if (BambooGrove.Contains(p)) return true;
            if (VillageRect.Contains(p) || PaddyArea.Contains(p)) return true;
            if (TeaField.Contains(p) || VegetablePlots.Contains(p) || Vector2.Distance(p, V(VegetablePlots.xMax + 7f, VegetablePlots.center.y)) < 9f) return true;
            if (RectRamp(p, HarborCenter, V(40f, 16f), 0.01f) < 1f) return true;
            if (Vector2.Distance(p, IslandCenter) < IslandFoot + 4f) return true;
            if (Mathf.Abs(p.y - CanalZ) < 4f && p.x > CanalFromX - 2f && p.x < CanalToX + 2f) return true;
            return false;
        }

        // ------------------------------------------------------------------ points of interest and people

        private static void BuildPoiTriggers(Transform parent, Dictionary<string, PointOfInterestData> pois)
        {
            var group = Group("Pontos de Interesse", parent);
            float shrineTop = GroundY + ShrineHeight, castleTop = GroundY + CastleTop;
            Vector3 OnShrine(float dx, float dz) => new Vector3(ShrineCenter.x + dx, shrineTop + 2f, ShrineCenter.y + dz);
            Trigger(group, "POI - Cerejeiras", pois["japan_sakura"], Ground(V(0.5f, 16f)) + Vector3.up * 2f, new Vector3(24f, 8f, 12f));
            Trigger(group, "POI - Cidade-Castelo", pois["japan_castle_town"], Ground(V(1f, 30f)) + Vector3.up * 2f, new Vector3(16f, 8f, 8f));
            Trigger(group, "POI - Castelo", pois["japan_castle"], new Vector3(CastleCenter.x + CastlePlateau.x - 9f, castleTop + 2f, CastleStairZ), new Vector3(12f, 8f, 18f));
            Trigger(group, "POI - Forja de Espadas", pois["japan_forge"], Ground(V(StreetX(ForgeZ) + 6f, ForgeZ)) + Vector3.up * 2f, new Vector3(10f, 8f, 12f));
            Trigger(group, "POI - Santuário Inari", pois["japan_inari_shrine"], Ground(ShrinePath[0]) + Vector3.up * 2f, new Vector3(12f, 8f, 12f));
            Trigger(group, "POI - Palco de Nô", pois["japan_noh"], OnShrine(-2f, 5f), new Vector3(14f, 8f, 6f));
            Trigger(group, "POI - Monte Fuji", pois["japan_fuji"], OnShrine(-9f, 19f), new Vector3(12f, 8f, 6f));
            Trigger(group, "POI - Templo Budista", pois["japan_temple"], Ground(TempleCenter + V(TempleHalf.x - 5f, 0f)) + Vector3.up * 2f, new Vector3(10f, 8f, 12f));
            Trigger(group, "POI - Jardim Zen", pois["japan_zen_garden"], Ground(TempleCenter + ZenOffset + V(0f, -6f)) + Vector3.up * 2f, new Vector3(24f, 8f, 5f));
            Trigger(group, "POI - Casa de Chá", pois["japan_tea_house"], Ground(TeaGate + V(4f, 0f)) + Vector3.up * 2f, new Vector3(8f, 8f, 10f));
            Trigger(group, "POI - Bambuzal", pois["japan_bamboo"], Ground(V(150f, 62f)) + Vector3.up * 2f, new Vector3(8f, 10f, 12f));
            Trigger(group, "POI - Arrozais", pois["japan_rice"], Ground(V(-102f, -27f)) + Vector3.up * 2f, new Vector3(14f, 8f, 14f));
            Trigger(group, "POI - Vila dos Agricultores", pois["japan_village"], Ground(VillageCenter) + Vector3.up * 2f, new Vector3(20f, 8f, 20f));
            Trigger(group, "POI - Vila de Pescadores", pois["japan_harbor"], Ground(HarborCenter + V(-8f, 2f)) + Vector3.up * 2f, new Vector3(20f, 8f, 12f));
            Trigger(group, "POI - Torii do Mar", pois["japan_sea_torii"], new Vector3(SeaToriiX - 12f, GroundY + BridgeDeck + 2f, BridgeZ), new Vector3(8f, 6f, 5f));
            Trigger(group, "POI - Ilha de Susanoo", pois["japan_storm_island"], new Vector3(BridgeEndX - 1f, GroundY + BridgeDeck + 2f, BridgeZ), new Vector3(6f, 6f, 5f));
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
            float shrineTop = GroundY + ShrineHeight, castleTop = GroundY + CastleTop;
            var talkers = new (string name, Vector2 p, float yaw, int cloth, string dialogue, float y)[]
            {
                ("Samurai", V(CastleCenter.x + CastlePlateau.x - 5f, CastleStairZ - 3f), 90f, JSlot.ClothIndigo, "Samurai", castleTop),
                ("Viajante", V(9f, 8f), 200f, JSlot.ClothOchre, "Traveler", float.NaN),
                ("Miko", ShrineCenter + V(-9.5f, 1f), 240f, JSlot.ClothRed, "Miko", shrineTop),
                ("Monge", TempleCenter + V(7f, 3f), 90f, JSlot.ClothBrown, "Monk", float.NaN),
                ("Mestre do Chá", TeaGarden.center + V(5f, 13f), -90f, JSlot.ClothBrown, "Tea Master", float.NaN),
                ("Agricultora", VillageCenter + V(-7f, 6f), 20f, JSlot.ClothIndigo, "Farmer", float.NaN),
                ("Pescador", HarborCenter + V(-8f, -4f), 300f, JSlot.ClothIndigo, "Fisherman", float.NaN),
                ("Ferreiro", V(StreetX(ForgeZ) + 7.5f, ForgeZ - 3f), -90f, JSlot.ClothBrown, "Swordsmith", float.NaN),
                ("Ator de Nô", ShrineCenter + V(-8f, 6.5f), 160f, JSlot.ClothWhite, "Noh Actor", shrineTop),
            };
            foreach (var t in talkers)
            {
                var position = Ground(t.p);
                if (!float.IsNaN(t.y)) position.y = t.y;
                Character(group, t.name, t.p, t.yaw, t.cloth, dialogues[t.dialogue], position);
            }

            // Colour means "this person speaks": every resident without a dialogue wears the same undyed linen.
            var residents = new (string name, Vector2 p, float yaw, int cloth, float y)[]
            {
                ("Viajante", V(-28f, 7f), 260f, JSlot.ClothPlain, float.NaN),
                ("Mercador Ambulante", V(42f, -10f), 110f, JSlot.ClothPlain, float.NaN),
                ("Mercador", MarketCenter + V(-6f, -3f), 90f, JSlot.ClothPlain, float.NaN),
                ("Mercadora", MarketCenter + V(6f, 3f), 230f, JSlot.ClothPlain, float.NaN),
                ("Cliente", MarketCenter + V(-2f, 4f), 160f, JSlot.ClothPlain, float.NaN),
                ("Cliente", MarketCenter + V(3f, -4f), 300f, JSlot.ClothPlain, float.NaN),
                ("Samurai", V(-3f, 66f), 180f, JSlot.ClothPlain, float.NaN),
                ("Moradora", V(5f, 82f), 0f, JSlot.ClothPlain, float.NaN),
                ("Guarda", V(CastleCenter.x - 4f, 96f), 180f, JSlot.ClothPlain, float.NaN),
                ("Guarda", V(CastleCenter.x + 4f, 96f), 180f, JSlot.ClothPlain, float.NaN),
                ("Samurai", CastleCenter + V(4f, -6f), 135f, JSlot.ClothPlain, castleTop),
                ("Peregrino", ShrinePath[0] + V(-4f, -3f), 70f, JSlot.ClothPlain, float.NaN),
                ("Peregrina", ShrineCenter + V(0f, -10f), 0f, JSlot.ClothPlain, shrineTop),
                ("Peregrino", V(-86f, 44f), 330f, JSlot.ClothPlain, float.NaN),
                ("Monge", TempleCenter + V(15f, -17f), 0f, JSlot.ClothPlain, float.NaN),
                ("Visitante", TempleCenter + ZenOffset + V(5f, -6f), 0f, JSlot.ClothPlain, float.NaN),
                ("Agricultor", V(-170f, -40f), 90f, JSlot.ClothPlain, float.NaN),
                ("Agricultor", V(-115f, -108f), 270f, JSlot.ClothPlain, float.NaN),
                ("Criança", VillageCenter + V(6f, 3f), 300f, JSlot.ClothPlain, float.NaN),
                ("Pescadora", HarborCenter + V(10f, 8f), 120f, JSlot.ClothPlain, float.NaN),
                ("Pescador", V(PierX[0], PierStartZ - 12f), 180f, JSlot.ClothPlain, GroundY + 0.25f),
                ("Pescador", V(50f, -146f), 120f, JSlot.ClothPlain, float.NaN),
                ("Colhedora de Chá", V(TeaPathX(5), TeaField.center.y + 6f), 90f, JSlot.ClothPlain, float.NaN),
                ("Colhedora de Chá", V(TeaPathX(8), TeaField.center.y - 8f), 270f, JSlot.ClothPlain, float.NaN),
                ("Camponês", V(VegetablePlots.center.x + 4f, VegetablePlots.center.y), 200f, JSlot.ClothPlain, float.NaN),
            };
            foreach (var r in residents)
            {
                var position = Ground(r.p);
                if (!float.IsNaN(r.y)) position.y = r.y;
                Character(group, r.name, r.p, r.yaw, r.cloth, null, position);
            }
        }

        internal static GameObject Character(Transform parent, string name, Vector2 p, float yaw, int cloth, DialogueAsset dialogue, Vector3 exact)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(exact, Quaternion.Euler(0f, yaw, 0f));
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
                for (int i = 0; i < materials.Length; i++) materials[i] = Cloth(cloth);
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

        /// <summary>A cloth material by palette slot, also when the scene is not being built (the narrative setup alone).</summary>
        internal static Material Cloth(int slot) => (palette ?? (palette = CreatePalette()))[slot];

        /// <summary>Read-only view of the placement constants for <see cref="JapanNarrativeSetup"/>, so the builder's own stay private.</summary>
        internal static class Layout
        {
            public const float GroundY = JapanSceneBuilder.GroundY, ForgeZ = JapanSceneBuilder.ForgeZ, ShrineHeight = JapanSceneBuilder.ShrineHeight;
            public const float PierStartZ = JapanSceneBuilder.PierStartZ, PierLength = JapanSceneBuilder.PierLength, BridgeZ = JapanSceneBuilder.BridgeZ;
            public const float BridgeDeck = JapanSceneBuilder.BridgeDeck, BridgeStartX = JapanSceneBuilder.BridgeStartX, BridgeEndX = JapanSceneBuilder.BridgeEndX;
            public const float ArenaRadius = JapanSceneBuilder.ArenaRadius;
            public static readonly Vector2 ShrineCenter = JapanSceneBuilder.ShrineCenter, HarborCenter = JapanSceneBuilder.HarborCenter;
            public static float[] PierX => JapanSceneBuilder.PierX;
            public static Vector2 ArenaCenter => JapanSceneBuilder.ArenaCenter;
            public static float IslandTop => JapanSceneBuilder.IslandTop;
            public static float IslandEdgeX => JapanSceneBuilder.IslandEdgeX;
            public static float StreetX(float z) => JapanSceneBuilder.StreetX(z);
        }
    }
}
