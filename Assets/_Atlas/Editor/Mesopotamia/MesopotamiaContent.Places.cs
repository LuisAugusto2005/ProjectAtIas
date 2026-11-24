namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>The rest of the talkers (line C, the Eanna, the king) and every prop and station.</summary>
    internal static partial class MesopotamiaContent
    {
        // ------------------------------------------------ Sacerdote de Anu

        private static Ch[] AnuMenu() => new[]
        {
            Info("Por que o templo é branco?", "white", "lore.white_temple"),
            C("Por que o fogo apagou?", "tell", nodes: A("!line_c.contact"), reaches: A("line_c.contact")),
            C("Como acendo o altar mesmo?", "tellAgain", nodes: A("line_c.contact", "!line_c.lit")),
            C("O fogo voltou a queimar.", "decide", nodes: A("line_c.lit", "!line_c.complete")),
            Bye()
        };

        private static Talk AnuPriest()
        {
            var t = new Talk();
            t.Node("menu", "Pois não, viajante?", AnuMenu());
            t.Node("hi", "Bem-vindo à casa de Anu, o deus do céu. Mas olhe: o fogo do altar apagou, e o Templo Branco ficou mudo.", AnuMenu());
            t.Node("waiting", "Ainda sem as brasas? O fogo vivo queima diante do portão do Eanna. Traga-as ao altar, e ande: correndo, o vento apaga.", AnuMenu());
            t.Node("ember", "Brasas! Ainda vermelhas. Vá ao altar e despeje, e devagar: cada passo apressado é um sopro contra elas.", AnuMenu());
            t.Node("lit", "O altar queima de novo, e o gesso devolve a luz. Agora falta saber: você aceita a minha versão da história?", AnuMenu());
            t.Node("both", "Você ouviu a Sacerdotisa e voltou, e eu agradeço a franqueza. Um templo só não conta tudo. O céu agradece o fogo, e eu agradeço o conselho.", AnuMenu());
            t.Node("mine", "Fico feliz que concorde comigo. O fogo acende, a culpa fica onde sempre esteve. O templo canta de novo, e eu também.", AnuMenu());
            t.Node("eanna", "Dizem que o portão do Eanna abriu. Estranho: pedir fogo emprestado de quem culpei e ainda assim ver o portão abrir.", AnuMenu());
            t.Node("after", "O céu está claro, e o altar nunca se apagou desde aquele dia. Um mito tem vários lados, e o duelo mostrou isso ao rei.", AnuMenu());
            t.Node("carry", "Isso que você carrega não é brasa de Anu. Mas fale, o que quer?", AnuMenu());

            t.Node("white", "As paredes são cobertas de gesso branco. Brilhando no alto deste terraço, o templo pode ser visto de muito longe. Têm reentrâncias e saliências, como os templos sumérios.", Info("Por que o fogo apagou?", "tell", "line_c.contact", nodes: A("!line_c.contact")), Bye());
            t.Node("tell", "Por causa de Inanna, eu digo. Anu mandou o Touro do Céu contra o rei Gilgamesh a pedido dela. Agora o fogo de Anu apagou, e para mim a culpa é do santuário dela, lá embaixo.", C("E como se acende de novo?", "tell2"));
            t.Node("tell2", "O único fogo vivo da cidade queima no braseiro diante do portão do Eanna, do lado de Inanna. Ironia, eu sei: pedir fogo ao portão que culpo. Traga brasas até este altar, e ande: correndo, o vento apaga.", Bye("Vou buscar as brasas."));
            t.Node("tellAgain", "O braseiro diante do portão do Eanna guarda o único fogo vivo. Traga as brasas ao altar, andando: correndo, o vento apaga.", Bye("Vou buscar."));

            // Decisão: a segunda opção só aparece para quem ouviu a Sacerdotisa.
            t.Node("decide", "O altar queima de novo. Agora diga: você aceita a minha versão? A culpa é do santuário de Inanna.",
                C("Aceito a sua versão.", "gMine", nodes: A("line_c.lit", "!line_c.complete"),
                    sets: A("ouviu_os_dois=false"), reaches: A("decision.c.priest", "line_c.complete")),
                C("Ouvi também a Sacerdotisa.", "gBoth", nodes: A("line_c.lit", "!line_c.complete", "line_c.priestess"),
                    sets: A("ouviu_os_dois"), reaches: A("decision.c.both", "line_c.complete")),
                Bye("Ainda não sei."));
            t.Node("gMine", "Bom. Então leve isto: um pedaço azul, estava debaixo da cinza do altar.", Bye("Obrigado, sacerdote."));
            t.Node("gBoth", "Ouviu, é? Então já sabe que a história é a mesma, e o que muda é de quem é a culpa. Talvez um templo sozinho não conte tudo. Leve o que achei sob a cinza.", Bye("Obrigado, sacerdote."));

            t.Echo("both", "echo.priest.c", A("line_c.complete"), A("ouviu_os_dois"));
            t.Echo("mine", "echo.priest.c", A("line_c.complete"), A("ouviu_os_dois=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("eanna", nodes: A("eanna_gate"));
            t.Open("lit", nodes: A("line_c.lit", "!line_c.complete"));
            t.Open("ember", nodes: A("line_c.contact", "!line_c.lit"), items: A("item.eanna_ember"));
            t.OpenCarrying("carry", A("line_c.contact", "!line_c.lit"), "item.eanna_ember");
            t.Open("waiting", nodes: A("line_c.contact"));
            t.Open("hi");
            return t;
        }

        private static Talk EannaBrazier()
        {
            var t = new Talk();
            t.Node("menu", "As brasas do braseiro ainda queimam, vermelhas sob a cinza.", BrazierMenu());
            t.Node("hi", "O braseiro diante do portão do Eanna: um fogo que não apagou, com brasas vermelhas sob a cinza. Sem um motivo, é só calor.", BrazierMenu());
            t.Node("take", "As brasas do braseiro diante do portão do Eanna ainda queimam. Um pote de boca larga caberia bem aqui.", BrazierMenu());
            t.Node("have", "Você já leva brasas no pote. O braseiro continua aceso, mas o vento não espera: ande até o altar.", BrazierMenu());
            t.Node("lit", "O braseiro queima como sempre. O altar de Anu já tem seu fogo agora, e o dos dois lados não se apaga.", BrazierMenu());
            t.Node("out", "O pote está vazio: as brasas se apagaram. O braseiro ainda tem mais, então encha de novo e ande devagar.", BrazierMenu());
            t.Node("got", "Você enche o pote. As brasas pesam pouco e queimam muito: ande, sem correr.", Bye("Vou andando."));
            t.Node("gave", "Você devolve as brasas ao braseiro, que estala.", Bye());
            t.Open("lit", nodes: A("line_c.lit"));
            t.Open("have", items: A("item.eanna_ember"));
            t.Open("out", nodes: A("line_c.contact", "!line_c.lit"), flags: A("world.brasa_apagou"), items: A("!item.eanna_ember"));
            t.Open("take", nodes: A("line_c.contact", "!line_c.lit"));
            t.Open("hi");
            return t;
        }

        private static Ch[] BrazierMenu() => new[]
        {
            C("Encher o pote de brasas.", "got", nodes: A("line_c.contact", "!line_c.lit"), items: A("!item.eanna_ember"),
                grants: A("item.eanna_ember")),
            C("Devolver as brasas ao braseiro.", "gave", items: A("item.eanna_ember"), removes: A("item.eanna_ember")),
            Bye("Deixar como está.")
        };

        private static Talk AnuAltar()
        {
            var t = new Talk();
            t.Node("menu", "O altar de Anu está frio. Resta cinza velha, e o vento do terraço passa por ela sem acender nada.",
                AltarMenu());
            t.Node("hi", "O altar de Anu está frio. Resta cinza velha, e o vento do terraço passa por ela sem acender nada.", AltarMenu());
            t.Node("needFire", "Frio, sem sinal de fogo. O Sacerdote de Anu sabe o que fazer: falar com ele ajuda.", AltarMenu());
            t.Node("ready", "O altar espera as brasas. Se estiverem vivas, despeje-as sobre a cinza.", AltarMenu());
            t.Node("lit", "O altar queima alto. O gesso branco devolve a luz, e lá da planície o templo se vê de novo.", Bye("Voltar."));
            t.Node("pour", "A cinza pega primeiro, depois a lenha. A chama sobe e o gesso branco das paredes devolve a luz: lá da planície, dá para ver o templo de novo.", Bye("Falar com o Sacerdote."));
            t.Open("lit", nodes: A("line_c.lit"));
            t.Open("ready", nodes: A("line_c.contact", "!line_c.lit"), items: A("item.eanna_ember"));
            t.Open("needFire", nodes: A("!line_c.contact"));
            t.Open("hi");
            return t;
        }

        private static Ch[] AltarMenu() => new[]
        {
            C("Despejar as brasas no altar.", "pour", nodes: A("line_c.contact", "!line_c.lit"),
                items: A("item.eanna_ember"), reaches: A("line_c.lit")),
            Bye("Voltar.")
        };

        // ------------------------------------------------ Eanna

        private static Ch[] PriestessMenu() => new[]
        {
            C("O Sacerdote de Anu culpa Inanna pelo fogo apagado.", "blame",
                nodes: A("line_c.contact", "!line_c.priestess", "!line_c.complete"), reaches: A("line_c.priestess")),
            C("Conte o resto da história do rei.", "rest", nodes: A("eanna_gate", "!courtyard"),
                reaches: A("courtyard")),
            Info("O que é um zigurate?", "zig", "lore.ziggurat"),
            Bye()
        };

        /// <summary>
        /// A Sacerdotisa fica diante do portão até <c>eanna_gate</c> e depois entra no pátio (QuestNodeRelocator).
        /// Antes: a versão dela do Touro do Céu. Depois: Utnapishtim e o mosaico.
        /// </summary>
        private static Talk Priestess()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", PriestessMenu());
            t.Node("hi", "Fale baixo: aqui é a casa de Inanna.", PriestessMenu());
            t.Node("heard", "Já ouviu a minha parte. Se o Sacerdote ainda insiste, leve a ele o que eu disse: o Touro veio do céu.", PriestessMenu());
            t.Node("both", "Você contou ao Sacerdote que me ouviu? Então o céu e a terra falaram na mesma casa. Isso já é mais do que muitos fazem.", PriestessMenu());
            t.Node("mineHeard", "Você me ouviu e ainda assim ficou com a versão de Anu. Que seja, cada templo conta do seu lado. Só lembre que há outro.", PriestessMenu());
            t.Node("mineUnheard", "Você aceitou a versão de Anu sem passar por aqui. Que seja, cada templo conta do seu lado. Só lembre que há outro.", PriestessMenu());
            t.Node("courtyard", "Entre, o pátio é seu. Aqui dentro, a luz bate nos cones de outra forma. Quer saber o resto da história do rei?", PriestessMenu());
            t.Node("mosaic", "O mosaico espera, com os cones que faltam. A tábua só fala inteira depois dele.", PriestessMenu());
            t.Node("go", "A tábua falou, e o rei espera na arena. Vá com o que Uruk te ensinou, e sem medo de lembrar.", PriestessMenu());
            t.Node("after", "O rei desceu a voz, e a cidade ouviu. Venha, sente-se: aqui se guarda o que se lembra.", PriestessMenu());
            t.Node("carry", "O que você carrega pesa nas mãos. Mas aqui é a casa de Inanna: fale baixo.", PriestessMenu());

            t.Node("blame", "Ele contou do Touro do Céu? Então contou certo: Inanna pediu, e Anu deu o Touro. Mas repare: quem tinha o Touro para dar era Anu. Lá em cima, dizem que a culpa é da deusa; aqui embaixo, que o céu soltou o que quis.", C("A história é a mesma, então.", "blame2"));
            t.Node("blame2", "A mesma, só muda o lado de quem conta. Se quiser, leve isso ao Sacerdote.", Bye("Vou contar isso ao Sacerdote."));
            t.Node("zig", "Uma grande torre em degraus, com um templo no topo. Não é uma tumba: faz parte do templo, erguido bem acima da cidade.", Bye());
            t.Node("rest", "Depois que Enkidu morreu, o rei passou a ter medo da morte. Foi procurar Utnapishtim, o homem que sobreviveu ao dilúvio, para aprender a não morrer. Foi até o fim do mundo, e voltou sem o que foi buscar.", C("Por isso ele congelou a cidade?", "rest2"));
            t.Node("rest2", "O que não muda não morre, ele pensa. Olhe o mosaico do pátio: faltam cones. Complete o desenho, e a tábua inteira vai poder falar com ele.", Bye("Vou completar o mosaico."));

            t.Echo("both", "echo.priestess.c", A("line_c.complete"), A("ouviu_os_dois"));
            t.Echo("mineHeard", "echo.priestess.c", A("line_c.complete", "line_c.priestess"), A("ouviu_os_dois=false"));
            t.Echo("mineUnheard", "echo.priestess.c", A("line_c.complete"), A("ouviu_os_dois=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("go", nodes: A("final_puzzle"));
            t.Open("mosaic", nodes: A("courtyard"));
            t.Open("courtyard", nodes: A("eanna_gate"));
            t.Open("heard", nodes: A("line_c.priestess"));
            t.OpenCarrying("carry", null);
            t.Open("hi");
            return t;
        }

        private static Ch[] TempleGuardMenu() => new[]
        {
            C("Trouxe os três pedaços da tábua.", "deliver", nodes: A("!eanna_gate"),
                items: A("fragment_a", "fragment_b", "fragment_c"), reaches: A("eanna_gate")),
            Info("Quem é Inanna?", "inanna", "lore.inanna"),
            Info("Que paredes coloridas são essas?", "cones", "lore.inanna"),
            Bye()
        };

        private static Talk TempleGuard()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", TempleGuardMenu());
            t.Node("hi", "Este é o portão do Eanna, a casa do céu, sagrada para a deusa Inanna. Ninguém entra enquanto a tábua da cidade estiver partida.", TempleGuardMenu());
            t.Node("partial", "Já vejo um pedaço azul com você. A tábua é de três, e o portão só abre para a tábua inteira.", TempleGuardMenu());
            t.Node("open", "O portão está aberto, mas os sinais da tábua continuam apagados. Fale com a Sacerdotisa no pátio: ela sabe o que falta.", TempleGuardMenu());
            t.Node("mosaic", "Os sinais da tábua acenderam quando o mosaico ficou inteiro. O rei espera na arena. Vá.", TempleGuardMenu());
            t.Node("after", "O duelo acabou, e o rei desceu a voz. Dizem que ele convidou o Barqueiro a subir a muralha. Quem diria.", TempleGuardMenu());
            t.Node("carry", "Esse peso aí não é uma tábua. Aqui só entram os três pedaços. Mas fale.", TempleGuardMenu());
            t.Node("deliver", "Os três pedaços... encaixam. Azul como o céu da noite. Só que os sinais seguem apagados: a tábua inteira ainda não fala. O portão é seu. A Sacerdotisa espera no pátio.", Bye("Obrigado, guarda."));
            t.Node("inanna", "Inanna é a deusa do amor e da guerra. Uruk a honra aqui há muitos séculos, reconstruindo seus templos de novo e de novo.", Info("Que paredes coloridas são essas?", "cones", "lore.inanna"), Bye());
            t.Node("cones", "São milhares de cones de argila com as pontas pintadas de vermelho, preto e branco, encaixados na parede formando desenhos.", Info("Quem é Inanna?", "inanna", "lore.inanna"), Bye());

            t.Open("deliver", nodes: A("!eanna_gate"), items: A("fragment_a", "fragment_b", "fragment_c"),
                reaches: A("eanna_gate"));
            t.Open("after", nodes: A("battle"));
            t.Open("mosaic", nodes: A("final_puzzle"));
            t.Open("open", nodes: A("eanna_gate"));
            t.Open("partial", nodes: A("!eanna_gate", "line_a.complete"));
            t.Open("partial", nodes: A("!eanna_gate", "line_b.complete"));
            t.Open("partial", nodes: A("!eanna_gate", "line_c.complete"));
            t.OpenCarrying("carry", A("!eanna_gate"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ O fim

        /// <summary>
        /// O fim, no topo do zigurate, ao lado do portal: o rei aponta a muralha e faz ao Barqueiro o convite com que a
        /// epopeia termina, e depois fala da tábua, da água e dos deuses conforme as três decisões. Paráfrase nossa.
        /// </summary>
        private static Talk Gilgamesh()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", Bye("Até logo."));
            t.Node("hi", "Você me venceu com o que esta cidade lembra. Olhe lá embaixo: os canais correm de novo.",
                C("O Barqueiro está aqui com você.", "invite", nodes: A("battle", "!ending"), reaches: A("ending")),
                Bye());
            t.Node("invite", "Barqueiro, você que me trouxe de volta: está vendo aquela muralha? Vá até ela, suba e ande por cima. Olhe os tijolos, um por um. Olhe os jardins, as tamareiras, os campos, os templos. Isto é o que fica quando o rei vai embora.",
                C("E a tábua?", "tA", flags: A("memoria_fiel")),
                C("E a tábua?", "tAo", flags: A("memoria_fiel=false")),
                Bye());
            t.Node("tA", "Você me fez gravar a verdade na tábua. Dói ler, e é bom: o que não muda, não vive. Quem quiser saber de mim, que abra a caixa e leia.",
                C("E os campos?", "tB", flags: A("partilha")),
                C("E os campos?", "tBo", flags: A("partilha=false")),
                Bye());
            t.Node("tAo", "Gravaram o que mandei: que nunca vou morrer. Agora leio aqueles sinais tortos e sei por que ficaram tortos. Mesmo assim, que ela fique na caixa.",
                C("E os campos?", "tB", flags: A("partilha")),
                C("E os campos?", "tBo", flags: A("partilha=false")),
                Bye());
            t.Node("tB", "A água desceu para a cidade e para a aldeia de junco. Eu vi o rio dos dois lados, e achei que estava certo.",
                C("E os deuses?", "tC", flags: A("ouviu_os_dois")),
                C("E os deuses?", "tCo", flags: A("ouviu_os_dois=false")),
                Bye());
            t.Node("tBo", "A água foi primeiro para os campos da cidade. A aldeia de junco ficou seca. Isso eu vou resolver, rei que sou.",
                C("E os deuses?", "tC", flags: A("ouviu_os_dois")),
                C("E os deuses?", "tCo", flags: A("ouviu_os_dois=false")),
                Bye());
            t.Node("tC", "Você ouviu os dois lados do Touro do Céu. É raro. Um mito com várias vozes dura mais que uma voz só.", Bye("Até logo, rei."));
            t.Node("tCo", "Você ficou com a história de um só templo. É uma voz, não toda a história. Vá, e escute outras vozes.", Bye("Até logo, rei."));
            t.Node("post", "O portal espera, viajante. A cidade, a escrita e o povo ficam. Quem passa por aqui carrega um pouco disso.", Bye("Até logo, rei."));

            t.Node("frozen", "Nada muda. Nada morre. Volte quando a tábua inteira falar, e vamos ver quem lembra mais.", Bye("Até logo."));
            t.Open("post", nodes: A("ending"));
            t.Open("hi", nodes: A("battle"));
            t.Open("frozen");
            return t;
        }

        // ------------------------------------------------ Coisas

        private static Talk BitumenPot()
        {
            var t = new Talk();
            t.Node("menu", "Um pote de betume grosso e escuro, esquecido na ponta do cais.", PotMenu());
            t.Node("hi", "Um pote de betume grosso e escuro, esquecido na ponta do cais. Sem motivo, é só um pote.", PotMenu());
            t.Node("take", "Um pote de betume grosso e escuro, na ponta do cais. O Barqueiro precisa dele para vedar o casco de junco.", PotMenu());
            t.Node("have", "Você já leva o pote de betume. O Barqueiro espera no cais.", PotMenu());
            t.Node("empty", "O pote está vazio e seco: o betume já foi usado no barco do Barqueiro.", Bye("Voltar."));
            t.Node("took", "Você pega o pote. É pesado e pegajoso: o Barqueiro vai gostar.", Bye("Levar ao Barqueiro."));
            t.Node("gave", "Você deixa o pote de volta na ponta do cais.", Bye());
            t.Open("empty", nodes: A("access_quest.sealed"));
            t.Open("have", items: A("item.bitumen"));
            t.Open("take", nodes: A("access_quest"));
            t.Open("hi");
            return t;
        }

        private static Ch[] PotMenu() => new[]
        {
            C("Levar o pote ao Barqueiro.", "took", nodes: A("access_quest", "!access_quest.sealed"),
                items: A("!item.bitumen"), grants: A("item.bitumen")),
            C("Devolver o pote ao cais.", "gave", items: A("item.bitumen"), removes: A("item.bitumen")),
            Bye("Deixar.")
        };

        private static Talk BrickMould()
        {
            var t = new Talk();
            t.Node("menu", "Uma forma de tijolo ao lado de um monte de barro molhado. Em volta, fileiras de tijolos secam ao sol.",
                C("Moldar um tijolo.", "mould", nodes: A("!side.brickworks"), reaches: A("side.brickworks")), Bye("Deixar."));
            t.Node("done", "Os tijolos seguem secando ao sol, fileira após fileira. O seu já está com você.", Bye("Voltar."));
            t.Node("mould", "O barro enche a forma, a forma sai, e o tijolo fica no chão secando com os outros. Um já seco, do fim da fileira, é seu.", Bye("Levar o tijolo."));
            t.Open("done", nodes: A("side.brickworks"));
            return t;
        }

        private static Talk ClayBank()
        {
            var t = new Talk();
            t.Node("menu", "Na margem do canal, o barro está mole e escuro, bom de moldar.", ClayMenu());
            t.Node("hi", "Na margem do canal, o barro está mole e escuro. Sem uma tábua para refazer, é só barro.", ClayMenu());
            t.Node("take", "Na margem do canal, o barro está mole e escuro, bom de moldar. O Escriba precisa de um bolo dele.", ClayMenu());
            t.Node("have", "Você já leva um bolo de argila fresca. Leve ao Escriba antes que seque.", ClayMenu());
            t.Node("enough", "A margem continua mole e escura, mas o Escriba já tem a argila que precisa.", Bye("Voltar."));
            t.Node("took", "Você pega um bolo de argila: fria, úmida, aceita qualquer marca.", Bye("Levar ao Escriba."));
            t.Node("gave", "Você devolve a argila ao canal, e ela se desfaz na água.", Bye());
            t.Open("enough", nodes: A("line_a.clay"));
            t.Open("have", items: A("item.clay"));
            t.Open("take", nodes: A("line_a.contact"));
            t.Open("hi");
            return t;
        }

        private static Ch[] ClayMenu() => new[]
        {
            C("Pegar um bolo de argila.", "took", nodes: A("line_a.contact", "!line_a.clay"), items: A("!item.clay"),
                grants: A("item.clay")),
            C("Devolver a argila ao canal.", "gave", items: A("item.clay"), removes: A("item.clay")),
            Bye("Deixar.")
        };

        private static Talk ScribeDesk()
        {
            var t = new Talk();
            t.Node("menu", "A mesa do Escriba: tábuas lisas e um junco de ponta redonda.", Bye("Voltar."));
            t.Node("bare", "A mesa do Escriba: tábuas lisas e um junco de ponta redonda. Falta quem conte o que precisa.", Bye("Voltar."));
            t.Node("empty", "Um lugar vazio na mesa, esperando argila nova. O Escriba já disse onde achar.", Bye("Voltar."));
            t.Node("put", "A argila assenta, úmida e lisa. Agora dá para refazer o recibo na tábua ao lado.", Bye("Voltar."));
            t.Node("laid", "A argila fresca está assentada na mesa. O recibo espera na tábua ao lado.", Bye("Voltar."));
            t.Node("signed", "A tábua do recibo está refeita, com os sinais de contar. Só falta o Escriba decidir o que gravar.", Bye("Voltar."));
            t.Node("done", "A tábua do rei está gravada. Os sinais secam, firmes.", Bye("Voltar."));
            t.Open("done", nodes: A("line_a.complete"));
            t.Open("signed", nodes: A("line_a.puzzle"));
            t.Open("laid", nodes: A("line_a.clay"));
            t.Open("put", nodes: A("line_a.contact", "!line_a.clay"), items: A("item.clay"), reaches: A("line_a.clay"));
            t.Open("empty", nodes: A("line_a.contact"));
            t.Open("bare");
            return t;
        }

        private static Talk ReedBucket()
        {
            var t = new Talk();
            t.Node("menu", "Um balde de junco trançado, vedado com betume, encostado numa casa de junco.", BucketMenu());
            t.Node("hi", "Um balde de junco trançado, vedado com betume, encostado numa casa de junco. Uma moradora olha de longe, sem dizer nada.", BucketMenu());
            t.Node("offer", "Um balde de junco trançado, vedado com betume. Uma moradora da aldeia acena: pode levar, se for para a água voltar.", BucketMenu());
            t.Node("have", "Você já leva o balde de junco. A moradora acena de longe: as comportas esperam.", BucketMenu());
            t.Node("shareA", "A moradora acena e sorri: a água chegou até a aldeia, e o balde cumpriu o seu papel.", Bye("Voltar."));
            t.Node("shareB", "A moradora olha o rio seco e não acena. O balde já cumpriu o seu papel, mas a aldeia continua sem água.", Bye("Voltar."));
            t.Node("done", "O balde já cumpriu o seu papel: a água voltou aos campos.", Bye("Voltar."));
            t.Node("took", "Você pega o balde de junco. É leve, e a moradora assente.", Bye("Levar às comportas."));
            t.Node("gave", "Você devolve o balde, encostado de novo na casa de junco.", Bye());
            t.Open("shareA", nodes: A("line_b.complete"), flags: A("partilha"));
            t.Open("shareB", nodes: A("line_b.complete"));
            t.Open("done", nodes: A("line_b.water"));
            t.Open("have", items: A("item.bucket"));
            t.Open("offer", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        private static Ch[] BucketMenu() => new[]
        {
            C("Levar o balde.", "took", nodes: A("line_b.contact", "!line_b.water"), items: A("!item.bucket"),
                grants: A("item.bucket")),
            C("Devolver o balde.", "gave", items: A("item.bucket"), removes: A("item.bucket")),
            Bye("Deixar.")
        };

        // ------------------------------------------------------------ o canal da Linha B
        //
        // Three gates and a shaduf, each a prop of its own along the irrigation canal, instead of
        // one choice that clears the mud. The rules are Atlas.Core.Puzzles.SluiceNetwork and the
        // scene side is Atlas.Puzzles: the head gate opens, the shaduf lifts what the head gate let
        // through, then the field gate opens. Working one out of turn refuses in the gate's own
        // words, counts a mistake and changes nothing — the canal never resets and never locks.
        //
        // The order is the route. The head gate sits upstream at the river end, the shaduf 43 m
        // along, the field gate 38 m past that: doing it in order IS a walk of about eighty metres
        // down the canal, so the walk comes out of the puzzle instead of being bolted onto it. And
        // the state is readable in the world — planks turning, water running — which is why this
        // one has no panel while line A's receipt does.
        //
        // None of these choices carries reachesNodes. The puzzle reaches line_b.water itself when
        // the canal is solved (PuzzleBase.solvesNode), so no single gate can close the line.

        /// <summary>What every gate offers: dig it out, or walk away. "line_b" addresses the canal.</summary>
        private static Ch[] GateMenu() => new[]
        {
            C("Cavar a lama e mexer na prancha.", null, nodes: A("line_b.contact", "!line_b.water"),
                items: A("item.bucket"), opens: "line_b"),
            Bye("Voltar.")
        };

        private static Talk HeadSluice()
        {
            var t = new Talk();
            t.Node("menu", "A comporta da cabeceira, onde o canal sai do rio. A prancha está atolada de lama seca.", GateMenu());
            t.Node("hi", "A comporta da cabeceira, onde o canal sai do rio. A prancha está atolada, e ninguém ainda disse o que fazer com ela.", GateMenu());
            t.Node("need", "A comporta da cabeceira está atolada de lama seca. Com um balde, dá para cavar até a prancha ceder.", GateMenu());
            t.Node("open", "A prancha da cabeceira está erguida, e a água do rio entra no canal.", Bye("Voltar."));
            t.Node("done", "A cabeceira está aberta, e a água corre por ela sem parar.", Bye("Voltar."));
            t.Open("done", nodes: A("line_b.water"));
            t.Open("need", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        private static Talk ShadufLever()
        {
            var t = new Talk();
            t.Node("menu", "O shaduf: uma vara comprida sobre um apoio, balde de um lado e contrapeso de barro do outro.", ShadufMenu());
            t.Node("hi", "O shaduf: uma vara comprida sobre um apoio, balde de um lado e contrapeso de barro do outro. Parado, apontando para o sulco seco.", ShadufMenu());
            t.Node("need", "O shaduf espera. A vara desce até o canal e sobe até o sulco, e é assim que a água passa de um nível para o outro.", ShadufMenu());
            t.Node("done", "O shaduf descansa erguido. A água já corre sozinha pelo sulco.", Bye("Voltar."));
            t.Open("done", nodes: A("line_b.water"));
            t.Open("need", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        private static Ch[] ShadufMenu() => new[]
        {
            C("Levantar o shaduf.", null, nodes: A("line_b.contact", "!line_b.water"),
                items: A("item.bucket"), opens: "line_b"),
            Bye("Voltar.")
        };

        /// <summary>
        /// The field gate, where the mud and the water of the world reactions already sit. Keeps the
        /// asset name <c>Sluices</c> so the prop that was there since the first pass carries it.
        /// </summary>
        private static Talk Sluices()
        {
            var t = new Talk();
            t.Node("menu", "A comporta dos campos, a última antes da cevada. Entupida de lama, e a água para logo antes dela.", GateMenu());
            t.Node("hi", "A comporta dos campos, a última antes da cevada. Entupida de lama, e ninguém ainda disse como limpar.", GateMenu());
            t.Node("need", "A comporta dos campos está entupida de lama. Com um balde, dá para tirar balde após balde.", GateMenu());
            t.Node("running", "A comporta dos campos está limpa, e a água corre pelos sulcos da cevada. A lama que sobrou secou na margem.", Bye("Voltar."));
            t.Node("shareA", "A água corre para os dois lados da comporta, para os campos da cidade e para o canal da aldeia.", Bye("Voltar."));
            t.Node("shareB", "A água corre só para o lado dos campos da cidade. O outro canal, o da aldeia de junco, continua seco.", Bye("Voltar."));
            t.Open("shareA", nodes: A("line_b.complete"), flags: A("partilha"));
            t.Open("shareB", nodes: A("line_b.complete"));
            t.Open("running", nodes: A("line_b.water"));
            t.Open("need", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        /// <summary>
        /// The village gate is outside the solution on purpose (<c>order: 0</c>): it exists so the
        /// <c>partilha</c> decision has something to be about. The player may work it before or
        /// after the canal runs, or never.
        /// </summary>
        private static Talk VillageSluice()
        {
            var t = new Talk();
            t.Node("menu", "Uma comporta menor, de lado, para o canal que desce até a aldeia de junco. A prancha está baixada.", GateMenu());
            t.Node("hi", "Uma comporta menor, de lado, para o canal que desce até a aldeia de junco. A prancha está baixada, e o canal atrás dela, seco.", GateMenu());
            t.Node("need", "A comporta da aldeia está baixada. Abri-la é escolha de quem mexe nela: a água que desce por aqui não desce para a cevada.", GateMenu());
            t.Node("shareA", "A prancha da aldeia está erguida, e a água desce pelo canal de junco.", Bye("Voltar."));
            t.Node("shareB", "A prancha da aldeia continua baixada. O canal de junco atrás dela segue seco.", Bye("Voltar."));
            t.Open("shareA", nodes: A("line_b.complete"), flags: A("partilha"));
            t.Open("shareB", nodes: A("line_b.complete"));
            t.Open("need", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        private static Talk ReceiptStation()
        {
            var t = new Talk();
            t.Node("menu", "Uma tábua de argila fresca, ainda lisa, e um junco de ponta redonda. O recibo de rações espera para ser refeito.", C("Começar.", null));
            t.Node("done", "O recibo de rações está refeito, com os sinais de contar bem firmes na argila.", Bye("Voltar."));
            t.Open("done", nodes: A("line_a.puzzle"));
            return t;
        }

        private static Talk ConeMosaic()
        {
            var t = new Talk();
            t.Node("menu", "Uma parede de cones de argila com as pontas em vermelho, preto e branco. No meio do desenho, faltam cones.", C("Começar.", null));
            t.Node("done", "O mosaico está completo: vermelho, preto e branco, em zigue-zague, sem nenhum buraco.", Bye("Voltar."));
            t.Open("done", nodes: A("final_puzzle"));
            return t;
        }
    }
}
