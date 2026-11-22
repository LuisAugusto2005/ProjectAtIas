using System;
using Atlas.Core;
using Atlas.Dialogue;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// Player-facing data for the Ancient Greece level (PT-BR). Facts are conservative, widely documented points;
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
        };

        public const string BaseContext =
            "Cenário: Grécia Antiga, no período clássico (por volta do século V a.C., data aproximada). " +
            "O mapa junta, de forma simplificada, duas cidades que na realidade ficavam a cerca de 150 km uma da outra em linha reta: Atenas, ao norte, e Esparta, ao sul.\n" +
            "Objetivo atual: explorar as duas cidades, conhecer seus lugares importantes e comparar como atenienses e espartanos viviam.\n" +
            "Mapa: o jogador chega numa plataforma entre oliveirais, no cruzamento das estradas, numa faixa estreita de terra entre o mar (um golfo, a oeste) " +
            "e as montanhas (a leste). Ao norte fica Atenas, cercada por muralhas: a colina rochosa da Acrópole com o Partenon " +
            "(a subida é pela escadaria do lado oeste), o teatro na encosta sul da colina, a Pnyx a sudoeste da Acrópole e a ágora a noroeste. " +
            "Do portão sudoeste de Atenas, as Longas Muralhas descem até o porto do Pireu, no golfo, a oeste do cruzamento. " +
            "Ao sul fica Esparta, sem muralhas, formada por vilarejos no vale do rio Eurotas, com o campo de treino, o refeitório comum, " +
            "a pequena acrópole a sudoeste e o santuário de Ártemis Órtia a leste, na beira do rio. A oeste de Esparta ficam as montanhas do Taígeto.\n" +
            "A leste do cruzamento, uma estrada leva a um monte de topo plano com as ruínas de um templo, alcançadas por uma escadaria em zigue-zague.";

        public static QuestNodeDefinition[] Nodes() => new[]
        {
            Node("start", "Chegada à Grécia", Array.Empty<string>(), "",
                "O jogador chegou na plataforma entre os oliveirais, no cruzamento das estradas para Atenas (norte) e Esparta (sul). Navin explicou que o objetivo é explorar e comparar as duas cidades.",
                ""),
            Node("explore.olive_grove", "Oliveirais", new[] { "start" }, "greece_olive_grove",
                "O jogador visitou os oliveirais perto da plataforma de chegada.",
                "Conheça os oliveirais ao lado da plataforma de chegada."),
            Node("explore.athens", "Muralhas de Atenas", new[] { "start" }, "athens_walls",
                "O jogador entrou em Atenas pelo portão das muralhas.",
                "Siga a estrada para o norte até o portão das muralhas de Atenas."),
            Node("explore.sparta", "Esparta", new[] { "start" }, "sparta_villages",
                "O jogador chegou aos vilarejos de Esparta, que não têm muralhas.",
                "Siga a estrada para o sul até os vilarejos de Esparta."),
            Node("explore.acropolis", "Acrópole e Partenon", new[] { "explore.athens" }, "athens_acropolis",
                "O jogador subiu a Acrópole e viu o Partenon, o Erecteion e a estátua de Atena.",
                "Suba a Acrópole pela escadaria do lado oeste e visite o Partenon."),
            Node("explore.theater", "Teatro de Dioniso", new[] { "explore.athens" }, "athens_theater",
                "O jogador visitou o Teatro de Dioniso, na encosta sul da Acrópole.",
                "Visite o teatro na encosta sul da Acrópole."),
            Node("explore.agora", "Ágora", new[] { "explore.athens" }, "athens_agora",
                "O jogador visitou a ágora, com a stoa, o tholos e as barracas do mercado. O oleiro da ágora fala de cerâmica pintada e de ostracismo.",
                "Vá até a ágora, a noroeste da Acrópole, e converse com o oleiro."),
            Node("explore.pnyx", "Pnyx", new[] { "explore.athens" }, "athens_pnyx",
                "O jogador visitou a Pnyx, a colina onde a Assembleia de Atenas se reunia.",
                "Encontre a Pnyx, a colina da Assembleia, a sudoeste da Acrópole."),
            Node("explore.piraeus", "Porto do Pireu", new[] { "explore.athens" }, "athens_piraeus",
                "O jogador seguiu entre as Longas Muralhas até o porto do Pireu e viu as trirremes.",
                "Saia pelo portão sudoeste de Atenas e siga entre as Longas Muralhas até o porto do Pireu."),
            Node("explore.agoge", "Campo de Treino", new[] { "explore.sparta" }, "sparta_agoge",
                "O jogador visitou o campo de treino de Esparta. A jovem espartana do campo fala da agogê, do treino das meninas e da falta de muralhas.",
                "Visite o campo de treino de Esparta e converse com a jovem espartana."),
            Node("explore.sparta_acropolis", "Acrópole de Esparta", new[] { "explore.sparta" }, "sparta_acropolis",
                "O jogador subiu a pequena acrópole de Esparta e viu o templo de Atena da Casa de Bronze.",
                "Suba a pequena acrópole de Esparta, a sudoeste."),
            Node("explore.artemis_orthia", "Santuário de Ártemis Órtia", new[] { "explore.sparta" }, "sparta_artemis_orthia",
                "O jogador visitou o santuário de Ártemis Órtia, perto do rio Eurotas.",
                "Visite o santuário de Ártemis Órtia, a leste de Esparta, na beira do rio Eurotas."),
        };

        private static QuestNodeDefinition Node(string id, string title, string[] required, string poi, string context, string objective) =>
            new QuestNodeDefinition
            {
                id = id,
                title = title,
                lineId = "main",
                requiredNodes = required,
                triggerPoiId = poi,
                unlockedContext = context,
                objectiveText = objective,
            };

        public static DialogueAsset Potter(DialogueAsset asset)
        {
            asset.speakerName = "Oleiro";
            asset.nodes = new[]
            {
                Line("Bem-vindo à ágora! Aqui se vende de tudo, mas eu prefiro vender vasos. Quer conhecer o meu trabalho?",
                    Choice("O que são esses desenhos nos vasos?", 1), Choice("Para que servem esses cacos de cerâmica?", 2), Choice("Até logo.", -1)),
                Line("Atenas é famosa pela cerâmica pintada. Nas figuras negras, pintamos as figuras em preto sobre o barro alaranjado. Nas figuras vermelhas é o contrário: o fundo fica preto e as figuras ficam da cor do barro.",
                    Choice("E esses cacos?", 2), Choice("Para que servem as ânforas?", 3), Choice("Até logo.", -1)),
                Line("Esses cacos se chamam óstracos. No ostracismo, cada cidadão escreve num caco o nome de quem quer afastar da cidade. Quem recebe mais votos passa dez anos longe de Atenas.",
                    Choice("Quem pode votar?", 4), Choice("Me fale dos vasos.", 1), Choice("Até logo.", -1)),
                Line("As ânforas guardam e transportam vinho, azeite e grãos. Nas Panateneias, a festa de Atena, os vencedores das competições ganham ânforas cheias de azeite.",
                    Choice("Me fale dos vasos.", 1), Choice("E esses cacos?", 2), Choice("Até logo.", -1)),
                Line("Só os cidadãos: homens adultos, filhos de pai e mãe atenienses. Mulheres, estrangeiros e escravizados não votam. Para as grandes decisões, a Assembleia se reúne na Pnyx, aquela colina ao sul daqui.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        public static DialogueAsset SpartanGirl(DialogueAsset asset)
        {
            asset.speakerName = "Jovem Espartana";
            asset.nodes = new[]
            {
                Line("Saudações, viajante! Estou treinando corrida. Em Esparta, as meninas também treinam, sabia?",
                    Choice("As meninas treinam também?", 1), Choice("Por que Esparta não tem muralhas?", 2), Choice("Até logo.", -1)),
                Line("Sim! Corremos e fazemos exercícios desde cedo. Em muitas outras cidades gregas isso seria estranho, mas aqui é costume.",
                    Choice("E os meninos?", 3), Choice("Por que não há muralhas?", 2), Choice("Até logo.", -1)),
                Line("Por muito tempo, Esparta não teve muralhas. A cidade é um conjunto de vilarejos espalhados pelo vale do rio Eurotas.",
                    Choice("E os meninos?", 3), Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
                Line("Por volta dos sete anos, os meninos começam a agogê, a educação espartana. Eles vivem em grupos e treinam corrida, luta e resistência. Os homens adultos comem juntos nos refeitórios comuns, as sissítias.",
                    Choice("Tenho outra pergunta.", 0), Choice("Até logo.", -1)),
            };
            return asset;
        }

        private static DialogueChoice Choice(string text, int next) => new DialogueChoice { text = text, nextNode = next };
        private static DialogueNode Line(string text, params DialogueChoice[] choices) => new DialogueNode { text = text, choices = choices };
    }
}
