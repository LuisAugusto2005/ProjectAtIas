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

    private static void ChooseInOrder(SequencePuzzle puzzle, int from)
    {
        var order = puzzle.DisplayOrder;
        for (int step = from; step < puzzle.Steps.Length; step++)
            puzzle.Choose(Array.IndexOf(order, step));
    }

    [Test]
    public void Sequence_ChoosingInOrderSolves_AndTheDisplayIsShuffled()
    {
        var puzzle = new SequencePuzzle(new[] { "a", "b", "c", "d" }, 7);
        Assert.AreNotEqual(new[] { 0, 1, 2, 3 }, puzzle.DisplayOrder);

        ChooseInOrder(puzzle, 0);
        Assert.IsTrue(puzzle.Solved);
        Assert.AreEqual(0, puzzle.Mistakes);
        Assert.AreEqual(SequenceResult.Ignored, puzzle.Choose(0), "a solved sequence takes no more picks");
    }

    [Test]
    public void Sequence_AWrongPickResetsProgress_ButCanStillBeSolved()
    {
        var puzzle = new SequencePuzzle(new[] { "a", "b", "c" }, 3);
        var order = puzzle.DisplayOrder;
        Assert.AreEqual(SequenceResult.Correct, puzzle.Choose(Array.IndexOf(order, 0)));
        Assert.AreEqual(SequenceResult.Wrong, puzzle.Choose(Array.IndexOf(order, 2)));
        Assert.AreEqual(0, puzzle.Progress);
        Assert.AreEqual(1, puzzle.Mistakes);

        ChooseInOrder(puzzle, 0);
        Assert.IsTrue(puzzle.Solved);
    }

}
