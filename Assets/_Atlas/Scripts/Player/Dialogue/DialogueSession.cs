using System;
using System.Collections.Generic;

namespace Atlas.Dialogue
{
    // Conversation progress belongs to the session, never to the shared asset.
    public sealed class DialogueSession
    {
        /// <summary>
        /// Decide se uma opção aparece. Atlas.Exploration não enxerga Atlas.Core, então quem sabe
        /// o que o jogador carrega instala este filtro de fora (ver <c>QuestChoiceGate</c>).
        /// O padrão mostra tudo, que é como o jogo se comporta sem a camada de quest.
        /// </summary>
        public static Func<DialogueChoice, bool> Available = _ => true;

        public DialogueAsset Asset { get; private set; }
        public int NodeIndex { get; private set; } = -1;
        public bool IsOpen => Asset != null && NodeIndex >= 0;
        public DialogueNode CurrentNode => IsOpen ? Asset.nodes[NodeIndex] : null;

        public bool Begin(DialogueAsset asset)
        {
            if (IsOpen || asset == null || !asset.IsValid(out _)) return false;
            Asset = asset;
            NodeIndex = 0;
            LastChoice = null; // a fresh conversation must not report the previous one's choice
            return true;
        }

        /// <summary>
        /// The option the player picked last, belonging to the node they were on. Survives Close(),
        /// so a choice that ends the conversation can still be reported.
        /// </summary>
        public DialogueChoice LastChoice { get; private set; }

        /// <summary>
        /// As opções que o jogador realmente vê neste nó. É por este índice que a UI desenha e que
        /// <see cref="Choose"/> escolhe, então uma opção escondida nunca pode ser selecionada.
        /// </summary>
        public DialogueChoice[] VisibleChoices()
        {
            var choices = CurrentNode?.choices;
            if (choices == null) return Array.Empty<DialogueChoice>();
            var visible = new List<DialogueChoice>(choices.Length);
            foreach (var choice in choices)
                if (choice != null && (Available == null || Available(choice))) visible.Add(choice);
            return visible.ToArray();
        }

        public bool Choose(int index)
        {
            var choices = VisibleChoices();
            if (index < 0 || index >= choices.Length) return false;
            LastChoice = choices[index];
            int destination = LastChoice.nextNode;
            if (destination == -1) Close();
            else NodeIndex = destination;
            return true;
        }

        public void Close()
        {
            Asset = null;
            NodeIndex = -1;
        }
    }
}
