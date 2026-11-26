using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Renders the narrative systems placed by <see cref="MesopotamiaSystemsSetup"/> to PNG files: gates closed and
    /// open, NPCs before and after relocation, the exit portal and the two minigame stations. The scene is never saved.
    /// Batch: Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.Mesopotamia.MesopotamiaViewCapture.CaptureBatch
    ///        -captureDir &lt;folder&gt; -quit   (no -nographics: rendering needs the GPU)
    /// </summary>
    public static class MesopotamiaViewCapture
    {
        private const string ScenePath = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";
        private const int Width = 1600, Height = 900;
        private const float G = -1.01f, Top = 18.98f; // street level, ziggurat top terrace

        private static Camera camera;
        private static RenderTexture target;
        private static Texture2D image;
        private static string dir;

        public static void CaptureBatch()
        {
            EditorSceneManager.OpenScene(ScenePath);
            MesopotamiaSystemsSetup.Setup();
            Capture(Argument("-captureDir") ?? "Logs/MesopotamiaCaptures");
        }

        private static void Capture(string folder)
        {
            dir = folder;
            Directory.CreateDirectory(dir);
            var go = new GameObject("Capture Camera");
            try
            {
                camera = go.AddComponent<Camera>();
                camera.fieldOfView = 60f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 3000f;
                camera.clearFlags = CameraClearFlags.Skybox;
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.requiresDepthTexture = true;
                target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                camera.targetTexture = target;
                image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                Views();
                Debug.Log($"[MesoCapture] Views saved to {Path.GetFullPath(dir)}");
            }
            finally
            {
                if (camera != null) camera.targetTexture = null;
                if (target != null) Object.DestroyImmediate(target);
                if (image != null) Object.DestroyImmediate(image);
                Object.DestroyImmediate(go);
            }
        }

        private static void Views()
        {
            var priestess = GameObject.Find("Sacerdotisa");
            var boatman = GameObject.Find("Barqueiro");
            var gilgamesh = GameObject.Find("Gilgamesh (Muralha)");
            LogPlace("Sacerdotisa", priestess);
            LogPlace("Barqueiro", boatman);
            LogPlace("Gilgamesh (Muralha)", gilgamesh);
            foreach (var gate in Object.FindObjectsByType<QuestGate>(FindObjectsSortMode.None))
            {
                var door = gate.door;
                gate.TryGetComponent(out BoxCollider box);
                Debug.Log($"[MesoCapture] gate {gate.name} at {gate.transform.position} yaw {gate.transform.eulerAngles.y} " +
                          $"door {(door != null ? door.lossyScale.ToString() : "none")} blocker {(box != null ? box.size.ToString() : "none")}");
            }

            // ---- gates closed
            ProbeGates("closed");
            GateViews("closed");
            var debug = BlockerVolumes();
            GateViews("closed_blocker");
            foreach (var d in debug) Object.DestroyImmediate(d);

            // ---- people before they move (Gilgamesh is visible in edit mode; at runtime he is hidden until battle)
            if (priestess != null) NpcShots("20_priestess_before", priestess.transform);
            if (boatman != null) NpcShots("21_boatman_before", boatman.transform);

            // ---- gates open
            foreach (var gate in Object.FindObjectsByType<QuestGate>(FindObjectsSortMode.None)) gate.Open(true);
            ProbeGates("open");
            GateViews("open");

            // ---- relocation
            foreach (var npc in new[] { priestess, boatman, gilgamesh })
                if (npc != null && npc.TryGetComponent(out QuestNodeRelocator relocator)) relocator.Move();
            LogPlace("Sacerdotisa moved", priestess);
            LogPlace("Barqueiro moved", boatman);
            LogPlace("Gilgamesh moved", gilgamesh);
            if (priestess != null) NpcShots("30_priestess_after", priestess.transform);
            Shot("31_courtyard_priestess_mosaic", new Vector3(-10f, -0.82f + 2.2f, 121f), new Vector3(-14f, -0.82f + 1f, 114.5f));
            Shot("32_zig_top_from_landing", new Vector3(-8f, Top + 1.7f, 186.2f), new Vector3(-8f, Top + 1.3f, 191f));
            Shot("33_zig_top_from_landing_high", new Vector3(-8f, Top + 3.5f, 185f), new Vector3(-8f, Top + 0.8f, 191f));
            Shot("34_zig_top_west_side", new Vector3(-16.5f, Top + 2.5f, 187f), new Vector3(-6f, Top + 1f, 191f));
            Shot("35_zig_top_east_side", new Vector3(0.5f, Top + 2.5f, 187f), new Vector3(-10f, Top + 1f, 191f));
            Shot("36_zig_from_courtyard", new Vector3(-8f, -0.82f + 1.7f, 150f), new Vector3(-8f, Top + 1f, 190f));
            Shot("37_zig_stair_from_mid", new Vector3(-8f, 11f, 178f), new Vector3(-8f, Top + 1.5f, 190f));
            Shot("38_gilgamesh_view_south", new Vector3(-13.8f, Top + 1.7f, 190f), new Vector3(-13.8f, G + 4f, 21f));
            Shot("39_gilgamesh_view_south_wide", new Vector3(-13.8f, Top + 1.7f, 190f), new Vector3(-13.8f, G + 8f, 21f), 80f);
            Shot("40_boatman_view_south", new Vector3(-2.2f, Top + 1.7f, 190f), new Vector3(-2.2f, G + 4f, 21f));
            Shot("41_gilgamesh_close", new Vector3(-13.8f, Top + 1.6f, 186.3f), new Vector3(-13.8f, Top + 0.9f, 190f));
            Shot("42_boatman_close", new Vector3(-2.2f, Top + 1.6f, 186.3f), new Vector3(-2.2f, Top + 0.9f, 190f));
            Shot("43_zig_top_overview", new Vector3(-8f, Top + 9f, 177f), new Vector3(-8f, Top + 1f, 190f));
            Shot("44_zig_top_from_stair", new Vector3(-8f, 18.2f, 186f), new Vector3(-8f, Top + 1.2f, 190f), 75f);
            if (gilgamesh != null)
            {
                var model = gilgamesh.transform.Find("Model");
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Atlas/Models/Bosses/Mesopotamia/Placeholder/GilgameshPlaceholder.fbx");
                Debug.Log($"[MesoCapture] Gilgamesh Model localRotation {model?.localEulerAngles} | FBX root rotation " +
                          $"{asset?.transform.localEulerAngles} | renderer bounds {(model != null ? Bounds(model.gameObject).ToString() : "none")}");
            }

            // ---- portal
            var portal = GameObject.Find("Portal de Saída");
            var glow = portal != null ? portal.transform.Find("Brilho") : null;
            if (glow != null)
            {
                glow.gameObject.SetActive(true);
                Shot("50_portal_glow_on", new Vector3(-8f, Top + 1.6f, 190.6f), new Vector3(-8f, Top + 1.5f, 194.6f));
                Shot("51_portal_glow_on_from_door", new Vector3(-8f, Top + 1.7f, 187.5f), new Vector3(-8f, Top + 1.5f, 194.6f));
                glow.gameObject.SetActive(false);
                Shot("52_portal_glow_off", new Vector3(-8f, Top + 1.6f, 190.6f), new Vector3(-8f, Top + 1.5f, 194.6f));
                glow.gameObject.SetActive(true);
            }

            // ---- stations
            Shot("60_receipt_station", new Vector3(45.6f, G + 1.7f, 93.8f), new Vector3(49.2f, G + 0.6f, 93.8f));
            Shot("61_receipt_station_wide", new Vector3(42f, G + 3f, 89f), new Vector3(48f, G + 0.5f, 94.5f));
            Shot("62_receipt_station_above", new Vector3(49.2f, G + 9f, 88f), new Vector3(48f, G, 94.5f));
            Shot("63_mosaic_station", new Vector3(-13f, -0.82f + 1.7f, 118.5f), new Vector3(-13f, -0.82f + 1.2f, 113.9f));
            Shot("64_mosaic_station_wide", new Vector3(-6f, -0.82f + 2.5f, 124f), new Vector3(-11f, -0.82f + 2f, 113f));
        }

        private static void GateViews(string state)
        {
            Shot($"01_city_south_outside_{state}", new Vector3(-10.78f, G + 1.7f, 9f), new Vector3(-10.78f, G + 3f, 21.3f));
            Shot($"02_city_south_inside_{state}", new Vector3(-10.78f, G + 1.7f, 34f), new Vector3(-10.78f, G + 3f, 21.3f));
            Shot($"03_city_west_outside_{state}", new Vector3(-157f, G + 1.7f, 135.78f), new Vector3(-143.89f, G + 3f, 135.78f));
            Shot($"04_city_north_inside_{state}", new Vector3(-12.49f, G + 1.7f, 241f), new Vector3(-12.49f, G + 3f, 253.94f));
            Shot($"05_city_east_inside_{state}", new Vector3(97f, G + 1.7f, 143.63f), new Vector3(110.2f, G + 3f, 143.63f));
            Shot($"06_eanna_forecourt_{state}", new Vector3(-8f, G + 1.7f, 93f), new Vector3(-8f, G + 3f, 104.2f));
            Shot($"07_eanna_courtyard_side_{state}", new Vector3(-8f, -0.82f + 1.7f, 116f), new Vector3(-8f, G + 3f, 104.2f));
        }

        /// <summary>Walks a ray through each gate's opening (centre and ±1 m, three heights) and logs what it hits.</summary>
        private static void ProbeGates(string state)
        {
            Physics.SyncTransforms();
            foreach (var gate in Object.FindObjectsByType<QuestGate>(FindObjectsSortMode.None))
            {
                var t = gate.transform;
                var hits = new SortedSet<string>();
                foreach (float side in new[] { -1f, 0f, 1f })
                foreach (float h in new[] { 0.3f, 1.0f, 1.7f })
                {
                    Vector3 from = t.position + t.right * side + Vector3.up * h - t.forward * 8f;
                    foreach (var hit in Physics.RaycastAll(from, t.forward, 16f, ~0, QueryTriggerInteraction.Ignore))
                        hits.Add($"{hit.collider.name}@h{h}");
                }
                Debug.Log($"[MesoCapture] probe {state} {gate.name}: {(hits.Count == 0 ? "clear" : string.Join(", ", hits))}");
            }
        }

        /// <summary>Translucent red boxes over each gate's blocker, removed after the shots.</summary>
        private static List<GameObject> BlockerVolumes()
        {
            var made = new List<GameObject>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", new Color(1f, 0.1f, 0.1f, 0.35f));
            foreach (var gate in Object.FindObjectsByType<QuestGate>(FindObjectsSortMode.None))
            {
                if (!gate.TryGetComponent(out BoxCollider box)) continue;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.name = "Capture Blocker Volume";
                cube.transform.SetPositionAndRotation(gate.transform.TransformPoint(box.center), gate.transform.rotation);
                cube.transform.localScale = Vector3.Scale(box.size, gate.transform.lossyScale);
                cube.GetComponent<MeshRenderer>().sharedMaterial = mat;
                made.Add(cube);
            }
            return made;
        }

        private static void NpcShots(string name, Transform npc)
        {
            Vector3 f = npc.forward;
            Shot(name + "_close", npc.position + f * 3.5f + Vector3.up * 1.7f, npc.position + Vector3.up * 1.1f);
            Shot(name + "_wide", npc.position + f * 9f + npc.right * 3f + Vector3.up * 3.5f, npc.position + Vector3.up * 1f);
        }

        private static void Shot(string name, Vector3 position, Vector3 lookAt, float fov = 60f)
        {
            camera.fieldOfView = fov;
            camera.transform.position = position;
            camera.transform.LookAt(lookAt);
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static void LogPlace(string label, GameObject go)
        {
            if (go == null) { Debug.Log($"[MesoCapture] {label}: missing"); return; }
            Debug.Log($"[MesoCapture] {label} at {go.transform.position} yaw {go.transform.eulerAngles.y}");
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
