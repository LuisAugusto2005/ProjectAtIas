using Atlas.Core;
using Atlas.Dialogue;
using UnityEngine;

/// <summary>
/// Esconde as opções de diálogo cujos <c>requiresItems</c>, <c>requiresFlags</c> ou <c>requiresNodes</c> o
/// jogador não cumpre (regras em <see cref="ChoiceRequirements"/>).
/// <para>
/// Existe porque o diálogo é de propósito ignorante de quest: <c>Atlas.Exploration</c> não
/// referencia <c>Atlas.Core</c>, então a escolha carrega o id como string e alguém de fora decide
/// se ela aparece. Sem isto, "Reacender o fogo de Anu" ficaria disponível de mãos vazias.
/// </para>
/// </summary>
[DefaultExecutionOrder(-150)]
public sealed class QuestChoiceGate : MonoBehaviour
{
    private void OnEnable()
    {
        DialogueSession.Available = IsAvailable;
        DialogueSession.WasSeen = (asset, node, choice) => State != null && State.flags.ContainsKey(MemoryFlag(asset, node, choice));
        DialogueSession.Remember = (asset, node, choice) => State?.SetFlag(MemoryFlag(asset, node, choice), true);
    }

    private void OnDisable()
    {
        DialogueSession.Available = _ => true;
        DialogueSession.WasSeen = (_, __, ___) => false;
        DialogueSession.Remember = (_, __, ___) => { };
    }

    private static QuestState State => LevelSession.Current?.State;

    /// <summary>Game memory of what was said: <c>dlg.&lt;asset&gt;.&lt;node&gt;[.&lt;choice&gt;]</c>. Never a decision; Navin does not list it.</summary>
    public static string MemoryFlag(DialogueAsset asset, int node, int choice) =>
        choice < 0 ? $"dlg.{asset.name}.{node}" : $"dlg.{asset.name}.{node}.{choice}";

    private static bool IsAvailable(DialogueChoice choice) =>
        choice == null || ChoiceRequirements.Met(LevelSession.Current?.State,
            choice.requiresItems, choice.requiresFlags, choice.requiresNodes);
}
