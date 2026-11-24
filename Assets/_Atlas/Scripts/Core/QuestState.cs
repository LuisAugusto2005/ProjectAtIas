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
        /// <summary>How many times the player asked "where is X" per item id: the first answer is vague, the next direct.</summary>
        public readonly Dictionary<string, int> hintsAsked = new Dictionary<string, int>();
        public readonly HashSet<string> items = new HashSet<string>();
        public readonly List<VisitedPoi> visitedPois = new List<VisitedPoi>();

        public event Action<string> NodeReached;
        public event Action<string, bool> FlagChanged;
        public event Action<string> ItemAdded;
        public event Action<VisitedPoi> PoiVisited;
        public event Action<string> TrackedChanged;
        /// <summary>Quest progress notice (new quest, objective updated, completed). The HUD shows it.</summary>
        public event Action<QuestToast> Toast;

        /// <summary>A mission item just went into the bag. The HUD listens.</summary>
        public event Action<string> ItemCarried;
        /// <summary>An item left the player for any reason (delivered, burnt out, discarded).</summary>
        public event Action<string> ItemRemoved;
        /// <summary>The player chose to put a mission item down. The drop spawner listens.</summary>
        public event Action<string> ItemDiscarded;

        /// <summary>
        /// The level this session is playing. Set by <see cref="LevelSession"/>; it is what tells a
        /// mission item from an objective one, so a state without it keeps every item for good.
        /// </summary>
        public LevelDefinition Level { get; set; }

        private readonly List<string> carried = new List<string>();

        /// <summary>Mission items in the bag, oldest first. Objective items never land here.</summary>
        public IReadOnlyList<string> Carried => carried;

        public bool IsCarried(string id) => carried.Contains(id);

        /// <summary>The mission item picked up last, or null.</summary>
        public string NewestCarried => carried.Count > 0 ? carried[carried.Count - 1] : null;

        /// <summary>
        /// How much of the carried item is left, 1 to 0, for the things that do not wait — the
        /// ember going out, the clay drying. Written by whatever is counting it down (see
        /// <c>CarriedItemClock</c>) and read by the HUD. It is 1 when nothing is burning.
        /// <para>
        /// It lives here because the clock is gameplay (Atlas.Navigator) and the HUD is Atlas.UI,
        /// and the quest state is the one thing both already share — cheaper than making the UI
        /// assembly depend on the other for a single float.
        /// </para>
        /// </summary>
        public float CarriedRemaining01 { get; set; } = 1f;

        /// <summary>The carried item <see cref="CarriedRemaining01"/> belongs to, or null.</summary>
        public string BurningItem { get; set; }

        public bool IsMissionItem(string id)
        {
            if (Level == null || string.IsNullOrEmpty(id)) return false;
            var item = Level.FindItem(id);
            return item != null && item.missionItem;
        }

        /// <summary>The child quest the tracker follows. Reaching a node of a child tracks it; the pause log can pick another.</summary>
        public string TrackedChildId { get; private set; }

        public void TrackChild(string childId)
        {
            if (string.IsNullOrEmpty(childId) || childId == TrackedChildId) return;
            TrackedChildId = childId;
            TrackedChanged?.Invoke(childId);
        }

        /// <summary>Flags written by the world, not by a player decision (e.g. the ember going out). Registered by whatever sets them.</summary>
        public readonly HashSet<string> worldFlags = new HashSet<string>();

        /// <summary>True for a flag the player decided: not game memory (<c>dlg.</c>), not world state (<c>world.</c> or registered).</summary>
        public bool IsDecision(string flag) =>
            !string.IsNullOrEmpty(flag) && !flag.StartsWith("dlg.", StringComparison.Ordinal) &&
            !flag.StartsWith("world.", StringComparison.Ordinal) && !worldFlags.Contains(flag);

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
            if (node == null || HasReached(node.id)) return false;
            QuestDefinition quest = null;
            SubQuestDefinition child = null;
            var was = QuestStageStatus.Locked;
            var questWas = QuestStageStatus.Locked;
            bool owned = Level != null && QuestProgress.FindChild(Level, node.id, out quest, out child);
            if (owned)
            {
                was = QuestProgress.SubQuestStatus(Level, this, child);
                questWas = QuestProgress.Status(Level, this, quest);
            }
            reachedNodes.Add(node.id);
            ApplyFlagTokens(node.setsFlags);
            // Remove before granting: a node that swaps one item for another reads naturally.
            RemoveItems(node.removesItems);
            GrantItems(node.grantsItems);
            NodeReached?.Invoke(node.id);
            if (owned) AfterReach(quest, child, was, questWas);
            return true;
        }

        // Auto-track the child that owns the node, and say what changed.
        private void AfterReach(QuestDefinition quest, SubQuestDefinition child, QuestStageStatus was, QuestStageStatus questWas)
        {
            if (QuestProgress.SubQuestStatus(Level, this, child) == QuestStageStatus.Complete)
            {
                bool questDone = QuestProgress.Status(Level, this, quest) == QuestStageStatus.Complete && questWas != QuestStageStatus.Complete;
                Toast?.Invoke(new QuestToast(ToastKind.Completed, questDone ? quest.title : child.title));
                if (TrackedChildId == child.id) { TrackedChildId = null; TrackedChanged?.Invoke(null); }
                return;
            }
            TrackChild(child.id);
            if (was != QuestStageStatus.Active)
                Toast?.Invoke(new QuestToast(ToastKind.NewQuest, quest.sideQuest ? quest.title : child.title));
            else
            {
                var step = QuestProgress.StepOf(Level, this, child);
                if (step != null) Toast?.Invoke(new QuestToast(ToastKind.ObjectiveUpdated, step.objectiveText));
            }
        }

        /// <summary>
        /// Applies what a dialogue choice (later: a puzzle or a battle outcome) decided.
        /// <para>
        /// Order matters: flags, then items, then nodes. A <see cref="NodeReached"/> listener — the
        /// tracker, the Navigator context — must already see the decision that caused the node.
        /// </para>
        /// Returns the node ids actually reached, in order, like <see cref="ReachNodesTriggeredBy"/>.
        /// </summary>
        public List<string> Apply(LevelDefinition level, in QuestEffects effects)
        {
            ApplyFlagTokens(effects.setsFlags);
            RemoveItems(effects.removesItems);
            GrantItems(effects.grantsItems);

            var reached = new List<string>();
            if (level == null || effects.reachesNodes == null) return reached;
            foreach (var id in effects.reachesNodes)
            {
                var node = level.FindNode(id);
                if (node != null && CanReach(node) && Reach(node)) reached.Add(node.id);
            }
            return reached;
        }

        private void ApplyFlagTokens(string[] tokens)
        {
            if (tokens == null) return;
            foreach (var token in tokens)
                if (FlagToken.TryParse(token, out var name, out var value)) SetFlag(name, value);
        }

        public void SetFlag(string flag, bool value)
        {
            if (string.IsNullOrEmpty(flag) || (flags.TryGetValue(flag, out var old) && old == value)) return;
            flags[flag] = value;
            FlagChanged?.Invoke(flag, value);
        }

        /// <summary>
        /// Gives one item. A mission item goes into the bag (any number); anything else is kept.
        /// Returns false when nothing changed.
        /// </summary>
        public bool GrantItem(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (!IsMissionItem(id)) return AddItem(id);

            if (carried.Contains(id)) return false;
            carried.Add(id);
            ItemCarried?.Invoke(id);
            return true;
        }

        /// <summary>Takes one item back: a carried one or a kept one.</summary>
        public bool RemoveItem(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (carried.Remove(id))
            {
                if (BurningItem == id) { BurningItem = null; CarriedRemaining01 = 1f; }
                ItemRemoved?.Invoke(id);
                return true;
            }
            if (!items.Remove(id)) return false;
            ItemRemoved?.Invoke(id);
            return true;
        }

        /// <summary>
        /// The player puts a mission item down. Mission items only: objective and kept items cannot be
        /// thrown away. Raises <see cref="ItemDiscarded"/> after the removal.
        /// </summary>
        public bool Discard(string id)
        {
            if (!carried.Contains(id) || !RemoveItem(id)) return false;
            ItemDiscarded?.Invoke(id);
            return true;
        }

        /// <summary>True when the player holds this item, whether carried or kept.</summary>
        public bool Has(string id) => carried.Contains(id) || items.Contains(id);

        public bool AddItem(string item)
        {
            if (string.IsNullOrEmpty(item) || !items.Add(item)) return false;
            ItemAdded?.Invoke(item);
            return true;
        }

        private void GrantItems(string[] ids)
        {
            if (ids == null) return;
            foreach (var id in ids) GrantItem(id);
        }

        private void RemoveItems(string[] ids)
        {
            if (ids == null) return;
            foreach (var id in ids) RemoveItem(id);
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
