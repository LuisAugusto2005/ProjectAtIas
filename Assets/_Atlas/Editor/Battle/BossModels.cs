using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// The four bosses' own models (Tools/Blender/build_bosses.py turns the team's GLBs into
    /// <c>Models/Bosses/&lt;Region&gt;/&lt;Name&gt;.fbx</c> plus a Textures folder). One place imports them with URP
    /// materials and puts them under a parent, for the duel prefab (<see cref="BattleSetup"/>) and for the boss
    /// standing in the story after the duel (the level setups). The models keep their own textures: never recolour them.
    /// <para>
    /// The four share one skeleton, so they share one set of clips (<c>Models/Bosses/Clips/BossClips.fbx</c>, made by the
    /// same script from the animator's files in <c>Models/Bosses/Anims</c>) and one controller, <c>Boss.controller</c>:
    /// Idle loops, and the triggers <see cref="Atlas.Battle.BossPuppet"/> fires (Attack, Cast, Hit, Stagger, Defeat) play
    /// their clip and go back to Idle, except Defeat, which stays down. A clip that does not exist yet simply has no state.
    /// </para>
    /// </summary>
    public static class BossModels
    {
        public enum Boss { Gilgamesh, Susanoo, Zeus, Tupa }

        private const string Root = "Assets/_Atlas/Models/Bosses";
        private const string ImportMarker = "atlas-boss-model-v2"; // v2: rigged, generic
        private const string ClipsPath = Root + "/Clips/BossClips.fbx";
        private const string ControllerPath = Root + "/Clips/Boss.controller";
        private static readonly string[] Actions = { "Attack", "Cast", "Hit", "Stagger", "Defeat" };
        private static AnimatorController controller;

        public static string Folder(Boss boss)
        {
            switch (boss)
            {
                case Boss.Gilgamesh: return Root + "/Mesopotamia";
                case Boss.Susanoo: return Root + "/Japan";
                case Boss.Zeus: return Root + "/Greece";
                default: return Root + "/Brazil";
            }
        }

        public static string ModelPath(Boss boss) => $"{Folder(boss)}/{boss}.fbx";

        private const string Scenes = "Assets/_Atlas/CulturalScenes/";

        /// <summary>
        /// Puts the current models into the four levels without rebuilding them: the duel prefab (and the scene's
        /// instance name), and the boss who stands in the story after the duel, at the size its level setup uses.
        /// The level setups do the same on their next run. Batch: -executeMethod Atlas.EditorTools.BossModels.ApplyToLevels
        /// </summary>
        [MenuItem("Atlas/Battle/Apply Boss Models To Levels")]
        public static void ApplyToLevels()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BattleSetup.RebuildBossPrefabs();
            Apply("Mesopotamia", BattleSetup.SetupMesopotamiaScene, "Gilgamesh (Muralha)", Boss.Gilgamesh, 1f, false);
            Apply("Japan", BattleSetup.SetupJapanScene, "Susanoo (Palco)", Boss.Susanoo, 1.7f, false);
            Apply("Greece", BattleSetup.SetupGreeceScene, "Zeus (Templo)", Boss.Zeus, 1.8f, false);
            Apply("Brazil", BattleSetup.SetupBrazilScene, "Tupã", Boss.Tupa, 1.7f, true);
            AssetDatabase.SaveAssets();
        }

        private static void Apply(string level, System.Action<UnityEngine.SceneManagement.Scene> setupDuel, string npcName,
            Boss boss, float scale, bool wasVillager)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scenes + level + ".unity");
            setupDuel(scene);
            var npc = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name == npcName && !t.TryGetComponent(out Atlas.Battle.BossPuppet _));
            if (npc == null) Debug.LogWarning($"[Boss] {level}: no '{npcName}' in the scene; the story's {boss} keeps no body.");
            else
            {
                if (wasVillager)
                {
                    var villager = npc.Find("Animated Model");
                    if (villager != null) Object.DestroyImmediate(villager.gameObject);
                    if (npc.TryGetComponent(out CapsuleCollider capsule))
                    {
                        capsule.center = new Vector3(0f, 1.6f, 0f);
                        capsule.height = 3.2f;
                        capsule.radius = 0.6f;
                    }
                }
                Visual(npc, boss, scale);
                EditorUtility.SetDirty(npc.gameObject);
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Boss] {level}: {boss} applied.");
        }

        /// <summary>The imported model, set up once: generic rig, no clips of its own, URP materials from its textures.</summary>
        public static GameObject Model(Boss boss)
        {
            string path = ModelPath(boss);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                Debug.LogWarning($"[Boss] {path} not found. Run Tools/Blender/build_bosses.py first.");
                return null;
            }
            // A part added to the model later (Gilgamesh's ArmorCape) brings a material nobody mapped yet.
            var mapped = importer.GetExternalObjectMap().Keys.Select(k => k.name);
            bool unmapped = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Any(m => !mapped.Contains(m.name));
            if (importer.userData != ImportMarker || unmapped)
            {
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();

                foreach (var material in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToList())
                {
                    var urp = UrpMaterial(boss, material.name);
                    if (urp != null) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name), urp);
                    else Debug.LogWarning($"[Boss] {boss}: no texture for material '{material.name}'.");
                }
                importer.userData = ImportMarker;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>
        /// The boss model as the child "Model" of <paramref name="parent"/>, replacing whatever body was there
        /// (the old placeholder, a generic villager). Feet on the parent's origin, facing its forward.
        /// </summary>
        public static Transform Visual(Transform parent, Boss boss, float scale, string childName = "Model")
        {
            var model = Model(boss);
            if (model == null) return null;
            var visual = parent.Find(childName);
            if (visual != null && PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject) != model)
            {
                Object.DestroyImmediate(visual.gameObject);
                visual = null;
            }
            if (visual == null)
            {
                visual = ((GameObject)PrefabUtility.InstantiatePrefab(model, parent)).transform;
                visual.name = childName;
            }
            visual.localPosition = Vector3.up * Lift(boss) * scale;
            visual.localRotation = model.transform.localRotation; // the FBX root carries its own axis fix
            visual.localScale = Vector3.one * scale;
            if (!visual.TryGetComponent(out Animator animator)) animator = visual.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = Controller();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (PrefabUtility.IsPartOfPrefabInstance(animator)) PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            return visual;
        }

        [System.Serializable]
        private sealed class Fit { public float lift; }

        /// <summary>How far this boss's soles reach below the shared body (Susanoo's geta), from &lt;Name&gt;.fit.json.</summary>
        private static float Lift(Boss boss)
        {
            string path = $"{Folder(boss)}/{boss}.fit.json";
            return File.Exists(path) ? JsonUtility.FromJson<Fit>(File.ReadAllText(path)).lift : 0f;
        }

        /// <summary>The shared clips, named after their takes ("Armature|Attack" -> Attack); only Idle loops.</summary>
        public static AnimationClip[] Clips()
        {
            if (!(AssetImporter.GetAtPath(ClipsPath) is ModelImporter importer)) return new AnimationClip[0];
            // The file holds a skeleton and nothing else: without this Unity folds the "Armature" node into the root,
            // the curves bind to "Pelvis/..." instead of the model's "Armature/Pelvis/..." and the axis turn lands on
            // the boss's own root (he lies on the floor).
            bool folded = !importer.preserveHierarchy;
            importer.preserveHierarchy = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var wanted = importer.defaultClipAnimations.Select(c =>
            {
                c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                c.loopTime = c.name == "Idle";
                return c;
            }).ToArray();
            // A new clip from the animator shows up as a new take: compare, and reimport only when the list changed.
            string Names(IEnumerable<ModelImporterClipAnimation> list) => string.Join(",", list.Select(c => c.name + c.loopTime));
            if (folded || Names(importer.clipAnimations) != Names(wanted))
            {
                importer.clipAnimations = wanted;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(ClipsPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
        }

        /// <summary>Boss.controller, rebuilt in place (same asset) once per editor session from the clips that exist.</summary>
        public static AnimatorController Controller()
        {
            if (controller != null) return controller;
            var clips = Clips().ToDictionary(c => c.name);
            if (!clips.TryGetValue("Idle", out var idleClip))
            {
                Debug.LogWarning($"[Boss] {ClipsPath} has no Idle clip: the bosses stay in their rest pose.");
                return null;
            }
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            foreach (var p in c.parameters.ToArray()) c.RemoveParameter(p);
            var machine = c.layers[0].stateMachine;
            foreach (var t in machine.anyStateTransitions.ToArray()) machine.RemoveAnyStateTransition(t);
            foreach (var st in machine.states.ToArray()) machine.RemoveState(st.state);
            var idle = machine.AddState("Idle", new Vector3(300f, 0f));
            idle.motion = idleClip;
            machine.defaultState = idle;
            for (int i = 0; i < Actions.Length; i++)
            {
                string name = Actions[i];
                if (!clips.TryGetValue(name, out var clip)) continue;
                c.AddParameter(name, AnimatorControllerParameterType.Trigger);
                var state = machine.AddState(name, new Vector3(600f, i * 70f - 140f));
                state.motion = clip;
                var enter = machine.AddAnyStateTransition(state);
                enter.AddCondition(AnimatorConditionMode.If, 0f, name);
                enter.hasExitTime = false;
                enter.hasFixedDuration = true;
                enter.duration = name == "Hit" ? 0.05f : 0.12f;
                enter.canTransitionToSelf = name == "Hit";
                if (name == "Defeat") continue; // stays on its knees
                var back = state.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 0.9f;
                back.hasFixedDuration = true;
                back.duration = 0.2f;
            }
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return controller = c;
        }

        /// <summary>URP Lit, alpha-clipped and two-sided (hair cards, feathers, cloth edges), emission ready for hit flashes.</summary>
        private static Material UrpMaterial(Boss boss, string name)
        {
            string folder = Folder(boss);
            string texturePath = $"{folder}/Textures/{name} Base Color.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) return null;
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter ti && !ti.alphaIsTransparency)
            {
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }

            string materials = folder + "/Materials";
            Directory.CreateDirectory(materials);
            string path = $"{materials}/{boss} {name}.mat";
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
