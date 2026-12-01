using System.Collections.Generic;
using Atlas.Core;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// The Ancient Greece boss fight (Zeus, "o duelo de coragem"). Created once by BattleSetup; <c>Atlas/Greece/Update
    /// Battle Content</c> (and <c>Update All Content</c>) rewrites every content field of the asset from here, so edit
    /// here, not in the inspector. Every question comes from a POI's facts in GreeceContent.
    /// </summary>
    public static class GreeceBattleContent
    {
        private const string AssetPath = "Assets/_Atlas/Levels/GreeceBattle.asset";

        /// <summary>POI id -> the node that teaches it. Rename nodes here and nowhere else.</summary>
        private static readonly Dictionary<string, string> TeachingNodes = new Dictionary<string, string>
        {
            { "athens_acropolis", "explore.acropolis" },
            { "athens_agora", "explore.agora" },
            { "athens_pnyx", "explore.pnyx" },
            { "athens_theater", "explore.theater" },
            { "athens_piraeus", "explore.piraeus" },
            { "sparta_villages", "explore.sparta" },
            { "sparta_agoge", "explore.agoge" },
            { "greece_olive_grove", "explore.olive_grove" },
            { "greece_temple_ruins", "summit" },
        };

        [MenuItem("Atlas/Greece/Update Battle Content")]
        public static void UpdateAsset()
        {
            var d = AssetDatabase.LoadAssetAtPath<BattleDefinition>(AssetPath);
            if (d == null)
            {
                Debug.LogWarning($"[Battle] {AssetPath} ainda não existe: o Build Greece Scene cria e preenche. Nada a atualizar.");
                return;
            }
            Fill(d);
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Battle] {d.questions.Length} perguntas escritas em {AssetPath}.");
        }

        public static void Fill(BattleDefinition d)
        {
            d.bossName = "Zeus";
            d.bossTitle = "Rei dos deuses";
            d.bossBarLabel = "Ira";
            d.bossMax = 240;
            d.playerBarLabel = "Coragem";
            d.playerMax = 100;

            d.attackName = "Atacar";
            d.attackDescription = "Um golpe de lança. Está sempre à mão, mas a Ira de Zeus quase não cede à força.";
            d.attackMin = 14;
            d.attackMax = 18;
            d.memoryCommandName = "Lembrar";
            d.memoryCommandDescription = "Use um dos ramos da coroa: o de Atenas, o de Esparta e o dos deuses. Cada um é lembrado uma vez por duelo e acalma muito a Ira.";
            d.itemCommandName = "Itens";
            d.itemCommandDescription = "Use o que as pessoas da Grécia te deram pelo caminho. Cada item serve uma vez.";

            d.correctAnswerDamage = 30;
            d.correctAnswerHeal = 10;
            d.finalQuestion = true;
            d.wrongFinalRecovery = 0.15f;
            d.finalQuestionLine = "Uma última pergunta. Se você lembrar, eu devolvo a trégua.";
            d.correctLine = "Você lembra... Até um trovão se cala quando alguém lembra o que as cidades têm em comum.";
            d.wrongLine = "Está vendo? Vocês esquecem. Por isso as cidades brigam.";

            d.introLine = "Três ramos, trançados de novo. Mas a trégua não volta só com folhas: Atenas e Esparta vão brigar de novo, e eu estou cansado de olhar.";
            d.victoryLine = "Chega de raios... Você lembrou de Atenas, de Esparta e dos deuses de todos. Talvez elas possam mesmo conviver.";
            d.navigatorVictoryLine = "Conseguimos! A Ira de Zeus passou. Ninguém venceu um deus na força: você venceu lembrando o que as duas cidades dividem.";
            d.defeatLine = "Está vendo? A trégua não volta. As estradas ficam com os meus raios.";
            d.navigatorDefeatLine = "Respira. Você não perdeu: a Ira dele só mostrou que ainda falta lembrar algo. Pense no que Atenas e Esparta te contaram e tente de novo.";
            d.firstAttackNavigatorLine = "Viu? Força quase não acalma a Ira dele. Memória vence força: use Lembrar com os ramos da coroa.";
            d.retryNavigatorLine = "De novo! Agora você já conhece Zeus, então vou pular a explicação. Lembre do que as pessoas te contaram.";
            d.tutorialNavigatorLine = "A barra lá em cima é a Ira dele. Atacar tira pouco; lembrar o que você viveu nas duas cidades acalma muito. E quando ele fraquejar, vai te testar com perguntas.";
            d.noMemoriesHint = "Recupere os ramos da coroa nas quests da Grécia.";
            d.bossRecoveredNavigatorLine = "A Ira dele subiu um pouco. Continue lembrando da Grécia, você está perto!";
            d.shieldStatus = "Escudo da falange: bloqueia o próximo golpe";
            d.boostStatus = "Máscara do coro: +{0} no próximo Lembrar";

            var strike = new BossMove { name = "Investida", line = "", minDamage = 9, maxDamage = 13, visual = BossMoveVisual.Strike, weight = 1f };
            var bolt = new BossMove { name = "Raio", line = "Um raio para cada estrada onde vocês brigaram!", minDamage = 10, maxDamage = 14, visual = BossMoveVisual.Bolt, weight = 1.4f };
            var thunder = new BossMove { name = "Trovão do Olimpo", line = "Ouça o Olimpo! Lá de cima, as suas cidades parecem formigas brigando.", minDamage = 11, maxDamage = 15, visual = BossMoveVisual.Thunder, weight = 1.4f };
            var judgement = new BossMove { name = "Juízo dos deuses", line = "Os deuses julgam, e eu sou o rei deles!", minDamage = 12, maxDamage = 16, visual = BossMoveVisual.Judgement, weight = 1.5f };

            d.phases = new[]
            {
                new BossPhase
                {
                    name = "O céu fechado", startsAt = 1f, questionCount = 0,
                    auraColor = new Color(0.75f, 0.82f, 1f),
                    moves = new[] { bolt, strike },
                },
                new BossPhase
                {
                    name = "O trovão", startsAt = 0.66f, questionCount = 2,
                    quizLine = "Você diz que conhece as minhas cidades? Então responda, viajante.",
                    openingLine = "Atenas vota, Esparta marcha, e as duas brigam. O trovão é para as duas!",
                    auraColor = new Color(0.6f, 0.68f, 1f),
                    moves = new[] { thunder, bolt },
                },
                new BossPhase
                {
                    name = "O juízo", startsAt = 0.33f, questionCount = 2,
                    quizLine = "Ainda de pé? Vamos ver o quanto você lembra da Grécia.",
                    openingLine = "Eu sou o juiz dos deuses. E o juízo é meu!",
                    auraColor = new Color(1f, 0.8f, 0.35f),
                    moves = new[] { judgement, thunder },
                },
            };

            d.memories = new[]
            {
                new BattleMemory
                {
                    itemId = "fragment_a", displayName = "Ramo de Atenas",
                    description = "Atenas votava as suas decisões, cada cidadão com o seu caco. Lembrar disso abala Zeus.",
                    power = 45, flag = "voto_proprio", bonusIfFlagTrue = MemoryBonus.ExtraPower, bonusAmount = 15,
                    bonusLine = "Você devolveu o caco ao Oleiro, e ele votou pela cidade, não pelo rancor. Esse ramo pesa mais!",
                    powerIfFlagFalse = 20, counterDamageIfFlagFalse = 10,
                    counterLine = "Um voto escrito por rancor! Até em Atenas o voto erra. Tome de volta!",
                },
                new BattleMemory
                {
                    itemId = "fragment_b", displayName = "Ramo de Esparta",
                    description = "Na falange espartana, o escudo de cada um cobria o vizinho. Lembrar disso acalma a Ira.",
                    power = 40, flag = "falange", bonusIfFlagTrue = MemoryBonus.Guard,
                    bonusLine = "Você voltou para buscar o Lícon na corrida, e agora ele vem com você: o escudo dele vai segurar o próximo golpe!",
                    powerIfFlagFalse = 40,
                },
                new BattleMemory
                {
                    itemId = "fragment_c", displayName = "Ramo dos deuses",
                    description = "Atenienses e espartanos rezavam para os mesmos deuses. Lembrar disso traz a coragem de volta.",
                    power = 40, flag = "ouviu_os_dois", bonusIfFlagTrue = MemoryBonus.Heal, bonusAmount = 25,
                    bonusLine = "Você ouviu Atena e Poseidon: a Sacerdotisa e o Marinheiro devolvem a sua coragem!",
                    powerIfFlagFalse = 40,
                },
            };

            // The spear is the plain weapon (kept item), not a duel consumable, like Japan's katana.
            d.items = new[]
            {
                new BattleItem { itemId = "item.olives", displayName = "Azeitonas", description = "Comida de viagem dos oliveirais. Devolve 25 de Coragem.", effect = BattleItemEffect.Heal, amount = 25 },
                new BattleItem { itemId = "item.broth", displayName = "Caldo negro", description = "O caldo do refeitório de Esparta. O gosto é ruim, mas devolve 30 de Coragem.", effect = BattleItemEffect.Heal, amount = 30 },
                new BattleItem { itemId = "item.mask", displayName = "Máscara do coro", description = "A máscara do teatro dá voz à memória: +15 no próximo Lembrar.", effect = BattleItemEffect.Boost, amount = 15 },
            };

            d.questions = new[]
            {
                Q("athens_acropolis", "A que deusa era dedicado o Partenon?",
                    "O Partenon foi construído entre 447 e 432 a.C. e era dedicado à deusa Atena, protetora da cidade.",
                    "Atena", "Ártemis", "Hera", "Afrodite"),
                Q("athens_acropolis", "Como eram os templos e as estátuas gregas quando foram feitos?",
                    "Os templos e as estátuas gregas eram pintados com cores vivas; o branco que vemos hoje é resultado do tempo.",
                    "Pintados com cores vivas", "Brancos, sem pintura", "Cobertos de ouro", "Pretos, de bronze"),
                Q("athens_agora", "O que acontecia com quem recebia mais votos no ostracismo?",
                    "No ostracismo, os cidadãos escreviam em cacos o nome de quem queriam afastar. Quem recebia mais votos passava dez anos longe de Atenas.",
                    "Passava dez anos longe de Atenas", "Virava rei da cidade", "Ganhava uma coroa de oliveira", "Era preso no Pireu"),
                Q("athens_pnyx", "Quem podia votar na Assembleia de Atenas?",
                    "Só eram cidadãos os homens adultos filhos de pai e mãe atenienses; mulheres, estrangeiros e escravizados não votavam.",
                    "Homens adultos filhos de pai e mãe atenienses", "Todos os moradores da cidade", "Só os sacerdotes", "Só os ricos e os estrangeiros"),
                Q("athens_theater", "Quem atuava no teatro grego?",
                    "No teatro grego, os atores eram homens e usavam máscaras.",
                    "Homens, usando máscaras", "Só mulheres", "Escravizados, sem máscaras", "Crianças do coro"),
                Q("athens_piraeus", "O que era uma trirreme?",
                    "Atenas tinha uma grande frota de trirremes: navios de guerra movidos a remo, com três fileiras de remadores de cada lado.",
                    "Um navio a remo com três fileiras de remadores de cada lado", "Um templo de três andares", "Uma lança de três pontas", "Um carro puxado por três cavalos"),
                Q("sparta_villages", "Quantos reis Esparta tinha ao mesmo tempo?",
                    "Esparta tinha dois reis ao mesmo tempo.",
                    "Dois", "Um", "Nenhum", "Três"),
                Q("sparta_villages", "Como Esparta se protegia, por muito tempo?",
                    "Esparta era um conjunto de vilarejos no vale do rio Eurotas e, por muito tempo, não teve muralhas.",
                    "Sem muralhas: era um conjunto de vilarejos", "Com muralhas de bronze", "Com um fosso cheio de água", "Com as Longas Muralhas"),
                Q("sparta_agoge", "Com que idade, mais ou menos, os meninos espartanos começavam a agogê?",
                    "A agogê, a educação dos meninos espartanos, começava por volta dos sete anos.",
                    "Por volta dos sete anos", "Aos dezoito", "Aos trinta", "Logo ao nascer"),
                Q("greece_olive_grove", "Segundo o mito, o que Atena ofereceu para ganhar a proteção de Atenas?",
                    "Segundo o mito, Atena e Poseidon disputaram a proteção de Atenas. Atena ofereceu uma oliveira e venceu.",
                    "Uma oliveira", "Um cavalo", "Um tridente", "Uma coruja de ouro"),
                Q("greece_temple_ruins", "Como é a base de uma coluna dórica?",
                    "As colunas dóricas não têm base: ficam direto sobre o piso do templo, o estilóbato.",
                    "Ela não tem base: fica direto no piso do templo", "Uma base redonda de bronze", "Uma estátua de leão", "Um degrau de madeira"),
            };
        }

        /// <summary>The first answer is the right one; the fight shuffles them. Drawn only after the POI's node is reached.</summary>
        private static BattleQuestion Q(string poi, string question, string explanation, params string[] answers) =>
            new BattleQuestion
            {
                poiId = poi, teachingNode = TeachingNodes[poi],
                question = question, explanation = explanation, answers = answers, correctIndex = 0,
            };
    }
}
