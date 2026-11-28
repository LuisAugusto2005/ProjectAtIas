using System;

namespace Atlas.Core
{
    public enum SequenceResult { Correct, Wrong, Solved, Ignored }

    /// <summary>
    /// Put a short list of steps in the right order: forging a blade, the purification at the water basin,
    /// hanging the offerings on the branch. The steps come from the station, so the rules know nothing about
    /// the content.
    /// <para>
    /// The player sees the steps shuffled (<see cref="DisplayOrder"/>) and picks them one by one. The right next
    /// step advances <see cref="Progress"/>; a wrong one sends it back to zero and counts a mistake. Losing the
    /// attempt costs only the progress, never the quest, the same as <see cref="WaterBalancePuzzle"/>.
    /// </para>
    /// <para>Pure rules, no UnityEngine: <c>Atlas.UI.SequenceBoard</c> draws it.</para>
    /// </summary>
    public sealed class SequencePuzzle
    {
        private readonly string[] steps;
        private readonly int[] displayOrder;

        /// <param name="stepsInOrder">The steps in the correct order; at least two, or there is nothing to order.</param>
        /// <param name="seed">Fixes the shuffle, so the same object always shows the same order.</param>
        public SequencePuzzle(string[] stepsInOrder, int seed)
        {
            if (stepsInOrder == null || stepsInOrder.Length < 2)
                throw new ArgumentException("A sequence needs at least two steps.", nameof(stepsInOrder));
            steps = (string[])stepsInOrder.Clone();

            displayOrder = new int[steps.Length];
            for (int i = 0; i < displayOrder.Length; i++) displayOrder[i] = i;
            var rng = new Random(seed);
            for (int i = displayOrder.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (displayOrder[i], displayOrder[j]) = (displayOrder[j], displayOrder[i]);
            }
            // Handing the player the answer already sorted is not a puzzle.
            bool identity = true;
            for (int i = 0; i < displayOrder.Length; i++) identity &= displayOrder[i] == i;
            if (identity) (displayOrder[0], displayOrder[1]) = (displayOrder[1], displayOrder[0]);
        }

        /// <summary>The steps in the correct order.</summary>
        public string[] Steps => (string[])steps.Clone();

        /// <summary>Indexes into <see cref="Steps"/>, in the order the board lists them.</summary>
        public int[] DisplayOrder => (int[])displayOrder.Clone();

        /// <summary>How many steps have been placed correctly, in a row, since the last mistake.</summary>
        public int Progress { get; private set; }

        public int Mistakes { get; private set; }

        public bool Solved => Progress >= steps.Length;

        /// <summary>True when the step shown at <paramref name="displayIndex"/> is already in the placed column.</summary>
        public bool IsPlaced(int displayIndex) =>
            displayIndex >= 0 && displayIndex < displayOrder.Length && displayOrder[displayIndex] < Progress;

        public SequenceResult Choose(int displayIndex)
        {
            if (Solved || displayIndex < 0 || displayIndex >= displayOrder.Length || IsPlaced(displayIndex))
                return SequenceResult.Ignored;

            if (displayOrder[displayIndex] == Progress)
            {
                Progress++;
                return Solved ? SequenceResult.Solved : SequenceResult.Correct;
            }

            Progress = 0;
            Mistakes++;
            return SequenceResult.Wrong;
        }
    }
}
