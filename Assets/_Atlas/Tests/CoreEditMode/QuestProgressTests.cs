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
        state = new QuestState();
        state.Reach(level.nodes[0]); // "start"
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    [Test]
    public void SubQuest_LockedUntilFirstNodeReachable()
    {
        var unreachable = new SubQuestDefinition { id = "line_c", nodeIds = new[] { "c1" } }; // c1 does not exist
        Assert.AreEqual(QuestStageStatus.Locked, QuestProgress.SubQuestStatus(level, state, unreachable));
    }

    [Test]
    public void SubQuest_ActiveOnceFirstNodeIsReachableOrReached()
    {
        var lineA = quest.subQuests[0];
        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.SubQuestStatus(level, state, lineA));

        state.Reach(level.FindNode("a1"));
        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.SubQuestStatus(level, state, lineA));
    }

    [Test]
    public void SubQuest_CompleteOnceAllNodesReached()
    {
        var lineA = quest.subQuests[0];
        state.Reach(level.FindNode("a1"));
        state.Reach(level.FindNode("a2"));
        Assert.AreEqual(QuestStageStatus.Complete, QuestProgress.SubQuestStatus(level, state, lineA));
    }

    [Test]
    public void Quest_ActiveWhileInProgress_CompleteWhenAllSubQuestsComplete()
    {
        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.Status(level, state, quest));

        state.Reach(level.FindNode("a1"));
        state.Reach(level.FindNode("a2"));
        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.Status(level, state, quest), "line_b is still open.");

        state.Reach(level.FindNode("b1"));
        state.Reach(level.FindNode("b2"));
        Assert.AreEqual(QuestStageStatus.Complete, QuestProgress.Status(level, state, quest));
    }

    [Test]
    public void CurrentSubQuestAndNode_TrackProgressInOrder()
    {
        Assert.AreEqual("line_a", QuestProgress.CurrentSubQuest(level, state, quest).id);
        Assert.AreEqual("a1", QuestProgress.CurrentNode(level, state, quest.subQuests[0]).id);

        state.Reach(level.FindNode("a1"));
        Assert.AreEqual("a2", QuestProgress.CurrentNode(level, state, quest.subQuests[0]).id);

        state.Reach(level.FindNode("a2"));
        Assert.IsNull(QuestProgress.CurrentNode(level, state, quest.subQuests[0]));
        Assert.AreEqual("line_b", QuestProgress.CurrentSubQuest(level, state, quest).id);

        state.Reach(level.FindNode("b1"));
        state.Reach(level.FindNode("b2"));
        Assert.AreEqual("line_b", QuestProgress.CurrentSubQuest(level, state, quest).id, "Falls back to the last subquest once all are complete.");
    }

    [Test]
    public void ActiveQuests_ExcludesLockedAndCompleteQuests()
    {
        CollectionAssert.Contains(QuestProgress.ActiveQuests(level, state), quest);

        state.Reach(level.FindNode("a1"));
        state.Reach(level.FindNode("a2"));
        state.Reach(level.FindNode("b1"));
        state.Reach(level.FindNode("b2"));
        CollectionAssert.DoesNotContain(QuestProgress.ActiveQuests(level, state), quest);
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
    public void Tracked_FallsBackToFirstActiveQuest_WhenNothingIsTracked()
    {
        var (questA, _) = SplitIntoTwoQuests();
        Assert.IsNull(state.TrackedQuestId);
        Assert.AreEqual(questA, QuestProgress.Tracked(level, state));
    }

    [Test]
    public void Tracked_FollowsTrackQuest()
    {
        var (_, questB) = SplitIntoTwoQuests();
        state.TrackQuest("quest_b");
        Assert.AreEqual(questB, QuestProgress.Tracked(level, state));
    }

    [Test]
    public void Tracked_FallsBackToAnotherActiveQuest_WhenTheTrackedOneCompletes()
    {
        var (questA, _) = SplitIntoTwoQuests();
        state.TrackQuest("quest_b");

        state.Reach(level.FindNode("b1"));
        state.Reach(level.FindNode("b2"));
        Assert.AreEqual(questA, QuestProgress.Tracked(level, state));
    }

    [Test]
    public void Tracked_IsNullWhenNoQuestIsActive()
    {
        SplitIntoTwoQuests();
        foreach (var id in new[] { "a1", "a2", "b1", "b2" }) state.Reach(level.FindNode(id));
        Assert.IsNull(QuestProgress.Tracked(level, state));
    }

    [Test]
    public void TrackQuest_RaisesTheEventOnlyWhenTheQuestChanges()
    {
        int changes = 0;
        state.TrackedQuestChanged += _ => changes++;

        state.TrackQuest("fragments");
        state.TrackQuest("fragments");
        Assert.AreEqual(1, changes);
        Assert.AreEqual("fragments", state.TrackedQuestId);

        state.TrackQuest(null);
        Assert.AreEqual(1, changes, "An empty id never clears the tracked quest.");
    }

    [Test]
    public void QuestContaining_FindsTheQuestThatOwnsANode()
    {
        var (_, questB) = SplitIntoTwoQuests();
        Assert.AreEqual(questB, QuestProgress.QuestContaining(level, "b2"));
        Assert.IsNull(QuestProgress.QuestContaining(level, "start"));
        Assert.IsNull(QuestProgress.QuestContaining(level, null));
    }

    [Test]
    public void ReachNodesTriggeredBy_ReturnsTheNodesItReached()
    {
        level.nodes[1].triggerPoiId = "poi_a"; // a1
        level.nodes[2].triggerPoiId = "poi_a"; // a2, chained behind a1

        var reached = state.ReachNodesTriggeredBy(level, "poi_a");

        CollectionAssert.AreEqual(new[] { "a1", "a2" }, reached);
        CollectionAssert.IsEmpty(state.ReachNodesTriggeredBy(level, "poi_a"));
    }
}
