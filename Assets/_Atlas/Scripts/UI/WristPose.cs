using UnityEngine;

namespace Atlas.UI
{
    /// <summary>
    /// Procedural "look at the bracelet" pose: the left upper arm points forward and the forearm lies horizontal
    /// across the body, blended on top of the Animator pose. Uses unscaled time so it plays while the game is paused.
    /// Bones are found by Mixamo names, so it works on any Mixamo rig without an extra animation clip.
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

        private void Awake()
        {
            if (upperArm == null) upperArm = FindBone(transform, "LeftArm");
            if (foreArm == null) foreArm = FindBone(transform, "LeftForeArm");
            if (hand == null) hand = FindBone(transform, "LeftHand");
            if (head == null) head = FindBone(transform, "Head");
            if (!IsReady) Debug.LogWarning("[WristPose] Left arm bones not found; the pause menu opens without the arm pose.", this);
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
            foreArm.rotation = Quaternion.Slerp(animFore,
                Quaternion.FromToRotation(hand.position - foreArm.position, handTarget - elbow) * animFore, w);
            // Straighten the wrist (Mixamo bones point along +Y), so the hand continues the horizontal forearm.
            Quaternion animHand = hand.rotation;
            Quaternion straight = Quaternion.FromToRotation(hand.up, handTarget - elbow) * animHand;
            // Roll so the palm faces down and the back of the wrist (where the bracelet goes) faces the eyes.
            Vector3 palm = straight * Vector3.forward;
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
