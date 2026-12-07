using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atlas.Battle
{
    /// <summary>
    /// Code-built effects for the fight (no prefabs): bursts, ground rings, slashes, projectiles, erupting bricks,
    /// a flood spray, lament motes, the brick shield. Glows use HDR colours so the scene's bloom picks them up.
    /// </summary>
    public sealed partial class BattleVfx : MonoBehaviour
    {
        private ParticleSystem sparks, motes, dust;
        private Mesh quad, cube, cylinder;
        private Material brick, bronze;

        public static Color Hdr(Color c, float intensity) => new Color(c.r * intensity, c.g * intensity, c.b * intensity, c.a);

        private void Awake()
        {
            sparks = MakeSystem("Sparks", transform, true, 400);
            var main = sparks.main;
            main.gravityModifier = 0.45f;
            motes = MakeSystem("Motes", transform, true, 400);
            main = motes.main;
            main.gravityModifier = -0.08f;
            dust = MakeSystem("Dust", transform, false, 300);
            main = dust.main;
            main.gravityModifier = 0.25f;

            quad = BuildQuad();
            // Built-in mesh, no temporary primitive: this can run inside a trigger callback (the arena starts the fight).
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            brick = LitMaterial(new Color(0.7f, 0.5f, 0.34f));
            cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            bronze = LitMaterial(new Color(0.72f, 0.5f, 0.24f));
            // HDR light for the shared bursts: their colours are packed (BattleFx.Pack).
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = BattleFx.Glow(BattleInk.SoftDot);
            motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = BattleFx.Glow(BattleInk.SoftDot);
            BuildAttackSystems();
        }

        // ---------- building blocks ----------

        public static ParticleSystem MakeSystem(string name, Transform parent, bool additive, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ParticleMaterial(additive, BattleInk.SoftDot);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        /// <summary>The project's URP particle shader (additive or alpha), or Sprites/Default if it is missing.</summary>
        public static Material ParticleMaterial(bool additive, Texture texture)
        {
            var shader = Shader.Find("Atlas/Mesopotamia/Soft Particle");
            Material m;
            if (shader != null)
            {
                m = new Material(shader);
                m.SetTexture("_BaseMap", texture);
                m.SetFloat("_Additive", additive ? 1f : 0f);
                m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
                m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_SoftDistance", 0.15f);
            }
            else
            {
                m = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
            }
            m.renderQueue = (int)RenderQueue.Transparent + 21; // over the battle curtain (BattleScreenFx)
            return m;
        }

        private static Material LitMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader);
            Tint(m, color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            return m;
        }

        private static Material GlowMaterial(Color hdr)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var m = new Material(shader);
            Tint(m, hdr);
            return m;
        }

        /// <summary>Sets the colour on whichever colour property the shader has.</summary>
        public static void Tint(Material m, Color color)
        {
            foreach (var property in new[] { "_Tint", "_BaseColor", "_Color" })
                if (m.HasProperty(property)) { m.SetColor(property, color); return; }
        }

        private static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "Battle Quad" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private GameObject MeshObject(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = material.renderQueue >= (int)RenderQueue.Transparent ? ShadowCastingMode.Off : ShadowCastingMode.On;
            return go;
        }

        private static IEnumerator Animate(float seconds, System.Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        // ---------- particles ----------

        public void Burst(Vector3 position, Color color, int count, float speed, float size, float life, bool glow = true)
        {
            var system = glow ? sparks : dust;
            var p = new ParticleSystem.EmitParams { position = position, startColor = glow ? BattleFx.Pack(color) : color, applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                p.velocity = Random.onUnitSphere * speed * Random.Range(0.35f, 1f) + Vector3.up * speed * 0.3f;
                p.startSize = size * Random.Range(0.5f, 1.2f);
                p.startLifetime = life * Random.Range(0.6f, 1.1f);
                system.Emit(p, 1);
            }
        }

        /// <summary>Slow glowing motes rising around a point (healing, aura bursts).</summary>
        public void Rise(Vector3 position, Color color, int count, float radius)
        {
            var p = new ParticleSystem.EmitParams { startColor = BattleFx.Pack(color) };
            for (int i = 0; i < count; i++)
            {
                Vector2 disc = Random.insideUnitCircle * radius;
                p.position = position + new Vector3(disc.x, Random.Range(0f, 1.6f), disc.y);
                p.velocity = Vector3.up * Random.Range(0.6f, 1.6f);
                p.startSize = Random.Range(0.06f, 0.16f);
                p.startLifetime = Random.Range(0.9f, 1.6f);
                motes.Emit(p, 1);
            }
        }

        /// <summary>Motes leaving a line and drifting up (a weapon coming apart into light).</summary>
        public void Dissolve(Vector3 from, Vector3 to, Color color, int count)
        {
            var p = new ParticleSystem.EmitParams { startColor = BattleFx.Pack(color) };
            for (int i = 0; i < count; i++)
            {
                p.position = Vector3.Lerp(from, to, Random.value) + Random.insideUnitSphere * 0.03f;
                p.velocity = Vector3.up * Random.Range(0.35f, 1.1f) + Random.insideUnitSphere * 0.25f;
                p.startSize = Random.Range(0.04f, 0.11f);
                p.startLifetime = Random.Range(0.7f, 1.3f);
                motes.Emit(p, 1);
            }
        }

        /// <summary>Motes that drift from one point to another (the lament reaching the player).</summary>
        public void Stream(Vector3 from, Vector3 to, Color color, int count, float seconds)
        {
            var p = new ParticleSystem.EmitParams { startColor = BattleFx.Pack(color) };
            for (int i = 0; i < count; i++)
            {
                p.position = from + Random.insideUnitSphere * 0.8f;
                p.velocity = (to + Random.insideUnitSphere * 0.6f - p.position) / seconds;
                p.startSize = Random.Range(0.08f, 0.22f);
                p.startLifetime = seconds * Random.Range(0.9f, 1.1f);
                motes.Emit(p, 1);
            }
        }

        // ---------- shapes ----------

        public void Ring(Vector3 position, Color color, float radius, float seconds) => StartCoroutine(RingRoutine(position, color, radius, seconds));

        private IEnumerator RingRoutine(Vector3 position, Color color, float radius, float seconds)
        {
            var material = ParticleMaterial(true, BattleInk.GroundRing);
            material.SetFloat("_SoftDistance", 0.01f);
            var go = MeshObject("Ring", quad, material);
            go.transform.SetPositionAndRotation(position + Vector3.up * 0.06f, Quaternion.Euler(90f, 0f, 0f));
            yield return Animate(seconds, t =>
            {
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, radius * 2f, EaseOut(t));
                Tint(material, color * new Color(1f, 1f, 1f, 1f - t));
            });
            Destroy(go);
            Destroy(material);
        }

        /// <summary>A crescent slash across the target, facing the camera.</summary>
        public void Slash(Vector3 center, Camera view, float angle, Color color, float size = 2.6f) => StartCoroutine(SlashRoutine(center, view, angle, color, size));

        private IEnumerator SlashRoutine(Vector3 center, Camera view, float angle, Color color, float size)
        {
            // A blade of energy that sweeps a third of a turn in the plane of the picture, then is eaten away.
            Vector4 hot = BattleFx.Linear(Color.Lerp(Hue(color), Color.white, 0.4f), 2.1f), edge = BattleFx.Linear(Hue(color), 1.4f);
            var material = BattleFx.Energy(hot, edge, 0.1f);
            material.SetVector("_Tiling", new Vector4(1.2f, 0.5f, 2.4f, 0.8f));
            material.SetVector("_Scroll", new Vector4(1.6f, -0.6f, 2.2f, -0.9f));
            material.SetVector("_FadeV", new Vector4(0.9f, 0.04f, 0f, 0f));
            material.SetFloat("_FadeU", 0.3f);
            material.SetFloat("_Soft", 0.05f);
            Vector3 toCamera = view != null ? (view.transform.position - center).normalized : Vector3.back;
            Vector3 up = view != null ? view.transform.up : Vector3.up;
            var go = MeshObject("Slash", BattleFx.Arc, material);
            go.transform.position = center + toCamera * 0.5f;
            yield return Animate(0.3f, t =>
            {
                float sweep = Mathf.Lerp(-75f, 55f, EaseOut(t));
                go.transform.rotation = Quaternion.AngleAxis(angle + sweep, toCamera) * Quaternion.LookRotation(up, toCamera);
                go.transform.localScale = Vector3.one * size * Mathf.Lerp(0.42f, 0.6f, EaseOut(t));
                material.SetFloat("_Cut", Mathf.Lerp(0.02f, 0.95f, t * t));
            });
            Destroy(go);
            Destroy(material);
        }

        private static Color Hue(Color hdr)
        {
            float m = Mathf.Max(hdr.maxColorComponent, 1f);
            return new Color(hdr.r / m, hdr.g / m, hdr.b / m);
        }

        /// <summary>A glowing shard with a trail along an arc. Yield it to wait for the impact.</summary>
        public IEnumerator Projectile(Vector3 from, Vector3 to, Color color, float seconds, float arc)
        {
            var glowMaterial = GlowMaterial(Hdr(color, 4f));
            var shard = MeshObject("Shard", cube, glowMaterial);
            shard.transform.localScale = new Vector3(0.22f, 0.32f, 0.05f);
            shard.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var trail = shard.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(1f, 0f));
            trail.material = ParticleMaterial(true, BattleInk.SoftDot);
            Tint(trail.material, Hdr(color, 2.5f));
            trail.shadowCastingMode = ShadowCastingMode.Off;
            Vector3 control = (from + to) * 0.5f + Vector3.up * arc;
            float spin = Random.Range(500f, 800f);
            yield return Animate(seconds, t =>
            {
                float e = t * t * (3f - 2f * t) * 0.35f + t * 0.65f;
                Vector3 a = Vector3.Lerp(from, control, e), b = Vector3.Lerp(control, to, e);
                shard.transform.position = Vector3.Lerp(a, b, e);
                shard.transform.rotation = Quaternion.Euler(t * spin, t * spin * 0.6f, 20f);
                if (Random.value < 0.6f) Burst(shard.transform.position, Hdr(color, 2f), 1, 0.4f, 0.12f, 0.4f);
            });
            shard.GetComponent<MeshRenderer>().enabled = false;
            trail.emitting = false;
            Destroy(shard, trail.time + 0.1f);
            Destroy(glowMaterial, trail.time + 0.1f);
        }

        /// <summary>Mud bricks bursting out of the ground in a line (Muralha eterna).</summary>
        public IEnumerator Bricks(Vector3 from, Vector3 to, int count, float seconds)
        {
            Vector3 direction = Vector3.ProjectOnPlane(to - from, Vector3.up);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 1f) / count;
                Vector3 p = from + direction * t + Vector3.Cross(Vector3.up, direction.normalized) * Random.Range(-0.6f, 0.6f);
                StartCoroutine(OneBrick(p, direction.normalized, 0.6f + t * 0.5f));
                Burst(p + Vector3.up * 0.2f, new Color(0.62f, 0.47f, 0.33f, 0.8f), 6, 2.5f, 0.45f, 0.8f, false);
                yield return new WaitForSeconds(seconds / count);
            }
        }

        private IEnumerator OneBrick(Vector3 ground, Vector3 forward, float size)
        {
            var go = MeshObject("Brick", cube, brick);
            Vector3 scale = new Vector3(0.75f, 0.42f, 0.38f) * size;
            Quaternion spin = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 360f), Random.Range(-25f, 25f));
            yield return Animate(0.22f, t =>
            {
                go.transform.position = ground + Vector3.up * Mathf.Lerp(-0.6f, 0.9f, EaseOut(t));
                go.transform.rotation = Quaternion.Slerp(Quaternion.LookRotation(forward), spin, t);
                go.transform.localScale = scale * Mathf.Lerp(0.4f, 1f, t);
            });
            yield return new WaitForSeconds(0.35f);
            Vector3 top = go.transform.position;
            yield return Animate(0.4f, t =>
            {
                go.transform.position = top + Vector3.down * 1.2f * t * t;
                go.transform.localScale = scale * (1f - t);
            });
            Destroy(go);
        }

        /// <summary>A wall of spray rushing from the boss to the player (Busca pelo dilúvio).</summary>
        public IEnumerator Flood(Vector3 from, Vector3 to, Color color, float seconds)
        {
            Vector3 side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(to - from, Vector3.up).normalized);
            var p = new ParticleSystem.EmitParams();
            yield return Animate(seconds, t =>
            {
                Vector3 front = Vector3.Lerp(from, to, t);
                // A wall of droplets: small, many, blue, thrown up and forward along a 5 m front.
                for (int i = 0; i < 16; i++)
                {
                    p.position = front + side * Random.Range(-2.5f, 2.5f) + Vector3.up * Random.Range(0f, 0.3f);
                    p.velocity = Vector3.up * Random.Range(2.5f, 6f) + (to - from).normalized * Random.Range(1.5f, 3.5f) + side * Random.Range(-0.6f, 0.6f);
                    p.startSize = Random.Range(0.08f, 0.22f);
                    p.startLifetime = Random.Range(0.5f, 0.85f);
                    bool glow = i % 4 == 0;
                    p.startColor = glow ? Hdr(color, 1.6f) : new Color(0.35f, 0.7f, 1f, 0.85f);
                    (glow ? sparks : dust).Emit(p, 1);
                }
            });
            Ring(to, Hdr(color, 2f), 3f, 0.6f);
        }

        /// <summary>A short brick wall in front of the player (Tijolo). Keep the object to shatter it later.</summary>
        public GameObject ShieldWall(Vector3 ground, Vector3 facing)
        {
            var root = new GameObject("Brick Shield");
            root.transform.SetParent(transform, true);
            root.transform.SetPositionAndRotation(ground, Quaternion.LookRotation(Vector3.ProjectOnPlane(facing, Vector3.up), Vector3.up));
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                var b = MeshObject("Brick", cube, brick);
                b.transform.SetParent(root.transform, false);
                b.transform.localPosition = new Vector3((col - 1.5f) * 0.42f + (row % 2) * 0.21f, 0.12f + row * 0.24f, 0f);
                b.transform.localScale = new Vector3(0.4f, 0.22f, 0.22f);
            }
            StartCoroutine(Animate(0.35f, t => root.transform.localScale = new Vector3(1f, EaseOut(t), 1f)));
            Burst(ground + Vector3.up * 0.3f, new Color(0.62f, 0.47f, 0.33f, 0.8f), 14, 2f, 0.5f, 0.8f, false);
            return root;
        }

        /// <summary>
        /// A round bronze hoplite shield raised beside the player (Greece's phalanx companion). Same contract as
        /// <see cref="ShieldWall"/>: its children fly off in <see cref="Shatter"/>.
        /// </summary>
        public GameObject Aspis(Vector3 ground, Vector3 facing)
        {
            var root = new GameObject("Aspis");
            root.transform.SetParent(transform, true);
            root.transform.SetPositionAndRotation(ground, Quaternion.LookRotation(Vector3.ProjectOnPlane(facing, Vector3.up), Vector3.up));
            var face = MeshObject("Shield", cylinder, bronze);
            face.transform.SetParent(root.transform, false);
            face.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            face.transform.localScale = new Vector3(0.95f, 0.035f, 0.95f);
            var boss = MeshObject("Boss", cylinder, brick);
            boss.transform.SetParent(root.transform, false);
            boss.transform.localPosition = new Vector3(0f, 0.85f, -0.05f);
            boss.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            boss.transform.localScale = new Vector3(0.22f, 0.03f, 0.22f);
            StartCoroutine(Animate(0.3f, t => root.transform.localScale = Vector3.one * EaseOut(t)));
            Burst(ground + Vector3.up * 0.85f, Hdr(new Color(1f, 0.8f, 0.4f), 2f), 18, 3f, 0.12f, 0.5f);
            return root;
        }

        public void Shatter(GameObject wall)
        {
            if (wall == null) return;
            foreach (Transform b in wall.transform)
            {
                Vector3 velocity = (Random.insideUnitSphere + Vector3.up + wall.transform.forward * 0.5f) * 3f;
                StartCoroutine(Fly(b, velocity));
            }
            Burst(wall.transform.position + Vector3.up * 0.4f, new Color(0.62f, 0.47f, 0.33f, 0.8f), 20, 3f, 0.5f, 0.8f, false);
            Destroy(wall, 1f);
        }

        private IEnumerator Fly(Transform t, Vector3 velocity)
        {
            Vector3 spin = Random.insideUnitSphere * 720f;
            Vector3 scale = t.localScale;
            yield return Animate(0.9f, k =>
            {
                if (t == null) return;
                velocity += Physics.gravity * Time.deltaTime;
                t.position += velocity * Time.deltaTime;
                t.Rotate(spin * Time.deltaTime);
                t.localScale = scale * (1f - k * k);
            });
        }
    }
}
