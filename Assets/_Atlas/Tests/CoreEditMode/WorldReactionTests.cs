using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

/// <summary>The world reacts to quest state: activator rule, and the fixed lines Navin says when an item goes out.</summary>
public class WorldReactionTests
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
            new QuestNodeDefinition { id = "line_c.lit", requiredNodes = new[] { "start" } },
        };
        state = new QuestState { Level = level };
        state.Reach(level.nodes[0]);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    [Test]
    public void Activator_ShowsWhenItsNodeIsReached_AndHidesAfterAFlag()
    {
        string[] show = { "line_c.lit" };
        string[] hideFlags = { "world.fogo_apagou" };

        Assert.IsFalse(QuestNodeActivator.ShouldBeActive(state, show, null, null, hideFlags));
        state.Reach(level.FindNode("line_c.lit"));
        Assert.IsTrue(QuestNodeActivator.ShouldBeActive(state, show, null, null, hideFlags));
        state.SetFlag("world.fogo_apagou", true);
        Assert.IsFalse(QuestNodeActivator.ShouldBeActive(state, show, null, null, hideFlags));
    }

    [Test]
    public void Activator_NoConstraints_IsAlwaysActive_NotYetNodeShowsOnlyBefore()
    {
        Assert.IsTrue(QuestNodeActivator.ShouldBeActive(state, null, null, null, null));
        Assert.IsTrue(QuestNodeActivator.ShouldBeActive(state, new[] { "!line_c.lit" }, null, null, null));
        state.Reach(level.FindNode("line_c.lit"));
        Assert.IsFalse(QuestNodeActivator.ShouldBeActive(state, new[] { "!line_c.lit" }, null, null, null));
    }

    [Test]
    public void ExpiredLine_FirstTimeThenTheDrierOne_AndSplitsOnBlankLines()
    {
        var ember = new KeyItem { id = "item.ember", expiredLine = "Apagou.\n\nDe novo.", expiredLineAgain = "Outra vez." };

        CollectionAssert.AreEqual(new[] { "Apagou.", "De novo." }, ember.ExpiredBubbles(1));
        CollectionAssert.AreEqual(new[] { "Outra vez." }, ember.ExpiredBubbles(2));
        CollectionAssert.AreEqual(new[] { "Apagou.", "De novo." }, new KeyItem { expiredLine = "Apagou.\n\nDe novo." }.ExpiredBubbles(3),
            "No second line authored: the first repeats.");
        CollectionAssert.IsEmpty(new KeyItem().ExpiredBubbles(1));
    }

    [Test]
    public void Recap_ShowsOnlyTheLinesWhoseDecisionsHold()
    {
        level.recapLines = new[]
        {
            new RecapLine { requiresFlags = new[] { "partilha" }, text = "Você partilhou." },
            new RecapLine { requiresFlags = new[] { "partilha=false" }, text = "Você guardou." },
            new RecapLine { text = "Uruk lembra." },
        };
        state.SetFlag("partilha", true);

        CollectionAssert.AreEqual(new[] { "Você partilhou.", "Uruk lembra." }, level.RecapFor(state));
    }

    [Test]
    public void LevelExit_RunsTheLoadAtOnce_UnlessAnInterceptorTakesIt()
    {
        int loads = 0;
        LevelExit.Leave(() => loads++);
        Assert.AreEqual(1, loads);

        System.Action held = null;
        LevelExit.Interceptor = load => { held = load; return true; };
        try
        {
            LevelExit.Leave(() => loads++);
            Assert.AreEqual(1, loads, "The interceptor holds the load until its card and fade are done.");
            held();
            Assert.AreEqual(2, loads);
        }
        finally { LevelExit.Interceptor = null; }
    }
}
