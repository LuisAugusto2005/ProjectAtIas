using System;
using System.Collections.Generic;

namespace Atlas.Core
{
    public sealed class VisitedPoi
    {
        public string id;
        public string displayName;
        public string facts;
    }

    /// <summary>
    /// Runtime progress of one level session. Resets when the level is left.
    /// shortcut: no save/load yet; serialize these collections when persistence is needed.
    /// </summary>
    public sealed class QuestState
    {
        public readonly HashSet<string> reachedNodes = new HashSet<string>();
        public readonly Dictionary<string, bool> flags = new Dictionary<string, bool>();
        public readonly HashSet<string> items = new HashSet<string>();
        public readonly List<VisitedPoi> visitedPois = new List<VisitedPoi>();

        public event Action<string> NodeReached;
        public event Action<string, bool> FlagChanged;
        public event Action<string> ItemAdded;
        public event Action<VisitedPoi> PoiVisited;
        public event Action<string> TrackedQuestChanged;

        /// <summary>Quest the tracker follows. NPCs, dialogue and the pause menu set it; the HUD only reads it.</summary>
        public string TrackedQuestId { get; private set; }

        public void TrackQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId) || questId == TrackedQuestId) return;
            TrackedQuestId = questId;
            TrackedQuestChanged?.Invoke(questId);
        }

        public bool HasReached(string nodeId) => reachedNodes.Contains(nodeId);

        public bool CanReach(QuestNodeDefinition node)
        {
            if (node == null || HasReached(node.id)) return false;
            foreach (var required in node.requiredNodes)
                if (!HasReached(required)) return false;
            return true;
        }

        public bool Reach(QuestNodeDefinition node)
        {
            if (node == null || !reachedNodes.Add(node.id)) return false;
            foreach (var flag in node.setsFlags) SetFlag(flag, true);
            foreach (var item in node.grantsItems) AddItem(item);
            NodeReached?.Invoke(node.id);
            return true;
        }

        public void SetFlag(string flag, bool value)
        {
            if (string.IsNullOrEmpty(flag) || (flags.TryGetValue(flag, out var old) && old == value)) return;
            flags[flag] = value;
            FlagChanged?.Invoke(flag, value);
        }

        public void AddItem(string item)
        {
            if (!string.IsNullOrEmpty(item) && items.Add(item)) ItemAdded?.Invoke(item);
        }

        public bool VisitPoi(string id, string displayName, string facts)
        {
            if (string.IsNullOrEmpty(id) || visitedPois.Exists(p => p.id == id)) return false;
            var poi = new VisitedPoi { id = id, displayName = displayName, facts = facts };
            visitedPois.Add(poi);
            PoiVisited?.Invoke(poi);
            return true;
        }

        /// <summary>
        /// Reaches every node triggered by this POI, repeating so chained nodes resolve in one visit.
        /// Returns the ids reached by this call, in order, so callers can react to what just happened.
        /// </summary>
        public List<string> ReachNodesTriggeredBy(LevelDefinition level, string poiId)
        {
            var reached = new List<string>();
            bool progressed = true;
            while (progressed)
            {
                progressed = false;
                foreach (var node in level.nodes)
                {
                    if (node.triggerPoiId != poiId || !CanReach(node) || !Reach(node)) continue;
                    reached.Add(node.id);
                    progressed = true;
                }
            }
            return reached;
        }
    }
}
