using System.Linq;
using Atlas.Core.Puzzles;
using Atlas.Dialogue;
using Atlas.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Liga na cena aberta tudo o que o conteúdo da Mesopotâmia precisa: diálogo e gatilho de quest nos
    /// NPCs, e os objetos de rota (onde se pega e onde se usa cada item de missão). Idempotente.
    /// <para>
    /// Os objetos criados aqui são cubos provisórios (decisão do usuário) sob <c>Puzzles (Setup)</c>, fora
    /// de <c>Mesopotamia (Gerado)</c>, para sobreviver a um <b>Build Map</b>. O que este menu põe em objetos
    /// gerados (NPCs, a mesa do Escriba) some num rebuild: rode este menu de novo depois.
    /// Portões, relocadores, estações de minijogo e o portal são de <c>Setup Systems</c> (meso-systems).
    /// </para>
    /// </summary>
    internal static class MesopotamiaPuzzleSetup
    {
        private const string DialogueFolder = "Assets/_Atlas/Environment/Mesopotamia/Dialogue";
        private const string MeshFolder = "Assets/_Atlas/Environment/Mesopotamia/Meshes";
        private const string MaterialFolder = "Assets/_Atlas/Environment/Mesopotamia/Materials";
        private const string PuzzleRoot = "Puzzles (Setup)";
        private const string SessionObject = "Level Session";
        private const string CreatedMarker = "Criado pelo Setup de Conteúdo";

        private static readonly Vector2 MarketCenter = new Vector2(-10f, 32f);
        private static readonly Vector2 BrickYard = new Vector2(-44f, 6f);

        /// <summary>NPC (nome na cena) -> diálogo e nós alcançados ao começar a conversa.</summary>
        private static readonly (string npc, string dialogue, string[] reaches)[] Npcs =
        {
            ("Guarda do Portão", "Gate Guard", new string[0]),
            ("Barqueiro", "Boatman", new string[0]),
            ("Mercador", "Merchant", new string[0]),
            ("Moradora das Tâmaras", "Resident", new string[0]),
            ("Escriba", "Scribe", new string[0]),
            ("Aprendiz de Escriba", "Apprentice", new string[0]),
            ("Agricultor", "Farmer", new string[0]),
            ("Sacerdote de Anu", "Priest of Anu", new string[0]),
            ("Sacerdotisa", "Priestess", new string[0]),
            ("Guarda do Eanna", "Temple Guard", new string[0])
        };

        [MenuItem("Atlas/Mesopotamia/Setup Content In Scene")]
        public static void SetupContent()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.name.Contains("Mesopotamia"))
            {
                Debug.LogWarning("[Conteúdo] abra Mesopotamia.unity antes de rodar isto.");
                return;
            }
            Physics.SyncTransforms();

            SetupSession();
            EnsureMerchant();
            EnsureResident();
            int npcs = Npcs.Count(n => WireNpc(n.npc, n.dialogue, n.reaches));

            var root = (GameObject.Find(PuzzleRoot) ?? new GameObject(PuzzleRoot)).transform;
            int props = 0;
            // Porto: o pote de betume fica no cais do leste (x 46), uns 26 m do Barqueiro: a busca é a rota.
            if (Placeholder(root, "Pote de Betume", "Bitumen Pot", Near("POI - Porto de Uruk", new Vector3(26f, 0f, -6f)),
                    new Vector3(0.6f, 0.6f, 0.6f), "Aperte E / X para pegar o betume")) props++;
            // Linha A: argila na margem do canal da cidade, ~57 m a nordeste da mesa; a mesa gerada recebe a argila.
            // O POI do canal fica SOBRE a ponte, e 3,5 m ao longo dela deixavam a argila na boca da
            // ponte, no caminho de quem atravessa. Agora ela fica ao LADO: bem menos para dentro da
            // água (x) e bem mais ao longo do canal (z), na margem leste, longe da cabeceira da ponte.
            if (Placeholder(root, "Margem de Argila", "Clay Bank", FreeGround(Near("POI - Canais da Cidade", new Vector3(3.2f, 0f, 13f)), 10f),
                    new Vector3(1.2f, 0.4f, 1.2f), "Aperte E / X para pegar argila")) props++;
            if (AttachToExisting("Mesa do Escriba", "Scribe Desk", "Aperte E / X para usar a mesa")) props++;
            // Linha B: o balde vem da aldeia de junco (o mudhif ocupa 9 m em volta do POI, as cabanas ficam
            // a ~12 m), junto da moradora da aldeia; as comportas ficam no canal dos campos.
            if (Placeholder(root, "Balde de Junco", "Reed Bucket", FreeGround(Near("POI - Casa de Junco", new Vector3(6.5f, 0f, -10f)), 6f),
                    new Vector3(0.6f, 0.7f, 0.6f), "Aperte E / X para pegar o balde")) props++;
            // Linha B, o canal: tres comportas e o shaduf, trabalhados na ordem que a agua permite.
            props += Canal(root);
            // Side quest da olaria: fora dos 4,5 m da grade de tijolos (que não tem collider), do lado de quem chega.
            if (Placeholder(root, "Forma de Tijolo", "Brick Mould", Ground(BrickYard + new Vector2(5.8f, 1.5f)),
                    new Vector3(1f, 0.3f, 0.6f), "Aperte E / X para moldar um tijolo")) props++;
            // Linha C: brasas do braseiro gerado DIANTE do portão do Eanna, ao lado do guarda; sem ele, um novo.
            var gateBrazier = GateBrazier(root);
            if (gateBrazier != null) props++;
            // 3 m à frente do sacerdote, no mesmo piso do terraço (sem raio: ele bateria no telhado do templo).
            var priest = FindByName("Sacerdote de Anu");
            if (priest != null && Brazier(root, "Altar de Anu", "Anu Altar",
                    priest.transform.position + priest.transform.forward * 3f, "Aperte E / X para usar o altar")) props++;
            int cleaned = UnhookCourtyardBraziers(gateBrazier);
            MesopotamiaQuestPoiSetup.SetupCurrentScene(); // POI - Olaria; removes the stale quest POIs
            WorldReactions(root); // v2: props and light that change with the quest

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Conteúdo] {npcs} NPCs ligados, {props} objetos de rota, {cleaned} braseiros do pátio desligados.");
        }

        /// <summary>Batch: abre a cena, roda o setup e salva. Não comitar a cena (spec D4).</summary>
        public static void SetupContentBatch()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Atlas/CulturalScenes/Mesopotamia.unity");
            SetupContent();
            EditorSceneManager.SaveScene(scene);
        }

        // ------------------------------------------------------------ sessão

        /// <summary>Relógio da brasa e o filtro de opções de diálogo, no objeto da sessão.</summary>
        private static void SetupSession()
        {
            var session = GameObject.Find(SessionObject);
            if (session == null)
            {
                Debug.LogWarning($"[Conteúdo] '{SessionObject}' não existe. Rode Atlas > Pause Menu > Add To Current Scene.");
                return;
            }
            if (!session.TryGetComponent(out QuestChoiceGate _)) session.AddComponent<QuestChoiceGate>();
            if (!session.TryGetComponent(out CarriedItemClock clock)) clock = session.AddComponent<CarriedItemClock>();
            if (clock.burns == null || clock.burns.Length == 0)
            {
                // 75 s andando dá para ir e voltar com folga; correndo, não dá nem metade do caminho.
                clock.burns = new[]
                {
                    new CarriedItemClock.Burn
                    {
                        itemId = "item.eanna_ember", seconds = 75f, runMultiplier = 3f, expiredFlag = "world.brasa_apagou"
                    }
                };
                EditorUtility.SetDirty(clock);
            }
            // A scene that already has the clock keeps its old flag name: bring it in line (world.* is not a decision).
            foreach (var burn in clock.burns)
                if (burn.itemId == "item.eanna_ember" && burn.expiredFlag != "world.brasa_apagou")
                {
                    burn.expiredFlag = "world.brasa_apagou";
                    EditorUtility.SetDirty(clock);
                }
        }

        // ------------------------------------------------------------ o mundo reage

        /// <summary>
        /// Placeholders that appear or vanish with the quest (QuestNodeActivator): the altar flame, clay on the desk,
        /// mud in the sluices and water in the canal, roof smoke after the duel. Only shape and colour: art comes later.
        /// </summary>
        private static void WorldReactions(Transform root)
        {
            var host = root.Find("Reações do Mundo");
            if (host == null)
            {
                host = new GameObject("Reações do Mundo").transform;
                host.SetParent(root, false);
            }
            var altar = FindByName("Altar de Anu");
            if (altar != null)
            {
                var flame = Reaction(host, "Chama do Altar", PrimitiveType.Sphere, altar.transform.position + Vector3.up * 1.7f,
                    new Vector3(0.5f, 0.9f, 0.5f), new Color(1f, 0.55f, 0.1f), true);
                if (flame.GetComponentInChildren<Light>() == null)
                {
                    var lightGo = new GameObject("Luz da Chama");
                    lightGo.transform.SetParent(flame.transform, false);
                    var light = lightGo.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.6f, 0.25f);
                    light.range = 16f;
                    light.intensity = 4f;
                }
                Activate(host, "Chama do Altar", flame, new[] { "line_c.lit" }, null);
            }
            var desk = FindByName("Mesa do Escriba");
            if (desk != null)
            {
                var top = desk.GetComponentsInChildren<Renderer>().Select(r => r.bounds).DefaultIfEmpty(new Bounds(desk.transform.position, Vector3.one))
                    .Aggregate((a, b) => { a.Encapsulate(b); return a; });
                var clay = Reaction(host, "Argila na Mesa", PrimitiveType.Cube, new Vector3(top.center.x, top.max.y + 0.06f, top.center.z),
                    new Vector3(0.5f, 0.1f, 0.4f), new Color(0.35f, 0.24f, 0.16f), false);
                Activate(host, "Argila na Mesa", clay, new[] { "line_a.clay" }, null);
            }
            var sluices = root.Find("Comportas Assoreadas");
            if (sluices != null)
            {
                var mud = Reaction(host, "Lama das Comportas", PrimitiveType.Cube, sluices.position + Vector3.up * 0.9f,
                    new Vector3(2.7f, 0.5f, 1.0f), new Color(0.3f, 0.22f, 0.14f), false);
                Activate(host, "Lama das Comportas", mud, null, new[] { "line_b.water" });
                var water = Reaction(host, "Água nas Comportas", PrimitiveType.Cube, sluices.position + sluices.forward * 1.8f + Vector3.up * 0.15f,
                    new Vector3(2.5f, 0.15f, 3.2f), new Color(0.25f, 0.5f, 0.75f), false);
                Activate(host, "Água nas Comportas", water, new[] { "line_b.water" }, null);
            }
            var smoke = FindByName("Fumaça dos Telhados");
            if (smoke != null) Activate(host, "Fumaça dos Telhados", smoke, new[] { "battle" }, null);
        }

        private static GameObject Reaction(Transform host, string name, PrimitiveType shape, Vector3 position, Vector3 scale,
            Color color, bool unlit)
        {
            var existing = host.Find(name);
            var go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(shape);
            go.name = name;
            go.transform.SetParent(host, true);
            go.transform.position = position;
            go.transform.localScale = scale;
            if (go.TryGetComponent(out Collider collider)) Object.DestroyImmediate(collider); // decoration, never in the way
            var material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static void Activate(Transform root, string label, GameObject target, string[] showNodes, string[] hideNodes)
        {
            var existing = root.Find(label + " (Ativador)");
            var host = existing != null ? existing.gameObject : new GameObject(label + " (Ativador)");
            host.transform.SetParent(root, false);
            QuestNodeActivator.Configure(host, new[] { target }, showNodes, null, hideNodes, null);
        }

        // ------------------------------------------------------------ NPCs

        private static bool WireNpc(string name, string dialogueFile, string[] reaches)
        {
            var npc = FindByName(name);
            if (npc == null)
            {
                Debug.LogWarning($"[Conteúdo] NPC '{name}' não está na cena.");
                return false;
            }
            if (!npc.TryGetComponent(out NpcDialogue talk)) talk = npc.AddComponent<NpcDialogue>();
            talk.dialogue = Dialogue(dialogueFile);
            // O gatilho é quem transforma as escolhas em flags, itens e nós: todo NPC com escolhas precisa dele.
            if (!npc.TryGetComponent(out QuestNpcTrigger trigger)) trigger = npc.AddComponent<QuestNpcTrigger>();
            trigger.reachesNodes = reaches;
            EditorUtility.SetDirty(npc);
            return true;
        }

        /// <summary>
        /// O Mercador é gerado pelo Build Map; a cena atual não tem um. Sem ele, cria uma cópia de um morador.
        /// Quando um gerado aparece (rebuild), a cópia criada aqui sai.
        /// </summary>
        private static void EnsureMerchant()
        {
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name == "Mercador").Select(t => t.gameObject).ToList();
            var created = all.Where(IsCreatedHere).ToList();
            if (all.Count > created.Count)
            {
                foreach (var copy in created) Object.DestroyImmediate(copy);
                return;
            }
            if (created.Count > 0) return;
            var copyOf = NearestResident(MarketCenter);
            if (copyOf == null)
            {
                Debug.LogWarning("[Conteúdo] sem Mercador e sem morador para copiar.");
                return;
            }
            var merchant = Object.Instantiate(copyOf, copyOf.transform.parent);
            merchant.name = "Mercador";
            merchant.transform.position = Ground(MarketCenter + new Vector2(5.5f, -3f));
            new GameObject(CreatedMarker).transform.SetParent(merchant.transform, false);
        }

        /// <summary>A moradora das tâmaras é o morador mais perto do mercado, renomeado.</summary>
        private static void EnsureResident()
        {
            if (FindByName("Moradora das Tâmaras") != null) return;
            var resident = NearestResident(MarketCenter);
            if (resident != null) resident.name = "Moradora das Tâmaras";
            else Debug.LogWarning("[Conteúdo] nenhum 'Morador' perto do mercado para dar tâmaras.");
        }

        private static GameObject NearestResident(Vector2 near) =>
            Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "Morador")
                .OrderBy(t => (new Vector2(t.position.x, t.position.z) - near).sqrMagnitude)
                .Select(t => t.gameObject).FirstOrDefault();

        private static bool IsCreatedHere(GameObject go) => go.transform.Find(CreatedMarker) != null;

        // ------------------------------------------------------------ objetos de rota

        /// <summary>Cubo provisório com collider, alvo de E e ponte de quest.</summary>
        // ------------------------------------------------------------ o canal da Linha B

        private const string PuzzleFolder = "Assets/_Atlas/Environment/Mesopotamia/Puzzles";

        /// <summary>
        /// Where each gate stands on the irrigation canal. The canal's control points run
        /// (150,6) → (141,40) → (138,120) → (135,200) → (120,262) → west to the barley
        /// (<c>MesopotamiaMapBuilder.FarmCanalControl</c>), so low z is the river end and upstream:
        /// the head gate is where the canal leaves the river, the shaduf sits 43 m along it at
        /// (132.6, 162.5), and the field gate is 16 m past that, where the mud and water of the
        /// world reactions already are. Working them in order is a walk of about sixty metres down
        /// the canal, and the village gate is 37 m further on.
        /// <para>
        /// The village gate is off the solution (<c>order: 0</c> in the definition) and exists so
        /// the <c>partilha</c> decision has something to be about.
        /// </para>
        /// </summary>
        private static readonly (string name, string dialogue, string gateId, Vector2 at)[] CanalGates =
        {
            ("Comporta da Cabeceira", "Head Sluice",    "sluice.head",    new Vector2(138f, 120f)),
            ("Comportas Assoreadas",  "Sluices",        "sluice.field",   new Vector2(132.6f, 178f)),
            ("Comporta da Aldeia",    "Village Sluice", "sluice.village", new Vector2(128f, 215f))
        };

        /// <summary>
        /// Three gates and a shaduf in place of the one choice that cleared the mud. The rules live
        /// in <c>Atlas.Core.Puzzles.SluiceNetwork</c>; the shaduf owns them and each gate points
        /// back at it. Nothing here draws a panel: the plank turning and the water running are the
        /// whole interface, which is what lets line B be a route with a puzzle in it rather than a
        /// minigame at the end of one.
        /// </summary>
        private static int Canal(Transform root)
        {
            var definition = AssetDatabase.LoadAssetAtPath<PuzzleDefinition>($"{PuzzleFolder}/Sluice Puzzle.asset");
            if (definition == null)
            {
                Debug.LogWarning($"[Canal] '{PuzzleFolder}/Sluice Puzzle.asset' não existe.");
                return 0;
            }

            // O shaduf é malha do mapa e manda nas regras. Sem ele não há canal: as comportas não
            // têm a quem relatar, então nem vale criá-las.
            var shaduf = FindByName("Shaduf");
            if (shaduf == null)
            {
                Debug.LogWarning("[Canal] 'Shaduf' não está na cena.");
                return 0;
            }
            Attach(shaduf, "Shaduf Lever", "Aperte E / X para levantar o shaduf", new Vector3(2.4f, 2.2f, 1.6f));
            if (!shaduf.TryGetComponent(out ShadufWaterPuzzle puzzle))
                puzzle = shaduf.AddComponent<ShadufWaterPuzzle>();
            puzzle.definition = definition;
            puzzle.solvesNode = "line_b.water";
            // line_b.water já devolve o balde (removesItems do nó), então o puzzle não o remove de novo.
            puzzle.removesItems = new string[0];
            puzzle.requiresItem = "item.bucket";
            puzzle.requiresNode = "line_b.contact";
            puzzle.missingToolLine = "A lama está dura e funda. Sem um balde, não sai com a mão.";
            EditorUtility.SetDirty(puzzle);

            int made = 1;
            foreach (var (name, dialogue, gateId, at) in CanalGates)
            {
                if (!Placeholder(root, name, dialogue, Ground(at), new Vector3(2.5f, 1.2f, 0.6f),
                        "Aperte E / X para mexer na comporta"))
                    continue;

                var go = root.Find(name).gameObject;
                if (!go.TryGetComponent(out SluiceGate gate)) gate = go.AddComponent<SluiceGate>();
                gate.puzzle = puzzle;
                gate.gateId = gateId;
                gate.puzzleId = definition.puzzleId;
                gate.plank = null; // o cubo provisório é a própria prancha até existir arte
                EditorUtility.SetDirty(gate);
                made++;
            }

            return made;
        }

        private static bool Placeholder(Transform root, string name, string dialogueFile, Vector3? position,
            Vector3 size, string prompt)
        {
            if (position == null) return false;
            var existing = root.Find(name);
            var go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, true);
            go.transform.position = position.Value + Vector3.up * (size.y * 0.5f);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Props.mat");
            // O collider do cubo já é sólido e do tamanho dele; a conversa fica um pouco acima.
            Attach(go, dialogueFile, prompt, null);
            return true;
        }

        /// <summary>Um braseiro de verdade (malha do mapa), para fogo e altar.</summary>
        private static bool Brazier(Transform root, string name, string dialogueFile, Vector3? position, string prompt)
        {
            if (position == null) return false;
            var existing = root.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position.Value;
            if (!go.TryGetComponent(out MeshFilter filter)) filter = go.AddComponent<MeshFilter>();
            if (!go.TryGetComponent(out MeshRenderer renderer)) renderer = go.AddComponent<MeshRenderer>();
            filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/Brazier.asset");
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Props.mat");
            Attach(go, dialogueFile, prompt, new Vector3(1.4f, 1.6f, 1.4f));
            return true;
        }

        private static bool AttachToExisting(string name, string dialogueFile, string prompt)
        {
            var go = FindByName(name);
            if (go == null)
            {
                Debug.LogWarning($"[Conteúdo] '{name}' não está na cena.");
                return false;
            }
            Attach(go, dialogueFile, prompt, new Vector3(1.6f, 1.4f, 1.2f));
            return true;
        }

        /// <summary>Collider (se pedido) + PropInteractable + a ponte de quest, sem duplicar nada.</summary>
        private static void Attach(GameObject go, string dialogueFile, string prompt, Vector3? boxSize)
        {
            if (boxSize != null)
            {
                // O interactor varre colliders não-trigger; uma caixa generosa facilita mirar de pé ao lado.
                if (!go.TryGetComponent(out BoxCollider box)) box = go.AddComponent<BoxCollider>();
                box.isTrigger = false;
                box.center = new Vector3(0f, boxSize.Value.y * 0.5f, 0f);
                box.size = boxSize.Value;
            }
            if (!go.TryGetComponent(out PropInteractable prop)) prop = go.AddComponent<PropInteractable>();
            prop.dialogue = Dialogue(dialogueFile);
            prop.promptOverride = prompt;
            prop.talkPointOffset = new Vector3(0f, 1f, 0f);
            prop.speechPointOffset = new Vector3(0f, 1.6f, 0f);
            // Sem reachesNodes: tudo vem da escolha do jogador, via ApplyChoice.
            if (!go.TryGetComponent(out QuestNpcTrigger trigger)) trigger = go.AddComponent<QuestNpcTrigger>();
            trigger.reachesNodes = new string[0];
            EditorUtility.SetDirty(go);
        }

        /// <summary>
        /// The generated "Braseiro" within 6 m of the Guarda do Eanna gets the ember dialogue; the copy an
        /// earlier run created is removed so only one brazier stands there. Created only if none is generated.
        /// </summary>
        private static GameObject GateBrazier(Transform root)
        {
            const string created = "Braseiro do Portão";
            var guard = FindByName("Guarda do Eanna");
            if (guard == null)
            {
                Debug.LogWarning("[Conteúdo] 'Guarda do Eanna' não está na cena; sem braseiro de brasas.");
                return null;
            }
            var generated = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "Braseiro" && Vector3.Distance(t.position, guard.transform.position) < 6f)
                .OrderBy(t => Vector3.Distance(t.position, guard.transform.position))
                .Select(t => t.gameObject).FirstOrDefault();
            var copy = root.Find(created);
            if (generated == null)
            {
                Brazier(root, created, "Eanna Brazier", Near("Guarda do Eanna", new Vector3(2.5f, 0f, 0f)), "Aperte E / X para pegar fogo");
                return root.Find(created).gameObject;
            }
            if (copy != null) Object.DestroyImmediate(copy.gameObject);
            Attach(generated, "Eanna Brazier", "Aperte E / X para pegar fogo", new Vector3(1.4f, 1.6f, 1.4f));
            return generated;
        }

        /// <summary>
        /// O checkpoint anterior tirava brasa de um braseiro do pátio, que só abre com os 3 fragmentos
        /// (deadlock). Desliga qualquer outro braseiro gerado ainda ligado ao diálogo das brasas.
        /// </summary>
        private static int UnhookCourtyardBraziers(GameObject keep)
        {
            var ember = Dialogue("Eanna Brazier");
            int cleaned = 0;
            foreach (var prop in Object.FindObjectsByType<PropInteractable>(FindObjectsSortMode.None))
            {
                if (prop.name != "Braseiro" || prop.dialogue != ember || prop.gameObject == keep) continue;
                if (prop.TryGetComponent(out QuestNpcTrigger trigger)) Object.DestroyImmediate(trigger);
                if (prop.TryGetComponent(out BoxCollider box)) Object.DestroyImmediate(box);
                var go = prop.gameObject;
                Object.DestroyImmediate(prop);
                EditorUtility.SetDirty(go);
                cleaned++;
            }
            return cleaned;
        }

        // ------------------------------------------------------------ posição

        /// <summary>
        /// Ponto no chão perto de um objeto da cena, ou de <paramref name="fallback"/> se ele não existir.
        /// </summary>
        private static Vector3? Near(string anchor, Vector3 offset, Vector2? fallback = null)
        {
            var go = FindByName(anchor);
            if (go == null)
            {
                if (fallback != null) return Ground(fallback.Value);
                Debug.LogWarning($"[Conteúdo] '{anchor}' não está na cena; o objeto ao lado dele não foi posto.");
                return null;
            }
            var p = go.transform.position + offset;
            return Ground(new Vector2(p.x, p.z), p.y);
        }

        /// <summary>
        /// The free ground spot nearest to <paramref name="seed"/>, within <paramref name="maxRadius"/>: the first
        /// surface below is the terrain (not a roof, deck or prop), at street level (not a canal bed), and
        /// nothing solid stands within 0.8 m. Falls back to the seed.
        /// </summary>
        private static Vector3? FreeGround(Vector3? seed, float maxRadius)
        {
            if (seed == null) return null;
            var root = GameObject.Find(PuzzleRoot);
            for (float r = 0f; r <= maxRadius; r += 1.5f)
            for (int k = 0; k < (r == 0f ? 1 : 12); k++)
            {
                float a = k * Mathf.PI / 6f;
                var p = seed.Value + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                var hit = Physics.RaycastAll(new Vector3(p.x, 400f, p.z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => root == null || !h.transform.IsChildOf(root.transform))
                    .OrderBy(h => h.distance).FirstOrDefault();
                if (!(hit.collider is TerrainCollider) || hit.point.y < seed.Value.y - 0.4f) continue;
                bool crowded = Physics.OverlapSphere(hit.point + Vector3.up * 0.9f, 0.8f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(c => !(c is TerrainCollider) && (root == null || !c.transform.IsChildOf(root.transform)));
                if (!crowded) return hit.point;
            }
            Debug.LogWarning($"[Conteúdo] sem chão livre perto de {seed.Value}; usando o ponto original.");
            return seed;
        }

        /// <summary>Altura do chão por raio vindo de cima; sem chão, usa <paramref name="fallbackY"/>.</summary>
        private static Vector3 Ground(Vector2 p, float fallbackY = 0f)
        {
            var root = GameObject.Find(PuzzleRoot);
            var hits = Physics.RaycastAll(new Vector3(p.x, 400f, p.y), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => root == null || !h.transform.IsChildOf(root.transform))
                .OrderBy(h => h.distance);
            foreach (var hit in hits) return hit.point;
            return new Vector3(p.x, fallbackY, p.y);
        }

        private static GameObject FindByName(string name) =>
            Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name == name).Select(t => t.gameObject)
                .OrderBy(g => IsCreatedHere(g) ? 1 : 0).FirstOrDefault();

        private static DialogueAsset Dialogue(string file)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>($"{DialogueFolder}/{file}.asset");
            if (asset == null)
                Debug.LogWarning($"[Conteúdo] '{file}.asset' não existe. Rode Atlas > Mesopotamia > Update All Content primeiro.");
            return asset;
        }
    }
}
