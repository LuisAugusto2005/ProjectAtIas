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
        private const string ScenePath = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";

        /// <summary>What differs between levels: the asset, the boss prefab (same placeholder model, own tint), the names.</summary>
        private sealed class LevelConfig
        {
            public string definitionPath, bossPrefabPath, bossRootName, objectName;
            public float bossScale;
            public Color? bossTint; // multiplies the placeholder's textures; null = as drawn
            public System.Action<BattleDefinition> fill;
            public bool questGated; // real run: the duel waits for its node instead of the test switches
        }

        private static readonly LevelConfig MesoConfig = new LevelConfig
        {
            definitionPath = "Assets/_Atlas/Levels/MesopotamiaBattle.asset",
            bossPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Gilgamesh (Placeholder).prefab",
            bossRootName = "Gilgamesh (placeholder)",
            objectName = "Duelo de Memória",
            bossScale = 2f, // the 1.8 m placeholder becomes a 3.6 m king
            fill = MesopotamiaBattleContent.Fill,
        };

        private static readonly LevelConfig JapanConfig = new LevelConfig
        {
            definitionPath = "Assets/_Atlas/Levels/JapanBattle.asset",
            bossPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Susanoo (Placeholder).prefab",
            bossRootName = "Susanoo (placeholder)",
            objectName = "Duelo de Serenidade",
            bossScale = 2f,
            bossTint = new Color(0.5f, 0.55f, 0.85f), // storm grey and indigo; the real model replaces this
            fill = JapanBattleContent.Fill,
            questGated = true,
        };

        private static readonly LevelConfig GreeceConfig = new LevelConfig
        {
            definitionPath = "Assets/_Atlas/Levels/GreeceBattle.asset",
            bossPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Zeus (Placeholder).prefab",
            bossRootName = "Zeus (placeholder)",
            objectName = "Duelo de Coragem",
            bossScale = 2.1f,
            bossTint = new Color(0.95f, 0.9f, 0.78f), // marble white and a little gold; the real model replaces this
            fill = GreeceBattleContent.Fill,
            questGated = true,
        };

        [MenuItem("Atlas/Battle/Setup Mesopotamia Battle (open scene)")]
        public static void SetupOpenScene() => SetupScene(SceneManager.GetActiveScene(), MesoConfig);

        [MenuItem("Atlas/Battle/Setup Japan Battle (open scene)")]
        public static void SetupJapanOpenScene() => SetupJapanScene(SceneManager.GetActiveScene());

        [MenuItem("Atlas/Battle/Setup Greece Battle (open scene)")]
        public static void SetupGreeceOpenScene() => SetupGreeceScene(SceneManager.GetActiveScene());

        /// <summary>The Zeus duel in <paramref name="scene"/>. Does not save: the Greece scene builder calls it at the end of its build.</summary>
        public static void SetupGreeceScene(Scene scene) => SetupScene(scene, GreeceConfig);

        /// <summary>The Susanoo duel in <paramref name="scene"/>. Does not save: the Japan scene builder calls it at the end of its build.</summary>
        public static void SetupJapanScene(Scene scene) => SetupScene(scene, JapanConfig);

        // Batch mode: -executeMethod Atlas.EditorTools.BattleSetup.SetupMesopotamia
        public static void SetupMesopotamia()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            SetupScene(scene, MesoConfig);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Rebuilds the prefab in place (same asset, so the scene instance keeps pointing at it).</summary>
        [MenuItem("Atlas/Battle/Rebuild Boss Placeholder Prefab")]
        public static void RebuildBossPrefab() => EnsureBossPrefab(MesoConfig, true);

        private static void SetupScene(Scene scene, LevelConfig config)
        {
            var title = EnsureFont("Cinzel/Cinzel.ttf", "Cinzel/Cinzel SDF.asset", "Cinzel SDF");
            var body = EnsureFont("EBGaramond/EBGaramond.ttf", "EBGaramond/EBGaramond SDF.asset", "EBGaramond SDF");
            var bossPrefab = EnsureBossPrefab(config);
            var definition = EnsureDefinition(config);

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
                var go = new GameObject(config.objectName);
                go.transform.SetParent(parent, false);
                go.transform.position = arena.transform.position;
                controller = go.AddComponent<BattleController>();
                controller.ignoreQuestRequirements = true;
                controller.grantTestRewards = true;
            }
            if (config.questGated)
            {
                // The arena stays disarmed in the scene (like Mesopotamia's); onUnlocked arms it once the battle node's requirements are met.
                controller.ignoreQuestRequirements = false;
                controller.grantTestRewards = false;
                controller.battleNode = "battle";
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

        private static BattleDefinition EnsureDefinition(LevelConfig config)
        {
            var existing = AssetDatabase.LoadAssetAtPath<BattleDefinition>(config.definitionPath);
            if (existing != null) return existing;
            var definition = ScriptableObject.CreateInstance<BattleDefinition>();
            config.fill(definition);
            AssetDatabase.CreateAsset(definition, config.definitionPath);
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

        private static GameObject EnsureBossPrefab(LevelConfig config, bool rebuild = false)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(config.bossPrefabPath);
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
            var root = new GameObject(config.bossRootName);
            var child = (GameObject)PrefabUtility.InstantiatePrefab(model);
            child.transform.SetParent(root.transform, false);
            child.transform.localScale = Vector3.one * config.bossScale;
            if (config.bossTint.HasValue) Tint(child, config.bossTint.Value, config.bossRootName);
            root.AddComponent<BossPuppet>();
            Directory.CreateDirectory(Path.GetDirectoryName(config.bossPrefabPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, config.bossPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Gives this boss its own copy of each material, multiplied by <paramref name="tint"/>, so the shared placeholder stays as drawn.</summary>
        private static void Tint(GameObject model, Color tint, string bossName)
        {
            string folder = BossFolder + "/Materials/" + bossName;
            Directory.CreateDirectory(folder);
            var copies = new Dictionary<string, Material>();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    if (!copies.TryGetValue(shared[i].name, out var copy))
                    {
                        string path = $"{folder}/{shared[i].name}.mat";
                        copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (copy == null)
                        {
                            copy = new Material(shared[i]);
                            AssetDatabase.CreateAsset(copy, path);
                        }
                        copy.SetColor("_BaseColor", tint);
                        EditorUtility.SetDirty(copy);
                        copies[shared[i].name] = copy;
                    }
                    shared[i] = copy;
                }
                renderer.sharedMaterials = shared;
            }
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
