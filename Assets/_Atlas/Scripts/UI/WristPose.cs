using Atlas.Exploration;
using UnityEngine;

namespace Atlas.UI
{
    /// <summary>
    /// Procedural "look at the bracelet" pose: the left upper arm points forward and the forearm lies horizontal
    /// across the body, blended on top of the Animator pose. Uses unscaled time so it plays while the game is paused.
    /// Bones come from the outfit's humanoid Animator (PlayerCharacterVisual) when there is one, otherwise from
    /// Mixamo names (placeholder). Hand axes are measured from the finger joints, so any rig works.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class WristPose : MonoBehaviour
    {
        public Transform upperArm, foreArm, hand, head;
        [Tooltip("Upper arm direction in character space (x right, y up, z forward).")]
        public Vector3 upperArmDirection = new Vector3(-0.05f, 0.05f, 1f);
        [Tooltip("Forearm direction in character space. y = 0 keeps the forearm horizontal.")]
        public Vector3 foreArmDirection = new Vector3(1f, 0f, 0f);
        [Range(0f, 1f)] public float headWeight = 0.6f;
        [Min(0.01f)] public float raiseDuration = 0.45f;

        public float Weight { get; private set; }
        public bool IsReady => upperArm != null && foreArm != null && hand != null;
        private bool raised;
        // Hand bone direction and back-of-hand normal in hand space. Mixamo: bone along +Y, palm along +Z.
        private Vector3 handAlong = Vector3.up, handBack = Vector3.back;
        // Forearm side that faces up in the rest (T) pose, in forearm space: where the outfits wear the tablet.
        // Zero = no forearm roll (placeholder, which has no tablet).
        private Vector3 foreArmTop;

        private void Awake()
        {
            var visual = GetComponentInChildren<PlayerCharacterVisual>();
            var rig = visual != null ? visual.Animator : null;
            if (rig != null && rig.isHuman)
            {
                upperArmDirection = visual.wristUpperArm;
                foreArmDirection = visual.wristForeArm;
                if (upperArm == null) upperArm = rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                if (foreArm == null) foreArm = rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                if (hand == null) hand = rig.GetBoneTransform(HumanBodyBones.LeftHand);
                if (head == null) head = rig.GetBoneTransform(HumanBodyBones.Head);
                MeasureHand(rig);
                if (foreArm != null) foreArmTop = Quaternion.Inverse(RestRotation(rig, foreArm)) * Vector3.up;
            }
            if (upperArm == null) upperArm = FindBone(transform, "LeftArm");
            if (foreArm == null) foreArm = FindBone(transform, "LeftForeArm");
            if (hand == null) hand = FindBone(transform, "LeftHand");
            if (head == null) head = FindBone(transform, "Head");
            if (!IsReady) Debug.LogWarning("[WristPose] Left arm bones not found; the pause menu opens without the arm pose.", this);
        }

        /// <summary>Finger joints are rigid children of the hand, so these axes hold in any pose.</summary>
        private void MeasureHand(Animator rig)
        {
            var index = rig.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            var middle = rig.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            var little = rig.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
            if (hand == null || index == null || middle == null || little == null) return;
            Vector3 along = middle.position - hand.position;
            Vector3 back = Vector3.Cross(along, index.position - little.position); // left hand: points out of the back
            if (along.sqrMagnitude < 1e-8f || back.sqrMagnitude < 1e-12f) return;
            handAlong = Quaternion.Inverse(hand.rotation) * along.normalized;
            handBack = Quaternion.Inverse(hand.rotation) * back.normalized;
        }

        /// <summary>Rotation of a bone in the model's space in the avatar's rest pose (from the avatar skeleton).</summary>
        private static Quaternion RestRotation(Animator rig, Transform bone)
        {
            var rest = new System.Collections.Generic.Dictionary<string, Quaternion>();
            foreach (var s in rig.avatar.humanDescription.skeleton) rest[s.name] = s.rotation;
            Quaternion r = Quaternion.identity;
            for (var t = bone; t != null && t != rig.transform; t = t.parent)
                r = (rest.TryGetValue(t.name, out var q) ? q : t.localRotation) * r;
            return r;
        }

        public void Raise(bool value) => raised = value;

        private float UpperLength => Vector3.Distance(upperArm.position, foreArm.position);
        private float LowerLength => Vector3.Distance(foreArm.position, hand.position);
        public Vector3 ElbowTarget => upperArm.position + transform.rotation * upperArmDirection.normalized * UpperLength;

        /// <summary>Where the hand goes when fully raised. Stable while paused, so the menu and camera can anchor to it.</summary>
        public Vector3 HandTarget => IsReady
            ? ElbowTarget + transform.rotation * foreArmDirection.normalized * LowerLength
            : transform.position + transform.rotation * new Vector3(0f, 1.3f, 0.4f);

        /// <summary>Where the future bracelet sits on the raised forearm; the hologram projects from here.</summary>
        public Vector3 BraceletTarget => IsReady ? Vector3.Lerp(ElbowTarget, HandTarget, 0.8f) : HandTarget;

        private void LateUpdate()
        {
            Weight = Mathf.MoveTowards(Weight, raised ? 1f : 0f, Time.unscaledDeltaTime / raiseDuration);
            if (!IsReady || Weight <= 0f) return;
            float w = Mathf.SmoothStep(0f, 1f, Weight);

            Vector3 elbow = ElbowTarget, handTarget = HandTarget;
            Quaternion animUpper = upperArm.rotation;
            upperArm.rotation = Quaternion.Slerp(animUpper,
                Quaternion.FromToRotation(foreArm.position - upperArm.position, elbow - upperArm.position) * animUpper, w);
            Quaternion animFore = foreArm.rotation;
            Quaternion aimed = Quaternion.FromToRotation(hand.position - foreArm.position, handTarget - elbow) * animFore;
            if (foreArmTop != Vector3.zero)
            {
                // Roll the forearm about its own axis so the tablet on top of it faces up, toward the eyes.
                Vector3 axis = (handTarget - elbow).normalized;
                Vector3 top = Vector3.ProjectOnPlane(aimed * foreArmTop, axis);
                Vector3 up = Vector3.ProjectOnPlane(transform.up, axis);
                if (top.sqrMagnitude > 1e-8f && up.sqrMagnitude > 1e-8f) aimed = Quaternion.FromToRotation(top, up) * aimed;
            }
            foreArm.rotation = Quaternion.Slerp(animFore, aimed, w);
            // Straighten the wrist, so the hand continues the horizontal forearm.
            Quaternion animHand = hand.rotation;
            Quaternion straight = Quaternion.FromToRotation(animHand * handAlong, handTarget - elbow) * animHand;
            // Roll so the palm faces down and the back of the wrist (where the bracelet goes) faces the eyes.
            Vector3 palm = straight * -handBack;
            Quaternion roll = Quaternion.FromToRotation(palm, Vector3.ProjectOnPlane(-transform.up, handTarget - elbow));
            hand.rotation = Quaternion.Slerp(animHand, roll * straight, w);

            if (head != null)
            {
                Quaternion look = Quaternion.FromToRotation(transform.forward, (BraceletTarget - head.position).normalized);
                head.rotation = Quaternion.Slerp(Quaternion.identity, look, w * headWeight) * head.rotation;
            }
        }

        private static Transform FindBone(Transform root, string boneName)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == boneName || t.name.EndsWith(":" + boneName)) return t;
            return null;
        }
    }
}
