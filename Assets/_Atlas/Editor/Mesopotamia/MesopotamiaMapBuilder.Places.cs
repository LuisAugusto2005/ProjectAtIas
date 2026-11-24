using System;
using System.Collections.Generic;
using System.Linq;
using Atlas.Dialogue;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    public static partial class MesopotamiaMapBuilder
    {
        private const string Packs = "Assets/MesoThingos";
        private const string BuildingsPath = Packs + "/Low Poly Desert Buildings/Buildlings/";
        private const string FramesPath = Packs + "/Low Poly Desert Buildings/Building Frames/";
        private const string MiscPath = Packs + "/Low Poly Desert Buildings/Miscellaneous/";
        private const string CastlePath = Packs + "/MODULAR CASTLE ASSETS/";
        private const string CharacterModel = "Assets/_Atlas/Models/Player/Placeholder/_CharacterCubeGuy.fbx";
        private const string IdleControllerPath = "Assets/_Atlas/Dialogue/GuideIdle.controller";
        private const string IdleClip = "Assets/_Atlas/Models/Player/Placeholder/Idle.anim";
        private const string SittingClip = "Assets/_Atlas/Models/Player/Placeholder/Sitting Idle.anim";

        // ---------------------------------------------------------------- Layout de Uruk (X/Z do mundo, em metros)

        private const float WallScale = 2f; // igual às muralhas que já estavam na cena

        // Muralha externa: começa no fim da muralha leste existente, dá a volta pela cidade e termina no fim da oeste.
        // O trecho sul (com o portão) é a muralha que já estava na cena.
        private static readonly Vector2[] RingControl =
        {
            new Vector2(18.16f, 46.83f), new Vector2(38f, 54f), new Vector2(68f, 72f), new Vector2(96f, 102f), new Vector2(110f, 140f),
            new Vector2(106f, 182f), new Vector2(86f, 220f), new Vector2(48f, 244f), new Vector2(-10f, 254f), new Vector2(-68f, 246f),
            new Vector2(-108f, 222f), new Vector2(-134f, 186f), new Vector2(-144f, 140f), new Vector2(-136f, 96f), new Vector2(-110f, 62f),
            new Vector2(-74f, 44f), new Vector2(-50f, 38f), new Vector2(-32.36f, 36.4f)
        };
        private static readonly Vector2[] SouthClosure =
        {
            new Vector2(-32.36f, 27.5f), new Vector2(-28.5f, 24.2f), new Vector2(-20f, 21.3f), new Vector2(11.5f, 21.3f), new Vector2(15f, 25f), new Vector2(18.16f, 29.15f)
        };
        private static readonly Vector2 WestGateWanted = new Vector2(-144f, 140f);
        private static readonly Vector2 NorthGateWanted = new Vector2(-10f, 254f);
        private static readonly Vector2 EastGateWanted = new Vector2(110f, 140f);

        private static readonly Vector2 SouthGate = new Vector2(-10.8f, 21.3f); // portão que já existia
        private static readonly Vector2 PlayerStart = new Vector2(0.5f, -3f);
        private static readonly Vector2 MarketCenter = new Vector2(-10f, 32f);

        // Eanna: pátio de 70 x 60 m (a arena) com o zigurate no fundo; o santuário inteiro tem 76 x 101 m
        private const float EannaX = -8f, EannaSouthZ = 110f;
        private static readonly Rect EannaRect = Rect.MinMaxRect(EannaX - 38.5f, EannaSouthZ - 6.5f, EannaX + 38.5f, EannaSouthZ + 95.5f);
        private static readonly Rect EannaForecourt = Rect.MinMaxRect(EannaX - 15f, EannaSouthZ - 18f, EannaX + 15f, EannaSouthZ - 6f);

        // Distrito de Anu: terraço alto com o Templo Branco, escadaria virada para o leste
        private static readonly Vector2 AnuCenter = new Vector2(-95f, 150f);
        private static readonly Rect AnuRect = Rect.MinMaxRect(-119f, 127f, -55.5f, 173f);
        private static Vector2 AnuStairFoot => new Vector2(AnuCenter.x + 37.6f, AnuCenter.y);

        private static readonly Vector2 ScribeCorner = new Vector2(47f, 95f);
        private static readonly Vector2 BrickYardPos = new Vector2(-44f, 6f);
        private static readonly Vector2 VillagePos = new Vector2(-95f, 26f);
        private static readonly Rect HarborArea = Rect.MinMaxRect(-62f, -12f, 58f, 19f);
        private static readonly float[] PierX = { -34f, 20f, 46f };
        private static readonly Rect[] Groves =
        {
            Rect.MinMaxRect(62f, -8f, 120f, 40f),      // palmeiral a leste do porto
            Rect.MinMaxRect(-175f, -150f, 175f, -70f), // outra margem do rio
            Rect.MinMaxRect(-140f, 30f, -112f, 80f)    // sudoeste, entre a muralha e o rio
        };

        private static readonly string[] HousePool =
        {
            BuildingsPath + "Large Building A.fbx", BuildingsPath + "Large Building B.fbx", BuildingsPath + "Large Building C.fbx",
            BuildingsPath + "Large Building D.fbx", BuildingsPath + "Medium Building A.fbx", BuildingsPath + "Medium Building B.fbx",
            BuildingsPath + "Small Building A.fbx", BuildingsPath + "Small Building A.fbx"
        };

        // ---------------------------------------------------------------- Planejamento (só matemática, antes de criar objetos)

        private struct WallPiece
        {
            public Vector2 Position;
            public float Yaw;
            public float Length;
            public bool Gate;
        }

        private struct Bridge
        {
            public Vector2 Center;
            public Vector2 Dir;    // sentido da estrada
            public float Length;   // vão sobre a água
            public float Width;
            public WaterLine OverWater;
        }

        private struct Pier
        {
            public Vector2 Start;  // na margem
            public Vector2 Dir;    // para dentro do rio
        }

        private static List<Vector2> ring, cityPolygon;
        private static readonly List<WallPiece> wallPlan = new List<WallPiece>();
        private static readonly List<Vector2> towerSpots = new List<Vector2>();
        private static readonly List<Bridge> bridges = new List<Bridge>();
        private static readonly List<Pier> piers = new List<Pier>();
        private static readonly List<Vector2> courtyardPalms = new List<Vector2>();
        private static bool wallAlongX;
        private static float wallBaseLength;
        private static Vector2 westGate, northGate, eastGate, westOut, northOut, eastOut;

        private static Vector3 merchantSpot, scribeSpot, studentSpot, boatmanSpot, priestSpot, farmerSpot;
        private static float merchantYaw, scribeYaw, boatmanYaw, priestYaw, farmerYaw;
        private static Vector2 shadufSpot;

        private static void ResetPlaces()
        {
            wallPlan.Clear();
            towerSpots.Clear();
            bridges.Clear();
            piers.Clear();
            courtyardPalms.Clear();
            merchantSpot = scribeSpot = studentSpot = boatmanSpot = priestSpot = farmerSpot = Vector3.zero;
        }

        private static void PlanWalls()
        {
            Bounds b = LocalBounds(CastlePath + "Stone_Wall.fbx");
            wallAlongX = b.size.x >= b.size.z;
            wallBaseLength = Mathf.Max(0.5f, wallAlongX ? b.size.x : b.size.z);
            ring = SmoothLine(RingControl, wallBaseLength * WallScale);
            cityPolygon = new List<Vector2>(ring);
            cityPolygon.AddRange(SouthClosure);

            int west = NearestPiece(WestGateWanted), north = NearestPiece(NorthGateWanted), east = NearestPiece(EastGateWanted);
            for (int i = 0; i < ring.Count - 1; i++)
            {
                Vector2 a = ring[i], c = ring[i + 1], mid = (a + c) * 0.5f;
                Vector2 dir = (c - a).normalized;
                // Ponto de partida anti-horário: a direita de quem anda é sempre o lado de fora
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - 90f;
                if (waters.Any(w => !w.IsRiver && Distance(mid, w.Points) < w.HalfWidth + 3.5f))
                {
                    towerSpots.Add(a); // portão d'água: o canal passa entre duas torres
                    towerSpots.Add(c);
                    continue;
                }
                bool gate = i == west || i == north || i == east;
                wallPlan.Add(new WallPiece { Position = mid, Yaw = yaw, Length = Vector2.Distance(a, c), Gate = gate });
                if (gate)
                {
                    towerSpots.Add(a);
                    towerSpots.Add(c);
                    if (i == west) { westGate = mid; westOut = RightOf(dir); }
                    if (i == north) { northGate = mid; northOut = RightOf(dir); }
                    if (i == east) { eastGate = mid; eastOut = RightOf(dir); }
                }
                else if (i % 5 == 0) towerSpots.Add(a);
            }
        }

        private static int NearestPiece(Vector2 p)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < ring.Count - 1; i++)
            {
                float d = ((ring[i] + ring[i + 1]) * 0.5f - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private static void PlanRoads()
        {
            void Road(float halfWidth, params Vector2[] points) => roads.Add((SmoothLine(points, 1.5f), halfWidth));
            var V = new Func<float, float, Vector2>((x, z) => new Vector2(x, z));

            // Via processional: porto -> portão sul -> mercado -> portão do Eanna
            Road(2.2f, PlayerStart, V(-3f, 9f), V(SouthGate.x, 16f), SouthGate, V(SouthGate.x, 26f), MarketCenter, V(-8f, 45f), V(-8f, 80f), V(EannaX, EannaSouthZ - 7f));

            Vector2 westPier = piers.Count > 0 ? piers[piers.Count - 1].Start : westGate + westOut * 30f;
            Road(1.6f, V(-8f, 86f), V(-35f, 96f), V(-52f, 118f), V(-80f, 121f), V(-116f, 124f), westGate - westOut * 6f, westGate, westGate + westOut * 12f, westPier);
            Road(1.4f, V(-52f, 118f), V(-56f, 136f), V(AnuStairFoot.x + 2.5f, AnuStairFoot.y));
            Road(1.6f, V(-8f, 86f), V(25f, 90f), V(52f, 112f), V(78f, 138f), eastGate - eastOut * 6f, eastGate, eastGate + eastOut * 15f, eastGate + eastOut * 70f + V(0f, 5f));
            Road(1.6f, V(-35f, 96f), V(-50f, 122f), V(-50f, 176f), V(-52f, 211f), V(-32f, 236f), northGate - northOut * 6f, northGate, northGate + northOut * 14f,
                northGate + northOut * 60f, northGate + northOut * 110f + V(-10f, 0f));

            // Ruas secundárias que quebram a grade do bairro
            Road(1.3f, MarketCenter, V(-45f, 55f), V(-80f, 80f), V(-112f, 100f));
            Road(1.3f, V(-8f, 45f), V(28f, 62f), V(56f, 82f), V(90f, 112f));
            Road(1.3f, V(-50f, 176f), V(-90f, 192f), V(-118f, 205f));
            Road(1.3f, V(30f, 120f), V(40f, 170f), V(30f, 215f));

            // Estrada de fora, do porto até o portão oeste, passando pela aldeia de junco
            Road(1.3f, V(-40f, 10f), V(-70f, 18f), VillagePos + V(12f, -10f), V(-118f, 44f), V(-150f, 92f), westGate + westOut * 12f);
        }

        private static void PlanHarbor()
        {
            foreach (float x in PierX)
            {
                int i = NearestIndex(river.Points, new Vector2(x, -25f));
                Vector2 toCity = SideTowards(river.Points, i, new Vector2(x, 40f));
                piers.Add(new Pier { Start = river.Points[i] + toCity * (river.HalfWidth + 6f), Dir = -toCity });
            }
            int w = NearestIndex(river.Points, new Vector2(-182f, westGate.y));
            Vector2 toWall = SideTowards(river.Points, w, westGate);
            piers.Add(new Pier { Start = river.Points[w] + toWall * (river.HalfWidth + 6f), Dir = -toWall }); // cais do portão oeste (sempre o último)
        }

        private static void PlanBridges()
        {
            foreach (var (points, halfWidth) in roads)
            foreach (var water in waters)
            {
                if (water.IsRiver) continue;
                for (int i = 0; i < points.Count - 1; i++)
                for (int j = 0; j < water.Points.Count - 1; j++)
                {
                    if (!SegmentsIntersect(points[i], points[i + 1], water.Points[j], water.Points[j + 1], out Vector2 hit)) continue;
                    if (bridges.Any(b => Vector2.Distance(b.Center, hit) < 8f)) continue;
                    Vector2 dir = (points[i + 1] - points[i]).normalized;
                    Vector2 flow = (water.Points[j + 1] - water.Points[j]).normalized;
                    float sin = Mathf.Max(0.45f, Mathf.Abs(dir.x * flow.y - dir.y * flow.x)); // cruzando na diagonal o vão fica maior
                    float span = (water.Urban ? water.HalfWidth * 2f + 2.2f : water.Reach * 2f + 1f) / sin;
                    bridges.Add(new Bridge { Center = hit, Dir = dir, Length = span, Width = Mathf.Max(3f, halfWidth * 2f + 0.6f), OverWater = water });
                }
            }
        }

        private static void PlanFields()
        {
            int withCrops = 0;
            Vector2 cityCenter = new Vector2(-15f, 135f);
            for (float x = -240f; x < 250f; x += 19f)
            for (float z = -160f; z < 390f; z += 25f)
            {
                bool rowsAlongZ = rng.NextDouble() < 0.6;
                float w = rowsAlongZ ? 15f : 21f, h = rowsAlongZ ? 21f : 15f;
                var r = new Rect(x + Range(-1f, 1f), z + Range(-1f, 1f), w, h);
                Vector2 c = r.center;
                if (!SettledArea.Contains(c) || !InsideTerrain(r)) continue;
                if (InsidePolygon(cityPolygon, c) || Distance(c, ring) < 28f) continue;
                if (!IsFree(r) || NearRoad(r, 1.5f) || NearWater(r, 1f)) continue;
                if (HarborArea.Overlaps(r) || Groves.Any(g => g.Overlaps(r)) || Square(VillagePos, 18f).Overlaps(r) || Square(BrickYardPos, 8f).Overlaps(r)) continue;
                if (rng.NextDouble() < 0.12) continue; // terra em descanso
                bool crops = withCrops < 24 && Vector2.Distance(c, cityCenter) < 240f;
                if (crops) withCrops++;
                fields.Add(new Field { Area = r, Crops = crops, Green = rng.NextDouble() < 0.6 });
            }
        }

        /// <summary>O retângulo inteiro está dentro da muralha, a pelo menos "margin" metros dela</summary>
        private static bool InsideCity(Rect r, float margin)
        {
            foreach (var p in new[] { r.min, r.max, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin) })
                if (!InsidePolygon(cityPolygon, p) || Distance(p, ring) < margin || Distance(p, SouthClosure.ToList()) < margin) return false;
            return true;
        }

        // ---------------------------------------------------------------- Construção

        private static void BuildEverything(Transform root)
        {
            Progress("Rio e canais", 0.36f);
            BuildWater(root);
            Progress("Muralha de Uruk", 0.4f);
            BuildWalls(root);
            Progress("Eanna e a arena do chefe", 0.45f);
            BuildEanna(root);
            Progress("Templo Branco", 0.5f);
            BuildAnu(root);
            Progress("Mercado", 0.53f);
            BuildMarket(root);
            Progress("Casa das tábuas, olaria e aldeia de junco", 0.56f);
            BuildSmallPlaces(root);
            Progress("Porto e pontes", 0.6f);
            BuildHarbor(root);
            BuildBridges(root);
            Progress("Campos", 0.64f);
            BuildFields(root);
            Progress("Bairros", 0.7f);
            BuildDistrict(root);
            Progress("Palmeiras", 0.8f);
            BuildPalms(root);
            Progress("Junco", 0.86f);
            BuildReeds(root);
            Progress("NPCs", 0.9f);
            BuildNpcs(root);
            Progress("Pontos de interesse", 0.95f);
            BuildPois(root);
        }

        private static Material Plaster() => TexturedMaterial("Plaster", MesopotamiaTextures.Plaster, null, null, 0.05f);

        private static Material ConeMosaic() =>
            TexturedMaterial("Cone Mosaic", MesopotamiaTextures.ConeMosaic, "Cone Mosaic Normal", MesopotamiaTextures.ConeMosaicNormal, 0.25f);

        // ---------------------------------------------------------------- Muralha

        private static void BuildWalls(Transform parent)
        {
            var group = Group("Muralha de Uruk", parent);
            string wall = CastlePath + "Stone_Wall.fbx", gate = CastlePath + "Desert_Gate.fbx", tower = CastlePath + "Stone_Tower.fbx";
            foreach (var piece in wallPlan)
            {
                if (piece.Gate)
                {
                    Bounds gb = LocalBounds(gate);
                    float gateYaw = piece.Yaw + (gb.size.x >= gb.size.z ? 0f : 90f);
                    var g = PlaceModel(gate, group, piece.Position, gateYaw, Vector3.one * WallScale, true, 0.05f);
                    if (g != null) g.name = "Portão";
                    Occupy(Footprint(gate, piece.Position, gateYaw, Vector3.one * WallScale));
                    continue;
                }
                float stretch = piece.Length / wallBaseLength;
                Vector3 scale = wallAlongX ? new Vector3(stretch, WallScale, WallScale) : new Vector3(WallScale, WallScale, stretch);
                float yaw = piece.Yaw + (wallAlongX ? 0f : 90f);
                PlaceModel(wall, group, piece.Position, yaw, scale, true, 0.1f);
                Occupy(Footprint(wall, piece.Position, yaw, scale));
            }

            var placed = new List<Vector2>();
            foreach (var spot in towerSpots)
            {
                if (placed.Any(p => Vector2.Distance(p, spot) < 3f)) continue;
                if (waters.Any(w => !w.IsRiver && w.Index.Distance(spot) < w.Reach + 3f)) continue; // torre não fica dentro do canal
                placed.Add(spot);
                PlaceModel(tower, group, spot, 0f, Vector3.one * WallScale, true, 0.1f);
                Occupy(Footprint(tower, spot, 0f, Vector3.one * WallScale));
            }
        }

        // ---------------------------------------------------------------- Eanna (santuário de Inanna) e a arena do chefe

        private static void BuildEanna(Transform parent)
        {
            var plaster = Plaster();
            var mosaic = ConeMosaic();
            var baked = BrickMaterial("Baked Brick", MesopotamiaTextures.BakedBrick);
            Color white = Color.white;

            var eanna = Group("Eanna (Santuário de Inanna)", parent);
            eanna.position = new Vector3(EannaX, baseGround, EannaSouthZ);
            Vector3 origin = eanna.position;

            // O zigurate fecha o fundo do pátio: a escadaria central desce até o palco do chefe
            BuildZiggurat(eanna, origin + new Vector3(0f, 0f, 74f));

            // Muros de 9 m com reentrâncias e ameias (coordenadas locais: z = 0 é a frente do pátio)
            var walls = new MeshBuilder();
            NichedWall(walls, new Vector2(-38f, -1.5f), new Vector2(-7f, -1.5f), 3f, 9f);
            NichedWall(walls, new Vector2(7f, -1.5f), new Vector2(38f, -1.5f), 3f, 9f);
            NichedWall(walls, new Vector2(-36.5f, -3f), new Vector2(-36.5f, 95f), 3f, 9f);
            NichedWall(walls, new Vector2(36.5f, -3f), new Vector2(36.5f, 95f), 3f, 9f);
            NichedWall(walls, new Vector2(-38f, 93.5f), new Vector2(38f, 93.5f), 3f, 9f);
            NichedWall(walls, new Vector2(-35f, 61.5f), new Vector2(-20f, 61.5f), 3f, 9f);
            NichedWall(walls, new Vector2(20f, 61.5f), new Vector2(35f, 61.5f), 3f, 9f);
            walls.Box(new Vector3(-31.5f, 2.5f, 77f), new Vector3(7f, 5f, 26f), white);  // depósitos atrás do pátio
            walls.Box(new Vector3(31.5f, 2.5f, 77f), new Vector3(7f, 5f, 26f), white);
            walls.Box(new Vector3(0f, 2.5f, 90.5f), new Vector3(56f, 5f, 3f), white);

            // Casa do portão: duas torres de 13 m e um vão de 6 x 6 m
            walls.Box(new Vector3(-5f, 6.5f, -1.5f), new Vector3(4f, 13f, 9f), white);
            walls.Box(new Vector3(5f, 6.5f, -1.5f), new Vector3(4f, 13f, 9f), white);
            walls.Box(new Vector3(0f, 9.5f, -1.5f), new Vector3(6f, 7f, 9f), white);
            for (float x = -6.4f; x <= 6.41f; x += 1.6f)
            {
                walls.Box(new Vector3(x, 13.45f, -5.6f), new Vector3(0.9f, 0.9f, 0.8f), white);
                walls.Box(new Vector3(x, 13.45f, 2.6f), new Vector3(0.9f, 0.9f, 0.8f), white);
            }
            MeshObject("Muros e Portão", eanna, SaveMesh(walls.ToMesh("Eanna Walls", true), "Eanna Walls"), plaster, origin, Quaternion.identity, true);

            // Mosaico de cones nas torres do portão, por fora e por dentro
            var cones = new MeshBuilder { UvTile = 1f };
            foreach (float z in new[] { -6.06f, 3.06f })
            {
                cones.Box(new Vector3(-5f, 6.5f, z), new Vector3(3.4f, 10f, 0.12f), white);
                cones.Box(new Vector3(5f, 6.5f, z), new Vector3(3.4f, 10f, 0.12f), white);
                cones.Box(new Vector3(0f, 9.6f, z), new Vector3(5.6f, 5.4f, 0.12f), white);
            }

            // Pátio: piso de tijolo cozido e o palco do chefe (dois degraus de 25 cm) aos pés da escadaria
            var floor = new MeshBuilder();
            floor.Box(new Vector3(0f, 0.05f, 30f), new Vector3(70f, 0.3f, 60f), white);
            floor.Box(new Vector3(0f, 0.325f, 37.5f), new Vector3(18f, 0.25f, 9f), white);
            floor.Box(new Vector3(0f, 0.575f, 37.5f), new Vector3(16f, 0.25f, 7f), white);
            MeshObject("Piso do Pátio", eanna, SaveMesh(floor.ToMesh("Eanna Floor", true), "Eanna Floor"), baked, origin, Quaternion.identity, true);

            // Colunatas dos dois lados, com pilares de mosaico (como o Salão dos Pilares do Eanna): dão cobertura na luta
            var colonnade = new MeshBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float x in new[] { side * 31f, side * 24f })
                for (float z = 10f; z <= 50.01f; z += 10f)
                {
                    cones.Cylinder(new Vector3(x, 0.2f, z), 1f, 7.4f, 14, white);
                    colonnade.Box(new Vector3(x, 0.5f, z), new Vector3(2.6f, 0.6f, 2.6f), white);
                    colonnade.Box(new Vector3(x, 7.7f, z), new Vector3(2.6f, 0.6f, 2.6f), white);
                    var pillar = new GameObject("Pilar (colisão)");
                    pillar.transform.SetParent(eanna, false);
                    pillar.transform.localPosition = new Vector3(x, 4f, z);
                    var capsule = pillar.AddComponent<CapsuleCollider>();
                    capsule.radius = 1.05f;
                    capsule.height = 8f;
                }
                colonnade.Box(new Vector3(side * 27.5f, 8.5f, 30f), new Vector3(15f, 1f, 48f), white);
            }
            MeshObject("Colunatas", eanna, SaveMesh(colonnade.ToMesh("Eanna Colonnades", true), "Eanna Colonnades"), plaster, origin, Quaternion.identity, true);
            MeshObject("Mosaico de Cones", eanna, SaveMesh(cones.ToMesh("Eanna Cone Mosaic", true), "Eanna Cone Mosaic"), mosaic, origin, Quaternion.identity);

            foreach (var p in new[] { new Vector2(-17f, 8f), new Vector2(17f, 8f), new Vector2(-17f, 34f), new Vector2(17f, 34f) })
                Brazier(eanna, origin + new Vector3(p.x, 0.2f, p.y));
            foreach (var p in new[] { new Vector2(-10f, -9f), new Vector2(10f, -9f) })
                Brazier(eanna, origin + new Vector3(p.x, 0f, p.y)); // na frente do portão, do lado de fora

            BuildArenaLogic(eanna, origin);
            Occupy(EannaRect);
            Occupy(EannaForecourt);
        }

        /// <summary>Muro reto com pilastras dos dois lados a cada 3,5 m e ameias no topo (estilo dos templos sumérios)</summary>
        private static void NichedWall(MeshBuilder mb, Vector2 a, Vector2 b, float thickness, float height)
        {
            Vector2 d = b - a;
            float length = d.magnitude;
            Vector2 dir = d / length, normal = new Vector2(dir.y, -dir.x);
            Quaternion rot = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));
            Color c = Color.white;
            Vector2 mid = (a + b) * 0.5f;
            mb.Box(new Vector3(mid.x, height * 0.5f, mid.y), new Vector3(thickness, height, length), rot, c);
            for (float s = 1.75f; s < length - 1f; s += 3.5f)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 p = a + dir * s + normal * (side * (thickness * 0.5f + 0.2f));
                mb.Box(new Vector3(p.x, height * 0.5f, p.y), new Vector3(0.4f, height, 1.1f), rot, c);
            }
            for (float s = 0.6f; s < length - 0.4f; s += 1.8f)
            {
                Vector2 p = a + dir * s;
                mb.Box(new Vector3(p.x, height + 0.45f, p.y), new Vector3(thickness, 0.9f, 0.9f), rot, c);
            }
        }

        private static void Brazier(Transform parent, Vector3 position)
        {
            var brazier = MeshObject("Braseiro", parent, SaveMesh(MesopotamiaMeshes.Brazier(), "Brazier"), VertexMaterial("Props", 0f), position, Quaternion.identity, true);
            var fire = GetMaterial("Fire", () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetColor("_BaseColor", new Color(3f, 1.4f, 0.35f)); // HDR: brilha com bloom
                return m;
            });
            var flame = MeshObject("Fogo", brazier.transform, SaveMesh(MesopotamiaMeshes.Flame(), "Flame"), fire, position + Vector3.up * 1.15f, Quaternion.identity, false, false);
            flame.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lightGo = new GameObject("Luz do Fogo");
            lightGo.transform.SetParent(brazier.transform, false);
            lightGo.transform.position = position + Vector3.up * 1.8f;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.3f);
            light.range = 14f;
            light.intensity = 3f;
            light.shadows = LightShadows.None;
            lightGo.AddComponent<LightFlicker>();
        }

        private static void BuildArenaLogic(Transform eanna, Vector3 origin)
        {
            // Portão de madeira que fica enterrado (aberto) e sobe quando a luta começa
            var door = new MeshBuilder();
            Color wood = MeshBuilder.Col(0.36f, 0.25f, 0.15f), dark = MeshBuilder.Col(0.22f, 0.15f, 0.09f), bronze = MeshBuilder.Col(0.45f, 0.3f, 0.14f);
            for (int i = 0; i < 10; i++) door.Box(new Vector3(-2.7f + i * 0.6f, 3f, 0f), new Vector3(0.56f, 6f, 0.5f), i % 2 == 0 ? wood : dark);
            foreach (float y in new[] { 1.2f, 3f, 4.8f }) door.Box(new Vector3(0f, y, -0.3f), new Vector3(6f, 0.35f, 0.15f), bronze);
            var gate = MeshObject("Portão da Arena", eanna, SaveMesh(door.ToMesh("Arena Gate"), "Arena Gate"), VertexMaterial("Props", 0f),
                origin + new Vector3(0f, -6.3f, -1.5f), Quaternion.identity, false, false);
            var gateBox = gate.AddComponent<BoxCollider>();
            gateBox.center = new Vector3(0f, 3f, 0f);
            gateBox.size = new Vector3(6f, 6f, 0.7f);

            // Paredes invisíveis altas por cima dos muros: só ligam durante a luta (não dá para fugir pelo zigurate)
            var blockers = new GameObject("Barreiras da Luta");
            blockers.transform.SetParent(eanna, false);
            blockers.layer = 2;
            void Block(Vector3 center, Vector3 size)
            {
                var box = blockers.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;
            }
            Block(new Vector3(-36.5f, 25f, 46f), new Vector3(3f, 32f, 98f));
            Block(new Vector3(36.5f, 25f, 46f), new Vector3(3f, 32f, 98f));
            Block(new Vector3(0f, 25f, 93.5f), new Vector3(76f, 32f, 3f));
            Block(new Vector3(0f, 25f, -1.5f), new Vector3(76f, 32f, 3f));
            blockers.SetActive(false);

            var bossPoint = new GameObject("Ponto do Chefe").transform;
            bossPoint.SetParent(eanna, false);
            bossPoint.localPosition = new Vector3(0f, 0.7f, 37.5f);
            bossPoint.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var playerPoint = new GameObject("Ponto do Jogador").transform;
            playerPoint.SetParent(eanna, false);
            playerPoint.localPosition = new Vector3(0f, 0.2f, 6f);

            var arenaGo = new GameObject("Arena do Chefe");
            arenaGo.transform.SetParent(eanna, false);
            arenaGo.transform.localPosition = new Vector3(0f, 5f, 26f);
            var trigger = arenaGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(40f, 10f, 36f); // começa 8 m depois do portão
            var arena = arenaGo.AddComponent<BossArena>();
            var so = new SerializedObject(arena);
            var gates = so.FindProperty("gates");
            gates.arraySize = 1;
            gates.GetArrayElementAtIndex(0).objectReferenceValue = gate.transform;
            so.FindProperty("fightBlockers").objectReferenceValue = blockers;
            so.FindProperty("bossSpawnPoint").objectReferenceValue = bossPoint;
            so.FindProperty("playerStartPoint").objectReferenceValue = playerPoint;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Zigurate (andares inclinados, escada tripla como em Ur)

        private static void BuildZiggurat(Transform parent, Vector3 center)
        {
            var baked = BrickMaterial("Baked Brick", MesopotamiaTextures.BakedBrick);
            var plaster = LitColor("Mud Plaster", new Color(0.82f, 0.73f, 0.58f), 0.05f);
            var glaze = LitColor("Blue Glaze", new Color(0.1f, 0.3f, 0.6f), 0.7f);
            Color white = Color.white;

            var zig = Group("Zigurate", parent);
            zig.position = center;

            var body = new MeshBuilder();
            body.Frustum(new Vector3(0f, -0.4f, 0f), 40f, 28f, 11.4f, 0.8f, white);
            body.Frustum(new Vector3(0f, 10.8f, 5.5f), 27f, 14f, 5.7f, 0.4f, white);
            body.Frustum(new Vector3(0f, 16.3f, 8f), 15f, 7.5f, 3.7f, 0.25f, white);
            for (float z = -11f; z <= 11.01f; z += 4.4f)
            for (int side = -1; side <= 1; side += 2)
                body.Frustum(new Vector3(side * 19.1f, -0.4f, z), 2.8f, 1.2f, 11.4f, 0.8f, 0f, white);
            for (float x = -16f; x <= 16.01f; x += 4f)
                body.Frustum(new Vector3(x, -0.4f, 13.1f), 1.2f, 2.8f, 11.4f, 0f, 0.8f, white);
            for (float z = 0.5f; z <= 11.01f; z += 3.5f)
            for (int side = -1; side <= 1; side += 2)
                body.Frustum(new Vector3(side * 13.1f, 10.8f, z), 1.6f, 1f, 5.7f, 0.4f, 0f, white);
            body.Box(new Vector3(0f, 5.3f, -14.7f), new Vector3(14f, 11.4f, 5f), white);
            MeshObject("Corpo", zig, SaveMesh(body.ToMesh("Ziggurat Body", true), "Ziggurat Body"), baked, center, Quaternion.identity, true);

            var stairs = new MeshBuilder();
            var ramps = new List<(Vector3 bottom, Vector3 top, float width)>();
            StairAlongZ(stairs, ramps, 3f, 0f, 11f, 0.35f, -17.2f, -16.7f);
            StairAlongX(stairs, ramps, 1, 7f, 11f, 0.33f, -17.2f, -13f);
            StairAlongX(stairs, ramps, -1, 7f, 11f, 0.33f, -17.2f, -13f);
            StairAlongZ(stairs, ramps, 2.5f, 11f, 5.5f, 0.35f, -1.1f, -0.5f);
            StairAlongZ(stairs, ramps, 2f, 16.5f, 3.5f, 0.35f, 4.5f, 5f);
            MeshObject("Escadarias", zig, SaveMesh(stairs.ToMesh("Ziggurat Stairs", true), "Ziggurat Stairs"), baked, center, Quaternion.identity, true);
            foreach (var (bottom, top, width) in ramps) Ramp(zig, bottom, top, width);

            var shrine = new MeshBuilder();
            shrine.Box(new Vector3(-2.75f, 13f, -15.2f), new Vector3(2.5f, 4f, 3f), white);
            shrine.Box(new Vector3(2.75f, 13f, -15.2f), new Vector3(2.5f, 4f, 3f), white);
            shrine.Box(new Vector3(0f, 14.5f, -15.2f), new Vector3(3f, 1f, 3f), white);
            shrine.Box(new Vector3(0f, 22.1f, 10.95f), new Vector3(9f, 4.2f, 0.6f), white);
            shrine.Box(new Vector3(-4.2f, 22.1f, 8.5f), new Vector3(0.6f, 4.2f, 5.5f), white);
            shrine.Box(new Vector3(4.2f, 22.1f, 8.5f), new Vector3(0.6f, 4.2f, 5.5f), white);
            shrine.Box(new Vector3(-2.7f, 22.1f, 6.05f), new Vector3(3.6f, 4.2f, 0.6f), white);
            shrine.Box(new Vector3(2.7f, 22.1f, 6.05f), new Vector3(3.6f, 4.2f, 0.6f), white);
            shrine.Box(new Vector3(0f, 23.6f, 6.05f), new Vector3(1.8f, 1.2f, 0.6f), white);
            shrine.Box(new Vector3(0f, 24.35f, 8.5f), new Vector3(9.4f, 0.3f, 5.9f), white);
            MeshObject("Santuário e Portal", zig, SaveMesh(shrine.ToMesh("Ziggurat Shrine"), "Ziggurat Shrine"), plaster, center, Quaternion.identity, true);

            var band = new MeshBuilder();
            band.Box(new Vector3(0f, 24f, 8.5f), new Vector3(9.25f, 0.35f, 5.75f), white);
            MeshObject("Faixa Vidrada", zig, SaveMesh(band.ToMesh("Ziggurat Glaze"), "Ziggurat Glaze"), glaze, center, Quaternion.identity);
        }

        /// <summary>Escada subindo em +Z; o último degrau termina em zTop na altura y0 + height</summary>
        private static void StairAlongZ(MeshBuilder mb, List<(Vector3, Vector3, float)> ramps, float halfWidth, float y0, float height, float run, float zTop, float zBack)
        {
            int n = Mathf.RoundToInt(height / 0.25f);
            float rise = height / n, zStart = zTop - n * run;
            for (int i = 0; i < n; i++)
            {
                float front = zStart + i * run, top = y0 + (i + 1) * rise, bottom = y0 - 0.4f;
                mb.Box(new Vector3(0f, (bottom + top) * 0.5f, (front + zBack) * 0.5f), new Vector3(halfWidth * 2f, top - bottom, zBack - front), Color.white);
            }
            ramps.Add((new Vector3(0f, y0, zStart - run), new Vector3(0f, y0 + height, zStart + (n - 1) * run), halfWidth * 2f));
        }

        /// <summary>Escada encostada na fachada, subindo em direção ao centro (side = +1 direita, -1 esquerda)</summary>
        private static void StairAlongX(MeshBuilder mb, List<(Vector3, Vector3, float)> ramps, int side, float xInner, float height, float run, float zMin, float zMax)
        {
            int n = Mathf.RoundToInt(height / 0.3f);
            float rise = height / n, zCenter = (zMin + zMax) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float outer = xInner + (n - i) * run, top = (i + 1) * rise, bottom = -0.4f;
                mb.Box(new Vector3(side * (xInner + outer) * 0.5f, (bottom + top) * 0.5f, zCenter), new Vector3(outer - xInner, top - bottom, zMax - zMin), Color.white);
            }
            ramps.Add((new Vector3(side * (xInner + (n + 1) * run), 0f, zCenter), new Vector3(side * (xInner + run), height, zCenter), zMax - zMin));
        }

        /// <summary>Rampa invisível por cima dos degraus: subir fica suave para o CharacterController</summary>
        private static void Ramp(Transform parent, Vector3 bottom, Vector3 top, float width)
        {
            Vector3 d = top - bottom;
            Quaternion rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            var go = new GameObject("Rampa (colisão invisível)");
            go.transform.SetParent(parent, false);
            go.transform.localRotation = rotation;
            go.transform.localPosition = (bottom + top) * 0.5f - rotation * Vector3.up * 0.1f;
            go.AddComponent<BoxCollider>().size = new Vector3(width, 0.2f, d.magnitude);
        }

        // ---------------------------------------------------------------- Distrito de Anu e o Templo Branco

        private static void BuildAnu(Transform parent)
        {
            var mud = BrickMaterial("Mud Brick", MesopotamiaTextures.MudBrick);
            var gypsum = LitColor("White Gypsum", new Color(0.95f, 0.94f, 0.9f), 0.15f);
            Color c = Color.white;

            // Raiz girada: o "-Z local" (frente, com a escadaria) aponta para o leste, para o centro da cidade
            var anu = Group("Distrito de Anu (Templo Branco)", parent);
            anu.SetPositionAndRotation(new Vector3(AnuCenter.x, baseGround, AnuCenter.y), Quaternion.Euler(0f, -90f, 0f));

            var terrace = new MeshBuilder();
            terrace.Frustum(new Vector3(0f, -0.4f, 0f), 40f, 44f, 12.4f, 1.2f, c);
            for (float z = -18f; z <= 18.01f; z += 4f)
            for (int side = -1; side <= 1; side += 2)
                terrace.Frustum(new Vector3(side * 18.9f, -0.4f, z), 3.2f, 1.4f, 12.4f, 1.2f, 0f, c);
            MeshObject("Terraço de Anu", anu, SaveMesh(terrace.ToMesh("Anu Terrace", true), "Anu Terrace"), mud, anu.position, anu.rotation, true);

            var stairs = new MeshBuilder();
            var ramps = new List<(Vector3 bottom, Vector3 top, float width)>();
            StairAlongZ(stairs, ramps, 3f, 0f, 12f, 0.35f, -22f + 1.2f, -20.3f);
            MeshObject("Escadaria", anu, SaveMesh(stairs.ToMesh("Anu Stairs", true), "Anu Stairs"), mud, anu.position, anu.rotation, true);
            foreach (var (bottom, top, width) in ramps) Ramp(anu, bottom, top, width);

            // Templo Branco: planta tripartite (salão central e alas laterais), paredes com reentrâncias, gesso branco
            const float ty = 12f, tz = 3f, h = 7f;
            var temple = new MeshBuilder();
            temple.Box(new Vector3(0f, ty + h * 0.5f, tz + 10.5f), new Vector3(17f, h, 1f), c);
            temple.Box(new Vector3(-8f, ty + h * 0.5f, tz), new Vector3(1f, h, 22f), c);
            temple.Box(new Vector3(8f, ty + h * 0.5f, tz), new Vector3(1f, h, 22f), c);
            temple.Box(new Vector3(-4.85f, ty + h * 0.5f, tz - 10.5f), new Vector3(7.3f, h, 1f), c);
            temple.Box(new Vector3(4.85f, ty + h * 0.5f, tz - 10.5f), new Vector3(7.3f, h, 1f), c);
            temple.Box(new Vector3(0f, ty + 5.3f, tz - 10.5f), new Vector3(2.4f, 3.4f, 1f), c);
            foreach (float x in new[] { -3f, 3f })
            {
                temple.Box(new Vector3(x, ty + h * 0.5f, tz - 5.5f), new Vector3(0.6f, h, 9f), c);
                temple.Box(new Vector3(x, ty + h * 0.5f, tz + 5.5f), new Vector3(0.6f, h, 9f), c);
            }
            temple.Box(new Vector3(0f, ty + h + 0.15f, tz), new Vector3(17.4f, 0.3f, 22.4f), c);
            for (float x = -7.2f; x <= 7.21f; x += 1.6f)
            {
                temple.Box(new Vector3(x, ty + h * 0.5f, tz + 11.2f), new Vector3(0.8f, h, 0.4f), c);
                if (Mathf.Abs(x) > 1.6f) temple.Box(new Vector3(x, ty + h * 0.5f, tz - 11.2f), new Vector3(0.8f, h, 0.4f), c);
            }
            for (float z = -9.6f; z <= 9.61f; z += 1.6f)
            for (int side = -1; side <= 1; side += 2)
                temple.Box(new Vector3(side * 8.7f, ty + h * 0.5f, tz + z), new Vector3(0.4f, h, 0.8f), c);
            MeshObject("Templo Branco", anu, SaveMesh(temple.ToMesh("White Temple"), "White Temple"), gypsum, anu.position, anu.rotation, true);

            priestSpot = anu.TransformPoint(new Vector3(2.5f, ty, tz - 13f));
            priestYaw = 90f;
            Occupy(AnuRect);
        }

        // ---------------------------------------------------------------- Mercado

        private static void BuildMarket(Transform parent)
        {
            var group = Group("Mercado", parent);
            var stallMaterial = VertexMaterial("Market Cloth", 0.25f);
            PlaceModel(MiscPath + "Well.fbx", group, MarketCenter, 0f, Vector3.one, true);

            // As casas que já estavam na cena ocupam boa parte da praça, então testa várias direções e distâncias
            int index = 0;
            var tried = new List<(Vector2 pos, Vector2 dir)>();
            foreach (float radius in new[] { 7.5f, 9.5f, 5.5f })
            for (float angle = 0f; angle < 360f; angle += 30f)
            {
                Vector2 d = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                tried.Add((MarketCenter + d * radius, d));
            }
            foreach (var (pos, dir) in tried)
            {
                if (index >= 6) break;
                float yaw = Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg; // frente (+Z) virada para o centro
                Rect rect = Square(pos, 1.8f);
                if (!IsFree(rect) || NearRoad(rect, 0.5f) || Vector2.Distance(pos, MarketCenter) < 3f) continue;

                if (index % 3 == 2)
                    PlaceModel(MiscPath + (index % 2 == 0 ? "Awning A.fbx" : "Awning B.fbx"), group, pos, yaw, Vector3.one, true);
                else
                {
                    MeshObject("Barraca", group, SaveMesh(MesopotamiaMeshes.MarketStall(index), "Market Stall " + index), stallMaterial,
                        OnGround(pos), Quaternion.Euler(0f, yaw, 0f), true);
                    if (merchantSpot == Vector3.zero)
                    {
                        merchantSpot = OnGround(pos);
                        merchantYaw = yaw;
                    }
                }
                Occupy(rect);
                Vector2 side = new Vector2(dir.y, -dir.x);
                PlaceProp(group, pos + side * 2.1f);
                if (rng.NextDouble() < 0.5) PlaceProp(group, pos - side * 2.1f);
                index++;
            }

            // Se nenhuma barraca coube, o mercador fica perto do poço, de frente para a rua
            if (merchantSpot == Vector3.zero)
            {
                Vector2 spot = MarketCenter + new Vector2(2.6f, 1.2f);
                foreach (var (pos, _) in tried)
                {
                    Vector2 near = Vector2.Lerp(MarketCenter, pos, 0.45f);
                    if (IsFree(Square(near, 0.5f)) && !NearRoad(Square(near, 0.5f), 0.2f)) { spot = near; break; }
                }
                Vector2 look = MarketCenter + new Vector2(-1f, -4f) - spot;
                merchantSpot = OnGround(spot);
                merchantYaw = Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg;
            }
            Occupy(Square(MarketCenter, 9.5f));
        }

        private static void PlaceProp(Transform group, Vector2 p)
        {
            Rect r = Square(p, 0.45f);
            if (!IsFree(r) || NearRoad(r, 0.2f) || !InsideTerrain(r) || NearWater(r, 0f)) return;
            int kind = rng.Next(4);
            float yaw = (float)rng.NextDouble() * 360f;
            if (kind < 2)
                PlaceModel(MiscPath + (kind == 0 ? "Barrel.fbx" : "Crate.fbx"), group, p, yaw, Vector3.one, true);
            else
            {
                int variant = kind - 2;
                var jar = MeshObject("Pote", group, SaveMesh(MesopotamiaMeshes.Jar(variant), "Jar " + variant), VertexMaterial("Props", 0f), OnGround(p), Quaternion.Euler(0f, yaw, 0f));
                var capsule = jar.AddComponent<CapsuleCollider>();
                capsule.radius = 0.3f;
                capsule.height = 0.7f;
                capsule.center = new Vector3(0f, 0.35f, 0f);
            }
            Occupy(r);
        }

        // ---------------------------------------------------------------- Casa das tábuas, olaria e aldeia de junco

        private static void BuildSmallPlaces(Transform parent)
        {
            var props = VertexMaterial("Props", 0f);

            var school = Group("Casa das Tábuas", parent);
            Quaternion deskRotation = Quaternion.Euler(0f, 180f, 0f);
            Vector3 desk = OnGround(ScribeCorner);
            MeshObject("Mesa do Escriba", school, SaveMesh(MesopotamiaMeshes.ScribeDesk(7), "Scribe Desk"), props, desk, deskRotation, true);
            studentSpot = desk + deskRotation * new Vector3(0f, 0f, -0.75f);
            scribeSpot = OnGround(new Vector2(ScribeCorner.x - 1.3f, ScribeCorner.y - 0.5f));
            scribeYaw = 90f;
            PlaceProp(school, ScribeCorner + new Vector2(-1.8f, 1.2f));
            PlaceProp(school, ScribeCorner + new Vector2(1.9f, 0.6f));
            Occupy(Square(ScribeCorner, 4.5f));

            var yard = Group("Olaria (tijolos secando)", parent);
            MeshObject("Tijolos", yard, SaveMesh(MesopotamiaMeshes.BrickYard(5), "Brick Yard"), props, OnGround(BrickYardPos), Quaternion.Euler(0f, 15f, 0f), true);
            Occupy(Square(BrickYardPos, 4.5f));

            // Aldeia de junco na beira do rio: um mudhif grande e cabanas menores, portas viradas para a água
            var village = Group("Aldeia de Junco", parent);
            var mudhif = SaveMesh(MesopotamiaMeshes.Mudhif(), "Mudhif");
            int i = NearestIndex(river.Points, VillagePos);
            Vector2 toRiver = (river.Points[i] - VillagePos).normalized;
            float yaw = Mathf.Atan2(-toRiver.x, -toRiver.y) * Mathf.Rad2Deg; // porta (-Z) para o rio
            MeshObject("Mudhif (Casa de Junco)", village, mudhif, props, OnGround(VillagePos) - Vector3.up * 0.15f, Quaternion.Euler(0f, yaw, 0f), true);
            foreach (var offset in new[] { new Vector2(-12f, 9f), new Vector2(12f, 8f), new Vector2(13f, -7f) })
            {
                Vector2 p = VillagePos + offset;
                if (!CanPlace(Square(p, 3.5f))) continue;
                var hut = MeshObject("Cabana de Junco", village, mudhif, props, OnGround(p) - Vector3.up * 0.1f, Quaternion.Euler(0f, yaw + Range(-25f, 25f), 0f), true);
                hut.transform.localScale = Vector3.one * 0.5f;
                Occupy(Square(p, 3.5f));
            }
            Vector2 t = Tangent(river.Points, i);
            Boat(village, "Barco de Junco", SaveMesh(MesopotamiaMeshes.ReedBoat(), "Reed Boat"),
                river.Points[i] + SideTowards(river.Points, i, VillagePos) * (river.HalfWidth - 1.8f), Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg, 0.12f);
            Occupy(Square(VillagePos, 9f));
        }

        // ---------------------------------------------------------------- Porto, cais e pontes

        private static void BuildHarbor(Transform parent)
        {
            var group = Group("Porto", parent);
            var props = VertexMaterial("Props", 0f);
            var quffa = SaveMesh(MesopotamiaMeshes.Quffa(), "Quffa");
            var reedBoat = SaveMesh(MesopotamiaMeshes.ReedBoat(), "Reed Boat");
            float deckY = waterLevel + 0.56f;
            float postDepth = deckY - (waterLevel - river.Depth) + 0.3f;
            var dock = SaveMesh(MesopotamiaMeshes.Planks(11, 13f, 2.6f, postDepth, false), "Dock");

            for (int p = 0; p < piers.Count; p++)
            {
                var pier = piers[p];
                float yaw = Mathf.Atan2(pier.Dir.x, pier.Dir.y) * Mathf.Rad2Deg;
                var deck = MeshObject("Cais", group, dock, props, Flat(pier.Start, deckY), Quaternion.Euler(0f, yaw, 0f));
                AddBox(deck, new Vector3(0f, -0.05f, 6.5f), new Vector3(2.6f, 0.12f, 13f));
                AddBox(deck, new Vector3(-1.4f, 0.6f, 7.25f), new Vector3(0.1f, 1.2f, 11.5f)); // não deixa cair do cais na água
                AddBox(deck, new Vector3(1.4f, 0.6f, 7.25f), new Vector3(0.1f, 1.2f, 11.5f));
                AddBox(deck, new Vector3(0f, 0.6f, 13f), new Vector3(2.9f, 1.2f, 0.1f));
                Vector2 end = pier.Start + pier.Dir * 13f;
                Occupy(Grow(Rect.MinMaxRect(Mathf.Min(pier.Start.x, end.x), Mathf.Min(pier.Start.y, end.y), Mathf.Max(pier.Start.x, end.x), Mathf.Max(pier.Start.y, end.y)), 1.5f));

                Vector2 along = new Vector2(pier.Dir.y, -pier.Dir.x);
                Boat(group, "Quffa", quffa, pier.Start + pier.Dir * 9f + along * 3.4f, Range(0f, 360f), 0.22f);
                if (rng.NextDouble() < 0.7) Boat(group, "Quffa", quffa, pier.Start + pier.Dir * 12f - along * 3.6f, Range(0f, 360f), 0.22f);
                Boat(group, "Barco de Junco", reedBoat, pier.Start + pier.Dir * 7.5f - along * 2.4f, yaw + Range(-8f, 8f), 0.12f);

                if (p == 1)
                {
                    boatmanSpot = Flat(pier.Start + pier.Dir * 9f, deckY - 0.01f);
                    boatmanYaw = yaw + 180f;
                }
            }

            // Barcos de junco encostados ao longo da margem
            for (int k = 0; k < 6; k++)
            {
                int i = NearestIndex(river.Points, new Vector2(Range(-60f, 60f), -25f));
                Vector2 t = Tangent(river.Points, i);
                Boat(group, "Barco de Junco", reedBoat, river.Points[i] + SideTowards(river.Points, i, new Vector2(0f, 40f)) * (river.HalfWidth - 1.6f),
                    Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg + Range(-6f, 6f), 0.12f);
            }

            // Mercadorias empilhadas no porto
            for (int k = 0; k < 55; k++)
                PlaceProp(group, new Vector2(Range(HarborArea.xMin, HarborArea.xMax), Range(HarborArea.yMin, HarborArea.yMax)));
        }

        private static void BuildBridges(Transform parent)
        {
            var group = Group("Pontes", parent);
            var props = VertexMaterial("Props", 0f);
            for (int b = 0; b < bridges.Count; b++)
            {
                var bridge = bridges[b];
                float yaw = Mathf.Atan2(bridge.Dir.x, bridge.Dir.y) * Mathf.Rad2Deg;
                Vector2 start = bridge.Center - bridge.Dir * (bridge.Length * 0.5f);
                float postDepth = bridge.OverWater.Urban ? 2.2f : 1.4f;
                var mesh = SaveMesh(MesopotamiaMeshes.Planks(30 + b, bridge.Length, bridge.Width, postDepth, true), "Bridge " + b);
                var go = MeshObject("Ponte", group, mesh, props, Flat(start, baseGround + 0.12f), Quaternion.Euler(0f, yaw, 0f));
                AddBox(go, new Vector3(0f, -0.05f, bridge.Length * 0.5f), new Vector3(bridge.Width, 0.12f, bridge.Length));
                AddBox(go, new Vector3(-bridge.Width * 0.5f - 0.05f, 0.55f, bridge.Length * 0.5f), new Vector3(0.12f, 1.1f, bridge.Length));
                AddBox(go, new Vector3(bridge.Width * 0.5f + 0.05f, 0.55f, bridge.Length * 0.5f), new Vector3(0.12f, 1.1f, bridge.Length));
            }
        }

        private static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        private static void Boat(Transform group, string name, Mesh mesh, Vector2 position, float yaw, float sink)
        {
            var boat = MeshObject(name, group, mesh, VertexMaterial("Props", 0f), Flat(position, waterLevel - sink), Quaternion.Euler(0f, yaw, 0f), false, false);
            boat.AddComponent<FloatingBob>();
        }

        // ---------------------------------------------------------------- Campos

        private static void BuildFields(Transform parent)
        {
            var group = Group("Campos de Cevada", parent);
            var crops = VertexMaterial("Barley", 0.3f);
            int n = 0;
            foreach (var f in fields)
            {
                if (!f.Crops) continue; // os mais distantes são só pintados no terreno (bem mais leve)
                Vector3 origin = OnGround(f.Area.center);
                var mesh = SaveMesh(MesopotamiaMeshes.BarleyField(f.Area, origin, !f.Green, 400 + n, GroundY), "Barley Field " + n);
                MeshObject("Campo de Cevada " + (n + 1), group, mesh, crops, origin, Quaternion.identity);
                n++;
            }

            // Shaduf no canal de irrigação, perto da estrada que sai do portão leste
            int i = NearestIndex(farmCanal.Points, eastGate + eastOut * 28f + new Vector2(0f, 22f));
            Vector2 toCity = SideTowards(farmCanal.Points, i, eastGate);
            shadufSpot = farmCanal.Points[i] + toCity * (farmCanal.Reach + 0.5f);
            Vector2 beam = -toCity;
            MeshObject("Shaduf", group, SaveMesh(MesopotamiaMeshes.Shaduf(), "Shaduf"), VertexMaterial("Props", 0f),
                OnGround(shadufSpot), Quaternion.Euler(0f, Mathf.Atan2(beam.x, beam.y) * Mathf.Rad2Deg, 0f), true); // balde sobre o canal
            Occupy(Square(shadufSpot, 1.5f));
            Vector2 farmer = shadufSpot + toCity * 1.6f + new Vector2(toCity.y, -toCity.x) * 1.4f;
            farmerSpot = OnGround(farmer);
            Vector2 look = shadufSpot - farmer;
            farmerYaw = Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg;
        }

        // ---------------------------------------------------------------- Bairros

        private static void BuildDistrict(Transform parent)
        {
            var group = Group("Bairros", parent);

            // Prédios dos pacotes alinhados nas avenidas
            int count = 0;
            foreach (var (points, halfWidth) in roads)
            {
                if (halfWidth < 1.35f) continue;
                for (int i = 2; i < points.Count - 2 && count < 50; i += 3)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (rng.NextDouble() < 0.45) continue;
                    Vector2 t = Tangent(points, i), n = RightOf(t) * side;
                    string path = rng.NextDouble() < 0.06 ? FramesPath + "Medium Building Frame A.fbx" : HousePool[rng.Next(HousePool.Length)];
                    float roadAngle = Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg;
                    float yaw = Mathf.Round(roadAngle / 90f) * 90f + (side > 0 ? 0f : 180f);
                    Rect probe = Footprint(path, Vector2.zero, yaw, Vector3.one);
                    float halfDepth = Mathf.Abs(n.x) > Mathf.Abs(n.y) ? probe.width * 0.5f : probe.height * 0.5f;
                    Vector2 c = points[i] + n * (halfWidth + 1.2f + halfDepth);
                    Rect footprint = Footprint(path, c, yaw, Vector3.one);
                    Rect lot = Grow(footprint, 1f);
                    if (!InsideCity(lot, 5f) || !CanPlace(lot, 0.4f)) continue;
                    if (PlaceModel(path, group, c, yaw, Vector3.one, true) == null) continue;
                    if (rng.NextDouble() < 0.4) PlaceProp(group, c + n * -(halfDepth + 1.3f) + t * Range(-2f, 2f));
                    Occupy(lot);
                    count++;
                }
            }

            BuildHouses(group);
        }

        /// <summary>Enche os quarteirões com casas de pátio procedurais, juntadas em pedaços de 52 m (poucos objetos)</summary>
        private static void BuildHouses(Transform parent)
        {
            var group = Group("Casas de Tijolo", parent);
            var plaster = Plaster();
            var mud = BrickMaterial("Mud Brick", MesopotamiaTextures.MudBrick);
            const float cell = 13f, chunk = 52f;
            var builders = new Dictionary<(int x, int z, int material), MeshBuilder>();
            Rect box = LineBounds(cityPolygon);

            for (float x = box.xMin + cell * 0.5f; x < box.xMax; x += cell)
            for (float z = box.yMin + cell * 0.5f; z < box.yMax; z += cell)
            {
                if (rng.NextDouble() < 0.1) continue; // pracinhas e hortas entre as casas
                float w = Range(7f, 11.5f), d = Range(7f, 11.5f);
                int door = rng.Next(4);
                bool turned = door % 2 == 1;
                float fx = turned ? d : w, fz = turned ? w : d;
                Vector2 c = new Vector2(x + Range(-1f, 1f) * Mathf.Max(0f, cell - fx - 1.5f) * 0.5f, z + Range(-1f, 1f) * Mathf.Max(0f, cell - fz - 1.5f) * 0.5f);
                Rect lot = Grow(new Rect(c.x - fx * 0.5f, c.y - fz * 0.5f, fx, fz), 0.9f);
                if (!InsideCity(lot, 5f) || !IsFree(lot) || NearRoad(lot, 0.6f) || NearWater(lot, 0.8f)) continue;

                var key = (Mathf.FloorToInt(c.x / chunk), Mathf.FloorToInt(c.y / chunk), rng.NextDouble() < 0.6 ? 0 : 1);
                if (!builders.TryGetValue(key, out var mb)) builders[key] = mb = new MeshBuilder();
                Vector3 chunkOrigin = new Vector3(key.Item1 * chunk, baseGround, key.Item2 * chunk);
                var yard = MesopotamiaMeshes.CourtyardHouse(mb, new Vector3(c.x, baseGround - 0.1f, c.y) - chunkOrigin, w, d, Range(3.2f, 4.6f), door, rng);
                if (yard.HasValue && rng.NextDouble() < 0.35) courtyardPalms.Add(c);
                Occupy(lot);
            }

            foreach (var kv in builders)
            {
                var (cx, cz, material) = kv.Key;
                string name = $"Houses {cx}_{cz}_{material}";
                MeshObject("Quarteirão", group, SaveMesh(kv.Value.ToMesh(name, true), name), material == 0 ? plaster : mud,
                    new Vector3(cx * chunk, baseGround, cz * chunk), Quaternion.identity, true);
            }
        }

        // ---------------------------------------------------------------- Tamareiras e junco

        private static void BuildPalms(Transform parent)
        {
            var group = Group("Tamareiras", parent);
            var foliage = VertexMaterial("Date Palm", 0.18f);
            var meshes = new Mesh[4];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = SaveMesh(MesopotamiaMeshes.DatePalm(100 + i, 6.5f + i), "Date Palm " + i);
            var palms = new List<Vector2>();
            Vector2 cityCenter = new Vector2(-15f, 135f);

            void Plant(Vector2 p, float scale)
            {
                palms.Add(p);
                var palm = MeshObject("Tamareira", group, meshes[rng.Next(meshes.Length)], foliage, OnGround(p) - Vector3.up * 0.1f,
                    Quaternion.Euler(0f, Range(0f, 360f), 0f), false, false);
                palm.transform.localScale = Vector3.one * scale;
                var capsule = palm.AddComponent<CapsuleCollider>();
                capsule.radius = 0.35f;
                capsule.height = 3f;
                capsule.center = new Vector3(0f, 1.5f, 0f);
                Occupy(Square(p, 0.5f));
            }

            bool TryPalm(Vector2 p, float spacing, float scale)
            {
                if (palms.Count >= 560 || InsidePolygon(cityPolygon, p)) return false;
                if (!CanPlace(Square(p, 0.6f), 0.5f)) return false;
                foreach (var q in palms)
                    if ((q - p).sqrMagnitude < spacing * spacing) return false;
                Plant(p, scale);
                return true;
            }

            // Palmeira no meio de alguns pátios
            foreach (var c in courtyardPalms) Plant(c, Range(0.6f, 0.85f));

            // Palmerais
            foreach (var grove in Groves)
                for (float x = grove.xMin + 2f; x <= grove.xMax - 2f; x += 6.5f)
                for (float z = grove.yMin + 2f; z <= grove.yMax - 2f; z += 6.5f)
                    TryPalm(new Vector2(x + Range(-1.6f, 1.6f), z + Range(-1.6f, 1.6f)), 4.2f, Range(0.8f, 1.2f));

            // Sombra no porto
            for (int k = 0; k < 14; k++)
                TryPalm(new Vector2(Range(HarborArea.xMin, HarborArea.xMax), Range(HarborArea.yMin, HarborArea.yMax)), 7f, Range(0.85f, 1.1f));

            // Margens do rio perto da cidade
            for (int i = 0; i < river.Points.Count; i += 2)
            {
                if (Vector2.Distance(river.Points[i], cityCenter) > 360f) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (rng.NextDouble() > 0.7) continue;
                    Vector2 t = Tangent(river.Points, i), r = RightOf(t) * side;
                    float d = river.Reach + 1.5f + Range(0f, 26f);
                    TryPalm(river.Points[i] + r * d + t * Range(-1.5f, 1.5f), 5f, Range(0.8f, 1.2f));
                }
            }

            // Ao longo do canal de irrigação, onde não tem campo
            for (int i = 0; i < farmCanal.Points.Count; i += 5)
            for (int side = -1; side <= 1; side += 2)
                if (rng.NextDouble() < 0.6)
                    TryPalm(farmCanal.Points[i] + RightOf(Tangent(farmCanal.Points, i)) * (side * (farmCanal.Reach + 1.3f)), 7f, Range(0.75f, 1.05f));
        }

        private static void BuildReeds(Transform parent)
        {
            var group = Group("Junco", parent);
            var material = VertexMaterial("Reeds", 0.35f);
            var meshes = new Mesh[4];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = SaveMesh(MesopotamiaMeshes.ReedClump(200 + i), "Reed Clump " + i);
            Vector2 cityCenter = new Vector2(-15f, 135f);

            void Clump(Vector2 p, float scale)
            {
                if (!TerrainRect.Contains(p)) return;
                foreach (var pier in piers)
                    if (Mathf.Sqrt(DistanceSq(p, pier.Start, pier.Start + pier.Dir * 13f)) < 3f) return;
                foreach (var b in bridges)
                    if (Vector2.Distance(p, b.Center) < b.Length * 0.5f + 2f) return;
                if (Square(VillagePos, 8f).Contains(p)) return;
                var reed = MeshObject("Junco", group, meshes[rng.Next(meshes.Length)], material, OnGround(p), Quaternion.Euler(0f, Range(0f, 360f), 0f), false, false);
                reed.transform.localScale = Vector3.one * scale;
            }

            for (int i = 0; i < river.Points.Count; i++)
            {
                if (Vector2.Distance(river.Points[i], cityCenter) > 330f) continue;
                for (int side = -1; side <= 1; side += 2)
                    if (rng.NextDouble() < 0.5)
                    {
                        Vector2 t = Tangent(river.Points, i);
                        Vector2 p = river.Points[i] + RightOf(t) * (side * (river.HalfWidth + Range(-1.4f, 1.4f))) + t * Range(-1f, 1f);
                        if (!HarborArea.Contains(p)) Clump(p, Range(0.8f, 1.3f));
                    }
            }

            // Pântano em volta da aldeia de junco
            int near = NearestIndex(river.Points, VillagePos);
            for (int k = 0; k < 80; k++)
            {
                Vector2 p = Vector2.Lerp(VillagePos, river.Points[near], Range(0.35f, 1.05f)) + new Vector2(Range(-16f, 16f), Range(-16f, 16f));
                if (Distance(p, river.Points) < river.HalfWidth + 7f) Clump(p, Range(0.9f, 1.4f));
            }

            for (int i = 0; i < farmCanal.Points.Count; i += 2)
            for (int side = -1; side <= 1; side += 2)
                if (rng.NextDouble() < 0.25)
                    Clump(farmCanal.Points[i] + RightOf(Tangent(farmCanal.Points, i)) * (side * (farmCanal.HalfWidth + Range(-0.3f, 0.8f))), Range(0.55f, 0.85f));
        }

        private static float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        // ---------------------------------------------------------------- NPCs

        private static void BuildNpcs(Transform parent)
        {
            var group = Group("NPCs", parent);
            var idle = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(IdleControllerPath);
            if (idle == null) idle = Controller("Idle", IdleClip);
            var sitting = Controller("Sitting Idle", SittingClip);

            var linen = LitColor("Robe Linen", new Color(0.86f, 0.8f, 0.66f));
            var ochre = LitColor("Robe Ochre", new Color(0.75f, 0.55f, 0.27f));
            var madder = LitColor("Robe Madder", new Color(0.6f, 0.25f, 0.18f));
            var brown = LitColor("Robe Brown", new Color(0.45f, 0.34f, 0.23f));
            var white = LitColor("Robe White", new Color(0.93f, 0.91f, 0.86f));
            var indigo = LitColor("Robe Indigo", new Color(0.28f, 0.33f, 0.48f));
            Material[] townsfolk = { linen, ochre, brown, indigo, madder };
            Material Any() => townsfolk[rng.Next(townsfolk.Length)];

            // Com diálogo
            Npc(group, "Guarda do Portão", OnGround(SouthGate + new Vector2(4.5f, -5f)), 180f, brown, idle, Dialogue("Gate Guard"));
            Npc(group, "Mercador", merchantSpot, merchantYaw, madder, idle, Dialogue("Merchant"));
            Npc(group, "Escriba", scribeSpot, scribeYaw, linen, idle, Dialogue("Scribe"));
            Npc(group, "Guarda do Eanna", OnGround(new Vector2(EannaX + 5.5f, EannaSouthZ - 9f)), 180f, ochre, idle, Dialogue("Temple Guard"));
            Npc(group, "Sacerdotisa", OnGround(new Vector2(EannaX - 5.5f, EannaSouthZ - 9f)), 180f, white, idle, Dialogue("Priestess"));
            Npc(group, "Sacerdote de Anu", priestSpot, priestYaw, white, idle, Dialogue("Priest of Anu"));
            Npc(group, "Agricultor", farmerSpot, farmerYaw, brown, idle, Dialogue("Farmer"));
            if (boatmanSpot != Vector3.zero)
                Npc(group, "Barqueiro", boatmanSpot, boatmanYaw, ochre, idle, Dialogue("Boatman"));

            // Moradores (sem diálogo), para a cidade não parecer vazia
            Npc(group, "Aprendiz de Escriba", studentSpot, 180f, linen, sitting, Dialogue("Scribe Apprentice"));
            for (int k = 0; k < 8; k++)
            {
                Vector2 p = new Vector2(Range(HarborArea.xMin + 4f, HarborArea.xMax - 4f), Range(HarborArea.yMin + 3f, HarborArea.yMax - 3f));
                if (IsFree(Square(p, 0.5f))) Ambient(group, p, new Vector2(p.x + Range(-5f, 5f), -30f), Any(), idle);
            }
            Ambient(group, MarketCenter + new Vector2(3.2f, -3.4f), MarketCenter, Any(), idle);
            Ambient(group, MarketCenter + new Vector2(-4.1f, 2.6f), MarketCenter, Any(), idle);
            Ambient(group, MarketCenter + new Vector2(-1.5f, -4.8f), MarketCenter, Any(), idle);
            for (int k = 0; k < 4; k++)
                Ambient(group, new Vector2(EannaX - 9f + k * 6f, EannaSouthZ - 14f + Range(-1f, 1f)), new Vector2(EannaX, EannaSouthZ), k % 2 == 0 ? white : linen, idle);
            foreach (var (points, halfWidth) in roads)
                for (int i = 6; i < points.Count - 6; i += 23)
                {
                    Vector2 t = Tangent(points, i), p = points[i] + RightOf(t) * (halfWidth * 0.6f);
                    if (InsidePolygon(cityPolygon, p) && IsFree(Square(p, 0.4f))) Ambient(group, p, p + t * (rng.NextDouble() < 0.5 ? 3f : -3f), Any(), idle);
                }
            Ambient(group, BrickYardPos + new Vector2(2.6f, -3.2f), BrickYardPos, brown, idle);
            Ambient(group, VillagePos + new Vector2(-7f, -3f), VillagePos, Any(), idle);
            Ambient(group, VillagePos + new Vector2(5f, -8f), VillagePos, Any(), idle);
            Ambient(group, AnuStairFoot + new Vector2(3f, 2.5f), AnuCenter, white, idle);
            int farmers = 0;
            foreach (var f in fields)
                if (f.Crops && farmers < 4 && rng.NextDouble() < 0.4)
                {
                    Ambient(group, new Vector2(f.Area.xMin - 1f, f.Area.center.y), f.Area.center, brown, idle);
                    farmers++;
                }
        }

        private static void Ambient(Transform group, Vector2 position, Vector2 lookAt, Material robe, RuntimeAnimatorController controller)
        {
            Vector2 dir = lookAt - position;
            float yaw = dir.sqrMagnitude > 0.01f ? Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg : 0f;
            Npc(group, "Morador", OnGround(position), yaw, robe, controller, null);
            Occupy(Square(position, 0.5f));
        }

        private static GameObject Npc(Transform group, string name, Vector3 position, float yaw, Material robe, RuntimeAnimatorController controller, DialogueAsset dialogue)
        {
            var model = LoadModel(CharacterModel);
            if (model == null) return null;

            // Raiz com colisão e diálogo; o modelo animado fica num filho (o Idle tem rotação na raiz)
            var root = new GameObject(name);
            root.transform.SetParent(group, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.12f, 0f);
            capsule.height = 2f;
            capsule.radius = 0.4f;
            if (dialogue != null) root.AddComponent<NpcDialogue>().dialogue = dialogue;

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.name = "Animated Model";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;

            var animator = visual.GetComponent<Animator>();
            if (animator == null) animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            visual.AddComponent<AnimatorRandomStart>();

            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = robe;
                renderer.sharedMaterials = mats;
            }

            return root;
        }

        /// <summary>
        /// Monta UM NPC na cena que esta aberta, para os menus de setup usarem.
        /// <para>
        /// Existe porque o <b>Build Map</b> nao serve para trazer um NPC novo a uma cena
        /// antiga: ele constroi tudo dentro de <c>Mesopotamia (Gerado)</c> e, de proposito,
        /// nao mexe no que ja estava na cena. Numa cena cuja raiz tem outro nome, rodar o
        /// Build Map nao reconstroi nada — monta um mapa inteiro em paralelo ao que ja
        /// existe, com NPCs, POIs e props duplicados. Este caminho acrescenta so o NPC.
        /// </para>
        /// </summary>
        internal static GameObject BuildStandaloneNpc(Transform group, string name,
            Vector3 position, float yaw, string robeName, Color robe, string dialogueFile)
        {
            var idle = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(IdleControllerPath);
            if (idle == null) idle = Controller("Idle", IdleClip);
            // O nome do manto vem de fora, e nao do nome do NPC, para cair no mesmo material que
            // o BuildNpcs ja compartilha entre os habitantes em vez de criar um asset por pessoa.
            return Npc(group, name, position, yaw, LitColor(robeName, robe), idle,
                Dialogue(dialogueFile));
        }

        /// <summary>Cria ou atualiza o asset do diálogo com o texto de MesopotamiaContent (o arquivo mantém o nome, as referências continuam valendo)</summary>
        private static DialogueAsset Dialogue(string file)
        {
            var (_, speaker, nodes) = MesopotamiaContent.Dialogues.First(d => d.file == file);
            string path = $"{Folder}/Dialogue/{file}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DialogueAsset>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.speakerName = speaker;
            asset.nodes = nodes();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        [MenuItem("Atlas/Mesopotamia/Update NPC Dialogues")]
        public static void UpdateDialogues()
        {
            EnsureFolders();
            foreach (var d in MesopotamiaContent.Dialogues) Dialogue(d.file);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Mesopotamia] {MesopotamiaContent.Dialogues.Length} diálogos atualizados a partir de MesopotamiaContent.cs.");
        }

        private static RuntimeAnimatorController Controller(string name, string clipPath)
        {
            string path = $"{Folder}/Animation/{name}.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var state = controller.layers[0].stateMachine.AddState(name);
            state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            controller.layers[0].stateMachine.defaultState = state;
            return controller;
        }

        // ---------------------------------------------------------------- Pontos de interesse

        private static void BuildPois(Transform parent)
        {
            var group = Group("Pontos de Interesse", parent);
            Poi(group, MesopotamiaContent.UrukWalls, SouthGate + new Vector2(0f, -9f), new Vector3(16f, 8f, 10f));
            if (piers.Count > 1) Poi(group, MesopotamiaContent.Harbor, piers[1].Start - piers[1].Dir * 3f, new Vector3(14f, 8f, 10f));
            Poi(group, MesopotamiaContent.Market, MarketCenter, new Vector3(17f, 8f, 17f));
            Poi(group, MesopotamiaContent.Houses, new Vector2(-8f, 62f), new Vector3(8f, 8f, 6f));
            if (bridges.Count > 0)
            {
                var urban = bridges.Where(b => b.OverWater == cityCanal).OrderBy(b => Vector2.Distance(b.Center, new Vector2(80f, 140f))).FirstOrDefault();
                if (urban.OverWater != null) Poi(group, MesopotamiaContent.CityCanals, urban.Center, new Vector3(12f, 8f, 12f));
            }
            Poi(group, MesopotamiaContent.Eanna, new Vector2(EannaX, EannaSouthZ - 12f), new Vector3(26f, 8f, 10f));
            Poi(group, MesopotamiaContent.WhiteTemple, AnuStairFoot + new Vector2(3.5f, 0f), new Vector3(10f, 8f, 12f));
            Poi(group, MesopotamiaContent.UrukZiggurat, new Vector2(-50f, 190f), new Vector3(8f, 8f, 16f));
            Poi(group, MesopotamiaContent.Brickworks, BrickYardPos, new Vector3(10f, 8f, 10f));
            Poi(group, MesopotamiaContent.Writing, ScribeCorner, new Vector3(10f, 8f, 9f));
            Poi(group, MesopotamiaContent.Irrigation, shadufSpot, new Vector3(14f, 8f, 12f));
            Poi(group, MesopotamiaContent.ReedHouse, VillagePos, new Vector3(22f, 8f, 22f));
            Poi(group, MesopotamiaContent.DatePalms, new Vector2(66f, 10f), new Vector3(10f, 8f, 16f));
            if (piers.Count > 0) Poi(group, MesopotamiaContent.River, piers[piers.Count - 1].Start - piers[piers.Count - 1].Dir * 3f, new Vector3(12f, 8f, 12f));
        }

        private static void Poi(Transform group, MesopotamiaContent.PoiInfo info, Vector2 center, Vector3 size)
        {
            string path = $"{Folder}/POI/{info.Id}.asset";
            var data = AssetDatabase.LoadAssetAtPath<PointOfInterestData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<PointOfInterestData>();
                data.id = info.Id;
                data.displayName = info.Name;
                data.facts = info.Facts;
                data.fallbackText = info.Fallback;
                data.onlyOnce = true;
                AssetDatabase.CreateAsset(data, path);
            }

            var go = new GameObject("POI - " + info.Name);
            go.transform.SetParent(group, false);
            go.transform.position = OnGround(center) + Vector3.up * (size.y * 0.5f - 1f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var trigger = go.AddComponent<PointOfInterestTrigger>();
            var serialized = new SerializedObject(trigger);
            serialized.FindProperty("data").objectReferenceValue = data;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
