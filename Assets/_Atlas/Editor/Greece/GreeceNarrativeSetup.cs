using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using A = Atlas.EditorTools.Greece.GreeceArchitecture;

namespace Atlas.EditorTools.Greece
{
    public static partial class GreeceSceneBuilder
    {
        /// <summary>
        /// Wires the Ancient Greece narrative (<c>Docs/GREECE_NARRATIVE_SPEC.md</c>) into the open Greece scene: dialogue
        /// and quest triggers on the talkers, Lícon and Zeus, the route props, the four minigame stations, the lightning
        /// that bars the mountain stair, the column that rises, the duel, the exit portal, the storm that stops and the
        /// spear and shield that appear. Idempotent: every object is found by name and updated, never duplicated. Everything
        /// new lives under <c>Narrativa (Setup)</c>.
        /// <para>
        /// Nested in the builder so it reads the map's own layout constants. Called at the end of <c>Build()</c>, or alone
        /// on an existing scene (<b>Atlas > Greece > Setup Narrative In Scene</b>). Dialogue assets come from
        /// <c>Update All Content</c>.
        /// </para>
        /// </summary>
        internal static class NarrativeSetup
        {
            private const string RootName = "Narrativa (Setup)";
            private const string BossModel = "Assets/_Atlas/Models/Bosses/Mesopotamia/Placeholder/GilgameshPlaceholder.fbx";

            private static readonly string[] News = { "hellas.news" };

            /// <summary>
            /// Scene object -> dialogue file -> robe -> where the builder put that resident. Colour is what tells the player
            /// this person speaks: the Spartans who talk share red, like a uniform; everyone mute wears plain linen.
            /// </summary>
            private static readonly (string npc, string file, int cloth, Vector2 near, string rename)[] Talkers =
            {
                ("Oleiro", "Potter", Slot.ClothOchre, new Vector2(-53f, 233f), null),
                ("Jovem Espartana", "Spartan Girl", Slot.ClothRed, new Vector2(-26f, -150f), null),
                ("Sacerdotisa", "Priestess", Slot.ClothWhite, new Vector2(48f, 181f), "Sacerdotisa de Atena"),
                ("Marinheiro", "Sailor", Slot.ClothBlue, new Vector2(-114f, -20f), null),
                ("Viajante", "Traveler", Slot.ClothTeal, CrossroadsFountain + new Vector2(3f, -4.5f), null),
                ("Colhedora de Azeitonas", "Olive Picker", Slot.ClothGreen, new Vector2(31f, 52f), null),
                ("Espartano", "Veteran", Slot.ClothRed, new Vector2(32f, -110f), "Veterano"),
                ("Ator", "Actor", Slot.ClothPurple, TheaterCenter + new Vector2(0f, -3f), null),
            };

            // Batch mode: -executeMethod Atlas.EditorTools.Greece.GreeceSceneBuilder+NarrativeSetup.SetupBatch
            public static void SetupBatch()
            {
                var scene = EditorSceneManager.OpenScene(ScenePath);
                Setup();
                EditorSceneManager.SaveScene(scene);
            }

            [MenuItem("Atlas/Greece/Setup Narrative In Scene")]
            public static void Setup()
            {
                var scene = EditorSceneManager.GetActiveScene();
                // A scene being built has no name yet (it is saved after this runs), but it already has its "Grécia" root.
                if (!scene.name.Contains("Greece") && GameObject.Find("Grécia") == null)
                {
                    Debug.LogWarning("[Greece Narrative] open Greece.unity before running this.");
                    return;
                }
                if (palette == null) palette = CreatePalette();
                Physics.SyncTransforms();

                var root = (GameObject.Find(RootName) ?? new GameObject(RootName)).transform;
                int done = 0, total = 0;
                void Count(bool ok) { total++; if (ok) done++; }

                Count(SetupSession());
                foreach (var talker in Talkers) Count(WireTalker(talker));
                Count(Licon(root));
                Count(Zeus(root));
                Count(TravelerToTheGrove(root));
                SpreadTheNews();
                Props(root, Count);
                Count(MatchStation("Urna dos Óstracos", "line_a.counted", "line_a", "A contagem dos óstracos",
                    "Ponha cada caco na pilha do nome riscado nele. Quem tiver mais votos seria afastado de Atenas por dez anos.",
                    "Empate: Dêmon 4, Fílon 4, Êucles 2. Falta um voto.",
                    new[] { "Dêmon", "Fílon", "Êucles" },
                    ("Caco de prato: DÊMON", 0), ("Caco de ânfora: FÍLON", 1), ("Fundo de taça: DÊMON", 0),
                    ("Caco de jarro: ÊUCLES", 2), ("Caco de vaso: FÍLON", 1), ("Caco de telha: DÊMON", 0),
                    ("Asa de ânfora: FÍLON", 1), ("Caco de prato: ÊUCLES", 2), ("Caco de vaso: DÊMON", 0),
                    ("Caco de jarro: FÍLON", 1)));
                Count(PhalanxStation());
                Count(MatchStation("Altar de Atena (Setup)", "line_c.symbols", "line_c", "Cada deus com o seu símbolo",
                    "Devolva cada símbolo ao deus a quem ele pertence. Atenienses e espartanos rezavam para os mesmos deuses.",
                    "Atena, Poseidon, Zeus e Ártemis: cada um com o seu.",
                    new[] { "Atena", "Poseidon", "Zeus", "Ártemis" },
                    ("O ramo de oliveira", 0), ("A coruja", 0), ("O tridente", 1), ("O raio", 2), ("O arco e as flechas", 3)));
                Count(SequenceStation("Coluna Caída", "final_puzzle", "final", "A coroa e a coluna",
                    "Uma coluna dórica, como as do Partenon. A coroa já está trançada: agora, pedra por pedra.",
                    "Assentar o primeiro tambor direto no piso do templo, sem base",
                    "Empilhar os outros tambores, um sobre o outro, presos por pinos",
                    "Pôr o capitel no alto: a almofada e a placa quadrada",
                    "Apoiar a arquitrave sobre os capitéis"));
                Count(StairGate(root));
                Count(RisingColumn(root));
                Count(StormAndPortal(root));
                Count(Weapons(root));
                ColourPeople(root);

                // After everything above: it wires the duel into the arena the builder made and the session made above.
                BattleSetup.SetupGreeceScene(scene);
                GreeceBattleContent.UpdateAsset();
                QuestTrailSetup.AddTo(scene);

                EditorSceneManager.MarkSceneDirty(scene);
                foreach (Transform t in root) Debug.Log($"[Greece Narrative] {t.name} at {t.position}");
                Debug.Log($"[Greece Narrative] {done} of {total} pieces created or updated.");
            }

            // ------------------------------------------------------------ session

            /// <summary>What the level needs beyond the builder's systems: option filter, dropped items, recap card, HUDs.</summary>
            private static bool SetupSession()
            {
                var session = Object.FindFirstObjectByType<LevelSession>();
                if (session == null)
                {
                    Debug.LogWarning("[Greece Narrative] no LevelSession in the scene.");
                    return false;
                }
                if (!session.TryGetComponent(out QuestChoiceGate _)) session.gameObject.AddComponent<QuestChoiceGate>();
                if (!session.TryGetComponent(out DroppedItemSpawner _)) session.gameObject.AddComponent<DroppedItemSpawner>();
                if (!session.TryGetComponent(out LevelRecapCard _)) session.gameObject.AddComponent<LevelRecapCard>();
                QuestTrackerSceneSetup.AddToCurrentScene(); // tracker, fragment HUD, carried-item HUD on "Level Session"
                return true;
            }

            // ------------------------------------------------------------ people

            private static bool WireTalker((string npc, string file, int cloth, Vector2 near, string rename) talker)
            {
                var npc = FindTalker(talker.rename ?? talker.npc, talker.npc, talker.near);
                if (npc == null)
                {
                    Debug.LogWarning($"[Greece Narrative] talker '{talker.npc}' is not in the scene.");
                    return false;
                }
                if (talker.rename != null) npc.name = talker.rename;
                return Wire(npc, talker.file);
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
            /// The talker named <paramref name="current"/> (already wired, maybe renamed), else the builder's resident called
            /// <paramref name="original"/> nearest to where the builder put it: several mute residents share a name
            /// (three Sacerdotisas, a dozen Espartanos).
            /// </summary>
            private static GameObject FindTalker(string current, string original, Vector2 near)
            {
                var talker = Object.FindObjectsByType<NpcDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .FirstOrDefault(n => n.name == current);
                if (talker != null) return talker.gameObject;
                return Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(c => c.name == original && c.GetComponentInChildren<Animator>(true) != null)
                    .OrderBy(c => (new Vector2(c.transform.position.x, c.transform.position.z) - near).sqrMagnitude)
                    .Select(c => c.gameObject).FirstOrDefault();
            }

            /// <summary>"Find out what is happening" is closed by anyone who talks: every person reaches the news on hello.</summary>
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
            /// Lícon fell on the way to Pitane: there from <c>line_b.phalanx</c>, when the race starts, hidden before that by
            /// the relocator (renderers and colliders off, so he can still listen).
            /// </summary>
            private static bool Licon(Transform root)
            {
                var spot = FreeGround(new Vector2(-46f, -116f), 8f) ?? Ground3(new Vector2(-46f, -116f));
                var target = Marker(root, "Alvo: Lícon no caminho de Pitane", new Vector2(spot.x, spot.z), 135f);
                var existing = root.Find("Lícon");
                GameObject npc;
                if (existing != null) npc = existing.gameObject;
                else
                {
                    Character(root, "Lícon", new Vector2(spot.x, spot.z), 135f, Slot.ClothRed, null, target.position);
                    npc = root.Find("Lícon").gameObject;
                }
                Wire(npc, "Licon");
                Relocate(npc, "line_b.phalanx", target, true);
                return true;
            }

            /// <summary>
            /// The Viajante follows the player to the olive groves: when the escort path is walked (<c>access_quest.found</c>)
            /// he is moved under the olives beside the road, just behind where the player crossed into them.
            /// </summary>
            private static bool TravelerToTheGrove(Transform root)
            {
                var npc = Object.FindObjectsByType<NpcDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .FirstOrDefault(n => n.name == "Viajante");
                if (npc == null) return false;
                var spot = FreeGround(OlivePath + new Vector2(-6f, -2f), 6f) ?? Ground3(OlivePath + new Vector2(-6f, -2f));
                var target = Marker(root, "Alvo: Viajante nos oliveirais", new Vector2(spot.x, spot.z), 60f);
                Relocate(npc.gameObject, "access_quest.found", target, false);
                return true;
            }

            /// <summary>Zeus after the duel: near the boss point, hidden until <c>battle</c>, reaches <c>ending</c> by his choice.</summary>
            private static bool Zeus(Transform root)
            {
                var bossPoint = GameObject.Find("Ponto do Chefe");
                var around = bossPoint != null
                    ? new Vector2(bossPoint.transform.position.x - 4f, bossPoint.transform.position.z + 3f)
                    : ArenaCenter + new Vector2(12f, 3f);
                var target = Marker(root, "Alvo: Zeus no templo", around, 270f, GroundY + ArenaHeight + 6f);
                var npc = Child(root, "Zeus (Templo)");
                npc.transform.SetPositionAndRotation(target.position, target.rotation);

                if (!npc.TryGetComponent(out CapsuleCollider capsule)) capsule = npc.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 1.7f, 0f);
                capsule.height = 3.4f;
                capsule.radius = 0.6f;

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(BossModel);
                if (model == null) Debug.LogWarning($"[Greece Narrative] '{BossModel}' missing; Zeus has no body.");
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
                    visual.localScale = Vector3.one * 1.8f;
                    var robe = palette[Slot.Marble];
                    foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++) mats[i] = robe;
                        r.sharedMaterials = mats;
                    }
                }

                Wire(npc, "Zeus");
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

            /// <summary>Colour means "this person speaks": talkers keep their robe, everyone else wears plain linen.</summary>
            private static void ColourPeople(Transform root)
            {
                var cloth = Talkers.ToDictionary(t => t.rename ?? t.npc, t => t.cloth);
                cloth["Lícon"] = Slot.ClothRed;
                var group = GameObject.Find("NPCs");
                var people = (group != null ? group.GetComponentsInChildren<CapsuleCollider>(true) : new CapsuleCollider[0])
                    .Concat(root.GetComponentsInChildren<CapsuleCollider>(true))
                    .Where(c => c.GetComponentInChildren<Animator>(true) != null).Select(c => c.gameObject).Distinct();
                foreach (var person in people)
                {
                    bool speaks = person.TryGetComponent(out NpcDialogue voice) && voice.dialogue != null;
                    int slot;
                    if (!speaks) slot = Slot.ClothPlain;
                    else if (!cloth.TryGetValue(person.name, out slot)) continue; // Zeus has his own look
                    var material = palette[slot];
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
                // The herm of the crossroads is part of the builder's "Herma e Marcos" mesh, at (5.5, 4.5).
                var herm = new Vector2(5.5f, 4.5f);
                count(Fixture(root, "Herma", "Herm", Ground3(herm), new Vector3(1.2f, 2.3f, 1.2f), 200f,
                    "Aperte E / X para ler a herma"));

                // Line A: the urn by the agora's altar, ~20 m from the potter at his kilns.
                count(Cube(root, "Urna dos Óstracos", "Ostraka Urn", FreeGround(new Vector2(-39f, 219f), 6f),
                    new Vector3(0.7f, 0.9f, 0.7f), "Aperte E / X para contar os óstracos", "Terracotta Roof", PrimitiveType.Cylinder));

                // Line B: the spear-and-shield rack the builder draws in the training ground
                // (GreeceArchitecture.TrainingGround: field-local (hw - 6, hl - 3) = world (8, -133)); spears lean to 3 m.
                count(Fixture(root, "Suporte de Armas", "Weapon Rack", Ground3(new Vector2(8f, -133f)),
                    new Vector3(4.6f, 3.1f, 1.6f), 0f, "Aperte E / X para pegar lança e escudo"));

                // Line C: the basket by the Propylaea, where the stair arrives on the Acropolis.
                count(Cube(root, "Cesta de Símbolos", "Symbols Basket", FreeGround(new Vector2(-1f, 166f), 6f),
                    new Vector3(0.6f, 0.45f, 0.6f), "Aperte E / X para pegar a cesta", "Hay"));

                // Athena's altar exists in the map ("Altar de Atena", the builder's mesh); the box wraps it.
                count(Fixture(root, "Altar de Atena (Setup)", "Athena Altar", Ground3(new Vector2(52f, 181f)),
                    new Vector3(3f, 1.6f, 2f), 90f, "Aperte E / X para o altar de Atena", encloses: "Altar de Atena"));

                // The truce stone at the end of the east road, beside the foot of the stair.
                count(Cube(root, "Marco da Trégua", "Truce Stone", FreeGround(new Vector2(75.5f, -10f), 4f),
                    new Vector3(0.9f, 1.6f, 0.9f), "Aperte E / X para o marco da trégua", "Marble"));

                // The fallen column lies at the platform's entrance, left of the stair, outside the fight trigger.
                var column = new Vector2(ArenaEdgeX + 15f, ArenaStairZ + 7f);
                var floor = Surface(column, GroundY + ArenaHeight + 6f);
                count(FallenColumn(root, new Vector3(column.x, floor, column.y)));
            }

            /// <summary>The olive path (escort POI): the road north into the groves.</summary>
            private static Vector2 OlivePath => new Vector2(0.5f, 30f);

            /// <summary>
            /// The column on its side: three drums and a capital, primitives in marble (the placeholder until art exists),
            /// under one invisible box the player presses E on.
            /// </summary>
            private static bool FallenColumn(Transform root, Vector3 foot)
            {
                var go = Child(root, "Coluna Caída");
                go.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, 20f, 0f));
                if (!go.TryGetComponent(out BoxCollider box)) box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.6f, 0f);
                box.size = new Vector3(5.6f, 1.2f, 1.6f);
                var drums = Child(go.transform, "Tambores Caídos");
                for (int i = 0; i < 3; i++)
                    Primitive(drums.transform, $"Tambor {i + 1}", PrimitiveType.Cylinder, new Vector3(-1.8f + i * 1.25f, 0.55f, (i % 2) * 0.12f),
                        Quaternion.Euler(0f, 0f, 90f), new Vector3(1.05f, 0.58f, 1.05f), palette[Slot.Marble]);
                Primitive(drums.transform, "Capitel", PrimitiveType.Cube, new Vector3(2.25f, 0.45f, 0.2f), Quaternion.Euler(0f, 12f, 0f),
                    new Vector3(1.4f, 0.9f, 1.4f), palette[Slot.Marble]);
                bool ok = Attach(go, "Fallen Column", "Aperte E / X para a coluna caída");
                if (go.TryGetComponent(out PropInteractable prop)) prop.speechPointOffset = new Vector3(0f, 2f, 0f);
                return ok;
            }

            /// <summary>
            /// The payoff of the final puzzle: the drums vanish from the floor and the column stands, with its capital and a
            /// length of architrave, from <c>final_puzzle</c> on.
            /// </summary>
            private static bool RisingColumn(Transform root)
            {
                var fallen = root.Find("Coluna Caída");
                if (fallen == null) return false;
                var standing = Child(root, "Coluna Erguida");
                standing.transform.SetPositionAndRotation(fallen.position + fallen.right * 3.6f, Quaternion.identity);
                const float drum = 1.25f;
                for (int i = 0; i < 4; i++)
                    Primitive(standing.transform, $"Tambor {i + 1}", PrimitiveType.Cylinder, new Vector3(0f, drum * 0.5f + i * drum, 0f),
                        Quaternion.identity, new Vector3(1.05f, drum * 0.5f, 1.05f), palette[Slot.Marble]);
                Primitive(standing.transform, "Capitel", PrimitiveType.Cube, new Vector3(0f, 4 * drum + 0.3f, 0f), Quaternion.identity,
                    new Vector3(1.5f, 0.6f, 1.5f), palette[Slot.Marble]);
                Primitive(standing.transform, "Arquitrave", PrimitiveType.Cube, new Vector3(0f, 4 * drum + 0.95f, 0f), Quaternion.identity,
                    new Vector3(1.6f, 0.7f, 3.4f), palette[Slot.Marble]);
                var host = Child(root, "Coluna (Ativador)");
                QuestNodeActivator.Configure(host, new[] { standing }, new[] { "final_puzzle" }, null, null, null);
                QuestNodeActivator.Configure(host, new[] { fallen.Find("Tambores Caídos").gameObject }, null, null, new[] { "final_puzzle" }, null);
                standing.SetActive(false);
                return true;
            }

            private static GameObject Primitive(Transform parent, string name, PrimitiveType type, Vector3 local, Quaternion rotation,
                Vector3 scale, Material material)
            {
                var existing = parent.Find(name);
                var go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = local;
                go.transform.localRotation = rotation;
                go.transform.localScale = scale;
                if (go.TryGetComponent(out Collider c)) Object.DestroyImmediate(c); // the host's box is the only collider
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
                return go;
            }

            /// <summary>A visible placeholder cube with collider: item sources and things the map lacks.</summary>
            private static bool Cube(Transform root, string name, string file, Vector3? foot, Vector3 size, string prompt, string material,
                PrimitiveType shape = PrimitiveType.Cube)
            {
                if (foot == null) return false;
                var existing = root.Find(name);
                var go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(shape);
                go.name = name;
                go.transform.SetParent(root, true);
                go.transform.position = foot.Value + Vector3.up * (size.y * 0.5f);
                // Unity's cylinder is 2 units tall.
                go.transform.localScale = shape == PrimitiveType.Cylinder ? new Vector3(size.x, size.y * 0.5f, size.z) : size;
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{material}.mat");
                if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                return Attach(go, file, prompt);
            }

            /// <summary>An invisible interaction box over something the map already draws.</summary>
            /// <param name="encloses">A map object the box must wrap (its renderer bounds plus a hand's width).</param>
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
                else if (encloses != null) Debug.LogWarning($"[Greece Narrative] '{encloses}' not found: '{name}' keeps its default box.");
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

            private static bool MatchStation(string objectName, string solves, string opens, string title, string hint, string solvedLine,
                string[] places, params (string thing, int place)[] things)
            {
                var go = FindStationHost(objectName);
                if (go == null)
                {
                    Debug.LogWarning($"[Greece Narrative] '{objectName}' is not in the scene; its minigame was skipped.");
                    return false;
                }
                var station = StationOn(go, MinigameKind.Match, solves, opens);
                station.matchTitle = title;
                station.matchHint = hint;
                station.matchSolvedLine = solvedLine;
                station.matchPlaces = places;
                station.matchThings = things.Select(t => t.thing).ToArray();
                station.matchKey = things.Select(t => t.place).ToArray();
                return true;
            }

            private static bool SequenceStation(string objectName, string solves, string opens, string title, string hint, params string[] steps)
            {
                var go = FindStationHost(objectName);
                if (go == null)
                {
                    Debug.LogWarning($"[Greece Narrative] '{objectName}' is not in the scene; its minigame was skipped.");
                    return false;
                }
                var station = StationOn(go, MinigameKind.Sequence, solves, opens);
                station.sequenceTitle = title;
                station.sequenceHint = hint;
                station.sequenceSteps = steps;
                return true;
            }

            /// <summary>The phalanx lives on the Jovem Espartana: hold the shield over the neighbour while the line advances.</summary>
            private static bool PhalanxStation()
            {
                var go = FindStationHost("Jovem Espartana");
                if (go == null)
                {
                    Debug.LogWarning("[Greece Narrative] 'Jovem Espartana' is not in the scene; the phalanx was skipped.");
                    return false;
                }
                var station = StationOn(go, MinigameKind.Balance, "line_b.phalanx", "line_b");
                // Between the shaduf (6 s, 0.22, 0.55) and the harbour lantern (5 s, 0.28, 0.45).
                station.balanceSeconds = 5.5f;
                station.balanceTolerance = 0.25f;
                station.balanceDrift = 0.5f;
                station.balanceTitle = "A falange";
                station.balanceHint = "Segure ESQUERDA e DIREITA para manter o escudo cobrindo o vizinho enquanto a fila avança. " +
                                      "Na faixa, a fila anda; fora dela, a falange se abre e recomeça.";
                station.balanceReadouts = new[]
                {
                    "A falange avançou unida: nenhum escudo abriu.",
                    "Escudos juntos. A fila avança.",
                    "O seu escudo escorrega para a {0}. Cubra o vizinho."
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

            // ------------------------------------------------------------ stair, storm, portal, weapons

            /// <summary>
            /// The stair to the temple is barred until <c>stair_gate</c>: an invisible blocker across the entrance, a red
            /// ribbon that sinks into the steps, and lightning that keeps striking the stair foot until a branch is shown.
            /// </summary>
            private static bool StairGate(Transform root)
            {
                float x = ArenaStairStartX - ArenaEntrance * 0.5f;
                var go = Child(root, "Portão da Escadaria");
                go.transform.SetPositionAndRotation(new Vector3(x, Surface(new Vector2(x, ArenaStairZ)), ArenaStairZ), Quaternion.identity);

                if (!go.TryGetComponent(out BoxCollider block)) block = go.AddComponent<BoxCollider>();
                block.isTrigger = false;
                block.center = new Vector3(0f, 2.5f, 0f);
                block.size = new Vector3(0.8f, 5f, ArenaStairHalfWidth * 2f + 1f);

                var ribbon = Child(go.transform, "Fita");
                if (!ribbon.TryGetComponent(out MeshFilter filter))
                {
                    var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    filter = ribbon.AddComponent<MeshFilter>();
                    filter.sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                    Object.DestroyImmediate(temp);
                }
                if (!ribbon.TryGetComponent(out MeshRenderer renderer)) renderer = ribbon.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = palette[Slot.Red];
                ribbon.transform.localPosition = new Vector3(0f, 1.1f, 0f);
                ribbon.transform.localScale = new Vector3(0.1f, 0.14f, ArenaStairHalfWidth * 2f);

                if (!go.TryGetComponent(out QuestGate gate)) gate = go.AddComponent<QuestGate>();
                gate.opensOnNode = "stair_gate";
                gate.blockers = new Collider[] { block };
                gate.door = ribbon.transform;
                gate.openOffset = new Vector3(0f, -1.4f, 0f);

                // Lightning on the stair foot: a flash light and a bolt that strikes a few metres around it.
                var strikes = Child(root, "Raios da Escadaria");
                strikes.transform.position = go.transform.position + new Vector3(3f, 14f, 0f);
                Lightning(strikes, 3f, 10f, new Vector2(2.5f, 6f));
                QuestNodeActivator.Configure(Child(root, "Raios da Escadaria (Ativador)"), new[] { strikes }, null, null, new[] { "stair_gate" }, null);
                EditorUtility.SetDirty(go);
                return true;
            }

            /// <summary>A point light that flashes and a jagged bolt shown during the flashes (<see cref="LightningFlash"/>).</summary>
            private static void Lightning(GameObject host, float radius, float peak, Vector2 interval)
            {
                if (!host.TryGetComponent(out Light flash)) flash = host.AddComponent<Light>();
                flash.type = LightType.Point;
                flash.range = 40f;
                flash.color = new Color(0.85f, 0.9f, 1f);
                flash.intensity = 0f;
                flash.shadows = LightShadows.None;
                var bolt = host.transform.Find("Raio");
                if (bolt == null)
                {
                    var mesh = new MeshBuilder();
                    var rng = new System.Random(17);
                    Vector3 p = Vector3.zero;
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 next = p + new Vector3(A.Range(rng, -1.2f, 1.2f), -2.4f, A.Range(rng, -1.2f, 1.2f));
                        Vector3 d = next - p;
                        mesh.Box((p + next) * 0.5f, new Vector3(0.16f, d.magnitude + 0.08f, 0.16f), Quaternion.FromToRotation(Vector3.up, d), 0);
                        p = next;
                    }
                    var boltObject = new GameObject("Raio");
                    boltObject.transform.SetParent(host.transform, false);
                    boltObject.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh.ToMesh("StairLightningBolt", out _), "StairLightningBolt");
                    bolt = boltObject.transform;
                }
                if (!bolt.TryGetComponent(out MeshRenderer boltRenderer)) boltRenderer = bolt.gameObject.AddComponent<MeshRenderer>();
                boltRenderer.sharedMaterial = LightningMaterial();
                boltRenderer.shadowCastingMode = ShadowCastingMode.Off;
                if (!host.TryGetComponent(out LightningFlash lightning)) lightning = host.AddComponent<LightningFlash>();
                var so = new SerializedObject(lightning);
                so.FindProperty("bolt").objectReferenceValue = boltRenderer;
                so.FindProperty("boltRadius").floatValue = radius;
                so.FindProperty("peakIntensity").floatValue = peak;
                so.FindProperty("interval").vector2Value = interval;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            /// <summary>Zeus's storm over the mountain stops with the duel; the exit portal opens on <c>ending</c>.</summary>
            private static bool StormAndPortal(Transform root)
            {
                var storm = GameObject.Find("Tempestade de Zeus");
                if (storm != null)
                    QuestNodeActivator.Configure(Child(root, "Fim da Tempestade (Ativador)"), new[] { storm }, null, null, new[] { "battle" }, null);
                else Debug.LogWarning("[Greece Narrative] 'Tempestade de Zeus' is not in the scene; rebuild the scene for the storm.");

                var portal = Child(root, "Portal de Saída");
                var spot = ArenaCenter + new Vector2(4f, -8f);
                portal.transform.SetPositionAndRotation(new Vector3(spot.x, Surface(spot, GroundY + ArenaHeight + 6f), spot.y), Quaternion.Euler(0f, 90f, 0f));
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
            /// The spear and the shield of the Greek outfit stay off until <c>line_b.armed</c>, which grants <c>item.spear</c>
            /// (the design: they appear only after line B, like the scimitar and the katana).
            /// </summary>
            private static bool Weapons(Transform root)
            {
                var player = Object.FindFirstObjectByType<PlayerController>();
                var weapons = player == null ? new GameObject[0]
                    : player.GetComponentsInChildren<Transform>(true)
                        .Where(t => t.name.StartsWith("Spear") || t.name.StartsWith("Shield"))
                        .Select(t => t.gameObject).ToArray();
                if (weapons.Length == 0)
                {
                    Debug.LogWarning("[Greece Narrative] no 'Spear' or 'Shield' under the player (PlayerVisualSetup.UseGreekModel first); they stay visible.");
                    return false;
                }
                var host = Child(root, "Lança e Escudo (Ativador)");
                QuestNodeActivator.Configure(host, weapons, new[] { "line_b.armed" }, null, null, null);
                foreach (var w in weapons)
                {
                    w.SetActive(false);
                    EditorUtility.SetDirty(w);
                }
                Debug.Log($"[Greece Narrative] hidden until line_b.armed: {string.Join(", ", weapons.Select(w => w.name))}");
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

            /// <summary>Terrain height only.</summary>
            private static Vector3 Ground3(Vector2 xz)
            {
                var t = Terrain.activeTerrain;
                float y = t == null ? GroundY : t.SampleHeight(new Vector3(xz.x, 0f, xz.y)) + t.transform.position.y;
                return new Vector3(xz.x, y, xz.y);
            }

            /// <summary>Highest solid surface below <paramref name="fromY"/>, ignoring people, triggers and our own pieces.</summary>
            private static float Surface(Vector2 xz, float fromY = 200f)
            {
                var hits = Physics.RaycastAll(new Vector3(xz.x, fromY, xz.y), Vector3.down, fromY + 200f, ~0, QueryTriggerInteraction.Ignore);
                var mine = GameObject.Find(RootName)?.transform;
                float best = float.NegativeInfinity;
                foreach (var hit in hits)
                {
                    if (hit.collider.GetComponentInParent<InteractableTarget>() != null) continue;
                    if (mine != null && hit.collider.transform.IsChildOf(mine)) continue;
                    best = Mathf.Max(best, hit.point.y);
                }
                return float.IsNegativeInfinity(best) ? Ground3(xz).y : best;
            }

            /// <summary>
            /// The free ground nearest to <paramref name="seed"/>, within <paramref name="maxRadius"/>: the first surface below
            /// is the terrain (not a roof or prop) and nothing solid stands within 0.8 m. Null when there is none.
            /// </summary>
            private static Vector3? FreeGround(Vector2 seed, float maxRadius)
            {
                var mine = GameObject.Find(RootName);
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
                Debug.LogWarning($"[Greece Narrative] no free ground near {seed}; using the terrain height there.");
                return Ground3(seed);
            }

            private static DialogueAsset Dialogue(string file)
            {
                var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>($"{DialogueFolder}/{file}.asset");
                if (asset == null) Debug.LogWarning($"[Greece Narrative] '{DialogueFolder}/{file}.asset' missing. Run Atlas > Greece > Update All Content first.");
                return asset;
            }

            private static Material LightningMaterial() =>
                LoadOrCreateMaterial("Lightning", Shader.Find("Universal Render Pipeline/Unlit"), m => m.SetColor("_BaseColor", new Color(3f, 3.2f, 4f)));

            private static Material PortalMaterial() =>
                LoadOrCreateMaterial("Narrative Portal", Shader.Find("Universal Render Pipeline/Unlit"), m => m.SetColor("_BaseColor", new Color(0.45f, 0.9f, 1f, 1f)));
        }
    }
}
