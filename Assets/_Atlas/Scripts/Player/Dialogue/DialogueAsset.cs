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
        [Tooltip("A opção só aparece se estas flags valerem. \"x\": x verdadeira; \"x=false\": x gravada falsa " +
                 "(ausente não conta); \"!x\": x não verdadeira (ausente ou falsa).")]
        public string[] requiresFlags = Array.Empty<string>();
        [Tooltip("A opção só aparece conforme estes nós. \"id\": nó alcançado; \"!id\": nó ainda não alcançado.")]
        public string[] requiresNodes = Array.Empty<string>();

        /// <summary>
        /// A goodbye: it ends the talk and does nothing else. An option that ends the talk but takes an
        /// item or sets a flag ("Eu levo.", which pockets the water jar) is progress, not a way out, which
        /// is why the exit cannot be read off <see cref="nextNode"/> alone. The view reads this to put the
        /// way out in its own band at the bottom, and NpcAside reads it to know a node that only says
        /// goodbye: that one is spoken as a bubble instead of opening a box.
        /// </summary>
        public bool IsWayOut =>
            nextNode == -1 && string.IsNullOrEmpty(opensPuzzle) &&
            (setsFlags == null || setsFlags.Length == 0) &&
            (grantsItems == null || grantsItems.Length == 0) &&
            (removesItems == null || removesItems.Length == 0) &&
            (reachesNodes == null || reachesNodes.Length == 0);

        /// <summary>Only there to be asked: the middle band of the list.</summary>
        public bool IsInformation => dimWhenRead && !IsWayOut;

        /// <summary>True when the option carries no condition at all: the kind every node needs one of.</summary>
        public bool IsUnconditional =>
            (requiresItems == null || requiresItems.Length == 0) &&
            (requiresFlags == null || requiresFlags.Length == 0) &&
            (requiresNodes == null || requiresNodes.Length == 0);
        [Tooltip("Ids de QuestNodeDefinition alcançados ao escolher, em ordem.")]
        public string[] reachesNodes = Array.Empty<string>();
        [Tooltip("Opção só de informação: depois de escolhida uma vez, aparece esmaecida (ainda dá para repetir).")]
        public bool dimWhenRead;
        [Tooltip("Id do puzzle a quem esta escolha se dirige, ex. line_b. Outra string opaca: " +
                 "A MinigameStation é quem lhe dá sentido, como o QuestNpcTrigger faz com reachesNodes.")]
        public string opensPuzzle = "";
    }

    [Serializable]
    public sealed class DialogueNode
    {
        [TextArea(2, 6)] public string text;
        [Tooltip("Dito no lugar de 'text' quando o jogador volta a este nó. Vazio: repete 'text'.")]
        [TextArea(2, 6)] public string againText;
        public DialogueChoice[] choices = Array.Empty<DialogueChoice>();
    }

    [CreateAssetMenu(menuName = "Atlas/Dialogue", fileName = "NewDialogue")]
    public sealed class DialogueAsset : ScriptableObject
    {
        public string speakerName = "Guide";
        public DialogueNode[] nodes = Array.Empty<DialogueNode>();
        [Tooltip("Aberturas em ordem: a primeira cujas condições valem escolhe o nó de entrada (nextNode) e aplica " +
                 "seus efeitos. O texto é ignorado. Nenhuma vale: nó 0.")]
        public DialogueChoice[] openers = Array.Empty<DialogueChoice>();
        [Tooltip("Despedida: o que esta pessoa diz no balão quando a conversa acaba, sem caixa e sem input. " +
                 "Uma por pessoa. Vazio: ela fica calada ao fim da conversa.")]
        [TextArea(2, 3)] public string farewell = "";

        /// <summary>
        /// Said over the speaker's head by <c>NpcAside</c> when a conversation ends, in place of the box
        /// simply vanishing. It is deliberately not part of <see cref="IsValid"/>: somebody with nothing
        /// to say at the door is valid, only silent.
        /// </summary>
        public bool HasFarewell => !string.IsNullOrWhiteSpace(farewell);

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
            if (openers != null)
                for (int i = 0; i < openers.Length; i++)
                    if (openers[i] == null || openers[i].nextNode < 0 || openers[i].nextNode >= nodes.Length)
                    {
                        error = $"Opener {i} needs a valid entry node.";
                        return false;
                    }
            error = null;
            return true;
        }
    }
}
