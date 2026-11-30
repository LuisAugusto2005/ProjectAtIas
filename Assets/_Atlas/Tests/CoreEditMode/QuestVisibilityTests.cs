using System.Linq;
using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// A quest can be real and still be none of the player's business yet. "Enfrentar Gilgamesh" exists
/// from the first minute, but naming it before the player has learned anything would answer the
/// question the level is asking. <c>showWhenNodes</c> holds it back — and lets it through the moment
/// the player is inside the king's house, which is the one case the node list cannot express,
/// because the conditions are ANDed and "three done OR already inside" is an OR.
/// </summary>
public class QuestVisibilityTests
{
    private LevelDefinition level;
    private QuestState state;
    private QuestDefinition knowledge, duel;

    [SetUp]
    public void SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "start", title = "Início" },
            new QuestNodeDefinition { id = "learn_a", title = "A", requiredNodes = new[] { "start" }, objectiveText = "Aprenda A." },
            new QuestNodeDefinition { id = "learn_b", title = "B", requiredNodes = new[] { "start" }, objectiveText = "Aprenda B." },
            new QuestNodeDefinition { id = "gate", title = "Portão", requiredNodes = new[] { "start" }, objectiveText = "Volte ao porteiro." },
            new QuestNodeDefinition { id = "fight", title = "Duelo", requiredNodes = new[] { "gate" }, objectiveText = "Vença o duelo." },
            new QuestNodeDefinition { id = "ending", title = "Fim", requiredNodes = new[] { "fight" }, objectiveText = "Suba o zigurate." },
        };
        knowledge = new QuestDefinition
        {
            id = "knowledge", title = "Adquirir conhecimento",
            subQuests = new[]
            {
                new SubQuestDefinition { id = "a", title = "A", nodeIds = new[] { "learn_a" } },
                new SubQuestDefinition { id = "b", title = "B", nodeIds = new[] { "learn_b" } },
            }
        };
        duel = new QuestDefinition
        {
            id = "duel", title = "Enfrentar Gilgamesh",
            showWhenNodes = new[] { "learn_a", "learn_b" },
            subQuests = new[]
            {
                new SubQuestDefinition { id = "entry", title = "Entrar", nodeIds = new[] { "gate" } },
                new SubQuestDefinition { id = "fight", title = "O duelo", nodeIds = new[] { "fight", "ending" } },
            }
        };
        level.quests = new[] { knowledge, duel };
        state = new QuestState { Level = level };
        state.Reach(level.nodes[0]);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    [Test]
    public void WithNothingLearned_TheDuelIsNotListed_AndTheTrackerShowsTheKnowledge()
    {
        Assert.AreEqual(QuestStageStatus.Available, QuestProgress.Status(level, state, duel),
            "O duelo está disponível de verdade: o porteiro abre com um aprendizado só.");
        Assert.IsFalse(QuestProgress.IsListed(level, state, duel),
            "Disponível não é motivo para aparecer: o jogador ainda não sabe nada.");

        Assert.AreEqual("knowledge", QuestProgress.Tracker(level, state).Quest.id,
            "O rastreador tem de parar na missão que o jogador pode fazer agora.");
        Assert.That(ProgressSummary.ActiveObjectives(level, state).Select(n => n.id),
            Has.No.Member("gate"), "O Navin não anuncia a porta antes de o jogador ter o que mostrar.");
    }

    [Test]
    public void OnceEverythingIsLearned_TheDuelIsListed()
    {
        state.Reach(level.FindNode("learn_a"));
        Assert.IsFalse(QuestProgress.IsListed(level, state, duel), "Com um aprendizado ainda não.");

        state.Reach(level.FindNode("learn_b"));
        Assert.IsTrue(QuestProgress.IsListed(level, state, duel),
            "Com tudo aprendido não há mais o que esconder: a missão é o próximo passo.");
        Assert.That(ProgressSummary.ActiveObjectives(level, state).Select(n => n.id), Has.Member("gate"));
    }

    [Test]
    public void InsideTheHouse_TheDuelIsListed_EvenWithTheKnowledgeUnfinished()
    {
        state.Reach(level.FindNode("learn_a"));
        state.Reach(level.FindNode("gate")); // o porteiro abriu com um aprendizado só

        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.Status(level, state, duel));
        Assert.IsTrue(QuestProgress.IsListed(level, state, duel),
            "Já em andamento, a missão aparece: esconder do jogador a missão em que ele está é mentira.");

        // O rastreador continua na missão de cima enquanto ela tem passo aberto — entrar com um
        // aprendizado só não apaga os outros dois. O duelo está no log, e assume o rastreador no
        // passo seguinte dele (o pátio).
        Assert.AreEqual("knowledge", QuestProgress.Tracker(level, state).Quest.id);
        state.Reach(level.FindNode("fight"));
        Assert.AreEqual("duel", QuestProgress.Tracker(level, state).Quest.id,
            "Ao dar um passo do duelo, o rastreador vai com ele.");
    }

    [Test]
    public void AQuestWithoutTheField_IsAlwaysListed()
    {
        Assert.IsTrue(QuestProgress.IsListed(level, state, knowledge),
            "Campo vazio é 'sem restrição', que é como toda missão salva antes dele carrega.");
    }
}
