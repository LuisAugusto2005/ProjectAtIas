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
    private void OnEnable() => DialogueSession.Available = IsAvailable;

    private void OnDisable() => DialogueSession.Available = _ => true;

    private static bool IsAvailable(DialogueChoice choice) =>
        choice == null || ChoiceRequirements.Met(LevelSession.Current?.State,
            choice.requiresItems, choice.requiresFlags, choice.requiresNodes);
}
