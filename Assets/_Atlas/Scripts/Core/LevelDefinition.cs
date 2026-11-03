using System;
using UnityEngine;

namespace Atlas.Core
{
    [Serializable]
    public sealed class QuestNodeDefinition
    {
        public string id;
        [Tooltip("PT-BR title shown to the player.")]
        public string title;
        public string lineId = "main";
        [Tooltip("Node ids that must be reached before this node becomes an objective.")]
        public string[] requiredNodes = Array.Empty<string>();
        public string[] setsFlags = Array.Empty<string>();
        public string[] grantsItems = Array.Empty<string>();
        [Tooltip("Entering this point of interest reaches the node, once its required nodes are reached.")]
        public string triggerPoiId;
        [Tooltip("Text the Navigator receives once this node is reached.")]
        [TextArea(2, 8)] public string unlockedContext;
        [TextArea(1, 4)] public string hintVague;
        [TextArea(1, 4)] public string hintDirect;
        [Tooltip("PT-BR sentence telling the player how to reach this node.")]
        [TextArea(1, 4)] public string objectiveText;
    }

    [Serializable]
    public sealed class KeyItem
    {
        public string id;
        public string displayName;
    }

    [CreateAssetMenu(menuName = "Atlas/Level Definition", fileName = "LevelDefinition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public string levelId;
        public string displayName;
        public string navigatorName = "Navegador";
        [TextArea(4, 12)] public string navigatorPersonaPrompt;
        [Tooltip("Non-spoiler setting, premise, objective and map zones.")]
        [TextArea(4, 16)] public string baseContext;
        [Tooltip("Reached when the level starts. Nodes are listed in tree order.")]
        public QuestNodeDefinition[] nodes = Array.Empty<QuestNodeDefinition>();
        [Tooltip("Items the level objective needs (for example the tablet fragments).")]
        public KeyItem[] keyItems = Array.Empty<KeyItem>();
        public string levelSelectScene = "SampleScene";
        public string[] quickQuestions = { "O que faço agora?", "O que está faltando?", "O que já aprendi?" };

        public QuestNodeDefinition FindNode(string id) => Array.Find(nodes, n => n.id == id);
    }
}
