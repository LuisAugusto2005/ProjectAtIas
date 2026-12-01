using System.Collections.Generic;

namespace Atlas.EditorTools.Greece
{
    internal static partial class GreeceNarrative
    {
        /// <summary>
        /// Navin's diary: what the player has learned once the node is reached (QuestNodeDefinition.journalText).
        /// One or two sentences, nothing past the node. Facts only from GreeceContent.Pois, the narrative spec and
        /// Docs/GREECE_FACTCHECK.md; anything else would be TODO(facts).
        /// </summary>
        private static readonly Dictionary<string, string> Journal = new Dictionary<string, string>
        {
            { "start", "Grécia, século V a.C., recriada. A IA tomou a forma de Zeus, quebrou a coroa de oliveira dos Jogos em três ramos e lança raios nas estradas. Preciso dos três ramos." },
            { "hellas.news", "Falei com gente da estrada. Desde que Zeus suspendeu a trégua, os raios caem nos caminhos e ninguém viaja em paz." },
            { "explore.olive_grove", "O azeite servia de comida, de luz para as lamparinas e de cuidado com o corpo. Segundo o mito, Atena venceu Poseidon na disputa por Atenas oferecendo uma oliveira." },
            { "explore.athens", "Atenas era cercada de muralhas, reconstruídas no tempo de Temístocles depois das guerras contra os persas. As Longas Muralhas protegiam o caminho até o porto." },
            { "explore.sparta", "Esparta era um conjunto de vilarejos no vale do rio Eurotas, sem muralhas por muito tempo, e tinha dois reis ao mesmo tempo." },
            { "explore.acropolis", "O Partenon, dedicado a Atena, foi construído entre 447 e 432 a.C., em mármore. Os templos eram pintados de cores vivas; o branco é obra do tempo." },
            { "explore.theater", "No Teatro de Dioniso se apresentavam tragédias e comédias, em festivais como as Grandes Dionísias. Os atores eram homens e usavam máscaras." },
            { "explore.agora", "A ágora era a praça de comércio, reuniões e tribunais de Atenas. No ostracismo, os cidadãos escreviam em cacos, os óstracos, o nome de quem queriam afastar por dez anos." },
            { "explore.pnyx", "Na Pnyx se reunia a Assembleia dos cidadãos. Só votavam homens adultos filhos de pai e mãe atenienses; mulheres, estrangeiros e escravizados, não." },
            { "explore.piraeus", "O Pireu era o porto de Atenas. As trirremes eram navios de guerra a remo, com três fileiras de remadores de cada lado." },
            { "explore.agoge", "Na agogê, a educação espartana, os meninos treinavam a partir dos sete anos. As meninas também corriam e se exercitavam, algo raro em outras cidades." },
            { "explore.sparta_acropolis", "No alto da pequena acrópole de Esparta ficava o templo de Atena Calcieco, \"da Casa de Bronze\", com as paredes decoradas de placas de bronze." },
            { "explore.artemis_orthia", "No santuário de Ártemis Órtia, arqueólogos acharam milhares de pequenas oferendas, como figuras de chumbo e máscaras de terracota." },
            { "explore.mountain_road", "No alto da montanha a leste há um templo em ruínas, sob as nuvens de Zeus. Um templo grego era a casa do deus; os sacrifícios eram no altar, do lado de fora." },

            { "access_quest", "Errei a pergunta da herma. O Viajante, perto da fonte do cruzamento, sabe a resposta, mas perdeu o rumo com os raios." },
            { "access_quest.asked", "O Viajante pediu que eu o levasse aos oliveirais, ao norte, longe dos raios da estrada." },
            { "access_quest.found", "Levei o Viajante aos oliveirais. Ali ele me contou o mito da oliveira: Atena venceu Poseidon na disputa por Atenas." },
            { "herm_gate", "Respondi à pergunta da herma. Hermes, o deus dos viajantes, abençoou a minha estrada." },
            { "hub", "O cruzamento das estradas. Três caminhos para os três ramos, em qualquer ordem: o voto em Atenas, o treino em Esparta e os deuses no alto da Acrópole." },

            { "line_a.contact", "O Oleiro diz que hoje é dia de ostracismo, mas um raio derrubou a urna da ágora e a contagem parou." },
            { "line_a.counted", "Contei os óstracos: Dêmon e Fílon empataram com quatro votos cada. O caco do Oleiro decide." },
            { "line_a.complete", "O Oleiro me deu o Ramo de Atenas, o primeiro ramo da coroa." },

            { "line_b.contact", "A Jovem Espartana diz que os raios desmancham a falange: falta um escudo na fila." },
            { "line_b.armed", "Peguei lança e escudo no suporte do campo. O escudo redondo do hoplita se chamava aspis." },
            { "line_b.phalanx", "Entrei na falange: o escudo de cada um cobria também o vizinho da esquerda. Ninguém lutava sozinho." },
            { "line_b.race", "Na corrida até Pitane, o Lícon caiu, e eu decidi o que fazer." },
            { "line_b.complete", "A Jovem Espartana me deu o Ramo de Esparta, o segundo ramo da coroa, como prêmio da corrida." },

            { "line_c.contact", "A Sacerdotisa de Atena diz que os raios derrubaram os símbolos dos deuses do altar até a entrada da Acrópole." },
            { "line_c.symbols", "Devolvi cada símbolo ao seu deus: a oliveira e a coruja a Atena, o tridente a Poseidon, o raio a Zeus e o arco a Ártemis." },
            { "line_c.complete", "A Sacerdotisa me deu o Ramo dos deuses, o terceiro ramo da coroa. Atenas e Esparta rezavam para os mesmos deuses." },

            { "side.olives", "A Colhedora me deu azeitonas para a viagem." },
            { "side.mess", "O Veterano do refeitório comum me deu uma tigela de caldo negro, o prato famoso de Esparta." },
            { "side.theater", "O Ator do teatro me deu uma máscara do coro." },

            { "lore.herm", "As hermas eram pilares de pedra com a cabeça de Hermes, o deus dos viajantes e dos caminhos, postas nos cruzamentos e à beira das estradas." },
            { "lore.olive_myth", "No mito, Poseidon bateu o tridente na rocha da Acrópole e fez brotar água salgada; Atena fez nascer uma oliveira e venceu a disputa por Atenas." },
            { "lore.olympia", "Os Jogos Olímpicos eram em honra a Zeus, em Olímpia. Durante os Jogos valia uma trégua sagrada, e o vencedor ganhava uma coroa de oliveira selvagem." },
            { "lore.ostracism", "No ostracismo, cada cidadão escrevia num óstraco o nome de quem queria afastar. Quem tivesse mais votos passava dez anos longe de Atenas." },
            { "lore.pottery", "Atenas era famosa pela cerâmica pintada: nas figuras negras, figuras pretas sobre o barro; nas figuras vermelhas, o fundo preto e as figuras da cor do barro." },
            { "lore.citizens", "Em Atenas só votavam os cidadãos: homens adultos, filhos de pai e mãe atenienses. Mulheres, estrangeiros e escravizados ficavam de fora." },
            { "lore.agoge", "A agogê, a educação dos meninos espartanos, começava por volta dos sete anos: viviam em grupos e treinavam corrida, luta e resistência." },
            { "lore.girls", "As meninas espartanas também corriam e se exercitavam desde cedo, algo raro em outras cidades gregas." },
            { "lore.walls", "Por muito tempo, Esparta não teve muralhas: era um conjunto de vilarejos no vale do rio Eurotas." },
            { "lore.aspis", "O aspis ficava no braço esquerdo e cobria também o vizinho da esquerda. Por isso a falange tendia a escorregar para a direita: cada um buscava o escudo do outro." },
            { "lore.kings", "Esparta tinha dois reis ao mesmo tempo, de duas famílias." },
            { "lore.syssitia", "Os homens de Esparta comiam juntos nos refeitórios comuns, as sissítias, e cada um contribuía com a sua parte da comida." },
            { "lore.parthenon", "O Partenon era dedicado a Atena, protetora de Atenas, e foi construído entre 447 e 432 a.C. Os templos eram pintados de cores vivas." },
            { "lore.chalkioikos", "Atena também era honrada em Esparta, no templo de Atena Calcieco, \"da Casa de Bronze\". A mesma deusa, nas duas cidades." },
            { "lore.artemis", "Ártemis é a deusa caçadora, irmã de Apolo. Em Esparta, no santuário de Ártemis Órtia, acharam-se milhares de pequenas oferendas." },
            { "lore.trireme", "A trirreme era um navio de guerra a remo, com três fileiras de remadores de cada lado e um aríete de bronze na proa." },
            { "lore.salamis", "Em Salamina, em 480 a.C., as trirremes de Atenas e dos aliados venceram a frota persa. Depois disso, Atenas viveu do mar." },
            { "lore.theater", "O teatro grego tinha tragédias e comédias, apresentadas em festivais de Dioniso. Ésquilo, Sófocles e Eurípides escreviam tragédias; Aristófanes, comédias." },
            { "lore.oil", "O azeite servia de comida, de luz e de cuidado com o corpo. Nas Panateneias, os vencedores ganhavam ânforas cheias de azeite." },
            { "line_c.sailor", "O Marinheiro do Pireu contou o outro lado: Atena venceu o mito, mas foi o mar, e as trirremes, que fizeram Atenas forte." },

            { "decision.a.own", "Devolvi o caco ao Oleiro: o voto era dele, e ele votou no que acreditava, não no rancor." },
            { "decision.a.potter", "Escrevi no caco do Oleiro o nome do rival dele, como ele pediu." },
            { "decision.b.help", "Na corrida, voltei para levantar o Lícon e chegamos juntos." },
            { "decision.b.alone", "Na corrida, segui sozinho e cheguei primeiro. O Lícon chegou depois, mancando." },
            { "decision.c.both", "Contei à Sacerdotisa que também ouvi o Marinheiro: o mito da oliveira tem dois lados." },
            { "decision.c.athena", "Fiquei com o lado de Atena na disputa pela cidade." },

            { "stair_gate", "Mostrei um ramo ao marco de pedra e os raios se afastaram da escadaria. Um ramo basta para subir." },
            { "summit", "No alto da montanha fica a plataforma de um templo em ruínas, com tambores de coluna caídos por toda parte." },
            { "final_puzzle", "Trancei os três ramos na coroa e ergui a coluna dórica: sem base, tambores empilhados, capitel e arquitrave. Zeus me espera." },
            { "battle", "Venci o duelo: o que as duas cidades me ensinaram pesou mais que a ira de Zeus. Os raios pararam." },
            { "ending", "Entreguei a coroa a Zeus, e a trégua voltou. A trégua protegia os viajantes, mas não acabou com as guerras: Atenas e Esparta lutaram na Guerra do Peloponeso, de 431 a 404 a.C." }
        };

        /// <summary>Hints for the optional lore nodes (the decision nodes need none: the player causes them).</summary>
        private static readonly Dictionary<string, (string vague, string direct)> LoreHints =
            new Dictionary<string, (string, string)>
        {
            { "lore.herm", ("Alguém na estrada sabe o que é o pilar do cruzamento.", "Pergunte ao Viajante, perto da fonte do cruzamento, o que é uma herma.") },
            { "lore.olive_myth", ("O Viajante conhece um mito sobre as oliveiras.", "Leve o Viajante aos oliveirais e peça a ele a história da oliveira.") },
            { "lore.olympia", ("Os raios têm a ver com uma trégua quebrada.", "Pergunte ao Viajante, perto da fonte do cruzamento, por que os raios.") },
            { "lore.ostracism", ("Os cacos da ágora servem para votar.", "Pergunte ao Oleiro, na ágora, para que servem os cacos.") },
            { "lore.pottery", ("Os vasos do Oleiro têm dois jeitos de pintar.", "Pergunte ao Oleiro, na ágora, sobre os desenhos dos vasos.") },
            { "lore.citizens", ("Nem todo mundo votava em Atenas.", "Pergunte ao Oleiro, na ágora, quem pode votar.") },
            { "lore.agoge", ("Os meninos espartanos tinham uma educação própria.", "Pergunte à Jovem Espartana, no campo de treino, o que é a agogê.") },
            { "lore.girls", ("Em Esparta, as meninas também treinavam.", "Pergunte à Jovem Espartana, no campo de treino, se as meninas treinam.") },
            { "lore.walls", ("Falta algo em Esparta que Atenas tem de sobra.", "Pergunte à Jovem Espartana por que Esparta não tem muralhas.") },
            { "lore.aspis", ("O escudo do hoplita protegia mais de uma pessoa.", "Depois de pegar o escudo, pergunte à Jovem Espartana por que ele cobre o vizinho.") },
            { "lore.kings", ("Esparta tinha um jeito incomum de ter reis.", "Pergunte ao Veterano, no refeitório comum de Esparta, quem manda em Esparta.") },
            { "lore.syssitia", ("Os espartanos comiam juntos.", "Pergunte ao Veterano, no refeitório comum de Esparta, que lugar é aquele.") },
            { "lore.parthenon", ("A Sacerdotisa conhece o grande templo da Acrópole.", "Pergunte à Sacerdotisa, na Acrópole, para quem é o Partenon.") },
            { "lore.chalkioikos", ("Atena não era só de Atenas.", "Pergunte à Sacerdotisa, na Acrópole, se Esparta também honra Atena.") },
            { "lore.artemis", ("Há um santuário de Ártemis em Esparta.", "Pergunte à Sacerdotisa, na Acrópole, quem é Ártemis Órtia.") },
            { "lore.trireme", ("Os navios do porto têm um nome próprio.", "Pergunte ao Marinheiro, no porto do Pireu, o que é uma trirreme.") },
            { "lore.salamis", ("O Marinheiro acha que o mar fez Atenas forte.", "Pergunte ao Marinheiro, no porto do Pireu, se o mar fez Atenas forte.") },
            { "lore.theater", ("O Ator do teatro explica a arte dele.", "Pergunte ao Ator, no Teatro de Dioniso, como é o teatro grego.") },
            { "lore.oil", ("A Colhedora sabe para que serve tanta azeitona.", "Pergunte à Colhedora, nos oliveirais, para que tanta azeitona.") },
            { "line_c.sailor", ("No porto, alguém conta o lado de Poseidon.", "Depois de falar com a Sacerdotisa, vá ao porto do Pireu e conte ao Marinheiro a vitória de Atena.") }
        };
    }
}
