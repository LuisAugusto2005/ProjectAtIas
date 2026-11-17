using System;
using UnityEngine;

namespace Atlas.Dialogue
{
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class NpcDialogue : MonoBehaviour
    {
        /// <summary>Raised when the player starts talking to this NPC. Quest code listens; this class stays quest-agnostic.</summary>
        public event Action ConversationStarted;
        public event Action ConversationEnded;

        public DialogueAsset dialogue;
        public Vector3 talkPointOffset = new Vector3(0f, 1.2f, 0f);
        public Vector3 TalkPoint => transform.TransformPoint(talkPointOffset);
        public Vector3 speechPointOffset = new Vector3(0f, 1.85f, 0f);
        public Vector3 SpeechPoint => transform.TransformPoint(speechPointOffset);
        [Min(1f)] public float turnSpeed = 240f;
        private Transform conversationPartner;
        private Quaternion restingRotation;
        private bool hasRestingRotation;

        public void BeginConversation(Transform partner)
        {
            if (!hasRestingRotation)
            {
                restingRotation = transform.rotation;
                hasRestingRotation = true;
            }
            bool wasTalking = conversationPartner != null;
            conversationPartner = partner;
            if (!wasTalking) ConversationStarted?.Invoke();
        }

        public void EndConversation()
        {
            bool wasTalking = conversationPartner != null;
            conversationPartner = null;
            if (wasTalking) ConversationEnded?.Invoke();
        }

        private void LateUpdate()
        {
            if (!hasRestingRotation) return;
            Quaternion desired = restingRotation;
            if (conversationPartner != null)
            {
                Vector3 direction = Vector3.ProjectOnPlane(conversationPartner.position - transform.position, Vector3.up);
                if (direction.sqrMagnitude > 0.001f) desired = Quaternion.LookRotation(direction, Vector3.up);
                else desired = transform.rotation;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, Mathf.Max(1f, turnSpeed) * Time.unscaledDeltaTime);
            if (conversationPartner == null && Quaternion.Angle(transform.rotation, restingRotation) < 0.1f)
            {
                transform.rotation = restingRotation;
                hasRestingRotation = false;
            }
        }

        private void OnDisable()
        {
            if (hasRestingRotation) transform.rotation = restingRotation;
            hasRestingRotation = false;
            conversationPartner = null;
        }

        public bool CanTalk => isActiveAndEnabled && dialogue != null && dialogue.IsValid(out _);
    }
}
