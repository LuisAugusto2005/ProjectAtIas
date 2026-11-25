using Atlas.Core;
using NUnit.Framework;

/// <summary>
/// Line B's shaduf. The rules have no Unity in them, so the beam can be driven a step at a time
/// here: hold it level and the furrow fills, let it fall and the water spills.
/// </summary>
public class WaterBalancePuzzleTests
{
    private const float Step = 1f / 60f;

    /// <summary>
    /// Plays <paramref name="seconds"/> with a player who keeps correcting towards the middle: push
    /// back when the beam has drifted off centre, let go while it is there. A push is twice as fast
    /// as the fall, so pushing the whole time would throw the beam out the other side — which is the
    /// game, and is why this is what a player actually does.
    /// </summary>
    private static void HoldLevel(WaterBalancePuzzle puzzle, float seconds)
    {
        for (float t = 0f; t < seconds; t += Step)
            puzzle.Tick(Step, puzzle.Tilt > 0.03f ? -1 : puzzle.Tilt < -0.03f ? 1 : 0);
    }

    [Test]
    public void ABeamLeftAlone_Falls_AndCarriesNothing()
    {
        var puzzle = new WaterBalancePuzzle(seed: 1);
        for (int i = 0; i < 120; i++) puzzle.Tick(Step, 0);

        Assert.IsFalse(puzzle.IsLevel,
            "Sem ninguém segurando, a viga tem de sair do fio: é isso que faz o minijogo existir.");
        Assert.AreEqual(0f, puzzle.Held,
            "Fora da faixa não sobe água nenhuma.");
        Assert.IsFalse(puzzle.IsSolved);
    }

    [Test]
    public void HoldingAgainstTheFall_FillsTheFurrow()
    {
        var puzzle = new WaterBalancePuzzle(holdSeconds: 3f, seed: 2);
        HoldLevel(puzzle, 6f);

        Assert.IsTrue(puzzle.IsSolved,
            "Empurrando sempre para o lado contrário ao da queda, a viga fica no fio e o sulco enche.");
        Assert.AreEqual(puzzle.Goal, puzzle.Held, 0.001f,
            "O tempo segurado não passa do que a subida pede.");
    }

    [Test]
    public void LeavingTheBand_SpillsEverythingBanked()
    {
        var puzzle = new WaterBalancePuzzle(holdSeconds: 10f, seed: 3);
        HoldLevel(puzzle, 1f);
        Assert.Greater(puzzle.Held, 0f, "Um segundo no fio tem de contar.");

        // Agora o jogador empurra junto com a queda, e a viga sai da faixa.
        for (int i = 0; i < 120; i++) puzzle.Tick(Step, puzzle.Tilt >= 0f ? 1 : -1);

        Assert.IsFalse(puzzle.IsLevel);
        Assert.AreEqual(0f, puzzle.Held, "Sair do fio entorna o balde: a conta recomeça do zero.");
        Assert.GreaterOrEqual(puzzle.Spills, 1);
    }

    [Test]
    public void SpillingManyTimes_NeverLocksTheLift()
    {
        var puzzle = new WaterBalancePuzzle(holdSeconds: 2f, seed: 4);
        for (int round = 0; round < 8; round++)
        {
            HoldLevel(puzzle, 0.5f);
            for (int i = 0; i < 60; i++) puzzle.Tick(Step, puzzle.Tilt >= 0f ? 1 : -1);
        }
        Assert.Greater(puzzle.Spills, 0, "O teste só vale se a água chegou a entornar.");

        HoldLevel(puzzle, 5f);
        Assert.IsTrue(puzzle.IsSolved,
            "Errar custa tempo e nada mais: depois de qualquer número de quedas ainda dá para resolver, " +
            "como no recibo da Linha A.");
    }

    [Test]
    public void TheBeamStaysOnItsTrack_AndStopsOnceSolved()
    {
        var puzzle = new WaterBalancePuzzle(holdSeconds: 1f, seed: 5);
        for (int i = 0; i < 600; i++)
        {
            puzzle.Tick(Step, i % 2 == 0 ? 1 : -1);
            Assert.That(puzzle.Tilt, Is.InRange(-1f, 1f), "A viga não sai do trilho.");
        }

        HoldLevel(puzzle, 3f);
        Assert.IsTrue(puzzle.IsSolved);
        float settled = puzzle.Tilt;
        puzzle.Tick(Step, 1);
        Assert.AreEqual(settled, puzzle.Tilt,
            "Resolvido, o painel só espera para fechar: mexer depois não muda nada.");
    }

    [Test]
    public void ItRefusesSettingsThatWouldMakeNoGame()
    {
        Assert.Throws<System.ArgumentException>(() => new WaterBalancePuzzle(holdSeconds: 0f));
        Assert.Throws<System.ArgumentException>(() => new WaterBalancePuzzle(tolerance: 0f));
        Assert.Throws<System.ArgumentException>(() => new WaterBalancePuzzle(tolerance: 1f));
        Assert.Throws<System.ArgumentException>(() => new WaterBalancePuzzle(drift: 0f));
    }
}
