using System.Collections.Generic;
using Atlas.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atlas.Audio
{
    /// <summary>
    /// Plays the soundtrack described by the MusicLibrary asset. It creates itself at startup
    /// (no scene setup needed), survives scene loads and crossfades between tracks.
    /// What to play is decided by <see cref="MusicSelector"/>; this class only does the audio.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MusicDirector : MonoBehaviour
    {
        private const string VolumePrefKey = "atlas.music.volume";
        private const float PlayerSearchInterval = 1f;

        public static MusicDirector Instance { get; private set; }

        /// <summary>Player-side volume (0..1), saved between sessions. Meant for an options slider.</summary>
        public static float UserVolume
        {
            get => PlayerPrefs.GetFloat(VolumePrefKey, 1f);
            set { PlayerPrefs.SetFloat(VolumePrefKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        [SerializeField] private MusicLibrary library;
        [SerializeField] private string playerTag = "Player";
        [Tooltip("Read only: what is playing now.")]
        [SerializeField] private string nowPlaying;

        private readonly AudioSource[] sources = new AudioSource[2];
        private readonly float[] weights = new float[2];
        private readonly float[] cueVolumes = new float[2];
        private readonly Dictionary<AudioClip, float> resumeTimes = new Dictionary<AudioClip, float>();
        private int active;
        private float pauseFactor = 1f;

        private string sceneName;
        private SceneMusic sceneMusic;
        private MusicZone currentZone;
        private Transform player;
        private float nextPlayerSearch;

        private MusicCue overrideCue;

        public MusicLibrary Library => library;
        public AudioClip CurrentClip => sources[active] != null ? sources[active].clip : null;
        public MusicZone CurrentZone => currentZone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var lib = Resources.Load<MusicLibrary>(MusicLibrary.ResourceName);
            if (lib == null)
            {
                Debug.LogWarning($"[Music] No '{MusicLibrary.ResourceName}' asset under a Resources folder; music is off. Use Atlas > Music > Open Music Library.");
                return;
            }
            Create(lib);
        }

        /// <summary>Creates the director for a library, replacing any existing one.</summary>
        public static MusicDirector Create(MusicLibrary lib)
        {
            if (Instance != null)
            {
                Destroy(Instance.gameObject); // deferred: clear Instance so the new Awake does not see it
                Instance = null;
            }
            var go = new GameObject("Music Director");
            DontDestroyOnLoad(go);
            var director = go.AddComponent<MusicDirector>();
            director.library = lib;
            return director;
        }

        /// <summary>Plays a clip on top of everything (cutscene, ending) until <see cref="ClearOverride"/>.</summary>
        public void PlayOverride(AudioClip clip, float volume = 0.8f) =>
            overrideCue = new MusicCue { clip = clip, volume = Mathf.Clamp01(volume) };

        public void ClearOverride() => overrideCue = null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            for (int i = 0; i < sources.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.priority = 0;
                // The pause menu sets AudioListener.pause; music keeps going (ducked) instead of freezing.
                source.ignoreListenerPause = true;
                sources[i] = source;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (library == null) return;

            RefreshScene();
            RefreshPlayer();

            Vector3? position = player != null ? player.position : (Vector3?)null;
            MusicCue cue = MusicSelector.Pick(sceneMusic, BattleStatus.InBattle, position, currentZone,
                library.zoneExitMargin, out currentZone);
            if (overrideCue != null) cue = overrideCue;
            if (!library.musicEnabled) cue = null;

            SwitchTo(cue);
            Fade(Time.unscaledDeltaTime);
        }

        private void RefreshScene()
        {
            string name = SceneManager.GetActiveScene().name;
            if (name == sceneName) return;
            sceneName = name;
            sceneMusic = library.FindScene(name);
            currentZone = null;
            player = null;
            nextPlayerSearch = 0f;
            resumeTimes.Clear();
        }

        private void RefreshPlayer()
        {
            if (player != null || sceneMusic == null || sceneMusic.zones.Count == 0) return;
            if (Time.unscaledTime < nextPlayerSearch) return;
            nextPlayerSearch = Time.unscaledTime + PlayerSearchInterval;
            var go = GameObject.FindWithTag(playerTag);
            if (go != null) player = go.transform;
        }

        private void SwitchTo(MusicCue cue)
        {
            AudioClip clip = cue != null ? cue.clip : null;
            float volume = cue != null ? cue.volume : 0f;
            AudioSource current = sources[active];

            if (current.clip == clip)
            {
                cueVolumes[active] = volume; // volume edits in the inspector apply live
                return;
            }

            if (library.resumeTracks && current.clip != null && current.isPlaying)
                resumeTimes[current.clip] = current.time;

            int other = 1 - active;
            if (clip != null && sources[other].clip == clip && sources[other].isPlaying)
            {
                // Going back to the track that is still fading out: just fade it back in.
                active = other;
            }
            else
            {
                active = other;
                AudioSource next = sources[active];
                next.Stop();
                next.clip = clip;
                weights[active] = 0f;
                if (clip != null)
                {
                    next.time = library.resumeTracks && resumeTimes.TryGetValue(clip, out float t) && t < clip.length - 1f ? t : 0f;
                    next.Play();
                }
            }
            cueVolumes[active] = volume;
            nowPlaying = clip != null ? clip.name : "(silence)";
        }

        private void Fade(float dt)
        {
            float step = library.crossfadeSeconds > 0f ? dt / library.crossfadeSeconds : 1f;
            pauseFactor = Mathf.MoveTowards(pauseFactor, AudioListener.pause ? library.pausedVolume : 1f, dt * 2f);
            float global = library.masterVolume * UserVolume * pauseFactor;

            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource source = sources[i];
                bool isActive = i == active && source.clip != null;
                weights[i] = Mathf.MoveTowards(weights[i], isActive ? 1f : 0f, step);
                source.volume = weights[i] * cueVolumes[i] * global;
                if (!isActive && weights[i] <= 0f && source.isPlaying) source.Stop();
            }
        }
    }
}
