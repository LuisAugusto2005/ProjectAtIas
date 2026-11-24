using System;
using UnityEngine;

namespace Atlas.Core.Puzzles
{
    /// <summary>
    /// Whether a puzzle owns the screen and the input, the same contract as
    /// <see cref="Atlas.Core.BattleStatus"/>: systems that know nothing about puzzle code read it
    /// so they stand aside. The pause menu is the one that matters — while a puzzle is open, Esc
    /// closes the puzzle instead of pausing, or the player ends up with two modal surfaces.
    /// </summary>
    public static class PuzzleStatus
    {
        public static bool InPuzzle { get; private set; }
        public static event Action<bool> Changed;

        public static void Set(bool inPuzzle)
        {
            if (InPuzzle == inPuzzle) return;
            InPuzzle = inPuzzle;
            Changed?.Invoke(inPuzzle);
        }

        // Enter Play Mode without a domain reload keeps statics: start every session out of a puzzle.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            InPuzzle = false;
            Changed = null;
        }
    }
}
