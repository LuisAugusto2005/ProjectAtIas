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
        // Keep "main" on the false side: quests saved before this field existed load as main quests.
        [Tooltip("Missao secundaria: so aparece no log depois de comecar. Desmarcado = principal.")]
        public bool sideQuest;
        [Tooltip("Nos que precisam estar alcancados para esta missao ser LISTADA enquanto ela so esta " +
                 "disponivel. Uma missao ja em andamento aparece de qualquer forma. Vazio = sem restricao.")]
        public string[] showWhenNodes = Array.Empty<string>();
        public SubQuestDefinition[] subQuests = Array.Empty<SubQuestDefinition>();
    }

    public enum QuestStageStatus
    {
        Locked,
        Available,
        Active,
        Complete
    }
}
