using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// Renders fixed viewpoints of Japan.unity to PNG files, to check the level without opening the editor.
    /// Batch: Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.Japan.JapanViewCapture.CaptureBatch
    ///        -captureDir &lt;folder&gt; [-captureOnly &lt;name part&gt;] -quit   (no -nographics: rendering needs the GPU)
    /// </summary>
    public static class JapanViewCapture
    {
        private const float G = -1.02f; // ground height at the spawn

        private static readonly (string name, Vector3 position, Vector3 lookAt)[] Views =
        {
            ("01_spawn_north", new Vector3(0.5f, G + 2.4f, -8f), new Vector3(2f, G + 18f, 200f)),
            ("02_spawn_west", new Vector3(-8f, G + 2.4f, 2f), new Vector3(-60f, G + 2f, 5f)),
            ("03_red_bridge", new Vector3(-40f, G + 3f, 18f), new Vector3(-58f, G + 1f, 4f)),
            ("04_town_street", new Vector3(1f, G + 2.2f, 44f), new Vector3(2f, G + 6f, 140f)),
            ("05_market", new Vector3(3f, G + 3f, 100f), new Vector3(24f, G + 2f, 104f)),
            ("06_castle_south", new Vector3(8f, G + 4f, 128f), new Vector3(4f, G + 22f, 228f)),
            ("07_castle_moat", new Vector3(-45f, G + 3f, 160f), new Vector3(0f, G + 14f, 222f)),
            ("08_castle_stair", new Vector3(66f, G + 8f, 206f), new Vector3(40f, G + 12f, 222f)),
            ("09_castle_top", new Vector3(30f, G + 14f, 214f), new Vector3(0f, G + 24f, 228f)),
            ("10_shrine_path", new Vector3(-108f, G + 2.2f, 135f), new Vector3(-150f, G + 12f, 151f)),
            ("11_shrine_path_inside", new Vector3(-133f, G + 7f, 142f), new Vector3(-160f, G + 16f, 155f)),
            ("12_shrine_top", new Vector3(-160f, G + 18f, 150f), new Vector3(-190f, G + 18f, 160f)),
            ("13_fuji_view", new Vector3(-186f, G + 18.5f, 176f), new Vector3(-280f, G + 220f, 1250f)),
            ("14_temple_gate", new Vector3(-128f, G + 3f, -25f), new Vector3(-180f, G + 8f, -30f)),
            ("15_temple_inside", new Vector3(-150f, G + 3f, -15f), new Vector3(-190f, G + 9f, -38f)),
            ("16_zen_garden", new Vector3(-206f, G + 2.4f, -7f), new Vector3(-206f, G - 1f, 6f)),
            ("17_tea_garden", new Vector3(-80f, G + 3f, -120f), new Vector3(-108f, G + 1f, -98f)),
            ("18_bamboo", new Vector3(-150f, G + 2f, -146f), new Vector3(-200f, G + 5f, -146f)),
            ("19_village", new Vector3(8f, G + 4f, -145f), new Vector3(12f, G + 1f, -190f)),
            ("20_paddies", new Vector3(80f, G + 6f, -150f), new Vector3(20f, G, -220f)),
            ("21_harbor", new Vector3(170f, G + 5f, 30f), new Vector3(220f, G, 45f)),
            ("22_bridge_torii", new Vector3(200f, G + 3f, -142f), new Vector3(300f, G + 12f, -155f)),
            ("23_island_stair", new Vector3(250f, G + 5f, -170f), new Vector3(278f, G + 14f, -148f)),
            ("24_arena_entrance", new Vector3(284f, G + 27.4f, -154f), new Vector3(320f, G + 26f, -154f)),
            ("25_arena_inside", new Vector3(325f, G + 28f, -150f), new Vector3(295f, G + 26f, -156f)),
            ("26_aerial", new Vector3(150f, G + 300f, -380f), new Vector3(-20f, G, 30f)),
            ("27_aerial_island", new Vector3(230f, G + 90f, -230f), new Vector3(300f, G + 20f, -150f)),
            ("28_north_from_castle", new Vector3(8f, G + 22f, 246f), new Vector3(0f, G + 4f, 390f)),
            ("29_fire_tower", new Vector3(23f, G + 3.5f, 97f), new Vector3(31f, G + 6.5f, 111f)),
            ("30_fire_tower_far", new Vector3(2f, G + 5f, 92f), new Vector3(31f, G + 6f, 111f)),
        };

        public static void CaptureBatch()
        {
            string dir = Argument("-captureDir") ?? "Logs/JapanCaptures";
            string only = Argument("-captureOnly");
            EditorSceneManager.OpenScene(JapanSceneBuilder.ScenePath);
            Capture(dir, only);
        }

        [MenuItem("Atlas/Japan/Capture Views To Logs")]
        public static void CaptureFromMenu() => Capture("Logs/JapanCaptures", null);

        private static void Capture(string dir, string only)
        {
            Directory.CreateDirectory(dir);
            // Particles do not run in edit mode: advance each system a few seconds so petals, smoke and the storm show.
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                ps.Simulate(Mathf.Min(ps.main.duration, 12f), true, true);
            var go = new GameObject("Capture Camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = 60f;
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = 3000f;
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
                Debug.Log($"[JapanViewCapture] Views saved to {Path.GetFullPath(dir)}");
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
