using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Textos dos Pontos de Interesse (fatos reais que o Navegador reformula) e diálogos dos NPCs.
    /// POIs: ESTE arquivo é a fonte. "Atlas/Mesopotamia/Update All Content" copia daqui para os assets em
    /// Assets/_Atlas/Environment/Mesopotamia/POI (edições no Inspector seriam sobrescritas).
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
                "Os zigurates de Ur-Nammu, como o de Ur e o do Eanna, tinham núcleo de tijolos secos ao sol e revestimento de tijolos cozidos assentados com betume, mais resistentes à chuva.\n" +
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
                "Os barcos eram de junco amarrado em feixes, vedados com betume para a água não entrar.",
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
                "Com a cevada se fazia pão e cerveja, e ela também era usada para pagar trabalhadores.",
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
                "Os escribas estudavam por anos para aprender os sinais.\n" +
                "As tábuas mais antigas da escrita de Uruk, a protocuneiforme, de cerca de 3300 a 2900 a.C., foram achadas no Eanna; ela nasceu para fazer contas.",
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

        public static readonly PoiInfo Brickworks = new PoiInfo
        {
            Id = "mesopotamia_brickworks",
            Name = "Olaria",
            Facts =
                "A Mesopotâmia tinha pouca pedra e pouca madeira, por isso quase tudo se construía com barro.\n" +
                "Os tijolos de barro eram secos ao sol, um material barato e fácil de produzir.\n" +
                "As casas e a muralha de Uruk eram feitas de tijolos de barro secos ao sol.\n" +
                "Tijolos cozidos resistiam melhor à chuva; os zigurates de Ur-Nammu eram revestidos com eles.",
            Fallback = "Uma olaria! Aqui o barro vira tijolo, deixado secando ao sol."
        };

        // ---------------------------------------------------------------- Uruk

        public static readonly PoiInfo UrukWalls = new PoiInfo
        {
            Id = "uruk_walls",
            Name = "Muralhas de Uruk",
            Facts =
                "Uruk foi uma das maiores cidades do mundo antigo, com cerca de 6 km² e dezenas de milhares de habitantes.\n" +
                "A muralha da cidade tinha cerca de 9 quilômetros de comprimento.\n" +
                // TODO(facts): revestimento de tijolo cozido na muralha da cidade não confirmado; não acrescentar.
                "A muralha era feita de tijolos de barro secos ao sol.\n" +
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
                "Os barcos de junco eram vedados com betume.\n" +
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
                "Os zigurates de Ur-Nammu, como o de Ur e o do Eanna, tinham núcleo de tijolos secos ao sol e revestimento de tijolos cozidos assentados com betume, mais resistentes à chuva.\n" +
                "No topo ficava um templo.\n" +
                "Zigurates não eram tumbas: faziam parte do complexo do templo.\n" +
                "O zigurate do Eanna, em Uruk, foi construído pelo rei Ur-Nammu por volta de 2100 a.C.",
            Fallback = "Olha o zigurate do Eanna! Uma torre de degraus de tijolos de barro, com um templo lá no topo."
        };

        /// <summary>Every POI written by Update All Content.</summary>
        public static PoiInfo[] AllPois => new[]
        {
            Ziggurat, River, Irrigation, Market, Writing, ReedHouse, DatePalms, Houses, Brickworks,
            UrukWalls, Harbor, CityCanals, Eanna, WhiteTemple, UrukZiggurat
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
            ("Boatman", "Barqueiro", BoatmanDialogue),
            ("Merchant", "Mercador", MerchantDialogue),
            ("Resident", "Moradora", ResidentDialogue),
            ("Apprentice", "Aprendiz de Escriba", ApprenticeDialogue),
            ("Scribe", "Escriba", ScribeDialogue),
            ("Farmer", "Agricultor", FarmerDialogue),
            ("Priest of Anu", "Sacerdote de Anu", AnuPriestDialogue),
            ("Priestess", "Sacerdotisa", PriestessDialogue),
            ("Temple Guard", "Guarda do Eanna", TempleGuardDialogue),
            ("Gilgamesh", "Gilgamesh", GilgameshDialogue),
            // Coisas, não pessoas: o jogador aperta E nelas igual. Ver PropInteractable.
            ("Bitumen Pot", "Pote de betume", BitumenPotDialogue),
            ("Clay Bank", "Margem do canal", ClayBankDialogue),
            ("Scribe Desk", "Mesa do Escriba", ScribeDeskDialogue),
            ("Reed Bucket", "Balde de junco", ReedBucketDialogue),
            ("Sluices", "Comportas do canal", SluicesDialogue),
            ("Brick Mould", "Forma de tijolo", BrickMouldDialogue),
            ("Eanna Brazier", "Braseiro do Eanna", EannaBrazierDialogue),
            ("Anu Altar", "Altar de Anu", AnuAltarDialogue),
            // Estações dos minijogos (MinigameStation, de meso-systems): o minijogo abre quando a conversa acaba.
            ("Receipt Station", "Tábua do recibo", ReceiptStationDialogue),
            ("Cone Mosaic", "Mosaico de cones", ConeMosaicDialogue)
        };

        // ------------------------------------------------ Entrada

        public static DialogueNode[] GateGuardDialogue() => new[]
        {
            Node("Alto lá, viajante! Esta é Uruk, a cidade das muralhas fortes.",
                Choice("Quero entrar na cidade.", 1, nodes: new[] { "!city_gate" }),
                Choice("Me fale da muralha.", 4, nodes: new[] { "city_gate" }),
                Choice("O Mercador mandou este jarro d'água.", 5, requiresItems: new[] { "item.water_jar" },
                    nodes: new[] { "!side.merchant" }, reachesNodes: new[] { "side.merchant" }),
                Choice("Até logo.", -1)),
            // 1: a pergunta. Uma certa, duas erradas e o "não sei"; as erradas mandam ao Barqueiro.
            Node("Só entra quem conhece a cidade. Responda: de que é feita esta muralha, e quem a ergueu, " +
                 "segundo a tradição?",
                Choice("Tijolos de barro secos ao sol. A tradição diz que foi o rei Gilgamesh.", 2,
                    reachesNodes: new[] { "city_gate" }),
                Choice("Pedras das montanhas, empilhadas pelo deus Anu.", 3, reachesNodes: new[] { "access_quest" }),
                Choice("Troncos de cedro, trazidos pelos pastores.", 3, reachesNodes: new[] { "access_quest" }),
                Choice("Não sei.", 3, reachesNodes: new[] { "access_quest" })),
            Node("Isso mesmo. Tijolo por tijolo, a cidade inteira saiu do barro. Pode passar: o mercado fica " +
                 "logo à frente.",
                Choice("Obrigado, guarda.", -1)),
            Node("Não é bem assim. Quem conhece esta muralha de todos os lados é o Barqueiro, lá no porto ao " +
                 "sul. Pergunte a ele e volte.",
                Choice("Vou procurar o Barqueiro.", -1), Choice("Quero tentar de novo.", 1)),
            Node("São uns nove quilômetros de muralha em volta da cidade. A história do rei convida quem chega " +
                 "a subir nela e olhar os tijolos.",
                Choice("Até logo.", -1)),
            Node("Água, enfim! Estou no sol desde cedo. O Mercador deixou um selo comigo e disse que é seu " +
                 "quando a água chegasse. Tome.",
                Choice("Obrigado, guarda.", -1))
        };

        /// <summary>Quest de acesso e, depois do duelo, o eco de Urshanabi na muralha.</summary>
        public static DialogueNode[] BoatmanDialogue() => new[]
        {
            Node("Cuidado onde pisa, o cais está molhado. Este é o Eufrates, a estrada da cidade inteira.",
                Choice("O guarda do portão me mandou aqui.", 1, nodes: new[] { "access_quest", "!city_gate" }),
                Choice("Me lembre a resposta do guarda.", 3, flags: new[] { "barco_vedado" },
                    nodes: new[] { "!city_gate" }),
                Choice("O que você faz aqui em cima?", 6, nodes: new[] { "battle" }),
                Choice("Me fale do rio.", 4),
                Choice("De que é feito o seu barco?", 5),
                Choice("Até logo.", -1)),
            Node("A pergunta da muralha! Eu sei a resposta, mas primeiro o meu barco: o casco de junco está " +
                 "fazendo água, e o pote de betume ficou lá na ponta do cais.",
                Choice("Aqui está o betume.", 2, requiresItems: new[] { "item.bitumen" },
                    removesItems: new[] { "item.bitumen" }, setsFlags: new[] { "barco_vedado" }),
                Choice("Vou buscar o betume.", -1)),
            Node("Betume bom, grosso. Uma camada por dentro e o junco para de beber o rio. Sabe, uma vez levei " +
                 "neste rio um rei triste até o fim do mundo, e de volta. Mas você quer a resposta.",
                Choice("Quero.", 3)),
            Node("A muralha é de tijolos de barro secos ao sol, iguais aos da olaria lá fora. E a tradição " +
                 "diz que quem a ergueu foi o rei Gilgamesh.",
                Choice("Obrigado, barqueiro.", -1)),
            Node("Dois grandes rios atravessam esta terra: o Eufrates e o Tigre. Muito tempo depois, os gregos " +
                 "a chamaram de Mesopotâmia, a terra entre rios.",
                Choice("De que é feito o seu barco?", 5), Choice("Até logo.", -1)),
            Node("De junco, amarrado em feixes e vedado com betume para a água não entrar. O rio leva grãos, " +
                 "tijolos, cerâmica e gente: é muito mais fácil que carregar por terra.",
                Choice("Me fale do rio.", 4), Choice("Até logo.", -1)),
            Node("O rei me chamou aqui para cima. Eu, que só conheço o rio! Daqui ele parece uma estrada de " +
                 "prata, e a muralha, um abraço em volta da cidade.",
                Choice("Até logo.", -1))
        };

        public static DialogueNode[] BitumenPotDialogue() => new[]
        {
            Node("Um pote de betume grosso e escuro, esquecido na ponta do cais.",
                Choice("Levar o pote ao Barqueiro.", -1, grantsItems: new[] { "item.bitumen" },
                    nodes: new[] { "access_quest", "!city_gate" }),
                Choice("Devolver o pote ao cais.", -1, requiresItems: new[] { "item.bitumen" },
                    removesItems: new[] { "item.bitumen" }),
                Choice("Deixar.", -1))
        };

        public static DialogueNode[] BrickMouldDialogue() => new[]
        {
            Node("Uma forma de tijolo ao lado de um monte de barro molhado. Em volta, fileiras de tijolos " +
                 "secam ao sol.",
                Choice("Moldar um tijolo.", 1, reachesNodes: new[] { "side.brickworks" },
                    nodes: new[] { "!side.brickworks" }),
                Choice("Deixar.", -1)),
            Node("O barro enche a forma, a forma sai, e o tijolo fica no chão secando com os outros. Um já " +
                 "seco, do fim da fileira, é seu.",
                Choice("Levar o tijolo.", -1))
        };

        // ------------------------------------------------ Mercado

        public static DialogueNode[] MerchantDialogue() => new[]
        {
            Node("Bem-vindo, bem-vindo! Tecidos, cerâmica, tâmaras... e tesouros de muito longe.",
                Choice("De muito longe?", 1), Choice("Como as pessoas pagam?", 3),
                Choice("Precisa de ajuda?", 4, nodes: new[] { "!side.merchant" }),
                Choice("Até logo.", -1)),
            Node("Nossa terra tem solo fértil, mas pouca pedra, madeira e metal. Por isso trocamos grãos e " +
                 "tecidos por cobre, madeira e pedras preciosas de outras terras.",
                Choice("Que pedra azul é essa?", 2), Choice("Como as pessoas pagam?", 3), Choice("Até logo.", -1)),
            Node("Lápis-lazúli! Vem de montanhas distantes, muito a leste. Templos e reis adoram essa pedra.",
                Choice("Como as pessoas pagam?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            Node("Com cevada, nas compras pequenas. Nos negócios maiores, com prata pesada na balança. O siclo " +
                 "é um peso de prata, não uma moeda.",
                Choice("Tenho outra pergunta.", 0), Choice("Obrigado, mercador.", -1)),
            Node("Preciso, e as suas pernas são mais novas que as minhas. O Guarda do Portão está no sol desde " +
                 "cedo, e eu deixei um selo cilíndrico com ele. Leve este jarro d'água: ele te entrega o selo, " +
                 "e o selo fica com você.",
                Choice("Eu levo.", -1, grantsItems: new[] { "item.water_jar" }),
                Choice("Agora não.", -1))
        };

        public static DialogueNode[] ResidentDialogue() => new[]
        {
            Node("Bom dia! Está com fome? Hoje tem tâmaras: doces, e fáceis de guardar.",
                Choice("Aceito, obrigado!", 1, reachesNodes: new[] { "side.residents" },
                    nodes: new[] { "!side.residents" }),
                Choice("O que vocês comem no dia a dia?", 2),
                Choice("Até logo.", -1)),
            Node("Leve. Quem anda pela cidade inteira precisa de força.",
                Choice("Até logo.", -1)),
            Node("Pão e cerveja de cevada, todo dia. Muita gente recebe o pagamento em cevada, sabia?",
                Choice("Até logo.", -1))
        };

        // ------------------------------------------------ Linha A · Escrita

        public static DialogueNode[] ApprenticeDialogue() => new[]
        {
            Node("Psiu, o mestre está olhando. Eu copio sinais na argila o dia inteiro, até a mão decorar.",
                Choice("Para que servem os sinais?", 1), Choice("Faz tempo que você estuda?", 2),
                Choice("Até logo.", -1)),
            Node("Para contar! Cevada entregue, ovelhas, trabalhadores. A escrita começou assim, fazendo contas. " +
                 "O mestre diz que as tábuas mais velhas que ele conhece vêm do Eanna.",
                Choice("Faz tempo que você estuda?", 2), Choice("Até logo.", -1)),
            Node("Anos. Os escribas estudam por anos. E agora as tábuas estão ficando lisas, como se a cidade " +
                 "estivesse esquecendo tudo.",
                Choice("Para que servem os sinais?", 1), Choice("Até logo.", -1))
        };

        public static DialogueNode[] ScribeDialogue() => new[]
        {
            Node("Olhe isto: as tábuas estão ficando lisas. Os sinais somem da argila, como se a cidade " +
                 "estivesse esquecendo.",
                Choice("O que você escreve?", 1), Choice("Como se escreve na argila?", 2),
                Choice("Como posso ajudar?", 3, nodes: new[] { "!line_a.clay" }),
                Choice("O recibo está pronto.", 4, nodes: new[] { "line_a.puzzle", "!line_a.complete" }),
                Choice("Até logo.", -1)),
            Node("Recibos, quase sempre: rações entregues, ovelhas contadas, trabalhadores pagos. A escrita aqui " +
                 "começou como um jeito de fazer contas.",
                Choice("Como se escreve na argila?", 2), Choice("Até logo.", -1)),
            Node("Eu aperto a ponta de um junco cortado na argila mole. Para os números, uso uma ponta " +
                 "redonda: um entalhe pequeno, um círculo, um entalhe grande.",
                Choice("O que você escreve?", 1), Choice("Até logo.", -1)),
            Node("Preciso refazer o recibo de rações antes que ele suma de vez, mas a minha argila secou. " +
                 "Argila fresca tem na margem do canal, aqui ao lado. Traga e ponha na minha mesa.",
                Choice("Vou buscar.", -1)),
            // 4: a decisão. Só aparece depois do recibo, e "Ainda não sei" é a saída sem condição.
            Node("Ficou certo, conta por conta. Agora o problema: o rei mandou gravar nesta tábua que ele nunca " +
                 "vai morrer. Mas o meu ofício é registrar o que aconteceu. O que eu escrevo?",
                Choice("Escreva a verdade.", 5, nodes: new[] { "line_a.puzzle", "!line_a.complete" },
                    setsFlags: new[] { "memoria_fiel" },
                    reachesNodes: new[] { "line_a.complete" }),
                Choice("Escreva o que o rei mandou.", 6, nodes: new[] { "line_a.puzzle", "!line_a.complete" },
                    setsFlags: new[] { "memoria_fiel=false" },
                    reachesNodes: new[] { "line_a.complete" }),
                Choice("Ainda não sei.", -1)),
            Node("Então fica registrado o que aconteceu, e a tábua vai durar mais que nós dois. Leve isto: " +
                 "estava debaixo da argila velha. É azul como o céu da noite.",
                Choice("Obrigado, escriba.", -1)),
            Node("Que seja. Olhe os sinais: saíram tortos, como se a argila não quisesse. Leve isto, estava " +
                 "debaixo da argila velha.",
                Choice("Até logo.", -1))
        };

        public static DialogueNode[] ClayBankDialogue() => new[]
        {
            Node("Na margem do canal, o barro está mole e escuro, bom de moldar.",
                Choice("Pegar um bolo de argila.", -1, grantsItems: new[] { "item.clay" },
                    nodes: new[] { "line_a.contact", "!line_a.clay" }),
                Choice("Devolver a argila ao canal.", -1, requiresItems: new[] { "item.clay" },
                    removesItems: new[] { "item.clay" }),
                Choice("Deixar.", -1))
        };

        public static DialogueNode[] ScribeDeskDialogue() => new[]
        {
            Node("A mesa do Escriba: tábuas lisas, um junco de ponta redonda e um lugar vazio para argila nova.",
                Choice("Pôr a argila fresca na mesa.", 1, requiresItems: new[] { "item.clay" },
                    reachesNodes: new[] { "line_a.clay" }),
                Choice("Voltar.", -1)),
            Node("A argila assenta, úmida e lisa. Agora dá para refazer o recibo na tábua ao lado.",
                Choice("Voltar.", -1))
        };

        // ------------------------------------------------ Linha B · Cevada

        public static DialogueNode[] FarmerDialogue() => new[]
        {
            Node("Que a paz esteja com você. Olhe estes campos: a água parou, e a cevada está secando no pé.",
                Choice("O que vocês plantam?", 1), Choice("Por que precisam dos canais?", 2),
                Choice("Como posso ajudar?", 3, nodes: new[] { "!line_b.water" }),
                Choice("A água voltou!", 4, nodes: new[] { "line_b.water", "!line_b.complete" }),
                Choice("Até logo.", -1)),
            Node("Cevada, principalmente. Ela aguenta o solo salgado melhor que o trigo. Fazemos pão e cerveja " +
                 "com ela, e muitos trabalhadores recebem o pagamento em cevada.",
                Choice("Por que precisam dos canais?", 2), Choice("Até logo.", -1)),
            Node("Quase não chove aqui. Sem os canais, estes campos seriam só poeira. E os canais enchem de " +
                 "lama: precisam ser limpos sempre.",
                Choice("O que vocês plantam?", 1), Choice("Até logo.", -1)),
            Node("As comportas entupiram de lama e a água não passa. Eu tiraria a lama com um balde, mas o meu " +
                 "rachou. Na aldeia de junco, a oeste, eles têm baldes de junco vedados com betume.",
                Choice("Vou buscar um balde.", -1)),
            Node("Ouça só a água correndo! Minha avó contava que Enkidu, o amigo do rei, foi criado entre os " +
                 "animais. Ele só passou a viver como gente quando os pastores lhe deram pão e cerveja. Os " +
                 "dois feitos de cevada, como esta.",
                Choice("E agora?", 5)),
            // 5: a decisão. "Ainda não sei" é a saída sem condição.
            Node("Agora a água ainda é pouca, e a comporta só abre para um lado. Os campos da cidade estão " +
                 "pedindo, e a aldeia de junco, que te emprestou o balde, está seca faz dias. Para onde eu mando?",
                Choice("Primeiro os campos da cidade.", 6, nodes: new[] { "line_b.water", "!line_b.complete" },
                    setsFlags: new[] { "partilha=false" },
                    reachesNodes: new[] { "line_b.complete" }),
                Choice("Divida a água com a aldeia.", 7, nodes: new[] { "line_b.water", "!line_b.complete" },
                    setsFlags: new[] { "partilha" },
                    reachesNodes: new[] { "line_b.complete" }),
                Choice("Ainda não sei.", -1)),
            Node("Assim será: a cidade come primeiro. Tome, isto apareceu na lama da comporta, um pedaço de " +
                 "pedra azul. E leve esta lâmina estranha: é longa demais para a colheita, e ninguém aqui sabe " +
                 "de onde ela veio.",
                Choice("Boa colheita!", -1)),
            Node("A água desce para os dois lados, então. A aldeia vai lembrar disso. Tome, isto apareceu na " +
                 "lama da comporta, um pedaço de pedra azul. E leve esta lâmina estranha: é longa demais para " +
                 "a colheita, e ninguém aqui sabe de onde ela veio.",
                Choice("Boa colheita!", -1))
        };

        public static DialogueNode[] ReedBucketDialogue() => new[]
        {
            Node("Um balde de junco trançado, vedado com betume, encostado numa casa de junco. Uma moradora " +
                 "da aldeia acena: pode levar, se for para a água voltar.",
                Choice("Levar o balde.", -1, grantsItems: new[] { "item.bucket" },
                    nodes: new[] { "line_b.contact", "!line_b.water" }),
                Choice("Devolver o balde.", -1, requiresItems: new[] { "item.bucket" },
                    removesItems: new[] { "item.bucket" }),
                Choice("Deixar.", -1))
        };

        public static DialogueNode[] SluicesDialogue() => new[]
        {
            Node("As comportas do canal estão entupidas de lama. A água para logo antes delas.",
                Choice("Tirar a lama com o balde.", 1, requiresItems: new[] { "item.bucket" },
                    reachesNodes: new[] { "line_b.water" }),
                Choice("Voltar.", -1)),
            Node("Balde após balde, a lama sai. A comporta range, e a água volta a correr para os campos.",
                Choice("Voltar.", -1))
        };

        // ------------------------------------------------ Linha C · Céu

        public static DialogueNode[] AnuPriestDialogue() => new[]
        {
            Node("Bem-vindo à casa de Anu, o deus do céu. Mas olhe: o fogo do altar apagou, e o Templo Branco " +
                 "ficou mudo.",
                Choice("Por que o templo é branco?", 1),
                Choice("Por que o fogo apagou?", 3, nodes: new[] { "!line_c.lit" }),
                Choice("O fogo voltou a queimar.", 4, nodes: new[] { "line_c.lit", "!line_c.complete" }),
                Choice("Até logo.", -1)),
            Node("As paredes são cobertas de gesso branco. Brilhando no alto deste terraço, o templo pode ser " +
                 "visto de muito longe na planície.",
                Choice("E esses recortes nas paredes?", 2), Choice("Até logo.", -1)),
            Node("São reentrâncias e saliências. Os templos sumérios eram construídos com paredes que entram " +
                 "e saem assim.",
                Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            Node("Por causa de Inanna, eu digo. Anu mandou o Touro do Céu contra o rei Gilgamesh, e sabe por " +
                 "quê? Porque Inanna pediu. Agora o fogo de Anu apagou, e para mim a culpa é do santuário dela, " +
                 "lá embaixo. O único fogo vivo da cidade queima no braseiro diante do portão do Eanna. Traga " +
                 "brasas até este altar, e ande: correndo, o vento apaga.",
                Choice("Vou buscar as brasas.", -1)),
            // 4: a decisão. A segunda opção só aparece para quem ouviu a Sacerdotisa.
            Node("O altar queima de novo, e o gesso devolve a luz. Agora diga: você aceita a minha versão? A " +
                 "culpa é do santuário de Inanna.",
                Choice("Aceito a sua versão.", 5, nodes: new[] { "line_c.lit", "!line_c.complete" },
                    setsFlags: new[] { "ouviu_os_dois=false" },
                    reachesNodes: new[] { "line_c.complete" }),
                Choice("Ouvi também a Sacerdotisa.", 6, flags: new[] { "ouviu_sacerdotisa" },
                    nodes: new[] { "line_c.lit", "!line_c.complete" },
                    setsFlags: new[] { "ouviu_os_dois" }, reachesNodes: new[] { "line_c.complete" }),
                Choice("Ainda não sei.", -1)),
            Node("Bom. Então leve isto: estava debaixo da cinza do altar. Um pedaço de pedra azul.",
                Choice("Obrigado, sacerdote.", -1)),
            Node("Ouviu, é? Então já sabe que a história é a mesma, e o que muda é de quem é a culpa. Talvez um " +
                 "templo sozinho não conte tudo. Leve isto: estava debaixo da cinza do altar.",
                Choice("Obrigado, sacerdote.", -1))
        };

        /// <summary>O braseiro diante do portão do Eanna, do lado de fora: o único fogo vivo da cidade.</summary>
        public static DialogueNode[] EannaBrazierDialogue() => new[]
        {
            Node("As brasas do braseiro diante do portão do Eanna ainda queimam, vermelhas sob a cinza. Um " +
                 "pote de boca larga caberia bem aqui.",
                Choice("Encher o pote de brasas.", -1, grantsItems: new[] { "item.eanna_ember" },
                    nodes: new[] { "line_c.contact", "!line_c.lit" }),
                Choice("Devolver as brasas ao braseiro.", -1, requiresItems: new[] { "item.eanna_ember" },
                    removesItems: new[] { "item.eanna_ember" }),
                Choice("Deixar como está.", -1))
        };

        /// <summary>O altar do Templo Branco. Acender só aparece com a brasa na mão.</summary>
        public static DialogueNode[] AnuAltarDialogue() => new[]
        {
            Node("O altar de Anu está frio. Resta cinza velha, e o vento do terraço passa por ela sem acender " +
                 "nada.",
                Choice("Despejar as brasas no altar.", 1, requiresItems: new[] { "item.eanna_ember" },
                    reachesNodes: new[] { "line_c.lit" }),
                Choice("Voltar.", -1)),
            Node("A cinza pega primeiro, depois a lenha. A chama sobe e o gesso branco das paredes devolve a " +
                 "luz: lá da planície, dá para ver o templo de novo.",
                Choice("Falar com o Sacerdote.", -1))
        };

        // ------------------------------------------------ Eanna

        /// <summary>
        /// A Sacerdotisa fica diante do portão até <c>eanna_gate</c> e depois entra no pátio (QuestNodeRelocator).
        /// Antes: a versão dela do Touro do Céu. Depois: Utnapishtim e o mosaico.
        /// </summary>
        public static DialogueNode[] PriestessDialogue() => new[]
        {
            Node("Fale baixo: aqui é a casa de Inanna.",
                Choice("O Sacerdote de Anu culpa Inanna pelo fogo apagado.", 1,
                    nodes: new[] { "line_c.contact", "!line_c.complete" }, setsFlags: new[] { "ouviu_sacerdotisa" }),
                Choice("Conte o resto da história do rei.", 3, nodes: new[] { "eanna_gate", "!courtyard" },
                    reachesNodes: new[] { "courtyard" }),
                Choice("O que é um zigurate?", 2),
                Choice("Até logo.", -1)),
            Node("Ele contou do Touro do Céu? Então contou certo: Inanna pediu, e Anu deu o Touro. Mas repare: " +
                 "quem tinha o Touro para dar era Anu. Lá em cima, dizem que a culpa é da deusa; aqui embaixo, " +
                 "que o céu soltou o que quis. A história é a mesma, só muda o lado de quem conta.",
                Choice("Vou contar isso ao Sacerdote.", -1)),
            Node("Uma grande torre em degraus, com um templo no topo. Não é uma tumba: faz parte do templo, " +
                 "erguido bem acima da cidade.",
                Choice("Até logo.", -1)),
            Node("Depois que Enkidu morreu, o rei passou a ter medo da morte. Foi procurar Utnapishtim, o homem " +
                 "que sobreviveu ao dilúvio, para aprender a não morrer. Foi até o fim do mundo, e voltou sem o " +
                 "que foi buscar.",
                Choice("Por isso ele congelou a cidade?", 4)),
            Node("O que não muda não morre, ele pensa. Olhe o mosaico do pátio: faltam cones. Complete o " +
                 "desenho, e a tábua inteira vai poder falar com ele.",
                Choice("Vou completar o mosaico.", -1))
        };

        public static DialogueNode[] TempleGuardDialogue() => new[]
        {
            Node("Este é o portão do Eanna, a casa do céu, sagrada para a deusa Inanna. Ninguém entra enquanto " +
                 "a tábua da cidade estiver partida.",
                Choice("Trouxe os três pedaços da tábua.", 3,
                    requiresItems: new[] { "fragment_a", "fragment_b", "fragment_c" },
                    nodes: new[] { "!eanna_gate" }, reachesNodes: new[] { "eanna_gate" }),
                Choice("Quem é Inanna?", 1), Choice("Que paredes coloridas são essas?", 2),
                Choice("Até logo.", -1)),
            Node("Inanna é a deusa do amor e da guerra. Uruk a honra aqui há muitos séculos, reconstruindo seus " +
                 "templos de novo e de novo.",
                Choice("Que paredes coloridas são essas?", 2), Choice("Até logo.", -1)),
            Node("São milhares de cones de argila com as pontas pintadas de vermelho, preto e branco, " +
                 "encaixados na parede formando desenhos.",
                Choice("Quem é Inanna?", 1), Choice("Até logo.", -1)),
            Node("Os três pedaços... encaixam. Azul como o céu da noite. O portão é seu. A Sacerdotisa espera " +
                 "você no pátio.",
                Choice("Obrigado, guarda.", -1))
        };

        /// <summary>
        /// O fim, no topo do zigurate, ao lado do portal: o rei aponta a muralha e faz ao Barqueiro o
        /// convite com que a epopeia termina. Paráfrase nossa; nunca colar uma tradução publicada.
        /// </summary>
        public static DialogueNode[] GilgameshDialogue() => new[]
        {
            Node("Você me venceu com o que esta cidade lembra. Olhe lá embaixo: os canais correm de novo.",
                Choice("O Barqueiro está aqui com você.", 1, nodes: new[] { "battle", "!ending" },
                    reachesNodes: new[] { "ending" }),
                Choice("Até logo.", -1)),
            Node("Barqueiro, você que me trouxe de volta: está vendo aquela muralha? Vá até ela, suba e ande " +
                 "por cima. Olhe os tijolos, um por um. Olhe os jardins, as tamareiras, os campos, os templos. " +
                 "Isto é o que fica quando o rei vai embora.",
                Choice("E a tábua?", 2)),
            Node("Volta para a sua caixa. Quem quiser saber de mim, que suba na muralha e leia.",
                Choice("Até logo, rei.", -1))
        };

        // ------------------------------------------------ Minijogos

        public static DialogueNode[] ReceiptStationDialogue() => new[]
        {
            Node("Uma tábua de argila fresca, ainda lisa, e um junco de ponta redonda. O recibo de rações espera " +
                 "para ser refeito.",
                Choice("Começar.", -1))
        };

        public static DialogueNode[] ConeMosaicDialogue() => new[]
        {
            Node("Uma parede de cones de argila com as pontas em vermelho, preto e branco. No meio do desenho, " +
                 "faltam cones.",
                Choice("Começar.", -1))
        };

        // ------------------------------------------------ Construção

        /// <summary>
        /// Uma opção de diálogo. <paramref name="nodes"/> e <paramref name="flags"/> escondem a opção até a
        /// condição valer: "line_a.puzzle" = nó alcançado, "!line_a.complete" = ainda não; "x" = flag
        /// verdadeira, "x=false" = gravada falsa, "!x" = não verdadeira. Em setsFlags, "partilha" grava
        /// true e "memoria_fiel=false" grava false: uma decisão tomada contra ainda é uma decisão.
        /// Todo nó precisa de uma saída sem condição.
        /// </summary>
        private static DialogueChoice Choice(string text, int target, string[] setsFlags = null,
            string[] grantsItems = null, string[] reachesNodes = null, string[] removesItems = null,
            string[] requiresItems = null, string[] nodes = null, string[] flags = null)
        {
            var choice = new DialogueChoice
            {
                text = text,
                nextNode = target,
                setsFlags = setsFlags ?? new string[0],
                grantsItems = grantsItems ?? new string[0],
                removesItems = removesItems ?? new string[0],
                requiresItems = requiresItems ?? new string[0],
                reachesNodes = reachesNodes ?? new string[0]
            };
            Require(choice, "requiresNodes", nodes);
            Require(choice, "requiresFlags", flags);
            return choice;
        }

        // shortcut: reflection until meso-systems' requiresNodes/requiresFlags merge; then assign the fields
        // in Choice directly. Until then the gate is dropped, so rerun Update NPC Dialogues after that merge.
        private static void Require(DialogueChoice choice, string field, string[] tokens)
        {
            if (tokens == null) return;
            var info = typeof(DialogueChoice).GetField(field);
            if (info != null) info.SetValue(choice, tokens);
            else UnityEngine.Debug.LogWarning($"[Diálogos] DialogueChoice.{field} ainda não existe; '{choice.text}' fica sem condição.");
        }

        private static DialogueNode Node(string text, params DialogueChoice[] choices) => new DialogueNode { text = text, choices = choices };
    }
}
