namespace Atlas.Core
{
    /// <summary>
    /// Whether a dialogue option may be shown, from the opaque strings the dialogue carries.
    /// <para>
    /// Items: every id held (carried or kept); <c>"!id"</c> = not held. Flags, in <see cref="FlagToken"/> syntax: <c>"x"</c> needs x true,
    /// <c>"x=false"</c> needs x recorded false (a decision taken against; absent is not false), <c>"!x"</c> needs
    /// x not true (absent or false). Nodes: <c>"id"</c> needs the node reached, <c>"!id"</c> needs it not reached.
    /// A malformed token hides the option: a typo must not open a path the author meant to close.
    /// </para>
    /// </summary>
    public static class ChoiceRequirements
    {
        public static bool Met(QuestState state, string[] items, string[] flags, string[] nodes)
        {
            if (state == null) return true; // outside a level nothing is hidden
            if (items != null)
                foreach (var id in items)
                    if (!ItemMet(state, id)) return false;
            if (flags != null)
                foreach (var token in flags)
                    if (!FlagMet(state, token)) return false;
            if (nodes != null)
                foreach (var token in nodes)
                    if (!NodeMet(state, token)) return false;
            return true;
        }

        /// <summary><c>"item.x"</c> needs x owned; <c>"!item.x"</c> needs it NOT owned (a repeatable grant uses it).</summary>
        public static bool ItemMet(QuestState state, string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            string t = token.Trim();
            if (t[0] != '!') return state.Has(t);
            string id = t.Substring(1).Trim();
            return id.Length > 0 && !state.Has(id);
        }

        public static bool FlagMet(QuestState state, string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            string t = token.Trim();
            if (t[0] == '!')
            {
                string name = t.Substring(1).Trim();
                return name.Length > 0 && !(state.flags.TryGetValue(name, out var v) && v);
            }
            if (!FlagToken.TryParse(t, out var flag, out var wanted)) return false;
            return state.flags.TryGetValue(flag, out var value) && value == wanted;
        }

        public static bool NodeMet(QuestState state, string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            string t = token.Trim();
            if (t[0] != '!') return state.HasReached(t);
            string id = t.Substring(1).Trim();
            return id.Length > 0 && !state.HasReached(id);
        }
    }
}
