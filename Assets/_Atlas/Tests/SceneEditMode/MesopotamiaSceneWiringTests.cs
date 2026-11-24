using System;
using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.Puzzles;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Asserts the wiring that the setup menus put IN THE SCENE, which is the one thing no other test
/// looks at: they all build their state in memory.
/// <para>
/// This suite exists because of a specific failure. The Gate Guard's dialogue reached
/// <c>city_gate</c> and he had no <see cref="QuestNpcTrigger"/>, so the choice was reported and
/// nobody was listening — no exception, no log, nothing. With <c>city_gate</c> unreachable there is
/// no <c>hub</c>, and with no <c>hub</c> all three line contacts are gated: the level could not be
/// started at all. 182 green tests and a careful read of the scene missed it; someone trying to
/// play found it in a minute.
/// </para>
/// <para>
/// So the rule here is to assert the INVARIANT, not the two names that happened to break: every
/// NPC whose dialogue reaches a node needs a trigger, and every node a dialogue names must exist.
/// </para>
/// </summary>
public class MesopotamiaSceneWiringTests
{
    private const string ScenePath = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";
    private const string LevelPath = "Assets/_Atlas/Levels/Mesopotamia.asset";
    private const string GuideDialoguePath =
        "Assets/_Atlas/Environment/Mesopotamia/Dialogue/Guide.asset";
    private const string PlainRobe = "Robe Plain";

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

    private static IEnumerable<string> NodesReachedBy(DialogueAsset dialogue)
    {
        if (dialogue == null || dialogue.nodes == null) return Enumerable.Empty<string>();
        return dialogue.nodes
            .SelectMany(n => n.choices ?? Array.Empty<DialogueChoice>())
            .SelectMany(c => c.reachesNodes ?? Array.Empty<string>());
    }

    /// <summary>Is this transform a person? The animated model's Animator is what says so.</summary>
    private static bool IsNpc(Transform t) =>
        t.GetComponent<CapsuleCollider>() != null && t.GetComponentInChildren<Animator>() != null;

    // ---------------------------------------------------------------- the invariant

    [Test]
    public void EveryNpcWhoseDialogueReachesANode_HasAQuestNpcTrigger()
    {
        var mute = InScene<NpcDialogue>()
            .Where(talk => NodesReachedBy(talk.dialogue).Any())
            .Where(talk => talk.GetComponent<QuestNpcTrigger>() == null)
            .Select(talk => $"{talk.gameObject.name} (diálogo '{talk.dialogue.name}')")
            .ToArray();

        Assert.IsEmpty(mute,
            "Estes NPCs alcançam nós de quest pelo diálogo mas não têm QuestNpcTrigger, então a " +
            "escolha é relatada e ninguém escuta: o nó é alcançado no vazio e falha calado. " +
            "Rode Atlas > Mesopotamia > Rewire Quest NPCs. Faltando: " + string.Join(", ", mute));
    }

    [Test]
    public void EveryNodeNamedByADialogue_ExistsInTheLevel()
    {
        Assert.IsNotNull(level, $"'{LevelPath}' não carregou.");

        var missing = InScene<NpcDialogue>()
            .SelectMany(talk => NodesReachedBy(talk.dialogue)
                .Where(id => level.FindNode(id) == null)
                .Select(id => $"'{id}' (em '{talk.dialogue.name}', NPC {talk.gameObject.name})"))
            .Distinct()
            .ToArray();

        Assert.IsEmpty(missing,
            "Um diálogo alcança um nó que não existe no grafo. Renomear um nó não quebra nada em " +
            "tempo de compilação: a linha simplesmente nunca fecha, sem aviso nenhum. " +
            string.Join(", ", missing));
    }

    [Test]
    public void TheWayIntoTheCity_IsReachableFromSomeDialogue()
    {
        // Sem city_gate não há hub, e sem hub nenhuma linha começa. Este é o teste que faltava.
        var fromChoices = InScene<NpcDialogue>()
            .Where(talk => talk.GetComponent<QuestNpcTrigger>() != null)
            .SelectMany(talk => NodesReachedBy(talk.dialogue));

        var fromTriggers = InScene<QuestNpcTrigger>()
            .SelectMany(t => t.reachesNodes ?? Array.Empty<string>());

        var all = fromChoices.Concat(fromTriggers).Distinct().ToList();

        Assert.Contains("city_gate", all,
            "Ninguém na cena alcança 'city_gate' por um NPC que tenha QuestNpcTrigger. A cidade " +
            "fica trancada e a fase inteira é impossível de começar.");
        Assert.Contains("hub", all,
            "Ninguém alcança 'hub'. Os três line_*.contact exigem hub, então nenhuma linha abre.");
    }

    [Test]
    public void EveryLineContact_IsReachableFromSomeNpc()
    {
        var reached = InScene<NpcDialogue>()
            .SelectMany(talk => NodesReachedBy(talk.dialogue))
            .Concat(InScene<QuestNpcTrigger>().SelectMany(t => t.reachesNodes ?? Array.Empty<string>()))
            .Distinct()
            .ToList();

        foreach (var contact in new[] { "line_a.contact", "line_b.contact", "line_c.contact" })
            Assert.Contains(contact, reached, $"Ninguém na cena alcança '{contact}'.");
    }

    // ---------------------------------------------------------------- o Guia

    [Test]
    public void TheGuide_StartsTheQuests_AndSpeaksForUruk()
    {
        var guide = Find("Guide NPC");
        Assert.IsNotNull(guide, "'Guide NPC' não está na cena.");

        var trigger = guide.GetComponent<QuestNpcTrigger>();
        Assert.IsNotNull(trigger, "O Guia não tem QuestNpcTrigger, então não abre nada.");
        Assert.That(trigger.reachesNodes, Is.EquivalentTo(new[] { "city_gate", "hub" }),
            "O Guia é a primeira pessoa depois do portão e é por ele que as linhas abrem.");

        var talk = guide.GetComponent<NpcDialogue>();
        Assert.IsNotNull(talk, "O Guia não tem NpcDialogue.");
        var uruk = AssetDatabase.LoadAssetAtPath<DialogueAsset>(GuideDialoguePath);
        Assert.IsNotNull(uruk, $"'{GuideDialoguePath}' não existe.");
        Assert.AreEqual(uruk, talk.dialogue,
            "O Guia voltou para a fala antiga, que é o tutorial de uma fase de testes e não " +
            "menciona nenhuma das três linhas — era por isso que o jogador não sabia começar.");
    }

    // ---------------------------------------------------------------- cor = fala

    [Test]
    public void ColourMeansDialogue_AndNothingElse()
    {
        var wrong = new List<string>();

        foreach (var npc in InScene<Transform>().Where(IsNpc))
        {
            var body = npc.GetComponentInChildren<Animator>();
            var renderer = body == null ? null : body.GetComponentInChildren<Renderer>();
            if (renderer == null || renderer.sharedMaterial == null) continue;

            var talk = npc.GetComponent<NpcDialogue>();
            bool speaks = talk != null && talk.dialogue != null;
            bool dyed = renderer.sharedMaterial.name != PlainRobe;

            if (speaks && !dyed)
                wrong.Add($"{npc.name} fala e está em linho cru");
            else if (!speaks && dyed)
                wrong.Add($"{npc.name} não fala e está tingido de '{renderer.sharedMaterial.name}'");
        }

        Assert.IsEmpty(wrong,
            "A cor tem um significado só: esta pessoa fala. Rode " +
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

    // ---------------------------------------------------------------- as peças dos puzzles

    [Test]
    public void TheLinePuzzles_AreOnTheirProps()
    {
        Assert.IsNotNull(Find("Mesa do Escriba")?.GetComponent<ScribeReceiptPuzzle>(),
            "A Mesa do Escriba perdeu o ScribeReceiptPuzzle. Rode Setup Line Puzzles.");
        Assert.IsNotNull(Find("Shaduf")?.GetComponent<ShadufWaterPuzzle>(),
            "O Shaduf perdeu o ShadufWaterPuzzle. Rode Setup Line Puzzles.");
        Assert.IsNotNull(Find("Poço do Mercado")?.GetComponent<PropInteractable>(),
            "O Poço do Mercado não é interagível, então a linha A não tem de onde tirar o jarro.");

        foreach (var name in new[] { "Comporta da Cabeceira", "Comporta dos Campos",
                                     "Comporta da Aldeia" })
            Assert.IsNotNull(Find(name)?.GetComponent<SluiceGate>(), $"'{name}' não tem SluiceGate.");
    }

    [Test]
    public void TheMerchant_IsInTheSceneAndWired()
    {
        var merchant = Find("Mercador");
        Assert.IsNotNull(merchant,
            "O Mercador não está na cena, então side.merchant é inalcançável e o selo nunca sai. " +
            "Rode Setup Side Quests — e NÃO o Build Map, que duplicaria o mapa inteiro.");
        Assert.IsNotNull(merchant.GetComponent<NpcDialogue>(), "O Mercador não tem diálogo.");
        Assert.IsNotNull(merchant.GetComponent<QuestNpcTrigger>(),
            "O Mercador não tem QuestNpcTrigger: a troca alcança side.merchant no vazio.");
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
