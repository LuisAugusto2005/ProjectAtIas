using System.Collections.Generic;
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
                    DistanceTo(transform.position, speakingNpc) > interactionRange + 0.5f ||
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
                float distance = DistanceTo(transform.position, npc);
                distance *= distance;
                if (distance > bestDistance || !HasLineOfSight(transform.position, npc, obstructionMask)) continue;
                nearest = npc;
                bestDistance = distance;
            }
            return nearest;
        }

        private static readonly List<Collider> colliders = new List<Collider>();

        /// <summary>
        /// How far the player at <paramref name="from"/> is from the target: to the nearest point of its own solid
        /// colliders, not its pivot. A fixture as wide as the harbour's stone lantern has its pivot metres inside the
        /// stone; measured from the pivot, nobody could ever stand close enough to use it.
        /// </summary>
        public static float DistanceTo(Vector3 from, InteractableTarget target)
        {
            float best = float.MaxValue;
            target.GetComponentsInChildren(false, colliders);
            foreach (var c in colliders)
            {
                if (!c.enabled || c.isTrigger) continue;
                best = Mathf.Min(best, (NearestPoint(c, from) - from).sqrMagnitude);
            }
            return best < float.MaxValue ? Mathf.Sqrt(best) : Vector3.Distance(from, target.transform.position);
        }

        /// <summary>
        /// The spot the camera frames for a conversation: the target's surface nearest the player, at the player's
        /// feet height. For a person that is next to their feet; for a fixture metres wide it is the face of it the
        /// player is talking to, not its centre deep inside the stone.
        /// </summary>
        public static Vector3 FocusPoint(Vector3 from, InteractableTarget target)
        {
            Vector3 chest = from + Vector3.up * 1.2f, best = target.transform.position;
            float bestDistance = float.MaxValue;
            target.GetComponentsInChildren(false, colliders);
            foreach (var c in colliders)
            {
                if (!c.enabled || c.isTrigger) continue;
                var point = NearestPoint(c, chest);
                float d = (point - chest).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = point; }
            }
            best.y = from.y;
            return best;
        }

        // Physics.ClosestPoint does not work on a concave MeshCollider; its bounds are a fair stand-in.
        private static Vector3 NearestPoint(Collider c, Vector3 from) =>
            c is MeshCollider mesh && !mesh.convex ? c.bounds.ClosestPoint(from) : c.ClosestPoint(from);

        /// <summary>
        /// Can the player at <paramref name="from"/> see the target: its talk point, or the nearest point of its
        /// colliders (lifted to chest height), unblocked by anything that is not the target itself.
        /// </summary>
        public static bool HasLineOfSight(Vector3 from, InteractableTarget target, LayerMask obstruction)
        {
            Vector3 origin = from + Vector3.up * 1.2f;
            if (Clear(origin, target.TalkPoint, target, obstruction)) return true;
            target.GetComponentsInChildren(false, colliders);
            foreach (var c in colliders)
            {
                if (!c.enabled || c.isTrigger) continue;
                var point = NearestPoint(c, origin);
                if (Clear(origin, point + (origin - point).normalized * 0.05f, target, obstruction)) return true;
            }
            return false;
        }

        private static bool Clear(Vector3 origin, Vector3 point, InteractableTarget target, LayerMask obstruction) =>
            !Physics.Linecast(origin, point, out var hit, obstruction, QueryTriggerInteraction.Ignore) ||
            hit.collider.GetComponentInParent<InteractableTarget>() == target;

        public bool TryBegin(InteractableTarget npc)
        {
            if (!isActiveAndEnabled || !ControlsReady || view == null || !view.isActiveAndEnabled || npc == null || !npc.CanTalk ||
                DistanceTo(transform.position, npc) > interactionRange ||
                !HasLineOfSight(transform.position, npc, obstructionMask) || !Session.Begin(npc.dialogue)) return false;

            speakingNpc = npc;
            npc.BeginConversation(transform);
            if (Session.EntryOpener != null) npc.ReportChoice(Session.EntryOpener); // opener effects, once
            lastActionFrame = Time.frameCount;
            player.SetDialogueActive(true);
            explorationCamera.BeginDialogueShot(npc.transform, FocusPoint(transform.position, npc));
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
