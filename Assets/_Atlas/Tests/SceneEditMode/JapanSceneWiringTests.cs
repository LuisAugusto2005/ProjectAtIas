using System;
using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The wiring <c>Atlas > Japan > Setup Narrative In Scene</c> puts IN Japan.unity, asserted as invariants (the same
/// idea as <see cref="MesopotamiaSceneWiringTests"/>, which exists because a dialogue once reached a node that did not
/// exist, in silence, and the level simply never opened). Nothing here names a line of dialogue: it checks the shape.
/// </summary>
public class JapanSceneWiringTests
{
    private const string ScenePath = "Assets/_Atlas/CulturalScenes/Japan.unity";
    private const string LevelPath = "Assets/_Atlas/Levels/Japan.asset";
    private static readonly string[] Fragments = { "fragment_a", "fragment_b", "fragment_c" };

    private Scene scene;
    private LevelDefinition level;

    [OneTimeSetUp]
    public void OpenScene()
    {
        // Additive: a Single open would throw away whatever the person running the tests has on screen.
        if (!System.IO.File.Exists(ScenePath)) Assert.Ignore($"'{ScenePath}' does not exist.");
        scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
    }

    [OneTimeTearDown]
    public void CloseScene()
    {
        if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
    }

    // ---------------------------------------------------------------- helpers

    private IEnumerable<T> InScene<T>() where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

    private static IEnumerable<DialogueChoice> ChoicesOf(DialogueAsset dialogue)
    {
        if (dialogue == null) return Enumerable.Empty<DialogueChoice>();
        return (dialogue.nodes ?? Array.Empty<DialogueNode>()).SelectMany(n => n.choices ?? Array.Empty<DialogueChoice>())
            .Concat(dialogue.openers ?? Array.Empty<DialogueChoice>());
    }

    private static IEnumerable<string> NodesReachedBy(DialogueAsset dialogue) =>
        ChoicesOf(dialogue).SelectMany(c => c?.reachesNodes ?? Array.Empty<string>());

    /// <summary>Everything that can make a node happen: dialogue, minigames, the duel, the portal, a POI.</summary>
    private List<string> AllReachedNodes()
    {
        var reached = InScene<InteractableTarget>()
            .Where(t => t.GetComponent<QuestNpcTrigger>() != null)
            .SelectMany(t => NodesReachedBy(t.dialogue))
            .Concat(InScene<QuestNpcTrigger>().SelectMany(t => t.reachesNodes ?? Array.Empty<string>()))
            .Concat(InScene<MinigameStation>().Select(m => m.solvesNode))
            .Concat(InScene<Atlas.Battle.BattleController>().Select(b => b.battleNode))
            .Concat(InScene<LevelExitPortal>().Select(p => p.enabledOnNode));
        if (level != null)
        {
            reached = reached.Concat(level.nodes.Where(n => !string.IsNullOrWhiteSpace(n.triggerPoiId)).Select(n => n.id));
            if (level.nodes.Length > 0) reached = reached.Concat(new[] { level.nodes[0].id }); // LevelSession reaches nodes[0]
        }
        return reached.Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
    }

    private static string Strip(string token) => token.TrimStart('!', ' ');

    private QuestState StateWith(params string[] items)
    {
        var state = new QuestState { Level = level };
        foreach (var id in new[] { "start", "hub" })
        {
            var node = level.FindNode(id);
            if (node != null && state.CanReach(node)) state.Reach(node);
        }
        foreach (var item in items) state.GrantItem(item);
        return state;
    }

    // Per dialogue node, the most options that reach `node`: greetings reuse one menu, so a total would count it once per greeting.
    private static int VisibleReaching(DialogueAsset dialogue, string node, QuestState state) =>
        dialogue.nodes.Max(n => (n.choices ?? Array.Empty<DialogueChoice>()).Count(c =>
            (c.reachesNodes ?? Array.Empty<string>()).Contains(node)
            && ChoiceRequirements.Met(state, c.requiresItems, c.requiresFlags, c.requiresNodes)));

    private DialogueAsset PropDialogue(string objectName)
    {
        var prop = InScene<InteractableTarget>().FirstOrDefault(t => t.name == objectName);
        Assert.IsNotNull(prop, $"'{objectName}' is not in the scene. Run Atlas > Japan > Setup Narrative In Scene.");
        Assert.IsNotNull(prop.dialogue, $"'{objectName}' has no dialogue. Run Atlas > Japan > Update All Content, then Setup Narrative.");
        return prop.dialogue;
    }

    // ---------------------------------------------------------------- the invariants

    [Test]
    public void EveryTalkerWhoseDialogueReachesANode_HasAQuestNpcTrigger()
    {
        var mute = InScene<InteractableTarget>()
            .Where(t => NodesReachedBy(t.dialogue).Any() && t.GetComponent<QuestNpcTrigger>() == null)
            .Select(t => $"{t.name} (dialogue '{t.dialogue.name}')").ToArray();

        Assert.IsEmpty(mute,
            "These objects reach quest nodes through dialogue but have no QuestNpcTrigger: the choice is reported and " +
            "nobody listens, so the node is reached in the void and the line never closes. " +
            "Run Atlas > Japan > Setup Narrative In Scene. " + string.Join(", ", mute));
    }

    [Test]
    public void EveryNodeNamedInTheScene_ExistsInTheLevel()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' did not load.");

        var named = AllReachedNodes()
            .Concat(InScene<QuestGate>().Select(g => g.opensOnNode))
            .Concat(InScene<QuestNodeRelocator>().Select(r => r.movesOnNode))
            .Concat(InScene<QuestNodeActivator>().SelectMany(a => (a.showWhenNodes ?? Array.Empty<string>()).Concat(a.hideWhenNodes ?? Array.Empty<string>())))
            .Concat(InScene<InteractableTarget>().SelectMany(t => ChoicesOf(t.dialogue))
                .SelectMany(c => (c.requiresNodes ?? Array.Empty<string>()).Select(Strip)))
            .Where(id => !string.IsNullOrEmpty(id)).Distinct();

        var missing = named.Where(id => level.FindNode(id) == null).ToArray();
        Assert.IsEmpty(missing,
            "Something in the scene names a node that is not in the level graph. A renamed node breaks nothing at compile " +
            "time: the line just never closes. Orphans: " + string.Join(", ", missing));
    }

    [Test]
    public void EverySpeakingNpc_ReachesTheNewsOnHello()
    {
        Assert.IsNotNull(level.FindNode("vale.news"), "The node 'vale.news' is missing from the level.");
        var people = InScene<NpcDialogue>().ToArray();
        Assert.IsNotEmpty(people, "No NpcDialogue in the scene.");

        var silent = people
            .Where(p => p.GetComponent<QuestNpcTrigger>() == null
                        || !(p.GetComponent<QuestNpcTrigger>().reachesNodes ?? Array.Empty<string>()).Contains("vale.news"))
            .Select(p => p.name).ToArray();
        Assert.IsEmpty(silent,
            "These people do not reach 'vale.news' on hello, so finding them does not close the first quest. " +
            "Run Atlas > Japan > Setup Narrative In Scene. " + string.Join(", ", silent));
    }

    [Test]
    public void EveryMinigameStation_IsConfiguredAndSolvesARealNode()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' did not load.");
        var stations = InScene<MinigameStation>().ToArray();
        foreach (var expected in new[] { "line_a.forged", "line_b.lit", "line_c.purified", "final_puzzle" })
            Assert.IsTrue(stations.Any(s => s.solvesNode == expected), $"No minigame station solves '{expected}'.");

        foreach (var station in stations)
        {
            Assert.IsNotNull(level.FindNode(station.solvesNode), $"'{station.name}' solves '{station.solvesNode}', which is not in the graph.");
            switch (station.kind)
            {
                case MinigameKind.Sequence:
                    Assert.GreaterOrEqual(station.sequenceSteps.Count(s => !string.IsNullOrWhiteSpace(s)), 2,
                        $"'{station.name}' is a sequence with fewer than two steps: there is nothing to put in order.");
                    break;
                case MinigameKind.Balance:
                    Assert.Greater(station.balanceSeconds, 0f, $"'{station.name}' asks for zero seconds of balance: it solves itself.");
                    Assert.That(station.balanceTolerance, Is.GreaterThan(0f).And.LessThan(1f), $"'{station.name}' has no usable balance band.");
                    Assert.Greater(station.balanceDrift, 0f, $"'{station.name}' has no drift: the beam sits still.");
                    break;
                case MinigameKind.Receipt:
                    Assert.AreEqual(station.lineLabels.Length, station.lineCounts.Length, $"'{station.name}': receipt labels and counts differ.");
                    break;
                case MinigameKind.Mosaic:
                    Assert.Greater(station.mosaicSize.x * station.mosaicSize.y, 0, $"'{station.name}' is a zero-size mosaic.");
                    break;
                default:
                    Assert.Fail($"'{station.name}' is a kind this test does not know yet.");
                    break;
            }
            // On a person or a prop with a matrix of states the station must not mute its host.
            Assert.IsFalse(station.ownsTarget, $"'{station.name}': ownsTarget would silence its host before and after the line.");
            Assert.IsNotEmpty(station.opensOnChoice, $"'{station.name}' opens on any goodbye: it needs an opensOnChoice id.");
        }
    }

    [Test]
    public void TheBridgeGate_OpensOnARealNode_AndOneFragmentIsEnoughToReachIt()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' did not load.");
        var gate = InScene<QuestGate>().FirstOrDefault(g => g.opensOnNode == "sea_torii_gate");
        Assert.IsNotNull(gate, "No QuestGate opens on 'sea_torii_gate': the bridge is open from the start (or the node was renamed).");
        Assert.IsNotNull(level.FindNode("sea_torii_gate"), "The node 'sea_torii_gate' is missing from the graph.");
        Assert.IsNotEmpty(gate.blockers, "The bridge gate has no blocker collider.");

        var dialogue = PropDialogue("Torii do Mar");
        var node = level.FindNode("sea_torii_gate");
        foreach (var fragment in Fragments)
        {
            var state = StateWith(fragment);
            Assert.AreEqual(1, VisibleReaching(dialogue, "sea_torii_gate", state),
                $"Holding only {fragment}, the Torii do Mar must offer exactly one way to open the bridge.");
            Assert.IsTrue(state.CanReach(node), $"With {fragment} the node 'sea_torii_gate' is not reachable.");
        }
        Assert.AreEqual(1, VisibleReaching(dialogue, "sea_torii_gate", StateWith(Fragments)),
            "Holding all three fragments, the Torii do Mar must still offer exactly one option (each carries '!' guards).");
    }

    [Test]
    public void TheSacredRock_NeedsAllThreeFragments()
    {
        var dialogue = PropDialogue("Rocha Sagrada");
        var opening = ChoicesOf(dialogue).Where(c => c.opensPuzzle == "final").ToArray();
        Assert.IsNotEmpty(opening, "No choice on the Rocha Sagrada opens the 'final' puzzle.");
        foreach (var choice in opening)
            foreach (var fragment in Fragments)
                Assert.That(choice.requiresItems ?? Array.Empty<string>(), Has.Member(fragment),
                    $"The choice '{choice.text}' opens the final puzzle without requiring {fragment}: the sakaki needs all three.");
    }

    [Test]
    public void TheDuel_IsWiredToTheJapanBattle()
    {
        var controller = InScene<Atlas.Battle.BattleController>().FirstOrDefault();
        Assert.IsNotNull(controller, "No BattleController in the scene. Run Atlas > Battle > Setup Japan Battle.");
        Assert.IsNotNull(controller.definition, "The BattleController has no BattleDefinition.");
        StringAssert.Contains("Japan", controller.definition.name, "The duel carries another level's definition.");
        Assert.AreEqual("battle", controller.battleNode);
        Assert.IsFalse(controller.ignoreQuestRequirements, "The duel still ignores the quest: it would start without the sacred rock.");

        // BossArena lives in the predefined assembly, which this test assembly cannot reference: find it by type name.
        var arena = InScene<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "BossArena");
        Assert.IsNotNull(arena, "No BossArena in the scene.");
        // The arena stays disarmed in the scene: the controller arms it once `battle`'s requirements are met.
        Assert.Greater(controller.onUnlocked.GetPersistentEventCount(), 0, "BattleController.onUnlocked does not arm the arena.");
        var started = (UnityEngine.Events.UnityEvent)arena.GetType().GetField("onFightStarted").GetValue(arena);
        Assert.Greater(started.GetPersistentEventCount(), 0, "BossArena.onFightStarted does not begin the duel.");
    }
}
