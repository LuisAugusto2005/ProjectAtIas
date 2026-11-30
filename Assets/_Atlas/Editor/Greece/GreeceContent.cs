
namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// POI facts and the base context of the Ancient Greece level (PT-BR). Nodes, items and dialogue live in
    /// GreeceNarrative.*.cs. Facts are conservative, widely documented points;
    /// the team should still review them (see Docs/PROGRESS.md, "Greece").
    /// </summary>
    internal static class GreeceContent
    {
        internal sealed class Poi
        {
            public string id, displayName, facts, fallback;
        }

        public static readonly Poi[] Pois =
        {
            new Poi
            {
                id = "greece_olive_grove", displayName = "Oliveirais",
                facts = "A oliveira era muito importante na Grécia Antiga: o azeite era usado na comida, nas lamparinas e para cuidar do corpo.\n" +
                        "Segundo o mito, Atena e Poseidon disputaram a proteção de Atenas. Atena ofereceu uma oliveira e venceu.\n" +
                        "Nas Panateneias, grande festival de Atenas, os vencedores das competições ganhavam ânforas cheias de azeite.",
                fallback = "Oliveiras por todo lado! Para os gregos, o azeite servia de comida, de luz para as lamparinas e até de cuidado com o corpo."
            },
            new Poi
            {
                id = "athens_walls", displayName = "Muralhas de Atenas",
                facts = "Atenas era cercada por muralhas.\n" +
                        "Depois das guerras contra os persas, os atenienses reconstruíram as muralhas da cidade, no tempo do político Temístocles.\n" +
                        "As Longas Muralhas ligavam Atenas ao seu porto, o Pireu, protegendo o caminho até o mar.",
                fallback = "Estas são as muralhas de Atenas. Repare nas Longas Muralhas a sudoeste: elas protegiam o caminho até o porto."
            },
            new Poi
            {
                id = "athens_acropolis", displayName = "Acrópole e Partenon",
                facts = "A Acrópole é uma colina rochosa no centro de Atenas, onde ficavam os templos mais importantes da cidade.\n" +
                        "O Partenon foi construído entre 447 e 432 a.C. e era dedicado à deusa Atena, protetora da cidade.\n" +
                        "Os arquitetos do Partenon foram Ictino e Calícrates, e o escultor Fídias cuidou das esculturas.\n" +
                        "O Partenon foi feito de mármore do monte Pentélico, perto de Atenas.\n" +
                        "Os templos e as estátuas gregas eram pintados com cores vivas; o branco que vemos hoje é resultado do tempo.",
                fallback = "Chegamos à Acrópole! O Partenon, dedicado a Atena, foi construído há quase 2.500 anos, todo em mármore."
            },
            new Poi
            {
                id = "athens_theater", displayName = "Teatro de Dioniso",
                facts = "O Teatro de Dioniso fica na encosta sul da Acrópole e era dedicado ao deus Dioniso.\n" +
                        "Nele eram apresentadas tragédias e comédias durante festivais em honra a Dioniso, como as Grandes Dionísias.\n" +
                        "Autores como Ésquilo, Sófocles, Eurípides e Aristófanes tiveram peças apresentadas em Atenas.\n" +
                        "Os atores eram homens e usavam máscaras.\n" +
                        "A plateia se sentava em degraus construídos na encosta da colina.",
                fallback = "Este é o teatro! Aqui os atenienses assistiam a tragédias e comédias, e os atores usavam máscaras."
            },
            new Poi
            {
                id = "athens_agora", displayName = "Ágora de Atenas",
                facts = "A ágora era a praça central de Atenas: lugar de comércio, de reuniões, de tribunais e de conversa.\n" +
                        "Em volta dela ficavam as stoas, longas galerias cobertas com colunas, onde as pessoas se protegiam do sol e conversavam.\n" +
                        "O filósofo Sócrates costumava conversar com as pessoas na ágora.\n" +
                        "No ostracismo, os cidadãos escreviam em cacos de cerâmica, os óstracos, o nome de quem queriam afastar da cidade por dez anos.\n" +
                        "Atenas era famosa pela cerâmica pintada, com figuras negras ou figuras vermelhas.",
                fallback = "Bem-vindo à ágora, o coração de Atenas! Aqui se comprava, se discutia política e se conversava sobre tudo."
            },
            new Poi
            {
                id = "athens_pnyx", displayName = "Pnyx",
                facts = "A Pnyx é uma colina de Atenas onde se reunia a Assembleia dos cidadãos, a Eclésia.\n" +
                        "Na democracia ateniense, os cidadãos votavam diretamente as leis e as decisões da cidade.\n" +
                        "Só eram cidadãos os homens adultos filhos de pai e mãe atenienses; mulheres, estrangeiros e escravizados não votavam.\n" +
                        "Os oradores falavam de uma plataforma de pedra chamada bema.",
                fallback = "Esta é a Pnyx. Aqui os cidadãos de Atenas se reuniam para votar as decisões da cidade."
            },
            new Poi
            {
                id = "athens_piraeus", displayName = "Porto do Pireu",
                facts = "O Pireu era o porto de Atenas.\n" +
                        "Atenas tinha uma grande frota de trirremes, navios de guerra movidos a remo, com três fileiras de remadores de cada lado.\n" +
                        "O comércio pelo mar trazia para Atenas trigo e muitos outros produtos.",
                fallback = "Este é o Pireu, o porto de Atenas. Veja as trirremes: navios com três fileiras de remadores de cada lado!"
            },
            new Poi
            {
                id = "sparta_villages", displayName = "Esparta",
                facts = "Esparta ficava no vale do rio Eurotas, na região da Lacônia, no sul da Grécia.\n" +
                        "A cidade era formada por um conjunto de vilarejos, e não por uma cidade compacta.\n" +
                        "Por muito tempo, Esparta não teve muralhas.\n" +
                        "Esparta tinha dois reis ao mesmo tempo.\n" +
                        "O historiador Tucídides escreveu que, se Esparta fosse abandonada, quem visse suas ruínas no futuro não imaginaria o poder que ela teve.",
                fallback = "Chegamos a Esparta! Repare: não há muralhas. A cidade era um conjunto de vilarejos no vale do rio Eurotas."
            },
            new Poi
            {
                id = "sparta_agoge", displayName = "Campo de Treino",
                facts = "A agogê era a educação dos meninos espartanos, que começava por volta dos sete anos.\n" +
                        "Os meninos treinavam corrida, luta e resistência, e viviam em grupos.\n" +
                        "As meninas espartanas também praticavam corrida e exercícios físicos, algo raro em outras cidades gregas.\n" +
                        "Os homens espartanos comiam juntos em refeitórios comuns, as sissítias.",
                fallback = "Este é o campo de treino. Em Esparta, meninos e meninas praticavam corrida e exercícios desde cedo."
            },
            new Poi
            {
                id = "sparta_acropolis", displayName = "Acrópole de Esparta",
                facts = "A acrópole de Esparta era uma colina baixa, bem diferente da Acrópole de Atenas.\n" +
                        "No alto ficava o templo de Atena Calcieco, que quer dizer \"da Casa de Bronze\", porque suas paredes eram decoradas com placas de bronze.",
                fallback = "Esta é a acrópole de Esparta, uma colina baixa com o templo de Atena da Casa de Bronze."
            },
            new Poi
            {
                id = "sparta_artemis_orthia", displayName = "Santuário de Ártemis Órtia",
                facts = "O santuário de Ártemis Órtia ficava perto do rio Eurotas, em Esparta.\n" +
                        "Arqueólogos encontraram ali milhares de pequenas oferendas, como figuras de chumbo e máscaras de terracota.\n" +
                        "Era um lugar importante de rituais ligados à educação dos jovens espartanos.",
                fallback = "Este é o santuário de Ártemis Órtia. Arqueólogos acharam aqui milhares de pequenas oferendas."
            },
            new Poi
            {
                id = "greece_crossroads", displayName = "Cruzamento",
                facts = "Os gregos punham hermas nos cruzamentos e à beira das estradas: pilares de pedra com a cabeça de Hermes.\n" +
                        "Hermes era o deus dos viajantes, dos caminhos e dos mensageiros.\n" +
                        "Os Jogos Olímpicos eram feitos em honra a Zeus, em Olímpia. Durante os Jogos valia uma trégua sagrada, a ekecheiria, para atletas e público viajarem em segurança.\n" +
                        "O vencedor dos Jogos ganhava uma coroa de oliveira selvagem, o kotinos.",
                fallback = "Este é o cruzamento: Atenas ao norte, Esparta ao sul, o porto a oeste e a montanha a leste. A herma, com a cabeça de Hermes, protegia quem estava na estrada."
            },
            new Poi
            {
                id = "greece_olive_path", displayName = "Caminho dos Oliveirais",
                facts = "Uma oliveira leva anos para começar a dar azeitonas, e pode viver por séculos.\n" +
                        "Segundo o mito, Atena e Poseidon disputaram a proteção de Atenas. Atena ofereceu uma oliveira e venceu.",
                fallback = "Chegamos aos oliveirais. Uma oliveira leva anos para dar fruto, por isso cortar a de alguém era uma ofensa séria."
            },
            new Poi
            {
                id = "greece_mountain_road", displayName = "Estrada da Montanha",
                facts = "Um templo grego era a casa do deus: a estátua dele ficava na sala interna, a cela.\n" +
                        "Os sacrifícios e as orações aconteciam no altar, do lado de fora do templo.",
                fallback = "Lá no alto da montanha há um templo em ruínas, e as nuvens de tempestade de Zeus estão bem em cima dele."
            },
            new Poi
            {
                id = "greece_temple_ruins", displayName = "Templo em Ruínas",
                facts = "As colunas dóricas não têm base: ficam direto sobre o piso do templo, o estilóbato.\n" +
                        "Muitas colunas eram feitas de tambores de pedra empilhados, presos uns aos outros por pinos no centro.\n" +
                        "O capitel dórico é simples: uma almofada arredondada e uma placa quadrada por cima. Sobre os capitéis se apoia a arquitrave.\n" +
                        "Em Olímpia, onde aconteciam os Jogos, ficava uma enorme estátua de Zeus feita pelo escultor Fídias, o mesmo que cuidou das esculturas do Partenon.",
                fallback = "O templo em ruínas! As colunas caídas eram dóricas, como as do Partenon: sem base, feitas de tambores de pedra empilhados."
            },
        };

        public const string BaseContext =
            "Cenário: Grécia Antiga, no período clássico (por volta do século V a.C., data aproximada). " +
            "O mapa junta, de forma simplificada, duas cidades que na realidade ficavam a cerca de 150 km uma da outra em linha reta: Atenas, ao norte, e Esparta, ao sul. " +
            "Atenas e Esparta eram rivais e viviam de jeitos muito diferentes, mas dividiam a língua, os deuses e os Jogos Olímpicos, feitos em honra a Zeus em Olímpia. " +
            "Durante os Jogos valia uma trégua sagrada, a ekecheiria, para atletas e público viajarem em segurança, e o vencedor ganhava uma coroa de oliveira selvagem, o kotinos.\n" +
            "Situação: a IA que recria a região assumiu a forma de Zeus. Cansado de ver as cidades brigando, ele quebrou a coroa de oliveira em três ramos, suspendeu a trégua " +
            "e lança raios sobre as estradas. Zeus e a disputa entre Atena e Poseidon são mitos, e são contados como mitos.\n" +
            "Objetivo atual: recolher os três ramos da coroa (um em Atenas, um em Esparta e um no que as duas cidades têm em comum, os deuses), " +
            "levá-los ao templo em ruínas no alto da montanha a leste e mostrar a Zeus que cidades diferentes podem conviver.\n" +
            "Mapa: o jogador chega numa plataforma entre oliveirais, no cruzamento das estradas, numa faixa estreita de terra entre o mar (um golfo, a oeste) " +
            "e as montanhas (a leste). No cruzamento há uma herma, um pilar de pedra com a cabeça de Hermes. Ao norte fica Atenas, cercada por muralhas: a colina rochosa da Acrópole com o Partenon " +
            "(a subida é pela escadaria do lado oeste), o teatro na encosta sul da colina, a Pnyx a sudoeste da Acrópole e a ágora a noroeste. " +
            "Do portão sudoeste de Atenas, as Longas Muralhas descem até o porto do Pireu, no golfo, a oeste do cruzamento. " +
            "Ao sul fica Esparta, sem muralhas, formada por vilarejos no vale do rio Eurotas, com o campo de treino, o refeitório comum, " +
            "a pequena acrópole a sudoeste e o santuário de Ártemis Órtia a leste, na beira do rio. A oeste de Esparta ficam as montanhas do Taígeto.\n" +
            "A leste do cruzamento, uma estrada leva a um monte de topo plano com as ruínas de um templo, alcançadas por uma longa escadaria reta. " +
            "As nuvens de tempestade de Zeus ficam sobre esse monte.";
    }
}
