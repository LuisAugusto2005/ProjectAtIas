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
    }
}
