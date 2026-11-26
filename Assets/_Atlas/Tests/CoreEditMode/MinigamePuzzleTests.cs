using System;
using Atlas.Core;
using NUnit.Framework;

/// <summary>The two minigames' rules: the barley receipt (line A) and the cone mosaic (final puzzle).</summary>
public class MinigamePuzzleTests
{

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

}
