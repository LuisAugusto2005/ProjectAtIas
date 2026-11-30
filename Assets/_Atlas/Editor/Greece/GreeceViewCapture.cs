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
            ("01_spawn_north", new Vector3(0.5f, G + 2.5f, -6f), new Vector3(10f, G + 14f, 170f)),
            ("02_spawn_west", new Vector3(0.5f, G + 2.5f, 2f), new Vector3(-110f, G + 2f, -10f)),
            ("03_spawn_east", new Vector3(0f, G + 3f, -2f), new Vector3(186f, G + 20f, -6f)),
            ("04_spawn_south", new Vector3(0.5f, G + 3f, 4f), new Vector3(0f, G + 5f, -170f)),
            ("05_south_gate", new Vector3(2f, G + 3f, 46f), new Vector3(2f, G + 6f, 96f)),
            ("06_city_street", new Vector3(34f, G + 2.5f, 94f), new Vector3(94f, G + 3f, 140f)),
            ("07_acropolis_west", new Vector3(-84f, G + 14f, 150f), new Vector3(-20f, G + 14f, 170f)),
            ("08_acropolis_stair", new Vector3(-74f, G + 4f, 162f), new Vector3(-30f, G + 12f, 170f)),
            ("09_acropolis_top", new Vector3(-14f, G + 18.2f, 165f), new Vector3(40f, G + 20f, 170f)),
            ("10_parthenon", new Vector3(66f, G + 19f, 146f), new Vector3(30f, G + 19f, 166f)),
            ("11_theater", new Vector3(36f, G + 3f, 108f), new Vector3(46f, G + 5f, 132f)),
            ("12_agora", new Vector3(-10f, G + 4f, 204f), new Vector3(-45f, G + 3f, 228f)),
            ("13_pnyx", new Vector3(-40f, G + 6f, 98f), new Vector3(-40f, G + 4f, 130f)),
            ("14_city_aerial", new Vector3(70f, G + 90f, 50f), new Vector3(0f, G, 170f)),
            ("15_long_walls", new Vector3(-36f, G + 10f, 72f), new Vector3(-90f, G + 3f, 30f)),
            ("16_piraeus", new Vector3(-78f, G + 12f, -24f), new Vector3(-130f, G, -14f)),
            ("17_harbor_quay", new Vector3(-113f, G + 2.5f, 6f), new Vector3(-118f, G + 1f, -30f)),
            ("18_ship_sheds", new Vector3(-100f, G + 5f, -28f), new Vector3(-125f, G, -46f)),
            ("19_olive_groves", new Vector3(18f, G + 2f, 20f), new Vector3(40f, G + 2f, 60f)),
            ("20_vineyard", new Vector3(57f, G + 2.5f, 17f), new Vector3(80f, G + 1f, 40f)),
            ("21_wheat", new Vector3(-22f, G + 2.5f, -58f), new Vector3(-50f, G + 1f, -66f)),
            ("22_sparta_road", new Vector3(2f, G + 3f, -78f), new Vector3(10f, G + 4f, -170f)),
            ("23_agoge", new Vector3(16f, G + 5f, -126f), new Vector3(-20f, G + 1f, -146f)),
            ("24_sparta_square", new Vector3(26f, G + 3f, -164f), new Vector3(8f, G + 2f, -182f)),
            ("25_sparta_acropolis", new Vector3(-18f, G + 10f, -174f), new Vector3(-52f, G + 8f, -196f)),
            ("26_artemis", new Vector3(72f, G + 4f, -148f), new Vector3(60f, G + 3f, -172f)),
            ("27_village", new Vector3(-38f, G + 5f, -88f), new Vector3(-60f, G + 2f, -96f)),
            ("28_arena_far", new Vector3(40f, G + 10f, -10f), new Vector3(186f, G + 16f, -6f)),
            ("29_arena_stair", new Vector3(62f, G + 6f, -24f), new Vector3(110f, G + 12f, -6f)),
            ("30_arena_top", new Vector3(146f, G + 25.6f, -6f), new Vector3(200f, G + 25f, -6f)),
            ("31_arena_inside", new Vector3(206f, G + 26f, -6f), new Vector3(160f, G + 26f, -4f)),
            ("32_aerial", new Vector3(60f, G + 260f, -260f), new Vector3(-20f, G, 20f)),
            ("33_map_from_above", new Vector3(0f, G + 560f, -1f), new Vector3(0f, G, 0f)),
            ("34_taygetus", new Vector3(-60f, G + 4f, -118f), new Vector3(-200f, G + 50f, -180f)),
            ("35_coast_north", new Vector3(-118f, G + 4f, 118f), new Vector3(-140f, G + 4f, 220f)),
            ("36_crossroads_fountain", new Vector3(-6f, G + 2.5f, 3f), new Vector3(-16f, G + 2f, 13f)),
            ("37_east_athens", new Vector3(132f, G + 12f, 118f), new Vector3(40f, G + 12f, 170f)),
            ("38_eurotas", new Vector3(112f, G + 6f, -148f), new Vector3(90f, G + 2f, -200f)),
            // The narrative's props (GreeceNarrativeSetup), at the positions its log prints.
            ("n1_herm", new Vector3(10f, G + 2.2f, 0f), new Vector3(5.5f, G + 1f, 4.5f)),
            ("n2_ostraka_urn", new Vector3(-34f, G + 2.5f, 213f), new Vector3(-39f, 0f, 219f)),
            ("n3_weapon_rack", new Vector3(14f, 2f, -131f), new Vector3(9f, 0.5f, -137f)),
            ("n4_symbols_basket", new Vector3(5f, 17.2f, 161f), new Vector3(0.5f, 15.7f, 166f)),
            ("n5_athena_altar", new Vector3(46f, 16.5f, 175f), new Vector3(52f, 15.3f, 181f)),
            ("n6_truce_stone_stair", new Vector3(66f, 2.5f, -16f), new Vector3(80f, 3f, -7f)),
            ("n7_fallen_column", new Vector3(156f, 25.5f, 7f), new Vector3(163f, 24f, 1f)),
            ("n8_storm_from_crossroads", new Vector3(2f, G + 2f, -2f), new Vector3(190f, 40f, -6f)),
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
