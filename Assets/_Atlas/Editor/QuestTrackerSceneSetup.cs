using Atlas.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atlas.EditorTools
{
    public static class QuestTrackerSceneSetup
    {
        private const string ObjectName = "Level Session";

        /// <summary>Adiciona o QuestTrackerUI na cena atual.</summary>
        [MenuItem("Atlas/Quest Tracker/Add To Current Scene")]
        public static void AddToCurrentScene() => AddTo(SceneManager.GetActiveScene());

        // Batch mode entry point: -executeMethod Atlas.EditorTools.QuestTrackerSceneSetup.SetupMesopotamia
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
            if (go.GetComponent<QuestTrackerUI>() == null) go.AddComponent<QuestTrackerUI>();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[QuestTracker] '{ObjectName}' set up in scene '{scene.name}'.");
        }
    }
}
