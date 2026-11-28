using Atlas.EditorTools.Content;
using static Atlas.EditorTools.Content.DialogueAuthoring;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// The things the player presses E on: the Jizo statue, the three mission-item sources, the harbour lantern,
    /// the chozuya, the sea torii and the sacred rock. The minigames live on the last four (opensOnChoice).
    /// </summary>
    internal static partial class JapanNarrative
    {
        // ------------------------------------------------ Estátua de Jizō

        private static Ch[] JizoMenu() => new[]
        {
            C("Ler a placa.", "q", nodes: A("!jizo_gate")),
            Bye("Seguir viagem.")
        };

        private static Talk JizoStatue()
        {
            var t = new Talk();
            t.Node("menu", "Uma estátua de Jizō, de pedra, com um pano vermelho no pescoço. Aos pés dela, uma placa de madeira com uma pergunta.", JizoMenu());
            t.Node("hi", "Uma estátua de Jizō à beira da estrada: ele protege crianças e viajantes. Aos pés dela, uma placa com uma pergunta escrita.", JizoMenu());
            t.Node("sent", "A placa espera a sua resposta. O Viajante que anda entre as cerejeiras deve saber.", JizoMenu());
            t.Node("carry", "Você carrega algo, e Jizō olha as suas mãos, mas é uma resposta que ele quer.", JizoMenu());
            t.Node("blessing", "Jizō sorri na pedra e no pano vermelho. Ele protege viajantes, e a sua estrada, agora, está um pouco mais segura.", Bye("Obrigado, Jizō."));
            t.Node("after", "O sol bate no rosto de pedra de Jizō. Alguém deixou uma flor de cerejeira aos pés dele.", Bye("Seguir viagem."));

            t.Node("q", "A placa pergunta: por que as flores de cerejeira lembram que a vida passa?",
                C("Porque dão frutos doces.", "wrong", nodes: A("!access_quest.found"), reaches: A("access_quest")),
                C("Porque florescem e caem em poucos dias.", "ok", nodes: A("!access_quest.found"), reaches: A("jizo_gate")),
                C("O Viajante me contou: florescem e caem em poucos dias.", "okTraveler", nodes: A("access_quest.found"),
                    reaches: A("jizo_gate")),
                C("Não sei.", "wrong", nodes: A("!access_quest.found"), reaches: A("access_quest")),
                Bye("Volto depois."));
            t.Node("ok", "A pedra parece mais quente ao toque. Jizō aceita a resposta: tudo o que floresce passa depressa, e por isso se olha com atenção.", Bye("Obrigado, Jizō."));
            t.Node("okTraveler", "Jizō aceita a resposta que um viajante deu a outro. A pedra parece mais quente ao toque: a estrada será mais leve para você.", Bye("Obrigado, Jizō."));
            t.Node("wrong", "A placa não muda, e a estátua guarda silêncio. Talvez alguém que passa o dia sob estas cerejeiras saiba a resposta: um viajante anda por aqui, olhando as flores.", Bye("Vou procurar o Viajante."));

            t.Open("after", nodes: A("battle"));
            t.Open("blessing", nodes: A("jizo_gate"));
            t.OpenCarrying("carry", A("!jizo_gate"));
            t.Open("sent", nodes: A("access_quest"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Trouxa do Viajante

        private static Ch[] LuggageMenu() => new[]
        {
            C("Pegar a trouxa.", "took", nodes: A("access_quest", "!access_quest.found"), items: A("!item.luggage"),
                grants: A("item.luggage")),
            C("Devolver a trouxa onde estava.", "gave", items: A("item.luggage"), removes: A("item.luggage")),
            Bye("Deixar.")
        };

        private static Talk LostLuggage()
        {
            var t = new Talk();
            t.Node("menu", "Uma trouxa de pano, com um nó firme, caída sob uma cerejeira.", LuggageMenu());
            t.Node("hi", "Uma trouxa de pano, com um nó firme, presa entre as raízes de uma cerejeira. Não é sua, e é melhor deixá-la onde está até saber de quem é.", LuggageMenu());
            t.Node("take", "A trouxa que o vento levou: pano grosso, nó firme, ainda com cheiro de estrada. O Viajante deve estar procurando por ela.", LuggageMenu());
            t.Node("have", "Você já leva a trouxa. O Viajante espera entre as cerejeiras.", LuggageMenu());
            t.Node("carry", "Você já leva outra coisa, mas a trouxa é leve e cabe junto.", LuggageMenu());
            t.Node("done", "Só o capim amassado marca onde a trouxa ficou. Ela já voltou ao dono.", Bye("Voltar."));
            t.Node("after", "Sob o sol, o capim onde a trouxa ficou já secou.", Bye("Voltar."));
            t.Node("took", "Você levanta a trouxa. É leve, e o pano está úmido de orvalho.", Bye("Levar ao Viajante."));
            t.Node("gave", "Você deixa a trouxa onde estava, sob a cerejeira.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("access_quest.found"));
            t.Open("have", items: A("item.luggage"));
            t.OpenCarrying("carry", A("access_quest", "!access_quest.found"), "item.luggage");
            t.Open("take", nodes: A("access_quest"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Pilha de carvão

        private static Ch[] PileMenu() => new[]
        {
            C("Pegar o carvão de pinho.", "took", nodes: A("line_a.contact", "!line_a.charcoal"),
                items: A("!item.charcoal"), grants: A("item.charcoal")),
            C("Devolver o carvão.", "gave", items: A("item.charcoal"), removes: A("item.charcoal")),
            Bye("Deixar.")
        };

        private static Talk CharcoalPile()
        {
            var t = new Talk();
            t.Node("menu", "Uma pilha de carvão de pinho, preto e leve, ao lado de um barril.", PileMenu());
            t.Node("hi", "Uma pilha de carvão de pinho, preto e leve, com cheiro de resina. Alguém deve estar precisando dele.", PileMenu());
            t.Node("take", "Carvão de pinho, a poucos passos da forja. O Ferreiro está sem fogo desde a tempestade e precisa dele.", PileMenu());
            t.Node("have", "Você já leva o carvão. O Ferreiro espera na forja.", PileMenu());
            t.Node("carry", "Você já leva outra coisa, mas o carvão cabe junto.", PileMenu());
            t.Node("done", "A pilha continua ali, menor. O carvão que você levou já acendeu a forja.", Bye("Voltar."));
            t.Node("after", "O sol bate na pilha de carvão, e na forja ao lado o martelo trabalha de novo.", Bye("Voltar."));
            t.Node("took", "Você enche os braços de carvão de pinho. É leve, e deixa os dedos pretos.", Bye("Levar ao Ferreiro."));
            t.Node("gave", "Você devolve o carvão à pilha.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("line_a.charcoal"));
            t.Open("have", items: A("item.charcoal"));
            t.OpenCarrying("carry", A("line_a.contact", "!line_a.charcoal"), "item.charcoal");
            t.Open("take", nodes: A("line_a.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Jarro de óleo

        private static Ch[] JarMenu() => new[]
        {
            C("Levar o jarro de óleo.", "took", nodes: A("line_b.contact", "!line_b.lit"),
                items: A("!item.lamp_oil"), grants: A("item.lamp_oil")),
            C("Devolver o jarro.", "gave", items: A("item.lamp_oil"), removes: A("item.lamp_oil")),
            Bye("Deixar.")
        };

        private static Talk OilJar()
        {
            var t = new Talk();
            t.Node("menu", "Um jarro de barro com óleo de colza, o bom óleo de lamparina.", JarMenu());
            t.Node("hi", "Um jarro de barro com óleo de colza, o bom óleo de lamparina: o de peixe é mais barato, mas fede. Está junto das casas dos pescadores.", JarMenu());
            t.Node("take", "O jarro de óleo de colza de que o Pescador falou. A lanterna do cais, a poucos passos, está apagada e precisa dele.", JarMenu());
            t.Node("have", "Você já leva o jarro de óleo. A lanterna do cais espera.", JarMenu());
            t.Node("carry", "Você já leva outra coisa, mas o jarro cabe junto.", JarMenu());
            t.Node("done", "O jarro está vazio: o óleo foi para a lanterna, e a chama aguenta o vento.", Bye("Voltar."));
            t.Node("after", "O jarro vazio seca ao sol, encostado na parede. Hoje a lanterna não precisa dele.", Bye("Voltar."));
            t.Node("took", "Você ergue o jarro. É pesado, e o óleo balança lá dentro.", Bye("Levar à lanterna."));
            t.Node("gave", "Você põe o jarro de volta junto da parede da casa.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("line_b.lit"));
            t.Open("have", items: A("item.lamp_oil"));
            t.OpenCarrying("carry", A("line_b.contact", "!line_b.lit"), "item.lamp_oil");
            t.Open("take", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Lanterna do cais

        /// <summary>
        /// A porta do minijogo. "line_b" endereça a MinigameStation da lanterna; o óleo na mão faz a opção existir, e o nó
        /// line_b.lit o devolve. Nenhuma escolha daqui carrega reachesNodes: quem alcança o nó é a estação.
        /// </summary>
        private static Ch[] LanternMenu() => new[]
        {
            C("Encher de óleo e acender.", null, nodes: A("line_b.contact", "!line_b.lit"),
                items: A("item.lamp_oil"), opens: "line_b"),
            Bye("Deixar.")
        };

        private static Talk HarborLantern()
        {
            var t = new Talk();
            t.Node("menu", "Uma lanterna de pedra no fim do cais, fria e escura. Era a luz que guiava os barcos à noite.", LanternMenu());
            t.Node("hi", "A lanterna de pedra do cais está fria e apagada. Antes da tempestade, era o farol da vila.", LanternMenu());
            t.Node("need", "A lanterna de pedra está fria. Sem óleo, não acende. Um jarro de óleo fica junto das casas dos pescadores, a poucos passos.", LanternMenu());
            t.Node("have", "A lanterna espera o óleo. Encha-a e acenda, mas proteja a chama: o vento do mar quer apagá-la.", LanternMenu());
            t.Node("lit", "A chama balança, mas se mantém. Os barcos a veem de longe, e o cais volta a ter luz.", Bye("Voltar."));
            t.Node("after", "A lanterna queima mesmo com sol: um farol que o dia dispensou, mas que a vila não quer apagar.", Bye("Voltar."));
            t.Node("carry", "Você carrega outra coisa, e a lanterna continua fria. O que ela quer é óleo.", LanternMenu());

            t.Open("after", nodes: A("battle"));
            t.Open("lit", nodes: A("line_b.lit"));
            t.Open("have", nodes: A("line_b.contact"), items: A("item.lamp_oil"));
            t.OpenCarrying("carry", A("line_b.contact", "!line_b.lit"), "item.lamp_oil");
            t.Open("need", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Chōzuya

        private static Ch[] ChozuyaMenu() => new[]
        {
            C("Purificar-se.", null, nodes: A("line_c.contact", "!line_c.purified"), opens: "line_c"),
            Bye("Deixar.")
        };

        private static Talk Chozuya()
        {
            var t = new Talk();
            t.Node("menu", "O chōzuya: uma bacia de pedra com água corrente e conchas de cabo longo, sob um telhadinho de madeira.", ChozuyaMenu());
            t.Node("hi", "O chōzuya, na entrada do santuário: bacia de pedra, água fresca, conchas de cabo longo. Quem entra se purifica aqui antes de rezar.", ChozuyaMenu());
            t.Node("need", "A Miko pediu a purificação, em três passos: concha na mão direita para lavar a esquerda, depois o inverso, e por fim a água na palma para enxaguar a boca.", ChozuyaMenu());
            t.Node("carry", "Você leva outras coisas, mas a concha é leve e a água é de graça. Pegue-a sem pressa.", ChozuyaMenu());
            t.Node("done", "A água ainda escorre pela bacia. Você está puro, e a Miko espera uma resposta sua.", Bye("Voltar."));
            t.Node("after", "O chōzuya reflete um céu limpo. A água continua a correr, igual para todos.", Bye("Voltar."));

            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("line_c.purified"));
            t.OpenCarrying("carry", A("line_c.contact", "!line_c.purified"));
            t.Open("need", nodes: A("line_c.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Torii do Mar

        /// <summary>
        /// Um objeto do mito abre a ponte, não três: a mesma opção escrita uma vez por fragmento, cada uma exigindo NÃO
        /// ter os de cima, para que exatamente uma apareça (as condições são E, não há "qualquer um").
        /// </summary>
        private static Ch[] SeaToriiMenu() => new[]
        {
            C("Mostrar um objeto do mito.", "show", nodes: A("!sea_torii_gate"),
                items: A("fragment_a"), reaches: A("sea_torii_gate")),
            C("Mostrar um objeto do mito.", "show", nodes: A("!sea_torii_gate"),
                items: A("fragment_b", "!fragment_a"), reaches: A("sea_torii_gate")),
            C("Mostrar um objeto do mito.", "show", nodes: A("!sea_torii_gate"),
                items: A("fragment_c", "!fragment_a", "!fragment_b"), reaches: A("sea_torii_gate")),
            Bye("Deixar.")
        };

        private static Talk SeaTorii()
        {
            var t = new Talk();
            t.Node("menu", "O grande torii dentro do mar, vermelho contra as nuvens.", SeaToriiMenu());
            t.Node("hi", "O grande torii dentro do mar, vermelho contra as nuvens. A tempestade bate na ponte, e a passagem está fechada. Algo do mito talvez a abra.", SeaToriiMenu());
            t.Node("holdOne", "O torii parece reconhecer um objeto do mito na sua mão. Mostre-o.", SeaToriiMenu());
            t.Node("holdAll", "Você carrega o espelho, a joia e o ramo. Um deles basta para abrir a ponte, mas na ilha os três serão precisos.", SeaToriiMenu());
            t.Node("carry", "O torii espera um objeto do mito: o espelho, a joia ou o ramo. O que você carrega agora não o abre.", SeaToriiMenu());
            t.Node("show", "Você mostra o objeto ao torii. A ponte estala, a água recua devagar sobre as tábuas, e a passagem para a ilha se abre.", Bye("Atravessar depois."));
            t.Node("open", "A ponte está aberta. A tempestade ainda ronca ao fundo, mas o caminho para a ilha de Susanoo é seu.", Bye("Voltar."));
            t.Node("after", "Sob o céu claro, o torii se reflete na maré. A ponte está livre.", Bye("Voltar."));

            t.Open("after", nodes: A("battle"));
            t.Open("open", nodes: A("sea_torii_gate"));
            t.Open("holdAll", items: A("fragment_a", "fragment_b", "fragment_c"));
            t.Open("holdOne", items: A("fragment_a"));
            t.Open("holdOne", items: A("fragment_b"));
            t.Open("holdOne", items: A("fragment_c"));
            t.OpenCarrying("carry", A("!sea_torii_gate"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Rocha sagrada

        /// <summary>
        /// A porta do minijogo final: "final" endereça a MinigameStation da rocha. Os três objetos na mão fazem a opção
        /// existir; quem alcança final_puzzle é a estação.
        /// </summary>
        private static Ch[] RockMenu() => new[]
        {
            C("Recriar a cena do mito.", null, nodes: A("summit", "!final_puzzle"),
                items: A("fragment_a", "fragment_b", "fragment_c"), opens: "final"),
            Bye("Voltar.")
        };

        private static Talk SacredRock()
        {
            var t = new Talk();
            const string head = "A rocha sagrada, presa numa shimenawa, a corda trançada de palha de arroz que marca o sagrado. ";
            t.Node("menu", "Uma grande rocha cercada por uma shimenawa. À frente dela, o chão está nu.", RockMenu());
            t.Node("hi", head + "Para recriar a cena do mito, faltam o grande espelho, a joia magatama e o ramo de sakaki.", RockMenu());
            t.Node("missAB", head + "Para recriar a cena, faltam o grande espelho e a joia magatama.", RockMenu());
            t.Node("missAC", head + "Para recriar a cena, faltam o grande espelho e o ramo de sakaki.", RockMenu());
            t.Node("missBC", head + "Para recriar a cena, faltam a joia magatama e o ramo de sakaki.", RockMenu());
            t.Node("missA", head + "Para recriar a cena, falta o grande espelho.", RockMenu());
            t.Node("missB", head + "Para recriar a cena, falta a joia magatama.", RockMenu());
            t.Node("missC", head + "Para recriar a cena, falta o ramo de sakaki.", RockMenu());
            t.Node("early", "Você tem os três objetos, mas a cena do mito só se recria no alto da ilha, diante da rocha.", RockMenu());
            t.Node("ready", "Os três objetos estão com você: o ramo no chão, a joia nos galhos de cima, o espelho nos do meio, como os deuses fizeram diante da caverna.", RockMenu());
            t.Node("done", "A cena está pronta: o ramo, a joia e o espelho brilham diante da rocha. A arena se fechou em volta, e Susanoo espera.", Bye("Voltar."));
            t.Node("after", "O sol brilha sobre a rocha. O ramo e o espelho refletem a luz, e a shimenawa balança calma.", Bye("Voltar."));
            t.Node("carry", "Você carrega outra coisa, mas a rocha pede o espelho, a joia e o ramo: nada além.", RockMenu());

            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("final_puzzle"));
            t.Open("ready", nodes: A("summit"), items: A("fragment_a", "fragment_b", "fragment_c"));
            t.Open("early", items: A("fragment_a", "fragment_b", "fragment_c"));
            t.Open("missC", items: A("fragment_a", "fragment_b", "!fragment_c"));
            t.Open("missB", items: A("fragment_a", "!fragment_b", "fragment_c"));
            t.Open("missA", items: A("!fragment_a", "fragment_b", "fragment_c"));
            t.Open("missBC", items: A("fragment_a", "!fragment_b", "!fragment_c"));
            t.Open("missAC", items: A("!fragment_a", "fragment_b", "!fragment_c"));
            t.Open("missAB", items: A("!fragment_a", "!fragment_b", "fragment_c"));
            t.OpenCarrying("carry", null);
            t.Open("hi");
            return t;
        }
    }
}
