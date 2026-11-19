using System;

namespace Atlas.Core
{
    /// <summary>
    /// One flag written by a node or a dialogue choice, as authored text.
    /// <para>
    /// <c>"partilha"</c> sets the flag true; <c>"memoria_fiel=false"</c> sets it false. A decision the
    /// player took against is still a decision, so it has to be recorded as present-and-false rather
    /// than left absent: the battle and the Navigator both read it.
    /// </para>
    /// </summary>
    public static class FlagToken
    {
        public static bool TryParse(string token, out string name, out bool value)
        {
            name = null;
            value = false;
            if (string.IsNullOrWhiteSpace(token)) return false;

            int equals = token.IndexOf('=');
            if (equals < 0)
            {
                name = token.Trim();
                value = true;
                return name.Length > 0;
            }

            name = token.Substring(0, equals).Trim();
            string raw = token.Substring(equals + 1).Trim();
            if (name.Length == 0) return false;
            if (string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase)) value = true;
            else if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase)) value = false;
            else
            {
                name = null;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// What a dialogue choice (later: a puzzle or a battle outcome) does to the quest state.
    /// Plain strings, because <c>Atlas.Exploration</c> does not reference <c>Atlas.Core</c> and must
    /// stay able to carry these without knowing what they mean.
    /// </summary>
    public readonly struct QuestEffects
    {
        public readonly string[] setsFlags;
        public readonly string[] grantsItems;
        public readonly string[] removesItems;
        public readonly string[] reachesNodes;

        public QuestEffects(string[] setsFlags, string[] grantsItems, string[] reachesNodes,
            string[] removesItems = null)
        {
            this.setsFlags = setsFlags;
            this.grantsItems = grantsItems;
            this.removesItems = removesItems;
            this.reachesNodes = reachesNodes;
        }

        public bool IsEmpty =>
            (setsFlags == null || setsFlags.Length == 0) &&
            (grantsItems == null || grantsItems.Length == 0) &&
            (removesItems == null || removesItems.Length == 0) &&
            (reachesNodes == null || reachesNodes.Length == 0);
    }
}
