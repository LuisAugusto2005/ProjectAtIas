using System;

namespace Atlas.Core
{
    /// <summary>
    /// Leaving a level goes through here, so the UI can put a closing card and a fade first without the portal
    /// (Atlas.Navigator) knowing about it. No interceptor: the load runs at once.
    /// </summary>
    public static class LevelExit
    {
        /// <summary>Takes the continuation that loads the next scene; returns true when it will call it later.</summary>
        public static Func<Action, bool> Interceptor;

        public static void Leave(Action load)
        {
            if (Interceptor != null && Interceptor(load)) return;
            load();
        }
    }
}
