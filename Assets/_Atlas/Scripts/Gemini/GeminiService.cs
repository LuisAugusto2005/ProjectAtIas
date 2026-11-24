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
        /// <summary>Outcome of the last request, for the pause chat to say "sem conexão".</summary>
        public GeminiStatus LastStatus { get; private set; }
        private float cooldownUntil;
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
                LastStatus = GeminiStatus.NotConfigured;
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

            // After a full round of failures the service rests, so the pause chat answers from the diary at once.
            if (Time.realtimeSinceStartup < cooldownUntil)
            {
                LastStatus = GeminiStatus.Offline;
                onDone?.Invoke(null);
                yield break;
            }

            string reply = null;
            bool failed = false;
            var models = string.IsNullOrWhiteSpace(settings.fallbackModel)
                ? new[] { settings.model } : new[] { settings.model, settings.fallbackModel };
            foreach (var name in models)
            {
                string result = null;
                yield return Attempts(name, settings.apiKey, payload, r => result = r);
                if (result != null) { reply = result; break; }
                failed = true;
            }

            if (reply != null) LastStatus = GeminiStatus.Ok;
            else if (failed)
            {
                LastStatus = GeminiStatus.Offline;
                cooldownUntil = Time.realtimeSinceStartup + GeminiRetry.CooldownSeconds;
            }
            onDone?.Invoke(reply);
        }

        // Up to MaxAttempts tries on one model; only 429 / 5xx are retried, waiting in real time.
        private IEnumerator Attempts(string model, string apiKey, string payload, Action<string> done)
        {
            model = model.StartsWith("models/", StringComparison.Ordinal) ? model.Substring(7) : model;
            var endpoint = "https://generativelanguage.googleapis.com/v1beta/models/" + Uri.EscapeDataString(model) + ":generateContent";
            for (int attempt = 1; attempt <= GeminiRetry.MaxAttempts; attempt++)
            {
                float retryAfter = 0f;
                using (var request = new UnityWebRequest(endpoint, "POST"))
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.timeout = Mathf.Max(1, requestTimeout);
                    // Do not follow redirects while carrying a secret header.
                    request.redirectLimit = 0;
                    request.SetRequestHeader("Content-Type", "application/json");
                    request.SetRequestHeader("x-goog-api-key", apiKey);
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        var reply = GeminiProtocol.ParseResponse(request.downloadHandler.text);
                        if (reply == null) Debug.LogWarning("[Gemini] No completed text response. Using fallback dialogue.");
                        done(reply);
                        yield break;
                    }
                    Debug.LogWarning($"[Gemini] Request failed (HTTP {request.responseCode}), attempt {attempt}.");
                    if (!GeminiRetry.ShouldRetry(request.responseCode)) { done(null); yield break; }
                    retryAfter = GeminiRetry.ParseRetryAfter(request.GetResponseHeader("Retry-After"));
                }
                if (attempt < GeminiRetry.MaxAttempts)
                    yield return new WaitForSecondsRealtime(GeminiRetry.DelaySeconds(attempt + 1, retryAfter));
            }
            done(null);
        }
    }
}
