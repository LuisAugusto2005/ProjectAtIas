using System;
using UnityEngine;
using UnityEngine.Serialization;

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
        [Tooltip("Itens retirados ao alcançar este nó — é assim que o material de missão volta no fim dela.")]
        public string[] removesItems = Array.Empty<string>();
        [Tooltip("Entering this point of interest reaches the node, once its required nodes are reached.")]
        public string triggerPoiId;
        [Tooltip("Text the Navigator receives once this node is reached.")]
        [TextArea(2, 8)] public string unlockedContext;
        [TextArea(1, 4)] public string hintVague;
        [TextArea(1, 4)] public string hintDirect;
        [Tooltip("PT-BR sentence telling the player how to reach this node.")]
        [TextArea(1, 4)] public string objectiveText;
    }

    /// <summary>
    /// One item the player can own. Items are visual only: the icon is the whole representation.
    /// <para>
    /// Two kinds live in the same array, told apart by <see cref="missionItem"/>:
    /// an OBJECTIVE item (the tablet fragments) is kept for good in <see cref="QuestState.items"/>;
    /// a MISSION item is held one at a time in <see cref="QuestState.CarriedItem"/> and is taken
    /// away when its mission ends. The field is still called <c>keyItems</c> because renaming it
    /// would drop the fragments already serialized in the level assets.
    /// </para>
    /// </summary>
    [Serializable]
    public sealed class KeyItem
    {
        public string id;
        public string displayName;
        [Tooltip("PT-BR, uma ou duas frases. Aparece sob o ícone.")]
        [TextArea(1, 3)] public string description;
        [Tooltip("Ícone mostrado na HUD e no menu de pausa.")]
        public Sprite icon;
        // Keep the "mission" meaning on the TRUE side: entries serialized before this field existed
        // deserialize as false, so the fragments stay objective items with no edit to the assets.
        [FormerlySerializedAs("narrativeOnly")]
        [Tooltip("Material de missão: carregado um por vez e devolvido quando a missão acaba. " +
                 "Não conta como objetivo nem entra em \"o que está faltando?\".")]
        public bool missionItem;
    }

    [CreateAssetMenu(menuName = "Atlas/Level Definition", fileName = "LevelDefinition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        public string levelId;
        public string displayName;
        [Tooltip("Non-spoiler setting, premise, objective and map zones.")]
        [TextArea(4, 16)] public string baseContext;
        [Tooltip("Reached when the level starts. Nodes are listed in tree order.")]
        public QuestNodeDefinition[] nodes = Array.Empty<QuestNodeDefinition>();
        [Tooltip("Every item of this level. Objective items (the tablet fragments) plus narrative " +
                 "items, which are marked narrativeOnly.")]
        public KeyItem[] keyItems = Array.Empty<KeyItem>();
        [Tooltip("Quests agrupam nós em subquests para o tracker; o status é sempre calculado a partir do QuestState, nunca guardado.")]
        public QuestDefinition[] quests = Array.Empty<QuestDefinition>();
        public string levelSelectScene = "SampleScene";
        public string[] quickQuestions = { "O que faço agora?", "O que está faltando?", "O que já aprendi?" };

        public QuestNodeDefinition FindNode(string id) => Array.Find(nodes, n => n.id == id);
        public QuestDefinition FindQuest(string id) => Array.Find(quests, q => q.id == id);
        public KeyItem FindItem(string id) => Array.Find(keyItems, i => i.id == id);
    }
}
