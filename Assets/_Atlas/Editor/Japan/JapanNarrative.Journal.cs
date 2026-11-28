using System.Collections.Generic;

namespace Atlas.EditorTools.Japan
{
    internal static partial class JapanNarrative
    {
        /// <summary>
        /// Navin's diary: what the player has learned once the node is reached (QuestNodeDefinition.journalText).
        /// One or two sentences, nothing past the node. Facts only from JapanContent.Pois, the narrative spec and
        /// Docs/JAPAN_FACTCHECK.md; anything else would be TODO(facts).
        /// </summary>
        private static readonly Dictionary<string, string> Journal = new Dictionary<string, string>
        {
            { "start", "Japão, começo do período Edo, por volta de 1600, recriado. A IA tomou a forma de Susanoo, e uma tempestade sem fim cobre a ilha ao sul. Preciso de três objetos do mito, como os que trouxeram o sol de volta a Amaterasu." },
            { "vale.news", "Falei com gente do vale. A tempestade da ilha ao sul não passa, e todo mundo sente isso." },
            { "explore.sakura", "As cerejeiras florescem poucos dias na primavera, e o hanami é o costume de se reunir sob elas. Suas flores, que caem rápido, simbolizam que a vida é passageira." },
            { "explore.castle_town", "Em volta dos castelos cresciam as cidades-castelo. Os samurais moravam perto do castelo, e mercadores e artesãos tinham suas ruas, de casas estreitas e compridas, as machiya." },
            { "explore.castle", "O castelo lembra o de Himeji, a Garça Branca, cuja torre ficou pronta em 1609. Depois de Sekigahara, em 1600, Tokugawa Ieyasu virou xogum em 1603 e começou o período Edo, de longa paz." },
            { "explore.forge", "Na forja, a katana nasce do tamahagane, aquecido, martelado e dobrado muitas vezes. A linha entre o fio duro e as costas flexíveis se chama hamon." },
            { "explore.shrine", "No santuário Inari, o torii marca a entrada do espaço sagrado, e as raposas são mensageiras de Inari, o kami do arroz. Antes de rezar, lavam-se as mãos e a boca no chōzuya." },
            { "explore.noh", "O Nô é um teatro com música, dança e máscaras, criado no século XIV por Kan'ami e Zeami. Faz parte da lista de Patrimônio Cultural Imaterial da UNESCO." },
            { "explore.fuji", "O Monte Fuji tem 3.776 metros e é um vulcão sagrado desde tempos antigos. Sua última erupção foi em 1707." },
            { "explore.temple", "O pagode vem das estupas da Índia, feitas para guardar relíquias de Buda. O budismo chegou ao Japão no século VI, vindo de Baekje, na Coreia." },
            { "explore.zen_garden", "O jardim seco, o karesansui, usa pedras e cascalho no lugar de montanhas e água. Servia à contemplação e à meditação no zen-budismo." },
            { "explore.tea_house", "Na casa de chá se serve matcha, batido com um batedor de bambu. Sen no Rikyū aperfeiçoou o estilo wabi-cha, que valoriza a simplicidade." },
            { "explore.bamboo", "O bambu cresce muito rápido e servia para cercas, cestos e o batedor do chá. No Conto do Cortador de Bambu, um velho acha a princesa Kaguya dentro de um bambu brilhante." },
            { "explore.rice", "Os arrozais são campos alagados. No Japão feudal, a riqueza era medida em koku de arroz." },
            { "explore.village", "As casas de fazenda, as minka, têm telhados grossos de palha, bem inclinados para a chuva e a neve escorrerem. O arroz colhido seca em varais de madeira, os hasa." },
            { "explore.harbor", "O mar sempre foi fonte de alimento, e peixe e arroz eram a base da comida de muita gente. As lanternas de pedra dos portos, as tōmyōdai, serviam de farol." },
            { "explore.sea_torii", "Um grande torii dentro do mar lembra o de Itsukushima, um santuário dedicado a deusas do mar nascidas da espada de Susanoo." },
            { "explore.storm_island", "A ilha de Susanoo, kami das tempestades e do mar, irmão de Amaterasu. As histórias dele estão no Kojiki (712) e no Nihon Shoki (720)." },

            { "access_quest", "Errei a pergunta do Jizō. O Viajante, entre as cerejeiras, sabe a resposta, mas perdeu a bagagem." },
            { "access_quest.found", "Devolvi a trouxa ao Viajante. Ele me contou o que é o hanami: reunir-se sob as cerejeiras floridas para apreciar as flores." },
            { "jizo_gate", "Respondi à pergunta do Jizō e ele me abençoou. Jizō é muito querido no Japão e protege as crianças e os viajantes." },
            { "hub", "O cruzamento das estradas. Há três caminhos para os três objetos, em qualquer ordem: o aço ao norte, a fé a nordeste e o mar a sudeste." },

            { "line_a.contact", "O Ferreiro diz que a forja está fria: falta carvão. Há uma pilha de carvão de pinho a uns 20 metros dali." },
            { "line_a.charcoal", "Levei carvão de pinho ao Ferreiro e ele acendeu a forja." },
            { "line_a.forged", "Forjei a lâmina: aqueci o tamahagane, martelei e dobrei, dei forma, cobri de argila, grossa nas costas e fina no fio, e temperei na água. A linha clara do fio é o hamon." },
            { "line_a.complete", "O Ferreiro me deu o espelho de bronze, o primeiro objeto do mito, e uma katana." },

            { "line_b.contact", "O Pescador diz que a lanterna do cais apagou e há barcos perdidos no mar. Falta óleo: há um jarro junto às casas dos pescadores." },
            { "line_b.lit", "Protegi a chama da lanterna do cais do vento até a luz crescer, e os barcos a viram. Apareceu alguém na praia." },
            { "line_b.complete", "O Pescador me deu a joia magatama, o segundo objeto do mito, que subiu na rede." },

            { "line_c.contact", "A Miko diz que os kami não respondem a quem não se purificou. Antes de tudo, o chōzuya." },
            { "line_c.purified", "Lavei as mãos e enxaguei a boca no chōzuya, na ordem certa, sem encostar a boca na concha. Agora os kami podem ouvir." },
            { "line_c.complete", "A Miko me deu o ramo de sakaki, o terceiro objeto do mito. Ramos de sakaki com tiras de papel são oferecidos aos kami." },

            { "side.tea", "O Mestre do Chá me ofereceu uma tigela de matcha." },
            { "side.farmer", "A Agricultora me deu um bolinho de arroz, um onigiri." },

            { "lore.hanami", "Hanami quer dizer \"ver as flores\": o costume de se reunir sob as cerejeiras floridas. Começou como passatempo da corte e, no período Edo, se espalhou entre o povo." },
            { "lore.daimyo", "O daimyō governa um domínio e deve lealdade ao xogum. O tamanho do domínio se conta em koku de arroz, e dez mil koku é o mínimo para ser daimyō." },
            { "lore.daisho", "O daishō é o par de espadas do samurai: a katana, longa, e a wakizashi, curta." },
            { "lore.tamahagane", "O tamahagane é o aço feito de areia de ferro num forno de barro, o tatara. O ferreiro o aquece, martela e dobra muitas vezes para tirar as impurezas." },
            { "lore.hamon", "Antes de temperar, a lâmina é coberta de argila, mais grossa nas costas e fina no fio. O fio fica duro, as costas flexíveis, e a linha entre os dois é o hamon." },
            { "lore.kusanagi", "Segundo o Kojiki, a lâmina de Susanoo se lascou na cauda da serpente de oito cabeças e, lá dentro, havia uma espada: a Kusanagi. Ela é um dos três tesouros sagrados do imperador." },
            { "lore.inari", "Inari é o kami do arroz e da prosperidade. Cada torii vermelho foi doado por uma pessoa ou empresa; em Fushimi Inari, em Quioto, são milhares." },
            { "lore.cave", "Por causa das bagunças de Susanoo, Amaterasu se escondeu numa caverna e o mundo escureceu. Os deuses penduraram joias e um grande espelho num ramo de sakaki, Uzume dançou, os deuses riram, e Tajikarao puxou a deusa para fora." },
            { "lore.orochi", "Em Izumo, Susanoo enfrentou Yamata no Orochi: pôs uma tina de saquê forte em cada um dos oito portões de uma cerca. A serpente bebeu, adormeceu e foi vencida." },
            { "lore.noh", "O Nô usa máscaras de madeira, cerca de 250 tipos, e quase não tem cenário. O Ator lembra que o mito da caverna tem uma festa com dança, e que o Nô também é dança." },
            { "lore.buddhism", "O budismo chegou ao Japão no século VI, vindo do reino de Baekje. No Japão, xintoísmo e budismo convivem: muita gente visita santuários e templos." },
            { "lore.bell", "O grande sino do templo soa 108 vezes na última noite do ano, o joya no kane." },
            { "lore.zen", "No karesansui, o cascalho é rastelado em linhas que lembram ondas. O jardim de Ryōan-ji, em Quioto, tem 15 pedras, e de qualquer ponto da varanda aparecem no máximo 14." },
            { "lore.matcha", "Matcha é chá verde em pó, batido com um batedor de bambu, o chasen. É o centro da cerimônia do chá, o chanoyu." },
            { "lore.nijiriguchi", "A porta da casa de chá, a nijiriguchi, tem uns 60 a 70 cm de lado. Todos precisam se abaixar para entrar, até os samurais." },
            { "lore.koku", "Um koku tem cerca de 180 litros de arroz, mais ou menos o que uma pessoa comia em um ano. Os impostos eram cobrados sobre essa produção." },
            { "lore.rice", "O arroz é plantado em campos alagados. Inari, o kami do arroz, é honrado em pequenos santuários nas vilas." },
            { "lore.itsukushima", "No santuário de Itsukushima, na ilha de Miyajima, um grande torii fica dentro do mar. Segundo o Kojiki, as deusas dele nasceram da espada de Susanoo, mastigada por Amaterasu." },
            { "lore.dejima", "No período Edo o comércio com estrangeiros era muito limitado: os holandeses só podiam negociar na pequena ilha artificial de Dejima, em Nagasaki." },
            { "line_b.castaway", "Um náufrago estrangeiro chegou à vila. Desde que o cristianismo foi proibido, em 1614, as autoridades desconfiam de qualquer estrangeiro, e uma vila que esconde um está em risco." },
            { "line_c.monk", "O Monge falou das duas fés: no Japão, xintoísmo e budismo convivem. Santuários com templos dentro, os jingū-ji, eram comuns até a separação ordenada em 1868." },

            { "decision.a.calm", "Deixei a lâmina seguir para o polidor, sem pressa, em vez de entregá-la ao samurai." },
            { "decision.a.haste", "Entreguei a lâmina ao samurai na hora, sem esperar o polidor." },
            { "decision.b.shelter", "Abriguei o náufrago, dei-lhe comida e o levei eu mesmo ao magistrado." },
            { "decision.b.hand", "Entreguei o náufrago logo às autoridades, como manda a prudência." },
            { "decision.c.both", "Contei à Miko que também ouvi o Monge. Um caminho só talvez não conte tudo." },
            { "decision.c.miko", "Fiquei com o caminho da Miko, o dos kami." },

            { "sea_torii_gate", "Mostrei um dos objetos ao Torii do Mar e a ponte para a ilha se abriu. Um objeto basta para atravessar." },
            { "summit", "No topo da ilha de Susanoo há um palco de pedra, cercado por oito portões com tinas de saquê, e uma rocha sagrada no meio." },
            { "final_puzzle", "Fincei o ramo de sakaki diante da rocha, pendurei a joia nos galhos de cima e o grande espelho nos do meio, como os deuses fizeram diante da caverna. Susanoo me espera." },
            { "battle", "Venci o duelo: o que o vale me ensinou pesou mais que a fúria da tempestade. A tempestade parou." },
            { "ending", "Susanoo me ofereceu a espada Kusanagi, e o sol voltou. Espelho, joia e espada são os três tesouros sagrados do imperador, e o portal no palco está aberto." }
        };

        /// <summary>Hints for the optional lore nodes (the decision nodes need none: the player causes them).</summary>
        private static readonly Dictionary<string, (string vague, string direct)> LoreHints =
            new Dictionary<string, (string, string)>
        {
            { "lore.hanami", ("O Viajante, entre as cerejeiras, sabe por que as pessoas olham as flores.", "Pergunte ao Viajante, perto do cruzamento, o que é o hanami.") },
            { "lore.daimyo", ("O samurai do castelo serve a um senhor.", "Pergunte ao Samurai, no castelo, o que é um daimyō.") },
            { "lore.daisho", ("O samurai carrega mais de uma espada.", "Pergunte ao Samurai, no castelo, sobre as duas espadas dele.") },
            { "lore.tamahagane", ("O Ferreiro sabe de onde vem o aço.", "Pergunte ao Ferreiro, na forja, como se faz uma katana.") },
            { "lore.hamon", ("A lâmina pronta tem uma linha que o Ferreiro sabe explicar.", "Pergunte ao Ferreiro, na forja, que linha é aquela na lâmina.") },
            { "lore.kusanagi", ("Existe uma espada lendária ligada a Susanoo.", "Pergunte ao Ferreiro, na forja, se existe alguma espada lendária.") },
            { "lore.inari", ("A Miko conhece o kami do santuário.", "Pergunte à Miko, no santuário, quem é Inari.") },
            { "lore.cave", ("A Miko conhece uma história de kami que explica a tempestade.", "Pergunte à Miko, no santuário, se conhece histórias dos kami.") },
            { "lore.orochi", ("Susanoo também é herói de uma luta famosa.", "Pergunte à Miko, no santuário, o que aconteceu com Susanoo depois da caverna.") },
            { "lore.noh", ("O Ator de Nô pode explicar o teatro dele.", "Pergunte ao Ator de Nô, no palco do santuário, o que é o Nô.") },
            { "lore.buddhism", ("O Monge sabe de onde veio o templo.", "Pergunte ao Monge, no templo, como o budismo chegou ao Japão.") },
            { "lore.bell", ("O grande sino do templo toca numa noite especial.", "Pergunte ao Monge, no templo, sobre o sino enorme.") },
            { "lore.zen", ("O jardim do templo tem pedras e nenhuma gota d'água.", "Pergunte ao Monge, no templo, sobre o jardim de pedras.") },
            { "lore.matcha", ("O Mestre do Chá prepara algo verde e espumoso.", "Pergunte ao Mestre do Chá, na casa de chá, o que é matcha.") },
            { "lore.nijiriguchi", ("A porta da casa de chá é estranhamente pequena.", "Pergunte ao Mestre do Chá, na casa de chá, por que a porta é tão pequena.") },
            { "lore.koku", ("No campo, a riqueza se conta de um jeito próprio.", "Pergunte à Agricultora, nos arrozais, para que tanto arroz.") },
            { "lore.rice", ("A Agricultora sabe por que o campo fica alagado.", "Pergunte à Agricultora, nos arrozais, por que o campo fica alagado.") },
            { "lore.itsukushima", ("Há um torii dentro do mar em outro lugar do Japão.", "Pergunte ao Pescador, no cais, por que há um torii dentro do mar.") },
            { "lore.dejima", ("Os estrangeiros só negociavam em um lugar.", "Pergunte ao Pescador, no cais, sobre os estrangeiros e o comércio.") },
            { "line_b.castaway", ("O estrangeiro da praia tem uma história.", "Fale com o Náufrago, na praia da vila de pescadores, depois de acender a lanterna.") },
            { "line_c.monk", ("O Monge tem uma resposta sobre as duas fés.", "Fale com o Monge, no templo budista, a noroeste, depois de falar com a Miko.") }
        };
    }
}
