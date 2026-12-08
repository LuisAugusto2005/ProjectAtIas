using Atlas.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Places the level-select globe regions on the globe's modelled continents at their real coordinates,
    /// fills their texts and removes the old scene-authored region panel (RegionUIPanel builds its own UI now).
    /// </summary>
    public static class GlobeMenuSetup
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string TemplateName = "MesoCollider";
        private const float FocusDistance = 2f;
        private const string TitleFontPath = "Assets/_Atlas/Fonts/Cinzel/Cinzel SDF.asset";

        // Where the globe model (NiceEarth.fbx, mesh Object_Planet_0) keeps its poles, in the mesh's own space. Its
        // texture is a colour palette, so this was measured: the modelled land/sea of every vertex matched against an
        // equirectangular Earth map (Surperfice.jpeg) over every axis-aligned frame, 79% agreement at this one and a
        // sharp drop 2 degrees off it. A different globe model needs these measured again.
        private const string GlobeMeshName = "Object_Planet_0";
        private static readonly Vector3 GlobeNorth = Vector3.forward;
        private static readonly Vector3 GlobePrimeMeridian = Vector3.left;

        private struct RegionSpec
        {
            public string objectName, regionName, subtitle, description, scene;
            public float latitude, longitude;
            public bool locked;
        }

        // Texts only restate each level's LevelDefinition.baseContext. Coordinates: Uruk, Athens/Sparta midpoint, Edo (Tokyo), central Brazil.
        private static readonly RegionSpec[] Regions =
        {
            new RegionSpec
            {
                objectName = "MesoCollider", regionName = "Mesopotâmia", subtitle = "Uruk  •  por volta de 2700 a.C.", scene = "Mesopotamia",
                description = "A IA de Uruk assumiu a forma do rei Gilgamesh e congelou a cidade: os canais pararam e as tábuas de argila estão se apagando. Recupere os 3 fragmentos da Tábua de Lápis-Lazúli.",
                latitude = 31.32f, longitude = 45.64f,
            },
            new RegionSpec
            {
                objectName = "GreeceCollider", regionName = "Grécia Antiga", subtitle = "Atenas e Esparta  •  por volta do século V a.C.", scene = "Greece",
                description = "A IA da região assumiu a forma de Zeus: quebrou a coroa de oliveira dos Jogos em três ramos, suspendeu a trégua sagrada e lança raios nas estradas. Recupere os ramos em Atenas, em Esparta e com os deuses de todos.",
                latitude = 37.5f, longitude = 23.1f,
            },
            new RegionSpec
            {
                objectName = "JapanCollider", regionName = "Japão Feudal", subtitle = "Período Edo  •  por volta de 1600 a 1650", scene = "Japan",
                description = "O xogunato Tokugawa trouxe uma longa época de paz. Explore a cidade-castelo, o santuário, o templo e as vilas, e converse com as pessoas para aprender sobre a cultura do Japão feudal.",
                latitude = 35.68f, longitude = 139.69f,
            },
            new RegionSpec
            {
                objectName = "BrazilCollider", regionName = "Brasil", subtitle = "Mata Atlântica  •  por volta de 1500", scene = "Brazil",
                description = "Explore a Mata Atlântica e uma aldeia inspirada nos povos tupi do litoral, na época em que chegaram os primeiros europeus. Converse com as pessoas para aprender sobre a roça de mandioca, os rios, a língua tupi e o trovão de Tupã.",
                latitude = -10.8f, longitude = -52.9f,
            },
        };

        [MenuItem("Atlas/Globe Menu/Setup Regions")]
        public static void SetupCurrentScene() => Setup(SceneManager.GetActiveScene());

        // Batch mode entry point: -executeMethod Atlas.EditorTools.GlobeMenuSetup.SetupMenuScene
        public static void SetupMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Setup(scene)) EditorSceneManager.SaveScene(scene);
        }

        private static bool Setup(Scene scene)
        {
            var selector = Object.FindFirstObjectByType<RegionSelector>();
            if (selector == null || selector.planetCenter == null)
            {
                Debug.LogError("[GlobeMenu] No RegionSelector with a planetCenter in this scene.");
                return false;
            }

            Transform planet = selector.planetCenter;
            MeshFilter globe = FindGlobeMesh(planet);
            if (globe == null)
            {
                Debug.LogError("[GlobeMenu] No globe mesh under the planet.");
                return false;
            }
            // In the Editor a mesh with Read/Write disabled can still be read; only Player builds forbid it.
            Mesh mesh = globe.sharedMesh;
            if (mesh.name != GlobeMeshName)
                Debug.LogWarning($"[GlobeMenu] The globe mesh is '{mesh.name}', not '{GlobeMeshName}': its north and prime meridian were measured on the other model, so check where the regions land.");
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            // The mesh's pivot is not its centre: fit the sea-level sphere instead.
            Vector3 centre = GlobeMapping.FitSeaLevelCentre(vertices);

            // One distance for every region: the whole globe stays in view, left of the info card.
            Undo.RecordObject(selector, "Setup Globe Regions");
            selector.focusDistance = FocusDistance;
            EditorUtility.SetDirty(selector);

            foreach (var spec in Regions)
            {
                var hotspot = FindOrCreate(planet, spec.objectName);
                Vector3 direction = GlobeMapping.LatLonToDirection(spec.latitude, spec.longitude, GlobeNorth, GlobePrimeMeridian);
                if (!GlobeMapping.TryCastToSurface(vertices, triangles, centre, direction, out Vector3 local))
                {
                    Debug.LogError($"[GlobeMenu] No surface of '{mesh.name}' along {direction} ({spec.regionName}).");
                    continue;
                }

                Undo.RecordObject(hotspot, "Setup Globe Regions");
                Undo.RecordObject(hotspot.transform, "Setup Globe Regions");
                hotspot.regionName = spec.regionName;
                hotspot.subtitle = spec.subtitle;
                hotspot.description = spec.description;
                hotspot.sceneToLoad = spec.scene;
                hotspot.locked = spec.locked;
                hotspot.latitude = spec.latitude;
                hotspot.longitude = spec.longitude;
                hotspot.customFocusDistance = 0f;
                // The old debug spheres would show through the UI markers.
                if (hotspot.TryGetComponent(out MeshRenderer sphere))
                {
                    Undo.RecordObject(sphere, "Setup Globe Regions");
                    sphere.enabled = false;
                }

                Vector3 world = globe.transform.TransformPoint(local);
                hotspot.transform.SetPositionAndRotation(world, Quaternion.LookRotation(world - globe.transform.TransformPoint(centre)));
                EditorUtility.SetDirty(hotspot);
                Debug.Log($"[GlobeMenu] {spec.regionName} placed at lat {spec.latitude}, lon {spec.longitude}.");
            }

            RemoveOldPanel(scene);

            // The title screen draws over this planet (RegionSelector adds it at runtime when missing, without the font).
            if (!selector.TryGetComponent(out TitleMenu title)) title = Undo.AddComponent<TitleMenu>(selector.gameObject);
            Undo.RecordObject(title, "Setup Globe Regions");
            title.titleFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(TitleFontPath);
            EditorUtility.SetDirty(title);

            EditorSceneManager.MarkSceneDirty(scene);
            return true;
        }

        private static MeshFilter FindGlobeMesh(Transform planet)
        {
            // Active first: the old placeholder sphere is still under the planet, switched off.
            MeshFilter inactive = null;
            foreach (var filter in planet.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.GetComponentInParent<RegionHotspot>(true) != null || filter.sharedMesh == null) continue;
                if (filter.gameObject.activeInHierarchy) return filter;
                if (inactive == null) inactive = filter;
            }
            return inactive;
        }

        private static RegionHotspot FindOrCreate(Transform planet, string objectName)
        {
            Transform existing = planet.Find(objectName);
            if (existing != null && existing.TryGetComponent(out RegionHotspot found)) return found;

            Transform template = planet.Find(TemplateName);
            GameObject go = template != null
                ? Object.Instantiate(template.gameObject, planet)
                : new GameObject(objectName, typeof(RegionHotspot));
            go.name = objectName;
            go.transform.SetParent(planet, true);
            Undo.RegisterCreatedObjectUndo(go, "Setup Globe Regions");
            return go.GetComponent<RegionHotspot>();
        }

        // The old panel was a scene Canvas with a "Panel" child holding the name/description texts and buttons.
        private static void RemoveOldPanel(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Canvas" && root.transform.Find("Panel") != null)
                {
                    Undo.DestroyObjectImmediate(root);
                    Debug.Log("[GlobeMenu] Removed the old region panel Canvas.");
                    return;
                }
            }
        }
    }
}
