using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Creates the Olaria POI (and removes the three stale quest POIs) of the Mesopotamia scene. Idempotent: running it again moves the
    /// existing objects back to the values below instead of duplicating them.
    /// Each quest POI sits away from its line's contact POI on purpose; overlapping boxes would let one
    /// walk-through reach both the contact node and the fragment node.
    /// </summary>
    public static class MesopotamiaQuestPoiSetup
    {
        private const string ScenePath = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";
        private const string PoiFolder = "Assets/_Atlas/Environment/Mesopotamia/POI/";

        private struct QuestPoi
        {
            public string objectName;
            public string dataAsset;
            public Vector3 position;
            public Vector3 scale;
            public Vector3 size;
        }

        // v2: the three quest POIs (receipt, sluices, sky temple) narrated what the world now shows through props and
        // dialogue, and contradicted it after the fix ("frio / entupidas"). They are deleted from the scene on every run.
        private static readonly string[] StalePoiNames =
        {
            "POI - Casa das Tábuas - Recibo",
            "POI - Comportas do Canal",
            "POI - Templo Branco Topo - Quest Templo"
        };

        // Anchors in the scene: Mesa do Escriba (47, 95), Shaduf (132.6, 162.5), Sacerdote de Anu (-85, 10.98, 152.5).
        // POI objects sit at y = ground + 3, with a box 8 units tall, like every other POI in this scene.
        private static readonly QuestPoi[] Pois =
        {
            // Olaria (BrickYardPos in MesopotamiaMapBuilder): explore.brickworks. y assumes ground near 0.
            new QuestPoi
            {
                objectName = "POI - Olaria",
                dataAsset = "mesopotamia_brickworks",
                position = new Vector3(-44f, 3f, 6f),
                scale = Vector3.one,
                size = new Vector3(14f, 8f, 14f),
            },
        };

        [MenuItem("Atlas/Quest/Setup Mesopotamia Quest POIs")]
        public static void SetupCurrentScene() => Setup();

        // Batch mode entry point: -executeMethod Atlas.EditorTools.MesopotamiaQuestPoiSetup.SetupMesopotamia
        public static void SetupMesopotamia()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Setup();
            EditorSceneManager.SaveScene(scene);
        }

        private static void Setup()
        {
            var container = FindPoiContainer();
            if (container == null)
            {
                Debug.LogError("[QuestPOI] No PointOfInterestTrigger in this scene, so the POI container could not be found. Open Mesopotamia.unity first.");
                return;
            }

            foreach (var stale in StalePoiNames)
            {
                var old = container.Find(stale);
                if (old == null) continue;
                Undo.DestroyObjectImmediate(old.gameObject);
                Debug.Log($"[QuestPOI] '{stale}' removed (stale quest POI).");
            }

            foreach (var poi in Pois)
            {
                var data = AssetDatabase.LoadAssetAtPath<PointOfInterestData>(PoiFolder + poi.dataAsset + ".asset");
                if (data == null)
                {
                    Debug.LogError($"[QuestPOI] Missing asset '{PoiFolder}{poi.dataAsset}.asset'.");
                    continue;
                }

                var existing = container.Find(poi.objectName);
                GameObject go;
                if (existing != null)
                {
                    go = existing.gameObject;
                    Undo.RegisterFullObjectHierarchyUndo(go, "Setup Quest POI");
                }
                else
                {
                    go = new GameObject(poi.objectName);
                    Undo.RegisterCreatedObjectUndo(go, "Setup Quest POI");
                }
                go.transform.SetParent(container, false);
                go.transform.localPosition = poi.position;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = poi.scale;

                if (!go.TryGetComponent<BoxCollider>(out var box)) box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = Vector3.zero;
                box.size = poi.size;

                if (!go.TryGetComponent<PointOfInterestTrigger>(out var trigger)) trigger = go.AddComponent<PointOfInterestTrigger>();
                var serialized = new SerializedObject(trigger);
                serialized.FindProperty("data").objectReferenceValue = data;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Debug.Log($"[QuestPOI] '{poi.objectName}' set to {poi.position} with data '{poi.dataAsset}'.", go);
            }

            EditorSceneManager.MarkSceneDirty(container.gameObject.scene);
        }

        /// <summary>
        /// Copies every POI text in <see cref="Mesopotamia.MesopotamiaContent"/> into its asset, creating the
        /// asset when missing (the map builder only creates them once). Scene-independent.
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Sync POI Facts")]
        public static void SyncPoiFacts()
        {
            foreach (var info in Mesopotamia.MesopotamiaContent.AllPois)
            {
                string path = PoiFolder + info.Id + ".asset";
                var data = AssetDatabase.LoadAssetAtPath<PointOfInterestData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<PointOfInterestData>();
                    data.onlyOnce = true;
                    AssetDatabase.CreateAsset(data, path);
                }
                data.id = info.Id;
                data.displayName = info.Name;
                data.facts = info.Facts;
                data.fallbackText = info.Fallback;
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[QuestPOI] {Mesopotamia.MesopotamiaContent.AllPois.Length} POIs sincronizados com MesopotamiaContent.");
        }

        /// <summary>The transform that already parents every "POI - *" object in the scene.</summary>
        private static Transform FindPoiContainer()
        {
            foreach (var trigger in Object.FindObjectsByType<PointOfInterestTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (trigger.transform.parent != null) return trigger.transform.parent;
            return null;
        }
    }
}
