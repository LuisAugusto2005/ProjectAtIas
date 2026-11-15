using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// Renders fixed viewpoints of Greece.unity to PNG files, to check the blockout without opening the editor.
    /// Batch: Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.Greece.GreeceViewCapture.CaptureBatch
    ///        -captureDir &lt;folder&gt; -quit   (do not pass -nographics: rendering needs the GPU)
    /// </summary>
    public static class GreeceViewCapture
    {
        private const float G = -1.02f; // ground height at the spawn

        private static readonly (string name, Vector3 position, Vector3 lookAt)[] Views =
        {
            ("01_spawn_north", new Vector3(0.5f, G + 2.5f, -6f), new Vector3(0f, G + 14f, 175f)),
            ("02_acropolis_west", new Vector3(-150f, G + 16f, 168f), new Vector3(-45f, G + 14f, 175f)),
            ("03_acropolis_stairs_close", new Vector3(-118f, G + 6f, 150f), new Vector3(-70f, G + 10f, 175f)),
            ("04_acropolis_south", new Vector3(12f, G + 30f, 66f), new Vector3(10f, G + 16f, 165f)),
            ("04b_theater", new Vector3(20f, G + 7f, 78f), new Vector3(20f, G + 9f, 128f)),
            ("05_acropolis_top", new Vector3(-34f, G + 22.2f, 165f), new Vector3(20f, G + 24f, 175f)),
            ("06_acropolis_north", new Vector3(5f, G + 24f, 250f), new Vector3(5f, G + 20f, 180f)),
            ("07_acropolis_east", new Vector3(95f, G + 20f, 170f), new Vector3(0f, G + 20f, 175f)),
            ("08_sparta_acropolis", new Vector3(-80f, G + 12f, -212f), new Vector3(-90f, G + 8f, -250f)),
            ("09_pnyx", new Vector3(-112f, G + 7f, 92f), new Vector3(-115f, G + 3.5f, 122f)),
            ("10_aerial", new Vector3(60f, G + 260f, -260f), new Vector3(-20f, G, 40f)),
            ("11_arena_far", new Vector3(-60f, G + 12f, -20f), new Vector3(-262f, G + 25f, -30f)),
            ("12_arena_stairs", new Vector3(-135f, G + 12f, -55f), new Vector3(-200f, G + 17f, -30f)),
            ("12b_arena_stairs_side", new Vector3(-160f, G + 26f, 12f), new Vector3(-200f, G + 17f, -30f)),
            ("12c_arena_entrance", new Vector3(-166f, G + 2.2f, -40f), new Vector3(-185f, G + 4f, -33f)),
            ("13_arena_top", new Vector3(-220f, G + 38.2f, -21.7f), new Vector3(-280f, G + 37.5f, -30f)),
            ("13b_arena_inside", new Vector3(-282f, G + 39f, -24f), new Vector3(-238f, G + 39f, -30f)),
            ("14_arena_aerial", new Vector3(-170f, G + 110f, -110f), new Vector3(-245f, G + 25f, -30f)),
        };

        public static void CaptureBatch()
        {
            string dir = Argument("-captureDir") ?? "Logs/GreeceCaptures";
            string only = Argument("-captureOnly");
            EditorSceneManager.OpenScene(GreeceSceneBuilder.ScenePath);
            Capture(dir, only);
        }

        [MenuItem("Atlas/Greece/Capture Views To Logs")]
        public static void CaptureFromMenu() => Capture("Logs/GreeceCaptures", null);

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
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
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
                Debug.Log($"[GreeceViewCapture] Views saved to {Path.GetFullPath(dir)}");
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
