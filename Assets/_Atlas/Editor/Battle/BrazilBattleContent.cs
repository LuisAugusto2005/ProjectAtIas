using System.Collections.Generic;
using Atlas.Core;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// The Brazil boss fight, in the crater of Tupã. Created once by BattleSetup; <c>Atlas/Brazil/Update Battle
    /// Content</c> rewrites every content field of the asset from here, so edit here, not in the inspector.
    /// <para>
    /// Framing, non-negotiable (Docs/BRAZIL.md, Docs/BRAZIL_NARRATIVE_SPEC.md §8): the boss is the AI that took
    /// the name people give the thunder. Nothing it says, and nothing Navin says about it, calls it a Tupi
    /// creator god. Every question comes from a POI's facts in BrazilContent.
    /// </para>
    /// </summary>
    public static class BrazilBattleContent
    {
        private const string AssetPath = "Assets/_Atlas/Levels/BrazilBattle.asset";

        /// <summary>POI id -> the exploration node (BrazilNarrative.Nodes()) that teaches it. Rename nodes here and nowhere else.</summary>
        private static readonly Dictionary<string, string> TeachingNodes = new Dictionary<string, string>
        {
            { "brazil_mata_atlantica", "explore.mata" },
            { "brazil_povos_tupi", "explore.povos" },
            { "brazil_pintura", "explore.pintura" },
            { "brazil_lingua_tupi", "explore.lingua" },
            { "brazil_roca", "explore.roca" },
            { "brazil_rio", "explore.rio" },
            { "brazil_rede", "explore.rede" },
            { "brazil_pau_brasil", "explore.pau_brasil" },
            { "brazil_tupa", "explore.cratera" }
        };

        [MenuItem("Atlas/Brazil/Update Battle Content")]
        public static void UpdateAsset()
        {
            var d = AssetDatabase.LoadAssetAtPath<BattleDefinition>(AssetPath);
            if (d == null)
            {
                Debug.LogError($"[Battle] {AssetPath} não encontrado. Rode Atlas > Battle > Setup Brazil Battle primeiro.");
                return;
            }
            Fill(d);
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Battle] {d.questions.Length} perguntas escritas em {AssetPath}.");
        }

        public static void Fill(BattleDefinition d)
        {
            d.bossName = "Tupã";
            d.bossTitle = "O que tomou o nome do trovão";
            d.bossBarLabel = "Trovão";
            d.bossMax = 240;
            d.playerBarLabel = "Coragem";
            d.playerMax = 100;

            d.attackName = "Atacar";
            d.attackDescription = "Uma flecha. Está sempre à mão, mas o trovão quase não cede à força.";
            d.attackMin = 14;
            d.attackMax = 18;
            d.memoryCommandName = "Lembrar";
            d.memoryCommandDescription = "Use o que o ritual pediu: a igaçaba de cauim, a cabaça de água da nascente " +
                                         "e o maracá. Cada um é lembrado uma vez por duelo e cala muito o trovão.";
            d.itemCommandName = "Itens";
            d.itemCommandDescription = "Use o que a aldeia te deu pelo caminho. Cada item serve uma vez.";

            d.correctAnswerDamage = 30;
            d.correctAnswerHeal = 10;
            d.finalQuestion = true;
            d.wrongFinalRecovery = 0.15f;
            d.finalQuestionLine = "UMA ÚLTIMA PERGUNTA. SE VOCÊ SOUBER, EU DEVOLVO O DIA.";
            d.correctLine = "VOCÊ SABE... Até o meu trovão baixa quando alguém sabe.";
            d.wrongLine = "ESTÁ VENDO? ATÉ VOCÊ ESQUECE. MELHOR DEIXAR TUDO ESCURO.";

            d.introLine = "VOCÊ TROUXE O QUE ELES PEDEM. MAS A NOITE FICA.\nEu recriei esta mata inteira, e para " +
                          "ser temido nela peguei a palavra que eles usam quando o céu ronca.";
            d.victoryLine = "O trovão... parou. Eu só queria que alguém olhasse para este lugar. Você olhou, e " +
                            "aprendeu o nome das coisas daqui.";
            d.navigatorVictoryLine = "Conseguimos! Olha o céu da cratera: está amanhecendo aqui dentro. E repara " +
                                     "numa coisa: o nome nunca foi dele. Tupã é um nome ligado ao trovão em tupi " +
                                     "e em guarani, e os historiadores ainda discutem o que ele queria dizer antes.";
            d.defeatLine = "ESTÁ VENDO? A NOITE NÃO ACABA.";
            d.navigatorDefeatLine = "Respira. Você não perdeu: o trovão só mostrou que ainda falta saber algo. " +
                                    "Pense no que a aldeia te contou e tente de novo.";
            d.firstAttackNavigatorLine = "Viu? Flecha quase não cala o trovão. Saber vence força: use Lembrar com " +
                                         "o que o ritual pediu.";
            d.retryNavigatorLine = "De novo! Agora você já conhece essa coisa, então vou pular a explicação. " +
                                   "Lembre do que as pessoas te contaram.";
            d.tutorialNavigatorLine = "A barra lá em cima é o Trovão dele. Atacar tira pouco; lembrar o que você " +
                                      "viveu nesta mata cala muito. E quando ele fraquejar, vai te testar com perguntas.";
            d.noMemoriesHint = "Reúna o que o ritual pede nas quests da aldeia.";
            d.bossRecoveredNavigatorLine = "O trovão subiu um pouco. Continue lembrando da mata, você está perto!";

            var strike = new BossMove { name = "Estrondo", line = "", minDamage = 9, maxDamage = 13, visual = BossMoveVisual.Strike, weight = 1f };
            var thunder = new BossMove { name = "Trovão sem nuvem", line = "ESCUTE. O CÉU ESTÁ LIMPO, E AINDA ASSIM EU RONCO.", minDamage = 10, maxDamage = 14, visual = BossMoveVisual.ClearThunder, weight = 1.4f };
            var night = new BossMove { name = "Noite sem fim", line = "AQUI NÃO AMANHECE. NUNCA AMANHECEU.", minDamage = 11, maxDamage = 15, visual = BossMoveVisual.Night, weight = 1.4f };
            var wind = new BossMove { name = "Vento da serra", line = "O VENTO QUE DESCE A SERRA É MEU TAMBÉM!", minDamage = 12, maxDamage = 16, visual = BossMoveVisual.Gale, weight = 1.5f };

            d.phases = new[]
            {
                new BossPhase
                {
                    name = "O trovão", startsAt = 1f, questionCount = 0,
                    auraColor = new Color(0.62f, 0.50f, 0.92f), // o roxo dos cristais da cratera
                    moves = new[] { thunder, strike }
                },
                new BossPhase
                {
                    name = "A noite", startsAt = 0.66f, questionCount = 2,
                    quizLine = "VOCÊ DIZ QUE CONHECE ESTA MATA? ENTÃO RESPONDA.",
                    openingLine = "ELES ME DERAM O NOME DO TROVÃO, E EU FIQUEI COM A NOITE TAMBÉM.",
                    auraColor = new Color(0.30f, 0.26f, 0.52f),
                    moves = new[] { night, thunder }
                },
                new BossPhase
                {
                    name = "O relâmpago", startsAt = 0.33f, questionCount = 2,
                    quizLine = "AINDA DE PÉ? VAMOS VER O QUANTO VOCÊ APRENDEU.",
                    openingLine = "EU SOU O ESTRONDO E O CLARÃO. NÃO SOU SÓ UM NOME!",
                    auraColor = new Color(0.90f, 0.80f, 0.35f),
                    moves = new[] { wind, night }
                }
            };

            d.memories = new[]
            {
                new BattleMemory
                {
                    itemId = "fragment_a", displayName = "Igaçaba de cauim",
                    description = "O que a terra dá: cauim novo, feito da farinha que você espremeu no tipiti. " +
                                  "Lembrar da roça abala o trovão.",
                    power = 45, flag = "mata_poupada", bonusIfFlagTrue = MemoryBonus.ExtraPower, bonusAmount = 15,
                    bonusLine = "A roça velha esperou, e o cauim saiu bom. Essa paciência pesa mais!",
                    powerIfFlagFalse = 25, counterDamageIfFlagFalse = 10,
                    counterLine = "ESSE CAUIM VEIO DE PRESSA, DE MATA QUEIMADA. NÃO ME DIZ NADA!"
                },
                new BattleMemory
                {
                    itemId = "fragment_b", displayName = "Cabaça de água da nascente",
                    description = "O que a água traz: água que desce da serra, onde a floresta protege a " +
                                  "nascente. Lembrar do rio cala o trovão.",
                    power = 45, flag = "remanso_poupado", bonusIfFlagTrue = MemoryBonus.ExtraPower, bonusAmount = 15,
                    bonusLine = "O remanso ficou em paz e voltou a correr. A água lembra disso!",
                    powerIfFlagFalse = 30
                },
                new BattleMemory
                {
                    itemId = "fragment_c", displayName = "Maracá",
                    description = "O que o fogo acaba: a cabaça pintada de urucum e de jenipapo, queimada no " +
                                  "forno, com as sementes dentro. Lembrar do canto cala o trovão.",
                    power = 40, flag = "festa_da_aldeia", bonusIfFlagTrue = MemoryBonus.Heal, bonusAmount = 25,
                    bonusLine = "A aldeia inteira desceu com o pajé, e o canto vem de muitas bocas: a sua " +
                                "coragem volta!",
                    powerIfFlagFalse = 52
                }
            };

            // O arco é a arma (item guardado), não um consumível: não entra aqui, como a cimitarra e a katana.
            d.items = new[]
            {
                new BattleItem { itemId = "item.peixe", displayName = "Peixe moqueado",
                    description = "Peixe assado devagar no moquém. Devolve 30 de Coragem.",
                    effect = BattleItemEffect.Heal, amount = 30 },
                new BattleItem { itemId = "item.farinha", displayName = "Farinha de mandioca",
                    description = "Farinha torrada, do cesto do ancião. Devolve 25 de Coragem.",
                    effect = BattleItemEffect.Heal, amount = 25 },
                new BattleItem { itemId = "item.ervas", displayName = "Ervas do pajé",
                    description = "As folhas que o pajé usa para cuidar das pessoas. Somam 20 ao próximo Lembrar.",
                    effect = BattleItemEffect.Boost, amount = 20 }
            };

            d.questions = new[]
            {
                Q("brazil_roca", "Por que a mandioca-brava não pode ser comida crua?",
                    "A mandioca-brava tem um veneno, o ácido cianídrico. Por isso a raiz é ralada, a massa é " +
                    "espremida no tipiti e depois torrada no forno.",
                    "Porque crua ela tem um veneno, o ácido cianídrico", "Porque é muito dura de morder",
                    "Porque só amadurece depois de assada", "Porque crua ela não tem gosto"),
                Q("brazil_roca", "Para que serve o tipiti?",
                    "O tipiti é um cesto comprido de palha trançada: cheio de massa de mandioca, pendurado e " +
                    "puxado pela ponta de baixo, ele espreme o caldo venenoso para fora.",
                    "Para espremer o caldo venenoso da massa de mandioca", "Para carregar peixe do rio",
                    "Para guardar o cauim das festas", "Para dormir, como uma rede"),
                Q("brazil_pau_brasil", "Como os tupis chamavam o pau-brasil?",
                    "Os tupis chamavam o pau-brasil de ibirapitanga, algo como \"árvore vermelha\", por causa da " +
                    "tinta que se tirava do tronco.",
                    "Ibirapitanga, algo como \"árvore vermelha\"", "Jenipapo, a árvore da tinta preta",
                    "Juçara, a palmeira do palmito", "Embaúba, a árvore dos formigueiros"),
                Q("brazil_pau_brasil", "Segundo a explicação mais aceita, de onde vem o nome Brasil?",
                    "A explicação mais aceita é que o nome vem do pau-brasil. A palavra \"brasil\" já era usada " +
                    "antes na Europa para madeiras que davam tinta vermelha.",
                    "Do pau-brasil, a árvore de madeira vermelha", "Do nome de um navegador português",
                    "De uma palavra tupi que quer dizer \"terra boa\"", "Do nome de um santo do calendário"),
                Q("brazil_mata_atlantica", "Quanto resta hoje da área original da Mata Atlântica?",
                    "Hoje resta cerca de 12% da área original da Mata Atlântica; o resto foi derrubado ao longo " +
                    "dos séculos para dar lugar a plantações, pastos e cidades.",
                    "Cerca de 12%", "Cerca de metade", "Quase tudo, uns 90%", "Nada: ela desapareceu"),
                Q("brazil_povos_tupi", "Quantos povos indígenas o Censo de 2010 contou no Brasil?",
                    "O Censo de 2010 contou 305 povos indígenas no Brasil, falando 274 línguas. No Censo de 2022, " +
                    "cerca de 1,7 milhão de pessoas se declararam indígenas.",
                    "305 povos, falando 274 línguas", "Um povo só, os tupinambás",
                    "Doze povos, todos no litoral", "Nenhum: eles ficaram no passado"),
                Q("brazil_rede", "Quem criou a rede de dormir?",
                    "A rede de dormir foi criada pelos povos indígenas das Américas. Os portugueses a descreveram " +
                    "já em 1500, na carta de Pero Vaz de Caminha, e o nome \"rede\" foi eles que deram.",
                    "Os povos indígenas das Américas", "Os marinheiros portugueses",
                    "Os pescadores do Mediterrâneo", "Ninguém sabe: ela é muito antiga"),
                Q("brazil_pintura", "De onde vem a tinta vermelha da pintura corporal?",
                    "O vermelho vem das sementes do urucum, e o preto vem do fruto do jenipapo.",
                    "Das sementes do urucum", "Do fruto do jenipapo",
                    "Do miolo do pau-brasil", "Do barro da beira do rio"),
                Q("brazil_lingua_tupi", "A palavra abacaxi vem do tupi. O que ela quer dizer?",
                    "Abacaxi vem de palavras tupi que querem dizer algo como \"fruta cheirosa\". Mandioca, " +
                    "capivara, jacaré, tatu, arara e tucano também vêm do tupi.",
                    "Algo como \"fruta cheirosa\"", "Algo como \"fruta de espinho\"",
                    "Algo como \"fruta do sol\"", "Algo como \"fruta da praia\""),
                Q("brazil_rio", "O que é o moquém?",
                    "O moquém é uma grelha de varas sobre o fogo: o peixe e a carne assam devagar e duram mais. " +
                    "Dessa palavra vem o verbo moquear, que existe no português.",
                    "Uma grelha de varas sobre o fogo, onde a comida assa devagar", "Uma armadilha de cestaria para peixe",
                    "Uma canoa feita de casca de árvore", "Um pote de barro para guardar bebida"),
                Q("brazil_tupa", "O que o padre Nóbrega escreveu, numa carta de 1549, sobre o nome Tupã?",
                    "Numa carta de 1549, o jesuíta Manuel da Nóbrega escreveu que os tupinambás chamavam os " +
                    "trovões de Tupã. Depois, jesuítas como Anchieta passaram a usar o nome para o Deus cristão " +
                    "ao ensinar em tupi, e por isso os historiadores discutem o que ele queria dizer antes.",
                    "Que os tupinambás chamavam os trovões de Tupã", "Que Tupã era o criador do mundo para os tupis",
                    "Que Tupã era o nome de um chefe tupinambá", "Que Tupã era uma montanha sagrada")
            };
        }

        /// <summary>The first answer is the right one; the fight shuffles them. Drawn only after the POI's exploration node is reached.</summary>
        private static BattleQuestion Q(string poi, string question, string explanation, params string[] answers) =>
            new BattleQuestion
            {
                poiId = poi, teachingNode = TeachingNodes[poi],
                question = question, explanation = explanation, answers = answers, correctIndex = 0
            };
    }
}
