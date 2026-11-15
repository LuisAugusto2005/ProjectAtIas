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
using A = Atlas.EditorTools.Greece.GreeceArchitecture;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// Generates the Ancient Greece blockout level: Athens to the north, Sparta to the south, olive groves in between,
    /// the Aegean to the east and mountains around. Menu: Atlas > Greece > Build Greece Scene.
    /// Batch: -executeMethod Atlas.EditorTools.Greece.GreeceSceneBuilder.BuildBatch
    /// The scene, terrain and meshes are regenerated on every build. Materials, terrain layers, POIs, dialogues and the
    /// LevelDefinition are created only when missing, so Inspector edits to them survive a rebuild.
    /// </summary>
    public static class GreeceSceneBuilder
    {
        public const string ScenePath = "Assets/_Atlas/CulturalScenes/Greece.unity";
        private const string Root = "Assets/_Atlas/Environment/Greece";
        private const string MeshFolder = Root + "/Meshes";
        private const string MaterialFolder = Root + "/Materials";
        private const string TerrainFolder = Root + "/Terrain";
        private const string PoiFolder = Root + "/POI";
        private const string DialogueFolder = Root + "/Dialogue";
        private const string LevelPath = "Assets/_Atlas/Levels/Greece.asset";
        private const string PlayerPrefabPath = "Assets/_Atlas/Prefabs/Player.prefab";
        private const string NavigatorPrefabPath = "Assets/_Atlas/Prefabs/Navig.prefab";
        private const string CameraIntroPath = "Assets/_Atlas/Models/Camera/CameraIntro.controller";
        private const string CharacterModelPath = "Assets/_Atlas/Models/Player/Placeholder/_CharacterCubeGuy.fbx";
        private const string IdleControllerPath = "Assets/_Atlas/Dialogue/GuideIdle.controller";
        private const string TerrainMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat";
        private const string TextureFolder = "Assets/_Atlas/Environment/Mesopotamia/Textures";

        // The camera intro clip (Models/Camera/Intro.anim) keys absolute positions around the Mesopotamia spawn,
        // so the player starts at the same point and the world is built around it.
        private const float GroundY = -1.02f;
        private static readonly Vector3 Spawn = new Vector3(0.49192f, GroundY, -1.259f);
        private const float SeaLevel = GroundY - 1.2f;

        // Terrain: 800 x 800 m, plains 20 m above the terrain bottom so the sea and the river can be carved.
        private const float TerrainSize = 800f, TerrainHeight = 160f, TerrainBase = 20f;
        private const int HeightRes = 1025, AlphaRes = 512;
        private static readonly Vector3 TerrainOrigin = new Vector3(-400f, GroundY - TerrainBase, -400f);

        // Athens
        private static readonly Vector2 AthensCenter = new Vector2(-10f, 158f), AthensRadii = new Vector2(140f, 135f);
        private static readonly Vector2 AcroCenter = new Vector2(0f, 175f), AcroRadii = new Vector2(48f, 30f);
        private const float AcroHeight = 20f, AcroFalloff = 1.6f;
        // Monumental stair up the west side (4 flights of 25 steps), ending at the gateway (Propylaea).
        private const float AcroStairStartX = -106f, AcroStairEndX = -48f, AcroStairHalfWidth = 4.5f;
        // Low on the south slope, so carving the seating never reaches the plateau (it used to undercut the Parthenon).
        private static readonly Vector2 TheaterCenter = new Vector2(20f, 106f);
        private const float OrchestraRadius = 9.5f, RowStart = 11f, RowDepth = 0.9f, RowRise = 0.4f, ArcStart = -12f, ArcEnd = 192f;
        private const int Rows = 23;
        private static readonly Vector2 AgoraCenter = new Vector2(-55f, 240f), AgoraSize = new Vector2(52f, 36f);
        private static readonly Vector2 PnyxCenter = new Vector2(-115f, 125f);
        private const float PnyxRadius = 16f, PnyxFalloff = 34f, PnyxHeight = 3.5f;
        private const float WallHeight = 5f, GateHalfWidth = 6f;

        // Sparta
        private static readonly Vector2 SpartaAcroCenter = new Vector2(-90f, -250f);
        private const float SpartaAcroRadius = 15f, SpartaAcroFalloff = 36f, SpartaAcroHeight = 7f;
        private static readonly Vector2 AgogeCenter = new Vector2(-50f, -185f), AgogeSize = new Vector2(64f, 32f);
        private static readonly Vector2 MessHallCenter = new Vector2(18f, -168f);
        private static readonly Vector2 ArtemisCenter = new Vector2(33f, -202f);
        private static readonly (string name, Vector2 center)[] Villages =
        {
            ("Mesoa", new Vector2(-40f, -90f)), ("Limnai", new Vector2(40f, -120f)),
            ("Pitane", new Vector2(-115f, -150f)), ("Cinosura", new Vector2(15f, -240f)),
        };

        // Boss arena: ruined temple platform on a flat-topped mountain west of the crossroads, reached by a zigzag
        // stair built on a buttress of its east face (5 flights of 30 steps, 6 m each).
        private static readonly Vector2 ArenaCenter = new Vector2(-262f, -30f), ArenaRadii = new Vector2(38f, 25f);
        private const float ArenaHeight = 36f, ArenaFalloff = 1.6f, ArenaFlightSpacing = 7.2f, ArenaStairRun = ArenaFlights * ArenaFlightSpacing;
        private const int ArenaFlights = 6, ArenaStepsPerFlight = 30; // 6 flights x 30 steps x 0.2 m = ArenaHeight
        private const float ArenaStepRise = 0.2f, ArenaStepTread = 0.42f, ArenaStairHalfWidth = 1.8f, ArenaLandingDepth = 4f;
        private static readonly Vector2 ArenaPlatformSize = new Vector2(52f, 26f);
        private static float ArenaEdgeX => ArenaCenter.x + ArenaRadii.x;
        // Centre of the first flight. The buttress rises from half a flight spacing east of it (0 m) to the plateau edge.
        private static float ArenaStairFootX => ArenaEdgeX + ArenaStairRun;
        private static float ArenaFlightX(int k) => ArenaStairFootX - k * ArenaFlightSpacing;

        private static readonly Vector2[] RiverControl =
        {
            new Vector2(62f, -410f), new Vector2(66f, -330f), new Vector2(58f, -262f), new Vector2(70f, -200f),
            new Vector2(68f, -140f), new Vector2(76f, -92f), new Vector2(100f, -58f), new Vector2(150f, -44f),
            new Vector2(200f, -38f), new Vector2(260f, -32f), new Vector2(330f, -28f),
        };

        private static readonly Vector2[][] Roads =
        {
            // Athens: spawn -> south gate -> junction; theater; west to the stair, the Pnyx and the agora; east to the Piraeus.
            new[] { V(0.5f, 4f), V(0.5f, 31f), V(2f, 60f), V(-6f, 80f), V(4f, 96f) },
            new[] { V(-6f, 80f), V(-40f, 120f), V(-92f, 150f), V(-114f, 166f), V(-112f, 175f) },
            new[] { V(-112f, 175f), V(-110f, 200f), V(-90f, 222f), V(-70f, 236f) },
            new[] { V(-40f, 120f), V(-96f, 126f) },
            new[] { V(2f, 60f), V(45f, 78f), V(92f, 128f), V(125f, 150f), V(215f, 118f) },
            // Crossroads -> boss arena stair (west).
            new[] { V(-5f, 0f), V(-60f, -10f), V(-120f, -22f), V(-150f, -34f), V(-171f, -38.3f) },
            // Sparta: spawn -> villages, training ground, mess hall, sanctuary and acropolis.
            new[] { V(0.5f, -6f), V(0f, -55f), V(-5f, -100f), V(-15f, -140f), V(-30f, -162f), V(-45f, -170f) },
            new[] { V(-5f, -100f), V(-38f, -92f) },
            new[] { V(-2f, -80f), V(38f, -118f) },
            new[] { V(-15f, -140f), V(18f, -150f), V(40f, -178f), V(55f, -192f) },
            new[] { V(40f, -178f), V(22f, -212f) },
            new[] { V(-30f, -162f), V(-90f, -160f), V(-112f, -150f) },
            new[] { V(-90f, -160f), V(-96f, -205f), V(-92f, -232f) },
        };

        /// <summary>Axis-aligned stair flight or landing. Heights are meters above GroundY.</summary>
        private struct StairPiece
        {
            public Vector2 min, max;   // footprint (x, z)
            public float y0;           // walking height at the start of the run (the landing height for landings)
            public float rise;         // total rise over the run, 0 for landings
            public int steps;          // 0 for landings
            public bool alongX;        // run axis: X or Z
            public bool reverse;       // the run climbs towards -axis
            public int wallMask;       // side walls: 1 = min X, 2 = max X, 4 = min Z, 8 = max Z
            public float gapFrom, gapTo, gapZ; // extra wall along X at gapZ (landing edge between two flights)

            public float Run => alongX ? max.x - min.x : max.y - min.y;

            public bool Contains(Vector2 p, float margin) =>
                p.x >= min.x - margin && p.x <= max.x + margin && p.y >= min.y - margin && p.y <= max.y + margin;

            /// <summary>Top of step <paramref name="i"/> (the landing height for landings).</summary>
            public float StepTop(int i) => steps > 0 ? y0 + (i + 1) * rise / steps : y0;

            /// <summary>Top of the step under <paramref name="p"/>.</summary>
            public float TopAt(Vector2 p)
            {
                if (steps <= 0) return y0;
                float along = alongX ? p.x - min.x : p.y - min.y;
                if (reverse) along = Run - along;
                return StepTop(Mathf.Clamp(Mathf.FloorToInt(along / (Run / steps)), 0, steps - 1));
            }
        }

        private static readonly StairPiece[] AcropolisStair = BuildAcropolisStair();
        private static readonly StairPiece[] ArenaStair = BuildArenaStair();

        private static StairPiece[] BuildAcropolisStair()
        {
            const int flights = 4, steps = 25;
            const float tread = 0.45f, rise = 0.2f, landing = 3f;
            float zMin = AcroCenter.y - AcroStairHalfWidth, zMax = AcroCenter.y + AcroStairHalfWidth;
            var pieces = new List<StairPiece>();
            float x = AcroStairStartX, y = 0f;
            for (int f = 0; f < flights; f++)
            {
                float run = steps * tread;
                pieces.Add(new StairPiece { min = V(x, zMin), max = V(x + run, zMax), y0 = y, rise = steps * rise, steps = steps, alongX = true, wallMask = 4 | 8 });
                x += run;
                y += steps * rise;
                float length = f < flights - 1 ? landing : AcroStairEndX - x; // the last landing reaches the gateway
                pieces.Add(new StairPiece { min = V(x, zMin), max = V(x + length, zMax), y0 = y, alongX = true, wallMask = 4 | 8 });
                x += length;
            }
            return pieces.ToArray();
        }

        private static StairPiece[] BuildArenaStair()
        {
            float run = ArenaStepsPerFlight * ArenaStepTread, rise = ArenaStepsPerFlight * ArenaStepRise;
            float z0 = ArenaCenter.y - run * 0.5f, z1 = ArenaCenter.y + run * 0.5f, hw = ArenaStairHalfWidth;
            float x0 = ArenaFlightX(0), entranceEnd = x0 + 5.5f; // past the buttress toe, at ground level
            var pieces = new List<StairPiece>
            {
                // Entrance landing, open to the road (east) and to the first flight (north).
                new StairPiece
                {
                    min = V(x0 - hw, z0 - ArenaLandingDepth), max = V(entranceEnd, z0), wallMask = 1 | 4,
                    gapFrom = x0 + hw + 0.4f, gapTo = entranceEnd, gapZ = z0 + 0.2f,
                },
            };
            for (int k = 0; k < ArenaFlights; k++)
            {
                bool north = k % 2 == 0;
                float x = ArenaFlightX(k);
                pieces.Add(new StairPiece { min = V(x - hw, z0), max = V(x + hw, z1), y0 = k * rise, rise = rise, steps = ArenaStepsPerFlight, reverse = !north, wallMask = 1 | 2 });
                bool last = k == ArenaFlights - 1;
                float west = last ? ArenaEdgeX - 4f : ArenaFlightX(k + 1) - hw;
                pieces.Add(new StairPiece
                {
                    min = V(west, north ? z1 : z0 - ArenaLandingDepth),
                    max = V(x + hw, north ? z1 + ArenaLandingDepth : z0),
                    y0 = (k + 1) * rise,
                    // Far edge and east end always walled; the west end opens to the plateau on the top landing.
                    wallMask = (north ? 8 : 4) | 2 | (last ? 0 : 1),
                    // Near edge between this flight and the next one (or the buttress, on the top landing).
                    gapFrom = last ? ArenaEdgeX : ArenaFlightX(k + 1) + hw + 0.4f,
                    gapTo = x - hw - 0.4f,
                    gapZ = north ? z1 - 0.2f : z0 + 0.2f,
                });
            }
            return pieces.ToArray();
        }

        private static Material[] palette;
        private static Material vegetationMaterial;
        private static Terrain terrain;
        private static List<Vector2> riverPath;
        private static float[,] riverDistance;
        private static readonly HashSet<string> meshNames = new HashSet<string>();

        [MenuItem("Atlas/Greece/Build Greece Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild Greece scene",
                    "Greece.unity, its terrain and its generated meshes will be regenerated; manual edits to them are lost.\n\n" +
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
                EnsureFolder(MeshFolder);
                EnsureFolder(MaterialFolder);
                EnsureFolder(TerrainFolder);
                EnsureFolder(PoiFolder);
                EnsureFolder(DialogueFolder);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                palette = CreatePalette();
                vegetationMaterial = CreateVegetationMaterial();

                Progress("Sculpting terrain", 0.08f);
                riverPath = Densify(RiverControl, 3f);
                riverDistance = BuildRiverDistance();
                var world = new GameObject("Grécia").transform;
                terrain = BuildTerrain(world);

                Progress("Sky, light and water", 0.3f);
                SetupEnvironment();
                BuildWater(world);
                BuildMapLimits(world);

                Progress("Athens", 0.4f);
                BuildAthens(world);
                Progress("Sparta", 0.6f);
                BuildSparta(world);
                Progress("Boss arena", 0.66f);
                BuildArena(world);
                Progress("Countryside", 0.7f);
                BuildCountryside(world);

                Progress("Level data", 0.85f);
                var pois = CreatePois();
                var potter = LoadOrCreate<DialogueAsset>(DialogueFolder + "/Potter.asset", d => GreeceContent.Potter(d));
                var spartanGirl = LoadOrCreate<DialogueAsset>(DialogueFolder + "/Spartan Girl.asset", d => GreeceContent.SpartanGirl(d));
                var level = LoadOrCreate<LevelDefinition>(LevelPath, FillLevel);

                Progress("Player, Navigator and NPCs", 0.9f);
                SetupPlayerAndSystems(level);
                BuildPoiTriggers(world, pois);
                BuildNpcs(world, potter, spartanGirl);
                // The Greek outfit with its own humanoid Animator (see PlayerCharacterVisual).
                PlayerVisualSetup.UseGreekModel();

                Progress("Saving", 0.97f);
                RemoveStaleMeshes();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddToBuildSettings();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Greece] Scene built and saved to {ScenePath} ({meshNames.Count} meshes).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                terrain = null;
                riverDistance = null;
                meshNames.Clear();
            }
        }

        // ------------------------------------------------------------------ terrain

        private static Terrain BuildTerrain(Transform parent)
        {
            // Reuse the existing asset (stable GUID across rebuilds); its content is fully rewritten below.
            const string dataPath = TerrainFolder + "/Greece Terrain.asset";
            // A new asset is saved before painting: alphamaps painted on an unsaved TerrainData were lost on save.
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, dataPath);
            }
            data.heightmapResolution = HeightRes;
            data.size = new Vector3(TerrainSize, TerrainHeight, TerrainSize);
            int res = data.heightmapResolution;
            float cell = TerrainSize / (res - 1);
            var heights = new float[res, res];
            for (int zi = 0; zi < res; zi++)
            {
                for (int xi = 0; xi < res; xi++)
                {
                    float x = TerrainOrigin.x + xi * cell, z = TerrainOrigin.z + zi * cell;
                    float h = Height(x, z, riverDistance[zi, xi]);
                    heights[zi, xi] = Mathf.Clamp01((h + TerrainBase) / TerrainHeight);
                }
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
            result.heightmapPixelError = 5f;
            result.basemapDistance = 600f;
            result.drawInstanced = true;
            return result;
        }

        /// <summary>Terrain height in meters relative to the plains (GroundY).</summary>
        private static float Height(float x, float z, float riverD)
        {
            float core = 1f - Ramp(0f, 60f, CoreDistance(x, z));
            float noise = (Mathf.PerlinNoise(x * 0.011f + 31.7f, z * 0.011f + 12.3f) - 0.5f) * 1.2f
                          + (Mathf.PerlinNoise(x * 0.043f + 5.1f, z * 0.043f + 77.9f) - 0.5f) * 0.35f;
            float h = noise * Mathf.Lerp(7f, 0.8f, core);
            h *= Ramp(14f, 26f, Vector2.Distance(new Vector2(x, z), new Vector2(Spawn.x, Spawn.z)));
            // Flat ground at the arena stair entrance, flush with its landing.
            h *= Ramp(7f, 14f, Vector2.Distance(new Vector2(x, z), ArenaStair[0].max - V(2f, 2f)));

            // Mountains around the map; the Taygetus range comes closer behind Sparta.
            float westEdge = Mathf.Lerp(-250f, -175f, Ramp(20f, -160f, z));
            float ridge = Mathf.PerlinNoise(x * 0.009f + 3.3f, z * 0.009f + 9.1f);
            float ridgeDetail = Mathf.PerlinNoise(x * 0.03f + 40f, z * 0.03f + 2f);
            float west = Ramp(westEdge, westEdge - 130f, x) * Mathf.Lerp(1f, 1.3f, Ramp(-40f, -100f, z));
            float mountain = Mathf.Max(west, Mathf.Max(Ramp(305f, 390f, z), Ramp(-310f, -390f, z)));
            // A valley in the range around the arena mountain, so it stands out against the peaks behind it.
            mountain *= Mathf.Lerp(0.15f, 1f, Ramp(1.3f, 3.2f, ArenaDistance(new Vector2(x, z))));
            h += mountain * (30f + 55f * ridge + 12f * ridgeDetail);

            h = Mathf.Max(h, AcropolisHeight(x, z));
            h = Mathf.Max(h, Mound(x, z, PnyxCenter, PnyxRadius, PnyxFalloff, PnyxHeight));
            h = Mathf.Max(h, Mound(x, z, SpartaAcroCenter, SpartaAcroRadius, SpartaAcroFalloff, SpartaAcroHeight));
            h = Mathf.Max(h, ArenaTerrain(x, z));

            float coast = CoastX(z);
            h = Mathf.Lerp(h, -7f, Ramp(coast - 6f, coast + 18f, x));

            if (riverD < 120f)
            {
                float profile = riverD < 5f ? -2.2f : Mathf.Lerp(-2.2f, 0f, Ramp(5f, 11f, riverD));
                float widen = Mathf.Min(Mathf.Max(h, 0f) * 0.6f, 50f);
                h = Mathf.Lerp(Mathf.Min(h, profile), h, Ramp(11f, 11f + widen + 0.01f, riverD));
            }
            h = CarveTheater(x, z, h);
            return CarveStairs(new Vector2(x, z), h);
        }

        private static float AcropolisHeight(float x, float z)
        {
            float d = AcroDistance(new Vector2(x, z));
            float hill = AcroHeight * (1f - Ramp(1f, AcroFalloff, d));
            float rocks = (Mathf.PerlinNoise(x * 0.09f + 8f, z * 0.09f + 3f) - 0.5f) * 3f;
            hill += rocks * Mathf.Clamp01(1f - Mathf.Abs(d - 1.3f) / 0.3f);
            // Broad spur on the west side that carries the monumental stair up to the gateway.
            float topLanding = AcropolisStair[AcropolisStair.Length - 1].min.x;
            if (x <= AcroStairEndX + 2f)
            {
                float profile = AcroHeight * Mathf.Clamp01((x - AcroStairStartX) / (topLanding - AcroStairStartX));
                float shoulders = 1f - Ramp(AcroStairHalfWidth + 1.5f, AcroStairHalfWidth + 16f, Mathf.Abs(z - AcroCenter.y));
                hill = Mathf.Max(hill, profile * shoulders);
            }
            return hill;
        }

        /// <summary>Flat-topped mountain of the boss arena, with a buttress on its east face for the zigzag stair.</summary>
        private static float ArenaTerrain(float x, float z)
        {
            float d = ArenaDistance(new Vector2(x, z));
            float mesa = ArenaHeight * (1f - Ramp(1f, ArenaFalloff, d));
            float rocks = (Mathf.PerlinNoise(x * 0.08f + 21f, z * 0.08f + 5f) - 0.5f) * 5f;
            mesa += rocks * Mathf.Clamp01(1f - Mathf.Abs(d - 1.3f) / 0.3f);
            if (x >= ArenaCenter.x)
            {
                // Rises with the flights, so each one is partly cut into the slope instead of standing on stilts.
                float toe = ArenaStairFootX + ArenaFlightSpacing * 0.5f;
                float rise = Mathf.Clamp01((toe - x) / (toe - ArenaEdgeX));
                float lateral = 1f - Ramp(12f, 20f, Mathf.Abs(z - ArenaCenter.y));
                mesa = Mathf.Max(mesa, ArenaHeight * rise * lateral);
            }
            return mesa;
        }

        private static float ArenaDistance(Vector2 p)
        {
            float dx = (p.x - ArenaCenter.x) / ArenaRadii.x, dz = (p.y - ArenaCenter.y) / ArenaRadii.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Keeps the terrain just under every stair step and landing, so nothing pokes through.</summary>
        private static float CarveStairs(Vector2 p, float h)
        {
            foreach (var piece in AcropolisStair)
                if (piece.Contains(p, 0.5f)) h = Mathf.Min(h, piece.TopAt(p) - 0.25f);
            foreach (var piece in ArenaStair)
                if (piece.Contains(p, 0.5f)) h = Mathf.Min(h, piece.TopAt(p) - 0.25f);
            return h;
        }

        private static float CarveTheater(float x, float z, float h)
        {
            float dx = x - TheaterCenter.x, dz = z - TheaterCenter.y;
            float r = Mathf.Sqrt(dx * dx + dz * dz);
            if (r > RowStart + Rows * RowDepth + 1.5f) return h;
            if (r < OrchestraRadius + 1.5f) return Mathf.Min(h, -0.3f);
            float angle = Mathf.Atan2(dz, dx) * Mathf.Rad2Deg;
            if (angle < ArcStart && angle > ArcEnd - 360f) return h;
            float top = r < RowStart ? 0.15f : Mathf.Min(Rows, Mathf.Floor((r - RowStart) / RowDepth) + 1f) * RowRise;
            return Mathf.Min(h, top - 0.3f);
        }

        private static float Mound(float x, float z, Vector2 center, float radius, float falloff, float height) =>
            height * (1f - Ramp(radius, falloff, Vector2.Distance(new Vector2(x, z), center)));

        private static float AcroDistance(Vector2 p)
        {
            float dx = (p.x - AcroCenter.x) / AcroRadii.x, dz = (p.y - AcroCenter.y) / AcroRadii.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float CoreDistance(float x, float z)
        {
            float dx = (x - 20f) / 230f, dz = z / 290f;
            return Mathf.Max(0f, Mathf.Sqrt(dx * dx + dz * dz) - 1f) * 230f;
        }

        private static float CoastX(float z)
        {
            float wiggle = 228f + (Mathf.PerlinNoise(z * 0.018f, 4.2f) - 0.5f) * 14f;
            float harbor = 1f - Ramp(0f, 25f, Mathf.Abs(z - 120f) - 40f);
            return Mathf.Lerp(wiggle, 230f, harbor);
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

        private static TerrainLayer[] CreateTerrainLayers() => new[]
        {
            Layer("Greece Grass", "Terrain Grass", 6f, new Color(1f, 0.97f, 0.82f)),
            Layer("Greece Path", "Terrain Earth", 5f, new Color(1.05f, 0.98f, 0.9f)),
            Layer("Greece Rock", "Terrain Sand", 9f, new Color(0.8f, 0.79f, 0.77f)), // pale limestone
            Layer("Greece Sand", "Terrain Sand", 8f, new Color(1f, 0.98f, 0.94f)),
        };

        private static TerrainLayer Layer(string name, string texture, float tile, Color tint)
        {
            string path = $"{TerrainFolder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer != null) return layer;
            layer = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{texture}.png"),
                tileSize = new Vector2(tile, tile),
                diffuseRemapMin = Vector4.zero,
                diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f),
            };
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }

        // Layers: 0 grass, 1 path/earth, 2 rock, 3 sand.
        private static void PaintTerrain(TerrainData data)
        {
            var maps = new float[AlphaRes, AlphaRes, 4];
            for (int zi = 0; zi < AlphaRes; zi++)
            {
                for (int xi = 0; xi < AlphaRes; xi++)
                {
                    float u = (xi + 0.5f) / AlphaRes, v = (zi + 0.5f) / AlphaRes;
                    var p = new Vector2(TerrainOrigin.x + u * TerrainSize, TerrainOrigin.z + v * TerrainSize);
                    float h = data.GetInterpolatedHeight(u, v) - TerrainBase;
                    float steep = data.GetSteepness(u, v);

                    // Bare rock on cliffs and high peaks; grassy foothills.
                    float rock = Mathf.Max(Ramp(32f, 48f, steep), Ramp(45f, 75f, h) * Ramp(18f, 30f, steep));
                    float coast = CoastX(p.y);
                    float sand = Mathf.Max(Ramp(coast - 14f, coast - 4f, p.x), 1f - Ramp(8f, 13f, RiverDistanceAt(p)));
                    float path = 1f - Ramp(2.6f, 4.4f, RoadDistance(p));
                    path = Mathf.Max(path, 1f - RectRamp(p, AgoraCenter, AgoraSize * 0.5f, 3f));
                    path = Mathf.Max(path, 1f - RectRamp(p, AgogeCenter, AgogeSize * 0.5f, 3f));
                    path = Mathf.Max(path, 1f - Ramp(8f, 11f, Vector2.Distance(p, new Vector2(Spawn.x, Spawn.z))));
                    path = Mathf.Max(path, 1f - Ramp(12f, 15f, Vector2.Distance(p, TheaterCenter)));
                    path = Mathf.Max(path, 0.7f * (1f - Ramp(0.9f, 1f, AcroDistance(p))));
                    path = Mathf.Max(path, 0.75f * (1f - Ramp(0.9f, 1f, ArenaDistance(p))));
                    path = Mathf.Max(path, 0.6f * (1f - Ramp(PnyxRadius - 2f, PnyxRadius, Vector2.Distance(p, PnyxCenter))));
                    foreach (var village in Villages)
                        path = Mathf.Max(path, 0.5f * (1f - Ramp(8f, 14f, Vector2.Distance(p, village.center))));
                    float earth = 0.55f * Ramp(0.6f, 0.75f, Mathf.PerlinNoise(p.x * 0.03f + 7f, p.y * 0.03f + 13f));

                    float rest = 1f - rock;
                    float sandW = rest * sand;
                    float rest2 = rest - sandW;
                    float pathW = rest2 * Mathf.Max(path, earth);
                    maps[zi, xi, 0] = rest2 - pathW;
                    maps[zi, xi, 1] = pathW;
                    maps[zi, xi, 2] = rock;
                    maps[zi, xi, 3] = sandW;
                }
            }
            data.SetAlphamaps(0, 0, maps);
        }

        // ------------------------------------------------------------------ environment

        private static void SetupEnvironment()
        {
            var sunObject = new GameObject("Directional Light");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunObject.transform.rotation = Quaternion.Euler(50f, 20f, 0f);
            sun.GetUniversalAdditionalLightData();
            RenderSettings.sun = sun;

            var skyShader = Shader.Find("Atlas/Mesopotamia/Stylized Sky");
            if (skyShader != null)
            {
                var sky = LoadOrCreateMaterial("Greece Sky", skyShader, m =>
                {
                    m.SetColor("_ZenithColor", new Color(0.16f, 0.38f, 0.78f));
                    m.SetColor("_MidColor", new Color(0.45f, 0.68f, 0.92f));
                    m.SetColor("_HorizonColor", new Color(0.82f, 0.88f, 0.93f));
                    m.SetColor("_GroundColor", new Color(0.55f, 0.6f, 0.62f));
                    m.SetColor("_SunColor", new Color(1f, 0.95f, 0.85f));
                    m.SetFloat("_CloudCoverage", 0.3f);
                });
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.56f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.29f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.84f, 0.92f);
            RenderSettings.fogStartDistance = 160f;
            RenderSettings.fogEndDistance = 750f;
            DynamicGI.UpdateEnvironment();

            var visual = new GameObject("Grécia - Visual");
            var volumeObject = new GameObject("Pós-processamento");
            volumeObject.transform.SetParent(visual.transform, false);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = CreateVolumeProfile();
        }

        private static VolumeProfile CreateVolumeProfile()
        {
            string path = Root + "/Greece Post Processing.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.3f);
            bloom.scatter.Override(0.6f);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0.25f);
            color.contrast.Override(8f);
            color.saturation.Override(6f);
            profile.Add<Vignette>().intensity.Override(0.18f);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void BuildWater(Transform parent)
        {
            var group = Group("Mar e Rio", parent);
            var waterShader = Shader.Find("Atlas/Mesopotamia/River Water");
            if (waterShader == null) waterShader = Shader.Find("Universal Render Pipeline/Lit");

            var seaMaterial = LoadOrCreateMaterial("Aegean Sea", waterShader, m =>
            {
                m.SetColor("_ShallowColor", new Color(0.3f, 0.72f, 0.72f, 0.35f));
                m.SetColor("_DeepColor", new Color(0.04f, 0.24f, 0.42f, 0.95f));
                m.SetColor("_SiltColor", new Color(0.3f, 0.6f, 0.6f, 1f));
                m.SetFloat("_SiltAmount", 0f);
                m.SetFloat("_DepthMaxDistance", 5f);
                m.SetFloat("_FlowSpeed", 0.12f);
                m.SetFloat("_WaveScale", 0.25f);
                m.SetFloat("_WaveStrength", 0.8f);
                m.SetFloat("_WaveHeight", 0.05f);
                m.SetFloat("_FoamDistance", 1.2f);
                m.SetFloat("_FoamStreaks", 0.05f);
                m.SetColor("_BaseColor", new Color(0.1f, 0.35f, 0.55f)); // only used by the Lit fallback
            });
            var riverMaterial = LoadOrCreateMaterial("Eurotas River", waterShader, m =>
            {
                m.SetColor("_ShallowColor", new Color(0.35f, 0.6f, 0.5f, 0.35f));
                m.SetColor("_DeepColor", new Color(0.08f, 0.3f, 0.32f, 0.93f));
                m.SetFloat("_SiltAmount", 0.12f);
                m.SetFloat("_FlowSpeed", 0.6f);
                m.SetColor("_BaseColor", new Color(0.15f, 0.4f, 0.45f));
            });

            var sea = new MeshBuilder();
            for (float x = 214f; x < 1800f; x += 60f)
            for (float z = -1400f; z < 1400f; z += 70f)
                sea.Face(0, new Vector3(x + 30f, -1f, z + 35f), new Vector3(x, 0f, z), new Vector3(x + 60f, 0f, z),
                    new Vector3(x + 60f, 0f, z + 70f), new Vector3(x, 0f, z + 70f));
            var seaObject = Emit(sea, "Mar Egeu", "AegeanSea", group, new Vector3(0f, SeaLevel, 0f), Quaternion.identity, false);
            seaObject.GetComponent<MeshRenderer>().sharedMaterial = seaMaterial;
            seaObject.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var river = new GameObject("Rio Eurotas");
            river.transform.SetParent(group, false);
            river.transform.position = new Vector3(0f, SeaLevel + 0.03f, 0f);
            river.AddComponent<MeshFilter>().sharedMesh = SaveMesh(RiverMesh(), "EurotasRiver");
            var riverRenderer = river.AddComponent<MeshRenderer>();
            riverRenderer.sharedMaterial = riverMaterial;
            riverRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Mesh RiverMesh()
        {
            const float half = 9.5f;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            float along = 0f;
            for (int i = 0; i < riverPath.Count; i++)
            {
                Vector2 p = riverPath[i];
                if (i > 0) along += Vector2.Distance(riverPath[i - 1], p);
                Vector2 tangent = (riverPath[Mathf.Min(i + 1, riverPath.Count - 1)] - riverPath[Mathf.Max(i - 1, 0)]).normalized;
                var normal = new Vector2(-tangent.y, tangent.x);
                Vector2 left = p + normal * half, right = p - normal * half;
                vertices.Add(new Vector3(left.x, 0f, left.y));
                vertices.Add(new Vector3(right.x, 0f, right.y));
                uvs.Add(new Vector2(along, half));
                uvs.Add(new Vector2(along, -half));
                if (p.x > CoastX(p.y) + 6f) break;
            }
            var triangles = new List<int>();
            for (int i = 0; i < vertices.Count / 2 - 1; i++)
            {
                int a = i * 2;
                triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
            var mesh = new Mesh { name = "Eurotas River" };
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
            // Along the coast, leaving the harbor (z 95..135) open up to the pier heads.
            for (float z = -405f; z < 405f; z += 20f)
            {
                if (z >= 95f && z < 135f) continue;
                Barrier(group, new Vector3(CoastX(z + 10f) + 2.5f, SeaLevel + 15f, z + 10f), new Vector3(2f, 40f, 20.5f));
            }
            Barrier(group, new Vector3(256f, SeaLevel + 15f, 115f), new Vector3(2f, 40f, 42f));
            Barrier(group, new Vector3(244.25f, SeaLevel + 15f, 95f), new Vector3(23.5f, 40f, 2f));
            Barrier(group, new Vector3(244.25f, SeaLevel + 15f, 135f), new Vector3(23.5f, 40f, 2f));
            Barrier(group, new Vector3(-401f, 50f, 0f), new Vector3(2f, 300f, 804f));
            Barrier(group, new Vector3(401f, 50f, 0f), new Vector3(2f, 300f, 804f));
            Barrier(group, new Vector3(0f, 50f, -401f), new Vector3(804f, 300f, 2f));
            Barrier(group, new Vector3(0f, 50f, 401f), new Vector3(804f, 300f, 2f));
        }

        private static void Barrier(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Barreira");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        // ------------------------------------------------------------------ Athens

        private static void BuildAthens(Transform parent)
        {
            var athens = Group("Atenas", parent);
            BuildAthensWalls(athens);
            BuildAcropolis(athens);

            var theater = new MeshBuilder();
            A.Theater(theater, OrchestraRadius, RowStart, RowDepth, RowRise, Rows, ArcStart, ArcEnd);
            Emit(theater, "Teatro de Dioniso", "TheaterOfDionysus", athens, new Vector3(TheaterCenter.x, GroundY, TheaterCenter.y), Quaternion.identity);

            BuildAgora(athens);

            var pnyx = new MeshBuilder();
            A.Bema(pnyx);
            Emit(pnyx, "Pnyx (Bema)", "PnyxBema", athens, new Vector3(PnyxCenter.x, GroundY + PnyxHeight, PnyxCenter.y - 7f), Quaternion.identity);

            BuildAthensHouses(athens);
            BuildPiraeus(athens);
        }

        private static void BuildAthensWalls(Transform parent)
        {
            float a = AthensRadii.x, c = AthensRadii.y;
            float circumference = Mathf.PI * (3f * (a + c) - Mathf.Sqrt((3f * a + c) * (a + 3f * c)));
            int n = Mathf.CeilToInt(circumference / 6f);
            var points = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2f / n;
                points[i] = AthensCenter + new Vector2(Mathf.Cos(t) * a, Mathf.Sin(t) * c);
            }
            var gate = new bool[n];
            for (int i = 0; i < n; i++) gate[i] = RoadDistance((points[i] + points[(i + 1) % n]) * 0.5f) < GateHalfWidth;

            var walls = new MeshBuilder();
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = points[i], p1 = points[(i + 1) % n];
                if (!gate[i]) WallSegment(walls, p0, p1);
                if (gate[i] && !gate[(i - 1 + n) % n]) Tower(walls, p0, 6f, WallHeight + 3f);
                if (gate[i] && !gate[(i + 1) % n]) Tower(walls, p1, 6f, WallHeight + 3f);
                if (!gate[i] && i % 9 == 0) Tower(walls, p0, 5f, WallHeight + 2f);
            }
            Emit(walls, "Muralhas de Atenas", "AthensWalls", parent, Vector3.zero, Quaternion.identity);

            // Long Walls: two parallel walls from the city to the harbor, along the last leg of the Piraeus road.
            Vector2 from = V(125f, 150f), to = V(215f, 118f);
            Vector2 dir = (to - from).normalized, side = new Vector2(-dir.y, dir.x);
            var longWalls = new MeshBuilder();
            foreach (float s in new[] { -16f, 16f })
            {
                Vector2 start = from + side * s, end = to + side * s;
                int guard = 0;
                if (InsideAthens(start, 0.99f))
                    while (InsideAthens(start + dir * 0.5f, 0.99f) && guard++ < 400) start += dir * 0.5f;
                else
                    while (!InsideAthens(start, 0.99f) && guard++ < 400) start -= dir * 0.5f;
                start -= dir * 1.5f;
                guard = 0;
                while (end.x < CoastX(end.y) - 2f && guard++ < 200) end += dir;
                int count = Mathf.CeilToInt(Vector2.Distance(start, end) / 6f);
                for (int i = 0; i < count; i++)
                    WallSegment(longWalls, Vector2.Lerp(start, end, i / (float)count), Vector2.Lerp(start, end, (i + 1f) / count));
                Tower(longWalls, end, 5f, WallHeight + 2f);
            }
            Emit(longWalls, "Longas Muralhas", "LongWalls", parent, Vector3.zero, Quaternion.identity);
        }

        private static void WallSegment(MeshBuilder b, Vector2 p0, Vector2 p1)
        {
            const float thickness = 2.4f;
            Vector2 d = p1 - p0;
            float length = d.magnitude;
            Vector2 mid = (p0 + p1) * 0.5f;
            float ground = GroundAt(mid);
            float bottom = Mathf.Min(ground, Mathf.Min(GroundAt(p0), GroundAt(p1))) - 2f;
            float top = ground + WallHeight;
            var rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
            var center = new Vector3(mid.x, (bottom + top) * 0.5f, mid.y);
            b.Box(center, new Vector3(thickness, top - bottom, length + 0.4f), rotation, Slot.Limestone);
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

        private static void Tower(MeshBuilder b, Vector2 p, float size, float height)
        {
            float ground = GroundAt(p);
            b.Block(new Vector3(p.x, ground - 2f, p.y), new Vector3(size, height + 2f, size), Slot.Limestone);
            b.Block(new Vector3(p.x, ground + height, p.y), new Vector3(size + 0.6f, 0.4f, size + 0.6f), Slot.Limestone);
        }

        private static void BuildAcropolis(Transform parent)
        {
            var group = Group("Acrópole", parent);
            float top = GroundY + AcroHeight;

            var parthenon = new MeshBuilder();
            float floor = A.Temple(parthenon, new A.TempleSpec
            {
                width = 18.5f, length = 41.7f, columnsFront = 8, columnsSide = 17, columnHeight = 6.3f, columnRadius = 0.58f,
                steps = 4, stepHeight = 0.22f, stepDepth = 0.55f, cella = true, ionic = false, // Doric order
                stoneSlot = Slot.Marble, roofSlot = Slot.Marble, trimSlot = Slot.Blue,
            });
            A.Goddess(parthenon, new Vector3(0f, floor, -6f), 0.7f, Slot.Gold, Slot.Marble, true); // Athena Parthenos placeholder
            Emit(parthenon, "Partenon", "Parthenon", group, new Vector3(12f, top, 166f), Quaternion.Euler(0f, 90f, 0f));

            var gateway = new MeshBuilder();
            A.Gateway(gateway);
            Emit(gateway, "Propileu", "Propylaea", group, new Vector3(-41f, top, AcroCenter.y), Quaternion.Euler(0f, -90f, 0f));

            var erechtheion = new MeshBuilder();
            A.Erechtheion(erechtheion);
            Emit(erechtheion, "Erecteion", "Erechtheion", group, new Vector3(14f, top, 191f), Quaternion.Euler(0f, 90f, 0f));

            var statue = new MeshBuilder();
            A.Goddess(statue, Vector3.zero, 1.2f, Slot.Bronze, Slot.Bronze, true);
            Emit(statue, "Atena Prómacos", "AthenaPromachos", group, new Vector3(-24f, top, 178f), Quaternion.Euler(0f, -90f, 0f));

            Plant(VegetationMesh("Olive", 900, A.OliveTree), "Oliveira Sagrada", group, new Vector3(-1f, top, 193f), 30f, 1.1f, 0.35f, 3f);

            var stair = new MeshBuilder();
            foreach (var piece in AcropolisStair)
            {
                StairSteps(stair, piece, Slot.Marble);
                StairWalls(stair, piece, Slot.Limestone);
            }
            Emit(stair, "Escadaria da Acrópole", "AcropolisStair", group, Vector3.zero, Quaternion.identity);
        }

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

        private static void BuildAgora(Transform parent)
        {
            var group = Group("Ágora", parent);
            var stoa = new MeshBuilder();
            A.Stoa(stoa, 38f, 10f, 5.4f, 15);
            Emit(stoa, "Stoa", "Stoa", group, Ground(V(-88f, 240f)), Quaternion.Euler(0f, 90f, 0f));

            var tholos = new MeshBuilder();
            A.Tholos(tholos);
            Emit(tholos, "Tholos", "Tholos", group, Ground(V(-38f, 230f)), Facing(V(-38f, 230f), AgoraCenter, Vector3.right));

            var props = new MeshBuilder();
            AddProp(props, V(-55f, 242f), 90f, A.Altar);
            int[] cloths = { Slot.ClothRed, Slot.ClothBlue, Slot.ClothOchre, Slot.ClothWhite, Slot.ClothRed, Slot.ClothBlue };
            Vector2[] stalls = { V(-66f, 230f), V(-66f, 238f), V(-66f, 246f), V(-46f, 252f), V(-38f, 250f), V(-30f, 244f) };
            float[] yaws = { 90f, 90f, 90f, 180f, 180f, 250f };
            for (int i = 0; i < stalls.Length; i++)
            {
                int cloth = cloths[i];
                AddProp(props, stalls[i], yaws[i], b => A.MarketStall(b, cloth));
            }
            AddProp(props, V(-30f, 225f), 200f, A.Herm);
            AddProp(props, V(-62f, 236f), 0f, b =>
            {
                for (int i = 0; i < 5; i++) A.Amphora(b, new Vector3(i * 0.55f, 0f, (i % 2) * 0.5f), 0.9f);
            });
            Emit(props, "Altar, Barracas e Ânforas", "AgoraProps", group, Vector3.zero, Quaternion.identity);
        }

        private static void BuildAthensHouses(Transform parent)
        {
            var group = Group("Bairros de Atenas", parent);
            var rng = new System.Random(1234);
            var builders = new[] { new MeshBuilder(), new MeshBuilder(), new MeshBuilder(), new MeshBuilder() };
            var placed = new List<Vector2>();
            int attempts = 0;
            while (placed.Count < 95 && attempts++ < 8000)
            {
                var p = new Vector2(A.Range(rng, AthensCenter.x - AthensRadii.x, AthensCenter.x + AthensRadii.x),
                    A.Range(rng, AthensCenter.y - AthensRadii.y, AthensCenter.y + AthensRadii.y));
                if (!InsideAthens(p, 0.9f) || AthensReserved(p) || TooClose(placed, p, 13f)) continue;
                int quadrant = (p.x < AthensCenter.x ? 0 : 1) + (p.y < AthensCenter.y ? 0 : 2);
                var b = builders[quadrant];
                b.Push(new Vector3(p.x, MinGround(p, 5f), p.y), Quaternion.Euler(0f, rng.Next(4) * 90f + A.Range(rng, -4f, 4f), 0f));
                A.House(b, rng, Slot.Plaster, false);
                b.Pop();
                placed.Add(p);
            }
            string[] names = { "Sudoeste", "Sudeste", "Noroeste", "Nordeste" };
            for (int i = 0; i < builders.Length; i++)
                if (builders[i].VertexCount > 0)
                    Emit(builders[i], "Casas " + names[i], "AthensHouses" + i, group, Vector3.zero, Quaternion.identity);
        }

        private static bool AthensReserved(Vector2 p)
        {
            if (AcroDistance(p) < 1.75f) return true;
            if (Vector2.Distance(p, TheaterCenter) < 42f) return true;
            if (p.x > -96f && p.x < -21f && p.y > 214f && p.y < 266f) return true; // agora and stoa
            if (Vector2.Distance(p, PnyxCenter) < 36f) return true;
            if (p.x > -122f && p.x < -36f && Mathf.Abs(p.y - AcroCenter.y) < 22f) return true; // stair and its spur
            if (Vector2.Distance(p, V(0.5f, 26f)) < 18f) return true; // south gate square (guards)
            return RoadDistance(p) < 7.5f;
        }

        private static void BuildPiraeus(Transform parent)
        {
            var group = Group("Porto do Pireu", parent);
            var harbor = new MeshBuilder();
            foreach (float z in new[] { 104f, 116f, 128f })
            {
                harbor.Push(new Vector3(226f, GroundY - 0.25f, z), Quaternion.Euler(0f, 90f, 0f));
                A.Pier(harbor, 24f);
                harbor.Pop();
            }
            foreach (float z in new[] { 150f, 158f, 166f })
            {
                harbor.Push(new Vector3(217.5f, GroundY, z), Quaternion.Euler(0f, 90f, 0f));
                A.ShipShed(harbor);
                harbor.Pop();
            }
            AddProp(harbor, V(222f, 110f), 0f, b =>
            {
                for (int i = 0; i < 8; i++) A.Amphora(b, new Vector3((i % 4) * 0.6f, 0f, (i / 4) * 0.6f), 0.9f);
            });
            Emit(harbor, "Cais e Estaleiros", "PiraeusHarbor", group, Vector3.zero, Quaternion.identity);

            var ship = new MeshBuilder();
            A.Trireme(ship, Slot.ClothWhite);
            var shipMesh = ship.ToMesh("Trireme", out int[] slots);
            shipMesh = SaveMesh(shipMesh, "Trireme");
            Vector3[] positions = { new Vector3(266f, SeaLevel, 106f), new Vector3(272f, SeaLevel, 126f) };
            float[] yaws = { 80f, 100f };
            for (int i = 0; i < positions.Length; i++)
            {
                var go = MeshObject("Trirreme", group, shipMesh, slots, positions[i], Quaternion.Euler(0f, yaws[i], 0f));
                GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)0); // outside the map limits, no collider
            }
        }

        // ------------------------------------------------------------------ Sparta

        private static void BuildSparta(Transform parent)
        {
            var sparta = Group("Esparta", parent);
            int seed = 50;
            foreach (var (name, center) in Villages)
            {
                var rng = new System.Random(seed++);
                var b = new MeshBuilder();
                var placed = new List<Vector2>();
                int attempts = 0;
                while (placed.Count < 10 && attempts++ < 1500)
                {
                    float angle = A.Range(rng, 0f, Mathf.PI * 2f), radius = Mathf.Sqrt((float)rng.NextDouble()) * 26f;
                    var p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    if (SpartaReserved(p, 6f) || RoadDistance(p) < 6f || RiverDistanceAt(p) < 18f || TooClose(placed, p, 11f)) continue;
                    b.Push(new Vector3(p.x, MinGround(p, 4f), p.y), Quaternion.Euler(0f, rng.Next(4) * 90f + A.Range(rng, -6f, 6f), 0f));
                    A.House(b, rng, Slot.Adobe, true);
                    b.Pop();
                    placed.Add(p);
                }
                if (b.VertexCount > 0) Emit(b, "Vilarejo de " + name, "SpartaVillage" + name, sparta, Vector3.zero, Quaternion.identity);
            }

            var field = new MeshBuilder();
            A.TrainingGround(field, AgogeSize.x, AgogeSize.y);
            Emit(field, "Campo de Treino (Agogê)", "TrainingGround", sparta, Ground(AgogeCenter), Quaternion.identity);

            var hall = new MeshBuilder();
            A.MessHall(hall);
            Emit(hall, "Sissítio (Refeitório Comum)", "MessHall", sparta, Ground(MessHallCenter), Quaternion.identity);

            var bronzeHouse = new MeshBuilder();
            A.Temple(bronzeHouse, new A.TempleSpec
            {
                width = 9f, length = 16f, columnsFront = 4, columnsSide = 6, columnHeight = 4.2f, columnRadius = 0.4f,
                steps = 3, stepHeight = 0.22f, stepDepth = 0.45f, cella = true,
                stoneSlot = Slot.Limestone, roofSlot = Slot.Roof, trimSlot = Slot.Bronze,
            });
            Emit(bronzeHouse, "Templo de Atena Calcieco", "AthenaChalkioikos", Group("Acrópole de Esparta", sparta),
                new Vector3(SpartaAcroCenter.x, GroundY + SpartaAcroHeight, SpartaAcroCenter.y), Quaternion.Euler(0f, 90f, 0f));

            var sanctuary = Group("Santuário de Ártemis Órtia", sparta);
            var artemis = new MeshBuilder();
            A.Temple(artemis, new A.TempleSpec
            {
                width = 7f, length = 16f, columnsFront = 4, frontOnly = true, columnHeight = 4.6f, columnRadius = 0.38f,
                steps = 2, stepHeight = 0.22f, stepDepth = 0.45f, cella = true,
                stoneSlot = Slot.Limestone, roofSlot = Slot.Roof, trimSlot = Slot.Red,
            });
            Emit(artemis, "Templo de Ártemis Órtia", "ArtemisOrthia", sanctuary, Ground(ArtemisCenter), Quaternion.Euler(0f, 90f, 0f));
            var altar = new MeshBuilder();
            A.Altar(altar);
            Emit(altar, "Altar", "ArtemisAltar", sanctuary, Ground(ArtemisCenter + V(17f, 0f)), Quaternion.Euler(0f, 90f, 0f));
            var cypress = VegetationMesh("Cypress", 700, A.Cypress);
            for (int i = 0; i < 6; i++)
            {
                float angle = (i / 6f) * Mathf.PI * 2f + 0.3f;
                var p = ArtemisCenter + V(4f, 0f) + new Vector2(Mathf.Cos(angle) * 15f, Mathf.Sin(angle) * 11f);
                Plant(cypress, "Cipreste", sanctuary, Ground(p), i * 47f, 1f, 0.3f, 3f);
            }
        }

        private static bool SpartaReserved(Vector2 p, float margin)
        {
            if (RectRamp(p, AgogeCenter, AgogeSize * 0.5f + Vector2.one * margin, 0.01f) < 1f) return true;
            if (RectRamp(p, MessHallCenter + V(0f, 2.5f), V(11f + margin, 7f + margin), 0.01f) < 1f) return true;
            if (Vector2.Distance(p, SpartaAcroCenter) < SpartaAcroFalloff + margin) return true;
            return Vector2.Distance(p, ArtemisCenter + V(8f, 0f)) < 20f + margin;
        }

        // ------------------------------------------------------------------ boss arena

        private static void BuildArena(Transform parent)
        {
            var group = Group("Arena do Chefe", parent);
            float top = GroundY + ArenaHeight;

            var stair = new MeshBuilder();
            foreach (var piece in ArenaStair)
            {
                StairSteps(stair, piece, Slot.Paving);
                StairWalls(stair, piece, Slot.Limestone);
            }
            Emit(stair, "Escadaria em Zigue-zague", "ArenaStair", group, Vector3.zero, Quaternion.identity);

            var ruins = new MeshBuilder();
            A.ArenaRuins(ruins, new System.Random(4242), ArenaPlatformSize.x, ArenaPlatformSize.y);
            Emit(ruins, "Plataforma e Ruínas", "ArenaRuins", group, new Vector3(ArenaCenter.x, top, ArenaCenter.y), Quaternion.identity);

            // Fallen drums and blocks on the slopes, as in the concept drawing.
            var debris = new MeshBuilder();
            var rng = new System.Random(99);
            int placed = 0;
            for (int i = 0; i < 600 && placed < 24; i++)
            {
                float angle = A.Range(rng, 0f, Mathf.PI * 2f), d = A.Range(rng, 1.08f, 1.5f);
                var p = ArenaCenter + new Vector2(Mathf.Cos(angle) * ArenaRadii.x * d, Mathf.Sin(angle) * ArenaRadii.y * d);
                if (p.x > ArenaCenter.x + 10f && Mathf.Abs(p.y - ArenaCenter.y) < 26f) continue; // keep the stair face clear
                Vector3 g = Ground(p) - Vector3.up * 0.3f;
                if (rng.NextDouble() < 0.7) A.FallenDrum(debris, g, 0.55f, A.Range(rng, 0.9f, 1.8f), A.Range(rng, 0f, 360f));
                else debris.Box(g + Vector3.up * 0.3f, new Vector3(A.Range(rng, 0.8f, 1.6f), 0.7f, A.Range(rng, 0.6f, 1.2f)),
                    Quaternion.Euler(A.Range(rng, -15f, 15f), A.Range(rng, 0f, 360f), A.Range(rng, -15f, 15f)), Slot.Limestone);
                placed++;
            }
            Emit(debris, "Escombros nas Encostas", "ArenaSlopeDebris", group, Vector3.zero, Quaternion.identity, false);

            BuildArenaFight(group, top);
        }

        /// <summary>BossArena wiring like Mesopotamia's: trigger, rising gate on the stair, fight blockers, spawn points. Disarmed.</summary>
        private static void BuildArenaFight(Transform group, float top)
        {
            float floor = top + 0.4f;
            var topLanding = ArenaStair[ArenaStair.Length - 1];
            float landingZ = (topLanding.min.y + topLanding.max.y) * 0.5f;
            float landingWidth = topLanding.max.y - topLanding.min.y + 0.8f;

            // Stone slab buried in the top landing; BossArena raises it 6.3 m to close the stair during the fight.
            var slab = new MeshBuilder();
            slab.Block(Vector3.zero, new Vector3(0.8f, 6.3f, landingWidth), Slot.Limestone);
            var gate = Emit(slab, "Portão da Arena", "ArenaGate", group, new Vector3(ArenaEdgeX, top - 6.35f, landingZ), Quaternion.identity, false);
            GameObjectUtility.SetStaticEditorFlags(gate, (StaticEditorFlags)0); // it moves
            var gateCollider = gate.AddComponent<BoxCollider>();
            gateCollider.center = new Vector3(0f, 3.15f, 0f);
            gateCollider.size = new Vector3(0.8f, 6.3f, landingWidth);

            // Invisible walls around the platform, switched on only during the fight.
            var blockers = new GameObject("Barreiras da Luta");
            blockers.transform.SetParent(group, false);
            float hx = ArenaPlatformSize.x * 0.5f + 1.5f, hz = ArenaPlatformSize.y * 0.5f + 1.5f;
            Barrier(blockers.transform, new Vector3(ArenaCenter.x, floor + 3f, ArenaCenter.y + hz), new Vector3(hx * 2f, 8f, 1f));
            Barrier(blockers.transform, new Vector3(ArenaCenter.x, floor + 3f, ArenaCenter.y - hz), new Vector3(hx * 2f, 8f, 1f));
            Barrier(blockers.transform, new Vector3(ArenaCenter.x + hx, floor + 3f, ArenaCenter.y), new Vector3(1f, 8f, hz * 2f));
            Barrier(blockers.transform, new Vector3(ArenaCenter.x - hx, floor + 3f, ArenaCenter.y), new Vector3(1f, 8f, hz * 2f));

            var bossPoint = new GameObject("Ponto do Chefe").transform;
            bossPoint.SetParent(group, false);
            bossPoint.SetPositionAndRotation(new Vector3(ArenaCenter.x - 16f, floor, ArenaCenter.y), Quaternion.LookRotation(Vector3.right));
            var playerPoint = new GameObject("Ponto do Jogador").transform;
            playerPoint.SetParent(group, false);
            playerPoint.SetPositionAndRotation(new Vector3(ArenaCenter.x + 14f, floor, ArenaCenter.y), Quaternion.LookRotation(Vector3.left));

            var trigger = new GameObject("Gatilho da Luta");
            trigger.transform.SetParent(group, false);
            trigger.transform.position = new Vector3(ArenaCenter.x - 3f, floor + 2.5f, ArenaCenter.y);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(ArenaPlatformSize.x - 14f, 5f, ArenaPlatformSize.y - 4f);
            var arena = trigger.AddComponent<BossArena>();
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("armed").boolValue = false; // like Mesopotamia: arm it once the battle exists
            var gates = serialized.FindProperty("gates");
            gates.arraySize = 1;
            gates.GetArrayElementAtIndex(0).objectReferenceValue = gate.transform;
            serialized.FindProperty("gateTravel").floatValue = 6.3f;
            serialized.FindProperty("fightBlockers").objectReferenceValue = blockers;
            serialized.FindProperty("bossSpawnPoint").objectReferenceValue = bossPoint;
            serialized.FindProperty("playerStartPoint").objectReferenceValue = playerPoint;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ countryside

        private static void BuildCountryside(Transform parent)
        {
            var group = Group("Campos", parent);

            var platform = new MeshBuilder();
            A.ArrivalPlatform(platform);
            Emit(platform, "Plataforma de Chegada", "ArrivalPlatform", group, Spawn, Quaternion.identity);
            var herm = new MeshBuilder();
            A.Herm(herm);
            Emit(herm, "Herma", "Herm", group, Ground(V(5.5f, 4.5f)), Quaternion.Euler(0f, 200f, 0f));

            var olives = new[]
            {
                VegetationMesh("Olive", 101, A.OliveTree), VegetationMesh("Olive", 102, A.OliveTree),
                VegetationMesh("Olive", 103, A.OliveTree), VegetationMesh("Olive", 104, A.OliveTree),
            };
            var cypresses = new[] { VegetationMesh("Cypress", 201, A.Cypress), VegetationMesh("Cypress", 202, A.Cypress) };
            var bushes = new[] { VegetationMesh("Bush", 301, A.Bush), VegetationMesh("Bush", 302, A.Bush), VegetationMesh("Bush", 303, A.Bush) };
            var rocks = new[]
            {
                VegetationMesh("Rock", 401, A.Rock), VegetationMesh("Rock", 402, A.Rock),
                VegetationMesh("Rock", 403, A.Rock), VegetationMesh("Rock", 404, A.Rock),
            };
            var rng = new System.Random(77);

            var groves = Group("Oliveirais", group);
            var groveRects = new[]
            {
                new Rect(16f, -30f, 84f, 56f), new Rect(-100f, -30f, 84f, 56f),
                new Rect(-200f, 40f, 45f, 95f), new Rect(-140f, -100f, 40f, 60f),
            };
            foreach (var rect in groveRects)
            {
                for (float x = rect.xMin; x <= rect.xMax; x += 8f)
                for (float z = rect.yMin; z <= rect.yMax; z += 8f)
                {
                    var p = new Vector2(x + A.Range(rng, -1.6f, 1.6f), z + A.Range(rng, -1.6f, 1.6f));
                    if (!IsOpenLand(p) || Vector2.Distance(p, new Vector2(Spawn.x, Spawn.z)) < 16f) continue;
                    Plant(olives[rng.Next(olives.Length)], "Oliveira", groves, Ground(p), A.Range(rng, 0f, 360f), A.Range(rng, 0.85f, 1.15f), 0.35f, 3f);
                }
            }

            var cypressGroup = Group("Ciprestes", group);
            var cypressSpots = new List<Vector2>();
            for (float z = 9f; z <= 20f; z += 5.5f) { cypressSpots.Add(V(-5.5f, z)); cypressSpots.Add(V(6.5f, z)); }
            for (float z = -10f; z >= -52f; z -= 10.5f) { cypressSpots.Add(V(-5.5f, z)); cypressSpots.Add(V(6.5f, z)); }
            cypressSpots.AddRange(new[] { V(-113f, 164f), V(-113f, 186f), V(-36f, 214f), V(-75f, 258f) });
            cypressSpots.AddRange(new[] { TheaterCenter + V(-16f, -20f), TheaterCenter + V(16f, -20f) });
            cypressSpots.AddRange(new[] { V(-168f, -46f), V(-168f, -30f), V(-145f, -42f), V(-145f, -24f) }); // arena road
            cypressSpots.AddRange(new[] { V(-70f, -232f), V(-108f, -236f), V(-12f, -110f), V(12f, -132f), V(60f, -132f) });
            foreach (var p in cypressSpots)
                Plant(cypresses[rng.Next(cypresses.Length)], "Cipreste", cypressGroup, Ground(p), A.Range(rng, 0f, 360f), A.Range(rng, 0.85f, 1.1f), 0.3f, 3f);

            var rockGroup = Group("Rochas", group);
            int rockCount = 0;
            for (int i = 0; i < 2000 && rockCount < 80; i++)
            {
                var p = new Vector2(A.Range(rng, -390f, 390f), A.Range(rng, -390f, 390f));
                float h = GroundAt(p) - GroundY;
                bool slopeOfAcropolis = AcroDistance(p) > 1.05f && AcroDistance(p) < 1.5f && !(p.x < -40f && Mathf.Abs(p.y - AcroCenter.y) < 22f) &&
                                        Vector2.Distance(p, TheaterCenter) > 38f;
                if (!(h > 6f && IsOpenLand(p)) && !slopeOfAcropolis) continue;
                var go = Plant(rocks[rng.Next(rocks.Length)], "Rocha", rockGroup, Ground(p) - Vector3.up * 0.2f, A.Range(rng, 0f, 360f), A.Range(rng, 0.7f, 2.2f), 0f, 0f);
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                collider.convex = true;
                rockCount++;
            }

            var bushGroup = Group("Arbustos", group);
            int bushCount = 0;
            for (int i = 0; i < 3000 && bushCount < 110; i++)
            {
                var p = new Vector2(A.Range(rng, -330f, 220f), A.Range(rng, -330f, 330f));
                float h = GroundAt(p) - GroundY;
                if (h < -0.6f || h > 8f || !IsOpenLand(p) || InGrove(p, groveRects)) continue;
                Plant(bushes[rng.Next(bushes.Length)], "Arbusto", bushGroup, Ground(p), A.Range(rng, 0f, 360f), A.Range(rng, 0.7f, 1.3f), 0f, 0f);
                bushCount++;
            }
        }

        private static bool IsOpenLand(Vector2 p)
        {
            if (InsideAthens(p, 1.04f) || RoadDistance(p) < 5f || RiverDistanceAt(p) < 14f) return false;
            if (p.x > CoastX(p.y) - 10f || (p.x > 190f && p.y > 80f && p.y < 185f)) return false;
            if (SpartaReserved(p, 4f) || Vector2.Distance(p, new Vector2(Spawn.x, Spawn.z)) < 12f) return false;
            if (ArenaReserved(p)) return false;
            foreach (var village in Villages)
                if (Vector2.Distance(p, village.center) < 32f) return false;
            return true;
        }

        /// <summary>The arena mountain and its stair buttress.</summary>
        private static bool ArenaReserved(Vector2 p) =>
            ArenaDistance(p) < ArenaFalloff + 0.15f ||
            (p.x > ArenaCenter.x && p.x < ArenaStairFootX + 10f && Mathf.Abs(p.y - ArenaCenter.y) < 26f);

        private static bool InGrove(Vector2 p, Rect[] groves)
        {
            foreach (var rect in groves)
                if (rect.Contains(p)) return true;
            return false;
        }

        // ------------------------------------------------------------------ player, systems, NPCs, POIs

        private static void SetupPlayerAndSystems(LevelDefinition level)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetPositionAndRotation(new Vector3(-0.68f, -0.1f, -0.21f), Quaternion.Euler(0.351f, 112.081f, 0.533f));
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 1500f;
            cameraObject.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true; // gets or adds, never duplicates
            var intro = cameraObject.AddComponent<Animator>();
            intro.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CameraIntroPath);
            var cameraController = cameraObject.AddComponent<ThirdPersonCameraController>();
            cameraController.collisionMask = 55; // same as Mesopotamia: everything but the Player layer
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
            var bubbleCanvas = navigator.GetComponentInChildren<Canvas>(true);
            if (bubbleCanvas != null) SetReference(bubbleCanvas, "m_Camera", camera);

            var sessionObject = new GameObject("Level Session");
            var session = sessionObject.AddComponent<LevelSession>();
            SetReference(session, "definition", level);
            var pause = sessionObject.AddComponent<PauseMenuController>();
            pause.player = playerController;
            pause.cameraController = cameraController;
            pause.dialogueInteractor = interactor;
        }

        private static void BuildPoiTriggers(Transform parent, Dictionary<string, PointOfInterestData> pois)
        {
            var group = Group("Pontos de Interesse", parent);
            float acropolisTop = GroundY + AcroHeight;
            Trigger(group, "POI - Oliveirais (leste)", pois["greece_olive_grove"], new Vector3(42f, GroundY + 2f, 0f), new Vector3(56f, 8f, 46f));
            Trigger(group, "POI - Oliveirais (oeste)", pois["greece_olive_grove"], new Vector3(-42f, GroundY + 2f, 0f), new Vector3(56f, 8f, 46f));
            Trigger(group, "POI - Portão Sul de Atenas", pois["athens_walls"], new Vector3(0.5f, GroundY + 2f, 31f), new Vector3(18f, 8f, 8f));
            Trigger(group, "POI - Portão Leste de Atenas", pois["athens_walls"], new Vector3(122f, GroundY + 2f, 148.6f), new Vector3(14f, 8f, 14f));
            Trigger(group, "POI - Acrópole", pois["athens_acropolis"], new Vector3(-30f, acropolisTop + 2f, AcroCenter.y), new Vector3(14f, 8f, 22f));
            Trigger(group, "POI - Teatro de Dioniso", pois["athens_theater"], new Vector3(TheaterCenter.x, GroundY + 2f, TheaterCenter.y - 2f), new Vector3(22f, 8f, 18f));
            Trigger(group, "POI - Ágora", pois["athens_agora"], new Vector3(AgoraCenter.x, GroundY + 2f, AgoraCenter.y), new Vector3(AgoraSize.x - 2f, 8f, AgoraSize.y - 2f));
            Trigger(group, "POI - Pnyx", pois["athens_pnyx"], new Vector3(PnyxCenter.x, GroundY + PnyxHeight + 2f, PnyxCenter.y), new Vector3(30f, 10f, 30f));
            Trigger(group, "POI - Porto do Pireu", pois["athens_piraeus"], new Vector3(218f, GroundY + 2f, 115f), new Vector3(26f, 8f, 32f));
            Trigger(group, "POI - Esparta", pois["sparta_villages"], new Vector3(0f, GroundY + 2f, -62f), new Vector3(36f, 8f, 14f));
            Trigger(group, "POI - Campo de Treino", pois["sparta_agoge"], Ground(AgogeCenter) + Vector3.up * 2f, new Vector3(AgogeSize.x, 8f, AgogeSize.y));
            Trigger(group, "POI - Acrópole de Esparta", pois["sparta_acropolis"], new Vector3(SpartaAcroCenter.x, GroundY + SpartaAcroHeight + 2f, SpartaAcroCenter.y), new Vector3(28f, 10f, 28f));
            Trigger(group, "POI - Santuário de Ártemis Órtia", pois["sparta_artemis_orthia"], Ground(ArtemisCenter + V(7f, 0f)) + Vector3.up * 2f, new Vector3(32f, 8f, 24f));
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
            Character(group, "Oleiro", V(-60f, 236f), 90f, Slot.ClothOchre, potter);
            Character(group, "Jovem Espartana", V(-30f, -178f), 200f, Slot.ClothRed, spartanGirl);

            float acropolis = GroundY + AcroHeight;
            var residents = new (string name, Vector2 p, float yaw, int cloth, float y)[]
            {
                ("Cidadão", V(-50f, 236f), 200f, Slot.ClothWhite, float.NaN),
                ("Cidadã", V(-48f, 244f), 30f, Slot.ClothBlue, float.NaN),
                ("Cidadão", V(-62f, 247f), 120f, Slot.ClothWhite, float.NaN),
                ("Mercador", V(-44f, 229f), 270f, Slot.ClothOchre, float.NaN),
                ("Guarda", V(-6f, 30f), 180f, Slot.ClothBlue, float.NaN),
                ("Guarda", V(7f, 30f), 180f, Slot.ClothBlue, float.NaN),
                ("Ator", TheaterCenter + V(0f, -4f), 0f, Slot.ClothWhite, float.NaN),
                ("Cidadã", TheaterCenter + V(8f, -10f), 330f, Slot.ClothOchre, float.NaN),
                ("Sacerdotisa", V(-30f, 171f), 90f, Slot.ClothWhite, acropolis),
                ("Cidadão", V(38f, 166f), 270f, Slot.ClothBlue, acropolis),
                ("Orador", V(PnyxCenter.x, PnyxCenter.y - 8.4f), 0f, Slot.ClothWhite, GroundY + PnyxHeight + 1f),
                ("Cidadão", V(-110f, 132f), 190f, Slot.ClothWhite, float.NaN),
                ("Cidadão", V(-121f, 133f), 165f, Slot.ClothOchre, float.NaN),
                ("Marinheiro", V(222f, 112f), 90f, Slot.ClothOchre, float.NaN),
                ("Marinheiro", V(220f, 123f), 60f, Slot.ClothBlue, float.NaN),
                ("Espartano", V(-40f, -180f), 90f, Slot.ClothRed, float.NaN),
                ("Espartano", V(-22f, -190f), 300f, Slot.ClothRed, float.NaN),
                ("Espartana", V(-58f, -174f), 180f, Slot.ClothOchre, float.NaN),
                ("Espartano", V(12f, -157f), 0f, Slot.ClothRed, float.NaN),
                ("Espartano", V(24f, -157f), 20f, Slot.ClothRed, float.NaN),
                // Villagers stand on the village roads, which houses never cover.
                ("Espartana", V(-30f, -94f), 150f, Slot.ClothWhite, float.NaN),
                ("Espartano", V(30f, -110.4f), 220f, Slot.ClothRed, float.NaN),
                ("Espartana", V(-104f, -153.6f), 45f, Slot.ClothBlue, float.NaN),
                ("Espartano", V(25f, -206.3f), 90f, Slot.ClothRed, float.NaN),
                ("Sacerdotisa", V(46f, -199f), 270f, Slot.ClothWhite, float.NaN),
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

        // ------------------------------------------------------------------ data assets

        private static Dictionary<string, PointOfInterestData> CreatePois()
        {
            var result = new Dictionary<string, PointOfInterestData>();
            foreach (var poi in GreeceContent.Pois)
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
            level.levelId = "greece";
            level.displayName = "Grécia Antiga: Atenas e Esparta";
            level.baseContext = GreeceContent.BaseContext; // the Navigator persona lives only in Atlas.Core.NavigatorPersona
            level.nodes = GreeceContent.Nodes();
            level.keyItems = Array.Empty<KeyItem>();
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

        // ------------------------------------------------------------------ materials and meshes

        private static Material[] CreatePalette()
        {
            var result = new Material[Slot.Count];
            result[Slot.Marble] = Lit("Marble", new Color(0.92f, 0.9f, 0.85f), 0.35f);
            result[Slot.Limestone] = Lit("Limestone", new Color(0.79f, 0.73f, 0.61f), 0.1f);
            result[Slot.Plaster] = Lit("Plaster", new Color(0.95f, 0.93f, 0.87f), 0.05f);
            result[Slot.Roof] = Lit("Terracotta Roof", new Color(0.7f, 0.36f, 0.22f), 0.15f);
            result[Slot.Wood] = Lit("Wood", new Color(0.45f, 0.31f, 0.19f), 0.1f);
            // Low metallic on purpose: the scene has no baked reflections, so fully metallic surfaces would look black.
            result[Slot.Bronze] = Lit("Bronze", new Color(0.62f, 0.42f, 0.2f), 0.45f, 0.35f);
            result[Slot.Blue] = Lit("Painted Blue", new Color(0.16f, 0.3f, 0.62f), 0.2f);
            result[Slot.Red] = Lit("Painted Red", new Color(0.66f, 0.16f, 0.1f), 0.2f);
            result[Slot.Dark] = Lit("Dark Opening", new Color(0.12f, 0.1f, 0.09f), 0f);
            result[Slot.Adobe] = Lit("Adobe", new Color(0.76f, 0.63f, 0.47f), 0.05f);
            result[Slot.ClothWhite] = Lit("Cloth White", new Color(0.93f, 0.91f, 0.84f), 0.1f);
            result[Slot.ClothRed] = Lit("Cloth Red", new Color(0.62f, 0.12f, 0.09f), 0.1f);
            result[Slot.ClothBlue] = Lit("Cloth Blue", new Color(0.2f, 0.33f, 0.55f), 0.1f);
            result[Slot.ClothOchre] = Lit("Cloth Ochre", new Color(0.8f, 0.6f, 0.25f), 0.1f);
            result[Slot.Gold] = Lit("Gold", new Color(0.95f, 0.75f, 0.3f), 0.55f, 0.4f);
            result[Slot.Paving] = Lit("Paving Stone", new Color(0.68f, 0.65f, 0.6f), 0.1f);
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
                Debug.LogWarning("[Greece] Vegetation shader not found; trees use URP Lit and lose their vertex colors.");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            return LoadOrCreateMaterial("Vegetation", shader, m =>
            {
                m.SetFloat("_WindStrength", 0.15f);
                m.SetFloat("_WindSpeed", 1.1f);
                m.SetFloat("_Translucency", 0.25f);
            });
        }

        private static Material LoadOrCreateMaterial(string name, Shader shader, Action<Material> setup)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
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

        /// <summary>
        /// Saves the mesh as an asset. An existing asset at the same path is overwritten in place, so its GUID
        /// (and the .meta file) stays the same across rebuilds. Use the returned mesh.
        /// </summary>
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

        /// <summary>Deletes generated meshes that this build did not produce (renamed or removed recipes).</summary>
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

        /// <summary>Yaw rotation that turns <paramref name="localAxis"/> towards <paramref name="target"/>.</summary>
        private static Quaternion Facing(Vector2 from, Vector2 target, Vector3 localAxis)
        {
            Vector2 d = target - from;
            return Quaternion.FromToRotation(localAxis, new Vector3(d.x, 0f, d.y).normalized);
        }

        private static bool InsideAthens(Vector2 p, float scale)
        {
            float dx = (p.x - AthensCenter.x) / (AthensRadii.x * scale), dz = (p.y - AthensCenter.y) / (AthensRadii.y * scale);
            return dx * dx + dz * dz <= 1f;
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
                Debug.LogWarning($"[Greece] '{property}' not found on {target.GetType().Name}.");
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
            if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("Building Greece scene", step, value);
        }
    }
}
