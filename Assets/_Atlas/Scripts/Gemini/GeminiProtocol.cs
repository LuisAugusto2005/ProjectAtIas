using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Atlas.Gemini
{
    [Serializable]
    public sealed class GeminiMessage
    {
        public string role;
        public string text;

        public GeminiMessage(string role, string text)
        {
            this.role = role;
            this.text = text;
        }
    }

    public static class GeminiProtocol
    {
        public static string BuildRequest(string system, string user, GeminiMessage[] history, int maxOutputTokens, float temperature)
        {
            var contents = new List<Content>();
            if (history != null)
            {
                foreach (var message in history)
                {
                    if (message == null || (message.role != "user" && message.role != "model"))
                        throw new ArgumentException("Conversation history requires user or model roles.", nameof(history));
                    if (!string.IsNullOrWhiteSpace(message.text)) contents.Add(CreateContent(message.role, message.text));
                }
            }
            if (string.IsNullOrWhiteSpace(user)) throw new ArgumentException("A user message is required.", nameof(user));
            contents.Add(CreateContent("user", user));
            return JsonUtility.ToJson(new Request
            {
                systemInstruction = new Instruction { parts = new[] { new Part { text = system ?? "" } } },
                contents = contents.ToArray(),
                generationConfig = new GenerationConfig
                {
                    maxOutputTokens = Mathf.Clamp(maxOutputTokens, 1, 8192),
                    temperature = Mathf.Clamp(temperature, 0f, 2f)
                }
            });
        }

        // Only completed text is suitable for short spoken guide lines. Truncated replies
        // use the caller's fallback instead of displaying an unfinished sentence.
        public static string ParseResponse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            Response response;
            try { response = JsonUtility.FromJson<Response>(json); }
            catch (ArgumentException) { return null; }
            // JsonUtility may allocate a nested serializable object even when its JSON
            // property is absent. The API's nonzero HTTP error code identifies an error.
            if (response == null || (response.error != null && response.error.code != 0) ||
                (response.promptFeedback != null && !string.IsNullOrEmpty(response.promptFeedback.blockReason) &&
                 response.promptFeedback.blockReason != "BLOCK_REASON_UNSPECIFIED") ||
                response.candidates == null || response.candidates.Length == 0) return null;
            var candidate = response.candidates[0];
            if (candidate == null || candidate.finishReason != "STOP" || candidate.content?.parts == null) return null;
            var text = new StringBuilder();
            foreach (var part in candidate.content.parts)
            {
                if (part != null && !part.thought && !string.IsNullOrEmpty(part.text)) text.Append(part.text);
            }
            var reply = text.ToString().Trim();
            return string.IsNullOrEmpty(reply) ? null : reply;
        }

        private static Content CreateContent(string role, string text) =>
            new Content { role = role, parts = new[] { new Part { text = text } } };

        [Serializable] private sealed class Request
        {
            public Instruction systemInstruction;
            public Content[] contents;
            public GenerationConfig generationConfig;
        }
        [Serializable] private sealed class Instruction { public Part[] parts; }
        [Serializable] private sealed class Content { public string role; public Part[] parts; }
        [Serializable] private sealed class Part { public string text; public bool thought; }
        [Serializable] private sealed class GenerationConfig { public int maxOutputTokens; public float temperature; }
        [Serializable] private sealed class Response
        {
            public Candidate[] candidates;
            public Feedback promptFeedback;
            public ApiError error;
        }
        [Serializable] private sealed class Candidate { public Content content; public string finishReason; }
        [Serializable] private sealed class Feedback { public string blockReason; }
        [Serializable] private sealed class ApiError { public int code; }
    }
}
