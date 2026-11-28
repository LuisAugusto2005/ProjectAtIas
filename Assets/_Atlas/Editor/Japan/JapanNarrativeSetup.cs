using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using L = Atlas.EditorTools.Japan.JapanSceneBuilder.Layout;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// Wires the Feudal Japan narrative (<c>Docs/JAPAN_NARRATIVE_SPEC.md</c>) into the open Japan scene: dialogue and
    /// quest triggers on the talkers, the three new characters, the route props, the four minigame stations, the
    /// bridge gate, the duel, the exit portal, the storm that stops, the katana that appears. Idempotent: every object
    /// is found by name and updated, never duplicated. Everything new lives under <c>Narrativa (Setup)</c>.
    /// <para>
    /// Called at the end of <c>JapanSceneBuilder.Build()</c>, or alone on an existing scene
    /// (<b>Atlas > Japan > Setup Narrative In Scene</b>). Dialogue assets come from <c>Update All Content</c>.
    /// </para>
    /// </summary>
    internal static class JapanNarrativeSetup
    {
        private const string Root = "Narrativa (Setup)";
        private const string DialogueFolder = "Assets/_Atlas/Environment/Japan/Dialogue";
        private const string MaterialFolder = "Assets/_Atlas/Environment/Japan/Materials";
        private const string ScenePath = "Assets/_Atlas/CulturalScenes/Japan.unity";
        // Same placeholder body Mesopotamia uses for its king: the cheapest "boss look" there is.
        private const string BossModel = "Assets/_Atlas/Models/Bosses/Mesopotamia/Placeholder/GilgameshPlaceholder.fbx";

        private static readonly string[] News = { "vale.news" };

        /// <summary>Scene object -> dialogue file -> robe. The robe is what tells the player this person speaks.</summary>
        private static readonly (string npc, string file, int cloth)[] Talkers =
        {
            ("Samurai", "Samurai", JSlot.ClothIndigo),
            ("Miko", "Miko", JSlot.ClothRed),
            ("Monge", "Monk", JSlot.ClothBrown),
            ("Mestre do Chá", "Tea Master", JSlot.ClothBrown),
            ("Agricultora", "Farmer", JSlot.ClothIndigo),
            ("Pescador", "Fisherman", JSlot.ClothIndigo),
            ("Ferreiro", "Swordsmith", JSlot.ClothBrown),
            ("Ator de Nô", "Noh Actor", JSlot.ClothWhite),
            ("Viajante", "Traveler", JSlot.ClothOchre),
            ("Náufrago", "Castaway", JSlot.ClothTeal),
        };

        // Batch mode: -executeMethod Atlas.EditorTools.Japan.JapanNarrativeSetup.SetupBatch
        public static void SetupBatch()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Setup();
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Atlas/Japan/Setup Narrative In Scene")]
        public static void Setup()
        {
            var scene = EditorSceneManager.GetActiveScene();
            // A scene being built has no name yet (it is saved after this runs), but it already has its "Japão" root.
            if (!scene.name.Contains("Japan") && GameObject.Find("Japão") == null)
            {
                Debug.LogWarning("[Japan Narrative] open Japan.unity before running this.");
                return;
            }
            Physics.SyncTransforms();

            var root = (GameObject.Find(Root) ?? new GameObject(Root)).transform;
            int done = 0, total = 0;
            void Count(bool ok) { total++; if (ok) done++; }

            Count(SetupSession());
            foreach (var talker in Talkers.Where(t => t.npc != "Náufrago")) Count(WireTalker(talker.npc, talker.file));
            Count(Castaway(root));
            Count(Susanoo(root));
            SpreadTheNews();
            Props(root, Count);
            Count(Station("Ferreiro", MinigameKind.Sequence, "line_a.forged", "line_a", "A forja da katana",
                "O hamon, a linha ondulada do fio, aparece onde a argila foi fina.",
                "Aquecer o aço tamahagane no fogo de carvão", "Martelar e dobrar o aço muitas vezes", "Dar forma à lâmina",
                "Cobrir de argila: grossa nas costas, fina no fio", "Temperar: mergulhar a lâmina quente na água"));
            Count(LanternStation());
            Count(Station("Chōzuya", MinigameKind.Sequence, "line_c.purified", "line_c", "A purificação", "",
                "Concha na mão direita: lavar a mão esquerda", "Concha na mão esquerda: lavar a mão direita",
                "Água na palma da mão esquerda: enxaguar a boca, sem encostar na concha"));
            Count(Station("Rocha Sagrada", MinigameKind.Sequence, "final_puzzle", "final", "O ramo de sakaki",
                "Como os deuses fizeram diante da caverna.",
                "Fincar o ramo de sakaki diante da rocha", "Pendurar a joia magatama nos ramos de cima",
                "Pendurar o grande espelho nos ramos do meio"));
            Count(BridgeGate(root));
            Count(StormAndPortal(root));
            Count(Katana(root));
            ColourPeople(root);

            // After everything above: it wires the duel into the arena the builder made and the session made above.
            BattleSetup.SetupJapanScene(scene);
            // The sacred rock sits on the arena's edge: whoever finishes the sakaki there is already inside when it arms.
            foreach (var arena in Object.FindObjectsByType<BossArena>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                arena.startIfAlreadyInside = true;
                EditorUtility.SetDirty(arena);
            }
            QuestTrailSetup.AddTo(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            foreach (Transform t in root) Debug.Log($"[Japan Narrative] {t.name} at {t.position}");
            Debug.Log($"[Japan Narrative] {done} of {total} pieces created or updated.");
        }

        // ------------------------------------------------------------ session

        /// <summary>
        /// What Mesopotamia's scene has that the builder's <c>SetupPlayerAndSystems</c> does not: the option filter,
        /// dropped items, the recap card and the three HUDs. (No burn clock: nothing in Japan burns out. Music is a
        /// runtime bootstrap from <c>Resources/MusicLibrary</c>, nothing to add to a scene.)
        /// </summary>
        private static bool SetupSession()
        {
            var session = Object.FindFirstObjectByType<LevelSession>();
            if (session == null)
            {
                Debug.LogWarning("[Japan Narrative] no LevelSession in the scene.");
                return false;
            }
            if (!session.TryGetComponent(out QuestChoiceGate _)) session.gameObject.AddComponent<QuestChoiceGate>();
            if (!session.TryGetComponent(out DroppedItemSpawner _)) session.gameObject.AddComponent<DroppedItemSpawner>();
            if (!session.TryGetComponent(out LevelRecapCard _)) session.gameObject.AddComponent<LevelRecapCard>();
            QuestTrackerSceneSetup.AddToCurrentScene(); // tracker, fragment HUD, carried-item HUD on "Level Session"
            return true;
        }

        // ------------------------------------------------------------ people

        /// <summary>The talker's dialogue plus the trigger that turns its choices into flags, items and nodes.</summary>
        private static bool WireTalker(string name, string file)
        {
            var npc = FindTalker(name);
            if (npc == null)
            {
                Debug.LogWarning($"[Japan Narrative] talker '{name}' is not in the scene.");
                return false;
            }
            return Wire(npc, file);
        }

        private static bool Wire(GameObject npc, string file)
        {
            if (!npc.TryGetComponent(out NpcDialogue talk)) talk = npc.AddComponent<NpcDialogue>();
            var asset = Dialogue(file);
            if (asset != null) talk.dialogue = asset;
            if (!npc.TryGetComponent(out QuestNpcTrigger trigger)) trigger = npc.AddComponent<QuestNpcTrigger>();
            trigger.reachesNodes = News;
            EditorUtility.SetDirty(npc);
            return asset != null;
        }

        /// <summary>
        /// The talker called <paramref name="name"/>: several mute residents share the names Samurai, Monge and
        /// Pescador, so the one with a <see cref="NpcDialogue"/> wins. The Viajante is the exception: the builder's
        /// resident at (9, 8) becomes the talker, in a scene built before the narrative.
        /// </summary>
        private static GameObject FindTalker(string name)
        {
            var talker = Object.FindObjectsByType<NpcDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(n => n.name == name);
            if (talker != null) return talker.gameObject;
            if (name != "Viajante") return null;
            return Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(c => c.name == name)
                .OrderBy(c => (new Vector2(c.transform.position.x, c.transform.position.z) - new Vector2(9f, 8f)).sqrMagnitude)
                .Select(c => c.gameObject).FirstOrDefault();
        }

        /// <summary>
        /// "Find out what is happening in the valley" is closed by anyone who talks: every person in the scene reaches
        /// <c>vale.news</c> on hello, and only that; progress comes from the content tables, never from a demo NPC.
        /// </summary>
        private static void SpreadTheNews()
        {
            foreach (var person in Object.FindObjectsByType<NpcDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!person.TryGetComponent(out QuestNpcTrigger trigger)) trigger = person.gameObject.AddComponent<QuestNpcTrigger>();
                if (trigger.reachesNodes != null && trigger.reachesNodes.Length == 1 && trigger.reachesNodes[0] == News[0]) continue;
                trigger.reachesNodes = News;
                EditorUtility.SetDirty(person);
            }
        }

        /// <summary>
        /// The castaway washed up beside the first pier, there from <c>line_b.lit</c> (the lantern burning is what
        /// brought him in). Hidden before that by the relocator: renderers and colliders off, so he can still listen.
        /// </summary>
        private static bool Castaway(Transform root)
        {
            var spot = new Vector2(L.PierX[0] - 4.5f, L.PierStartZ + 1.5f);
            var target = Marker(root, "Alvo: Náufrago na praia", spot, 90f);
            var existing = root.Find("Náufrago");
            var npc = existing != null ? existing.gameObject
                : JapanSceneBuilder.Character(root, "Náufrago", spot, 90f, JSlot.ClothTeal, null, target.position);
            Wire(npc, "Castaway");
            Relocate(npc, "line_b.lit", target, true);
            return true;
        }

        /// <summary>Susanoo after the duel: on the stage near the boss point, hidden until <c>battle</c>, reaches <c>ending</c> by his choice.</summary>
        private static bool Susanoo(Transform root)
        {
            var bossPoint = GameObject.Find("Ponto do Chefe");
            var around = bossPoint != null
                ? new Vector2(bossPoint.transform.position.x, bossPoint.transform.position.z + 4f)
                : L.ArenaCenter + new Vector2(6f, 4f);
            var target = Marker(root, "Alvo: Susanoo no palco", around, 270f, StageRay());
            var npc = Child(root, "Susanoo (Palco)");
            npc.transform.SetPositionAndRotation(target.position, target.rotation);

            if (!npc.TryGetComponent(out CapsuleCollider capsule)) capsule = npc.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.6f, 0f);
            capsule.height = 3.2f;
            capsule.radius = 0.6f;

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(BossModel);
            if (model == null) Debug.LogWarning($"[Japan Narrative] '{BossModel}' missing; Susanoo has no body.");
            else
            {
                var visual = npc.transform.Find("Model");
                if (visual == null)
                {
                    visual = ((GameObject)PrefabUtility.InstantiatePrefab(model, npc.transform)).transform;
                    visual.name = "Model";
                }
                visual.localPosition = Vector3.zero;
                visual.localRotation = model.transform.localRotation; // the FBX root carries its own axis fix
                visual.localScale = Vector3.one * 1.7f;
                var robe = JapanSceneBuilder.Cloth(JSlot.ClothStorm);
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = robe;
                    r.sharedMaterials = mats;
                }
            }

            Wire(npc.gameObject, "Susanoo");
            npc.GetComponent<QuestNpcTrigger>().reachesNodes = News; // his ending choice reaches `ending` itself
            Relocate(npc, "battle", target, true);
            return true;
        }

        private static void Relocate(GameObject npc, string node, Transform target, bool hidden)
        {
            if (!npc.TryGetComponent(out QuestNodeRelocator relocator)) relocator = npc.AddComponent<QuestNodeRelocator>();
            relocator.movesOnNode = node;
            relocator.target = target;
            relocator.hiddenUntilMoved = hidden;
            EditorUtility.SetDirty(npc);
        }

        /// <summary>
        /// Colour means "this person speaks" (CLAUDE.md): talkers keep their robe, everyone else wears plain linen.
        /// Fixes scenes built before the rule. People are the builder's NPC group and our own new characters.
        /// </summary>
        private static void ColourPeople(Transform root)
        {
            var cloth = Talkers.ToDictionary(t => t.npc, t => t.cloth);
            var group = GameObject.Find("NPCs");
            var people = (group != null ? group.GetComponentsInChildren<CapsuleCollider>(true) : new CapsuleCollider[0])
                .Concat(root.GetComponentsInChildren<CapsuleCollider>(true))
                .Where(c => c.GetComponentInChildren<Animator>(true) != null).Select(c => c.gameObject).Distinct();
            foreach (var person in people)
            {
                bool speaks = person.TryGetComponent(out NpcDialogue voice) && voice.dialogue != null;
                int slot;
                if (!speaks) slot = JSlot.ClothPlain;
                else if (!cloth.TryGetValue(person.name, out slot)) continue; // Susanoo and anyone else with their own look
                var material = JapanSceneBuilder.Cloth(slot);
                foreach (var r in person.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.sharedMaterial == material) continue;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = material;
                    r.sharedMaterials = mats;
                    EditorUtility.SetDirty(r);
                }
            }
        }

        // ------------------------------------------------------------ props

        private static void Props(Transform root, System.Action<bool> count)
        {
            // Fixtures that already exist in the map get an invisible box; things that do not exist yet get a cube.
            // Crossroads: the two Jizō statues stand at (-6.5, 6) turned 140°, their pair a little behind that point.
            count(Fixture(root, "Estátua de Jizō", "Jizo Statue", At(new Vector2(-6.76f, 5.72f), TerrainY(new Vector2(-6.76f, 5.72f))),
                new Vector3(1.8f, 1.6f, 1.4f), 140f, "Aperte E / X para falar com a estátua de Jizō"));

            // Luggage: among the cherry trees of the spawn ring, ~25 m from the Viajante at (9, 8).
            count(Cube(root, "Trouxa do Viajante", "Lost Luggage", FreeGround(new Vector2(-16f, 3f), 8f), new Vector3(0.7f, 0.5f, 0.5f),
                "Aperte E / X para pegar a trouxa", "Cedar Wood"));

            // Charcoal: by the road to the shrine, ~20 m up the street from the forge's smith (8.5, 75).
            count(Cube(root, "Pilha de Carvão", "Charcoal Pile", FreeGround(new Vector2(16f, 56f), 8f), new Vector3(1.1f, 0.6f, 1.1f),
                "Aperte E / X para pegar carvão", "Black Lacquer"));

            // Lamp oil: a jar on the neighbouring pier, ~20 m from the lantern at the end of the third one.
            var jar = new Vector3(L.PierX[1] + 0.8f, L.GroundY + 0.13f, L.PierStartZ - 14f);
            count(Cube(root, "Jarro de Óleo", "Oil Jar", jar, new Vector3(0.5f, 0.7f, 0.5f),
                "Aperte E / X para pegar o jarro de óleo", "Cedar Wood"));

            // The harbour lantern (tōmyōdai) is the third pier's end.
            var lantern = new Vector3(L.PierX[2], L.GroundY + 0.13f, L.PierStartZ - L.PierLength + 1.6f);
            count(Fixture(root, "Lanterna do Cais", "Harbor Lantern", lantern, new Vector3(2.2f, 2.6f, 2.2f), 0f,
                "Aperte E / X para cuidar da lanterna do cais", encloses: "Lanterna do Porto (Tōmyōdai)"));

            // Chōzuya on the shrine plateau, at (-11, -11) from the shrine centre; it has a roof, so no ray from above.
            var basin = new Vector3(L.ShrineCenter.x - 11f, L.GroundY + L.ShrineHeight, L.ShrineCenter.y - 11f);
            count(Fixture(root, "Chōzuya", "Chozuya", basin, new Vector3(3f, 1.8f, 3f), 0f, "Aperte E / X para se purificar"));

            // A marker stone on the cape, beside the road's end, to read what the sea torii asks for.
            count(Cube(root, "Torii do Mar", "Sea Torii", FreeGround(new Vector2(L.BridgeStartX - 3f, L.BridgeZ + 2.8f), 4f),
                new Vector3(0.8f, 1.3f, 0.8f), "Aperte E / X para olhar o torii do mar", "Granite"));

            // The sacred rock is the map's own iwakura, wrapped in its straw rope at the back of the stage
            // (JapanArchitecture.StormArena: radius * 0.72 along +X). A grey cube used to stand in for it at the stage's
            // west rim, and players looked at the real rock and did not know what the cube was for.
            var rock = SacredRock;
            var floor = Surface(rock - new Vector2(3.5f, 0f), StageRay()); // the stage beside it, not the rock's top
            Unplaceholder(root, "Rocha Sagrada");
            count(Fixture(root, "Rocha Sagrada", "Sacred Rock", new Vector3(rock.x, floor, rock.y), new Vector3(4.4f, 4.4f, 4f), 0f,
                "Aperte E / X para a rocha sagrada"));
            if (root.Find("Rocha Sagrada") is Transform placed && placed.TryGetComponent(out PropInteractable sacred))
                sacred.speechPointOffset = new Vector3(0f, 3.9f, 0f); // just over the rope, where the eye already is
        }

        private static Vector2 SacredRock => L.ArenaCenter + new Vector2(L.ArenaRadius * 0.72f, 0f);

        /// <summary>Strips an old placeholder cube down to an empty object, so a fixture can take its name and wiring.</summary>
        private static void Unplaceholder(Transform root, string name)
        {
            var old = root.Find(name);
            if (old == null) return;
            if (old.TryGetComponent(out MeshRenderer renderer)) Object.DestroyImmediate(renderer);
            if (old.TryGetComponent(out MeshFilter filter)) Object.DestroyImmediate(filter);
            old.localScale = Vector3.one;
        }

        /// <summary>A visible placeholder cube with collider: item sources and things the map lacks.</summary>
        private static bool Cube(Transform root, string name, string file, Vector3? foot, Vector3 size, string prompt, string material)
        {
            if (foot == null) return false;
            var existing = root.Find(name);
            var go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, true);
            go.transform.position = foot.Value + Vector3.up * (size.y * 0.5f);
            go.transform.localScale = size;
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{material}.mat");
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return Attach(go, file, prompt);
        }

        /// <summary>An invisible interaction box over something the map already draws.</summary>
        /// <param name="encloses">
        /// A map object the box must wrap (its renderer bounds plus a hand's width). Without it a box inside a big
        /// fixture sits metres from where the player can stand: the harbour lantern was unusable that way.
        /// </param>
        private static bool Fixture(Transform root, string name, string file, Vector3 foot, Vector3 size, float yaw, string prompt,
            string encloses = null)
        {
            var go = Child(root, name);
            go.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
            if (!go.TryGetComponent(out BoxCollider box)) box = go.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = new Vector3(0f, size.y * 0.5f, 0f);
            box.size = size;
            var mesh = encloses == null ? null : GameObject.Find(encloses);
            if (mesh != null && mesh.TryGetComponent(out Renderer renderer))
            {
                var b = renderer.bounds;
                go.transform.SetPositionAndRotation(new Vector3(b.center.x, b.min.y, b.center.z), Quaternion.identity);
                box.center = new Vector3(0f, b.size.y * 0.5f, 0f);
                box.size = b.size + new Vector3(0.3f, 0f, 0.3f);
            }
            else if (encloses != null) Debug.LogWarning($"[Japan Narrative] '{encloses}' not found: '{name}' keeps its default box.");
            bool ok = Attach(go, file, prompt);
            // The pivot of a wrapped fixture is its base (the lantern's is at sea level): talk and speech points go to
            // the floor the player stands on, or the E prompt hides under the pier.
            if (mesh != null && go.TryGetComponent(out PropInteractable wrapped))
            {
                float floor = foot.y - go.transform.position.y;
                wrapped.talkPointOffset = new Vector3(0f, floor + 1f, 0f);
                wrapped.speechPointOffset = new Vector3(0f, floor + 1.9f, 0f);
            }
            return ok;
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

        /// <summary>
        /// A minigame that lives on a person or a prop that already has a state matrix: <c>ownsTarget = false</c> so it
        /// never mutes them, <c>opensOnChoice</c> so only the player's own choice opens the panel.
        /// </summary>
        private static bool Station(string objectName, MinigameKind kind, string solves, string opens, string title, string hint,
            params string[] steps)
        {
            var go = FindStationHost(objectName);
            if (go == null)
            {
                Debug.LogWarning($"[Japan Narrative] '{objectName}' is not in the scene; its minigame was skipped.");
                return false;
            }
            var station = StationOn(go, kind, solves, opens);
            station.sequenceTitle = title;
            station.sequenceHint = hint;
            station.sequenceSteps = steps;
            return true;
        }

        private static bool LanternStation()
        {
            var go = FindStationHost("Lanterna do Cais");
            if (go == null)
            {
                Debug.LogWarning("[Japan Narrative] 'Lanterna do Cais' is not in the scene; its minigame was skipped.");
                return false;
            }
            var station = StationOn(go, MinigameKind.Balance, "line_b.lit", "line_b");
            // A notch easier than the shaduf (6 s, 0.22, 0.55): a wider band, a lazier wind, a shorter lift.
            station.balanceSeconds = 5f;
            station.balanceTolerance = 0.28f;
            station.balanceDrift = 0.45f;
            station.balanceTitle = "A chama do cais";
            station.balanceHint = "Segure ESQUERDA e DIREITA para proteger a chama do vento. " +
                                  "Enquanto ela ficar na faixa, a luz cresce e os barcos a veem; fora dela, a chama baixa e você recomeça.";
            station.balanceReadouts = new[]
            {
                "A lanterna acendeu: os barcos já veem o cais.",
                "Na faixa. A chama está crescendo.",
                "O vento empurra a chama para a {0}. Proteja do outro lado."
            };
            return true;
        }

        private static GameObject FindStationHost(string name)
        {
            var target = Object.FindObjectsByType<InteractableTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == name);
            return target != null ? target.gameObject : null;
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

        // ------------------------------------------------------------ bridge, storm, portal, katana

        /// <summary>
        /// The bridge to Susanoo's island is closed at its start until <c>sea_torii_gate</c>: an invisible blocker across
        /// the deck and a rope that sinks into the planks when it opens.
        /// <para>shortcut: one box across the deck; the sea on either side is what keeps the player on it. Check it in the editor.</para>
        /// </summary>
        private static bool BridgeGate(Transform root)
        {
            float x = L.BridgeStartX + 4f, deck = L.GroundY + L.BridgeDeck;
            var go = Child(root, "Portão da Ponte");
            go.transform.SetPositionAndRotation(new Vector3(x, deck, L.BridgeZ), Quaternion.identity);

            if (!go.TryGetComponent(out BoxCollider block)) block = go.AddComponent<BoxCollider>();
            block.isTrigger = false;
            block.center = new Vector3(0f, 2.5f, 0f);
            block.size = new Vector3(0.8f, 5f, 6.2f);

            var rope = Child(go.transform, "Corda");
            if (!rope.TryGetComponent(out MeshFilter filter))
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                filter = rope.AddComponent<MeshFilter>();
                filter.sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
            }
            if (!rope.TryGetComponent(out MeshRenderer renderer)) renderer = rope.AddComponent<MeshRenderer>();
            var straw = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Straw Rope.mat");
            if (straw != null) renderer.sharedMaterial = straw;
            rope.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            rope.transform.localScale = new Vector3(0.18f, 0.2f, 4.2f);

            if (!go.TryGetComponent(out QuestGate gate)) gate = go.AddComponent<QuestGate>();
            gate.opensOnNode = "sea_torii_gate";
            gate.blockers = new Collider[] { block };
            gate.door = rope.transform;
            gate.openOffset = new Vector3(0f, -1.6f, 0f);
            EditorUtility.SetDirty(go);
            return true;
        }

        /// <summary>The storm stops when the duel is won; the exit portal opens on <c>ending</c>, behind where Susanoo stands.</summary>
        private static bool StormAndPortal(Transform root)
        {
            var targets = new List<GameObject>();
            foreach (var name in new[] { "Tempestade de Susanoo", "Clima da Tempestade (Volume Local)" })
            {
                var go = GameObject.Find(name);
                if (go != null) targets.Add(go);
                else Debug.LogWarning($"[Japan Narrative] '{name}' is not in the scene; it will not stop with the duel.");
            }
            if (targets.Count > 0)
            {
                var host = Child(root, "Fim da Tempestade (Ativador)");
                QuestNodeActivator.Configure(host, targets.ToArray(), null, null, new[] { "battle" }, null);
            }

            var portal = Child(root, "Portal de Saída");
            // On the stage floor just in front of the sacred rock: it used to stand on the rock's top, out of reach.
            var spot = SacredRock - new Vector2(4.5f, 0f);
            portal.transform.SetPositionAndRotation(new Vector3(spot.x, Surface(spot, StageRay()), spot.y), Quaternion.identity);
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
            renderer.sharedMaterial = PortalMaterial();
            glow.transform.localPosition = new Vector3(1.2f, 1.5f, 0f);
            glow.transform.localScale = new Vector3(0.08f, 3f, 2.4f);

            if (!portal.TryGetComponent(out LevelExitPortal exit)) exit = portal.AddComponent<LevelExitPortal>();
            exit.enabledOnNode = "ending";
            exit.showWhenOpen = new[] { glow };
            EditorUtility.SetDirty(portal);
            return true;
        }

        /// <summary>
        /// The katana is a loose prop of the Japan outfit ("Katana", mounted on the hips at runtime by
        /// <c>PlayerCharacterVisual</c>). It stays off until <c>line_a.complete</c>, which grants <c>item.katana</c>.
        /// The activator lives under our root, always active, since an inactive object could not hear the node.
        /// </summary>
        private static bool Katana(Transform root)
        {
            var player = Object.FindFirstObjectByType<PlayerController>();
            var katana = player == null ? null
                : player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Katana");
            if (katana == null)
            {
                Debug.LogWarning("[Japan Narrative] no 'Katana' under the player (PlayerVisualSetup.UseJapanModel first); it stays visible.");
                return false;
            }
            var host = Child(root, "Katana (Ativador)");
            QuestNodeActivator.Configure(host, new[] { katana.gameObject }, new[] { "line_a.complete" }, null, null, null);
            katana.gameObject.SetActive(false);
            EditorUtility.SetDirty(katana.gameObject);
            return true;
        }

        // ------------------------------------------------------------ small helpers

        private static GameObject Child(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Transform Marker(Transform root, string name, Vector2 xz, float yaw, float fromY = 200f)
        {
            var t = Child(root, name).transform;
            t.SetPositionAndRotation(new Vector3(xz.x, Surface(xz, fromY), xz.y), Quaternion.Euler(0f, yaw, 0f));
            return t;
        }

        private static Vector3 At(Vector2 xz, float y) => new Vector3(xz.x, y, xz.y);

        /// <summary>Ray start over the island stage: above its floor, below the lightning and clouds.</summary>
        private static float StageRay() => L.GroundY + L.IslandTop + 6f;

        /// <summary>Terrain height only: for spots under a roof, where a ray from above would land on the roof.</summary>
        private static float TerrainY(Vector2 xz)
        {
            var terrain = Terrain.activeTerrain;
            return terrain == null ? 0f : terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + terrain.transform.position.y;
        }

        /// <summary>Highest solid surface below <paramref name="fromY"/>, ignoring people, triggers and our own pieces. 0 when nothing is there.</summary>
        private static float Surface(Vector2 xz, float fromY = 200f)
        {
            var hits = Physics.RaycastAll(new Vector3(xz.x, fromY, xz.y), Vector3.down, fromY + 200f, ~0, QueryTriggerInteraction.Ignore);
            var mine = GameObject.Find(Root)?.transform;
            float best = float.NegativeInfinity;
            foreach (var hit in hits)
            {
                if (hit.collider.GetComponentInParent<InteractableTarget>() != null) continue;
                if (mine != null && hit.collider.transform.IsChildOf(mine)) continue;
                best = Mathf.Max(best, hit.point.y);
            }
            return float.IsNegativeInfinity(best) ? 0f : best;
        }

        /// <summary>
        /// The free ground nearest to <paramref name="seed"/>, within <paramref name="maxRadius"/>: the first surface
        /// below is the terrain (not a roof, deck or prop) and nothing solid stands within 0.8 m. Falls back to the seed.
        /// </summary>
        private static Vector3? FreeGround(Vector2 seed, float maxRadius)
        {
            var mine = GameObject.Find(Root);
            for (float r = 0f; r <= maxRadius; r += 1.5f)
            for (int k = 0; k < (r == 0f ? 1 : 12); k++)
            {
                float a = k * Mathf.PI / 6f;
                var p = seed + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                var hit = Physics.RaycastAll(new Vector3(p.x, 400f, p.y), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => mine == null || !h.transform.IsChildOf(mine.transform))
                    .OrderBy(h => h.distance).FirstOrDefault();
                if (!(hit.collider is TerrainCollider)) continue;
                bool crowded = Physics.OverlapSphere(hit.point + Vector3.up * 0.9f, 0.8f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(c => !(c is TerrainCollider) && (mine == null || !c.transform.IsChildOf(mine.transform)));
                if (!crowded) return hit.point;
            }
            Debug.LogWarning($"[Japan Narrative] no free ground near {seed}; using the terrain height there.");
            return At(seed, TerrainY(seed));
        }

        private static DialogueAsset Dialogue(string file)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>($"{DialogueFolder}/{file}.asset");
            if (asset == null) Debug.LogWarning($"[Japan Narrative] '{DialogueFolder}/{file}.asset' missing. Run Atlas > Japan > Update All Content first.");
            return asset;
        }

        private static Material PortalMaterial()
        {
            string path = $"{MaterialFolder}/Narrative Portal.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            mat = new Material(shader) { color = new Color(0.45f, 0.9f, 1f, 1f) };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.45f, 0.9f, 1f, 1f));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
