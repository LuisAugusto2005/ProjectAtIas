using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using static Atlas.EditorTools.Story.StoryBuild;

namespace Atlas.EditorTools.Story
{
    /// <summary>
    /// <b>Atlas &gt; Story &gt; Build Ending Scene</b>: regenerates <c>AtlasEnding.unity</c> whole — the museum the Atlas
    /// was delivered to, and the camera tour of it (<see cref="CutsceneDirector"/>).
    /// <para>
    /// A long gallery: the entrance arch with the exhibition's name, four bays in the order the camera visits them
    /// (Uruk, Grécia, Japão, Brasil), each with the region's AI at rest on a plinth, the object the player brought back
    /// under glass and a plaque, then the atrium with the Atlas globe, Navin as the museum's guide and a school group.
    /// The lines come from <see cref="StoryContent"/>; the shots are pairs of empty transforms under "Planos", which
    /// can be moved in the scene to re-frame a shot (the next build puts them back).
    /// </para>
    /// </summary>
    public static class EndingSceneBuilder
    {
        public const string ScenePath = ScenesFolder + "/" + AtlasProgress.EndingScene + ".unity";
        private const string GlobeModelPath = "Assets/_Atlas/Models/Menu/Earth/NiceEarth.fbx";
        private const string FigureModelPath = "Assets/_Atlas/Models/Player/Placeholder/_CharacterCubeGuy.fbx";
        private const string IdleControllerPath = "Assets/_Atlas/Dialogue/GuideIdle.controller";
        private const string TitleFontPath = "Assets/_Atlas/Fonts/Cinzel/Cinzel SDF.asset";
        private const string BodyFontPath = "Assets/_Atlas/Fonts/EBGaramond/EBGaramond SDF.asset";

        // The gallery runs along +z; the bays alternate left and right in the order of the tour.
        private const float HallHalfWidth = 10f, HallHeight = 7.5f, HallStart = -9f, HallEnd = 42f;
        private const float BayX = 6.6f;
        private static readonly float[] BayZ = { 7f, 13.5f, 20f, 26.5f };
        private static readonly Vector3 Atrium = new Vector3(0f, 0f, 35f);
        // Where the atrium shot ends, relative to Navin: back and to the left, a little below him, close enough that
        // he and the globe share the frame over the children's heads.
        private static readonly Vector3 AtriumCameraOffset = new Vector3(-1.2f, -0.5f, -3.2f);
        // The in-game drone is pocket-sized; as the museum's guide he has to read across the atrium.
        private const float NavinMuseumScale = 2.2f;

        private static Material marble, wall, ceiling, trim, lamp, skylight, plinth, glass, gold, lapis, olive, silver, jade, clay, wood, cushion;
        private static TMP_FontAsset titleFont, bodyFont;

        [MenuItem("Atlas/Story/Build Ending Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild ending scene",
                    "AtlasEnding.unity is regenerated whole; manual edits to it are lost.\n\nLines come from StoryContent.cs.", "Rebuild", "Cancel"))
                return;
            Build();
        }

        // Batch: -executeMethod Atlas.EditorTools.Story.EndingSceneBuilder.Build
        public static void Build()
        {
            Folders();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Materials();
            titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
            bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);

            var world = Group("Museu").transform;
            Environment(world);
            Hall(world);
            Entrance(world);
            var bays = new List<Vector3>();
            for (int i = 0; i < StoryContent.Exhibits.Length; i++) bays.Add(Bay(world, i));
            var navin = AtriumCentre(world);
            Visitors(world, bays, navin);
            Director(world, bays, navin);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            MusicEntry(AtlasProgress.EndingScene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Story] Ending scene built and saved to {ScenePath}.");
        }

        // ---------------------------------------------------------------- look

        private static void Materials()
        {
            marble = Lit("Museum Marble", new Color(0.86f, 0.84f, 0.8f), 0.72f);
            wall = Lit("Museum Wall", new Color(0.93f, 0.91f, 0.87f), 0.1f);
            ceiling = Lit("Museum Ceiling", new Color(0.32f, 0.33f, 0.35f), 0.1f);
            trim = Lit("Museum Trim", new Color(0.24f, 0.2f, 0.17f), 0.4f);
            lamp = Neon("Museum Lamp", new Color(1f, 0.95f, 0.85f), 2.2f);
            skylight = Neon("Museum Skylight", new Color(0.9f, 0.96f, 1f), 3.2f);
            plinth = Lit("Museum Plinth", new Color(0.97f, 0.96f, 0.94f), 0.3f);
            glass = Hologram("Museum Glass", new Color(0.8f, 0.95f, 1f), 0.05f, 1f);
            gold = Lit("Museum Gold", new Color(0.86f, 0.66f, 0.24f), 0.75f, 0.9f);
            lapis = Glowing("Museum Lapis", new Color(0.12f, 0.2f, 0.62f), new Color(0.08f, 0.14f, 0.5f) * 0.6f, 0.6f);
            olive = Lit("Museum Olive Leaf", new Color(0.36f, 0.5f, 0.22f), 0.3f);
            silver = Lit("Museum Bronze Mirror", new Color(0.82f, 0.8f, 0.74f), 0.92f, 1f);
            jade = Glowing("Museum Magatama", new Color(0.2f, 0.62f, 0.38f), new Color(0.1f, 0.4f, 0.2f) * 0.6f, 0.8f);
            clay = Lit("Museum Clay", new Color(0.62f, 0.36f, 0.22f), 0.2f);
            wood = Lit("Museum Wood", new Color(0.4f, 0.27f, 0.16f), 0.3f);
            cushion = Lit("Museum Cushion", new Color(0.42f, 0.1f, 0.12f), 0.15f);
        }

        private static void Environment(Transform world)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.8f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.6f, 0.58f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.3f);
            RenderSettings.fog = false;

            var sunObject = new GameObject("Luz do Teto");
            sunObject.transform.SetParent(world, false);
            sunObject.transform.rotation = Quaternion.Euler(70f, 20f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 0.9f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sun.GetUniversalAdditionalLightData();
            RenderSettings.sun = sun;
            DynamicGI.UpdateEnvironment();

            Volume(world, "Museum Post Processing", bloom: 0.55f, exposure: 0.15f, vignette: 0.22f, tint: new Color(1f, 0.98f, 0.95f));
        }

        private static void Hall(Transform world)
        {
            var hall = Group("Galeria", world).transform;
            float length = HallEnd - HallStart, midZ = (HallStart + HallEnd) * 0.5f;
            var floor = Shape(PrimitiveType.Cube, "Piso", hall, new Vector3(0f, -0.1f, midZ), new Vector3(HallHalfWidth * 2f, 0.2f, length), marble);
            floor.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Shape(PrimitiveType.Cube, "Passadeira", hall, new Vector3(0f, 0.005f, midZ), new Vector3(3.2f, 0.01f, length - 4f), trim);
            foreach (float side in new[] { -1f, 1f })
            {
                var w = Shape(PrimitiveType.Cube, side < 0 ? "Parede Oeste" : "Parede Leste", hall,
                    new Vector3(side * (HallHalfWidth + 0.15f), HallHeight * 0.5f, midZ), new Vector3(0.3f, HallHeight, length), wall);
                w.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                Shape(PrimitiveType.Cube, "Rodapé", hall, new Vector3(side * (HallHalfWidth - 0.02f), 0.12f, midZ), new Vector3(0.06f, 0.24f, length), trim);
            }
            Shape(PrimitiveType.Cube, "Parede do Fundo", hall, new Vector3(0f, HallHeight * 0.5f, HallEnd + 0.15f), new Vector3(HallHalfWidth * 2f, HallHeight, 0.3f), wall);

            // The ceiling stops short of the atrium, which is open to a skylight.
            float roofEnd = Atrium.z - 6f;
            Shape(PrimitiveType.Cube, "Teto", hall, new Vector3(0f, HallHeight + 0.1f, (HallStart + roofEnd) * 0.5f), new Vector3(HallHalfWidth * 2f, 0.2f, roofEnd - HallStart), ceiling);
            for (float z = HallStart + 2f; z < roofEnd - 1f; z += 4f)
                Shape(PrimitiveType.Cube, "Luminária", hall, new Vector3(0f, HallHeight - 0.02f, z), new Vector3(6f, 0.04f, 0.3f), lamp);
            Shape(PrimitiveType.Cube, "Claraboia", hall, new Vector3(0f, HallHeight + 2.6f, (roofEnd + HallEnd) * 0.5f), new Vector3(HallHalfWidth * 2f, 0.1f, HallEnd - roofEnd), skylight);
            foreach (float side in new[] { -1f, 1f })
                Shape(PrimitiveType.Cube, "Lanternim", hall, new Vector3(side * (HallHalfWidth + 0.15f), HallHeight + 1.3f, (roofEnd + HallEnd) * 0.5f), new Vector3(0.3f, 2.6f, HallEnd - roofEnd), wall);

            for (float z = HallStart + 3f; z < HallEnd; z += 8f)
                StoryBuild.Light("Luz da Galeria", hall, new Vector3(0f, HallHeight - 1f, z), new Color(1f, 0.94f, 0.84f), 2.4f, 14f);
            StoryBuild.Light("Luz do Átrio", hall, Atrium + Vector3.up * 6f, new Color(0.92f, 0.97f, 1f), 6f, 18f);
        }

        /// <summary>The arch the tour starts under, with the exhibition's name.</summary>
        private static void Entrance(Transform world)
        {
            var group = Group("Entrada", world).transform;
            float z = 0f;
            foreach (float side in new[] { -1f, 1f })
                Shape(PrimitiveType.Cube, "Pilar do Arco", group, new Vector3(side * 3.6f, 2.4f, z), new Vector3(0.9f, 4.8f, 0.9f), trim);
            Shape(PrimitiveType.Cube, "Verga", group, new Vector3(0f, 5.3f, z), new Vector3(8.2f, 1.2f, 0.9f), trim);
            Text("Nome da Exposição", group, new Vector3(0f, 5.3f, z - 0.47f), Quaternion.identity,
                $"{StoryContent.Banner[0]}\n<size=45%>{StoryContent.Banner[1]}</size>", 6.5f, new Color(1f, 0.92f, 0.74f), new Vector2(8f, 1.2f), font: titleFont);
            // The same name on the inside, for the shot looking back from the atrium.
            Text("Nome da Exposição (Dentro)", group, new Vector3(0f, 5.3f, z + 0.47f), Quaternion.Euler(0f, 180f, 0f),
                StoryContent.Banner[0], 6.5f, new Color(1f, 0.92f, 0.74f), new Vector2(8f, 1.2f), font: titleFont);
        }

        /// <summary>One exhibit: plinth, backdrop in the region's colour, its AI at rest, the relic under glass, the plaque.</summary>
        private static Vector3 Bay(Transform world, int index)
        {
            var (region, epoch, plaque, accent) = StoryContent.Exhibits[index];
            float side = index % 2 == 0 ? -1f : 1f;
            var at = new Vector3(side * BayX, 0f, BayZ[index]);
            var group = Group("Ala " + region, world).transform;
            var faceHall = Quaternion.Euler(0f, side < 0 ? 90f : -90f, 0f);

            var backdropMat = Lit("Museum Backdrop " + region, accent * 0.85f, 0.15f);
            Shape(PrimitiveType.Cube, "Painel de Fundo", group, new Vector3(side * (HallHalfWidth - 0.08f), 2.6f, at.z), new Vector3(0.06f, 5.2f, 5.4f), backdropMat);
            Shape(PrimitiveType.Cube, "Filete", group, new Vector3(side * (HallHalfWidth - 0.12f), 5.25f, at.z), new Vector3(0.04f, 0.06f, 5.4f), gold);
            // A TMP text reads from behind its forward axis: the wall's name faces into the wall, not out of it.
            var intoWall = Quaternion.Euler(0f, side < 0 ? -90f : 90f, 0f);
            Text("Nome da Ala", group, new Vector3(side * (HallHalfWidth - 0.13f), 5.9f, at.z), intoWall,
                region.ToUpperInvariant(), 6f, new Color(0.25f, 0.2f, 0.16f), new Vector2(5.4f, 0.9f), font: titleFont);

            var stand = Shape(PrimitiveType.Cube, "Pedestal", group, at + Vector3.up * 0.3f, new Vector3(2.8f, 0.6f, 2.8f), plinth, faceHall);
            stand.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Shape(PrimitiveType.Cube, "Borda", group, at + Vector3.up * 0.61f, new Vector3(2.84f, 0.02f, 2.84f), backdropMat, faceHall);

            // The AI that kept the region, at rest.
            var holder = Group("IA", group).transform;
            holder.SetPositionAndRotation(at + Vector3.up * 0.62f, faceHall);
            var boss = index switch { 0 => BossModels.Boss.Gilgamesh, 1 => BossModels.Boss.Zeus, 2 => BossModels.Boss.Susanoo, _ => BossModels.Boss.Tupa };
            var model = BossModels.Visual(holder, boss, 1f);
            if (model != null) StandAt(model, holder.position, 2.3f);
            else Debug.LogWarning($"[Story] {boss}'s model is missing; the {region} plinth stands empty.");

            // The relic, nearer the walkway, under a glass case on a small column.
            var relicAt = at + new Vector3(-side * 2.3f, 0f, -1.4f);
            Shape(PrimitiveType.Cube, "Coluna", group, relicAt + Vector3.up * 0.5f, new Vector3(0.6f, 1f, 0.6f), plinth);
            Relic(index, group, relicAt + Vector3.up * 1f, faceHall);
            Shape(PrimitiveType.Cube, "Vitrine", group, relicAt + Vector3.up * 1.3f, new Vector3(0.62f, 0.6f, 0.62f), glass);

            // The plaque, slanted, beside the relic.
            // A board tilted towards the walkway; the text lies on it, reading up the slope.
            var plaqueAt = at + new Vector3(-side * 2.3f, 0f, 1.3f);
            var plaqueRot = faceHall * Quaternion.Euler(55f, 0f, 0f);
            var normal = plaqueRot * Vector3.up;
            var upSlope = plaqueRot * Vector3.back;
            var boardAt = plaqueAt + Vector3.up * 1f;
            Shape(PrimitiveType.Cube, "Pé da Placa", group, plaqueAt + Vector3.up * 0.48f, new Vector3(0.12f, 0.96f, 0.12f), trim);
            Shape(PrimitiveType.Cube, "Placa", group, boardAt, new Vector3(1.1f, 0.03f, 0.75f), trim, plaqueRot);
            Text("Texto da Placa", group, boardAt + normal * 0.02f, Quaternion.LookRotation(-normal, upSlope),
                $"<b>{region}</b>\n<size=70%><i>{epoch}</i></size>\n\n<size=62%>{plaque}</size>", 0.95f, new Color(0.97f, 0.93f, 0.85f), new Vector2(1.0f, 0.68f),
                TextAlignmentOptions.TopLeft, bodyFont);

            var spotAt = at + new Vector3(-side * 1.2f, HallHeight - 0.6f, 0f);
            var spot = new GameObject("Holofote");
            spot.transform.SetParent(group, false);
            spot.transform.position = spotAt;
            spot.transform.rotation = Quaternion.LookRotation(at + Vector3.up * 1.6f - spotAt);
            var light = spot.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 48f;
            light.range = 12f;
            light.intensity = 9f;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.shadows = LightShadows.Soft;
            light.GetUniversalAdditionalLightData();
            return at;
        }

        /// <summary>Scales a model to <paramref name="height"/> metres and stands its lowest point on <paramref name="feet"/>.</summary>
        private static void StandAt(Transform model, Vector3 feet, float height)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds Measure()
            {
                var b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                return b;
            }
            var bounds = Measure();
            if (bounds.size.y > 0.01f) model.localScale *= height / bounds.size.y;
            bounds = Measure();
            model.position += new Vector3(feet.x - bounds.center.x, feet.y - bounds.min.y, feet.z - bounds.center.z);
        }

        /// <summary>The object each region's quest brought back, in simple shapes.</summary>
        private static void Relic(int index, Transform parent, Vector3 top, Quaternion facing)
        {
            switch (index)
            {
                case 0: // the lapis-lazuli tablet, standing on a little easel
                    Shape(PrimitiveType.Cube, "Tábua de Lápis-Lazúli", parent, top + Vector3.up * 0.24f, new Vector3(0.34f, 0.44f, 0.06f), lapis, facing * Quaternion.Euler(-12f, 0f, 0f));
                    Shape(PrimitiveType.Cube, "Moldura", parent, top + Vector3.up * 0.02f, new Vector3(0.4f, 0.04f, 0.16f), gold, facing);
                    break;
                case 1: // the olive crown, on a cushion
                    Shape(PrimitiveType.Cube, "Almofada", parent, top + Vector3.up * 0.04f, new Vector3(0.5f, 0.08f, 0.5f), cushion, facing);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i / 14f * Mathf.PI * 2f;
                        var leaf = top + Vector3.up * 0.11f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.17f;
                        Shape(PrimitiveType.Sphere, "Folha de Oliveira", parent, leaf, new Vector3(0.09f, 0.04f, 0.05f), olive, Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 30f, 0f));
                    }
                    break;
                case 2: // the mirror and the jewel
                    Shape(PrimitiveType.Cylinder, "Espelho", parent, top + Vector3.up * 0.25f, new Vector3(0.36f, 0.015f, 0.36f), silver, facing * Quaternion.Euler(80f, 0f, 0f));
                    Shape(PrimitiveType.Sphere, "Magatama", parent, top + Vector3.up * 0.05f + facing * new Vector3(0.16f, 0f, 0.1f), new Vector3(0.09f, 0.07f, 0.12f), jade);
                    break;
                default: // the maracá and the igaçaba
                    Shape(PrimitiveType.Sphere, "Igaçaba", parent, top + Vector3.up * 0.16f + facing * new Vector3(-0.1f, 0f, 0f), new Vector3(0.26f, 0.32f, 0.26f), clay);
                    var head = top + Vector3.up * 0.3f + facing * new Vector3(0.14f, 0f, 0.06f);
                    Shape(PrimitiveType.Sphere, "Maracá", parent, head, Vector3.one * 0.15f, cushion);
                    Shape(PrimitiveType.Cylinder, "Cabo", parent, head + Vector3.down * 0.16f, new Vector3(0.025f, 0.11f, 0.025f), wood);
                    break;
            }
        }

        /// <summary>The atrium: the Atlas globe on its pedestal under the skylight, and Navin beside it. Returns Navin.</summary>
        private static Transform AtriumCentre(Transform world)
        {
            var group = Group("Átrio", world).transform;
            Shape(PrimitiveType.Cylinder, "Base do Globo", group, Atrium + Vector3.up * 0.4f, new Vector3(3f, 0.4f, 3f), plinth).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            Shape(PrimitiveType.Cylinder, "Aro", group, Atrium + Vector3.up * 0.81f, new Vector3(3.06f, 0.01f, 3.06f), gold);
            var pivot = Group("Globo", group).transform;
            pivot.position = Atrium + Vector3.up * 2.6f;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(GlobeModelPath);
            if (model != null)
            {
                var earth = (GameObject)PrefabUtility.InstantiatePrefab(model, pivot);
                earth.name = "Terra";
                earth.transform.localPosition = Vector3.zero;
                foreach (var c in earth.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                FitTo(earth, 2.4f);
                var renderers = earth.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    var b = renderers[0].bounds;
                    foreach (var r in renderers) b.Encapsulate(r.bounds);
                    earth.transform.position += pivot.position - b.center;
                }
            }
            pivot.gameObject.AddComponent<PlanetRotator>().rotationSpeed = 6f;
            // Four gold marks: the regions, now restored.
            foreach (var (lat, lon) in new[] { (31.3f, 45.6f), (37.5f, 23.1f), (35.7f, 139.7f), (-10.8f, -52.9f) })
            {
                var dir = Quaternion.Euler(-lat, -lon, 0f) * Vector3.forward;
                Shape(PrimitiveType.Sphere, "Região", pivot, pivot.position + dir * 1.24f, Vector3.one * 0.1f, gold);
            }
            Text("Legenda do Globo", group, Atrium + new Vector3(0f, 0.45f, -1.52f), Quaternion.identity,
                "O ATLAS\n<size=60%>Quatro regiões, restauradas</size>", 2.2f, new Color(0.25f, 0.2f, 0.16f), new Vector2(2.4f, 0.6f), font: titleFont);

            // Navin, the museum's guide now: the model only, floating; no brain, no bubble.
            var navinAt = Atrium + new Vector3(2.4f, 2f, -1.6f);
            // He faces the atrium shot's camera, which is where the children are too.
            var navin = NavinModel(group, "Navin (Guia)", navinAt, new Vector3(AtriumCameraOffset.x, 0f, AtriumCameraOffset.z), NavinMuseumScale);
            navin.gameObject.AddComponent<FloatingBob>();
            StoryBuild.Light("Brilho do Navin", navin, navinAt, new Color(0.5f, 0.9f, 1f), 1.6f, 3f);
            return navin;
        }

        /// <summary>People at the exhibits and a school group around Navin. Calibration figures, as in the Núcleo.</summary>
        private static void Visitors(Transform world, List<Vector3> bays, Transform navin)
        {
            var group = Group("Visitantes", world).transform;
            var clothes = new[]
            {
                Lit("Visitor Blue", new Color(0.24f, 0.34f, 0.52f), 0.2f), Lit("Visitor Ochre", new Color(0.72f, 0.56f, 0.28f), 0.2f),
                Lit("Visitor Green", new Color(0.3f, 0.46f, 0.36f), 0.2f), Lit("Visitor Rose", new Color(0.7f, 0.42f, 0.44f), 0.2f),
                Lit("Visitor Grey", new Color(0.46f, 0.47f, 0.5f), 0.2f), Lit("Visitor Rust", new Color(0.6f, 0.3f, 0.2f), 0.2f),
            };
            int n = 0;
            Material Next() => clothes[n++ % clothes.Length];
            for (int i = 0; i < bays.Count; i++)
            {
                float side = bays[i].x < 0f ? -1f : 1f;
                // Two or three people in front of each bay, looking at it.
                var spots = new[] { new Vector3(-side * 3.4f, 0f, -0.6f), new Vector3(-side * 4.1f, 0f, 0.8f), new Vector3(-side * 3.0f, 0f, 1.9f) };
                for (int s = 0; s < (i % 2 == 0 ? 3 : 2); s++)
                {
                    var at = bays[i] + spots[s];
                    Figure(group, "Visitante", at, YawTo(at, bays[i] + Vector3.up), s == 2 ? 0.72f : 1f, Next());
                }
            }
            // The school group: an arc of children facing Navin, between him and the atrium shot's camera (so the shot
            // looks over their heads at him), and their teacher at the end of the arc.
            var ground = new Vector3(navin.position.x, 0f, navin.position.z);
            float towardCamera = YawTo(ground, ground + AtriumCameraOffset);
            for (int k = 0; k < 7; k++)
            {
                float a = towardCamera + (k / 6f - 0.5f) * 120f;
                var at = ground + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 1.9f;
                Figure(group, "Estudante", at, YawTo(at, ground), 0.66f + (k % 3) * 0.03f, Next());
            }
            // The far end of the arc, away from the globe: the near end lands her on its pedestal.
            var teacher = ground + Quaternion.Euler(0f, towardCamera - 85f, 0f) * Vector3.forward * 2.7f;
            Figure(group, "Professora", teacher, YawTo(teacher, ground), 1f, clothes[0]);
        }

        private static void Figure(Transform parent, string name, Vector3 at, float yaw, float scale, Material cloth)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FigureModelPath);
            if (model == null) return;
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            root.transform.localScale = Vector3.one * scale;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            if (!visual.TryGetComponent(out Animator animator)) animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(IdleControllerPath);
            animator.applyRootMotion = false;
            visual.AddComponent<AnimatorRandomStart>();
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = cloth;
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        // ---------------------------------------------------------------- the tour

        private static void Director(Transform world, List<Vector3> bays, Transform navin)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 300f;
            camera.fieldOfView = 50f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.9f, 0.95f);
            cameraObject.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var list = new ShotList(world, StoryContent.ShotLines);
            var navinPos = navin.position;
            void Add(Vector3 fromPos, Vector3 fromLook, Vector3 toPos, Vector3 toLook) => list.Add(fromPos, fromLook, toPos, toLook);

            // 1. Under the arch, into the gallery.
            Add(new Vector3(0f, 1.7f, -7f), new Vector3(0f, 3.6f, 4f), new Vector3(0f, 1.8f, -1.2f), new Vector3(0f, 2.1f, 12f));
            // 2-5. Each exhibit: a slow slide past the plinth, ending on the AI's face.
            foreach (var bay in bays)
            {
                float side = bay.x < 0f ? -1f : 1f;
                var face = bay + Vector3.up * 2.2f;
                Add(new Vector3(-side * 0.6f, 1.7f, bay.z - 4.2f), face + new Vector3(0f, -0.3f, 0.6f),
                    new Vector3(side * 1.6f, 1.55f, bay.z - 1.4f), face);
            }
            // 6. The atrium: Navin and the class.
            var atriumCamera = navinPos + AtriumCameraOffset;
            var between = Vector3.Lerp(Atrium + Vector3.up * 2.1f, navinPos, 0.55f);
            Add(new Vector3(-2.2f, 1.3f, Atrium.z - 9f), Atrium + Vector3.up * 2.2f, atriumCamera, between);
            // 7. A crane up and back: the whole atrium from under the roof's edge, the globe in the light.
            Add(atriumCamera, between,
                Atrium + new Vector3(-0.6f, 6.6f, -9.5f), Atrium + new Vector3(0.3f, 0.9f, 0.4f));

            Place(cameraObject.transform, list.Shots[0].from);
            var directorObject = new GameObject("Encerramento");
            var director = directorObject.AddComponent<CutsceneDirector>();
            director.role = CutsceneDirector.Role.Ending;
            director.cam = camera;
            director.openingCards = StoryContent.OpeningCards;
            director.shots = list.Shots.ToArray();
            director.titleFont = titleFont;
            director.navinName = StoryContent.Navin;
            director.finalTitle = "PROJECT ATLAS";
            director.finalSubtitle = "FIM";
            director.nextScene = AtlasProgress.GlobeScene;
        }

        private static void Place(Transform t, Transform pose) => t.SetPositionAndRotation(pose.position, pose.rotation);
    }
}
