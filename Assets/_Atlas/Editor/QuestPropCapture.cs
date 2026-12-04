using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Photographs every quest prop of the four levels (the things the player presses E on that are not people) and
    /// reports what the player sees there: the prop's own mesh, the map's mesh around its box, or nothing at all.
    /// One contact sheet per level, two angles per prop, in reading order of <see cref="Props"/>.
    /// Batch: Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.QuestPropCapture.CaptureBatch
    ///        -captureDir &lt;folder&gt; [-captureOnly Brazil] -quit   (no -nographics: rendering needs the GPU)
    /// </summary>
    public static class QuestPropCapture
    {
        private const string SceneFolder = "Assets/_Atlas/CulturalScenes";
        private const int CellW = 640, CellH = 400, Columns = 4;

        internal static readonly (string scene, string[] props)[] Props =
        {
            ("Mesopotamia", new[]
            {
                "Pote de Betume", "Margem de Argila", "Mesa do Escriba", "Balde de Junco", "Shaduf", "Forma de Tijolo",
                "Braseiro do Portão", "Altar de Anu", "Estação: Mosaico", "Argila na Mesa", "Sulco Seco", "Chama do Altar"
            }),
            ("Brazil", new[]
            {
                "Coivara", "Tipiti", "Canoa de Casca", "Poço da Cachoeira", "Barranco de Barro", "Varais da Praça",
                "Toras de Pau-Brasil", "Folhas da Pedra"
            }),
            ("Japan", new[]
            {
                "Estátua de Jizō", "Trouxa do Viajante", "Pilha de Carvão", "Jarro de Óleo", "Lanterna do Cais", "Chōzuya",
                "Torii do Mar", "Rocha Sagrada"
            }),
            ("Greece", new[]
            {
                "Herma", "Urna dos Óstracos", "Suporte de Armas", "Cesta de Símbolos", "Altar de Atena (Setup)",
                "Marco da Trégua", "Coluna Caída", "Coluna Erguida"
            }),
        };

        /// <summary>
        /// Batch: re-runs each level's own setup menu on its saved scene (which is where the quest props are dressed:
        /// <c>Setup Narrative In Scene</c>, or for Uruk <c>Setup Content In Scene</c> + <c>Setup Systems</c>), and saves it.
        /// Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.QuestPropCapture.RebuildAllBatch [-captureOnly Brazil] -quit
        /// </summary>
        public static void RebuildAllBatch()
        {
            string only = Argument("-captureOnly");
            foreach (var (scene, _) in Props)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(scene)) continue;
                var opened = EditorSceneManager.OpenScene($"{SceneFolder}/{scene}.unity", OpenSceneMode.Single);
                switch (scene)
                {
                    case "Mesopotamia":
                        Mesopotamia.MesopotamiaPuzzleSetup.SetupContent();
                        Mesopotamia.MesopotamiaSystemsSetup.Setup();
                        break;
                    case "Brazil": Brazil.BrazilNarrativeSetup.Setup(); break;
                    case "Japan": Japan.JapanNarrativeSetup.Setup(); break;
                    case "Greece": Greece.GreeceSceneBuilder.NarrativeSetup.Setup(); break;
                }
                EditorSceneManager.SaveScene(opened);
                Debug.Log($"[QuestPropCapture] {scene} set up and saved.");
            }
            AssetDatabase.SaveAssets();
            if (Argument("-captureDir") != null) CaptureBatch();
        }

        public static void CaptureBatch()
        {
            string dir = Argument("-captureDir") ?? "Logs/QuestProps";
            string only = Argument("-captureOnly");
            foreach (var (scene, props) in Props)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(scene)) continue;
                var opened = EditorSceneManager.OpenScene($"{SceneFolder}/{scene}.unity", OpenSceneMode.Single);
                Capture(opened, props, Path.Combine(dir, scene + ".png"));
            }
        }

        [MenuItem("Atlas/Capture Quest Props To Logs")]
        public static void CaptureFromMenu()
        {
            var scene = SceneManager.GetActiveScene();
            var entry = Props.FirstOrDefault(p => scene.name.Contains(p.scene));
            if (entry.props == null) { Debug.LogWarning("[QuestPropCapture] open one of the four levels first."); return; }
            Capture(scene, entry.props, $"Logs/QuestProps/{entry.scene}.png");
        }

        private static void Capture(Scene scene, string[] props, string file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            Physics.SyncTransforms();
            int rows = (props.Length * 2 + Columns - 1) / Columns;
            var sheet = new Texture2D(CellW * Columns, CellH * rows, TextureFormat.RGB24, false);
            var go = new GameObject("Prop Capture Camera");
            var report = new List<string>();
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = 50f;
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 1500f;
                camera.clearFlags = CameraClearFlags.Skybox;
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                var target = new RenderTexture(CellW, CellH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                camera.targetTexture = target;
                var cell = new Texture2D(CellW, CellH, TextureFormat.RGB24, false);

                for (int i = 0; i < props.Length; i++)
                {
                    var prop = Find(scene, props[i]);
                    if (prop == null) { report.Add($"  {props[i]}: NOT IN SCENE"); continue; }
                    bool wasActive = prop.activeSelf;
                    prop.SetActive(true);
                    var bounds = Bounds(prop, out int ownRenderers, out string colliderInfo);
                    int around = Physics.OverlapBox(bounds.center, bounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                        .Select(c => c.GetComponentInParent<Renderer>() ?? c.GetComponent<Renderer>())
                        .Where(r => r != null && !r.transform.IsChildOf(prop.transform)).Distinct().Count();
                    report.Add($"  {props[i]}: own renderers {ownRenderers}, map renderers touching its box {around}, " +
                               $"box {colliderInfo}, at {prop.transform.position}");

                    float distance = Mathf.Clamp(bounds.size.magnitude * 1.25f, 2.2f, 14f);
                    for (int v = 0; v < 2; v++)
                    {
                        var dir = Quaternion.Euler(0f, prop.transform.eulerAngles.y + (v == 0 ? 35f : 215f), 0f) * new Vector3(0f, 0.55f, -1f);
                        go.transform.position = bounds.center + dir.normalized * distance;
                        go.transform.LookAt(bounds.center);
                        camera.Render();
                        RenderTexture.active = target;
                        cell.ReadPixels(new Rect(0, 0, CellW, CellH), 0, 0);
                        cell.Apply();
                        RenderTexture.active = null;
                        int index = i * 2 + v, col = index % Columns, row = rows - 1 - index / Columns;
                        sheet.SetPixels(col * CellW, row * CellH, CellW, CellH, cell.GetPixels());
                    }
                    prop.SetActive(wasActive);
                }
                sheet.Apply();
                File.WriteAllBytes(file, sheet.EncodeToPNG());
                camera.targetTexture = null;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(cell);
                Debug.Log($"[QuestPropCapture] {scene.name} -> {Path.GetFullPath(file)}\n" + string.Join("\n", report));
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(sheet);
            }
        }

        private static GameObject Find(Scene scene, string name) =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name == name)
                .OrderByDescending(t => t.GetComponent("PropInteractable") != null) // the interactable, not a same-named map mesh
                .ThenByDescending(t => t.GetComponent<Collider>() != null)
                .Select(t => t.gameObject).FirstOrDefault();

        private static Bounds Bounds(GameObject prop, out int renderers, out string colliderInfo)
        {
            var rs = prop.GetComponentsInChildren<Renderer>(true);
            renderers = rs.Length;
            var cols = prop.GetComponents<Collider>();
            colliderInfo = cols.Length == 0 ? "none" : string.Join(", ", cols.Select(c => c.bounds.size.ToString("F1")));
            Bounds? b = null;
            foreach (var c in cols) { if (b == null) b = c.bounds; else { var x = b.Value; x.Encapsulate(c.bounds); b = x; } }
            foreach (var r in rs) { if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; } }
            return b ?? new Bounds(prop.transform.position + Vector3.up, Vector3.one * 2f);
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
