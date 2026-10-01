using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Atlas.Gemini
{
    public sealed class GeminiService : MonoBehaviour
    {
        public const string DefaultModel = "gemini-3.5-flash-lite";
        public static GeminiService Instance { get; private set; }

        [Min(1)] public int requestTimeout = 20;
        [Range(1, 8192)] public int maxOutputTokens = 512;
        [Range(0f, 2f)] public float temperature = 0.6f;
        public bool IsConfigured => !string.IsNullOrWhiteSpace(GeminiSettings.Load().apiKey);

        public static GeminiService EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<GeminiService>();
            if (existing != null) return existing;
            return new GameObject("GeminiService").AddComponent<GeminiService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public IEnumerator Chat(string system, string user, Action<string> onDone) => Chat(system, user, null, onDone);

        public IEnumerator Chat(string system, string user, GeminiMessage[] history, Action<string> onDone)
        {
            var settings = GeminiSettings.Load();
            if (string.IsNullOrWhiteSpace(settings.apiKey))
            {
                onDone?.Invoke(null);
                yield break;
            }

            string payload = null;
            try { payload = GeminiProtocol.BuildRequest(system, user, history, maxOutputTokens, temperature); }
            catch (ArgumentException) { Debug.LogWarning("[Gemini] Invalid request configuration."); }
            if (payload == null)
            {
                onDone?.Invoke(null);
                yield break;
            }

            var model = settings.model.StartsWith("models/", StringComparison.Ordinal) ? settings.model.Substring(7) : settings.model;
            var endpoint = "https://generativelanguage.googleapis.com/v1beta/models/" + Uri.EscapeDataString(model) + ":generateContent";
            using (var request = new UnityWebRequest(endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = Mathf.Max(1, requestTimeout);
                // Do not follow redirects while carrying a secret header.
                request.redirectLimit = 0;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("x-goog-api-key", settings.apiKey);
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[Gemini] Request failed (HTTP {request.responseCode}). Using fallback dialogue.");
                    onDone?.Invoke(null);
                    yield break;
                }
                var reply = GeminiProtocol.ParseResponse(request.downloadHandler.text);
                if (reply == null) Debug.LogWarning("[Gemini] No completed text response. Using fallback dialogue.");
                onDone?.Invoke(reply);
            }
        }
    }
}
