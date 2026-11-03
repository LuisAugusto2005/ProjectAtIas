using System;
using System.IO;
using Atlas.Gemini;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Atlas.Tests
{
    // Unity's bundled NUnit runner executes these synchronous EditMode tests serially.
    // Avoid newer NUnit attributes that are not available in this Unity version.
    public sealed class GeminiSettingsTests
    {
        private byte[] originalSettings;
        private string originalEnvironmentKey;
        private bool settingsExisted;

        [SetUp]
        public void PreserveUserConfiguration()
        {
            originalEnvironmentKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            settingsExisted = File.Exists(GeminiSettings.LocalPath);
            originalSettings = settingsExisted ? File.ReadAllBytes(GeminiSettings.LocalPath) : null;
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
        }

        [TearDown]
        public void RestoreUserConfiguration()
        {
            try
            {
                if (settingsExisted) File.WriteAllBytes(GeminiSettings.LocalPath, originalSettings);
                else if (File.Exists(GeminiSettings.LocalPath)) File.Delete(GeminiSettings.LocalPath);
            }
            finally { Environment.SetEnvironmentVariable("GEMINI_API_KEY", originalEnvironmentKey); }
        }

        [Test]
        public void EnvironmentKeyWinsWithoutReplacingLocalEditorKey()
        {
            GeminiSettings.Save(new GeminiSettings { apiKey = "local-test-secret", model = "test-model" });
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", "environment-test-secret");
            Assert.That(GeminiSettings.Load().apiKey, Is.EqualTo("environment-test-secret"));
            Assert.That(GeminiSettings.Load().model, Is.EqualTo("test-model"));
            Assert.That(GeminiSettings.LoadLocal().apiKey, Is.EqualTo("local-test-secret"));
        }

        [Test]
        public void BlankEnvironmentKeyUsesLocalKeyAndEmptyModelUsesDefault()
        {
            GeminiSettings.Save(new GeminiSettings { apiKey = " local-test-secret ", model = " " });
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", " ");
            var settings = GeminiSettings.Load();
            Assert.That(settings.apiKey, Is.EqualTo("local-test-secret"));
            Assert.That(settings.model, Is.EqualTo(GeminiService.DefaultModel));
        }

        [Test]
        public void MalformedLocalFileDoesNotThrowOrExposeItsContents()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GeminiSettings.LocalPath));
            File.WriteAllText(GeminiSettings.LocalPath, "invalid private settings");
            Assert.That(GeminiSettings.Load().apiKey, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase("{}")]
        [TestCase("{\"apiKey\":null,\"model\":null}")]
        public void MissingOrNullSettingsPropertiesUseSafeDefaults(string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GeminiSettings.LocalPath));
            File.WriteAllText(GeminiSettings.LocalPath, json);
            var settings = GeminiSettings.Load();
            Assert.That(settings.apiKey, Is.Empty);
            Assert.That(settings.model, Is.EqualTo(GeminiService.DefaultModel));
        }

        [Test]
        public void MissingKeyCompletesImmediatelyWithNullAndNoLogs()
        {
            GeminiSettings.Save(new GeminiSettings());
            var service = new GameObject("GeminiMissingKeyTest").AddComponent<GeminiService>();
            try
            {
                string reply = "not completed";
                var called = false;
                var routine = service.Chat("private system", "private user", value => { reply = value; called = true; });
                Assert.That(service.IsConfigured, Is.False);
                // An HTTP operation would require the coroutine to yield at least once.
                Assert.That(routine.MoveNext(), Is.False);
                Assert.That(called, Is.True);
                Assert.That(reply, Is.Null);
                LogAssert.NoUnexpectedReceived();
            }
            finally { UnityEngine.Object.DestroyImmediate(service.gameObject); }
        }

        [Test]
        public void SettingsChangesAreLoadedForTheNextRequest()
        {
            GeminiSettings.Save(new GeminiSettings());
            var service = new GameObject("GeminiReloadTest").AddComponent<GeminiService>();
            try
            {
                Assert.That(service.IsConfigured, Is.False);
                GeminiSettings.Save(new GeminiSettings { apiKey = "reload-test-secret" });
                Assert.That(service.IsConfigured, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(service.gameObject); }
        }

        [Test]
        public void SettingsChangedEventObservesSavedFileAndInvalidSaveDoesNotNotify()
        {
            var notificationCount = 0;
            string observedKey = null;
            string observedModel = null;
            Action onChanged = () =>
            {
                notificationCount++;
                var local = GeminiSettings.LoadLocal();
                observedKey = local.apiKey;
                observedModel = local.model;
            };
            GeminiSettings.Changed += onChanged;
            try
            {
                Assert.Throws<ArgumentNullException>(() => GeminiSettings.Save(null));
                Assert.That(notificationCount, Is.Zero);
                GeminiSettings.Save(new GeminiSettings { apiKey = "event-test-secret", model = "event-test-model" });
                Assert.That(notificationCount, Is.EqualTo(1));
                Assert.That(observedKey, Is.EqualTo("event-test-secret"));
                Assert.That(observedModel, Is.EqualTo("event-test-model"));
            }
            finally { GeminiSettings.Changed -= onChanged; }
        }
    }
}
