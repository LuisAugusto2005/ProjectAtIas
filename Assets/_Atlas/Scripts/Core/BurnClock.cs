namespace Atlas.Core
{
    /// <summary>The countdown rule of a burning mission item (the ember), apart from the MonoBehaviour that ticks it.</summary>
    public static class BurnClock
    {
        /// <summary>Time left after one frame: unchanged while paused (dialogue, minigame), faster while running.</summary>
        public static float Step(float left, float dt, float runMultiplier, bool running, bool paused) =>
            paused ? left : left - dt * (running ? runMultiplier : 1f);
    }
}
