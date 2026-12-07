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
            State.NodeReached += OnNodeReached;
            if (definition != null && definition.nodes.Length > 0) State.Reach(definition.nodes[0]);
        }

        private void OnDestroy()
        {
            if (State != null) State.NodeReached -= OnNodeReached;
            if (Current == this) Current = null;
        }

        /// <summary>
        /// Reaching the level's last node finishes the scene for good: the globe will not open it again
        /// (<see cref="AtlasProgress"/>). Recorded here and not at the exit portal, so a player who reaches the
        /// ending and then quits from the pause menu does not have to beat the boss a second time.
        /// </summary>
        private void OnNodeReached(string id)
        {
            if (id == AtlasProgress.FinishNode && Application.isPlaying) AtlasProgress.MarkCompleted(gameObject.scene.name);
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
