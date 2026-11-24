using Atlas.Core.Puzzles;
using NUnit.Framework;

/// <summary>
/// The water of line B. Order matters because each step is what gives the next one water, but a
/// mistake must never reset the canal or lock it: a puzzle that can strand the player would make
/// a quest node unreachable, which this level does not allow anywhere.
/// </summary>
public class SluiceNetworkTests
{
    private const string Head = "sluice.head";
    private const string Field = "sluice.field";
    private const string Village = "sluice.village";

    private SluiceNetwork network;

    [SetUp]
    public void SetUp()
    {
        network = new SluiceNetwork(new[]
        {
            new SluiceDefinition { id = Head, displayName = "Comporta da Cabeceira", openWhenSolved = true, order = 1 },
            new SluiceDefinition { id = Field, displayName = "Comporta dos Campos", openWhenSolved = true, order = 3 },
            // A da aldeia existe para a decisão ter sobre o que ser: fora da solução, de propósito.
            new SluiceDefinition { id = Village, displayName = "Comporta da Aldeia", openWhenSolved = false, order = 0 },
        }, shadufOrder: 2);
    }

    private void SolveInOrder()
    {
        Assert.AreEqual(SluiceResult.Ok, network.Set(Head, true));
        Assert.AreEqual(SluiceResult.Ok, network.RaiseShaduf());
        Assert.AreEqual(SluiceResult.Solved, network.Set(Field, true));
    }

    [Test]
    public void FieldGateBeforeHead_IsOutOfOrder_AndChangesNothing()
    {
        Assert.AreEqual(SluiceResult.OutOfOrder, network.Set(Field, true));
        Assert.IsFalse(network.IsOpen(Field), "recusar não pode mexer na comporta");
        Assert.AreEqual(1, network.Mistakes);
        Assert.IsFalse(network.Solved);
    }

    [Test]
    public void HeadThenShadufThenField_Solves()
    {
        SolveInOrder();
        Assert.IsTrue(network.Solved);
        Assert.AreEqual(0, network.Mistakes);
        Assert.IsTrue(network.ShadufRaised);
    }

    [Test]
    public void RaiseShaduf_WithTheHeadGateShut_IsNoWaterYet()
    {
        Assert.AreEqual(SluiceResult.NoWaterYet, network.RaiseShaduf());
        Assert.IsFalse(network.ShadufRaised);
        Assert.AreEqual(1, network.Mistakes);
    }

    [Test]
    public void Solved_IgnoresFurtherChanges()
    {
        SolveInOrder();

        Assert.AreEqual(SluiceResult.AlreadyThere, network.Set(Head, false));
        Assert.IsTrue(network.IsOpen(Head), "um canal resolvido não se desfaz");
        Assert.AreEqual(SluiceResult.AlreadyThere, network.Set(Village, true));
        Assert.IsTrue(network.Solved);
    }

    [Test]
    public void VillageGate_IsOptional_AndDoesNotBlockSolve()
    {
        // Abrir a da aldeia primeiro é permitido e não conta erro: ela está fora da ordem.
        Assert.AreEqual(SluiceResult.Ok, network.Set(Village, true));
        Assert.AreEqual(0, network.Mistakes);

        SolveInOrder();
        Assert.IsTrue(network.Solved);
        Assert.IsTrue(network.IsOpen(Village), "a escolha do jogador sobre a aldeia sobrevive");
    }

    [Test]
    public void AnyNumberOfMistakes_NeverLocksTheNetwork()
    {
        for (int i = 0; i < 5; i++)
        {
            network.Set(Field, true);
            network.RaiseShaduf();
        }
        Assert.AreEqual(10, network.Mistakes);
        Assert.IsFalse(network.Solved);

        SolveInOrder();
        Assert.IsTrue(network.Solved, "errar à vontade não pode travar a linha");
    }

    [Test]
    public void OpenedGate_CanBeUndoneWhileUnsolved()
    {
        Assert.AreEqual(SluiceResult.Ok, network.Set(Head, true));
        Assert.AreEqual(SluiceResult.Ok, network.Set(Head, false));
        Assert.IsFalse(network.IsOpen(Head));
        Assert.AreEqual(0, network.Mistakes, "desfazer não é erro");
    }

    [Test]
    public void Reset_ShutsEveryGate_AndLowersTheShaduf()
    {
        network.Set(Head, true);
        network.RaiseShaduf();
        network.Set(Village, true);

        network.Reset();

        Assert.IsFalse(network.IsOpen(Head));
        Assert.IsFalse(network.IsOpen(Village));
        Assert.IsFalse(network.ShadufRaised);
        Assert.IsFalse(network.Solved);
    }

    [Test]
    public void UnknownGate_IsReportedAndIgnored()
    {
        Assert.AreEqual(SluiceResult.Unknown, network.Set("sluice.nope", true));
        Assert.AreEqual(0, network.Mistakes, "um id errado é bug de autoria, não erro do jogador");
    }

    [Test]
    public void SameStateTwice_IsAlreadyThere()
    {
        network.Set(Head, true);
        Assert.AreEqual(SluiceResult.AlreadyThere, network.Set(Head, true));
        Assert.AreEqual(0, network.Mistakes);
    }
}
