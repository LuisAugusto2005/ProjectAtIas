using System.Collections;
using System.Reflection;
using Atlas.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>The ember: unrelated pickups leave its clock alone, putting it down puts it out for good, and a closing node clears drops.</summary>
public sealed class BurningItemTests
{
    private LevelDefinition level;
    private GameObject go;
    private LevelSession session;
    private CarriedItemClock clock;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        level = ScriptableObject.CreateInstance<LevelDefinition>();
        level.nodes = new[]
        {
            new QuestNodeDefinition { id = "start" },
            new QuestNodeDefinition { id = "close", requiredNodes = new[] { "start" }, removesItems = new[] { "item.pot" } },
        };
        level.keyItems = new[]
        {
            new KeyItem { id = "item.ember", displayName = "Brasa", missionItem = true },
            new KeyItem { id = "item.clay", displayName = "Argila", missionItem = true },
            new KeyItem { id = "item.pot", displayName = "Pote", missionItem = true },
        };
        go = new GameObject("Session");
        go.SetActive(false);
        session = go.AddComponent<LevelSession>();
        typeof(LevelSession).GetField("definition", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(session, level);
        clock = go.AddComponent<CarriedItemClock>();
        clock.burns = new[] { new CarriedItemClock.Burn { itemId = "item.ember", seconds = 100f, expiredFlag = "apagou" } };
        go.AddComponent<DroppedItemSpawner>();
        go.SetActive(true);
        yield return null;
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var drop in GameObject.FindObjectsByType<Atlas.Dialogue.PropInteractable>(FindObjectsSortMode.None))
            Object.Destroy(drop.gameObject);
        Object.Destroy(go);
        Object.DestroyImmediate(level);
    }

    [UnityTest]
    public IEnumerator PickingUpAnotherItem_DoesNotRestartTheBurn()
    {
        session.State.GrantItem("item.ember");
        yield return null;
        
        typeof(CarriedItemClock).GetField("left", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(clock, 50f);

        session.State.GrantItem("item.clay");

        Assert.AreEqual("item.ember", clock.BurningItem);
        Assert.AreEqual(50f, (float)typeof(CarriedItemClock).GetField("left", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(clock), 1f);
    }

    [UnityTest]
    public IEnumerator DiscardingTheEmber_PutsItOut_AndLeavesNoPickup()
    {
        string expired = null;
        clock.Expired += id => expired = id;
        session.State.GrantItem("item.ember");
        yield return null;

        session.State.Discard("item.ember");
        yield return null;

        Assert.AreEqual("item.ember", expired);
        Assert.IsTrue(session.State.flags["apagou"]);
        Assert.IsNull(clock.BurningItem);
        Assert.AreEqual(0, GameObject.FindObjectsByType<Atlas.Dialogue.PropInteractable>(FindObjectsSortMode.None).Length,
            "A cube that re-grants the ember would relight it with a full clock.");
    }

    [UnityTest]
    public IEnumerator ANodeThatRemovesTheItem_ClearsItsDroppedCopy()
    {
        session.State.GrantItem("item.pot");
        session.State.Discard("item.pot");
        yield return null;
        Assert.AreEqual(1, GameObject.FindObjectsByType<Atlas.Dialogue.PropInteractable>(FindObjectsSortMode.None).Length);

        session.ReachNode("close");
        yield return null;

        Assert.AreEqual(0, GameObject.FindObjectsByType<Atlas.Dialogue.PropInteractable>(FindObjectsSortMode.None).Length);
    }
}
