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

        /// <summary>Adiciona as HUDs de jogo na cena atual: tracker, aviso de memória e item na mão.</summary>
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
            // Compartilham o objeto e a linguagem de HoloStyle.Holo: o tracker fica no topo
            // direito, o item na mão na direita inferior, e o aviso de memória passa pelo centro.
            int added = 0;
            if (go.GetComponent<QuestTrackerUI>() == null) { go.AddComponent<QuestTrackerUI>(); added++; }
            if (go.GetComponent<MemoryToast>() == null) { go.AddComponent<MemoryToast>(); added++; }
            if (go.GetComponent<CarriedItemHud>() == null) { go.AddComponent<CarriedItemHud>(); added++; }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[QuestTracker] '{ObjectName}' em '{scene.name}': {added} HUDs adicionadas.");
        }
    }
}
