using System;
using UnityEngine;

namespace Atlas.Core
{
    // Serialized as an int: only ever append.
    public enum BossMoveVisual { Strike, Wall, Lament, Flood, Storm, Gale, Serpent, Bolt, Thunder, Judgement, Night, ClearThunder }
    public enum BattleItemEffect { Heal, Shield, Boost }
    // Guard: an ally steps in and the next boss hit is absorbed (Greece's phalanx companion).
    public enum MemoryBonus { None, ExtraPower, Heal, Assist, Guard }

    [Serializable]
    public sealed class BossMove
    {
        [Tooltip("PT-BR name shown in the move banner.")]
        public string name;
        [Tooltip("What the boss says while using it (PT-BR). Empty = no line.")]
        [TextArea(1, 3)] public string line;
        [Min(0)] public int minDamage = 6;
        [Min(0)] public int maxDamage = 10;
        [Tooltip("Share of the player's next hit the boss blocks (0 = none).")]
        [Range(0, 100)] public int guardPercent;
        public BossMoveVisual visual;
        [Tooltip("Relative chance among the phase's moves.")]
        [Min(0f)] public float weight = 1f;
    }

    [Serializable]
    public sealed class BossPhase
    {
        public string name;
        [Tooltip("The phase starts when the boss bar drops to this share (1 = start of the fight).")]
        [Range(0f, 1f)] public float startsAt = 1f;
        [Tooltip("Questions asked right before this phase starts (ignored for the first phase).")]
        [Min(0)] public int questionCount = 2;
        [Tooltip("Boss line that opens the questions (PT-BR).")]
        [TextArea(1, 3)] public string quizLine;
        [Tooltip("Boss line when the phase starts (PT-BR).")]
        [TextArea(1, 3)] public string openingLine;
        public Color auraColor = new Color(1f, 0.78f, 0.4f);
        public BossMove[] moves = Array.Empty<BossMove>();
    }

    /// <summary>"Lembrar": a quest reward (a fragment) used once per fight. A quest flag can change it.</summary>
    [Serializable]
    public sealed class BattleMemory
    {
        [Tooltip("Quest item that unlocks it (QuestState.items), e.g. fragment_a.")]
        public string itemId;
        public string displayName;
        [TextArea(1, 3)] public string description;
        [Min(0)] public int power = 40;
        [Tooltip("Quest flag that changes this memory. While the flag is unset, the base power is used.")]
        public string flag;
        public MemoryBonus bonusIfFlagTrue;
        [Min(0)] public int bonusAmount;
        [TextArea(1, 2)] public string bonusLine;
        [Tooltip("Power when the flag is false (the player took the other side of the decision).")]
        [Min(0)] public int powerIfFlagFalse = 40;
        [Tooltip("Damage the boss deals back right away when the flag is false (0 = none).")]
        [Min(0)] public int counterDamageIfFlagFalse;
        [TextArea(1, 2)] public string counterLine;
    }

    /// <summary>Optional side-quest consumable, used once per fight.</summary>
    [Serializable]
    public sealed class BattleItem
    {
        [Tooltip("Quest item id (QuestState.items), e.g. item.dates.")]
        public string itemId;
        public string displayName;
        [TextArea(1, 3)] public string description;
        public BattleItemEffect effect;
        [Tooltip("Heal: Determinação restored. Boost: power added to the next Lembrar. Shield: unused.")]
        [Min(0)] public int amount;
    }

    [Serializable]
    public sealed class BattleQuestion
    {
        [TextArea(2, 4)] public string question;
        [Tooltip("Shown in a shuffled order.")]
        public string[] answers = new string[4];
        [Min(0)] public int correctIndex;
        [Tooltip("Navin's explanation after the answer (PT-BR). Must come from the POI facts.")]
        [TextArea(2, 4)] public string explanation;
        [Tooltip("POI the question is about. Questions about places the player visited are asked first.")]
        public string poiId;
        [Tooltip("Quest node that teaches the answer (e.g. a lore node). The question is only drawn once it is reached. Empty: always eligible.")]
        public string teachingNode;

        public bool IsValid => !string.IsNullOrWhiteSpace(question) && answers != null && answers.Length >= 2
            && correctIndex >= 0 && correctIndex < answers.Length;
    }

    /// <summary>
    /// Content of one boss fight (the "memory duel"): bars, phases, moves, memories, items and quiz questions.
    /// Rules live in BattleModel; the scene side is Atlas.Battle.BattleController.
    /// </summary>
    [CreateAssetMenu(menuName = "Atlas/Battle Definition", fileName = "BattleDefinition")]
    public sealed class BattleDefinition : ScriptableObject
    {
        [Header("Boss")]
        public string bossName = "Gilgamesh";
        public string bossTitle = "Rei de Uruk";
        public string bossBarLabel = "Medo";
        [Min(1)] public int bossMax = 240;

        [Header("Player")]
        public string playerBarLabel = "Determinação";
        [Min(1)] public int playerMax = 100;
        public string attackName = "Atacar";
        [TextArea(1, 3)] public string attackDescription;
        [Min(0)] public int attackMin = 14;
        [Min(0)] public int attackMax = 18;
        public string memoryCommandName = "Lembrar";
        [TextArea(1, 3)] public string memoryCommandDescription;
        public string itemCommandName = "Itens";
        [TextArea(1, 3)] public string itemCommandDescription;

        [Header("Questions")]
        [Tooltip("Damage of each right answer.")]
        [Min(0)] public int correctAnswerDamage = 30;
        [Tooltip("Determinação restored by each right answer.")]
        [Min(0)] public int correctAnswerHeal = 10;
        [Tooltip("When the boss bar empties, one last question decides the fight.")]
        public bool finalQuestion = true;
        [Tooltip("Share of the boss bar restored after a wrong final answer.")]
        [Range(0f, 1f)] public float wrongFinalRecovery = 0.15f;
        [TextArea(1, 3)] public string finalQuestionLine;
        [Tooltip("Boss reaction to a right answer.")]
        [TextArea(1, 2)] public string correctLine;
        [Tooltip("Boss reaction to a wrong answer.")]
        [TextArea(1, 2)] public string wrongLine;

        [Header("Lines")]
        [TextArea(1, 3)] public string introLine;
        [TextArea(1, 3)] public string victoryLine;
        [TextArea(1, 3)] public string navigatorVictoryLine;
        [TextArea(1, 3)] public string defeatLine;
        [TextArea(1, 3)] public string navigatorDefeatLine;
        [Tooltip("Navin, the first time the player uses the plain attack in a fight (e.g. memory beats force).")]
        [TextArea(1, 3)] public string firstAttackNavigatorLine;
        [Tooltip("Navin, when the player tries the duel again after a defeat; replaces the opening explanation.")]
        [TextArea(1, 3)] public string retryNavigatorLine;
        [Tooltip("Navin, opening the first attempt: what the bars mean and how to win (PT-BR).")]
        [TextArea(1, 3)] public string tutorialNavigatorLine = "A barra lá em cima é o Medo dele. Atacar tira pouco; lembrar o que você viveu em Uruk tira muito. E quando ele fraquejar, vai te testar com perguntas.";
        [Tooltip("Shown under Lembrar while the player owns no memory (PT-BR).")]
        [TextArea(1, 2)] public string noMemoriesHint = "Recupere os fragmentos nas quests de Uruk.";
        [Tooltip("Navin, after a wrong answer lets the boss recover part of its bar (PT-BR).")]
        [TextArea(1, 2)] public string bossRecoveredNavigatorLine = "Ele se recuperou um pouco. Continue lembrando de Uruk, você está perto!";

        [Header("Status lines")]
        [Tooltip("Status line while the next boss hit will be absorbed (PT-BR).")]
        public string shieldStatus = "Tijolo: bloqueia o próximo golpe";
        [Tooltip("Status line while a Boost waits for the next Lembrar; {0} = the bonus (PT-BR).")]
        public string boostStatus = "Selo: +{0} no próximo Lembrar";

        [Header("Content")]
        public BossPhase[] phases = Array.Empty<BossPhase>();
        public BattleMemory[] memories = Array.Empty<BattleMemory>();
        public BattleItem[] items = Array.Empty<BattleItem>();
        public BattleQuestion[] questions = Array.Empty<BattleQuestion>();
    }
}
