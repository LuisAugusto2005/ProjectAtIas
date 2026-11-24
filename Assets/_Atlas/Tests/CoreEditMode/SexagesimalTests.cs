using Atlas.Core.Puzzles;
using NUnit.Framework;

/// <summary>
/// The barley receipt of line A: a vertical wedge is 1, a horizontal wedge is 10, columns are
/// base 60. The lesson is the notation, so the rules must reject the right total written the
/// wrong way, and the critique must never hand over the number.
/// </summary>
public class SexagesimalTests
{
    private static ReceiptLine[] Receipt(params int[] quantities)
    {
        var lines = new ReceiptLine[quantities.Length];
        for (int i = 0; i < quantities.Length; i++)
            lines[i] = new ReceiptLine { label = $"entrega {i + 1}", quantity = quantities[i] };
        return lines;
    }

    [Test]
    public void Value_OneCunhaThreePregos_Is13()
    {
        Assert.AreEqual(13, Sexagesimal.Value(new[] { 1 }, new[] { 3 }));
    }

    [Test]
    public void Value_TwoColumns_UsesBase60()
    {
        // Um prego na coluna dos sessenta e um na das unidades: 60 + 1.
        Assert.AreEqual(61, Sexagesimal.Value(new[] { 0, 0 }, new[] { 1, 1 }));
    }

    [Test]
    public void Columns_Of3661_IsOneOneOne()
    {
        Assert.AreEqual(new[] { 1, 1, 1 }, Sexagesimal.Columns(3661));
        Assert.AreEqual(3, Sexagesimal.ColumnCount(3661));
    }

    [Test]
    public void TryValue_TenPregosInAColumn_IsTooManyUnits()
    {
        Assert.IsFalse(Sexagesimal.TryValue(new[] { 0 }, new[] { 10 }, out _, out SignError error));
        Assert.AreEqual(SignError.TooManyUnits, error);
    }

    [Test]
    public void TryValue_SixCunhasInAColumn_IsTooManyTens()
    {
        Assert.IsFalse(Sexagesimal.TryValue(new[] { 6 }, new[] { 0 }, out _, out SignError error));
        Assert.AreEqual(SignError.TooManyTens, error);
    }

    [Test]
    public void TryValue_NoMarks_IsEmpty()
    {
        Assert.IsFalse(Sexagesimal.TryValue(new[] { 0, 0 }, new[] { 0, 0 }, out _, out SignError error));
        Assert.AreEqual(SignError.Empty, error);
    }

    [Test]
    public void TryValue_MismatchedArrays_IsMalformed()
    {
        Assert.IsFalse(Sexagesimal.TryValue(new[] { 0 }, new[] { 1, 1 }, out _, out SignError error));
        Assert.AreEqual(SignError.Malformed, error);
    }

    [Test]
    public void Check_ExactTotal_IsCorrect()
    {
        // 23 + 14 + 24 = 61, que obriga o carry: um prego nos sessenta, um nas unidades.
        var verdict = SexagesimalReceipt.Check(Receipt(23, 14, 24),
            new[] { 0, 0 }, new[] { 1, 1 }, out int entered, out int target);
        Assert.AreEqual(61, target);
        Assert.AreEqual(61, entered);
        Assert.AreEqual(SexagesimalVerdict.Correct, verdict);
    }

    [Test]
    public void Check_RightTotalWrittenAsSixCunhas_IsOverflowColumn()
    {
        // Seis cunhas deitadas e um prego somam 61 — e é exatamente o que a notação não aceita.
        var verdict = SexagesimalReceipt.Check(Receipt(23, 14, 24),
            new[] { 0, 6 }, new[] { 0, 1 }, out int entered, out int target);
        Assert.AreEqual(61, target);
        Assert.AreEqual(61, entered, "a conta está certa; o que está errado é a escrita");
        Assert.AreEqual(SexagesimalVerdict.OverflowColumn, verdict);
    }

    [Test]
    public void Check_WrongTotal_IsWrongTotal()
    {
        var verdict = SexagesimalReceipt.Check(Receipt(23, 14, 24),
            new[] { 0, 0 }, new[] { 1, 2 }, out int entered, out _);
        Assert.AreEqual(62, entered);
        Assert.AreEqual(SexagesimalVerdict.WrongTotal, verdict);
    }

    [Test]
    public void Critique_NamesTheDirectionAndNeverTheTarget()
    {
        string over = SexagesimalReceipt.Critique(SexagesimalVerdict.WrongTotal, 62, 61, 1);
        string under = SexagesimalReceipt.Critique(SexagesimalVerdict.WrongTotal, 60, 61, 1);

        StringAssert.Contains("Sobrou", over);
        StringAssert.Contains("Faltou", under);
        foreach (string line in new[] { over, under })
            StringAssert.DoesNotContain("61", line, "a crítica explica, nunca entrega a resposta");
    }

    [Test]
    public void Critique_EscalatesAndEndsWithTheScribeOffering()
    {
        string first = SexagesimalReceipt.Critique(SexagesimalVerdict.WrongTotal, 62, 61, 1);
        string second = SexagesimalReceipt.Critique(SexagesimalVerdict.WrongTotal, 62, 61, 2);
        string third = SexagesimalReceipt.Critique(SexagesimalVerdict.WrongTotal, 62, 61, 3);

        Assert.AreNotEqual(first, second);
        StringAssert.Contains("juntos", third, "no terceiro erro o Escriba escreve com o jogador");
    }

    [Test]
    public void Critique_ForOverflow_NamesTheRuleOnTheSecondTry()
    {
        string second = SexagesimalReceipt.Critique(SexagesimalVerdict.OverflowColumn, 61, 61, 2);
        StringAssert.Contains("Dez pregos", second);
        StringAssert.Contains("seis cunhas", second.ToLowerInvariant());
    }

    [Test]
    public void Describe_IsPortugueseSingularAndPlural()
    {
        Assert.AreEqual("1 cunha deitada e 1 prego", Sexagesimal.Describe(1, 1));
        Assert.AreEqual("3 cunhas deitadas e 4 pregos", Sexagesimal.Describe(3, 4));
        Assert.AreEqual("2 pregos", Sexagesimal.Describe(0, 2));
        Assert.AreEqual("2 cunhas deitadas", Sexagesimal.Describe(2, 0));
        Assert.AreEqual("nada", Sexagesimal.Describe(0, 0));
    }
}
