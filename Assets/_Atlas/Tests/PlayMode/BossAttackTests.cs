using System;
using System.Collections;
using Atlas.Battle;
using Atlas.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// Every boss attack, on an empty floor: it must hit exactly once (the damage hangs from it), end, and give back what it
/// borrowed: time, the light of the world and every object it made.
/// </summary>
public sealed class BossAttackTests
{
    private GameObject root;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Boss Attack Test");
        Time.captureDeltaTime = 1f / 20f; // game time, not the machine's
    }

    [TearDown]
    public void TearDown()
    {
        Time.captureDeltaTime = 0f;
        Time.timeScale = 1f;
        Object.Destroy(root);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator EveryAttack_HitsOnce_AndLeavesNothingBehind()
    {
        var camera = new GameObject("Camera").AddComponent<Camera>();
        camera.transform.SetParent(root.transform);
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(root.transform);
        body.transform.position = new Vector3(0f, 0f, 9f);
        var boss = body.AddComponent<BossPuppet>();
        var vfx = new GameObject("VFX").AddComponent<BattleVfx>();
        vfx.transform.SetParent(root.transform);
        var spectacle = new BossSpectacle(vfx);
        yield return null;
        int still = vfx.transform.childCount;

        foreach (BossMoveVisual visual in Enum.GetValues(typeof(BossMoveVisual)))
        {
            var stage = new DuelStage
            {
                bossHome = new Vector3(0f, 0f, 9f), duelSpot = Vector3.zero, forward = Vector3.forward, right = Vector3.right, distance = 9f,
                boss = boss, cam = new BattleCamera(camera), aura = Color.yellow, ground = p => new Vector3(p.x, 0f, p.z),
            };
            int hits = 0;
            bool done = false;
            IEnumerator Run()
            {
                spectacle.BeginCharge(visual, stage);
                yield return new WaitForSeconds(0.4f);
                yield return spectacle.Perform(visual, stage, () => hits++);
                done = true;
            }
            vfx.StartCoroutine(Run());
            for (int i = 0; i < 400 && !done; i++) yield return null;
            Assert.IsTrue(done, $"{visual} never ended");
            Assert.AreEqual(1, hits, $"{visual} must hit exactly once");

            // The longest scar on the ground takes about four seconds to fade. The hit stop is timed in real seconds,
            // and frames here take a millisecond of real time each: wait for both clocks.
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0; i < 100; i++) yield return null;
            Assert.AreEqual(1f, Time.timeScale, $"{visual} did not give time back");
            Assert.AreEqual(still, vfx.transform.childCount, $"{visual} left objects behind");
            Assert.AreEqual(Vector4.one, Shader.GetGlobalVector("_AtlasCurtain"), $"{visual} left the world dark");
        }
    }
}
