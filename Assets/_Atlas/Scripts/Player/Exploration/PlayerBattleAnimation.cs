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
    /// BattleDefeat / BattleVictory), through the outfit's override controller. Added by PlayerVisualSetup.
    /// On <see cref="Vanish"/> (the fight is won: the weapon has done what it was for) the weapons fade out where they
    /// are, and <see cref="Victory"/> plays the shared salute with empty hands.
    /// On <see cref="Defeat"/> the body falls (the shared clip) and the weapons leave the hand as the knees give way:
    /// they drop to the ground and lie there until <see cref="Exit"/> puts them back on their mounts.
    /// </summary>
    public sealed class PlayerBattleAnimation : MonoBehaviour
    {
        public PlayerBattleKit kit;
        [SerializeField] private Animator animator;
        public string battleParam = "Battle", attackParam = "BattleAttack", hitParam = "BattleHit", rememberParam = "BattleRemember";
        public string defeatParam = "BattleDefeat", victoryParam = "BattleVictory";
        [Tooltip("Fraction of the fall (to the clip's 'down') after which the weapons leave the hand.")]
        [Range(0f, 1f)] public float dropAt = 0.3f;

        private sealed class Held
        {
            public PlayerBattleKit.Prop data;
            public Transform item, hand, parent;
            public Vector3 localPosition, localScale;
            public Quaternion localRotation;
            public Renderer[] renderers;
            public Material[][] materials; // the shared ones, put back by Exit after a Vanish
            public readonly List<Material> faded = new List<Material>();
            public bool dropped, vanished;
        }

        private readonly List<Held> held = new List<Held>();
        private int battleHash, attackHash, hitHash, rememberHash, defeatHash, victoryHash;
        private bool hasParams, hasDefeat, hasVictory;
        private Coroutine dropping, vanishing;

        public bool InBattle { get; private set; }
        public Animator Animator => animator;

        public PlayerBattleKit.Clip AttackClip => kit != null ? kit.Find(PlayerBattleKit.Attack) : null;
        public PlayerBattleKit.Clip RememberClip => kit != null ? kit.Find(PlayerBattleKit.Remember) : null;
        public PlayerBattleKit.Clip DefeatClip => kit != null ? kit.Find(PlayerBattleKit.Defeat) : null;
        /// <summary>There is a fall to play (the controller has the state and the kit the clip).</summary>
        public bool CanFall => hasDefeat && DefeatClip != null;
        public PlayerBattleKit.Clip VictoryClip => kit != null ? kit.Find(PlayerBattleKit.Victory) : null;
        public bool CanWin => hasVictory && VictoryClip != null;
        /// <summary>A weapon is in the hand (one the quests have given: Greece's spear waits for its quest).</summary>
        public bool HoldsWeapon
        {
            get
            {
                foreach (var h in held)
                    if (h.item != null && h.item.gameObject.activeInHierarchy && !h.vanished) return true;
                return false;
            }
        }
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
            victoryHash = Animator.StringToHash(victoryParam);
            if (animator == null) return;
            foreach (var p in animator.parameters)
            {
                hasParams |= p.nameHash == battleHash;
                hasDefeat |= p.nameHash == defeatHash;
                hasVictory |= p.nameHash == victoryHash;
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
            if (vanishing != null) StopCoroutine(vanishing);
            dropping = vanishing = null;
            if (animator != null && hasParams)
            {
                animator.SetBool(battleHash, false);
                animator.ResetTrigger(attackHash);
                animator.ResetTrigger(hitHash);
                animator.ResetTrigger(rememberHash);
                if (hasDefeat) animator.ResetTrigger(defeatHash);
                if (hasVictory) animator.ResetTrigger(victoryHash);
            }
            foreach (var h in held)
            {
                if (h.item == null) continue;
                h.item.SetParent(h.parent, false);
                h.item.localPosition = h.localPosition;
                h.item.localRotation = h.localRotation;
                h.item.localScale = h.localScale;
                if (h.materials != null)
                {
                    for (int i = 0; i < h.renderers.Length; i++)
                        if (h.renderers[i] != null && h.materials[i] != null) h.renderers[i].sharedMaterials = h.materials[i];
                    foreach (var copy in h.faded) Destroy(copy);
                    h.faded.Clear();
                    h.materials = null;
                }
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

        /// <summary>The fight is won: the shared salute. Returns its length (0 when there is none to play).</summary>
        public float Victory()
        {
            if (!InBattle || !CanWin) return 0f;
            animator.ResetTrigger(attackHash);
            animator.ResetTrigger(hitHash);
            animator.ResetTrigger(rememberHash);
            animator.SetTrigger(victoryHash);
            return VictoryClip.length;
        }

        /// <summary>
        /// The weapons fade out in the hand over <paramref name="seconds"/> and are gone for the rest of the fight
        /// (<see cref="Exit"/> puts them back on their mounts, whole). Each renderer gets transparent copies of its
        /// materials for the fade; the battle side adds the particles (<see cref="HeldSegments"/>).
        /// </summary>
        public void Vanish(float seconds)
        {
            if (!InBattle || vanishing != null) return;
            vanishing = StartCoroutine(VanishAll(Mathf.Max(0.05f, seconds)));
        }

        /// <summary>Each weapon still in the hand as a line from end to end, in world space (where to put particles).</summary>
        public List<(Vector3 from, Vector3 to)> HeldSegments()
        {
            var lines = new List<(Vector3, Vector3)>();
            foreach (var h in held)
            {
                if (h.item == null || h.vanished || !h.item.gameObject.activeInHierarchy) continue;
                var b = LocalBounds(h, out bool any);
                if (!any) continue;
                Vector3 axis = LongestAxis(b.size);
                Vector3 half = Vector3.Scale(axis, b.extents);
                lines.Add((h.item.TransformPoint(b.center - half), h.item.TransformPoint(b.center + half)));
            }
            return lines;
        }

        private IEnumerator VanishAll(float seconds)
        {
            var fading = new List<Material>();
            foreach (var h in held)
            {
                if (h.item == null || h.vanished) continue;
                h.materials = new Material[h.renderers.Length][];
                for (int i = 0; i < h.renderers.Length; i++)
                {
                    var r = h.renderers[i];
                    if (r == null) continue;
                    h.materials[i] = r.sharedMaterials;
                    var copies = r.materials; // instances, so the shared asset never changes
                    foreach (var m in copies)
                    {
                        MakeTransparent(m);
                        fading.Add(m);
                        h.faded.Add(m);
                    }
                    r.materials = copies;
                }
            }
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, t / seconds);
                foreach (var m in fading) SetAlpha(m, alpha);
                yield return null;
            }
            foreach (var h in held)
            {
                if (h.item == null) continue;
                h.vanished = true;
                Show(h, false);
            }
            vanishing = null;
        }

        /// <summary>URP Lit (and Simple Lit) switched to alpha blending, as the material inspector would.</summary>
        private static void MakeTransparent(Material m)
        {
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private static void SetAlpha(Material m, float alpha)
        {
            foreach (var name in new[] { "_BaseColor", "_Color" })
                if (m.HasProperty(name))
                {
                    var c = m.GetColor(name);
                    c.a = alpha;
                    m.SetColor(name, c);
                }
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
                if (h.item == null || h.vanished) continue;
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
            var b = LocalBounds(h, out bool any);
            return h.item.TransformDirection(any ? LongestAxis(b.size) : Vector3.up).normalized;
        }

        private static Vector3 LongestAxis(Vector3 size) =>
            size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;

        /// <summary>Every mesh of the prop, as a box in the prop's own space.</summary>
        private static Bounds LocalBounds(Held h, out bool any)
        {
            var bounds = new Bounds();
            any = false;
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
            return bounds;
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
                if (h.data.projectile && !h.vanished)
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
