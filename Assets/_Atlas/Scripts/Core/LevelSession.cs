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
            State.ReachNodesTriggeredBy(definition, id);
        }

        public bool ReachNode(string nodeId)
        {
            var node = definition != null ? definition.FindNode(nodeId) : null;
            return node != null && State.CanReach(node) && State.Reach(node);
        }
    }
}
