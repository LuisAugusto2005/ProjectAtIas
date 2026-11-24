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
    public void Attack_LowersTheBossBar()
    {
        var model = Model();
        var hit = model.Attack();
        Assert.AreEqual(10, hit.damage);
        Assert.AreEqual(90, model.Boss);
        Assert.AreEqual(QuizKind.None, model.PendingQuiz);
    }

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
    public void BigHit_StopsAtOne_WhileAPhaseIsAhead()
    {
        def.attackMin = def.attackMax = 500;
        var model = Model();
        model.Attack();
        Assert.AreEqual(1, model.Boss);
        Assert.AreEqual(QuizKind.PhaseChange, model.PendingQuiz);
    }

    [Test]
    public void RightAnswers_Damage_Heal_AndStartTheNextPhase()
    {
        var model = Model();
        for (int i = 0; i < 5; i++) model.Attack();
        model.BossAct(); // player 45

        var q = model.NextQuestion();
        var first = model.Answer(q, q.correctIndex);
        Assert.IsTrue(first.correct);
        Assert.AreEqual(20, first.damage);
        Assert.AreEqual(5, first.heal);
        Assert.AreEqual(30, model.Boss);
        Assert.AreEqual(50, model.Player);
        Assert.AreEqual(QuizKind.PhaseChange, model.PendingQuiz);

        var second = model.NextQuestion();
        Assert.AreNotSame(q, second, "a question is not repeated while others are left");
        var wrong = model.Answer(second, 1);
        Assert.IsFalse(wrong.correct);
        Assert.AreEqual(0, wrong.damage);
        Assert.AreEqual(QuizKind.None, model.PendingQuiz);
        Assert.AreEqual(1, model.PhaseIndex);
        Assert.AreEqual(2, model.QuestionsAsked);
        Assert.AreEqual(1, model.CorrectAnswers);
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
    public void NoFinalQuestion_EmptyBarWins()
    {
        def.finalQuestion = false;
        def.phases = new[] { def.phases[0] };
        def.attackMin = def.attackMax = 100;
        var model = Model();
        model.Attack();
        Assert.AreEqual(BattleOutcome.Victory, model.Outcome);
    }

    [Test]
    public void Memory_FlagTrue_IsStronger_FlagFalse_IsWeakAndHitsBack()
    {
        var faithful = Model(new[] { "fragment_a" }, new Dictionary<string, bool> { { "memoria_fiel", true } });
        var strong = faithful.Remember(faithful.OwnedMemories()[0]);
        Assert.AreEqual(40, strong.damage);
        Assert.IsTrue(strong.strong);
        Assert.IsFalse(faithful.CanRemember, "each memory is used once");

        var liar = Model(new[] { "fragment_a" }, new Dictionary<string, bool> { { "memoria_fiel", false } });
        var weak = liar.Remember(liar.OwnedMemories()[0]);
        Assert.AreEqual(12, weak.damage);
        Assert.IsTrue(weak.weak);
        Assert.AreEqual(7, weak.counterDamage);
        Assert.AreEqual(43, liar.Player);

        var undecided = Model(new[] { "fragment_a" });
        Assert.AreEqual(30, undecided.Remember(undecided.OwnedMemories()[0]).damage, "unset flag = base power");
    }

    [Test]
    public void Memory_Assist_AddsASecondHit()
    {
        var model = Model(new[] { "fragment_b" }, new Dictionary<string, bool> { { "partilha", true } });
        var hit = model.Remember(model.OwnedMemories()[0]);
        Assert.AreEqual(25, hit.damage);
        Assert.AreEqual(8, hit.assistDamage);
        Assert.AreEqual(67, model.Boss);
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

    [Test]
    public void Items_Heal_Shield_Boost()
    {
        var model = Model(new[] { "item.dates", "item.brick", "item.cylinder_seal", "fragment_b" });
        model.BossAct();
        Assert.AreEqual(45, model.Player);
        Assert.AreEqual(5, model.UseItem(def.items[0]).heal, "heal is capped at the max");
        Assert.AreEqual(50, model.Player);

        Assert.IsTrue(model.UseItem(def.items[1]).shieldRaised);
        var blocked = model.BossAct();
        Assert.IsTrue(blocked.shielded);
        Assert.AreEqual(0, blocked.damage);
        Assert.AreEqual(5, model.BossAct().damage, "the shield lasts one hit");

        model.UseItem(def.items[2]);
        var boosted = model.Remember(model.OwnedMemories()[0]);
        Assert.IsTrue(boosted.boosted);
        Assert.AreEqual(40, boosted.damage);
        Assert.AreEqual(0, model.Boost);
        Assert.IsFalse(model.CanUseItem);
    }

    [Test]
    public void BossGuard_BlocksPartOfTheNextHit()
    {
        def.phases[0].moves[0].guardPercent = 50;
        var model = Model();
        model.BossAct();
        Assert.AreEqual(50, model.GuardPercent);
        var hit = model.Attack();
        Assert.AreEqual(5, hit.damage);
        Assert.AreEqual(5, hit.blocked);
        Assert.AreEqual(0, model.GuardPercent);
    }

    [Test]
    public void PlayerAtZero_LosesTheFight()
    {
        def.phases[0].moves[0].minDamage = def.phases[0].moves[0].maxDamage = 60;
        var model = Model();
        model.BossAct();
        Assert.AreEqual(0, model.Player);
        Assert.AreEqual(BattleOutcome.Defeat, model.Outcome);
    }

    [Test]
    public void Questions_AboutVisitedPlaces_AreAskedFirst()
    {
        var model = Model(visited: new[] { "uruk_walls" });
        for (int i = 0; i < 5; i++) model.Attack();
        Assert.AreEqual("walls", model.NextQuestion().question);
    }

    [Test]
    public void AnswerOrder_IsAPermutation()
    {
        var model = Model();
        var order = model.AnswerOrder(def.questions[0]);
        CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, order);
    }

    [Test]
    public void Questions_AreDrawnFromTaughtOnesFirst()
    {
        def.questions = new[]
        {
            new BattleQuestion { question = "A?", answers = new[] { "x", "y" }, correctIndex = 0, teachingNode = "lore.a" },
            new BattleQuestion { question = "B?", answers = new[] { "x", "y" }, correctIndex = 0, teachingNode = "lore.b" },
        };
        for (int seed = 0; seed < 20; seed++)
        {
            var model = new BattleModel(def, seed, new string[0], null, null, id => id == "lore.b");
            Assert.AreEqual("B?", model.NextQuestion().question, "Only the question whose lore node was reached is asked first.");
        }
    }

    [Test]
    public void Questions_FallBackWhenNothingWasTaught()
    {
        def.questions = new[] { new BattleQuestion { question = "A?", answers = new[] { "x", "y" }, correctIndex = 0, teachingNode = "lore.a" } };
        var model = new BattleModel(def, 1, new string[0], null, null, _ => false);
        Assert.AreEqual("A?", model.NextQuestion().question, "A fight must never run out of questions.");
    }

    [Test]
    public void Questions_NeverDrawUntaughtOnesWhileATaughtOneExists()
    {
        def.questions = new[]
        {
            new BattleQuestion { question = "Taught?", answers = new[] { "x", "y" }, correctIndex = 0, teachingNode = "lore.a" },
            new BattleQuestion { question = "Untaught?", answers = new[] { "x", "y" }, correctIndex = 0, teachingNode = "lore.z" },
        };
        var model = new BattleModel(def, 3, new string[0], null, null, id => id == "lore.a");
        for (int i = 0; i < 3; i++)
            Assert.AreEqual("Taught?", model.NextQuestion().question, "The taught set recycles; the untaught question never comes in.");
    }
}
