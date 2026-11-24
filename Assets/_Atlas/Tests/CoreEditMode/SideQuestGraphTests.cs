using System.Linq;
using Atlas.Core;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// The side quests are where the three duel consumables come from, since checkpoint 17 moved them
/// out of <c>line_*.complete</c>. That move is the whole point — leaving them on the lines handed
/// the player a fully equipped duel without ever stepping off the main path — so what these tests
/// pin down is that exploring is both possible and rewarded, and that the lines give the memory
/// and nothing else.
/// <para>
/// Unlike <c>PuzzleQuestGraphTests</c>, which builds a small graph by hand, this suite reads the
/// <b>real</b> <c>Mesopotamia.asset</c>: the mistakes it is meant to catch are authoring mistakes
/// in that file, not logic errors in <see cref="QuestState"/>.
/// </para>
/// </summary>
public class SideQuestGraphTests
{
    private const string LevelPath = "Assets/_Atlas/Levels/Mesopotamia.asset";

    private LevelDefinition level;
    private QuestState state;

    [SetUp]
    public void SetUp()
    {
#if UNITY_EDITOR
        level = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
#endif
        if (level == null) Assert.Ignore($"'{LevelPath}' não carregou.");
        state = new QuestState { Level = level };
    }

    private bool Reach(string id)
    {
        var node = level.FindNode(id);
        Assert.IsNotNull(node, $"o nó '{id}' não existe no grafo.");
        return state.Reach(node);
    }

    /// <summary>Walks the main path to the market, which is what every side quest hangs off.</summary>
    private void ReachTheHub()
    {
        Assert.IsTrue(Reach("start"), "não alcançou 'start'.");
        Assert.IsTrue(Reach("city_gate"), "não alcançou 'city_gate'.");
        Assert.IsTrue(Reach("hub"), "não alcançou 'hub'.");
    }

    [Test]
    public void EverySideQuest_IsReachableFromTheHub_AndGivesItsConsumable()
    {
        ReachTheHub();

        var expected = new[]
        {
            ("side.brickworks", "item.brick"),
            ("side.residents", "item.dates"),
            ("side.merchant", "item.cylinder_seal")
        };

        foreach (var (node, item) in expected)
        {
            Assert.IsTrue(Reach(node),
                $"'{node}' não é alcançável a partir do mercado, então esse consumível não " +
                "existe para o jogador.");
            Assert.IsTrue(state.Has(item), $"'{node}' foi alcançado mas não concedeu '{item}'.");
        }
    }

    [Test]
    public void TheApprentice_GivesNoItem_OnPurpose()
    {
        ReachTheHub();
        int before = state.items.Count;

        Assert.IsTrue(Reach("side.apprentice"), "'side.apprentice' não é alcançável.");
        Assert.AreEqual(before, state.items.Count,
            "O Aprendiz não dá item de propósito: o que ele dá é entender por que se conta de " +
            "sessenta em sessenta, e isso o jogador leva na cabeça para o puzzle da linha A.");
    }

    [Test]
    public void TheConsumables_AreConsumables_NotMissionItems()
    {
        // Um item de missão ocupa a mão (um por vez) e é devolvido no fim da linha. Se um destes
        // fosse de missão, pegar tâmaras tiraria o jarro da mão do jogador.
        foreach (var id in new[] { "item.brick", "item.dates", "item.cylinder_seal" })
        {
            var item = level.keyItems.FirstOrDefault(k => k.id == id);
            Assert.IsNotNull(item, $"'{id}' não está declarado em keyItems.");
            Assert.AreEqual(ItemKind.Consumable, item.kind,
                $"'{id}' tem de ser Consumable: é gasto no duelo e não ocupa a mão.");
        }
    }

    [Test]
    public void TheLines_GiveTheMemoryAndNothingElse()
    {
        // Regra imposta no checkpoint 17, e fácil de desfazer sem perceber ao editar a tabela de
        // concessões: a linha dá a lembrança, a exploração dá o consumível.
        var pairs = new[]
        {
            ("line_a.complete", "fragment_a"),
            ("line_b.complete", "fragment_b"),
            ("line_c.complete", "fragment_c")
        };

        foreach (var (node, memory) in pairs)
        {
            var definition = level.FindNode(node);
            Assert.IsNotNull(definition, $"o nó '{node}' não existe.");
            Assert.That(definition.grantsItems, Is.EquivalentTo(new[] { memory }),
                $"'{node}' devia conceder só '{memory}'. Os consumíveis moraram aqui até o " +
                "checkpoint 17 e foram para as side quests, para quem explora entrar no duelo " +
                "mais forte; devolvê-los desliga essa recompensa.");
        }
    }

    [Test]
    public void NoSideQuest_IsRequiredByTheDuel()
    {
        // O duelo não tem porta: fazer as linhas é recompensado, não exigido (regra do CLAUDE.md).
        var duel = level.nodes.FirstOrDefault(n => n.id == "battle");
        if (duel == null) Assert.Ignore("não há nó 'battle' neste grafo.");

        var required = duel.requiredNodes ?? new string[0];
        var sideRequired = required.Where(id => id.StartsWith("side.")).ToArray();
        Assert.IsEmpty(sideRequired,
            "O duelo passou a exigir uma side quest. Ele não tem porta: " +
            string.Join(", ", sideRequired));
    }
}
