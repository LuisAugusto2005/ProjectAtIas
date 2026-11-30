using System;

namespace Atlas.Core
{
    /// <summary>
    /// Line B's shaduf: a long beam on a fulcrum, a bucket on one end and a clay counterweight on the
    /// other. Water only climbs from the canal to the furrow while the beam stays level, so the work is
    /// to hold it there — left, right, left — for as long as the lift takes.
    /// <para>
    /// The beam never stands still: the drift pushes it to one side and the side flips at intervals,
    /// so letting go is always wrong. Leaving the band does not lose the game and does not empty the
    /// bucket either: <see cref="Held"/> drains at <see cref="SpillSpeed"/> while the beam is off the
    /// level, so a slip costs a moment and a long fall costs the lift. Catching the beam again picks
    /// up from whatever is left. There is no fail state, the same as the receipt — a mistake costs
    /// time, never the quest.
    /// </para>
    /// <para>Pure rules, no UnityEngine: <c>Atlas.UI.BalanceBoard</c> draws it and feeds it input.</para>
    /// </summary>
    public sealed class WaterBalancePuzzle
    {
        /// <summary>How long one push of the beam is worth, in tilt per second.</summary>
        public const float NudgeSpeed = 1.15f;

        private readonly float drift;
        private readonly float tolerance;
        private readonly float holdSeconds;
        private readonly float flipSeconds;
        private readonly float spillSpeed;
        private readonly Random rng;

        private float sinceFlip;
        private int side = 1;
        private bool wasLevel = true;

        /// <param name="holdSeconds">How long the beam must stay level in all, to fill the furrow.</param>
        /// <param name="tolerance">Half-width of the level band, in tilt. Outside it nothing is carried.</param>
        /// <param name="drift">Tilt per second the beam falls towards the heavy side.</param>
        /// <param name="spillSpeed">Seconds of banked lift lost per second off the level.</param>
        /// <param name="seed">Fixes which way it leans and when it flips, so a test can replay it.</param>
        public WaterBalancePuzzle(float holdSeconds = 6f, float tolerance = 0.3f, float drift = 0.55f,
            float spillSpeed = 0.8f, int seed = 0)
        {
            if (holdSeconds <= 0f) throw new ArgumentException("A lift takes time.", nameof(holdSeconds));
            if (tolerance <= 0f || tolerance >= 1f) throw new ArgumentException("The level band is narrow and real.", nameof(tolerance));
            if (drift <= 0f) throw new ArgumentException("A beam that does not fall is not a beam.", nameof(drift));
            if (spillSpeed < 0f) throw new ArgumentException("Water does not spill upwards.", nameof(spillSpeed));
            this.spillSpeed = spillSpeed;
            this.holdSeconds = holdSeconds;
            this.tolerance = tolerance;
            this.drift = drift;
            flipSeconds = 1.6f;
            rng = new Random(seed);
            side = rng.Next(2) == 0 ? -1 : 1;
        }

        /// <summary>Where the beam sits, -1 (bucket down) to 1 (counterweight down). 0 is level.</summary>
        public float Tilt { get; private set; }

        /// <summary>Seconds of level beam banked so far, 0 to <see cref="Goal"/>.</summary>
        public float Held { get; private set; }

        /// <summary>Seconds of level beam the lift needs in all.</summary>
        public float Goal => holdSeconds;

        /// <summary>Half-width of the level band, for the board to draw.</summary>
        public float Tolerance => tolerance;

        /// <summary>Seconds of banked lift lost per second off the level.</summary>
        public float SpillSpeed => spillSpeed;

        /// <summary>Which way the beam is falling right now: -1 or 1.</summary>
        public int Leaning => side;

        public bool IsLevel => Tilt >= -tolerance && Tilt <= tolerance;

        public bool IsSolved => Held >= holdSeconds;

        /// <summary>
        /// How many times the water started spilling — one per slip, not one per frame. Nothing
        /// depends on it; the board can show it.
        /// </summary>
        public int Spills { get; private set; }

        /// <summary>
        /// One step. <paramref name="push"/> is -1, 0 or 1: the direction the player is holding.
        /// </summary>
        public void Tick(float deltaSeconds, int push)
        {
            if (IsSolved || deltaSeconds <= 0f) return;

            sinceFlip += deltaSeconds;
            if (sinceFlip >= flipSeconds)
            {
                sinceFlip = 0f;
                // Mostly it changes sides; now and then it leans harder the same way, so the player
                // cannot settle into a rhythm and stop looking.
                if (rng.Next(4) != 0) side = -side;
            }

            // Direct: left pushes the beam left, right pushes it right, against whichever way it falls.
            Tilt += (side * drift + Math.Sign(push) * NudgeSpeed) * deltaSeconds;
            if (Tilt > 1f) Tilt = 1f;
            if (Tilt < -1f) Tilt = -1f;

            bool level = IsLevel;
            if (level)
            {
                Held += deltaSeconds;
                if (Held > holdSeconds) Held = holdSeconds;
            }
            else
            {
                // It pours out, it does not vanish: a slip the player catches costs a moment, and only
                // a beam left falling empties the bucket.
                if (wasLevel && Held > 0f) Spills++;
                Held -= spillSpeed * deltaSeconds;
                if (Held < 0f) Held = 0f;
            }
            wasLevel = level;
        }
    }
}
