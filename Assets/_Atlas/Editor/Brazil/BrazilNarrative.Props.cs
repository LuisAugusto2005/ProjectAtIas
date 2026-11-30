using static Atlas.EditorTools.Content.DialogueAuthoring;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// The things the player presses E on: the pickup points of the mission items and the minigame hosts that
    /// are objects rather than people. Same state matrix as the talkers — a thing that says
    /// the same sentence before and after the quest has not been written yet.
    /// <para>
    /// A mission item's source gives it while its own quest is open, never twice (<c>"!item.x"</c> on the grant),
    /// and always with a "Devolver" option: the bag is the player's and they can put things back.
    /// </para>
    /// </summary>
    internal static partial class BrazilNarrative
    {
        // ================================================================== Coivara (raízes de mandioca)

        private static Talk Coivara()
        {
            var t = new Talk();
            t.Node("menu", "Troncos queimados e, no meio deles, a rama da mandioca.", Bye());
            t.Node("hi", "Troncos queimados em pé, carvão até o tornozelo e, brotando no meio, a rama da " +
                         "mandioca. As raízes estão logo abaixo.",
                C("Arrancar algumas raízes.", "take", nodes: A("line_a.contact", "!line_a.complete"),
                    items: A("!item.raizes"), grants: A("item.raizes")),
                C("Devolver as raízes à terra.", "back", items: A("item.raizes"), removes: A("item.raizes")),
                Bye());
            t.Node("take", "Três raízes grossas, de casca marrom. É massa que dá para um tipiti cheio.",
                C("Devolver as raízes à terra.", "back", items: A("item.raizes"), removes: A("item.raizes")),
                Bye());
            t.Node("back", "As raízes voltaram para o monte de terra solta.", Bye());
            t.Node("done", "A rama continua brotando entre os troncos queimados. Já não preciso de raiz.", Bye());

            t.Open("done", nodes: A("line_a.complete"));
            t.Open("hi");
            return t;
        }

        // ================================================================== Tipiti (minijogo Sequence, Linha A)

        /// <summary>
        /// Shared by every state, as a person's menu is. The first version gave the "no roots yet" state a node of
        /// its own with nothing but a goodbye, and once <c>line_a.contact</c> was reached that opener shadowed the
        /// menu for good: the player could never choose to make the farinha, and Line A was a dead end.
        /// </summary>
        private static Ch[] TipitiMenu() => new[]
        {
            C("Fazer a farinha.", "work", nodes: A("line_a.contact", "!line_a.farinha"),
                items: A("item.raizes"), opens: "line_a"),
            Bye()
        };

        private static Talk Tipiti()
        {
            var t = new Talk();
            t.Node("menu", "O tipiti pendurado na viga, vazio e frouxo.", TipitiMenu());
            t.Node("hi", "Um cesto comprido de palha trançada pendurado na viga, com um cocho embaixo e o forno " +
                         "de barro aceso ao lado.", TipitiMenu());
            t.Node("work", "Mãos à obra, então. Ralar, encher, pendurar, torrar — e nessa ordem.", TipitiMenu());
            t.Node("need", "O tipiti está vazio. Sem raiz não há massa, e sem massa não há farinha. A coivara " +
                           "fica ali ao lado.", TipitiMenu());
            t.Node("done", "A farinha está peneirada e seca no cocho. Cheiro bom.", TipitiMenu());

            t.Open("done", nodes: A("line_a.farinha"));
            t.Open("need", nodes: A("line_a.contact"));
            t.Open("hi");
            return t;
        }

        // ================================================================== Canoa de casca (minijogo Balance, Linha B)

        private static Talk BarkCanoe()
        {
            var t = new Talk();
            t.Node("menu", "A canoa de casca, encostada na margem.", Bye());
            t.Node("hi", "Uma canoa feita de uma grande casca de árvore, amarrada nas pontas, encostada na " +
                         "margem. Ao lado, uma vara comprida de empurrar.",
                C("Subir o rio nesta canoa.", "go", nodes: A("line_b.contact", "!line_b.canoa"), opens: "line_b"),
                Info("De que ela é feita?", "how", "lore.canoa"),
                Bye());
            t.Node("go", "A correnteza empurra de volta o tempo todo. É manter a canoa no prumo e ir.", Bye());
            t.Node("how", "De uma casca só, inteira, amarrada nas duas pontas. Outras canoas daqui são de tronco " +
                          "escavado.", Bye());
            t.Node("done", "A canoa está amarrada de novo na margem. O rio já foi subido.",
                Info("De que ela é feita?", "how", "lore.canoa"), Bye());
            t.Node("idle", "Uma canoa de casca encostada na margem, amarrada. Não tenho o que fazer com ela agora.",
                Info("De que ela é feita?", "how", "lore.canoa"), Bye());

            t.Open("done", nodes: A("line_b.canoa"));
            t.Open("hi", nodes: A("line_b.contact"));
            t.Open("idle");
            return t;
        }

        // ================================================================== Poço da cachoeira

        private static Talk FallsPool()
        {
            var t = new Talk();
            t.Node("menu", "O poço fundo ao pé da queda, cheio de borrifo.", Bye());
            t.Node("hi", "A água desce do paredão e cai num poço fundo. O borrifo molha a pedra toda em volta, e " +
                         "o barulho não deixa ouvir mais nada.",
                C("Encher a cabaça.", "fill", nodes: A("line_b.canoa", "!line_b.nascente"),
                    items: A("item.cabaca"), reaches: A("line_b.nascente")),
                Info("De onde vem essa água?", "spring", "lore.nascente"),
                Bye());
            t.Node("fill", "A cabaça encheu num segundo, e a água está gelada. Esta desceu da serra: é da " +
                           "nascente mesmo.", Bye());
            t.Node("spring", "Da serra, logo atrás. Muitos rios que abastecem cidades brasileiras nascem na Mata " +
                             "Atlântica, e a floresta ajuda a proteger as nascentes e as margens.", Bye());
            t.Node("done", "O poço continua batendo na pedra. A cabaça já está cheia.",
                Info("De onde vem essa água?", "spring", "lore.nascente"), Bye());
            t.Node("idle", "Um poço fundo ao pé da queda. Água boa, mas não tenho em que levar.",
                Info("De onde vem essa água?", "spring", "lore.nascente"), Bye());

            t.Open("done", nodes: A("line_b.nascente"));
            t.Open("hi", nodes: A("line_b.contact"));
            t.Open("idle");
            return t;
        }

        // ================================================================== Barranco de barro (Linha C)

        private static Talk ClayBank()
        {
            var t = new Talk();
            t.Node("menu", "O barranco cortado pelo rio, com o barro à vista.", Bye());
            t.Node("hi", "O rio cortou o barranco e deixou o barro à vista, numa faixa clara. Dá para tirar com " +
                         "a mão.",
                C("Tirar um pouco de barro.", "take", nodes: A("line_c.contact", "!line_c.complete"),
                    items: A("!item.barro"), grants: A("item.barro")),
                C("Devolver o barro ao barranco.", "back", items: A("item.barro"), removes: A("item.barro")),
                Bye());
            t.Node("take", "Barro pesado e liso, sem pedra dentro. É desse que saem as igaçabas.",
                C("Devolver o barro ao barranco.", "back", items: A("item.barro"), removes: A("item.barro")),
                Bye());
            t.Node("back", "O barro voltou para a faixa clara do barranco.", Bye());
            t.Node("done", "O barranco continua ali, com a faixa clara à vista. Já tenho barro bastante.", Bye());

            t.Open("done", nodes: A("line_c.complete"));
            t.Open("hi");
            return t;
        }

        // ================================================================== Varais da praça (sementes)

        private static Talk DryingRacks()
        {
            var t = new Talk();
            t.Node("menu", "Os varais da praça, cheios de coisas secando ao sol.", Bye());
            t.Node("hi", "Plataformas de varas no sol, com sementes, raízes em rodelas e peixe secando. Um cesto " +
                         "de sementes graúdas está no canto.",
                C("Pegar um punhado de sementes secas.", "take", nodes: A("line_c.pintura", "!line_c.complete"),
                    items: A("!item.sementes"), grants: A("item.sementes")),
                C("Devolver as sementes ao cesto.", "back", items: A("item.sementes"),
                    removes: A("item.sementes")),
                Bye());
            t.Node("take", "Sementes duras e secas. Sacudidas na mão, já fazem barulho.",
                C("Devolver as sementes ao cesto.", "back", items: A("item.sementes"),
                    removes: A("item.sementes")),
                Bye());
            t.Node("back", "As sementes voltaram para o cesto do canto.", Bye());
            t.Node("done", "Os varais continuam cheios, secando ao sol.", Bye());
            t.Node("idle", "Varais no sol, com sementes, rodelas de raiz e peixe secando. Não preciso de nada " +
                           "disso agora.", Bye());

            t.Open("done", nodes: A("line_c.complete"));
            t.Open("hi", nodes: A("line_c.pintura"));
            t.Open("idle");
            return t;
        }

        // ================================================================== Toras de pau-brasil (escambo)

        private static Talk BrazilwoodLogs()
        {
            var t = new Talk();
            t.Node("menu", "As toras derrubadas, com o miolo vermelho à mostra.", Bye());
            t.Node("hi", "Toras curtas empilhadas no chão do bosque. O corte mostra o miolo, de um vermelho " +
                         "escuro que mancha a mão.",
                C("Carregar uma tora.", "take", nodes: A("side.escambo.contact", "!side.escambo.complete"),
                    items: A("!item.toras"), grants: A("item.toras")),
                C("Devolver a tora à pilha.", "back", items: A("item.toras"), removes: A("item.toras")),
                Info("Por que esta madeira é vermelha?", "red", "lore.pau_brasil"),
                Bye());
            t.Node("take", "Pesa, e o vermelho fica na palma da mão.",
                C("Devolver a tora à pilha.", "back", items: A("item.toras"), removes: A("item.toras")),
                Bye());
            t.Node("back", "A tora voltou para a pilha.", Bye());
            t.Node("red", "Os tupis chamam esta árvore de ibirapitanga, algo como \"árvore vermelha\". Do tronco " +
                          "se tira uma tinta vermelha, muito valorizada na Europa para tingir tecidos.", Bye());
            t.Node("done", "A pilha continua ali, com o miolo vermelho à mostra.",
                Info("Por que esta madeira é vermelha?", "red", "lore.pau_brasil"), Bye());
            t.Node("idle", "Toras derrubadas com o miolo vermelho à mostra, e tocos em volta.",
                Info("Por que esta madeira é vermelha?", "red", "lore.pau_brasil"), Bye());

            t.Open("done", nodes: A("side.escambo.complete"));
            t.Open("hi", nodes: A("side.escambo.contact"));
            t.Open("idle");
            return t;
        }

        // ================================================================== Folhas da pedra alta (side quest)

        private static Talk RockLeaves()
        {
            var t = new Talk();
            t.Node("menu", "Uma touceira de folhas duras na fenda da pedra.", Bye());
            t.Node("hi", "No alto da pedra, numa fenda cheia de terra, uma touceira de folhas duras e brilhantes. " +
                         "Daqui se vê a floresta inteira até o mar.",
                C("Colher as folhas.", "take", nodes: A("side.ervas.ask", "!side.ervas.found"),
                    reaches: A("side.ervas.found")),
                Bye());
            t.Node("take", "Folhas grossas, de cheiro forte quando se amassa a ponta. São as do pajé.", Bye());
            t.Node("done", "A touceira continua na fenda, e lá embaixo a floresta não acaba.", Bye());
            t.Node("idle", "Uma touceira de folhas duras na fenda da pedra. Não sei para que serve.", Bye());

            t.Open("done", nodes: A("side.ervas.found"));
            t.Open("hi", nodes: A("side.ervas.ask"));
            t.Open("idle");
            return t;
        }
    }
}
