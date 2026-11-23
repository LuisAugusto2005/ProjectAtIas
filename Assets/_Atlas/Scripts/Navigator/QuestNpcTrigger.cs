using Atlas.Core;
using Atlas.Dialogue;
using UnityEngine;

/// <summary>
/// Reaches quest nodes when the player talks to this NPC, and points the quest tracker at that quest.
/// Nodes are reached in order, so a contact node and the node behind it can both resolve in one talk.
/// Nodes whose requirements are not met yet are simply skipped, and talking again retries them.
/// </summary>
[RequireComponent(typeof(InteractableTarget))]
public class QuestNpcTrigger : MonoBehaviour
{
    [Tooltip("Ids de QuestNodeDefinition a alcançar ao falar, em ordem.")]
    public string[] reachesNodes = new string[0];
    [Tooltip("Quest a rastrear. Vazio: usa a quest do primeiro nó alcançado.")]
    public string tracksQuestId = "";
    [Tooltip("Marcar para disparar no fim da conversa em vez do começo.")]
    public bool onConversationEnd;

    private InteractableTarget npc;

    private void Awake() => TryGetComponent(out npc);

    private void OnEnable()
    {
        if (npc == null) return;
        if (onConversationEnd) npc.ConversationEnded += Fire;
        else npc.ConversationStarted += Fire;
        npc.ChoiceMade += ApplyChoice;
    }

    private void OnDisable()
    {
        if (npc == null) return;
        npc.ConversationEnded -= Fire;
        npc.ConversationStarted -= Fire;
        npc.ChoiceMade -= ApplyChoice;
    }

    /// <summary>
    /// A decision taken in this conversation. The choice carries opaque strings; here is where they
    /// become flags, items and reached nodes.
    /// </summary>
    private void ApplyChoice(DialogueChoice choice)
    {
        var session = LevelSession.Current;
        if (session == null || session.Definition == null) return;

        var effects = new QuestEffects(choice.setsFlags, choice.grantsItems, choice.reachesNodes,
            choice.removesItems);
        if (effects.IsEmpty) return;

        var reached = session.State.Apply(session.Definition, effects);
        if (reached.Count == 0) return;

        string questId = tracksQuestId;
        if (string.IsNullOrEmpty(questId))
            questId = QuestProgress.QuestContaining(session.Definition, reached[0])?.id;
        if (!string.IsNullOrEmpty(questId)) session.TrackQuest(questId);
    }

    private void Fire()
    {
        var session = LevelSession.Current;
        if (session == null || session.Definition == null) return;

        string firstReached = null;
        foreach (var nodeId in reachesNodes)
        {
            if (!session.ReachNode(nodeId)) continue;
            if (firstReached == null) firstReached = nodeId;
        }

        string questId = tracksQuestId;
        if (string.IsNullOrEmpty(questId) && firstReached != null)
            questId = QuestProgress.QuestContaining(session.Definition, firstReached)?.id;
        if (!string.IsNullOrEmpty(questId)) session.TrackQuest(questId);
    }
}
