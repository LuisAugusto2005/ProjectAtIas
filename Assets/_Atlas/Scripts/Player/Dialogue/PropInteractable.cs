using UnityEngine;

namespace Atlas.Dialogue
{
    /// <summary>
    /// Um objeto do mundo com que se interage: o braseiro de onde se tira fogo, a comporta que se
    /// força, os tijolos que se contam. Um diálogo de um nó só, dito pela coisa em vez de por uma
    /// pessoa — é o que deixa um puzzle acontecer num lugar onde não faria sentido pôr um NPC.
    /// <para>
    /// Não gira e não tem pose de descanso: só precisa de um collider não-trigger no objeto ou num
    /// filho, que é o que <c>PlayerDialogueInteractor</c> varre.
    /// </para>
    /// </summary>
    public sealed class PropInteractable : InteractableTarget
    {
        [Tooltip("Texto da bolha de aviso. Vazio: usa \"Aperte E / X para usar\".")]
        public string promptOverride = "";

        public override string PromptText =>
            string.IsNullOrWhiteSpace(promptOverride) ? "Aperte E / X para usar" : promptOverride;

        private void Reset()
        {
            // Props são baixos e largos; o balão de um NPC fica alto demais para uma comporta.
            talkPointOffset = new Vector3(0f, 0.8f, 0f);
            speechPointOffset = new Vector3(0f, 1.3f, 0f);
        }
    }
}
