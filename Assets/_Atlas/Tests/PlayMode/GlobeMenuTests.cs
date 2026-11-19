using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The globe menu scripts live in Assembly-CSharp, which test assemblies cannot reference, so they are driven by name.
public class GlobeMenuTests
{
    private const string CaptureDir = "Logs/GlobeMenu";

    [UnityTest]
    public IEnumerator MenuScene_FocusesEveryRegion_AndOnlyBrazilIsLocked()
    {
        SceneManager.LoadScene("SampleScene");
        yield return null;
        yield return null;

        Assert.IsFalse(SceneManager.GetActiveScene().GetRootGameObjects().Any(go => go.name == "Canvas"),
            "the old scene-authored region panel should have been removed by Atlas > Globe Menu > Setup Regions");

        var selector = (MonoBehaviour)Object.FindFirstObjectByType(Type("RegionSelector"));
        var regions = (Component[])Property(selector, "Regions");
        CollectionAssert.AreEquivalent(new[] { "Brasil", "Grécia Antiga", "Mesopotâmia", "Japão Feudal" },
            regions.Select(r => (string)Field(r, "regionName")));
        foreach (var region in regions)
            Assert.AreEqual((string)Field(region, "regionName") != "Brasil", (bool)Property(region, "CanEnter"), Field(region, "regionName").ToString());

        var camera = (Camera)Field(selector, "mainCamera"); // RegionSelector.Start already fell back to Camera.main
        var texture = new RenderTexture(1920, 1080, 24);
        var canvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c => c.name == "Globe Menu UI");
        camera.targetTexture = texture;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; // overlay canvases never reach a camera's render texture
        canvas.worldCamera = camera;
        canvas.planeDistance = camera.nearClipPlane + 0.05f;
        Directory.CreateDirectory(CaptureDir);

        yield return new WaitForSeconds(1f);
        yield return Capture(texture, "00_overview");

        foreach (var region in regions)
        {
            Invoke(selector, "FocusOnRegion", region);
            float timeout = Time.time + 4f;
            while (!(bool)Property(selector, "IsFocused") && Time.time < timeout) yield return null;
            Assert.IsTrue((bool)Property(selector, "IsFocused"), $"camera never settled on {Field(region, "regionName")}");
            Assert.AreSame(region, Property(selector, "CurrentRegion"));

            yield return new WaitForSeconds(0.4f); // card fade-in
            yield return Capture(texture, region.gameObject.name);
        }

        camera.targetTexture = null;
        Object.Destroy(texture);
    }

    private static IEnumerator Capture(RenderTexture texture, string name)
    {
        yield return null; // the camera rendered into the texture last frame (WaitForEndOfFrame never resumes in batch mode)
        var previous = RenderTexture.active;
        RenderTexture.active = texture;
        var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
        image.Apply();
        RenderTexture.active = previous;
        File.WriteAllBytes(Path.Combine(CaptureDir, name + ".png"), image.EncodeToPNG());
        Object.Destroy(image);
    }

    private static Type Type(string name) => System.Type.GetType(name + ", Assembly-CSharp", true);
    private static object Field(object target, string name) => target.GetType().GetField(name).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name).GetValue(target);
    private static void Invoke(object target, string name, params object[] args) => target.GetType().GetMethod(name).Invoke(target, args);
}
