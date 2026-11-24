using System.Collections;
using System.Collections.Generic;
using Atlas.Audio;
using Atlas.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MusicDirectorTests
{
    private readonly List<Object> created = new List<Object>();
    private MusicLibrary library;
    private SceneMusic scene;
    private MusicZone zone;
    private GameObject player;

    private AudioClip Clip(string name)
    {
        var clip = AudioClip.Create(name, 44100 * 4, 1, 44100, false);
        created.Add(clip);
        return clip;
    }

    [SetUp]
    public void SetUp()
    {
        library = ScriptableObject.CreateInstance<MusicLibrary>();
        created.Add(library);
        library.crossfadeSeconds = 0.1f;
        zone = new MusicZone { name = "zone", center = new Vector3(100, 0, 0), radius = 10, music = new MusicCue { clip = Clip("zone") } };
        scene = new SceneMusic
        {
            sceneName = SceneManager.GetActiveScene().name,
            exploration = new MusicCue { clip = Clip("explore") },
            battle = new MusicCue { clip = Clip("battle") },
            zones = new List<MusicZone> { zone },
        };
        library.scenes.Add(scene);

        player = new GameObject("Player") { tag = "Player" };
        created.Add(player);
        MusicDirector.Create(library);
    }

    [TearDown]
    public void TearDown()
    {
        BattleStatus.Set(false);
        if (MusicDirector.Instance != null) Object.Destroy(MusicDirector.Instance.gameObject);
        foreach (var o in created) if (o != null) Object.Destroy(o);
        created.Clear();
    }

    private static IEnumerator Frames(int n = 3)
    {
        for (int i = 0; i < n; i++) yield return null;
    }

    [UnityTest]
    public IEnumerator FollowsExplorationZoneAndBattle()
    {
        yield return Frames();
        Assert.AreEqual("explore", MusicDirector.Instance.CurrentClip.name);

        player.transform.position = new Vector3(102, 0, 0);
        yield return Frames();
        Assert.AreEqual("zone", MusicDirector.Instance.CurrentClip.name);

        BattleStatus.Set(true);
        yield return Frames();
        Assert.AreEqual("battle", MusicDirector.Instance.CurrentClip.name);

        BattleStatus.Set(false);
        player.transform.position = Vector3.zero;
        yield return Frames();
        Assert.AreEqual("explore", MusicDirector.Instance.CurrentClip.name);
    }

    [UnityTest]
    public IEnumerator SwappingAClipInTheLibrary_SwitchesLive()
    {
        yield return Frames();
        scene.exploration.clip = Clip("replacement");
        yield return Frames();
        Assert.AreEqual("replacement", MusicDirector.Instance.CurrentClip.name);
    }

    [UnityTest]
    public IEnumerator OverrideAndDisabledMusic()
    {
        yield return Frames();
        MusicDirector.Instance.PlayOverride(Clip("ending"));
        yield return Frames();
        Assert.AreEqual("ending", MusicDirector.Instance.CurrentClip.name);

        MusicDirector.Instance.ClearOverride();
        library.musicEnabled = false;
        yield return Frames();
        Assert.IsNull(MusicDirector.Instance.CurrentClip);
    }
}
