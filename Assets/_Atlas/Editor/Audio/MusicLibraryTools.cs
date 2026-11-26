using System.IO;
using System.Linq;
using Atlas.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atlas.EditorTools
{
    /// <summary>Menus under Atlas > Music, and the zone circles drawn in the Scene view.</summary>
    [InitializeOnLoad]
    public static class MusicLibraryTools
    {
        public const string LibraryPath = "Assets/_Atlas/Resources/MusicLibrary.asset";
        private const string ShowZonesMenu = "Atlas/Music/Show Zones In Scene View";
        private const string ShowZonesPref = "Atlas.Music.ShowZones";

        static MusicLibraryTools()
        {
            SceneView.duringSceneGui -= DrawZones;
            SceneView.duringSceneGui += DrawZones;
        }

        private static bool ShowZones
        {
            get => EditorPrefs.GetBool(ShowZonesPref, true);
            set => EditorPrefs.SetBool(ShowZonesPref, value);
        }

        /// <summary>Selects the music library (creates it with the default tracks if it does not exist).</summary>
        [MenuItem("Atlas/Music/Open Music Library", priority = 0)]
        public static void OpenLibrary()
        {
            var library = LoadOrCreate();
            Selection.activeObject = library;
            EditorGUIUtility.PingObject(library);
        }

        /// <summary>Adds a music zone to the open scene at the point the Scene view is looking at.</summary>
        [MenuItem("Atlas/Music/Add Zone Here (Scene View)", priority = 20)]
        public static void AddZoneHere()
        {
            var library = LoadOrCreate();
            string sceneName = SceneManager.GetActiveScene().name;
            Vector3 center = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;

            Undo.RecordObject(library, "Add Music Zone");
            var scene = library.FindScene(sceneName);
            if (scene == null)
            {
                scene = new SceneMusic { sceneName = sceneName };
                library.scenes.Add(scene);
            }
            scene.zones.Add(new MusicZone { name = $"Zona {scene.zones.Count + 1}", center = center, radius = 40f });
            EditorUtility.SetDirty(library);
            ShowZones = true;
            Selection.activeObject = library;
            Debug.Log($"[Music] Zone added to '{sceneName}' at {center}. Drag a clip into its Music slot in the library.");
        }

        [MenuItem(ShowZonesMenu, priority = 21)]
        private static void ToggleZones()
        {
            ShowZones = !ShowZones;
            SceneView.RepaintAll();
        }

        [MenuItem(ShowZonesMenu, true)]
        private static bool ToggleZonesValidate()
        {
            Menu.SetChecked(ShowZonesMenu, ShowZones);
            return true;
        }

        // Batch mode entry point: -executeMethod Atlas.EditorTools.MusicLibraryTools.CreateDefaultBatch
        public static void CreateDefaultBatch()
        {
            var library = LoadOrCreate();
            Debug.Log($"[Music] Library at {AssetDatabase.GetAssetPath(library)} with {library.scenes.Count} scenes.");
        }

        private static MusicLibrary LoadOrCreate()
        {
            var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(LibraryPath);
            if (library != null) return library;

            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            library = ScriptableObject.CreateInstance<MusicLibrary>();
            FillDefaults(library);
            AssetDatabase.CreateAsset(library, LibraryPath);
            AssetDatabase.SaveAssets();
            return library;
        }

        // First version of the soundtrack, picked from the files in Audio/Musics by their titles.
        // After this the asset is the source of truth: edit it in the Inspector, not here.
        private static void FillDefaults(MusicLibrary library)
        {
            library.scenes.Add(new SceneMusic { sceneName = "SampleScene" }); // globe menu: no track yet

            library.scenes.Add(new SceneMusic
            {
                sceneName = "Mesopotamia",
                exploration = Cue("Mesop/Land_of_the_Ancients_KLICKAUD"),
            });

            library.scenes.Add(new SceneMusic
            {
                sceneName = "Greece",
                exploration = Cue("Greek/Phrygian Reign - Ancestral Cry Ancient, Fantasy, Battle, Folk Music Dramatic, Epic"),
            });

            // Zone centers come from the map table in Docs/design/JAPAN.md.
            var japan = new SceneMusic
            {
                sceneName = "Japan",
                exploration = Cue("Japan/Dream Sakura"),
                battle = Cue("Japan/Shamisen Samurai Rock"),
            };
            japan.zones.Add(Zone("Cidade-castelo", 15, 90, 60, "Japan/Honobono Teahouse"));
            japan.zones.Add(Zone("Castelo", 8, 222, 45, "Japan/Honobono Teahouse"));
            japan.zones.Add(Zone("Santuário Inari", -178, 160, 50, "Japan/Mountain God's Shrine"));
            japan.zones.Add(Zone("Templo", -185, -25, 45, "Japan/Voice of Evening Calm"));
            japan.zones.Add(Zone("Casa de chá", -103, -105, 35, "Japan/Voice of Evening Calm"));
            japan.zones.Add(Zone("Bambuzal", -177, -146, 35, "Japan/Voice of Evening Calm"));
            japan.zones.Add(Zone("Vila de arrozais", 12, -185, 60, "Japan/Moonlight Japanese Harp"));
            japan.zones.Add(Zone("Vila de pescadores", 190, 42, 50, "Japan/Moonlight Japanese Harp"));
            japan.zones.Add(Zone("Torii do Mar", 224, -154, 30, "Japan/Mysterious Kyoto"));
            japan.zones.Add(Zone("Ilha de Susanoo", 311, -154, 70, "Japan/Mysterious Kyoto"));
            library.scenes.Add(japan);

            library.scenes.Add(new SceneMusic { sceneName = "Brazil" }); // Audio/Musics/Brazil is still empty
        }

        private static MusicZone Zone(string name, float x, float z, float radius, string track) =>
            new MusicZone { name = name, center = new Vector3(x, 0f, z), radius = radius, music = Cue(track) };

        private static MusicCue Cue(string track) => new MusicCue { clip = FindClip(track), volume = 0.8f };

        // "Japan/Dream Sakura" -> prefers "Dream Sakura_Loop" (made to loop without a gap), ogg before mp3.
        private static AudioClip FindClip(string track)
        {
            string folder = $"{MusicImportSettings.MusicFolder}/{Path.GetDirectoryName(track).Replace('\\', '/')}";
            string title = Path.GetFileName(track);
            if (!AssetDatabase.IsValidFolder(folder)) return null;

            var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath).ToList();
            string[] wanted = { title + "_Loop.ogg", title + "_Loop.mp3", title + ".ogg", title + ".mp3", title + ".wav" };
            foreach (string file in wanted)
            {
                string path = paths.FirstOrDefault(p => Path.GetFileName(p) == file);
                if (path != null) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            Debug.LogWarning($"[Music] No clip named '{title}' in {folder}; that slot is left empty.");
            return null;
        }

        private static void DrawZones(SceneView view)
        {
            if (!ShowZones) return;
            var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(LibraryPath);
            var scene = library != null ? library.FindScene(SceneManager.GetActiveScene().name) : null;
            if (scene == null) return;

            foreach (var zone in scene.zones)
            {
                if (zone == null) continue;
                bool hasMusic = zone.music != null && zone.music.IsSet;
                Handles.color = hasMusic ? new Color(0.3f, 0.9f, 1f, 0.9f) : new Color(1f, 0.6f, 0.2f, 0.9f);
                Handles.DrawWireDisc(zone.center, Vector3.up, zone.radius, 2f);
                Handles.Label(zone.center + Vector3.up * 3f,
                    $"♪ {zone.name}\n{(hasMusic ? zone.music.clip.name : "(sem música)")}", EditorStyles.whiteBoldLabel);

                // Drag the center dot to move the zone; drag the edge dot to resize it.
                float size = HandleUtility.GetHandleSize(zone.center) * 0.15f;
                EditorGUI.BeginChangeCheck();
                Vector3 center = Handles.FreeMoveHandle(zone.center, size, Vector3.zero, Handles.SphereHandleCap);
                Vector3 edge = zone.center + Vector3.right * zone.radius;
                Vector3 newEdge = Handles.Slider(edge, Vector3.right, size, Handles.DotHandleCap, 0f);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(library, "Edit Music Zone");
                    if (newEdge != edge) zone.radius = Mathf.Max(1f, newEdge.x - zone.center.x);
                    else zone.center = new Vector3(center.x, zone.center.y, center.z);
                    EditorUtility.SetDirty(library);
                }
            }
        }
    }
}
