using System.Collections;
using System.Reflection;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// A minigame station only answers when its node can be reached, solving reaches the node, and closing early
/// loses no progress.
/// </summary>
public sealed class MinigameStationTests
{
    private LevelDefinition level;
    private DialogueAsset dialogue;
    private GameObject sessionGo, stationGo;
    private LevelSession session;
    private PropInteractable prop;
    private MinigameStation station;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "start" },
            new QuestNodeDefinition { id = "line_a.clay", requiredNodes = new[] { "start" } },
            new QuestNodeDefinition { id = "line_a.puzzle", requiredNodes = new[] { "line_a.clay" } },
            new QuestNodeDefinition { id = "courtyard", requiredNodes = new[] { "start" } },
            new QuestNodeDefinition { id = "final_puzzle", requiredNodes = new[] { "courtyard" } },
            new QuestNodeDefinition { id = "line_b.contact", requiredNodes = new[] { "start" } },
            new QuestNodeDefinition { id = "line_b.water", requiredNodes = new[] { "line_b.contact" } },
        };

        sessionGo = new GameObject("Level Session");
        sessionGo.SetActive(false); // the definition must be in place before Awake
        session = sessionGo.AddComponent<LevelSession>();
        typeof(LevelSession).GetField("definition", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(session, level);
        sessionGo.SetActive(true);

        dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
        dialogue.nodes = new[] { new DialogueNode { text = "A argila está pronta.", choices = new[] { new DialogueChoice { text = "Começar" } } } };

        stationGo = new GameObject("Receipt Station");
        stationGo.AddComponent<BoxCollider>();
        prop = stationGo.AddComponent<PropInteractable>();
        prop.dialogue = dialogue;
        station = stationGo.AddComponent<MinigameStation>();
        station.kind = MinigameKind.Receipt;
        station.solvesNode = "line_a.puzzle";
        station.lineLabels = new[] { "Rações dos pedreiros" };
        station.lineCounts = new[] { 12 };
        station.solvedHoldSeconds = 0.05f;
        yield return null; // Start
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(stationGo);
        Object.Destroy(sessionGo);
        Object.Destroy(dialogue);
        Object.Destroy(level);
        foreach (var es in Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None))
            Object.Destroy(es.gameObject);
    }

    /// <summary>
    /// One frame of a player who keeps correcting towards the middle. A push is faster than the
    /// fall, so holding one direction the whole time throws the beam out the other side — that is
    /// the game, and it is why this lets go once the beam is centred.
    /// </summary>
    private static void Correct(WaterBalancePuzzle beam) =>
        beam.Tick(1f / 60f, beam.Tilt > 0.03f ? -1 : beam.Tilt < -0.03f ? 1 : 0);

    private IEnumerator WaitClosed()
    {
        for (float t = 0f; station.IsOpen && t < 3f; t += Time.unscaledDeltaTime) yield return null;
    }

    [UnityTest]
    public IEnumerator TheStationWaitsForItsNode_AndSolvingReachesIt()
    {
        Assert.IsFalse(prop.enabled, "no prompt before the clay is delivered");
        station.Open();
        Assert.IsFalse(station.IsOpen, "a solve now would be dropped, so it does not open");

        session.ReachNode("line_a.clay");
        Assert.IsTrue(prop.enabled);

        station.Open();
        Assert.IsTrue(station.IsOpen);
        Assert.IsTrue(MinigameStatus.IsOpen);

        station.Receipt.Press(CountSign.Circle);
        station.Receipt.Press(CountSign.SmallNotch);
        station.Receipt.Press(CountSign.SmallNotch);
        Assert.AreEqual(ReceiptCheck.Correct, station.Receipt.Check());
        yield return WaitClosed();

        Assert.IsFalse(station.IsOpen);
        Assert.IsFalse(MinigameStatus.IsOpen);
        Assert.IsTrue(session.State.HasReached("line_a.puzzle"));
        Assert.IsFalse(prop.enabled, "the desk is just a desk afterwards");
    }

    [UnityTest]
    public IEnumerator ClosingEarly_LeavesTheNodeOpen_AndKeepsTheProgress()
    {
        station.lineCounts = new[] { 12, 60 };
        session.ReachNode("line_a.clay");
        station.Open();
        station.Receipt.Press(CountSign.Circle);
        station.Receipt.Press(CountSign.SmallNotch);
        station.Receipt.Press(CountSign.SmallNotch);
        station.Receipt.Check();
        station.Receipt.Press(CountSign.Circle);
        station.Close();
        yield return null;

        Assert.IsFalse(MinigameStatus.IsOpen);
        Assert.IsFalse(session.State.HasReached("line_a.puzzle"));

        station.Open();
        Assert.AreEqual(1, station.Receipt.Line, "the finished line stays finished");
        Assert.AreEqual(10, station.Receipt.Total, "the signs on the clay stay pressed");
        station.Close();
    }

    [UnityTest]
    public IEnumerator ClosingEarly_KeepsThePlacedCones()
    {
        station.kind = MinigameKind.Mosaic;
        station.solvesNode = "final_puzzle";
        session.ReachNode("courtyard");
        station.Open();
        var mosaic = station.Mosaic;
        int gap = 0;
        while (!mosaic.IsGap(gap)) gap++;
        mosaic.Cycle(gap);
        var placed = mosaic.At(gap);
        station.Close();
        yield return null;

        station.Open();
        Assert.AreSame(mosaic, station.Mosaic);
        Assert.AreEqual(placed, station.Mosaic.At(gap));
        station.Close();
    }

    [UnityTest]
    public IEnumerator Closing_RestoresTheScriptedStateItFound()
    {
        var playerGo = new GameObject("Player");
        playerGo.SetActive(false);
        var player = playerGo.AddComponent<PlayerController>();
        player.ScriptedControl = true; // another system already drives the player
        playerGo.SetActive(true);
        try
        {
            session.ReachNode("line_a.clay");
            station.Open();
            Assert.IsTrue(player.ScriptedControl);
            station.Close();
            Assert.IsTrue(player.ScriptedControl, "closing must not free a player someone else froze");

            player.ScriptedControl = false;
            station.Open();
            Assert.IsTrue(player.ScriptedControl);
            station.Close();
            Assert.IsFalse(player.ScriptedControl);
        }
        finally
        {
            Object.Destroy(playerGo);
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator EndingTheConversation_OpensTheMinigame()
    {
        session.ReachNode("line_a.clay");
        prop.BeginConversation(null);
        prop.EndConversation();
        yield return null;
        yield return null;

        Assert.IsTrue(station.IsOpen);
        station.Close();
    }

    /// <summary>
    /// The shaduf. The board reads the keyboard, which a test cannot press, so the beam is held by
    /// ticking the rules directly — the same thing <c>BalanceBoard.Tick</c> does every frame.
    /// </summary>
    [UnityTest]
    public IEnumerator TheShaduf_SolvesLineBOnceTheBeamHasBeenHeldLevel()
    {
        station.kind = MinigameKind.Balance;
        station.solvesNode = "line_b.water";
        station.balanceSeconds = 1f;
        session.ReachNode("line_b.contact");
        station.Open();
        Assert.IsNotNull(station.Balance, "abrir a estação de equilíbrio cria a viga");

        var beam = station.Balance;
        Assert.IsFalse(session.State.HasReached("line_b.water"),
            "abrir não resolve: a água só sobe enquanto alguém segura a viga");
        for (float t = 0f; t < 4f && !beam.IsSolved; t += 1f / 60f) Correct(beam);
        Assert.IsTrue(beam.IsSolved);
        yield return WaitClosed();

        Assert.IsTrue(session.State.HasReached("line_b.water"));
    }

    [UnityTest]
    public IEnumerator TheShaduf_KeepsTheBeamWhenClosedEarly()
    {
        station.kind = MinigameKind.Balance;
        station.solvesNode = "line_b.water";
        station.balanceSeconds = 10f;
        session.ReachNode("line_b.contact");
        station.Open();

        var beam = station.Balance;
        for (int i = 0; i < 60; i++) Correct(beam);
        float banked = beam.Held;
        Assert.Greater(banked, 0f);

        station.Close();
        yield return null;
        station.Open();

        Assert.AreSame(beam, station.Balance,
            "fechar o painel no meio da subida não derruba a água já levantada");
        Assert.AreEqual(banked, station.Balance.Held, 0.001f);
        station.Close();
    }

    [UnityTest]
    public IEnumerator TheMosaic_SolvesTheFinalPuzzle()
    {
        station.kind = MinigameKind.Mosaic;
        station.solvesNode = "final_puzzle";
        session.ReachNode("courtyard");
        station.Open();
        Assert.IsNotNull(station.Mosaic);

        var mosaic = station.Mosaic;
        for (int i = 0; i < mosaic.CellCount; i++)
            while (mosaic.IsGap(i) && mosaic.At(i) != mosaic.Expected(i)) mosaic.Cycle(i);
        yield return WaitClosed();

        Assert.IsTrue(session.State.HasReached("final_puzzle"));
    }
}
