using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// The shape every line now has: contact → investigate → puzzle → decision → complete. What this
/// pins down is the ordering, because the old graph wired complete straight onto contact and there
/// was nowhere for a puzzle or a decision to happen.
/// </summary>
public class PuzzleQuestGraphTests
{
    private LevelDefinition level;
    private QuestState state;

    [SetUp]
    public void SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "hub", title = "Mercado" },

            new QuestNodeDefinition { id = "line_a.contact", title = "Escriba",
                requiredNodes = new[] { "hub" } },
            // A ferramenta vem do lugar que a tem, nunca do "olá".
            new QuestNodeDefinition { id = "line_a.investigate", title = "Água para a argila",
                requiredNodes = new[] { "line_a.contact" },
                grantsItems = new[] { "item.water_jar" } },
            new QuestNodeDefinition { id = "line_a.puzzle", title = "O recibo",
                requiredNodes = new[] { "line_a.investigate" },
                setsFlags = new[] { "recibo_refeito" },
                removesItems = new[] { "item.stylus" } },
            new QuestNodeDefinition { id = "line_a.decision", title = "A ordem do rei",
                requiredNodes = new[] { "line_a.puzzle" } },
            new QuestNodeDefinition { id = "line_a.complete", title = "Memória da escrita",
                requiredNodes = new[] { "line_a.decision" },
                grantsItems = new[] { "fragment_a" } },
        };
        level.keyItems = new[]
        {
            new KeyItem { id = "fragment_a", displayName = "Memória da escrita", kind = ItemKind.Objective },
            new KeyItem { id = "item.water_jar", displayName = "Jarro d'água", kind = ItemKind.Mission },
            new KeyItem { id = "item.stylus", displayName = "Estilete de junco", kind = ItemKind.Mission },
            new KeyItem { id = "item.eanna_ember", displayName = "Brasa do Eanna", kind = ItemKind.Mission },
        };
        state = new QuestState { Level = level };
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(level);

    private bool Reach(string id) => state.Reach(level.FindNode(id));

    private void WalkTo(string id)
    {
        foreach (var step in new[] { "hub", "line_a.contact", "line_a.investigate", "line_a.puzzle",
                                     "line_a.decision", "line_a.complete" })
        {
            Assert.IsTrue(Reach(step), $"não conseguiu alcançar {step}");
            if (step == id) return;
        }
    }

    [Test]
    public void CompleteNode_IsUnreachableBeforeThePuzzleNode()
    {
        Reach("hub");
        Reach("line_a.contact");
        Reach("line_a.investigate");

        // A conclusão depende da decisão, que depende do puzzle: dizer "olá" não fecha mais a linha.
        Assert.IsFalse(state.CanReach(level.FindNode("line_a.decision")));
        Assert.IsFalse(state.CanReach(level.FindNode("line_a.complete")));

        Reach("line_a.puzzle");
        Assert.IsTrue(state.CanReach(level.FindNode("line_a.decision")));
        Assert.IsFalse(state.CanReach(level.FindNode("line_a.complete")),
            "a conclusão ainda espera a decisão");
    }

    [Test]
    public void PuzzleNode_RemovesTheTool_AndLeavesHandsFree()
    {
        Reach("hub");
        Reach("line_a.contact");
        Reach("line_a.investigate");
        // A mesa troca jarro por estilete na própria escolha; aqui só o resultado interessa.
        state.RemoveItem("item.water_jar");
        Assert.IsTrue(state.GrantItem("item.stylus"));

        Reach("line_a.puzzle");

        Assert.IsNull(state.CarriedItem, "resolver o puzzle devolve a ferramenta");
        Assert.IsFalse(state.Has("item.stylus"));
        Assert.IsTrue(state.flags["recibo_refeito"]);
    }

    [Test]
    public void DecisionAndComplete_InOneChoice_ResolveInOrder()
    {
        Reach("hub");
        Reach("line_a.contact");
        Reach("line_a.investigate");
        Reach("line_a.puzzle");

        // É assim que a escolha do Escriba é autorada: os dois nós num reachesNodes só.
        var reached = state.Apply(level, new QuestEffects(
            new[] { "memoria_fiel" }, null,
            new[] { "line_a.decision", "line_a.complete" }));

        Assert.AreEqual(new[] { "line_a.decision", "line_a.complete" }, reached.ToArray());
        Assert.IsTrue(state.Has("fragment_a"));
    }

    [Test]
    public void DecisionBeforeThePuzzle_ReachesNothing()
    {
        Reach("hub");
        Reach("line_a.contact");

        // Sem o puzzle, a mesma escolha não alcança nada — e é por isso que ela fica escondida
        // atrás de requiresFlags: falhar em silêncio deixaria o jogador sem linha e sem aviso.
        var reached = state.Apply(level, new QuestEffects(
            new[] { "memoria_fiel" }, null,
            new[] { "line_a.decision", "line_a.complete" }));

        Assert.IsEmpty(reached);
        Assert.IsFalse(state.Has("fragment_a"));
    }

    [Test]
    public void BothDecisionBranches_RecordTheFlagPresent_TrueOrFalse()
    {
        Reach("hub");
        Reach("line_a.contact");
        Reach("line_a.investigate");
        Reach("line_a.puzzle");
        state.Apply(level, new QuestEffects(new[] { "memoria_fiel=false" }, null,
            new[] { "line_a.decision", "line_a.complete" }));

        // Uma decisão tomada contra ainda é uma decisão: presente e falsa, que é o que o duelo lê.
        Assert.IsTrue(state.flags.ContainsKey("memoria_fiel"));
        Assert.IsFalse(state.flags["memoria_fiel"]);
        Assert.IsTrue(state.Has("fragment_a"), "os dois ramos entregam a memória");
    }

    [Test]
    public void InvestigateGrant_IsRefusedWhileAnotherMissionItemIsHeld()
    {
        Reach("hub");
        Reach("line_a.contact");
        Assert.IsTrue(state.GrantItem("item.eanna_ember"));

        string refused = null;
        state.CarryRefused += id => refused = id;
        Assert.IsTrue(Reach("line_a.investigate"), "o nó é alcançado mesmo assim");

        Assert.AreEqual("item.water_jar", refused);
        Assert.AreEqual("item.eanna_ember", state.CarriedItem, "a primeira ferramenta fica");
        Assert.IsFalse(state.Has("item.water_jar"));
    }

    [Test]
    public void TheWholeLine_WalksEndToEnd()
    {
        WalkTo("line_a.complete");
        Assert.IsTrue(state.HasReached("line_a.complete"));
        Assert.IsTrue(state.Has("fragment_a"));
    }
}
