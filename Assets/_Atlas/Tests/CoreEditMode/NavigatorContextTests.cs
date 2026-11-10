using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

public class NavigatorContextTests
{
    private LevelDefinition level;
    private QuestState state;

    [SetUp]
    public void SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.baseContext = "Uruk congelada.";
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "start", title = "Início", unlockedContext = "CTX_START" },
            new QuestNodeDefinition { id = "hub", title = "Mercado", requiredNodes = new[] { "start" },
                triggerPoiId = "market", unlockedContext = "CTX_HUB", objectiveText = "Vá ao mercado.", hintVague = "HINT_HUB" },
            new QuestNodeDefinition { id = "line_a", title = "Escrita", requiredNodes = new[] { "hub" },
                unlockedContext = "CTX_LINE_A", objectiveText = "Fale com o Escriba.", hintVague = "HINT_A",
                grantsItems = new[] { "fragment_a" }, setsFlags = new[] { "memoria_fiel" } },
        };
        level.keyItems = new[]
        {
            new KeyItem { id = "fragment_a", displayName = "Fragmento da escrita" },
            new KeyItem { id = "fragment_b", displayName = "Fragmento da cevada" },
        };
        state = new QuestState();
        state.Reach(level.nodes[0]);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    [Test]
    public void Build_IncludesOnlyReachedNodesAndVisitedPois()
    {
        state.VisitPoi("walls", "Muralhas", "FACT_WALLS");
        string prompt = NavigatorContextBuilder.Build(level, state);

        StringAssert.StartsWith(NavigatorPersona.Prompt, prompt);
        StringAssert.Contains("CTX_START", prompt);
        StringAssert.Contains("FACT_WALLS", prompt);
        StringAssert.Contains("HINT_HUB", prompt);
        StringAssert.DoesNotContain("CTX_HUB", prompt);
        StringAssert.DoesNotContain("CTX_LINE_A", prompt);
        StringAssert.DoesNotContain("HINT_A", prompt);
    }

    [Test]
    public void PoiTrigger_ReachesNodeOnlyWhenRequirementsMet()
    {
        state.ReachNodesTriggeredBy(level, "market");
        Assert.IsTrue(state.HasReached("hub"));
        StringAssert.Contains("CTX_HUB", NavigatorContextBuilder.Build(level, state));
        Assert.AreEqual("Fale com o Escriba.", ProgressSummary.WhatNow(level, state));
    }

    [Test]
    public void ProgressSummary_ListsMissingFragments()
    {
        StringAssert.Contains("Ainda faltam 2 de 2", ProgressSummary.WhatsMissing(level, state));

        state.Reach(level.nodes[2]);
        string missing = ProgressSummary.WhatsMissing(level, state);
        StringAssert.Contains("Fragmento da cevada", missing);
        StringAssert.Contains("Você já tem: Fragmento da escrita", missing);
    }

    [Test]
    public void QuestState_EventsFire()
    {
        string node = null, item = null, flag = null;
        state.NodeReached += n => node = n;
        state.ItemAdded += i => item = i;
        state.FlagChanged += (f, _) => flag = f;

        state.Reach(level.nodes[2]);

        Assert.AreEqual("line_a", node);
        Assert.AreEqual("fragment_a", item);
        Assert.AreEqual("memoria_fiel", flag);
        Assert.IsFalse(state.Reach(level.nodes[2]), "A node is reached only once.");
    }
}
