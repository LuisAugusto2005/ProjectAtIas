using System;
using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Story
{
    /// <summary>
    /// Building blocks shared by the intro and ending builders: generated materials (lit, neon, additive hologram),
    /// primitives without their default colliders, flat ring meshes, world-space text, the post-processing profile and
    /// the scene bookkeeping (build settings, music library entry). Generated assets live under <see cref="Root"/>.
    /// </summary>
    internal static class StoryBuild
    {
        public const string Root = "Assets/_Atlas/Environment/Story";
        public const string MaterialFolder = Root + "/Materials";
        public const string MeshFolder = Root + "/Meshes";
        public const string ScenesFolder = "Assets/_Atlas/CulturalScenes";

        public static void Folders()
        {
            StoryContent.EnsureFolder(MaterialFolder);
            StoryContent.EnsureFolder(MeshFolder);
        }

        // ---------------------------------------------------------------- materials

        public static Material Lit(string name, Color color, float smoothness = 0.2f, float metallic = 0f) =>
            Load(name, "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
            });

        /// <summary>A lit surface that also glows (emission in HDR, so the bloom picks it up).</summary>
        public static Material Glowing(string name, Color color, Color emission, float smoothness = 0.4f) =>
            Load(name, "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", 0f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });

        /// <summary>Flat, unlit, HDR: the grid lines and edges of the hologram room.</summary>
        public static Material Neon(string name, Color color, float intensity) =>
            Load(name, "Universal Render Pipeline/Unlit", m => m.SetColor("_BaseColor", color * intensity));

        /// <summary>
        /// Additive, unlit, no depth write: light you can see through. The hologram figure, the beam, the panels.
        /// Every URP property the material inspector would set is set here, or the import validation would reset it.
        /// </summary>
        public static Material Hologram(string name, Color color, float alpha, float intensity = 1.6f) =>
            Load(name, "Universal Render Pipeline/Unlit", m =>
            {
                var c = color * intensity;
                c.a = alpha;
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Surface", 1f);   // transparent
                m.SetFloat("_Blend", 2f);     // additive
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            });

        private static Material Load(string name, string shaderName, Action<Material> setup)
        {
            var shader = Shader.Find(shaderName);
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { enableInstancing = true };
                AssetDatabase.CreateAsset(material, path);
            }
            // Rewritten every build: these materials are generated, the code is their source.
            material.shader = shader;
            material.parent = null;
            setup(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- geometry

        /// <summary>A primitive with its default collider removed; colliders are added on purpose, where needed.</summary>
        public static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
            Material material, Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation ?? Quaternion.identity);
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>A flat ring (annulus) lying on XZ, saved as a mesh asset so the scene can reference it.</summary>
        public static Mesh Ring(float inner, float outer, int segments = 96)
        {
            string path = $"{MeshFolder}/Ring_{inner:0.00}_{outer:0.00}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(d * inner);
                vertices.Add(d * outer);
                if (i == segments) continue;
                int b = i * 2;
                triangles.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
            }
            var mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static GameObject RingObject(string name, Transform parent, Vector3 center, float inner, float outer, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = Ring(inner, outer);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>World-space text (TextMeshPro 3D), centred on its transform.</summary>
        public static TextMeshPro Text(string name, Transform parent, Vector3 position, Quaternion rotation, string text,
            float size, Color color, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center, TMP_FontAsset font = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = box;
            return tmp;
        }

        public static void Light(string name, Transform parent, Vector3 position, Color color, float intensity, float range, bool flicker = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.GetUniversalAdditionalLightData();
            if (flicker) go.AddComponent<LightFlicker>();
        }

        // ---------------------------------------------------------------- post-processing

        public static void Volume(Transform parent, string profileName, float bloom, float exposure, float vignette, Color tint)
        {
            string path = $"{Root}/{profileName}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) AssetDatabase.DeleteAsset(path); // generated: rebuilt with the current numbers
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var b = profile.Add<Bloom>();
            b.threshold.Override(0.9f);
            b.intensity.Override(bloom);
            b.scatter.Override(0.7f);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(exposure);
            color.contrast.Override(12f);
            color.colorFilter.Override(tint);
            profile.Add<Vignette>().intensity.Override(vignette);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);

            var go = new GameObject("Pós-processamento");
            go.transform.SetParent(parent, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        // ---------------------------------------------------------------- scene bookkeeping

        public static void SetReference(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            var prop = serialized.FindProperty(property);
            if (prop == null)
            {
                Debug.LogWarning($"[Story] '{property}' not found on {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Adds the scene to the build, right after the globe scene (the order the game plays them in).</summary>
        public static void AddToBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == scenePath)) return;
            int globe = scenes.FindIndex(s => s.path.EndsWith("/" + AtlasProgress.GlobeScene + ".unity"));
            scenes.Insert(globe < 0 ? scenes.Count : globe + 1, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>An entry in the music library for the scene, empty, so it shows up there to be filled.</summary>
        public static void MusicEntry(string sceneName)
        {
            var library = Resources.Load<MusicLibrary>(MusicLibrary.ResourceName);
            if (library == null || library.FindScene(sceneName) != null) return;
            library.scenes.Add(new SceneMusic { sceneName = sceneName });
            EditorUtility.SetDirty(library);
            Debug.Log($"[Story] Music library: entry for '{sceneName}' added (no clip yet; Atlas > Music > Open Music Library).");
        }

        /// <summary>Uniform scale that makes <paramref name="go"/>'s renderers <paramref name="size"/> metres across (largest side).</summary>
        public static void FitTo(GameObject go, float size)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (largest > 0.0001f) go.transform.localScale *= size / largest;
        }

        public static float YawTo(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        // ---------------------------------------------------------------- cutscenes

        public const string NavinPrefabPath = "Assets/_Atlas/Prefabs/Navig.prefab";

        /// <summary>
        /// Navin's model alone, floating at <paramref name="at"/> and facing <paramref name="facing"/>: the game's
        /// prefab unpacked and stripped of its brain, bubble and physics, as a cutscene prop.
        /// </summary>
        public static Transform NavinModel(Transform parent, string name, Vector3 at, Vector3 facing, float scale)
        {
            var navin = Group(name, parent).transform;
            navin.SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.z)));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NavinPrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Story] {NavinPrefabPath} is missing; Navin is an empty spot.");
                return navin;
            }
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, navin);
            PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            copy.transform.localScale = Vector3.one * scale;
            // The prefab stores its model ~1.9 m off the root; NavigatorFollower zeroes it and adds this yaw at runtime.
            if (copy.TryGetComponent(out NavigatorFollower follower))
            {
                var follow = new SerializedObject(follower);
                var visual = follow.FindProperty("visual").objectReferenceValue as Transform;
                float yaw = follow.FindProperty("visualYawOffset").floatValue;
                if (visual != null) visual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
            }
            foreach (var canvas in copy.GetComponentsInChildren<Canvas>(true)) Object.DestroyImmediate(canvas.gameObject);
            foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(behaviour);
            foreach (var collider in copy.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var body in copy.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            return navin;
        }

        /// <summary>A cutscene camera: post-processing on, nothing else.</summary>
        public static Camera CutsceneCamera(float fieldOfView, float far)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = far;
            camera.fieldOfView = fieldOfView;
            cameraObject.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera;
        }

        /// <summary>
        /// Collects a cutscene's shots: each is a pair of empty transforms under one root (move them in the scene to
        /// re-frame a shot) and the lines said over it, long enough to read them all.
        /// </summary>
        public sealed class ShotList
        {
            private readonly Transform root;
            private readonly StoryContent.Line[][] script;
            public readonly List<CutsceneDirector.Shot> Shots = new List<CutsceneDirector.Shot>();

            public ShotList(Transform world, StoryContent.Line[][] script)
            {
                root = Group("Planos", world).transform;
                this.script = script;
            }

            public CutsceneDirector.Shot Add(Vector3 fromPos, Vector3 fromLook, Vector3 toPos, Vector3 toLook,
                float minSeconds = 6f, bool continuous = false, GameObject[] cues = null, float cueDelay = 0f)
            {
                int i = Shots.Count;
                var from = Group($"Plano {i + 1} - De", root).transform;
                from.SetPositionAndRotation(fromPos, Quaternion.LookRotation(fromLook - fromPos));
                var to = Group($"Plano {i + 1} - Para", root).transform;
                to.SetPositionAndRotation(toPos, Quaternion.LookRotation(toLook - toPos));
                var lines = i < script.Length ? script[i] : new StoryContent.Line[0];
                var shot = new CutsceneDirector.Shot
                {
                    from = from,
                    to = to,
                    seconds = Seconds(lines, minSeconds),
                    lines = lines.Select(l => new CutsceneDirector.Line { speaker = l.speaker, text = l.text }).ToArray(),
                    cues = cues ?? new GameObject[0],
                    continuous = continuous,
                    cueDelay = cueDelay,
                };
                Shots.Add(shot);
                return shot;
            }

            /// <summary>Long enough to read every line: about two seconds each plus one per fifteen characters.</summary>
            private static float Seconds(StoryContent.Line[] lines, float min)
            {
                if (lines.Length == 0) return min;
                float total = 1.2f;
                foreach (var line in lines) total += 2.2f + line.text.Length / 15f;
                return Mathf.Max(min, total);
            }
        }
    }
}
