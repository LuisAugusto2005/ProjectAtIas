using System.Collections.Generic;
using Atlas.Core;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// The Feudal Japan boss fight (Susanoo, "o duelo de serenidade"). Created once by BattleSetup; <c>Atlas/Japan/Update
    /// Battle Content</c> rewrites every content field of the asset from here, so edit here, not in the inspector.
    /// The myth lines follow the brief (Docs/JAPAN.md); every question comes from a POI's facts in JapanContent.
    /// </summary>
    public static class JapanBattleContent
    {
        private const string AssetPath = "Assets/_Atlas/Levels/JapanBattle.asset";

        /// <summary>POI id -> the exploration node (JapanContent.Nodes()) that teaches it. Rename nodes here and nowhere else.</summary>
        private static readonly Dictionary<string, string> TeachingNodes = new Dictionary<string, string>
        {
            { "japan_forge", "explore.forge" },
            { "japan_castle", "explore.castle" },
            { "japan_tea_house", "explore.tea_house" },
            { "japan_rice", "explore.rice" },
            { "japan_zen_garden", "explore.zen_garden" },
            { "japan_storm_island", "explore.storm_island" },
        };

        [MenuItem("Atlas/Japan/Update Battle Content")]
        public static void UpdateAsset()
        {
            var d = AssetDatabase.LoadAssetAtPath<BattleDefinition>(AssetPath);
            if (d == null) { Debug.LogError($"[Battle] {AssetPath} não encontrado. Rode Atlas > Battle > Setup Japan Battle primeiro."); return; }
            Fill(d);
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Battle] {d.questions.Length} perguntas escritas em {AssetPath}.");
        }

        public static void Fill(BattleDefinition d)
        {
            d.bossName = "Susanoo";
            d.bossTitle = "Kami das tempestades e do mar";
            d.bossBarLabel = "Fúria";
            d.bossMax = 240;
            d.playerBarLabel = "Serenidade";
            d.playerMax = 100;

            d.attackName = "Atacar";
            d.attackDescription = "Um golpe de katana. Está sempre à mão, mas a Fúria de Susanoo quase não cede à força.";
            d.attackMin = 14;
            d.attackMax = 18;
            d.memoryCommandName = "Lembrar";
            d.memoryCommandDescription = "Use um dos objetos do mito: o espelho, a joia e o ramo de sakaki. Cada um é lembrado uma vez por duelo e acalma muito a Fúria.";
            d.itemCommandName = "Itens";
            d.itemCommandDescription = "Use o que o povo do Japão te deu pelo caminho. Cada item serve uma vez.";

            d.correctAnswerDamage = 30;
            d.correctAnswerHeal = 10;
            d.finalQuestion = true;
            d.wrongFinalRecovery = 0.15f;
            d.finalQuestionLine = "Uma última pergunta. Se você lembrar, eu deixo o sol voltar.";
            d.correctLine = "Você lembra... Até a minha tempestade se aquieta um pouco quando alguém lembra.";
            d.wrongLine = "Está vendo? Até você esquece. Melhor deixar o céu escuro.";

            d.introLine = "Você trouxe o espelho, a joia e o ramo. Mas a tempestade fica: foi por minha causa que o sol se escondeu, e por isso me expulsaram do céu.";
            d.victoryLine = "A tempestade... passou. Fui eu que escureci o mundo, e foi o riso que trouxe a luz de volta. Eu também sentia falta dela.";
            d.navigatorVictoryLine = "Conseguimos! O sol voltou. O mito conta que um espelho, joias e uma dança trouxeram Amaterasu de volta, e você acalmou Susanoo do mesmo jeito: lembrando.";
            d.defeatLine = "Está vendo? A tempestade não passa. O céu fica escuro.";
            d.navigatorDefeatLine = "Respira. Você não perdeu: a tempestade só mostrou que ainda falta lembrar algo. Pense no que o Japão te contou e tente de novo.";
            d.firstAttackNavigatorLine = "Viu? Força quase não acalma a Fúria dele. Memória vence força: use Lembrar com os objetos do mito.";
            d.retryNavigatorLine = "De novo! Agora você já conhece Susanoo, então vou pular a explicação. Lembre do que as pessoas te contaram.";
            d.tutorialNavigatorLine = "A barra lá em cima é a Fúria dele. Atacar tira pouco; lembrar o que você viveu no Japão acalma muito. E quando ele fraquejar, vai te testar com perguntas.";
            d.noMemoriesHint = "Recupere os objetos do mito nas quests do Japão.";
            d.bossRecoveredNavigatorLine = "A Fúria dele subiu um pouco. Continue lembrando do Japão, você está perto!";

            var strike = new BossMove { name = "Investida", line = "", minDamage = 9, maxDamage = 13, visual = BossMoveVisual.Strike, weight = 1f };
            var storm = new BossMove { name = "Tempestade sem fim", line = "Chove desde o dia em que o sol se escondeu. E vai chover para sempre!", minDamage = 10, maxDamage = 14, visual = BossMoveVisual.Storm, weight = 1.4f };
            var gale = new BossMove { name = "Expulsão do céu", line = "Me expulsaram do céu! Agora o vento vai expulsar você!", minDamage = 11, maxDamage = 15, visual = BossMoveVisual.Gale, weight = 1.4f };
            var heads = new BossMove { name = "Oito cabeças", line = "Oito cabeças, oito bocas! Quem me impede?", minDamage = 12, maxDamage = 16, visual = BossMoveVisual.Serpent, weight = 1.5f };

            d.phases = new[]
            {
                new BossPhase
                {
                    name = "A tempestade", startsAt = 1f, questionCount = 0,
                    auraColor = new Color(0.62f, 0.72f, 1f),
                    moves = new[] { storm, strike },
                },
                new BossPhase
                {
                    name = "A expulsão", startsAt = 0.66f, questionCount = 2,
                    quizLine = "Você diz que conhece o meu mundo? Então responda, viajante.",
                    openingLine = "Minhas bagunças apagaram o sol, e me mandaram embora do céu. Por isso o vento não para!",
                    auraColor = new Color(0.82f, 0.86f, 0.9f),
                    moves = new[] { gale, storm },
                },
                new BossPhase
                {
                    name = "As oito cabeças", startsAt = 0.33f, questionCount = 2,
                    quizLine = "Ainda de pé? Vamos ver o quanto você lembra do Japão.",
                    openingLine = "Em Izumo eu venci a serpente de oito cabeças. Vou vencer você também!",
                    auraColor = new Color(0.85f, 0.2f, 0.25f),
                    moves = new[] { heads, gale },
                },
            };

            d.memories = new[]
            {
                new BattleMemory
                {
                    itemId = "fragment_a", displayName = "Espelho de bronze",
                    description = "No mito, os deuses penduram um espelho numa árvore sakaki para chamar Amaterasu para fora da caverna. Lembrar dele abala Susanoo.",
                    power = 45, flag = "forja_paciente", bonusIfFlagTrue = MemoryBonus.ExtraPower, bonusAmount = 15,
                    bonusLine = "Você poliu o espelho com paciência, e ele devolve o rosto do próprio Susanoo, como o de Amaterasu na caverna. Isso pesa mais!",
                    powerIfFlagFalse = 20, counterDamageIfFlagFalse = 10,
                    counterLine = "Esse espelho está fosco, feito com pressa. Não reflete nada!",
                },
                new BattleMemory
                {
                    itemId = "fragment_b", displayName = "Joia magatama",
                    description = "No mito, os deuses penduram joias na árvore sakaki. Lembrar delas acalma a Fúria de Susanoo.",
                    power = 40, flag = "acolheu_estrangeiro", bonusIfFlagTrue = MemoryBonus.Assist, bonusAmount = 20,
                    bonusLine = "Você acolheu o náufrago, e ele entra na luta e distrai Susanoo!",
                    powerIfFlagFalse = 40,
                },
                new BattleMemory
                {
                    itemId = "fragment_c", displayName = "Ramo de sakaki",
                    description = "A árvore sakaki sustentou as joias e o espelho no mito. Lembrar dela traz a calma de volta.",
                    power = 40, flag = "dois_caminhos", bonusIfFlagTrue = MemoryBonus.Heal, bonusAmount = 25,
                    bonusLine = "Você ouviu os dois caminhos: a Miko e o Monge restauram a sua serenidade!",
                    powerIfFlagFalse = 40,
                },
            };

            // The katana is the plain weapon (kept item), not a duel consumable: it is not listed here, like Mesopotamia's scimitar.
            d.items = new[]
            {
                new BattleItem { itemId = "item.matcha", displayName = "Matcha", description = "Chá verde em pó, batido pelo mestre do chá. Devolve 30 de Serenidade.", effect = BattleItemEffect.Heal, amount = 30 },
                new BattleItem { itemId = "item.onigiri", displayName = "Bolinho de arroz", description = "Um onigiri feito pela agricultora. Devolve 25 de Serenidade.", effect = BattleItemEffect.Heal, amount = 25 },
            };

            d.questions = new[]
            {
                Q("japan_forge", "Com que aço era feita a katana?",
                    "A katana era feita com tamahagane, um aço obtido de areia de ferro num forno de barro chamado tatara.",
                    "Tamahagane, feito de areia de ferro", "Bronze fundido em moldes", "Ferro tirado de navios", "Prata batida"),
                Q("japan_forge", "O que é o hamon, na lâmina da katana?",
                    "O ferreiro cobria a lâmina com argila, mais grossa nas costas que no fio. O fio ficava duro e as costas flexíveis; a linha que aparece entre os dois se chama hamon.",
                    "A linha entre o fio duro e as costas flexíveis", "O cabo trançado da espada", "A bainha de madeira", "O nome do ferreiro gravado"),
                Q("japan_castle", "Por que o Castelo de Himeji é chamado de Castelo da Garça Branca?",
                    "Himeji é chamado de Castelo da Garça Branca por causa das paredes brancas de gesso.",
                    "Por causa das paredes brancas de gesso", "Porque garças moravam no fosso", "Porque o telhado tem forma de garça", "Porque fica à beira-mar"),
                Q("japan_castle", "Em que ano Tokugawa Ieyasu se tornou xogum?",
                    "Depois da batalha de Sekigahara, em 1600, Tokugawa Ieyasu se tornou xogum em 1603. Começou o período Edo, com uma longa época de paz.",
                    "1603", "1600", "1868", "1993"),
                Q("japan_tea_house", "Por que até os samurais precisavam se abaixar para entrar na casa de chá?",
                    "Muitas casas de chá têm uma porta bem pequena, a nijiriguchi, com uns 66 cm de lado. Todos, até os samurais, precisavam se abaixar.",
                    "A porta, a nijiriguchi, era bem pequena (uns 66 cm)", "O teto era muito baixo", "Era uma regra do xogum", "Para não pisar no jardim"),
                Q("japan_rice", "Quanto era, mais ou menos, um koku de arroz?",
                    "No Japão feudal, a riqueza era medida em koku de arroz. Um koku tinha cerca de 180 litros, mais ou menos o que uma pessoa comia em um ano.",
                    "Cerca de 180 litros, o que uma pessoa comia em um ano", "Um saco de 5 quilos", "Uma tina de saquê", "O arroz de um dia de mercado"),
                Q("japan_zen_garden", "No jardim de pedras do Ryōan-ji, quantas das 15 pedras aparecem ao mesmo tempo, de qualquer ponto da varanda?",
                    "O jardim do Ryōan-ji tem 15 pedras. De qualquer ponto da varanda, no máximo 14 aparecem ao mesmo tempo.",
                    "No máximo 14", "Todas as 15", "Apenas 5", "Apenas 8"),
                Q("japan_storm_island", "Como Susanoo venceu a serpente Yamata no Orochi?",
                    "Em Izumo, Susanoo mandou fazer uma cerca com oito portões e pôr uma tina de saquê forte em cada um. A serpente bebeu, adormeceu e foi vencida.",
                    "Com uma cerca de oito portões e uma tina de saquê em cada um", "Com um exército de samurais", "Chamando uma enchente sobre ela", "Com um espelho que a cegou"),
                Q("japan_storm_island", "Onde Susanoo encontrou a espada Kusanagi?",
                    "Dentro da cauda da serpente, Susanoo encontrou a espada Kusanagi, que depois deu a Amaterasu.",
                    "Dentro da cauda da serpente", "No fundo do mar", "Numa caverna do céu", "Na forja de Izumo"),
            };
        }

        /// <summary>The first answer is the right one; the fight shuffles them. Drawn only after the POI's exploration node is reached.</summary>
        private static BattleQuestion Q(string poi, string question, string explanation, params string[] answers) =>
            new BattleQuestion
            {
                poiId = poi, teachingNode = TeachingNodes[poi],
                question = question, explanation = explanation, answers = answers, correctIndex = 0,
            };
    }
}
