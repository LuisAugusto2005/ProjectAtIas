using System;
using UnityEngine;

namespace Atlas.Core
{
    /// <summary>
    /// Whether a boss fight owns the screen and the input. Systems that do not know the battle code read it:
    /// the pause menu does not open, the quest tracker hides and points of interest stay quiet.
    /// </summary>
    public static class BattleStatus
    {
        public static bool InBattle { get; private set; }
        public static event Action<bool> Changed;

        public static void Set(bool inBattle)
        {
            if (InBattle == inBattle) return;
            InBattle = inBattle;
            Changed?.Invoke(inBattle);
        }

        // Enter Play Mode without a domain reload keeps statics: start every session out of battle.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            InBattle = false;
            Changed = null;
        }
    }
}
