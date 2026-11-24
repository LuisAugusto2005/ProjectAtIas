using System.IO;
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
    /// Põe na cena os puzzles das linhas A e B, no molde de <see cref="MesopotamiaPuzzleSetup"/>.
    /// Idempotente.
    /// <para>
    /// <b>Linha A</b> é uma rota curta com um painel no fim: a argila do Escriba secou, a água está
    /// no poço do mercado a uns 65 m, e o jarro derrama se o jogador correr. Na mesa, a água vira
    /// estilete e o recibo abre.
    /// </para>
    /// <para>
    /// <b>Linha B</b> não tem painel nenhum: três comportas espalhadas pelo canal, operadas na
    /// ordem em que ele aceita ser aberto. A ordem É a caminhada — uns 110 m de canal.
    /// </para>
    /// <para>
    /// As comportas e o poço nascem sob <c>Puzzles (Setup)</c>, então sobrevivem a um
    /// <b>Build Map</b>. Os componentes na <c>Mesa do Escriba</c> e no <c>Shaduf</c>, não: esses
    /// objetos são gerados, e um rebuild do mapa apaga tudo que foi pendurado neles.
    /// </para>
    /// </summary>
    internal static class MesopotamiaLinePuzzleSetup
    {
        private const string PuzzleFolder = "Assets/_Atlas/Environment/Mesopotamia/Puzzles";

        /// <summary>O poço fica no mercado; a mesa do Escriba, a leste. Uns 65 m entre os dois.</summary>
        private static readonly Vector2 WellSpot = new Vector2(-6f, 34f);

        /// <summary>A olaria, a oeste do mercado: onde a forma de tijolo fica.</summary>
        private static readonly Vector2 BrickYard = new Vector2(-44f, 6f);

        /// <summary>
        /// O Mercador, no mercado e longe o bastante do poco para os dois nao disputarem o E.
        /// O mapa gerado o punha num vao entre as barracas sorteado pelo rng do build; aqui a
        /// posicao e fixa, porque um menu de setup nao tem esse sorteio.
        /// </summary>
        private static readonly Vector2 MerchantSpot = new Vector2(-13f, 28f);

        /// <summary>O centro do mercado, para o Mercador ficar olhando para dentro dele.</summary>
        private static readonly Vector2 MarketCenter = new Vector2(-10f, 32f);

        [MenuItem("Atlas/Mesopotamia/Setup Line Puzzles")]
        public static void SetupBoth()
        {
            if (!InMesopotamia()) return;
            int done = SetupLineAParts() + SetupLineBParts();
            Save($"linhas A e B: {done} peças criadas ou atualizadas.");
        }

        [MenuItem("Atlas/Mesopotamia/Setup Line A Puzzle")]
        public static void SetupLineA()
        {
            if (!InMesopotamia()) return;
            Save($"linha A: {SetupLineAParts()} peças criadas ou atualizadas.");
        }

        [MenuItem("Atlas/Mesopotamia/Setup Line B Puzzle")]
        public static void SetupLineB()
        {
            if (!InMesopotamia()) return;
            Save($"linha B: {SetupLineBParts()} peças criadas ou atualizadas.");
        }

        // ---------------------------------------------------------------- Linha A

        private static int SetupLineAParts()
        {
            int done = 0;
            var receipt = ReceiptDefinition();

            // O poço: não existe na cena, então nasce aqui. A malha é emprestada do braseiro —
            // um anel de tijolo visto de cima é a mesma silhueta; trocar por uma própria depois
            // é só substituir o asset no mesmo caminho.
            var well = MesopotamiaProps.Child("Poço do Mercado");
            float groundY = MesopotamiaProps.GroundAt(WellSpot, -1.0147f);
            well.transform.position = new Vector3(WellSpot.x, groundY, WellSpot.y);
            MesopotamiaProps.Dress(well, "Brazier", "Mud Brick");
            MesopotamiaProps.Attach(well, "Market Well", "Aperte E / X para encher o jarro",
                new Vector3(0f, 0.9f, 0f), new Vector3(1.6f, 1.8f, 1.6f));
            done++;

            // A mesa: o puzzle do recibo mora nela.
            var desk = Find("Mesa do Escriba");
            if (desk == null)
            {
                Debug.LogWarning("[Puzzle] 'Mesa do Escriba' não está na cena; o recibo não foi ligado.");
            }
            else
            {
                MesopotamiaProps.Attach(desk.gameObject, "Scribe Desk",
                    "Aperte E / X para usar a mesa", new Vector3(0f, 0.6f, 0f),
                    new Vector3(2.2f, 1.4f, 1.8f));

                if (!desk.TryGetComponent(out ScribeReceiptPuzzle puzzle))
                    puzzle = desk.gameObject.AddComponent<ScribeReceiptPuzzle>();
                puzzle.definition = receipt;
                puzzle.solvesNode = "line_a.puzzle";
                puzzle.requiresNode = "line_a.investigate";
                puzzle.requiresItem = "item.stylus";
                puzzle.missingToolLine = "A argila está dura. Sem água, nenhum sinal pega.";
                // O nó line_a.puzzle já grava recibo_refeito e devolve o estilete; duplicar aqui
                // escreveria a mesma coisa duas vezes.
                puzzle.setsFlags = new string[0];
                puzzle.removesItems = new string[0];
                EditorUtility.SetDirty(puzzle);
                done++;
            }

            // O jarro derrama se o jogador correr, pelo mesmo motivo da brasa: 70 s andando dá
            // para ir e voltar; correndo, a água bate nas bordas e vai embora.
            if (Session(out var clock) &&
                MesopotamiaProps.Burn(clock, "item.water_jar", 70f, 3f, "jarro_derramou")) done++;

            return done;
        }

        // ---------------------------------------------------------------- Linha B

        private static int SetupLineBParts()
        {
            int done = 0;
            var sluices = SluiceDefinitionAsset();

            var shaduf = Find("Shaduf");
            if (shaduf == null)
            {
                Debug.LogWarning("[Puzzle] 'Shaduf' não está na cena; a linha B não foi ligada.");
                return done;
            }

            MesopotamiaProps.Attach(shaduf.gameObject, "Shaduf",
                "Aperte E / X para usar o shaduf", new Vector3(0f, 1.4f, 0f),
                new Vector3(2f, 3f, 2f));

            if (!shaduf.TryGetComponent(out ShadufWaterPuzzle water))
                water = shaduf.gameObject.AddComponent<ShadufWaterPuzzle>();
            water.definition = sluices;
            water.solvesNode = "line_b.puzzle";
            water.requiresNode = "line_b.investigate";
            water.requiresItem = "item.shaduf_bucket";
            water.missingToolLine = "O gancho do shaduf está vazio. Sem balde, não se tira água.";
            water.setsFlags = new string[0];   // o nó line_b.puzzle já grava agua_correndo
            water.removesItems = new string[0];
            EditorUtility.SetDirty(water);
            done++;

            // Três comportas ao longo do canal. Os deslocamentos saem do Shaduf porque o canal não
            // expõe uma spline: ~40 m entre cada uma, o que faz da ordem uma caminhada de verdade.
            // Confira os gizmos na Scene view — as posições foram derivadas, não vistas.
            Vector3 origin = shaduf.position;
            done += Sluice("Comporta da Cabeceira", "sluice.head", "Head Sluice",
                origin + new Vector3(0f, 0f, 40f), origin.y, water);
            done += Sluice("Comporta dos Campos", "sluice.field", "Sluice",
                origin + new Vector3(0f, 0f, -22f), origin.y, water);
            done += Sluice("Comporta da Aldeia", "sluice.village", "Sluice",
                origin + new Vector3(-34f, 0f, -34f), origin.y, water);

            return done;
        }

        private static int Sluice(string name, string gateId, string dialogueFile,
            Vector3 spot, float fallbackY, ShadufWaterPuzzle puzzle)
        {
            var gate = MesopotamiaProps.Child(name);
            float groundY = MesopotamiaProps.GroundAt(new Vector2(spot.x, spot.z), fallbackY);
            gate.transform.position = new Vector3(spot.x, groundY, spot.z);

            // A prancha é um cubo da Unity, esticado: um low poly honesto para uma tábua encaixada
            // na parede de barro, e é ela que gira para mostrar o estado da comporta.
            var plank = gate.transform.Find("Prancha");
            var plankGo = plank != null ? plank.gameObject : new GameObject("Prancha");
            plankGo.transform.SetParent(gate.transform, false);
            plankGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            plankGo.transform.localScale = new Vector3(2.4f, 1.6f, 0.22f);
            if (!plankGo.TryGetComponent(out MeshFilter filter)) filter = plankGo.AddComponent<MeshFilter>();
            if (!plankGo.TryGetComponent(out MeshRenderer renderer)) renderer = plankGo.AddComponent<MeshRenderer>();
            filter.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                $"{MesopotamiaProps.MaterialFolder}/Props.mat");

            MesopotamiaProps.Attach(gate, dialogueFile, "Aperte E / X para mexer na comporta",
                new Vector3(0f, 0.9f, 0f), new Vector3(2.8f, 1.8f, 1.6f));

            if (!gate.TryGetComponent(out SluiceGate sluice)) sluice = gate.AddComponent<SluiceGate>();
            sluice.puzzle = puzzle;
            sluice.gateId = gateId;
            sluice.puzzleId = "line_b";
            sluice.plank = plankGo.transform;
            // Tomba para trás, para fora do canal: é como uma prancha encaixada sai do lugar.
            sluice.openEuler = new Vector3(-78f, 0f, 0f);
            EditorUtility.SetDirty(sluice);
            return 1;
        }

        // ---------------------------------------------------------------- Side quests

        /// <summary>
        /// As side quests que dá para ligar sem rebuild: a fala do Aprendiz, que já está na cena
        /// mas nasceu sem <c>NpcDialogue</c>, e a forma de tijolo da olaria.
        /// <para>
        /// A troca do Mercador NÃO entra aqui: o <c>Mercador</c> é criado pelo <b>Build Map</b>
        /// (`MesopotamiaMapBuilder.Places.cs`) e a cena atual foi construída antes disso, então
        /// `side.merchant` só fica alcançável depois de um rebuild.
        /// </para>
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Setup Side Quests")]
        public static void SetupSideQuests()
        {
            if (!InMesopotamia()) return;
            int done = 0;

            // O Aprendiz: pessoa, então NpcDialogue (que vira o corpo), não PropInteractable.
            var apprentice = Find("Aprendiz de Escriba");
            if (apprentice == null)
            {
                Debug.LogWarning("[Puzzle] 'Aprendiz de Escriba' não está na cena.");
            }
            else
            {
                if (!apprentice.TryGetComponent(out NpcDialogue talk))
                    talk = apprentice.gameObject.AddComponent<NpcDialogue>();
                talk.dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>(
                    $"{MesopotamiaProps.DialogueFolder}/Scribe Apprentice.asset");
                if (talk.dialogue == null)
                    Debug.LogWarning("[Puzzle] 'Scribe Apprentice.asset' não existe. " +
                                     "Rode Atlas > Mesopotamia > Update NPC Dialogues primeiro.");
                if (!apprentice.TryGetComponent(out QuestNpcTrigger trigger))
                    trigger = apprentice.gameObject.AddComponent<QuestNpcTrigger>();
                trigger.reachesNodes = new string[0];
                EditorUtility.SetDirty(apprentice.gameObject);
                done++;
            }

            // A forma de tijolo, na olaria.
            var mould = MesopotamiaProps.Child("Forma de Tijolo");
            float groundY = MesopotamiaProps.GroundAt(BrickYard, -1.0147f);
            mould.transform.position = new Vector3(BrickYard.x, groundY, BrickYard.y);
            MesopotamiaProps.Dress(mould, "Jar 0", "Props");
            MesopotamiaProps.Attach(mould, "Brick Mould", "Aperte E / X para moldar um tijolo",
                new Vector3(0f, 0.5f, 0f), new Vector3(1.4f, 1.2f, 1.4f));
            done++;

            // O Mercador: a cena foi construída antes de ele entrar no builder, então ele
            // simplesmente não existe aqui. E um Build Map NÃO resolve: o builder monta tudo
            // dentro de "Mesopotamia (Gerado)" e deixa intacto o que já estava na cena, cuja
            // raiz se chama "Mesopotamia" — o resultado é um mapa inteiro duplicado ao lado do
            // antigo, não um rebuild. Então ele nasce aqui, ao lado dos NPCs que já existem.
            var merchant = Find("Mercador");
            if (merchant == null)
            {
                var group = NpcGroup();
                if (group == null)
                {
                    Debug.LogWarning("[Puzzle] não achei o grupo de NPCs na cena; " +
                                     "o Mercador não foi criado.");
                }
                else
                {
                    float y = MesopotamiaProps.GroundAt(MerchantSpot, -1.0147f);
                    var look = MarketCenter - MerchantSpot;
                    var built = MesopotamiaMapBuilder.BuildStandaloneNpc(group, "Mercador",
                        new Vector3(MerchantSpot.x, y, MerchantSpot.y),
                        Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg,
                        "Robe Madder", new Color(0.6f, 0.25f, 0.18f), "Merchant");
                    merchant = built == null ? null : built.transform;
                }
            }

            if (merchant != null)
            {
                // O Npc() do builder só põe NpcDialogue. Sem o trigger, as escolhas dos nós 4
                // e 5 do Merchant.asset alcançam side.merchant no vazio e o selo nunca sai.
                if (!merchant.TryGetComponent(out QuestNpcTrigger trade))
                    trade = merchant.gameObject.AddComponent<QuestNpcTrigger>();
                trade.reachesNodes = new string[0];
                EditorUtility.SetDirty(merchant.gameObject);
                done++;
            }

            Save($"side quests: {done} peças criadas ou atualizadas.");
        }

        // ---------------------------------------------------------------- Assets de conteúdo

        private static PuzzleDefinition ReceiptDefinition()
        {
            var def = LoadOrCreate("Receipt Puzzle");
            def.puzzleId = "line_a";
            def.kind = PuzzleKind.Receipt;
            def.prompt = "O recibo das três entregas de cevada. Escreva o total na argila: " +
                         "o prego de pé vale um, a cunha deitada vale dez.";
            def.solvedLine = "O Escriba corre o dedo pelos sinais e aprova. " +
                             "O recibo volta a valer o que está escrito nele.";
            // 23 + 14 + 24 = 61, que é o menor total que obriga a passar para a coluna dos
            // sessenta — e a base 60 é justamente o que esta linha tem para ensinar.
            def.lines = new[]
            {
                new ReceiptLine { label = "manhã", quantity = 23 },
                new ReceiptLine { label = "tarde", quantity = 14 },
                new ReceiptLine { label = "do canal", quantity = 24 }
            };
            def.maxColumns = 2;
            def.columnNames = new[] { "sessenta", "unidades" };
            Validate(def);
            return def;
        }

        private static PuzzleDefinition SluiceDefinitionAsset()
        {
            var def = LoadOrCreate("Sluice Puzzle");
            def.puzzleId = "line_b";
            def.kind = PuzzleKind.Sluices;
            def.prompt = "A água do canal, de volta aos campos.";
            def.solvedLine = "A água desce o sulco, encontra a terra seca e some nela. " +
                             "Depois volta a aparecer, mais adiante.";
            def.gates = new[]
            {
                new SluiceDefinition { id = "sluice.head", displayName = "Comporta da Cabeceira",
                    openWhenSolved = true, order = 1 },
                new SluiceDefinition { id = "sluice.field", displayName = "Comporta dos Campos",
                    openWhenSolved = true, order = 3 },
                // Fora da solução de propósito: ela existe para a decisão do Agricultor ter
                // sobre o que ser. Mexer nela nunca conta erro e nunca trava o canal.
                new SluiceDefinition { id = "sluice.village", displayName = "Comporta da Aldeia",
                    openWhenSolved = false, order = 0 }
            };
            def.shadufOrder = 2;
            Validate(def);
            return def;
        }

        private static PuzzleDefinition LoadOrCreate(string name)
        {
            Directory.CreateDirectory(PuzzleFolder);
            string path = $"{PuzzleFolder}/{name}.asset";
            var def = AssetDatabase.LoadAssetAtPath<PuzzleDefinition>(path);
            if (def != null) return def;
            def = ScriptableObject.CreateInstance<PuzzleDefinition>();
            AssetDatabase.CreateAsset(def, path);
            return def;
        }

        private static void Validate(PuzzleDefinition def)
        {
            if (!def.IsValid(out string error))
                Debug.LogError($"[Puzzle] '{def.name}' não é jogável: {error}", def);
            EditorUtility.SetDirty(def);
        }

        // ---------------------------------------------------------------- Comuns

        private static bool InMesopotamia()
        {
            if (EditorSceneManager.GetActiveScene().name.Contains("Mesopotamia")) return true;
            Debug.LogWarning("[Puzzle] abra Mesopotamia.unity antes de rodar isto.");
            return false;
        }

        private static Transform Find(string name) =>
            GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == name);

        /// <summary>
        /// O grupo onde os NPCs desta cena moram. Procura pelo pai de um NPC que ja existe
        /// em vez de pelo nome "NPCs", porque o nome da raiz do mapa varia entre cenas
        /// construidas em epocas diferentes e so os proprios NPCs dizem onde e.
        /// </summary>
        private static Transform NpcGroup()
        {
            foreach (var name in new[] { "Escriba", "Agricultor", "Guarda do Portão", "Barqueiro" })
            {
                var npc = Find(name);
                if (npc != null && npc.parent != null) return npc.parent;
            }
            return Find("NPCs");
        }

        private static bool Session(out CarriedItemClock clock)
        {
            clock = null;
            var session = GameObject.Find(MesopotamiaProps.SessionObject);
            if (session == null)
            {
                Debug.LogWarning($"[Puzzle] '{MesopotamiaProps.SessionObject}' não existe. " +
                                 "Rode Atlas > Pause Menu > Add To Current Scene.");
                return false;
            }
            if (!session.TryGetComponent(out clock)) clock = session.AddComponent<CarriedItemClock>();
            if (!session.TryGetComponent(out QuestChoiceGate _)) session.AddComponent<QuestChoiceGate>();
            return true;
        }

        private static void Save(string message)
        {
            AssetDatabase.SaveAssets();
            // Grava a cena de verdade, não só marca como suja: estes menus são rodados pela CLI,
            // onde não existe ninguém para apertar Ctrl+S, e aí o wiring se perderia no reload.
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[Puzzle] {message} As comportas e o poço vivem sob " +
                      $"'{MesopotamiaProps.PuzzleRoot}' e sobrevivem a um Build Map; " +
                      "os componentes da Mesa do Escriba e do Shaduf, não — depois de um rebuild, " +
                      "rode este menu de novo.");
        }
    }
}
