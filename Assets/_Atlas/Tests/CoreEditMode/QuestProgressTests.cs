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
    public void SubQuest_LockedUntilFirstNodeReachable()
    {
        var unreachable = new SubQuestDefinition { id = "line_c", nodeIds = new[] { "c1" } }; // c1 does not exist
        Assert.AreEqual(QuestStageStatus.Locked, QuestProgress.SubQuestStatus(level, state, unreachable));
    }

    [Test]
    public void SubQuest_AvailableWhenFirstNodeIsReachable_ActiveOnceStarted()
    {
        var lineA = quest.subQuests[0];
        Assert.AreEqual(QuestStageStatus.Available, QuestProgress.SubQuestStatus(level, state, lineA));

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
        Assert.AreEqual(QuestStageStatus.Available, QuestProgress.Status(level, state, quest));

        state.Reach(level.FindNode("a1"));
        Assert.AreEqual(QuestStageStatus.Active, QuestProgress.Status(level, state, quest));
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
        CollectionAssert.DoesNotContain(QuestProgress.ActiveQuests(level, state), quest, "Nothing started: Available, not Active.");

        state.Reach(level.FindNode("a1"));
        CollectionAssert.Contains(QuestProgress.ActiveQuests(level, state), quest);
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
    public void Tracker_AnyOrder_ReachingAChildTracksIt()
    {
        state.Reach(level.FindNode("b1")); // line B first

        var view = QuestProgress.Tracker(level, state);
        Assert.AreEqual("line_b", view.Child.id);
        Assert.AreEqual("b2", view.Step.id);

        state.Reach(level.FindNode("a1")); // then line A: the tracker follows the player
        Assert.AreEqual("line_a", QuestProgress.Tracker(level, state).Child.id);
    }

    [Test]
    public void Tracker_FollowsTheLastTouchedChild_AndRastrearWorks()
    {
        state.Reach(level.FindNode("a1"));
        state.Reach(level.FindNode("b1"));
        Assert.AreEqual("line_b", QuestProgress.Tracker(level, state).Child.id, "The tracked CHILD id must resolve, not fall back to line A.");

        state.TrackChild("line_a"); // the log's Rastrear
        Assert.AreEqual("line_a", QuestProgress.Tracker(level, state).Child.id);

        state.TrackChild("line_b");
        state.Reach(level.FindNode("b2")); // the tracked child completes
        Assert.AreEqual("line_a", QuestProgress.Tracker(level, state).Child.id, "Falls back to the remaining active child.");
    }

    [Test]
    public void Tracker_ChooseAPath_WhenSeveralChildrenAreOpenAndNoneStarted()
    {
        var view = QuestProgress.Tracker(level, state);
        Assert.IsNull(view.Child);
        CollectionAssert.AreEquivalent(new[] { "line_a", "line_b" }, view.Choices.ConvertAll(c => c.id));
    }

    [Test]
    public void Tracker_SingleOpenPath_IsTrackedWithoutAChoice()
    {
        level.quests = new[] { new QuestDefinition { id = "one", title = "Uma",
            subQuests = new[] { quest.subQuests[0] } } };
        var view = QuestProgress.Tracker(level, state);
        Assert.AreEqual("line_a", view.Child.id);
        Assert.IsNull(view.Choices);
    }

    [Test]
    public void Tracker_HeaderCountsCompletedChildren_AndFallsBackAfterCompletion()
    {
        state.Reach(level.FindNode("a1"));
        state.Reach(level.FindNode("a2")); // line A complete, tracked child cleared

        var view = QuestProgress.Tracker(level, state);
        Assert.AreEqual(1, view.Done);
        Assert.AreEqual(2, view.Total);
        Assert.AreEqual("line_b", view.Choices == null ? view.Child.id : view.Choices[0].id, "Falls back to the remaining path.");
    }

    [Test]
    public void Tracker_SideQuestHiddenUntilStarted_ThenShownWhenNoMainQuestRemains()
    {
        var side = new QuestDefinition { id = "side", title = "Recado", sideQuest = true,
            subQuests = new[] { new SubQuestDefinition { id = "errand", title = "Entregar", nodeIds = new[] { "s1", "s2" } } } };
        level.nodes = new System.Collections.Generic.List<QuestNodeDefinition>(level.nodes)
        {
            new QuestNodeDefinition { id = "s1", requiredNodes = new[] { "start" } },
            new QuestNodeDefinition { id = "s2", requiredNodes = new[] { "s1" }, objectiveText = "Entregue." },
        }.ToArray();
        level.quests = new[] { quest, side };
        Assert.AreEqual(QuestStageStatus.Available, QuestProgress.Status(level, state, side));

        foreach (var id in new[] { "a1", "a2", "b1", "b2" }) state.Reach(level.FindNode(id));
        Assert.IsNull(QuestProgress.Tracker(level, state), "An unstarted side quest is never shown.");

        state.Reach(level.FindNode("s1"));
        Assert.AreEqual("errand", QuestProgress.Tracker(level, state).Child.id);
    }

    [Test]
    public void TrackChild_RaisesTheEventOnlyWhenItChanges()
    {
        int changes = 0;
        state.TrackedChanged += _ => changes++;
        state.TrackChild("line_a");
        state.TrackChild("line_a");
        Assert.AreEqual(1, changes);
        state.TrackChild(null);
        Assert.AreEqual(1, changes, "An empty id never clears the tracked child.");
    }

    [Test]
    public void Toasts_NewQuest_ObjectiveUpdated_Completed()
    {
        var toasts = new System.Collections.Generic.List<QuestToast>();
        state.Toast += toasts.Add;

        state.Reach(level.FindNode("a1"));
        state.Reach(level.FindNode("a2"));

        Assert.AreEqual(ToastKind.NewQuest, toasts[0].Kind);
        Assert.AreEqual("Linha A", toasts[0].Text);
        Assert.AreEqual(ToastKind.Completed, toasts[1].Kind);
        Assert.AreEqual(2, toasts.Count);
    }

    [Test]
    public void Toasts_MidChildStep_SaysTheNewObjective()
    {
        level.nodes[1].setsFlags = null;
        var mid = new QuestNodeDefinition { id = "a15", requiredNodes = new[] { "a1" }, objectiveText = "Meio." };
        level.nodes = new System.Collections.Generic.List<QuestNodeDefinition>(level.nodes) { mid }.ToArray();
        quest.subQuests[0].nodeIds = new[] { "a1", "a15", "a2" };
        state.Reach(level.FindNode("a1"));
        var toasts = new System.Collections.Generic.List<QuestToast>();
        state.Toast += toasts.Add;

        state.Reach(mid);

        Assert.AreEqual(ToastKind.ObjectiveUpdated, toasts[0].Kind);
        Assert.AreEqual("Faça A2.", toasts[0].Text);
    }

    [Test]
    public void Toasts_FinishingTheLastChild_SaysTheQuestIsComplete()
    {
        var toasts = new System.Collections.Generic.List<QuestToast>();
        state.Toast += toasts.Add;
        foreach (var id in new[] { "a1", "a2", "b1", "b2" }) state.Reach(level.FindNode(id));

        Assert.AreEqual("Os fragmentos", toasts[toasts.Count - 1].Text);
        Assert.AreEqual(ToastKind.Completed, toasts[toasts.Count - 1].Kind);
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
