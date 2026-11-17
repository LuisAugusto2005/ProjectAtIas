using System;
using System.Linq;
using Atlas.Core;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>Inspector do LevelDefinition com uma seção extra para criar Quests.</summary>
    [CustomEditor(typeof(LevelDefinition))]
    public sealed class LevelDefinitionEditor : Editor
    {
        private LevelDefinition Level => (LevelDefinition)target;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.propertyPath == "quests") continue;
                EditorGUILayout.PropertyField(iterator, true);
            }

            EditorGUILayout.Space(12f);
            DrawQuests();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawQuests()
        {
            var quests = serializedObject.FindProperty("quests");
            EditorGUILayout.LabelField("Quests", EditorStyles.boldLabel);

            string[] nodeIds = Level.nodes.Select(n => n.id).ToArray();
            var previewState = new QuestState();

            for (int qi = 0; qi < quests.arraySize; qi++)
            {
                var quest = quests.GetArrayElementAtIndex(qi);
                var idProp = quest.FindPropertyRelative("id");
                var titleProp = quest.FindPropertyRelative("title");
                var subQuests = quest.FindPropertyRelative("subQuests");

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                quest.isExpanded = EditorGUILayout.Foldout(quest.isExpanded,
                    string.IsNullOrEmpty(idProp.stringValue) ? "(sem id)" : idProp.stringValue, true);
                GUILayout.FlexibleSpace();
                bool removeQuest = GUILayout.Button("Remover quest", GUILayout.Width(110f));
                EditorGUILayout.EndHorizontal();

                if (removeQuest)
                {
                    EditorGUILayout.EndVertical();
                    quests.DeleteArrayElementAtIndex(qi);
                    break; // array changed under us; the rest redraws next frame
                }

                if (quest.isExpanded)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(idProp);
                    EditorGUILayout.PropertyField(titleProp);
                    DrawSubQuests(subQuests, nodeIds, previewState);
                    EditorGUI.indentLevel--;
                }
                EditorGUILayout.EndVertical();
            }

            if (GUILayout.Button("+ Quest"))
            {
                quests.arraySize++;
                var added = quests.GetArrayElementAtIndex(quests.arraySize - 1);
                added.FindPropertyRelative("id").stringValue = "";
                added.FindPropertyRelative("title").stringValue = "";
                added.FindPropertyRelative("subQuests").arraySize = 0;
                added.isExpanded = true;
            }
        }

        private void DrawSubQuests(SerializedProperty subQuests, string[] nodeIds, QuestState previewState)
        {
            for (int si = 0; si < subQuests.arraySize; si++)
            {
                var subQuest = subQuests.GetArrayElementAtIndex(si);
                var idProp = subQuest.FindPropertyRelative("id");
                var titleProp = subQuest.FindPropertyRelative("title");
                var nodeIdsProp = subQuest.FindPropertyRelative("nodeIds");

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                string label = string.IsNullOrEmpty(idProp.stringValue) ? "(sem id)" : idProp.stringValue;
                subQuest.isExpanded = EditorGUILayout.Foldout(subQuest.isExpanded, label, true);
                GUILayout.FlexibleSpace();
                EditorGUILayout.LabelField(PreviewStatus(previewState, subQuest), GUILayout.Width(70f));
                bool removeSubQuest = GUILayout.Button("Remover", GUILayout.Width(80f));
                EditorGUILayout.EndHorizontal();

                if (removeSubQuest)
                {
                    EditorGUILayout.EndVertical();
                    subQuests.DeleteArrayElementAtIndex(si);
                    return; // array changed under us; the rest redraws next frame
                }

                if (subQuest.isExpanded)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(idProp);
                    EditorGUILayout.PropertyField(titleProp);
                    DrawNodeIds(nodeIdsProp, nodeIds);
                    EditorGUI.indentLevel--;
                }
                EditorGUILayout.EndVertical();
            }

            if (GUILayout.Button("+ Subquest"))
            {
                subQuests.arraySize++;
                var added = subQuests.GetArrayElementAtIndex(subQuests.arraySize - 1);
                added.FindPropertyRelative("id").stringValue = "";
                added.FindPropertyRelative("title").stringValue = "";
                added.FindPropertyRelative("nodeIds").arraySize = 0;
                added.isExpanded = true;
            }
        }

        private void DrawNodeIds(SerializedProperty nodeIdsProp, string[] nodeIds)
        {
            EditorGUILayout.LabelField("Etapas (nós, em ordem)");
            if (nodeIds.Length == 0)
            {
                EditorGUILayout.HelpBox("Este level não tem nós ainda.", MessageType.Info);
                return;
            }

            for (int ni = 0; ni < nodeIdsProp.arraySize; ni++)
            {
                var element = nodeIdsProp.GetArrayElementAtIndex(ni);
                EditorGUILayout.BeginHorizontal();
                int current = Array.IndexOf(nodeIds, element.stringValue);
                int selected = EditorGUILayout.Popup(current, nodeIds);
                if (selected >= 0) element.stringValue = nodeIds[selected];
                bool removeStep = GUILayout.Button("-", GUILayout.Width(24f));
                EditorGUILayout.EndHorizontal();
                if (removeStep) { nodeIdsProp.DeleteArrayElementAtIndex(ni); return; }
            }

            if (GUILayout.Button("+ etapa"))
            {
                nodeIdsProp.arraySize++;
                nodeIdsProp.GetArrayElementAtIndex(nodeIdsProp.arraySize - 1).stringValue = nodeIds[0];
            }
        }

        // Builds a plain SubQuestDefinition from the serialized values so the status can be computed
        // against an empty QuestState, just as a quick "is this chain reachable" sanity check in the editor.
        private string PreviewStatus(QuestState state, SerializedProperty subQuestProp)
        {
            var subQuest = new SubQuestDefinition
            {
                id = subQuestProp.FindPropertyRelative("id").stringValue,
                title = subQuestProp.FindPropertyRelative("title").stringValue,
                nodeIds = ReadStringArray(subQuestProp.FindPropertyRelative("nodeIds"))
            };
            return QuestProgress.SubQuestStatus(Level, state, subQuest).ToString();
        }

        private static string[] ReadStringArray(SerializedProperty arrayProp)
        {
            var values = new string[arrayProp.arraySize];
            for (int i = 0; i < values.Length; i++) values[i] = arrayProp.GetArrayElementAtIndex(i).stringValue;
            return values;
        }
    }
}
