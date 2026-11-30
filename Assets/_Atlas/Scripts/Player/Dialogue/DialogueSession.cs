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

        /// <summary>Was this node (choice = -1) or choice already seen? Installed by quest code; default: never.</summary>
        public static Func<DialogueAsset, int, int, bool> WasSeen = (_, __, ___) => false;
        /// <summary>Records that a node (choice = -1) or choice was seen. Installed by quest code.</summary>
        public static Action<DialogueAsset, int, int> Remember = (_, __, ___) => { };

        public DialogueAsset Asset { get; private set; }

        /// <summary>The opener that picked the entry node, or null (node 0). The caller applies its effects once.</summary>
        public DialogueChoice EntryOpener { get; private set; }

        /// <summary>What the node says now: its againText when the player has been here before.</summary>
        public string CurrentText { get; private set; }
        public int NodeIndex { get; private set; } = -1;
        public bool IsOpen => Asset != null && NodeIndex >= 0;
        public DialogueNode CurrentNode => IsOpen ? Asset.nodes[NodeIndex] : null;

        public bool Begin(DialogueAsset asset)
        {
            if (IsOpen || asset == null || !asset.IsValid(out _)) return false;
            Asset = asset;
            EntryOpener = null;
            int entry = 0;
            foreach (var opener in asset.openers ?? Array.Empty<DialogueChoice>())
                if (opener != null && (Available == null || Available(opener)))
                {
                    EntryOpener = opener;
                    entry = opener.nextNode;
                    break;
                }
            Enter(entry);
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
            Remember(Asset, NodeIndex, Array.IndexOf(CurrentNode.choices, LastChoice));
            int destination = LastChoice.nextNode;
            if (destination == -1) Close();
            else Enter(destination);
            return true;
        }

        private void Enter(int node)
        {
            NodeIndex = node;
            var n = Asset.nodes[node];
            bool again = !string.IsNullOrWhiteSpace(n.againText) && WasSeen(Asset, node, -1);
            CurrentText = again ? n.againText : n.text;
            Remember(Asset, node, -1);
        }

        /// <summary>
        /// Read means its answer was heard: the destination node was seen (so the same option repeated on another
        /// greeting node dims too), or, for an option that ends the talk, this very option was picked.
        /// </summary>
        public bool IsRead(DialogueChoice choice)
        {
            if (choice == null || !choice.dimWhenRead || !IsOpen) return false;
            if (choice.nextNode >= 0 && WasSeen(Asset, choice.nextNode, -1)) return true;
            return WasSeen(Asset, NodeIndex, Array.IndexOf(CurrentNode.choices, choice));
        }

        /// <summary>
        /// Reads, without opening anything and without remembering anything, the line this dialogue would
        /// say right now — but only when there is nothing in it to decide: every option the player would
        /// see is a goodbye (<see cref="DialogueChoice.IsWayOut"/>), or there is none at all.
        /// <para>
        /// That is the one case a box cannot serve: the player reads a line and no option moves anything,
        /// so the only way forward is Esc. <c>NpcAside</c> asks this and speaks the line as a bubble
        /// instead. It must stay side effect free: calling <see cref="Remember"/> here would mark the
        /// node heard before the player heard it, and the second telling would open with
        /// <c>againText</c>.
        /// </para>
        /// </summary>
        public static bool TryReadOneWayLine(DialogueAsset asset, out OneWayLine line)
        {
            line = default;
            if (asset == null || !asset.IsValid(out _)) return false;

            DialogueChoice opener = null;
            if (asset.openers != null)
                foreach (var candidate in asset.openers)
                    if (candidate != null && Available(candidate)) { opener = candidate; break; }

            int index = opener != null ? opener.nextNode : 0;
            if (index < 0 || index >= asset.nodes.Length) return false;
            var node = asset.nodes[index];

            if (node.choices != null)
                foreach (var choice in node.choices)
                    if (choice != null && Available(choice) && !choice.IsWayOut) return false;

            bool again = !string.IsNullOrWhiteSpace(node.againText) && WasSeen(asset, index, -1);
            line = new OneWayLine(index, again ? node.againText : node.text, opener);
            return true;
        }

        /// <summary>A dialogue with nothing to decide: which node it is, what it says, how it got there.</summary>
        public readonly struct OneWayLine
        {
            public readonly int Node;
            public readonly string Text;
            /// <summary>The opener that chose the node, whose effects still have to be applied.</summary>
            public readonly DialogueChoice Opener;

            public OneWayLine(int node, string text, DialogueChoice opener)
            {
                Node = node;
                Text = text;
                Opener = opener;
            }
        }

        public void Close()
        {
            Asset = null;
            NodeIndex = -1;
        }
    }
}
