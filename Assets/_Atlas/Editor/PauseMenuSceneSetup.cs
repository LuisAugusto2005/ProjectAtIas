using Atlas.Core;
using Atlas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atlas.EditorTools
{
    public static class PauseMenuSceneSetup
    {
        private const string ObjectName = "Level Session";

        /// <summary>Adds LevelSession + PauseMenuController to the open scene, using the LevelDefinition named like the scene.</summary>
        [MenuItem("Atlas/Pause Menu/Add To Current Scene")]
        public static void AddToCurrentScene() => AddTo(SceneManager.GetActiveScene());

        // Batch mode entry point: -executeMethod Atlas.EditorTools.PauseMenuSceneSetup.SetupMesopotamia
        public static void SetupMesopotamia()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Atlas/CulturalScenes/Mesopotamia.unity");
            AddTo(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void AddTo(Scene scene)
        {
            var existing = GameObject.Find(ObjectName);
            var go = existing != null ? existing : new GameObject(ObjectName);
            if (!go.TryGetComponent(out LevelSession session)) session = go.AddComponent<LevelSession>();
            if (go.GetComponent<PauseMenuController>() == null) go.AddComponent<PauseMenuController>();

            var serialized = new SerializedObject(session);
            var definition = serialized.FindProperty("definition");
            if (definition.objectReferenceValue == null)
            {
                definition.objectReferenceValue = FindLevel(scene.name);
                if (definition.objectReferenceValue == null)
                    Debug.LogWarning($"[PauseMenu] No LevelDefinition named '{scene.name}'. Assign one on '{ObjectName}' for the Navigator chat.");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[PauseMenu] '{ObjectName}' set up in scene '{scene.name}'.");
        }

        private static LevelDefinition FindLevel(string sceneName)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:LevelDefinition " + sceneName))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (level != null && level.name == sceneName) return level;
            }
            return null;
        }
    }
}
