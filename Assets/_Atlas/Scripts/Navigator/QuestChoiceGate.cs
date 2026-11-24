using Atlas.Core;
using Atlas.Dialogue;
using UnityEngine;

/// <summary>
/// Esconde as opções de diálogo cujo <c>requiresItems</c> ou <c>requiresFlags</c> o jogador não
/// cumpre.
/// <para>
/// Existe porque o diálogo é de propósito ignorante de quest: <c>Atlas.Exploration</c> não
/// referencia <c>Atlas.Core</c>, então a escolha carrega o id como string e alguém de fora decide
/// se ela aparece. Sem isto, "Reacender o fogo de Anu" ficaria disponível de mãos vazias, e a
/// decisão de cada linha ficaria disponível antes do puzzle que ela decide.
/// </para>
/// </summary>
[DefaultExecutionOrder(-150)]
public sealed class QuestChoiceGate : MonoBehaviour
{
    private void OnEnable() => DialogueSession.Available = IsAvailable;

    private void OnDisable() => DialogueSession.Available = _ => true;

    private static bool IsAvailable(DialogueChoice choice)
    {
        if (choice == null) return true;
        bool wantsItems = choice.requiresItems != null && choice.requiresItems.Length > 0;
        bool wantsFlags = choice.requiresFlags != null && choice.requiresFlags.Length > 0;
        if (!wantsItems && !wantsFlags) return true;

        var session = LevelSession.Current;
        if (session?.State == null) return true; // fora de um nível, não esconde nada

        if (wantsItems)
            foreach (var id in choice.requiresItems)
                if (!session.State.Has(id)) return false;

        if (wantsFlags)
            foreach (var token in choice.requiresFlags)
            {
                // Um token malformado não deve esconder a opção: errar de digitação no inspector
                // não pode deixar o jogador sem saída.
                if (!FlagToken.TryParse(token, out string name, out bool wanted)) continue;
                if (!session.State.flags.TryGetValue(name, out bool actual)) return false;
                if (actual != wanted) return false;
            }

        return true;
    }
}
