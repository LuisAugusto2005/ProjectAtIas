using System.Collections;
using UnityEngine;

namespace Atlas.Battle
{
    /// <summary>
    /// Makes a boss act in the fight: breathing idle, lunges, casts, recoils with a flash, kneeling on defeat, and a
    /// coloured aura per phase. It moves this transform, which works on any model. When the model has an Animator
    /// (Boss.controller), the triggers Attack, Cast, Hit, Stagger and Defeat play its clips and the transform only
    /// carries what a clip cannot: the dash toward the player, a short push back, and a little of the lean.
    /// </summary>
    public sealed class BossPuppet : MonoBehaviour
    {
        [Tooltip("Optional. Triggers Attack, Cast, Hit, Stagger and Defeat are set when the Animator has them.")]
        public Animator animator;
        [Min(0f)] public float idleBob = 0.06f;
        [Min(0f)] public float idleSway = 1.5f;
        [Tooltip("With clips: seconds into Attack when the blow lands (the dash ends there).")]
        [Min(0.15f)] public float attackImpact = 0.67f;

        private Vector3 homePosition;
        private Quaternion homeRotation;
        private Vector3 homeScale;
        private Vector3 offset;       // procedural, world space
        private float pitch, roll;    // degrees (pitch > 0 leans forward)
        private float squash;         // 0 = none
        private float flash;
        private Color flashColor = Color.white;
        private float idleWeight = 1f;
        private Color chargeColor = Color.black;
        private float time;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private Light auraLight;
        private ParticleSystem aura;
        private Color auraColor = new Color(1f, 0.78f, 0.4f);
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        /// <summary>Height of the model in metres (renderer bounds at rest).</summary>
        public float Height { get; private set; } = 3f;
        public Vector3 Home => homePosition;
        public Vector3 Chest => transform.position + Vector3.up * Height * 0.62f;
        public Vector3 Head => transform.position + Vector3.up * Height * 0.9f;
        public Vector3 Forward => homeRotation * Vector3.forward;
        /// <summary>The clips do the posing; the transform keeps only a little of its own lean on top of them.</summary>
        public bool Animated => animator != null && animator.runtimeAnimatorController != null;
        private float Lean => Animated ? 0.25f : 1f;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            foreach (var r in renderers)
            foreach (var m in r.materials) // instances: emission is turned on only for this boss
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty(EmissionId)) m.SetColor(EmissionId, Color.black);
            }
            SetHome(transform.position, transform.rotation);
            homeScale = transform.localScale;
            MeasureHeight();
            BuildAura();
        }

        private void MeasureHeight()
        {
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            Height = Mathf.Max(0.5f, bounds.max.y - transform.position.y);
        }

        /// <summary>The body lights up from inside while it gathers power for an attack. 0 = off.</summary>
        public void SetCharge(Color color, float amount) => chargeColor = color * Mathf.Max(0f, amount);

        public void SetHome(Vector3 position, Quaternion rotation)
        {
            homePosition = position;
            homeRotation = rotation;
        }

        /// <summary>Back to the starting pose (a new attempt after a defeat).</summary>
        public void ResetPose()
        {
            StopAllCoroutines();
            chargeColor = Color.black;
            offset = Vector3.zero;
            pitch = roll = squash = flash = 0f;
            idleWeight = 1f;
            transform.localScale = homeScale;
            SetAura(auraColor, 1f);
            if (Animated)
            {
                animator.Rebind(); // back to Idle, off its knees
                animator.Update(0f);
            }
        }

        private void Update()
        {
            time += Time.deltaTime;
            float breathe = Mathf.Sin(time * 1.3f);
            float own = Animated ? 0f : idleWeight; // the Idle clip breathes by itself
            Vector3 idle = Vector3.up * (breathe * idleBob * own);
            float sway = Mathf.Sin(time * 0.7f) * idleSway * own;
            float lean = Lean, sq = squash * lean;
            transform.SetPositionAndRotation(homePosition + idle + offset,
                homeRotation * Quaternion.Euler(pitch * lean, sway, roll * lean));
            float s = 1f + breathe * 0.012f * own;
            transform.localScale = new Vector3(homeScale.x * (1f + sq * 0.5f), homeScale.y * s * (1f - sq), homeScale.z * (1f + sq * 0.5f));

            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);
            Color emission = flashColor * (flash * flash * 0.9f) + chargeColor * 0.1f;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, emission);
                r.SetPropertyBlock(block);
            }
            if (auraLight != null) auraLight.intensity = Mathf.Lerp(auraLight.intensity, auraIntensity * (1f + 0.15f * Mathf.Sin(time * 3.1f)) + flash * 6f + chargeColor.maxColorComponent * 4f, Time.deltaTime * 6f);
            if (auraLight != null) auraLight.color = Color.Lerp(Color.Lerp(auraColor, Color.white, 0.25f), Color.Lerp(chargeColor, Color.white, 0.4f), Mathf.Clamp01(chargeColor.maxColorComponent));
        }

        private void Trigger(string name)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var p in animator.parameters)
                if (p.type == AnimatorControllerParameterType.Trigger && p.name == name) { animator.SetTrigger(name); return; }
        }

        // ---------- actions ----------

        /// <summary>Lean back, dash toward the target, hold, return. onImpact runs at the end of the dash.</summary>
        public IEnumerator Lunge(Vector3 target, float distance, System.Action onImpact)
        {
            Trigger("Attack");
            Vector3 direction = Vector3.ProjectOnPlane(target - homePosition, Vector3.up).normalized;
            // The clip winds up for longer than the procedural lean: the dash waits for its swing.
            yield return Animate(Animated ? Mathf.Max(0.2f, attackImpact - 0.12f) : 0.32f, t => { offset = -direction * 0.5f * Ease(t); pitch = -10f * Ease(t); squash = 0.06f * Ease(t); });
            yield return Animate(0.12f, t => { offset = Vector3.Lerp(-direction * 0.5f, direction * distance, t * t); pitch = Mathf.Lerp(-10f, 16f, t); squash = Mathf.Lerp(0.06f, -0.04f, t); });
            onImpact?.Invoke();
            yield return new WaitForSeconds(0.22f);
            Vector3 from = offset;
            yield return Animate(0.5f, t => { offset = Vector3.Lerp(from, Vector3.zero, Ease(t)); pitch = Mathf.Lerp(16f, 0f, Ease(t)); squash = Mathf.Lerp(-0.04f, 0f, t); });
        }

        /// <summary>Rise and glow (for moves cast at a distance). onRelease runs at the top.</summary>
        public IEnumerator Cast(float rise, System.Action onRelease)
        {
            Trigger("Cast");
            yield return Animate(0.55f, t => { offset = Vector3.up * rise * Ease(t); pitch = -6f * Ease(t); flash = Mathf.Max(flash, 0.35f * t); flashColor = auraColor; });
            onRelease?.Invoke();
            yield return new WaitForSeconds(0.35f);
            yield return Animate(0.6f, t => { offset = Vector3.up * rise * (1f - Ease(t)); pitch = -6f * (1f - Ease(t)); });
        }

        /// <summary>Recoil away from the hit with a white flash. strength 1 = normal hit, 2+ = critical.</summary>
        public void Hit(Vector3 from, float strength)
        {
            Trigger("Hit");
            flash = Mathf.Clamp(0.6f + strength * 0.25f, 0f, 1.2f);
            flashColor = strength > 1.5f ? new Color(1f, 0.85f, 0.5f) : Color.white;
            StartCoroutine(Recoil(Vector3.ProjectOnPlane(transform.position - from, Vector3.up).normalized, strength));
        }

        private IEnumerator Recoil(Vector3 away, float strength)
        {
            float push = 0.35f * strength * (Animated ? 0.5f : 1f); // the Hit clip already rocks back
            yield return Animate(0.08f, t => { offset = away * push * t; pitch = -8f * strength * t; roll = 3f * strength * t; });
            yield return Animate(0.45f, t => { offset = away * push * (1f - Ease(t)); pitch = -8f * strength * (1f - Ease(t)); roll = 3f * strength * (1f - Ease(t)); });
        }

        /// <summary>Phase change: buckles, then straightens with an aura burst in the new colour.</summary>
        public IEnumerator Stagger(Color newAura)
        {
            Trigger("Stagger");
            idleWeight = 0f;
            yield return Animate(0.35f, t => { offset = Vector3.down * 0.35f * Ease(t); pitch = 14f * Ease(t); squash = 0.08f * Ease(t); });
            yield return new WaitForSeconds(0.5f);
            SetAura(newAura, 1.6f);
            flash = 1f;
            flashColor = newAura;
            yield return Animate(0.5f, t => { offset = Vector3.down * 0.35f * (1f - Ease(t)); pitch = 14f * (1f - Ease(t)); squash = 0.08f * (1f - Ease(t)); });
            if (Animated) yield return new WaitForSeconds(0.25f); // the clip straightens up a little later
            idleWeight = 1f;
        }

        /// <summary>Sinks to its knees and stays there.</summary>
        public IEnumerator Defeat()
        {
            Trigger("Defeat");
            float sink = Animated ? 0f : Height * 0.18f; // the clip kneels by itself
            yield return Animate(Animated ? 2f : 1.6f, t =>
            {
                idleWeight = 1f - t;
                offset = Vector3.down * sink * Ease(t);
                pitch = 22f * Ease(t);
                squash = 0.05f * Ease(t);
            });
            SetAura(new Color(1f, 0.85f, 0.55f), 0.35f);
        }

        private IEnumerator Animate(float seconds, System.Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);

        // ---------- aura ----------

        private float auraIntensity = 1.4f;

        private void BuildAura()
        {
            var lightGo = new GameObject("Boss Aura Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.position = transform.position + Vector3.up * Height * 0.55f + Forward * 1.2f;
            auraLight = lightGo.AddComponent<Light>();
            auraLight.type = LightType.Point;
            auraLight.range = Height * 2.2f;
            auraLight.shadows = LightShadows.None;

            aura = BattleVfx.MakeSystem("Boss Aura", transform, true, 120);
            aura.transform.localPosition = Vector3.up * 0.1f;
            var main = aura.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            main.gravityModifier = -0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = aura.emission;
            emission.rateOverTime = 26f;
            var shape = aura.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = Height * 0.3f; // scalingMode Local: the boss scale does not apply to the shape
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var color = aura.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            aura.Play();
            SetAura(auraColor, 1f);
        }

        public void SetAura(Color color, float strength)
        {
            auraColor = color;
            auraIntensity = 1.4f * strength;
            if (auraLight != null) auraLight.color = Color.Lerp(color, Color.white, 0.25f);
            if (aura != null)
            {
                var main = aura.main;
                main.startColor = new Color(color.r * 2.2f, color.g * 2.2f, color.b * 2.2f, 1f);
                var emission = aura.emission;
                emission.rateOverTime = 26f * strength;
            }
        }
    }
}
