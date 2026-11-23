using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;
using Atlas.Exploration;
using UnityEngine;

/// <summary>
/// "Largar aqui": a mission item the player puts down becomes a placeholder cube at their feet with a
/// "Pegar / Deixar" prompt, and disappears when the item is owned again (picked up here or at its source).
/// shortcut: a primitive cube until item art exists; the choice effects go through <see cref="QuestNpcTrigger"/>.
/// </summary>
public sealed class DroppedItemSpawner : MonoBehaviour
{
    private readonly Dictionary<string, GameObject> drops = new Dictionary<string, GameObject>();
    private LevelSession session;

    private void Start()
    {
        session = LevelSession.Current;
        if (session == null) return;
        session.State.ItemDiscarded += OnDiscarded;
        session.State.ItemCarried += OnCarried;
        session.State.NodeReached += OnNodeReached;
    }

    private void OnDestroy()
    {
        if (session?.State == null) return;
        session.State.ItemDiscarded -= OnDiscarded;
        session.State.ItemCarried -= OnCarried;
        session.State.NodeReached -= OnNodeReached;
    }

    // The node that closes a pickup window takes the item back: a dropped copy goes too.
    private void OnNodeReached(string nodeId)
    {
        var node = session.Definition.FindNode(nodeId);
        if (node?.removesItems == null) return;
        foreach (var id in node.removesItems) OnCarried(id);
    }

    private void OnCarried(string id)
    {
        if (!drops.TryGetValue(id, out var go)) return;
        drops.Remove(id);
        if (go != null) Destroy(go);
    }

    private void OnDiscarded(string id)
    {
        var player = FindFirstObjectByType<PlayerController>();
        // A burning item put down is out: no pickup, or the ember could be relit with a full clock.
        if (CarriedItemClock.Instance != null && CarriedItemClock.Instance.Burns(id)) return;
        if (drops.TryGetValue(id, out var old) && old != null) Destroy(old);

        var item = session.Definition.FindItem(id);
        string name = item != null ? item.displayName : "Item";
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Dropped " + id;
        cube.transform.localScale = Vector3.one * 0.35f;
        Transform feet = player != null ? player.transform : transform; // fallback: this object (tests)
        Vector3 at = feet.position + feet.forward * 0.8f;
        cube.transform.position = at + Vector3.up * 0.2f;

        var prop = cube.AddComponent<PropInteractable>();
        prop.promptOverride = "Aperte E / X para pegar";
        var dialogue = ScriptableObject.CreateInstance<DialogueAsset>();
        dialogue.name = "Dropped " + id;
        dialogue.speakerName = name;
        dialogue.nodes = new[]
        {
            new DialogueNode
            {
                text = name + " está no chão.",
                choices = new[]
                {
                    new DialogueChoice { text = "Pegar", grantsItems = new[] { id } },
                    new DialogueChoice { text = "Deixar aí" },
                },
            },
        };
        prop.dialogue = dialogue;
        cube.AddComponent<QuestNpcTrigger>();
        drops[id] = cube;
    }
}
