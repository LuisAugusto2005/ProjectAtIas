using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// Renders fixed viewpoints of Brazil.unity to PNG files, to check the level without opening the editor.
    /// Batch: Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.Brazil.BrazilViewCapture.CaptureBatch
    ///        -captureDir &lt;folder&gt; [-captureOnly &lt;part of a view name&gt;] -quit   (no -nographics: rendering needs the GPU)
    /// </summary>
    public static class BrazilViewCapture
    {
        private const float G = -1.02f; // ground height at the spawn

        private static readonly (string name, Vector3 position, Vector3 lookAt)[] Views =
        {
            ("01_spawn_north", new Vector3(0.5f, G + 2.5f, -6f), new Vector3(0f, G + 5f, 100f)),
            ("02_spawn_southeast", new Vector3(0f, G + 2.5f, 2f), new Vector3(60f, G + 4f, -45f)),
            ("03_village_gate", new Vector3(0f, G + 3f, 28f), new Vector3(0f, G + 4f, 90f)),
            ("04_village_plaza", new Vector3(-14f, G + 3f, 90f), new Vector3(10f, G + 3f, 118f)),
            ("05_village_aerial", new Vector3(45f, G + 60f, 40f), new Vector3(0f, G, 105f)),
            ("06_malocas", new Vector3(10f, G + 2.5f, 112f), new Vector3(-26f, G + 3f, 132f)),
            ("07_artisan", new Vector3(-17f, G + 2.5f, 107f), new Vector3(-25f, G + 1f, 114f)),
            ("08_shaman", new Vector3(3f, G + 2.5f, 120f), new Vector3(0f, G + 2f, 132f)),
            ("09_roca", new Vector3(64f, G + 4f, 92f), new Vector3(100f, G + 1f, 110f)),
            ("10_flour_house", new Vector3(69f, G + 2.5f, 111f), new Vector3(78f, G + 1.5f, 120f)),
            ("11_canoe_landing", new Vector3(-62f, G + 3f, 104f), new Vector3(-84f, G, 108f)),
            ("12_river_north", new Vector3(-72f, G + 4f, 140f), new Vector3(-110f, G + 8f, 220f)),
            ("13_waterfall", new Vector3(-116f, G + 4f, 212f), new Vector3(-134f, G + 14f, 244f)),
            ("14_lagoon", new Vector3(-60f, G + 4f, -42f), new Vector3(-112f, G, -62f)),
            ("15_fishing_camp", new Vector3(-69f, G + 2.5f, -47f), new Vector3(-80f, G + 1f, -55f)),
            ("16_log_bridge", new Vector3(-66f, G + 3f, 33f), new Vector3(-100f, G + 1f, 40f)),
            ("17_lookout_view", new Vector3(-176f, G + 34f, 18f), new Vector3(0f, G + 8f, 60f)),
            ("18_pedra", new Vector3(-92f, G + 5f, 4f), new Vector3(-178f, G + 20f, 18f)),
            ("19_grove", new Vector3(38f, G + 3f, -30f), new Vector3(58f, G + 3f, -48f)),
            ("20_forest_trail", new Vector3(-40f, G + 2.2f, 12f), new Vector3(-66f, G + 2f, 30f)),
            ("21_forest_deep", new Vector3(-46f, G + 1.8f, -33f), new Vector3(-30f, G + 6f, -62f)),
            ("22_crater_rim", new Vector3(128f, G + 3.5f, -74.5f), new Vector3(128f, G - 18f, -112f)),
            ("23_crater_aerial", new Vector3(178f, G + 70f, -58f), new Vector3(128f, G - 20f, -112f)),
            ("24_crater_ramp", new Vector3(131f, G + 2f, -78.5f), new Vector3(160f, G - 8f, -100f)),
            ("25_crater_floor", new Vector3(106f, G - 24.4f, -108f), new Vector3(128f, G - 21f, -112f)),
            ("26_crater_sky", new Vector3(118f, G - 24f, -128f), new Vector3(148f, G + 50f, -78f)),
            ("27_aerial", new Vector3(60f, G + 300f, -320f), new Vector3(0f, G, 20f)),
            ("28_map_from_above", new Vector3(0f, G + 620f, -1f), new Vector3(0f, G, 0f)),
            ("29_village_top", new Vector3(0f, G + 130f, 104f), new Vector3(0f, G, 105f)),
        };

        public static void CaptureBatch()
        {
            string dir = Argument("-captureDir") ?? "Logs/BrazilCaptures";
            string only = Argument("-captureOnly");
            EditorSceneManager.OpenScene(BrazilSceneBuilder.ScenePath);
            Capture(dir, only);
        }

        [MenuItem("Atlas/Brazil/Capture Views To Logs")]
        public static void CaptureFromMenu() => Capture("Logs/BrazilCaptures", null);

        private static void Capture(string dir, string only)
        {
            Directory.CreateDirectory(dir);
            var go = new GameObject("Capture Camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = 60f;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = 2000f;
                camera.clearFlags = CameraClearFlags.Skybox;
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.requiresDepthTexture = true;
                var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                camera.targetTexture = target;
                var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                foreach (var view in Views)
                {
                    if (!string.IsNullOrEmpty(only) && !view.name.Contains(only)) continue;
                    go.transform.position = view.position;
                    go.transform.LookAt(view.lookAt);
                    camera.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    image.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, view.name + ".png"), image.EncodeToPNG());
                }
                camera.targetTexture = null;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
                Debug.Log($"[BrazilViewCapture] Views saved to {Path.GetFullPath(dir)}");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
