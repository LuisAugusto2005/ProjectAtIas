using System;
using System.Collections.Generic;
using System.Linq;
using Atlas.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Swaps the visible player model in the open scene for an outfit (Greek, Meso) animated by its own humanoid
    /// Animator with AtlasPlayer.controller. The placeholder object keeps its CharacterController, PlayerController
    /// and dialogue components; its renderers are hidden and its Animator is disabled at runtime.
    /// Batch: Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.PlayerVisualSetup.SetUpLevelsBatch -quit
    /// </summary>
    public static class PlayerVisualSetup
    {
        public const string GreeceScene = "Assets/_Atlas/CulturalScenes/Greece.unity";
        public const string MesopotamiaScene = "Assets/_Atlas/CulturalScenes/Mesopotamia.unity";
        public const string JapanScene = "Assets/_Atlas/CulturalScenes/Japan.unity";
        public const string BrazilScene = "Assets/_Atlas/CulturalScenes/Brazil.unity";
        private const string VisualSuffix = " Visual";
        // The CharacterController (skin width 0.08, capsule bottom 0.12 above the origin) rests the origin ~4 cm
        // under the ground; this puts the soles on it.
        private const float FootOffset = 0.04f;

        [MenuItem("Atlas/Player/Use Greek Model In Open Scene")]
        public static void UseGreekModel() => UseOutfit(PlayerCharacterAssets.Greek);

        [MenuItem("Atlas/Player/Use Meso Model In Open Scene")]
        public static void UseMesoModel() => UseOutfit(PlayerCharacterAssets.Meso);

        [MenuItem("Atlas/Player/Use Japan Model In Open Scene")]
        public static void UseJapanModel() => UseOutfit(PlayerCharacterAssets.Japan);

        [MenuItem("Atlas/Player/Use Brazil Model In Open Scene")]
        public static void UseBrazilModel() => UseOutfit(PlayerCharacterAssets.Brazil);

        [MenuItem("Atlas/Player/Restore Placeholder Model In Open Scene")]
        public static void RestorePlaceholder()
        {
            var player = FindPlayer();
            if (player == null) return;
            Undo.SetCurrentGroupName("Restore placeholder player model");
            RemoveVisuals(player);
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        }

        /// <summary>Rebuilds the shared assets, then puts each level's outfit in its scene (Greek in Greece, Meso in
        /// Mesopotamia, Japan in Japan when that scene exists) and saves them.</summary>
        public static void SetUpLevelsBatch()
        {
            PlayerCharacterAssets.EnsureAll(true);
            foreach (var (scene, outfit) in new[]
                     {
                         (GreeceScene, PlayerCharacterAssets.Greek), (MesopotamiaScene, PlayerCharacterAssets.Meso),
                         (JapanScene, PlayerCharacterAssets.Japan), (BrazilScene, PlayerCharacterAssets.Brazil),
                     })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null) continue;
                var opened = EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
                if (UseOutfit(outfit) == null) throw new Exception($"[PlayerVisual] Could not set up {outfit.name} in {scene}.");
                EditorSceneManager.SaveScene(opened);
            }
        }

        public static GameObject UseOutfit(PlayerCharacterAssets.Outfit outfit)
        {
            var player = FindPlayer();
            if (player == null)
            {
                Report("There is no PlayerController in the open scene.");
                return null;
            }
            PlayerCharacterAssets.EnsureAll(false);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(outfit.model);
            var controller = PlayerCharacterAssets.ControllerFor(outfit);
            var avatar = PlayerCharacterAssets.AvatarOf(outfit.model);
            if (model == null || controller == null || avatar == null || !avatar.isHuman)
            {
                Report($"Missing outfit model, humanoid avatar or controller for {outfit.name}. " +
                       "Run Tools/Blender/build_player_outfits.py and build_player_animations.py first.");
                return null;
            }

            Undo.SetCurrentGroupName($"Use {outfit.name} player model");
            RemoveVisuals(player);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, player.transform);
            Undo.RegisterCreatedObjectUndo(visual, $"Use {outfit.name} player model");
            visual.name = outfit.name + VisualSuffix;
            visual.transform.localPosition = new Vector3(0f, FootOffset, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            // WristPose falls back to name lookups for the placeholder; keep the outfit after its bones.
            visual.transform.SetAsLastSibling();
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = player.gameObject.layer;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            }

            var placeholder = new List<Renderer>();
            foreach (var r in player.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(visual.transform)) continue;
                Undo.RecordObject(r, "Hide placeholder model");
                r.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                placeholder.Add(r);
            }

            if (!visual.TryGetComponent(out Animator animator)) animator = Undo.AddComponent<Animator>(visual);
            Undo.RecordObject(animator, "Set up outfit animator");
            animator.runtimeAnimatorController = controller;
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

            var component = Undo.AddComponent<PlayerCharacterVisual>(visual);
            var so = new SerializedObject(component);
            so.FindProperty("animator").objectReferenceValue = animator;
            so.ApplyModifiedPropertiesWithoutUndo();
            component.hideRenderers = placeholder.ToArray();
            component.props = outfit.props.ToArray();
            component.walkClipSpeed = PlayerCharacterAssets.WalkSpeed;
            component.sprintClipSpeed = PlayerCharacterAssets.SprintSpeed;
            EditorUtility.SetDirty(component);
            SetUpBattle(visual, outfit);

            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            Selection.activeGameObject = visual;
            Debug.Log($"[PlayerVisual] '{visual.name}' added under '{player.name}' in '{player.gameObject.scene.name}' " +
                      $"({placeholder.Count} placeholder renderers hidden). Save the scene to keep it.");
            return visual;
        }

        /// <summary>
        /// The boss fight's animations on an outfit visual: its override controller (its own guard, attack and hit) and
        /// a PlayerBattleAnimation with its kit (weapon in hand, timings). Safe to run again on a visual already set up.
        /// </summary>
        public static void SetUpBattle(GameObject visual, PlayerCharacterAssets.Outfit outfit)
        {
            if (!visual.TryGetComponent(out Animator animator)) return;
            var controller = PlayerCharacterAssets.ControllerFor(outfit);
            if (controller != null && animator.runtimeAnimatorController != controller)
            {
                Undo.RecordObject(animator, "Set up battle animations");
                animator.runtimeAnimatorController = controller;
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            }
            var kit = PlayerCharacterAssets.KitFor(outfit);
            if (!visual.TryGetComponent(out PlayerBattleAnimation battle)) battle = Undo.AddComponent<PlayerBattleAnimation>(visual);
            Undo.RecordObject(battle, "Set up battle animations");
            battle.Configure(kit, animator);
            EditorUtility.SetDirty(battle);
            if (kit == null) Debug.LogWarning($"[PlayerVisual] No battle kit for {outfit.name}: the fight runs without its animations.");
        }

        /// <summary>
        /// Rebuilds the battle assets and puts them on each level's existing outfit visual, in place: the visual is not
        /// recreated, so what the narrative setups wired to its weapons (QuestNodeActivator) stays wired.
        /// Batch: Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.PlayerVisualSetup.SetUpBattleInLevels -quit
        /// </summary>
        [MenuItem("Atlas/Player/Set Up Battle Animations In Levels")]
        public static void SetUpBattleInLevels()
        {
            PlayerCharacterAssets.EnsureAll(true);
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var (scene, outfit) in new[]
                     {
                         (GreeceScene, PlayerCharacterAssets.Greek), (MesopotamiaScene, PlayerCharacterAssets.Meso),
                         (JapanScene, PlayerCharacterAssets.Japan), (BrazilScene, PlayerCharacterAssets.Brazil),
                     })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null) continue;
                var opened = EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
                var visual = FindPlayer()?.GetComponentsInChildren<PlayerCharacterVisual>(true)
                    .FirstOrDefault(v => v.name == outfit.name + VisualSuffix);
                if (visual == null)
                {
                    Debug.LogWarning($"[PlayerVisual] {scene}: no '{outfit.name}{VisualSuffix}' under the player; skipped.");
                    continue;
                }
                SetUpBattle(visual.gameObject, outfit);
                EditorSceneManager.MarkSceneDirty(opened);
                EditorSceneManager.SaveScene(opened);
                Debug.Log($"[PlayerVisual] {scene}: battle animations on '{visual.name}'.");
            }
        }

        private static PlayerController FindPlayer() =>
            Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);

        /// <summary>Removes outfit visuals (current ones and the old RetargetedVisual setup) and shows the placeholder.</summary>
        private static void RemoveVisuals(PlayerController player)
        {
            var doomed = new List<GameObject>();
            foreach (Transform child in player.transform)
            {
                bool outfit = child.GetComponent<PlayerCharacterVisual>() != null
                              || child.GetComponents<MonoBehaviour>().Any(m => m != null && m.GetType().Name == "RetargetedVisual")
                              || GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0
                              || child.name.EndsWith(VisualSuffix);
                if (outfit) doomed.Add(child.gameObject);
            }
            // Visuals are prefab instances added under the player instance: destroy that child itself (its outermost
            // prefab root could be the player).
            foreach (var go in doomed)
                Undo.DestroyObjectImmediate(go);

            foreach (var r in player.GetComponentsInChildren<Renderer>(true))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(r))
                {
                    var enabled = new SerializedObject(r).FindProperty("m_Enabled");
                    if (enabled != null && enabled.prefabOverride)
                    {
                        PrefabUtility.RevertPropertyOverride(enabled, InteractionMode.UserAction);
                        continue;
                    }
                }
                if (!r.enabled)
                {
                    Undo.RecordObject(r, "Show placeholder model");
                    r.enabled = true;
                }
            }
        }

        private static void Report(string message)
        {
            Debug.LogWarning("[PlayerVisual] " + message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Player model", message, "OK");
        }
    }
}
