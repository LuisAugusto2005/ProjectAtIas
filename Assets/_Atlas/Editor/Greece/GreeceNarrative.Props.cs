using Atlas.EditorTools.Content;
using static Atlas.EditorTools.Content.DialogueAuthoring;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// The things the player presses E on: the herm, the ostraka urn, the weapon rack, the basket of symbols, Athena's
    /// altar, the truce stone at the foot of the stair and the fallen column. The minigames live on the urn, the altar
    /// and the column (opensOnChoice); the phalanx lives on the Jovem Espartana herself.
    /// </summary>
    internal static partial class GreeceNarrative
    {
        // ------------------------------------------------ Herma

        private static Ch[] HermMenu() => new[]
        {
            C("Ler a pergunta.", "q", nodes: A("!herm_gate")),
            Bye("Seguir viagem.")
        };

        private static Talk Herm()
        {
            var t = new Talk();
            t.Node("menu", "Uma herma: um pilar de pedra com a cabeça de Hermes. Na pedra, uma pergunta gravada.", HermMenu());
            t.Node("hi", "A herma do cruzamento: um pilar de pedra com a cabeça de Hermes, deus dos viajantes. Gravada na pedra, uma pergunta.", HermMenu());
            t.Node("sent", "A pergunta continua gravada. O Viajante, perto da fonte do cruzamento, deve saber a resposta.", HermMenu());
            t.Node("carry", "Você carrega algo, mas Hermes quer uma resposta, não uma oferenda.", HermMenu());
            t.Node("blessing", "Hermes parece sorrir na pedra. Quem viaja com a bênção dele chega mais longe.", Bye("Obrigado, Hermes."));
            t.Node("after", "O sol bate na herma. Alguém deixou um ramo de oliveira aos pés dela.", Bye("Seguir viagem."));

            t.Node("q", "A pergunta gravada na pedra: qual deusa deu a oliveira a Atenas?",
                C("Hera.", "wrong", nodes: A("!access_quest.found"), reaches: A("access_quest")),
                C("Atena.", "ok", nodes: A("!access_quest.found"), reaches: A("herm_gate")),
                C("Ártemis.", "wrong", nodes: A("!access_quest.found"), reaches: A("access_quest")),
                C("O Viajante me contou: Atena.", "okTraveler", nodes: A("access_quest.found"), reaches: A("herm_gate")),
                C("Não sei.", "wrong", nodes: A("!access_quest.found"), reaches: A("access_quest")),
                Bye("Volto depois."));
            t.Node("ok", "A pedra parece mais quente ao toque. Hermes aceita a resposta: foi Atena, com a oliveira.", Bye("Obrigado, Hermes."));
            t.Node("okTraveler", "Hermes aceita a resposta que um viajante deu a outro. A estrada parece mais leve.", Bye("Obrigado, Hermes."));
            t.Node("wrong", "A pergunta continua gravada, e a herma, em silêncio. Talvez alguém da estrada saiba: um viajante assustado está perto da fonte.", Bye("Vou procurar o Viajante."));

            t.Open("after", nodes: A("battle"));
            t.Open("blessing", nodes: A("herm_gate"));
            t.OpenCarrying("carry", A("!herm_gate"));
            t.Open("sent", nodes: A("access_quest"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Urna dos óstracos (minijogo da linha A)

        /// <summary>
        /// A porta do minijogo: "line_a" endereça a MinigameStation da urna. Nenhuma escolha daqui carrega reachesNodes:
        /// quem alcança line_a.counted é a estação.
        /// </summary>
        private static Ch[] UrnMenu() => new[]
        {
            C("Contar os votos.", null, nodes: A("line_a.contact", "!line_a.counted"), opens: "line_a"),
            Bye("Deixar.")
        };

        private static Talk OstrakaUrn()
        {
            var t = new Talk();
            t.Node("menu", "Uma urna de barro tombada, com cacos de cerâmica espalhados em volta.", UrnMenu());
            t.Node("hi", "Uma urna de barro tombada, com cacos de cerâmica espalhados em volta. Em cada caco, um nome riscado. Melhor não mexer no voto dos outros sem motivo.", UrnMenu());
            t.Node("need", "A urna que o raio derrubou. Os cacos estão espalhados, cada um com um nome riscado. O Oleiro quer saber quem teve mais votos.", UrnMenu());
            t.Node("carry", "Você carrega outra coisa, mas os cacos não pesam nada. Dá para contar assim mesmo.", UrnMenu());
            t.Node("done", "Os cacos estão em pilhas, por nome: quatro, quatro e dois. Empate. O Oleiro ainda não votou.", Bye("Voltar."));
            t.Node("closed", "A urna está de pé de novo, com um caco a mais dentro.", Bye("Voltar."));
            t.Node("after", "Sob o sol, a urna de barro brilha. A contagem terminou, e a cidade votou.", Bye("Voltar."));

            t.Open("after", nodes: A("battle"));
            t.Open("closed", nodes: A("line_a.complete"));
            t.Open("done", nodes: A("line_a.counted"));
            t.OpenCarrying("carry", A("line_a.contact", "!line_a.counted"));
            t.Open("need", nodes: A("line_a.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Suporte de armas (linha B)

        private static Ch[] RackMenu() => new[]
        {
            C("Pegar uma lança e um escudo.", "took", nodes: A("line_b.contact", "!line_b.armed"), reaches: A("line_b.armed")),
            Bye("Deixar.")
        };

        private static Talk WeaponRack()
        {
            var t = new Talk();
            t.Node("menu", "Um suporte de madeira com lanças compridas e escudos redondos.", RackMenu());
            t.Node("hi", "Um suporte de madeira com lanças compridas e escudos redondos de bronze. São do treino: melhor não pegar sem alguém pedir.", RackMenu());
            t.Node("take", "As lanças e os escudos de treino. A Jovem Espartana disse que falta um escudo na fila.", RackMenu());
            t.Node("carry", "Você já leva outra coisa, mas o escudo vai no braço, não na mão.", RackMenu());
            t.Node("done", "Falta um par no suporte: o que está com você.", Bye("Voltar."));
            t.Node("after", "O suporte está cheio de novo. O treino volta amanhã.", Bye("Voltar."));
            t.Node("took", "Você pega uma lança e prende o escudo no braço esquerdo. É pesado e grande, feito para cobrir mais que uma pessoa.", Bye("Levar à fila."));

            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("line_b.armed"));
            t.OpenCarrying("carry", A("line_b.contact", "!line_b.armed"));
            t.Open("take", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Cesta de símbolos (item de missão da linha C)

        private static Ch[] BasketMenu() => new[]
        {
            C("Pegar a cesta.", "took", nodes: A("line_c.contact", "!line_c.symbols"), items: A("!item.symbols"),
                grants: A("item.symbols")),
            C("Devolver a cesta onde estava.", "gave", items: A("item.symbols"), removes: A("item.symbols")),
            Bye("Deixar.")
        };

        private static Talk SymbolsBasket()
        {
            var t = new Talk();
            t.Node("menu", "Uma cesta tombada na pedra, com pequenas figuras dentro.", BasketMenu());
            t.Node("hi", "Uma cesta tombada na pedra, com pequenas figuras dentro: um ramo, uma coruja, um tridente, um raio, um arco. Não parece estar aqui por acaso.", BasketMenu());
            t.Node("take", "A cesta que rolou do altar. A Sacerdotisa espera por ela, do outro lado da Acrópole.", BasketMenu());
            t.Node("have", "Você já leva a cesta. O altar fica no lado leste, depois do Partenon.", BasketMenu());
            t.Node("done", "Só uma marca na pedra mostra onde a cesta caiu. Os símbolos voltaram ao altar.", Bye("Voltar."));
            t.Node("after", "Sob o sol, a pedra do Propileu está limpa.", Bye("Voltar."));
            t.Node("took", "Você levanta a cesta. É leve, e as figuras tilintam lá dentro.", Bye("Levar ao altar."));
            t.Node("gave", "Você deixa a cesta onde estava.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("line_c.symbols"));
            t.Open("have", items: A("item.symbols"));
            t.Open("take", nodes: A("line_c.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Altar de Atena (minijogo da linha C)

        private static Ch[] AltarMenu() => new[]
        {
            C("Devolver os símbolos aos deuses.", null, nodes: A("line_c.contact", "!line_c.symbols"),
                items: A("item.symbols"), opens: "line_c"),
            Bye("Deixar.")
        };

        private static Talk AthenaAltar()
        {
            var t = new Talk();
            t.Node("menu", "O grande altar de Atena, ao ar livre, diante dos templos.", AltarMenu());
            t.Node("hi", "O grande altar de Atena, ao ar livre, diante dos templos. Hoje está vazio, sem oferendas nem símbolos.", AltarMenu());
            t.Node("need", "O altar vazio. Os símbolos rolaram com a cesta até o Propileu, a entrada da Acrópole, do outro lado.", AltarMenu());
            t.Node("have", "Os símbolos estão na sua cesta. Ponha cada um com o seu deus.", AltarMenu());
            t.Node("done", "Cada deus com o seu símbolo. O altar está completo, e a Sacerdotisa espera uma resposta sua.", Bye("Voltar."));
            t.Node("after", "O sol bate no altar, e os símbolos dos deuses brilham.", Bye("Voltar."));

            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("line_c.symbols"));
            t.Open("have", nodes: A("line_c.contact"), items: A("item.symbols"));
            t.Open("need", nodes: A("line_c.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Marco da trégua (pé da escadaria)

        /// <summary>
        /// Um ramo afasta os raios, não três: a mesma opção escrita uma vez por fragmento, cada uma exigindo NÃO ter os de
        /// cima, para que exatamente uma apareça (as condições são E, não há "qualquer um").
        /// </summary>
        private static Ch[] StoneMenu() => new[]
        {
            C("Mostrar um ramo da coroa.", "show", nodes: A("!stair_gate"),
                items: A("fragment_a"), reaches: A("stair_gate")),
            C("Mostrar um ramo da coroa.", "show", nodes: A("!stair_gate"),
                items: A("fragment_b", "!fragment_a"), reaches: A("stair_gate")),
            C("Mostrar um ramo da coroa.", "show", nodes: A("!stair_gate"),
                items: A("fragment_c", "!fragment_a", "!fragment_b"), reaches: A("stair_gate")),
            Bye("Deixar.")
        };

        private static Talk TruceStone()
        {
            var t = new Talk();
            t.Node("menu", "Um marco de pedra no pé da escadaria, com uma coroa de oliveira gravada.", StoneMenu());
            t.Node("hi", "Um marco de pedra no pé da escadaria, com uma coroa de oliveira gravada. Os raios caem sem parar logo atrás dele: ninguém sobe.", StoneMenu());
            t.Node("holdOne", "Os raios hesitam quando você chega perto. Eles parecem reconhecer o ramo na sua mão.", StoneMenu());
            t.Node("holdAll", "Você carrega os três ramos. Um basta para os raios recuarem, mas lá em cima a coroa vai precisar dos três.", StoneMenu());
            t.Node("carry", "O marco espera um ramo da coroa de oliveira. O que você carrega agora não afasta raio nenhum.", StoneMenu());
            t.Node("show", "Você ergue o ramo. Um último raio cai, e depois nada: o céu sobre a escadaria se cala. O caminho está livre.", Bye("Subir depois."));
            t.Node("open", "A escadaria está livre. Lá em cima, as nuvens de Zeus ainda giram sobre o templo.", Bye("Voltar."));
            t.Node("after", "O céu está limpo sobre a escadaria. No marco, a coroa gravada parece mais nítida.", Bye("Voltar."));

            t.Open("after", nodes: A("battle"));
            t.Open("open", nodes: A("stair_gate"));
            t.Open("holdAll", items: A("fragment_a", "fragment_b", "fragment_c"));
            t.Open("holdOne", items: A("fragment_a"));
            t.Open("holdOne", items: A("fragment_b"));
            t.Open("holdOne", items: A("fragment_c"));
            t.OpenCarrying("carry", A("!stair_gate"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Coluna caída (minijogo final)

        /// <summary>
        /// A porta do minijogo final: "final" endereça a MinigameStation da coluna. Os três ramos na mão fazem a opção
        /// existir; quem alcança final_puzzle é a estação.
        /// </summary>
        private static Ch[] ColumnMenu() => new[]
        {
            C("Trançar a coroa e erguer a coluna.", null, nodes: A("summit", "!final_puzzle"),
                items: A("fragment_a", "fragment_b", "fragment_c"), opens: "final"),
            Bye("Voltar.")
        };

        private static Talk FallenColumn()
        {
            var t = new Talk();
            const string head = "Tambores de uma coluna dórica caídos na pedra, ao lado de um capitel rachado. ";
            t.Node("menu", "Tambores de uma coluna caídos na pedra, ao lado de um capitel rachado.", ColumnMenu());
            t.Node("hi", head + "Para trançar a coroa e erguer a coluna, faltam os ramos de Atenas, de Esparta e dos deuses.", ColumnMenu());
            t.Node("missAB", head + "Para trançar a coroa, faltam os ramos de Atenas e de Esparta.", ColumnMenu());
            t.Node("missAC", head + "Para trançar a coroa, faltam os ramos de Atenas e dos deuses.", ColumnMenu());
            t.Node("missBC", head + "Para trançar a coroa, faltam os ramos de Esparta e dos deuses.", ColumnMenu());
            t.Node("missA", head + "Para trançar a coroa, falta o ramo de Atenas.", ColumnMenu());
            t.Node("missB", head + "Para trançar a coroa, falta o ramo de Esparta.", ColumnMenu());
            t.Node("missC", head + "Para trançar a coroa, falta o ramo dos deuses.", ColumnMenu());
            t.Node("early", "Você tem os três ramos, mas a coroa só se refaz na plataforma do templo em ruínas, lá no alto.", ColumnMenu());
            t.Node("ready", "Os três ramos estão com você. Trance a coroa e erga a coluna, tambor por tambor, como os gregos faziam.", ColumnMenu());
            t.Node("done", "A coluna está de pé, e a coroa, inteira. As nuvens desceram sobre a plataforma: Zeus espera.", Bye("Voltar."));
            t.Node("after", "A coluna de pé brilha ao sol. A coroa já está com Zeus.", Bye("Voltar."));
            t.Node("carry", "Você carrega outra coisa, mas a coluna pede os três ramos: nada além.", ColumnMenu());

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
