using System;
using UnityEngine;

namespace Atlas.Dialogue
{
    /// <summary>
    /// Qualquer coisa com que o jogador fale ao apertar E: uma pessoa ou um objeto do mundo.
    /// <para>
    /// O jogo tinha um verbo só, e ele mirava exclusivamente <see cref="NpcDialogue"/> — por isso
    /// um braseiro, uma comporta ou um monte de tijolos não podiam fazer parte de nenhum puzzle.
    /// Esta base é o mínimo para que possam: o alvo carrega um diálogo e repassa o que o jogador
    /// escolheu, em strings opacas. Ele continua sem saber o que é uma quest — quem interpreta é
    /// <c>QuestNpcTrigger</c>, em Atlas.Navigator, que enxerga Atlas.Core.
    /// </para>
    /// </summary>
    public abstract class InteractableTarget : MonoBehaviour
    {
        public DialogueAsset dialogue;
        public Vector3 talkPointOffset = new Vector3(0f, 1.2f, 0f);
        public Vector3 speechPointOffset = new Vector3(0f, 1.85f, 0f);

        public Vector3 TalkPoint => transform.TransformPoint(talkPointOffset);
        public Vector3 SpeechPoint => transform.TransformPoint(speechPointOffset);

        /// <summary>Raised when the player starts or stops interacting. Quest code listens.</summary>
        public event Action ConversationStarted;
        public event Action ConversationEnded;

        /// <summary>
        /// Raised with the option the player just picked. A relay: this class forwards a dialogue
        /// type and never reads quest state.
        /// </summary>
        public event Action<DialogueChoice> ChoiceMade;

        /// <summary>O que a bolha de aviso diz quando o jogador chega perto.</summary>
        public virtual string PromptText => "Aperte E / X para conversar";

        /// <summary>
        /// Silences the E prompt without silencing the person. Set by <c>NpcAside</c> while this one's
        /// dialogue has nothing to decide: he says his line as a bubble when the player comes near, and a
        /// box with a single "Até logo." in it would be a dead end anyway.
        /// </summary>
        public bool Muted { get; set; }

        /// <summary>True while the player is in this conversation. Nothing may change the rules mid-talk.</summary>
        public bool IsInConversation => IsTalking;

        public virtual bool CanTalk =>
            !Muted && isActiveAndEnabled && dialogue != null && dialogue.IsValid(out _);

        protected bool IsTalking { get; private set; }

        /// <summary>Called by the interactor right after a choice is taken.</summary>
        public void ReportChoice(DialogueChoice choice)
        {
            if (choice != null) ChoiceMade?.Invoke(choice);
        }

        public virtual void BeginConversation(Transform partner)
        {
            if (IsTalking) return;
            IsTalking = true;
            ConversationStarted?.Invoke();
        }

        public virtual void EndConversation()
        {
            if (!IsTalking) return;
            IsTalking = false;
            ConversationEnded?.Invoke();
        }
    }
}
