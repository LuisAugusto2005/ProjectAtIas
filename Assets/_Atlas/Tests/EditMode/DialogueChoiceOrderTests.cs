using System.Collections.Generic;
using System.Linq;
using Atlas.Dialogue;
using NUnit.Framework;
using UnityEditor;

/// <summary>
/// Every option list has the same shape, so the player learns where to look once: what moves the
/// story on at the top, what is only there to be asked in the middle, the way out at the bottom.
/// <para>
/// The sort happens while the asset is authored (<c>MesopotamiaContent.Talk.Node</c>); this reads the
/// built assets back, which is the only place a hand-made list or a renamed helper would show up.
/// </para>
/// </summary>
public sealed class DialogueChoiceOrderTests
{
    private static IEnumerable<string> DialoguePaths()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:DialogueAsset", new[] { "Assets/_Atlas" }))
            yield return AssetDatabase.GUIDToAssetPath(guid);
    }

    /// <summary>
    /// A goodbye: it ends the talk and does nothing else. An option that ends the talk but takes an
    /// item or sets a flag ("Eu levo.", which pockets the water jar) is progress, not a way out —
    /// which is why the exit cannot be read off <c>nextNode</c> alone.
    /// </summary>
    private static bool IsWayOut(DialogueChoice c) =>
        c.nextNode == -1 && string.IsNullOrEmpty(c.opensPuzzle) &&
        c.setsFlags.Length == 0 && c.grantsItems.Length == 0 &&
        c.removesItems.Length == 0 && c.reachesNodes.Length == 0;

    [Test]
    public void InformationNeverSitsAboveProgress()
    {
        var wrong = new List<string>();
        foreach (var path in DialoguePaths())
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
            if (asset?.nodes == null) continue;
            for (int i = 0; i < asset.nodes.Length; i++)
            {
                var choices = asset.nodes[i].choices;
                if (choices == null) continue;
                bool sawInfo = false;
                foreach (var c in choices)
                {
                    if (c == null || IsWayOut(c)) continue;
                    if (c.dimWhenRead) { sawInfo = true; continue; }
                    if (sawInfo) wrong.Add($"{asset.name} nó {i}: '{c.text}'");
                }
            }
        }
        Assert.IsEmpty(wrong,
            "Opções de progresso listadas abaixo de opções de informação. O topo da lista é por onde " +
            "a história anda; perguntas ficam no meio:\n" + string.Join("\n", wrong));
    }

    [Test]
    public void TheWayOutIsAlwaysLast()
    {
        var wrong = new List<string>();
        foreach (var path in DialoguePaths())
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
            if (asset?.nodes == null) continue;
            for (int i = 0; i < asset.nodes.Length; i++)
            {
                var choices = asset.nodes[i].choices;
                if (choices == null || choices.Length == 0) continue;
                int last = choices.Length - 1;
                for (int c = 0; c < last; c++)
                    if (choices[c] != null && IsWayOut(choices[c]))
                        wrong.Add($"{asset.name} nó {i}: '{choices[c].text}' na posição {c + 1} de {choices.Length}");
            }
        }
        Assert.IsEmpty(wrong,
            "Saída no meio da lista. Sair é sempre a última opção, em todo diálogo:\n" +
            string.Join("\n", wrong));
    }
}
