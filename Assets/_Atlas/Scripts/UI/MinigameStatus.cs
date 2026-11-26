using UnityEngine;

namespace Atlas.UI
{
    /// <summary>
    /// Whether a minigame owns the screen and Esc. The pause menu reads it, like <c>BattleStatus</c>, so the Esc
    /// that closes a minigame does not also open the pause menu on the same frame.
    /// </summary>
    public static class MinigameStatus
    {
        public static bool IsOpen { get; private set; }
        private static int closedFrame = -1;

        /// <summary>Open, or closed this very frame: either way this frame's Esc is already spent.</summary>
        public static bool OwnsInput => IsOpen || closedFrame == Time.frameCount;

        public static void Set(bool open)
        {
            if (IsOpen && !open) closedFrame = Time.frameCount;
            IsOpen = open;
        }

        // Enter Play Mode without a domain reload keeps statics.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            IsOpen = false;
            closedFrame = -1;
        }
    }
}
