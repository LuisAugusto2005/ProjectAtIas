using System.Collections.Generic;
using System.IO;
using System.Linq;
using Atlas.Exploration;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Shared player animation assets. Every outfit is the same base body with the same skeleton, imported as
    /// Humanoid, so one controller and one set of clips drive all of them (and Mixamo / store humanoid clips work too).
    /// <list type="bullet">
    /// <item>Outfit models (built by Tools/Blender/build_player_outfits.py): Humanoid avatar + URP materials.</item>
    /// <item>PlayerLocomotion.fbx (Tools/Blender/build_player_animations.py): Idle, Walk, Run, Sprint, looping, in place.</item>
    /// <item>PlayerIntro.anim: the placeholder's Mixamo "getting up" intro baked to a humanoid clip (keeps EndIntro).</item>
    /// <item>AtlasPlayer.controller: Intro -> Idle &lt;-> Locomotion (1D blend on MoveSpeed, m/s), and the boss fight's
    /// states (Battle Idle, Battle Attack, Battle Hit, Remember, Defeat, Victory) on the bool Battle and five triggers.</item>
    /// <item>PlayerBattle.fbx (Tools/Blender/build_player_battle.py): the animator's battle clips, Outfit_Clip per outfit
    /// plus the shared ones. The controller's battle states hold the Meso clips; each outfit has an override controller
    /// (Animations/Battle/AtlasPlayer &lt;Outfit&gt;.overrideController) and a PlayerBattleKit (weapon in hand, timings).</item>
    /// </list>
    /// </summary>
    public static class PlayerCharacterAssets
    {
        public const string PlayerFolder = "Assets/_Atlas/Models/Player";
        public const string AnimationsFolder = PlayerFolder + "/Animations";
        public const string LocomotionModel = AnimationsFolder + "/PlayerLocomotion.fbx";
        public const string IntroClipPath = AnimationsFolder + "/PlayerIntro.anim";
        public const string ControllerPath = AnimationsFolder + "/AtlasPlayer.controller";
        public const string BattleModel = AnimationsFolder + "/PlayerBattle.fbx";
        public const string BattleData = AnimationsFolder + "/PlayerBattle.json";
        public const string BattleFolder = AnimationsFolder + "/Battle";
        /// <summary>The outfit whose clips the controller's battle states hold; the others override them.</summary>
        private const string BaseBattleOutfit = "Meso";
        private static readonly string[] BattleKinds = { PlayerBattleKit.Idle, PlayerBattleKit.Attack, PlayerBattleKit.Hit };
        private const string PlaceholderModel = PlayerFolder + "/Placeholder/_CharacterCubeGuy.fbx";
        private const string PlaceholderIntro = PlayerFolder + "/Placeholder/GettingUp.anim";

        // Natural ground speed of each clip (stride / cycle time). Must match Tools/Blender/build_player_animations.py.
        public const float WalkSpeed = 1.15f, RunSpeed = 3.5f, SprintSpeed = 7f;
        public static readonly string[] LocomotionClips = { "Idle", "Walk", "Run", "Sprint" };

        public sealed class Outfit
        {
            public string name, model, materialFolder;
            public PlayerCharacterVisual.Prop[] props;
        }

        public static readonly Outfit Greek = new Outfit
        {
            name = "Greek",
            model = PlayerFolder + "/Greek/Body/PlayerGreek.fbx",
            materialFolder = PlayerFolder + "/Greek/Materials",
            // Carried on the back while exploring (the left hand also holds the tablet up for the pause menu).
            props = new[] { new PlayerCharacterVisual.Prop { name = "Spear", bone = HumanBodyBones.Chest,
                position = new Vector3(0.02f, 1.16f, -0.2f), rotation = new Vector3(0f, 0f, -38f) } },
        };

        public static readonly Outfit Meso = new Outfit
        {
            name = "Meso",
            model = PlayerFolder + "/Meso/Body/PlayerMeso.fbx",
            materialFolder = PlayerFolder + "/Meso/Materials",
            props = new[] { new PlayerCharacterVisual.Prop { name = "Sword", bone = HumanBodyBones.Chest,
                position = new Vector3(0.02f, 1.12f, -0.19f), rotation = new Vector3(0f, 0f, 142f) } },
        };

        public static readonly Outfit Japan = new Outfit
        {
            name = "Japan",
            model = PlayerFolder + "/Japanese/Body/PlayerJapan.fbx",
            materialFolder = PlayerFolder + "/Japanese/Materials",
            // Worn as samurai did: the katana (the Blender build adds a scabbard to the bare blade) thrust through the
            // obi on the left hip, hilt forward and up, the scabbard sloping down behind (on the back it would also
            // cut through the wide straw hat).
            props = new[] { new PlayerCharacterVisual.Prop { name = "Katana", bone = HumanBodyBones.Hips,
                position = new Vector3(-0.27f, 0.76f, -0.25f), rotation = new Vector3(-120f, 10f, 0f) } },
        };

        public static readonly Outfit Brazil = new Outfit
        {
            name = "Brazil",
            model = PlayerFolder + "/Brazil/Body/PlayerBrazil.fbx",
            materialFolder = PlayerFolder + "/Brazil/Materials",
            // Bow slung diagonally across the back, the arrow beside it.
            props = new[]
            {
                new PlayerCharacterVisual.Prop { name = "Bow", bone = HumanBodyBones.Chest,
                    position = new Vector3(0.02f, 1.14f, -0.19f), rotation = new Vector3(0f, 0f, -34f) },
                new PlayerCharacterVisual.Prop { name = "Arrow", bone = HumanBodyBones.Chest,
                    position = new Vector3(-0.1f, 1.22f, -0.23f), rotation = new Vector3(0f, 0f, 22f) },
            },
        };

        public static readonly Outfit[] Outfits = { Greek, Meso, Japan, Brazil };

        /// <summary>Humanoid bone -> transform name on the shared outfit skeleton.</summary>
        private static readonly (HumanBodyBones bone, string name)[] OutfitBones = BuildOutfitBoneMap();

        private static readonly (HumanBodyBones bone, string name)[] MixamoBones =
        {
            (HumanBodyBones.Hips, "mixamorig:Hips"), (HumanBodyBones.Spine, "mixamorig:Spine"),
            (HumanBodyBones.Chest, "mixamorig:Spine1"), (HumanBodyBones.UpperChest, "mixamorig:Spine2"),
            (HumanBodyBones.Neck, "mixamorig:Neck"), (HumanBodyBones.Head, "mixamorig:Head"),
            (HumanBodyBones.LeftShoulder, "mixamorig:LeftShoulder"), (HumanBodyBones.LeftUpperArm, "mixamorig:LeftArm"),
            (HumanBodyBones.LeftLowerArm, "mixamorig:LeftForeArm"), (HumanBodyBones.LeftHand, "mixamorig:LeftHand"),
            (HumanBodyBones.RightShoulder, "mixamorig:RightShoulder"), (HumanBodyBones.RightUpperArm, "mixamorig:RightArm"),
            (HumanBodyBones.RightLowerArm, "mixamorig:RightForeArm"), (HumanBodyBones.RightHand, "mixamorig:RightHand"),
            (HumanBodyBones.LeftUpperLeg, "mixamorig:LeftUpLeg"), (HumanBodyBones.LeftLowerLeg, "mixamorig:LeftLeg"),
            (HumanBodyBones.LeftFoot, "mixamorig:LeftFoot"), (HumanBodyBones.LeftToes, "mixamorig:LeftToeBase"),
            (HumanBodyBones.RightUpperLeg, "mixamorig:RightUpLeg"), (HumanBodyBones.RightLowerLeg, "mixamorig:RightLeg"),
            (HumanBodyBones.RightFoot, "mixamorig:RightFoot"), (HumanBodyBones.RightToes, "mixamorig:RightToeBase"),
        };

        [MenuItem("Atlas/Player/Rebuild Player Animation Assets")]
        public static void RebuildFromMenu()
        {
            EnsureAll(true);
            EditorUtility.DisplayDialog("Player animation assets", "Avatars, intro clip and AtlasPlayer.controller rebuilt.", "OK");
        }

        /// <summary>Import settings always; intro clip and controller only when missing unless forced.</summary>
        public static void EnsureAll(bool rebuild)
        {
            foreach (var outfit in Outfits)
                if (File.Exists(outfit.model)) ConfigureOutfit(outfit);
            // The clips file has no mesh, so its default pose is not a clean T-pose: borrow the Greek avatar, which
            // has the same skeleton, so clips convert to muscles against the real rest pose.
            ConfigureHumanoid(LocomotionModel, LocomotionClipSettings, AvatarOf(Greek.model));
            // Same for the battle clips: no mesh of their own to take a clean T-pose from.
            if (File.Exists(BattleModel)) ConfigureHumanoid(BattleModel, BattleClipSettings, AvatarOf(Greek.model));
            if (rebuild || AssetDatabase.LoadAssetAtPath<AnimationClip>(IntroClipPath) == null) BakeIntro();
            if (rebuild || AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) == null) BuildController();
            if (rebuild || Outfits.Any(o => File.Exists(BattleModel) && KitFor(o) == null)) BuildBattleAssets();
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureOutfit(Outfit outfit)
        {
            ConfigureHumanoid(outfit.model, null);
            SetUpMaterials(outfit);
        }

        public static Avatar AvatarOf(string modelPath) =>
            AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();

        public static AnimationClip LocomotionClip(string clipName) =>
            AssetDatabase.LoadAllAssetsAtPath(LocomotionModel).OfType<AnimationClip>()
                .FirstOrDefault(c => c.name == clipName);

        public static AnimationClip BattleClip(string clipName) =>
            AssetDatabase.LoadAllAssetsAtPath(BattleModel).OfType<AnimationClip>()
                .FirstOrDefault(c => c.name == clipName && !c.name.StartsWith("__preview__"));

        public static string KitPath(Outfit outfit) => $"{BattleFolder}/PlayerBattle {outfit.name}.asset";
        public static string OverridePath(Outfit outfit) => $"{BattleFolder}/AtlasPlayer {outfit.name}.overrideController";
        public static PlayerBattleKit KitFor(Outfit outfit) => AssetDatabase.LoadAssetAtPath<PlayerBattleKit>(KitPath(outfit));

        /// <summary>The outfit's override of AtlasPlayer.controller (its own battle clips), or the base controller.</summary>
        public static RuntimeAnimatorController ControllerFor(Outfit outfit) =>
            AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(OverridePath(outfit)) is AnimatorOverrideController o && o != null
                ? o
                : AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);

        // ------------------------------------------------------------------------------------------------------------
        // Import settings
        // ------------------------------------------------------------------------------------------------------------

        private static void ConfigureHumanoid(string path, System.Func<ModelImporter, ModelImporterClipAnimation[]> clipSettings,
            Avatar copyFrom = null)
        {
            bool clips = clipSettings != null;
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                Debug.LogWarning($"[PlayerAssets] Model not found: {path}");
                return;
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var setup = copyFrom != null ? ModelImporterAvatarSetup.CopyFromOther : ModelImporterAvatarSetup.CreateFromThisModel;
            var description = HumanDescriptionFor(model.transform, OutfitBones);
            bool changed = importer.animationType != ModelImporterAnimationType.Human
                           || importer.avatarSetup != setup
                           || (copyFrom != null ? importer.sourceAvatar != copyFrom : !SameMapping(importer.humanDescription, description))
                           || importer.importAnimation != clips
                           || importer.optimizeGameObjects;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = setup;
            if (copyFrom != null) importer.sourceAvatar = copyFrom;
            else importer.humanDescription = description;
            importer.importAnimation = clips;
            importer.optimizeGameObjects = false; // props are re-parented to bones at runtime
            importer.importBlendShapes = false;
            importer.importCameras = importer.importLights = false;
            if (clips)
            {
                // Keyframe reduction (0.5 deg per curve) adds up along the leg and makes planted feet skate a little.
                if (importer.animationCompression != ModelImporterAnimationCompression.Off)
                {
                    importer.animationCompression = ModelImporterAnimationCompression.Off;
                    changed = true;
                }
                var wanted = clipSettings(importer);
                if (!SameClips(importer.clipAnimations, wanted))
                {
                    importer.clipAnimations = wanted;
                    changed = true;
                }
            }
            if (!changed) return;
            importer.SaveAndReimport();
            var avatar = copyFrom != null ? copyFrom : AvatarOf(path);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                Debug.LogError($"[PlayerAssets] {path}: humanoid avatar is not valid. Check the bone names.");
        }

        private static ModelImporterClipAnimation[] LocomotionClipSettings(ModelImporter importer) =>
            ClipSettings(importer, LocomotionClips.Contains, _ => true)
                .OrderBy(c => System.Array.IndexOf(LocomotionClips, c.name)).ToArray();

        /// <summary>Every take; only the guard stance loops.</summary>
        private static ModelImporterClipAnimation[] BattleClipSettings(ModelImporter importer) =>
            ClipSettings(importer, _ => true, n => n.EndsWith("_" + PlayerBattleKit.Idle)).OrderBy(c => c.name).ToArray();

        private static IEnumerable<ModelImporterClipAnimation> ClipSettings(ModelImporter importer,
            System.Func<string, bool> wanted, System.Func<string, bool> loops)
        {
            var result = new List<ModelImporterClipAnimation>();
            foreach (var take in importer.defaultClipAnimations)
            {
                string clipName = take.takeName.Contains("|") ? take.takeName.Substring(take.takeName.LastIndexOf('|') + 1) : take.takeName;
                if (!wanted(clipName)) continue;
                result.Add(new ModelImporterClipAnimation
                {
                    name = clipName,
                    takeName = take.takeName,
                    firstFrame = take.firstFrame,
                    lastFrame = take.lastFrame,
                    loopTime = loops(clipName),
                    loopPose = false, // cycles are generated seamless; blending the ends would only blur them
                    // In place: root motion stays in the pose exactly as authored (PlayerController moves the body).
                    lockRootRotation = true, keepOriginalOrientation = true,
                    lockRootHeightY = true, keepOriginalPositionY = true,
                    lockRootPositionXZ = true, keepOriginalPositionXZ = true,
                });
            }
            return result;
        }

        private static bool SameClips(ModelImporterClipAnimation[] a, ModelImporterClipAnimation[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i].name != b[i].name || a[i].takeName != b[i].takeName || a[i].loopTime != b[i].loopTime || a[i].loopPose
                    || !Mathf.Approximately(a[i].firstFrame, b[i].firstFrame) || !Mathf.Approximately(a[i].lastFrame, b[i].lastFrame)
                    || !a[i].lockRootRotation || !a[i].lockRootHeightY || !a[i].lockRootPositionXZ)
                    return false;
            return true;
        }

        private static (HumanBodyBones, string)[] BuildOutfitBoneMap()
        {
            var map = new List<(HumanBodyBones, string)>
            {
                (HumanBodyBones.Hips, "Pelvis"), (HumanBodyBones.Spine, "Torso"), (HumanBodyBones.Chest, "Chest"),
                (HumanBodyBones.Neck, "Neck"), (HumanBodyBones.Head, "Head"),
            };
            foreach (var (side, s) in new[] { ("Left", "L"), ("Right", "R") })
            {
                map.Add((Bone(side + "Shoulder"), $"shoulder.{s}"));
                map.Add((Bone(side + "UpperArm"), $"upper_arm.{s}"));
                map.Add((Bone(side + "LowerArm"), $"lower_arm.{s}"));
                map.Add((Bone(side + "Hand"), $"hand.{s}"));
                map.Add((Bone(side + "UpperLeg"), $"thigh.{s}"));
                map.Add((Bone(side + "LowerLeg"), $"leg.{s}"));
                map.Add((Bone(side + "Foot"), $"foot.{s}"));
                string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
                string[] rigFingers = { "first", "second", "third", "fourth", "fifth" };
                string[] segments = { "Proximal", "Intermediate", "Distal" };
                string[] rigSegments = { "st", "nd", "rd" };
                for (int f = 0; f < fingers.Length; f++)
                    for (int k = 0; k < segments.Length; k++)
                        map.Add((Bone(side + fingers[f] + segments[k]), $"{rigFingers[f]}{rigSegments[k]}.{s}"));
            }
            return map.ToArray();
        }

        private static HumanBodyBones Bone(string name) => (HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), name);

        private static HumanDescription HumanDescriptionFor(Transform root, (HumanBodyBones bone, string name)[] map)
        {
            var names = new HashSet<string>(root.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            var human = map.Where(m => names.Contains(m.name)).Select(m => new HumanBone
            {
                humanName = HumanTrait.BoneName[(int)m.bone],
                boneName = m.name,
                limit = new HumanLimit { useDefaultValues = true },
            }).ToArray();
            var skeleton = new List<SkeletonBone>();
            void Walk(Transform t)
            {
                skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
                for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i));
            }
            Walk(root);
            return new HumanDescription
            {
                human = human,
                skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false,
            };
        }

        private static bool SameMapping(HumanDescription a, HumanDescription b)
        {
            if (a.human == null || a.human.Length != b.human.Length) return false;
            var map = a.human.ToDictionary(h => h.humanName, h => h.boneName);
            return b.human.All(h => map.TryGetValue(h.humanName, out var n) && n == h.boneName);
        }

        /// <summary>One URP Lit material per part from "&lt;Part&gt; Base Color.png", remapped on the importer.</summary>
        private static void SetUpMaterials(Outfit outfit)
        {
            if (!(AssetImporter.GetAtPath(outfit.model) is ModelImporter importer)) return;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(outfit.model);
            if (!AssetDatabase.IsValidFolder(outfit.materialFolder))
            {
                string parent = outfit.materialFolder.Substring(0, outfit.materialFolder.LastIndexOf('/'));
                AssetDatabase.CreateFolder(parent, outfit.materialFolder.Substring(parent.Length + 1));
            }
            string textureFolder = Path.GetDirectoryName(outfit.model)?.Replace('\\', '/');
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var remaps = importer.GetExternalObjectMap();
            bool changed = false;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textureFolder}/{renderer.name} Base Color.png");
                if (texture == null || shader == null) continue;
                foreach (var embedded in renderer.sharedMaterials)
                {
                    if (embedded == null) continue;
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name);
                    if (AssetDatabase.GetAssetPath(embedded) != outfit.model && remaps.ContainsKey(id)) continue;
                    string path = $"{outfit.materialFolder}/{renderer.name}.mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(shader) { name = renderer.name };
                        material.SetTexture("_BaseMap", texture);
                        material.SetTexture("_MainTex", texture);
                        material.SetColor("_BaseColor", Color.white);
                        material.SetFloat("_Smoothness", 0.2f);
                        AssetDatabase.CreateAsset(material, path);
                    }
                    if (remaps.TryGetValue(id, out var current) && current == material) continue;
                    importer.AddRemap(id, material);
                    changed = true;
                }
            }
            if (changed) importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------------------------------------------------
        // Intro: Mixamo generic clip -> humanoid clip
        // ------------------------------------------------------------------------------------------------------------

        /// <summary>
        /// Samples the placeholder's "getting up" clip on the cube guy, reads the human pose each frame and writes it
        /// as muscle curves. The result plays on any humanoid outfit with Unity's retargeting (proportions handled),
        /// keeps the EndIntro event, and holds the hands like the Idle clip (the cube guy has no fingers).
        /// </summary>
        public static void BakeIntro()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(PlaceholderModel);
            var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(PlaceholderIntro);
            if (model == null || source == null)
            {
                Debug.LogError("[PlayerAssets] Placeholder model or intro clip missing; intro not baked.");
                return;
            }
            var go = Object.Instantiate(model);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var description = HumanDescriptionFor(go.transform, MixamoBones);
                var avatar = AvatarBuilder.BuildHumanAvatar(go, description);
                if (!avatar.isValid || !avatar.isHuman)
                {
                    Debug.LogError("[PlayerAssets] Could not build a humanoid avatar for the placeholder.");
                    return;
                }
                var handler = new HumanPoseHandler(avatar, go.transform);
                var pose = new HumanPose();
                const float fps = 30f;
                int frames = Mathf.CeilToInt(source.length * fps);
                var rootT = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                var rootQ = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                var muscles = new AnimationCurve[HumanTrait.MuscleCount];
                for (int m = 0; m < muscles.Length; m++) muscles[m] = new AnimationCurve();
                Quaternion previous = Quaternion.identity;
                for (int f = 0; f <= frames; f++)
                {
                    float t = Mathf.Min(f / fps, source.length);
                    source.SampleAnimation(go, t);
                    handler.GetHumanPose(ref pose);
                    Quaternion q = pose.bodyRotation;
                    if (f > 0 && Quaternion.Dot(q, previous) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    previous = q;
                    rootT[0].AddKey(t, pose.bodyPosition.x); rootT[1].AddKey(t, pose.bodyPosition.y); rootT[2].AddKey(t, pose.bodyPosition.z);
                    rootQ[0].AddKey(t, q.x); rootQ[1].AddKey(t, q.y); rootQ[2].AddKey(t, q.z); rootQ[3].AddKey(t, q.w);
                    for (int m = 0; m < muscles.Length; m++) muscles[m].AddKey(t, pose.muscles[m]);
                }
                handler.Dispose();
                Object.DestroyImmediate(avatar);

                var clip = new AnimationClip { name = "PlayerIntro", frameRate = fps };
                string[] axes = { "x", "y", "z", "w" };
                for (int i = 0; i < 3; i++) Set(clip, "RootT." + axes[i], rootT[i]);
                for (int i = 0; i < 4; i++) Set(clip, "RootQ." + axes[i], rootQ[i]);
                var idle = LocomotionClip("Idle");
                for (int m = 0; m < muscles.Length; m++)
                {
                    string property = MuscleProperty(HumanTrait.MuscleName[m]);
                    if (property.Contains("Hand.") && idle != null)
                    {
                        // No fingers on the cube guy: hold the Idle hand pose instead of flat hands.
                        var idleCurve = AnimationUtility.GetEditorCurve(idle, EditorCurveBinding.FloatCurve("", typeof(Animator), property));
                        float value = idleCurve != null ? idleCurve.Evaluate(0f) : 0f;
                        Set(clip, property, AnimationCurve.Constant(0f, source.length, value));
                        continue;
                    }
                    Set(clip, property, muscles[m]);
                }
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = false;
                settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
                settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AnimationUtility.SetAnimationEvents(clip, AnimationUtility.GetAnimationEvents(source));

                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(IntroClipPath);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(clip, existing); // keep the GUID the controller uses
                    EditorUtility.SetDirty(existing);
                }
                else
                {
                    AssetDatabase.CreateAsset(clip, IntroClipPath);
                }
                Debug.Log($"[PlayerAssets] Intro baked to humanoid ({frames + 1} frames, {source.length:0.00}s).");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void Set(AnimationClip clip, string property, AnimationCurve curve) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), property), curve);

        /// <summary>"Left Thumb 1 Stretched" -> "LeftHand.Thumb.1 Stretched" (clip curve names of finger muscles).</summary>
        private static string MuscleProperty(string muscle)
        {
            string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
            foreach (var side in new[] { "Left", "Right" })
                foreach (var finger in fingers)
                {
                    string prefix = $"{side} {finger} ";
                    if (muscle.StartsWith(prefix)) return $"{side}Hand.{finger}.{muscle.Substring(prefix.Length)}";
                }
            return muscle;
        }

        // ------------------------------------------------------------------------------------------------------------
        // Controller
        // ------------------------------------------------------------------------------------------------------------

        /// <summary>Builds AtlasPlayer.controller in place (keeps its GUID, so scenes keep their reference).</summary>
        public static void BuildController()
        {
            var intro = AssetDatabase.LoadAssetAtPath<AnimationClip>(IntroClipPath);
            var idle = LocomotionClip("Idle");
            var walk = LocomotionClip("Walk");
            var run = LocomotionClip("Run");
            var sprint = LocomotionClip("Sprint");
            if (intro == null || idle == null || walk == null || run == null || sprint == null)
            {
                Debug.LogError("[PlayerAssets] Missing clips; controller not built.");
                return;
            }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                             ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            foreach (var p in controller.parameters) controller.RemoveParameter(p);
            var machine = controller.layers[0].stateMachine;
            foreach (var s in machine.states) machine.RemoveState(s.state);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<BlendTree>())
                Object.DestroyImmediate(asset, true);

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float); // set by PlayerController
            controller.AddParameter("IntroDone", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float); // m/s, PlayerCharacterVisual
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "LocoSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f,
            });

            var introState = machine.AddState("Intro", new Vector3(260f, 0f));
            introState.motion = intro;
            var idleState = machine.AddState("Idle", new Vector3(260f, 120f));
            idleState.motion = idle;
            var tree = new BlendTree
            {
                name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "MoveSpeed",
                useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(walk, WalkSpeed);
            tree.AddChild(run, RunSpeed);
            tree.AddChild(sprint, SprintSpeed);
            var locomotion = machine.AddState("Locomotion", new Vector3(520f, 120f));
            locomotion.motion = tree;
            locomotion.speedParameterActive = true;
            locomotion.speedParameter = "LocoSpeed";
            machine.defaultState = introState;

            var toIdle = introState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0.35f;
            toIdle.AddCondition(AnimatorConditionMode.If, 0f, "IntroDone");

            var start = idleState.AddTransition(locomotion);
            start.hasExitTime = false;
            start.duration = 0.15f;
            start.interruptionSource = TransitionInterruptionSource.Destination;
            start.AddCondition(AnimatorConditionMode.Greater, 0.2f, "MoveSpeed");

            var stop = locomotion.AddTransition(idleState);
            stop.hasExitTime = false;
            stop.duration = 0.22f;
            stop.interruptionSource = TransitionInterruptionSource.Destination;
            stop.AddCondition(AnimatorConditionMode.Less, 0.12f, "MoveSpeed");

            bool battle = AddBattleStates(controller, machine, idleState, locomotion);
            if (battle) stop.AddCondition(AnimatorConditionMode.IfNot, 0f, "Battle");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayerAssets] AtlasPlayer.controller built (Intro -> Idle <-> Locomotion" + (battle ? ", battle states)." : ")."));
        }

        /// <summary>
        /// The boss fight: bool Battle swaps Idle for the guard stance (running still blends through Locomotion), and
        /// three triggers play one clip each from anywhere, back to the guard when it ends. The states hold the
        /// <see cref="BaseBattleOutfit"/> clips; the other outfits override them. Remember exists once its clip does.
        /// </summary>
        private static bool AddBattleStates(AnimatorController controller, AnimatorStateMachine machine,
            AnimatorState idleState, AnimatorState locomotion)
        {
            var guard = BattleClip($"{BaseBattleOutfit}_{PlayerBattleKit.Idle}");
            var attack = BattleClip($"{BaseBattleOutfit}_{PlayerBattleKit.Attack}");
            var hit = BattleClip($"{BaseBattleOutfit}_{PlayerBattleKit.Hit}");
            var remember = BattleClip(PlayerBattleKit.Remember);
            var defeat = BattleClip(PlayerBattleKit.Defeat);
            var victory = BattleClip(PlayerBattleKit.Victory);
            if (guard == null || attack == null || hit == null)
            {
                Debug.LogWarning("[PlayerAssets] PlayerBattle.fbx has no Meso Idle / Attack / Hit: no battle states.");
                return false;
            }
            controller.AddParameter("Battle", AnimatorControllerParameterType.Bool);
            controller.AddParameter("BattleAttack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("BattleHit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("BattleRemember", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("BattleDefeat", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("BattleVictory", AnimatorControllerParameterType.Trigger);

            var guardState = machine.AddState("Battle Idle", new Vector3(260f, 300f));
            guardState.motion = guard;

            var enter = idleState.AddTransition(guardState);
            enter.hasExitTime = false;
            enter.duration = 0.3f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Battle");
            var leave = guardState.AddTransition(idleState);
            leave.hasExitTime = false;
            leave.duration = 0.35f;
            leave.AddCondition(AnimatorConditionMode.IfNot, 0f, "Battle");

            var run = guardState.AddTransition(locomotion);
            run.hasExitTime = false;
            run.duration = 0.15f;
            run.interruptionSource = TransitionInterruptionSource.Destination;
            run.AddCondition(AnimatorConditionMode.Greater, 0.2f, "MoveSpeed");
            var halt = locomotion.AddTransition(guardState);
            halt.hasExitTime = false;
            halt.duration = 0.22f;
            halt.interruptionSource = TransitionInterruptionSource.Destination;
            halt.AddCondition(AnimatorConditionMode.Less, 0.12f, "MoveSpeed");
            halt.AddCondition(AnimatorConditionMode.If, 0f, "Battle");

            void OneShot(string stateName, Motion clip, string trigger, float fadeIn, Vector3 at)
            {
                var state = machine.AddState(stateName, at);
                state.motion = clip;
                var start = machine.AddAnyStateTransition(state);
                start.hasExitTime = false;
                start.duration = fadeIn;
                start.canTransitionToSelf = true; // two hits in a row play twice
                start.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                var back = state.AddTransition(guardState);
                back.hasExitTime = true;
                back.exitTime = 0.92f;
                back.duration = 0.12f;
            }
            OneShot("Battle Attack", attack, "BattleAttack", 0.1f, new Vector3(560f, 260f));
            OneShot("Battle Hit", hit, "BattleHit", 0.05f, new Vector3(560f, 340f));
            if (remember != null) OneShot("Remember", remember, "BattleRemember", 0.15f, new Vector3(560f, 420f));
            // The endings do not come back to the guard: the body holds the last frame (down on the ground, the fist on
            // the chest) until the fight is over (Battle off).
            void Ending(string stateName, Motion clip, string trigger, float fadeIn, float fadeOut, Vector3 at)
            {
                if (clip == null) return;
                var state = machine.AddState(stateName, at);
                state.motion = clip;
                var start = machine.AddAnyStateTransition(state);
                start.hasExitTime = false;
                start.duration = fadeIn;
                start.canTransitionToSelf = false;
                start.AddCondition(AnimatorConditionMode.If, 0f, trigger);
                var back = state.AddTransition(idleState);
                back.hasExitTime = false;
                back.duration = fadeOut;
                back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Battle");
            }
            Ending("Defeat", defeat, "BattleDefeat", 0.15f, 0f, new Vector3(560f, 500f));      // the screen is black by then
            Ending("Victory", victory, "BattleVictory", 0.25f, 0.4f, new Vector3(560f, 580f)); // the player walks off from it
            return true;
        }

        // ------------------------------------------------------------------------------------------------------------
        // Battle: override controllers and kits
        // ------------------------------------------------------------------------------------------------------------

        [System.Serializable] private sealed class BattleJson { public float fps; public OutfitJson[] outfits; public ClipJson[] shared; }
        [System.Serializable] private sealed class OutfitJson { public string name; public PropJson[] props; public ClipJson[] clips; }
        [System.Serializable] private sealed class PropJson { public string name, hand; public bool projectile; }
        [System.Serializable] private sealed class ClipJson
        {
            public string kind, take;
            public float length, forward, impact, release, nocked, raised, down;
            public int frames;
            public TrackJson[] tracks;
        }
        [System.Serializable] private sealed class TrackJson { public string prop; public float[] matrices; }

        /// <summary>Blender game space (metres, Z up, facing -Y) to the outfit model's space in Unity (Y up, facing +Z).</summary>
        private static readonly Matrix4x4 BlenderToUnity = new Matrix4x4(
            new Vector4(-1f, 0f, 0f, 0f), new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, 1f, 0f, 0f), new Vector4(0f, 0f, 0f, 1f));

        /// <summary>Override controllers and kits for every outfit, from PlayerBattle.fbx / .json.</summary>
        public static void BuildBattleAssets()
        {
            var baseController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var data = File.Exists(BattleData) ? JsonUtility.FromJson<BattleJson>(File.ReadAllText(BattleData)) : null;
            if (baseController == null || data == null || BattleClip($"{BaseBattleOutfit}_{PlayerBattleKit.Idle}") == null)
            {
                Debug.LogWarning("[PlayerAssets] No battle clips or data (run Tools/Blender/build_player_battle.py): battle kits not built.");
                return;
            }
            if (!AssetDatabase.IsValidFolder(BattleFolder)) AssetDatabase.CreateFolder(AnimationsFolder, "Battle");
            foreach (var outfit in Outfits)
            {
                var json = data.outfits.FirstOrDefault(o => o.name == outfit.name);
                if (json == null || !File.Exists(outfit.model)) continue;
                BuildOverride(outfit, baseController);
                BuildKit(outfit, json, data.shared ?? new ClipJson[0], data.fps);
            }
            AssetDatabase.SaveAssets();
        }

        private static void BuildOverride(Outfit outfit, AnimatorController baseController)
        {
            var path = OverridePath(outfit);
            var o = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (o == null)
            {
                o = new AnimatorOverrideController(baseController);
                AssetDatabase.CreateAsset(o, path);
            }
            o.runtimeAnimatorController = baseController;
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            // The outfit's own clips replace the Meso ones; an outfit version of a shared clip (Meso_Remember from
            // MesoRemember.fbx) replaces the shared one for that outfit only.
            var shared = AssetDatabase.LoadAllAssetsAtPath(BattleModel).OfType<AnimationClip>()
                .Where(c => !c.name.Contains("_") && !c.name.StartsWith("__preview__")).ToList();
            foreach (var clip in shared)
            {
                var own = BattleClip($"{outfit.name}_{clip.name}");
                pairs.Add(new KeyValuePair<AnimationClip, AnimationClip>(clip, own));
            }
            foreach (var kind in BattleKinds)
            {
                var from = BattleClip($"{BaseBattleOutfit}_{kind}");
                var to = BattleClip($"{outfit.name}_{kind}");
                if (from != null) pairs.Add(new KeyValuePair<AnimationClip, AnimationClip>(from, to != null && to != from ? to : null));
            }
            o.ApplyOverrides(pairs);
            EditorUtility.SetDirty(o);
        }

        /// <summary>
        /// Plays each clip on the outfit itself and reads, frame by frame, where its hand is and where the animator put
        /// the weapon (the Blender motion of the prop from its T-pose spot), and keeps the weapon's pose in the hand.
        /// </summary>
        private static void BuildKit(Outfit outfit, OutfitJson json, ClipJson[] shared, float fps)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(outfit.model);
            var avatar = AvatarOf(outfit.model);
            if (model == null || avatar == null || !avatar.isHuman) return;
            var go = Object.Instantiate(model);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                go.transform.localScale = Vector3.one;
                if (!go.TryGetComponent(out Animator animator)) animator = go.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                // Where each prop stands in the T-pose, in model space (what the Blender motion starts from).
                var rest = new Dictionary<string, Matrix4x4>();
                foreach (var p in json.props)
                {
                    var t = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == p.name);
                    if (t != null) rest[p.name] = t.localToWorldMatrix;
                }
                var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (leftHand != null && leftHand.position.x > 0f)
                    Debug.LogError($"[PlayerAssets] {outfit.name}: the left hand is on +X; the Blender-to-Unity axes are wrong.");

                var props = new List<PlayerBattleKit.Prop>();
                foreach (var p in json.props)
                {
                    if (!rest.ContainsKey(p.name)) continue;
                    props.Add(new PlayerBattleKit.Prop
                    {
                        name = p.name, projectile = p.projectile,
                        hand = p.hand == "hand.R" ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand,
                    });
                }
                var tracks = props.ToDictionary(p => p.name, p => new List<PlayerBattleKit.Track>());
                foreach (var clipJson in json.clips)
                {
                    var clip = BattleClip(clipJson.take);
                    if (clip == null || clipJson.tracks == null) continue;
                    foreach (var trackJson in clipJson.tracks)
                    {
                        var prop = props.FirstOrDefault(p => p.name == trackJson.prop);
                        if (prop == null) continue;
                        var hand = animator.GetBoneTransform(prop.hand);
                        int frames = trackJson.matrices.Length / 12;
                        var track = new PlayerBattleKit.Track
                        {
                            clipName = clip.name, fps = fps,
                            positions = new Vector3[frames], rotations = new Quaternion[frames],
                        };
                        for (int f = 0; f < frames; f++)
                        {
                            clip.SampleAnimation(go, f / fps); // a PlayableGraph does not pose a humanoid in edit mode
                            var m = trackJson.matrices;
                            int i = f * 12;
                            var motion = new Matrix4x4(
                                new Vector4(m[i], m[i + 4], m[i + 8], 0f), new Vector4(m[i + 1], m[i + 5], m[i + 9], 0f),
                                new Vector4(m[i + 2], m[i + 6], m[i + 10], 0f), new Vector4(m[i + 3], m[i + 7], m[i + 11], 1f));
                            var placed = BlenderToUnity * motion * BlenderToUnity.inverse * rest[prop.name];
                            var local = hand.worldToLocalMatrix * placed;
                            track.positions[f] = local.GetColumn(3);
                            track.rotations[f] = local.rotation;
                        }
                        tracks[prop.name].Add(track);
                    }
                }
                foreach (var prop in props)
                {
                    prop.tracks = tracks[prop.name].ToArray();
                    var idle = prop.TrackFor($"{outfit.name}_{PlayerBattleKit.Idle}");
                    if (idle != null)
                    {
                        prop.restPosition = idle.positions[0];
                        prop.restRotation = idle.rotations[0];
                    }
                }

                var kit = KitFor(outfit);
                bool created = kit == null;
                if (created) kit = ScriptableObject.CreateInstance<PlayerBattleKit>();
                kit.outfit = outfit.name;
                kit.props = props.ToArray();
                kit.clips = json.clips.Concat(shared)
                    .Where(c => BattleClip(c.take) != null)
                    .Select(c => new PlayerBattleKit.Clip
                    {
                        kind = c.kind, clipName = c.take, length = c.length, forward = c.forward,
                        impact = c.impact, release = c.release, nocked = c.nocked, raised = c.raised, down = c.down,
                    }).ToArray();
                if (created) AssetDatabase.CreateAsset(kit, KitPath(outfit));
                EditorUtility.SetDirty(kit);
                Debug.Log($"[PlayerAssets] {outfit.name} battle kit: clips {string.Join(", ", kit.clips.Select(c => c.clipName))}; " +
                          string.Join("; ", kit.props.Select(p => $"{p.name} in {p.hand}, {p.restPosition.magnitude:0.00} m from it, {p.tracks.Length} tracks")));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
