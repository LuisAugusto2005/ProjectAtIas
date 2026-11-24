using Atlas.Core;
using NUnit.Framework;

/// <summary>Navin's fixed line on a node: a blank line starts the next bubble.</summary>
public class NavigatorBubblesTests
{
    private static string[] Bubbles(string line) => new QuestNodeDefinition { navigatorLine = line }.NavigatorBubbles();

    [Test]
    public void EmptyLine_SaysNothing()
    {
        CollectionAssert.IsEmpty(Bubbles(null));
        CollectionAssert.IsEmpty(Bubbles("  \n \n"));
    }

    [Test]
    public void OneParagraph_IsOneBubble_EvenAcrossLineBreaks()
    {
        CollectionAssert.AreEqual(new[] { "Estamos em Uruk.\nA cidade parou." }, Bubbles(" Estamos em Uruk.\nA cidade parou. "));
    }

    [Test]
    public void BlankLines_SplitBubbles_AndExtraBlanksAreDropped()
    {
        CollectionAssert.AreEqual(new[] { "Um.", "Dois.", "Três." }, Bubbles("Um.\n\nDois.\r\n  \r\nTrês.\n\n\n"));
    }
}
