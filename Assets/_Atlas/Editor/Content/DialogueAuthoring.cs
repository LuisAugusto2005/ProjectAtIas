using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Atlas.Dialogue;

namespace Atlas.EditorTools.Content
{
    /// <summary>
    /// Authoring helpers for state-aware dialogue, shared by every level's content. A <see cref="Talk"/> is
    /// one DialogueAsset: node 0 is the neutral menu the game falls back to, the openers pick a greeting node
    /// from the player's state (first match wins), and every greeting reuses the same menu, so a state changes
    /// the line, not the options. Node targets are string keys, resolved to indexes when the asset is built.
    /// </summary>
    internal static class DialogueAuthoring
    {
        /// <summary>
        /// What an option is for. It decides where the option sits in the list: progress on top,
        /// information in the middle, the way out at the bottom. The kind is recorded here, at
        /// authoring time, because at runtime there is no honest way to tell an exit apart: an
        /// option that ends the talk is not always a goodbye ("Eu levo.", which takes the jar and
        /// closes the conversation, ends it too).
        /// </summary>
        internal enum ChKind
        {
            Progress = 0,
            Info = 1,
            Exit = 2
        }

        internal class Ch
        {
            public DialogueChoice Choice;
            public string Key;
            public ChKind Kind;
        }

        internal class Talk
        {
            private readonly string[] missionItems;
            private readonly List<string> keys = new List<string>();
            private readonly List<string> texts = new List<string>();
            private readonly List<string> agains = new List<string>();
            private readonly List<Ch[]> choices = new List<Ch[]>();
            private readonly List<Ch> openers = new List<Ch>();

            /// <param name="missionItems">Every item the level's player carries for a mission (KeyItem.missionItem).</param>
            public Talk(string[] missionItems)
            {
                this.missionItems = missionItems ?? new string[0];
            }

            /// <summary>
            /// Adds a node. The first one added is node 0, the menu. The options are grouped before
            /// they are stored — progress, then information, then the way out — so every list the
            /// player reads has the same shape. The sort is stable, which is what keeps a decision
            /// node in the order it was written ("a verdade" before "o que o rei mandou").
            /// </summary>
            public Talk Node(string key, string text, params Ch[] options)
            {
                keys.Add(key);
                texts.Add(text);
                agains.Add(null);
                choices.Add(Grouped(options));
                return this;
            }

            /// <summary>Progress on top, information in the middle, the way out at the bottom.</summary>
            private static Ch[] Grouped(Ch[] options) =>
                options == null ? new Ch[0] : options.OrderBy(c => (int)c.Kind).ToArray();

            /// <summary>Text shown instead when the player enters the last added node a second time.</summary>
            public Talk Again(string text)
            {
                agains[agains.Count - 1] = text;
                return this;
            }

            /// <summary>An opener: when the state matches, the conversation starts at <paramref name="key"/>.</summary>
            public Talk Open(string key, string[] nodes = null, string[] flags = null, string[] items = null,
                string[] sets = null, string[] reaches = null, string[] removes = null, string[] grants = null,
                string opens = null)
            {
                var ch = C("", key, nodes: nodes, flags: flags, items: items, sets: sets, reaches: reaches,
                    removes: removes, grants: grants, opens: opens);
                openers.Add(ch);
                return this;
            }

            /// <summary>
            /// An opener that plays once: it reaches the marker node and is hidden afterwards. Put echoes above the
            /// progress openers so a later state never shadows them for good.
            /// </summary>
            public Talk Echo(string key, string marker, string[] nodes, string[] flags)
            {
                var gate = (nodes ?? new string[0]).Concat(new[] { "!" + marker }).ToArray();
                return Open(key, nodes: gate, flags: flags, reaches: new[] { marker });
            }

            /// <summary>One opener per mission item the NPC did not ask for: "what is that in your hands?".</summary>
            public Talk OpenCarrying(string key, string[] nodes, params string[] wanted)
            {
                foreach (var item in missionItems.Where(i => !wanted.Contains(i)))
                    Open(key, nodes: nodes, items: new[] { item });
                return this;
            }

            private int Index(string key)
            {
                if (key == null) return -1;
                int i = keys.IndexOf(key);
                if (i < 0) throw new InvalidOperationException($"Dialogue key '{key}' does not exist.");
                return i;
            }

            public DialogueNode[] Nodes()
            {
                var result = new DialogueNode[keys.Count];
                for (int i = 0; i < result.Length; i++)
                {
                    foreach (var ch in choices[i]) ch.Choice.nextNode = Index(ch.Key);
                    result[i] = new DialogueNode { text = texts[i], choices = choices[i].Select(c => c.Choice).ToArray() };
                    if (agains[i] != null) SetField(result[i], "againText", agains[i]);
                }
                return result;
            }

            public DialogueChoice[] Openers()
            {
                foreach (var ch in openers) ch.Choice.nextNode = Index(ch.Key);
                return openers.Select(c => c.Choice).ToArray();
            }
        }

        /// <summary>
        /// One option (or opener). <paramref name="target"/> is a node key, null ends the talk.
        /// nodes/flags/items are the visibility conditions ("!x" = not), sets/grants/removes/reaches the effects.
        /// <paramref name="opens"/> addresses the option to a puzzle (<c>line_b</c>, the canal): the node it
        /// reaches is not written here, because the puzzle reaches it itself once solved.
        /// </summary>
        internal static Ch C(string text, string target, string[] nodes = null, string[] flags = null,
            string[] items = null, string[] sets = null, string[] reaches = null, string[] removes = null,
            string[] grants = null, bool dim = false, string opens = null, ChKind kind = ChKind.Progress)
        {
            var choice = new DialogueChoice
            {
                text = text,
                nextNode = -1,
                setsFlags = sets ?? new string[0],
                grantsItems = grants ?? new string[0],
                removesItems = removes ?? new string[0],
                requiresItems = items ?? new string[0],
                reachesNodes = reaches ?? new string[0],
                requiresNodes = nodes ?? new string[0],
                requiresFlags = flags ?? new string[0]
            };
            if (dim) SetField(choice, "dimWhenRead", true);
            if (opens != null) choice.opensPuzzle = opens;
            return new Ch { Choice = choice, Key = target, Kind = kind };
        }

        /// <summary>A pure-information option: dimmed once read, optionally reaches a lore node.</summary>
        internal static Ch Info(string text, string target, string lore = null, string[] nodes = null) =>
            C(text, target, nodes: nodes, reaches: lore == null ? null : new[] { lore }, dim: true,
                kind: ChKind.Info);

        /// <summary>The way out. Always the last option, wherever it was written.</summary>
        internal static Ch Bye(string text = "Até logo.") => C(text, null, kind: ChKind.Exit);

        internal static string[] A(params string[] values) => values;

        /// <summary>
        /// Writes a public instance field by name. A missing field is an error, so a rename in runtime code
        /// can never silently drop content.
        /// </summary>
        internal static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (field == null)
                throw new MissingFieldException(target.GetType().Name, name);
            field.SetValue(target, value);
        }
    }
}
