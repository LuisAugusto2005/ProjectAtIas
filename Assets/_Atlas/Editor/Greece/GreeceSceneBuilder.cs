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
    /// Generates the Ancient Greece level. Shape (unlike Japan's south-facing valley): an hourglass of land between a
    /// gulf to the west and mountains to the east. The player arrives at the narrow waist (the crossroads); Athens and
    /// its Long Walls down to the harbour of Piraeus fill the plain to the north, Sparta's villages the Eurotas valley
    /// to the south under the Taygetus range, and the boss arena (disarmed) stands on a mesa east of the crossroads.
    /// Menu: Atlas > Greece > Build Greece Scene.
    /// Batch: -executeMethod Atlas.EditorTools.Greece.GreeceSceneBuilder.BuildBatch
    /// The scene, terrain and meshes are regenerated on every build. Materials, terrain layers, POIs, dialogues and the
    /// LevelDefinition are created only when missing, so Inspector edits to them survive a rebuild.
    /// </summary>
    public static partial class GreeceSceneBuilder
    {
        public const string ScenePath = "Assets/_Atlas/CulturalScenes/Greece.unity";
        private const string Root = "Assets/_Atlas/Environment/Greece";
        private const string MeshFolder = Root + "/Meshes";
        private const string MaterialFolder = Root + "/Materials";
        private const string TerrainFolder = Root + "/Terrain";
        private const string TextureFolder = Root + "/Textures";
        private const string PoiFolder = Root + "/POI";
        private const string DialogueFolder = Root + "/Dialogue";
        private const string LevelPath = "Assets/_Atlas/Levels/Greece.asset";
        private const string PlayerPrefabPath = "Assets/_Atlas/Prefabs/Player.prefab";
        private const string NavigatorPrefabPath = "Assets/_Atlas/Prefabs/Navig.prefab";
        private const string CameraIntroPath = "Assets/_Atlas/Models/Camera/CameraIntro.controller";
        private const string CharacterModelPath = "Assets/_Atlas/Models/Player/Placeholder/_CharacterCubeGuy.fbx";
        private const string IdleControllerPath = "Assets/_Atlas/Dialogue/GuideIdle.controller";
        private const string TerrainMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat";
        private const string SharedTextureFolder = "Assets/_Atlas/Environment/Mesopotamia/Textures";

        // The camera intro clip (Models/Camera/Intro.anim) keys absolute positions around the Mesopotamia spawn,
        // so the player starts at the same point and the world is built around it.
        private const float GroundY = -1.02f;
        private static readonly Vector3 Spawn = new Vector3(0.49192f, GroundY, -1.259f);
        private const float SeaLevel = GroundY - 1.2f;
        private const float SeaFloor = -7f;

        // Playable area: x within +-MapHalfX, z between MapSouth and MapNorth (barriers). The terrain is 860 m square;
        // past the barriers the ranges keep rising into a backdrop of peaks, so the edge of the world never shows.
        private const float MapHalfX = 250f, MapNorth = 280f, MapSouth = -280f;
        private const float TerrainSize = 860f, TerrainHeight = 220f, TerrainBase = 24f;
        private const int HeightRes = 1025, AlphaRes = 512;
        private static readonly Vector3 TerrainOrigin = new Vector3(-TerrainSize * 0.5f, GroundY - TerrainBase, -TerrainSize * 0.5f);

        // West coast from south to north, land on its east side (and south of the first stretch, where the Taygetus
        // range meets the sea). The z values only grow, so CoastXAt can interpolate. The gulf comes in closest to the
        // crossroads at the harbour of Piraeus.
        private static readonly Vector2[] Coast =
        {
            V(-480f, -170f), V(-330f, -150f), V(-240f, -125f), V(-185f, -100f), V(-150f, -72f), V(-130f, -45f), V(-120f, -18f),
            V(-114f, 5f), V(-112f, 28f), V(-113f, 52f), V(-118f, 72f), V(-130f, 92f), V(-142f, 115f), V(-150f, 145f), V(-152f, 175f),
            V(-148f, 210f), V(-146f, 245f), V(-152f, 280f), V(-170f, 340f), V(-200f, 410f), V(-240f, 480f),
        };

        // ------------------------------------------------------------------ Athens
        // City walls: a superellipse (fuller than an ellipse, so the corners hold the agora and the Pnyx).
        private static readonly Vector2 AthensCenter = new Vector2(5f, 168f), AthensRadii = new Vector2(112f, 90f);
        private const float AthensPower = 2.5f;
        // The Acropolis: a flat-topped rock with cliffs all round, a scree slope below them, walls on the rim.
        private static readonly Vector2 AcroCenter = new Vector2(22f, 170f), AcroRadii = new Vector2(42f, 23f);
        private const float AcroHeight = 16f, AcroPower = 4f;
        // Monumental stair up the west side (4 flights of 20 steps), ending at the gateway (Propylaea).
        private const float AcroStairStartX = -66f, AcroStairHalfWidth = 4f;
        private static float AcroStairEndX => AcroCenter.x - AcroRadii.x;
        // On the south slope, low enough that carving the seats never reaches the plateau.
        private static readonly Vector2 TheaterCenter = new Vector2(44f, 116f);
        private const float OrchestraRadius = 8.5f, RowStart = 10f, RowDepth = 0.9f, RowRise = 0.4f, ArcStart = -12f, ArcEnd = 192f;
        private const int Rows = 16;
        private static readonly Vector2 AgoraCenter = new Vector2(-34f, 222f), AgoraSize = new Vector2(42f, 24f);
        private static readonly Vector2 StoaCenter = new Vector2(-34f, 203.5f), TholosCenter = new Vector2(-2f, 222f);
        private static readonly Vector2 PnyxCenter = new Vector2(-40f, 132f);
        private const float PnyxRadius = 12f, PnyxFalloff = 26f, PnyxHeight = 3.5f;
        private const float WallHeight = 5f, GateHalfWidth = 4.5f, GateClear = 10.5f;
        // Gates on the south wall: the road from the crossroads, and further west the one between the Long Walls.
        private static readonly Vector2 SouthGate = new Vector2(2f, 78f), LongWallsGate = new Vector2(-45f, 83f);

        // Piraeus: piers into the gulf with a market stoa on the quay behind them, ship sheds south of the piers,
        // warehouses north of them, and a small grid of streets inland.
        private static readonly float[] PierZ = { -26f, -16f, -6f };
        private const float PierLength = 24f;
        private static readonly float[] ShedZ = { -40f, -48f };
        private static readonly Vector2 HarborStoa = new Vector2(-106f, -16f);
        private const float HarborStoaLength = 26f;
        private static readonly Rect PiraeusTown = new Rect(-96f, -50f, 32f, 70f);
        // The Long Walls: two parallel walls from the gate down to the harbour town.
        private static readonly Vector2 LongWallsEnd = new Vector2(-90f, 34f);
        private const float LongWallsHalf = 13f;

        // ------------------------------------------------------------------ Sparta
        private static readonly Vector2 SpartaAcroCenter = new Vector2(-52f, -196f);
        private const float SpartaAcroRadius = 15f, SpartaAcroFalloff = 36f, SpartaAcroHeight = 7f;
        private static readonly Vector2 AgogeCenter = new Vector2(-14f, -144f), AgogeSize = new Vector2(56f, 28f);
        private static readonly Vector2 MessHallCenter = new Vector2(40f, -120f);
        private static readonly Vector2 ArtemisCenter = new Vector2(58f, -172f);
        private static readonly Vector2 SpartaSquare = new Vector2(12f, -178f);
        private static readonly (string name, Vector2 center)[] Villages =
        {
            ("Pitane", new Vector2(-60f, -95f)), ("Cinosura", new Vector2(-95f, -135f)),
            ("Mesoa", new Vector2(0f, -232f)), ("Limnai", new Vector2(52f, -218f)),
        };

        // ------------------------------------------------------------------ boss arena
        // Ruined temple platform on a flat-topped mountain east of the crossroads, reached by a long straight stair
        // (6 flights of 20 steps) climbing a ridge that runs out from its west face.
        private static readonly Vector2 ArenaCenter = new Vector2(186f, -6f), ArenaRadii = new Vector2(38f, 25f);
        private const float ArenaHeight = 24f, ArenaFalloff = 1.6f;
        private const int ArenaFlights = 6, ArenaStepsPerFlight = 20; // 6 x 20 x 0.2 m = ArenaHeight
        private const float ArenaStepRise = 0.2f, ArenaStepTread = 0.42f, ArenaStairHalfWidth = 2.5f, ArenaLanding = 3f, ArenaEntrance = 4f;
        private static readonly Vector2 ArenaPlatformSize = new Vector2(52f, 26f);
        private static float ArenaEdgeX => ArenaCenter.x - ArenaRadii.x;
        private static float ArenaStairZ => ArenaCenter.y;
        private static float ArenaStairStartX => ArenaEdgeX - (ArenaFlights * ArenaStepsPerFlight * ArenaStepTread + (ArenaFlights - 1) * ArenaLanding);

        // The Eurotas comes out of the eastern mountains south of the arena mesa and runs south past Sparta.
        private static readonly Vector2[] RiverControl =
        {
            V(440f, -52f), V(350f, -55f), V(270f, -62f), V(205f, -70f), V(160f, -84f), V(124f, -104f), V(102f, -132f),
            V(92f, -168f), V(90f, -205f), V(95f, -240f), V(102f, -280f), V(108f, -340f), V(100f, -460f),
        };

        private static readonly Vector2[][] Roads =
        {
            // 0: crossroads -> Athens south gate -> junction below the theater.
            new[] { V(0.5f, 4f), V(0.5f, 40f), V(1.5f, 66f), V(2f, 78f), V(2f, 92f), V(8f, 100f) },
            // 1: junction -> west, below the Pnyx.
            new[] { V(8f, 100f), V(-20f, 104f), V(-50f, 100f) },
            // 2: Long Walls gate -> past the Pnyx -> foot of the Acropolis stair.
            new[] { LongWallsGate, V(-50f, 100f), V(-62f, 118f), V(-70f, 145f), V(-72f, 170f) },
            // 3: stair foot -> agora.
            new[] { V(-72f, 170f), V(-66f, 190f), V(-58f, 212f) },
            // 4: ring road east and north round the Acropolis to the agora.
            new[] { V(8f, 100f), V(32f, 90f), V(66f, 94f), V(90f, 120f), V(98f, 160f), V(90f, 198f), V(62f, 222f), V(28f, 236f), V(-4f, 246f), V(-13f, 236f) },
            // 5: between the Long Walls down to Piraeus, along the harbour town to the ship sheds.
            new[] { LongWallsGate, V(-58f, 69f), V(-75f, 51f), V(-90f, 34f), V(-94f, 14f), V(-96f, -4f), V(-96f, -38f), V(-104f, -44f) },
            // 6: crossroads -> Piraeus.
            new[] { V(-5f, 0f), V(-40f, -4f), V(-66f, -6f), V(-96f, -6f) },
            // 7: crossroads -> arena stair (east).
            new[] { V(5f, -2f), V(40f, -5f), V(77f, -6f) },
            // 8: crossroads -> Sparta, past the training ground to the village square.
            new[] { V(0.5f, -6f), V(0f, -50f), V(2f, -100f), V(24f, -126f), V(24f, -160f), V(12f, -178f) },
            // 9: to Pitane.  10: to the mess hall.
            new[] { V(2f, -100f), V(-30f, -100f), V(-60f, -95f) },
            new[] { V(2f, -100f), V(40f, -103f), V(60f, -110f) },
            // 11: square -> sanctuary of Artemis Orthia by the river.  12: square -> Sparta's acropolis.
            new[] { V(12f, -178f), V(36f, -188f), V(58f, -190f), V(72f, -182f) },
            new[] { V(12f, -178f), V(-14f, -190f), V(-34f, -196f) },
            // 13: to Mesoa.  14: to Limnai.  15: Pitane -> Cinosura.
            new[] { V(12f, -178f), V(6f, -208f), V(0f, -232f) },
            new[] { V(36f, -188f), V(46f, -205f), V(52f, -218f) },
            new[] { V(-60f, -95f), V(-80f, -112f), V(-95f, -135f) },
            // 16: Piraeus, out onto the quay north of the stoa.  17, 18: cross streets of the harbour town.
            new[] { V(-96f, 3f), V(-116f, 3f) },
            new[] { V(-80f, -6f), V(-80f, -46f) },
            new[] { V(-96f, -28f), V(-64f, -28f) },
            // 19, 20: Athens, side streets from the ring road and the stair foot (they get houses).
            new[] { V(98f, 160f), V(108f, 172f) },
            new[] { V(-72f, 170f), V(-96f, 196f) },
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
            const int flights = 4, steps = 20;
            const float tread = 0.42f, rise = 0.2f, landing = 3f;
            float zMin = AcroCenter.y - AcroStairHalfWidth, zMax = AcroCenter.y + AcroStairHalfWidth;
            var pieces = new List<StairPiece>();
            float x = AcroStairStartX, y = 0f;
            for (int f = 0; f < flights; f++)
            {
                float run = steps * tread;
                pieces.Add(new StairPiece { min = V(x, zMin), max = V(x + run, zMax), y0 = y, rise = steps * rise, steps = steps, alongX = true, wallMask = 4 | 8 });
                x += run;
                y += steps * rise;
                float length = f < flights - 1 ? landing : AcroStairEndX - x; // the last landing reaches the plateau
                pieces.Add(new StairPiece { min = V(x, zMin), max = V(x + length, zMax), y0 = y, alongX = true, wallMask = 4 | 8 });
                x += length;
            }
            return pieces.ToArray();
        }

        private static StairPiece[] BuildArenaStair()
        {
            float run = ArenaStepsPerFlight * ArenaStepTread, rise = ArenaStepsPerFlight * ArenaStepRise;
            float zMin = ArenaStairZ - ArenaStairHalfWidth, zMax = ArenaStairZ + ArenaStairHalfWidth;
            float x = ArenaStairStartX, y = 0f;
            var pieces = new List<StairPiece>
            {
                new StairPiece { min = V(x - ArenaEntrance, zMin), max = V(x, zMax), y0 = 0f, alongX = true, wallMask = 4 | 8 },
            };
            for (int f = 0; f < ArenaFlights; f++)
            {
                pieces.Add(new StairPiece { min = V(x, zMin), max = V(x + run, zMax), y0 = y, rise = rise, steps = ArenaStepsPerFlight, alongX = true, wallMask = 4 | 8 });
                x += run;
                y += rise;
                // The last landing runs onto the plateau.
                float length = f < ArenaFlights - 1 ? ArenaLanding : ArenaEdgeX + 3f - x;
                pieces.Add(new StairPiece { min = V(x, zMin), max = V(x + length, zMax), y0 = y, alongX = true, wallMask = 4 | 8 });
                x += length;
            }
            return pieces.ToArray();
        }

        private static Material[] palette;
        private static Material vegetationMaterial;
        private static Terrain terrain;
        private static List<Vector2> riverPath;
        private static float[,] riverDistance, coastDistance;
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
                foreach (var folder in new[] { MeshFolder, MaterialFolder, TerrainFolder, TextureFolder, PoiFolder, DialogueFolder })
                    EnsureFolder(folder);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                palette = CreatePalette();
                vegetationMaterial = CreateVegetationMaterial();

                Progress("Sculpting terrain", 0.08f);
                riverPath = Densify(RiverControl, 3f);
                riverDistance = BuildRiverDistance();
                coastDistance = BuildCoastDistance();
                var world = new GameObject("Grécia").transform;
                terrain = BuildTerrain(world);
                // The player, the Navigator and the camera intro clip use fixed heights around the spawn.
                float spawnGround = terrain.SampleHeight(Spawn) + TerrainOrigin.y;
                if (Mathf.Abs(spawnGround - GroundY) > 0.2f)
                    Debug.LogError($"[Greece] Terrain at the spawn is at {spawnGround:F2} m, expected {GroundY:F2} m.");

                Progress("Sky, light and water", 0.3f);
                SetupEnvironment();
                BuildWater(world);
                BuildMapLimits(world);

                Progress("Athens", 0.38f);
                BuildAthens(world);
                Progress("Piraeus", 0.5f);
                BuildPiraeus(world);
                Progress("Sparta", 0.56f);
                BuildSparta(world);
                Progress("Boss arena", 0.62f);
                BuildArena(world);
                Progress("Countryside", 0.66f);
                BuildCrossroads(world);
                BuildFarmland(world);
                BuildRoadside(world);
                BuildCountryside(world);
                BuildGroundCover(world);
                Progress("Particles", 0.8f);
                BuildVisuals(world);

                Progress("Level data", 0.85f);
                var pois = CreatePois();
                var level = LoadOrCreate<LevelDefinition>(LevelPath, FillLevel);
                // Items, nodes, quests, recap, dialogues and POI facts come from code (GreeceNarrative), like Japan's:
                // the level asset is only created when missing, and these rewrite its content every build.
                GreeceItemSetup.SetupItems();
                GreeceNarrative.WriteDialogues();
                GreeceItemSetup.SyncPoiFacts();
                var potter = AssetDatabase.LoadAssetAtPath<DialogueAsset>(DialogueFolder + "/Potter.asset");
                var spartanGirl = AssetDatabase.LoadAssetAtPath<DialogueAsset>(DialogueFolder + "/Spartan Girl.asset");

                Progress("Player, Navigator and NPCs", 0.9f);
                SetupPlayerAndSystems(level);
                BuildPoiTriggers(world, pois);
                BuildNpcs(world, potter, spartanGirl);
                // The Greek outfit with its own humanoid Animator (see PlayerCharacterVisual).
                PlayerVisualSetup.UseGreekModel();
                // Last, because it finds the player's spear, the terrain colliders and the arena the steps above made.
                NarrativeSetup.Setup();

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
                coastDistance = null;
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
                    float h = Height(x, z, riverDistance[zi, xi], coastDistance[zi, xi]);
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
            result.heightmapPixelError = 4f;
            result.basemapDistance = 650f;
            result.drawInstanced = true;
            return result;
        }

        /// <summary>Terrain height in meters relative to the plains (GroundY).</summary>
        private static float Height(float x, float z, float riverD, float coastD)
        {
            var p = new Vector2(x, z);
            float noise = (Mathf.PerlinNoise(x * 0.011f + 31.7f, z * 0.011f + 12.3f) - 0.5f) * 1.5f
                          + (Mathf.PerlinNoise(x * 0.043f + 5.1f, z * 0.043f + 77.9f) - 0.5f) * 0.4f;
            // Gentle rolling ground, never deep enough to dip under the sea plane that spans the whole map.
            float h = Mathf.Max(noise * 2.6f, -0.5f);
            h *= Ramp(14f, 26f, Vector2.Distance(p, V(Spawn.x, Spawn.z)));
            h *= Ramp(0.9f, 1.02f, AthensDistance(p));                       // the city is flat inside its walls
            h *= RectRamp(p, PiraeusTown.center, PiraeusTown.size * 0.5f, 8f);
            foreach (var village in Villages) h *= Ramp(24f, 34f, Vector2.Distance(p, village.center));
            h *= RectRamp(p, AgogeCenter, AgogeSize * 0.5f + V(3f, 3f), 8f);
            h *= RectRamp(p, MessHallCenter, V(14f, 10f), 8f);
            h *= RectRamp(p, ArtemisCenter + V(8f, 0f), V(20f, 14f), 8f);
            h *= Ramp(10f, 18f, Vector2.Distance(p, SpartaSquare));
            h *= Ramp(7f, 14f, Vector2.Distance(p, (ArenaStair[0].min + ArenaStair[0].max) * 0.5f));
            h *= FieldFlatten(p);

            // Mountains: the Taygetus (tallest) behind Sparta down to the sea, low hills north of Athens, the ranges
            // of the east side (cut by the Eurotas gorge) and a ridge closing the south.
            float ridge = Mathf.PerlinNoise(x * 0.009f + 3.3f, z * 0.009f + 9.1f);
            float ridgeDetail = Mathf.PerlinNoise(x * 0.03f + 40f, z * 0.03f + 2f);
            // Sharp crests and gullies, so the slopes read as rock and scrub, not as smooth dunes.
            float crests = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.012f + 7f, z * 0.012f + 3f) * 2f - 1f);
            // The Taygetus rises a little back from the shore, so its foot meets the sea in a slope, not a sheer wall.
            float taygetus = Ramp(-112f, -215f, x) * Ramp(-52f, -120f, z) * Ramp(6f, 70f, coastD) * 1.1f;
            float north = Ramp(270f, 340f, z) * 0.5f;
            // East side: the Hymettus-like hills, closer to the river behind Sparta.
            float east = Ramp(Mathf.Lerp(138f, 122f, Ramp(-50f, -90f, z)), 215f, x);
            float south = Ramp(-258f, -320f, z) * 0.85f;
            float mountain = Mathf.Max(Mathf.Max(taygetus, north), Mathf.Max(east, south));
            // A valley in the east range round the arena mesa, so it stands out against the peaks behind it.
            mountain *= Mathf.Lerp(0.15f, 1f, Ramp(1.3f, 3.2f, ArenaDistance(p)));
            h += mountain * (26f + 52f * ridge + 10f * ridgeDetail + 9f * crests * crests);
            // Past the barriers: a backdrop of tall peaks (lower to the north, behind Athens), a little lower again at
            // the very edge of the terrain so the skyline seen from inside is always a crest, never the cut edge.
            float outE = (x - MapHalfX) / (TerrainSize * 0.5f - MapHalfX), outW = (-x - MapHalfX) / (TerrainSize * 0.5f - MapHalfX);
            float outN = (z - MapNorth) / (TerrainSize * 0.5f - MapNorth), outS = (MapSouth - z) / (TerrainSize * 0.5f + MapSouth);
            float sides = Ramp(-0.06f, 0.55f, Mathf.Max(Mathf.Max(outE, outW), outS)) * Ramp(6f, 60f, coastD);
            float back = Ramp(-0.06f, 0.55f, outN) * 0.45f * Ramp(6f, 60f, coastD);
            float peaks = Mathf.PerlinNoise(x * 0.006f + 31f, z * 0.006f + 5f);
            float edge = 1f - 0.25f * Ramp(0.75f, 1f, Mathf.Max(Mathf.Max(outE, outW), Mathf.Max(outN, outS)));
            h += Mathf.Max(sides, back) * (34f + 66f * peaks + 12f * crests) * edge;

            h = Mathf.Max(h, AcropolisHeight(x, z));
            h = Mathf.Max(h, Mound(p, PnyxCenter, PnyxRadius, PnyxFalloff, PnyxHeight));
            h = Mathf.Max(h, Mound(p, SpartaAcroCenter, SpartaAcroRadius, SpartaAcroFalloff, SpartaAcroHeight));
            h = Mathf.Max(h, ArenaTerrain(p));
            // The agora and the stoa south of it sit on level ground, even where the Acropolis scree reaches them.
            h = Mathf.Lerp(Mathf.Min(h, 0.2f), h, RectRamp(p, V(AgoraCenter.x, 216f), V(28f, 20f), 8f));
            h = Mathf.Lerp(Mathf.Min(h, 0.2f), h, Ramp(11f, 16f, Vector2.Distance(p, TholosCenter)));

            // Beaches slope gently into the sea; at Piraeus the quay ends in a stone wall, level right up to the water.
            float harbor = 1f - RectRamp(p, V(-137.5f, -15f), V(37.5f, 37f), 10f);
            if (coastD > 0f) h = Mathf.Lerp(h, Mathf.Max(h, 0.05f), harbor);
            h = Mathf.Lerp(h, SeaFloor, Mathf.Lerp(Ramp(4f, -22f, coastD), Ramp(0.4f, -3f, coastD), harbor));

            if (riverD < 120f)
            {
                float profile = riverD < 4.5f ? -2.2f : Mathf.Lerp(-2.2f, 0f, Ramp(4.5f, 10f, riverD));
                float widen = Mathf.Min(Mathf.Max(h, 0f) * 0.6f, 50f);
                h = Mathf.Lerp(Mathf.Min(h, profile), h, Ramp(10f, 10f + widen + 0.01f, riverD));
            }
            h = Mathf.Max(h, TheaterBank(p));
            h = CarveTheater(x, z, h);
            return CarveStairs(p, h);
        }

        /// <summary>
        /// The slope the theater is built into: rising with the rows of seats and dying away behind them, so the
        /// seating sits in the hillside instead of standing on the plain behind a curved wall.
        /// </summary>
        private static float TheaterBank(Vector2 p)
        {
            float dx = p.x - TheaterCenter.x, dz = p.y - TheaterCenter.y;
            float r = Mathf.Sqrt(dx * dx + dz * dz), outer = RowStart + Rows * RowDepth;
            if (r < RowStart || r > outer + 14f) return float.MinValue;
            float angle = Mathf.Atan2(dz, dx) * Mathf.Rad2Deg;
            if (angle < ArcStart - 90f) angle += 360f;
            float beyondArc = Mathf.Max(Mathf.Max(ArcStart - angle, angle - ArcEnd), 0f);
            float top = Rows * RowRise;
            float bank = r <= outer ? Mathf.Min((r - RowStart) / RowDepth * RowRise, top) : top * (1f - Ramp(outer, outer + 14f, r));
            return bank * (1f - Ramp(0f, 25f, beyondArc)) - 0.15f;
        }

        private static bool InHarbor(Vector2 p) => p.y > -52f && p.y < 22f && p.x < -100f && p.x > -175f;

        private static float AcropolisHeight(float x, float z)
        {
            float d = AcroDistance(new Vector2(x, z));
            if (d > 1.7f) return float.MinValue;
            // Plateau, then cliffs dropping 60 % of the height within a few meters, then the scree slope.
            float hill = AcroHeight * Mathf.Lerp(1f, 0.4f, Ramp(1f, 1.14f, d)) * (1f - Ramp(1.14f, 1.55f, d));
            float crags = (Mathf.PerlinNoise(x * 0.11f + 8f, z * 0.11f + 3f) - 0.5f) * 4f + (Mathf.PerlinNoise(x * 0.3f, z * 0.3f) - 0.5f) * 1.2f;
            hill += crags * Mathf.Clamp01(1f - Mathf.Abs(d - 1.12f) / 0.1f);
            // Broad spur on the west side that carries the monumental stair up to the gateway.
            float topLanding = AcropolisStair[AcropolisStair.Length - 1].min.x;
            if (x <= AcroStairEndX + 2f && x > AcroStairStartX - 12f)
            {
                float profile = AcroHeight * Mathf.Clamp01((x - AcroStairStartX) / (topLanding - AcroStairStartX));
                float shoulders = 1f - Ramp(AcroStairHalfWidth + 1.5f, AcroStairHalfWidth + 14f, Mathf.Abs(z - AcroCenter.y));
                hill = Mathf.Max(hill, profile * shoulders);
            }
            return hill;
        }

        /// <summary>Flat-topped mountain of the boss arena with ragged cliffs, and the ridge that carries the stair up its west side.</summary>
        private static float ArenaTerrain(Vector2 p)
        {
            float d = ArenaDistance(p);
            if (d > 2.4f) return float.MinValue;
            // The outline is irregular below the rim; the plateau itself stays a clean oval for the ruins.
            float warp = 1f + (Mathf.PerlinNoise(p.x * 0.045f + 5f, p.y * 0.045f + 9f) - 0.5f) * 0.26f * Ramp(0.92f, 1.05f, d);
            float dw = d * warp;
            float mesa = ArenaHeight * (1f - Ramp(1f, ArenaFalloff, dw));
            float rocks = (Mathf.PerlinNoise(p.x * 0.08f + 21f, p.y * 0.08f + 5f) - 0.5f) * 6f + (Mathf.PerlinNoise(p.x * 0.25f, p.y * 0.25f + 40f) - 0.5f) * 2f;
            mesa += rocks * Mathf.Clamp01(1f - Mathf.Abs(dw - 1.3f) / 0.3f);
            float start = ArenaStair[1].min.x, topLanding = ArenaStair[ArenaStair.Length - 1].min.x;
            if (p.x <= ArenaEdgeX + 3f && p.x > start - 16f)
            {
                float profile = ArenaHeight * Mathf.Clamp01((p.x - start) / (topLanding - start));
                float shoulders = 1f - Ramp(ArenaStairHalfWidth + 1.5f, ArenaStairHalfWidth + 14f, Mathf.Abs(p.y - ArenaStairZ));
                mesa = Mathf.Max(mesa, profile * shoulders);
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

        private static float Mound(Vector2 p, Vector2 center, float radius, float falloff, float height) =>
            height * (1f - Ramp(radius, falloff, Vector2.Distance(p, center)));

        /// <summary>Normalized superellipse distance from the Acropolis plateau (1 at the rim).</summary>
        private static float AcroDistance(Vector2 p)
        {
            float dx = Mathf.Abs(p.x - AcroCenter.x) / AcroRadii.x, dz = Mathf.Abs(p.y - AcroCenter.y) / AcroRadii.y;
            return Mathf.Pow(Mathf.Pow(dx, AcroPower) + Mathf.Pow(dz, AcroPower), 1f / AcroPower);
        }

        /// <summary>Normalized superellipse distance from the line of the city walls (1 on the walls).</summary>
        private static float AthensDistance(Vector2 p)
        {
            float dx = Mathf.Abs(p.x - AthensCenter.x) / AthensRadii.x, dz = Mathf.Abs(p.y - AthensCenter.y) / AthensRadii.y;
            return Mathf.Pow(Mathf.Pow(dx, AthensPower) + Mathf.Pow(dz, AthensPower), 1f / AthensPower);
        }

        private static bool InsideAthens(Vector2 p, float scale) => AthensDistance(p) <= scale;

        /// <summary>Point on the superellipse of the given center, radii and power at parameter angle <paramref name="t"/>.</summary>
        private static Vector2 SuperPoint(Vector2 center, Vector2 radii, float power, float t)
        {
            float c = Mathf.Cos(t), s = Mathf.Sin(t), e = 2f / power;
            return center + new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * radii.x, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * radii.y);
        }

        /// <summary>Points every <paramref name="spacing"/> m along a closed superellipse.</summary>
        private static List<Vector2> SuperOutline(Vector2 center, Vector2 radii, float power, float spacing)
        {
            var fine = new List<Vector2>();
            for (int i = 0; i < 4000; i++) fine.Add(SuperPoint(center, radii, power, i * Mathf.PI * 2f / 4000f));
            var result = new List<Vector2> { fine[0] };
            float walked = 0f;
            for (int i = 1; i <= fine.Count; i++)
            {
                walked += Vector2.Distance(fine[i - 1], fine[i % fine.Count]);
                if (walked >= spacing && i < fine.Count) { result.Add(fine[i]); walked = 0f; }
            }
            return result;
        }

        /// <summary>X of the west coast at <paramref name="z"/> (the coast's z only grows).</summary>
        private static float CoastXAt(float z)
        {
            for (int i = 0; i < Coast.Length - 1; i++)
                if (z >= Coast[i].y && z <= Coast[i + 1].y)
                    return Mathf.Lerp(Coast[i].x, Coast[i + 1].x, (z - Coast[i].y) / (Coast[i + 1].y - Coast[i].y));
            return Coast[0].x;
        }

        /// <summary>Signed distance to the coastline: positive on land, negative at sea.</summary>
        private static float CoastDistance(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Coast.Length - 1; i++) best = Mathf.Min(best, DistanceToSegment(p, Coast[i], Coast[i + 1]));
            return OnLand(p) ? best : -best;
        }

        /// <summary>Point in the land polygon: the coastline closed far to the east and the south.</summary>
        private static bool OnLand(Vector2 p)
        {
            int n = Coast.Length + 3;
            Vector2 Vertex(int i) => i < Coast.Length ? Coast[i]
                : i == Coast.Length ? V(3000f, Coast[Coast.Length - 1].y)
                : i == Coast.Length + 1 ? V(3000f, -3000f) : V(Coast[0].x, -3000f);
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

        // Layers: 0 meadow, 1 earth (roads, yards), 2 limestone, 3 beach, 4 scrub (maquis on the hills),
        // 5 gravel (paved and trodden public places), 6 field (ploughed earth and stubble).
        private static TerrainLayer[] CreateTerrainLayers()
        {
            var limestone = Mesopotamia.MesopotamiaTextures.GetOrCreate($"{TextureFolder}/Limestone.png", LimestoneTexture);
            return new[]
            {
                Layer("Greece Meadow", Shared("Terrain Grass"), 6f, new Color(1.08f, 1.02f, 0.7f)),
                Layer("Greece Earth", Shared("Terrain Earth"), 5f, new Color(1.18f, 0.96f, 0.8f)),
                Layer("Greece Limestone", limestone, 7f, Color.white),
                Layer("Greece Beach", Shared("Terrain Sand"), 8f, new Color(1.06f, 1.02f, 0.94f)),
                Layer("Greece Scrub", Shared("Terrain Grass"), 7f, new Color(0.62f, 0.72f, 0.46f)),
                Layer("Greece Gravel", Shared("Terrain Sand"), 4f, new Color(0.96f, 0.95f, 0.9f)),
                Layer("Greece Field", Shared("Terrain Earth"), 4f, new Color(1.32f, 1.12f, 0.72f)),
            };
        }

        private static Texture2D Shared(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedTextureFolder}/{name}.png");

        private static TerrainLayer Layer(string name, Texture2D texture, float tile, Color tint)
        {
            string path = $"{TerrainFolder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer != null) return layer;
            layer = new TerrainLayer
            {
                diffuseTexture = texture,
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
                float acro = AcroDistance(p);

                // Bare limestone on cliffs, crags and the high peaks; the Acropolis rim is rock all round.
                float rock = Mathf.Max(Ramp(36f, 50f, steep), Ramp(80f, 125f, h) * Ramp(22f, 32f, steep));
                rock = Mathf.Max(rock, Ramp(0.99f, 1.03f, acro) * (1f - Ramp(1.2f, 1.3f, acro)));
                float patch = Mathf.PerlinNoise(p.x * 0.025f + 3f, p.y * 0.025f + 17f);
                float scrub = Ramp(3f, 12f, h) * Mathf.Lerp(0.7f, 1f, patch);
                scrub = Mathf.Max(scrub, 0.35f * Ramp(0.6f, 0.75f, patch)); // dark patches on the plain too
                float sand = Mathf.Max(1f - Ramp(5f, 12f, CoastDistanceAt(p)), 1f - Ramp(9f, 13f, RiverDistanceAt(p)));
                if (InHarbor(p)) sand *= 0.3f;
                float gravel = 1f - Ramp(0.97f, 0.99f, acro);
                gravel = Mathf.Max(gravel, 1f - RectRamp(p, AgoraCenter, AgoraSize * 0.5f, 2f));
                gravel = Mathf.Max(gravel, 1f - Ramp(OrchestraRadius, OrchestraRadius + 1f, Vector2.Distance(p, TheaterCenter)));
                gravel = Mathf.Max(gravel, 0.8f * (1f - Ramp(PnyxRadius - 2f, PnyxRadius, Vector2.Distance(p, PnyxCenter))));
                gravel = Mathf.Max(gravel, 0.85f * (1f - Ramp(0.95f, 1f, ArenaDistance(p))));
                gravel = Mathf.Max(gravel, 0.8f * (1f - Ramp(8f, 10f, Vector2.Distance(p, SpartaSquare))));
                gravel = Mathf.Max(gravel, InHarbor(p) && CoastDistanceAt(p) > 0f && p.x < HarborStoa.x - 4f ? 0.9f : 0f);
                float field = InField(p) ? 1f : 0f;
                float path = 1f - Ramp(2.6f, 4.4f, RoadDistance(p));
                path = Mathf.Max(path, 1f - Ramp(8f, 11f, Vector2.Distance(p, V(Spawn.x, Spawn.z))));
                path = Mathf.Max(path, 1f - RectRamp(p, AgogeCenter, AgogeSize * 0.5f, 3f));
                path = Mathf.Max(path, 0.55f * (1f - Ramp(0.86f, 0.95f, AthensDistance(p))));
                path = Mathf.Max(path, 0.6f * (1f - RectRamp(p, PiraeusTown.center, PiraeusTown.size * 0.5f, 4f)));
                foreach (var village in Villages)
                    path = Mathf.Max(path, 0.6f * (1f - Ramp(10f, 18f, Vector2.Distance(p, village.center))));
                foreach (var farm in Farmsteads)
                    path = Mathf.Max(path, 0.7f * (1f - Ramp(6f, 10f, Vector2.Distance(p, farm.p))));
                float earth = 0.45f * Ramp(0.6f, 0.76f, Mathf.PerlinNoise(p.x * 0.03f + 7f, p.y * 0.03f + 13f));

                float rest = 1f - rock;
                float sandW = rest * sand;
                rest -= sandW;
                float gravelW = rest * gravel;
                rest -= gravelW;
                float fieldW = rest * field;
                rest -= fieldW;
                float pathW = rest * Mathf.Max(path, earth * (1f - scrub));
                rest -= pathW;
                float scrubW = rest * scrub;
                maps[zi, xi, 0] = rest - scrubW;
                maps[zi, xi, 1] = pathW;
                maps[zi, xi, 2] = rock;
                maps[zi, xi, 3] = sandW;
                maps[zi, xi, 4] = scrubW;
                maps[zi, xi, 5] = gravelW;
                maps[zi, xi, 6] = fieldW;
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
            sun.intensity = 1.65f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunObject.transform.rotation = Quaternion.Euler(50f, 20f, 0f); // from the south: lights the Acropolis seen from the crossroads
            sun.GetUniversalAdditionalLightData();
            RenderSettings.sun = sun;

            var skyShader = Shader.Find("Atlas/Mesopotamia/Stylized Sky");
            if (skyShader != null)
            {
                RenderSettings.skybox = LoadOrCreateMaterial("Greece Sky", skyShader, m =>
                {
                    m.SetColor("_ZenithColor", new Color(0.16f, 0.38f, 0.78f));
                    m.SetColor("_MidColor", new Color(0.45f, 0.68f, 0.92f));
                    m.SetColor("_HorizonColor", new Color(0.82f, 0.88f, 0.93f));
                    m.SetColor("_GroundColor", new Color(0.55f, 0.6f, 0.62f));
                    m.SetColor("_SunColor", new Color(1f, 0.95f, 0.85f));
                    m.SetFloat("_CloudCoverage", 0.3f);
                });
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.57f, 0.53f);
            RenderSettings.ambientGroundColor = new Color(0.33f, 0.3f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.78f, 0.85f, 0.92f);
            RenderSettings.fogStartDistance = 260f;
            RenderSettings.fogEndDistance = 1500f;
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

            // One sheet under the whole map (the land stays above it), out to the horizon.
            var sea = new MeshBuilder();
            for (float x = -1680f; x < 1680f; x += 60f)
            for (float z = -1680f; z < 1680f; z += 70f)
                sea.Face(0, new Vector3(x + 30f, -1f, z + 35f), new Vector3(x, 0f, z), new Vector3(x + 60f, 0f, z),
                    new Vector3(x + 60f, 0f, z + 70f), new Vector3(x, 0f, z + 70f));
            var seaObject = Emit(sea, "Mar (Golfo)", "AegeanSea", group, new Vector3(0f, SeaLevel, 0f), Quaternion.identity, false);
            seaObject.GetComponent<MeshRenderer>().sharedMaterials = new[] { seaMaterial };
            seaObject.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var river = new GameObject("Rio Eurotas");
            river.transform.SetParent(group, false);
            river.transform.position = new Vector3(0f, SeaLevel + 0.12f, 0f);
            river.AddComponent<MeshFilter>().sharedMesh = SaveMesh(RibbonMesh(riverPath, 9f), "EurotasRiver");
            var riverRenderer = river.AddComponent<MeshRenderer>();
            riverRenderer.sharedMaterial = riverMaterial;
            riverRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Flat ribbon along a path, UVs in metres (u along the flow).</summary>
        private static Mesh RibbonMesh(List<Vector2> path, float half)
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

        private static float PierStartX(float z) => CoastXAt(z) + 1.5f;

        private static void BuildMapLimits(Transform parent)
        {
            var group = Group("Limites do Mapa", parent);
            // Along the coast, 3 m out to sea, leaving the piers of Piraeus open.
            float pierZ0 = PierZ[0] - 6f, pierZ1 = PierZ[PierZ.Length - 1] + 6f, headX = PierStartX(PierZ[0]) - PierLength - 2f;
            for (int i = 0; i < Coast.Length - 1; i++)
            {
                Vector2 a = Coast[i], c = Coast[i + 1], d = (c - a).normalized, sea = new Vector2(-d.y, d.x);
                if (OnLand(a + d * 0.5f + sea * 2f)) sea = -sea;
                int pieces = Mathf.CeilToInt(Vector2.Distance(a, c) / 16f);
                float step = Vector2.Distance(a, c) / pieces;
                for (int k = 0; k < pieces; k++)
                {
                    Vector2 q = a + d * ((k + 0.5f) * step) + sea * 3f;
                    if (Mathf.Abs(q.x) > MapHalfX || q.y > MapNorth || q.y < MapSouth) continue;
                    if (q.y > pierZ0 && q.y < pierZ1) continue; // harbour
                    Barrier(group, new Vector3(q.x, SeaLevel + 15f, q.y), new Vector3(2f, 40f, step + 1.5f), Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)));
                }
            }
            // Harbour: the water among the piers is fenced at the pier heads and on both sides.
            float shoreX0 = CoastXAt(pierZ0) - 3f, shoreX1 = CoastXAt(pierZ1) - 3f;
            Barrier(group, new Vector3(headX, SeaLevel + 15f, (pierZ0 + pierZ1) * 0.5f), new Vector3(2f, 40f, pierZ1 - pierZ0 + 2f));
            Barrier(group, new Vector3((headX + shoreX0) * 0.5f, SeaLevel + 15f, pierZ0), new Vector3(shoreX0 - headX + 2f, 40f, 2f));
            Barrier(group, new Vector3((headX + shoreX1) * 0.5f, SeaLevel + 15f, pierZ1), new Vector3(shoreX1 - headX + 2f, 40f, 2f));
            Barrier(group, new Vector3(-MapHalfX - 1f, 50f, 0f), new Vector3(2f, 400f, MapNorth - MapSouth + 4f));
            Barrier(group, new Vector3(MapHalfX + 1f, 50f, 0f), new Vector3(2f, 400f, MapNorth - MapSouth + 4f));
            Barrier(group, new Vector3(0f, 50f, MapSouth - 1f), new Vector3(MapHalfX * 2f + 4f, 400f, 2f));
            Barrier(group, new Vector3(0f, 50f, MapNorth + 1f), new Vector3(MapHalfX * 2f + 4f, 400f, 2f));
        }

        private static void Barrier(Transform parent, Vector3 center, Vector3 size) => Barrier(parent, center, size, Quaternion.identity);

        private static void Barrier(Transform parent, Vector3 center, Vector3 size, Quaternion rotation)
        {
            var go = new GameObject("Barreira");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, rotation);
            go.AddComponent<BoxCollider>().size = size;
        }

        // ------------------------------------------------------------------ player and systems

        private static void SetupPlayerAndSystems(LevelDefinition level)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetPositionAndRotation(new Vector3(-0.68f, -0.1f, -0.21f), Quaternion.Euler(0.351f, 112.081f, 0.533f));
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 1800f;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = camera.GetUniversalAdditionalCameraData(); // gets or adds, never duplicates
            cameraData.renderPostProcessing = true;
            cameraData.requiresDepthTexture = true; // the water shader fades by depth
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
            result[Slot.Leaf] = Lit("Leaf", new Color(0.32f, 0.45f, 0.22f), 0.15f);
            result[Slot.Hay] = Lit("Hay", new Color(0.82f, 0.7f, 0.42f), 0.05f);
            result[Slot.Fieldstone] = Lit("Fieldstone", new Color(0.6f, 0.57f, 0.52f), 0.08f);
            result[Slot.Ochre] = Lit("Painted Ochre", new Color(0.9f, 0.77f, 0.55f), 0.05f);
            result[Slot.Water] = Lit("Fountain Water", new Color(0.27f, 0.5f, 0.58f), 0.92f);
            result[Slot.ClothPlain] = Lit("Cloth Plain", new Color(0.66f, 0.62f, 0.55f), 0.05f); // undyed linen: nobody who wears it speaks
            result[Slot.ClothTeal] = Lit("Cloth Teal", new Color(0.1f, 0.5f, 0.5f), 0.1f);      // the Viajante
            result[Slot.ClothGreen] = Lit("Cloth Green", new Color(0.34f, 0.5f, 0.24f), 0.1f);  // the Colhedora
            result[Slot.ClothPurple] = Lit("Cloth Purple", new Color(0.42f, 0.2f, 0.5f), 0.1f); // the Ator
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

        /// <summary>
        /// Loads a generated material, or creates it. A material whose shader was changed or that was turned into a
        /// material variant (dragging one material onto another in the Project window does that) is restored.
        /// </summary>
        private static Material LoadOrCreateMaterial(string name, Shader shader, Action<Material> setup)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                if (material.parent == null && material.shader == shader) return material;
                Debug.LogWarning($"[Greece] Material {path} had another shader or a parent material; restoring it.");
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

        /// <summary>Merged vegetation (vertex colours, wind) without colliders.</summary>
        private static GameObject EmitVegetation(MeshBuilder b, string objectName, string meshName, Transform parent)
        {
            var mesh = SaveMesh(b.ToMesh(meshName, out _), meshName);
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = vegetationMaterial;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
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

        /// <summary>Yaw (degrees) that turns local +Z towards <paramref name="target"/>.</summary>
        private static float YawTo(Vector2 from, Vector2 target) => Mathf.Atan2(target.x - from.x, target.y - from.y) * Mathf.Rad2Deg;

        /// <summary>Yaw (degrees) of a direction in the XZ plane.</summary>
        private static float YawOf(Vector2 dir) => Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;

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

        /// <summary>Direction of the road segment nearest to <paramref name="p"/>.</summary>
        private static Vector2 RoadDirectionAt(Vector2 p)
        {
            float best = float.MaxValue;
            Vector2 dir = Vector2.up;
            foreach (var road in Roads)
                for (int i = 0; i < road.Length - 1; i++)
                {
                    float d = DistanceToSegment(p, road[i], road[i + 1]);
                    if (d < best) { best = d; dir = (road[i + 1] - road[i]).normalized; }
                }
            return dir;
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
