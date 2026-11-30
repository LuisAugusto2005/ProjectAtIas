using System;
using Atlas.Dialogue;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// The talkers. Each Talk below is a state matrix: the openers are the rows (first match wins, most
    /// specific first), the greeting nodes are the lines. Node 0 is the neutral menu used when nothing matches.
    /// </summary>
    internal static partial class MesopotamiaContent
    {
        /// <summary>Asset file, name shown in game, nodes.</summary>
        public static readonly (string file, string speaker, Func<DialogueNode[]> nodes)[] Dialogues =
        {
            ("Gate Guard", "Guarda do Portão", () => GateGuard().Nodes()),
            ("Boatman", "Barqueiro", () => Boatman().Nodes()),
            ("Merchant", "Mercador", () => Merchant().Nodes()),
            ("Resident", "Moradora", () => Resident().Nodes()),
            ("Scribe", "Escriba", () => Scribe().Nodes()),
            ("Farmer", "Agricultor", () => Farmer().Nodes()),
            ("Priest of Anu", "Sacerdote de Anu", () => AnuPriest().Nodes()),
            ("Priestess", "Sacerdotisa", () => Priestess().Nodes()),
            ("Temple Guard", "Porteiro do Eanna", () => TempleGuard().Nodes()),
            ("Gilgamesh", "Gilgamesh", () => Gilgamesh().Nodes()),
            // Coisas, não pessoas: o jogador aperta E nelas igual. Ver PropInteractable.
            ("Bitumen Pot", "Pote de betume", () => BitumenPot().Nodes()),
            ("Clay Bank", "Margem do canal", () => ClayBank().Nodes()),
            ("Scribe Desk", "Mesa do Escriba", () => ScribeDesk().Nodes()),
            ("Reed Bucket", "Balde de junco", () => ReedBucket().Nodes()),
            ("Shaduf Lever", "Shaduf", () => ShadufLever().Nodes()),
            ("Brick Mould", "Forma de tijolo", () => BrickMould().Nodes()),
            ("Eanna Brazier", "Braseiro do Eanna", () => EannaBrazier().Nodes()),
            ("Anu Altar", "Altar de Anu", () => AnuAltar().Nodes()),
            // Estações dos minijogos: o minijogo abre quando a conversa acaba.
            ("Receipt Station", "Tábua do recibo", () => ReceiptStation().Nodes()),
            ("Cone Mosaic", "Mosaico de cones", () => ConeMosaic().Nodes())
        };

        /// <summary>
        /// What each person says over their own head when the conversation closes, by the goodbye option
        /// or by Esc. One line per person, kept short because it is read in a bubble and not in the box,
        /// and written to hold in every state — there is only one, so it cannot speak of a quest step.
        /// <para>
        /// People only: a pot does not say goodbye, and Gilgamesh ends his conversation in a duel, where
        /// nothing is said over anyone's head. The nine names here are the ones
        /// <c>MesopotamiaPuzzleSetup.GiveAsides</c> gives a mouth to.
        /// </para>
        /// </summary>
        internal static readonly (string file, string line)[] Farewells =
        {
            ("Gate Guard", "Siga em frente. Eu fico no portão."),
            ("Boatman", "Boa viagem. E cuidado onde pisa."),
            ("Merchant", "Volte sempre, viajante! Volte sempre."),
            ("Resident", "Volte quando quiser. Sempre tem tâmaras."),
            ("Scribe", "Vá. Os sinais não se escrevem sozinhos."),
            ("Farmer", "Vá. O campo não anda sozinho."),
            ("Priest of Anu", "Que o céu de Anu te acompanhe."),
            ("Priestess", "Fale baixo ao sair. Inanna escuta."),
            ("Temple Guard", "Vá, viajante. O Eanna não vai a lugar nenhum.")
        };

        /// <summary>The person's farewell, or empty for anyone who has none.</summary>
        internal static string FarewellFor(string file)
        {
            foreach (var (name, line) in Farewells)
                if (name == file) return line;
            return string.Empty;
        }

        private static Talk TalkFor(string file)
        {
            switch (file)
            {
                case "Gate Guard": return GateGuard();
                case "Boatman": return Boatman();
                case "Merchant": return Merchant();
                case "Resident": return Resident();
                case "Scribe": return Scribe();
                case "Farmer": return Farmer();
                case "Priest of Anu": return AnuPriest();
                case "Priestess": return Priestess();
                case "Temple Guard": return TempleGuard();
                case "Gilgamesh": return Gilgamesh();
                case "Bitumen Pot": return BitumenPot();
                case "Clay Bank": return ClayBank();
                case "Scribe Desk": return ScribeDesk();
                case "Reed Bucket": return ReedBucket();
                case "Shaduf Lever": return ShadufLever();
                case "Brick Mould": return BrickMould();
                case "Eanna Brazier": return EannaBrazier();
                case "Anu Altar": return AnuAltar();
                case "Receipt Station": return ReceiptStation();
                case "Cone Mosaic": return ConeMosaic();
                default: throw new ArgumentException("No talk for " + file);
            }
        }

        // ------------------------------------------------ Guarda do Portão

        private static Ch[] GuardMenu() => new[]
        {
            C("Quero entrar na cidade.", "q", nodes: A("!city_gate", "!access_quest")),
            C("Quero entrar na cidade.", "q", nodes: A("!city_gate", "access_quest.sealed")),
            C("O Mercador mandou este jarro d'água.", "jar", nodes: A("side.merchant.accept", "!side.merchant"),
                items: A("item.water_jar"), reaches: A("side.merchant")),
            Info("Me fale da muralha.", "wall", nodes: A("city_gate")),
            Bye()
        };

        private static Talk GateGuard()
        {
            var t = new Talk();
            t.Node("menu", "Pois não, viajante?", GuardMenu());
            t.Node("hi", "Alto lá, viajante! Esta é Uruk, a cidade das muralhas fortes. Quem vem de fora tem de provar que conhece a cidade.", GuardMenu());
            t.Node("sent", "Ainda por aqui? O Barqueiro, lá no porto, ao sul, conhece esta muralha melhor do que eu. Fale com ele antes de me responder de novo.", GuardMenu());
            t.Node("back", "Voltou do porto! Então o Barqueiro te contou alguma coisa. Quer tentar de novo?", GuardMenu());
            t.Node("through", "Pode passar, você já provou que conhece Uruk. O mercado é logo à frente.", GuardMenu());
            t.Node("thanks", "Aquela água do Mercador foi um alívio, e o selo já é seu. Pode passar quando quiser.", GuardMenu());
            t.Node("carry", "Isso que você carrega não me serve de nada. Diga, o que quer saber?", GuardMenu());
            t.Node("carryBit", "Esse pote de betume é do Barqueiro, lá no porto, ao sul. Leve a ele, que o casco dele está vazando.", GuardMenu());
            t.Node("eanna", "O Eanna abriu o portão! Em todos estes anos, nunca vi isso. A tábua da cidade está quase inteira.", GuardMenu());
            t.Node("after", "Dizem que o rei está calmo lá em cima, e a cidade voltou a andar. O portão fica aberto hoje.", GuardMenu());

            // 1: a pergunta. Errar manda ao Barqueiro; depois de vedado o barco, a resposta certa tem sua variante.
            t.Node("q", "Só entra quem conhece a cidade. De que é feita esta muralha, e quem a ergueu, segundo a tradição?",
                C("Tijolos de barro secos ao sol. A tradição diz que foi o rei Gilgamesh.", "ok",
                    nodes: A("!access_quest.sealed"), reaches: A("city_gate")),
                C("O Barqueiro me contou: tijolos de barro secos ao sol, e a tradição diz que foi Gilgamesh.", "ok_boat",
                    nodes: A("access_quest.sealed"), reaches: A("city_gate")),
                C("Pedras das montanhas, empilhadas pelo deus Anu.", "wrong", nodes: A("!access_quest.sealed"),
                    reaches: A("access_quest")),
                C("Troncos de cedro, trazidos pelos pastores.", "wrong", nodes: A("!access_quest.sealed"),
                    reaches: A("access_quest")),
                C("Não sei.", "wrong", nodes: A("!access_quest.sealed"), reaches: A("access_quest")),
                Bye("Volto depois."));
            t.Node("ok", "Isso mesmo. Tijolo por tijolo, a cidade inteira saiu do barro. Pode passar: o mercado fica logo à frente.", Bye("Obrigado, guarda."));
            t.Node("ok_boat", "O Barqueiro, é? Ele sabe mesmo. Tijolo por tijolo, a cidade saiu do barro. Pode passar: o mercado fica logo à frente.", Bye("Obrigado, guarda."));
            t.Node("wrong", "Não é bem assim. Quem conhece esta muralha de todos os lados é o Barqueiro, lá no porto, ao sul. Fale com ele e volte.", Bye("Vou procurar o Barqueiro."));
            t.Node("wall", "São uns nove quilômetros de muralha em volta da cidade. A história do rei convida quem chega a subir nela e olhar os tijolos.", Bye("Obrigado."));
            t.Node("jar", "Água, enfim! Estou no sol desde cedo. O Mercador deixou um selo comigo e disse que seria seu quando a água chegasse. Tome.", Bye("Obrigado, guarda."));

            // Linhas de entrada, da mais específica para a padrão.
            t.Open("jar", nodes: A("side.merchant.accept", "!side.merchant"), items: A("item.water_jar"),
                reaches: A("side.merchant"));
            t.Open("after", nodes: A("battle"));
            t.Open("eanna", nodes: A("eanna_gate"));
            t.Open("carryBit", nodes: A("!city_gate"), items: A("item.bitumen"));
            t.OpenCarrying("carry", A("!city_gate"), "item.water_jar", "item.bitumen");
            t.Open("thanks", nodes: A("city_gate", "side.merchant"));
            t.Open("through", nodes: A("city_gate"));
            t.Open("back", nodes: A("access_quest.sealed"));
            t.Open("sent", nodes: A("access_quest"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Barqueiro

        private static Ch[] BoatmanMenu() => new[]
        {
            C("Seu barco está vazando. Posso ajudar?", "need", nodes: A("!access_quest"),
                reaches: A("access_quest")),
            C("Aqui está o betume.", "sealed", nodes: A("access_quest", "!access_quest.sealed"),
                items: A("item.bitumen"), reaches: A("access_quest.sealed")),
            C("Me lembre a resposta do guarda.", "answer", nodes: A("access_quest.sealed", "!city_gate")),
            C("O que você faz aqui em cima?", "top", nodes: A("battle", "!ending")),
            Info("Me fale do rio.", "river", "lore.boats", nodes: A("!battle")),
            Info("De que é feito o seu barco?", "boat", "lore.boats", nodes: A("!battle")),
            Bye()
        };

        private static Talk Boatman()
        {
            var t = new Talk();
            t.Node("menu", "Pois não? O cais está molhado, cuidado onde pisa.", BoatmanMenu());
            t.Node("hi", "Cuidado onde pisa, o cais está molhado. Este é o Eufrates, a estrada da cidade inteira.", BoatmanMenu());
            t.Node("waiting", "O pote de betume ficou lá na ponta do cais. Sem ele o casco continua bebendo o rio.", BoatmanMenu());
            t.Node("done", "O barco está firme, graças a você. Já respondeu ao guarda?", BoatmanMenu());
            t.Node("passed", "Já entrou, é? Passou pelo guarda sem mim. Mesmo assim, me ajuda com o barco? O meu barco ainda faz água: se me trouxer o betume da ponta do cais, eu agradeço.", BoatmanMenu());
            t.Node("carry", "Esse peso que você leva não é para o meu barco. Mas diga, em que posso ajudar?", BoatmanMenu());
            t.Node("topA", "O rei me chamou aqui para cima. Eu, que só conheço o rio! Daqui ele parece uma estrada de prata.", BoatmanMenu());

            t.Node("need", "O casco de junco está fazendo água, e o pote de betume ficou lá na ponta do cais. Se você o trouxer, eu vedo o barco e te conto o que o guarda quer saber.", Bye("Vou buscar o betume."));
            t.Node("sealed", "Betume bom, grosso. Uma camada por dentro e o junco para de beber o rio. Sabe, uma vez levei um rei triste até o fim do mundo, e de volta.", C("E a resposta do guarda?", "answer", nodes: A("!city_gate")),
                C("Eu já entrei, mas conte a resposta mesmo assim.", "answer", nodes: A("city_gate")), Bye("Obrigado, barqueiro."));
            t.Node("answer", "A muralha é de tijolos de barro secos ao sol, iguais aos da olaria lá fora. E a tradição diz que quem a ergueu foi o rei Gilgamesh.", Bye("Obrigado, barqueiro."));
            t.Node("river", "Dois grandes rios atravessam esta terra: o Eufrates e o Tigre. Muito tempo depois, os gregos a chamaram de Mesopotâmia, a terra entre rios.", C("De que é feito o seu barco?", "boat"), Bye());
            t.Node("boat", "De junco, vedado com betume para a água não entrar. O rio leva grãos, tijolos, cerâmica e gente: é muito mais fácil que carregar por terra.", C("Me fale do rio.", "river"), Bye());
            t.Node("top", "O rei me chamou aqui para cima. Eu, que só conheço o rio! Daqui ele parece uma estrada de prata, e a muralha, um abraço em volta da cidade.", Bye());

            // O barco volta a falar no topo do zigurate: a resposta ao convite do rei muda com as decisões.
            t.Node("endA", "Subir a muralha e olhar tijolo por tijolo. Vou, rei. E digo mais: os campos têm água, e a aldeia também bebe. Isso eu vi do cais.", Bye());
            t.Node("endB", "Subir a muralha e olhar tijolo por tijolo. Vou, rei. Se a cidade é o que fica, eu quero ver a cidade inteira, até onde ainda falta água.", Bye());

            t.Open("sealed", nodes: A("access_quest", "!access_quest.sealed"), items: A("item.bitumen"),
                reaches: A("access_quest.sealed"));
            t.Open("endA", nodes: A("ending"), flags: A("partilha"));
            t.Open("endB", nodes: A("ending"));
            t.Open("topA", nodes: A("battle"));
            t.OpenCarrying("carry", A("access_quest", "!access_quest.sealed"), "item.bitumen");
            t.Open("waiting", nodes: A("access_quest", "!access_quest.sealed"));
            t.Open("done", nodes: A("access_quest.sealed", "!city_gate"));
            t.Open("passed", nodes: A("city_gate", "!access_quest.sealed"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Mercador

        private static Ch[] MerchantMenu() => new[]
        {
            Info("De muito longe?", "far"),
            Info("Como as pessoas pagam?", "pay", "lore.silver"),
            C("Precisa de ajuda?", "task", nodes: A("!side.merchant.accept")),
            C("Pode me dar outro jarro? Perdi o seu.", "again", nodes: A("side.merchant.accept", "!side.merchant"),
                items: A("!item.water_jar"), grants: A("item.water_jar")),
            Bye()
        };

        private static Talk Merchant()
        {
            var t = new Talk();
            t.Node("menu", "Pois não? Tecidos, cerâmica, tâmaras e tesouros de muito longe.", MerchantMenu());
            t.Node("hi", "Bem-vindo, bem-vindo! Tecidos, cerâmica, tâmaras... e tesouros de muito longe.", MerchantMenu());
            t.Node("gone", "E o jarro? O guarda está no sol esperando. Vá, vá, a água não se entrega sozinha.", MerchantMenu());
            t.Node("lost", "Sem o jarro na mão? Não se preocupe, tenho outro cheio. Mas leve com cuidado.", MerchantMenu());
            t.Node("done", "O guarda te deu o selo? Ótimo. Quem entrega água no sol faz amigos e bons negócios.", MerchantMenu());
            t.Node("carry", "Isso que você carrega não é meu, hein? Mas se quiser trocar uma ideia, estou aqui.", MerchantMenu());
            t.Node("shareA", "Todo mundo comenta a água dos canais, que chegou até a aldeia de junco. Bom para o comércio: junco e cevada passam por aqui.", MerchantMenu());
            t.Node("shareB", "Os campos da cidade voltaram a dar cevada, e já chega ao mercado. Mas dizem que a aldeia de junco está seca. Má sorte para quem vende junco.", MerchantMenu());
            t.Node("after", "A cidade respira de novo, e o mercado está cheio. Fico com a pedra azul e com a boa memória deste dia.", MerchantMenu());

            t.Node("far", "Nossa terra tem solo fértil, mas pouca pedra, madeira e metal. Por isso trocamos grãos e tecidos por cobre, madeira e pedras preciosas de outras terras.",
                Info("Que pedra azul é essa?", "lapis", "lore.lapis"), Bye());
            t.Node("lapis", "Lápis-lazúli! Vem de montanhas distantes, muito a leste. Templos e reis adoram essa pedra.", C("Como as pessoas pagam?", "pay"), Bye());
            t.Node("pay", "Com cevada, nas compras pequenas. Nos negócios maiores, com prata pesada na balança. O siclo é um peso de prata, não uma moeda.", C("Tenho outra pergunta.", "menu"), Bye("Obrigado, mercador."));
            t.Node("task", "Preciso, e as suas pernas são mais novas que as minhas. O Guarda do Portão está no sol desde cedo, e eu deixei um selo com ele. Leve este jarro d'água: ele te entrega o selo, e o selo fica com você.",
                C("Eu levo.", null, grants: A("item.water_jar"), reaches: A("side.merchant.accept")),
                Bye("Agora não."));
            t.Node("again", "Aqui, outro jarro, cheio até a boca. Não derrame no caminho!", Bye("Obrigado."));

            t.Echo("shareA", "echo.merchant.b", A("line_b.complete"), A("partilha"));
            t.Echo("shareB", "echo.merchant.b", A("line_b.complete"), A("partilha=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("gone", nodes: A("side.merchant.accept", "!side.merchant"), items: A("item.water_jar"));
            t.Open("lost", nodes: A("side.merchant.accept", "!side.merchant"), items: A("!item.water_jar"));
            t.OpenCarrying("carry", A("!side.merchant.accept"), "item.water_jar");
            t.Open("done", nodes: A("side.merchant"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Moradora

        private static Ch[] ResidentMenu() => new[]
        {
            C("Aceito as tâmaras, obrigado!", "dates", nodes: A("!side.residents"), reaches: A("side.residents")),
            Info("O que vocês comem no dia a dia?", "daily", "lore.daily_barley"),
            Bye()
        };

        private static Talk Resident()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", ResidentMenu());
            t.Node("hi", "Bom dia! Está com fome? Hoje tem tâmaras: doces, e fáceis de guardar.", ResidentMenu());
            t.Node("took", "Gostou das tâmaras? Se acabarem, a gente colhe mais: as tamareiras estão cheias.", ResidentMenu());
            t.Node("shareA", "Contaram que a água chegou até a aldeia de junco! Minha prima mora lá. Fez bem em dividir.", ResidentMenu());
            t.Node("shareB", "A água voltou aos campos, mas a aldeia de junco continua seca. Minha prima mora lá, sabe? Esperamos que o rio ajude.", ResidentMenu());
            t.Node("truth", "O escriba gravou a verdade na tábua, dizem. Meu avô dizia que o que se escreve fica mais que a gente.", ResidentMenu());
            t.Node("order", "O escriba gravou o que o rei mandou, dizem. Que ele nunca vai morrer. Pois eu aqui sei que todo mundo morre, e a gente segue.", ResidentMenu());
            t.Node("skyBoth", "O Sacerdote de Anu e a Sacerdotisa de Inanna conversaram, dizem! Faz tempo que os dois templos não se falavam. Fico contente.", ResidentMenu());
            t.Node("skyOne", "O Sacerdote de Anu anda contando a história dele por aí, e só a dele. Cada templo puxa para o seu lado, como sempre.", ResidentMenu());
            t.Node("after", "A cidade voltou a andar! Ontem a água corria, hoje o rei sorri. Que dia.", ResidentMenu());
            t.Node("carry", "Nossa, o que você está carregando? Eu só cuido das minhas tâmaras. Mas fique à vontade.", ResidentMenu());
            t.Node("dates", "Leve. Quem anda pela cidade inteira precisa de força.", Bye("Obrigado!"));
            t.Node("daily", "Pão e cerveja de cevada, todo dia. Muita gente recebe o pagamento em cevada, sabia?", Bye());

            t.Echo("shareA", "echo.resident.b", A("line_b.complete"), A("partilha"));
            t.Echo("shareB", "echo.resident.b", A("line_b.complete"), A("partilha=false"));
            t.Echo("truth", "echo.resident.a", A("line_a.complete"), A("memoria_fiel"));
            t.Echo("order", "echo.resident.a", A("line_a.complete"), A("memoria_fiel=false"));
            t.Echo("skyBoth", "echo.resident.c", A("line_c.complete"), A("ouviu_os_dois"));
            t.Echo("skyOne", "echo.resident.c", A("line_c.complete"), A("ouviu_os_dois=false"));
            t.Open("after", nodes: A("battle"));
            t.OpenCarrying("carry", A("!side.residents"));
            t.Open("took", nodes: A("side.residents"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Escriba

        private static Ch[] ScribeMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!line_a.contact"), reaches: A("line_a.contact")),
            C("O que você precisa de novo?", "needAgain", nodes: A("line_a.contact", "!line_a.clay")),
            Info("O que você escreve?", "writes", "lore.writing_use"),
            Info("Como se escreve na argila?", "how"),
            Info("Faz tempo que você estuda?", "years", "lore.scribe_years"),
            // O recibo abre aqui, na mão do Escriba: opensPuzzle vai para a MinigameStation que
            // mora nele. Antes isto só dizia "use a tábua ali" e o jogador tinha de adivinhar que
            // precisava apertar E num segundo objeto ao lado da mesa.
            C("Já posso refazer o recibo?", "ready", nodes: A("line_a.clay", "!line_a.puzzle"),
                opens: "line_a"),
            C("O recibo está pronto.", "decide", nodes: A("line_a.puzzle", "!line_a.complete")),
            Bye()
        };

        private static Talk Scribe()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", ScribeMenu());
            t.Node("hi", "Olhe isto: as tábuas estão ficando lisas. Os sinais somem da argila, como se a cidade estivesse esquecendo.", ScribeMenu());
            t.Node("waiting", "Ainda sem a argila fresca? A margem do canal fica logo ali a leste. Sem ela eu não refaço o recibo.", ScribeMenu());
            t.Node("clay", "Argila fresca! Perfeita: mole e escura, ainda aceita qualquer marca. Ponha na minha mesa, ali, e depois me diga: eu dito o recibo e você aperta os sinais.", ScribeMenu());
            t.Node("clayDone", "A argila já está na mesa. Falta só refazer o recibo de rações: diga quando quiser começar, que eu dito.", ScribeMenu());
            t.Node("puzzleDone", "O recibo ficou certo, conta por conta. Agora falta o que escrever na tábua do rei.", ScribeMenu());
            t.Node("truth", "A tábua guarda a verdade, e a minha mão está mais leve. Obrigado por me ajudar a escolher. Como estão as suas?", ScribeMenu());
            t.Node("order", "A tábua guarda o que o rei mandou. Os sinais saíram tortos, mas escrevi como pediram. Não me pergunte mais.", ScribeMenu());
            t.Node("eanna", "O Eanna abriu o portão! Se a tábua inteira voltar a falar, vou querer ler cada sinal dela.", ScribeMenu());
            t.Node("after", "O rei sorriu, dizem. Hoje copiei os recibos sem uma mancha. A cidade lembra de si mesma.", ScribeMenu());
            t.Node("carry", "Isso que você leva não é argila, e não é meu. A minha mesa é só de argila e junco. Mas fale.", ScribeMenu());

            t.Node("need", "Preciso refazer o recibo de rações antes que ele suma de vez, mas a minha argila secou. Argila fresca tem na margem do canal da cidade, logo ali a leste. Traga e ponha na minha mesa.", Bye("Vou buscar."));
            t.Node("needAgain", "Argila fresca, da margem do canal da cidade, logo ali a leste. Ponha na minha mesa, ali ao lado.", Bye("Vou buscar."));
            t.Node("writes", "Recibos, quase sempre: rações entregues, ovelhas contadas, trabalhadores pagos. A escrita aqui começou como um jeito de fazer contas.", Info("Como se escreve na argila?", "how"), Bye());
            t.Node("how", "Eu aperto a ponta de um junco cortado na argila mole. Para os números, uso uma ponta redonda: um entalhe pequeno, um círculo, um entalhe grande.", Info("O que você escreve?", "writes", "lore.writing_use"), Bye());
            t.Node("years", "Anos. Um escriba estuda por anos, copiando sinais até a mão decorar. As tábuas mais velhas que eu conheço vieram do Eanna, e nelas já se contava cevada e ovelhas.", Info("Como se escreve na argila?", "how"), Bye());
            t.Node("ready", "Já. Tome a tábua de argila fresca, e o junco de ponta redonda: o recibo precisa ser refeito do jeito antigo, com os sinais de contar. Eu dito, você aperta.", Bye("Vamos lá."));

            // 4: a decisão. Só aparece depois do recibo, e "Ainda não sei" é a saída sem condição.
            t.Node("decide", "Ficou certo, conta por conta. Agora o problema: o rei mandou gravar nesta tábua que ele nunca vai morrer. Mas o meu ofício é registrar o que aconteceu. O que eu escrevo?",
                C("Escreva a verdade.", "gTruth", nodes: A("line_a.puzzle", "!line_a.complete"), sets: A("memoria_fiel"),
                    reaches: A("decision.a.truth", "line_a.complete")),
                C("Escreva o que o rei mandou.", "gOrder", nodes: A("line_a.puzzle", "!line_a.complete"),
                    sets: A("memoria_fiel=false"), reaches: A("decision.a.order", "line_a.complete")),
                Bye("Ainda não sei."));
            t.Node("gTruth", "Então fica registrado o que aconteceu, e a tábua vai durar mais que nós dois. Leve isto: estava debaixo da argila velha. É azul como o céu da noite.", Bye("Obrigado, escriba."));
            t.Node("gOrder", "Que seja. Olhe os sinais: saíram tortos, como se a argila não quisesse. Leve isto, estava debaixo da argila velha.", Bye("Até logo."));

            t.Open("after", nodes: A("battle"));
            t.Open("eanna", nodes: A("eanna_gate"));
            t.Open("truth", nodes: A("line_a.complete"), flags: A("memoria_fiel"));
            t.Open("order", nodes: A("line_a.complete"));
            t.Open("clay", nodes: A("line_a.contact", "!line_a.clay"), items: A("item.clay"));
            t.OpenCarrying("carry", A("line_a.contact", "!line_a.complete"), "item.clay");
            t.Open("puzzleDone", nodes: A("line_a.puzzle"));
            t.Open("clayDone", nodes: A("line_a.clay"));
            t.Open("waiting", nodes: A("line_a.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Agricultor

        private static Ch[] FarmerMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!line_b.contact"), reaches: A("line_b.contact")),
            C("O que falta, mesmo?", "needAgain", nodes: A("line_b.contact", "!line_b.water")),
            Info("O que vocês plantam?", "grow"),
            Info("Por que precisam dos canais?", "canals", "lore.barley_canals"),
            C("A água voltou! Para onde ela vai agora?", "water2", nodes: A("line_b.water", "!line_b.complete")),
            Info("Conte a história de Enkidu.", "enkidu", "lore.enkidu_bread", nodes: A("line_b.complete")),
            Bye()
        };

        private static Talk Farmer()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", FarmerMenu());
            t.Node("hi", "Olhe estes campos: a água parou, e a cevada está secando no pé.", FarmerMenu());
            t.Node("waiting", "Já tem o balde? Ele ficou no posto da estrada, logo depois do portão leste. Sem ele a vara não sobe cheia.", FarmerMenu());
            t.Node("bucket", "Achou o meu balde! Então pendure nele e puxe a vara do shaduf, ali na beira do canal. O difícil é segurar a viga no fio.", FarmerMenu());
            t.Node("water", "Ouça só a água correndo pelo sulco! Os campos já estão bebendo. Falta eu decidir para onde mandar o resto.", FarmerMenu());
            t.Node("shareA", "A água desce para os dois lados, e a aldeia de junco, rio abaixo, já mandou agradecer. Foi bem decidido.", FarmerMenu());
            t.Node("shareB", "A cidade comeu primeiro, como pedi. Mas a aldeia continua seca, e a vergonha é minha. A cevada nasce, e eu não durmo bem.", FarmerMenu());
            t.Node("after", "Os campos nunca estiveram tão verdes. A cevada vai dar pão e cerveja para o inverno inteiro.", FarmerMenu());
            t.Node("carry", "Esse peso aí não é o meu balde, é? É o balde que me falta. Mas diga, o que quer?", FarmerMenu());

            t.Node("need", "A água parou, e a cevada seca no pé. O shaduf levanta a água do canal para o sulco, mas sozinho eu não seguro a viga no fio: entorna tudo. Preciso do meu balde, que ficou no posto da estrada, logo depois do portão leste.", Bye("Vou buscar um balde."));
            t.Node("needAgain", "O meu balde de junco, no posto da estrada depois do portão leste. Traga e puxe a vara do shaduf comigo.", Bye("Vou buscar."));
            t.Node("grow", "Cevada, principalmente. Ela aguenta o solo salgado melhor que o trigo. Fazemos pão e cerveja com ela, e muitos trabalhadores recebem o pagamento em cevada.", Info("Por que precisam dos canais?", "canals", "lore.barley_canals"), Bye());
            t.Node("canals", "Quase não chove aqui. Sem os canais, estes campos seriam só poeira. E a água do canal corre abaixo do sulco: é o shaduf que a levanta, balde por balde.", Info("O que vocês plantam?", "grow"), Bye());
            t.Node("enkidu", "Contam que Enkidu, o amigo do rei, foi criado entre os animais. Só passou a viver como gente quando os pastores lhe deram pão e cerveja. Os dois feitos de cevada, como esta.", Bye());

            // 5: a decisão. "Ainda não sei" é a saída sem condição.
            t.Node("water2", "Agora a água ainda é pouca, e o sulco só desce para um lado. Os campos da cidade estão pedindo, e a aldeia de junco, rio abaixo, está seca faz dias. Para onde eu mando?",
                C("Primeiro os campos da cidade.", "gCity", nodes: A("line_b.water", "!line_b.complete"),
                    sets: A("partilha=false"), reaches: A("decision.b.city", "line_b.complete")),
                C("Divida a água com a aldeia.", "gShare", nodes: A("line_b.water", "!line_b.complete"),
                    sets: A("partilha"), reaches: A("decision.b.share", "line_b.complete")),
                Bye("Ainda não sei."));
            t.Node("gCity", "Assim será: a cidade come primeiro. Tome, veio no balde do shaduf um caco azul com pontinhos dourados. E leve esta lâmina estranha: é longa demais para a colheita, e ninguém aqui sabe de onde veio.", Bye("Boa colheita!"));
            t.Node("gShare", "A água desce para os dois lados, então. A aldeia vai lembrar disso. Tome, esse pedaço azul veio no balde do shaduf. E leve esta lâmina estranha: longa demais para a colheita, ninguém sabe de onde veio.", Bye("Boa colheita!"));

            // "A água voltou" leva à decisão: o nó water diz a fala e continua em water2.
            t.Open("after", nodes: A("battle"));
            t.Open("shareA", nodes: A("line_b.complete"), flags: A("partilha"));
            t.Open("shareB", nodes: A("line_b.complete"));
            t.Open("water", nodes: A("line_b.water", "!line_b.complete"));
            t.Open("bucket", nodes: A("line_b.contact", "!line_b.water"), items: A("item.bucket"));
            t.OpenCarrying("carry", A("line_b.contact", "!line_b.complete"), "item.bucket");
            t.Open("waiting", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }
    }
}
