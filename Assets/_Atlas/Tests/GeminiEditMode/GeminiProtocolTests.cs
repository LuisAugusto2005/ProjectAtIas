using System;
using Atlas.Gemini;
using NUnit.Framework;
using UnityEngine;

namespace Atlas.Tests
{
    public sealed class GeminiProtocolTests
    {
        [Test]
        public void RequestKeepsSystemSeparateAndPreservesHistoryOrderAndEscaping()
        {
            var json = GeminiProtocol.BuildRequest("Guide \"voice\"\nLine", "Next?", new[]
            {
                new GeminiMessage("user", "First question"),
                new GeminiMessage("model", "First answer")
            }, 512, 0.6f);
            var request = JsonUtility.FromJson<Request>(json);
            Assert.That(request.systemInstruction.parts[0].text, Is.EqualTo("Guide \"voice\"\nLine"));
            Assert.That(request.contents.Length, Is.EqualTo(3));
            Assert.That(request.contents[0].role, Is.EqualTo("user"));
            Assert.That(request.contents[0].parts[0].text, Is.EqualTo("First question"));
            Assert.That(request.contents[1].role, Is.EqualTo("model"));
            Assert.That(request.contents[1].parts[0].text, Is.EqualTo("First answer"));
            Assert.That(request.contents[2].role, Is.EqualTo("user"));
            Assert.That(request.contents[2].parts[0].text, Is.EqualTo("Next?"));
            Assert.That(request.generationConfig.maxOutputTokens, Is.EqualTo(512));
            Assert.That(request.generationConfig.temperature, Is.EqualTo(0.6f));
            Assert.That(json, Does.Not.Contain("apiKey"));
        }

        [Test]
        public void RequestRejectsSystemRoleInHistory()
        {
            Assert.Throws<ArgumentException>(() => GeminiProtocol.BuildRequest("Guide", "Question", new[]
            { new GeminiMessage("system", "Invalid history") }, 512, 0.6f));
        }

        [Test]
        public void RequestRejectsEmptyUserMessage()
        {
            Assert.Throws<ArgumentException>(() => GeminiProtocol.BuildRequest("Guide", " ", null, 512, 0.6f));
        }

        [Test]
        public void ResponseConcatenatesVisiblePartsAndSkipsThoughts()
        {
            var json = "{\"candidates\":[{\"finishReason\":\"STOP\",\"content\":{\"parts\":[{\"text\":\"Hidden reasoning\",\"thought\":true},{\"text\":\" Welcome \"},{\"text\":\"traveler! \"}]}}]}";
            Assert.That(GeminiProtocol.ParseResponse(json), Is.EqualTo("Welcome traveler!"));
        }

        [TestCase("SAFETY")]
        [TestCase("RECITATION")]
        [TestCase("MAX_TOKENS")]
        [TestCase("PROHIBITED_CONTENT")]
        [TestCase("OTHER")]
        public void UnfinishedOrBlockedCandidateUsesFallback(string reason)
        {
            var json = "{\"candidates\":[{\"finishReason\":\"" + reason + "\",\"content\":{\"parts\":[{\"text\":\"Partial text\"}]}}]}";
            Assert.That(GeminiProtocol.ParseResponse(json), Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("invalid json")]
        [TestCase("{}")]
        [TestCase("{\"candidates\":[]}")]
        [TestCase("{\"candidates\":[{\"finishReason\":\"STOP\",\"content\":{\"parts\":[{\"text\":\" \"}]}}]}")]
        [TestCase("{\"candidates\":[{\"finishReason\":\"STOP\",\"content\":{\"parts\":[{\"text\":\"Private thought\",\"thought\":true}]}}]}")]
        [TestCase("{\"error\":{\"code\":429}}")]
        [TestCase("{\"promptFeedback\":{\"blockReason\":\"SAFETY\"}}")]
        public void MissingMalformedOrEmptyResponseUsesFallback(string json)
        {
            Assert.That(GeminiProtocol.ParseResponse(json), Is.Null);
        }

        [Test]
        public void PromptBlockOverridesCandidateText()
        {
            var json = "{\"promptFeedback\":{\"blockReason\":\"SAFETY\"},\"candidates\":[{\"finishReason\":\"STOP\",\"content\":{\"parts\":[{\"text\":\"Must not display\"}]}}]}";
            Assert.That(GeminiProtocol.ParseResponse(json), Is.Null);
        }

        [Test]
        public void ApiErrorCodeOverridesCandidateText()
        {
            var json = "{\"error\":{\"code\":403},\"candidates\":[{\"finishReason\":\"STOP\",\"content\":{\"parts\":[{\"text\":\"Must not display\"}]}}]}";
            Assert.That(GeminiProtocol.ParseResponse(json), Is.Null);
        }

        [Serializable] private sealed class Request
        {
            public Instruction systemInstruction;
            public Content[] contents;
            public GenerationConfig generationConfig;
        }
        [Serializable] private sealed class Instruction { public Part[] parts; }
        [Serializable] private sealed class Content { public string role; public Part[] parts; }
        [Serializable] private sealed class Part { public string text; }
        [Serializable] private sealed class GenerationConfig { public int maxOutputTokens; public float temperature; }
    }
}
