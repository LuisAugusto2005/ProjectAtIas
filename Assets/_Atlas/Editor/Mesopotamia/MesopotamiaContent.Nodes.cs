using System.Collections.Generic;
using System.Reflection;
using Atlas.Core;
using Atlas.Dialogue;

namespace Atlas.EditorTools.Mesopotamia
{
    internal static partial class MesopotamiaContent
    {
        // ---------------------------------------------------------------- Nós da fase (spec §3)

        /// <summary>
        /// Every quest node, in tree order. <c>Atlas/Mesopotamia/Setup Items</c> replaces the level's
        /// node array with this, so edit here, never in the asset.
        /// <para>
        /// objectiveText says how to REACH the node. Optional nodes (explore.*, access_quest, side.*)
        /// keep it empty on purpose: ProgressSummary lists every reachable node with an objective, and
        /// an optional visit must not read as "what to do now".
        /// </para>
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
                    SetField(node, "journalText", journal);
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

        /// <summary>
        /// What Navin says, word for word, when the node is reached (no Gemini). A blank line splits the
        /// text into consecutive bubbles.
        /// </summary>
        private static readonly Dictionary<string, string> NavigatorLines = new Dictionary<string, string>
        {
            {
                "start",
                "Ei, acordou! Estamos em Uruk, no sul da Mesopotâmia, por volta de 2700 a.C., numa cidade recriada.\n\n" +
                "A IA que cuida dela tomou a forma do rei Gilgamesh. Como na epopeia, ele perdeu o amigo Enkidu e " +
                "passou a ter medo da morte.\n\n" +
                "Então congelou tudo: os canais pararam, as tábuas se apagam e o Templo Branco ficou mudo.\n\n" +
                "Precisamos dos três pedaços da tábua de lápis-lazúli onde a história da cidade está escrita. O " +
                "portão fica logo ao norte.\n\n" +
                "Anda com WASD, segura Shift para correr, E para falar e pegar as coisas. Esc abre o menu, e eu " +
                "estou nele."
            },
            {
                "city_gate",
                "Boa! O guarda abriu o portão. Agora só falta achar os pedaços da tábua, e a cidade inteira está " +
                "à nossa frente."
            },
            {
                "hub",
                "Este é o mercado, o coração de Uruk. Há três caminhos para os pedaços: a escrita a leste, a " +
                "cevada a nordeste e o céu a oeste, em qualquer ordem.\n\n" +
                "O que a gente está fazendo agora aparece no canto da tela. Se travar, abra o menu e me pergunte."
            },
            {
                "line_a.puzzle",
                "Viu o entalhe grande? Valia 60. A gente ainda conta assim: 60 minutos numa hora, 360 graus num " +
                "círculo.\n\nEssa base 60 vem de muito longe, de contas como esta."
            },
            {
                "line_a.complete",
                "O fragmento da escrita! O Escriba voltou a gravar, e eu sinto a cidade lembrando um pouco de " +
                "si mesma."
            },
            {
                "line_b.water",
                "Ouviu? A água correndo de novo! Lembra que os canais tinham parado? Um já voltou."
            },
            {
                "line_b.complete",
                "Espera... essa lâmina não é daqui. Uma cimitarra só apareceu muitos séculos depois.\n\n" +
                "A cidade recriada está com defeito, e o defeito veio parar na sua mão."
            },
            {
                "line_c.lit",
                "O Templo Branco brilha de novo! Eu disse que ele tinha ficado mudo. Agora dá para ver o gesso " +
                "de longe, como diz a história."
            },
            {
                "line_c.complete",
                "O fragmento do céu! Cada templo conta a história do seu lado, e a tábua guarda as duas pontas."
            },
            {
                "eanna_gate",
                "O portão do Eanna abriu! Mas olha: os sinais da tábua continuam apagados, mesmo com os pedaços " +
                "juntos.\n\n" +
                "E mais um defeito: o zigurate do Eanna é bem mais novo que o rei, de cerca de 2100 a.C. Nesta " +
                "cidade recriada, o tempo está misturado."
            },
            {
                "final_puzzle",
                "A tábua acendeu! O rei fechou a arena aqui mesmo, no pátio do Eanna, e é lá que ele espera. " +
                "Vá com o que aprendeu, e eu vou com você."
            },
            {
                "ending",
                "A epopeia de Gilgamesh chegou até nós em tábuas de argila. A cópia mais completa veio da " +
                "biblioteca de Assurbanipal, em Nínive, escrita muitos séculos depois do rei.\n\n" +
                "O portal no topo do zigurate está aberto."
            }
        };

        private static QuestNodeDefinition[] NodeList() => new[]
        {
            new QuestNodeDefinition
            {
                id = "start", title = "Despertar em Uruk",
                objectiveText = "Ouça o Navin na plataforma de chegada.",
                hintVague = "O Navin está ao seu lado na plataforma.",
                hintDirect = "Fique perto do Navin e escute o que aconteceu com a cidade.",
                unlockedContext = "O jogador acordou na plataforma de chegada, fora das muralhas. Navin explicou " +
                                  "que a IA da cidade tomou a forma do rei Gilgamesh, perdeu Enkidu, tem medo da " +
                                  "morte e congelou Uruk, e pediu os 3 fragmentos da tábua de lápis-lazúli."
            },
            Explore("explore.harbor", "Porto", "uruk_harbor",
                "O porto fica ao sul da plataforma de chegada.",
                "Desça para o sul até os cais do rio.",
                "O jogador visitou o porto. Barcos de junco vedados com betume levavam grãos, tijolos e " +
                "pessoas: o rio funcionava como estrada."),
            Explore("explore.walls", "Muralhas", "uruk_walls",
                "A muralha da cidade fica logo ao norte da plataforma.",
                "Chegue perto da muralha, ao lado do portão da cidade.",
                "O jogador viu as muralhas de Uruk, feitas de tijolos de barro secos ao sol. A tradição, " +
                "e a Epopeia de Gilgamesh, dizem que foi o rei Gilgamesh quem as ergueu."),
            Explore("explore.brickworks", "Olaria", "mesopotamia_brickworks",
                "Fora das muralhas, a oeste da plataforma, há tijolos secando no chão.",
                "Vá para oeste da plataforma de chegada até a olaria.",
                "O jogador visitou a olaria: tijolos de barro secando ao sol. A Mesopotâmia tinha pouca " +
                "pedra e pouca madeira, então se construía com barro."),
            Explore("explore.date_palms", "Tamareiras", "mesopotamia_date_palms",
                "Há palmeiras fora das muralhas, a leste da plataforma de chegada.",
                "Vá para leste da plataforma de chegada até as tamareiras.",
                "O jogador visitou as tamareiras. As tâmaras eram um alimento doce e fácil de guardar, e " +
                "das folhas e do tronco se faziam cestos, esteiras, cordas e vigas."),
            // O Barqueiro: começa quando o guarda manda procurá-lo, termina com o barco vedado e a resposta contada.
            new QuestNodeDefinition
            {
                id = "access_quest", title = "O barco do Barqueiro",
                requiredNodes = new[] { "start" },
                hintVague = "O Barqueiro fica no porto, ao sul da plataforma de chegada.",
                hintDirect = "Desça até o porto, ao sul, e fale com o Barqueiro no cais.",
                unlockedContext = "O jogador não soube responder ao Guarda do Portão e foi mandado ao " +
                                  "Barqueiro, no porto. O barco de junco dele está vazando e precisa de " +
                                  "betume; o pote ficou no cais."
            },
            new QuestNodeDefinition
            {
                id = "access_quest.sealed", title = "Barco vedado",
                requiredNodes = new[] { "access_quest" },
                removesItems = new[] { "item.bitumen" },
                objectiveText = "Leve o pote de betume do cais ao Barqueiro.",
                hintVague = "O betume fica numa ponta do cais, no porto, ao sul da plataforma de chegada.",
                hintDirect = "Pegue o pote de betume na ponta do cais e entregue ao Barqueiro, que fica no " +
                             "mesmo porto.",
                unlockedContext = "O jogador levou o betume ao Barqueiro, que vedou o barco de junco e contou a " +
                                  "resposta da pergunta do guarda: a muralha é de tijolos de barro secos ao sol, " +
                                  "e a tradição diz que foi Gilgamesh quem a ergueu."
            },
            new QuestNodeDefinition
            {
                id = "city_gate", title = "Portão da cidade",
                requiredNodes = new[] { "start" },
                objectiveText = "Responda à pergunta do Guarda do Portão para entrar na cidade.",
                hintVague = "O guarda gosta de quem conhece a cidade. Antes de responder, vale olhar a " +
                            "muralha, a olaria e o porto.",
                hintDirect = "A pergunta é sobre a muralha: de que ela é feita e quem a ergueu, segundo a " +
                             "tradição. A muralha e a olaria contam isso; se errar, o Barqueiro do porto ajuda.",
                unlockedContext = "O jogador respondeu certo ao Guarda do Portão: a muralha é de tijolos de " +
                                  "barro secos ao sol, e a tradição diz que foi Gilgamesh quem a ergueu. O " +
                                  "portão da cidade se abriu."
            },
            new QuestNodeDefinition
            {
                id = "hub", title = "Mercado", triggerPoiId = "mesopotamia_market",
                requiredNodes = new[] { "city_gate" },
                objectiveText = "Atravesse o portão e chegue ao mercado, no centro da cidade.",
                hintVague = "O mercado fica logo depois do portão da cidade.",
                hintDirect = "Passe pelo portão da cidade e siga em frente até o poço do mercado.",
                unlockedContext = "O jogador chegou ao mercado, o centro da cidade. Há três caminhos para os " +
                                  "fragmentos, em qualquer ordem: a escrita, com o Escriba na Casa das Tábuas " +
                                  "(leste); a cevada, com o Agricultor nos campos (nordeste); e o céu, com o " +
                                  "Sacerdote de Anu no Templo Branco (oeste). O Mercador mostra pedras e metais " +
                                  "trazidos de terras distantes."
            },

            // Linha A · Escrita
            new QuestNodeDefinition
            {
                id = "line_a.contact", title = "Caminho da escrita", lineId = "line_a",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com o Escriba na Casa das Tábuas, a leste do mercado.",
                hintVague = "O Escriba trabalha na Casa das Tábuas, a leste do mercado.",
                hintDirect = "Siga para leste a partir do mercado, perto dos canais da cidade, e procure a " +
                             "mesa do escriba.",
                unlockedContext = "O Escriba contou que as tábuas da Casa das Tábuas estão ficando lisas: a " +
                                  "escrita está sumindo. Para refazer um recibo ele precisa de argila fresca, " +
                                  "que se tira na margem do canal da cidade, a nordeste dali."
            },
            new QuestNodeDefinition
            {
                id = "line_a.clay", title = "Argila fresca", lineId = "line_a",
                requiredNodes = new[] { "line_a.contact" },
                removesItems = new[] { "item.clay" },
                objectiveText = "Traga argila fresca da margem do canal para a mesa do Escriba.",
                hintVague = "Argila boa se forma onde a água encosta na terra, e há um canal a nordeste da " +
                            "Casa das Tábuas.",
                hintDirect = "Pegue argila na margem do canal da cidade, a nordeste da Casa das Tábuas, e " +
                             "entregue na mesa do Escriba.",
                unlockedContext = "O jogador trouxe argila fresca para a mesa do Escriba. Agora falta refazer " +
                                  "o recibo de rações na tábua nova, com os sinais de contar."
            },
            new QuestNodeDefinition
            {
                id = "line_a.puzzle", title = "O recibo de rações", lineId = "line_a",
                requiredNodes = new[] { "line_a.clay" },
                objectiveText = "Refaça o recibo de rações na tábua da mesa do Escriba.",
                hintVague = "Os números antigos eram marcas apertadas na argila, e cada forma valia uma " +
                            "quantidade diferente.",
                hintDirect = "Some as marcas até chegar ao número pedido: o entalhe pequeno vale 1, o " +
                             "círculo vale 10 e o entalhe grande vale 60.",
                unlockedContext = "O jogador refez o recibo de rações com a escrita mais antiga de Uruk, a " +
                                  "protocuneiforme: as tábuas mais antigas dessa escrita, de cerca de 3300 a " +
                                  "2900 a.C., foram achadas no Eanna, e ela nasceu para fazer contas. Para " +
                                  "contar coisas, o entalhe pequeno valia 1, o círculo 10 e " +
                                  "o entalhe grande 60. A base 60 sobrevive até hoje nos minutos e nos graus. " +
                                  "Agora o Escriba precisa decidir o que escrever na tábua."
            },
            new QuestNodeDefinition
            {
                id = "line_a.complete", title = "Fragmento da escrita", lineId = "line_a",
                requiredNodes = new[] { "line_a.puzzle" },
                grantsItems = new[] { "fragment_a" },
                objectiveText = "Ajude o Escriba a decidir o que gravar na tábua.",
                hintVague = "O rei mandou escrever uma coisa; o ofício do Escriba é registrar o que aconteceu.",
                hintDirect = "Fale com o Escriba e escolha o que ele grava: a verdade ou a ordem do rei.",
                unlockedContext = "O jogador decidiu o que o Escriba gravou: a verdade ou a ordem do rei de " +
                                  "que ele nunca vai morrer (veja as decisões). O Escriba entregou o Fragmento " +
                                  "da escrita, o pedaço esquerdo da tábua de lápis-lazúli."
            },

            // Linha B · Cevada
            new QuestNodeDefinition
            {
                id = "line_b.contact", title = "Caminho da cevada", lineId = "line_b",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com o Agricultor nos campos de cevada, a nordeste.",
                hintVague = "Os campos de cevada ficam a nordeste, depois dos canais.",
                hintDirect = "Saia do mercado para nordeste e siga o canal de irrigação até os campos; o " +
                             "Agricultor fica perto das comportas.",
                unlockedContext = "O Agricultor contou que a água parou e a cevada está secando. As comportas " +
                                  "do canal estão entupidas de lama, e é preciso um balde para tirá-la. Na " +
                                  "aldeia de junco, a oeste, emprestam baldes de junco vedados com betume."
            },
            new QuestNodeDefinition
            {
                id = "line_b.water", title = "A água volta", lineId = "line_b",
                requiredNodes = new[] { "line_b.contact" },
                removesItems = new[] { "item.bucket" },
                objectiveText = "Traga um balde da aldeia de junco e abra o canal na ordem: a cabeceira, " +
                                "o shaduf e a comporta dos campos.",
                hintVague = "Quem vive na beira do rio sempre tem um balde. A aldeia de junco fica a oeste. " +
                            "E uma comporta só cede quando já há água do lado dela.",
                hintDirect = "Pegue o balde de junco na aldeia de junco, a oeste. No canal, comece pela " +
                             "comporta da cabeceira, perto do rio; depois levante o shaduf; só então a " +
                             "comporta dos campos cede. Fora dessa ordem a prancha não se mexe.",
                unlockedContext = "O jogador abriu a cabeceira, levantou o shaduf e destravou a comporta dos " +
                                  "campos, nessa ordem, e a água voltou a correr para a cevada. A comporta da " +
                                  "aldeia de junco fica de lado, fora da ordem, e é sobre ela que o Agricultor " +
                                  "precisa decidir."
            },
            new QuestNodeDefinition
            {
                id = "line_b.complete", title = "Fragmento da cevada", lineId = "line_b",
                requiredNodes = new[] { "line_b.water" },
                grantsItems = new[] { "fragment_b", "item.scimitar" },
                objectiveText = "Ajude o Agricultor a decidir para onde vai a água.",
                hintVague = "A água ainda é pouca, e a aldeia de junco que emprestou o balde também está seca.",
                hintDirect = "Fale com o Agricultor e escolha: primeiro os campos da cidade ou dividir com a " +
                             "aldeia de junco.",
                unlockedContext = "O Agricultor contou que, na epopeia, Enkidu, criado entre os animais, passa " +
                                  "a viver entre as pessoas quando os pastores lhe dão pão e cerveja, os dois " +
                                  "feitos de cevada. O jogador decidiu se a água seria dividida com a aldeia de " +
                                  "junco (veja as decisões). O Agricultor entregou o Fragmento da cevada e uma " +
                                  "lâmina estranha, longa demais para a colheita: a cimitarra, que veio de " +
                                  "muitos séculos depois, um defeito da cidade recriada."
            },

            // Linha C · Céu
            new QuestNodeDefinition
            {
                id = "line_c.contact", title = "Caminho do céu", lineId = "line_c",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com o Sacerdote de Anu no terraço do Templo Branco, a oeste.",
                hintVague = "O Templo Branco fica no alto do Distrito de Anu, a oeste.",
                hintDirect = "Vá para oeste, passe pela aldeia de junco e suba o terraço do Distrito de Anu.",
                unlockedContext = "O Sacerdote de Anu contou que o fogo do Templo Branco apagou. Ele contou, " +
                                  "sem luta, que Anu enviou o Touro do Céu contra Gilgamesh a pedido de Inanna, " +
                                  "e culpa o santuário de Inanna. O único fogo vivo da cidade queima no " +
                                  "braseiro diante do portão do Eanna, ao lado do Guarda do Eanna."
            },
            new QuestNodeDefinition
            {
                id = "line_c.lit", title = "O fogo de Anu", lineId = "line_c",
                requiredNodes = new[] { "line_c.contact" },
                setsFlags = new[] { "fogo_aceso" },
                removesItems = new[] { "item.eanna_ember" },
                objectiveText = "Leve brasas do braseiro diante do portão do Eanna até o altar do Templo " +
                                "Branco, sem correr.",
                hintVague = "O único fogo vivo da cidade queima diante do portão do Eanna.",
                hintDirect = "Encha o pote no braseiro ao lado do Guarda do Eanna, volte andando ao terraço e " +
                             "despeje as brasas no altar de Anu.",
                unlockedContext = "O jogador reacendeu o altar de Anu com brasas do braseiro do Eanna, e o " +
                                  "Templo Branco voltou a brilhar. Agora o Sacerdote espera que o jogador " +
                                  "aceite a versão dele sobre o Touro do Céu."
            },
            new QuestNodeDefinition
            {
                id = "line_c.complete", title = "Fragmento do céu", lineId = "line_c",
                requiredNodes = new[] { "line_c.lit" },
                grantsItems = new[] { "fragment_c" },
                objectiveText = "Responda ao Sacerdote de Anu sobre a versão dele do Touro do Céu.",
                hintVague = "Um mito pode ter mais de uma versão. A Sacerdotisa de Inanna fica diante do " +
                            "portão do Eanna.",
                hintDirect = "Se quiser ouvir os dois lados, fale com a Sacerdotisa diante do portão do Eanna " +
                             "antes de responder ao Sacerdote.",
                unlockedContext = "O jogador respondeu ao Sacerdote de Anu: aceitou a versão dele ou contou " +
                                  "que ouviu também a Sacerdotisa (veja as decisões). O Sacerdote entregou o " +
                                  "Fragmento do céu, o pedaço direito da tábua. Um mito pode ter mais de uma " +
                                  "versão: cada templo conta a história do lado do seu deus."
            },

            // Side quests: opcionais, sem objectiveText (ver o resumo acima)
            new QuestNodeDefinition
            {
                id = "side.apprentice", title = "A lição do Aprendiz",
                requiredNodes = new[] { "hub" },
                hintVague = "Na Casa das Tábuas há alguém aprendendo a escrever.",
                hintDirect = "Fale com o Aprendiz de Escriba, sentado na Casa das Tábuas, a leste do mercado.",
                unlockedContext = "O Aprendiz de Escriba mostrou como se aprende a escrever: os alunos estudam " +
                                  "por anos, copiando sinais na argila. Contou que algumas das tábuas escritas " +
                                  "mais antigas do mundo foram achadas no Eanna, e que a escrita começou para " +
                                  "registrar contas, como entregas de cevada e animais."
            },
            new QuestNodeDefinition
            {
                id = "side.brickworks", title = "Um tijolo da olaria",
                requiredNodes = new[] { "start" },
                grantsItems = new[] { "item.brick" },
                hintVague = "Fora das muralhas, a oeste, há uma olaria com tijolos secando.",
                hintDirect = "Vá à olaria, a oeste da plataforma de chegada, e use a forma de tijolo.",
                unlockedContext = "O jogador moldou um tijolo de barro na olaria e o deixou secar ao sol. " +
                                  "Tijolo seco ao sol era o material mais comum de Uruk."
            },
            new QuestNodeDefinition
            {
                id = "side.residents", title = "Tâmaras de uma moradora",
                requiredNodes = new[] { "hub" },
                grantsItems = new[] { "item.dates" },
                hintVague = "Os moradores perto do mercado conhecem o dia a dia da cidade.",
                hintDirect = "Fale com a moradora ao lado do mercado; ela tem tâmaras para dar.",
                unlockedContext = "Uma moradora deu tâmaras ao jogador. Tâmaras eram doces, nutritivas e " +
                                  "fáceis de guardar."
            },
            new QuestNodeDefinition
            {
                id = "side.merchant.accept", title = "O recado do Mercador",
                requiredNodes = new[] { "hub" },
                hintVague = "O Mercador, no mercado, parece precisar de alguém com pernas mais novas.",
                hintDirect = "Fale com o Mercador, no mercado, e ofereça ajuda.",
                unlockedContext = "O Mercador pediu um favor: levar um jarro d'água ao Guarda do Portão, que " +
                                  "está no sol desde cedo e guarda um selo cilíndrico dele."
            },
            new QuestNodeDefinition
            {
                id = "side.merchant", title = "O selo do Mercador",
                requiredNodes = new[] { "side.merchant.accept" },
                removesItems = new[] { "item.water_jar" },
                grantsItems = new[] { "item.cylinder_seal" },
                objectiveText = "Leve o jarro d'água do Mercador ao Guarda do Portão.",
                hintVague = "O jarro d'água é do Mercador, no mercado. Quem espera por ele está no portão.",
                hintDirect = "Pegue o jarro com o Mercador e leve ao Guarda do Portão, ao sul do mercado.",
                unlockedContext = "O jogador levou o jarro d'água ao Guarda do Portão, que entregou o selo " +
                                  "cilíndrico do Mercador. O selo é um objeto pequeno, de pedra gravada, usado " +
                                  "para assinar na argila."
            },

            // Lições contadas só em conversa: um nó cada, alcançado pela fala que as conta (sem objetivo).
            Lore("lore.boats", "O rio e os barcos", "start"),
            Lore("lore.lapis", "A pedra azul", "hub"),
            Lore("lore.silver", "Prata na balança", "hub"),
            Lore("lore.daily_barley", "Cevada de cada dia", "hub"),
            Lore("lore.writing_use", "Para que se escrevia", "hub"),
            Lore("lore.barley_canals", "Canais e cevada", "hub"),
            Lore("lore.enkidu_bread", "Enkidu e o pão", "line_b.water"),
            Lore("lore.white_temple", "O Templo Branco", "hub"),
            Lore("lore.inanna", "Inanna e os cones", "hub"),
            Lore("lore.ziggurat", "O zigurate", "hub"),
            Lore("line_c.priestess", "A versão da Sacerdotisa", "line_c.contact"),

            // Marcadores de eco: "esta fala já foi dita". Sem objetivo e sem diário (ver Echo em Talk.cs).
            Lore("echo.resident.a", "Eco da moradora (escrita)", "start"),
            Lore("echo.resident.b", "Eco da moradora (água)", "start"),
            Lore("echo.resident.c", "Eco da moradora (céu)", "start"),
            Lore("echo.merchant.b", "Eco do Mercador (água)", "start"),
            Lore("echo.apprentice.a", "Eco do Aprendiz (escrita)", "start"),
            Lore("echo.priest.c", "Eco do Sacerdote (céu)", "start"),
            Lore("echo.priestess.c", "Eco da Sacerdotisa (céu)", "start"),

            // O que o jogador decidiu em cada linha: um nó por desfecho (as flags continuam, para o duelo).
            Lore("decision.a.truth", "A tábua diz a verdade", "line_a.puzzle"),
            Lore("decision.a.order", "A tábua diz a ordem do rei", "line_a.puzzle"),
            Lore("decision.b.share", "A água é dividida", "line_b.water"),
            Lore("decision.b.city", "A cidade bebe primeiro", "line_b.water"),
            Lore("decision.c.both", "Dois lados do mito", "line_c.lit"),
            Lore("decision.c.priest", "A versão de Anu", "line_c.lit"),

            // Final
            new QuestNodeDefinition
            {
                id = "eanna_gate", title = "Portão do Eanna",
                requiredNodes = new[] { "line_a.complete", "line_b.complete", "line_c.complete" },
                objectiveText = "Leve os três fragmentos ao Guarda do Eanna, ao norte do mercado.",
                hintVague = "O Eanna, ao norte do mercado, só abre para quem traz a tábua inteira.",
                hintDirect = "Fale com o Guarda do Eanna, diante do portão do santuário, com os três fragmentos.",
                unlockedContext = "O Guarda do Eanna juntou os três fragmentos: a tábua de lápis-lazúli quase " +
                                  "completa abriu o portão do santuário de Inanna. A Sacerdotisa entrou no pátio."
            },
            new QuestNodeDefinition
            {
                id = "courtyard", title = "Pátio do Eanna",
                requiredNodes = new[] { "eanna_gate" },
                objectiveText = "Fale com a Sacerdotisa no pátio do Eanna.",
                hintVague = "A Sacerdotisa entrou no pátio do Eanna.",
                hintDirect = "Atravesse o portão do Eanna e fale com a Sacerdotisa no pátio.",
                unlockedContext = "A Sacerdotisa contou que, depois de perder Enkidu, Gilgamesh foi procurar " +
                                  "Utnapishtim, o sobrevivente do dilúvio, para escapar da morte, e não " +
                                  "conseguiu. No pátio há um mosaico de cones de argila incompleto, com as " +
                                  "pontas em vermelho, preto e branco."
            },
            new QuestNodeDefinition
            {
                id = "final_puzzle", title = "Mosaico de cones",
                requiredNodes = new[] { "courtyard" },
                objectiveText = "Complete o mosaico de cones no pátio do Eanna.",
                hintVague = "Os cones formam um desenho que se repete; siga o padrão.",
                hintDirect = "Olhe as fileiras completas do mosaico e preencha cada buraco com a cor que " +
                             "continua o zigue-zague.",
                unlockedContext = "O jogador completou o mosaico de cones e a tábua ficou inteira. Gilgamesh " +
                                  "fechou a arena para um duelo de memória. No duelo, o Medo do rei cai pouco " +
                                  "com a cimitarra e muito com os fragmentos (Lembrar); tâmaras, tijolo e selo " +
                                  "são itens de apoio. Entre as fases, o rei faz perguntas sobre Uruk."
            },
            new QuestNodeDefinition
            {
                id = "battle", title = "Duelo de memória",
                requiredNodes = new[] { "final_puzzle" },
                objectiveText = "Vença o duelo de memória contra Gilgamesh na arena.",
                hintVague = "O rei tem medo de ser esquecido; o que você aprendeu em Uruk é a sua força.",
                hintDirect = "Use Lembrar com os fragmentos e responda às perguntas do rei com o que a cidade " +
                             "te contou.",
                unlockedContext = "O jogador venceu o duelo de memória contra Gilgamesh. O rei e o Barqueiro " +
                                  "subiram ao topo do zigurate, ao lado do portal."
            },
            new QuestNodeDefinition
            {
                id = "ending", title = "O convite do rei",
                requiredNodes = new[] { "battle" },
                objectiveText = "Suba ao topo do zigurate e fale com Gilgamesh.",
                hintVague = "Gilgamesh e o Barqueiro esperam no alto do zigurate.",
                hintDirect = "Suba as escadarias do zigurate do Eanna até o topo, ao lado do portal, e fale com " +
                             "Gilgamesh.",
                unlockedContext = "No topo do zigurate, Gilgamesh apontou a muralha e convidou o Barqueiro a ir " +
                                  "até ela, subir e olhar os tijolos, os jardins e a cidade, como no fim da " +
                                  "epopeia, e guardou a tábua na sua caixa. " +
                                  "A imortalidade do rei é a cidade, sua escrita e seu povo. A epopeia chegou " +
                                  "até nós em tábuas de argila; a cópia mais completa veio da biblioteca de " +
                                  "Assurbanipal, em Nínive. O jogo usou a época do rei como cenário e a " +
                                  "epopeia como enredo. O portal no topo do zigurate se abriu."
            }
        };

        /// <summary>Optional visit outside the walls: reached by walking into its POI, no objective.</summary>
        private static QuestNodeDefinition Explore(string id, string title, string poi, string vague,
            string direct, string context) => new QuestNodeDefinition
        {
            id = id, title = title, triggerPoiId = poi,
            requiredNodes = new[] { "start" },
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

        /// <summary>Tracker quests. Entrance, the three lines, the tablet, then the optional side quests.</summary>
        public static QuestDefinition[] Quests()
        {
            var quests = QuestList();
            foreach (var quest in quests)
                SetField(quest, "sideQuest", System.Array.IndexOf(SideQuestIds, quest.id) >= 0);
            return quests;
        }

        private static readonly string[] SideQuestIds = { "merchant", "boatman", "apprentice", "brickworks", "residents" };

        private static QuestDefinition[] QuestList() => new[]
        {
            new QuestDefinition
            {
                id = "entrance", title = "A cidade de Uruk",
                subQuests = new[]
                {
                    Sub("gate", "O portão da cidade", "city_gate"),
                    Sub("market", "O mercado", "hub")
                }
            },
            new QuestDefinition
            {
                id = "fragments", title = "Os três fragmentos",
                subQuests = new[]
                {
                    Sub("line_a", "Caminho da escrita", "line_a.contact", "line_a.clay", "line_a.puzzle", "line_a.complete"),
                    Sub("line_b", "Caminho da cevada", "line_b.contact", "line_b.water", "line_b.complete"),
                    Sub("line_c", "Caminho do céu", "line_c.contact", "line_c.lit", "line_c.complete")
                }
            },
            new QuestDefinition
            {
                id = "tablet", title = "A tábua de lápis-lazúli",
                subQuests = new[]
                {
                    Sub("eanna", "O portão do Eanna", "eanna_gate"),
                    Sub("courtyard", "O pátio do Eanna", "courtyard", "final_puzzle"),
                    Sub("duel", "O duelo", "battle"),
                    Sub("invitation", "O convite do rei", "ending")
                }
            },

            // Secundárias: só aparecem no diário depois do primeiro passo. As de um passo só vão direto às concluídas.
            new QuestDefinition
            {
                id = "boatman", title = "O barco do Barqueiro",
                subQuests = new[] { Sub("sealed", "Vedar o barco", "access_quest", "access_quest.sealed") }
            },
            new QuestDefinition
            {
                id = "merchant", title = "O recado do Mercador",
                subQuests = new[] { Sub("delivery", "Levar o jarro d'água", "side.merchant.accept", "side.merchant") }
            },
            new QuestDefinition
            {
                id = "apprentice", title = "A lição do Aprendiz",
                subQuests = new[] { Sub("lesson", "Conversar com o Aprendiz", "side.apprentice") }
            },
            new QuestDefinition
            {
                id = "brickworks", title = "Um tijolo da olaria",
                subQuests = new[] { Sub("brick", "Moldar um tijolo", "side.brickworks") }
            },
            new QuestDefinition
            {
                id = "residents", title = "Tâmaras de uma moradora",
                subQuests = new[] { Sub("dates", "Aceitar as tâmaras", "side.residents") }
            }
        };

        /// <summary>
        /// Writes a field by name (kept from the parallel-branch phase). A missing field is an error, so a
        /// rename in runtime code can never silently drop content.
        /// </summary>
        internal static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (field == null)
                throw new System.MissingFieldException(target.GetType().Name, name);
            field.SetValue(target, value);
        }

        private static SubQuestDefinition Sub(string id, string title, params string[] nodeIds) =>
            new SubQuestDefinition { id = id, title = title, nodeIds = nodeIds };
    }
}
