using Atlas.Gemini;
using NUnit.Framework;

namespace Atlas.Tests
{
    public sealed class GeminiRetryTests
    {
        [TestCase(429L, true)]
        [TestCase(500L, true)]
        [TestCase(503L, true)]
        [TestCase(400L, false)]
        [TestCase(403L, false)]
        [TestCase(404L, false)]
        [TestCase(0L, false)]
        public void OnlyRateLimitsAndServerErrorsAreRetried(long code, bool retry) =>
            Assert.AreEqual(retry, GeminiRetry.ShouldRetry(code));

        [Test]
        public void BackoffDoublesFromHalfASecond_AndNeverPassesTheCap()
        {
            Assert.AreEqual(0.5f, GeminiRetry.DelaySeconds(2, 0f), 1e-4f);
            Assert.AreEqual(1f, GeminiRetry.DelaySeconds(3, 0f), 1e-4f);
            Assert.AreEqual(GeminiRetry.MaxBackoffSeconds, GeminiRetry.DelaySeconds(10, 0f), 1e-4f);
        }

        [Test]
        public void RetryAfterIsHonoured_UpToTheCap()
        {
            Assert.AreEqual(2f, GeminiRetry.DelaySeconds(2, 2f), 1e-4f);
            Assert.AreEqual(GeminiRetry.MaxBackoffSeconds, GeminiRetry.DelaySeconds(2, 30f), 1e-4f);
        }

        [TestCase("3", 3f)]
        [TestCase("1.5", 1.5f)]
        [TestCase("Wed, 21 Oct 2026 07:28:00 GMT", 0f)]
        [TestCase("", 0f)]
        [TestCase(null, 0f)]
        [TestCase("-4", 0f)]
        public void RetryAfterHeaderParsing(string header, float seconds) =>
            Assert.AreEqual(seconds, GeminiRetry.ParseRetryAfter(header), 1e-4f);

    }
}
