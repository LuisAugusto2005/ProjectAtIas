using System;
using UnityEngine;

namespace Atlas.Dialogue
{
    /// <summary>
    /// One option on a dialogue node. The quest ids below are opaque here on purpose: Atlas.Exploration
    /// does not reference Atlas.Core, so dialogue carries the strings and quest code interprets them
    /// (see QuestNpcTrigger). A decision the player takes is therefore authored next to its words.
    /// </summary>
    [Serializable]
    public sealed class DialogueChoice
    {
        public string text;
        [Tooltip("Node index to visit. Use -1 to end the conversation.")]
        public int nextNode = -1;
        [Tooltip("Flags gravadas ao escolher. \"partilha\" grava true; \"memoria_fiel=false\" grava false.")]
        public string[] setsFlags = Array.Empty<string>();
        [Tooltip("Ids de item concedidos ao escolher.")]
        public string[] grantsItems = Array.Empty<string>();
        [Tooltip("Ids de item retirados ao escolher — entregar a encomenda devolve as mãos.")]
        public string[] removesItems = Array.Empty<string>();
        [Tooltip("A opção só aparece se o jogador tiver estes itens. Todo nó precisa de pelo menos " +
                 "uma saída sem condição, ou o jogador fica sem opção nenhuma.")]
        public string[] requiresItems = Array.Empty<string>();
        [Tooltip("A opção só aparece se estas flags estiverem como pedido — mesma gramática de " +
                 "setsFlags. É assim que uma decisão fica atrás do seu puzzle. Vale a mesma " +
                 "regra: todo nó precisa de uma saída sem condição.")]
        public string[] requiresFlags = Array.Empty<string>();
        [Tooltip("Ids de QuestNodeDefinition alcançados ao escolher, em ordem.")]
        public string[] reachesNodes = Array.Empty<string>();
        [Tooltip("Id de um PuzzleDefinition a abrir depois da conversa. Opaco aqui: quem " +
                 "interpreta é Atlas.Puzzles, pelo mesmo motivo das flags e dos itens.")]
        public string opensPuzzle = "";
    }

    [Serializable]
    public sealed class DialogueNode
    {
        [TextArea(2, 6)] public string text;
        public DialogueChoice[] choices = Array.Empty<DialogueChoice>();
    }

    [CreateAssetMenu(menuName = "Atlas/Dialogue", fileName = "NewDialogue")]
    public sealed class DialogueAsset : ScriptableObject
    {
        public string speakerName = "Guide";
        public DialogueNode[] nodes = Array.Empty<DialogueNode>();

        public bool IsValid(out string error)
        {
            if (nodes == null || nodes.Length == 0)
            {
                error = "Dialogue needs at least one node.";
                return false;
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                var node = nodes[i];
                if (node == null || string.IsNullOrWhiteSpace(node.text))
                {
                    error = $"Node {i} needs text.";
                    return false;
                }
                if (node.choices == null) continue;
                foreach (var choice in node.choices)
                {
                    if (choice == null || string.IsNullOrWhiteSpace(choice.text) ||
                        choice.nextNode < -1 || choice.nextNode >= nodes.Length)
                    {
                        error = $"Node {i} contains an invalid choice or destination.";
                        return false;
                    }
                }
            }
            error = null;
            return true;
        }
    }
}
