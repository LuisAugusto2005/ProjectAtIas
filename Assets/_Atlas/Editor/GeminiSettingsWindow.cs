using System;
using Atlas.Gemini;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    public sealed class GeminiSettingsWindow : EditorWindow
    {
        private GeminiSettings settings;
        private string status;

        [MenuItem("Atlas/Gemini Settings")]
        public static void Open() => GetWindow<GeminiSettingsWindow>("Gemini Settings");

        private void OnEnable() => settings = GeminiSettings.LoadLocal();

        private void OnGUI()
        {
            settings = settings ?? GeminiSettings.LoadLocal();
            EditorGUILayout.LabelField("Gemini API", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("GEMINI_API_KEY takes precedence over the local key. Local settings are stored in UserSettings and excluded from version control.", MessageType.Info);
            settings.apiKey = EditorGUILayout.PasswordField("Local API key", settings.apiKey);
            settings.model = EditorGUILayout.TextField("Model", settings.model);
            EditorGUILayout.LabelField("Settings file", GeminiSettings.LocalPath, EditorStyles.wordWrappedLabel);
            if (GUILayout.Button("Save local settings"))
            {
                try
                {
                    GeminiSettings.Save(settings);
                    status = "Settings saved. New requests use these settings immediately.";
                }
                catch (Exception)
                {
                    status = "Settings could not be saved. Check file permissions.";
                }
            }
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
        }
    }
}
