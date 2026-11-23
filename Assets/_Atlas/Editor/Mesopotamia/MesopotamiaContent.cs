using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Textos dos Pontos de Interesse (fatos reais que o Navegador reformula) e diálogos dos NPCs.
    /// POIs: só usados para CRIAR os assets na primeira vez; depois edite direto em Assets/_Atlas/Environment/Mesopotamia/POI.
    /// Diálogos: ESTE arquivo é a fonte. "Build Map" e "Atlas/Mesopotamia/Update NPC Dialogues" copiam daqui para os assets
    /// (edições feitas no Inspector seriam sobrescritas, então edite aqui).
    /// </summary>
    internal static class MesopotamiaContent
    {
        internal sealed class PoiInfo
        {
            public string Id;
            public string Name;
            public string Facts;
            public string Fallback;
        }

        public static readonly PoiInfo Ziggurat = new PoiInfo
        {
            Id = "mesopotamia_ziggurat",
            Name = "Grande Zigurate",
            Facts =
                "Zigurates eram grandes torres em degraus construídas nas cidades da antiga Mesopotâmia.\n" +
                "O núcleo era de tijolos de barro secos ao sol, e a parte de fora era revestida de tijolos cozidos, mais resistentes à chuva.\n" +
                "No topo ficava um templo dedicado ao deus da cidade.\n" +
                "Zigurates não eram tumbas: faziam parte do complexo do templo.\n" +
                "O Grande Zigurate de Ur foi construído por volta de 2100 a.C., no reinado de Ur-Nammu, e era dedicado ao deus da lua Nanna.",
            Fallback = "Olha só o zigurate! Uma torre de degraus feita de tijolos de barro, com um templo lá no topo para o deus da cidade."
        };

        public static readonly PoiInfo River = new PoiInfo
        {
            Id = "mesopotamia_euphrates",
            Name = "Rio Eufrates",
            Facts =
                "A Mesopotâmia ficava entre dois grandes rios: o Tigre e o Eufrates.\n" +
                "O nome Mesopotâmia vem do grego e significa terra entre rios.\n" +
                "As cheias dos rios aconteciam na primavera e podiam ser fortes e imprevisíveis.\n" +
                "Os rios funcionavam como estradas: barcos levavam grãos, tijolos e pessoas.\n" +
                "O quffa era um barco redondo de junco ou vime trançado, vedado com betume.",
            Fallback = "Este é o rio Eufrates! Mesopotâmia quer dizer terra entre rios, e era essa água que mantinha as cidades vivas."
        };

        public static readonly PoiInfo Irrigation = new PoiInfo
        {
            Id = "mesopotamia_irrigation",
            Name = "Canais e Campos de Cevada",
            Facts =
                "No sul da Mesopotâmia chovia pouco, então a agricultura dependia da irrigação.\n" +
                "Os agricultores cavavam canais para levar a água dos rios até os campos.\n" +
                "Os canais precisavam ser limpos com frequência, porque acumulavam lama.\n" +
                "A cevada era o principal cereal, porque tolera o solo salgado melhor do que o trigo.\n" +
                "Com a cevada se fazia pão e cerveja, e ela também era usada para pagar trabalhadores.\n" +
                "O shaduf, uma vara com um balde numa ponta e um contrapeso na outra, ajudava a erguer a água.",
            Fallback = "Esses canais levam a água do rio até os campos de cevada. Sem irrigação, quase nada cresceria aqui!"
        };

        public static readonly PoiInfo Market = new PoiInfo
        {
            Id = "mesopotamia_market",
            Name = "Mercado",
            Facts =
                "A Mesopotâmia tinha solo fértil, mas pouca pedra, madeira e metal.\n" +
                "Por isso trocava cereais e tecidos por cobre, madeira e pedras preciosas de outras regiões.\n" +
                "O lápis-lazúli, uma pedra azul muito valorizada, vinha das montanhas do atual Afeganistão.\n" +
                "Nos negócios maiores a prata era pesada numa balança; o siclo era uma medida de peso, não uma moeda.\n" +
                "Moedas só surgiram muitos séculos depois.",
            Fallback = "Bem-vindo ao mercado! Aqui se trocava cevada, tecidos e cerâmica por coisas que vinham de muito longe."
        };

        public static readonly PoiInfo Writing = new PoiInfo
        {
            Id = "mesopotamia_writing",
            Name = "Casa das Tábuas",
            Facts =
                "A escrita cuneiforme surgiu na Suméria, no sul da Mesopotâmia, por volta de 3200 a.C.\n" +
                "Os escribas pressionavam um junco cortado em placas de argila mole, formando marcas em forma de cunha.\n" +
                "O nome cuneiforme vem do latim cuneus, que significa cunha.\n" +
                "No começo, a escrita servia principalmente para registrar contas, como entregas de cevada e animais.\n" +
                "Os escribas estudavam por anos numa escola chamada edubba, a casa das tábuas.",
            Fallback = "Aqui os escribas aprendiam a escrever! Eles marcavam a argila com um junco, criando a escrita cuneiforme."
        };

        public static readonly PoiInfo ReedHouse = new PoiInfo
        {
            Id = "mesopotamia_reed_house",
            Name = "Casa de Junco",
            Facts =
                "Nos pântanos do sul da Mesopotâmia, as pessoas construíam com o junco que crescia na beira da água.\n" +
                "Feixes de junco eram amarrados e curvados em arcos, formando um teto arredondado.\n" +
                "Construções de junco aparecem em selos e esculturas sumérias de milhares de anos atrás.\n" +
                "Os árabes dos pântanos do Iraque ainda constroem casas assim, chamadas mudhif.",
            Fallback = "Uma casa feita só de junco! Os feixes são curvados em arcos. Esse jeito de construir existe há milhares de anos."
        };

        public static readonly PoiInfo DatePalms = new PoiInfo
        {
            Id = "mesopotamia_date_palms",
            Name = "Tamareiras",
            Facts =
                "A tamareira era uma das plantas mais importantes da Mesopotâmia.\n" +
                "As tâmaras eram um alimento doce e nutritivo, fácil de guardar.\n" +
                "As palmeiras cresciam bem perto dos rios e canais, e sua sombra protegia outras plantas do sol forte.\n" +
                "Do tronco e das folhas se faziam vigas, cestos, esteiras e cordas.",
            Fallback = "Essas são tamareiras! As tâmaras eram doces e fáceis de guardar, e das folhas se faziam cestos e esteiras."
        };

        public static readonly PoiInfo Houses = new PoiInfo
        {
            Id = "mesopotamia_houses",
            Name = "Casas de Tijolo de Barro",
            Facts =
                "A maioria das casas era feita de tijolos de barro secos ao sol, um material barato e fácil de produzir.\n" +
                "As paredes grossas ajudavam a manter o interior mais fresco no calor.\n" +
                "Muitas casas tinham um pátio interno e poucas janelas voltadas para a rua.\n" +
                "Os telhados eram planos e podiam ser usados como espaço extra, por exemplo para dormir nas noites quentes.",
            Fallback = "As casas eram de tijolos de barro secos ao sol. As paredes grossas guardavam o frescor, e o telhado plano também era usado."
        };

        // ---------------------------------------------------------------- Uruk

        public static readonly PoiInfo UrukWalls = new PoiInfo
        {
            Id = "uruk_walls",
            Name = "Muralhas de Uruk",
            Facts =
                "Uruk foi uma das maiores cidades do mundo antigo, com cerca de 6 km² e dezenas de milhares de habitantes.\n" +
                "A muralha da cidade tinha cerca de 9 quilômetros de comprimento.\n" +
                "Na Epopeia de Gilgamesh, um dos textos literários mais antigos que se conhece, as muralhas de Uruk são atribuídas ao rei Gilgamesh.\n" +
                "Gilgamesh provavelmente foi um rei de verdade de Uruk, por volta de 2700 a.C., que depois virou herói de lendas.",
            Fallback = "Bem-vindo a Uruk! Uma das maiores cidades do mundo antigo, cercada por uma muralha de quase 9 quilômetros."
        };

        public static readonly PoiInfo Harbor = new PoiInfo
        {
            Id = "uruk_harbor",
            Name = "Porto de Uruk",
            Facts =
                "Na Antiguidade, o rio Eufrates e seus canais passavam junto de Uruk.\n" +
                "Barcos traziam e levavam grãos, tecidos, cerâmica, tijolos e pessoas.\n" +
                "Hoje as ruínas de Uruk ficam no deserto, longe do rio, porque o curso do Eufrates mudou ao longo dos séculos.\n" +
                "O lugar das ruínas é conhecido hoje como Warka, no sul do Iraque.",
            Fallback = "Este é o porto de Uruk. Hoje as ruínas ficam no deserto, porque o rio Eufrates mudou de lugar com o tempo!"
        };

        public static readonly PoiInfo CityCanals = new PoiInfo
        {
            Id = "uruk_canals",
            Name = "Canais da Cidade",
            Facts =
                "Uruk era cortada por canais que traziam a água do Eufrates para dentro da cidade.\n" +
                "Os canais serviam para transporte, para regar jardins e para levar água aos bairros.\n" +
                "Pesquisas com magnetômetros, feitas no começo dos anos 2000, encontraram vestígios desses canais sob a areia.\n" +
                "Por isso Uruk já foi comparada a uma Veneza no deserto.",
            Fallback = "Um canal dentro da cidade! Uruk tinha tantos canais que já foi comparada a uma Veneza no deserto."
        };

        public static readonly PoiInfo Eanna = new PoiInfo
        {
            Id = "uruk_eanna",
            Name = "Eanna, Santuário de Inanna",
            Facts =
                "Eanna, que significa casa do céu, era o grande santuário da deusa Inanna, deusa do amor e da guerra.\n" +
                "Seus templos foram reconstruídos muitas vezes ao longo de milhares de anos.\n" +
                "Algumas paredes eram decoradas com mosaicos de cones de argila, com as pontas pintadas de vermelho, preto e branco.\n" +
                "No Eanna, arqueólogos encontraram algumas das tábuas escritas mais antigas do mundo, de cerca de 3300 a 3100 a.C.\n" +
                "O zigurate do Eanna foi construído bem depois, por volta de 2100 a.C., pelo rei Ur-Nammu.",
            Fallback = "Este é o Eanna, o santuário da deusa Inanna. Repare nos mosaicos feitos de milhares de cones de argila coloridos!"
        };

        public static readonly PoiInfo WhiteTemple = new PoiInfo
        {
            Id = "uruk_white_temple",
            Name = "Templo Branco",
            Facts =
                "O Templo Branco ficava no alto do zigurate de Anu, o deus do céu.\n" +
                "Foi construído por volta de 3500 a 3000 a.C., bem antes do zigurate do Eanna.\n" +
                "Suas paredes eram cobertas de gesso branco, por isso ele brilhava ao sol e podia ser visto de longe.\n" +
                "As paredes tinham reentrâncias e saliências, um estilo típico dos templos sumérios.",
            Fallback = "Lá no alto está o Templo Branco, dedicado a Anu, o deus do céu. O gesso branco fazia ele brilhar de longe!"
        };

        public static readonly PoiInfo UrukZiggurat = new PoiInfo
        {
            Id = "uruk_ziggurat",
            Name = "Zigurate do Eanna",
            Facts =
                "Zigurates eram grandes torres em degraus feitas de tijolos de barro.\n" +
                "O núcleo era de tijolos secos ao sol, e a parte de fora era revestida de tijolos cozidos, mais resistentes à chuva.\n" +
                "No topo ficava um templo.\n" +
                "Zigurates não eram tumbas: faziam parte do complexo do templo.\n" +
                "O zigurate do Eanna, em Uruk, foi construído pelo rei Ur-Nammu por volta de 2100 a.C.",
            Fallback = "Olha o zigurate do Eanna! Uma torre de degraus de tijolos de barro, com um templo lá no topo."
        };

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
            // shortcut: reflection until meso-systems' QuestNodeDefinition.navigatorLine merges; then assign it directly.
            var navigatorLine = typeof(QuestNodeDefinition).GetField("navigatorLine");
            foreach (var node in nodes)
                if (navigatorLine != null && NavigatorLines.TryGetValue(node.id, out var line))
                    navigatorLine.SetValue(node, line);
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
                "portão fica logo ao norte."
            },
            {
                "line_a.puzzle",
                "Viu o entalhe grande? Valia 60. A gente ainda conta assim: 60 minutos numa hora, 360 graus num " +
                "círculo.\n\nEssa base 60 vem de muito longe, de contas como esta."
            },
            {
                "line_b.complete",
                "Espera... essa lâmina não é daqui. Uma cimitarra só apareceu muitos séculos depois.\n\n" +
                "A cidade recriada está com defeito, e o defeito veio parar na sua mão."
            },
            {
                "ending",
                "A epopeia de Gilgamesh chegou até nós em tábuas de argila. A cópia mais completa veio da " +
                "biblioteca de Assurbanipal, em Nínive, escrita muitos séculos depois do rei.\n\n" +
                "A gente usou a época dele como cenário e a epopeia como enredo. O portal no topo do zigurate " +
                "está aberto."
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
            new QuestNodeDefinition
            {
                id = "city_gate", title = "Portão da cidade",
                requiredNodes = new[] { "start" },
                objectiveText = "Responda à pergunta do Guarda do Portão para entrar na cidade.",
                hintVague = "O guarda gosta de quem conhece a cidade. Antes de responder, vale olhar a " +
                            "muralha, a olaria e o porto.",
                hintDirect = "A pergunta é sobre a muralha: de que ela é feita e quem a ergueu, segundo a " +
                             "tradição. A muralha e a olaria contam isso; se não souber, o Barqueiro ajuda.",
                unlockedContext = "O jogador respondeu certo ao Guarda do Portão: a muralha é de tijolos de " +
                                  "barro secos ao sol, e a tradição diz que foi Gilgamesh quem a ergueu. O " +
                                  "portão da cidade se abriu."
            },
            new QuestNodeDefinition
            {
                id = "access_quest", title = "O barco do Barqueiro",
                requiredNodes = new[] { "start" },
                hintVague = "O Barqueiro fica no porto, ao sul da plataforma de chegada.",
                hintDirect = "Pegue o pote de betume no cais do porto e leve ao Barqueiro.",
                unlockedContext = "O jogador não soube responder ao Guarda do Portão e foi mandado ao " +
                                  "Barqueiro, no porto. O barco de junco dele está vazando e precisa de " +
                                  "betume; o pote ficou no cais. Depois de vedar o barco, o Barqueiro conta a " +
                                  "resposta da pergunta do guarda."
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
                                  "que se tira na margem do canal da cidade, perto dali."
            },
            new QuestNodeDefinition
            {
                id = "line_a.clay", title = "Argila fresca", lineId = "line_a",
                requiredNodes = new[] { "line_a.contact" },
                removesItems = new[] { "item.clay" },
                objectiveText = "Traga argila fresca da margem do canal para a mesa do Escriba.",
                hintVague = "Argila boa se forma onde a água encosta na terra, e há um canal perto da Casa " +
                            "das Tábuas.",
                hintDirect = "Pegue argila na margem do canal da cidade, ao lado da Casa das Tábuas, e " +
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
                objectiveText = "Traga um balde da aldeia de junco e desentupa as comportas do canal.",
                hintVague = "Quem vive na beira do rio sempre tem um balde. A aldeia de junco fica a oeste.",
                hintDirect = "Pegue o balde de junco na aldeia de junco, a oeste, leve até as comportas nos " +
                             "campos de cevada e tire a lama.",
                unlockedContext = "O jogador tirou a lama das comportas com o balde da aldeia de junco, e a " +
                                  "água voltou a correr para os campos. Agora o Agricultor precisa decidir para " +
                                  "onde mandar a água."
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
                unlockedContext = "O jogador moldou um tijolo de barro na olaria e o deixou secar ao sol. No " +
                                  "duelo, o tijolo vira escudo contra um golpe do rei."
            },
            new QuestNodeDefinition
            {
                id = "side.residents", title = "Tâmaras de uma moradora",
                requiredNodes = new[] { "hub" },
                grantsItems = new[] { "item.dates" },
                hintVague = "Os moradores perto do mercado conhecem o dia a dia da cidade.",
                hintDirect = "Fale com a moradora ao lado do mercado; ela tem tâmaras para dar.",
                unlockedContext = "Uma moradora deu tâmaras ao jogador. Tâmaras eram doces, nutritivas e " +
                                  "fáceis de guardar. No duelo, elas recuperam Determinação."
            },
            new QuestNodeDefinition
            {
                id = "side.merchant", title = "O selo do Mercador",
                requiredNodes = new[] { "hub" },
                removesItems = new[] { "item.water_jar" },
                grantsItems = new[] { "item.cylinder_seal" },
                hintVague = "O Mercador do mercado precisa de alguém que leve um recado molhado.",
                hintDirect = "Pegue o jarro d'água com o Mercador e leve ao Guarda do Portão.",
                unlockedContext = "O jogador levou um jarro d'água do Mercador ao Guarda do Portão, que " +
                                  "guardava um selo cilíndrico do Mercador, e ficou com o selo. No duelo, o " +
                                  "selo fortalece o próximo Lembrar."
            },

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

        /// <summary>Tracker quests. Entrance, the three lines, then the tablet.</summary>
        public static QuestDefinition[] Quests() => new[]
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
            }
        };

        private static SubQuestDefinition Sub(string id, string title, params string[] nodeIds) =>
            new SubQuestDefinition { id = id, title = title, nodeIds = nodeIds };

        // ---------------------------------------------------------------- Diálogos (sempre sincronizados com os assets)

        /// <summary>Arquivo do asset (não muda, para não quebrar as referências), nome que aparece no jogo e falas</summary>
        public static readonly (string file, string speaker, System.Func<DialogueNode[]> nodes)[] Dialogues =
        {
            ("Gate Guard", "Guarda do Portão", GateGuardDialogue),
            ("Temple Guard", "Guarda do Eanna", TempleGuardDialogue),
            ("Priest of Anu", "Sacerdote de Anu", AnuPriestDialogue),
            ("Scribe", "Escriba", ScribeDialogue),
            ("Farmer", "Agricultor", FarmerDialogue),
            ("Merchant", "Mercador", MerchantDialogue),
            ("Boatman", "Barqueiro", BoatmanDialogue),
            ("Priestess", "Sacerdotisa", PriestessDialogue),
            // Coisas, não pessoas: o jogador aperta E nelas igual. Ver PropInteractable.
            ("Eanna Brazier", "Braseiro do Eanna", EannaBrazierDialogue),
            ("Anu Altar", "Altar de Anu", AnuAltarDialogue)
        };

        public static DialogueNode[] GateGuardDialogue() => new[]
        {
            Node("Alto lá, viajante! Bem-vindo a Uruk, a cidade das muralhas fortes. Poucas cidades no mundo são tão grandes quanto a nossa.",
                Choice("Quem construiu essas muralhas?", 1), Choice("Qual é o tamanho de Uruk?", 2), Choice("Até logo.", -1)),
            Node("As histórias dizem que foi o rei Gilgamesh. A epopeia dele convida os visitantes a subir na muralha e admirar seus tijolos. Um rei de verdade chamado Gilgamesh provavelmente governou aqui há muito tempo.",
                Choice("Me fale de Gilgamesh.", 3), Choice("Qual é o tamanho de Uruk?", 2), Choice("Até logo.", -1)),
            Node("A muralha tem uns nove quilômetros em volta da cidade. Lá dentro vivem dezenas de milhares de pessoas, entre casas, templos, jardins e canais.",
                Choice("Quem construiu essas muralhas?", 1), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            Node("A Epopeia de Gilgamesh é uma das histórias mais antigas já escritas. Ela conta a amizade dele com Enkidu e a busca por um jeito de viver para sempre.",
                Choice("Tenho outra pergunta.", 0), Choice("Obrigado, guarda.", -1))
        };

        public static DialogueNode[] TempleGuardDialogue() => new[]
        {
            Node("Este é o portão do Eanna, a casa do céu, sagrada para a deusa Inanna.",
                Choice("Quem é Inanna?", 1), Choice("Que paredes coloridas são essas?", 2), Choice("O que tem lá dentro?", 3), Choice("Até logo.", -1)),
            Node("Inanna é a deusa do amor e da guerra. Uruk a honra aqui há muitos séculos, reconstruindo seus templos de novo e de novo.",
                Choice("Que paredes coloridas são essas?", 2), Choice("O que tem lá dentro?", 3), Choice("Até logo.", -1)),
            Node("São milhares de cones de argila com as pontas pintadas de vermelho, preto e branco, encaixados na parede formando desenhos. Eles protegem o tijolo de barro e são lindos.",
                Choice("O que tem lá dentro?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            Node("O grande pátio e, depois dele, o zigurate. Mas cuidado: sons estranhos vêm do pátio nestas noites. Se você entrar, esteja preparado.",
                Choice("Vou tomar cuidado.", -1), Choice("Tenho outra pergunta.", 0))
        };

        public static DialogueNode[] AnuPriestDialogue() => new[]
        {
            Node("Bem-vindo à casa de Anu, o deus do céu. Você subiu bem alto para chegar até nós!",
                Choice("Por que o templo é branco?", 1), Choice("Quantos anos ele tem?", 2), Choice("Até logo.", -1)),
            Node("As paredes são cobertas de gesso branco. Brilhando no alto deste terraço, o templo pode ser visto de muito longe na planície.",
                Choice("Quantos anos ele tem?", 2), Choice("Por que as paredes têm tantos recortes?", 3), Choice("Até logo.", -1)),
            Node("É muito antigo! Foi erguido bem antes do zigurate do Eanna. Os historiadores datam o Templo Branco de cerca de 3500 a 3000 a.C.",
                Choice("Por que as paredes têm tantos recortes?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            Node("São reentrâncias e saliências. Os templos sumérios eram construídos com paredes que entram e saem assim, brincando com a luz e a sombra.",
                Choice("Tenho outra pergunta.", 0), Choice("Por que o fogo apagou?", 4), Choice("Obrigado, sacerdote.", -1)),
            // Decisão da linha C. O sinal da estrela vem do nó; o feixe é o extra de quem ouve os dois.
            Node("O fogo de Anu apagou, e eu sei de quem é a culpa: do santuário de Inanna, lá embaixo. " +
                 "Eles tomaram para si o que era do céu. É a minha versão, e eu a defendo. Você aceita?",
                Choice("Aceito a sua versão.", 5,
                    setsFlags: new[] { "ouviu_os_dois=false" },
                    reachesNodes: new[] { "line_c.complete" }),
                Choice("Quero ouvir a Sacerdotisa também.", 6,
                    setsFlags: new[] { "ouviu_os_dois" },
                    reachesNodes: new[] { "line_c.complete" })),
            Node("Bom. Reacenda o fogo lá em cima e leve este sinal: uma estrela de oito pontas, " +
                 "a marca que a escrita usa para o nome de um deus.",
                Choice("Obrigado, sacerdote.", -1)),
            Node("Vá ouvi-la, então. Um mito tem mais de uma versão, e talvez a dela explique o que a " +
                 "minha não explica. Leve o sinal da estrela, e traga um feixe de juncos do pátio dela: " +
                 "carregar os dois diz que você escutou os dois lados.",
                Choice("Obrigado, sacerdote.", -1))
        };

        public static DialogueNode[] ScribeDialogue() => new[]
        {
            Node("Cuidado, essa tábua ainda está molhada! Eu sou escriba. Aprendi a escrever na edubba, a casa das tábuas.",
                Choice("O que você está escrevendo?", 1), Choice("Como se escreve na argila?", 2),
                Choice("Você parece preocupado.", 4), Choice("Até logo.", -1)),
            Node("Recibos, quase sempre. Cevada entregue ao templo, ovelhas contadas, trabalhadores pagos. A escrita aqui começou como um jeito de fazer contas.",
                Choice("Como se escreve na argila?", 2), Choice("Quem aprende a escrever?", 3), Choice("Até logo.", -1)),
            Node("Eu pressiono um junco cortado na argila mole. Cada toque deixa uma marca em forma de cunha. Muito tempo depois, essa escrita ganhou o nome de cuneiforme, da palavra latina para cunha.",
                Choice("O que você está escrevendo?", 1), Choice("Quem aprende a escrever?", 3), Choice("Até logo.", -1)),
            Node("Pouquíssimas pessoas. Os alunos passam anos copiando sinais e longas listas de palavras. São centenas de sinais para aprender!",
                Choice("Tenho outra pergunta.", 0), Choice("Você parece preocupado.", 4), Choice("Obrigado, escriba.", -1)),
            // Decisão da linha A. A recompensa não está no nó: cada ramo concede a sua.
            Node("Estou. O rei mandou gravar nesta tábua que ele nunca vai morrer. Mas o meu ofício é " +
                 "registrar o que aconteceu, não o que alguém queria que tivesse acontecido. O que eu escrevo?",
                Choice("Escreva a verdade.", 5,
                    setsFlags: new[] { "memoria_fiel" },
                    reachesNodes: new[] { "line_a.complete" }),
                Choice("Escreva o que o rei mandou.", 6,
                    setsFlags: new[] { "memoria_fiel=false" },
                    reachesNodes: new[] { "line_a.complete" })),
            Node("Então fica registrado o que aconteceu, e a tábua vai durar mais que nós dois. " +
                 "Leve estas fichas de argila: era com elas que se contava antes de existirem sinais.",
                Choice("Obrigado, escriba.", -1)),
            Node("Que seja. Olhe os sinais: saíram tortos, e a argila rachou no meio enquanto eu escrevia. " +
                 "Leve a tábua, se quiser. Eu não consigo mais olhar para ela.",
                Choice("Até logo.", -1))
        };

        public static DialogueNode[] FarmerDialogue() => new[]
        {
            Node("Que a paz esteja com você! O rio alimenta estes campos, mas só porque cavamos e limpamos os canais todo ano.",
                Choice("O que vocês plantam?", 1), Choice("Por que precisam dos canais?", 2), Choice("Até logo.", -1)),
            Node("Cevada, principalmente. Ela aguenta o solo salgado melhor que o trigo. Fazemos pão e cerveja com ela, e muitos trabalhadores recebem o pagamento em cevada.",
                Choice("Por que precisam dos canais?", 2), Choice("Que vara de madeira é aquela?", 3), Choice("Até logo.", -1)),
            Node("Quase não chove aqui. Sem os canais, estes campos seriam só poeira. O rio enche na primavera, às vezes com força demais, então vigiamos as margens.",
                Choice("O que vocês plantam?", 1), Choice("Que vara de madeira é aquela?", 3), Choice("Até logo.", -1)),
            Node("Aquilo é um shaduf. Um balde fica pendurado numa ponta e um peso na outra, assim uma pessoa sozinha consegue erguer a água do canal até o campo.",
                Choice("Tenho outra pergunta.", 0), Choice("Posso ajudar com a água?", 4), Choice("Boa colheita!", -1)),
            // Decisão da linha B. A cimitarra vem do nó e sai nos dois ramos; a esteira é o extra.
            Node("Pode, e logo. A comporta emperrou e só abre para um lado. Os campos da cidade estão " +
                 "pedindo água, mas a aldeia de junco, rio abaixo, está seca faz dias. Para onde eu mando?",
                Choice("Primeiro os campos da cidade.", 5,
                    setsFlags: new[] { "partilha=false" },
                    reachesNodes: new[] { "line_b.complete" }),
                Choice("Divida a água com a aldeia.", 6,
                    setsFlags: new[] { "partilha" },
                    reachesNodes: new[] { "line_b.complete" })),
            Node("Assim será: a cidade come primeiro. É o que quase todo mundo responde. " +
                 "Leve esta lâmina, viajante, você vai precisar dela mais que eu.",
                Choice("Boa colheita!", -1)),
            Node("A água desce para os dois lados, então. Eles vão lembrar disso. " +
                 "Leve esta lâmina, e leve também uma esteira que eles trançaram lá na aldeia.",
                Choice("Boa colheita!", -1))
        };

        public static DialogueNode[] MerchantDialogue() => new[]
        {
            Node("Bem-vindo, bem-vindo! Tecidos, cerâmica, tâmaras... e tesouros que vêm de muito longe.",
                Choice("De muito longe?", 1), Choice("Como as pessoas pagam?", 3), Choice("Até logo.", -1)),
            Node("Nossa terra tem solo fértil, mas pouca pedra, madeira e metal. Por isso trocamos grãos e tecidos por cobre, madeira e pedras preciosas.",
                Choice("Que pedra azul é essa?", 2), Choice("Como as pessoas pagam?", 3), Choice("Até logo.", -1)),
            Node("Lápis-lazúli! Ele vem de montanhas muito a leste, onde hoje fica o Afeganistão. Templos e reis adoram essa pedra.",
                Choice("Como as pessoas pagam?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            Node("Com cevada, nas compras pequenas. Nos negócios maiores, com prata pesada na balança. O siclo é um peso de prata, não uma moeda. As moedas só surgiram muito depois.",
                Choice("Tenho outra pergunta.", 0), Choice("Obrigado, mercador.", -1))
        };

        public static DialogueNode[] BoatmanDialogue() => new[]
        {
            Node("Cuidado onde pisa, o cais está molhado. Este é o Eufrates, o rio que mantém a cidade inteira viva.",
                Choice("Me fale do rio.", 1), Choice("Que barco redondo é aquele?", 2), Choice("Até logo.", -1)),
            Node("Dois grandes rios atravessam esta terra: o Eufrates e o Tigre. Muito tempo depois, os gregos a chamaram de Mesopotâmia, a terra entre rios.",
                Choice("Que barco redondo é aquele?", 2), Choice("O que os barcos levam?", 3), Choice("Até logo.", -1)),
            Node("Um quffa. Junco trançado e vedado com betume, para a água não entrar. Barcos redondos são lentos e difíceis de guiar, mas carregam muito peso.",
                Choice("O que os barcos levam?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            Node("Grãos, tijolos, cerâmica, gente! Levar carga pesada pelo rio é muito mais fácil do que carregar por terra.",
                Choice("Tenho outra pergunta.", 0), Choice("Boa viagem!", -1))
        };

        public static DialogueNode[] PriestessDialogue() => new[]
        {
            Node("Você está diante do Eanna, a grande casa da deusa Inanna. Fale baixo aqui.",
                Choice("O que é um zigurate?", 1), Choice("Como ele foi construído?", 2), Choice("Até logo.", -1)),
            Node("Uma grande torre em degraus, com um templo no topo. Não é uma tumba: faz parte do templo, erguido bem acima da cidade.",
                Choice("Como ele foi construído?", 2), Choice("Qualquer um pode subir?", 3), Choice("Até logo.", -1)),
            Node("Com incontáveis tijolos. O núcleo é de tijolo de barro seco ao sol. Por fora, tijolo cozido assentado com betume, que resiste muito melhor à chuva.",
                Choice("Qualquer um pode subir?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            Node("O santuário lá no alto pertence à deusa e aos sacerdotes que a servem. O povo se reúne nos pátios lá embaixo para oferendas e festas.",
                Choice("Tenho outra pergunta.", 0), Choice("Obrigado, sacerdotisa.", -1))
        };

        private static DialogueChoice Choice(string text, int target) => new DialogueChoice { text = text, nextNode = target };

        /// <summary>
        /// Uma escolha que decide algo: grava flags, concede itens e alcança nós de quest.
        /// Em setsFlags, "partilha" grava true e "memoria_fiel=false" grava false — uma decisão
        /// tomada contra ainda é uma decisão, e a batalha depois lê as duas.
        /// </summary>
        private static DialogueChoice Choice(string text, int target, string[] setsFlags = null,
            string[] grantsItems = null, string[] reachesNodes = null,
            string[] removesItems = null, string[] requiresItems = null) => new DialogueChoice
        {
            text = text,
            nextNode = target,
            setsFlags = setsFlags ?? new string[0],
            grantsItems = grantsItems ?? new string[0],
            removesItems = removesItems ?? new string[0],
            requiresItems = requiresItems ?? new string[0],
            reachesNodes = reachesNodes ?? new string[0]
        };

        /// <summary>
        /// O braseiro do Eanna: a única chama viva que sobrou na cidade, e por isso o começo da
        /// linha C. O Sacerdote lá em cima não tem fogo nenhum para dar.
        /// </summary>
        public static DialogueNode[] EannaBrazierDialogue() => new[]
        {
            Node("As brasas do braseiro do Eanna ainda queimam, vermelhas sob a cinza. " +
                 "Um pote de boca larga caberia bem aqui.",
                Choice("Encher o pote de brasas.", -1, grantsItems: new[] { "item.eanna_ember" }),
                Choice("Deixar como está.", -1))
        };

        /// <summary>
        /// O altar do Templo Branco. A opção de acender só aparece com a brasa na mão — quem
        /// esconde é o QuestChoiceGate, porque o diálogo não sabe o que é um item.
        /// </summary>
        public static DialogueNode[] AnuAltarDialogue() => new[]
        {
            Node("O altar de Anu está frio. Resta cinza velha, e o vento do terraço passa por ela " +
                 "sem acender nada.",
                Choice("Despejar as brasas no altar.", 1,
                    requiresItems: new[] { "item.eanna_ember" },
                    removesItems: new[] { "item.eanna_ember" },
                    setsFlags: new[] { "fogo_aceso" },
                    reachesNodes: new[] { "line_c.lit" }),
                Choice("Voltar.", -1)),
            Node("A cinza pega primeiro, depois a lenha. A chama sobe e o gesso branco das paredes " +
                 "devolve a luz: lá da planície, dá para ver o templo de novo.",
                Choice("Falar com o Sacerdote.", -1))
        };

        private static DialogueNode Node(string text, params DialogueChoice[] choices) => new DialogueNode { text = text, choices = choices };
    }
}
