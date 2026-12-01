using System;

namespace Atlas.Core
{
    /// <summary>
    /// Line B's fishing: a line let down into the dying backwater, and what is left of the fish down there.
    /// The fish wanders up and down the line; the player's bracket rises while the button is held and falls
    /// the moment it is let go, so holding it over the fish is the work. While the bracket covers the fish the
    /// catch fills; while it does not, the catch drains.
    /// <para>
    /// The fish is hard to hold because the water is dying, which is the whole premise of the line — the
    /// gourd of spring water is the cure, not the prerequisite. There is no fail state, the same as the
    /// shaduf and the receipt: <see cref="Caught"/> drains at <see cref="DrainRate"/> and stops at zero, so a
    /// slip costs a moment and a long one costs the catch, never the quest.
    /// </para>
    /// <para>Pure rules, no UnityEngine: <c>Atlas.UI.FishingBoard</c> draws it and feeds it input.</para>
    /// </summary>
    public sealed class FishingPuzzle
    {
        /// <summary>Upward pull of a held button, in track-lengths per second squared.</summary>
        public const float Lift = 5f;

        /// <summary>What the bracket falls at when nothing is held, in track-lengths per second squared.</summary>
        public const float Gravity = 2.2f;

        /// <summary>
        /// Drag on the bracket, per second. Without it the bracket is a thing in a vacuum: it accelerates for as
        /// long as the button is held, overshoots every time, and the line becomes unplayable rather than hard.
        /// With it the bracket settles at a speed — <see cref="RiseSpeed"/> up, <see cref="FallSpeed"/> down — and
        /// those are the two numbers a fish has to stay inside of to be catchable at all.
        /// </summary>
        public const float Drag = 5f;

        /// <summary>How fast the bracket ends up climbing with the button held, in track-lengths per second.</summary>
        public const float RiseSpeed = (Lift - Gravity) / Drag;

        /// <summary>How fast the bracket ends up falling with nothing held.</summary>
        public const float FallSpeed = Gravity / Drag;

        /// <summary>The bracket never travels faster than this, in track-lengths per second.</summary>
        public const float MaxSpeed = 0.95f;

        private readonly float catchSeconds;
        private readonly float barFraction;
        private readonly float fishSpeed;
        private readonly float drainRate;
        private readonly Random rng;

        private float velocity;
        private float target;
        private float sinceAim;
        private float aimInterval;
        private float legSpeed;
        private bool wasOnFish = true;

        /// <param name="catchSeconds">Seconds of the bracket on the fish, in all, to land it.</param>
        /// <param name="barFraction">Height of the bracket as a fraction of the whole line.</param>
        /// <param name="fishSpeed">
        /// How fast the fish travels the line, in track-lengths per second. Keep it under
        /// <see cref="RiseSpeed"/> and <see cref="FallSpeed"/>, or the fish simply outruns the bracket and no
        /// amount of skill catches it — only the one leg in five that darts is allowed to be faster.
        /// </param>
        /// <param name="drainRate">Fraction of the catch lost per second with the bracket off the fish.</param>
        /// <param name="seed">Fixes where the fish goes and when, so a test can replay it.</param>
        public FishingPuzzle(float catchSeconds = 5f, float barFraction = 0.22f, float fishSpeed = 0.32f,
            float drainRate = 0.09f, int seed = 0)
        {
            if (catchSeconds <= 0f) throw new ArgumentException("Landing a fish takes time.", nameof(catchSeconds));
            if (barFraction <= 0f || barFraction >= 1f) throw new ArgumentException("The bracket is a part of the line, not all of it.", nameof(barFraction));
            if (fishSpeed <= 0f) throw new ArgumentException("A fish that does not move is not a fish.", nameof(fishSpeed));
            if (drainRate < 0f) throw new ArgumentException("A catch does not fill itself from nothing.", nameof(drainRate));
            this.catchSeconds = catchSeconds;
            this.barFraction = barFraction;
            this.fishSpeed = fishSpeed;
            this.drainRate = drainRate;
            rng = new Random(seed);
            Bar = barFraction * 0.5f;
            Fish = 0.5f;
            Aim();
        }

        /// <summary>Where the fish is on the line, 0 (the bottom) to 1 (the surface).</summary>
        public float Fish { get; private set; }

        /// <summary>The middle of the player's bracket, 0 to 1. It never leaves the line.</summary>
        public float Bar { get; private set; }

        /// <summary>Height of the bracket as a fraction of the line, for the board to draw at the same scale.</summary>
        public float BarFraction => barFraction;

        /// <summary>How much of the catch is banked, 0 to 1.</summary>
        public float Caught { get; private set; }

        /// <summary>Seconds on the fish the catch needs in all.</summary>
        public float CatchSeconds => catchSeconds;

        /// <summary>Fraction of the catch lost per second off the fish.</summary>
        public float DrainRate => drainRate;

        /// <summary>Which way the fish is headed right now: -1 (down), 0 (arrived) or 1 (up).</summary>
        public int Heading => Math.Sign(target - Fish);

        public bool IsOnFish => Math.Abs(Fish - Bar) <= barFraction * 0.5f;

        public bool IsSolved => Caught >= 1f;

        /// <summary>
        /// How many times the fish got away from the bracket — one per slip, not one per frame. Nothing
        /// depends on it; the board can show it.
        /// </summary>
        public int Slips { get; private set; }

        /// <summary>
        /// One step. <paramref name="push"/> is 1 while the player holds the button and 0 when they let go;
        /// anything above zero counts as held, so a board may pass a stick axis through <c>Math.Sign</c>.
        /// </summary>
        public void Tick(float deltaSeconds, int push)
        {
            if (IsSolved || deltaSeconds <= 0f) return;

            MoveFish(deltaSeconds);
            MoveBar(deltaSeconds, push);

            bool on = IsOnFish;
            if (on)
            {
                Caught += deltaSeconds / catchSeconds;
                if (Caught > 1f) Caught = 1f;
            }
            else
            {
                // It slips away, it does not vanish: a slip the player catches costs a moment, and only a
                // bracket left behind loses the fish.
                if (wasOnFish && Caught > 0f) Slips++;
                Caught -= drainRate * deltaSeconds;
                if (Caught < 0f) Caught = 0f;
            }
            wasOnFish = on;
        }

        private void MoveFish(float deltaSeconds)
        {
            sinceAim += deltaSeconds;
            if (sinceAim >= aimInterval || Math.Abs(target - Fish) < 0.004f) Aim();

            float step = legSpeed * deltaSeconds;
            float gap = target - Fish;
            Fish += Math.Abs(gap) <= step ? gap : Math.Sign(gap) * step;
            if (Fish < 0f) Fish = 0f;
            if (Fish > 1f) Fish = 1f;
        }

        /// <summary>Picks the next place the fish is headed, and how fast it goes there.</summary>
        private void Aim()
        {
            sinceAim = 0f;
            aimInterval = 0.5f + (float)rng.NextDouble() * 1.1f;
            // One leg in five is a dart: far and fast. It is what keeps the player chasing instead of parking
            // the bracket in the middle of the line and waiting.
            bool dart = rng.Next(5) == 0;
            legSpeed = fishSpeed * (dart ? 2.4f : 1f);
            if (dart) aimInterval *= 0.6f;
            target = (float)rng.NextDouble();
            if (dart) target = Fish < 0.5f ? 0.75f + (float)rng.NextDouble() * 0.25f : (float)rng.NextDouble() * 0.25f;
        }

        private void MoveBar(float deltaSeconds, int push)
        {
            velocity += (push > 0 ? Lift - Gravity : -Gravity) * deltaSeconds;
            velocity -= velocity * Drag * deltaSeconds;
            if (velocity > MaxSpeed) velocity = MaxSpeed;
            if (velocity < -MaxSpeed) velocity = -MaxSpeed;

            float half = barFraction * 0.5f;
            Bar += velocity * deltaSeconds;
            // The bracket is a thing on a line: it stops at the ends instead of leaving them, and the bump
            // takes most of the speed out so it does not sit there shivering.
            if (Bar < half) { Bar = half; velocity *= -0.25f; }
            if (Bar > 1f - half) { Bar = 1f - half; velocity *= -0.25f; }
        }
    }
}
