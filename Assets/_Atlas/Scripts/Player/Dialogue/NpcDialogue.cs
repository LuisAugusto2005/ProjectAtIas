using UnityEngine;

namespace Atlas.Dialogue
{
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class NpcDialogue : MonoBehaviour
    {
        public DialogueAsset dialogue;
        public Vector3 talkPointOffset = new Vector3(0f, 1.2f, 0f);
        public Vector3 TalkPoint => transform.TransformPoint(talkPointOffset);

        public bool CanTalk => isActiveAndEnabled && dialogue != null && dialogue.IsValid(out _);
    }
}
