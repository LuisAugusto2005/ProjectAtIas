using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

public class QuestProgressTests
{
    private LevelDefinition level;
    private QuestState state;
    private QuestDefinition quest;

    [SetUp]
    public void SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "start", title = "Início" },
            new QuestNodeDefinition { id = "a1", title = "A1", requiredNodes = new[] { "start" }, objectiveText = "Faça A1." },
            new QuestNodeDefinition { id = "a2", title = "A2", requiredNodes = new[] { "a1" }, objectiveText = "Faça A2." },
            new QuestNodeDefinition { id = "b1", title = "B1", requiredNodes = new[] { "start" }, objectiveText = "Faça B1." },
            new QuestNodeDefinition { id = "b2", title = "B2", requiredNodes = new[] { "b1" }, objectiveText = "Faça B2." },
        };
        quest = new QuestDefinition
        {
            id = "fragments",
            title = "Os fragmentos",
            subQuests = new[]
            {
                new SubQuestDefinition { id = "line_a", title = "Linha A", nodeIds = new[] { "a1", "a2" } },
                new SubQuestDefinition { id = "line_b", title = "Linha B", nodeIds = new[] { "b1", "b2" } },
            }
        };
        level.quests = new[] { quest };
        state = new QuestState { Level = level };
        state.Reach(level.nodes[0]); // "start"
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    [Test]
    public void SubQuest_AvailableWhenFirstNodeIsReachable_ActiveOnceStarted()
    {
        var lineA = quest.subQuests[0];
        Assert.AreEqual(QuestStageStatus.Available, QuestProgress.SubQuestStatus(level, state, lineA));

        state.Reach(level.FindNode("a1"));
        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.SubQuestStatus(level, state, lineA));
    }

    [Test]
    public void Quest_ActiveWhileInProgress_CompleteWhenAllSubQuestsComplete()
    {
        Assert.AreEqual(QuestStageStatus.Available, QuestProgress.Status(level, state, quest));

        state.Reach(level.FindNode("a1"));
        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.Status(level, state, quest));
        state.Reach(level.FindNode("a2"));
        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.Status(level, state, quest), "line_b is still open.");

        state.Reach(level.FindNode("b1"));
        state.Reach(level.FindNode("b2"));
        Assert.AreEqual(QuestStageStatus.Complete, QuestProgress.Status(level, state, quest));
    }

    // ---------- tracked quest ----------

    /// <summary>Splits the fixture into two one-line quests, so tracking has something to choose from.</summary>
    private (QuestDefinition a, QuestDefinition b) SplitIntoTwoQuests()
    {
        var questA = new QuestDefinition
        {
            id = "quest_a",
            title = "Quest A",
            subQuests = new[] { new SubQuestDefinition { id = "line_a", title = "Linha A", nodeIds = new[] { "a1", "a2" } } }
        };
        var questB = new QuestDefinition
        {
            id = "quest_b",
            title = "Quest B",
            subQuests = new[] { new SubQuestDefinition { id = "line_b", title = "Linha B", nodeIds = new[] { "b1", "b2" } } }
        };
        level.quests = new[] { questA, questB };
        return (questA, questB);
    }

    [Test]
    public void Tracker_ChooseAPath_WhenSeveralChildrenAreOpenAndNoneStarted()
    {
        var view = QuestProgress.Tracker(level, state);
        Assert.IsNull(view.Child);
        CollectionAssert.AreEquivalent(new[] { "line_a", "line_b" }, view.Choices.ConvertAll(c => c.id));
    }

}
