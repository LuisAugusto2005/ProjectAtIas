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
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays each level end to end as data, the way the player would: talk to everyone (the real dialogue assets, their
/// openers and visible choices), solve the minigames asked for, walk into the points of interest, win the duel — once
/// per combination of decisions. Then a second pass checks that every E prompt can actually be reached on foot.
/// <para>
/// Both exist because of real failures: a side quest whose step had no objective, so the tracker and the trail had
/// nowhere to point; and the harbour lantern, whose interaction box sat inside a stone lantern wider than the reach
/// of the E key, so the line could never be finished. Neither was visible to the wiring tests.
/// </para>
/// </summary>
public sealed class LevelPlaythroughTests
{
    public static IEnumerable<TestCaseData> Levels()
    {
        yield return new TestCaseData("Assets/_Atlas/CulturalScenes/Japan.unity", "Assets/_Atlas/Levels/Japan.asset").SetName("{m}(Japan)");
        yield return new TestCaseData("Assets/_Atlas/CulturalScenes/Mesopotamia.unity", "Assets/_Atlas/Levels/Mesopotamia.asset").SetName("{m}(Mesopotamia)");
        yield return new TestCaseData("Assets/_Atlas/CulturalScenes/Greece.unity", "Assets/_Atlas/Levels/Greece.asset").SetName("{m}(Greece)");
    }

    // ---------------------------------------------------------------- the playthrough

    [TestCaseSource(nameof(Levels))]
    public void EveryQuestCanBeFinished_InEveryCombinationOfDecisions(string scenePath, string levelPath)
    {
        var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(levelPath);
        Assert.IsNotNull(level, $"'{levelPath}' did not load.");
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var world = new World(scene);
            var decisions = DecisionFlags(world);
            var everReached = new HashSet<string>();
            var problems = new List<string>();

            for (int mask = 0; mask < 1 << decisions.Count; mask++)
            {
                var policy = new Dictionary<string, bool>();
                for (int i = 0; i < decisions.Count; i++) policy[decisions[i]] = (mask & (1 << i)) != 0;
                string label = decisions.Count == 0 ? "" : " [" + string.Join(", ", policy.Select(p => p.Key + "=" + p.Value)) + "]";

                var run = new Playthrough(level, world, policy);
                run.Play();
                everReached.UnionWith(run.State.reachedNodes);
                problems.AddRange(run.Problems.Select(p => p + label));

                if (!run.State.HasReached("ending")) problems.Add($"the level cannot be finished: 'ending' was never reached{label}. Stuck at: {run.Stuck()}");
                foreach (var quest in level.quests)
                    if (QuestProgress.Status(level, run.State, quest) != QuestStageStatus.Complete)
                        problems.Add($"quest '{quest.id}' cannot be completed{label}. Missing: " +
                                     string.Join(", ", quest.subQuests.SelectMany(c => c.nodeIds).Where(n => !run.State.HasReached(n))));
            }

            foreach (var node in level.nodes.Where(n => !everReached.Contains(n.id)))
                problems.Add($"node '{node.id}' is never reached in any playthrough");

            Assert.IsEmpty(problems.Distinct().ToList(), "\n" + string.Join("\n", problems.Distinct()));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    /// <summary>Every step a quest shows past its first must say what to do, or the tracker and the trail go blank.</summary>
    [TestCaseSource(nameof(Levels))]
    public void EveryTrackedStep_HasAnObjective(string scenePath, string levelPath)
    {
        var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(levelPath);
        var missing = new List<string>();
        foreach (var quest in level.quests)
            foreach (var child in quest.subQuests)
                for (int i = 0; i < child.nodeIds.Length; i++)
                {
                    // A side quest's first node is how it starts (a talk, a wrong answer): nothing to track yet.
                    if (quest.sideQuest && i == 0) continue;
                    var node = level.FindNode(child.nodeIds[i]);
                    if (node != null && string.IsNullOrWhiteSpace(node.objectiveText)) missing.Add($"{quest.id}/{child.id}: {node.id}");
                }
        Assert.IsEmpty(missing, "Steps with no objective (the tracker shows nothing, the trail cannot guide):\n" + string.Join("\n", missing));
    }

    // ---------------------------------------------------------------- every E can be reached

    [TestCaseSource(nameof(Levels))]
    public void EveryInteractable_CanBeReachedOnFoot(string scenePath, string levelPath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        var hidden = new List<GameObject>();
        try
        {
            if (NavMesh.CalculateTriangulation().vertices.Length == 0)
                Assert.Inconclusive($"'{scene.name}' has no NavMesh loaded: run Atlas > Quest Trail > Add To Current Scene.");
            var interactor = InScene<PlayerDialogueInteractor>(scene).FirstOrDefault();
            Assert.IsNotNull(interactor, "No PlayerDialogueInteractor in the scene.");
            float range = interactor.interactionRange - 0.15f; // a little margin: nobody stands exactly at the limit
            var spawn = interactor.transform.position;
            Assert.IsTrue(NavMesh.SamplePosition(spawn, out var start, 4f, NavMesh.AllAreas), "The spawn is not on the NavMesh.");

            var unreachable = new List<string>();
            foreach (var target in InScene<InteractableTarget>(scene).Where(t => t.dialogue != null))
            {
                // NPCs hidden until a node (the castaway, the king on the ziggurat) are checked where they will appear.
                for (var t = target.transform; t != null; t = t.parent)
                    if (!t.gameObject.activeSelf) { hidden.Add(t.gameObject); t.gameObject.SetActive(true); }
                if (!target.enabled) continue; // a minigame station that owns its target switches it on itself
                if (!StandingSpot(target, range, interactor.obstructionMask, start.position, out string why))
                    unreachable.Add($"'{Path(target.transform)}': {why}");
            }
            Assert.IsEmpty(unreachable, "Interactables nobody can use:\n" + string.Join("\n", unreachable));
        }
        finally
        {
            foreach (var go in hidden) if (go != null) go.SetActive(false);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>
    /// Is there a walkable spot, connected to the spawn, from which the interactor would offer this target — by the
    /// interactor's own distance and line-of-sight rules?
    /// </summary>
    private static bool StandingSpot(InteractableTarget target, float range, LayerMask obstruction, Vector3 start, out string why)
    {
        why = "no walkable ground within reach";
        var centre = target.transform.position;
        var path = new NavMeshPath();
        bool sawGround = false, sawClose = false;
        for (float r = 0.6f; r <= range + 4f; r += 0.5f)
            for (int a = 0; a < 24; a++)
            {
                var dir = Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward;
                // Generous vertically: a fixture's pivot can sit metres below the floor next to it (the lantern stands in the sea).
                if (!NavMesh.SamplePosition(centre + dir * r, out var hit, 4f, NavMesh.AllAreas)) continue;
                sawGround = true;
                if (PlayerDialogueInteractor.DistanceTo(hit.position, target) > range) continue;
                sawClose = true;
                if (!PlayerDialogueInteractor.HasLineOfSight(hit.position, target, obstruction)) continue;
                if (NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    return true;
                why = "close enough and in sight, but not connected to the spawn by any walkable path";
            }
        if (sawClose && why.StartsWith("no")) why = "close enough, but always hidden behind something";
        else if (sawGround && why.StartsWith("no")) why = $"the nearest walkable ground is farther than {range:0.0} m from its colliders";
        return false;
    }

    // ---------------------------------------------------------------- the simulation

    private static List<T> InScene<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToList();

    private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;

    /// <summary>Plain flags a choice sets that are decisions (dlg. and world. are the game's own memory).</summary>
    private static List<string> DecisionFlags(World world)
    {
        var flags = new HashSet<string>();
        foreach (var actor in world.Actors)
            foreach (var choice in Choices(actor.Target.dialogue))
                foreach (var token in choice.setsFlags ?? Array.Empty<string>())
                    if (FlagToken.TryParse(token, out var name, out _) && !name.StartsWith("dlg.") && !name.StartsWith("world."))
                        flags.Add(name);
        return flags.OrderBy(f => f).ToList();
    }

    private static IEnumerable<DialogueChoice> Choices(DialogueAsset d) =>
        (d.openers ?? Array.Empty<DialogueChoice>()).Concat((d.nodes ?? Array.Empty<DialogueNode>())
            .SelectMany(n => n.choices ?? Array.Empty<DialogueChoice>())).Where(c => c != null);

    /// <summary>Everything in the scene the player can act on, read once.</summary>
    private sealed class World
    {
        public readonly List<Actor> Actors = new List<Actor>();
        public readonly List<PointOfInterestTrigger> Pois;
        public readonly List<QuestNodeActivator> Activators;
        public readonly List<QuestNodeRelocator> Relocators;
        public readonly List<InteractableTarget> Targets;
        public readonly List<MinigameStation> Stations;

        public World(Scene scene)
        {
            Targets = InScene<InteractableTarget>(scene).Where(t => t.dialogue != null).ToList();
            Stations = InScene<MinigameStation>(scene);
            Pois = InScene<PointOfInterestTrigger>(scene).Where(p => p.Data != null).ToList();
            Activators = InScene<QuestNodeActivator>(scene);
            Relocators = InScene<QuestNodeRelocator>(scene);
            foreach (var t in Targets)
            {
                t.TryGetComponent(out QuestNpcTrigger trigger);
                t.TryGetComponent(out MinigameStation station);
                Actors.Add(new Actor { Target = t, Hello = trigger != null ? trigger.reachesNodes : Array.Empty<string>(), Station = station });
            }
        }

        /// <summary>Would the player find this one in the world now? Hidden-until-a-node NPCs answer by the node.</summary>
        public bool Present(Actor actor, QuestState state)
        {
            var t = actor.Target.transform;
            foreach (var r in Relocators)
                if (r.hiddenUntilMoved && t.IsChildOf(r.transform) && !state.HasReached(r.movesOnNode)) return false;
            foreach (var a in Activators)
                foreach (var target in a.targets ?? Array.Empty<GameObject>())
                    if (target != null && t.IsChildOf(target.transform))
                        return QuestNodeActivator.ShouldBeActive(state, a.showWhenNodes, a.showWhenFlags, a.hideWhenNodes, a.hideWhenFlags);
            return t.gameObject.activeInHierarchy || Relocators.Any(r => r.hiddenUntilMoved && t.IsChildOf(r.transform));
        }
    }

    private sealed class Actor
    {
        public InteractableTarget Target;
        public string[] Hello;
        public MinigameStation Station;
    }

    private sealed class Playthrough
    {
        public readonly QuestState State = new QuestState();
        public readonly List<string> Problems = new List<string>();
        private readonly LevelDefinition level;
        private readonly World world;
        private readonly Dictionary<string, bool> policy;

        public Playthrough(LevelDefinition level, World world, Dictionary<string, bool> policy)
        {
            this.level = level;
            this.world = world;
            this.policy = policy;
            State.Level = level;
        }

        public void Play()
        {
            State.Reach(level.nodes[0]);
            for (int pass = 0; pass < 60; pass++)
            {
                CheckTrail();
                string before = Fingerprint();
                foreach (var poi in world.Pois)
                    if (string.IsNullOrEmpty(poi.Data.requiresNode) || State.HasReached(poi.Data.requiresNode))
                        State.ReachNodesTriggeredBy(level, poi.Data.id);
                foreach (var actor in world.Actors)
                    if (world.Present(actor, State)) Talk(actor);
                var battle = level.FindNode("battle");
                if (battle != null && State.CanReach(battle)) State.Reach(battle); // the duel, won
                if (Fingerprint() == before) return;
            }
            Problems.Add("the playthrough did not settle in 60 passes (a choice loops?)");
        }

        public string Stuck()
        {
            var view = QuestProgress.Tracker(level, State);
            return view?.Step != null ? view.Step.id : view?.Choices != null ? "choose: " + string.Join("/", view.Choices.Select(c => c.id)) : "nothing tracked";
        }

        private string Fingerprint() =>
            State.reachedNodes.Count + "|" + State.items.Count + "|" + string.Join(",", State.Carried) + "|" +
            string.Join(",", State.flags.OrderBy(f => f.Key).Select(f => f.Key + f.Value));

        /// <summary>The tracked step must give the trail somewhere to go, or pressing V shows nothing.</summary>
        private void CheckTrail()
        {
            var step = QuestProgress.Tracker(level, State)?.Step;
            if (step == null || step.id == "battle") return; // the duel starts by walking into the arena
            if (!QuestTrailTargets.Find(step, State, Vector3.zero, world.Targets.Where(t => world.Present(world.Actors.First(a => a.Target == t), State)).ToList(),
                    world.Stations, world.Pois, out _))
                Problems.Add($"the trail has no destination for step '{step.id}'");
        }

        private void Talk(Actor actor)
        {
            var dialogue = actor.Target.dialogue;
            bool asked = false;
            State.Apply(level, new QuestEffects(null, null, actor.Hello));

            int entry = 0;
            foreach (var opener in dialogue.openers ?? Array.Empty<DialogueChoice>())
                if (opener != null && Visible(opener))
                {
                    Apply(opener, ref asked, actor);
                    entry = opener.nextNode;
                    break;
                }
            Walk(dialogue, entry, new HashSet<int>(), ref asked, actor);

            var station = actor.Station;
            if (station == null) return;
            bool opens = string.IsNullOrEmpty(station.opensOnChoice) || asked;
            var node = level.FindNode(station.solvesNode);
            if (opens && node != null && State.CanReach(node)) State.Reach(node); // the minigame, solved
        }

        private void Walk(DialogueAsset dialogue, int index, HashSet<int> seen, ref bool asked, Actor actor)
        {
            if (index < 0 || index >= dialogue.nodes.Length || !seen.Add(index)) return;
            foreach (var choice in dialogue.nodes[index].choices ?? Array.Empty<DialogueChoice>())
            {
                if (choice == null || !Visible(choice) || !Wanted(choice)) continue;
                Apply(choice, ref asked, actor);
                Walk(dialogue, choice.nextNode, seen, ref asked, actor);
            }
        }

        private bool Visible(DialogueChoice c) => ChoiceRequirements.Met(State, c.requiresItems, c.requiresFlags, c.requiresNodes);

        /// <summary>Takes the decisions of this run only, and never hands an item straight back ("Devolver").</summary>
        private bool Wanted(DialogueChoice c)
        {
            foreach (var token in c.setsFlags ?? Array.Empty<string>())
                if (FlagToken.TryParse(token, out var name, out var value) && policy.TryGetValue(name, out var want) && want != value)
                    return false;
            bool givesBack = (c.removesItems?.Length ?? 0) > 0 && (c.reachesNodes?.Length ?? 0) == 0 && (c.grantsItems?.Length ?? 0) == 0;
            return !givesBack;
        }

        private void Apply(DialogueChoice c, ref bool asked, Actor actor)
        {
            State.Apply(level, new QuestEffects(c.setsFlags, c.grantsItems, c.reachesNodes, c.removesItems));
            if (!string.IsNullOrEmpty(c.opensPuzzle) && actor.Station != null && c.opensPuzzle == actor.Station.opensOnChoice) asked = true;
        }
    }
}
