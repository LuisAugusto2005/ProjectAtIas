using UnityEngine;
using UnityEngine.InputSystem;

namespace Atlas.Dialogue
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerDialogueInteractor : MonoBehaviour
    {
        public ThirdPersonCameraController explorationCamera;
        public DialogueView view;
        [Min(0.5f)] public float interactionRange = 2.8f;
        public LayerMask interactionMask = ~0;
        public LayerMask obstructionMask = ~0;

        public DialogueSession Session { get; } = new DialogueSession();
        public InteractableTarget CurrentTarget { get; private set; }
        public InteractableTarget SpeakingNpc => speakingNpc;
        private readonly Collider[] nearby = new Collider[32];
        private PlayerController player;
        private InteractableTarget speakingNpc;
        private int lastActionFrame = -1;

        private void Awake() => player = GetComponent<PlayerController>();

        // A scripted player (boss fight, minigame) is busy: no prompt, no new conversation.
        private bool ControlsReady => player != null && player.isActiveAndEnabled && !player.ScriptedControl &&
            explorationCamera != null && explorationCamera.isActiveAndEnabled && explorationCamera.target != null;

        private static bool InteractionPressed => Keyboard.current?.eKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonWest.wasPressedThisFrame == true;

        private void Update()
        {
            if (view == null || !view.isActiveAndEnabled)
            {
                EndDialogue();
                return;
            }
            if (Session.IsOpen)
            {
                if (!ControlsReady || speakingNpc == null || !speakingNpc.CanTalk ||
                    Vector3.Distance(transform.position, speakingNpc.transform.position) > interactionRange + 0.5f ||
                    Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                    Gamepad.current?.buttonEast.wasPressedThisFrame == true)
                    EndDialogue();
                else if (lastActionFrame != Time.frameCount && InteractionPressed && view.IsRevealing)
                {
                    lastActionFrame = Time.frameCount;
                    view.CompleteCurrentLine();
                }
                return;
            }

            CurrentTarget = ControlsReady ? FindTarget() : null;
            view.ShowPrompt(CurrentTarget, explorationCamera);
            if (lastActionFrame != Time.frameCount && CurrentTarget != null &&
                InteractionPressed)
                TryBegin(CurrentTarget);
        }

        public InteractableTarget FindTarget()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, interactionRange, nearby,
                interactionMask, QueryTriggerInteraction.Ignore);
            InteractableTarget nearest = null;
            float bestDistance = interactionRange * interactionRange;
            for (int i = 0; i < count; i++)
            {
                var npc = nearby[i].GetComponentInParent<InteractableTarget>();
                if (npc == null || !npc.CanTalk) continue;
                float distance = (npc.transform.position - transform.position).sqrMagnitude;
                if (distance > bestDistance || !HasLineOfSight(npc)) continue;
                nearest = npc;
                bestDistance = distance;
            }
            return nearest;
        }

        private bool HasLineOfSight(InteractableTarget npc)
        {
            Vector3 origin = transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(origin, npc.TalkPoint, out var hit, obstructionMask,
                QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<InteractableTarget>() == npc;
        }

        public bool TryBegin(InteractableTarget npc)
        {
            if (!isActiveAndEnabled || !ControlsReady || view == null || !view.isActiveAndEnabled || npc == null || !npc.CanTalk ||
                Vector3.Distance(transform.position, npc.transform.position) > interactionRange ||
                !HasLineOfSight(npc) || !Session.Begin(npc.dialogue)) return false;

            speakingNpc = npc;
            npc.BeginConversation(transform);
            if (Session.EntryOpener != null) npc.ReportChoice(Session.EntryOpener); // opener effects, once
            lastActionFrame = Time.frameCount;
            player.SetDialogueActive(true);
            explorationCamera.BeginDialogueShot(npc.transform);
            view.ShowPrompt(null);
            view.Show(Session, this);
            return true;
        }

        public void Choose(int index)
        {
            if (view == null || !view.CanChoose || lastActionFrame == Time.frameCount || !Session.Choose(index)) return;
            lastActionFrame = Time.frameCount;
            // Before EndDialogue: a node reached by this choice must land ahead of ConversationEnded,
            // so an onConversationEnd trigger already sees the decision.
            if (speakingNpc != null) speakingNpc.ReportChoice(Session.LastChoice);
            if (Session.IsOpen) view.Show(Session, this);
            else EndDialogue();
        }

        public void EndDialogue()
        {
            if (speakingNpc == null && !Session.IsOpen && (player == null || !player.IsDialogueActive)) return;
            Session.Close();
            if (speakingNpc != null) speakingNpc.EndConversation();
            speakingNpc = null;
            lastActionFrame = Time.frameCount;
            if (view != null) view.Hide();
            if (player != null) player.SetDialogueActive(false);
            if (explorationCamera != null) explorationCamera.SetDialogueActive(false);
        }

        private void OnDisable()
        {
            EndDialogue();
            CurrentTarget = null;
            if (view != null) view.ShowPrompt(null);
        }
    }
}
