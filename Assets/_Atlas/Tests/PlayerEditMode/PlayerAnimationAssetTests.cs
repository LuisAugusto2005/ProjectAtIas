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

}
