using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Player outfit and locomotion assets: humanoid avatars, looping clips, controller layout, and that each cycle
/// keeps a flat foot planted (moving back at exactly the clip speed) after Unity's humanoid retargeting.
/// </summary>
public sealed class PlayerAnimationAssetTests
{
    private const string Folder = "Assets/_Atlas/Models/Player";
    private const string Locomotion = Folder + "/Animations/PlayerLocomotion.fbx";
    private const string Controller = Folder + "/Animations/AtlasPlayer.controller";
    private const string Intro = Folder + "/Animations/PlayerIntro.anim";
    private static readonly string[] Models =
    {
        Folder + "/Greek/Body/PlayerGreek.fbx", Folder + "/Meso/Body/PlayerMeso.fbx", Folder + "/Japanese/Body/PlayerJapan.fbx",
        Folder + "/Brazil/Body/PlayerBrazil.fbx",
    };

    // name, cycle seconds, ground speed (m/s): Tools/Blender/build_player_animations.py
    private static readonly object[] Cycles =
    {
        new object[] { "Walk", 54 / 60f, 1.15f },
        new object[] { "Run", 36 / 60f, 3.5f },
        new object[] { "Sprint", 32 / 60f, 7f },
    };

    private static AnimationClip Clip(string name) =>
        AssetDatabase.LoadAllAssetsAtPath(Locomotion).OfType<AnimationClip>().First(c => c.name == name);

    [TestCaseSource(nameof(Models))]
    public void ModelHasValidHumanoidAvatar(string path)
    {
        var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        Assert.NotNull(avatar, path);
        Assert.IsTrue(avatar.isValid && avatar.isHuman, $"{path}: avatar must be a valid humanoid");
        var mapped = avatar.humanDescription.human.Select(h => h.humanName).ToList();
        foreach (var bone in new[] { HumanBodyBones.Hips, HumanBodyBones.Chest, HumanBodyBones.Head,
                     HumanBodyBones.LeftHand, HumanBodyBones.RightFoot, HumanBodyBones.LeftIndexProximal })
            Assert.Contains(HumanTrait.BoneName[(int)bone], mapped, $"{path}: {bone} not mapped");
    }

    [Test]
    public void LocomotionClipsUseTheOutfitAvatar()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Locomotion);
        Assert.AreEqual(ModelImporterAnimationType.Human, importer.animationType);
        Assert.AreEqual(ModelImporterAvatarSetup.CopyFromOther, importer.avatarSetup);
        Assert.NotNull(importer.sourceAvatar);
        Assert.IsTrue(importer.sourceAvatar.isHuman);
    }

    [Test]
    public void LocomotionClipsLoopAndHaveTheGeneratedLengths()
    {
        Assert.AreEqual(4f, Clip("Idle").length, 0.02f);
        Assert.IsTrue(Clip("Idle").isLooping);
        foreach (object[] c in Cycles)
        {
            var clip = Clip((string)c[0]);
            Assert.IsTrue(clip.humanMotion, clip.name);
            Assert.IsTrue(clip.isLooping, clip.name);
            Assert.AreEqual((float)c[1], clip.length, 0.02f, clip.name);
        }
    }

    [Test]
    public void IntroIsHumanoidAndReleasesControlAtTheEnd()
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Intro);
        Assert.NotNull(clip);
        Assert.IsTrue(clip.humanMotion);
        Assert.IsFalse(clip.isLooping);
        var end = AnimationUtility.GetAnimationEvents(clip).SingleOrDefault(e => e.functionName == "EndIntro");
        Assert.NotNull(end, "EndIntro event missing");
        Assert.AreEqual(clip.length, end.time, 0.05f);
    }

    [Test]
    public void ControllerHasIntroIdleAndSpeedMatchedLocomotion()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
        Assert.NotNull(controller);
        var names = controller.parameters.Select(p => p.name).ToArray();
        CollectionAssert.IsSupersetOf(names, new[] { "Speed", "IntroDone", "MoveSpeed", "LocoSpeed" });
        var machine = controller.layers[0].stateMachine;
        Assert.AreEqual("Intro", machine.defaultState.name);
        var locomotion = machine.states.Select(s => s.state).Single(s => s.name == "Locomotion");
        Assert.IsTrue(locomotion.speedParameterActive);
        var tree = (BlendTree)locomotion.motion;
        Assert.AreEqual("MoveSpeed", tree.blendParameter);
        foreach (object[] c in Cycles)
        {
            var child = tree.children.Single(ch => ch.motion.name == (string)c[0]);
            Assert.AreEqual((float)c[2], child.threshold, 0.001f, $"{c[0]} threshold must be its ground speed");
        }
    }

    /// <summary>
    /// Samples the clip on the Greek outfit. While a foot is flat on the ground its ankle must travel backwards
    /// at the clip speed (in-place clip = treadmill): that is what keeps feet from sliding in game.
    /// </summary>
    [TestCaseSource(nameof(Cycles))]
    public void FlatFootMovesBackAtClipSpeed(string clipName, float period, float speed)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Greek/Body/PlayerGreek.fbx");
        var go = Object.Instantiate(model);
        try
        {
            var animator = go.GetComponent<Animator>();
            Assert.NotNull(animator);
            animator.runtimeAnimatorController = null;
            var clip = Clip(clipName);
            const int steps = 240;
            float dt = clip.length / steps;
            var failures = new System.Collections.Generic.List<string>();
            foreach (var bone in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                var ankle = animator.GetBoneTransform(bone);
                var heights = new float[steps + 1];
                var forward = new float[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    clip.SampleAnimation(go, i * dt);
                    heights[i] = ankle.position.y - go.transform.position.y;
                    forward[i] = Vector3.Dot(ankle.position - go.transform.position, go.transform.forward);
                }
                float flat = heights.Min();
                int samples = 0;
                float sumSpeed = 0f;
                for (int i = 1; i <= steps; i++)
                {
                    if (heights[i] > flat + 0.003f || heights[i - 1] > flat + 0.003f) continue;
                    sumSpeed += (forward[i] - forward[i - 1]) / dt;
                    samples++;
                }
                Assert.Greater(samples, 3, $"{clipName} {bone}: no flat-foot frames found");
                float mean = sumSpeed / samples;
                Debug.Log($"[PlayerAnimationAssetTests] {clipName} {bone}: planted ankle {mean:0.000} m/s over {samples} samples (clip {speed} m/s)");
                if (Mathf.Abs(mean + speed) > speed * 0.08f)
                    failures.Add($"{bone}: planted foot speed {mean:0.00} m/s, expected {-speed:0.00}");
            }
            Assert.IsEmpty(failures, clipName + ": " + string.Join("; ", failures));
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
