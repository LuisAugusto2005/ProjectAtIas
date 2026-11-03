using System;
using Atlas.Gemini;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools
{
    public static class NavigatorGeminiSetup
    {
        [MenuItem("Atlas/Navigator/Configure Gemini Scenes")]
        public static void Configure()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureMenu();
            ConfigureNavigator();
            AssetDatabase.SaveAssets();
            Debug.Log("Gemini menu and Navigator scene configuration saved. No API key was serialized.");
        }

        private static void ConfigureMenu()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var service = UnityEngine.Object.FindFirstObjectByType<GeminiService>();
            if (service == null) throw new InvalidOperationException("The imported menu must contain the Gemini service.");
            service.gameObject.name = "Gemini";
            foreach (var region in UnityEngine.Object.FindObjectsByType<RegionHotspot>(FindObjectsSortMode.None))
                if (region.sceneToLoad == "POIScene")
                    Debug.Log("The imported region route to POIScene is preserved.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureNavigator()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/POIScene.unity");
            var brain = UnityEngine.Object.FindFirstObjectByType<NavigatorBrain>();
            if (brain == null) throw new InvalidOperationException("The imported Navigator brain is missing.");
            var serialized = new SerializedObject(brain);
            serialized.FindProperty("systemPrompt").stringValue = NavigatorBrain.DefaultSystemPrompt;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (player == null) throw new InvalidOperationException("The imported exploration player is missing.");
            // POI triggers filter by tag; the imported FBX instance has no Player tag override.
            player.gameObject.tag = "Player";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
