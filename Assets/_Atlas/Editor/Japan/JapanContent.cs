using Atlas.Core;
using Atlas.Dialogue;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// Player-facing data for the Feudal Japan level (PT-BR). Facts are conservative, widely documented points with
    /// sources listed in Docs/JAPAN.md; the team should still review them. Myths are told as myths ("conta o Kojiki").
    /// </summary>
    internal static class JapanContent
    {
        internal sealed class Poi
        {
            public string id, displayName, facts, fallback;
        }

        public static readonly Poi[] Pois =
        {
            new Poi
            {
                id = "japan_sakura", displayName = "Cerejeiras (Sakura)",
                facts = "A cerejeira (sakura) é uma das árvores mais queridas do Japão. Suas flores duram poucos dias na primavera.\n" +
                        "Hanami, que quer dizer \"ver as flores\", é o costume de se reunir sob as cerejeiras floridas para comer, conversar e apreciar as flores.\n" +
                        "No começo o hanami era um passatempo da corte; no período Edo ele se espalhou entre o povo.\n" +
                        "Como florescem e caem muito rápido, as flores de cerejeira são vistas como um símbolo de que a vida é passageira.",
                fallback = "Olha as cerejeiras floridas! No Japão existe o hanami: o costume de se reunir embaixo delas para apreciar as flores, que duram poucos dias."
            },
            new Poi
            {
                id = "japan_castle_town", displayName = "Cidade-Castelo",
                facts = "Em volta dos castelos cresciam as cidades-castelo (jōkamachi). Muitas cidades japonesas de hoje começaram assim, no período Edo.\n" +
                        "Os samurais moravam perto do castelo; mercadores e artesãos tinham suas próprias ruas.\n" +
                        "As casas de mercadores (machiya) eram estreitas e compridas, com a loja na frente. A cortina de pano na porta, a noren, mostrava que a loja estava aberta.\n" +
                        "As torres de vigia de incêndio (hinomi-yagura) ajudavam a avisar sobre o fogo, um grande perigo numa cidade de madeira.",
                fallback = "Esta é a cidade-castelo. Os samurais moravam perto do castelo, e os mercadores tinham suas lojas nestas casas estreitas, as machiya."
            },
            new Poi
            {
                id = "japan_castle", displayName = "Castelo",
                facts = "Os castelos japoneses tinham bases altas de pedra inclinada (ishigaki) e uma torre principal de vários andares, a tenshu.\n" +
                        "Este castelo lembra o Castelo de Himeji, chamado de \"Castelo da Garça Branca\" por causa das paredes brancas de gesso. A torre principal de Himeji ficou pronta em 1609.\n" +
                        "Himeji nunca foi atacado em batalha e chegou inteiro até hoje. Em 1993 foi um dos primeiros lugares do Japão declarados Patrimônio Mundial pela UNESCO.\n" +
                        "Depois da batalha de Sekigahara, em 1600, Tokugawa Ieyasu se tornou xogum em 1603. Começou o período Edo, que durou até 1868, com uma longa época de paz.\n" +
                        "Os peixes dourados no alto do telhado se chamam shachihoko. Acreditava-se que eles protegiam o castelo contra incêndios.",
                fallback = "Que castelo! Repare na base de pedra e nas paredes brancas: ele lembra o Castelo de Himeji, a \"Garça Branca\", cuja torre ficou pronta em 1609."
            },
            new Poi
            {
                id = "japan_forge", displayName = "Forja de Espadas",
                facts = "A katana era feita com tamahagane, um aço obtido de areia de ferro num forno de barro chamado tatara.\n" +
                        "O ferreiro aquecia, martelava e dobrava o aço muitas vezes para tirar as impurezas.\n" +
                        "Antes de temperar a lâmina, ele a cobria com argila, mais grossa nas costas que no fio. O fio ficava duro e as costas flexíveis; a linha que aparece entre os dois se chama hamon.\n" +
                        "No período Edo, os samurais usavam um par de espadas, o daishō: a katana, longa, e a wakizashi, curta.",
                fallback = "Esta é a forja. A katana era feita de tamahagane, um aço especial que o ferreiro dobrava e martelava muitas vezes."
            },
            new Poi
            {
                id = "japan_inari_shrine", displayName = "Santuário Inari",
                facts = "O xintoísmo é a religião tradicional do Japão. Os kami são espíritos e divindades ligados à natureza, a lugares e aos antepassados.\n" +
                        "O torii é o portão que marca a entrada no espaço sagrado de um santuário.\n" +
                        "Inari é o kami do arroz e da prosperidade. As raposas (kitsune) são vistas como suas mensageiras.\n" +
                        "No santuário Fushimi Inari, em Quioto, milhares de torii vermelhos formam túneis pela montanha. Cada um foi doado por uma pessoa ou empresa.\n" +
                        "Antes de rezar, os visitantes lavam as mãos e a boca no chōzuya, a fonte de purificação.\n" +
                        "A shimenawa, uma corda trançada de palha de arroz, marca um lugar ou objeto como sagrado.",
                fallback = "Bem-vindo ao santuário Inari! O torii marca a entrada do espaço sagrado, e as raposas são as mensageiras de Inari, o kami do arroz."
            },
            new Poi
            {
                id = "japan_noh", displayName = "Palco de Nô",
                facts = "O Nô é um teatro japonês com música, dança e máscaras. Ele foi desenvolvido no século XIV por Kan'ami e seu filho Zeami.\n" +
                        "Os atores usam máscaras de madeira; existem cerca de 250 tipos.\n" +
                        "Tradicionalmente, todos os papéis eram feitos por homens.\n" +
                        "No fundo de todo palco de Nô há um pinheiro pintado; fora isso, quase não há cenário.\n" +
                        "O Nô (nōgaku) faz parte da lista de Patrimônio Cultural Imaterial da UNESCO.",
                fallback = "Este é um palco de Nô, um teatro com máscaras criado no século XIV. Repare no pinheiro pintado no fundo do palco!"
            },
            new Poi
            {
                id = "japan_fuji", displayName = "Monte Fuji",
                facts = "O Monte Fuji tem 3.776 metros e é a montanha mais alta do Japão.\n" +
                        "Ele é um vulcão. Sua última erupção foi em 1707, no período Edo, e as cinzas chegaram até a cidade de Edo, a atual Tóquio.\n" +
                        "O Fuji é considerado sagrado desde tempos antigos. Em 2013 foi declarado Patrimônio Mundial pela UNESCO como lugar sagrado e fonte de inspiração artística.\n" +
                        "O artista Hokusai fez a série de gravuras \"Trinta e Seis Vistas do Monte Fuji\", que inclui \"A Grande Onda de Kanagawa\".",
                fallback = "Lá longe, o Monte Fuji! Com 3.776 metros, é a montanha mais alta do Japão e é considerado sagrado há muito tempo."
            },
            new Poi
            {
                id = "japan_temple", displayName = "Templo Budista",
                facts = "O budismo chegou ao Japão no século VI, vindo do reino de Baekje, na Coreia.\n" +
                        "O pagode tem origem nas estupas da Índia, construções feitas para guardar relíquias de Buda.\n" +
                        "O templo Hōryū-ji, perto de Nara, tem alguns dos prédios de madeira mais antigos do mundo, entre eles um pagode de cinco andares.\n" +
                        "Na última noite do ano, o grande sino de muitos templos é tocado 108 vezes (joya no kane).\n" +
                        "No Japão, xintoísmo e budismo convivem: muita gente visita tanto santuários quanto templos.",
                fallback = "Chegamos ao templo budista. O budismo chegou ao Japão no século VI, e o pagode de cinco andares é um símbolo dos templos."
            },
            new Poi
            {
                id = "japan_zen_garden", displayName = "Jardim Zen (Karesansui)",
                facts = "O karesansui é um jardim seco: pedras e cascalho representam montanhas e água, sem usar água de verdade.\n" +
                        "O cascalho é rastelado em linhas que lembram ondas.\n" +
                        "O jardim de pedras do templo Ryōan-ji, em Quioto, provavelmente do fim do século XV, tem 15 pedras. De qualquer ponto da varanda, no máximo 14 aparecem ao mesmo tempo.\n" +
                        "Esses jardins eram usados para contemplação e meditação no zen-budismo.",
                fallback = "Este é um jardim seco, o karesansui. As pedras e o cascalho rastelado representam montanhas e água, sem uma gota de água de verdade."
            },
            new Poi
            {
                id = "japan_tea_house", displayName = "Casa de Chá",
                facts = "A cerimônia do chá (chanoyu ou sadō) é o preparo e o serviço do matcha, chá verde em pó batido com um batedor de bambu.\n" +
                        "Sen no Rikyū (1522–1591) aperfeiçoou o estilo wabi-cha, que valoriza a simplicidade.\n" +
                        "Muitas casas de chá têm uma porta bem pequena, a nijiriguchi, com uns 66 cm de lado. Todos, até os samurais, precisavam se abaixar para entrar.\n" +
                        "O jardim que leva à casa de chá se chama roji; o visitante lava as mãos num tsukubai, uma bacia de pedra baixa.",
                fallback = "Esta é a casa de chá. Repare na porta pequenininha: todo mundo, até um samurai, precisava se abaixar para entrar."
            },
            new Poi
            {
                id = "japan_bamboo", displayName = "Bambuzal",
                facts = "O bambu está entre as plantas que crescem mais rápido no mundo.\n" +
                        "No Japão, o bambu era usado em cercas, cestos, utensílios e no batedor da cerimônia do chá, o chasen.\n" +
                        "No \"Conto do Cortador de Bambu\", uma das narrativas mais antigas do Japão, um velho encontra uma menina pequenina dentro de um bambu brilhante: a princesa Kaguya.",
                fallback = "Que bambuzal! O bambu cresce muito rápido e era usado em quase tudo: cercas, cestos e até no batedor do chá."
            },
            new Poi
            {
                id = "japan_rice", displayName = "Arrozais",
                facts = "O arroz é plantado em campos alagados, os arrozais.\n" +
                        "No Japão feudal, a riqueza era medida em koku de arroz. Um koku tinha cerca de 180 litros, mais ou menos o que uma pessoa comia em um ano.\n" +
                        "O tamanho dos domínios dos senhores feudais (daimyō) era calculado em koku, e os impostos eram cobrados sobre essa produção.\n" +
                        "Inari, o kami do arroz, é honrado em pequenos santuários nas vilas.",
                fallback = "Estes são os arrozais. No Japão feudal, a riqueza era medida em koku de arroz: mais ou menos o que uma pessoa comia em um ano!"
            },
            new Poi
            {
                id = "japan_village", displayName = "Vila dos Agricultores",
                facts = "As casas de fazenda (minka) tinham telhados grossos de palha, bem inclinados para a chuva e a neve escorrerem.\n" +
                        "Na vila de Shirakawa-gō, as casas gasshō-zukuri têm telhados de palha tão inclinados que lembram mãos em oração; a vila é Patrimônio Mundial da UNESCO desde 1995.\n" +
                        "Os armazéns (kura) tinham paredes grossas de barro e gesso para proteger o que guardavam contra o fogo.\n" +
                        "O arroz colhido era pendurado em varais de madeira (hasa) para secar.",
                fallback = "Esta é a vila dos agricultores. Repare nos telhados grossos de palha, bem inclinados para a chuva escorrer."
            },
            new Poi
            {
                id = "japan_harbor", displayName = "Vila de Pescadores",
                facts = "O Japão é um arquipélago com milhares de ilhas, e o mar sempre foi uma fonte de alimento.\n" +
                        "Peixe e arroz eram a base da alimentação de muita gente.\n" +
                        "No período Edo, o comércio com estrangeiros foi muito limitado: os holandeses, por exemplo, só podiam negociar na pequena ilha artificial de Dejima, em Nagasaki.\n" +
                        "As lanternas de pedra nos portos (tōmyōdai) serviam de farol para os barcos à noite.",
                fallback = "Esta é a vila dos pescadores. O Japão é um arquipélago de milhares de ilhas, e o mar sempre foi fonte de comida."
            },
            new Poi
            {
                id = "japan_sea_torii", displayName = "Torii do Mar",
                facts = "No santuário de Itsukushima, na ilha de Miyajima, um grande torii fica dentro do mar e parece flutuar na maré alta.\n" +
                        "Itsukushima é dedicado a três deusas ligadas ao mar, contadas pela tradição como filhas de Susanoo.\n" +
                        "Segundo o Kojiki, essas três deusas nasceram da espada de Susanoo, numa prova entre ele e sua irmã Amaterasu.\n" +
                        "O santuário de Itsukushima é Patrimônio Mundial da UNESCO.",
                fallback = "Um torii dentro do mar! Ele lembra o de Itsukushima, um santuário dedicado a três deusas do mar, filhas de Susanoo."
            },
            new Poi
            {
                id = "japan_storm_island", displayName = "Ilha de Susanoo",
                facts = "Susanoo é o kami das tempestades e do mar na mitologia japonesa. Ele é irmão de Amaterasu, a deusa do sol, e de Tsukuyomi, o deus da lua.\n" +
                        "Suas histórias estão no Kojiki (712) e no Nihon Shoki (720), os livros mais antigos sobre os mitos e a história do Japão.\n" +
                        "Conta o mito que, por causa das bagunças de Susanoo no céu, Amaterasu se escondeu numa caverna e o mundo ficou escuro. Os deuses a convenceram a sair, e Susanoo foi expulso do céu.\n" +
                        "Em Izumo, Susanoo enfrentou Yamata no Orochi, uma serpente de oito cabeças: mandou fazer uma cerca com oito portões e pôr uma tina de saquê forte em cada um. A serpente bebeu, adormeceu e foi vencida.\n" +
                        "Dentro da cauda da serpente, Susanoo encontrou a espada Kusanagi, que depois deu a Amaterasu. Ela é um dos três tesouros sagrados do imperador do Japão.\n" +
                        "Segundo a tradição, Susanoo compôs em Izumo o primeiro poema waka, sobre nuvens e cercas de oito camadas.",
                fallback = "Esta ilha é de Susanoo, o kami das tempestades e do mar. As oito tinas de saquê lembram a lenda da serpente de oito cabeças."
            },
        };

        public const string BaseContext =
            "Cenário: Japão feudal, no começo do período Edo (por volta de 1600 a 1650, data aproximada), quando o xogunato Tokugawa trouxe uma longa época de paz depois de muitas guerras. " +
            "O mapa junta, de forma simplificada, lugares que na realidade ficavam longe uns dos outros: uma cidade-castelo, um santuário xintoísta, um templo budista, uma casa de chá, " +
            "uma vila de arrozais, uma vila de pescadores e, ao longe, o Monte Fuji.\n" +
            "Objetivo atual: explorar a região, conhecer seus lugares e conversar com as pessoas para aprender sobre a cultura do Japão feudal.\n" +
            "Mapa: um vale cercado de montanhas a oeste, ao norte e a leste, que se abre para o mar ao sul. O jogador chega numa plataforma de pedra num cruzamento de estradas, " +
            "entre cerejeiras floridas, com uma pequena estátua de Jizō. Ao longo das estradas há lanternas de pedra, estátuas de Jizō e pequenos santuários. " +
            "Ao norte fica a cidade-castelo: a rua principal com as casas de mercadores, o mercado, a torre de vigia de incêndio, a forja de espadas e, no alto da colina cercada por um fosso, " +
            "o castelo de paredes brancas (a subida é pela escadaria do lado leste). A nordeste, saindo da cidade, um caminho de torii vermelhos sobe a colina até o santuário Inari, " +
            "que tem um palco de Nô; do mirante do santuário se vê o Monte Fuji, ao longe, a noroeste. " +
            "A noroeste, do outro lado do rio, fica o templo budista com o pagode de cinco andares e o jardim zen; chega-se lá pela ponte vermelha ou pela ponte de madeira ao norte. " +
            "A leste ficam a casa de chá, com seu lago e sua ponte, e depois dela o bambuzal. " +
            "A sudoeste, logo depois da ponte vermelha, ficam os arrozais e a vila dos agricultores. A sudeste, a estrada leva à vila de pescadores, no fundo de uma baía.\n" +
            "Ao sul, uma península fecha a baía; perto da ponta dela, uma longa ponte passa por um grande torii dentro do mar e chega a uma ilha rochosa coberta de nuvens de tempestade: a ilha de Susanoo, " +
            "com uma escadaria em zigue-zague até um palco de pedra no topo.";

        public static QuestNodeDefinition[] Nodes() => new[]
        {
            Node("start", "Chegada ao Japão", new string[0], "",
                "O jogador chegou na plataforma de pedra do cruzamento, entre cerejeiras floridas. Navin explicou que o objetivo é explorar o Japão feudal e conversar com as pessoas.",
                ""),
            Node("explore.sakura", "Cerejeiras", new[] { "start" }, "japan_sakura",
                "O jogador viu as cerejeiras floridas perto do cruzamento e aprendeu sobre o hanami.",
                "Conheça as cerejeiras floridas ao redor da plataforma de chegada."),
            Node("explore.castle_town", "Cidade-Castelo", new[] { "start" }, "japan_castle_town",
                "O jogador entrou na cidade-castelo, com as casas de mercadores (machiya), o mercado e a torre de vigia de incêndio.",
                "Siga a estrada para o norte até a cidade-castelo."),
            Node("explore.castle", "Castelo", new[] { "explore.castle_town" }, "japan_castle",
                "O jogador subiu ao pátio do castelo e viu a torre principal (tenshu), a base de pedra (ishigaki) e os shachihoko dourados. O samurai do portão fala de daimyō, xogum e do daishō.",
                "Atravesse o fosso pela passagem ao sul, contorne a colina e suba a escadaria do lado leste do castelo."),
            Node("explore.forge", "Forja de Espadas", new[] { "explore.castle_town" }, "japan_forge",
                "O jogador visitou a forja de espadas. O ferreiro fala do tamahagane, do hamon e da espada lendária Kusanagi.",
                "Procure a forja de espadas no lado leste da rua principal e converse com o ferreiro."),
            Node("explore.shrine", "Santuário Inari", new[] { "start" }, "japan_inari_shrine",
                "O jogador subiu o caminho de torii até o santuário Inari. A miko fala da purificação, das raposas de Inari e do mito de Susanoo e Amaterasu.",
                "Saindo da cidade-castelo, siga a estrada para o nordeste e suba o caminho de torii vermelhos até o santuário Inari."),
            Node("explore.noh", "Palco de Nô", new[] { "explore.shrine" }, "japan_noh",
                "O jogador viu o palco de Nô do santuário. O ator fala de Kan'ami, Zeami e das máscaras.",
                "No santuário Inari, procure o palco de Nô e converse com o ator."),
            Node("explore.fuji", "Monte Fuji", new[] { "start" }, "japan_fuji",
                "O jogador olhou o Monte Fuji do mirante do santuário.",
                "Vá até o mirante na beirada noroeste do santuário Inari para ver o Monte Fuji."),
            Node("explore.temple", "Templo Budista", new[] { "start" }, "japan_temple",
                "O jogador visitou o templo budista, com o pagode de cinco andares e o grande sino. O monge fala da chegada do budismo e das 108 badaladas.",
                "Atravesse a ponte vermelha a oeste e siga a estrada para o norte até o templo budista."),
            Node("explore.zen_garden", "Jardim Zen", new[] { "explore.temple" }, "japan_zen_garden",
                "O jogador viu o jardim seco (karesansui) do templo, com quinze pedras em cinco grupos.",
                "No templo, procure o jardim de pedras e cascalho ao lado do salão principal."),
            Node("explore.tea_house", "Casa de Chá", new[] { "start" }, "japan_tea_house",
                "O jogador visitou a casa de chá e seu jardim. O mestre do chá fala do matcha, de Sen no Rikyū e da porta nijiriguchi.",
                "Siga a estrada para o leste até o jardim com lago e converse com o mestre do chá."),
            Node("explore.bamboo", "Bambuzal", new[] { "start" }, "japan_bamboo",
                "O jogador caminhou pelo bambuzal.",
                "Siga o caminho a leste da casa de chá até o bambuzal."),
            Node("explore.rice", "Arrozais", new[] { "start" }, "japan_rice",
                "O jogador viu os arrozais alagados e aprendeu sobre o koku.",
                "Atravesse a ponte vermelha a oeste e siga a estrada para o sudoeste até os arrozais."),
            Node("explore.village", "Vila dos Agricultores", new[] { "start" }, "japan_village",
                "O jogador visitou a vila dos agricultores. A agricultora fala dos campos alagados, do koku e do pequeno santuário de Inari.",
                "Entre na vila no meio dos arrozais e converse com a agricultora."),
            Node("explore.harbor", "Vila de Pescadores", new[] { "start" }, "japan_harbor",
                "O jogador chegou à vila de pescadores. O pescador fala do mar, do torii de Itsukushima e da ilha de Susanoo.",
                "Siga a estrada para o sudeste até a vila de pescadores, no fundo da baía, e converse com o pescador."),
            Node("explore.sea_torii", "Torii do Mar", new[] { "start" }, "japan_sea_torii",
                "O jogador atravessou a ponte e passou pelo grande torii dentro do mar.",
                "Siga a estrada para o sul pela península até a longa ponte que entra no mar."),
            Node("explore.storm_island", "Ilha de Susanoo", new[] { "explore.sea_torii" }, "japan_storm_island",
                "O jogador chegou à ilha de Susanoo, coberta de nuvens de tempestade, e viu a escadaria que sobe até o palco de pedra cercado por oito portões com tinas de saquê.",
                "Atravesse a ponte até o fim e chegue à ilha das tempestades."),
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

        public static DialogueAsset Samurai(DialogueAsset asset)
        {
            asset.speakerName = "Samurai";
            asset.nodes = new[]
            {
                Line("Alto lá, viajante! Este é o castelo do nosso senhor, o daimyō. Veio admirar a Garça Branca?",
                    Choice("O que é um daimyō?", 1), Choice("Por que as paredes são brancas?", 2), Choice("Até logo.", -1)),
                Line("O daimyō é um senhor feudal. Ele governa um domínio e deve lealdade ao xogum, que governa o país a partir de Edo. A riqueza de cada domínio é medida em koku de arroz.",
                    Choice("E você, o que faz aqui?", 3), Choice("Me fale do castelo.", 2), Choice("Até logo.", -1)),
                Line("As paredes são cobertas de gesso branco, que também ajuda a proteger a madeira do fogo. A base de pedra, o ishigaki, é inclinada e difícil de escalar. E os peixes dourados lá no alto, os shachihoko, dizem que protegem o castelo contra incêndios.",
                    Choice("E você, o que faz aqui?", 3), Choice("O que é um daimyō?", 1), Choice("Até logo.", -1)),
                Line("Sou um samurai a serviço do daimyō. Desde que os Tokugawa trouxeram a paz ao país, muitos samurais trabalham como guardas e funcionários. Repare nas minhas duas espadas: a longa é a katana e a curta, a wakizashi. Esse par se chama daishō.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Miko(DialogueAsset asset)
        {
            asset.speakerName = "Miko";
            asset.nodes = new[]
            {
                Line("Seja bem-vindo ao santuário de Inari! Eu sou uma miko e ajudo nos rituais do santuário. Já se purificou no chōzuya?",
                    Choice("Como se faz a purificação?", 1), Choice("Quem é Inari?", 2), Choice("Conhece histórias dos kami?", 3), Choice("Até logo.", -1)),
                Line("Com a concha de madeira, lave a mão esquerda e depois a direita. Despeje um pouco de água na mão e enxágue a boca, sem encostar a boca na concha. Assim você chega puro diante do kami.",
                    Choice("Quem é Inari?", 2), Choice("Por que há tantos torii?", 4), Choice("Até logo.", -1)),
                Line("Inari é o kami do arroz e da prosperidade. As raposas de pedra são suas mensageiras. Muitas delas seguram uma chave na boca: a chave do celeiro de arroz.",
                    Choice("Por que há tantos torii?", 4), Choice("Conhece histórias dos kami?", 3), Choice("Até logo.", -1)),
                Line("A mais famosa é a de Susanoo, o kami das tempestades. Ele aprontou tanto no céu que sua irmã Amaterasu, a deusa do sol, se escondeu numa caverna, e o mundo ficou escuro. Os deuses fizeram uma festa na entrada, ela espiou, curiosa, e foi puxada para fora. Susanoo foi expulso do céu... Dizem que as tempestades daquela ilha no mar são obra dele.",
                    Choice("O que aconteceu com Susanoo depois?", 5), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Cada torii vermelho foi doado por alguém, como agradecimento ou pedido de prosperidade. No grande santuário de Fushimi Inari, em Quioto, são milhares, formando túneis pela montanha.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Na terra de Izumo, ele protegeu a jovem Kushinada de Yamata no Orochi, uma serpente de oito cabeças. Mandou cercar o lugar com oito portões e deixar uma tina de saquê bem forte em cada um. A serpente bebeu tudo, adormeceu, e Susanoo a venceu. Dentro da cauda dela, encontrou a espada Kusanagi.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Monk(DialogueAsset asset)
        {
            asset.speakerName = "Monge";
            asset.nodes = new[]
            {
                Line("Paz, viajante. Este é um templo budista. Quer saber mais sobre ele?",
                    Choice("Como o budismo chegou ao Japão?", 1), Choice("Para que serve o pagode?", 2), Choice("E esse sino enorme?", 3), Choice("Até logo.", -1)),
                Line("Ele veio do continente. No século VI, o reino de Baekje, na Coreia, enviou à corte japonesa imagens de Buda e textos sagrados. Desde então, o budismo convive com os kami do xintoísmo.",
                    Choice("Para que serve o pagode?", 2), Choice("E o jardim de pedras?", 4), Choice("Até logo.", -1)),
                Line("O pagode tem origem nas estupas da Índia, feitas para guardar relíquias de Buda. Seus andares de madeira são encaixados com muita técnica. O pagode do templo Hōryū-ji está entre os prédios de madeira mais antigos do mundo.",
                    Choice("E esse sino enorme?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É o bonshō, o grande sino do templo. Ele não tem badalo por dentro: nós o tocamos com aquele tronco pendurado. Na última noite do ano, ele soa 108 vezes.",
                    Choice("Por que 108?", 5), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É um karesansui, um jardim seco. As pedras são montanhas ou ilhas, e o cascalho rastelado é a água. Contemplar o jardim ajuda a acalmar a mente, como na meditação zen.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Segundo a tradição budista, são 108 os desejos e as paixões que perturbam as pessoas. Cada badalada ajuda a deixar um deles para trás.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset TeaMaster(DialogueAsset asset)
        {
            asset.speakerName = "Mestre do Chá";
            asset.nodes = new[]
            {
                Line("Seja bem-vindo à minha casa de chá. Aceita uma tigela de matcha?",
                    Choice("O que é matcha?", 1), Choice("Por que a porta é tão pequena?", 2), Choice("Quem criou essa cerimônia?", 3), Choice("Até logo.", -1)),
                Line("É chá verde moído até virar pó. Ponho o pó na tigela, despejo água quente e bato com um batedor de bambu, o chasen, até fazer espuma.",
                    Choice("Por que a porta é tão pequena?", 2), Choice("Quem criou essa cerimônia?", 3), Choice("Até logo.", -1)),
                Line("É a nijiriguchi. Para entrar, todos precisam se abaixar: o mercador e também o samurai, que deixa as espadas do lado de fora. Aqui dentro, todos são iguais diante de uma tigela de chá.",
                    Choice("Quem criou essa cerimônia?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("O chá veio da China há muitos séculos, mas foi o mestre Sen no Rikyū, no século XVI, quem aperfeiçoou o estilo wabi: simples e tranquilo, que encontra beleza nas coisas modestas.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Farmer(DialogueAsset asset)
        {
            asset.speakerName = "Agricultora";
            asset.nodes = new[]
            {
                Line("Bom dia! O arroz está crescendo bem nestes campos alagados. Já viu um arrozal de perto?",
                    Choice("Por que o campo fica alagado?", 1), Choice("Para que tanto arroz?", 2), Choice("Por que há um torii pequeno na vila?", 3), Choice("Até logo.", -1)),
                Line("O arroz gosta de água. Alagamos os campos e plantamos as mudas uma a uma, em fileiras. Os canais trazem água do rio, e a roda d'água ajuda a levar a água para os campos.",
                    Choice("Para que tanto arroz?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Arroz é comida, mas também é imposto e riqueza! Uma parte da colheita vai para o senhor do domínio. A riqueza dos domínios é medida em koku: um koku é mais ou menos o arroz que uma pessoa come em um ano.",
                    Choice("Por que há um torii pequeno na vila?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É o nosso pequeno santuário de Inari, o kami do arroz. Pedimos uma boa colheita e agradecemos quando ela vem. E aquele boneco no campo é o kakashi, o espantalho, que espanta os pássaros.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Fisherman(DialogueAsset asset)
        {
            asset.speakerName = "Pescador";
            asset.nodes = new[]
            {
                Line("Ei, cuidado com as redes! O mar está calmo aqui, mas olhe aquela ilha lá longe, no meio das nuvens...",
                    Choice("O que há naquela ilha?", 1), Choice("Como é a vida de pescador?", 2), Choice("Por que há um torii dentro do mar?", 3), Choice("Até logo.", -1)),
                Line("Ali as tempestades nunca param. Os mais velhos dizem que é a ilha de Susanoo, o kami das tempestades e do mar. No alto há um palco de pedra cercado por oito portões, cada um com uma tina de saquê, como na lenda da serpente de oito cabeças.",
                    Choice("Quem é Susanoo?", 4), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Saímos cedo nos barcos e voltamos com peixe para a cidade. Peixe e arroz são a base da nossa comida. As redes secam nos varais, e a lanterna de pedra no fim do cais guia os barcos à noite.",
                    Choice("O que há naquela ilha?", 1), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Em Itsukushima, na ilha de Miyajima, existe um torii assim, dentro do mar. Na maré alta, ele parece flutuar! Aquele santuário é dedicado a três deusas do mar, que as histórias contam como filhas de Susanoo.",
                    Choice("Quem é Susanoo?", 4), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É o irmão de Amaterasu, a deusa do sol. As histórias dele estão no Kojiki e no Nihon Shoki, livros escritos há quase mil anos. É um kami forte e impetuoso, mas também um herói: venceu a serpente Yamata no Orochi.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset Swordsmith(DialogueAsset asset)
        {
            asset.speakerName = "Ferreiro";
            asset.nodes = new[]
            {
                Line("Bem-vindo à minha forja! Ouviu o martelo? Estou dobrando o aço de uma nova katana.",
                    Choice("Como se faz uma katana?", 1), Choice("O que é aquela linha na lâmina?", 2), Choice("Existe alguma espada lendária?", 3), Choice("Até logo.", -1)),
                Line("Tudo começa com o tamahagane, um aço feito de areia de ferro num grande forno de barro, o tatara. Eu aqueço, martelo e dobro o aço muitas vezes para tirar as impurezas. Depois dou forma à lâmina.",
                    Choice("O que é aquela linha na lâmina?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("É o hamon! Antes de mergulhar a lâmina quente na água, eu a cubro com argila, grossa nas costas e fina no fio. O fio fica duro e afiado, as costas ficam flexíveis, e entre os dois aparece essa linha.",
                    Choice("Existe alguma espada lendária?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("A mais famosa é a Kusanagi! Conta o Kojiki que Susanoo a encontrou dentro da cauda da serpente de oito cabeças. Ela é um dos três tesouros sagrados do imperador, junto com um espelho e uma joia.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset NohActor(DialogueAsset asset)
        {
            asset.speakerName = "Ator de Nô";
            asset.nodes = new[]
            {
                Line("Ah, um visitante! Logo mais teremos uma apresentação de Nô neste palco.",
                    Choice("O que é o Nô?", 1), Choice("Por que vocês usam máscaras?", 2), Choice("Por que há um pinheiro pintado?", 3), Choice("Até logo.", -1)),
                Line("É um teatro muito antigo, com dança, canto e música de flautas e tambores. Foi criado no século XIV por Kan'ami e seu filho Zeami, que também escreveu muitas peças e textos sobre a arte de atuar.",
                    Choice("Por que vocês usam máscaras?", 2), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("As máscaras de madeira mostram deuses, demônios, mulheres, velhos... Há cerca de 250 tipos. Com uma pequena inclinação da cabeça, a mesma máscara parece sorrir ou chorar.",
                    Choice("Por que há um pinheiro pintado?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("O pinheiro pintado no fundo está em todo palco de Nô. Fora ele, quase não há cenário: os gestos dos atores e a imaginação do público fazem o resto.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        private static DialogueChoice Choice(string text, int next) => new DialogueChoice { text = text, nextNode = next };
        private static DialogueNode Line(string text, params DialogueChoice[] choices) => new DialogueNode { text = text, choices = choices };
    }
}
