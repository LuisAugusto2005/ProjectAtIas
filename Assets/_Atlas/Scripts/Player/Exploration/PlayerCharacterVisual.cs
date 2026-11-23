using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atlas.Exploration
{
    /// <summary>
    /// The visible player outfit (Greek, Meso, ...): a humanoid model with its own Animator, placed under the player
    /// root. All outfits share one skeleton and one controller (AtlasPlayer.controller), so the same clips play on all.
    /// <para>
    /// PlayerController drives this Animator instead of the placeholder one (see PlayerController.Animator). This
    /// component hides the placeholder model, relays the intro's EndIntro event, feeds the locomotion parameters
    /// from the real movement speed (stride matches speed, so feet do not slide), leans the body into turns and
    /// mounts loose props (spear, sword) on the back.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCharacterVisual : MonoBehaviour
    {
        [Serializable]
        public struct Prop
        {
            [Tooltip("Child object of this model to mount (e.g. Spear, Sword).")]
            public string name;
            public HumanBodyBones bone;
            [Tooltip("Position in this model's space, measured in its rest pose (x right, y up, z forward).")]
            public Vector3 position;
            [Tooltip("Rotation applied on top of the prop's rest orientation, in this model's space.")]
            public Vector3 rotation;
        }

        [SerializeField] private Animator animator;
        [Tooltip("Placeholder renderers hidden while this outfit is shown.")]
        public Renderer[] hideRenderers = Array.Empty<Renderer>();

        [Header("Locomotion")]
        [Tooltip("Float parameter with the ground speed in m/s (drives the Walk/Run/Sprint blend).")]
        public string moveSpeedParam = "MoveSpeed";
        [Tooltip("Float parameter used as the Locomotion state speed, to keep feet planted below walk / above sprint.")]
        public string playbackParam = "LocoSpeed";
        [Tooltip("Natural speed of the Walk and Sprint clips (m/s). Keep in sync with Tools/Blender/build_player_animations.py.")]
        public float walkClipSpeed = 1.15f, sprintClipSpeed = 7f;
        [Min(0f)] public float speedSmoothing = 0.06f;

        [Header("Lean into turns")]
        [Tooltip("Fraction of the physical lean (atan(v * turn rate / g)).")]
        [Range(0f, 1f)] public float leanAmount = 0.35f;
        [Range(0f, 30f)] public float maxLean = 12f;
        [Min(0.01f)] public float leanResponse = 7f;

        [Header("Props")]
        public Prop[] props = Array.Empty<Prop>();

        [Header("Pause menu close-up (this body's proportions)")]
        [Tooltip("WristPose upper arm / forearm directions in character space (x right, y up, z forward). The outfits " +
                 "have short arms and a big head: the forearm sits lower and further out than on the placeholder.")]
        public Vector3 wristUpperArm = new Vector3(-0.05f, -0.3f, 1f);
        public Vector3 wristForeArm = new Vector3(1f, 0.08f, 0.3f);
        [Tooltip("Pause camera offset from the head bone, in character space. Replaces the Level Session value.")]
        public Vector3 pauseCameraOffset = new Vector3(0f, 0.1f, 0.14f);
        [Tooltip("Head pieces hidden (shadows kept) while a camera is inside them during the pause close-up.")]
        public string[] hideInFirstPerson = { "Helmet", "Crown", "Headwear", "Tape", "Hat", "Mask", "MaskB", "Hair", "Feathers" };

        private readonly List<(Renderer renderer, ShadowCastingMode mode)> headPieces =
            new List<(Renderer, ShadowCastingMode)>();
        private bool firstPerson;

        public Animator Animator => animator;
        public float Lean { get; private set; }

        /// <summary>
        /// Ground speed (m/s) set by a script that moves the character itself (the boss fight's run to the boss).
        /// Negative = read the speed from PlayerController / CharacterController as usual.
        /// </summary>
        public float ScriptedSpeed { get; set; } = -1f;

        private PlayerController player;
        private CharacterController body;
        private Animator placeholder;
        private Quaternion baseLocalRotation;
        private float smoothedSpeed, speedVelocity, lastYaw;
        private int moveSpeedHash, playbackHash;
        private bool hasMoveSpeed, hasPlayback;

        private void Reset() => TryGetComponent(out animator);

        private void Awake()
        {
            if (animator == null) TryGetComponent(out animator);
            player = GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.TryGetComponent(out body);
                if (player.TryGetComponent(out placeholder) && placeholder != animator) placeholder.enabled = false;
            }
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // the pause close-up must keep animating
                moveSpeedHash = Animator.StringToHash(moveSpeedParam);
                playbackHash = Animator.StringToHash(playbackParam);
                foreach (var p in animator.parameters)
                {
                    hasMoveSpeed |= p.nameHash == moveSpeedHash;
                    hasPlayback |= p.nameHash == playbackHash;
                }
            }
            baseLocalRotation = transform.localRotation;
            lastYaw = transform.eulerAngles.y;
            // Bind-pose bounds are wrong once a limb moves far (the raised forearm in the pause close-up gets culled).
            foreach (var skinned in GetComponentsInChildren<SkinnedMeshRenderer>(true)) skinned.updateWhenOffscreen = true;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (Array.IndexOf(hideInFirstPerson, r.name) >= 0) headPieces.Add((r, r.shadowCastingMode));
            MountProps(); // before the first Animator update: the model is still in its rest pose here
        }

        /// <summary>
        /// Pause close-up: the camera ends up inside the head. Head pieces are hidden only for a camera that is
        /// actually inside them (checked right before each camera renders), so the helmet stays visible while the
        /// camera is still flying in, instead of vanishing the moment the menu opens.
        /// </summary>
        public void SetFirstPerson(bool active)
        {
            firstPerson = active;
            if (!active) ShowHead();
        }

        /// <summary>True when a point (a camera) is inside one of the head pieces' bounds.</summary>
        public bool IsInsideHead(Vector3 point, float margin = 0.05f)
        {
            foreach (var (r, _) in headPieces)
            {
                if (r == null) continue;
                var b = r.bounds;
                b.Expand(margin * 2f);
                if (b.Contains(point)) return true;
            }
            return false;
        }

        private void BeforeCameraRenders(ScriptableRenderContext context, Camera cam)
        {
            if (!firstPerson) return;
            bool inside = IsInsideHead(cam.transform.position, cam.nearClipPlane + 0.05f);
            foreach (var (r, mode) in headPieces)
                if (r != null) r.shadowCastingMode = inside ? ShadowCastingMode.ShadowsOnly : mode;
        }

        private void ShowHead()
        {
            foreach (var (r, mode) in headPieces)
                if (r != null) r.shadowCastingMode = mode;
        }

        private void OnEnable()
        {
            foreach (var r in hideRenderers)
                if (r != null) r.enabled = false;
            RenderPipelineManager.beginCameraRendering += BeforeCameraRenders;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCameraRenders;
            ShowHead();
            foreach (var r in hideRenderers)
                if (r != null) r.enabled = true;
            if (placeholder != null && placeholder != animator) placeholder.enabled = true;
            transform.localRotation = baseLocalRotation;
        }

        /// <summary>Animation event at the end of the intro clip.</summary>
        public void EndIntro()
        {
            if (player != null) player.EndIntro();
        }

        private void Update()
        {
            if (animator == null || !animator.isActiveAndEnabled) return;
            float target = GroundSpeed();
            float dt = Time.deltaTime;
            smoothedSpeed = speedSmoothing > 0f
                ? Mathf.SmoothDamp(smoothedSpeed, target, ref speedVelocity, speedSmoothing, Mathf.Infinity, Mathf.Max(dt, 1e-5f))
                : target;
            if (smoothedSpeed < 0.01f) smoothedSpeed = 0f;
            if (hasMoveSpeed) animator.SetFloat(moveSpeedHash, smoothedSpeed);
            if (hasPlayback) animator.SetFloat(playbackHash, PlaybackRate(smoothedSpeed));
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float yaw = transform.parent != null ? transform.parent.eulerAngles.y : transform.eulerAngles.y;
            float turnRate = dt > 1e-5f ? Mathf.DeltaAngle(lastYaw, yaw) / dt : 0f;
            lastYaw = yaw;
            float physical = Mathf.Atan(smoothedSpeed * turnRate * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg;
            float target = Mathf.Clamp(physical * leanAmount, -maxLean, maxLean);
            if (player != null && player.IsDialogueActive)
            {
                target = 0f; // dialogue / pause menu: stand straight (the pause menu stops scaled time)
                dt = Time.unscaledDeltaTime;
            }
            Lean = Mathf.Lerp(Lean, target, 1f - Mathf.Exp(-leanResponse * dt));
            // Pivot at the feet (this object's origin): lean right when turning right.
            transform.localRotation = baseLocalRotation * Quaternion.AngleAxis(-Lean, Vector3.forward);
        }

        /// <summary>Horizontal speed the player actually moved at (walls and slopes included).</summary>
        private float GroundSpeed()
        {
            if (ScriptedSpeed >= 0f) return ScriptedSpeed;
            if (body != null && body.enabled)
            {
                Vector3 v = body.velocity;
                v.y = 0f;
                float actual = v.magnitude;
                // velocity is that of the last Move; the controller's own speed is the intent. Take the smaller
                // so running into a wall slows the legs, but a missed frame does not drop to idle.
                return player != null ? Mathf.Min(actual, player.CurrentSpeed + 0.05f) : actual;
            }
            return player != null ? player.CurrentSpeed : 0f;
        }

        private float PlaybackRate(float speed)
        {
            float scale = Mathf.Max(0.01f, transform.lossyScale.y);
            float walk = walkClipSpeed * scale, sprint = sprintClipSpeed * scale;
            if (speed < walk) return Mathf.Clamp(speed / walk, 0.35f, 1f);
            if (speed > sprint) return speed / sprint;
            return 1f;
        }

        private void MountProps()
        {
            if (animator == null || !animator.isHuman) return;
            foreach (var prop in props)
            {
                var item = FindChild(transform, prop.name);
                var bone = animator.GetBoneTransform(prop.bone);
                if (item == null || bone == null) continue;
                item.SetPositionAndRotation(transform.TransformPoint(prop.position),
                    transform.rotation * Quaternion.Euler(prop.rotation) * Quaternion.Inverse(transform.rotation) * item.rotation);
                item.SetParent(bone, true);
            }
        }

        private static Transform FindChild(Transform root, string childName)
        {
            if (string.IsNullOrEmpty(childName)) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == childName) return t;
            return null;
        }
    }
}
