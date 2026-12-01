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
using A = Atlas.EditorTools.Brazil.BrazilArchitecture;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// Generates the Brazil level: the Atlantic Forest around 1500, with a village inspired by the coastal Tupi peoples.
    /// Shape (unlike Japan's valley open to the sea and Greece's hourglass between gulf and mountains): a dense forest
    /// ringed by forested ranges, crossed by a river that falls from a cliff in the north-west and widens into a lagoon
    /// in the south-west; the village is a round clearing north of the arrival, and the crater of Tupã (boss arena,
    /// disarmed) is a sinkhole in the forest to the south-east, always at night.
    /// Menu: Atlas > Brazil > Build Brazil Scene.  Batch: -executeMethod Atlas.EditorTools.Brazil.BrazilSceneBuilder.BuildBatch
    /// The scene, terrain, meshes and tree prefabs are regenerated on every build. Materials, terrain layers, POIs,
    /// dialogues and the LevelDefinition are created only when missing, so Inspector edits to them survive a rebuild.
    /// </summary>
    public static partial class BrazilSceneBuilder
    {
        public const string ScenePath = "Assets/_Atlas/CulturalScenes/Brazil.unity";
        private const string Root = "Assets/_Atlas/Environment/Brazil";
        private const string MeshFolder = Root + "/Meshes";
        private const string MaterialFolder = Root + "/Materials";
        private const string TerrainFolder = Root + "/Terrain";
        private const string TextureFolder = Root + "/Textures";
        private const string TreeFolder = Root + "/Trees";
        private const string PoiFolder = Root + "/POI";
        private const string DialogueFolder = Root + "/Dialogue";
        private const string LevelPath = "Assets/_Atlas/Levels/Brazil.asset";
        private const string PlayerPrefabPath = "Assets/_Atlas/Prefabs/Player.prefab";
        private const string NavigatorPrefabPath = "Assets/_Atlas/Prefabs/Navig.prefab";
        private const string CameraIntroPath = "Assets/_Atlas/Models/Camera/CameraIntro.controller";
        private const string CharacterModelPath = "Assets/_Atlas/Models/Player/Placeholder/_CharacterCubeGuy.fbx";
        private const string IdleControllerPath = "Assets/_Atlas/Dialogue/GuideIdle.controller";
        private const string TerrainMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat";
        private const string SharedTextureFolder = "Assets/_Atlas/Environment/Mesopotamia/Textures";

        // The camera intro clip keys absolute positions around this spawn (same as the other levels).
        private const float GroundY = -1.02f;
        private static readonly Vector3 Spawn = new Vector3(0.49192f, GroundY, -1.259f);
        private const float WaterRel = -1.1f;               // river and lagoon surface, metres above GroundY
        private static readonly Quaternion SunRotation = Quaternion.Euler(52f, 210f, 0f);
        private const float WaterLevel = GroundY + WaterRel;

        // Playable area x within +-MapHalfX, z between MapSouth and MapNorth (barriers). The terrain is 820 m square; its
        // outer band is forested ranges that keep rising past the barriers, so the edge of the world never shows.
        private const float MapHalfX = 230f, MapNorth = 250f, MapSouth = -230f;
        private const float TerrainSize = 820f, TerrainHeight = 200f, TerrainBase = 34f;
        private const int HeightRes = 1025, AlphaRes = 512;
        private static readonly Vector3 TerrainOrigin = new Vector3(-TerrainSize * 0.5f, GroundY - TerrainBase, -TerrainSize * 0.5f);

        // ------------------------------------------------------------------ village (north of the arrival)
        private static readonly Vector2 VillageCenter = new Vector2(0f, 105f);
        private const float PlazaRadius = 22f, MalocaRing = 38f, PalisadeRadius = 50f, GateHalf = 3.6f;
        private static readonly float[] MalocaAngles = { 35f, 90f, 145f, 225f, 315f };
        private static readonly float[] GateAngles = { 0f, 180f, 270f };
        private const float MalocaLength = 26f, MalocaWidth = 9.5f, MalocaHeight = 6.5f;
        // Places round the plaza (angle in degrees from +X towards +Z, distance from the village centre).
        private static Vector2 AroundPlaza(float angle, float radius) => VillageCenter + Dir(angle) * radius;
        private static Vector2 ArtisanSpot => AroundPlaza(160f, 26f);
        private static Vector2 ElderSpot => AroundPlaza(20f, 27f);
        private static Vector2 ShamanSpot => AroundPlaza(90f, 26.5f);

        // ------------------------------------------------------------------ spots a narrative E box sits ON
        // BrazilNarrativeSetup reads these instead of recomputing the point from a nearby landmark. Two copies of
        // the same arithmetic in two files is exactly how the Canoa de Casca's prompt ended up 7.4 m from the
        // nearest canoe, over empty riverbank, and the drying racks over bare plaza ground.
        internal static Vector2 DryingRacksSpot => AroundPlaza(200f, 20f);
        internal static readonly Vector2 BeachedCanoe = new Vector2(-75.5f, 101f);
        internal const float BeachedCanoeYaw = 80f;

        // ------------------------------------------------------------------ the land round it
        private static readonly Vector2 RocaCenter = new Vector2(95f, 105f);
        private const float RocaRadius = 34f;
        private static readonly Vector2 FlourHouseSpot = new Vector2(78f, 120f);
        private static readonly Vector2 CanoeLanding = new Vector2(-73f, 108f);
        private static readonly Vector2 FishingCamp = new Vector2(-78f, -54f);
        private static readonly Vector2 GroveCenter = new Vector2(55f, -45f);
        private const float GroveRadius = 18f;
        // A granite dome that rises above the canopy, climbed by a long ramp from the log bridge.
        private static readonly Vector2 PedraCenter = new Vector2(-178f, 18f);
        private const float PedraTop = 32f, PedraTopRadius = 7f, PedraFoot = 34f, PedraRampStartX = -108f;
        private const float BridgeZ = 40f, BridgeEastX = -75f, BridgeWestX = -100f;

        // ------------------------------------------------------------------ water
        private static readonly Vector2 FallsPool = new Vector2(-134f, 234f);
        private const float FallsPoolRadius = 13f, FallsCliffZ0 = 239.5f, FallsCliffZ1 = 246f, PlateauHeight = 30f, UpperWaterRel = 29.3f;
        private static readonly Vector2[] UpperStream = { V(-136f, 247.5f), V(-138f, 270f), V(-142f, 300f), V(-150f, 340f), V(-165f, 400f) };
        private static readonly Vector2 LagoonCenter = new Vector2(-112f, -62f);
        private const float LagoonRadius = 27f;
        private static readonly Vector2[] RiverControl =
        {
            V(-134f, 234f), V(-118f, 200f), V(-98f, 160f), V(-86f, 118f), V(-84f, 72f), V(-89f, 25f), V(-102f, -20f), V(-112f, -62f),
            V(-96f, -110f), V(-60f, -150f), V(-10f, -185f), V(60f, -215f), V(140f, -250f), V(230f, -300f), V(340f, -330f), V(440f, -350f),
        };

        // ------------------------------------------------------------------ crater of Tupã (south-east)
        // A sinkhole: a floor ring round a mossy mound, steep walls of crystal-studded rock, a raised lip in the forest.
        // A ramp runs down the wall clockwise (seen from above) from the north rim, three quarters of the way round.
        private static readonly Vector2 CraterCenter = new Vector2(128f, -112f);
        private const float FloorRadius = 30f, RampInner = 30.6f, RampOuter = 34.6f, RimRadius = 35.4f, LipRadius = 46f;
        private const float CraterDepth = 26f, RimHeight = 1f, MoundRadius = 12f, MoundHeight = 1.4f;
        private const float RampStart = 90f, RampSweep = 300f, GateCw = 280f;
        private static readonly float[] PoolAngles = { 90f, 210f, 330f };
        private const float PoolRing = 20f, PoolRadius = 2.6f;

        private static readonly Vector2[][] Roads =
        {
            // 0: arrival -> village south gate -> plaza.
            new[] { V(0.5f, 4f), V(0.5f, 28f), V(0f, 49f), V(0f, 83f) },
            // 1: plaza -> west gate -> canoe landing.  2: plaza -> east gate -> manioc field.
            new[] { V(-22f, 105f), V(-56f, 105f), V(-70f, 107f) },
            new[] { V(22f, 105f), V(56f, 105f), V(80f, 109f) },
            // 3: canoe landing -> up the east bank -> waterfall.
            new[] { V(-70f, 107f), V(-72f, 140f), V(-88f, 178f), V(-108f, 210f), V(-122f, 226f) },
            // 4: arrival -> west -> log bridge.  5: past the bridge -> foot of the rock lookout.
            new[] { V(-5f, 0f), V(-40f, 12f), V(-66f, 30f), V(BridgeEastX, BridgeZ) },
            new[] { V(BridgeWestX, BridgeZ), V(-104f, 27f), V(PedraRampStartX, PedraCenter.y) },
            // 6: arrival -> lagoon fishing camp.
            new[] { V(-4f, -6f), V(-36f, -26f), V(-62f, -44f), V(-74f, -52f) },
            // 7: arrival -> pau-brasil grove -> north rim of the crater.
            new[] { V(5f, -4f), V(36f, -26f), V(62f, -46f), V(96f, -60f), V(128f, -70f) },
            // 8: arrival -> north-east -> manioc field.
            new[] { V(6f, 2f), V(42f, 30f), V(72f, 66f), V(86f, 84f) },
        };

        private static Material[] palette;
        private static Material vegetationMaterial;
        private static Terrain terrain;
        private static List<Vector2> riverPath;
        private static float[,] riverDistance;
        private static readonly HashSet<string> meshNames = new HashSet<string>();
        private static readonly HashSet<string> prefabNames = new HashSet<string>();

        [MenuItem("Atlas/Brazil/Build Brazil Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild Brazil scene",
                    "Brazil.unity, its terrain, its generated meshes and tree prefabs will be regenerated; manual edits to them are lost.\n\n" +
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
                foreach (var folder in new[] { MeshFolder, MaterialFolder, TerrainFolder, TextureFolder, TreeFolder, PoiFolder, DialogueFolder })
                    EnsureFolder(folder);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                palette = CreatePalette();
                vegetationMaterial = CreateVegetationMaterial();

                Progress("Sculpting terrain", 0.08f);
                riverPath = Densify(RiverControl, 3f);
                riverDistance = BuildRiverDistance();
                var world = new GameObject("Brasil").transform;
                terrain = BuildTerrain(world);
                float spawnGround = terrain.SampleHeight(Spawn) + TerrainOrigin.y;
                if (Mathf.Abs(spawnGround - GroundY) > 0.2f)
                    Debug.LogError($"[Brazil] Terrain at the spawn is at {spawnGround:F2} m, expected {GroundY:F2} m.");

                Progress("Sky, light and water", 0.25f);
                SetupEnvironment();
                BuildWater(world);
                BuildMapLimits(world);

                Progress("Village", 0.32f);
                BuildCrossroads(world);
                BuildVillage(world);
                Progress("Field, river and grove", 0.42f);
                BuildRoca(world);
                BuildRiverside(world);
                BuildGrove(world);
                BuildLookout(world);
                Progress("Crater of Tupã", 0.5f);
                BuildCrater(world);
                Progress("Forest", 0.58f);
                BuildForest(world);
                BuildGroundCover(world);
                Progress("Particles", 0.78f);
                BuildVisuals(world);

                Progress("Level data", 0.85f);
                var pois = CreatePois();
                var level = LoadOrCreate<LevelDefinition>(LevelPath, FillLevel);
                // Content has one source: BrazilNarrative. SetupItems writes the items, nodes, quests, recap and
                // base context onto the level asset; WriteDialogues writes every dialogue, the new ones included.
                BrazilItemSetup.SetupItems();
                BrazilNarrative.WriteDialogues();
                var dialogues = new Dictionary<string, DialogueAsset>();
                foreach (var d in BrazilNarrative.Dialogues)
                    dialogues[d.file] = AssetDatabase.LoadAssetAtPath<DialogueAsset>($"{DialogueFolder}/{d.file}.asset");

                Progress("Player, Navigator and NPCs", 0.9f);
                SetupPlayerAndSystems(level);
                BuildPoiTriggers(world, pois);
                BuildNpcs(world, dialogues);
                // The Brazil outfit with its own humanoid Animator (see PlayerCharacterVisual).
                PlayerVisualSetup.UseBrazilModel();

                Progress("Saving", 0.97f);
                Progress("Narrative", 0.95f);
                // Narrative wiring lives in the setup, never in hand edits: this scene is regenerated whole.
                BrazilNarrativeSetup.Setup();

                RemoveStaleAssets();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddToBuildSettings();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Brazil] Scene built and saved to {ScenePath} ({meshNames.Count} meshes, {prefabNames.Count} tree prefabs).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                terrain = null;
                riverDistance = null;
                meshNames.Clear();
                prefabNames.Clear();
            }
        }

        // ------------------------------------------------------------------ terrain

        private static Terrain BuildTerrain(Transform parent)
        {
            const string dataPath = TerrainFolder + "/Brazil Terrain.asset";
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
            for (int xi = 0; xi < res; xi++)
            {
                float x = TerrainOrigin.x + xi * cell, z = TerrainOrigin.z + zi * cell;
                heights[zi, xi] = Mathf.Clamp01((Height(x, z, riverDistance[zi, xi]) + TerrainBase) / TerrainHeight);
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
            result.treeDistance = 650f;
            result.treeBillboardDistance = 2000f; // our tree meshes have no billboards: always draw the mesh
            result.treeMaximumFullLODCount = 100000;
            return result;
        }

        /// <summary>Terrain height in metres relative to the ground at the arrival (GroundY).</summary>
        private static float Height(float x, float z, float riverD)
        {
            var p = new Vector2(x, z);
            // Hilly forest floor, levelled in the clearings and softened along the trails.
            float noise = (Mathf.PerlinNoise(x * 0.012f + 11f, z * 0.012f + 5f) - 0.5f) * 7f
                          + (Mathf.PerlinNoise(x * 0.04f + 3f, z * 0.04f + 9f) - 0.5f) * 1.5f;
            float h = Mathf.Max(noise, -0.6f);
            h *= 1f - ClearingWeight(p);
            h *= Mathf.Lerp(0.35f, 1f, Ramp(3f, 9f, RoadDistance(p)));
            h *= Ramp(LipRadius, LipRadius + 12f, Vector2.Distance(p, CraterCenter));

            // Forested ranges all round (like the coastal ranges of the Atlantic Forest), higher past the barriers.
            float ridge = Mathf.PerlinNoise(x * 0.009f + 3.3f, z * 0.009f + 9.1f);
            float detail = Mathf.PerlinNoise(x * 0.03f + 40f, z * 0.03f + 2f);
            float crests = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.013f + 7f, z * 0.013f + 3f) * 2f - 1f);
            float west = Ramp(-200f, -290f, x), east = Ramp(190f, 280f, x), south = Ramp(-200f, -290f, z), north = Ramp(262f, 340f, z);
            float mountain = Mathf.Max(Mathf.Max(west, east), Mathf.Max(south, north * 1.2f));
            h += mountain * (26f + 58f * ridge + 10f * detail + 10f * crests * crests);

            // The plateau in the north-west and the cliff the river falls from.
            float plateau = PlateauHeight * Ramp(FallsCliffZ0, FallsCliffZ1, z) * (1f - Ramp(-60f, -30f, x)) * (1f - Ramp(-215f, -245f, x));
            plateau += (Mathf.PerlinNoise(x * 0.07f, z * 0.07f + 20f) - 0.5f) * 3f * Ramp(FallsCliffZ0 - 2f, FallsCliffZ1 + 4f, z) * (plateau > 1f ? 1f : 0f);
            h = Mathf.Max(h, plateau);
            float stream = DistanceToPolyline(p, UpperStream);
            if (stream < 9f && z > FallsCliffZ1 - 1f) h = Mathf.Lerp(Mathf.Min(h, UpperWaterRel - 0.9f), h, Ramp(3.5f, 9f, stream));

            h = Mathf.Max(h, PedraHeight(p));
            h = Mathf.Max(h, BridgeFoot(p));

            // Water: the falls pool, the lagoon, the river bed.
            float pool = Vector2.Distance(p, FallsPool);
            if (pool < FallsPoolRadius + 5f) h = Mathf.Lerp(Mathf.Min(h, -2.6f), h, Ramp(FallsPoolRadius - 2f, FallsPoolRadius + 5f, pool));
            float lagoon = LagoonDistance(p);
            if (lagoon < 10f) h = Mathf.Lerp(Mathf.Min(h, -2.8f), h, Ramp(-3f, 8f, lagoon));
            if (riverD < 120f)
            {
                float profile = riverD < 5.5f ? -2.6f : Mathf.Lerp(-2.6f, 0f, Ramp(5.5f, 10.5f, riverD));
                float widen = Mathf.Min(Mathf.Max(h, 0f) * 0.6f, 50f);
                h = Mathf.Lerp(Mathf.Min(h, profile), h, Ramp(10.5f, 10.5f + widen + 0.01f, riverD));
            }
            return CraterTerrain(p, h);
        }

        /// <summary>0 in the forest, 1 inside the clearings (arrival, village, field, landing, camp, grove, falls).</summary>
        private static float ClearingWeight(Vector2 p)
        {
            float w = 0f;
            void Clear(Vector2 c, float r, float falloff, float strength = 1f) => w = Mathf.Max(w, strength * (1f - Ramp(r, r + falloff, Vector2.Distance(p, c))));
            Clear(V(Spawn.x, Spawn.z), 20f, 10f);
            Clear(VillageCenter, PalisadeRadius + 6f, 10f);
            Clear(RocaCenter, RocaRadius, 10f);
            Clear(CanoeLanding, 12f, 6f);
            Clear(FishingCamp, 12f, 6f);
            Clear(GroveCenter, GroveRadius, 8f, 0.85f);
            Clear(FallsPool + V(6f, -10f), 16f, 8f);
            Clear(V(BridgeEastX - 2f, BridgeZ), 6f, 5f);
            Clear(V(BridgeWestX + 2f, BridgeZ), 6f, 5f);
            return w;
        }

        /// <summary>A granite dome west of the river with a gentle ramp up its east side, flat on top for the lookout.</summary>
        private static float PedraHeight(Vector2 p)
        {
            float d = Vector2.Distance(p, PedraCenter);
            if (d > PedraFoot + 6f && p.x > PedraRampStartX + 4f) return float.MinValue;
            float dome = PedraTop * Mathf.Pow(Mathf.Max(1f - Ramp(PedraTopRadius, PedraFoot, d), 0f), 0.7f);
            dome += (Mathf.PerlinNoise(p.x * 0.12f + 4f, p.y * 0.12f + 8f) - 0.5f) * 3f * Mathf.Clamp01((d - PedraTopRadius) / 6f) * (d < PedraFoot ? 1f : 0f);
            if (p.x < PedraRampStartX + 2f && p.x > PedraCenter.x - 2f)
            {
                // Climbs from the river bank to the top (about 24 degrees); the bank is raised over the river's flood edge.
                float t = Mathf.Clamp01((PedraRampStartX - p.x) / (PedraRampStartX - (PedraCenter.x + PedraTopRadius - 1f)));
                float profile = PedraTop * t;
                float shoulders = 1f - Ramp(3f, 9f + 10f * t, Mathf.Abs(p.y - PedraCenter.y));
                dome = Mathf.Max(dome, profile * shoulders);
            }
            return dome;
        }

        /// <summary>Small earth ramps where the log bridge leaves each bank, up to its deck.</summary>
        private static float BridgeFoot(Vector2 p)
        {
            float best = float.MinValue;
            foreach (float x in new[] { BridgeEastX + 1.5f, BridgeWestX - 1.5f })
            {
                float d = Mathf.Max(Mathf.Abs(p.x - x) - 1.5f, Mathf.Abs(p.y - BridgeZ) - 1.6f);
                if (d < 6f) best = Mathf.Max(best, Mathf.Lerp(0.5f, -2f, Ramp(0f, 6f, d)));
            }
            return best;
        }

        /// <summary>Signed distance (approximate) from the lagoon's ragged shore; negative in the water.</summary>
        private static float LagoonDistance(Vector2 p)
        {
            Vector2 d = p - LagoonCenter;
            float angle = Mathf.Atan2(d.y, d.x);
            float radius = LagoonRadius * (1f + 0.16f * Mathf.Sin(angle * 3f + 0.7f) + 0.08f * Mathf.Sin(angle * 5f + 2f));
            return d.magnitude - radius;
        }

        // ------------------------------------------------------------------ crater

        private static float CraterAngle(Vector2 p) => Mathf.Atan2(p.y - CraterCenter.y, p.x - CraterCenter.x) * Mathf.Rad2Deg;

        /// <summary>Clockwise distance in degrees from the top of the ramp (0..360).</summary>
        private static float RampCw(float angle) => Mathf.Repeat(RampStart - angle, 360f);

        /// <summary>Height of the ramp's walking surface at a clockwise distance from its top.</summary>
        private static float RampHeight(float cw) => Mathf.Lerp(RimHeight, -CraterDepth, Mathf.Clamp01(cw / RampSweep));

        private static float CraterTerrain(Vector2 p, float h)
        {
            float r = Vector2.Distance(p, CraterCenter);
            if (r > LipRadius) return h;
            float floor = -CraterDepth;
            if (r <= FloorRadius)
            {
                float y = floor + MoundHeight * (1f - Ramp(MoundRadius - 3f, MoundRadius, r));
                foreach (float a in PoolAngles)
                {
                    float d = Vector2.Distance(p, CraterCenter + Dir(a) * PoolRing);
                    if (d < PoolRadius + 1f) y = Mathf.Min(y, Mathf.Lerp(floor - 0.5f, y, Ramp(PoolRadius - 0.5f, PoolRadius + 1f, d)));
                }
                return y;
            }
            if (r < RimRadius)
            {
                float cw = RampCw(CraterAngle(p));
                if (cw <= RampSweep)
                {
                    float ramp = RampHeight(cw);
                    if (r < RampInner) return Mathf.Lerp(floor, ramp, (r - FloorRadius) / (RampInner - FloorRadius));
                    if (r <= RampOuter) return ramp;
                    return Mathf.Lerp(ramp, RimHeight, (r - RampOuter) / (RimRadius - RampOuter));
                }
                return Mathf.Lerp(floor, RimHeight, (r - FloorRadius) / (RimRadius - FloorRadius));
            }
            // A raised lip, then the forest floor.
            return Mathf.Lerp(RimHeight, h, Ramp(RimRadius + 1f, LipRadius, r));
        }

        // ------------------------------------------------------------------ distance fields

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

        /// <summary>True on water or at its very edge: river, lagoon, falls pool, the stream on the plateau.</summary>
        private static bool InWater(Vector2 p, float margin) =>
            RiverDistanceAt(p) < 9f + margin || LagoonDistance(p) < margin || Vector2.Distance(p, FallsPool) < FallsPoolRadius + margin ||
            (p.y > FallsCliffZ1 - 2f && DistanceToPolyline(p, UpperStream) < 4f + margin);

        // ------------------------------------------------------------------ painting

        // Layers: 0 grass (clearings), 1 trail (red earth), 2 rock (granite), 3 sand (banks), 4 forest floor (leaf litter),
        // 5 moss, 6 crater stone, 7 field (burnt and tilled earth).
        private static TerrainLayer[] CreateTerrainLayers() => new[]
        {
            Layer("Brazil Grass", "Terrain Grass", 6f, new Color(0.78f, 1.08f, 0.62f)),
            Layer("Brazil Trail", "Terrain Earth", 5f, new Color(1.2f, 0.78f, 0.58f)),
            Layer("Brazil Rock", "Terrain Earth", 8f, new Color(0.62f, 0.62f, 0.64f)),
            Layer("Brazil Sand", "Terrain Sand", 7f, new Color(1f, 0.94f, 0.82f)),
            Layer("Brazil Forest Floor", "Terrain Mud", 5f, new Color(1.08f, 0.98f, 0.74f)),
            Layer("Brazil Moss", "Terrain Grass", 6f, new Color(0.42f, 0.7f, 0.36f)),
            Layer("Brazil Crater Stone", "Terrain Earth", 6f, new Color(0.5f, 0.42f, 0.64f)),
            Layer("Brazil Field", "Terrain Mud", 4f, new Color(0.82f, 0.66f, 0.54f)),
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
            var maps = new float[AlphaRes, AlphaRes, 8];
            for (int zi = 0; zi < AlphaRes; zi++)
            for (int xi = 0; xi < AlphaRes; xi++)
            {
                float u = (xi + 0.5f) / AlphaRes, v = (zi + 0.5f) / AlphaRes;
                var p = new Vector2(TerrainOrigin.x + u * TerrainSize, TerrainOrigin.z + v * TerrainSize);
                float h = data.GetInterpolatedHeight(u, v) - TerrainBase;
                float steep = data.GetSteepness(u, v);
                float craterR = Vector2.Distance(p, CraterCenter);

                float rock = Mathf.Max(Ramp(40f, 54f, steep), Ramp(90f, 140f, h) * Ramp(26f, 36f, steep));
                rock = Mathf.Max(rock, Ramp(24f, 34f, steep) * (1f - Ramp(PedraFoot - 4f, PedraFoot + 2f, Vector2.Distance(p, PedraCenter)))); // the granite dome
                float crater = craterR < RimRadius + 0.5f ? 1f : 0f;
                float moss = 0.45f * Ramp(0.55f, 0.75f, Mathf.PerlinNoise(p.x * 0.06f + 2f, p.y * 0.06f + 7f));
                moss = Mathf.Max(moss, 0.85f * Ramp(6f, 20f, h)); // green slopes on the ranges
                if (craterR < MoundRadius)
                {
                    // The mossy mound with a spiral of bare stone, as in the concept drawing.
                    float a = CraterAngle(p) * Mathf.Deg2Rad, spiral = Mathf.Sin(a * 2f + craterR * 0.75f);
                    crater = spiral > 0.55f ? 0.7f : 0f;
                    moss = 1f;
                }
                float sand = Mathf.Max(1f - Ramp(7f, 11f, RiverDistanceAt(p)), 1f - Ramp(-1f, 5f, LagoonDistance(p)));
                sand = Mathf.Max(sand, 1f - Ramp(FallsPoolRadius, FallsPoolRadius + 4f, Vector2.Distance(p, FallsPool)));
                float clearing = ClearingWeight(p);
                float field = 1f - Ramp(RocaRadius - 6f, RocaRadius + 2f, Vector2.Distance(p, RocaCenter));
                float trail = 1f - Ramp(1.8f, 3.4f, RoadDistance(p));
                trail = Mathf.Max(trail, 1f - Ramp(PlazaRadius - 2f, PlazaRadius + 1f, Vector2.Distance(p, VillageCenter)));
                trail = Mathf.Max(trail, 1f - Ramp(8f, 11f, Vector2.Distance(p, V(Spawn.x, Spawn.z))));
                trail = Mathf.Max(trail, 0.7f * (1f - Ramp(6f, 9f, Vector2.Distance(p, CanoeLanding))));
                trail = Mathf.Max(trail, 0.7f * (1f - Ramp(6f, 9f, Vector2.Distance(p, FishingCamp))));
                trail = Mathf.Max(trail, 0.8f * (1f - Ramp(5f, 7f, Vector2.Distance(p, FlourHouseSpot))));

                float w = 1f;
                float crW = crater * w; w -= crW;
                float rockW = rock * w; w -= rockW;
                float sandW = sand * w; w -= sandW;
                float trailW = trail * w; w -= trailW;
                float fieldW = field * w; w -= fieldW;
                float grassW = clearing * w * (1f - field); w -= grassW;
                float mossW = moss * w; w -= mossW;
                maps[zi, xi, 0] = grassW;
                maps[zi, xi, 1] = trailW;
                maps[zi, xi, 2] = rockW;
                maps[zi, xi, 3] = sandW;
                maps[zi, xi, 4] = w;          // the rest is forest floor
                maps[zi, xi, 5] = mossW;
                maps[zi, xi, 6] = crW;
                maps[zi, xi, 7] = fieldW;
            }
            data.SetAlphamaps(0, 0, maps);
        }

        // ------------------------------------------------------------------ environment

        private static void SetupEnvironment()
        {
            var sunObject = new GameObject("Directional Light");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            // Southern hemisphere: the sun stands to the north. From the north-east, a little off the long views.
            sunObject.transform.rotation = SunRotation;
            sun.GetUniversalAdditionalLightData();
            RenderSettings.sun = sun;

            var skyShader = Shader.Find("Atlas/Mesopotamia/Stylized Sky");
            if (skyShader != null)
            {
                RenderSettings.skybox = LoadOrCreateMaterial("Brazil Sky", skyShader, m =>
                {
                    m.SetColor("_ZenithColor", new Color(0.18f, 0.42f, 0.8f));
                    m.SetColor("_MidColor", new Color(0.48f, 0.72f, 0.92f));
                    m.SetColor("_HorizonColor", new Color(0.86f, 0.92f, 0.9f));
                    m.SetColor("_GroundColor", new Color(0.5f, 0.58f, 0.52f));
                    m.SetColor("_SunColor", new Color(1f, 0.95f, 0.82f));
                    m.SetColor("_CloudColor", new Color(1f, 1f, 0.98f));
                    m.SetColor("_CloudShadow", new Color(0.72f, 0.76f, 0.82f));
                    m.SetFloat("_CloudCoverage", 0.45f);
                });
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.72f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.6f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.28f, 0.2f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.8f); // humid haze over the forest
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 900f;
            DynamicGI.UpdateEnvironment();

            var visual = new GameObject("Brasil - Visual");
            var volumeObject = new GameObject("Pós-processamento");
            volumeObject.transform.SetParent(visual.transform, false);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = CreateVolumeProfile();
        }

        private static VolumeProfile CreateVolumeProfile()
        {
            string path = Root + "/Brazil Post Processing.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.4f);
            bloom.scatter.Override(0.65f);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0.3f);
            color.contrast.Override(10f);
            color.saturation.Override(14f);
            var smh = profile.Add<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.94f, 1.02f, 0.98f, 0f)); // green-tinted shade under the canopy
            smh.highlights.Override(new Vector4(1.04f, 1.01f, 0.95f, 0f));
            profile.Add<Vignette>().intensity.Override(0.2f);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ------------------------------------------------------------------ water

        private static Material WaterMaterial(string name, Action<Material> setup)
        {
            var shader = Shader.Find("Atlas/Mesopotamia/River Water");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            return LoadOrCreateMaterial(name, shader, setup);
        }

        private static void BuildWater(Transform parent)
        {
            var group = Group("Rio, Lagoa e Cachoeira", parent);
            var river = WaterMaterial("Brazil River", m =>
            {
                m.SetColor("_ShallowColor", new Color(0.34f, 0.52f, 0.36f, 0.4f));
                m.SetColor("_DeepColor", new Color(0.08f, 0.22f, 0.18f, 0.94f));
                m.SetFloat("_SiltAmount", 0.18f);
                m.SetFloat("_FlowSpeed", 0.6f);
                m.SetColor("_BaseColor", new Color(0.14f, 0.32f, 0.26f));
            });
            var still = WaterMaterial("Brazil Lagoon", m =>
            {
                m.SetColor("_ShallowColor", new Color(0.3f, 0.48f, 0.34f, 0.4f));
                m.SetColor("_DeepColor", new Color(0.06f, 0.2f, 0.17f, 0.95f));
                m.SetFloat("_SiltAmount", 0.2f);
                m.SetFloat("_FlowSpeed", 0.04f);
                m.SetFloat("_WaveStrength", 0.3f);
                m.SetFloat("_WaveHeight", 0.01f);
                m.SetFloat("_FoamStreaks", 0f);
                m.SetColor("_BaseColor", new Color(0.12f, 0.3f, 0.24f));
            });
            var falls = WaterMaterial("Brazil Waterfall", m =>
            {
                m.SetColor("_ShallowColor", new Color(0.75f, 0.86f, 0.86f, 0.6f));
                m.SetColor("_DeepColor", new Color(0.55f, 0.72f, 0.74f, 0.85f));
                m.SetFloat("_SiltAmount", 0f);
                m.SetFloat("_FlowSpeed", 2.6f);
                m.SetFloat("_FoamStreaks", 0.6f);
                m.SetColor("_BaseColor", new Color(0.7f, 0.82f, 0.84f));
            });

            WaterRibbon(group, "Rio", "BrazilRiver", riverPath, 9f, WaterLevel, river);
            WaterRibbon(group, "Riacho da Serra", "UpperStream", Densify(UpperStream, 3f), 3.6f, GroundY + UpperWaterRel, river);

            var lagoon = new MeshBuilder();
            var rim = new Vector3[56];
            for (int i = 0; i < rim.Length; i++)
            {
                float a = i * Mathf.PI * 2f / rim.Length;
                float radius = LagoonRadius * (1f + 0.16f * Mathf.Sin(a * 3f + 0.7f) + 0.08f * Mathf.Sin(a * 5f + 2f)) + 2.5f;
                rim[i] = new Vector3(LagoonCenter.x + Mathf.Cos(a) * radius, 0f, LagoonCenter.y + Mathf.Sin(a) * radius);
            }
            lagoon.Face(0, new Vector3(LagoonCenter.x, -1f, LagoonCenter.y), rim);
            for (int i = 0; i < rim.Length; i++)
            {
                float a = i * Mathf.PI * 2f / rim.Length;
                rim[i] = new Vector3(FallsPool.x + Mathf.Cos(a) * (FallsPoolRadius + 1.5f), 0f, FallsPool.y + Mathf.Sin(a) * (FallsPoolRadius + 1.5f));
            }
            lagoon.Face(0, new Vector3(FallsPool.x, -1f, FallsPool.y), rim);
            WaterObject(lagoon, "Lagoa e Poço da Cachoeira", "Lagoon", group, new Vector3(0f, WaterLevel + 0.01f, 0f), still);

            // The waterfall: a curved sheet of falling water from the lip of the cliff into the pool.
            var sheet = new MeshBuilder();
            float top = GroundY + UpperWaterRel, bottom = WaterLevel;
            const int columns = 8;
            for (int i = 0; i < columns; i++)
            {
                float x0 = Mathf.Lerp(-4.2f, 4.2f, i / (float)columns), x1 = Mathf.Lerp(-4.2f, 4.2f, (i + 1f) / columns);
                float bulge0 = 0.6f * Mathf.Cos(x0 / 4.2f * 1.4f), bulge1 = 0.6f * Mathf.Cos(x1 / 4.2f * 1.4f);
                var a = new Vector3(FallsPool.x - 2f + x0, top, FallsCliffZ1 + 0.6f + bulge0);
                var b2 = new Vector3(FallsPool.x - 2f + x1, top, FallsCliffZ1 + 0.6f + bulge1);
                var c = new Vector3(FallsPool.x - 2f + x1 * 1.25f, bottom, FallsCliffZ0 - 1.2f + bulge1);
                var d = new Vector3(FallsPool.x - 2f + x0 * 1.25f, bottom, FallsCliffZ0 - 1.2f + bulge0);
                sheet.Face(0, (a + b2 + c + d) * 0.25f + Vector3.forward * 3f, a, b2, c, d);
            }
            WaterObject(sheet, "Cachoeira", "Waterfall", group, Vector3.zero, falls);
        }

        private static void WaterRibbon(Transform parent, string name, string meshName, List<Vector2> path, float half, float y, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, y, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(RibbonMesh(path, half), meshName);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void WaterObject(MeshBuilder b, string name, string meshName, Transform parent, Vector3 position, Material material)
        {
            var go = Emit(b, name, meshName, parent, position, Quaternion.identity, false);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { material };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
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

        // ------------------------------------------------------------------ limits

        private static void BuildMapLimits(Transform parent)
        {
            var group = Group("Limites do Mapa", parent);
            Barrier(group, new Vector3(-MapHalfX - 1f, 50f, (MapNorth + MapSouth) * 0.5f), new Vector3(2f, 400f, MapNorth - MapSouth + 4f));
            Barrier(group, new Vector3(MapHalfX + 1f, 50f, (MapNorth + MapSouth) * 0.5f), new Vector3(2f, 400f, MapNorth - MapSouth + 4f));
            Barrier(group, new Vector3(0f, 50f, MapSouth - 1f), new Vector3(MapHalfX * 2f + 4f, 400f, 2f));
            Barrier(group, new Vector3(0f, 50f, MapNorth + 1f), new Vector3(MapHalfX * 2f + 4f, 400f, 2f));
            // The edge of the cliff above the falls (nobody should step off the plateau into the pool).
            Barrier(group, new Vector3(-135f, GroundY + PlateauHeight + 2f, FallsCliffZ1 + 0.5f), new Vector3(150f, 6f, 1f));

            // Crater: a ring along the rim, open where the ramp starts; a wall along the inner edge of the ramp, open
            // where it reaches the floor.
            var crater = Group("Borda da Cratera", group);
            for (int i = 0; i < 144; i++)
            {
                float a = i * 2.5f + 1.25f, cw = RampCw(a);
                if (cw > 1.5f && cw < 18f) continue; // the way in, onto the top of the ramp
                var p = CraterCenter + Dir(a) * (RimRadius + 0.8f);
                Barrier(crater, new Vector3(p.x, GroundY + RimHeight + 2f, p.y), new Vector3(1f, 5f, 1.7f), Quaternion.Euler(0f, -a, 0f));
            }
            // A radial wall at the top of the ramp: on its other side the wall drops straight to the floor.
            var start = CraterCenter + Dir(RampStart + 0.6f) * ((RampInner + RimRadius) * 0.5f + 0.2f);
            Barrier(crater, new Vector3(start.x, GroundY + RimHeight + 1.5f, start.y), new Vector3(RimRadius - RampInner + 2f, 4f, 0.6f), Quaternion.Euler(0f, -(RampStart + 0.6f), 0f));
            for (float cw = 0.5f; cw < GateCw + 2f; cw += 3f)
            {
                float a = RampStart - cw;
                var p = CraterCenter + Dir(a) * (RampInner - 0.3f);
                Barrier(crater, new Vector3(p.x, GroundY + RampHeight(cw) + 1.4f, p.y), new Vector3(0.6f, 3.4f, 1.9f), Quaternion.Euler(0f, -a, 0f));
            }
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
            camera.farClipPlane = 1800f; // the moon hangs about 450 m from the crater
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
            foreach (var poi in BrazilContent.Pois)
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
            level.levelId = "brazil";
            level.displayName = "Brasil: a Mata Atlântica e os povos tupi";
            // baseContext, nodes, keyItems, quests and the recap come from BrazilItemSetup.SetupItems(), called
            // right after this. Only what the builder alone knows stays here.
            level.baseContext = BrazilContent.BaseContext; // the Navigator persona lives only in Atlas.Core.NavigatorPersona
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
            var result = new Material[BSlot.Count];
            result[BSlot.Thatch] = Lit("Thatch", new Color(0.72f, 0.6f, 0.36f), 0.05f);
            result[BSlot.ThatchDark] = Lit("Thatch Dark", new Color(0.56f, 0.45f, 0.27f), 0.05f);
            result[BSlot.Wood] = Lit("Wood", new Color(0.52f, 0.38f, 0.24f), 0.1f);
            result[BSlot.WoodDark] = Lit("Wood Dark", new Color(0.33f, 0.23f, 0.15f), 0.1f);
            result[BSlot.Bark] = Lit("Bark", new Color(0.4f, 0.34f, 0.27f), 0.05f);
            result[BSlot.Clay] = Lit("Clay", new Color(0.66f, 0.4f, 0.26f), 0.15f);
            result[BSlot.ClayLight] = Lit("Clay Light", new Color(0.88f, 0.8f, 0.68f), 0.1f);
            result[BSlot.Urucum] = Lit("Urucum Red", new Color(0.72f, 0.14f, 0.08f), 0.2f);
            result[BSlot.Jenipapo] = Lit("Jenipapo Black", new Color(0.08f, 0.09f, 0.14f), 0.2f);
            result[BSlot.FeatherRed] = Lit("Feather Red", new Color(0.82f, 0.12f, 0.1f), 0.3f);
            result[BSlot.FeatherBlue] = Lit("Feather Blue", new Color(0.1f, 0.32f, 0.75f), 0.3f);
            result[BSlot.FeatherYellow] = Lit("Feather Yellow", new Color(0.95f, 0.75f, 0.12f), 0.3f);
            result[BSlot.Fiber] = Lit("Fiber", new Color(0.86f, 0.8f, 0.64f), 0.05f);
            result[BSlot.Stone] = Lit("Granite", new Color(0.52f, 0.52f, 0.5f), 0.1f);
            result[BSlot.Ash] = Lit("Charred Wood", new Color(0.11f, 0.1f, 0.09f), 0.05f);
            result[BSlot.Leaf] = Lit("Leaf", new Color(0.24f, 0.42f, 0.16f), 0.2f);
            result[BSlot.Moss] = Lit("Moss", new Color(0.26f, 0.4f, 0.18f), 0.05f);
            result[BSlot.Amethyst] = Emissive("Amethyst", new Color(0.46f, 0.2f, 0.72f), new Color(0.5f, 0.18f, 0.9f) * 1.7f, 0.85f);
            result[BSlot.Glow] = Emissive("Spirit Glow", new Color(0.8f, 0.92f, 1f), new Color(0.7f, 0.9f, 1f) * 3.2f, 0.9f);
            result[BSlot.Ember] = Emissive("Embers", new Color(0.9f, 0.35f, 0.08f), new Color(1f, 0.38f, 0.06f) * 2.4f, 0.2f);
            result[BSlot.Dark] = Lit("Dark Opening", new Color(0.06f, 0.05f, 0.04f), 0f);
            result[BSlot.CraterRock] = Lit("Crater Rock", new Color(0.24f, 0.2f, 0.3f), 0.15f);
            result[BSlot.Root] = Lit("Manioc Root", new Color(0.55f, 0.36f, 0.24f), 0.05f);
            result[BSlot.Skin] = Lit("Skin", new Color(0.58f, 0.38f, 0.26f), 0.15f);
            result[BSlot.SkinDark] = Lit("Skin Painted", new Color(0.4f, 0.25f, 0.18f), 0.15f);
            return result;
        }

        private static Material Lit(string name, Color color, float smoothness) =>
            LoadOrCreateMaterial(name, Shader.Find("Universal Render Pipeline/Lit"), m =>
            {
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", 0f);
            });

        private static Material Emissive(string name, Color color, Color emission, float smoothness) =>
            LoadOrCreateMaterial(name, Shader.Find("Universal Render Pipeline/Lit"), m =>
            {
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", 0f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });

        private static Material CreateVegetationMaterial()
        {
            var shader = Shader.Find("Atlas/Mesopotamia/Vertex Color Lit (Wind)");
            if (shader == null)
            {
                Debug.LogWarning("[Brazil] Vegetation shader not found; plants use URP Lit and lose their vertex colours.");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            return LoadOrCreateMaterial("Vegetation", shader, m =>
            {
                m.SetFloat("_WindStrength", 0.12f);
                m.SetFloat("_WindSpeed", 1f);
                m.SetFloat("_Translucency", 0.3f);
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
                Debug.LogWarning($"[Brazil] Material {path} had another shader or a parent material; restoring it.");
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
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[Mathf.Max(1, slots.Length)];
            for (int i = 0; i < slots.Length; i++) materials[i] = palette[slots[i]];
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>Merged plants (vertex colours, wind) without colliders.</summary>
        private static GameObject EmitVegetation(MeshBuilder b, string objectName, string meshName, Transform parent)
        {
            var mesh = SaveMesh(b.ToMesh(meshName, out _), meshName);
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = vegetationMaterial;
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

        /// <summary>Saves a tree prefab (mesh, vegetation material, trunk capsule) for the terrain's tree system.</summary>
        private static GameObject TreePrefab(Mesh mesh, string name, float trunkRadius, float trunkHeight)
        {
            prefabNames.Add(name);
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = vegetationMaterial;
            if (trunkRadius > 0f)
            {
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = trunkRadius;
                capsule.height = trunkHeight;
                capsule.center = new Vector3(0f, trunkHeight * 0.5f, 0f);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{TreeFolder}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void AddProp(MeshBuilder b, Vector2 p, float yaw, Action<MeshBuilder> recipe)
        {
            b.Push(Ground(p), Quaternion.Euler(0f, yaw, 0f));
            recipe(b);
            b.Pop();
        }

        /// <summary>Saves the mesh as an asset, overwriting an existing one in place (stable GUID). Use the returned mesh.</summary>
        private static Mesh SaveMesh(Mesh mesh, string name)
        {
            // A NaN vertex makes the bounds NaN, and the renderer then vanishes depending on where the camera stands.
            var bounds = mesh.bounds;
            if (float.IsNaN(bounds.center.x + bounds.center.y + bounds.center.z + bounds.extents.x + bounds.extents.y + bounds.extents.z))
                Debug.LogError($"[Brazil] Mesh {name} has NaN vertices.");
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

        /// <summary>Deletes generated meshes and tree prefabs that this build did not produce.</summary>
        private static void RemoveStaleAssets()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!meshNames.Contains(System.IO.Path.GetFileNameWithoutExtension(path))) AssetDatabase.DeleteAsset(path);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { TreeFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!prefabNames.Contains(System.IO.Path.GetFileNameWithoutExtension(path))) AssetDatabase.DeleteAsset(path);
            }
        }

        // ------------------------------------------------------------------ helpers

        private static Vector2 V(float x, float z) => new Vector2(x, z);

        /// <summary>Unit vector at an angle in degrees, measured from +X towards +Z.</summary>
        private static Vector2 Dir(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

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

        private static float Steepness(Vector2 p) =>
            terrain.terrainData.GetSteepness((p.x - TerrainOrigin.x) / TerrainSize, (p.y - TerrainOrigin.z) / TerrainSize);

        /// <summary>Yaw (degrees) that turns local +Z towards <paramref name="target"/>.</summary>
        private static float YawTo(Vector2 from, Vector2 target) => Mathf.Atan2(target.x - from.x, target.y - from.y) * Mathf.Rad2Deg;

        private static float RoadDistance(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (var road in Roads) best = Mathf.Min(best, DistanceToPolyline(p, road));
            return best;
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

        private static float DistanceToPolyline(Vector2 p, Vector2[] line)
        {
            float best = float.MaxValue;
            for (int i = 0; i < line.Length - 1; i++) best = Mathf.Min(best, DistanceToSegment(p, line[i], line[i + 1]));
            return best;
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
                Debug.LogWarning($"[Brazil] '{property}' not found on {target.GetType().Name}.");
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
            if (!Application.isBatchMode) EditorUtility.DisplayProgressBar("Building Brazil scene", step, value);
        }
    }
}
