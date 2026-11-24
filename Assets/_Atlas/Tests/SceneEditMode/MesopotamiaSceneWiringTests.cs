using System;
using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.Puzzles;
using Atlas.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Asserts the wiring that the setup menus put IN THE SCENE, which is the one thing no other test
/// looks at: they all build their state in memory.
/// <para>
/// This suite exists because of a specific failure. An NPC's dialogue reached <c>city_gate</c> and
/// he had no <see cref="QuestNpcTrigger"/>, so the choice was reported and nobody was listening —
/// no exception, no log, nothing. With <c>city_gate</c> unreachable there is no <c>hub</c>, and
/// with no <c>hub</c> all three line contacts are gated: the level could not be started at all.
/// 182 green tests and a careful read of the scene missed it; someone trying to play found it in a
/// minute.
/// </para>
/// <para>
/// So the rule here is to assert the INVARIANT, never the names that happened to break. Every test
/// below is written against the shape of the wiring and not against one level's content, which is
/// also why they survived the narrative v2 merge with only the opener rule added.
/// </para>
/// </summary>
public class MesopotamiaSceneWiringTests
{
    private const string ScenePath = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";
    private const string LevelPath = "Assets/_Atlas/Levels/Mesopotamia.asset";

    private Scene scene;
    private LevelDefinition level;

    [OneTimeSetUp]
    public void OpenScene()
    {
        // ADDITIVE on purpose: a Single open would throw away whatever the person running the
        // tests has on screen, unsaved work included. Additive leaves their scene alone.
        if (!System.IO.File.Exists(ScenePath)) Assert.Ignore($"'{ScenePath}' não existe.");
        scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
    }

    [OneTimeTearDown]
    public void CloseScene()
    {
        if (scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }

    // ---------------------------------------------------------------- helpers

    private IEnumerable<T> InScene<T>() where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

    private Transform Find(string name) =>
        InScene<Transform>().FirstOrDefault(t => t.name == name);

    /// <summary>
    /// Every node a dialogue can reach. Since narrative v2 that is not only the choices: an opener
    /// carries effects too, so that saying hello while holding what someone asked for can thank the
    /// player and close the delivery in one breath. An opener that reaches a node is exactly as
    /// dependent on a trigger listening as a choice is.
    /// </summary>
    private static IEnumerable<string> NodesReachedBy(DialogueAsset dialogue)
    {
        if (dialogue == null) return Enumerable.Empty<string>();
        var fromNodes = (dialogue.nodes ?? Array.Empty<DialogueNode>())
            .SelectMany(n => n.choices ?? Array.Empty<DialogueChoice>());
        var fromOpeners = dialogue.openers ?? Array.Empty<DialogueChoice>();
        return fromNodes.Concat(fromOpeners)
            .SelectMany(c => c?.reachesNodes ?? Array.Empty<string>());
    }

    /// <summary>
    /// Everything that can make a node happen, by every route there is. Dialogue is only the
    /// loudest one: a node can also arrive by walking into a point of interest, by solving a
    /// minigame or the canal, by winning the duel or by stepping through the portal. A test that
    /// knew only about dialogue would call all of those broken.
    /// </summary>
    private List<string> AllReachedNodes()
    {
        var reached = InScene<InteractableTarget>()
            .Where(t => t.GetComponent<QuestNpcTrigger>() != null)
            .SelectMany(t => NodesReachedBy(t.dialogue))
            .Concat(InScene<QuestNpcTrigger>().SelectMany(t => t.reachesNodes ?? Array.Empty<string>()))
            .Concat(InScene<MinigameStation>().Select(m => m.solvesNode))
            .Concat(InScene<PuzzleBase>().Select(p => p.solvesNode))
            .Concat(InScene<Atlas.Battle.BattleController>().Select(b => b.battleNode))
            .Concat(InScene<LevelExitPortal>().Select(p => p.enabledOnNode));

        // E o mapa: um nó com triggerPoiId é alcançado ao entrar no lugar, sem ninguém para falar.
        if (level != null)
            reached = reached.Concat(level.nodes
                .Where(n => !string.IsNullOrWhiteSpace(n.triggerPoiId))
                .Select(n => n.id));

        // E o primeiro nó de todos, que a própria sessão alcança ao abrir a fase
        // (LevelSession.cs:20 alcança nodes[0]): ninguém na cena precisa alcançá-lo.
        if (level != null && level.nodes.Length > 0)
            reached = reached.Concat(new[] { level.nodes[0].id });

        return reached.Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
    }

    // ---------------------------------------------------------------- the invariant

    [Test]
    public void EveryTalkerWhoseDialogueReachesANode_HasAQuestNpcTrigger()
    {
        var mute = InScene<InteractableTarget>()
            .Where(t => NodesReachedBy(t.dialogue).Any())
            .Where(t => t.GetComponent<QuestNpcTrigger>() == null)
            .Select(t => $"{t.gameObject.name} (diálogo '{t.dialogue.name}')")
            .ToArray();

        Assert.IsEmpty(mute,
            "Estes objetos alcançam nós de quest pelo diálogo mas não têm QuestNpcTrigger, então a " +
            "escolha é relatada e ninguém escuta: o nó é alcançado no vazio e falha calado. " +
            "Rode Atlas > Mesopotamia > Rewire Quest NPCs. Faltando: " + string.Join(", ", mute));
    }

    [Test]
    public void EveryNodeNamedInTheScene_ExistsInTheLevel()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' não carregou.");

        var missing = AllReachedNodes().Where(id => level.FindNode(id) == null).ToArray();

        Assert.IsEmpty(missing,
            "Algo na cena alcança um nó que não existe no grafo. Renomear um nó não quebra nada em " +
            "tempo de compilação: a linha simplesmente nunca fecha, sem aviso nenhum. Nós órfãos: " +
            string.Join(", ", missing));
    }

    [Test]
    public void TheWayIntoTheCity_IsReachableFromTheScene()
    {
        // Sem city_gate não há hub, e sem hub nenhuma linha começa. Este é o teste que faltava.
        var all = AllReachedNodes();

        Assert.Contains("city_gate", all,
            "Ninguém na cena alcança 'city_gate' por um objeto que tenha QuestNpcTrigger. A cidade " +
            "fica trancada e a fase inteira é impossível de começar.");
        Assert.Contains("hub", all,
            "Ninguém alcança 'hub'. Os três line_*.contact exigem hub, então nenhuma linha abre.");
    }

    [Test]
    public void EveryLineContact_IsReachableFromTheScene()
    {
        var all = AllReachedNodes();
        foreach (var contact in new[] { "line_a.contact", "line_b.contact", "line_c.contact" })
            Assert.Contains(contact, all, $"Ninguém na cena alcança '{contact}'.");
    }

    [Test]
    public void EveryStepWithAnObjective_IsReachableFromTheScene()
    {
        // Um passo que o rastreador manda o jogador fazer e que nada na cena consegue alcançar é
        // uma missão que não fecha. É a mesma falha do city_gate, só um andar acima.
        Assert.IsNotNull(level, $"'{LevelPath}' não carregou.");
        var all = AllReachedNodes();

        var orphans = level.nodes
            .Where(n => !string.IsNullOrWhiteSpace(n.objectiveText))
            .Where(n => !all.Contains(n.id))
            .Select(n => $"{n.id} (\"{n.objectiveText}\")")
            .ToArray();

        Assert.IsEmpty(orphans,
            "Estes nós têm objectiveText, então o rastreador os pede ao jogador — mas nada na cena " +
            "os alcança. Se um deles for alcançado por outro caminho (um gatilho de POI, o duelo, o " +
            "portal de saída), este teste precisa aprender esse caminho; se não, a missão não fecha. " +
            string.Join("; ", orphans));
    }

    // ---------------------------------------------------------------- os minigames

    [Test]
    public void EveryMinigameStation_IsAuthoredAndSolvesARealNode()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' não carregou.");
        var stations = InScene<MinigameStation>().ToArray();
        Assert.IsNotEmpty(stations,
            "Nenhuma MinigameStation na cena: nem o recibo da Linha A nem o mosaico final existem. " +
            "Rode Atlas > Mesopotamia > Setup Systems.");

        foreach (var station in stations)
        {
            Assert.IsNotNull(level.FindNode(station.solvesNode),
                $"'{station.name}' resolve o nó '{station.solvesNode}', que não existe no grafo.");

            if (station.kind == MinigameKind.Receipt)
            {
                Assert.IsNotEmpty(station.lineCounts,
                    $"'{station.name}' é um recibo sem nenhuma linha para contar.");
                Assert.AreEqual(station.lineLabels.Length, station.lineCounts.Length,
                    $"'{station.name}': cada linha do recibo precisa de um rótulo e de uma " +
                    "quantidade, e as duas listas estão com tamanhos diferentes.");
            }
            else
            {
                Assert.Greater(station.mosaicSize.x * station.mosaicSize.y, 0,
                    $"'{station.name}' é um mosaico de tamanho zero.");
            }
        }
    }

    // ---------------------------------------------------------------- o canal da Linha B

    [Test]
    public void TheCanal_IsOnItsProps_AndEveryGateReportsToTheShaduf()
    {
        var shaduf = Find("Shaduf")?.GetComponent<ShadufWaterPuzzle>();
        Assert.IsNotNull(shaduf,
            "O Shaduf perdeu o ShadufWaterPuzzle, então a Linha B não tem regras e nenhuma " +
            "comporta tem a quem relatar. Rode Atlas > Mesopotamia > Setup Content In Scene.");
        Assert.IsNotNull(shaduf.definition, "O Shaduf não aponta para o PuzzleDefinition do canal.");
        Assert.AreEqual("line_b.water", shaduf.solvesNode,
            "Resolver o canal é o que alcança 'line_b.water'. Sem isso a linha não fecha.");

        var gates = InScene<SluiceGate>().ToArray();
        Assert.AreEqual(3, gates.Length,
            "O canal são três comportas: a cabeceira, a dos campos e a da aldeia. " +
            "Encontrei " + gates.Length + ".");

        var authored = shaduf.definition.gates.Select(g => g.id).ToArray();
        foreach (var gate in gates)
        {
            Assert.AreSame(shaduf, gate.puzzle,
                $"'{gate.name}' não aponta para o ShadufWaterPuzzle, então mexer nela não " +
                "chega às regras: a prancha gira e o canal não sabe.");
            Assert.Contains(gate.gateId, authored,
                $"'{gate.name}' tem gateId '{gate.gateId}', que não existe no PuzzleDefinition. " +
                "SluiceNetwork responde Unknown e a comporta nunca entra na ordem.");
            Assert.AreEqual(shaduf.definition.puzzleId, gate.puzzleId,
                $"'{gate.name}' escuta o puzzleId '{gate.puzzleId}' e o canal é " +
                $"'{shaduf.definition.puzzleId}': a escolha é relatada e ela ignora.");
        }

        Assert.That(gates.Select(g => g.gateId).Distinct().Count(), Is.EqualTo(gates.Length),
            "Duas comportas com o mesmo gateId: abrir uma abre a outra.");
    }

    [Test]
    public void TheCanal_AsksForTheBucket_AndOnlyAfterTheFarmerHasSpoken()
    {
        var shaduf = Find("Shaduf")?.GetComponent<ShadufWaterPuzzle>();
        if (shaduf == null) Assert.Ignore("o canal não está na cena.");

        Assert.AreEqual("item.bucket", shaduf.requiresItem,
            "O balde é a ferramenta da Linha B. Sem exigi-lo, dá para resolver o canal antes de " +
            "ir buscá-lo, e a rota inteira — que é o conteúdo da linha — some.");
        Assert.AreEqual("line_b.contact", shaduf.requiresNode,
            "O canal só se abre depois de o Agricultor dizer o que precisa: um puzzle que se " +
            "resolve antes do contato alcança 'line_b.water' com a missão ainda fechada.");
        Assert.IsNotEmpty(shaduf.missingToolLine,
            "Faltando o balde, quem fala é o próprio objeto, nunca um popup.");
        Assert.IsEmpty(shaduf.removesItems,
            "'line_b.water' já devolve o balde (removesItems do nó). Remover aqui também o " +
            "tiraria duas vezes.");
    }

    // ---------------------------------------------------------------- o mundo que reage

    [Test]
    public void EveryWorldReaction_WatchesSomethingThatExists()
    {
        // Um ativador com um id errado nunca dispara e nunca reclama: a lama fica para sempre nas
        // comportas que o jogador acabou de limpar, e o jogo passa a desmentir a própria quest.
        Assert.IsNotNull(level, $"'{LevelPath}' não carregou.");

        var broken = new List<string>();
        foreach (var activator in InScene<QuestNodeActivator>())
        {
            var nodes = (activator.showWhenNodes ?? Array.Empty<string>())
                .Concat(activator.hideWhenNodes ?? Array.Empty<string>());
            foreach (var id in nodes.Where(id => !string.IsNullOrEmpty(id)))
                if (level.FindNode(id) == null)
                    broken.Add($"{activator.name} observa o nó '{id}', que não existe");

            if ((activator.targets ?? Array.Empty<GameObject>()).Any(t => t == null))
                broken.Add($"{activator.name} tem um alvo vazio");
        }

        foreach (var gate in InScene<QuestGate>())
        {
            if (string.IsNullOrEmpty(gate.opensOnNode)) continue;
            if (level.FindNode(gate.opensOnNode) == null)
                broken.Add($"{gate.name} abre no nó '{gate.opensOnNode}', que não existe");
        }

        Assert.IsEmpty(broken,
            "O mundo reage a algo que não existe, e um ativador errado não dá erro nenhum: ele " +
            "simplesmente nunca dispara. " + string.Join("; ", broken));
    }

    // ---------------------------------------------------------------- cor = fala

    /// <summary>
    /// The undyed linen of the mute. Repeated from <c>MesopotamiaNpcColors.PlainRobe</c> rather
    /// than shared, because that menu lives in the editor assembly and this suite does not see it.
    /// </summary>
    private const string PlainRobe = "Robe Plain";

    /// <summary>The Guide keeps the material he was built with, so the rule skips him by name.</summary>
    private static readonly string[] OwnMaterial = { "GuideDialogue" };

    /// <summary>Is this transform a person? The animated model's Animator is what says so.</summary>
    private static bool IsPerson(Transform t) =>
        t.GetComponent<CapsuleCollider>() != null && t.GetComponentInChildren<Animator>() != null;

    [Test]
    public void ColourMeansDialogue_AndNothingElse()
    {
        var wrong = new List<string>();

        foreach (var person in InScene<Transform>().Where(IsPerson))
        {
            var body = person.GetComponentInChildren<Animator>();
            var renderer = body == null ? null : body.GetComponentInChildren<Renderer>();
            if (renderer == null || renderer.sharedMaterial == null) continue;

            var voice = person.GetComponent<NpcDialogue>();
            bool speaks = voice != null && voice.dialogue != null;
            if (speaks && OwnMaterial.Contains(voice.dialogue.name)) continue;

            bool dyed = renderer.sharedMaterial.name != PlainRobe;

            if (speaks && !dyed)
                wrong.Add($"{person.name} fala e está em linho cru");
            else if (!speaks && dyed)
                wrong.Add($"{person.name} não fala e está tingido de '{renderer.sharedMaterial.name}'");
        }

        Assert.IsEmpty(wrong,
            "A cor tem um significado só: esta pessoa fala. Com os mudos vestidos da mesma paleta " +
            "dos falantes, achar com quem conversar volta a ser apertar E em todo mundo. Rode " +
            "Atlas > Mesopotamia > Color Speaking NPCs. " + string.Join("; ", wrong));
    }

    [Test]
    public void NoPropWearsARobe()
    {
        // A primeira versão do menu de cor identificava NPC pela CapsuleCollider, e as 560
        // tamareiras e 24 potes deste mapa têm uma: as palmeiras ficaram bege.
        var dressed = InScene<Renderer>()
            .Where(r => r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Robe"))
            .Where(r => r.GetComponentInParent<Animator>() == null)
            .Select(r => r.gameObject.name)
            .Distinct()
            .ToArray();

        Assert.IsEmpty(dressed,
            "Algo que não é gente está vestindo um manto. Gente anda; palmeira não. " +
            string.Join(", ", dressed));
    }

    // ---------------------------------------------------------------- o mapa duplicado

    [Test]
    public void TheSceneHasNoGeneratedDuplicateOfItself()
    {
        var generated = scene.GetRootGameObjects()
            .Where(g => g.name.Contains("(Gerado)"))
            .Select(g => g.name)
            .ToArray();

        Assert.IsEmpty(generated,
            "Há uma raiz '(Gerado)' na cena, o que significa que alguém rodou o Build Map: ele " +
            "constrói nessa raiz e não toca no que já existe, então monta um segundo mapa " +
            "completo ao lado do primeiro em vez de reconstruir. Reverta a cena. Raízes: " +
            string.Join(", ", generated));
    }
}
