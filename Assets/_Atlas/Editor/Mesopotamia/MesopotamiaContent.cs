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
    internal static partial class MesopotamiaContent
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
                "Os barcos eram de junco, vedados com betume para a água não entrar.",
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

        internal sealed class Remark
        {
            public string npc;
            /// <summary>The node that makes this person speak.</summary>
            public string onNode;
            /// <summary>One bubble per line.</summary>
            public string[] lines;
            /// <summary>Reached when the last bubble is gone. Empty: the speech only talks.</summary>
            public string reaches = "";
        }

        /// <summary>
        /// What people say without being asked, in Navin's kind of bubble (<c>NpcRemark</c> on the NPC,
        /// <c>WorldSpeech</c> for the bubble). Written into the scene by <b>Setup Content In Scene</b>.
        /// <para>
        /// The Porteiro's is the first beat of the level: the player walks up the processional way to the
        /// king's house, the gate comes down on <c>gilgamesh.door</c>, and he explains the refusal while
        /// the player is still standing there. It ends by reaching <c>gilgamesh.porter</c>, which is what
        /// closes the first quest and opens the three ways of learning.
        /// </para>
        /// </summary>
        public static readonly Remark[] Remarks =
        {
            new Remark
            {
                npc = "Porteiro do Eanna", onNode = "gilgamesh.door", reaches = "gilgamesh.porter",
                lines = new[]
                {
                    "Para trás. Esta porta é do rei, e hoje ela não se abre.",
                    "Olhe para você: chegou agora e não sabe o nome de nada aqui. O rei parou o tempo " +
                    "desta cidade, e você quer entrar na casa dele sem saber sequer de que a muralha é feita.",
                    "Vá aprender Uruk. A escrita, a leste, na Casa das Tábuas. A cevada, a nordeste, nos " +
                    "campos. O céu, a oeste, no alto. Volte com um pedaço da tábua da cidade, nem que " +
                    "seja um só, e eu abro."
                }
            }
        };
    }
}
