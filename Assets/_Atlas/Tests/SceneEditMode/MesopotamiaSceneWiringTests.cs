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
            // E a fala livre: o Porteiro fecha a primeira missão falando, sem o jogador apertar nada.
            .Concat(InScene<NpcRemark>().SelectMany(r => r.remarks.Select(entry => entry.reachesNode)))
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
    public void TheCityGate_IsADoorInTheWorld_AndNoQuestTracksIt()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' não carregou.");

        var blockers = InScene<QuestGate>().Where(g => g.opensOnNode == "city_gate").ToArray();
        Assert.IsNotEmpty(blockers,
            "Nenhum QuestGate tranca a cidade em 'city_gate'. O Guarda do Portão é quem abre o " +
            "portão, respondendo à pergunta dele; sem bloqueio a pergunta não vale nada. " +
            "Rode Atlas > Mesopotamia > Setup Systems.");

        // Um bloqueio só no portão sul deixaria entrar pelo oeste, pelo norte ou pelo leste.
        Assert.GreaterOrEqual(blockers.Length, 4,
            $"Só {blockers.Length} dos quatro portões da muralha estão trancados: dá para contornar " +
            "e entrar por outro.");

        var tracked = level.quests
            .SelectMany(q => q.subQuests.Select(c => (q, c)))
            .Where(pair => pair.c.nodeIds.Contains("city_gate"))
            .Select(pair => $"{pair.q.id}/{pair.c.id}")
            .ToArray();
        Assert.IsEmpty(tracked,
            "'city_gate' voltou a ser passo de missão. O portão é uma porta no mundo: o guarda " +
            "abre quando é respondido, e o rastreador não acompanha isso. " + string.Join(", ", tracked));

        var hub = level.FindNode("hub");
        Assert.IsNotNull(hub, "O nó 'hub' sumiu do grafo.");
        Assert.That(hub.requiredNodes, Has.No.Member("city_gate"),
            "'hub' voltou a exigir 'city_gate'. A muralha já é a tranca; uma segunda, no grafo, " +
            "só repete a primeira e volta a deixar a fase inteira atrás de uma conversa.");
    }

    /// <summary>
    /// The first quest is the king's door shutting, and only the Porteiro closes it: he speaks on his
    /// own when the gate comes down. Nobody reaches a node just by being greeted — that was the old
    /// "talk to anyone" quest, and it also let a leftover demo NPC open the city gate by saying hello.
    /// </summary>
    [Test]
    public void TheFirstQuest_IsClosedByThePorterAndNobodyElse()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' não carregou.");
        Assert.IsNull(level.FindNode("uruk.news"),
            "'uruk.news' voltou ao grafo. A primeira missão não é mais 'fale com alguém'.");
        Assert.IsNotNull(level.FindNode("gilgamesh.porter"), "O nó 'gilgamesh.porter' sumiu do grafo.");

        var door = level.FindNode("gilgamesh.door");
        Assert.IsNotNull(door, "O nó 'gilgamesh.door' sumiu do grafo.");
        Assert.AreEqual("uruk_eanna", door.triggerPoiId,
            "'gilgamesh.door' deixou de ser disparado pelo POI do Eanna, então o portão nunca fecha.");

        var remarks = InScene<NpcRemark>()
            .SelectMany(r => r.remarks.Select(entry => (r.name, entry)))
            .Where(pair => pair.entry.reachesNode == "gilgamesh.porter")
            .ToArray();
        Assert.IsNotEmpty(remarks,
            "Ninguém na cena fecha 'gilgamesh.porter' falando sozinho, então a primeira missão não " +
            "tem fim. Rode Atlas > Mesopotamia > Setup Content In Scene.");
        foreach (var (who, entry) in remarks)
        {
            Assert.AreEqual("gilgamesh.door", entry.onNode,
                $"'{who}' fala em '{entry.onNode}' em vez de quando o portão fecha.");
            Assert.IsNotEmpty(entry.lines, $"'{who}' alcança o nó sem dizer nada.");
        }

        var greeters = InScene<QuestNpcTrigger>()
            .Where(t => (t.reachesNodes ?? Array.Empty<string>()).Length > 0)
            .Select(t => $"{t.name} -> {string.Join(", ", t.reachesNodes)}")
            .ToArray();
        Assert.IsEmpty(greeters,
            "Estes alcançam nó só por serem cumprimentados. Todo progresso vem de uma escolha ou de " +
            "uma fala livre: dizer olá não é um passo de missão. " + string.Join(" | ", greeters));
    }

    /// <summary>The gate stands open on the way in and slams when the player reaches the forecourt.</summary>
    [Test]
    public void TheEannaGate_StandsOpenUntilThePlayerWalksUpToIt()
    {
        var gates = InScene<QuestGate>().Where(g => g.opensOnNode == "eanna_gate").ToArray();
        Assert.IsNotEmpty(gates,
            "Nenhum QuestGate abre em 'eanna_gate'. Rode Atlas > Mesopotamia > Setup Systems.");
        foreach (var gate in gates)
            Assert.AreEqual("gilgamesh.door", gate.closesOnNode,
                $"'{gate.name}' não fecha em 'gilgamesh.door': o portão do rei deixa de bater na cara " +
                "do jogador, que é o começo da fase.");
    }

    [Test]
    public void TheEanna_OpensForOneFragment()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' não carregou.");
        var gate = level.FindNode("eanna_gate");
        Assert.IsNotNull(gate, "O nó 'eanna_gate' sumiu do grafo.");

        foreach (var line in new[] { "line_a.complete", "line_b.complete", "line_c.complete" })
            Assert.That(gate.requiredNodes, Has.No.Member(line),
                $"'eanna_gate' voltou a exigir '{line}'. Um fragmento basta para entrar; exigir as " +
                "três linhas devolve o portão ao estado em que o duelo só existia no fim de tudo.");

        // Uma linha qualquer, e o guarda já deixa passar: o estado prova o caminho inteiro.
        foreach (var line in new[] { "line_a", "line_b", "line_c" })
        {
            var state = new QuestState();
            state.Level = level;
            foreach (var id in new[] { "start", "hub", "gilgamesh.door", "gilgamesh.porter",
                                       line + ".contact", line + ".water", line + ".clay",
                                       line + ".lit", line + ".puzzle", line + ".complete" })
            {
                var node = level.FindNode(id);
                if (node != null && state.CanReach(node)) state.Reach(node);
            }
            Assert.IsTrue(state.HasReached(line + ".complete"), $"'{line}.complete' não foi alcançado no teste.");
            Assert.IsTrue(state.CanReach(gate),
                $"Com só a {line} terminada o Porteiro do Eanna não pode abrir: o duelo volta a " +
                "precisar das três linhas.");
        }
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

            switch (station.kind)
            {
                case MinigameKind.Receipt:
                    Assert.IsNotEmpty(station.lineCounts,
                        $"'{station.name}' é um recibo sem nenhuma linha para contar.");
                    Assert.AreEqual(station.lineLabels.Length, station.lineCounts.Length,
                        $"'{station.name}': cada linha do recibo precisa de um rótulo e de uma " +
                        "quantidade, e as duas listas estão com tamanhos diferentes.");
                    break;
                case MinigameKind.Mosaic:
                    Assert.Greater(station.mosaicSize.x * station.mosaicSize.y, 0,
                        $"'{station.name}' é um mosaico de tamanho zero.");
                    break;
                case MinigameKind.Balance:
                    Assert.Greater(station.balanceSeconds, 0f,
                        $"'{station.name}' pede zero segundo de equilíbrio: resolve sozinho ao abrir.");
                    Assert.That(station.balanceTolerance, Is.GreaterThan(0f).And.LessThan(1f),
                        $"'{station.name}': a faixa de equilíbrio tem de ser estreita e existir.");
                    Assert.Greater(station.balanceDrift, 0f,
                        $"'{station.name}' não tem deriva: a viga fica parada e não há o que equilibrar.");
                    break;
                default:
                    Assert.Fail($"'{station.name}' é de um tipo que este teste ainda não conhece.");
                    break;
            }
        }
    }

    // ---------------------------------------------------------------- o shaduf da Linha B

    [Test]
    public void TheShaduf_CarriesTheBalanceStation_AndItIsWhatClosesLineB()
    {
        var shaduf = Find("Shaduf");
        Assert.IsNotNull(shaduf,
            "O Shaduf sumiu do mapa. É nele que a Linha B acontece: sem ele não há onde equilibrar " +
            "a água, e 'line_b.water' fica inalcançável.");

        var station = shaduf.GetComponent<MinigameStation>();
        Assert.IsNotNull(station,
            "O Shaduf perdeu a MinigameStation, então puxar a vara não abre nada. " +
            "Rode Atlas > Mesopotamia > Setup Systems.");
        Assert.AreEqual(MinigameKind.Balance, station.kind,
            "A estação do Shaduf tem de ser a do equilíbrio.");
        Assert.AreEqual("line_b.water", station.solvesNode,
            "Equilibrar a água é o que alcança 'line_b.water'. Sem isso a linha não fecha.");
        Assert.AreEqual("line_b", station.opensOnChoice,
            "A estação só abre pela escolha que carrega opensPuzzle 'line_b'; vazia, qualquer " +
            "'até logo' no shaduf abriria o painel.");
        Assert.IsFalse(station.ownsTarget,
            "Com ownsTarget o shaduf ficaria mudo antes da Linha B e depois dela, e ele tem fala " +
            "para os dois estados. Quem decide quando o painel abre é opensOnChoice.");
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
