using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

/// <summary>Navin answers from the diary: journal, where-is staging, accent-free matching, offline intents in order.</summary>
public class NavinMemoryTests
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
            new QuestNodeDefinition { id = "lore.lapis", title = "Lápis-lazúli", requiredNodes = new[] { "start" },
                journalText = "A pedra azul vem de terras muito distantes." },
            new QuestNodeDefinition { id = "echo.moradora", title = "Eco da moradora", requiredNodes = new[] { "start" } },
            new QuestNodeDefinition { id = "side.merchant.accept", title = "Jarro", requiredNodes = new[] { "start" },
                grantsItems = new[] { "item.water_jar" }, objectiveText = "Pegue o jarro.",
                hintVague = "O mercador deve ter algo para você.", hintDirect = "Fale com o Mercador no mercado." },
            new QuestNodeDefinition { id = "unreachable", requiredNodes = new[] { "nunca" }, grantsItems = new[] { "item.clay" } },
        };
        level.keyItems = new[]
        {
            new KeyItem { id = "item.water_jar", displayName = "Jarro de água", missionItem = true },
            new KeyItem { id = "item.clay", displayName = "Argila", missionItem = true },
        };
        state = new QuestState { Level = level };
        state.Reach(level.nodes[0]);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    [Test]
    public void Journal_HasOnlyReachedNodesWithText_MarkersNeverAppear()
    {
        CollectionAssert.IsEmpty(ProgressSummary.Journal(level, state));

        state.Reach(level.FindNode("lore.lapis"));
        state.Reach(level.FindNode("echo.moradora"));

        var journal = ProgressSummary.Journal(level, state);
        Assert.AreEqual(1, journal.Count);
        Assert.AreEqual("lore.lapis", journal[0].id);
        StringAssert.DoesNotContain("Eco da moradora", ProgressSummary.Block(level, state));
        StringAssert.Contains("A pedra azul", ProgressSummary.WhatLearned(level, state));
    }

    [Test]
    public void WhereIs_IsVagueFirst_DirectWhenAskedAgain()
    {
        string first = ProgressSummary.AnswerOffline(level, state, "Onde acho o jarro?");
        string second = ProgressSummary.AnswerOffline(level, state, "Onde acho o jarro?");

        Assert.AreEqual("O mercador deve ter algo para você.", first);
        Assert.AreEqual("Fale com o Mercador no mercado.", second);
    }

    [Test]
    public void WhereIs_OwnedItem_SaysSo_AndUnreachableSourceIsHonest()
    {
        Assert.AreEqual("Ainda não sei onde achar argila. Vamos conversar com mais gente.",
            ProgressSummary.AnswerOffline(level, state, "Como consigo argila?"));

        state.GrantItem("item.water_jar");
        StringAssert.Contains("já está com", ProgressSummary.AnswerOffline(level, state, "Onde acho o jarro de água?"));
    }

    [Test]
    public void Matching_IgnoresAccentsAndCase()
    {
        Assert.AreEqual("o jarro de agua", ProgressSummary.Normalize("O JARRO de Água"));
        state.Reach(level.FindNode("lore.lapis"));
        StringAssert.Contains("pedra azul", ProgressSummary.AnswerOffline(level, state, "O que sei sobre LAPIS?"));
    }

    [Test]
    public void KeywordSearch_FindsAJournalEntry_ElseIsHonest()
    {
        state.Reach(level.FindNode("lore.lapis"));

        StringAssert.Contains("terras muito distantes", ProgressSummary.AnswerOffline(level, state, "Me fale da pedra azul"));
        StringAssert.Contains("não está no meu diário", ProgressSummary.AnswerOffline(level, state, "Quem inventou o arado?"));
    }

    [Test]
    public void WhatNow_AppendsTheHintOfAReachableOptionalNode()
    {
        string answer = ProgressSummary.AnswerOffline(level, state, "O que faço agora?");

        StringAssert.Contains("Pegue o jarro.", answer);
        StringAssert.Contains("O mercador deve ter algo", answer);
    }

    [Test]
    public void WhereIs_UsesTheReachableNodeThatConsumesTheItem_WhenNoNodeGrantsIt()
    {
        level.nodes = new System.Collections.Generic.List<QuestNodeDefinition>(level.nodes)
        {
            new QuestNodeDefinition { id = "line_a.clay", requiredNodes = new[] { "start" }, removesItems = new[] { "item.clay" },
                hintVague = "A margem do canal tem barro.", hintDirect = "Pegue argila na margem leste." },
        }.ToArray();
        level.nodes[4].grantsItems = null; // "unreachable" no longer grants clay

        Assert.AreEqual("A margem do canal tem barro.", ProgressSummary.AnswerOffline(level, state, "Onde acho argila?"));
        Assert.AreEqual("Pegue argila na margem leste.", ProgressSummary.AnswerOffline(level, state, "Onde acho argila?"));
    }
}
