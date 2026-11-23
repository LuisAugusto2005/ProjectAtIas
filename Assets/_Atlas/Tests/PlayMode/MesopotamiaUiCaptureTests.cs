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
