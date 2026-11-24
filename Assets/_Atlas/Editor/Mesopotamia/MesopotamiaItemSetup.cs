using System;
using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Escreve os itens de missão no LevelDefinition da Mesopotâmia e liga seus ícones.
    /// Idempotente: roda quantas vezes quiser, preserva os três fragmentos e não duplica nada.
    /// <para>
    /// Um item existe enquanto a missão dele dura: o nó de contato concede, o nó de conclusão
    /// devolve. O jogador carrega um por vez, e <see cref="QuestState.GrantItem"/> recusa o segundo.
    /// </para>
    /// </summary>
    internal static class MesopotamiaItemSetup
    {
        private const string LevelPath = "Assets/_Atlas/Levels/Mesopotamia.asset";

        /// <summary>
        /// Tudo que o nível declara, na ordem em que a aba Itens mostra: as três memórias, o
        /// material de missão e o que fica guardado para o duelo. Texto do jogador em pt-BR.
        /// </summary>
        private static readonly KeyItem[] Items =
        {
            // --- Memórias: o que cada linha deixa, e o que o duelo gasta como "Lembrar".
            // Os ids continuam fragment_*: o MesopotamiaBattle.asset aponta para eles.
            new KeyItem { id = "fragment_a", displayName = "Memória da escrita", kind = ItemKind.Objective,
                description = "O que o Escriba te mostrou sobre a argila, os números e para que " +
                              "serviu escrever antes de servir para qualquer outra coisa." },
            new KeyItem { id = "fragment_b", displayName = "Memória da cevada", kind = ItemKind.Objective,
                description = "A água correndo nos canais, e a cevada que vira pão e cerveja " +
                              "para a cidade inteira." },
            new KeyItem { id = "fragment_c", displayName = "Memória do céu", kind = ItemKind.Objective,
                description = "O fogo reaceso no alto do Templo Branco, e o que se conta sobre " +
                              "os deuses que a cidade olha de baixo." },

            new KeyItem { id = "item.water_jar", displayName = "Jarro d'água", kind = ItemKind.Mission,
                description = "Um jarro de barro cheio até a boca. Pesado, e a água balança a cada passo." },
            new KeyItem { id = "item.stylus", displayName = "Estilete de junco", kind = ItemKind.Mission,
                description = "Uma vara de junco cortada em bico triangular. Pressionada na argila mole, " +
                              "deixa marcas em forma de cunha." },
            new KeyItem { id = "item.shaduf_bucket", displayName = "Balde do shaduf", kind = ItemKind.Mission,
                description = "Cesto fundo de junco trançado, vedado por dentro com betume. Pendurado " +
                              "na ponta do braço do shaduf, tira água do canal." },
            new KeyItem { id = "item.eanna_ember", displayName = "Brasa do Eanna", kind = ItemKind.Mission,
                description = "Pote de boca larga com brasas acesas. O carvão vive enquanto o ar não " +
                              "o apaga: corra, e ele morre antes de você chegar." },

            // --- Consumíveis: ficam guardados e são gastos no duelo. Os ids são os que o
            // MesopotamiaBattle.asset já espera em items[] — cura, escudo e reforço.
            new KeyItem { id = "item.dates", displayName = "Tâmaras", kind = ItemKind.Consumable,
                description = "Um punhado de tâmaras secas. Comida de todo dia em Uruk, e o que " +
                              "se leva no bolso quando o caminho é longo." },
            new KeyItem { id = "item.brick", displayName = "Tijolo de barro", kind = ItemKind.Consumable,
                description = "Um tijolo seco ao sol, igual aos milhares que levantaram a muralha. " +
                              "Pesado, e bom de ter entre você e um golpe." },
            new KeyItem { id = "item.cylinder_seal", displayName = "Selo cilíndrico", kind = ItemKind.Consumable,
                description = "Um cilindro de pedra gravado. Rolado na argila mole, deixa a marca " +
                              "de quem assinou." }
        };

        /// <summary>
        /// O que cada linha deixa guardado para o duelo, além da memória. A escolha é temática:
        /// o selo é escrita, as tâmaras são lavoura, o tijolo é a muralha que o templo olha.
        /// </summary>
        private static readonly (string node, string item)[] Spoils =
        {
            ("side.merchant", "item.cylinder_seal"),
            ("side.residents", "item.dates"),
            ("side.brickworks", "item.brick")
        };

        /// <summary>
        /// De onde os consumíveis saíram. Ficavam nas conclusões de linha, o que dava ao jogador o
        /// duelo inteiro equipado sem sair do caminho principal; agora quem explora é que entra
        /// mais forte, que era a intenção do design.
        /// </summary>
        private static readonly (string node, string item)[] UnSpoils =
        {
            ("line_a.complete", "item.cylinder_seal"),
            ("line_b.complete", "item.dates"),
            ("line_c.complete", "item.brick")
        };

        /// <summary>
        /// O nível falava em "fragmentos" de uma tábua a montar. O que o duelo gasta são memórias,
        /// então o texto que o jogador e o Navin leem passa a dizer isso.
        /// </summary>
        private static readonly (string node, string title, string context)[] Retitled =
        {
            ("line_a.complete", "Memória da escrita",
                "O jogador guardou a memória da escrita. Aprendeu que escrever começou para " +
                "registrar contas, e que os números antigos usavam base 60, que ainda aparece " +
                "nos 60 minutos de uma hora."),
            ("line_b.complete", "Memória da cevada",
                "O jogador guardou a memória da cevada. Aprendeu como os canais levam a água do " +
                "rio aos campos, e que a cevada vira pão e cerveja."),
            ("line_c.complete", "Memória do céu",
                "O jogador guardou a memória do céu. Reacendeu o fogo do Templo Branco e aprendeu " +
                "que os mitos podem ter mais de uma versão.")
        };

        /// <summary>
        /// Itens do checkpoint anterior que não cabem mais no modelo. Troféu permanente contradiz
        /// "o item some quando a missão acaba"; a decisão continua guardada nas flags.
        /// </summary>
        private static readonly string[] Retired =
        {
            "item.clay_tokens", "item.false_tablet", "item.scimitar",
            "item.reed_mat", "item.star_sign", "item.inanna_bundle"
        };

        /// <summary>
        /// Material entregue pelo nó de INVESTIGAÇÃO, nunca pelo contato.
        /// <para>
        /// Uma ferramenta que aparece quando você diz "olá" deixa a linha sem nada dentro: o NPC
        /// enuncia a falta, e o objeto que resolve está em outro lugar. O jarro d'água vem do poço
        /// do mercado, a ~65 m da mesa do Escriba; o balde do shaduf está esquecido na comporta da
        /// cabeceira, canal acima. A linha C nunca esteve aqui pelo mesmo motivo, e agora as três
        /// seguem a mesma regra: a brasa vem do braseiro do Eanna.
        /// </para>
        /// <para>
        /// O estilete não está aqui: ele nasce na própria mesa, quando o jarro é despejado na
        /// argila. A troca acontece na escolha do prop, então a mão continua com um item só.
        /// </para>
        /// </summary>
        private static readonly (string node, string item)[] Tools =
        {
            ("line_a.investigate", "item.water_jar"),
            ("line_b.investigate", "item.shaduf_bucket")
        };

        /// <summary>
        /// Fim do puzzle: o material volta. A devolução fica no nó do PUZZLE, não no da conclusão,
        /// porque é resolver que encerra o uso da ferramenta — e porque a decisão vem depois, e um
        /// jogador não deve atravessar a decisão com o estilete ainda na mão.
        /// <para>
        /// A brasa não está aqui: <c>line_c.lit</c> já a remove. Listá-la de novo removia duas vezes.
        /// </para>
        /// </summary>
        private static readonly (string node, string item)[] Revokes =
        {
            ("line_a.puzzle", "item.stylus"),
            ("line_b.puzzle", "item.shaduf_bucket")
        };

        /// <summary>
        /// Os nós cujo <c>triggerPoiId</c> precisa sair: fechar uma linha andando em cima de um POI
        /// pula a decisão. Os três POIs de quest continuam existindo como narração do Navin.
        /// </summary>
        private static readonly string[] QuestPoiNodes =
        {
            "line_a.complete", "line_b.complete", "line_c.complete"
        };

        /// <summary>
        /// A cadeia de cada linha, exatamente como fica: contato → investigação → puzzle → decisão
        /// → conclusão. Substitui <c>requiredNodes</c> em vez de acrescentar, porque o que estava
        /// gravado ligava a conclusão direto no contato.
        /// <para>
        /// A linha C mantém o id <c>line_c.lit</c> no lugar de <c>line_c.puzzle</c>: renomear
        /// orfanaria o <c>reachesNodes</c> do Altar de Anu, que já está salvo em asset.
        /// </para>
        /// </summary>
        private static readonly (string node, string[] requires)[] Chain =
        {
            ("line_a.investigate", new[] { "line_a.contact" }),
            ("line_a.puzzle", new[] { "line_a.investigate" }),
            ("line_a.decision", new[] { "line_a.puzzle" }),
            ("line_a.complete", new[] { "line_a.decision" }),

            ("line_b.investigate", new[] { "line_b.contact" }),
            ("line_b.puzzle", new[] { "line_b.investigate" }),
            ("line_b.decision", new[] { "line_b.puzzle" }),
            ("line_b.complete", new[] { "line_b.decision" }),

            ("line_c.lit", new[] { "line_c.contact" }),
            ("line_c.decision", new[] { "line_c.lit" }),
            ("line_c.complete", new[] { "line_c.decision" })
        };

        /// <summary>
        /// O que cada sub-quest mostra no rastreador. Estava listando dois nós por linha, então o
        /// rastreador escondia as etapas — inclusive a da brasa, a única que já existia de verdade.
        /// </summary>
        /// <summary>
        /// O que a conclusão de cada linha pede, agora que o puzzle tem nó próprio. Estava dizendo
        /// "Resolva o enigma do recibo" e "Faça a água voltar" — tarefas que já aconteceram.
        /// </summary>
        private static readonly (string node, string text)[] CompleteObjectives =
        {
            ("line_a.complete", "Volte ao Escriba e ouça o que ficou gravado."),
            ("line_b.complete", "Volte ao Agricultor e veja a água chegar aos campos."),
            ("line_c.complete", "Volte ao Sacerdote de Anu, com o templo aceso atrás de você.")
        };

        private static readonly (string subQuest, string[] nodes)[] SubQuests =
        {
            ("line_a", new[] { "line_a.contact", "line_a.investigate", "line_a.puzzle",
                               "line_a.decision", "line_a.complete" }),
            ("line_b", new[] { "line_b.contact", "line_b.investigate", "line_b.puzzle",
                               "line_b.decision", "line_b.complete" }),
            ("line_c", new[] { "line_c.contact", "line_c.lit", "line_c.decision", "line_c.complete" })
        };

        /// <summary>
        /// Nós que este checkpoint acrescenta. <c>line_c.lit</c> é o que o altar alcança ao receber
        /// a brasa, e é o que a decisão do Sacerdote passa a exigir — sem ele, dava para decidir
        /// sobre um templo que continua apagado.
        /// </summary>
        private static readonly QuestNodeDefinition[] NewNodes =
        {
            new QuestNodeDefinition
            {
                id = "line_c.lit",
                title = "O fogo de Anu",
                lineId = "line_c",
                requiredNodes = new[] { "line_c.contact" },
                removesItems = new[] { "item.eanna_ember" },
                unlockedContext = "O jogador trouxe brasas do Eanna e reacendeu o fogo do Templo Branco.",
                objectiveText = "Leve brasas vivas do Eanna até o Templo Branco — e não corra, ou elas apagam.",
                hintVague = "O único fogo que restou na cidade queima no pátio do Eanna.",
                hintDirect = "Desça o terraço, encha o pote no braseiro do Eanna e volte andando."
            },

            // --- Linha A: a água, o recibo, a ordem do rei.
            new QuestNodeDefinition
            {
                id = "line_a.investigate",
                title = "Água para a argila",
                lineId = "line_a",
                requiredNodes = new[] { "line_a.contact" },
                grantsItems = new[] { "item.water_jar" },
                unlockedContext = "O jogador soube que argila seca não aceita sinal nenhum, e foi " +
                                  "buscar água no poço do mercado.",
                objectiveText = "A argila do Escriba secou. Encha um jarro no poço do mercado.",
                hintVague = "Sem água, nenhuma tábua se escreve.",
                hintDirect = "O poço fica no mercado, a oeste da Casa das Tábuas. Volte andando: " +
                             "jarro cheio não gosta de corrida."
            },
            new QuestNodeDefinition
            {
                id = "line_a.puzzle",
                title = "O recibo de cevada",
                lineId = "line_a",
                requiredNodes = new[] { "line_a.investigate" },
                setsFlags = new[] { "recibo_refeito" },
                removesItems = new[] { "item.stylus" },
                unlockedContext = "O jogador refez o recibo de cevada com os números antigos. " +
                                  "Aprendeu que a escrita nasceu em Uruk para registrar contas, e " +
                                  "que aquela base 60 sobrevive nos 60 minutos de uma hora e nos " +
                                  "360 graus de uma volta.",
                objectiveText = "Refaça o recibo na mesa do Escriba: o prego vale um, a cunha " +
                                "deitada vale dez, e a coluna seguinte vale sessenta.",
                hintVague = "O Escriba dita três entregas. O que vai na argila é a soma.",
                hintDirect = "Some as três entregas. Passando de cinquenta e nove, um sinal sobe " +
                             "para a coluna da esquerda — seis cunhas deitadas não cabem numa coluna."
            },
            new QuestNodeDefinition
            {
                id = "line_a.decision",
                title = "A ordem do rei",
                lineId = "line_a",
                requiredNodes = new[] { "line_a.puzzle" },
                unlockedContext = "O jogador decidiu o que o Escriba grava na tábua que o rei encomendou.",
                objectiveText = "O Escriba pergunta o que gravar na tábua do rei. Decida.",
                hintVague = "O ofício dele é registrar o que aconteceu. A encomenda é outra coisa.",
                hintDirect = "Volte à mesa do Escriba e responda."
            },

            // --- Linha B: o balde, a água, a aldeia.
            new QuestNodeDefinition
            {
                id = "line_b.investigate",
                title = "O balde do shaduf",
                lineId = "line_b",
                requiredNodes = new[] { "line_b.contact" },
                grantsItems = new[] { "item.shaduf_bucket" },
                unlockedContext = "O jogador foi buscar o balde do shaduf, esquecido na comporta " +
                                  "da cabeceira, canal acima.",
                objectiveText = "O balde do shaduf ficou na comporta da cabeceira, canal acima.",
                hintVague = "Sem balde, o shaduf sobe vazio.",
                hintDirect = "Siga o canal de irrigação para cima, até a primeira comporta."
            },
            new QuestNodeDefinition
            {
                id = "line_b.puzzle",
                title = "A água de volta",
                lineId = "line_b",
                requiredNodes = new[] { "line_b.investigate" },
                setsFlags = new[] { "agua_correndo" },
                removesItems = new[] { "item.shaduf_bucket" },
                unlockedContext = "O jogador fez a água voltar aos campos de cevada, abrindo o " +
                                  "canal na ordem em que ele aceita ser aberto. Aprendeu como a " +
                                  "irrigação sustenta a cidade.",
                objectiveText = "Abra o canal na ordem certa: a cabeceira, depois o shaduf, " +
                                "depois os campos.",
                hintVague = "Cada comporta só se mexe quando já existe água do lado dela.",
                hintDirect = "Comece pela comporta da cabeceira. Sem ela, o shaduf não tem o que levantar."
            },
            new QuestNodeDefinition
            {
                id = "line_b.decision",
                title = "A aldeia rio abaixo",
                lineId = "line_b",
                requiredNodes = new[] { "line_b.puzzle" },
                unlockedContext = "O jogador decidiu para onde o Agricultor manda a água agora que " +
                                  "ela corre.",
                objectiveText = "O Agricultor pergunta para onde mandar a água. Decida.",
                hintVague = "A aldeia de junco, rio abaixo, está seca faz dias.",
                hintDirect = "Volte ao Agricultor, perto do shaduf, e responda."
            },

            // --- O portão e o que ensina a resposta dele.
            new QuestNodeDefinition
            {
                id = "access_quest",
                title = "O barqueiro e a quffa",
                lineId = "main",
                requiredNodes = new[] { "start" },
                unlockedContext = "O jogador ajudou o Barqueiro a firmar uma quffa e aprendeu dele " +
                                  "do que a cidade é feita: barro com palha, seco ao sol, porque " +
                                  "aqui não há pedra. O Barqueiro também lembra de ter levado um " +
                                  "rei triste até o fim do mundo e de volta.",
                objectiveText = "O Guarda do Portão quer saber de que Uruk é feita. Pergunte ao " +
                                "barqueiro, no porto.",
                hintVague = "Quem carrega tijolo o dia inteiro sabe do que ele é feito.",
                hintDirect = "O porto fica a sudeste da plataforma onde você acordou. " +
                             "Procure o barqueiro nos cais."
            },
            new QuestNodeDefinition
            {
                id = "explore.brickworks",
                title = "A olaria",
                lineId = "main",
                requiredNodes = new[] { "start" },
                triggerPoiId = "mesopotamia_brickworks",
                unlockedContext = "O jogador viu a olaria: fileiras de tijolo de barro secando ao " +
                                  "sol, o material de que a cidade inteira é feita.",
                objectiveText = "",
                hintVague = "A olaria fica a oeste do mercado.",
                hintDirect = "Siga para oeste a partir do mercado e procure os tijolos no chão, " +
                             "em fileiras, secando."
            },

            // --- Side quests: é daqui que os consumíveis do duelo nascem agora.
            new QuestNodeDefinition
            {
                id = "side.apprentice",
                title = "A lição da casa das tábuas",
                lineId = "side",
                requiredNodes = new[] { "hub" },
                unlockedContext = "O Aprendiz de Escriba explicou ao jogador por que se conta de " +
                                  "sessenta em sessenta: sessenta se reparte em 2, 3, 4, 5 e 6, e " +
                                  "quem divide cevada e terra o dia inteiro prefere isso a dez.",
                objectiveText = "",
                hintVague = "O aprendiz copia listas na Casa das Tábuas, ao lado do Escriba.",
                hintDirect = "Ele está sentado junto à mesa, a leste do mercado."
            },
            new QuestNodeDefinition
            {
                id = "side.brickworks",
                title = "Um tijolo seu",
                lineId = "side",
                requiredNodes = new[] { "hub" },
                unlockedContext = "O jogador moldou um tijolo na olaria e levou um consigo. " +
                                  "Entendeu de que a cidade é feita pelas próprias mãos.",
                objectiveText = "",
                hintVague = "Na olaria há uma forma largada no chão.",
                hintDirect = "A olaria fica a oeste do mercado. Procure a forma de madeira " +
                             "ao lado do barro amassado."
            },
            new QuestNodeDefinition
            {
                id = "side.residents",
                title = "Os bairros de tijolo",
                lineId = "side",
                requiredNodes = new[] { "hub" },
                triggerPoiId = "mesopotamia_houses",
                unlockedContext = "O jogador andou pelos bairros de tijolo de barro e viu o dia a " +
                                  "dia de Uruk: casas encostadas, terraços, tâmaras secando.",
                objectiveText = "",
                hintVague = "Os bairros ficam ao norte do mercado.",
                hintDirect = "Siga para o norte a partir do mercado e ande entre as casas."
            },
            new QuestNodeDefinition
            {
                id = "side.merchant",
                title = "Uma história pelo selo",
                lineId = "side",
                requiredNodes = new[] { "hub" },
                unlockedContext = "O jogador contou ao Mercador uma coisa que viu em Uruk e ganhou " +
                                  "um selo cilíndrico. O Mercador troca notícia por mercadoria: é " +
                                  "assim que lápis-lazúli, cobre e madeira chegam a uma terra que " +
                                  "não tem nenhum dos três.",
                objectiveText = "",
                hintVague = "O Mercador está no mercado e quer saber o que você viu.",
                hintDirect = "Fale com o Mercador, no mercado, depois de visitar algum lugar da cidade."
            },

            // --- Linha C: a decisão que faltava entre acender e fechar.
            new QuestNodeDefinition
            {
                id = "line_c.decision",
                title = "As duas versões",
                lineId = "line_c",
                requiredNodes = new[] { "line_c.lit" },
                unlockedContext = "O jogador decidiu se aceita a versão do Sacerdote de Anu ou se " +
                                  "ouve também a Sacerdotisa de Inanna.",
                objectiveText = "O Sacerdote de Anu pede que você aceite a versão dele. Decida.",
                hintVague = "Um mito tem mais de uma versão, e há um santuário logo abaixo.",
                hintDirect = "Volte ao Sacerdote, no terraço do Templo Branco, e responda."
            }
        };

        [MenuItem("Atlas/Mesopotamia/Setup Items")]
        public static void SetupItems()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null)
            {
                Debug.LogError($"[Itens] {LevelPath} não encontrado.");
                return;
            }

            MesopotamiaItemIcons.GenerateAll(out var sprites);

            // 1. Itens, na ordem declarada: memórias, material de missão, consumíveis.
            //    Preserva os objetos existentes para não quebrar referências; os aposentados saem.
            var byId = level.keyItems.ToDictionary(i => i.id, i => i);
            foreach (var item in Items)
            {
                if (!byId.TryGetValue(item.id, out var existing))
                {
                    existing = new KeyItem { id = item.id };
                    byId[item.id] = existing;
                }
                existing.displayName = item.displayName;
                existing.description = item.description;
                existing.kind = item.kind;
                if (sprites.TryGetValue(item.id, out var sprite)) existing.icon = sprite;
            }
            // Items declara os dez; qualquer outro que ainda exista no asset é aposentado.
            level.keyItems = Items.Select(i => byId[i.id]).ToArray();

            // 2. Nós novos, antes de ligar qualquer coisa neles.
            int added = 0;
            foreach (var node in NewNodes)
            {
                if (level.FindNode(node.id) != null) continue;
                var nodes = new List<QuestNodeDefinition>(level.nodes);
                // Logo depois do contato da sua linha, para a árvore continuar legível.
                int at = nodes.FindIndex(n => n.id == node.requiredNodes[0]);
                nodes.Insert(at >= 0 ? at + 1 : nodes.Count, node);
                level.nodes = nodes.ToArray();
                added++;
            }
            // 2b. A cadeia de cada linha, substituída: o que estava gravado ligava a conclusão
            //     direto no contato, então a decisão e o puzzle não tinham onde existir.
            int chained = 0;
            foreach (var (node, requires) in Chain) if (Rechain(level, node, requires)) chained++;

            // 2c. O rastreador só mostra o que a sub-quest lista.
            int listed = 0;
            foreach (var (subQuest, nodes) in SubQuests) if (SetSubQuest(level, subQuest, nodes)) listed++;

            // 3. Material na investigação, devolução no puzzle.
            int wired = 0;
            foreach (var (node, item) in Tools) if (Grant(level, node, item)) wired++;
            foreach (var (node, item) in Revokes) if (Revoke(level, node, item)) wired++;
            // A ferramenta não vem mais do contato: ela está no lugar que a tem.
            if (Ungrant(level, "line_a.contact", "item.stylus")) wired++;
            if (Ungrant(level, "line_b.contact", "item.shaduf_bucket")) wired++;
            if (Ungrant(level, "line_c.contact", "item.eanna_ember")) wired++;
            // A devolução agora é no puzzle. A entrada antiga na conclusão removia duas vezes —
            // inofensivo em runtime, mas é dado mentindo sobre onde a ferramenta volta.
            if (Unrevoke(level, "line_a.complete", "item.stylus")) wired++;
            if (Unrevoke(level, "line_b.complete", "item.shaduf_bucket")) wired++;
            if (Unrevoke(level, "line_c.complete", "item.eanna_ember")) wired++;
            // Os consumíveis do duelo nascem nas side quests, não nas linhas.
            foreach (var (node, item) in UnSpoils) if (Ungrant(level, node, item)) wired++;
            foreach (var (node, item) in Spoils) if (Grant(level, node, item)) wired++;

            // "Fragmento" era a tábua a montar; o que o duelo gasta é memória.
            int retitled = 0;
            foreach (var (id, title, context) in Retitled)
            {
                var node = level.FindNode(id);
                if (node == null || node.title == title) continue;
                node.title = title;
                node.unlockedContext = context;
                retitled++;
            }

            // O duelo deixa de ter porta: entrar cedo é permitido, e difícil.
            var battle = level.FindNode("battle");
            if (battle != null && battle.requiredNodes.Length > 0)
            {
                battle.requiredNodes = Array.Empty<string>();
                wired++;
            }
            // O portão do Eanna exigia os três fragmentos; com a arena aberta, não trava mais nada.
            var eanna = level.FindNode("eanna_gate");
            if (eanna != null && eanna.requiredNodes.Length > 1)
            {
                eanna.requiredNodes = new[] { "hub" };
                wired++;
            }

            // 4. Limpa dos nós qualquer concessão de item aposentado.
            int purged = level.nodes.Sum(n => Purge(n));

            // 5. Os POIs de quest fechavam a linha sem passar pela decisão. Viram narração pura.
            int unhooked = 0;
            foreach (var complete in QuestPoiNodes)
            {
                var node = level.FindNode(complete);
                if (node == null || string.IsNullOrEmpty(node.triggerPoiId)) continue;
                node.triggerPoiId = string.Empty;
                unhooked++;
            }

            // 5b. O portão compartilhava o POI do mercado com o hub, então andar até o mercado
            //     já "entrava na cidade" e a pergunta do Guarda não decidia nada. Agora city_gate
            //     só é alcançado respondendo a ele.
            var gate = level.FindNode("city_gate");
            if (gate != null && !string.IsNullOrEmpty(gate.triggerPoiId))
            {
                gate.triggerPoiId = string.Empty;
                gate.objectiveText = "O Guarda do Portão quer saber de que Uruk é feita, e quem " +
                                     "ergueu a muralha. Olhe a cidade e responda.";
                gate.hintVague = "O porto, a muralha, a olaria e as tamareiras contam todos a " +
                                 "mesma coisa sobre o material desta terra.";
                gate.hintDirect = "Não há pedra aqui. Se não souber, pergunte ao barqueiro no porto.";
                unhooked++;
            }

            // 6. O objectiveText das conclusões ainda prometia os puzzles que agora têm nó próprio.
            //    Deixado como estava, o rastreador pediria o recibo duas vezes.
            int retold = 0;
            foreach (var (node, text) in CompleteObjectives)
            {
                var target = level.FindNode(node);
                if (target == null || target.objectiveText == text) continue;
                target.objectiveText = text;
                retold++;
            }

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Itens] {level.keyItems.Length} itens — " +
                      $"{Items.Count(i => i.kind == ItemKind.Objective)} memórias, " +
                      $"{Items.Count(i => i.kind == ItemKind.Mission)} de missão, " +
                      $"{Items.Count(i => i.kind == ItemKind.Consumable)} consumíveis. " +
                      $"{added} nós novos, {retitled} renomeados, {retold} objetivos reescritos, " +
                      $"{chained} cadeias, {listed} sub-quests, {wired} ligações, " +
                      $"{purged} concessões aposentadas removidas, {unhooked} POIs desligados.");
        }

        private static bool Grant(LevelDefinition level, string nodeId, string itemId)
        {
            var node = Node(level, nodeId, itemId);
            if (node == null) return false;
            var grants = new List<string>(node.grantsItems ?? Array.Empty<string>());
            if (grants.Contains(itemId)) return false;
            grants.Add(itemId);
            node.grantsItems = grants.ToArray();
            return true;
        }

        private static bool Revoke(LevelDefinition level, string nodeId, string itemId)
        {
            var node = Node(level, nodeId, itemId);
            if (node == null) return false;
            var removes = new List<string>(node.removesItems ?? Array.Empty<string>());
            if (removes.Contains(itemId)) return false;
            removes.Add(itemId);
            node.removesItems = removes.ToArray();
            return true;
        }

        private static bool Ungrant(LevelDefinition level, string nodeId, string itemId)
        {
            var node = level.FindNode(nodeId);
            if (node?.grantsItems == null) return false;
            var kept = node.grantsItems.Where(id => id != itemId).ToArray();
            if (kept.Length == node.grantsItems.Length) return false;
            node.grantsItems = kept;
            return true;
        }

        private static bool Unrevoke(LevelDefinition level, string nodeId, string itemId)
        {
            var node = level.FindNode(nodeId);
            if (node?.removesItems == null) return false;
            var kept = node.removesItems.Where(id => id != itemId).ToArray();
            if (kept.Length == node.removesItems.Length) return false;
            node.removesItems = kept;
            return true;
        }

        /// <summary>
        /// Substitui <c>requiredNodes</c>, em vez de acrescentar como <see cref="Require"/>.
        /// Idempotente: compara a sequência antes de escrever.
        /// </summary>
        private static bool Rechain(LevelDefinition level, string nodeId, string[] requires)
        {
            var node = level.FindNode(nodeId);
            if (node == null)
            {
                Debug.LogWarning($"[Itens] nó '{nodeId}' não existe; a cadeia não foi ligada.");
                return false;
            }
            var current = node.requiredNodes ?? Array.Empty<string>();
            if (current.SequenceEqual(requires)) return false;
            node.requiredNodes = requires.ToArray();
            return true;
        }

        /// <summary>Reescreve os nós de uma sub-quest, para o rastreador mostrar todas as etapas.</summary>
        private static bool SetSubQuest(LevelDefinition level, string subQuestId, string[] nodeIds)
        {
            foreach (var quest in level.quests ?? Array.Empty<QuestDefinition>())
            foreach (var subQuest in quest.subQuests ?? Array.Empty<SubQuestDefinition>())
            {
                if (subQuest.id != subQuestId) continue;
                var current = subQuest.nodeIds ?? Array.Empty<string>();
                if (current.SequenceEqual(nodeIds)) return false;
                subQuest.nodeIds = nodeIds.ToArray();
                return true;
            }
            Debug.LogWarning($"[Itens] sub-quest '{subQuestId}' não existe; as etapas não foram listadas.");
            return false;
        }

        private static void Require(LevelDefinition level, string nodeId, string requiredId)
        {
            var node = level.FindNode(nodeId);
            if (node == null) return;
            var required = new List<string>(node.requiredNodes ?? Array.Empty<string>());
            if (required.Contains(requiredId)) return;
            required.Add(requiredId);
            node.requiredNodes = required.ToArray();
        }

        private static int Purge(QuestNodeDefinition node)
        {
            if (node.grantsItems == null) return 0;
            var kept = node.grantsItems.Where(id => Array.IndexOf(Retired, id) < 0).ToArray();
            if (kept.Length == node.grantsItems.Length) return 0;
            int removed = node.grantsItems.Length - kept.Length;
            node.grantsItems = kept;
            return removed;
        }

        private static QuestNodeDefinition Node(LevelDefinition level, string nodeId, string itemId)
        {
            var node = level.FindNode(nodeId);
            if (node == null) Debug.LogWarning($"[Itens] nó '{nodeId}' não existe; '{itemId}' não foi ligado.");
            return node;
        }

        /// <summary>
        /// Religa os NPCs de quest da cena. Faz três coisas:
        /// <list type="number">
        /// <item>Os três NPCs de linha alcançam só <c>line_X.contact</c> ao iniciar a conversa,
        /// não <c>line_X.complete</c> também — dizer "olá" fechava a linha inteira e não sobrava
        /// momento para a decisão, que agora vem da escolha.</item>
        /// <item><b>Garante um <see cref="QuestNpcTrigger"/> em todo NPC cujo diálogo alcança
        /// algum nó.</b> O <c>Npc()</c> do Build Map só põe <c>NpcDialogue</c>, então um NPC
        /// autorado com <c>reachesNodes</c> nas escolhas alcança o nó NO VAZIO e falha calado. Era
        /// o caso do <c>Guarda do Portão</c> (<c>city_gate</c>) e do <c>Barqueiro</c>
        /// (<c>access_quest</c>): sem <c>city_gate</c> não há <c>hub</c>, e sem <c>hub</c> os três
        /// contatos ficam trancados — a fase inteira era impossível de começar.</item>
        /// <item>Arma o <c>Guide NPC</c> para alcançar <c>city_gate</c> e <c>hub</c>. Ele é a
        /// primeira pessoa depois do portão, e é por ele que as linhas abrem.</item>
        /// </list>
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Rewire Quest NPCs")]
        public static void RewireQuestNpcs()
        {
            var wanted = new Dictionary<string, string>
            {
                { "Escriba", "line_a.contact" },
                { "Agricultor", "line_b.contact" },
                { "Sacerdote de Anu", "line_c.contact" }
            };

            // O Guia abre a cidade e o mercado. Ele fica logo depois do portão e é a primeira
            // pessoa que o jogador encontra; alcançar os dois nós aqui significa que conversar com
            // ele destranca as três linhas, mesmo que o jogador tenha passado reto pelo Guarda.
            var guideReaches = new[] { "city_gate", "hub" };

            int changed = 0, found = 0, armed = 0, added = 0;

            // Primeiro o buraco que não aparece: um NPC cujo diálogo alcança nós mas que não tem
            // QuestNpcTrigger nenhum. A escolha é relatada e não há ninguém escutando.
            foreach (var talk in UnityEngine.Object.FindObjectsByType<NpcDialogue>(FindObjectsSortMode.None))
            {
                if (talk.dialogue == null) continue;
                if (talk.TryGetComponent(out QuestNpcTrigger _)) continue;
                if (!ReachesAnyNode(talk.dialogue)) continue;

                Undo.AddComponent<QuestNpcTrigger>(talk.gameObject);
                EditorUtility.SetDirty(talk.gameObject);
                added++;
                Debug.Log($"[Itens] '{talk.gameObject.name}' alcançava nós pelo diálogo " +
                          $"'{talk.dialogue.name}' e não tinha QuestNpcTrigger. Acrescentado.");
            }

            foreach (var trigger in UnityEngine.Object.FindObjectsByType<QuestNpcTrigger>(FindObjectsSortMode.None))
            {
                if (trigger.gameObject.name == "Guide NPC")
                {
                    // A fala dele era o tutorial de uma fase de testes e nao dizia nada das tres
                    // linhas, que e por onde o jogador se perde. Aponta para a de Uruk.
                    if (trigger.TryGetComponent(out NpcDialogue guideTalk))
                    {
                        var uruk = AssetDatabase.LoadAssetAtPath<DialogueAsset>(
                            "Assets/_Atlas/Environment/Mesopotamia/Dialogue/Guide.asset");
                        if (uruk == null)
                            Debug.LogWarning("[Itens] 'Guide.asset' nao existe. Rode " +
                                             "Atlas > Mesopotamia > Update NPC Dialogues primeiro.");
                        else if (guideTalk.dialogue != uruk)
                        {
                            Undo.RecordObject(guideTalk, "Point Guide at Uruk dialogue");
                            guideTalk.dialogue = uruk;
                            EditorUtility.SetDirty(guideTalk);
                            armed++;
                        }
                    }

                    if (trigger.reachesNodes != null &&
                        trigger.reachesNodes.SequenceEqual(guideReaches)) continue;
                    Undo.RecordObject(trigger, "Arm Guide NPC");
                    trigger.reachesNodes = guideReaches.ToArray();
                    EditorUtility.SetDirty(trigger);
                    armed++;
                    continue;
                }

                if (!wanted.TryGetValue(trigger.gameObject.name, out var contact)) continue;
                found++;
                if (trigger.reachesNodes != null && trigger.reachesNodes.Length == 1 &&
                    trigger.reachesNodes[0] == contact) continue;

                Undo.RecordObject(trigger, "Rewire Quest NPC");
                trigger.reachesNodes = new[] { contact };
                EditorUtility.SetDirty(trigger);
                changed++;
            }

            if (found == 0)
            {
                Debug.LogWarning("[Itens] nenhum NPC de linha na cena aberta. Abra Mesopotamia.unity.");
                return;
            }
            if (changed > 0 || armed > 0 || added > 0)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveOpenScenes();
            }
            Debug.Log($"[Itens] {found} NPCs de linha, {changed} religados para alcançar só o " +
                      $"contato, {added} QuestNpcTrigger que faltavam, {armed} Guia armado.");
        }

        /// <summary>
        /// A cor passa a significar uma coisa só: <b>esta pessoa fala</b>.
        /// <para>
        /// O <c>BuildNpcs</c> sorteia o manto dos habitantes da mesma paleta que veste os NPCs de
        /// quest, então dezenas de figurantes coloridos ficavam indistinguíveis de quem tem
        /// diálogo — e procurar com quem falar virava tentativa e erro, apertando E em todo mundo.
        /// Aqui quem tem <see cref="NpcDialogue"/> com asset recebe um manto tingido e quem não
        /// tem recebe o <c>Robe Plain</c>, um linho cru de propósito apagado.
        /// </para>
        /// <para>
        /// Idempotente, e não depende do <c>Build Map</c> (que não pode rodar nesta cena): o menu
        /// percorre a cena aberta e só troca o material dos renderers de cada NPC.
        /// </para>
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Color Speaking NPCs")]
        public static void ColorSpeakingNpcs()
        {
            // O linho cru dos mudos: claro, dessaturado, e nunca usado por quem fala.
            var plain = RobeMaterial("Robe Plain", new Color(0.74f, 0.71f, 0.64f));

            // Quem fala é tingido, e o manto é escolhido de propósito, não por hash: sortear
            // deixou três NPCs verdes e tirou o azul do Guia, que é como o jogador o reconhece.
            // Duas pessoas só repetem cor se estiverem longe uma da outra — os dois guardas de
            // ocre leem como farda, o que ajuda em vez de confundir.
            var byDialogue = new Dictionary<string, Material>
            {
                { "Guide",            RobeMaterial("Robe Indigo",    new Color(0.28f, 0.33f, 0.48f)) },
                { "Gate Guard",       RobeMaterial("Robe Ochre",     new Color(0.75f, 0.55f, 0.27f)) },
                { "Temple Guard",     RobeMaterial("Robe Ochre",     new Color(0.75f, 0.55f, 0.27f)) },
                { "Merchant",         RobeMaterial("Robe Madder",    new Color(0.60f, 0.25f, 0.18f)) },
                { "Boatman",          RobeMaterial("Robe Lapis",     new Color(0.20f, 0.34f, 0.60f)) },
                { "Scribe",           RobeMaterial("Robe Saffron",   new Color(0.80f, 0.64f, 0.22f)) },
                { "Priestess",        RobeMaterial("Robe Saffron",   new Color(0.80f, 0.64f, 0.22f)) },
                { "Scribe Apprentice",RobeMaterial("Robe Plum",      new Color(0.45f, 0.27f, 0.40f)) },
                { "Priest of Anu",    RobeMaterial("Robe Plum",      new Color(0.45f, 0.27f, 0.40f)) },
                { "Farmer",           RobeMaterial("Robe Verdigris", new Color(0.29f, 0.47f, 0.42f)) }
            };

            // Para um falante que apareça depois e ninguém tenha vestido ainda: tingido de
            // qualquer jeito, porque o que a regra promete é que cor significa fala.
            var fallback = byDialogue.Values.Distinct().ToArray();

            int spoke = 0, muted = 0, skipped = 0;
            foreach (var talk in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                // Só raízes de NPC, e o marcador é o Animator do modelo animado — NÃO a cápsula:
                // 560 tamareiras e 24 potes deste mapa têm CapsuleCollider, e filtrar por ela
                // repintou as palmeiras de linho cru. Gente anda; palmeira não.
                if (!talk.TryGetComponent(out CapsuleCollider _)) continue;
                var body = talk.GetComponentInChildren<Animator>();
                if (body == null) continue;

                var renderers = body.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) { skipped++; continue; }

                bool speaks = talk.TryGetComponent(out NpcDialogue voice) && voice.dialogue != null;
                Material robe;
                if (!speaks) robe = plain;
                else if (byDialogue.TryGetValue(voice.dialogue.name, out var chosen)) robe = chosen;
                else
                {
                    robe = fallback[Mathf.Abs(voice.dialogue.name.GetHashCode()) % fallback.Length];
                    Debug.LogWarning($"[Itens] '{voice.gameObject.name}' fala pelo diálogo " +
                                     $"'{voice.dialogue.name}', que não tem manto escolhido. " +
                                     "Acrescente-o ao mapa em ColorSpeakingNpcs.");
                }

                foreach (var renderer in renderers)
                {
                    var mats = renderer.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != robe) { mats[i] = robe; changed = true; }
                    if (!changed) continue;
                    Undo.RecordObject(renderer, "Color NPC by dialogue");
                    renderer.sharedMaterials = mats;
                    EditorUtility.SetDirty(renderer);
                }

                if (speaks) spoke++; else muted++;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[Itens] cor por fala: {spoke} NPCs com diálogo tingidos, " +
                      $"{muted} sem diálogo em linho cru, {skipped} sem renderer.");
        }

        /// <summary>Carrega ou cria o material de um manto, no mesmo lugar que o Build Map usa.</summary>
        private static Material RobeMaterial(string name, Color color)
        {
            const string folder = "Assets/_Atlas/Environment/Mesopotamia/Materials";
            string path = $"{folder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_Atlas/Environment/Mesopotamia", "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>
        /// Se alguma escolha deste diálogo alcança algum nó de quest. É o que diz se o NPC precisa
        /// de um <see cref="QuestNpcTrigger"/> para alguém escutar a escolha.
        /// </summary>
        private static bool ReachesAnyNode(DialogueAsset dialogue) =>
            dialogue.nodes != null && dialogue.nodes.Any(n =>
                n.choices != null && n.choices.Any(c =>
                    c.reachesNodes != null && c.reachesNodes.Length > 0));
    }
}
