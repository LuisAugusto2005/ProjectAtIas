using System.Collections.Generic;
using System.IO;
using System.Linq;
using Atlas.Battle;
using Atlas.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Sets up the boss fight: TMP fonts (Cinzel, EB Garamond), the boss placeholder prefab with URP materials,
    /// the BattleDefinition asset, and the scene objects wired to the BossArena. Safe to run again: it reuses
    /// what exists and only rewires the arena events.
    /// </summary>
    public static class BattleSetup
    {
        private const string FontsFolder = "Assets/_Atlas/Fonts";
        private const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string BossFolder = "Assets/_Atlas/Models/Bosses/Mesopotamia/Placeholder";
        private const string BossModelPath = BossFolder + "/GilgameshPlaceholder.fbx";
        private const string BossPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Gilgamesh (Placeholder).prefab";
        private const string BattleAssetPath = "Assets/_Atlas/Levels/MesopotamiaBattle.asset";
        private const string ScenePath = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";
        private const string BattleObjectName = "Duelo de Memória";
        private const float BossScale = 2f; // the 1.8 m placeholder becomes a 3.6 m king

        [MenuItem("Atlas/Battle/Setup Mesopotamia Battle (open scene)")]
        public static void SetupOpenScene() => SetupScene(SceneManager.GetActiveScene());

        // Batch mode: -executeMethod Atlas.EditorTools.BattleSetup.SetupMesopotamia
        public static void SetupMesopotamia()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            SetupScene(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Rebuilds the prefab in place (same asset, so the scene instance keeps pointing at it).</summary>
        [MenuItem("Atlas/Battle/Rebuild Boss Placeholder Prefab")]
        public static void RebuildBossPrefab() => EnsureBossPrefab(true);

        private static void SetupScene(Scene scene)
        {
            var title = EnsureFont("Cinzel/Cinzel.ttf", "Cinzel/Cinzel SDF.asset", "Cinzel SDF");
            var body = EnsureFont("EBGaramond/EBGaramond.ttf", "EBGaramond/EBGaramond SDF.asset", "EBGaramond SDF");
            var bossPrefab = EnsureBossPrefab();
            var definition = EnsureDefinition();

            var arena = Object.FindObjectsByType<BossArena>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (arena == null)
            {
                Debug.LogError($"[Battle] No BossArena in scene '{scene.name}'.");
                return;
            }
            Transform parent = arena.transform.parent;

            var controller = Object.FindObjectsByType<BattleController>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (controller == null)
            {
                var go = new GameObject(BattleObjectName);
                go.transform.SetParent(parent, false);
                go.transform.position = arena.transform.position;
                controller = go.AddComponent<BattleController>();
                controller.ignoreQuestRequirements = true;
                controller.grantTestRewards = true;
            }

            var puppet = Object.FindObjectsByType<BossPuppet>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (puppet == null && bossPrefab != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, scene);
                instance.transform.SetParent(parent, true);
                Transform spawn = arena.BossSpawnPoint != null ? arena.BossSpawnPoint : arena.transform;
                instance.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
                puppet = instance.GetComponent<BossPuppet>();
            }

            controller.definition = definition;
            controller.boss = puppet;
            controller.bossPoint = arena.BossSpawnPoint;
            controller.respawnPoint = arena.PlayerStartPoint;
            controller.titleFont = title;
            controller.bodyFont = body;

            Wire(arena.onFightStarted, controller, nameof(BattleController.Begin), controller.Begin);
            Wire(controller.onVictory, arena, nameof(BossArena.Clear), arena.Clear);
            Wire(controller.onDefeat, arena, nameof(BossArena.ResetArena), arena.ResetArena);
            Wire(controller.onUnlocked, arena, nameof(BossArena.Arm), arena.Arm);

            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(arena);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Battle] '{controller.name}' set up in '{scene.name}' (boss: {(puppet != null ? puppet.name : "none")}).");
        }

        /// <summary>Adds a persistent listener once (removes an older copy of the same call first).</summary>
        private static void Wire(UnityEvent evt, Object target, string method, UnityAction call)
        {
            for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
                if (evt.GetPersistentTarget(i) == target && evt.GetPersistentMethodName(i) == method)
                    UnityEventTools.RemovePersistentListener(evt, i);
            UnityEventTools.AddPersistentListener(evt, call);
        }

        // ---------- data ----------

        private static BattleDefinition EnsureDefinition()
        {
            var existing = AssetDatabase.LoadAssetAtPath<BattleDefinition>(BattleAssetPath);
            if (existing != null) return existing;
            var definition = ScriptableObject.CreateInstance<BattleDefinition>();
            MesopotamiaBattleContent.Fill(definition);
            AssetDatabase.CreateAsset(definition, BattleAssetPath);
            AssetDatabase.SaveAssets();
            return definition;
        }

        // ---------- fonts ----------

        /// <summary>Static TMP font asset with Portuguese glyphs, or the existing one.</summary>
        private static TMP_FontAsset EnsureFont(string sourceFile, string assetFile, string assetName)
        {
            string assetPath = FontsFolder + "/" + assetFile;
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontsFolder + "/" + sourceFile);
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
            if (source == null)
            {
                Debug.LogWarning($"[Battle] Font {sourceFile} is missing; the battle HUD uses the default TMP font.");
                return fallback;
            }

            var asset = TMP_FontAsset.CreateFontAsset(source, 50, 7, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            asset.name = assetName;
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            foreach (var texture in asset.atlasTextures)
            {
                texture.name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(texture, asset);
            }
            var characters = new System.Text.StringBuilder();
            for (int c = 32; c < 127; c++) characters.Append((char)c);
            for (int c = 160; c < 256; c++) characters.Append((char)c);
            characters.Append("–—‘’“”•…×−·");
            if (!asset.TryAddCharacters(characters.ToString(), out string missing) && !string.IsNullOrEmpty(missing))
                Debug.Log($"[Battle] {assetName} has no glyphs for: {missing} (they fall back to LiberationSans).");
            asset.atlasPopulationMode = AtlasPopulationMode.Static; // keeps the asset stable in git
            if (fallback != null) asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        // ---------- boss placeholder ----------

        private static GameObject EnsureBossPrefab(bool rebuild = false)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            if (existing != null && !rebuild) return existing;
            if (!(AssetImporter.GetAtPath(BossModelPath) is ModelImporter importer))
            {
                Debug.LogWarning($"[Battle] {BossModelPath} not found. Run Tools/Blender/build_boss_placeholder.py first.");
                return null;
            }

            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();

            foreach (var material in AssetDatabase.LoadAllAssetsAtPath(BossModelPath).OfType<Material>().ToList())
            {
                var urp = BossMaterial(material.name);
                if (urp != null) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name), urp);
            }
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(BossModelPath);
            var root = new GameObject("Gilgamesh (placeholder)");
            var child = (GameObject)PrefabUtility.InstantiatePrefab(model);
            child.transform.SetParent(root.transform, false);
            child.transform.localScale = Vector3.one * BossScale;
            root.AddComponent<BossPuppet>();
            Directory.CreateDirectory(Path.GetDirectoryName(BossPrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>URP Lit, alpha-clipped and two-sided (cape, hair cards, eye and mouth decals), emission ready for hit flashes.</summary>
        private static Material BossMaterial(string name)
        {
            string texturePath = $"{BossFolder}/Textures/{name} Base Color.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) return null;
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter ti)
            {
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 256;
                ti.SaveAndReimport();
            }

            string folder = BossFolder + "/Materials";
            Directory.CreateDirectory(folder);
            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.2f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetFloat("_Cull", 0f);
            material.doubleSidedGI = true;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
