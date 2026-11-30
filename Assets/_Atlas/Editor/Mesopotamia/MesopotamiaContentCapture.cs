using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Visual check of what the content setup places, without opening the editor: runs
    /// <see cref="MesopotamiaPuzzleSetup.SetupContent"/> on the scene in memory (never saved), then renders
    /// a close view from the player's side and a wide view of every target, and writes report.txt with
    /// the gap to the ground under each target and the colliders it overlaps.
    /// Batch (no -nographics, rendering needs the GPU):
    /// Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.Mesopotamia.MesopotamiaContentCapture.CaptureBatch
    ///   -captureDir &lt;folder&gt; [-captureOnly &lt;name part&gt;] -quit
    /// Other sessions: add your object names to <see cref="Targets"/>.
    /// </summary>
    public static class MesopotamiaContentCapture
    {
        private const string ScenePath = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";
        /// <summary>Where the player arrives from by default: the landing platform.</summary>
        private static readonly Vector3 PlayerStart = new Vector3(0.5f, 0f, -3f);

        /// <summary>Scene object name -> where the player approaches from (null: from the landing platform).</summary>
        private static readonly (string name, Vector3? approachFrom)[] Targets =
        {
            ("Guarda do Portão", null), ("Barqueiro", null), ("Pote de Betume", new Vector3(20f, 0f, -24f)),
            ("Forma de Tijolo", null), ("Mercador", new Vector3(-10f, 0f, 32f)),
            ("Moradora das Tâmaras", new Vector3(-10f, 0f, 32f)),
            ("Escriba", null), ("Mesa do Escriba", null),
            ("Margem de Argila", new Vector3(47f, 0f, 95f)),
            ("Agricultor", null), ("Shaduf", new Vector3(131f, 0f, 164f)),
            ("Balde de Junco", new Vector3(126f, 0f, 157f)), // do lado do shaduf; o portão leste fica atrás da muralha
            ("Sacerdote de Anu", null), ("Altar de Anu", null),
            ("Porteiro do Eanna", new Vector3(-8f, 0f, 80f)), ("Sacerdotisa", new Vector3(-8f, 0f, 80f)),
            ("Braseiro", new Vector3(-8f, 0f, 80f)) // the generated one by the Eanna gate that gives the embers
        };

        public static void CaptureBatch()
        {
            EditorSceneManager.OpenScene(ScenePath);
            MesopotamiaPuzzleSetup.SetupContent();
            Capture(Argument("-captureDir") ?? "Logs/MesopotamiaContentCaptures", Argument("-captureOnly"));
        }

        private static void Capture(string dir, string only)
        {
            Directory.CreateDirectory(dir);
            Physics.SyncTransforms();
            var report = new StringBuilder("name | position | gap to ground below (m, + floating, - buried) | overlapping colliders\n");
            var go = new GameObject("Capture Camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = 60f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 1500f;
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                camera.targetTexture = target;
                var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);

                foreach (var (name, approachFrom) in Targets)
                {
                    if (!string.IsNullOrEmpty(only) && !name.Contains(only)) continue;
                    // Among same-named objects, the interactable one (several generated "Braseiro" exist).
                    var obj = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Where(t => t.name == name)
                        .OrderBy(t => t.GetComponent<Atlas.Dialogue.InteractableTarget>() != null ? 0 : 1)
                        .FirstOrDefault();
                    string file = Safe(name);
                    if (obj == null)
                    {
                        report.AppendLine($"{name} | MISSING");
                        continue;
                    }
                    var bounds = Bounds(obj.gameObject);
                    report.AppendLine($"{name} | {obj.position} | {GroundGap(obj, bounds):0.00} | {Overlaps(obj, bounds)}");

                    // Close view: eye height, 4 m from the target, on the side the player comes from.
                    Vector3 from = approachFrom ?? PlayerStart;
                    Vector3 side = from - bounds.center;
                    side.y = 0f;
                    side = side.sqrMagnitude < 0.01f ? Vector3.back : side.normalized;
                    Shoot(camera, target, image, bounds.center + side * 4f + Vector3.up * 0.9f, bounds.center,
                        Path.Combine(dir, file + "_close.png"));
                    // Wide view: 14 m back and 9 m up, to see the surroundings and the approach.
                    Shoot(camera, target, image, bounds.center + side * 14f + Vector3.up * 9f, bounds.center,
                        Path.Combine(dir, file + "_wide.png"));
                }

                camera.targetTexture = null;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            File.WriteAllText(Path.Combine(dir, "report.txt"), report.ToString());
            Debug.Log($"[MesopotamiaContentCapture] {Path.GetFullPath(dir)}");
        }

        private static void Shoot(Camera camera, RenderTexture target, Texture2D image, Vector3 position,
            Vector3 lookAt, string file)
        {
            camera.transform.position = position;
            camera.transform.LookAt(lookAt);
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(file, image.EncodeToPNG());
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Bottom of the target minus the first surface below it that is not the target itself.</summary>
        private static float GroundGap(Transform obj, Bounds bounds)
        {
            var origin = new Vector3(bounds.center.x, bounds.max.y + 50f, bounds.center.z);
            var hit = Physics.RaycastAll(origin, Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !h.transform.IsChildOf(obj) && !obj.IsChildOf(h.transform))
                .Where(h => h.point.y <= bounds.max.y)
                .OrderBy(h => h.distance).FirstOrDefault();
            return hit.collider == null ? float.NaN : bounds.min.y - hit.point.y;
        }

        /// <summary>Non-trigger colliders intersecting the target's bounds, ground excluded.</summary>
        private static string Overlaps(Transform obj, Bounds bounds)
        {
            var hits = Physics.OverlapBox(bounds.center + Vector3.up * 0.1f, bounds.extents * 0.9f, Quaternion.identity,
                    ~0, QueryTriggerInteraction.Ignore)
                .Where(c => !c.transform.IsChildOf(obj) && !(c is TerrainCollider))
                .Select(c => c.name).Distinct().ToArray();
            return hits.Length == 0 ? "none" : string.Join(", ", hits);
        }

        private static string Safe(string name)
        {
            var normalized = name.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in normalized)
                if (ch < 128 && (char.IsLetterOrDigit(ch) || ch == ' ')) sb.Append(ch == ' ' ? '_' : ch);
            return sb.ToString();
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
