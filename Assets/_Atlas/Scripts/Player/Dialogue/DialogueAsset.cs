using System;
using UnityEngine;

namespace Atlas.Dialogue
{
    [Serializable]
    public sealed class DialogueChoice
    {
        public string text;
        [Tooltip("Node index to visit. Use -1 to end the conversation.")]
        public int nextNode = -1;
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
