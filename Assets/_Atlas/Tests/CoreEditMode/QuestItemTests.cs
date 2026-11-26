using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// The item model: an objective item is kept for good, a mission item is carried ONE at a time and
/// given back when its mission ends, and the prompt never sees a raw id.
/// </summary>
public class QuestItemTests
{
    private LevelDefinition level;
    private QuestState state;

    [SetUp]
    public void SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "start", title = "Início" },
            new QuestNodeDefinition { id = "line_a.contact", title = "Escriba", requiredNodes = new[] { "start" },
                grantsItems = new[] { "item.stylus" } },
            new QuestNodeDefinition { id = "line_a.complete", title = "Fragmento da escrita",
                requiredNodes = new[] { "line_a.contact" },
                grantsItems = new[] { "fragment_a" }, removesItems = new[] { "item.stylus" } },
            new QuestNodeDefinition { id = "line_c.contact", title = "Sacerdote", requiredNodes = new[] { "start" },
                grantsItems = new[] { "item.eanna_ember" } },
            // Hands off, hands on, in one node: the removal must land before the grant.
            new QuestNodeDefinition { id = "handoff", title = "Troca", requiredNodes = new[] { "start" },
                removesItems = new[] { "item.stylus" }, grantsItems = new[] { "item.eanna_ember" } },
        };
        level.keyItems = new[]
        {
            new KeyItem { id = "fragment_a", displayName = "Fragmento da Escrita" },
            new KeyItem { id = "fragment_b", displayName = "Fragmento da Cevada" },
            new KeyItem { id = "item.stylus", displayName = "Estilete de junco", missionItem = true },
            new KeyItem { id = "item.eanna_ember", displayName = "Brasa do Eanna", missionItem = true },
            new KeyItem { id = "item.dates", displayName = "Tâmaras", keptItem = true },
        };
        state = new QuestState { Level = level };
        state.Reach(level.nodes[0]);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    private QuestNodeDefinition Node(string id) => level.FindNode(id);

    // ---- the mission bag ---------------------------------------------------

    [Test]
    public void MissionItem_GoesToTheBag_NotToTheKeptItems()
    {
        state.Reach(Node("line_a.contact"));

        CollectionAssert.AreEqual(new[] { "item.stylus" }, state.Carried);
        Assert.IsFalse(state.items.Contains("item.stylus"), "A mission item is carried, not kept.");
        Assert.IsTrue(state.Has("item.stylus"));
    }

    [Test]
    public void Discard_PutsAMissionItemDown_AndCanBeGrantedAgain()
    {
        state.Reach(Node("line_a.contact"));
        string discarded = null, removed = null;
        state.ItemDiscarded += id => discarded = id;
        state.ItemRemoved += id => removed = id;

        Assert.IsTrue(state.Discard("item.stylus"));

        Assert.AreEqual("item.stylus", discarded);
        Assert.AreEqual("item.stylus", removed);
        CollectionAssert.IsEmpty(state.Carried);
        Assert.IsTrue(state.GrantItem("item.stylus"), "Picking it up again works.");
    }

    // ---- giving it back ----------------------------------------------------

    [Test]
    public void FinishingTheMission_TakesTheToolBack()
    {
        state.Reach(Node("line_a.contact"));
        string dropped = null;
        state.ItemRemoved += id => dropped = id;

        state.Reach(Node("line_a.complete"));

        CollectionAssert.IsEmpty(state.Carried, "The bag is empty once the mission ends.");
        Assert.AreEqual("item.stylus", dropped);
        Assert.IsTrue(state.items.Contains("fragment_a"), "The fragment is kept for good.");
    }

    [Test]
    public void WhatsMissing_CountsOnlyObjectiveItems()
    {
        state.Reach(Node("line_a.contact"));
        state.Reach(Node("line_a.complete"));

        string answer = ProgressSummary.WhatsMissing(level, state);

        StringAssert.Contains("1 de 2", answer);
        StringAssert.DoesNotContain("Estilete", answer);
    }

}
