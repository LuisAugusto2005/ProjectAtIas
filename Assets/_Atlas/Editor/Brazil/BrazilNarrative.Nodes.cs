using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.EditorTools.Content;

namespace Atlas.EditorTools.Brazil
{
    internal static partial class BrazilNarrative
    {
        // ------------------------------------------------- Nós da fase (Docs/BRAZIL_NARRATIVE_SPEC.md §2)

        /// <summary>
        /// Every quest node, in tree order. <c>Atlas/Brazil/Setup Items</c> replaces the level's node array with
        /// this, so edit here, never in the asset. <c>objectiveText</c> says how to REACH a main-path node;
        /// optional nodes (explore.*, side.*, lore.*, echo.*, decision.*) keep it empty — except a side quest's
        /// steps past the first, which the tracker and the trail need.
        /// </summary>
        public static QuestNodeDefinition[] Nodes()
        {
            var nodes = NodeList();
            foreach (var node in nodes)
            {
                if (NavigatorLines.TryGetValue(node.id, out var line))
                    node.navigatorLine = line;
                if (Journal.TryGetValue(node.id, out var journal))
                {
                    DialogueAuthoring.SetField(node, "journalText", journal);
                    if (string.IsNullOrEmpty(node.unlockedContext)) node.unlockedContext = "O jogador aprendeu: " + journal;
                }
                if (Hints.TryGetValue(node.id, out var hints))
                {
                    node.hintVague = hints.vague;
                    node.hintDirect = hints.direct;
                }
            }
            return nodes;
        }

        private static QuestNodeDefinition[] NodeList() => new[]
        {
            N("start", "Chegada à Mata Atlântica", A(), ""),

            // ------------------------------------------------------------ exploração (os 11 POIs do mapa)
            // Os ids, os POIs e as dependências são os que o BrazilSceneBuilder já gerou. O objectiveText saiu:
            // são nós opcionais, e um objetivo num nó opcional faz o rastreador apontar para um passeio.
            Explore("explore.mata", "Mata Atlântica", "brazil_mata_atlantica", A("start")),
            Explore("explore.povos", "Povos Tupi", "brazil_povos_tupi", A("start")),
            Explore("explore.aldeia", "Aldeia e Malocas", "brazil_aldeia", A("explore.povos")),
            Explore("explore.pintura", "Pintura e Cerâmica", "brazil_pintura", A("explore.aldeia")),
            Explore("explore.lingua", "Língua Tupi", "brazil_lingua_tupi", A("explore.aldeia")),
            Explore("explore.roca", "Roça de Mandioca", "brazil_roca", A("start")),
            Explore("explore.rio", "Rio e Canoas", "brazil_rio", A("start")),
            Explore("explore.rede", "Rede de Dormir", "brazil_rede", A("start")),
            Explore("explore.pau_brasil", "Pau-Brasil", "brazil_pau_brasil", A("start")),
            Explore("explore.cachoeira", "Cachoeira", "brazil_cachoeira", A("start")),
            Explore("explore.cratera", "Cratera de Tupã", "brazil_tupa", A("start")),

            // ------------------------------------------------------------ quest 1: descoberta
            // O primeiro passo é a aldeia, que fica na frente de quem nasce na clareira: o jogador pergunta a
            // alguém o que está acontecendo. Seis pessoas respondem, cada uma do seu lugar, e todas apontam o
            // sudeste. É uma ESCOLHA de diálogo, nunca o "olá": ninguém alcança nó por ser cumprimentado.
            N("aldeia.news", "O que está acontecendo", A("start"),
                "Vá à aldeia, ao norte, e pergunte a alguém o que está acontecendo."),
            // O segundo passo também é na aldeia, e fecha a `descoberta`: quem explica o trovão é o pajé. A
            // cratera NÃO é passo de missão aqui — ela é um lugar, aberto desde o primeiro minuto, e só vira
            // objetivo na quest `trovao`, no fim. Quem quiser descer antes desce.
            N("paje.ritual", "O que o ritual pede", A("aldeia.news"),
                "Na aldeia, ao norte, pergunte ao pajé o que aquele trovão quer."),

            // ------------------------------------------------------------ quest 2: conhecimento

            N("line_a.contact", "O cauim azedou", A("paje.ritual"),
                "Fale com a agricultora, na casa de farinha a leste da aldeia."),
            N("line_a.farinha", "A farinha", A("line_a.contact"),
                "Arranque raízes de mandioca na coivara, ao lado da roça, e faça a farinha no tipiti.",
                removes: A("item.raizes")),
            N("line_a.complete", "O caminho da terra", A("line_a.farinha"),
                "Leve a farinha à agricultora e ouça o que ela decide sobre a roça.",
                grants: A("fragment_a")),

            N("line_b.contact", "O remanso parado", A("paje.ritual"),
                "Fale com o pescador, no acampamento da lagoa a sudoeste.",
                grants: A("item.cabaca")),
            // A pesca é o minijogo da linha: o remanso está morrendo, o que restou de peixe está no fundo e
            // não se deixa segurar — é por isso que é difícil. A cabaça da nascente é o remédio, não o
            // pré-requisito, e quem pesca pesca com o que já está na beira do acampamento.
            N("line_b.pesca", "O peixe que restou", A("line_b.contact"),
                "Peça ao pescador para tentar a linha no fundo do remanso, no acampamento a sudoeste."),
            N("line_b.nascente", "A água da nascente", A("line_b.pesca"),
                "Encha a cabaça no poço da cachoeira, ao norte.",
                removes: A("item.cabaca")),
            N("line_b.complete", "O caminho da água", A("line_b.nascente"),
                "Volte ao pescador, na lagoa, com a cabaça cheia.",
                grants: A("fragment_b", "item.arco")),

            N("line_c.contact", "O fogo que não pega", A("paje.ritual"),
                "Fale com a artesã, no lado oeste da praça da aldeia."),
            N("line_c.barro", "O barro do barranco", A("line_c.contact"),
                "Traga barro do barranco, na margem do rio a oeste da aldeia, para a artesã.",
                removes: A("item.barro")),
            N("line_c.pintura", "Urucum e jenipapo", A("line_c.barro"),
                "Pinte a peça com a artesã, no lado oeste da praça."),
            N("line_c.complete", "O caminho do fogo", A("line_c.pintura"),
                "Leve sementes secas dos varais da praça ao pajé e ouça quem vai cantar.",
                removes: A("item.sementes"), grants: A("fragment_c")),

            // ------------------------------------------------------------ quest 3: trovão
            // `battle` exige só `start`, de propósito: é ele que ARMA a arena (BattleController.battleNode, e
            // CheckUnlock roda no Start e a cada nó alcançado), então a luta está de pé desde o primeiro minuto
            // e quem quiser tentar Tupã sem nada pode descer e tentar. O que as quests dão não é a permissão de
            // entrar, é a vantagem: cada fragmento é um "Lembrar" (BattleMemory.itemId), cada decisão é o bônus
            // ou o contragolpe daquele Lembrar, os consumíveis das side quests são o comando "Itens" e cada nó
            // de ensino alcançado é uma pergunta a mais no "Perguntar". Sem nada disso, sobra atacar.
            // Quem esconde "Enfrentar Tupã" até as três linhas fecharem é o showWhenNodes da quest, não um nó.
            N("battle", "O duelo", A("start"),
                "Desça a rampa da cratera, ao sudeste, e enfrente Tupã no fundo."),
            N("ending", "A noite acaba", A("battle"),
                "Fale com Tupã, no monte."),

            // ------------------------------------------------------------ side quests
            N("side.escambo.contact", "Gente na praia", A("paje.ritual"), ""),
            N("side.escambo.conta", "A conta do escambo", A("side.escambo.contact"),
                "Leve uma tora de ibirapitanga aos marinheiros, no bosque de pau-brasil a sudeste, e faça a conta.",
                removes: A("item.toras")),
            N("side.escambo.complete", "A troca", A("side.escambo.conta"),
                "Decida com os marinheiros se a troca se faz.",
                grants: A("item.peixe")),

            N("side.nomes.ask", "Os nomes da mata", A("explore.lingua"), ""),
            N("side.nomes.done", "O ancião satisfeito", A("side.nomes.ask"),
                "Diga ao ancião, na roda de bancos a leste da praça, os nomes dos bichos da mata.",
                grants: A("item.farinha")),

            N("side.ervas.ask", "As folhas da pedra alta", A("paje.ritual"), ""),
            N("side.ervas.found", "No alto da pedra", A("side.ervas.ask"),
                "Suba a rampa do mirante da pedra, a oeste, e colha as folhas que nascem lá em cima.",
                grants: A("item.folhas")),
            N("side.ervas.done", "As ervas do pajé", A("side.ervas.found"),
                "Leve as folhas ao pajé, na aldeia.",
                removes: A("item.folhas"), grants: A("item.ervas")),

            // ------------------------------------------------------------ lore (só diário, pela opção que conta)
            Lore("lore.maloca", "As malocas", "explore.aldeia"),
            Lore("lore.palicada", "A paliçada", "explore.aldeia"),
            Lore("lore.morubixaba", "O morubixaba", "start"),
            Lore("lore.cauim", "O cauim e as igaçabas", "start"),
            Lore("lore.urucum", "O urucum", "start"),
            Lore("lore.jenipapo", "O jenipapo", "start"),
            Lore("lore.ceramica", "A cerâmica tupiguarani", "start"),
            Lore("lore.maraca", "O maracá", "start"),
            Lore("lore.coivara", "A coivara", "start"),
            Lore("lore.mandioca_brava", "A mandioca-brava", "start"),
            Lore("lore.tipiti", "O tipiti", "start"),
            Lore("lore.canoa", "As canoas", "start"),
            Lore("lore.moquem", "O moquém", "start"),
            Lore("lore.rede", "A rede de dormir", "start"),
            Lore("lore.nascente", "As nascentes da serra", "start"),
            Lore("lore.tupi", "Palavras do tupi", "start"),
            Lore("lore.nheengatu", "O nheengatu", "start"),
            Lore("lore.pau_brasil", "O pau-brasil", "start"),
            Lore("lore.escambo", "O escambo", "start"),
            Lore("lore.tupa_nome", "O nome Tupã", "explore.cratera"),
            Lore("lore.censo", "Os povos indígenas hoje", "explore.povos"),

            // ------------------------------------------------------------ decisões e ecos
            Lore("decision.a.velha", "A roça velha", "line_a.farinha"),
            Lore("decision.a.nova", "A roça nova", "line_a.farinha"),
            Lore("decision.b.poupa", "O remanso em paz", "line_b.nascente"),
            Lore("decision.b.pesca", "O remanso pescado", "line_b.nascente"),
            Lore("decision.c.festa", "A aldeia inteira", "line_c.pintura"),
            Lore("decision.c.sozinho", "O pajé sozinho", "line_c.pintura"),
            Lore("decision.escambo.troca", "A troca feita", "side.escambo.conta"),
            Lore("decision.escambo.recusa", "A troca recusada", "side.escambo.conta"),

            Lore("echo.chief.a", "O chefe fala da roça", "start"),
            Lore("echo.shaman.b", "O pajé fala do remanso", "start"),
            Lore("echo.artisan.c", "A artesã fala do canto", "start"),
            Lore("echo.elder.escambo", "O ancião fala da troca", "start")
        };

        // ------------------------------------------------------------------ helpers

        private static string[] A(params string[] values) => values;

        private static QuestNodeDefinition N(string id, string title, string[] requires, string objective,
            string[] sets = null, string[] grants = null, string[] removes = null) =>
            new QuestNodeDefinition
            {
                id = id,
                title = title,
                lineId = "main",
                requiredNodes = requires,
                setsFlags = sets ?? new string[0],
                grantsItems = grants ?? new string[0],
                removesItems = removes ?? new string[0],
                objectiveText = objective
            };

        /// <summary>A POI node: optional, so no objective — the POI itself is the whole event.</summary>
        private static QuestNodeDefinition Explore(string id, string title, string poi, string[] requires)
        {
            var node = N(id, title, requires, "");
            node.triggerPoiId = poi;
            return node;
        }

        /// <summary>A node with no objective and no trigger: the journal entry an info option unlocks.</summary>
        private static QuestNodeDefinition Lore(string id, string title, string requires) =>
            N(id, title, A(requires), "");

        // ------------------------------------------------------------------ quests (spec §3)

        private static readonly string[] SideQuestIds = { "escambo", "nomes", "ervas" };

        public static QuestDefinition[] Quests()
        {
            var quests = QuestList();
            foreach (var quest in quests)
                DialogueAuthoring.SetField(quest, "sideQuest", SideQuestIds.Contains(quest.id));
            return quests;
        }

        private static QuestDefinition[] QuestList() => new[]
        {
            new QuestDefinition
            {
                id = "descoberta", title = "Descubra o que acontece na mata",
                subQuests = new[]
                {
                    Sub("news", "O que está acontecendo", "aldeia.news"),
                    Sub("paje", "O que o ritual pede", "paje.ritual")
                }
            },
            new QuestDefinition
            {
                id = "conhecimento", title = "Reúna o que o ritual pede",
                subQuests = new[]
                {
                    Sub("line_a", "Caminho da terra", "line_a.contact", "line_a.farinha", "line_a.complete"),
                    Sub("line_b", "Caminho da água", "line_b.contact", "line_b.pesca", "line_b.nascente", "line_b.complete"),
                    Sub("line_c", "Caminho do fogo", "line_c.contact", "line_c.barro", "line_c.pintura", "line_c.complete")
                }
            },
            new QuestDefinition
            {
                id = "trovao", title = "Enfrentar Tupã",
                // A MISSÃO de descer e enfrentar Tupã só é DADA quando as três linhas fecham — é o último
                // objetivo da fase, e antes disso "enfrentar Tupã" seria um spoiler e um atalho. A ENTRADA
                // nunca esteve fechada: a quest está disponível desde o começo (`battle` exige só `start`) e
                // é só o showWhenNodes que a mantém fora do rastreador, do log e do "e agora?" do Navin.
                // Quem descer e vencer antes da hora alcança `battle`, e aí a quest fica ATIVA — e uma quest
                // ativa é sempre listada (QuestProgress.IsListed), então ela aparece e se completa igual.
                showWhenNodes = new[] { "line_a.complete", "line_b.complete", "line_c.complete" },
                subQuests = new[]
                {
                    Sub("duelo", "O duelo", "battle"),
                    Sub("fim", "A noite acaba", "ending")
                }
            },
            new QuestDefinition
            {
                id = "escambo", title = "A conta do escambo",
                subQuests = new[]
                {
                    Sub("conta", "Gente na praia", "side.escambo.contact", "side.escambo.conta", "side.escambo.complete")
                }
            },
            new QuestDefinition
            {
                id = "nomes", title = "Os nomes da mata",
                subQuests = new[] { Sub("nomes", "Os nomes da mata", "side.nomes.ask", "side.nomes.done") }
            },
            new QuestDefinition
            {
                id = "ervas", title = "As folhas da pedra alta",
                subQuests = new[]
                {
                    Sub("ervas", "As folhas da pedra alta", "side.ervas.ask", "side.ervas.found", "side.ervas.done")
                }
            }
        };

        private static SubQuestDefinition Sub(string id, string title, params string[] nodeIds) =>
            new SubQuestDefinition { id = id, title = title, nodeIds = nodeIds };

        // ------------------------------------------------------------------ dicas em dois níveis

        private static readonly Dictionary<string, (string vague, string direct)> Hints =
            new Dictionary<string, (string vague, string direct)>
            {
                ["aldeia.news"] = ("Quem mora aqui há de saber o que mudou.",
                    "Siga a trilha para o norte até a aldeia e aperte E em qualquer pessoa: o morubixaba na praça, " +
                    "o pajé diante da maloca do norte, a artesã a oeste ou o ancião na roda de bancos. Escolha " +
                    "\"O que está acontecendo aqui?\"."),
                ["paje.ritual"] = ("Quem fala de Tupã na aldeia é quem cuida dos cantos.",
                    "O pajé fica diante da maloca do norte, na praça da aldeia."),
                ["line_a.contact"] = ("O cauim azedou, e cauim se faz de mandioca.",
                    "A agricultora está na casa de farinha, a leste da aldeia, perto da roça."),
                ["line_a.farinha"] = ("A massa precisa de raiz, e raiz se arranca onde a terra foi queimada.",
                    "Pegue raízes na coivara, ao lado da roça, e aperte E no tipiti da casa de farinha."),
                ["line_b.contact"] = ("Água de ritual não se tira de remanso parado.",
                    "O pescador está no acampamento da lagoa, a sudoeste da clareira."),
                ["line_b.pesca"] = ("O peixe não sumiu todo: desceu.",
                    "Fale com o pescador no acampamento e aceite tentar a linha. Segure para subir o " +
                    "colchete, solte para descer, e fique em cima do peixe."),
                ["line_b.nascente"] = ("A água boa desce da serra.",
                    "Suba a trilha da margem até a cachoeira, ao norte, e encha a cabaça no poço."),
                ["line_c.contact"] = ("Sem fogo, barro não vira peça.",
                    "A artesã está no lado oeste da praça da aldeia."),
                ["line_c.barro"] = ("Barro bom é o da beira do rio.",
                    "O barranco de barro fica na margem, logo depois do portão oeste da aldeia."),
                ["line_c.pintura"] = ("O vermelho e o preto vão sobre o fundo claro.",
                    "Fale com a artesã e aceite pintar a peça: ela dita o desenho e você pinta."),
                ["battle"] = ("O trovão nunca trancou a porta. Ele só nunca precisou.",
                    "Siga a trilha sudeste, passe pelo bosque de pau-brasil e desça a rampa em espiral da " +
                    "cratera até o fundo. Tupã está no monte de musgo.")
            };
    }
}
