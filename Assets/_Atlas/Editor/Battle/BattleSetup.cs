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
    /// Sets up the boss fight: TMP fonts (Cinzel, EB Garamond), the boss prefab (the boss's own model, see
    /// <see cref="BossModels"/>), the BattleDefinition asset, and the scene objects wired to the BossArena. Safe to run
    /// again: it reuses what exists, swaps an outdated body inside the prefab and only rewires the arena events.
    /// </summary>
    public static class BattleSetup
    {
        private const string FontsFolder = "Assets/_Atlas/Fonts";
        private const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string ScenePath = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";

        /// <summary>What differs between levels: the asset, the boss and its prefab, the names.</summary>
        private sealed class LevelConfig
        {
            public string definitionPath, bossPrefabPath, bossRootName, objectName;
            public string placeholderPrefabPath; // the prefab's old name: moved (same GUID) so the scene keeps its instance
            public BossModels.Boss boss;
            public float bossScale; // the model's body is 1.75 m
            public System.Action<BattleDefinition> fill;
            public bool questGated; // real run: the duel waits for its node instead of the test switches
        }

        private static readonly LevelConfig MesoConfig = new LevelConfig
        {
            definitionPath = "Assets/_Atlas/Levels/MesopotamiaBattle.asset",
            bossPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Gilgamesh.prefab",
            placeholderPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Gilgamesh (Placeholder).prefab",
            bossRootName = "Gilgamesh",
            objectName = "Duelo de Memória",
            boss = BossModels.Boss.Gilgamesh,
            bossScale = 2f, // a 3.5 m king
            fill = MesopotamiaBattleContent.Fill,
        };

        private static readonly LevelConfig JapanConfig = new LevelConfig
        {
            definitionPath = "Assets/_Atlas/Levels/JapanBattle.asset",
            bossPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Susanoo.prefab",
            placeholderPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Susanoo (Placeholder).prefab",
            bossRootName = "Susanoo",
            objectName = "Duelo de Serenidade",
            boss = BossModels.Boss.Susanoo,
            bossScale = 2f,
            fill = JapanBattleContent.Fill,
            questGated = true,
        };

        private static readonly LevelConfig GreeceConfig = new LevelConfig
        {
            definitionPath = "Assets/_Atlas/Levels/GreeceBattle.asset",
            bossPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Zeus.prefab",
            placeholderPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Zeus (Placeholder).prefab",
            bossRootName = "Zeus",
            objectName = "Duelo de Coragem",
            boss = BossModels.Boss.Zeus,
            bossScale = 2.1f,
            fill = GreeceBattleContent.Fill,
            questGated = true,
        };

        private static readonly LevelConfig BrazilConfig = new LevelConfig
        {
            definitionPath = "Assets/_Atlas/Levels/BrazilBattle.asset",
            bossPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Tupa.prefab",
            placeholderPrefabPath = "Assets/_Atlas/Prefabs/Bosses/Tupa (Placeholder).prefab",
            bossRootName = "Tupã",
            objectName = "Duelo do Trovão",
            boss = BossModels.Boss.Tupa,
            bossScale = 2.2f,
            fill = BrazilBattleContent.Fill,
            questGated = true,
        };

        [MenuItem("Atlas/Battle/Setup Mesopotamia Battle (open scene)")]
        public static void SetupOpenScene() => SetupScene(SceneManager.GetActiveScene(), MesoConfig);

        [MenuItem("Atlas/Battle/Setup Japan Battle (open scene)")]
        public static void SetupJapanOpenScene() => SetupJapanScene(SceneManager.GetActiveScene());

        [MenuItem("Atlas/Battle/Setup Greece Battle (open scene)")]
        public static void SetupGreeceOpenScene() => SetupGreeceScene(SceneManager.GetActiveScene());

        [MenuItem("Atlas/Battle/Setup Brazil Battle (open scene)")]
        public static void SetupBrazilOpenScene() => SetupBrazilScene(SceneManager.GetActiveScene());

        /// <summary>The Zeus duel in <paramref name="scene"/>. Does not save: the Greece scene builder calls it at the end of its build.</summary>
        public static void SetupGreeceScene(Scene scene) => SetupScene(scene, GreeceConfig);

        /// <summary>The Susanoo duel in <paramref name="scene"/>. Does not save: the Japan scene builder calls it at the end of its build.</summary>
        public static void SetupJapanScene(Scene scene) => SetupScene(scene, JapanConfig);

        /// <summary>The Tupã duel in <paramref name="scene"/>. Does not save: the Brazil narrative setup calls it.</summary>
        public static void SetupBrazilScene(Scene scene) => SetupScene(scene, BrazilConfig);

        /// <summary>The Gilgamesh duel in <paramref name="scene"/>. Does not save.</summary>
        public static void SetupMesopotamiaScene(Scene scene) => SetupScene(scene, MesoConfig);

        // Batch mode: -executeMethod Atlas.EditorTools.BattleSetup.SetupMesopotamia
        public static void SetupMesopotamia()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            SetupScene(scene, MesoConfig);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Puts each boss's current model into its prefab (same assets, so the scene instances keep pointing at them).</summary>
        [MenuItem("Atlas/Battle/Rebuild Boss Prefabs")]
        public static void RebuildBossPrefabs()
        {
            foreach (var config in new[] { MesoConfig, JapanConfig, GreeceConfig, BrazilConfig }) EnsureBossPrefab(config);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Renames the scene's instance of the boss prefab (it still carries the placeholder's name as an override).</summary>
        private static void NameBossInstance(BossPuppet puppet, LevelConfig config)
        {
            if (puppet == null || puppet.gameObject.name == config.bossRootName) return;
            puppet.gameObject.name = config.bossRootName;
            if (PrefabUtility.IsPartOfPrefabInstance(puppet.gameObject)) PrefabUtility.RecordPrefabInstancePropertyModifications(puppet.gameObject);
            EditorUtility.SetDirty(puppet.gameObject);
        }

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
            NameBossInstance(puppet, config);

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

        // ---------- boss prefab ----------

        /// <summary>
        /// The boss prefab: a root with the <see cref="BossPuppet"/> and the boss model as its only child, scaled up.
        /// An existing prefab is edited in place (root and puppet keep their ids, so the scene's instance and the
        /// controller's reference survive); a body that is not the current model (the old placeholder) is replaced.
        /// </summary>
        private static GameObject EnsureBossPrefab(LevelConfig config)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(config.bossPrefabPath) == null
                && AssetDatabase.LoadAssetAtPath<GameObject>(config.placeholderPrefabPath) != null)
            {
                string error = AssetDatabase.MoveAsset(config.placeholderPrefabPath, config.bossPrefabPath);
                if (!string.IsNullOrEmpty(error)) Debug.LogError($"[Battle] Could not rename {config.placeholderPrefabPath}: {error}");
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(config.bossPrefabPath) == null)
            {
                var root = new GameObject(config.bossRootName);
                root.AddComponent<BossPuppet>();
                Directory.CreateDirectory(Path.GetDirectoryName(config.bossPrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root, config.bossPrefabPath);
                Object.DestroyImmediate(root);
            }

            var model = BossModels.Model(config.boss);
            if (model == null) return AssetDatabase.LoadAssetAtPath<GameObject>(config.bossPrefabPath);
            var contents = PrefabUtility.LoadPrefabContents(config.bossPrefabPath);
            try
            {
                contents.name = config.bossRootName;
                if (!contents.TryGetComponent(out BossPuppet _)) contents.AddComponent<BossPuppet>();
                foreach (var child in contents.transform.Cast<Transform>().ToList())
                    if (child.name != "Model") Object.DestroyImmediate(child.gameObject);
                BossModels.Visual(contents.transform, config.boss, config.bossScale);
                PrefabUtility.SaveAsPrefabAsset(contents, config.bossPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(config.bossPrefabPath);
        }
    }
}
