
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
                        "Muitas casas de chá têm uma porta bem pequena, a nijiriguchi, com uns 60 a 70 cm de lado. Todos, até os samurais, precisavam se abaixar para entrar.\n" +
                        "O jardim que leva à casa de chá se chama roji; o visitante lava as mãos num tsukubai, uma bacia de pedra baixa.",
                fallback = "Esta é a casa de chá. Repare na porta pequenininha: todo mundo, até um samurai, precisava se abaixar para entrar."
            },
            new Poi
            {
                id = "japan_bamboo", displayName = "Bambuzal",
                facts = "O bambu está entre as plantas que crescem mais rápido no mundo.\n" +
                        "No Japão, o bambu era usado em cercas, cestos, utensílios e no batedor da cerimônia do chá, o chasen.\n" +
                        "No \"Conto do Cortador de Bambu\", considerado a mais antiga narrativa em prosa (monogatari) que chegou até nós, um velho encontra uma menina pequenina dentro de um bambu brilhante: a princesa Kaguya.",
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
                        "Segundo o Kojiki, essas três deusas nasceram da espada de Susanoo, mastigada por Amaterasu, numa prova entre os dois irmãos.\n" +
                        "O santuário de Itsukushima é Patrimônio Mundial da UNESCO.",
                fallback = "Um torii dentro do mar! Ele lembra o de Itsukushima, um santuário dedicado a três deusas do mar, nascidas da espada de Susanoo."
            },
            new Poi
            {
                id = "japan_storm_island", displayName = "Ilha de Susanoo",
                facts = "Susanoo é o kami das tempestades e do mar na mitologia japonesa. Ele é irmão de Amaterasu, a deusa do sol, e de Tsukuyomi, o deus da lua.\n" +
                        "Suas histórias estão no Kojiki (712) e no Nihon Shoki (720), os livros mais antigos sobre os mitos e a história do Japão.\n" +
                        "Conta o mito que, por causa das bagunças de Susanoo no céu, Amaterasu se escondeu numa caverna e o mundo ficou escuro. Os deuses a convenceram a sair, e Susanoo foi expulso do céu.\n" +
                        "Em Izumo, Susanoo enfrentou Yamata no Orochi, uma serpente de oito cabeças: mandou fazer uma cerca com oito portões e pôr uma tina de saquê forte em cada um. A serpente bebeu, adormeceu e foi vencida.\n" +
                        "Segundo o Kojiki, a lâmina dele se lascou na cauda da serpente e, lá dentro, havia uma espada: a Kusanagi, que ele ofereceu a Amaterasu. Ela é um dos três tesouros sagrados do imperador do Japão.\n" +
                        "Em Izumo, Susanoo fez um poema sobre nuvens e cercas de oito camadas, que a tradição conta como o primeiro waka.",
                fallback = "Esta ilha é de Susanoo, o kami das tempestades e do mar. As oito tinas de saquê lembram a lenda da serpente de oito cabeças."
            },
        };

        public const string BaseContext =
            "Cenário: Japão feudal, no começo do período Edo (por volta de 1600 a 1650, data aproximada), quando o xogunato Tokugawa trouxe uma longa época de paz depois de muitas guerras. " +
            "O mapa junta, de forma simplificada, lugares que na realidade ficavam longe uns dos outros: uma cidade-castelo, um santuário xintoísta, um templo budista, uma casa de chá, " +
            "uma vila de arrozais, uma vila de pescadores e, ao longe, o Monte Fuji.\n" +
            "Objetivo atual: reunir três objetos do mito (um espelho, uma joia e um ramo de sakaki, como os que trouxeram o sol de volta a Amaterasu) para acalmar Susanoo, cuja tempestade sem fim cobre a ilha ao sul, e aprender sobre o Japão feudal conversando com as pessoas do vale.\n" +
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
    }
}
