using System.Collections.Generic;
using Atlas.Core;
using Atlas.EditorTools.Content;

namespace Atlas.EditorTools.Greece
{
    internal static partial class GreeceNarrative
    {
        // ---------------------------------------------------------------- Nós da fase (Docs/GREECE_NARRATIVE_SPEC.md §2)

        /// <summary>
        /// Every quest node, in tree order. <c>Atlas/Greece/Setup Items</c> replaces the level's node array with this,
        /// so edit here, never in the asset. objectiveText says how to REACH a main-path node; optional nodes
        /// (explore.*, access_quest's first step, herm_gate, side.*, lore.*, echo.*, decision.*) keep it empty.
        /// </summary>
        public static QuestNodeDefinition[] Nodes()
        {
            var nodes = NodeList();
            foreach (var node in nodes)
            {
                if (NavigatorLines.TryGetValue(node.id, out var line))
                    node.navigatorLine = line;
                if (Journal.TryGetValue(node.id, out var journal))
                {
                    DialogueAuthoring.SetField(node, "journalText", journal);
                    if (string.IsNullOrEmpty(node.unlockedContext)) node.unlockedContext = "O jogador aprendeu: " + journal;
                }
                if (LoreHints.TryGetValue(node.id, out var hints))
                {
                    node.hintVague = hints.vague;
                    node.hintDirect = hints.direct;
                }
            }
            return nodes;
        }

        /// <summary>What Navin says, word for word, when the node is reached (no Gemini). A blank line splits bubbles.</summary>
        private static readonly Dictionary<string, string> NavigatorLines = new Dictionary<string, string>
        {
            {
                "start",
                "Ei, acordou! Estamos na Grécia Antiga, no século V antes de Cristo, numa região recriada. Atenas fica ao norte, " +
                "Esparta ao sul.\n\n" +
                "As duas cidades eram rivais, mas dividiam os deuses e os Jogos Olímpicos, feitos em honra a Zeus. Durante os " +
                "Jogos valia uma trégua sagrada, e o vencedor ganhava uma coroa de oliveira selvagem.\n\n" +
                "A IA que cuida da região tomou a forma de Zeus. Cansado das brigas, ele quebrou a coroa em três ramos, " +
                "suspendeu a trégua e lança raios nas estradas. Olha as nuvens lá na montanha, a leste.\n\n" +
                "Precisamos dos três ramos. Anda com WASD, Shift corre, E fala e pega as coisas. Esc abre o menu, e eu estou nele."
            },
            {
                "herm_gate",
                "A herma aceitou a resposta! Hermes era o deus dos viajantes e dos caminhos: com a bênção dele, a estrada " +
                "fica um pouco mais segura."
            },
            {
                "hub",
                "Este é o cruzamento. Os três ramos estão em três caminhos: Atenas, ao norte, com o voto; Esparta, ao sul, " +
                "com o treino; e a Acrópole, no alto de Atenas, com os deuses que as duas cidades dividem. Em qualquer ordem.\n\n" +
                "O que a gente está fazendo aparece no canto da tela. Perdeu o rumo? Aperte V e eu desenho o caminho no " +
                "chão. Se travar, abra o menu e me pergunte."
            },
            {
                "access_quest.found",
                "O Viajante chegou logo atrás de você. Pergunte a ele da oliveira: é a resposta que a herma quer."
            },
            {
                "line_a.counted",
                "Empate! Quatro cacos para cada um. Quem tivesse mais votos seria afastado de Atenas por dez anos, e ninguém " +
                "tem mais. Falta um voto: o do Oleiro."
            },
            {
                "line_a.complete",
                "O ramo de Atenas, o primeiro dos três!\n\n" +
                "Sabe que tem uma história parecida? Contam que um homem que não sabia escrever pediu a Aristides, um " +
                "político, que escrevesse no caco o nome... de Aristides. Ele não o reconheceu. Aristides escreveu."
            },
            {
                "line_b.armed",
                "Lança e escudo de hoplita! O escudo redondo, de bronze e madeira, se chamava aspis. Repare como é grande."
            },
            {
                "line_b.phalanx",
                "Sentiu? Na falange, o escudo de cada um protegia também o vizinho da esquerda. Ninguém lutava sozinho."
            },
            {
                "line_b.complete",
                "O ramo de Esparta, o segundo! E a lança e o escudo ficam com você."
            },
            {
                "line_c.symbols",
                "Cada deus com o seu símbolo: a oliveira e a coruja de Atena, o tridente de Poseidon, o raio de Zeus e o arco " +
                "de Ártemis. Atenienses e espartanos rezavam para os mesmos deuses."
            },
            {
                "line_c.complete",
                "O ramo dos deuses, o terceiro! O que Atenas e Esparta têm em comum também une as duas."
            },
            {
                "stair_gate",
                "Os raios pararam na escadaria! Um ramo bastou para passar.\n\n" +
                "Mas lá em cima a coroa precisa dos três ramos inteiros."
            },
            {
                "final_puzzle",
                "A coroa está inteira e a coluna está de pé! Sem base, os tambores um sobre o outro, o capitel e a arquitrave, " +
                "como no Partenon.\n\n" +
                "As nuvens desceram sobre a plataforma. Zeus vem. Vá com o que você aprendeu, e eu vou com você."
            },
            {
                "ending",
                "A trégua voltou, e o céu também!\n\n" +
                "Os Jogos honravam Zeus em Olímpia, onde ficava uma enorme estátua dele, feita por Fídias, o mesmo escultor do " +
                "Partenon.\n\n" +
                "A trégua protegia os viajantes dos Jogos, mas não acabou com as guerras: Atenas e Esparta lutaram na Guerra do " +
                "Peloponeso, de 431 a 404 antes de Cristo. Conviver é difícil, e por isso vale tanto.\n\n" +
                "O portal está aberto na plataforma."
            }
        };

        private static QuestNodeDefinition[] NodeList() => new[]
        {
            new QuestNodeDefinition
            {
                id = "start", title = "Despertar na Grécia",
                objectiveText = "Ouça o Navin na plataforma de chegada.",
                hintVague = "O Navin está ao seu lado na plataforma.",
                hintDirect = "Fique perto do Navin e escute o que aconteceu com a Grécia.",
                unlockedContext = "O jogador acordou na plataforma de chegada, no cruzamento entre os oliveirais. Navin explicou " +
                                  "que a IA tomou a forma de Zeus, quebrou a coroa de oliveira dos Jogos em três ramos, suspendeu a " +
                                  "trégua sagrada e lança raios nas estradas. O jogador precisa recolher os três ramos."
            },
            // A primeira quest inteira: falar com qualquer pessoa. Todo NPC com fala alcança este nó ao começar a conversa.
            new QuestNodeDefinition
            {
                id = "hellas.news", title = "O que houve com as estradas",
                requiredNodes = new[] { "start" },
                objectiveText = "Fale com alguém e descubra o que está acontecendo nas estradas.",
                hintVague = "Alguém aqui há de saber. Há gente perto da fonte do cruzamento, nos oliveirais, em Atenas e em Esparta.",
                hintDirect = "Fale com qualquer pessoa: o Viajante na fonte do cruzamento, a colhedora nos oliveirais, o Oleiro " +
                             "na ágora. Qualquer conversa serve.",
                unlockedContext = "O jogador falou com alguém e ouviu de primeira mão o que os raios de Zeus fizeram com as estradas " +
                                  "e as cidades."
            },

            Explore("explore.olive_grove", "Oliveirais", "greece_olive_grove", new[] { "start" },
                "Os oliveirais cercam a plataforma de chegada.",
                "Ande entre as oliveiras ao norte ou ao sul do cruzamento.",
                "O jogador visitou os oliveirais perto da plataforma de chegada."),
            Explore("explore.athens", "Muralhas de Atenas", "athens_walls", new[] { "start" },
                "Atenas fica ao norte, atrás das muralhas.",
                "Siga a estrada para o norte até o portão das muralhas de Atenas.",
                "O jogador entrou em Atenas pelo portão das muralhas."),
            Explore("explore.sparta", "Esparta", "sparta_villages", new[] { "start" },
                "Esparta fica ao sul, no vale do rio.",
                "Siga a estrada para o sul até os vilarejos de Esparta.",
                "O jogador chegou aos vilarejos de Esparta, que não têm muralhas."),
            Explore("explore.acropolis", "Acrópole e Partenon", "athens_acropolis", new[] { "explore.athens" },
                "A Acrópole é a colina de pedra no meio de Atenas.",
                "Suba a Acrópole pela escadaria do lado oeste e visite o Partenon.",
                "O jogador subiu a Acrópole e viu o Partenon, o Erecteion e a estátua de Atena."),
            Explore("explore.theater", "Teatro de Dioniso", "athens_theater", new[] { "explore.athens" },
                "O teatro fica na encosta sul da Acrópole.",
                "Visite o teatro na encosta sul da Acrópole.",
                "O jogador visitou o Teatro de Dioniso, na encosta sul da Acrópole."),
            Explore("explore.agora", "Ágora", "athens_agora", new[] { "explore.athens" },
                "A ágora é a praça a noroeste da Acrópole.",
                "Vá até a ágora, a noroeste da Acrópole.",
                "O jogador visitou a ágora, com a stoa, o tholos e as barracas do mercado."),
            Explore("explore.pnyx", "Pnyx", "athens_pnyx", new[] { "explore.athens" },
                "A Pnyx é a colina da Assembleia, a sudoeste da Acrópole.",
                "Encontre a Pnyx, a colina da Assembleia, a sudoeste da Acrópole.",
                "O jogador visitou a Pnyx, a colina onde a Assembleia de Atenas se reunia."),
            Explore("explore.piraeus", "Porto do Pireu", "athens_piraeus", new[] { "start" },
                "O porto fica no golfo, a oeste do cruzamento.",
                "Siga a estrada para o oeste até o porto do Pireu, ou desça entre as Longas Muralhas a partir de Atenas.",
                "O jogador chegou ao porto do Pireu e viu as trirremes."),
            Explore("explore.agoge", "Campo de Treino", "sparta_agoge", new[] { "explore.sparta" },
                "O campo de treino fica em Esparta.",
                "Visite o campo de treino de Esparta, a oeste da estrada.",
                "O jogador visitou o campo de treino de Esparta."),
            Explore("explore.sparta_acropolis", "Acrópole de Esparta", "sparta_acropolis", new[] { "explore.sparta" },
                "A acrópole de Esparta é uma colina baixa, a sudoeste.",
                "Suba a pequena acrópole de Esparta, a sudoeste da praça.",
                "O jogador subiu a pequena acrópole de Esparta e viu o templo de Atena da Casa de Bronze."),
            Explore("explore.artemis_orthia", "Santuário de Ártemis Órtia", "sparta_artemis_orthia", new[] { "explore.sparta" },
                "O santuário de Ártemis fica a leste de Esparta, na beira do rio.",
                "Visite o santuário de Ártemis Órtia, a leste de Esparta, na beira do rio Eurotas.",
                "O jogador visitou o santuário de Ártemis Órtia, perto do rio Eurotas."),
            Explore("explore.mountain_road", "Estrada da Montanha", "greece_mountain_road", new[] { "start" },
                "A estrada da montanha sai do cruzamento para o leste.",
                "Siga a estrada para o leste até o pé da escadaria da montanha.",
                "O jogador chegou ao pé da montanha e viu, lá no alto, o templo em ruínas sob as nuvens de Zeus."),

            // O Viajante: começa quando a herma é respondida errado ou com "não sei".
            new QuestNodeDefinition
            {
                id = "access_quest", title = "O Viajante perdido",
                requiredNodes = new[] { "start" },
                hintVague = "O Viajante está perto da fonte do cruzamento, com medo dos raios.",
                hintDirect = "Fale com o Viajante junto da fonte do cruzamento. Ele sabe a resposta da herma, mas perdeu o rumo.",
                unlockedContext = "O jogador não soube responder à pergunta da herma e foi mandado ao Viajante, que conhece o mito " +
                                  "da oliveira mas perdeu o rumo com os raios."
            },
            new QuestNodeDefinition
            {
                id = "access_quest.asked", title = "O caminho dos oliveirais",
                requiredNodes = new[] { "access_quest" },
                objectiveText = "Fale com o Viajante, junto da fonte do cruzamento.",
                hintVague = "O Viajante está perto da fonte, a oeste da plataforma.",
                hintDirect = "Fale com o Viajante na fonte do cruzamento e ofereça levá-lo aos oliveirais.",
                unlockedContext = "O Viajante pediu para ser levado aos oliveirais, longe dos raios da estrada."
            },
            new QuestNodeDefinition
            {
                id = "access_quest.found", title = "O Viajante nos oliveirais", triggerPoiId = "greece_olive_path",
                requiredNodes = new[] { "access_quest.asked" },
                objectiveText = "Leve o Viajante pela estrada do norte até os oliveirais: ele segue você.",
                hintVague = "Os oliveirais começam logo ao norte do cruzamento, dos dois lados da estrada para Atenas.",
                hintDirect = "Siga a estrada para o norte, entre as oliveiras. O Viajante vem atrás.",
                unlockedContext = "O jogador levou o Viajante aos oliveirais. Ali ele contou o mito: Atena e Poseidon disputaram " +
                                  "Atenas, e Atena venceu oferecendo uma oliveira. É a resposta da herma."
            },
            new QuestNodeDefinition
            {
                id = "herm_gate", title = "A bênção de Hermes",
                requiredNodes = new[] { "start" },
                hintVague = "A herma do cruzamento gosta de quem conhece o mito da oliveira.",
                hintDirect = "Fale com a herma e diga qual deusa deu a oliveira a Atenas. Se não souber, o Viajante, na fonte, sabe.",
                unlockedContext = "O jogador respondeu certo à pergunta da herma e recebeu a bênção de Hermes, deus dos viajantes. " +
                                  "Nada fica trancado por isso: as estradas estão abertas."
            },
            new QuestNodeDefinition
            {
                id = "hub", title = "O cruzamento", triggerPoiId = "greece_crossroads",
                requiredNodes = new[] { "start" },
                objectiveText = "Saia da plataforma e chegue ao cruzamento das estradas.",
                hintVague = "As estradas saem da plataforma onde você acordou, para os quatro lados.",
                hintDirect = "Ande alguns passos para fora da plataforma de chegada, por qualquer estrada.",
                unlockedContext = "O jogador chegou ao cruzamento. Há três caminhos para os três ramos, em qualquer ordem: o voto, " +
                                  "com o Oleiro na ágora de Atenas (norte); o treino, com a Jovem Espartana no campo de treino de " +
                                  "Esparta (sul); e os deuses, com a Sacerdotisa de Atena no alto da Acrópole."
            },

            // Linha A · Voto (o ramo de Atenas)
            new QuestNodeDefinition
            {
                id = "line_a.contact", title = "O voto", lineId = "line_a",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com o Oleiro na ágora de Atenas, junto dos fornos, no canto noroeste da praça.",
                hintVague = "A ágora é a praça a noroeste da Acrópole, e o Oleiro trabalha perto dos fornos.",
                hintDirect = "Entre em Atenas pelo portão sul, contorne a Acrópole pelo oeste até a ágora e fale com o Oleiro, " +
                             "perto dos fornos.",
                unlockedContext = "O Oleiro contou que hoje é dia de ostracismo, mas um raio de Zeus derrubou a urna e a contagem " +
                                  "parou. A urna fica perto do altar da ágora."
            },
            new QuestNodeDefinition
            {
                id = "line_a.counted", title = "A contagem dos óstracos", lineId = "line_a",
                requiredNodes = new[] { "line_a.contact" },
                objectiveText = "Conte os óstracos na urna, perto do altar no meio da ágora.",
                hintVague = "Cada caco tem um nome riscado. Separe por nome e veja quem tem mais.",
                hintDirect = "Aperte E na urna perto do altar da ágora e ponha cada caco na pilha do nome riscado nele.",
                unlockedContext = "O jogador contou os óstracos da urna: Dêmon e Fílon ficaram empatados com quatro votos cada, e " +
                                  "Êucles teve dois. Falta o voto do Oleiro."
            },
            new QuestNodeDefinition
            {
                id = "line_a.complete", title = "O ramo de Atenas", lineId = "line_a",
                requiredNodes = new[] { "line_a.counted" },
                grantsItems = new[] { "fragment_a" },
                objectiveText = "Volte ao Oleiro e decida o que escrever no caco dele.",
                hintVague = "O Oleiro não escreve bem e quer ajuda. Mas o voto é de quem?",
                hintDirect = "Fale com o Oleiro e escolha: escrever o nome do rival dele, como ele pede, ou devolver o caco para " +
                             "que ele vote no que acredita.",
                unlockedContext = "O jogador decidiu o caco do Oleiro: escreveu o nome do rival dele ou devolveu o caco para que ele " +
                                  "votasse por conta própria (veja as decisões). Recebeu o Ramo de Atenas, o primeiro ramo da coroa."
            },

            // Linha B · Treino (o ramo de Esparta)
            new QuestNodeDefinition
            {
                id = "line_b.contact", title = "O treino", lineId = "line_b",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com a Jovem Espartana no campo de treino de Esparta, ao sul do cruzamento.",
                hintVague = "O campo de treino fica em Esparta, a oeste da estrada do sul.",
                hintDirect = "Siga a estrada para o sul até Esparta e fale com a Jovem Espartana no campo de treino.",
                unlockedContext = "A Jovem Espartana contou que os raios pararam o treino: ninguém fica na fila. Ela precisa de mais " +
                                  "um escudo para fechar a falange. Lanças e escudos ficam no suporte da beira do campo."
            },
            new QuestNodeDefinition
            {
                id = "line_b.armed", title = "Lança e escudo", lineId = "line_b",
                requiredNodes = new[] { "line_b.contact" },
                grantsItems = new[] { "item.spear" },
                objectiveText = "Pegue uma lança e um escudo no suporte da beira do campo de treino.",
                hintVague = "O suporte de armas fica na beira do campo, do lado oposto ao da Jovem Espartana.",
                hintDirect = "Atravesse o campo de treino até o suporte de lanças e escudos e pegue um par.",
                unlockedContext = "O jogador pegou uma lança e um escudo redondo de hoplita, o aspis."
            },
            new QuestNodeDefinition
            {
                id = "line_b.phalanx", title = "A falange", lineId = "line_b",
                requiredNodes = new[] { "line_b.armed" },
                objectiveText = "Entre na falange com a Jovem Espartana e mantenha o escudo cobrindo o vizinho.",
                hintVague = "Na falange, cada escudo cobre também quem está ao lado.",
                hintDirect = "Fale com a Jovem Espartana, escolha entrar na fila e segure esquerda e direita para manter o escudo " +
                             "na faixa enquanto a fila avança.",
                unlockedContext = "O jogador entrou na falange e manteve o escudo cobrindo o vizinho da esquerda enquanto a fila " +
                                  "avançava. Na falange, ninguém luta sozinho."
            },
            new QuestNodeDefinition
            {
                id = "line_b.race", title = "A corrida", lineId = "line_b",
                requiredNodes = new[] { "line_b.phalanx" },
                objectiveText = "Corra pelo caminho até o vilarejo de Pitane, a noroeste do campo de treino.",
                hintVague = "A corrida vai do campo de treino até Pitane. No caminho, alguém precisa de você.",
                hintDirect = "Siga para o noroeste do campo. Um jovem espartano caiu no caminho: decida se volta para ajudá-lo.",
                unlockedContext = "Na corrida até Pitane, um jovem espartano, Lícon, caiu. O jogador decidiu se voltava para ajudá-lo " +
                                  "ou seguia sozinho (veja as decisões)."
            },
            new QuestNodeDefinition
            {
                id = "line_b.complete", title = "O ramo de Esparta", lineId = "line_b",
                requiredNodes = new[] { "line_b.race" },
                grantsItems = new[] { "fragment_b" },
                objectiveText = "Volte à Jovem Espartana no campo de treino.",
                hintVague = "A Jovem Espartana espera no campo de treino.",
                hintDirect = "Volte ao campo de treino e fale com a Jovem Espartana.",
                unlockedContext = "A Jovem Espartana entregou o Ramo de Esparta, o segundo ramo da coroa, como prêmio da corrida."
            },

            // Linha C · Deuses de todos (o ramo dos deuses)
            new QuestNodeDefinition
            {
                id = "line_c.contact", title = "Os deuses de todos", lineId = "line_c",
                requiredNodes = new[] { "hub" },
                objectiveText = "Fale com a Sacerdotisa de Atena no alto da Acrópole, junto do altar, no lado leste. A subida é pela " +
                                "escadaria do oeste.",
                hintVague = "A Sacerdotisa fica no alto da Acrópole, perto do altar.",
                hintDirect = "Entre em Atenas, suba a escadaria do lado oeste da Acrópole, atravesse até o lado leste e fale com a " +
                             "Sacerdotisa junto do altar.",
                unlockedContext = "A Sacerdotisa contou que os raios de Zeus derrubaram os símbolos dos deuses do altar, e eles rolaram " +
                                  "até o Propileu, a entrada da Acrópole."
            },
            new QuestNodeDefinition
            {
                id = "line_c.symbols", title = "Cada deus com o seu símbolo", lineId = "line_c",
                requiredNodes = new[] { "line_c.contact" },
                removesItems = new[] { "item.symbols" },
                objectiveText = "Recolha os símbolos caídos perto do Propileu, na entrada da Acrópole, e devolva cada um ao seu deus " +
                                "no altar.",
                hintVague = "Os símbolos estão numa cesta perto da entrada da Acrópole. O altar fica do outro lado, a leste.",
                hintDirect = "Pegue a cesta de símbolos perto do Propileu, leve ao altar e ponha cada símbolo com o seu deus: oliveira " +
                             "e coruja para Atena, tridente para Poseidon, raio para Zeus, arco para Ártemis.",
                unlockedContext = "O jogador devolveu os símbolos aos deuses no altar: a oliveira e a coruja a Atena, o tridente a " +
                                  "Poseidon, o raio a Zeus e o arco a Ártemis."
            },
            new QuestNodeDefinition
            {
                id = "line_c.complete", title = "O ramo dos deuses", lineId = "line_c",
                requiredNodes = new[] { "line_c.symbols" },
                grantsItems = new[] { "fragment_c" },
                objectiveText = "Responda à Sacerdotisa sobre a disputa entre Atena e Poseidon.",
                hintVague = "A Sacerdotisa conta a vitória de Atena. No porto, a oeste, alguém conta o lado de Poseidon.",
                hintDirect = "Se quiser ouvir os dois lados, fale com o Marinheiro no porto do Pireu antes de responder à Sacerdotisa.",
                unlockedContext = "O jogador respondeu à Sacerdotisa: ficou só com o lado de Atena ou contou que ouviu também o " +
                                  "Marinheiro, para quem o mar fez Atenas forte (veja as decisões). Recebeu o Ramo dos deuses, o " +
                                  "terceiro ramo da coroa."
            },

            // Opcionais: sem objectiveText.
            new QuestNodeDefinition
            {
                id = "side.olives", title = "Azeitonas para a viagem", lineId = "side",
                requiredNodes = new[] { "hub" },
                grantsItems = new[] { "item.olives" },
                hintVague = "A colhedora dos oliveirais tem azeitonas de sobra.",
                hintDirect = "Fale com a Colhedora de Azeitonas nos oliveirais a nordeste do cruzamento e ajude na colheita.",
                unlockedContext = "A Colhedora de Azeitonas deu ao jogador um punhado de azeitonas."
            },
            new QuestNodeDefinition
            {
                id = "side.mess", title = "O caldo negro", lineId = "side",
                requiredNodes = new[] { "hub" },
                grantsItems = new[] { "item.broth" },
                hintVague = "No refeitório comum de Esparta, um veterano oferece comida a quem passa.",
                hintDirect = "Fale com o Veterano no refeitório comum de Esparta e aceite o caldo negro.",
                unlockedContext = "O Veterano do refeitório comum de Esparta deu ao jogador uma tigela de caldo negro."
            },
            new QuestNodeDefinition
            {
                id = "side.theater", title = "A máscara do coro", lineId = "side",
                requiredNodes = new[] { "hub" },
                grantsItems = new[] { "item.mask" },
                hintVague = "No teatro de Atenas, os atores ensaiam mesmo com os raios.",
                hintDirect = "Fale com o Ator no Teatro de Dioniso, na encosta sul da Acrópole, e aceite a máscara.",
                unlockedContext = "O Ator do teatro deu ao jogador uma máscara do coro."
            },

            // Lições contadas só em conversa: um nó cada, alcançado pela fala que as conta (sem objetivo).
            Lore("lore.herm", "As hermas", "start"),
            Lore("lore.olive_myth", "Atena, Poseidon e a oliveira", "start"),
            Lore("lore.olympia", "Os Jogos e a trégua", "start"),
            Lore("lore.ostracism", "O ostracismo", "hub"),
            Lore("lore.pottery", "Figuras negras e vermelhas", "hub"),
            Lore("lore.citizens", "Quem votava em Atenas", "hub"),
            Lore("lore.agoge", "A agogê", "hub"),
            Lore("lore.girls", "As meninas de Esparta", "hub"),
            Lore("lore.walls", "Uma cidade sem muralhas", "hub"),
            Lore("lore.aspis", "O escudo do hoplita", "hub"),
            Lore("lore.kings", "Os dois reis", "hub"),
            Lore("lore.syssitia", "O refeitório comum", "hub"),
            Lore("lore.parthenon", "O Partenon", "hub"),
            Lore("lore.chalkioikos", "Atena em Esparta", "hub"),
            Lore("lore.artemis", "Ártemis Órtia", "hub"),
            Lore("lore.trireme", "A trirreme", "hub"),
            Lore("lore.salamis", "A batalha de Salamina", "hub"),
            Lore("lore.theater", "O teatro grego", "hub"),
            Lore("lore.oil", "O azeite", "hub"),
            Lore("line_c.sailor", "O lado de Poseidon", "line_c.contact"),

            // Marcadores de eco: "esta fala já foi dita". Sem objetivo e sem diário.
            Lore("echo.actor.a", "Eco do Ator (voto)", "start"),
            Lore("echo.sailor.a", "Eco do Marinheiro (voto)", "start"),
            Lore("echo.veteran.b", "Eco do Veterano (treino)", "start"),
            Lore("echo.licon.b", "Eco de Lícon (treino)", "start"),
            Lore("echo.picker.c", "Eco da Colhedora (deuses)", "start"),
            Lore("echo.traveler.c", "Eco do Viajante (deuses)", "start"),

            // O que o jogador decidiu em cada linha: um nó por desfecho (as flags ficam para o duelo).
            Lore("decision.a.own", "O voto é de quem vota", "line_a.counted"),
            Lore("decision.a.potter", "O voto do rancor", "line_a.counted"),
            Lore("decision.b.help", "Ninguém fica para trás", "line_b.phalanx"),
            Lore("decision.b.alone", "A corrida sozinho", "line_b.phalanx"),
            Lore("decision.c.both", "Os dois lados do mito", "line_c.symbols"),
            Lore("decision.c.athena", "O lado de Atena", "line_c.symbols"),

            // Final
            new QuestNodeDefinition
            {
                id = "stair_gate", title = "O pé da escadaria",
                requiredNodes = new[] { "hub" },
                objectiveText = "Mostre um dos ramos ao marco de pedra no pé da escadaria da montanha, a leste do cruzamento.",
                hintVague = "Os raios caem sem parar no pé da escadaria. Um ramo da coroa os afasta. Um só já basta.",
                hintDirect = "Termine uma das três linhas e leve o ramo ao marco de pedra no fim da estrada do leste, onde começa a " +
                             "escadaria.",
                unlockedContext = "O marco de pedra reconheceu um ramo da coroa e os raios se afastaram da escadaria. Um ramo basta " +
                                  "para subir; a coroa, lá em cima, pede os três."
            },
            new QuestNodeDefinition
            {
                id = "summit", title = "O templo em ruínas", triggerPoiId = "greece_temple_ruins",
                requiredNodes = new[] { "stair_gate" },
                objectiveText = "Suba a escadaria até o templo em ruínas, no alto da montanha.",
                hintVague = "A escadaria sobe reta pela crista até a plataforma do templo.",
                hintDirect = "Suba os seis lances da escadaria até a plataforma do templo em ruínas.",
                unlockedContext = "O jogador chegou à plataforma do templo em ruínas, no alto da montanha, com tambores de coluna " +
                                  "caídos por toda parte."
            },
            new QuestNodeDefinition
            {
                id = "final_puzzle", title = "A coroa e a coluna",
                requiredNodes = new[] { "summit" },
                objectiveText = "Com os três ramos, aperte E na coluna caída, na entrada da plataforma, trance a coroa e erga a coluna.",
                hintVague = "A coluna caída fica logo na entrada da plataforma, à esquerda de quem chega pela escadaria.",
                hintDirect = "Reúna os três ramos e erga a coluna dórica: sem base, os tambores um sobre o outro, o capitel e a " +
                             "arquitrave por cima.",
                unlockedContext = "O jogador trançou os três ramos na coroa de oliveira e ergueu a coluna caída, como uma coluna " +
                                  "dórica: sem base, tambores empilhados, capitel e arquitrave. As nuvens desceram e Zeus espera no " +
                                  "templo. No duelo, o que o jogador lembra das cidades pesa mais que a lança."
            },
            new QuestNodeDefinition
            {
                id = "battle", title = "O duelo contra Zeus",
                requiredNodes = new[] { "final_puzzle" },
                objectiveText = "Enfrente Zeus na plataforma do templo.",
                hintVague = "Zeus é ira de trovão; o que você aprendeu nas duas cidades é a sua coragem.",
                hintDirect = "Use Lembrar com os três ramos e as decisões que você tomou, e Atacar com a lança.",
                unlockedContext = "O jogador venceu o duelo contra Zeus. Os raios pararam e ele apareceu na plataforma."
            },
            new QuestNodeDefinition
            {
                id = "ending", title = "A trégua volta",
                requiredNodes = new[] { "battle" },
                objectiveText = "Entregue a coroa a Zeus, na plataforma do templo.",
                hintVague = "Zeus espera na plataforma, onde o duelo terminou.",
                hintDirect = "Fale com Zeus na plataforma do templo em ruínas.",
                unlockedContext = "Zeus recebeu a coroa de oliveira e a trégua voltou. Os Jogos honravam Zeus em Olímpia, onde ficava " +
                                  "a estátua dele feita por Fídias. A trégua protegia os viajantes, mas não acabou com as guerras: " +
                                  "Atenas e Esparta lutaram na Guerra do Peloponeso (431 a 404 a.C.). O portal se abriu na plataforma."
            }
        };

        /// <summary>Optional visit: reached by walking into its POI, no objective.</summary>
        private static QuestNodeDefinition Explore(string id, string title, string poi, string[] requires,
            string vague, string direct, string context) => new QuestNodeDefinition
        {
            id = id, title = title, triggerPoiId = poi, requiredNodes = requires,
            hintVague = vague, hintDirect = direct, unlockedContext = context
        };

        /// <summary>A lesson told only in dialogue, or the outcome of a decision: no objective, no child quest.</summary>
        private static QuestNodeDefinition Lore(string id, string title, string requires) => new QuestNodeDefinition
        {
            id = id, title = title, requiredNodes = new[] { requires }
        };

        /// <summary>Tracker quests: the two main ones, then the optional side quests (spec section 3).</summary>
        public static QuestDefinition[] Quests()
        {
            var quests = QuestList();
            foreach (var quest in quests)
                DialogueAuthoring.SetField(quest, "sideQuest", System.Array.IndexOf(SideQuestIds, quest.id) >= 0);
            return quests;
        }

        private static readonly string[] SideQuestIds = { "traveler", "olives", "mess", "theater" };

        private static QuestDefinition[] QuestList() => new[]
        {
            new QuestDefinition
            {
                id = "discovery", title = "Descubra o que está acontecendo nas estradas",
                subQuests = new[] { Sub("ask", "Falar com alguém", "hellas.news") }
            },
            new QuestDefinition
            {
                id = "crown", title = "Reúna os 3 ramos da coroa e enfrente Zeus",
                subQuests = new[]
                {
                    Sub("crossroads", "O cruzamento", "hub"),
                    Sub("line_a", "O voto, em Atenas", "line_a.contact", "line_a.counted", "line_a.complete"),
                    Sub("line_b", "O treino, em Esparta", "line_b.contact", "line_b.armed", "line_b.phalanx", "line_b.race", "line_b.complete"),
                    Sub("line_c", "Os deuses de todos", "line_c.contact", "line_c.symbols", "line_c.complete"),
                    Sub("stair", "O pé da escadaria", "stair_gate"),
                    Sub("summit", "O templo em ruínas", "summit", "final_puzzle"),
                    Sub("duel", "O duelo", "battle"),
                    Sub("ending", "A trégua volta", "ending")
                }
            },

            // Secundárias: só aparecem no diário depois do primeiro passo.
            new QuestDefinition
            {
                id = "traveler", title = "O Viajante perdido",
                subQuests = new[] { Sub("escort", "Levar o Viajante aos oliveirais", "access_quest", "access_quest.asked", "access_quest.found") }
            },
            new QuestDefinition
            {
                id = "olives", title = "Azeitonas para a viagem",
                subQuests = new[] { Sub("olives", "Aceitar as azeitonas", "side.olives") }
            },
            new QuestDefinition
            {
                id = "mess", title = "O caldo negro",
                subQuests = new[] { Sub("broth", "Provar o caldo negro", "side.mess") }
            },
            new QuestDefinition
            {
                id = "theater", title = "A máscara do coro",
                subQuests = new[] { Sub("mask", "Aceitar a máscara", "side.theater") }
            }
        };

        private static SubQuestDefinition Sub(string id, string title, params string[] nodeIds) =>
            new SubQuestDefinition { id = id, title = title, nodeIds = nodeIds };
    }
}
