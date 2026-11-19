using System;
using System.Collections.Generic;
using System.Linq;

namespace Atlas.Core
{
    /// <summary>Calcula o status de quests/subquests a partir do QuestState.</summary>
    public static class QuestProgress
    {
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
            if (anyReached || state.CanReach(firstNode)) return QuestStageStatus.Active;
            return QuestStageStatus.Locked;
        }

        public static QuestStageStatus Status(LevelDefinition level, QuestState state, QuestDefinition quest)
        {
            if (quest.subQuests.Length == 0) return QuestStageStatus.Complete;
            bool allComplete = true;
            bool anyStarted = false;
            foreach (var subQuest in quest.subQuests)
            {
                var status = SubQuestStatus(level, state, subQuest);
                if (status != QuestStageStatus.Complete) allComplete = false;
                if (status != QuestStageStatus.Locked) anyStarted = true;
            }
            if (allComplete) return QuestStageStatus.Complete;
            return anyStarted ? QuestStageStatus.Active : QuestStageStatus.Locked;
        }

        /// <summary>Subquest atual, ou a última se tudo já estiver completo.</summary>
        public static SubQuestDefinition CurrentSubQuest(LevelDefinition level, QuestState state, QuestDefinition quest)
        {
            if (quest.subQuests.Length == 0) return null;
            foreach (var subQuest in quest.subQuests)
                if (SubQuestStatus(level, state, subQuest) != QuestStageStatus.Complete) return subQuest;
            return quest.subQuests[quest.subQuests.Length - 1];
        }

        /// <summary>Próximo nó não alcançado da subquest, ou null se já estiver completa.</summary>
        public static QuestNodeDefinition CurrentNode(LevelDefinition level, QuestState state, SubQuestDefinition subQuest)
        {
            foreach (var nodeId in subQuest.nodeIds)
            {
                if (!state.HasReached(nodeId)) return level.FindNode(nodeId);
            }
            return null;
        }

        public static List<QuestDefinition> ActiveQuests(LevelDefinition level, QuestState state) =>
            level.quests.Where(q => Status(level, state, q) == QuestStageStatus.Active).ToList();

        /// <summary>
        /// Quest the tracker should show: the tracked one while it is still active, otherwise the
        /// first active quest, otherwise null. Single source of truth for the HUD and the pause tab.
        /// </summary>
        public static QuestDefinition Tracked(LevelDefinition level, QuestState state)
        {
            var tracked = level.FindQuest(state.TrackedQuestId);
            if (tracked != null && Status(level, state, tracked) == QuestStageStatus.Active) return tracked;
            return level.quests.FirstOrDefault(q => Status(level, state, q) == QuestStageStatus.Active);
        }

        /// <summary>Quest that owns this node, through one of its subquests.</summary>
        public static QuestDefinition QuestContaining(LevelDefinition level, string nodeId) =>
            string.IsNullOrEmpty(nodeId)
                ? null
                : level.quests.FirstOrDefault(q => q.subQuests.Any(s => Array.IndexOf(s.nodeIds, nodeId) >= 0));
    }
}
