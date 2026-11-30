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
/// The wiring <c>Atlas &gt; Brazil &gt; Setup Narrative In Scene</c> puts IN Brazil.unity, asserted as invariants (the
/// same idea as <see cref="MesopotamiaSceneWiringTests"/>, which exists because a dialogue once reached a node that did
/// not exist, in silence, and the level simply never opened). Nothing here names a line of dialogue: it checks the shape.
/// </summary>
public class BrazilSceneWiringTests
{
    private const string ScenePath = "Assets/_Atlas/CulturalScenes/Brazil.unity";
    private const string LevelPath = "Assets/_Atlas/Levels/Brazil.asset";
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
            "Run Atlas > Brazil > Setup Narrative In Scene. " + string.Join(", ", mute));
    }

    [Test]
    public void EveryNodeNamedInTheScene_ExistsInTheLevel()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' did not load.");

        var named = AllReachedNodes()
            .Concat(InScene<QuestGate>().SelectMany(g => new[] { g.opensOnNode, g.closesOnNode }))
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

    /// <summary>
    /// Nobody reaches a node by being greeted. Brazil follows Uruk, not Japan: progress comes from a choice, and a
    /// leftover demo NPC must not be able to open anything by saying hello.
    /// </summary>
    [Test]
    public void NobodyReachesANodeByBeingGreeted()
    {
        var people = InScene<NpcDialogue>().ToArray();
        Assert.IsNotEmpty(people, "No NpcDialogue in the scene.");

        var chatty = people
            .Select(p => p.GetComponent<QuestNpcTrigger>())
            .Where(t => t != null && (t.reachesNodes ?? Array.Empty<string>()).Any(n => !string.IsNullOrEmpty(n)))
            .Select(t => $"{t.name} -> {string.Join("/", t.reachesNodes)}").ToArray();
        Assert.IsEmpty(chatty,
            "These people reach a node just by being greeted. In Uruk a leftover demo NPC opened the city gate that " +
            "way. Run Atlas > Brazil > Setup Narrative In Scene. " + string.Join(", ", chatty));
    }

    [Test]
    public void EveryMinigameStation_IsConfiguredAndSolvesARealNode()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' did not load.");
        var stations = InScene<MinigameStation>().ToArray();
        foreach (var expected in new[] { "line_a.farinha", "line_b.canoa", "line_c.pintura", "side.escambo.conta" })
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
                    Assert.IsNotEmpty(station.lineLabels, $"'{station.name}' is a receipt with nothing to count.");
                    break;
                case MinigameKind.Mosaic:
                    Assert.Greater(station.mosaicSize.x * station.mosaicSize.y, 0, $"'{station.name}' is a zero-size mosaic.");
                    break;
                default:
                    Assert.Fail($"'{station.name}' is a kind this test does not know yet.");
                    break;
            }
            // Every station in this level lives on a person or on a prop with states of its own, where owning the
            // target would mute the host before and after the line. The one station that owned its target was the
            // ritual on the mound, and that puzzle is gone: the crater is open and the duel needs no ritual.
            Assert.IsFalse(station.ownsTarget, $"'{station.name}': ownsTarget would silence its host before and after the line.");
            Assert.IsNotEmpty(station.opensOnChoice, $"'{station.name}' opens on any goodbye: it needs an opensOnChoice id.");
        }
    }

    /// <summary>
    /// Nothing in this level is behind a door — the village, the roça, the river, the grove AND the crater are all
    /// places, not steps. There was a crystal gate on the ramp that refused the player until they had learnt
    /// something; it is gone, and a new <see cref="QuestGate"/> appearing here means it came back.
    /// </summary>
    [Test]
    public void TheWholeLevelIsOpen_IncludingTheCrater()
    {
        var gates = InScene<QuestGate>().ToArray();
        Assert.IsEmpty(gates,
            "Brazil has no locked door: the crater can be entered at any moment and the duel attempted unprepared. " +
            "Gates found: " + string.Join(", ", gates.Select(g => $"{g.name} (closes {g.closesOnNode}, opens {g.opensOnNode})")));
    }

    /// <summary>
    /// The duel is armed from the first minute: <c>battle</c> requires nothing but <c>start</c>, so
    /// <c>BattleController.CheckUnlock</c> arms the arena at load. What the quests give is not permission to
    /// enter, it is the advantage inside — the fragments are the "Lembrar" command, the decisions are its
    /// bonuses, the side quests are the "Itens" and each teaching node reached is one more question.
    /// </summary>
    [Test]
    public void TheDuel_IsOpenFromTheStart_AndTheQuestsOnlyMakeItEasier()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' did not load.");
        var battle = level.FindNode("battle");
        Assert.IsNotNull(battle, "The node 'battle' is missing from the graph.");
        CollectionAssert.AreEquivalent(new[] { "start" }, battle.requiredNodes,
            "The duel must be reachable from the first minute: anything else in 'battle'.requiredNodes locks the " +
            "arena shut until that node, because the BattleController arms the arena off these requirements.");

        var fresh = new QuestState { Level = level };
        fresh.Reach(level.nodes[0]);
        Assert.IsTrue(fresh.CanReach(battle), "A player who has only just woken up cannot reach 'battle'.");

        // The advantage: every fragment is a memory, and no memory is free of its item.
        var definition = InScene<Atlas.Battle.BattleController>().FirstOrDefault()?.definition;
        Assert.IsNotNull(definition, "No BattleController with a definition in the scene.");
        foreach (var fragment in Fragments)
            Assert.IsTrue(definition.memories.Any(m => m.itemId == fragment),
                $"No battle memory is locked to '{fragment}': finishing that line would buy nothing in the duel.");
    }

    /// <summary>
    /// The mission to go down and face Tupã is the last thing the level hands out, and it is handed out by
    /// <c>showWhenNodes</c> — never by a requirement on the node, which would close the crater.
    /// </summary>
    [Test]
    public void TheTrovaoQuest_IsOfferedOnlyWhenEveryLineIsDone()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' did not load.");
        var quest = level.quests.FirstOrDefault(q => q.id == "trovao");
        Assert.IsNotNull(quest, "The quest 'trovao' is missing from the level asset.");
        CollectionAssert.AreEquivalent(new[] { "line_a.complete", "line_b.complete", "line_c.complete" },
            quest.showWhenNodes,
            "'Enfrentar Tupã' is only offered once the three lines are finished. It stays hidden, not locked: " +
            "a player who goes down early still fights, and the quest then shows because it is active.");
    }

    [Test]
    public void TheDuel_IsWiredToTheBrazilBattle()
    {
        var controller = InScene<Atlas.Battle.BattleController>().FirstOrDefault();
        Assert.IsNotNull(controller, "No BattleController in the scene. Run Atlas > Battle > Setup Brazil Battle.");
        Assert.IsNotNull(controller.definition, "The BattleController has no BattleDefinition.");
        StringAssert.Contains("Brazil", controller.definition.name, "The duel carries another level's definition.");
        Assert.AreEqual("battle", controller.battleNode);
        Assert.IsFalse(controller.ignoreQuestRequirements,
            "The duel is a real run: it must read the player's own quest state, or 'Lembrar' and 'Perguntar' " +
            "would be handed out whole and finishing the lines would change nothing.");

        // BossArena lives in the predefined assembly, which this test assembly cannot reference: find it by type name.
        var arena = InScene<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "BossArena");
        Assert.IsNotNull(arena, "No BossArena in the scene.");
        // The arena stays disarmed in the scene: the controller arms it once `battle`'s requirements are met.
        Assert.Greater(controller.onUnlocked.GetPersistentEventCount(), 0, "BattleController.onUnlocked does not arm the arena.");
        var started = (UnityEngine.Events.UnityEvent)arena.GetType().GetField("onFightStarted").GetValue(arena);
        Assert.Greater(started.GetPersistentEventCount(), 0, "BossArena.onFightStarted does not begin the duel.");
    }
}
