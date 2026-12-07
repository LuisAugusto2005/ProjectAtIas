using Atlas.Core;
using Atlas.UI;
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
    /// <b>Atlas &gt; Story &gt; Build Intro Scene</b>: regenerates <c>AtlasIntro.unity</c> whole, the Núcleo do Atlas.
    /// <para>
    /// A cutscene, not a level: a holographic room floating in space, inside the simulation, seen through the eyes of
    /// the technician waking in the sync cradle. The coordinator flickers into her projector and explains where they
    /// are and what went wrong, Navin materialises at his console and says his first words, the globe opens its beam
    /// and the camera dives into it. A <see cref="CutsceneDirector"/> in the <see cref="CutsceneDirector.Role.Intro"/>
    /// role plays it, records the intro as done (<see cref="AtlasProgress"/>) and opens the globe on the regions.
    /// What appears in a shot is one of its cues, switched off until then and grown in by a <see cref="Materialize"/>.
    /// Lines come from <see cref="StoryContent"/>; edit that, not the scene.
    /// </para>
    /// </summary>
    public static class IntroSceneBuilder
    {
        public const string ScenePath = ScenesFolder + "/" + AtlasProgress.IntroScene + ".unity";
        private const string GlobeModelPath = "Assets/_Atlas/Models/Menu/Earth/NiceEarth.fbx";
        private const string SpaceSkyboxPath = "Assets/_Atlas/Models/Menu/SM_DarkSpaceSkybox.mat";
        private const string FigureModelPath = "Assets/_Atlas/Models/Player/Placeholder/_CharacterCubeGuy.fbx";
        private const string IdleControllerPath = "Assets/_Atlas/Dialogue/GuideIdle.controller";

        private const float GroundY = -1.02f;
        private const float EyeHeight = 1.65f;
        // Where the technician wakes, facing +z; the room is centred on the globe.
        private static readonly Vector3 Cradle = new Vector3(0.49f, GroundY, -1.26f);
        private static readonly Vector3 Center = new Vector3(0f, GroundY, 12f);
        private const float RoomRadius = 18f;
        private const float GlobeHeight = 4.1f;
        private static readonly Vector3 GlobeConsoleSpot = new Vector3(0f, GroundY, 8.4f);
        private static readonly Vector3 ProjectorSpot = new Vector3(5.2f, GroundY, 5f);
        private static readonly Vector3 NavigatorConsoleSpot = new Vector3(-5.2f, GroundY, 5.4f);
        // Navin's close-up: where the camera ends, relative to him (and so where he looks). From the outer side, so the
        // console sits behind him and the room's centre fills the background.
        private static readonly Vector3 NavinCameraOffset = new Vector3(-1.75f, -0.1f, -2.25f);
        private const float NavinScale = 1.7f;

        private static readonly Color Cyan = new Color(0.35f, 0.95f, 1f);
        private static readonly Color Alarm = new Color(1f, 0.32f, 0.28f);

        private static Material floor, line, lineDim, glass, holo, holoFaint, beam, metal, alarmLine;

        [MenuItem("Atlas/Story/Build Intro Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Rebuild intro scene",
                    "AtlasIntro.unity is regenerated whole; manual edits to it are lost.\n\nLines come from StoryContent.cs.", "Rebuild", "Cancel"))
                return;
            Build();
        }

        // Batch: -executeMethod Atlas.EditorTools.Story.IntroSceneBuilder.Build
        public static void Build()
        {
            Folders();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Materials();

            var world = Group("Núcleo do Atlas").transform;
            Environment(world);
            Room(world);
            SyncCradle(world);
            var beamCue = Globe(world);
            var navinDock = NavigatorConsole(world);
            var coordinator = CoordinatorHologram(world);
            Panels(world);
            var navin = Navin(world, navinDock);
            Director(world, coordinator, navin, beamCue);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            MusicEntry(AtlasProgress.IntroScene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Story] Intro scene built and saved to {ScenePath}.");
        }

        // ---------------------------------------------------------------- look

        private static void Materials()
        {
            floor = Lit("Core Floor", new Color(0.025f, 0.045f, 0.07f), 0.88f, 0.2f);
            metal = Lit("Core Metal", new Color(0.08f, 0.12f, 0.16f), 0.7f, 0.5f);
            line = Neon("Core Line", Cyan, 2.4f);
            lineDim = Neon("Core Line Dim", Cyan, 0.7f);
            alarmLine = Neon("Core Alarm", Alarm, 2.2f);
            glass = Hologram("Core Glass", Cyan, 0.06f, 1f);
            holo = Hologram("Core Hologram", Cyan, 0.55f, 1.4f);
            holoFaint = Hologram("Core Hologram Faint", Cyan, 0.12f, 1.2f);
            beam = Hologram("Core Beam", new Color(0.7f, 1f, 1f), 0.35f, 2f);
        }

        private static void Environment(Transform world)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SpaceSkyboxPath);
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.1f, 0.16f, 0.22f);
            RenderSettings.fog = false;

            var sunObject = new GameObject("Luz Principal");
            sunObject.transform.SetParent(world, false);
            sunObject.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.62f, 0.8f, 1f);
            sun.intensity = 0.55f;
            sun.shadows = LightShadows.Soft;
            sun.GetUniversalAdditionalLightData();
            RenderSettings.sun = sun;
            DynamicGI.UpdateEnvironment();

            Volume(world, "Core Post Processing", bloom: 1.3f, exposure: 0.2f, vignette: 0.32f, tint: new Color(0.92f, 1f, 1f));
        }

        /// <summary>The floor disc, its glowing grid and the ring of pillars of light around the edge.</summary>
        private static void Room(Transform world)
        {
            var room = Group("Sala", world).transform;
            var disc = Shape(PrimitiveType.Cylinder, "Piso", room, Center + Vector3.down * 0.05f, new Vector3(RoomRadius * 2f + 1f, 0.05f, RoomRadius * 2f + 1f), floor);
            disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            disc.GetComponent<MeshRenderer>().receiveShadows = true;

            float y = GroundY + 0.005f;
            var at = new Vector3(Center.x, y, Center.z);
            foreach (var r in new[] { 3.4f, 6.5f, 10.5f, 14.5f })
                RingObject($"Anel {r:0.0}", room, at, r - 0.03f, r + 0.03f, lineDim);
            RingObject("Anel da Borda", room, at, RoomRadius - 0.6f, RoomRadius - 0.45f, line);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var mid = at + dir * ((3.4f + RoomRadius - 0.6f) * 0.5f);
                Shape(PrimitiveType.Cube, "Raio", room, mid, new Vector3(0.05f, 0.002f, RoomRadius - 4f), lineDim, Quaternion.Euler(0f, a, 0f));
            }
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var foot = Center + dir * (RoomRadius + 0.4f);
                float h = i % 2 == 0 ? 7f : 4.5f;
                Shape(PrimitiveType.Cube, "Pilar", room, foot + Vector3.up * (h * 0.5f), new Vector3(0.12f, h, 0.12f), i % 2 == 0 ? line : lineDim, Quaternion.Euler(0f, a, 0f));
                Shape(PrimitiveType.Cube, "Véu", room, foot + Vector3.up * 2.4f - dir * 0.05f, new Vector3(3.6f, 4.8f, 0.02f), glass, Quaternion.Euler(0f, a, 0f));
            }
        }

        /// <summary>Where the technician wakes: a glowing cradle on the floor, under the first shot's camera.</summary>
        private static void SyncCradle(Transform world)
        {
            var cradle = Group("Berço de Sincronização", world).transform;
            var at = Cradle + Vector3.up * 0.01f;
            RingObject("Aro", cradle, at, 1.25f, 1.4f, line);
            RingObject("Aro Interno", cradle, at, 0.9f, 0.94f, lineDim);
            Shape(PrimitiveType.Cylinder, "Base", cradle, at + Vector3.down * 0.004f, new Vector3(2.5f, 0.004f, 2.5f), holoFaint);
            StoryBuild.Light("Luz do Berço", cradle, at + Vector3.up * 1.2f, Cyan, 2.2f, 5f);
        }

        /// <summary>The globe on its platform and the console in front of it. Returns the transfer beam, switched off.</summary>
        private static GameObject Globe(Transform world)
        {
            var group = Group("Globo do Atlas", world).transform;
            var at = new Vector3(Center.x, GroundY, Center.z);
            RingObject("Plataforma", group, at + Vector3.up * 0.006f, 1.9f, 2.4f, line);
            RingObject("Plataforma Interna", group, at + Vector3.up * 0.006f, 0.95f, 1.0f, lineDim);
            Shape(PrimitiveType.Cylinder, "Emissor", group, at + Vector3.up * 0.01f, new Vector3(1.8f, 0.01f, 1.8f), holoFaint);

            var pivot = Group("Planeta", group).transform;
            pivot.position = at + Vector3.up * GlobeHeight;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(GlobeModelPath);
            if (model != null)
            {
                var earth = (GameObject)PrefabUtility.InstantiatePrefab(model, pivot);
                earth.name = "Terra";
                earth.transform.localPosition = Vector3.zero;
                foreach (var c in earth.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                FitTo(earth, 2.8f);
                // Centre the mesh on the pivot whatever the model's own origin.
                var renderers = earth.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    var b = renderers[0].bounds;
                    foreach (var r in renderers) b.Encapsulate(r.bounds);
                    earth.transform.position += pivot.position - b.center;
                }
            }
            else Debug.LogWarning($"[Story] {GlobeModelPath} is missing; the globe is only its shell.");
            Shape(PrimitiveType.Sphere, "Casca", pivot, pivot.position, Vector3.one * 3.15f, holoFaint);
            pivot.gameObject.AddComponent<PlanetRotator>().rotationSpeed = 8f;
            var bob = Group("Órbita", group);
            pivot.SetParent(bob.transform, true);
            bob.AddComponent<FloatingBob>();

            // Four red marks around the globe: the four regions in trouble.
            foreach (var (lat, lon) in new[] { (31.3f, 45.6f), (37.5f, 23.1f), (35.7f, 139.7f), (-10.8f, -52.9f) })
            {
                var dir = Quaternion.Euler(-lat, -lon, 0f) * Vector3.forward;
                Shape(PrimitiveType.Sphere, "Anomalia", pivot, pivot.position + dir * 1.45f, Vector3.one * 0.14f, alarmLine);
            }
            StoryBuild.Light("Luz do Globo", group, at + Vector3.up * GlobeHeight, Cyan, 6f, 12f);

            // The transfer: a beam from the emitter up into the globe, grown in when the coordinator opens it.
            var beamGroup = Group("Feixe de Transferência", group);
            beamGroup.transform.position = at;
            Shape(PrimitiveType.Cylinder, "Coluna", beamGroup.transform, at + Vector3.up * (GlobeHeight * 0.5f), new Vector3(1.5f, GlobeHeight * 0.5f, 1.5f), beam);
            Shape(PrimitiveType.Cylinder, "Núcleo", beamGroup.transform, at + Vector3.up * (GlobeHeight * 0.5f), new Vector3(0.5f, GlobeHeight * 0.5f, 0.5f), beam);
            StoryBuild.Light("Brilho", beamGroup.transform, at + Vector3.up * 1.2f, new Color(0.7f, 1f, 1f), 5f, 6f, flicker: true);
            var ring = RingObject("Onda", beamGroup.transform, at + Vector3.up * 0.02f, 0.9f, 1f, line);
            var grow = beamGroup.AddComponent<Materialize>();
            grow.seconds = 1.6f;
            grow.flickerPart = 0.4f;
            grow.burst = ring.transform;
            grow.burstScale = 4f;
            ring.SetActive(false);
            beamGroup.SetActive(false);

            var console = Group("Console do Globo", world);
            console.transform.SetPositionAndRotation(GlobeConsoleSpot, Quaternion.Euler(0f, 180f, 0f));
            Desk(console.transform, "Mesa", 1.4f);
            return beamGroup;
        }

        /// <summary>A slanted desk on a pedestal with a glowing screen, the shape both consoles share.</summary>
        private static void Desk(Transform parent, string name, float width)
        {
            var at = parent.position;
            var rot = parent.rotation;
            Shape(PrimitiveType.Cube, name + " Pé", parent, at + Vector3.up * 0.45f, new Vector3(width * 0.35f, 0.9f, 0.35f), metal, rot);
            Shape(PrimitiveType.Cube, name + " Tampo", parent, at + rot * new Vector3(0f, 1.0f, 0f), new Vector3(width, 0.06f, 0.7f), metal, rot * Quaternion.Euler(24f, 0f, 0f));
            Shape(PrimitiveType.Cube, name + " Tela", parent, at + rot * new Vector3(0f, 1.035f, 0f), new Vector3(width * 0.88f, 0.012f, 0.56f), holo, rot * Quaternion.Euler(24f, 0f, 0f));
            Shape(PrimitiveType.Cube, name + " Friso", parent, at + rot * new Vector3(0f, 0.02f, 0f), new Vector3(width * 0.6f, 0.02f, 0.5f), line, rot);
        }

        /// <summary>The Navigator's console and the dock beside it. Returns the dock's centre on the floor.</summary>
        private static Vector3 NavigatorConsole(Transform world)
        {
            var console = Group("Console do Navegador", world);
            console.transform.SetPositionAndRotation(NavigatorConsoleSpot, Quaternion.Euler(0f, YawTo(NavigatorConsoleSpot, Cradle), 0f));
            Desk(console.transform, "Mesa", 1.2f);
            var dock = console.transform.position + console.transform.rotation * new Vector3(0.95f, 0f, -0.35f);
            RingObject("Doca do Navin", console.transform, dock + Vector3.up * 0.01f, 0.4f, 0.48f, line);
            Shape(PrimitiveType.Cylinder, "Coluna da Doca", console.transform, dock + Vector3.up * 0.45f, new Vector3(0.5f, 0.45f, 0.5f), holoFaint);
            StoryBuild.Light("Luz do Console", console.transform, console.transform.position + Vector3.up * 1.8f, Cyan, 2f, 5f);
            return dock;
        }

        /// <summary>
        /// The coordinator, projected: the calibration figure in hologram light above her projector. Switched off; the
        /// second shot flickers her in. Returns her (the object a shot cues).
        /// </summary>
        private static GameObject CoordinatorHologram(Transform world)
        {
            var group = Group("Projetor da Coordenação", world).transform;
            var at = ProjectorSpot;
            Shape(PrimitiveType.Cylinder, "Projetor", group, at + Vector3.up * 0.06f, new Vector3(1.3f, 0.06f, 1.3f), metal);
            RingObject("Aro do Projetor", group, at + Vector3.up * 0.125f, 0.55f, 0.65f, line);
            StoryBuild.Light("Luz do Projetor", group, at + Vector3.up * 0.4f, Cyan, 1.2f, 2.5f);

            var npc = Group("Coordenadora", group);
            npc.transform.SetPositionAndRotation(at + Vector3.up * 0.12f, Quaternion.Euler(0f, YawTo(ProjectorSpot, Cradle + new Vector3(1f, 0f, 1.5f)), 0f));
            Shape(PrimitiveType.Cylinder, "Cone de Luz", npc.transform, at + Vector3.up * 1.15f, new Vector3(1.1f, 1.05f, 1.1f), holoFaint);
            StoryBuild.Light("Luz da Coordenadora", npc.transform, at + Vector3.up * 2.2f, Cyan, 3f, 5f, flicker: true);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FigureModelPath);
            if (model != null)
            {
                var figure = (GameObject)PrefabUtility.InstantiatePrefab(model, npc.transform);
                figure.name = "Holograma";
                figure.transform.localPosition = Vector3.zero;
                figure.transform.localRotation = Quaternion.identity;
                foreach (var t in figure.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
                if (!figure.TryGetComponent(out Animator animator)) animator = figure.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(IdleControllerPath);
                animator.applyRootMotion = false;
                foreach (var renderer in figure.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = holo;
                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                figure.AddComponent<FloatingBob>();
            }
            var ring = RingObject("Onda", npc.transform, at + Vector3.up * 0.14f, 0.5f, 0.56f, line);
            var appear = npc.AddComponent<Materialize>();
            appear.seconds = 1.5f;
            appear.burst = ring.transform;
            appear.burstScale = 3.2f;
            ring.SetActive(false);
            npc.SetActive(false);
            return npc;
        }

        /// <summary>Navin above his dock: the game's model, switched off until the console brings him online.</summary>
        private static GameObject Navin(Transform world, Vector3 dock)
        {
            var at = dock + Vector3.up * 1.35f;
            var navin = NavinModel(world, "Navin", at, NavinCameraOffset, NavinScale);
            navin.gameObject.AddComponent<FloatingBob>();
            StoryBuild.Light("Brilho do Navin", navin, at, new Color(0.5f, 0.9f, 1f), 2.4f, 3.5f);
            var ring = RingObject("Onda", navin, at, 0.3f, 0.34f, line);
            ring.transform.rotation = Quaternion.FromToRotation(Vector3.up, navin.forward); // standing, facing the camera
            var appear = navin.gameObject.AddComponent<Materialize>();
            appear.seconds = 1.3f;
            appear.flickerPart = 0.6f;
            appear.burst = ring.transform;
            appear.burstScale = 2.6f;
            ring.SetActive(false);
            navin.gameObject.SetActive(false);
            return navin.gameObject;
        }

        /// <summary>Floating screens: the project's name, the four regions on alarm, and the date of the delivery.</summary>
        private static void Panels(Transform world)
        {
            var panels = Group("Painéis", world).transform;
            var head = Center + new Vector3(0f, 8.2f, RoomRadius - 2.5f);
            Shape(PrimitiveType.Cube, "Tela do Título", panels, head, new Vector3(12f, 2.6f, 0.02f), glass);
            Text("Título", panels, head + Vector3.back * 0.05f, Quaternion.identity,
                "PROJETO ATLAS\n<size=40%>NÚCLEO DE IMERSÃO  •  4 REGIÕES  •  ESTADO: <color=#FF6B5E>INSTÁVEL</color></size>", 11f, Color.white, new Vector2(12f, 2.6f));

            var cards = new[]
            {
                ("URUK", "c. 2700 a.C.", "cidade congelada", -62f),
                ("GRÉCIA", "séc. V a.C.", "trégua suspensa", -22f),
                ("JAPÃO", "c. 1600 a 1650", "sol encoberto", 22f),
                ("BRASIL", "c. 1500", "noite sem fim", 62f),
            };
            foreach (var (name, epoch, anomaly, angle) in cards)
            {
                // Arranged on an arc behind the globe, each turned towards the cradle.
                var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var at = Center + dir * 6.4f + Vector3.up * 3.2f;
                var rot = Quaternion.LookRotation(at - new Vector3(Cradle.x, at.y, Cradle.z));
                var card = Group("Painel " + name, panels);
                card.transform.SetPositionAndRotation(at, rot);
                Shape(PrimitiveType.Cube, "Vidro", card.transform, at, new Vector3(2.4f, 1.3f, 0.02f), glass, rot);
                Shape(PrimitiveType.Cube, "Friso", card.transform, at + rot * new Vector3(0f, -0.62f, 0f), new Vector3(2.4f, 0.03f, 0.03f), alarmLine, rot);
                Text("Texto", card.transform, at + rot * new Vector3(0f, 0.02f, -0.03f), rot,
                    $"<b>{name}</b>\n<size=60%>{epoch}</size>\n<size=55%><color=#FF6B5E>ANOMALIA: {anomaly}</color></size>",
                    3.4f, new Color(0.85f, 0.98f, 1f), new Vector2(2.2f, 1.2f));
                card.AddComponent<FloatingBob>();
            }

            var note = Center + new Vector3(-9f, 2.6f, -3f);
            var noteRot = Quaternion.LookRotation(note - new Vector3(Cradle.x, note.y, Cradle.z));
            Shape(PrimitiveType.Cube, "Tela do Cronograma", panels, note, new Vector3(2.8f, 1.4f, 0.02f), glass, noteRot);
            Text("Cronograma", panels, note + noteRot * new Vector3(0f, 0f, -0.03f), noteRot,
                "<b>CRONOGRAMA</b>\n<size=60%>Entrega ao museu: quando as 4 regiões estiverem estáveis.\nRegiões estáveis: <color=#FF6B5E>0 de 4</color></size>",
                2.6f, new Color(0.85f, 0.98f, 1f), new Vector2(2.6f, 1.3f));
        }

        // ---------------------------------------------------------------- the cutscene

        /// <summary>The camera, the seven shots and the director. Shot order matches <see cref="StoryContent.IntroShotLines"/>.</summary>
        private static void Director(Transform world, GameObject coordinator, GameObject navin, GameObject beamCue)
        {
            var camera = CutsceneCamera(55f, 1000f);
            var list = new ShotList(world, StoryContent.IntroShotLines);

            var eye = Cradle + Vector3.up * EyeHeight;
            var head = ProjectorSpot + Vector3.up * 1.8f;
            var globe = Center + Vector3.up * GlobeHeight;
            var navinAt = navin.transform.position;
            var navinCamera = navinAt + NavinCameraOffset;
            var lookAhead = new Vector3(0.2f, 1.4f, 12f);
            var turnedTo = new Vector3(1.5f, GroundY + 1.62f, 0.3f);
            var globeView = new Vector3(-0.9f, GroundY + 1.75f, 5.4f);
            var globeLook = new Vector3(0f, GroundY + 2.6f, 12f);

            // 1. Eyes open in the cradle, looking up, and rise to face the globe.
            list.Add(Cradle + new Vector3(0f, 0.45f, 0f), Cradle + new Vector3(0.1f, 2.2f, 3.2f), eye, lookAhead, minSeconds: 6f);
            // 2. The voice comes from the right: the head turns, and she flickers into the projector.
            list.Add(eye, lookAhead, turnedTo, head, minSeconds: 7f, continuous: true, cues: new[] { coordinator }, cueDelay: 1.2f);
            // 3. The four regions on alarm, behind the globe: a slow slide past the cards.
            // Far enough back that the coordinator, on the right, is a figure in the room and not a blur.
            list.Add(new Vector3(-4.2f, GroundY + 2.2f, -0.6f), new Vector3(-3f, GroundY + 3.1f, 14f),
                new Vector3(2.6f, GroundY + 2.2f, -0.6f), new Vector3(2f, GroundY + 3.1f, 14f), minSeconds: 9f);
            // 4. Back to her, closer: what has to be done, and why it cannot be switched off.
            list.Add(new Vector3(3.0f, GroundY + 1.45f, 2.5f), head, new Vector3(3.75f, GroundY + 1.6f, 3.35f), head + Vector3.down * 0.1f);
            // 5. The console: she releases the Navigator and Navin materialises over his dock.
            list.Add(navinAt + new Vector3(-2.6f, 0.4f, -3.4f), navinAt + Vector3.down * 0.3f,
                navinCamera, navinAt, minSeconds: 8f, cues: new[] { navin }, cueDelay: 2.6f);
            // 6. The globe: the beam grows from the emitter while she opens the transfer.
            list.Add(new Vector3(-2.8f, GroundY + 1.9f, 3.2f), globe, globeView, globeLook, minSeconds: 7f, cues: new[] { beamCue }, cueDelay: 1f);
            // 7. Into the light.
            list.Add(globeView, globeLook, new Vector3(0f, GroundY + 2.3f, 10.9f), globe + Vector3.forward * 0.2f, minSeconds: 3.2f, continuous: true);

            camera.transform.SetPositionAndRotation(list.Shots[0].from.position, list.Shots[0].from.rotation);
            var director = new GameObject("Abertura").AddComponent<CutsceneDirector>();
            director.role = CutsceneDirector.Role.Intro;
            director.cam = camera;
            director.openingCards = StoryContent.IntroCards;
            director.shots = list.Shots.ToArray();
            director.navinName = StoryContent.Navin;
            director.nextScene = AtlasProgress.GlobeScene;
        }
    }
}
