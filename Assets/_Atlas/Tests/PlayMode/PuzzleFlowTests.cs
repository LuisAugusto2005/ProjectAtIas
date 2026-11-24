using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Atlas.Core;
using Atlas.Core.Puzzles;
using Atlas.Dialogue;
using Atlas.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The scene side of the puzzles: the parts that only exist once a component is alive in a running
/// scene, and that no EditMode test can see.
/// <para>
/// The rules are covered by <c>SexagesimalTests</c> and <c>SluiceNetworkTests</c>, so nothing here
/// re-tests arithmetic. What is tested here is the three subtleties this project learned the hard
/// way — opening on <c>ConversationEnded</c> instead of <c>ChoiceMade</c>, freezing by saving and
/// restoring <c>ScriptedControl</c>, and taking the prop off the air while the surface is up —
/// plus the bridge to the quest, which is what makes a line advance.
/// </para>
/// <para>
/// The sluice puzzle carries the solving tests because its whole interface is public
/// (<see cref="ShadufWaterPuzzle.SetGate"/>, <see cref="ShadufWaterPuzzle.RaiseShaduf"/>), so a
/// line can be driven to its end without touching the keyboard. The receipt puzzle carries the
/// modal tests, because it is the one with a surface.
/// </para>
/// </summary>
public class PuzzleFlowTests
{
    private readonly List<Object> spawned = new List<Object>();
    private LevelSession session;
    private PlayerController player;

    [TearDown]
    public void TearDown()
    {
        PuzzleStatus.Set(false);
        foreach (var o in spawned) if (o != null) Object.Destroy(o);
        spawned.Clear();
        session = null;
        player = null;
    }

    private T Spawn<T>(T o) where T : Object
    {
        spawned.Add(o);
        return o;
    }

    // ---------------------------------------------------------------- harness

    private LevelDefinition BuildLevel()
    {
        var level = Spawn(ScriptableObject.CreateInstance<LevelDefinition>());
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "hub", title = "Mercado" },
            new QuestNodeDefinition { id = "line_b.investigate", title = "O balde",
                requiredNodes = new[] { "hub" }, grantsItems = new[] { "item.shaduf_bucket" } },
            new QuestNodeDefinition { id = "line_b.puzzle", title = "A água",
                requiredNodes = new[] { "line_b.investigate" } },
            new QuestNodeDefinition { id = "line_a.puzzle", title = "O recibo",
                requiredNodes = new[] { "hub" } }
        };
        level.keyItems = new[]
        {
            new KeyItem { id = "item.shaduf_bucket", displayName = "Balde do shaduf",
                kind = ItemKind.Mission }
        };
        return level;
    }

    /// <summary>
    /// A live session. <c>LevelSession.definition</c> is a private serialized field, so a test has
    /// to write it by reflection; toggling the component is what gets it to initialise with the
    /// definition in place, and that is where every puzzle looks for its state.
    /// </summary>
    private void BuildSession(LevelDefinition level)
    {
        var go = Spawn(new GameObject("Level Session"));
        var live = go.AddComponent<LevelSession>();
        typeof(LevelSession)
            .GetField("definition", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(live, level);
        live.enabled = false;
        live.enabled = true;
        session = live;
    }

    private void BuildPlayer()
    {
        player = Spawn(new GameObject("Player")).AddComponent<PlayerController>();
    }

    private PuzzleDefinition SluiceDefinition()
    {
        var def = Spawn(ScriptableObject.CreateInstance<PuzzleDefinition>());
        def.puzzleId = "line_b";
        def.kind = PuzzleKind.Sluices;
        def.prompt = "A água não chega.";
        def.solvedLine = "A água corre.";
        def.gates = new[]
        {
            new Atlas.Core.Puzzles.SluiceDefinition { id = "sluice.head",
                displayName = "Cabeceira", openWhenSolved = true, order = 1 },
            new Atlas.Core.Puzzles.SluiceDefinition { id = "sluice.field",
                displayName = "Campos", openWhenSolved = true, order = 3 },
            new Atlas.Core.Puzzles.SluiceDefinition { id = "sluice.village",
                displayName = "Aldeia", openWhenSolved = false, order = 0 }
        };
        def.shadufOrder = 2;
        return def;
    }

    private PuzzleDefinition ReceiptDefinition()
    {
        var def = Spawn(ScriptableObject.CreateInstance<PuzzleDefinition>());
        def.puzzleId = "line_a";
        def.kind = PuzzleKind.Receipt;
        def.prompt = "Escreva o total.";
        def.solvedLine = "O Escriba aprova.";
        def.lines = new[]
        {
            new ReceiptLine { label = "manhã", quantity = 23 },
            new ReceiptLine { label = "tarde", quantity = 14 },
            new ReceiptLine { label = "do canal", quantity = 24 }
        };
        def.maxColumns = 2;
        return def;
    }

    /// <summary>The shaduf as the scene has it: a prop with the puzzle sitting next to it.</summary>
    private ShadufWaterPuzzle BuildSluicePuzzle()
    {
        var go = Spawn(new GameObject("Shaduf"));
        go.AddComponent<PropInteractable>();
        var puzzle = go.AddComponent<ShadufWaterPuzzle>();
        puzzle.definition = SluiceDefinition();
        puzzle.solvesNode = "line_b.puzzle";
        puzzle.setsFlags = new[] { "agua_correndo" };
        puzzle.removesItems = new[] { "item.shaduf_bucket" };
        puzzle.requiresNode = "line_b.investigate";
        puzzle.requiresItem = "item.shaduf_bucket";
        return puzzle;
    }

    private ScribeReceiptPuzzle BuildReceiptPuzzle()
    {
        var go = Spawn(new GameObject("Mesa do Escriba"));
        go.AddComponent<PropInteractable>();
        var puzzle = go.AddComponent<ScribeReceiptPuzzle>();
        puzzle.definition = ReceiptDefinition();
        puzzle.solvesNode = "line_a.puzzle";
        return puzzle;
    }

    /// <summary>Walks the quest to where the sluice puzzle is armed and the tool is in hand.</summary>
    private void ArmTheLine()
    {
        Assert.IsTrue(session.ReachNode("hub"), "não alcançou 'hub'.");
        Assert.IsTrue(session.ReachNode("line_b.investigate"), "não alcançou a investigação.");
        Assert.IsTrue(session.State.Has("item.shaduf_bucket"), "o balde não chegou à mão.");
    }

    private static DialogueChoice Opens(string puzzleId) =>
        new DialogueChoice { text = "Agir.", nextNode = -1, opensPuzzle = puzzleId };

    // ---------------------------------------------------------------- a linha andando

    [UnityTest]
    public IEnumerator TheRightOrder_Solves_ReachesTheNode_SetsTheFlag_AndReturnsTheTool()
    {
        BuildSession(BuildLevel());
        var puzzle = BuildSluicePuzzle();
        yield return null;
        ArmTheLine();

        Assert.AreEqual(SluiceResult.Ok, puzzle.SetGate("sluice.head", true));
        puzzle.RaiseShaduf();
        Assert.AreEqual(SluiceResult.Solved, puzzle.SetGate("sluice.field", true));

        Assert.IsTrue(puzzle.IsSolved, "a ordem certa não resolveu.");
        Assert.IsTrue(session.State.HasReached("line_b.puzzle"),
            "resolver tem de alcançar o nó: é assim que a linha anda.");
        Assert.IsFalse(session.State.Has("item.shaduf_bucket"),
            "a ferramenta tem de voltar, ou a mão fica ocupada para a próxima linha.");
    }

    [UnityTest]
    public IEnumerator OutOfOrder_RefusesAndNeverLocksTheCanal()
    {
        BuildSession(BuildLevel());
        var puzzle = BuildSluicePuzzle();
        yield return null;
        ArmTheLine();

        // Os campos antes da cabeceira: uma comporta fora da vez recusa com OutOfOrder.
        Assert.AreEqual(SluiceResult.OutOfOrder, puzzle.SetGate("sluice.field", true));
        Assert.IsFalse(puzzle.IsGateOpen("sluice.field"), "a comporta errada não devia abrir.");
        Assert.IsFalse(puzzle.IsSolved);

        // E o shaduf antes da cabeceira é outra recusa, com outra razão: não há água para subir.
        puzzle.RaiseShaduf();
        Assert.IsFalse(puzzle.Network.ShadufRaised,
            "levantar o shaduf com o canal seco não devia pegar.");

        // E errar não tranca: a ordem certa continua funcionando depois.
        Assert.AreEqual(SluiceResult.Ok, puzzle.SetGate("sluice.head", true));
        puzzle.RaiseShaduf();
        Assert.AreEqual(SluiceResult.Solved, puzzle.SetGate("sluice.field", true));
        Assert.IsTrue(puzzle.IsSolved,
            "um puzzle não tem fail state: resolver é como um nó é alcançado, então travar " +
            "deixaria o nó inalcançável para sempre.");
    }

    [UnityTest]
    public IEnumerator TheVillageGate_IsOptional_AndCostsNothing()
    {
        BuildSession(BuildLevel());
        var puzzle = BuildSluicePuzzle();
        yield return null;
        ArmTheLine();

        // order = 0: fora da solução de propósito, para a decisão do Agricultor ter sobre o que ser.
        puzzle.SetGate("sluice.village", true);
        Assert.AreEqual(SluiceResult.Ok, puzzle.SetGate("sluice.head", true));
        puzzle.RaiseShaduf();
        Assert.AreEqual(SluiceResult.Solved, puzzle.SetGate("sluice.field", true));
        Assert.IsTrue(puzzle.IsSolved, "mexer na comporta da aldeia não pode atrapalhar.");
    }

    [UnityTest]
    public IEnumerator WithoutTheTool_NothingHappens()
    {
        BuildSession(BuildLevel());
        var puzzle = BuildSluicePuzzle();
        yield return null;
        Assert.IsTrue(session.ReachNode("hub"));
        Assert.IsTrue(session.ReachNode("line_b.investigate"));
        session.State.RemoveItem("item.shaduf_bucket");

        Assert.IsFalse(puzzle.CanAct, "sem o balde o puzzle não devia estar armado.");
        puzzle.SetGate("sluice.head", true);
        Assert.IsFalse(puzzle.IsGateOpen("sluice.head"));
        Assert.IsFalse(puzzle.IsSolved);
    }

    [UnityTest]
    public IEnumerator SolvedBefore_LatchesFromTheQuestState_NotFromMemory()
    {
        // Recarregar a cena não pode devolver um puzzle já vencido: a travinha vem do estado.
        BuildSession(BuildLevel());
        Assert.IsTrue(session.ReachNode("hub"));
        Assert.IsTrue(session.ReachNode("line_b.investigate"));
        Assert.IsTrue(session.ReachNode("line_b.puzzle"));

        var puzzle = BuildSluicePuzzle();
        yield return null;

        Assert.IsTrue(puzzle.IsSolved,
            "o nó já estava alcançado, então o puzzle tem de nascer resolvido.");
        Assert.IsFalse(puzzle.CanAct, "resolvido não se refaz.");
    }

    // ---------------------------------------------------------------- o modal

    [UnityTest]
    public IEnumerator OpensOnConversationEnded_NeverOnChoiceMade()
    {
        // A armadilha documentada: PlayerDialogueInteractor.Choose relata a escolha ANTES de
        // encerrar o diálogo, e encerrar chama SetDialogueActive(false). Abrir na escolha pisca o
        // painel sobre um diálogo vivo e o congelamento é atropelado um quadro depois.
        BuildSession(BuildLevel());
        BuildPlayer();
        var puzzle = BuildReceiptPuzzle();
        yield return null;

        var prop = puzzle.GetComponent<PropInteractable>();
        // BeginConversation primeiro: EndConversation sai logo no if (!IsTalking), então sem isto
        // o evento nunca dispara e o teste mediria o nada.
        prop.BeginConversation(player.transform);
        prop.ReportChoice(Opens("line_a"));
        Assert.IsFalse(puzzle.IsOpen, "o painel não pode abrir na escolha, só no fim da conversa.");

        prop.EndConversation();
        yield return null;
        Assert.IsTrue(puzzle.IsOpen, "o painel tinha de abrir ao encerrar a conversa.");
        puzzle.Close();
    }

    [UnityTest]
    public IEnumerator AChoiceForAnotherPuzzle_IsIgnored()
    {
        BuildSession(BuildLevel());
        BuildPlayer();
        var puzzle = BuildReceiptPuzzle();
        yield return null;

        var prop = puzzle.GetComponent<PropInteractable>();
        prop.BeginConversation(player.transform);
        prop.ReportChoice(Opens("line_b"));
        prop.EndConversation();
        yield return null;

        Assert.IsFalse(puzzle.IsOpen, "o recibo não é dono da escolha da linha B.");
    }

    [UnityTest]
    public IEnumerator WhileOpen_FreezesThePlayer_AndRestoresThePreviousValue()
    {
        BuildSession(BuildLevel());
        BuildPlayer();
        var puzzle = BuildReceiptPuzzle();
        yield return null;

        // O valor ANTERIOR, não false: o EndIntro e o pause menu também escrevem esta flag.
        player.ScriptedControl = true;
        puzzle.Open();
        yield return null;
        Assert.IsTrue(puzzle.IsOpen);
        Assert.IsTrue(player.ScriptedControl, "aberto, o jogador fica congelado.");

        puzzle.Close();
        yield return null;
        Assert.IsTrue(player.ScriptedControl,
            "o puzzle tem de devolver o valor que encontrou, não forçar false.");

        player.ScriptedControl = false;
        puzzle.Open();
        yield return null;
        Assert.IsTrue(player.ScriptedControl, "aberto, congelado de novo.");
        puzzle.Close();
        yield return null;
        Assert.IsFalse(player.ScriptedControl, "e devolvido ao false que havia antes.");
    }

    [UnityTest]
    public IEnumerator WhileOpen_PuzzleStatusIsSet_SoEscDoesNotOpenThePause()
    {
        BuildSession(BuildLevel());
        BuildPlayer();
        var puzzle = BuildReceiptPuzzle();
        yield return null;

        Assert.IsFalse(PuzzleStatus.InPuzzle);
        puzzle.Open();
        yield return null;
        Assert.IsTrue(PuzzleStatus.InPuzzle,
            "o PauseMenuController lê isto para o Esc fechar o puzzle em vez de abrir o pause.");

        puzzle.Close();
        yield return null;
        Assert.IsFalse(PuzzleStatus.InPuzzle);
    }

    [UnityTest]
    public IEnumerator WhileOpen_ThePropGoesOffTheAir_SoEDoesNotReopenIt()
    {
        BuildSession(BuildLevel());
        BuildPlayer();
        var puzzle = BuildReceiptPuzzle();
        yield return null;

        var prop = puzzle.GetComponent<PropInteractable>();
        Assert.IsTrue(prop.enabled);

        puzzle.Open();
        yield return null;
        Assert.IsFalse(prop.enabled,
            "PropInteractable é sealed, então não há CanTalk para sobrescrever: desabilitar o " +
            "componente é a única alavanca, e funciona porque CanTalk checa isActiveAndEnabled.");

        puzzle.Close();
        yield return null;
        Assert.IsTrue(prop.enabled, "fechado sem resolver, o objeto volta a ser interagível.");
    }

    [UnityTest]
    public IEnumerator ClosingWithoutAnswering_CostsNoAttempt()
    {
        BuildSession(BuildLevel());
        BuildPlayer();
        var puzzle = BuildReceiptPuzzle();
        yield return null;

        puzzle.Open();
        yield return null;
        puzzle.Close();
        yield return null;

        Assert.AreEqual(0, puzzle.Attempts,
            "sair sem responder não é errar; a ajuda escala por tentativa.");
    }
}
