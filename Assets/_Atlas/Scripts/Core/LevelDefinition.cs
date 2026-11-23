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
    /// What an item is for. <see cref="Objective"/> is deliberately 0: it is what the old
    /// <c>missionItem = false</c> meant, so entries serialized before this field existed still
    /// deserialize as the thing they were. Re-run <b>Atlas > Mesopotamia > Setup Items</b> after
    /// changing this, since that menu rewrites every entry.
    /// </summary>
    public enum ItemKind
    {
        /// <summary>A memory of a line completed. Kept for good; the duel spends it as "Lembrar".</summary>
        Objective = 0,
        /// <summary>Mission material: one at a time, in the hand, taken back when the mission ends.</summary>
        Mission = 1,
        /// <summary>Earned on the way, kept, spent in the duel (heal, shield, boost).</summary>
        Consumable = 2
    }

    /// <summary>
    /// One item the player can own. Items are visual only: the icon is the whole representation.
    /// <para>
    /// Three kinds live in the same array, told apart by <see cref="kind"/>. An OBJECTIVE item and a
    /// CONSUMABLE are kept in <see cref="QuestState.items"/>; a MISSION item is held one at a time in
    /// <see cref="QuestState.CarriedItem"/>. The field is still called <c>keyItems</c> because
    /// renaming it would drop what the level assets already have.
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
        [Tooltip("Objetivo: memória de uma linha, guardada para sempre. Missão: material carregado " +
                 "um por vez, devolvido no fim. Consumível: guardado e gasto no duelo.")]
        public ItemKind kind = ItemKind.Objective;

        public bool IsMission => kind == ItemKind.Mission;
        /// <summary>Kept for good — an objective or a consumable. The opposite of mission material.</summary>
        public bool IsKept => kind != ItemKind.Mission;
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
