
namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// Player-facing data for the Brazil level (PT-BR). The village is inspired, in a simplified way, by the
    /// 16th-century accounts of the coastal Tupi peoples (Staden, Léry, the Jesuit letters) and by later studies; it does
    /// not portray one specific people. Facts are conservative, widely documented points; where historians disagree
    /// (Tupã, the origin of the name Brasil) the text says so. The team should still review them (see Docs/BRAZIL.md).
    /// </summary>
    internal static class BrazilContent
    {
        internal sealed class Poi
        {
            public string id, displayName, facts, fallback;
        }

        public static readonly Poi[] Pois =
        {
            new Poi
            {
                id = "brazil_mata_atlantica", displayName = "Mata Atlântica",
                facts = "A Mata Atlântica é a floresta que cobria boa parte do litoral do Brasil quando os portugueses chegaram, em 1500.\n" +
                        "É uma das florestas com maior variedade de plantas e animais do planeta. Nela vivem, por exemplo, a onça-pintada, o mico-leão-dourado e a palmeira-juçara.\n" +
                        "Hoje resta cerca de 12% da área original da Mata Atlântica; o resto foi derrubado ao longo dos séculos para dar lugar a plantações, pastos e cidades.\n" +
                        "Grande parte da população brasileira vive hoje na região da Mata Atlântica.",
                fallback = "Bem-vindo à Mata Atlântica! Esta floresta cobria boa parte do litoral do Brasil em 1500. Hoje resta só uma pequena parte dela."
            },
            new Poi
            {
                id = "brazil_povos_tupi", displayName = "Povos Tupi do Litoral",
                facts = "Em 1500, boa parte do litoral do Brasil era ocupada por povos que falavam línguas da família tupi-guarani, como os tupinambás.\n" +
                        "Muito do que se sabe sobre a vida deles naquela época vem de relatos de europeus, como o alemão Hans Staden (1557) e o francês Jean de Léry (1578), e de estudos de arqueologia.\n" +
                        "Os povos indígenas não ficaram no passado: no Censo de 2022 do IBGE, cerca de 1,7 milhão de pessoas se declararam indígenas no Brasil.\n" +
                        "O Censo de 2010 contou 305 povos indígenas no Brasil, falando 274 línguas.",
                fallback = "Esta aldeia é inspirada nos povos tupi que viviam no litoral em 1500. E os povos indígenas continuam aqui: hoje são mais de 300 povos no Brasil."
            },
            new Poi
            {
                id = "brazil_aldeia", displayName = "Aldeia e Malocas",
                facts = "Os relatos do século XVI descrevem aldeias tupinambás formadas por algumas grandes casas coletivas, as malocas, em volta de uma praça.\n" +
                        "As malocas eram compridas e cobertas de folhas de palmeira. Em cada uma moravam muitas famílias juntas, que dormiam em redes.\n" +
                        "Algumas aldeias eram cercadas por paliçadas, cercas feitas de troncos fincados no chão.\n" +
                        "A praça no meio da aldeia era o lugar das reuniões e das cerimônias.",
                fallback = "Estas são as malocas, grandes casas coletivas onde moravam muitas famílias. Repare na praça no meio da aldeia."
            },
            new Poi
            {
                id = "brazil_pintura", displayName = "Pintura e Cerâmica",
                facts = "A tinta vermelha da pintura corporal vem das sementes do urucum, e a tinta preta vem do fruto do jenipapo.\n" +
                        "Os desenhos e os seus significados variam de povo para povo: a pintura pode mostrar quem a pessoa é, marcar festas e rituais e também proteger a pele do sol e dos insetos.\n" +
                        "Os povos tupi faziam potes de barro para cozinhar e para guardar bebidas como o cauim, uma bebida fermentada, muitas vezes feita de mandioca.\n" +
                        "Os arqueólogos chamam de tradição tupiguarani um tipo de cerâmica, muitas vezes pintada de vermelho e preto sobre fundo branco, encontrada em muitas regiões do Brasil.",
                fallback = "O vermelho vem do urucum e o preto, do jenipapo. Cada povo tem seus próprios desenhos e significados."
            },
            new Poi
            {
                id = "brazil_lingua_tupi", displayName = "Língua Tupi",
                facts = "Muitas palavras do português falado no Brasil vêm do tupi, como abacaxi, mandioca, capivara, jacaré, tatu, arara e tucano.\n" +
                        "Abacaxi, por exemplo, vem de palavras tupi que querem dizer algo como \"fruta cheirosa\".\n" +
                        "Na época colonial, uma língua geral baseada no tupi era falada por muita gente no Brasil, inclusive pelos colonos.\n" +
                        "O nheengatu, que vem do tupi antigo, ainda é falado hoje na região do rio Negro, no Amazonas.",
                fallback = "Abacaxi, mandioca, capivara, jacaré, tatu: todas essas palavras vêm do tupi!"
            },
            new Poi
            {
                id = "brazil_roca", displayName = "Roça de Mandioca",
                facts = "Para abrir a roça, derrubava-se um pedaço da mata e queimava-se a vegetação; o que não queimava era amontoado e queimado de novo: a coivara. Depois vinha o plantio.\n" +
                        "Em geral, os homens derrubavam a mata, e as mulheres cuidavam do plantio, da colheita e do preparo da mandioca.\n" +
                        "A mandioca-brava tem um veneno, o ácido cianídrico, e não pode ser comida crua.\n" +
                        "Para tirar o veneno, a raiz é ralada e a massa é espremida no tipiti, um cesto comprido de palha trançada; depois ela é torrada no forno e vira farinha.",
                fallback = "Esta é a roça de mandioca. A mandioca-brava é venenosa crua: é ralada, espremida no tipiti e torrada até virar farinha."
            },
            new Poi
            {
                id = "brazil_rio", displayName = "Rio e Canoas",
                facts = "Os povos tupi usavam canoas para pescar e viajar pelos rios e pelo mar. Elas eram feitas de casca de árvore ou de troncos escavados.\n" +
                        "Pescavam com arco e flecha e com armadilhas de cestaria.\n" +
                        "Para durar mais, o peixe e a carne eram assados devagar sobre o moquém, uma grelha de varas sobre o fogo. Dessa palavra vem o verbo moquear, que existe no português.",
                fallback = "Canoas de casca e de tronco, peixe no moquém: o rio é caminho e comida para a aldeia."
            },
            new Poi
            {
                id = "brazil_rede", displayName = "Rede de Dormir",
                facts = "A rede de dormir foi criada pelos povos indígenas das Américas.\n" +
                        "Na carta de Pero Vaz de Caminha, de 1500, os portugueses já contam que os indígenas dormiam em redes.\n" +
                        "O nome rede foi dado pelos portugueses, por causa da semelhança com as redes de pescar. Em tupi, a rede se chamava iní.\n" +
                        "As redes eram feitas de fios de algodão ou de fibras de palmeiras, como o tucum e o buriti.",
                fallback = "A rede de dormir veio dos povos indígenas! Os portugueses a viram pela primeira vez em 1500."
            },
            new Poi
            {
                id = "brazil_pau_brasil", displayName = "Pau-Brasil",
                facts = "O pau-brasil é uma árvore nativa da Mata Atlântica. Os tupis o chamavam de ibirapitanga, algo como \"árvore vermelha\".\n" +
                        "Do seu tronco se tirava uma tinta vermelha, muito valorizada na Europa para tingir tecidos.\n" +
                        "A explicação mais aceita é que o nome Brasil vem dessa árvore. A palavra \"brasil\" já era usada antes na Europa para madeiras que davam tinta vermelha.\n" +
                        "A extração começou logo depois de 1500: os portugueses davam ferramentas e outros objetos aos indígenas, que cortavam e carregavam os troncos. Essa troca se chama escambo.\n" +
                        "Por causa da exploração, o pau-brasil ficou raro. Desde 1978 ele é a árvore nacional do Brasil.",
                fallback = "Este é o pau-brasil, a árvore de madeira vermelha que, segundo a explicação mais aceita, deu nome ao país."
            },
            new Poi
            {
                id = "brazil_cachoeira", displayName = "Cachoeira da Serra",
                facts = "Na Mata Atlântica, muitos rios descem das serras perto do litoral e formam cachoeiras.\n" +
                        "A floresta ajuda a proteger as nascentes e as margens dos rios, e muitos rios que abastecem cidades brasileiras nascem na Mata Atlântica.\n" +
                        "Para os povos da floresta, os rios eram caminho, fonte de água e lugar de pesca.",
                fallback = "Que cachoeira! Na Mata Atlântica, muitos rios descem das serras, e a floresta protege as nascentes."
            },
            new Poi
            {
                id = "brazil_tupa", displayName = "Cratera de Tupã",
                facts = "Tupã é um nome ligado ao trovão nas línguas tupi e guarani.\n" +
                        "Numa carta de 1549, o padre jesuíta Manuel da Nóbrega escreveu que os tupinambás chamavam os trovões de Tupã.\n" +
                        "Os jesuítas, como José de Anchieta, passaram a usar o nome Tupã para falar do Deus cristão quando ensinavam a religião na língua tupi.\n" +
                        "Por isso, os historiadores discutem como era Tupã antes da chegada dos europeus. Para muitos estudiosos, o nome estava ligado ao trovão e ao relâmpago, e não a um deus criador.\n" +
                        "Em muitas tradições guarani, o criador é Nhanderu, e Tupã aparece ligado ao trovão.",
                fallback = "Este lugar é de Tupã, nome ligado ao trovão nas línguas tupi e guarani. Ouviu esse estrondo?"
            },
        };

        public const string BaseContext =
            "Cenário: a Mata Atlântica, no litoral do Brasil, por volta de 1500, quando chegaram os primeiros europeus. A aldeia do jogo é inspirada, de forma simplificada, " +
            "nos povos de língua tupi que viviam na costa, como os tupinambás, e nos relatos e estudos sobre eles; ela não representa um povo específico.\n" +
            "Objetivo atual: explorar a floresta e a aldeia, conhecer seus lugares e conversar com as pessoas para aprender sobre a vida dos povos tupi e sobre a Mata Atlântica.\n" +
            "Mapa: uma floresta densa cercada por serras. O jogador chega numa plataforma de pedra pintada de vermelho e preto, numa clareira onde várias trilhas se cruzam. " +
            "Ao norte fica a aldeia, cercada por uma paliçada: grandes malocas cobertas de palha em volta da praça, com a fogueira no meio. O morubixaba (o chefe) fica na praça, " +
            "o pajé diante da maloca do norte, a artesã no lado oeste da praça e o ancião, que conta histórias, numa roda de bancos no lado leste. " +
            "A leste da aldeia fica a roça de mandioca, com a casa de farinha. A oeste da aldeia passa o rio, com um porto de canoas; subindo a trilha pela margem do rio, para o norte, " +
            "chega-se a uma cachoeira que desce da serra. Para o sudoeste, uma trilha leva à lagoa onde o rio se alarga, com um acampamento de pesca e redes. " +
            "A oeste do cruzamento, um tronco caído serve de ponte sobre o rio e leva a uma pedra alta, um mirante sobre a floresta.\n" +
            "A sudeste, a trilha passa por um bosque de pau-brasil e chega a uma grande cratera no meio da mata, de paredes cobertas de cristais roxos, onde é sempre noite e trovões ressoam: " +
            "no jogo, é o lugar de Tupã. Uma rampa em espiral desce pela parede até o fundo, onde há três poças de luz e um monte coberto de musgo.";

        // Nodes, quests and dialogues used to live here. They moved to BrazilNarrative.* when the level got a
        // story: the content has one source, and Atlas > Brazil > Update All Content writes the assets from it.
        // What stays here is what the Navigator reads about the world itself: the POI facts and the base context.
    }
}
