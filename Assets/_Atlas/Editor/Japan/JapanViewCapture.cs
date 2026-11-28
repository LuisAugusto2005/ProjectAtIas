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
            ("02_spawn_west", new Vector3(-8f, G + 2.4f, 2f), new Vector3(-60f, G + 2f, 8f)),
            ("03_red_bridge", new Vector3(-40f, G + 3f, 18f), new Vector3(-62f, G + 1f, 8f)),
            ("04_town_street", new Vector3(1f, G + 2.2f, 24f), new Vector3(2f, G + 6f, 110f)),
            ("05_market", new Vector3(3f, G + 3f, 28f), new Vector3(22f, G + 2f, 38f)),
            ("06_castle_south", new Vector3(8f, G + 4f, 80f), new Vector3(2f, G + 20f, 150f)),
            ("07_castle_moat", new Vector3(-75f, G + 3f, 110f), new Vector3(0f, G + 14f, 150f)),
            ("08_castle_stair", new Vector3(62f, G + 8f, 140f), new Vector3(30f, G + 12f, 150f)),
            ("09_castle_top", new Vector3(20f, G + 14f, 140f), new Vector3(-5f, G + 24f, 155f)),
            ("10_shrine_path", new Vector3(68f, G + 2.2f, 125f), new Vector3(110f, G + 12f, 146f)),
            ("11_shrine_path_inside", new Vector3(95f, G + 7f, 138f), new Vector3(122f, G + 16f, 150f)),
            ("12_shrine_top", new Vector3(112f, G + 18f, 148f), new Vector3(150f, G + 18f, 146f)),
            ("13_fuji_view", new Vector3(121f, G + 18.5f, 170f), new Vector3(-312f, G + 220f, 1234f)),
            ("14_temple_gate", new Vector3(-88f, G + 3f, 100f), new Vector3(-140f, G + 8f, 105f)),
            ("15_temple_inside", new Vector3(-110f, G + 3f, 95f), new Vector3(-155f, G + 9f, 88f)),
            ("16_zen_garden", new Vector3(-157f, G + 2.4f, 117.5f), new Vector3(-157f, G - 1f, 130f)),
            ("17_tea_garden", new Vector3(70f, G + 3f, 64f), new Vector3(100f, G + 1f, 46f)),
            ("18_bamboo", new Vector3(132f, G + 2f, 66f), new Vector3(186f, G + 5f, 57f)),
            ("19_village", new Vector3(-96f, G + 9f, -96f), new Vector3(-135f, G, -50f)),
            ("20_paddies", new Vector3(-80f, G + 7f, -96f), new Vector3(-150f, G, -100f)),
            ("21_harbor", new Vector3(124f, G + 5f, -20f), new Vector3(124f, G, -70f)),
            ("22_bridge_torii", new Vector3(65f, G + 3f, -182f), new Vector3(165f, G + 12f, -195f)),
            ("23_island_stair", new Vector3(115f, G + 5f, -210f), new Vector3(143f, G + 14f, -188f)),
            ("24_arena_entrance", new Vector3(149f, G + 27.4f, -194f), new Vector3(185f, G + 26f, -194f)),
            ("25_arena_inside", new Vector3(190f, G + 28f, -190f), new Vector3(160f, G + 26f, -196f)),
            ("26_aerial", new Vector3(120f, G + 260f, -330f), new Vector3(-10f, G, 20f)),
            ("27_aerial_island", new Vector3(95f, G + 90f, -270f), new Vector3(165f, G + 20f, -190f)),
            ("28_north_from_castle", new Vector3(5f, G + 22f, 172f), new Vector3(0f, G + 30f, 280f)),
            ("29_fire_tower", new Vector3(24f, G + 3.5f, 32f), new Vector3(32f, G + 6.5f, 46f)),
            ("30_fire_tower_far", new Vector3(3f, G + 5f, 27f), new Vector3(32f, G + 6f, 46f)),
            ("31_map_from_above", new Vector3(0f, G + 560f, -130f), new Vector3(0f, G, 10f)),
            ("32_road_to_harbor", new Vector3(30f, G + 2.4f, -8f), new Vector3(100f, G + 2f, -40f)),
            ("33_cape_road", new Vector3(80f, G + 2.4f, -55f), new Vector3(62f, G + 2f, -140f)),
            ("34_bay_from_cape", new Vector3(62f, G + 4f, -150f), new Vector3(140f, G + 2f, -70f)),
            ("35_road_west", new Vector3(-70f, G + 2.4f, 12f), new Vector3(-95f, G + 4f, 70f)),
            ("38_tea_field", new Vector3(-8f, G + 3f, -58f), new Vector3(-34f, G, -86f)),
            ("39_farmstead", new Vector3(28f, G + 3f, -28f), new Vector3(58f, G, -50f)),
            ("40_north_woods", new Vector3(20f, G + 4f, 190f), new Vector3(60f, G + 4f, 230f)),
            ("37_tea_pond", new Vector3(84f, G + 2.5f, 31f), new Vector3(95f, G, 44f)),
            ("36_valley_from_shrine", new Vector3(121f, G + 19f, 170f), new Vector3(-20f, G + 2f, 40f)),
            // Narrative pieces from JapanNarrativeSetup (props are placeholder cubes; hidden NPCs are shown for the capture).
            ("n1_jizo_luggage", new Vector3(-2f, G + 2.4f, -6f), new Vector3(-12f, G + 0.8f, 5f)),
            ("n2_forge_charcoal", new Vector3(22f, G + 3f, 50f), new Vector3(12f, G + 1f, 68f)),
            ("n3_harbor_oil_lantern", new Vector3(118f, G + 4f, -48f), new Vector3(134f, G + 1f, -70f)),
            ("n4_castaway", new Vector3(112f, G + 2.2f, -38f), new Vector3(105.5f, G + 1f, -44.5f)),
            ("n5_chozuya", new Vector3(110f, G + 18f, 134f), new Vector3(119f, G + 16.5f, 139f)),
            ("n6_torii_bridge_gate", new Vector3(56f, G + 3f, -186f), new Vector3(72f, G + 1.5f, -194f)),
            ("n7_sacred_rock_susanoo", new Vector3(152f, G + 29f, -184f), new Vector3(178f, G + 26.5f, -191f)),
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
            // NPCs hidden until a quest node (the castaway, Susanoo on the stage) are switched on for the picture;
            // the scene is not saved.
            foreach (var name in new[] { "Náufrago", "Susanoo (Palco)" })
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (t.name == name) t.gameObject.SetActive(true);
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
