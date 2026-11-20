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
