using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Atlas.Exploration
{
    /// <summary>
    /// The player's side of a boss fight, on the outfit visual: guard stance, the outfit's own attack and hit, the shared
    /// Remember, and the weapon taken from its back mount into the hand for the whole fight. The weapon follows the
    /// animator's own motion of it, frame by frame, relative to the hand (<see cref="PlayerBattleKit"/>), so a blade that
    /// slides in the grip during a swing slides here too.
    /// The Animator side is AtlasPlayer.controller (bool Battle, triggers BattleAttack / BattleHit / BattleRemember /
    /// BattleDefeat), through the outfit's override controller. Added by PlayerVisualSetup.
    /// On <see cref="Defeat"/> the body falls (the shared clip) and the weapons leave the hand as the knees give way:
    /// they drop to the ground and lie there until <see cref="Exit"/> puts them back on their mounts.
    /// </summary>
    public sealed class PlayerBattleAnimation : MonoBehaviour
    {
        public PlayerBattleKit kit;
        [SerializeField] private Animator animator;
        public string battleParam = "Battle", attackParam = "BattleAttack", hitParam = "BattleHit", rememberParam = "BattleRemember";
        public string defeatParam = "BattleDefeat";
        [Tooltip("Fraction of the fall (to the clip's 'down') after which the weapons leave the hand.")]
        [Range(0f, 1f)] public float dropAt = 0.3f;

        private sealed class Held
        {
            public PlayerBattleKit.Prop data;
            public Transform item, hand, parent;
            public Vector3 localPosition, localScale;
            public Quaternion localRotation;
            public Renderer[] renderers;
            public bool dropped;
        }

        private readonly List<Held> held = new List<Held>();
        private int battleHash, attackHash, hitHash, rememberHash, defeatHash;
        private bool hasParams, hasDefeat;
        private Coroutine dropping;

        public bool InBattle { get; private set; }
        public Animator Animator => animator;

        public PlayerBattleKit.Clip AttackClip => kit != null ? kit.Find(PlayerBattleKit.Attack) : null;
        public PlayerBattleKit.Clip RememberClip => kit != null ? kit.Find(PlayerBattleKit.Remember) : null;
        public PlayerBattleKit.Clip DefeatClip => kit != null ? kit.Find(PlayerBattleKit.Defeat) : null;
        /// <summary>There is a fall to play (the controller has the state and the kit the clip).</summary>
        public bool CanFall => hasDefeat && DefeatClip != null;
        public bool CanAttack => hasParams && AttackClip != null;
        public bool CanRemember => hasParams && RememberClip != null;
        /// <summary>The attack shoots (the Brazil bow): the player stays on the duel spot.</summary>
        public bool AttackIsRanged => Projectile != null && AttackClip != null && AttackClip.release >= 0f;
        /// <summary>The prop that leaves the hand (the arrow), or null.</summary>
        public Transform Projectile
        {
            get
            {
                foreach (var h in held)
                    if (h.data.projectile) return h.item;
                return null;
            }
        }

        public void Configure(PlayerBattleKit battleKit, Animator outfitAnimator)
        {
            kit = battleKit;
            animator = outfitAnimator;
        }

        private void Awake()
        {
            if (animator == null) TryGetComponent(out animator);
            battleHash = Animator.StringToHash(battleParam);
            attackHash = Animator.StringToHash(attackParam);
            hitHash = Animator.StringToHash(hitParam);
            rememberHash = Animator.StringToHash(rememberParam);
            defeatHash = Animator.StringToHash(defeatParam);
            if (animator == null) return;
            foreach (var p in animator.parameters)
            {
                hasParams |= p.nameHash == battleHash;
                hasDefeat |= p.nameHash == defeatHash;
            }
        }

        /// <summary>Guard stance, weapons in hand. The back mounts come back on <see cref="Exit"/>.</summary>
        public void Enter()
        {
            if (InBattle || animator == null) return;
            InBattle = true;
            if (hasParams) animator.SetBool(battleHash, true);
            held.Clear();
            if (kit == null || !animator.isHuman) return;
            foreach (var prop in kit.props)
            {
                var item = Find(prop.name);
                var hand = animator.GetBoneTransform(prop.hand);
                if (item == null || hand == null) continue;
                var h = new Held
                {
                    data = prop, item = item, hand = hand, parent = item.parent,
                    localPosition = item.localPosition, localRotation = item.localRotation, localScale = item.localScale,
                    renderers = item.GetComponentsInChildren<Renderer>(true),
                };
                item.SetParent(hand, true); // keeps the prop's world scale whatever the bone's
                item.localPosition = prop.restPosition;
                item.localRotation = prop.restRotation;
                held.Add(h);
            }
        }

        public void Exit()
        {
            if (!InBattle) return;
            InBattle = false;
            if (dropping != null) StopCoroutine(dropping);
            dropping = null;
            if (animator != null && hasParams)
            {
                animator.SetBool(battleHash, false);
                animator.ResetTrigger(attackHash);
                animator.ResetTrigger(hitHash);
                animator.ResetTrigger(rememberHash);
                if (hasDefeat) animator.ResetTrigger(defeatHash);
            }
            foreach (var h in held)
            {
                if (h.item == null) continue;
                h.item.SetParent(h.parent, false);
                h.item.localPosition = h.localPosition;
                h.item.localRotation = h.localRotation;
                h.item.localScale = h.localScale;
                Show(h, true);
            }
            held.Clear();
        }

        public void Attack()
        {
            if (CanAttack) animator.SetTrigger(attackHash);
        }

        public void Hit()
        {
            if (hasParams && kit != null && kit.Find(PlayerBattleKit.Hit) != null) animator.SetTrigger(hitHash);
        }

        public void Remember()
        {
            if (CanRemember) animator.SetTrigger(rememberHash);
        }

        /// <summary>
        /// The fight is lost: the shared fall, and the weapons dropped as the knees give way. The body stays down until
        /// <see cref="Exit"/>. Returns the seconds until it is on the ground (0 when there is no fall to play).
        /// </summary>
        public float Defeat()
        {
            if (!InBattle || !CanFall) return 0f;
            animator.ResetTrigger(attackHash);
            animator.ResetTrigger(hitHash);
            animator.ResetTrigger(rememberHash);
            animator.SetTrigger(defeatHash);
            var clip = DefeatClip;
            float down = clip.down >= 0f ? clip.down : clip.length;
            if (held.Count > 0 && dropping == null) dropping = StartCoroutine(DropAll(down * dropAt));
            return down;
        }

        private IEnumerator DropAll(float delay)
        {
            yield return new WaitForSeconds(delay);
            var falls = new List<IEnumerator>();
            foreach (var h in held)
            {
                if (h.item == null) continue;
                h.dropped = true;
                Show(h, true); // a nocked arrow falls too
                h.item.SetParent(null, true);
                falls.Add(Fall(h));
            }
            // Side by side, one frame each, so they land together.
            while (falls.Count > 0)
            {
                for (int i = falls.Count - 1; i >= 0; i--)
                    if (!falls[i].MoveNext()) falls.RemoveAt(i);
                yield return null;
            }
            dropping = null;
        }

        /// <summary>
        /// Slips out of the hand towards that hand's side (the body falls forward, onto where the weapon would land
        /// otherwise), comes down and settles flat on the ground under it: its long axis turns level as it falls.
        /// </summary>
        private IEnumerator Fall(Held h)
        {
            var t = h.item;
            float side = IsLeft(h.data.hand) ? -1f : 1f;
            Vector3 velocity = transform.right * (side * Random.Range(1.3f, 1.7f)) + transform.forward * 0.2f + Vector3.up * 1.2f;
            Vector3 along = LongAxis(h);
            Vector3 level = Vector3.ProjectOnPlane(along, Vector3.up);
            if (level.sqrMagnitude < 1e-4f) level = transform.forward;
            Quaternion start = t.rotation, flat = Quaternion.FromToRotation(along, level.normalized) * t.rotation;
            bool landed = false;
            for (float time = 0f; time < 2f; time += Time.deltaTime)
            {
                if (t == null) yield break;
                float k = Mathf.Clamp01(time / 0.45f);
                t.rotation = Quaternion.Slerp(start, flat, k * k * (3f - 2f * k));
                if (!landed)
                {
                    velocity += Physics.gravity * Time.deltaTime;
                    t.position += velocity * Time.deltaTime;
                }
                float low = Lowest(h), ground = GroundUnder(t.position);
                if (low <= ground)
                {
                    t.position += Vector3.up * (ground - low);
                    landed = true;
                }
                if (landed && k >= 1f) yield break;
                yield return null;
            }
        }

        private static bool IsLeft(HumanBodyBones bone) =>
            bone == HumanBodyBones.LeftHand || bone == HumanBodyBones.LeftLowerArm || bone == HumanBodyBones.LeftUpperArm;

        /// <summary>The floor under a point (the arenas slope), never the player's own colliders; else the feet.</summary>
        private float GroundUnder(Vector3 point)
        {
            float best = float.NegativeInfinity;
            var me = transform.root;
            foreach (var hit in Physics.RaycastAll(point + Vector3.up * 0.6f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(me) && hit.point.y > best) best = hit.point.y;
            return float.IsNegativeInfinity(best) ? transform.position.y : best;
        }

        /// <summary>The prop's longest extent, over all its meshes (a katana's first mesh can be the guard).</summary>
        private static Vector3 LongAxis(Held h)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var mesh in h.item.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mesh.sharedMesh == null) continue;
                var b = mesh.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var local = h.item.InverseTransformPoint(mesh.transform.TransformPoint(corner));
                    if (!any) bounds = new Bounds(local, Vector3.zero);
                    else bounds.Encapsulate(local);
                    any = true;
                }
            }
            Vector3 size = any ? bounds.size : Vector3.up;
            Vector3 axis = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
            return h.item.TransformDirection(axis).normalized;
        }

        private static float Lowest(Held h)
        {
            float low = float.MaxValue;
            foreach (var r in h.renderers)
                if (r != null && r.enabled) low = Mathf.Min(low, r.bounds.min.y);
            return low == float.MaxValue ? h.item.position.y : low;
        }

        private void OnDisable() => Exit();

        private void LateUpdate()
        {
            if (!InBattle || held.Count == 0 || animator == null) return;
            // The clip that has the body now: the next one once a cross-fade is past half way.
            var state = animator.GetCurrentAnimatorStateInfo(0);
            var clips = animator.GetCurrentAnimatorClipInfo(0);
            if (animator.IsInTransition(0) && animator.GetAnimatorTransitionInfo(0).normalizedTime > 0.5f)
            {
                state = animator.GetNextAnimatorStateInfo(0);
                clips = animator.GetNextAnimatorClipInfo(0);
            }
            AnimationClip clip = null;
            float weight = -1f;
            foreach (var c in clips)
                if (c.weight > weight && c.clip != null)
                {
                    weight = c.weight;
                    clip = c.clip;
                }
            float normalized = state.normalizedTime;
            if (clip != null && clip.isLooping) normalized -= Mathf.Floor(normalized);
            float time = clip != null ? Mathf.Clamp01(normalized) * clip.length : 0f;
            var attack = AttackClip;
            bool attacking = clip != null && attack != null && clip.name == attack.clipName;

            foreach (var h in held)
            {
                if (h.item == null || h.dropped) continue;
                var track = clip != null ? h.data.TrackFor(clip.name) : null;
                if (track != null)
                {
                    track.Sample(time, out var position, out var rotation);
                    h.item.localPosition = position;
                    h.item.localRotation = rotation;
                }
                else
                {
                    h.item.localPosition = h.data.restPosition;
                    h.item.localRotation = h.data.restRotation;
                }
                if (h.data.projectile)
                    Show(h, !(attacking && attack.release >= 0f && time >= attack.release && (attack.nocked < 0f || time < attack.nocked)));
            }
        }

        private static void Show(Held h, bool visible)
        {
            foreach (var r in h.renderers)
                if (r != null) r.enabled = visible;
        }

        private Transform Find(string childName)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == childName) return t;
            return null;
        }
    }
}
