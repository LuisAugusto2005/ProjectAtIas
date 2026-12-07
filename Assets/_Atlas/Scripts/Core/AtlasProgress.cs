using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Atlas.Core
{
    /// <summary>
    /// What the game keeps between sessions: which scenes were finished (the intro and each region) and whether the
    /// ending was seen. A scene counts as finished when its <see cref="FinishNode"/> is reached, which
    /// <see cref="LevelSession"/> reports; the globe reads it to close a region for good.
    /// <para>
    /// Keyed by scene name, the one id the globe (<c>RegionHotspot.sceneToLoad</c>) and the level share. Nothing
    /// inside a level is saved: a region left half done starts over, a region finished never opens again.
    /// </para>
    /// </summary>
    public static class AtlasProgress
    {
        public const string GlobeScene = "SampleScene";
        public const string IntroScene = "AtlasIntro";
        public const string EndingScene = "AtlasEnding";
        /// <summary>The node every level (and the intro) ends on.</summary>
        public const string FinishNode = "ending";

        private const string CompletedKey = "atlas.progress.completed";
        private const string EndingKey = "atlas.progress.ending";
        private const char Separator = ';';

        private static HashSet<string> completed;

        // Play mode can start without a domain reload: nothing from the last run may leak into this one.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            completed = null;
            TitleRequested = false;
            RegionsRequested = false;
        }

        /// <summary>Raised after any change, so an open menu can redraw.</summary>
        public static event Action Changed;

        /// <summary>
        /// Set by the title screen's "Novo jogo" and by the end of the credits: the next time the globe scene opens it
        /// shows the title instead of the regions. Consumed by the globe.
        /// </summary>
        public static bool TitleRequested { get; set; }

        /// <summary>
        /// Set by the end of the intro cutscene: the globe opens on the regions even on the session's first visit
        /// (Play pressed in the intro scene). Consumed by the globe; <see cref="TitleRequested"/> wins over it.
        /// </summary>
        public static bool RegionsRequested { get; set; }

        private static HashSet<string> Completed
        {
            get
            {
                if (completed == null) completed = Parse(PlayerPrefs.GetString(CompletedKey, string.Empty));
                return completed;
            }
        }

        public static IReadOnlyCollection<string> CompletedScenes => Completed;

        public static bool IsCompleted(string scene) => !string.IsNullOrEmpty(scene) && Completed.Contains(scene);

        public static bool IntroDone => IsCompleted(IntroScene);

        public static bool EndingSeen
        {
            get => PlayerPrefs.GetInt(EndingKey, 0) == 1;
            set
            {
                if (EndingSeen == value) return;
                PlayerPrefs.SetInt(EndingKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>True when there is anything to continue: the intro, a region or the ending.</summary>
        public static bool HasSave => Completed.Count > 0 || EndingSeen;

        public static void MarkCompleted(string scene)
        {
            if (string.IsNullOrEmpty(scene) || !Completed.Add(scene)) return;
            PlayerPrefs.SetString(CompletedKey, Serialize(Completed));
            PlayerPrefs.Save();
            Debug.Log($"[AtlasProgress] '{scene}' finished.");
            Changed?.Invoke();
        }

        /// <summary>"Novo jogo": forgets every finished scene and the ending.</summary>
        public static void ResetAll()
        {
            Completed.Clear();
            PlayerPrefs.DeleteKey(CompletedKey);
            PlayerPrefs.DeleteKey(EndingKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>How many of <paramref name="scenes"/> are finished.</summary>
        public static int CountCompleted(IEnumerable<string> scenes) => scenes?.Count(IsCompleted) ?? 0;

        // Pure halves of the storage, so the format is testable without PlayerPrefs.
        public static HashSet<string> Parse(string stored) =>
            new HashSet<string>((stored ?? string.Empty).Split(Separator).Select(s => s.Trim()).Where(s => s.Length > 0));

        public static string Serialize(IEnumerable<string> scenes) =>
            string.Join(Separator.ToString(), (scenes ?? Enumerable.Empty<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).OrderBy(s => s));

        /// <summary>Drops the cached copy, so the next read comes from PlayerPrefs again (editor tools).</summary>
        public static void Reload()
        {
            completed = null;
            Changed?.Invoke();
        }
    }
}
