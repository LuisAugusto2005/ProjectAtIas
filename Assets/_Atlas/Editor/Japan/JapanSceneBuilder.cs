using System;
using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using A = Atlas.EditorTools.Japan.JapanArchitecture;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// Generates the Feudal Japan level (early Edo period): castle town to the north, Inari shrine on a hill to the
    /// north-west, Buddhist temple to the west, tea garden and bamboo grove to the south-west, rice village to the
    /// south, fishing village on the east coast, Mount Fuji on the horizon and Susanoo's storm island (boss arena,
    /// disarmed) out at sea. Menu: Atlas > Japan > Build Japan Scene.
    /// Batch: -executeMethod Atlas.EditorTools.Japan.JapanSceneBuilder.BuildBatch
    /// The scene, terrain and meshes are regenerated on every build. Materials, terrain layers, POIs, dialogues and the
    /// LevelDefinition are created only when missing, so Inspector edits to them survive a rebuild.
    /// </summary>
    public static partial class JapanSceneBuilder
    {
        public const string ScenePath = "Assets/_Atlas/CulturalScenes/Japan.unity";
        private const string Root = "Assets/_Atlas/Environment/Japan";
        private const string MeshFolder = Root + "/Meshes";
        private const string MaterialFolder = Root + "/Materials";
        private const string TerrainFolder = Root + "/Terrain";
        private const string TextureFolder = Root + "/Textures";
        private const string PoiFolder = Root + "/POI";
        private const string DialogueFolder = Root + "/Dialogue";
        private const string LevelPath = "Assets/_Atlas/Levels/Japan.asset";
        private const string PlayerPrefabPath = "Assets/_Atlas/Prefabs/Player.prefab";
        private const string NavigatorPrefabPath = "Assets/_Atlas/Prefabs/Navig.prefab";
        private const string CameraIntroPath = "Assets/_Atlas/Models/Camera/CameraIntro.controller";
        private const string CharacterModelPath = "Assets/_Atlas/Models/Player/Placeholder/_CharacterCubeGuy.fbx";
        private const string IdleControllerPath = "Assets/_Atlas/Dialogue/GuideIdle.controller";
        private const string TerrainMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat";
        private const string SharedTextureFolder = "Assets/_Atlas/Environment/Mesopotamia/Textures";

        // The camera intro clip keys absolute positions around this spawn (same as Mesopotamia and Greece).
        private const float GroundY = -1.02f;
        private static readonly Vector3 Spawn = new Vector3(0.49192f, GroundY, -1.259f);
        private const float SeaLevel = GroundY - 1.2f;

        // Terrain: 560 x 560 m, compact on purpose; the plains sit 26 m above the terrain bottom so the sea, moat and
        // river can be carved. Shape (unlike Greece's): a valley closed by mountains to the west, north and east that
        // opens onto the sea to the south, with a bay to the south-east and a cape from which the bridge leaves for
        // Susanoo's island.
        // The playable area is the inner 560 m square (barriers at +-MapHalf); the terrain reaches 140 m further on
        // every side, where the ranges keep rising into a backdrop of tall peaks, so the edge of the world never shows.
        private const float MapHalf = 280f;
        private const float TerrainSize = 840f, TerrainHeight = 200f, TerrainBase = 26f;
        private const int HeightRes = 1025, AlphaRes = 512;
        private static readonly Vector3 TerrainOrigin = new Vector3(-TerrainSize * 0.5f, GroundY - TerrainBase, -TerrainSize * 0.5f);

        // Coastline from west to east, land on its left (north): the south shore, the cape going south and back up,
        // the bay, then the shore again. Ends reach past the terrain.
        private static readonly Vector2[] Coast =
        {
            V(-460f, -150f), V(-330f, -146f), V(-220f, -140f), V(-150f, -138f), V(-100f, -142f), V(-60f, -132f), V(-20f, -120f), V(10f, -118f),
            V(35f, -135f), V(45f, -170f), V(50f, -205f), V(58f, -222f), V(68f, -210f), V(72f, -170f), V(70f, -130f),
            V(78f, -85f), V(95f, -58f), V(125f, -48f), V(155f, -58f), V(180f, -80f), V(195f, -105f), V(215f, -125f),
            V(250f, -135f), V(330f, -140f), V(460f, -145f),
        };

        // Castle on a hill (like Himeji, a castle on a hill in a plain): walled stone plateau, a terrace ring below
        // the walls, a gentle slope down to a moat crossed by a causeway on the south side. Distances are measured
        // from the edge of the rounded-rectangle plateau.
        private static readonly Vector2 CastleCenter = new Vector2(0f, 150f), CastlePlateau = new Vector2(26f, 20f);
        private const float CastleCorner = 5f, CastleTop = 12f, TerraceHeight = 5f, WallRun = 3f, TerraceEnd = 16f, SlopeEnd = 32f;
        private const float MoatInner = 35f, MoatOuter = 44f, CausewayHalf = 5f, MoatWater = -0.9f;
        private const float CastleStairZ = 150f, CastleStairHalfWidth = 2.4f;

        // Inari shrine on a round hill in the north-east foothills; the torii path climbs its west side.
        private static readonly Vector2 ShrineCenter = new Vector2(130f, 150f);
        private const float ShrineRadius = 24f, ShrineFalloff = 58f, ShrineHeight = 16f, ShrinePathHalf = 2.4f;
        private static readonly Vector2[] ShrinePath = { V(75.5f, 130f), V(88f, 135f), V(100f, 140f), V(111f, 144f), V(119f, 147.5f) };

        // Temple precinct at the foot of the western mountains; tea garden and bamboo grove east of the town.
        private static readonly Vector2 TempleCenter = new Vector2(-140f, 105f), TempleHalf = new Vector2(38f, 30f);
        private static readonly Rect TeaGarden = new Rect(78f, 26f, 44f, 38f);
        private static readonly Vector2 PondCenter = new Vector2(93f, 42f), PondRadii = new Vector2(13f, 7.5f);
        private static readonly Rect BambooGrove = new Rect(130f, 26f, 56f, 50f);

        // Rice village and paddies in the south-west, watered by a canal from the river.
        private static readonly Vector2 MarketCenter = new Vector2(20f, 36f);
        private static readonly Vector2 VillageCenter = new Vector2(-132f, -52f);
        private static readonly Rect VillageRect = new Rect(-157f, -74f, 50f, 44f);
        private static readonly Rect PaddyArea = new Rect(-192f, -125f, 99f, 170f);
        private const float CanalZ = -82f, CanalFromX = -168f, CanalToX = -70f;

        // Fishing harbour at the head of the bay (piers run south), the storm island beyond the cape and the bridge.
        private static readonly Vector2 HarborCenter = new Vector2(124f, -40f);
        private static readonly float[] PierX = { 110f, 124f, 138f };
        private const float PierStartZ = -46f, PierLength = 30f;
        private static readonly Vector2 IslandCenter = new Vector2(175f, -190f);
        private const float IslandRadius = 24f, IslandFoot = 42f, SeaFloor = -9f;
        private const int IslandFlights = 4, IslandStepsPerFlight = 30;
        private const float IslandStepRise = 0.2f, IslandStepTread = 0.42f, IslandStairHalfWidth = 1.8f, IslandFlightSpacing = 4.4f, IslandLandingDepth = 4f;
        // Zigzag stair on the island's west face: flights along Z centred on IslandStairZ; the entrance landing (and
        // the top landing) lie just south of the flights, so the bridge comes in along their middle.
        private const float IslandStairFootX = 133f, IslandStairZ = -186f;
        private const float BridgeZ = IslandStairZ - IslandStepsPerFlight * IslandStepTread * 0.5f - IslandLandingDepth * 0.5f;
        private const float BridgeDeck = 1.1f, BridgeStartX = 66f, BridgeEndX = 127f, SeaToriiX = 97f;
        private static float IslandTop => BridgeDeck + IslandFlights * IslandStepsPerFlight * IslandStepRise; // 25.1
        private static float IslandEdgeX => IslandCenter.x - IslandRadius;
        private static float IslandFlightX(int k) => IslandStairFootX + k * IslandFlightSpacing;
        private const float ArenaRadius = 17f;

        // Mount Fuji, far beyond the northern hills (a backdrop, not part of the playable terrain): behind the castle,
        // a little to the left, as seen from the spawn.
        private static readonly Vector3 FujiPosition = new Vector3(-420f, GroundY - 40f, 1500f);
        private const float FujiRadius = 700f, FujiHeight = 400f;

        private static readonly Vector2[] RiverControl =
        {
            V(-152f, 440f), V(-146f, 370f), V(-140f, 300f), V(-125f, 220f), V(-98f, 165f), V(-80f, 115f), V(-66f, 70f), V(-66f, 30f), V(-62f, 8f),
            V(-62f, -20f), V(-72f, -75f), V(-85f, -115f), V(-92f, -150f), V(-96f, -200f),
        };

        // Bridges where roads cross the river: red arched bridge on the west road, a plank bridge on the town's
        // northern road to the temple.
        private static readonly Vector2 RedBridge = V(-62f, 8f), NorthBridge = V(-66f, 70f);

        private static readonly Vector2[][] Roads =
        {
            // Main street north through the castle town to the causeway and the outer gate, then up to the east stair.
            new[] { V(0.5f, 4f), V(0.5f, 30f), V(1f, 60f), V(1f, 84f), V(0f, 94f), V(0f, 104f) },
            new[] { V(0f, 104f), V(18f, 110f), V(34f, 122f), V(42f, 136f), V(42f, 150f) },
            // South-east road to the harbour, then along the bay shore and down the cape to the island bridge.
            new[] { V(5f, 0f), V(40f, -15f), V(80f, -30f), V(100f, -42f), V(124f, -44f) },
            new[] { V(100f, -42f), V(84f, -62f), V(70f, -85f), V(62f, -120f), V(60f, -160f), V(62f, -185f), V(66f, BridgeZ) },
            // West road over the red bridge, up the river's west bank to the temple gate.
            new[] { V(-5f, 0f), V(-35f, 4f), V(-62f, 8f), V(-82f, 30f), V(-95f, 70f), V(-100f, 100f), V(-102f, 105f) },
            // From the town west over the plank bridge to the temple road.
            new[] { V(1f, 72f), V(-40f, 72f), V(-66f, 70f), V(-95f, 70f) },
            // From the red bridge south-west to the village square.
            new[] { V(-62f, 8f), V(-75f, -5f), V(-100f, -25f), V(-132f, -52f) },
            // South to the beach and the cape.
            new[] { V(0.5f, -6f), V(5f, -50f), V(25f, -95f), V(50f, -125f), V(60f, -160f) },
            // East to the tea garden gate, then around it to the bamboo grove.
            new[] { V(6f, 4f), V(45f, 25f), V(70f, 50f), V(78f, 58f) },
            new[] { V(78f, 58f), V(75f, 72f), V(128f, 66f), V(186f, 55f) },
            // North-east from the town to the foot of the torii path.
            new[] { V(1f, 60f), V(50f, 86f), V(72f, 118f), V(75.5f, 130f) },
        };

        /// <summary>Axis-aligned stair flight or landing. Heights are meters above GroundY (same model as Greece).</summary>
        private struct StairPiece
        {
            public Vector2 min, max;
            public float y0, rise;
            public int steps;
            public bool alongX, reverse;
            public int wallMask;
            public float gapFrom, gapTo, gapZ, gapX;
            public bool gapAlongZ;

            public float Run => alongX ? max.x - min.x : max.y - min.y;

            public bool Contains(Vector2 p, float margin) =>
                p.x >= min.x - margin && p.x <= max.x + margin && p.y >= min.y - margin && p.y <= max.y + margin;

            public float StepTop(int i) => steps > 0 ? y0 + (i + 1) * rise / steps : y0;

            public float TopAt(Vector2 p)
            {
                if (steps <= 0) return y0;
                float along = alongX ? p.x - min.x : p.y - min.y;
                if (reverse) along = Run - along;
                return StepTop(Mathf.Clamp(Mathf.FloorToInt(along / (Run / steps)), 0, steps - 1));
            }
        }

        private static readonly StairPiece[] CastleStair = BuildCastleStair();
        private static readonly StairPiece[] IslandStair = BuildIslandStair();

        private static StairPiece[] BuildCastleStair()
        {
            const int steps = 35;
            const float tread = 0.42f;
            float top = CastleCenter.x + CastlePlateau.x + 1.3f, bottom = top + steps * tread;
            float z0 = CastleStairZ - CastleStairHalfWidth, z1 = CastleStairZ + CastleStairHalfWidth;
            return new[]
            {
                // Climbs west from the terrace to the wall top, then a landing through the gate onto the plateau.
                new StairPiece { min = V(top, z0), max = V(bottom, z1), y0 = TerraceHeight, rise = CastleTop - TerraceHeight, steps = steps, alongX = true, reverse = true, wallMask = 4 | 8 },
                new StairPiece { min = V(top - 6f, z0), max = V(top, z1), y0 = CastleTop, alongX = true, wallMask = 0 },
            };
        }

        private static StairPiece[] BuildIslandStair()
        {
            float run = IslandStepsPerFlight * IslandStepTread, rise = IslandStepsPerFlight * IslandStepRise;
            float z0 = IslandStairZ - run * 0.5f, z1 = IslandStairZ + run * 0.5f, hw = IslandStairHalfWidth;
            float x0 = IslandFlightX(0);
            var pieces = new List<StairPiece>
            {
                // Entrance landing where the bridge arrives (west), open to the first flight (north); walled where
                // its north edge is not the flight.
                new StairPiece
                {
                    min = V(BridgeEndX - 2f, z0 - IslandLandingDepth), max = V(x0 + hw, z0), y0 = BridgeDeck, wallMask = 2 | 4,
                    gapFrom = BridgeEndX - 2f, gapTo = x0 - hw - 0.4f, gapZ = z0 + 0.2f,
                },
            };
            for (int k = 0; k < IslandFlights; k++)
            {
                bool north = k % 2 == 0;
                float x = IslandFlightX(k);
                pieces.Add(new StairPiece { min = V(x - hw, z0), max = V(x + hw, z1), y0 = BridgeDeck + k * rise, rise = rise, steps = IslandStepsPerFlight, reverse = !north, wallMask = 1 | 2 });
                bool last = k == IslandFlights - 1;
                float east = last ? IslandEdgeX + 4f : IslandFlightX(k + 1) + hw;
                pieces.Add(new StairPiece
                {
                    min = V(x - hw, north ? z1 : z0 - IslandLandingDepth),
                    max = V(east, north ? z1 + IslandLandingDepth : z0),
                    y0 = BridgeDeck + (k + 1) * rise,
                    // Far edge and west end walled; the east end opens onto the plateau on the top landing.
                    wallMask = (north ? 8 : 4) | 1 | (last ? 0 : 2),
                    gapFrom = x + hw + 0.4f,
                    gapTo = last ? IslandEdgeX : IslandFlightX(k + 1) - hw - 0.4f,
                    gapZ = north ? z1 - 0.2f : z0 + 0.2f,
                });
            }
            return pieces.ToArray();
        }

        private static Material[] palette;
        private static Material vegetationMaterial;
        private static Terrain terrain;
        private static List<Vector2> riverPath;
        private static float[,] riverDistance, coastDistance;
        private static List<Rect> paddies;
        private static readonly HashSet<string> meshNames = new HashSet<string>();

        [MenuItem("Atlas/Japan/Build Japan Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild Japan scene",
                    "Japan.unity, its terrain and its generated meshes will be regenerated; manual edits to them are lost.\n\n" +
                    "Materials, terrain layers, POIs, dialogues and the LevelDefinition are kept.", "Rebuild", "Cancel"))
                return;
            Build();
        }

        public static void BuildBatch() => Build();

        private static void Build()
        {
            try
            {
                Progress("Preparing folders", 0.02f);
                foreach (var folder in new[] { MeshFolder, MaterialFolder, TerrainFolder, TextureFolder, PoiFolder, DialogueFolder })
                    EnsureFolder(folder);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                palette = CreatePalette();
                vegetationMaterial = CreateVegetationMaterial();

                Progress("Sculpting terrain", 0.08f);
                riverPath = Densify(RiverControl, 3f);
                riverDistance = BuildRiverDistance();
                coastDistance = BuildCoastDistance();
                paddies = PlanPaddies();
                var world = new GameObject("Japão").transform;
                terrain = BuildTerrain(world);
                // The player, the Navigator and the camera intro clip use fixed heights around the spawn.
                float spawnGround = terrain.SampleHeight(Spawn) + TerrainOrigin.y;
                if (Mathf.Abs(spawnGround - GroundY) > 0.2f)
                    Debug.LogError($"[Japan] Terrain at the spawn is at {spawnGround:F2} m, expected {GroundY:F2} m.");

                Progress("Sky, light and water", 0.3f);
                SetupEnvironment();
                BuildWater(world);
                BuildMapLimits(world);

                Progress("Crossroads and castle town", 0.4f);
                BuildCrossroads(world);
                BuildCastle(world);
                BuildCastleTown(world);
                Progress("Shrine and temple", 0.5f);
                BuildShrine(world);
                BuildTemple(world);
                BuildTeaGarden(world);
                Progress("Village and harbour", 0.58f);
                BuildVillage(world);
                BuildHarbor(world);
                BuildBridges(world);
                Progress("Storm island", 0.64f);
                BuildIsland(world);
                BuildFuji(world);
                Progress("Countryside", 0.7f);
                BuildCountryside(world);
                BuildRoadside(world);
                BuildFarmland(world);
                Progress("Particles", 0.8f);
                BuildVisuals(world);

                Progress("Level data", 0.85f);
                var pois = CreatePois();
                var level = LoadOrCreate<LevelDefinition>(LevelPath, FillLevel);
                JapanItemSetup.SetupItems(); // items, nodes, quests and recap come from code, like Mesopotamia's
                // The level asset is only created when missing, so a rebuild keeps its content; the dialogue assets
                // are (re)written from code every time, which also makes a from-scratch build work.
                JapanNarrative.WriteDialogues();
                var dialogues = new Dictionary<string, DialogueAsset>();
                foreach (var file in new[] { "Samurai", "Miko", "Monk", "Tea Master", "Farmer", "Fisherman", "Swordsmith", "Noh Actor", "Traveler" })
                    dialogues[file] = AssetDatabase.LoadAssetAtPath<DialogueAsset>($"{DialogueFolder}/{file}.asset");

                Progress("Player, Navigator and NPCs", 0.9f);
                SetupPlayerAndSystems(level);
                BuildPoiTriggers(world, pois);
                BuildNpcs(world, dialogues);
                // The Japanese outfit with its own humanoid Animator (see PlayerCharacterVisual).
                PlayerVisualSetup.UseJapanModel();
                // Last, because it finds the player's katana, the terrain colliders and the arena the steps above made.
                JapanNarrativeSetup.Setup();

                Progress("Saving", 0.97f);
                RemoveStaleMeshes();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddToBuildSettings();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Japan] Scene built and saved to {ScenePath} ({meshNames.Count} meshes).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                terrain = null;
                riverDistance = null;
                coastDistance = null;
                meshNames.Clear();
            }
        }

        // ------------------------------------------------------------------ terrain

        private static Terrain BuildTerrain(Transform parent)
        {
            const string dataPath = TerrainFolder + "/Japan Terrain.asset";
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, dataPath); // saved before painting, or the alphamaps are lost
            }
            data.heightmapResolution = HeightRes;
            data.size = new Vector3(TerrainSize, TerrainHeight, TerrainSize);
            int res = data.heightmapResolution;
            float cell = TerrainSize / (res - 1);
            var heights = new float[res, res];
            for (int zi = 0; zi < res; zi++)
            for (int xi = 0; xi < res; xi++)
            {
                float x = TerrainOrigin.x + xi * cell, z = TerrainOrigin.z + zi * cell;
                heights[zi, xi] = Mathf.Clamp01((Height(x, z, riverDistance[zi, xi], coastDistance[zi, xi]) + TerrainBase) / TerrainHeight);
            }
            data.SetHeights(0, 0, heights);
            data.alphamapResolution = AlphaRes;
            data.baseMapResolution = 512;
            data.terrainLayers = CreateTerrainLayers();
            PaintTerrain(data);
            EditorUtility.SetDirty(data);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terreno";
            go.transform.SetParent(parent, false);
            go.transform.position = TerrainOrigin;
            var result = go.GetComponent<Terrain>();
            var material = AssetDatabase.LoadAssetAtPath<Material>(TerrainMaterialPath);
            if (material != null) result.materialTemplate = material;
            result.heightmapPixelError = 4f;
            result.basemapDistance = 650f;
            result.drawInstanced = true;
            return result;
        }

        /// <summary>Terrain height in meters relative to the plains (GroundY).</summary>
        private static float Height(float x, float z, float riverD, float coastD)
        {
            var p = new Vector2(x, z);
            float noise = (Mathf.PerlinNoise(x * 0.012f + 11.7f, z * 0.012f + 42.3f) - 0.5f) * 1.6f
                          + (Mathf.PerlinNoise(x * 0.045f + 3.1f, z * 0.045f + 17.9f) - 0.5f) * 0.4f;
            // Gentle ground, never deep enough to dip under the sea plane that spans the whole map.
            float h = Mathf.Max(noise * 2.2f, -0.6f);
            h *= Ramp(14f, 26f, Vector2.Distance(p, V(Spawn.x, Spawn.z)));
            h *= RectRamp(p, VillageRect.center, VillageRect.size * 0.5f, 10f);
            h *= RectRamp(p, TempleCenter, TempleHalf, 12f);
            h *= RectRamp(p, TeaGarden.center, TeaGarden.size * 0.5f, 10f);
            h *= RectRamp(p, V(8f, 55f), V(37f, 32f), 10f); // town

            // Wooded mountains close the valley to the west, north and east; the east range fades out at the bay.
            float ridge = Mathf.PerlinNoise(x * 0.01f + 7.3f, z * 0.01f + 2.1f);
            float ridgeDetail = Mathf.PerlinNoise(x * 0.035f + 21f, z * 0.035f + 8f);
            float west = Ramp(-190f, -272f, x);
            // Low northern hills: Mount Fuji must show above them from the spawn and from the shrine lookout.
            float north = Ramp(218f, 276f, z) * 0.45f;
            // A saddle in the near northern hills along the line of sight from the shrine lookout to Mount Fuji; the
            // far ridge stays, hiding the foot of the mountain (and the end of the terrain) so its snowy top rises over it.
            float saddle = 1f - 0.8f * (1f - Ramp(25f, 95f, FujiSightDistance(p))) * (1f - Ramp(170f, 250f, FujiSightAlong(p)));
            north *= saddle;
            float east = Ramp(205f, 268f, x) * Ramp(-115f, -55f, z);
            float mountain = Mathf.Max(west, Mathf.Max(north, east));
            h += mountain * (24f + 52f * ridge + 12f * ridgeDetail);
            // Past the barriers: tall peaks to the west and east (fading out before the coast), only a little higher
            // to the north, where the river comes down a gorge. Slightly lower again at the very edge of the terrain,
            // so from inside the valley the skyline is always a crest, never the cut edge.
            // Signed distances past the barriers (negative inside), so the ramps below are exactly zero in the valley.
            float outX = Mathf.Abs(x) - MapHalf, outZ = z - MapHalf;
            float peaks = Mathf.PerlinNoise(x * 0.006f + 31f, z * 0.006f + 5f);
            float sides = Ramp(-10f, 90f, outX) * (x < 0f ? Ramp(-165f, -95f, z) : Ramp(-150f, -75f, z));
            float back = Ramp(-10f, 90f, outZ) * 0.22f * saddle;
            float edge = 1f - 0.25f * Ramp(105f, 140f, Mathf.Max(outX, outZ));
            h += Mathf.Max(sides, back) * (34f + 66f * peaks) * edge;

            h = Mathf.Max(h, CastleHill(p));
            h = Mathf.Max(h, ShrineHill(p));
            h = CarveShrinePath(p, h);
            h = CarveMoat(p, h);
            h = CarvePond(p, h);
            h = CarvePaddies(p, h);
            h = CarveCanal(p, h);

            h = Mathf.Lerp(h, SeaFloor, Ramp(4f, -24f, coastD));
            h = Mathf.Max(h, BridgeFoot(p));
            h = Mathf.Max(h, IslandTerrain(p));

            if (riverD < 120f)
            {
                float profile = riverD < 4.5f ? -2.2f : Mathf.Lerp(-2.2f, 0f, Ramp(4.5f, 10f, riverD));
                float widen = Mathf.Min(Mathf.Max(h, 0f) * 0.6f, 50f);
                h = Mathf.Lerp(Mathf.Min(h, profile), h, Ramp(10f, 10f + widen + 0.01f, riverD));
            }
            return CarveStairs(p, h);
        }

        /// <summary>Signed distance from the castle plateau's rounded rectangle (negative inside).</summary>
        private static float CastleDistance(Vector2 p)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - CastleCenter.x), Mathf.Abs(p.y - CastleCenter.y)) - (CastlePlateau - Vector2.one * CastleCorner);
            float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - CastleCorner;
        }

        private static float CastleHill(Vector2 p)
        {
            float d = CastleDistance(p);
            // The ground drops just inside the plateau edge, so the concave stone wall mesh (which leans out from the
            // edge) is never buried; the plastered walls 1.2 m in keep people away from the drop.
            if (d <= -0.7f) return CastleTop;
            if (d < TerraceEnd) return TerraceHeight - (d < WallRun + 0.6f ? 0.4f : 0f);
            return TerraceHeight * (1f - Ramp(TerraceEnd, SlopeEnd, d));
        }

        private static float CarveMoat(Vector2 p, float h)
        {
            float d = CastleDistance(p);
            if (d < MoatInner - 4f || d > MoatOuter + 4f) return h;
            if (p.y < CastleCenter.y && Mathf.Abs(p.x - CastleCenter.x) < CausewayHalf) return h; // causeway
            float bed = -3f;
            float depth = Mathf.Min(Ramp(MoatInner - 2f, MoatInner + 1f, d), 1f - Ramp(MoatOuter - 1f, MoatOuter + 2f, d));
            float side = Ramp(CausewayHalf, CausewayHalf + 2f, Mathf.Abs(p.x - CastleCenter.x));
            if (p.y < CastleCenter.y) depth *= side;
            return Mathf.Lerp(h, Mathf.Min(h, bed), depth);
        }

        private static float ShrineHill(Vector2 p)
        {
            float d = Vector2.Distance(p, ShrineCenter);
            float hill = ShrineHeight * (1f - Ramp(ShrineRadius, ShrineFalloff, d));
            float rocks = (Mathf.PerlinNoise(p.x * 0.08f + 4f, p.y * 0.08f + 9f) - 0.5f) * 3f;
            return hill + rocks * Mathf.Clamp01(1f - Mathf.Abs(d - (ShrineRadius + ShrineFalloff) * 0.5f) / 18f);
        }

        /// <summary>Distance along and from the torii path, and the path height there.</summary>
        private static void ShrinePathInfo(Vector2 p, out float distance, out float height)
        {
            float total = 0f;
            for (int i = 0; i < ShrinePath.Length - 1; i++) total += Vector2.Distance(ShrinePath[i], ShrinePath[i + 1]);
            distance = float.MaxValue;
            height = 0f;
            float walked = 0f;
            for (int i = 0; i < ShrinePath.Length - 1; i++)
            {
                Vector2 a = ShrinePath[i], b = ShrinePath[i + 1];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = Vector2.Distance(p, a + ab * t);
                if (d < distance)
                {
                    distance = d;
                    height = ShrineHeight * Mathf.Clamp01((walked + ab.magnitude * t) / total);
                }
                walked += ab.magnitude;
            }
        }

        private static float CarveShrinePath(Vector2 p, float h)
        {
            if (Vector2.Distance(p, ShrineCenter) > ShrineFalloff + 12f) return h;
            ShrinePathInfo(p, out float d, out float path);
            if (d > ShrinePathHalf + 7f) return h;
            return Mathf.Lerp(path, h, Ramp(ShrinePathHalf + 0.6f, ShrinePathHalf + 7f, d));
        }

        private static float PondDistance(Vector2 p)
        {
            float dx = (p.x - PondCenter.x) / PondRadii.x, dz = (p.y - PondCenter.y) / PondRadii.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float CarvePond(Vector2 p, float h)
        {
            float d = PondDistance(p);
            if (d > 1.3f) return h;
            return Mathf.Lerp(-1.6f, h, Ramp(0.75f, 1.12f, d));
        }

        private static float CarvePaddies(Vector2 p, float h)
        {
            if (!PaddyArea.Contains(p) || paddies == null) return h;
            // The fields slope very gently towards the sea; each paddy is a level floor 0.4 m below its banks.
            float bank = 1.4f * Ramp(PaddyArea.xMax, PaddyArea.xMin, p.x);
            foreach (var r in paddies)
                if (r.Contains(p)) return PaddyFloor(r);
            return Mathf.Max(h, bank);
        }

        private static float PaddyFloor(Rect r) => 1.4f * Ramp(PaddyArea.xMax, PaddyArea.xMin, r.center.x) - 0.4f;

        private static float CarveCanal(Vector2 p, float h)
        {
            // Irrigation canal from the river along the south edge of the village, into the fields.
            if (p.x < CanalFromX || p.x > CanalToX || Mathf.Abs(p.y - CanalZ) > 3f) return h;
            float k = 1f - Ramp(1f, 2.6f, Mathf.Abs(p.y - CanalZ));
            return Mathf.Lerp(h, Mathf.Min(h, -1.1f), k);
        }

        private static float BridgeFoot(Vector2 p)
        {
            // Small mound where the bridge leaves the beach, flush with the deck.
            float d = Mathf.Max(Mathf.Abs(p.x - (BridgeStartX + 1f)) - 3f, Mathf.Abs(p.y - BridgeZ) - 4f);
            return d > 6f ? float.MinValue : Mathf.Lerp(BridgeDeck - 0.05f, -6f, Ramp(0f, 6f, d));
        }

        /// <summary>Rocky island: steep cliffs from the sea floor to a flat top, a buttress for the zigzag stair on its west face.</summary>
        private static float IslandTerrain(Vector2 p)
        {
            float d = Vector2.Distance(p, IslandCenter);
            if (d > IslandFoot + 30f) return float.MinValue;
            // Ragged outline and crags on the cliffs; the top stays a round plateau for the stage.
            float wobble = (Mathf.PerlinNoise(p.x * 0.035f + 9f, p.y * 0.035f + 3f) - 0.5f) * 16f;
            d = Mathf.Max(d, IslandRadius) + wobble * Ramp(IslandRadius, IslandRadius + 6f, d);
            float k = 1f - Ramp(IslandRadius, IslandFoot, d);
            float cliff = Mathf.Lerp(SeaFloor, IslandTop, Mathf.Pow(k, 0.4f));
            float rocks = (Mathf.PerlinNoise(p.x * 0.11f + 30f, p.y * 0.11f + 12f) - 0.5f) * 11f
                          + (Mathf.PerlinNoise(p.x * 0.3f + 2f, p.y * 0.3f + 5f) - 0.5f) * 3f;
            cliff += rocks * Mathf.Clamp01(1f - Mathf.Abs(d - (IslandRadius + IslandFoot) * 0.5f) / 10f);
            d = Vector2.Distance(p, IslandCenter);
            if (d < IslandRadius) cliff = IslandTop + (Mathf.PerlinNoise(p.x * 0.05f, p.y * 0.05f) - 0.5f) * 0.6f * Ramp(IslandRadius - 8f, IslandRadius - 16f, d);
            // Landing where the bridge arrives and the buttress rising under the flights.
            float lateral = 1f - Ramp(12f, 19f, Mathf.Abs(p.y - IslandStairZ));
            if (p.x > BridgeEndX - 4f && p.x < IslandEdgeX + 0.5f)
            {
                // A ravine cut into the west cliff: its floor stays about 6 m under the flights, so the stair stands
                // out as a stone zigzag with low parapets (not tall retaining walls), between rock on both sides;
                // flat at the landing where the bridge arrives.
                float toe = IslandStairFootX - IslandFlightSpacing * 0.5f;
                float rise = Mathf.Clamp01((p.x - toe) / (IslandEdgeX - toe));
                float floor = Mathf.Max(BridgeDeck - 0.3f, Mathf.Lerp(BridgeDeck - 0.3f, IslandTop, rise) - 6f * Ramp(0f, 0.15f, rise));
                cliff = Mathf.Lerp(Mathf.Max(cliff, SeaFloor), floor, lateral);
            }
            return cliff;
        }

        private static float CarveStairs(Vector2 p, float h)
        {
            foreach (var piece in CastleStair)
                if (piece.Contains(p, 0.5f)) h = Mathf.Min(h, piece.TopAt(p) - 0.25f);
            foreach (var piece in IslandStair)
                if (piece.Contains(p, 0.5f)) h = Mathf.Min(h, piece.TopAt(p) - 0.25f);
            return h;
        }

        /// <summary>The lookout deck at the north-west edge of the shrine, facing Mount Fuji.</summary>
        private static Vector2 LookoutPoint => ShrineCenter + V(-9f, 20f);

        /// <summary>Distance from the line of sight between the shrine lookout and Mount Fuji (infinite behind the lookout).</summary>
        private static float FujiSightDistance(Vector2 p)
        {
            Vector2 dir = (V(FujiPosition.x, FujiPosition.z) - LookoutPoint).normalized, d = p - LookoutPoint;
            if (Vector2.Dot(d, dir) < -2f) return float.MaxValue;
            return Mathf.Abs(d.x * dir.y - d.y * dir.x);
        }

        private static float FujiSightAlong(Vector2 p) => Vector2.Dot(p - LookoutPoint, (V(FujiPosition.x, FujiPosition.z) - LookoutPoint).normalized);

        /// <summary>Inside the cone of view from the lookout to Mount Fuji, where nothing tall may grow.</summary>
        private static bool InFujiSight(Vector2 p)
        {
            Vector2 dir = (V(FujiPosition.x, FujiPosition.z) - LookoutPoint).normalized, d = p - LookoutPoint;
            float along = Vector2.Dot(d, dir);
            return along > -4f && along < 360f && FujiSightDistance(p) < 9f + along * 0.12f;
        }

        /// <summary>Signed distance to the coastline: positive on land, negative at sea.</summary>
        private static float CoastDistance(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Coast.Length - 1; i++) best = Mathf.Min(best, DistanceToSegment(p, Coast[i], Coast[i + 1]));
            return OnLand(p) ? best : -best;
        }

        /// <summary>Point in the land polygon: the coastline closed far to the north.</summary>
        private static bool OnLand(Vector2 p)
        {
            int n = Coast.Length + 2;
            Vector2 Vertex(int i) => i < Coast.Length ? Coast[i] : i == Coast.Length ? V(Coast[Coast.Length - 1].x, 2000f) : V(Coast[0].x, 2000f);
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = Vertex(i), b = Vertex(j);
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        private static float CoastDistanceAt(Vector2 p) => coastDistance[GridIndex(p.y, TerrainOrigin.z), GridIndex(p.x, TerrainOrigin.x)];

        private static float[,] BuildCoastDistance()
        {
            float cell = TerrainSize / (HeightRes - 1);
            var field = new float[HeightRes, HeightRes];
            for (int zi = 0; zi < HeightRes; zi++)
            for (int xi = 0; xi < HeightRes; xi++)
                field[zi, xi] = CoastDistance(new Vector2(TerrainOrigin.x + xi * cell, TerrainOrigin.z + zi * cell));
            return field;
        }

        private static List<Rect> PlanPaddies()
        {
            var result = new List<Rect>();
            const float w = 14.5f, d = 10.5f, bund = 1.3f;
            for (float x = PaddyArea.xMin + 1f; x + w < PaddyArea.xMax; x += w + bund)
            for (float z = PaddyArea.yMin + 1f; z + d < PaddyArea.yMax; z += d + bund)
            {
                var r = new Rect(x, z, w, d);
                var c = r.center;
                if (Overlaps(r, new Rect(VillageRect.xMin - 4f, VillageRect.yMin - 4f, VillageRect.width + 8f, VillageRect.height + 8f))) continue;
                if (RoadDistanceRect(r) < 3.2f) continue;
                if (Mathf.Abs(c.y - CanalZ) < d * 0.5f + 3f) continue;
                if (CoastDistance(c) < 14f) continue;
                if (RiverDistanceApprox(c) < 22f) continue;
                result.Add(r);
            }
            return result;
        }

        private static bool Overlaps(Rect a, Rect b) => a.xMin < b.xMax && a.xMax > b.xMin && a.yMin < b.yMax && a.yMax > b.yMin;

        private static float RoadDistanceRect(Rect r)
        {
            float best = RoadDistance(r.center);
            foreach (var corner in new[] { r.min, r.max, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin) })
                best = Mathf.Min(best, RoadDistance(corner));
            return best;
        }

        private static float RiverDistanceApprox(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < riverPath.Count - 1; i++) best = Mathf.Min(best, DistanceToSegment(p, riverPath[i], riverPath[i + 1]));
            return best;
        }

        private static float[,] BuildRiverDistance()
        {
            int res = HeightRes;
            float cell = TerrainSize / (res - 1);
            var field = new float[res, res];
            for (int zi = 0; zi < res; zi++)
            for (int xi = 0; xi < res; xi++)
                field[zi, xi] = 1e6f;
            const float reach = 70f;
            for (int i = 0; i < riverPath.Count - 1; i++)
            {
                Vector2 a = riverPath[i], b = riverPath[i + 1];
                int x0 = GridIndex(Mathf.Min(a.x, b.x) - reach, TerrainOrigin.x), x1 = GridIndex(Mathf.Max(a.x, b.x) + reach, TerrainOrigin.x);
                int z0 = GridIndex(Mathf.Min(a.y, b.y) - reach, TerrainOrigin.z), z1 = GridIndex(Mathf.Max(a.y, b.y) + reach, TerrainOrigin.z);
                for (int zi = z0; zi <= z1; zi++)
                for (int xi = x0; xi <= x1; xi++)
                {
                    float d = DistanceToSegment(new Vector2(TerrainOrigin.x + xi * cell, TerrainOrigin.z + zi * cell), a, b);
                    if (d < field[zi, xi]) field[zi, xi] = d;
                }
            }
            return field;
        }

        private static int GridIndex(float world, float origin) =>
            Mathf.Clamp(Mathf.RoundToInt((world - origin) / (TerrainSize / (HeightRes - 1))), 0, HeightRes - 1);

        private static float RiverDistanceAt(Vector2 p) =>
            riverDistance[GridIndex(p.y, TerrainOrigin.z), GridIndex(p.x, TerrainOrigin.x)];

        // Layers: 0 grass, 1 path, 2 rock, 3 sand, 4 mud, 5 gravel, 6 forest floor (wooded hills and mountains).
        private static TerrainLayer[] CreateTerrainLayers() => new[]
        {
            Layer("Japan Grass", "Terrain Grass", 6f, new Color(0.86f, 1.1f, 0.74f)),
            Layer("Japan Path", "Terrain Earth", 5f, new Color(1.06f, 0.96f, 0.84f)),
            Layer("Japan Rock", "Terrain Earth", 9f, new Color(0.58f, 0.58f, 0.6f)),
            Layer("Japan Sand", "Terrain Sand", 8f, new Color(1.02f, 0.98f, 0.9f)),
            Layer("Japan Mud", "Terrain Mud", 5f, new Color(1f, 0.95f, 0.88f)),
            Layer("Japan Gravel", "Terrain Sand", 4f, new Color(0.84f, 0.85f, 0.88f)),
            Layer("Japan Forest", "Terrain Grass", 7f, new Color(0.52f, 0.8f, 0.52f)),
        };

        private static TerrainLayer Layer(string name, string texture, float tile, Color tint)
        {
            string path = $"{TerrainFolder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer != null) return layer;
            layer = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedTextureFolder}/{texture}.png"),
                tileSize = new Vector2(tile, tile),
                diffuseRemapMin = Vector4.zero,
                diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f),
            };
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }

        private static void PaintTerrain(TerrainData data)
        {
            var maps = new float[AlphaRes, AlphaRes, 7];
            for (int zi = 0; zi < AlphaRes; zi++)
            for (int xi = 0; xi < AlphaRes; xi++)
            {
                float u = (xi + 0.5f) / AlphaRes, v = (zi + 0.5f) / AlphaRes;
                var p = new Vector2(TerrainOrigin.x + u * TerrainSize, TerrainOrigin.z + v * TerrainSize);
                float h = data.GetInterpolatedHeight(u, v) - TerrainBase;
                float steep = data.GetSteepness(u, v);

                // Japanese mountains are wooded: bare rock only on cliffs and the highest crags.
                float rock = Mathf.Max(Ramp(40f, 52f, steep), Ramp(70f, 95f, h) * Ramp(22f, 32f, steep));
                bool island = Vector2.Distance(p, IslandCenter) < IslandFoot + 6f;
                if (island) rock = Mathf.Max(rock, Ramp(20f, 30f, steep));
                float forest = island ? 0f : Ramp(5f, 16f, h); // plateaus get gravel first, so they stay clear
                float sand = Mathf.Max(1f - Ramp(6f, 15f, CoastDistanceAt(p)), 1f - Ramp(7f, 11f, RiverDistanceAt(p)));
                sand = Mathf.Max(sand, 1f - Ramp(0.95f, 1.2f, PondDistance(p)));
                if (island) sand = 0f;
                float mud = 0f;
                if (PaddyArea.Contains(p))
                {
                    mud = 0.55f;
                    foreach (var r in paddies)
                        if (r.Contains(p)) { mud = 1f; break; }
                }
                mud = Mathf.Max(mud, (1f - Ramp(1.5f, 3f, Mathf.Abs(p.y - CanalZ))) * (p.x > CanalFromX && p.x < CanalToX ? 1f : 0f));
                float gravel = 0f;
                gravel = Mathf.Max(gravel, 1f - Ramp(-1f, 0.5f, CastleDistance(p)));
                gravel = Mathf.Max(gravel, 1f - Ramp(ShrineRadius - 2f, ShrineRadius + 1f, Vector2.Distance(p, ShrineCenter)));
                gravel = Mathf.Max(gravel, 0.85f * (1f - RectRamp(p, TempleCenter, TempleHalf - V(1f, 1f), 1.5f)));
                gravel = Mathf.Max(gravel, island ? 0.7f * (1f - Ramp(IslandRadius - 4f, IslandRadius, Vector2.Distance(p, IslandCenter))) : 0f);
                float path = 1f - Ramp(2.6f, 4.4f, RoadDistance(p));
                path = Mathf.Max(path, 1f - Ramp(8f, 11f, Vector2.Distance(p, V(Spawn.x, Spawn.z))));
                path = Mathf.Max(path, 1f - RectRamp(p, MarketCenter, V(13f, 11f), 3f)); // market square
                path = Mathf.Max(path, 1f - Ramp(9f, 12f, Vector2.Distance(p, VillageCenter)));
                path = Mathf.Max(path, 0.8f * (1f - Ramp(TerraceEnd - 2f, TerraceEnd, CastleDistance(p))) * Ramp(WallRun, WallRun + 1f, CastleDistance(p)));
                ShrinePathInfo(p, out float shrineD, out _);
                path = Mathf.Max(path, 1f - Ramp(ShrinePathHalf, ShrinePathHalf + 1.5f, shrineD));
                path = Mathf.Max(path, 0.7f * (1f - RectRamp(p, HarborCenter + V(0f, 4f), V(30f, 8f), 4f)));
                float earth = 0.45f * Ramp(0.62f, 0.78f, Mathf.PerlinNoise(p.x * 0.03f + 7f, p.y * 0.03f + 13f));

                float rest = 1f - rock;
                float sandW = rest * sand;
                rest -= sandW;
                float mudW = rest * mud;
                rest -= mudW;
                float gravelW = rest * gravel;
                rest -= gravelW;
                float pathW = rest * Mathf.Max(path, earth * (1f - forest));
                rest -= pathW;
                float forestW = rest * forest;
                maps[zi, xi, 0] = rest - forestW;
                maps[zi, xi, 1] = pathW;
                maps[zi, xi, 2] = rock;
                maps[zi, xi, 3] = sandW;
                maps[zi, xi, 4] = mudW;
                maps[zi, xi, 5] = gravelW;
                maps[zi, xi, 6] = forestW;
            }
            data.SetAlphamaps(0, 0, maps);
        }

        // ------------------------------------------------------------------ environment

        private static void SetupEnvironment()
        {
            var sunObject = new GameObject("Directional Light");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.84f);
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sunObject.transform.rotation = Quaternion.Euler(42f, 35f, 0f); // from the south-west: lights the castle front
            sun.GetUniversalAdditionalLightData();
            RenderSettings.sun = sun;

            var skyShader = Shader.Find("Atlas/Mesopotamia/Stylized Sky");
            if (skyShader != null)
            {
                RenderSettings.skybox = LoadOrCreateMaterial("Japan Sky", skyShader, m =>
                {
                    m.SetColor("_ZenithColor", new Color(0.2f, 0.42f, 0.78f));
                    m.SetColor("_MidColor", new Color(0.52f, 0.72f, 0.92f));
                    m.SetColor("_HorizonColor", new Color(0.95f, 0.88f, 0.86f));
                    m.SetColor("_GroundColor", new Color(0.6f, 0.62f, 0.66f));
                    m.SetColor("_SunColor", new Color(1f, 0.93f, 0.82f));
                    m.SetColor("_CloudColor", new Color(1f, 0.97f, 0.96f));
                    m.SetColor("_CloudShadow", new Color(0.76f, 0.74f, 0.84f));
                    m.SetFloat("_CloudCoverage", 0.36f);
                });
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.64f, 0.72f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.6f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.3f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.8f, 0.84f, 0.92f);
            RenderSettings.fogStartDistance = 220f;
            RenderSettings.fogEndDistance = 3400f; // far: Mount Fuji, 1.7 km away, still shows through the haze
            DynamicGI.UpdateEnvironment();

            var visual = new GameObject("Japão - Visual");
            var volumeObject = new GameObject("Pós-processamento");
            volumeObject.transform.SetParent(visual.transform, false);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = CreateVolumeProfile();
        }

        private static VolumeProfile CreateVolumeProfile()
        {
            string path = Root + "/Japan Post Processing.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.65f);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0.3f);
            color.contrast.Override(10f);
            color.saturation.Override(10f);
            var smh = profile.Add<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.94f, 0.96f, 1.1f, 0f)); // cool shadows, warm light: a woodblock-print feel
            smh.highlights.Override(new Vector4(1.04f, 1f, 0.96f, 0f));
            profile.Add<Vignette>().intensity.Override(0.2f);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Material WaterMaterial(string name, Action<Material> setup)
        {
            var shader = Shader.Find("Atlas/Mesopotamia/River Water");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            return LoadOrCreateMaterial(name, shader, setup);
        }

        private static void BuildWater(Transform parent)
        {
            var group = Group("Mar, Rio e Lagos", parent);
            var seaMaterial = WaterMaterial("Japan Sea", m =>
            {
                m.SetColor("_ShallowColor", new Color(0.28f, 0.68f, 0.7f, 0.35f));
                m.SetColor("_DeepColor", new Color(0.05f, 0.22f, 0.4f, 0.95f));
                m.SetFloat("_SiltAmount", 0f);
                m.SetFloat("_DepthMaxDistance", 6f);
                m.SetFloat("_FlowSpeed", 0.12f);
                m.SetFloat("_WaveScale", 0.25f);
                m.SetFloat("_WaveStrength", 0.85f);
                m.SetFloat("_WaveHeight", 0.06f);
                m.SetFloat("_FoamDistance", 1.3f);
                m.SetFloat("_FoamStreaks", 0.06f);
                m.SetColor("_BaseColor", new Color(0.1f, 0.35f, 0.55f));
            });
            var riverMaterial = WaterMaterial("Japan River", m =>
            {
                m.SetColor("_ShallowColor", new Color(0.36f, 0.62f, 0.56f, 0.35f));
                m.SetColor("_DeepColor", new Color(0.07f, 0.3f, 0.34f, 0.93f));
                m.SetFloat("_SiltAmount", 0.08f);
                m.SetFloat("_FlowSpeed", 0.6f);
                m.SetColor("_BaseColor", new Color(0.15f, 0.4f, 0.45f));
            });
            var stillMaterial = WaterMaterial("Japan Still Water", m =>
            {
                m.SetColor("_ShallowColor", new Color(0.3f, 0.5f, 0.42f, 0.4f));
                m.SetColor("_DeepColor", new Color(0.08f, 0.22f, 0.2f, 0.95f));
                m.SetFloat("_SiltAmount", 0.15f);
                m.SetFloat("_FlowSpeed", 0.03f);
                m.SetFloat("_WaveStrength", 0.25f);
                m.SetFloat("_WaveHeight", 0.01f);
                m.SetFloat("_FoamStreaks", 0f);
                m.SetFloat("_ReflectionStrength", 0.85f);
                m.SetColor("_BaseColor", new Color(0.12f, 0.3f, 0.28f));
            });
            var paddyMaterial = WaterMaterial("Japan Paddy Water", m =>
            {
                m.SetColor("_ShallowColor", new Color(0.55f, 0.6f, 0.5f, 0.25f));
                m.SetColor("_DeepColor", new Color(0.32f, 0.36f, 0.26f, 0.7f));
                m.SetFloat("_SiltAmount", 0.35f);
                m.SetFloat("_DepthMaxDistance", 0.6f);
                m.SetFloat("_FlowSpeed", 0.01f);
                m.SetFloat("_WaveStrength", 0.15f);
                m.SetFloat("_WaveHeight", 0f);
                m.SetFloat("_FoamDistance", 0.15f);
                m.SetFloat("_FoamStreaks", 0f);
                m.SetFloat("_ReflectionStrength", 0.9f);
                m.SetColor("_BaseColor", new Color(0.35f, 0.4f, 0.32f));
            });

            var sea = new MeshBuilder();
            // One sheet under the whole map (the land stays above it) out to the horizon on the south.
            for (float x = -1620f; x < 1620f; x += 60f)
            for (float z = -1600f; z < 1200f; z += 70f)
                sea.Face(0, new Vector3(x + 30f, -1f, z + 35f), new Vector3(x, 0f, z), new Vector3(x + 60f, 0f, z),
                    new Vector3(x + 60f, 0f, z + 70f), new Vector3(x, 0f, z + 70f));
            WaterObject(sea, "Mar", "JapanSea", group, new Vector3(0f, SeaLevel, 0f), seaMaterial);

            var river = new GameObject("Rio");
            river.transform.SetParent(group, false);
            river.transform.position = new Vector3(0f, SeaLevel + 0.15f, 0f);
            river.AddComponent<MeshFilter>().sharedMesh = SaveMesh(RibbonMesh(riverPath, 9f, true), "JapanRiver");
            var riverRenderer = river.AddComponent<MeshRenderer>();
            riverRenderer.sharedMaterial = riverMaterial;
            riverRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // Moat: ring of quads around the castle hill, open at the causeway.
            var moat = new MeshBuilder();
            const int segments = 160;
            for (int i = 0; i < segments; i++)
            {
                Vector2 a0 = MoatPoint(i, segments, MoatInner - 1.5f), a1 = MoatPoint(i + 1, segments, MoatInner - 1.5f);
                Vector2 b0 = MoatPoint(i, segments, MoatOuter + 1.5f), b1 = MoatPoint(i + 1, segments, MoatOuter + 1.5f);
                Vector2 mid = (a0 + a1 + b0 + b1) * 0.25f;
                if (mid.y < CastleCenter.y && Mathf.Abs(mid.x - CastleCenter.x) < CausewayHalf + 0.5f) continue;
                moat.Face(0, new Vector3(mid.x, -1f, mid.y), new Vector3(a0.x, 0f, a0.y), new Vector3(a1.x, 0f, a1.y), new Vector3(b1.x, 0f, b1.y), new Vector3(b0.x, 0f, b0.y));
            }
            WaterObject(moat, "Fosso do Castelo", "CastleMoat", group, new Vector3(0f, GroundY + MoatWater, 0f), stillMaterial);

            var pond = new MeshBuilder();
            var rim = new Vector3[40];
            for (int i = 0; i < rim.Length; i++)
            {
                float a = i * Mathf.PI * 2f / rim.Length;
                rim[i] = new Vector3(PondCenter.x + Mathf.Cos(a) * PondRadii.x * 1.02f, 0f, PondCenter.y + Mathf.Sin(a) * PondRadii.y * 1.02f);
            }
            pond.Face(0, new Vector3(PondCenter.x, -1f, PondCenter.y), rim);
            WaterObject(pond, "Lago da Casa de Chá", "TeaPond", group, new Vector3(0f, GroundY - 0.3f, 0f), stillMaterial);

            var canal = new List<Vector2> { V(CanalToX + 4f, CanalZ), V(CanalFromX, CanalZ) };
            var canalObject = new GameObject("Canal de Irrigação");
            canalObject.transform.SetParent(group, false);
            canalObject.transform.position = new Vector3(0f, GroundY - 0.55f, 0f);
            canalObject.AddComponent<MeshFilter>().sharedMesh = SaveMesh(RibbonMesh(Densify(canal.ToArray(), 4f), 1.5f, false), "IrrigationCanal");
            canalObject.AddComponent<MeshRenderer>().sharedMaterial = paddyMaterial; // shallow and muddy, like the fields

            var paddyWater = new MeshBuilder();
            foreach (var r in paddies)
            {
                float y = PaddyFloor(r) + 0.18f;
                paddyWater.Face(0, new Vector3(r.center.x, y - 1f, r.center.y), new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y, r.yMin),
                    new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMin, y, r.yMax));
            }
            WaterObject(paddyWater, "Água dos Arrozais", "PaddyWater", group, new Vector3(0f, GroundY, 0f), paddyMaterial);
        }

        private static Vector2 MoatPoint(int i, int segments, float distance)
        {
            // Walk the rounded rectangle offset by `distance`, parameterised by angle around the centre.
            float a = i * Mathf.PI * 2f / segments;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float lo = 0f, hi = 400f;
            for (int k = 0; k < 30; k++)
            {
                float mid = (lo + hi) * 0.5f;
                if (CastleDistance(CastleCenter + dir * mid) < distance) lo = mid; else hi = mid;
            }
            return CastleCenter + dir * lo;
        }

        private static void WaterObject(MeshBuilder b, string name, string meshName, Transform parent, Vector3 position, Material material)
        {
            var go = Emit(b, name, meshName, parent, position, Quaternion.identity, false);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { material };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Flat ribbon along a path, UVs in metres (u along the flow). Stops at the coast when <paramref name="toSea"/>.</summary>
        private static Mesh RibbonMesh(List<Vector2> path, float half, bool toSea)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            float along = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 p = path[i];
                if (i > 0) along += Vector2.Distance(path[i - 1], p);
                Vector2 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                var normal = new Vector2(-tangent.y, tangent.x);
                Vector2 left = p + normal * half, right = p - normal * half;
                vertices.Add(new Vector3(left.x, 0f, left.y));
                vertices.Add(new Vector3(right.x, 0f, right.y));
                uvs.Add(new Vector2(along, half));
                uvs.Add(new Vector2(along, -half));
                if (toSea && CoastDistance(p) < -8f) break;
            }
            var triangles = new List<int>();
            for (int i = 0; i < vertices.Count / 2 - 1; i++)
            {
                int a = i * 2;
                triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
            var mesh = new Mesh { name = "Ribbon" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0f)
            {
                for (int i = 0; i < triangles.Count; i += 3) (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static void BuildMapLimits(Transform parent)
        {
            var group = Group("Limites do Mapa", parent);
            // Along the coastline, 3 m out to sea, leaving the harbour piers and the island bridge open.
            float harborX0 = PierX[0] - 6f, harborX1 = PierX[PierX.Length - 1] + 6f, headZ = PierStartZ - PierLength - 1f;
            for (int i = 0; i < Coast.Length - 1; i++)
            {
                Vector2 a = Coast[i], c = Coast[i + 1], d = (c - a).normalized, sea = new Vector2(d.y, -d.x);
                int pieces = Mathf.CeilToInt(Vector2.Distance(a, c) / 16f);
                float step = Vector2.Distance(a, c) / pieces;
                for (int k = 0; k < pieces; k++)
                {
                    Vector2 q = a + d * ((k + 0.5f) * step) + sea * 3f;
                    if (Mathf.Abs(q.x) > MapHalf || Mathf.Abs(q.y) > MapHalf) continue;
                    if (q.x > harborX0 && q.x < harborX1 && q.y > headZ) continue;          // harbour
                    if (q.x < BridgeStartX + 8f && q.x > 40f && Mathf.Abs(q.y - BridgeZ) < 6f) continue; // bridge
                    Barrier(group, new Vector3(q.x, SeaLevel + 15f, q.y), new Vector3(2f, 40f, step + 1.5f), Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)));
                }
            }
            // Harbour: the water between the piers is fenced at the pier heads and on both sides.
            float shoreZ = HarborCenter.y - 6f;
            Barrier(group, new Vector3((harborX0 + harborX1) * 0.5f, SeaLevel + 15f, headZ), new Vector3(harborX1 - harborX0, 40f, 2f));
            Barrier(group, new Vector3(harborX0, SeaLevel + 15f, (headZ + shoreZ) * 0.5f), new Vector3(2f, 40f, shoreZ - headZ));
            Barrier(group, new Vector3(harborX1, SeaLevel + 15f, (headZ + shoreZ) * 0.5f), new Vector3(2f, 40f, shoreZ - headZ));
            // The gap left for the bridge: walls on both sides of the deck, from the beach to the island landing.
            float bridgeMid = (BridgeStartX + BridgeEndX) * 0.5f, bridgeLength = BridgeEndX - BridgeStartX + 4f;
            Barrier(group, new Vector3(bridgeMid + 1f, SeaLevel + 15f, BridgeZ + 2.6f), new Vector3(bridgeLength, 40f, 1f));
            Barrier(group, new Vector3(bridgeMid + 1f, SeaLevel + 15f, BridgeZ - 2.6f), new Vector3(bridgeLength, 40f, 1f));
            // Island: a ring at the edge of the top and around the landing, except where the stair arrives.
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI * 2f / 32f;
                var p = IslandCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (IslandRadius + 1.5f);
                if (p.x < IslandCenter.x && Mathf.Abs(p.y - IslandStairZ) < 14f) continue; // the stair arrives here
                Barrier(group, new Vector3(p.x, GroundY + IslandTop + 2f, p.y), new Vector3(5f, 6f, 5f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }
            var landing = IslandStair[0];
            Barrier(group, new Vector3((landing.min.x + landing.max.x) * 0.5f, GroundY + BridgeDeck + 2f, landing.min.y - 0.6f), new Vector3(landing.max.x - landing.min.x + 2f, 5f, 1f));
            // Head of the stair ravine on the plateau edge, on both sides of the top landing.
            var topLanding = IslandStair[IslandStair.Length - 1];
            float ravineX = IslandEdgeX + 1.6f, ravineY = GroundY + IslandTop + 2.5f;
            Barrier(group, new Vector3(ravineX, ravineY, (topLanding.max.y + 0.3f + IslandStairZ + 20f) * 0.5f), new Vector3(1f, 6f, IslandStairZ + 20f - topLanding.max.y - 0.3f));
            Barrier(group, new Vector3(ravineX, ravineY, (topLanding.min.y - 0.3f + IslandStairZ - 20f) * 0.5f), new Vector3(1f, 6f, topLanding.min.y - 0.3f - (IslandStairZ - 20f)));
            Barrier(group, new Vector3(-MapHalf - 1f, 50f, 0f), new Vector3(2f, 300f, MapHalf * 2f + 4f));
            Barrier(group, new Vector3(MapHalf + 1f, 50f, 0f), new Vector3(2f, 300f, MapHalf * 2f + 4f));
            Barrier(group, new Vector3(0f, 50f, -MapHalf - 1f), new Vector3(MapHalf * 2f + 4f, 300f, 2f));
            Barrier(group, new Vector3(0f, 50f, MapHalf + 1f), new Vector3(MapHalf * 2f + 4f, 300f, 2f));
        }

        private static void Barrier(Transform parent, Vector3 center, Vector3 size) => Barrier(parent, center, size, Quaternion.identity);

        private static void Barrier(Transform parent, Vector3 center, Vector3 size, Quaternion rotation)
        {
            var go = new GameObject("Barreira");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, rotation);
            go.AddComponent<BoxCollider>().size = size;
        }

        // ------------------------------------------------------------------ stairs (shared with the castle and the island)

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

        // ------------------------------------------------------------------ player, systems, data assets

        private static void SetupPlayerAndSystems(LevelDefinition level)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetPositionAndRotation(new Vector3(-0.68f, -0.1f, -0.21f), Quaternion.Euler(0.351f, 112.081f, 0.533f));
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 3000f; // Mount Fuji stands about 1.7 km away
            cameraObject.AddComponent<AudioListener>();
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.requiresDepthTexture = true; // the water shader fades by depth
            var intro = cameraObject.AddComponent<Animator>();
            intro.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CameraIntroPath);
            var cameraController = cameraObject.AddComponent<ThirdPersonCameraController>();
            cameraController.collisionMask = 55; // everything but the Player layer
            cameraController.enabled = false;    // the intro clip enables it (EnableControl event)

            new GameObject("Dialogue Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var view = DialogueSceneSetup.CreateView();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath));
            player.transform.SetPositionAndRotation(Spawn, Quaternion.identity);
            cameraController.target = player.transform;
            var playerController = player.GetComponent<PlayerController>();
            var interactor = player.GetComponent<PlayerDialogueInteractor>();
            SetReference(playerController, "cameraReference", cameraObject.transform);
            SetReference(interactor, "view", view);
            SetReference(interactor, "explorationCamera", cameraController);

            var navigator = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NavigatorPrefabPath));
            navigator.transform.position = new Vector3(1.5f, 0.91f, 1.4f);
            var follower = navigator.GetComponentInChildren<NavigatorFollower>(true);
            if (follower != null) SetReference(follower, "target", player.transform);

            var sessionObject = new GameObject("Level Session");
            var session = sessionObject.AddComponent<LevelSession>();
            SetReference(session, "definition", level);
            var pause = sessionObject.AddComponent<PauseMenuController>();
            pause.player = playerController;
            pause.cameraController = cameraController;
            pause.dialogueInteractor = interactor;
        }

        private static Dictionary<string, PointOfInterestData> CreatePois()
        {
            var result = new Dictionary<string, PointOfInterestData>();
            foreach (var poi in JapanContent.Pois)
            {
                result[poi.id] = LoadOrCreate<PointOfInterestData>($"{PoiFolder}/{poi.id}.asset", data =>
                {
                    data.id = poi.id;
                    data.displayName = poi.displayName;
                    data.facts = poi.facts;
                    data.fallbackText = poi.fallback;
                    data.onlyOnce = true;
                });
            }
            return result;
        }

        private static void FillLevel(LevelDefinition level)
        {
            level.levelId = "japan";
            level.displayName = "Japão Feudal: Período Edo";
            level.baseContext = JapanContent.BaseContext; // the Navigator persona lives only in Atlas.Core.NavigatorPersona
            level.levelSelectScene = "SampleScene";
        }

        private static T LoadOrCreate<T>(string path, Action<T> fill) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == ScenePath)) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>Points the "Japão" hotspot of the planet menu (SampleScene) at this level instead of POIScene.</summary>
        [MenuItem("Atlas/Japan/Link Region Menu To Japan Scene")]
        public static void LinkRegionMenu()
        {
            const string menuScene = "Assets/Scenes/SampleScene.unity";
            var opened = EditorSceneManager.OpenScene(menuScene, OpenSceneMode.Single);
            int changed = 0;
            foreach (var hotspot in Object.FindObjectsByType<RegionHotspot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!hotspot.regionName.StartsWith("Jap")) continue;
                var so = new SerializedObject(hotspot);
                so.FindProperty("sceneToLoad").stringValue = "Japan";
                so.ApplyModifiedPropertiesWithoutUndo();
                changed++;
            }
            if (changed > 0) EditorSceneManager.SaveScene(opened);
            Debug.Log($"[Japan] {changed} region hotspot(s) in {menuScene} now load the Japan scene.");
        }

        // ------------------------------------------------------------------ materials and meshes

        private static Material[] CreatePalette()
        {
            var result = new Material[JSlot.Count];
            result[JSlot.Plaster] = Lit("White Plaster", new Color(0.94f, 0.93f, 0.89f), 0.08f);
            result[JSlot.DarkWood] = Lit("Dark Wood", new Color(0.2f, 0.15f, 0.12f), 0.15f);
            result[JSlot.Wood] = Lit("Cedar Wood", new Color(0.55f, 0.4f, 0.27f), 0.12f);
            result[JSlot.Vermilion] = Lit("Vermilion", new Color(0.86f, 0.24f, 0.13f), 0.25f);
            result[JSlot.Tile] = Lit("Roof Tile", new Color(0.19f, 0.21f, 0.26f), 0.2f);
            result[JSlot.Thatch] = Lit("Thatch", new Color(0.66f, 0.55f, 0.36f), 0.02f);
            result[JSlot.Stone] = Lit("Granite", new Color(0.62f, 0.61f, 0.58f), 0.1f);
            result[JSlot.StoneDark] = Lit("Castle Stone", new Color(0.42f, 0.41f, 0.39f), 0.08f);
            result[JSlot.Paper] = Lit("Shoji Paper", new Color(0.96f, 0.93f, 0.84f), 0.05f);
            // Low metallic on purpose: the scene has no baked reflections, so fully metallic surfaces look black.
            result[JSlot.Gold] = Lit("Gold Leaf", new Color(0.95f, 0.74f, 0.28f), 0.6f, 0.45f);
            result[JSlot.Bronze] = Lit("Old Bronze", new Color(0.36f, 0.42f, 0.36f), 0.35f, 0.3f);
            result[JSlot.Black] = Lit("Black Lacquer", new Color(0.08f, 0.07f, 0.07f), 0.45f);
            result[JSlot.Gravel] = Lit("Raked Gravel", new Color(0.86f, 0.85f, 0.81f), 0.05f);
            result[JSlot.ClothRed] = Lit("Cloth Red", new Color(0.72f, 0.14f, 0.12f), 0.1f);
            result[JSlot.ClothIndigo] = Lit("Cloth Indigo", new Color(0.13f, 0.2f, 0.38f), 0.1f);
            result[JSlot.ClothWhite] = Lit("Cloth White", new Color(0.94f, 0.93f, 0.9f), 0.1f);
            result[JSlot.ClothBrown] = Lit("Cloth Brown", new Color(0.42f, 0.3f, 0.2f), 0.1f);
            result[JSlot.Bamboo] = Lit("Bamboo", new Color(0.62f, 0.66f, 0.36f), 0.25f);
            result[JSlot.Moss] = Lit("Moss", new Color(0.3f, 0.45f, 0.24f), 0.05f);
            result[JSlot.Clay] = Lit("Clay Wall", new Color(0.76f, 0.62f, 0.43f), 0.05f);
            result[JSlot.Straw] = Lit("Straw Rope", new Color(0.86f, 0.78f, 0.56f), 0.05f);
            result[JSlot.Copper] = Lit("Copper Roof", new Color(0.36f, 0.6f, 0.52f), 0.3f, 0.2f);
            result[JSlot.Lantern] = Lit("Lantern Paper", new Color(1f, 0.93f, 0.78f), 0.1f);
            result[JSlot.Water] = Lit("Basin Water", new Color(0.16f, 0.3f, 0.3f), 0.9f);
            result[JSlot.ClothPlain] = Lit("Cloth Plain", new Color(0.66f, 0.62f, 0.55f), 0.05f); // undyed linen: nobody who wears it speaks
            result[JSlot.ClothOchre] = Lit("Cloth Ochre", new Color(0.8f, 0.58f, 0.18f), 0.1f);    // the Viajante
            result[JSlot.ClothTeal] = Lit("Cloth Teal", new Color(0.1f, 0.5f, 0.5f), 0.1f);        // the Náufrago
            result[JSlot.ClothStorm] = Lit("Cloth Storm", new Color(0.36f, 0.4f, 0.7f), 0.1f);     // Susanoo after the duel
            return result;
        }

        private static Material Lit(string name, Color color, float smoothness, float metallic = 0f) =>
            LoadOrCreateMaterial(name, Shader.Find("Universal Render Pipeline/Lit"), m =>
            {
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
            });

        private static Material CreateVegetationMaterial()
        {
            var shader = Shader.Find("Atlas/Mesopotamia/Vertex Color Lit (Wind)");
            if (shader == null)
            {
                Debug.LogWarning("[Japan] Vegetation shader not found; trees use URP Lit and lose their vertex colors.");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            return LoadOrCreateMaterial("Vegetation", shader, m =>
            {
                m.SetFloat("_WindStrength", 0.15f);
                m.SetFloat("_WindSpeed", 1.1f);
                m.SetFloat("_Translucency", 0.3f);
            });
        }

        private static Material LoadOrCreateMaterial(string name, Shader shader, Action<Material> setup)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                // Dragging one material onto another in the Project window turns it into a variant of that one
                // (this happened to the sea and the river, which then rendered with the vegetation shader): undo it.
                if (material.parent == null && material.shader == shader) return material;
                Debug.LogWarning($"[Japan] Material {path} had another shader or a parent material; restoring it.");
                material.parent = null;
                material.shader = shader;
                setup(material);
                EditorUtility.SetDirty(material);
                return material;
            }
            material = new Material(shader) { enableInstancing = true };
            setup(material);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject Emit(MeshBuilder b, string objectName, string meshName, Transform parent, Vector3 position, Quaternion rotation, bool collider = true)
        {
            var mesh = SaveMesh(b.ToMesh(meshName, out int[] slots), meshName);
            var go = MeshObject(objectName, parent, mesh, slots, position, rotation);
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static GameObject MeshObject(string name, Transform parent, Mesh mesh, int[] slots, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[Mathf.Max(1, slots.Length)];
            for (int i = 0; i < slots.Length; i++) materials[i] = palette[slots[i]];
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        /// <summary>Single-recipe mesh at the origin, emitted once and placed by the caller.</summary>
        private static GameObject Place(Action<MeshBuilder> recipe, string objectName, string meshName, Transform parent, Vector3 position, float yaw, bool collider = true)
        {
            var b = new MeshBuilder();
            recipe(b);
            return Emit(b, objectName, meshName, parent, position, Quaternion.Euler(0f, yaw, 0f), collider);
        }

        private static Mesh VegetationMesh(string kind, int seed, Action<MeshBuilder, int> recipe)
        {
            var b = new MeshBuilder();
            recipe(b, seed);
            return SaveMesh(b.ToMesh(kind + seed, out _), kind + seed);
        }

        private static GameObject Plant(Mesh mesh, string name, Transform parent, Vector3 position, float yaw, float scale, float trunkRadius, float trunkHeight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = vegetationMaterial;
            if (trunkRadius > 0f)
            {
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = trunkRadius;
                capsule.height = trunkHeight;
                capsule.center = new Vector3(0f, trunkHeight * 0.5f, 0f);
            }
            return go;
        }

        private static void AddProp(MeshBuilder b, Vector2 p, float yaw, Action<MeshBuilder> recipe)
        {
            b.Push(Ground(p), Quaternion.Euler(0f, yaw, 0f));
            recipe(b);
            b.Pop();
        }

        /// <summary>Saves the mesh as an asset, overwriting an existing one in place so its GUID stays the same.</summary>
        private static Mesh SaveMesh(Mesh mesh, string name)
        {
            string unique = name;
            for (int i = 2; meshNames.Contains(unique); i++) unique = name + "_" + i;
            meshNames.Add(unique);
            mesh.name = unique;
            string path = $"{MeshFolder}/{unique}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            existing.Clear();
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = unique;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        private static void RemoveStaleMeshes()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!meshNames.Contains(System.IO.Path.GetFileNameWithoutExtension(path))) AssetDatabase.DeleteAsset(path);
            }
        }

        // ------------------------------------------------------------------ helpers

        private static Vector2 V(float x, float z) => new Vector2(x, z);

        private static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static float GroundAt(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;

        private static Vector3 Ground(Vector2 p) => new Vector3(p.x, GroundAt(p), p.y);

        private static float MinGround(Vector2 p, float radius)
        {
            float min = GroundAt(p);
            min = Mathf.Min(min, GroundAt(p + V(radius, radius)));
            min = Mathf.Min(min, GroundAt(p + V(-radius, radius)));
            min = Mathf.Min(min, GroundAt(p + V(radius, -radius)));
            return Mathf.Min(min, GroundAt(p + V(-radius, -radius)));
        }

        /// <summary>Yaw (degrees) that turns local +Z towards <paramref name="target"/>.</summary>
        private static float YawTo(Vector2 from, Vector2 target)
        {
            Vector2 d = target - from;
            return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        }

        private static bool TooClose(List<Vector2> placed, Vector2 p, float spacing)
        {
            foreach (var q in placed)
                if ((q - p).sqrMagnitude < spacing * spacing) return true;
            return false;
        }

        private static float RoadDistance(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (var road in Roads)
                for (int i = 0; i < road.Length - 1; i++)
                    best = Mathf.Min(best, DistanceToSegment(p, road[i], road[i + 1]));
            return best;
        }

        /// <summary>0 inside the rectangle, rising to 1 at <paramref name="falloff"/> meters outside it.</summary>
        private static float RectRamp(Vector2 p, Vector2 center, Vector2 halfSize, float falloff)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - center.x) - halfSize.x);
            float dz = Mathf.Max(0f, Mathf.Abs(p.y - center.y) - halfSize.y);
            return Ramp(0f, falloff, Mathf.Sqrt(dx * dx + dz * dz));
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Smoothstep from 0 at <paramref name="a"/> to 1 at <paramref name="b"/>; works with a &gt; b too.</summary>
        private static float Ramp(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static List<Vector2> Densify(Vector2[] points, float step)
        {
            var result = new List<Vector2>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 p0 = points[Mathf.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(i + 2, points.Length - 1)];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / step));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    result.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            result.Add(points[points.Length - 1]);
            return result;
        }

        private static void SetReference(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            var prop = serialized.FindProperty(property);
            if (prop == null)
            {
                Debug.LogWarning($"[Japan] '{property}' not found on {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        private static void Progress(string step, float value)
        {
            if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("Building Japan scene", step, value);
        }
    }
}
