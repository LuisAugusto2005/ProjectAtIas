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
    public void NoRequirements_AlwaysShows()
    {
        Assert.IsTrue(ChoiceRequirements.Met(state, null, null, null));
        Assert.IsTrue(ChoiceRequirements.Met(state, new string[0], new string[0], new string[0]));
    }

    [Test]
    public void OutsideALevel_NothingIsHidden()
    {
        Assert.IsTrue(ChoiceRequirements.Met(null, new[] { "item.clay" }, new[] { "x" }, new[] { "y" }));
    }

    [Test]
    public void Items_NeedEveryIdHeld()
    {
        Assert.IsFalse(ChoiceRequirements.Met(state, new[] { "item.clay" }, null, null));
        state.GrantItem("item.clay");
        Assert.IsTrue(ChoiceRequirements.Met(state, new[] { "item.clay" }, null, null));
    }

    [Test]
    public void BareFlag_NeedsTrue()
    {
        Assert.IsFalse(Flags("ouviu_sacerdotisa"));
        state.SetFlag("ouviu_sacerdotisa", false);
        Assert.IsFalse(Flags("ouviu_sacerdotisa"));
        state.SetFlag("ouviu_sacerdotisa", true);
        Assert.IsTrue(Flags("ouviu_sacerdotisa"));
    }

    [Test]
    public void ExplicitFalse_NeedsARecordedFalse_AbsentIsNotFalse()
    {
        Assert.IsFalse(Flags("memoria_fiel=false"));
        state.SetFlag("memoria_fiel", false);
        Assert.IsTrue(Flags("memoria_fiel=false"));
        state.SetFlag("memoria_fiel", true);
        Assert.IsFalse(Flags("memoria_fiel=false"));
    }

    [Test]
    public void NegatedFlag_MeansNotTrue_AbsentOrFalse()
    {
        Assert.IsTrue(Flags("!recibo_feito"));
        state.SetFlag("recibo_feito", false);
        Assert.IsTrue(Flags("!recibo_feito"));
        state.SetFlag("recibo_feito", true);
        Assert.IsFalse(Flags("!recibo_feito"));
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

    [TestCase("")]
    [TestCase("  ")]
    [TestCase("!")]
    [TestCase("flag=talvez")]
    public void MalformedFlag_Hides(string token)
    {
        Assert.IsFalse(Flags(token));
    }

    [TestCase("")]
    [TestCase("!")]
    public void MalformedNode_Hides(string token)
    {
        Assert.IsFalse(Nodes(token));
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

    [TestCase("!")]
    [TestCase("")]
    public void MalformedItemToken_Hides(string token)
    {
        Assert.IsFalse(ChoiceRequirements.Met(state, new[] { token }, null, null));
    }
}
