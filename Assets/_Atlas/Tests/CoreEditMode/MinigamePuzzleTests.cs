using System;
using Atlas.Core;
using NUnit.Framework;

/// <summary>The two minigames' rules: the barley receipt (line A) and the cone mosaic (final puzzle).</summary>
public class MinigamePuzzleTests
{
    // ---- receipt -----------------------------------------------------------

    [Test]
    public void SignValues_AreSystemS_OneTenSixty()
    {
        Assert.AreEqual(1, (int)CountSign.SmallNotch);
        Assert.AreEqual(10, (int)CountSign.Circle);
        Assert.AreEqual(60, (int)CountSign.LargeNotch);
    }

    [Test]
    public void Receipt_RejectsEmptyOrNonPositiveCounts()
    {
        Assert.Throws<ArgumentException>(() => new ReceiptPuzzle(null));
        Assert.Throws<ArgumentException>(() => new ReceiptPuzzle(new int[0]));
        Assert.Throws<ArgumentException>(() => new ReceiptPuzzle(new[] { 12, 0 }));
    }

    [Test]
    public void Receipt_SignsAddUp()
    {
        var receipt = new ReceiptPuzzle(new[] { 75 });
        receipt.Press(CountSign.LargeNotch);
        receipt.Press(CountSign.Circle);
        receipt.Press(CountSign.SmallNotch);
        receipt.Press(CountSign.SmallNotch);
        Assert.AreEqual(72, receipt.Total);
    }

    [Test]
    public void Receipt_WrongTotalsAreAnswered_NotPunished()
    {
        var receipt = new ReceiptPuzzle(new[] { 12 });
        receipt.Press(CountSign.Circle);
        Assert.AreEqual(ReceiptCheck.TooFew, receipt.Check());
        receipt.Press(CountSign.Circle);
        Assert.AreEqual(ReceiptCheck.TooMany, receipt.Check());

        Assert.IsTrue(receipt.Erase());
        receipt.Press(CountSign.SmallNotch);
        receipt.Press(CountSign.SmallNotch);
        Assert.AreEqual(ReceiptCheck.Correct, receipt.Check());
        Assert.IsTrue(receipt.IsSolved);
    }

    [Test]
    public void Receipt_ACorrectLineMovesToFreshClay_AndSolvesAfterTheLast()
    {
        var receipt = new ReceiptPuzzle(new[] { 60, 21 });
        receipt.Press(CountSign.LargeNotch);
        Assert.AreEqual(ReceiptCheck.Correct, receipt.Check());
        Assert.AreEqual(1, receipt.Line);
        Assert.AreEqual(21, receipt.Target);
        Assert.AreEqual(0, receipt.Total);
        Assert.IsFalse(receipt.IsSolved);

        receipt.Press(CountSign.Circle);
        receipt.Press(CountSign.Circle);
        receipt.Press(CountSign.SmallNotch);
        receipt.Check();
        Assert.IsTrue(receipt.IsSolved);

        receipt.Press(CountSign.Circle); // pressing a finished receipt does nothing
        Assert.AreEqual(0, receipt.Total);
    }

    [Test]
    public void Receipt_EraseOnBlankClayIsHarmless()
    {
        var receipt = new ReceiptPuzzle(new[] { 3 });
        Assert.IsFalse(receipt.Erase());
        receipt.Press(CountSign.Circle);
        receipt.Clear();
        Assert.AreEqual(0, receipt.Total);
    }

    // ---- cone mosaic -------------------------------------------------------

    [Test]
    public void Pattern_UsesAllThreeColours_AndRepeats()
    {
        var seen = new bool[3];
        for (int y = 0; y < 6; y++)
            for (int x = 0; x < 4; x++)
            {
                seen[(int)ConeMosaicPuzzle.Pattern(x, y)] = true;
                Assert.AreEqual(ConeMosaicPuzzle.Pattern(x, y), ConeMosaicPuzzle.Pattern(x + 4, y), "period 4 along a row");
                Assert.AreEqual(ConeMosaicPuzzle.Pattern(x, y), ConeMosaicPuzzle.Pattern(x, y + 6), "period 6 down a column");
            }
        CollectionAssert.AreEqual(new[] { true, true, true }, seen);
    }

    [Test]
    public void DefaultGaps_LeaveSomethingToFill_ButNotMostOfTheWall()
    {
        var gaps = ConeMosaicPuzzle.DefaultGaps(12, 6);
        Assert.That(gaps.Count, Is.InRange(6, 18));
        Assert.IsFalse(new ConeMosaicPuzzle(12, 6, gaps).IsSolved);
    }

    [Test]
    public void Mosaic_OnlyGapsCycle_AndFillingThemRightSolves()
    {
        var puzzle = new ConeMosaicPuzzle(4, 2, new[] { 1, 6 });
        Assert.IsFalse(puzzle.Cycle(0), "a cone already in the wall does not move");
        Assert.IsNull(puzzle.At(1));
        Assert.AreEqual(2, puzzle.GapsLeft);

        foreach (var i in new[] { 1, 6 })
            while (puzzle.At(i) != puzzle.Expected(i)) puzzle.Cycle(i);

        Assert.IsTrue(puzzle.IsSolved);
    }

    [Test]
    public void Mosaic_CycleGoesEmptyRedBlackWhiteRed()
    {
        var puzzle = new ConeMosaicPuzzle(1, 1, new[] { 0 });
        puzzle.Cycle(0); Assert.AreEqual(ConeColor.Red, puzzle.At(0));
        puzzle.Cycle(0); Assert.AreEqual(ConeColor.Black, puzzle.At(0));
        puzzle.Cycle(0); Assert.AreEqual(ConeColor.White, puzzle.At(0));
        puzzle.Cycle(0); Assert.AreEqual(ConeColor.Red, puzzle.At(0));
    }

    [Test]
    public void Mosaic_AWrongConeKeepsItUnsolved()
    {
        var puzzle = new ConeMosaicPuzzle(1, 1, new[] { 0 });
        while (puzzle.At(0) == puzzle.Expected(0) || puzzle.At(0) == null) puzzle.Cycle(0);
        Assert.IsFalse(puzzle.IsSolved);
        Assert.AreEqual(1, puzzle.GapsLeft);
    }
}
