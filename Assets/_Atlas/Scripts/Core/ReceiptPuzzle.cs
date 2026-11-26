using System;
using System.Collections.Generic;

namespace Atlas.Core
{
    /// <summary>
    /// Proto-cuneiform counting signs for discrete things (CDLI "Uruk metrological systems", system S),
    /// pressed into clay with a round stylus. Values only for counted objects (rations, workers, jars);
    /// a barley volume used another system with other values.
    /// </summary>
    public enum CountSign
    {
        SmallNotch = 1,
        Circle = 10,
        LargeNotch = 60
    }

    public enum ReceiptCheck
    {
        Correct,
        TooFew,
        TooMany
    }

    /// <summary>
    /// Line A's receipt: each line asks for a count; the player presses signs until the clay says that number.
    /// A wrong total is allowed and only answered (too few / too many); there is no fail state.
    /// </summary>
    public sealed class ReceiptPuzzle
    {
        private readonly int[] counts;
        private readonly List<CountSign> pressed = new List<CountSign>();

        public ReceiptPuzzle(int[] counts)
        {
            if (counts == null || counts.Length == 0) throw new ArgumentException("A receipt needs at least one line.");
            foreach (var c in counts)
                if (c <= 0) throw new ArgumentException("Every receipt count must be positive.");
            this.counts = (int[])counts.Clone();
        }

        public int LineCount => counts.Length;
        /// <summary>The line being written; equals <see cref="LineCount"/> once solved.</summary>
        public int Line { get; private set; }
        public bool IsSolved => Line >= counts.Length;
        public int Target => IsSolved ? 0 : counts[Line];
        public IReadOnlyList<CountSign> Pressed => pressed;

        public int Total
        {
            get
            {
                int sum = 0;
                foreach (var s in pressed) sum += (int)s;
                return sum;
            }
        }

        public void Press(CountSign sign)
        {
            if (!IsSolved) pressed.Add(sign);
        }

        /// <summary>Smooths the last impression away. False when the line is already blank.</summary>
        public bool Erase()
        {
            if (pressed.Count == 0) return false;
            pressed.RemoveAt(pressed.Count - 1);
            return true;
        }

        public void Clear() => pressed.Clear();

        /// <summary>Compares the clay with the asked count; a match moves to the next line with fresh clay.</summary>
        public ReceiptCheck Check()
        {
            if (IsSolved) return ReceiptCheck.Correct;
            int total = Total;
            if (total < Target) return ReceiptCheck.TooFew;
            if (total > Target) return ReceiptCheck.TooMany;
            pressed.Clear();
            Line++;
            return ReceiptCheck.Correct;
        }
    }
}
