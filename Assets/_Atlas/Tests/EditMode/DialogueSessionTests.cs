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

}
