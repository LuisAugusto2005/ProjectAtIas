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
        [Tooltip("O que o jogador aprendeu ao alcançar este nó, em uma ou duas frases (PT-BR, voz do diário do Navin). " +
                 "Vazio: o nó não aparece no Diário nem em 'O que já aprendi?'.")]
        [TextArea(1, 4)] public string journalText;
        [Tooltip("Fala fixa (PT-BR) que o Navin diz no balão ao alcançar este nó, sem Gemini. " +
                 "Uma linha em branco separa balões; até ~200 caracteres cada.")]
        [TextArea(2, 8)] public string navigatorLine;

        /// <summary>The bubbles of <see cref="navigatorLine"/>, split on blank lines, trimmed, empty ones dropped.</summary>
        public string[] NavigatorBubbles() => Split(navigatorLine);

        /// <summary>Splits fixed text into bubbles on blank lines; trimmed, empty ones dropped.</summary>
        public static string[] Split(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();
            var parts = System.Text.RegularExpressions.Regex.Split(text.Trim(), @"\r?\n[ \t]*\r?\n");
            return Array.FindAll(Array.ConvertAll(parts, p => p.Trim()), p => p.Length > 0);
        }
    }

    /// <summary>
    /// One item the player can own. Items are visual only: the icon is the whole representation.
    /// <para>
    /// Three kinds live in the same array, told apart by <see cref="missionItem"/> and <see cref="keptItem"/>:
    /// an OBJECTIVE item (the tablet fragments) is kept for good in <see cref="QuestState.items"/> and is what
    /// the level asks for; a MISSION item is carried in the bag, <see cref="QuestState.Carried"/>, and is
    /// taken away when its mission ends; a KEPT item (the weapon, battle consumables) is also kept for good in
    /// <see cref="QuestState.items"/>, but is never an objective. The field is still called <c>keyItems</c>
    /// because renaming it would drop the fragments already serialized in the level assets.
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
        // Same trap as missionItem: false is what the entries saved before this field must mean (objective).
        [Tooltip("Item guardado: fica com o jogador para sempre (arma, itens da batalha), mas não é objetivo, " +
                 "não aparece nos fragmentos nem em \"o que está faltando?\". Ignorado se missionItem estiver marcado.")]
        public bool keptItem;
        [Tooltip("Fala fixa do Navin quando este item se apaga (queimou até o fim ou foi largado). Linha em branco separa balões.")]
        [TextArea(1, 4)] public string expiredLine;
        [Tooltip("Fala fixa quando se apaga pela segunda vez em diante (mais seca que a primeira). Vazio: repete a primeira.")]
        [TextArea(1, 4)] public string expiredLineAgain;

        /// <summary>The bubbles Navin says when this item goes out; <paramref name="times"/> is 1 the first time.</summary>
        public string[] ExpiredBubbles(int times)
        {
            string text = times > 1 && !string.IsNullOrWhiteSpace(expiredLineAgain) ? expiredLineAgain : expiredLine;
            return QuestNodeDefinition.Split(text);
        }

        /// <summary>What the level asks for: neither carried mission material nor a kept extra.</summary>
        public bool IsObjective => !missionItem && !keptItem;
    }

    /// <summary>One line of the closing recap card, shown when its flag conditions hold.</summary>
    [Serializable]
    public sealed class RecapLine
    {
        [Tooltip("Same syntax as dialogue requiresFlags: \"x\", \"x=false\", \"!x\". All must hold; empty = always.")]
        public string[] requiresFlags = Array.Empty<string>();
        [TextArea(1, 3)] public string text;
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
        [Tooltip("Every item of this level: objective items (the tablet fragments), mission items " +
                 "(missionItem) and kept items (keptItem).")]
        public KeyItem[] keyItems = Array.Empty<KeyItem>();
        [Tooltip("Quests agrupam nós em subquests para o tracker; o status é sempre calculado a partir do QuestState, nunca guardado.")]
        public QuestDefinition[] quests = Array.Empty<QuestDefinition>();
        [Tooltip("Titulo do cartão de fechamento, mostrado antes de sair da fase pelo portal. Vazio: sem cartão.")]
        public string recapTitle;
        [Tooltip("Linhas do cartão; só aparecem as cujas flags valem (recapitula as decisões do jogador).")]
        public RecapLine[] recapLines = Array.Empty<RecapLine>();
        public string levelSelectScene = "SampleScene";
        public string[] quickQuestions = { "O que faço agora?", "O que está faltando?", "O que já aprendi?" };
        [Tooltip("What the objective items are called, singular and masculine (PT-BR), e.g. \"objeto\". Empty: \"fragmento\".")]
        public string objectiveItemNoun;
        [Tooltip("Heading of the objective items in the Itens tab (PT-BR). Empty: \"Fragmentos da tábua\".")]
        public string objectiveItemsTitle;

        /// <summary>The recap lines whose conditions hold for this state, in order.</summary>
        public System.Collections.Generic.List<string> RecapFor(QuestState state)
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (var line in recapLines ?? Array.Empty<RecapLine>())
                if (line != null && !string.IsNullOrWhiteSpace(line.text) && ChoiceRequirements.Met(state, null, line.requiresFlags, null))
                    list.Add(line.text.Trim());
            return list;
        }

        public QuestNodeDefinition FindNode(string id) => Array.Find(nodes, n => n.id == id);
        public QuestDefinition FindQuest(string id) => Array.Find(quests, q => q.id == id);
        public KeyItem FindItem(string id) => Array.Find(keyItems, i => i.id == id);
    }
}
