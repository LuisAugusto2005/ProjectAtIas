using System.Collections.Generic;
using Atlas.Dialogue;
using NUnit.Framework;
using UnityEditor;

/// <summary>
/// Every dialogue node that offers choices keeps at least one with no condition. Otherwise a player who
/// lacks the item, flag or node sees no option at all and is stranded in the conversation.
/// </summary>
public sealed class DialogueAssetExitTests
{
    private static IEnumerable<string> DialoguePaths()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:DialogueAsset", new[] { "Assets/_Atlas" }))
            yield return AssetDatabase.GUIDToAssetPath(guid);
    }

    [Test]
    public void EveryNodeWithChoices_HasAnUnconditionalExit()
    {
        var stranded = new List<string>();
        foreach (var path in DialoguePaths())
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
            if (asset?.nodes == null) continue;
            for (int i = 0; i < asset.nodes.Length; i++)
            {
                var choices = asset.nodes[i]?.choices;
                if (choices == null || choices.Length == 0) continue;
                bool free = false;
                foreach (var choice in choices)
                    if (choice != null && choice.IsUnconditional) { free = true; break; }
                if (!free) stranded.Add($"{path} node {i}");
            }
        }
        Assert.IsEmpty(stranded, "Nodes with only conditional choices:\n" + string.Join("\n", stranded));
    }

    [Test]
    public void UnconditionalMeansNoItemsFlagsOrNodes()
    {
        Assert.IsTrue(new DialogueChoice().IsUnconditional);
        Assert.IsFalse(new DialogueChoice { requiresItems = new[] { "item.clay" } }.IsUnconditional);
        Assert.IsFalse(new DialogueChoice { requiresFlags = new[] { "!recibo_feito" } }.IsUnconditional);
        Assert.IsFalse(new DialogueChoice { requiresNodes = new[] { "line_a.clay" } }.IsUnconditional);
    }
}
