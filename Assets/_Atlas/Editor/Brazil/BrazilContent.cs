using Atlas.Core;
using Atlas.Dialogue;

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

        public static QuestNodeDefinition[] Nodes() => new[]
        {
            Node("start", "Chegada à Mata Atlântica", new string[0], "",
                "O jogador chegou na plataforma de pedra da clareira, no cruzamento das trilhas. Navin explicou que o objetivo é explorar a floresta e a aldeia e conversar com as pessoas.",
                ""),
            Node("explore.mata", "Mata Atlântica", new[] { "start" }, "brazil_mata_atlantica",
                "O jogador entrou na Mata Atlântica e aprendeu sobre a floresta e o quanto dela resta hoje.",
                "Siga uma das trilhas que saem da clareira e entre na floresta."),
            Node("explore.povos", "Povos Tupi", new[] { "start" }, "brazil_povos_tupi",
                "O jogador chegou à entrada da aldeia e aprendeu sobre os povos tupi do litoral e sobre os povos indígenas de hoje.",
                "Siga a trilha para o norte até a entrada da aldeia."),
            Node("explore.aldeia", "Aldeia e Malocas", new[] { "explore.povos" }, "brazil_aldeia",
                "O jogador chegou à praça da aldeia, cercada pelas malocas. O morubixaba fala das malocas, da paliçada e das festas na praça; o pajé, diante da maloca do norte, fala do maracá e dos trovões, que ele chama de Tupã.",
                "Entre na aldeia e vá até a praça, no meio das malocas. Converse com o morubixaba e com o pajé."),
            Node("explore.pintura", "Pintura e Cerâmica", new[] { "explore.aldeia" }, "brazil_pintura",
                "O jogador visitou a artesã, que fala do urucum, do jenipapo e dos potes de barro.",
                "No lado oeste da praça, converse com a artesã."),
            Node("explore.lingua", "Língua Tupi", new[] { "explore.aldeia" }, "brazil_lingua_tupi",
                "O jogador ouviu o ancião contar os nomes dos bichos e das plantas, palavras tupi que hoje estão no português.",
                "No lado leste da praça, sente-se na roda de bancos e ouça o ancião."),
            Node("explore.roca", "Roça de Mandioca", new[] { "start" }, "brazil_roca",
                "O jogador visitou a roça de mandioca e a casa de farinha. A agricultora fala da coivara, da mandioca-brava e do tipiti.",
                "Saia da aldeia pelo portão leste, ou siga a trilha para o nordeste, até a roça, e converse com a agricultora."),
            Node("explore.rio", "Rio e Canoas", new[] { "start" }, "brazil_rio",
                "O jogador chegou ao porto de canoas no rio, a oeste da aldeia.",
                "Saia da aldeia pelo portão oeste e desça até o porto de canoas."),
            Node("explore.rede", "Rede de Dormir", new[] { "start" }, "brazil_rede",
                "O jogador visitou o acampamento de pesca na lagoa. O pescador fala da pesca, das canoas, do moquém e da rede de dormir.",
                "Siga a trilha para o sudoeste até a lagoa e converse com o pescador."),
            Node("explore.pau_brasil", "Pau-Brasil", new[] { "start" }, "brazil_pau_brasil",
                "O jogador conheceu o pau-brasil, a árvore que, segundo a explicação mais aceita, deu nome ao Brasil.",
                "Siga a trilha para o sudeste até o bosque de pau-brasil."),
            Node("explore.cachoeira", "Cachoeira", new[] { "start" }, "brazil_cachoeira",
                "O jogador chegou à cachoeira que desce da serra, no norte.",
                "Do porto de canoas, siga a trilha para o norte pela margem do rio até a cachoeira."),
            Node("explore.cratera", "Cratera de Tupã", new[] { "start" }, "brazil_tupa",
                "O jogador chegou à beira da cratera de Tupã, onde é sempre noite e trovões ressoam, e viu a rampa em espiral que desce até o fundo.",
                "Siga a trilha para o sudeste, passe pelo bosque de pau-brasil e chegue à beira da cratera."),
        };

        private static QuestNodeDefinition Node(string id, string title, string[] required, string poi, string context, string objective) =>
            new QuestNodeDefinition
            {
                id = id,
                title = title,
                lineId = "main",
                requiredNodes = required,
                triggerPoiId = poi,
                unlockedContext = context,
                objectiveText = objective,
            };

        // ------------------------------------------------------------------ dialogues

        public static DialogueAsset Chief(DialogueAsset asset)
        {
            asset.speakerName = "Morubixaba";
            asset.nodes = new[]
            {
                Line("Seja bem-vindo à nossa aldeia, viajante! Eu sou o morubixaba daqui. O que quer saber?",
                    Choice("O que é um morubixaba?", 1), Choice("Como são essas casas?", 2), Choice("Para que serve a cerca de troncos?", 3), Choice("O que acontece na praça?", 4), Choice("Até logo.", -1)),
                Line("Morubixaba é como chamamos o chefe. Para ser ouvido nas reuniões, um chefe precisa ser respeitado por todos e saber falar bem.",
                    Choice("Como são essas casas?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("São as malocas. Cada uma é comprida e coberta de folhas de palmeira, e nela moram muitas famílias juntas. À noite, todo mundo dorme em redes.",
                    Choice("Para que serve a cerca de troncos?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É a paliçada: troncos fincados no chão, um do lado do outro, em volta da aldeia. Ela protege quem mora aqui.",
                    Choice("O que acontece na praça?", 4), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Na praça fazemos as reuniões e as festas. Nas festas se bebe o cauim, uma bebida fermentada que as mulheres preparam e guardam nas grandes igaçabas de barro.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Shaman(DialogueAsset asset)
        {
            asset.speakerName = "Pajé";
            asset.nodes = new[]
            {
                Line("O céu está inquieto hoje... Eu sou o pajé desta aldeia. O que você procura?",
                    Choice("O que faz um pajé?", 1), Choice("O que é isso na sua mão?", 2), Choice("Que barulho é esse no céu?", 3), Choice("Até logo.", -1)),
                Line("O pajé cuida da saúde das pessoas com plantas e com cantos. Conheço as plantas da mata: as que curam e as que fazem mal.",
                    Choice("O que é isso na sua mão?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É o maracá: uma cabaça com sementes dentro, presa num cabo e enfeitada com penas. O pajé o balança nos cantos e nas cerimônias.",
                    Choice("Que barulho é esse no céu?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Quando o céu ronca assim, dizemos que é Tupã, o trovão. Lá no sudeste, no meio da mata, há um buraco enorme na terra onde o trovão ressoa mesmo com o céu limpo e onde é sempre noite. Poucos têm coragem de descer até lá.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Farmer(DialogueAsset asset)
        {
            asset.speakerName = "Agricultora";
            asset.nodes = new[]
            {
                Line("Olá! Esta é a nossa roça, e hoje é dia de fazer farinha. Quer ver como se faz?",
                    Choice("Como vocês abriram esta roça?", 1), Choice("Essa mandioca se come crua?", 2), Choice("O que é esse cesto comprido?", 3), Choice("Até logo.", -1)),
                Line("Os homens derrubaram as árvores, e depois queimamos tudo. O que não queimou foi amontoado e queimado de novo: é a coivara. Aí plantamos pedaços da rama da mandioca na terra.",
                    Choice("Essa mandioca se come crua?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Nunca! Esta é a mandioca-brava. Crua, ela tem veneno. Primeiro a gente rala a raiz, depois espreme a massa no tipiti para tirar o caldo venenoso e, no fim, torra no forno até virar farinha.",
                    Choice("O que é esse cesto comprido?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É o tipiti, trançado de palha. A gente enche de massa de mandioca, pendura e puxa a ponta de baixo: ele fica comprido e fino e espreme o caldo para fora.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Fisherman(DialogueAsset asset)
        {
            asset.speakerName = "Pescador";
            asset.nodes = new[]
            {
                Line("Ei, devagar, não espante os peixes! Quer saber como se pesca por aqui?",
                    Choice("Como vocês pescam?", 1), Choice("Como se faz uma canoa?", 2), Choice("O que é aquilo amarrado entre as árvores?", 3), Choice("Até logo.", -1)),
                Line("Com arco e flecha, em pé na canoa ou na beira da água, e com armadilhas de cestaria. O peixe que sobra a gente assa devagar no moquém, sobre o fogo baixo, e assim ele dura mais.",
                    Choice("Como se faz uma canoa?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Algumas canoas são feitas de uma grande casca de árvore; outras, de um tronco inteiro escavado. Com elas a gente sobe e desce o rio.",
                    Choice("O que é aquilo amarrado entre as árvores?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É a rede! A gente dorme nela, descansa, se balança... É feita de fios de algodão. Dentro das malocas, cada família tem as suas.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Artisan(DialogueAsset asset)
        {
            asset.speakerName = "Artesã";
            asset.nodes = new[]
            {
                Line("Olá! Estou preparando as tintas. Quer que eu mostre?",
                    Choice("De onde vem a tinta vermelha?", 1), Choice("E a preta?", 2), Choice("Para que servem as pinturas?", 3), Choice("Você faz esses potes?", 4), Choice("Até logo.", -1)),
                Line("Das sementes do urucum. A gente esfrega as sementes e sai esta cor vermelha bem forte.",
                    Choice("E a preta?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Do jenipapo. Do fruto ainda verde se tira um suco que, na pele, vai escurecendo até ficar quase preto. E dura vários dias!",
                    Choice("Para que servem as pinturas?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Cada desenho tem seu sentido. A pintura mostra quem a pessoa é, enfeita para as festas e também protege a pele do sol e dos mosquitos.",
                    Choice("Você faz esses potes?", 4), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Faço, sim, com barro. As grandes igaçabas guardam o cauim para as festas, e as panelas vão para o fogo. Algumas eu pinto de vermelho e preto.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Elder(DialogueAsset asset)
        {
            asset.speakerName = "Ancião";
            asset.nodes = new[]
            {
                Line("Senta, senta. Os mais novos gostam de ouvir os nomes das coisas da mata. Quer ouvir também?",
                    Choice("Que nomes são esses?", 1), Choice("E os bichos do rio?", 2), Choice("Até logo.", -1)),
                Line("Aquele pássaro de bico enorme é o tucano. O de penas vermelhas e azuis, que grita alto, é a arara. E o bicho de casco, que se enrola numa bola, é o tatu.",
                    Choice("E os bichos do rio?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("O grande, de pelo marrom, que come capim na beira da água, é a capivara. O de couro duro e dentes grandes é o jacaré. E a raiz que vira farinha, você já conhece: é a mandioca.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        private static DialogueChoice Choice(string text, int next) => new DialogueChoice { text = text, nextNode = next };
        private static DialogueNode Line(string text, params DialogueChoice[] choices) => new DialogueNode { text = text, choices = choices };
    }
}
