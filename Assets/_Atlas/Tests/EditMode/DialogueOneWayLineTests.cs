using Atlas.Dialogue;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// A talk with nothing to decide is not a talk: the player reads a line, no option moves anything, and
/// the only way forward is Esc. <c>NpcAside</c> asks <see cref="DialogueSession.TryReadOneWayLine"/>
/// which nodes are like that and speaks them as a bubble instead of opening a box — so getting this
/// answer wrong either mutes someone who had something to say, or leaves the dead end in place.
/// </summary>
public sealed class DialogueOneWayLineTests
{
    private DialogueAsset asset;

    [SetUp]
    public void SetUp() => asset = ScriptableObject.CreateInstance<DialogueAsset>();

    [TearDown]
    public void TearDown()
    {
        DialogueSession.WasSeen = (_, __, ___) => false;
        DialogueSession.Remember = (_, __, ___) => { };
        DialogueSession.Available = _ => true; // é estático: um teste não pode vazar para o próximo
        Object.DestroyImmediate(asset);
    }

    [Test]
    public void ANodeThatOnlySaysGoodbye_IsSpokenNotOpened()
    {
        asset.nodes = new[]
        {
            new DialogueNode { text = "Põe a argila na mesa.", choices = new[]
            {
                new DialogueChoice { text = "Até logo.", nextNode = -1 }
            } }
        };

        Assert.IsTrue(DialogueSession.TryReadOneWayLine(asset, out var line));
        Assert.AreEqual("Põe a argila na mesa.", line.Text);
    }

    [Test]
    public void AnOptionThatDoesSomething_KeepsTheBox()
    {
        // "Eu levo." ends the talk too, and it is the only option here — but it takes the jar, so it is
        // progress, not a goodbye. Reading the exit off nextNode alone would mute this person.
        asset.nodes = new[]
        {
            new DialogueNode { text = "Alguém tem de levar o jarro.", choices = new[]
            {
                new DialogueChoice { text = "Eu levo.", nextNode = -1,
                    grantsItems = new[] { "item.water_jar" } }
            } }
        };

        Assert.IsFalse(DialogueSession.TryReadOneWayLine(asset, out _));
    }

    [Test]
    public void ReadingItRemembersNothing()
    {
        // Remembering here would mark the node heard before the player heard it, and the first telling
        // would come out as againText.
        asset.nodes = new[]
        {
            new DialogueNode { text = "Primeira vez.", againText = "De novo.", choices = new[]
            {
                new DialogueChoice { text = "Até logo.", nextNode = -1 }
            } }
        };
        int remembered = 0;
        DialogueSession.Remember = (_, __, ___) => remembered++;

        Assert.IsTrue(DialogueSession.TryReadOneWayLine(asset, out var line));
        Assert.AreEqual("Primeira vez.", line.Text);
        Assert.AreEqual(0, remembered, "ler não é ouvir: nada pode ser gravado aqui");
    }
}
