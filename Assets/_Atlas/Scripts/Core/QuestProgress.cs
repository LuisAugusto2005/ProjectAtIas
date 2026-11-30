using System;
using System.Collections.Generic;
using System.Linq;

namespace Atlas.Core
{
    public enum ToastKind { NewQuest, ObjectiveUpdated, Completed }

    /// <summary>A short on-screen notice about quest progress; the text is already PT-BR.</summary>
    public readonly struct QuestToast
    {
        public readonly ToastKind Kind;
        public readonly string Text;
        public QuestToast(ToastKind kind, string text) { Kind = kind; Text = text; }
    }

    /// <summary>What the tracker shows: a header (quest + done/total), a child, its step, or a list of paths to choose from.</summary>
    public sealed class TrackerView
    {
        public QuestDefinition Quest;
        public SubQuestDefinition Child;
        public QuestNodeDefinition Step;
        /// <summary>Set (and Child null) when the main quest has several paths open and none started.</summary>
        public List<SubQuestDefinition> Choices;
        public int Done, Total;
    }

    /// <summary>Quest and child status, computed from the QuestState (never stored).</summary>
    public static class QuestProgress
    {
        /// <summary>Complete: every node reached. Active: some reached. Available: first node reachable. Else Locked.</summary>
        public static QuestStageStatus SubQuestStatus(LevelDefinition level, QuestState state, SubQuestDefinition subQuest)
        {
            if (subQuest.nodeIds.Length == 0) return QuestStageStatus.Complete;
            var firstNode = level.FindNode(subQuest.nodeIds[0]);
            if (firstNode == null) return QuestStageStatus.Locked;

            bool allReached = true;
            bool anyReached = false;
            foreach (var nodeId in subQuest.nodeIds)
            {
                if (state.HasReached(nodeId)) anyReached = true;
                else allReached = false;
            }
            if (allReached) return QuestStageStatus.Complete;
            if (anyReached) return QuestStageStatus.Active;
            return state.CanReach(firstNode) ? QuestStageStatus.Available : QuestStageStatus.Locked;
        }

        /// <summary>Complete when every child is; Active once any child started or finished; Available when only unstarted children are open.</summary>
        public static QuestStageStatus Status(LevelDefinition level, QuestState state, QuestDefinition quest)
        {
            if (quest.subQuests.Length == 0) return QuestStageStatus.Complete;
            bool allComplete = true, anyStarted = false, anyAvailable = false;
            foreach (var subQuest in quest.subQuests)
            {
                var status = SubQuestStatus(level, state, subQuest);
                if (status != QuestStageStatus.Complete) allComplete = false;
                if (status == QuestStageStatus.Active || status == QuestStageStatus.Complete) anyStarted = true;
                if (status == QuestStageStatus.Available) anyAvailable = true;
            }
            if (allComplete) return QuestStageStatus.Complete;
            if (anyStarted) return QuestStageStatus.Active;
            return anyAvailable ? QuestStageStatus.Available : QuestStageStatus.Locked;
        }

        /// <summary>First child that is not complete, or the last one if all are.</summary>
        public static SubQuestDefinition CurrentSubQuest(LevelDefinition level, QuestState state, QuestDefinition quest)
        {
            if (quest.subQuests.Length == 0) return null;
            foreach (var subQuest in quest.subQuests)
                if (SubQuestStatus(level, state, subQuest) != QuestStageStatus.Complete) return subQuest;
            return quest.subQuests[quest.subQuests.Length - 1];
        }

        /// <summary>Next unreached node of the child, or null if it is complete.</summary>
        public static QuestNodeDefinition CurrentNode(LevelDefinition level, QuestState state, SubQuestDefinition subQuest)
        {
            foreach (var nodeId in subQuest.nodeIds)
                if (!state.HasReached(nodeId)) return level.FindNode(nodeId);
            return null;
        }

        /// <summary>
        /// Whether a quest may be shown at all. One the player has already started always may — they
        /// are in it. One that is merely <see cref="QuestStageStatus.Available"/> waits for its
        /// <c>showWhenNodes</c>: it is how "Enfrentar Gilgamesh" stays out of sight until the three
        /// knowledges are in, while still appearing the moment the player is inside the king's house.
        /// </summary>
        public static bool IsListed(LevelDefinition level, QuestState state, QuestDefinition quest)
        {
            if (quest == null) return false;
            if (quest.showWhenNodes == null || quest.showWhenNodes.Length == 0) return true;
            if (Status(level, state, quest) != QuestStageStatus.Available) return true;
            foreach (var nodeId in quest.showWhenNodes)
                if (!state.HasReached(nodeId)) return false;
            return true;
        }

        public static List<QuestDefinition> ActiveQuests(LevelDefinition level, QuestState state) =>
            level.quests.Where(q => Status(level, state, q) == QuestStageStatus.Active).ToList();

        public static int CompleteChildren(LevelDefinition level, QuestState state, QuestDefinition quest) =>
            quest.subQuests.Count(c => SubQuestStatus(level, state, c) == QuestStageStatus.Complete);

        /// <summary>Quest that owns this node, through one of its children.</summary>
        public static QuestDefinition QuestContaining(LevelDefinition level, string nodeId) =>
            FindChild(level, nodeId, out var quest, out _) ? quest : null;

        /// <summary>The quest and child that own a node (a node with an objective belongs to exactly one child).</summary>
        public static bool FindChild(LevelDefinition level, string nodeId, out QuestDefinition quest, out SubQuestDefinition child)
        {
            quest = null;
            child = null;
            if (level == null || string.IsNullOrEmpty(nodeId)) return false;
            foreach (var q in level.quests)
                foreach (var c in q.subQuests)
                    if (Array.IndexOf(c.nodeIds, nodeId) >= 0) { quest = q; child = c; return true; }
            return false;
        }

        /// <summary>The quest and child with this CHILD id (child ids are unique within a level).</summary>
        public static bool FindChildById(LevelDefinition level, string childId, out QuestDefinition quest, out SubQuestDefinition child)
        {
            quest = null;
            child = null;
            if (level == null || string.IsNullOrEmpty(childId)) return false;
            foreach (var q in level.quests)
                foreach (var c in q.subQuests)
                    if (c.id == childId) { quest = q; child = c; return true; }
            return false;
        }

        /// <summary>The child's next node when it has an objective to show, else null.</summary>
        public static QuestNodeDefinition StepOf(LevelDefinition level, QuestState state, SubQuestDefinition child)
        {
            var step = CurrentNode(level, state, child);
            return step != null && !string.IsNullOrWhiteSpace(step.objectiveText) ? step : null;
        }

        /// <summary>
        /// What the tracker shows. The tracked child while it is open; else the first main quest in progress:
        /// its first active child, its only open path, or "choose a path" when several are open; else any active
        /// child (a side quest). Null when there is nothing to show.
        /// </summary>
        public static TrackerView Tracker(LevelDefinition level, QuestState state)
        {
            if (FindChildById(level, state.TrackedChildId, out var tq, out var tc))
            {
                var status = SubQuestStatus(level, state, tc);
                if (status == QuestStageStatus.Active || status == QuestStageStatus.Available) return ViewOf(level, state, tq, tc);
            }

            foreach (var quest in level.quests.Where(q => !q.sideQuest))
            {
                var qs = Status(level, state, quest);
                if (qs != QuestStageStatus.Active && qs != QuestStageStatus.Available) continue;
                if (!IsListed(level, state, quest)) continue;
                var active = quest.subQuests.FirstOrDefault(c => SubQuestStatus(level, state, c) == QuestStageStatus.Active);
                if (active != null) return ViewOf(level, state, quest, active);
                var open = quest.subQuests.Where(c => SubQuestStatus(level, state, c) == QuestStageStatus.Available).ToList();
                if (open.Count == 1) return ViewOf(level, state, quest, open[0]);
                if (open.Count > 1)
                    return new TrackerView { Quest = quest, Choices = open, Done = CompleteChildren(level, state, quest), Total = quest.subQuests.Length };
            }

            foreach (var quest in level.quests)
            {
                var child = quest.subQuests.FirstOrDefault(c => SubQuestStatus(level, state, c) == QuestStageStatus.Active);
                if (child != null) return ViewOf(level, state, quest, child);
            }
            return null;
        }

        private static TrackerView ViewOf(LevelDefinition level, QuestState state, QuestDefinition quest, SubQuestDefinition child) =>
            new TrackerView
            {
                Quest = quest, Child = child, Step = StepOf(level, state, child),
                Done = CompleteChildren(level, state, quest), Total = quest.subQuests.Length,
            };
    }
}
