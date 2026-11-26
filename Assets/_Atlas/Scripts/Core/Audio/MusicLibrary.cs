using System;
using System.Collections.Generic;
using UnityEngine;

namespace Atlas.Core
{
    /// <summary>One music slot: a clip and how loud it plays. An empty clip means "no music for this slot".</summary>
    [Serializable]
    public sealed class MusicCue
    {
        [Tooltip("Drag a music file here (mp3, ogg, wav). Leave empty for no music in this slot.")]
        public AudioClip clip;
        [Tooltip("Loudness of this track, before the master volume.")]
        [Range(0f, 1f)] public float volume = 0.8f;

        public bool IsSet => clip != null;
    }

    /// <summary>A circle on the map (only x and z count) where a different track plays.</summary>
    [Serializable]
    public sealed class MusicZone
    {
        [Tooltip("Only for you: shown in the list and in the Scene view.")]
        public string name;
        [Tooltip("World position of the zone's center. Height is ignored.")]
        public Vector3 center;
        [Min(1f)] public float radius = 40f;
        public MusicCue music = new MusicCue();
    }

    /// <summary>The music of one scene: exploration, duel and optional zones.</summary>
    [Serializable]
    public sealed class SceneMusic
    {
        [Tooltip("Scene file name without .unity (e.g. Japan, Greece, Mesopotamia, SampleScene).")]
        public string sceneName;
        [Tooltip("Plays anywhere in the scene that is not inside a zone.")]
        public MusicCue exploration = new MusicCue();
        [Tooltip("Plays while a duel is running (BattleStatus.InBattle). Empty keeps the current music.")]
        public MusicCue battle = new MusicCue();
        [Tooltip("Areas with their own track. When zones overlap, the smaller one wins.")]
        public List<MusicZone> zones = new List<MusicZone>();
    }

    /// <summary>
    /// The game's whole soundtrack in one asset (Assets/_Atlas/Resources/MusicLibrary.asset).
    /// To change a song, drag another clip into its slot; nothing else has to change.
    /// </summary>
    [CreateAssetMenu(menuName = "Atlas/Music Library", fileName = "MusicLibrary")]
    public sealed class MusicLibrary : ScriptableObject
    {
        /// <summary>Name under a Resources folder; the MusicDirector loads it by this name.</summary>
        public const string ResourceName = "MusicLibrary";

        [Tooltip("Turn off to silence all music without deleting anything.")]
        public bool musicEnabled = true;
        [Range(0f, 1f)] public float masterVolume = 0.7f;
        [Tooltip("Seconds one track takes to fade into the next.")]
        [Min(0f)] public float crossfadeSeconds = 2f;
        [Tooltip("Music volume multiplier while the pause menu is open.")]
        [Range(0f, 1f)] public float pausedVolume = 0.35f;
        [Tooltip("Meters past a zone's edge before its music lets go (stops flicker when walking along the edge).")]
        [Min(0f)] public float zoneExitMargin = 6f;
        [Tooltip("Coming back to a track resumes where it stopped (inside the same scene) instead of restarting.")]
        public bool resumeTracks = true;

        public List<SceneMusic> scenes = new List<SceneMusic>();

        public SceneMusic FindScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return null;
            foreach (var scene in scenes)
                if (scene != null && string.Equals(scene.sceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                    return scene;
            return null;
        }
    }
}
