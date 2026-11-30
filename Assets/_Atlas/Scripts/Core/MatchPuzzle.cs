using System;

namespace Atlas.Core
{
    public enum MatchResult { Correct, Wrong, Solved, Ignored }

    /// <summary>
    /// Put each thing where it belongs: every voting shard on the pile of the name scratched on it, every symbol
    /// on the altar of its god. Several things may share one place (four shards for the same name), which is
    /// what makes the piles worth counting at the end.
    /// <para>
    /// The things come one at a time, in a shuffled order fixed by the seed. The right place moves on to the next
    /// one; a wrong place counts a mistake and keeps the same thing on the table, because this is about knowing
    /// where it goes, not about starting over.
    /// </para>
    /// <para>Pure rules, no UnityEngine: <c>Atlas.UI.MatchBoard</c> draws it.</para>
    /// </summary>
    public sealed class MatchPuzzle
    {
        private readonly string[] things;
        private readonly string[] places;
        private readonly int[] key;
        private readonly int[] order;
        private readonly int[] counts;

        /// <param name="things">What the player places, in authoring order.</param>
        /// <param name="places">Where things can go; at least two, or there is no choice.</param>
        /// <param name="key">For each thing, the index of its place.</param>
        /// <param name="seed">Fixes the order the things come in, so the same object always deals the same hand.</param>
        public MatchPuzzle(string[] things, string[] places, int[] key, int seed)
        {
            if (things == null || things.Length == 0) throw new ArgumentException("A match needs at least one thing.", nameof(things));
            if (places == null || places.Length < 2) throw new ArgumentException("A match needs at least two places.", nameof(places));
            if (key == null || key.Length != things.Length) throw new ArgumentException("One place per thing.", nameof(key));
            foreach (var k in key)
                if (k < 0 || k >= places.Length) throw new ArgumentException("A key points at a place that does not exist.", nameof(key));

            this.things = (string[])things.Clone();
            this.places = (string[])places.Clone();
            this.key = (int[])key.Clone();
            counts = new int[places.Length];

            order = new int[things.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            var rng = new Random(seed);
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
        }

        public string[] Places => (string[])places.Clone();
        public int Total => things.Length;

        /// <summary>How many things are already in their place.</summary>
        public int Placed { get; private set; }

        public int Mistakes { get; private set; }

        public bool Solved => Placed >= things.Length;

        /// <summary>The thing on the table now; empty once solved.</summary>
        public string Current => Solved ? string.Empty : things[order[Placed]];

        /// <summary>The thing placed <paramref name="n"/>-th (0 = first), with the index of its place.</summary>
        public (string thing, int place) PlacedAt(int n) => (things[order[n]], key[order[n]]);

        /// <summary>How many things lie in the place <paramref name="place"/>.</summary>
        public int Count(int place) => place >= 0 && place < counts.Length ? counts[place] : 0;

        public MatchResult Place(int place)
        {
            if (Solved || place < 0 || place >= places.Length) return MatchResult.Ignored;
            if (key[order[Placed]] != place)
            {
                Mistakes++;
                return MatchResult.Wrong;
            }
            counts[place]++;
            Placed++;
            return Solved ? MatchResult.Solved : MatchResult.Correct;
        }
    }
}
