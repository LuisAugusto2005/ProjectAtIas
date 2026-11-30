using System.Collections.Generic;
using Atlas.Dialogue;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Builds Navin's speech bubble: a screen space overlay with a procedural panel whose tail points at Navin.
    /// Rebuilds the bubble in the Navig prefab and in scenes that own a copy.
    /// </summary>
    public static class NavigatorBubbleSetup
    {
        private const string PrefabPath = "Assets/_Atlas/Prefabs/Navig.prefab";
        private static readonly string[] ScenesWithOwnBubble = { "Assets/Scenes/POIScene.unity" };

        private const string FontFolder = "Assets/_Atlas/Fonts/VarelaRound";
        private const string FontFilePath = FontFolder + "/VarelaRound-Regular.ttf";
        private const string FontAssetPath = FontFolder + "/VarelaRound SDF.asset";
        private const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Palette taken from Navin's own textures: deep navy, pale cyan, gold and electric blue.
        private static readonly Color TextColor = new Color32(244, 250, 255, 255);

        [MenuItem("Atlas/Navigator/Rebuild Speech Bubble")]
        public static void Rebuild()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            TMP_FontAsset font = EnsureFont();

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (SpeechBubble bubble in root.GetComponentsInChildren<SpeechBubble>(true))
                    Build(bubble, font, BubbleLook.Navigator);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            foreach (string path in ScenesWithOwnBubble)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int built = 0;
                foreach (SpeechBubble bubble in Object.FindObjectsByType<SpeechBubble>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(bubble)) continue; // Updated through the prefab.
                    Build(bubble, font, BubbleLook.Navigator);
                    built++;
                }
                if (built == 0) continue;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Navin speech bubble rebuilt in " + PrefabPath + " and " + string.Join(", ", ScenesWithOwnBubble) +
                      ". The NPC bubble of a level wears the dialogue box instead and is rebuilt by that "+
                      "level's Setup Systems, not by this menu.");
        }

        /// <summary>Creates a static TMP font asset for Varela Round with Portuguese glyphs, or returns the existing one.</summary>
        public static TMP_FontAsset EnsureFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null) return existing;

            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontFilePath);
            if (source == null)
            {
                Debug.LogWarning("Varela Round is missing; the bubble falls back to LiberationSans.");
                return fallback;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            asset.name = "VarelaRound SDF";
            AssetDatabase.CreateAsset(asset, FontAssetPath);
            asset.material.name = "VarelaRound SDF Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            foreach (Texture2D texture in asset.atlasTextures)
            {
                texture.name = "VarelaRound SDF Atlas";
                AssetDatabase.AddObjectToAsset(texture, asset);
            }

            var characters = new System.Text.StringBuilder();
            for (int c = 32; c < 127; c++) characters.Append((char)c);
            for (int c = 160; c < 256; c++) characters.Append((char)c);
            characters.Append("–—‘’“”•…€Œœ");
            if (!asset.TryAddCharacters(characters.ToString(), out string missing) && !string.IsNullOrEmpty(missing))
                Debug.Log("Varela Round has no glyphs for: " + missing + " (they fall back to LiberationSans).");

            asset.atlasPopulationMode = AtlasPopulationMode.Static; // Keeps the asset stable in git.
            if (fallback != null) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>
        /// Builds, or rebuilds in place, a bubble in the open scene that belongs to nobody in
        /// particular: <c>WorldSpeech</c> re-aims it at whoever is speaking, so the follow target is
        /// deliberately left empty. Same panel, font and sorting order as Navin's.
        /// </summary>
        public static SpeechBubble BuildSceneBubble(Transform parent, string name, BubbleLook look)
        {
            Transform found = null;
            foreach (Transform child in parent)
                if (child.name == name) { found = child; break; }

            GameObject go = found != null
                ? found.gameObject
                : new GameObject(name, typeof(RectTransform), typeof(Canvas));
            if (found == null) go.transform.SetParent(parent, false);
            if (!go.TryGetComponent(out Canvas _)) go.AddComponent<Canvas>();
            if (!go.TryGetComponent(out SpeechBubble bubble)) bubble = go.AddComponent<SpeechBubble>();

            Build(bubble, look == BubbleLook.Npc ? BoxFont() : EnsureFont(), look);
            return bubble;
        }

        /// <summary>The dialogue box's font, so an NPC saying a line reads as the same surface.</summary>
        private static TMP_FontAsset BoxFont() =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);

        private static void Build(SpeechBubble bubble, TMP_FontAsset font, BubbleLook look)
        {
            GameObject go = bubble.gameObject;
            go.layer = 5;
            ResetToCodeDefaults(bubble);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // Under the dialogue UI (50) and the pause menu (100).
            canvas.pixelPerfect = false;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 |
                                               AdditionalCanvasShaderChannels.Normal |
                                               AdditionalCanvasShaderChannels.Tangent;

            if (!go.TryGetComponent(out CanvasScaler scaler)) scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (go.TryGetComponent(out GraphicRaycaster raycaster)) Object.DestroyImmediate(raycaster, true); // Never blocks clicks.

            var canvasRect = (RectTransform)go.transform;
            canvasRect.localRotation = Quaternion.identity;
            canvasRect.localScale = Vector3.one;

            for (int i = canvasRect.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(canvasRect.GetChild(i).gameObject, true);

            // Bubble root: positioned and scaled by SpeechBubble every frame.
            RectTransform panel = Rect("Bubble", canvasRect);
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(320f, 100f);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            RectTransform bodyRect = Stretch(Rect("Body", panel));
            NavigatorBubbleGraphic navBody = null;
            SpeechBubbleGraphic boxBody = null;
            if (look == BubbleLook.Npc)
            {
                // The dialogue box's own graphic, its own colour: one flat fill and a side tail. The
                // component reads the look off this, so there is no flag that can outlive a rebuild.
                boxBody = bodyRect.gameObject.AddComponent<SpeechBubbleGraphic>();
                boxBody.color = DialogueSceneSetup.Ink;
                boxBody.raycastTarget = false;
                boxBody.showTail = true;
            }
            else
            {
                navBody = bodyRect.gameObject.AddComponent<NavigatorBubbleGraphic>();
                navBody.raycastTarget = false;
                navBody.showTail = true;
            }

            RectTransform labelRect = Rect("Text", panel);
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            bool box = look == BubbleLook.Npc;
            Style(label, font, box ? 26f : 29f, box ? Color.white : TextColor);
            label.alignment = TextAlignmentOptions.TopLeft;
            label.lineSpacing = box ? 0f : 6f;
            label.text = "";

            var so = new SerializedObject(bubble);
            so.FindProperty("panel").objectReferenceValue = panel;
            so.FindProperty("group").objectReferenceValue = group;
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("body").objectReferenceValue = navBody;
            so.FindProperty("boxBody").objectReferenceValue = boxBody;

            var follow = so.FindProperty("followTarget").objectReferenceValue as Transform;
            Transform steady = follow != null && follow.parent != null && follow.parent.GetComponent<NavigatorFollower>() != null
                ? follow.parent
                : null;
            so.FindProperty("steadyAnchor").objectReferenceValue = steady;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bubble);
        }

        /// <summary>
        /// Code defaults do not reach components that already exist, so a rebuild resets the tuning to them,
        /// keeping only the follow target and the optional sound.
        /// </summary>
        private static void ResetToCodeDefaults(SpeechBubble bubble)
        {
            var before = new SerializedObject(bubble);
            Object follow = before.FindProperty("followTarget").objectReferenceValue;
            Object sound = before.FindProperty("appearSound").objectReferenceValue;
            float volume = before.FindProperty("appearVolume").floatValue;

            var temp = new GameObject("Bubble Defaults") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                EditorUtility.CopySerialized(temp.AddComponent<SpeechBubble>(), bubble);
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }

            var after = new SerializedObject(bubble);
            after.FindProperty("followTarget").objectReferenceValue = follow;
            after.FindProperty("appearSound").objectReferenceValue = sound;
            if (sound != null) after.FindProperty("appearVolume").floatValue = volume;
            after.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void Style(TextMeshProUGUI text, TMP_FontAsset font, float size, Color color)
        {
            if (font != null) text.font = font;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.color = color;
            text.raycastTarget = false;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
        }
    }
}
