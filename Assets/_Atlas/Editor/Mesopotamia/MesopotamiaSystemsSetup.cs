using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Puts the narrative systems into the open Mesopotamia scene: the city and Eanna gates, the relocations, the two
    /// minigame stations, the ending NPC, the exit portal and the scene-level helpers. Idempotent: every object is
    /// found by name and updated, never duplicated.
    /// <para>
    /// Everything new lives under <c>Systems (Setup)</c>, outside <c>Mesopotamia (Gerado)</c>, so a <b>Build Map</b>
    /// keeps it. The relocators sit on generated NPCs (Sacerdotisa, Barqueiro), so after a Build Map run this again.
    /// Positions follow <c>MesopotamiaMapBuilder</c> (Eanna at x -8, z 110; ziggurat 74 m behind it; Casa das
    /// Tábuas at 47, 95); heights come from a raycast onto the built map.
    /// </para>
    /// </summary>
    internal static class MesopotamiaSystemsSetup
    {
        private const string Root = "Systems (Setup)";
        private const string DialogueFolder = "Assets/_Atlas/Environment/Mesopotamia/Dialogue";
        private const string MaterialFolder = "Assets/_Atlas/Environment/Mesopotamia/Materials";

        private const float EannaX = -8f, EannaSouthZ = 110f;
        private static readonly Vector3 Eanna = new Vector3(EannaX, 0f, EannaSouthZ);
        private static readonly Vector3 Ziggurat = Eanna + new Vector3(0f, 0f, 74f);
        private static readonly Vector2 ScribeCorner = new Vector2(47f, 95f);

        // Receipt lines from meso-content: discrete things only (proto-cuneiform system S counts objects).
        private static readonly string[] ReceiptLabels =
            { "Rações para os pedreiros da muralha", "Jarras de cerveja para o templo", "Trabalhadores do canal" };
        private static readonly int[] ReceiptCounts = { 75, 23, 132 };

        // Ziggurat top terrace (floor 20 m above the courtyard): the shrine fills x ±4.5, z 5.75..11.25 around the
        // ziggurat centre; the free floor runs to x ±7.25. Gilgamesh and the Boatman stand on either side of the
        // shrine door, outside the portal trigger (x ±3), facing the city and its wall.
        private static readonly Vector3 GilgameshSpot = new Vector3(-5.8f, 0f, 6f);
        private static readonly Vector3 BoatmanSpot = new Vector3(5.8f, 0f, 6f);
        private const float UnderShrineRoof = 22.5f; // ray start above the courtyard: below the roof, above the floor

        // Batch mode entry point: -executeMethod Atlas.EditorTools.Mesopotamia.MesopotamiaSystemsSetup.SetupMesopotamia
        public static void SetupMesopotamia()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Atlas/CulturalScenes/Mesopotamia.unity");
            Setup();
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Atlas/Mesopotamia/Setup Systems")]
        public static void Setup()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.name.Contains("Mesopotamia"))
            {
                Debug.LogWarning("[Systems] open Mesopotamia.unity before running this.");
                return;
            }

            var root = (GameObject.Find(Root) ?? new GameObject(Root)).transform;
            int done = 0, total = 0;
            void Count(bool ok) { total++; if (ok) done++; }

            Count(SetupSession());
            Count(SetupBattle());
            Count(SetupCityGates(root));
            Count(SetupEannaGate(root));
            Count(SetupWorldSpeech(root));
            Count(Relocate("Sacerdotisa", "eanna_gate", Marker(root, "Alvo: Sacerdotisa no pátio", Eanna + new Vector3(-7f, 0f, 6f), 180f), false));
            var gilgamesh = SetupGilgamesh(root);
            Count(gilgamesh != null);
            Count(Relocate("Barqueiro", "battle", Marker(root, "Alvo: Barqueiro no zigurate", Ziggurat + BoatmanSpot, 180f, TopTerraceRay()), false));
            // O recibo é o Escriba quem abre: ele pede ajuda na conversa e a tábua aparece. Antes
            // havia uma estação separada ao lado da mesa, e o jogador tinha de descobrir sozinho
            // que depois de falar com ele precisava apertar E num segundo objeto.
            Count(ScribeStation());
            Count(ShadufStation());
            Count(SetupStation(root, "Estação: Mosaico", MinigameKind.Mosaic, "final_puzzle", "Cone Mosaic",
                Eanna + new Vector3(-5f, 0f, 3.9f) + Vector3.up * GroundY(new Vector2(EannaX - 5f, EannaSouthZ + 3.9f)),
                0f, "Aperte E / X para completar o mosaico", false));
            Count(DressMosaic(root));
            Count(SetupPortal(root));
            QuestTrailSetup.AddTo(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            foreach (Transform t in root) Debug.Log($"[Systems] {t.name} at {t.position}");
            Debug.Log($"[Systems] {done} of {total} pieces created or updated.");
        }

        // ------------------------------------------------------------ session-level helpers

        /// <summary>The dialogue option filter must be there for requiresItems / Flags / Nodes to hide anything.</summary>
        private static bool SetupSession()
        {
            var session = Object.FindFirstObjectByType<LevelSession>();
            if (session == null)
            {
                Debug.LogWarning("[Systems] no LevelSession. Run Atlas > Pause Menu > Add To Current Scene.");
                return false;
            }
            if (!session.TryGetComponent(out QuestChoiceGate _)) session.gameObject.AddComponent<QuestChoiceGate>();
            if (!session.TryGetComponent(out DroppedItemSpawner _)) session.gameObject.AddComponent<DroppedItemSpawner>();
            if (!session.TryGetComponent(out LevelRecapCard _)) session.gameObject.AddComponent<LevelRecapCard>();
            return true;
        }

        /// <summary>Spec §2.11: the duel's test switches go off, so it waits for final_puzzle and gives nothing free.</summary>
        private static bool SetupBattle()
        {
            var battles = Object.FindObjectsByType<Atlas.Battle.BattleController>(FindObjectsSortMode.None);
            foreach (var battle in battles)
            {
                battle.ignoreQuestRequirements = false;
                battle.grantTestRewards = false;
                EditorUtility.SetDirty(battle);
            }
            if (battles.Length == 0) Debug.LogWarning("[Systems] no BattleController in the scene.");
            return battles.Length > 0;
        }

        // ------------------------------------------------------------ gates

        /// <summary>
        /// One blocker in each of the city wall's gates, opened by <c>city_gate</c>: blocking only the south
        /// gate would let the player walk round to the west, north or east one. The south gate is the scene's
        /// original <c>Desert_Gate</c> (under <c>Walls</c>); the other three are the generated <c>Portão</c>
        /// pieces.
        /// <para>
        /// The Guarda do Portão opens it by being answered, and no quest tracks that: <c>city_gate</c> belongs
        /// to no sub-quest, so the gate is a door in the world and not a line in the tracker. <c>hub</c> hangs
        /// off <c>start</c> rather than off <c>city_gate</c> — the wall is what keeps the player out, so the
        /// graph does not need a second lock saying the same thing.
        /// </para>
        /// <para>Some gate models also carry their own portcullis, low enough to stop a 2 m player; it is lifted here.</para>
        /// </summary>
        private static bool SetupCityGates(Transform root)
        {
            var gates = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(t => t.name == "Desert_Gate" || (t.name == "Portão" && t.parent != null && t.parent.name == "Muralha de Uruk"))
                .OrderBy(t => t.position.z).ThenBy(t => t.position.x).ToList();
            for (int i = 0; i < gates.Count; i++)
            {
                var bounds = RendererBounds(gates[i].gameObject);
                bool alongX = bounds.size.x >= bounds.size.z; // the wall runs along the gate's long side
                float span = alongX ? bounds.size.x : bounds.size.z;
                // Cast from inside the opening: from above, the ray lands on the gate's own roof.
                float floor = GroundY(new Vector2(bounds.center.x, bounds.center.z), bounds.min.y + 2.5f);
                // shortcut: the opening is guessed as 40% of the gate's width and 55% of its height; check it in the editor.
                var size = new Vector3(span * 0.4f, (bounds.max.y - floor) * 0.55f, 0.5f);
                Gate(root, $"Portão da Cidade {i + 1}", "city_gate",
                    new Vector3(bounds.center.x, floor, bounds.center.z), alongX ? 0f : 90f, size,
                    new Vector3(span * 0.95f, bounds.max.y - floor, 1.5f));
                RaisePortcullis(gates[i], floor);
            }
            if (gates.Count == 0) Debug.LogWarning("[Systems] no city gate found (Desert_Gate / Portão). Run Build Map first.");
            return gates.Count > 0;
        }

        /// <summary>
        /// Some gate models carry their own portcullis ("Gate" child) hanging about 1.5 m above the ground, with a
        /// collider that blocks a 2 m player even after our gate opens. Lift it so its lower edge clears 2.6 m.
        /// </summary>
        private static void RaisePortcullis(Transform gate, float floor)
        {
            foreach (var t in gate.GetComponentsInChildren<Transform>())
            {
                if (t.name != "Gate" || t == gate) continue;
                float lift = floor + 2.6f - RendererBounds(t.gameObject).min.y;
                if (lift <= 0.01f) continue;
                t.position += Vector3.up * lift;
                EditorUtility.SetDirty(t);
            }
        }

        /// <summary>
        /// The 6 x 6 m opening between the Eanna gate towers. It stands open until the player walks into
        /// the forecourt (<c>gilgamesh.door</c>), slams there, and opens again on <c>eanna_gate</c>.
        /// </summary>
        private static bool SetupEannaGate(Transform root)
        {
            float floor = GroundY(new Vector2(EannaX, EannaSouthZ - 7f));
            Gate(root, "Portão do Eanna", "eanna_gate", new Vector3(EannaX, floor, EannaSouthZ - 5.8f), 0f,
                new Vector3(6f, 6f, 0.5f), new Vector3(6.2f, 7f, 1.2f), closesOn: "gilgamesh.door");
            return true;
        }

        /// <summary>
        /// The bubble the city speaks through: one canvas, re-aimed at whoever is talking, so an NPC can
        /// say something without the player pressing anything (<c>NpcRemark</c> decides who and when).
        /// </summary>
        private static bool SetupWorldSpeech(Transform root)
        {
            var go = Child(root, "Fala do Mundo");
            if (!go.TryGetComponent(out WorldSpeech speech)) speech = go.AddComponent<WorldSpeech>();
            var bubble = NavigatorBubbleSetup.BuildSceneBubble(go.transform, "Bolha do Mundo", BubbleLook.Npc);

            var so = new SerializedObject(speech);
            so.FindProperty("bubble").objectReferenceValue = bubble;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(go);
            return true;
        }

        /// <summary>A door (placeholder cube that sinks into the ground) and an invisible blocker over the opening.</summary>
        private static void Gate(Transform root, string name, string node, Vector3 foot, float yaw, Vector3 doorSize,
            Vector3 blockSize, string closesOn = "")
        {
            var go = Child(root, name);
            go.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));

            var door = Child(go.transform, "Porta");
            var cube = Primitive(door, PrimitiveType.Cube, Material("Mud Brick"));
            door.transform.localPosition = new Vector3(0f, doorSize.y * 0.5f, 0f);
            door.transform.localRotation = Quaternion.identity;
            door.transform.localScale = doorSize;
            if (cube.TryGetComponent(out Collider doorCollider)) Object.DestroyImmediate(doorCollider);

            if (!go.TryGetComponent(out BoxCollider block)) block = go.AddComponent<BoxCollider>();
            block.isTrigger = false;
            block.center = new Vector3(0f, blockSize.y * 0.5f, 0f);
            block.size = blockSize;

            if (!go.TryGetComponent(out QuestGate gate)) gate = go.AddComponent<QuestGate>();
            gate.opensOnNode = node;
            gate.closesOnNode = closesOn;
            gate.blockers = new Collider[] { block };
            gate.door = door.transform;
            gate.openOffset = new Vector3(0f, -(doorSize.y + 0.2f), 0f);
            EditorUtility.SetDirty(go);
        }

        // ------------------------------------------------------------ people who move

        private static bool Relocate(string npcName, string node, Transform target, bool hidden)
        {
            var npc = GameObject.Find(npcName);
            if (npc == null)
            {
                Debug.LogWarning($"[Systems] '{npcName}' not in the scene; its relocation was skipped.");
                return false;
            }
            if (!npc.TryGetComponent(out QuestNodeRelocator relocator)) relocator = npc.AddComponent<QuestNodeRelocator>();
            relocator.movesOnNode = node;
            relocator.target = target;
            relocator.hiddenUntilMoved = hidden;
            EditorUtility.SetDirty(npc);
            return true;
        }

        /// <summary>
        /// The king after the duel, on the ziggurat's top terrace beside the portal with the Boatman, pointing at the wall.
        /// Hidden until <c>battle</c>; content's <c>Gilgamesh.asset</c> reaches <c>ending</c>.
        /// </summary>
        private static GameObject SetupGilgamesh(Transform root)
        {
            var target = Marker(root, "Alvo: Gilgamesh no zigurate", Ziggurat + GilgameshSpot, 180f, TopTerraceRay());
            var npc = Child(root, "Gilgamesh (Muralha)");
            npc.transform.SetPositionAndRotation(target.position, target.rotation);

            if (!npc.TryGetComponent(out CapsuleCollider capsule)) capsule = npc.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.12f, 0f);
            capsule.height = 2f;
            capsule.radius = 0.4f;

            // His own model at human size (the duel shows him twice as tall).
            if (BossModels.Visual(npc.transform, BossModels.Boss.Gilgamesh, 1f) == null)
                Debug.LogWarning("[Systems] Gilgamesh's model is missing; he has no body.");

            if (!npc.TryGetComponent(out NpcDialogue talk)) talk = npc.AddComponent<NpcDialogue>();
            talk.dialogue = Dialogue("Gilgamesh");
            if (!npc.TryGetComponent(out QuestNpcTrigger trigger)) trigger = npc.AddComponent<QuestNpcTrigger>();
            trigger.reachesNodes = new string[0]; // the ending choice reaches `ending` itself

            if (!npc.TryGetComponent(out QuestNodeRelocator relocator)) relocator = npc.AddComponent<QuestNodeRelocator>();
            relocator.movesOnNode = "battle";
            relocator.target = target;
            relocator.hiddenUntilMoved = true;
            EditorUtility.SetDirty(npc);
            return npc;
        }

        // ------------------------------------------------------------ minigames

        /// <summary>
        /// The receipt minigame on the Escriba, opened by his own "posso ajudar" choice
        /// (<c>opensPuzzle: "line_a"</c>) instead of by a station beside the desk.
        /// <para>
        /// <c>ownsTarget</c> is false here and that is the whole point: a station normally switches
        /// its target off until the node can be reached, which on a person would leave the Escriba
        /// mute before the line starts and again after the receipt is done.
        /// </para>
        /// <para>
        /// The old "Estação: Recibo" object is removed if a previous run left one, so the player is
        /// not offered the same puzzle twice in two places.
        /// </para>
        /// </summary>
        private static bool ScribeStation()
        {
            var scribe = GameObject.Find("Escriba");
            if (scribe == null)
            {
                Debug.LogWarning("[Systems] 'Escriba' não está na cena.");
                return false;
            }

            var stale = GameObject.Find("Estação: Recibo");
            if (stale != null) Object.DestroyImmediate(stale);

            if (!scribe.TryGetComponent(out MinigameStation station))
                station = scribe.AddComponent<MinigameStation>();
            station.kind = MinigameKind.Receipt;
            station.solvesNode = "line_a.puzzle";
            station.ownsTarget = false;
            station.opensOnChoice = "line_a";
            station.lineLabels = ReceiptLabels;
            station.lineCounts = ReceiptCounts;
            EditorUtility.SetDirty(scribe);
            return true;
        }

        /// <summary>
        /// A Linha B acontece no shaduf, que já era malha do mapa e nunca tinha servido para nada.
        /// A estação mora nele como a do recibo mora no Escriba: <c>ownsTarget = false</c>, porque
        /// desligar o alvo deixaria o shaduf sem fala antes da linha e depois dela, e ele tem texto
        /// para os dois estados. Quem decide quando o painel abre é <c>opensOnChoice</c>, casado com
        /// o <c>opens: "line_b"</c> da escolha "Puxar a vara e equilibrar a água".
        /// <para>
        /// O balde não é exigido aqui: a própria escolha só aparece com <c>item.bucket</c> na mão, e
        /// o nó <c>line_b.water</c> o devolve.
        /// </para>
        /// </summary>
        private static bool ShadufStation()
        {
            var shaduf = GameObject.Find("Shaduf");
            if (shaduf == null)
            {
                Debug.LogWarning("[Systems] 'Shaduf' não está na cena; a Linha B fica sem onde acontecer.");
                return false;
            }

            if (!shaduf.TryGetComponent(out MinigameStation station))
                station = shaduf.AddComponent<MinigameStation>();
            station.kind = MinigameKind.Balance;
            station.solvesNode = "line_b.water";
            station.ownsTarget = false;
            station.opensOnChoice = "line_b";
            station.balanceSeconds = 6f;
            station.balanceTolerance = 0.3f;
            station.balanceDrift = 0.55f;
            station.balanceSpill = 0.8f;
            EditorUtility.SetDirty(shaduf);
            return true;
        }

        private static bool SetupStation(Transform root, string name, MinigameKind kind, string node, string dialogueFile,
            Vector3 position, float yaw, string prompt, bool withTablet)
        {
            var go = Child(root, name);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            if (withTablet && go.transform.Find("Tábua") == null)
            {
                // Placeholder: a clay tablet on a stand, so the station is something to walk up to.
                var tablet = Child(go.transform, "Tábua");
                Primitive(tablet, PrimitiveType.Cube, Material("Mud Brick"));
                tablet.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                tablet.transform.localScale = new Vector3(0.6f, 0.9f, 0.5f);
                if (tablet.TryGetComponent(out Collider c)) Object.DestroyImmediate(c);
            }

            if (!go.TryGetComponent(out BoxCollider box)) box = go.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = new Vector3(0f, 0.9f, 0f);
            box.size = withTablet ? new Vector3(1f, 1.8f, 1f) : new Vector3(3f, 2.4f, 0.8f);

            if (!go.TryGetComponent(out PropInteractable prop)) prop = go.AddComponent<PropInteractable>();
            prop.dialogue = Dialogue(dialogueFile);
            prop.promptOverride = prompt;
            prop.talkPointOffset = new Vector3(0f, 1f, 0f);
            prop.speechPointOffset = new Vector3(0f, 1.6f, 0f);

            if (!go.TryGetComponent(out MinigameStation station)) station = go.AddComponent<MinigameStation>();
            station.kind = kind;
            station.solvesNode = node;
            if (kind == MinigameKind.Receipt)
            {
                station.lineLabels = ReceiptLabels;
                station.lineCounts = ReceiptCounts;
            }
            EditorUtility.SetDirty(go);
            return prop.dialogue != null;
        }

        /// <summary>
        /// What the mosaic station is about, on the wall itself: a panel of real cone heads at hand height on the gate
        /// tower's mosaic, with a diamond of empty sockets in the middle ("no meio do desenho, faltam cones") and a basket
        /// of loose cones on the floor below. From <c>final_puzzle</c> on, the gap is filled and the basket is gone.
        /// The tower's inner mosaic face is at z = 3.12 in the Eanna's frame (MesopotamiaMapBuilder.BuildEanna), 0.78 m
        /// behind the station.
        /// </summary>
        private static bool DressMosaic(Transform root)
        {
            var station = root.Find("Estação: Mosaico");
            if (station == null) return false;
            var props = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Props.mat");
            GameObject Piece(string name, Mesh mesh, Vector3 local)
            {
                var saved = QuestPropDressing.SaveMesh(mesh, MesopotamiaQuestProps.MeshFolder, mesh.name);
                var go = QuestPropDressing.Model(station.gameObject, saved, new[] { props }, name);
                go.transform.localPosition = local;
                return go;
            }
            const float wall = -0.775f;
            var gap = Piece("Cones Faltando", MesopotamiaQuestProps.MosaicPanel(false), new Vector3(0f, 2.15f, wall));
            var full = Piece("Cones Completos", MesopotamiaQuestProps.MosaicPanel(true), new Vector3(0f, 2.15f, wall));
            var basket = Piece("Cesto de Cones", MesopotamiaQuestProps.ConeBasket(), new Vector3(-0.9f, 0f, -0.3f));
            QuestNodeActivator.Configure(station.gameObject, new[] { gap, basket }, null, null, new[] { "final_puzzle" }, null);
            QuestNodeActivator.Configure(station.gameObject, new[] { full }, new[] { "final_puzzle" }, null, null, null);
            full.SetActive(false);
            EditorUtility.SetDirty(station.gameObject);
            return true;
        }

        // ------------------------------------------------------------ exit

        /// <summary>
        /// The portal in the shrine on the ziggurat top (interior x ±3.9, z 6.35..10.65 around the ziggurat centre,
        /// floor at 20 m): a trigger plus a glowing panel shown once <c>ending</c> is reached.
        /// </summary>
        private static bool SetupPortal(Transform root)
        {
            var go = Child(root, "Portal de Saída");
            float floor = GroundY(new Vector2(Ziggurat.x, Ziggurat.z + 8.6f), TopTerraceRay());
            go.transform.SetPositionAndRotation(new Vector3(Ziggurat.x, floor, Ziggurat.z + 8.6f), Quaternion.identity);

            if (!go.TryGetComponent(out BoxCollider box)) box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.2f, 0f);
            box.size = new Vector3(6f, 2.4f, 3.4f);

            var glow = Child(go.transform, "Brilho");
            Primitive(glow, PrimitiveType.Cube, PortalMaterial());
            glow.transform.localPosition = new Vector3(0f, 1.5f, 1.6f);
            glow.transform.localScale = new Vector3(2.4f, 3f, 0.08f);
            if (glow.TryGetComponent(out Collider c)) Object.DestroyImmediate(c);

            if (!go.TryGetComponent(out LevelExitPortal portal)) portal = go.AddComponent<LevelExitPortal>();
            portal.enabledOnNode = "ending";
            portal.showWhenOpen = new[] { glow };
            EditorUtility.SetDirty(go);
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

        private static Transform Marker(Transform root, string name, Vector3 xz, float yaw, float fromY = 200f)
        {
            var t = Child(root, name).transform;
            t.SetPositionAndRotation(new Vector3(xz.x, GroundY(new Vector2(xz.x, xz.z), fromY), xz.z), Quaternion.Euler(0f, yaw, 0f));
            return t;
        }

        /// <summary>Ray start for the top terrace: under the shrine roof (24.35 m), above the 20 m floor.</summary>
        private static float TopTerraceRay() => GroundY(new Vector2(EannaX, EannaSouthZ - 7f)) + UnderShrineRoof;

        /// <summary>Adds the primitive's mesh to an existing object instead of creating a second one.</summary>
        private static GameObject Primitive(GameObject go, PrimitiveType type, Material material)
        {
            if (!go.TryGetComponent(out MeshFilter filter))
            {
                var temp = GameObject.CreatePrimitive(type);
                filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
            }
            if (!go.TryGetComponent(out MeshRenderer renderer)) renderer = go.AddComponent<MeshRenderer>();
            if (material != null) renderer.sharedMaterial = material;
            return go;
        }

        private static Vector3 Ground(Vector2 xz) => new Vector3(xz.x, GroundY(xz), xz.y);

        /// <summary>Highest solid surface below <paramref name="fromY"/>, ignoring people, triggers and our own pieces. 0 when nothing is there.</summary>
        private static float GroundY(Vector2 xz, float fromY = 200f)
        {
            var hits = Physics.RaycastAll(new Vector3(xz.x, fromY, xz.y), Vector3.down, fromY + 200f, ~0, QueryTriggerInteraction.Ignore);
            var mine = GameObject.Find(Root)?.transform;
            float best = float.NegativeInfinity;
            foreach (var hit in hits)
            {
                if (hit.collider.GetComponentInParent<InteractableTarget>() != null) continue;
                if (mine != null && hit.collider.transform.IsChildOf(mine)) continue; // our own blockers and stations
                best = Mathf.Max(best, hit.point.y);
            }
            return float.IsNegativeInfinity(best) ? 0f : best;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static DialogueAsset Dialogue(string file)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>($"{DialogueFolder}/{file}.asset");
            if (asset == null) Debug.LogWarning($"[Systems] '{DialogueFolder}/{file}.asset' missing (meso-content writes it).");
            return asset;
        }

        private static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{name}.mat");

        private static Material PortalMaterial()
        {
            string path = $"{MaterialFolder}/Systems Portal.mat";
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
