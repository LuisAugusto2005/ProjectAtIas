using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

/// <summary>Which dialogue options show: items held, flags decided, nodes reached.</summary>
public class ChoiceRequirementsTests
{
    private LevelDefinition level;
    private QuestState state;

    [SetUp]
    public void SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "start" },
            new QuestNodeDefinition { id = "line_a.clay", requiredNodes = new[] { "start" } },
        };
        level.keyItems = new[] { new KeyItem { id = "item.clay", missionItem = true } };
        state = new QuestState { Level = level };
        state.Reach(level.nodes[0]);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    private bool Flags(params string[] tokens) => ChoiceRequirements.Met(state, null, tokens, null);
    private bool Nodes(params string[] tokens) => ChoiceRequirements.Met(state, null, null, tokens);

    [Test]
    public void Items_NeedEveryIdHeld()
    {
        Assert.IsFalse(ChoiceRequirements.Met(state, new[] { "item.clay" }, null, null));
        state.GrantItem("item.clay");
        Assert.IsTrue(ChoiceRequirements.Met(state, new[] { "item.clay" }, null, null));
    }

    [Test]
    public void Nodes_ReachedAndNotReached()
    {
        Assert.IsTrue(Nodes("start"));
        Assert.IsFalse(Nodes("line_a.clay"));
        Assert.IsTrue(Nodes("!line_a.clay"));

        state.Reach(level.FindNode("line_a.clay"));

        Assert.IsTrue(Nodes("line_a.clay"));
        Assert.IsFalse(Nodes("!line_a.clay"));
    }

    [Test]
    public void AllKindsAreAnded()
    {
        state.SetFlag("partilha", true);
        Assert.IsFalse(ChoiceRequirements.Met(state, new[] { "item.clay" }, new[] { "partilha" }, new[] { "start" }));
        state.GrantItem("item.clay");
        Assert.IsTrue(ChoiceRequirements.Met(state, new[] { "item.clay" }, new[] { "partilha" }, new[] { "start" }));
        Assert.IsFalse(ChoiceRequirements.Met(state, new[] { "item.clay" }, new[] { "partilha" }, new[] { "line_a.clay" }));
    }

    [Test]
    public void NotOwnedItemToken_IsTheMirrorOfOwned()
    {
        Assert.IsTrue(ChoiceRequirements.Met(state, new[] { "!item.pote" }, null, null));
        Assert.IsFalse(ChoiceRequirements.Met(state, new[] { "item.pote" }, null, null));

        state.AddItem("item.pote");

        Assert.IsFalse(ChoiceRequirements.Met(state, new[] { "!item.pote" }, null, null));
        Assert.IsTrue(ChoiceRequirements.Met(state, new[] { "item.pote" }, null, null));
    }

}
