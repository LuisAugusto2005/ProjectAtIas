using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Atlas.EditorTools
{
    /// <summary>
    /// The two volume profiles the boss attacks blend in (<see cref="Atlas.Battle.BattleScreenFx"/>): "Battle Mood" makes
    /// the grading neutral while the curtain darkens the world, "Battle Impact" is the pulse of a blow. Only what is missing is created,
    /// so values tuned by hand survive.
    /// </summary>
    public static class BattleLookSetup
    {
        private const string Folder = "Assets/_Atlas/Resources/BattleFx/";

        [MenuItem("Atlas/Battle/Create Attack Look Profiles")]
        public static void Create()
        {
            var mood = Profile("Battle Mood");
            if (mood != null)
            {
                var bloom = mood.Add<Bloom>();
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(1.1f);
                bloom.scatter.Override(0.68f);
                bloom.highQualityFiltering.Override(true);
                var grade = mood.Add<ColorAdjustments>();
                // Neutral on purpose: the darkness comes from the curtain (BattleScreenFx), which spares the attacks.
                grade.postExposure.Override(0f);
                grade.colorFilter.Override(Color.white);
                grade.contrast.Override(10f);
                grade.saturation.Override(0f);
                var vignette = mood.Add<Vignette>();
                vignette.intensity.Override(0.3f);
                vignette.smoothness.Override(0.5f);
                Save(mood);
            }
            var impact = Profile("Battle Impact");
            if (impact != null)
            {
                impact.Add<ChromaticAberration>().intensity.Override(0.75f);
                var lens = impact.Add<LensDistortion>();
                lens.intensity.Override(-0.24f);
                lens.scale.Override(1.03f);
                var bloom = impact.Add<Bloom>();
                bloom.intensity.Override(1.7f);
                Save(impact);
            }
            AssetDatabase.SaveAssets();
        }

        private static VolumeProfile Profile(string name)
        {
            string path = Folder + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) return null;
            Directory.CreateDirectory(Folder);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static void Save(VolumeProfile profile)
        {
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
        }
    }
}
