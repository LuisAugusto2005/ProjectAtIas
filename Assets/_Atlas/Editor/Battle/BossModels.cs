using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// The four bosses' own models (Tools/Blender/build_bosses.py turns the team's GLBs into
    /// <c>Models/Bosses/&lt;Region&gt;/&lt;Name&gt;.fbx</c> plus a Textures folder). One place imports them with URP
    /// materials and puts them under a parent, for the duel prefab (<see cref="BattleSetup"/>) and for the boss
    /// standing in the story after the duel (the level setups). The models keep their own textures: never recolour them.
    /// </summary>
    public static class BossModels
    {
        public enum Boss { Gilgamesh, Susanoo, Zeus, Tupa }

        private const string Root = "Assets/_Atlas/Models/Bosses";
        private const string ImportMarker = "atlas-boss-model-v1";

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

        /// <summary>The imported model, set up once: static mesh, no rig or clips, URP materials from its textures.</summary>
        public static GameObject Model(Boss boss)
        {
            string path = ModelPath(boss);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                Debug.LogWarning($"[Boss] {path} not found. Run Tools/Blender/build_bosses.py first.");
                return null;
            }
            if (importer.userData != ImportMarker)
            {
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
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
            visual.localPosition = Vector3.zero;
            visual.localRotation = model.transform.localRotation; // the FBX root carries its own axis fix
            visual.localScale = Vector3.one * scale;
            return visual;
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
