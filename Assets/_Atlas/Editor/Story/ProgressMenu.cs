using Atlas.Core;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Story
{
    /// <summary>
    /// The saved progress lives in PlayerPrefs, which in the Editor outlives every play session: a region finished while
    /// testing stays locked on the globe. These items put it where a test needs it.
    /// </summary>
    public static class ProgressMenu
    {
        private static readonly string[] Regions = { "Mesopotamia", "Greece", "Japan", "Brazil" };

        [MenuItem("Atlas/Progress/Show Saved Progress")]
        public static void Show()
        {
            AtlasProgress.Reload();
            string done = AtlasProgress.CompletedScenes.Count == 0 ? "(nada)" : string.Join(", ", AtlasProgress.CompletedScenes);
            Debug.Log($"[AtlasProgress] Concluídas: {done}. Final visto: {(AtlasProgress.EndingSeen ? "sim" : "não")}.");
        }

        [MenuItem("Atlas/Progress/Reset Saved Progress (New Game)")]
        public static void ResetAll()
        {
            AtlasProgress.ResetAll();
            Debug.Log("[AtlasProgress] Progresso apagado: o jogo abre no título, sem 'Continuar'.");
        }

        [MenuItem("Atlas/Progress/Skip Intro")]
        public static void SkipIntro()
        {
            AtlasProgress.MarkCompleted(AtlasProgress.IntroScene);
            Show();
        }

        /// <summary>Everything but one region: play it to the end and the globe hands over to the ending.</summary>
        [MenuItem("Atlas/Progress/Complete All Regions But Brazil")]
        public static void AllButOne()
        {
            AtlasProgress.MarkCompleted(AtlasProgress.IntroScene);
            for (int i = 0; i < Regions.Length - 1; i++) AtlasProgress.MarkCompleted(Regions[i]);
            Show();
        }

        /// <summary>The next time the globe opens on the regions, the ending plays.</summary>
        [MenuItem("Atlas/Progress/Complete All Regions (Test Ending)")]
        public static void All()
        {
            AtlasProgress.MarkCompleted(AtlasProgress.IntroScene);
            foreach (var region in Regions) AtlasProgress.MarkCompleted(region);
            AtlasProgress.EndingSeen = false;
            Show();
        }
    }
}
