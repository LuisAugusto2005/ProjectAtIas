using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Visual evidence only, no assertions on looks: renders the minigame panels, the HUDs and Navin's bubble to PNG
/// at 16:9 and 5:4. Explicit, so normal runs skip it. Folder: ATLAS_UI_CAPTURE (default Logs/MesoUiCaptures).
/// Run: -runTests -testPlatform PlayMode -testFilter MesopotamiaUiCaptureTests
/// </summary>
[Explicit, Category("Capture")]
public sealed class MesopotamiaUiCaptureTests
{
    private static readonly Vector2Int[] Sizes = { new Vector2Int(1920, 1080), new Vector2Int(1280, 1024) };
    private static string Dir => Environment.GetEnvironmentVariable("ATLAS_UI_CAPTURE") ?? "Logs/MesoUiCaptures";

    private readonly List<Object> trash = new List<Object>();
    private Camera cam;
    private LevelSession session;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Directory.CreateDirectory(Dir);
        // An earlier test may have loaded the real scene (its HUDs would overlap ours): start from an empty one.
        var loaded = SceneManager.GetActiveScene();
        if (loaded.name == "Mesopotamia")
        {
            SceneManager.SetActiveScene(SceneManager.CreateScene("Capture Empty"));
            yield return SceneManager.UnloadSceneAsync(loaded);
        }
        LogAssert.ignoreFailingMessages = true; // the real scene logs (no Gemini key); these runs only take pictures
        var camGo = new GameObject("Capture Camera");
        cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.14f, 0.12f); // a dusk-street tone: glass must read over it
        cam.nearClipPlane = 0.3f;
        cam.enabled = false;
        trash.Add(camGo);

        var level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "start" },
            new QuestNodeDefinition { id = "line_a.clay", requiredNodes = new[] { "start" } },
            new QuestNodeDefinition { id = "line_a.puzzle", requiredNodes = new[] { "line_a.clay" } },
            new QuestNodeDefinition { id = "courtyard", requiredNodes = new[] { "start" } },
            new QuestNodeDefinition { id = "final_puzzle", requiredNodes = new[] { "courtyard" } },
        };
#if UNITY_EDITOR
        // The real items (names and icons) from the level asset.
        var real = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/_Atlas/Levels/Mesopotamia.asset");
        if (real != null) level.keyItems = real.keyItems;
#endif
        trash.Add(level);

        var sessionGo = new GameObject("Level Session");
        sessionGo.SetActive(false);
        session = sessionGo.AddComponent<LevelSession>();
        typeof(LevelSession).GetField("definition", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(session, level);
        sessionGo.SetActive(true);
        trash.Add(sessionGo);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        BattleStatus.Set(false);
        foreach (var o in trash) if (o != null) Object.Destroy(o);
        trash.Clear();
        foreach (var es in Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None))
            Object.Destroy(es.gameObject);
        yield return null;
    }

    // ------------------------------------------------------------ minigames

    private MinigameStation Station(MinigameKind kind, string node)
    {
        var dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
        dialogue.nodes = new[] { new DialogueNode { text = "-", choices = new[] { new DialogueChoice { text = "Começar" } } } };
        trash.Add(dialogue);
        var go = new GameObject("Station");
        go.AddComponent<BoxCollider>();
        go.AddComponent<PropInteractable>().dialogue = dialogue;
        var station = go.AddComponent<MinigameStation>();
        station.kind = kind;
        station.solvesNode = node;
        station.lineLabels = new[] { "Rações para os pedreiros da muralha", "Jarras de cerveja para o templo", "Trabalhadores do canal" };
        station.lineCounts = new[] { 75, 23, 132 };
        station.solvedHoldSeconds = 1000f; // hold the solved panel for the shot
        trash.Add(go);
        return station;
    }

    private static Button ButtonLabelled(MinigameStation station, string text) =>
        station.GetComponentsInChildren<Button>().First(b => b.GetComponentInChildren<TextMeshProUGUI>()?.text.Contains(text) == true);

    private static void Click(MinigameStation station, string text, int times = 1)
    {
        var button = ButtonLabelled(station, text);
        for (int i = 0; i < times; i++) button.onClick.Invoke();
    }

    [UnityTest]
    public IEnumerator A_Receipt()
    {
        var station = Station(MinigameKind.Receipt, "line_a.puzzle");
        yield return null; // Start
        session.ReachNode("line_a.clay");
        station.Open();
        Assert.IsTrue(station.IsOpen);
        yield return null;
        yield return Shoot("receipt_1_fresh");

        Click(station, "(60)");
        Click(station, "(10)");
        Click(station, "(1)", 2);
        Click(station, "Conferir");
        yield return null;
        yield return Shoot("receipt_2_too_few_72_of_75");

        Click(station, "(1)", 3);
        Click(station, "Conferir");
        yield return null;
        Assert.AreEqual(1, station.Receipt.Line);
        yield return Shoot("receipt_3_line2_active");

        Click(station, "(1)", 30);
        yield return null;
        yield return Shoot("receipt_4_thirty_small");

        Click(station, "(60)", 3);
        Click(station, "(10)", 9);
        Click(station, "Conferir");
        yield return null;
        yield return Shoot("receipt_5_overflow_42_signs_too_many");

        Click(station, "Apagar", 42);
        Click(station, "(10)", 2);
        Click(station, "(1)", 3);
        Click(station, "Conferir");
        Click(station, "(60)", 2);
        Click(station, "(10)", 1);
        Click(station, "(1)", 2);
        Click(station, "Conferir");
        yield return null;
        Assert.IsTrue(station.Receipt.IsSolved);
        yield return Shoot("receipt_6_solved");
        station.Close();
    }

    [UnityTest]
    public IEnumerator B_Mosaic()
    {
        var station = Station(MinigameKind.Mosaic, "final_puzzle");
        yield return null;
        session.ReachNode("courtyard");
        station.Open();
        Assert.IsTrue(station.IsOpen);
        yield return null;
        yield return Shoot("mosaic_1_fresh");

        var mosaic = station.Mosaic;
        var gaps = Enumerable.Range(0, mosaic.CellCount).Where(mosaic.IsGap).ToList();
        var buttons = station.GetComponentsInChildren<Button>().Where(b => b.name == "Cell").ToList();
        Assert.AreEqual(gaps.Count, buttons.Count);
        for (int k = 0; k < gaps.Count / 2; k++)
            for (int guard = 0; guard < 4 && mosaic.At(gaps[k]) != mosaic.Expected(gaps[k]); guard++) buttons[k].onClick.Invoke();
        buttons[gaps.Count - 1].onClick.Invoke(); // one cone in, maybe wrong
        yield return null;
        yield return Shoot("mosaic_2_partial");

        for (int k = 0; k < gaps.Count; k++)
            for (int guard = 0; guard < 4 && mosaic.At(gaps[k]) != mosaic.Expected(gaps[k]); guard++) buttons[k].onClick.Invoke();
        yield return null;
        Assert.IsTrue(mosaic.IsSolved);
        yield return Shoot("mosaic_3_solved");
        station.Close();
    }

    // ------------------------------------------------------------ HUDs

    [UnityTest]
    public IEnumerator C_Huds()
    {
        var level = session.Definition;
        Assume.That(level.keyItems.Length > 0, "Mesopotamia.asset keyItems not loaded");
        var objectives = level.keyItems.Where(i => i.IsObjective).ToList();
        var missions = level.keyItems.Where(i => i.missionItem).ToList();
        Debug.Log($"[UiCapture] objectives: {string.Join(", ", objectives.Select(i => $"{i.id} ({i.displayName}, icon {(i.icon != null)})"))}");
        Debug.Log($"[UiCapture] missions: {string.Join(", ", missions.Select(i => $"{i.id} ({i.displayName}, icon {(i.icon != null)})"))}");

        // Granted before the HUDs start, so nothing is mid-pulse in the shot.
        session.State.AddItem(objectives[0].id);
        session.State.AddItem(objectives[1].id);
        session.State.GrantItem(missions.OrderByDescending(i => i.displayName.Length).First().id);

        var hudGo = new GameObject("HUDs");
        hudGo.AddComponent<FragmentHud>();
        hudGo.AddComponent<CarriedItemHud>();
        trash.Add(hudGo);
        yield return null;
        yield return null;

        BattleStatus.Set(false);
        yield return Shoot("hud_1_exploring");

        // A second mission item: the bag row grows and the newest is named.
        var other = missions.First(i => i.id != session.State.NewestCarried);
        session.State.GrantItem(other.id);
        yield return null;
        yield return Shoot("hud_2_bag_two_items");

        BattleStatus.Set(true);
        yield return null;
        yield return Shoot("hud_3_in_battle_expect_empty");
        BattleStatus.Set(false);
        yield return null;
        yield return Shoot("hud_4_after_battle");
    }

    // ------------------------------------------------------------ Navin

    private const string LongIntro =
        "Estamos em Uruk, por volta de 2700 a.C. O rei tomou a forma de Gilgamesh, perdeu Enkidu e, com medo da " +
        "morte, congelou a cidade. Precisamos dos três pedaços da tábua de lápis-lazúli.";

    [UnityTest]
    public IEnumerator D_NavinBubble()
    {
        yield return SceneManager.LoadSceneAsync("Mesopotamia");
        var brainType = Type.GetType("NavigatorBrain, Atlas.Navigator");
        var bubbleType = Type.GetType("SpeechBubble, Atlas.Navigator");
        Assert.NotNull(brainType);
        Assert.NotNull(bubbleType);

        // The intro line(s) of `start` play first, from NavigatorBrain.Start.
        for (int i = 0; i < 4; i++)
        {
            yield return WaitRealtime(2.5f);
            yield return ShootGame($"bubble_intro_t{(i + 1) * 2.5f:0.0}s", bubbleType);
        }

        var brain = Object.FindFirstObjectByType(brainType) as MonoBehaviour;
        Assert.NotNull(brain, "NavigatorBrain");
        // Clear the queue (OnDisable) so our line plays now.
        brain.enabled = false;
        brain.enabled = true;
        brainType.GetMethod("SayFixed").Invoke(brain, new object[] { new[] { LongIntro } });
        yield return WaitRealtime(2f);
        yield return ShootGame("bubble_long_t2s", bubbleType);
        yield return WaitRealtime(4.5f);
        yield return ShootGame("bubble_long_t6.5s_full", bubbleType);
        var bubble = Object.FindFirstObjectByType(bubbleType) as Component;
        var label = bubble.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault();
        if (label != null)
            Debug.Log($"[UiCapture] bubble label overflow={label.isTextOverflowing} lines={label.textInfo.lineCount} " +
                      $"rect={label.rectTransform.rect} text='{label.text}'");
    }

    // ------------------------------------------------------------ narrative v2 (W1, W2, W4, W6)

    private static QuestNodeDefinition N(string id, string[] req, string title, string objective, string journal = null) =>
        new QuestNodeDefinition { id = id, title = title, requiredNodes = req ?? Array.Empty<string>(), objectiveText = objective, journalText = journal };

    private static SubQuestDefinition Child(string id, string title, params string[] nodes) =>
        new SubQuestDefinition { id = id, title = title, nodeIds = nodes };

    /// <summary>Hand-built level: one main quest with three open paths; extras add a finished path and two side quests.</summary>
    private LevelDefinition RichLevel(bool extras)
    {
        var level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.displayName = "Mesopotâmia";
        level.keyItems = session.Definition.keyItems;
        string[] start = { "start" };
        var nodes = new List<QuestNodeDefinition>
        {
            N("start", null, "Chegada", "", "Cheguei a Uruk e a cidade está parada, como se alguém tivesse segurado o fôlego dela."),
            N("a1", start, "Falar com o escriba", "Fale com o escriba na casa das tábuas.", "O escriba guarda as contas da cidade e pediu uma ajuda com a argila."),
            N("a2", new[] { "a1" }, "Levar a argila", "Leve a argila fresca até o escriba.", "Entreguei a argila. Agora ele consegue registrar as rações."),
            N("a3", new[] { "a2" }, "Conferir o recibo", "Confira o recibo das rações com o escriba."),
            N("b1", start, "Falar com a fazendeira", "Procure a fazendeira perto do canal.", "A fazendeira disse que a cevada não chega ao armazém porque a comporta travou."),
            N("b2", new[] { "b1" }, "Abrir a comporta", "Abra a comporta do canal."),
            N("c1", start, "Falar com o astrônomo", "Suba até o observatório e fale com o astrônomo.", "O astrônomo anota o céu todas as noites e me mostrou a tábua dele."),
            N("c2", new[] { "c1" }, "Ler o céu", "Leia o céu com o astrônomo."),
        };
        var main = new List<SubQuestDefinition> { Child("A", "O escriba", "a1", "a2", "a3"), Child("B", "A cevada", "b1", "b2"), Child("C", "O céu", "c1", "c2") };
        var quests = new List<QuestDefinition>();
        if (extras)
        {
            nodes.Add(N("d1", start, "Cruzar o portão", "", "Passei pelo portão da cidade depois de conversar com o guarda."));
            nodes.Add(N("s1a", start, "Achar a brasa", "Pegue a brasa no braseiro do templo.", "Um sacerdote me pediu uma brasa para acender o braseiro apagado."));
            nodes.Add(N("s1b", new[] { "s1a" }, "Acender o braseiro", "Leve a brasa até o braseiro apagado antes que ela esfrie."));
            nodes.Add(N("s2a", start, "Ajudar o mercador", "Ajude o mercador a recuperar o cesto.", "O mercador perdeu um cesto perto da muralha e anda aflito."));
            nodes.Add(N("s2b", new[] { "s2a" }, "Devolver o cesto", "Devolva o cesto ao mercador."));
            main.Insert(0, Child("D", "A chegada", "d1"));
            quests.Add(new QuestDefinition { id = "side", title = "Favores de Uruk", sideQuest = true, subQuests = new[] { Child("S1", "A brasa do templo", "s1a", "s1b"), Child("S2", "O cesto do mercador", "s2a", "s2b") } });
        }
        quests.Insert(0, new QuestDefinition { id = "main", title = "A tábua de Uruk", subQuests = main.ToArray() });
        level.nodes = nodes.ToArray();
        level.quests = quests.ToArray();
        return level;
    }

    private IEnumerator UseLevel(LevelDefinition level)
    {
        trash.Add(level);
        session.gameObject.SetActive(false);
        Object.Destroy(session.gameObject);
        var go = new GameObject("Level Session (rich)");
        go.SetActive(false);
        session = go.AddComponent<LevelSession>();
        typeof(LevelSession).GetField("definition", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(session, level);
        go.SetActive(true);
        trash.Add(go);
        yield return null;
    }

    private void Reach(params string[] ids)
    {
        foreach (var id in ids) Assert.IsTrue(session.State.Reach(session.Definition.FindNode(id)), id);
    }

    private PauseMenuController OpenPause()
    {
        var go = new GameObject("Pause");
        trash.Add(go);
        var menu = go.AddComponent<PauseMenuController>();
        menu.Open();
        return menu;
    }

    private static void Call(object target, string method) =>
        target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, null);

    private IEnumerator ShowPage(PauseMenuController menu, string method)
    {
        Call(menu, method);
        yield return null;
        yield return WaitRealtime(1.2f); // the panel unfolds on unscaled time
    }

    [UnityTest]
    public IEnumerator E_BagThreeBurning()
    {
        var missions = session.Definition.keyItems.Where(i => i.missionItem).ToList();
        Assume.That(missions.Count >= 3, "need 3 mission items in Mesopotamia.asset");
        foreach (var m in missions.Take(3)) session.State.GrantItem(m.id);
        var hudGo = new GameObject("HUDs");
        hudGo.AddComponent<CarriedItemHud>();
        trash.Add(hudGo);
        yield return WaitRealtime(0.1f);
        yield return null;
        yield return WaitRealtime(1.5f); // pulse over
        yield return Shoot("hud_bag_three");
        session.State.BurningItem = session.State.Carried[0];
        session.State.CarriedRemaining01 = 0.3f;
        yield return null;
        yield return Shoot("hud_bag_three_burning_oldest_30pct");
        session.State.BurningItem = session.State.NewestCarried;
        session.State.CarriedRemaining01 = 0.6f;
        yield return null;
        yield return Shoot("hud_bag_three_burning_newest_60pct");
    }

    [UnityTest]
    public IEnumerator F_PauseItemsDrop()
    {
        var level = session.Definition;
        level.displayName = "Mesopotâmia";
        foreach (var f in level.keyItems.Where(i => i.IsObjective).Take(1)) session.State.AddItem(f.id);
        foreach (var m in level.keyItems.Where(i => i.missionItem).Take(3)) session.State.GrantItem(m.id);
        var menu = OpenPause();
        yield return WaitRealtime(1.2f);
        yield return ShowPage(menu, "ShowItems");
        yield return Shoot("pause_items_nothing_selected");
        var tiles = menu.GetComponentsInChildren<Button>(true).Where(b => b.name == "Item").ToList();
        Debug.Log($"[UiCapture] item tiles: {tiles.Count}");
        tiles[tiles.Count - 1].onClick.Invoke();
        yield return null;
        yield return Shoot("pause_items_carried_selected_drop_button");
        menu.Close();
    }

    [UnityTest]
    public IEnumerator G_Tracker()
    {
        yield return UseLevel(RichLevel(false));
        var go = new GameObject("HUDs");
        go.AddComponent<QuestTrackerUI>();
        trash.Add(go);
        yield return null;
        yield return null;
        yield return Shoot("tracker_choose_path");
        Reach("a1");
        yield return null;
        yield return WaitRealtime(0.7f); // flash over, toast showing
        yield return Shoot("tracker_header_child_step_toast_newquest");
        Reach("a2");
        yield return WaitRealtime(3.2f); // first toast expires, the queued one shows
        yield return null;
        yield return Shoot("tracker_toast_objective_updated");
        Reach("a3");
        yield return WaitRealtime(3.2f);
        yield return null;
        yield return Shoot("tracker_toast_completed_child");
    }

    [UnityTest]
    public IEnumerator H_PauseQuests()
    {
        yield return UseLevel(RichLevel(true));
        Reach("d1", "a1", "s1a", "s2a");
        var menu = OpenPause();
        yield return WaitRealtime(1.2f);
        yield return Shoot("pause_home_menu_six_buttons");
        yield return ShowPage(menu, "ShowQuests");
        EventSystem().SetSelectedGameObject(null);
        yield return Shoot("pause_quests_top");
        var content = menu.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "Content");
        content.anchoredPosition = new Vector2(0f, 10000f); // ScrollQuests clamps it to the bottom
        yield return null;
        yield return null;
        Debug.Log($"[UiCapture] quests content height={content.sizeDelta.y} y={content.anchoredPosition.y}");
        yield return Shoot("pause_quests_scrolled_bottom");
        // gamepad style: scroll back to the top, then select the last row's button; ScrollQuests must bring it into view
        content.anchoredPosition = Vector2.zero;
        var last = content.GetComponentsInChildren<Button>(true).Last(b => b.interactable);
        EventSystem().SetSelectedGameObject(last.gameObject);
        yield return null;
        yield return null;
        yield return Shoot("pause_quests_gamepad_selection_autoscroll");
        menu.Close();
    }

    private static UnityEngine.EventSystems.EventSystem EventSystem() => UnityEngine.EventSystems.EventSystem.current;

    [UnityTest]
    public IEnumerator I_PauseJournal()
    {
        yield return UseLevel(RichLevel(true));
        Reach("d1", "a1", "a2", "b1", "c1", "s1a", "s2a");
        var menu = OpenPause();
        yield return WaitRealtime(1.2f);
        yield return ShowPage(menu, "ShowJournal");
        yield return Shoot("pause_journal_entries");
        var content = menu.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "Content");
        content.anchoredPosition = new Vector2(0f, 10000f);
        yield return null;
        yield return null;
        Debug.Log($"[UiCapture] journal content height={content.sizeDelta.y}");
        yield return Shoot("pause_journal_scrolled_bottom");
        yield return ShowPage(menu, "ShowExit");
        yield return Shoot("pause_exit_page");
        menu.Close();
    }

    [UnityTest]
    public IEnumerator K_DialogueDimAndAgain()
    {
        yield return SceneManager.LoadSceneAsync("Mesopotamia");
        yield return null;
        var view = Object.FindFirstObjectByType<DialogueView>(FindObjectsInactive.Include);
        Assert.NotNull(view, "DialogueView in scene");
        var asset = ScriptableObject.CreateInstance<DialogueAsset>();
        trash.Add(asset);
        asset.speakerName = "Escriba";
        asset.nodes = new[]
        {
            new DialogueNode
            {
                text = "Bem-vindo à casa das tábuas. O que você quer saber?",
                againText = "De novo por aqui? Já te contei o que eu sabia, mas pergunte o que quiser.",
                choices = new[]
                {
                    new DialogueChoice { text = "Como funciona a escrita?", nextNode = 1, dimWhenRead = true },
                    new DialogueChoice { text = "Quem guarda as contas da cidade?", nextNode = 2, dimWhenRead = true },
                    new DialogueChoice { text = "Preciso de argila.", nextNode = -1 },
                },
            },
            new DialogueNode { text = "um", choices = new[] { new DialogueChoice { text = "Voltar", nextNode = 0 } } },
            new DialogueNode { text = "dois", choices = new[] { new DialogueChoice { text = "Voltar", nextNode = 0 } } },
        };
        var session = new DialogueSession();
        var oldSeen = DialogueSession.WasSeen;
        DialogueSession.WasSeen = (a, n, c) => a == asset && (n == 1 || n == 0 && c == -1);
        Assert.IsTrue(session.Begin(asset));
        Debug.Log($"[UiCapture] dialogue text='{session.CurrentText}' read0={session.IsRead(asset.nodes[0].choices[0])} read1={session.IsRead(asset.nodes[0].choices[1])}");
        view.Show(session, Object.FindFirstObjectByType<PlayerDialogueInteractor>());
        yield return WaitRealtime(4f); // reveal + response entrance
        yield return ShootGame2("dialogue_dim_read_option_and_again_text");
        view.Hide();
        DialogueSession.WasSeen = oldSeen;
    }

    private IEnumerator ShootGame2(string name)
    {
        var game = Camera.main;
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy).ToList();
        foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = game; c.planeDistance = game.nearClipPlane + 0.01f + 0.001f * (100 - Mathf.Clamp(c.sortingOrder, 0, 100)); }
        foreach (var size in Sizes) yield return Render(game, $"{name}_{size.x}x{size.y}", size);
        foreach (var c in canvases) { if (c == null) continue; c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
    }

    [UnityTest]
    public IEnumerator J_Recap()
    {
        var level = RichLevel(false);
        level.recapTitle = "Uruk, descongelada";
        level.recapLines = new[]
        {
            new RecapLine { text = "Você ajudou o escriba antes de qualquer outra pessoa." },
            new RecapLine { requiresFlags = new[] { "chose_boatman" }, text = "Você aceitou a travessia do barqueiro, mesmo sem saber o que havia do outro lado." },
            new RecapLine { requiresFlags = new[] { "!chose_boatman" }, text = "Esta linha NAO deve aparecer." },
            new RecapLine { requiresFlags = new[] { "spared" }, text = "Você poupou Gilgamesh, e ele lembrou disso na hora de se despedir." },
        };
        yield return UseLevel(level);
        session.State.SetFlag("chose_boatman", true);
        session.State.SetFlag("spared", true);
        var go = new GameObject("Recap");
        var card = go.AddComponent<LevelRecapCard>();
        card.maxHoldSeconds = 2.4f;
        trash.Add(go);
        bool loaded = false;
        float t0 = Time.realtimeSinceStartup;
        LevelExit.Leave(() => loaded = true);
        yield return WaitRealtime(0.4f);
        yield return Shoot("recap_fade_in_mid");
        while (Time.realtimeSinceStartup < t0 + 1.4f) yield return null;
        yield return Shoot("recap_card");
        // hold ends at ~0.8 + 2.4 s, then the card hides and the screen goes black over 0.8 s
        while (Time.realtimeSinceStartup < t0 + 3.5f) yield return null;
        yield return Shoot("recap_fade_out_mid");
        while (!loaded && Time.realtimeSinceStartup < t0 + 8f) yield return null;
        Assert.IsTrue(loaded, "load continuation ran");
        yield return Shoot("recap_black_end");
    }

    private static IEnumerator WaitRealtime(float seconds)
    {
        for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;) yield return null;
    }

    // ------------------------------------------------------------ capture

    /// <summary>Every root overlay canvas goes onto the capture camera; then one PNG per size.</summary>
    private IEnumerator Shoot(string name)
    {
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
            .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
        foreach (var c in canvases)
        {
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = cam.nearClipPlane + 0.01f + 0.001f * (100 - Mathf.Clamp(c.sortingOrder, 0, 100));
        }
        foreach (var size in Sizes) yield return Render(cam, $"{name}_{size.x}x{size.y}", size);
        foreach (var c in canvases)
        {
            if (c == null) continue;
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.worldCamera = null;
        }
    }

    /// <summary>The game camera with the bubble's canvas moved onto it.</summary>
    private IEnumerator ShootGame(string name, Type bubbleType)
    {
        var game = Camera.main;
        Assert.NotNull(game, "Camera.main");
        var bubble = Object.FindFirstObjectByType(bubbleType) as Component;
        var canvas = bubble.GetComponent<Canvas>();
        var mode = canvas.renderMode;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = game;
        canvas.planeDistance = game.nearClipPlane + 0.01f;
        foreach (var size in Sizes) yield return Render(game, $"{name}_{size.x}x{size.y}", size);
        canvas.renderMode = mode;
        canvas.worldCamera = null;
    }

    private static IEnumerator Render(Camera camera, string name, Vector2Int size)
    {
        var target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var previous = camera.targetTexture;
        camera.targetTexture = target;
        Canvas.ForceUpdateCanvases();
        yield return null; // canvases resize to the new target, layouts rebuild
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
        RenderTexture.active = target;
        image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        camera.targetTexture = previous;
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), image.EncodeToPNG());
        Object.Destroy(image);
        target.Release();
        Object.Destroy(target);
    }
}
