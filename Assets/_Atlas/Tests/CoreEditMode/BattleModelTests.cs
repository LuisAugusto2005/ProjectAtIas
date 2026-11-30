using System.Collections.Generic;
using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

public class BattleModelTests
{
    private BattleDefinition def;

    [SetUp]
    public void SetUp()
    {
        def = ScriptableObject.CreateInstance<BattleDefinition>();
        def.bossMax = 100;
        def.playerMax = 50;
        def.attackMin = def.attackMax = 10;
        def.correctAnswerDamage = 20;
        def.correctAnswerHeal = 5;
        def.finalQuestion = true;
        def.wrongFinalRecovery = 0.2f;
        var strike = new BossMove { name = "Golpe", minDamage = 5, maxDamage = 5 };
        def.phases = new[]
        {
            new BossPhase { name = "1", startsAt = 1f, moves = new[] { strike } },
            new BossPhase { name = "2", startsAt = 0.5f, questionCount = 2, moves = new[] { strike } },
        };
        def.memories = new[]
        {
            new BattleMemory { itemId = "fragment_a", power = 30, flag = "memoria_fiel", bonusIfFlagTrue = MemoryBonus.ExtraPower,
                bonusAmount = 10, powerIfFlagFalse = 12, counterDamageIfFlagFalse = 7 },
            new BattleMemory { itemId = "fragment_b", power = 25, flag = "partilha", bonusIfFlagTrue = MemoryBonus.Assist, bonusAmount = 8, powerIfFlagFalse = 25 },
        };
        def.items = new[]
        {
            new BattleItem { itemId = "item.dates", effect = BattleItemEffect.Heal, amount = 30 },
            new BattleItem { itemId = "item.brick", effect = BattleItemEffect.Shield },
            new BattleItem { itemId = "item.cylinder_seal", effect = BattleItemEffect.Boost, amount = 15 },
        };
        def.questions = new[]
        {
            Question("harbor", "uruk_harbor"),
            Question("walls", "uruk_walls"),
            Question("market", "mesopotamia_market"),
        };
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(def);

    private static BattleQuestion Question(string text, string poi) =>
        new BattleQuestion { question = text, answers = new[] { "right", "wrong", "wrong", "wrong" }, correctIndex = 0, poiId = poi };

    private BattleModel Model(IEnumerable<string> items = null, Dictionary<string, bool> flags = null, IEnumerable<string> visited = null) =>
        new BattleModel(def, 1, items ?? new string[0], id => flags != null && flags.TryGetValue(id, out var v) ? v : (bool?)null, visited);

    [Test]
    public void CrossingAPhase_AsksItsQuestions_AndTheBossCannotSkipIt()
    {
        var model = Model(new[] { "fragment_a" });
        for (int i = 0; i < 4; i++) model.Attack();
        Assert.AreEqual(60, model.Boss);
        Assert.AreEqual(QuizKind.None, model.PendingQuiz);

        model.Attack();
        Assert.AreEqual(50, model.Boss);
        Assert.AreEqual(QuizKind.PhaseChange, model.PendingQuiz);
        Assert.AreEqual(2, model.PendingQuestions);
        Assert.AreEqual(0, model.PhaseIndex);
    }

    [Test]
    public void EmptyBar_AsksTheFinalQuestion_RightWins_WrongRecovers()
    {
        var model = Model();
        for (int i = 0; i < 5; i++) model.Attack();
        var q = model.NextQuestion();
        model.Answer(q, 0);
        model.Answer(model.NextQuestion(), 0); // boss 10, phase 2
        Assert.AreEqual(10, model.Boss);

        model.Attack();
        Assert.AreEqual(0, model.Boss);
        Assert.AreEqual(QuizKind.Final, model.PendingQuiz);
        Assert.AreEqual(BattleOutcome.Ongoing, model.Outcome);

        var miss = model.Answer(model.NextQuestion(), 2);
        Assert.IsFalse(miss.correct);
        Assert.AreEqual(20, model.Boss);
        Assert.AreEqual(QuizKind.None, model.PendingQuiz);

        model.Attack();
        model.Attack();
        Assert.AreEqual(QuizKind.Final, model.PendingQuiz);
        var win = model.Answer(model.NextQuestion(), 0);
        Assert.IsTrue(win.decisive);
        Assert.AreEqual(BattleOutcome.Victory, model.Outcome);
    }

    [Test]
    public void Memories_And_Items_NeedTheQuestReward()
    {
        var model = Model(new[] { "item.dates" });
        Assert.AreEqual(0, model.OwnedMemories().Count);
        Assert.IsFalse(model.CanRemember);
        Assert.AreEqual(1, model.OwnedItems().Count);
        Assert.AreEqual(0, model.Remember(def.memories[0]).damage);
    }

    // Greece: the phalanx companion. Without the flag the memory only hits; with it, the next blow is absorbed once.
    [Test]
    public void AGuardMemory_AbsorbsTheNextBossHitOnce()
    {
        def.memories = new[]
        {
            new BattleMemory { itemId = "fragment_b", power = 25, flag = "falange", bonusIfFlagTrue = MemoryBonus.Guard, powerIfFlagFalse = 25 },
        };
        var model = Model(new[] { "fragment_b" }, new Dictionary<string, bool> { { "falange", true } });
        Assert.IsTrue(model.Remember(def.memories[0]).shieldRaised);
        Assert.AreEqual(0, model.BossAct().damage, "the guarded hit must do nothing");
        Assert.AreEqual(5, model.BossAct().damage, "the guard lasts one hit");

        var alone = Model(new[] { "fragment_b" }, new Dictionary<string, bool> { { "falange", false } });
        Assert.IsFalse(alone.Remember(def.memories[0]).shieldRaised);
    }

}
