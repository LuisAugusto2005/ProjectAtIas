using System.Collections.Generic;
using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

public class MusicSelectorTests
{
    private readonly List<Object> created = new List<Object>();
    private SceneMusic scene;
    private MusicZone big, small;

    private MusicCue Cue(string name)
    {
        var clip = AudioClip.Create(name, 4410, 1, 44100, false);
        created.Add(clip);
        return new MusicCue { clip = clip, volume = 0.5f };
    }

    [SetUp]
    public void SetUp()
    {
        big = new MusicZone { name = "big", center = new Vector3(100, 0, 0), radius = 50, music = Cue("big") };
        small = new MusicZone { name = "small", center = new Vector3(110, 0, 0), radius = 10, music = Cue("small") };
        scene = new SceneMusic
        {
            sceneName = "Test",
            exploration = Cue("explore"),
            battle = Cue("battle"),
            zones = new List<MusicZone> { big, small },
        };
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var o in created) Object.DestroyImmediate(o);
        created.Clear();
    }

    private static MusicCue Pick(SceneMusic s, Vector3? pos, bool battle = false, MusicZone current = null, float margin = 0f) =>
        MusicSelector.Pick(s, battle, pos, current, margin, out _);

    [Test]
    public void NoSceneEntry_PlaysNothing()
    {
        Assert.IsNull(Pick(null, Vector3.zero));
    }

    [Test]
    public void OutsideZones_PlaysExploration()
    {
        Assert.AreSame(scene.exploration, Pick(scene, Vector3.zero));
    }

    [Test]
    public void WithoutPlayer_PlaysExploration()
    {
        Assert.AreSame(scene.exploration, Pick(scene, null));
    }

    [Test]
    public void InsideZone_PlaysZoneTrack()
    {
        Assert.AreSame(big.music, Pick(scene, new Vector3(70, 0, 0)));
    }

    [Test]
    public void OverlappingZones_SmallerWins()
    {
        Assert.AreSame(small.music, Pick(scene, new Vector3(112, 0, 0)));
    }

    [Test]
    public void HeightIsIgnored()
    {
        Assert.AreSame(big.music, Pick(scene, new Vector3(70, 500, 0)));
    }

    [Test]
    public void Battle_OverridesZone()
    {
        Assert.AreSame(scene.battle, Pick(scene, new Vector3(112, 0, 0), battle: true));
    }

    [Test]
    public void BattleWithoutTrack_KeepsZoneTrack()
    {
        scene.battle = new MusicCue();
        Assert.AreSame(small.music, Pick(scene, new Vector3(112, 0, 0), battle: true));
    }

    [Test]
    public void ZoneWithoutClip_IsIgnored()
    {
        small.music = new MusicCue();
        Assert.AreSame(big.music, Pick(scene, new Vector3(112, 0, 0)));
    }

    [Test]
    public void ExitMargin_KeepsCurrentZoneJustOutsideItsEdge()
    {
        var justOutside = new Vector3(100 - 53, 0, 0);
        Assert.AreSame(scene.exploration, Pick(scene, justOutside, margin: 6f));
        Assert.AreSame(big.music, Pick(scene, justOutside, current: big, margin: 6f));
        Assert.AreSame(scene.exploration, Pick(scene, new Vector3(100 - 57, 0, 0), current: big, margin: 6f));
    }

    [Test]
    public void EmptyExploration_PlaysNothingOutsideZones()
    {
        scene.exploration = new MusicCue();
        Assert.IsNull(Pick(scene, Vector3.zero));
    }

    [Test]
    public void Library_FindsSceneIgnoringCase()
    {
        var library = ScriptableObject.CreateInstance<MusicLibrary>();
        created.Add(library);
        library.scenes.Add(scene);
        Assert.AreSame(scene, library.FindScene("test"));
        Assert.IsNull(library.FindScene("Other"));
        Assert.IsNull(library.FindScene(null));
    }
}
