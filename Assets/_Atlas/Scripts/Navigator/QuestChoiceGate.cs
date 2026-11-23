using Atlas.Core;
using Atlas.Dialogue;
using UnityEngine;

/// <summary>
/// Esconde as opções de diálogo cujo <c>requiresItems</c> o jogador não cumpre.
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

    private static bool IsAvailable(DialogueChoice choice)
    {
        if (choice?.requiresItems == null || choice.requiresItems.Length == 0) return true;
        var session = LevelSession.Current;
        if (session?.State == null) return true; // fora de um nível, não esconde nada
        foreach (var id in choice.requiresItems)
            if (!session.State.Has(id)) return false;
        return true;
    }
}
