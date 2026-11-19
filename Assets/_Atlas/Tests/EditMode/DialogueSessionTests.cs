using Atlas.Dialogue;
using NUnit.Framework;
using UnityEngine;

public sealed class DialogueSessionTests
{
    private DialogueAsset asset;

    [SetUp]
    public void SetUp()
    {
        asset = ScriptableObject.CreateInstance<DialogueAsset>();
        asset.nodes = new[]
        {
            new DialogueNode { text = "Hello", choices = new[]
            {
                new DialogueChoice { text = "Ask", nextNode = 1 },
                new DialogueChoice { text = "Leave", nextNode = -1 }
            } },
            new DialogueNode { text = "Answer", choices = new[]
            {
                new DialogueChoice { text = "Back", nextNode = 0 }
            } }
        };
    }

    [TearDown] public void TearDown() => Object.DestroyImmediate(asset);

    [Test]
    public void ChoicesFollowBranchesAndCanReturnToGreeting()
    {
        var session = new DialogueSession();
        Assert.IsTrue(session.Begin(asset));
        Assert.IsTrue(session.Choose(0));
        Assert.AreEqual("Answer", session.CurrentNode.text);
        Assert.IsTrue(session.Choose(0));
        Assert.AreEqual("Hello", session.CurrentNode.text);
    }

    [Test]
    public void GoodbyeEndsAndReopeningStartsAtGreeting()
    {
        var session = new DialogueSession();
        session.Begin(asset);
        session.Choose(1);
        Assert.IsFalse(session.IsOpen);
        Assert.IsTrue(session.Begin(asset));
        Assert.AreEqual(0, session.NodeIndex);
    }

    [Test]
    public void InvalidChoiceDoesNotChangeProgress()
    {
        var session = new DialogueSession();
        session.Begin(asset);
        Assert.IsFalse(session.Choose(-1));
        Assert.IsFalse(session.Choose(20));
        Assert.AreEqual(0, session.NodeIndex);
        Assert.IsFalse(session.Begin(asset));
    }

    [TestCase(-2)]
    [TestCase(2)]
    public void InvalidDestinationPreventsOpening(int destination)
    {
        asset.nodes[0].choices[0].nextNode = destination;
        Assert.IsFalse(new DialogueSession().Begin(asset));
    }

    [Test]
    public void SessionsDoNotShareProgress()
    {
        var first = new DialogueSession();
        var second = new DialogueSession();
        first.Begin(asset);
        second.Begin(asset);
        first.Choose(0);
        Assert.AreEqual(0, second.NodeIndex);
        Assert.AreEqual(1, first.NodeIndex);
    }

    [Test]
    public void MissingAndEmptyDialoguesAreRejected()
    {
        var session = new DialogueSession();
        Assert.IsFalse(session.Begin(null));
        asset.nodes = new DialogueNode[0];
        Assert.IsFalse(session.Begin(asset));
    }

    [Test]
    public void LastChoiceIsTheOptionOfTheNodeWeWereOn()
    {
        var session = new DialogueSession();
        session.Begin(asset);
        session.Choose(0);

        Assert.AreEqual("Ask", session.LastChoice.text, "Not the destination node's option.");
    }

    [Test]
    public void LastChoiceSurvivesAChoiceThatEndsTheConversation()
    {
        var session = new DialogueSession();
        session.Begin(asset);
        session.Choose(1); // nextNode == -1, so the session closes

        Assert.IsFalse(session.IsOpen);
        Assert.IsNotNull(session.LastChoice, "The interactor reports the choice after the session closed.");
        Assert.AreEqual("Leave", session.LastChoice.text);
    }

    [Test]
    public void BeginClearsThePreviousConversationsChoice()
    {
        var session = new DialogueSession();
        session.Begin(asset);
        session.Choose(1);
        session.Begin(asset);

        Assert.IsNull(session.LastChoice);
    }

    [Test]
    public void AnInvalidChoiceDoesNotRecordAnything()
    {
        var session = new DialogueSession();
        session.Begin(asset);
        session.Choose(20);

        Assert.IsNull(session.LastChoice);
    }

    [Test]
    public void TerminalNodeWithoutChoicesCanBeClosed()
    {
        asset.nodes = new[] { new DialogueNode { text = "Goodbye" } };
        var session = new DialogueSession();
        Assert.IsTrue(session.Begin(asset));
        Assert.IsFalse(session.Choose(0));
        session.Close();
        Assert.IsFalse(session.IsOpen);
    }
}
