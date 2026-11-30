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
/// The wiring <c>Atlas > Greece > Setup Narrative In Scene</c> puts IN Greece.unity, asserted as invariants (the same
/// idea as <see cref="JapanSceneWiringTests"/>). Nothing here names a line of dialogue: it checks the shape.
/// </summary>
public class GreeceSceneWiringTests
{
    private const string ScenePath = "Assets/_Atlas/CulturalScenes/Greece.unity";
    private const string LevelPath = "Assets/_Atlas/Levels/Greece.asset";
    private static readonly string[] Fragments = { "fragment_a", "fragment_b", "fragment_c" };

    private Scene scene;
    private LevelDefinition level;

    [OneTimeSetUp]
    public void OpenScene()
    {
        if (!System.IO.File.Exists(ScenePath)) Assert.Ignore($"'{ScenePath}' does not exist.");
        scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
    }

    [OneTimeTearDown]
    public void CloseScene()
    {
        if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
    }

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

    private static int VisibleReaching(DialogueAsset dialogue, string node, QuestState state) =>
        dialogue.nodes.Max(n => (n.choices ?? Array.Empty<DialogueChoice>()).Count(c =>
            (c.reachesNodes ?? Array.Empty<string>()).Contains(node)
            && ChoiceRequirements.Met(state, c.requiresItems, c.requiresFlags, c.requiresNodes)));

    private DialogueAsset PropDialogue(string objectName)
    {
        var prop = InScene<InteractableTarget>().FirstOrDefault(t => t.name == objectName);
        Assert.IsNotNull(prop, $"'{objectName}' is not in the scene. Run Atlas > Greece > Setup Narrative In Scene.");
        Assert.IsNotNull(prop.dialogue, $"'{objectName}' has no dialogue. Run Atlas > Greece > Update All Content, then Setup Narrative.");
        return prop.dialogue;
    }

    [Test]
    public void EveryNodeNamedInTheScene_ExistsInTheLevel()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' did not load.");
        var named = InScene<InteractableTarget>().SelectMany(t => ChoicesOf(t.dialogue))
            .SelectMany(c => (c.reachesNodes ?? Array.Empty<string>()).Concat((c.requiresNodes ?? Array.Empty<string>()).Select(n => n.TrimStart('!'))))
            .Concat(InScene<QuestNpcTrigger>().SelectMany(t => t.reachesNodes ?? Array.Empty<string>()))
            .Concat(InScene<MinigameStation>().Select(m => m.solvesNode))
            .Concat(InScene<QuestGate>().Select(g => g.opensOnNode))
            .Concat(InScene<QuestNodeRelocator>().Select(r => r.movesOnNode))
            .Concat(InScene<QuestNodeActivator>().SelectMany(a => (a.showWhenNodes ?? Array.Empty<string>()).Concat(a.hideWhenNodes ?? Array.Empty<string>())))
            .Concat(InScene<LevelExitPortal>().Select(p => p.enabledOnNode))
            .Where(id => !string.IsNullOrEmpty(id)).Distinct();

        var missing = named.Where(id => level.FindNode(id) == null).ToArray();
        Assert.IsEmpty(missing, "Something in the scene names a node that is not in the level graph: " + string.Join(", ", missing));

        var mute = InScene<InteractableTarget>()
            .Where(t => NodesReachedBy(t.dialogue).Any() && t.GetComponent<QuestNpcTrigger>() == null)
            .Select(t => t.name).ToArray();
        Assert.IsEmpty(mute, "These reach nodes through dialogue but have no QuestNpcTrigger, so nobody listens: " + string.Join(", ", mute));
    }

    [Test]
    public void EverySpeakingNpc_ReachesTheNewsOnHello()
    {
        Assert.IsNotNull(level.FindNode("hellas.news"), "The node 'hellas.news' is missing from the level.");
        var silent = InScene<NpcDialogue>()
            .Where(p => p.GetComponent<QuestNpcTrigger>() == null
                        || !(p.GetComponent<QuestNpcTrigger>().reachesNodes ?? Array.Empty<string>()).Contains("hellas.news"))
            .Select(p => p.name).ToArray();
        Assert.IsEmpty(silent, "These people do not reach 'hellas.news' on hello: " + string.Join(", ", silent));
    }

    [Test]
    public void EveryMinigameStation_IsConfiguredAndSolvesARealNode()
    {
        var stations = InScene<MinigameStation>().ToArray();
        foreach (var expected in new[] { "line_a.counted", "line_b.phalanx", "line_c.symbols", "final_puzzle" })
            Assert.IsTrue(stations.Any(s => s.solvesNode == expected), $"No minigame station solves '{expected}'.");

        foreach (var station in stations)
        {
            Assert.IsNotNull(level.FindNode(station.solvesNode), $"'{station.name}' solves '{station.solvesNode}', which is not in the graph.");
            switch (station.kind)
            {
                case MinigameKind.Sequence:
                    Assert.GreaterOrEqual(station.sequenceSteps.Count(s => !string.IsNullOrWhiteSpace(s)), 2, $"'{station.name}': nothing to order.");
                    break;
                case MinigameKind.Balance:
                    Assert.Greater(station.balanceSeconds, 0f, $"'{station.name}' solves itself.");
                    Assert.That(station.balanceTolerance, Is.GreaterThan(0f).And.LessThan(1f), $"'{station.name}' has no usable band.");
                    break;
                case MinigameKind.Match:
                    Assert.GreaterOrEqual(station.matchPlaces.Length, 2, $"'{station.name}': a match needs two places.");
                    Assert.AreEqual(station.matchThings.Length, station.matchKey.Length, $"'{station.name}': one key per thing.");
                    Assert.IsTrue(station.matchKey.All(k => k >= 0 && k < station.matchPlaces.Length), $"'{station.name}': a key points nowhere.");
                    // Every place gets something, or the player can never be sure an empty pile is right.
                    for (int p = 0; p < station.matchPlaces.Length; p++)
                        Assert.Contains(p, station.matchKey, $"'{station.name}': nothing belongs to '{station.matchPlaces[p]}'.");
                    break;
                default:
                    Assert.Fail($"'{station.name}' is a kind this test does not know yet.");
                    break;
            }
            Assert.IsFalse(station.ownsTarget, $"'{station.name}': ownsTarget would silence its host before and after the line.");
            Assert.IsNotEmpty(station.opensOnChoice, $"'{station.name}' opens on any goodbye: it needs an opensOnChoice id.");
        }
    }

    [Test]
    public void TheStairGate_OpensOnARealNode_AndOneBranchIsEnough()
    {
        var gate = InScene<QuestGate>().FirstOrDefault(g => g.opensOnNode == "stair_gate");
        Assert.IsNotNull(gate, "No QuestGate opens on 'stair_gate': the mountain stair is open from the start.");
        Assert.IsNotEmpty(gate.blockers, "The stair gate has no blocker collider.");

        var dialogue = PropDialogue("Marco da Trégua");
        foreach (var fragment in Fragments)
            Assert.AreEqual(1, VisibleReaching(dialogue, "stair_gate", StateWith(fragment)),
                $"Holding only {fragment}, the truce stone must offer exactly one way to open the stair.");
        Assert.AreEqual(1, VisibleReaching(dialogue, "stair_gate", StateWith(Fragments)),
            "Holding all three branches, the truce stone must still offer exactly one option.");
    }

    [Test]
    public void TheFallenColumn_NeedsAllThreeBranches()
    {
        var opening = ChoicesOf(PropDialogue("Coluna Caída")).Where(c => c.opensPuzzle == "final").ToArray();
        Assert.IsNotEmpty(opening, "No choice on the Coluna Caída opens the 'final' puzzle.");
        foreach (var choice in opening)
            foreach (var fragment in Fragments)
                Assert.That(choice.requiresItems ?? Array.Empty<string>(), Has.Member(fragment),
                    $"The choice '{choice.text}' opens the final puzzle without {fragment}: the crown needs all three.");
    }

    [Test]
    public void TheDuel_IsWiredToTheGreeceBattle()
    {
        var controller = InScene<Atlas.Battle.BattleController>().FirstOrDefault();
        Assert.IsNotNull(controller, "No BattleController in the scene. Run Atlas > Battle > Setup Greece Battle.");
        Assert.IsNotNull(controller.definition, "The BattleController has no BattleDefinition.");
        StringAssert.Contains("Greece", controller.definition.name, "The duel carries another level's definition.");
        Assert.AreEqual("battle", controller.battleNode);
        Assert.IsFalse(controller.ignoreQuestRequirements, "The duel ignores the quest: it would start without the crown.");
        Assert.Greater(controller.onUnlocked.GetPersistentEventCount(), 0, "BattleController.onUnlocked does not arm the arena.");
    }
}
