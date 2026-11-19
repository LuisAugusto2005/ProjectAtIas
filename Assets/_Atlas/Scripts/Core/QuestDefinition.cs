using System;
using UnityEngine;

namespace Atlas.Core
{
    [Serializable]
    public sealed class SubQuestDefinition
    {
        public string id;
        [Tooltip("Titulo foda")]
        public string title;
        [Tooltip("Ids de QuestNodeDefinition que formam as etapas desta subquest, em ordem.")]
        public string[] nodeIds = Array.Empty<string>();
    }

    [Serializable]
    public sealed class QuestDefinition
    {
        public string id;
        [Tooltip("Titulo foda")]
        public string title;
        public SubQuestDefinition[] subQuests = Array.Empty<SubQuestDefinition>();
    }

    public enum QuestStageStatus
    {
        Locked,
        Active,
        Complete
    }
}
