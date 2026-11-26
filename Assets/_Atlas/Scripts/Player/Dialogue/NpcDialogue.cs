using UnityEngine;

namespace Atlas.Dialogue
{
    /// <summary>
    /// Uma pessoa com quem falar. É um <see cref="InteractableTarget"/> que também vira o corpo
    /// para o interlocutor e volta à pose de descanso depois — o que um braseiro não deve fazer,
    /// e é por isso que o giro mora aqui e não na base.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class NpcDialogue : InteractableTarget
    {
        [Min(1f)] public float turnSpeed = 240f;

        private Transform conversationPartner;
        private Quaternion restingRotation;
        private bool hasRestingRotation;

        public override void BeginConversation(Transform partner)
        {
            if (!hasRestingRotation)
            {
                restingRotation = transform.rotation;
                hasRestingRotation = true;
            }
            conversationPartner = partner;
            base.BeginConversation(partner);
        }

        public override void EndConversation()
        {
            conversationPartner = null;
            base.EndConversation();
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
            EndConversation();
        }
    }
}
