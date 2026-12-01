using System.Collections.Generic;

namespace Atlas.EditorTools.Brazil
{
    internal static partial class BrazilNarrative
    {
        /// <summary>
        /// Navin's diary: what the player learned at each node, in his voice, one or two sentences. A node with
        /// no entry here shows up in neither the diary nor "o que já aprendi?". It also fills
        /// <see cref="Atlas.Core.QuestNodeDefinition.unlockedContext"/> when that is empty, which is what the
        /// pause-menu chat is allowed to know.
        /// <para>
        /// Every fact here comes from a POI's <c>facts</c> in <see cref="BrazilContent.Pois"/>. Nothing else does.
        /// </para>
        /// </summary>
        private static readonly Dictionary<string, string> Journal = new Dictionary<string, string>
        {
            // ---------------------------------------------------------------- exploração
            ["explore.mata"] = "A Mata Atlântica cobria boa parte do litoral do Brasil em 1500 e é uma das florestas " +
                               "com mais variedade de plantas e animais do planeta. Hoje resta cerca de 12% dela.",
            ["explore.povos"] = "Em 1500, boa parte do litoral era ocupada por povos de línguas tupi-guarani, como os " +
                                "tupinambás. Muito do que se sabe vem de relatos europeus e da arqueologia.",
            ["explore.aldeia"] = "A aldeia é um punhado de malocas em volta de uma praça, às vezes cercada por uma " +
                                 "paliçada. A praça é o lugar das reuniões e das cerimônias.",
            ["explore.pintura"] = "O vermelho da pintura vem das sementes do urucum e o preto, do fruto do jenipapo. " +
                                  "Os desenhos e seus significados variam de povo para povo.",
            ["explore.lingua"] = "Abacaxi, mandioca, capivara, jacaré, tatu, arara e tucano são palavras que o " +
                                 "português do Brasil pegou do tupi.",
            ["explore.roca"] = "Para abrir a roça, derrubava-se um pedaço de mata e queimava-se a vegetação; o que " +
                               "não queimava era amontoado e queimado de novo, a coivara. Depois vinha o plantio.",
            ["explore.rio"] = "As canoas, de casca de árvore ou de tronco escavado, eram o caminho para pescar e " +
                              "viajar pelos rios e pelo mar.",
            ["explore.rede"] = "A rede de dormir foi criada pelos povos indígenas das Américas. Os portugueses a " +
                               "descreveram já em 1500, na carta de Pero Vaz de Caminha.",
            ["explore.pau_brasil"] = "O pau-brasil é nativo da Mata Atlântica; os tupis o chamavam de ibirapitanga, " +
                                     "algo como \"árvore vermelha\". Do tronco se tirava uma tinta muito valorizada na Europa.",
            ["explore.cachoeira"] = "Na Mata Atlântica, muitos rios descem das serras perto do litoral. A floresta " +
                                    "protege as nascentes e as margens.",
            ["explore.cratera"] = "A cratera é funda, de paredes de cristal, e ali é sempre noite: o trovão ressoa " +
                                  "mesmo com o céu limpo. É o lugar que a aldeia chama de Tupã.",

            // ---------------------------------------------------------------- caminho principal
            ["aldeia.news"] = "A aldeia contou: o céu ronca a sudeste sem uma nuvem e não para. Desde que começou, o " +
                              "cauim azedou nas igaçabas, a fogueira da praça não pega e o remanso da lagoa parou.",
            ["paje.ritual"] = "O pajé disse o que o ritual pede: o que a terra dá, o que a água traz e o que o fogo " +
                              "acaba. Três caminhos, em qualquer ordem.",
            ["line_a.contact"] = "O cauim azedou nas igaçabas da praça e a roça não rende. A agricultora precisa de " +
                                 "massa de mandioca nova.",
            ["line_a.farinha"] = "A mandioca-brava tem veneno e não se come crua: a raiz é ralada, a massa é espremida " +
                                 "no tipiti para sair o caldo e depois torrada no forno até virar farinha.",
            ["line_a.complete"] = "A farinha virou cauim novo, e a igaçaba é nossa: o que a terra dá.",
            ["line_b.contact"] = "O remanso da lagoa parou e o peixe sumiu. Água de ritual não se tira de água parada: " +
                                 "tem que vir da nascente, serra acima.",
            ["line_b.pesca"] = "O peixe não sumiu todo: desceu para o fundo, onde a água ainda se move. Puxei um " +
                               "na linha, e deu trabalho — é um remanso morrendo, não um rio.",
            ["line_b.nascente"] = "A cabaça está cheia da água que desce da serra, onde a floresta protege a nascente: " +
                                  "o que a água traz.",
            ["line_b.complete"] = "O pescador decidiu o que fazer com o remanso parado, e me deu um arco e flechas: é " +
                                  "assim que se pesca em pé na canoa, e é o que eu tenho para me defender.",
            ["line_c.contact"] = "A fogueira da praça não pega e a peça da artesã não queima. Sem fogo, barro não " +
                                 "vira pote.",
            ["line_c.barro"] = "O barro bom é o da beira do rio. A artesã faz com ele as panelas do fogo e as grandes " +
                               "igaçabas que guardam o cauim.",
            ["line_c.pintura"] = "Pintei a peça de vermelho e de preto sobre o fundo claro. Os arqueólogos chamam de " +
                                 "tradição tupiguarani uma cerâmica assim, achada em muitas regiões do Brasil.",
            ["line_c.complete"] = "As sementes entraram na cabaça e o maracá está pronto: o que o fogo acaba. O pajé " +
                                  "já decidiu quem vai cantar diante da cratera.",
            ["battle"] ="O trovão se afastou serra acima, e a noite da cratera abriu no primeiro amanhecer.",
            ["ending"] = "Tupã é um nome ligado ao trovão nas línguas tupi e guarani, e o que estava ali só o havia " +
                         "emprestado. E os povos indígenas não ficaram no passado: no Censo de 2022, cerca de 1,7 " +
                         "milhão de pessoas se declararam indígenas no Brasil.",

            // ---------------------------------------------------------------- side quests
            ["side.escambo.contact"] = "Chegou gente de fora no bosque de pau-brasil, e eles querem toras da madeira " +
                                       "vermelha.",
            ["side.escambo.conta"] = "A conta do escambo: tantas toras de um lado, tantos machados e facas do outro. " +
                                     "Foi assim que a extração começou, logo depois de 1500.",
            ["side.escambo.complete"] = "A troca ficou decidida. Por causa da exploração, o pau-brasil ficou raro; " +
                                        "desde 1978 ele é a árvore nacional do Brasil.",
            ["side.nomes.ask"] = "O ancião quer ouvir se eu aprendi os nomes das coisas da mata.",
            ["side.nomes.done"] = "Acertei os nomes. Na época colonial, uma língua geral baseada no tupi era falada " +
                                  "por muita gente no Brasil, inclusive pelos colonos.",
            ["side.ervas.ask"] = "O pajé pediu as folhas que só nascem na pedra alta, acima da copa das árvores.",
            ["side.ervas.found"] = "Colhi as folhas no alto da pedra. De lá se vê a floresta inteira.",
            ["side.ervas.done"] = "O pajé cuida da saúde das pessoas com plantas e com cantos, e conhece as da mata: " +
                                  "as que curam e as que fazem mal.",

            // ---------------------------------------------------------------- lore
            ["lore.maloca"] = "As malocas eram compridas e cobertas de folhas de palmeira. Em cada uma moravam muitas " +
                              "famílias juntas, que dormiam em redes.",
            ["lore.palicada"] = "Algumas aldeias eram cercadas por paliçadas, cercas de troncos fincados no chão.",
            ["lore.morubixaba"] = "Morubixaba é o chefe. Para ser ouvido nas reuniões, precisava ser respeitado por " +
                                  "todos e saber falar bem.",
            ["lore.cauim"] = "O cauim é uma bebida fermentada, muitas vezes feita de mandioca, guardada nas grandes " +
                             "igaçabas de barro e bebida nas festas.",
            ["lore.urucum"] = "A tinta vermelha da pintura corporal vem das sementes do urucum.",
            ["lore.jenipapo"] = "A tinta preta vem do fruto do jenipapo, e dura vários dias na pele.",
            ["lore.ceramica"] = "A tradição tupiguarani é um tipo de cerâmica, muitas vezes pintada de vermelho e " +
                                "preto sobre fundo branco, encontrada em muitas regiões do Brasil.",
            ["lore.maraca"] = "O maracá é uma cabaça com sementes dentro, presa num cabo e enfeitada com penas. O " +
                              "pajé o balança nos cantos e nas cerimônias.",
            ["lore.coivara"] = "Coivara é o que não queimou na primeira queima: amontoa-se e queima-se de novo, antes " +
                               "de plantar. Em geral os homens derrubavam a mata e as mulheres cuidavam do plantio, " +
                               "da colheita e do preparo da mandioca.",
            ["lore.mandioca_brava"] = "A mandioca-brava tem um veneno, o ácido cianídrico, e não pode ser comida crua.",
            ["lore.tipiti"] = "O tipiti é um cesto comprido de palha trançada: cheio de massa de mandioca, pendurado " +
                              "e puxado pela ponta de baixo, fica fino e espreme o caldo venenoso para fora.",
            ["lore.canoa"] = "Algumas canoas eram feitas de uma grande casca de árvore; outras, de um tronco inteiro " +
                             "escavado.",
            ["lore.moquem"] = "O moquém é uma grelha de varas sobre o fogo: o peixe e a carne assam devagar e duram " +
                              "mais. Dessa palavra vem o verbo moquear, que existe no português.",
            ["lore.rede"] = "O nome rede foi dado pelos portugueses, pela semelhança com as redes de pescar. Em tupi, " +
                            "ela se chamava iní, e era feita de algodão ou de fibras de palmeiras, como o tucum e o buriti.",
            ["lore.nascente"] = "Muitos rios que abastecem cidades brasileiras nascem na Mata Atlântica, e a floresta " +
                                "ajuda a proteger as nascentes e as margens.",
            ["lore.tupi"] = "Abacaxi vem de palavras tupi que querem dizer algo como \"fruta cheirosa\".",
            ["lore.nheengatu"] = "O nheengatu, que vem do tupi antigo, ainda é falado hoje na região do rio Negro, no " +
                                 "Amazonas.",
            ["lore.pau_brasil"] = "A explicação mais aceita é que o nome Brasil vem do pau-brasil. A palavra já era " +
                                  "usada antes na Europa para madeiras que davam tinta vermelha.",
            ["lore.escambo"] = "Os portugueses davam ferramentas e outros objetos aos indígenas, que cortavam e " +
                               "carregavam os troncos. Essa troca se chama escambo.",
            ["lore.tupa_nome"] = "Numa carta de 1549, o padre Manuel da Nóbrega escreveu que os tupinambás chamavam os " +
                                 "trovões de Tupã. Depois, jesuítas como Anchieta passaram a usar o nome para o Deus " +
                                 "cristão ao ensinar em tupi, e por isso os historiadores discutem o que o nome queria " +
                                 "dizer antes. Em muitas tradições guarani, o criador é Nhanderu.",
            ["lore.censo"] = "O Censo de 2010 contou 305 povos indígenas no Brasil, falando 274 línguas, e grande " +
                             "parte da população brasileira vive hoje na região da Mata Atlântica.",

            // ---------------------------------------------------------------- decisões
            ["decision.a.velha"] = "Voltamos à roça velha e esperamos a capoeira. Deu mais caminhada e um cauim bom.",
            ["decision.a.nova"] = "Queimamos um trecho de mata nova. Foi rápido, e aquele pedaço de floresta não volta " +
                                  "no mesmo ano.",
            ["decision.b.poupa"] = "Deixamos o remanso em paz e subimos o rio para pescar longe: mais remo, menos " +
                                   "peixe, e a água volta a correr.",
            ["decision.b.pesca"] = "Armamos as cestarias no remanso parado e tiramos o peixe que ainda havia ali. " +
                                   "A aldeia comeu bem hoje.",
            ["decision.c.festa"] = "A aldeia inteira vai junto à cratera, com cauim e festa na praça.",
            ["decision.c.sozinho"] = "O pajé vai cantar sozinho diante da cratera, como sempre foi.",
            ["decision.escambo.troca"] = "A troca se fez: toras de ibirapitanga por machados e facas.",
            ["decision.escambo.recusa"] = "Recusamos a troca, e os marinheiros voltaram para o barco sem as toras."
        };

        /// <summary>
        /// What Navin says, word for word, when the node is reached (no Gemini). A blank line splits bubbles,
        /// about 200 characters each.
        /// </summary>
        private static readonly Dictionary<string, string> NavigatorLines = new Dictionary<string, string>
        {
            ["start"] = "Ei, acordou! Estamos no litoral do Brasil, na Mata Atlântica, por volta de 1500 — quando " +
                        "chegaram os primeiros europeus.\n\n" +
                        "A aldeia aqui perto é inspirada, de forma simplificada, nos povos de língua tupi da costa. " +
                        "Ela não é um povo específico, e eles não ficaram no passado: hoje são mais de trezentos " +
                        "povos no Brasil.\n\n" +
                        "E escuta: trovão, com o céu limpo. Vem do sudeste e não para. Eu não sei o que é isso " +
                        "ainda, e isso me incomoda.\n\n" +
                        "Tem uma aldeia logo ao norte, na direção em que você está olhando. Começa por lá: " +
                        "pergunta às pessoas o que está acontecendo.\n\n" +
                        "Anda com WASD, segura Shift para correr, E para falar e pegar as coisas. Esc abre o menu, " +
                        "e eu estou nele.",

            ["aldeia.news"] = "Agora a gente sabe o tamanho da coisa: não é chuva, é um trovão que ficou. E todos " +
                              "apontaram o mesmo lado, o sudeste.\n\n" +
                              "E todos apontaram a mesma pessoa também: o pajé, aqui na aldeia, diante da maloca " +
                              "do norte. Pergunta a ele o que aquilo quer.",

            ["paje.ritual"] = "Então é isso que aquele trovão quer. Três coisas: o que a terra dá, o que a água " +
                              "traz e o que o fogo acaba. Em qualquer ordem.\n\n" +
                              "A roça fica a leste, o rio e a lagoa a oeste, e o fogo é aqui mesmo, na praça. O que a " +
                              "gente está fazendo aparece no canto da tela; se perder o rumo, aperte V e eu desenho o " +
                              "caminho no chão.\n\n" +
                              "E uma coisa: ninguém tranca aquela cratera. A rampa desce até o fundo e você pode " +
                              "ir agora, se quiser. Só que descer de mãos vazias é descer para perder — cada uma " +
                              "dessas três coisas é uma lembrança que você leva para dentro da luta.",

            ["line_a.complete"] = "Cauim novo na igaçaba. Reparou que a mandioca-brava é venenosa crua? Ralar, " +
                                  "espremer no tipiti e torrar não é enfeite: é o que tira o veneno.",

            ["line_b.complete"] = "Cabaça cheia da água da serra. E você ganhou um arco — é com arco e flecha que se " +
                                  "pesca em pé na canoa, por aqui.",

            ["line_c.complete"] = "O maracá está pronto, pintado de urucum e de jenipapo. Dá para ouvir as sementes " +
                                  "lá dentro.",

            ["battle"] ="Acabou o trovão. Olha o céu da cratera: está amanhecendo aqui dentro, pela primeira vez.",

            ["ending"] = "Então era isso: um nome emprestado. Tupã é um nome ligado ao trovão em tupi e em guarani, " +
                         "e os historiadores ainda discutem o que ele queria dizer antes de os jesuítas o usarem " +
                         "para o Deus cristão.\n\n" +
                         "E olha, antes de a gente ir: essa gente não é história antiga. No Censo de 2022, cerca de " +
                         "1,7 milhão de pessoas se declararam indígenas no Brasil. O Censo de 2010 contou 305 povos " +
                         "e 274 línguas.\n\n" +
                         "O portal abriu no monte. Quando quiser."
        };
    }
}
