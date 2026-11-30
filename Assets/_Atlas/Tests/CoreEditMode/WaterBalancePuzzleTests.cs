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
    public void LeavingTheBand_PoursTheWaterOut_ARateAtATime()
    {
        var puzzle = new WaterBalancePuzzle(holdSeconds: 10f, spillSpeed: 0.8f, seed: 3);
        HoldLevel(puzzle, 3f);
        float banked = puzzle.Held;
        Assert.Greater(banked, 1f, "Três segundos no fio têm de contar.");

        // Meio segundo de descuido, e o jogador pega a viga de volta.
        Fall(puzzle, 0.5f);
        Assert.Greater(puzzle.Held, banked - 0.8f,
            "Um escorregão curto entorna um pouco, não o balde inteiro: é por isso que não zera.");
        Assert.Less(puzzle.Held, banked, "Mas entorna: fora do fio a água desce.");
        Assert.AreEqual(1, puzzle.Spills, "Um escorregão, um derramamento — não um por quadro.");

        // Agora ele larga de vez, por tempo mais que suficiente para esvaziar o que tinha.
        Fall(puzzle, 10f);
        Assert.AreEqual(0f, puzzle.Held, "Uma viga largada esvazia o balde até o fim.");
        Assert.IsFalse(puzzle.IsSolved);
    }

    /// <summary>Empurra junto com a queda, que é o que tira a viga da faixa e a mantém fora.</summary>
    private static void Fall(WaterBalancePuzzle puzzle, float seconds)
    {
        for (float t = 0f; t < seconds; t += Step)
            puzzle.Tick(Step, puzzle.Tilt >= 0f ? 1 : -1);
    }
}
