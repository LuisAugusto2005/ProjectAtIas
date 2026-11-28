using Atlas.Core;
using Atlas.Dialogue;
using Atlas.UI;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// The trail points at where the player must go: to whoever hands over a missing mission item first, and to the
/// person the step is for once the item is in hand.
/// </summary>
public sealed class QuestTrailTests
{
    private static PropInteractable Make(string name, Vector3 at, DialogueChoice choice)
    {
        var go = new GameObject(name);
        go.transform.position = at;
        var target = go.AddComponent<PropInteractable>();
        var dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
        dialogue.nodes = new[] { new DialogueNode { text = "...", choices = new[] { choice } } };
        target.dialogue = dialogue;
        return target;
    }

    [Test]
    public void AMissingItemSendsThePlayerToTheGiver_AndHavingItSendsThemToTheNpc()
    {
        var node = new QuestNodeDefinition { id = "deliver", removesItems = new[] { "item.x" } };
        var npc = Make("Npc", new Vector3(30f, 0f, 0f), new DialogueChoice { text = "Entrego.", reachesNodes = new[] { "deliver" } });
        var giver = Make("Giver", new Vector3(10f, 0f, 0f), new DialogueChoice { text = "Levo.", grantsItems = new[] { "item.x" } });
        var targets = new InteractableTarget[] { npc, giver };
        var state = new QuestState();

        try
        {
            Assert.IsTrue(QuestTrailTargets.Find(node, state, Vector3.zero, targets, null, null, out var pos));
            Assert.AreEqual(giver.transform.position, pos, "without the item the trail goes to who grants it");

            state.items.Add("item.x");
            Assert.IsTrue(QuestTrailTargets.Find(node, state, Vector3.zero, targets, null, null, out pos));
            Assert.AreEqual(npc.transform.position, pos, "with the item it goes to who takes it");
        }
        finally
        {
            foreach (var t in targets)
            {
                Object.DestroyImmediate(t.dialogue);
                Object.DestroyImmediate(t.gameObject);
            }
        }
    }
}
