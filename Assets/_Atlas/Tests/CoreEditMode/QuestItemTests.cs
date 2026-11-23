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

    // ---- flag tokens -------------------------------------------------------

    [Test]
    public void FlagToken_BareNameMeansTrue()
    {
        Assert.IsTrue(FlagToken.TryParse("partilha", out var name, out var value));
        Assert.AreEqual("partilha", name);
        Assert.IsTrue(value);
    }

    [Test]
    public void FlagToken_ExplicitFalseIsParsed()
    {
        Assert.IsTrue(FlagToken.TryParse(" memoria_fiel = false ", out var name, out var value));
        Assert.AreEqual("memoria_fiel", name);
        Assert.IsFalse(value);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("=true")]
    [TestCase("flag=talvez")]
    public void FlagToken_RejectsMalformed(string token)
    {
        Assert.IsFalse(FlagToken.TryParse(token, out _, out _));
    }

    // ---- carrying one mission item ----------------------------------------

    [Test]
    public void MissionItem_GoesToTheHand_NotToTheKeptItems()
    {
        state.Reach(Node("line_a.contact"));

        Assert.AreEqual("item.stylus", state.CarriedItem);
        Assert.IsFalse(state.items.Contains("item.stylus"), "A mission item is held, not kept.");
        Assert.IsTrue(state.Has("item.stylus"));
    }

    [Test]
    public void SecondMissionItem_IsRefused_AndTheFirstStays()
    {
        state.Reach(Node("line_a.contact"));
        string refused = null;
        state.CarryRefused += id => refused = id;

        bool granted = state.GrantItem("item.eanna_ember");

        Assert.IsFalse(granted);
        Assert.AreEqual("item.eanna_ember", refused, "The refusal names what could not be taken.");
        Assert.AreEqual("item.stylus", state.CarriedItem, "The hand keeps what it had.");
    }

    [Test]
    public void AnObjectiveItem_IsNeverBlockedByFullHands()
    {
        state.Reach(Node("line_a.contact"));

        Assert.IsTrue(state.GrantItem("fragment_b"));
        Assert.IsTrue(state.items.Contains("fragment_b"));
        Assert.AreEqual("item.stylus", state.CarriedItem);
    }

    [Test]
    public void GrantingTheSameMissionItemTwiceIsNotARefusal()
    {
        state.Reach(Node("line_a.contact"));
        bool refused = false;
        state.CarryRefused += _ => refused = true;

        Assert.IsFalse(state.GrantItem("item.stylus"));
        Assert.IsFalse(refused);
    }

    // ---- giving it back ----------------------------------------------------

    [Test]
    public void FinishingTheMission_TakesTheToolBack()
    {
        state.Reach(Node("line_a.contact"));
        string dropped = null;
        state.ItemDropped += id => dropped = id;

        state.Reach(Node("line_a.complete"));

        Assert.IsNull(state.CarriedItem, "The hand is free for the next mission.");
        Assert.AreEqual("item.stylus", dropped);
        Assert.IsTrue(state.items.Contains("fragment_a"), "The fragment is kept for good.");
    }

    [Test]
    public void ANodeThatSwapsItems_RemovesBeforeGranting()
    {
        state.Reach(Node("line_a.contact"));

        state.Reach(Node("handoff"));

        Assert.AreEqual("item.eanna_ember", state.CarriedItem,
            "Removal has to land first, or the grant would be refused.");
    }

    [Test]
    public void TheBurnFractionResetsOnEveryHandover()
    {
        state.Reach(Node("line_a.contact"));
        state.CarriedRemaining01 = 0.2f; // como se o relógio tivesse queimado quase tudo

        state.Reach(Node("line_a.complete")); // devolve a ferramenta
        Assert.AreEqual(1f, state.CarriedRemaining01, "Mão vazia não queima.");

        state.CarriedRemaining01 = 0.2f;
        state.GrantItem("item.eanna_ember");
        Assert.AreEqual(1f, state.CarriedRemaining01, "Item novo começa inteiro.");
    }

    [Test]
    public void RemoveItem_ReturnsFalseWhenNothingChanged()
    {
        Assert.IsFalse(state.RemoveItem("item.stylus"));
        Assert.IsFalse(state.RemoveItem(null));
    }

    [Test]
    public void WithoutALevel_EverythingIsKept()
    {
        var loose = new QuestState(); // no Level: nothing is known to be mission material
        loose.GrantItem("item.stylus");

        Assert.IsNull(loose.CarriedItem);
        Assert.IsTrue(loose.items.Contains("item.stylus"));
    }

    // ---- objective vs mission in the Navigator's answers -------------------

    [Test]
    public void MissingItems_SkipsMissionItems()
    {
        var missing = ProgressSummary.MissingItems(level, state);
        CollectionAssert.AreEquivalent(new[] { "fragment_a", "fragment_b" }, missing.ConvertAll(i => i.id));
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

    [Test]
    public void Block_NamesWhatIsInHand_NeverARawId()
    {
        state.Reach(Node("line_a.contact"));

        string block = ProgressSummary.Block(level, state);

        StringAssert.Contains("Estilete de junco", block);
        StringAssert.DoesNotContain("item.stylus", block);
    }

    [Test]
    public void Block_SaysTheHandIsEmptyWhenItIs()
    {
        StringAssert.Contains("Na mão: nada", ProgressSummary.Block(level, state));
    }

    [Test]
    public void Block_DropsKeptItemsWithNoEntry()
    {
        state.AddItem("item.nao_registrado");

        StringAssert.DoesNotContain("item.nao_registrado", ProgressSummary.Block(level, state));
    }

    // ---- kept items (weapon, battle consumables) ---------------------------

    [Test]
    public void AnEntrySavedBeforeTheKindsExisted_IsStillAnObjective()
    {
        Assert.IsTrue(new KeyItem { id = "fragment_c" }.IsObjective);
    }

    [Test]
    public void KeptItem_IsKeptForGood_WhereTheBattleReadsIt()
    {
        Assert.IsTrue(state.GrantItem("item.dates"));

        CollectionAssert.Contains(state.items, "item.dates");
        Assert.IsNull(state.CarriedItem);
    }

    [Test]
    public void KeptItem_IsNeverAnObjective()
    {
        state.GrantItem("item.dates");

        CollectionAssert.DoesNotContain(ProgressSummary.ObjectiveItems(level).ConvertAll(i => i.id), "item.dates");
        CollectionAssert.DoesNotContain(ProgressSummary.MissingItems(level, state).ConvertAll(i => i.id), "item.dates");
        CollectionAssert.DoesNotContain(ProgressSummary.OwnedItems(level, state).ConvertAll(i => i.id), "item.dates");
        StringAssert.Contains("2 de 2", ProgressSummary.WhatsMissing(level, state));
    }

    [Test]
    public void KeptItem_GrantedWithFullHands_IsNotRefused()
    {
        state.Reach(Node("line_a.contact"));
        string refused = null;
        state.CarryRefused += id => refused = id;

        Assert.IsTrue(state.GrantItem("item.dates"));

        Assert.IsNull(refused);
        Assert.AreEqual("item.stylus", state.CarriedItem);
    }

    [Test]
    public void MissionWinsWhenBothKindsAreMarked()
    {
        var both = new KeyItem { id = "item.both", missionItem = true, keptItem = true };
        level.keyItems = new[] { both };

        Assert.IsFalse(both.IsObjective);
        Assert.IsTrue(state.GrantItem("item.both"));
        Assert.AreEqual("item.both", state.CarriedItem);
        CollectionAssert.IsEmpty(ProgressSummary.KeptItems(level, state));
    }

    [Test]
    public void Block_NamesKeptItemsByDisplayName()
    {
        StringAssert.Contains("Guardados: nenhum", ProgressSummary.Block(level, state));

        state.GrantItem("item.dates");
        string block = ProgressSummary.Block(level, state);

        StringAssert.Contains("Guardados: Tâmaras", block);
        StringAssert.DoesNotContain("item.dates", block);
    }

    // ---- Apply -------------------------------------------------------------

    [Test]
    public void Apply_SetsFlagsBeforeReachingNodes()
    {
        state.Reach(Node("line_a.contact"));
        bool flagWasSetWhenNodeFired = false;
        state.NodeReached += _ => flagWasSetWhenNodeFired = state.flags.TryGetValue("memoria_fiel", out var v) && v;

        state.Apply(level, new QuestEffects(new[] { "memoria_fiel" }, null, new[] { "line_a.complete" }));

        Assert.IsTrue(flagWasSetWhenNodeFired, "A NodeReached listener must already see the decision.");
    }

    [Test]
    public void Apply_RecordsAFalseDecisionAsPresentAndFalse()
    {
        string changed = null;
        bool changedTo = true;
        state.FlagChanged += (f, v) => { changed = f; changedTo = v; };

        state.Apply(level, new QuestEffects(new[] { "memoria_fiel=false" }, null, null));

        Assert.AreEqual("memoria_fiel", changed);
        Assert.IsFalse(changedTo);
        Assert.IsFalse(state.flags["memoria_fiel"]);
    }

    [Test]
    public void Apply_CanHandBackAnItemAndTakeTheNextInOneChoice()
    {
        state.Reach(Node("line_a.contact"));

        state.Apply(level, new QuestEffects(null, new[] { "item.eanna_ember" }, null,
            new[] { "item.stylus" }));

        Assert.AreEqual("item.eanna_ember", state.CarriedItem);
    }

    [Test]
    public void Apply_SkipsNodesWhoseRequirementsAreNotMet()
    {
        var reached = state.Apply(level, new QuestEffects(null, null, new[] { "line_a.complete" }));

        CollectionAssert.IsEmpty(reached);
        Assert.IsFalse(state.HasReached("line_a.complete"));
    }

    [Test]
    public void Apply_ToleratesNullArraysAndUnknownNodes()
    {
        Assert.DoesNotThrow(() => state.Apply(level, new QuestEffects(null, null, null)));
        CollectionAssert.IsEmpty(state.Apply(level, new QuestEffects(null, null, new[] { "nao_existe" })));
    }
}
