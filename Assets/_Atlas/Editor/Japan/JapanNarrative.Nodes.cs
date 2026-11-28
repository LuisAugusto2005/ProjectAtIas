using System.Collections.Generic;
using Atlas.Core;
using Atlas.EditorTools.Content;

namespace Atlas.EditorTools.Japan
{
    internal static partial class JapanNarrative
    {
        // ---------------------------------------------------------------- Nós da fase (Docs/JAPAN_NARRATIVE_SPEC.md §2)

        /// <summary>
        /// Every quest node, in tree order. <c>Atlas/Japan/Setup Items</c> replaces the level's node array with
        /// this, so edit here, never in the asset. objectiveText says how to REACH a main-path node; optional
        /// nodes (explore.*, access_quest*, jizo_gate, side.*, lore.*, echo.*, decision.*) keep it empty.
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
                if (LoreHints.TryGetValue(node.id, out var hints))
                {
                    node.hintVague = hints.vague;
                    node.hintDirect = hints.direct;
                }
            }
            return nodes;
        }

        /// <summary>What Navin says, word for word, when the node is reached (no Gemini). A blank line splits bubbles.</summary>
        private static readonly Dictionary<string, string> NavigatorLines = new Dictionary<string, string>
        {
            {
                "start",
                "Ei, acordou! Estamos no Japão, no começo do período Edo, por volta de 1600, numa região recriada.\n\n" +
                "A IA que cuida dela tomou a forma de Susanoo, o kami das tempestades e do mar.\n\n" +
                "No mito, as bagunças dele fizeram a irmã, Amaterasu, se esconder numa caverna, e o mundo escureceu. " +
                "Aqui, uma tempestade sem fim cobre a ilha ao sul, e o sol sumiu.\n\n" +
                "No mito, os deuses trouxeram o sol de volta com joias e um grande espelho pendurados num ramo de " +
                "sakaki, diante da caverna. Precisamos desses três objetos.\n\n" +
                "Anda com WASD, segura Shift para correr, E para falar e pegar as coisas. Esc abre o menu, e eu " +
                "estou nele."
            },
            {
                "jizo_gate",
                "O Jizō te abençoou! Ele é muito querido no Japão e protege as crianças e os viajantes. " +
                "Estátuas dele à beira da estrada são comuns."
            },
            {
                "hub",
                "Este é o cruzamento, e daqui saem três caminhos para os três objetos: o aço, na cidade-castelo ao " +
                "norte; a fé, no santuário a nordeste; e o mar, na vila de pescadores a sudeste. Em qualquer ordem.\n\n" +
                "O que a gente está fazendo agora aparece no canto da tela. Perdeu o rumo? Aperte V e eu desenho o caminho " +
                "no chão por alguns segundos. Se travar, abra o menu e me pergunte."
            },
            {
                "line_a.forged",
                "A lâmina saiu da água! Repare na linha clara do fio: é o hamon, e ela aparece justo onde a argila " +
                "estava mais fina."
            },
            {
                "line_a.complete",
                "O espelho de bronze, o primeiro dos três objetos! E o ferreiro ainda te deu uma katana."
            },
            {
                "line_b.lit",
                "A chama do cais acendeu! Dá para ver de longe. Olha: tem alguém na praia, vindo do mar."
            },
            {
                "line_b.complete",
                "A joia magatama veio na rede, o segundo objeto! Sobre o estrangeiro: os holandeses vieram para " +
                "comerciar, não para pregar.\n\n" +
                "Mas desde que o cristianismo foi proibido, em 1614, as autoridades desconfiam de qualquer " +
                "estrangeiro."
            },
            {
                "line_c.purified",
                "Mãos e boca limpas: agora os kami ouvem. Antes de rezar, todo mundo se purifica no chōzuya."
            },
            {
                "line_c.complete",
                "O ramo de sakaki, o terceiro objeto! Nos santuários, ramos de sakaki com tiras de papel são " +
                "oferecidos aos kami."
            },
            {
                "sea_torii_gate",
                "A ponte se abriu! Um objeto bastou para atravessar.\n\n" +
                "Mas para a cena do mito vamos precisar dos três: o ramo de sakaki é onde se penduram os outros dois."
            },
            {
                "final_puzzle",
                "Como os deuses fizeram diante da caverna! O ramo de pé, a joia no alto, o espelho no meio.\n\n" +
                "A arena fechou no palco das oito tinas, e Susanoo espera. Vá com o que aprendeu, e eu vou com você."
            },
            {
                "ending",
                "A tempestade passou, o sol voltou e até o Monte Fuji apareceu!\n\n" +
                "Espelho, joia e espada são os três tesouros sagrados do imperador. A tradição, bem depois, " +
                "identificou o espelho e as joias da caverna com dois deles.\n\n" +
                "Susanoo também é o herói que venceu Yamata no Orochi. Segundo a tradição, em Izumo ele fez o " +
                "primeiro waka.\n\n" +
                "O portal no palco está aberto."
            }
        };

        private static QuestNodeDefinition[] NodeList() => new[]
        {
            new QuestNodeDefinition
            {
                id = "start", title = "Despertar no Japão",
                objectiveText = "Ouça o Navin na plataforma de chegada.",
                hintVague = "O Navin está ao seu lado na plataforma.",
                hintDirect = "Fique perto do Navin e escute o que aconteceu com o vale.",
                unlockedContext = "O jogador acordou na plataforma de chegada, no cruzamento. Navin explicou que a IA " +
                                  "tomou a forma de Susanoo, o kami das tempestades e do mar, e que uma tempestade sem " +
                                  "fim cobre a ilha ao sul, como no mito em que Amaterasu se escondeu na caverna. No " +
                                  "mito, os deuses trouxeram o sol de volta com joias e um grande espelho pendurados " +
                                  "num ramo de sakaki; é desses três objetos que o jogador precisa."
            },
            // A primeira quest inteira: falar com qualquer pessoa do vale. Todo NPC com fala alcança este nó ao
            // começar a conversa, então não há ninguém "certo" para encontrar.
            new QuestNodeDefinition
            {
                id = "vale.news", title = "O que houve com o vale",
                requiredNodes = new[] { "start" },
                objectiveText = "Fale com alguém no vale e descubra o que está acontecendo.",
                hintVague = "Alguém aqui há de saber. Há gente na cidade-castelo, nos arrozais, no santuário e no cais.",
                hintDirect = "Fale com qualquer pessoa: o samurai do castelo, a miko do santuário, o pescador do " +
                             "cais. Qualquer conversa serve.",
                unlockedContext = "O jogador falou com alguém do vale e ouviu de primeira mão o que a tempestade da " +
                                  "ilha ao sul fez com o lugar."
            },

            Explore("explore.sakura", "Cerejeiras", "japan_sakura", new[] { "start" },
                "As cerejeiras florescem ao redor da plataforma de chegada.",
                "Olhe as cerejeiras floridas ao redor da plataforma, no cruzamento.",
                "O jogador viu as cerejeiras floridas perto do cruzamento e aprendeu sobre o hanami."),
            Explore("explore.castle_town", "Cidade-Castelo", "japan_castle_town", new[] { "start" },
                "A cidade-castelo fica ao norte do cruzamento.",
                "Siga a estrada para o norte até a cidade-castelo.",
                "O jogador entrou na cidade-castelo, com as casas de mercadores (machiya) e a torre de vigia de incêndio."),
            Explore("explore.castle", "Castelo", "japan_castle", new[] { "explore.castle_town" },
                "O castelo fica no alto da colina, depois da cidade.",
                "Atravesse o fosso pela passagem ao sul, contorne a colina e suba a escadaria do lado leste do castelo.",
                "O jogador subiu ao castelo e viu a torre principal (tenshu), a base de pedra (ishigaki) e os shachihoko dourados."),
            Explore("explore.forge", "Forja de Espadas", "japan_forge", new[] { "explore.castle_town" },
                "A forja fica na cidade-castelo.",
                "Procure a forja de espadas no lado leste da rua principal da cidade-castelo.",
                "O jogador visitou a forja de espadas, onde a katana nasce do tamahagane."),
            Explore("explore.shrine", "Santuário Inari", "japan_inari_shrine", new[] { "start" },
                "O santuário fica a nordeste, depois da cidade-castelo.",
                "Saindo da cidade-castelo, siga a estrada para o nordeste e suba o caminho de torii vermelhos até o santuário Inari.",
                "O jogador subiu o caminho de torii até o santuário Inari."),
            Explore("explore.noh", "Palco de Nô", "japan_noh", new[] { "explore.shrine" },
                "O palco de Nô fica no santuário.",
                "No santuário Inari, procure o palco de Nô.",
                "O jogador viu o palco de Nô do santuário."),
            Explore("explore.fuji", "Monte Fuji", "japan_fuji", new[] { "start" },
                "Do alto do santuário se vê uma montanha ao longe.",
                "Vá até o mirante na beirada noroeste do santuário Inari para ver o Monte Fuji.",
                "O jogador olhou o Monte Fuji do mirante do santuário."),
            Explore("explore.temple", "Templo Budista", "japan_temple", new[] { "start" },
                "O templo fica a noroeste, do outro lado do rio.",
                "Atravesse a ponte vermelha a oeste e siga a estrada para o norte até o templo budista.",
                "O jogador visitou o templo budista, com o pagode de cinco andares e o grande sino."),
            Explore("explore.zen_garden", "Jardim Zen", "japan_zen_garden", new[] { "explore.temple" },
                "O jardim de pedras fica no templo.",
                "No templo, procure o jardim de pedras e cascalho ao lado do salão principal.",
                "O jogador viu o jardim seco (karesansui) do templo."),
            Explore("explore.tea_house", "Casa de Chá", "japan_tea_house", new[] { "start" },
                "A casa de chá fica a leste, junto de um lago.",
                "Siga a estrada para o leste até o jardim com lago e a casa de chá.",
                "O jogador visitou a casa de chá e seu jardim."),
            Explore("explore.bamboo", "Bambuzal", "japan_bamboo", new[] { "start" },
                "O bambuzal fica a leste da casa de chá.",
                "Siga o caminho a leste da casa de chá até o bambuzal.",
                "O jogador caminhou pelo bambuzal."),
            Explore("explore.rice", "Arrozais", "japan_rice", new[] { "start" },
                "Os arrozais ficam a sudoeste, depois da ponte vermelha.",
                "Atravesse a ponte vermelha a oeste e siga a estrada para o sudoeste até os arrozais.",
                "O jogador viu os arrozais alagados e aprendeu sobre o koku."),
            Explore("explore.village", "Vila dos Agricultores", "japan_village", new[] { "start" },
                "A vila dos agricultores fica no meio dos arrozais.",
                "Entre na vila no meio dos arrozais, a sudoeste.",
                "O jogador visitou a vila dos agricultores, com casas de telhado grosso de palha."),
            Explore("explore.harbor", "Vila de Pescadores", "japan_harbor", new[] { "start" },
                "A vila de pescadores fica a sudeste, no fundo da baía.",
                "Siga a estrada para o sudeste até a vila de pescadores, no fundo da baía.",
                "O jogador chegou à vila de pescadores."),
            Explore("explore.sea_torii", "Torii do Mar", "japan_sea_torii", new[] { "start" },
                "Ao sul, uma península avança pelo mar.",
                "Siga a estrada para o sul pela península até a longa ponte que entra no mar.",
                "O jogador chegou à ponte e viu o grande torii dentro do mar."),
            Explore("explore.storm_island", "Ilha de Susanoo", "japan_storm_island", new[] { "explore.sea_torii" },
                "A ilha das tempestades fica no fim da ponte.",
                "Atravesse a ponte até o fim e chegue à ilha das tempestades.",
                "O jogador chegou à ilha de Susanoo, coberta de nuvens de tempestade, e viu a escadaria que sobe até o palco de pedra cercado por oito portões com tinas de saquê."),

            // O Viajante: começa quando a estátua de Jizō é respondida errado ou com "não sei".
            new QuestNodeDefinition
            {
                id = "access_quest", title = "A bagagem do Viajante",
                requiredNodes = new[] { "start" },
                hintVague = "O Viajante está entre as cerejeiras, perto do cruzamento.",
                hintDirect = "Fale com o Viajante entre as cerejeiras. A trouxa dele ficou num canto do bosque, a uns " +
                             "25 passos dali.",
                unlockedContext = "O jogador não soube responder à pergunta da estátua de Jizō e foi mandado ao " +
                                  "Viajante, que sabe a resposta sobre o hanami mas perdeu a bagagem entre as cerejeiras."
            },
            new QuestNodeDefinition
            {
                id = "access_quest.found", title = "Bagagem devolvida",
                requiredNodes = new[] { "access_quest" },
                removesItems = new[] { "item.luggage" },
                objectiveText = "Ache a trouxa do Viajante entre as cerejeiras e devolva a ele.",
                hintVague = "A trouxa está caída entre as cerejeiras, um pouco longe do Viajante.",
                hintDirect = "Pegue a trouxa entre as cerejeiras e entregue ao Viajante.",
                unlockedContext = "O jogador devolveu a trouxa ao Viajante, que contou a resposta da pergunta do Jizō: " +
                                  "o hanami é o costume de se reunir sob as cerejeiras floridas para apreciar as flores."
            },
            new QuestNodeDefinition
            {
                id = "jizo_gate", title = "A bênção do Jizō",
                requiredNodes = new[] { "start" },
                hintVague = "A estátua de Jizō do cruzamento gosta de quem sabe por que se olha as cerejeiras.",
                hintDirect = "Fale com a estátua de Jizō e responda sobre o hanami. Se não souber, o Viajante, entre as " +
                             "cerejeiras, conhece a resposta, mas perdeu a bagagem.",
                unlockedContext = "O jogador respondeu certo à pergunta da estátua de Jizō e recebeu a bênção dele. Nada " +
                                  "fica trancado por isso: o vale não tem muro. Jizō é muito querido no Japão e " +
                                  "protege as crianças e os viajantes."
            },
            new QuestNodeDefinition
            {
                id = "hub", title = "O cruzamento", triggerPoiId = "japan_sakura",
                requiredNodes = new[] { "start" },
                objectiveText = "Olhe as cerejeiras do cruzamento onde você chegou.",
                hintVague = "O cruzamento fica na plataforma de pedra onde você acordou, entre as cerejeiras.",
                hintDirect = "Chegue perto das cerejeiras floridas da plataforma de chegada.",
                unlockedContext = "O jogador olhou o cruzamento. Há três caminhos para os três objetos do mito, em " +
                                  "qualquer ordem: o aço, com o Ferreiro na cidade-castelo (norte); o mar, com o " +
                                  "Pescador na vila de pescadores (sudeste); e a fé, com a Miko no santuário Inari (nordeste)."
            },

            // Linha A · Aço (o espelho)
            new QuestNodeDefinition
            {
                id = "line_a.contact", title = "Caminho do aço", lineId = "line_a",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com o Ferreiro na forja, no lado leste da rua principal da cidade-castelo, ao norte.",
                hintVague = "A forja fica na cidade-castelo, ao norte do cruzamento.",
                hintDirect = "Siga a estrada para o norte, entre na cidade-castelo e procure a forja no lado leste da " +
                             "rua principal.",
                unlockedContext = "O Ferreiro contou que a forja está fria: falta carvão. Há uma pilha de carvão de pinho " +
                                  "a uns 20 metros da forja."
            },
            new QuestNodeDefinition
            {
                id = "line_a.charcoal", title = "Carvão de pinho", lineId = "line_a",
                requiredNodes = new[] { "line_a.contact" },
                removesItems = new[] { "item.charcoal" },
                objectiveText = "Traga carvão de pinho da pilha perto da forja para o Ferreiro.",
                hintVague = "O carvão fica numa pilha a poucos passos da forja, na mesma cidade.",
                hintDirect = "Ande uns vinte metros a partir da forja até a pilha de carvão, pegue o carvão e entregue " +
                             "ao Ferreiro.",
                unlockedContext = "O jogador trouxe carvão de pinho ao Ferreiro, que acendeu a forja. Agora falta forjar " +
                                  "a lâmina."
            },
            new QuestNodeDefinition
            {
                id = "line_a.forged", title = "A forja da katana", lineId = "line_a",
                requiredNodes = new[] { "line_a.charcoal" },
                objectiveText = "Forje a lâmina com o Ferreiro, na forja acesa.",
                hintVague = "A katana nasce em etapas, e a ordem importa: primeiro o fogo, por último a água.",
                hintDirect = "Fale com o Ferreiro e escolha forjar. Na ordem: aquecer o aço, martelar e dobrar, dar forma, " +
                             "cobrir de argila (grossa nas costas, fina no fio) e temperar na água.",
                unlockedContext = "O jogador forjou a lâmina: aqueceu o tamahagane no fogo de carvão, martelou e dobrou, " +
                                  "deu forma, cobriu de argila, grossa nas costas e fina no fio, e temperou na água. O " +
                                  "fio ficou duro, as costas flexíveis, e a linha entre os dois é o hamon."
            },
            new QuestNodeDefinition
            {
                id = "line_a.complete", title = "O espelho de bronze", lineId = "line_a",
                requiredNodes = new[] { "line_a.forged" },
                grantsItems = new[] { "fragment_a", "item.katana" },
                objectiveText = "Fale com o Ferreiro e decida o que fazer com a lâmina.",
                hintVague = "O samurai está com pressa, mas uma lâmina boa não termina em um dia.",
                hintDirect = "Fale com o Ferreiro e escolha: esperar o polidor, com calma, ou entregar a lâmina ao " +
                             "samurai hoje mesmo.",
                unlockedContext = "O jogador decidiu o destino da lâmina: esperou o polidor, com calma, ou a entregou ao " +
                                  "samurai na hora (veja as decisões). Recebeu o Espelho de bronze, o primeiro dos três " +
                                  "objetos do mito, e uma katana."
            },

            // Linha B · Mar (a joia)
            new QuestNodeDefinition
            {
                id = "line_b.contact", title = "Caminho do mar", lineId = "line_b",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com o Pescador na vila de pescadores, no fundo da baía, a sudeste do cruzamento.",
                hintVague = "A vila de pescadores fica a sudeste, na beira da baía.",
                hintDirect = "Siga a estrada para o sudeste até o fundo da baía e fale com o Pescador, perto do cais.",
                unlockedContext = "O Pescador contou que a lanterna do cais apagou e há barcos perdidos no mar. Falta " +
                                  "óleo: há um jarro junto às casas dos pescadores, a uns 20 metros da lanterna."
            },
            new QuestNodeDefinition
            {
                id = "line_b.lit", title = "A chama do cais", lineId = "line_b",
                requiredNodes = new[] { "line_b.contact" },
                removesItems = new[] { "item.lamp_oil" },
                objectiveText = "Pegue o jarro de óleo junto às casas dos pescadores e acenda a lanterna do cais, " +
                                "protegendo a chama do vento.",
                hintVague = "O óleo fica perto das casas, e uma chama no vento só dura se alguém a protege.",
                hintDirect = "Pegue o jarro de óleo junto às casas dos pescadores, leve à lanterna do cais e segure " +
                             "esquerda e direita para manter a chama na faixa, até a luz crescer.",
                unlockedContext = "O jogador acendeu a lanterna do cais e protegeu a chama do vento até a luz crescer, " +
                                  "para os barcos a verem. Um náufrago estrangeiro apareceu na praia."
            },
            new QuestNodeDefinition
            {
                id = "line_b.complete", title = "A joia magatama", lineId = "line_b",
                requiredNodes = new[] { "line_b.lit" },
                grantsItems = new[] { "fragment_b" },
                objectiveText = "Fale com o Pescador e decida o que fazer com o náufrago.",
                hintVague = "O náufrago é estrangeiro, e a vila tem medo do que isso pode trazer.",
                hintDirect = "Fale com o Pescador e escolha: abrigar o náufrago e levá-lo você mesmo ao magistrado, ou " +
                             "entregá-lo logo às autoridades.",
                unlockedContext = "O jogador decidiu o que fazer com o náufrago: abrigá-lo e levá-lo pessoalmente ao " +
                                  "magistrado, ou entregá-lo logo (veja as decisões). O Pescador entregou a Joia " +
                                  "magatama, o segundo objeto do mito, que subiu na rede."
            },

            // Linha C · Fé (o ramo)
            new QuestNodeDefinition
            {
                id = "line_c.contact", title = "Caminho da fé", lineId = "line_c",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com a Miko no santuário Inari, a nordeste: saindo da cidade-castelo, suba o " +
                                "caminho de torii vermelhos.",
                hintVague = "O santuário Inari fica a nordeste, no alto de uma colina.",
                hintDirect = "Siga a estrada para o nordeste, saindo da cidade-castelo, e suba o caminho de torii " +
                             "vermelhos até a Miko.",
                unlockedContext = "A Miko contou que os kami não respondem a quem não se purificou. Antes de qualquer " +
                                  "coisa, é preciso lavar as mãos e a boca no chōzuya do santuário."
            },
            new QuestNodeDefinition
            {
                id = "line_c.purified", title = "A purificação", lineId = "line_c",
                requiredNodes = new[] { "line_c.contact" },
                objectiveText = "Purifique-se no chōzuya do santuário, na ordem certa.",
                hintVague = "A fonte de purificação fica na entrada do santuário, e a ordem dos gestos importa.",
                hintDirect = "No chōzuya, com a concha: lave a mão esquerda, depois a direita, e por fim despeje água na " +
                             "palma da mão para enxaguar a boca, sem encostar a boca na concha.",
                unlockedContext = "O jogador se purificou no chōzuya: lavou as duas mãos e enxaguou a boca sem encostar na " +
                                  "concha. Agora os kami podem ouvir; a Miko tem uma decisão para ele."
            },
            new QuestNodeDefinition
            {
                id = "line_c.complete", title = "O ramo de sakaki", lineId = "line_c",
                requiredNodes = new[] { "line_c.purified" },
                grantsItems = new[] { "fragment_c" },
                objectiveText = "Responda à Miko sobre o que você ouviu das outras vozes do vale.",
                hintVague = "A Miko é uma voz. No templo, a noroeste, há outra.",
                hintDirect = "Se quiser ouvir os dois lados, fale com o Monge no templo budista, a noroeste, antes de " +
                             "responder à Miko.",
                unlockedContext = "O jogador respondeu à Miko: seguiu só o caminho dela ou contou que ouviu também o " +
                                  "Monge (veja as decisões). Recebeu o Ramo de sakaki, o terceiro objeto do mito, que " +
                                  "se oferece aos kami nos santuários."
            },

            // Opcionais: sem objectiveText (ver o resumo acima)
            new QuestNodeDefinition
            {
                id = "side.tea", title = "Uma tigela de matcha", lineId = "side",
                requiredNodes = new[] { "hub" },
                grantsItems = new[] { "item.matcha" },
                hintVague = "O Mestre do Chá recebe quem passa pela casa de chá, a leste.",
                hintDirect = "Fale com o Mestre do Chá, na casa de chá a leste, e aceite o matcha.",
                unlockedContext = "O Mestre do Chá ofereceu ao jogador uma tigela de matcha, chá verde em pó batido com " +
                                  "o chasen, o batedor de bambu."
            },
            new QuestNodeDefinition
            {
                id = "side.farmer", title = "O bolinho da Agricultora", lineId = "side",
                requiredNodes = new[] { "hub" },
                grantsItems = new[] { "item.onigiri" },
                hintVague = "A Agricultora costuma ter o que comer para quem passa pelos arrozais, a sudoeste.",
                hintDirect = "Fale com a Agricultora, na vila no meio dos arrozais, e aceite o bolinho de arroz.",
                unlockedContext = "A Agricultora deu ao jogador um bolinho de arroz, o onigiri."
            },

            // Lições contadas só em conversa: um nó cada, alcançado pela fala que as conta (sem objetivo).
            Lore("lore.hanami", "O costume de ver as flores", "start"),
            Lore("lore.daimyo", "O daimyō e o xogum", "hub"),
            Lore("lore.daisho", "O par de espadas", "hub"),
            Lore("lore.tamahagane", "O aço tamahagane", "hub"),
            Lore("lore.hamon", "A linha do hamon", "hub"),
            Lore("lore.kusanagi", "A espada Kusanagi", "hub"),
            Lore("lore.inari", "Inari e as raposas", "hub"),
            Lore("lore.cave", "A caverna de Amaterasu", "hub"),
            Lore("lore.orochi", "A serpente de oito cabeças", "hub"),
            Lore("lore.noh", "O teatro de Nô", "hub"),
            Lore("lore.buddhism", "O budismo chega ao Japão", "hub"),
            Lore("lore.bell", "O grande sino", "hub"),
            Lore("lore.zen", "O jardim seco", "hub"),
            Lore("lore.matcha", "O matcha", "hub"),
            Lore("lore.nijiriguchi", "A porta pequena", "hub"),
            Lore("lore.koku", "O koku de arroz", "hub"),
            Lore("lore.rice", "Os campos alagados", "hub"),
            Lore("lore.itsukushima", "O torii de Itsukushima", "hub"),
            Lore("lore.dejima", "Dejima", "hub"),
            Lore("line_b.castaway", "O náufrago", "line_b.lit"),
            Lore("line_c.monk", "A resposta do Monge", "line_c.contact"),

            // Marcadores de eco: "esta fala já foi dita". Sem objetivo e sem diário.
            Lore("echo.samurai.a", "Eco do Samurai (aço)", "start"),
            Lore("echo.farmer.b", "Eco da Agricultora (mar)", "start"),
            Lore("echo.castaway.b", "Eco do Náufrago (mar)", "start"),
            Lore("echo.monk.c", "Eco do Monge (fé)", "start"),
            Lore("echo.noh.c", "Eco do Ator de Nô (fé)", "start"),

            // O que o jogador decidiu em cada linha: um nó por desfecho (as flags ficam para o duelo).
            Lore("decision.a.calm", "A lâmina vai ao polidor", "line_a.forged"),
            Lore("decision.a.haste", "A lâmina vai ao samurai", "line_a.forged"),
            Lore("decision.b.shelter", "O náufrago é abrigado", "line_b.lit"),
            Lore("decision.b.hand", "O náufrago é entregue", "line_b.lit"),
            Lore("decision.c.both", "Dois caminhos", "line_c.purified"),
            Lore("decision.c.miko", "O caminho da Miko", "line_c.purified"),

            // Final
            new QuestNodeDefinition
            {
                id = "sea_torii_gate", title = "O Torii do Mar",
                requiredNodes = new[] { "hub" },
                objectiveText = "Mostre um dos objetos ao Torii do Mar, na ponta da península ao sul.",
                hintVague = "O Torii do Mar abre a ponte para quem traz um objeto do mito. Um só já basta.",
                hintDirect = "Termine uma das três linhas e leve o objeto ao Torii do Mar, ao sul da vila de pescadores, " +
                             "onde começa a longa ponte.",
                unlockedContext = "O Torii do Mar reconheceu um dos objetos do mito e a ponte para a ilha se abriu. Um " +
                                  "objeto basta para atravessar; a cena do mito na rocha sagrada pede os três."
            },
            new QuestNodeDefinition
            {
                id = "summit", title = "A rocha sagrada", triggerPoiId = "japan_storm_island",
                requiredNodes = new[] { "sea_torii_gate" },
                objectiveText = "Atravesse a ponte e suba a escadaria em zigue-zague até o palco de pedra, no topo da ilha.",
                hintVague = "A ilha das tempestades fica no fim da ponte, e o palco de pedra, no alto.",
                hintDirect = "Atravesse a longa ponte até a ilha e suba a escadaria em zigue-zague até o palco, cercado " +
                             "por oito portões com tinas de saquê.",
                unlockedContext = "O jogador chegou ao palco de pedra, no topo da ilha de Susanoo, cercado por oito " +
                                  "portões com tinas de saquê. No meio há uma rocha sagrada."
            },
            new QuestNodeDefinition
            {
                id = "final_puzzle", title = "O ramo de sakaki na rocha",
                requiredNodes = new[] { "summit" },
                objectiveText = "Aperte E na rocha sagrada, a pedra com a corda de palha no fundo do palco, e monte o " +
                                "ramo de sakaki como os deuses fizeram diante da caverna.",
                hintVague = "A rocha sagrada é a grande pedra envolta na corda de palha (shimenawa), no fundo do palco.",
                hintDirect = "Reúna o espelho, a joia e o ramo, vá até a rocha sagrada e monte o ramo: fincá-lo, " +
                             "pendurar a joia nos ramos de cima e o grande espelho nos do meio.",
                unlockedContext = "O jogador montou o ramo de sakaki diante da rocha: a joia nos galhos de cima e o grande " +
                                  "espelho nos do meio, como os deuses fizeram diante da caverna. A arena se fechou no " +
                                  "palco das oito tinas, e Susanoo espera. No duelo, o que o jogador lembra do vale " +
                                  "pesa mais que a espada."
            },
            new QuestNodeDefinition
            {
                id = "battle", title = "O duelo contra Susanoo",
                requiredNodes = new[] { "final_puzzle" },
                objectiveText = "Enfrente Susanoo no palco de pedra.",
                hintVague = "Susanoo é fúria de tempestade; o que você aprendeu no vale é a sua calma.",
                hintDirect = "Use Lembrar com os três objetos e as decisões que você tomou, e Atacar com a katana.",
                unlockedContext = "O jogador venceu o duelo contra Susanoo. A tempestade parou e ele apareceu no palco."
            },
            new QuestNodeDefinition
            {
                id = "ending", title = "O sol volta",
                requiredNodes = new[] { "battle" },
                objectiveText = "Fale com Susanoo no palco de pedra.",
                hintVague = "Susanoo espera no palco, onde o duelo terminou.",
                hintDirect = "Fale com Susanoo no palco de pedra, no topo da ilha.",
                unlockedContext = "Susanoo ofereceu ao jogador a espada Kusanagi (uma fala, sem item). A tempestade passou, " +
                                  "o sol voltou e o Monte Fuji apareceu. Espelho, joia e espada são os três tesouros " +
                                  "sagrados do imperador; a tradição, bem depois, identificou o espelho e as joias da " +
                                  "caverna com dois deles. O portal no palco se abriu."
            }
        };

        /// <summary>Optional visit: reached by walking into its POI, no objective.</summary>
        private static QuestNodeDefinition Explore(string id, string title, string poi, string[] requires,
            string vague, string direct, string context) => new QuestNodeDefinition
        {
            id = id, title = title, triggerPoiId = poi, requiredNodes = requires,
            hintVague = vague, hintDirect = direct, unlockedContext = context
        };

        /// <summary>
        /// A lesson told only in dialogue, or the outcome of a decision. No objective, no child quest: it exists so
        /// Navin's journal can say what the player learned (journalText comes from <see cref="Journal"/>).
        /// </summary>
        private static QuestNodeDefinition Lore(string id, string title, string requires) => new QuestNodeDefinition
        {
            id = id, title = title, requiredNodes = new[] { requires }
        };

        /// <summary>Tracker quests: the two main ones, then the optional side quests (spec section 3).</summary>
        public static QuestDefinition[] Quests()
        {
            var quests = QuestList();
            foreach (var quest in quests)
                DialogueAuthoring.SetField(quest, "sideQuest", System.Array.IndexOf(SideQuestIds, quest.id) >= 0);
            return quests;
        }

        private static readonly string[] SideQuestIds = { "traveler", "tea", "farmer" };

        private static QuestDefinition[] QuestList() => new[]
        {
            new QuestDefinition
            {
                id = "discovery", title = "Descubra o que está acontecendo no vale",
                subQuests = new[] { Sub("ask", "Falar com alguém do vale", "vale.news") }
            },
            new QuestDefinition
            {
                id = "treasures", title = "Reúna os 3 objetos do mito e acalme Susanoo",
                subQuests = new[]
                {
                    Sub("crossroads", "O cruzamento", "hub"),
                    Sub("line_a", "Caminho do aço", "line_a.contact", "line_a.charcoal", "line_a.forged", "line_a.complete"),
                    Sub("line_b", "Caminho do mar", "line_b.contact", "line_b.lit", "line_b.complete"),
                    Sub("line_c", "Caminho da fé", "line_c.contact", "line_c.purified", "line_c.complete"),
                    Sub("torii", "O Torii do Mar", "sea_torii_gate"),
                    Sub("summit", "A rocha sagrada", "summit", "final_puzzle"),
                    Sub("duel", "O duelo", "battle"),
                    Sub("ending", "O sol volta", "ending")
                }
            },

            // Secundárias: só aparecem no diário depois do primeiro passo.
            new QuestDefinition
            {
                id = "traveler", title = "A bagagem do Viajante",
                subQuests = new[] { Sub("luggage", "Achar a trouxa do Viajante", "access_quest", "access_quest.found") }
            },
            new QuestDefinition
            {
                id = "tea", title = "Uma tigela de matcha",
                subQuests = new[] { Sub("matcha", "Aceitar o matcha", "side.tea") }
            },
            new QuestDefinition
            {
                id = "farmer", title = "O bolinho da Agricultora",
                subQuests = new[] { Sub("onigiri", "Aceitar o bolinho de arroz", "side.farmer") }
            }
        };

        private static SubQuestDefinition Sub(string id, string title, params string[] nodeIds) =>
            new SubQuestDefinition { id = id, title = title, nodeIds = nodeIds };
    }
}
