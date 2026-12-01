using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// Wires the Brazil narrative (<c>Docs/BRAZIL_NARRATIVE_SPEC.md</c>) into the open Brazil scene: dialogue and
    /// quest triggers on the six talkers, the two new characters, the route props, the four minigame stations, the
    /// duel, the exit portal, the crater night that lifts and the bow that appears. There is no gate: the crater is
    /// open from the first minute. Idempotent: every object is found by name and updated, never duplicated.
    /// Everything new lives under <c>Narrativa (Setup)</c>.
    /// <para>
    /// Called at the end of <c>BrazilSceneBuilder.Build()</c>, or alone on an existing scene
    /// (<b>Atlas &gt; Brazil &gt; Setup Narrative In Scene</b>). Dialogue assets come from <c>Update All Content</c>.
    /// </para>
    /// <para>
    /// The props of this map are merged meshes (<c>Emit</c> fuses the tipiti, the oven and the logs into one
    /// GameObject per zone), so an interaction point cannot be wrapped around a named renderer the way Japan's
    /// <c>Fixture(..., encloses:)</c> does. So every box below is placed from the builder's own spot, and where
    /// that spot is not a landmark the builder already exposes, it reads an <c>internal</c> constant from
    /// <see cref="BrazilSceneBuilder"/> rather than recomputing the point here — the second copy of the
    /// arithmetic is what put the canoe's prompt 7.4 m from the canoe.
    /// <c>BrazilSceneWiringTests.EveryInteractionBox_HasPropGeometryInside</c> is what catches a box over empty
    /// ground, and <c>LevelPlaythroughTests.EveryInteractable_CanBeReachedOnFoot</c> one that cannot be reached.
    /// </para>
    /// </summary>
    internal static class BrazilNarrativeSetup
    {
        private const string Root = "Narrativa (Setup)";
        private const string DialogueFolder = "Assets/_Atlas/Environment/Brazil/Dialogue";
        private const string MaterialFolder = "Assets/_Atlas/Environment/Brazil/Materials";
        private const string ScenePath = "Assets/_Atlas/CulturalScenes/Brazil.unity";

        // ---------------------------------------------------------------- the builder's numbers (BrazilSceneBuilder.cs)
        private const float GroundY = -1.02f;
        private static readonly Vector2 VillageCenter = new Vector2(0f, 105f);
        private const float PalisadeRadius = 50f;
        private static readonly Vector2 FlourHouseSpot = new Vector2(78f, 120f);
        private static readonly Vector2 RocaCenter = new Vector2(95f, 105f);
        private static readonly Vector2 FallsPool = new Vector2(-134f, 234f);
        private static readonly Vector2 FishingCamp = new Vector2(-78f, -54f);
        private static readonly Vector2 GroveCenter = new Vector2(55f, -45f);
        private static readonly Vector2 PedraCenter = new Vector2(-178f, 18f);
        private const float PedraTop = 32f;
        private static readonly Vector2 CraterCenter = new Vector2(128f, -112f);
        private const float CraterDepth = 26f, MoundHeight = 1.4f;
        private const float RampStart = 90f, RampSweep = 300f, RimHeight = 1f;
        private const float RampInner = 30.6f, RampOuter = 34.6f;

        /// <summary>
        /// The scene being set up. Every <c>FindObjectsByType</c> and <c>GameObject.Find</c> below spans EVERY
        /// loaded scene, and a test run leaves other levels open, so each of them is filtered through
        /// <see cref="Mine"/>. Without it this setup reached into Japan and emptied its quest triggers in memory.
        /// </summary>
        private static Scene target;

        private static bool Mine(Component c) => c != null && c.gameObject.scene == target;

        /// <summary>Scene object -> dialogue file -> robe. A coloured NPC is a speaking NPC, and nothing else is.</summary>
        private static readonly (string npc, string file, int cloth)[] Talkers =
        {
            ("Morubixaba", "Chief", BSlot.Urucum),
            ("Pajé", "Shaman", BSlot.Jenipapo),
            ("Artesã", "Artisan", BSlot.Skin),
            ("Ancião", "Elder", BSlot.SkinDark),
            ("Agricultora", "Farmer", BSlot.Skin),
            ("Pescador", "Fisherman", BSlot.SkinDark)
        };

        // Batch mode: -executeMethod Atlas.EditorTools.Brazil.BrazilNarrativeSetup.SetupBatch
        public static void SetupBatch()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Setup();
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Atlas/Brazil/Setup Narrative In Scene")]
        public static void Setup()
        {
            var scene = EditorSceneManager.GetActiveScene();
            // A scene being built has no name yet (it is saved after this runs), but it already has its "Brasil" root.
            if (!scene.name.Contains("Brazil") && scene.GetRootGameObjects().All(r => r.name != "Brasil"))
            {
                Debug.LogWarning("[Brazil Narrative] open Brazil.unity before running this.");
                return;
            }
            Physics.SyncTransforms();
            target = scene;

            var root = (FindMine(Root) ?? new GameObject(Root)).transform;
            int done = 0, total = 0;
            void Count(bool ok) { total++; if (ok) done++; }

            Count(SetupSession(root));
            foreach (var (npc, file, _) in Talkers) Count(WireTalker(npc, file));
            StripStrangers(scene);
            Count(Sailors(root));
            Count(Tupa(root));
            Props(root, Count);
            Count(Stations());
            Count(NightAndPortal(root));
            Count(Bow(root));
            GiveAsides();

            // After everything above: it wires the duel into the arena the builder made.
            BattleSetup.SetupBrazilScene(scene);
            // The fight starts by WALKING INTO the trigger, never by already being there. There is no ritual at
            // the bottom any more, and the respawn point after a defeat sits inside the arena: arming with
            // startIfAlreadyInside on would throw the player straight back into the duel they just lost.
            foreach (var arena in Object.FindObjectsByType<BossArena>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!Mine(arena)) continue;
                arena.startIfAlreadyInside = false;
                EditorUtility.SetDirty(arena);
            }
            QuestTrailSetup.AddTo(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            foreach (Transform t in root) Debug.Log($"[Brazil Narrative] {t.name} at {t.position}");
            Debug.Log($"[Brazil Narrative] {done} of {total} pieces created or updated.");
        }

        // ------------------------------------------------------------ session

        /// <summary>
        /// What Uruk's scene has that the builder's <c>SetupPlayerAndSystems</c> does not: the option filter,
        /// dropped items, the recap card, the three HUDs and the mouth the world speaks through.
        /// </summary>
        private static bool SetupSession(Transform root)
        {
            var session = Object.FindObjectsByType<LevelSession>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(Mine);
            if (session == null)
            {
                Debug.LogWarning("[Brazil Narrative] no LevelSession in the scene.");
                return false;
            }
            if (!session.TryGetComponent(out QuestChoiceGate _)) session.gameObject.AddComponent<QuestChoiceGate>();
            if (!session.TryGetComponent(out DroppedItemSpawner _)) session.gameObject.AddComponent<DroppedItemSpawner>();
            if (!session.TryGetComponent(out LevelRecapCard _)) session.gameObject.AddComponent<LevelRecapCard>();
            QuestTrackerSceneSetup.AddToCurrentScene(); // tracker, fragment HUD, carried-item HUD on "Level Session"
            WorldMouth(root);
            EditorUtility.SetDirty(session.gameObject);
            return true;
        }

        /// <summary>
        /// The bubble the forest speaks through: one canvas, re-aimed at whoever is talking, so a person can
        /// say a farewell or an idle line without the player pressing anything. <c>NpcAside</c> needs it.
        /// </summary>
        private static void WorldMouth(Transform root)
        {
            var go = Child(root, "Fala do Mundo");
            if (!go.TryGetComponent(out WorldSpeech speech)) speech = go.AddComponent<WorldSpeech>();
            var bubble = NavigatorBubbleSetup.BuildSceneBubble(go.transform, "Bolha do Mundo", BubbleLook.Npc);
            var so = new SerializedObject(speech);
            so.FindProperty("bubble").objectReferenceValue = bubble;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(go);
        }

        // ------------------------------------------------------------ people

        private static bool WireTalker(string name, string file)
        {
            var npc = FindTalker(name);
            if (npc == null)
            {
                Debug.LogWarning($"[Brazil Narrative] talker '{name}' is not in the scene.");
                return false;
            }
            return Wire(npc, file);
        }

        private static bool Wire(GameObject npc, string file)
        {
            if (!npc.TryGetComponent(out NpcDialogue talk)) talk = npc.AddComponent<NpcDialogue>();
            var asset = Dialogue(file);
            if (asset != null) talk.dialogue = asset;
            // The trigger is what turns the opaque strings of a choice into flags, items and nodes.
            if (!npc.TryGetComponent(out QuestNpcTrigger trigger)) trigger = npc.AddComponent<QuestNpcTrigger>();
            trigger.reachesNodes = new string[0];
            EditorUtility.SetDirty(npc);
            return asset != null;
        }

        /// <summary>
        /// The talker called <paramref name="name"/>: several mute residents share the names Agricultora and
        /// Pescador, so the one with a <see cref="NpcDialogue"/> wins; on a scene built before the narrative the
        /// builder's own talker is the one nearest its spot.
        /// </summary>
        private static GameObject FindTalker(string name)
        {
            var talker = Object.FindObjectsByType<NpcDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(n => Mine(n) && n.name == name);
            if (talker != null) return talker.gameObject;
            var seed = name == "Agricultora" ? FlourHouseSpot + new Vector2(-6f, -4f)
                : name == "Pescador" ? FishingCamp + new Vector2(-4f, -1.5f)
                : VillageCenter;
            return Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(c => Mine(c) && c.name == name)
                .OrderBy(c => (new Vector2(c.transform.position.x, c.transform.position.z) - seed).sqrMagnitude)
                .Select(c => c.gameObject).FirstOrDefault();
        }

        /// <summary>
        /// Nobody reaches a node by being greeted. Anyone with a dialogue the content tables do not own gets an
        /// empty <c>reachesNodes</c>: a leftover demo NPC opening a gate by saying hello happened once in Uruk.
        /// </summary>
        private static void StripStrangers(Scene scene)
        {
            var owned = new HashSet<string>(Talkers.Select(t => t.npc)) { "Marinheiros", "Tupã" };
            foreach (var person in Object.FindObjectsByType<NpcDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // Scene-scoped on purpose. FindObjectsByType spans EVERY loaded scene, and a test run leaves other
                // levels open: an unscoped version of this emptied Japan's reachesNodes in memory, and its
                // playthrough test failed for the rest of the Editor session while Japan.unity on disk was fine.
                if (person.gameObject.scene != scene) continue;
                if (owned.Contains(person.name)) continue;
                if (!person.TryGetComponent(out QuestNpcTrigger trigger)) continue;
                if (trigger.reachesNodes == null || trigger.reachesNodes.Length == 0) continue;
                trigger.reachesNodes = new string[0];
                EditorUtility.SetDirty(person.gameObject);
            }
        }

        /// <summary>Every person who speaks gets a mouth of their own: the farewell and the idle line by distance.</summary>
        private static void GiveAsides()
        {
            foreach (var name in Talkers.Select(t => t.npc).Concat(new[] { "Marinheiros" }))
            {
                var person = FindTalker(name);
                if (person == null || !person.TryGetComponent(out NpcDialogue _)) continue;
                if (!person.TryGetComponent(out NpcAside _)) person.AddComponent<NpcAside>();
                EditorUtility.SetDirty(person);
            }
        }

        /// <summary>The sailors of the escambo, at the brazilwood grove. They host the Receipt minigame.</summary>
        private static bool Sailors(Transform root)
        {
            var spot = GroveCenter + new Vector2(-6f, -8f);
            var at = Ground(spot);
            var existing = root.Find("Marinheiros");
            var npc = existing != null ? existing.gameObject
                : BrazilSceneBuilder.NewCharacter(root, "Marinheiros", at, YawTo(spot, GroveCenter), BSlot.Fiber, null);
            if (npc == null) return false;
            npc.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, YawTo(spot, GroveCenter), 0f));
            return Wire(npc, "Sailors");
        }

        /// <summary>Tupã on the mound, hidden until the duel is won: the ending is a conversation with it.</summary>
        private static bool Tupa(Transform root)
        {
            var floor = GroundY - CraterDepth;
            var at = new Vector3(CraterCenter.x, floor + MoundHeight, CraterCenter.y);
            var target = Child(root, "Alvo: Tupã no monte").transform;
            target.SetPositionAndRotation(at, Quaternion.Euler(0f, YawTo(CraterCenter, CraterCenter + new Vector2(0f, -20f)), 0f));

            var existing = root.Find("Tupã");
            var npc = existing != null ? existing.gameObject
                : BrazilSceneBuilder.NewCharacter(root, "Tupã", at, target.eulerAngles.y, BSlot.Amethyst, null);
            if (npc == null) return false;
            bool ok = Wire(npc, "Tupa");
            if (!npc.TryGetComponent(out QuestNodeRelocator relocator)) relocator = npc.AddComponent<QuestNodeRelocator>();
            relocator.movesOnNode = "battle";
            relocator.target = target;
            relocator.hiddenUntilMoved = true;
            EditorUtility.SetDirty(npc);
            return ok;
        }

        // ------------------------------------------------------------ props

        private static void Props(Transform root, System.Action<bool> count)
        {
            // Linha A. Roots at the coivara, ~22 m from the flour house; the walk is the content.
            var coivara = RocaCenter + new Vector2(-12f, -6f);
            count(Cube(root, "Coivara", "Coivara", Ground(coivara), new Vector3(1.4f, 0.5f, 1.4f),
                "Aperte E / X para arrancar raízes", "Charred Wood"));
            // The tipiti hangs inside the flour house, at its local (-2.6, 0, -1.4) (BrazilArchitecture.FlourHouse).
            float houseYaw = YawTo(FlourHouseSpot, VillageCenter + new Vector2(PalisadeRadius, 0f));
            var tipiti = FlourHouseSpot + Rotate(new Vector2(-2.6f, -1.4f), houseYaw);
            count(Fixture(root, "Tipiti", "Tipiti", Ground(tipiti), new Vector3(2f, 2.6f, 2f), houseYaw,
                "Aperte E / X para fazer a farinha", speechY: 2.2f));

            // Linha B. The canoe at the landing, and the pool at the foot of the falls. The canoe's spot and yaw come
            // from the builder (BrazilSceneBuilder.BeachedCanoe), never from a landmark plus an offset: computing it
            // here from CanoeLanding put this box 7.4 m from the nearest canoe, on empty riverbank.
            var canoe = BrazilSceneBuilder.BeachedCanoe;
            count(Fixture(root, "Canoa de Casca", "Bark Canoe", Ground(canoe), new Vector3(2.4f, 1.6f, 6.5f),
                BrazilSceneBuilder.BeachedCanoeYaw, "Aperte E / X para ver a canoa"));
            var pool = FallsPool + new Vector2(0f, -11f);
            count(Fixture(root, "Poço da Cachoeira", "Falls Pool", Ground(pool), new Vector3(3.4f, 1.6f, 3.4f), 0f,
                "Aperte E / X para encher a cabaça"));

            // Linha C. Clay on the riverbank past the west gate, seeds on the plaza's drying racks.
            var bank = new Vector2(-62f, 106f);
            count(Cube(root, "Barranco de Barro", "Clay Bank", Ground(bank), new Vector3(1.6f, 0.6f, 1.6f),
                "Aperte E / X para tirar barro", "Clay"));
            var racks = BrazilSceneBuilder.DryingRacksSpot;
            count(Fixture(root, "Varais da Praça", "Drying Racks", Ground(racks), new Vector3(3f, 2.1f, 3f),
                YawTo(racks, VillageCenter), "Aperte E / X para pegar sementes", speechY: 2.1f));

            // Side quests. A log at the grove, the leaves on top of the rock lookout.
            var logs = GroveCenter + new Vector2(4f, -3f);
            count(Cube(root, "Toras de Pau-Brasil", "Brazilwood Logs", Ground(logs), new Vector3(2.6f, 0.7f, 1.2f),
                "Aperte E / X para carregar uma tora", "Bark"));
            count(Cube(root, "Folhas da Pedra", "Rock Leaves", new Vector3(PedraCenter.x, GroundY + PedraTop, PedraCenter.y),
                new Vector3(0.9f, 0.6f, 0.9f), "Aperte E / X para colher as folhas", "Leaf"));
        }

        private static bool Fixture(Transform root, string name, string file, Vector3 foot, Vector3 size, float yaw,
            string prompt, float speechY = 1.6f)
        {
            var go = Child(root, name);
            go.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
            if (!go.TryGetComponent(out BoxCollider box)) box = go.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            box.size = size;
            bool ok = Attach(go, file, prompt);
            if (go.TryGetComponent(out PropInteractable prop))
            {
                prop.talkPointOffset = new Vector3(0f, size.y * 0.4f, 0f);
                prop.speechPointOffset = new Vector3(0f, speechY, 0f);
                EditorUtility.SetDirty(prop);
            }
            return ok;
        }

        /// <summary>
        /// A placeholder primitive where the player picks something up: an id plus an icon is the whole item, and
        /// the source in the world is a cube until art exists (CLAUDE.md).
        /// </summary>
        private static bool Cube(Transform root, string name, string file, Vector3 foot, Vector3 size, string prompt,
            string material)
        {
            var existing = root.Find(name);
            var go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, true);
            go.transform.position = foot + Vector3.up * (size.y * 0.5f);
            go.transform.localScale = size;
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{material}.mat");
            if (mat != null && go.TryGetComponent(out MeshRenderer renderer)) renderer.sharedMaterial = mat;
            return Attach(go, file, prompt);
        }

        private static bool Attach(GameObject go, string file, string prompt)
        {
            if (!go.TryGetComponent(out PropInteractable prop)) prop = go.AddComponent<PropInteractable>();
            var asset = Dialogue(file);
            if (asset != null) prop.dialogue = asset;
            prop.promptOverride = prompt;
            prop.talkPointOffset = new Vector3(0f, 1f, 0f);
            prop.speechPointOffset = new Vector3(0f, 1.6f, 0f);
            // Nothing is reached on touch: everything comes from the player's choice, through the trigger.
            if (!go.TryGetComponent(out QuestNpcTrigger trigger)) trigger = go.AddComponent<QuestNpcTrigger>();
            trigger.reachesNodes = new string[0];
            EditorUtility.SetDirty(go);
            return asset != null;
        }

        // ------------------------------------------------------------ minigames

        private static bool Stations()
        {
            bool ok = true;

            // Linha A: the whole of making farinha, in order. Straight out of brazil_roca's facts.
            ok &= Sequence("Tipiti", "line_a.farinha", "line_a", "A farinha",
                "Mandioca-brava crua tem veneno: a ordem não é enfeite.",
                "Ralar a raiz da mandioca", "Encher o tipiti com a massa",
                "Pendurar o tipiti e puxar a ponta de baixo", "Torrar a massa no forno até virar farinha");

            // Linha B: fishing what is left in the dying backwater. It sits on the Pescador, the same way line C
            // sits on the Artesã and Uruk's receipt on the Escriba — ownsTarget stays false, or switching his
            // target off would mute him before and after the line. The gear is already on the bank beside him.
            var fisherman = FindTalker("Pescador");
            if (fisherman == null) { Warn("Pescador"); ok = false; }
            else
            {
                var station = StationOn(fisherman, MinigameKind.Fishing, "line_b.pesca", "line_b");
                // Measured against the rules, not guessed: a player who tracks the fish lands it in about 7 s
                // with roughly four fifths of the time on it and one or two slips, and a player who holds the
                // button in bursts without watching never lands it at all. The fish must stay slower than the
                // bracket's own rise and fall (0.56 / 0.44) or no amount of skill catches it.
                station.fishingSeconds = 5f;
                station.fishingBarFraction = 0.22f;
                station.fishingFishSpeed = 0.32f;
                station.fishingDrain = 0.09f;
                station.fishingTitle = "O fundo do remanso";
                station.fishingHint = "Segure ESPAÇO (ou CIMA / W) para subir o colchete; solte e ele desce. " +
                                      "Em cima do peixe, a fisgada enche; fora dele, ele vai escapando e você " +
                                      "perde o que já tinha.";
                station.fishingReadouts = new[]
                {
                    "Fisgou. O peixe veio para a mão, e deu trabalho.",
                    "Em cima dele. A fisgada está pegando.",
                    "Ele foi {0}. Acompanhe.",
                    "Escapando {0}. Acompanhe antes de perder a fisgada."
                };
                EditorUtility.SetDirty(fisherman);
            }

            // Linha C: the red of urucum and the black of jenipapo over the pale ground. It sits on the Artesã —
            // ownsTarget stays false, or switching her target off would mute her before and after the line.
            var artisan = FindTalker("Artesã");
            if (artisan == null) { Warn("Artesã"); ok = false; }
            else
            {
                var station = StationOn(artisan, MinigameKind.Mosaic, "line_c.pintura", "line_c");
                station.mosaicSize = new Vector2Int(8, 5);
                EditorUtility.SetDirty(artisan);
            }

            // Side quest: the count of the escambo, on the sailors themselves.
            var sailors = FindTalker("Marinheiros");
            if (sailors == null) { Warn("Marinheiros"); ok = false; }
            else
            {
                var station = StationOn(sailors, MinigameKind.Receipt, "side.escambo.conta", "escambo");
                station.lineLabels = new[] { "toras de ibirapitanga", "machados de ferro", "facas" };
                station.lineCounts = new[] { 6, 2, 3 };
                EditorUtility.SetDirty(sailors);
            }

            return ok;
        }

        private static bool Sequence(string host, string solves, string opens, string title, string hint,
            params string[] steps)
        {
            var go = FindTarget(host);
            if (go == null) { Warn(host); return false; }
            var station = StationOn(go, MinigameKind.Sequence, solves, opens);
            station.sequenceTitle = title;
            station.sequenceHint = hint;
            station.sequenceSteps = steps;
            EditorUtility.SetDirty(go);
            return true;
        }

        private static MinigameStation StationOn(GameObject go, MinigameKind kind, string solves, string opens)
        {
            if (!go.TryGetComponent(out MinigameStation station)) station = go.AddComponent<MinigameStation>();
            station.kind = kind;
            station.solvesNode = solves;
            station.ownsTarget = false;
            station.opensOnChoice = opens;
            EditorUtility.SetDirty(go);
            return station;
        }

        private static GameObject FindTarget(string name) =>
            Object.FindObjectsByType<InteractableTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => Mine(t) && t.name == name)?.gameObject;

        /// <summary>A root-level object of the scene being set up, by name.</summary>
        private static GameObject FindMine(string name)
        {
            if (!target.IsValid()) return GameObject.Find(name);
            foreach (var root in target.GetRootGameObjects())
            {
                if (root.name == name) return root;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t.gameObject;
            }
            return null;
        }

        private static void Warn(string name) =>
            Debug.LogWarning($"[Brazil Narrative] '{name}' is not in the scene; its minigame was skipped.");

        // ------------------------------------------------------------ gate, night, portal, bow

        /// <summary>The crater's own night lifts when the duel is won, and the portal opens on the ending.</summary>
        private static bool NightAndPortal(Transform root)
        {
            var targets = new List<GameObject>();
            foreach (var name in new[] { "Noite da Cratera", "Noite de Tupã (Volume Local)" })
            {
                var go = FindMine(name);
                if (go != null) targets.Add(go);
                else Debug.LogWarning($"[Brazil Narrative] '{name}' is not in the scene; it will not lift with the duel.");
            }
            if (targets.Count > 0)
            {
                var host = Child(root, "Fim da Noite (Ativador)");
                QuestNodeActivator.Configure(host, targets.ToArray(), null, null, new[] { "battle" }, null);
            }

            var portal = Child(root, "Portal de Saída");
            // On the crater floor beside the mound, not on top of it: a portal on a mound is out of reach.
            var spot = CraterCenter + new Vector2(-9f, 0f);
            portal.transform.SetPositionAndRotation(new Vector3(spot.x, GroundY - CraterDepth, spot.y), Quaternion.identity);
            if (!portal.TryGetComponent(out BoxCollider box)) box = portal.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.5f, 0f);
            box.size = new Vector3(3.4f, 3f, 6f);

            var glow = Child(portal.transform, "Brilho");
            if (!glow.TryGetComponent(out MeshFilter filter))
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                filter = glow.AddComponent<MeshFilter>();
                filter.sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
            }
            if (!glow.TryGetComponent(out MeshRenderer renderer)) renderer = glow.AddComponent<MeshRenderer>();
            // "Spirit Glow" is what CreatePalette names this slot, so that is the asset on disk; asking for
            // "Glow.mat" silently fell through to Amethyst and the portal glowed purple instead of white.
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Spirit Glow.mat")
                      ?? AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Amethyst.mat");
            if (mat != null) renderer.sharedMaterial = mat;
            glow.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            glow.transform.localScale = new Vector3(0.08f, 3f, 2.4f);

            if (!portal.TryGetComponent(out LevelExitPortal exit)) exit = portal.AddComponent<LevelExitPortal>();
            exit.enabledOnNode = "ending";
            exit.showWhenOpen = new[] { glow };
            EditorUtility.SetDirty(portal);
            return true;
        }

        /// <summary>The bow is on the player's back from the first minute; it appears only when line B closes.</summary>
        private static bool Bow(Transform root)
        {
            var player = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(Mine);
            var parts = player == null ? new GameObject[0]
                : player.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == "Bow" || t.name == "Arrow").Select(t => t.gameObject).ToArray();
            if (parts.Length == 0)
            {
                Debug.LogWarning("[Brazil Narrative] no 'Bow'/'Arrow' under the player " +
                                 "(Atlas > Player > Use Brazil Model In Open Scene first); it stays visible.");
                return false;
            }
            var host = Child(root, "Arco (Ativador)");
            QuestNodeActivator.Configure(host, parts, new[] { "line_b.complete" }, null, null, null);
            foreach (var part in parts)
            {
                part.SetActive(false);
                EditorUtility.SetDirty(part);
            }
            return true;
        }

        // ------------------------------------------------------------ helpers

        private static DialogueAsset Dialogue(string file)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>($"{DialogueFolder}/{file}.asset");
            if (asset == null)
                Debug.LogWarning($"[Brazil Narrative] '{DialogueFolder}/{file}.asset' missing. " +
                                 "Run Atlas > Brazil > Update All Content first.");
            return asset;
        }

        private static GameObject Child(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>The ground at <paramref name="xz"/>: the terrain under it, or the flat level if there is none.</summary>
        private static Vector3 Ground(Vector2 xz)
        {
            var terrain = Terrain.activeTerrain;
            float y = terrain == null ? GroundY
                : terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + terrain.transform.position.y;
            return new Vector3(xz.x, y, xz.y);
        }

        private static float YawTo(Vector2 from, Vector2 target) =>
            Mathf.Atan2(target.x - from.x, target.y - from.y) * Mathf.Rad2Deg;

        /// <summary>A local (x, z) offset turned by a Y rotation, the way the builder's AddProp places a recipe.</summary>
        private static Vector2 Rotate(Vector2 local, float yaw)
        {
            float c = Mathf.Cos(yaw * Mathf.Deg2Rad), s = Mathf.Sin(yaw * Mathf.Deg2Rad);
            return new Vector2(local.x * c + local.y * s, -local.x * s + local.y * c);
        }
    }
}
