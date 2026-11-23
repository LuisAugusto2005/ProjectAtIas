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
    /// <item>AtlasPlayer.controller: Intro -> Idle &lt;-> Locomotion (1D blend on MoveSpeed, m/s).</item>
    /// </list>
    /// </summary>
    public static class PlayerCharacterAssets
    {
        public const string PlayerFolder = "Assets/_Atlas/Models/Player";
        public const string AnimationsFolder = PlayerFolder + "/Animations";
        public const string LocomotionModel = AnimationsFolder + "/PlayerLocomotion.fbx";
        public const string IntroClipPath = AnimationsFolder + "/PlayerIntro.anim";
        public const string ControllerPath = AnimationsFolder + "/AtlasPlayer.controller";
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
            ConfigureHumanoid(LocomotionModel, true, AvatarOf(Greek.model));
            if (rebuild || AssetDatabase.LoadAssetAtPath<AnimationClip>(IntroClipPath) == null) BakeIntro();
            if (rebuild || AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) == null) BuildController();
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureOutfit(Outfit outfit)
        {
            ConfigureHumanoid(outfit.model, false);
            SetUpMaterials(outfit);
        }

        public static Avatar AvatarOf(string modelPath) =>
            AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();

        public static AnimationClip LocomotionClip(string clipName) =>
            AssetDatabase.LoadAllAssetsAtPath(LocomotionModel).OfType<AnimationClip>()
                .FirstOrDefault(c => c.name == clipName);

        // ------------------------------------------------------------------------------------------------------------
        // Import settings
        // ------------------------------------------------------------------------------------------------------------

        private static void ConfigureHumanoid(string path, bool clips, Avatar copyFrom = null)
        {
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
                var wanted = LocomotionClipSettings(importer);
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

        private static ModelImporterClipAnimation[] LocomotionClipSettings(ModelImporter importer)
        {
            var result = new List<ModelImporterClipAnimation>();
            foreach (var take in importer.defaultClipAnimations)
            {
                string clipName = take.takeName.Contains("|") ? take.takeName.Substring(take.takeName.LastIndexOf('|') + 1) : take.takeName;
                if (!LocomotionClips.Contains(clipName)) continue;
                result.Add(new ModelImporterClipAnimation
                {
                    name = clipName,
                    takeName = take.takeName,
                    firstFrame = take.firstFrame,
                    lastFrame = take.lastFrame,
                    loopTime = true,
                    loopPose = false, // cycles are generated seamless; blending the ends would only blur them
                    // In place: root motion stays in the pose exactly as authored (PlayerController moves the body).
                    lockRootRotation = true, keepOriginalOrientation = true,
                    lockRootHeightY = true, keepOriginalPositionY = true,
                    lockRootPositionXZ = true, keepOriginalPositionXZ = true,
                });
            }
            return result.OrderBy(c => System.Array.IndexOf(LocomotionClips, c.name)).ToArray();
        }

        private static bool SameClips(ModelImporterClipAnimation[] a, ModelImporterClipAnimation[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i].name != b[i].name || a[i].takeName != b[i].takeName || !a[i].loopTime || a[i].loopPose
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

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayerAssets] AtlasPlayer.controller built (Intro -> Idle <-> Locomotion).");
        }
    }
}
