using System.Collections;
using System.Reflection;
using Atlas.Core;
using Atlas.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// The fragment strip is the level's declared goal, but only once the player has a piece of it.
/// Three empty slots from the first minute are a scoreboard reading zero.
/// </summary>
public sealed class FragmentHudTests
{
    private LevelDefinition level;
    private GameObject sessionGo, hudGo;
    private LevelSession session;
    private FragmentHud hud;

    private Canvas Strip => hudGo.GetComponentInChildren<Canvas>(true);

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[] { new QuestNodeDefinition { id = "start" } };
        level.keyItems = new[]
        {
            // IsObjective is derived: neither a mission item nor a kept one.
            new KeyItem { id = "fragment_a", displayName = "Fragmento da escrita" },
            new KeyItem { id = "fragment_b", displayName = "Fragmento da cevada" },
            new KeyItem { id = "fragment_c", displayName = "Fragmento do céu" },
        };

        sessionGo = new GameObject("Level Session");
        sessionGo.SetActive(false); // the definition must be in place before Awake
        session = sessionGo.AddComponent<LevelSession>();
        typeof(LevelSession).GetField("definition", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(session, level);
        sessionGo.SetActive(true);

        BattleStatus.Set(false);
        hudGo = new GameObject("HUDs");
        hud = hudGo.AddComponent<FragmentHud>();
        yield return null; // Start
    }

    [TearDown]
    public void TearDown()
    {
        BattleStatus.Set(false);
        Object.Destroy(hudGo);
        Object.Destroy(sessionGo);
        Object.Destroy(level);
    }

    [UnityTest]
    public IEnumerator WithNoFragments_TheStripIsOffScreen()
    {
        Assert.IsNotNull(Strip, "a faixa é construída mesmo escondida: aparecer é só ligar o canvas");
        Assert.IsFalse(Strip.enabled,
            "Com zero fragmentos a faixa não entra na tela: três vagas vazias na primeira hora são " +
            "um placar de zero, não um objetivo.");
        yield break;
    }

    [UnityTest]
    public IEnumerator TheFirstFragment_BringsTheStripIn_AndItStays()
    {
        session.State.AddItem("fragment_a");
        yield return null;
        Assert.IsTrue(Strip.enabled, "o primeiro pedaço traz a faixa para a tela");

        session.State.AddItem("fragment_b");
        yield return null;
        Assert.IsTrue(Strip.enabled, "e ela fica: agora as vagas vazias dizem o que falta");
    }

    [UnityTest]
    public IEnumerator TheDuel_HidesIt_EvenWithFragments()
    {
        session.State.AddItem("fragment_a");
        yield return null;

        BattleStatus.Set(true);
        yield return null;
        Assert.IsFalse(Strip.enabled, "o duelo tem a HUD dele; os fragmentos saem da frente");

        BattleStatus.Set(false);
        yield return null;
        Assert.IsTrue(Strip.enabled, "e voltam depois");
    }
}
