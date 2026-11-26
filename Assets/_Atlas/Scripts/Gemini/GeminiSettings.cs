using System;
using System.IO;
using UnityEngine;

namespace Atlas.Gemini
{
    [Serializable]
    public sealed class GeminiSettings
    {
        public static event Action Changed;
        public string apiKey = "";
        public string model = GeminiService.DefaultModel;
        [Tooltip("Optional model tried once when the main one keeps failing. Empty: none.")]
        public string fallbackModel = "";

        public static string LocalPath
        {
            get
            {
#if UNITY_EDITOR
                return Path.GetFullPath(Path.Combine(Application.dataPath, "../UserSettings/GeminiSettings.json"));
#else
                return Path.Combine(Application.persistentDataPath, "gemini-settings.json");
#endif
            }
        }

        // Load on every request so saving settings does not require a domain reload.
        public static GeminiSettings Load()
        {
            var settings = LoadLocal();
            var environmentKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (!string.IsNullOrWhiteSpace(environmentKey)) settings.apiKey = environmentKey.Trim();
            return settings;
        }

        // Editor UI must never copy an environment secret into a visible field or local file.
        public static GeminiSettings LoadLocal()
        {
            try
            {
                if (!File.Exists(LocalPath)) return new GeminiSettings();
                var settings = JsonUtility.FromJson<GeminiSettings>(File.ReadAllText(LocalPath));
                return Normalize(settings);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                return new GeminiSettings();
            }
        }

        public static void Save(GeminiSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            var local = Normalize(new GeminiSettings { apiKey = settings.apiKey, model = settings.model, fallbackModel = settings.fallbackModel });
            Directory.CreateDirectory(Path.GetDirectoryName(LocalPath));
            File.WriteAllText(LocalPath, JsonUtility.ToJson(local, true));
            Changed?.Invoke();
        }

        private static GeminiSettings Normalize(GeminiSettings settings)
        {
            settings = settings ?? new GeminiSettings();
            settings.apiKey = settings.apiKey?.Trim() ?? "";
            settings.fallbackModel = settings.fallbackModel?.Trim() ?? "";
            settings.model = string.IsNullOrWhiteSpace(settings.model) ? GeminiService.DefaultModel : settings.model.Trim();
            return settings;
        }
    }
}
