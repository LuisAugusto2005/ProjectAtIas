using System;

namespace Atlas.Gemini
{
    /// <summary>What happened to the last chat request. The pause chat shows "sem conexão" for <see cref="Offline"/>.</summary>
    public enum GeminiStatus { Unknown, Ok, NotConfigured, Offline }

    /// <summary>Retry policy for Gemini requests: pure decisions, so they are testable without a network.</summary>
    public static class GeminiRetry
    {
        public const int MaxAttempts = 3;
        public const float MaxBackoffSeconds = 4f;
        public const float CooldownSeconds = 60f;

        /// <summary>Only rate limits (429) and server errors (5xx) are worth another try; a 400 or 403 will not improve.</summary>
        public static bool ShouldRetry(long httpCode) => httpCode == 429 || (httpCode >= 500 && httpCode < 600);

        /// <summary>
        /// Wait before attempt <paramref name="attempt"/> (2 = the first retry): the server's Retry-After when it
        /// sent one, else 0.5 s doubling; never above <see cref="MaxBackoffSeconds"/>, because the player is waiting.
        /// </summary>
        public static float DelaySeconds(int attempt, float retryAfterSeconds)
        {
            float wait = retryAfterSeconds > 0f ? retryAfterSeconds : 0.5f * (float)Math.Pow(2, Math.Max(0, attempt - 2));
            return Math.Min(MaxBackoffSeconds, wait);
        }

        /// <summary>Parses a Retry-After header given in seconds; 0 when absent or in the HTTP-date form.</summary>
        public static float ParseRetryAfter(string header) =>
            float.TryParse(header, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s) && s > 0f ? s : 0f;
    }
}
