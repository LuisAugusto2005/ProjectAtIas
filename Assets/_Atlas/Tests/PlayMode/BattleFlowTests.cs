using System.Collections;
using System.Collections.Generic;
using Atlas.Battle;
using Atlas.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Runs whole fights through the HUD's Pick (what a mouse click calls), at 10x speed.</summary>
public class BattleFlowTests
{
    private readonly List<Object> spawned = new List<Object>();
    private PlayerController player;
    private BattleController battle;
    private Transform respawn;

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        foreach (var o in spawned) if (o != null) Object.Destroy(o);
        spawned.Clear();
    }

    private T Spawn<T>(T o) where T : Object
    {
        spawned.Add(o);
        return o;
    }

    private void BuildArena(int bossDamage)
    {
        var ground = Spawn(GameObject.CreatePrimitive(PrimitiveType.Plane));
        ground.transform.localScale = Vector3.one * 6f;

        var playerGo = Spawn(new GameObject("Player"));
        player = playerGo.AddComponent<PlayerController>();
        playerGo.transform.position = new Vector3(0f, 0.1f, -20f);

        var cameraGo = Spawn(new GameObject("Camera"));
        cameraGo.AddComponent<Camera>();
        cameraGo.tag = "MainCamera";
        var orbit = cameraGo.AddComponent<ThirdPersonCameraController>();
        orbit.target = playerGo.transform;

        var bossGo = Spawn(GameObject.CreatePrimitive(PrimitiveType.Cube));
        Object.Destroy(bossGo.GetComponent<Collider>());
        bossGo.transform.SetPositionAndRotation(new Vector3(0f, 0f, 10f), Quaternion.Euler(0f, 180f, 0f));
        var puppet = bossGo.AddComponent<BossPuppet>();

        respawn = Spawn(new GameObject("Respawn")).transform;
        respawn.position = new Vector3(0f, 0f, -25f);

        var def = Spawn(ScriptableObject.CreateInstance<BattleDefinition>());
        def.bossMax = 60;
        def.playerMax = 40;
        def.attackMin = def.attackMax = 20;
        def.correctAnswerDamage = 10;
        def.introLine = "intro";
        def.victoryLine = "won";
        def.defeatLine = "lost";
        var move = new BossMove { name = "Golpe", minDamage = bossDamage, maxDamage = bossDamage, visual = BossMoveVisual.Strike };
        var wall = new BossMove { name = "Muralha", minDamage = bossDamage, maxDamage = bossDamage, visual = BossMoveVisual.Wall, guardPercent = 50 };
        def.phases = new[]
        {
            new BossPhase { startsAt = 1f, moves = new[] { move, wall } },
            new BossPhase { startsAt = 0.5f, questionCount = 1, quizLine = "quiz", openingLine = "phase 2", moves = new[] { move } },
        };
        def.memories = new[] { new BattleMemory { itemId = "fragment_a", displayName = "Fragmento", power = 30 } };
        def.items = new[] { new BattleItem { itemId = "item.brick", displayName = "Tijolo", effect = BattleItemEffect.Shield } };
        def.questions = new[]
        {
            new BattleQuestion { question = "q1", answers = new[] { "a", "b", "c", "d" }, explanation = "e1" },
            new BattleQuestion { question = "q2", answers = new[] { "a", "b", "c", "d" }, explanation = "e2" },
        };

        var battleGo = Spawn(new GameObject("Battle"));
        battle = battleGo.AddComponent<BattleController>();
        battle.definition = def;
        battle.boss = puppet;
        battle.bossPoint = bossGo.transform;
        battle.respawnPoint = respawn;
        battle.duelDistance = 8f;
        battle.testStartKey = UnityEngine.InputSystem.Key.None;
    }

    /// <summary>Answers every prompt: the given command, the right (or a wrong) answer, and continues.</summary>
    private IEnumerator Drive(int command, bool answerRight, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (battle.InBattle && Time.realtimeSinceStartup < end)
        {
            var hud = battle.Hud;
            if (hud != null)
            {
                if (hud.IsChoosing) hud.Pick(Mathf.Min(command, hud.OptionCount - 1));
                else if (hud.IsAsking) hud.Pick(answerRight ? battle.CorrectDisplayIndex : (battle.CorrectDisplayIndex + 1) % 4);
                else if (hud.IsWaiting) hud.Pick(0);
            }
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator Fight_CanBeWon_AndGivesControlBack()
    {
        BuildArena(bossDamage: 3);
        bool won = false, unlocked = false;
        battle.onVictory.AddListener(() => won = true);
        battle.onUnlocked.AddListener(() => unlocked = true);
        yield return null;
        Assert.IsTrue(unlocked, "ignoreQuestRequirements unlocks the fight at start");

        Time.timeScale = 10f;
        battle.Begin();
        yield return null;
        Assert.IsTrue(battle.InBattle);
        Assert.IsTrue(BattleStatus.InBattle);
        Assert.IsTrue(player.ScriptedControl, "the player does not walk during the fight");

        yield return Drive(command: 0, answerRight: true, seconds: 90f);

        Assert.IsFalse(battle.InBattle, "the fight ended");
        Assert.IsTrue(won && battle.Won);
        Assert.IsFalse(battle.boss.gameObject.activeSelf, "the beaten boss leaves the arena");
        Assert.IsFalse(BattleStatus.InBattle);
        Assert.IsFalse(player.ScriptedControl);
        Assert.IsFalse(player.IsDialogueActive);
        Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
        Assert.Greater(battle.Model.CorrectAnswers, 0, "the phase change and the final blow asked questions");
        Assert.AreEqual(battle.Model.QuestionsAsked, battle.Model.CorrectAnswers);
    }

    [UnityTest]
    public IEnumerator Fight_CanBeLost_AndSendsThePlayerBack()
    {
        BuildArena(bossDamage: 50);
        bool lost = false;
        battle.onDefeat.AddListener(() => lost = true);
        yield return null;

        Time.timeScale = 10f;
        battle.Begin();
        yield return Drive(command: 0, answerRight: false, seconds: 60f);

        Assert.IsFalse(battle.InBattle);
        Assert.IsTrue(lost);
        Assert.IsFalse(battle.Won);
        Assert.IsTrue(battle.boss.gameObject.activeSelf, "the boss stays for the retry");
        Assert.IsFalse(BattleStatus.InBattle);
        Assert.Less(Vector3.Distance(player.transform.position, respawn.position), 0.5f, "back to the respawn point");
        Assert.IsFalse(player.ScriptedControl);
    }

    [UnityTest]
    public IEnumerator Memories_And_Items_ComeFromTestRewards()
    {
        BuildArena(bossDamage: 1);
        yield return null;
        Time.timeScale = 10f;
        battle.Begin();
        float end = Time.realtimeSinceStartup + 30f;
        while (!(battle.Hud != null && battle.Hud.IsChoosing) && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(battle.Model.CanRemember, "grantTestRewards gives the fragments");
        Assert.IsTrue(battle.Model.CanUseItem, "grantTestRewards gives the items");

        battle.Hud.Pick(1); // Lembrar
        while (!(battle.Hud.IsChoosing && battle.Hud.OptionCount == 1) && Time.realtimeSinceStartup < end) yield return null;
        battle.Hud.Pick(0);
        while (battle.Model.CanRemember && Time.realtimeSinceStartup < end) yield return null;
        Assert.AreEqual(30, battle.Model.BossMax - battle.Model.Boss, "the fragment hit for its power");
        yield return Drive(command: 0, answerRight: true, seconds: 60f);
        Assert.IsTrue(battle.Won);
    }
}
