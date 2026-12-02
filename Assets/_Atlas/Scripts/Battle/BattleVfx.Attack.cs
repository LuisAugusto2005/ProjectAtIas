using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Atlas.Battle
{
    /// <summary>
    /// The pieces the boss attacks are made of (<see cref="BossSpectacle"/> puts them in order): lightning, marks on the
    /// ground, stones that bounce, smoke, water, shock bubbles, light, and <see cref="Impact"/>, the layered blow.
    /// </summary>
    public sealed partial class BattleVfx
    {
        /// <summary>Dust and stones take the colour of the arena's floor (<see cref="TakeGround"/>).</summary>
        public Color Dust { get; private set; } = new Color(0.64f, 0.59f, 0.53f, 0.8f);
        public Color Stone { get; private set; } = new Color(0.7f, 0.66f, 0.6f);

        private ParticleSystem streaks, smoke, darkSmoke, debris, drops, leaves, flares, twinkles;
        private Material smokeMaterial, darkMaterial, rockMaterial;
        private Camera view;

        public BattleScreenFx Screen { get; private set; }
        public BattleCamera Cam { get; set; }

        private Camera View => Cam != null ? Cam.Camera : view != null ? view : view = Camera.main;

        private void BuildAttackSystems()
        {
            Screen = gameObject.AddComponent<BattleScreenFx>();

            streaks = Particles("Streaks", 600, BattleFx.Glow(BattleInk.SoftDot), ParticleSystemRenderMode.Stretch);
            var main = streaks.main;
            main.gravityModifier = 0.9f;
            var r = streaks.GetComponent<ParticleSystemRenderer>();
            r.velocityScale = 0.055f;
            r.lengthScale = 1.2f;

            flares = Particles("Flares", 200, BattleFx.Glow(BattleFx.Flare), ParticleSystemRenderMode.Billboard);
            twinkles = Particles("Twinkles", 400, BattleFx.Glow(BattleFx.Flare), ParticleSystemRenderMode.Billboard);
            twinkles.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.05f; // a star next to the lens stays a star
            var size = twinkles.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.4f, 0.45f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0f)));

            smokeMaterial = BattleFx.Smoke(Vector4.zero);
            darkMaterial = BattleFx.Smoke(Vector4.zero);
            smoke = Puffs("Smoke", 500, smokeMaterial);
            darkSmoke = Puffs("Dark Smoke", 400, darkMaterial);

            drops = Particles("Drops", 900, BattleFx.Glow(BattleInk.SoftDot), ParticleSystemRenderMode.Stretch);
            main = drops.main;
            main.gravityModifier = 1.5f;
            r = drops.GetComponent<ParticleSystemRenderer>();
            r.velocityScale = 0.03f;
            r.lengthScale = 1.1f;

            leaves = Particles("Leaves", 300, ParticleMaterial(false, BattleFx.Leaf), ParticleSystemRenderMode.Billboard);
            main = leaves.main;
            main.gravityModifier = 0.12f;

            rockMaterial = BattleFx.Spectre(Color.white, Vector4.zero, Vector4.zero);
            debris = Particles("Debris", 300, rockMaterial, ParticleSystemRenderMode.Mesh);
            main = debris.main;
            main.gravityModifier = 1.7f;
            main.startRotation3D = true;
            r = debris.GetComponent<ParticleSystemRenderer>();
            r.mesh = BattleFx.Rock;
            r.enableGPUInstancing = false;
            r.alignment = ParticleSystemRenderSpace.World;
            size = debris.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.75f, 1f, 0f, 0f), new Keyframe(1f, 0f)));
            var collision = debris.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.bounce = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            collision.dampen = 0.35f;
            collision.lifetimeLoss = 0f;
            collision.radiusScale = 0.5f;
        }

        public void TakeGround(Color floor)
        {
            // The floor's hue at the brightness of dust: dark soil still throws up something you can see.
            Color hue = floor * (0.72f / Mathf.Max(floor.maxColorComponent, 0.05f));
            Color dust = Color.Lerp(hue, new Color(0.66f, 0.61f, 0.55f), 0.45f);
            Dust = new Color(dust.r, dust.g, dust.b, 0.8f);
            Stone = Color.Lerp(Dust, new Color(0.72f, 0.69f, 0.64f), 0.35f);
        }

        private ParticleSystem Particles(string name, int max, Material material, ParticleSystemRenderMode mode)
        {
            var ps = MakeSystem(name, transform, true, max);
            var main = ps.main;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = mode;
            r.maxParticleSize = 5f;
            r.lightProbeUsage = LightProbeUsage.BlendProbes; // the lit ones read the ambient light through it
            return ps;
        }

        private ParticleSystem Puffs(string name, int max, Material material)
        {
            var ps = Particles(name, max, material, ParticleSystemRenderMode.Billboard);
            ps.GetComponent<ParticleSystemRenderer>().SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX,
            });
            var size = ps.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f, 3f, 3f), new Keyframe(1f, 1f, 0.3f, 0f)));
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.75f, 0.45f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1000f;
            limit.drag = 2.2f;
            return ps;
        }

        // ---------- objects that live for a moment ----------

        /// <summary>A mesh of this effect. Pair it with <see cref="Over"/>, which destroys it and its material.</summary>
        public GameObject Fx(string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var go = MeshObject(name, mesh, material);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            return go;
        }

        public Coroutine Over(GameObject go, float seconds, Action<float> step, Mesh ownedMesh = null) => StartCoroutine(OverRoutine(go, seconds, step, ownedMesh));

        private IEnumerator OverRoutine(GameObject go, float seconds, Action<float> step, Mesh ownedMesh)
        {
            yield return Animate(seconds, step);
            var renderer = go != null ? go.GetComponent<Renderer>() : null;
            if (renderer != null) Destroy(renderer.sharedMaterial);
            if (ownedMesh != null) Destroy(ownedMesh);
            Destroy(go);
        }

        /// <summary>Runs <paramref name="action"/> later, on this object.</summary>
        public void After(float seconds, Action action) => StartCoroutine(AfterRoutine(seconds, action));

        private static IEnumerator AfterRoutine(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action();
        }

        // ---------- particles ----------

        /// <summary>Hot streaks thrown around <paramref name="direction"/> (zero = everywhere, a little upward).</summary>
        public void Sparks(Vector3 position, Vector3 direction, Color hdr, int count, float speed, float size = 0.09f, float spread = 0.8f)
        {
            var p = new ParticleSystem.EmitParams { startColor = BattleFx.Pack(hdr) };
            for (int i = 0; i < count; i++)
            {
                p.position = position + Random.insideUnitSphere * 0.15f;
                p.velocity = (direction + Random.onUnitSphere * spread + Vector3.up * 0.25f) * speed * Random.Range(0.3f, 1f);
                p.startSize = size * Random.Range(0.5f, 1.3f);
                p.startLifetime = Random.Range(0.3f, 0.85f);
                streaks.Emit(p, 1);
            }
        }

        /// <summary>One streak of light from a point, with its own velocity (wind lines, rain, gathering power).</summary>
        public void Streak(Vector3 position, Vector3 velocity, Color hdr, float size, float life)
        {
            var p = new ParticleSystem.EmitParams { startColor = BattleFx.Pack(hdr), position = position, velocity = velocity, startSize = size, startLifetime = life };
            streaks.Emit(p, 1);
        }

        public void Smoke(Vector3 position, Color color, int count, float radius, Vector3 drift, float size, float life, bool dark = false)
        {
            var p = new ParticleSystem.EmitParams { startColor = color };
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Random.insideUnitSphere;
                p.position = position + new Vector3(offset.x * radius, Mathf.Abs(offset.y) * radius * 0.4f, offset.z * radius);
                p.velocity = drift * Random.Range(0.5f, 1.2f) + new Vector3(offset.x, 0.25f + Mathf.Abs(offset.y) * 0.5f, offset.z) * 1.6f;
                p.startSize = size * Random.Range(0.6f, 1.2f);
                p.startLifetime = life * Random.Range(0.7f, 1.2f);
                p.rotation = Random.Range(-25f, 25f);
                (dark ? darkSmoke : smoke).Emit(p, 1);
            }
        }

        /// <summary>The light inside the dark smoke (storm clouds, the night): shared by everything dark in this attack.</summary>
        public void DarkGlow(Color color, float intensity) => darkMaterial.SetVector("_Glow", BattleFx.Linear(color, intensity));

        /// <summary>A low wall of dust running out along the ground.</summary>
        public void DustRing(Vector3 ground, Color color, int count, float speed, float size = 1.3f, float life = 1f)
        {
            var p = new ParticleSystem.EmitParams { startColor = color };
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value) / count * Mathf.PI * 2f;
                Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                p.position = ground + out_ * 0.5f + Vector3.up * 0.2f;
                p.velocity = out_ * speed * Random.Range(0.75f, 1.15f) + Vector3.up * Random.Range(0.1f, 0.6f);
                p.startSize = size * Random.Range(0.7f, 1.2f);
                p.startLifetime = life * Random.Range(0.75f, 1.15f);
                smoke.Emit(p, 1);
            }
        }

        /// <summary>Stones that fly, fall and bounce on the arena.</summary>
        public void Debris(Vector3 ground, Color color, int count, float speed, float size = 0.26f)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 disc = Random.insideUnitCircle;
                float shade = Random.Range(0.75f, 1.15f);
                p.startColor = new Color(color.r * shade, color.g * shade, color.b * shade, 1f);
                p.position = ground + new Vector3(disc.x * 0.6f, 0.25f, disc.y * 0.6f);
                p.velocity = new Vector3(disc.x * 0.8f, Random.Range(0.6f, 1.25f), disc.y * 0.8f) * speed;
                p.startSize = size * Random.Range(0.35f, 1.4f);
                p.startLifetime = Random.Range(1.1f, 2f);
                p.rotation3D = Random.insideUnitSphere * 180f;
                p.angularVelocity3D = Random.insideUnitSphere * 720f;
                debris.Emit(p, 1);
            }
        }

        public void Drops(Vector3 position, Vector3 velocity, float spread, int count, Color color, float size = 0.13f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = new ParticleSystem.EmitParams
                {
                    startColor = BattleFx.Pack(Hdr(color, Random.Range(0.5f, 1.4f))),
                    position = position + Random.insideUnitSphere * 0.3f,
                    velocity = velocity * Random.Range(0.45f, 1.1f) + Random.insideUnitSphere * spread,
                    startSize = size * Random.Range(0.5f, 1.5f), startLifetime = Random.Range(0.45f, 1.1f),
                };
                drops.Emit(p, 1);
            }
        }

        public void LeafAt(Vector3 position, Vector3 velocity, Color color, float size, float life)
        {
            var p = new ParticleSystem.EmitParams
            {
                startColor = color, position = position, velocity = velocity, startSize = size, startLifetime = life,
                rotation = Random.Range(0f, 360f), angularVelocity = Random.Range(-500f, 500f),
            };
            leaves.Emit(p, 1);
        }

        public void FlareAt(Vector3 position, Color hdr, float size, float life, Vector3 velocity = default)
        {
            var p = new ParticleSystem.EmitParams { startColor = BattleFx.Pack(hdr), position = position, velocity = velocity, startSize = size, startLifetime = life };
            flares.Emit(p, 1);
        }

        public void Twinkle(Vector3 position, Color hdr, float size, float life, Vector3 velocity = default)
        {
            var p = new ParticleSystem.EmitParams { startColor = BattleFx.Pack(hdr), position = position, velocity = velocity, startSize = size, startLifetime = life };
            twinkles.Emit(p, 1);
        }

        // ---------- light, air and ground ----------

        public void FlashLight(Vector3 position, Color color, float intensity, float range, float seconds) => StartCoroutine(FlashLightRoutine(position, color, intensity, range, seconds));

        private IEnumerator FlashLightRoutine(Vector3 position, Color color, float intensity, float range, float seconds)
        {
            var go = new GameObject("Flash");
            go.transform.SetParent(transform, true);
            go.transform.position = position;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.shadows = LightShadows.None;
            yield return Animate(seconds, t => l.intensity = intensity * (1f - t) * (1f - t));
            Destroy(go);
        }

        /// <summary>A bubble of pressure: the picture bends along a ring that opens, with a thin bright edge.</summary>
        public void ShockBubble(Vector3 center, float radius, float seconds, Color light, float strength = 0.07f)
        {
            if (!BattleFx.CanDistort) return;
            var material = BattleFx.Distortion(true, strength);
            var go = Fx("Shock Bubble", BattleFx.Quad, material, center, Quaternion.identity, Vector3.one * 0.1f);
            Over(go, seconds, t =>
            {
                float e = EaseOut(t);
                if (View != null) go.transform.rotation = View.transform.rotation;
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, radius * 2f, e);
                material.SetFloat("_Strength", strength * (1f - t));
                material.SetVector("_Light", BattleFx.Linear(light, 0.35f * (1f - t) * (1f - t)));
            });
        }

        /// <summary>A half sphere of energy opening from the ground (thunder, the wail, the night breaking).</summary>
        public void DomeWave(Vector3 ground, float radius, float seconds, Color color, float intensity, float cut = 0.3f)
        {
            var material = BattleFx.Energy(BattleFx.Linear(Color.Lerp(color, Color.white, 0.5f), intensity), BattleFx.Linear(color, intensity * 0.6f), cut);
            material.SetVector("_Tiling", new Vector4(4f, 1f, 7f, 2f));
            material.SetVector("_Scroll", new Vector4(0.1f, -0.5f, -0.15f, -0.8f));
            material.SetVector("_FadeV", new Vector4(0.02f, 0.4f, 0f, 0f));
            material.SetFloat("_Rim", 0.85f);
            material.SetFloat("_RimPower", 2.2f);
            var go = Fx("Dome Wave", BattleFx.Dome, material, ground, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * 0.1f);
            Over(go, seconds, t =>
            {
                float e = EaseOut(t);
                go.transform.localScale = new Vector3(1f, 0.7f, 1f) * Mathf.Lerp(0.3f, radius, e);
                material.SetFloat("_Cut", Mathf.Lerp(cut, 0.95f, t * t));
            });
        }

        /// <summary>A mark on the ground that opens, stays and fades.</summary>
        public void GroundMark(BattleFx.Mark mode, Vector3 ground, float radius, Color color, float intensity, float dark,
            float open, float stay, float fade, float spin = 0f)
        {
            var material = BattleFx.GroundMark(mode, BattleFx.Linear(color, intensity), dark);
            material.SetFloat("_Spin", spin);
            material.SetFloat("_Grow", 0f);
            var go = Fx("Ground " + mode, BattleFx.Cube, material, ground, Quaternion.Euler(0f, mode == BattleFx.Mark.Rune ? 0f : Random.Range(0f, 360f), 0f),
                new Vector3(radius * 2f, radius > 2.5f ? 4f : 2f, radius * 2f)); // tall enough for a mound
            Over(go, open + stay + fade, t =>
            {
                float s = t * (open + stay + fade);
                material.SetFloat("_Grow", EaseOut(Mathf.Clamp01(s / Mathf.Max(open, 0.01f))));
                float gone = Mathf.Clamp01((s - open - stay) / Mathf.Max(fade, 0.01f));
                material.SetFloat("_Alpha", mode == BattleFx.Mark.Shock ? 1f - t * t : 1f - gone);
                // Cracks cool down from white-hot long before the scar itself fades.
                if (mode == BattleFx.Mark.Cracks) material.SetVector("_Color", BattleFx.Linear(color, intensity * Mathf.Exp(-s * 2.2f)));
            });
        }

        // ---------- lightning ----------

        /// <summary>A branching bolt that redraws itself while it lives. It goes out by itself.</summary>
        public void Lightning(Vector3 from, Vector3 to, Color color, float width, float seconds, int branches = 4, float jag = 0.11f)
        {
            var go = new GameObject("Lightning");
            go.transform.SetParent(transform, true);
            go.AddComponent<LightningBolt>().Play(from, to, color, width, seconds, branches, jag);
        }

        /// <summary>Small arcs crawling over the ground for a while (what a bolt leaves behind).</summary>
        public void Crackle(Vector3 ground, float radius, Color color, float seconds, float lift = 0.5f) => StartCoroutine(CrackleRoutine(ground, radius, color, seconds, lift));

        private IEnumerator CrackleRoutine(Vector3 ground, float radius, Color color, float seconds, float lift)
        {
            for (float t = 0f; t < seconds; t += 0.07f)
            {
                Vector2 a = Random.insideUnitCircle * radius, b = a + Random.insideUnitCircle.normalized * radius * 0.6f;
                Vector3 from = ground + new Vector3(a.x, 0.06f + Random.value * lift, a.y), to = ground + new Vector3(b.x, 0.06f + Random.value * lift * 0.4f, b.y);
                Lightning(from, to, color, 0.05f * (1.2f - t / seconds), 0.12f, 1, 0.2f);
                yield return new WaitForSeconds(0.07f);
            }
        }

        // ---------- the blow ----------

        /// <summary>
        /// Everything that happens when an attack lands, in layers: the picture pulses and time holds, light, a bent ring
        /// of air, streaks away from the blow, dust, stones, a cracked floor. <paramref name="power"/> 1 = a full hit.
        /// </summary>
        public void Impact(Vector3 point, Vector3 ground, Vector3 direction, Color color, float power, bool breaksGround = true)
        {
            Color hot = Color.Lerp(color, Color.white, 0.55f);
            Screen.Pulse(0.35f + 0.45f * power);
            Screen.HitStop(0.045f + 0.045f * power);
            if (Cam != null)
            {
                Cam.Shake(0.22f + 0.22f * power, 0.35f + 0.25f * power);
                Cam.Punch(3f + 4f * power, 0.4f);
            }
            FlashLight(point, hot, 22f * power, 11f, 0.45f);
            FlareAt(point, Hdr(hot, 5f), 2.6f + 2.2f * power, 0.18f);
            FlareAt(point, Hdr(color, 3f), 4f + 3f * power, 0.32f);
            ShockBubble(point, 2.8f + 2.4f * power, 0.45f, hot);
            Sparks(point, direction, Hdr(hot, 5f), Mathf.RoundToInt(26 + 34 * power), 9f + 5f * power);
            Sparks(point, Vector3.zero, Hdr(color, 4f), Mathf.RoundToInt(14 + 20 * power), 6f, 0.07f);
            if (!breaksGround) return;
            GroundMark(BattleFx.Mark.Cracks, ground, 2f + 1.5f * power, color, 7f, 0.75f, 0.14f, 2.2f, 1.1f);
            GroundMark(BattleFx.Mark.Shock, ground, 3.5f + 2.5f * power, hot, 2.2f, 0.3f, 0.5f, 0f, 0.12f);
            DustRing(ground, Dust, Mathf.RoundToInt(16 + 14 * power), 6f + 2.5f * power);
            Smoke(ground + Vector3.up * 0.3f, Dust, Mathf.RoundToInt(6 + 8 * power), 0.9f, Vector3.up * 1.6f, 1.7f, 1.3f);
            Debris(ground, Stone, Mathf.RoundToInt(10 + 16 * power), 4.5f + 2f * power);
        }
    }

    /// <summary>One bolt: a white-hot core and a wide glow along a jagged line, plus branches, redrawn about 25 times a second.</summary>
    public sealed class LightningBolt : MonoBehaviour
    {
        private const float Redraw = 0.04f;
        private Vector3 from, to;
        private Color color;
        private float width, seconds, jag, age, next;
        private readonly List<LineRenderer> cores = new List<LineRenderer>(), halos = new List<LineRenderer>();
        private Material material;

        public void Play(Vector3 from, Vector3 to, Color color, float width, float seconds, int branches, float jag)
        {
            this.from = from;
            this.to = to;
            this.color = color;
            this.width = width;
            this.seconds = seconds;
            this.jag = jag;
            material = BattleFx.Glow(BattleFx.Beam);
            for (int i = 0; i <= branches; i++)
            {
                halos.Add(Line());
                cores.Add(Line());
            }
            Draw();
            next = Redraw;
        }

        private LineRenderer Line()
        {
            var go = new GameObject("Line");
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = material;
            l.useWorldSpace = true;
            l.alignment = LineAlignment.View;
            l.textureMode = LineTextureMode.Stretch;
            l.numCornerVertices = 2;
            l.shadowCastingMode = ShadowCastingMode.Off;
            l.receiveShadows = false;
            return l;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= seconds)
            {
                Destroy(gameObject);
                return;
            }
            if (age < next) return;
            next = age + Redraw;
            Draw();
        }

        private void OnDestroy() => Destroy(material);

        private void Draw()
        {
            float left = 1f - age / seconds;
            float power = left * (age < 0.05f ? 1f : Random.Range(0.55f, 1f));
            var main = Jagged(from, to, 33, jag);
            Apply(0, main, power, 1f);
            Vector3 axis = to - from;
            for (int i = 1; i < cores.Count; i++)
            {
                int at = Random.Range(3, 25);
                Vector3 start = main[at];
                Vector3 out_ = Vector3.ProjectOnPlane(Random.onUnitSphere, axis).normalized;
                float length = axis.magnitude * Random.Range(0.14f, 0.34f);
                Apply(i, Jagged(start, start + (axis.normalized + out_ * Random.Range(0.5f, 1.1f)).normalized * length, 17, jag * 1.2f), power * 0.75f, 0.4f);
            }
        }

        private void Apply(int i, Vector3[] points, float power, float thick)
        {
            foreach (var (line, w, tint, glow) in new[] { (halos[i], 6.5f, color, 0.9f), (cores[i], 1f, Color.Lerp(color, Color.white, 0.75f), 7f) })
            {
                line.positionCount = points.Length;
                line.SetPositions(points);
                line.startWidth = width * thick * w * (0.5f + 0.5f * power);
                line.endWidth = line.startWidth * (i == 0 ? 0.75f : 0.15f);
                line.startColor = line.endColor = BattleFx.Pack(BattleVfx.Hdr(tint, glow * power));
            }
        }

        private static Vector3[] Jagged(Vector3 a, Vector3 b, int count, float jag)
        {
            var p = new Vector3[count];
            p[0] = a;
            p[count - 1] = b;
            float offset = (b - a).magnitude * jag;
            for (int step = count - 1; step > 1; step /= 2, offset *= 0.55f)
            for (int i = 0; i + step < count; i += step)
                p[i + step / 2] = (p[i] + p[i + step]) * 0.5f + Vector3.ProjectOnPlane(Random.insideUnitSphere, b - a) * offset;
            return p;
        }
    }
}
