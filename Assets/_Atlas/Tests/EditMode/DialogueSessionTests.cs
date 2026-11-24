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

    [TearDown]
    public void TearDown()
    {
        DialogueSession.WasSeen = (_, __, ___) => false;
        DialogueSession.Remember = (_, __, ___) => { };
        DialogueSession.Available = _ => true; // é estático: um teste não pode vazar para o próximo
        Object.DestroyImmediate(asset);
    }

    [Test]
    public void AHiddenChoiceIsNotVisible()
    {
        DialogueSession.Available = c => c.text != "Ask";
        var session = new DialogueSession();
        session.Begin(asset);

        var visible = session.VisibleChoices();

        Assert.AreEqual(1, visible.Length);
        Assert.AreEqual("Leave", visible[0].text);
    }

    [Test]
    public void ChooseIndexesTheVisibleChoices_NotTheRawOnes()
    {
        // Sem o filtro, o índice 0 seria "Ask". Escondendo-a, o índice 0 tem de ser "Leave",
        // ou o jogador seleciona uma opção que a tela não mostrou.
        DialogueSession.Available = c => c.text != "Ask";
        var session = new DialogueSession();
        session.Begin(asset);

        Assert.IsTrue(session.Choose(0));

        Assert.AreEqual("Leave", session.LastChoice.text);
        Assert.IsFalse(session.IsOpen, "\"Leave\" termina a conversa.");
    }

    [Test]
    public void AnIndexBeyondTheVisibleChoicesIsRejected()
    {
        DialogueSession.Available = c => c.text != "Ask";
        var session = new DialogueSession();
        session.Begin(asset);

        Assert.IsFalse(session.Choose(1), "Só uma opção está visível.");
        Assert.IsNull(session.LastChoice);
    }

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

    // ---- openers, again-text, read options --------------------------------

    [Test]
    public void FirstAvailableOpenerPicksTheEntryNode_AndExposesItsEffects()
    {
        asset.openers = new[]
        {
            new DialogueChoice { nextNode = 1, requiresFlags = new[] { "never" }, setsFlags = new[] { "x" } },
            new DialogueChoice { nextNode = 1, setsFlags = new[] { "obrigado" } },
        };
        DialogueSession.Available = c => c.requiresFlags.Length == 0;
        var session = new DialogueSession();

        session.Begin(asset);

        Assert.AreEqual(1, session.NodeIndex, "The hidden opener is skipped; the next one wins.");
        CollectionAssert.AreEqual(new[] { "obrigado" }, session.EntryOpener.setsFlags);
    }

    [Test]
    public void NoOpenerAvailable_StartsAtNodeZero()
    {
        asset.openers = new[] { new DialogueChoice { nextNode = 1 } };
        DialogueSession.Available = _ => false;
        var session = new DialogueSession();

        session.Begin(asset);

        Assert.AreEqual(0, session.NodeIndex);
        Assert.IsNull(session.EntryOpener);
    }

    [Test]
    public void OpenerWithoutText_IsValid_ButOneWithABadTargetIsNot()
    {
        asset.openers = new[] { new DialogueChoice { nextNode = 1 } };
        Assert.IsTrue(asset.IsValid(out _));

        asset.openers = new[] { new DialogueChoice { nextNode = 7 } };
        Assert.IsFalse(asset.IsValid(out _));
    }

    [Test]
    public void ReEnteringANode_SaysItsAgainText_AndReadChoicesAreDimmed()
    {
        var seen = new System.Collections.Generic.HashSet<string>();
        DialogueSession.WasSeen = (a, n, c) => seen.Contains($"{n}.{c}");
        DialogueSession.Remember = (a, n, c) => seen.Add($"{n}.{c}");
        asset.nodes[0].againText = "De novo?";
        asset.nodes[0].choices[0].dimWhenRead = true;
        var session = new DialogueSession();

        session.Begin(asset);
        Assert.AreEqual("Hello", session.CurrentText);
        Assert.IsFalse(session.IsRead(asset.nodes[0].choices[0]));
        session.Choose(0); // "Ask" -> node 1
        session.Choose(0); // "Back" -> node 0 again

        Assert.AreEqual("De novo?", session.CurrentText);
        Assert.IsTrue(session.IsRead(asset.nodes[0].choices[0]));
        Assert.IsFalse(session.IsRead(asset.nodes[0].choices[1]), "Only options marked dimWhenRead dim.");
    }

    [Test]
    public void AnInfoOption_ReadFromOneNode_IsDimmedWhereverItRepeats()
    {
        var seen = new System.Collections.Generic.HashSet<string>();
        DialogueSession.WasSeen = (a, n, c) => seen.Contains($"{n}.{c}");
        DialogueSession.Remember = (a, n, c) => seen.Add($"{n}.{c}");
        // Two greeting nodes (0 and 2) share the same info option leading to node 1.
        var info = new DialogueChoice { text = "De muito longe?", nextNode = 1, dimWhenRead = true };
        asset.nodes = new[]
        {
            new DialogueNode { text = "Oi", choices = new[] { info, new DialogueChoice { text = "Tchau" } } },
            new DialogueNode { text = "Resposta", choices = new[] { new DialogueChoice { text = "Sair" } } },
            new DialogueNode { text = "De novo", choices = new[] { info, new DialogueChoice { text = "Tchau" } } },
        };
        asset.openers = new[] { new DialogueChoice { nextNode = 2, requiresFlags = new[] { "done" } } };
        var session = new DialogueSession();
        session.Begin(asset);
        session.Choose(0); // read the info from node 0
        session.Choose(0); // leave
        DialogueSession.Available = c => true;

        session.Begin(asset); // starts at node 0 again here; a different entry node would behave the same
        Assert.IsTrue(session.IsRead(info));
        asset.openers[0].requiresFlags = new string[0]; // now the opener applies: entry node 2
        session.Close();
        session.Begin(asset);
        Assert.AreEqual(2, session.NodeIndex);
        Assert.IsTrue(session.IsRead(info), "Read in node 0, dimmed in node 2.");
    }
}
