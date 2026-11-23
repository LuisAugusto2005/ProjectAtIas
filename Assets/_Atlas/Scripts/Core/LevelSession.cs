using UnityEngine;

namespace Atlas.Core
{
    /// <summary>One per gameplay scene. Holds the level data and the runtime quest state.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class LevelSession : MonoBehaviour
    {
        public static LevelSession Current { get; private set; }

        [SerializeField] private LevelDefinition definition;

        public LevelDefinition Definition => definition;
        public QuestState State { get; private set; }

        private void Awake()
        {
            Current = this;
            State = new QuestState { Level = definition }; // tells a mission item from an objective one
            if (definition != null && definition.nodes.Length > 0) State.Reach(definition.nodes[0]);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public void VisitPoi(string id, string displayName, string facts)
        {
            State.VisitPoi(id, displayName, facts);
            if (definition == null) return;
            // Re-entering counts too: a POI seen before its node's requirements were met can trigger it later.
            var reached = State.ReachNodesTriggeredBy(definition, id);
            // Walking into a line's POI is what "talking to its NPC" means today, so it also moves the tracker.
            for (int i = reached.Count - 1; i >= 0; i--)
            {
                var quest = QuestProgress.QuestContaining(definition, reached[i]);
                if (quest == null) continue;
                State.TrackQuest(quest.id);
                break;
            }
        }

        public bool ReachNode(string nodeId)
        {
            var node = definition != null ? definition.FindNode(nodeId) : null;
            return node != null && State.CanReach(node) && State.Reach(node);
        }

        /// <summary>Points the quest tracker at this quest. Entry point for NPCs, dialogue and the pause menu.</summary>
        public void TrackQuest(string questId) => State.TrackQuest(questId);
    }
}
