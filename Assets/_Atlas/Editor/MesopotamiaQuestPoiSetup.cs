using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Creates the three quest POIs of the Mesopotamia scene. Idempotent: running it again moves the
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

        // Anchors in the scene: Mesa do Escriba (47, 95), Shaduf (132.6, 162.5), Sacerdote de Anu (-85, 10.98, 152.5).
        // POI objects sit at y = ground + 3, with a box 8 units tall, like every other POI in this scene.
        private static readonly QuestPoi[] Pois =
        {
            new QuestPoi
            {
                objectName = "POI - Casa das Tábuas - Recibo",
                dataAsset = "mesopotamia_writing_quest",
                position = new Vector3(59f, 1.9853106f, 95f),
                scale = Vector3.one,
                size = new Vector3(8f, 8f, 8f),
            },
            new QuestPoi
            {
                objectName = "POI - Comportas do Canal",
                dataAsset = "mesopotamia_irrigation_quest",
                position = new Vector3(132.62094f, 1.9639978f, 180f),
                scale = Vector3.one,
                size = new Vector3(12f, 8f, 10f),
            },
            new QuestPoi
            {
                objectName = "POI - Templo Branco Topo - Quest Templo",
                dataAsset = "mesopotamia_sky_quest",
                position = new Vector3(-76.558f, 12.34f, 150.142f),
                scale = new Vector3(3.2909f, 1f, 1f),
                size = new Vector3(10f, 8f, 12f),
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
        /// O POI da olaria, que o <c>explore.brickworks</c> precisa para existir.
        /// <para>
        /// <b>Build Map</b> passou a gerar este POI junto com os outros, mas rodar o Build Map
        /// derruba o braseiro da linha C e os componentes das linhas A e B. Este menu faz o mesmo
        /// trabalho sem rebuild: cria o asset de dados e o gatilho sob o container que já existe.
        /// </para>
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Setup Brickworks POI")]
        public static void SetupBrickworksPoi()
        {
            var container = FindPoiContainer();
            if (container == null)
            {
                Debug.LogWarning("[QuestPOI] nenhum PointOfInterestTrigger na cena; " +
                                 "abra Mesopotamia.unity antes de rodar isto.");
                return;
            }

            var info = Mesopotamia.MesopotamiaContent.Brickworks;
            string path = PoiFolder + info.Id + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<PointOfInterestData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<PointOfInterestData>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.id = info.Id;
            data.displayName = info.Name;
            data.facts = info.Facts;
            data.fallbackText = info.Fallback;
            data.onlyOnce = true;
            EditorUtility.SetDirty(data);

            // A olaria fica em (-44, 6); o POI segue o padrão da cena: caixa de 8 de altura,
            // centro 3 m acima do chão.
            var existing = container.Find("POI - " + info.Name);
            var go = existing != null ? existing.gameObject : new GameObject("POI - " + info.Name);
            go.transform.SetParent(container, false);
            var spot = new Vector2(-44f, 6f);
            float groundY = Mesopotamia.MesopotamiaProps.GroundAt(spot, 0f);
            go.transform.position = new Vector3(spot.x, groundY + 3f, spot.y);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            if (!go.TryGetComponent<BoxCollider>(out var box)) box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = Vector3.zero;
            box.size = new Vector3(10f, 8f, 10f);

            if (!go.TryGetComponent<PointOfInterestTrigger>(out var trigger))
                trigger = go.AddComponent<PointOfInterestTrigger>();
            var serialized = new SerializedObject(trigger);
            serialized.FindProperty("data").objectReferenceValue = data;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(go.scene);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[QuestPOI] '{go.name}' em {go.transform.position} com dados '{info.Id}'.", go);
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
