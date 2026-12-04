using System.Collections.Generic;
using System.Linq;
using Atlas.Dialogue;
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
        /// <summary>Margem oeste do canal da cidade na altura da Casa das Tábuas (ScribeCorner fica em 47, 95).</summary>
        private static readonly Vector2 ClayBankSeed = new Vector2(68f, 95f);
        /// <summary>Na estrada do portão leste (110, 140) para os campos, a caminho do shaduf (132.6, 162.5).</summary>
        private static readonly Vector2 BucketSeed = new Vector2(119f, 150f);
        private static readonly Vector2 BrickYard = new Vector2(-44f, 6f);

        /// <summary>
        /// Ninguém alcança nó nenhum só por ser cumprimentado: todo progresso sai de uma escolha
        /// (<c>QuestNpcTrigger.ApplyChoice</c>) ou de uma fala livre (<see cref="Remarks"/>). Dizer olá
        /// não é um passo de missão.
        /// </summary>
        private static readonly string[] Nothing = new string[0];

        /// <summary>NPC (nome na cena) -> diálogo e nós alcançados ao começar a conversa.</summary>
        private static readonly (string npc, string dialogue, string[] reaches)[] Npcs =
        {
            ("Guarda do Portão", "Gate Guard", Nothing),
            ("Barqueiro", "Boatman", Nothing),
            ("Mercador", "Merchant", Nothing),
            ("Moradora das Tâmaras", "Resident", Nothing),
            ("Escriba", "Scribe", Nothing),
            ("Agricultor", "Farmer", Nothing),
            ("Sacerdote de Anu", "Priest of Anu", Nothing),
            ("Sacerdotisa", "Priestess", Nothing),
            ("Porteiro do Eanna", "Temple Guard", Nothing)
        };

        /// <summary>
        /// The dialogue files of the people this content owns — the same nine that <see cref="GiveAsides"/>
        /// gives a mouth to, which is who can say something over their own head.
        /// </summary>
        internal static IEnumerable<string> SpeakingFiles => Npcs.Select(n => n.dialogue);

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
            MesopotamiaPlacementSetup.Rename(); // antes de procurar NPC por nome

            SetupSession();
            EnsureMerchant();
            EnsureResident();
            int npcs = Npcs.Count(n => WireNpc(n.npc, n.dialogue, n.reaches));
            npcs += StripStrangers();
            int remarks = WireRemarks();
            int asides = GiveAsides();

            var root = (GameObject.Find(PuzzleRoot) ?? new GameObject(PuzzleRoot)).transform;
            int props = 0;
            // Porto: o pote de betume fica no cais do leste (x 46), uns 26 m do Barqueiro: a busca é a rota.
            if (Modelled(root, "Pote de Betume", "Bitumen Pot", Near("POI - Porto de Uruk", new Vector3(26f, 0f, -6f)), 30f,
                    new Vector3(0.7f, 0.65f, 0.7f), "Aperte E / X para pegar o betume", MesopotamiaQuestProps.BitumenPot)) props++;
            // Linha A: argila na margem do canal da cidade. Ela ficava amarrada ao POI do canal, que
            // mora numa ponte 57 m a NORDESTE da mesa: uma caminhada longa, por um trajeto que não se
            // vê de onde o Escriba pede. O canal desce para o sul e passa por (72, 95), na altura da
            // Casa das Tábuas, com 3,6 m entre o eixo e a borda do barranco: a margem oeste fica em
            // torno de x 68, uns 22 m a LESTE da mesa e à vista de quem sai dela.
            if (Modelled(root, "Margem de Argila", "Clay Bank", FreeGround(Ground(ClayBankSeed), 8f), 270f,
                    new Vector3(1.6f, 0.45f, 1.4f), "Aperte E / X para pegar argila", MesopotamiaQuestProps.ClayBank)) props++;
            // A caixa acompanha a mesa maior (2,4 x 1,1), senão o E só pega no meio dela.
            if (AttachToExisting("Mesa do Escriba", "Scribe Desk", "Aperte E / X para usar a mesa",
                    new Vector3(2.6f, 1.4f, 1.6f))) props++;
            // Linha B: o balde ficava na aldeia de junco, a 265 m do canal — meio quilômetro de ida e
            // volta antes de o puzzle começar. Agora está no posto da estrada que sai do portão leste
            // (110, 140) rumo aos campos, a uns 20 m do shaduf e à vista de quem sai do portão.
            if (Modelled(root, "Balde de Junco", "Reed Bucket", FreeGround(Ground(BucketSeed), 8f), 200f,
                    new Vector3(0.7f, 0.8f, 0.8f), "Aperte E / X para pegar o balde", MesopotamiaQuestProps.ReedBucket,
                    new Vector3(0f, 0f, -0.1f))) props++;
            // Linha B: o shaduf é malha do mapa e é onde a linha acontece. Aqui ele ganha a fala e a
            // ponte de quest; a estação do minijogo vem depois, no Setup Systems.
            if (AttachToExisting("Shaduf", "Shaduf Lever", "Aperte E / X para puxar a vara",
                    new Vector3(2.4f, 2.2f, 1.6f))) props++;
            // Side quest da olaria: fora dos 4,5 m da grade de tijolos (que não tem collider), do lado de quem chega.
            if (Modelled(root, "Forma de Tijolo", "Brick Mould", Ground(BrickYard + new Vector2(5.8f, 1.5f)), 270f,
                    new Vector3(1.2f, 0.35f, 1.1f), "Aperte E / X para moldar um tijolo", MesopotamiaQuestProps.BrickMould)) props++;
            // Linha C: brasas do braseiro gerado DIANTE do portão do Eanna, ao lado do guarda; sem ele, um novo.
            var gateBrazier = GateBrazier(root);
            if (gateBrazier != null) props++;
            // 3 m à frente do sacerdote, no mesmo piso do terraço (sem raio: ele bateria no telhado do templo).
            var priest = FindByName("Sacerdote de Anu");
            if (priest != null && Altar(root, "Altar de Anu", "Anu Altar",
                    priest.transform.position + priest.transform.forward * 3f, priest.transform.eulerAngles.y, "Aperte E / X para usar o altar")) props++;
            int cleaned = UnhookCourtyardBraziers(gateBrazier);
            MesopotamiaPlacementSetup.Place(); // o que mexe em objetos gerados: aposentados, malhas, folga
            MesopotamiaQuestPoiSetup.SetupCurrentScene(); // POI - Olaria; removes the stale quest POIs
            WorldReactions(root); // v2: props and light that change with the quest

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Conteúdo] {npcs} NPCs ligados, {remarks} com fala livre, {asides} que falam de perto, " +
                      $"{props} objetos de rota, {cleaned} braseiros do pátio desligados.");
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
        /// Pieces of the world that appear or vanish with the quest (QuestNodeActivator): the altar flame, clay on the desk,
        /// the furrow at the shaduf (dry, then running) and roof smoke after the duel.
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
                // Tongues of flame in the map's glowing fire material, standing in the altar's bowl of ash.
                var flame = Reaction(host, "Chama do Altar", MesopotamiaQuestProps.AltarFlame(),
                    altar.transform.position + Vector3.up * (MesopotamiaQuestProps.AltarFireHeight - 0.04f), Quaternion.identity,
                    AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Fire.mat"));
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
                var clay = Reaction(host, "Argila na Mesa", MesopotamiaQuestProps.DeskClay(), new Vector3(top.center.x, top.max.y, top.center.z),
                    desk.transform.rotation, null);
                Activate(host, "Argila na Mesa", clay, new[] { "line_a.clay" }, null);
            }
            // O sulco ao pé do shaduf: seco antes de a água subir, correndo depois. Ficava amarrado à
            // comporta dos campos, que não existe mais; o shaduf é onde o jogador está quando muda.
            var shaduf = FindByName("Shaduf");
            if (shaduf != null)
            {
                // O sulco fica do lado dos campos, atrás do shaduf. A viga aponta para o canal (+Z do
                // mesh, "balde sobre o canal" no builder), então o campo é -forward: do outro lado
                // desenharia a água por cima do próprio canal.
                var foot = shaduf.transform.position;
                var field = foot - shaduf.transform.forward * 4f + Vector3.up * 0.05f;
                field -= Vector3.up * 0.05f;
                var dry = Reaction(host, "Sulco Seco", MesopotamiaQuestProps.Furrow(false), field, shaduf.transform.rotation, null);
                Activate(host, "Sulco Seco", dry, null, new[] { "line_b.water" });
                var water = Reaction(host, "Água no Sulco", MesopotamiaQuestProps.Furrow(true), field, shaduf.transform.rotation, null);
                Activate(host, "Água no Sulco", water, new[] { "line_b.water" }, null);
            }
            var smoke = FindByName("Fumaça dos Telhados");
            if (smoke != null) Activate(host, "Fumaça dos Telhados", smoke, new[] { "battle" }, null);
        }

        /// <summary>
        /// A piece of the world that appears or vanishes with the quest: <paramref name="mesh"/> drawn with
        /// <paramref name="material"/> (Props.mat when null; a mesh not yet saved goes to QuestProps). Decoration, never
        /// in the way: no collider. A scene saved with the old primitive gets it replaced in place.
        /// </summary>
        private static GameObject Reaction(Transform host, string name, Mesh mesh, Vector3 position, Quaternion rotation, Material material)
        {
            var existing = host.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(host, true);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one;
            foreach (var collider in go.GetComponents<Collider>()) Object.DestroyImmediate(collider);
            if (!AssetDatabase.Contains(mesh)) mesh = QuestPropDressing.SaveMesh(mesh, MesopotamiaQuestProps.MeshFolder, mesh.name);
            if (!go.TryGetComponent(out MeshFilter filter)) filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            if (!go.TryGetComponent(out MeshRenderer renderer)) renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material != null ? material : AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Props.mat");
            EditorUtility.SetDirty(go);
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

        /// <summary>
        /// Takes every node away from the people the content tables do not own: Gilgamesh, who is built
        /// by Setup Systems, and the leftover <c>Guide NPC</c> from the old dialogue demo.
        /// <para>
        /// The Guide was reaching <c>city_gate</c> and <c>hub</c>: a demo NPC standing in the market
        /// that opened the city gate by being greeted, behind the Guarda do Portão's back. Only the
        /// content tables hand out progress, and only through a choice or a free remark.
        /// </para>
        /// </summary>
        /// <summary>
        /// Every person the content owns gets an <c>NpcAside</c>. It decides for itself, from the state,
        /// whether this one has anything to decide: while he does not, the E prompt goes quiet and his
        /// line is said as a bubble when the player walks up. Props are left out — a sluice with nothing
        /// to decide has a prompt of its own to say why.
        /// </summary>
        private static int GiveAsides()
        {
            int touched = 0;
            foreach (var (name, _, _) in Npcs)
            {
                var person = FindByName(name);
                if (person == null) continue;
                if (!person.TryGetComponent(out NpcDialogue _)) continue;
                if (person.TryGetComponent(out NpcAside _)) { touched++; continue; }
                person.AddComponent<NpcAside>();
                EditorUtility.SetDirty(person);
                touched++;
            }
            return touched;
        }

        private static int StripStrangers()
        {
            var owned = new HashSet<string>(Npcs.Select(n => n.npc));
            int touched = 0;
            foreach (var person in Object.FindObjectsByType<NpcDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (owned.Contains(person.name)) continue;
                if (!person.TryGetComponent(out QuestNpcTrigger trigger)) continue;
                if (trigger.reachesNodes.Length > 0)
                {
                    Debug.Log($"[Conteúdo] '{person.name}' não é do conteúdo e alcançava " +
                              $"{string.Join(", ", trigger.reachesNodes)}; nada fica.");
                    trigger.reachesNodes = Nothing;
                    EditorUtility.SetDirty(person);
                    touched++;
                }
            }
            return touched;
        }

        /// <summary>
        /// Writes the free speeches onto their NPCs. Content, like everything else, comes from
        /// <c>MesopotamiaContent.Remarks</c> — never from hand edits in the scene.
        /// </summary>
        private static int WireRemarks()
        {
            int done = 0;
            foreach (var group in MesopotamiaContent.Remarks.GroupBy(r => r.npc))
            {
                var npc = FindByName(group.Key);
                if (npc == null)
                {
                    Debug.LogWarning($"[Conteúdo] '{group.Key}' não está na cena; a fala livre dele foi pulada.");
                    continue;
                }
                if (!npc.TryGetComponent(out NpcRemark speaker)) speaker = npc.AddComponent<NpcRemark>();
                speaker.remarks = group.Select(r => new NpcRemark.Remark
                {
                    onNode = r.onNode, lines = r.lines, reachesNode = r.reaches, once = true
                }).ToArray();
                EditorUtility.SetDirty(npc);
                done++;
            }
            return done;
        }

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

        /// <summary>
        /// A route prop with its own model (<see cref="MesopotamiaQuestProps"/>): solid box, E target and quest bridge on
        /// the root, the mesh on a child. A scene saved with the old placeholder cube has it stripped back and dressed.
        /// </summary>
        private static bool Modelled(Transform root, string name, string dialogueFile, Vector3? position, float yaw,
            Vector3 size, string prompt, System.Func<Mesh> model, Vector3 boxOffset = default)
        {
            if (position == null) return false;
            var existing = root.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(root, true);
            QuestPropDressing.StripPrimitive(go);
            go.transform.SetPositionAndRotation(position.Value, Quaternion.Euler(0f, yaw, 0f));
            Dress(go, model());
            QuestPropDressing.Box(go, size, boxOffset);
            Attach(go, dialogueFile, prompt, null);
            return true;
        }

        /// <summary>Hangs a vertex-coloured prop mesh (saved under QuestProps) on <paramref name="go"/>, drawn with Props.mat.</summary>
        private static GameObject Dress(GameObject go, Mesh mesh, string child = QuestPropDressing.ModelChild)
        {
            var saved = QuestPropDressing.SaveMesh(mesh, MesopotamiaQuestProps.MeshFolder, mesh.name);
            return QuestPropDressing.Model(go, saved, new[] { AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Props.mat") }, child);
        }

        /// <summary>
        /// Anu's altar: whitewashed mud brick with a bronze bowl of cold ash on top (<see cref="MesopotamiaQuestProps.AnuAltar"/>).
        /// It used to borrow the map's brazier, whose red coals contradicted "o altar está frio".
        /// </summary>
        private static bool Altar(Transform root, string name, string dialogueFile, Vector3? position, float yaw, string prompt)
        {
            if (position == null) return false;
            var existing = root.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(root, false);
            QuestPropDressing.StripPrimitive(go); // the brazier mesh it used to carry on its own root
            go.transform.SetPositionAndRotation(position.Value, Quaternion.Euler(0f, yaw, 0f));
            Dress(go, MesopotamiaQuestProps.AnuAltar());
            Attach(go, dialogueFile, prompt, new Vector3(1.4f, 1.6f, 1.4f));
            return true;
        }

        /// <summary>Um braseiro de verdade (malha do mapa), para o fogo do portão quando o mapa não tem um.</summary>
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

        private static bool AttachToExisting(string name, string dialogueFile, string prompt, Vector3? boxSize = null)
        {
            var go = FindByName(name);
            if (go == null)
            {
                Debug.LogWarning($"[Conteúdo] '{name}' não está na cena.");
                return false;
            }
            Attach(go, dialogueFile, prompt, boxSize ?? new Vector3(1.6f, 1.4f, 1.2f));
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
        /// The generated "Braseiro" within 6 m of the Porteiro do Eanna gets the ember dialogue; the copy an
        /// earlier run created is removed so only one brazier stands there. Created only if none is generated.
        /// </summary>
        private static GameObject GateBrazier(Transform root)
        {
            const string created = "Braseiro do Portão";
            var guard = FindByName("Porteiro do Eanna");
            if (guard == null)
            {
                Debug.LogWarning("[Conteúdo] 'Porteiro do Eanna' não está na cena; sem braseiro de brasas.");
                return null;
            }
            var generated = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "Braseiro" && Vector3.Distance(t.position, guard.transform.position) < 6f)
                .OrderBy(t => Vector3.Distance(t.position, guard.transform.position))
                .Select(t => t.gameObject).FirstOrDefault();
            var copy = root.Find(created);
            if (generated == null)
            {
                Brazier(root, created, "Eanna Brazier", Near("Porteiro do Eanna", new Vector3(2.5f, 0f, 0f)), "Aperte E / X para pegar fogo");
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
