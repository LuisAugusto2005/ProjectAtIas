using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Atlas.Gemini;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class NavigatorGeminiIntegrationTests
{
    private string previousEnvironmentKey;
    private byte[] previousLocalSettings;
    private bool hadLocalSettings;
    private PointOfInterestData testPoint;
    private NavigatorBrain brain;
    private SpeechBubble bubble;
    private TMP_Text label;
    private PlayerController player;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousEnvironmentKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        hadLocalSettings = File.Exists(GeminiSettings.LocalPath);
        if (hadLocalSettings) previousLocalSettings = File.ReadAllBytes(GeminiSettings.LocalPath);
        Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);
        GeminiSettings.Save(new GeminiSettings());
        yield return SceneManager.LoadSceneAsync("POIScene");
        brain = Object.FindFirstObjectByType<NavigatorBrain>();
        bubble = Object.FindFirstObjectByType<SpeechBubble>();
        player = Object.FindFirstObjectByType<PlayerController>();
        Assert.NotNull(brain);
        Assert.NotNull(bubble);
        Assert.NotNull(player);
        label = bubble.Label;
        SetField(bubble, "charsPerSecond", 10000f);
        SetField(bubble, "fadeSpeed", 1000f);
        SetField(bubble, "holdRange", new Vector2(0.05f, 0.05f));
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!player.enabled && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(player.enabled, "The imported intro must release exploration control.");
        testPoint = ScriptableObject.CreateInstance<PointOfInterestData>();
        testPoint.id = "integration-test-point";
        testPoint.facts = "This location is used to verify point of interest narration.";
        testPoint.fallbackText = "Authored point of interest fallback.";
        testPoint.onlyOnce = false;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (brain != null) brain.enabled = false;
        if (testPoint != null) Object.Destroy(testPoint);
        if (GeminiService.Instance != null) Object.Destroy(GeminiService.Instance.gameObject);
        Environment.SetEnvironmentVariable("GEMINI_API_KEY", previousEnvironmentKey);
        if (hadLocalSettings) File.WriteAllBytes(GeminiSettings.LocalPath, previousLocalSettings);
        else if (File.Exists(GeminiSettings.LocalPath)) File.Delete(GeminiSettings.LocalPath);
        yield return null;
    }

    [UnityTest]
    public IEnumerator DirectSceneEntryCreatesOneServiceAndLoadsNavigatorVisuals()
    {
        Assert.NotNull(GeminiService.Instance);
        Assert.AreSame(GeminiService.Instance, GeminiService.EnsureInstance());
        Assert.AreEqual(1, Object.FindObjectsByType<GeminiService>(FindObjectsSortMode.None).Length);
        Assert.NotNull(Object.FindFirstObjectByType<NavigatorFollower>());
        Assert.Greater(brain.GetComponentsInChildren<Renderer>().Length, 0, "Navigator model must be present.");
        Assert.NotNull(bubble.GetComponentInChildren<NavigatorBubbleGraphic>(true), "The Navigator bubble panel must be built.");
        Assert.NotNull(bubble.Label, "The Navigator bubble must have its text label wired.");
        Assert.AreEqual(RenderMode.ScreenSpaceOverlay, bubble.GetComponent<Canvas>().renderMode);
        Assert.AreEqual("Player", player.tag);
        Assert.IsFalse(GeminiService.Instance.IsConfigured);
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                Assert.NotNull(behaviour, "An imported scene contains a missing script.");
        yield return null;
    }

    [UnityTest]
    public IEnumerator MissingKeyUsesFallbackAndDoesNotLockExploration()
    {
        brain.OnPointOfInterestEntered(testPoint);
        yield return WaitForFallback();
        Assert.IsFalse(player.IsDialogueActive);
        Assert.IsFalse(Object.FindFirstObjectByType<ThirdPersonCameraController>().IsDialogueActive);
        Assert.IsTrue(player.enabled);
    }

    [UnityTest]
    public IEnumerator EnteringPoiTriggerShowsFallbackNarration()
    {
        var trigger = Object.FindFirstObjectByType<PointOfInterestTrigger>();
        Assert.NotNull(trigger);
        SetField(trigger, "data", testPoint);
        var bounds = trigger.GetComponent<Collider>().bounds;
        player.Controller.enabled = false;
        player.transform.position = bounds.center - Vector3.up * player.Controller.center.y;
        player.Controller.enabled = true;
        Physics.SyncTransforms();
        player.Controller.Move(Vector3.right * 0.01f);
        yield return WaitForFallback();
        Assert.IsFalse(player.IsDialogueActive);
    }

    private IEnumerator WaitForFallback()
    {
        float deadline = Time.realtimeSinceStartup + 4f;
        while ((label.text != testPoint.fallbackText || label.maxVisibleCharacters < 1) &&
            Time.realtimeSinceStartup < deadline) yield return null;
        Assert.AreEqual(testPoint.fallbackText, label.text);
        Assert.Greater(label.maxVisibleCharacters, 0);
    }

    private static void SetField(object target, string name, object value) =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
}
